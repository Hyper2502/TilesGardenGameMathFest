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

	private const float StandardUnitSize = 50f;
	private const float MasterUnitSize = 40f;
	private float _unitSize = StandardUnitSize;
	private float UNITSIZE => _unitSize;
	public float CurrentUnitSize => _unitSize;
	private const float MIN_BOARD_PADDING = 14f;

	private static float ComputeUnitSizeForLevel(AlgebraLevel level)
	{
		if (level == null)
			return StandardUnitSize;

		int bpCols = 3 * level.Alpha + Math.Abs(level.FactorA);
		int bpRows = 3 * level.Beta + Math.Abs(level.FactorB);
		int nullPairs = Math.Sign(level.FactorA) != Math.Sign(level.FactorB)
			? Math.Min(level.Alpha * Math.Abs(level.FactorB), level.Beta * Math.Abs(level.FactorA))
			: 0;

		int xSqCols50 = (Math.Max(1, level.XSquaredTileCount) + 2) / 3;
		int xCount = level.XTileCount;
		int xCols50 = xCount > 0 ? (xCount + 7) / 8 : 0;
		int xSpan50 = xCount > 0 ? 1 + (xCols50 - 1) * 4 + 3 : 0;
		int unitSpan50 = level.UnitTileCount > 0 ? Math.Min(5, level.UnitTileCount) : 0;
		int unitGap50 = level.UnitTileCount > 0 ? 1 : 0;
		int clusterCols50 = xSqCols50 * 3 + xSpan50 + unitGap50 + unitSpan50;

		bool needsMasterGrid =
			level.ExpectedXSquared > 4 ||
			Math.Max(level.Alpha, level.Beta) >= 4 ||
			Math.Max(bpCols, bpRows) > 9 ||
			level.XTileCount > 8 ||
			(bpCols >= 9 && bpRows >= 9 && nullPairs >= 4) ||
			clusterCols50 > 15;

		return needsMasterGrid ? MasterUnitSize : StandardUnitSize;
	}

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
	private readonly Vector2[] _arcadeEdgePts = new Vector2[4];
	private readonly Color[] _arcadeEdgeCols = new Color[4];
	private readonly Vector2[] _flamePts = new Vector2[7];
	private readonly Vector2[] _cornerPts = new Vector2[4];
	private readonly Vector2[] _cornerDirs = new Vector2[4];
	private readonly Vector2[] _cornerPoly4 = new Vector2[4];
	private readonly Vector2[] _cornerPoly3 = new Vector2[3];
	private readonly Vector2[] _rotateArrowPts = new Vector2[3];
	private readonly Dictionary<AlgebraTile, UnitPolarizationState> _unitPolarizations = new();
	private readonly Dictionary<AlgebraTile, UnitPolarizationState> _previewPolarizations = new();
	private float _animClock = 0f;
	private float _dragVelX = 0f;
	private Rect2 _lastGridRect;
	private bool _hasUserMovedTiles = false;
	private readonly List<AlgebraTile> _rotPrevTiles = new();
	private readonly List<Vector2> _rotPrevPositions = new();
	private readonly List<Vector2> _rotAfterPositions = new();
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
	private bool _pointerDownOnTile = false;
	private bool _pointerDownOnGroup = false;
	private bool isHoveringRotateHandle = false;
	private const float RotateHandleRadius = 9.5f;
	private const float DragThreshold = 6f;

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

		if (newGrid.Position == _lastGridRect.Position && newGrid.Size == _lastGridRect.Size)
			return;

		if (!_hasUserMovedTiles && !constructionValidated && netLoanBalance == 0 && !tiles.Exists(t => t.IsLoaned))
		{
			_lastGridRect = newGrid;
			GenerateTiles(generateNewLevel: false);
			return;
		}

		Vector2 oldOrigin = _lastGridRect.Position;
		Vector2 newOrigin = newGrid.Position;

		foreach (AlgebraTile tile in tiles)
		{
			int col = (int)MathF.Round((tile.Position.X - oldOrigin.X) / UNITSIZE);
			int row = (int)MathF.Round((tile.Position.Y - oldOrigin.Y) / UNITSIZE);
			Vector2 mapped = newOrigin + new Vector2(col * UNITSIZE, row * UNITSIZE);
			tile.Position = ClampToBoard(mapped, tile.Size);
		}

		foreach (AlgebraTile key in selectedTiles)
		{
			if (groupFloatingOrigins.TryGetValue(key, out Vector2 orig))
			{
				int col = (int)MathF.Round((orig.X - oldOrigin.X) / UNITSIZE);
				int row = (int)MathF.Round((orig.Y - oldOrigin.Y) / UNITSIZE);
				groupFloatingOrigins[key] = ClampToBoard(newOrigin + new Vector2(col * UNITSIZE, row * UNITSIZE), key.Size);
			}
		}

		int fCol = (int)MathF.Round((floatingOrigin.X - oldOrigin.X) / UNITSIZE);
		int fRow = (int)MathF.Round((floatingOrigin.Y - oldOrigin.Y) / UNITSIZE);
		floatingOrigin = SnapToGrid(newOrigin + new Vector2(fCol * UNITSIZE, fRow * UNITSIZE));
		validatedBounds.Position += (newOrigin - oldOrigin);

		_lastGridRect = newGrid;
		EmitTelemetry();
		QueueRedraw();
	}

	public void ActivateHologramBlueprint()
	{
		showHologramBlueprint = true;
		SetNeutralBanner("Pista activada: rellena la silueta punteada verde sin dejar huecos.");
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
								  GeometryValidator.IsXSquaredBlockCompact(tiles, UNITSIZE, gridOrigin) &&
								  GeometryValidator.XSquaredTouchesCorner(tiles);
		bool rectComplete = tiles.Count > 0 &&
							GeometryValidator.FormsCompleteRectangle(tiles, UNITSIZE, gridOrigin) &&
							GeometryValidator.HasExpectedTiles(tiles, currentLevel);
		ValidationReport report = GeometryValidator.Validate(tiles, currentLevel, UNITSIZE, gridOrigin);
		bool ready = report.IsValid;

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

		if (currentLevelNumber is 1 or 17 or 33)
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

	private void NormalizeRestingTilesToGrid()
	{
		foreach (AlgebraTile tile in tiles)
		{
			if ((isFloating && tile == selectedTile) || (isFloatingGroup && selectedTiles.Contains(tile)))
				continue;

			Vector2 snapped = ClampToBoard(SnapToGrid(tile.Position), tile.Size);
			if ((snapped - tile.Position).LengthSquared() <= 2.5f * 2.5f)
				tile.Position = snapped;
		}
	}

	private bool IsPuzzleReadyForHarvest()
	{
		if (tiles.Count == 0 || currentLevel == null)
			return false;

		return GeometryValidator.Validate(tiles, currentLevel, UNITSIZE, GetGridRect().Position).IsValid;
	}

	private void RefreshGuidedTutorialBanner()
	{
		if (tutorialStep <= 0 || constructionValidated)
			return;

		if (IsPuzzleReadyForHarvest())
		{
			tutorialStep = 0;
			showHologramBlueprint = false;
			SetSuccessBanner("¡Rectángulo completado! Pulsa Comprobar arriba a la derecha.");
			QueueRedraw();
			return;
		}

		switch (currentLevelNumber)
		{
			case 1:
				if (tutorialStep == 1)
					SetNeutralBanner("Paso 1/2: Coloca las dos piezas +x a los lados de +x² (usa [R] o doble clic para girar).");
				else if (tutorialStep == 2)
					SetNeutralBanner("Paso 2/2: Coloca el cuadrito +1 en la esquina libre alineando sus bordes verdes (+) con las barras +x.");
				break;

			case 17:
				if (tutorialStep == 1)
					SetLoanBanner("Paso 1/3: Como hay unidades negativas (-1), pide un Par Nulo (+x / -x) en el panel derecho.");
				else if (tutorialStep == 2)
					SetLoanBanner("Paso 2/3: Coloca las piezas +x en un lado de +x² y la pieza -x en el otro lado.");
				else if (tutorialStep == 3)
					SetNeutralBanner("Paso 3/3: Coloca los cuadritos -1 en la esquina libre, alinea sus bordes y pulsa Comprobar.");
				break;

			case 33:
				if (tutorialStep == 1)
					SetNeutralBanner("Paso 1/2: Junta las 2 piezas +x² en la esquina formando un bloque de 2x por 1x.");
				else if (tutorialStep == 2)
					SetNeutralBanner("Paso 2/2: Rodea el bloque 2x² con las piezas +x y +1 para completar el rectángulo.");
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
			SetSuccessBanner("¡Rectángulo completado! Pulsa Comprobar arriba a la derecha.");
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
		else if (currentLevelNumber == 17)
		{
			if (tutorialStep == 1 && loanedNullPair)
				tutorialStep = 2;
			else if (tutorialStep == 2 && placedTile)
				tutorialStep = 3;

			RefreshGuidedTutorialBanner();
		}
		else if (currentLevelNumber == 33)
		{
			if (tutorialStep == 1 && placedTile && GeometryValidator.IsXSquaredBlockCompact(tiles, UNITSIZE, GetGridRect().Position))
				tutorialStep = 2;

			RefreshGuidedTutorialBanner();
		}
	}

	private bool IsDialogueActive() =>
		ResolveUiNode<DialogueBox>("../../../DialogueBox", "DialogueBox")?.IsActive == true ||
		ResolveUiNode<ArcadeProfileModal>("../../../ArcadeProfileModal", "ArcadeProfileModal")?.IsOpen == true;

	private string BuildHeaderText()
	{
		string expr = BuildExpression();

		if (expressionLabel?.GetNodeOrNull<Label>("StageBadgeLabel") is Label stageBadge)
		{
			bool isEndless = GameManager.CurrentMode == GameMode.Endless;
			stageBadge.AddThemeFontSizeOverride("font_size", isEndless ? 11 : 13);

			if (isEndless)
			{
				string baseBadge = $"MODO INFINITO  •  {GameManager.ActivePlayerName}  •  NIVEL {currentLevelNumber}  •  RACHA: {GameManager.EndlessStreak}  •  RÉCORD: {GameManager.BestEndlessStreak}";
				ArcadeRecordEntry top = GameManager.GlobalTopRecord;
				if (GameManager.LastHarvestSetSupremeRecord)
				{
					stageBadge.Text = $"{baseBadge}  •  👑 ¡NUEVO RÉCORD SUPREMO!";
					stageBadge.AddThemeColorOverride("font_color", new Color("FFE566"));
				}
				else if (top != null && top.Streak > 0 &&
						 !string.Equals(top.ProfileId, SaveManager.ActiveProfile.Id, StringComparison.OrdinalIgnoreCase))
				{
					stageBadge.Text = $"{baseBadge}  •  👑 {top.PlayerName}: {top.Streak}";
					stageBadge.AddThemeColorOverride("font_color", BiomeController.ActiveProfile.HeaderTextColor);
				}
				else
				{
					stageBadge.Text = baseBadge;
					stageBadge.AddThemeColorOverride("font_color", BiomeController.ActiveProfile.HeaderTextColor);
				}
			}
			else
			{
				stageBadge.Text = $"NIVEL {currentLevelNumber} DE {GameManager.TotalStoryLevels}";
				stageBadge.AddThemeColorOverride("font_color", BiomeController.ActiveProfile.HeaderTextColor);
			}

			return constructionValidated && !string.IsNullOrEmpty(horizontalFactor)
				? $"{expr}   =   ({horizontalFactor})({verticalFactor})"
				: expr;
		}

		return GameManager.CurrentMode == GameMode.Endless
			? $"NIVEL {currentLevelNumber} (Racha: {GameManager.EndlessStreak})  |  {expr}"
			: $"NIVEL {currentLevelNumber} DE {GameManager.TotalStoryLevels}:  {expr}";
	}

	public void RefreshHeaderFromProfile()
	{
		if (expressionLabel != null)
			expressionLabel.Text = BuildHeaderText();
	}

	public void RestartEndlessSessionForActiveProfile()
	{
		currentLevelNumber = GameManager.CurrentLevelNumber;
		constructionValidated = false;
		horizontalFactor = "";
		verticalFactor = "";
		GenerateTiles(generateNewLevel: true);
		if (expressionLabel != null)
			expressionLabel.Text = BuildHeaderText();
		if (nextLevelButton != null)
			nextLevelButton.Disabled = true;
		SetNeutralBanner("Une todas las piezas formando un rectángulo sin huecos. Arrastra en vacío para mover varias.");
		EmitTelemetry();
		QueueRedraw();
	}

	private void ClearRotationUndo()
	{
		_rotPrevTiles.Clear();
		_rotPrevPositions.Clear();
		_rotAfterPositions.Clear();
	}

	private void ClearAllSelectionStates()
	{
		ClearRotationUndo();
		selectedTile = null;
		selectedTiles.Clear();
		groupFloatingOrigins.Clear();
		isFloating = false;
		isFloatingGroup = false;
		isBoxSelecting = false;
		_pointerDownOnTile = false;
		_pointerDownOnGroup = false;
		groupAnchorTile = null;
		isHoveringRotateHandle = false;
	}

	private void GoToNextLevel()
	{
		if (IsDialogueActive() || !constructionValidated)
			return;

		if (!GameManager.AdvanceLevel())
		{
			SetSuccessBanner($"¡Gloria del Olimpo! Has conquistado los {GameManager.TotalStoryLevels} niveles hasta el Santuario Celestial. ¡Atrévete con el Modo Infinito!");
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

		DrawRect(boardRect, new Color(parchment.R, parchment.G, parchment.B, biome.BoardParchmentAlpha));

		Rect2 gridRect = GetGridRect();
		Color gridColor = biome.GridLineColor;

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
			DrawRect(cellRect, biome.HoverCellColor);
		}

		// Haz de luz diagonal sutil adaptado cromáticamente al bioma
		float beamPhase = (_animClock % 9.0f) / 9.0f;
		float beamAlpha = 0.046f * MathF.Sin(beamPhase * Mathf.Pi);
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
				DrawColoredPolygon(_sunbeamPoly, new Color(biome.SunbeamColor.R, biome.SunbeamColor.G, biome.SunbeamColor.B, beamAlpha));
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

		if (GameManager.CurrentMode == GameMode.Endless)
			DrawEndlessGridFire(gridRect, GameManager.EndlessStreak);
		else if (biome.Id == "celestial")
			DrawCelestialGridLightning(gridRect);
		else
			DrawRect(gridRect, new Color(biome.BoardBorderColor.R, biome.BoardBorderColor.G, biome.BoardBorderColor.B, 0.45f), false, 1.5f);

		if (GameManager.CurrentMode == GameMode.Endless)
		{
			DrawEndlessArcadeFrame(boardRect);
		}
		else
		{
			DrawRect(boardRect, biome.BoardBorderColor, false, 4f);
			DrawBiomeBoardCorners(boardRect, biome);
		}
	}

	private static Color SampleStreakArcadeGradient(float t, int streak)
	{
		float p = MathF.Abs(MathF.Sin(t * MathF.PI));
		if (streak >= 6)
		{
			Color violet = new("9E30DB");
			Color crimson = new("FF2E54");
			Color whiteGold = new("FFF2A6");
			return p < 0.5f ? violet.Lerp(crimson, p * 2.0f) : crimson.Lerp(whiteGold, (p - 0.5f) * 2.0f);
		}
		if (streak >= 3)
		{
			Color crimson = new("D92938");
			Color flameOrange = new("FF6A1A");
			Color solarGold = new("FFE14D");
			return p < 0.5f ? crimson.Lerp(flameOrange, p * 2.0f) : flameOrange.Lerp(solarGold, (p - 0.5f) * 2.0f);
		}
		if (streak >= 1)
		{
			Color burnt = new("C94B1E");
			Color orange = new("F57622");
			Color gold = new("FFC247");
			return p < 0.5f ? burnt.Lerp(orange, p * 2.0f) : orange.Lerp(gold, (p - 0.5f) * 2.0f);
		}

		Color copper = new("8F4826");
		Color amber = new("C86D2E");
		Color emberGold = new("EB9838");
		return p < 0.5f ? copper.Lerp(amber, p * 2.0f) : amber.Lerp(emberGold, (p - 0.5f) * 2.0f);
	}

	private static (Color Outer, Color Core) GetStreakFlameColors(int streak)
	{
		if (streak >= 6)
			return (new Color(0.96f, 0.24f, 0.36f, 0.95f), new Color(1.00f, 0.96f, 0.72f, 0.98f));
		if (streak >= 3)
			return (new Color(0.94f, 0.24f, 0.16f, 0.92f), new Color(1.00f, 0.93f, 0.46f, 0.97f));
		if (streak >= 1)
			return (new Color(0.95f, 0.36f, 0.16f, 0.90f), new Color(1.00f, 0.90f, 0.40f, 0.96f));
		return (new Color(0.86f, 0.36f, 0.16f, 0.86f), new Color(1.00f, 0.86f, 0.36f, 0.94f));
	}

	private void DrawArcadeEdgeStrip(Vector2 p0, Vector2 p1, Vector2 inset0, Vector2 inset1, Color c0, Color c1)
	{
		_arcadeEdgePts[0] = p0;
		_arcadeEdgePts[1] = p1;
		_arcadeEdgePts[2] = p1 + inset1;
		_arcadeEdgePts[3] = p0 + inset0;
		_arcadeEdgeCols[0] = c0;
		_arcadeEdgeCols[1] = c1;
		_arcadeEdgeCols[2] = new Color(c1.R, c1.G, c1.B, 0.16f);
		_arcadeEdgeCols[3] = new Color(c0.R, c0.G, c0.B, 0.16f);
		DrawPolygon(_arcadeEdgePts, _arcadeEdgeCols);
	}

	private void DrawCornerFlame(Vector2 basePos, Vector2 dir, float scale, float phaseOffset, Color outerCol, Color coreCol)
	{
		Vector2 fwd = dir.Normalized();
		Vector2 side = new(-fwd.Y, fwd.X);
		float flicker = 0.86f + 0.16f * MathF.Sin(_animClock * 9.5f + phaseOffset);
		float lean = MathF.Sin(_animClock * 6.2f + phaseOffset * 1.4f) * 2.2f * scale;
		float h = 15.5f * scale * flicker;
		float w = 8.5f * scale;

		_flamePts[0] = basePos - side * w;
		_flamePts[1] = basePos + fwd * (h * 0.42f) - side * (w * 0.85f);
		_flamePts[2] = basePos + fwd * (h * 0.78f) - side * (w * 0.35f) + side * (lean * 0.5f);
		_flamePts[3] = basePos + fwd * h + side * lean;
		_flamePts[4] = basePos + fwd * (h * 0.72f) + side * (w * 0.45f) + side * (lean * 0.5f);
		_flamePts[5] = basePos + fwd * (h * 0.38f) + side * (w * 0.88f);
		_flamePts[6] = basePos + side * w;
		DrawColoredPolygon(_flamePts, outerCol);

		float ih = h * 0.62f;
		float iw = w * 0.50f;
		_flamePts[0] = basePos - side * iw;
		_flamePts[1] = basePos + fwd * (ih * 0.40f) - side * (iw * 0.82f);
		_flamePts[2] = basePos + fwd * (ih * 0.75f) - side * (iw * 0.30f);
		_flamePts[3] = basePos + fwd * ih + side * (lean * 0.45f);
		_flamePts[4] = basePos + fwd * (ih * 0.70f) + side * (iw * 0.38f);
		_flamePts[5] = basePos + fwd * (ih * 0.35f) + side * (iw * 0.82f);
		_flamePts[6] = basePos + side * iw;
		DrawColoredPolygon(_flamePts, coreCol);
	}

	private void DrawMiteredCornerFlame(
		Vector2 corner,
		float dirX,
		float dirY,
		float span,
		float length,
		float phaseOffset,
		Color outerCol,
		Color coreCol)
	{
		Vector2 fwd = new Vector2(dirX, dirY).Normalized();
		Vector2 side = new(-fwd.Y, fwd.X);
		float flicker = 0.88f + 0.14f * MathF.Sin(_animClock * 9.5f + phaseOffset);
		float lean = MathF.Sin(_animClock * 6.2f + phaseOffset * 1.4f) * 1.6f;

		Vector2 baseA = corner + new Vector2(dirX * span, 0f);
		Vector2 baseB = corner + new Vector2(0f, dirY * span);
		Vector2 baseMid = (baseA + baseB) * 0.5f;
		float h = length * flicker;

		bool ccwOrder = ((baseB.X - baseA.X) * fwd.Y - (baseB.Y - baseA.Y) * fwd.X) >= 0f;
		Vector2 p0 = ccwOrder ? baseA : baseB;
		Vector2 p6 = ccwOrder ? baseB : baseA;
		Vector2 halfSpan = (p6 - p0) * 0.5f;

		_flamePts[0] = p0;
		_flamePts[1] = baseMid + fwd * (h * 0.42f) - halfSpan * 0.72f;
		_flamePts[2] = baseMid + fwd * (h * 0.76f) - halfSpan * 0.28f + side * (lean * 0.45f);
		_flamePts[3] = corner + fwd * h + side * lean;
		_flamePts[4] = baseMid + fwd * (h * 0.72f) + halfSpan * 0.34f + side * (lean * 0.45f);
		_flamePts[5] = baseMid + fwd * (h * 0.40f) + halfSpan * 0.74f;
		_flamePts[6] = p6;
		DrawColoredPolygon(_flamePts, outerCol);

		Vector2 innerCorner = corner + fwd * 1.8f;
		float ih = h * 0.60f;
		Vector2 innerMid = corner.Lerp(baseMid, 0.78f);
		Vector2 iHalf = halfSpan * 0.52f;
		_flamePts[0] = innerMid - iHalf;
		_flamePts[1] = innerMid + fwd * (ih * 0.38f) - iHalf * 0.72f;
		_flamePts[2] = innerMid + fwd * (ih * 0.74f) - iHalf * 0.26f;
		_flamePts[3] = innerCorner + fwd * ih + side * (lean * 0.38f);
		_flamePts[4] = innerMid + fwd * (ih * 0.70f) + iHalf * 0.32f;
		_flamePts[5] = innerMid + fwd * (ih * 0.36f) + iHalf * 0.74f;
		_flamePts[6] = innerMid + iHalf;
		DrawColoredPolygon(_flamePts, coreCol);
	}

	private void DrawEndlessGridFire(Rect2 gridRect, int streak)
	{
		float flow = _animClock * (streak >= 6 ? 0.72f : 0.46f);
		Color cFire = SampleStreakArcadeGradient(flow, streak);
		Color cAlt = SampleStreakArcadeGradient(flow + 0.35f, streak);
		(Color outerCol, Color coreCol) = GetStreakFlameColors(streak);

		if (streak >= 6)
		{
			float pulse = 0.75f + 0.25f * MathF.Sin(_animClock * 5.2f);
			DrawRect(gridRect.Grow(3.0f), new Color(cFire.R, cFire.G, cFire.B, 0.28f * pulse), false, 7.0f);
			DrawRect(gridRect.Grow(1.2f), new Color(cAlt.R, cAlt.G, cAlt.B, 0.78f * pulse), false, 3.0f);
			DrawRect(gridRect, new Color(1.00f, 0.96f, 0.78f, 0.92f), false, 1.6f);
		}
		else if (streak >= 3)
		{
			float pulse = 0.72f + 0.28f * MathF.Sin(_animClock * 4.4f);
			DrawRect(gridRect.Grow(2.5f), new Color(cFire.R, cFire.G, cFire.B, 0.24f * pulse), false, 5.5f);
			DrawRect(gridRect.Grow(0.8f), new Color(cAlt.R, cAlt.G, cAlt.B, 0.68f), false, 2.2f);
			DrawRect(gridRect, new Color(1.00f, 0.86f, 0.44f, 0.82f), false, 1.5f);
		}
		else if (streak >= 1)
		{
			float pulse = 0.70f + 0.30f * MathF.Sin(_animClock * 3.8f);
			DrawRect(gridRect.Grow(2.0f), new Color(1.00f, 0.56f, 0.16f, 0.22f * pulse), false, 4.8f);
			DrawRect(gridRect, new Color("E88D38") with { A = 0.78f }, false, 1.7f);
		}
		else
		{
			DrawRect(gridRect.Grow(1.5f), new Color("A85E32") with { A = 0.44f }, false, 3.0f);
			DrawRect(gridRect, new Color("E08B3E") with { A = 0.72f }, false, 1.6f);
			return;
		}

		// Chispas laterales suaves en los tramos rectos de la cuadrícula (esquinas despejadas para el marco exterior)
		Vector2 tl = gridRect.Position;
		Vector2 tr = new(gridRect.End.X, gridRect.Position.Y);
		Vector2 br = gridRect.End;
		Vector2 bl = new(gridRect.Position.X, gridRect.End.Y);

		float gScale = streak >= 6 ? 0.68f : (streak >= 3 ? 0.62f : 0.56f);

		if (streak >= 6)
		{
			DrawCornerFlame(tl.Lerp(tr, 0.33f), Vector2.Up, gScale * 0.90f, 0.9f, outerCol, coreCol);
			DrawCornerFlame(tl.Lerp(tr, 0.67f), Vector2.Up, gScale * 0.90f, 2.2f, outerCol, coreCol);
			DrawCornerFlame(bl.Lerp(br, 0.33f), Vector2.Down, gScale * 0.90f, 3.5f, outerCol, coreCol);
			DrawCornerFlame(bl.Lerp(br, 0.67f), Vector2.Down, gScale * 0.90f, 4.8f, outerCol, coreCol);
			DrawCornerFlame(tl.Lerp(bl, 0.33f), Vector2.Left, gScale * 0.88f, 1.7f, outerCol, coreCol);
			DrawCornerFlame(tl.Lerp(bl, 0.67f), Vector2.Left, gScale * 0.88f, 3.9f, outerCol, coreCol);
			DrawCornerFlame(tr.Lerp(br, 0.33f), Vector2.Right, gScale * 0.88f, 2.4f, outerCol, coreCol);
			DrawCornerFlame(tr.Lerp(br, 0.67f), Vector2.Right, gScale * 0.88f, 5.1f, outerCol, coreCol);
		}
		else if (streak >= 3)
		{
			DrawCornerFlame(tl.Lerp(tr, 0.5f), Vector2.Up, gScale * 0.90f, 1.1f, outerCol, coreCol);
			DrawCornerFlame(bl.Lerp(br, 0.5f), Vector2.Down, gScale * 0.90f, 3.7f, outerCol, coreCol);
			DrawCornerFlame(tl.Lerp(bl, 0.5f), Vector2.Left, gScale * 0.88f, 2.3f, outerCol, coreCol);
			DrawCornerFlame(tr.Lerp(br, 0.5f), Vector2.Right, gScale * 0.88f, 4.9f, outerCol, coreCol);
		}
	}

	private void DrawEndlessArcadeFrame(Rect2 boardRect)
	{
		int streak = GameManager.EndlessStreak;
		float flow = _animClock * (0.38f + MathF.Min(streak, 8) * 0.05f);
		Color cTL = SampleStreakArcadeGradient(flow, streak);
		Color cTR = SampleStreakArcadeGradient(flow + 0.25f, streak);
		Color cBR = SampleStreakArcadeGradient(flow + 0.50f, streak);
		Color cBL = SampleStreakArcadeGradient(flow + 0.75f, streak);

		Vector2 tl = boardRect.Position;
		Vector2 tr = new(boardRect.End.X, boardRect.Position.Y);
		Vector2 br = boardRect.End;
		Vector2 bl = new(boardRect.Position.X, boardRect.End.Y);
		float rim = streak >= 6 ? 11f : 9f;

		// 1. Degradado animado continuo en los 4 bordes del tablero Arcade
		DrawArcadeEdgeStrip(tl, tr, new Vector2(0f, rim), new Vector2(0f, rim), cTL, cTR);
		DrawArcadeEdgeStrip(tr, br, new Vector2(-rim, 0f), new Vector2(-rim, 0f), cTR, cBR);
		DrawArcadeEdgeStrip(br, bl, new Vector2(0f, -rim), new Vector2(0f, -rim), cBR, cBL);
		DrawArcadeEdgeStrip(bl, tl, new Vector2(rim, 0f), new Vector2(rim, 0f), cBL, cTL);

		// 2. Doble borde exterior obsidiana + cobre/oro/fénix encendido
		Color innerFrame = streak >= 6 ? new Color("FFE57A") : (streak >= 3 ? new Color("FF9A3C") : new Color("D6813B"));
		DrawRect(boardRect, new Color("1A0D1C"), false, 5.5f);
		DrawRect(boardRect.Grow(-1.5f), innerFrame, false, 2.2f);

		// 3. Llamas simétricas ingletadas en las 4 esquinas interiores y chispas en bordes según racha
		(Color outerCol, Color coreCol) = GetStreakFlameColors(streak);
		float flameScale = streak >= 6 ? 1.48f : (streak >= 3 ? 1.34f : (streak >= 1 ? 1.20f : 1.06f));
		float cornerSpan = 10.5f + MathF.Min(streak, 6) * 0.65f;
		float cornerLen = 15.5f + MathF.Min(streak, 6) * 0.85f;
		DrawMiteredCornerFlame(tl + new Vector2(2.2f, 2.2f), 1f, 1f, cornerSpan, cornerLen, 0.0f, outerCol, coreCol);
		DrawMiteredCornerFlame(tr + new Vector2(-2.2f, 2.2f), -1f, 1f, cornerSpan, cornerLen, 1.5f, outerCol, coreCol);
		DrawMiteredCornerFlame(bl + new Vector2(2.2f, -2.2f), 1f, -1f, cornerSpan, cornerLen, 3.0f, outerCol, coreCol);
		DrawMiteredCornerFlame(br + new Vector2(-2.2f, -2.2f), -1f, -1f, cornerSpan, cornerLen, 4.5f, outerCol, coreCol);

		if (streak >= 6)
		{
			for (int k = 1; k <= 3; k++)
			{
				float frac = k * 0.25f;
				DrawCornerFlame(tl.Lerp(tr, frac) + new Vector2(0f, 3f), Vector2.Down, flameScale * 0.74f, 0.7f * k, outerCol, coreCol);
				DrawCornerFlame(bl.Lerp(br, frac) + new Vector2(0f, -3f), Vector2.Up, flameScale * 0.74f, 3.1f + 0.7f * k, outerCol, coreCol);
			}
			for (int k = 1; k <= 2; k++)
			{
				float frac = k / 3.0f;
				DrawCornerFlame(tl.Lerp(bl, frac) + new Vector2(3f, 0f), Vector2.Right, flameScale * 0.70f, 1.4f * k, outerCol, coreCol);
				DrawCornerFlame(tr.Lerp(br, frac) + new Vector2(-3f, 0f), Vector2.Left, flameScale * 0.70f, 2.9f + 1.4f * k, outerCol, coreCol);
			}
		}
		else if (streak >= 3)
		{
			DrawCornerFlame(tl.Lerp(tr, 0.33f) + new Vector2(0f, 3f), Vector2.Down, flameScale * 0.74f, 1.2f, outerCol, coreCol);
			DrawCornerFlame(tl.Lerp(tr, 0.67f) + new Vector2(0f, 3f), Vector2.Down, flameScale * 0.74f, 2.4f, outerCol, coreCol);
			DrawCornerFlame(bl.Lerp(br, 0.33f) + new Vector2(0f, -3f), Vector2.Up, flameScale * 0.74f, 3.8f, outerCol, coreCol);
			DrawCornerFlame(bl.Lerp(br, 0.67f) + new Vector2(0f, -3f), Vector2.Up, flameScale * 0.74f, 5.0f, outerCol, coreCol);
			DrawCornerFlame(tl.Lerp(bl, 0.5f) + new Vector2(3f, 0f), Vector2.Right, flameScale * 0.70f, 2.1f, outerCol, coreCol);
			DrawCornerFlame(tr.Lerp(br, 0.5f) + new Vector2(-3f, 0f), Vector2.Left, flameScale * 0.70f, 4.3f, outerCol, coreCol);
		}
		else if (streak >= 1)
		{
			DrawCornerFlame(new Vector2(boardRect.GetCenter().X, boardRect.Position.Y + 3f), Vector2.Down, flameScale * 0.74f, 2.1f, outerCol, coreCol);
			DrawCornerFlame(new Vector2(boardRect.GetCenter().X, boardRect.End.Y - 3f), Vector2.Up, flameScale * 0.74f, 5.2f, outerCol, coreCol);
		}

		// 4. Ascuas luminosas circulando suavemente por el perímetro Arcade (12 -> 16 -> 20 -> 26)
		float perim = (boardRect.Size.X + boardRect.Size.Y) * 2f;
		int emberCount = streak >= 6 ? 26 : (streak >= 3 ? 20 : (streak >= 1 ? 16 : 12));
		float emberSpeed = 28f + MathF.Min(streak, 10) * 6f;
		for (int i = 0; i < emberCount; i++)
		{
			float dist = Mathf.PosMod((i * (perim / emberCount)) + _animClock * emberSpeed, perim);
			Vector2 pos;
			if (dist < boardRect.Size.X)
				pos = tl + new Vector2(dist, 4f);
			else if (dist < boardRect.Size.X + boardRect.Size.Y)
				pos = tr + new Vector2(-4f, dist - boardRect.Size.X);
			else if (dist < boardRect.Size.X * 2f + boardRect.Size.Y)
				pos = br - new Vector2(dist - (boardRect.Size.X + boardRect.Size.Y), 4f);
			else
				pos = bl - new Vector2(-4f, dist - (boardRect.Size.X * 2f + boardRect.Size.Y));

			float glow = 0.55f + 0.45f * MathF.Sin(_animClock * 5.0f + i * 1.1f);
			DrawCircle(pos, 5.0f, new Color(outerCol.R, outerCol.G, outerCol.B, glow * 0.34f));
			DrawCircle(pos, 2.1f, new Color(coreCol.R, coreCol.G, coreCol.B, glow * 0.90f));
		}
	}

	private void PopulateBoardCorners(Rect2 boardRect, float inset)
	{
		float x0 = boardRect.Position.X + inset;
		float y0 = boardRect.Position.Y + inset;
		float x1 = boardRect.End.X - inset;
		float y1 = boardRect.End.Y - inset;

		_cornerPts[0] = new Vector2(x0, y0);
		_cornerPts[1] = new Vector2(x1, y0);
		_cornerPts[2] = new Vector2(x0, y1);
		_cornerPts[3] = new Vector2(x1, y1);

		_cornerDirs[0] = new Vector2(1f, 1f);
		_cornerDirs[1] = new Vector2(-1f, 1f);
		_cornerDirs[2] = new Vector2(1f, -1f);
		_cornerDirs[3] = new Vector2(-1f, -1f);
	}

	private void DrawBoardLeaf(Vector2 origin, Vector2 dir, float length, float halfWidth, Color fill, Color vein)
	{
		Vector2 d = dir.Normalized();
		Vector2 n = new(-d.Y, d.X);
		_cornerPoly4[0] = origin;
		_cornerPoly4[1] = origin + d * (length * 0.42f) + n * halfWidth;
		_cornerPoly4[2] = origin + d * length;
		_cornerPoly4[3] = origin + d * (length * 0.42f) - n * halfWidth;
		DrawColoredPolygon(_cornerPoly4, fill);
		DrawLine(origin + d * (length * 0.14f), origin + d * (length * 0.82f), vein, 1.1f);
	}

	private void DrawBoardSnowflake6(Vector2 center, float radius, float angleRad, Color col, float thickness)
	{
		for (int k = 0; k < 3; k++)
		{
			float a = angleRad + k * (MathF.PI / 3.0f);
			Vector2 arm = new(MathF.Cos(a), MathF.Sin(a));
			DrawLine(center - arm * radius, center + arm * radius, col, thickness);
		}

		float barbOrigin = radius * 0.54f;
		float barbLen = radius * 0.34f;
		for (int k = 0; k < 6; k++)
		{
			float a = angleRad + k * (MathF.PI / 3.0f);
			Vector2 dir = new(MathF.Cos(a), MathF.Sin(a));
			Vector2 root = center + dir * barbOrigin;
			Vector2 bLeft = new(MathF.Cos(a + 0.62f), MathF.Sin(a + 0.62f));
			Vector2 bRight = new(MathF.Cos(a - 0.62f), MathF.Sin(a - 0.62f));
			DrawLine(root, root + bLeft * barbLen, col, thickness * 0.85f);
			DrawLine(root, root + bRight * barbLen, col, thickness * 0.85f);
		}
	}

	private void DrawBoardStar4(Vector2 center, float outerR, float innerR, Color col)
	{
		_cornerPoly4[0] = center + new Vector2(0f, -outerR);
		_cornerPoly4[1] = center + new Vector2(innerR, 0f);
		_cornerPoly4[2] = center + new Vector2(0f, outerR);
		_cornerPoly4[3] = center + new Vector2(-innerR, 0f);
		DrawColoredPolygon(_cornerPoly4, col);

		_cornerPoly4[0] = center + new Vector2(-outerR, 0f);
		_cornerPoly4[1] = center + new Vector2(0f, innerR);
		_cornerPoly4[2] = center + new Vector2(outerR, 0f);
		_cornerPoly4[3] = center + new Vector2(0f, -innerR);
		DrawColoredPolygon(_cornerPoly4, col);
	}

	private void DrawBiomeBoardCorners(Rect2 boardRect, BiomeProfile biome)
	{
		Color accent = biome.BoardCornerAccentColor;
		Color rim = new(accent.R, accent.G, accent.B, 0.82f);
		PopulateBoardCorners(boardRect, 4.5f);

		switch (biome.Id)
		{
			case "spring":
			{
				const float arm = 18f;
				for (int i = 0; i < 4; i++)
				{
					Vector2 c = _cornerPts[i];
					Vector2 d = _cornerDirs[i];
					DrawLine(c, c + new Vector2(d.X * arm, 0f), rim, 2.4f);
					DrawLine(c, c + new Vector2(0f, d.Y * arm), rim, 2.4f);

					float sway = MathF.Sin(_animClock * 1.9f + i * 1.3f) * 0.14f;
					Vector2 twigDir = new Vector2(d.X * 0.72f, d.Y * 0.72f).Rotated(sway);
					Vector2 bud = c + twigDir * 7.5f;
					DrawLine(c + twigDir * 2f, bud, new Color("4A8233"), 1.6f);
					DrawBoardLeaf(bud, twigDir.Rotated(-0.52f), 9.5f, 3.2f, new Color("74BF4E"), new Color("D7F2B8"));
					DrawBoardLeaf(bud, twigDir.Rotated(0.52f), 8.5f, 2.9f, new Color("8BD461"), new Color("E4FAD0"));
				}
				return;
			}

			case "sakura":
			{
				const float arm = 20f;
				Color petalCol = new(1.00f, 0.80f, 0.88f, 0.94f);
				Color petalEdge = new(0.88f, 0.36f, 0.56f, 0.72f);
				Color goldCenter = new(0.98f, 0.82f, 0.34f, 0.98f);
				for (int i = 0; i < 4; i++)
				{
					Vector2 c = _cornerPts[i];
					Vector2 d = _cornerDirs[i];
					DrawLine(c, c + new Vector2(d.X * arm, 0f), rim, 2.4f);
					DrawLine(c, c + new Vector2(0f, d.Y * arm), rim, 2.4f);

					float spin = MathF.Sin(_animClock * 1.6f + i * 1.4f) * 0.22f + i * 0.35f;
					Vector2 blossomCenter = c + new Vector2(d.X * 10.5f, d.Y * 10.5f);
					for (int p = 0; p < 5; p++)
					{
						float a = spin + p * (MathF.Tau / 5.0f);
						Vector2 pDir = new(MathF.Cos(a), MathF.Sin(a));
						DrawCircle(blossomCenter + pDir * 4.4f, 3.0f, petalCol);
						DrawCircle(blossomCenter + pDir * 4.4f, 1.3f, petalEdge);
					}
					DrawCircle(blossomCenter, 2.3f, goldCenter);
				}
				return;
			}

			case "autumn":
			{
				const float arm = 22f;
				Color vineCol = new(0.56f, 0.27f, 0.14f, 0.88f);
				Color leafA = new(0.89f, 0.44f, 0.18f, 0.94f);
				Color leafB = new(0.95f, 0.68f, 0.24f, 0.92f);
				Color veinCol = new(1.0f, 0.88f, 0.66f, 0.62f);

				for (int i = 0; i < 4; i++)
				{
					Vector2 c = _cornerPts[i];
					Vector2 d = _cornerDirs[i];
					DrawLine(c, c + new Vector2(d.X * arm, 0f), rim, 2.6f);
					DrawLine(c, c + new Vector2(0f, d.Y * arm), rim, 2.6f);
					DrawLine(c + new Vector2(d.X * 3f, d.Y * 3f), c + new Vector2(d.X * 13f, d.Y * 3f), new Color(rim.R, rim.G, rim.B, 0.45f), 1.4f);

					float gust = MathF.Sin(_animClock * 1.5f + i * 1.2f) * 0.65f + MathF.Sin(_animClock * 3.1f + i) * 0.35f;
					Vector2 p0 = c;
					Vector2 p1 = c + new Vector2(d.X * 11f, d.Y * (5.5f + gust * 1.6f));
					Vector2 p2 = c + new Vector2(d.X * (22f + gust * 2.2f), d.Y * (10.5f + gust * 2.4f));
					Vector2 p3 = c + new Vector2(d.X * (29f + gust * 3.0f), d.Y * (4.5f + gust * 2.2f));
					DrawLine(p0, p1, vineCol, 2.0f);
					DrawLine(p1, p2, vineCol, 1.8f);
					DrawLine(p2, p3, vineCol, 1.5f);

					DrawBoardLeaf(p1, new Vector2(d.X * 0.35f, d.Y).Rotated(gust * 0.16f), 8.5f, 2.9f, leafA, veinCol);
					DrawBoardLeaf(p2, new Vector2(d.X * 0.85f, d.Y * 0.45f).Rotated(-gust * 0.18f), 9.0f, 3.1f, leafB, veinCol);
				}
				return;
			}

			case "burrow":
			{
				const float arm = 22f;
				Color cyanOrb = new(0.26f, 1.0f, 0.94f, 1.0f);
				Color violetOrb = new(0.72f, 0.52f, 1.0f, 1.0f);
				Color mossStem = new(0.12f, 0.66f, 0.64f, 0.85f);
				DrawRect(boardRect.Grow(-4.5f), new Color(0.18f, 0.88f, 0.82f, 0.35f), false, 1.4f);

				for (int i = 0; i < 4; i++)
				{
					Vector2 c = _cornerPts[i];
					Vector2 d = _cornerDirs[i];
					float pulse = 0.55f + 0.45f * MathF.Sin(_animClock * 2.3f + i * 1.5f);
					float sway = MathF.Sin(_animClock * 1.8f + i) * 1.8f;

					DrawLine(c, c + new Vector2(d.X * arm, 0f), cyanOrb with { A = 0.78f }, 2.3f);
					DrawLine(c, c + new Vector2(0f, d.Y * arm), violetOrb with { A = 0.75f }, 2.3f);

					Vector2 t1 = c + new Vector2(d.X * 8.5f, d.Y * (7.5f + sway * 0.5f));
					Vector2 t2 = c + new Vector2(d.X * 16.5f, d.Y * (14.0f + sway));
					DrawLine(c, t1, mossStem, 1.8f);
					DrawLine(t1, t2, mossStem, 1.4f);

					DrawCircle(t1, 4.6f, cyanOrb with { A = 0.22f * pulse });
					DrawCircle(t1, 2.3f, cyanOrb with { A = 0.92f });
					DrawCircle(t2, 4.2f, violetOrb with { A = 0.24f * (1.15f - pulse * 0.4f) });
					DrawCircle(t2, 2.1f, violetOrb with { A = 0.94f });
				}
				return;
			}

			case "winter":
			{
				const float arm = 22f;
				Color frostFill = new(0.78f, 0.92f, 1.0f, 0.28f);
				Color iceWhite = new(0.94f, 0.99f, 1.0f, 0.92f);
				Color frostRim = new(0.56f, 0.84f, 0.98f, 0.85f);

				for (int i = 0; i < 4; i++)
				{
					Vector2 c = _cornerPts[i];
					Vector2 d = _cornerDirs[i];
					_cornerPoly3[0] = c;
					_cornerPoly3[1] = c + new Vector2(d.X * 26f, 0f);
					_cornerPoly3[2] = c + new Vector2(0f, d.Y * 26f);
					DrawColoredPolygon(_cornerPoly3, frostFill);

					DrawLine(c, c + new Vector2(d.X * arm, 0f), frostRim, 2.4f);
					DrawLine(c, c + new Vector2(0f, d.Y * arm), frostRim, 2.4f);
					DrawBoardSnowflake6(
						c + new Vector2(d.X * 10.5f, d.Y * 10.5f),
						6.5f,
						_animClock * 0.45f + i * 0.4f,
						iceWhite,
						1.25f);
				}
				return;
			}

			case "celestial":
			{
				float prog = Mathf.Clamp((currentLevelNumber - 41) / 9.0f, 0f, 1f);
				Color goldCol = new(0.92f, 0.72f, 0.22f, 0.92f);
				Color silverCol = new(0.93f, 0.96f, 1.0f, 0.82f);
				Color warmGold = new(1.00f, 0.88f, 0.44f, 0.95f);

				// Halo exterior y doble filigrana oro olímpico y plata celestial
				DrawRect(boardRect.Grow(2.0f), new Color(1.00f, 0.84f, 0.28f, 0.24f), false, 5.5f);
				DrawRect(boardRect.Grow(-3.0f), goldCol, false, 2.1f);
				DrawRect(boardRect.Grow(-6.8f), silverCol, false, 1.35f);

				// Rayos de Zeus recorriendo las esquinas y tramos del borde exterior del tablero
				float boltIntensity = 0.74f + 0.26f * prog;
				Vector2 btl = boardRect.Position;
				Vector2 btr = new(boardRect.End.X, boardRect.Position.Y);
				Vector2 bbr = boardRect.End;
				Vector2 bbl = new(boardRect.Position.X, boardRect.End.Y);
				DrawZeusBoardBolt(btl, btr, Vector2.Up, segments: 12, maxJitter: 2.6f, seed: 8.1f, intensity: boltIntensity * 0.82f, spawnForks: false);
				DrawZeusBoardBolt(btr, bbr, Vector2.Right, segments: 8, maxJitter: 2.6f, seed: 9.2f, intensity: boltIntensity * 0.82f, spawnForks: false);
				DrawZeusBoardBolt(bbr, bbl, Vector2.Down, segments: 12, maxJitter: 2.6f, seed: 10.3f, intensity: boltIntensity * 0.82f, spawnForks: false);
				DrawZeusBoardBolt(bbl, btl, Vector2.Left, segments: 8, maxJitter: 2.6f, seed: 11.4f, intensity: boltIntensity * 0.82f, spawnForks: false);

				int pairs = 2 + (int)MathF.Round(prog * 2f); // Lv41: 2 pares -> Lv50: 4 pares
				for (int i = 0; i < 4; i++)
				{
					Vector2 c = _cornerPts[i];
					Vector2 d = _cornerDirs[i];
					DrawLine(c, c + new Vector2(d.X * 24f, 0f), warmGold, 2.5f);
					DrawLine(c, c + new Vector2(0f, d.Y * 24f), warmGold, 2.5f);

					float shimmer = 0.65f + 0.35f * MathF.Sin(_animClock * 2.4f + i * 1.1f);
					Vector2 laurelAxis = new Vector2(d.X, d.Y).Normalized();
					for (int p = 0; p < pairs; p++)
					{
						float dist = 6.5f + p * 4.5f;
						Vector2 node = c + laurelAxis * dist;
						bool silverLeaf = (p % 2 == 1) && prog > 0.35f;
						Color fill = silverLeaf ? silverCol : goldCol;
						Color vein = silverLeaf ? goldCol : new Color("FFF6C8");
						DrawBoardLeaf(node, laurelAxis.Rotated(-0.68f), 7.8f, 2.5f, fill, vein);
						DrawBoardLeaf(node, laurelAxis.Rotated(0.68f), 7.8f, 2.5f, fill, vein);
					}

					Vector2 starPos = c + laurelAxis * (8.5f + pairs * 4.4f);
					DrawBoardStar4(starPos, 5.2f + prog * 1.4f, 1.6f, warmGold with { A = shimmer });
				}

				// Estrellas estelares orbitando majestuosamente el borde del tablero
				int starCount = 6 + (int)MathF.Round(prog * 8f);
				Rect2 orbitRect = boardRect.Grow(-3.0f);
				Vector2 otl = orbitRect.Position;
				Vector2 otr = new(orbitRect.End.X, orbitRect.Position.Y);
				Vector2 obr = orbitRect.End;
				Vector2 obl = new(orbitRect.Position.X, orbitRect.End.Y);
				float perim = (orbitRect.Size.X + orbitRect.Size.Y) * 2.0f;

				for (int s = 0; s < starCount; s++)
				{
					float dist = Mathf.PosMod((s * (perim / starCount)) + _animClock * 18.0f, perim);
					Vector2 pos;
					if (dist < orbitRect.Size.X)
						pos = otl + new Vector2(dist, 0f);
					else if (dist < orbitRect.Size.X + orbitRect.Size.Y)
						pos = otr + new Vector2(0f, dist - orbitRect.Size.X);
					else if (dist < orbitRect.Size.X * 2f + orbitRect.Size.Y)
						pos = obr - new Vector2(dist - (orbitRect.Size.X + orbitRect.Size.Y), 0f);
					else
						pos = obl - new Vector2(0f, dist - (orbitRect.Size.X * 2f + orbitRect.Size.Y));

					float twinkle = 0.45f + 0.55f * MathF.Sin(_animClock * 3.4f + s * 1.7f);
					Color coreCol = (s % 3 == 0 && prog > 0.3f) ? silverCol : warmGold;
					DrawCircle(pos, 4.4f, coreCol with { A = 0.18f * twinkle });
					DrawBoardStar4(pos, 4.6f + prog * 1.2f, 1.35f, coreCol with { A = 0.85f * twinkle + 0.15f });
				}
				return;
			}

			default:
			{
				const float arm = 18f;
				for (int i = 0; i < 4; i++)
				{
					Vector2 c = _cornerPts[i];
					Vector2 d = _cornerDirs[i];
					DrawLine(c, c + new Vector2(d.X * arm, 0f), rim, 2.5f);
					DrawLine(c, c + new Vector2(0f, d.Y * arm), rim, 2.5f);
				}
				return;
			}
		}
	}

	private void DrawZeusBoardBolt(
		Vector2 p0,
		Vector2 p1,
		Vector2 outwardDir,
		int segments,
		float maxJitter,
		float seed,
		float intensity,
		bool spawnForks)
	{
		if (segments < 2 || intensity <= 0.01f)
			return;

		Vector2 delta = p1 - p0;
		float len = delta.Length();
		if (len < 4f)
			return;

		Vector2 fwd = delta / len;
		Vector2 outward = outwardDir.Normalized();
		float rawTick = _animClock * 0.85f;
		float tick0 = MathF.Floor(rawTick);
		float tick1 = tick0 + 1.0f;
		float frac = rawTick - tick0;
		float blend = frac * frac * (3.0f - 2.0f * frac);
		float gentleWave = MathF.Sin(_animClock * 1.6f + seed * 2.3f) * 0.14f;

		Color haloCol = new(1.00f, 0.78f, 0.18f, 0.28f * intensity);
		Color bodyCol = new(1.00f, 0.90f, 0.42f, 0.86f * intensity);
		Color coreCol = new(1.00f, 0.99f, 0.90f, 0.96f * intensity);

		Vector2 prev = p0;
		for (int i = 1; i <= segments; i++)
		{
			float t = (float)i / segments;
			Vector2 basePos = p0 + delta * t;
			Vector2 cur = basePos;
			float h = 0f;
			if (i < segments)
			{
				float h0 = MathF.Sin(i * 17.3f + tick0 * 7.9f + seed * 11.7f) * 0.65f
					+ MathF.Cos(i * 31.1f - tick0 * 5.3f + seed * 4.3f) * 0.35f;
				float h1 = MathF.Sin(i * 17.3f + tick1 * 7.9f + seed * 11.7f) * 0.65f
					+ MathF.Cos(i * 31.1f - tick1 * 5.3f + seed * 4.3f) * 0.35f;
				h = Mathf.Lerp(h0, h1, blend);
				// Desviación sesgada hacia afuera de la cuadrícula para no invadir celdas jugables
				float offset = (h * 0.62f + 0.38f + gentleWave) * maxJitter;
				cur += outward * offset;
			}

			DrawLine(prev, cur, haloCol, 5.8f);
			DrawLine(prev, cur, bodyCol, 2.6f);
			DrawLine(prev, cur, coreCol, 1.15f);

			if (spawnForks && i < segments && MathF.Abs(h) > 0.72f)
			{
				float forkStrength = Mathf.Clamp((MathF.Abs(h) - 0.72f) / 0.28f, 0f, 1f);
				float forkSign = h >= 0f ? 1f : -1f;
				Vector2 forkDir = (outward * 0.82f + fwd * (0.58f * forkSign)).Normalized();
				float forkLen = 10.5f + 4.0f * forkStrength;
				Vector2 mid = cur + forkDir * (forkLen * 0.52f) + fwd * (-2.2f * forkSign);
				Vector2 tip = cur + forkDir * forkLen;
				Color forkHalo = haloCol with { A = haloCol.A * 0.75f * forkStrength };
				Color forkBody = bodyCol with { A = bodyCol.A * 0.80f * forkStrength };
				Color forkCore = coreCol with { A = coreCol.A * 0.82f * forkStrength };
				DrawLine(cur, mid, forkHalo, 3.6f);
				DrawLine(mid, tip, forkHalo, 2.8f);
				DrawLine(cur, mid, forkBody, 1.8f);
				DrawLine(mid, tip, forkBody, 1.3f);
				DrawLine(cur, mid, forkCore, 0.85f);
				DrawLine(mid, tip, forkCore, 0.70f);
			}

			prev = cur;
		}
	}

	private void DrawCelestialGridLightning(Rect2 gridRect)
	{
		float prog = Mathf.Clamp((currentLevelNumber - 41) / 9.0f, 0f, 1f);
		float pulse = 0.88f + 0.12f * MathF.Sin(_animClock * 1.4f);
		float intensity = (0.78f + 0.22f * prog) * pulse;

		// Triple halo luminoso en el borde exterior de la cuadrícula
		DrawRect(gridRect.Grow(2.5f), new Color(1.00f, 0.82f, 0.24f, 0.24f * intensity), false, 6.0f);
		DrawRect(gridRect.Grow(0.5f), new Color(1.00f, 0.90f, 0.44f, 0.66f * intensity), false, 2.8f);
		DrawRect(gridRect, new Color(1.00f, 0.98f, 0.88f, 0.90f * intensity), false, 1.3f);

		Vector2 tl = gridRect.Position;
		Vector2 tr = new(gridRect.End.X, gridRect.Position.Y);
		Vector2 br = gridRect.End;
		Vector2 bl = new(gridRect.Position.X, gridRect.End.Y);

		float hJitter = 3.8f + prog * 1.1f;
		float vJitter = 3.6f + prog * 1.0f;
		DrawZeusBoardBolt(tl, tr, Vector2.Up, segments: 10, hJitter, seed: 1.3f, intensity, spawnForks: true);
		DrawZeusBoardBolt(tr, br, Vector2.Right, segments: 7, vJitter, seed: 2.7f, intensity, spawnForks: true);
		DrawZeusBoardBolt(br, bl, Vector2.Down, segments: 10, hJitter, seed: 4.1f, intensity, spawnForks: true);
		DrawZeusBoardBolt(bl, tl, Vector2.Left, segments: 7, vJitter, seed: 5.5f, intensity, spawnForks: true);

		Color cornerCore = new(1.00f, 0.96f, 0.72f, 0.92f * intensity);
		Color cornerHalo = new(1.00f, 0.82f, 0.26f, 0.34f * intensity);
		DrawCircle(tl, 7.0f, cornerHalo);
		DrawBoardStar4(tl, 6.2f + prog * 1.2f, 1.8f, cornerCore);
		DrawCircle(tr, 7.0f, cornerHalo);
		DrawBoardStar4(tr, 6.2f + prog * 1.2f, 1.8f, cornerCore);
		DrawCircle(br, 7.0f, cornerHalo);
		DrawBoardStar4(br, 6.2f + prog * 1.2f, 1.8f, cornerCore);
		DrawCircle(bl, 7.0f, cornerHalo);
		DrawBoardStar4(bl, 6.2f + prog * 1.2f, 1.8f, cornerCore);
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
			Rect2 shrunkTarget = targetRect.Grow(-0.5f);
			foreach (AlgebraTile other in tiles)
			{
				if (selectedTiles.Contains(other))
					continue;

				if (shrunkTarget.Intersects(new Rect2(other.Position, other.Size)))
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

	private void RefreshRestingUnitPolarizations()
	{
		if (tiles.Count == 0)
		{
			_unitPolarizations.Clear();
			return;
		}

		// Mientras una pieza está en el aire sin soltar, la aislamos de los cálculos en reposo.
		// NUNCA sobrescribimos t.Left/Right/Top/Bottom para preservar las rotaciones manuales del jugador.
		AlgebraTile skipTile = isFloating ? selectedTile : null;
		Vector2? offscreenPos = skipTile != null ? new Vector2(-99999f, -99999f) : null;
		GeometryValidator.ResolveUnitPolarizations(tiles, _unitPolarizations, out _, skipTile, offscreenPos);
	}

	private float EvaluateSeamAffinity(AlgebraTile tile, Vector2 candPos)
	{
		const float touchTol = 1.5f;
		Rect2 candRect = new(candPos, tile.Size);
		bool anyMatch = false;
		bool anyConflict = false;
		bool tileIsX = tile.Type == AlgebraTileType.X || tile.Type == AlgebraTileType.NegativeX;

		GeometryValidator.ResolveUnitPolarizations(tiles, _previewPolarizations, out _, tile, candPos);

		foreach (AlgebraTile other in tiles)
		{
			if (other == tile)
				continue;

			Rect2 otherRect = new(other.Position, other.Size);
			float overlapY = MathF.Min(candRect.End.Y, otherRect.End.Y) - MathF.Max(candRect.Position.Y, otherRect.Position.Y);
			float overlapX = MathF.Min(candRect.End.X, otherRect.End.X) - MathF.Max(candRect.Position.X, otherRect.Position.X);

			string edgeSelf = null;
			string edgeOther = null;
			if (overlapY > 4f)
			{
				if (MathF.Abs(candRect.End.X - otherRect.Position.X) <= touchTol)
				{
					edgeSelf = "Right";
					edgeOther = "Left";
				}
				else if (MathF.Abs(otherRect.End.X - candRect.Position.X) <= touchTol)
				{
					edgeSelf = "Left";
					edgeOther = "Right";
				}
			}
			else if (overlapX > 4f)
			{
				if (MathF.Abs(candRect.End.Y - otherRect.Position.Y) <= touchTol)
				{
					edgeSelf = "Bottom";
					edgeOther = "Top";
				}
				else if (MathF.Abs(otherRect.End.Y - candRect.Position.Y) <= touchTol)
				{
					edgeSelf = "Top";
					edgeOther = "Bottom";
				}
			}

			if (edgeSelf == null)
				continue;

			bool involvesUnit = tile.Type == AlgebraTileType.Unit || other.Type == AlgebraTileType.Unit;
			bool bothX = tileIsX && (other.Type == AlgebraTileType.X || other.Type == AlgebraTileType.NegativeX);

			if (involvesUnit)
			{
				if (GeometryValidator.AreAdjacentEdgesCompatible(tile, other, edgeSelf, edgeOther, _previewPolarizations))
					anyMatch = true;
				else
					anyConflict = true;
			}
			else if (bothX)
			{
				bool sameAxis = (tile.Size.Y > tile.Size.X) == (other.Size.Y > other.Size.X);
				if (sameAxis && tile.AreaSign != other.AreaSign)
					anyConflict = true;
				else
					anyMatch = true;
			}
			else
			{
				anyMatch = true;
			}
		}

		if (anyConflict)
			return 4.0f;
		return anyMatch ? -8.0f : 0f;
	}

	private bool TryResolveSmartTilePosition(AlgebraTile tile, Vector2 rawPos, out Vector2 resolvedPos)
	{
		Vector2 baseSnap = SnapToGrid(rawPos);
		if (IsInsideBoard(baseSnap, tile.Size) && CanPlaceTile(tile, baseSnap, tile.Size))
		{
			resolvedPos = baseSnap;
			return true;
		}

		int radius = (tile.Size.X <= UNITSIZE + 1f && tile.Size.Y <= UNITSIZE + 1f) ? 1 : 2;
		float maxDist = (radius == 1) ? (1.48f * UNITSIZE) : (1.95f * UNITSIZE);

		bool found = false;
		float bestScore = float.MaxValue;
		float bestDist = float.MaxValue;
		Vector2 bestCand = baseSnap;

		for (int dx = -radius; dx <= radius; dx++)
		{
			for (int dy = -radius; dy <= radius; dy++)
			{
				if (dx == 0 && dy == 0)
					continue;

				Vector2 cand = baseSnap + new Vector2(dx * UNITSIZE, dy * UNITSIZE);
				if (!IsInsideBoard(cand, tile.Size) || !CanPlaceTile(tile, cand, tile.Size))
					continue;

				float dist = cand.DistanceTo(rawPos);
				if (dist > maxDist)
					continue;

				float score = dist + EvaluateSeamAffinity(tile, cand);
				bool better = !found ||
					score < bestScore - 0.01f ||
					(MathF.Abs(score - bestScore) <= 0.01f &&
						(dist < bestDist - 0.01f ||
						 (MathF.Abs(dist - bestDist) <= 0.01f &&
						  (cand.Y < bestCand.Y - 0.5f || (MathF.Abs(cand.Y - bestCand.Y) <= 0.5f && cand.X < bestCand.X)))));

				if (better)
				{
					found = true;
					bestScore = score;
					bestDist = dist;
					bestCand = cand;
				}
			}
		}

		resolvedPos = found ? bestCand : baseSnap;
		return found;
	}

	private bool TryResolveSmartGroupDelta(Vector2 rawDelta, out Vector2 resolvedDelta)
	{
		if (groupAnchorTile == null || !groupFloatingOrigins.TryGetValue(groupAnchorTile, out Vector2 anchorOrigin))
		{
			resolvedDelta = Vector2.Zero;
			return false;
		}

		Vector2 baseSnapped = SnapToGrid(anchorOrigin + rawDelta) - anchorOrigin;
		if (CanPlaceGroup(baseSnapped))
		{
			resolvedDelta = baseSnapped;
			return true;
		}

		bool found = false;
		float bestDist = float.MaxValue;
		Vector2 bestDelta = baseSnapped;
		float maxDist = 1.48f * UNITSIZE;

		for (int dx = -1; dx <= 1; dx++)
		{
			for (int dy = -1; dy <= 1; dy++)
			{
				if (dx == 0 && dy == 0)
					continue;

				Vector2 candDelta = baseSnapped + new Vector2(dx * UNITSIZE, dy * UNITSIZE);
				float dist = candDelta.DistanceTo(rawDelta);
				if (dist > maxDist || !CanPlaceGroup(candDelta))
					continue;

				if (!found || dist < bestDist)
				{
					found = true;
					bestDist = dist;
					bestDelta = candDelta;
				}
			}
		}

		resolvedDelta = found ? bestDelta : baseSnapped;
		return found;
	}

	private bool TryPlaceFloatingGroup()
	{
		if (!isFloatingGroup || groupAnchorTile == null || !groupFloatingOrigins.TryGetValue(groupAnchorTile, out Vector2 anchorOrigin))
			return false;

		Vector2 rawDelta = groupAnchorTile.Position - anchorOrigin;
		if (TryResolveSmartGroupDelta(rawDelta, out Vector2 snappedDelta))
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
			ClearAllSelectionStates();
			EmitTelemetry();
			QueueRedraw();
			return true;
		}

		AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
		SetErrorBanner("No puedes soltar el grupo ahí: hay piezas encimadas o fuera de la cuadrícula.");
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

	private static Rect2 GetSelectionBounds(IReadOnlyList<AlgebraTile> group)
	{
		if (group == null || group.Count == 0)
			return default;

		Rect2 bounds = new(group[0].Position, group[0].Size);
		for (int i = 1; i < group.Count; i++)
		{
			bounds = bounds.Merge(new Rect2(group[i].Position, group[i].Size));
		}
		return bounds;
	}

	private Vector2 GetRotateHandleCenter(AlgebraTile tile)
	{
		float centerX = tile.Position.X + tile.Size.X * 0.5f;
		float topY = tile.Position.Y - 12f;
		float handleY = topY >= 12f ? topY : tile.Position.Y + tile.Size.Y + 12f;
		return new Vector2(centerX, handleY);
	}

	private static bool IsTileManuallyRotatable(AlgebraTile tile) =>
		tile != null &&
		tile.Type != AlgebraTileType.XSquared &&
		tile.Type != AlgebraTileType.NegativeXSquared;

	private static bool IsGroupManuallyRotatable(IReadOnlyList<AlgebraTile> group)
	{
		if (group == null || group.Count <= 1)
			return false;

		for (int i = 0; i < group.Count; i++)
		{
			if (IsTileManuallyRotatable(group[i]))
				return true;
		}

		Rect2 bounds = GetSelectionBounds(group);
		return MathF.Abs(bounds.Size.X - bounds.Size.Y) >= 1.0f;
	}

	private bool TryGetActiveRotateHandleCenter(out Vector2 center)
	{
		if (isFloating || isFloatingGroup)
		{
			center = Vector2.Zero;
			return false;
		}

		if (selectedTiles.Count > 1)
		{
			if (!IsGroupManuallyRotatable(selectedTiles))
			{
				center = Vector2.Zero;
				return false;
			}

			Rect2 bounds = GetSelectionBounds(selectedTiles);
			float centerX = bounds.Position.X + bounds.Size.X * 0.5f;
			float topY = bounds.Position.Y - 12f;
			float handleY = topY >= 12f ? topY : bounds.End.Y + 12f;
			center = new Vector2(centerX, handleY);
			return true;
		}

		if (IsTileManuallyRotatable(selectedTile))
		{
			center = GetRotateHandleCenter(selectedTile);
			return true;
		}

		center = Vector2.Zero;
		return false;
	}

	private bool IsPointOnActiveRotateHandle(Vector2 point)
	{
		if (!TryGetActiveRotateHandleCenter(out Vector2 center))
			return false;
		float hitRadius = RotateHandleRadius + 5.0f;
		return point.DistanceSquaredTo(center) <= hitRadius * hitRadius;
	}

	private bool TryPlaceFloatingTile()
	{
		if (selectedTile == null)
			return false;

		if (TryResolveSmartTilePosition(selectedTile, selectedTile.Position, out Vector2 resolvedPos))
		{
			selectedTile.Position = resolvedPos;
			floatingOrigin = resolvedPos;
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
		SetErrorBanner("Espacio ocupado o fuera de la cuadrícula. Elige una celda libre.");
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

	private bool CanPlaceGroupTilesAt(List<AlgebraTile> group, Vector2[] candidatePositions, Vector2[] candidateSizes)
	{
		for (int i = 0; i < group.Count; i++)
		{
			Vector2 pos = candidatePositions[i];
			Vector2 sz = candidateSizes[i];
			if (!IsInsideBoard(pos, sz))
				return false;

			Rect2 shrunk = new Rect2(pos, sz).Grow(-0.5f);
			for (int j = 0; j < tiles.Count; j++)
			{
				AlgebraTile other = tiles[j];
				if (group.Contains(other))
					continue;

				if (shrunk.Intersects(new Rect2(other.Position, other.Size)))
					return false;
			}
		}

		return true;
	}

	private void RecordRotationUndo(IReadOnlyList<AlgebraTile> group, Vector2[] beforePos, Vector2[] afterPos)
	{
		_rotPrevTiles.Clear();
		_rotPrevPositions.Clear();
		_rotAfterPositions.Clear();
		for (int i = 0; i < group.Count; i++)
		{
			_rotPrevTiles.Add(group[i]);
			_rotPrevPositions.Add(beforePos[i]);
			_rotAfterPositions.Add(afterPos[i]);
		}
	}

	private bool TryMatchReversibleRotation(IReadOnlyList<AlgebraTile> group)
	{
		if (_rotPrevTiles.Count != group.Count || _rotAfterPositions.Count != group.Count)
			return false;
		for (int i = 0; i < group.Count; i++)
		{
			if (_rotPrevTiles[i] != group[i] || group[i].Position.DistanceSquaredTo(_rotAfterPositions[i]) > 1f)
				return false;
		}
		return true;
	}

	private bool TryFindGroupRotatedPositions(Vector2[] rotRel, Vector2[] rotSizes, Vector2[] candPositions, Rect2 bounds)
	{
		if (TryMatchReversibleRotation(selectedTiles))
		{
			for (int i = 0; i < selectedTiles.Count; i++)
				candPositions[i] = _rotPrevPositions[i];
			if (CanPlaceGroupTilesAt(selectedTiles, candPositions, rotSizes))
				return true;
		}
		Vector2 centeredOrigin = SnapToGrid(bounds.Position + new Vector2((bounds.Size.X - bounds.Size.Y) * 0.5f, (bounds.Size.Y - bounds.Size.X) * 0.5f));
		if (TestGroupOrigin(centeredOrigin, rotRel, rotSizes, candPositions))
			return true;
		Vector2 topLeft = SnapToGrid(bounds.Position);
		if (topLeft != centeredOrigin && TestGroupOrigin(topLeft, rotRel, rotSizes, candPositions))
			return true;
		return TryFindNearbyGroupOrigin(centeredOrigin, rotRel, rotSizes, candPositions);
	}

	private bool TestGroupOrigin(Vector2 origin, Vector2[] rotRel, Vector2[] rotSizes, Vector2[] candPositions)
	{
		for (int i = 0; i < selectedTiles.Count; i++)
			candPositions[i] = SnapToGrid(origin + rotRel[i]);
		return CanPlaceGroupTilesAt(selectedTiles, candPositions, rotSizes);
	}

	private bool TryFindNearbyGroupOrigin(Vector2 centeredOrigin, Vector2[] rotRel, Vector2[] rotSizes, Vector2[] candPositions)
	{
		int count = selectedTiles.Count;
		int bestDistSq = int.MaxValue;
		Vector2[] best = new Vector2[count];
		bool placed = false;
		for (int dx = -3; dx <= 3; dx++)
		{
			for (int dy = -3; dy <= 3; dy++)
			{
				int distSq = dx * dx + dy * dy;
				if ((dx == 0 && dy == 0) || distSq >= bestDistSq)
					continue;
				if (TestGroupOrigin(centeredOrigin + new Vector2(dx * UNITSIZE, dy * UNITSIZE), rotRel, rotSizes, candPositions))
				{
					bestDistSq = distSq;
					Array.Copy(candPositions, best, count);
					placed = true;
				}
			}
		}
		if (placed)
			Array.Copy(best, candPositions, count);
		return placed;
	}

	private void RotateSelectedGroup()
	{
		if (selectedTiles.Count <= 1 || isFloatingGroup)
			return;
		if (!IsGroupManuallyRotatable(selectedTiles))
		{
			for (int i = 0; i < selectedTiles.Count; i++)
				GetOrCreateAnim(selectedTiles[i], startPoppedIn: true).BounceElapsed = 0f;
			SetNeutralBanner("Los bloques ±x² no necesitan rotación; gira las barras ±x o las unidades ±1.");
			QueueRedraw();
			return;
		}
		Rect2 bounds = GetSelectionBounds(selectedTiles);
		int count = selectedTiles.Count;
		Vector2[] beforePos = new Vector2[count], rotRel = new Vector2[count], rotSizes = new Vector2[count], candPos = new Vector2[count];
		for (int i = 0; i < count; i++)
		{
			AlgebraTile t = selectedTiles[i];
			beforePos[i] = t.Position;
			rotRel[i] = new Vector2(bounds.Size.Y - (t.Position.Y - bounds.Position.Y + t.Size.Y), t.Position.X - bounds.Position.X);
			rotSizes[i] = new Vector2(t.Size.Y, t.Size.X);
		}
		if (TryFindGroupRotatedPositions(rotRel, rotSizes, candPos, bounds))
		{
			CommitGroupRotation(beforePos, candPos);
			return;
		}
		AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
		SetErrorBanner("No hay espacio libre para girar este grupo aquí. Muévelo a una zona más abierta.");
		EmitTelemetry();
		QueueRedraw();
	}

	private void CommitGroupRotation(Vector2[] beforePos, Vector2[] candPos)
	{
		for (int i = 0; i < selectedTiles.Count; i++)
		{
			AlgebraTile t = selectedTiles[i];
			t.Rotate();
			t.Position = candPos[i];
			TileVisualAnim anim = GetOrCreateAnim(t, startPoppedIn: true);
			anim.VisualAngleRad -= Mathf.Pi * 0.5f;
			anim.BounceElapsed = 0f;
			groupFloatingOrigins[t] = candPos[i];
		}
		RecordRotationUndo(selectedTiles, beforePos, candPos);
		constructionValidated = false;
		_hasUserMovedTiles = true;
		AudioManager.PlayRandomVariant("sfx_tile_rotate", 4, 0.006f);
		AdvanceGuidedTutorialOnAction(placedTile: false, rotatedTile: true, loanedNullPair: false);
		EmitTelemetry();
		QueueRedraw();
	}

	private bool TryResolveSingleTileRotatePos(Vector2 oldPos, Vector2 newSize, out Vector2 targetPos)
	{
		AlgebraTile[] single = { selectedTile };
		if (TryMatchReversibleRotation(single) && IsInsideBoard(_rotPrevPositions[0], newSize) && CanPlaceTile(selectedTile, _rotPrevPositions[0], newSize))
		{
			targetPos = _rotPrevPositions[0];
			return true;
		}
		Vector2 centeredSnap = SnapToGrid(oldPos + (selectedTile.Size - newSize) * 0.5f);
		if (IsInsideBoard(centeredSnap, newSize) && CanPlaceTile(selectedTile, centeredSnap, newSize))
		{
			targetPos = centeredSnap;
			return true;
		}
		Vector2 baseSnap = SnapToGrid(oldPos);
		if (baseSnap != centeredSnap && IsInsideBoard(baseSnap, newSize) && CanPlaceTile(selectedTile, baseSnap, newSize))
		{
			targetPos = baseSnap;
			return true;
		}
		return TryFindNearbySingleTilePos(centeredSnap, newSize, out targetPos) || TryFindFreePosition(newSize, out targetPos, selectedTile);
	}

	private bool TryFindNearbySingleTilePos(Vector2 anchorSnap, Vector2 newSize, out Vector2 bestNearPos)
	{
		bestNearPos = Vector2.Zero;
		int bestDistSq = int.MaxValue;
		bool found = false;
		for (int dx = -2; dx <= 2; dx++)
		{
			for (int dy = -2; dy <= 2; dy++)
			{
				int distSq = dx * dx + dy * dy;
				if ((dx == 0 && dy == 0) || distSq >= bestDistSq)
					continue;
				Vector2 candidate = anchorSnap + new Vector2(dx * UNITSIZE, dy * UNITSIZE);
				if (IsInsideBoard(candidate, newSize) && CanPlaceTile(selectedTile, candidate, newSize))
				{
					bestDistSq = distSq;
					bestNearPos = candidate;
					found = true;
				}
			}
		}
		return found;
	}

	private void RotateSelectedTile()
	{
		if (IsDialogueActive())
			return;
		if (selectedTiles.Count > 1) { RotateSelectedGroup(); return; }
		if (selectedTile == null)
			return;
		if (!IsTileManuallyRotatable(selectedTile))
		{
			GetOrCreateAnim(selectedTile, startPoppedIn: true).BounceElapsed = 0f;
			if (selectedTile.Type == AlgebraTileType.XSquared || selectedTile.Type == AlgebraTileType.NegativeXSquared)
				SetNeutralBanner("Los bloques ±x² no requieren rotación; usa [R] o doble clic en barras ±x o cuadritos ±1.");
			QueueRedraw();
			return;
		}
		Vector2 oldPos = selectedTile.Position;
		Vector2 newSize = new Vector2(selectedTile.Size.Y, selectedTile.Size.X);
		constructionValidated = false;
		_hasUserMovedTiles = true;
		TileVisualAnim rotAnim = GetOrCreateAnim(selectedTile, startPoppedIn: true);
		if (isFloating)
		{
			ClearRotationUndo();
			selectedTile.Rotate();
			rotAnim.VisualAngleRad -= Mathf.Pi * 0.5f;
			selectedTile.Position = ClampToBoard(selectedTile.Position, selectedTile.Size);
			dragOffset = -selectedTile.Size * 0.5f;
			AudioManager.PlayRandomVariant("sfx_tile_rotate", 4, 0.006f);
			EmitTelemetry();
			QueueRedraw();
			return;
		}
		if (TryResolveSingleTileRotatePos(oldPos, newSize, out Vector2 targetPos))
		{
			selectedTile.Rotate();
			rotAnim.VisualAngleRad -= Mathf.Pi * 0.5f;
			rotAnim.BounceElapsed = 0f;
			selectedTile.Position = targetPos;
			floatingOrigin = targetPos;
			RecordRotationUndo(new[] { selectedTile }, new[] { oldPos }, new[] { targetPos });
			AudioManager.PlayRandomVariant("sfx_tile_rotate", 4, 0.006f);
			AdvanceGuidedTutorialOnAction(placedTile: false, rotatedTile: true, loanedNullPair: false);
			EmitTelemetry();
			QueueRedraw();
			return;
		}
		AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
		SetErrorBanner("No hay espacio libre para girar esta pieza aquí. Muévela primero a una zona abierta.");
		EmitTelemetry();
		QueueRedraw();
	}

	private bool CanPlaceTile(AlgebraTile movingTile, Vector2 newPosition, Vector2 newSize)
	{
		Rect2 newRect = new Rect2(newPosition, newSize).Grow(-0.5f);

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

	private string BuildExpression() => GameManager.FormatPolynomialExpression(currentLevel);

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

		_unitSize = ComputeUnitSizeForLevel(currentLevel);
		Rect2 gridRect = GetGridRect();
		_lastGridRect = gridRect;

		int totalCols = Size.X >= 650f
			? Math.Max(12, (int)MathF.Round(gridRect.Size.X / UNITSIZE))
			: Math.Max(12, (int)MathF.Round(800f / UNITSIZE));
		int totalRows = Size.Y >= 340f
			? Math.Max(7, (int)MathF.Round(gridRect.Size.Y / UNITSIZE))
			: Math.Max(7, (int)MathF.Round(450f / UNITSIZE));

		int xSquaredCount = Math.Max(1, currentLevel.XSquaredTileCount);
		int maxXSqRows = Math.Max(1, totalRows / 3);
		int xSqCols = Math.Max(1, (xSquaredCount + maxXSqRows - 1) / maxXSqRows);
		float xSqSide = UNITSIZE * 3f;

		int xCount = currentLevel.XTileCount;
		bool negativeX = currentLevel.ExpectedX < 0;
		int maxXRows = (xCount > totalRows - 1 && xCount <= totalRows)
			? totalRows
			: Math.Max(4, totalRows - 1);
		int xCols = xCount > 0 ? Math.Max(1, (xCount + maxXRows - 1) / maxXRows) : 0;

		int unitCount = currentLevel.UnitTileCount;
		bool negativeUnits = currentLevel.ExpectedUnits < 0;
		int unitSpanCols = unitCount > 0 ? Math.Min(5, unitCount) : 0;

		int xSpanCols = xCount > 0 ? 1 + (xCols - 1) * 4 + 3 : 0;
		int unitGapCols = unitCount > 0 ? 1 : 0;
		int clusterCols = xSqCols * 3 + xSpanCols + unitGapCols + unitSpanCols;

		int bpCols = 3 * currentLevel.Alpha + Math.Abs(currentLevel.FactorA);
		int bpRows = 3 * currentLevel.Beta + Math.Abs(currentLevel.FactorB);
		int minStartCol = (clusterCols >= totalCols - 1 || bpCols >= totalCols - 1) ? 0 : 1;
		int maxSafeStartCol = Math.Max(minStartCol, totalCols - Math.Max(clusterCols, bpCols));
		int startCol = Math.Clamp((totalCols - clusterCols) / 2, minStartCol, maxSafeStartCol);

		int xSqRowsUsed = Math.Min(maxXSqRows, xSquaredCount) * 3;
		int xRowsUsed = xCount > 0 ? Math.Min(maxXRows, xCount) : 0;
		int unitRowsUsed = unitCount > 0 ? (unitCount + 4) / 5 : 0;
		int maxClusterRows = Math.Max(xSqRowsUsed, Math.Max(xRowsUsed, unitRowsUsed));
		int startRow = (maxClusterRows + 2 <= totalRows && bpRows < totalRows) ? 1 : 0;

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
		SetNeutralBanner("Une todas las piezas formando un rectángulo sin huecos. Arrastra en vacío para mover varias.");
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
		BiomeController.ActiveProfile.BannerNeutralBg,
		BiomeController.ActiveProfile.BannerNeutralBorder,
		BiomeController.ActiveProfile.BannerNeutralText);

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

	private void SetLoanBanner(string message)
	{
		bool isEndless = GameManager.CurrentMode == GameMode.Endless;
		SetStatusBanner(
			message,
			isEndless ? new Color("2D1838") : WarmPasturePalette.LoanBannerBg,
			isEndless ? new Color("C772B0") : WarmPasturePalette.LoanBannerBorder,
			isEndless ? new Color("FFEBF8") : WarmPasturePalette.LoanBannerText);
	}

	private string FormatValidationFailureMessage(ValidationFailureReason reason)
	{
		return reason switch
		{
			ValidationFailureReason.EmptyBoard => "No hay piezas válidas en el tablero.",
			ValidationFailureReason.OverlappingTiles => "Hay piezas encimadas. Coloca cada pieza en una celda libre.",
			ValidationFailureReason.IncompatibleEdges => GeometryValidator.DiagnoseEdgeConflict(tiles) switch
			{
				EdgeConflictKind.MixedUnitSigns => "No mezcles cuadritos positivos (+1) y negativos (-1) pegados entre sí.",
				EdgeConflictKind.InvalidUnitPolarization => "Bordes incompatibles: gira el cuadrito con [R] o doble clic para que el color de su borde coincida con la barra (±x).",
				_ => $"Bordes incompatibles: los signos (+ verde / - {WarmPasturePalette.GetNegativeEdgeDisplayName()}) en los bordes que se tocan deben coincidir."
			},
			ValidationFailureReason.UnexpectedTileCounts => netLoanBalance != 0
				? $"Las piezas extra están desbalanceadas ({netLoanBalance:+#;-#;0}x). Debes tener la misma cantidad de +x y -x."
				: "Faltan o sobran piezas para formar la ecuación de este nivel.",
			ValidationFailureReason.IncompleteRectangle => currentLevel != null && currentLevel.ExpectedUnits < 0 && !tiles.Exists(t => t.IsLoaned)
				? "Como hay unidades negativas (-1), pide un Par Nulo (+x / -x) en el panel derecho para completar los lados."
				: "Aún quedan huecos o piezas sueltas. Todas las piezas deben formar un solo rectángulo cerrado.",
			ValidationFailureReason.NonCompactXSquaredBlock => $"Junta las {currentLevel?.ExpectedXSquared ?? 1} piezas +x² formando un bloque compacto de {currentLevel?.Alpha ?? 1}x por {currentLevel?.Beta ?? 1}x.",
			ValidationFailureReason.XSquaredNotInCorner => "El bloque +x² debe colocarse en una de las cuatro esquinas del rectángulo.",
			ValidationFailureReason.MixedXStripSigns => "No mezcles piezas +x y -x en el mismo lado; agrupa cada signo en su propio lado.",
			_ => "Alinea las piezas x con los lados del bloque +x² y junta las unidades en la esquina opuesta."
		};
	}

	private void ValidateConstruction()
	{
		if (IsDialogueActive() || constructionValidated)
			return;

		if (isFloatingGroup)
		{
			foreach (AlgebraTile tile in selectedTiles)
			{
				if (groupFloatingOrigins.TryGetValue(tile, out Vector2 origin))
					tile.Position = origin;
			}
			isFloatingGroup = false;
			_pointerDownOnGroup = false;
			groupAnchorTile = null;
		}
		else if (isFloating && selectedTile != null)
		{
			selectedTile.Position = floatingOrigin;
			isFloating = false;
			_pointerDownOnTile = false;
		}

		NormalizeRestingTilesToGrid();

		Vector2 gridOrigin = GetGridRect().Position;
		ValidationReport report = GeometryValidator.Validate(tiles, currentLevel, UNITSIZE, gridOrigin);

		if (!report.IsValid)
		{
			constructionValidated = false;
			string errorMsg = FormatValidationFailureMessage(report.Reason);
			AudioManager.PlayRandomVariant("sfx_check_error", 2, 0.008f);

			if (GameManager.CurrentMode == GameMode.Endless)
			{
				int lostStreak = GameManager.RecordEndlessFailure();
				GenerateTiles(generateNewLevel: true);
				nextLevelButton.Disabled = true;
				expressionLabel.Text = BuildHeaderText();
				SpawnGridRipple(GetGridRect(), new Color("E63946"), 0.45f);

				if (expressionLabel?.GetNodeOrNull<Label>("StageBadgeLabel") is Label badge)
				{
					float baseX = badge.Position.X;
					Tween shake = badge.CreateTween();
					shake.TweenProperty(badge, "position:x", baseX - 6f, 0.045f);
					shake.TweenProperty(badge, "position:x", baseX + 6f, 0.045f);
					shake.TweenProperty(badge, "position:x", baseX - 4f, 0.040f);
					shake.TweenProperty(badge, "position:x", baseX, 0.040f);
				}

				SetErrorBanner(lostStreak > 0
					? $"¡Racha x{lostStreak} perdida! {errorMsg} Reto reiniciado en Nivel 1."
					: $"¡Comprobación fallida! {errorMsg} Nivel reiniciado.");
			}
			else
			{
				SetErrorBanner(errorMsg);
			}

			EmitTelemetry();
			QueueRedraw();
			return;
		}

		validatedBounds = report.Bounds;
		horizontalFactor = report.HorizontalFactor;
		verticalFactor = report.VerticalFactor;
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
		SpawnGridRipple(validatedBounds, GameManager.CurrentMode == GameMode.Endless ? new Color("F5A631") : new Color("28B835"), 0.52f);
		SpawnMoteBurst(validatedBounds.GetCenter(), new Color("E8C547"), 14, 32f, 112f, 3.6f);
		SpawnMoteBurst(validatedBounds.GetCenter(), new Color("47A84A"), 10, 26f, 96f, 3.2f);
		if (GameManager.CurrentMode == GameMode.Endless)
		{
			SpawnMoteBurst(validatedBounds.GetCenter(), new Color("FF7B29"), 12, 40f, 130f, 4.0f);
			if (GameManager.LastHarvestSetSupremeRecord)
				SpawnMoteBurst(validatedBounds.GetCenter(), new Color("FFE566"), 18, 46f, 150f, 4.4f);

			if (expressionLabel?.GetNodeOrNull<Label>("StageBadgeLabel") is Label badge)
			{
				badge.PivotOffset = badge.Size * 0.5f;
				Tween t = badge.CreateTween();
				t.TweenProperty(badge, "scale", new Vector2(1.15f, 1.15f), 0.14f)
					.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
				t.TweenProperty(badge, "scale", Vector2.One, 0.22f)
					.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
			}
		}

		expressionLabel.Text = BuildHeaderText();
		AudioManager.PlayRandomVariant("sfx_harvest_success", 3, 0.008f);
		string successMsg = GameManager.CurrentMode == GameMode.Endless
			? (GameManager.LastHarvestSetSupremeRecord
				? $"👑 ¡NUEVO RÉCORD SUPREMO! ¡Racha x{GameManager.EndlessStreak}! Factores: ({report.HorizontalFactor})({report.VerticalFactor})"
				: $"¡Racha x{GameManager.EndlessStreak}! Factores: ({report.HorizontalFactor})({report.VerticalFactor})")
			: $"¡Nivel completado! Factores: ({report.HorizontalFactor})({report.VerticalFactor})";
		SetSuccessBanner(successMsg);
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
		}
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

		loanNullPairButton = ResolveUiNode<Button>("../BarterStandPanel/StandVBox/LoanButtonsVBox/LoanNullPairButton", "LoanNullPairButton");
		loanPositiveXButton = ResolveUiNode<Button>("../BarterStandPanel/StandVBox/LoanButtonsVBox/LoanPositiveXButton", "LoanPositiveXButton");
		loanNegativeXButton = ResolveUiNode<Button>("../BarterStandPanel/StandVBox/LoanButtonsVBox/LoanNegativeXButton", "LoanNegativeXButton");
		returnLoansButton = ResolveUiNode<Button>("../BarterStandPanel/StandVBox/LoanButtonsVBox/ReturnLoansButton", "ReturnLoansButton");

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

	private bool HasRestingSameSignUnitNeighbor(AlgebraTile unitTile, string edge)
	{
		const float tol = 1.5f;
		AlgebraTile skipTile = isFloating ? selectedTile : null;
		Rect2 ra = new(unitTile.Position, unitTile.Size);

		for (int i = 0; i < tiles.Count; i++)
		{
			AlgebraTile other = tiles[i];
			if (ReferenceEquals(other, unitTile) || ReferenceEquals(other, skipTile))
				continue;
			if (isFloatingGroup && selectedTiles.Contains(other))
				continue;
			if (other.Type != AlgebraTileType.Unit || other.AreaSign != unitTile.AreaSign)
				continue;

			Rect2 rb = new(other.Position, other.Size);
			float ovY = MathF.Min(ra.End.Y, rb.End.Y) - MathF.Max(ra.Position.Y, rb.Position.Y);
			float ovX = MathF.Min(ra.End.X, rb.End.X) - MathF.Max(ra.Position.X, rb.Position.X);

			switch (edge)
			{
				case "Left":
					if (ovY > tol && MathF.Abs(rb.End.X - ra.Position.X) <= tol)
						return true;
					break;
				case "Right":
					if (ovY > tol && MathF.Abs(ra.End.X - rb.Position.X) <= tol)
						return true;
					break;
				case "Top":
					if (ovX > tol && MathF.Abs(rb.End.Y - ra.Position.Y) <= tol)
						return true;
					break;
				case "Bottom":
					if (ovX > tol && MathF.Abs(ra.End.Y - rb.Position.Y) <= tol)
						return true;
					break;
			}
		}

		return false;
	}

	private void InspectXBarLongSideUnits(
		AlgebraTile bar,
		bool barHoriz,
		out bool sideATouchesUnit,
		out bool sideBTouchesUnit)
	{
		sideATouchesUnit = false;
		sideBTouchesUnit = false;

		const float tol = 1.5f;
		AlgebraTile skipTile = isFloating ? selectedTile : null;
		Rect2 ra = new(bar.Position, bar.Size);

		for (int i = 0; i < tiles.Count; i++)
		{
			AlgebraTile other = tiles[i];
			if (other.Type != AlgebraTileType.Unit || ReferenceEquals(other, skipTile))
				continue;
			if (isFloatingGroup && selectedTiles.Contains(other))
				continue;

			Rect2 rb = new(other.Position, other.Size);
			if (barHoriz)
			{
				float ovX = MathF.Min(ra.End.X, rb.End.X) - MathF.Max(ra.Position.X, rb.Position.X);
				if (ovX <= tol)
					continue;
				if (MathF.Abs(rb.End.Y - ra.Position.Y) <= tol)
					sideATouchesUnit = true;
				else if (MathF.Abs(ra.End.Y - rb.Position.Y) <= tol)
					sideBTouchesUnit = true;
			}
			else
			{
				float ovY = MathF.Min(ra.End.Y, rb.End.Y) - MathF.Max(ra.Position.Y, rb.Position.Y);
				if (ovY <= tol)
					continue;
				if (MathF.Abs(rb.End.X - ra.Position.X) <= tol)
					sideATouchesUnit = true;
				else if (MathF.Abs(ra.End.X - rb.Position.X) <= tol)
					sideBTouchesUnit = true;
			}
		}
	}

	private void InspectXBarShortEnds(
		AlgebraTile bar,
		string endA,
		string endB,
		out bool endATouchesUnit,
		out bool endATouchesAlignedXOrX2,
		out bool endBTouchesUnit,
		out bool endBTouchesAlignedXOrX2)
	{
		endATouchesUnit = false;
		endATouchesAlignedXOrX2 = false;
		endBTouchesUnit = false;
		endBTouchesAlignedXOrX2 = false;

		const float tol = 1.5f;
		AlgebraTile skipTile = isFloating ? selectedTile : null;
		Rect2 ra = new(bar.Position, bar.Size);
		bool barHoriz = bar.Size.X > bar.Size.Y;

		void ClassifyNeighbor(AlgebraTile other, ref bool touchesUnit, ref bool touchesAligned)
		{
			if (other.Type == AlgebraTileType.Unit)
			{
				touchesUnit = true;
				return;
			}
			if (other.Type == AlgebraTileType.XSquared || other.Type == AlgebraTileType.NegativeXSquared)
			{
				touchesAligned = true;
				return;
			}
			if ((other.Type == AlgebraTileType.X || other.Type == AlgebraTileType.NegativeX) &&
				((other.Size.X > other.Size.Y) == barHoriz) &&
				other.AreaSign == bar.AreaSign)
			{
				touchesAligned = true;
			}
		}

		for (int i = 0; i < tiles.Count; i++)
		{
			AlgebraTile other = tiles[i];
			if (ReferenceEquals(other, bar) || ReferenceEquals(other, skipTile))
				continue;
			if (isFloatingGroup && selectedTiles.Contains(other))
				continue;

			Rect2 rb = new(other.Position, other.Size);
			float ovY = MathF.Min(ra.End.Y, rb.End.Y) - MathF.Max(ra.Position.Y, rb.Position.Y);
			float ovX = MathF.Min(ra.End.X, rb.End.X) - MathF.Max(ra.Position.X, rb.Position.X);

			if (endA == "Left" && ovY > tol && MathF.Abs(rb.End.X - ra.Position.X) <= tol)
				ClassifyNeighbor(other, ref endATouchesUnit, ref endATouchesAlignedXOrX2);
			else if (endA == "Top" && ovX > tol && MathF.Abs(rb.End.Y - ra.Position.Y) <= tol)
				ClassifyNeighbor(other, ref endATouchesUnit, ref endATouchesAlignedXOrX2);

			if (endB == "Right" && ovY > tol && MathF.Abs(ra.End.X - rb.Position.X) <= tol)
				ClassifyNeighbor(other, ref endBTouchesUnit, ref endBTouchesAlignedXOrX2);
			else if (endB == "Bottom" && ovX > tol && MathF.Abs(ra.End.Y - rb.Position.Y) <= tol)
				ClassifyNeighbor(other, ref endBTouchesUnit, ref endBTouchesAlignedXOrX2);
		}
	}

	private void ComputeReferenceUnitZoneDirections(out bool hasSq, out Rect2 sqBounds, out int unitDirX, out int unitDirY)
	{
		hasSq = false;
		sqBounds = default;
		unitDirX = 0;
		unitDirY = 0;

		const float tol = 2.0f;
		AlgebraTile skipTile = isFloating ? selectedTile : null;

		for (int i = 0; i < tiles.Count; i++)
		{
			AlgebraTile t = tiles[i];
			if (ReferenceEquals(t, skipTile) || (isFloatingGroup && selectedTiles.Contains(t)))
				continue;
			if (t.Type != AlgebraTileType.XSquared && t.Type != AlgebraTileType.NegativeXSquared)
				continue;

			Rect2 r = new(t.Position, t.Size);
			sqBounds = hasSq ? sqBounds.Merge(r) : r;
			hasSq = true;
		}

		if (!hasSq)
			return;

		int leftVotes = 0, rightVotes = 0, topVotes = 0, bottomVotes = 0;
		for (int i = 0; i < tiles.Count; i++)
		{
			AlgebraTile t = tiles[i];
			if (ReferenceEquals(t, skipTile) || (isFloatingGroup && selectedTiles.Contains(t)))
				continue;

			Rect2 r = new(t.Position, t.Size);
			if (t.Type == AlgebraTileType.X || t.Type == AlgebraTileType.NegativeX)
			{
				bool isVert = r.Size.Y > r.Size.X;
				if (isVert && r.Position.Y >= sqBounds.Position.Y - tol && r.End.Y <= sqBounds.End.Y + tol)
				{
					if (r.End.X <= sqBounds.Position.X + tol) leftVotes++;
					else if (r.Position.X >= sqBounds.End.X - tol) rightVotes++;
				}
				else if (!isVert && r.Position.X >= sqBounds.Position.X - tol && r.End.X <= sqBounds.End.X + tol)
				{
					if (r.End.Y <= sqBounds.Position.Y + tol) topVotes++;
					else if (r.Position.Y >= sqBounds.End.Y - tol) bottomVotes++;
				}
			}
			else if (t.Type == AlgebraTileType.Unit && _unitPolarizations.TryGetValue(t, out UnitPolarizationState st))
			{
				Vector2 c = r.GetCenter();
				if (st.HasConflict == false && (c.Y < sqBounds.Position.Y - tol || c.Y > sqBounds.End.Y + tol || c.X < sqBounds.Position.X - tol || c.X > sqBounds.End.X + tol))
				{
					if (r.End.X <= sqBounds.Position.X + tol && r.Position.X >= sqBounds.Position.X - UNITSIZE * 7f) leftVotes++;
					if (r.Position.X >= sqBounds.End.X - tol && r.End.X <= sqBounds.End.X + UNITSIZE * 7f) rightVotes++;
					if (r.End.Y <= sqBounds.Position.Y + tol && r.Position.Y >= sqBounds.Position.Y - UNITSIZE * 7f) topVotes++;
					if (r.Position.Y >= sqBounds.End.Y - tol && r.End.Y <= sqBounds.End.Y + UNITSIZE * 7f) bottomVotes++;
				}
			}
		}

		if (rightVotes > leftVotes) unitDirX = 1;
		else if (leftVotes > rightVotes) unitDirX = -1;

		if (bottomVotes > topVotes) unitDirY = 1;
		else if (topVotes > bottomVotes) unitDirY = -1;
	}

	private static bool IsBarAlignedInXSquaredStrip(AlgebraTile bar, Rect2 sqBounds)
	{
		const float tol = 2.0f;
		Rect2 r = new(bar.Position, bar.Size);
		bool isHoriz = r.Size.X > r.Size.Y;
		if (isHoriz)
		{
			return r.Position.X >= sqBounds.Position.X - tol &&
				   r.End.X <= sqBounds.End.X + tol &&
				   (r.End.Y <= sqBounds.Position.Y + tol || r.Position.Y >= sqBounds.End.Y - tol);
		}
		return r.Position.Y >= sqBounds.Position.Y - tol &&
			   r.End.Y <= sqBounds.End.Y + tol &&
			   (r.End.X <= sqBounds.Position.X + tol || r.Position.X >= sqBounds.End.X - tol);
	}

	private void DrawTileEdges(
		AlgebraTile tile,
		Vector2 tileOrigin,
		float alphaMul,
		bool isTileFloating,
		bool isSelected,
		bool hasRefSq,
		Rect2 refSqBounds,
		int knownUnitDirX,
		int knownUnitDirY)
	{
		// +x² / -x² no llevan franjas de signo verdes/rojas
		if (tile.Type == AlgebraTileType.XSquared || tile.Type == AlgebraTileType.NegativeXSquared)
			return;

		const float inset = 3.2f;

		if (tile.Type == AlgebraTileType.X || tile.Type == AlgebraTileType.NegativeX)
		{
			bool isHoriz = tile.Size.X > tile.Size.Y;
			string endA = isHoriz ? "Left" : "Top";
			string endB = isHoriz ? "Right" : "Bottom";
			Color signCol = WarmPasturePalette.GetEdgeColor(tile.AreaSign > 0 ? EdgeSign.Positive : EdgeSign.Negative);

			bool drawA;
			bool drawB;
			float alphaA = alphaMul;
			float alphaB = alphaMul;

			if (isTileFloating)
			{
				drawA = true;
				drawB = true;
				alphaA *= 0.88f;
				alphaB *= 0.88f;
			}
			else
			{
				InspectXBarShortEnds(tile, endA, endB, out bool aUnit, out bool aAligned, out bool bUnit, out bool bAligned);
				int dir = isHoriz ? knownUnitDirX : knownUnitDirY;
				bool inStrip = hasRefSq && IsBarAlignedInXSquaredStrip(tile, refSqBounds);

				drawA = aUnit;
				drawB = bUnit;

				if (!aUnit && !aAligned)
				{
					if (bUnit)
						drawA = false;
					else if (inStrip && dir != 0)
						drawA = dir < 0;
					else
					{
						drawA = true;
						alphaA *= 0.84f;
					}
				}

				if (!bUnit && !bAligned)
				{
					if (aUnit)
						drawB = false;
					else if (inStrip && dir != 0)
						drawB = dir > 0;
					else
					{
						drawB = true;
						alphaB *= 0.84f;
					}
				}
			}

			float trim = MathF.Min(5.0f, MathF.Min(tile.Size.X, tile.Size.Y) * 0.11f);
			const float barEndThickness = 3.2f;

			if (isHoriz)
			{
				if (drawA)
				{
					Color c = new(signCol.R, signCol.G, signCol.B, signCol.A * alphaA);
					DrawLine(tileOrigin + new Vector2(inset, trim), tileOrigin + new Vector2(inset, tile.Size.Y - trim), c, barEndThickness);
				}
				if (drawB)
				{
					Color c = new(signCol.R, signCol.G, signCol.B, signCol.A * alphaB);
					DrawLine(tileOrigin + new Vector2(tile.Size.X - inset, trim), tileOrigin + new Vector2(tile.Size.X - inset, tile.Size.Y - trim), c, barEndThickness);
				}
			}
			else
			{
				if (drawA)
				{
					Color c = new(signCol.R, signCol.G, signCol.B, signCol.A * alphaA);
					DrawLine(tileOrigin + new Vector2(trim, inset), tileOrigin + new Vector2(tile.Size.X - trim, inset), c, barEndThickness);
				}
				if (drawB)
				{
					Color c = new(signCol.R, signCol.G, signCol.B, signCol.A * alphaB);
					DrawLine(tileOrigin + new Vector2(trim, tile.Size.Y - inset), tileOrigin + new Vector2(tile.Size.X - trim, tile.Size.Y - inset), c, barEndThickness);
				}
			}

			// Si alguna unidad (±1) toca el lado largo de esta barra ±x, resalta ese borde de contacto con su signo
			if (!isTileFloating)
			{
				InspectXBarLongSideUnits(tile, isHoriz, out bool longSideATouchesUnit, out bool longSideBTouchesUnit);
				Color longCol = new(signCol.R, signCol.G, signCol.B, signCol.A * alphaMul * 0.58f);
				if (isHoriz)
				{
					if (longSideATouchesUnit)
						DrawLine(tileOrigin + new Vector2(trim, inset), tileOrigin + new Vector2(tile.Size.X - trim, inset), longCol, 2.4f);
					if (longSideBTouchesUnit)
						DrawLine(tileOrigin + new Vector2(trim, tile.Size.Y - inset), tileOrigin + new Vector2(tile.Size.X - trim, tile.Size.Y - inset), longCol, 2.4f);
				}
				else
				{
					if (longSideATouchesUnit)
						DrawLine(tileOrigin + new Vector2(inset, trim), tileOrigin + new Vector2(inset, tile.Size.Y - trim), longCol, 2.4f);
					if (longSideBTouchesUnit)
						DrawLine(tileOrigin + new Vector2(tile.Size.X - inset, trim), tileOrigin + new Vector2(tile.Size.X - inset, tile.Size.Y - trim), longCol, 2.4f);
				}
			}
			return;
		}

		// Unidad (±1): cuando está suelta muestra sus 4 bordes reales rotables;
		// cuando está anclada a barras ±x oculta costuras internas (±1↔±1) y bordes libres exteriores.
		UnitPolarizationState state;
		if (isFloating && ReferenceEquals(tile, selectedTile) && _previewPolarizations.TryGetValue(tile, out UnitPolarizationState previewState))
			state = previewState;
		else if (_unitPolarizations.TryGetValue(tile, out UnitPolarizationState restState))
			state = restState;
		else
			state = new UnitPolarizationState(false, false, false, false, false, false, false, false, false, EdgeConflictKind.None);

		bool hasSameLeft = !isTileFloating && HasRestingSameSignUnitNeighbor(tile, "Left");
		bool hasSameRight = !isTileFloating && HasRestingSameSignUnitNeighbor(tile, "Right");
		bool hasSameTop = !isTileFloating && HasRestingSameSignUnitNeighbor(tile, "Top");
		bool hasSameBottom = !isTileFloating && HasRestingSameSignUnitNeighbor(tile, "Bottom");

		bool drawTop;
		bool drawBottom;
		bool drawLeft;
		bool drawRight;

		if (!isTileFloating && !isSelected && state.IsAnchoredToXBar)
		{
			drawTop = !hasSameTop && (!state.UseBottomFace || state.TouchTopBar);
			drawBottom = !hasSameBottom && (state.UseBottomFace || state.TouchBottomBar);
			drawLeft = !hasSameLeft && (!state.UseRightFace || state.TouchLeftBar);
			drawRight = !hasSameRight && (state.UseRightFace || state.TouchRightBar);
		}
		else
		{
			drawTop = !hasSameTop;
			drawBottom = !hasSameBottom;
			drawLeft = !hasSameLeft;
			drawRight = !hasSameRight;
		}

		const float unitThickness = 3.2f;
		const float outerTrim = 3.2f;

		if (drawTop)
		{
			Color c = WarmPasturePalette.GetEdgeColor(tile.Top);
			c.A *= alphaMul;
			float xStart = hasSameLeft ? 0f : outerTrim;
			float xEnd = hasSameRight ? tile.Size.X : (tile.Size.X - outerTrim);
			DrawLine(tileOrigin + new Vector2(xStart, inset), tileOrigin + new Vector2(xEnd, inset), c, unitThickness);
		}

		if (drawBottom)
		{
			Color c = WarmPasturePalette.GetEdgeColor(tile.Bottom);
			c.A *= alphaMul;
			float yPos = tile.Size.Y - inset;
			float xStart = hasSameLeft ? 0f : outerTrim;
			float xEnd = hasSameRight ? tile.Size.X : (tile.Size.X - outerTrim);
			DrawLine(tileOrigin + new Vector2(xStart, yPos), tileOrigin + new Vector2(xEnd, yPos), c, unitThickness);
		}

		if (drawLeft)
		{
			Color c = WarmPasturePalette.GetEdgeColor(tile.Left);
			c.A *= alphaMul;
			float yStart = hasSameTop ? 0f : outerTrim;
			float yEnd = hasSameBottom ? tile.Size.Y : (tile.Size.Y - outerTrim);
			DrawLine(tileOrigin + new Vector2(inset, yStart), tileOrigin + new Vector2(inset, yEnd), c, unitThickness);
		}

		if (drawRight)
		{
			Color c = WarmPasturePalette.GetEdgeColor(tile.Right);
			c.A *= alphaMul;
			float xPos = tile.Size.X - inset;
			float yStart = hasSameTop ? 0f : outerTrim;
			float yEnd = hasSameBottom ? tile.Size.Y : (tile.Size.Y - outerTrim);
			DrawLine(tileOrigin + new Vector2(xPos, yStart), tileOrigin + new Vector2(xPos, yEnd), c, unitThickness);
		}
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
						if (!GeometryValidator.AreAdjacentEdgesCompatible(a, b, "Right", "Left", _unitPolarizations))
							DrawSegmentedSeam(new Vector2(rectA.End.X, y0), new Vector2(rectA.End.X, y1), WarmPasturePalette.MagneticSeamConflict);
					}
					else if (MathF.Abs(rectB.End.X - rectA.Position.X) <= tol)
					{
						if (!GeometryValidator.AreAdjacentEdgesCompatible(b, a, "Right", "Left", _unitPolarizations))
							DrawSegmentedSeam(new Vector2(rectA.Position.X, y0), new Vector2(rectA.Position.X, y1), WarmPasturePalette.MagneticSeamConflict);
					}
				}

				if (overlapX > tol)
				{
					float x0 = MathF.Max(rectA.Position.X, rectB.Position.X);
					float x1 = MathF.Min(rectA.End.X, rectB.End.X);
					if (MathF.Abs(rectA.End.Y - rectB.Position.Y) <= tol)
					{
						if (!GeometryValidator.AreAdjacentEdgesCompatible(a, b, "Bottom", "Top", _unitPolarizations))
							DrawSegmentedSeam(new Vector2(x0, rectA.End.Y), new Vector2(x1, rectA.End.Y), WarmPasturePalette.MagneticSeamConflict);
					}
					else if (MathF.Abs(rectB.End.Y - rectA.Position.Y) <= tol)
					{
						if (!GeometryValidator.AreAdjacentEdgesCompatible(b, a, "Bottom", "Top", _unitPolarizations))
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

		Vector2 snappedPos = TryResolveSmartTilePosition(selectedTile, selectedTile.Position, out Vector2 resolvedPos)
			? resolvedPos
			: SnapToGrid(selectedTile.Position);
		Rect2 candRect = new Rect2(snappedPos, selectedTile.Size);
		const float proximityRange = 4f;
		const float minOverlap = 6f;

		GeometryValidator.ResolveUnitPolarizations(tiles, _previewPolarizations, out _, selectedTile, snappedPos);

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

			bool involvesUnit = selectedTile.Type == AlgebraTileType.Unit || other.Type == AlgebraTileType.Unit;
			bool bothX = (selectedTile.Type == AlgebraTileType.X || selectedTile.Type == AlgebraTileType.NegativeX) &&
						 (other.Type == AlgebraTileType.X || other.Type == AlgebraTileType.NegativeX);

			if (involvesUnit)
			{
				if (GeometryValidator.AreAdjacentEdgesCompatible(selectedTile, other, edgeSelf, edgeOther, _previewPolarizations))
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

	private void DrawRotateHandle(Vector2 handleCenter)
	{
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
		_rotateArrowPts[0] = arcEnd + tangent * 3.2f;
		_rotateArrowPts[1] = arcEnd - tangent * 1.8f + normal * 2.8f;
		_rotateArrowPts[2] = arcEnd - tangent * 1.8f - normal * 2.8f;
		DrawColoredPolygon(_rotateArrowPts, arrowColor);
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

		RefreshRestingUnitPolarizations();
		ComputeReferenceUnitZoneDirections(out bool hasRefSq, out Rect2 refSqBounds, out int knownUnitDirX, out int knownUnitDirY);

		Font eqFont = WarmPasturePalette.GetEquationFont() ?? ThemeDB.FallbackFont;
		float pulse = 0.5f + 0.5f * MathF.Sin((float)Time.GetTicksMsec() * 0.0045f);

		// Previsualización de grupo en cuadrícula (cuando se mueven varias piezas juntas)
		if (isFloatingGroup && groupAnchorTile != null && groupFloatingOrigins.TryGetValue(groupAnchorTile, out Vector2 anchorOrig))
		{
			bool canPlaceAll = TryResolveSmartGroupDelta(groupAnchorTile.Position - anchorOrig, out Vector2 snappedDelta);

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
			bool canPlace = TryResolveSmartTilePosition(selectedTile, selectedTile.Position, out Vector2 snappedPreview);
			GeometryValidator.ResolveUnitPolarizations(tiles, _previewPolarizations, out _, selectedTile, snappedPreview);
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

			// 2. Parcela de tierra SVG de base + cultivo SVG encima reactivos al bioma
			Texture2D cropTex = WarmPasturePalette.GetTileCropTexture(tile, BiomeController.ActiveProfile.Id);
			if (cropTex != null)
			{
				Color texModulate = isSelected
					? new Color(1.06f, 1.06f, 1.02f, spawnAlpha)
					: new Color(1f, 1f, 1f, spawnAlpha);
				DrawTextureRect(cropTex, localRect.Grow(-1.5f), false, texModulate);
			}

			// 3. Bordes de contacto activo en extremos ±x y bordes reales en ±1
			DrawTileEdges(tile, tileOrigin, spawnAlpha, isTileFloating, isSelected, hasRefSq, refSqBounds, knownUnitDirX, knownUnitDirY);

			// 4. Contorno exterior de la parcela
			Color borderColor = isSelected
				? new Color(1.0f, 0.96f, 0.82f, (0.35f + 0.30f * pulse) * spawnAlpha)
				: new Color(WarmPasturePalette.TileOutline.R, WarmPasturePalette.TileOutline.G, WarmPasturePalette.TileOutline.B, WarmPasturePalette.TileOutline.A * spawnAlpha);
			DrawRect(localRect, borderColor, false, isSelected ? 2.4f : 1.6f);

			// 5. Etiqueta matemática compacta estilo "cartelito de huerto"
			string label = WarmPasturePalette.GetTileLabel(tile);
			bool isSquareBlock = tile.Type == AlgebraTileType.XSquared || tile.Type == AlgebraTileType.NegativeXSquared;
			bool compactGrid = UNITSIZE <= 42f;
			int tileFontSize = isSquareBlock ? (compactGrid ? 14 : 17) : (compactGrid ? 11 : 13);
			Vector2 textSize = eqFont.GetStringSize(label, fontSize: tileFontSize);

			Vector2 badgePad = isSquareBlock
				? (compactGrid ? new Vector2(8f, 2f) : new Vector2(10f, 2f))
				: (compactGrid ? new Vector2(5f, 1f) : new Vector2(7f, 1f));
			float badgeEdgeInset = compactGrid ? 2.5f : 3.5f;
			Vector2 badgeSize = textSize + badgePad;
			Vector2 badgePos = isSquareBlock
				? tileOrigin + (tile.Size - badgeSize) * 0.5f
				: new Vector2(
					tileOrigin.X + tile.Size.X - badgeSize.X - badgeEdgeInset,
					tileOrigin.Y + tile.Size.Y - badgeSize.Y - badgeEdgeInset);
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

		// Mostrar botón de giro tanto para una pieza individual como para grupos seleccionados
		if (TryGetActiveRotateHandleCenter(out Vector2 activeHandleCenter))
		{
			DrawRotateHandle(activeHandleCenter);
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

	private void UpdateMarqueeSelection()
	{
		Rect2 marquee = GetMarqueeRect();
		selectedTiles.Clear();

		foreach (AlgebraTile tile in tiles)
		{
			float inset = Mathf.Clamp(UNITSIZE * 0.24f, 8f, Mathf.Min(tile.Size.X, tile.Size.Y) * 0.35f);
			if (marquee.Intersects(new Rect2(tile.Position, tile.Size).Grow(-inset)))
			{
				selectedTiles.Add(tile);
			}
		}

		selectedTile = selectedTiles.Count == 1 ? selectedTiles[0] : null;
	}

	private Vector2 _prevMouseLocal = Vector2.Zero;

	private void StartFloatingGroup(AlgebraTile clickedAnchor, Vector2 mousePosition)
	{
		ClearRotationUndo();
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
				_pointerDownOnGroup = false;
				GetViewport().SetInputAsHandled();
			}
			else if (_pointerDownOnGroup)
			{
				_pointerDownOnGroup = false;
				GetViewport().SetInputAsHandled();
			}
			else if (isFloating && selectedTile != null)
			{
				CancelFloatingTile();
				_pointerDownOnTile = false;
				GetViewport().SetInputAsHandled();
			}
			else if (_pointerDownOnTile)
			{
				_pointerDownOnTile = false;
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
				if (IsPointOnActiveRotateHandle(mousePosition))
				{
					_pointerDownOnTile = false;
					_pointerDownOnGroup = false;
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
							selectedTiles.Add(candidate);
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

				// Si ya hay un grupo flotando (fallback), este clic lo coloca en la cuadrícula
				if (isFloatingGroup)
				{
					if (!TryPlaceFloatingGroup())
						CancelFloatingGroup();
					_pointerDownOnGroup = false;
					ignoreNextRelease = true;
					return;
				}

				// Si ya hay una pieza individual flotando (fallback), este clic la coloca en la cuadrícula
				if (isFloating && selectedTile != null)
				{
					if (!TryPlaceFloatingTile())
						CancelFloatingTile();
					_pointerDownOnTile = false;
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
					// Esperar a que el arrastre supere DragThreshold antes de flotar el grupo o pieza
					if (selectedTiles.Count > 1 && selectedTiles.Contains(hitTile))
					{
						isFloatingGroup = false;
						isFloating = false;
						_pointerDownOnGroup = true;
						_pointerDownOnTile = false;
						groupAnchorTile = hitTile;
						pickPressPosition = mousePosition;
						_prevMouseLocal = mousePosition;
						dragOffset = hitTile.Position - mousePosition;
						groupFloatingOrigins.Clear();
						foreach (AlgebraTile t in selectedTiles)
						{
							groupFloatingOrigins[t] = t.Position;
						}
						QueueRedraw();
						return;
					}

					selectedTiles.Clear();
					groupFloatingOrigins.Clear();
					tiles.Remove(hitTile);
					tiles.Add(hitTile);
					selectedTile = hitTile;
					selectedTiles.Add(hitTile);
					isFloating = false;
					isFloatingGroup = false;
					_pointerDownOnTile = true;
					_pointerDownOnGroup = false;
					floatingOrigin = hitTile.Position;
					pickPressPosition = mousePosition;
					_prevMouseLocal = mousePosition;
					dragOffset = hitTile.Position - mousePosition;
					ignoreNextRelease = false;
					isHoveringRotateHandle = IsPointOnActiveRotateHandle(mousePosition);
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
				_pointerDownOnTile = false;
				_pointerDownOnGroup = false;

				if (isBoxSelecting)
				{
					isBoxSelecting = false;
					UpdateMarqueeSelection();
					if (selectedTiles.Count > 1)
					{
						AudioManager.PlayRandomVariant("sfx_marquee_select", 3, 0.006f);
						bool onlyUnitsSelected = true;
						for (int uIdx = 0; uIdx < selectedTiles.Count; uIdx++)
						{
							if (selectedTiles[uIdx].Type != AlgebraTileType.Unit)
							{
								onlyUnitsSelected = false;
								break;
							}
						}
						SetNeutralBanner(onlyUnitsSelected
							? $"{selectedTiles.Count} cuadritos seleccionados: arrastra para moverlos o pulsa [R] / Rotar para girar sus bordes."
							: $"{selectedTiles.Count} piezas seleccionadas: arrastra para moverlas juntas o pulsa [R] / Rotar para girarlas.");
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
					if (!TryPlaceFloatingGroup())
						CancelFloatingGroup();
					return;
				}

				if (isFloating && selectedTile != null)
				{
					if (!TryPlaceFloatingTile())
						CancelFloatingTile();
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

			if (_pointerDownOnGroup && !isFloatingGroup && groupAnchorTile != null &&
				mousePosition.DistanceTo(pickPressPosition) > DragThreshold)
			{
				StartFloatingGroup(groupAnchorTile, pickPressPosition);
			}

			if (_pointerDownOnTile && !isFloating && selectedTile != null &&
				mousePosition.DistanceTo(pickPressPosition) > DragThreshold)
			{
				isFloating = true;
				_hasUserMovedTiles = true;
				constructionValidated = false;
				AudioManager.PlayRandomVariant("sfx_tile_pickup", 4, 0.006f);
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

			bool hoverHandle = IsPointOnActiveRotateHandle(mousePosition);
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

	private void LoanNullPair()
	{
		if (IsDialogueActive())
			return;

		int savedSlotIndex = loanSlotIndex;
		if (!TrySpawnLoanTile(negative: false))
		{
			AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
			SetErrorBanner("No hay espacio suficiente en la cuadrícula para un Par Nulo (+x / -x).");
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		if (!TrySpawnLoanTile(negative: true))
		{
			AlgebraTile rollbackPos = tiles[tiles.Count - 1];
			tiles.RemoveAt(tiles.Count - 1);
			_tileAnims.Remove(rollbackPos);
			netLoanBalance -= rollbackPos.AreaSign;
			loanSlotIndex = savedSlotIndex;

			AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
			SetErrorBanner("No hay espacio suficiente en la cuadrícula para un Par Nulo (+x / -x).");
			EmitTelemetry();
			QueueRedraw();
			return;
		}

		AudioManager.PlayRandomVariant("sfx_loan_null_pair", 3, 0.006f);
		SetLoanBanner("Recibiste un Par Nulo (+x y -x). Como suman 0, la ecuación no se altera.");
		AdvanceGuidedTutorialOnAction(placedTile: false, rotatedTile: false, loanedNullPair: true);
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
				? $"Agregaste una pieza -x (balance extra: {netLoanBalance:+#;-#;0}x)."
				: $"Agregaste una pieza +x (balance extra: {netLoanBalance:+#;-#;0}x).");
		EmitTelemetry();
		QueueRedraw();
	}

	private bool TrySpawnLoanTile(bool negative)
	{
		Vector2 size = new Vector2(UNITSIZE * 3, UNITSIZE);

		if (!TryFindFreePosition(size, out Vector2 position))
		{
			SetErrorBanner("No hay espacio libre en la cuadrícula para agregar otra pieza.");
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
				? $"Se devolvieron {removed} piezas extra."
				: "No tienes piezas extra en el tablero.");
		EmitTelemetry();
		QueueRedraw();
	}

	private bool TryFindFreePosition(Vector2 tileSize, out Vector2 freePosition, AlgebraTile ignoreTile = null)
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

			if (IsInsideBoard(candidate, tileSize) && CanPlaceTile(ignoreTile, candidate, tileSize))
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

				if (IsInsideBoard(candidate, tileSize) && CanPlaceTile(ignoreTile, candidate, tileSize))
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
