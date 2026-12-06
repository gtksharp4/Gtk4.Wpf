using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// What an AppBarButton template reads: <see cref="KeyboardAcceleratorTextMinWidth"/> is the width of the button's
/// keyboard accelerator text (0 without one), as Pango lays it out in the button font.
/// </summary>
public sealed class AppBarButtonTemplateSettings : DependencyObject
{
	internal AppBarButtonTemplateSettings()
	{
	}

	public double KeyboardAcceleratorTextMinWidth { get; internal set; }
}

/// <summary>What an AppBarToggleButton template reads; see <see cref="AppBarButtonTemplateSettings"/>.</summary>
public sealed class AppBarToggleButtonTemplateSettings : DependencyObject
{
	internal AppBarToggleButtonTemplateSettings()
	{
	}

	public double KeyboardAcceleratorTextMinWidth { get; internal set; }
}

/// <summary>
/// What an AppBar template reads. <see cref="ClipRect"/> is the bar's own size. The layer shows the secondary commands
/// in a flyout and keeps the bar at one height in every display mode, so the Compact values are 0 and the Minimal and
/// Hidden values are the distance the bar would travel to shrink to the minimal height (<see cref="MinimalBarHeight"/>)
/// or to nothing; the negative values are the same distances with the opposite sign.
/// </summary>
public sealed class AppBarTemplateSettings : DependencyObject
{
	/// <summary>The height of a bar in the Minimal display mode.</summary>
	internal const double MinimalBarHeight = 24;

	internal AppBarTemplateSettings()
	{
	}

	public Rect ClipRect { get; internal set; }

	public Thickness CompactRootMargin { get; internal set; }

	public double CompactVerticalDelta { get; internal set; }

	public Thickness HiddenRootMargin { get; internal set; }

	public double HiddenVerticalDelta { get; internal set; }

	public Thickness MinimalRootMargin { get; internal set; }

	public double MinimalVerticalDelta { get; internal set; }

	public double NegativeCompactVerticalDelta { get; internal set; }

	public double NegativeHiddenVerticalDelta { get; internal set; }

	public double NegativeMinimalVerticalDelta { get; internal set; }

	internal void Update(double width, double height)
	{
		ClipRect = new Rect(0, 0, width, height);
		CompactVerticalDelta = 0;
		MinimalVerticalDelta = global::System.Math.Max(0, height - MinimalBarHeight);
		HiddenVerticalDelta = height;
		NegativeCompactVerticalDelta = -CompactVerticalDelta;
		NegativeMinimalVerticalDelta = -MinimalVerticalDelta;
		NegativeHiddenVerticalDelta = -HiddenVerticalDelta;
		CompactRootMargin = new Thickness(0, 0, 0, 0);
		MinimalRootMargin = new Thickness(0, -MinimalVerticalDelta, 0, 0);
		HiddenRootMargin = new Thickness(0, -HiddenVerticalDelta, 0, 0);
	}
}

/// <summary>
/// What a MenuFlyoutPresenter template reads: <see cref="FlyoutContentMinWidth"/> is the minimum width of the menu, the
/// width of the element the flyout was opened from while one is shown (0 otherwise).
/// </summary>
public sealed class MenuFlyoutPresenterTemplateSettings : DependencyObject
{
	internal MenuFlyoutPresenterTemplateSettings()
	{
	}

	public double FlyoutContentMinWidth { get; internal set; }
}

/// <summary>
/// What a ToggleSwitch template reads: how far the knob travels between its Off and On positions in the layer's switch
/// (<see cref="ToggleSwitchTemplateSettings.KnobTravel"/>), and from where it is now. The layer's switch has no curtain,
/// so the Curtain offsets are 0.
/// </summary>
public sealed class ToggleSwitchTemplateSettings : DependencyObject
{
	/// <summary>The travel of the knob of the Fluent switch: a 40 px track, a 12 px knob and 4 px of margin per side.</summary>
	internal const double KnobTravel = 20;

	internal ToggleSwitchTemplateSettings()
	{
	}

	public double CurtainCurrentToOffOffset { get; internal set; }

	public double CurtainCurrentToOnOffset { get; internal set; }

	public double CurtainOffToOnOffset { get; internal set; }

	public double CurtainOnToOffOffset { get; internal set; }

	public double KnobCurrentToOffOffset { get; internal set; }

