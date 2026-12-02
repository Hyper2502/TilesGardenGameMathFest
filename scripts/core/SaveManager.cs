#nullable enable

using Godot;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using TilesGarden.Application.Interfaces;
using TilesGarden.Application.Services;
using TilesGarden.Domain.Entities;
using TilesGarden.Infrastructure.ErrorHandling;
using TilesGarden.Infrastructure.Persistence;

/// <summary>Datos persistentes de un perfil de jugador en modo Historia y Modo Infinito.</summary>
public sealed class PlayerProfileData
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "Jugador 1";
	public int HighestStoryLevelUnlocked { get; set; } = 1;
	public int LastPlayedStoryLevel { get; set; } = 1;
	public bool StoryCompleted { get; set; } = false;
	public int BestEndlessStreak { get; set; } = 0;
	public int BestEndlessLevel { get; set; } = 1;
	public int TotalEndlessSolved { get; set; } = 0;
	public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
	public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
	public string CreatedByExternalId { get; set; } = "";
	public string CreatedByExternalName { get; set; } = "";
	public string OriginSource { get; set; } = "Local";
}

/// <summary>Entrada del Salón de la Fama Arcade de Modo Infinito ("Noche de Cosecha").</summary>
public sealed class ArcadeRecordEntry
{
	public string ProfileId { get; set; } = "";
	public string PlayerName { get; set; } = "Jugador";
	public int Streak { get; set; } = 0;
	public int MaxLevel { get; set; } = 1;
	public DateTime AchievedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Estructura raíz serializada para respaldo Web (SEC-01: sin LocalAdminHashOverride).</summary>
public sealed class SaveGameData
{
	public int SchemaVersion { get; set; } = 2;
	public string ActiveProfileId { get; set; } = "default_p1";
	public bool LockProfileCreation { get; set; } = false;
	public bool SingleStudentProfileMode { get; set; } = false;
	public List<PlayerProfileData> Profiles { get; set; } = new();
	public List<ArcadeRecordEntry> Leaderboard { get; set; } = new();
}

/// <summary>
/// Fachada Godot para persistencia respaldada por EF Core 8 + SQLite (LINQ parametrizado) en escritorio,
/// con manejo sanitizado de errores (IGlobalExceptionHandler) y respaldo Web single-threaded.
/// </summary>
public static class SaveManager
{
	private const int MaxLeaderboardEntries = 10;
	private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
	private static readonly IGlobalExceptionHandler ExceptionHandler = new GlobalExceptionHandler(msg => GD.PushWarning(msg));
	private static readonly Dictionary<string, PlayerProfileData> ProfilesById = new(StringComparer.OrdinalIgnoreCase);

	private static SaveGameData _data = CreateDefaultSaveData();
	private static bool _loaded;

	public static IExternalIdentityProvider IdentityProvider { get; set; } = new LocalIdentityProvider();
	public static IProfileStorageService StorageService { get; set; } = new GodotUserFileStorageService();
	public static event Action? StateChanged;

	public static bool LockProfileCreation { get { EnsureLoaded(); return _data.LockProfileCreation; } }
	public static bool SingleStudentProfileMode { get { EnsureLoaded(); return _data.SingleStudentProfileMode; } }
	public static PlayerProfileData ActiveProfile { get { EnsureLoaded(); return FindProfileById(_data.ActiveProfileId) ?? _data.Profiles[0]; } }
	public static IReadOnlyList<PlayerProfileData> Profiles { get { EnsureLoaded(); return _data.Profiles; } }
	public static IReadOnlyList<ArcadeRecordEntry> Leaderboard { get { EnsureLoaded(); return _data.Leaderboard; } }
	public static ArcadeRecordEntry? TopGlobalRecord { get { EnsureLoaded(); return _data.Leaderboard.Count > 0 ? _data.Leaderboard[0] : null; } }

	public static void EnsureLoaded()
	{
		if (!_loaded) LoadFromStorage();
	}

	public static void ReloadFromDisk()
	{
		LoadFromStorage();
		StateChanged?.Invoke();
	}

	public static string SanitizeProfileName(string rawName) =>
		ProfileNameSanitizer.Sanitize(rawName);

	public static void SaveNow()
	{
		EnsureLoaded();
		try
		{
			if (!OS.HasFeature("web")) PersistSnapshotToSqlite();
			else StorageService.SaveRawJson(JsonSerializer.Serialize(_data, JsonOptions));
		}
		catch (Exception ex)
		{
			var safe = ExceptionHandler.Handle(ex, "SaveManager.SaveNow");
			GD.PushWarning($"SaveManager [{safe.CorrelationId}]: {safe.PublicMessage}");
		}
	}

