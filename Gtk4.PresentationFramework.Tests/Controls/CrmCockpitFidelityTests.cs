using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// CRM's Cockpit next to the WPF original: DataGrid chrome (WPF's default look, driven by its properties), a 24 px
/// search Image whose bitmap is 128 px, and a Label whose implicit style sets MinWidth.
/// </summary>
public class CrmCockpitFidelityTests : WpfGtkTestBase
{
	const double Gutter = 0; // the row headers are children of the body, so its bounds include them

	static void Shown(WpfWindow win, FrameworkElement probe)
	{
		win.Show();
		Assert.True(GtkPump.Until(() => probe.Widget.IsMapped && probe.ActualWidth > 0), "never laid out");
		GtkPump.Until(() => false, 200);
	}

	[Fact]
	public void DataGrid_chrome_is_WPFs_default_look_with_black_grid_lines() => Run(() =>
	{
		var grid = new DataGrid { ItemsSource = new[] { "a" } };
		_ = grid.Widget;

		string css = grid.ChromeCss;
		Assert.Contains("border: 1px solid #688CAF", css);
		Assert.Contains("background-color: #F0F0F0", css);
		Assert.Contains("border-right: 1px solid rgba(0,0,0,1)", css);
		Assert.Contains("border-bottom: 1px solid rgba(0,0,0,1)", css);
		Assert.Contains(".wpf-datagrid-row-header { min-width: 5px", css);
	});

