using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// TemplateSettings of the Expander: the height the content takes when expanded. While the content is shown it is the
/// laid-out height; while it is collapsed the content element is measured at the current width.
/// </summary>
public partial class Expander
{
	readonly ExpanderTemplateSettings _templateSettings = new ExpanderTemplateSettings();
	bool _watchingContentSize;

	public ExpanderTemplateSettings TemplateSettings => _templateSettings;

	void UpdateTemplateSettings()
	{
		if (!_watchingContentSize)
		{
			_watchingContentSize = true;
			_content.SizeChanged += (s, e) => UpdateTemplateSettings();
		}
		double height = _content.ActualHeight;
		if (height <= 0)
		{
			var target = _content.Content as UIElement ?? _content;
			target.Measure(new Size(ActualWidth > 0 ? ActualWidth : double.PositiveInfinity, double.PositiveInfinity));
			height = target.DesiredSize.Height;
		}
		height += _contentHost.Padding.Top + _contentHost.Padding.Bottom;
		_templateSettings.ContentHeight = height;
		_templateSettings.NegativeContentHeight = -height;
	}
}
