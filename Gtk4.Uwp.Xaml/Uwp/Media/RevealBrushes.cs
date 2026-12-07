using System;
using WpfMedia = System.Windows.Media;

namespace Windows.UI.Xaml.Media;

public enum RevealBrushState
{
	Normal = 0,
	PointerOver = 1,
	Pressed = 2,
}

/// <summary>
/// The UWP Fluent "reveal" light effect. The light that follows the pointer needs a composition lighting pipeline the
/// GTK engine does not have, so the brush is flat: its <see cref="Color"/>, or <see cref="FallbackColor"/> when
/// <see cref="AlwaysUseFallback"/> is set. <see cref="TargetTheme"/> and the attached <c>State</c> are stored.
/// </summary>
public class RevealBrush : XamlCompositionBrushBase
{
	protected RevealBrush()
	{
	}

	public static DependencyProperty AlwaysUseFallbackProperty { get; } = DependencyProperty.Register(
		nameof(AlwaysUseFallback), typeof(bool), typeof(RevealBrush), new PropertyMetadata(false));

	public static DependencyProperty ColorProperty { get; } = DependencyProperty.Register(
		nameof(Color), typeof(global::Windows.UI.Color), typeof(RevealBrush), new PropertyMetadata(default(global::Windows.UI.Color)));

	public static DependencyProperty StateProperty { get; } = DependencyProperty.RegisterAttached(
		"State", typeof(RevealBrushState), typeof(RevealBrush), new PropertyMetadata(RevealBrushState.Normal));

	public static DependencyProperty TargetThemeProperty { get; } = DependencyProperty.Register(
		nameof(TargetTheme), typeof(ApplicationTheme), typeof(RevealBrush), new PropertyMetadata(ApplicationTheme.Light));

	public bool AlwaysUseFallback
	{
		get => (bool)GetValue(AlwaysUseFallbackProperty);
		set => SetValue(AlwaysUseFallbackProperty, value);
	}

	public global::Windows.UI.Color Color
	{
		get => (global::Windows.UI.Color)GetValue(ColorProperty);
		set => SetValue(ColorProperty, value);
	}

	public ApplicationTheme TargetTheme
	{
		get => (ApplicationTheme)GetValue(TargetThemeProperty);
		set => SetValue(TargetThemeProperty, value);
	}

	public static RevealBrushState GetState(UIElement element)
	{
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		return (RevealBrushState)element.GetValue(StateProperty);
	}

	public static void SetState(UIElement element, RevealBrushState value)
	{
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		element.SetValue(StateProperty, value);
	}

	internal override WpfMedia.Brush? CreatePeerBrush() => new WpfMedia.SolidColorBrush();

	internal override void UpdatePeerBrush(WpfMedia.Brush peer) =>
		((WpfMedia.SolidColorBrush)peer).Color = (AlwaysUseFallback ? FallbackColor : Color).ToWpf();
}

/// <summary>The reveal brush for backgrounds of buttons and list items; flat (see <see cref="RevealBrush"/>).</summary>
public class RevealBackgroundBrush : RevealBrush
{
	public RevealBackgroundBrush()
	{
	}
}

/// <summary>The reveal brush for borders; flat (see <see cref="RevealBrush"/>).</summary>
public class RevealBorderBrush : RevealBrush
{
	public RevealBorderBrush()
	{
	}
}
