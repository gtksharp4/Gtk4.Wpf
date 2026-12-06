using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>
/// A node of the visual tree. The transform is applied in this order: <see cref="TransformMatrix"/>, scale, then
/// rotation (both about <see cref="CenterPoint"/>), then the placement at <see cref="Offset"/> less the
/// <see cref="AnchorPoint"/> (a fraction of the size). Depth is not modelled: the z component of the vector
/// properties, <see cref="Orientation"/>, <see cref="RotationAxis"/> and <see cref="ParentForTransform"/> are stored
/// and not drawn.
/// </summary>
public class Visual : CompositionObject
{
	internal Visual(Compositor compositor) : base(compositor)
	{
		Define("AnchorPoint", Vector2.Zero);
		Define("BackfaceVisibility", CompositionBackfaceVisibility.Inherit);
		Define("BorderMode", CompositionBorderMode.Inherit);
		Define("CenterPoint", Vector3.Zero);
		Define("Clip", null);
		Define("CompositeMode", CompositionCompositeMode.Inherit);
		Define("IsHitTestVisible", true);
		Define("IsPixelSnappingEnabled", false);
		Define("IsVisible", true);
		Define("Offset", Vector3.Zero);
		Define("Opacity", 1f);
		Define("Orientation", Quaternion.Identity);
		Define("ParentForTransform", null);
		Define("RelativeOffsetAdjustment", Vector3.Zero);
		Define("RelativeSizeAdjustment", Vector2.Zero);
		Define("RotationAngle", 0f);
		Define("RotationAxis", new Vector3(0, 0, 1));
		Define("Scale", Vector3.One);
		Define("Size", Vector2.Zero);
		Define("TransformMatrix", Matrix4x4.Identity);
	}

	/// <summary>The host widget that paints the tree, set on the root visual only.</summary>
	internal CompositionHost? Host { get; set; }

	public Vector2 AnchorPoint { get => Get<Vector2>("AnchorPoint"); set => Set("AnchorPoint", value); }

	public CompositionBackfaceVisibility BackfaceVisibility
	{
		get => Get<CompositionBackfaceVisibility>("BackfaceVisibility");
		set => Set("BackfaceVisibility", value);
	}

	public CompositionBorderMode BorderMode
	{
		get => Get<CompositionBorderMode>("BorderMode");
		set => Set("BorderMode", value);
	}

	public Vector3 CenterPoint { get => Get<Vector3>("CenterPoint"); set => Set("CenterPoint", value); }

	/// <summary>The clip of the visual and its children; the clip's own transform properties are not applied.</summary>
	public CompositionClip Clip { get => Get<CompositionClip>("Clip"); set => Set("Clip", value); }

	public CompositionCompositeMode CompositeMode
	{
		get => Get<CompositionCompositeMode>("CompositeMode");
		set => Set("CompositeMode", value);
	}

	public bool IsHitTestVisible { get => Get<bool>("IsHitTestVisible"); set => Set("IsHitTestVisible", value); }

	public bool IsPixelSnappingEnabled
	{
		get => Get<bool>("IsPixelSnappingEnabled");
		set => Set("IsPixelSnappingEnabled", value);
	}

	public bool IsVisible { get => Get<bool>("IsVisible"); set => Set("IsVisible", value); }

	public Vector3 Offset { get => Get<Vector3>("Offset"); set => Set("Offset", value); }

	public float Opacity { get => Get<float>("Opacity"); set => Set("Opacity", value); }

	public Quaternion Orientation { get => Get<Quaternion>("Orientation"); set => Set("Orientation", value); }

	public ContainerVisual Parent { get; internal set; } = null!;

	public Visual ParentForTransform { get => Get<Visual>("ParentForTransform"); set => Set("ParentForTransform", value); }

	public Vector3 RelativeOffsetAdjustment
	{
		get => Get<Vector3>("RelativeOffsetAdjustment");
		set => Set("RelativeOffsetAdjustment", value);
	}

	public Vector2 RelativeSizeAdjustment
	{
		get => Get<Vector2>("RelativeSizeAdjustment");
		set => Set("RelativeSizeAdjustment", value);
	}

	/// <summary>The rotation in radians.</summary>
	public float RotationAngle { get => Get<float>("RotationAngle"); set => Set("RotationAngle", value); }

	public float RotationAngleInDegrees
	{
		get => RotationAngle * 180f / (float)Math.PI;
		set => RotationAngle = value * (float)Math.PI / 180f;
	}

	public Vector3 RotationAxis { get => Get<Vector3>("RotationAxis"); set => Set("RotationAxis", value); }

	public Vector3 Scale { get => Get<Vector3>("Scale"); set => Set("Scale", value); }

