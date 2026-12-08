namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>
/// Slides an element in from an offset while it fades in when it enters. Played for an element whose
/// <see cref="UIElement.Transitions"/> hold it and that is added to a loaded tree (over 0.4 s), and for the children of a
/// panel with <c>Panel.ChildrenTransitions</c> or <c>ItemContainerTransitions</c> when they load, and for new content of
/// <c>ContentTransitions</c>. <see cref="IsStaggeringEnabled"/> delays the children a panel receives in one pass by 83 ms each (the layer's step, up to 10; WinUI does not document it).
/// </summary>
public sealed class EntranceThemeTransition : Transition
{
	public EntranceThemeTransition()
	{
	}

	public static DependencyProperty FromHorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(FromHorizontalOffset), typeof(double), typeof(EntranceThemeTransition), new PropertyMetadata(0.0));

	public static DependencyProperty FromVerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(FromVerticalOffset), typeof(double), typeof(EntranceThemeTransition), new PropertyMetadata(140.0));

	public static DependencyProperty IsStaggeringEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsStaggeringEnabled), typeof(bool), typeof(EntranceThemeTransition), new PropertyMetadata(true));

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

	public bool IsStaggeringEnabled
	{
		get => (bool)GetValue(IsStaggeringEnabledProperty);
		set => SetValue(IsStaggeringEnabledProperty, value);
	}
}

/// <summary>
/// The continuum page transition. Its exit and entrance element marks are stored; a <c>Frame</c> with a
/// <c>NavigationThemeTransition</c> plays the default entrance for it (no continuum motion).
/// </summary>
public sealed class ContinuumNavigationTransitionInfo : NavigationTransitionInfo
{
	public ContinuumNavigationTransitionInfo()
	{
	}

	public static DependencyProperty ExitElementProperty { get; } = DependencyProperty.Register(
		nameof(ExitElement), typeof(UIElement), typeof(ContinuumNavigationTransitionInfo), new PropertyMetadata(null!));

	public static DependencyProperty ExitElementContainerProperty { get; } = DependencyProperty.RegisterAttached(
		"ExitElementContainer", typeof(bool), typeof(ContinuumNavigationTransitionInfo), new PropertyMetadata(false));

	public static DependencyProperty IsEntranceElementProperty { get; } = DependencyProperty.RegisterAttached(
		"IsEntranceElement", typeof(bool), typeof(ContinuumNavigationTransitionInfo), new PropertyMetadata(false));

	public static DependencyProperty IsExitElementProperty { get; } = DependencyProperty.RegisterAttached(
		"IsExitElement", typeof(bool), typeof(ContinuumNavigationTransitionInfo), new PropertyMetadata(false));

	public UIElement ExitElement
	{
		get => (UIElement)GetValue(ExitElementProperty);
		set => SetValue(ExitElementProperty, value);
	}

	public static bool GetExitElementContainer(Controls.ListViewBase element) =>
		(bool)Check(element).GetValue(ExitElementContainerProperty);

	public static void SetExitElementContainer(Controls.ListViewBase element, bool value) =>
		Check(element).SetValue(ExitElementContainerProperty, value);

	public static bool GetIsEntranceElement(UIElement element) =>
		(bool)Check(element).GetValue(IsEntranceElementProperty);

	public static void SetIsEntranceElement(UIElement element, bool value) =>
		Check(element).SetValue(IsEntranceElementProperty, value);

	public static bool GetIsExitElement(UIElement element) =>
		(bool)Check(element).GetValue(IsExitElementProperty);

	public static void SetIsExitElement(UIElement element, bool value) =>
		Check(element).SetValue(IsExitElementProperty, value);

	static UIElement Check(UIElement element) =>
		element ?? throw new global::System.ArgumentNullException(nameof(element));
}
