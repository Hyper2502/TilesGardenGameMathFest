using Godot;
using System;

public partial class LevelGenerator : Node
{
	public static AlgebraLevel GenerateLevel(int levelNumber)
	{
		levelNumber = (int)MathF.Max(1, levelNumber);

		int maxFactor = 2 + (levelNumber - 1) / 3;

		maxFactor = (int)MathF.Min(maxFactor, 100);
		
		int factorA = GD.RandRange(1, maxFactor);
		int factorB = GD.RandRange(1, maxFactor);

		return new AlgebraLevel(levelNumber, factorA, factorB);
	}
}
