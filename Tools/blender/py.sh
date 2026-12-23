#!/bin/bash
# py.sh "<python>"   runs code in the headless Blender with the aquascape modules loaded (s_tex, s_leaf, s_kit, s_*): set `result` to print something
cd "$(dirname "$0")/../.."; mkdir -p Tools/out/blender; f=Tools/out/blender/py_$$.py
cat > $f <<'P'
import sys, importlib, glob, os, time, traceback
if TF_TOOLS not in sys.path: sys.path.insert(0, TF_TOOLS)
sys.dont_write_bytecode = True
import tflib, p_plants, p_decor, p_gear, p_tiles
L = ["s_tex", "s_leaf", "s_kit"]; L += sorted(os.path.basename(x)[:-3] for x in glob.glob(os.path.join(TF_TOOLS, "s_*.py")) if os.path.basename(x)[:-3] not in L)
for x in L:
    if not os.path.exists(os.path.join(TF_TOOLS, x + ".py")): continue
    m = os.path.getmtime(os.path.join(TF_TOOLS, x + ".py")); o = sys.modules.get(x)
    globals()[x] = importlib.import_module(x)
    if o is not None: importlib.reload(globals()[x])
result = None
P
printf '%s\n' "$1" >> $f; python Tools/blender/mcp.py run $f; r=$?; rm -f $f; exit $r
