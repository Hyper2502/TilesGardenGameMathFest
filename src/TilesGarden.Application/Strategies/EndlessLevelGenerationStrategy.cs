#nullable enable

using System;
using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;

namespace TilesGarden.Application.Strategies;

/// <summary>GoF Strategy implementation for procedural 6-tier Endless Arcade generation.</summary>
public sealed class EndlessLevelGenerationStrategy : ILevelGenerationStrategy
{
    private static readonly (int Alpha, int Beta, int A, int B)[] FallbackPool =
    {
        (1, 1, 1, 2), (1, 1, -2, -2), (1, 1, 3, -1),
        (1, 1, 2, -2), (2, 1, 1, -2), (2, 2, 3, -1)
    };

    private readonly Random _rng;

    public EndlessLevelGenerationStrategy(Random? rng = null)
    {
        _rng = rng ?? Random.Shared;
    }

    public DomainGameMode SupportedMode => DomainGameMode.Endless;

    public bool FitsBoardSafely(int alpha, int beta, int factorA, int factorB) =>
        BoardFitEvaluator.FitsBoardSafely(alpha, beta, factorA, factorB);

    public AlgebraLevelModel GenerateLevel(int levelNumber, AlgebraLevelModel? previousLevel = null)
    {
        int safeLevel = Math.Max(1, levelNumber);
        for (int attempt = 0; attempt < 48; attempt++)
        {
            (int alpha, int beta, int a, int b) = RollForTier(safeLevel);
            if (!FitsBoardSafely(alpha, beta, a, b))
                continue;

            AlgebraLevelModel candidate = new(safeLevel, alpha, beta, a, b);
            if (!MatchesPrevious(candidate, previousLevel))
                return candidate;
        }

        return SelectFallback(safeLevel, previousLevel);
    }

    private AlgebraLevelModel SelectFallback(int levelNumber, AlgebraLevelModel? prev)
    {
        int tierIdx = levelNumber switch
        {
            <= 2 => 0, <= 4 => 1, <= 7 => 2,
            <= 10 => 3, <= 14 => 4, _ => 5
        };

        for (int offset = 0; offset < FallbackPool.Length; offset++)
        {
            var (alpha, beta, a, b) = FallbackPool[(tierIdx + offset) % FallbackPool.Length];
            AlgebraLevelModel fallback = new(levelNumber, alpha, beta, a, b);
            if (!MatchesPrevious(fallback, prev))
                return fallback;
        }

        var (fa, fb, fA, fB) = FallbackPool[tierIdx];
        return new AlgebraLevelModel(levelNumber, fa, fb, fA, fB);
    }

    private static bool MatchesPrevious(AlgebraLevelModel candidate, AlgebraLevelModel? prev) =>
        prev is not null &&
        candidate.ExpectedXSquared == prev.ExpectedXSquared &&
        candidate.ExpectedX == prev.ExpectedX &&
        candidate.ExpectedUnits == prev.ExpectedUnits;

    private int NextRange(int minInclusive, int maxInclusive) =>
        _rng.Next(minInclusive, maxInclusive + 1);

    private int RandomSign() => NextRange(0, 1) == 0 ? 1 : -1;

    private (int Alpha, int Beta, int A, int B) RollForTier(int level) => level switch
    {
        <= 2 => RollTier1(),
        <= 4 => RollTier2(),
        <= 7 => RollTier3(),
        <= 10 => RollTier4(),
        <= 14 => RollTier5(),
        _ => RollTier6()
    };

    private (int, int, int, int) RollTier1()
    {
        int a = NextRange(1, 3);
        int b = NextRange(1, Math.Max(1, Math.Min(3, 4 - a)));
        return (1, 1, a, b);
    }

    private (int, int, int, int) RollTier2()
    {
        int sign = RandomSign();
        return (1, 1, NextRange(1, 3) * sign, NextRange(1, 3) * sign);
    }

    private (int, int, int, int) RollTier3()
    {
        if (NextRange(1, 100) <= 35)
        {
            int sign = RandomSign();
            int a = NextRange(2, 4);
            int b = NextRange(2, Math.Min(4, 12 / a));
            return (1, 1, a * sign, b * sign);
        }

        int pos = NextRange(1, 3);
        int neg = -NextRange(1, 3);
        if (Math.Min(pos, -neg) > 2)
        {
            if (NextRange(0, 1) == 0) pos = 2; else neg = -2;
        }
        return NextRange(0, 1) == 0 ? (1, 1, pos, neg) : (1, 1, neg, pos);
    }

    private (int, int, int, int) RollTier4()
    {
        int roll = NextRange(1, 100);
        if (roll <= 35)
        {
            int sq = NextRange(2, 3);
            return NextRange(0, 1) == 0 ? (1, 1, sq, -sq) : (1, 1, -sq, sq);
        }
        if (roll <= 70)
        {
            int big = NextRange(2, 4);
            int smallNeg = -NextRange(2, Math.Min(3, 12 / big));
            return NextRange(0, 1) == 0 ? (1, 1, big, smallNeg) : (1, 1, smallNeg, big);
        }

        int sign = RandomSign();
        int a = NextRange(1, 2) * sign;
        int b = NextRange(1, 2) * sign;
        return NextRange(0, 1) == 0 ? (2, 1, a, b) : (1, 2, a, b);
    }

    private (int, int, int, int) RollTier5()
    {
        int roll = NextRange(1, 100);
        if (roll <= 25)
        {
            int b = -NextRange(3, 4);
            return NextRange(0, 1) == 0 ? (1, 1, 3, b) : (1, 1, b, 3);
        }
        if (roll <= 75)
        {
            int a = NextRange(1, 2);
            int b = NextRange(1, 3);
            if (NextRange(1, 100) <= 65)
                return NextRange(0, 1) == 0 ? (2, 1, -a, b) : (2, 1, a, -b);
            int sign = RandomSign();
            return (2, 1, a * sign, b * sign);
        }

        int s3 = RandomSign();
        return (3, 1, NextRange(1, 2) * s3, NextRange(1, 2) * s3);
    }

    private (int, int, int, int) RollTier6()
    {
        int roll = NextRange(1, 100);
        if (roll <= 25)
            return (2, 1, NextRange(1, 3) * RandomSign(), NextRange(1, 3) * RandomSign());
        if (roll <= 48)
            return RollMasterPair(3, 1, 2, 2, 60);
        if (roll <= 68)
            return RollMasterQuad();
        if (roll <= 84)
            return RollMasterPair(4, 1, 3, 2, 55);
        return RollMasterPair(3, 2, 2, 3, 55);
    }

    private (int, int, int, int) RollMasterQuad()
    {
        if (NextRange(1, 100) <= 65)
        {
            int pos = NextRange(1, 3);
            return NextRange(0, 1) == 0 ? (2, 2, pos, -1) : (2, 2, -1, pos);
        }

        int sign = RandomSign();
        return (2, 2, NextRange(1, 3) * sign, NextRange(1, 2) * sign);
    }

    private (int, int, int, int) RollMasterPair(int alpha, int beta, int maxA, int maxB, int mixedChance)
    {
        int a = NextRange(1, maxA);
        int b = NextRange(1, maxB);
        if (NextRange(1, 100) <= mixedChance)
            return NextRange(0, 1) == 0 ? (alpha, beta, -a, b) : (alpha, beta, a, -b);

        int sign = RandomSign();
        return (alpha, beta, a * sign, b * sign);
    }
}
