<#
.SYNOPSIS
  Measures the WinUI corpus (tools/WinUICensus/corpus.json: 20 projects, 19 of which the census compiled) against the
  Gtk4.WinUI layer: convert, build, run, and the missing-API list. Output: <Out>\results.json plus per-project logs.

.DESCRIPTION
  Per project, in a fresh copy under -Work (a SHORT path: the Windows App SDK XAML compiler fails above 260 characters):
    1. copy the project (corpus submodule under samples/, or a `dotnet new` template) with its repo-root files;
    2. add the Gtk4.WinUI PackageReference (from the repo Packages feed) and a nuget.config of its own;
    3. build 1 (the unconverted project: the package's converter rewrites the csproj and stops with exit 10);
    4. build 2 (the converted project): first error, error codes, GTK4WINUI001 warnings, missing symbols;
    5. run with GTK4_WINUI_SMOKE=1 under a timeout and record the smoke line or the crash.

  The package cache is private (NUGET_PACKAGES under -Work), so the layer packages (their version stays the same
  while the code changes) never shadow, or get shadowed by, the developer's global cache. The developer's cache is
  added as a read-only feed for third-party packages only (the Windows App SDK is large); Gtk4.* and GtkSharp4 come from
  the repo feed and the vendored feed only (package source mapping).

  NO FOCUS STEALING. GTK4_WINUI_SMOKE=1 makes the app, once its first window is mapped and laid out, print one
  `GTK4-WINUI-SMOKE title=... names=... texts=...` line and exit (exit 3 and `GTK4-WINUI-SMOKE timeout` after 20 s).
  On Windows the GDK backend cannot be headless: a local run maps a real window on the desktop for about a second.
  So the default -RunMode Docker runs the Windows-built output under Xvfb inside a Linux container (GDK_BACKEND=x11,
  nothing appears on the desktop). -RunMode Local maps real windows; -RunMode None skips the run.
  GTK4_WINUI_SMOKE_SNAPSHOT=<png> additionally saves the window as an image, rendered offscreen by GTK.

  Build the packages first (a multi-targeted project packs only from its own outer build, hence one by one; the converter first, because the package's tools/ glob is evaluated before the build; PresentationFramework last, because building Gtk4.WinUI deletes its package):
    foreach ($p in 'Gtk4.Wpf.ProjectConverter','Gtk4.WindowsBase','Gtk4.WinUI.Foundation','Gtk4.WinUI.Xaml',
                   'Gtk4.MarkupCompiler','Gtk4.WinUI','Gtk4.PresentationFramework') { dotnet build $p -c Release }
  (-Pack does exactly this.) Needs the submodules: git submodule update --init --checkout samples/WinUI-Gallery samples/WindowsAppSDK-Samples
  (git config core.longpaths true on Windows). The Linux counterpart is scripts/winui/measure-corpus.sh.

.EXAMPLE
  pwsh scripts/winui/measure-corpus.ps1 -Only template-winui,WASDK-Samples-FocusVisualsSample
#>
[CmdletBinding()]
param(
	[string[]]$Only = @(),
	[string]$Work = 'C:\wc',
	[string]$Out = '',
	[ValidateSet('Docker', 'Local', 'None')][string]$RunMode = 'Docker',
	[int]$BuildTimeoutSec = 900,
	[int]$RunTimeoutSec = 60,
	[string]$Feed = "",
	[switch]$Pack,
	[switch]$KeepWork
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $Out) { $Out = Join-Path $Work 'out' }
$feed = if ($Feed) { $Feed } else { Join-Path $repo "Packages" }
$vendored = Join-Path $repo 'build\gtksharp4-packages'
$manifest = Get-Content (Join-Path $repo 'tools\WinUICensus\corpus.json') -Raw | ConvertFrom-Json
$hostPackages = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
$privatePackages = Join-Path $Work '.nuget-packages'
New-Item -ItemType Directory -Force $Work, $Out | Out-Null

if ($Pack) {
	foreach ($p in 'Gtk4.Wpf.ProjectConverter','Gtk4.WindowsBase', 'Gtk4.WinUI.Foundation', 'Gtk4.WinUI.Xaml',
		'Gtk4.MarkupCompiler', 'Gtk4.WinUI', 'Gtk4.PresentationFramework') {
		Write-Host "== pack $p"
		& dotnet build (Join-Path $repo $p) -c Release -nodeReuse:false | Select-Object -Last 3
	}
}
# A snapshot of the feed: other builds in the repo (they pack on build) must not change packages mid-measurement.
$snapshot = Join-Path $Work 'feed'
Remove-Item $snapshot -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $snapshot | Out-Null
Copy-Item (Join-Path $feed '*.nupkg') $snapshot
$feed = $snapshot
$pkg = Get-ChildItem $feed -Filter 'Gtk4.WinUI.*.nupkg' | Where-Object { $_.Name -match '^Gtk4\.WinUI\.\d+\.\d+\.\d+\.\d+\.nupkg$' } |
	Sort-Object { [version]($_.Name -replace '^Gtk4\.WinUI\.|\.nupkg$', '') } | Select-Object -Last 1
if (-not $pkg) { throw "No Gtk4.WinUI package in $feed; run with -Pack." }
$version = $pkg.Name -replace '^Gtk4\.WinUI\.|\.nupkg$', ''
Write-Host "Gtk4.WinUI $version"
# The layer packages keep their version while the code changes: drop stale copies from the private cache.
Get-ChildItem $privatePackages -Directory -Filter 'gtk4.*' -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force

function Invoke-Bounded([string]$File, [string[]]$Arguments, [string]$Dir, [string]$Log, [int]$TimeoutSec, [hashtable]$Env = @{}) {
	# Returns the exit code, -1 on timeout. Output (stdout+stderr) goes to $Log. Standard input is closed, so nothing waits on it.
	$quoted = ($Arguments | ForEach-Object { if ($_ -match '[\s"]') { '"' + ($_ -replace '"', '\"') + '"' } else { $_ } }) -join ' '
	$psi = New-Object System.Diagnostics.ProcessStartInfo $File
	$psi.Arguments = $quoted; $psi.WorkingDirectory = $Dir; $psi.UseShellExecute = $false
	$psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true; $psi.RedirectStandardInput = $true
	foreach ($k in $Env.Keys) {
		if ($null -eq $Env[$k]) { [void]$psi.EnvironmentVariables.Remove($k) } else { $psi.EnvironmentVariables[$k] = [string]$Env[$k] }
	}
	Set-Content "$Log.cmd" "$File $quoted"
	$p = [System.Diagnostics.Process]::Start($psi)
	$p.StandardInput.Close()
	$so = $p.StandardOutput.ReadToEndAsync(); $se = $p.StandardError.ReadToEndAsync()
	$timedOut = -not $p.WaitForExit($TimeoutSec * 1000)
	if ($timedOut) { & taskkill /PID $p.Id /T /F | Out-Null; $code = -1 } else { $p.WaitForExit(); $code = $p.ExitCode }
	[void]$so.Wait(15000); [void]$se.Wait(15000)
	$text = ''
	if ($so.IsCompleted) { $text += $so.Result }
	if ($se.IsCompleted) { $text += $se.Result }
	if ($timedOut) { $text += "`n[timed out]`n" }
	Set-Content $Log $text -Encoding UTF8
	return $code
}

function Get-Diagnostics([string]$LogFile) {
	# Unique (code, message) diagnostics of an MSBuild log; MSBuild repeats every line per target framework and in its summary.
	$seen = @{}; $list = @()
	if (-not (Test-Path $LogFile)) { return $list }
	foreach ($line in Get-Content $LogFile) {
		if ($line -match '^(?<file>.*?)\((?<ln>\d+),(?<col>\d+)\): (?<sev>error|warning) (?<code>[A-Za-z]+\d+): (?<msg>.*?)(?: \[[^\]]+\])?$' `
			-or $line -match '^(?<file>.*?) ?: (?<sev>error|warning)(?: (?<code>[A-Za-z]+\d+))? ?: (?<msg>.*?)(?: \[[^\]]+\])?$') {
			# The markup compiler reports "file : error : message" without a code: it is listed as XAML.
			$code = if ($Matches.code) { $Matches.code } else { 'XAML' }
			$key = "$($Matches.sev)|$code|$($Matches.msg)|$($Matches.file)"
			if ($seen.ContainsKey($key)) { continue }
			$seen[$key] = 1
			$list += [pscustomobject]@{ severity = $Matches.sev; code = $code; message = $Matches.msg.Trim(); file = ($Matches.file -replace '^.*?[\\/]wc[\\/]\d+[\\/]', '') }
		}
	}
	return $list
}

function Get-MissingSymbols($Diagnostics) {
	# The symbol a compiler error says is missing, as one comparable key.
	$keys = New-Object System.Collections.Generic.HashSet[string]
	foreach ($d in $Diagnostics) {
		$m = $d.message; $k = $null
		switch -Regex ($d.code) {
			'^CS0246$' { if ($m -match "'([^']+)'") { $k = $Matches[1] } }
			'^CS0234$' { if ($m -match "'([^']+)' does not exist in the namespace '([^']+)'") { $k = "$($Matches[2]).$($Matches[1])" } }
			'^CS0103$' { if ($m -match "'([^']+)'") { $k = $Matches[1] } }
			'^CS(1061|0117)$' { if ($m -match "'([^']+)' does not contain a definition for '([^']+)'") { $k = "$($Matches[1]).$($Matches[2])" } }
			'^CS(0535|0534)$' { if ($m -match "does not implement (?:inherited abstract|interface) member '([^']+)'") { $k = $Matches[1] } }
			'^CS0115$' { if ($m -match "no suitable method found to override") { $k = ($m -replace ': no suitable.*', '') } }
			'^CS0012$' { if ($m -match "type '([^']+)'") { $k = $Matches[1] } }
			'^GTK4WINUI001$' { if ($m -match "'([^']+)'") { $k = $Matches[1] } }
			'^XAML$' {
				if ($m -match "The type '([^']+)' was not found") { $k = $Matches[1] }
				elseif ($m -match "property '([^']+)' of '([^']+)' is read-only") { $k = "$($Matches[2]).$($Matches[1]) (read-only)" }
				elseif ($m -match "property '([^']+)' was not found on '([^']+)'") { $k = "$($Matches[2]).$($Matches[1])" }
				elseif ($m -match "'([^']+)' is not a property of '([^']+)'") { $k = "$($Matches[2]).$($Matches[1])" }
			}
		}
		if ($k) { [void]$keys.Add("$($d.code):$k") }
	}
	return @($keys)
}

function Copy-Project($entry, [string]$Dest) {
	$project = $entry.project -replace '/', '\'
	if ($entry.source -like 'dotnet new*') {
		$short = $entry.name -replace '^template-', '' -replace '_', '-'
		$tplName = 'Tpl_' + ($short -replace '-', '_')
		& dotnet new $short -n $tplName -o $Dest -tfm net10.0 --packaging Unpackaged --no-update-check 2>&1 | Out-Null
		return $Dest
	}
	$srcRoot = Join-Path $repo ('samples\' + ($entry.dir -replace '^corpus/', ''))
	if (-not (Test-Path (Join-Path $srcRoot '.git')) -and -not (Test-Path (Join-Path $srcRoot $project))) {
		throw "Submodule not initialised: $srcRoot (git submodule update --init --checkout samples/...)"
	}
	New-Item -ItemType Directory -Force $Dest | Out-Null
	Get-ChildItem $srcRoot -File | Where-Object { $_.Name -ne '.git' } | Copy-Item -Destination $Dest
	if ($entry.name -eq 'WinUI-Gallery') { $sub = @('.') } else { $sub = @(($project -split '\\')[0..1] -join '\') }
	# Files of the ancestor folder (Directory.Packages.props, Directory.Build.props, nuget.config) govern the sample.
	if ($sub[0] -ne '.') {
		$anc = ($sub[0] -split '\\')[0]
		New-Item -ItemType Directory -Force (Join-Path $Dest $anc) | Out-Null
		Get-ChildItem (Join-Path $srcRoot $anc) -File | Copy-Item -Destination (Join-Path $Dest $anc)
	}
	foreach ($s in $sub) {
		$from = if ($s -eq '.') { $srcRoot } else { Join-Path $srcRoot $s }
		$to = if ($s -eq '.') { $Dest } else { Join-Path $Dest $s }
		& robocopy $from $to /E /XD bin obj .git /NFL /NDL /NJH /NJS /NP /MT:8 | Out-Null
	}
	return $Dest
}

function Write-Nuget([string]$Path) {
	$hostFeed = Test-Path $hostPackages
	$x = "<?xml version=`"1.0`" encoding=`"utf-8`"?>`n<configuration>`n  <packageSources>`n    <clear />`n" +
		"    <add key=`"Layer`" value=`"$feed`" />`n    <add key=`"GtkSharp4Vendored`" value=`"$vendored`" />`n" +
		$(if ($hostFeed) { "    <add key=`"HostPackages`" value=`"$hostPackages`" />`n" } else { '' }) +
		"    <add key=`"nuget.org`" value=`"https://api.nuget.org/v3/index.json`" protocolVersion=`"3`" />`n  </packageSources>`n" +
		"  <packageSourceMapping>`n    <packageSource key=`"Layer`"><package pattern=`"Gtk4.*`" /></packageSource>`n" +
		"    <packageSource key=`"GtkSharp4Vendored`"><package pattern=`"*Sharp4`" /></packageSource>`n" +
		$(if ($hostFeed) { "    <packageSource key=`"HostPackages`"><package pattern=`"*`" /></packageSource>`n" } else { '' }) +
		"    <packageSource key=`"nuget.org`"><package pattern=`"*`" /></packageSource>`n  </packageSourceMapping>`n</configuration>`n"
	Set-Content $Path $x -Encoding UTF8
}

function Add-LayerReference([string]$Csproj, [string]$Root) {
	$text = Get-Content $Csproj -Raw
	$cpm = (Get-ChildItem $Root -Recurse -Filter 'Directory.Packages.props' -ErrorAction SilentlyContinue |
		Select-Object -First 1 | ForEach-Object { (Get-Content $_.FullName -Raw) -match 'ManagePackageVersionsCentrally>\s*true' })
	$item = if ($cpm) { "<PackageVersion Include=`"Gtk4.WinUI`" Version=`"$version`" /><PackageReference Include=`"Gtk4.WinUI`" />" }
	else { "<PackageReference Include=`"Gtk4.WinUI`" Version=`"$version`" />" }
	$text = $text -replace '</Project>', "  <ItemGroup>`n    $item`n  </ItemGroup>`n</Project>"
	Set-Content $Csproj $text -Encoding UTF8
}

function Find-Output([string]$ProjectDir) {
	$rc = Get-ChildItem $ProjectDir -Recurse -Filter '*.runtimeconfig.json' -ErrorAction SilentlyContinue |
		Where-Object { $_.FullName -match '[\\/]bin[\\/]' -and $_.FullName -notmatch 'ref[\\/]' } |
		Sort-Object LastWriteTime -Descending | Select-Object -First 1
	return $rc
}

function Invoke-DockerRun([string]$OutDir, [string]$Dll, [string]$Log, [int]$TimeoutSec) {
	$image = 'gtk4winui-smoke'
	if (-not (& docker images -q $image)) {
		$df = Join-Path $Work 'smoke.Dockerfile'
		@'
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble
RUN apt-get update -qq && apt-get install -y -qq --no-install-recommends libgtk-4-1 libgl1-mesa-dri libglx-mesa0 xvfb dbus-x11 fonts-dejavu-core >/dev/null
'@ | Set-Content $df -Encoding ASCII
		& docker build -q -t $image -f $df $Work | Out-Null
	}
	$inner = 'cp -r /app /tmp/app && cd /tmp/app && xvfb-run -a --server-args=''-screen 0 1280x1024x24'' env GDK_BACKEND=x11 NO_AT_BRIDGE=1 GTK4_WINUI_SMOKE=1 timeout ' + $TimeoutSec + ' dotnet ''' + $Dll + '''; echo smoke-exit=$?'
	return Invoke-Bounded 'docker' @('run', '--rm', '--init', '-v', "${OutDir}:/app:ro", $image, 'bash', '-c', $inner) $Work $Log ($TimeoutSec + 120)
}

$entries = @($manifest.projects)
if ($Only.Count -gt 0) { $entries = @($entries | Where-Object { $Only -contains $_.name }) }
$results = @(); $i = 0
foreach ($entry in $manifest.projects) { $i++; if ($entries -notcontains $entry) { continue }
	$name = $entry.name
	$root = Join-Path $Work ('{0}' -f $i)
	$logs = Join-Path $Out $name
	New-Item -ItemType Directory -Force $logs | Out-Null
	if (Test-Path $root) { cmd /c rmdir /s /q "$root" }
	$r = [ordered]@{ name = $name; project = $entry.project; converted = $false; built = $false; ran = 'not-run'; firstError = $null;
		errorCounts = @{}; smoke = $null; crash = $null; missing = @(); notes = @() }
	Write-Host "== $name"
	try {
		$null = Copy-Project $entry $root
		Set-Content (Join-Path $root 'global.json') '{"sdk":{"version":"10.0.100","rollForward":"latestFeature"}}'
		Write-Nuget (Join-Path $root 'layer.nuget.config')
		$csproj = Join-Path $root ($entry.project -replace '/', '\')
		if ($entry.source -like 'dotnet new*') { $csproj = Join-Path $root $entry.project }
		$pdir = Split-Path $csproj
		Add-LayerReference $csproj $root
		$args0 = @($entry.buildArgs | Where-Object { $_ -notlike '-p:RestoreAdditionalProjectSources*' })
		$common = @('build', $csproj) + $args0 + @('-p:EnableWindowsTargeting=true', '-p:GeneratePackageOnBuild=false',
			"-p:RestoreConfigFile=$(Join-Path $root 'layer.nuget.config')", '-nodeReuse:false', '-p:UseSharedCompilation=false', '-v:q', '-nologo')
		$env0 = @{ NUGET_PACKAGES = $privatePackages; DOTNET_CLI_TELEMETRY_OPTOUT = '1'; DOTNET_NOLOGO = '1'; GTK4_WINUI_SMOKE = $null }

		$code1 = Invoke-Bounded 'dotnet' $common $root (Join-Path $logs 'build1.log') $BuildTimeoutSec $env0
		$first = Get-Content (Join-Path $logs 'build1.log') -Raw
		$r.converted = ($first -match "Gtk4\.WinUI converted '")
		$r['build1Exit'] = $code1
		if (-not $r.converted) {
			$d1 = Get-Diagnostics (Join-Path $logs 'build1.log') | Where-Object severity -eq 'error' | Select-Object -First 1
			if ((Get-Content $csproj -Raw) -match 'UseWinUI|WindowsAppSDK') { $r.notes += 'first build did not convert the project' }
			else { $r.converted = $true; $r.notes += 'the project file was converted without the re-run message' }
			if ($d1) { $r.firstError = "$($d1.code): $($d1.message)" }
		}
		if ($r.converted) {
			$code2 = Invoke-Bounded 'dotnet' $common $root (Join-Path $logs 'build2.log') $BuildTimeoutSec $env0
			$diag = @(Get-Diagnostics (Join-Path $logs 'build2.log'))
			$errs = @($diag | Where-Object severity -eq 'error')
			$r.built = ($code2 -eq 0)
			$r['build2Exit'] = $code2
			if ($errs.Count -gt 0) {
				$e = $errs[0]; $r.firstError = "$($e.code): $($e.message)" + $(if ($e.file) { " ($($e.file))" })
				$r.errorCounts = @{}; $errs | Group-Object code | ForEach-Object { $r.errorCounts[$_.Name] = $_.Count }
			}
			elseif ($code2 -ne 0) { $r.firstError = if ($code2 -eq -1) { 'build timed out' } else { "build exit $code2 without a diagnostic" } }
			$warn = @($diag | Where-Object { $_.code -eq 'GTK4WINUI001' })
			$r['unsupportedApiWarnings'] = @($warn | ForEach-Object { $_.message })
			$r.missing = @(Get-MissingSymbols ($errs + $warn))
		}
		if ($r.built) {
			$rc = Find-Output (Split-Path $csproj)
			if (-not $rc) { $rc = Find-Output $root }
			if (-not $rc) { $r.ran = 'no-output'; $r.crash = 'no runtimeconfig.json found under bin' }
			elseif ($RunMode -ne 'None') {
				$outDir = $rc.DirectoryName; $dll = ($rc.Name -replace '\.runtimeconfig\.json$', '.dll')
				$runLog = Join-Path $logs 'run.log'
				if ($RunMode -eq 'Docker') { $null = Invoke-DockerRun $outDir $dll $runLog $RunTimeoutSec }
				else {
					$null = Invoke-Bounded 'dotnet' @($dll) $outDir $runLog $RunTimeoutSec @{ GTK4_WINUI_SMOKE = '1' }
				}
				$txt = if (Test-Path $runLog) { Get-Content $runLog -Raw } else { '' }
				$line = ($txt -split "`r?`n" | Where-Object { $_ -like 'GTK4-WINUI-SMOKE title=*' } | Select-Object -First 1)
				if ($line) { $r.ran = 'smoke'; $r.smoke = $line }
				elseif ($txt -match 'GTK4-WINUI-SMOKE timeout') { $r.ran = 'no-window'; $r.crash = 'no window mapped within 20 s' }
				else {
					$r.ran = 'crash'
					$cl = ($txt -split "`r?`n" | Where-Object { $_ -match 'Exception|Unhandled|error|Error|cannot|Cannot' } | Select-Object -First 1)
					$r.crash = if ($cl) { $cl.Trim() } else { ($txt -split "`r?`n" | Select-Object -Last 3) -join ' | ' }
				}
			}
		}
	}
	catch { $r.notes += "script error: $($_.Exception.Message)" }
	$results += [pscustomobject]$r
	if (-not $KeepWork -and (Test-Path $root)) { cmd /c rmdir /s /q "$root" }
}

# API demand: how many projects each missing symbol blocks.
$demand = @{}
foreach ($r in $results) { foreach ($k in $r.missing) { if (-not $demand.ContainsKey($k)) { $demand[$k] = @() }; $demand[$k] += $r.name } }
$top = @($demand.GetEnumerator() | Sort-Object { -$_.Value.Count }, Name | Select-Object -First 60 |
	ForEach-Object { [ordered]@{ symbol = $_.Name; projects = $_.Value.Count; names = @($_.Value) } })
$summary = [ordered]@{
	schema = 'gtk4winui-corpus-measurement/1'
	date = (Get-Date -Format 'yyyy-MM-dd'); mainSha = (& git -C $repo rev-parse HEAD); packageVersion = $version
	runMode = $RunMode; projects = $results.Count
	converted = @($results | Where-Object converted).Count; built = @($results | Where-Object built).Count
	ran = @($results | Where-Object { $_.ran -eq 'smoke' }).Count
	topMissing = $top; results = $results
}
$summary | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $Out 'results.json') -Encoding UTF8
Write-Host ("converted {0}/{1}, built {2}, ran {3}. Results: {4}" -f $summary.converted, $summary.projects, $summary.built, $summary.ran, (Join-Path $Out 'results.json'))
