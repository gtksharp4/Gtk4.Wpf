using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>ListViewItem and GridViewItem Fluent templates (states, selection indicator, check mode) and key selection.</summary>
public class ListItemTemplateTests : GtkTestBase
{
	static ListView Make(int count, ListViewSelectionMode mode = ListViewSelectionMode.Single)
	{
		var list = new ListView { SelectionMode = mode };
		for (int i = 0; i < count; i++)
			list.Items.Add("item" + i);
		return list;
	}

	static GridView MakeGrid(int count, ListViewSelectionMode mode = ListViewSelectionMode.Single)
	{
		var grid = new GridView { SelectionMode = mode, ColumnsOverride = 3 };
		for (int i = 0; i < count; i++)
			grid.Items.Add("tile" + i);
		return grid;
	}

	static SelectorItem Row(ItemsControl list, int index) => (SelectorItem)list.ContainerFromIndex(index);

	static object? Part(Control control, string name) => FrameworkElement.FindNameIn(control.TemplateRoot!, name);

	static string State(Control control, string group) =>
		VisualStateManager.GetVisualStateGroups(control.TemplateRoot!).First(g => g.Name == group).CurrentState?.Name ?? "";

	static Windows.UI.Color Theme(string key, ElementTheme theme)
	{
		Assert.True(FluentResources.TryGet(key, theme, out var brush));
		return ((SolidColorBrush)brush).Color;
	}

	static Windows.UI.Color BackgroundOf(Control item) => ((SolidColorBrush)((Border)Part(item, "Root")!).Background).Color;

	static int[] Selected(ListViewBase list) => list.SelectedIndexes.ToArray();

	[Fact]
	public void The_item_templates_have_the_parts_and_groups()
	{
		Run(() =>
		{
			var item = new ListViewItem { Content = "x" };
			foreach (var name in new[] { "Root", "FocusVisual", "SelectionIndicator", "CheckBox", "CheckGlyph", "ContentPresenter" })
				Assert.NotNull(Part(item, name));
			Assert.Equal(
				new[] { "CommonStates", "MultiSelectStates", "SelectionIndicatorStates", "CheckStates", "FocusStates" },
				VisualStateManager.GetVisualStateGroups(item.TemplateRoot!).Select(g => g.Name).ToArray());
			Assert.NotNull(new GridViewItem().TemplateRoot);
			Assert.Equal("x", ((ContentPresenter)Part(item, "ContentPresenter")!).Content);
			Assert.IsType<TextBlock>(item.ContentTemplateRoot ?? new TextBlock());
		});
	}

