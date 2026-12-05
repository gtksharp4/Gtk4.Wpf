namespace Microsoft.UI.Xaml.Controls;

/// <summary>CloseButtonStyle and TemplateSettings of the InfoBar.</summary>
public partial class InfoBar
{
	readonly InfoBarTemplateSettings _templateSettings = new InfoBarTemplateSettings();

	public static DependencyProperty CloseButtonStyleProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonStyle), typeof(Style), typeof(InfoBar), new PropertyMetadata(null!));

	public static DependencyProperty TemplateSettingsProperty { get; } = DependencyProperty.Register(
		nameof(TemplateSettings), typeof(InfoBarTemplateSettings), typeof(InfoBar), new PropertyMetadata(null!));

	/// <summary>The style of the close button; the size, margin and background the bar sets itself keep their values.</summary>
	public Style CloseButtonStyle
	{
		get => (Style)GetValue(CloseButtonStyleProperty);
		set => SetValue(CloseButtonStyleProperty, value);
	}

	/// <summary>The icon element built from IconSource (null when there is none; the bar then draws its severity icon).</summary>
	public InfoBarTemplateSettings TemplateSettings => _templateSettings;

	void ApplyMemberToPeer(DependencyProperty dp, object? value)
	{
		if (dp == CloseButtonStyleProperty)
			_close.Style = (Style)value!;
		else if (dp == IconSourceProperty)
			_templateSettings.IconElement = (IconSourceElements.Create((IconSource)value!) as IconElement)!;
	}
}
