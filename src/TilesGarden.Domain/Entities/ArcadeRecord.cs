#nullable enable

using System;

namespace TilesGarden.Domain.Entities;

/// <summary>Persistent leaderboard record for Endless Mode ("Noche de Cosecha").</summary>
public sealed class ArcadeRecord
{
    public int Id { get; set; }
    public string ProfileId { get; set; } = string.Empty;
    public string PlayerName { get; set; } = "Jugador";
    public int Streak { get; set; }
    public int MaxLevel { get; set; } = 1;
    public DateTime AchievedAtUtc { get; set; } = DateTime.UtcNow;
}
