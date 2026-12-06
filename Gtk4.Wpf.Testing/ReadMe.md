# Gtk4.Wpf.Testing

UI test driver (xUnit v3) for WPF apps running on `Gtk4.Wpf`. The app runs in the test process on the GTK thread;
tests find elements through UI Automation and act on them without operating-system input.

```csharp
public class MainWindowTests : WpfUiTest<App>          // App : System.Windows.Application
{
	[WpfUiFact]
	public void Clicking_the_button_changes_the_greeting()
	{
		App.Find(By.AutomationId("ClickButton")).Click();
		App.WaitFor(By.AllOf(By.AutomationId("Greeting"), By.Name("Clicked")));
	}
}
```

- `WpfAppHost.Start<TApp>()`, `Start(Type)` and `Start(Func<Window>)` start the app; `WpfUiWindowTest<TWindow>`
  shows a window instead of an application. Windows are shown without taking the focus.
- Locators: `By.AutomationId`, `By.Name`, `By.ControlType` and `By.ClassName`, combined with `AllOf` and `AnyOf`.
- Waits pump the GTK loop (`WaitUntil`, `WaitFor`, `WaitForIdle`); a timeout reports the automation tree.
- Actions go through the automation patterns: `Click`, `Check`/`Uncheck`, `Type`, `Select`, `Expand`/`Collapse`,
  `GetText`, and the `As*` pattern accessors. `UiInput` raises routed keyboard and mouse events.
- `Screenshot`, `SaveScreenshot`, `SaveEvidence` and `DumpTree` capture GTK snapshots and the automation tree; a
  failing `WpfUiTest` saves both to `WpfAppHost.EvidenceDirectory`.
- `[WpfUiFact]` skips when no GTK runtime or display is available, unless `XF_GTK_REQUIRE_NATIVE=1` is set (CI sets
  it, so a broken install fails). UI test classes share one collection and do not run in parallel.

On Linux run the tests under an X server (`xvfb-run -a dotnet test`). The WinUI counterpart is `Gtk4.WinUI.Testing`.
Documentation index: [docs/ReadMe.md](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/ReadMe.md).
