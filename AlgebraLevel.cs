using Godot;
using System;

/// <summary>
/// Representa un nivel algebraico de la forma general:
/// (Alpha * x + FactorA)(Beta * x + FactorB) = a*x² + b*x + c, con a = Alpha * Beta > 0.
/// </summary>
public class AlgebraLevel
{
	public int LevelNumber { get; }

	// Coeficientes del polinomio expandido ax² + bx + c
	public int ExpectedXSquared { get; }
	public int ExpectedX { get; }
	public int ExpectedUnits { get; }

	// Cantidad física inicial de piezas en el tablero
	public int XSquaredTileCount => System.Math.Abs(ExpectedXSquared);
	public int XTileCount => System.Math.Abs(ExpectedX);
	public int UnitTileCount => System.Math.Abs(ExpectedUnits);

	// Coeficientes de los factores binómicos: (Alpha * x + FactorA)(Beta * x + FactorB)
	public int Alpha { get; }
	public int Beta { get; }
	public int FactorA { get; }
	public int FactorB { get; }

	/// <summary>
	/// Constructor mónico retrocompatible: (x + factorA)(x + factorB) = x² + (a+b)x + ab.
	/// </summary>
	public AlgebraLevel(int levelNumber, int factorA, int factorB)
		: this(levelNumber, 1, 1, factorA, factorB)
	{
	}

	/// <summary>
	/// Constructor general para polinomios cuadráticos con a = alpha * beta > 0:
	/// (alpha * x + factorA)(beta * x + factorB) = (alpha*beta)x² + (alpha*factorB + beta*factorA)x + (factorA*factorB).
	/// </summary>
	public AlgebraLevel(int levelNumber, int alpha, int beta, int factorA, int factorB)
	{
		LevelNumber = levelNumber;

		Alpha = Math.Max(1, Math.Abs(alpha));
		Beta = Math.Max(1, Math.Abs(beta));
		FactorA = factorA;
		FactorB = factorB;

		ExpectedXSquared = Alpha * Beta;
		ExpectedX = Alpha * FactorB + Beta * FactorA;
		ExpectedUnits = FactorA * FactorB;
	}
}
