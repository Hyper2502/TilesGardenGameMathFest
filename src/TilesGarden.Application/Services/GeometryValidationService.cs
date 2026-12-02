#nullable enable

using System;
using System.Collections.Generic;
using TilesGarden.Application.DTOs;
using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;
using TilesGarden.Domain.ValueObjects;

namespace TilesGarden.Application.Services;

/// <summary>
/// Pure engine-agnostic algebraic rectangle validator (all methods strictly &lt; 30 lines).
/// </summary>
public sealed class GeometryValidationService : IGeometryValidationService
{
    private const float OverlapTol = 0.5f;
    private const float TouchTol = 1.5f;
    private const float GridTol = 0.04f;

    public bool HasOverlaps(IReadOnlyList<TileModel> tiles)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        for (int i = 0; i < tiles.Count; i++)
        {
            for (int j = i + 1; j < tiles.Count; j++)
            {
                if (AreOverlapping(tiles[i], tiles[j]))
                    return true;
            }
        }
        return false;
    }

    public bool HasExpectedTiles(IReadOnlyList<TileModel> tiles, AlgebraLevelModel level)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        ArgumentNullException.ThrowIfNull(level);

        int posX2 = 0, negX2 = 0, xSum = 0, unitSum = 0;
        foreach (TileModel t in tiles)
        {
            if (t.Type == DomainTileType.XSquared) posX2++;
            else if (t.Type == DomainTileType.NegativeXSquared) negX2++;
            else if (t.Type is DomainTileType.X or DomainTileType.NegativeX) xSum += t.AreaSign;
            else if (t.Type == DomainTileType.Unit) unitSum += t.AreaSign;
        }

        return posX2 == level.ExpectedXSquared && negX2 == 0 &&
               xSum == level.ExpectedX && unitSum == level.ExpectedUnits;
    }

    public ValidationSummary Validate(
        IReadOnlyList<TileModel> tiles,
        AlgebraLevelModel level,
        float unitSize,
        GridVector2 gridOrigin)
    {
        if (tiles is null || tiles.Count == 0 || level is null || unitSize <= 0f)
            return Fail(DomainValidationFailureReason.EmptyBoard);
        if (HasOverlaps(tiles))
            return Fail(DomainValidationFailureReason.OverlappingTiles);
        if (!HasCompatibleUnitContacts(tiles))
            return Fail(DomainValidationFailureReason.IncompatibleEdges);
        if (!HasExpectedTiles(tiles, level))
            return Fail(DomainValidationFailureReason.UnexpectedTileCounts);
        if (!TryComputeGridBounds(tiles, unitSize, gridOrigin, out GridBounds bounds))
            return Fail(DomainValidationFailureReason.IncompleteRectangle);

        return ValidateAlgebraicStructure(tiles, level, unitSize, gridOrigin, bounds);
    }

    private static ValidationSummary Fail(DomainValidationFailureReason reason) =>
        new(false, reason, string.Empty, string.Empty);

    private static bool AreOverlapping(TileModel a, TileModel b)
    {
        float ox = Math.Min(a.Position.X + a.Size.X, b.Position.X + b.Size.X) - Math.Max(a.Position.X, b.Position.X);
        float oy = Math.Min(a.Position.Y + a.Size.Y, b.Position.Y + b.Size.Y) - Math.Max(a.Position.Y, b.Position.Y);
        return ox > OverlapTol && oy > OverlapTol;
    }

    private static bool HasCompatibleUnitContacts(IReadOnlyList<TileModel> tiles)
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            for (int j = i + 1; j < tiles.Count; j++)
            {
                if (!ArePairEdgesCompatible(tiles[i], tiles[j]))
                    return false;
            }
        }
        return true;
    }

    private static bool ArePairEdgesCompatible(TileModel a, TileModel b)
    {
        if (a.Type != DomainTileType.Unit && b.Type != DomainTileType.Unit)
            return true;

        if (!TryFindTouchingEdges(a, b, out string edgeA, out string edgeB))
            return true;

        if (a.Type == DomainTileType.Unit && b.Type == DomainTileType.Unit)
            return a.AreaSign == b.AreaSign;

        return GetEdgeSign(a, edgeA) == GetEdgeSign(b, edgeB);
    }

    private static bool TryFindTouchingEdges(TileModel a, TileModel b, out string edgeA, out string edgeB)
    {
        float ovY = Math.Min(a.Position.Y + a.Size.Y, b.Position.Y + b.Size.Y) - Math.Max(a.Position.Y, b.Position.Y);
        float ovX = Math.Min(a.Position.X + a.Size.X, b.Position.X + b.Size.X) - Math.Max(a.Position.X, b.Position.X);

        if (ovY > TouchTol && Math.Abs(a.Position.X + a.Size.X - b.Position.X) <= TouchTol)
            return SetEdges("Right", "Left", out edgeA, out edgeB);
        if (ovY > TouchTol && Math.Abs(b.Position.X + b.Size.X - a.Position.X) <= TouchTol)
            return SetEdges("Left", "Right", out edgeA, out edgeB);
        if (ovX > TouchTol && Math.Abs(a.Position.Y + a.Size.Y - b.Position.Y) <= TouchTol)
            return SetEdges("Bottom", "Top", out edgeA, out edgeB);
        if (ovX > TouchTol && Math.Abs(b.Position.Y + b.Size.Y - a.Position.Y) <= TouchTol)
            return SetEdges("Top", "Bottom", out edgeA, out edgeB);

        edgeA = edgeB = string.Empty;
        return false;
    }

    private static bool SetEdges(string a, string b, out string outA, out string outB)
    {
        outA = a;
        outB = b;
        return true;
    }

    private static DomainEdgeSign GetEdgeSign(TileModel tile, string edge)
    {
        if (tile.Type == DomainTileType.Unit)
        {
            return edge switch
            {
                "Top" => tile.Top, "Bottom" => tile.Bottom,
                "Left" => tile.Left, "Right" => tile.Right,
                _ => DomainEdgeSign.Positive
            };
        }

        return tile.Type is DomainTileType.NegativeX or DomainTileType.NegativeXSquared
            ? DomainEdgeSign.Negative
            : DomainEdgeSign.Positive;
    }

    private static bool TryComputeGridBounds(
        IReadOnlyList<TileModel> tiles, float unitSize, GridVector2 origin, out GridBounds bounds)
    {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        long tileArea = 0;

        foreach (TileModel tile in tiles)
        {
            if (!TrySnapCellRect(tile, unitSize, origin, out CellRect r))
            {
                bounds = default;
                return false;
            }
            minX = Math.Min(minX, r.X);
            minY = Math.Min(minY, r.Y);
            maxX = Math.Max(maxX, r.X + r.W);
            maxY = Math.Max(maxY, r.Y + r.H);
            tileArea += (long)r.W * r.H;
        }

        bounds = new GridBounds(minX, minY, maxX, maxY);
        return tileArea == (long)(maxX - minX) * (maxY - minY);
    }

    private static bool TrySnapCellRect(TileModel t, float unitSize, GridVector2 origin, out CellRect rect)
    {
        float gx = (t.Position.X - origin.X) / unitSize;
        float gy = (t.Position.Y - origin.Y) / unitSize;
        float gw = t.Size.X / unitSize;
        float gh = t.Size.Y / unitSize;

        bool aligned = Math.Abs(gx - MathF.Round(gx)) <= GridTol &&
                       Math.Abs(gy - MathF.Round(gy)) <= GridTol &&
                       Math.Abs(gw - MathF.Round(gw)) <= GridTol &&
                       Math.Abs(gh - MathF.Round(gh)) <= GridTol;

        int w = (int)MathF.Round(gw);
        int h = (int)MathF.Round(gh);
        rect = new CellRect((int)MathF.Round(gx), (int)MathF.Round(gy), w, h);
        return aligned && w > 0 && h > 0;
    }

    private static ValidationSummary ValidateAlgebraicStructure(
        IReadOnlyList<TileModel> tiles, AlgebraLevelModel level,
        float unitSize, GridVector2 origin, GridBounds bounds)
    {
        if (!TryExtractSquareBlock(tiles, level, unitSize, origin, out SquareBlock sq))
            return Fail(DomainValidationFailureReason.NonCompactXSquaredBlock);

        bool atLeft = sq.MinX == bounds.MinX;
        bool atRight = sq.MaxX == bounds.MaxX;
        bool atTop = sq.MinY == bounds.MinY;
        bool atBottom = sq.MaxY == bounds.MaxY;
        if (!(atLeft || atRight) || !(atTop || atBottom))
            return Fail(DomainValidationFailureReason.XSquaredNotInCorner);

        StripSummary strips = InspectStrips(tiles, unitSize, origin, bounds, sq, atLeft, atRight, atTop, atBottom);
        if (strips.InvalidArrangement)
            return Fail(DomainValidationFailureReason.InvalidAlgebraicArrangement);
        if (strips.MixedSigns)
            return Fail(DomainValidationFailureReason.MixedXStripSigns);

        return BuildFinalSummary(level, bounds, sq, strips);
    }

    private static bool TryExtractSquareBlock(
        IReadOnlyList<TileModel> tiles, AlgebraLevelModel level,
        float unitSize, GridVector2 origin, out SquareBlock block)
    {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        int area = 0, count = 0, baseSide = 3;

        foreach (TileModel t in tiles)
        {
            if (t.Type is not (DomainTileType.XSquared or DomainTileType.NegativeXSquared))
                continue;

            TrySnapCellRect(t, unitSize, origin, out CellRect r);
            if (r.W != r.H) { block = default; return false; }

            baseSide = r.W;
            minX = Math.Min(minX, r.X);
            minY = Math.Min(minY, r.Y);
            maxX = Math.Max(maxX, r.X + r.W);
            maxY = Math.Max(maxY, r.Y + r.H);
            area += r.W * r.H;
            count++;
        }

        int bw = maxX - minX, bh = maxY - minY;
        block = new SquareBlock(minX, minY, maxX, maxY, baseSide);
        return count == level.ExpectedXSquared && count > 0 &&
               bw * bh == area && bw % baseSide == 0 && bh % baseSide == 0;
    }

    private static StripSummary InspectStrips(
        IReadOnlyList<TileModel> tiles, float unitSize, GridVector2 origin, GridBounds b,
        SquareBlock sq, bool atLeft, bool atRight, bool atTop, bool atBottom)
    {
        int stripL = atLeft ? sq.MaxX : b.MinX, stripR = atRight ? sq.MinX : b.MaxX;
        int stripT = atTop ? sq.MaxY : b.MinY, stripB = atBottom ? sq.MinY : b.MaxY;
        int vSign = 1, hSign = 1;
        bool hasV = false, hasH = false, mixed = false;

        foreach (TileModel t in tiles)
        {
            if (t.Type is DomainTileType.XSquared or DomainTileType.NegativeXSquared)
                continue;

            TrySnapCellRect(t, unitSize, origin, out CellRect r);
            if (t.Type == DomainTileType.Unit)
            {
                if (r.X < stripL || r.X + r.W > stripR || r.Y < stripT || r.Y + r.H > stripB)
                    return new StripSummary(1, 1, false, false, false, true);
                continue;
            }

            bool isH = IsHorizontalStrip(r, sq);
            bool isV = IsVerticalStrip(r, sq);
            if (!isH && !isV) return new StripSummary(1, 1, false, false, false, true);

            if (isV) TrackSign(t.AreaSign, ref hasV, ref vSign, ref mixed);
            else TrackSign(t.AreaSign, ref hasH, ref hSign, ref mixed);
        }

        return new StripSummary(vSign, hSign, hasV, hasH, mixed, false);
    }

    private static bool IsHorizontalStrip(CellRect r, SquareBlock sq) =>
        r.W == sq.Side && r.H == 1 && r.X >= sq.MinX && r.X + r.W <= sq.MaxX &&
        (r.X - sq.MinX) % sq.Side == 0 && (r.Y + r.H <= sq.MinY || r.Y >= sq.MaxY);

    private static bool IsVerticalStrip(CellRect r, SquareBlock sq) =>
        r.H == sq.Side && r.W == 1 && r.Y >= sq.MinY && r.Y + r.H <= sq.MaxY &&
        (r.Y - sq.MinY) % sq.Side == 0 && (r.X + r.W <= sq.MinX || r.X >= sq.MaxX);

    private static void TrackSign(int areaSign, ref bool found, ref int storedSign, ref bool mixed)
    {
        if (!found) { storedSign = areaSign; found = true; }
        else if (storedSign != areaSign) { mixed = true; }
    }

    private static ValidationSummary BuildFinalSummary(
        AlgebraLevelModel level, GridBounds bounds, SquareBlock sq, StripSummary strips)
    {
        int alpha = (sq.MaxX - sq.MinX) / sq.Side;
        int beta = (sq.MaxY - sq.MinY) / sq.Side;
        int hConst = (bounds.MaxX - bounds.MinX) - (sq.MaxX - sq.MinX);
        int vConst = (bounds.MaxY - bounds.MinY) - (sq.MaxY - sq.MinY);

        if (hConst < 0 || vConst < 0 || (hConst > 0 && !strips.HasV) || (vConst > 0 && !strips.HasH))
            return Fail(DomainValidationFailureReason.InvalidAlgebraicArrangement);

        int hSigned = hConst * (strips.HasV ? strips.VSign : 1);
        int vSigned = vConst * (strips.HasH ? strips.HSign : 1);
        if (alpha * beta != level.ExpectedXSquared ||
            alpha * vSigned + beta * hSigned != level.ExpectedX ||
            hSigned * vSigned != level.ExpectedUnits)
            return Fail(DomainValidationFailureReason.InvalidAlgebraicArrangement);

        string hFactor = PolynomialFormatter.FormatFactor(alpha, hSigned);
        string vFactor = PolynomialFormatter.FormatFactor(beta, vSigned);
        return new ValidationSummary(true, DomainValidationFailureReason.None, hFactor, vFactor);
    }

    private readonly record struct CellRect(int X, int Y, int W, int H);
    private readonly record struct GridBounds(int MinX, int MinY, int MaxX, int MaxY);
    private readonly record struct SquareBlock(int MinX, int MinY, int MaxX, int MaxY, int Side);
    private readonly record struct StripSummary(int VSign, int HSign, bool HasV, bool HasH, bool MixedSigns, bool InvalidArrangement);
}
