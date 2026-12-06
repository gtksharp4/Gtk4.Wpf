using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

public partial class AppBarButton
{
	readonly AppBarButtonTemplateSettings _templateSettings = new AppBarButtonTemplateSettings();

	public AppBarButtonTemplateSettings TemplateSettings
	{
		get
		{
			_templateSettings.KeyboardAcceleratorTextMinWidth =
				TemplateSettingsText.Width(Peer, KeyboardAcceleratorTextOverride);
			return _templateSettings;
		}
	}
}

public partial class AppBarToggleButton
{
	readonly AppBarToggleButtonTemplateSettings _templateSettings = new AppBarToggleButtonTemplateSettings();

	public AppBarToggleButtonTemplateSettings TemplateSettings
	{
		get
		{
			_templateSettings.KeyboardAcceleratorTextMinWidth =
				TemplateSettingsText.Width(Peer, KeyboardAcceleratorTextOverride);
			return _templateSettings;
		}
	}
}

public partial class AppBar
{
	readonly AppBarTemplateSettings _templateSettings = new AppBarTemplateSettings();

	public AppBarTemplateSettings TemplateSettings
	{
		get
		{
			_templateSettings.Update(ActualWidth, ActualHeight);
			return _templateSettings;
		}
	}
}

public partial class MenuFlyoutPresenter
{
	readonly MenuFlyoutPresenterTemplateSettings _templateSettings = new MenuFlyoutPresenterTemplateSettings();

	public MenuFlyoutPresenterTemplateSettings TemplateSettings => _templateSettings;

	/// <summary>The menu is at least as wide as the element it opens from.</summary>
	internal void SetAnchorWidth(double width) => _templateSettings.FlyoutContentMinWidth = width;
}

public sealed partial class ToggleSwitch
{
	readonly ToggleSwitchTemplateSettings _templateSettings = new ToggleSwitchTemplateSettings();

	public ToggleSwitchTemplateSettings TemplateSettings
	{
		get
		{
			_templateSettings.Update(IsOn);
			return _templateSettings;
		}
	}
}

public partial class ToolTip
{
	readonly ToolTipTemplateSettings _templateSettings = new ToolTipTemplateSettings();

	public ToolTipTemplateSettings TemplateSettings => _templateSettings;
}

/// <summary>Measures accelerator texts for the template settings of the command buttons.</summary>
static class TemplateSettingsText
{
	public static double Width(global::System.Windows.FrameworkElement peer, string? text)
	{
		if (string.IsNullOrEmpty(text))
			return 0;
		using var layout = peer.Widget.CreatePangoLayout(text);
		layout.GetPixelSize(out int width, out _);
		return width;
	}
}
