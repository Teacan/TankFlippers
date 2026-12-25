"""Blender side of the pictures on the walls: loads models of the game (written by the test mode `models`), dresses them up, lights them like a
painter would and renders them on a transparent ground (Tools/out/art/cut/<name>.png). Run through sit.sh."""
import bpy, math, os, struct, sys
import numpy as np
from mathutils import Matrix, Vector, Euler

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
MODELS = os.path.join(ROOT, "Tools", "out", "t_models", "models")
CUT = os.path.join(ROOT, "Tools", "out", "art", "cut")
os.makedirs(CUT, exist_ok=True)


def lin(c):
    if isinstance(c, str):
        c = [int(c.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]


def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)


# ---------------------------------------------------------------- materials
mats = {}


def mat(col=None, tex=None, tint=(1, 1, 1), rough=0.55, spec=0.35, glow=0.0, metal=0.0, vertex=False):
    key = (str(col), tex, tuple(tint), rough, spec, glow, metal, vertex)
    if key in mats:
        return mats[key]
    m = bpy.data.materials.new("m%d" % len(mats))
    m.use_nodes = True
    m.use_backface_culling = False
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = rough
    b.inputs["Specular IOR Level"].default_value = spec
    b.inputs["Metallic"].default_value = metal
    if col is not None:
        b.inputs["Base Color"].default_value = (*lin(col), 1)
        if glow:
            b.inputs["Emission Color"].default_value = (*lin(col), 1)
            b.inputs["Emission Strength"].default_value = glow
    if vertex:
        a = nt.nodes.new("ShaderNodeVertexColor")
        a.layer_name = "Col"
        out = a.outputs["Color"]
        if tex:
            t = nt.nodes.new("ShaderNodeTexImage")
            t.image = bpy.data.images.load(os.path.join(MODELS, tex), check_existing=True)
            mx = nt.nodes.new("ShaderNodeMix")
            mx.data_type, mx.blend_type = "RGBA", "MULTIPLY"
            mx.inputs[0].default_value = 1
            nt.links.new(t.outputs["Color"], mx.inputs[6])
            nt.links.new(out, mx.inputs[7])
            out = mx.outputs[2]
        if tuple(tint) != (1, 1, 1):
            m2 = nt.nodes.new("ShaderNodeMix")
            m2.data_type, m2.blend_type = "RGBA", "MULTIPLY"
            m2.inputs[0].default_value = 1
            m2.inputs[7].default_value = (*tint, 1)
            nt.links.new(out, m2.inputs[6])
            out = m2.outputs[2]
        nt.links.new(out, b.inputs["Base Color"])
        nt.links.new(out, b.inputs["Emission Color"])
        inv = nt.nodes.new("ShaderNodeMath")
        inv.operation = "SUBTRACT"
        inv.inputs[0].default_value = 1
        nt.links.new(a.outputs["Alpha"], inv.inputs[1])
        nt.links.new(inv.outputs[0], b.inputs["Emission Strength"])
    mats[key] = m
    return m


# ---------------------------------------------------------------- the game's models
def load(name):
    """One object per model: x right, y ahead, z up, in the game's own size."""
    d = open(os.path.join(MODELS, name + ".tfx"), "rb").read()
    p = 0
    V, N, U, C, T, M, slots = [], [], [], [], [], [], []
    base = 0
    while struct.unpack_from("<i", d, p)[0] == 1:
        p += 4
        tint = struct.unpack_from("<4f", d, p)
        p += 16
        n = 0
        sh = 0
        while True:
            b = d[p]
            p += 1
            n |= (b & 127) << sh
            sh += 7
            if b < 128:
                break
        tex = d[p:p + n].decode()
        p += n
        nv, nt = struct.unpack_from("<2i", d, p)
        p += 8
        a = np.frombuffer(d, dtype=np.dtype([("f", "<f4", 8), ("c", "u1", 4)]), count=nv, offset=p)
        p += nv * 36
        t = np.frombuffer(d, "<i4", nt, p).reshape(-1, 3)
        p += nt * 4
        f = a["f"]
        V.append(f[:, [0, 2, 1]])
        N.append(f[:, [3, 5, 4]])
        U.append(f[:, 6:8])
        C.append(a["c"] / 255.0)
        T.append(t[:, ::-1] + base)
        slots.append(mat(tex=tex or None, tint=tuple(round(x, 3) for x in tint[:3]), vertex=True))
        M.append(np.full(len(t), len(slots) - 1))
        base += nv
    return build(name, np.vstack(V), np.vstack(T), slots, np.vstack(N), np.vstack(U), np.vstack(C), np.concatenate(M))


