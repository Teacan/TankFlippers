#!/bin/bash
# local.sh <picture.png> <per row> "<views>" "<(w,h)>" module.fn ...    like go.sh, but without the MCP server: one headless Blender that builds
# the models, exports them, takes the picture and quits. BLEND=terrarium.blend adds them to that file as well (then run save + scrub, see README).
cd "$(dirname "$0")/../.."; S=$1; PER=$2; VW=$3; RES=$4; shift 4; L=""; for w in "$@"; do L="$L\"$w\","; done; E=""; for e in $EXTRA; do E="$E\"$e\","; done
mkdir -p Tools/out/blender/user Tools/out/blender/shots; f=Tools/out/blender/local_$$.py
printf 'TF_TOOLS=r"%s"\nCLEAR=False\nWHAT=[%s]\nSHOT="%s"\nRES=%s\nPER=%s\nVIEWS=%s\nEXTRA=[%s]\n' "$(cygpath -w "$PWD/Tools/blender")" "$L" "$S" "$RES" "$PER" "$VW" "$E" > $f
cat Tools/blender/run.py >> $f; echo 'print("RESULT", result)' >> $f
[ -n "$BLEND" ] && { echo >> $f; cat Tools/blender/save.py >> $f; echo 'print("SAVED", result)' >> $f; }
export BLENDER_USER_RESOURCES="$(cygpath -w "$PWD/Tools/out/blender/user")"
nice -n 10 "${BLENDER_EXE:-/e/SteamLibrary/steamapps/common/Blender/blender.exe}" --background ${BLEND:+Tools/blender/$BLEND} --python $f 2>&1 | grep -E "RESULT|SAVED|COUNT|Error|error" ; rm -f $f
