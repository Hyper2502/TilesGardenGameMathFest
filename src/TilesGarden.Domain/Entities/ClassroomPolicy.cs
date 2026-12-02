#nullable enable

using System;

namespace TilesGarden.Domain.Entities;

/// <summary>
/// Singleton classroom configuration persisted via EF Core.
/// Admin password hashes are strictly excluded from user-editable policies (SEC-01).
/// </summary>
public sealed class ClassroomPolicy
{
    public int Id { get; set; } = 1;
    public string ActiveProfileId { get; set; } = "default_p1";
    public bool LockProfileCreation { get; set; }
    public bool SingleStudentProfileMode { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
