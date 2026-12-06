namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>The base of the page transitions. The layer plays none: every transition is a no-op.</summary>
public class NavigationTransitionInfo : DependencyObject
{
	protected NavigationTransitionInfo()
	{
	}
}

public sealed class SuppressNavigationTransitionInfo : NavigationTransitionInfo
{
	public SuppressNavigationTransitionInfo()
	{
	}
}

public sealed class DrillInNavigationTransitionInfo : NavigationTransitionInfo
{
	public DrillInNavigationTransitionInfo()
	{
	}
}

public sealed class EntranceNavigationTransitionInfo : NavigationTransitionInfo
{
	public EntranceNavigationTransitionInfo()
	{
	}

	public static DependencyProperty IsTargetElementProperty { get; } = DependencyProperty.RegisterAttached(
		"IsTargetElement", typeof(bool), typeof(EntranceNavigationTransitionInfo), new PropertyMetadata(false));

	public static bool GetIsTargetElement(UIElement element) =>
		(bool)Check(element).GetValue(IsTargetElementProperty);

	public static void SetIsTargetElement(UIElement element, bool value) =>
		Check(element).SetValue(IsTargetElementProperty, value);

	static UIElement Check(UIElement element) =>
		element ?? throw new global::System.ArgumentNullException(nameof(element));
}

public sealed class CommonNavigationTransitionInfo : NavigationTransitionInfo
{
	public CommonNavigationTransitionInfo()
	{
	}

	public static DependencyProperty IsStaggeringEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsStaggeringEnabled), typeof(bool), typeof(CommonNavigationTransitionInfo), new PropertyMetadata(false));

	public static DependencyProperty IsStaggerElementProperty { get; } = DependencyProperty.RegisterAttached(
		"IsStaggerElement", typeof(bool), typeof(CommonNavigationTransitionInfo), new PropertyMetadata(false));

	public bool IsStaggeringEnabled
	{
		get => (bool)GetValue(IsStaggeringEnabledProperty);
		set => SetValue(IsStaggeringEnabledProperty, value);
	}

	public static bool GetIsStaggerElement(UIElement element) =>
		(bool)Check(element).GetValue(IsStaggerElementProperty);

	public static void SetIsStaggerElement(UIElement element, bool value) =>
		Check(element).SetValue(IsStaggerElementProperty, value);

	static UIElement Check(UIElement element) =>
		element ?? throw new global::System.ArgumentNullException(nameof(element));
}

public enum SlideNavigationTransitionEffect
{
	FromBottom = 0,
	FromLeft = 1,
	FromRight = 2,
}

public sealed class SlideNavigationTransitionInfo : NavigationTransitionInfo
{
	public SlideNavigationTransitionInfo()
	{
	}

	public static DependencyProperty EffectProperty { get; } = DependencyProperty.Register(
		nameof(Effect), typeof(SlideNavigationTransitionEffect), typeof(SlideNavigationTransitionInfo),
		new PropertyMetadata(SlideNavigationTransitionEffect.FromBottom));

	public SlideNavigationTransitionEffect Effect
	{
		get => (SlideNavigationTransitionEffect)GetValue(EffectProperty);
		set => SetValue(EffectProperty, value);
	}
}
