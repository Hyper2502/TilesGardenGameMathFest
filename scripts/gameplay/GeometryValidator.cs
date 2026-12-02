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

public enum ValidationFailureReason
{
	None,
	EmptyBoard,
	OverlappingTiles,
	IncompatibleEdges,
	UnexpectedTileCounts,
	IncompleteRectangle,
	NonCompactXSquaredBlock,
	XSquaredNotInCorner,
	MixedXStripSigns,
	InvalidAlgebraicArrangement
}

public enum EdgeConflictKind
{
	None,
	MixedUnitSigns,
	InvalidUnitPolarization
}

public readonly record struct UnitPolarizationState(
	bool IsAnchoredToXBar,
	bool UseRightFace,
	bool UseBottomFace,
	bool TouchLeftBar,
	bool TouchRightBar,
	bool TouchTopBar,
	bool TouchBottomBar,
	bool HasAxisSignConflict,
	bool HasConflict,
	EdgeConflictKind ConflictKind);

public readonly record struct ValidationReport(
	bool IsValid,
	ValidationFailureReason Reason,
	string HorizontalFactor,
	string VerticalFactor,
	Rect2 Bounds);

public static class GeometryValidator
{
	private const float OverlapPixelTolerance = 0.5f;
	private const float EdgeTouchTolerance = 1.5f;
	private const float GridCellTolerance = 0.04f;

	public static RectangleRelationship AnalyzeRelationship(Rect2 first, Rect2 second)
	{
		float firstRight = first.Position.X + first.Size.X;
		float firstBottom = first.Position.Y + first.Size.Y;

		float secondRight = second.Position.X + second.Size.X;
		float secondBottom = second.Position.Y + second.Size.Y;

		float overlapX = Math.Min(firstRight, secondRight) - Math.Max(first.Position.X, second.Position.X);
		float overlapY = Math.Min(firstBottom, secondBottom) - Math.Max(first.Position.Y, second.Position.Y);

		if (overlapX > OverlapPixelTolerance && overlapY > OverlapPixelTolerance)
			return RectangleRelationship.Overlapping;

		if (overlapX < -EdgeTouchTolerance || overlapY < -EdgeTouchTolerance)
			return RectangleRelationship.Separated;

		if (Math.Abs(overlapX) <= EdgeTouchTolerance && Math.Abs(overlapY) <= EdgeTouchTolerance)
			return RectangleRelationship.TouchingCorners;

		return RectangleRelationship.TouchingEdges;
	}

	public static bool HasOverlaps(IReadOnlyList<AlgebraTile> tiles)
	{
		if (tiles == null)
			return false;

		for (int i = 0; i < tiles.Count; i++)
		{
			Rect2 first = new(tiles[i].Position, tiles[i].Size);
			for (int j = i + 1; j < tiles.Count; j++)
			{
				Rect2 second = new(tiles[j].Position, tiles[j].Size);
				if (AnalyzeRelationship(first, second) == RectangleRelationship.Overlapping)
					return true;
			}
		}

		return false;
	}

	public static bool FormsCompleteRectangle(
		IReadOnlyList<AlgebraTile> tiles,
		float unitSize,
		Vector2 gridOrigin)
	{
		if (tiles == null || tiles.Count == 0 || unitSize <= 0f || HasOverlaps(tiles))
			return false;

		return FormsCompleteRectangleAssumeDisjoint(tiles, unitSize, gridOrigin);
	}

	private static bool FormsCompleteRectangleAssumeDisjoint(
		IReadOnlyList<AlgebraTile> tiles,
		float unitSize,
		Vector2 gridOrigin)
	{
		int minX = int.MaxValue;
		int minY = int.MaxValue;
		int maxX = int.MinValue;
		int maxY = int.MinValue;
		long totalTileArea = 0;

		foreach (AlgebraTile tile in tiles)
		{
			float gridX = (tile.Position.X - gridOrigin.X) / unitSize;
			float gridY = (tile.Position.Y - gridOrigin.Y) / unitSize;
			float gridWidth = tile.Size.X / unitSize;
			float gridHeight = tile.Size.Y / unitSize;

			// Todas las piezas deben estar alineadas con la cuadrícula.
			if (Math.Abs(gridX - MathF.Round(gridX)) > GridCellTolerance ||
				Math.Abs(gridY - MathF.Round(gridY)) > GridCellTolerance ||
				Math.Abs(gridWidth - MathF.Round(gridWidth)) > GridCellTolerance ||
				Math.Abs(gridHeight - MathF.Round(gridHeight)) > GridCellTolerance)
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
			totalTileArea += (long)width * height;
		}

		long boundingArea = (long)(maxX - minX) * (maxY - minY);
		return totalTileArea == boundingArea;
	}

