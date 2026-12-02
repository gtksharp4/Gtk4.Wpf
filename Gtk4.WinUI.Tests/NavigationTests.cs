using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class NavigationTests : GtkTestBase
{
	sealed class PageA : Page
	{
		public static List<string> Log { get; } = new List<string>();

		public NavigationEventArgs? To { get; private set; }

		protected override void OnNavigatedTo(NavigationEventArgs e)
		{
			To = e;
			Log.Add("A.to");
		}

		protected override void OnNavigatedFrom(NavigationEventArgs e) => Log.Add("A.from");
	}

	sealed class PageB : Page
	{
		protected override void OnNavigatedTo(NavigationEventArgs e) => PageA.Log.Add("B.to");
	}

	sealed class CachedPage : Page
	{
		public CachedPage()
		{
			NavigationCacheMode = NavigationCacheMode.Required;
		}
	}

	[Fact]
	public void Navigate_creates_the_page_sets_Content_and_Frame_and_raises_OnNavigatedTo_then_Navigated()
	{
		Run(() =>
		{
			PageA.Log.Clear();
			var frame = new Frame();
			NavigationEventArgs? seen = null;
			frame.Navigated += (s, e) =>
			{
				PageA.Log.Add("Navigated");
				seen = e;
			};
			Assert.True(frame.Navigate(typeof(PageA), "arg"));
			var page = Assert.IsType<PageA>(frame.Content);
			Assert.Same(frame, page.Frame);
			Assert.Equal(new[] { "A.to", "Navigated" }, PageA.Log);
			Assert.Equal("arg", page.To!.Parameter);
			Assert.Equal(NavigationMode.New, page.To.NavigationMode);
			Assert.Equal(typeof(PageA), page.To.SourcePageType);
			Assert.Same(page, seen!.Content);
			Assert.Equal(typeof(PageA), frame.CurrentSourcePageType);
			Assert.Equal(typeof(PageA), frame.SourcePageType);
			Assert.False(frame.CanGoBack);
		});
	}

	[Fact]
	public void The_page_becomes_the_content_of_the_frame_in_the_logical_tree()
	{
		Run(() =>
		{
			var frame = new Frame { Name = "F" };
			frame.Navigate(typeof(PageA));
			Assert.Same(frame, ((FrameworkElement)frame.Content).Parent);
			Assert.Same(frame.Content, frame.FindName("F") is null ? null : ((Page)frame.Content));
		});
	}

	[Fact]
	public void GoBack_returns_to_the_previous_page_with_NavigationMode_Back()
	{
		Run(() =>
		{
			PageA.Log.Clear();
			var frame = new Frame();
			frame.Navigate(typeof(PageA));
			frame.Navigate(typeof(PageB));
			Assert.True(frame.CanGoBack);
			Assert.Equal(1, frame.BackStackDepth);
			NavigationEventArgs? seen = null;
			frame.Navigated += (s, e) => seen = e;
			frame.GoBack();
			Assert.IsType<PageA>(frame.Content);
			Assert.Equal(NavigationMode.Back, seen!.NavigationMode);
			Assert.False(frame.CanGoBack);
			Assert.Equal(new[] { "A.to", "A.from", "B.to", "A.to" }, PageA.Log);
		});
	}

	[Fact]
	public void A_cached_page_keeps_its_instance_on_GoBack()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(CachedPage));
			var first = frame.Content;
			frame.Navigate(typeof(PageB));
			frame.GoBack();
			Assert.Same(first, frame.Content);
		});
	}

	[Fact]
	public void An_uncached_page_is_created_again_on_GoBack()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(PageA));
			var first = frame.Content;
			frame.Navigate(typeof(PageB));
			frame.GoBack();
			Assert.NotSame(first, frame.Content);
		});
	}

	[Fact]
	public void GoBack_without_history_and_a_non_page_type_throw()
	{
		Run(() =>
		{
			var frame = new Frame();
			Assert.Throws<InvalidOperationException>(() => frame.GoBack());
			Assert.Throws<ArgumentException>(() => frame.Navigate(typeof(string)));
			Assert.Throws<ArgumentNullException>(() => frame.Navigate(null!));
		});
	}

	[Fact]
	public void Setting_SourcePageType_navigates()
	{
		Run(() =>
		{
			var frame = new Frame { SourcePageType = typeof(PageA) };
			Assert.IsType<PageA>(frame.Content);
		});
	}
}
