using Godot;
using System;
using System.Collections.Generic;

public enum RectangleRelationship
{
	Overlapping,
	TouchingEdges,
	TouchingCorners,
	Separated
}

public static class GeometryValidator
{
	private const float Tolerance = 0.001f;

	public static RectangleRelationship AnalyzeRelationship(Rect2 first, Rect2 second)
	{
		float firstRight = first.Position.X + first.Size.X;
		float firstBottom = first.Position.Y + first.Size.Y;

		float secondRight = second.Position.X + second.Size.X;
		float secondBottom = second.Position.Y + second.Size.Y;
		
		float overlapX = Math.Min(firstRight, secondRight) - Math.Max(first.Position.X, second.Position.X);
		float overlapY =  Math.Min(firstBottom, secondBottom) - Math.Max(first.Position.Y, second.Position.Y);

		if (overlapX > Tolerance && overlapY > Tolerance)
		{
			return RectangleRelationship.Overlapping;
		}

		if (overlapX < -Tolerance || overlapY < -Tolerance)
		{
			return RectangleRelationship.Separated;
		}

		if (Math.Abs(overlapX) <= Tolerance && Math.Abs(overlapY) <= Tolerance)
		{
			return RectangleRelationship.TouchingCorners;
		}
		return RectangleRelationship.TouchingEdges;
	}

	public static bool HasOverlaps(IReadOnlyList<AlgebraTile> tiles)
	{
		for (int i = 0; i < tiles.Count; i++)
		{
			Rect2 first = new Rect2(tiles[i].Position, tiles[i].Size);
			for (int j = i + 1; j < tiles.Count; j++)
			{
				Rect2 second = new Rect2(tiles[j].Position, tiles[j].Size);
				
				RectangleRelationship relationship = AnalyzeRelationship(first, second);

				if (relationship == RectangleRelationship.Overlapping)
				{
					return true;
				}
			}
		}

		return false;
	}

	public static bool FormsCompleteRectangle(
		IReadOnlyList<AlgebraTile> tiles,
		float unitSize,
		Vector2 gridOrigin
	)
	{
		if (tiles.Count == 0 || unitSize <= 0)
		{
			return false;
		}
		
		HashSet<(int X, int Y )> occupiedCells = new();

		int minX = int.MaxValue;
		int minY = int.MaxValue;
		int maxX = int.MinValue;
		int maxY = int.MinValue;

		foreach (AlgebraTile tile in tiles)
		{
			float gridX = (tile.Position.X - gridOrigin.X) / unitSize;
			float gridY = (tile.Position.Y - gridOrigin.Y) / unitSize;

			float gridWidth = tile.Size.X / unitSize;
			float gridHeight = tile.Size.Y / unitSize;

			if (Math.Abs(gridX - MathF.Round(gridX)) > Tolerance || Math.Abs(gridY - MathF.Round(gridY)) > Tolerance ||
				Math.Abs(gridWidth - MathF.Round(gridWidth)) > Tolerance ||
				Math.Abs(gridHeight - MathF.Round(gridHeight)) > Tolerance)
			{
				return false;
			}

			int startX = (int)MathF.Round(gridX);
			int startY = (int)MathF.Round(gridY);
			int width = (int)MathF.Round(gridWidth);
			int height = (int)MathF.Round(gridHeight);

			if (width <= 0 || height <= 0)
			{
				return false;
			}
			
			minX = Math.Min(minX, startX);
			minY = Math.Min(minY, startY);
			maxX = Math.Max(maxX, startX + width);
			maxY = Math.Max(maxY, startY + height);

			for (int x = startX; x < startX + width; x++)
			{
				for (int y = startY; y < startY + height; y++)
				{
					if (!occupiedCells.Add((x, y)))
					
						return false;
					
				}
			}
		}

		int BoundingAreas = (maxX - minX) * (maxY - minY);

		return occupiedCells.Count == BoundingAreas;
	}