	public static bool CanStudentCreateProfile(out string reason)
	{
		EnsureLoaded();
		if (_data.LockProfileCreation) { reason = "El profesor ha bloqueado la creación de nuevos perfiles."; return false; }

		ExternalUserIdentity id = IdentityProvider.GetCurrentIdentity();
		if (id.IsAuthenticated && !string.IsNullOrWhiteSpace(id.ExternalId) &&
			CountProfilesByExternalId(id.ExternalId) >= 1 && !(_data.Profiles.Count == 1 && IsVirginDefaultProfile(_data.Profiles[0])))
		{
			reason = "Ya existe un perfil vinculado a tu sesión de Blackboard.";
			return false;
		}

		if (_data.SingleStudentProfileMode && (_data.Profiles.Count > 1 || !IsVirginDefaultProfile(_data.Profiles[0])))
		{
			reason = "Modo individual activo: solo se permite 1 perfil en este navegador.";
			return false;
		}

		reason = "";
		return true;
	}

	public static int CountProfilesByExternalId(string externalId)
	{
		EnsureLoaded();
		return string.IsNullOrWhiteSpace(externalId)
			? 0
			: _data.Profiles.Count(p => string.Equals(p.CreatedByExternalId, externalId, StringComparison.OrdinalIgnoreCase));
	}

	public static bool TryCreateProfile(string rawName, out PlayerProfileData? created, out string error, bool isAdminOverride = false)
	{
		EnsureLoaded();
		created = null;
		if (!isAdminOverride && !CanStudentCreateProfile(out string policyError)) { error = policyError; return false; }

		string cleanName = SanitizeProfileName(rawName);
		if (string.IsNullOrEmpty(cleanName)) { error = "Escribe un nombre de jugador (1 a 16 caracteres)."; return false; }

		bool replaceVirgin = !isAdminOverride && _data.SingleStudentProfileMode &&
			_data.Profiles.Count == 1 && IsVirginDefaultProfile(_data.Profiles[0]);

		if (_data.Profiles.Any(p => !(replaceVirgin && ReferenceEquals(p, _data.Profiles[0])) &&
			string.Equals(p.Name, cleanName, StringComparison.OrdinalIgnoreCase)))
		{
			error = $"Ya existe el jugador \"{cleanName}\".";
			return false;
		}

		created = ApplyCreateProfile(cleanName, isAdminOverride, replaceVirgin);
		error = "";
		SaveNow();
		StateChanged?.Invoke();
		return true;
	}

	public static bool SelectProfile(string profileId)
	{
		EnsureLoaded();
		PlayerProfileData? found = FindProfileById(profileId);
		if (found is null) return false;
		_data.ActiveProfileId = found.Id;
		SaveNow();
		StateChanged?.Invoke();
		return true;
	}

	public static void SetLockProfileCreation(bool locked)
	{
		EnsureLoaded();
		if (_data.LockProfileCreation == locked) return;
		_data.LockProfileCreation = locked;
		SaveNow();
		StateChanged?.Invoke();
	}

	public static void SetSingleStudentProfileMode(bool singleMode)
	{
		EnsureLoaded();
		if (_data.SingleStudentProfileMode == singleMode) return;
		_data.SingleStudentProfileMode = singleMode;
		SaveNow();
		StateChanged?.Invoke();
	}

	public static bool TryDeleteProfile(string profileId, out string deletedName, out bool switchedActive, out string error)
	{
		EnsureLoaded();
		deletedName = "";
		switchedActive = false;
		if (_data.Profiles.Count <= 1) { error = "Debe existir al menos un perfil de jugador."; return false; }

		PlayerProfileData? target = FindProfileById(profileId);
		if (target is null) { error = "No se encontró el perfil seleccionado."; return false; }

		deletedName = target.Name;
		_data.Profiles.Remove(target);
		ProfilesById.Remove(target.Id);
		_data.Leaderboard.RemoveAll(e => string.Equals(e.ProfileId, target.Id, StringComparison.OrdinalIgnoreCase));
		if (string.Equals(_data.ActiveProfileId, target.Id, StringComparison.OrdinalIgnoreCase))
		{
			_data.ActiveProfileId = _data.Profiles[0].Id;
			switchedActive = true;
		}
		error = "";
		SaveNow();
		StateChanged?.Invoke();
		return true;
	}

