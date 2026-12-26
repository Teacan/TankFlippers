#!/bin/bash
# Shared settings for the Tools/ scripts. Override any of these with environment variables.
TOOLS_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(cd "$TOOLS_DIR/.." && pwd)"
# Unity 6000.7.0f1 editor. Default = the original dev machine; set UNITY_EXE on other machines.
UNITY_EXE="${UNITY_EXE:-/e/Unity_Projekte/hub/6000.7.0f1/Editor/Unity.exe}"
OUT_DIR="${TF_OUT:-$TOOLS_DIR/out}"
SHOT_DIR="$OUT_DIR/shots"
# TF_BUILD_DIR = where build.sh writes and the test scripts run the game (default Build/). Use e.g. Build/Test to test
# while someone is playing the Build/ copy. TF_PORT = game port for the test instances (default 47770).
BUILD_DIR="${TF_BUILD_DIR:-$PROJECT_DIR/Build}"
GAME_EXE="$BUILD_DIR/TankFlippers.exe"
# tests run on their own port so they never join a game someone has open on this PC (TF_PORT=47770 for the real one)
PORT_ARG="-tf_port ${TF_PORT:-47790}"
mkdir -p "$OUT_DIR" "$SHOT_DIR"
# Windows-style path for Unity arguments (Git Bash /e/... -> E:/...)
winpath() { if command -v cygpath >/dev/null 2>&1; then cygpath -m "$1"; else echo "$1"; fi; }
# Tests run WITHOUT a window (the game draws its pictures into a texture), silent, at 30 fps and at the lowest priority, so
# someone can go on using the PC. TF_WINDOW=1 = a real window (the pad test and anything with a real mouse needs one).
#   GAME <timeout in seconds> <arguments...>
# Somebody is playing a game on this PC: no test and no build then (TF_ANYWAY=1 = do it all the same).
playing() { [ -z "$TF_ANYWAY" ] && [ "$(powershell -NoProfile -Command "$(cat "$TOOLS_DIR/playing.ps1")" 2>/dev/null | tr -d '\r')" = yes ]; }
GAME() { local t=$1; shift; quiet; timeout "$t" nice -n 19 "${QUIET[@]}" "$GAME_EXE" $([ -z "$TF_WINDOW" ] && echo -batchmode) $PORT_ARG "$@"; }
# Even without a window Unity comes to the front when it starts and lets go of the mouse when it quits, and whoever is playing drops out of their
# game. So the game and the editor run on a desktop of their own (quiet.cs, compiled once into out/quiet.exe): "${QUIET[@]}" before the program.
quiet() {
  QUIET=(); [ -n "$TF_WINDOW" ] && return
  local q="$TOOLS_DIR/out/quiet.exe" csc="/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
  if [ ! -f "$q" ] || [ "$TOOLS_DIR/quiet.cs" -nt "$q" ]; then
    mkdir -p "$TOOLS_DIR/out"; "$csc" -nologo -optimize "-out:$(cygpath -w "$q")" "$(cygpath -w "$TOOLS_DIR/quiet.cs")" >&2
  fi
  if [ -f "$q" ]; then QUIET=("$q"); else echo "no quiet.exe: this run may take the mouse" >&2; fi
}
