using Godot;
using System;
using System.Collections.Generic;

/// <summary>Modos de juego disponibles en TilesGarden Game.</summary>
public enum GameMode
{
	Story,
	Endless
}

/// <summary>
/// Gestor de estado de sesión, progresión de niveles y generador O(1) para
/// Modo Historia (30 niveles curados en 6 estaciones) y Modo Infinito ("Noche de Cosecha").
/// </summary>
public static class GameManager
{
	public const int TotalStoryLevels = 30;
	public const int LevelsPerBiome = 5;
	public const string MainMenuScenePath = "res://MainMenu.tscn";
	public const string MainGameScenePath = "res://Main.tscn";
	public const string LevelSelectScenePath = "res://LevelSelectMap.tscn";

	public static GameMode CurrentMode { get; private set; } = GameMode.Story;
	public static int CurrentLevelNumber { get; private set; } = 1;
	public static int EndlessStreak { get; private set; } = 0;
	public static int BestEndlessStreak { get; private set; } = 0;
	public static int HighestStoryLevelUnlocked { get; private set; } = 1;
	public static AlgebraLevel CurrentLevel { get; private set; } = new(1, 1, 1);

	// Tabla curada O(1) de 30 niveles (Alpha, Beta, FactorA, FactorB) para (Alpha*x + A)(Beta*x + B).
	private static readonly (int Alpha, int Beta, int A, int B)[] StoryCurriculum =
	{
		// Bioma 1: Primavera Florida (Positivos simples, a = 1)
		(1, 1, 1, 1), (1, 1, 2, 1), (1, 1, 2, 2), (1, 1, 3, 1), (1, 1, 3, 2),
		// Bioma 2: Verano Dorado (Positivos mayores, a = 1)
		(1, 1, 3, 3), (1, 1, 4, 1), (1, 1, 4, 2), (1, 1, 4, 3), (1, 1, 5, 2),
		// Bioma 3: Otoño Brumoso (Negativos dobles: (-a)(-b) = +ab, a = 1)
		(1, 1, -1, -1), (1, 1, -2, -1), (1, 1, -2, -2), (1, 1, -3, -1), (1, 1, -3, -2),
		// Bioma 4: La Madriguera del Bosque (Signos mixtos: requiere Par Nulo con Barnaby, a = 1)
		(1, 1, 2, -1), (1, 1, -2, 1), (1, 1, 3, -1), (1, 1, -3, 2), (1, 1, -4, 2),
		// Bioma 5: Helada Invernal (Diferencias de cuadrados x² - a² y simétricos, a = 1)
		(1, 1, 1, -1), (1, 1, 2, -2), (1, 1, 3, -2), (1, 1, 3, -3), (1, 1, -4, 1),
		// Bioma 6: El Festival de la Cosecha (Polinomios no mónicos ax² + bx + c con a > 1)
		(2, 1, 1, 1),  // Nivel 26: 2x² + 3x + 1 = (2x + 1)(x + 1)
		(2, 1, 1, 2),  // Nivel 27: 2x² + 5x + 2 = (2x + 1)(x + 2)
		(3, 1, 1, 1),  // Nivel 28: 3x² + 4x + 1 = (3x + 1)(x + 1)
		(2, 1, -1, 1), // Nivel 29: 2x² + x - 1  = (2x - 1)(x + 1) [Par Nulo + No Mónico]
		(2, 1, -1, 2)  // Nivel 30: 2x² + 3x - 2 = (2x - 1)(x + 2) [Graduación MathFest]
	};

	private static readonly string[] BiomeNames =
	{
		"Primavera Florida",
		"Verano Dorado",
		"Otoño Brumoso",
		"Madriguera del Bosque",
		"Helada Invernal",
		"Festival de la Cosecha"
	};

