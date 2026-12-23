"""Three posters for the back glass: scenes built from the terrarium models and rendered (2:1, repeats sideways)."""
from p_tiles import *
W, H = 4.0, 2.0
def wrp(x): return np.mod(x + 0.5, 1) - 0.5

def emit(ob, k=1.0):
    """flat, unlit colours (sky, far hills in the haze)"""
    nt = ob.active_material.node_tree; e = nt.nodes.new("ShaderNodeEmission"); e.inputs[1].default_value = k; v = nt.nodes.new("ShaderNodeVertexColor"); v.layer_name = "Col"; nt.links.new(v.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], nt.nodes["Material Output"].inputs[0]); return ob
def sky(name, stops, extra=None):
    y, x = np.mgrid[0:257, 0:513]; X, Y = x / 512.0, y / 256.0; c = np.array([hexc(q[1]) for q in stops]); C = np.stack([np.interp(Y, [q[0] for q in stops], c[:, k]) for k in range(3)], -1)
    if extra: C = extra(X, Y, C)
    P = np.stack([X * W, 0 * X + 30.0, Y * H], -1).reshape(-1, 3); T = grid_tris(257, 513); return emit(make_obj(name, P, T, np.tile(V(0, -1.0, 0), (len(P), 1)), np.clip(C, 0, 1).reshape(-1, 3), kind="poster", srgb=True))
def ridge(name, y, f, c0, c1, lit=False, z0=-0.1, depth=0.6):
    """a repeating strip of land: outline f(x 0..1) -> height; colour c1 at the crest, c0 at the bottom"""
    n = 256; x = np.arange(n + 1) / n; t = f(np.mod(x, 1)); rows = np.linspace(0, 1, 14) if not lit else np.linspace(0, 1, 24); P = []; C = []; a, b = hexc(c0), hexc(c1)
    for r in rows: z = z0 + (t - z0) * (np.sin(r * math.pi / 2) if lit else r); P.append(np.stack([x * W, np.full(n + 1, y + (depth * r if lit else 0)), z], -1)); q = (z - z0) / max(1e-6, t.max() - z0); C.append(a + (b - a) * np.clip(q, 0, 1)[:, None])
    P = np.vstack(P); T = grid_tris(len(rows), n + 1); N = normals(P, T); T = T if N[:, 1].mean() < 0 else T[:, ::-1].copy(); N = N if N[:, 1].mean() < 0 else -N; ob = make_obj(name, P, T, N, np.vstack(C), kind="poster", srgb=True); return ob if lit else emit(ob)
def sinf(*w): return lambda x: sum(a * np.sin(6.283 * (k * x + p)) for a, k, p in w)
def flatcopy(src, name, col, mixk):
    o = bpy.data.objects[src]; co = np.array([v.co[:] for v in o.data.vertices]); me = o.data; T = np.array([p.vertices[:] for p in me.polygons]); a = np.empty(len(co) * 4, np.float32); me.color_attributes["Col"].data.foreach_get("color", a); c = a.reshape(-1, 4)[:, :3]; c = np.where(c < 0.0031308, c * 12.92, 1.055 * np.maximum(c, 0) ** (1 / 2.4) - 0.055); c = c + (hexc(col) - c) * mixk; return emit(make_obj(name, co, T, normals(co, T), c, kind="poster", srgb=True))
