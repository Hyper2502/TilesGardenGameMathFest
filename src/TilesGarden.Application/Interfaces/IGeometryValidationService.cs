#nullable enable

using System.Collections.Generic;
using TilesGarden.Application.DTOs;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.ValueObjects;

namespace TilesGarden.Application.Interfaces;

/// <summary>Pure domain contract for validating algebraic rectangle constructions.</summary>
public interface IGeometryValidationService
{
    bool HasOverlaps(IReadOnlyList<TileModel> tiles);
    bool HasExpectedTiles(IReadOnlyList<TileModel> tiles, AlgebraLevelModel level);
    ValidationSummary Validate(
        IReadOnlyList<TileModel> tiles,
        AlgebraLevelModel level,
        float unitSize,
        GridVector2 gridOrigin);
}
