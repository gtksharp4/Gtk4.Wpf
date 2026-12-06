using System;
using System.Collections.Generic;
using System.Numerics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>
/// Base of the composition lights. A light lights the visuals of <see cref="Targets"/> and their descendants, except
/// those of <see cref="ExclusionsFromTargets"/> (the nearest listed visual up the tree decides). A lit sprite shows its
/// brush times the default light (ambient plus diffuse, no specular; what no light reaches is black), as in Composition
/// (up to the effect size cap; a bigger sprite is drawn unlit, and layer content, shapes and backdrop brushes are not
/// lit). A <see cref="Effects.SceneLightingEffect"/> in the effect graph of a brush (or layer) yields the light the
/// visual gets instead, and the usual graph multiplies it with the lit image. The defaults the metadata does not give
/// are chosen as documented on
/// each light. The light is evaluated on a surface that faces the viewer (or follows the normal map of the effect),
/// per pixel.
/// </summary>
public class CompositionLight : CompositionObject
{
	internal CompositionLight(Compositor compositor) : base(compositor)
	{
		Define("IsEnabled", true);
		Targets = new VisualUnorderedCollection(compositor);
		ExclusionsFromTargets = new VisualUnorderedCollection(compositor);
		Targets.AddRenderParent(this);
		ExclusionsFromTargets.AddRenderParent(this);
		LightRegistry.Add(this);
	}

	public VisualUnorderedCollection ExclusionsFromTargets { get; }

	public bool IsEnabled { get => Get<bool>("IsEnabled"); set => Set("IsEnabled", value); }

	public VisualUnorderedCollection Targets { get; }

	bool _repainting;

	/// <summary>A change of the light repaints the trees of the visuals it lights.</summary>
	internal override void Invalidate()
	{
		if (_repainting)
			return;
		_repainting = true;
		try
		{
			base.Invalidate();
			foreach (var visual in Targets)
				visual.Invalidate();
			CompositionHost.InvalidateAll();
		}
		finally
		{
			_repainting = false;
		}
	}

	/// <summary>The light as the effect evaluates it, in the coordinates of <paramref name="visual"/>; null when off.</summary>
	internal virtual LightSnapshot? Snapshot(Visual visual) => null;

	internal static Vector3 ToVector(Color color, float intensity) =>
		new Vector3(color.R, color.G, color.B) / 255f * intensity;

	/// <summary>The offset of a visual in the coordinates of the other, by way of their offsets in the tree.</summary>
	internal static Vector3 SpaceOffset(Visual? from, Visual to)
	{
		if (from == null || ReferenceEquals(from, to))
			return Vector3.Zero;
		return LightRegistry.Origin(from) - LightRegistry.Origin(to);
	}
}

/// <summary>Light from everywhere: adds its colour times the intensity to every lit point.</summary>
public sealed class AmbientLight : CompositionLight
{
	internal AmbientLight(Compositor compositor) : base(compositor)
	{
		Define("Color", Color.FromArgb(255, 255, 255, 255));
		Define("Intensity", 1f);
	}

	public Color Color { get => Get<Color>("Color"); set => Set("Color", value); }

	public float Intensity { get => Get<float>("Intensity"); set => Set("Intensity", value); }

	internal override LightSnapshot? Snapshot(Visual visual) =>
		IsEnabled ? new LightSnapshot(LightKind.Ambient, ToVector(Color, Intensity)) : null;
}

/// <summary>
/// Parallel light that travels along <see cref="Direction"/> (the default, not given by the metadata, is (0, 0, -1):
/// from the viewer into the screen, which lights a surface facing the viewer). The coordinate space only matters for
/// <see cref="Direction"/> in the real compositor; the layer does not rotate it.
/// </summary>
public sealed class DistantLight : CompositionLight
{
	internal DistantLight(Compositor compositor) : base(compositor)
	{
		Define("Color", Color.FromArgb(255, 255, 255, 255));
		Define("CoordinateSpace", null);
		Define("Direction", new Vector3(0, 0, -1));
		Define("Intensity", 1f);
	}

	public Color Color { get => Get<Color>("Color"); set => Set("Color", value); }

	public Visual CoordinateSpace { get => Get<Visual>("CoordinateSpace"); set => Set("CoordinateSpace", value); }

	public Vector3 Direction { get => Get<Vector3>("Direction"); set => Set("Direction", value); }

