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
GAME() { local t=$1; shift; timeout "$t" nice -n 19 "$GAME_EXE" $([ -z "$TF_WINDOW" ] && echo -batchmode) $PORT_ARG "$@"; }
