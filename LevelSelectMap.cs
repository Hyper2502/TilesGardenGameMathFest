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
		"Pacto del Par Nulo (+x / -x) con Barnaby",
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

		// Aplicar negrita con personalidad al título "Mapa de las 6 Estaciones", botón "Volver al Menú" e inspector inferior
		Font boldFont = WarmPasturePalette.GetUiBoldFont();
		_panelTitleLabel.AddThemeFontOverride("font", boldFont);
		_previewTitleLabel.AddThemeFontOverride("font", boldFont);
		_previewEquationLabel.AddThemeFontOverride("font", WarmPasturePalette.GetEquationFont());

		WarmPasturePalette.AttachButtonJuice(_backMenuButton, 1.035f, overrideFont: true);
		WarmPasturePalette.AttachButtonJuice(_playSelectedButton, 1.035f, overrideFont: true);

		EnsureBiomeZoneStyleBoxes();

		_selectedLevel = Mathf.Clamp(
			Math.Max(GameManager.CurrentLevelNumber, GameManager.HighestStoryLevelUnlocked),
			1,
			GameManager.TotalStoryLevels);

		ComputeNodePositionsO1();

		_biomeController.BindNodes(_backdrop, _biomeTexture, null, null, null);
		_biomeController.ApplyForLevel(GameMode.Story, _selectedLevel, immediate: true);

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
				int displayLevel = _hoveredLevel > 0 ? _hoveredLevel : _selectedLevel;
				UpdateInspectorForLevel(displayLevel);
				_biomeController.ApplyForLevel(GameMode.Story, displayLevel, immediate: false);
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

		// 1. Cajas de estación redondeadas con su color propio
		DrawBiomeRegionBoxes();

		// 2. Senderos interconectados en zigzag
		for (int i = 0; i < GameManager.TotalStoryLevels - 1; i++)
		{
			Vector2 a = _nodePositions[i];
			Vector2 b = _nodePositions[i + 1];
			int biomeIdx = i / GameManager.LevelsPerBiome;
			Color pathTint = BiomeNodeFillColors[biomeIdx];
			DrawInterconnectedPath(a, b, pathTint, i);
		}

		// 3. Títulos de cada estación en negrita suave con margen libre respecto al zigzag
		DrawBiomeRegionTitles(boldFont);

		// 4. Los 30 nodos circulares y sus etiquetas hito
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
			float r = NodeRadius * (isHovered ? 1.18f : (isSelected ? 1.10f : 1.0f)) * pulseScale;

			_mapCanvas.DrawCircle(center + new Vector2(1.5f, 3.0f), r + 1.5f, new Color(0.16f, 0.11f, 0.07f, 0.26f));

			if (isFocused)
			{
				float haloAlpha = 0.40f + 0.22f * Mathf.Sin(_pulsePhase * 2f);
				_mapCanvas.DrawCircle(center, r + 6.0f, new Color(1.0f, 0.88f, 0.36f, haloAlpha));
				_mapCanvas.DrawArc(center, r + 6.0f, 0f, Mathf.Tau, 32, new Color("D99B26"), 2.4f);
			}
			else if (isMilestone)
			{
				_mapCanvas.DrawArc(center, r + 3.5f, 0f, Mathf.Tau, 28, new Color(0.95f, 0.78f, 0.28f, 0.60f), 1.8f);
			}

			Color fill = BiomeNodeFillColors[biomeIdx];
			if (isHovered)
				fill = fill.Lightened(0.14f);

			Color border = isFocused ? new Color("FFFDF9") : BiomeNodeBorderColors[biomeIdx];
			_mapCanvas.DrawCircle(center, r, fill);
			_mapCanvas.DrawArc(center, r, 0f, Mathf.Tau, 28, border, isFocused ? 3.3f : 2.5f);

			_mapCanvas.DrawArc(
				center,
				r - 3.2f,
				-Mathf.Pi * 0.80f,
				-Mathf.Pi * 0.20f,
				16,
				new Color(1f, 1f, 1f, 0.38f),
				2.0f);

			string numText = levelNum.ToString();
			const int fontSize = 15;
			Vector2 textSize = font.GetStringSize(numText, fontSize: fontSize);
			Vector2 textPos = center + new Vector2(-textSize.X * 0.5f, textSize.Y * 0.34f);

			_mapCanvas.DrawString(
				font,
				textPos + new Vector2(1f, 1f),
				numText,
				fontSize: fontSize,
				modulate: new Color(0f, 0f, 0f, 0.38f));
			_mapCanvas.DrawString(
				font,
				textPos,
				numText,
				fontSize: fontSize,
				modulate: new Color("FFFDF9"));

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
				float badgeTopY = center.Y + NodeRadius + 7.5f;

				Rect2 tagRect = new Rect2(
					new Vector2(center.X - subSize.X * 0.5f - 6f, badgeTopY),
					new Vector2(subSize.X + 12f, subSize.Y + 4f));

				_mapCanvas.DrawRect(tagRect, new Color(1f, 0.99f, 0.95f, 0.95f));
				_mapCanvas.DrawRect(tagRect, BiomeNodeBorderColors[biomeIdx], false, 1.5f);
				_mapCanvas.DrawString(
					font,
					new Vector2(tagRect.Position.X + 6f, tagRect.Position.Y + subSize.Y - 1f),
					badge,
					fontSize: subFont,
					modulate: BiomeNodeBorderColors[biomeIdx]);
			}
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
		for (int biomeIdx = 0; biomeIdx < 6; biomeIdx++)
		{
			Rect2 zoneRect = GetBiomeZoneRect(biomeIdx);
			_mapCanvas.DrawStyleBox(BiomeZoneStyleBoxes[biomeIdx], zoneRect);
		}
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

			float leftOffset = (biomeIdx == 4) ? 68f : 14f;
			Vector2 titlePos = new Vector2(zoneRect.Position.X + leftOffset, zoneRect.Position.Y + 18f);

			_mapCanvas.DrawString(
				boldFont,
				titlePos,
				header,
				fontSize: headerFont,
				modulate: BiomeNodeBorderColors[biomeIdx]);
		}
	}

	private void DrawInterconnectedPath(Vector2 start, Vector2 end, Color biomeTint, int segmentIndex)
	{
		_mapCanvas.DrawLine(start, end, new Color(0.42f, 0.30f, 0.19f, 0.36f), 8.0f);

		float length = start.DistanceTo(end);
		if (length < 1f)
			return;

		Vector2 dir = (end - start) / length;
		const float dashLen = 9f;
		const float gapLen = 7f;
		float step = dashLen + gapLen;

		float shimmer = 0.68f + 0.28f * Mathf.Sin(_pulsePhase - segmentIndex * 0.35f);
		Color dashColor = new Color(
			Mathf.Lerp(biomeTint.R, 1.0f, 0.35f),
			Mathf.Lerp(biomeTint.G, 0.96f, 0.35f),
			Mathf.Lerp(biomeTint.B, 0.82f, 0.35f),
			shimmer);

		for (float d = NodeRadius * 0.75f; d < length - NodeRadius * 0.75f; d += step)
		{
			float segEnd = MathF.Min(length - NodeRadius * 0.75f, d + dashLen);
			if (segEnd > d)
			{
				_mapCanvas.DrawLine(start + dir * d, start + dir * segEnd, dashColor, 3.8f);
			}
		}
	}

	private void OnPlaySelectedPressed()
	{
		LaunchLevel(_selectedLevel);
	}

	private void LaunchLevel(int levelNumber)
	{
		GameManager.StartStoryMode(levelNumber);
		GetTree().ChangeSceneToFile(GameManager.MainGameScenePath);
	}

	private void OnBackMenuPressed()
	{
		GetTree().ChangeSceneToFile(GameManager.MainMenuScenePath);
	}
}