def build(name, V, T, slots, N=None, U=None, C=None, M=None, smooth=True):
    V, T = np.asarray(V, float), np.asarray(T, int)
    good = (T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])
    T = T[good]
    me = bpy.data.meshes.new(name)
    me.from_pydata(V.tolist(), [], T.tolist())
    for s in slots:
        me.materials.append(s)
    if M is not None:
        me.polygons.foreach_set("material_index", np.asarray(M)[good].astype(int))
    me.polygons.foreach_set("use_smooth", [smooth] * len(T))
    if U is not None:
        lay = me.uv_layers.new(name="uv")
        lay.data.foreach_set("uv", U[T.ravel()].ravel())
    if C is not None:
        at = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        at.data.foreach_set("color", C.ravel())
    if N is not None:
        me.normals_split_custom_set_from_vertices(N.tolist())
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def put(o, pos=(0, 0, 0), rot=(0, 0, 0), s=1.0):
    """rot = pitch, roll, yaw in degrees (z last)."""
    sc = (s, s, s) if np.isscalar(s) else s
    o.matrix_world = Matrix.Translation(pos) @ Euler([math.radians(a) for a in rot], "XYZ").to_matrix().to_4x4() @ Matrix.Diagonal((*sc, 1))
    return o


def inside(o, parent):
    """What is worn goes along with whoever wears it."""
    o.matrix_world = parent.matrix_world @ o.matrix_world
    return o


# ---------------------------------------------------------------- clothes and props
def ball(col, pos=(0, 0, 0), s=1.0, rot=(0, 0, 0), cut=None, n=32, **k):
    """An egg; cut = keep only what is above this height (-1..1)."""
    a, b = np.linspace(0, 2 * math.pi, n + 1), np.linspace(math.acos(cut) if cut is not None else math.pi, 0, n // 2 + 1)
    V = np.array([(math.sin(q) * math.cos(p), math.sin(q) * math.sin(p), math.cos(q)) for q in b for p in a])
    return put(build("ball", V, _grid(len(b), len(a)), [mat(col, **k)]), pos, rot, s)


def _grid(r, c):
    return np.array([t for i in range(r - 1) for j in range(c - 1)
                     for t in ((i * c + j, i * c + j + 1, (i + 1) * c + j + 1), (i * c + j, (i + 1) * c + j + 1, (i + 1) * c + j))])


def lathe(col, prof, pos=(0, 0, 0), s=1.0, rot=(0, 0, 0), n=40, wave=None, **k):
    """prof = [(radius, height)…], turned round the z axis; wave(angle, i) → factor of the radius, added height."""
    a = np.linspace(0, 2 * math.pi, n + 1)
    V = []
    for i, (r, h) in enumerate(prof):
        for q in a:
            f, d = wave(q, i) if wave else (1, 0)
            V.append((r * f * math.cos(q), r * f * math.sin(q), h + d))
    return put(build("lathe", V, _grid(len(prof), n + 1), [mat(col, **k)]), pos, rot, s)


def tube(col, pts, r, pos=(0, 0, 0), s=1.0, rot=(0, 0, 0), n=12, **k):
    """A round bar along points; r = one radius or one per point."""
    P = np.array(pts, float)
    R = np.full(len(P), r) if np.isscalar(r) else np.array(r, float)
    V = []
    side = None
    for i in range(len(P)):
        d = P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]
        d /= np.linalg.norm(d) + 1e-9
        if side is None:
            side = np.cross(d, (0, 0, 1) if abs(d[2]) < 0.9 else (1, 0, 0))
        side = side - d * (side @ d)
        side /= np.linalg.norm(side)
        up = np.cross(side, d)
        for a in np.linspace(0, 2 * math.pi, n + 1):
            V.append(P[i] + R[i] * (math.cos(a) * side + math.sin(a) * up))
    return put(build("tube", V, _grid(len(P), n + 1), [mat(col, **k)]), pos, rot, s)


