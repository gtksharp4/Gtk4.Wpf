using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class ApplicationTests : GtkTestBase
{
	[Fact]
	public void Start_runs_the_callback_then_OnLaunched_and_returns_after_Exit()
	{
		Run(() =>
		{
			var order = new List<string>();
			HelloApplication? app = null;
			Application.Start(p =>
			{
				order.Add("callback");
				Assert.NotNull(DispatcherQueue.GetForCurrentThread());
				app = new HelloApplication
				{
					Launched = a =>
					{
						order.Add("launched");
						Assert.Same(a, Application.Current);
						a.Exit();
					},
				};
			});
			order.Add("returned");
			Assert.Equal(new[] { "callback", "launched", "returned" }, order);
			Assert.True(app!.OnLaunchedCalled);
			Assert.Null(Application.Current);
			Assert.Null(DispatcherQueue.GetForCurrentThread());
		});
	}

	[Fact]
	public void Start_without_an_Application_in_the_callback_throws()
	{
		Run(() =>
		{
			Assert.Throws<InvalidOperationException>(() => Application.Start(p => { }));
			// The failed start leaves the process able to start again.
			Application.Start(p => new HelloApplication { Launched = a => a.Exit() });
		});
	}

	[Fact]
	public void Start_rejects_a_null_callback_and_a_second_Application()
	{
		Run(() =>
		{
			Assert.Throws<ArgumentNullException>(() => Application.Start(null!));
			Application.Start(p =>
			{
				new HelloApplication { Launched = a => a.Exit() };
				Assert.Throws<InvalidOperationException>(() => new HelloApplication());
			});
		});
	}

	[Fact]
	public void OnLaunched_gets_the_command_line_without_the_executable()
	{
		Run(() =>
		{
			LaunchActivatedEventArgs? seen = null;
			Application.Start(p => new HelloApplication
			{
				Launched = a =>
				{
					seen = a.LaunchArgs;
					a.Exit();
				},
			});
			Assert.NotNull(seen);
			Assert.Equal(seen!.Arguments, seen.UWPLaunchActivatedEventArgs.Arguments);
			Assert.Equal(Windows.ApplicationModel.Activation.ActivationKind.Launch, seen.UWPLaunchActivatedEventArgs.Kind);
		});
	}

	[Fact]
	public void The_last_window_closing_ends_Start_in_the_default_shutdown_mode()
	{
		Run(() =>
		{
			HelloApplication? app = null;
			bool closedRaised = false;
			Application.Start(p =>
			{
				app = new HelloApplication();
				Assert.Equal(DispatcherShutdownMode.OnLastWindowClose, app.DispatcherShutdownMode);
				app.Launched = a =>
				{
					var window = new HelloWindow();
					window.Closed += (s, e) => closedRaised = true;
					window.Activate();
					DispatcherQueue.GetForCurrentThread()!.TryEnqueue(() => window.Close());
				};
			});
			Assert.True(closedRaised);
			Assert.Empty(app!.Windows);
		});
	}

	[Fact]
	public void Closing_a_window_does_not_end_Start_with_OnExplicitShutdown()
	{
		Run(() =>
		{
			int closes = 0;
			Application.Start(p =>
			{
				var app = new HelloApplication { DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown };
				app.Launched = a =>
				{
					var window = new HelloWindow();
					window.Closed += (s, e) => closes++;
					window.Activate();
					var queue = DispatcherQueue.GetForCurrentThread()!;
					queue.TryEnqueue(() =>
					{
						window.Close();
						queue.TryEnqueue(() => a.Exit());
					});
				};
			});
			Assert.Equal(1, closes);
		});
	}

	[Fact]
	public void Window_Closed_Handled_cancels_the_close()
	{
		Run(() =>
		{
			var window = new HelloWindow();
			int raised = 0;
			window.Closed += (s, e) =>
			{
				raised++;
				e.Handled = raised == 1;
			};
			window.Activate();
			Assert.True(Pump(() => window.Visible));
			window.Close();
			Assert.True(window.Visible);
			window.Close();
			Assert.False(window.Visible);
			Assert.Equal(2, raised);
		});
	}

	[Fact]
	public void An_exception_in_OnLaunched_reaches_UnhandledException_and_can_be_handled()
	{
		Run(() =>
		{
			Exception? seen = null;
			Application.Start(p =>
			{
				var app = new HelloApplication();
				app.UnhandledException += (s, e) =>
				{
					seen = e.Exception;
					e.Handled = true;
					app.Exit();
				};
				app.Launched = a => throw new InvalidOperationException("boom");
			});
			Assert.Equal("boom", seen!.Message);
		});
	}

	[Fact]
	public void An_exception_in_a_Click_handler_reaches_UnhandledException_and_Handled_keeps_the_loop_alive()
	{
		Run(() =>
		{
			Exception? seen = null;
			bool survived = false;
			Application.Start(p =>
			{
				var app = new HelloApplication();
				app.UnhandledException += (s, e) =>
				{
					seen = e.Exception;
					e.Handled = true;
				};
				app.Launched = a =>
				{
					var button = new Microsoft.UI.Xaml.Controls.Button();
					button.Click += (s, e) => throw new InvalidOperationException("click boom");
					var queue = DispatcherQueue.GetForCurrentThread()!;
					queue.TryEnqueue(() => ((System.Windows.Controls.Button)button.Peer).AutomationClick());
					queue.TryEnqueue(() =>
					{
						survived = true;
						a.Exit();
					});
				};
			});
			Assert.Equal("click boom", seen!.Message);
			Assert.True(survived);
		});
	}

	[Fact]
	public void An_unhandled_exception_in_OnLaunched_ends_Start_and_is_rethrown()
	{
		Run(() =>
		{
			var ex = Assert.Throws<InvalidOperationException>(() => Application.Start(p =>
				new HelloApplication { Launched = a => throw new InvalidOperationException("fatal") }));
			Assert.Equal("fatal", ex.Message);
			Assert.Null(Application.Current);
		});
	}

	[Fact]
	public void Window_AppWindow_reflects_the_title_and_Window_Current_is_null()
	{
		Run(() =>
		{
			var window = new Window { Title = "t" };
			Assert.Equal("t", window.AppWindow.Title);
			window.AppWindow.Title = "u";
			Assert.Equal("u", window.Peer.Title);
			Assert.Null(Window.Current);
			window.AppWindow.SetIcon("Assets/does-not-exist.ico");
			window.AppWindow.Move(new Windows.Graphics.PointInt32(1, 2));
			window.Peer.Close();
		});
	}
}
