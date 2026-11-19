using Godot;
using System;
using System.Collections.Generic;
using Vector2 = Godot.Vector2;

public readonly record struct BoardTelemetry(
	int CurXSquared,
	int ExpXSquared,
	int CurX,
	int ExpX,
	int CurUnits,
	int ExpUnits,
	int NetLoanBalance,
	bool HasLoanedTiles,
	bool NoOverlaps,
	bool EdgesCompatible,
	bool X2BlockValid,
	bool RectangleComplete,
	bool IsValidated,
	bool IsReadyForHarvest);

public partial class Board : Control
{
	public event Action<BoardTelemetry> TelemetryChanged;

	private const float UNITSIZE = 50f;
	private const float MIN_BOARD_PADDING = 14f;

	private sealed class TileVisualAnim
	{
		public float SpawnDelay;
		public float SpawnElapsed;
		public float SpawnDuration = 0.20f;
		public float BounceElapsed = -999f;
		public float BounceDuration = 0.24f;
		public float VisualAngleRad;
		public float HoverLift;
		public float BreezePhase;
	}

	private struct GridRipple
	{
		public bool Active;
		public Rect2 Rect;
		public Color Color;
		public float Elapsed;
		public float Duration;
	}

	private struct BoardMote
	{
		public bool Active;
		public Vector2 Pos;
		public Vector2 Vel;
		public Color Color;
		public float Radius;
		public float Elapsed;
		public float Duration;
	}

	private readonly Dictionary<AlgebraTile, TileVisualAnim> _tileAnims = new();
	private readonly GridRipple[] _ripples = new GridRipple[12];
	private int _rippleCursor = 0;
	private readonly BoardMote[] _motes = new BoardMote[48];
	private int _moteCursor = 0;
	private readonly Vector2[] _sunbeamPoly = new Vector2[4];
	private float _animClock = 0f;
	private float _dragVelX = 0f;
	private Rect2 _lastGridRect;
	private bool _hasUserMovedTiles = false;
	private AlgebraTile _hoveredTile = null;
	private Vector2I _hoveredCell = new(-1, -1);

	private Button nextLevelButton;
	private readonly List<AlgebraTile> tiles = new();
	private Label instructionsLabel;

	// Selección individual
	private AlgebraTile selectedTile = null;
	private Vector2 dragOffset = Vector2.Zero;
	private bool isFloating = false;
	private Vector2 floatingOrigin = Vector2.Zero;
	private Vector2 pickPressPosition = Vector2.Zero;
	private bool ignoreNextRelease = false;
	private bool isHoveringRotateHandle = false;
	private const float RotateHandleRadius = 9.5f;
	private const float DragThreshold = 12f;

	// Selección múltiple tipo Windows (Marquee Box Selection) y arrastre en grupo
	private readonly List<AlgebraTile> selectedTiles = new();
	private readonly Dictionary<AlgebraTile, Vector2> groupFloatingOrigins = new();
	private bool isBoxSelecting = false;
	private Vector2 boxSelectStart = Vector2.Zero;
	private Vector2 boxSelectCurrent = Vector2.Zero;
	private bool isFloatingGroup = false;
	private AlgebraTile groupAnchorTile = null;

	private Button resetLevelButton;
	private Button loanNullPairButton;
	private Button loanPositiveXButton;
	private Button loanNegativeXButton;
	private Button returnLoansButton;
	private Label expressionLabel;
	private AlgebraLevel currentLevel;
	private int currentLevelNumber = 1;
	private bool constructionValidated = false;
	private bool streakRecordedForLevel = false;
	private int loanSlotIndex = 0;
	private int netLoanBalance = 0;

	private Rect2 validatedBounds;
	private string horizontalFactor = "";
	private string verticalFactor = "";
	private bool showHologramBlueprint = false;
	private int tutorialStep = 0;

	private Rect2 GetGridRect()
	{
		float usableW = MathF.Max(UNITSIZE * 10f, Size.X - MIN_BOARD_PADDING * 2f);
		float usableH = MathF.Max(UNITSIZE * 6f, Size.Y - MIN_BOARD_PADDING * 2f);

		int cols = Math.Max(1, (int)MathF.Floor(usableW / UNITSIZE));
		int rows = Math.Max(1, (int)MathF.Floor(usableH / UNITSIZE));

		float gridW = cols * UNITSIZE;
		float gridH = rows * UNITSIZE;

		float originX = MathF.Floor((Size.X - gridW) * 0.5f);
		float originY = MathF.Floor((Size.Y - gridH) * 0.5f);

		float fracX = (originX % UNITSIZE) / UNITSIZE;
		if (MathF.Abs(fracX - 0.5f) < 0.04f)
			originX += 1f;

		float fracY = (originY % UNITSIZE) / UNITSIZE;
		if (MathF.Abs(fracY - 0.5f) < 0.04f)
			originY += 1f;

		return new Rect2(new Vector2(originX, originY), new Vector2(gridW, gridH));
	}

	private TileVisualAnim GetOrCreateAnim(AlgebraTile tile, float spawnDelay = 0f, bool startPoppedIn = false)
	{
		if (!_tileAnims.TryGetValue(tile, out TileVisualAnim anim))
		{
			anim = new TileVisualAnim
			{
				SpawnDelay = spawnDelay,
				SpawnElapsed = startPoppedIn ? (spawnDelay + 0.30f) : 0f,
				BreezePhase = ((_tileAnims.Count * 1.618f) % Mathf.Tau)
			};
			_tileAnims[tile] = anim;
		}
		return anim;
	}

	private void SpawnGridRipple(Rect2 rect, Color color, float duration = 0.34f)
	{
		_ripples[_rippleCursor] = new GridRipple
		{
			Active = true,
			Rect = rect,
			Color = color,
			Elapsed = 0f,
			Duration = duration
		};
		_rippleCursor = (_rippleCursor + 1) % _ripples.Length;
	}

	private void SpawnMoteBurst(Vector2 origin, Color color, int count, float minSpeed = 18f, float maxSpeed = 58f, float baseRadius = 3.0f)
	{
		for (int i = 0; i < count; i++)
		{
			float angle = (float)GD.RandRange(0.0, Mathf.Tau);
			float speed = (float)GD.RandRange(minSpeed, maxSpeed);
			Vector2 jitter = new((float)GD.RandRange(-10.0, 10.0), (float)GD.RandRange(-8.0, 8.0));
			_motes[_moteCursor] = new BoardMote
			{
				Active = true,
				Pos = origin + jitter,
				Vel = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed + new Vector2(0f, -14f),
				Color = color,
				Radius = baseRadius * (float)GD.RandRange(0.75, 1.35),
				Elapsed = 0f,
				Duration = (float)GD.RandRange(0.32, 0.52)
			};
			_moteCursor = (_moteCursor + 1) % _motes.Length;
		}
	}

	private Rect2 GetMarqueeRect()
	{
		Vector2 topLeft = new Vector2(
			MathF.Min(boxSelectStart.X, boxSelectCurrent.X),
			MathF.Min(boxSelectStart.Y, boxSelectCurrent.Y));
		Vector2 size = new Vector2(
			MathF.Abs(boxSelectCurrent.X - boxSelectStart.X),
			MathF.Abs(boxSelectCurrent.Y - boxSelectStart.Y));
		return new Rect2(topLeft, size);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_animClock += dt;
		_dragVelX = Mathf.Lerp(_dragVelX, 0f, MathF.Min(1f, dt * 14f));

		foreach (AlgebraTile tile in tiles)
		{
			TileVisualAnim anim = GetOrCreateAnim(tile, startPoppedIn: true);
			if (anim.SpawnElapsed < anim.SpawnDelay + anim.SpawnDuration)
				anim.SpawnElapsed += dt;

			if (anim.BounceElapsed > -50.0f && anim.BounceElapsed < anim.BounceDuration)
			{
				anim.BounceElapsed += dt;
				if (anim.BounceElapsed >= anim.BounceDuration)
					anim.BounceElapsed = -999f;
			}

			bool isThisFloating = (isFloating && tile == selectedTile) || (isFloatingGroup && selectedTiles.Contains(tile));
			float targetAngle = isThisFloating ? Mathf.Clamp(_dragVelX * 0.00018f, -0.075f, 0.075f) : 0f;
			anim.VisualAngleRad = Mathf.Lerp(anim.VisualAngleRad, targetAngle, MathF.Min(1f, dt * 20f));
			if (MathF.Abs(anim.VisualAngleRad) < 0.0008f && targetAngle == 0f)
				anim.VisualAngleRad = 0f;

			float targetHover = (!isFloating && !isFloatingGroup && !isBoxSelecting && tile == _hoveredTile) ? 1f : 0f;
			anim.HoverLift = Mathf.Lerp(anim.HoverLift, targetHover, MathF.Min(1f, dt * 16f));
		}

		for (int i = 0; i < _ripples.Length; i++)
		{
			if (!_ripples[i].Active)
				continue;
			_ripples[i].Elapsed += dt;
			if (_ripples[i].Elapsed >= _ripples[i].Duration)
				_ripples[i].Active = false;
		}

		for (int i = 0; i < _motes.Length; i++)
		{
			if (!_motes[i].Active)
				continue;
			_motes[i].Elapsed += dt;
			if (_motes[i].Elapsed >= _motes[i].Duration)
			{
				_motes[i].Active = false;
				continue;
			}
			_motes[i].Pos += _motes[i].Vel * dt;
			_motes[i].Vel *= MathF.Max(0f, 1f - 3.2f * dt);
		}

		QueueRedraw();
	}

	private void OnBoardResized()
	{
		Rect2 newGrid = GetGridRect();
		if (_lastGridRect.Size == Vector2.Zero)
		{
			_lastGridRect = newGrid;
			return;
		}

		Vector2 delta = newGrid.Position - _lastGridRect.Position;
		bool sizeChanged = _lastGridRect.Size != newGrid.Size;
		if (delta.LengthSquared() < 0.25f && !sizeChanged)
			return;

		if (!_hasUserMovedTiles && !constructionValidated && netLoanBalance == 0 && !tiles.Exists(t => t.IsLoaned))
		{
			_lastGridRect = newGrid;
			GenerateTiles(generateNewLevel: false);
			return;
		}

		if (delta.LengthSquared() >= 0.25f)
		{
			foreach (AlgebraTile tile in tiles)
				tile.Position = ClampToBoard(SnapToGrid(tile.Position + delta), tile.Size);

			foreach (AlgebraTile key in selectedTiles)
			{
				if (groupFloatingOrigins.TryGetValue(key, out Vector2 orig))
					groupFloatingOrigins[key] = ClampToBoard(SnapToGrid(orig + delta), key.Size);
			}

			floatingOrigin = SnapToGrid(floatingOrigin + delta);
			validatedBounds.Position += delta;
		}

		_lastGridRect = newGrid;
		EmitTelemetry();
		QueueRedraw();
	}

	public void ActivateHologramBlueprint()
	{
		showHologramBlueprint = true;
		SetNeutralBanner("Guía de Kiwi activada: rellena la silueta punteada verde sin dejar huecos.");
		AudioManager.PlaySfx("sfx_hint_hologram", 0.02f);
		QueueRedraw();
	}

	public void EmitTelemetry()
	{
		if (currentLevel == null)
			return;

		int curX2 = 0;
		int curX = 0;
		int curUnits = 0;
		bool hasLoaned = false;

		foreach (AlgebraTile t in tiles)
		{
			switch (t.Type)
			{
				case AlgebraTileType.XSquared:
					curX2++;
					break;
				case AlgebraTileType.NegativeXSquared:
					curX2--;
					break;
				case AlgebraTileType.X:
				case AlgebraTileType.NegativeX:
					curX += t.AreaSign;
					break;
				case AlgebraTileType.Unit:
					curUnits += t.AreaSign;
					break;
			}
			if (t.IsLoaned)
				hasLoaned = true;
		}

		Vector2 gridOrigin = GetGridRect().Position;
		bool noOverlaps = tiles.Count > 0 && !GeometryValidator.HasOverlaps(tiles);
		bool edgesCompat = tiles.Count > 0 && GeometryValidator.HasCompatibleEdges(tiles);
		bool x2CompactAndCorner = tiles.Count > 0 &&
								  GeometryValidator.IsXSquaredBlockCompact(tiles, UNITSIZE) &&
								  GeometryValidator.XSquaredTouchesCorner(tiles);
		bool rectComplete = tiles.Count > 0 &&
							GeometryValidator.FormsCompleteRectangle(tiles, UNITSIZE, gridOrigin) &&
							GeometryValidator.HasExpectedTiles(tiles, currentLevel);
		bool ready = noOverlaps && edgesCompat && rectComplete &&
					 GeometryValidator.ValidateAlgebraicArrangement(tiles, currentLevel, UNITSIZE, gridOrigin);

		TelemetryChanged?.Invoke(new BoardTelemetry(
			CurXSquared: curX2,
			ExpXSquared: currentLevel.ExpectedXSquared,
			CurX: curX,
			ExpX: currentLevel.ExpectedX,
			CurUnits: curUnits,
			ExpUnits: currentLevel.ExpectedUnits,
			NetLoanBalance: netLoanBalance,
			HasLoanedTiles: hasLoaned,
			NoOverlaps: noOverlaps,
			EdgesCompatible: edgesCompat,
			X2BlockValid: x2CompactAndCorner,
			RectangleComplete: rectComplete,
			IsValidated: constructionValidated,
			IsReadyForHarvest: ready));
	}