	[Fact]
	public void DataGrid_header_and_rows_extend_to_the_grids_right_edge_with_a_filler() => Run(() =>
	{
		var grid = new DataGrid { ItemsSource = new[] { "a", "b" } };
		var win = new WpfWindow { Width = 500, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			var body = grid._grid!;
			var header = body.GetChildAt(1, 0)!;
			var cell = body.GetChildAt(1, 1)!;
			Assert.True(header.HasCssClass(DataGrid.HeaderFillerClass));
			Assert.True(cell.HasCssClass(DataGrid.CellFillerClass));
			Assert.True(cell.HasCssClass(DataGrid.CellClass));
			Assert.True(body.ComputeBounds(body, out var all));
			double bodyWidth = all.Width;
			Assert.True(body.GetChildAt(0, 0)!.ComputeBounds(body, out var first));
			Assert.True(first.Width < bodyWidth / 2, "the column should keep its natural width");
			Assert.True(header.ComputeBounds(body, out var h));
			Assert.True(cell.ComputeBounds(body, out var c));
			Assert.True(h.X + h.Width + Gutter >= bodyWidth - 1, $"header ends at {h.X + h.Width} of {bodyWidth}");
			Assert.True(c.X + c.Width + Gutter >= bodyWidth - 1, $"row ends at {c.X + c.Width} of {bodyWidth}");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void DataGrid_without_columns_still_has_a_header_row() => Run(() =>
	{
		var grid = new DataGrid { AutoGenerateColumns = false };
		var win = new WpfWindow { Width = 300, Height = 200, Content = grid };
		try
		{
			Shown(win, grid);
			var header = grid._grid!.GetChildAt(0, 0);
			Assert.NotNull(header);
			Assert.True(header!.HasCssClass(DataGrid.HeaderClass));
			Assert.True(header.ComputeBounds(header, out var hb));
			Assert.True(hb.Height >= 7, $"header strip is {hb.Height} px");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void DataGrid_without_columns_and_column_headers_hidden_has_no_header_row() => Run(() =>
	{
		var grid = new DataGrid { AutoGenerateColumns = false, HeadersVisibility = DataGridHeadersVisibility.Row };
		_ = grid.Widget;
		Assert.Null(grid._grid!.GetChildAt(0, 0));
	});

	[Fact]
	public void DataGrid_chrome_follows_its_properties() => Run(() =>
	{
		var grid = new DataGrid { ItemsSource = new[] { "a" } };
		_ = grid.Widget;

		grid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
		grid.HorizontalGridLinesBrush = new SolidColorBrush(Color.FromRgb(1, 2, 3));
		grid.RowBackground = Brushes.LightYellow;
		grid.HeadersVisibility = DataGridHeadersVisibility.Column;

		string css = grid.ChromeCss;
		Assert.Contains("border-right: none", css);
		Assert.Contains("border-bottom: 1px solid rgba(1,2,3,1)", css);
		Assert.Contains("background-color: rgba(255,255,224,1)", css);
		Assert.Null(grid._grid!.GetChildAt(-1, 1)); // no row headers
	});

	[Fact]
	public void DataGrid_headers_and_cells_carry_the_chrome_once_across_rebuilds() => Run(() =>
	{
		var items = new System.Collections.ObjectModel.ObservableCollection<string> { "a" };
		var grid = new DataGrid { ItemsSource = items };
		var win = new WpfWindow { Width = 300, Height = 200, Content = grid };
		try
		{
			Shown(win, grid);
			items.Add("b");
			GtkPump.Until(() => false, 100);
			var header = grid._grid!.GetChildAt(0, 0)!;
			var cell = grid._grid.GetChildAt(0, 1)!;
			Assert.True(header.HasCssClass(DataGrid.HeaderClass));
			Assert.True(cell.HasCssClass(DataGrid.CellClass));
			Assert.Equal(0f, ((Gtk.Label)header).Xalign);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void An_Image_with_an_explicit_size_keeps_it_when_its_bitmap_is_larger() => Run(() =>
	{
		var bitmap = BitmapSource.Create(128, 128, 96, 96, PixelFormats.Bgra32, null, new byte[128 * 128 * 4], 128 * 4);
		var image = new Image
		{
			Source = bitmap, Width = 24, Height = 23,
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		};
		var only = new Image
		{
			Source = bitmap, Width = 32,
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(0, 50, 0, 0),
		};
		var grid = new Grid();
		grid.Children.Add(image);
		grid.Children.Add(only);
		var win = new WpfWindow { Width = 400, Height = 300, Content = grid };
		try
		{
			Shown(win, image);
			Assert.Equal(24, image.ActualWidth, 1);
			Assert.Equal(23, image.ActualHeight, 1);
			Assert.Equal(32, only.ActualWidth, 1);
			Assert.Equal(32, only.ActualHeight, 1); // the square source keeps its aspect
		}
		finally { win.Close(); }
	});

	// CRM's search box: Width="120" Height="23" at a Left/Top margin in a Grid (GTK made it 168x34).
	[Fact]
	public void A_TextBox_in_a_Grid_takes_exactly_its_explicit_size() => Run(() =>
	{
		var box = new TextBox
		{
			Width = 120, Height = 23, Margin = new Thickness(68, 78, 0, 0),
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		};
		var grid = new Grid();
		grid.Children.Add(box);
		var win = new WpfWindow { Width = 400, Height = 300, Content = grid };
		try
		{
			Shown(win, box);
			Assert.True(box.Widget.ComputeBounds(grid.Widget, out var b));
			Assert.Equal(68, b.X, 1);
			Assert.Equal(78, b.Y, 1);
			Assert.Equal(120, b.Width, 1);
			Assert.Equal(23, b.Height, 1);

			box.Height = double.NaN;
			Assert.False(box.Widget.HasCssClass("wpf-explicit-height"));
		}
		finally { win.Close(); }
	});

	[Theory]
	[InlineData(HorizontalAlignment.Right, 280)]
	[InlineData(HorizontalAlignment.Center, 140)]
	[InlineData(HorizontalAlignment.Stretch, 140)]
	public void An_explicit_Width_narrower_than_the_natural_size_is_placed_by_alignment(
		HorizontalAlignment alignment, double x) => Run(() =>
	{
		var box = new TextBox
		{
			Width = 120, HorizontalAlignment = alignment, VerticalAlignment = VerticalAlignment.Top,
		};
		var grid = new Grid { Width = 400, HorizontalAlignment = HorizontalAlignment.Left };
		grid.Children.Add(box);
		var win = new WpfWindow { Width = 500, Height = 300, Content = grid };
		try
		{
			Shown(win, box);
			Assert.True(box.Widget.ComputeBounds(grid.Widget, out var b));
			Assert.Equal(120, b.Width, 1);
			Assert.Equal(x, b.X, 1);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void MinWidth_from_an_implicit_style_widens_a_short_Label() => Run(() =>
	{
		var style = new Style(typeof(Label));
		style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 100.0));
		style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Right));
		var label = new Label
		{
			Content = "Cid", HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		};
		var grid = new Grid();
		grid.Resources[typeof(Label)] = style;
		grid.Children.Add(label);
		var win = new WpfWindow { Width = 400, Height = 300, Content = grid };
		try
		{
			Shown(win, label);
			Assert.Equal(100, label.ActualWidth, 1);

			label.MinWidth = 0;
			Assert.True(GtkPump.Until(() => label.ActualWidth < 60), $"still {label.ActualWidth}");
		}
		finally { win.Close(); }
	});
}