	private static readonly Dictionary<int, DialogueLine[]> StoryDialogues = new()
	{
		[1] = new DialogueLine[]
		{
			new("kiwi", "happy", "¡Bienvenido a la huerta! En [color=#2E5A27][b]Primavera Florida[/b][/color] sembraremos nuestros primeros cultivos positivos."),
			new("kiwi", "cheer", "Une los bordes del [b]mismo color[/b] ([color=#28B835][b]verde +[/b][/color] con [color=#28B835][b]verde +[/b][/color], [color=#D6453D][b]rojo -[/b][/color] con [color=#D6453D][b]rojo -[/b][/color]) hasta formar un rectángulo completo.")
		},
		[6] = new DialogueLine[]
		{
			new("kiwi", "happy", "¡Llegó el [color=#D99B26][b]Verano Dorado[/b][/color]! Las parcelas son más amplias, pero la regla de los bordes sigue intacta.")
		},
		[11] = new DialogueLine[]
		{
			new("zarigueya", "smug", "¡Vaya, vaya! En el [color=#C25953][b]Otoño Brumoso[/b][/color] aparecen los surcos negativos ([color=#804670][b]-x[/b][/color]). ¿Recuerdas la ley de signos?"),
			new("kiwi", "thinking", "Si ambos factores son negativos, sus bordes [color=#D6453D][b]rojos (-)[/b][/color] se acoplan con las unidades positivas ([color=#28B835][b]+1[/b][/color]) rotándolas con [b]doble clic[/b] o el icono circular.")
		},
		[16] = new DialogueLine[]
		{
			new("zarigueya", "smug", "Bienvenido a mi [color=#804670][b]Madriguera del Bosque[/b][/color]. Aquí las unidades son negativas ([color=#C25953][b]-1[/b][/color]) y tus piezas iniciales no bastan por sí solas."),
			new("zarigueya", "pleased", "Usa mi pestaña de [color=#804670][b]Trueque (>)[/b][/color] a la izquierda: pide un [color=#28B835][b]Par Nulo (+x y -x)[/b][/color] para sumar cero sin alterar el polinomio."),
			new("kiwi", "cheer", "¡Trato hecho, Barnaby! Con una barra [color=#D99B26][b]+x[/b][/color] y una [color=#804670][b]-x[/b][/color] conservaré el área total mientras completo el rectángulo.")
		},
		[21] = new DialogueLine[]
		{
			new("kiwi", "surprised", "¡Qué frío en la [color=#4A7B96][b]Helada Invernal[/b][/color]! En expresiones como [b]x² - 1[/b] no hay piezas x iniciales."),
			new("zarigueya", "smug", "Exacto, pequeña granjera. Pídeme pares [color=#28B835][b](+x y -x)[/b][/color] en la misma proporción para que se cancelen entre sí.")
		},
		[26] = new DialogueLine[]
		{
			new("kiwi", "cheer", "¡Llegamos al [color=#D97736][b]Festival de la Cosecha de MathFest[/b][/color]! Aquí cultivaremos polinomios de la forma [color=#5B9E7D][b]ax² + bx + c[/b][/color] con múltiples bloques [b]x²[/b]."),
			new("zarigueya", "pleased", "Une primero todas las baldosas [color=#5B9E7D][b]x²[/b][/color] formando un bloque rectangular en una esquina, y alinea las barras [color=#D99B26][b]x[/b][/color] a lo largo de todo su ancho y alto.")
		}
	};

	public static readonly DialogueLine[] NotebookTutorialLines =
	{
		new("kiwi", "happy", "[color=#8D5B35][b]Cuaderno de Kiwi - Regla 1 (Bordes del Profesor):[/b][/color] Dos piezas solo pueden tocarse si sus bordes adyacentes tienen el [b]mismo color y signo[/b]."),
		new("kiwi", "thinking", "Las piezas positivas tienen borde [color=#28B835][b]verde (+)[/b][/color] arriba/derecha y [color=#D6453D][b]rojo (-)[/b][/color] abajo/izquierda. Haz [color=#8D5B35][b]doble clic[/b][/color] sobre una pieza o usa su aro superior para rotar sus bordes."),
		new("zarigueya", "smug", "[color=#804670][b]Regla 2 (El Pacto del Par Nulo):[/b][/color] Cuando un polinomio tiene unidades negativas ([color=#C25953][b]-1[/b][/color]), faltan lados para cerrar el rectángulo."),
		new("zarigueya", "pleased", "Abre mi cajón de [color=#804670][b]Trueque (>)[/b][/color] a la izquierda y pide un [color=#28B835][b]Par Nulo (+x / -x)[/b][/color]. Como (+x) + (-x) = 0, la ecuación no se altera."),
		new("kiwi", "cheer", "[color=#5B9E7D][b]Regla 3 (Polinomios ax² + bx + c):[/b][/color] Si hay varias piezas [color=#5B9E7D][b]x²[/b][/color], únelas en una esquina formando un bloque rectangular compacto antes de rodearlas con las barras [b]x[/b].")
	};

	/// <summary>Inicia el Modo Historia en el nivel indicado (1..30).</summary>
	public static void StartStoryMode(int startLevel = 1)
	{
		CurrentMode = GameMode.Story;
		CurrentLevelNumber = Mathf.Clamp(startLevel, 1, TotalStoryLevels);
	}

	/// <summary>Salta directamente a un nivel específico para pruebas o navegación rápida.</summary>
	public static void JumpToLevel(int targetLevel)
	{
		CurrentLevelNumber = CurrentMode == GameMode.Story
			? Mathf.Clamp(targetLevel, 1, TotalStoryLevels)
			: Math.Max(1, targetLevel);
	}

	/// <summary>Inicia el Modo Infinito ("Noche de Cosecha") reiniciando la racha actual.</summary>
	public static void StartEndlessMode()
	{
		CurrentMode = GameMode.Endless;
		CurrentLevelNumber = 1;
		EndlessStreak = 0;
	}

	/// <summary>Índice de bioma actual en O(1) para Modo Historia: (level - 1) / 5.</summary>
	public static int GetBiomeIndex(int levelNumber)
		=> Mathf.Clamp((levelNumber - 1) / LevelsPerBiome, 0, BiomeNames.Length - 1);

	/// <summary>Nombre de la estación/bioma actual en O(1).</summary>
	public static string GetBiomeName(int levelNumber)
		=> CurrentMode == GameMode.Endless
			? "Noche de Cosecha"
			: BiomeNames[GetBiomeIndex(levelNumber)];