	public static bool HasExpectedTiles(
		IReadOnlyList<AlgebraTile> tiles,
		AlgebraLevel level)
	{
		if (tiles == null || level == null)
			return false;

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

		bool correctXSquared = positiveXSquared == level.ExpectedXSquared && negativeXSquared == 0;
		bool correctX = xSum == level.ExpectedX;
		bool correctUnits = unitSum == level.ExpectedUnits;

		return correctXSquared && correctX && correctUnits;
	}

	private static readonly List<Rect2> _polRects = new(64);
	private static readonly List<int> _polQueue = new(32);
	private static readonly List<int> _polCompIndices = new(32);
	private static bool[] _polVisited = new bool[64];
	private static bool[] _polMixed = new bool[64];
	private static bool[] _polDimMismatch = new bool[64];
	private static bool[] _polEdgeMismatch = new bool[64];
	private static bool[] _polReqLRPos = new bool[64];
	private static bool[] _polReqLRNeg = new bool[64];
	private static bool[] _polReqTBPos = new bool[64];
	private static bool[] _polReqTBNeg = new bool[64];
	private static bool[] _polTouchLeft = new bool[64];
	private static bool[] _polTouchRight = new bool[64];
	private static bool[] _polTouchTop = new bool[64];
	private static bool[] _polTouchBottom = new bool[64];
	private static readonly Dictionary<AlgebraTile, UnitPolarizationState> _diagPolarizations = new();

	private static void EnsurePolarizationScratchCapacity(int count)
	{
		if (_polVisited.Length >= count)
			return;
		int newCap = Math.Max(count, _polVisited.Length * 2);
		_polVisited = new bool[newCap];
		_polMixed = new bool[newCap];
		_polDimMismatch = new bool[newCap];
		_polEdgeMismatch = new bool[newCap];
		_polReqLRPos = new bool[newCap];
		_polReqLRNeg = new bool[newCap];
		_polReqTBPos = new bool[newCap];
		_polReqTBNeg = new bool[newCap];
		_polTouchLeft = new bool[newCap];
		_polTouchRight = new bool[newCap];
		_polTouchTop = new bool[newCap];
		_polTouchBottom = new bool[newCap];
	}

	private static EdgeConflictKind PrioritizeConflict(EdgeConflictKind current, EdgeConflictKind incoming)
	{
		if (incoming == EdgeConflictKind.None)
			return current;
		if (current == EdgeConflictKind.None)
			return incoming;
		// Prioridad pedagógica: primero mezcla directa de ±1, luego incompatibilidad de signo en borde
		int Rank(EdgeConflictKind k) => k switch
		{
			EdgeConflictKind.MixedUnitSigns => 2,
			EdgeConflictKind.InvalidUnitPolarization => 1,
			_ => 0
		};
		return Rank(incoming) > Rank(current) ? incoming : current;
	}

	/// <summary>
	/// Indica si el borde dado corresponde a uno de los dos extremos cortos (longitud 1) de una barra +x o -x.
	/// </summary>
	public static bool IsShortEndOfXBar(AlgebraTile tile, string edge)
	{
		if (tile == null || (tile.Type != AlgebraTileType.X && tile.Type != AlgebraTileType.NegativeX))
			return false;

		if (tile.Size.X > tile.Size.Y)
			return edge == "Left" || edge == "Right";

		if (tile.Size.Y > tile.Size.X)
			return edge == "Top" || edge == "Bottom";

		return false;
	}

