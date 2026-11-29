using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Samples;

/// <summary>
/// WPF-Samples "PerMonitorDPI/TextFormatting", unmodified: the window formats the TextBox text with a TextFormatter
/// into a DrawingGroup, which a DrawingBrush paints into the rectangle. Pixel checks, relations only: font metrics
/// differ by OS.
/// </summary>
// The StartupUri "MainWindow.xaml" is ambiguous among the samples compiled into this assembly, so the window is
// created by hand; App.xaml still supplies the resources.
public sealed class SampleApp : global::TextFormatting.App
{
	protected override void OnStartup(StartupEventArgs e)
	{
		// The sample's GenericTextRunProperties throws "Specific Culture Required" for CurrentUICulture, as it would
		// in WPF: a CI runner with a C/POSIX locale has the invariant UI culture, and the throw in Window_Loaded
		// ends the test process. Give the GTK thread a specific culture there.
		var ui = System.Globalization.CultureInfo.CurrentUICulture;
		if (ui.IsNeutralCulture || ui.Equals(System.Globalization.CultureInfo.InvariantCulture))
			System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
		StartupUri = null;
		var window = new global::TextFormatting.MainWindow();
		MainWindow = window;
		window.Show();
	}
}

public class TextFormattingSampleTests : WpfUiTest<SampleApp>
{
	global::TextFormatting.MainWindow Window => (global::TextFormatting.MainWindow)App.Window;

	// Dark ink of the black text (the rectangle itself is transparent over the CornSilk window).
	sealed class Shot : IDisposable
	{
		readonly byte[] _data;
		readonly Cairo.ImageSurface _surface;

		public Shot(Cairo.ImageSurface surface)
		{
			surface.Flush();
			_surface = surface;
			_data = surface.Data;
		}

		public void Dispose() => _surface.Dispose();

		public int Width => _surface.Width;
		public int Height => _surface.Height;

		public bool IsInk(int x, int y)
		{
			int i = y * _surface.Stride + x * 4;
			return _data[i + 3] > 200 && _data[i + 2] < 90 && _data[i + 1] < 90 && _data[i] < 90;
		}

		public double CentroidX()
		{
			long sum = 0, n = 0;
			for (int y = 0; y < Height; y++)
				for (int x = 0; x < Width; x++)
					if (IsInk(x, y))
					{
						sum += x;
						n++;
					}
			return n == 0 ? 0 : (double)sum / n;
		}

		public (int Count, int MinX, int MaxX, int Rows) Ink()
		{
			int count = 0, minX = int.MaxValue, maxX = -1, rows = 0;
			bool inRow = false;
			for (int y = 0; y < Height; y++)
			{
				int rowInk = 0;
				for (int x = 0; x < Width; x++)
					if (IsInk(x, y))
					{
						rowInk++;
						count++;
						minX = Math.Min(minX, x);
						maxX = Math.Max(maxX, x);
					}
				if (rowInk > 0 && !inRow) rows++;
				inRow = rowInk > 0;
			}
			return (count, minX, maxX, rows);
		}
	}

	Rectangle Target => App.Invoke(() =>
	{
		var panel = (DockPanel)Window.Content;
		var grid = (Grid)panel.Children[panel.Children.Count - 1];
		return (Rectangle)((Border)grid.Children[1]).Child;
	});

	Shot Capture(UIElement element) => App.Invoke(() =>
	{
		var widget = element.Widget;
		int w = widget.Width, h = widget.Height;
		using var paintable = new Gtk.WidgetPaintable(widget);
		using var snapshot = new Gtk.Snapshot();
		paintable.Snapshot(snapshot, w, h);
		using var node = snapshot.FreeToNode();
		var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, Math.Max(1, w), Math.Max(1, h));
		if (node != null)
		{
			using var cr = new Cairo.Context(surface);
			node.Draw(cr);
		}
		return new Shot(surface);
	});

	(int Count, int MinX, int MaxX, int Rows) InkOf(UIElement element)
	{
		using var shot = Capture(element);
		return shot.Ink();
	}

	double CentroidXOf(UIElement element)
	{
		using var shot = Capture(element);
		return shot.CentroidX();
	}

	(int Count, int MinX, int MaxX, int Rows) PaintedInk()
	{
		var target = Target;
		App.WaitUntil(() => App.Invoke(() => target.Widget.Width > 100), description: "rectangle sized");
		(int Count, int MinX, int MaxX, int Rows) ink = default;
		App.WaitUntil(() =>
		{
			ink = InkOf(target);
			return ink.Count > 200;
		}, description: "formatted text painted");
		return ink;
	}

	[WpfUiFact]
	public void The_window_starts_and_the_text_is_formatted_into_the_drawing_group()
	{
		App.WaitUntil(() => App.Invoke(() => Window.myDrawingBrush.Drawing is DrawingGroup { Children.Count: > 0 }),
			description: "text formatted");
		App.Invoke(() => Assert.True(Window.fontFamilyCB.Items.Count > 0 && Window.fontSizeCB.Items.Count > 0));
	}

	[WpfUiFact]
	public void The_formatted_text_paints_inside_the_paragraph_width_on_several_lines()
	{
		var ink = PaintedInk();
		Assert.True(ink.Rows >= 4, $"expected several text lines, found {ink.Rows}");
		// The paragraph width is 96 * 6 DIPs; the text is clipped to the rectangle but must also wrap there.
		Assert.True(ink.MaxX <= 96 * 6 + 12, $"the text runs past the paragraph width: {ink.MaxX}");
		Assert.True(ink.MinX < 40, $"left-aligned text should start at the left edge: {ink.MinX}");
	}

	[WpfUiFact]
	public void Right_alignment_moves_the_text_to_the_right()
	{
		PaintedInk();
		double left = CentroidXOf(Target);
		App.Invoke(() => Window.rightAlign.IsChecked = true);
		App.WaitUntil(() => CentroidXOf(Target) > left + 10, description: "right aligned text");
	}

	[WpfUiFact]
	public void A_larger_font_size_makes_the_text_taller()
	{
		var small = PaintedInk();
		App.Invoke(() => Window.fontSizeCB.SelectedIndex = Window.fontSizeCB.SelectedIndex + 6);
		(int Count, int MinX, int MaxX, int Rows) large = default;
		App.WaitUntil(() =>
		{
			large = InkOf(Target);
			return large.Count > small.Count * 2 || large.Count > 0 && large.Rows < small.Rows;
		}, description: "larger text");
		Assert.True(large.Rows < small.Rows || large.Count > small.Count,
			$"larger text did not change the painting: {small} vs {large}");
	}

	[WpfUiFact]
	public void Editing_the_text_repaints_with_the_new_text()
	{
		PaintedInk();
		App.Invoke(() => Window.textToFormat.Text = "Hi");
		App.WaitUntil(() =>
		{
			var ink = InkOf(Target);
			return ink.Rows == 1 && ink.Count > 20 && ink.MaxX < 100;
		}, description: "single short line");
	}
}
