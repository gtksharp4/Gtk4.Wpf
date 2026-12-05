using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// TemplateSettings of the ProgressBar. The two indeterminate segments are 40 % and 60 % of the bar width and sweep
/// from before the left edge to past the right one, as in the Fluent template; the layer sweeps one segment itself, so
/// the values are what a custom template would animate with. The ellipse values, the mid position and the length delta
/// belong to animations the layer does not run and stay 0.
/// </summary>
public partial class ProgressBar
{
	readonly ProgressBarTemplateSettings _templateSettings = new ProgressBarTemplateSettings();

	public ProgressBarTemplateSettings TemplateSettings => _templateSettings;

	void UpdateTemplateSettings()
	{
		double width = ActualWidth;
		double indicator = width * 0.4;
		double indicator2 = width * 0.6;
		var s = _templateSettings;
		s.ClipRect.Rect = new Rect(0, 0, width, ActualHeight);
		s.ContainerAnimationStartPosition = indicator * -1.0;
		s.ContainerAnimationEndPosition = indicator * 3.0;
		s.Container2AnimationStartPosition = indicator2 * -1.5;
		s.Container2AnimationEndPosition = indicator2 * 1.66;
	}
}
