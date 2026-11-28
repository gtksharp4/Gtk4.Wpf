using System;
using System.Collections;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Column and row definitions are logical children of their grid, as in WPF.</summary>
public class GridDefinitionParentingTests : WpfGtkTestBase
{
	sealed class Sizes
	{
		public GridLength W { get; set; } = new GridLength(70);
		public GridLength H { get; set; } = new GridLength(20);
	}

	[Fact]
	public void Added_definitions_get_the_grid_as_parent() => Run(() =>
	{
		var grid = new Grid();
		var col = new ColumnDefinition();
		var row = new RowDefinition();
		grid.ColumnDefinitions.Add(col);
		grid.RowDefinitions.Add(row);

		Assert.Same(grid, col.Parent);
		Assert.Same(grid, row.Parent);
		Assert.IsAssignableFrom<DefinitionBase>(col);
		Assert.IsAssignableFrom<DefinitionBase>(row);
	});

	[Fact]
	public void Removing_or_clearing_definitions_unparents_them() => Run(() =>
	{
		var grid = new Grid();
		var a = new ColumnDefinition();
		var b = new ColumnDefinition();
		var r = new RowDefinition();
		grid.ColumnDefinitions.Add(a);
		grid.ColumnDefinitions.Add(b);
		grid.RowDefinitions.Add(r);

		grid.ColumnDefinitions.Remove(a);
		Assert.Null(a.Parent);
		Assert.Same(grid, b.Parent);
		grid.ColumnDefinitions.Clear();
		grid.RowDefinitions.Clear();
		Assert.Null(b.Parent);
		Assert.Null(r.Parent);
	});

	[Fact]
	public void A_definition_cannot_belong_to_two_grids() => Run(() =>
	{
		var col = new ColumnDefinition();
		new Grid().ColumnDefinitions.Add(col);
		Assert.Throws<ArgumentException>(() => new Grid().ColumnDefinitions.Add(col));
	});

	[Fact]
	public void The_logical_children_list_definitions_before_the_children() => Run(() =>
	{
		var grid = new Grid();
		var col = new ColumnDefinition();
		var row = new RowDefinition();
		var child = new Button();
		grid.ColumnDefinitions.Add(col);
		grid.RowDefinitions.Add(row);
		grid.Children.Add(child);

		var items = LogicalTreeHelper.GetChildren(grid).Cast<object>().ToArray();
		Assert.Equal(new object[] { col, row, child }, items);
	});

	[Fact]
	public void A_binding_on_a_definition_reads_the_grid_data_context() => Run(() =>
	{
		var grid = new Grid { DataContext = new Sizes() };
		var col = new ColumnDefinition();
		var row = new RowDefinition();
		BindingOperations.SetBinding(col, ColumnDefinition.WidthProperty, new Binding("W"));
		BindingOperations.SetBinding(row, RowDefinition.HeightProperty, new Binding("H"));
		grid.ColumnDefinitions.Add(col);
		grid.RowDefinitions.Add(row);

		Assert.Equal(70, col.Width.Value);
		Assert.Equal(20, row.Height.Value);
		grid.DataContext = new Sizes { W = new GridLength(33) };
		Assert.Equal(33, col.Width.Value);
	});

	[Fact]
	public void A_definition_finds_the_resources_of_its_grid() => Run(() =>
	{
		var grid = new Grid();
		grid.Resources["k"] = "v";
		var col = new ColumnDefinition();
		grid.ColumnDefinitions.Add(col);

		Assert.Equal("v", col.FindResource("k"));
		grid.ColumnDefinitions.Remove(col);
		Assert.Null(col.TryFindResource("k"));
	});

	[Fact]
	public void SharedSizeGroup_is_a_dependency_property_on_the_base() => Run(() =>
	{
		var col = new ColumnDefinition { SharedSizeGroup = "g" };
		Assert.Equal("g", col.GetValue(DefinitionBase.SharedSizeGroupProperty));
	});
}
