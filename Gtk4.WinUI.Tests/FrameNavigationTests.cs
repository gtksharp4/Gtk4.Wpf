using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Frame and Page navigation: event order, cancellation, failure, stacks, cache modes and state.</summary>
public class FrameNavigationTests : GtkTestBase
{
	static readonly List<string> Log = new List<string>();

	class LoggedPage : Page
	{
		public LoggedPage()
		{
			Log.Add(GetType().Name + ".ctor");
		}

		public bool CancelLeaving { get; set; }

		protected override void OnNavigatingFrom(NavigatingCancelEventArgs e)
		{
			Log.Add(GetType().Name + ".NavigatingFrom");
			e.Cancel = CancelLeaving;
		}

		protected override void OnNavigatedFrom(NavigationEventArgs e) => Log.Add(GetType().Name + ".NavigatedFrom");

		protected override void OnNavigatedTo(NavigationEventArgs e) => Log.Add(GetType().Name + ".NavigatedTo");
	}

	sealed class FirstPage : LoggedPage
	{
	}

	sealed class SecondPage : LoggedPage
	{
	}

	sealed class RequiredPage : LoggedPage
	{
		public RequiredPage()
		{
			NavigationCacheMode = NavigationCacheMode.Required;
		}
	}

	sealed class EnabledPage : LoggedPage
	{
		public EnabledPage()
		{
			NavigationCacheMode = NavigationCacheMode.Enabled;
		}
	}

	sealed class BrokenPage : Page
	{
		public BrokenPage()
		{
			throw new InvalidOperationException("broken");
		}
	}

	static Frame Wire(Frame frame)
	{
		frame.Navigating += (s, e) => Log.Add("Frame.Navigating:" + e.NavigationMode);
		frame.Navigated += (s, e) => Log.Add("Frame.Navigated:" + e.NavigationMode);
		frame.NavigationStopped += (s, e) => Log.Add("Frame.Stopped");
		frame.NavigationFailed += (s, e) => Log.Add("Frame.Failed");
		return frame;
	}

	[Fact]
	public void The_events_come_in_the_WinUI_order()
	{
		Run(() =>
		{
			Log.Clear();
			var frame = Wire(new Frame());
			frame.Navigate(typeof(FirstPage));
			Assert.Equal(new[]
			{
				"Frame.Navigating:New", "FirstPage.ctor", "FirstPage.NavigatedTo", "Frame.Navigated:New",
			}, Log);

			Log.Clear();
			frame.Navigate(typeof(SecondPage));
			Assert.Equal(new[]
			{
				"Frame.Navigating:New", "FirstPage.NavigatingFrom", "SecondPage.ctor", "FirstPage.NavigatedFrom",
				"SecondPage.NavigatedTo", "Frame.Navigated:New",
			}, Log);

			Log.Clear();
			frame.GoBack();
			Assert.Equal(new[]
			{
				"Frame.Navigating:Back", "SecondPage.NavigatingFrom", "FirstPage.ctor", "SecondPage.NavigatedFrom",
				"FirstPage.NavigatedTo", "Frame.Navigated:Back",
			}, Log);
		});
	}

	[Fact]
	public void The_page_is_the_Content_and_knows_its_Frame_when_Navigated_is_raised()
	{
		Run(() =>
		{
			var frame = new Frame();
			Page? contentSeen = null;
			Frame? frameSeen = null;
			frame.Navigated += (s, e) =>
			{
				contentSeen = frame.Content as Page;
				frameSeen = contentSeen?.Frame;
			};
			frame.Navigate(typeof(FirstPage), "p");
			Assert.IsType<FirstPage>(contentSeen);
			Assert.Same(frame, frameSeen);
			var first = (Page)frame.Content;
			frame.Navigate(typeof(SecondPage));
			Assert.Null(first.Frame);
		});
	}

	[Fact]
	public void Cancelling_in_Navigating_stops_the_navigation_and_changes_nothing()
	{
		Run(() =>
		{
			Log.Clear();
			var frame = Wire(new Frame());
			frame.Navigate(typeof(FirstPage));
			var first = frame.Content;
			Log.Clear();
			frame.Navigating += (s, e) => e.Cancel = true;
			Assert.False(frame.Navigate(typeof(SecondPage)));
			Assert.Equal(new[] { "Frame.Navigating:New", "Frame.Stopped" }, Log);
			Assert.Same(first, frame.Content);
			Assert.False(frame.CanGoBack);
			Assert.Equal(typeof(FirstPage), frame.CurrentSourcePageType);
		});
	}

