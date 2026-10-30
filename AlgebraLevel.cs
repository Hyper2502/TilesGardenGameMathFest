using Godot;
using System;

public partial class AlgebraLevel : Node
{
	
	public int LevelNumber { get; }
	public int ExpectedXSquared { get; }
	public int ExpectedX{ get;}
	public int ExpectedUnits { get; }
	
	public int FactorA { get; }
	public int FactorB {get;}
	
	public AlgebraLevel(int levelNumber, int factorA, int factorB)
	{
		LevelNumber = levelNumber;
		FactorA = factorA;
		FactorB = factorB;

		ExpectedXSquared = 1;
		ExpectedX = factorA + factorB;
		ExpectedUnits = factorA * factorB;
		

	}

	public string MultFacts()
	{
		return $"{FactorA * FactorB}";
	}

	public string SumFacts()
	{
		return $"{FactorA} + {FactorB}";
	}
}
