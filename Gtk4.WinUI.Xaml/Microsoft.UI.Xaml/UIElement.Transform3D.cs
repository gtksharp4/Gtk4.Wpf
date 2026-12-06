using System;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Media3D;
using Windows.Foundation;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	// GTK's renderers need a perspective in a 3D matrix; a viewer this far away draws a parallel projection.
	const double ParallelDepth = 1e6;

	Transform3D? _transform3D;
	Action? _unwatchTransform3D;
	bool _transform3DLayoutHooked;

	/// <summary>The column-vector matrix (with the perspective) last computed for <see cref="Transform3D"/>; for tests.</summary>
	internal double[,]? Transform3DMatrix { get; set; }

	public static DependencyProperty Transform3DProperty { get; } = DependencyProperty.Register(
		nameof(Transform3D), typeof(Transform3D), typeof(UIElement), new PropertyMetadata(null!));

	/// <summary>
	/// A 3D transform drawn on the element, as a <c>matrix3d()</c> about its top-left corner (see
	/// <see cref="CompositeTransform3D"/> and <see cref="PerspectiveTransform3D"/>). It applies after
	/// <see cref="RenderTransform"/>. With a <see cref="Projection"/> too, the projection is applied outside it, about
	/// its own origin. Hit testing follows the untransformed element.
	/// </summary>
	public Transform3D Transform3D
	{
		get => (Transform3D)GetValue(Transform3DProperty);
		set => SetValue(Transform3DProperty, value);
	}

	void ApplyTransform3DToPeer(DependencyProperty dp, object? value)
	{
		if (dp != Transform3DProperty)
			return;
		_unwatchTransform3D?.Invoke();
		_unwatchTransform3D = null;
		_transform3D = (Transform3D?)value;
		if (_transform3D != null)
			_unwatchTransform3D = _transform3D.WatchWeak(this);
		if (_transform3D != null && !_transform3DLayoutHooked)
		{
			_transform3DLayoutHooked = true;
			Peer.LayoutUpdated += OnTransform3DLayoutUpdated;
		}
		else if (_transform3D == null && _transform3DLayoutHooked)
		{
			_transform3DLayoutHooked = false;
			Peer.LayoutUpdated -= OnTransform3DLayoutUpdated;
		}
		RefreshProjection();
		RefreshTransform3DSubtree(this);
	}

	// The vanishing point depends on the position and size of the perspective ancestor, which layout changes.
	void OnTransform3DLayoutUpdated(object? sender, EventArgs e) => RefreshProjection();

	/// <summary>The transform of this element changed (<paramref name="changed"/> is the one it carries).</summary>
	internal void OnTransform3DChanged(Transform3D changed)
	{
		RefreshProjection();
		if (changed is PerspectiveTransform3D)
			RefreshTransform3DSubtree(this);
	}

	// The descendants below a perspective carry it in their own matrices.
	static void RefreshTransform3DSubtree(UIElement root)
	{
		int count = VisualTreeHelper.GetChildrenCount(root);
		for (int i = 0; i < count; i++)
		{
			if (VisualTreeHelper.GetChild(root, i) is not UIElement child)
				continue;
			if (child._transform3D != null)
				child.RefreshProjection();
			RefreshTransform3DSubtree(child);
		}
	}

	/// <summary>The viewer of the nearest ancestor with a <see cref="PerspectiveTransform3D"/>, or null.</summary>
	(PerspectiveTransform3D Perspective, UIElement Owner)? FindPerspective()
	{
		for (var node = VisualTreeHelper.GetParent(this); node != null; node = VisualTreeHelper.GetParent(node))
			if (node is UIElement { _transform3D: PerspectiveTransform3D perspective } owner)
				return (perspective, owner);
		return null;
	}

	/// <summary>The matrix, its 2D map and the origin of the combined projection and 3D transform of the element.</summary>
	(string Transform3D, string Transform2D, string Origin) BuildTransform3D()
	{
		var local = _transform3D!.LocalMatrix();
		var viewer = local == null ? null : FindPerspective();
		var m = local ?? Transform3DMath.Identity();
		var flat = m;
		if (viewer is { Perspective: { Depth: > 0 } perspective } found)
		{
			// The vanishing point in the element's own coordinates.
			var size = found.Owner.RenderSize;
			var point = new Point(size.Width / 2 + perspective.OffsetX, size.Height / 2 + perspective.OffsetY);
			try
			{
				point = found.Owner.TransformToVisual(this).TransformPoint(point);
			}
			catch (ArgumentException)
			{
				// Not in the same tree yet: the vanishing point stays in the owner's coordinates.
			}
			var p = Transform3DMath.Multiply(Transform3DMath.Translate(point.X, point.Y, 0),
				Transform3DMath.Multiply(Transform3DMath.Perspective(perspective.Depth),
					Transform3DMath.Translate(-point.X, -point.Y, 0)));
			m = Transform3DMath.Multiply(p, m);
		}
		else if (local != null)
		{
			m = Transform3DMath.Multiply(Transform3DMath.Perspective(ParallelDepth), m);
		}
		Transform3DMatrix = local == null ? null : m;
		string transform3D = "none", transform2D = "none";
		if (local != null)
		{
			transform3D = Transform3DMath.ToCss(m);
			transform2D = Projection.Flat(flat[0, 0], flat[1, 0], flat[0, 1], flat[1, 1], flat[0, 3], flat[1, 3]);
		}
		string origin = "0% 0%";
		if (_projection != null)
		{
			// The projection works about its own origin: carry it to the top-left origin of the matrices.
			var (projection3D, projection2D, projectionOrigin) = _projection.ToCss();
			var (ox, oy) = OriginPixels(projectionOrigin);
			string to = $"translate3d({Projection.Px(ox)}, {Projection.Px(oy)}, 0px)";
			string back = $"translate3d({Projection.Px(-ox)}, {Projection.Px(-oy)}, 0px)";
			transform3D = $"{to} {projection3D} {back} {transform3D}";
			transform2D = $"translate({Projection.Px(ox)}, {Projection.Px(oy)}) {projection2D} "
				+ $"translate({Projection.Px(-ox)}, {Projection.Px(-oy)}) {transform2D}";
		}
		return (transform3D, transform2D, origin);
	}

	(double X, double Y) OriginPixels(string origin)
	{
		var parts = origin.Split(' ');
		var size = RenderSize;
		double Fraction(string part) => double.Parse(part.TrimEnd('%'), global::System.Globalization.CultureInfo.InvariantCulture) / 100;
		return (Fraction(parts[0]) * size.Width, Fraction(parts[1]) * size.Height);
	}
}