	public static void RecordLastStoryLevel(int levelNumber)
	{
		EnsureLoaded();
		PlayerProfileData active = ActiveProfile;
		int clamped = Mathf.Clamp(levelNumber, 1, Mathf.Clamp(active.HighestStoryLevelUnlocked, 1, GameManager.TotalStoryLevels));
		if (active.LastPlayedStoryLevel == clamped) return;
		active.LastPlayedStoryLevel = clamped;
		active.UpdatedAtUtc = DateTime.UtcNow;
		SaveNow();
		StateChanged?.Invoke();
	}

	public static void RecordStoryUnlock(int unlockedLevel)
	{
		EnsureLoaded();
		PlayerProfileData active = ActiveProfile;
		int clamped = Mathf.Clamp(unlockedLevel, 1, GameManager.TotalStoryLevels);
		if (clamped <= active.HighestStoryLevelUnlocked) return;
		active.HighestStoryLevelUnlocked = clamped;
		active.UpdatedAtUtc = DateTime.UtcNow;
		SaveNow();
		StateChanged?.Invoke();
	}

	public static void RecordStoryCompletion()
	{
		EnsureLoaded();
		PlayerProfileData active = ActiveProfile;
		bool changed = !active.StoryCompleted || active.HighestStoryLevelUnlocked < GameManager.TotalStoryLevels;
		active.HighestStoryLevelUnlocked = GameManager.TotalStoryLevels;
		active.StoryCompleted = true;
		if (!changed) return;
		active.UpdatedAtUtc = DateTime.UtcNow;
		SaveNow();
		StateChanged?.Invoke();
	}

	public static bool RecordEndlessSuccess(int currentStreak, int currentLevel)
	{
		EnsureLoaded();
		PlayerProfileData active = ActiveProfile;
		int prevTop = _data.Leaderboard.Count > 0 ? _data.Leaderboard[0].Streak : 0;
		active.TotalEndlessSolved++;
		if (currentStreak >= active.BestEndlessStreak)
		{
			active.BestEndlessStreak = currentStreak;
			active.BestEndlessLevel = Math.Max(active.BestEndlessLevel, currentLevel);
		}
		active.UpdatedAtUtc = DateTime.UtcNow;
		UpsertLeaderboard(active);
		SaveNow();
		StateChanged?.Invoke();
		return prevTop > 0 && currentStreak > prevTop;
	}

	public static void ConsolidateEndlessFailure(int lostStreak, int reachedLevel)
	{
		EnsureLoaded();
		PlayerProfileData active = ActiveProfile;
		if (lostStreak > active.BestEndlessStreak || (lostStreak == active.BestEndlessStreak && reachedLevel > active.BestEndlessLevel))
		{
			active.BestEndlessStreak = lostStreak;
			active.BestEndlessLevel = Math.Max(active.BestEndlessLevel, reachedLevel);
		}
		active.UpdatedAtUtc = DateTime.UtcNow;
		if (active.BestEndlessStreak > 0) UpsertLeaderboard(active);
		SaveNow();
		StateChanged?.Invoke();
	}

	public static void ResetActiveProfileStreak()
	{
		EnsureLoaded();
		PlayerProfileData active = ActiveProfile;
		active.BestEndlessStreak = 0;
		active.BestEndlessLevel = 1;
		active.TotalEndlessSolved = 0;
		active.UpdatedAtUtc = DateTime.UtcNow;
		_data.Leaderboard.RemoveAll(e => string.Equals(e.ProfileId, active.Id, StringComparison.OrdinalIgnoreCase));
		SaveNow();
		StateChanged?.Invoke();
	}

	public static void ResetLeaderboardOnly()
	{
		EnsureLoaded();
		_data.Leaderboard.Clear();
		foreach (PlayerProfileData p in _data.Profiles)
		{
			p.BestEndlessStreak = 0;
			p.BestEndlessLevel = 1;
			p.TotalEndlessSolved = 0;
			p.UpdatedAtUtc = DateTime.UtcNow;
		}
		SaveNow();
		StateChanged?.Invoke();
	}

	private static TilesGardenDbContext CreateSqliteDbContext()
	{
		string dbPath = ProjectSettings.GlobalizePath("user://tiles_garden.db");
		string? dir = System.IO.Path.GetDirectoryName(dbPath);
		if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
		var options = new DbContextOptionsBuilder<TilesGardenDbContext>().UseSqlite($"Data Source={dbPath}").Options;
		TilesGardenDbContext db = new(options);
		db.Database.EnsureCreated();
		return db;
	}

