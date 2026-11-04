using Godot;
using System;

public class AlgebraLevel
{
	public int LevelNumber { get; }

	// Coeficientes algebraicos con signo
	public int ExpectedXSquared { get; }
	public int ExpectedX { get; }
	public int ExpectedUnits { get; }

	// Cantidad física de piezas
	public int XTileCount => System.Math.Abs(ExpectedX);
	public int UnitTileCount => System.Math.Abs(ExpectedUnits);

	// Factores de la expresión
	public int FactorA { get; }
	public int FactorB { get; }

	public AlgebraLevel(int levelNumber, int factorA, int factorB)
	{
		LevelNumber = levelNumber;

		FactorA = factorA;
		FactorB = factorB;

		ExpectedXSquared = 1;
		ExpectedX = factorA + factorB;
		ExpectedUnits = factorA * factorB;
	}
}