	public double KnobCurrentToOnOffset { get; internal set; }

	public double KnobOffToOnOffset { get; internal set; }

	public double KnobOnToOffOffset { get; internal set; }

	internal void Update(bool isOn)
	{
		KnobOffToOnOffset = KnobTravel;
		KnobOnToOffOffset = -KnobTravel;
		KnobCurrentToOnOffset = isOn ? 0 : KnobTravel;
		KnobCurrentToOffOffset = isOn ? -KnobTravel : 0;
	}
}

/// <summary>
/// What a ToolTip template reads: the offsets its open animation starts from. The layer shows a tooltip without an
/// open animation, so both are 0.
/// </summary>
public sealed class ToolTipTemplateSettings : DependencyObject
{
	internal ToolTipTemplateSettings()
	{
	}

	public double FromHorizontalOffset { get; internal set; }

	public double FromVerticalOffset { get; internal set; }
}

/// <summary>
/// What a NavigationViewItemPresenter template reads: <see cref="IconWidth"/> is the compact pane length of the
/// NavigationView the item sits in (48 by default) and <see cref="SmallerIconWidth"/> is 8 px less.
/// </summary>
public class NavigationViewItemPresenterTemplateSettings : DependencyObject
{
	public NavigationViewItemPresenterTemplateSettings()
	{
	}

	public static DependencyProperty IconWidthProperty { get; } = DependencyProperty.Register(
		nameof(IconWidth), typeof(double), typeof(NavigationViewItemPresenterTemplateSettings),
		new PropertyMetadata(0.0));

	public static DependencyProperty SmallerIconWidthProperty { get; } = DependencyProperty.Register(
		nameof(SmallerIconWidth), typeof(double), typeof(NavigationViewItemPresenterTemplateSettings),
		new PropertyMetadata(0.0));

	public double IconWidth
	{
		get => (double)GetValue(IconWidthProperty);
		internal set => SetValue(IconWidthProperty, value);
	}

	public double SmallerIconWidth
	{
		get => (double)GetValue(SmallerIconWidthProperty);
		internal set => SetValue(SmallerIconWidthProperty, value);
	}
}

/// <summary>
/// What a CommandBarFlyoutCommandBar template reads. The widths and the clip of the bar are filled from its size; the
/// layer opens the overflow in a flyout and plays none of the open, close and expand animations, so their positions are
/// 0.
/// </summary>
public sealed class CommandBarFlyoutCommandBarTemplateSettings : DependencyObject
{
	internal CommandBarFlyoutCommandBarTemplateSettings()
	{
	}

	public double CloseAnimationEndPosition { get; internal set; }

	public Rect ContentClipRect { get; internal set; }

	public double CurrentWidth { get; internal set; }

	public double ExpandDownAnimationEndPosition { get; internal set; }

	public double ExpandDownAnimationHoldPosition { get; internal set; }

	public double ExpandDownAnimationStartPosition { get; internal set; }

	public double ExpandDownOverflowVerticalPosition { get; internal set; }

	public double ExpandUpAnimationEndPosition { get; internal set; }

	public double ExpandUpAnimationHoldPosition { get; internal set; }

	public double ExpandUpAnimationStartPosition { get; internal set; }

	public double ExpandUpOverflowVerticalPosition { get; internal set; }

	public double ExpandedWidth { get; internal set; }

	public double OpenAnimationEndPosition { get; internal set; }

	public double OpenAnimationStartPosition { get; internal set; }

	public Rect OverflowContentClipRect { get; internal set; }

	public double WidthExpansionAnimationEndPosition { get; internal set; }

	public double WidthExpansionAnimationStartPosition { get; internal set; }

	public double WidthExpansionDelta { get; internal set; }

	public double WidthExpansionMoreButtonAnimationEndPosition { get; internal set; }

	public double WidthExpansionMoreButtonAnimationStartPosition { get; internal set; }

	internal void Update(double currentWidth, double expandedWidth, double height)
	{
		CurrentWidth = currentWidth;
		ExpandedWidth = expandedWidth;
		WidthExpansionDelta = expandedWidth - currentWidth;
		WidthExpansionAnimationStartPosition = 0;
		WidthExpansionAnimationEndPosition = WidthExpansionDelta;
		ContentClipRect = new Rect(0, 0, currentWidth, height);
	}
}