	private static void LoadFromStorage()
	{
		_loaded = true;
		try
		{
			if (!OS.HasFeature("web") && TryLoadFromSqlite(out SaveGameData sqliteData))
			{
				_data = sqliteData;
				RebuildProfileIndex();
				return;
			}
			string json = StorageService.LoadRawJson();
			if (!string.IsNullOrWhiteSpace(json) && JsonSerializer.Deserialize<SaveGameData>(json, JsonOptions) is SaveGameData parsed && parsed.Profiles.Count > 0)
			{
				_data = parsed;
				RebuildProfileIndex();
				return;
			}
		}
		catch (Exception ex)
		{
			var safe = ExceptionHandler.Handle(ex, "SaveManager.LoadFromStorage");
			GD.PushWarning($"SaveManager [{safe.CorrelationId}]: {safe.PublicMessage}");
		}

		_data = CreateDefaultSaveData();
		RebuildProfileIndex();
	}

	private static bool TryLoadFromSqlite(out SaveGameData loaded)
	{
		using TilesGardenDbContext db = CreateSqliteDbContext();
		SqliteProfileRepository repo = new(db);
		var profiles = repo.GetAllProfilesAsync().GetAwaiter().GetResult();
		if (profiles.Count == 0) { loaded = CreateDefaultSaveData(); return false; }

		ClassroomPolicy policy = repo.GetPolicyAsync().GetAwaiter().GetResult();
		var board = repo.GetTopLeaderboardAsync(MaxLeaderboardEntries).GetAwaiter().GetResult();
		loaded = new SaveGameData
		{
			ActiveProfileId = policy.ActiveProfileId,
			LockProfileCreation = policy.LockProfileCreation,
			SingleStudentProfileMode = policy.SingleStudentProfileMode,
			Profiles = profiles.Select(ToGodotProfile).ToList(),
			Leaderboard = board.Select(ToGodotRecord).ToList()
		};
		return true;
	}

