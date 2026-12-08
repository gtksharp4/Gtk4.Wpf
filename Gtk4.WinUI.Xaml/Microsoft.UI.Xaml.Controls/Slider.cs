using System;
using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

public partial class Slider : RangeBase
{
	public Slider()
	{
		ApplyFluentLook(ThemeResources.LookupTheme);
		InitThumbToolTip();
	}

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(Slider), new PropertyMetadata(Orientation.Horizontal));

	public static DependencyProperty StepFrequencyProperty { get; } = DependencyProperty.Register(
		nameof(StepFrequency), typeof(double), typeof(Slider), new PropertyMetadata(1.0));

	public static DependencyProperty TickFrequencyProperty { get; } = DependencyProperty.Register(
		nameof(TickFrequency), typeof(double), typeof(Slider), new PropertyMetadata(0.0));

	public static DependencyProperty TickPlacementProperty { get; } = DependencyProperty.Register(
		nameof(TickPlacement), typeof(TickPlacement), typeof(Slider), new PropertyMetadata(TickPlacement.Inline));

	public static DependencyProperty SnapsToProperty { get; } = DependencyProperty.Register(
		nameof(SnapsTo), typeof(SliderSnapsTo), typeof(Slider), new PropertyMetadata(SliderSnapsTo.StepValues));

	public static DependencyProperty IsDirectionReversedProperty { get; } = DependencyProperty.Register(
		nameof(IsDirectionReversed), typeof(bool), typeof(Slider), new PropertyMetadata(false));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(Slider), new PropertyMetadata(null!));

	public static DependencyProperty IsThumbToolTipEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsThumbToolTipEnabled), typeof(bool), typeof(Slider), new PropertyMetadata(true));

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	/// <summary>The step the value snaps to (SnapsTo StepValues), once the property is set.</summary>
	public double StepFrequency
	{
		get => (double)GetValue(StepFrequencyProperty);
		set => SetValue(StepFrequencyProperty, value);
	}

	public double TickFrequency
	{
		get => (double)GetValue(TickFrequencyProperty);
		set => SetValue(TickFrequencyProperty, value);
	}

	public TickPlacement TickPlacement
	{
		get => (TickPlacement)GetValue(TickPlacementProperty);
		set => SetValue(TickPlacementProperty, value);
	}

	public SliderSnapsTo SnapsTo
	{
		get => (SliderSnapsTo)GetValue(SnapsToProperty);
		set => SetValue(SnapsToProperty, value);
	}

	public bool IsDirectionReversed
	{
		get => (bool)GetValue(IsDirectionReversedProperty);
		set => SetValue(IsDirectionReversedProperty, value);
	}

	/// <summary>Stored; the header is drawn by the control template.</summary>
	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	/// <summary>Whether the thumb tooltip shows while the user moves the thumb (see Slider.ThumbToolTip.cs).</summary>
	public bool IsThumbToolTipEnabled
	{
		get => (bool)GetValue(IsThumbToolTipEnabledProperty);
		set => SetValue(IsThumbToolTipEnabledProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Slider();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (WpfC.Slider)Peer;
		if (dp == OrientationProperty)
			peer.Orientation = (Orientation)value! == Orientation.Vertical ? WpfC.Orientation.Vertical : WpfC.Orientation.Horizontal;
		else if (dp == IsDirectionReversedProperty)
			peer.IsDirectionReversed = (bool)value!;
		else if (dp == StepFrequencyProperty || dp == TickFrequencyProperty || dp == TickPlacementProperty
			|| dp == SnapsToProperty)
			ApplySnapping(peer);
	}

	/// <summary>A value the user moves the thumb to snaps to the step, as the WinUI slider does.</summary>
	internal override double AdjustUserValue(double value)
	{
		double step = StepFrequency;
		double result = value;
		if (SnapsTo == SliderSnapsTo.StepValues && step > 0)
		{
			double snapped = Minimum + Math.Round((value - Minimum) / step) * step;
			result = Math.Max(Minimum, Math.Min(Maximum, snapped));
		}
		NoteUserValue(value, result);
		return result;
	}

	// One peer property drives both the snapping step and the tick marks: the step wins for StepValues.
	void ApplySnapping(WpfC.Slider peer)
	{
		if (SnapsTo == SliderSnapsTo.StepValues)
		{
			bool stepped = HasLocalValue(StepFrequencyProperty) && StepFrequency > 0;
			peer.IsSnapToTickEnabled = stepped;
			if (stepped)
				peer.TickFrequency = StepFrequency;
			peer.TickPlacement = WpfP.TickPlacement.None;
			return;
		}
		peer.IsSnapToTickEnabled = TickFrequency > 0;
		if (TickFrequency > 0)
			peer.TickFrequency = TickFrequency;
		peer.TickPlacement = TickFrequency <= 0 ? WpfP.TickPlacement.None : TickPlacement switch
		{
			TickPlacement.TopLeft => WpfP.TickPlacement.TopLeft,
			TickPlacement.None => WpfP.TickPlacement.None,
			TickPlacement.Outside => WpfP.TickPlacement.Both,
			TickPlacement.Inline => WpfP.TickPlacement.BottomRight,
			_ => WpfP.TickPlacement.BottomRight,
		};
	}

	internal override void ApplyFluentLook(ElementTheme theme) => ApplyLook(
		theme, IsEnabled ? "TextFillColorPrimaryBrush" : "TextFillColorDisabledBrush", null, null);
}
