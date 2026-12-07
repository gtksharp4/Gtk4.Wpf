#!/usr/bin/env bash
# Measures the UWP corpus (the samples/ submodules: Windows-universal-samples, Xaml-Controls-Gallery winui2 branch,
# Windows-appsample-customers-orders-database) against the Gtk4.Uwp package: per project convert, build, run, and the
# missing-API list. Writes <out>/results.json and, with MARKDOWN=1, docs/uwp/samples-coverage.{md,json}.
#
# Per project, in a fresh copy under $WORK (a short path):
#   1. copy the project (with the SharedContent harness and LICENSE of the corpus repository, which the projects find
#      through $(SharedContentDir)) and add the Gtk4.Uwp PackageReference plus a nuget.config of its own;
#   2. run the converter by hand (a classic UWP project cannot be evaluated by `dotnet build`, so the package's own
#      converter target never runs on it): --convert-project <csproj> --framework Uwp, exit 10 = rewritten;
#   3. build the converted project (-p:EnableWindowsTargeting=true): first error, error codes, GTK4UWP001 warnings,
#      the symbols the compiler says are missing;
#   4. run with GTK4_WINUI_SMOKE=1 under xvfb-run and a timeout and record the smoke line or the crash.
#
# NO FOCUS STEALING. The smoke mode makes the app print one `GTK4-WINUI-SMOKE title=... names=... texts=...` line once its
# first window is mapped and laid out, then exit. Run it on Linux under Xvfb (nothing appears on any desktop): use
# --docker on Windows or macOS (scripts/uwp/measure-corpus.ps1 does). Without a display there is no run, only the build.
#
# Needs: dotnet SDK 10, jq, libgtk-4-1 and xvfb-run for the run, the corpus submodules (git submodule update --init
# --checkout samples/Windows-universal-samples samples/Xaml-Controls-Gallery) and the packages in Packages/:
#   dotnet pack on Gtk4.Wpf.ProjectConverter, Gtk4.WindowsBase, Gtk4.WinUI.Foundation, Gtk4.MarkupCompiler,
#   Gtk4.Uwp.Xaml, Gtk4.PresentationFramework and Gtk4.Uwp (in this order; a multi-targeted project packs only from its
#   own outer build, hence the explicit list).
#
# Usage: scripts/uwp/measure-corpus.sh [--docker] [--list] [project-name ...]
#   Names are "WUS-<Sample>" (Windows-universal-samples), "XCG-<project>" (Xaml-Controls-Gallery) and "Contoso".
#   --list prints the discovered names. LIMIT=n measures the first n. MATCH=regex filters the names.
# Environment: WORK (default /tmp/uc), OUT (default $WORK/out), BUILD_TIMEOUT (900 s), RUN_TIMEOUT (60 s), KEEP_WORK=1,
#   MARKDOWN=1 (write docs/uwp/samples-coverage.md and .json from the results).
set -uo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

if [ "${1:-}" = "--docker" ]; then
  shift
  command -v cygpath >/dev/null 2>&1 && r="$(cygpath -w "$repo")" || r="$repo"
  host_out="${HOST_OUT:-${TMPDIR:-/tmp}/uwp-measure-out}"; mkdir -p "$host_out"
  command -v cygpath >/dev/null 2>&1 && host_out="$(cygpath -w "$host_out")"
  echo "Results will be in $host_out"
  MSYS_NO_PATHCONV=1 exec docker run --rm -v "$r:/repo:ro" -v "$host_out:/out" -e HOME=/tmp -e WORK=/tmp/uc \
    -e DOTNET_ROLL_FORWARD=Major -e REPO_SHA="$(git -C "$repo" rev-parse HEAD 2>/dev/null)" \
    -e LIMIT="${LIMIT:-}" -e MATCH="${MATCH:-}" -e BUILD_TIMEOUT="${BUILD_TIMEOUT:-900}" -e RUN_TIMEOUT="${RUN_TIMEOUT:-60}" \
    mcr.microsoft.com/dotnet/sdk:10.0-noble bash -c '
      set -e
      apt-get update -qq && apt-get install -y -qq --no-install-recommends jq libgtk-4-1 libgl1-mesa-dri libglx-mesa0 \
        xvfb xauth dbus-x11 fonts-dejavu-core rsync >/dev/null
      export OUT=/out
      exec bash /repo/scripts/uwp/measure-corpus.sh "$@"' _ "$@"
