using System;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Lays the items out in a single line along <see cref="Orientation"/>, <see cref="Spacing"/> apart.</summary>
public class StackLayout : VirtualizingLayout
{
	public StackLayout()
	{
#if !GTK4_UWP
		SetIndexBasedLayoutOrientation(IndexBasedLayoutOrientation.TopToBottom);
#endif
	}

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(StackLayout),
		new PropertyMetadata(Orientation.Vertical, OnChanged));

	public static DependencyProperty SpacingProperty { get; } = DependencyProperty.Register(
		nameof(Spacing), typeof(double), typeof(StackLayout), new PropertyMetadata(0.0, OnChanged));

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	public double Spacing
	{
		get => (double)GetValue(SpacingProperty);
		set => SetValue(SpacingProperty, value);
	}

	static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var layout = (StackLayout)d;
		if (e.Property == OrientationProperty)
#if !GTK4_UWP
			layout.SetIndexBasedLayoutOrientation((Orientation)e.NewValue == Orientation.Vertical
				? IndexBasedLayoutOrientation.TopToBottom : IndexBasedLayoutOrientation.LeftToRight);
#endif
		layout.InvalidateMeasure();
	}

	protected override Size MeasureOverride(VirtualizingLayoutContext context, Size availableSize)
	{
		bool vertical = Orientation == Orientation.Vertical;
		double main = 0, cross = 0;
		int count = context.ItemCount;
		for (int i = 0; i < count; i++)
		{
			var element = context.GetOrCreateElementAt(i);
			element.Measure(vertical
				? new Size(availableSize.Width, double.PositiveInfinity)
				: new Size(double.PositiveInfinity, availableSize.Height));
			var desired = element.DesiredSize;
			main += vertical ? desired.Height : desired.Width;
			cross = Math.Max(cross, vertical ? desired.Width : desired.Height);
		}
		if (count > 1)
			main += Spacing * (count - 1);
		return vertical ? new Size(cross, main) : new Size(main, cross);
	}

	protected override Size ArrangeOverride(VirtualizingLayoutContext context, Size finalSize)
	{
		bool vertical = Orientation == Orientation.Vertical;
		double offset = 0;
		int count = context.ItemCount;
		for (int i = 0; i < count; i++)
		{
			var element = context.GetOrCreateElementAt(i);
			var desired = element.DesiredSize;
			double length = vertical ? desired.Height : desired.Width;
			element.Arrange(vertical
				? new Rect(0, offset, finalSize.Width, length)
				: new Rect(offset, 0, length, finalSize.Height));
			offset += length + Spacing;
		}
		return finalSize;
	}
}
