using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>Grid.IsSharedSizeScope and SharedSizeGroup: tracks of one group size alike across grids.</summary>
public class GridSharedSizeTests : WpfGtkTestBase
{
	const string Long = "A considerably longer label text";
	const string Short = "Hi";

	class Row
	{
		public Grid Grid = new Grid();
		public TextBlock Label = new TextBlock();
		public TextBlock Value = new TextBlock { Text = "value" };
	}

	static Row MakeRow(string label, string? group = "Label", bool star = false)
	{
		var row = new Row();
		row.Label.Text = label;
		row.Grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = star ? new GridLength(1, GridUnitType.Star) : GridLength.Auto, SharedSizeGroup = group,
		});
		row.Grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		row.Grid.Children.Add(row.Label);
		row.Grid.Children.Add(row.Value);
		Grid.SetColumn(row.Value, 1);
		return row;
	}

	static double X(UIElement element, UIElement relativeTo)
	{
		Assert.True(element.Widget.ComputeBounds(relativeTo.Widget, out var bounds));
		return bounds.X;
	}

	static void Show(WpfWindow window, params Row[] rows)
	{
		window.Show();
		GtkState.Require(() => rows.All(r => r.Value.ActualWidth > 0), "layout", rows[0].Value);
		GtkPump.For(200);
	}

	static double Natural(TextBlock text)
	{
		text.Widget.Measure(Gtk.Orientation.Horizontal, -1, out _, out int natural, out _, out _);
		return natural;
	}

	[Fact]
	public void Auto_columns_of_one_group_in_a_scope_take_the_largest_width() => Run(() =>
	{
		var a = MakeRow(Long);
		var b = MakeRow(Short);
		var panel = new StackPanel { Children = { a.Grid, b.Grid } };
		Grid.SetIsSharedSizeScope(panel, true);
		var window = new WpfWindow { Width = 500, Height = 200, Content = panel };
		try
		{
			Show(window, a, b);
			Assert.True(a.Label.ActualWidth > 20);
			Assert.Equal(a.Label.ActualWidth, b.Label.ActualWidth, 1);
			Assert.Equal(a.Grid.ColumnDefinitions[0].ActualWidth, b.Grid.ColumnDefinitions[0].ActualWidth, 1);
			Assert.Equal(a.Label.ActualWidth, b.Grid.ColumnDefinitions[0].ActualWidth, 1.5);
			Assert.Equal(X(a.Value, window), X(b.Value, window), 1);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void A_margined_member_sizes_the_group_for_every_grid() => Run(() =>
	{
		var a = MakeRow(Short);
		var b = MakeRow(Short);
		a.Label.Margin = new Thickness(30, 0, 0, 0);
		var panel = new StackPanel { Children = { a.Grid, b.Grid } };
		Grid.SetIsSharedSizeScope(panel, true);
		var window = new WpfWindow { Width = 500, Height = 200, Content = panel };
		try
		{
			Show(window, a, b);
			Assert.True(a.Grid.ColumnDefinitions[0].ActualWidth >= Natural(a.Label) + 30 - 1);
			Assert.Equal(a.Grid.ColumnDefinitions[0].ActualWidth, b.Grid.ColumnDefinitions[0].ActualWidth, 1);
			Assert.Equal(X(a.Value, window), X(b.Value, window), 1);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Without_a_scope_the_same_grids_size_independently() => Run(() =>
	{
		var a = MakeRow(Long);
		var b = MakeRow(Short);
		var panel = new StackPanel { Children = { a.Grid, b.Grid } };
		var window = new WpfWindow { Width = 500, Height = 200, Content = panel };
		try
		{
			Show(window, a, b);
			Assert.True(a.Label.ActualWidth > b.Label.ActualWidth + 20, $"{a.Label.ActualWidth} {b.Label.ActualWidth}");
			Assert.NotEqual(X(a.Value, window), X(b.Value, window));
		}
		finally { window.Close(); }
	});

	[Fact]
	public void ItemsControl_rows_in_a_scope_align_their_second_column() => Run(() =>
	{
		var rows = new List<Row>();
		var items = new ItemsControl
		{
			ItemsSource = new[] { Long, Short, "Mid size" },
			ItemTemplate = new DataTemplate
			{
				ItemFactory = item =>
				{
					var row = MakeRow((string)item!);
					rows.Add(row);
					return row.Grid;
				},
			},
		};
		Grid.SetIsSharedSizeScope(items, true);
		var window = new WpfWindow { Width = 500, Height = 300, Content = items };
		try
		{
			window.Show();
			GtkState.Require(() => rows.Count == 3 && rows.All(r => r.Value.ActualWidth > 0), "rows", items);
			GtkPump.For(200);
			Assert.Equal(3, rows.Count);
			var x = X(rows[0].Value, window);
			Assert.All(rows, r => Assert.Equal(x, X(r.Value, window), 1));
			Assert.True(x - X(rows[0].Label, window) > 20);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Shrinking_the_longest_text_shrinks_the_shared_column_in_every_grid() => Run(() =>
	{
		var a = MakeRow(Long);
		var b = MakeRow(Short);
		var panel = new StackPanel { Children = { a.Grid, b.Grid } };
		Grid.SetIsSharedSizeScope(panel, true);
		var window = new WpfWindow { Width = 500, Height = 200, Content = panel };
		try
		{
			Show(window, a, b);
			double before = b.Grid.ColumnDefinitions[0].ActualWidth;
			a.Label.Text = "Tiny";
			Assert.True(GtkPump.Until(() => b.Grid.ColumnDefinitions[0].ActualWidth < before - 10
				&& b.Label.ActualWidth < before - 10), $"{b.Grid.ColumnDefinitions[0].ActualWidth} was {before}");
			Assert.Equal(a.Grid.ColumnDefinitions[0].ActualWidth, b.Grid.ColumnDefinitions[0].ActualWidth, 1);
			Assert.Equal(X(a.Value, window), X(b.Value, window), 1);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Removing_a_grid_removes_it_from_the_group() => Run(() =>
	{
		var a = MakeRow(Long);
		var b = MakeRow(Short);
		var panel = new StackPanel { Children = { a.Grid, b.Grid } };
		Grid.SetIsSharedSizeScope(panel, true);
		var window = new WpfWindow { Width = 500, Height = 200, Content = panel };
		try
		{
			Show(window, a, b);
			double shared = b.Label.ActualWidth;
			panel.Children.Remove(a.Grid);
			Assert.True(GtkPump.Until(() => b.Label.ActualWidth < shared - 10
				&& b.Grid.ColumnDefinitions[0].ActualWidth < shared - 10), $"{b.Label.ActualWidth} was {shared}");
			Assert.Equal(Natural(b.Label), b.Label.ActualWidth, 1.5);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Toggling_the_scope_and_the_group_name_at_run_time_reapplies_the_grouping() => Run(() =>
	{
		var a = MakeRow(Long);
		var b = MakeRow(Short);
		var panel = new StackPanel { Children = { a.Grid, b.Grid } };
		var window = new WpfWindow { Width = 500, Height = 200, Content = panel };
		try
		{
			Show(window, a, b);
			Assert.True(a.Label.ActualWidth > b.Label.ActualWidth + 20);

			Grid.SetIsSharedSizeScope(panel, true);
			Assert.True(GtkPump.Until(() => System.Math.Abs(a.Label.ActualWidth - b.Label.ActualWidth) < 1.5),
				$"{a.Label.ActualWidth} {b.Label.ActualWidth}");

			b.Grid.ColumnDefinitions[0].SharedSizeGroup = "Other";
			Assert.True(GtkPump.Until(() => a.Label.ActualWidth > b.Label.ActualWidth + 20),
				$"{a.Label.ActualWidth} {b.Label.ActualWidth}");

			b.Grid.ColumnDefinitions[0].SharedSizeGroup = "Label";
			Assert.True(GtkPump.Until(() => System.Math.Abs(a.Label.ActualWidth - b.Label.ActualWidth) < 1.5));

			Grid.SetIsSharedSizeScope(panel, false);
			Assert.True(GtkPump.Until(() => a.Label.ActualWidth > b.Label.ActualWidth + 20));
		}
		finally { window.Close(); }
	});

	[Fact]
	public void A_star_track_with_a_group_in_a_scope_sizes_to_its_content() => Run(() =>
	{
		var a = MakeRow(Long, star: true);
		var b = MakeRow(Short, star: true);
		var panel = new StackPanel { Children = { a.Grid, b.Grid } };
		Grid.SetIsSharedSizeScope(panel, true);
		var window = new WpfWindow { Width = 600, Height = 200, Content = panel };
		try
		{
			Show(window, a, b);
			double width = a.Grid.ColumnDefinitions[0].ActualWidth;
			Assert.InRange(width, Natural(a.Label) - 1.5, Natural(a.Label) + 1.5);
			Assert.True(width < a.Grid.ActualWidth / 2, $"{width} of {a.Grid.ActualWidth}");
			Assert.Equal(width, b.Grid.ColumnDefinitions[0].ActualWidth, 1);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Managed_measure_of_unshown_grids_takes_the_group_maximum()
	{
		var a = MakeRow(Long);
		var b = MakeRow(Short);
		a.Label.Width = 120;
		b.Label.Width = 40;
		var panel = new StackPanel { Children = { a.Grid, b.Grid } };
		Grid.SetIsSharedSizeScope(panel, true);
		panel.Measure(new Size(500, 500));
		panel.Arrange(new Rect(0, 0, 500, 100));
		Assert.Equal(120, a.Grid.ColumnDefinitions[0].ActualWidth);
		Assert.Equal(120, b.Grid.ColumnDefinitions[0].ActualWidth);
	}

	[Fact]
	public void A_child_made_Visible_after_the_grouping_joins_the_group() => Run(() =>
	{
		var a = MakeRow(Long);
		var b = MakeRow(Short);
		a.Label.Visibility = Visibility.Collapsed;
		var panel = new StackPanel { Children = { a.Grid, b.Grid } };
		Grid.SetIsSharedSizeScope(panel, true);
		var window = new WpfWindow { Width = 600, Height = 200, Content = panel };
		try
		{
			Show(window, a, b);
			double before = b.Grid.ColumnDefinitions[0].ActualWidth;
			a.Label.Visibility = Visibility.Visible;
			Assert.True(GtkPump.Until(() => b.Grid.ColumnDefinitions[0].ActualWidth > before + 20),
				$"b {b.Grid.ColumnDefinitions[0].ActualWidth}");
			Assert.Equal(a.Grid.ColumnDefinitions[0].ActualWidth, b.Grid.ColumnDefinitions[0].ActualWidth, 1);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void A_child_Collapsed_after_the_grouping_leaves_the_group_size() => Run(() =>
	{
		var a = MakeRow(Long);
		var b = MakeRow(Short);
		var panel = new StackPanel { Children = { a.Grid, b.Grid } };
		Grid.SetIsSharedSizeScope(panel, true);
		var window = new WpfWindow { Width = 600, Height = 200, Content = panel };
		try
		{
			Show(window, a, b);
			double wide = b.Grid.ColumnDefinitions[0].ActualWidth;
			a.Label.Visibility = Visibility.Collapsed;
			Assert.True(GtkPump.Until(() => b.Grid.ColumnDefinitions[0].ActualWidth < wide - 20),
				$"b {b.Grid.ColumnDefinitions[0].ActualWidth} of {wide}");
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Shared_size_properties_use_FrameworkPropertyMetadata() => Run(() =>
	{
		Assert.IsType<FrameworkPropertyMetadata>(Grid.IsSharedSizeScopeProperty.GetMetadata(typeof(Grid)));
		Assert.IsType<FrameworkPropertyMetadata>(Grid.ShowGridLinesProperty.GetMetadata(typeof(Grid)));
	});
}
