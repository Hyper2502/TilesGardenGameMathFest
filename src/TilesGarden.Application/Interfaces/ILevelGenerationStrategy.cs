#nullable enable

using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;

namespace TilesGarden.Application.Interfaces;

/// <summary>GoF Strategy Pattern contract for generating Story or Endless factorization levels.</summary>
public interface ILevelGenerationStrategy
{
    DomainGameMode SupportedMode { get; }
    AlgebraLevelModel GenerateLevel(int levelNumber, AlgebraLevelModel? previousLevel = null);
    bool FitsBoardSafely(int alpha, int beta, int factorA, int factorB);
}