fi

work="${WORK:-/tmp/uc}"
out="${OUT:-$work/out}"
build_timeout="${BUILD_TIMEOUT:-900}"
run_timeout="${RUN_TIMEOUT:-60}"
feed="$repo/Packages"
vendored="$repo/build/gtksharp4-packages"
hostpkgs="${NUGET_PACKAGES:-$HOME/.nuget/packages}"
private="$work/.nuget-packages"
command -v jq >/dev/null || { echo "jq is required" >&2; exit 2; }
mkdir -p "$work" "$out"

# --- discovery: every classic UWP project of the corpus (TargetPlatformIdentifier UAP) -> "name|corpus|relative project path"
discover() {
  local s r
  if [ -d "$repo/samples/Windows-universal-samples/Samples" ]; then
    for p in "$repo"/samples/Windows-universal-samples/Samples/*/cs/*.csproj; do
      [ -f "$p" ] || continue
      grep -q "TargetPlatformIdentifier>UAP" "$p" || continue
      s="${p#"$repo"/samples/Windows-universal-samples/}"; echo "WUS-$(cut -d/ -f2 <<<"$s")|Windows-universal-samples|$s"
    done
  fi
  if [ -d "$repo/samples/Xaml-Controls-Gallery/WinUIGallery" ]; then
    for p in "$repo"/samples/Xaml-Controls-Gallery/WinUIGallery/*.csproj; do
      [ -f "$p" ] && echo "XCG-$(basename "$p" .csproj)|Xaml-Controls-Gallery|${p#"$repo"/samples/Xaml-Controls-Gallery/}"
    done
  fi
  if [ -d "$repo/samples/Windows-appsample-customers-orders-database/ContosoApp" ]; then
    for p in "$repo"/samples/Windows-appsample-customers-orders-database/ContosoApp/*/*.csproj; do
      [ -f "$p" ] && grep -q "TargetPlatformIdentifier>UAP" "$p" \
        && echo "Contoso|Windows-appsample-customers-orders-database|${p#"$repo"/samples/Windows-appsample-customers-orders-database/}"
    done
  fi
}
if [ "${1:-}" = "--list" ]; then discover | cut -d'|' -f1; exit 0; fi

# A snapshot of the feed: other builds in the repo (they pack on build) must not change packages mid-measurement.
rm -rf "$work/feed"; mkdir -p "$work/feed"; cp "$feed"/*.nupkg "$work/feed"/ 2>/dev/null; feed="$work/feed"
version="$(ls "$feed"/Gtk4.Uwp.[0-9]*.nupkg 2>/dev/null | sed -E 's#.*/Gtk4\.Uwp\.([0-9.]+)\.nupkg#\1#' | sort -V | tail -1)"
[ -n "$version" ] || { echo "No Gtk4.Uwp package in $feed (see the header of this script)." >&2; exit 2; }
converter="$(ls "$repo"/Gtk4.Wpf.ProjectConverter/bin*/Debug/net10.0/Gtk4.Wpf.ProjectConverter.dll 2>/dev/null | head -1)"
[ -n "$converter" ] || { echo "Build Gtk4.Wpf.ProjectConverter first." >&2; exit 2; }
echo "Gtk4.Uwp $version"
# The layer packages keep their version while the code changes: drop stale copies from the private cache.
rm -rf "$private"/gtk4.* 2>/dev/null || true

write_nuget() { # $1 path
  { echo '<?xml version="1.0" encoding="utf-8"?><configuration><packageSources><clear />'
    echo "<add key=\"Layer\" value=\"$feed\" /><add key=\"GtkSharp4Vendored\" value=\"$vendored\" />"
    [ -d "$hostpkgs" ] && echo "<add key=\"HostPackages\" value=\"$hostpkgs\" />"
    echo '<add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" /></packageSources>'
    echo '<packageSourceMapping><packageSource key="Layer"><package pattern="Gtk4.*" /></packageSource>'
    echo '<packageSource key="GtkSharp4Vendored"><package pattern="*Sharp4" /></packageSource>'
    [ -d "$hostpkgs" ] && echo '<packageSource key="HostPackages"><package pattern="*" /></packageSource>'
    echo '<packageSource key="nuget.org"><package pattern="*" /></packageSource></packageSourceMapping></configuration>'
  } > "$1"
}

