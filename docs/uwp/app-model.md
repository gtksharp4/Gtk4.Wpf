# The UWP app model on GTK

What `Gtk4.Uwp` does for the parts of a UWP app that are not XAML: the windows and views, input at the window, the
dispatcher, the lifecycle and the activation. Where GTK or the desktop cannot reproduce the UWP behaviour, the
difference is stated here instead of being faked. The plan is [../plans/uwp-on-gtk4.md](../plans/uwp-on-gtk4.md).

## One thread for every view (the main difference)

A UWP app runs each view on a thread of its own, with its own `CoreWindow`, `CoreDispatcher` and `Window.Current`.
GTK has one UI thread, so every view of a layer app runs on it: `CoreApplication.CreateNewView()` creates an extra GTK
toplevel on the same thread, and the view dispatcher decides which view code is running for.

- Inside a callback of `view.Dispatcher.RunAsync(...)`, and in the continuations of an `await` in that callback,
  `Window.Current`, `CoreWindow.GetForCurrentThread()` and the `Dispatcher` of new elements answer for that view.
  This is what makes the usual "create a view, put a frame in `Window.Current`, show it" snippet work.
- Outside such a callback `Window.Current` is the main view's window, except that after the user activates a window of
  a secondary view it answers with that window until the main window is activated again (so click handlers of a
  secondary view see their own window). Code that must touch a given view should go through its dispatcher, as in UWP.
- `RunAsync` on any dispatcher never runs inline: the callback is queued on the one main loop, in priority order
  (High, Normal, Low, Idle). Blocking the UI thread in one view blocks all of them.
- `CoreApplication.CreateNewView()` may be called from another thread; the view is then created on the UI thread and
  the call waits for it.

`ApplicationViewSwitcher.TryShowAsStandaloneAsync` and `SwitchAsync` present the view's window. Size preferences and
the switch animation are ignored, and a switch does not hide the view it leaves (windows of a desktop session do not
replace one another). An id that names no open view throws `ArgumentException`. The view id is the one the layer gives
the view (`Window.ViewId`, the value `ApplicationView.Id` reports).

## CoreWindow

`Bounds`, `Visible`, `Dispatcher`, `Activated`, `VisibilityChanged`, `SizeChanged`, `Closed`, `PointerCursor`,
`PointerPosition`, `IsInputEnabled` (with `InputEnabled`), `ActivationMode`, `GetKeyState`, `GetAsyncKeyState` and the
input events `KeyDown`, `KeyUp`, `CharacterReceived`, `PointerPressed`, `PointerMoved`, `PointerReleased`,
`PointerWheelChanged`, `PointerEntered`, `PointerExited`, `PointerCaptureLost`.

- The input events come from the window's own key and mouse events (the engine's tunnelling events, the same source
  as `InputPointerSource` in the WinUI layer). They run before the XAML elements see the event, and a handler that
  sets `Handled` keeps the event from the elements. `CoreDispatcher.AcceleratorKeyActivated` runs first for the keys
  of the keyboard (key down and up, and the system forms while Alt is down).
- GTK input arrives as keyboard and mouse events, so every pointer is a mouse (`PointerDeviceType` is `Mouse`), there
  is one intermediate point per event, and no touch or pen properties.
- `GetKeyState` and `GetAsyncKeyState` read the same tracked keyboard state (`Down` or `None`; the toggle state of Caps
  Lock is not tracked, so `Locked` is never reported).
- Not implemented: `AutomationProviderRequested`, `TouchHitTesting`, `ClosestInteractiveBoundsRequested`,
  `ResizeStarted` and `ResizeCompleted`, `GetCurrentKeyEventDeviceId` (`KeyEventArgs.DeviceId` is absent too).
  Typed text does not raise an accelerator key.

## CoreDispatcher

`RunAsync`, `TryRunAsync`, `RunIdleAsync`, `TryRunIdleAsync` with the four priorities, `CurrentPriority` (the priority
of the callback that runs), `HasThreadAccess`, `ShouldYield` (always false) and `ProcessEvents` /
`StopProcessEvents`: a nested run of the GTK main loop on the UI thread (`ProcessUntilQuit` runs until
`StopProcessEvents`; the all-pending options stop after 1,000 iterations so a re-arming source cannot hold the
caller). `ProcessEvents` on another thread throws `InvalidOperationException`. `IdleDispatchedHandlerArgs.IsDispatcherIdle`
is always true.

## CoreApplication

`Id` (always `App`), `Properties`, `MainView`, `Views`, `GetCurrentView()`, `CreateNewView()`, `Exit()`,
`EnablePrelaunch` (no effect), `Run(IFrameworkViewSource)` and the events `Suspending`, `Resuming`, `EnteredBackground`, `LeavingBackground`,
`BackgroundActivated`, `Exiting`, `UnhandledErrorDetected`. `CoreApplicationView` has `CoreWindow`, `Dispatcher`,
`DispatcherQueue`, `IsMain`, `IsHosted` and `IsComponent` (both false), `Properties` and `Activated`. Not implemented:
`RequestRestartAsync`, the use counts, `CoreApplicationViewTitleBar`
(`CoreApplicationView.TitleBar`, with the shell work) and `HostedViewClosing`.

