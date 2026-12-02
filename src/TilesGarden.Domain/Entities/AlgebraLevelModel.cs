#nullable enable

using System;
using TilesGarden.Domain.Exceptions;

namespace TilesGarden.Domain.Entities;

/// <summary>
/// Immutable domain model for quadratic factorization:
/// (Alpha * x + FactorA)(Beta * x + FactorB) = a*x^2 + b*x + c.
/// </summary>
public sealed class AlgebraLevelModel
{
    public int LevelNumber { get; }
    public int Alpha { get; }
    public int Beta { get; }
    public int FactorA { get; }
    public int FactorB { get; }

    public int ExpectedXSquared => Alpha * Beta;
    public int ExpectedX => Alpha * FactorB + Beta * FactorA;
    public int ExpectedUnits => FactorA * FactorB;

    public int XSquaredTileCount => Math.Abs(ExpectedXSquared);
    public int XTileCount => Math.Abs(ExpectedX);
    public int UnitTileCount => Math.Abs(ExpectedUnits);

    public AlgebraLevelModel(int levelNumber, int factorA, int factorB)
        : this(levelNumber, 1, 1, factorA, factorB)
    {
    }

    public AlgebraLevelModel(int levelNumber, int alpha, int beta, int factorA, int factorB)
    {
        if (levelNumber < 1)
            throw new DomainValidationException("Level number must be at least 1.");

        LevelNumber = levelNumber;
        Alpha = Math.Max(1, Math.Abs(alpha));
        Beta = Math.Max(1, Math.Abs(beta));
        FactorA = factorA;
        FactorB = factorB;
    }
}
