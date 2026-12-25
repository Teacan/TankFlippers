"""The cars, their extras and the shop's sign in one file to look at: cars.blend (wheels, extras and sign behind the bodies).
<Blender> --background --python Tools/blender/t_save.py ; then scrub.py cars.blend (it removes the folders of your PC).
Every body is made in a Blender of its own (four in one crash it) and collected here."""
import sys, os, subprocess, tempfile
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import tflib; b = tflib.bpy
PARTS = [["hatch"], ["sedan"], ["pickup"], ["van"], ["wheel", "wheel2", "taxi", "police", "cone", "boards", "luggage", "cargo", "sign", "nail", "neon"]]


def small(me):
    """Bytes instead of floats for the colours: a quarter of the size."""
    c = me.color_attributes.get("Col")
    if not c: return
    v = np.empty(len(c.data) * 4, np.float32); c.data.foreach_get("color", v); me.color_attributes.remove(c)
    me.color_attributes.new("Col", "BYTE_COLOR", "POINT").data.foreach_set("color", v)


if "--" in sys.argv:   # one part
    k, out = int(sys.argv[-2]), sys.argv[-1]
    tflib.write = lambda *a, **q: None   # only the file: the exports for the game stay as they are
    import t_cars; tflib.clear()
    for i, n in enumerate(PARTS[k]):
        o = getattr(t_cars, n)()[0]; small(o.data)
        o.location = (k * 3.2 - 4.8, 0, 0) if k < 4 else ((i % 6) * 1.8 - 4.8, -4.6 - (i // 6) * 2, 0)
    b.ops.wm.save_as_mainfile(filepath=out)
else:
    tflib.clear()
    with tempfile.TemporaryDirectory() as d:
        files = [os.path.join(d, "%d.blend" % k) for k in range(len(PARTS))]
        runs = [subprocess.Popen([b.app.binary_path, "--background", "--python", os.path.abspath(__file__), "--", str(k), f], stdout=subprocess.DEVNULL) for k, f in enumerate(files)]
        for r in runs: r.wait()
        for f in files:
            with b.data.libraries.load(f) as (src, dst): dst.objects = src.objects
            for o in dst.objects: b.context.scene.collection.objects.link(o)
        n = len(b.data.objects)
        for l in list(b.data.libraries): b.data.libraries.remove(l)
    b.ops.outliner.orphans_purge(do_recursive=True)
    b.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "cars.blend"), compress=True); print("RESULT", n)
