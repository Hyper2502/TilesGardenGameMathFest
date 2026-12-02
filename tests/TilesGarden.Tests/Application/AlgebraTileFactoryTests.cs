#nullable enable

using TilesGarden.Application.Factories;
using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;
using TilesGarden.Domain.ValueObjects;
using Xunit;

namespace TilesGarden.Tests.Application;

public sealed class AlgebraTileFactoryTests
{
    private readonly ITileFactory _factory = new AlgebraTileFactory();

    [Fact]
    public void CreatePositiveUnit_UsesModelA2AdjacentPositiveEdges()
    {
        TileModel unit = _factory.CreatePositiveUnit(GridVector2.Zero, new GridVector2(50f, 50f));

        Assert.Equal(DomainTileType.Unit, unit.Type);
        Assert.Equal(1, unit.AreaSign);
        Assert.Equal(DomainEdgeSign.Positive, unit.Top);
        Assert.Equal(DomainEdgeSign.Positive, unit.Left);
        Assert.Equal(DomainEdgeSign.Negative, unit.Bottom);
        Assert.Equal(DomainEdgeSign.Negative, unit.Right);
    }

    [Fact]
    public void CreateNegativeX_HasNegativeAreaSignAndSwapsSizeOnRotate()
    {
        TileModel bar = _factory.CreateNegativeX(GridVector2.Zero, new GridVector2(150f, 50f));
        bar.RotateClockwise();

        Assert.Equal(-1, bar.AreaSign);
        Assert.Equal(50f, bar.Size.X);
        Assert.Equal(150f, bar.Size.Y);
    }
}
