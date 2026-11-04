using Godot;

public static class TileSignFactory
{
	public static AlgebraTile Create(
		AlgebraTileType type,
		Vector2 position,
		Vector2 size,
		EdgeSign top,
		EdgeSign bottom,
		EdgeSign left,
		EdgeSign right)
	{
		return new AlgebraTile(
			type, position, size,
			top, bottom, left, right
		);
	}

	// X positiva
	public static AlgebraTile CreatePositiveX(Vector2 position, Vector2 size)
	{
		return Create(
			AlgebraTileType.X, position, size,
			EdgeSign.Positive, EdgeSign.Negative,
			EdgeSign.Negative, EdgeSign.Positive
		);
	}

	// X negativa
	public static AlgebraTile CreateNegativeX(Vector2 position, Vector2 size)
	{
		return Create(
			AlgebraTileType.NegativeX, position, size,
			EdgeSign.Negative, EdgeSign.Negative,
			EdgeSign.Positive, EdgeSign.Positive
		);
	}

	// X² positiva
	public static AlgebraTile CreatePositiveXSquared(Vector2 position, Vector2 size)
	{
		return Create(
			AlgebraTileType.XSquared, position, size,
			EdgeSign.Positive, EdgeSign.Negative,
			EdgeSign.Negative, EdgeSign.Positive
		);
	}

	// X² negativa
	public static AlgebraTile CreateNegativeXSquared(Vector2 position, Vector2 size)
	{
		return Create(
			AlgebraTileType.NegativeXSquared, position, size,
			EdgeSign.Negative, EdgeSign.Negative,
			EdgeSign.Positive, EdgeSign.Positive
		);
	}

	// Unidad positiva
	public static AlgebraTile CreatePositiveUnit(Vector2 position, Vector2 size)
	{
		return Create(
			AlgebraTileType.Unit, position, size,
			EdgeSign.Positive, EdgeSign.Negative,
			EdgeSign.Negative, EdgeSign.Positive
		);
	}

	// Unidad negativa
	public static AlgebraTile CreateNegativeUnit(Vector2 position, Vector2 size)
	{
		return Create(
			AlgebraTileType.Unit, position, size,
			EdgeSign.Positive, EdgeSign.Positive,
			EdgeSign.Negative, EdgeSign.Negative
		);
	}
}
