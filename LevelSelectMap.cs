using Godot;
using System;

/// <summary>
/// Mapa Interactivo de las 6 Estaciones con recuadros de estación redondeados,
/// encabezado en negrita con personalidad, y sendero en zigzag dinámico que respeta
/// el margen libre bajo los títulos superiores y sobre las etiquetas inferiores.
/// </summary>
public partial class LevelSelectMap : Control
{
	private const float NodeRadius = 16.5f;
	private const float NodeHitRadius = 23.0f;
	private const float ZoneHeight = 122.0f;
	private static readonly float[] RowTopY = { 6f, 152f, 298f };

	// Patrón de zigzag vertical por posición local (0..4) dentro de cada estación:
	// alterna entre arriba, abajo, medio-arriba, abajo y arriba para dar dinamismo orgánico.
	private static readonly float[] ZigzagOffsetsEvenBiome = { -9f, +17f, -11f, +15f, -12f };
	private static readonly float[] ZigzagOffsetsOddBiome  = { +15f, -11f, +17f, -12f, +12f };

	private static readonly Color[] BiomeNodeFillColors =
	{
		new Color("5B9E48"), // 1. Primavera Florida (Verde salvia)
		new Color("D99B26"), // 2. Verano Dorado (Amarillo mostaza)
		new Color("C96A3B"), // 3. Otoño Brumoso (Terracota suave)
		new Color("804670"), // 4. Madriguera del Bosque (Morado ciruela)
		new Color("4A7B96"), // 5. Helada Invernal (Azul glaciar)
		new Color("C84B31")  // 6. Festival de la Cosecha (Carmesí festivo)
	};

	private static readonly Color[] BiomeNodeBorderColors =
	{
		new Color("2E5A27"),
		new Color("7A4F12"),
		new Color("7A2E25"),
		new Color("4B2240"),
		new Color("23495E"),
		new Color("6B2C1A")
	};

	private static readonly string[] BiomeConcepts =
	{
		"Cultivos positivos simples (x² + bx + c)",
		"Parcelas estivales amplias (a > 0, b > 0)",
		"Ley de signos en factores negativos (-a)(-b) = +ab",
		"Pacto del Par Nulo (+x / -x) con Mr. Puffs",
		"Diferencias de cuadrados (x² - a²) y simétricos",
		"Polinomios no mónicos (ax² + bx + c con a > 1)"
	};

	private static readonly StyleBoxFlat[] BiomeZoneStyleBoxes = new StyleBoxFlat[6];

	private ColorRect _backdrop;
	private TextureRect _biomeTexture;
	private Control _mapCanvas;
	private Label _panelTitleLabel;
	private Label _previewTitleLabel;
	private Label _previewEquationLabel;
	private Label _previewConceptLabel;
	private Button _playSelectedButton;
	private Button _backMenuButton;
	private BiomeController _biomeController;

	private readonly Vector2[] _nodePositions = new Vector2[GameManager.TotalStoryLevels];
	private readonly Vector2[] _branchPoints = new Vector2[11];
	private readonly Vector2[] _branchShadowPoints = new Vector2[11];
	private readonly Vector2[] _leafPoly = new Vector2[4];
	private int _hoveredLevel = -1;
	private int _selectedLevel = 1;
	private float _pulsePhase = 0f;
	private Tween _pulseTween;

