#nullable enable

using Godot;
using System;
using System.Collections.Generic;
using TilesGarden.Application.DTOs;
using TilesGarden.Application.Interfaces;
using TilesGarden.Application.Services;
using TilesGarden.Application.Strategies;
using TilesGarden.Domain.Entities;
using TilesGarden.Domain.Enums;
using TilesGarden.Infrastructure.Security;

/// <summary>Modos de juego disponibles en TilesGarden Game.</summary>
public enum GameMode
{
	Story,
	Endless
}

/// <summary>
/// Fachada de sesión para Godot delegando generación de niveles a GoF ILevelGenerationStrategy
/// y autenticación docente a IAdminAuthService (BCrypt + bloqueo anti fuerza bruta).
/// </summary>
public static class GameManager
{
	public const int TotalStoryLevels = 50;
	public const int TotalBiomes = 6;
	public const string MainMenuScenePath = "res://scenes/MainMenu.tscn";
	public const string MainGameScenePath = "res://scenes/Main.tscn";
	public const string LevelSelectScenePath = "res://scenes/LevelSelectMap.tscn";

	private static readonly ILevelGenerationStrategy StoryStrategy = new StoryLevelGenerationStrategy();
	private static readonly ILevelGenerationStrategy EndlessStrategy = new EndlessLevelGenerationStrategy();
	private static readonly LevelStrategyResolver StrategyResolver = new(new[] { StoryStrategy, EndlessStrategy });
	private static readonly IAdminAuthService AdminAuth = new AdminAuthService(new BCryptPasswordHasher());

	public static GameMode CurrentMode { get; private set; } = GameMode.Story;
	public static int CurrentLevelNumber { get; private set; } = 1;
	public static int EndlessStreak { get; private set; } = 0;
	public static int BestEndlessStreak => SaveManager.ActiveProfile.BestEndlessStreak;
	public static int HighestStoryLevelUnlocked => SaveManager.ActiveProfile.HighestStoryLevelUnlocked;
	public static int LastPlayedStoryLevel => SaveManager.ActiveProfile.LastPlayedStoryLevel;
	public static bool IsStoryCompleted => SaveManager.ActiveProfile.StoryCompleted;
	public static string ActivePlayerName => SaveManager.ActiveProfile.Name;
	public static ArcadeRecordEntry? GlobalTopRecord => SaveManager.TopGlobalRecord;
	public static bool LastHarvestSetSupremeRecord { get; private set; } = false;
	public static AlgebraLevel CurrentLevel { get; private set; } = new(1, 1, 1);

	public static bool IsAdminMode => AdminAuth.IsAuthenticated;
	private static int _adminPreviewStoryLevel = 1;
	public static event Action? AdminModeChanged;

	public static bool IsLevelUnlocked(int levelNumber) =>
		IsAdminMode || (levelNumber >= 1 && levelNumber <= HighestStoryLevelUnlocked);

	public static int PreferredMapSelectedLevel => IsAdminMode
		? Mathf.Clamp(_adminPreviewStoryLevel, 1, TotalStoryLevels)
		: Mathf.Clamp(LastPlayedStoryLevel, 1, HighestStoryLevelUnlocked);

	public static AuthResult TryAuthenticateAdminWithResult(string candidatePassword)
	{
		bool wasAdmin = AdminAuth.IsAuthenticated;
		AuthResult result = AdminAuth.Authenticate(candidatePassword);
		if (result.Succeeded && !wasAdmin)
		{
			_adminPreviewStoryLevel = Mathf.Clamp(CurrentLevelNumber, 1, TotalStoryLevels);
			AdminModeChanged?.Invoke();
		}
		return result;
	}

	public static bool TryAuthenticateAdmin(string candidatePassword) =>
		TryAuthenticateAdminWithResult(candidatePassword).Succeeded;

	public static void LogoutAdmin()
	{
		if (!AdminAuth.IsAuthenticated)
			return;

		AdminAuth.Logout();
		CurrentLevelNumber = Mathf.Clamp(CurrentLevelNumber, 1, HighestStoryLevelUnlocked);
		AdminModeChanged?.Invoke();
	}

