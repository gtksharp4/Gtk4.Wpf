using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

public enum StretchDirection
{
	UpOnly = 0,
	DownOnly = 1,
	Both = 2,
}

/// <summary>
/// Scales one child to fill the available space. The child is measured at its natural size and drawn through a scale
/// transform on its GTK widget, so its layout size (<c>ActualWidth</c>, <c>ActualHeight</c>) stays natural while the
/// widget bounds are scaled. With a finite size on one axis only, Stretch Uniform, UniformToFill and Fill scale by
/// that axis. A stretched Viewbox centres the scaled child; UniformToFill content that is larger than the box is not
/// clipped (the layer has no clip for it).
/// </summary>
[Markup.ContentProperty(Name = "Child")]
public sealed class Viewbox : FrameworkElement
{
	readonly ScaleHost _host = new();

	public Viewbox()
	{
		_host.Center = true;
		_host.ScaleFor = ComputeScale;
	}

	public static DependencyProperty StretchProperty { get; } = DependencyProperty.Register(
		nameof(Stretch), typeof(Stretch), typeof(Viewbox), new PropertyMetadata(Stretch.Uniform));

	public static DependencyProperty StretchDirectionProperty { get; } = DependencyProperty.Register(
		nameof(StretchDirection), typeof(StretchDirection), typeof(Viewbox),
		new PropertyMetadata(StretchDirection.Both));

	public UIElement Child
	{
		get => _host.Child!;
		set
		{
			if (ReferenceEquals(_host.Child, value))
				return;
			ChildHost.Detach(_host.Child);
			Media.Animation.ThemeTransitionPlayer.FlushGhost(value);
			_host.Child = value;
			ChildHost.Attach(this, value);
		}
	}

	public Stretch Stretch
	{
		get => (Stretch)GetValue(StretchProperty);
		set => SetValue(StretchProperty, value);
	}

	public StretchDirection StretchDirection
	{
		get => (StretchDirection)GetValue(StretchDirectionProperty);
		set => SetValue(StretchDirectionProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => _host.Panel;

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		_host.Child != null ? new DependencyObject[] { _host.Child } : Array.Empty<DependencyObject>();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == StretchProperty || dp == StretchDirectionProperty)
			_host.Invalidate();
	}

	/// <summary>The scale of the child for a size: the rule of the WinUI Viewbox.</summary>
	(double X, double Y) ComputeScale(Wpf.Size available, Wpf.Size child)
	{
		double sx = 1, sy = 1;
		var stretch = Stretch;
		bool constrainedW = !double.IsPositiveInfinity(available.Width);
		bool constrainedH = !double.IsPositiveInfinity(available.Height);
		if (stretch != Stretch.None && (constrainedW || constrainedH))
		{
			sx = child.Width == 0 ? 0 : available.Width / child.Width;
			sy = child.Height == 0 ? 0 : available.Height / child.Height;
			if (!constrainedW)
				sx = sy;
			else if (!constrainedH)
				sy = sx;
			else if (stretch == Stretch.Uniform)
				sx = sy = Math.Min(sx, sy);
			else if (stretch == Stretch.UniformToFill)
				sx = sy = Math.Max(sx, sy);
			switch (StretchDirection)
			{
				case StretchDirection.UpOnly:
					sx = Math.Max(sx, 1);
					sy = Math.Max(sy, 1);
					break;
				case StretchDirection.DownOnly:
					sx = Math.Min(sx, 1);
					sy = Math.Min(sy, 1);
					break;
			}
		}
		return (sx, sy);
	}
}
