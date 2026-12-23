#!/bin/bash
# usage: Tools/build.sh [method]
#   default method TF.TFSetup.BuildWindows  -> Build/TankFlippers.exe (≈10 s when Library is warm)
#   TF.TFSetup.SetupProject                  -> compile + (re)create layers, renderer, net prefabs, scene
# Unity must NOT have the project open (batchmode locks it). Prints compile errors / [TFSetup] lines.
source "$(dirname "$0")/env.sh"
M=${1:-TF.TFSetup.BuildWindows}
TF_BUILD_DIR="$(winpath "$BUILD_DIR")" nice -n 19 "$UNITY_EXE" -batchmode -projectPath "$(winpath "$PROJECT_DIR")" -executeMethod $M -quit -logFile "$(winpath "$OUT_DIR/build.log")" > /dev/null 2>&1
echo "EXIT $?"
grep -E "error CS|\[TFSetup\]|Shader error|Exception" "$OUT_DIR/build.log" | grep -v " kb	" | sort | uniq | head -40
