using System;
using System.Numerics;

namespace Microsoft.UI.Composition.Scenes;

/// <summary>The base of the materials of a mesh.</summary>
public class SceneMaterial : SceneObject
{
	internal SceneMaterial(Compositor compositor) : base(compositor)
	{
	}
}

/// <summary>An input of a material, such as a texture.</summary>
public class SceneMaterialInput : SceneObject
{
	internal SceneMaterialInput(Compositor compositor) : base(compositor)
	{
	}
}

/// <summary>
/// A texture input: the pixels of an <see cref="ICompositionSurface"/> (a <c>LoadedImageSurface</c> or a
/// <c>CompositionVisualSurface</c>) read with the given wrapping and interpolation.
/// </summary>
public sealed class SceneSurfaceMaterialInput : SceneMaterialInput
{
	SceneSurfaceMaterialInput(Compositor compositor) : base(compositor)
	{
		Define("BitmapInterpolationMode", CompositionBitmapInterpolationMode.Linear);
		Define("Surface", null);
		Define("WrappingUMode", SceneWrappingMode.ClampToEdge);
		Define("WrappingVMode", SceneWrappingMode.ClampToEdge);
	}

	public static SceneSurfaceMaterialInput Create(Compositor compositor) =>
		new SceneSurfaceMaterialInput(compositor ?? throw new ArgumentNullException(nameof(compositor)));

	public CompositionBitmapInterpolationMode BitmapInterpolationMode
	{
		get => Get<CompositionBitmapInterpolationMode>("BitmapInterpolationMode");
		set => Set("BitmapInterpolationMode", value);
	}

	public ICompositionSurface Surface { get => Get<ICompositionSurface>("Surface"); set => Set("Surface", value); }

	public SceneWrappingMode WrappingUMode
	{
		get => Get<SceneWrappingMode>("WrappingUMode");
		set => Set("WrappingUMode", value);
	}

	public SceneWrappingMode WrappingVMode
	{
		get => Get<SceneWrappingMode>("WrappingVMode");
		set => Set("WrappingVMode", value);
	}
}

/// <summary>
/// The physically based material properties shared by the PBR materials. The software rasterizer uses
/// <see cref="AlphaMode"/>, <see cref="AlphaCutoff"/>, <see cref="IsDoubleSided"/>, <see cref="EmissiveFactor"/> and
/// <see cref="EmissiveInput"/>; the normal, occlusion and metallic-roughness inputs and factors are stored and do not
/// change the drawing (the shading is a diffuse Lambert term, see <c>SceneRasterizer</c>). The defaults are those of
/// glTF.
/// </summary>
public class ScenePbrMaterial : SceneMaterial
{
	internal ScenePbrMaterial(Compositor compositor) : base(compositor)
	{
		Define("AlphaCutoff", 0.5f);
		Define("AlphaMode", SceneAlphaMode.Opaque);
		Define("EmissiveFactor", Vector3.Zero);
		Define("EmissiveInput", null);
		Define("IsDoubleSided", false);
		Define("NormalInput", null);
		Define("NormalScale", 1f);
		Define("OcclusionInput", null);
		Define("OcclusionStrength", 1f);
	}

	/// <summary>With <see cref="SceneAlphaMode.AlphaTest"/>, the alpha below which a pixel is dropped.</summary>
	public float AlphaCutoff { get => Get<float>("AlphaCutoff"); set => Set("AlphaCutoff", value); }

	public SceneAlphaMode AlphaMode { get => Get<SceneAlphaMode>("AlphaMode"); set => Set("AlphaMode", value); }

	/// <summary>The light the surface gives off, added after the lighting (RGB, 0 to 1).</summary>
	public Vector3 EmissiveFactor { get => Get<Vector3>("EmissiveFactor"); set => Set("EmissiveFactor", value); }

	public SceneMaterialInput EmissiveInput
	{
		get => Get<SceneMaterialInput>("EmissiveInput");
		set => Set("EmissiveInput", value);
	}

	/// <summary>Whether the back of a triangle is drawn too (lit as its own front).</summary>
	public bool IsDoubleSided { get => Get<bool>("IsDoubleSided"); set => Set("IsDoubleSided", value); }

	public SceneMaterialInput NormalInput
	{
		get => Get<SceneMaterialInput>("NormalInput");
		set => Set("NormalInput", value);
	}

	public float NormalScale { get => Get<float>("NormalScale"); set => Set("NormalScale", value); }

	public SceneMaterialInput OcclusionInput
	{
		get => Get<SceneMaterialInput>("OcclusionInput");
		set => Set("OcclusionInput", value);
	}

	public float OcclusionStrength { get => Get<float>("OcclusionStrength"); set => Set("OcclusionStrength", value); }
}

/// <summary>
/// The metallic-roughness PBR material. The rasterizer uses <see cref="BaseColorFactor"/> and
/// <see cref="BaseColorInput"/> (the texture is multiplied by the factor and by the vertex colors); the metallic and
/// roughness values are stored and do not change the drawing.
/// </summary>
public sealed class SceneMetallicRoughnessMaterial : ScenePbrMaterial
{
	SceneMetallicRoughnessMaterial(Compositor compositor) : base(compositor)
	{
		Define("BaseColorFactor", Vector4.One);
		Define("BaseColorInput", null);
		Define("MetallicFactor", 1f);
		Define("MetallicRoughnessInput", null);
		Define("RoughnessFactor", 1f);
	}

	public static SceneMetallicRoughnessMaterial Create(Compositor compositor) =>
		new SceneMetallicRoughnessMaterial(compositor ?? throw new ArgumentNullException(nameof(compositor)));

	/// <summary>The color of the surface (RGBA, 0 to 1, not premultiplied).</summary>
	public Vector4 BaseColorFactor { get => Get<Vector4>("BaseColorFactor"); set => Set("BaseColorFactor", value); }

	public SceneMaterialInput BaseColorInput
	{
		get => Get<SceneMaterialInput>("BaseColorInput");
		set => Set("BaseColorInput", value);
	}

	public float MetallicFactor { get => Get<float>("MetallicFactor"); set => Set("MetallicFactor", value); }

	public SceneMaterialInput MetallicRoughnessInput
	{
		get => Get<SceneMaterialInput>("MetallicRoughnessInput");
		set => Set("MetallicRoughnessInput", value);
	}

	public float RoughnessFactor { get => Get<float>("RoughnessFactor"); set => Set("RoughnessFactor", value); }
}
