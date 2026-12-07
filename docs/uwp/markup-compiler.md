# UWP markup compilation (`Gtk4Framework=Uwp`)

Part of [the UWP plan](../plans/uwp-on-gtk4.md), phase 1. `Gtk4Framework=Uwp` is an option set of the WinUI front end of
`Gtk4.MarkupCompiler` (`Gtk4.MarkupCompiler/WinUI/`), not a fourth front end: `WinUIXamlCodeGenerator.Uwp` switches the
XAML root namespace and the entry point, everything else (value conversion, templates, `{x:Bind}`, styles, dictionaries)
is shared with WinUI.

The generator reflects over the runtime assemblies it is given (`ReferencePath`). In a UWP build those are `Gtk4.Uwp.Xaml`
and, for WinUI 2 types, `Gtk4.Uwp.WinUI2` (phases 1 and 4 of the plan).

## What the option set changes

| Area | WinUI | UWP |
|---|---|---|
| Default xmlns (`.../winfx/2006/xaml/presentation`) | `Microsoft.UI.Xaml`, `.Controls`, `.Controls.Primitives`, `.Media*`, `.Shapes`, `.Documents`, `.Data`, `.Input`, `.Navigation`, `.Automation`, plus `Windows.UI` | the same list under `Windows.UI.Xaml` |
| `using:Microsoft.UI.Xaml.Controls` (`muxc`) | WinUI 3 controls | WinUI 2 types, resolved by namespace in whatever assembly is referenced |
| Generated base classes, `Thickness`, `GridLength`, bindings, `ResourceDictionary` | `global::Microsoft.UI.Xaml.*` | `global::Windows.UI.Xaml.*` |
| `App.xaml` entry point | `Microsoft.UI.Xaml.Application.Start`, with the dispatcher-queue synchronization context installed | `Windows.UI.Xaml.Application.Start((p) => { new App(); })`. The framework installs the synchronization context, as the real runtime does |
| Conditional XAML | `UniversalApiContract` up to 19, major version only | the table below |
| `x:DeferLoadStrategy`, `x:Load` | deferred, see below | deferred, see below |
| `x:Phase` | accepted, ignored | accepted, ignored (no phased rendering; the whole template renders at once) |
| `ms-appx:///`, `ms-appdata:///`, relative dictionary `Source` | compiled and merged | identical |

## Conditional XAML

`IsApiContractPresent` / `IsApiContractNotPresent` (with an optional minor version), `IsTypePresent` /
`IsTypeNotPresent` and `IsPropertyPresent` / `IsPropertyNotPresent` are evaluated at build time, as before. Type and
property names are looked up in the referenced runtime, so `IsTypePresent(Windows.UI.Xaml.Controls.Button)` holds in a
UWP build and `IsTypePresent(Microsoft.UI.Xaml.Window)` does not.

The emulated SDK is Windows SDK 10.0.26100 (`Microsoft.Windows.SDK.NET.Ref` 10.0.26100.87). Contracts present:

| Contract | Highest version |
|---|---|
| `Windows.Foundation.UniversalApiContract` | 19.0 |
| `Windows.Foundation.FoundationContract` | 4.0 |

Every other contract (phone, WWAN, Xbox, enterprise data, ...) is reported absent: the hardware or service behind it does
not exist where the layer runs. `IsApiContractPresent(C, N, M)` is true when `N.M` is not above the table entry. A
test (`The_contract_table_equals_the_SDK_metadata`) reads the `ContractVersion` attributes of the real SDK assembly and
fails when the table drifts from it. The table is `WinUIXamlCodeGenerator.UwpContracts`.

## `x:DeferLoadStrategy="Lazy"` and `x:Load`

`x:DeferLoadStrategy="Lazy"`, `x:Load="False"` and `x:Load="{x:Bind ...}"` defer the element, in WinUI and UWP mode
alike. The element needs an `x:Name` (build error otherwise). It is **not created at load**: a collapsed placeholder
with the same name keeps its slot (same property or index in the parent) and the named field stays `null`.

