#!/bin/bash
# go.sh <picture.png> <per row> "<views>" "<(w,h)>" module.fn ...    builds models, exports them to Resources/Terra and takes a picture of them
# (EXTRA="p_decor p_gear" for modules that are not loaded by default; the picture lands in Tools/out/blender/shots)
cd "$(dirname "$0")/../.."; S=$1; PER=$2; VW=$3; RES=$4; shift 4; L=""; for w in "$@"; do L="$L\"$w\","; done; E=""; for e in $EXTRA; do E="$E\"$e\","; done
f=Tools/out/blender/args_$$.py; printf 'CLEAR=False\nWHAT=[%s]\nSHOT="%s"\nRES=%s\nPER=%s\nVIEWS=%s\nEXTRA=[%s]\n' "$L" "$S" "$RES" "$PER" "$VW" "$E" > $f
python Tools/blender/mcp.py run $f Tools/blender/run.py; rm -f $f
