using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public enum BackgroundSizing
{
	InnerBorderEdge = 0,
	OuterBorderEdge = 1,
}

[Markup.ContentProperty(Name = "Child")]
public sealed partial class Border : FrameworkElement
{
	UIElement? _child;

	public Border()
	{
	}

	public static DependencyProperty BackgroundProperty { get; } = DependencyProperty.Register(
		nameof(Background), typeof(Brush), typeof(Border), new PropertyMetadata(null!));

	public static DependencyProperty BorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(BorderBrush), typeof(Brush), typeof(Border), new PropertyMetadata(null!));

	public static DependencyProperty BorderThicknessProperty { get; } = DependencyProperty.Register(
		nameof(BorderThickness), typeof(Thickness), typeof(Border), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty CornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(CornerRadius), typeof(CornerRadius), typeof(Border), new PropertyMetadata(default(CornerRadius)));

	public static DependencyProperty PaddingProperty { get; } = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(Border), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty BackgroundSizingProperty { get; } = DependencyProperty.Register(
		nameof(BackgroundSizing), typeof(BackgroundSizing), typeof(Border),
		new PropertyMetadata(BackgroundSizing.InnerBorderEdge));

	public Brush Background
	{
		get => (Brush)GetValue(BackgroundProperty);
		set => SetValue(BackgroundProperty, value);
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

	/// <summary>Stored only: the peer always paints the background under the border (OuterBorderEdge).</summary>
	public BackgroundSizing BackgroundSizing
	{
		get => (BackgroundSizing)GetValue(BackgroundSizingProperty);
		set => SetValue(BackgroundSizingProperty, value);
	}

	public UIElement Child
	{
		get => _child!;
		set
		{
			if (ReferenceEquals(_child, value))
				return;
			ChildHost.Detach(_child);
			Media.Animation.ThemeTransitionPlayer.FlushGhost(value);
			_child = value;
			((WpfC.Border)Peer).Child = value?.Peer;
			ChildHost.Attach(this, value);
			Media.Animation.ThemeTransitionPlayer.OnChildSet(this, value, ChildTransitions);
		}
	}

	internal override Wpf.FrameworkElement CreatePeer() => new PaddedBorder();

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		_child != null ? new DependencyObject[] { _child } : Array.Empty<DependencyObject>();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (WpfC.Border)Peer;
		if (dp == BackgroundProperty) peer.Background = ((Brush?)value).ToWpf();
		else if (dp == BorderBrushProperty) peer.BorderBrush = ((Brush?)value).ToWpf();
		else if (dp == BorderThicknessProperty) peer.BorderThickness = ((Thickness)value!).ToWpf();
		else if (dp == CornerRadiusProperty) peer.CornerRadius = ((CornerRadius)value!).ToWpf();
		else if (dp == PaddingProperty)
		{
			peer.Padding = ((Thickness)value!).ToWpf();
			((PaddedBorder)peer).ApplyPadding();
			peer.InvalidateMeasure();
		}
	}
}

/// <summary>Keeps the logical parent link of a single child held by a decorator peer.</summary>
static class ChildHost
{
	public static void Detach(UIElement? child) => (child as FrameworkElement)?.SetParentCore(null);

	public static void Attach(FrameworkElement owner, UIElement? child) =>
		(child as FrameworkElement)?.SetParentCore(owner);
}