# diagnostics LOG -> unique "severity|code|message|file" lines
diagnostics() {
  sed -nE 's#^(.*)\(([0-9]+),([0-9]+)\): (error|warning) ([A-Za-z]+[0-9]+): (.*)$#\4|\5|\6|\1#p; t; s#^(.*): (error|warning) ([A-Za-z]+[0-9]+): (.*)$#\2|\3|\4|\1#p; t; s#^(.*) : (error|warning) : (.*)$#\2|XAML|\3|\1#p' "$1" \
    | sed -E 's# \[[^]]*\]\|#|#; s# \[[^]]*\]$##' | sort -u
}

# missing LIST(severity|code|message|file) -> unique "CODE:symbol" lines
missing() {
  while IFS='|' read -r sev code msg file; do
    case "$code" in
      CS0246|CS0103|CS0012|GTK4UWP001) k="$(printf '%s' "$msg" | sed -nE "s/[^']*'([^']+)'.*/\1/p")" ;;
      CS0234) k="$(printf '%s' "$msg" | sed -nE "s/.*'([^']+)' does not exist in the namespace '([^']+)'.*/\2.\1/p")" ;;
      CS1061|CS0117) k="$(printf '%s' "$msg" | sed -nE "s/.*'([^']+)' does not contain a definition for '([^']+)'.*/\1.\2/p")" ;;
      CS0535|CS0534) k="$(printf '%s' "$msg" | sed -nE "s/.*does not implement (inherited abstract|interface) member '([^']+)'.*/\2/p")" ;;
      XAML)
        k="$(printf '%s' "$msg" | sed -nE "s/^The type '([^']+)' was not found.*/\1/p")"
        [ -z "$k" ] && k="$(printf '%s' "$msg" | sed -nE "s/.*property '([^']+)' was not found on '([^']+)'.*/\2.\1/p")"
        [ -z "$k" ] && k="$(printf '%s' "$msg" | sed -nE "s/.*'([^']+)' is not a property of '([^']+)'.*/\2.\1/p")" ;;
      *) k="" ;;
    esac
    [ -n "$k" ] && echo "$code:$k"
  done | sort -u
}

run_bounded() { # $1 timeout, $2 log, rest: command. Exit code of the command, 124 on timeout.
  local t="$1" log="$2"; shift 2
  timeout "$t" "$@" >"$log" 2>&1 </dev/null
}

