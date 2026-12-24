"""A whole vivarium from the front: the bank as the game shapes it (Art/Tanks/VivView.cs, VivShape), its pool, and every piece where Game/Scapes.cs puts it.
picture("x.png", size, kind, brack, parts) with parts = [(piece, x right, y away, yaw)]; `plan` = the same from above."""
import bpy, math, os, numpy as np
from mathutils import Vector
from s_kit import *
import s_kit

U = 0xFFFFFFFF
def _hash(x, y, seed):
    x = np.asarray(x, np.int64) & U; y = np.asarray(y, np.int64) & U
    h = (x * 374761393 + y * 668265263 + (seed * 1442695041 & U)) & U; h = ((h ^ (h >> 13)) * 1274126177) & U; h ^= h >> 16; return (h & 0xFFFFFF) / 16777215.0
def _vn(x, y, seed):
    ix, iy = np.floor(x).astype(np.int64), np.floor(y).astype(np.int64); fx, fy = x - ix, y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    a, b, c, d = _hash(ix, iy, seed), _hash(ix + 1, iy, seed), _hash(ix, iy + 1, seed), _hash(ix + 1, iy + 1, seed); return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy
def gfbm(x, y, seed, octv=3):
    x, y = np.broadcast_arrays(np.asarray(x, float), np.asarray(y, float)); v = 0; a = 0.5
    for i in range(octv): v = v + a * _vn(x, y, seed + i * 17); x = x * 2.03; y = y * 2.03; a *= 0.5
    return v

def levels(s):
    c = lambda v, a, b: min(max(v, a), b); w, h, d = s; fl = c(h * 0.05, 0.025, 0.05); ln = fl + c(h * 0.2, 0.08, 0.24); return fl, ln, ln + c(h * 0.05, 0.02, 0.05)
def shore(kind, s, seed, x, z):
    """game space (x, z of the tank); > 0 on land"""
    w, h, d = s; W = lambda a, k: (gfbm(a * 3.1 + k * 7, k * 3 + 1.7, seed + 11, 3) - 0.5) * 2
    if kind == 2: return (x - (-w * 0.05 + W(z * 1.3, 1) * min(0.12, w * 0.12) + z / d * w * 0.16)) * 0.97
    if kind == 3:
        k = np.clip((z + d / 2) / d, 0, 1); xc = np.sin(k * 3.4 + seed % 7) * w * 0.07 + W(z, 2) * 0.03; q = k * k * 0.6 + k * 0.4; return np.abs(x - xc) - np.maximum(0.055, w * (0.1 + 0.15 * q))
    if kind == 4:
        rx, rz = w * 0.29, d * 0.3; a = np.arctan2(z, x); r = np.sqrt(x * x / (rx * rx) + (z + d * 0.05) ** 2 / (rz * rz)); return (1 - r) * min(rx, rz) * 1.1 + W(np.cos(a) * 0.5 + np.sin(a) * 0.3, 3) * 0.03
    e = np.abs(x) / (w / 2); return (d * 0.02 + W(x, 0) * min(0.1, d * 0.17) + e ** 3 * d * 0.2 - z) * 0.93
def height(kind, s, seed, x, z):
    x = np.asarray(x, float); z = np.asarray(z, float); fl, ln, la = levels(s); D = ln - fl; d = shore(kind, s, seed, x, z); n = gfbm(x * 5 + 3, z * 5, seed, 3) - 0.5
    t = np.clip(-d / (D * 1.45), 0, 1); wet = ln - D * (t * t * (3 - 2 * t) * 0.6 + t * 0.4) + n * 0.02 * np.clip(-d / 0.05, 0, 1)
    u = np.clip(d / 0.1, 0, 1); back = np.clip((s[2] / 2 - z) / s[2], 0, 1); dry = ln + (la - ln) * u * (2 - u) + (n * 0.035 + back * 0.03) * np.clip(d / 0.12, 0, 1); return np.where(d <= 0, wet, dry)

FLOAT = {"S_PondLily", "S_WaterLettuce", "S_Duckweed", "S_GiantPad", "S_TurtleRaft", "S_Frogbit"}
PLANT = {"S_Cattail", "S_Papyrus", "S_Taro", "S_Monstera", "S_PeaceLily", "S_JungleMix", "S_Pothos", "S_Bromeliad"}
def stand(kind, s, seed, n, x, y, yaw):
    """TankView.StandY"""
    bed = lambda a, b: float(height(kind, s, seed, -a, -b)); b0 = bed(x, y)
    if n in FLOAT: return levels(s)[1] if float(shore(kind, s, seed, -x, -y)) < 0 else b0 + 0.004
    o = bpy.data.objects[n]; bb = np.array([v[:] for v in o.bound_box]); lo, hi = bb.min(0), bb.max(0); H = hi[2] - lo[2]
    if n in PLANT or H < 0.075: return b0 - 0.006
    c, e, m, a0 = (lo + hi) / 2, (hi - lo) / 2, b0, math.radians(yaw)
    for i in range(12):
        a = i * math.pi / 6; k = 0.62 if i % 2 == 0 else 0.8; px, py = c[0] + math.cos(a) * e[0] * k, c[1] + math.sin(a) * e[1] * k; m = min(m, bed(x + px * math.cos(a0) - py * math.sin(a0), y + px * math.sin(a0) + py * math.cos(a0)))
    return max(m, b0 - H * 0.35) - 0.006

