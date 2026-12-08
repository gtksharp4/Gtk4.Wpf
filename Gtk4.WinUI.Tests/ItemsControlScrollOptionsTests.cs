using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>The ScrollViewer attached options set on a list act on the list's own viewer.</summary>
public class ItemsControlScrollOptionsTests : GtkTestBase
{
	static ListView NewList() => new ListView { ItemsSource = Enumerable.Range(0, 60).Select(i => "item " + i).ToList() };

	static WpfC.ScrollViewer Viewer(ItemsControl list) => (WpfC.ScrollViewer)list.Peer;

	[Fact]
	public void The_defaults_of_the_lists_are_kept_until_an_option_is_set()
	{
		Run(() =>
		{
			Assert.Equal(WpfC.ScrollBarVisibility.Disabled, Viewer(new ListView()).HorizontalScrollBarVisibility);
			Assert.Equal(WpfC.ScrollBarVisibility.Auto, Viewer(new ListView()).VerticalScrollBarVisibility);
			Assert.Equal(WpfC.ScrollBarVisibility.Auto, Viewer(new ListBox()).HorizontalScrollBarVisibility);
		});
	}

	[Fact]
	public void The_scroll_bar_visibilities_reach_the_viewer_of_a_ListView_and_a_ListBox()
	{
		Run(() =>
		{
			var list = NewList();
			ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Auto);
			ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Hidden);
			Assert.Equal(WpfC.ScrollBarVisibility.Auto, Viewer(list).HorizontalScrollBarVisibility);
			Assert.Equal(WpfC.ScrollBarVisibility.Hidden, Viewer(list).VerticalScrollBarVisibility);

			var box = new ListBox();
			ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Disabled);
			Assert.Equal(WpfC.ScrollBarVisibility.Disabled, Viewer(box).VerticalScrollBarVisibility);
			Assert.Equal(WpfC.ScrollBarVisibility.Auto, Viewer(box).HorizontalScrollBarVisibility);
		});
	}

	[Fact]
	public void Clearing_a_scroll_bar_visibility_returns_the_viewer_to_the_list_default()
	{
		Run(() =>
		{
			var list = NewList();
			ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Hidden);
			Assert.Equal(WpfC.ScrollBarVisibility.Hidden, Viewer(list).VerticalScrollBarVisibility);
			list.ClearValue(ScrollViewer.VerticalScrollBarVisibilityProperty);
			Assert.Equal(WpfC.ScrollBarVisibility.Auto, Viewer(list).VerticalScrollBarVisibility);
		});
	}

	[Fact]
	public void A_disabled_scroll_mode_turns_the_axis_off_and_enabling_it_restores_the_default()
	{
		Run(() =>
		{
			var list = NewList();
			ScrollViewer.SetVerticalScrollMode(list, ScrollMode.Disabled);
			Assert.Equal(WpfC.ScrollBarVisibility.Disabled, Viewer(list).VerticalScrollBarVisibility);
			ScrollViewer.SetVerticalScrollMode(list, ScrollMode.Enabled);
			Assert.Equal(WpfC.ScrollBarVisibility.Auto, Viewer(list).VerticalScrollBarVisibility);
			ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Hidden);
			Assert.Equal(WpfC.ScrollBarVisibility.Hidden, Viewer(list).VerticalScrollBarVisibility);
		});
	}

	[Fact]
	public void Inertia_turns_the_kinetic_scrolling_of_the_list_off_and_on()
	{
		Run(() =>
		{
			var list = NewList();
			var window = (Gtk.ScrolledWindow)Viewer(list).Widget!;
			ScrollViewer.SetIsScrollInertiaEnabled(list, false);
			Assert.False(window.KineticScrolling);
			ScrollViewer.SetIsScrollInertiaEnabled(list, true);
			Assert.True(window.KineticScrolling);
		});
	}

	[Fact]
	public void Chaining_off_swallows_a_scroll_the_list_cannot_use_on_an_enabled_axis_only()
	{
		Run(() =>
		{
			var list = NewList();
			Assert.False(list.SwallowsChainedScroll(0, 1));
			ScrollViewer.SetIsVerticalScrollChainingEnabled(list, false);
			Assert.True(list.SwallowsChainedScroll(0, 1));
			Assert.False(list.SwallowsChainedScroll(1, 0));
			ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
			Assert.False(list.SwallowsChainedScroll(0, 1));
		});
	}
}
