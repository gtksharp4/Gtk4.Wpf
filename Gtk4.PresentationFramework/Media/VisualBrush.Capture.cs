namespace System.Windows.Media;

public partial class VisualBrush
{
	/// <summary>
	/// Renders the source element into a surface now (the print path of the WinUI layer); null until the hosted source
	/// is drawable. Setting <see cref="Visual"/> to null afterwards releases the hosting.
	/// </summary>
	internal Cairo.ImageSurface? CaptureSurface() => Visual is UIElement element ? RenderSource(element) : null;
}
