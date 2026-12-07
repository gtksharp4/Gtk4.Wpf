# Gtk4.Uwp.Testing

UI test driver for UWP apps running on `Gtk4.Uwp`. It is the UWP counterpart of `Gtk4.WinUI.Testing` and is compiled
from the same sources: `Gtk4.Uwp.Testing.csproj` runs the build-time name mapping of the UWP layer
(`build/uwp/namespace-map.txt`, `Microsoft.UI.Xaml` to `Windows.UI.Xaml`) over the files of `Gtk4.WinUI.Testing` and
renames the types (`build/uwp/testing-renames.txt`: `WinUIAppHost` to `UwpAppHost`, `WinUIUiTest` to `UwpUiTest`,
`WinUIUiFact` to `UwpUiFact`). The files named `*.WinUI.cs` there start a `Window` and belong to the WinUI driver
only; the UWP halves are the `*.Page.cs` files of this folder. A change to a shared driver file is a change to both.

```csharp
public class MainPageTests : UwpUiTest<App>             // App : Windows.UI.Xaml.Application
{
	[UwpUiFact]
	public void Clicking_the_button_changes_the_greeting()
	{
		App.Find(By.AutomationId("ClickButton")).Click();
		App.WaitFor(By.AllOf(By.AutomationId("Greeting"), By.Name("Clicked")));
	}
}
```

- `UwpAppHost.Start<TApp>()` / `Start(Type)` run the app in the test process on the GTK thread, the way
  `Application.Start` would (a new application, then `OnLaunched`; `Window.Current` is created fresh and activated
  without taking the focus). `Start(Func<UIElement>)` and `UwpUiPageTest<TPage>` put a page into `Window.Current`
  instead of launching an application.
- Locators, waits, actions, `Input`, screenshots and evidence are those of the WinUI driver (see its readme), over the
  UWP automation peers (`Windows.UI.Xaml.Automation.Peers`).

`ElementNotFoundException` and `WaitTimeoutException` are the types of `Gtk4.Wpf.Testing`. Tests live in
`Gtk4.Uwp.Testing.Tests` (the Blank App `Gtk4.UwpSample` and a catalog page).
