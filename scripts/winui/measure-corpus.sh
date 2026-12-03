#!/usr/bin/env bash
# Linux counterpart of scripts/winui/measure-corpus.ps1: converts, builds and smoke-runs the WinUI corpus
# (tools/WinUICensus/corpus.json) against the Gtk4.WinUI package and writes <out>/results.json (same shape as the
# PowerShell script: converted, built, ran, firstError, errorCounts, missing).
#
# Needs: dotnet SDK 10, jq, the native GTK 4 runtime (libgtk-4-1), xvfb-run, the Gtk4.WinUI packages in Packages/
# (build them on any OS, see the header of measure-corpus.ps1) and the corpus submodules under samples/.
# The smoke run happens under Xvfb: nothing appears on a desktop and no focus is taken.
# On a machine without those, run it in the SDK image: scripts/winui/measure-corpus.sh --docker [names...]
#
# Usage: scripts/winui/measure-corpus.sh [--docker] [project-name ...]
# Environment: WORK (default /tmp/wc), OUT (default $WORK/out), BUILD_TIMEOUT (900 s), RUN_TIMEOUT (60 s), KEEP_WORK=1.
set -uo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

if [ "${1:-}" = "--docker" ]; then
  shift
  command -v cygpath >/dev/null 2>&1 && { r="$(cygpath -w "$repo")"; } || r="$repo"
  host_out="${HOST_OUT:-${TMPDIR:-/tmp}/winui-measure-out}"; mkdir -p "$host_out"
  command -v cygpath >/dev/null 2>&1 && host_out="$(cygpath -w "$host_out")"
  echo "Results will be in $host_out"
  tpl_args=()
  [ -n "${TEMPLATES_DIR:-}" ] && tpl_args=(-v "$TEMPLATES_DIR:/templates:ro" -e TEMPLATES_DIR=/templates)
  MSYS_NO_PATHCONV=1 exec docker run --rm -v "$r:/repo:ro" -v "$host_out:/out" -e HOME=/tmp -e WORK=/tmp/wc \
    -e REPO_SHA="$(git -C "$repo" rev-parse HEAD 2>/dev/null)" ${tpl_args[@]+"${tpl_args[@]}"} \
    mcr.microsoft.com/dotnet/sdk:10.0-noble bash -c '
      set -e
      apt-get update -qq && apt-get install -y -qq --no-install-recommends jq libgtk-4-1 libgl1-mesa-dri libglx-mesa0 \
        xvfb dbus-x11 fonts-dejavu-core rsync >/dev/null
      export OUT=/out
      exec bash /repo/scripts/winui/measure-corpus.sh "$@"' _ "$@"
fi

work="${WORK:-/tmp/wc}"
out="${OUT:-$work/out}"
build_timeout="${BUILD_TIMEOUT:-900}"
run_timeout="${RUN_TIMEOUT:-60}"
feed="$repo/Packages"
vendored="$repo/build/gtksharp4-packages"
hostpkgs="${NUGET_PACKAGES:-$HOME/.nuget/packages}"
private="$work/.nuget-packages"
manifest="$repo/tools/WinUICensus/corpus.json"
command -v jq >/dev/null || { echo "jq is required" >&2; exit 2; }
mkdir -p "$work" "$out"

# A snapshot of the feed: other builds in the repo (they pack on build) must not change packages mid-measurement.
rm -rf "$work/feed"; mkdir -p "$work/feed"; cp "$feed"/*.nupkg "$work/feed"/ 2>/dev/null; feed="$work/feed"
version="$(ls "$feed"/Gtk4.WinUI.[0-9]*.nupkg 2>/dev/null | sed -E 's#.*/Gtk4\.WinUI\.([0-9.]+)\.nupkg#\1#' | sort -V | tail -1)"
[ -n "$version" ] || { echo "No Gtk4.WinUI package in $feed (see measure-corpus.ps1 -Pack)." >&2; exit 2; }
echo "Gtk4.WinUI $version"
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
      CS0246|CS0103|CS0012|GTK4WINUI001) k="$(printf '%s' "$msg" | sed -nE "s/[^']*'([^']+)'.*/\1/p")" ;;
      CS0234) k="$(printf '%s' "$msg" | sed -nE "s/.*'([^']+)' does not exist in the namespace '([^']+)'.*/\2.\1/p")" ;;
      CS1061|CS0117) k="$(printf '%s' "$msg" | sed -nE "s/.*'([^']+)' does not contain a definition for '([^']+)'.*/\1.\2/p")" ;;
      CS0535|CS0534) k="$(printf '%s' "$msg" | sed -nE "s/.*does not implement (inherited abstract|interface) member '([^']+)'.*/\2/p")" ;;
      XAML)
        k="$(printf '%s' "$msg" | sed -nE "s/^The type '([^']+)' was not found.*/\1/p")"
        [ -z "$k" ] && k="$(printf '%s' "$msg" | sed -nE "s/.*property '([^']+)' of '([^']+)' is read-only.*/\2.\1 (read-only)/p")"
        [ -z "$k" ] && k="$(printf '%s' "$msg" | sed -nE "s/.*property '([^']+)' was not found on '([^']+)'.*/\2.\1/p")"
        [ -z "$k" ] && k="$(printf '%s' "$msg" | sed -nE "s/.*'([^']+)' is not a property of '([^']+)'.*/\2.\1/p")" ;;
      *) k="" ;;
    esac
    [ -n "$k" ] && echo "$code:$k"
  done | sort -u
}

