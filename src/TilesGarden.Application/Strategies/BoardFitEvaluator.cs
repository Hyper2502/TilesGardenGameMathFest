#nullable enable

using System;

namespace TilesGarden.Application.Strategies;

/// <summary>Verifies in O(1) that a quadratic factorization fits safely within 16x9 or 20x11 grids.</summary>
public static class BoardFitEvaluator
{
    public static bool FitsBoardSafely(int alpha, int beta, int factorA, int factorB)
    {
        if (alpha < 1 || beta < 1 || factorA == 0 || factorB == 0)
            return false;

        int nullPairs = ComputeNullPairsNeeded(alpha, beta, factorA, factorB);
        if (nullPairs > 3)
            return false;

        int xSqCount = alpha * beta;
        int xCount = Math.Abs(alpha * factorB + beta * factorA);
        int unitCount = Math.Abs(factorA * factorB);
        if (xSqCount > 9 || xCount > 15 || unitCount > 20)
            return false;

        int rectW = 3 * alpha + Math.Abs(factorA);
        int rectH = 3 * beta + Math.Abs(factorB);
        bool master = NeedsMasterGrid(alpha, beta, rectW, rectH, xSqCount, xCount, unitCount, nullPairs);
        int cols = master ? 20 : 16;
        int rows = master ? 11 : 9;

        return FitsRectAndSpawn(alpha, beta, rectW, rectH, xSqCount, xCount, unitCount, cols, rows);
    }

    private static int ComputeNullPairsNeeded(int alpha, int beta, int factorA, int factorB) =>
        Math.Sign(factorA) != Math.Sign(factorB)
            ? Math.Min(alpha * Math.Abs(factorB), beta * Math.Abs(factorA))
            : 0;

    private static bool NeedsMasterGrid(
        int alpha, int beta, int rectW, int rectH,
        int xSqCount, int xCount, int unitCount, int nullPairs)
    {
        int xSqCols50 = (Math.Max(1, xSqCount) + 2) / 3;
        int xCols50 = xCount > 0 ? (xCount + 7) / 8 : 0;
        int xSpan50 = xCount > 0 ? 1 + (xCols50 - 1) * 4 + 3 : 0;
        int unitSpan50 = unitCount > 0 ? Math.Min(5, unitCount) : 0;
        int clusterCols50 = xSqCols50 * 3 + xSpan50 + (unitCount > 0 ? 1 : 0) + unitSpan50;

        return xSqCount > 4 || Math.Max(alpha, beta) >= 4 || Math.Max(rectW, rectH) > 9 ||
               xCount > 8 || (rectW >= 9 && rectH >= 9 && nullPairs >= 4) || clusterCols50 > 15;
    }

    private static bool FitsRectAndSpawn(
        int alpha, int beta, int rectW, int rectH,
        int xSqCount, int xCount, int unitCount, int totalCols, int totalRows)
    {
        if (rectW > totalCols || rectH > totalRows)
            return false;
        if (Math.Max(alpha, beta) < 4 && Math.Max(rectW, rectH) > totalRows)
            return false;

        int maxXSqRows = totalRows / 3;
        int xSqCols = (xSqCount + maxXSqRows - 1) / maxXSqRows;
        int maxXRows = (xCount > totalRows - 1 && xCount <= totalRows) ? totalRows : Math.Max(4, totalRows - 1);
        int xCols = xCount > 0 ? (xCount + maxXRows - 1) / maxXRows : 0;
        int xSpanCols = xCount > 0 ? 1 + (xCols - 1) * 4 + 3 : 0;
        int spawnCols = xSqCols * 3 + xSpanCols + (unitCount > 0 ? 1 + Math.Min(5, unitCount) : 0);
        int spawnRows = Math.Max(Math.Min(maxXSqRows, xSqCount) * 3,
            Math.Max(xCount > 0 ? Math.Min(maxXRows, xCount) : 0, unitCount > 0 ? (unitCount + 4) / 5 : 0));

        return spawnCols <= totalCols && spawnRows <= totalRows;
    }
}
