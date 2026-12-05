using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The icon element an InfoBar template shows: built from IconSource.</summary>
public class InfoBarTemplateSettings : DependencyObject
{
	public InfoBarTemplateSettings()
	{
	}

	public static DependencyProperty IconElementProperty { get; } = DependencyProperty.Register(
		nameof(IconElement), typeof(IconElement), typeof(InfoBarTemplateSettings), new PropertyMetadata(null!));

	public IconElement IconElement
	{
		get => (IconElement)GetValue(IconElementProperty);
		set => SetValue(IconElementProperty, value);
	}
}

/// <summary>The icon element a TitleBar template shows: built from IconSource.</summary>
public class TitleBarTemplateSettings : DependencyObject
{
	public TitleBarTemplateSettings()
	{
	}

	public static DependencyProperty IconElementProperty { get; } = DependencyProperty.Register(
		nameof(IconElement), typeof(IconElement), typeof(TitleBarTemplateSettings), new PropertyMetadata(null!));

	public IconElement IconElement
	{
		get => (IconElement)GetValue(IconElementProperty);
		set => SetValue(IconElementProperty, value);
	}
}

/// <summary>The icon element and tab outline of a TabViewItem template.</summary>
public class TabViewItemTemplateSettings : DependencyObject
{
	public TabViewItemTemplateSettings()
	{
	}

	public static DependencyProperty IconElementProperty { get; } = DependencyProperty.Register(
		nameof(IconElement), typeof(IconElement), typeof(TabViewItemTemplateSettings), new PropertyMetadata(null!));

	public static DependencyProperty TabGeometryProperty { get; } = DependencyProperty.Register(
		nameof(TabGeometry), typeof(Geometry), typeof(TabViewItemTemplateSettings), new PropertyMetadata(null!));

	public IconElement IconElement
	{
		get => (IconElement)GetValue(IconElementProperty);
		set => SetValue(IconElementProperty, value);
	}

	/// <summary>The outline of the tab; the layer draws the tab as a rounded border, so it stays null.</summary>
	public Geometry TabGeometry
	{
		get => (Geometry)GetValue(TabGeometryProperty);
		set => SetValue(TabGeometryProperty, value);
	}
}

/// <summary>The icon element and the tail highlight margins of a TeachingTip template.</summary>
public class TeachingTipTemplateSettings : DependencyObject
{
	public TeachingTipTemplateSettings()
	{
	}

	public static DependencyProperty IconElementProperty { get; } = DependencyProperty.Register(
		nameof(IconElement), typeof(IconElement), typeof(TeachingTipTemplateSettings), new PropertyMetadata(null!));

	public static DependencyProperty TopLeftHighlightMarginProperty { get; } = DependencyProperty.Register(
		nameof(TopLeftHighlightMargin), typeof(Thickness), typeof(TeachingTipTemplateSettings),
		new PropertyMetadata(default(Thickness)));

	public static DependencyProperty TopRightHighlightMarginProperty { get; } = DependencyProperty.Register(
		nameof(TopRightHighlightMargin), typeof(Thickness), typeof(TeachingTipTemplateSettings),
		new PropertyMetadata(default(Thickness)));

	public IconElement IconElement
	{
		get => (IconElement)GetValue(IconElementProperty);
		set => SetValue(IconElementProperty, value);
	}

	public Thickness TopLeftHighlightMargin
	{
		get => (Thickness)GetValue(TopLeftHighlightMarginProperty);
		set => SetValue(TopLeftHighlightMarginProperty, value);
	}

	public Thickness TopRightHighlightMargin
	{
		get => (Thickness)GetValue(TopRightHighlightMarginProperty);
		set => SetValue(TopRightHighlightMarginProperty, value);
	}
}

/// <summary>The read-only pane values of a NavigationView: which parts are visible and the pane button widths.</summary>
public class NavigationViewTemplateSettings : DependencyObject
{
	public NavigationViewTemplateSettings()
	{
	}