	public float Intensity { get => Get<float>("Intensity"); set => Set("Intensity", value); }

	internal override LightSnapshot? Snapshot(Visual visual)
	{
		if (!IsEnabled || Direction.LengthSquared() < 1e-12f)
			return null;
		return new LightSnapshot(LightKind.Distant, ToVector(Color, Intensity))
		{
			TowardsLight = Vector3.Normalize(-Direction),
		};
	}
}

/// <summary>
/// A light at <see cref="Offset"/> (in the space of <see cref="CoordinateSpace"/>, or of the lit visual when null; only
/// the offsets of the visuals in the tree are followed, not their rotation or scale) whose strength falls with the
/// distance d as 1 / (constant + linear * d + quadratic * d * d). Within <see cref="MinAttenuationCutoff"/> the
/// strength stops growing; beyond <see cref="MaxAttenuationCutoff"/> (0 means no limit, the metadata gives no
/// default) the light does not reach.
/// </summary>
public sealed class PointLight : CompositionLight
{
	internal PointLight(Compositor compositor) : base(compositor)
	{
		Define("Color", Color.FromArgb(255, 255, 255, 255));
		Define("ConstantAttenuation", 1f);
		Define("CoordinateSpace", null);
		Define("Intensity", 1f);
		Define("LinearAttenuation", 0f);
		Define("MaxAttenuationCutoff", 0f);
		Define("MinAttenuationCutoff", 0f);
		Define("Offset", Vector3.Zero);
		Define("QuadraticAttenuation", 0f);
	}

	public Color Color { get => Get<Color>("Color"); set => Set("Color", value); }

	public float ConstantAttenuation
	{
		get => Get<float>("ConstantAttenuation");
		set => Set("ConstantAttenuation", value);
	}

	public Visual CoordinateSpace { get => Get<Visual>("CoordinateSpace"); set => Set("CoordinateSpace", value); }

	public float Intensity { get => Get<float>("Intensity"); set => Set("Intensity", value); }

	public float LinearAttenuation { get => Get<float>("LinearAttenuation"); set => Set("LinearAttenuation", value); }

	public float MaxAttenuationCutoff
	{
		get => Get<float>("MaxAttenuationCutoff");
		set => Set("MaxAttenuationCutoff", value);
	}

	public float MinAttenuationCutoff
	{
		get => Get<float>("MinAttenuationCutoff");
		set => Set("MinAttenuationCutoff", value);
	}

	public Vector3 Offset { get => Get<Vector3>("Offset"); set => Set("Offset", value); }

	public float QuadraticAttenuation
	{
		get => Get<float>("QuadraticAttenuation");
		set => Set("QuadraticAttenuation", value);
	}

	internal override LightSnapshot? Snapshot(Visual visual)
	{
		if (!IsEnabled)
			return null;
		return new LightSnapshot(LightKind.Point, ToVector(Color, Intensity))
		{
			Position = Offset + SpaceOffset(CoordinateSpace, visual),
			Constant = ConstantAttenuation,
			Linear = LinearAttenuation,
			Quadratic = QuadraticAttenuation,
			MinCutoff = MinAttenuationCutoff,
			MaxCutoff = MaxAttenuationCutoff,
		};
	}
}

/// <summary>
/// A <see cref="PointLight"/> that shines along <see cref="Direction"/> (default (0, 0, -1), not given by the
/// metadata). A point within the inner cone (the angle from the direction, in radians; both angles default to pi, a
/// half space) gets the inner colour times the inner intensity, a point between the cones the outer colour times the
/// outer intensity, and a point outside the outer cone nothing: the layer steps between the zones and does not
/// interpolate. The attenuation and the offset work as on <see cref="PointLight"/>.
/// </summary>
public sealed class SpotLight : CompositionLight
{
	internal SpotLight(Compositor compositor) : base(compositor)
	{
		Define("ConstantAttenuation", 1f);
		Define("CoordinateSpace", null);
		Define("Direction", new Vector3(0, 0, -1));
		Define("InnerConeAngle", (float)Math.PI);
		Define("InnerConeColor", Color.FromArgb(255, 255, 255, 255));
		Define("InnerConeIntensity", 1f);
		Define("LinearAttenuation", 0f);
		Define("MaxAttenuationCutoff", 0f);
		Define("MinAttenuationCutoff", 0f);
		Define("Offset", Vector3.Zero);
		Define("OuterConeAngle", (float)Math.PI);
		Define("OuterConeColor", Color.FromArgb(255, 255, 255, 255));
		Define("OuterConeIntensity", 1f);
		Define("QuadraticAttenuation", 0f);
	}

