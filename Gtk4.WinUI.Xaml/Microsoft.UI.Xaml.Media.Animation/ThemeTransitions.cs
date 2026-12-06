using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Media.Animation;

/*
 * The theme transitions. They are played by ThemeTransitionPlayer when an element enters a loaded panel, content is
 * replaced, an element is moved by layout or removed (see the summary of each type for what runs where). Like the
 * theme animations they use the Fluent curves with round durations; Microsoft does not publish the exact motion.
 */

/// <summary>
/// Animates content that replaces other content: the new content fades in while it slides from
/// <see cref="HorizontalOffset"/> and <see cref="VerticalOffset"/> (both default to 0, a plain fade) over 367 ms. Played
/// for <c>ContentControl.ContentTransitions</c> and <c>ContentPresenter.ContentTransitions</c> when the content element
/// changes, and for the children added to a loaded panel with <c>Panel.ChildrenTransitions</c> or elements with
/// <c>UIElement.Transitions</c> when they load. Content that a data template realises is not animated.
/// </summary>
public sealed class ContentThemeTransition : Transition
{
	public ContentThemeTransition()
	{
	}

	public static DependencyProperty HorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalOffset), typeof(double), typeof(ContentThemeTransition), new PropertyMetadata(0.0));

	public static DependencyProperty VerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(VerticalOffset), typeof(double), typeof(ContentThemeTransition), new PropertyMetadata(0.0));

	public double HorizontalOffset
	{
		get => (double)GetValue(HorizontalOffsetProperty);
		set => SetValue(HorizontalOffsetProperty, value);
	}

	public double VerticalOffset
	{
		get => (double)GetValue(VerticalOffsetProperty);
		set => SetValue(VerticalOffsetProperty, value);
	}
}

/// <summary>
/// Fades a child in when it is added to a loaded panel (250 ms) and fades it out when it is removed (167 ms: the
/// removed child stays in the panel, taking its space and ignoring input, until the fade ends); the other children
/// then move to their new places like <see cref="RepositionThemeTransition"/> when the panel holds that too.
/// </summary>
public sealed class AddDeleteThemeTransition : Transition
{
	public AddDeleteThemeTransition()
	{
	}
}

/// <summary>
/// Slides an element in from <see cref="Edge"/> by its own size while it fades in (367 ms) when it loads or is added
/// to a loaded panel, and slides it out to that edge when it is removed from such a panel.
/// </summary>
public sealed class EdgeUIThemeTransition : Transition
{
	public EdgeUIThemeTransition()
	{
	}

	public static DependencyProperty EdgeProperty { get; } = DependencyProperty.Register(
		nameof(Edge), typeof(EdgeTransitionLocation), typeof(EdgeUIThemeTransition),
		new PropertyMetadata(EdgeTransitionLocation.Left));

	public EdgeTransitionLocation Edge
	{
		get => (EdgeTransitionLocation)GetValue(EdgeProperty);
		set => SetValue(EdgeProperty, value);
	}
}

/// <summary>The pane transition: like <see cref="EdgeUIThemeTransition"/>, for a pane that slides in from <see cref="Edge"/>.</summary>
public sealed class PaneThemeTransition : Transition
{
	public PaneThemeTransition()
	{
	}

	public static DependencyProperty EdgeProperty { get; } = DependencyProperty.Register(
		nameof(Edge), typeof(EdgeTransitionLocation), typeof(PaneThemeTransition),
		new PropertyMetadata(EdgeTransitionLocation.Left));

	public EdgeTransitionLocation Edge
	{
		get => (EdgeTransitionLocation)GetValue(EdgeProperty);
		set => SetValue(EdgeProperty, value);
	}
}

/// <summary>
/// Fades an element in while it slides from <see cref="FromHorizontalOffset"/> and <see cref="FromVerticalOffset"/>
/// (both default to 0, a plain fade) over 367 ms when it loads, which is when the content of a popup is opened.
/// </summary>
public sealed class PopupThemeTransition : Transition
{
	public PopupThemeTransition()
	{
	}

	public static DependencyProperty FromHorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(FromHorizontalOffset), typeof(double), typeof(PopupThemeTransition), new PropertyMetadata(0.0));

	public static DependencyProperty FromVerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(FromVerticalOffset), typeof(double), typeof(PopupThemeTransition), new PropertyMetadata(0.0));

	public double FromHorizontalOffset
	{
		get => (double)GetValue(FromHorizontalOffsetProperty);
		set => SetValue(FromHorizontalOffsetProperty, value);
	}

	public double FromVerticalOffset
	{
		get => (double)GetValue(FromVerticalOffsetProperty);
		set => SetValue(FromVerticalOffsetProperty, value);
	}
}

/// <summary>
/// Animates an element that layout moved, like <see cref="RepositionThemeTransition"/>: it slides from its old place to
/// the new one over 400 ms. Meant for <c>ItemsControl.ItemContainerTransitions</c> and <c>Panel.ChildrenTransitions</c>.
/// </summary>
public sealed class ReorderThemeTransition : Transition
{
	public ReorderThemeTransition()
	{
	}
}

/// <summary>
/// Animates the content of a <c>Frame</c> when it navigates, with the <see cref="NavigationTransitionInfo"/> of the
/// navigation or <see cref="DefaultNavigationTransitionInfo"/>: the new page enters with an entrance (slide up and
/// fade, also for <see cref="CommonNavigationTransitionInfo"/> and <see cref="ContinuumNavigationTransitionInfo"/>), a
/// slide from the edge of <see cref="SlideNavigationTransitionInfo"/>, or a drill in (drill out when going back); a
/// <see cref="SuppressNavigationTransitionInfo"/> plays nothing. The page that is left is already gone when the new one
/// enters, so only the entering half is animated.
/// </summary>
public sealed class NavigationThemeTransition : Transition
{
	public NavigationThemeTransition()
	{
	}

	public static DependencyProperty DefaultNavigationTransitionInfoProperty { get; } = DependencyProperty.Register(
		nameof(DefaultNavigationTransitionInfo), typeof(NavigationTransitionInfo), typeof(NavigationThemeTransition),
		new PropertyMetadata(null!));

	public NavigationTransitionInfo DefaultNavigationTransitionInfo
	{
		get => (NavigationTransitionInfo)GetValue(DefaultNavigationTransitionInfoProperty);
		set => SetValue(DefaultNavigationTransitionInfoProperty, value);
	}
}