	/// <summary>
	/// Resuelve en O(n²) sobre el hilo principal los contactos reales de cada componente conexa
	/// de unidades (±1), manteniendo las rotaciones manuales contra ±x, anulando restricciones entre
	/// unidades iguales contiguas y blindando contra esquinas mixtas en +1.
	/// </summary>
	public static void ResolveUnitPolarizations(
		IReadOnlyList<AlgebraTile> tiles,
		IDictionary<AlgebraTile, UnitPolarizationState> outStates,
		out EdgeConflictKind firstConflict,
		AlgebraTile previewOverrideTile = null,
		Vector2? previewOverridePos = null)
	{
		outStates.Clear();
		firstConflict = EdgeConflictKind.None;
		if (tiles == null || tiles.Count == 0)
			return;

		int count = tiles.Count;
		EnsurePolarizationScratchCapacity(count);
		_polRects.Clear();

		Vector2 sqCenterSum = Vector2.Zero;
		int sqCount = 0;

		for (int i = 0; i < count; i++)
		{
			AlgebraTile t = tiles[i];
			Vector2 pos = (previewOverrideTile != null && ReferenceEquals(t, previewOverrideTile) && previewOverridePos.HasValue)
				? previewOverridePos.Value
				: t.Position;
			Rect2 rect = new(pos, t.Size);
			_polRects.Add(rect);

			if (t.Type == AlgebraTileType.XSquared || t.Type == AlgebraTileType.NegativeXSquared)
			{
				sqCenterSum += rect.GetCenter();
				sqCount++;
			}

			_polVisited[i] = false;
			_polMixed[i] = false;
			_polDimMismatch[i] = false;
			_polEdgeMismatch[i] = false;
			_polReqLRPos[i] = false;
			_polReqLRNeg[i] = false;
			_polReqTBPos[i] = false;
			_polReqTBNeg[i] = false;
			_polTouchLeft[i] = false;
			_polTouchRight[i] = false;
			_polTouchTop[i] = false;
			_polTouchBottom[i] = false;
		}

		bool hasXSquared = sqCount > 0;
		Vector2 sqCenter = hasXSquared ? sqCenterSum / sqCount : Vector2.Zero;

		void RecordUnitNonUnitContact(int unitIdx, AlgebraTile nonUnit, string edgeUnit, string edgeNonUnit)
		{
			// Regla autoritativa del profesor: todo contacto entre unidad (±1) y barra/bloque (±x / ±x²)
			// valida exclusivamente el signo de las caras que se tocan (+ ↔ + o - ↔ -).
			EdgeSign nonUnitSign = GetEdgeSign(nonUnit, edgeNonUnit);
			if (GetEdgeSign(tiles[unitIdx], edgeUnit) != nonUnitSign)
				_polEdgeMismatch[unitIdx] = true;

			if ((nonUnit.Type != AlgebraTileType.X && nonUnit.Type != AlgebraTileType.NegativeX) ||
				!IsShortEndOfXBar(nonUnit, edgeNonUnit))
			{
				return;
			}

			bool barPositive = nonUnit.AreaSign > 0;
			switch (edgeUnit)
			{
				case "Left":
					_polTouchLeft[unitIdx] = true;
					if (barPositive) _polReqLRPos[unitIdx] = true;
					else _polReqLRNeg[unitIdx] = true;
					break;
				case "Right":
					_polTouchRight[unitIdx] = true;
					if (barPositive) _polReqLRPos[unitIdx] = true;
					else _polReqLRNeg[unitIdx] = true;
					break;
				case "Top":
					_polTouchTop[unitIdx] = true;
					if (barPositive) _polReqTBPos[unitIdx] = true;
					else _polReqTBNeg[unitIdx] = true;
					break;
				case "Bottom":
					_polTouchBottom[unitIdx] = true;
					if (barPositive) _polReqTBPos[unitIdx] = true;
					else _polReqTBNeg[unitIdx] = true;
					break;
			}
		}

		// Paso 1: detectar adyacencias que involucren al menos una unidad (±1)
		for (int i = 0; i < count; i++)
		{
			AlgebraTile a = tiles[i];
			bool aUnit = a.Type == AlgebraTileType.Unit;
			Rect2 ra = _polRects[i];

			for (int j = i + 1; j < count; j++)
			{
				AlgebraTile b = tiles[j];
				bool bUnit = b.Type == AlgebraTileType.Unit;
				if (!aUnit && !bUnit)
					continue;

				Rect2 rb = _polRects[j];
				float verticalOverlap = Math.Min(ra.End.Y, rb.End.Y) - Math.Max(ra.Position.Y, rb.Position.Y);
				float horizontalOverlap = Math.Min(ra.End.X, rb.End.X) - Math.Max(ra.Position.X, rb.Position.X);

				if (verticalOverlap > EdgeTouchTolerance)
				{
					if (Math.Abs(ra.End.X - rb.Position.X) <= EdgeTouchTolerance)
					{
						if (aUnit && bUnit)
						{
							if (a.AreaSign != b.AreaSign)
							{
								_polMixed[i] = true;
								_polMixed[j] = true;
								firstConflict = PrioritizeConflict(firstConflict, EdgeConflictKind.MixedUnitSigns);
							}
						}
						else if (aUnit)
						{
							RecordUnitNonUnitContact(i, b, "Right", "Left");
						}
						else
						{
							RecordUnitNonUnitContact(j, a, "Left", "Right");
						}
					}
					else if (Math.Abs(rb.End.X - ra.Position.X) <= EdgeTouchTolerance)
					{
						if (aUnit && bUnit)
						{
							if (a.AreaSign != b.AreaSign)
							{
								_polMixed[i] = true;
								_polMixed[j] = true;
								firstConflict = PrioritizeConflict(firstConflict, EdgeConflictKind.MixedUnitSigns);
							}
						}
						else if (aUnit)
						{
							RecordUnitNonUnitContact(i, b, "Left", "Right");
						}
						else
						{
							RecordUnitNonUnitContact(j, a, "Right", "Left");
						}
					}
				}

				if (horizontalOverlap > EdgeTouchTolerance)
				{
					if (Math.Abs(ra.End.Y - rb.Position.Y) <= EdgeTouchTolerance)
					{
						if (aUnit && bUnit)
						{
							if (a.AreaSign != b.AreaSign)
							{
								_polMixed[i] = true;
								_polMixed[j] = true;
								firstConflict = PrioritizeConflict(firstConflict, EdgeConflictKind.MixedUnitSigns);
							}
						}
						else if (aUnit)
						{
							RecordUnitNonUnitContact(i, b, "Bottom", "Top");
						}
						else
						{
							RecordUnitNonUnitContact(j, a, "Top", "Bottom");
						}
					}
					else if (Math.Abs(rb.End.Y - ra.Position.Y) <= EdgeTouchTolerance)
					{
						if (aUnit && bUnit)
						{
							if (a.AreaSign != b.AreaSign)
							{
								_polMixed[i] = true;
								_polMixed[j] = true;
								firstConflict = PrioritizeConflict(firstConflict, EdgeConflictKind.MixedUnitSigns);
							}
						}
						else if (aUnit)
						{
							RecordUnitNonUnitContact(i, b, "Top", "Bottom");
						}
						else
						{
							RecordUnitNonUnitContact(j, a, "Bottom", "Top");
						}
					}
				}
			}
		}

		// Paso 2: agrupar por componente conexa de unidades iguales, verificar caras reales y blindaje anti-trampa
		for (int i = 0; i < count; i++)
		{
			if (_polVisited[i] || tiles[i].Type != AlgebraTileType.Unit)
				continue;

			int areaSign = tiles[i].AreaSign;
			_polVisited[i] = true;
			_polQueue.Clear();
			_polCompIndices.Clear();
			_polQueue.Add(i);

			bool reqLRPos = false, reqLRNeg = false, reqTBPos = false, reqTBNeg = false;
			bool touchLeft = false, touchRight = false, touchTop = false, touchBottom = false;
			bool hasMixed = false, hasDim = false, hasEdgeMismatch = false;
			Vector2 centerSum = Vector2.Zero;

			for (int qHead = 0; qHead < _polQueue.Count; qHead++)
			{
				int u = _polQueue[qHead];
				_polCompIndices.Add(u);

				reqLRPos |= _polReqLRPos[u];
				reqLRNeg |= _polReqLRNeg[u];
				reqTBPos |= _polReqTBPos[u];
				reqTBNeg |= _polReqTBNeg[u];
				touchLeft |= _polTouchLeft[u];
				touchRight |= _polTouchRight[u];
				touchTop |= _polTouchTop[u];
				touchBottom |= _polTouchBottom[u];
				hasMixed |= _polMixed[u];
				hasDim |= _polDimMismatch[u];
				hasEdgeMismatch |= _polEdgeMismatch[u];
				centerSum += _polRects[u].GetCenter();

				Rect2 ru = _polRects[u];
				for (int v = 0; v < count; v++)
				{
					if (_polVisited[v] || tiles[v].Type != AlgebraTileType.Unit || tiles[v].AreaSign != areaSign)
						continue;

					Rect2 rv = _polRects[v];
					float ovY = Math.Min(ru.End.Y, rv.End.Y) - Math.Max(ru.Position.Y, rv.Position.Y);
					float ovX = Math.Min(ru.End.X, rv.End.X) - Math.Max(ru.Position.X, rv.Position.X);
					bool sharesEdge =
						(ovY > EdgeTouchTolerance && (Math.Abs(ru.End.X - rv.Position.X) <= EdgeTouchTolerance || Math.Abs(rv.End.X - ru.Position.X) <= EdgeTouchTolerance)) ||
						(ovX > EdgeTouchTolerance && (Math.Abs(ru.End.Y - rv.Position.Y) <= EdgeTouchTolerance || Math.Abs(rv.End.Y - ru.Position.Y) <= EdgeTouchTolerance));

					if (sharesEdge)
					{
						_polVisited[v] = true;
						_polQueue.Add(v);
					}
				}
			}

			bool sameAxisConflict = (reqLRPos && reqLRNeg) || (reqTBPos && reqTBNeg);
			bool bothAxesTouched = (reqLRPos || reqLRNeg) && (reqTBPos || reqTBNeg);
			bool axisSignConflict = false;
			if (!sameAxisConflict && bothAxesTouched)
			{
				int hSign = reqLRPos ? 1 : -1;
				int vSign = reqTBPos ? 1 : -1;
				axisSignConflict = (hSign * vSign) != areaSign;
			}

			bool polConflict = sameAxisConflict || axisSignConflict || hasEdgeMismatch;

			if (hasMixed)
				firstConflict = PrioritizeConflict(firstConflict, EdgeConflictKind.MixedUnitSigns);
			if (polConflict)
				firstConflict = PrioritizeConflict(firstConflict, EdgeConflictKind.InvalidUnitPolarization);

			bool isAnchored = touchLeft || touchRight || touchTop || touchBottom;
			Vector2 compCenter = centerSum / Math.Max(1, _polCompIndices.Count);
			bool useRight = touchRight && !touchLeft;
			bool useBottom = touchBottom && !touchTop;
			if (!touchLeft && !touchRight && hasXSquared && compCenter.X < sqCenter.X - 4f)
				useRight = true;
			if (!touchTop && !touchBottom && hasXSquared && compCenter.Y < sqCenter.Y - 4f)
				useBottom = true;

			EdgeConflictKind compKind = hasMixed
				? EdgeConflictKind.MixedUnitSigns
				: polConflict
					? EdgeConflictKind.InvalidUnitPolarization
					: EdgeConflictKind.None;

			UnitPolarizationState state = new(
				isAnchored,
				useRight,
				useBottom,
				touchLeft,
				touchRight,
				touchTop,
				touchBottom,
				sameAxisConflict || axisSignConflict,
				compKind != EdgeConflictKind.None,
				compKind);

			for (int k = 0; k < _polCompIndices.Count; k++)
			{
				AlgebraTile uTile = tiles[_polCompIndices[k]];
				outStates[uTile] = state;
			}
		}
	}

