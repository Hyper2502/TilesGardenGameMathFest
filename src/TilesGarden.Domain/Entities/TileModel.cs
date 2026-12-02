#nullable enable

using TilesGarden.Domain.Enums;
using TilesGarden.Domain.ValueObjects;

namespace TilesGarden.Domain.Entities;

/// <summary>Pure domain representation of an algebra tile on the board.</summary>
public sealed class TileModel
{
    public DomainTileType Type { get; }
    public bool IsLoaned { get; set; }
    public GridVector2 Position { get; set; }
    public GridVector2 Size { get; private set; }

    public DomainEdgeSign Top { get; private set; }
    public DomainEdgeSign Bottom { get; private set; }
    public DomainEdgeSign Left { get; private set; }
    public DomainEdgeSign Right { get; private set; }

    public DomainEdgeSign HorizontalSign { get; private set; }
    public DomainEdgeSign VerticalSign { get; private set; }

    public int AreaSign =>
        (HorizontalSign == DomainEdgeSign.Positive ? 1 : -1) *
        (VerticalSign == DomainEdgeSign.Positive ? 1 : -1);

    public TileModel(
        DomainTileType type,
        GridVector2 position,
        GridVector2 size,
        DomainEdgeSign top = DomainEdgeSign.Positive,
        DomainEdgeSign bottom = DomainEdgeSign.Positive,
        DomainEdgeSign left = DomainEdgeSign.Positive,
        DomainEdgeSign right = DomainEdgeSign.Positive)
    {
        Type = type;
        Position = position;
        Size = size;
        Top = top;
        Bottom = bottom;
        Left = left;
        Right = right;
        HorizontalSign = right;
        VerticalSign = top;
    }

    public void SetDimensions(DomainEdgeSign horizontal, DomainEdgeSign vertical)
    {
        HorizontalSign = horizontal;
        VerticalSign = vertical;
    }

    public void RotateClockwise()
    {
        (Top, Right, Bottom, Left) = (Left, Top, Right, Bottom);
        Size = Size.Swapped();
        (HorizontalSign, VerticalSign) = (VerticalSign, HorizontalSign);
    }
}
