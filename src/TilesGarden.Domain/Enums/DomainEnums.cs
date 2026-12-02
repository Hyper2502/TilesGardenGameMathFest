#nullable enable

namespace TilesGarden.Domain.Enums;

public enum DomainGameMode
{
    Story,
    Endless
}

public enum DomainTileType
{
    XSquared,
    NegativeXSquared,
    X,
    NegativeX,
    Unit
}

public enum DomainEdgeSign
{
    Positive,
    Negative
}

public enum DomainValidationFailureReason
{
    None,
    EmptyBoard,
    OverlappingTiles,
    IncompatibleEdges,
    UnexpectedTileCounts,
    IncompleteRectangle,
    NonCompactXSquaredBlock,
    XSquaredNotInCorner,
    MixedXStripSigns,
    InvalidAlgebraicArrangement
}