	public static EdgeConflictKind DiagnoseEdgeConflict(IReadOnlyList<AlgebraTile> tiles)
	{
		ResolveUnitPolarizations(tiles, _diagPolarizations, out EdgeConflictKind kind);
		return kind;
	}

	/// <summary>
	/// Regla autoritativa de compatibilidad entre bordes contiguos:
	/// - Sin unidades (±x ↔ ±x / ±x²): no aplica conflicto de bordes.
	/// - Unidad ↔ Unidad: compatible si comparten signo de área (+1 con +1, -1 con -1), fusionando costuras internas.
	/// - Unidad ↔ Barra ±x / Bloque ±x²: compatible si la cara real rotada de la unidad coincide en signo (+ ↔ + o - ↔ -)
	///   con el signo del bloque adyacente, sin imponer bloqueo espurio por lado largo ni esquina imposible.
	/// </summary>
	public static bool AreAdjacentEdgesCompatible(
		AlgebraTile first,
		AlgebraTile second,
		string edgeFirst,
		string edgeSecond,
		IReadOnlyDictionary<AlgebraTile, UnitPolarizationState> polarizations = null)
	{
		if (first == null || second == null)
			return true;

		bool firstIsUnit = first.Type == AlgebraTileType.Unit;
		bool secondIsUnit = second.Type == AlgebraTileType.Unit;

		if (!firstIsUnit && !secondIsUnit)
			return true;

		if (firstIsUnit && secondIsUnit)
			return first.AreaSign == second.AreaSign;

		AlgebraTile unitTile = firstIsUnit ? first : second;
		AlgebraTile otherTile = firstIsUnit ? second : first;
		string edgeUnit = firstIsUnit ? edgeFirst : edgeSecond;
		string edgeOther = firstIsUnit ? edgeSecond : edgeFirst;

		if (GetEdgeSign(unitTile, edgeUnit) != GetEdgeSign(otherTile, edgeOther))
			return false;

		if (polarizations != null && polarizations.TryGetValue(unitTile, out UnitPolarizationState pol) && pol.HasAxisSignConflict)
			return false;

		return true;
	}

