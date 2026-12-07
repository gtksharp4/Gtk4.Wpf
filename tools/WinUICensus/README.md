# WinUICensus

Phase 0 of the WinUI-on-GTK plan: measures which parts of the Windows App SDK (WinUI 3) API real apps use, so the
`Gtk4.WinUI` surface is ranked by evidence. Output: `docs/winui/census.json` and `docs/winui/census.md`.
Not part of `Gtk4.Wpf.sln`; unsigned; builds with the repo's `TreatWarningsAsErrors`.

## What it does

* **C# usage.** For every corpus project it builds the project with `dotnet build -bl`, reads the last `Csc`
  invocation from the binary log (`MSBuild.StructuredLogger`), parses those compiler arguments with Roslyn and
  rebuilds the same `CSharpCompilation` (the sources include the WinUI XAML compiler's generated `.g.cs`). Every
  simple name and `new` expression is bound, and each symbol whose assembly is `Microsoft.WinUI`,
  `Microsoft.InteractiveExperiences.Projection`, `Microsoft.Windows.SDK.NET`, a `Microsoft.Windows.*.Projection`
  or `WinRT.Runtime` is counted by type and by member, per project, split into hand-written and generated code.
* **XAML usage.** Every `*.xaml` file (outside `obj`/`bin`) is scanned for element types, properties, attached
  properties, events, markup extensions, `x:` directives and `ThemeResource` keys. Names are resolved against the
  Windows App SDK 2.7.0 metadata through `MetadataLoadContext` with the same fixed namespace order the Gtk4 markup
  compiler uses. Theme keys are classified `framework` (defined in `Microsoft.WinUI/Themes/generic.xaml`), `app`
  (an `x:Key` in the project's own XAML) or `unresolved`.
* **Out-of-scope namespaces.** `Windows.*` namespaces outside the phase-1 contract, with use counts.

## Run

```powershell
# 1. Check out the corpus at the pinned revisions (see corpus.json), generate the templates, then:
dotnet build tools/WinUICensus -c Release
dotnet tools/WinUICensus/bin/Release/net10.0/WinUICensus.dll `
    --manifest tools/WinUICensus/corpus.json --corpus-root <root> --logs <root>\logs --out docs/winui --build
```

`<root>` contains `corpus\WinUI-Gallery`, `corpus\WindowsAppSDK-Samples` and `templates\Tpl_*` (the `dir` fields of
`corpus.json`). Without `--build` the tool reads existing binlogs (`<logs>\<name>.binlog`, and the build exit code
from `<name>.exit.txt`); `--only NAME` restricts the run; `--nuget-root DIR` (default `NUGET_PACKAGES` or `~/.nuget/packages`) and
`--sdk-dirs A;B` (metadata directories, default located from the manifest's SDK version) override where metadata is read. `docs/winui/phase0.md` has the exact checkout, template
and build commands that produced the committed census.

Practical notes, all learned on the pinned corpus:

* Keep `<root>` path short (`subst W: <dir>`): the XAML compiler fails on paths over 260 characters.
* Put a `global.json` that pins a 10.0.x SDK in `<root>\corpus`; without it the newest preview SDK is picked.
* The Windows SDK platform each project targets must be installed (Gallery needs 22621, overridden to 26100).

## Limits

* Roslyn source generators are not run (CsWin32, `System.Text.Json`, CommunityToolkit.Mvvm). Code they would
  generate is absent, so some projects report compile errors (`CS0103`, `CS0246`, `CS0534`); the semantic model
  still binds everything else, and the report lists the error ids per project.
* Projects are compiled against the SDK version they pin (Gallery 2.6.6-experimental, the samples 2.3 to 2.4),
  the XAML is resolved against 2.7.0; the report lists types missing from the 2.7.0 metadata.
* Members are counted by name (overloads share a row). `var` is not counted as a use of the type.

## Tests

`tools/WinUICensus.Tests` (xUnit v3): symbol counting, hand-written/generated split, XAML resolution including
attached properties and theme-key classification, compiler-argument loading and the report. A tiny fake
`Microsoft.WinUI` is compiled in memory, so the tests need no SDK package.

```powershell
dotnet test tools/WinUICensus.Tests
```

See also: the generated [census.md](../../docs/winui/census.md), [phase0.md](../../docs/winui/phase0.md) (exact corpus
commands), [unsupported-apis.md](../../docs/winui/unsupported-apis.md) and
[support-matrix.md](../../docs/winui/support-matrix.md) (both read `census.json`), the plan
[winui3-on-gtk4.md](../../docs/plans/winui3-on-gtk4.md) and the [documentation index](../../docs/ReadMe.md).

## UWP mode

`--framework Uwp` measures UWP (`Windows.UI.Xaml`) apps for the UWP-on-GTK plan (`docs/plans/uwp-on-gtk4.md`, results in
`docs/uwp/`). Classic UWP projects are not built: the tool reads each `*.csproj` with `TargetPlatformIdentifier=UAP`
(explicit `Compile` and `Page` items, imported `.projitems`, defines, dependencies from `PackageReference`, `Reference`,
`packages.config` and `project.json`) and compiles the C# with Roslyn against `Microsoft.Windows.UI.Xaml.dll`,
`Microsoft.Windows.SDK.NET.dll`, `WinRT.Runtime.dll` and the WinUI 2 `Microsoft.UI.Xaml.Projection.dll`. A generated partial
class per `x:Class` stands in for the XAML compiler (`InitializeComponent`, one field per `x:Name`).
Project properties are expanded (`$(SharedContentDir)`, `GetDirectoryNameOfFileAbove`) so shared harness files bind; a file
outside a project's directory is counted once, under `<source>/(shared files)`. The run stops with exit code 2 when the UWP
or the Windows App SDK metadata is missing.

```powershell
# the corpus is the samples/ submodules; check them out first (git submodule update --init --checkout samples/<name>)
dotnet build tools/WinUICensus -c Release
dotnet tools/WinUICensus/bin/Release/net10.0/WinUICensus.dll --framework Uwp --manifest tools/WinUICensus/corpus-uwp.json `
    --corpus-root samples --out docs/uwp --keep-list docs/uwp/winui2-keep-list.txt
```

`corpus-uwp.json` pins the SDK projection (`sdkVersion`), WinUI 2 (`winUi2Version`, package `Microsoft.UI.Xaml` in the NuGet
cache) and WinUI 3 (`winUi3Version`, for the same-name map from `Windows.UI.Xaml*` to `Microsoft.UI.Xaml*`); an entry with
`discover` stands for every project below its directory. The report adds the corpus table, the same-name map, the Windows.*
namespaces outside the planned surface and the third-party binary families. `CENSUS_SHOW_ERRORS=1` prints sample compiler
errors per project. `--keep-list` writes the public types of `Microsoft.UI.Xaml.winmd`.
