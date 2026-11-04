using Godot;
using System;

public partial class LevelGenerator : Node
{
	public static AlgebraLevel GenerateLevel(int levelNumber)
	{
		levelNumber = (int)MathF.Max(1, levelNumber);

		int maxFactor = 2 + (levelNumber - 1) / 3;
		maxFactor = (int)MathF.Min(maxFactor, 100);

		int factorA;
		int factorB;

		if (levelNumber <= 3)
		{
			// Primeros niveles: solamente positivos
			factorA = GD.RandRange(1, maxFactor);
			factorB = GD.RandRange(1, maxFactor);
		}
		else if (levelNumber <= 6)
		{
			// Niveles 4-6: ambos factores positivos o negativos
			int sign = GD.RandRange(0, 1) == 0 ? 1 : -1;

			factorA = GD.RandRange(1, maxFactor) * sign;
			factorB = GD.RandRange(1, maxFactor) * sign;
		}
		else if (levelNumber <= 9)
		{
			// Niveles 7-9: también permitimos factores mixtos
			factorA = GD.RandRange(1, maxFactor);
			factorB = GD.RandRange(1, maxFactor);

			if (GD.RandRange(0, 1) == 0)
				factorA *= -1;

			if (GD.RandRange(0, 1) == 0)
				factorB *= -1;
		}
		else
		{
			// Nivel 10 en adelante: todas las combinaciones
			factorA = GD.RandRange(-maxFactor, maxFactor);
			factorB = GD.RandRange(-maxFactor, maxFactor);

			// Evitar factores cero
			if (factorA == 0)
				factorA = 1;

			if (factorB == 0)
				factorB = 1;
		}

		return new AlgebraLevel(levelNumber, factorA, factorB);
	}
}