	public override void _Ready()
	{
		_backdrop = GetNode<ColorRect>("Backdrop");
		_biomeTexture = GetNode<TextureRect>("BiomeTexture");
		_mapCanvas = GetNode<Control>("MapFrame/MapCanvas");
		_panelTitleLabel = GetNode<Label>("TopHeaderCard/Margin/HBox/TitleVBox/MapTitleLabel");
		_previewTitleLabel = GetNode<Label>("BottomInspectorCard/Margin/HBox/InfoVBox/PreviewTitleLabel");
		_previewEquationLabel = GetNode<Label>("BottomInspectorCard/Margin/HBox/EquationPill/PreviewEquationLabel");
		_previewConceptLabel = GetNode<Label>("BottomInspectorCard/Margin/HBox/InfoVBox/PreviewConceptLabel");
		_playSelectedButton = GetNode<Button>("BottomInspectorCard/Margin/HBox/PlaySelectedButton");
		_backMenuButton = GetNode<Button>("TopHeaderCard/Margin/HBox/BackMenuButton");
		_biomeController = GetNode<BiomeController>("BiomeController");

		// Aplicar negrita con personalidad al título y estilo tablón de madera de granja a los botones
		Font boldFont = WarmPasturePalette.GetUiBoldFont();
		_panelTitleLabel.AddThemeFontOverride("font", boldFont);
		_previewTitleLabel.AddThemeFontOverride("font", boldFont);
		_previewEquationLabel.AddThemeFontOverride("font", WarmPasturePalette.GetEquationFont());

		EnsureBiomeZoneStyleBoxes();

		_selectedLevel = Mathf.Clamp(
			Math.Max(GameManager.CurrentLevelNumber, GameManager.HighestStoryLevelUnlocked),
			1,
			GameManager.TotalStoryLevels);

		ComputeNodePositionsO1();

		_biomeController.BindNodes(_backdrop, _biomeTexture, null, null, null);
		_biomeController.ApplyForLevel(GameMode.Story, _selectedLevel, immediate: true);

		WarmPasturePalette.ApplySeasonalWoodPlankButtonTheme(_backMenuButton, BiomeController.ActiveProfile.Id, fontSize: 15, playDefaultClick: false);
		WarmPasturePalette.ApplyHarvestGreenWoodPlankButtonTheme(_playSelectedButton, fontSize: 16, playDefaultClick: false);

		_mapCanvas.Draw += OnMapCanvasDraw;
		_mapCanvas.GuiInput += OnMapCanvasGuiInput;
		_mapCanvas.MouseExited += OnMapCanvasMouseExited;

		_playSelectedButton.Pressed += OnPlaySelectedPressed;
		_backMenuButton.Pressed += OnBackMenuPressed;

		UpdateInspectorForLevel(_selectedLevel);
		StartPathPulseTween();
		_mapCanvas.QueueRedraw();
	}

	private static void EnsureBiomeZoneStyleBoxes()
	{
		for (int i = 0; i < 6; i++)
		{
			if (BiomeZoneStyleBoxes[i] != null)
				continue;

			Color tint = BiomeNodeFillColors[i];
			BiomeZoneStyleBoxes[i] = new StyleBoxFlat
			{
				BgColor = new Color(tint.R, tint.G, tint.B, 0.13f),
				BorderColor = new Color(tint.R, tint.G, tint.B, 0.42f),
				BorderWidthLeft = 2,
				BorderWidthTop = 2,
				BorderWidthRight = 2,
				BorderWidthBottom = 3,
				CornerRadiusTopLeft = 14,
				CornerRadiusTopRight = 14,
				CornerRadiusBottomLeft = 14,
				CornerRadiusBottomRight = 14
			};
		}
	}

	/// <summary>
	/// Posiciona los 30 nodos en zigzag orgánico (alternando nodos altos, bajos y medios),
	/// respetando siempre el margen superior bajo el título de la sección y el margen inferior
	/// para las etiquetas de los niveles hito (1, 16, 26, 30).
	/// </summary>
	private void ComputeNodePositionsO1()
	{
		for (int i = 0; i < GameManager.TotalStoryLevels; i++)
		{
			int levelNum = i + 1;
			int biomeIdx = i / GameManager.LevelsPerBiome;
			int localIdx = i % GameManager.LevelsPerBiome;
			int row = biomeIdx / 2;
			bool reverseRow = (row == 1);

			int posInRow = (biomeIdx % 2) * 5 + localIdx;
			int colFromLeft = reverseRow ? (9 - posInRow) : posInRow;

			float biomeGap = (colFromLeft >= 5) ? 42f : 0f;
			float x = 72f + colFromLeft * 94f + biomeGap;

			float zoneTop = RowTopY[row];
			bool isMilestone = levelNum is 1 or 16 or 26 or 30;

			float[] pattern = (biomeIdx % 2 == 0) ? ZigzagOffsetsEvenBiome : ZigzagOffsetsOddBiome;
			float zigzagY = pattern[localIdx];

			// Si el nodo tiene etiqueta debajo (1, 16, 26, 30), lo situamos en la parte media-alta (-10px)
			// para que su etiqueta tenga espacio de sobra abajo Y a la vez el zigzag con el nodo vecino sea notorio.
			if (isMilestone)
			{
				zigzagY = -10f;
			}

			float y = zoneTop + 68f + zigzagY;
			_nodePositions[i] = new Vector2(x, y);
		}
	}