	[Fact]
	public void Cancelling_in_OnNavigatingFrom_stops_the_navigation()
	{
		Run(() =>
		{
			Log.Clear();
			var frame = Wire(new Frame());
			frame.Navigate(typeof(FirstPage));
			((FirstPage)frame.Content).CancelLeaving = true;
			Log.Clear();
			Assert.False(frame.Navigate(typeof(SecondPage)));
			Assert.Equal(new[] { "Frame.Navigating:New", "FirstPage.NavigatingFrom", "Frame.Stopped" }, Log);
			Assert.IsType<FirstPage>(frame.Content);
			Assert.False(frame.CanGoBack);
		});
	}

	[Fact]
	public void A_page_that_cannot_be_created_raises_NavigationFailed_and_rethrows_unless_handled()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(FirstPage));
			var ex = Assert.Throws<InvalidOperationException>(() => frame.Navigate(typeof(BrokenPage)));
			Assert.Equal("broken", ex.Message);
			Assert.IsType<FirstPage>(frame.Content);
			Assert.False(frame.CanGoBack);

			Type? failedType = null;
			Exception? failure = null;
			frame.NavigationFailed += (s, e) =>
			{
				failedType = e.SourcePageType;
				failure = e.Exception;
				e.Handled = true;
			};
			Assert.False(frame.Navigate(typeof(BrokenPage)));
			Assert.Equal(typeof(BrokenPage), failedType);
			Assert.Equal("broken", failure!.Message);
		});
	}

	[Fact]
	public void The_stacks_hold_PageStackEntry_values_and_GoForward_walks_them()
	{
		Run(() =>
		{
			var frame = new Frame();
			var info = new SuppressNavigationTransitionInfo();
			frame.Navigate(typeof(FirstPage), "one");
			frame.Navigate(typeof(SecondPage), 2, info);
			frame.Navigate(typeof(RequiredPage));
			Assert.Equal(2, frame.BackStack.Count);
			Assert.Equal(2, frame.BackStackDepth);
			Assert.Equal(typeof(FirstPage), frame.BackStack[0].SourcePageType);
			Assert.Equal("one", frame.BackStack[0].Parameter);
			Assert.Equal(2, frame.BackStack[1].Parameter);
			Assert.Same(info, frame.BackStack[1].NavigationTransitionInfo);
			Assert.False(frame.CanGoForward);

			frame.GoBack();
			Assert.True(frame.CanGoForward);
			Assert.Equal(typeof(RequiredPage), frame.ForwardStack[0].SourcePageType);
			Assert.Equal(typeof(SecondPage), frame.CurrentSourcePageType);

			frame.GoForward();
			Assert.IsType<RequiredPage>(frame.Content);
			Assert.False(frame.CanGoForward);
			Assert.Equal(2, frame.BackStack.Count);

			frame.GoBack();
			frame.Navigate(typeof(FirstPage));
			Assert.False(frame.CanGoForward);
			Assert.Empty(frame.ForwardStack);
			Assert.Throws<InvalidOperationException>(() => frame.GoForward());
		});
	}

	[Fact]
	public void Clearing_the_BackStack_updates_CanGoBack()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(FirstPage));
			frame.Navigate(typeof(SecondPage));
			Assert.True(frame.CanGoBack);
			frame.BackStack.Clear();
			Assert.False(frame.CanGoBack);
			Assert.Equal(0, frame.BackStackDepth);
			Assert.Equal(false, frame.GetValue(Frame.CanGoBackProperty));
		});
	}

	[Fact]
	public void Without_a_navigation_stack_nothing_is_kept()
	{
		Run(() =>
		{
			var frame = new Frame { IsNavigationStackEnabled = false };
			frame.Navigate(typeof(FirstPage));
			frame.Navigate(typeof(SecondPage));
			Assert.False(frame.CanGoBack);
			Assert.IsType<SecondPage>(frame.Content);
		});
	}

	[Fact]
	public void Required_pages_are_kept_whatever_the_CacheSize_and_Enabled_pages_up_to_it()
	{
		Run(() =>
		{
			var frame = new Frame { CacheSize = 1 };
			frame.Navigate(typeof(RequiredPage));
			var required = frame.Content;
			frame.Navigate(typeof(EnabledPage));
			var enabled1 = frame.Content;
			frame.Navigate(typeof(EnabledPage));
			var enabled2 = frame.Content;
			frame.Navigate(typeof(FirstPage));
			var disabled = frame.Content;
			frame.Navigate(typeof(SecondPage));

			frame.GoBack();
			Assert.NotSame(disabled, frame.Content);
			frame.GoBack();
			Assert.Same(enabled2, frame.Content);
			frame.GoBack();
			Assert.NotSame(enabled1, frame.Content);
			frame.GoBack();
			Assert.Same(required, frame.Content);
		});
	}

	[Fact]
	public void A_cached_page_is_not_created_again_on_GoBack_and_GoForward()
	{
		Run(() =>
		{
			Log.Clear();
			var frame = new Frame();
			frame.Navigate(typeof(RequiredPage));
			frame.Navigate(typeof(SecondPage));
			frame.GoBack();
			Assert.Equal(1, Log.Count(l => l == "RequiredPage.ctor"));
			Assert.Contains("RequiredPage.NavigatedTo", Log);
		});
	}

	[Fact]
	public void A_cached_page_is_reused_when_navigating_to_its_type_again()
	{
		Run(() =>
		{
			Log.Clear();
			var frame = new Frame();
			frame.Navigate(typeof(RequiredPage));
			var first = frame.Content;
			frame.Navigate(typeof(SecondPage));
			frame.Navigate(typeof(RequiredPage));
			Assert.Equal(1, Log.Count(l => l == "RequiredPage.ctor"));
			Assert.Same(first, frame.Content);
		});
	}

	[Fact]
	public void SetNavigationState_with_suppressNavigate_does_not_keep_a_page_of_another_type()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(FirstPage));
			var other = new Frame();
			other.Navigate(typeof(SecondPage));
			frame.SetNavigationState(other.GetNavigationState(), true);
			Assert.Null(frame.Content);
			frame.Navigate(typeof(FirstPage));
			frame.GoBack();
			Assert.IsType<SecondPage>(frame.Content);
		});
	}

	[Fact]
	public void The_navigation_state_round_trips_the_history_and_simple_parameters()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(FirstPage), "text");
			frame.Navigate(typeof(SecondPage), 42);
			frame.Navigate(typeof(RequiredPage), new object());
			frame.GoBack();
			string state = frame.GetNavigationState();

			var other = new Frame();
			NavigationEventArgs? seen = null;
			other.Navigated += (s, e) => seen = e;
			other.SetNavigationState(state);
			Assert.IsType<SecondPage>(other.Content);
			Assert.Equal(42, seen!.Parameter);
			Assert.Single(other.BackStack);
			Assert.Equal("text", other.BackStack[0].Parameter);
			Assert.Equal(typeof(RequiredPage), other.ForwardStack[0].SourcePageType);
			Assert.Null(other.ForwardStack[0].Parameter);
			Assert.Equal(state, other.GetNavigationState());
		});
	}

	[Fact]
	public void SetNavigationState_can_suppress_the_navigation()
	{
		Run(() =>
		{
			var frame = new Frame();
			frame.Navigate(typeof(FirstPage));
			frame.Navigate(typeof(SecondPage));
			string state = frame.GetNavigationState();
			var other = new Frame();
			other.SetNavigationState(state, true);
			Assert.Null(other.Content);
			Assert.Equal(typeof(SecondPage), other.CurrentSourcePageType);
			Assert.True(other.CanGoBack);
			Assert.Throws<ArgumentException>(() => other.SetNavigationState("garbage"));
		});
	}

	[Fact]
	public void The_transition_info_types_exist_and_reach_the_event_arguments()
	{
		Run(() =>
		{
			var frame = new Frame();
			NavigationEventArgs? seen = null;
			frame.Navigated += (s, e) => seen = e;
			var info = new DrillInNavigationTransitionInfo();
			frame.Navigate(typeof(FirstPage), null!, info);
			Assert.Same(info, seen!.NavigationTransitionInfo);
			frame.Navigate(typeof(SecondPage));
			Assert.IsType<EntranceNavigationTransitionInfo>(seen.NavigationTransitionInfo);
			Assert.Equal(SlideNavigationTransitionEffect.FromBottom, new SlideNavigationTransitionInfo().Effect);
			Assert.False(new CommonNavigationTransitionInfo().IsStaggeringEnabled);
		});
	}
}
