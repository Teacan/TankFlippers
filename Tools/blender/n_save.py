"""Everybody who isn't a player in one file to look at: people.blend. Row 1-3 the ones with a name, then the pieces of the passers-by.
<Blender> --background --python Tools/blender/n_save.py ; then scrub.py people.blend (it removes the folders of your PC)."""
import sys, os
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import tflib, n_cast, n_shops, n_people
import n_kit; n_kit.write = lambda *a: None   # only the file: the exports for the game stay as they are
b = tflib.bpy; tflib.clear(); y = 0.0; total = 0
def made(m, test): return [f for n, f in vars(m).items() if callable(f) and getattr(f, "__module__", "") == m.__name__ and test(n)]
SKIP = {"spring_at", "sandal", "slipper", "welly", "piece", "who"}
PRE = ("b_", "f_", "h_", "c_", "w_", "g_")
rows = [made(n_cast, lambda n: n not in SKIP), made(n_shops, lambda n: n not in SKIP)]
rows += [made(n_people, lambda n, k=k: n.startswith(k)) for k in PRE]
for r in rows:
    x = 0.0; high = 0.0
    for f in r:
        try: o = f()[0]
        except TypeError: continue   # a helper that wants arguments
        me = o.data; c = me.color_attributes.get("Col")
        if c:   # bytes instead of floats: a quarter of the size
            v = np.empty(len(c.data) * 4, np.float32); c.data.foreach_get("color", v); me.color_attributes.remove(c)
            c = me.color_attributes.new("Col", "BYTE_COLOR", "POINT"); c.data.foreach_set("color", v)
        o.location = (x, y, 0); x += 1.0; high = max(high, o.dimensions[2]); total += 1
        if x > 13: x = 0.0; y -= 1.4
    y -= 1.6
b.ops.outliner.orphans_purge(do_recursive=True)
b.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "people.blend"), compress=True); print("RESULT", total)
