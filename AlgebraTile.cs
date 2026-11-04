using Godot;

public enum AlgebraTileType
{
	XSquared,
	NegativeXSquared,
	X,
	NegativeX,
	Unit
}
public enum EdgeSign
{
	Positive,
	Negative
}

public class AlgebraTile
{
	public AlgebraTileType Type { get; set; }
	public bool IsLoaned { get; set; }
	public Vector2 Position { get; set; }
	public Vector2 Size { get; set; }

	public EdgeSign Top { get; set; }
	public EdgeSign Bottom { get; set; }
	public EdgeSign Left { get; set; }
	public EdgeSign Right { get; set; }
	
	public EdgeSign HorizontalSign { get; private set; }
	public EdgeSign VerticalSign { get; private set; }

	public int AreaSign =>
		(HorizontalSign == EdgeSign.Positive ? 1 : -1) *
		(VerticalSign == EdgeSign.Positive ? 1 : -1);
	
	public void SetDimensions(
		EdgeSign horizontal,
		EdgeSign vertical)
	{
		HorizontalSign = horizontal;
		VerticalSign = vertical;
	}
	
	public AlgebraTile(
		AlgebraTileType type,
		Vector2 position,
		Vector2 size,
		EdgeSign top = EdgeSign.Positive,
		EdgeSign bottom = EdgeSign.Positive,
		EdgeSign left = EdgeSign.Positive,
		EdgeSign right = EdgeSign.Positive)
	{
		Type = type;
		Position = position;
		Size = size;

		Top = top;
		Bottom = bottom;
		Left = left;
		Right = right;
		SetDimensions(right, top);
	}

	public void Rotate()
	{
		EdgeSign oldTop = Top;
		EdgeSign oldRight = Right;
		EdgeSign oldBottom = Bottom;
		EdgeSign oldLeft = Left;

		Size = new Vector2(Size.Y, Size.X);

		Top = oldLeft;
		Right = oldTop;
		Bottom = oldRight;
		Left = oldBottom;

		(HorizontalSign, VerticalSign) =
			(VerticalSign, HorizontalSign);
	}
}
