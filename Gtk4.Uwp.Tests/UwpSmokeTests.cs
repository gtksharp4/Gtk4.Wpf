using System;
using System.Collections.Generic;
using System.Threading;
using Gtk4.WinUI.Tests;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;
using Xunit;

namespace Gtk4.Uwp.Tests;

sealed class BlankPage : Page
{
	public BlankPage()
	{
		Greeting = new TextBlock { Text = "Hello, UWP on GTK!" };
		ClickButton = new Button { Content = "Click me" };
		ClickButton.Click += (s, e) => Greeting.Text = "Clicked";
		var panel = new StackPanel { Spacing = 12 };
		panel.Children.Add(Greeting);
		panel.Children.Add(ClickButton);
		Content = panel;
	}

	public TextBlock Greeting { get; }

	public Button ClickButton { get; }

	public object? NavigationParameter { get; private set; }

	protected override void OnNavigatedTo(NavigationEventArgs e) => NavigationParameter = e.Parameter;
}

/// <summary>The Blank App template's application, with a hook for what a test does once launched.</summary>
sealed class BlankApp : Application
{
	public Action<BlankApp>? Launched { get; set; }

	public LaunchActivatedEventArgs? LaunchArgs { get; private set; }

	protected override void OnLaunched(LaunchActivatedEventArgs e)
	{
		LaunchArgs = e;
		Window.Current.NoActivate = true;
		var root = new Frame();
		Window.Current.Content = root;
		root.Navigate(typeof(BlankPage), e.Arguments);
		Window.Current.Activate();
		Launched?.Invoke(this);
	}
}