	private static readonly (int StartLevel, int EndLevel)[] BiomeLevelRanges =
	{
		(1, 8), (9, 16), (17, 24), (25, 32), (33, 40), (41, 50)
	};

	private static readonly string[] BiomeNames =
	{
		"Pradera Primaveral",
		"Jardín de Sakura",
		"Cañón del Ámbar",
		"Gruta Bioluminiscente",
		"Glaciar Invernal",
		"Santuario Celestial"
	};

	private static readonly Dictionary<int, DialogueLine[]> StoryDialogues = new()
	{
		[1] = new DialogueLine[]
		{
			new("kiwi", "happy", "¡Bienvenido a la huerta! En [color=#2E5A27][b]Pradera Primaveral[/b][/color] sembraremos nuestros primeros cultivos positivos."),
			new("kiwi", "cheer", "Acopla [color=#D99B26][b]+x[/b][/color] a [color=#5B9E7D][b]+x²[/b][/color] y gira los cuadritos [b]±1[/b] con [b][R][/b] o doble clic para que coincida su signo al tocar cada barra."),
			new("kiwi", "thinking", "El borde que toca una barra usa [color=#28B835][b]+ verde[/b][/color] o [color=#2B6EA3][b]- azul[/b][/color]. Entre cuadritos iguales la unión es neutra.")
		},
		[9] = new DialogueLine[]
		{
			new("zarigueya", "smug", "¡Bienvenido al [color=#B84A6E][b]Jardín de Sakura[/b][/color]! Entre los cerezos en flor brotan surcos negativos ([color=#804670][b]-x[/b][/color])."),
			new("kiwi", "thinking", "Frente a cada [b]-x[/b], gira [color=#28B835][b]+1[/b][/color] para usar su borde [color=#2B6EA3][b]azul (-)[/b][/color], ya que [b](-)(-) = +[/b]. Entre [b]+1[/b] iguales la unión es neutra."),
			new("kiwi", "happy", "Si necesitas girar varios cuadritos a la vez, selecciónalos arrastrando en vacío: rotarán sobre su propio eje.")
		},
		[17] = new DialogueLine[]
		{
			new("zarigueya", "smug", "Has llegado al [color=#C96436][b]Cañón del Ámbar[/b][/color]. Aquí las unidades son negativas ([color=#C25953][b]-1[/b][/color]) y faltarán barras para cerrar el rectángulo."),
			new("zarigueya", "pleased", "Usa mi [color=#804670][b]Puesto de Trueque[/b][/color] a la derecha: pide un [color=#28B835][b]Par Nulo (+x y -x)[/b][/color] para sumar cero sin alterar la ecuación."),
			new("kiwi", "cheer", "¡Trato hecho! Giraremos los cuadritos [color=#C25953][b]-1[/b][/color] para alinear sus bordes [color=#28B835][b]verde[/b][/color] y [color=#2B6EA3][b]azul[/b][/color] con cada barra.")
		},
		[25] = new DialogueLine[]
		{
			new("kiwi", "thinking", "¡Qué mística se siente la [color=#1FA39B][b]Gruta Bioluminiscente[/b][/color]! En expresiones como [b]x² - 1[/b] o [b]x² - 9[/b], el término [b]x[/b] se cancela por completo."),
			new("zarigueya", "smug", "Equilibra los pares [color=#28B835][b](+x y -x)[/b][/color] y vigila los trinomios con [b]b = ±1[/b]. Aquí el signo negativo se marca en rojo.")
		},
		[33] = new DialogueLine[]
		{
			new("kiwi", "cheer", "¡Abrígate bien en el [color=#3B82A6][b]Glaciar Invernal[/b][/color]! Ahora trabajaremos con múltiples bloques [color=#5B9E7D][b]x²[/b][/color] ([b]2x²[/b] y [b]3x²[/b])."),
			new("zarigueya", "pleased", "Agrupa primero todas las baldosas [color=#5B9E7D][b]+x²[/b][/color] formando un rectángulo compacto en una esquina y rodea todo su ancho y alto con barras [b]x[/b].")
		},
		[41] = new DialogueLine[]
		{
			new("kiwi", "cheer", "¡Alcanzamos las nubes del [color=#C98E1D][b]Santuario Celestial[/b][/color]! Diez pruebas maestras nos esperan en lo alto del Monte Olimpo."),
			new("zarigueya", "smug", "Aquí [b]4x²[/b] no siempre es [b]2×2[/b]: a veces exige alinearse en fila [b]4×1[/b], y los gigantes [b]6x²[/b] y [b]9x²[/b] pondrán a prueba toda tu astucia.")
		}
	};

