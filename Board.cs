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

		string xSquaredTerm = xSquared == 1
			? "x²"
			: $"{xSquared}x²";

		string xTerm = xCount == 1
			? "x"
			: $"{xCount}x";

		return $"{xSquaredTerm} + {xTerm} + {units}";
	}
	private void GenerateTiles()
	{
		tiles.Clear();

		currentLevel = LevelGenerator.GenerateLevel(currentLevelNumber);
		
		tiles.Add((new AlgebraTile(
			AlgebraTileType.XSquared,
			new Vector2(30,30),
			new Vector2(UNITSIZE * 3, UNITSIZE * 3)
			)));

		int xCount = currentLevel.ExpectedX;

		for (int i = 0; i < xCount; i++)
		{
			tiles.Add(new AlgebraTile(
				AlgebraTileType.X,
				new Vector2(190, 30 + i * UNITSIZE),
				new Vector2(UNITSIZE * 3, UNITSIZE)));
		}

		int unitCount = currentLevel.ExpectedUnits;
		for (int i = 0; i < unitCount; i++)
		{
			tiles.Add(new AlgebraTile(
				AlgebraTileType.Unit,
				new Vector2(
					350 + (i%5) * UNITSIZE,
					30 + (i/5) * UNITSIZE),
				new Vector2(UNITSIZE, UNITSIZE)));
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
		GenerateTiles();
		instructionsLabel.Text =
			"Construye un rectángulo con las piezas proporcionadas.";




		nextLevelButton.Pressed += GoToNextLevel;
		nextLevelButton.Disabled = true;
		
		GetNode<Button>("../Buttons/RotateButton").Pressed
			+= RotateSelectedTile;

		GetNode<Button>("../Buttons/CheckButton").Pressed
			+= ValidateConstruction;

		QueueRedraw();
	}
	
	
	public override void _Draw()
	{
		
		DrawGrid();
		
		foreach (AlgebraTile tile in tiles)
				{
					Color color = tile.Type switch
					{
						AlgebraTileType.XSquared => Colors.CornflowerBlue,
						AlgebraTileType.X => Colors.Orange,
						AlgebraTileType.Unit => Colors.MediumSeaGreen, 

						_ => Colors.White
					};
					Color borderColor = tile == selectedTile
						? Colors.Yellow
						: Colors.White;
					
					DrawRect(
						new Rect2(tile.Position, tile.Size),
						color
						);
					DrawRect(
						new Rect2(tile.Position, tile.Size),
						borderColor,
						false,
						2f
						);

					string label = tile.Type switch
					{
						AlgebraTileType.XSquared => "x^2",
						AlgebraTileType.X => "x",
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
		{
			return false;
		}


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
		{
			return false;
		}

		horizontal = horizontalConstant == 0 ? "x" : $"x + {horizontalConstant}";
		vertical = verticalConstant == 0 ? "x" : $"x+{verticalConstant}";

		return true;
	}
}
