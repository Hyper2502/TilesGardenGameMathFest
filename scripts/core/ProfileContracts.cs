using Godot;
using System;
using System.Collections.Generic;

/// <summary>Identidad externa autenticada (vacía en sesión local; provista por SCORM en Blackboard en el futuro).</summary>
public readonly record struct ExternalUserIdentity(
	bool IsAuthenticated,
	string ExternalId,
	string DisplayName,
	string Source);

/// <summary>Contrato desacoplado para resolver identidad externa del estudiante (local hoy, Blackboard SCORM mañana).</summary>
public interface IExternalIdentityProvider
{
	ExternalUserIdentity GetCurrentIdentity();
}

/// <summary>Implementación por defecto para ejecución local o CDN estático sin puente LMS externo.</summary>
public sealed class LocalIdentityProvider : IExternalIdentityProvider
{
	public ExternalUserIdentity GetCurrentIdentity() => new(false, "", "", "Local");
}

/// <summary>Contrato de almacenamiento serializado de perfiles (Godot.FileAccess hoy, nube/BD remota mañana).</summary>
public interface IProfileStorageService
{
	string LoadRawJson();
	bool SaveRawJson(string json);
}

/// <summary>
/// Persistencia 100% single-threaded sobre <c>Godot.FileAccess</c> en <c>user://tiles_garden_save.json</c>.
/// En escritorio realiza reemplazo seguro por temporal y migra guardados previos; en navegador Web escribe directo a IndexedDB.
/// </summary>
public sealed class GodotUserFileStorageService : IProfileStorageService
{
	private const string SaveResPath = "user://tiles_garden_save.json";
	private const string TempSaveResPath = "user://tiles_garden_save.tmp";

	public string LoadRawJson()
	{
		bool isWeb = OS.HasFeature("web");
		if (!isWeb && !FileAccess.FileExists(SaveResPath))
			TryMigrateLegacyDesktopSave();

		if (!FileAccess.FileExists(SaveResPath))
			return "";

		using FileAccess file = FileAccess.Open(SaveResPath, FileAccess.ModeFlags.Read);
		if (file == null)
		{
			GD.PushWarning($"GodotUserFileStorageService: No se pudo abrir '{SaveResPath}' ({FileAccess.GetOpenError()}).");
			return "";
		}

		return file.GetAsText() ?? "";
	}

	public bool SaveRawJson(string json)
	{
		if (string.IsNullOrEmpty(json))
			return false;

		bool isWeb = OS.HasFeature("web");
		if (!isWeb)
		{
			EnsureDesktopUserDirectoryExists();
			using (FileAccess tmpFile = FileAccess.Open(TempSaveResPath, FileAccess.ModeFlags.Write))
			{
				if (tmpFile != null)
				{
					tmpFile.StoreString(json);
					tmpFile.Flush();
				}
			}

			if (FileAccess.FileExists(TempSaveResPath))
			{
				string globalTemp = ProjectSettings.GlobalizePath(TempSaveResPath);
				string globalFinal = ProjectSettings.GlobalizePath(SaveResPath);
				string globalBak = globalFinal + ".bak";
				bool movedOldToBak = false;

				if (FileAccess.FileExists(SaveResPath))
				{
					if (DirAccess.DirExistsAbsolute(globalBak.GetBaseDir()) && FileAccess.FileExists(globalBak))
						DirAccess.RemoveAbsolute(globalBak);
					movedOldToBak = DirAccess.RenameAbsolute(globalFinal, globalBak) == Error.Ok;
					if (!movedOldToBak)
						DirAccess.RemoveAbsolute(globalFinal);
				}

				Error moveErr = DirAccess.RenameAbsolute(globalTemp, globalFinal);
				if (moveErr == Error.Ok)
				{
					if (movedOldToBak && FileAccess.FileExists(globalBak))
						DirAccess.RemoveAbsolute(globalBak);
					return true;
				}

				if (movedOldToBak && FileAccess.FileExists(globalBak))
					DirAccess.RenameAbsolute(globalBak, globalFinal);
			}
		}

		using FileAccess directFile = FileAccess.Open(SaveResPath, FileAccess.ModeFlags.Write);
		if (directFile == null)
		{
			GD.PushWarning($"GodotUserFileStorageService: No se pudo guardar en '{SaveResPath}' ({FileAccess.GetOpenError()}).");
			return false;
		}

		directFile.StoreString(json);
		directFile.Flush();
		return true;
	}

	private static void EnsureDesktopUserDirectoryExists()
	{
		string globalSavePath = ProjectSettings.GlobalizePath(SaveResPath);
		string dir = globalSavePath.GetBaseDir();
		if (!string.IsNullOrEmpty(dir) && !DirAccess.DirExistsAbsolute(dir))
			DirAccess.MakeDirRecursiveAbsolute(dir);
	}

	private static void TryMigrateLegacyDesktopSave()
	{
		try
		{
			string globalTarget = ProjectSettings.GlobalizePath(SaveResPath);
			string appDir = globalTarget.GetBaseDir();
			string userDataRoot = appDir.GetBaseDir();
			if (string.IsNullOrEmpty(userDataRoot))
				return;

			string legacyPath = userDataRoot.PathJoin("AlgebraTilesGardenGame").PathJoin("tiles_garden_save.json");
			if (legacyPath.Equals(globalTarget, StringComparison.OrdinalIgnoreCase) || !FileAccess.FileExists(legacyPath))
				return;

			using FileAccess src = FileAccess.Open(legacyPath, FileAccess.ModeFlags.Read);
			if (src == null)
				return;

			string legacyJson = src.GetAsText();
			if (string.IsNullOrWhiteSpace(legacyJson))
				return;

			EnsureDesktopUserDirectoryExists();
			using FileAccess dst = FileAccess.Open(SaveResPath, FileAccess.ModeFlags.Write);
			if (dst != null)
			{
				dst.StoreString(legacyJson);
				dst.Flush();
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning($"GodotUserFileStorageService: No se pudo migrar el guardado previo ({ex.Message}).");
		}
	}
}
