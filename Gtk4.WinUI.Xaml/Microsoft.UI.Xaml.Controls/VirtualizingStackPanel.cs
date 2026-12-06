using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Lays the containers of an items control out in one line along <see cref="Orientation"/> and realizes only those
/// of the items in view. The attached <see cref="VirtualizationModeProperty"/> on the items control chooses between
/// discarding (<see cref="VirtualizationMode.Standard"/>) and reusing (<see cref="VirtualizationMode.Recycling"/>, the
/// default here) the containers that leave the view; <see cref="GetIsVirtualizing"/> tells whether the control's
/// panel virtualizes. Items of different sizes are laid out at their measured sizes; the ones not realized count as
/// the average realized size.
/// </summary>
public sealed class VirtualizingStackPanel : OrientedVirtualizingPanel
{
	double _average = 40;
	CleanUpVirtualizedItemEventHandler? _cleanUp;

	public VirtualizingStackPanel()
	{
	}

	public static DependencyProperty AreScrollSnapPointsRegularProperty { get; } = DependencyProperty.Register(
		nameof(AreScrollSnapPointsRegular), typeof(bool), typeof(VirtualizingStackPanel),
		new PropertyMetadata(false, OnSnapPointsChanged));

	public static DependencyProperty IsVirtualizingProperty { get; } = DependencyProperty.RegisterAttached(
		"IsVirtualizing", typeof(bool), typeof(VirtualizingStackPanel), new PropertyMetadata(false));

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(VirtualizingStackPanel),
		new PropertyMetadata(Orientation.Vertical, OnOrientationChanged));

	public static DependencyProperty VirtualizationModeProperty { get; } = DependencyProperty.RegisterAttached(
		"VirtualizationMode", typeof(VirtualizationMode), typeof(VirtualizingStackPanel),
		new PropertyMetadata(VirtualizationMode.Recycling));

	/// <summary>True when the snap points are at a fixed distance (the estimated item size).</summary>
	public bool AreScrollSnapPointsRegular
	{
		get => (bool)GetValue(AreScrollSnapPointsRegularProperty);
		set => SetValue(AreScrollSnapPointsRegularProperty, value);
	}

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	/// <summary>Raised before a container that left the view is released; a handler may cancel the release.</summary>
	public event CleanUpVirtualizedItemEventHandler CleanUpVirtualizedItemEvent
	{
		add => _cleanUp += value;
		remove => _cleanUp -= value;
	}

	public static VirtualizationMode GetVirtualizationMode(DependencyObject element) =>
		(VirtualizationMode)element.GetValue(VirtualizationModeProperty);

	public static void SetVirtualizationMode(DependencyObject element, VirtualizationMode value) =>
		element.SetValue(VirtualizationModeProperty, value);

	/// <summary>True when the items control's panel realizes containers on demand.</summary>
	public static bool GetIsVirtualizing(DependencyObject o) =>
		o is ItemsControl { ItemsPanelRoot: VirtualizingPanel { Owner: not null } };

	internal override bool MainIsVertical => Orientation == Orientation.Vertical;

	internal override bool SnapPointsAreRegular => AreScrollSnapPointsRegular;

	internal override double LineEstimate() => _average;

	internal override Size MeasureCore(Size availableSize)
	{
		bool vertical = MainIsVertical;
		var constraint = vertical
			? new Size(availableSize.Width, double.PositiveInfinity)
			: new Size(double.PositiveInfinity, availableSize.Height);
		double cross = 0, sum = 0;
		foreach (var child in Children)
		{
			child.Measure(constraint);
			var desired = child.DesiredSize;
			sum += vertical ? desired.Height : desired.Width;
			cross = Math.Max(cross, vertical ? desired.Width : desired.Height);
		}
		if (Children.Count > 0)
			_average = Math.Max(1, sum / Children.Count);
		double main = Walk(null);
		return vertical ? new Size(cross, main) : new Size(main, cross);
	}

	internal override void ArrangeCore(Size finalSize)
	{
		bool vertical = MainIsVertical;
		Walk(position =>
		{
			var (child, offset, length) = position;
			child.Arrange(vertical
				? new Rect(0, offset, Math.Max(finalSize.Width, child.DesiredSize.Width), length)
				: new Rect(offset, 0, length, Math.Max(finalSize.Height, child.DesiredSize.Height)));
		});
	}

	/// <summary>
	/// Walks the realized children in item order, where the unrealized items between them take the average size;
	/// returns the length of the whole line of items.
	/// </summary>
	double Walk(Action<(UIElement Child, double Offset, double Length)>? place)
	{
		bool vertical = MainIsVertical;
		var owner = Owner;
		var realized = owner?.RealizedIndexes();
		double offset = 0;
		int previous = 0;
		for (int k = 0; k < Children.Count; k++)
		{
			if (realized != null && k < realized.Count)
			{
				offset += (realized[k] - previous) * _average;
				previous = realized[k] + 1;
			}
			var child = Children[k];
			double length = vertical ? child.DesiredSize.Height : child.DesiredSize.Width;
			place?.Invoke((child, offset, length));
			offset += length;
		}
		if (owner != null)
			offset += Math.Max(0, owner.Items.Count - previous) * _average;
		return offset;
	}

	internal override bool RaiseCleanUp(object item, UIElement container)
	{
		var args = new CleanUpVirtualizedItemEventArgs(item, container);
		OnCleanUpVirtualizedItem(args);
		return args.Cancel;
	}

	internal void OnCleanUpVirtualizedItem(CleanUpVirtualizedItemEventArgs e) => _cleanUp?.Invoke(this, e);

	static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var panel = (VirtualizingStackPanel)d;
		panel.UpdateRealization();
		(panel.Peer as HostedPanel)?.InvalidateHost();
	}

	static void OnSnapPointsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((VirtualizingStackPanel)d).OnStructureChanged(null!);
}
