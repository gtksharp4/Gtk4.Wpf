using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>A block underline sits at the font's post-table offset below the baseline with its thickness, as WPF's.</summary>
public class TextUnderlineTests : WpfGtkTestBase
{
	const double Size = 22;

	static TextBlock Block(string text = "Customers") => new TextBlock
	{
		Text = text, FontFamily = new FontFamily("Segoe UI"), FontSize = Size, FontWeight = FontWeights.Bold,
		TextDecorations = TextDecorations.Underline, Foreground = Brushes.Black,
		HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
	};

	// Shows the block and returns its snapshot: ink per pixel row (0-255 darkness summed over a row's width) and widths.
	static (double[] Rows, int Width, int Height) Shown(TextBlock tb, Action<WpfWindow>? check = null)
	{
		var win = new WpfWindow { Content = tb, Width = 300, Height = 160, Background = Brushes.White };
		try
		{
			win.Show();
			GtkState.Require(() => tb.IsWidgetCreated && tb.Widget.IsMapped && tb.Widget.Width > 0, "allocated", tb);
			GtkPump.For(400);
			check?.Invoke(win);
			int w = tb.Widget.Width, h = tb.Widget.Height;
			using var paintable = new Gtk.WidgetPaintable(tb.Widget);
			using var snapshot = new Gtk.Snapshot();
			paintable.Snapshot(snapshot, w, h);
			using var node = snapshot.FreeToNode();
			using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
			using (var cr = new Cairo.Context(surface)) node.Draw(cr);
			surface.Flush();
			var data = surface.Data;
			var rows = new double[h];
			for (int y = 0; y < h; y++)
				for (int x = 0; x < w; x++)
				{
					int i = y * surface.Stride + x * 4;
					rows[y] += data[i + 3] / 255.0;
				}
			return (rows, w, h);
		}
		finally { win.Close(); }
	}

	[Fact]
	public void The_block_underline_is_painted_by_the_label_not_by_a_Pango_attribute() => Run(() =>
	{
		var tb = Block();
		Assert.True(tb.OwnsUnderline);
		Assert.DoesNotContain("underline=", tb.BuildMarkup(ownUnderline: true));
		Assert.Contains("underline=", tb.BuildMarkup());
	});

	[Fact]
	public void An_underline_with_formatted_runs_stays_a_Pango_attribute() => Run(() =>
	{
		var tb = Block("");
		tb.Inlines.Add(new Run("plain "));
		tb.Inlines.Add(new Run("red") { Foreground = Brushes.Red });
		Assert.False(tb.OwnsUnderline);
	});

	[Fact]
	public void The_underline_lies_at_the_baseline_plus_the_font_offset_within_half_a_pixel() => Run(() =>
	{
		var tb = Block();
		double baselineY = 0;
		var (rows, w, _) = Shown(tb, window =>
		{
			var label = (Gtk.Label)typeof(TextBlock).GetField("_label", System.Reflection.BindingFlags.NonPublic
				| System.Reflection.BindingFlags.Instance)!.GetValue(tb)!;
			var rect = Assert.Single(tb.UnderlineRects(label));
			using var iter = label.Layout.Iter;
			label.GetLayoutOffsets(out _, out int dy);
			double baseline = dy + iter.Baseline / 1024.0;
			baselineY = baseline;
			var font = iter.RunReadonly.Item!.Analysis.Font!;
			var (position, thickness) = FontUnderline.Measure(font);
			Assert.InRange(rect.Top + thickness / 2, baseline - position - 0.5, baseline - position + 0.5);
			Assert.Equal(TextBlock.RenderedThickness(thickness), rect.Thickness, 3);
			if (OperatingSystem.IsWindows()) Assert.Equal(1.44, rect.Thickness, 1);
		});
		// below the baseline "Customers" has no ink but the underline: one solid row and at most one faint row
		var below = Enumerable.Range((int)Math.Ceiling(baselineY), rows.Length - (int)Math.Ceiling(baselineY))
			.Where(y => rows[y] > w * 0.05).ToList();
		Assert.InRange(below.Count, 1, 2);
		Assert.True(rows[below[0]] > w * 0.9, "first row " + rows[below[0]]);
		// WPF's 22 px Segoe UI Bold underline is 1.44 px: the second row has about 0.44 coverage, not the table's 0.28
		if (!OperatingSystem.IsWindows()) return;
		Assert.Equal(2, below.Count);
		Assert.InRange(rows[below[1]] / rows[below[0]], 0.38, 0.5);
	});

	[Fact]
	public void The_offset_and_thickness_are_the_Segoe_UI_Bold_post_table_values() => Run(() =>
	{
		if (!OperatingSystem.IsWindows()) return;
		var tb = Block();
		Shown(tb, window =>
		{
			var label = (Gtk.Label)typeof(TextBlock).GetField("_label", System.Reflection.BindingFlags.NonPublic
				| System.Reflection.BindingFlags.Instance)!.GetValue(tb)!;
			using var iter = label.Layout.Iter;
			var (position, thickness) = FontUnderline.Measure(iter.RunReadonly.Item!.Analysis.Font!);
			// post table: underlinePosition -178, underlineThickness 119 of 2048 units
			Assert.Equal(-178.0 / 2048 * Size, position, 1);
			Assert.Equal(119.0 / 2048 * Size, thickness, 1);
		});
	});
}
