using System;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfS = System.Windows.Shapes;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// An icon drawn from a <see cref="Geometry"/>, filled with the Foreground (the text colour of the theme when there is
/// none) and stretched to the size the icon gets; without one it has the size of the geometry.
/// </summary>
public class PathIcon : IconElement
{
	Geometry? _watched;
	Action? _unwatch;

	public PathIcon()
	{
		ApplyFill();
	}

	public static DependencyProperty DataProperty { get; } = DependencyProperty.Register(
		nameof(Data), typeof(Geometry), typeof(PathIcon), new PropertyMetadata(null!));

	public Geometry Data
	{
		get => (Geometry)GetValue(DataProperty);
		set => SetValue(DataProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfS.Path
	{
		Stretch = global::System.Windows.Media.Stretch.Uniform,
		HorizontalAlignment = Wpf.HorizontalAlignment.Center,
		VerticalAlignment = Wpf.VerticalAlignment.Center,
	};

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ForegroundProperty)
			ApplyFill();
		else if (dp == DataProperty)
		{
			_unwatch?.Invoke();
			_watched = (Geometry?)value;
			_unwatch = _watched != null ? ChangeRelay.WatchWeak(_watched, this, p => p.RefreshData()) : null;
			RefreshData();
		}
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme)
	{
		base.OnActualThemeChangedCore(theme);
		if (!HasLocalValue(ForegroundProperty))
			ApplyFill();
	}

	void RefreshData() => ((WpfS.Path)Peer).Data = _watched?.CreatePeerGeometry()!;

	void ApplyFill()
	{
		if (Peer is not WpfS.Path path)
			return;
		var brush = Foreground;
		path.Fill = brush != null ? brush.ToWpf() : ThemeResources.TextBrush(ActualTheme)!;
	}
}

/// <summary>The source of a <see cref="PathIcon"/>.</summary>
public class PathIconSource : IconSource
{
	public PathIconSource()
	{
	}

	public static DependencyProperty DataProperty { get; } = DependencyProperty.Register(
		nameof(Data), typeof(Geometry), typeof(PathIconSource), new PropertyMetadata(null!));

	public Geometry Data
	{
		get => (Geometry)GetValue(DataProperty);
		set => SetValue(DataProperty, value);
	}
}
