using System;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Media3D;
using Windows.Foundation;
using Wpf = System.Windows;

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
		{
			if (node is not UIElement { _transform3D: { } carried } owner)
				continue;
			// A 3D transform nearer than the perspective already carries it: GTK composes the nested matrices, so the
			// viewer is applied once, by the outermost one.
			return carried is PerspectiveTransform3D perspective ? (perspective, owner) : null;
		}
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
			if (LayoutOriginIn(found.Owner) is { } layoutOrigin)
				point = new Point(point.X - layoutOrigin.X, point.Y - layoutOrigin.Y);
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

	// The matrices work about the top-left corner, the render transform about its own origin: the shift is the offset
	// of one from the other.
	Wpf.Point RenderShiftOf3D()
	{
		var size = Peer.RenderSize;
		return new Wpf.Point(Peer.RenderTransformOrigin.X * size.Width, Peer.RenderTransformOrigin.Y * size.Height);
	}

	/// <summary>
	/// The position of the top-left corner of this element in <paramref name="owner"/>, from the managed layout (the
	/// slot each element was arranged into, its margin and alignment): GTK's own offsets already hold the 3D matrix
	/// this element applies, which would move the vanishing point by the transform it produces. Null when the owner is
	/// no ancestor.
	/// </summary>
	Point? LayoutOriginIn(UIElement owner)
	{
		double x = 0, y = 0;
		Wpf.Media.Visual? node = Peer;
		while (node != null && !ReferenceEquals(node, owner.Peer))
		{
			if (node is Wpf.FrameworkElement element)
			{
				var slot = element.ArrangeRect;
				var margin = element.Margin;
				double extraX = slot.Width - margin.Left - margin.Right - element.RenderSize.Width;
				double extraY = slot.Height - margin.Top - margin.Bottom - element.RenderSize.Height;
				x += slot.X + margin.Left + AlignedShift(element.HorizontalAlignment == Wpf.HorizontalAlignment.Center,
					element.HorizontalAlignment == Wpf.HorizontalAlignment.Right, extraX);
				y += slot.Y + margin.Top + AlignedShift(element.VerticalAlignment == Wpf.VerticalAlignment.Center,
					element.VerticalAlignment == Wpf.VerticalAlignment.Bottom, extraY);
			}
			node = Wpf.Media.VisualTreeHelper.GetParent(node) as Wpf.Media.Visual;
		}
		return node == null ? null : new Point(x, y);
	}

	static double AlignedShift(bool center, bool far, double extra) =>
		extra <= 0 ? 0 : center ? extra / 2 : far ? extra : 0;

	(double X, double Y) OriginPixels(string origin)
	{
		var parts = origin.Split(' ');
		var size = RenderSize;
		double Fraction(string part) => double.Parse(part.TrimEnd('%'), global::System.Globalization.CultureInfo.InvariantCulture) / 100;
		return (Fraction(parts[0]) * size.Width, Fraction(parts[1]) * size.Height);
	}
}
