# Gtk4.WinUI.Testing

UI test driver for WinUI 3 apps running on `Gtk4.WinUI`. It is the WinUI counterpart of `Gtk4.Wpf.Testing` and
reuses its framework-neutral parts (the GTK thread and its loop-pumping waits, the tree dump, the pattern actions and
the snapshot code) through a project reference; only the app host and the locators are WinUI-specific.

```csharp
public class MainPageTests : WinUIUiTest<App>          // App : Microsoft.UI.Xaml.Application
{
	[WinUIUiFact]
	public void Clicking_the_button_changes_the_greeting()
	{
		App.Find(By.AutomationId("ClickButton")).Click();
		App.WaitFor(By.AllOf(By.AutomationId("Greeting"), By.Name("Clicked")));
	}
}
```

- `WinUIAppHost.Start<TApp>()` / `Start(Func<Window>)` run the app in the test process on the GTK thread, the way
  `Application.Start` would (a new application, then `OnLaunched`). Windows are shown without taking the focus.
- Locators: `By.AutomationId` (the `x:Name` unless `AutomationProperties.AutomationId` is set), `By.Name`,
  `By.ControlType`, `By.ClassName` and `By.Type<T>()` (a WinUI element type), combined with `AllOf`/`And`/`AnyOf`.
- Waits pump the GTK loop (`WaitUntil`, `WaitFor`, `WaitForGone`, `WaitForIdle`); a timeout carries the automation tree.
- Actions go through the WinUI automation peers' patterns: `Click`/`Invoke`, `Toggle`/`Check`/`Uncheck`, `SetText`,
  `Select`, `Expand`/`Collapse`, `SetValue`, `Scroll`/`ScrollTo`.
- `Input` raises routed keyboard and mouse events through the engine's input path. There is no operating-system input.
- `WinUIUiWindowTest<TWindow>` starts a `Window` instead of an `Application`; `WinUIAppHost.Start(Type)` takes an
  application type. `ElementOf<T>` maps an automation element back to its `UIElement`, `DumpTree` prints the tree.
- `Screenshot`, `SaveScreenshot` and `SaveEvidence` write GTK snapshots and the automation tree (a failing
  `WinUIUiTest` saves both to `WinUIAppHost.EvidenceDirectory`, which is the WPF driver's directory).

`ElementNotFoundException` and `WaitTimeoutException` are the types of `Gtk4.Wpf.Testing`.

See also: the [WinUI plan](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/plans/winui3-on-gtk4.md), the [support matrix](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/winui/support-matrix.md) and the
[documentation index](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/ReadMe.md).
