"""A small photo studio: models stand on wet pebbles, seen through a real lens (for pictures only, nothing is exported)."""
import tflib
from tflib import *

def ground(hue="#3b3326", hue2="#6d5c42", moss="#4c6a2a"):
    """A bed of round pebbles as real geometry, with a mossy corner."""
    me = bpy.data.meshes.get("stage_ground")
    if me: return me
    rng = np.random.default_rng(4); ms = []
    n = 210; X, Y = np.meshgrid(np.linspace(-3, 3, n), np.linspace(-3, 3, n), indexing="ij"); Q = np.stack([X, Y, 0 * X], -1).reshape(-1, 3); H = (fbm(Q, 1.3, 5) - 0.5) * 0.16; r = np.hypot(X, Y).ravel(); H = H * sstep(0.35, 1.1, r); P = Q + H[:, None] * V(0, 0, 1) - V(0, 0, 0.012); T = grid_tris(n, n); N = normals(P, T); N = N * np.sign(N[:, 2:3]); C = [mix(full(hue, P), moss, sstep(0.48, 0.6, fbm(P, 2.2, 9)) * 0.9) * (0.7 + 0.6 * noise(P, 26, 3))[:, None]]; ms.append((P, T, N))
    for i in range(1500):
        x, y = rng.uniform(-2.2, 2.2, 2); s = 0.02 + 0.05 * rng.random() ** 2.5; h = (fbm(np.array([[x, y, 0.]]), 1.3, 5)[0] - 0.5) * 0.16 * float(sstep(0.35, 1.1, math.hypot(x, y))); m = sphere((0, 0, 0), (s * rng.uniform(0.8, 1.3), s, s * rng.uniform(0.45, 0.7)), 8, 11); m = xf(m, (x, y, h - 0.012 + s * 0.1), rot(rng.uniform(-14, 14), rng.uniform(-14, 14), rng.uniform(0, 360))); ms.append(m); c = lerp(hexc(hue), hexc(hue2) * 1.15, rng.random()) * rng.uniform(0.7, 1.25); c = lerp(c, hexc("#8f8a80"), 0.35 * rng.random()); C.append(np.tile(c, (len(m[0]), 1)) * (0.9 + 0.2 * noise(m[0], 60, i))[:, None])
    P, T, N = merge(ms); ob = make_obj("stage_ground", P, T, N, np.hstack([np.clip(np.vstack(C), 0, 1), np.ones((len(P), 1))]), kind="stage", srgb=True); me = ob.data; bs = me.materials[0].node_tree.nodes["Principled BSDF"]; bs.inputs["Roughness"].default_value = 0.32; me.use_fake_user = True; bpy.data.objects.remove(ob); return me

def beauty(items, file, cam=(0.9, 1.75, 0.95), aim=(0, 0, 0.1), lens=70, res=(1600, 1000), fstop=5.0, sun=3.2, bg="#9fb7b0", samples=48, floor=True, rough=0.38):
    """items = [(name, (x, y, z), yaw, scale)]."""
    sc = bpy.context.scene; col = bpy.data.collections.new("stage_shot"); sc.collection.children.link(col); vis = {}; tmp = []; copies = []
    for c in list(sc.collection.children):
        if c != col: vis[c.name] = c.hide_render; c.hide_render = True
    def put(o): col.objects.link(o); tmp.append(o); return o
    if floor: put(bpy.data.objects.new("g", ground()))
    for n, p, yaw, k in items:
        n, sk = (n.split(":") + [""])[:2]; src = bpy.data.objects[n]; me = src.data
        if sk: me = me.copy(); mt = me.materials[0].copy(); me.materials[0] = mt; copies.append((me, mt)); [setattr(x, "image", bpy.data.images[n + "_" + sk]) for x in mt.node_tree.nodes if x.type == "TEX_IMAGE"]
        o = put(bpy.data.objects.new("i", me)); o.matrix_world = Matrix.Translation(p) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Scale(k, 4)
        for mt in me.materials: mt.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = rough
    cd = bpy.data.cameras.new("c"); cd.lens = lens; cd.dof.use_dof = True; cd.dof.aperture_fstop = fstop; co = put(bpy.data.objects.new("c", cd)); co.location = cam; d = Vector(aim) - Vector(cam); co.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); cd.dof.focus_distance = d.length * 0.94
    L = []
    for typ, e, loc, size, colr in (("SUN", sun, (1.6, 1.2, 2.6), 0.06, "#fff2dc"), ("AREA", 26, (-1.8, 0.6, 1.5), 1.6, "#bcd8ff"), ("AREA", 34, (0.4, -2.0, 1.3), 1.2, "#ffe6bc")):
        l = bpy.data.lights.new("l", typ); l.energy = e; l.color = to_lin(hexc(colr)); setattr(l, "angle" if typ == "SUN" else "size", size); o = put(bpy.data.objects.new("l", l)); o.location = loc; o.rotation_euler = (Vector(aim) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); L.append(l)
    w = sc.world or bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (*to_lin(hexc(bg)), 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.55
    sc.camera = co; sc.view_settings.view_transform = 'Standard'; sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = res; sc.render.filepath = os.path.join(SHOTS, file); sc.eevee.taa_render_samples = samples; bpy.ops.render.render(write_still=True)
    for o in tmp: bpy.data.objects.remove(o)
    for me, mt in copies: bpy.data.meshes.remove(me); bpy.data.materials.remove(mt)
    bpy.data.cameras.remove(cd); [bpy.data.lights.remove(l) for l in L]; bpy.data.collections.remove(col)
    for c in sc.collection.children: c.hide_render = vis.get(c.name, False)
