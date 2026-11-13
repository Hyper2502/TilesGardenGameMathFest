using Godot;
using System;
using System.Collections.Generic;
using Vector2 = Godot.Vector2;

public partial class Board : Control
{
	private const float UNITSIZE = 40f;
	private const float MIN_BOARD_PADDING = 30f;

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

		return new Rect2(new Vector2(MIN_BOARD_PADDING, MIN_BOARD_PADDING), new Vector2(gridW, gridH));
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
		if (selectedTile != null || selectedTiles.Count > 0 || isBoxSelecting)
		{
			QueueRedraw();
		}
	}

	public void ActivateHologramBlueprint()
	{
		showHologramBlueprint = true;
		SetNeutralBanner("Guía de Kiwi activada: rellena la silueta punteada verde sin dejar huecos.");
		QueueRedraw();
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

		return !GeometryValidator.HasOverlaps(tiles) &&
			   GeometryValidator.HasExpectedTiles(tiles, currentLevel) &&
			   GeometryValidator.HasCompatibleEdges(tiles) &&
			   GeometryValidator.FormsCompleteRectangle(tiles, UNITSIZE, new Vector2(MIN_BOARD_PADDING, MIN_BOARD_PADDING)) &&
			   GeometryValidator.ValidateAlgebraicArrangement(tiles, currentLevel, UNITSIZE, new Vector2(MIN_BOARD_PADDING, MIN_BOARD_PADDING));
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
					SetLoanBanner("Guía Paso 1/3: Como hay unidades negativas (-1), abre la pestaña morada Trueque (>) a la izquierda y pide un Par Nulo (+x / -x).");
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
		GetNodeOrNull<DialogueBox>("../../DialogueBox")?.IsActive == true;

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
			return;
		}

		currentLevelNumber = GameManager.CurrentLevelNumber;
		GetNodeOrNull<BiomeController>("../../BiomeController")
			?.ApplyForLevel(GameManager.CurrentMode, currentLevelNumber);
		GenerateTiles();
		expressionLabel.Text = BuildHeaderText();
		nextLevelButton.Disabled = true;
		ClearAllSelectionStates();
		if (tutorialStep <= 0)
			showHologramBlueprint = false;

		if (GetNodeOrNull<DialogueBox>("../../DialogueBox") is DialogueBox dialogue &&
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
		float snappedX = MIN_BOARD_PADDING + MathF.Round((position.X - MIN_BOARD_PADDING) / UNITSIZE) * UNITSIZE;
		float snappedY = MIN_BOARD_PADDING + MathF.Round((position.Y - MIN_BOARD_PADDING) / UNITSIZE) * UNITSIZE;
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
			AdvanceGuidedTutorialOnAction(placedTile: true, rotatedTile: false, loanedNullPair: false);
			QueueRedraw();
			return true;
		}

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
			AdvanceGuidedTutorialOnAction(placedTile: true, rotatedTile: false, loanedNullPair: false);
			QueueRedraw();
			return true;
		}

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

		if (isFloating)
		{
			selectedTile.Rotate();
			selectedTile.Position = ClampToBoard(selectedTile.Position, selectedTile.Size);
			dragOffset = -selectedTile.Size * 0.5f;
			QueueRedraw();
			return;
		}

		if (IsInsideBoard(selectedTile.Position, newSize) &&
			CanPlaceTile(selectedTile, selectedTile.Position, newSize))
		{
			selectedTile.Rotate();
			floatingOrigin = selectedTile.Position;
			AdvanceGuidedTutorialOnAction(placedTile: false, rotatedTile: true, loanedNullPair: false);
			QueueRedraw();
			return;
		}

		Vector2 centeredSnap = SnapToGrid(selectedTile.Position + (selectedTile.Size - newSize) * 0.5f);
		if (IsInsideBoard(centeredSnap, newSize) &&
			CanPlaceTile(selectedTile, centeredSnap, newSize))
		{
			selectedTile.Rotate();
			selectedTile.Position = centeredSnap;
			floatingOrigin = centeredSnap;
			AdvanceGuidedTutorialOnAction(placedTile: false, rotatedTile: true, loanedNullPair: false);
			QueueRedraw();
			return;
		}

		floatingOrigin = selectedTile.Position;
		selectedTile.Rotate();
		selectedTile.Position = ClampToBoard(selectedTile.Position, selectedTile.Size);
		isFloating = true;
		dragOffset = -selectedTile.Size * 0.5f;
		SetNeutralBanner("Pieza rotada: mueve el ratón a un espacio libre y haz clic para colocarla.");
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
		ClearAllSelectionStates();
		loanSlotIndex = 0;
		netLoanBalance = 0;

		if (generateNewLevel || currentLevel == null)
		{
			currentLevelNumber = GameManager.CurrentLevelNumber;
			currentLevel = GameManager.CreateCurrentLevel();
			streakRecordedForLevel = false;
		}

		int xSquaredCount = Math.Max(1, currentLevel.XSquaredTileCount);
		const int maxXSqRows = 3;
		int xSqCols = Math.Max(1, (xSquaredCount + maxXSqRows - 1) / maxXSqRows);
		float xSqSide = UNITSIZE * 3f;

		for (int i = 0; i < xSquaredCount; i++)
		{
			Vector2 pos = new Vector2(
				MIN_BOARD_PADDING + (i / maxXSqRows) * xSqSide,
				MIN_BOARD_PADDING + (i % maxXSqRows) * xSqSide
			);

			tiles.Add(TileSignFactory.CreatePositiveXSquared(
				pos,
				new Vector2(xSqSide, xSqSide)
			));
		}

		int xCount = currentLevel.XTileCount;
		bool negativeX = currentLevel.ExpectedX < 0;
		const int maxXRows = 9;
		int xCols = Math.Max(1, (xCount + maxXRows - 1) / maxXRows);
		float xStartX = MIN_BOARD_PADDING + xSqCols * xSqSide + UNITSIZE;

		for (int i = 0; i < xCount; i++)
		{
			Vector2 position = new Vector2(
				xStartX + (i / maxXRows) * (UNITSIZE * 4f),
				MIN_BOARD_PADDING + (i % maxXRows) * UNITSIZE
			);

			Vector2 size = new Vector2(UNITSIZE * 3f, UNITSIZE);

			AlgebraTile xTile = negativeX
				? TileSignFactory.CreateNegativeX(position, size)
				: TileSignFactory.CreatePositiveX(position, size);

			tiles.Add(xTile);
		}

		int unitCount = currentLevel.UnitTileCount;
		bool negativeUnits = currentLevel.ExpectedUnits < 0;
		float unitStartX = xStartX + xCols * (UNITSIZE * 4f);

		for (int i = 0; i < unitCount; i++)
		{
			Vector2 position = new Vector2(
				unitStartX + (i % 5) * UNITSIZE,
				MIN_BOARD_PADDING + (i / 5) * UNITSIZE
			);

			Vector2 size = new Vector2(UNITSIZE, UNITSIZE);

			AlgebraTile unitTile = negativeUnits
				? TileSignFactory.CreateNegativeUnit(position, size)
				: TileSignFactory.CreatePositiveUnit(position, size);

			tiles.Add(unitTile);
		}

		constructionValidated = false;
		horizontalFactor = "";
		verticalFactor = "";
		expressionLabel.Text = BuildHeaderText();
		SetNeutralBanner("Construye un rectángulo cerrado con las piezas (puedes arrastrar en vacío para seleccionar varias).");
		InitializeGuidedTutorialForCurrentLevel();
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
			SetErrorBanner("Diagnóstico: Hay piezas encimadas unas sobre otras. Coloca cada pieza en celdas libres.");
			QueueRedraw();
			return;
		}

		if (!GeometryValidator.HasCompatibleEdges(tiles))
		{
			SetErrorBanner("Diagnóstico de signos: Una unidad tiene un borde verde (+) tocando un borde rojo (-). Haz doble clic en la unidad con costura roja punteada para rotarla.");
			QueueRedraw();
			return;
		}

		if (!GeometryValidator.HasExpectedTiles(tiles, currentLevel))
		{
			SetErrorBanner(
				netLoanBalance != 0
					? $"Diagnóstico de trueque: El préstamo con Barnaby está desbalanceado ({netLoanBalance:+#;-#;0}x). Los préstamos deben sumar cero (+x con -x)."
					: "Diagnóstico algebraico: La suma de las piezas no coincide con el polinomio objetivo.");
			QueueRedraw();
			return;
		}

		if (!GeometryValidator.FormsCompleteRectangle(
			tiles,
			UNITSIZE,
			new Vector2(MIN_BOARD_PADDING, MIN_BOARD_PADDING)))
		{
			if (currentLevel.ExpectedUnits < 0 && !tiles.Exists(t => t.IsLoaned))
				SetErrorBanner("Diagnóstico de Par Nulo: Como las unidades son negativas, abre Trueque (>) a la izquierda y pide un Par Nulo (+x / -x) para completar los lados.");
			else
				SetErrorBanner("Diagnóstico geométrico: Todavía quedan huecos vacíos o bordes irregulares. Todas las piezas deben formar un único rectángulo cerrado.");
			QueueRedraw();
			return;
		}

		if (!GeometryValidator.IsXSquaredBlockCompact(tiles, UNITSIZE))
		{
			SetErrorBanner($"Diagnóstico cuadrático: Une las {currentLevel.ExpectedXSquared} piezas +x² formando un bloque rectangular compacto de {currentLevel.Alpha}x por {currentLevel.Beta}x.");
			QueueRedraw();
			return;
		}

		if (!GeometryValidator.XSquaredTouchesCorner(tiles))
		{
			SetErrorBanner("Diagnóstico de estructura: El bloque +x² debe estar anclado en una de las cuatro esquinas del rectángulo.");
			QueueRedraw();
			return;
		}

		if (!TryCalculateFactors(out string horizontal, out string vertical))
		{
			SetErrorBanner("Diagnóstico de franjas: No mezcles piezas +x (doradas) y -x (moradas) en el mismo lado; agrupa cada signo en su propia franja.");
			QueueRedraw();
			return;
		}

		bool isValid = GeometryValidator.ValidateAlgebraicArrangement(
			tiles,
			currentLevel,
			UNITSIZE,
			new Vector2(MIN_BOARD_PADDING, MIN_BOARD_PADDING));

		if (!isValid)
		{
			SetErrorBanner("Diagnóstico de alineación: Alinea las barras X con los lados del bloque +x² y agrupa las unidades en la esquina opuesta.");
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

		expressionLabel.Text = BuildHeaderText();
		SetSuccessBanner($"¡Cosecha perfecta! Factores descubiertos: ({horizontal})({vertical})");
		nextLevelButton.Disabled = false;
		QueueRedraw();
	}

	private void OnResetButtonPressed()
	{
		if (IsDialogueActive())
			return;

		GenerateTiles(false);
		ClearAllSelectionStates();
		constructionValidated = false;
		horizontalFactor = "";
		verticalFactor = "";
		nextLevelButton.Disabled = true;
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
		GetNodeOrNull<BiomeController>("../../BiomeController")
			?.ApplyForLevel(GameManager.CurrentMode, currentLevelNumber);
		GenerateTiles();
		nextLevelButton.Disabled = true;
		ClearAllSelectionStates();
		if (tutorialStep <= 0)
			showHologramBlueprint = false;

		if (GetNodeOrNull<DialogueBox>("../../DialogueBox") is DialogueBox dialogue &&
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

		loanNullPairButton = GetNodeOrNull<Button>("../../LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanNullPairButton");
		loanPositiveXButton = GetNode<Button>("../../LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanPositiveXButton");
		loanNegativeXButton = GetNode<Button>("../../LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanNegativeXButton");
		returnLoansButton = GetNodeOrNull<Button>("../../LoanDrawerRoot/DrawerPanel/VBoxContainer/ReturnLoansButton");

		if (loanNullPairButton != null)
			loanNullPairButton.Pressed += LoanNullPair;
		loanPositiveXButton.Pressed += LoanPositiveX;
		loanNegativeXButton.Pressed += LoanNegativeX;
		if (returnLoansButton != null)
			returnLoansButton.Pressed += ReturnLoanedTiles;

		GenerateTiles();

		nextLevelButton.Pressed += GoToNextLevel;
		nextLevelButton.Disabled = true;
		resetLevelButton.Pressed += OnResetButtonPressed;
		if (rotateBtn != null)
			rotateBtn.Pressed += RotateSelectedTile;
		if (checkBtn != null)
			checkBtn.Pressed += ValidateConstruction;

		QueueRedraw();
	}

	private void DrawTileEdges(AlgebraTile tile)
	{
		float thickness = tile.Type == AlgebraTileType.Unit ? 2.8f : 2.3f;
		const float inset = 3.5f;
		float cornerTrimH = MathF.Min(10f, tile.Size.X * 0.16f);
		float cornerTrimV = MathF.Min(10f, tile.Size.Y * 0.16f);

		Color topColor = WarmPasturePalette.GetEdgeColor(WarmPasturePalette.GetEffectiveEdgeSign(tile, "Top"));
		Color bottomColor = WarmPasturePalette.GetEdgeColor(WarmPasturePalette.GetEffectiveEdgeSign(tile, "Bottom"));
		Color leftColor = WarmPasturePalette.GetEdgeColor(WarmPasturePalette.GetEffectiveEdgeSign(tile, "Left"));
		Color rightColor = WarmPasturePalette.GetEdgeColor(WarmPasturePalette.GetEffectiveEdgeSign(tile, "Right"));

		DrawLine(
			tile.Position + new Vector2(cornerTrimH, inset),
			tile.Position + new Vector2(tile.Size.X - cornerTrimH, inset),
			topColor,
			thickness);

		DrawLine(
			tile.Position + new Vector2(cornerTrimH, tile.Size.Y - inset),
			tile.Position + new Vector2(tile.Size.X - cornerTrimH, tile.Size.Y - inset),
			bottomColor,
			thickness);

		DrawLine(
			tile.Position + new Vector2(inset, cornerTrimV),
			tile.Position + new Vector2(inset, tile.Size.Y - cornerTrimV),
			leftColor,
			thickness);

		DrawLine(
			tile.Position + new Vector2(tile.Size.X - inset, cornerTrimV),
			tile.Position + new Vector2(tile.Size.X - inset, tile.Size.Y - cornerTrimV),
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
		if (currentLevel == null)
			return new Rect2(new Vector2(MIN_BOARD_PADDING, MIN_BOARD_PADDING), new Vector2(UNITSIZE * 4f, UNITSIZE * 4f));

		float widthPx = (3 * currentLevel.Alpha + Math.Abs(currentLevel.FactorA)) * UNITSIZE;
		float heightPx = (3 * currentLevel.Beta + Math.Abs(currentLevel.FactorB)) * UNITSIZE;

		Vector2 anchor = new Vector2(MIN_BOARD_PADDING, MIN_BOARD_PADDING);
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

		Rect2 gridRect = GetGridRect();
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
			Color baseColor = WarmPasturePalette.GetTileFillColor(tile);
			bool isSelected = (tile == selectedTile) || selectedTiles.Contains(tile);
			bool isTileFloating = (isFloating && tile == selectedTile) || (isFloatingGroup && selectedTiles.Contains(tile));

			Color fillColor = isSelected
				? baseColor.Lightened(0.05f + 0.07f * pulse)
				: baseColor;

			Rect2 tileRect = new Rect2(tile.Position, tile.Size);

			if (isTileFloating)
			{
				DrawRect(
					new Rect2(tile.Position + new Vector2(4f, 6f), tile.Size),
					new Color(0.16f, 0.11f, 0.07f, 0.18f));
			}

			// 1. Fondo base de la parcela
			DrawRect(tileRect, fillColor);

			// 2. Textura ilustrada del cultivo (Sandías, Zanahorias, Tomates / Remolachas, Rábanos)
			Texture2D cropTex = WarmPasturePalette.GetTileCropTexture(tile);
			if (cropTex != null)
			{
				Color texModulate = isSelected
					? new Color(1.06f, 1.06f, 1.02f, 0.94f)
					: new Color(1f, 1f, 1f, 0.90f);
				DrawTextureRect(cropTex, tileRect.Grow(-2f), false, texModulate);
			}

			// 3. Costuras sutiles de signos (+) y (-) en los 4 bordes
			DrawTileEdges(tile);

			// 4. Contorno exterior de la parcela
			Color borderColor = isSelected
				? new Color(1.0f, 0.96f, 0.82f, 0.35f + 0.30f * pulse)
				: WarmPasturePalette.TileOutline;
			DrawRect(tileRect, borderColor, false, isSelected ? 2.4f : 1.6f);

			// 5. Etiqueta matemática compacta estilo "cartelito de huerto" en el centro
			string label = WarmPasturePalette.GetTileLabel(tile);
			const int tileFontSize = 16;
			Vector2 textSize = eqFont.GetStringSize(label, fontSize: tileFontSize);

			Vector2 badgeSize = new Vector2(textSize.X + 10f, textSize.Y + 2f);
			Rect2 badgeRect = new Rect2(
				tile.Position + (tile.Size - badgeSize) * 0.5f,
				badgeSize);

			bool isNegativeTile = tile.AreaSign < 0;
			Color badgeBg = isNegativeTile
				? new Color(0.24f, 0.12f, 0.21f, 0.78f) // Cartelito ciruela oscuro translúcido (Barnaby)
				: new Color(1.00f, 0.98f, 0.92f, 0.82f); // Cartelito pergamino claro translúcido (Kiwi)
			Color badgeBorder = isNegativeTile
				? new Color(0.85f, 0.68f, 0.82f, 0.55f)
				: new Color(0.45f, 0.30f, 0.18f, 0.55f);
			Color badgeTextCol = isNegativeTile
				? new Color("FFFDF9")
				: WarmPasturePalette.EspressoText;

			DrawRect(badgeRect, badgeBg);
			DrawRect(badgeRect, badgeBorder, false, 1.2f);

			Vector2 textPosition = new Vector2(
				tile.Position.X + (tile.Size.X - textSize.X) * 0.5f,
				tile.Position.Y + (tile.Size.Y + textSize.Y) * 0.5f - 3f);

			DrawString(
				eqFont,
				textPosition,
				label,
				fontSize: tileFontSize,
				modulate: badgeTextCol
			);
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

			Vector2 horizontalPosition = new Vector2((minX + maxX - horizontalSize.X) / 2, minY - 8);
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

			Vector2 verticalPosition = new Vector2(minX - 22, (minY + maxY - verticalSize.Y) / 2);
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

	private void StartFloatingGroup(AlgebraTile clickedAnchor, Vector2 mousePosition)
	{
		isFloatingGroup = true;
		isFloating = false;
		selectedTile = null;
		groupAnchorTile = clickedAnchor;
		pickPressPosition = mousePosition;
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
					dragOffset = hitTile.Position - mousePosition;
					ignoreNextRelease = false;
					constructionValidated = false;
					isHoveringRotateHandle = IsPointOnRotateHandle(mousePosition, selectedTile);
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

			if (isBoxSelecting)
			{
				boxSelectCurrent = new Vector2(
					Mathf.Clamp(mousePosition.X, 0f, Size.X),
					Mathf.Clamp(mousePosition.Y, 0f, Size.Y));
				UpdateMarqueeSelection();
				QueueRedraw();
				return;
			}

			bool hoverHandle = selectedTile != null && selectedTiles.Count <= 1 && IsPointOnRotateHandle(mousePosition, selectedTile);
			if (hoverHandle != isHoveringRotateHandle)
			{
				isHoveringRotateHandle = hoverHandle;
				QueueRedraw();
			}

			if (isFloatingGroup && groupAnchorTile != null && groupFloatingOrigins.TryGetValue(groupAnchorTile, out Vector2 anchorOrigin))
			{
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
			SetLoanBanner("Trueque con Barnaby: recibiste un Par Nulo (+x y -x). Suma neta = 0.");
			AdvanceGuidedTutorialOnAction(placedTile: false, rotatedTile: false, loanedNullPair: true);
		}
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
			return;

		SetLoanBanner(
			negative
				? $"Has solicitado una raíz -x (Balance de préstamo: {netLoanBalance:+#;-#;0}x)."
				: $"Has solicitado un cultivo +x (Balance de préstamo: {netLoanBalance:+#;-#;0}x).");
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

		int removed = tiles.RemoveAll(t => t.IsLoaned);
		loanSlotIndex = 0;
		netLoanBalance = 0;
		ClearAllSelectionStates();

		constructionValidated = false;
		horizontalFactor = "";
		verticalFactor = "";
		nextLevelButton.Disabled = true;

		SetLoanBanner(
			removed > 0
				? $"Se devolvieron {removed} piezas prestadas a la madriguera de Barnaby."
				: "No tienes piezas prestadas activas en el tablero.");
		QueueRedraw();
	}

	private bool TryFindFreePosition(Vector2 tileSize, out Vector2 freePosition)
	{
		Rect2 gridRect = GetGridRect();
		const float shelfOriginX = 590f;
		float columnStep = UNITSIZE * 4f;

		int rowsPerColumn = Math.Max(1, (int)((gridRect.End.Y - MIN_BOARD_PADDING - tileSize.Y) / UNITSIZE));
		int colsAvailable = Math.Max(1, (int)((gridRect.End.X - shelfOriginX - tileSize.X) / columnStep) + 1);
		int totalShelfSlots = rowsPerColumn * colsAvailable;

		for (int attempt = 0; attempt < totalShelfSlots; attempt++)
		{
			int k = (loanSlotIndex + attempt) % totalShelfSlots;
			int col = k / rowsPerColumn;
			int row = k % rowsPerColumn;

			Vector2 candidate = new Vector2(
				shelfOriginX + col * columnStep,
				MIN_BOARD_PADDING + row * UNITSIZE);

			if (IsInsideBoard(candidate, tileSize) && CanPlaceTile(null, candidate, tileSize))
			{
				loanSlotIndex = k + 1;
				freePosition = candidate;
				return true;
			}
		}

		freePosition = Vector2.Zero;
		return false;
	}
}