	private void InitializeGuidedTutorialForCurrentLevel()
	{
		if (GameManager.CurrentMode != GameMode.Story)
		{
			tutorialStep = 0;
			return;
		}

		if (currentLevelNumber is 1 or 16 or 26)
		{
			tutorialStep = 1;
			showHologramBlueprint = true;
			RefreshGuidedTutorialBanner();
		}
		else
		{
			tutorialStep = 0;
		}
	}

	private bool IsPuzzleReadyForHarvest()
	{
		if (tiles.Count == 0 || currentLevel == null)
			return false;

		Vector2 gridOrigin = GetGridRect().Position;
		return !GeometryValidator.HasOverlaps(tiles) &&
			   GeometryValidator.HasExpectedTiles(tiles, currentLevel) &&
			   GeometryValidator.HasCompatibleEdges(tiles) &&
			   GeometryValidator.FormsCompleteRectangle(tiles, UNITSIZE, gridOrigin) &&
			   GeometryValidator.ValidateAlgebraicArrangement(tiles, currentLevel, UNITSIZE, gridOrigin);
	}

	private void RefreshGuidedTutorialBanner()
	{
		if (tutorialStep <= 0 || constructionValidated)
			return;

		if (IsPuzzleReadyForHarvest())
		{
			tutorialStep = 0;
			showHologramBlueprint = false;
			SetSuccessBanner("¡Figura completada! Pulsa Comprobar Cosecha arriba a la derecha.");
			QueueRedraw();
			return;
		}

		switch (currentLevelNumber)
		{
			case 1:
				if (tutorialStep == 1)
					SetNeutralBanner("Guía Paso 1/2: Acopla las dos barras +x a los lados de +x² (haz doble clic en una barra para rotarla).");
				else if (tutorialStep == 2)
					SetNeutralBanner("Guía Paso 2/2: Coloca la unidad +1 en la esquina libre de la silueta para cerrar el cuadrado.");
				break;

			case 16:
				if (tutorialStep == 1)
					SetLoanBanner("Guía Paso 1/3: Como hay unidades negativas (-1), pide un Par Nulo (+x / -x) en el Puesto de Trueque a la derecha.");
				else if (tutorialStep == 2)
					SetLoanBanner("Guía Paso 2/3: Agrupa las barras +x en un lado de +x² y la barra -x en el otro lado.");
				else if (tutorialStep == 3)
					SetNeutralBanner("Guía Paso 3/3: Acopla las unidades -1 en la esquina restante y pulsa Comprobar Cosecha.");
				break;

			case 26:
				if (tutorialStep == 1)
					SetNeutralBanner("Guía Paso 1/2: Une las 2 piezas +x² lado a lado en la esquina formando un bloque de 2x por 1x.");
				else if (tutorialStep == 2)
					SetNeutralBanner("Guía Paso 2/2: Rodea el bloque 2x² con las barras +x y la unidad +1 para completar la silueta.");
				break;
		}
	}

	private void AdvanceGuidedTutorialOnAction(bool placedTile, bool rotatedTile, bool loanedNullPair)
	{
		if (tutorialStep <= 0 || constructionValidated)
			return;

		if (IsPuzzleReadyForHarvest())
		{
			tutorialStep = 0;
			showHologramBlueprint = false;
			SetSuccessBanner("¡Figura completada! Pulsa Comprobar Cosecha arriba a la derecha.");
			QueueRedraw();
			return;
		}

		if (currentLevelNumber == 1)
		{
			Rect2 bp = ComputeHologramBlueprintRect();
			int xBarsInside = 0;
			foreach (AlgebraTile t in tiles)
			{
				if (t.Type == AlgebraTileType.X && bp.Encloses(new Rect2(t.Position, t.Size)))
					xBarsInside++;
			}

			if (xBarsInside >= 2)
				tutorialStep = 2;

			RefreshGuidedTutorialBanner();
		}
		else if (currentLevelNumber == 16)
		{
			if (tutorialStep == 1 && loanedNullPair)
				tutorialStep = 2;
			else if (tutorialStep == 2 && placedTile)
				tutorialStep = 3;

			RefreshGuidedTutorialBanner();
		}
		else if (currentLevelNumber == 26)
		{
			if (tutorialStep == 1 && placedTile && GeometryValidator.IsXSquaredBlockCompact(tiles, UNITSIZE))
				tutorialStep = 2;

			RefreshGuidedTutorialBanner();
		}
	}

	private bool IsDialogueActive() =>
		ResolveUiNode<DialogueBox>("../../../DialogueBox", "DialogueBox")?.IsActive == true;

	private string BuildHeaderText()
	{
		string expr = BuildExpression();

		if (expressionLabel?.GetNodeOrNull<Label>("StageBadgeLabel") is Label stageBadge)
		{
			stageBadge.Text = GameManager.CurrentMode == GameMode.Endless
				? $"NIVEL {currentLevelNumber}  •  RACHA: {GameManager.EndlessStreak}"
				: $"NIVEL {currentLevelNumber} DE {GameManager.TotalStoryLevels}";

			return constructionValidated && !string.IsNullOrEmpty(horizontalFactor)
				? $"{expr}   =   ({horizontalFactor})({verticalFactor})"
				: expr;
		}

		return GameManager.CurrentMode == GameMode.Endless
			? $"NIVEL {currentLevelNumber} (Racha: {GameManager.EndlessStreak})  |  {expr}"
			: $"NIVEL {currentLevelNumber} DE {GameManager.TotalStoryLevels}:  {expr}";
	}

	private void ClearAllSelectionStates()
	{
		selectedTile = null;
		selectedTiles.Clear();
		groupFloatingOrigins.Clear();
		isFloating = false;
		isFloatingGroup = false;
		isBoxSelecting = false;
		groupAnchorTile = null;
		isHoveringRotateHandle = false;
	}

	private void GoToNextLevel()
	{
		if (IsDialogueActive() || !constructionValidated)
			return;

		if (!GameManager.AdvanceLevel())
		{
			SetSuccessBanner("¡Felicidades! Has completado los 30 niveles del Modo Historia.");
			nextLevelButton.Disabled = true;
			AudioManager.PlaySfx("sfx_campaign_finale", 0.01f);
			return;
		}

		AudioManager.PlayRandomVariant("sfx_next_level", 2, 0.008f);
		currentLevelNumber = GameManager.CurrentLevelNumber;
		ResolveUiNode<BiomeController>("../../../BiomeController", "BiomeController")
			?.ApplyForLevel(GameManager.CurrentMode, currentLevelNumber);
		GenerateTiles();
		expressionLabel.Text = BuildHeaderText();
		nextLevelButton.Disabled = true;
		ClearAllSelectionStates();
		if (tutorialStep <= 0)
			showHologramBlueprint = false;

		if (ResolveUiNode<DialogueBox>("../../../DialogueBox", "DialogueBox") is DialogueBox dialogue &&
			GameManager.TryGetStoryDialogue(currentLevelNumber, out DialogueLine[] lines))
		{
			dialogue.Play(lines, cinematic: true);
		}

		QueueRedraw();
	}

	private void DrawGrid()
	{
		BiomeProfile biome = BiomeController.ActiveProfile;
		Rect2 boardRect = new Rect2(Vector2.Zero, Size);
		Color parchment = biome.BoardParchmentColor;

		DrawRect(boardRect, new Color(parchment.R, parchment.G, parchment.B, 0.88f));

		Rect2 gridRect = GetGridRect();
		Color gridColor = WarmPasturePalette.SoilGridLine;

		int cols = (int)MathF.Round(gridRect.Size.X / UNITSIZE);
		int rows = (int)MathF.Round(gridRect.Size.Y / UNITSIZE);

		// Celda bajo el puntero (respuesta táctil sutil de la cuadrícula)
		if (!isBoxSelecting && !IsDialogueActive() &&
			_hoveredCell.X >= 0 && _hoveredCell.X < cols &&
			_hoveredCell.Y >= 0 && _hoveredCell.Y < rows)
		{
			Rect2 cellRect = new Rect2(
				gridRect.Position.X + _hoveredCell.X * UNITSIZE,
				gridRect.Position.Y + _hoveredCell.Y * UNITSIZE,
				UNITSIZE,
				UNITSIZE);
			DrawRect(cellRect, new Color(0.86f, 0.72f, 0.42f, 0.075f));
		}

		// Haz de luz solar diagonal lento y sutil sobre el pergamino
		float beamPhase = (_animClock % 9.0f) / 9.0f;
		float beamAlpha = 0.042f * MathF.Sin(beamPhase * Mathf.Pi);
		if (beamAlpha > 0.002f)
		{
			float spanW = gridRect.Size.X + 260f;
			float centerX = gridRect.Position.X - 130f + beamPhase * spanW;
			float halfW = 72f;
			float skew = 95f;
			float topY = gridRect.Position.Y;
			float botY = gridRect.End.Y;
			float minX = gridRect.Position.X;
			float maxX = gridRect.End.X;

			float tx0 = Mathf.Clamp(centerX - halfW, minX, maxX);
			float tx1 = Mathf.Clamp(centerX + halfW, minX, maxX);
			float bx1 = Mathf.Clamp(centerX + halfW - skew, minX, maxX);
			float bx0 = Mathf.Clamp(centerX - halfW - skew, minX, maxX);

			if (tx1 > tx0 || bx1 > bx0)
			{
				_sunbeamPoly[0] = new Vector2(tx0, topY);
				_sunbeamPoly[1] = new Vector2(tx1, topY);
				_sunbeamPoly[2] = new Vector2(bx1, botY);
				_sunbeamPoly[3] = new Vector2(bx0, botY);
				DrawColoredPolygon(_sunbeamPoly, new Color(1.0f, 0.97f, 0.84f, beamAlpha));
			}
		}

		for (int c = 0; c <= cols; c++)
		{
			float x = gridRect.Position.X + c * UNITSIZE;
			DrawLine(new Vector2(x, gridRect.Position.Y), new Vector2(x, gridRect.End.Y), gridColor, 1.0f);
		}

		for (int r = 0; r <= rows; r++)
		{
			float y = gridRect.Position.Y + r * UNITSIZE;
			DrawLine(new Vector2(gridRect.Position.X, y), new Vector2(gridRect.End.X, y), gridColor, 1.0f);
		}

		DrawRect(gridRect, new Color(biome.BoardBorderColor.R, biome.BoardBorderColor.G, biome.BoardBorderColor.B, 0.45f), false, 1.5f);
		DrawRect(boardRect, biome.BoardBorderColor, false, 4f);
	}

	private Vector2 SnapToGrid(Vector2 position)
	{
		Vector2 origin = GetGridRect().Position;
		float snappedX = origin.X + MathF.Round((position.X - origin.X) / UNITSIZE) * UNITSIZE;
		float snappedY = origin.Y + MathF.Round((position.Y - origin.Y) / UNITSIZE) * UNITSIZE;
		return new Vector2(snappedX, snappedY);
	}

	private Vector2 ClampToBoard(Vector2 position, Vector2 tileSize)
	{
		Rect2 gridRect = GetGridRect();
		float minX = gridRect.Position.X;
		float minY = gridRect.Position.Y;
		float maxX = MathF.Max(minX, gridRect.End.X - tileSize.X);
		float maxY = MathF.Max(minY, gridRect.End.Y - tileSize.Y);
		return new Vector2(
			Mathf.Clamp(position.X, minX, maxX),
			Mathf.Clamp(position.Y, minY, maxY));
	}

	/// <summary>
	/// Restringe el desplazamiento de todo un grupo seleccionado para que ninguna de sus piezas
	/// se salga del área útil de la cuadrícula.
	/// </summary>
	private Vector2 ClampGroupDelta(Vector2 rawDelta)
	{
		if (selectedTiles.Count == 0 || groupFloatingOrigins.Count == 0)
			return rawDelta;

		Rect2 gridRect = GetGridRect();
		float minAllowedDx = float.MinValue;
		float maxAllowedDx = float.MaxValue;
		float minAllowedDy = float.MinValue;
		float maxAllowedDy = float.MaxValue;

		foreach (AlgebraTile tile in selectedTiles)
		{
			if (!groupFloatingOrigins.TryGetValue(tile, out Vector2 origin))
				continue;

			minAllowedDx = MathF.Max(minAllowedDx, gridRect.Position.X - origin.X);
			maxAllowedDx = MathF.Min(maxAllowedDx, gridRect.End.X - tile.Size.X - origin.X);

			minAllowedDy = MathF.Max(minAllowedDy, gridRect.Position.Y - origin.Y);
			maxAllowedDy = MathF.Min(maxAllowedDy, gridRect.End.Y - tile.Size.Y - origin.Y);
		}

		return new Vector2(
			Mathf.Clamp(rawDelta.X, minAllowedDx, maxAllowedDx),
			Mathf.Clamp(rawDelta.Y, minAllowedDy, maxAllowedDy));
	}

