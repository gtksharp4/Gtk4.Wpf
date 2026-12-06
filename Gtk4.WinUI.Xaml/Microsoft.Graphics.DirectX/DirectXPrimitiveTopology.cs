namespace Microsoft.Graphics.DirectX;

/// <summary>How the vertices of a mesh form primitives. The scene renderer draws the triangle topologies.</summary>
public enum DirectXPrimitiveTopology
{
	Undefined = 0,
	PointList = 1,
	LineList = 2,
	LineStrip = 3,
	TriangleList = 4,
	TriangleStrip = 5,
}
