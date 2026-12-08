using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>Paints an area.</summary>
public class CompositionBrush : CompositionObject
{
	internal CompositionBrush(Compositor compositor) : base(compositor)
	{
	}
}

/// <summary>A single colour.</summary>
public sealed class CompositionColorBrush : CompositionBrush
{
	internal CompositionColorBrush(Compositor compositor, Color color) : base(compositor)
	{
		Define("Color", color);
	}

	public Color Color { get => Get<Color>("Color"); set => Set("Color", value); }
}

public sealed class CompositionColorGradientStop : CompositionObject
{
	internal CompositionColorGradientStop(Compositor compositor, float offset, Color color) : base(compositor)
	{
		Define("Color", color);
		Define("Offset", offset);
	}

	public Color Color { get => Get<Color>("Color"); set => Set("Color", value); }

	public float Offset { get => Get<float>("Offset"); set => Set("Offset", value); }
}

/// <summary>The stops of a gradient; a change repaints the gradient.</summary>
public sealed class CompositionColorGradientStopCollection : IList<CompositionColorGradientStop>
{
	readonly List<CompositionColorGradientStop> _items = new List<CompositionColorGradientStop>();
	readonly CompositionObject _owner;

	internal CompositionColorGradientStopCollection(CompositionObject owner)
	{
		_owner = owner;
	}

	internal IReadOnlyList<CompositionColorGradientStop> Items => _items;

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public CompositionColorGradientStop this[int index]
	{
		get => _items[index];
		set
		{
			_items[index].RemoveRenderParent(_owner);
			_items[index] = value;
			value.AddRenderParent(_owner);
			_owner.Invalidate();
		}
	}

	public int IndexOf(CompositionColorGradientStop item) => _items.IndexOf(item);

	public void Insert(int index, CompositionColorGradientStop item)
	{
		_items.Insert(index, item);
		item.AddRenderParent(_owner);
		_owner.Invalidate();
	}

	public void RemoveAt(int index)
	{
		_items[index].RemoveRenderParent(_owner);
		_items.RemoveAt(index);
		_owner.Invalidate();
	}

	public void Add(CompositionColorGradientStop item) => Insert(_items.Count, item);

	public void Clear()
	{
		foreach (var item in _items)
			item.RemoveRenderParent(_owner);
		_items.Clear();
		_owner.Invalidate();
	}

	public bool Contains(CompositionColorGradientStop item) => _items.Contains(item);

