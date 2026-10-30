	using Godot;
	

	public enum AlgebraTileType
	{
		XSquared,
		X,
		Unit
	}
	
	
	public class AlgebraTile
	{
		public AlgebraTileType Type {
			get;
			set;
		}
		public Vector2 Position { get; set; }
		public Vector2 Size { get; set; }
		public int Sign { get; set; }

		public AlgebraTile(AlgebraTileType type, Vector2 position, Vector2 size, int sign = 1)
		{
			Type = type;
			Position = position;
			Size = size;
			Sign = sign;
			
		}
		public void Rotate()
		{
			Size = new Vector2(Size.Y, Size.X);
		}
	}
