#!/bin/bash
# usage: Tools/lan.sh  -> starts a LAN host (-tf_test host) and a client (-tf_test join) on this PC,
# both clean the same tank; compare the "sums" lines: identical = no dirt desync.
# TF_MODE=park Tools/lan.sh -> the same in the ocean park: lift, diving in, pole tools (-tf_test parkhost / parkjoin)
source "$(dirname "$0")/env.sh"
if playing; then echo "SKIPPED: somebody is playing on this PC"; exit 3; fi
[ -z "$TF_KEEP" ] && rm -f "$SHOT_DIR/"*.png
GAME ${TF_TIMEOUT:-110} -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -tf_shotdir "$(winpath "$SHOT_DIR")" -logFile "$(winpath "$OUT_DIR/host.log")" -tf_test ${TF_MODE}host > /dev/null 2>&1 &
H=$!
GAME ${TF_TIMEOUT:-110} -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -tf_shotdir "$(winpath "$SHOT_DIR")" -logFile "$(winpath "$OUT_DIR/join.log")" -tf_test ${TF_MODE}join -tf_char 2 > /dev/null 2>&1 &
J=$!
wait $H; echo "host exit $?"
wait $J; echo "join exit $?"
echo "--- host"; grep -E "\[TFTest\]|Exception|error" "$OUT_DIR/host.log" | grep -v memorysetup | head -20
echo "--- join"; grep -E "\[TFTest\]|Exception|error" "$OUT_DIR/join.log" | grep -v memorysetup | head -20