	public static bool HasCompatibleEdges(IReadOnlyList<AlgebraTile> tiles)
	{
		if (tiles == null)
			return false;

		ResolveUnitPolarizations(tiles, _diagPolarizations, out EdgeConflictKind conflict);
		return conflict == EdgeConflictKind.None;
	}

	public static ValidationReport Validate(
		IReadOnlyList<AlgebraTile> tiles,
		AlgebraLevel level,
		float unitSize,
		Vector2 gridOrigin)
	{
		if (tiles == null || tiles.Count == 0 || level == null || unitSize <= 0f)
			return new ValidationReport(false, ValidationFailureReason.EmptyBoard, "", "", default);

		if (HasOverlaps(tiles))
			return new ValidationReport(false, ValidationFailureReason.OverlappingTiles, "", "", default);

		if (!HasCompatibleEdges(tiles))
			return new ValidationReport(false, ValidationFailureReason.IncompatibleEdges, "", "", default);

		if (!HasExpectedTiles(tiles, level))
			return new ValidationReport(false, ValidationFailureReason.UnexpectedTileCounts, "", "", default);

		if (!FormsCompleteRectangleAssumeDisjoint(tiles, unitSize, gridOrigin))
			return new ValidationReport(false, ValidationFailureReason.IncompleteRectangle, "", "", default);

		int ToCellX(float value) => (int)MathF.Round((value - gridOrigin.X) / unitSize);
		int ToCellY(float value) => (int)MathF.Round((value - gridOrigin.Y) / unitSize);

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

		foreach (AlgebraTile tile in tiles)
		{
			int x = ToCellX(tile.Position.X);
			int y = ToCellY(tile.Position.Y);
			int width = (int)MathF.Round(tile.Size.X / unitSize);
			int height = (int)MathF.Round(tile.Size.Y / unitSize);

			minX = Math.Min(minX, x);
			minY = Math.Min(minY, y);
			maxX = Math.Max(maxX, x + width);
			maxY = Math.Max(maxY, y + height);

			if (tile.Type == AlgebraTileType.XSquared || tile.Type == AlgebraTileType.NegativeXSquared)
			{
				if (width <= 0 || height <= 0 || width != height)
					return new ValidationReport(false, ValidationFailureReason.NonCompactXSquaredBlock, "", "", default);

				baseSquareSide = width;
				sqMinX = Math.Min(sqMinX, x);
				sqMinY = Math.Min(sqMinY, y);
				sqMaxX = Math.Max(sqMaxX, x + width);
				sqMaxY = Math.Max(sqMaxY, y + height);
				sqAreaSum += width * height;
				squareCount++;
			}
		}

		int blockW = sqMaxX - sqMinX;
		int blockH = sqMaxY - sqMinY;
		if (squareCount != level.ExpectedXSquared || squareCount < 1 ||
			blockW <= 0 || blockH <= 0 ||
			blockW * blockH != sqAreaSum ||
			blockW % baseSquareSide != 0 ||
			blockH % baseSquareSide != 0)
		{
			return new ValidationReport(false, ValidationFailureReason.NonCompactXSquaredBlock, "", "", default);
		}

		bool atLeft = sqMinX == minX;
		bool atRight = sqMaxX == maxX;
		bool atTop = sqMinY == minY;
		bool atBottom = sqMaxY == maxY;

		if (!(atLeft || atRight) || !(atTop || atBottom))
			return new ValidationReport(false, ValidationFailureReason.XSquaredNotInCorner, "", "", default);

		int stripLeft = atLeft ? sqMaxX : minX;
		int stripRight = atRight ? sqMinX : maxX;
		int stripTop = atTop ? sqMaxY : minY;
		int stripBottom = atBottom ? sqMinY : maxY;

		int verticalStripSign = 1;
		int horizontalStripSign = 1;
		bool foundVerticalStrip = false;
		bool foundHorizontalStrip = false;
		bool verticalStripMixed = false;
		bool horizontalStripMixed = false;

		foreach (AlgebraTile tile in tiles)
		{
			if (tile.Type == AlgebraTileType.XSquared || tile.Type == AlgebraTileType.NegativeXSquared)
				continue;

			int x = ToCellX(tile.Position.X);
			int y = ToCellY(tile.Position.Y);
			int width = (int)MathF.Round(tile.Size.X / unitSize);
			int height = (int)MathF.Round(tile.Size.Y / unitSize);

			if (tile.Type == AlgebraTileType.X || tile.Type == AlgebraTileType.NegativeX)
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
					return new ValidationReport(false, ValidationFailureReason.InvalidAlgebraicArrangement, "", "", default);

				if (verticalStrip)
				{
					if (!foundVerticalStrip)
					{
						verticalStripSign = tile.AreaSign;
						foundVerticalStrip = true;
					}
					else if (verticalStripSign != tile.AreaSign)
					{
						verticalStripMixed = true;
					}
				}
				else
				{
					if (!foundHorizontalStrip)
					{
						horizontalStripSign = tile.AreaSign;
						foundHorizontalStrip = true;
					}
					else if (horizontalStripSign != tile.AreaSign)
					{
						horizontalStripMixed = true;
					}
				}
			}
			else if (tile.Type == AlgebraTileType.Unit)
			{
				bool inOppositeCorner =
					x >= stripLeft &&
					x + width <= stripRight &&
					y >= stripTop &&
					y + height <= stripBottom;

				if (!inOppositeCorner)
					return new ValidationReport(false, ValidationFailureReason.InvalidAlgebraicArrangement, "", "", default);
			}
			else
			{
				return new ValidationReport(false, ValidationFailureReason.InvalidAlgebraicArrangement, "", "", default);
			}
		}

