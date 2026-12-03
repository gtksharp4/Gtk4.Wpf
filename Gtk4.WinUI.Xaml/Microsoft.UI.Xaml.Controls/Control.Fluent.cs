using WpfC = System.Windows.Controls;
using WpfM = System.Windows.Media;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The Fluent look of the basic input controls until their ControlTemplates exist: the theme colours of the control
/// states are pushed onto the WPF peer (foreground, background, border brush). A value set on the control wins.
/// </summary>
public partial class Control
{
	/// <summary>Marks a look brush that is the transparent brush rather than a theme resource key.</summary>
	internal const string Transparent = "@transparent";

	/// <summary>Pushes the theme colours of this control's current state onto the peer; no-op by default.</summary>
	internal virtual void ApplyFluentLook(ElementTheme theme)
	{
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme)
	{
		ApplyFluentLook(theme);
		ReapplyGenericTheme();
	}

	/// <summary>Whether a change of <paramref name="dp"/> changes the look, so that it is applied again.</summary>
	internal virtual bool AffectsFluentLook(DependencyProperty dp) =>
		dp == ForegroundProperty || dp == BackgroundProperty || dp == BorderBrushProperty || dp == IsEnabledProperty;

	void ApplyLookAfter(DependencyProperty dp)
	{
		if (AffectsFluentLook(dp))
			ApplyFluentLook(ActualTheme);
	}

	/// <summary>
	/// Applies the given theme resource keys to the foreground, background and border brush that nothing else sets.
	/// </summary>
	internal void ApplyLook(ElementTheme theme, string? foreground, string? background, string? border)
	{
		if (Peer is not WpfC.Control peer)
			return;
		if (foreground != null && !HasBrushValue(ForegroundProperty) && LookBrush(foreground, theme) is { } fg)
			peer.Foreground = fg;
		if (background != null && !HasBrushValue(BackgroundProperty) && LookBrush(background, theme) is { } bg)
			peer.Background = bg;
		if (border != null && !HasBrushValue(BorderBrushProperty) && LookBrush(border, theme) is { } bd)
			peer.BorderBrush = bd;
	}

	/// <summary>
	/// Whether a brush property holds a value other than its default: set locally, by a style setter or by a visual
	/// state. The look only fills in what none of those provide.
	/// </summary>
	bool HasBrushValue(DependencyProperty dp) => HasLocalValue(dp) || GetValue(dp) != null;

	/// <summary>The theme brush for <paramref name="key"/> as a peer brush; null when no such resource.</summary>
	internal static WpfM.Brush? LookBrush(string key, ElementTheme theme)
	{
		if (key == Transparent)
			return WpfM.Brushes.Transparent;
		return FluentResources.TryGet(key, theme, out var brush) && brush is Media.Brush b ? b.ToWpf() : null;
	}
}
