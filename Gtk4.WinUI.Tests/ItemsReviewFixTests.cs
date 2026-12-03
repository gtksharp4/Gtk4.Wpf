using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class ItemsReviewFixTests : GtkTestBase
{
	static ListView Make(params string[] items)
	{
		var list = new ListView();
		foreach (var item in items)
			list.Items.Add(item);
		return list;
	}

	[Fact]
	public void Setting_IsSelected_on_a_higher_container_moves_the_single_selection_to_it()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			list.SelectedIndex = 0;
			int changes = 0;
			list.SelectionChanged += (s, e) => changes++;
			((ListViewItem)list.ContainerFromIndex(2)).IsSelected = true;
			Assert.Equal(2, list.SelectedIndex);
			Assert.Equal(1, changes);
			Assert.False(((ListViewItem)list.ContainerFromIndex(0)).IsSelected);
			Assert.True(((ListViewItem)list.ContainerFromIndex(2)).IsSelected);
		});
	}

	[Fact]
	public void SelectedItems_Add_in_single_mode_replaces_the_selection()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			list.SelectedIndex = 0;
			list.SelectedItems.Add("c");
			Assert.Equal(2, list.SelectedIndex);
			Assert.Single(list.SelectedItems);
		});
	}

	[Fact]
	public void A_rejected_IsSelected_change_is_undone_on_the_container()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			list.SelectionMode = ListViewSelectionMode.None;
			var row = (ListViewItem)list.ContainerFromIndex(1);
			row.IsSelected = true;
			Assert.False(row.IsSelected);
			Assert.Equal(-1, list.SelectedIndex);
		});
	}

	[Fact]
	public void Container_defaults_follow_the_Windows_App_SDK_generic_xaml()
	{
		var row = new ListViewItem();
		Assert.Equal(new Thickness(16, 0, 12, 0), row.Padding);
		Assert.Equal(88, row.MinWidth);
		Assert.Equal(new Thickness(0, 0, 4, 4), new GridViewItem().Margin);
	}

	[Fact]
	public void An_element_inside_an_item_template_has_no_items_owner()
	{
		Run(() =>
		{
			var template = GtkTemplateRuntime.CreateDataTemplate(_ => new Button());
			var control = new ItemsControl { ItemTemplate = template };
			control.Items.Add("a");
			var container = control.ContainerFromIndex(0);
			var button = (Button)((FrameworkElement)container).LogicalChildrenForTests().Single();
			Assert.Same(control, ItemsControl.ItemsControlFromItemContainer(container));
			Assert.Null(ItemsControl.ItemsControlFromItemContainer(button));
			Assert.Same(control, ItemsControl.GetItemsOwner(control.ItemsPanelRoot));
			Assert.Null(ItemsControl.GetItemsOwner(button));
			Assert.Null(ItemsControl.GetItemsOwner(container));
		});
	}

	[Fact]
	public void A_plain_ItemsControl_container_holds_the_item_and_has_it_as_DataContext()
	{
		Run(() =>
		{
			var template = GtkTemplateRuntime.CreateDataTemplate(_ =>
			{
				var text = new TextBlock();
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
				return text;
			});
			var control = new ItemsControl { ItemTemplate = template };
			var person = new Person { Name = "Ann" };
			control.Items.Add(person);
			var presenter = (ContentPresenter)control.ContainerFromIndex(0);
			Assert.Same(person, presenter.Content);
			Assert.Same(person, presenter.DataContext);
			Assert.Equal("Ann", ((TextBlock)presenter.LogicalChildrenForTests().Single()).Text);
		});
	}

	[Fact]
	public void Changing_SelectedValuePath_recomputes_SelectedValue()
	{
		Run(() =>
		{
			var list = new ListView { SelectedValuePath = "" };
			var ann = new Person { Name = "Ann", Id = 7 };
			list.Items.Add(ann);
			list.SelectedIndex = 0;
			Assert.Same(ann, list.SelectedValue);
			list.SelectedValuePath = "Id";
			Assert.Equal(7, list.SelectedValue);
		});
	}

	[Fact]
	public void Setting_SelectedValue_to_null_clears_the_selection()
	{
		Run(() =>
		{
			var list = new ListView { SelectedValuePath = "Id" };
			list.Items.Add(new Person { Name = "Ann", Id = 7 });
			list.SelectedIndex = 0;
			list.SelectedValue = null!;
			Assert.Equal(-1, list.SelectedIndex);
		});
	}
}

static class LogicalChildrenExtensions
{
	public static System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildrenForTests(
		this FrameworkElement element) => element.LogicalChildren;

	/// <summary>What a presenter shows: the realised template root, else its content.</summary>
	public static object Shown(this ContentPresenter presenter) =>
		presenter.LogicalChildren.FirstOrDefault() ?? presenter.Content!;
}