	public float ConstantAttenuation
	{
		get => Get<float>("ConstantAttenuation");
		set => Set("ConstantAttenuation", value);
	}

	public Visual CoordinateSpace { get => Get<Visual>("CoordinateSpace"); set => Set("CoordinateSpace", value); }

	public Vector3 Direction { get => Get<Vector3>("Direction"); set => Set("Direction", value); }

	public float InnerConeAngle { get => Get<float>("InnerConeAngle"); set => Set("InnerConeAngle", value); }

	public float InnerConeAngleInDegrees
	{
		get => InnerConeAngle * 180f / (float)Math.PI;
		set => InnerConeAngle = value * (float)Math.PI / 180f;
	}

	public Color InnerConeColor { get => Get<Color>("InnerConeColor"); set => Set("InnerConeColor", value); }

	public float InnerConeIntensity
	{
		get => Get<float>("InnerConeIntensity");
		set => Set("InnerConeIntensity", value);
	}

	public float LinearAttenuation { get => Get<float>("LinearAttenuation"); set => Set("LinearAttenuation", value); }

	public float MaxAttenuationCutoff
	{
		get => Get<float>("MaxAttenuationCutoff");
		set => Set("MaxAttenuationCutoff", value);
	}

	public float MinAttenuationCutoff
	{
		get => Get<float>("MinAttenuationCutoff");
		set => Set("MinAttenuationCutoff", value);
	}

	public Vector3 Offset { get => Get<Vector3>("Offset"); set => Set("Offset", value); }

	public float OuterConeAngle { get => Get<float>("OuterConeAngle"); set => Set("OuterConeAngle", value); }

	public float OuterConeAngleInDegrees
	{
		get => OuterConeAngle * 180f / (float)Math.PI;
		set => OuterConeAngle = value * (float)Math.PI / 180f;
	}

	public Color OuterConeColor { get => Get<Color>("OuterConeColor"); set => Set("OuterConeColor", value); }

	public float OuterConeIntensity
	{
		get => Get<float>("OuterConeIntensity");
		set => Set("OuterConeIntensity", value);
	}

	public float QuadraticAttenuation
	{
		get => Get<float>("QuadraticAttenuation");
		set => Set("QuadraticAttenuation", value);
	}

	internal override LightSnapshot? Snapshot(Visual visual)
	{
		if (!IsEnabled || Direction.LengthSquared() < 1e-12f)
			return null;
		return new LightSnapshot(LightKind.Spot, Vector3.Zero)
		{
			Position = Offset + SpaceOffset(CoordinateSpace, visual),
			Axis = Vector3.Normalize(Direction),
			InnerAngle = InnerConeAngle,
			OuterAngle = OuterConeAngle,
			InnerColor = ToVector(InnerConeColor, InnerConeIntensity),
			OuterColor = ToVector(OuterConeColor, OuterConeIntensity),
			Constant = ConstantAttenuation,
			Linear = LinearAttenuation,
			Quadratic = QuadraticAttenuation,
			MinCutoff = MinAttenuationCutoff,
			MaxCutoff = MaxAttenuationCutoff,
		};
	}
}

enum LightKind
{
	Ambient,
	Distant,
	Point,
	Spot,
}

/// <summary>A light frozen for one evaluation, in the coordinates of the lit visual.</summary>
sealed class LightSnapshot
{
	public LightSnapshot(LightKind kind, Vector3 color)
	{
		Kind = kind;
		Color = color;
	}

	public LightKind Kind { get; }

	/// <summary>The colour times the intensity (for a spot light the colour of each cone is used instead).</summary>
	public Vector3 Color { get; }

	public Vector3 TowardsLight { get; set; }

	public Vector3 Position { get; set; }

	public Vector3 Axis { get; set; }

	public float InnerAngle { get; set; }

	public float OuterAngle { get; set; }

	public Vector3 InnerColor { get; set; }

	public Vector3 OuterColor { get; set; }

	public float Constant { get; set; } = 1f;

	public float Linear { get; set; }

	public float Quadratic { get; set; }

	public float MinCutoff { get; set; }

	public float MaxCutoff { get; set; }

