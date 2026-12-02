using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// DataGrid row selection as WPF's Aero2 theme draws it: a click on any cell selects the row, the selected row's
/// cells carry the selected classes (highlight when the grid has keyboard focus within, inactive highlight
/// otherwise), and the selection follows SelectedItem and survives a rebuild.
/// </summary>
public class DataGridSelectionTests : WpfGtkTestBase
{
	public class Row
	{
		public string Name { get; set; } = "";
		public string City { get; set; } = "";
	}

	static (WpfWindow Win, DataGrid Grid, ObservableCollection<Row> Items) Shown()
	{
		var items = new ObservableCollection<Row>
		{
			new Row { Name = "a", City = "Rome" },
			new Row { Name = "b", City = "Paris" },
			new Row { Name = "c", City = "Berlin" },
		};
		var grid = new DataGrid { AutoGenerateColumns = false, ItemsSource = items };
		grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name") });
		grid.Columns.Add(new DataGridTextColumn { Header = "City", Binding = new Binding("City") });
		var win = new WpfWindow { Content = grid, Width = 400, Height = 300 };
		win.Show();
		Assert.True(GtkPump.Until(() => grid.Widget.IsMapped && grid.ActualWidth > 0), "never laid out");
		return (win, grid, items);
	}

	static Gtk.Widget CellWidget(DataGrid grid, int row, int column) =>
		grid.RowContainers[row].Presenter!.Cells[column].Widget;

	static bool IsSelected(DataGrid grid, int row) =>
		Enumerable.Range(0, 2).All(c => CellWidget(grid, row, c).HasCssClass(DataGrid.SelectedClass));

	static bool IsActive(DataGrid grid, int row) =>
		Enumerable.Range(0, 2).All(c => CellWidget(grid, row, c).HasCssClass(DataGrid.SelectedActiveClass));

	static void Click(Gtk.Widget widget)
	{
		var model = widget.ObserveControllers();
		var clicks = new List<Gtk.GestureClick>();
		for (uint i = 0; i < model.NItems; i++)
			if (model.GetObject(i) is Gtk.GestureClick click) clicks.Add(click);
		Assert.NotEmpty(clicks);
		foreach (var click in clicks) GLib.Signal.Emit(click, "pressed", 1, 4.0, 4.0);
	}

	[Fact]
	public void Click_on_a_cell_that_is_not_the_first_selects_the_row() => Run(() =>
	{
		var (win, grid, items) = Shown();
		try
		{
			var raised = 0;
			grid.SelectionChanged += (s, e) => raised++;

			Click(CellWidget(grid, 1, 1));

			Assert.Same(items[1], grid.SelectedItem);
			Assert.Equal(1, raised);
			Assert.True(IsSelected(grid, 1));
			Assert.False(IsSelected(grid, 0));
			Assert.False(IsSelected(grid, 2));
			Assert.True(grid.RowContainers[1].IsSelected);
			Assert.All(grid.RowContainers[1].Presenter!.Cells, c => Assert.True(c.IsSelected));
			Assert.False(grid.RowContainers[0].IsSelected);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Programmatic_SelectedItem_marks_the_row_and_moves_with_it() => Run(() =>
	{
		var (win, grid, items) = Shown();
		try
		{
			grid.SelectedItem = items[0];
			Assert.True(IsSelected(grid, 0));
			Assert.True(grid.RowContainers[0].IsSelected);

			grid.SelectedItem = items[2];
			Assert.False(IsSelected(grid, 0));
			Assert.False(grid.RowContainers[0].IsSelected);
			Assert.True(IsSelected(grid, 2));

			grid.SelectedItem = null;
			Assert.False(IsSelected(grid, 2));
		}
		finally { win.Close(); }
	});

	[Fact]
	public void SelectedItem_binding_drives_the_highlight() => Run(() =>
	{
		var (win, grid, items) = Shown();
		try
		{
			var holder = new Holder { Selected = items[1] };
			grid.SetBinding(DataGrid.SelectedItemProperty, new Binding("Selected") { Source = holder, Mode = BindingMode.TwoWay });
			Assert.True(IsSelected(grid, 1));

			Click(CellWidget(grid, 2, 0));
			Assert.Same(items[2], holder.Selected);
			Assert.True(IsSelected(grid, 2));
			Assert.False(IsSelected(grid, 1));
		}
		finally { win.Close(); }
	});

	public class Holder
	{
		public object? Selected { get; set; }
	}

	[Fact]
	public void Selection_survives_a_rebuild_of_the_rows() => Run(() =>
	{
		var (win, grid, items) = Shown();
		try
		{
			grid.SelectedItem = items[1];
			items.Add(new Row { Name = "d", City = "Oslo" });
			Assert.Same(items[1], grid.SelectedItem);
			Assert.True(IsSelected(grid, 1));
			Assert.False(IsSelected(grid, 0));
			Assert.False(IsSelected(grid, 3));

			// A new rows list holding the same item: the new cells are marked.
			grid.ItemsSource = items.Reverse().ToList();
			Assert.True(IsSelected(grid, 2));
			Assert.False(IsSelected(grid, 0));
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Selection_is_inactive_until_the_grid_has_keyboard_focus_within() => Run(() =>
	{
		var (win, grid, items) = Shown();
		try
		{
			Keyboard.ClearFocus(); // showing the window may have focused the grid
			grid.SelectedItem = items[0];
			Assert.True(IsSelected(grid, 0));
			Assert.False(grid.IsKeyboardFocusWithin);
			Assert.False(IsActive(grid, 0));

			Click(CellWidget(grid, 0, 1));
			Assert.True(grid.IsKeyboardFocusWithin);
			Assert.True(IsActive(grid, 0));

			Keyboard.ClearFocus();
			Assert.False(grid.IsKeyboardFocusWithin);
			Assert.True(IsSelected(grid, 0));
			Assert.False(IsActive(grid, 0));
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Selection_colors_are_the_Aero2_highlight_and_inactive_highlight() => Run(() =>
	{
		var grid = new DataGrid { AutoGenerateColumns = false };
		_ = grid.Widget;
		string css = grid.BuildChromeCss();
		Assert.Contains(".wpf-datagrid-cell.wpf-datagrid-selected { background-color: #F0F0F0; "
			+ "background-image: none; color: #000000; }", css);
		Assert.Contains(".wpf-datagrid-cell.wpf-datagrid-selected.wpf-datagrid-selected-active { "
			+ "background-color: #0078D7; color: #FFFFFF; }", css);
	});
}
