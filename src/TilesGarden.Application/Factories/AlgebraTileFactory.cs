#nullable enable

using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;
using TilesGarden.Domain.ValueObjects;

namespace TilesGarden.Application.Factories;

/// <summary>GoF Factory implementation that creates polarized algebra tiles matching game rules.</summary>
public sealed class AlgebraTileFactory : ITileFactory
{
    public TileModel CreatePositiveXSquared(GridVector2 position, GridVector2 size) =>
        new(DomainTileType.XSquared, position, size,
            DomainEdgeSign.Positive, DomainEdgeSign.Negative,
            DomainEdgeSign.Negative, DomainEdgeSign.Positive);

    public TileModel CreateNegativeXSquared(GridVector2 position, GridVector2 size) =>
        new(DomainTileType.NegativeXSquared, position, size,
            DomainEdgeSign.Negative, DomainEdgeSign.Negative,
            DomainEdgeSign.Positive, DomainEdgeSign.Positive);

    public TileModel CreatePositiveX(GridVector2 position, GridVector2 size) =>
        new(DomainTileType.X, position, size,
            DomainEdgeSign.Positive, DomainEdgeSign.Negative,
            DomainEdgeSign.Negative, DomainEdgeSign.Positive);

    public TileModel CreateNegativeX(GridVector2 position, GridVector2 size) =>
        new(DomainTileType.NegativeX, position, size,
            DomainEdgeSign.Negative, DomainEdgeSign.Negative,
            DomainEdgeSign.Positive, DomainEdgeSign.Positive);

    public TileModel CreatePositiveUnit(GridVector2 position, GridVector2 size)
    {
        TileModel tile = new(DomainTileType.Unit, position, size,
            DomainEdgeSign.Positive, DomainEdgeSign.Negative,
            DomainEdgeSign.Positive, DomainEdgeSign.Negative);
        tile.SetDimensions(DomainEdgeSign.Positive, DomainEdgeSign.Positive);
        return tile;
    }

    public TileModel CreateNegativeUnit(GridVector2 position, GridVector2 size) =>
        new(DomainTileType.Unit, position, size,
            DomainEdgeSign.Positive, DomainEdgeSign.Positive,
            DomainEdgeSign.Negative, DomainEdgeSign.Negative);
}