	private bool CanPlaceGroup(Vector2 snappedDelta)
	{
		foreach (AlgebraTile moving in selectedTiles)
		{
			if (!groupFloatingOrigins.TryGetValue(moving, out Vector2 origin))
				return false;

			Vector2 targetPos = origin + snappedDelta;
			if (!IsInsideBoard(targetPos, moving.Size))
				return false;

			Rect2 targetRect = new Rect2(targetPos, moving.Size);
			foreach (AlgebraTile other in tiles)
			{
				if (selectedTiles.Contains(other))
					continue;

				if (targetRect.Intersects(new Rect2(other.Position, other.Size)))
					return false;
			}
		}
		return true;
	}

	private readonly List<AlgebraTile> _singlePlacementScratch = new(1);

	private bool CheckPlacementHasGoodSnap(IReadOnlyList<AlgebraTile> placedTiles, out Vector2 fxPoint)
	{
		fxPoint = placedTiles.Count > 0 ? placedTiles[0].Position + placedTiles[0].Size * 0.5f : Vector2.Zero;
		if (tiles.Count == 0 || GeometryValidator.HasOverlaps(tiles) || !GeometryValidator.HasCompatibleEdges(tiles))
			return false;

		bool bpActive = showHologramBlueprint && currentLevel != null;
		Rect2 bp = bpActive ? ComputeHologramBlueprintRect().Grow(1.5f) : default;

		foreach (AlgebraTile tile in placedTiles)
		{
			Rect2 tRect = new(tile.Position, tile.Size);
			bool tileIsX = tile.Type == AlgebraTileType.X || tile.Type == AlgebraTileType.NegativeX;

			foreach (AlgebraTile other in tiles)
			{
				if (other == tile)
					continue;

				Rect2 oRect = new(other.Position, other.Size);
				float ovY = MathF.Min(tRect.End.Y, oRect.End.Y) - MathF.Max(tRect.Position.Y, oRect.Position.Y);
				float ovX = MathF.Min(tRect.End.X, oRect.End.X) - MathF.Max(tRect.Position.X, oRect.Position.X);

				bool touchesRight = ovY > 4f && MathF.Abs(tRect.End.X - oRect.Position.X) <= 1.5f;
				bool touchesLeft = ovY > 4f && MathF.Abs(oRect.End.X - tRect.Position.X) <= 1.5f;
				bool touchesBottom = ovX > 4f && MathF.Abs(tRect.End.Y - oRect.Position.Y) <= 1.5f;
				bool touchesTop = ovX > 4f && MathF.Abs(oRect.End.Y - tRect.Position.Y) <= 1.5f;

				if (!touchesRight && !touchesLeft && !touchesBottom && !touchesTop)
					continue;

				bool otherIsX = other.Type == AlgebraTileType.X || other.Type == AlgebraTileType.NegativeX;
				if (tileIsX && otherIsX)
				{
					bool sameAxis = (tile.Size.Y > tile.Size.X) == (other.Size.Y > other.Size.X);
					if (sameAxis && tile.AreaSign != other.AreaSign)
						continue;
				}

				if (touchesRight)
					fxPoint = new Vector2(tRect.End.X, (MathF.Max(tRect.Position.Y, oRect.Position.Y) + MathF.Min(tRect.End.Y, oRect.End.Y)) * 0.5f);
				else if (touchesLeft)
					fxPoint = new Vector2(tRect.Position.X, (MathF.Max(tRect.Position.Y, oRect.Position.Y) + MathF.Min(tRect.End.Y, oRect.End.Y)) * 0.5f);
				else if (touchesBottom)
					fxPoint = new Vector2((MathF.Max(tRect.Position.X, oRect.Position.X) + MathF.Min(tRect.End.X, oRect.End.X)) * 0.5f, tRect.End.Y);
				else
					fxPoint = new Vector2((MathF.Max(tRect.Position.X, oRect.Position.X) + MathF.Min(tRect.End.X, oRect.End.X)) * 0.5f, tRect.Position.Y);

				return true;
			}

			if (bpActive && bp.Encloses(tRect))
			{
				fxPoint = tRect.GetCenter();
				return true;
			}
		}

		return false;
	}

	private void TriggerPlacementFeedback(IReadOnlyList<AlgebraTile> placedTiles)
	{
		foreach (AlgebraTile tile in placedTiles)
		{
			GetOrCreateAnim(tile, startPoppedIn: true).BounceElapsed = 0f;
		}

		bool goodSnap = CheckPlacementHasGoodSnap(placedTiles, out Vector2 fxPoint);
		if (goodSnap)
		{
			AudioManager.PlayRandomVariant("sfx_tile_snap", 4, 0.006f);
			Color snapCol = new Color("47A84A");
			Color sparkleCol = new Color("E8C547");
			foreach (AlgebraTile tile in placedTiles)
				SpawnGridRipple(new Rect2(tile.Position, tile.Size), snapCol, 0.36f);
			SpawnMoteBurst(fxPoint, snapCol, 5, 20f, 52f, 3.0f);
			SpawnMoteBurst(fxPoint, sparkleCol, 4, 24f, 64f, 2.6f);
		}
		else
		{
			AudioManager.PlayRandomVariant("sfx_tile_place", 4, 0.006f);
			Color soilCol = new Color("8D5B35");
			Color leafCol = new Color("74A84E");
			foreach (AlgebraTile tile in placedTiles)
			{
				Rect2 r = new(tile.Position, tile.Size);
				SpawnGridRipple(r, new Color(soilCol.R, soilCol.G, soilCol.B, 0.7f), 0.30f);
				SpawnMoteBurst(r.GetCenter(), soilCol, 4, 16f, 44f, 2.8f);
				SpawnMoteBurst(r.GetCenter(), leafCol, 2, 18f, 48f, 2.4f);
			}
		}
	}

	private bool TryPlaceFloatingGroup()
	{
		if (!isFloatingGroup || groupAnchorTile == null || !groupFloatingOrigins.TryGetValue(groupAnchorTile, out Vector2 anchorOrigin))
			return false;

		Vector2 snappedAnchor = SnapToGrid(groupAnchorTile.Position);
		Vector2 snappedDelta = snappedAnchor - anchorOrigin;

		if (CanPlaceGroup(snappedDelta))
		{
			foreach (AlgebraTile tile in selectedTiles)
			{
				if (groupFloatingOrigins.TryGetValue(tile, out Vector2 origin))
				{
					Vector2 finalPos = SnapToGrid(origin + snappedDelta);
					tile.Position = finalPos;
					groupFloatingOrigins[tile] = finalPos;
				}
			}

			isFloatingGroup = false;
			groupAnchorTile = null;
			constructionValidated = false;
			_hasUserMovedTiles = true;
			TriggerPlacementFeedback(selectedTiles);
			AdvanceGuidedTutorialOnAction(placedTile: true, rotatedTile: false, loanedNullPair: false);
			EmitTelemetry();
			QueueRedraw();
			return true;
		}

		AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
		SetErrorBanner("Aviso: Alguna pieza del grupo choca con otra o sale de la cuadrícula. Mueve el grupo a una zona libre.");
		QueueRedraw();
		return false;
	}

	private void CancelFloatingGroup()
	{
		if (!isFloatingGroup)
			return;

		foreach (AlgebraTile tile in selectedTiles)
		{
			if (groupFloatingOrigins.TryGetValue(tile, out Vector2 origin))
				tile.Position = origin;
		}

		isFloatingGroup = false;
		groupAnchorTile = null;
		AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
		EmitTelemetry();
		QueueRedraw();
	}

	private Vector2 GetRotateHandleCenter(AlgebraTile tile)
	{
		float centerX = tile.Position.X + tile.Size.X * 0.5f;
		float topY = tile.Position.Y - 12f;
		float handleY = topY >= 12f ? topY : tile.Position.Y + tile.Size.Y + 12f;
		return new Vector2(centerX, handleY);
	}

	private bool IsPointOnRotateHandle(Vector2 point, AlgebraTile tile)
	{
		if (tile == null || selectedTiles.Count > 1)
			return false;
		float hitRadius = RotateHandleRadius + 5.0f;
		return point.DistanceSquaredTo(GetRotateHandleCenter(tile)) <= hitRadius * hitRadius;
	}

	private bool TryPlaceFloatingTile()
	{
		if (selectedTile == null)
			return false;

		Vector2 snappedPosition = SnapToGrid(selectedTile.Position);
		if (IsInsideBoard(snappedPosition, selectedTile.Size) &&
			CanPlaceTile(selectedTile, snappedPosition, selectedTile.Size))
		{
			selectedTile.Position = snappedPosition;
			floatingOrigin = snappedPosition;
			isFloating = false;
			constructionValidated = false;
			_hasUserMovedTiles = true;
			_singlePlacementScratch.Clear();
			_singlePlacementScratch.Add(selectedTile);
			TriggerPlacementFeedback(_singlePlacementScratch);
			AdvanceGuidedTutorialOnAction(placedTile: true, rotatedTile: false, loanedNullPair: false);
			EmitTelemetry();
			QueueRedraw();
			return true;
		}

		AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
		SetErrorBanner("Aviso: Espacio ocupado o fuera de la cuadrícula. Mueve el ratón a un lugar libre y haz clic.");
		QueueRedraw();
		return false;
	}

	private void CancelFloatingTile()
	{
		if (!isFloating || selectedTile == null)
			return;

		selectedTile.Position = floatingOrigin;
		isFloating = false;
		isHoveringRotateHandle = false;
		AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
		EmitTelemetry();
		QueueRedraw();
	}