def need(names):
    miss = sorted({n for n in names if n not in bpy.data.objects})
    if miss:
        with bpy.data.libraries.load(os.path.join(s_kit.ROOT, "Tools", "blender", "scapes.blend"), link=False) as (src, dst): dst.objects = [n for n in miss if n in src.objects]
    return [n for n in miss if n not in bpy.data.objects]

def picture(file, size, kind, brack, parts, seed=5, res=(1400, 800), soil="soil", cam_=(0, 1.2, 0.35), zoom=1.0, plan=False, sun=3.2, amb=0.6, back="#2c332c"):
    bad = need([p[0] for p in parts]); sc = bpy.context.scene; colr = bpy.data.collections.new("shot"); sc.collection.children.link(colr); vis = {c.name: c.hide_render for c in sc.collection.children}
    for c in sc.collection.children: c.hide_render = c != colr
    w, h, d = size; fl, ln, la = levels(size); mats = []; note = []
    for q in parts:
        if q[0] in bad: continue
        n, x, y, yaw = q[:4]; o = bpy.data.objects.new("s", bpy.data.objects[n].data); o.location = (x, y, stand(kind, size, seed, n, x, y, yaw)); o.rotation_euler = (0, 0, math.radians(yaw)); colr.objects.link(o)
        bb = np.array([v[:] for v in o.data.vertices[0:0]]) if False else np.array([v[:] for v in bpy.data.objects[n].bound_box]) @ Rz(yaw).T + np.array(o.location); lo, hi = bb.min(0), bb.max(0)
        out = ["%s %.0f" % (k, v * 100) for k, v in (("L", -w / 2 - lo[0]), ("R", hi[0] - w / 2), ("F", -d / 2 - lo[1]), ("B", hi[1] - d / 2), ("top", hi[2] - h + 0.03)) if v > 0.012]
        if out: note.append(n + "@%.2f,%.2f: " % (x, y) + " ".join(out))
    nx, ny = 150, 80; gx, gy = np.meshgrid(np.linspace(-w / 2, w / 2, nx), np.linspace(-d / 2, d / 2, ny)); gz = height(kind, size, seed, -gx, -gy); P = np.stack([gx, gy, gz], -1).reshape(-1, 3); T = grid_tris(ny, nx); N = normals(P, T); T = T[:, ::-1] if N[:, 2].mean() < 0 else T; N = N * np.sign(N[:, 2:3]); n = len(P)
    wet = P[:, 2] < ln + 0.02; sl = np.where(wet, TRI["sand" if brack else "river"], TRI.get(soil, 1)); f = show_obj("_floor", P, T, N, np.full((n, 4), 0.5), np.zeros((n, 2)), sl); [c.objects.unlink(f) for c in list(f.users_collection)]; colr.objects.link(f)
    def flat(name, k, faces, colour, alpha=1.0, emit=True):
        me = bpy.data.meshes.new(name); me.from_pydata(k, [], faces); bo = bpy.data.objects.new(name, me); m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; mats.append(m); outn = nt.nodes["Material Output"]
        e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (*to_lin(hexc(colour)), 1)
        if alpha < 1: t = nt.nodes.new("ShaderNodeBsdfTransparent"); mx = nt.nodes.new("ShaderNodeMixShader"); mx.inputs[0].default_value = alpha; nt.links.new(t.outputs[0], mx.inputs[1]); nt.links.new(e.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], outn.inputs[0]); m.surface_render_method = 'BLENDED'
        else: nt.links.new(e.outputs[0], outn.inputs[0])
        me.materials.append(m); colr.objects.link(bo)
    flat("_bg", [(-w / 2, d / 2, 0), (w / 2, d / 2, 0), (w / 2, d / 2, h), (-w / 2, d / 2, h)], [(0, 1, 2, 3)], back)
    flat("_water", [(-w / 2, -d / 2, ln), (w / 2, -d / 2, ln), (w / 2, d / 2, ln), (-w / 2, d / 2, ln), (-w / 2, -d / 2, 0), (w / 2, -d / 2, 0)], [(0, 1, 2, 3), (4, 5, 1, 0)], "#5fa8a0" if not brack else "#8fa878", 0.3)
    cam = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", cam); colr.objects.link(co); sc.camera = co
    if plan: cam.type = 'ORTHO'; cam.ortho_scale = max(w, d * res[0] / res[1]) * 1.03; co.location = (0, 0, 3); co.rotation_euler = (0, 0, 0)
    else: lk = Vector((0, 0, h * 0.42)); co.location = (cam_[0], -d / 2 - cam_[1], cam_[2] + h * 0.42); co.rotation_euler = (lk - co.location).to_track_quat('-Z', 'Y').to_euler(); cam.angle = 2 * math.atan(max(w / 2 * 1.06, h / 2 * 1.1 * res[0] / res[1]) / (cam_[1] + 0.02) / zoom)
    light(colr, "#e8f0f4", sun, amb); go(sc, file, res); drop("_floor")
    for o in list(colr.objects): bpy.data.objects.remove(o)
    bpy.data.collections.remove(colr)
    for m in mats: bpy.data.materials.remove(m)
    for c in sc.collection.children: c.hide_render = vis.get(c.name, False)
    return {"missing": bad, "sticks out (cm)": note}