	private void StartPathPulseTween()
	{
		_pulseTween?.Kill();
		_pulseTween = CreateTween().SetLoops();
		_pulseTween.TweenMethod(
			Callable.From<float>(phase =>
			{
				_pulsePhase = phase;
				if (IsInstanceValid(_mapCanvas))
					_mapCanvas.QueueRedraw();
			}),
			0f,
			Mathf.Tau,
			2.2f);
	}

	private void OnMapCanvasMouseExited()
	{
		if (_hoveredLevel != -1)
		{
			_hoveredLevel = -1;
			UpdateInspectorForLevel(_selectedLevel);
			_mapCanvas.QueueRedraw();
		}
	}

	private void OnMapCanvasGuiInput(InputEvent @event)
	{
		if (@event is InputEventMouseMotion motion)
		{
			int hit = FindLevelNodeAtPoint(motion.Position);
			if (hit != _hoveredLevel)
			{
				_hoveredLevel = hit;
				if (_hoveredLevel > 0)
					AudioManager.PlaySfx("sfx_ui_hover", 0.04f, -3f);

				int displayLevel = _hoveredLevel > 0 ? _hoveredLevel : _selectedLevel;
				UpdateInspectorForLevel(displayLevel);
				_biomeController.ApplyForLevel(GameMode.Story, displayLevel, immediate: false);
				WarmPasturePalette.ApplySeasonalWoodPlankButtonTheme(_backMenuButton, BiomeController.ActiveProfile.Id, fontSize: 15, playDefaultClick: false);
				_mapCanvas.QueueRedraw();
			}
			return;
		}

		if (@event is InputEventMouseButton button &&
			button.ButtonIndex == MouseButton.Left &&
			button.Pressed)
		{
			int clickedLevel = FindLevelNodeAtPoint(button.Position);
			if (clickedLevel > 0)
			{
				_selectedLevel = clickedLevel;
				UpdateInspectorForLevel(_selectedLevel);
				_biomeController.ApplyForLevel(GameMode.Story, _selectedLevel, immediate: false);
				_mapCanvas.QueueRedraw();
				LaunchLevel(_selectedLevel);
			}
		}
	}

	private int FindLevelNodeAtPoint(Vector2 localPoint)
	{
		float hitSq = NodeHitRadius * NodeHitRadius;
		for (int i = 0; i < GameManager.TotalStoryLevels; i++)
		{
			if (localPoint.DistanceSquaredTo(_nodePositions[i]) <= hitSq)
				return i + 1;
		}
		return -1;
	}

	private void UpdateInspectorForLevel(int levelNumber)
	{
		int clamped = Mathf.Clamp(levelNumber, 1, GameManager.TotalStoryLevels);
		int biomeIdx = GameManager.GetBiomeIndex(clamped);
		string biomeName = GameManager.GetStoryBiomeName(clamped);
		AlgebraLevel levelDef = GameManager.GetStoryLevelDefinition(clamped);

		string poly = GameManager.FormatPolynomialExpression(levelDef);
		string factored = GameManager.FormatFactoredExpression(levelDef);
		bool hasGuidedTutorial = clamped is 1 or 16 or 26;
		string tutorialBadge = hasGuidedTutorial ? "  •  [Guía Paso a Paso]" : "";

		_previewTitleLabel.Text = $"Nivel {clamped}/30  •  Estación {biomeIdx + 1}: {biomeName}{tutorialBadge}";
		_previewTitleLabel.AddThemeColorOverride("font_color", BiomeNodeBorderColors[biomeIdx]);
		_panelTitleLabel.AddThemeColorOverride("font_color", BiomeNodeBorderColors[biomeIdx]);
		_previewEquationLabel.Text = $"{poly}  =  {factored}";
		_previewConceptLabel.Text = $"Enfoque: {BiomeConcepts[biomeIdx]}";
		_playSelectedButton.Text = $"Sembrar Nivel {clamped}";
	}