	public static bool HasExpectedTiles(
		IReadOnlyList<AlgebraTile> tiles,
		AlgebraLevel level
	)
	{
		int xSquaredCount = 0;
		int xCount = 0;
		int unitCount = 0;

		foreach (AlgebraTile tile in tiles)
		{
			switch (tile.Type)
			{
				case AlgebraTileType.XSquared:
					xSquaredCount++;
					break;
				case AlgebraTileType.X:
					xCount++;
					break;
				case AlgebraTileType.Unit:
					unitCount++;
					break;
			}
		}

		return xSquaredCount == level.ExpectedXSquared;
	}

	
public static bool ValidateAlgebraicArrangement(
	IReadOnlyList<AlgebraTile> tiles,
	AlgebraLevel level,
	float unitSize,
	Vector2 gridOrigin)
{
	const float tolerance = 0.001f;

	if (tiles.Count == 0 || unitSize <= 0)
		return false;

	if (!HasExpectedTiles(tiles, level))
		return false;

	if (HasOverlaps(tiles))
		return false;

	if (!FormsCompleteRectangle(tiles, unitSize, gridOrigin))
		return false;

	// Find the x² tile.
	AlgebraTile square = null;
	int squareCount = 0;

	foreach (AlgebraTile tile in tiles)
	{
		if (tile.Type == AlgebraTileType.XSquared)
		{
			square = tile;
			squareCount++;
		}
	}

	if (squareCount != 1)
		return false;

	// Convert all positions and sizes to grid-cell coordinates.
	int ToCell(float value)
	{
		return (int)MathF.Round(value / unitSize);
	}

	int minX = int.MaxValue;
	int minY = int.MaxValue;
	int maxX = int.MinValue;
	int maxY = int.MinValue;

	foreach (AlgebraTile tile in tiles)
	{
		int x = ToCell(tile.Position.X - gridOrigin.X);
		int y = ToCell(tile.Position.Y - gridOrigin.Y);
		int width = (int)MathF.Round(tile.Size.X / unitSize);
		int height = (int)MathF.Round(tile.Size.Y / unitSize);

		minX = Math.Min(minX, x);
		minY = Math.Min(minY, y);
		maxX = Math.Max(maxX, x + width);
		maxY = Math.Max(maxY, y + height);
	}

	int squareX = ToCell(square.Position.X - gridOrigin.X);
	int squareY = ToCell(square.Position.Y - gridOrigin.Y);
	int squareW = (int)MathF.Round(square.Size.X / unitSize);
	int squareH = (int)MathF.Round(square.Size.Y / unitSize);

	if (squareW <= 0 || squareH <= 0 || squareW != squareH)
		return false;

	// The x² tile must touch two perpendicular outer edges.
	bool atLeft = squareX == minX;
	bool atRight = squareX + squareW == maxX;
	bool atTop = squareY == minY;
	bool atBottom = squareY + squareH == maxY;

	if (!(atLeft || atRight) || !(atTop || atBottom))
		return false;

	// Determine the two strips and the opposite corner.
	int stripLeft = atLeft ? squareX + squareW : minX;
	int stripRight = atRight ? squareX : maxX;
	int stripTop = atTop ? squareY + squareH : minY;
	int stripBottom = atBottom ? squareY : maxY;

	foreach (AlgebraTile tile in tiles)
	{
		if (tile.Type == AlgebraTileType.XSquared)
			continue;

		int x = ToCell(tile.Position.X - gridOrigin.X);
		int y = ToCell(tile.Position.Y - gridOrigin.Y);
		int width = (int)MathF.Round(tile.Size.X / unitSize);
		int height = (int)MathF.Round(tile.Size.Y / unitSize);

		if (tile.Type == AlgebraTileType.X)
		{
			// Horizontal x tiles belong in the strip beside
			// the square's top or bottom edge.
			bool horizontalStrip =
				width == squareW &&
				height == 1 &&
				x == squareX &&
				(y + height <= squareY ||
				 y >= squareY + squareH);

			// Vertical x tiles belong in the strip beside
			// the square's left or right edge.
			bool verticalStrip =
				height == squareH &&
				width == 1 &&
				y == squareY &&
				(x + width <= squareX ||
				 x >= squareX + squareW);

			if (!horizontalStrip && !verticalStrip)
				return false;
		}
		else if (tile.Type == AlgebraTileType.Unit)
		{
			// Unit tiles must occupy the opposite corner.
			bool inOppositeCorner =
				x >= stripLeft &&
				x + width <= stripRight &&
				y >= stripTop &&
				y + height <= stripBottom;

			if (!inOppositeCorner)
				return false;
		}
		else
		{
			return false;
		}
	}

	return true;
}


	public static bool XSquaredTouchesCorner(IReadOnlyList<AlgebraTile> tiles)
	{
		AlgebraTile xSquared = null;
		int count = 0;

		foreach (AlgebraTile tile in tiles)
		{
			if (tile.Type == AlgebraTileType.X)
			{
				xSquared = tile;
				count++;
			}
		}

		if (count != 1)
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
		
		bool touchesLeft = Math.Abs(xSquared.Position.X - minX) < Tolerance;
		bool touchesTop = Math.Abs(xSquared.Position.Y - minY) < Tolerance;
		bool touchesRight = Math.Abs(
			xSquared.Position.X + xSquared.Size.X - maxX) < Tolerance;
		bool touchesBottom = Math.Abs(
			xSquared.Position.Y + xSquared.Size.Y - maxY) < Tolerance;
		
		return (touchesLeft ||touchesRight) && (touchesBottom ||touchesTop);
	}
	
	public static bool IsXTileInValidStrip(
		AlgebraTile xTile,
		AlgebraTile xSquared,
		float unitSize)
	{
		const float tolerance = 0.001f;

		bool sameTop = Math.Abs(
			xTile.Position.Y - xSquared.Position.Y) < tolerance;

		bool sameBottom = Math.Abs(
			xTile.Position.Y + xTile.Size.Y -
			(xSquared.Position.Y + xSquared.Size.Y)) < tolerance;

		bool sameLeft = Math.Abs(
			xTile.Position.X - xSquared.Position.X) < tolerance;

		bool sameRight = Math.Abs(
			xTile.Position.X + xTile.Size.X -
			(xSquared.Position.X + xSquared.Size.X)) < tolerance;

		bool horizontalStrip =
			Math.Abs(xTile.Size.X - xSquared.Size.X) < tolerance &&
			Math.Abs(xTile.Size.Y - unitSize) < tolerance &&
			(sameTop || sameBottom);

		bool verticalStrip =
			Math.Abs(xTile.Size.Y - xSquared.Size.Y) < tolerance &&
			Math.Abs(xTile.Size.X - unitSize) < tolerance &&
			(sameLeft || sameRight);

		return horizontalStrip || verticalStrip;
	}
	
}
