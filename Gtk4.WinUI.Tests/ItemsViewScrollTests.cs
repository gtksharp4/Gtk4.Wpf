using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The ScrollView of an ItemsView and its vertical scroll controller.</summary>
public class ItemsViewScrollTests : GtkTestBase
{
	static ItemsView Make(int count)
	{
		var view = new ItemsView { ItemsSource = Enumerable.Range(0, count).Select(i => "item " + i).ToList() };
		view.ItemTemplate = new DataTemplate
		{
			TreeFactory = _ => new Border { Background = new SolidColorBrush(Color.FromArgb(255, 0, 90, 200)), Height = 30 },
		};
		return view;
	}

	[Fact]
	public void The_items_scroll_in_the_ScrollView()
	{
		Run(() =>
		{
			var view = Make(20);
			using var host = new LayoutHarness(view, 200, 100);
			var scroll = view.ScrollView;
			Assert.NotNull(scroll);
			Assert.Same(scroll, view.ScrollView);
			Assert.True(LayoutHarness.Pump(() => scroll.ExtentHeight >= 600), "the items have no extent");
			Assert.True(scroll.ScrollableHeight > 400);
			scroll.ScrollTo(0, 90);
			Assert.Equal(90, scroll.VerticalOffset);
			Assert.Equal(ScrollingContentOrientation.Both, scroll.ContentOrientation);
		});
	}

	[Fact]
	public void The_vertical_controller_is_set_on_the_ScrollView_presenter()
	{
		Run(() =>
		{
			var view = Make(20);
			using var host = new LayoutHarness(view, 200, 100);
			Assert.True(LayoutHarness.Pump(() => view.ScrollView.ExtentHeight >= 600));
			Assert.Null(view.VerticalScrollController);
			var bar = new AnnotatedScrollBar();
			view.VerticalScrollController = bar.ScrollController;
			Assert.Same(bar.ScrollController, view.VerticalScrollController);
			Assert.Same(bar.ScrollController, view.ScrollView.ScrollPresenter.VerticalScrollController);
			view.SetValue(ItemsView.VerticalScrollControllerProperty, null!);
			Assert.Null(view.ScrollView.ScrollPresenter.VerticalScrollController);
		});
	}
}