	public static readonly DialogueLine[] NotebookTutorialLines =
	{
		new("kiwi", "happy", "[color=#8D5B35][b]1. Objetivo:[/b][/color] Arrastra todas las piezas en la cuadrícula hasta formar un [b]único rectángulo cerrado[/b] sin huecos."),
		new("kiwi", "thinking", "[color=#8D5B35][b]2. Bordes con signo:[/b][/color] Cuando un cuadrito [b]±1[/b] toca una barra [b]±x[/b], ambos bordes deben coincidir ([color=#28B835][b]+ verde[/b][/color], y [color=#2B6EA3][b]- azul[/b][/color] o [color=#B02420][b]rojo[/b][/color] según la estación)."),
		new("kiwi", "thinking", "[color=#8D5B35][b]3. Bordes neutros:[/b][/color] Al juntar dos cuadritos [b]±1[/b] del mismo signo, su unión interna es neutra y no te obliga a rotar cada uno."),
		new("kiwi", "cheer", "[color=#8D5B35][b]4. Rotación:[/b][/color] Haz [b]doble clic[/b], pulsa [b][R][/b] o usa [b]Rotar[/b]. Si seleccionas varios cuadritos [b]±1[/b], rotan sobre su propio eje sin moverse."),
		new("zarigueya", "smug", "[color=#804670][b]5. Par Nulo:[/b][/color] Si hay unidades negativas ([color=#C25953][b]-1[/b][/color]), pide un [color=#28B835][b]Par Nulo (+x / -x)[/b][/color] a la derecha para completar los lados."),
		new("kiwi", "cheer", "[color=#5B9E7D][b]6. Varios bloques x²:[/b][/color] Si hay varios [color=#5B9E7D][b]+x²[/b][/color], júntalos primero en una esquina formando un bloque compacto antes de rodearlos.")
	};

	public static void StartStoryMode(int startLevel = 1)
	{
		CurrentMode = GameMode.Story;
		int maxAllowed = IsAdminMode ? TotalStoryLevels : HighestStoryLevelUnlocked;
		CurrentLevelNumber = Mathf.Clamp(startLevel, 1, maxAllowed);
		LastHarvestSetSupremeRecord = false;
		if (IsAdminMode) _adminPreviewStoryLevel = CurrentLevelNumber;
		else SaveManager.RecordLastStoryLevel(CurrentLevelNumber);
	}

	public static void JumpToLevel(int targetLevel)
	{
		if (CurrentMode == GameMode.Story)
		{
			int maxAllowed = IsAdminMode ? TotalStoryLevels : HighestStoryLevelUnlocked;
			CurrentLevelNumber = Mathf.Clamp(targetLevel, 1, maxAllowed);
			if (IsAdminMode) _adminPreviewStoryLevel = CurrentLevelNumber;
			else SaveManager.RecordLastStoryLevel(CurrentLevelNumber);
		}
		else
		{
			CurrentLevelNumber = Math.Max(1, targetLevel);
		}
		LastHarvestSetSupremeRecord = false;
	}

	public static void StartEndlessMode()
	{
		CurrentMode = GameMode.Endless;
		CurrentLevelNumber = 1;
		EndlessStreak = 0;
		LastHarvestSetSupremeRecord = false;
	}

	public static int GetBiomeIndex(int levelNumber) =>
		Math.Min(TotalBiomes - 1, (Mathf.Clamp(levelNumber, 1, TotalStoryLevels) - 1) >> 3);

	public static (int StartLevel, int EndLevel) GetBiomeLevelRange(int biomeIndex) =>
		BiomeLevelRanges[Mathf.Clamp(biomeIndex, 0, BiomeLevelRanges.Length - 1)];

	public static int GetBiomeStartLevel(int biomeIndex) => GetBiomeLevelRange(biomeIndex).StartLevel;