measure() { # $1 index, $2 "name|corpus|project"
  local i="$1" name corpus project root logs csproj pdir
  IFS='|' read -r name corpus project <<<"$2"
  root="$work/$i"; logs="$out/$name"; mkdir -p "$logs"; rm -rf "$root"
  echo "== $name"
  local converted=false built=false ran=not-run first_error="" crash="" smoke="" notes=() conv_rc=0 b_rc=0
  local src="$repo/samples/$corpus"
  mkdir -p "$root"
  [ -f "$src/LICENSE" ] && cp "$src/LICENSE" "$root/"
  [ -d "$src/SharedContent" ] && { mkdir -p "$root/SharedContent"; rsync -a --exclude Templates "$src/SharedContent/" "$root/SharedContent/"; }
  case "$corpus" in
    Windows-universal-samples) sub="$(cut -d/ -f1-2 <<<"$project")" ;;            # Samples/<Name>
    Xaml-Controls-Gallery) sub="$(cut -d/ -f1 <<<"$project")" ;;                  # WinUIGallery
    *) sub="$(cut -d/ -f1 <<<"$project")" ;;                                      # ContosoApp
  esac
  find "$src" -maxdepth 1 -type f -exec cp {} "$root"/ \; 2>/dev/null
  mkdir -p "$root/$sub"; rsync -a --exclude bin --exclude obj --exclude .git "$src/$sub/" "$root/$sub/"
  csproj="$root/$project"; pdir="$(dirname "$csproj")"
  echo '{"sdk":{"version":"10.0.100","rollForward":"latestFeature"}}' > "$root/global.json"
  write_nuget "$root/layer.nuget.config"
  # 2. convert by hand
  dotnet "$converter" --convert-project "$csproj" --framework Uwp >"$logs/convert.log" 2>&1; conv_rc=$?
  if [ "$conv_rc" = 10 ] || [ "$conv_rc" = 0 ]; then converted=true; else first_error="converter exit $conv_rc: $(head -c 200 "$logs/convert.log" | tr '\n' ' ')"; fi
  if $converted; then
    sed -i "s#</Project>#  <ItemGroup>\n    <PackageReference Include=\"Gtk4.Uwp\" Version=\"$version\" />\n  </ItemGroup>\n</Project>#" "$csproj"
    # 3. build
    NUGET_PACKAGES="$private" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 run_bounded "$build_timeout" "$logs/build.log" \
      dotnet build "$csproj" -p:EnableWindowsTargeting=true -p:GeneratePackageOnBuild=false \
        "-p:RestoreConfigFile=$root/layer.nuget.config" -nodeReuse:false -p:UseSharedCompilation=false -v:q -nologo
    b_rc=$?
    [ "$b_rc" = 0 ] && built=true
    diagnostics "$logs/build.log" > "$logs/diagnostics.txt"
    first_error="$(grep '^error|' "$logs/diagnostics.txt" | head -1 | cut -d'|' -f2,3 | sed 's/|/: /')"
    [ -z "$first_error" ] && [ "$b_rc" != 0 ] && first_error="$([ "$b_rc" = 124 ] && echo 'build timed out' || echo "build exit $b_rc without a diagnostic")"
  fi
  # 4. run under Xvfb
  if $built; then
    rc="$(find "$pdir" -path '*/bin/*' -name '*.runtimeconfig.json' ! -path '*/ref/*' -printf '%T@ %p\n' 2>/dev/null | sort -rn | head -1 | cut -d' ' -f2-)"
    if [ -z "$rc" ]; then ran=no-output; crash="no runtimeconfig.json under bin"
    elif command -v xvfb-run >/dev/null 2>&1; then
      local odir dll; odir="$(dirname "$rc")"; dll="$(basename "$rc" .runtimeconfig.json).dll"
      rm -rf "/tmp/run-$i"; cp -r "$odir" "/tmp/run-$i"
      ( cd "/tmp/run-$i" && xvfb-run -a --server-args='-screen 0 1280x1024x24' env GDK_BACKEND=x11 NO_AT_BRIDGE=1 GTK4_WINUI_SMOKE=1 \
          timeout "$run_timeout" dotnet "$dll" ) >"$logs/run.log" 2>&1 </dev/null
      smoke="$(grep -m1 '^GTK4-WINUI-SMOKE title=' "$logs/run.log" || true)"
      if [ -n "$smoke" ]; then ran=smoke
      elif grep -q 'GTK4-WINUI-SMOKE timeout' "$logs/run.log"; then ran=no-window; crash="no window mapped within 20 s"
      else ran=crash; crash="$(grep -m1 -E 'Exception|Unhandled|rror' "$logs/run.log" | cut -c1-220)"; [ -z "$crash" ] && crash="$(tail -2 "$logs/run.log" | tr '\n' ' ' | cut -c1-220)"; fi
      rm -rf "/tmp/run-$i"
    else notes+=("not run: no xvfb-run (no focus-free display)"); fi
  fi
  # error counts, warnings and the missing list
  local counts miss warn
  counts="$(grep '^error|' "$logs/diagnostics.txt" 2>/dev/null | cut -d'|' -f2 | sort | uniq -c | awk '{printf "%s\t%s\n",$2,$1}' | jq -Rn '[inputs|split("\t")|{(.[0]):(.[1]|tonumber)}]|add // {}')"
  warn="$(grep -c '^warning|GTK4UWP001' "$logs/diagnostics.txt" 2>/dev/null || true)"
  miss="$(missing < <(grep -E '^(error|warning)\|' "$logs/diagnostics.txt" 2>/dev/null) | jq -R . | jq -s .)"
  jq -n --arg name "$name" --arg corpus "$corpus" --arg project "$project" --argjson converted "$converted" --argjson built "$built" \
    --arg ran "$ran" --arg fe "$first_error" --arg crash "$crash" --arg smoke "$smoke" --argjson counts "${counts:-{\}}" \
    --argjson miss "${miss:-[]}" --argjson warn "${warn:-0}" --argjson convrc "$conv_rc" --argjson brc "$b_rc" \
    --argjson notes "$(printf '%s\n' ${notes[@]+"${notes[@]}"} | jq -R . | jq -s 'map(select(length>0))')" \
    '{name:$name,corpus:$corpus,project:$project,converted:$converted,converterExit:$convrc,built:$built,buildExit:$brc,ran:$ran,
      firstError:(if $fe=="" then null else $fe end),errorCounts:$counts,unsupportedApiWarnings:$warn,
      smoke:(if $smoke=="" then null else $smoke end),crash:(if $crash=="" then null else $crash end),missing:$miss,notes:$notes}' \
    > "$logs/result.json"
  [ -z "${KEEP_WORK:-}" ] && rm -rf "$root"
}