	public void CopyTo(CompositionColorGradientStop[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public bool Remove(CompositionColorGradientStop item)
	{
		int index = _items.IndexOf(item);
		if (index < 0)
			return false;
		RemoveAt(index);
		return true;
	}

	public IEnumerator<CompositionColorGradientStop> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// A gradient brush. The transform properties (<see cref="AnchorPoint"/>, <see cref="CenterPoint"/>,
/// <see cref="Offset"/>, <see cref="RotationAngle"/>, <see cref="Scale"/>, <see cref="TransformMatrix"/>) are stored
/// and not applied; <see cref="InterpolationSpace"/> blends in sRGB.
/// </summary>
public class CompositionGradientBrush : CompositionBrush
{
	internal CompositionGradientBrush(Compositor compositor) : base(compositor)
	{
		ColorStops = new CompositionColorGradientStopCollection(this);
		Define("AnchorPoint", Vector2.Zero);
		Define("CenterPoint", Vector2.Zero);
		Define("ExtendMode", CompositionGradientExtendMode.Clamp);
		Define("InterpolationSpace", CompositionColorSpace.Auto);
		Define("MappingMode", CompositionMappingMode.Absolute);
		Define("Offset", Vector2.Zero);
		Define("RotationAngle", 0f);
		Define("Scale", Vector2.One);
		Define("TransformMatrix", Matrix3x2.Identity);
	}

	public Vector2 AnchorPoint { get => Get<Vector2>("AnchorPoint"); set => Set("AnchorPoint", value); }

	public Vector2 CenterPoint { get => Get<Vector2>("CenterPoint"); set => Set("CenterPoint", value); }

	public CompositionColorGradientStopCollection ColorStops { get; }

	public CompositionGradientExtendMode ExtendMode
	{
		get => Get<CompositionGradientExtendMode>("ExtendMode");
		set => Set("ExtendMode", value);
	}

	public CompositionColorSpace InterpolationSpace
	{
		get => Get<CompositionColorSpace>("InterpolationSpace");
		set => Set("InterpolationSpace", value);
	}

	/// <summary>Absolute: the points are pixels of the painted area. Relative: fractions of its size.</summary>
	public CompositionMappingMode MappingMode
	{
		get => Get<CompositionMappingMode>("MappingMode");
		set => Set("MappingMode", value);
	}

	public Vector2 Offset { get => Get<Vector2>("Offset"); set => Set("Offset", value); }

	public float RotationAngle { get => Get<float>("RotationAngle"); set => Set("RotationAngle", value); }

	public float RotationAngleInDegrees
	{
		get => RotationAngle * 180f / (float)Math.PI;
		set => RotationAngle = value * (float)Math.PI / 180f;
	}

	public Vector2 Scale { get => Get<Vector2>("Scale"); set => Set("Scale", value); }

	public Matrix3x2 TransformMatrix { get => Get<Matrix3x2>("TransformMatrix"); set => Set("TransformMatrix", value); }
}

public sealed class CompositionLinearGradientBrush : CompositionGradientBrush
{
	internal CompositionLinearGradientBrush(Compositor compositor) : base(compositor)
	{
		Define("EndPoint", new Vector2(1, 1));
		Define("StartPoint", Vector2.Zero);
	}

	public Vector2 EndPoint { get => Get<Vector2>("EndPoint"); set => Set("EndPoint", value); }

	public Vector2 StartPoint { get => Get<Vector2>("StartPoint"); set => Set("StartPoint", value); }
}

/// <summary>
/// A clip of a visual. Only <see cref="InsetClip"/> is applied; the transform properties are stored and not applied.
/// </summary>
public class CompositionClip : CompositionObject
{
	internal CompositionClip(Compositor compositor) : base(compositor)
	{
		Define("AnchorPoint", Vector2.Zero);
		Define("CenterPoint", Vector2.Zero);
		Define("Offset", Vector2.Zero);
		Define("RotationAngle", 0f);
		Define("Scale", Vector2.One);
		Define("TransformMatrix", Matrix3x2.Identity);
	}

	public Vector2 AnchorPoint { get => Get<Vector2>("AnchorPoint"); set => Set("AnchorPoint", value); }

	public Vector2 CenterPoint { get => Get<Vector2>("CenterPoint"); set => Set("CenterPoint", value); }

	public Vector2 Offset { get => Get<Vector2>("Offset"); set => Set("Offset", value); }

	public float RotationAngle { get => Get<float>("RotationAngle"); set => Set("RotationAngle", value); }

	public float RotationAngleInDegrees
	{
		get => RotationAngle * 180f / (float)Math.PI;
		set => RotationAngle = value * (float)Math.PI / 180f;
	}

	public Vector2 Scale { get => Get<Vector2>("Scale"); set => Set("Scale", value); }

	public Matrix3x2 TransformMatrix { get => Get<Matrix3x2>("TransformMatrix"); set => Set("TransformMatrix", value); }
}

/// <summary>Clips a visual to its size less the four insets.</summary>
public sealed class InsetClip : CompositionClip
{
	internal InsetClip(Compositor compositor, float left, float top, float right, float bottom) : base(compositor)
	{
		Define("LeftInset", left);
		Define("TopInset", top);
		Define("RightInset", right);
		Define("BottomInset", bottom);
	}

	public float BottomInset { get => Get<float>("BottomInset"); set => Set("BottomInset", value); }

	public float LeftInset { get => Get<float>("LeftInset"); set => Set("LeftInset", value); }

	public float RightInset { get => Get<float>("RightInset"); set => Set("RightInset", value); }

	public float TopInset { get => Get<float>("TopInset"); set => Set("TopInset", value); }
}
