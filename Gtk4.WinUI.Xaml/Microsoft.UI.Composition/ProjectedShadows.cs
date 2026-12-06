using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>
/// A shape that casts a projected shadow: <see cref="CastingVisual"/> gives the silhouette (its rendered alpha),
/// or <see cref="Brush"/> when set (its alpha over the size of the casting visual).
/// </summary>
public sealed class CompositionProjectedShadowCaster : CompositionObject
{
	internal CompositionProjectedShadowCaster(Compositor compositor) : base(compositor)
	{
		Define("Brush", null);
		Define("CastingVisual", null);
	}

	public CompositionBrush Brush { get => Get<CompositionBrush>("Brush"); set => Set("Brush", value); }

	public Visual CastingVisual { get => Get<Visual>("CastingVisual"); set => Set("CastingVisual", value); }
}

/// <summary>The casters of a projected shadow, bottom first; only the top <see cref="MaxRespectedCasters"/> are drawn.</summary>
public sealed class CompositionProjectedShadowCasterCollection : CompositionObject,
	IEnumerable<CompositionProjectedShadowCaster>
{
	readonly List<CompositionProjectedShadowCaster> _items = new List<CompositionProjectedShadowCaster>();

	internal CompositionProjectedShadowCasterCollection(Compositor compositor) : base(compositor)
	{
	}

	/// <summary>The most casters the layer draws a shadow for (the metadata gives no limit; Windows documents 3).</summary>
	public static int MaxRespectedCasters => 3;

	public int Count => _items.Count;

	internal IReadOnlyList<CompositionProjectedShadowCaster> Items => _items;

	void Attach(CompositionProjectedShadowCaster caster, int index)
	{
		if (caster == null)
			throw new ArgumentNullException(nameof(caster));
		int old = _items.IndexOf(caster);
		if (old >= 0)
		{
			_items.RemoveAt(old);
			if (old < index)
				index--;
		}
		else
		{
			caster.AddRenderParent(this);
		}
		_items.Insert(Math.Max(0, Math.Min(index, _items.Count)), caster);
		Invalidate();
	}

	int IndexOfReference(CompositionProjectedShadowCaster reference)
	{
		int index = _items.IndexOf(reference);
		if (index < 0)
			throw new ArgumentException("The reference caster is not in the collection.", nameof(reference));
		return index;
	}

	public void InsertAbove(CompositionProjectedShadowCaster newCaster, CompositionProjectedShadowCaster reference) =>
		Attach(newCaster, reference == null ? int.MaxValue : IndexOfReference(reference) + 1);

	public void InsertAtBottom(CompositionProjectedShadowCaster newCaster) => Attach(newCaster, 0);

	public void InsertAtTop(CompositionProjectedShadowCaster newCaster) => Attach(newCaster, int.MaxValue);

	public void InsertBelow(CompositionProjectedShadowCaster newCaster, CompositionProjectedShadowCaster reference) =>
		Attach(newCaster, reference == null ? 0 : IndexOfReference(reference));

	public void Remove(CompositionProjectedShadowCaster caster)
	{
		if (caster == null || !_items.Remove(caster))
			return;
		caster.RemoveRenderParent(this);
		Invalidate();
	}

	public void RemoveAll()
	{
		foreach (var caster in _items)
			caster.RemoveRenderParent(this);
		_items.Clear();
		Invalidate();
	}

	public IEnumerator<CompositionProjectedShadowCaster> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A visual that shows the projected shadows: <see cref="ReceivingVisual"/>.</summary>
public sealed class CompositionProjectedShadowReceiver : CompositionObject
{
	internal CompositionProjectedShadowReceiver(Compositor compositor) : base(compositor)
	{
		Define("ReceivingVisual", null);
	}

	public Visual ReceivingVisual { get => Get<Visual>("ReceivingVisual"); set => Set("ReceivingVisual", value); }
}

/// <summary>The receivers of a projected shadow, in no order; a receiver is in the collection once.</summary>
public sealed class CompositionProjectedShadowReceiverUnorderedCollection : CompositionObject,
	IEnumerable<CompositionProjectedShadowReceiver>
{
	readonly List<CompositionProjectedShadowReceiver> _items = new List<CompositionProjectedShadowReceiver>();

	internal CompositionProjectedShadowReceiverUnorderedCollection(Compositor compositor) : base(compositor)
	{
	}

	public int Count => _items.Count;

	public void Add(CompositionProjectedShadowReceiver value)
	{
		if (value == null)
			throw new ArgumentNullException(nameof(value));
		if (_items.Contains(value))
			return;
		_items.Add(value);
		value.AddRenderParent(this);
		Invalidate();
	}

	public void Remove(CompositionProjectedShadowReceiver value)
	{
		if (value == null || !_items.Remove(value))
			return;
		value.RemoveRenderParent(this);
		Invalidate();
	}

	public void RemoveAll()
	{
		foreach (var receiver in _items)
			receiver.RemoveRenderParent(this);
		_items.Clear();
		Invalidate();
	}

	public IEnumerator<CompositionProjectedShadowReceiver> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// The shadows <see cref="Casters"/> project, from the light <see cref="LightSource"/>, onto the visuals of
/// <see cref="Receivers"/>. A caster lies above a receiver by the difference of their Z offsets (the Z of a visual's
/// Offset, summed up the tree); the silhouette is projected along the light onto the receiver's plane (a distant light
/// along its direction, a point or spot light from its position; an ambient light casts nothing), blurred by the
/// height times <see cref="BlurRadiusMultiplier"/> between <see cref="MinBlurRadius"/> and <see cref="MaxBlurRadius"/>,
/// and drawn over the receiver's brush, clipped to the receiver, as black at half the light's intensity (at most 1).
/// The projected shadow has no property that attaches it to a visual: any receiver listed in a live shadow shows it.
/// The metadata gives no defaults; they are 0 for the multiplier and the minimum, unlimited for the maximum. Only
/// sprite visuals receive; offsets in the tree are followed, rotation and scale are not.
/// </summary>
public sealed class CompositionProjectedShadow : CompositionObject
{
	internal CompositionProjectedShadow(Compositor compositor) : base(compositor)
	{
		Define("BlurRadiusMultiplier", 0f);
		Define("LightSource", null);
		Define("MaxBlurRadius", float.MaxValue);
		Define("MinBlurRadius", 0f);
		Casters = new CompositionProjectedShadowCasterCollection(compositor);
		Receivers = new CompositionProjectedShadowReceiverUnorderedCollection(compositor);
		Casters.AddRenderParent(this);
		Receivers.AddRenderParent(this);
		ProjectedShadowRegistry.Add(this);
	}

	public float BlurRadiusMultiplier
	{
		get => Get<float>("BlurRadiusMultiplier");
		set => Set("BlurRadiusMultiplier", value);
	}

	public CompositionProjectedShadowCasterCollection Casters { get; }

	public CompositionLight LightSource { get => Get<CompositionLight>("LightSource"); set => Set("LightSource", value); }

	public float MaxBlurRadius { get => Get<float>("MaxBlurRadius"); set => Set("MaxBlurRadius", value); }

	public float MinBlurRadius { get => Get<float>("MinBlurRadius"); set => Set("MinBlurRadius", value); }

	public CompositionProjectedShadowReceiverUnorderedCollection Receivers { get; }

	bool _repainting;

	/// <summary>A change of the shadow repaints the trees of its receivers.</summary>
	internal override void Invalidate()
	{
		if (_repainting)
			return;
		_repainting = true;
		try
		{
			base.Invalidate();
			foreach (var receiver in Receivers.ToArray())
				receiver.ReceivingVisual?.Invalidate();
		}
		finally
		{
			_repainting = false;
		}
	}
}

static class ProjectedShadowRegistry
{
	static readonly List<WeakReference<CompositionProjectedShadow>> Shadows =
		new List<WeakReference<CompositionProjectedShadow>>();

	public static void Add(CompositionProjectedShadow shadow)
	{
		lock (Shadows)
		{
			Shadows.RemoveAll(w => !w.TryGetTarget(out _));
			Shadows.Add(new WeakReference<CompositionProjectedShadow>(shadow));
		}
	}

	/// <summary>The shadows that list the visual as a receiver.</summary>
	public static List<CompositionProjectedShadow> For(Visual receiver)
	{
		var result = new List<CompositionProjectedShadow>();
		lock (Shadows)
		{
			foreach (var weak in Shadows)
				if (weak.TryGetTarget(out var shadow) && shadow.Receivers.Any(r => ReferenceEquals(r.ReceivingVisual, receiver)))
					result.Add(shadow);
		}
		return result;
	}
}

public sealed partial class Compositor
{
	public CompositionProjectedShadow CreateProjectedShadow() => new CompositionProjectedShadow(this);

	public CompositionProjectedShadowCaster CreateProjectedShadowCaster() => new CompositionProjectedShadowCaster(this);

	public CompositionProjectedShadowReceiver CreateProjectedShadowReceiver() =>
		new CompositionProjectedShadowReceiver(this);
}

/// <summary>Draws the projected shadows of a receiving sprite.</summary>
static partial class CompositionRenderer
{
	[ThreadStatic]
	static int _shadowDepth;

	static void PaintProjectedShadows(Cairo.Context cr, SpriteVisual receiver, Vector2 size)
	{
		var shadows = ProjectedShadowRegistry.For(receiver);
		if (shadows.Count == 0 || _shadowDepth >= 2 || !AreaFits(size.X, size.Y, out int w, out int h))
			return;
		_shadowDepth++;
		try
		{
			foreach (var shadow in shadows)
			{
				var light = shadow.LightSource;
				if (light == null || !light.IsEnabled || light is AmbientLight)
					continue;
				var casters = shadow.Casters.Items;
				int first = Math.Max(0, casters.Count - CompositionProjectedShadowCasterCollection.MaxRespectedCasters);
				for (int i = first; i < casters.Count; i++)
					PaintProjectedShadow(cr, receiver, shadow, light, casters[i], size, w, h);
			}
		}
		finally
		{
			_shadowDepth--;
		}
	}

	static void PaintProjectedShadow(Cairo.Context cr, SpriteVisual receiver, CompositionProjectedShadow shadow,
		CompositionLight light, CompositionProjectedShadowCaster caster, Vector2 size, int w, int h)
	{
		var casting = caster.CastingVisual;
		if (casting == null || ReferenceEquals(casting, receiver) || !casting.IsVisible)
			return;
		var relative = LightRegistry.Origin(casting) - LightRegistry.Origin(receiver);
		float height = relative.Z;
		if (height <= 0)
			return;
		if (!Project(light, receiver, height, out var offset, out float scale, out var pivot, out float strength))
			return;

		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
		using (var ctx = new Cairo.Context(surface))
		{
			ctx.Translate(offset.X, offset.Y);
			ctx.Translate(pivot.X, pivot.Y);
			ctx.Scale(scale, scale);
			ctx.Translate(-pivot.X, -pivot.Y);
			ctx.Translate(relative.X, relative.Y);
			if (caster.Brush != null)
			{
				FillWithBrush(ctx, caster.Brush, casting.Size);
			}
			else
			{
				var anchor = casting.AnchorPoint;
				ctx.Translate(-(casting.Offset.X - anchor.X * casting.Size.X),
					-(casting.Offset.Y - anchor.Y * casting.Size.Y));
				PaintVisual(ctx, casting, size);
			}
		}
		var alpha = ReadAlpha(surface, w, h);
		float radius = Math.Max(shadow.MinBlurRadius, Math.Min(shadow.MaxBlurRadius, height * shadow.BlurRadiusMultiplier));
		if (radius > 0)
			ShadowBlur.Gaussian(alpha, w, h, radius / 2);
		WriteTinted(surface, alpha, w, h, global::Windows.UI.Color.FromArgb(255, 0, 0, 0), strength);
		surface.MarkDirty();
		cr.Save();
		cr.Rectangle(0, 0, size.X, size.Y);
		cr.Clip();
		cr.SetSource(surface, 0, 0);
		cr.Paint();
		cr.Restore();
	}

	/// <summary>
	/// How the silhouette of a caster at <paramref name="height"/> falls on the receiver's plane: a shift for a parallel
	/// light, a scale about the light's foot point for a light with a position.
	/// </summary>
	static bool Project(CompositionLight light, Visual receiver, float height, out Vector2 offset, out float scale,
		out Vector2 pivot, out float strength)
	{
		offset = Vector2.Zero;
		scale = 1f;
		pivot = Vector2.Zero;
		strength = 0f;
		switch (light)
		{
			case DistantLight distant:
			{
				var d = distant.Direction;
				if (d.Z >= 0)
					return false;
				offset = new Vector2(-height * d.X / d.Z, -height * d.Y / d.Z);
				strength = Math.Min(1f, Math.Max(0f, distant.Intensity)) * 0.5f;
				return true;
			}
			case PointLight point:
			{
				var position = point.Offset + CompositionLight.SpaceOffset(point.CoordinateSpace, receiver);
				if (position.Z <= height)
					return false;
				scale = position.Z / (position.Z - height);
				pivot = new Vector2(position.X, position.Y);
				strength = Math.Min(1f, Math.Max(0f, point.Intensity)) * 0.5f;
				return true;
			}
			case SpotLight spot:
			{
				var position = spot.Offset + CompositionLight.SpaceOffset(spot.CoordinateSpace, receiver);
				if (position.Z <= height)
					return false;
				scale = position.Z / (position.Z - height);
				pivot = new Vector2(position.X, position.Y);
				strength = Math.Min(1f, Math.Max(0f, spot.InnerConeIntensity)) * 0.5f;
				return true;
			}
			default:
				return false;
		}
	}
}
