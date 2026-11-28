using System.Linq;
using System.Windows.Media;
using System.Windows.Shapes;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Samples;

/// <summary>
/// WPF-Samples "PerMonitorDPI/FormattedTextExample": on Loaded the window turns "FABLE" into a flattened path (at
/// the window's DPI) that the XAML ball animation follows.
/// </summary>
public class FormattedTextExampleTests : WpfUiWindowTest<FormattedTextExample.MainWindow>
{
	FormattedTextExample.MainWindow Window => (FormattedTextExample.MainWindow)App.Window;

	[WpfUiFact]
	public void Loaded_fills_the_path_with_the_flattened_text_outline()
	{
		var data = App.Invoke(() => (PathGeometry)Window.path.Data);
		Assert.NotEmpty(data.Figures);
		Assert.All(data.Figures.SelectMany(f => f.Segments), s => Assert.IsType<LineSegment>(s));
		Assert.True(App.Invoke(() => data.Bounds.Width) > 100);
	}

	[WpfUiFact]
	public void The_ball_animation_follows_the_same_path()
	{
		Assert.Same(App.Invoke(() => Window.path.Data), App.Invoke(() => Window.matrixAnimation.PathGeometry));
	}
}