def box(col, size, pos=(0, 0, 0), rot=(0, 0, 0), bevel=0.02, **k):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    m = o.modifiers.new("b", "BEVEL")
    m.width, m.segments = bevel, 3
    o.data.materials.append(mat(col, **k))
    return put(o, pos, rot)


def curve(*p, n=24):
    """A smooth line through the points."""
    P = np.array(p, float)
    t = np.linspace(0, len(P) - 1, n)
    out = []
    for x in t:
        i = min(int(x), len(P) - 2)
        f = x - i
        a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
        out.append(0.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3))
    return out


# ---------------------------------------------------------------- light and camera
def lights(key=(-40, 40), power=3.2, fill=0.5, rim=2.5, warm="#fff0d8", cool="#a8c8ff", sky="#8090a8"):
    """key = yaw and height of the main light as seen from the camera (negative = from the left)."""
    for o in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(o)
    def sun(yaw, up, e, col, soft):
        l = bpy.data.lights.new("l", "SUN")
        l.energy, l.color, l.angle = e, lin(col), soft
        o = bpy.data.objects.new("l", l)
        bpy.context.scene.collection.objects.link(o)
        d = Vector((math.sin(math.radians(yaw)) * math.cos(math.radians(up)), -math.cos(math.radians(yaw)) * math.cos(math.radians(up)), math.sin(math.radians(up))))
        o.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    sun(key[0], key[1], power, warm, 0.15)
    if rim:
        sun(180 - key[0] * 0.6, 35, rim, cool, 0.1)
    w = bpy.data.worlds.get("w") or bpy.data.worlds.new("w")
    bpy.context.scene.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (*lin(sky), 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = fill


def shoot(name, res=(1024, 1280), look=(0, 0, 0), dist=6.0, span=1.0, pitch=5, yaw=0, fov=None, fit=None):
    """The camera looks at `look` from the front (-y; yaw turns round it), span = how wide the picture is there. fit = objects to frame (with this margin)."""
    sc = bpy.context.scene
    if fit is not None:
        lo, hi = bounds()
        look = tuple((lo + hi) / 2)
        a = res[0] / res[1]
        cy, sy = abs(math.cos(math.radians(yaw))), abs(math.sin(math.radians(yaw)))
        w = (hi[0] - lo[0]) * cy + (hi[1] - lo[1]) * sy
        h = (hi[2] - lo[2]) * math.cos(math.radians(pitch)) + (hi[1] - lo[1]) * abs(math.sin(math.radians(pitch)))
        span = max(w, h * a) * fit
    cam = bpy.data.cameras.new("c")
    o = bpy.data.objects.new("c", cam)
    sc.collection.objects.link(o)
    d = max(dist, span * 3)
    cam.lens_unit = "FOV"
    cam.sensor_fit = "HORIZONTAL"
    cam.angle = 2 * math.atan(span / 2 / d)
    cam.clip_end = 200
    f = Vector((math.sin(math.radians(yaw)) * math.cos(math.radians(pitch)), -math.cos(math.radians(yaw)) * math.cos(math.radians(pitch)), math.sin(math.radians(pitch))))
    o.location = Vector(look) + f * d
    o.rotation_euler = f.to_track_quat("Z", "Y").to_euler()
    sc.camera = o
    r = sc.render
    r.engine = "BLENDER_EEVEE"
    r.film_transparent = True
    r.image_settings.file_format = "PNG"
    r.image_settings.color_mode = "RGBA"
    r.resolution_x, r.resolution_y, r.resolution_percentage = res[0], res[1], 100
    sc.view_settings.view_transform = "Standard"
    sc.eevee.taa_render_samples = 24
    r.filepath = os.path.join(CUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(o)
    print("CUT", name, flush=True)


def bounds():
    bpy.context.view_layer.update()
    P = np.vstack([np.array([o.matrix_world @ Vector(c) for c in o.bound_box]) for o in bpy.data.objects if o.type == "MESH"])
    return P.min(0), P.max(0)
