using Godot;
using System;
using System.Collections.Generic;
using Vector2 = Godot.Vector2;

public partial class Board : Control
{
	private const float UNITSIZE = 40f;

	private Button nextLevelButton;
	private readonly List<AlgebraTile> tiles = new();
	private Label instructionsLabel;
	private AlgebraTile selectedTile = null;
	private Vector2 dragOffset = Vector2.Zero;
	private bool isDragging = false;
	private Button resetLevelButton;
	private Button loanPositiveXButton;
	private Button loanNegativeXButton;
	private Label expressionLabel;
	private AlgebraLevel currentLevel;
	private int currentLevelNumber = 1;
	private bool constructionValidated = false;
	private string horizontalFactor = "";
	private string verticalFactor = "";
	
	private void GoToNextLevel()
	{
		if (!constructionValidated)
			return;

		currentLevelNumber++;

		GenerateTiles();

		expressionLabel.Text =
			$"Nivel {currentLevelNumber}: {BuildExpression()}";

		instructionsLabel.Text =
			"Construye un rectángulo con las piezas proporcionadas.";

		nextLevelButton.Disabled = true;

		selectedTile = null;

		QueueRedraw();
	}
	private void DrawGrid()
	{
		float gridSize = UNITSIZE;
		Color gridColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);

		for (float x = 30; x < Size.X; x += gridSize)
		{
			DrawLine(
				new Vector2(x, 30),
				new Vector2(x, Size.Y),
				gridColor);
		}
		
