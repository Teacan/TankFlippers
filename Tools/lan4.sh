#!/bin/bash
# usage: Tools/lan4.sh  -> 4 instances on this PC: host + clients a (sponges), b (leaves and rejoins at the job),
# c (joins late, mid-job). Prints each log and checks that everyone's last dirt checksums match the host's.
source "$(dirname "$0")/env.sh"
[ -z "$TF_KEEP" ] && rm -f "$SHOT_DIR/"*.png
run() { timeout ${TF_TIMEOUT:-150} "$GAME_EXE" $PORT_ARG -screen-width 960 -screen-height 540 -screen-fullscreen 0 -tf_shotdir "$(winpath "$SHOT_DIR")" -logFile "$(winpath "$OUT_DIR/$1.log")" "${@:2}" > /dev/null 2>&1; }
run mp_host -tf_test mp4host & H=$!
run mp_a -tf_test mp4client -tf_role a & A=$!
run mp_b -tf_test mp4client -tf_role b & B=$!
run mp_c -tf_test mp4client -tf_role c & C=$!
wait $H; wait $A; wait $B; wait $C
for f in mp_host mp_a mp_b mp_c; do
  echo "--- $f"; grep -E "\[TFTest\]|Exception|error" "$OUT_DIR/$f.log" | grep -v -E "memorysetup| sums " | head -20
done
final=$(grep -h "FINAL sums" "$OUT_DIR/mp_host.log" | sed 's/.*FINAL sums //')
echo "--- host final: $final"
for r in a b c; do
  last=$(grep -h "\] $r sums " "$OUT_DIR/mp_$r.log" | tail -1 | sed "s/.*$r sums //")
  if [ -n "$final" ] && [ "$last" == "$final" ]; then echo "$r: MATCH"; else echo "$r: MISMATCH ($last)"; fi
done