public sealed class UwpSmokeTests : GtkTestBase
{
	[Fact]
	public void A_Button_TextBlock_StackPanel_page_lays_out_and_renders()
	{
		Run(() =>
		{
			var page = new BlankPage { Width = 300, Height = 200 };
			var window = Window.Current;
			window.NoActivate = true;
			window.Content = page;
			window.Activate();
			try
			{
				Assert.True(Pump(() => page.Peer.IsLoaded && page.Peer.Widget.IsMapped && page.Peer.ActualWidth > 0),
					"The page was not shown and laid out.");
				Assert.True(page.Greeting.ActualWidth > 0 && page.Greeting.ActualHeight > 0);
				Assert.True(page.ClickButton.ActualWidth > 0 && page.ClickButton.ActualHeight > 0);
				Assert.True(page.ClickButton.Peer.Widget.IsMapped);
				// The button sits below the text in the stack.
				var root = window.Peer.Widget;
				Assert.True(page.Greeting.Peer.Widget.ComputeBounds(root, out var text));
				Assert.True(page.ClickButton.Peer.Widget.ComputeBounds(root, out var button));
				Assert.True(button.Y >= text.Y + text.Height);
				// Something other than one flat colour was drawn.
				var pixels = WidgetPixels.Capture(page.ClickButton.Peer.Widget);
				var first = pixels.At(0, 0);
				bool varied = false;
				for (int y = 0; y < pixels.Height && !varied; y += 2)
					for (int x = 0; x < pixels.Width && !varied; x += 2)
						varied = pixels.At(x, y) != first;
				Assert.True(varied, "The button rendered as one flat colour.");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void Window_Current_is_stable_and_shows_its_Content()
	{
		Run(() =>
		{
			var window = Window.Current;
			Assert.Same(window, Window.Current);
			window.NoActivate = true;
			var page = new BlankPage();
			window.Content = page;
			Assert.Same(page, window.Content);
			Assert.False(window.Visible);
			window.Activate();
			try
			{
				Assert.True(Pump(() => window.Visible && page.Peer.IsLoaded && window.Bounds.Width > 0));
				Assert.True(window.Bounds.Width > 0 && window.Bounds.Height > 0);
				Assert.Same(window.CoreWindow, CoreWindow.GetForCurrentThread());
				Assert.Same(window.Dispatcher, window.CoreWindow.Dispatcher);
			}
			finally
			{
				window.Close();
			}
			// A closed window is forgotten: the next Current is a new one.
			Assert.NotSame(window, Window.Current);
			Window.Current.Close();
		});
	}

	[Fact]
	public void Window_events_Activated_SizeChanged_and_Closed_are_raised()
	{
		Run(() =>
		{
			var window = Window.Current;
			window.NoActivate = true;
			window.Content = new BlankPage();
			var raised = new List<string>();
			window.SizeChanged += (s, e) =>
			{
				Assert.Same(window, s);
				if (e.Size.Width > 0)
					raised.Add("size");
			};
			window.Closed += (s, e) => raised.Add("closed");
			window.VisibilityChanged += (s, e) => raised.Add(e.Visible ? "visible" : "hidden");
			window.Activate();
			Assert.True(Pump(() => raised.Contains("size")));
			window.Close();
			Assert.Contains("closed", raised);
			Assert.Contains("visible", raised);
		});
	}

	[Fact]
	public void CoreDispatcher_RunAsync_runs_later_on_the_GTK_thread()
	{
		Run(() =>
		{
			int gtkThread = Environment.CurrentManagedThreadId;
			int ranOn = -1, otherRanOn = -1, laterRanOn = -1;
			bool hasAccess = false, ranLater = false, offThread = false, nodeHasAccess = false;
			Windows.Foundation.IAsyncAction? action = null;
			Application.Start(p => new BlankApp
			{
				Launched = a =>
				{
					var dispatcher = Window.Current.Dispatcher;
					hasAccess = dispatcher.HasThreadAccess;
					nodeHasAccess = new BlankPage().Dispatcher.HasThreadAccess;
					action = dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => ranOn = Environment.CurrentManagedThreadId);
					ranLater = ranOn == -1;
					// From another thread: the call returns, the handler still runs on the GTK thread.
					var worker = new Thread(() =>
					{
						offThread = !dispatcher.HasThreadAccess;
						_ = dispatcher.RunAsync(CoreDispatcherPriority.High, () =>
						{
							otherRanOn = Environment.CurrentManagedThreadId;
							_ = dispatcher.RunAsync(CoreDispatcherPriority.Low, () =>
							{
								laterRanOn = Environment.CurrentManagedThreadId;
								Window.Current.Close();
							});
						});
					});
					worker.Start();
					worker.Join();
				},
			});
			Assert.True(hasAccess);
			Assert.True(nodeHasAccess);
			Assert.True(ranLater, "RunAsync ran the handler before it returned.");
			Assert.Equal(gtkThread, ranOn);
			Assert.True(offThread);
			Assert.Equal(gtkThread, otherRanOn);
			Assert.Equal(gtkThread, laterRanOn);
			Assert.Equal(Windows.Foundation.AsyncStatus.Completed, action!.Status);
			action.GetResults();
		});
	}

	[Fact]
	public void RunAsync_rejects_a_null_handler()
	{
		Run(() =>
		{
			Assert.Throws<ArgumentNullException>(() => Window.Current.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, null!));
			Window.Current.Close();
		});
	}

	[Fact]
	public void Frame_Navigate_creates_the_page_and_passes_the_parameter()
	{
		Run(() =>
		{
			var frame = new Frame();
			Assert.True(frame.Navigate(typeof(BlankPage), "arg"));
			var page = Assert.IsType<BlankPage>(frame.Content);
			Assert.Equal("arg", page.NavigationParameter);
			Assert.Equal(typeof(BlankPage), frame.CurrentSourcePageType);
			Assert.Same(frame, page.Frame);
		});
	}

	[Fact]
	public void Start_runs_OnLaunched_with_the_arguments_and_exits_when_the_last_window_closes()
	{
		Run(() =>
		{
			BlankApp? app = null;
			bool onUiThread = false;
			Application.Start(p =>
			{
				app = new BlankApp
				{
					Launched = a =>
					{
						onUiThread = Window.Current.Dispatcher.HasThreadAccess;
						Assert.Same(a, Application.Current);
						Assert.IsType<BlankPage>(((Frame)Window.Current.Content).Content);
						Window.Current.Close();
					},
				};
			});
			Assert.True(onUiThread);
			Assert.NotNull(app!.LaunchArgs);
			Assert.Null(Application.Current);
		});
	}

	[Fact]
	public void Suspending_is_raised_when_the_last_window_closes_and_a_deferral_delays_the_exit()
	{
		Run(() =>
		{
			bool raised = false;
			SuspendingDeferral? deferral = null;
			DateTimeOffset deadline = default;
			bool closedByUser = false;
			bool deferralCompleted = false;
			Application.Start(p =>
			{
				var app = new BlankApp();
				app.Launched = a =>
				{
					a.Suspending += (s, e) =>
					{
						raised = true;
						deadline = e.SuspendingOperation.Deadline;
						deferral = e.SuspendingOperation.GetDeferral();
					};
					Window.Current.Close();
					closedByUser = true;
					// The loop is still running: the deferral holds the exit until it is completed.
					_ = Window.Current.Dispatcher.RunAsync(CoreDispatcherPriority.Low, () =>
					{
						Assert.NotNull(Application.Current);
						deferralCompleted = true;
						deferral!.Complete();
					});
				};
			});
			Assert.True(closedByUser);
			Assert.True(raised);
			Assert.True(deferralCompleted, "The loop ended before the deferral was completed.");
			Assert.True(deadline > DateTimeOffset.Now.AddSeconds(-1));
		});
	}

	[Fact]
	public void Suspending_without_a_deferral_exits_at_once()
	{
		Run(() =>
		{
			int raised = 0;
			Application.Start(p =>
			{
				var app = new BlankApp();
				app.Launched = a =>
				{
					a.Suspending += (s, e) => raised++;
					Window.Current.Close();
				};
			});
			Assert.Equal(1, raised);
		});
	}

	[Fact]
	public void An_element_Dispatcher_is_the_one_of_its_owning_thread_also_when_read_from_another()
	{
		Run(() =>
		{
			int gtkThread = Environment.CurrentManagedThreadId;
			bool access = true;
			int ranOn = -1;
			Application.Start(p => new BlankApp
			{
				Launched = a =>
				{
					var page = new BlankPage();
					var worker = new Thread(() =>
					{
						access = page.Dispatcher.HasThreadAccess;
						_ = page.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
						{
							ranOn = Environment.CurrentManagedThreadId;
							Window.Current.Close();
						});
					});
					worker.Start();
					worker.Join();
				},
			});
			Assert.False(access, "The element's dispatcher claimed access on a background thread.");
			Assert.Equal(gtkThread, ranOn);
		});
	}

	[Fact]
	public void Window_Current_is_null_on_a_thread_that_is_not_the_UI_thread_and_creates_no_window()
	{
		Run(() =>
		{
			bool wasNull = false, coreWindowNull = false;
			Application.Start(p => new BlankApp
			{
				Launched = a =>
				{
					var worker = new Thread(() =>
					{
						wasNull = Window.Current == null;
						coreWindowNull = CoreWindow.GetForCurrentThread() == null;
					});
					worker.Start();
					worker.Join();
					Assert.Single(a.Windows);
					Window.Current.Close();
				},
			});
			Assert.True(wasNull);
			Assert.True(coreWindowNull);
		});
	}

	[Fact]
	public void Exit_does_not_raise_Suspending()
	{
		Run(() =>
		{
			int raised = 0;
			Application.Start(p => new BlankApp
			{
				Launched = a =>
				{
					a.Suspending += (s, e) => raised++;
					a.Exit();
				},
			});
			Assert.Equal(0, raised);
		});
	}

	[Fact]
	public void A_deferral_that_is_never_completed_ends_the_app_at_the_deadline()
	{
		Run(() =>
		{
			var previous = Application.SuspendingDeadline;
			Application.SuspendingDeadline = TimeSpan.FromMilliseconds(300);
			try
			{
				bool raised = false;
				var watch = System.Diagnostics.Stopwatch.StartNew();
				Application.Start(p => new BlankApp
				{
					Launched = a =>
					{
						a.Suspending += (s, e) =>
						{
							raised = true;
							_ = e.SuspendingOperation.GetDeferral();
						};
						Window.Current.Close();
					},
				});
				Assert.True(raised);
				Assert.True(watch.Elapsed < TimeSpan.FromSeconds(4), "The app did not end at the deadline.");
			}
			finally
			{
				Application.SuspendingDeadline = previous;
			}
		});
	}

	[Fact]
	public void A_deferral_completed_on_another_thread_ends_the_app_on_the_UI_thread()
	{
		Run(() =>
		{
			int gtkThread = Environment.CurrentManagedThreadId;
			SuspendingDeferral? deferral = null;
			Application.Start(p => new BlankApp
			{
				Launched = a =>
				{
					a.Suspending += (s, e) => deferral = e.SuspendingOperation.GetDeferral();
					Window.Current.Close();
					new Thread(() => deferral!.Complete()).Start();
				},
			});
			Assert.NotNull(deferral);
			Assert.Equal(gtkThread, Environment.CurrentManagedThreadId);
		});
	}
}
