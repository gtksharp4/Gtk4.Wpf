using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A panel that places each child relative to its siblings (by element or <c>x:Name</c>) or to the panel's edges, with
/// the attached properties of WinUI. A child with both a left and a right edge (or a top and a bottom edge) is
/// stretched between them, one with a single edge keeps its desired size, and one with no constraint sits at the
/// panel's top-left. Children are solved in dependency order; a circular dependency throws
/// <see cref="InvalidOperationException"/> from layout. The GTK widgets are placed at the arranged rectangles.
/// </summary>
public partial class RelativePanel : Panel
{
	public RelativePanel()
	{
		var host = (HostedPanel)Peer;
		host.Measurer = MeasureLayout;
		host.Arranger = ArrangeLayout;
	}

	public static DependencyProperty LeftOfProperty { get; } = Ref("LeftOf");

	public static DependencyProperty AboveProperty { get; } = Ref("Above");

	public static DependencyProperty RightOfProperty { get; } = Ref("RightOf");

	public static DependencyProperty BelowProperty { get; } = Ref("Below");

	public static DependencyProperty AlignHorizontalCenterWithProperty { get; } = Ref("AlignHorizontalCenterWith");

	public static DependencyProperty AlignVerticalCenterWithProperty { get; } = Ref("AlignVerticalCenterWith");

	public static DependencyProperty AlignLeftWithProperty { get; } = Ref("AlignLeftWith");

	public static DependencyProperty AlignTopWithProperty { get; } = Ref("AlignTopWith");

	public static DependencyProperty AlignRightWithProperty { get; } = Ref("AlignRightWith");

	public static DependencyProperty AlignBottomWithProperty { get; } = Ref("AlignBottomWith");

	public static DependencyProperty AlignLeftWithPanelProperty { get; } = Flag("AlignLeftWithPanel");

	public static DependencyProperty AlignTopWithPanelProperty { get; } = Flag("AlignTopWithPanel");

	public static DependencyProperty AlignRightWithPanelProperty { get; } = Flag("AlignRightWithPanel");

	public static DependencyProperty AlignBottomWithPanelProperty { get; } = Flag("AlignBottomWithPanel");

	public static DependencyProperty AlignHorizontalCenterWithPanelProperty { get; } =
		Flag("AlignHorizontalCenterWithPanel");

	public static DependencyProperty AlignVerticalCenterWithPanelProperty { get; } =
		Flag("AlignVerticalCenterWithPanel");

	public static DependencyProperty BackgroundSizingProperty { get; } = DependencyProperty.Register(
		nameof(BackgroundSizing), typeof(BackgroundSizing), typeof(RelativePanel),
		new PropertyMetadata(BackgroundSizing.InnerBorderEdge));

