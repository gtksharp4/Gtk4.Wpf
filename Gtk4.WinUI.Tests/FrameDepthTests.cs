using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Frame and Page: parameters, stacks, the loaded life of pages and layout in a real window.</summary>
public class FrameDepthTests : GtkTestBase
{
	class RecordingPage : Page
	{
		public object? Received { get; private set; }

		public NavigationMode? Mode { get; private set; }

		public int Loads { get; private set; }

		public int Unloads { get; private set; }

		public RecordingPage()
		{
			Loaded += (s, e) => Loads++;
			Unloaded += (s, e) => Unloads++;
		}

		protected override void OnNavigatedTo(NavigationEventArgs e)
		{
			Received = e.Parameter;
			Mode = e.NavigationMode;
		}
	}

	sealed class PageOne : RecordingPage
	{
	}

	sealed class PageTwo : RecordingPage
	{
	}

	sealed class PageThree : RecordingPage
	{
	}

	sealed class Boom : Page
	{
		public Boom()
		{
			throw new InvalidOperationException("boom");
		}
	}

	static T Current<T>(Frame frame) where T : Page => (T)frame.Content;

	[Fact]
	public void The_parameter_reaches_OnNavigatedTo_and_Navigated()
	{
		Run(() =>
		{
			var frame = new Frame();
			NavigationEventArgs? args = null;
			frame.Navigated += (s, e) => args = e;
			Assert.True(frame.Navigate(typeof(PageOne), "hello"));
			Assert.Equal("hello", Current<PageOne>(frame).Received);
			Assert.Equal("hello", args!.Parameter);
			Assert.Equal(typeof(PageOne), args.SourcePageType);
			Assert.Same(frame.Content, args.Content);
			Assert.Equal(NavigationMode.New, args.NavigationMode);
			Assert.Equal(typeof(PageOne), frame.CurrentSourcePageType);
		});
	}