	public static string GetBiomeName(int levelNumber) =>
		CurrentMode == GameMode.Endless ? "Noche de Cosecha" : BiomeNames[GetBiomeIndex(levelNumber)];

	public static string GetStoryBiomeName(int levelNumber) =>
		BiomeNames[GetBiomeIndex(levelNumber)];

	public static AlgebraLevel GetStoryLevelDefinition(int levelNumber) =>
		ToGodotLevel(StoryStrategy.GenerateLevel(levelNumber));

	public static string FormatPolynomialExpression(AlgebraLevel? level) =>
		PolynomialFormatter.FormatExpanded(ToDomainLevel(level));

	public static string FormatFactoredExpression(AlgebraLevel? level) =>
		PolynomialFormatter.FormatFactored(ToDomainLevel(level));

	public static AlgebraLevel CreateCurrentLevel()
	{
		DomainGameMode mode = CurrentMode == GameMode.Story ? DomainGameMode.Story : DomainGameMode.Endless;
		AlgebraLevelModel model = StrategyResolver.Resolve(mode).GenerateLevel(CurrentLevelNumber, ToDomainLevel(CurrentLevel));
		CurrentLevel = ToGodotLevel(model);
		return CurrentLevel;
	}

	public static void RecordHarvestSuccess()
	{
		if (CurrentMode == GameMode.Endless)
		{
			EndlessStreak++;
			LastHarvestSetSupremeRecord = SaveManager.RecordEndlessSuccess(EndlessStreak, CurrentLevelNumber);
			return;
		}

		LastHarvestSetSupremeRecord = false;
		if (IsAdminMode) return;
		if (CurrentLevelNumber < TotalStoryLevels) SaveManager.RecordStoryUnlock(CurrentLevelNumber + 1);
		else SaveManager.RecordStoryCompletion();
	}

	public static int RecordEndlessFailure()
	{
		int lostStreak = EndlessStreak;
		int reachedLevel = CurrentLevelNumber;
		EndlessStreak = 0;
		CurrentLevelNumber = 1;
		LastHarvestSetSupremeRecord = false;
		SaveManager.ConsolidateEndlessFailure(lostStreak, reachedLevel);
		return lostStreak;
	}

	public static void OnActiveProfileSwitched()
	{
		EndlessStreak = 0;
		LastHarvestSetSupremeRecord = false;
		if (CurrentMode == GameMode.Story)
			CurrentLevelNumber = Mathf.Clamp(SaveManager.ActiveProfile.LastPlayedStoryLevel, 1, SaveManager.ActiveProfile.HighestStoryLevelUnlocked);
	}

	public static void ResetActiveEndlessStreak()
	{
		EndlessStreak = 0;
		LastHarvestSetSupremeRecord = false;
		SaveManager.ResetActiveProfileStreak();
	}

	public static bool AdvanceLevel()
	{
		LastHarvestSetSupremeRecord = false;
		if (CurrentMode == GameMode.Endless) { CurrentLevelNumber++; return true; }
		if (CurrentLevelNumber >= TotalStoryLevels) return false;

		int nextLevel = CurrentLevelNumber + 1;
		if (!IsAdminMode && nextLevel > HighestStoryLevelUnlocked) return false;

		CurrentLevelNumber = nextLevel;
		if (IsAdminMode) _adminPreviewStoryLevel = CurrentLevelNumber;
		else SaveManager.RecordLastStoryLevel(CurrentLevelNumber);
		return true;
	}

	public static bool TryGetStoryDialogue(int levelNumber, out DialogueLine[] lines)
	{
		if (CurrentMode == GameMode.Story && StoryDialogues.TryGetValue(levelNumber, out DialogueLine[]? found))
		{
			lines = found;
			return true;
		}
		lines = Array.Empty<DialogueLine>();
		return false;
	}

	private static AlgebraLevel ToGodotLevel(AlgebraLevelModel m) =>
		new(m.LevelNumber, m.Alpha, m.Beta, m.FactorA, m.FactorB);

	private static AlgebraLevelModel? ToDomainLevel(AlgebraLevel? l) =>
		l is null ? null : new AlgebraLevelModel(l.LevelNumber, l.Alpha, l.Beta, l.FactorA, l.FactorB);
}
