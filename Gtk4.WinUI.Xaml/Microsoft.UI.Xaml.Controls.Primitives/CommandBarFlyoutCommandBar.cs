using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The command bar a <see cref="CommandBarFlyout"/> shows: a <see cref="CommandBar"/> that reports the widths and clip
/// of the bar to its template through <see cref="FlyoutTemplateSettings"/>. The layer opens the overflow of secondary
/// commands in a flyout of the bar, so the bar does not widen when it expands (ExpandedWidth equals CurrentWidth) and the
/// open, close and expand animation positions stay 0.
/// </summary>
public class CommandBarFlyoutCommandBar : CommandBar
{
	readonly CommandBarFlyoutCommandBarTemplateSettings _flyoutTemplateSettings =
		new CommandBarFlyoutCommandBarTemplateSettings();

	public CommandBarFlyoutCommandBar()
	{
	}

#if !GTK4_UWP
	public static DependencyProperty SystemBackdropProperty { get; } = DependencyProperty.Register(
		nameof(SystemBackdrop), typeof(SystemBackdrop), typeof(CommandBarFlyoutCommandBar), new PropertyMetadata(null!));

	/// <summary>Stored only: GTK has no system backdrop material.</summary>
	public SystemBackdrop SystemBackdrop
	{
		get => (SystemBackdrop)GetValue(SystemBackdropProperty);
		set => SetValue(SystemBackdropProperty, value);
	}

#endif
	public CommandBarFlyoutCommandBarTemplateSettings FlyoutTemplateSettings
	{
		get
		{
			_flyoutTemplateSettings.Update(ActualWidth, ActualWidth, ActualHeight);
			return _flyoutTemplateSettings;
		}
	}
}
