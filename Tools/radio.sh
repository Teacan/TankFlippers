#!/bin/bash
# usage: Tools/radio.sh  -> the whole radio test (-tf_test radio) in seven parts, one after the other, about six minutes:
# every song is played and measured, rotation and knobs, day / night / alarm music, pictures, two players on one radio.
# Each part writes its log and pictures to its own folder below Tools/out/radio. This one plays its music aloud (it measures it).
source "$(dirname "$0")/env.sh"
R="$OUT_DIR/radio"; rm -rf "$R"; P=${TF_PORT:-47890}
part() { # name port args...
  local n=$1 p=$2; shift 2; mkdir -p "$R/$n"
  PORT_ARG="-tf_port $p" GAME ${TF_TIMEOUT:-150} -tf_sound 1 -screen-width ${W:-960} -screen-height ${H:-540} -screen-fullscreen 0 -tf_shotdir "$(winpath "$R/$n")" -logFile "$(winpath "$R/$n.log")" "$@" > /dev/null 2>&1
  echo "$n exit $?" >> "$R/exits.txt"
}
mkdir -p "$R"
part songs1 $P -tf_test radio -tf_what songs -tf_from 0 -tf_to 4
part songs2 $((P+1)) -tf_test radio -tf_what songs -tf_from 5 -tf_to 9
part songs3 $((P+6)) -tf_test radio -tf_what songs -tf_from 10 -tf_to 15
part knobs $((P+2)) -tf_test radio -tf_what knobs
part places $((P+3)) -tf_test radio -tf_what places
W=${TF_W:-1920} H=${TF_H:-1080} part pics $((P+4)) -tf_test radio -tf_what pics
part host $((P+5)) -tf_test radiohost & part guest $((P+5)) -tf_test radiojoin &
wait
cat "$R/exits.txt"
for n in songs1 songs2 songs3 knobs places pics; do echo "--- $n"; grep -E "\[TFTest\]|Exception|error" "$R/$n.log" | grep -v memorysetup | sed 's/\[TFTest\] //' | head -30; done
echo "--- two players"
python - "$(winpath "$R/host.log")" "$(winpath "$R/guest.log")" <<'P'
import sys, re
def read(p):
    d = {}
    for l in open(p, encoding='utf-8', errors='replace'):
        m = re.search(r'\] AT (\d+) (\d+) st(\d) pos (\S+) sound (\S+)', l)
        if m: d[int(m[1])] = (m[2], m[3], float(m[4]), m[5])
    return d
a, b = read(sys.argv[1]), read(sys.argv[2]); both = sorted(set(a) & set(b)); bad = 0
for t in both:
    h, g = a[t], b[t]; same = h[:2] == g[:2]; d = float(g[3]) - float(h[3]) if same and '-' not in (g[3], h[3]) else None
    ok = same and (d is None or abs(d) < .25); bad += not ok
    print(t, 'host song %s station %s %7.2f s | guest song %s station %s %7.2f s | sound apart %s %s' % (*h[:3], *g[:3], '%+.3f s' % d if d is not None else '-', '' if ok else 'WRONG'))
print('RADIO SYNC OK' if len(both) >= 5 and bad <= 1 else 'RADIO SYNC FAIL (%d common marks, %d wrong)' % (len(both), bad))
P