	[Fact]
	public void Pointer_over_pressed_and_selected_move_the_background_through_the_theme_brushes()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var list = Make(3);
			panel.Children.Add(list);
			var row = Row(list, 0);
			Assert.Equal("Normal", State(row, "CommonStates"));
			Assert.Equal(Theme("SubtleFillColorTransparentBrush", ElementTheme.Light), BackgroundOf(row));
			row.Peer.SimulateMouseEnterForTest();
			Assert.Equal("PointerOver", State(row, "CommonStates"));
			Assert.Equal(Theme("SubtleFillColorSecondaryBrush", ElementTheme.Light), BackgroundOf(row));
			row.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new System.Windows.Point(3, 3), 1, true);
			Assert.Equal("Pressed", State(row, "CommonStates"));
			Assert.Equal(Theme("SubtleFillColorTertiaryBrush", ElementTheme.Light), BackgroundOf(row));
			row.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new System.Windows.Point(3, 3), 1, false);
			Assert.True(row.IsSelected);
			Assert.Equal("SelectedPointerOver", State(row, "CommonStates"));
			row.Peer.SimulateMouseLeaveForTest();
			Assert.Equal("Selected", State(row, "CommonStates"));
			Assert.Equal(Theme("SubtleFillColorSecondaryBrush", ElementTheme.Light), BackgroundOf(row));
			row.IsEnabled = false;
			Assert.Equal("SelectedDisabled", State(row, "CommonStates"));
			Assert.Equal(0.3, ((Border)Part(row, "Root")!).Opacity);
		});
	}

	[Fact]
	public void The_colours_follow_the_theme()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var list = Make(2);
			panel.Children.Add(list);
			list.SelectedIndex = 0;
			var row = Row(list, 0);
			var other = Row(list, 1);
			Assert.Equal(Theme("SubtleFillColorSecondaryBrush", ElementTheme.Light), BackgroundOf(row));
			panel.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Theme("SubtleFillColorSecondaryBrush", ElementTheme.Dark), BackgroundOf(row));
			other.Peer.SimulateMouseEnterForTest();
			Assert.Equal(Theme("SubtleFillColorSecondaryBrush", ElementTheme.Dark), BackgroundOf(other));
			var pill = (Microsoft.UI.Xaml.Shapes.Rectangle)Part(row, "SelectionIndicator")!;
			Assert.Equal(Theme("AccentFillColorDefaultBrush", ElementTheme.Dark), ((SolidColorBrush)pill.Fill).Color);
			Assert.NotEqual(Theme("TextFillColorPrimaryBrush", ElementTheme.Light), Theme("TextFillColorPrimaryBrush", ElementTheme.Dark));
		});
	}

	[Fact]
	public void The_selection_indicator_shows_for_Single_and_Extended_and_the_check_box_for_Multiple()
	{
		Run(() =>
		{
			var list = Make(2);
			list.SelectedIndex = 1;
			var row = Row(list, 1);
			var pill = (Microsoft.UI.Xaml.Shapes.Rectangle)Part(row, "SelectionIndicator")!;
			var check = (Border)Part(row, "CheckBox")!;
			Assert.Equal(1.0, pill.Opacity);
			Assert.Equal(Visibility.Collapsed, check.Visibility);
			list.SelectionMode = ListViewSelectionMode.Multiple;
			list.SelectedIndex = 1;
			Assert.Equal("MultiSelectEnabled", State(row, "MultiSelectStates"));
			Assert.Equal(Visibility.Visible, check.Visibility);
			Assert.Equal(0.0, pill.Opacity);
			Assert.Equal("CheckChecked", State(row, "CheckStates"));
			Assert.Equal(1.0, ((FontIcon)Part(row, "CheckGlyph")!).Opacity);
			Assert.Equal(Theme("AccentFillColorDefaultBrush", ElementTheme.Light), ((SolidColorBrush)check.Background).Color);
			Assert.Equal("CheckUnchecked", State(Row(list, 0), "CheckStates"));
			list.SelectionMode = ListViewSelectionMode.Single;
			Assert.Equal("MultiSelectDisabled", State(row, "MultiSelectStates"));
			Assert.Equal(Visibility.Collapsed, check.Visibility);
		});
	}

	[Fact]
	public void A_GridViewItem_draws_the_selection_as_an_accent_border()
	{
		Run(() =>
		{
			var grid = MakeGrid(2);
			grid.SelectedIndex = 0;
			var tile = Row(grid, 0);
			var root = (Border)Part(tile, "Root")!;
			Assert.Equal(new Thickness(2), root.BorderThickness);
			Assert.Equal(Theme("AccentFillColorDefaultBrush", ElementTheme.Light), ((SolidColorBrush)root.BorderBrush).Color);
			Assert.Equal(default(Thickness), ((Border)Part(Row(grid, 1), "Root")!).BorderThickness);
		});
	}

	[Fact]
	public void ItemContainerStyle_setters_apply_over_the_template_defaults()
	{
		Run(() =>
		{
			var list = Make(2);
			var style = new Style(typeof(ListViewItem));
			style.Setters.Add(new Setter(FrameworkElement.HeightProperty, 55.0));
			style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(3)));
			var item = new ListViewItem { Style = style, Content = "styled" };
			Assert.Equal(55.0, item.Height);
			Assert.Equal(new Thickness(3), item.Padding);
			Assert.NotNull(item.TemplateRoot);
			// A style without a template keeps the Fluent template.
			var host = new StackPanel();
			host.Resources[typeof(ListViewItem)] = style;
			var inner = new ListViewItem();
			host.Children.Add(inner);
			Assert.Equal(55.0, inner.Height);
			Assert.NotNull(inner.TemplateRoot);
		});
	}

	[Fact]
	public void ItemContainerStyle_applies_to_containers_follows_changes_and_yields_to_a_style_of_their_own()
	{
		Run(() =>
		{
			var first = new Style(typeof(ListViewItem));
			first.Setters.Add(new Setter(FrameworkElement.HeightProperty, 61.0));
			var second = new Style(typeof(ListViewItem));
			second.Setters.Add(new Setter(FrameworkElement.HeightProperty, 72.0));
			var own = new Style(typeof(ListViewItem));
			own.Setters.Add(new Setter(FrameworkElement.HeightProperty, 33.0));
			var list = new ListView { ItemContainerStyle = first };
			list.Items.Add("a");
			list.Items.Add(new ListViewItem { Content = "own", Style = own });
			Assert.Equal(61.0, Row(list, 0).Height);
			Assert.Equal(33.0, Row(list, 1).Height);
			list.ItemContainerStyle = second;
			Assert.Equal(72.0, Row(list, 0).Height);
			Assert.Equal(33.0, Row(list, 1).Height);
			list.Items.Add("c");
			Assert.Equal(72.0, Row(list, 2).Height);
			list.ItemContainerStyle = null!;
			Assert.True(double.IsNaN(Row(list, 0).Height));
			Assert.Equal(33.0, Row(list, 1).Height);
			Assert.NotNull(Row(list, 0).TemplateRoot);
		});
	}

	// ---- keyboard selection ----

	[Fact]
	public void In_Single_mode_the_arrows_move_and_select_and_stop_at_the_ends()
	{
		Run(() =>
		{
			var list = Make(4);
			Assert.True(list.HandleKey(VirtualKey.Down, false, false));
			Assert.Equal(new[] { 0 }, Selected(list));
			list.HandleKey(VirtualKey.Down, false, false);
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(new[] { 2 }, Selected(list));
			list.HandleKey(VirtualKey.End, false, false);
			Assert.Equal(new[] { 3 }, Selected(list));
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(new[] { 3 }, Selected(list));
			list.HandleKey(VirtualKey.Home, false, false);
			Assert.Equal(new[] { 0 }, Selected(list));
			list.HandleKey(VirtualKey.Up, false, false);
			Assert.Equal(new[] { 0 }, Selected(list));
			Assert.False(list.HandleKey(VirtualKey.Left, false, false));
			Assert.False(list.HandleKey(VirtualKey.X, false, false));
		});
	}

	[Fact]
	public void The_key_press_goes_through_KeyDown_and_the_focus_visual_follows()
	{
		Run(() =>
		{
			var list = Make(3);
			list.Peer.RaiseKeyDownForTest(WpfInput.Key.Down);
			list.Peer.RaiseKeyDownForTest(WpfInput.Key.Down);
			Assert.Equal(new[] { 1 }, Selected(list));
			Assert.Equal(1, list.FocusIndex);
			Assert.Equal("Focused", State(Row(list, 1), "FocusStates"));
			Assert.Equal(1.0, ((Border)Part(Row(list, 1), "FocusVisual")!).Opacity);
			list.Peer.RaiseKeyDownForTest(WpfInput.Key.Up);
			Assert.Equal("Unfocused", State(Row(list, 1), "FocusStates"));
			Assert.Equal("Focused", State(Row(list, 0), "FocusStates"));
		});
	}

	[Fact]
	public void In_Multiple_mode_the_arrows_only_move_and_Space_toggles()
	{
		Run(() =>
		{
			var list = Make(4, ListViewSelectionMode.Multiple);
			list.HandleKey(VirtualKey.Down, false, false);
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Empty(Selected(list));
			Assert.Equal(1, list.FocusIndex);
			list.HandleKey(VirtualKey.Space, false, false);
			Assert.Equal(new[] { 1 }, Selected(list));
			list.HandleKey(VirtualKey.Down, false, false);
			list.HandleKey(VirtualKey.Space, false, false);
			Assert.Equal(new[] { 1, 2 }, Selected(list));
			list.HandleKey(VirtualKey.Space, false, false);
			Assert.Equal(new[] { 1 }, Selected(list));
			list.HandleKey(VirtualKey.A, true, false);
			Assert.Equal(new[] { 0, 1, 2, 3 }, Selected(list));
		});
	}

	[Fact]
	public void In_Extended_mode_Shift_extends_from_the_anchor_and_Ctrl_moves_without_selecting()
	{
		Run(() =>
		{
			var list = Make(6, ListViewSelectionMode.Extended);
			list.HandleKey(VirtualKey.Down, false, false);
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(new[] { 1 }, Selected(list));
			list.HandleKey(VirtualKey.Down, false, true);
			list.HandleKey(VirtualKey.Down, false, true);
			Assert.Equal(new[] { 1, 2, 3 }, Selected(list));
			list.HandleKey(VirtualKey.Up, false, true);
			Assert.Equal(new[] { 1, 2 }, Selected(list));
			list.HandleKey(VirtualKey.Down, true, false);
			list.HandleKey(VirtualKey.Down, true, false);
			Assert.Equal(new[] { 1, 2 }, Selected(list));
			Assert.Equal(4, list.FocusIndex);
			list.HandleKey(VirtualKey.Space, true, false);
			Assert.Equal(new[] { 1, 2, 4 }, Selected(list));
			list.HandleKey(VirtualKey.End, false, true);
			Assert.Equal(new[] { 4, 5 }, Selected(list));
			list.HandleKey(VirtualKey.Home, false, false);
			Assert.Equal(new[] { 0 }, Selected(list));
			list.HandleKey(VirtualKey.A, true, false);
			Assert.Equal(6, Selected(list).Length);
		});
	}

	[Fact]
	public void With_SelectionMode_None_nothing_is_selected_by_keys()
	{
		Run(() =>
		{
			var list = Make(3, ListViewSelectionMode.None);
			list.HandleKey(VirtualKey.Down, false, false);
			list.HandleKey(VirtualKey.Space, false, false);
			Assert.Empty(Selected(list));
		});
	}

	[Fact]
	public void A_tap_sets_the_keyboard_position_for_the_next_arrow()
	{
		Run(() =>
		{
			var list = Make(5);
			list.HandleContainerTap(Row(list, 3), false, false);
			list.HandleKey(VirtualKey.Up, false, false);
			Assert.Equal(new[] { 2 }, Selected(list));
		});
	}

	[Fact]
	public void In_a_GridView_the_arrows_move_by_column_and_row()
	{
		Run(() =>
		{
			var grid = MakeGrid(8);
			grid.HandleKey(VirtualKey.Right, false, false);
			grid.HandleKey(VirtualKey.Right, false, false);
			Assert.Equal(new[] { 1 }, Selected(grid));
			grid.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(new[] { 4 }, Selected(grid));
			grid.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(new[] { 7 }, Selected(grid));
			grid.HandleKey(VirtualKey.Left, false, false);
			Assert.Equal(new[] { 6 }, Selected(grid));
			grid.HandleKey(VirtualKey.Up, false, false);
			Assert.Equal(new[] { 3 }, Selected(grid));
		});
	}

	[Fact]
	public void Two_way_binding_through_the_item_template_reaches_the_source()
	{
		Run(() =>
		{
			var data = new RowData { Text = "start" };
			var list = new ListView();
			list.ItemTemplate = Microsoft.UI.Xaml.Markup.GtkTemplateRuntime.CreateDataTemplate(_ =>
			{
				var box = new TextBox();
				box.SetBinding(TextBox.TextProperty, new Microsoft.UI.Xaml.Data.Binding
				{
					Path = new PropertyPath("Text"), Mode = Microsoft.UI.Xaml.Data.BindingMode.TwoWay,
					UpdateSourceTrigger = Microsoft.UI.Xaml.Data.UpdateSourceTrigger.PropertyChanged,
				});
				return box;
			});
			list.Items.Add(data);
			var editor = (TextBox)((ListViewItem)list.ContainerFromIndex(0)).ContentTemplateRoot;
			Assert.Equal("start", editor.Text);
			editor.Text = "edited";
			Assert.Equal("edited", data.Text);
		});
	}

	sealed class RowData
	{
		public string Text { get; set; } = string.Empty;
	}

	sealed class OwnRow : ListViewItem
	{
		public OwnRow() { DefaultStyleKey = typeof(OwnRow); }
	}

	sealed class InheritingRow : ListViewItem
	{
	}

	[Fact]
	public void A_subclass_with_its_own_DefaultStyleKey_is_not_templated_as_its_base()
	{
		Run(() =>
		{
			Assert.NotNull(new ListViewItem { Content = "a" }.TemplateRoot);
			Assert.NotNull(new InheritingRow { Content = "a" }.TemplateRoot);
			// The default style is resolved again when the item is parented, by its DefaultStyleKey.
			var own = new OwnRow { Content = "a" };
			var inheriting = new InheritingRow { Content = "a" };
			var panel = new StackPanel();
			panel.Children.Add(own);
			panel.Children.Add(inheriting);
			Assert.Null(own.TemplateRoot);
			Assert.NotNull(inheriting.TemplateRoot);
		});
	}
}
