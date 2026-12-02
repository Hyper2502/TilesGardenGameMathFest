#nullable enable

using System;
using TilesGarden.Domain.Entities;

namespace TilesGarden.Application.Services;

/// <summary>Formats expanded quadratic polynomials and binomial factorizations.</summary>
public static class PolynomialFormatter
{
    public static string FormatExpanded(AlgebraLevelModel? level)
    {
        if (level is null)
            return "x² + 2x + 1";

        string expr = level.ExpectedXSquared switch
        {
            1 => "x²",
            -1 => "-x²",
            _ => $"{level.ExpectedXSquared}x²"
        };

        expr += FormatLinearTerm(level.ExpectedX);
        expr += FormatConstantTerm(level.ExpectedUnits);
        return expr;
    }

    public static string FormatFactored(AlgebraLevelModel? level)
    {
        if (level is null)
            return "(x + 1)(x + 1)";

        return $"({FormatFactor(level.Alpha, level.FactorA)})({FormatFactor(level.Beta, level.FactorB)})";
    }

    public static string FormatFactor(int coeff, int constant)
    {
        string xPart = coeff <= 1 ? "x" : $"{coeff}x";
        if (constant == 0)
            return xPart;
        return constant > 0 ? $"{xPart} + {constant}" : $"{xPart} - {Math.Abs(constant)}";
    }

    private static string FormatLinearTerm(int xCount) => xCount switch
    {
        > 1 => $" + {xCount}x",
        1 => " + x",
        -1 => " - x",
        < -1 => $" - {Math.Abs(xCount)}x",
        _ => string.Empty
    };

    private static string FormatConstantTerm(int units) => units switch
    {
        > 0 => $" + {units}",
        < 0 => $" - {Math.Abs(units)}",
        _ => string.Empty
    };
}
