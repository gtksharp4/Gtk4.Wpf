using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using global::Windows.Graphics;

namespace Microsoft.UI.Composition;

/// <summary>
/// A 2D shape of a <see cref="ShapeVisual"/>. The shape transform is the <see cref="TransformMatrix"/>, then scale and
/// rotation about <see cref="CenterPoint"/>, then <see cref="Offset"/>.
/// </summary>
public class CompositionShape : CompositionObject
{
	internal CompositionShape(Compositor compositor) : base(compositor)
	{
		Define("CenterPoint", Vector2.Zero);
		Define("Offset", Vector2.Zero);
		Define("RotationAngle", 0f);
		Define("Scale", Vector2.One);
		Define("TransformMatrix", Matrix3x2.Identity);
	}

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

/// <summary>A shape that groups other shapes under one transform.</summary>
public sealed class CompositionContainerShape : CompositionShape
{
	internal CompositionContainerShape(Compositor compositor) : base(compositor)
	{
		Shapes = new CompositionShapeCollection(compositor, this);
	}

	public CompositionShapeCollection Shapes { get; }
}

/// <summary>
/// A shape that fills and strokes a geometry. Dashes are in units of the stroke thickness.
/// <see cref="IsStrokeNonScaling"/> is stored and the stroke scales with the shape.
/// </summary>
public sealed class CompositionSpriteShape : CompositionShape
{
	internal CompositionSpriteShape(Compositor compositor, CompositionGeometry? geometry) : base(compositor)
	{
		StrokeDashArray = new CompositionStrokeDashArray(compositor, this);
		Define("FillBrush", null);
		Define("Geometry", null);
		Define("IsStrokeNonScaling", false);
		Define("StrokeBrush", null);
		Define("StrokeDashCap", CompositionStrokeCap.Flat);
		Define("StrokeDashOffset", 0f);
		Define("StrokeEndCap", CompositionStrokeCap.Flat);
		Define("StrokeLineJoin", CompositionStrokeLineJoin.Miter);
		Define("StrokeMiterLimit", 1f);
		Define("StrokeStartCap", CompositionStrokeCap.Flat);
		Define("StrokeThickness", 1f);
		if (geometry != null)
			Assign("Geometry", geometry);
	}

	public CompositionBrush FillBrush { get => Get<CompositionBrush>("FillBrush"); set => Set("FillBrush", value); }

	public CompositionGeometry Geometry { get => Get<CompositionGeometry>("Geometry"); set => Set("Geometry", value); }

	public bool IsStrokeNonScaling { get => Get<bool>("IsStrokeNonScaling"); set => Set("IsStrokeNonScaling", value); }

	public CompositionBrush StrokeBrush { get => Get<CompositionBrush>("StrokeBrush"); set => Set("StrokeBrush", value); }

	public CompositionStrokeDashArray StrokeDashArray { get; }

	public CompositionStrokeCap StrokeDashCap
	{
		get => Get<CompositionStrokeCap>("StrokeDashCap");
		set => Set("StrokeDashCap", value);
	}

	public float StrokeDashOffset { get => Get<float>("StrokeDashOffset"); set => Set("StrokeDashOffset", value); }

	public CompositionStrokeCap StrokeEndCap
	{
		get => Get<CompositionStrokeCap>("StrokeEndCap");
		set => Set("StrokeEndCap", value);
	}

	public CompositionStrokeLineJoin StrokeLineJoin
	{
		get => Get<CompositionStrokeLineJoin>("StrokeLineJoin");
		set => Set("StrokeLineJoin", value);
	}

	public float StrokeMiterLimit { get => Get<float>("StrokeMiterLimit"); set => Set("StrokeMiterLimit", value); }

	public CompositionStrokeCap StrokeStartCap
	{
		get => Get<CompositionStrokeCap>("StrokeStartCap");
		set => Set("StrokeStartCap", value);
	}

	public float StrokeThickness { get => Get<float>("StrokeThickness"); set => Set("StrokeThickness", value); }
}

/// <summary>The shapes of a <see cref="ShapeVisual"/> or <see cref="CompositionContainerShape"/>, bottom first.</summary>
public sealed class CompositionShapeCollection : CompositionObject, IList<CompositionShape>
{
	readonly List<CompositionShape> _items = new List<CompositionShape>();
	readonly CompositionObject _owner;