measure() { # $1 index, $2 entry json
  local i="$1" e="$2" name project source dir root logs csproj pdir
  name="$(jq -r .name <<<"$e")"; project="$(jq -r .project <<<"$e")"; source="$(jq -r .source <<<"$e")"
  dir="$(jq -r .dir <<<"$e")"; root="$work/$i"; logs="$out/$name"
  mkdir -p "$logs"; rm -rf "$root"
  echo "== $name"
  local converted=false built=false ran=not-run first_error="" crash="" smoke="" notes="[]" b1=0 b2=0
  if [[ "$source" == "dotnet new"* ]]; then
    # The WinUI templates only instantiate on Windows. Generate them there (scripts/winui/measure-corpus.ps1 -KeepWork
    # leaves them as <work>/<n>) and point TEMPLATES_DIR at a folder holding Tpl_winui, Tpl_winui_navview, ...
    local short="${name#template-}"; local tpl="Tpl_${short//-/_}"
    if [ -n "${TEMPLATES_DIR:-}" ] && [ -d "$TEMPLATES_DIR/$tpl" ]; then mkdir -p "$root"; cp -r "$TEMPLATES_DIR/$tpl/." "$root/"
    else dotnet new "$short" -n "$tpl" -o "$root" -tfm net10.0 --packaging Unpackaged --no-update-check >/dev/null 2>&1; fi
    if [ ! -f "$root/$project" ]; then
      echo "   skipped: the template cannot be generated on this OS (set TEMPLATES_DIR)"
      jq -n --arg name "$name" --arg project "$project" '{name:$name,project:$project,converted:false,built:false,ran:"not-run",
        firstError:"template not generated: dotnet new runs only on Windows (TEMPLATES_DIR)",errorCounts:{},smoke:null,crash:null,
        missing:[],notes:["not measured on this OS"]}' > "$logs/result.json"
      return
    fi
  else
    local src="$repo/samples/${dir#corpus/}"
    mkdir -p "$root"; find "$src" -maxdepth 1 -type f -exec cp {} "$root"/ \;
    if [ "$name" = WinUI-Gallery ]; then sub=.; else sub="$(cut -d/ -f1-2 <<<"$project")"; fi
    mkdir -p "$root/$sub"
    [ "$sub" = . ] || find "$src/${sub%%/*}" -maxdepth 1 -type f -exec cp {} "$root/${sub%%/*}"/ \;
    rsync -a --exclude bin --exclude obj --exclude .git "$src/$sub/" "$root/$sub/"
  fi
  echo '{"sdk":{"version":"10.0.100","rollForward":"latestFeature"}}' > "$root/global.json"
  write_nuget "$root/layer.nuget.config"
  csproj="$root/$project"; pdir="$(dirname "$csproj")"
  # Central package management needs a PackageVersion; otherwise a plain versioned reference.
  if grep -rqs 'ManagePackageVersionsCentrally>[[:space:]]*true' --include=Directory.Packages.props "$root"; then
    item="<PackageVersion Include=\"Gtk4.WinUI\" Version=\"$version\" /><PackageReference Include=\"Gtk4.WinUI\" />"
  else item="<PackageReference Include=\"Gtk4.WinUI\" Version=\"$version\" />"; fi
  sed -i "s#</Project>#  <ItemGroup>$item</ItemGroup>\n</Project>#" "$csproj"
  mapfile -t bargs < <(jq -r '.buildArgs[] | select(startswith("-p:RestoreAdditionalProjectSources")|not)' <<<"$e")
  local common=(build "$csproj" "${bargs[@]}" -p:EnableWindowsTargeting=true -p:GeneratePackageOnBuild=false
    "-p:RestoreConfigFile=$root/layer.nuget.config" -nodeReuse:false -p:UseSharedCompilation=false -v:q -nologo)
  export NUGET_PACKAGES="$private" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
  unset GTK4_WINUI_SMOKE

  timeout "$build_timeout" dotnet "${common[@]}" > "$logs/build1.log" 2>&1; b1=$?
  if grep -q "Gtk4.WinUI converted '" "$logs/build1.log"; then converted=true
  elif ! grep -qE 'UseWinUI|WindowsAppSDK' "$csproj"; then converted=true; notes='["converted without the re-run message"]'
  else notes='["first build did not convert the project"]'
    first_error="$(diagnostics "$logs/build1.log" | grep '^error|' | head -1 | cut -d'|' -f2-3 | sed 's#|#: #')"; fi

  local errcounts='{}' missingj='[]' warnj='[]'
  if [ "$converted" = true ]; then
    timeout "$build_timeout" dotnet "${common[@]}" > "$logs/build2.log" 2>&1; b2=$?
    diagnostics "$logs/build2.log" > "$logs/diagnostics.txt"
    [ "$b2" -eq 0 ] && built=true
    first_error="$(grep '^error|' "$logs/diagnostics.txt" | head -1 | cut -d'|' -f2-3 | sed 's#|#: #')"
    [ -z "$first_error" ] && [ "$b2" -ne 0 ] && first_error="build exit $b2 without a diagnostic"
    errcounts="$(grep '^error|' "$logs/diagnostics.txt" | cut -d'|' -f2 | sort | uniq -c | jq -Rn '[inputs|capture("^ *(?<n>[0-9]+) (?<c>.+)$")]|map({(.c):(.n|tonumber)})|add // {}')"
    grep -E '^(error|warning)\|' "$logs/diagnostics.txt" | { grep -E '^error\||\|GTK4WINUI001\|' || true; } | missing > "$logs/missing.txt"
    missingj="$(jq -Rn '[inputs]' < "$logs/missing.txt")"
    warnj="$(grep '|GTK4WINUI001|' "$logs/diagnostics.txt" | cut -d'|' -f3 | jq -Rn '[inputs]')"
  fi
  if [ "$built" = true ]; then
    rc="$(find "$root" -name '*.runtimeconfig.json' -path '*/bin/*' -printf '%T@ %p\n' | sort -rn | head -1 | cut -d' ' -f2-)"
    if [ -z "$rc" ]; then ran=no-output; crash="no runtimeconfig.json under bin"
    else
      local od dll; od="$(dirname "$rc")"; dll="$(basename "$rc" .runtimeconfig.json).dll"
      ( cd "$od" && xvfb-run -a --server-args="-screen 0 1280x1024x24" env GDK_BACKEND=x11 NO_AT_BRIDGE=1 GTK4_WINUI_SMOKE=1 \
          timeout "$run_timeout" dotnet "$dll"; echo "smoke-exit=$?" ) > "$logs/run.log" 2>&1
      smoke="$(grep -m1 '^GTK4-WINUI-SMOKE title=' "$logs/run.log" || true)"
      if [ -n "$smoke" ]; then ran=smoke
      elif grep -q 'GTK4-WINUI-SMOKE timeout' "$logs/run.log"; then ran=no-window; crash="no window mapped within 20 s"
      else ran=crash; crash="$(grep -m1 -E 'Exception|Unhandled|rror|annot' "$logs/run.log" | cut -c1-300)"
        [ -z "$crash" ] && crash="$(tail -3 "$logs/run.log" | tr '\n' '|' | cut -c1-300)"; fi
    fi
  fi
  jq -n --arg name "$name" --arg project "$project" --argjson converted "$converted" --argjson built "$built" \
    --arg ran "$ran" --arg fe "$first_error" --arg smoke "$smoke" --arg crash "$crash" --argjson ec "$errcounts" \
    --argjson missing "$missingj" --argjson warn "$warnj" --argjson notes "$notes" --argjson b1 "$b1" --argjson b2 "$b2" \
    '{name:$name,project:$project,converted:$converted,built:$built,ran:$ran,firstError:(if $fe=="" then null else $fe end),
      errorCounts:$ec,smoke:(if $smoke=="" then null else $smoke end),crash:(if $crash=="" then null else $crash end),
      missing:$missing,notes:$notes,build1Exit:$b1,build2Exit:$b2,unsupportedApiWarnings:$warn}' > "$logs/result.json"
  [ "${KEEP_WORK:-0}" = 1 ] || rm -rf "$root"
}

i=0
while IFS= read -r e; do
  i=$((i + 1)); n="$(jq -r .name <<<"$e")"
  if [ $# -gt 0 ]; then case " $* " in *" $n "*) ;; *) continue ;; esac; fi
  measure "$i" "$e"
done < <(jq -c '.projects[]' "$manifest")

jq -s --arg ver "$version" --arg sha "${REPO_SHA:-$(git -C "$repo" rev-parse HEAD 2>/dev/null || echo unknown)}" '
  (map(.missing[] as $m | {m:$m, n:.name}) | group_by(.m) | map({symbol:.[0].m, projects:length, names:map(.n)})
    | sort_by(-.projects) | .[:60]) as $top
  | {schema:"gtk4winui-corpus-measurement/1", date:(now|strftime("%Y-%m-%d")), mainSha:$sha, packageVersion:$ver,
     runMode:"Xvfb", projects:length, converted:(map(select(.converted))|length), built:(map(select(.built))|length),
     ran:(map(select(.ran=="smoke"))|length), topMissing:$top, results:.}' "$out"/*/result.json > "$out/results.json"
jq -r '"converted \(.converted)/\(.projects), built \(.built), ran \(.ran)"' "$out/results.json"
