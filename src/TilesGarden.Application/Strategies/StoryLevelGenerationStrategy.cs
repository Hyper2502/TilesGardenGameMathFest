#nullable enable

using System;
using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;

namespace TilesGarden.Application.Strategies;

/// <summary>GoF Strategy implementation for the curated 50-level Story Mode curriculum.</summary>
public sealed class StoryLevelGenerationStrategy : ILevelGenerationStrategy
{
    public const int TotalStoryLevels = 50;

    private static readonly (int Alpha, int Beta, int A, int B)[] Curriculum =
    {
        (1, 1, 1, 1), (1, 1, 2, 1), (1, 1, 2, 2), (1, 1, 4, 1),
        (1, 1, 3, 2), (1, 1, 3, 3), (1, 1, 5, 1), (1, 1, 4, 3),
        (1, 1, -1, -1), (1, 1, -2, -1), (1, 1, -2, -2), (1, 1, -3, -2),
        (1, 1, -4, -2), (1, 1, -3, -3), (1, 1, -5, -2), (1, 1, -4, -3),
        (1, 1, 2, -1), (1, 1, -3, 1), (1, 1, 4, -1), (1, 1, -3, 2),
        (1, 1, 4, -2), (1, 1, -4, 2), (1, 1, 5, -2), (1, 1, -5, 3),
        (1, 1, 1, -1), (1, 1, 2, -2), (1, 1, 3, -2), (1, 1, 3, -3),
        (1, 1, -4, 3), (1, 1, 4, -3), (1, 1, 4, -4), (1, 1, -5, 4),
        (2, 1, 1, 1), (2, 1, 1, 3), (3, 1, 1, 2), (2, 1, -1, -3),
        (3, 1, -2, -1), (2, 1, 3, -2), (3, 1, -1, 2), (3, 1, 2, -2),
        (2, 2, 1, 3), (4, 1, 1, 2), (2, 2, -3, -3), (2, 2, 3, -3),
        (4, 1, -3, 2), (3, 2, 1, 3), (3, 2, -2, -3), (3, 2, -2, 3),
        (3, 3, 2, -2), (3, 2, 2, -5)
    };

    public DomainGameMode SupportedMode => DomainGameMode.Story;

    public AlgebraLevelModel GenerateLevel(int levelNumber, AlgebraLevelModel? previousLevel = null)
    {
        int clamped = Math.Clamp(levelNumber, 1, TotalStoryLevels);
        (int alpha, int beta, int a, int b) = Curriculum[clamped - 1];
        return new AlgebraLevelModel(clamped, alpha, beta, a, b);
    }

    public bool FitsBoardSafely(int alpha, int beta, int factorA, int factorB) =>
        BoardFitEvaluator.FitsBoardSafely(alpha, beta, factorA, factorB);
}