	internal CompositionShapeCollection(Compositor compositor, CompositionObject owner) : base(compositor)
	{
		_owner = owner;
		AddRenderParent(owner);
	}

	internal IReadOnlyList<CompositionShape> Items => _items;

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public CompositionShape this[int index]
	{
		get => _items[index];
		set
		{
			if (value == null)
				throw new ArgumentNullException(nameof(value));
			_items[index].RemoveRenderParent(_owner);
			_items[index] = value;
			value.AddRenderParent(_owner);
			_owner.Invalidate();
		}
	}

	public int IndexOf(CompositionShape item) => _items.IndexOf(item);

	public void Insert(int index, CompositionShape item)
	{
		if (item == null)
			throw new ArgumentNullException(nameof(item));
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

	public void Add(CompositionShape item) => Insert(_items.Count, item);

	public void Clear()
	{
		foreach (var item in _items)
			item.RemoveRenderParent(_owner);
		_items.Clear();
		_owner.Invalidate();
	}

	public bool Contains(CompositionShape item) => _items.Contains(item);

	public void CopyTo(CompositionShape[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public bool Remove(CompositionShape item)
	{
		int index = _items.IndexOf(item);
		if (index < 0)
			return false;
		RemoveAt(index);
		return true;
	}

	public IEnumerator<CompositionShape> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>The dash pattern of a stroke: alternating dash and gap lengths, in stroke thicknesses.</summary>
public sealed class CompositionStrokeDashArray : CompositionObject, IList<float>
{
	readonly List<float> _items = new List<float>();
	readonly CompositionObject _owner;

	internal CompositionStrokeDashArray(Compositor compositor, CompositionObject owner) : base(compositor)
	{
		_owner = owner;
	}

	internal IReadOnlyList<float> Items => _items;

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public float this[int index]
	{
		get => _items[index];
		set
		{
			_items[index] = value;
			_owner.Invalidate();
		}
	}

	public int IndexOf(float item) => _items.IndexOf(item);

	public void Insert(int index, float item)
	{
		_items.Insert(index, item);
		_owner.Invalidate();
	}

	public void RemoveAt(int index)
	{
		_items.RemoveAt(index);
		_owner.Invalidate();
	}

	public void Add(float item) => Insert(_items.Count, item);

	public void Clear()
	{
		_items.Clear();
		_owner.Invalidate();
	}

	public bool Contains(float item) => _items.Contains(item);

	public void CopyTo(float[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public bool Remove(float item)
	{
		bool removed = _items.Remove(item);
		if (removed)
			_owner.Invalidate();
		return removed;
	}

	public IEnumerator<float> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// A geometry a shape fills and strokes. <see cref="TrimStart"/>, <see cref="TrimEnd"/> and <see cref="TrimOffset"/>
/// trim the stroke to a part of the outline (fractions of its length, the window wrapping past the end); the fill is
/// not trimmed.
/// </summary>
public class CompositionGeometry : CompositionObject
{
	internal CompositionGeometry(Compositor compositor) : base(compositor)
	{
		Define("TrimEnd", 1f);
		Define("TrimOffset", 0f);
		Define("TrimStart", 0f);
	}

	public float TrimEnd { get => Get<float>("TrimEnd"); set => Set("TrimEnd", value); }

	public float TrimOffset { get => Get<float>("TrimOffset"); set => Set("TrimOffset", value); }

	public float TrimStart { get => Get<float>("TrimStart"); set => Set("TrimStart", value); }
}

public sealed class CompositionEllipseGeometry : CompositionGeometry
{
	internal CompositionEllipseGeometry(Compositor compositor) : base(compositor)
	{
		Define("Center", Vector2.Zero);
		Define("Radius", Vector2.Zero);
	}

	public Vector2 Center { get => Get<Vector2>("Center"); set => Set("Center", value); }

	public Vector2 Radius { get => Get<Vector2>("Radius"); set => Set("Radius", value); }
}

public sealed class CompositionLineGeometry : CompositionGeometry
{
	internal CompositionLineGeometry(Compositor compositor) : base(compositor)
	{
		Define("End", Vector2.Zero);
		Define("Start", Vector2.Zero);
	}

	public Vector2 End { get => Get<Vector2>("End"); set => Set("End", value); }

	public Vector2 Start { get => Get<Vector2>("Start"); set => Set("Start", value); }
}

public sealed class CompositionRectangleGeometry : CompositionGeometry
{
	internal CompositionRectangleGeometry(Compositor compositor) : base(compositor)
	{
		Define("Offset", Vector2.Zero);
		Define("Size", Vector2.Zero);
	}

	public Vector2 Offset { get => Get<Vector2>("Offset"); set => Set("Offset", value); }

	public Vector2 Size { get => Get<Vector2>("Size"); set => Set("Size", value); }
}

public sealed class CompositionRoundedRectangleGeometry : CompositionGeometry
{
	internal CompositionRoundedRectangleGeometry(Compositor compositor) : base(compositor)
	{
		Define("CornerRadius", Vector2.Zero);
		Define("Offset", Vector2.Zero);
		Define("Size", Vector2.Zero);
	}

	public Vector2 CornerRadius { get => Get<Vector2>("CornerRadius"); set => Set("CornerRadius", value); }

	public Vector2 Offset { get => Get<Vector2>("Offset"); set => Set("Offset", value); }

	public Vector2 Size { get => Get<Vector2>("Size"); set => Set("Size", value); }
}

/// <summary>
/// A geometry drawn from a <see cref="CompositionPath"/>. Fallback: only the path of a geometry source the layer
/// itself makes is drawn; a path made from any other <see cref="IGeometrySource2D"/> (a custom source, a Win2D
/// geometry) draws nothing and raises no error.
/// </summary>
public sealed class CompositionPathGeometry : CompositionGeometry
{
	internal CompositionPathGeometry(Compositor compositor, CompositionPath? path) : base(compositor)
	{
		Define("Path", null);
		if (path != null)
			Assign("Path", path);
	}

	public CompositionPath Path { get => Get<CompositionPath>("Path"); set => Set("Path", value); }
}

/// <summary>
/// The outline of a path geometry. The source is a <see cref="IGeometrySource2D"/>. Only the layer's own sources
/// draw (the geometries of <c>Microsoft.UI.Xaml.Media</c>, through an internal factory); a path over any other source
/// (a custom source, a Win2D geometry) is accepted and draws nothing, because GTK has no way to read it.
/// </summary>
public sealed class CompositionPath
{
	public CompositionPath(IGeometrySource2D source)
	{
		Source = source ?? throw new ArgumentNullException(nameof(source));
	}

	internal IGeometrySource2D Source { get; }

	/// <summary>The path of a WinUI geometry, as it is when this is called.</summary>
	internal static CompositionPath FromGeometry(Microsoft.UI.Xaml.Media.Geometry geometry) =>
		new CompositionPath(new PeerGeometrySource(geometry.CreatePeerGeometry()));

	internal global::System.Windows.Media.Geometry? PeerGeometry => (Source as PeerGeometrySource)?.Geometry;
}

/// <summary>A geometry source backed by the engine's own geometry.</summary>
sealed class PeerGeometrySource : IGeometrySource2D
{
	public PeerGeometrySource(global::System.Windows.Media.Geometry geometry)
	{
		Geometry = geometry;
	}

	public global::System.Windows.Media.Geometry Geometry { get; }
}

/// <summary>Maps a region of the shape space of a <see cref="ShapeVisual"/> onto the visual.</summary>
public sealed class CompositionViewBox : CompositionObject
{
	internal CompositionViewBox(Compositor compositor) : base(compositor)
	{
		Define("HorizontalAlignmentRatio", 0.5f);
		Define("Offset", Vector2.Zero);
		Define("Size", Vector2.Zero);
		Define("Stretch", CompositionStretch.Uniform);
		Define("VerticalAlignmentRatio", 0.5f);
	}

	public float HorizontalAlignmentRatio
	{
		get => Get<float>("HorizontalAlignmentRatio");
		set => Set("HorizontalAlignmentRatio", value);
	}

	public Vector2 Offset { get => Get<Vector2>("Offset"); set => Set("Offset", value); }

	public Vector2 Size { get => Get<Vector2>("Size"); set => Set("Size", value); }

	public CompositionStretch Stretch { get => Get<CompositionStretch>("Stretch"); set => Set("Stretch", value); }

	public float VerticalAlignmentRatio
	{
		get => Get<float>("VerticalAlignmentRatio");
		set => Set("VerticalAlignmentRatio", value);
	}
}