	public static DependencyProperty BackButtonVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(BackButtonVisibility), typeof(Visibility), typeof(NavigationViewTemplateSettings),
		new PropertyMetadata(Visibility.Collapsed));

	public static DependencyProperty LeftPaneVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(LeftPaneVisibility), typeof(Visibility), typeof(NavigationViewTemplateSettings),
		new PropertyMetadata(Visibility.Collapsed));

	public static DependencyProperty OpenPaneLengthProperty { get; } = DependencyProperty.Register(
		nameof(OpenPaneLength), typeof(double), typeof(NavigationViewTemplateSettings), new PropertyMetadata(0.0));

	public static DependencyProperty OverflowButtonVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(OverflowButtonVisibility), typeof(Visibility), typeof(NavigationViewTemplateSettings),
		new PropertyMetadata(Visibility.Collapsed));

	public static DependencyProperty PaneToggleButtonVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(PaneToggleButtonVisibility), typeof(Visibility), typeof(NavigationViewTemplateSettings),
		new PropertyMetadata(Visibility.Collapsed));

	public static DependencyProperty PaneToggleButtonWidthProperty { get; } = DependencyProperty.Register(
		nameof(PaneToggleButtonWidth), typeof(double), typeof(NavigationViewTemplateSettings),
		new PropertyMetadata(40.0));

	public static DependencyProperty SingleSelectionFollowsFocusProperty { get; } = DependencyProperty.Register(
		nameof(SingleSelectionFollowsFocus), typeof(bool), typeof(NavigationViewTemplateSettings),
		new PropertyMetadata(false));

	public static DependencyProperty SmallerPaneToggleButtonWidthProperty { get; } = DependencyProperty.Register(
		nameof(SmallerPaneToggleButtonWidth), typeof(double), typeof(NavigationViewTemplateSettings),
		new PropertyMetadata(32.0));

	public static DependencyProperty TopPaddingProperty { get; } = DependencyProperty.Register(
		nameof(TopPadding), typeof(double), typeof(NavigationViewTemplateSettings), new PropertyMetadata(0.0));

	public static DependencyProperty TopPaneVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(TopPaneVisibility), typeof(Visibility), typeof(NavigationViewTemplateSettings),
		new PropertyMetadata(Visibility.Collapsed));

	public Visibility BackButtonVisibility => (Visibility)GetValue(BackButtonVisibilityProperty);

	public Visibility LeftPaneVisibility => (Visibility)GetValue(LeftPaneVisibilityProperty);

	public double OpenPaneLength => (double)GetValue(OpenPaneLengthProperty);

	public Visibility OverflowButtonVisibility => (Visibility)GetValue(OverflowButtonVisibilityProperty);

	public Visibility PaneToggleButtonVisibility => (Visibility)GetValue(PaneToggleButtonVisibilityProperty);

	public double PaneToggleButtonWidth => (double)GetValue(PaneToggleButtonWidthProperty);

	public bool SingleSelectionFollowsFocus => (bool)GetValue(SingleSelectionFollowsFocusProperty);

	public double SmallerPaneToggleButtonWidth => (double)GetValue(SmallerPaneToggleButtonWidthProperty);

	public double TopPadding => (double)GetValue(TopPaddingProperty);

	public Visibility TopPaneVisibility => (Visibility)GetValue(TopPaneVisibilityProperty);

	/// <summary>Sets a value only when it differs, so a template binding is not notified for nothing.</summary>
	internal void Set(DependencyProperty property, object value)
	{
		if (!Equals(GetValue(property), value))
			SetValue(property, value);
	}
}

/// <summary>The measurements an Expander template animates with: the height of the content and its negative.</summary>
public sealed class ExpanderTemplateSettings : DependencyObject
{
	internal ExpanderTemplateSettings()
	{
	}

	public double ContentHeight { get; internal set; }

	public double NegativeContentHeight { get; internal set; }
}

/// <summary>
/// The measurements a ProgressBar template animates with, derived from the bar width the way the Fluent template does:
/// the indeterminate segments are 40 % and 60 % of the width and sweep from before the left edge to past the right.
/// </summary>
public sealed class ProgressBarTemplateSettings : DependencyObject
{
	internal ProgressBarTemplateSettings()
	{
	}

	public RectangleGeometry ClipRect { get; internal set; } = new RectangleGeometry();

	public double Container2AnimationEndPosition { get; internal set; }

	public double Container2AnimationStartPosition { get; internal set; }

	public double ContainerAnimationEndPosition { get; internal set; }

	public double ContainerAnimationMidPosition { get; internal set; }

	public double ContainerAnimationStartPosition { get; internal set; }

	public double EllipseAnimationEndPosition { get; internal set; }

	public double EllipseAnimationWellPosition { get; internal set; }

	public double EllipseDiameter { get; internal set; }

	public double EllipseOffset { get; internal set; }

	public double IndicatorLengthDelta { get; internal set; }
}

/// <summary>The measurements a ProgressRing template uses: the dot diameter and offset for the ring size.</summary>
public sealed class ProgressRingTemplateSettings : DependencyObject
{
	internal ProgressRingTemplateSettings()
	{
	}

	public double EllipseDiameter { get; internal set; }

	public Thickness EllipseOffset { get; internal set; }

	public double MaxSideLength { get; internal set; }
}
