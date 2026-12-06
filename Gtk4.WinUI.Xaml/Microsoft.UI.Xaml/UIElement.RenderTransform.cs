using System;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	public static DependencyProperty RenderTransformProperty { get; } = DependencyProperty.Register(
		nameof(RenderTransform), typeof(Transform), typeof(UIElement), new PropertyMetadata(null!));

	/// <summary>
	/// The transform drawn on the element, about <see cref="RenderTransformOrigin"/>. The WPF peer takes the
	/// transform's own peer, so a later change of the transform repaints the element.
	/// </summary>
	public Transform RenderTransform
	{
		get => (Transform)GetValue(RenderTransformProperty);
		set => SetValue(RenderTransformProperty, value);
	}

	/// <summary>The peer property that mirrors a media property (render transform) takes <paramref name="value"/>.</summary>
	void ApplyMediaToPeer(DependencyProperty dp, object? value)
	{
		if (dp == RenderTransformProperty)
		{
			NoteTransformAboutToChange();
			Peer.RenderTransform = (value as Transform)?.Peer;
			OnRenderTransformApplied();
		}
		ApplyProjectionToPeer(dp, value);
		ApplyTransform3DToPeer(dp, value);
	}

	/// <summary>
	/// The mapping from this element's coordinates to those of <paramref name="visual"/>, or to the root of the
	/// tree when it is null. Layout offsets and the render transforms of both chains are included.
	/// </summary>
	public GeneralTransform TransformToVisual(UIElement visual)
	{
		if (visual == null)
			return new MatrixTransform { Matrix = HostMatrix() };
		var toRoot = ToRootMatrix(Peer, out var root);
		var otherToRoot = ToRootMatrix(visual.Peer, out var otherRoot);
		if (!ReferenceEquals(root, otherRoot))
			throw new ArgumentException("The element is not in the same tree as this element.", nameof(visual));
		var result = otherToRoot.HasInverse ? Matrix.Multiply(toRoot, otherToRoot.Invert()) : toRoot;
		return new MatrixTransform { Matrix = result };
	}

	/// <summary>
	/// The matrix to host coordinates: those of the window content area, whose top-left corner is (0, 0). Without a
	/// window it is the matrix to the top of the tree.
	/// </summary>
	internal Matrix HostMatrix()
	{
		var toRoot = ToRootMatrix(Peer, out var root);
		if (XamlRoot?.Content is { } content && ReferenceEquals(content, this))
			return Matrix.Identity;
		if (XamlRoot?.Content is { } host)
		{
			var contentToRoot = ToRootMatrix(host.Peer, out var contentRoot);
			if (ReferenceEquals(root, contentRoot) && contentToRoot.HasInverse)
				return Matrix.Multiply(toRoot, contentToRoot.Invert());
		}
		return toRoot;
	}

	/// <summary>The matrix from <paramref name="start"/> to the top of its visual tree.</summary>
	internal static Matrix ToRootMatrix(WpfMedia.Visual start, out WpfMedia.Visual root)
	{
		var m = Matrix.Identity;
		var node = start;
		while (true)
		{
			m = Matrix.Multiply(m, OwnMatrix(node));
			if (WpfMedia.VisualTreeHelper.GetParent(node) is WpfMedia.Visual parent)
				node = parent;
			else
				break;
		}
		root = node;
		return m;
	}

	/// <summary>One node to its parent: the render transform about its origin, then the layout offset.</summary>
	static Matrix OwnMatrix(WpfMedia.Visual node)
	{
		var layout = node.ChildToParentMatrix();
		var offset = new Point(layout.OffsetX, layout.OffsetY);
		if (node is not Wpf.UIElement element || element.RenderTransform is not { } transform || transform.Value.IsIdentity)
			return new Matrix(layout.M11, layout.M12, layout.M21, layout.M22, layout.OffsetX, layout.OffsetY);
		var t = transform.Value;
		var linear = new Matrix(t.M11, t.M12, t.M21, t.M22, 0, 0);
		double ox = element.RenderTransformOrigin.X * element.RenderSize.Width;
		double oy = element.RenderTransformOrigin.Y * element.RenderSize.Height;
		var about = Matrix.Multiply(
			Matrix.Multiply(Matrix.Translation(-ox, -oy), new Matrix(t.M11, t.M12, t.M21, t.M22, t.OffsetX, t.OffsetY)),
			Matrix.Translation(ox, oy));
		var layoutOnly = LayoutOffset(element, offset, linear, about);
		return Matrix.Multiply(about, Matrix.Translation(layoutOnly.X, layoutOnly.Y));
	}

	/// <summary>
	/// The offset of a transformed element in its parent without the transform. Once GTK has applied the render
	/// transform as a CSS transform, the engine's offset (the parent-space position of the element's origin) already
	/// holds it; before that it does not. Which of the two holds is read from the position of two more points, and,
	/// for a transform without scale or rotation, assumed to be applied.
	/// </summary>
	static Point LayoutOffset(Wpf.UIElement element, Point reported, Matrix linear, Matrix about)
	{
		var withoutTransform = reported;
		var withTransformRemoved = new Point(reported.X - about.OffsetX, reported.Y - about.OffsetY);
		if (!element.IsWidgetCreated || !element.Widget.IsMapped
			|| Wpf.Media.VisualTreeHelper.GetParent(element) is not Wpf.UIElement parent || !parent.IsWidgetCreated)
			return withoutTransform;
		if (!TryParentPoint(element, parent, 1, 0, out var px) || !TryParentPoint(element, parent, 0, 1, out var py))
			return withoutTransform;
		var origin = reported;
		double[] seen = { px.X - origin.X, px.Y - origin.Y, py.X - origin.X, py.Y - origin.Y };
		double[] plain = { 1, 0, 0, 1 };
		double[] rotated = { linear.M11, linear.M12, linear.M21, linear.M22 };
		double toPlain = Distance(seen, plain), toRotated = Distance(seen, rotated);
		if (Math.Abs(toPlain - toRotated) > 1e-3)
			return toRotated < toPlain ? withTransformRemoved : withoutTransform;
		if (TryLayoutFromBaseline(element, reported, about, out var known))
			return known;
		// Otherwise nothing tells a translation-only transform that GTK has applied from one it has not yet:
		// assume the settled state, which holds from the first layout after the transform was set.
		return withTransformRemoved;
	}

	static bool TryParentPoint(Wpf.UIElement element, Wpf.UIElement parent, double x, double y, out Point result)
	{
		var local = new Graphene.Point();
		local.X = (float)x;
		local.Y = (float)y;
		bool ok = element.Widget.ComputePoint(parent.Widget, local, out var to);
		result = new Point(to.X, to.Y);
		return ok;
	}

	static double Distance(double[] a, double[] b)
	{
		double sum = 0;
		for (int i = 0; i < a.Length; i++)
			sum += Math.Abs(a[i] - b[i]);
		return sum;
	}

}
