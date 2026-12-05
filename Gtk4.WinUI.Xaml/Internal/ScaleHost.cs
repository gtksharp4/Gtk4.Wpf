using System;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>
/// A layout host for one child that is drawn scaled: the child is measured at its natural size, the scale comes from
/// <see cref="ScaleFor"/>, and the desired size of the host is the scaled size. The child widget keeps its natural
/// allocation and GTK draws it (and routes pointer events to it) through a scale transform, so the layout size of the
/// child never changes. Used by Viewbox and by the zoom of ScrollView.
/// </summary>
sealed class ScaleHost
{
	UIElement? _child;
	Wpf.Size _childSize;
	Wpf.Size _slot;

	public ScaleHost()
	{
		Panel = new HostedPanel
		{
			Measurer = Measure,
			Arranger = Arrange,
			Allocator = Allocate,
		};
	}

	public HostedPanel Panel { get; }

	/// <summary>The scale on each axis for an available (or final) size and the natural size of the child.</summary>
	public Func<Wpf.Size, Wpf.Size, (double X, double Y)> ScaleFor { get; set; } = (_, _) => (1, 1);

	/// <summary>True to centre the scaled child in a larger final size, false to keep it at the top-left corner.</summary>
	public bool Center { get; set; }

	/// <summary>The size the child is measured with, for the available size and the current scale.</summary>
	public Func<Wpf.Size, (double X, double Y), Wpf.Size> MeasureConstraint { get; set; } =
		(_, _) => new Wpf.Size(double.PositiveInfinity, double.PositiveInfinity);

	/// <summary>The slot (unscaled) the child is arranged in, for the final size, the scale and its natural size.</summary>
	public Func<Wpf.Size, (double X, double Y), Wpf.Size, Wpf.Size> SlotFor { get; set; } = (_, _, natural) => natural;

	/// <summary>The scale used by the last layout.</summary>
	public (double X, double Y) Scale { get; set; } = (1, 1);

	public UIElement? Child
	{
		get => _child;
		set
		{
			if (ReferenceEquals(_child, value))
				return;
			if (_child != null)
				Panel.Children.Remove(_child.Peer);
			_child = value;
			if (value != null)
				Panel.Children.Add(value.Peer);
			Invalidate();
		}
	}

	public void Invalidate() => Panel.InvalidateHost();

	Wpf.Size Measure(Wpf.Size available)
	{
		if (_child == null)
			return default;
		var limit = MeasureConstraint(available, Scale);
		_child.Measure(new Size(limit.Width, limit.Height));
		var desired = _child.DesiredSize;
		_childSize = new Wpf.Size(desired.Width, desired.Height);
		Scale = ScaleFor(available, _childSize);
		return new Wpf.Size(_childSize.Width * Scale.X, _childSize.Height * Scale.Y);
	}

	Wpf.Size Arrange(Wpf.Size final)
	{
		if (_child == null)
			return final;
		Scale = ScaleFor(final, _childSize);
		_slot = SlotFor(final, Scale, _childSize);
		_child.Arrange(new Rect(0, 0, _slot.Width, _slot.Height));
		return final;
	}

	void Allocate(int width, int height)
	{
		if (_child == null || !_child.Peer.HasBackingWidget || !_child.Peer.Widget.Visible)
			return;
		var (sx, sy) = Scale;
		int w = (int)Math.Round(_slot.Width), h = (int)Math.Round(_slot.Height);
		double x = Center ? Math.Max(0, (width - w * sx) / 2) : 0;
		double y = Center ? Math.Max(0, (height - h * sy) / 2) : 0;
		var origin = new Graphene.Point().Init((float)x, (float)y);
		var transform = new Gsk.Transform().Translate(origin).Scale((float)sx, (float)sy);
		_child.Peer.Widget.Allocate(w, h, -1, transform);
	}
}
