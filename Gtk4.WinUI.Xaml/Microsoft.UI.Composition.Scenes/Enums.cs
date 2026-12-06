namespace Microsoft.UI.Composition.Scenes;

/// <summary>How the alpha of a material is used.</summary>
public enum SceneAlphaMode
{
	/// <summary>The alpha is ignored.</summary>
	Opaque = 0,

	/// <summary>A pixel whose alpha is below the cutoff is dropped, the others are opaque.</summary>
	AlphaTest = 1,

	/// <summary>The pixel is blended over what is behind it.</summary>
	Blend = 2,
}

/// <summary>The meaning of a mesh attribute.</summary>
public enum SceneAttributeSemantic
{
	Index = 0,
	Vertex = 1,
	Normal = 2,
	TexCoord0 = 3,
	TexCoord1 = 4,
	Color = 5,
	Tangent = 6,
}

/// <summary>The kinds of component a scene node carries.</summary>
public enum SceneComponentType
{
	MeshRendererComponent = 0,
}

/// <summary>How a texture is read outside the range 0 to 1.</summary>
public enum SceneWrappingMode
{
	ClampToEdge = 0,
	MirroredRepeat = 1,
	Repeat = 2,
}