	public Vector2 Size { get => Get<Vector2>("Size"); set => Set("Size", value); }

	public Matrix4x4 TransformMatrix { get => Get<Matrix4x4>("TransformMatrix"); set => Set("TransformMatrix", value); }

	internal override void Invalidate()
	{
		base.Invalidate();
		Host?.Invalidate();
	}

	/// <summary>The root of the tree the visual belongs to.</summary>
	internal Visual Root
	{
		get
		{
			var visual = this;
			while (visual.Parent != null)
				visual = visual.Parent;
			return visual;
		}
	}
}

/// <summary>A visual with children.</summary>
public class ContainerVisual : Visual
{
	internal ContainerVisual(Compositor compositor) : base(compositor)
	{
		Children = new VisualCollection(compositor, this);
	}

	public VisualCollection Children { get; }
}

/// <summary>A visual that paints its <see cref="Brush"/> over its size, then its children.</summary>
public sealed class SpriteVisual : ContainerVisual
{
	internal SpriteVisual(Compositor compositor) : base(compositor)
	{
		Define("Brush", null);
		Define("Shadow", null);
	}

	public CompositionBrush Brush { get => Get<CompositionBrush>("Brush"); set => Set("Brush", value); }

	/// <summary>The shadow the visual casts under its brush; only <see cref="DropShadow"/> is drawn.</summary>
	public CompositionShadow Shadow { get => Get<CompositionShadow>("Shadow"); set => Set("Shadow", value); }
}

/// <summary>A visual that paints vector shapes.</summary>
public sealed class ShapeVisual : ContainerVisual
{
	internal ShapeVisual(Compositor compositor) : base(compositor)
	{
		Shapes = new CompositionShapeCollection(compositor, this);
		Define("ViewBox", null);
	}

	public CompositionShapeCollection Shapes { get; }

	/// <summary>Maps a region of the shape space onto the visual and clips the shapes to the visual.</summary>
	public CompositionViewBox ViewBox { get => Get<CompositionViewBox>("ViewBox"); set => Set("ViewBox", value); }
}

/// <summary>The children of a <see cref="ContainerVisual"/>, bottom first.</summary>
public sealed class VisualCollection : CompositionObject, IEnumerable<Visual>
{
	readonly ContainerVisual _owner;
	readonly List<Visual> _items = new List<Visual>();

	internal VisualCollection(Compositor compositor, ContainerVisual owner) : base(compositor)
	{
		_owner = owner;
		AddRenderParent(owner);
	}

	internal IReadOnlyList<Visual> Items => _items;

	public int Count => _items.Count;

	void Attach(Visual child, int index)
	{
		if (child == null)
			throw new ArgumentNullException(nameof(child));
		for (var ancestor = _owner; ancestor != null; ancestor = ancestor.Parent)
			if (ReferenceEquals(ancestor, child))
				throw new ArgumentException("A visual cannot contain itself.", nameof(child));
		child.Parent?.Children.Detach(child);
		child.Host?.Detach(child);
		child.Parent = _owner;
		child.AddRenderParent(_owner);
		_items.Insert(Math.Min(index, _items.Count), child);
		_owner.Invalidate();
	}

	void Detach(Visual child)
	{
		if (!_items.Remove(child))
			return;
		child.Parent = null!;
		child.RemoveRenderParent(_owner);
		_owner.Invalidate();
	}

	public void InsertAbove(Visual newChild, Visual sibling)
	{
		if (sibling == null)
		{
			InsertAtTop(newChild);
			return;
		}
		int index = _items.IndexOf(sibling);
		if (index < 0)
			throw new ArgumentException("The sibling is not a child of the collection.", nameof(sibling));
		Attach(newChild, index + 1 - (_items.IndexOf(newChild) is var old && old >= 0 && old <= index ? 1 : 0));
	}

	public void InsertAtBottom(Visual newChild) => Attach(newChild, 0);

	public void InsertAtTop(Visual newChild) => Attach(newChild, int.MaxValue);

	public void InsertBelow(Visual newChild, Visual sibling)
	{
		if (sibling == null)
		{
			InsertAtBottom(newChild);
			return;
		}
		int index = _items.IndexOf(sibling);
		if (index < 0)
			throw new ArgumentException("The sibling is not a child of the collection.", nameof(sibling));
		Attach(newChild, index - (_items.IndexOf(newChild) is var old && old >= 0 && old < index ? 1 : 0));
	}

	public void Remove(Visual child) => Detach(child);

	public void RemoveAll()
	{
		foreach (var child in _items.ToArray())
			Detach(child);
	}

	public IEnumerator<Visual> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
