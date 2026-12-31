#!/usr/bin/env bash
# Every check this repository has, side by side, with no window and no sound. CI runs this same file.
#   tools/check.sh            everything (under a minute on an Apple Silicon Mac; the Godot check is the slow third)
#   tools/check.sh lint       formatting, workflows, scripts, Python and data files: a few seconds, no build
#   tools/check.sh test       build, then every test
#   tools/check.sh parts      a third of the tests: every body part and wheel on every car
#   tools/check.sh looks      a third: every option must visibly change the car
#   tools/check.sh rest       a third: all other tests, whatever they are
#   tools/check.sh screens    build, then draw every screen at four window shapes and check each one
# Logs land in artifacts/checks and pictures in artifacts/screens.
set -uo pipefail

cd "$(dirname "$0")/.." || exit
export PATH="$HOME/Library/Application Support/dotnetup/dotnet:$PATH"
export SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy RACER_MUTE=1 DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 PYTHONDONTWRITEBYTECODE=1
if [ -z "${GITHUB_ACTIONS:-}" ] && [ -z "$(git config --get core.hooksPath 2>/dev/null || true)" ]; then
  echo "note: pre-commit hook not active; enable once with: git config core.hooksPath .githooks"
fi

logs=artifacts/checks screens=artifacts/screens
mode="${1:-all}"
case "$mode" in godot) exec tools/check_godot.sh ;; all|lint|test|parts|looks|rest|screens) ;; *) sed -n '2,10p' "$0"; exit 2 ;; esac
rm -rf "$logs"; mkdir -p "$logs"
names=(); failed=()
[ -z "${GITHUB_STEP_SUMMARY:-}" ] || printf '| check | result | time |\n| --- | --- | ---: |\n' >>"$GITHUB_STEP_SUMMARY"

# start NAME COMMAND...: run a check in the background
start() {
  local name=$1; shift; names+=("$name")
  ( s=$SECONDS; "$@" >"$logs/$name.log" 2>&1; echo "$? $((SECONDS - s))" >"$logs/$name.status" ) &
}

# finish: wait for the checks started since the last call and report each one, on the GitHub run page too
finish() {
  wait
  local name code took
  for name in ${names[@]+"${names[@]}"}; do
    read -r code took <"$logs/$name.status" || { code=1; took=0; }
    [ -z "${GITHUB_STEP_SUMMARY:-}" ] || echo "| $name | $([ "$code" = 0 ] && echo ok || echo **failed**) | ${took} s |" >>"$GITHUB_STEP_SUMMARY"
    if [ "$code" = 0 ]; then printf '  ok    %-16s %3ss\n' "$name" "$took"; continue; fi
    failed+=("$name"); printf '  FAIL  %-16s %3ss  %s\n' "$name" "$took" "$logs/$name.log"
    [ -z "${GITHUB_ACTIONS:-}" ] || echo "::error title=$name::$(grep -m1 -E '\[FAIL\]|error|Error|Exception|SC[0-9]{4}|over' "$logs/$name.log" || echo "This check failed.")"
    tail -n 40 "$logs/$name.log" | sed 's/^/        /'
  done
  names=()
}

suite() { # suite NAME PROJECT [FILTER]
  start "$1" dotnet test "csharp/tests/$2/bin/Release/net10.0/$2.dll" ${3:+--filter "$3"} \
    --blame-hang-timeout 3min --results-directory "$logs/$1" --logger "trx;LogFileName=$1.trx" \
    -- RunConfiguration.TreatNoTestsAsError=true
}

draw() {
  local shape scene cores; cores=$(getconf _NPROCESSORS_ONLN)
  for shape in "laptop --size 1440x900" "small-pad --size 800x520 --pad" "wide-pad --size 1920x800 --pad" "tall --size 900x1200"; do
    # One run can draw every scene. Only a machine with cores to spare gains from a run for each.
    if [ "$cores" -lt 8 ]; then echo "$screens/$shape --dpr 1"; continue; fi
    for scene in race menus garage bench dealer freeroam; do echo "$screens/$shape --dpr 1 --scene $scene"; done
  done | xargs -P "$cores" -L 1 dotnet csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll --shots
}

py() { uv run --quiet --no-project --with-requirements tools/requirements.txt "$@"; }
workflows() { py actionlint && py zizmor --quiet .github; }

if [ "$mode" = all ] || [ "$mode" = lint ]; then
  command -v uv >/dev/null || { echo "Install uv first: https://docs.astral.sh/uv"; exit 1; }
  py true || exit # fetch the tools once, before the checks share them
  start format dotnet format whitespace csharp --folder --verify-no-changes
  start line-limit python3 tests/line_limit_check.py
  start python-tests py python -m unittest discover -s tests
  start python-lint py ruff check tools tests
  start shell-lint py shellcheck tools/check.sh tools/package_macos.sh tools/try_macos.sh tools/godot.sh tools/run.sh tools/check_godot.sh tools/export_godot.sh .githooks/pre-commit
  start workflow-lint workflows
  start car-names python3 tools/sanitize_car_names.py --check
  start car-fit py tools/car_fit.py --check
fi

if [ "$mode" != lint ]; then
  case "$mode" in # no more than the mode needs, and the code analyzers only where everything is built
    screens) target=(csharp/src/Racer.Game -p:RunAnalyzers=false) ;;
    parts|looks) target=(csharp/tests/Racer.Game.Tests -p:RunAnalyzers=false) ;;
    *) target=(csharp/Racer.sln) ;;
  esac
  start build dotnet build "${target[@]}" -c Release -warnaserror \
    -warnnotaserror:NU1900,NU1901,NU1902,NU1903,NU1904 # a new security notice should not stop unrelated work
  finish
  [ ${#failed[@]} = 0 ] || { echo "Stopped: ${failed[*]}"; exit 1; }
fi

# The game has one renderer per process, so tests within a suite take turns and long suites run side by side. `parts` and `looks` use every core themselves.
case "$mode" in all|test|parts) suite parts Racer.Game.Tests "FullyQualifiedName~EveryShapeOption|FullyQualifiedName~EveryGeometryOption" ;; esac
case "$mode" in all|test|looks) suite looks Racer.Game.Tests "FullyQualifiedName~EveryOptionVisibly" ;; esac
case "$mode" in all|test|rest)
  suite menus Racer.Game.Tests "FullyQualifiedName~MenuFlowTests"
  suite bench Racer.Game.Tests "FullyQualifiedName~WorkbenchTests"
  suite game Racer.Game.Tests "FullyQualifiedName!~EveryShapeOption&FullyQualifiedName!~EveryGeometryOption&FullyQualifiedName!~EveryOptionVisibly&FullyQualifiedName!~MenuFlowTests&FullyQualifiedName!~WorkbenchTests"
  suite core Racer.Tests; suite audio Racer.Audio.Tests ;;
esac

[ "$mode" != all ] || finish

if [ "$mode" = all ] || [ "$mode" = screens ]; then
  rm -rf "$screens"
  if [ "$mode" = all ]; then start godot tools/check_godot.sh; fi
  start screens draw
  start city dotnet csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll --world "$screens/city" --size 960x540 --frames 12 # a random car, named in the log
fi
finish
[ ${#failed[@]} = 0 ] || { echo "Failed: ${failed[*]}"; exit 1; }
echo "All checks passed in ${SECONDS}s"
