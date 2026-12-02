#nullable enable

using System;
using TilesGarden.Application.Interfaces;
using TilesGarden.Application.Strategies;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;
using Xunit;

namespace TilesGarden.Tests.Application;

public sealed class LevelGenerationStrategyTests
{
    [Fact]
    public void StoryStrategy_GeneratesExpectedCuratedLevel1And50()
    {
        ILevelGenerationStrategy strategy = new StoryLevelGenerationStrategy();
        AlgebraLevelModel lv1 = strategy.GenerateLevel(1);
        AlgebraLevelModel lv50 = strategy.GenerateLevel(50);

        Assert.Equal(DomainGameMode.Story, strategy.SupportedMode);
        Assert.Equal(1, lv1.ExpectedXSquared);
        Assert.Equal(2, lv1.ExpectedX);
        Assert.Equal(1, lv1.ExpectedUnits);
        Assert.Equal(6, lv50.ExpectedXSquared);
        Assert.Equal(-11, lv50.ExpectedX);
        Assert.Equal(-10, lv50.ExpectedUnits);
    }

    [Fact]
    public void EndlessStrategy_DoesNotRepeatPreviousPolynomialAndFitsBoard()
    {
        ILevelGenerationStrategy strategy = new EndlessLevelGenerationStrategy(new Random(42));
        AlgebraLevelModel first = strategy.GenerateLevel(5);
        AlgebraLevelModel second = strategy.GenerateLevel(6, first);

        Assert.True(strategy.FitsBoardSafely(first.Alpha, first.Beta, first.FactorA, first.FactorB));
        Assert.True(strategy.FitsBoardSafely(second.Alpha, second.Beta, second.FactorA, second.FactorB));
        bool samePoly = first.ExpectedXSquared == second.ExpectedXSquared &&
                        first.ExpectedX == second.ExpectedX &&
                        first.ExpectedUnits == second.ExpectedUnits;
        Assert.False(samePoly);
    }

    [Fact]
    public void StrategyResolver_ResolvesCorrectStrategyPerGameMode()
    {
        LevelStrategyResolver resolver = new(new ILevelGenerationStrategy[]
        {
            new StoryLevelGenerationStrategy(),
            new EndlessLevelGenerationStrategy(new Random(7))
        });

        Assert.IsType<StoryLevelGenerationStrategy>(resolver.Resolve(DomainGameMode.Story));
        Assert.IsType<EndlessLevelGenerationStrategy>(resolver.Resolve(DomainGameMode.Endless));
    }
}
