#!/bin/bash
# usage: Tools/shrinklan.sh  -> the host zaps the client with the shrink ray, carries them to a tank and drops them in; the client
# pulls the snails / chips the crust and climbs out. Prints SHRINKLAN (host) and SHRINKJOIN (client) OK / FAIL.
source "$(dirname "$0")/env.sh"
[ -z "$TF_KEEP" ] && rm -f "$SHOT_DIR/"*.png
timeout ${TF_TIMEOUT:-150} "$GAME_EXE" $PORT_ARG -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -tf_shotdir "$(winpath "$SHOT_DIR")" -logFile "$(winpath "$OUT_DIR/host.log")" -tf_test shrinkhost > /dev/null 2>&1 &
H=$!
timeout ${TF_TIMEOUT:-150} "$GAME_EXE" $PORT_ARG -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -tf_shotdir "$(winpath "$SHOT_DIR")" -logFile "$(winpath "$OUT_DIR/join.log")" -tf_test shrinkjoin -tf_char 2 > /dev/null 2>&1 &
J=$!
wait $H; echo "host exit $?"
wait $J; echo "join exit $?"
echo "--- host"; grep -E "\[TFTest\]|Exception|error" "$OUT_DIR/host.log" | grep -v memorysetup | head -20
echo "--- join"; grep -E "\[TFTest\]|Exception|error" "$OUT_DIR/join.log" | grep -v memorysetup | head -20
