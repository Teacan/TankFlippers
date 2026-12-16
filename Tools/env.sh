#!/bin/bash
# Shared settings for the Tools/ scripts. Override any of these with environment variables.
TOOLS_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(cd "$TOOLS_DIR/.." && pwd)"
# Unity 6000.7.0f1 editor. Default = the original dev machine; set UNITY_EXE on other machines.
UNITY_EXE="${UNITY_EXE:-/e/Unity_Projekte/hub/6000.7.0f1/Editor/Unity.exe}"
OUT_DIR="${TF_OUT:-$TOOLS_DIR/out}"
SHOT_DIR="$OUT_DIR/shots"
GAME_EXE="$PROJECT_DIR/Build/TankFlippers.exe"
mkdir -p "$OUT_DIR" "$SHOT_DIR"
# Windows-style path for Unity arguments (Git Bash /e/... -> E:/...)
winpath() { if command -v cygpath >/dev/null 2>&1; then cygpath -m "$1"; else echo "$1"; fi; }
