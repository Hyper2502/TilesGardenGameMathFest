#nullable enable

using Godot;
using TilesGarden.Application.Factories;
using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;
using TilesGarden.Domain.ValueObjects;

/// <summary>
/// Godot presentation facade delegating tile creation to GoF ITileFactory (AlgebraTileFactory).
/// Preserves exact public signatures used by Board.cs.
/// </summary>
public static class TileSignFactory
{
	private static readonly ITileFactory CoreFactory = new AlgebraTileFactory();

	public static AlgebraTile Create(
		AlgebraTileType type,
		Vector2 position,
		Vector2 size,
		EdgeSign top,
		EdgeSign bottom,
		EdgeSign left,
		EdgeSign right) =>
		new(type, position, size, top, bottom, left, right);

	public static AlgebraTile CreatePositiveX(Vector2 position, Vector2 size) =>
		ToGodotTile(CoreFactory.CreatePositiveX(ToGrid(position), ToGrid(size)));

	public static AlgebraTile CreateNegativeX(Vector2 position, Vector2 size) =>
		ToGodotTile(CoreFactory.CreateNegativeX(ToGrid(position), ToGrid(size)));

	public static AlgebraTile CreatePositiveXSquared(Vector2 position, Vector2 size) =>
		ToGodotTile(CoreFactory.CreatePositiveXSquared(ToGrid(position), ToGrid(size)));

	public static AlgebraTile CreateNegativeXSquared(Vector2 position, Vector2 size) =>
		ToGodotTile(CoreFactory.CreateNegativeXSquared(ToGrid(position), ToGrid(size)));

	public static AlgebraTile CreatePositiveUnit(Vector2 position, Vector2 size) =>
		ToGodotTile(CoreFactory.CreatePositiveUnit(ToGrid(position), ToGrid(size)));

	public static AlgebraTile CreateNegativeUnit(Vector2 position, Vector2 size) =>
		ToGodotTile(CoreFactory.CreateNegativeUnit(ToGrid(position), ToGrid(size)));

	private static GridVector2 ToGrid(Vector2 v) => new(v.X, v.Y);

	private static AlgebraTile ToGodotTile(TileModel model)
	{
		AlgebraTile tile = new(
			(AlgebraTileType)(int)model.Type,
			new Vector2(model.Position.X, model.Position.Y),
			new Vector2(model.Size.X, model.Size.Y),
			(EdgeSign)(int)model.Top,
			(EdgeSign)(int)model.Bottom,
			(EdgeSign)(int)model.Left,
			(EdgeSign)(int)model.Right);
		tile.SetDimensions((EdgeSign)(int)model.HorizontalSign, (EdgeSign)(int)model.VerticalSign);
		return tile;
	}
}
