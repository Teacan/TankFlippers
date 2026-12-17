#!/bin/bash
# usage: Tools/hostquit.sh  -> a LAN host drives to a job and quits mid-job; the client must end up on the
# title screen with a message. Prints HOSTQUIT OK / FAIL from the client.
source "$(dirname "$0")/env.sh"
[ -z "$TF_KEEP" ] && rm -f "$SHOT_DIR/"*.png
timeout ${TF_TIMEOUT:-110} "$GAME_EXE" $PORT_ARG -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -tf_shotdir "$(winpath "$SHOT_DIR")" -logFile "$(winpath "$OUT_DIR/host.log")" -tf_test hostquit > /dev/null 2>&1 &
H=$!
timeout ${TF_TIMEOUT:-110} "$GAME_EXE" $PORT_ARG -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -tf_shotdir "$(winpath "$SHOT_DIR")" -logFile "$(winpath "$OUT_DIR/join.log")" -tf_test joinquit -tf_char 2 > /dev/null 2>&1 &
J=$!
wait $H; echo "host exit $?"
wait $J; echo "join exit $?"
echo "--- host"; grep -E "\[TFTest\]|Exception|error" "$OUT_DIR/host.log" | grep -v memorysetup | head -20
echo "--- join"; grep -E "\[TFTest\]|Exception|error" "$OUT_DIR/join.log" | grep -v memorysetup | head -20