	private static void PersistSnapshotToSqlite()
	{
		using TilesGardenDbContext db = CreateSqliteDbContext();
		SqliteProfileRepository repo = new(db);
		var existingIds = repo.GetAllProfilesAsync().GetAwaiter().GetResult().Select(p => p.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
		var currentIds = _data.Profiles.Select(p => p.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

		foreach (string removedId in existingIds.Except(currentIds, StringComparer.OrdinalIgnoreCase))
			repo.DeleteProfileAsync(removedId).GetAwaiter().GetResult();

		foreach (PlayerProfileData p in _data.Profiles)
		{
			PlayerProfile entity = ToDomainProfile(p);
			if (existingIds.Contains(p.Id)) repo.UpdateProfileAsync(entity).GetAwaiter().GetResult();
			else repo.AddProfileAsync(entity).GetAwaiter().GetResult();
		}

		repo.ClearLeaderboardAsync().GetAwaiter().GetResult();
		foreach (ArcadeRecordEntry rec in _data.Leaderboard)
			repo.UpsertArcadeRecordAsync(ToDomainRecord(rec)).GetAwaiter().GetResult();

		repo.SavePolicyAsync(new ClassroomPolicy
		{
			Id = 1,
			ActiveProfileId = _data.ActiveProfileId,
			LockProfileCreation = _data.LockProfileCreation,
			SingleStudentProfileMode = _data.SingleStudentProfileMode,
			UpdatedAtUtc = DateTime.UtcNow
		}).GetAwaiter().GetResult();
	}

	private static PlayerProfileData ApplyCreateProfile(string cleanName, bool isAdminOverride, bool replaceVirgin)
	{
		DateTime now = DateTime.UtcNow;
		ExternalUserIdentity id = IdentityProvider.GetCurrentIdentity();
		string origin = isAdminOverride ? (id.IsAuthenticated ? id.Source : "Profesor/Local") : (string.IsNullOrWhiteSpace(id.Source) ? "Local" : id.Source);
		string newId = $"p_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}_{Guid.NewGuid().ToString("N")[..4]}";

		PlayerProfileData profile = replaceVirgin ? _data.Profiles[0] : new PlayerProfileData();
		if (replaceVirgin) ProfilesById.Remove(profile.Id);
		else _data.Profiles.Add(profile);

		profile.Id = newId;
		profile.Name = cleanName;
		profile.CreatedAtUtc = now;
		profile.UpdatedAtUtc = now;
		profile.CreatedByExternalId = id.ExternalId ?? "";
		profile.CreatedByExternalName = id.DisplayName ?? "";
		profile.OriginSource = origin;
		ProfilesById[profile.Id] = profile;
		_data.ActiveProfileId = profile.Id;
		return profile;
	}

	private static void RebuildProfileIndex()
	{
		ProfilesById.Clear();
		foreach (PlayerProfileData p in _data.Profiles) ProfilesById[p.Id] = p;
	}

	private static PlayerProfileData? FindProfileById(string? id) =>
		string.IsNullOrWhiteSpace(id) ? null : (ProfilesById.TryGetValue(id, out PlayerProfileData? f) ? f : null);

	private static SaveGameData CreateDefaultSaveData()
	{
		DateTime now = DateTime.UtcNow;
		PlayerProfileData def = new() { Id = "default_p1", Name = "Jugador 1", CreatedAtUtc = now, UpdatedAtUtc = now };
		return new SaveGameData { ActiveProfileId = def.Id, Profiles = new List<PlayerProfileData> { def } };
	}

	private static bool IsVirginDefaultProfile(PlayerProfileData p) =>
		string.Equals(p.Id, "default_p1", StringComparison.OrdinalIgnoreCase) &&
		p.HighestStoryLevelUnlocked <= 1 && !p.StoryCompleted && p.TotalEndlessSolved == 0 && p.BestEndlessStreak == 0;

	private static void UpsertLeaderboard(PlayerProfileData profile)
	{
		if (profile.BestEndlessStreak <= 0) return;
		ArcadeRecordEntry? existing = _data.Leaderboard.FirstOrDefault(e => string.Equals(e.ProfileId, profile.Id, StringComparison.OrdinalIgnoreCase));
		if (existing is null)
			_data.Leaderboard.Add(new ArcadeRecordEntry { ProfileId = profile.Id, PlayerName = profile.Name, Streak = profile.BestEndlessStreak, MaxLevel = Math.Max(1, profile.BestEndlessLevel), AchievedAtUtc = DateTime.UtcNow });
		else if (profile.BestEndlessStreak > existing.Streak || (profile.BestEndlessStreak == existing.Streak && profile.BestEndlessLevel > existing.MaxLevel))
		{
			existing.PlayerName = profile.Name;
			existing.Streak = profile.BestEndlessStreak;
			existing.MaxLevel = Math.Max(1, profile.BestEndlessLevel);
			existing.AchievedAtUtc = DateTime.UtcNow;
		}
		_data.Leaderboard.Sort((a, b) => b.Streak != a.Streak ? b.Streak.CompareTo(a.Streak) : (b.MaxLevel != a.MaxLevel ? b.MaxLevel.CompareTo(a.MaxLevel) : a.AchievedAtUtc.CompareTo(b.AchievedAtUtc)));
		if (_data.Leaderboard.Count > MaxLeaderboardEntries) _data.Leaderboard.RemoveRange(MaxLeaderboardEntries, _data.Leaderboard.Count - MaxLeaderboardEntries);
	}

	private static PlayerProfileData ToGodotProfile(PlayerProfile p) => new()
	{
		Id = p.Id, Name = p.Name, HighestStoryLevelUnlocked = p.HighestStoryLevelUnlocked,
		LastPlayedStoryLevel = p.LastPlayedStoryLevel, StoryCompleted = p.StoryCompleted,
		BestEndlessStreak = p.BestEndlessStreak, BestEndlessLevel = p.BestEndlessLevel,
		TotalEndlessSolved = p.TotalEndlessSolved, CreatedAtUtc = p.CreatedAtUtc,
		UpdatedAtUtc = p.UpdatedAtUtc, CreatedByExternalId = p.CreatedByExternalId,
		CreatedByExternalName = p.CreatedByExternalName, OriginSource = p.OriginSource
	};

	private static PlayerProfile ToDomainProfile(PlayerProfileData p) => new()
	{
		Id = p.Id, Name = p.Name, HighestStoryLevelUnlocked = p.HighestStoryLevelUnlocked,
		LastPlayedStoryLevel = p.LastPlayedStoryLevel, StoryCompleted = p.StoryCompleted,
		BestEndlessStreak = p.BestEndlessStreak, BestEndlessLevel = p.BestEndlessLevel,
		TotalEndlessSolved = p.TotalEndlessSolved, CreatedAtUtc = p.CreatedAtUtc,
		UpdatedAtUtc = p.UpdatedAtUtc, CreatedByExternalId = p.CreatedByExternalId,
		CreatedByExternalName = p.CreatedByExternalName, OriginSource = p.OriginSource
	};

	private static ArcadeRecordEntry ToGodotRecord(ArcadeRecord r) => new()
	{
		ProfileId = r.ProfileId, PlayerName = r.PlayerName, Streak = r.Streak,
		MaxLevel = r.MaxLevel, AchievedAtUtc = r.AchievedAtUtc
	};

	private static ArcadeRecord ToDomainRecord(ArcadeRecordEntry r) => new()
	{
		ProfileId = r.ProfileId, PlayerName = r.PlayerName, Streak = r.Streak,
		MaxLevel = r.MaxLevel, AchievedAtUtc = r.AchievedAtUtc
	};
}