	private void RotateSelectedTile()
	{
		if (IsDialogueActive())
			return;

		if (selectedTiles.Count > 1)
		{
			SetNeutralBanner("Para rotar una pieza individual, haz clic directamente sobre ella.");
			return;
		}

		if (selectedTile == null)
			return;

		Vector2 newSize = new Vector2(selectedTile.Size.Y, selectedTile.Size.X);
		constructionValidated = false;
		_hasUserMovedTiles = true;
		TileVisualAnim rotAnim = GetOrCreateAnim(selectedTile, startPoppedIn: true);

		if (isFloating)
		{
			selectedTile.Rotate();
			rotAnim.VisualAngleRad -= Mathf.Pi * 0.5f;
			selectedTile.Position = ClampToBoard(selectedTile.Position, selectedTile.Size);
			dragOffset = -selectedTile.Size * 0.5f;
			AudioManager.PlayRandomVariant("sfx_tile_rotate", 4, 0.006f);
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		if (IsInsideBoard(selectedTile.Position, newSize) &&
			CanPlaceTile(selectedTile, selectedTile.Position, newSize))
		{
			selectedTile.Rotate();
			rotAnim.VisualAngleRad -= Mathf.Pi * 0.5f;
			rotAnim.BounceElapsed = 0f;
			floatingOrigin = selectedTile.Position;
			AudioManager.PlayRandomVariant("sfx_tile_rotate", 4, 0.006f);
			AdvanceGuidedTutorialOnAction(placedTile: false, rotatedTile: true, loanedNullPair: false);
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		Vector2 centeredSnap = SnapToGrid(selectedTile.Position + (selectedTile.Size - newSize) * 0.5f);
		if (IsInsideBoard(centeredSnap, newSize) &&
			CanPlaceTile(selectedTile, centeredSnap, newSize))
		{
			selectedTile.Rotate();
			rotAnim.VisualAngleRad -= Mathf.Pi * 0.5f;
			rotAnim.BounceElapsed = 0f;
			selectedTile.Position = centeredSnap;
			floatingOrigin = centeredSnap;
			AudioManager.PlayRandomVariant("sfx_tile_rotate", 4, 0.006f);
			AdvanceGuidedTutorialOnAction(placedTile: false, rotatedTile: true, loanedNullPair: false);
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		floatingOrigin = selectedTile.Position;
		selectedTile.Rotate();
		rotAnim.VisualAngleRad -= Mathf.Pi * 0.5f;
		selectedTile.Position = ClampToBoard(selectedTile.Position, selectedTile.Size);
		isFloating = true;
		dragOffset = -selectedTile.Size * 0.5f;
		AudioManager.PlayRandomVariant("sfx_tile_rotate", 4, 0.006f);
		SetNeutralBanner("Pieza rotada: mueve el ratón a un espacio libre y haz clic para colocarla.");
		EmitTelemetry();
		QueueRedraw();
	}

	private bool CanPlaceTile(AlgebraTile movingTile, Vector2 newPosition, Vector2 newSize)
	{
		Rect2 newRect = new Rect2(newPosition, newSize);

		foreach (AlgebraTile tile in tiles)
		{
			if (tile == movingTile)
				continue;

			Rect2 otherRect = new Rect2(tile.Position, tile.Size);
			if (newRect.Intersects(otherRect))
				return false;
		}

		return true;
	}

	private string BuildExpression()
	{
		int xSquared = currentLevel.ExpectedXSquared;
		int xCount = currentLevel.ExpectedX;
		int units = currentLevel.ExpectedUnits;

		string expression = xSquared switch
		{
			1 => "x²",
			-1 => "-x²",
			_ => $"{xSquared}x²"
		};

		if (xCount > 0)
			expression += xCount == 1 ? " + x" : $" + {xCount}x";
		else if (xCount < 0)
			expression += xCount == -1 ? " - x" : $" - {Math.Abs(xCount)}x";

		if (units > 0)
			expression += $" + {units}";
		else if (units < 0)
			expression += $" - {Math.Abs(units)}";

		return expression;
	}

	private void GenerateTiles(bool generateNewLevel = true)
	{
		tiles.Clear();
		_tileAnims.Clear();
		ClearAllSelectionStates();
		loanSlotIndex = 0;
		netLoanBalance = 0;
		_hasUserMovedTiles = false;

		if (generateNewLevel || currentLevel == null)
		{
			currentLevelNumber = GameManager.CurrentLevelNumber;
			currentLevel = GameManager.CreateCurrentLevel();
			streakRecordedForLevel = false;
		}

		Rect2 gridRect = GetGridRect();
		_lastGridRect = gridRect;

		int totalCols = Size.X >= 650f
			? Math.Max(12, (int)MathF.Round(gridRect.Size.X / UNITSIZE))
			: 16;
		int totalRows = Size.Y >= 340f
			? Math.Max(7, (int)MathF.Round(gridRect.Size.Y / UNITSIZE))
			: 9;

		int xSquaredCount = Math.Max(1, currentLevel.XSquaredTileCount);
		int maxXSqRows = Math.Max(1, totalRows / 3);
		int xSqCols = Math.Max(1, (xSquaredCount + maxXSqRows - 1) / maxXSqRows);
		float xSqSide = UNITSIZE * 3f;

		int xCount = currentLevel.XTileCount;
		bool negativeX = currentLevel.ExpectedX < 0;
		int maxXRows = Math.Max(4, totalRows - 1);
		int xCols = xCount > 0 ? Math.Max(1, (xCount + maxXRows - 1) / maxXRows) : 0;

		int unitCount = currentLevel.UnitTileCount;
		bool negativeUnits = currentLevel.ExpectedUnits < 0;
		int unitSpanCols = unitCount > 0 ? Math.Min(5, unitCount) : 0;

		int xSpanCols = xCount > 0 ? 1 + (xCols - 1) * 4 + 3 : 0;
		int unitGapCols = unitCount > 0 ? 1 : 0;
		int clusterCols = xSqCols * 3 + xSpanCols + unitGapCols + unitSpanCols;

		int bpCols = 3 * currentLevel.Alpha + Math.Abs(currentLevel.FactorA);
		int maxSafeStartCol = Math.Max(1, totalCols - Math.Max(clusterCols, bpCols));
		int startCol = Math.Clamp((totalCols - clusterCols) / 2, 1, maxSafeStartCol);

		int xSqRowsUsed = Math.Min(maxXSqRows, xSquaredCount) * 3;
		int xRowsUsed = xCount > 0 ? Math.Min(maxXRows, xCount) : 0;
		int unitRowsUsed = unitCount > 0 ? (unitCount + 4) / 5 : 0;
		int maxClusterRows = Math.Max(xSqRowsUsed, Math.Max(xRowsUsed, unitRowsUsed));
		int startRow = (maxClusterRows + 2 <= totalRows) ? 1 : 0;

		float originX = gridRect.Position.X + startCol * UNITSIZE;
		float originY = gridRect.Position.Y + startRow * UNITSIZE;

		for (int i = 0; i < xSquaredCount; i++)
		{
			Vector2 pos = new Vector2(
				originX + (i / maxXSqRows) * xSqSide,
				originY + (i % maxXSqRows) * xSqSide
			);

			AlgebraTile sqTile = TileSignFactory.CreatePositiveXSquared(
				pos,
				new Vector2(xSqSide, xSqSide)
			);
			tiles.Add(sqTile);
			GetOrCreateAnim(sqTile, MathF.Min(0.18f, (tiles.Count - 1) * 0.018f), startPoppedIn: false);
		}

		float xStartX = originX + xSqCols * xSqSide + UNITSIZE;

		for (int i = 0; i < xCount; i++)
		{
			Vector2 position = new Vector2(
				xStartX + (i / maxXRows) * (UNITSIZE * 4f),
				originY + (i % maxXRows) * UNITSIZE
			);

			Vector2 size = new Vector2(UNITSIZE * 3f, UNITSIZE);

			AlgebraTile xTile = negativeX
				? TileSignFactory.CreateNegativeX(position, size)
				: TileSignFactory.CreatePositiveX(position, size);

			tiles.Add(xTile);
			GetOrCreateAnim(xTile, MathF.Min(0.18f, (tiles.Count - 1) * 0.018f), startPoppedIn: false);
		}

		float unitStartX = xCount > 0
			? xStartX + ((xCols - 1) * 4 + 4) * UNITSIZE
			: xStartX;

		for (int i = 0; i < unitCount; i++)
		{
			Vector2 position = new Vector2(
				unitStartX + (i % 5) * UNITSIZE,
				originY + (i / 5) * UNITSIZE
			);

			Vector2 size = new Vector2(UNITSIZE, UNITSIZE);

			AlgebraTile unitTile = negativeUnits
				? TileSignFactory.CreateNegativeUnit(position, size)
				: TileSignFactory.CreatePositiveUnit(position, size);

			tiles.Add(unitTile);
			GetOrCreateAnim(unitTile, MathF.Min(0.18f, (tiles.Count - 1) * 0.018f), startPoppedIn: false);
		}

		constructionValidated = false;
		horizontalFactor = "";
		verticalFactor = "";
		expressionLabel.Text = BuildHeaderText();
		SetNeutralBanner("Construye un rectángulo cerrado con las piezas (puedes arrastrar en vacío para seleccionar varias).");
		InitializeGuidedTutorialForCurrentLevel();
		EmitTelemetry();
		QueueRedraw();
	}

	private bool IsInsideBoard(Vector2 position, Vector2 tileSize)
	{
		Rect2 tileRect = new Rect2(position, tileSize);
		Rect2 gridRect = GetGridRect();
		Rect2 expandedGrid = gridRect.Grow(0.5f);
		return expandedGrid.Encloses(tileRect);
	}

	private void SetStatusBanner(string message, Color bgColor, Color borderColor, Color textColor)
	{
		instructionsLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		instructionsLabel.Text = message;
		instructionsLabel.AddThemeColorOverride("font_color", textColor);

		if (instructionsLabel.GetThemeStylebox("normal") is StyleBoxFlat box)
		{
			StyleBoxFlat copy = (StyleBoxFlat)box.Duplicate();
			copy.BgColor = bgColor;
			copy.BorderColor = borderColor;
			copy.BorderWidthLeft = 3;
			copy.BorderWidthTop = 3;
			copy.BorderWidthRight = 3;
			copy.BorderWidthBottom = 4;
			instructionsLabel.AddThemeStyleboxOverride("normal", copy);
		}
	}

	private void SetNeutralBanner(string message) => SetStatusBanner(
		message,
		WarmPasturePalette.NeutralBannerBg,
		WarmPasturePalette.NeutralBannerBorder,
		WarmPasturePalette.NeutralBannerText);

	private void SetErrorBanner(string message) => SetStatusBanner(
		message,
		WarmPasturePalette.ErrorBannerBg,
		WarmPasturePalette.ErrorBannerBorder,
		WarmPasturePalette.ErrorBannerText);

	private void SetSuccessBanner(string message) => SetStatusBanner(
		message,
		WarmPasturePalette.SuccessBannerBg,
		WarmPasturePalette.SuccessBannerBorder,
		WarmPasturePalette.SuccessBannerText);

	private void SetLoanBanner(string message) => SetStatusBanner(
		message,
		WarmPasturePalette.LoanBannerBg,
		WarmPasturePalette.LoanBannerBorder,
		WarmPasturePalette.LoanBannerText);

	private void ValidateConstruction()
	{
		if (IsDialogueActive())
			return;

		if (isFloatingGroup)
		{
			if (!TryPlaceFloatingGroup())
				return;
		}
		else if (isFloating && selectedTile != null)
		{
			if (!TryPlaceFloatingTile())
				return;
		}

		constructionValidated = false;

		if (GeometryValidator.HasOverlaps(tiles))
		{
			AudioManager.PlayRandomVariant("sfx_check_error", 2, 0.008f);
			SetErrorBanner("Diagnóstico: Hay piezas encimadas unas sobre otras. Coloca cada pieza en celdas libres.");
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		if (!GeometryValidator.HasCompatibleEdges(tiles))
		{
			AudioManager.PlayRandomVariant("sfx_check_error", 2, 0.008f);
			SetErrorBanner("Diagnóstico de signos: Una unidad tiene un borde verde (+) tocando un borde rojo (-). Haz doble clic en la unidad con costura roja punteada para rotarla.");
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		if (!GeometryValidator.HasExpectedTiles(tiles, currentLevel))
		{
			AudioManager.PlayRandomVariant("sfx_check_error", 2, 0.008f);
			SetErrorBanner(
				netLoanBalance != 0
					? $"Diagnóstico de trueque: El préstamo con Mr. Puffs está desbalanceado ({netLoanBalance:+#;-#;0}x). Los préstamos deben sumar cero (+x con -x)."
					: "Diagnóstico algebraico: La suma de las piezas no coincide con el polinomio objetivo.");
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		Vector2 gridOrigin = GetGridRect().Position;

		if (!GeometryValidator.FormsCompleteRectangle(
			tiles,
			UNITSIZE,
			gridOrigin))
		{
			AudioManager.PlayRandomVariant("sfx_check_error", 2, 0.008f);
			if (currentLevel.ExpectedUnits < 0 && !tiles.Exists(t => t.IsLoaned))
				SetErrorBanner("Diagnóstico de Par Nulo: Como las unidades son negativas, pide un Par Nulo (+x / -x) en el Puesto de Trueque a la derecha para completar los lados.");
			else
				SetErrorBanner("Diagnóstico geométrico: Todavía quedan huecos vacíos o bordes irregulares. Todas las piezas deben formar un único rectángulo cerrado.");
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		if (!GeometryValidator.IsXSquaredBlockCompact(tiles, UNITSIZE))
		{
			AudioManager.PlayRandomVariant("sfx_check_error", 2, 0.008f);
			SetErrorBanner($"Diagnóstico cuadrático: Une las {currentLevel.ExpectedXSquared} piezas +x² formando un bloque rectangular compacto de {currentLevel.Alpha}x por {currentLevel.Beta}x.");
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		if (!GeometryValidator.XSquaredTouchesCorner(tiles))
		{
			AudioManager.PlayRandomVariant("sfx_check_error", 2, 0.008f);
			SetErrorBanner("Diagnóstico de estructura: El bloque +x² debe estar anclado en una de las cuatro esquinas del rectángulo.");
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		if (!TryCalculateFactors(out string horizontal, out string vertical))
		{
			AudioManager.PlayRandomVariant("sfx_check_error", 2, 0.008f);
			SetErrorBanner("Diagnóstico de franjas: No mezcles piezas +x (zanahorias) y -x (yucas) en el mismo lado; agrupa cada signo en su propia franja.");
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		bool isValid = GeometryValidator.ValidateAlgebraicArrangement(
			tiles,
			currentLevel,
			UNITSIZE,
			gridOrigin);

		if (!isValid)
		{
			AudioManager.PlayRandomVariant("sfx_check_error", 2, 0.008f);
			SetErrorBanner("Diagnóstico de alineación: Alinea las barras X con los lados del bloque +x² y agrupa las unidades en la esquina opuesta.");
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		horizontalFactor = horizontal;
		verticalFactor = vertical;
		constructionValidated = true;
		showHologramBlueprint = false;
		tutorialStep = 0;
		ClearAllSelectionStates();

		if (!streakRecordedForLevel)
		{
			streakRecordedForLevel = true;
			GameManager.RecordHarvestSuccess();
		}

		foreach (AlgebraTile tile in tiles)
		{
			TileVisualAnim anim = GetOrCreateAnim(tile, startPoppedIn: true);
			int colOffset = Math.Max(0, (int)MathF.Round((tile.Position.X - validatedBounds.Position.X) / UNITSIZE));
			anim.BounceElapsed = -(colOffset * 0.045f);
		}
		SpawnGridRipple(validatedBounds, new Color("28B835"), 0.52f);
		SpawnMoteBurst(validatedBounds.GetCenter(), new Color("E8C547"), 14, 32f, 112f, 3.6f);
		SpawnMoteBurst(validatedBounds.GetCenter(), new Color("47A84A"), 10, 26f, 96f, 3.2f);

		expressionLabel.Text = BuildHeaderText();
		AudioManager.PlayRandomVariant("sfx_harvest_success", 3, 0.008f);
		SetSuccessBanner($"¡Cosecha perfecta! Factores descubiertos: ({horizontal})({vertical})");
		nextLevelButton.Disabled = false;
		EmitTelemetry();
		QueueRedraw();
	}

	private void OnResetButtonPressed()
	{
		if (IsDialogueActive())
			return;

		AudioManager.PlaySfx("sfx_board_reset", 0.03f);
		GenerateTiles(false);
		ClearAllSelectionStates();
		constructionValidated = false;
		horizontalFactor = "";
		verticalFactor = "";
		nextLevelButton.Disabled = true;
		EmitTelemetry();
		QueueRedraw();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (IsDialogueActive())
			return;

		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
		{
			if (keyEvent.Keycode == Key.R)
				RotateSelectedTile();
			else if (keyEvent.Keycode == Key.Escape)
			{
				if (isFloatingGroup)
					CancelFloatingGroup();
				else if (isFloating)
					CancelFloatingTile();
				else
				{
					ClearAllSelectionStates();
					QueueRedraw();
				}
			}
			else if (keyEvent.Keycode == Key.Pageup)
				JumpToLevelOffset(1);
			else if (keyEvent.Keycode == Key.Pagedown)
				JumpToLevelOffset(-1);
			else if (keyEvent.Keycode == Key.F6)
				JumpToLevelOffset(5);
			else if (keyEvent.Keycode == Key.F7)
				JumpToLevelOffset(26 - currentLevelNumber);
		}
	}

	private void JumpToLevelOffset(int delta)
	{
		GameManager.JumpToLevel(currentLevelNumber + delta);
		currentLevelNumber = GameManager.CurrentLevelNumber;
		ResolveUiNode<BiomeController>("../../../BiomeController", "BiomeController")
			?.ApplyForLevel(GameManager.CurrentMode, currentLevelNumber);
		GenerateTiles();
		nextLevelButton.Disabled = true;
		ClearAllSelectionStates();
		if (tutorialStep <= 0)
			showHologramBlueprint = false;

		if (ResolveUiNode<DialogueBox>("../../../DialogueBox", "DialogueBox") is DialogueBox dialogue &&
			GameManager.TryGetStoryDialogue(currentLevelNumber, out DialogueLine[] lines))
		{
			dialogue.Play(lines, cinematic: true);
		}

		QueueRedraw();
	}

	private T ResolveUiNode<T>(string relativePath, string fallbackName) where T : Node
	{
		if (GetNodeOrNull<T>(relativePath) is T direct)
			return direct;
		return GetTree().CurrentScene?.FindChild(fallbackName, true, false) as T;
	}

	public override void _Ready()
	{
		expressionLabel = ResolveUiNode<Label>("../ExpressionLabel", "ExpressionLabel");
		instructionsLabel = ResolveUiNode<Label>("../InstructionsLabel", "InstructionsLabel");
		nextLevelButton = ResolveUiNode<Button>("../Buttons/NextLevelButton", "NextLevelButton");
		resetLevelButton = ResolveUiNode<Button>("../Buttons/ResetButton", "ResetButton");
		Button rotateBtn = ResolveUiNode<Button>("../Buttons/RotateButton", "RotateButton");
		Button checkBtn = ResolveUiNode<Button>("../Buttons/CheckButton", "CheckButton");

		loanNullPairButton = ResolveUiNode<Button>("../../LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanNullPairButton", "LoanNullPairButton");
		loanPositiveXButton = ResolveUiNode<Button>("../../LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanPositiveXButton", "LoanPositiveXButton");
		loanNegativeXButton = ResolveUiNode<Button>("../../LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanNegativeXButton", "LoanNegativeXButton");
		returnLoansButton = ResolveUiNode<Button>("../../LoanDrawerRoot/DrawerPanel/VBoxContainer/ReturnLoansButton", "ReturnLoansButton");

		if (loanNullPairButton != null)
			loanNullPairButton.Pressed += LoanNullPair;
		if (loanPositiveXButton != null)
			loanPositiveXButton.Pressed += LoanPositiveX;
		if (loanNegativeXButton != null)
			loanNegativeXButton.Pressed += LoanNegativeX;
		if (returnLoansButton != null)
			returnLoansButton.Pressed += ReturnLoanedTiles;

		GenerateTiles();

		Resized += OnBoardResized;
		MouseExited += () =>
		{
			_hoveredTile = null;
			_hoveredCell = new Vector2I(-1, -1);
		};

		nextLevelButton.Pressed += GoToNextLevel;
		nextLevelButton.Disabled = true;
		resetLevelButton.Pressed += OnResetButtonPressed;
		if (rotateBtn != null)
			rotateBtn.Pressed += RotateSelectedTile;
		if (checkBtn != null)
			checkBtn.Pressed += ValidateConstruction;

		QueueRedraw();
	}

	private void DrawTileEdges(AlgebraTile tile, Vector2 tileOrigin, float alphaMul = 1.0f)
	{
		float thickness = tile.Type == AlgebraTileType.Unit ? 2.8f : 2.3f;
		const float inset = 3.5f;
		float cornerTrimH = MathF.Min(10f, tile.Size.X * 0.16f);
		float cornerTrimV = MathF.Min(10f, tile.Size.Y * 0.16f);

		Color topColor = WarmPasturePalette.GetEdgeColor(WarmPasturePalette.GetEffectiveEdgeSign(tile, "Top"));
		Color bottomColor = WarmPasturePalette.GetEdgeColor(WarmPasturePalette.GetEffectiveEdgeSign(tile, "Bottom"));
		Color leftColor = WarmPasturePalette.GetEdgeColor(WarmPasturePalette.GetEffectiveEdgeSign(tile, "Left"));
		Color rightColor = WarmPasturePalette.GetEdgeColor(WarmPasturePalette.GetEffectiveEdgeSign(tile, "Right"));

		topColor.A *= alphaMul;
		bottomColor.A *= alphaMul;
		leftColor.A *= alphaMul;
		rightColor.A *= alphaMul;

		DrawLine(
			tileOrigin + new Vector2(cornerTrimH, inset),
			tileOrigin + new Vector2(tile.Size.X - cornerTrimH, inset),
			topColor,
			thickness);

		DrawLine(
			tileOrigin + new Vector2(cornerTrimH, tile.Size.Y - inset),
			tileOrigin + new Vector2(tile.Size.X - cornerTrimH, tile.Size.Y - inset),
			bottomColor,
			thickness);

		DrawLine(
			tileOrigin + new Vector2(inset, cornerTrimV),
			tileOrigin + new Vector2(inset, tile.Size.Y - cornerTrimV),
			leftColor,
			thickness);

		DrawLine(
			tileOrigin + new Vector2(tile.Size.X - inset, cornerTrimV),
			tileOrigin + new Vector2(tile.Size.X - inset, tile.Size.Y - cornerTrimV),
			rightColor,
			thickness);
	}

	private void DrawGlowingSeam(Vector2 start, Vector2 end, Color seamColor)
	{
		DrawLine(start, end, new Color(seamColor.R, seamColor.G, seamColor.B, 0.25f), 7f);
		DrawLine(start, end, new Color(seamColor.R, seamColor.G, seamColor.B, 0.85f), 3.2f);
	}

	private void DrawSegmentedSeam(Vector2 start, Vector2 end, Color seamColor)
	{
		DrawLine(start, end, new Color(seamColor.R, seamColor.G, seamColor.B, 0.18f), 6.5f);
		float length = start.DistanceTo(end);
		if (length < 1f)
			return;

		Vector2 dir = (end - start) / length;
		const float dashLen = 6f;
		const float gapLen = 5f;
		for (float d = 0f; d < length; d += dashLen + gapLen)
		{
			float segEnd = MathF.Min(length, d + dashLen);
			DrawLine(start + dir * d, start + dir * segEnd, seamColor, 3.2f);
		}
	}

	private void DrawRestingConflictSeams()
	{
		const float tol = 1.5f;
		for (int i = 0; i < tiles.Count; i++)
		{
			AlgebraTile a = tiles[i];
			if ((isFloating && a == selectedTile) || (isFloatingGroup && selectedTiles.Contains(a)))
				continue;

			Rect2 rectA = new Rect2(a.Position, a.Size);
			for (int j = i + 1; j < tiles.Count; j++)
			{
				AlgebraTile b = tiles[j];
				if ((isFloating && b == selectedTile) || (isFloatingGroup && selectedTiles.Contains(b)))
					continue;

				bool involvesUnit = a.Type == AlgebraTileType.Unit || b.Type == AlgebraTileType.Unit;
				if (!involvesUnit)
					continue;

				Rect2 rectB = new Rect2(b.Position, b.Size);

				float overlapY = MathF.Min(rectA.End.Y, rectB.End.Y) - MathF.Max(rectA.Position.Y, rectB.Position.Y);
				float overlapX = MathF.Min(rectA.End.X, rectB.End.X) - MathF.Max(rectA.Position.X, rectB.Position.X);

				if (overlapY > tol)
				{
					float y0 = MathF.Max(rectA.Position.Y, rectB.Position.Y);
					float y1 = MathF.Min(rectA.End.Y, rectB.End.Y);
					if (MathF.Abs(rectA.End.X - rectB.Position.X) <= tol)
					{
						if (WarmPasturePalette.GetEffectiveEdgeSign(a, "Right") != WarmPasturePalette.GetEffectiveEdgeSign(b, "Left"))
							DrawSegmentedSeam(new Vector2(rectA.End.X, y0), new Vector2(rectA.End.X, y1), WarmPasturePalette.MagneticSeamConflict);
					}
					else if (MathF.Abs(rectB.End.X - rectA.Position.X) <= tol)
					{
						if (WarmPasturePalette.GetEffectiveEdgeSign(b, "Right") != WarmPasturePalette.GetEffectiveEdgeSign(a, "Left"))
							DrawSegmentedSeam(new Vector2(rectA.Position.X, y0), new Vector2(rectA.Position.X, y1), WarmPasturePalette.MagneticSeamConflict);
					}
				}

				if (overlapX > tol)
				{
					float x0 = MathF.Max(rectA.Position.X, rectB.Position.X);
					float x1 = MathF.Min(rectA.End.X, rectB.End.X);
					if (MathF.Abs(rectA.End.Y - rectB.Position.Y) <= tol)
					{
						if (WarmPasturePalette.GetEffectiveEdgeSign(a, "Bottom") != WarmPasturePalette.GetEffectiveEdgeSign(b, "Top"))
							DrawSegmentedSeam(new Vector2(x0, rectA.End.Y), new Vector2(x1, rectA.End.Y), WarmPasturePalette.MagneticSeamConflict);
					}
					else if (MathF.Abs(rectB.End.Y - rectA.Position.Y) <= tol)
					{
						if (WarmPasturePalette.GetEffectiveEdgeSign(b, "Bottom") != WarmPasturePalette.GetEffectiveEdgeSign(a, "Top"))
							DrawSegmentedSeam(new Vector2(x0, rectA.Position.Y), new Vector2(x1, rectA.Position.Y), WarmPasturePalette.MagneticSeamConflict);
					}
				}
			}
		}
	}

	private void DrawMagneticProximitySeams()
	{
		if (!isFloating || selectedTile == null)
			return;

		Vector2 snappedPos = SnapToGrid(selectedTile.Position);
		Rect2 candRect = new Rect2(snappedPos, selectedTile.Size);
		const float proximityRange = 4f;
		const float minOverlap = 6f;

		foreach (AlgebraTile other in tiles)
		{
			if (other == selectedTile)
				continue;

			Rect2 otherRect = new Rect2(other.Position, other.Size);
			float overlapY = MathF.Min(candRect.End.Y, otherRect.End.Y) - MathF.Max(candRect.Position.Y, otherRect.Position.Y);
			float overlapX = MathF.Min(candRect.End.X, otherRect.End.X) - MathF.Max(candRect.Position.X, otherRect.Position.X);

			string edgeSelf = null;
			string edgeOther = null;
			Vector2 seamStart = Vector2.Zero;
			Vector2 seamEnd = Vector2.Zero;

			if (overlapY > minOverlap)
			{
				float distRightToLeft = MathF.Abs(candRect.End.X - otherRect.Position.X);
				float distLeftToRight = MathF.Abs(otherRect.End.X - candRect.Position.X);
				if (distRightToLeft <= proximityRange && distRightToLeft <= distLeftToRight)
				{
					edgeSelf = "Right";
					edgeOther = "Left";
					float seamX = (candRect.End.X + otherRect.Position.X) * 0.5f;
					seamStart = new Vector2(seamX, MathF.Max(candRect.Position.Y, otherRect.Position.Y));
					seamEnd = new Vector2(seamX, MathF.Min(candRect.End.Y, otherRect.End.Y));
				}
				else if (distLeftToRight <= proximityRange)
				{
					edgeSelf = "Left";
					edgeOther = "Right";
					float seamX = (candRect.Position.X + otherRect.End.X) * 0.5f;
					seamStart = new Vector2(seamX, MathF.Max(candRect.Position.Y, otherRect.Position.Y));
					seamEnd = new Vector2(seamX, MathF.Min(candRect.End.Y, otherRect.End.Y));
				}
			}

			if (edgeSelf == null && overlapX > minOverlap)
			{
				float distBottomToTop = MathF.Abs(candRect.End.Y - otherRect.Position.Y);
				float distTopToBottom = MathF.Abs(otherRect.End.Y - candRect.Position.Y);
				if (distBottomToTop <= proximityRange && distBottomToTop <= distTopToBottom)
				{
					edgeSelf = "Bottom";
					edgeOther = "Top";
					float seamY = (candRect.End.Y + otherRect.Position.Y) * 0.5f;
					seamStart = new Vector2(MathF.Max(candRect.Position.X, otherRect.Position.X), seamY);
					seamEnd = new Vector2(MathF.Min(candRect.End.X, otherRect.End.X), seamY);
				}
				else if (distTopToBottom <= proximityRange)
				{
					edgeSelf = "Top";
					edgeOther = "Bottom";
					float seamY = (candRect.Position.Y + otherRect.End.Y) * 0.5f;
					seamStart = new Vector2(MathF.Max(candRect.Position.X, otherRect.Position.X), seamY);
					seamEnd = new Vector2(MathF.Min(candRect.End.X, otherRect.End.X), seamY);
				}
			}

			if (edgeSelf == null)
				continue;

			EdgeSign signSelf = WarmPasturePalette.GetEffectiveEdgeSign(selectedTile, edgeSelf);
			EdgeSign signOther = WarmPasturePalette.GetEffectiveEdgeSign(other, edgeOther);
			bool involvesUnit = selectedTile.Type == AlgebraTileType.Unit || other.Type == AlgebraTileType.Unit;
			bool bothX = (selectedTile.Type == AlgebraTileType.X || selectedTile.Type == AlgebraTileType.NegativeX) &&
						 (other.Type == AlgebraTileType.X || other.Type == AlgebraTileType.NegativeX);

			if (involvesUnit)
			{
				if (signSelf == signOther)
					DrawGlowingSeam(seamStart, seamEnd, WarmPasturePalette.MagneticSeamMatch);
				else
					DrawSegmentedSeam(seamStart, seamEnd, WarmPasturePalette.MagneticSeamConflict);
			}
			else if (bothX && selectedTile.AreaSign != other.AreaSign)
			{
				DrawSegmentedSeam(seamStart, seamEnd, WarmPasturePalette.LoanBannerBorder);
			}
			else
			{
				DrawGlowingSeam(seamStart, seamEnd, WarmPasturePalette.MagneticSeamMatch);
			}
		}
	}

	private void DrawRotateHandle(AlgebraTile tile)
	{
		Vector2 handleCenter = GetRotateHandleCenter(tile);

		float bgAlpha = isHoveringRotateHandle ? 0.72f : 0.36f;
		float iconAlpha = isHoveringRotateHandle ? 0.95f : 0.68f;

		DrawCircle(handleCenter, RotateHandleRadius, new Color(1.0f, 0.97f, 0.90f, bgAlpha));

		const float arrowRadius = 5.0f;
		const float startAngle = -Mathf.Pi * 0.65f;
		const float endAngle = Mathf.Pi * 0.72f;
		Color arrowColor = new Color(0.24f, 0.17f, 0.11f, iconAlpha);

		DrawArc(handleCenter, arrowRadius, startAngle, endAngle, 18, arrowColor, 1.8f);

		Vector2 arcEnd = handleCenter + new Vector2(Mathf.Cos(endAngle), Mathf.Sin(endAngle)) * arrowRadius;
		Vector2 tangent = new Vector2(-Mathf.Sin(endAngle), Mathf.Cos(endAngle));
		Vector2 normal = new Vector2(Mathf.Cos(endAngle), Mathf.Sin(endAngle));
		Vector2 tip = arcEnd + tangent * 3.2f;
		Vector2 wingOuter = arcEnd - tangent * 1.8f + normal * 2.8f;
		Vector2 wingInner = arcEnd - tangent * 1.8f - normal * 2.8f;
		DrawColoredPolygon(new Vector2[] { tip, wingOuter, wingInner }, arrowColor);
	}

	private Rect2 ComputeHologramBlueprintRect()
	{
		Rect2 gridRect = GetGridRect();
		if (currentLevel == null)
			return new Rect2(gridRect.Position, new Vector2(UNITSIZE * 4f, UNITSIZE * 4f));

		float widthPx = (3 * currentLevel.Alpha + Math.Abs(currentLevel.FactorA)) * UNITSIZE;
		float heightPx = (3 * currentLevel.Beta + Math.Abs(currentLevel.FactorB)) * UNITSIZE;

		Vector2 anchor = gridRect.Position;
		float minSqX = float.MaxValue;
		float minSqY = float.MaxValue;
		bool foundSq = false;

		foreach (AlgebraTile tile in tiles)
		{
			if (tile.Type == AlgebraTileType.XSquared || tile.Type == AlgebraTileType.NegativeXSquared)
			{
				minSqX = MathF.Min(minSqX, tile.Position.X);
				minSqY = MathF.Min(minSqY, tile.Position.Y);
				foundSq = true;
			}
		}

		if (foundSq)
		{
			Vector2 snappedSq = SnapToGrid(new Vector2(minSqX, minSqY));
			if (snappedSq.X + widthPx <= gridRect.End.X + 1f && snappedSq.Y + heightPx <= gridRect.End.Y + 1f)
				anchor = snappedSq;
		}

		return new Rect2(anchor, new Vector2(widthPx, heightPx));
	}

	private void DrawDashedLineSegment(Vector2 start, Vector2 end, Color color, float width, float dash = 10f, float gap = 6f)
	{
		float len = start.DistanceTo(end);
		if (len < 1f)
			return;

		Vector2 dir = (end - start) / len;
		for (float d = 0f; d < len; d += dash + gap)
		{
			float segEnd = MathF.Min(len, d + dash);
			DrawLine(start + dir * d, start + dir * segEnd, color, width);
		}
	}

	private void DrawHologramBlueprint()
	{
		if (!showHologramBlueprint || constructionValidated || currentLevel == null)
			return;

		Rect2 bp = ComputeHologramBlueprintRect();
		Color fillCol = new Color(0.22f, 0.66f, 0.28f, 0.08f);
		Color dashCol = new Color(0.16f, 0.56f, 0.22f, 0.58f);
		Color cornerCol = new Color(0.12f, 0.46f, 0.18f, 0.78f);

		DrawRect(bp, fillCol);

		Vector2 tl = bp.Position;
		Vector2 tr = new Vector2(bp.End.X, bp.Position.Y);
		Vector2 bl = new Vector2(bp.Position.X, bp.End.Y);
		Vector2 br = bp.End;

		DrawDashedLineSegment(tl, tr, dashCol, 2.5f);
		DrawDashedLineSegment(tr, br, dashCol, 2.5f);
		DrawDashedLineSegment(br, bl, dashCol, 2.5f);
		DrawDashedLineSegment(bl, tl, dashCol, 2.5f);

		const float arm = 12f;
		const float cornerW = 3.5f;
		DrawLine(tl, tl + new Vector2(arm, 0), cornerCol, cornerW);
		DrawLine(tl, tl + new Vector2(0, arm), cornerCol, cornerW);
		DrawLine(tr, tr + new Vector2(-arm, 0), cornerCol, cornerW);
		DrawLine(tr, tr + new Vector2(0, arm), cornerCol, cornerW);
		DrawLine(bl, bl + new Vector2(arm, 0), cornerCol, cornerW);
		DrawLine(bl, bl + new Vector2(0, -arm), cornerCol, cornerW);
		DrawLine(br, br + new Vector2(-arm, 0), cornerCol, cornerW);
		DrawLine(br, br + new Vector2(0, -arm), cornerCol, cornerW);
	}

	public override void _Draw()
	{
		DrawGrid();
		DrawHologramBlueprint();

		Font eqFont = WarmPasturePalette.GetEquationFont() ?? ThemeDB.FallbackFont;
		float pulse = 0.5f + 0.5f * MathF.Sin((float)Time.GetTicksMsec() * 0.0045f);

		// Previsualización de grupo en cuadrícula (cuando se mueven varias piezas juntas)
		if (isFloatingGroup && groupAnchorTile != null && groupFloatingOrigins.TryGetValue(groupAnchorTile, out Vector2 anchorOrig))
		{
			Vector2 snappedDelta = SnapToGrid(groupAnchorTile.Position) - anchorOrig;
			bool canPlaceAll = CanPlaceGroup(snappedDelta);

			Color previewFill = canPlaceAll
				? new Color(0.32f, 0.64f, 0.28f, 0.16f)
				: new Color(0.82f, 0.26f, 0.20f, 0.16f);
			Color previewBorder = canPlaceAll
				? new Color(0.24f, 0.54f, 0.20f, 0.55f)
				: new Color(0.76f, 0.20f, 0.16f, 0.60f);

			foreach (AlgebraTile tile in selectedTiles)
			{
				if (groupFloatingOrigins.TryGetValue(tile, out Vector2 orig))
				{
					Rect2 previewRect = new Rect2(SnapToGrid(orig + snappedDelta), tile.Size);
					DrawRect(previewRect, previewFill);
					DrawRect(previewRect, previewBorder, false, 2.0f);
				}
			}
		}
		// Previsualización de pieza individual
		else if (isFloating && selectedTile != null)
		{
			Vector2 snappedPreview = SnapToGrid(selectedTile.Position);
			bool canPlace = IsInsideBoard(snappedPreview, selectedTile.Size) &&
							CanPlaceTile(selectedTile, snappedPreview, selectedTile.Size);
			Color previewFill = canPlace
				? new Color(0.32f, 0.64f, 0.28f, 0.16f)
				: new Color(0.82f, 0.26f, 0.20f, 0.16f);
			Color previewBorder = canPlace
				? new Color(0.24f, 0.54f, 0.20f, 0.55f)
				: new Color(0.76f, 0.20f, 0.16f, 0.60f);

			Rect2 previewRect = new Rect2(snappedPreview, selectedTile.Size);
			DrawRect(previewRect, previewFill);
			DrawRect(previewRect, previewBorder, false, 2.0f);
		}

		foreach (AlgebraTile tile in tiles)
		{
			TileVisualAnim anim = GetOrCreateAnim(tile, startPoppedIn: true);

			float spawnScale = 1f;
			float spawnAlpha = 1f;
			if (anim.SpawnElapsed < anim.SpawnDelay)
			{
				spawnScale = 0.28f;
				spawnAlpha = 0f;
			}
			else if (anim.SpawnElapsed < anim.SpawnDelay + anim.SpawnDuration)
			{
				float t = Mathf.Clamp((anim.SpawnElapsed - anim.SpawnDelay) / anim.SpawnDuration, 0f, 1f);
				float u = t - 1f;
				float backOut = 1f + 1.75f * u * u * u + 0.75f * u * u;
				spawnScale = Mathf.Clamp(Mathf.Lerp(0.28f, 1.0f, backOut), 0.28f, 1.12f);
				spawnAlpha = Mathf.Clamp(t / 0.35f, 0f, 1f);
			}

			if (spawnAlpha <= 0.01f)
				continue;

			float sx = spawnScale;
			float sy = spawnScale;
			if (anim.BounceElapsed >= 0f && anim.BounceElapsed < anim.BounceDuration)
			{
				float p = anim.BounceElapsed / anim.BounceDuration;
				float decay = MathF.Exp(-4.5f * p);
				float squash = MathF.Sin(p * Mathf.Tau * 1.25f) * 0.095f * decay;
				sx *= (1f + squash);
				sy *= (1f - squash);
			}

			Color baseColor = WarmPasturePalette.GetTileFillColor(tile);
			bool isSelected = (tile == selectedTile) || selectedTiles.Contains(tile);
			bool isTileFloating = (isFloating && tile == selectedTile) || (isFloatingGroup && selectedTiles.Contains(tile));

			float extraScale = isTileFloating
				? 1.045f
				: (1.0f + 0.022f * anim.HoverLift + 0.006f * MathF.Sin(_animClock * 2.0f + anim.BreezePhase));
			Vector2 visualScale = new(sx * extraScale, sy * extraScale);

			Color fillColor = isSelected
				? baseColor.Lightened(0.05f + 0.07f * pulse)
				: baseColor;
			fillColor.A *= spawnAlpha;

			Vector2 tileCenter = tile.Position + tile.Size * 0.5f;
			Vector2 tileOrigin = -tile.Size * 0.5f;
			Rect2 localRect = new(tileOrigin, tile.Size);

			DrawSetTransform(tileCenter, anim.VisualAngleRad, visualScale);

			if (isTileFloating)
			{
				DrawRect(
					new Rect2(tileOrigin + new Vector2(5f, 7f), tile.Size),
					new Color(0.16f, 0.11f, 0.07f, 0.20f * spawnAlpha));
			}

			// 1. Fondo base de la parcela
			DrawRect(localRect, fillColor);

			// 2. Parcela de tierra SVG de base + cultivo SVG encima
			Texture2D cropTex = WarmPasturePalette.GetTileCropTexture(tile);
			if (cropTex != null)
			{
				Color texModulate = isSelected
					? new Color(1.06f, 1.06f, 1.02f, spawnAlpha)
					: new Color(1f, 1f, 1f, spawnAlpha);
				DrawTextureRect(cropTex, localRect.Grow(-1.5f), false, texModulate);
			}

			// 3. Costuras sutiles de signos (+) y (-) en los 4 bordes
			DrawTileEdges(tile, tileOrigin, spawnAlpha);

			// 4. Contorno exterior de la parcela
			Color borderColor = isSelected
				? new Color(1.0f, 0.96f, 0.82f, (0.35f + 0.30f * pulse) * spawnAlpha)
				: new Color(WarmPasturePalette.TileOutline.R, WarmPasturePalette.TileOutline.G, WarmPasturePalette.TileOutline.B, WarmPasturePalette.TileOutline.A * spawnAlpha);
			DrawRect(localRect, borderColor, false, isSelected ? 2.4f : 1.6f);

			// 5. Etiqueta matemática compacta estilo "cartelito de huerto"
			string label = WarmPasturePalette.GetTileLabel(tile);
			bool isSquareBlock = tile.Type == AlgebraTileType.XSquared || tile.Type == AlgebraTileType.NegativeXSquared;
			int tileFontSize = isSquareBlock ? 17 : 13;
			Vector2 textSize = eqFont.GetStringSize(label, fontSize: tileFontSize);

			Vector2 badgePad = isSquareBlock ? new Vector2(10f, 2f) : new Vector2(7f, 1f);
			Vector2 badgeSize = textSize + badgePad;
			Vector2 badgePos = isSquareBlock
				? tileOrigin + (tile.Size - badgeSize) * 0.5f
				: new Vector2(
					tileOrigin.X + tile.Size.X - badgeSize.X - 3.5f,
					tileOrigin.Y + tile.Size.Y - badgeSize.Y - 3.5f);
			Rect2 badgeRect = new(badgePos, badgeSize);

			bool isNegativeTile = tile.AreaSign < 0;
			Color badgeBg = isNegativeTile
				? new Color(0.24f, 0.12f, 0.21f, 0.88f * spawnAlpha)
				: new Color(1.00f, 0.98f, 0.92f, 0.90f * spawnAlpha);
			Color badgeBorder = isNegativeTile
				? new Color(0.85f, 0.68f, 0.82f, 0.65f * spawnAlpha)
				: new Color(0.45f, 0.30f, 0.18f, 0.65f * spawnAlpha);
			Color badgeTextCol = isNegativeTile
				? new Color(1.0f, 0.992f, 0.976f, spawnAlpha)
				: new Color(WarmPasturePalette.EspressoText.R, WarmPasturePalette.EspressoText.G, WarmPasturePalette.EspressoText.B, spawnAlpha);

			DrawRect(badgeRect, badgeBg);
			DrawRect(badgeRect, badgeBorder, false, 1.2f);

			Vector2 textPosition = new(
				badgeRect.Position.X + (badgeRect.Size.X - textSize.X) * 0.5f,
				badgeRect.Position.Y + (badgeRect.Size.Y + textSize.Y) * 0.5f - (isSquareBlock ? 3f : 2f));

			DrawString(
				eqFont,
				textPosition,
				label,
				fontSize: tileFontSize,
				modulate: badgeTextCol
			);

			DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
		}

		// Ondas expansivas en celdas tras plantar
		for (int i = 0; i < _ripples.Length; i++)
		{
			if (!_ripples[i].Active)
				continue;
			float p = _ripples[i].Elapsed / _ripples[i].Duration;
			float grow = p * 7.5f;
			float alpha = _ripples[i].Color.A * (1f - p);
			Color col = new(_ripples[i].Color.R, _ripples[i].Color.G, _ripples[i].Color.B, alpha);
			DrawRect(_ripples[i].Rect.Grow(grow), col, false, 2.4f);
		}

		// Motitas de tierra / hojas / brillo dorado tras plantar o cosechar
		for (int i = 0; i < _motes.Length; i++)
		{
			if (!_motes[i].Active)
				continue;
			float p = _motes[i].Elapsed / _motes[i].Duration;
			float alpha = (1f - p) * 0.90f;
			float rad = _motes[i].Radius * (1f - 0.35f * p);
			Color col = new(_motes[i].Color.R, _motes[i].Color.G, _motes[i].Color.B, alpha);
			DrawCircle(_motes[i].Pos, rad, col);
		}

		DrawRestingConflictSeams();
		DrawMagneticProximitySeams();

		// Mostrar botón de giro solo cuando hay 1 pieza individual seleccionada
		if (selectedTile != null && selectedTiles.Count <= 1)
		{
			DrawRotateHandle(selectedTile);
		}

		// Dibujar rectángulo de selección múltiple estilo Windows cuando se arrastra en vacío
		if (isBoxSelecting)
		{
			Rect2 marquee = GetMarqueeRect();
			DrawRect(marquee, new Color(0.95f, 0.62f, 0.22f, 0.16f));
			DrawRect(marquee, new Color(0.92f, 0.50f, 0.14f, 0.78f), false, 2.0f);
		}

		if (constructionValidated)
		{
			float minX = validatedBounds.Position.X;
			float minY = validatedBounds.Position.Y;
			float maxX = validatedBounds.End.X;
			float maxY = validatedBounds.End.Y;
			const int factorFontSize = 24;

			Vector2 horizontalSize = eqFont.GetStringSize(horizontalFactor, fontSize: factorFontSize);
			Vector2 verticalSize = eqFont.GetStringSize(verticalFactor, fontSize: factorFontSize);

			float horizY = (minY - 8f < 22f) ? (maxY + 26f) : (minY - 8f);
			Vector2 horizontalPosition = new((minX + maxX - horizontalSize.X) * 0.5f, horizY);
			DrawStringOutline(
				eqFont,
				horizontalPosition,
				horizontalFactor,
				fontSize: factorFontSize,
				size: 4,
				modulate: WarmPasturePalette.IvoryCard);
			DrawString(
				eqFont,
				horizontalPosition,
				horizontalFactor,
				fontSize: factorFontSize,
				modulate: WarmPasturePalette.DeepBotanicalInk);

			float vertX = (minX - 22f < 18f) ? (maxX + 22f) : (minX - 22f);
			Vector2 verticalPosition = new(vertX, (minY + maxY) * 0.5f);
			DrawSetTransform(verticalPosition, -Mathf.Pi / 2);
			DrawStringOutline(
				eqFont,
				new Vector2(-verticalSize.X / 2, verticalSize.Y / 2),
				verticalFactor,
				fontSize: factorFontSize,
				size: 4,
				modulate: WarmPasturePalette.IvoryCard);
			DrawString(
				eqFont,
				new Vector2(-verticalSize.X / 2, verticalSize.Y / 2),
				verticalFactor,
				fontSize: factorFontSize,
				modulate: WarmPasturePalette.DeepBotanicalInk);
			DrawSetTransform(Vector2.Zero, 0);
		}
	}

	private Vector2 ToLocalMousePosition(InputEventMouse mouseEvent) =>
		GetGlobalTransformWithCanvas().AffineInverse() * mouseEvent.Position;

	private bool IsPointBlockedByOverlayUI(Vector2 globalMouse)
	{
		if (GetNodeOrNull<Control>("../../LoanDrawerRoot/DrawerPanel") is Control drawer &&
			drawer.Visible &&
			drawer.GetGlobalRect().HasPoint(globalMouse))
		{
			return true;
		}
		return false;
	}

	private void UpdateMarqueeSelection()
	{
		Rect2 marquee = GetMarqueeRect();
		selectedTiles.Clear();

		foreach (AlgebraTile tile in tiles)
		{
			if (marquee.Intersects(new Rect2(tile.Position, tile.Size)))
			{
				selectedTiles.Add(tile);
			}
		}

		selectedTile = selectedTiles.Count == 1 ? selectedTiles[0] : null;
	}

	private Vector2 _prevMouseLocal = Vector2.Zero;

	private void StartFloatingGroup(AlgebraTile clickedAnchor, Vector2 mousePosition)
	{
		isFloatingGroup = true;
		isFloating = false;
		selectedTile = null;
		groupAnchorTile = clickedAnchor;
		pickPressPosition = mousePosition;
		_prevMouseLocal = mousePosition;
		_hasUserMovedTiles = true;
		dragOffset = clickedAnchor.Position - mousePosition;
		ignoreNextRelease = false;
		constructionValidated = false;

		groupFloatingOrigins.Clear();
		foreach (AlgebraTile t in selectedTiles)
		{
			groupFloatingOrigins[t] = t.Position;
			tiles.Remove(t);
			tiles.Add(t);
		}
		AudioManager.PlayRandomVariant("sfx_tile_pickup", 4, 0.006f);
		QueueRedraw();
	}

	public override void _Input(InputEvent @event)
	{
		if (IsDialogueActive())
			return;

		if (@event is InputEventMouseButton rightButton &&
			rightButton.ButtonIndex == MouseButton.Right &&
			rightButton.Pressed)
		{
			if (isFloatingGroup)
			{
				CancelFloatingGroup();
				GetViewport().SetInputAsHandled();
			}
			else if (isFloating && selectedTile != null)
			{
				CancelFloatingTile();
				GetViewport().SetInputAsHandled();
			}
			else if (selectedTiles.Count > 0 || selectedTile != null)
			{
				ClearAllSelectionStates();
				QueueRedraw();
			}
			return;
		}

		if (@event is InputEventMouseButton mouseButton &&
			mouseButton.ButtonIndex == MouseButton.Left)
		{
			Vector2 mousePosition = ToLocalMousePosition(mouseButton);
			Rect2 boardRect = new Rect2(Vector2.Zero, Size);

			if (mouseButton.Pressed)
			{
				if (IsPointBlockedByOverlayUI(mouseButton.Position))
					return;

				if (selectedTile != null && selectedTiles.Count <= 1 && IsPointOnRotateHandle(mousePosition, selectedTile))
				{
					RotateSelectedTile();
					ignoreNextRelease = true;
					GetViewport().SetInputAsHandled();
					return;
				}

				if (!boardRect.HasPoint(mousePosition))
					return;

				if (mouseButton.DoubleClick)
				{
					ClearAllSelectionStates();
					for (int i = tiles.Count - 1; i >= 0; i--)
					{
						AlgebraTile candidate = tiles[i];
						if (new Rect2(candidate.Position, candidate.Size).HasPoint(mousePosition))
						{
							tiles.RemoveAt(i);
							tiles.Add(candidate);
							selectedTile = candidate;
							floatingOrigin = candidate.Position;
							break;
						}
					}

					if (selectedTile != null)
					{
						RotateSelectedTile();
						ignoreNextRelease = true;
						GetViewport().SetInputAsHandled();
					}
					return;
				}

				// Si ya hay un grupo flotando, este clic lo coloca en la cuadrícula
				if (isFloatingGroup)
				{
					TryPlaceFloatingGroup();
					ignoreNextRelease = true;
					return;
				}

				// Si ya hay una pieza individual flotando, este clic la coloca en la cuadrícula
				if (isFloating && selectedTile != null)
				{
					TryPlaceFloatingTile();
					ignoreNextRelease = true;
					return;
				}

				// Buscar si hizo clic sobre alguna pieza
				AlgebraTile hitTile = null;
				for (int i = tiles.Count - 1; i >= 0; i--)
				{
					AlgebraTile tile = tiles[i];
					if (new Rect2(tile.Position, tile.Size).HasPoint(mousePosition))
					{
						hitTile = tile;
						break;
					}
				}

				if (hitTile != null)
				{
					// Si hizo clic sobre una pieza que pertenece a una selección múltiple activa, mover todo el grupo
					if (selectedTiles.Count > 1 && selectedTiles.Contains(hitTile))
					{
						StartFloatingGroup(hitTile, mousePosition);
						return;
					}

					// Selección y arrastre individual clásico
					selectedTiles.Clear();
					groupFloatingOrigins.Clear();
					tiles.Remove(hitTile);
					tiles.Add(hitTile);
					selectedTile = hitTile;
					selectedTiles.Add(hitTile);
					isFloating = true;
					floatingOrigin = hitTile.Position;
					pickPressPosition = mousePosition;
					_prevMouseLocal = mousePosition;
					_hasUserMovedTiles = true;
					dragOffset = hitTile.Position - mousePosition;
					ignoreNextRelease = false;
					constructionValidated = false;
					isHoveringRotateHandle = IsPointOnRotateHandle(mousePosition, selectedTile);
					AudioManager.PlayRandomVariant("sfx_tile_pickup", 4, 0.006f);
					QueueRedraw();
					return;
				}

				// Clic en espacio vacío: iniciar caja de selección múltiple (estilo Windows)
				ClearAllSelectionStates();
				isBoxSelecting = true;
				boxSelectStart = mousePosition;
				boxSelectCurrent = mousePosition;
				QueueRedraw();
			}
			else
			{
				if (isBoxSelecting)
				{
					isBoxSelecting = false;
					UpdateMarqueeSelection();
					if (selectedTiles.Count > 1)
					{
						AudioManager.PlayRandomVariant("sfx_marquee_select", 3, 0.006f);
						SetNeutralBanner($"{selectedTiles.Count} piezas seleccionadas: haz clic y arrastra cualquiera de ellas para moverlas juntas.");
					}
					QueueRedraw();
					return;
				}

				if (ignoreNextRelease)
				{
					ignoreNextRelease = false;
					return;
				}

				if (isFloatingGroup)
				{
					if (mousePosition.DistanceTo(pickPressPosition) > DragThreshold)
					{
						TryPlaceFloatingGroup();
					}
					return;
				}

				if (isFloating && selectedTile != null)
				{
					if (mousePosition.DistanceTo(pickPressPosition) > DragThreshold)
					{
						TryPlaceFloatingTile();
					}
				}
			}
		}

		if (@event is InputEventMouseMotion mouseMotion)
		{
			Vector2 mousePosition = ToLocalMousePosition(mouseMotion);

			Rect2 gr = GetGridRect();
			if (gr.HasPoint(mousePosition))
			{
				_hoveredCell = new Vector2I(
					(int)MathF.Floor((mousePosition.X - gr.Position.X) / UNITSIZE),
					(int)MathF.Floor((mousePosition.Y - gr.Position.Y) / UNITSIZE));
			}
			else
			{
				_hoveredCell = new Vector2I(-1, -1);
			}

			if (isBoxSelecting)
			{
				_hoveredTile = null;
				boxSelectCurrent = new Vector2(
					Mathf.Clamp(mousePosition.X, 0f, Size.X),
					Mathf.Clamp(mousePosition.Y, 0f, Size.Y));
				UpdateMarqueeSelection();
				QueueRedraw();
				return;
			}

			if (!isFloating && !isFloatingGroup)
			{
				AlgebraTile hovered = null;
				for (int i = tiles.Count - 1; i >= 0; i--)
				{
					AlgebraTile candidate = tiles[i];
					if (new Rect2(candidate.Position, candidate.Size).HasPoint(mousePosition))
					{
						hovered = candidate;
						break;
					}
				}
				_hoveredTile = hovered;
			}

			bool hoverHandle = selectedTile != null && selectedTiles.Count <= 1 && IsPointOnRotateHandle(mousePosition, selectedTile);
			if (hoverHandle != isHoveringRotateHandle)
			{
				isHoveringRotateHandle = hoverHandle;
				QueueRedraw();
			}

			if (isFloatingGroup && groupAnchorTile != null && groupFloatingOrigins.TryGetValue(groupAnchorTile, out Vector2 anchorOrigin))
			{
				float dtMove = MathF.Max(0.008f, (float)GetProcessDeltaTime());
				_dragVelX = Mathf.Lerp(_dragVelX, Math.Clamp((mousePosition.X - _prevMouseLocal.X) / dtMove, -1600f, 1600f), 0.45f);
				_prevMouseLocal = mousePosition;

				Vector2 desiredAnchorPos = mousePosition + dragOffset;
				Vector2 rawDelta = desiredAnchorPos - anchorOrigin;
				Vector2 clampedDelta = ClampGroupDelta(rawDelta);

				foreach (AlgebraTile tile in selectedTiles)
				{
					if (groupFloatingOrigins.TryGetValue(tile, out Vector2 orig))
					{
						tile.Position = orig + clampedDelta;
					}
				}
				constructionValidated = false;
				QueueRedraw();
				return;
			}

			if (isFloating && selectedTile != null)
			{
				float dtMove = MathF.Max(0.008f, (float)GetProcessDeltaTime());
				_dragVelX = Mathf.Lerp(_dragVelX, Math.Clamp((mousePosition.X - _prevMouseLocal.X) / dtMove, -1600f, 1600f), 0.45f);
				_prevMouseLocal = mousePosition;

				Vector2 newPosition = ClampToBoard(mousePosition + dragOffset, selectedTile.Size);
				constructionValidated = false;
				selectedTile.Position = newPosition;
				QueueRedraw();
			}
		}
	}

	private bool TryCalculateFactors(out string horizontal, out string vertical)
	{
		horizontal = "";
		vertical = "";

		if (tiles.Count == 0)
			return false;

		float minX = float.MaxValue;
		float minY = float.MaxValue;
		float maxX = float.MinValue;
		float maxY = float.MinValue;

		float sqMinX = float.MaxValue;
		float sqMinY = float.MaxValue;
		float sqMaxX = float.MinValue;
		float sqMaxY = float.MinValue;
		int sqCount = 0;

		int verticalStripSign = 1;
		int horizontalStripSign = 1;
		bool foundVerticalStrip = false;
		bool foundHorizontalStrip = false;
		bool verticalStripMixed = false;
		bool horizontalStripMixed = false;

		foreach (AlgebraTile tile in tiles)
		{
			minX = Math.Min(minX, tile.Position.X);
			minY = Math.Min(minY, tile.Position.Y);
			maxX = Math.Max(maxX, tile.Position.X + tile.Size.X);
			maxY = Math.Max(maxY, tile.Position.Y + tile.Size.Y);

			if (tile.Type == AlgebraTileType.XSquared || tile.Type == AlgebraTileType.NegativeXSquared)
			{
				sqMinX = Math.Min(sqMinX, tile.Position.X);
				sqMinY = Math.Min(sqMinY, tile.Position.Y);
				sqMaxX = Math.Max(sqMaxX, tile.Position.X + tile.Size.X);
				sqMaxY = Math.Max(sqMaxY, tile.Position.Y + tile.Size.Y);
				sqCount++;
				continue;
			}

			if (tile.Type != AlgebraTileType.X && tile.Type != AlgebraTileType.NegativeX)
				continue;

			int currentSign = tile.AreaSign;

			if (tile.Size.Y > tile.Size.X)
			{
				if (!foundVerticalStrip)
				{
					verticalStripSign = currentSign;
					foundVerticalStrip = true;
				}
				else if (verticalStripSign != currentSign)
				{
					verticalStripMixed = true;
				}
			}
			else
			{
				if (!foundHorizontalStrip)
				{
					horizontalStripSign = currentSign;
					foundHorizontalStrip = true;
				}
				else if (horizontalStripSign != currentSign)
				{
					horizontalStripMixed = true;
				}
			}
		}

		if (sqCount < 1)
			return false;

		validatedBounds = new Rect2(minX, minY, maxX - minX, maxY - minY);

		float xSqSide = UNITSIZE * 3f;
		int alpha = (int)MathF.Round((sqMaxX - sqMinX) / xSqSide);
		int beta = (int)MathF.Round((sqMaxY - sqMinY) / xSqSide);

		if (alpha < 1 || beta < 1 || alpha * beta != sqCount)
			return false;

		int totalWidthCells = (int)MathF.Round(validatedBounds.Size.X / UNITSIZE);
		int totalHeightCells = (int)MathF.Round(validatedBounds.Size.Y / UNITSIZE);

		int horizontalConstant = totalWidthCells - (alpha * 3);
		int verticalConstant = totalHeightCells - (beta * 3);

		if (horizontalConstant < 0 || verticalConstant < 0)
			return false;

		if (horizontalConstant > 0 && (!foundVerticalStrip || verticalStripMixed))
			return false;
		if (verticalConstant > 0 && (!foundHorizontalStrip || horizontalStripMixed))
			return false;

		horizontal = FormatFactor(alpha, horizontalConstant, verticalStripSign);
		vertical = FormatFactor(beta, verticalConstant, horizontalStripSign);

		return true;
	}

	private string FormatFactor(int xCoeff, int constant, int sign)
	{
		string xTerm = xCoeff <= 1 ? "x" : $"{xCoeff}x";
		if (constant == 0)
			return xTerm;

		return sign < 0
			? $"{xTerm} - {constant}"
			: $"{xTerm} + {constant}";
	}

	private void LoanNullPair()
	{
		if (IsDialogueActive())
			return;

		bool placedPos = TrySpawnLoanTile(negative: false);
		bool placedNeg = TrySpawnLoanTile(negative: true);

		if (placedPos && placedNeg)
		{
			AudioManager.PlayRandomVariant("sfx_loan_null_pair", 3, 0.006f);
			SetLoanBanner("Trueque con Mr. Puffs: recibiste un Par Nulo (+x y -x). Suma neta = 0.");
			AdvanceGuidedTutorialOnAction(placedTile: false, rotatedTile: false, loanedNullPair: true);
		}
		else
		{
			AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
		}
		EmitTelemetry();
		QueueRedraw();
	}

	private void LoanPositiveX()
	{
		if (IsDialogueActive())
			return;
		CreateLoanedX(false);
	}

	private void LoanNegativeX()
	{
		if (IsDialogueActive())
			return;
		CreateLoanedX(true);
	}

	private void CreateLoanedX(bool negative)
	{
		if (!TrySpawnLoanTile(negative))
		{
			AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
			return;
		}

		AudioManager.PlayRandomVariant(negative ? "sfx_loan_neg_x" : "sfx_loan_pos_x", 3, 0.006f);
		SetLoanBanner(
			negative
				? $"Has solicitado una yuca -x (Balance de préstamo: {netLoanBalance:+#;-#;0}x)."
				: $"Has solicitado una zanahoria +x (Balance de préstamo: {netLoanBalance:+#;-#;0}x).");
		EmitTelemetry();
		QueueRedraw();
	}

	private bool TrySpawnLoanTile(bool negative)
	{
		Vector2 size = new Vector2(UNITSIZE * 3, UNITSIZE);

		if (!TryFindFreePosition(size, out Vector2 position))
		{
			SetErrorBanner("Aviso: No hay espacio libre en el estante para colocar otra pieza.");
			return false;
		}

		AlgebraTile tile = negative
			? TileSignFactory.CreateNegativeX(position, size)
			: TileSignFactory.CreatePositiveX(position, size);

		tile.IsLoaned = true;
		tiles.Add(tile);
		GetOrCreateAnim(tile, 0f, startPoppedIn: false);
		SpawnGridRipple(new Rect2(position, size), negative ? new Color("804670") : new Color("D99B26"), 0.34f);
		netLoanBalance += tile.AreaSign;
		constructionValidated = false;
		horizontalFactor = "";
		verticalFactor = "";
		nextLevelButton.Disabled = true;
		return true;
	}

	private void ReturnLoanedTiles()
	{
		if (IsDialogueActive())
			return;

		int removed = 0;
		for (int i = tiles.Count - 1; i >= 0; i--)
		{
			if (!tiles[i].IsLoaned)
				continue;
			_tileAnims.Remove(tiles[i]);
			tiles.RemoveAt(i);
			removed++;
		}
		loanSlotIndex = 0;
		netLoanBalance = 0;
		ClearAllSelectionStates();

		constructionValidated = false;
		horizontalFactor = "";
		verticalFactor = "";
		nextLevelButton.Disabled = true;

		if (removed > 0)
			AudioManager.PlaySfx("sfx_loan_return", 0.02f);
		else
			AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);

		SetLoanBanner(
			removed > 0
				? $"Se devolvieron {removed} piezas prestadas al puesto de Mr. Puffs."
				: "No tienes piezas prestadas activas en el tablero.");
		EmitTelemetry();
		QueueRedraw();
	}

	private bool TryFindFreePosition(Vector2 tileSize, out Vector2 freePosition)
	{
		Rect2 gridRect = GetGridRect();
		int totalCols = Math.Max(1, (int)MathF.Floor(gridRect.Size.X / UNITSIZE));
		int totalRows = Math.Max(1, (int)MathF.Floor(gridRect.Size.Y / UNITSIZE));
		int tileCols = Math.Max(1, (int)MathF.Round(tileSize.X / UNITSIZE));
		int tileRows = Math.Max(1, (int)MathF.Round(tileSize.Y / UNITSIZE));

		int maxCol = Math.Max(0, totalCols - tileCols);
		int maxRow = Math.Max(0, totalRows - tileRows);
		int rowsPerCol = maxRow + 1;

		// Estante dinámico por columnas desde la derecha hacia la izquierda dentro del tablero
		int shelfCols = Math.Max(1, (maxCol / 4) + 1);
		int totalShelfSlots = shelfCols * rowsPerCol;

		for (int attempt = 0; attempt < totalShelfSlots; attempt++)
		{
			int k = (loanSlotIndex + attempt) % totalShelfSlots;
			int shelfColIdx = k / rowsPerCol;
			int row = k % rowsPerCol;
			int col = Math.Max(0, maxCol - shelfColIdx * 4);

			Vector2 candidate = new Vector2(
				gridRect.Position.X + col * UNITSIZE,
				gridRect.Position.Y + row * UNITSIZE);

			if (IsInsideBoard(candidate, tileSize) && CanPlaceTile(null, candidate, tileSize))
			{
				loanSlotIndex = k + 1;
				freePosition = candidate;
				return true;
			}
		}

		// Respaldo: barrer cualquier celda libre desde la derecha por si el tablero está muy lleno
		for (int col = maxCol; col >= 0; col--)
		{
			for (int row = 0; row <= maxRow; row++)
			{
				Vector2 candidate = new Vector2(
					gridRect.Position.X + col * UNITSIZE,
					gridRect.Position.Y + row * UNITSIZE);

				if (IsInsideBoard(candidate, tileSize) && CanPlaceTile(null, candidate, tileSize))
				{
					freePosition = candidate;
					return true;
				}
			}
		}

		freePosition = Vector2.Zero;
		return false;
	}
}
