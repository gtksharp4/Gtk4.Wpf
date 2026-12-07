using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.ApplicationModel.Core;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.Uwp.Tests;

/// <summary>Keeps the execution state marker of the tests out of the user's profile.</summary>
static class TestState
{
	internal static string Marker { get; } =
		Path.Combine(Path.GetTempPath(), "gtk4-uwp-tests-" + Environment.ProcessId, "state.txt");

	[ModuleInitializer]
	internal static void Init() => ExecutionStateStore.PathOverride = Marker;
}

/// <summary>An application whose activation entry points are recorded.</summary>
sealed class ActivationApp : Application
{
	/// <summary>Shows the window of the app without activating it, then closes it, which ends the app.</summary>
	public static void CloseWindow()
	{
		Window.Current.NoActivate = true;
		Window.Current.Activate();
		Window.Current.Close();
	}

	public List<string> Log { get; } = new List<string>();

	public IActivatedEventArgs? Activation { get; private set; }

	public Action<ActivationApp>? Activated { get; set; }

	protected override void OnLaunched(LaunchActivatedEventArgs e)
	{
		Log.Add("launched");
		Activation = e;
		Activated?.Invoke(this);
	}

	protected override void OnActivated(IActivatedEventArgs args)
	{
		Log.Add("activated " + args.Kind);
		Activation = args;
		Activated?.Invoke(this);
	}

	protected override void OnFileActivated(FileActivatedEventArgs args)
	{
		Log.Add("file " + args.Verb);
		Activation = args;
		Activated?.Invoke(this);
	}
}

/// <summary>The UWP app model: CoreWindow input, CoreDispatcher, CoreApplication and its views, lifecycle, activation.</summary>
public sealed class AppModelTests : GtkTestBase
{
	static (Window Window, Button Button) Host()
	{
		var window = Window.Current;
		window.NoActivate = true;
		var button = new Button();
		window.Content = new StackPanel { Children = { button } };
		return (window, button);
	}

	// --- CoreWindow input -------------------------------------------------------------------------------------

	[Fact]
	public void CoreWindow_key_events_run_before_the_elements_and_Handled_keeps_the_key_from_them()
	{
		Run(() =>
		{
			var (window, button) = Host();
			var log = new List<string>();
			window.CoreWindow.KeyDown += (s, e) =>
			{
				Assert.Same(window.CoreWindow, s);
				log.Add("core down " + e.VirtualKey + " " + e.KeyStatus.IsKeyReleased);
				e.Handled = e.VirtualKey == VirtualKey.F5;
			};
			window.CoreWindow.KeyUp += (s, e) => log.Add("core up " + e.VirtualKey + " " + e.KeyStatus.IsKeyReleased);
			button.KeyDown += (s, e) => log.Add("element down " + e.Key);
			button.Peer.RaiseKeyDownForTest(WpfInput.Key.F4);
			button.Peer.RaiseKeyUpForTest(WpfInput.Key.F4);
			button.Peer.RaiseKeyDownForTest(WpfInput.Key.F5);
			WpfInput.Keyboard.SetKeyUp(WpfInput.Key.F5);
			window.Close();
			Assert.Equal(new[]
			{
				"core down F4 False", "element down F4", "core up F4 True", "core down F5 False",
			}, log);
		});
	}

