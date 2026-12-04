using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>TemplateSettings of the Expander: the height the content takes when expanded, measured at the current width.</summary>
public partial class Expander
{
	readonly ExpanderTemplateSettings _templateSettings = new ExpanderTemplateSettings();

	public ExpanderTemplateSettings TemplateSettings => _templateSettings;

	void UpdateTemplateSettings()
	{
		_content.Measure(new Size(ActualWidth > 0 ? ActualWidth : double.PositiveInfinity, double.PositiveInfinity));
		double height = _content.DesiredSize.Height + _contentHost.Padding.Top + _contentHost.Padding.Bottom;
		_templateSettings.ContentHeight = height;
		_templateSettings.NegativeContentHeight = -height;
	}
}
