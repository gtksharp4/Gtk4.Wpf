using System;
using Microsoft.UI.Xaml.Input;
using Windows.UI.Text;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The font style and stretch, the template focus and key tip targets, tab navigation and the properties that are
/// stored only (character spacing, text scaling, background sizing, element sound, default style resource).
/// </summary>
public partial class Control
{
	public static DependencyProperty FontStyleProperty { get; } = DependencyProperty.Register(
		nameof(FontStyle), typeof(FontStyle), typeof(Control), new PropertyMetadata(FontStyle.Normal));

	public static DependencyProperty FontStretchProperty { get; } = DependencyProperty.Register(
		nameof(FontStretch), typeof(FontStretch), typeof(Control), new PropertyMetadata(FontStretch.Undefined));

	public static DependencyProperty CharacterSpacingProperty { get; } = DependencyProperty.Register(
		nameof(CharacterSpacing), typeof(int), typeof(Control), new PropertyMetadata(0));

	public static DependencyProperty IsTextScaleFactorEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextScaleFactorEnabled), typeof(bool), typeof(Control), new PropertyMetadata(true));

	public static DependencyProperty BackgroundSizingProperty { get; } = DependencyProperty.Register(
		nameof(BackgroundSizing), typeof(BackgroundSizing), typeof(Control),
		new PropertyMetadata(BackgroundSizing.InnerBorderEdge));

	public static DependencyProperty ElementSoundModeProperty { get; } = DependencyProperty.Register(
		nameof(ElementSoundMode), typeof(ElementSoundMode), typeof(Control), new PropertyMetadata(ElementSoundMode.Default));

	public static DependencyProperty DefaultStyleResourceUriProperty { get; } = DependencyProperty.Register(
		nameof(DefaultStyleResourceUri), typeof(Uri), typeof(Control), new PropertyMetadata(null!));

	public static DependencyProperty TabNavigationProperty { get; } = DependencyProperty.Register(
		nameof(TabNavigation), typeof(KeyboardNavigationMode), typeof(Control),
		new PropertyMetadata(KeyboardNavigationMode.Local));

	public static DependencyProperty IsTemplateFocusTargetProperty { get; } = DependencyProperty.RegisterAttached(
		"IsTemplateFocusTarget", typeof(bool), typeof(Control), new PropertyMetadata(false));

	public static DependencyProperty IsTemplateKeyTipTargetProperty { get; } = DependencyProperty.RegisterAttached(
		"IsTemplateKeyTipTarget", typeof(bool), typeof(Control), new PropertyMetadata(false));

	public FontStyle FontStyle
	{
		get => (FontStyle)GetValue(FontStyleProperty);
		set => SetValue(FontStyleProperty, value);
	}

	public FontStretch FontStretch
	{
		get => (FontStretch)GetValue(FontStretchProperty);
		set => SetValue(FontStretchProperty, value);
	}

	/// <summary>
	/// The tracking of the text in 1/1000 em. Stored: the GTK labels the engine uses for control text are not given
	/// a letter spacing, so the glyph advances do not change.
	/// </summary>
	public int CharacterSpacing
	{
		get => (int)GetValue(CharacterSpacingProperty);
		set => SetValue(CharacterSpacingProperty, value);
	}

	/// <summary>
	/// Whether the text follows the system text scale factor. Stored: the layer reads no system text scale, so the
	/// text size is the font size either way.
	/// </summary>
	public bool IsTextScaleFactorEnabled
	{
		get => (bool)GetValue(IsTextScaleFactorEnabledProperty);
		set => SetValue(IsTextScaleFactorEnabledProperty, value);
	}

	/// <summary>
	/// Whether the background reaches under the border (<see cref="BackgroundSizing.OuterBorderEdge"/>) or stops at
	/// its inside. Stored, as on <see cref="Border"/>: the engine paints a background to the outer edge of a border.
	/// </summary>
	public BackgroundSizing BackgroundSizing
	{
		get => (BackgroundSizing)GetValue(BackgroundSizingProperty);
		set => SetValue(BackgroundSizingProperty, value);
	}

	/// <summary>The sound of the control. Stored: the layer has no audio output (see <c>ElementSoundPlayer</c>).</summary>
	public ElementSoundMode ElementSoundMode
	{
		get => (ElementSoundMode)GetValue(ElementSoundModeProperty);
		set => SetValue(ElementSoundModeProperty, value);
	}

	/// <summary>
	/// The resource the control's default style comes from. Stored: the layer's default styles are built in and are
	/// not read from a XAML resource, so a value changes nothing.
	/// </summary>
	public Uri DefaultStyleResourceUri
	{
		get => (Uri)GetValue(DefaultStyleResourceUriProperty);
		set => SetValue(DefaultStyleResourceUriProperty, value);
	}

	/// <summary>How Tab moves inside the control's focus scope: it maps to the same peer mode as TabFocusNavigation.</summary>
	public KeyboardNavigationMode TabNavigation
	{
		get => (KeyboardNavigationMode)GetValue(TabNavigationProperty);
		set => SetValue(TabNavigationProperty, value);
	}

	public static bool GetIsTemplateFocusTarget(FrameworkElement element) =>
		(bool)Required(element).GetValue(IsTemplateFocusTargetProperty);

	public static void SetIsTemplateFocusTarget(FrameworkElement element, bool value) =>
		Required(element).SetValue(IsTemplateFocusTargetProperty, value);

	/// <summary>Stored: the layer has no key tips, so the marked element is not chosen as a key tip target.</summary>
	public static bool GetIsTemplateKeyTipTarget(DependencyObject element) =>
		(bool)Required(element).GetValue(IsTemplateKeyTipTargetProperty);

	public static void SetIsTemplateKeyTipTarget(DependencyObject element, bool value) =>
		Required(element).SetValue(IsTemplateKeyTipTargetProperty, value);

	static DependencyObject Required(DependencyObject element) =>
		element ?? throw new ArgumentNullException(nameof(element));

	/// <summary>
	/// The element of the template marked with <see cref="SetIsTemplateFocusTarget"/> that takes the focus a call to
	/// <c>Focus</c> on the control asks for, or null when the template marks none.
	/// </summary>
	internal UIElement? TemplateFocusTarget()
	{
		var children = TemplateChildren;
		if (children == null)
			return null;
		foreach (var child in children)
			if (FindTarget(child) is { } found)
				return found;
		return null;
	}

	static UIElement? FindTarget(DependencyObject node)
	{
		if (node is FrameworkElement element && GetIsTemplateFocusTarget(element))
			return element;
		if (node is UIElement ui)
			foreach (var child in ui.LogicalChildren)
				if (FindTarget(child) is { } found)
					return found;
		return null;
	}

	void ApplyMembersToPeer(DependencyProperty dp, object? value)
	{
		if (dp == FontStyleProperty) ((WpfC.Control)Peer).FontStyle = ((FontStyle)value!).ToWpf();
		else if (dp == FontStretchProperty)
		{
			var peer = (WpfC.Control)Peer;
			if (((FontStretch)value!).ToWpf() is { } stretch) peer.FontStretch = stretch;
			else peer.ClearValue(WpfC.Control.FontStretchProperty);
		}
		else if (dp == TabNavigationProperty)
		{
			WpfInput.KeyboardNavigation.SetTabNavigation(Peer, (KeyboardNavigationMode)value! switch
			{
				KeyboardNavigationMode.Cycle => WpfInput.KeyboardNavigationMode.Cycle,
				KeyboardNavigationMode.Once => WpfInput.KeyboardNavigationMode.Once,
				_ => WpfInput.KeyboardNavigationMode.Continue,
			});
		}
	}
}
