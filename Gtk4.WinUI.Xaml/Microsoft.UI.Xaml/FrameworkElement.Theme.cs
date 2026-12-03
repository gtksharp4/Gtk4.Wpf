using Windows.Foundation;
using WpfDoc = System.Windows.Documents;

namespace Microsoft.UI.Xaml;

public partial class FrameworkElement
{
	ElementTheme _lastActualTheme = ThemeResources.AppTheme;
	TypedEventHandler<FrameworkElement, object>? _actualThemeChanged;

	public static DependencyProperty ActualThemeProperty { get; } = DependencyProperty.Register(
		nameof(ActualTheme), typeof(ElementTheme), typeof(FrameworkElement),
		PropertyMetadata.Create(() => ThemeResources.AppTheme));

	/// <summary>
	/// The theme the element renders with: its RequestedTheme, else its parent's ActualTheme, else the application's.
	/// Never <see cref="ElementTheme.Default"/>.
	/// </summary>
	public ElementTheme ActualTheme => ComputeActualTheme();

	public event TypedEventHandler<FrameworkElement, object> ActualThemeChanged
	{
		add => _actualThemeChanged += value;
		remove => _actualThemeChanged -= value;
	}

	ElementTheme ComputeActualTheme()
	{
		for (var node = this; node != null; node = node.ParentCore as FrameworkElement)
		{
			var requested = node.RequestedTheme;
			if (requested != ElementTheme.Default)
				return requested;
		}
		return ThemeResources.AppTheme;
	}

	/// <summary>
	/// Re-reads the actual theme; when it changed, raises <see cref="ActualThemeChanged"/> with the new theme as the
	/// lookup theme (so {ThemeResource} handlers resolve against it), lets the element restyle and refreshes the children.
	/// </summary>
	internal void RefreshActualTheme()
	{
		var actual = ComputeActualTheme();
		if (actual == _lastActualTheme)
			return;
		_lastActualTheme = actual;
		SetValue(ActualThemeProperty, actual);
		ThemeResources.WithTheme(actual, () =>
		{
			OnActualThemeChangedCore(actual);
			_actualThemeChanged?.Invoke(this, null!);
		});
		foreach (var child in LogicalChildren)
			if (child is FrameworkElement element)
				element.RefreshActualTheme();
	}

	/// <summary>Restyle hook: called with the new theme before <see cref="ActualThemeChanged"/>.</summary>
	internal virtual void OnActualThemeChangedCore(ElementTheme theme)
	{
	}

	/// <summary>The element's own Foreground brush for the types that have one, else null.</summary>
	Media.Brush? LocalForeground => this switch
	{
		Controls.Control control => control.Foreground,
		Controls.TextBlock text => text.Foreground,
		Controls.RichTextBlock rich => rich.Foreground,
		Controls.IconElement icon => icon.Foreground,
		_ => null,
	};

	/// <summary>
	/// Text with no Foreground of its own inherits it through the WPF peers. The inheritance root holds the theme's
	/// primary text brush: the window (application theme) or an element with an explicit RequestedTheme.
	/// </summary>
	internal void ApplyInheritedForeground()
	{
		if (RequestedTheme == ElementTheme.Default)
			Peer.ClearValue(WpfDoc.TextElement.ForegroundProperty);
		else
			Peer.SetValue(WpfDoc.TextElement.ForegroundProperty, ThemeResources.TextBrush(RequestedTheme));
		// A Panel or Border peer puts the colour on its widget (GTK inherits it) only when its appearance is refreshed.
		Peer.RefreshAppearance();
	}

	void ApplyThemeForeground()
	{
		if (LocalForeground == null)
			ApplyInheritedForeground();
	}
}