	/// <summary>Nombre de la estación de Historia para el nivel dado en O(1).</summary>
	public static string GetStoryBiomeName(int levelNumber)
		=> BiomeNames[GetBiomeIndex(levelNumber)];

	/// <summary>Obtiene la definición algebraica de un nivel de Historia (1..30) en O(1) sin alterar el estado activo.</summary>
	public static AlgebraLevel GetStoryLevelDefinition(int levelNumber)
	{
		int idx = Mathf.Clamp(levelNumber - 1, 0, StoryCurriculum.Length - 1);
		(int alpha, int beta, int a, int b) = StoryCurriculum[idx];
		return new AlgebraLevel(Mathf.Clamp(levelNumber, 1, TotalStoryLevels), alpha, beta, a, b);
	}

	/// <summary>Formatea la expresión polinómica ax² + bx + c de un nivel en O(1).</summary>
	public static string FormatPolynomialExpression(AlgebraLevel level)
	{
		if (level == null)
			return "x² + 2x + 1";

		int xSquared = level.ExpectedXSquared;
		int xCount = level.ExpectedX;
		int units = level.ExpectedUnits;

		string expression = xSquared switch
		{
			1 => "x²",
			-1 => "-x²",
			_ => $"{xSquared}x²"
		};

		if (xCount > 0)
			expression += xCount == 1 ? " + x" : $" + {xCount}x";
		else if (xCount < 0)
			expression += xCount == -1 ? " - x" : $" - {Math.Abs(xCount)}x";

		if (units > 0)
			expression += $" + {units}";
		else if (units < 0)
			expression += $" - {Math.Abs(units)}";

		return expression;
	}

	/// <summary>Formatea la factorización objetivo (αx + A)(βx + B) de un nivel en O(1).</summary>
	public static string FormatFactoredExpression(AlgebraLevel level)
	{
		if (level == null)
			return "(x + 1)(x + 1)";

		static string FormatSingleFactor(int coeff, int constant)
		{
			string xPart = coeff <= 1 ? "x" : $"{coeff}x";
			if (constant == 0)
				return xPart;
			return constant > 0 ? $"{xPart} + {constant}" : $"{xPart} - {Math.Abs(constant)}";
		}

		return $"({FormatSingleFactor(level.Alpha, level.FactorA)})({FormatSingleFactor(level.Beta, level.FactorB)})";
	}

	/// <summary>Genera el nivel actual según el modo activo en O(1) y lo almacena en CurrentLevel.</summary>
	public static AlgebraLevel CreateCurrentLevel()
	{
		if (CurrentMode == GameMode.Story)
		{
			int idx = Mathf.Clamp(CurrentLevelNumber - 1, 0, StoryCurriculum.Length - 1);
			(int alpha, int beta, int a, int b) = StoryCurriculum[idx];
			CurrentLevel = new AlgebraLevel(CurrentLevelNumber, alpha, beta, a, b);
			return CurrentLevel;
		}

		// Modo Infinito: usa LevelGenerator con soporte de ax² + bx + c y cotas geométricas seguras.
		AlgebraLevel generated = LevelGenerator.GenerateLevel(CurrentLevelNumber);
		int maxAbs = generated.ExpectedXSquared > 1 ? 2 : 4;
		int clampedA = ClampNonZeroFactor(generated.FactorA, maxAbs);
		int clampedB = ClampNonZeroFactor(generated.FactorB, maxAbs);
		CurrentLevel = new AlgebraLevel(CurrentLevelNumber, generated.Alpha, generated.Beta, clampedA, clampedB);
		return CurrentLevel;
	}

	/// <summary>Registra una cosecha válida y avanza el estado del modo activo.</summary>
	public static void RecordHarvestSuccess()
	{
		if (CurrentMode == GameMode.Endless)
		{
			EndlessStreak++;
			if (EndlessStreak > BestEndlessStreak)
				BestEndlessStreak = EndlessStreak;
		}
		else if (CurrentLevelNumber < TotalStoryLevels)
		{
			HighestStoryLevelUnlocked = Math.Max(HighestStoryLevelUnlocked, CurrentLevelNumber + 1);
		}
	}

	/// <summary>Avanza al siguiente nivel del modo activo.</summary>
	public static bool AdvanceLevel()
	{
		if (CurrentMode == GameMode.Story)
		{
			if (CurrentLevelNumber >= TotalStoryLevels)
				return false;

			CurrentLevelNumber++;
			return true;
		}

		CurrentLevelNumber++;
		return true;
	}

	/// <summary>Obtiene el diálogo narrativo del nivel si existe (solo en Modo Historia).</summary>
	public static bool TryGetStoryDialogue(int levelNumber, out DialogueLine[] lines)
	{
		if (CurrentMode == GameMode.Story && StoryDialogues.TryGetValue(levelNumber, out lines))
			return true;

		lines = Array.Empty<DialogueLine>();
		return false;
	}

	private static int ClampNonZeroFactor(int value, int maxAbs)
	{
		if (value == 0)
			return 1;
		return Math.Sign(value) * Math.Min(Math.Abs(value), maxAbs);
	}
}