	[Fact]
	public void Going_back_and_forward_restores_the_parameter_and_reports_the_mode()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(PageOne), 1);
			frame.Navigate(typeof(PageTwo), 2);
			frame.GoBack();
			Assert.Equal(1, Current<PageOne>(frame).Received);
			Assert.Equal(NavigationMode.Back, Current<PageOne>(frame).Mode);
			frame.GoForward();
			Assert.Equal(2, Current<PageTwo>(frame).Received);
			Assert.Equal(NavigationMode.Forward, Current<PageTwo>(frame).Mode);
		});
	}

	[Fact]
	public void The_back_stack_grows_in_order_and_a_new_navigation_clears_the_forward_stack()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(PageOne));
			frame.Navigate(typeof(PageTwo));
			frame.Navigate(typeof(PageThree));
			Assert.Equal(new[] { typeof(PageOne), typeof(PageTwo) }, frame.BackStack.Select(e => e.SourcePageType).ToArray());
			Assert.Equal(2, frame.BackStackDepth);
			frame.GoBack();
			frame.GoBack();
			Assert.Equal(2, frame.ForwardStack.Count);
			Assert.False(frame.CanGoBack);
			Assert.True(frame.CanGoForward);
			frame.Navigate(typeof(PageThree));
			Assert.Empty(frame.ForwardStack);
			Assert.False(frame.CanGoForward);
			Assert.Equal(1, frame.BackStackDepth);
		});
	}

	[Fact]
	public void Navigating_to_the_same_page_type_makes_a_new_page_and_a_back_entry()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(PageOne), "a");
			var first = frame.Content;
			frame.Navigate(typeof(PageOne), "b");
			Assert.NotSame(first, frame.Content);
			Assert.Equal(1, frame.BackStackDepth);
			frame.GoBack();
			Assert.Equal("a", Current<PageOne>(frame).Received);
		});
	}

	[Fact]
	public void A_back_entry_removed_from_the_BackStack_is_skipped_by_GoBack()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(PageOne));
			frame.Navigate(typeof(PageTwo));
			frame.Navigate(typeof(PageThree));
			frame.BackStack.RemoveAt(1);
			Assert.True(frame.CanGoBack);
			frame.GoBack();
			Assert.IsType<PageOne>(frame.Content);
			Assert.False(frame.CanGoBack);
		});
	}

	[Fact]
	public void Navigate_returns_false_when_Navigating_is_cancelled_and_nothing_changes()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(PageOne));
			frame.Navigating += (s, e) => e.Cancel = true;
			Assert.False(frame.Navigate(typeof(PageTwo)));
			Assert.IsType<PageOne>(frame.Content);
			Assert.Equal(0, frame.BackStackDepth);
			Assert.Equal(typeof(PageOne), frame.CurrentSourcePageType);
		});
	}

	[Fact]
	public void A_handled_failure_returns_false_and_leaves_the_previous_page_and_stacks()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(PageOne));
			Exception? seen = null;
			frame.NavigationFailed += (s, e) =>
			{
				seen = e.Exception;
				e.Handled = true;
			};
			Assert.False(frame.Navigate(typeof(Boom)));
			Assert.Equal("boom", seen!.InnerException?.Message ?? seen.Message);
			Assert.IsType<PageOne>(frame.Content);
			Assert.Equal(0, frame.BackStackDepth);
		});
	}

	[Fact]
	public void Without_IsNavigationStackEnabled_pages_are_shown_but_not_kept()
	{
		Run(() =>
		{
			var frame = new Frame { IsNavigationStackEnabled = false };
			frame.Navigate(typeof(PageOne));
			frame.Navigate(typeof(PageTwo));
			Assert.IsType<PageTwo>(frame.Content);
			Assert.False(frame.CanGoBack);
			Assert.Equal(0, frame.BackStackDepth);
		});
	}

	[Fact]
	public void DataContext_of_the_frame_reaches_the_page()
	{
		Run(() =>
		{
			var frame = new Frame { DataContext = "vm" };
			frame.Navigate(typeof(PageOne));
			Assert.Equal("vm", ((FrameworkElement)frame.Content).DataContext);
		});
	}

	[Fact]
	public void A_page_is_loaded_in_a_window_and_unloaded_when_navigated_away()
	{
		Run(() =>
		{
			var frame = new Frame();
			using var h = new LayoutHarness(frame, 400, 300);
			frame.Navigate(typeof(PageOne));
			var one = Current<PageOne>(frame);
			Assert.True(LayoutHarness.Pump(() => one.Loads == 1));
			frame.Navigate(typeof(PageTwo));
			var two = Current<PageTwo>(frame);
			Assert.True(LayoutHarness.Pump(() => one.Unloads == 1 && two.Loads == 1));
		});
	}

	[Fact]
	public void The_page_fills_the_frame_in_a_real_window()
	{
		Run(() =>
		{
			var frame = new Frame();
			using var h = new LayoutHarness(frame, 400, 300);
			frame.Navigate(typeof(PageOne));
			var page = Current<PageOne>(frame);
			page.Content = new Border { Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Red) };
			Assert.True(LayoutHarness.Pump(() => page.Peer.ActualWidth > 10));
			var area = h.Allocation(page);
			Assert.InRange(area.Width, 399, 401);
			Assert.InRange(area.Height, 299, 301);
		});
	}

	[Fact]
	public void SourcePageType_set_before_loading_navigates_and_Navigate_to_a_non_Page_throws()
	{
		Run(() =>
		{
			var frame = new Frame { SourcePageType = typeof(PageTwo) };
			Assert.IsType<PageTwo>(frame.Content);
			Assert.Throws<ArgumentException>(() => frame.Navigate(typeof(string)));
			Assert.Throws<ArgumentNullException>(() => frame.Navigate(null!));
		});
	}

	[Fact]
	public void GoBack_and_GoForward_without_entries_throw_and_leave_the_page()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(PageOne));
			Assert.Throws<InvalidOperationException>(() => frame.GoBack());
			Assert.Throws<InvalidOperationException>(() => frame.GoForward());
			Assert.IsType<PageOne>(frame.Content);
		});
	}

	[Fact]
	public void The_page_Frame_property_follows_navigation()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(PageOne));
			var one = Current<PageOne>(frame);
			Assert.Same(frame, one.Frame);
			frame.Navigate(typeof(PageTwo));
			Assert.Same(frame, Current<PageTwo>(frame).Frame);
		});
	}

	[Fact]
	public void Navigation_events_run_once_per_navigation_in_a_shown_frame()
	{
		Run(() =>
		{
			var frame = new Frame();
			using var h = new LayoutHarness(frame, 300, 200);
			var log = new List<string>();
			frame.Navigating += (s, e) => log.Add("navigating");
			frame.Navigated += (s, e) => log.Add("navigated");
			frame.Navigate(typeof(PageOne));
			frame.Navigate(typeof(PageTwo));
			frame.GoBack();
			Assert.Equal(6, log.Count);
			Assert.Equal(new[] { "navigating", "navigated" }, log.Take(2).ToArray());
		});
	}
}
