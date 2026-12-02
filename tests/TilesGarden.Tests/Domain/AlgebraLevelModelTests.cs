#nullable enable

using TilesGarden.Application.Services;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Exceptions;
using Xunit;

namespace TilesGarden.Tests.Domain;

public sealed class AlgebraLevelModelTests
{
    [Fact]
    public void MonicConstructor_ComputesExpandedCoefficientsCorrectly()
    {
        AlgebraLevelModel level = new(1, 2, 3);

        Assert.Equal(1, level.ExpectedXSquared);
        Assert.Equal(5, level.ExpectedX);
        Assert.Equal(6, level.ExpectedUnits);
        Assert.Equal("x² + 5x + 6", PolynomialFormatter.FormatExpanded(level));
        Assert.Equal("(x + 2)(x + 3)", PolynomialFormatter.FormatFactored(level));
    }

    [Fact]
    public void GeneralConstructor_ComputesNonMonicDifferenceOfSquares()
    {
        AlgebraLevelModel level = new(44, 2, 2, 3, -3);

        Assert.Equal(4, level.ExpectedXSquared);
        Assert.Equal(0, level.ExpectedX);
        Assert.Equal(-9, level.ExpectedUnits);
        Assert.Equal("4x² - 9", PolynomialFormatter.FormatExpanded(level));
    }

    [Fact]
    public void Constructor_WithInvalidLevelNumber_ThrowsDomainValidationException()
    {
        Assert.Throws<DomainValidationException>(() => new AlgebraLevelModel(0, 1, 1));
    }

    [Fact]
    public void PlayerProfile_UnlockStoryLevel_ClampsToMax50()
    {
        PlayerProfile profile = new() { Id = "p1", Name = "Kiwi" };
        profile.UnlockStoryLevel(999);

        Assert.Equal(PlayerProfile.MaxStoryLevels, profile.HighestStoryLevelUnlocked);
    }
}