# --- selection and run
mapfile -t all < <(discover)
selected=()
for entry in "${all[@]}"; do
  n="${entry%%|*}"
  if [ "$#" -gt 0 ]; then for a in "$@"; do [ "$a" = "$n" ] && selected+=("$entry"); done
  elif [ -n "${MATCH:-}" ]; then [[ "$n" =~ $MATCH ]] && selected+=("$entry")
  else selected+=("$entry"); fi
done
[ -n "${LIMIT:-}" ] && selected=("${selected[@]:0:$LIMIT}")
[ "${#selected[@]}" -gt 0 ] || { echo "No project selected (are the corpus submodules checked out?)." >&2; exit 2; }
i=0; for entry in "${selected[@]}"; do i=$((i+1)); measure "$i" "$entry"; done

# --- summary
jq -s --arg date "$(date +%F)" --arg sha "${REPO_SHA:-$(git -C "$repo" rev-parse HEAD 2>/dev/null)}" --arg version "$version" '
  def demand: [.[] as $r | $r.missing[] | {k:., n:$r.name}] | group_by(.k) | map({symbol:.[0].k, projects:length, names:map(.n)}) | sort_by(-.projects, .symbol);
  { schema:"gtk4uwp-corpus-measurement/1", date:$date, sha:$sha, packageVersion:$version, projects:length,
    converted:(map(select(.converted))|length), built:(map(select(.built))|length), ran:(map(select(.ran=="smoke"))|length),
    topMissing:(demand|.[0:60]), results:. }' "$out"/*/result.json > "$out/results.json"
echo "converted $(jq .converted "$out/results.json")/$(jq .projects "$out/results.json"), built $(jq .built "$out/results.json"), ran $(jq .ran "$out/results.json"). Results: $out/results.json"

# --- the coverage document
if [ -n "${MARKDOWN:-}" ]; then
  md="$repo/docs/uwp/samples-coverage.md"; [ -w "$(dirname "$md")" ] || md="$out/samples-coverage.md"
  jq -r '
    "# UWP corpus coverage\n\n"
    + "Generated by scripts/uwp/measure-corpus.sh (do not edit by hand). " + (.date) + ", Gtk4.Uwp " + .packageVersion
    + ", sources " + .sha[0:8] + ".\n\n"
    + "Per project: converted by the Gtk4.Uwp converter, built against the layer, run headless (GTK4_WINUI_SMOKE=1, Xvfb).\n\n"
    + "| Measured | Converted | Built | Ran (window mapped) |\n|---|---|---|---|\n| " + (.projects|tostring) + " | " + (.converted|tostring)
    + " | " + (.built|tostring) + " | " + (.ran|tostring) + " |\n\n## Most frequent missing symbols\n\n| Symbol | Projects |\n|---|---|\n"
    + ([.topMissing[0:40][] | "| `" + .symbol + "` | " + (.projects|tostring) + " |"] | join("\n"))
    + "\n\n## Projects\n\n| Project | Converted | Built | Run | First error |\n|---|---|---|---|---|\n"
    + ([.results[] | "| " + .name + " | " + (if .converted then "yes" else "no" end) + " | " + (if .built then "yes" else "no" end) + " | " + .ran
       + " | " + ((.firstError // "") | gsub("\\|"; "/") | .[0:140]) + " |"] | join("\n")) + "\n"' "$out/results.json" > "$md"
  cp "$out/results.json" "${md%.md}.json" 2>/dev/null || true
  echo "Wrote $md"
fi