	[Fact]
	public void The_dispatcher_raises_AcceleratorKeyActivated_first_and_Handled_stops_the_key()
	{
		Run(() =>
		{
			var (window, button) = Host();
			var log = new List<string>();
			window.Dispatcher.AcceleratorKeyActivated += (s, e) =>
			{
				Assert.Same(window.Dispatcher, s);
				log.Add("accelerator " + e.EventType + " " + e.VirtualKey + " menu=" + e.KeyStatus.IsMenuKeyDown);
				e.Handled = e.VirtualKey == VirtualKey.F6;
			};
			window.CoreWindow.KeyDown += (s, e) => log.Add("core " + e.VirtualKey);
			try
			{
				button.Peer.RaiseKeyDownForTest(WpfInput.Key.F4);
				button.Peer.RaiseKeyDownForTest(WpfInput.Key.F6);
				button.Peer.RaiseKeyDownForTest(WpfInput.Key.X, WpfInput.ModifierKeys.Alt);
				button.Peer.RaiseKeyUpForTest(WpfInput.Key.X, WpfInput.ModifierKeys.Alt);
			}
			finally
			{
				WpfInput.Keyboard.Modifiers = WpfInput.ModifierKeys.None;
				WpfInput.Keyboard.SetKeyUp(WpfInput.Key.F6);
				window.Close();
			}
			Assert.Equal(new[]
			{
				"accelerator KeyDown F4 menu=False", "core F4",
				"accelerator KeyDown F6 menu=False",
				"accelerator SystemKeyDown X menu=True", "core X",
				"accelerator SystemKeyUp X menu=True",
			}, log);
		});
	}

	[Fact]
	public void CoreWindow_CharacterReceived_reports_typed_characters_and_GetKeyState_the_keys_down()
	{
		Run(() =>
		{
			var (window, button) = Host();
			var typed = new List<uint>();
			window.CoreWindow.CharacterReceived += (s, e) => typed.Add(e.KeyCode);
			button.Peer.DispatchGtkKeyPressed(0x68, 0, Environment.TickCount);
			button.Peer.DispatchGtkKeyPressed(0x69, 0, Environment.TickCount);
			WpfInput.Keyboard.SetKeyUp(WpfInput.Key.H);
			WpfInput.Keyboard.SetKeyUp(WpfInput.Key.I);
			Assert.Equal(new uint[] { 'h', 'i' }, typed);

			var core = window.CoreWindow;
			WpfInput.Keyboard.SetKeyUp(WpfInput.Key.A);
			Assert.Equal(CoreVirtualKeyStates.None, core.GetKeyState(VirtualKey.A));
			WpfInput.Keyboard.SetKeyDown(WpfInput.Key.A);
			try
			{
				Assert.Equal(CoreVirtualKeyStates.Down, core.GetKeyState(VirtualKey.A));
				Assert.Equal(CoreVirtualKeyStates.Down, core.GetAsyncKeyState(VirtualKey.A));
			}
			finally
			{
				WpfInput.Keyboard.SetKeyUp(WpfInput.Key.A);
				window.Close();
			}
		});
	}

