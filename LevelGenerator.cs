using Godot;
using System;

public partial class LevelGenerator : Node
{
	public static AlgebraLevel GenerateLevel(int levelNumber)
	{
		levelNumber = Math.Max(1, levelNumber);

		int alpha = 1;
		int beta = 1;

		// Graduación ponderada O(1) para polinomios no mónicos (ax² + bx + c, a > 0):
		// Niveles 1-5: 100% mónicos | Niveles 6-15: 25% a=2 | Niveles 16+: 35% a∈{2,3}, 15% a=4.
		int roll = GD.RandRange(1, 100);
		if (levelNumber >= 6 && levelNumber <= 15)
		{
			if (roll <= 25)
				alpha = 2;
		}
		else if (levelNumber >= 16)
		{
			if (roll <= 35)
			{
				alpha = GD.RandRange(2, 3);
			}
			else if (roll <= 50)
			{
				alpha = 2;
				beta = 2;
			}
		}

		bool isNonMonic = alpha * beta > 1;
		int maxFactor = isNonMonic
			? 2
			: Math.Min(2 + (levelNumber - 1) / 3, 4);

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
		else
		{
			// Niveles 7 en adelante: factores con signos independientes (no nulos)
			factorA = GD.RandRange(1, maxFactor) * (GD.RandRange(0, 1) == 0 ? 1 : -1);
			factorB = GD.RandRange(1, maxFactor) * (GD.RandRange(0, 1) == 0 ? 1 : -1);
		}

		return new AlgebraLevel(levelNumber, alpha, beta, factorA, factorB);
	}
}
