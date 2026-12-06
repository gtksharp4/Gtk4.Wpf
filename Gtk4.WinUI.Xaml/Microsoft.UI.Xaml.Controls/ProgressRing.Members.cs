namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// TemplateSettings of the ProgressRing: the longer side of the ring, and the dot diameter (a tenth of it, at least 1)
/// and its offset from the ring centre (half the ring less the dot) that a custom template draws with. The layer draws
/// the ring itself.
/// </summary>
public partial class ProgressRing
{
	readonly ProgressRingTemplateSettings _templateSettings = new ProgressRingTemplateSettings();

	public ProgressRingTemplateSettings TemplateSettings => _templateSettings;

	void UpdateTemplateSettings()
	{
		double side = global::System.Math.Max(ActualWidth, ActualHeight);
		double diameter = global::System.Math.Max(1, side * 0.1);
		_templateSettings.MaxSideLength = side;
		_templateSettings.EllipseDiameter = diameter;
		_templateSettings.EllipseOffset = new Thickness(0, side / 2 - diameter, 0, 0);
	}
}
