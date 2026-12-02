namespace Windows.Graphics;

public struct SizeInt32
{
	public int Width;

	public int Height;

	public SizeInt32(int _Width, int _Height)
	{
		Width = _Width;
		Height = _Height;
	}
}

public struct PointInt32
{
	public int X;

	public int Y;

	public PointInt32(int _X, int _Y)
	{
		X = _X;
		Y = _Y;
	}
}

public struct RectInt32
{
	public int X;

	public int Y;

	public int Width;

	public int Height;

	public RectInt32(int _X, int _Y, int _Width, int _Height)
	{
		X = _X;
		Y = _Y;
		Width = _Width;
		Height = _Height;
	}
}
