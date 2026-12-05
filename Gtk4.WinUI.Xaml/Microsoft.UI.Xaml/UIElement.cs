using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>A WinUI element, rendered through an internal WPF peer from the presentation layer.</summary>
public partial class UIElement : DependencyObject
{
	static readonly ConditionalWeakTable<Wpf.DependencyObject, UIElement> _owners =
		new ConditionalWeakTable<Wpf.DependencyObject, UIElement>();

	internal UIElement()
	{
		Peer = CreatePeer();
		_owners.Add(Peer, this);
		Peer.UseLayoutRounding = true;
		HookAll(ClassHandlerHooks);
		InitAutomation();
	}

	public static DependencyProperty VisibilityProperty { get; } = DependencyProperty.Register(
		nameof(Visibility), typeof(Visibility), typeof(UIElement), new PropertyMetadata(Visibility.Visible));

	public static DependencyProperty OpacityProperty { get; } = DependencyProperty.Register(
		nameof(Opacity), typeof(double), typeof(UIElement), new PropertyMetadata(1.0));

	public static DependencyProperty IsHitTestVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsHitTestVisible), typeof(bool), typeof(UIElement), new PropertyMetadata(true));

	public Visibility Visibility
	{
		get => (Visibility)GetValue(VisibilityProperty);
		set => SetValue(VisibilityProperty, value);
	}

	public double Opacity
	{
		get => (double)GetValue(OpacityProperty);
		set => SetValue(OpacityProperty, value);
	}

	public bool IsHitTestVisible
	{
		get => (bool)GetValue(IsHitTestVisibleProperty);
		set => SetValue(IsHitTestVisibleProperty, value);
	}

	public Size DesiredSize => _layoutDesired ?? Peer.DesiredSize.ToWinUI();

	public Size RenderSize => Peer.RenderSize.ToWinUI();

	/// <summary>The WPF element that does the layout and drawing of this element.</summary>
	internal Wpf.FrameworkElement Peer { get; }

	internal static UIElement? OwnerOf(Wpf.DependencyObject? peer) =>
		peer != null && _owners.TryGetValue(peer, out var owner) ? owner : null;

	/// <summary>Called once from the constructor, before any derived state exists.</summary>
	internal virtual Wpf.FrameworkElement CreatePeer() => new Wpf.Controls.ContentControl();

	/// <summary>The peer property that mirrors <paramref name="dp"/> takes <paramref name="value"/>.</summary>
	internal virtual void ApplyToPeer(DependencyProperty dp, object? value)
	{
		ApplyInputToPeer(dp, value);
		ApplyMediaToPeer(dp, value);
		if (dp == VisibilityProperty) Peer.Visibility = ((Visibility)value!).ToWpf();
		else if (dp == OpacityProperty) Peer.Opacity = (double)value!;
		else if (dp == IsHitTestVisibleProperty) Peer.IsHitTestVisible = (bool)value!;
		else if (dp == RenderTransformOriginProperty)
			Peer.RenderTransformOrigin = new Wpf.Point(((Point)value!).X, ((Point)value!).Y);
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		ApplyToPeer(dp, newValue);
		OnVisualEffectPropertyChanged(dp, newValue);
		OnTransitionPropertyChanged(dp, oldValue, newValue);
	}

	public void Measure(Size availableSize)
	{
		Peer.Measure(new Wpf.Size(availableSize.IsEmpty ? 0 : availableSize.Width, availableSize.IsEmpty ? 0 : availableSize.Height));
		UpdateLayoutDesired(availableSize);
	}

	public void Arrange(Rect finalRect) =>
		Peer.Arrange(new Wpf.Rect(finalRect.X, finalRect.Y, finalRect.Width, finalRect.Height));

	public void InvalidateMeasure()
	{
		Peer.InvalidateMeasure();
		(Peer as HostedPanel)?.InvalidateHost();
	}

	public void InvalidateArrange() => Peer.InvalidateArrange();

	public void UpdateLayout() => Peer.UpdateLayout();

	/// <summary>The elements below this one in the logical tree, in tree order.</summary>
	internal virtual IEnumerable<DependencyObject> LogicalChildren => Array.Empty<DependencyObject>();
}
