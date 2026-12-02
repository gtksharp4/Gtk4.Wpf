using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>
/// An expanded TreeView as WPF's Aero2 draws it (measured from a real WPF rendering at 100% DPI): each nesting level
/// indents by the 19 px toggle column, a leaf keeps the column without a toggle, rows are 16 px apart without gaps,
/// and the toggle is the 7 px triangle.
/// </summary>
public class TreeViewAppearanceTests : WpfGtkTestBase
{
	static TreeViewItem Item(string header, bool expanded, params TreeViewItem[] children)
	{
		var item = new TreeViewItem { Header = header, IsExpanded = expanded };
		foreach (var child in children) item.Items.Add(child);
		return item;
	}

	static (WpfWindow Win, TreeView Tree, TreeViewItem[] Items) Shown()
	{
		var hans = Item("Hans Meier", true);
		var smoothies = Item("Smoothies GmbH", true, Item("Chantal Obst", true), hans);
		var customers = Item("Customers", true, smoothies, Item("StartUp Coffee", true));
		var notes = Item("Notes", true);
		var collapsed = Item("Collapsed", false, Item("hidden", true));
		var tree = new TreeView { Margin = new Thickness(10) };
		tree.Items.Add(customers);
		tree.Items.Add(notes);
		tree.Items.Add(collapsed);
		var win = new WpfWindow { Content = tree, Width = 320, Height = 260 };
		win.Show();
		Assert.True(GtkPump.Until(() => tree.Widget.IsMapped && notes.Widget.Height > 0 && notes.Widget.IsMapped),
			"never laid out");
		GtkPump.For(250);
		return (win, tree, new[] { customers, smoothies, hans, notes, collapsed });
	}

	static (double X, double Y) Origin(Gtk.Widget widget, Gtk.Widget relativeTo)
	{
		widget.ComputeBounds(relativeTo, out var bounds);
		return (bounds.X, bounds.Y);
	}

	// A pixel of the toggle as composited on the tree's white background.
	// GTK reports child bounds from inside the tree's 1 px border and 1 px padding, which are drawn around them.
	const int Frame = 2;

	static (int R, int G, int B) Pixel(TreeView tree, TreeViewItem item, int x, int y)
	{
		var (ox, oy) = Origin(item.ToggleWidget!, tree.Widget);
		var cap = WidgetPixels.Capture(tree.Widget);
		return cap.At((int)ox + Frame + x, (int)oy + Frame + y);
	}

	[Fact]
	public void Each_nesting_level_is_indented_by_the_19_px_toggle_column() => Run(() =>
	{
		var (win, tree, items) = Shown();
		try
		{
			var root = items[0].Widget;
			double x0 = Origin(items[0].Widget, tree.Widget).X;
			Assert.Equal(x0 + 19, Origin(items[1].Widget, tree.Widget).X);
			Assert.Equal(x0 + 38, Origin(items[2].Widget, tree.Widget).X);
			Assert.Equal(19, Origin(items[0].HeaderWidget!, root).X);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Rows_follow_each_other_without_spacing_16_px_apart_in_Segoe_UI() => Run(() =>
	{
		var (win, tree, items) = Shown();
		try
		{
			double customers = Origin(items[0].Widget, tree.Widget).Y;
			double smoothies = Origin(items[1].Widget, tree.Widget).Y;
			double notes = Origin(items[3].Widget, tree.Widget).Y;
			double collapsed = Origin(items[4].Widget, tree.Widget).Y;
			// No spacing: each row starts where the previous header row ends, whatever the font.
			double row = items[3].Widget.Height;
			Assert.Equal(row, smoothies - customers);
			Assert.Equal(row, collapsed - notes);
			// 16 px is WPF's row for Segoe UI 12 (a substitute font has another line height).
			if (SegoeUi.Installed)
				Assert.Equal(16, row);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_leaf_keeps_the_toggle_column_but_draws_no_toggle() => Run(() =>
	{
		var (win, tree, items) = Shown();
		try
		{
			var notes = items[3];
			Assert.Equal(19, notes.ToggleWidget!.Width);
			Assert.Equal(19, Origin(notes.HeaderWidget!, notes.Widget).X);
			for (int y = 0; y < 16; y++)
				for (int x = 0; x < 19; x++)
					Assert.Equal((0xFF, 0xFF, 0xFF), Pixel(tree, notes, x, y));
		}
		finally { win.Close(); }
	});

	// Paints the toggle on white and returns each pixel as (R, G, B), row by row (toggle coordinates).
	static (int R, int G, int B)[,] Paint(bool expanded, bool hot)
	{
		const int w = TreeViewItem.ToggleColumnWidth, h = TreeViewItem.ToggleHeight;
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
		using (var cr = new Cairo.Context(surface))
		{
			cr.SetSourceRGB(1, 1, 1);
			cr.Paint();
			TreeViewItem.PaintToggleArt(cr, expanded, hot);
		}
		surface.Flush();
		var data = surface.Data;
		var pixels = new (int, int, int)[h, w];
		for (int y = 0; y < h; y++)
			for (int x = 0; x < w; x++)
			{
				int i = y * surface.Stride + x * 4; // BGRA, opaque
				pixels[y, x] = (data[i + 2], data[i + 1], data[i]);
			}
		return pixels;
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void The_toggle_reproduces_the_pixels_measured_from_WPF(bool expanded)
	{
		var pixels = Paint(expanded, false);
		var art = expanded ? TreeViewItem._expandedArt : TreeViewItem._collapsedArt;
		for (int y = 0; y < TreeViewItem.ToggleHeight; y++)
			for (int x = 0; x < TreeViewItem.ToggleColumnWidth; x++)
			{
				int ax = x - TreeViewItem.ArtX, ay = y - TreeViewItem.ArtY;
				int expected = ax >= 0 && ay >= 0 && ax < TreeViewItem.ArtWidth && ay < TreeViewItem.ArtHeight
					? art[ay * TreeViewItem.ArtWidth + ax] : 0xFF;
				Assert.InRange(pixels[y, x].G, expected - 1, expected + 1);
			}
	}

	[Fact]
	public void The_expanded_toggle_is_the_filled_down_right_triangle()
	{
		var pixels = Paint(true, false);
		Assert.Equal((0x27, 0x27, 0x27), pixels[10, 7]); // the bottom leg
		Assert.Equal((0x59, 0x59, 0x59), pixels[9, 11]); // the fill #595959
		Assert.Equal((0xFF, 0xFF, 0xFF), pixels[5, 5]);
	}

	[Fact]
	public void The_collapsed_toggle_is_the_hollow_right_pointing_triangle()
	{
		var pixels = Paint(false, false);
		Assert.Equal((0x81, 0x81, 0x81), pixels[8, 9]); // the left edge #818181
		Assert.Equal((0xFF, 0xFF, 0xFF), pixels[8, 10]); // the white fill
		Assert.Equal((0xC8, 0xC8, 0xC8), pixels[8, 12]); // the anti-aliased hypotenuse
	}

	[Fact]
	public void A_hot_toggle_uses_the_blue_stroke_and_fill()
	{
		Assert.Equal((0x82, 0xDF, 0xFB), Paint(true, true)[9, 11]);
		Assert.Equal((0xCC, 0xEE, 0xFB), Paint(false, true)[8, 10]);
		Assert.Equal((0x27, 0xC7, 0xF7), Paint(false, true)[8, 9]);
	}
}