class Scene:
    def __init__(s, name): s.name = name; s.objs = []; s.col = bpy.data.collections.new("po_" + name); bpy.context.scene.collection.children.link(s.col)
    def put(s, src, x, y, z, size, yaw=0, tilt=0):
        """size = height in poster units; twice where it crosses the edge"""
        o = bpy.data.objects[src]; co = np.array([v.co[:] for v in o.data.vertices]); k = size / (co[:, 2].max() - co[:, 2].min()); r = np.abs(co).max() * k
        for dx in (-W, 0, W):
            if x + dx + r > 0 and x + dx - r < W: q = bpy.data.objects.new("po", o.data); s.col.objects.link(q); q.matrix_world = Matrix.Translation((x + dx, y, z)) @ Matrix.Rotation(math.radians(tilt), 4, 'Y') @ Matrix.Rotation(math.radians(yaw + 180), 4, 'Z') @ Matrix.Scale(k, 4); s.objs.append(q)
    def strip(s, ob):
        for dx in (-W, 0, W): q = bpy.data.objects.new("po", ob.data); s.col.objects.link(q); q.location = (dx, 0, 0); s.objs.append(q)
    def render(s, sun=3.0, suncol="#ffffff", rot_=(50, 10, -30), amb="#ffffff", ak=0.6):
        sc = bpy.context.scene; vis = {}
        for c in list(sc.collection.children):
            if c != s.col: vis[c.name] = c.hide_render; c.hide_render = True
        cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = W; cam.clip_end = 90; co = bpy.data.objects.new("c", cam); s.col.objects.link(co); co.location = (W / 2, -20, H / 2); co.rotation_euler = (math.pi / 2, 0, 0); sc.camera = co
        su = bpy.data.lights.new("l", 'SUN'); su.energy = sun; su.color = to_lin(hexc(suncol)); so = bpy.data.objects.new("l", su); s.col.objects.link(so); so.rotation_euler = [math.radians(a) for a in rot_]; w = sc.world or bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (*to_lin(hexc(amb)), 1); w.node_tree.nodes["Background"].inputs[1].default_value = ak
        f = os.path.join(OUT, s.name + ".png"); sc.view_settings.view_transform = 'Standard'; sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = 1024, 512; sc.render.image_settings.color_mode = 'RGB'; sc.render.filepath = f; sc.eevee.taa_render_samples = 24; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(f); a = np.empty(1024 * 512 * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); a = a.reshape(512, 1024, 4)[:, :, :3]; b = a.reshape(64, 8, 128, 8, 3).mean((1, 3)); write_tile(s.name, 1.0, 1.0, np.zeros((64, 128)), np.clip(b, 0, 1))
        for o in list(s.col.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(s.col); bpy.data.cameras.remove(cam); bpy.data.lights.remove(su)
        for c in sc.collection.children: c.hide_render = vis.get(c.name, False)

def saguaro():
    m = Model("PoSaguaro"); b = Body(); b.chain([(0, 0, 0), (0, 0, 0.9)], [0.085, 0.075], 0.02); b.curve([(0.0, 0, 0.36), (0.17, 0, 0.36), (0.22, 0, 0.44), (0.22, 0, 0.7)], [0.05, 0.055, 0.056, 0.05], 5, k=0.03); b.curve([(0.0, 0, 0.48), (-0.15, 0, 0.48), (-0.2, 0, 0.55), (-0.2, 0, 0.8)], [0.045, 0.05, 0.05, 0.045], 5, k=0.03); rib = lambda P: 0.006 * np.sin(np.arctan2(P[..., 1], P[..., 0] - np.where(P[..., 0] > 0.13, 0.22, np.where(P[..., 0] < -0.12, -0.2, 0))) * 10); b.noise = rib; m.body(b, lambda P, N, t: mix(lerp(full("#3f8a4a", P), full("#7cc468", P), sstep(-0.003, 0.005, -rib(P))), "#ffe08a", sstep(0.93, 0.965, P[:, 2]) * 0.9), 0.012, 9000, 1.0); [m.add(sphere((x, 0, z), 0.026, 7, 9), "#ff7aa8") for x, z in ((0, 0.985), (0.22, 0.757), (-0.2, 0.85))]; return prop(m, "poster")
def acacia():
    m = Model("PoAcacia"); b = Body(); b.curve([(0, 0, 0), (0.02, 0, 0.35), (-0.03, 0, 0.62)], [0.06, 0.042, 0.032], 6, k=0.03)
    for x, z in ((-0.42, 0.95), (-0.2, 1.02), (0.12, 1.04), (0.4, 0.93)): b.curve([(-0.02, 0, 0.55), (x * 0.45, 0, 0.78), (x, 0, z)], [0.03, 0.02, 0.012], 5, k=0.03)
    m.body(b, "#20202e", 0.013, 6000, 1.0); c = Body(); [c.ell((x, 0, z), (r, 0.2, 0.075), 0.05) for x, z, r in ((-0.42, 1.0, 0.26), (-0.14, 1.09, 0.32), (0.18, 1.1, 0.3), (0.45, 0.98, 0.24))]; c.noise = lambda P: (noise(P, 16, 3) - 0.5) * 0.05; m.body(c, lambda P, N, t: lerp(full("#1c2a30", P), full("#3c5a54", P), sstep(0.95, 1.18, P[:, 2])), 0.014, 9000, 1.0); return prop(m, "poster")
def giraffe():
    m = Model("PoGiraffe"); b = Body(); b.ell((0, 0, 0.62), (0.2, 0.1, 0.105), 0.04); b.chain([(0.14, 0, 0.66), (0.27, 0, 1.08)], [0.075, 0.035], 0.04); b.chain([(0.265, 0, 1.1), (0.37, 0, 1.06)], [0.042, 0.026], 0.03); [b.chain([(x, y, 0.6), (x + 0.008, y, 0.3), (x, y, 0.0)], [0.036, 0.02, 0.018], 0.03) for x in (-0.15, 0.13) for y in (-0.04, 0.05)]; b.chain([(-0.19, 0, 0.64), (-0.25, 0, 0.42)], [0.012, 0.016], 0.02); [b.chain([(0.262, y, 1.12), (0.257, y, 1.19)], [0.008, 0.011], 0.008) for y in (-0.02, 0.02)]; m.body(b, lambda P, N, t: mix(full("#4a4458", P), "#2c2838", cells(P, 11, 3)[2] > 0.4), 0.011, 9000, 1.0); return prop(m, "poster")
def desert():
    saguaro(); s = Scene("TPDesert")
    def sun(X, Y, C): d = np.hypot(wrp(X - 0.3) * 2, Y - 0.5); C = mx(C, "#ffd98a", np.exp(-d * 4.5) * 0.8); C = mx(C, "#fff2c0", sstep(0.142, 0.135, d)); st = sstep(0.4, 0.75, pf(X, Y, 3, 26, 5)) * sstep(0.45, 0.65, Y) * sstep(1.0, 0.8, Y); return mx(C, "#ffc9a0", st * 0.55 * (d > 0.14))
    s.strip(sky("po_sky1", ((0, "#ffc27a"), (0.3, "#ffb070"), (0.52, "#ff8a68"), (0.75, "#c8648a"), (1, "#6a4a94")), sun))
    mesa = lambda x: 0.42 + 0.3 * sstep(0.02, 0.04, x) * sstep(0.2, 0.18, x) + 0.17 * sstep(0.055, 0.07, x) * sstep(0.145, 0.13, x) + 0.36 * sstep(0.62, 0.65, x) * sstep(0.83, 0.8, x) + 0.02 * np.sin(x * 6.283 * 5); s.strip(ridge("po_m1", 20, mesa, "#f0946a", "#c86478")); mesa2 = lambda x: 0.32 + 0.26 * sstep(0.4, 0.43, x) * sstep(0.56, 0.53, x) + 0.2 * sstep(0.88, 0.9, x) * sstep(0.99, 0.97, x) + 0.02 * np.sin(x * 6.283 * 3); s.strip(ridge("po_m2", 16, mesa2, "#e88458", "#b4526a"))
    s.strip(ridge("po_d1", 10, lambda x: 0.38 + sinf((0.08, 2, 0.1), (0.03, 5, 0.3))(x), "#e8924e", "#ffc078", True, depth=1.2)); s.strip(ridge("po_d2", 5, lambda x: 0.24 + sinf((0.07, 1, 0.6), (0.04, 3, 0.2))(x), "#d87c3e", "#ffb468", True, depth=1.2)); s.strip(ridge("po_d3", 1, lambda x: 0.11 + sinf((0.04, 2, 0.35), (0.02, 3, 0.8))(x), "#b85e34", "#f09a54", True, depth=1.0))
    for x, y, z, h, n in ((0.45, 9, 0.38, 0.62, "PoSaguaro"), (1.62, 8.5, 0.36, 0.42, "PoSaguaro"), (3.5, 8, 0.36, 0.5, "PoSaguaro"), (2.62, 3, 0.22, 1.0, "PoSaguaro"), (0.95, 3.5, 0.18, 0.42, "TSandArch"), (3.18, 0.2, 0.1, 0.36, "TPricklyPear"), (2.12, 0.2, 0.06, 0.24, "TBarrelCactus"), (0.35, 0.1, 0.1, 0.3, "TBarrelCactus"), (1.42, 0.0, 0.06, 0.17, "TCowSkull"), (3.72, 0.0, 0.05, 0.27, "TAloe"), (0.72, 0.2, 0.05, 0.22, "TSavannaGrass"), (2.42, 0.1, 0.05, 0.2, "TSavannaGrass")): s.put(n, x, y, z, h, yaw=(x * 97) % 60 - 30)
    s.render(3.2, "#ffd8a8", (55, 0, 40), "#ffb0a0", 0.75); return bpy.data.objects["PoSaguaro"], 0, 0
def rainforest():
    s = Scene("TPRainforest")
    def ray(X, Y, C): a = np.mod(X + (1 - Y) * 0.16, 1); r = np.clip(pn(a, 0 * Y, 9, 1, 3) * 1.6 - 0.75, 0, 1) * sstep(0.1, 1.0, Y); return mx(C, "#f4ffd0", r * 0.75)
    s.strip(sky("po_sky2", ((0, "#7ab88a"), (0.5, "#b4e0a8"), (1, "#eafcc8")), ray)); r = rnd(5)
    for L, (y, n, w, c, bc) in enumerate(((24, 12, 0.05, "#96cc9c", "#84bc8c"), (19, 9, 0.075, "#6cac7c", "#5c9c6e"), (14, 6, 0.115, "#46845a", "#3a744c"))):
        m = Model("po_tr%d" % L)
        for i in range(n):
            x = (i + 0.25 + 0.5 * r.rand()) / n * W; k = w * (0.7 + 0.6 * r.rand()); b = 0.12 * (r.rand() - 0.5)
            for dx in (-W, 0, W):
                if -0.6 < x + dx < W + 0.6: m.add(tube(spline([(x + dx, y, -0.1), (x + dx + b * 0.4, y, 0.7), (x + dx + b, y, 2.1)], 5), [k * 1.7, k, k * 0.85], 10), c)
        P, T, N, C = m.flat(0); emit(make_obj("po_tr%d" % L, P, T, N, C, kind="poster")); q = bpy.data.objects.new("po", bpy.data.objects["po_tr%d" % L].data); s.col.objects.link(q)
        s.strip(ridge("po_b%d" % L, y - 1, lambda x, L=L: 0.36 - 0.07 * L + sinf((0.05, 4 + L, 0.1 * L), (0.035, 11 + 3 * L, 0.3))(x) + 0.03 * np.abs(np.sin(x * 6.283 * (17 + 4 * L))), bc, c)); s.strip(ridge("po_t%d" % L, y - 1, lambda x, L=L: -(0.0 + 0.1 * L * 0) + 0 * x + 0.001, bc, bc))
    for i, (n, x, y, z, h) in enumerate((("TMonstera", 0.3, 4, 0.0, 0.85), ("TFern", 1.0, 4, 0.0, 0.62), ("TBamboo", 1.55, 6, 0.0, 1.35), ("TMonstera", 2.3, 4, -0.05, 0.95), ("TFern", 3.0, 4, -0.03, 0.6), ("TBamboo", 3.55, 6, -0.05, 1.5), ("TBromeliad", 0.68, 1, -0.03, 0.4), ("TFern", 1.9, 1, -0.08, 0.48), ("TOrchid", 1.32, 1, -0.02, 0.5), ("TBromeliad", 2.72, 1, -0.05, 0.42), ("TPothos", 3.3, 1, -0.05, 0.36), ("TFern", 3.9, 1, -0.05, 0.5), ("TPitcher", 2.35, 0, -0.03, 0.36), ("TMushrooms", 3.62, 0, -0.02, 0.24))): s.put(n, x, y, z, h, yaw=(i * 67) % 80 - 40)
    m = Model("po_li"); r = rnd(8)
    for x0, x1, d in ((0.15, 0.95, 0.42), (0.8, 1.9, 0.62), (1.7, 2.5, 0.36), (2.4, 3.6, 0.55), (3.4, 4.15, 0.4)):
        for dx in (-W, 0, W):
            if x1 + dx < -0.3 or x0 + dx > W + 0.3: continue
            t = np.linspace(0, 1, 26); P = np.stack([x0 + dx + (x1 - x0) * t, 0 * t + 2, 2.04 - d * np.sin(math.pi * t) ** 0.8], -1); m.add(tube(P, 0.017, 7), "#4a6a34"); q = rnd(int(x0 * 100)); [heartleaf(m, P[i] + V(0, -0.02, -0.01), 0.032, 0.085, 3.14 + (q.rand() - 0.5), ramp("#2f8a38", "#8cd850", mid="#c4f08a"), q) for i in range(2, 25, 2)]
    prop(m, "poster"); q = bpy.data.objects.new("po", bpy.data.objects["po_li"].data); s.col.objects.link(q); s.render(3.0, "#fbffd8", (40, 0, 25), "#c8f0c0", 0.8); return bpy.data.objects["po_li"], 0, 0
def savanna():
    acacia(); giraffe(); s = Scene("TPSavanna")
    def night(X, Y, C):
        d = np.hypot(wrp(X - 0.68) * 2, Y - 0.63); C = mx(C, "#9ab4e8", np.exp(-d * 3.4) * 0.55); q = pc_(X, Y, 46, 23, 5, 0.95); C = mx(C, "#ffffff", (q[2] > 0.62) * sstep(0.07 + 0.09 * np.mod(q[2] * 17, 1), 0.02, q[0]) * sstep(0.3, 0.6, Y)); mk = sstep(0.5, 0.8, pf(X, Y, 4, 3, 9) - 1.3 * np.abs(Y - 0.75 - 0.12 * np.sin(X * 6.283))); C = mx(C, "#7a84d8", mk * 0.6); cr = pc_(X, Y, 26, 13, 7, 0.8); m = sstep(0.262, 0.255, d); M = mx(C_("#fff6dc", X), "#e4d8b8", sstep(0.55, 0.3, cr[0]) * (cr[2] > 0.45) * 0.8); return C * (1 - m[..., None]) + M * m[..., None]
    s.strip(sky("po_sky3", ((0, "#4a5a9c"), (0.3, "#3a4a8c"), (0.6, "#232c66"), (1, "#121640")), night)); s.strip(ridge("po_h1", 22, lambda x: 0.4 + sinf((0.06, 2, 0.2), (0.03, 5, 0.6))(x) + 0.34 * np.exp(-((x - 0.22) / 0.075) ** 2), "#3c4a88", "#32407c")); s.strip(ridge("po_h2", 17, lambda x: 0.32 + sinf((0.04, 3, 0.5), (0.02, 7, 0.1))(x), "#2c3870", "#28346a"))
    s.strip(ridge("po_g1", 9, lambda x: 0.24 + sinf((0.03, 2, 0.1), (0.012, 9, 0.4))(x), "#2a3054", "#4e5a80", True, depth=1.0)); s.strip(ridge("po_g2", 3, lambda x: 0.12 + sinf((0.03, 1, 0.7), (0.015, 4, 0.2))(x), "#1e2240", "#3e4668", True, depth=1.0))
    for n, x, y, z, h in (("PoAcacia", 0.72, 14, 0.27, 0.95), ("PoAcacia", 1.95, 15, 0.29, 0.55), ("PoAcacia", 3.55, 7, 0.2, 1.3), ("PoGiraffe", 2.55, 12, 0.24, 0.82), ("PoGiraffe", 2.2, 13, 0.25, 0.55), ("TTermiteMound", 1.35, 5, 0.12, 0.5), ("TTermiteMound", 1.62, 5.5, 0.14, 0.32)): s.put(n, x, y, z, h, yaw=0 if "Gir" not in n else 180)
    for i in range(17): s.put("TSavannaGrass", (i + 0.5) * W / 17 + 0.09 * math.sin(i * 5), 1 + (i % 3), 0.02 - 0.02 * (i % 2), 0.24 + 0.1 * ((i * 7) % 5) / 5, yaw=i * 50)
    s.render(1.5, "#a8c0ff", (60, 0, -35), "#5a6cc0", 0.7); return bpy.data.objects["PoAcacia"], 0, 0