	[Fact]
	public void CoreWindow_pointer_events_run_before_the_elements_and_Handled_stops_them()
	{
		Run(() =>
		{
			var (window, button) = Host();
			var core = window.CoreWindow;
			var log = new List<string>();
			bool handle = false;
			core.PointerPressed += (s, e) =>
			{
				log.Add("core pressed " + e.CurrentPoint.Properties.PointerUpdateKind);
				e.Handled = handle;
			};
			core.PointerReleased += (s, e) => log.Add("core released " + e.CurrentPoint.Properties.PointerUpdateKind);
			core.PointerMoved += (s, e) => log.Add("core moved " + e.CurrentPoint.Position.X);
			core.PointerWheelChanged += (s, e) => log.Add("core wheel " + e.CurrentPoint.Properties.MouseWheelDelta);
			button.PointerPressed += (s, e) => log.Add("element pressed");
			button.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 6), 1, true);
			button.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 6), 1, false);
			handle = true;
			button.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 6), 1, true);
			button.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 6), 1, false);
			button.Peer.RaiseMouseWheel(-120);
			var moved = new List<double>();
			core.PointerMoved += (s, e) => moved.Add(e.CurrentPoint.Position.Y);
			button.Peer.RaiseMouseMove(new Wpf.Point(3, 4));
			var position = core.PointerPosition;
			window.Close();
			Assert.Equal(new[]
			{
				"core pressed LeftButtonPressed", "element pressed", "core released LeftButtonReleased",
				"core pressed LeftButtonPressed", "core released LeftButtonReleased", "core wheel -120",
			}, log.GetRange(0, 6));
			Assert.Contains(4.0, moved);
			Assert.Equal(4.0, position.Y);
		});
	}

	[Fact]
	public void CoreWindow_PointerCursor_sets_the_cursor_of_the_window_content()
	{
		Run(() =>
		{
			var (window, _) = Host();
			var core = window.CoreWindow;
			Assert.Equal(CoreCursorType.Arrow, core.PointerCursor.Type);
			core.PointerCursor = new CoreCursor(CoreCursorType.Hand, 0);
			Assert.Equal(CoreCursorType.Hand, core.PointerCursor.Type);
			Assert.Same(WpfInput.Cursors.Hand, window.Peer.Cursor);
			core.PointerCursor = new CoreCursor(CoreCursorType.IBeam, 0);
			Assert.Same(WpfInput.Cursors.IBeam, window.Peer.Cursor);
			core.PointerCursor = null!;
			Assert.Null(window.Peer.Cursor);
			window.Close();
		});
	}

	[Fact]
	public void Disabling_input_stops_the_input_events_and_raises_InputEnabled()
	{
		Run(() =>
		{
			var (window, button) = Host();
			var core = window.CoreWindow;
			var log = new List<string>();
			core.KeyDown += (s, e) => log.Add("core " + e.VirtualKey);
			core.InputEnabled += (s, e) => log.Add("enabled " + e.InputEnabled);
			button.KeyDown += (s, e) => log.Add("element " + e.Key);
			core.IsInputEnabled = false;
			core.IsInputEnabled = false;
			button.Peer.RaiseKeyDownForTest(WpfInput.Key.F4);
			core.IsInputEnabled = true;
			button.Peer.RaiseKeyDownForTest(WpfInput.Key.F4);
			window.Close();
			Assert.Equal(new[] { "enabled False", "enabled True", "core F4", "element F4" }, log);
		});
	}

	// --- CoreDispatcher ---------------------------------------------------------------------------------------

	[Fact]
	public void The_dispatcher_runs_callbacks_by_priority_and_reports_the_current_priority()
	{
		Run(() =>
		{
			var dispatcher = Window.Current.Dispatcher;
			var order = new List<string>();
			var priorities = new List<CoreDispatcherPriority>();
			_ = dispatcher.RunIdleAsync(e => order.Add("idle"));
			_ = dispatcher.RunAsync(CoreDispatcherPriority.Low, () => order.Add("low"));
			_ = dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
			{
				order.Add("normal");
				priorities.Add(dispatcher.CurrentPriority);
			});
			_ = dispatcher.RunAsync(CoreDispatcherPriority.High, () =>
			{
				order.Add("high");
				priorities.Add(dispatcher.CurrentPriority);
			});
			Assert.Equal(CoreDispatcherPriority.Normal, dispatcher.CurrentPriority);
			Assert.True(Pump(() => order.Count == 4));
			Assert.Equal(new[] { "high", "normal", "low", "idle" }, order);
			Assert.Equal(new[] { CoreDispatcherPriority.High, CoreDispatcherPriority.Normal }, priorities);
			Assert.Equal(CoreDispatcherPriority.Normal, dispatcher.CurrentPriority);
			Window.Current.Close();
		});
	}

	[Fact]
	public void TryRunAsync_reports_whether_the_callback_ran_and_RunAsync_carries_its_exception()
	{
		Run(() =>
		{
			var dispatcher = Window.Current.Dispatcher;
			var ok = dispatcher.TryRunAsync(CoreDispatcherPriority.Normal, () => { });
			var failed = dispatcher.TryRunAsync(CoreDispatcherPriority.Normal, () => throw new InvalidOperationException());
			var idle = dispatcher.TryRunIdleAsync(e => Assert.True(e.IsDispatcherIdle));
			var thrown = dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => throw new InvalidOperationException("x"));
			Assert.True(Pump(() => ok.Status != AsyncStatus.Started && failed.Status != AsyncStatus.Started
				&& idle.Status != AsyncStatus.Started && thrown.Status != AsyncStatus.Started));
			Assert.True(ok.GetResults());
			Assert.False(failed.GetResults());
			Assert.True(idle.GetResults());
			Assert.Equal(AsyncStatus.Error, thrown.Status);
			Assert.Throws<InvalidOperationException>(() => thrown.GetResults());
			Assert.Throws<ArgumentNullException>(() => dispatcher.RunIdleAsync(null!));
			Window.Current.Close();
		});
	}

	[Fact]
	public void ProcessEvents_runs_the_queued_callbacks_of_the_calling_thread()
	{
		Run(() =>
		{
			var dispatcher = Window.Current.Dispatcher;
			bool ran = false;
			_ = dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => ran = true);
			Assert.False(ran);
			Assert.True(Pump(() =>
			{
				dispatcher.ProcessEvents(CoreProcessEventsOption.ProcessAllIfPresent);
				return ran;
			}));

			int count = 0;
			_ = dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => count++);
			dispatcher.ProcessEvents(CoreProcessEventsOption.ProcessOneAndAllPending);
			Assert.Equal(1, count);
			dispatcher.ProcessEvents(CoreProcessEventsOption.ProcessOneIfPresent);

			bool stopped = false;
			_ = dispatcher.RunAsync(CoreDispatcherPriority.Low, () =>
			{
				stopped = true;
				dispatcher.StopProcessEvents();
			});
			dispatcher.ProcessEvents(CoreProcessEventsOption.ProcessUntilQuit);
			Assert.True(stopped);
			Window.Current.Close();
		});
	}

	[Fact]
	public void ProcessEvents_must_run_on_the_UI_thread()
	{
		Run(() =>
		{
			var dispatcher = Window.Current.Dispatcher;
			Exception? error = null;
			var worker = new System.Threading.Thread(() =>
			{
				try
				{
					dispatcher.ProcessEvents(CoreProcessEventsOption.ProcessOneIfPresent);
				}
				catch (Exception ex)
				{
					error = ex;
				}
			});
			worker.Start();
			worker.Join();
			Assert.IsType<InvalidOperationException>(error);
			Window.Current.Close();
		});
	}

	// --- CoreApplication and views ----------------------------------------------------------------------------

	[Fact]
	public void The_main_view_is_the_window_of_the_thread_and_has_the_one_dispatcher()
	{
		Run(() =>
		{
			var window = Window.Current;
			var main = CoreApplication.MainView;
			Assert.Same(main, CoreApplication.MainView);
			Assert.True(main.IsMain);
			Assert.False(main.IsHosted);
			Assert.False(main.IsComponent);
			Assert.Same(window.CoreWindow, main.CoreWindow);
			Assert.Same(window.Dispatcher, main.Dispatcher);
			Assert.Same(main, CoreApplication.GetCurrentView());
			Assert.Equal(new[] { main }, CoreApplication.Views);
			Assert.Equal("App", CoreApplication.Id);
			main.Properties["k"] = 1;
			Assert.Equal(1, main.Properties["k"]);
			Assert.Equal(window.ViewId, main.Id);
			window.Close();
			// A closed main window is replaced with the next Window.Current: a new main view.
			var next = Window.Current;
			Assert.NotSame(window, next);
			Assert.Same(next.CoreWindow, CoreApplication.MainView.CoreWindow);
			next.Close();
		});
	}

	[Fact]
	public void CreateNewView_makes_a_second_window_whose_dispatcher_scopes_Window_Current()
	{
		Run(() =>
		{
			var main = Window.Current;
			main.NoActivate = true;
			var view = CoreApplication.CreateNewView();
			Assert.False(view.IsMain);
			Assert.Equal(2, CoreApplication.Views.Count);
			Assert.NotSame(main.CoreWindow, view.CoreWindow);
			Assert.NotEqual(main.ViewId, view.Id);
			Assert.NotSame(main.Dispatcher, view.Dispatcher);
			// Outside the view's callbacks the main window answers.
			Assert.Same(main, Window.Current);
			Window? inside = null, afterAwait = null;
			CoreWindow? coreInside = null;
			UIElement? created = null;
			var done = new TaskCompletionSource<bool>();
			_ = view.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
			{
				try
				{
					inside = Window.Current;
					coreInside = CoreWindow.GetForCurrentThread();
					created = new Button();
					await Task.Delay(20);
					afterAwait = Window.Current;
					done.SetResult(true);
				}
				catch (Exception ex)
				{
					done.SetException(ex);
				}
			});
			Assert.True(Pump(() => done.Task.IsCompleted), done.Task.Exception?.ToString() ?? "the awaited continuation never ran");
			Assert.True(done.Task.IsCompletedSuccessfully);
			Assert.NotSame(main, inside);
			Assert.Same(inside, afterAwait);
			Assert.Same(view.CoreWindow, coreInside);
			Assert.Same(view.Dispatcher, created!.Dispatcher);
			Assert.Same(main, Window.Current);
			view.CoreWindow.Close();
			Assert.Single(CoreApplication.Views);
			main.Close();
		});
	}

	[Fact]
	public void The_main_view_dispatcher_runs_callbacks_in_the_main_window_even_after_a_secondary_one_was_activated()
	{
		Run(() =>
		{
			var main = Window.Current;
			main.NoActivate = true;
			var mainView = CoreApplication.MainView;
			var view = CoreApplication.CreateNewView();
			view.Window.BecomeForeground();
			Assert.NotSame(main, Window.Current);
			Window? inside = null;
			var done = mainView.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => inside = Window.Current);
			Assert.True(Pump(() => inside != null));
			Assert.Same(main, inside);
			Assert.Same(mainView.Dispatcher, main.Dispatcher);
			Assert.Equal(CoreCursorType.Arrow, main.CoreWindow.PointerCursor.Type);
			view.CoreWindow.Close();
			main.Close();
		});
	}

	[Fact]
	public void A_file_argument_is_a_plain_launch_when_the_app_does_not_override_OnFileActivated()
	{
		Run(() =>
		{
			string file = Path.Combine(Path.GetTempPath(), "gtk4-uwp-plain-" + Environment.ProcessId + ".txt");
			File.WriteAllText(file, "x");
			Application.CommandLineOverride = new[] { file };
			try
			{
				BlankApp? app = null;
				Application.Start(p => app = new BlankApp { Launched = a => Window.Current.Close() });
				Assert.NotNull(app!.LaunchArgs);
				Assert.Equal(file, app.LaunchArgs!.Arguments);
			}
			finally
			{
				Application.CommandLineOverride = null;
				File.Delete(file);
			}
		});
	}

	[Fact]
	public void ApplicationViewSwitcher_shows_the_window_of_a_view_and_rejects_unknown_ids()
	{
		Run(() =>
		{
			var main = Window.Current;
			main.NoActivate = true;
			var view = CoreApplication.CreateNewView();
			var second = view.CoreWindow;
			Assert.False(second.Visible);
			var viewWindow = Window.Current;
			Window? target = null;
			_ = view.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
			{
				target = Window.Current;
				target.NoActivate = true;
				target.Content = new TextBlock { Text = "second" };
			});
			Assert.True(Pump(() => target != null));
			var shown = ApplicationViewSwitcher.TryShowAsStandaloneAsync(target!.ViewId, ViewSizePreference.UseHalf);
			Assert.True(Pump(() => shown.Status != AsyncStatus.Started));
			Assert.True(shown.GetResults());
			Assert.True(Pump(() => second.Visible));
			var switched = ApplicationViewSwitcher.SwitchAsync(target.ViewId, main.ViewId,
				ApplicationViewSwitchingOptions.SkipAnimation);
			Assert.True(Pump(() => switched.Status != AsyncStatus.Started));
			switched.GetResults();
			Assert.Throws<ArgumentException>(() => ApplicationViewSwitcher.TryShowAsStandaloneAsync(12345));
			Assert.Throws<ArgumentException>(() => ApplicationViewSwitcher.SwitchAsync(12345));
			second.Close();
			Assert.Throws<ArgumentException>(() => ApplicationViewSwitcher.TryShowAsStandaloneAsync(target.ViewId));
			main.Close();
		});
	}

	// --- Lifecycle --------------------------------------------------------------------------------------------

	[Fact]
	public void Minimising_enters_the_background_and_restoring_leaves_it()
	{
		Run(() =>
		{
			var log = new List<string>();
			Application.Start(p =>
			{
				var app = new BlankApp();
				app.Launched = a =>
				{
					var window = Window.Current;
					a.EnteredBackground += (s, e) => log.Add("app entered");
					a.LeavingBackground += (s, e) => log.Add("app leaving");
					EventHandler<EnteredBackgroundEventArgs> core = (s, e) => log.Add("core entered");
					CoreApplication.EnteredBackground += core;
					window.VisibilityChanged += (s, e) => log.Add(e.Visible ? "visible" : "hidden");
					Assert.True(Pump(() => window.Visible));
					log.Clear();
					window.Peer.SyncWindowStateFromGtk(Wpf.WindowState.Minimized);
					log.Add("minimised visible=" + window.Visible);
					window.Peer.SyncWindowStateFromGtk(Wpf.WindowState.Normal);
					log.Add("restored visible=" + window.Visible);
					CoreApplication.EnteredBackground -= core;
					window.Close();
				};
			});
			Assert.Equal(new[]
			{
				"hidden", "app entered", "core entered", "minimised visible=False",
				"visible", "app leaving", "restored visible=True",
			}, log.GetRange(0, 7));
		});
	}

	[Fact]
	public void Closing_the_last_window_raises_EnteredBackground_Suspending_on_both_events_and_Exiting()
	{
		Run(() =>
		{
			var log = new List<string>();
			SuspendingOperation? shared = null;
			Application.Start(p =>
			{
				var app = new BlankApp();
				app.Launched = a =>
				{
					a.EnteredBackground += (s, e) => log.Add("entered");
					a.Suspending += (s, e) =>
					{
						log.Add("app suspending");
						shared = e.SuspendingOperation;
					};
					a.Resuming += (s, e) => log.Add("resuming");
					EventHandler<SuspendingEventArgs> core = (s, e) =>
					{
						log.Add("core suspending");
						Assert.Same(shared, e.SuspendingOperation);
					};
					EventHandler<object> exiting = (s, e) => log.Add("exiting");
					CoreApplication.Suspending += core;
					CoreApplication.Exiting += exiting;
					Window.Current.Close();
					CoreApplication.Suspending -= core;
					CoreApplication.Exiting -= exiting;
				};
			});
			Assert.Equal(new[] { "entered", "app suspending", "core suspending" }, log);
		});
	}

	[Fact]
	public void A_deferral_taken_on_the_CoreApplication_event_delays_the_exit()
	{
		Run(() =>
		{
			bool completed = false;
			var exiting = new List<string>();
			Application.Start(p =>
			{
				var app = new BlankApp();
				app.Launched = a =>
				{
					SuspendingDeferral? deferral = null;
					EventHandler<SuspendingEventArgs> core = (s, e) => deferral = e.SuspendingOperation.GetDeferral();
					EventHandler<object> onExit = (s, e) => exiting.Add(completed ? "after deferral" : "too early");
					CoreApplication.Suspending += core;
					CoreApplication.Exiting += onExit;
					Window.Current.Close();
					_ = Window.Current.Dispatcher.RunAsync(CoreDispatcherPriority.Low, () =>
					{
						completed = true;
						deferral!.Complete();
					});
				};
			});
			Assert.True(completed);
			Assert.Equal(new[] { "after deferral" }, exiting);
		});
	}

	[Fact]
	public void Ending_the_session_suspends_with_deferrals_and_exits()
	{
		Run(() =>
		{
			bool raised = false;
			bool deferralDone = false;
			Application.Start(p =>
			{
				var app = new BlankApp();
				app.Launched = a =>
				{
					a.Suspending += (s, e) =>
					{
						raised = true;
						var deferral = e.SuspendingOperation.GetDeferral();
						_ = Window.Current.Dispatcher.RunAsync(CoreDispatcherPriority.Low, () =>
						{
							deferralDone = true;
							deferral.Complete();
						});
					};
					// The window is still open: only the session end suspends the app.
					a.EndSession();
				};
			});
			Assert.True(raised);
			Assert.True(deferralDone);
			Assert.Equal("Terminated", File.ReadAllText(TestState.Marker));
		});
	}

	[Fact]
	public void The_exit_state_is_persisted_for_the_next_launch()
	{
		Run(() =>
		{
			Directory.CreateDirectory(Path.GetDirectoryName(TestState.Marker)!);
			File.Delete(TestState.Marker);
			var seen = new List<ApplicationExecutionState>();
			void Launch(Action<BlankApp> body) => Application.Start(p =>
			{
				var app = new BlankApp();
				app.Launched = a =>
				{
					seen.Add(a.LaunchArgs!.PreviousExecutionState);
					body(a);
				};
			});

			Launch(a => Window.Current.Close());
			Assert.Equal("ClosedByUser", File.ReadAllText(TestState.Marker));
			Launch(a => a.Exit());
			Assert.Equal("ClosedByUser", File.ReadAllText(TestState.Marker));
			Launch(a => Window.Current.Close());
			// A run that never wrote its end state (a crash) leaves Running behind.
			File.WriteAllText(TestState.Marker, "Running");
			Launch(a => a.Exit());
			Assert.Throws<InvalidOperationException>(() => Launch(a => throw new InvalidOperationException("boom")));
			Assert.Equal("NotRunning", File.ReadAllText(TestState.Marker));
			Assert.Equal(new[]
			{
				ApplicationExecutionState.NotRunning, ApplicationExecutionState.ClosedByUser,
				ApplicationExecutionState.ClosedByUser, ApplicationExecutionState.NotRunning,
				ApplicationExecutionState.ClosedByUser,
			}, seen);
		});
	}

	// --- Activation -------------------------------------------------------------------------------------------

	[Fact]
	public void A_plain_launch_reports_the_command_line_tile_and_no_prelaunch()
	{
		Run(() =>
		{
			Application.CommandLineOverride = new[] { "--mode", "fast" };
			try
			{
				ActivationApp? app = null;
				Application.Start(p => app = new ActivationApp
				{
					Activated = a => ActivationApp.CloseWindow(),
				});
				Assert.Equal(new[] { "launched" }, app!.Log);
				var launch = Assert.IsType<LaunchActivatedEventArgs>(app.Activation);
				Assert.Equal("--mode fast", launch.Arguments);
				Assert.Equal("App", launch.TileId);
				Assert.False(launch.PrelaunchActivated);
				Assert.Equal(ActivationKind.Launch, launch.Kind);
			}
			finally
			{
				Application.CommandLineOverride = null;
			}
		});
	}

	[Fact]
	public void A_URI_on_the_command_line_is_a_protocol_activation_through_OnActivated()
	{
		Run(() =>
		{
			Application.CommandLineOverride = new[] { "contoso://open/item?id=7" };
			try
			{
				ActivationApp? app = null;
				Application.Start(p => app = new ActivationApp
				{
					Activated = a => ActivationApp.CloseWindow(),
				});
				Assert.Equal(new[] { "activated Protocol" }, app!.Log);
				var protocol = Assert.IsType<ProtocolActivatedEventArgs>(app.Activation);
				Assert.Equal(new Uri("contoso://open/item?id=7"), protocol.Uri);
				Assert.Equal(ActivationKind.Protocol, protocol.Kind);
			}
			finally
			{
				Application.CommandLineOverride = null;
			}
		});
	}

	[Fact]
	public void Existing_files_on_the_command_line_are_a_file_activation_through_OnFileActivated()
	{
		Run(() =>
		{
			string file = Path.Combine(Path.GetTempPath(), "gtk4-uwp-activation-" + Environment.ProcessId + ".txt");
			File.WriteAllText(file, "x");
			Application.CommandLineOverride = new[] { file };
			try
			{
				ActivationApp? app = null;
				Application.Start(p => app = new ActivationApp
				{
					Activated = a => ActivationApp.CloseWindow(),
				});
				Assert.Equal(new[] { "file open" }, app!.Log);
				var args = Assert.IsType<FileActivatedEventArgs>(app.Activation);
				Assert.Equal(ActivationKind.File, args.Kind);
				Assert.Equal("open", args.Verb);
				var item = Assert.Single(args.Files);
				Assert.Equal(Path.GetFullPath(file), item.Path);
			}
			finally
			{
				Application.CommandLineOverride = null;
				File.Delete(file);
			}
		});
	}

	[Fact]
	public void Activation_arguments_are_classified_from_the_command_line()
	{
		string file = Path.Combine(Path.GetTempPath(), "gtk4-uwp-classify-" + Environment.ProcessId + ".txt");
		File.WriteAllText(file, "x");
		try
		{
			Assert.Equal(ActivationKind.Launch, ActivationArguments.Classify(Array.Empty<string>(), out _, out _));
			Assert.Equal(ActivationKind.Launch, ActivationArguments.Classify(new[] { "--flag" }, out _, out _));
			Assert.Equal(ActivationKind.Launch, ActivationArguments.Classify(new[] { "a", "contoso:x" }, out _, out _));
			Assert.Equal(ActivationKind.Protocol, ActivationArguments.Classify(new[] { "mailto:me@example.com" }, out var uri, out _));
			Assert.Equal("mailto", uri!.Scheme);
			Assert.Equal(ActivationKind.File, ActivationArguments.Classify(new[] { file }, out _, out var files));
			Assert.Single(files!);
			// A missing file is not a file activation, and a path is not a protocol.
			Assert.Equal(ActivationKind.Launch, ActivationArguments.Classify(new[] { file + ".missing" }, out _, out _));
			Assert.Equal(ActivationKind.Launch, ActivationArguments.Classify(new[] { Path.GetTempPath() }, out _, out _));
		}
		finally
		{
			File.Delete(file);
		}
	}

	[Fact]
	public void RequiresPointerMode_is_stored_and_OnBackgroundActivated_is_never_raised_by_the_layer()
	{
		Run(() =>
		{
			ActivationApp? app = null;
			bool backgroundRaised = false;
			EventHandler<BackgroundActivatedEventArgs> handler = (s, e) => backgroundRaised = true;
			CoreApplication.BackgroundActivated += handler;
			try
			{
				Application.Start(p => app = new ActivationApp
				{
					Activated = a =>
					{
						Assert.Equal(ApplicationRequiresPointerMode.Auto, a.RequiresPointerMode);
						a.RequiresPointerMode = ApplicationRequiresPointerMode.WhenRequested;
						Assert.Equal(ApplicationRequiresPointerMode.WhenRequested, a.RequiresPointerMode);
						ActivationApp.CloseWindow();
					},
				});
				Assert.False(backgroundRaised);
			}
			finally
			{
				CoreApplication.BackgroundActivated -= handler;
			}
		});
	}

	[Fact]
	public void CoreApplication_raises_UnhandledErrorDetected_with_the_XAML_outcome()
	{
		Run(() =>
		{
			var seen = new List<string>();
			UnhandledError? last = null;
			EventHandler<UnhandledErrorDetectedEventArgs> detected = (s, e) =>
			{
				last = e.UnhandledError;
				seen.Add("detected handled=" + e.UnhandledError.Handled);
			};
			CoreApplication.UnhandledErrorDetected += detected;
			try
			{
				Application.Start(p =>
				{
					var app = new BlankApp();
					app.UnhandledException += (s, e) =>
					{
						seen.Add("xaml " + e.Message);
						e.Handled = true;
					};
					app.Launched = a =>
					{
						// An exception out of a dispatcher callback is an unhandled error.
						Wpf.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
							new Action(() => throw new InvalidOperationException("recovered")));
						_ = Window.Current.Dispatcher.RunAsync(CoreDispatcherPriority.Low, () => Window.Current.Close());
					};
				});
			}
			finally
			{
				CoreApplication.UnhandledErrorDetected -= detected;
			}
			Assert.Equal(new[] { "xaml recovered", "detected handled=True" }, seen);
			last!.Propagate();

			var failure = new InvalidOperationException("fatal");
			var unhandled = new UnhandledError(failure, false);
			Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => unhandled.Propagate()));
		});
	}
}

