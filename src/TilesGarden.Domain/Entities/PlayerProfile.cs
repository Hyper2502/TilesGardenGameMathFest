#nullable enable

using System;
using TilesGarden.Domain.Exceptions;

namespace TilesGarden.Domain.Entities;

/// <summary>Persistent student profile entity managed via EF Core Code-First.</summary>
public sealed class PlayerProfile
{
    public const int MaxStoryLevels = 50;
    public const int MaxNameLength = 16;

    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = "Jugador 1";
    public int HighestStoryLevelUnlocked { get; set; } = 1;
    public int LastPlayedStoryLevel { get; set; } = 1;
    public bool StoryCompleted { get; set; }
    public int BestEndlessStreak { get; set; }
    public int BestEndlessLevel { get; set; } = 1;
    public int TotalEndlessSolved { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public string CreatedByExternalId { get; set; } = string.Empty;
    public string CreatedByExternalName { get; set; } = string.Empty;
    public string OriginSource { get; set; } = "Local";

    public void UnlockStoryLevel(int levelNumber)
    {
        int clamped = Math.Clamp(levelNumber, 1, MaxStoryLevels);
        if (clamped <= HighestStoryLevelUnlocked)
            return;

        HighestStoryLevelUnlocked = clamped;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RecordLastPlayedLevel(int levelNumber)
    {
        LastPlayedStoryLevel = Math.Clamp(levelNumber, 1, HighestStoryLevelUnlocked);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void MarkStoryCompleted()
    {
        HighestStoryLevelUnlocked = MaxStoryLevels;
        StoryCompleted = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Rename(string sanitizedName)
    {
        if (string.IsNullOrWhiteSpace(sanitizedName) || sanitizedName.Length > MaxNameLength)
            throw new DomainValidationException($"Profile name must be 1..{MaxNameLength} characters.");

        Name = sanitizedName;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