- `FindName(name)` on the page (or any ancestor) builds the element and its subtree, assigns the field (and the fields
  of named descendants), puts it in the slot of the placeholder and refreshes the `{x:Bind}` bindings. A visual state
  `Setter` target or a `Storyboard.TargetName` that names the element realizes it the same way.
- `x:Load="{x:Bind Path, Mode=OneWay}"` realizes when the value is true and unloads when it turns false; the default
  mode is OneTime, `TwoWay` is a build error. The binding is an entry of the page's compiled binding engine.
- `XamlMarkupHelper.UnloadObject(element)` puts the placeholder back and sets the field to `null`; `FindName` builds a
  new element afterwards. Unloading a non-deferred element removes it from its parent, as before.
- Bindings follow the element. The `{x:Bind}` entries created while the element is built belong to a scope of the page's
  binding engine: realizing applies only those entries (not the whole page, so OneTime bindings elsewhere are not
  evaluated again), and unloading releases them, so load/unload cycles do not grow the engine. Entries outside the
  element that read it (for example `{x:Bind Panel.Visibility}`) are not refreshed on realization; call
  `Bindings.Update()`. Real WinUI saves the value computed at the normal time and applies it on realization; this layer
  evaluates the element's entries when it is realized (documented difference, only visible for OneTime bindings
  whose source changed in between).
- `{Binding ElementName=...}` bindings (also outside the element) re-resolve when a deferred element is realized or
  unloaded.
- Unloading sets the field of the element and the fields of its named descendants (and of deferred elements realized
  inside it) to null, as the documentation says UnloadObject releases the references the generated code holds for
  `x:Name` and `x:Bind`.
- `UnloadObject` on a placeholder (an element that is not realized) does nothing; `FindName` still realizes it.
- `x:Load="True"` is a no-op; any other value, and any `x:DeferLoadStrategy` value but `Lazy`, is a build error.

The root element, an element inside an inline template and a non-`FrameworkElement` are not deferred: they are created
eagerly and the build logs a note. A deferred element must go where a `FrameworkElement` is accepted (the placeholder is a
`Border`). The runtime half is the hidden `GtkDeferredRuntime` / `GtkDeferredHandle` (the generated code's entry points,
exempt from conformance like `GtkTemplateRuntime`).

## Mismatched framework hints

| Build framework | Code-behind has | Result |
|---|---|---|
| unset (WPF) | `using Microsoft.UI.Xaml` | `GF003`: set `Gtk4Framework=WinUI` (or `Uwp` for WinUI 2) |
| unset (WPF) | `using Windows.UI.Xaml` | `GF004`: set `Gtk4Framework=Uwp` |
| `WinUI` | `using Windows.UI.Xaml` outside `#if` | `GF004`: set `Gtk4Framework=Uwp`. A using inside `#if` is shared code and is not reported |
| `Uwp` | any | not checked: UWP apps legitimately use `Microsoft.UI.Xaml.Controls` (WinUI 2) |

An explicit `Gtk4Framework=WPF` skips the check. The default `Page` / `ApplicationDefinition` items of
`Gtk4.MarkupCompiler.targets` are dormant while `UseUwp` is `true` (the first build of an SDK-style UWP project), as for
`UseWPF` and `UseWinUI`.

## Tests

`Gtk4.WinUI.MarkupCompiler.Tests`: `UwpMarkupTests` (generator output, conditional XAML, deferral, WinUI 2 resolution),
`UwpFrameworkDispatchTests` (the task and the hints). The generator runs against the WinUI contract stub mapped to
`Windows.UI.Xaml` (plus a small WinUI 2 stub), and the generated code is compiled with Roslyn both against that stub and
against the real `Microsoft.Windows.UI.Xaml.dll` / `Microsoft.Windows.SDK.NET.dll` of the SDK.