	private void OnMapCanvasDraw()
	{
		Font font = ThemeDB.FallbackFont;
		Font boldFont = WarmPasturePalette.GetUiBoldFont() ?? font;

		// 1. Bancales de estación redondeados con postes esquineros de madera
		DrawBiomeRegionBoxes();

		// 2. Ramas de árboles con hojas y brotes estacionales en zigzag
		for (int i = 0; i < GameManager.TotalStoryLevels - 1; i++)
		{
			Vector2 a = _nodePositions[i];
			Vector2 b = _nodePositions[i + 1];
			int biomeIdx = i / GameManager.LevelsPerBiome;
			Color pathTint = BiomeNodeFillColors[biomeIdx];
			DrawBranchPath(a, b, pathTint, i, biomeIdx);
		}

		// 3. Títulos de cada estación en tablilla botánica
		DrawBiomeRegionTitles(boldFont);

		// 4. Los 30 nodos estilo "rodaja de tronco tallada" y sus letreros de madera
		int activeHighlight = _hoveredLevel > 0 ? _hoveredLevel : _selectedLevel;

		for (int i = 0; i < GameManager.TotalStoryLevels; i++)
		{
			int levelNum = i + 1;
			int biomeIdx = i / GameManager.LevelsPerBiome;
			Vector2 center = _nodePositions[i];

			bool isHovered = (levelNum == _hoveredLevel);
			bool isSelected = (levelNum == _selectedLevel);
			bool isFocused = (levelNum == activeHighlight);
			bool isMilestone = (levelNum is 1 or 16 or 26 or 30);

			float pulseScale = isFocused ? 1.0f + 0.08f * Mathf.Sin(_pulsePhase * 2f) : 1.0f;
			float r = NodeRadius * (isHovered ? 1.16f : (isSelected ? 1.08f : 1.0f)) * pulseScale;

			DrawFarmLogNode(font, center, r, levelNum, biomeIdx, isHovered, isFocused, isMilestone);
		}
	}