		if (verticalStripMixed || horizontalStripMixed)
			return new ValidationReport(false, ValidationFailureReason.MixedXStripSigns, "", "", default);

		int alpha = blockW / baseSquareSide;
		int beta = blockH / baseSquareSide;
		int horizConstAbs = (maxX - minX) - blockW;
		int vertConstAbs = (maxY - minY) - blockH;

		if (horizConstAbs < 0 || vertConstAbs < 0)
			return new ValidationReport(false, ValidationFailureReason.InvalidAlgebraicArrangement, "", "", default);

		if (horizConstAbs > 0 && !foundVerticalStrip)
			return new ValidationReport(false, ValidationFailureReason.InvalidAlgebraicArrangement, "", "", default);

		if (vertConstAbs > 0 && !foundHorizontalStrip)
			return new ValidationReport(false, ValidationFailureReason.InvalidAlgebraicArrangement, "", "", default);

		int horizSigned = horizConstAbs * (foundVerticalStrip ? verticalStripSign : 1);
		int vertSigned = vertConstAbs * (foundHorizontalStrip ? horizontalStripSign : 1);

		if (alpha * beta != level.ExpectedXSquared ||
			(alpha * vertSigned + beta * horizSigned) != level.ExpectedX ||
			(horizSigned * vertSigned) != level.ExpectedUnits)
		{
			return new ValidationReport(false, ValidationFailureReason.InvalidAlgebraicArrangement, "", "", default);
		}

