using System;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public enum ScrollEventType
{
	SmallDecrement = 0,
	SmallIncrement = 1,
	LargeDecrement = 2,
	LargeIncrement = 3,
	ThumbPosition = 4,
	ThumbTrack = 5,
	First = 6,
	Last = 7,
	EndScroll = 8,
}

public enum ScrollingIndicatorMode
{
	None = 0,
	TouchIndicator = 1,
	MouseIndicator = 2,
}

public sealed class ScrollEventArgs : RoutedEventArgs
{
	public ScrollEventArgs()
	{
	}

	public double NewValue { get; internal set; }

	public ScrollEventType ScrollEventType { get; internal set; }
}

public delegate void ScrollEventHandler(object sender, ScrollEventArgs e);

/// <summary>
/// A scroll bar on the GTK scroll bar: the thumb spans <see cref="RangeBase.Minimum"/> to <see cref="RangeBase.Maximum"/>
/// plus <see cref="ViewportSize"/>. <see cref="Scroll"/> is raised for a change made by the user, with
/// ThumbTrack as its event type (the GTK scroll bar does not say whether an arrow, a page or the thumb moved it, so
/// the more specific types are not reported); a value set in code raises ValueChanged only.
/// <see cref="IndicatorMode"/> is stored: the GTK scroll bar has no touch-indicator form.
/// </summary>
public sealed class ScrollBar : RangeBase
{
	ScrollEventHandler? _scroll;

	public ScrollBar()
	{
		((ScrollBarPeer)Peer).UserScrolled += OnUserScrolled;
	}

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(ScrollBar), new PropertyMetadata(Orientation.Vertical));

	public static DependencyProperty ViewportSizeProperty { get; } = DependencyProperty.Register(
		nameof(ViewportSize), typeof(double), typeof(ScrollBar), new PropertyMetadata(0.0));

	public static DependencyProperty IndicatorModeProperty { get; } = DependencyProperty.Register(
		nameof(IndicatorMode), typeof(ScrollingIndicatorMode), typeof(ScrollBar),
		new PropertyMetadata(ScrollingIndicatorMode.MouseIndicator));

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	public double ViewportSize
	{
		get => (double)GetValue(ViewportSizeProperty);
		set => SetValue(ViewportSizeProperty, value);
	}

	public ScrollingIndicatorMode IndicatorMode
	{
		get => (ScrollingIndicatorMode)GetValue(IndicatorModeProperty);
		set => SetValue(IndicatorModeProperty, value);
	}

	public event ScrollEventHandler Scroll
	{
		add => _scroll += value;
		remove => _scroll -= value;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new ScrollBarPeer();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (ScrollBarPeer)Peer;
		if (dp == OrientationProperty)
			peer.Orientation = (Orientation)value! == Orientation.Vertical
				? WpfC.Orientation.Vertical : WpfC.Orientation.Horizontal;
		else if (dp == ViewportSizeProperty)
			peer.ViewportSize = (double)value!;
	}

	void OnUserScrolled(double value)
	{
		_scroll?.Invoke(this, new ScrollEventArgs
		{
			NewValue = value,
			ScrollEventType = ScrollEventType.ThumbTrack,
			OriginalSource = this,
		});
	}
}