	private void DrawFarmLogNode(
		Font font,
		Vector2 center,
		float r,
		int levelNum,
		int biomeIdx,
		bool isHovered,
		bool isFocused,
		bool isMilestone)
	{
		// Sombra suave proyectada
		_mapCanvas.DrawCircle(center + new Vector2(1.5f, 3.2f), r + 2.8f, new Color(0.14f, 0.09f, 0.05f, 0.28f));

		if (isFocused)
		{
			float haloAlpha = 0.38f + 0.22f * Mathf.Sin(_pulsePhase * 2f);
			_mapCanvas.DrawCircle(center, r + 6.5f, new Color(1.0f, 0.88f, 0.36f, haloAlpha));
			_mapCanvas.DrawArc(center, r + 6.5f, 0f, Mathf.Tau, 32, new Color("D99B26"), 2.2f);
		}
		else if (isMilestone)
		{
			_mapCanvas.DrawArc(center, r + 4.2f, 0f, Mathf.Tau, 28, new Color(0.95f, 0.78f, 0.28f, 0.55f), 1.8f);
		}

		// Corteza exterior y nudos orgánicos alrededor de la rodaja
		Color barkColor = new Color("3D2412");
		Color barkKnotColor = new Color("2B170A");
		_mapCanvas.DrawCircle(center, r + 2.0f, barkColor);
		for (int k = 0; k < 6; k++)
		{
			float ang = k * Mathf.Pi / 3.0f + (levelNum % 3) * 0.3f;
			Vector2 knotPos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (r + 1.8f);
			_mapCanvas.DrawCircle(knotPos, 2.0f, barkKnotColor);
		}

		// Anillo de albura crema de madera clara
		Color sapwoodColor = isFocused ? new Color("FFFDF9") : new Color("F2E2C6");
		_mapCanvas.DrawCircle(center, r - 0.8f, sapwoodColor);

		// Centro estacional con anillo de crecimiento concéntrico
		Color fill = BiomeNodeFillColors[biomeIdx];
		if (isHovered)
			fill = fill.Lightened(0.14f);

		_mapCanvas.DrawCircle(center, r - 3.2f, fill);

		Color ringTint = BiomeNodeBorderColors[biomeIdx];
		_mapCanvas.DrawArc(center, r - 6.8f, 0f, Mathf.Tau, 24, new Color(ringTint.R, ringTint.G, ringTint.B, 0.32f), 1.3f);
		_mapCanvas.DrawArc(
			center,
			r - 4.4f,
			-Mathf.Pi * 0.82f,
			-Mathf.Pi * 0.20f,
			14,
			new Color(1f, 1f, 1f, 0.36f),
			1.8f);

		// Coronita de brote botánico arriba del medallón en hitos, foco o niveles desbloqueados
		if (isFocused || isMilestone || levelNum <= GameManager.HighestStoryLevelUnlocked)
		{
			Vector2 crownBase = center + new Vector2(0f, -r - 1.5f);
			_mapCanvas.DrawLine(crownBase, crownBase + new Vector2(0f, -4.5f), new Color("2E5A27"), 1.8f);
			DrawLeafShape(crownBase + new Vector2(-1f, -4.5f), new Vector2(-0.85f, -0.55f), 5.5f, new Color("6BB343"), new Color("2E5A27"));
			DrawLeafShape(crownBase + new Vector2(1f, -4.0f), new Vector2(0.85f, -0.60f), 5.0f, new Color("82C468"), new Color("2E5A27"));
		}

		// Número de nivel legible con sombra suave
		string numText = levelNum.ToString();
		const int fontSize = 14;
		Vector2 textSize = font.GetStringSize(numText, fontSize: fontSize);
		Vector2 textPos = center + new Vector2(-textSize.X * 0.5f, textSize.Y * 0.34f);

		_mapCanvas.DrawString(
			font,
			textPos + new Vector2(1f, 1f),
			numText,
			fontSize: fontSize,
			modulate: new Color(0f, 0f, 0f, 0.42f));
		_mapCanvas.DrawString(
			font,
			textPos,
			numText,
			fontSize: fontSize,
			modulate: new Color("FFFDF9"));

		// Letrero de madera clavado en nodos hito (1, 16, 26, 30)
		if (isMilestone)
		{
			string badge = levelNum switch
			{
				1 => "Tutorial",
				16 => "Par Nulo",
				26 => "ax²+bx+c",
				30 => "Final",
				_ => ""
			};

			const int subFont = 11;
			Vector2 subSize = font.GetStringSize(badge, fontSize: subFont);
			float postTop = center.Y + r + 1.0f;
			float badgeTopY = postTop + 6.0f;

			_mapCanvas.DrawRect(new Rect2(center.X - 2f, postTop, 4f, 7f), barkColor);

			Rect2 tagRect = new Rect2(
				new Vector2(center.X - subSize.X * 0.5f - 7f, badgeTopY),
				new Vector2(subSize.X + 14f, subSize.Y + 4f));

			_mapCanvas.DrawRect(tagRect, new Color("7C4D28"));
			_mapCanvas.DrawLine(tagRect.Position + new Vector2(1f, 1.5f), new Vector2(tagRect.End.X - 1f, tagRect.Position.Y + 1.5f), new Color("9E673C"), 1.6f);
			_mapCanvas.DrawRect(tagRect, barkKnotColor, false, 1.6f);
			_mapCanvas.DrawString(
				font,
				new Vector2(tagRect.Position.X + 7f, tagRect.Position.Y + subSize.Y - 1f),
				badge,
				fontSize: subFont,
				modulate: new Color("FFF5D6"));
		}
	}

	private Rect2 GetBiomeZoneRect(int biomeIdx)
	{
		int firstNode = biomeIdx * 5;
		int lastNode = firstNode + 4;

		Vector2 p0 = _nodePositions[firstNode];
		Vector2 p1 = _nodePositions[lastNode];

		float minX = MathF.Min(p0.X, p1.X) - 42f;
		float maxX = MathF.Max(p0.X, p1.X) + 42f;
		int row = biomeIdx / 2;

		return new Rect2(new Vector2(minX, RowTopY[row]), new Vector2(maxX - minX, ZoneHeight));
	}

	private void DrawBiomeRegionBoxes()
	{
		EnsureBiomeZoneStyleBoxes();
		Color postFill = new Color("7C4D28");
		Color postBorder = new Color("3D2412");
		Color stitchTint = new Color("8D5B3540");

		for (int biomeIdx = 0; biomeIdx < 6; biomeIdx++)
		{
			Rect2 zoneRect = GetBiomeZoneRect(biomeIdx);
			_mapCanvas.DrawStyleBox(BiomeZoneStyleBoxes[biomeIdx], zoneRect);

			// Línea interior sutil de bancal de jardín
			Rect2 inner = zoneRect.Grow(-5.5f);
			_mapCanvas.DrawRect(inner, stitchTint, false, 1.2f);

			// 4 postes esquineros de madera de huerto
			DrawFencePost(zoneRect.Position + new Vector2(7f, 7f), postFill, postBorder);
			DrawFencePost(new Vector2(zoneRect.End.X - 7f, zoneRect.Position.Y + 7f), postFill, postBorder);
			DrawFencePost(new Vector2(zoneRect.Position.X + 7f, zoneRect.End.Y - 7f), postFill, postBorder);
			DrawFencePost(zoneRect.End - new Vector2(7f, 7f), postFill, postBorder);
		}
	}

