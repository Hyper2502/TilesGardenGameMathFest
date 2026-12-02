#nullable enable

using System;

namespace TilesGarden.Domain.ValueObjects;

/// <summary>Engine-agnostic 2D coordinate/size value object for pure domain calculations.</summary>
public readonly record struct GridVector2(float X, float Y)
{
    public static GridVector2 Zero => new(0f, 0f);

    public GridVector2 Swapped() => new(Y, X);

    public float DistanceTo(GridVector2 other)
    {
        float dx = X - other.X;
        float dy = Y - other.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
