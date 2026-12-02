#nullable enable

using TilesGarden.Domain.Entities;
using TilesGarden.Domain.ValueObjects;

namespace TilesGarden.Application.Interfaces;

/// <summary>GoF Factory Pattern contract for creating properly polarized algebra tiles.</summary>
public interface ITileFactory
{
    TileModel CreatePositiveXSquared(GridVector2 position, GridVector2 size);
    TileModel CreateNegativeXSquared(GridVector2 position, GridVector2 size);
    TileModel CreatePositiveX(GridVector2 position, GridVector2 size);
    TileModel CreateNegativeX(GridVector2 position, GridVector2 size);
    TileModel CreatePositiveUnit(GridVector2 position, GridVector2 size);
    TileModel CreateNegativeUnit(GridVector2 position, GridVector2 size);
}