	private void DrawFencePost(Vector2 pos, Color fill, Color border)
	{
		_mapCanvas.DrawCircle(pos + new Vector2(0.8f, 1.4f), 4.4f, new Color(0.16f, 0.10f, 0.06f, 0.25f));
		_mapCanvas.DrawCircle(pos, 4.2f, fill);
		_mapCanvas.DrawArc(pos, 4.2f, 0f, Mathf.Tau, 14, border, 1.5f);
	}

	private void DrawBiomeRegionTitles(Font boldFont)
	{
		for (int biomeIdx = 0; biomeIdx < 6; biomeIdx++)
		{
			int firstNode = biomeIdx * 5;
			int lastNode = firstNode + 4;
			Rect2 zoneRect = GetBiomeZoneRect(biomeIdx);

			string header = $"{biomeIdx + 1}. {GameManager.GetStoryBiomeName(firstNode + 1)} (Niveles {firstNode + 1}-{lastNode + 1})";
			const int headerFont = 13;
			Vector2 textSize = boldFont.GetStringSize(header, fontSize: headerFont);

			float leftOffset = (biomeIdx == 4) ? 68f : 18f;
			Vector2 titlePos = new Vector2(zoneRect.Position.X + leftOffset, zoneRect.Position.Y + 19f);

			Rect2 plaque = new Rect2(
				titlePos.X - 6f,
				zoneRect.Position.Y + 6f,
				textSize.X + 12f,
				textSize.Y + 4f);
			_mapCanvas.DrawRect(plaque, new Color(0.98f, 0.95f, 0.88f, 0.86f));
			_mapCanvas.DrawRect(plaque, new Color(BiomeNodeBorderColors[biomeIdx].R, BiomeNodeBorderColors[biomeIdx].G, BiomeNodeBorderColors[biomeIdx].B, 0.42f), false, 1.2f);

			_mapCanvas.DrawString(
				boldFont,
				titlePos,
				header,
				fontSize: headerFont,
				modulate: BiomeNodeBorderColors[biomeIdx]);
		}
	}

	private static Vector2 EvalQuadBezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
	{
		float u = 1f - t;
		return (u * u) * p0 + (2f * u * t) * p1 + (t * t) * p2;
	}

	private void DrawBranchPath(Vector2 start, Vector2 end, Color biomeTint, int segmentIndex, int biomeIdx)
	{
		Vector2 delta = end - start;
		float length = delta.Length();
		if (length < 1f)
			return;

		Vector2 unit = delta / length;
		Vector2 normal = new(-unit.Y, unit.X);
		float bend = (segmentIndex % 2 == 0 ? 1f : -1f) * MathF.Min(12f, length * 0.14f);
		Vector2 ctrl = (start + end) * 0.5f + normal * bend;

		for (int step = 0; step <= 10; step++)
		{
			float t = step / 10f;
			Vector2 pt = EvalQuadBezier(start, ctrl, end, t);
			_branchPoints[step] = pt;
			_branchShadowPoints[step] = pt + new Vector2(0f, 3.0f);
		}

		// Sombra, corteza exterior, madera interior y veta de savia estacional
		_mapCanvas.DrawPolyline(_branchShadowPoints, new Color(0.16f, 0.10f, 0.06f, 0.24f), 9.0f, true);
		_mapCanvas.DrawPolyline(_branchPoints, new Color("4A2E19"), 8.2f, true);
		_mapCanvas.DrawPolyline(_branchPoints, new Color("7C502D"), 4.6f, true);

		float shimmer = 0.52f + 0.30f * Mathf.Sin(_pulsePhase - segmentIndex * 0.35f);
		Color sapTint = biomeTint.Lightened(0.28f);
		_mapCanvas.DrawPolyline(_branchPoints, new Color(sapTint.R, sapTint.G, sapTint.B, shimmer), 2.2f, true);

		// Ramitas laterales y brotes temáticos de cada estación
		DrawSeasonalTwig(start, ctrl, end, 0.36f, (segmentIndex % 2 == 0) ? 1f : -1f, biomeIdx);
		DrawSeasonalTwig(start, ctrl, end, 0.66f, (segmentIndex % 2 == 0) ? -1f : 1f, biomeIdx);
	}

