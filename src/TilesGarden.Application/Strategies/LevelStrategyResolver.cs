#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using TilesGarden.Application.Interfaces;
using TilesGarden.Domain.Enums;

namespace TilesGarden.Application.Strategies;

/// <summary>Resolves the active GoF ILevelGenerationStrategy by game mode.</summary>
public sealed class LevelStrategyResolver
{
    private readonly IReadOnlyDictionary<DomainGameMode, ILevelGenerationStrategy> _strategies;

    public LevelStrategyResolver(IEnumerable<ILevelGenerationStrategy> strategies)
    {
        ArgumentNullException.ThrowIfNull(strategies);
        _strategies = strategies.ToDictionary(s => s.SupportedMode);
    }

    public ILevelGenerationStrategy Resolve(DomainGameMode mode)
    {
        if (_strategies.TryGetValue(mode, out ILevelGenerationStrategy? strategy))
            return strategy;

        throw new InvalidOperationException($"No level generation strategy registered for {mode}.");
    }
}
