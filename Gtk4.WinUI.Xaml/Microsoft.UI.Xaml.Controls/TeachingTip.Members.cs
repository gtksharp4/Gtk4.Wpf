namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// TemplateSettings of the TeachingTip: IconElement is built from IconSource. The layer draws no highlight along the
/// tail, so TopLeftHighlightMargin and TopRightHighlightMargin stay 0.
/// </summary>
public partial class TeachingTip
{
	readonly TeachingTipTemplateSettings _templateSettings = new TeachingTipTemplateSettings();

	public static DependencyProperty TemplateSettingsProperty { get; } = DependencyProperty.Register(
		nameof(TemplateSettings), typeof(TeachingTipTemplateSettings), typeof(TeachingTip), new PropertyMetadata(null!));

	public TeachingTipTemplateSettings TemplateSettings => _templateSettings;

	void ApplyMemberToPeer(DependencyProperty dp, object? value)
	{
		if (dp == IconSourceProperty)
			_templateSettings.IconElement = (IconSourceElements.Create((IconSource)value!) as IconElement)!;
	}
}