	public static DependencyProperty BorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(BorderBrush), typeof(Brush), typeof(RelativePanel), new PropertyMetadata(null!));

	public static DependencyProperty BorderThicknessProperty { get; } = DependencyProperty.Register(
		nameof(BorderThickness), typeof(Thickness), typeof(RelativePanel), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty CornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(CornerRadius), typeof(CornerRadius), typeof(RelativePanel), new PropertyMetadata(default(CornerRadius)));

	public static DependencyProperty PaddingProperty { get; } = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(RelativePanel), new PropertyMetadata(default(Thickness)));

	public BackgroundSizing BackgroundSizing
	{
		get => (BackgroundSizing)GetValue(BackgroundSizingProperty);
		set => SetValue(BackgroundSizingProperty, value);
	}

	public Brush BorderBrush
	{
		get => (Brush)GetValue(BorderBrushProperty);
		set => SetValue(BorderBrushProperty, value);
	}

	public Thickness BorderThickness
	{
		get => (Thickness)GetValue(BorderThicknessProperty);
		set => SetValue(BorderThicknessProperty, value);
	}

	public CornerRadius CornerRadius
	{
		get => (CornerRadius)GetValue(CornerRadiusProperty);
		set => SetValue(CornerRadiusProperty, value);
	}

	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}

	public static object GetLeftOf(UIElement element) => Get(element, LeftOfProperty);

	public static void SetLeftOf(UIElement element, object value) => Set(element, LeftOfProperty, value);

	public static object GetAbove(UIElement element) => Get(element, AboveProperty);

	public static void SetAbove(UIElement element, object value) => Set(element, AboveProperty, value);

	public static object GetRightOf(UIElement element) => Get(element, RightOfProperty);

	public static void SetRightOf(UIElement element, object value) => Set(element, RightOfProperty, value);

	public static object GetBelow(UIElement element) => Get(element, BelowProperty);

	public static void SetBelow(UIElement element, object value) => Set(element, BelowProperty, value);

	public static object GetAlignHorizontalCenterWith(UIElement element) =>
		Get(element, AlignHorizontalCenterWithProperty);

	public static void SetAlignHorizontalCenterWith(UIElement element, object value) =>
		Set(element, AlignHorizontalCenterWithProperty, value);

	public static object GetAlignVerticalCenterWith(UIElement element) => Get(element, AlignVerticalCenterWithProperty);

	public static void SetAlignVerticalCenterWith(UIElement element, object value) =>
		Set(element, AlignVerticalCenterWithProperty, value);

	public static object GetAlignLeftWith(UIElement element) => Get(element, AlignLeftWithProperty);

	public static void SetAlignLeftWith(UIElement element, object value) => Set(element, AlignLeftWithProperty, value);

	public static object GetAlignTopWith(UIElement element) => Get(element, AlignTopWithProperty);

	public static void SetAlignTopWith(UIElement element, object value) => Set(element, AlignTopWithProperty, value);

	public static object GetAlignRightWith(UIElement element) => Get(element, AlignRightWithProperty);

	public static void SetAlignRightWith(UIElement element, object value) => Set(element, AlignRightWithProperty, value);

	public static object GetAlignBottomWith(UIElement element) => Get(element, AlignBottomWithProperty);

	public static void SetAlignBottomWith(UIElement element, object value) =>
		Set(element, AlignBottomWithProperty, value);

	public static bool GetAlignLeftWithPanel(UIElement element) => (bool)Check(element).GetValue(AlignLeftWithPanelProperty);

	public static void SetAlignLeftWithPanel(UIElement element, bool value) =>
		Set(element, AlignLeftWithPanelProperty, value);

	public static bool GetAlignTopWithPanel(UIElement element) => (bool)Check(element).GetValue(AlignTopWithPanelProperty);

	public static void SetAlignTopWithPanel(UIElement element, bool value) =>
		Set(element, AlignTopWithPanelProperty, value);

	public static bool GetAlignRightWithPanel(UIElement element) =>
		(bool)Check(element).GetValue(AlignRightWithPanelProperty);

	public static void SetAlignRightWithPanel(UIElement element, bool value) =>
		Set(element, AlignRightWithPanelProperty, value);

	public static bool GetAlignBottomWithPanel(UIElement element) =>
		(bool)Check(element).GetValue(AlignBottomWithPanelProperty);

	public static void SetAlignBottomWithPanel(UIElement element, bool value) =>
		Set(element, AlignBottomWithPanelProperty, value);

	public static bool GetAlignHorizontalCenterWithPanel(UIElement element) =>
		(bool)Check(element).GetValue(AlignHorizontalCenterWithPanelProperty);

	public static void SetAlignHorizontalCenterWithPanel(UIElement element, bool value) =>
		Set(element, AlignHorizontalCenterWithPanelProperty, value);

	public static bool GetAlignVerticalCenterWithPanel(UIElement element) =>
		(bool)Check(element).GetValue(AlignVerticalCenterWithPanelProperty);

	public static void SetAlignVerticalCenterWithPanel(UIElement element, bool value) =>
		Set(element, AlignVerticalCenterWithPanelProperty, value);

	internal override Wpf.FrameworkElement CreatePeer() => new HostedPanel();

	internal override void OnChildrenChanged() => ((HostedPanel)Peer).InvalidateHost();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == BorderBrushProperty || dp == BorderThicknessProperty || dp == CornerRadiusProperty)
			((HostedPanel)Peer).SetBorder(PanelBorder.Css(BorderBrush, BorderThickness, CornerRadius));
		if (dp == PaddingProperty || dp == BorderThicknessProperty)
			((HostedPanel)Peer).InvalidateHost();
	}

	static DependencyProperty Ref(string name) => DependencyProperty.RegisterAttached(
		name, typeof(object), typeof(RelativePanel), new PropertyMetadata(null!, OnConstraintChanged));

	static DependencyProperty Flag(string name) => DependencyProperty.RegisterAttached(
		name, typeof(bool), typeof(RelativePanel), new PropertyMetadata(false, OnConstraintChanged));

	static UIElement Check(UIElement element) => element ?? throw new ArgumentNullException(nameof(element));

	static object Get(UIElement element, DependencyProperty dp) => Check(element).GetValue(dp);

	static void Set(UIElement element, DependencyProperty dp, object value) => Check(element).SetValue(dp, value);

	static void OnConstraintChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is FrameworkElement { ParentCore: RelativePanel panel })
			((HostedPanel)panel.Peer).InvalidateHost();
	}

	Thickness Inset => new Thickness(Padding.Left + BorderThickness.Left, Padding.Top + BorderThickness.Top,
		Padding.Right + BorderThickness.Right, Padding.Bottom + BorderThickness.Bottom);

	Wpf.Size MeasureLayout(Wpf.Size available)
	{
		var inset = Inset;
		double padW = inset.Left + inset.Right, padH = inset.Top + inset.Bottom;
		var rects = Solve(Deflate(available.Width, padW), Deflate(available.Height, padH), arrange: false);
		double right = 0, bottom = 0;
		foreach (var rect in rects.Values)
		{
			right = Math.Max(right, rect.X + rect.Width);
			bottom = Math.Max(bottom, rect.Y + rect.Height);
		}
		return new Wpf.Size(right + padW, bottom + padH);
	}

	Wpf.Size ArrangeLayout(Wpf.Size final)
	{
		var inset = Inset;
		double innerW = Math.Max(0, final.Width - inset.Left - inset.Right);
		double innerH = Math.Max(0, final.Height - inset.Top - inset.Bottom);
		foreach (var (child, rect) in Solve(innerW, innerH, arrange: true))
			child.Arrange(new Rect(rect.X + inset.Left, rect.Y + inset.Top, rect.Width, rect.Height));
		return final;
	}

	static double Deflate(double available, double by) =>
		double.IsPositiveInfinity(available) ? available : Math.Max(0, available - by);

	/// <summary>The rectangles of the children (relative to the content origin) in dependency order.</summary>
	Dictionary<UIElement, Rect> Solve(double panelWidth, double panelHeight, bool arrange)
	{
		var rects = new Dictionary<UIElement, Rect>();
		bool knownW = !double.IsPositiveInfinity(panelWidth), knownH = !double.IsPositiveInfinity(panelHeight);
		foreach (var child in Order())
		{
			var (left, right, centerX) = Edges(child, rects, AlignLeftWithProperty, RightOfProperty,
				AlignRightWithProperty, LeftOfProperty, AlignHorizontalCenterWithProperty, true,
				GetAlignLeftWithPanel(child), GetAlignRightWithPanel(child),
				GetAlignHorizontalCenterWithPanel(child), panelWidth, knownW, r => r.X, r => r.X + r.Width);
			var (top, bottom, centerY) = Edges(child, rects, AlignTopWithProperty, BelowProperty,
				AlignBottomWithProperty, AboveProperty, AlignVerticalCenterWithProperty, false,
				GetAlignTopWithPanel(child), GetAlignBottomWithPanel(child),
				GetAlignVerticalCenterWithPanel(child), panelHeight, knownH, r => r.Y, r => r.Y + r.Height);
			child.Measure(new Size(Extent(left, right, centerX, panelWidth, knownW),
				Extent(top, bottom, centerY, panelHeight, knownH)));
			var desired = child.DesiredSize;
			var (x, w) = Place(left, right, centerX, desired.Width);
			var (y, h) = Place(top, bottom, centerY, desired.Height);
			rects[child] = new Rect(x, y, w, h);
		}
		return rects;
	}

	// The left (or top) edge, right (or bottom) edge and centre of a child on one axis; NaN where unconstrained.
	(double Near, double Far, double Center) Edges(UIElement child, Dictionary<UIElement, Rect> rects,
		DependencyProperty alignNear, DependencyProperty after, DependencyProperty alignFar, DependencyProperty before,
		DependencyProperty alignCenter, bool horizontal, bool nearPanel, bool farPanel, bool centerPanel,
		double panelSize, bool panelKnown, Func<Rect, double> near, Func<Rect, double> far)
	{
		double n = double.NaN, f = double.NaN, c = double.NaN;
		if (Target(child, alignNear, rects) is { } a)
			n = near(a);
		if (Target(child, after, rects) is { } b)
			n = far(b);
		if (nearPanel)
			n = 0;
		if (Target(child, alignFar, rects) is { } d)
			f = far(d);
		if (Target(child, before, rects) is { } e)
			f = near(e);
		if (farPanel && panelKnown)
			f = panelSize;
		if (Target(child, alignCenter, rects) is { } g)
			c = (near(g) + far(g)) / 2;
		if (centerPanel && panelKnown)
			c = panelSize / 2;
		return (n, f, c);
	}

	static double Extent(double near, double far, double center, double panel, bool panelKnown)
	{
		if (!double.IsNaN(near) && !double.IsNaN(far))
			return Math.Max(0, far - near);
		if (!double.IsNaN(near))
			return panelKnown ? Math.Max(0, panel - near) : double.PositiveInfinity;
		if (!double.IsNaN(far))
			return Math.Max(0, far);
		return panelKnown ? panel : double.PositiveInfinity;
	}

	static (double Start, double Length) Place(double near, double far, double center, double desired)
	{
		if (!double.IsNaN(near) && !double.IsNaN(far))
			return (near, Math.Max(0, far - near));
		if (!double.IsNaN(near))
			return (near, desired);
		if (!double.IsNaN(far))
			return (far - desired, desired);
		if (!double.IsNaN(center))
			return (center - desired / 2, desired);
		return (0, desired);
	}

	Rect? Target(UIElement child, DependencyProperty dp, Dictionary<UIElement, Rect> rects)
	{
		var target = Resolve(child.GetValue(dp));
		return target != null && rects.TryGetValue(target, out var rect) ? rect : null;
	}

	UIElement? Resolve(object? reference)
	{
		if (reference is UIElement element)
			return Children.Contains(element) ? element : null;
		if (reference is string name && name.Length > 0)
			foreach (var child in Children)
				if (child is FrameworkElement fe && fe.Name == name)
					return child;
		return null;
	}

	static readonly DependencyProperty[] References =
	{
		LeftOfProperty, AboveProperty, RightOfProperty, BelowProperty, AlignHorizontalCenterWithProperty,
		AlignVerticalCenterWithProperty, AlignLeftWithProperty, AlignTopWithProperty, AlignRightWithProperty,
		AlignBottomWithProperty,
	};

	// A depth-first order in which each child follows the children it refers to; a cycle is an error.
	List<UIElement> Order()
	{
		var order = new List<UIElement>();
		var state = new Dictionary<UIElement, int>();
		void Visit(UIElement child)
		{
			if (state.TryGetValue(child, out int s))
			{
				if (s == 1)
					throw new InvalidOperationException("RelativePanel: circular dependency detected between children.");
				return;
			}
			state[child] = 1;
			foreach (var dp in References)
				if (Resolve(child.GetValue(dp)) is { } dependency)
					Visit(dependency);
			state[child] = 2;
			order.Add(child);
		}
		foreach (var child in Children)
			Visit(child);
		return order;
	}
}