		for (float y = 30; y < Size.Y; y += gridSize)
		{
			DrawLine(
				new Vector2(30, y),
				new Vector2(Size.X, y),
				gridColor);
		}
	}

	private Vector2 SnapToGrid(Vector2 position)
	{
		float gridOrigin = 30f;
		
		float snappedX = gridOrigin + MathF.Round((position.X - gridOrigin)/ UNITSIZE) * UNITSIZE;
		float snappedY = gridOrigin + MathF.Round((position.Y - gridOrigin) / UNITSIZE) * UNITSIZE;

		return new Vector2(snappedX, snappedY);
	}

	private void RotateSelectedTile()
	{
		if (selectedTile == null)
			return;
		Vector2 newSize = new Vector2(
			selectedTile.Size.Y,
			selectedTile.Size.X);

		if (!CanPlaceTile(selectedTile, selectedTile.Position, newSize))
			return;


		constructionValidated = false;
		selectedTile.Rotate();
		QueueRedraw();
	}

	private bool CanPlaceTile(AlgebraTile movingTile, Vector2 newPosition, Vector2 newSize)
	{
		Rect2 newRect = new Rect2(newPosition, newSize);

		foreach (AlgebraTile tile in tiles)
		{
			if (tile == movingTile)
			{
				continue;
			}

			Rect2 otherRect = new Rect2(
				tile.Position,
				tile.Size);

			if (newRect.Intersects(otherRect))
			{
				return false;
			}

			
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
		{
			expression += xCount == 1
				? " + x"
				: $" + {xCount}x";
		}
		else if (xCount < 0)
		{
			expression += xCount == -1
				? " - x"
				: $" - {Math.Abs(xCount)}x";
		}

		if (units > 0)
		{
			expression += $" + {units}";
		}
		else if (units < 0)
		{
			expression += $" - {Math.Abs(units)}";
		}

		return expression;
	}
	private void GenerateTiles(bool generateNewLevel = true)
	{
		tiles.Clear();
		if(generateNewLevel || currentLevel == null)
			currentLevel = LevelGenerator.GenerateLevel(currentLevelNumber);

		// X²: siempre positiva porque nuestros niveles
		// utilizan expresiones mónicas.
		tiles.Add(TileSignFactory.CreatePositiveXSquared(
			new Vector2(30, 30),
			new Vector2(UNITSIZE * 3, UNITSIZE * 3)
		));

		// Piezas X
		int xCount = currentLevel.XTileCount;

		bool negativeX = currentLevel.ExpectedX < 0;

		for (int i = 0; i < xCount; i++)
		{
			Vector2 position = new Vector2(
				190,
				30 + i * UNITSIZE
			);

			Vector2 size = new Vector2(
				UNITSIZE * 3,
				UNITSIZE
			);

			AlgebraTile xTile = negativeX
				? TileSignFactory.CreateNegativeX(position, size)
				: TileSignFactory.CreatePositiveX(position, size);

			tiles.Add(xTile);
		}

		// Unidades
		int unitCount = currentLevel.UnitTileCount;

		bool negativeUnits = currentLevel.ExpectedUnits < 0;

		for (int i = 0; i < unitCount; i++)
		{
			Vector2 position = new Vector2(
				350 + (i % 5) * UNITSIZE,
				30 + (i / 5) * UNITSIZE
			);

			Vector2 size = new Vector2(
				UNITSIZE,
				UNITSIZE
			);

			AlgebraTile unitTile = negativeUnits
				? TileSignFactory.CreateNegativeUnit(position, size)
				: TileSignFactory.CreatePositiveUnit(position, size);

			tiles.Add(unitTile);
		}

		constructionValidated = false;
		horizontalFactor = "";
		verticalFactor = "";

		GD.Print(BuildExpression());

		expressionLabel.Text = BuildExpression();
		instructionsLabel.Text = "Construye un rectangulo con las piezas proporcionadas.";

		QueueRedraw();
	}
	private bool IsInsideBoard(Vector2 position, Vector2 tileSize)
	{
		Rect2 tileRect = new Rect2(position, tileSize);
		Rect2 boardRect = new Rect2(Vector2.Zero, Size);

		return boardRect.Encloses(tileRect);
	}

	private void ValidateConstruction()
	{
		constructionValidated = false;
		if (GeometryValidator.HasOverlaps(tiles))
		{
			instructionsLabel.Text = "Hay piezas encimas de otras piezas!";
			QueueRedraw();
			return;
		}

		if (!GeometryValidator.FormsCompleteRectangle(
				tiles, UNITSIZE, new Vector2(30, 30)))
		{
			
			instructionsLabel.Text = ("Todavía no formas un rectángulo completo.");
			QueueRedraw();
			return;
		}
		
		if (!GeometryValidator.HasExpectedTiles(tiles, currentLevel))
		{
			instructionsLabel.Text = ("La cantidad de piezas no corresponde al nivel.");
			QueueRedraw();
			return;
		}

		if (!TryCalculateFactors(out string horizontal, out string vertical))
		{
			instructionsLabel.Text = ("No se pudieron calcular los factores.");
			QueueRedraw();
			return;
		}

		bool isValid =
			GeometryValidator.ValidateAlgebraicArrangement(tiles, currentLevel, UNITSIZE, new Vector2(30, 30));

		if (!isValid)
		{
			
			instructionsLabel.Text = ("El rectangulo esta completo, pero la construccion no es una factorizacion valida!");
			QueueRedraw();
			
			return;
		}
		
		horizontalFactor = horizontal;
		verticalFactor = vertical;
		constructionValidated = true;
		instructionsLabel.Text = ("Has acomodado las piezas de la mejor forma!");

		nextLevelButton.Disabled = false;
		QueueRedraw();
	}

	private void OnResetButtonPressed()
	{
		GenerateTiles(false);

		selectedTile = null;
		isDragging = false;

		constructionValidated = false;
		horizontalFactor = "";
		verticalFactor = "";

		nextLevelButton.Disabled = true;

		QueueRedraw();
	}
	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo && keyEvent.Keycode == Key.R)
		{
			RotateSelectedTile();
		}
	}

	public override void _Ready()
	{
		expressionLabel = GetNode<Label>("../ExpressionLabel");
		instructionsLabel = GetNode<Label>("../InstructionsLabel");
		nextLevelButton = GetNode<Button>("../Buttons/NextLevelButton");
		resetLevelButton = GetNode<Button>("../Buttons/ResetButton");
		loanPositiveXButton =
			GetNode<Button>("../../LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanPositiveXButton");

		loanNegativeXButton =
			GetNode<Button>("../../LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanNegativeXButton");

		loanPositiveXButton.Pressed += LoanPositiveX;
		loanNegativeXButton.Pressed += LoanNegativeX;
		GenerateTiles();
		instructionsLabel.Text =
			"Construye un rectángulo con las piezas proporcionadas.";




		nextLevelButton.Pressed += GoToNextLevel;
		nextLevelButton.Disabled = true;

		resetLevelButton.Pressed += OnResetButtonPressed;
		
		GetNode<Button>("../Buttons/RotateButton").Pressed
			+= RotateSelectedTile;

		GetNode<Button>("../Buttons/CheckButton").Pressed
			+= ValidateConstruction;
		AlgebraLevel test = new AlgebraLevel(1, 1, 1);

		GD.Print("X²: ", test.ExpectedXSquared);
		GD.Print("X: ", test.ExpectedX);
		GD.Print("Units: ", test.ExpectedUnits);

		GD.Print("X pieces: ", test.XTileCount);
		GD.Print("Unit pieces: ", test.UnitTileCount);
		QueueRedraw();
	}
	
	private void DrawTileEdges(AlgebraTile tile)
	{
		if (tile.Type != AlgebraTileType.Unit)
			return;

		float thickness = 5f;

		Color positiveColor = Colors.LimeGreen;
		Color negativeColor = Colors.Red;

		// Top
		DrawLine(
			tile.Position,
			new Vector2(tile.Position.X + tile.Size.X, tile.Position.Y),
			tile.Top == EdgeSign.Positive ? positiveColor : negativeColor,
			thickness
		);

		// Bottom
		DrawLine(
			new Vector2(tile.Position.X, tile.Position.Y + tile.Size.Y),
			tile.Position + tile.Size,
			tile.Bottom == EdgeSign.Positive ? positiveColor : negativeColor,
			thickness
		);

		// Left
		DrawLine(
			tile.Position,
			new Vector2(tile.Position.X, tile.Position.Y + tile.Size.Y),
			tile.Left == EdgeSign.Positive ? positiveColor : negativeColor,
			thickness
		);

		// Right
		DrawLine(
			new Vector2(tile.Position.X + tile.Size.X, tile.Position.Y),
			tile.Position + tile.Size,
			tile.Right == EdgeSign.Positive ? positiveColor : negativeColor,
			thickness
		);
	}
	
	public override void _Draw()
	{
		
		DrawGrid();
		
		foreach (AlgebraTile tile in tiles)
				{
					Color color = tile.Type switch
					{
						AlgebraTileType.XSquared => Colors.CornflowerBlue,
						AlgebraTileType.NegativeXSquared => Colors.BlueViolet,
						AlgebraTileType.X => Colors.Orange,
						AlgebraTileType.NegativeX => Colors.Red,
						AlgebraTileType.Unit => Colors.MediumSeaGreen,

						_ => Colors.White
					};
					Color borderColor = tile == selectedTile
						? Colors.Yellow
						: Colors.White;
					
					// Dibujar el interior de la pieza
					DrawRect(
						new Rect2(tile.Position, tile.Size),
						color
					);

// Dibujar los cuatro bordes según sus signos
					DrawTileEdges(tile);

// Dibujar el contorno exterior y la selección
					DrawRect(
						new Rect2(tile.Position, tile.Size),
						borderColor,
						false,
						2f
					);

					string label = tile.Type switch
					{
						AlgebraTileType.XSquared => "x^2",
						AlgebraTileType.NegativeXSquared => "-x^2",
						AlgebraTileType.X => "x",
						AlgebraTileType.NegativeX => "-x",
						AlgebraTileType.Unit => "1",
						_ => "?"
					};


					Vector2 textSize =
						ThemeDB.FallbackFont.GetStringSize(label, fontSize: 18);
					
					Vector2 textPosition = tile.Position + (tile.Size - textSize) / 2 + new Vector2(0,textSize.Y);
					
					DrawString(
						ThemeDB.FallbackFont,
						textPosition,
						label,
						fontSize: 18,
						modulate: Colors.White
						);
				}

		if (constructionValidated)
		{
			
			float minX = float.MaxValue;
			float minY = float.MaxValue;
			float maxX = float.MinValue;
			float maxY = float.MinValue;

			foreach (AlgebraTile tile in tiles)
			{
				minX = Math.Min(minX, tile.Position.X);
				minY = Math.Min(minY, tile.Position.Y);

				maxX = Math.Max(maxX, tile.Position.X + tile.Size.X);
				maxY = Math.Max(maxY, tile.Position.Y + tile.Size.Y);
			}

			Vector2 horizontalSize = ThemeDB.FallbackFont.GetStringSize(horizontalFactor, fontSize: 22);
			Vector2 verticalSize = ThemeDB.FallbackFont.GetStringSize(verticalFactor, fontSize: 22);		
			
			Vector2 horizontalPosition = new Vector2((minX + maxX - horizontalSize.X) / 2, minY-8);
			
			DrawString(
				ThemeDB.FallbackFont,
				horizontalPosition,
				horizontalFactor,
				fontSize: 22,
				modulate: Colors.Gold);
			
			Vector2 verticalPosition = new Vector2(
				minX - 24, (minY + maxY - verticalSize.Y) / 2);
			
			DrawSetTransform(verticalPosition, -Mathf.Pi / 2);
			
			
			
			DrawString(
				ThemeDB.FallbackFont,
				new Vector2(-verticalSize.X/2, verticalSize.Y / 2),
				verticalFactor,
				fontSize: 22,
				modulate: Colors.Gold);
			
			DrawSetTransform(Vector2.Zero, 0);
		}
		
		
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseButton mouseButton && mouseButton.ButtonIndex == MouseButton.Left)
		{
			Vector2 mousePosition = GetLocalMousePosition();
			if (mouseButton.Pressed)
			{
				selectedTile = null;

				for (int i = tiles.Count - 1; i >= 0; i--)
				{
					AlgebraTile tile = tiles[i];

					Rect2 tileRect = new Rect2(
						tile.Position,
						tile.Size
					);

					if (tileRect.HasPoint(mousePosition))
					{
						selectedTile = tile;

						dragOffset = tile.Position - mousePosition;
						QueueRedraw();
						break;
					}
				}
			}else if (selectedTile != null)
			{
				Vector2 snappedPosition = SnapToGrid(selectedTile.Position);

				if (CanPlaceTile(selectedTile, snappedPosition, selectedTile.Size))
				{
					selectedTile.Position = snappedPosition;
				}
				
				selectedTile = null;
				QueueRedraw();

			}
		}

		if (@event is InputEventMouseMotion && selectedTile != null)
		{
			Vector2 newPosition = GetLocalMousePosition() + dragOffset;

			if (IsInsideBoard(newPosition, selectedTile.Size))
			{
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

	foreach (AlgebraTile tile in tiles)
	{
		minX = Math.Min(minX, tile.Position.X);
		minY = Math.Min(minY, tile.Position.Y);
		maxX = Math.Max(maxX, tile.Position.X + tile.Size.X);
		maxY = Math.Max(maxY, tile.Position.Y + tile.Size.Y);
	}

	int width = (int)MathF.Round((maxX - minX) / UNITSIZE);
	int height = (int)MathF.Round((maxY - minY) / UNITSIZE);

	int horizontalConstant = width - 3;
	int verticalConstant = height - 3;

	if (horizontalConstant < 0 || verticalConstant < 0)
		return false;

	// Las piezas X verticales determinan el signo horizontal.
	int horizontalSign = 1;

	if (horizontalConstant > 0 &&
		!TryGetXStripSign(true, out horizontalSign))
		return false;

	// Las piezas X horizontales determinan el signo vertical.
	int verticalSign = 1;

	if (verticalConstant > 0 &&
		!TryGetXStripSign(false, out verticalSign))
		return false;

	horizontal = FormatFactor(horizontalConstant, horizontalSign);
	vertical = FormatFactor(verticalConstant, verticalSign);

	return true;
}

private bool TryGetXStripSign(bool verticalStrip, out int sign)
{
	sign = 1;
	bool found = false;

	foreach (AlgebraTile tile in tiles)
	{
		if (tile.Type != AlgebraTileType.X &&
			tile.Type != AlgebraTileType.NegativeX)
			continue;

		bool isVertical = tile.Size.Y > tile.Size.X;

		if (isVertical != verticalStrip)
			continue;

		int currentSign = tile.AreaSign;

		if (!found)
		{
			sign = currentSign;
			found = true;
		}
		else if (sign != currentSign)
		{
			// Las piezas de una misma franja tienen signos distintos.
			return false;
		}
	}

	return found;
}

private string FormatFactor(int constant, int sign)
{
	if (constant == 0)
		return "x";

	return sign < 0
		? $"x - {constant}"
		: $"x + {constant}";
}



private void LoanPositiveX()
{
	CreateLoanedX(false);
}

private void LoanNegativeX()
{
	CreateLoanedX(true);
}

private void CreateLoanedX(bool negative)
{
	Vector2 size = new Vector2(UNITSIZE * 3, UNITSIZE);

	if (!TryFindFreePosition(size, out Vector2 position))
	{
		instructionsLabel.Text =
			"No hay espacio libre para colocar otra pieza.";

		return;
	}

	AlgebraTile tile = negative
		? TileSignFactory.CreateNegativeX(position, size)
		: TileSignFactory.CreatePositiveX(position, size);

	tile.IsLoaned = true;

	tiles.Add(tile);

	constructionValidated = false;
	horizontalFactor = "";
	verticalFactor = "";

	nextLevelButton.Disabled = true;

	instructionsLabel.Text = negative
		? "Has solicitado una pieza -x."
		: "Has solicitado una pieza +x.";

	QueueRedraw();
}

private bool TryFindFreePosition(
	Vector2 tileSize,
	out Vector2 freePosition)
{
	const float origin = 30f;
	const float margin = 10f;

	freePosition = Vector2.Zero;

	float maxX = Size.X - tileSize.X;
	float maxY = Size.Y - tileSize.Y;

	for (float y = origin; y <= maxY; y += UNITSIZE)
	{
		for (float x = origin; x <= maxX; x += UNITSIZE)
		{
			Vector2 candidate = new Vector2(x, y);

			if (!CanPlaceTile(null, candidate, tileSize))
				continue;

			if (!IsInsideBoard(candidate, tileSize))
				continue;

			freePosition = candidate;
			return true;
		}
	}

		return false;
	}

}