		string horizontalFactor = FormatFactor(alpha, horizConstAbs, verticalStripSign);
		string verticalFactor = FormatFactor(beta, vertConstAbs, horizontalStripSign);
		Rect2 bounds = new(
			gridOrigin.X + minX * unitSize,
			gridOrigin.Y + minY * unitSize,
			(maxX - minX) * unitSize,
			(maxY - minY) * unitSize);

		return new ValidationReport(true, ValidationFailureReason.None, horizontalFactor, verticalFactor, bounds);
	}

	public static bool ValidateAlgebraicArrangement(
		IReadOnlyList<AlgebraTile> tiles,
		AlgebraLevel level,
		float unitSize,
		Vector2 gridOrigin)
		=> Validate(tiles, level, unitSize, gridOrigin).IsValid;

	private static string FormatFactor(int xCoeff, int constant, int sign)
	{
		string xTerm = xCoeff <= 1 ? "x" : $"{xCoeff}x";
		if (constant == 0)
			return xTerm;

		return sign < 0
			? $"{xTerm} - {constant}"
			: $"{xTerm} + {constant}";
	}

	private static EdgeSign GetEdgeSign(AlgebraTile tile, string edge)
	{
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
		=> IsXSquaredBlockCompact(tiles, unitSize, Vector2.Zero);

	public static bool IsXSquaredBlockCompact(IReadOnlyList<AlgebraTile> tiles, float unitSize, Vector2 gridOrigin)
	{
		if (tiles == null || tiles.Count == 0 || unitSize <= 0f)
			return false;

		int sqMinX = int.MaxValue;
		int sqMinY = int.MaxValue;
		int sqMaxX = int.MinValue;
		int sqMaxY = int.MinValue;
		int sqAreaSum = 0;
		int count = 0;
		int baseSide = 3;

		foreach (AlgebraTile tile in tiles)
		{
			if (tile.Type != AlgebraTileType.XSquared && tile.Type != AlgebraTileType.NegativeXSquared)
				continue;

			int x = (int)MathF.Round((tile.Position.X - gridOrigin.X) / unitSize);
			int y = (int)MathF.Round((tile.Position.Y - gridOrigin.Y) / unitSize);
			int w = (int)MathF.Round(tile.Size.X / unitSize);
			int h = (int)MathF.Round(tile.Size.Y / unitSize);

			if (w <= 0 || h <= 0 || w != h)
				return false;

			baseSide = w;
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
		return blockW > 0 && blockH > 0 &&
			blockW * blockH == sqAreaSum &&
			blockW % baseSide == 0 &&
			blockH % baseSide == 0;
	}

	public static bool XSquaredTouchesCorner(IReadOnlyList<AlgebraTile> tiles)
	{
		if (tiles == null || tiles.Count == 0)
			return false;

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

			if (tile.Type == AlgebraTileType.XSquared || tile.Type == AlgebraTileType.NegativeXSquared)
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

		bool touchesLeft = Math.Abs(sqMinX - minX) <= OverlapPixelTolerance;
		bool touchesTop = Math.Abs(sqMinY - minY) <= OverlapPixelTolerance;
		bool touchesRight = Math.Abs(sqMaxX - maxX) <= OverlapPixelTolerance;
		bool touchesBottom = Math.Abs(sqMaxY - maxY) <= OverlapPixelTolerance;

		return (touchesLeft || touchesRight) && (touchesBottom || touchesTop);
	}

	public static bool IsXTileInValidStrip(
		AlgebraTile xTile,
		AlgebraTile xSquared,
		float unitSize)
	{
		if (xTile == null || xSquared == null || unitSize <= 0f)
			return false;

		bool sameTop = Math.Abs(xTile.Position.Y - xSquared.Position.Y) <= OverlapPixelTolerance;
		bool sameBottom = Math.Abs(xTile.Position.Y + xTile.Size.Y - (xSquared.Position.Y + xSquared.Size.Y)) <= OverlapPixelTolerance;
		bool sameLeft = Math.Abs(xTile.Position.X - xSquared.Position.X) <= OverlapPixelTolerance;
		bool sameRight = Math.Abs(xTile.Position.X + xTile.Size.X - (xSquared.Position.X + xSquared.Size.X)) <= OverlapPixelTolerance;

		bool horizontalStrip =
			Math.Abs(xTile.Size.X - xSquared.Size.X) <= OverlapPixelTolerance &&
			Math.Abs(xTile.Size.Y - unitSize) <= OverlapPixelTolerance &&
			(sameTop || sameBottom);

		bool verticalStrip =
			Math.Abs(xTile.Size.Y - xSquared.Size.Y) <= OverlapPixelTolerance &&
			Math.Abs(xTile.Size.X - unitSize) <= OverlapPixelTolerance &&
			(sameLeft || sameRight);

		return horizontalStrip || verticalStrip;
	}
}
