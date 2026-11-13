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
		float overlapY = Math.Min(firstBottom, secondBottom) - Math.Max(first.Position.Y, second.Position.Y);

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
		Vector2 gridOrigin)
	{
		if (tiles == null || tiles.Count == 0 || unitSize <= 0)
			return false;

		HashSet<(int X, int Y)> occupiedCells = new();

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

			// Todas las piezas deben estar alineadas con la cuadrícula.
			if (Math.Abs(gridX - MathF.Round(gridX)) > Tolerance ||
				Math.Abs(gridY - MathF.Round(gridY)) > Tolerance ||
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
				return false;

			minX = Math.Min(minX, startX);
			minY = Math.Min(minY, startY);
			maxX = Math.Max(maxX, startX + width);
			maxY = Math.Max(maxY, startY + height);

			// Registrar todas las celdas que ocupa esta pieza.
			for (int x = startX; x < startX + width; x++)
			{
				for (int y = startY; y < startY + height; y++)
				{
					if (!occupiedCells.Add((x, y)))
						return false;
				}
			}
		}

		int boundingArea = (maxX - minX) * (maxY - minY);

		// Si el número de celdas ocupadas coincide con el área
		// del rectángulo delimitador, no existen huecos.
		return occupiedCells.Count == boundingArea;
	}

	public static bool HasExpectedTiles(
		IReadOnlyList<AlgebraTile> tiles,
		AlgebraLevel level)
	{
		int positiveXSquared = 0;
		int negativeXSquared = 0;

		int xSum = 0;
		int unitSum = 0;

		foreach (AlgebraTile tile in tiles)
		{
			switch (tile.Type)
			{
				case AlgebraTileType.XSquared:
					positiveXSquared++;
					break;

				case AlgebraTileType.NegativeXSquared:
					negativeXSquared++;
					break;

				case AlgebraTileType.X:
				case AlgebraTileType.NegativeX:
					xSum += tile.AreaSign;
					break;

				case AlgebraTileType.Unit:
					unitSum += tile.AreaSign;
					break;
			}
		}

		bool correctXSquared =
			positiveXSquared == level.ExpectedXSquared &&
			negativeXSquared == 0;

		bool correctX = xSum == level.ExpectedX;

		bool correctUnits = unitSum == level.ExpectedUnits;

		return correctXSquared && correctX && correctUnits;
	}

	public static bool HasCompatibleEdges(
		IReadOnlyList<AlgebraTile> tiles)
	{
		const float tolerance = 0.01f;

		for (int i = 0; i < tiles.Count; i++)
		{
			for (int j = i + 1; j < tiles.Count; j++)
			{
				AlgebraTile first = tiles[i];
				AlgebraTile second = tiles[j];

				bool involvesUnit = first.Type == AlgebraTileType.Unit || second.Type == AlgebraTileType.Unit;

				if (!involvesUnit)
					continue;
				
				Rect2 a = new Rect2(first.Position, first.Size);
				Rect2 b = new Rect2(second.Position, second.Size);

				float verticalOverlap =
					Math.Min(a.End.Y, b.End.Y) -
					Math.Max(a.Position.Y, b.Position.Y);

				float horizontalOverlap =
					Math.Min(a.End.X, b.End.X) -
					Math.Max(a.Position.X, b.Position.X);

				// El borde derecho de A toca el izquierdo de B.
				if (Math.Abs(a.End.X - b.Position.X) <= tolerance &&
					verticalOverlap > tolerance)
				{
					if (GetEdgeSign(first, "Right") !=
						GetEdgeSign(second, "Left"))
					{
						return false;
					}
				}

				// El borde derecho de B toca el izquierdo de A.
				if (Math.Abs(b.End.X - a.Position.X) <= tolerance &&
					verticalOverlap > tolerance)
				{
					if (GetEdgeSign(second, "Right") !=
						GetEdgeSign(first, "Left"))
					{
						return false;
					}
				}

				// El borde inferior de A toca el superior de B.
				if (Math.Abs(a.End.Y - b.Position.Y) <= tolerance &&
					horizontalOverlap > tolerance)
				{
					if (GetEdgeSign(first, "Bottom") !=
						GetEdgeSign(second, "Top"))
					{
						return false;
					}
				}

				// El borde inferior de B toca el superior de A.
				if (Math.Abs(b.End.Y - a.Position.Y) <= tolerance &&
					horizontalOverlap > tolerance)
				{
					if (GetEdgeSign(second, "Bottom") !=
						GetEdgeSign(first, "Top"))
					{
						return false;
					}
				}
			}
		}

		return true;
	}

	public static bool ValidateAlgebraicArrangement(
		IReadOnlyList<AlgebraTile> tiles,
		AlgebraLevel level,
		float unitSize,
		Vector2 gridOrigin)
	{
		if (tiles.Count == 0 || unitSize <= 0)
			return false;

		// 1. Verificar piezas esperadas y sus signos.
		if (!HasExpectedTiles(tiles, level))
			return false;

		// 2. Verificar que no existan solapamientos.
		if (HasOverlaps(tiles))
			return false;

		// 3. Verificar compatibilidad de bordes de unidades.
		if (!HasCompatibleEdges(tiles))
			return false;

		// 4. Verificar que todas las piezas formen un rectángulo completo.
		if (!FormsCompleteRectangle(tiles, unitSize, gridOrigin))
			return false;

		int ToCell(float value) => (int)MathF.Round(value / unitSize);

		int minX = int.MaxValue;
		int minY = int.MaxValue;
		int maxX = int.MinValue;
		int maxY = int.MinValue;

		int sqMinX = int.MaxValue;
		int sqMinY = int.MaxValue;
		int sqMaxX = int.MinValue;
		int sqMaxY = int.MinValue;
		int sqAreaSum = 0;
		int squareCount = 0;
		int baseSquareSide = 3;

		// Única pasada O(N) para extraer el Bounding Box total y el Bounding Box del bloque X².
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

			if (tile.Type == AlgebraTileType.XSquared ||
				tile.Type == AlgebraTileType.NegativeXSquared)
			{
				if (width <= 0 || height <= 0 || width != height)
					return false;

				baseSquareSide = width;
				sqMinX = Math.Min(sqMinX, x);
				sqMinY = Math.Min(sqMinY, y);
				sqMaxX = Math.Max(sqMaxX, x + width);
				sqMaxY = Math.Max(sqMaxY, y + height);
				sqAreaSum += width * height;
				squareCount++;
			}
		}

		if (squareCount != level.ExpectedXSquared || squareCount < 1)
			return false;

		// Validación en O(1) del sub-bloque X² (Teorema de Conexidad sin Huecos):
		// Sin solapamientos previos, las 'a' baldosas forman un rectángulo compacto si y sólo si
		// el área de su Bounding Box coincide exactamente con la suma de áreas individuales.
		int blockW = sqMaxX - sqMinX;
		int blockH = sqMaxY - sqMinY;

		if (blockW <= 0 || blockH <= 0 ||
			blockW * blockH != sqAreaSum ||
			blockW % baseSquareSide != 0 ||
			blockH % baseSquareSide != 0)
		{
			return false;
		}

		// El bloque X² debe estar anclado en una esquina (tocar dos bordes exteriores perpendiculares).
		bool atLeft = sqMinX == minX;
		bool atRight = sqMaxX == maxX;
		bool atTop = sqMinY == minY;
		bool atBottom = sqMaxY == maxY;

		if (!(atLeft || atRight) || !(atTop || atBottom))
			return false;

		// Determinar las franjas y el cuadrante opuesto para las unidades.
		int stripLeft = atLeft ? sqMaxX : minX;
		int stripRight = atRight ? sqMinX : maxX;
		int stripTop = atTop ? sqMaxY : minY;
		int stripBottom = atBottom ? sqMinY : maxY;

		foreach (AlgebraTile tile in tiles)
		{
			if (tile.Type == AlgebraTileType.XSquared ||
				tile.Type == AlgebraTileType.NegativeXSquared)
			{
				continue;
			}

			int x = ToCell(tile.Position.X - gridOrigin.X);
			int y = ToCell(tile.Position.Y - gridOrigin.Y);
			int width = (int)MathF.Round(tile.Size.X / unitSize);
			int height = (int)MathF.Round(tile.Size.Y / unitSize);

			if (tile.Type == AlgebraTileType.X ||
				tile.Type == AlgebraTileType.NegativeX)
			{
				bool horizontalStrip =
					width == baseSquareSide &&
					height == 1 &&
					x >= sqMinX &&
					x + width <= sqMaxX &&
					(x - sqMinX) % baseSquareSide == 0 &&
					(y + height <= sqMinY || y >= sqMaxY);

				bool verticalStrip =
					height == baseSquareSide &&
					width == 1 &&
					y >= sqMinY &&
					y + height <= sqMaxY &&
					(y - sqMinY) % baseSquareSide == 0 &&
					(x + width <= sqMinX || x >= sqMaxX);

				if (!horizontalStrip && !verticalStrip)
					return false;
			}
			else if (tile.Type == AlgebraTileType.Unit)
			{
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

	private static EdgeSign GetEdgeSign(
		AlgebraTile tile,
		string edge)
	{
		// Las unidades utilizan el signo individual de cada borde.
		if (tile.Type == AlgebraTileType.Unit)
		{
			return edge switch
			{
				"Top" => tile.Top,
				"Bottom" => tile.Bottom,
				"Left" => tile.Left,
				"Right" => tile.Right,
				_ => EdgeSign.Positive
			};
		}
		
		return tile.Type switch
		{
			AlgebraTileType.NegativeX => EdgeSign.Negative,
			AlgebraTileType.NegativeXSquared => EdgeSign.Negative,
			_ => EdgeSign.Positive
		};
	}

	public static bool IsXSquaredBlockCompact(IReadOnlyList<AlgebraTile> tiles, float unitSize)
	{
		if (tiles == null || tiles.Count == 0 || unitSize <= 0)
			return false;

		int sqMinX = int.MaxValue;
		int sqMinY = int.MaxValue;
		int sqMaxX = int.MinValue;
		int sqMaxY = int.MinValue;
		int sqAreaSum = 0;
		int count = 0;

		foreach (AlgebraTile tile in tiles)
		{
			if (tile.Type != AlgebraTileType.XSquared && tile.Type != AlgebraTileType.NegativeXSquared)
				continue;

			int x = (int)MathF.Round(tile.Position.X / unitSize);
			int y = (int)MathF.Round(tile.Position.Y / unitSize);
			int w = (int)MathF.Round(tile.Size.X / unitSize);
			int h = (int)MathF.Round(tile.Size.Y / unitSize);

			sqMinX = Math.Min(sqMinX, x);
			sqMinY = Math.Min(sqMinY, y);
			sqMaxX = Math.Max(sqMaxX, x + w);
			sqMaxY = Math.Max(sqMaxY, y + h);
			sqAreaSum += w * h;
			count++;
		}

		if (count < 1)
			return false;

		int blockW = sqMaxX - sqMinX;
		int blockH = sqMaxY - sqMinY;
		return blockW > 0 && blockH > 0 && blockW * blockH == sqAreaSum;
	}

	public static bool XSquaredTouchesCorner(IReadOnlyList<AlgebraTile> tiles)
	{
		int count = 0;
		float minX = float.MaxValue;
		float minY = float.MaxValue;
		float maxX = float.MinValue;
		float maxY = float.MinValue;

		float sqMinX = float.MaxValue;
		float sqMinY = float.MaxValue;
		float sqMaxX = float.MinValue;
		float sqMaxY = float.MinValue;

		foreach (AlgebraTile tile in tiles)
		{
			minX = Math.Min(minX, tile.Position.X);
			minY = Math.Min(minY, tile.Position.Y);
			maxX = Math.Max(maxX, tile.Position.X + tile.Size.X);
			maxY = Math.Max(maxY, tile.Position.Y + tile.Size.Y);

			if (tile.Type == AlgebraTileType.XSquared ||
				tile.Type == AlgebraTileType.NegativeXSquared)
			{
				sqMinX = Math.Min(sqMinX, tile.Position.X);
				sqMinY = Math.Min(sqMinY, tile.Position.Y);
				sqMaxX = Math.Max(sqMaxX, tile.Position.X + tile.Size.X);
				sqMaxY = Math.Max(sqMaxY, tile.Position.Y + tile.Size.Y);
				count++;
			}
		}

		if (count < 1)
			return false;

		bool touchesLeft = Math.Abs(sqMinX - minX) < Tolerance;
		bool touchesTop = Math.Abs(sqMinY - minY) < Tolerance;
		bool touchesRight = Math.Abs(sqMaxX - maxX) < Tolerance;
		bool touchesBottom = Math.Abs(sqMaxY - maxY) < Tolerance;
		
		return (touchesLeft || touchesRight) && (touchesBottom || touchesTop);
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
