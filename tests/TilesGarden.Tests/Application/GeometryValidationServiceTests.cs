#nullable enable

using System.Collections.Generic;
using TilesGarden.Application.DTOs;
using TilesGarden.Application.Factories;
using TilesGarden.Application.Interfaces;
using TilesGarden.Application.Services;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;
using TilesGarden.Domain.ValueObjects;
using Xunit;

namespace TilesGarden.Tests.Application;

public sealed class GeometryValidationServiceTests
{
    private readonly ITileFactory _factory = new AlgebraTileFactory();
    private readonly IGeometryValidationService _validator = new GeometryValidationService();

    [Fact]
    public void Validate_PerfectSquareXPlus1Squared_ReturnsValid()
    {
        const float u = 50f;
        AlgebraLevelModel level = new(1, 1, 1);
        TileModel x2 = _factory.CreatePositiveXSquared(new GridVector2(0f, 0f), new GridVector2(3 * u, 3 * u));
        TileModel xRight = _factory.CreatePositiveX(new GridVector2(3 * u, 0f), new GridVector2(3 * u, u));
        xRight.RotateClockwise();
        TileModel xBottom = _factory.CreatePositiveX(new GridVector2(0f, 3 * u), new GridVector2(3 * u, u));
        TileModel unit = _factory.CreatePositiveUnit(new GridVector2(3 * u, 3 * u), new GridVector2(u, u));

        ValidationSummary result = _validator.Validate(new List<TileModel> { x2, xRight, xBottom, unit }, level, u, GridVector2.Zero);

        Assert.True(result.IsValid);
        Assert.Equal(DomainValidationFailureReason.None, result.FailureReason);
        Assert.Equal("x + 1", result.HorizontalFactor);
        Assert.Equal("x + 1", result.VerticalFactor);
    }

    [Fact]
    public void Validate_OverlappingTiles_FailsWithOverlappingTiles()
    {
        const float u = 50f;
        AlgebraLevelModel level = new(1, 1, 1);
        TileModel a = _factory.CreatePositiveXSquared(new GridVector2(0f, 0f), new GridVector2(3 * u, 3 * u));
        TileModel b = _factory.CreatePositiveUnit(new GridVector2(u, u), new GridVector2(u, u));

        ValidationSummary result = _validator.Validate(new List<TileModel> { a, b }, level, u, GridVector2.Zero);

        Assert.False(result.IsValid);
        Assert.Equal(DomainValidationFailureReason.OverlappingTiles, result.FailureReason);
    }
}