`UnhandledErrorDetected` is raised after `Application.UnhandledException` ran, with `UnhandledError.Handled` telling
whether it handled the error; `Propagate()` rethrows an unhandled one.

`CoreApplication.Run(IFrameworkViewSource)` is for apps that have a `CoreWindow` and no XAML application. It starts the
GTK loop on the calling thread, creates the view with `CreateView()` and calls `Initialize(mainView)`,
`SetWindow(coreWindow)`, `Load("")`, `Run()` and `Uninitialize()` from the first activation (the provider's `Run`
normally activates the window and calls `CoreWindow.Dispatcher.ProcessEvents(ProcessUntilQuit)`). Closing the window
ends that `ProcessEvents` loop, as the end of a view's thread does; a provider whose `Run` returns ends the app.
`RunWithActivationFactories` is not provided. Tests: `ManifestActivationTests`.

## Lifecycle

| Event | When it is raised |
|---|---|
| `EnteredBackground` | no view is visible any more (every window minimised or hidden), and before `Suspending` when the app ends, unless it is already in the background. A deferral is taken but not awaited. |
| `LeavingBackground` | a view of a background app is visible again (a window is restored). |
| `Suspending` | the last window closed, or the session ends (`SIGTERM` or `SIGHUP`; on Windows what .NET maps to them). Raised on `Application.Suspending` and on `CoreApplication.Suspending` with the same `SuspendingOperation`. The app is ended once every deferral completed or the deadline (5 s) passed. `Exit()` does not raise it. |
| `Exiting` | the event loop ended. |
| `Resuming` | never: nothing suspends the process without ending it, so there is nothing to resume from. |

Minimising a window also raises `VisibilityChanged(false)` on it, and `Window.Visible` is false while it is minimised.

## Activation

`Application.Start` decides how the app is activated from its command line and the persisted execution state.

- **Launch** (`OnLaunched`): `LaunchActivatedEventArgs.Arguments` is the command line joined with spaces, `TileId` is
  `App`, `PrelaunchActivated` is false.
- **Protocol** (`OnActivated` with `ProtocolActivatedEventArgs`): a single argument that is a URI with a scheme of its
  own (not a path, not `file`). The scheme must be declared by a `uap:Protocol` extension of the `Package.appxmanifest`
  next to the app (copied by the package, read by `Package.Current`); an undeclared scheme is a launch
  (`OnLaunched`, the URI as `Arguments`), as UWP would never have routed it to the app. Without a manifest every scheme counts.
- **File** (`OnFileActivated` with `FileActivatedEventArgs`, verb `open`): all arguments are existing files, and with a
  manifest every extension is one of its `uap:FileType` entries (`.*` allows any, matching is case-insensitive); one
  undeclared file makes the whole command line a launch.
- `OnActivated` and `OnFileActivated` do nothing unless overridden, as in UWP: the app must create its window there.
  An app that does not override the handler gets a launch even for a declared scheme or type, so it always has a window.
- `CoreApplicationView.Activated` is raised before the override runs.
- `OnBackgroundActivated` and `CoreApplication.BackgroundActivated` are never raised: there is no background task host,
  so `BackgroundTaskBuilder` registrations are not run (`Windows.ApplicationModel.Background` only carries the types).
- `Application.RequiresPointerMode` is stored and has no effect (no mouse emulation for gamepads).

`PreviousExecutionState` comes from a one-word marker in a layer-private folder next to LocalState (`Gtk4/execution-state.txt`): the run
writes `Running` when it starts and its end state when it ends.

| Previous run | `PreviousExecutionState` |
|---|---|
| none, or it never wrote its end state (a crash, a kill), or it ended with an unhandled exception | `NotRunning` |
| ended by the last window closing or `Application.Exit()` | `ClosedByUser` |
| ended by the session ending (SIGTERM, SIGHUP), after `Suspending` | `Terminated` |

An app that restores its state when `PreviousExecutionState` is `Terminated` restores only after a session end, as
in UWP, not after a normal close. `Suspended` and `Running` are never
reported.

Mapping of the other states to UWP: `Running`, `Suspended` and `ClosedByUser` as a previous state need a process that
outlives its last window; the layer ends the process at the last window, so a later start sees `ClosedByUser` for a
normal close and `Terminated` after a session end (the two states UWP apps act on). `Resuming` stays unraised on
purpose: the layer has no suspended state to come back from (minimising raises `EnteredBackground` and
`LeavingBackground`, not `Suspending`), and raising it without one would make apps reload state they never dropped.
