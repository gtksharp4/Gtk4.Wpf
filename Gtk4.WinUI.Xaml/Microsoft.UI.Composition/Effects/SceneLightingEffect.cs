using global::Windows.Graphics.Effects;

namespace Microsoft.UI.Composition.Effects;

/// <summary>The shading model of a <see cref="SceneLightingEffect"/>.</summary>
public enum SceneLightingEffectReflectanceModel
{
	BlinnPhong = 0,
	PhysicallyBasedBlinnPhong = 1,
}

/// <summary>
/// An effect that yields the light the lights of the visual (see <see cref="CompositionLight"/>) cast on it: per pixel,
/// ambient light times <see cref="AmbientAmount"/>, plus diffuse light (the normal against the direction of the light)
/// times <see cref="DiffuseAmount"/>, plus specular light (Blinn-Phong, exponent <see cref="SpecularShine"/>) times
/// <see cref="SpecularAmount"/>. The surface normal is (0, 0, 1) unless <see cref="NormalMapSource"/> gives one (the
/// colour of the map, mapped from 0..1 to -1..1). The effect has no source image: an arithmetic composite
/// multiplies its result with the image to light. The layer shades both reflectance models as Blinn-Phong. The
/// defaults (ambient 0, diffuse 1, specular 0, shine 16) are those of the Windows documentation.
/// </summary>
public sealed class SceneLightingEffect : IGraphicsEffect
{
	public SceneLightingEffect()
	{
	}

	public float AmbientAmount { get; set; }

	public float DiffuseAmount { get; set; } = 1f;

	public string Name { get; set; } = string.Empty;

	public IGraphicsEffectSource NormalMapSource { get; set; } = null!;

	public SceneLightingEffectReflectanceModel ReflectanceModel { get; set; }

	public float SpecularAmount { get; set; }

	public float SpecularShine { get; set; } = 16f;
}