	private void DrawSeasonalTwig(Vector2 p0, Vector2 p1, Vector2 p2, float t, float side, int biomeIdx)
	{
		Vector2 pos = EvalQuadBezier(p0, p1, p2, t);
		Vector2 tangent = (2f * (1f - t) * (p1 - p0) + 2f * t * (p2 - p1)).Normalized();
		Vector2 normal = new(-tangent.Y, tangent.X);
		Vector2 twigDir = (tangent * 0.58f + normal * (side * 0.82f)).Normalized();
		Vector2 tip = pos + twigDir * 10.5f;

		_mapCanvas.DrawLine(pos, tip, new Color("4A2E19"), 2.4f);

		switch (biomeIdx)
		{
			case 0: // Primavera: hojas tiernas + capullo rosado
				DrawLeafShape(tip, twigDir, 5.5f, new Color("6BB343"), new Color("2E5A27"));
				_mapCanvas.DrawCircle(tip + twigDir * 2.5f, 2.5f, new Color("F49AC2"));
				break;
			case 1: // Verano: hojas soleadas + grano dorado
				DrawLeafShape(tip, twigDir, 5.8f, new Color("82B83A"), new Color("4A6B1A"));
				_mapCanvas.DrawCircle(tip + twigDir * 2.4f, 2.6f, new Color("F5C748"));
				break;
			case 2: // Otoño: hojas ámbar y terracota
				DrawLeafShape(tip, twigDir, 6.0f, new Color("D97736"), new Color("7A2E25"));
				DrawLeafShape(pos + twigDir * 6f, normal * side, 4.6f, new Color("C25953"), new Color("7A2E25"));
				break;
			case 3: // Madriguera: musgo + espora morada luminosa
				DrawLeafShape(tip, twigDir, 5.2f, new Color("5B9E7D"), new Color("2A4D3D"));
				_mapCanvas.DrawCircle(tip + twigDir * 2.5f, 2.7f, new Color("B374D6"));
				break;
			case 4: // Invierno: cristalitos de escarcha azul hielo
				DrawLeafShape(tip, twigDir, 5.0f, new Color("D8F0FA"), new Color("4A7B96"));
				_mapCanvas.DrawCircle(tip + twigDir * 2.6f, 2.2f, new Color("92D0EB"));
				break;
			default: // Festival: hoja dorada + fruto carmesí
				DrawLeafShape(tip, twigDir, 5.5f, new Color("F0B43C"), new Color("7A4F12"));
				_mapCanvas.DrawCircle(tip + twigDir * 2.5f, 2.7f, new Color("D6453D"));
				break;
		}
	}

	private void DrawLeafShape(Vector2 basePos, Vector2 dir, float length, Color fill, Color outline)
	{
		Vector2 fwd = dir.Normalized();
		Vector2 side = new(-fwd.Y, fwd.X);
		float halfW = length * 0.42f;

		_leafPoly[0] = basePos;
		_leafPoly[1] = basePos + fwd * (length * 0.48f) + side * halfW;
		_leafPoly[2] = basePos + fwd * length;
		_leafPoly[3] = basePos + fwd * (length * 0.48f) - side * halfW;

		_mapCanvas.DrawColoredPolygon(_leafPoly, fill);
		_mapCanvas.DrawLine(basePos, _leafPoly[2], outline, 1.0f);
	}

	private void OnPlaySelectedPressed()
	{
		LaunchLevel(_selectedLevel);
	}

	private void LaunchLevel(int levelNumber)
	{
		AudioManager.PlaySfx("sfx_map_launch", 0.02f);
		GameManager.StartStoryMode(levelNumber);
		GetTree().ChangeSceneToFile(GameManager.MainGameScenePath);
	}

	private void OnBackMenuPressed()
	{
		AudioManager.PlaySfx("sfx_ui_back", 0.03f);
		GetTree().ChangeSceneToFile(GameManager.MainMenuScenePath);
	}
}