	/// <summary>A copy that sits at the origin of the painted area: positions move by <paramref name="shift"/>.</summary>
	public LightSnapshot Shifted(Vector3 shift)
	{
		var copy = (LightSnapshot)MemberwiseClone();
		copy.Position = Position - shift;
		return copy;
	}

	/// <summary>The colour that reaches the point and the unit vector from the point towards the light.</summary>
	public (Vector3 Color, Vector3 Direction) Sample(Vector3 point)
	{
		switch (Kind)
		{
			case LightKind.Ambient:
				return (Color, new Vector3(0, 0, 1));
			case LightKind.Distant:
				return (Color, TowardsLight);
		}
		var toLight = Position - point;
		float distance = toLight.Length();
		if (distance < 1e-6f)
			return (Vector3.Zero, new Vector3(0, 0, 1));
		var direction = toLight / distance;
		if (MaxCutoff > 0 && distance > MaxCutoff)
			return (Vector3.Zero, direction);
		float d = Math.Max(distance, MinCutoff);
		float denominator = Constant + Linear * d + Quadratic * d * d;
		float attenuation = denominator <= 1e-6f ? 1f : 1f / denominator;
		var color = Color;
		if (Kind == LightKind.Spot)
		{
			float cos = Math.Max(-1f, Math.Min(1f, Vector3.Dot(-direction, Axis)));
			float angle = (float)Math.Acos(cos);
			color = angle <= InnerAngle ? InnerColor : angle <= OuterAngle ? OuterColor : Vector3.Zero;
		}
		return (color * attenuation, direction);
	}
}

/// <summary>Which lights apply to a visual: the registry of the lights of the process and the tree walk.</summary>
static class LightRegistry
{
	static readonly List<WeakReference<CompositionLight>> Lights = new List<WeakReference<CompositionLight>>();

	public static void Add(CompositionLight light)
	{
		lock (Lights)
		{
			Lights.RemoveAll(w => !w.TryGetTarget(out _));
			Lights.Add(new WeakReference<CompositionLight>(light));
		}
	}

	public static List<CompositionLight> All()
	{
		var result = new List<CompositionLight>();
		lock (Lights)
		{
			foreach (var weak in Lights)
				if (weak.TryGetTarget(out var light))
					result.Add(light);
		}
		return result;
	}

	/// <summary>The visual and its ancestors, nearest first; a hosted root continues with the visual of its element.</summary>
	public static IEnumerable<Visual> Chain(Visual visual)
	{
		for (Visual? current = visual; current != null;)
		{
			yield return current;
			current = current.Parent ?? current.Host?.OwnerVisual;
		}
	}

	/// <summary>The lights that apply to the visual, snapshotted in its coordinates, shifted by the painted origin.</summary>
	public static List<LightSnapshot> For(Visual? visual, Vector3 origin)
	{
		var result = new List<LightSnapshot>();
		if (visual == null)
			return result;
		var chain = new List<Visual>(Chain(visual));
		foreach (var light in All())
		{
			if (!Applies(light, chain))
				continue;
			var snapshot = light.Snapshot(visual);
			if (snapshot != null)
				result.Add(snapshot.Shifted(origin));
		}
		return result;
	}

	static bool Applies(CompositionLight light, List<Visual> chain)
	{
		if (!light.IsEnabled)
			return false;
		foreach (var visual in chain)
		{
			if (Contains(light.ExclusionsFromTargets, visual))
				return false;
			if (Contains(light.Targets, visual))
				return true;
		}
		return false;
	}

	static bool Contains(VisualUnorderedCollection collection, Visual visual)
	{
		foreach (var item in collection)
			if (ReferenceEquals(item, visual))
				return true;
		return false;
	}

	/// <summary>The position of the visual's top left corner in the coordinates of the root of its tree.</summary>
	public static Vector3 Origin(Visual visual)
	{
		var total = Vector3.Zero;
		foreach (var current in Chain(visual))
			total += new Vector3(current.Offset.X - current.AnchorPoint.X * current.Size.X,
				current.Offset.Y - current.AnchorPoint.Y * current.Size.Y, current.Offset.Z);
		return total;
	}
}

public sealed partial class Compositor
{
	public AmbientLight CreateAmbientLight() => new AmbientLight(this);

	public DistantLight CreateDistantLight() => new DistantLight(this);

	public PointLight CreatePointLight() => new PointLight(this);

	public SpotLight CreateSpotLight() => new SpotLight(this);
}
