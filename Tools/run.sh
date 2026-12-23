#!/bin/bash
# usage: Tools/run.sh -tf_test play|shop|title|showcase|fish [more -tf_ args]
# Runs the built game windowed at 1920x1080, writes screenshots to Tools/out/shots and greps the log.
# TF_TIMEOUT=seconds (default 90), TF_KEEP=1 keeps old screenshots, TF_W/TF_H = window size.
source "$(dirname "$0")/env.sh"
[ -z "$TF_KEEP" ] && rm -f "$SHOT_DIR/"*.png
timeout ${TF_TIMEOUT:-90} "$GAME_EXE" $PORT_ARG -screen-width ${TF_W:-1920} -screen-height ${TF_H:-1080} -screen-fullscreen 0 -tf_shotdir "$(winpath "$SHOT_DIR")" -logFile "$(winpath "$OUT_DIR/run.log")" "$@" > /dev/null 2>&1
echo "EXIT $?"
grep -E "\[TFTest\]|Exception|error" "$OUT_DIR/run.log" | grep -v memorysetup | head -${TF_LINES:-60}
ls "$SHOT_DIR"
