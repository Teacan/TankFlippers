"""The cars of the town and the sign at the shop's door.

A car is a hull (loft along y) with cut-out wheel arches and a cabin (loft along z) with inset windows. Its paint is a key colour the game swaps
(Art/Places/CarArt.cs): KEY = body, KEY2 = second colour (roof, upper half); darker shades of them stay darker shades. Origin on the ground, front +y.
Wheels are models of their own (axle = x, radius 1), what goes on a roof too (origin = where it stands)."""
from p_decor import *
from mathutils.bvhtree import BVHTree

LAST = None
KEY, KEY2 = "#ff00ff", "#00ffff"
GLASS, SHINE, DARK, CHROME, WELL = "#2f4d68", "#6c9cbc", "#23252d", "#c6ccd5", "#17181d"
CREAM, RED, AMBER = "#f6efdf", "#ff3a30", "#ffa436"
MATS = [KEY, KEY2, GLASS, SHINE, DARK, CHROME, WELL]


def key(shade, second=False):
    """The paint, darker (linear 0..1)."""
    v = shade ** (1 / 2.2)
    return (0, v, v) if second else (v, 0, v)


# ---------------------------------------------------------------- shells
def section(w, z0, z1, rb, rt, crown, bulge):
    """One slice of the hull, from the bottom middle round the right side to the top middle, then mirrored."""
    pts = [(0.0, z0), (w * 0.55, z0)]
    for a in np.linspace(0, math.pi / 2, 4): pts.append((w - rb + rb * math.sin(a), z0 + rb - rb * math.cos(a)))
    for t in (0.33, 0.67): pts.append((w, z0 + rb + (z1 - rt - z0 - rb) * t))
    for a in np.linspace(0, math.pi / 2, 5): pts.append((w - rt + rt * math.cos(a), z1 - rt + rt * math.sin(a)))
    for t in (0.5, 0.0): pts.append(((w - rt) * t, z1 + crown * (1 - t * t)))
    out = []
    for x, z in pts:
        t = (z - z0) / max(z1 - z0, 1e-6)
        out.append((x * (1 + bulge * (0.25 - (t - 0.5) ** 2)), z))
    return out + [(-x, z) for x, z in out[-2:0:-1]]


def hull(top, L, W, z0, low=0.09, rt=0.12, crown=0.03, bulge=0.12, bow=0.14, nose=0.16, tail=0.14, n=15):
    """top = [(y, height)...] from the tail to the nose; the ends are rounded off by `tail` and `nose` metres."""
    ys, zs = np.array(top, float).T
    line = spline([(0, y, z) for y, z in zip(ys, zs)], 8)
    z_at = lambda y: float(np.interp(y, line[:, 1], line[:, 2]))
    st = []
    for a in np.linspace(0, math.pi / 2, 5)[:-1]: st.append((-L / 2 + tail * (1 - math.sin(a)) * 0 + tail * (1 - math.cos(a)), tail * (1 - math.sin(a))))
    for y in np.linspace(-L / 2 + tail, L / 2 - nose, n): st.append((y, 0.0))
    for a in np.linspace(math.pi / 2, 0, 5)[1:]: st.append((L / 2 - nose * (1 - math.cos(a)), nose * (1 - math.sin(a))))
    bm = bmesh.new(); rings = []
    for y, inset in st:
        z1 = z_at(y) - inset * 0.75; lo = z0 + inset * 0.5; w = W - inset * 0.8
        s = section(w, lo, z1, min(low, (z1 - lo) * 0.3), min(rt, (z1 - lo) * 0.45), crown, bulge)
        end = sstep(0.55, 1.0, abs(y) / (L / 2)) * (1 if y > 0 else 0.7)
        rings.append([bm.verts.new((x, y - math.copysign(bow * end * (x / W) ** 2, y), z)) for x, z in s])
    for a, b in zip(rings, rings[1:]):
        for i in range(len(a)): j = (i + 1) % len(a); bm.faces.new((a[i], a[j], b[j], b[i]))
    for r, flip in ((rings[0], False), (rings[-1], True)):
        c = bm.verts.new(sum((v.co for v in r), Vector()) / len(r))
        for i in range(len(r)): j = (i + 1) % len(r); bm.faces.new((c, r[i], r[j]) if flip else (c, r[j], r[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def arches(bm, wheels, r, depth, W):
    """Cuts the wheel arches out (their inside gets the dark material)."""
    def ob(b, name):
        me = bpy.data.meshes.new(name); b.to_mesh(me); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
        for _ in MATS: me.materials.append(None)
        return o
    cut = bmesh.new()
    for y, z in wheels:
        for s in (1, -1):
            g = bmesh.ops.create_cone(cut, cap_ends=True, segments=28, radius1=r, radius2=r, depth=depth * 2)
            bmesh.ops.rotate(cut, verts=g["verts"], matrix=Matrix.Rotation(math.pi / 2, 3, 'Y')); bmesh.ops.translate(cut, verts=g["verts"], vec=(s * (W + 0.06), y, z))
    for f in cut.faces: f.material_index = 6
    a, b = ob(bm, "hull_a"), ob(cut, "hull_b"); m = a.modifiers.new("cut", 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = b; m.solver = 'EXACT'; m.material_mode = 'INDEX'
    ev = a.evaluated_get(bpy.context.evaluated_depsgraph_get()); out = bmesh.new(); out.from_mesh(ev.to_mesh()); ev.to_mesh_clear()
    for o in (a, b): me = o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
    bm.free(); cut.free(); out.faces.ensure_lookup_table()
    for f in out.faces:
        c = f.calc_center_median()
        for y, z in wheels:
            d = math.hypot(c.y - y, c.z - z)
            if d < r + 0.004 and (abs(c.x) < W + 0.06 - depth + 0.01 or d > r - 0.02 and abs((Vector((0, c.y - y, c.z - z))).dot(f.normal)) > d * 0.7): f.material_index = 6
    return out


def outline(yf, yr, w, rc, side, bowf, bowr):
    """The cabin's outline at one height, seen from above. side = where its side is divided (0 front .. 1 back)."""
    P = []; xs = np.linspace(1, -1, 7)
    for t in xs: P.append((t * (w - rc), yf - bowf * t * t))
    for a in np.linspace(0, math.pi / 2, 5)[1:]: P.append((-(w - rc) - rc * math.sin(a), yf - bowf - rc + rc * math.cos(a)))
    for t in side[1:]: P.append((-w, (yf - bowf - rc) + ((yr + bowr + rc) - (yf - bowf - rc)) * t))
    for a in np.linspace(0, math.pi / 2, 5)[1:]: P.append((-(w - rc) - rc * math.cos(a), yr + bowr + rc - rc * math.sin(a)))
    for t in xs[1:]: P.append((t * -(w - rc) * -1 if False else -(w - rc) * t, yr + bowr * t * t))
    for a in np.linspace(0, math.pi / 2, 5)[1:]: P.append(((w - rc) + rc * math.sin(a), yr + bowr + rc - rc * math.cos(a)))
    for t in side[::-1][1:]: P.append((w, (yf - bowf - rc) + ((yr + bowr + rc) - (yf - bowf - rc)) * t))
    for a in np.linspace(0, math.pi / 2, 5)[1:-1]: P.append(((w - rc) + rc * math.cos(a), yf - bowf - rc + rc * math.sin(a)))
    return P


def cabin(z, base, top, side, windows, crown=0.1, rc=(0.2, 0.2), bow=(0.1, 0.06), wrap=1, second=True, frame=5, depth=0.02, rim=0.03, belly=0.06):
    """z = (foot, sill, top of the windows, edge of the roof); base / top = (front y, back y, half width) at the foot and at the roof;
    windows = the parts of `side` that are glass. wrap = how many pieces of the corner the windscreen takes with it."""
    bm = tagged(bmesh.new()); lev = [z[0], z[1], (z[1] * 2 + z[2]) / 3, (z[1] + z[2] * 2) / 3, z[2], z[3]]; rings = []
    for h in lev:
        t = (h - z[0]) / (z[3] - z[0]); e = t ** 1.25; f = [base[i] + (top[i] - base[i]) * e for i in range(3)]; f[2] += belly * t * (1 - t)
        rings.append([bm.verts.new((x, y, h)) for x, y in outline(f[0], f[1], f[2], rc[0] + (rc[1] - rc[0]) * t, side, bow[0], bow[1])])
    m = len(rings[0]); cen = V(0, (top[0] + top[1]) / 2, z[3])
    for k in range(1, 6):
        a = k / 6 * math.pi / 2; s = math.cos(a) ** 0.55 if k < 5 else 0.42; u = math.sin(a)
        rings.append([bm.verts.new((v.co.x * s, cen[1] + (v.co.y - cen[1]) * s, z[3] + crown * u)) for v in rings[5]])
    ns = len(side) - 1; F = {}
    # corner numbers: front 0-5, corner 6-9, side, corner, back, corner, side, corner
    for l in range(len(rings) - 1):
        for i in range(m): j = (i + 1) % m; F[l, i] = bm.faces.new((rings[l][i], rings[l][j], rings[l + 1][j], rings[l + 1][i]))
    r = rings[-1]; c = bm.verts.new((0, cen[1], z[3] + crown))
    for i in range(m): bm.faces.new((r[i], r[(i + 1) % m], c)).material_index = 1 if second else 0
    if second:
        for (l, i), f in F.items(): f.material_index = 1 if l >= 1 else 0
    s1, bk, s2 = 10, 10 + ns + 4, 10 + ns + 4 + 6 + 4
    groups = [([i % m for i in range(-wrap, 6 + wrap)], 0), ([i for i in range(bk - min(wrap, 1), bk + 6 + min(wrap, 1))], 1)]
    for a, b in windows: groups += [([s1 + i for i in range(a, b)], 2), ([s2 + ns - 1 - i for i in range(a, b)], 3)]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for g, kind in groups:
        fs = [F[l, i] for l in (1, 2, 3) for i in g]; ring = bmesh.ops.inset_region(bm, faces=fs, thickness=rim, depth=-depth, use_even_offset=True)["faces"]
        for f in ring: f.material_index = frame
        for f in fs: f.material_index = 2
        # the light on the glass: two slanted stripes
        P = np.array([v.co[:] for f in fs for v in f.verts]); lo, hi = P.min(0), P.max(0); ax = 0 if kind < 2 else 1; mid = lo[ax] + (hi[ax] - lo[ax]) * (0.66 if kind in (0, 3) else 0.4); no = Vector((1, 0, 0) if ax == 0 else (0, 1, 0)); no.z = -0.55 if kind in (0, 3, 1) else -0.55
        cuts = [(-0.10, 0.02), (0.055, 0.095)] if hi[ax] - lo[ax] > 0.45 else [(-0.05, 0.03)]
        for f0, f1 in cuts:
            for d in (f0, f1): fs = cutf(bm, fs, Vector((mid + d, 0, (lo[2] + hi[2]) / 2) if ax == 0 else (0, mid + d, (lo[2] + hi[2]) / 2)), no)
            for f in fs:
                c = f.calc_center_median(); q = (c - Vector((mid, 0, (lo[2] + hi[2]) / 2) if ax == 0 else (0, mid, (lo[2] + hi[2]) / 2))).dot(no)
                if f0 < q < f1: f.material_index = 3
    return bm


def tagged(bm):
    """Before anything is cut (a new layer makes every face you hold invalid)."""
    if "t" not in bm.faces.layers.int: bm.faces.layers.int.new("t")
    return bm


def cutf(bm, faces, co, no):
    """Cuts the given faces along a plane, returns them and the new ones."""
    tag = bm.faces.layers.int["t"]
    for f in bm.faces: f[tag] = 0
    for f in faces: f[tag] = 1
    g = list({e for f in faces for e in f.edges}) + list({v for f in faces for v in f.verts}) + list(faces)
    bmesh.ops.bisect_plane(bm, geom=g, plane_co=co, plane_no=no, dist=1e-5)
    bm.faces.ensure_lookup_table()
    return [f for f in bm.faces if f[tag] == 1]


def paintcut(bm, co, no, where, mat):
    """Everything of the paint above a plane (and where `where` says so) gets another material, with a sharp edge."""
    tagged(bm); fs = [f for f in bm.faces if f.material_index in (0, 1) and where(f.calc_center_median())]; no = Vector(no).normalized(); co = Vector(co)
    for f in cutf(bm, fs, co, no):
        if (f.calc_center_median() - co).dot(no) > 0 and f.material_index in (0, 1): f.material_index = mat


def soft(bm, crease=0.55):
    """[(material, piece)...], smooth where the surface is, sharp at its edges."""
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.normal_update(); by = {}
    for f in bm.faces:
        if f.calc_area() < 1e-9: continue
        P, N, T = by.setdefault(f.material_index, ([], [], []))
        for l in f.loops:
            n = Vector()
            for g in l.vert.link_faces:
                if g.normal.dot(f.normal) > crease: n += g.normal * g.calc_area()
            P.append(l.vert.co[:]); N.append((n if n.length > 1e-12 else f.normal).normalized()[:])
        T.append((len(P) - 3, len(P) - 2, len(P) - 1))
    out = []
    for k, (P, N, T) in by.items():
        P, N, T = np.array(P), np.array(N), np.array(T, dtype=np.int32); K = np.round(np.hstack([P, N]) * 1e4).astype(np.int64)
        _, ix, inv = np.unique(K, axis=0, return_index=True, return_inverse=True); out.append((k, (P[ix], inv.reshape(-1)[T].astype(np.int32), N[ix])))
    return out


def block(c, h, b=0.004, R=None):
    """rbox with a plain bevel (a third of its triangles): there are many of these on many cars."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2)
    for v in bm.verts: v.co = Vector((v.co.x * h[0], v.co.y * h[1], v.co.z * h[2]))
    if b > 0: bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(b, min(h) * 0.9), segments=1, affect='EDGES')
    return from_bm(bm, c, R)


# ---------------------------------------------------------------- a car
class Car:
    def __init__(s, name, body, cab, R, axles, track, gap=(0.34, 0.34)):
        global LAST
        LAST = (R, axles, track); s.m = Model(name); s.R = R; s.axles = axles; s.track = track; s.gap = gap; s.tree = BVHTree.FromBMesh(body); s.cab = BVHTree.FromBMesh(cab) if cab else None
        for b in (body, cab):
            if b is None: continue
            for k, p in soft(b): s.m.add(p, MATS[k])
            b.free()

    def ray(s, o, d, both=False):
        best = None
        for t in (s.tree, s.cab if both else None):
            if t is None: continue
            h = t.ray_cast(Vector(o), Vector(d))
            if h[0] is not None and (best is None or h[3] < best[1]): best = (h[0], h[3])
        return best[0] if best else Vector(o) + Vector(d) * 9

    def side(s, y, z, k=1, off=0.0, both=False): return (s.ray((k * 3, y, z), (-k, 0, 0), both).x + k * off, y, z)
    def front(s, x, z, off=0.0): return (x, s.ray((x, 6, z), (0, -1, 0), True).y + off, z)
    def back(s, x, z, off=0.0): return (x, s.ray((x, -6, z), (0, 1, 0), True).y - off, z)
    def top(s, x, y, off=0.0): return (x, y, s.ray((x, y, 5), (0, 0, -1), True).z + off)
    def add(s, p, c, glow=0.0): s.m.add(p, c, glow=glow)

    def bumper(s, z, h=0.075, t=0.05, front=True, wrap=0.34, c=CHROME, W=0.8):
        """A fat bar round the end of the car."""
        f = s.front if front else s.back; k = 1 if front else -1; wrap = min(wrap, max(0.05, s.gap[0 if front else 1])); pts = [f(x, z, t * 0.7) for x in np.linspace(-W * 0.86, W * 0.86, 9)]
        ye = pts[0][1]; a = [s.side(ye - k * wrap * u, z, -1, t * 0.5) for u in (1.0, 0.6, 0.25)]; b = [s.side(ye - k * wrap * u, z, 1, t * 0.5) for u in (0.25, 0.6, 1.0)]
        s.add(tube(a + pts + b, [t * 0.55, t, t, t, t, t, t * 0.55], 8, h / t), c)

    def round_light(s, x, z, r, glow, col, lid=True, ring=CHROME, front=True):
        """A lamp like an eye: chrome ring, lens, and a lid of the car's own paint."""
        for k in (1, -1):
            p = V(*(s.front if front else s.back)(k * x, z)); R = rot(-90, 0, 0) if front else rot(90, 0, 0); d = 1 if front else -1
            s.add(xf(lathe([(r * 0.8, -0.1), (r * 1.12, -0.06), (r * 1.2, 0.0), (r * 1.17, 0.03), (r * 1.02, 0.045), (r * 0.9, 0.03)], 18), p, R), ring)
            s.add(xf(lathe([(r * 0.98, 0.02), (r * 0.9, 0.045), (r * 0.66, 0.068), (r * 0.34, 0.08), (0.0006, 0.084)], 14), p, R), col, glow)
            if lid:
                a = np.linspace(0.02, 1.12, 5); cap = lathe([(r * 1.16 * math.sin(u), r * 1.16 * math.cos(u) - r * 0.04) for u in a], 16); s.add(xf(cap, p + V(0, 0.004 * d, 0), rot(-24 * d, -k * 9, 0) @ np.diag([1, 0.86, 1.0])), KEY)

    def grin(s, z, w, h, up=0.05, bars=2):
        """The grille: a dark smile with chrome lips and bars."""
        xs = np.linspace(-w, w, 9); at = lambda x, dz, off: s.front(x, z + dz + up * (x / w) ** 2, off)
        prof = lambda x: h * (1 - 0.55 * (abs(x) / w) ** 3)
        s.add(tube([at(x, 0, 0.0) for x in xs], [0.012, 0.018, 0.02, 0.02, 0.02, 0.018, 0.012], 8, h / 0.02), WELL)
        for e in (1, -1): s.add(tube([at(x, e * prof(x), 0.014) for x in xs], 0.0125, 6), CHROME)
        for b in range(bars): t = (b + 1) / (bars + 1) * 2 - 1; s.add(tube([at(x, t * prof(x) * 0.95, 0.018) for x in xs[1:-1]], 0.0075, 4), CHROME)

    def plate(s, z, front=False):
        p = V(*(s.front if front else s.back)(0, z)); k = 1 if front else -1
        s.add(block(p + V(0, k * 0.012, 0), (0.2, 0.012, 0.062), 0.008), DARK); s.add(block(p + V(0, k * 0.02, 0), (0.186, 0.012, 0.05), 0.006), CREAM)
        for i, w in enumerate((0.02, 0.026, 0.018, 0.026, 0.022)): s.add(block(p + V((-0.12 + 0.06 * i) * k, k * 0.034, 0), (w, 0.004, 0.024), 0.002), "#4a5468")

    def door(s, y0, y1, zlo, zhi, handle=True):
        """The seams of a door (fine dark lines on the skin) and its handle."""
        for k in (1, -1):
            pts = [(y1, zhi), (y1 + 0.015, (zlo + zhi) / 2), (y1 - 0.02, zlo + 0.08), (y1 - 0.1, zlo), (y0 + 0.1, zlo), (y0 + 0.02, zlo + 0.08), (y0 - 0.015, (zlo + zhi) / 2), (y0, zhi)]
            c = spline([(0, y, z) for y, z in pts], 3); s.add(tube([s.side(y, z, k, 0.0015) for _, y, z in c], 0.0058, 4), key(0.3))
            if handle: p = V(*s.side(y0 + 0.15, zhi - 0.1, k, 0.02)); s.add(block(p, (0.013, 0.075, 0.018), 0.012), CHROME); s.add(block(p - V(k * 0.012, 0, 0), (0.012, 0.055, 0.013), 0.008), WELL)

    def lips(s, r, c=None, t=0.032):
        """A raised edge round each wheel arch."""
        s.arch = r
        for y, z in s.axles:
            for k in (1, -1):
                pts = [];
                for a in np.linspace(-0.12, math.pi + 0.12, 15): yy, zz = y + math.cos(a) * (r + t * 0.5), z + math.sin(a) * (r + t * 0.5); pts.append(s.side(yy, max(zz, z - 0.02), k, t * 0.18))
                s.add(tube(pts, [t * 0.55, t, t, t, t * 0.55], 6), c or KEY)

    def mirror(s, y, z, c=KEY):
        for k in (1, -1):
            p = V(*s.side(y, z, k, 0, True)); q = p + V(k * 0.12, -0.02, 0.075); s.add(tube(spline([p - V(k * 0.02, 0, 0), p + V(k * 0.07, 0, 0.02), q], 4), 0.013, 7), CHROME)
            s.add(sphere(q + V(k * 0.035, 0.012, 0.03), (0.078, 0.042, 0.06), 6, 10), c); s.add(sphere(q + V(k * 0.035, -0.006, 0.03), (0.064, 0.036, 0.048), 5, 10), SHINE)

    def strip(s, y0, y1, z, c=CHROME, r=0.011):
        run = [[]]
        for y in np.linspace(y0, y1, 40):
            if any(math.hypot(y - a, z - b) < s.arch + 0.05 for a, b in s.axles):
                if run[-1]: run.append([])
            else: run[-1].append(y)
        for ys in run:
            if len(ys) < 3: continue
            ys = np.linspace(ys[0], ys[-1], 3 + int((ys[-1] - ys[0]) * 3))
            for k in (1, -1): s.add(tube([s.side(y, z, k, 0.004) for y in ys], [r * 0.4, r, r, r, r, r * 0.4], 6), c)

    def wipers(s, z, y, L=0.42):
        for x in (0.3, -0.22):
            a = V(x, y + 0.02, z); pts = [];
            for t in np.linspace(0, 1, 6): pts.append(s.front(x + L * t, z + 0.015 + 0.05 * t, 0.012))
            s.add(tube(pts, 0.007, 5), DARK)

    def pipe(s, x, z, r=0.032):
        y = s.back(x, z + 0.1)[1]; s.add(xf(lathe([(r * 0.7, 0.02), (r * 0.78, 0.0), (r, 0.0), (r, 0.22), (r * 0.7, 0.24)], 16), (x, y - 0.05, z), rot(-90, 0, 0)), CHROME)

    def aerial(s, x, y):
        p = V(*s.top(x, y)); s.add(tube(spline([p, p + V(0, -0.05, 0.28), p + V(0, -0.16, 0.55)], 4), [0.008, 0.005, 0.004], 5), DARK); s.add(sphere(p + V(0, -0.165, 0.57), 0.028, 8, 12), "#ff9a3a")

    def done(s): return prop(s.m)


def sill(bm, z, mat=4): paintcut(bm, (0, 0, z), (0, 0, -1), lambda c: c.z < z + 0.25, mat)


def hatch():
    """The Guppy: a round little town car."""
    R = 0.35; ax = [(1.08, R), (-1.06, R)]; b = hull([(-1.85, 0.72), (-1.6, 0.86), (-1.0, 0.93), (0, 0.93), (0.75, 0.91), (1.25, 0.86), (1.6, 0.76), (1.85, 0.64)], 3.5, 0.8, 0.2, rt=0.2, crown=0.05, bulge=0.2, bow=0.24, nose=0.24, tail=0.22)
    b = arches(b, ax, 0.43, 0.3, 0.8); sill(b, 0.29)
    c = cabin((0.84, 0.99, 1.47, 1.54), (0.92, -1.62, 0.77), (0.3, -1.2, 0.62), [0, 0.05, 0.28, 0.5, 0.56, 0.76, 0.95, 1], [(1, 3), (4, 6)], crown=0.14, rc=(0.3, 0.26), bow=(0.14, 0.1), second=True)
    s = Car("TCarHatch", b, c, R, ax, 0.7, (0.12, 0.12)); s.lips(0.43); s.bumper(0.4); s.bumper(0.42, front=False); s.round_light(0.52, 0.68, 0.135, 0.75, "#fff3cf"); s.grin(0.545, 0.27, 0.04, 0.035, 1)
    s.round_light(0.56, 0.7, 0.075, 0.7, RED, False, front=False); s.plate(0.6); s.door(-0.36, 0.72, 0.36, 0.95); s.mirror(0.62, 0.95); s.wipers(0.99, 0.9); s.pipe(0.45, 0.24); s.strip(-1.35, 1.35, 0.7, CHROME, 0.01); s.aerial(-0.35, -1.0)
    for k in (1, -1): s.add(sphere(V(*s.front(k * 0.6, 0.5, 0.0)), (0.05, 0.03, 0.03), 7, 12), AMBER, 0.5)
    return s.done()


def sedan():
    """The Barracuda: long bonnet, chrome, small fins."""
    R = 0.335; ax = [(1.36, R), (-1.32, R)]; b = hull([(-2.2, 0.78), (-2.0, 0.86), (-1.3, 0.88), (-0.6, 0.9), (0.6, 0.9), (1.2, 0.86), (1.8, 0.82), (2.2, 0.76)], 4.4, 0.85, 0.22, rt=0.13, crown=0.05, bulge=0.13, bow=0.16, nose=0.15, tail=0.14)
    b = arches(b, ax, 0.415, 0.3, 0.86); sill(b, 0.31)
    c = cabin((0.82, 0.95, 1.4, 1.46), (0.86, -1.44, 0.8), (0.2, -0.92, 0.63), [0, 0.04, 0.25, 0.47, 0.52, 0.72, 0.93, 1], [(1, 3), (4, 6)], crown=0.1, rc=(0.24, 0.24), bow=(0.13, 0.1))
    s = Car("TCarSedan", b, c, R, ax, 0.76); s.lips(0.415); s.bumper(0.42, 0.085); s.bumper(0.43, 0.085, front=False); s.round_light(0.6, 0.66, 0.115, 0.75, "#fff3cf"); s.grin(0.605, 0.36, 0.062, 0.03, 3)
    for k in (1, -1):
        p = V(*s.back(k * 0.6, 0.67)); s.add(block(p + V(0, -0.005, 0), (0.16, 0.022, 0.06), 0.018), CHROME); s.add(block(p + V(0, -0.02, 0), (0.142, 0.022, 0.044), 0.014), RED, 0.7); s.add(block(p + V(-k * 0.1, -0.028, 0), (0.035, 0.022, 0.05), 0.01), "#ffe9c4", 0.4)
        f = [V(*s.top(k * 0.74, y, 0.0)) for y in (-1.35, -1.6, -1.85, -2.08)]; s.add(tube(spline([p + V(0, 0, h) for p, h in zip(f, (-0.02, 0.02, 0.055, 0.06))], 4), [0.02, 0.034, 0.042, 0.036], 9), KEY)
    s.plate(0.66); s.door(-0.24, 0.66, 0.38, 0.91); s.door(-1.0, -0.26, 0.38, 0.91); s.mirror(0.6, 0.91); s.wipers(0.95, 0.8); s.pipe(-0.5, 0.26); s.strip(-1.95, 1.95, 0.665, CHROME, 0.013)
    p = V(*s.top(0, 1.95, 0.0)); s.add(sphere(p + V(0, 0, 0.03), (0.018, 0.075, 0.028), 8, 12), CHROME); s.add(leaf([p + V(0, -0.05, 0.03), p + V(0, -0.1, 0.05), p + V(0, -0.15, 0.09)], 0.04, 0.006, (1, 0, 0)), CHROME)
    return s.done()


def pickup():
    """The Mudskipper: high, square, an open bed."""
    R = 0.42; ax = [(1.52, R), (-1.42, R)]; b = hull([(-2.5, 1.06), (-1.5, 1.08), (-0.4, 1.08), (0.9, 1.08), (1.6, 1.04), (2.1, 1.0), (2.45, 0.92)], 4.9, 0.88, 0.36, rt=0.1, crown=0.03, bulge=0.1, bow=0.12, nose=0.14, tail=0.06)
    b = arches(b, ax, 0.52, 0.29, 0.89); cut = bmesh.new(); bmesh.ops.create_cube(cut, size=2)
    for v in cut.verts: v.co = Vector((v.co.x * 0.62, -1.47 + v.co.y * 0.9, 1.02 + v.co.z * 0.3))
    bmesh.ops.bevel(cut, geom=cut.edges[:], offset=0.04, segments=2, affect='EDGES'); [setattr(f, "material_index", 4) for f in cut.faces]
    me, mc = bpy.data.meshes.new("a"), bpy.data.meshes.new("b"); [(x.materials.append(None)) for _ in MATS for x in (me, mc)]; b.to_mesh(me); cut.to_mesh(mc); oa, oc = bpy.data.objects.new("a", me), bpy.data.objects.new("b", mc); [bpy.context.scene.collection.objects.link(o) for o in (oa, oc)]
    m = oa.modifiers.new("c", 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = oc; m.solver = 'EXACT'; m.material_mode = 'INDEX'; ev = oa.evaluated_get(bpy.context.evaluated_depsgraph_get()); b.free(); b = bmesh.new(); b.from_mesh(ev.to_mesh()); ev.to_mesh_clear(); [bpy.data.objects.remove(o) for o in (oa, oc)]; sill(b, 0.47)
    c = cabin((1.0, 1.15, 1.65, 1.72), (1.0, -0.5, 0.82), (0.44, -0.42, 0.68), [0, 0.08, 0.5, 0.86, 1], [(1, 3)], crown=0.1, rc=(0.2, 0.18), bow=(0.1, 0.03))
    s = Car("TCarPickup", b, c, R, ax, 0.8, (0.2, 0.3)); s.lips(0.52, DARK, 0.04); s.bumper(0.56, 0.1, 0.06, c="#5b616d"); s.bumper(0.58, 0.09, 0.05, front=False, c="#5b616d"); s.round_light(0.63, 0.82, 0.12, 0.75, "#fff3cf"); s.grin(0.78, 0.38, 0.085, 0.02, 3)
    for k in (1, -1):
        p = V(*s.back(k * 0.72, 0.83)); s.add(block(p + V(0, 0.0, 0), (0.07, 0.022, 0.13), 0.02), CHROME); s.add(block(p + V(0, -0.012, 0.03), (0.052, 0.022, 0.075), 0.016), RED, 0.7); s.add(block(p + V(0, -0.012, -0.08), (0.052, 0.022, 0.026), 0.012), AMBER, 0.5)
        s.add(tube(spline([V(*s.top(k * 0.76, y, 0.018)) for y in (-0.62, -1.4, -2.3)], 5), 0.026, 8), CHROME)
        s.add(tube(spline([V(k * 0.68, -0.62, 1.05), V(k * 0.68, -0.62, 1.5), V(k * 0.5, -0.62, 1.68), V(0, -0.62, 1.7)], 5), 0.032, 9), "#5b616d")
        s.add(sphere(V(k * 0.32, -0.6, 1.76), (0.075, 0.05, 0.075), 8, 14), "#fff3cf", 0.6)
    s.plate(0.72); s.door(-0.32, 0.8, 0.54, 1.08); s.mirror(0.7, 1.1, DARK); s.wipers(1.15, 0.95); s.pipe(0.55, 0.4, 0.04); s.strip(-2.25, 2.2, 0.8, CHROME, 0.013)
    for i in range(5): s.add(block((-0.44 + 0.22 * i, -1.47, 0.735), (0.02, 0.86, 0.012), 0.006), "#3a3d47")
    return s.done()


def van():
    """The Whale: a bus of the old kind, two colours and a V on its nose."""
    R = 0.35; W = 0.87; ax = [(1.38, R), (-1.3, R)]; b = hull([(-2.3, 0.98), (-2.0, 1.02), (0, 1.02), (1.9, 1.02), (2.3, 0.98)], 4.55, W, 0.24, rt=0.03, crown=0.0, bulge=0.1, bow=0.2, nose=0.2, tail=0.16)
    b = arches(b, ax, 0.43, 0.3, 0.88); sill(b, 0.33)
    for k in (1, -1): paintcut(b, (0, 0, 0.5), (-k * 0.5, 0, 1), lambda c, k=k: c.y > 1.72 and c.x * k > 0, 1)
    c = cabin((0.98, 1.16, 1.67, 1.76), (2.2, -2.2, W + 0.005), (1.72, -2.02, 0.74), [0, 0.03, 0.12, 0.23, 0.27, 0.36, 0.46, 0.5, 0.6, 0.7, 0.74, 0.85, 0.96, 1], [(1, 3), (4, 6), (7, 9), (10, 12)], crown=0.2, rc=(0.34, 0.32), bow=(0.16, 0.08), belly=0.07)
    for f in c.faces:
        if f.material_index == 0: f.material_index = 1
    s = Car("TCarVan", b, c, R, ax, 0.77); s.lips(0.43); s.bumper(0.42, 0.08, c=CREAM); s.bumper(0.43, 0.08, front=False, c=CREAM); s.round_light(0.55, 0.74, 0.13, 0.75, "#fff3cf"); p = V(*s.front(0, 0.84)); s.add(xf(lathe([(0.14, -0.02), (0.15, 0.012), (0.135, 0.024), (0.12, 0.016), (0.0006, 0.018)], 28), p, rot(-90, 0, 0)), CHROME)
    s.add(xf(sphere((0, 0, 0), (0.07, 0.014, 0.045), 8, 14), p + V(0.012, 0.022, 0)), "#2f8fb0"); s.add(xf(leaf([(0, 0, 0), (0, 0, 0.03), (0, 0, 0.06)], 0.045, 0.008, (0, 1, 0), 0, [0.25, 0.7, 1.0]), p + V(-0.045, 0.024, 0), rot(0, -90, 0)), "#2f8fb0")
    for k in (1, -1): p = V(*s.back(k * 0.66, 0.74)); s.add(block(p, (0.055, 0.03, 0.12), 0.03), CHROME); s.add(block(p + V(0, -0.012, 0.03), (0.04, 0.03, 0.07), 0.026), RED, 0.7); s.add(block(p + V(0, -0.018, -0.073), (0.04, 0.03, 0.028), 0.02), AMBER, 0.5); s.add(sphere(V(*s.front(k * 0.6, 0.95)), (0.055, 0.028, 0.032), 7, 12), AMBER, 0.5)
    s.strip(-2.02, 1.78, 1.0, CHROME, 0.014); s.door(0.8, 1.86, 0.4, 1.0, True); s.door(-0.72, 0.78, 0.4, 1.0, True); s.plate(0.62); s.mirror(1.86, 1.12); s.wipers(1.2, 2.1); s.pipe(0.5, 0.26)
    for k in (1, -1): pts = [V(*s.front(x, 0.5 + 0.5 * abs(x), 0.004)) for x in np.linspace(0.0, k * 0.8, 12)]; s.add(tube(pts, 0.011, 7), CHROME)
    return s.done()


# ---------------------------------------------------------------- wheels (axle x, radius 1, half as wide as high)
def turned(prof, nv=20): return xf(lathe(prof, nv), (0, 0, 0), rot(0, 90, 0))


def face(prof, nv=16):
    """A dished ring or plate that looks up (+z), whichever way its profile runs (lathe only knows closed bodies)."""
    P, T, N = lathe(prof, nv); a = P[T]
    if np.sum(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0])[:, 2]) < 0: T = T[:, ::-1].copy(); N = -N
    return P, T, N


def wheel():
    m = Model("TWheelCar"); w = 0.3; m.add(turned([(0.6, -w * 0.9), (0.88, -w), (0.97, -w * 0.8), (1.0, -w * 0.4), (1.0, w * 0.4), (0.97, w * 0.8), (0.88, w), (0.6, w * 0.9)], 22), "#26272e")
    for s in (1, -1):
        flat = lambda prof: xf(face(prof), (0, 0, 0), rot(0, 90 * s, 0)); m.add(flat([(0.8, w * 0.98), (0.79, w * 1.03), (0.66, w * 1.02), (0.64, w * 0.985)]), CREAM); m.add(flat([(0.64, w * 0.96), (0.6, w * 0.8), (0.48, w * 0.72), (0.42, w * 1.0), (0.26, w * 1.22), (0.0008, w * 1.3)]), CHROME)
        for i in range(6): a = i / 6 * 2 * math.pi; m.add(xf(sphere((0, 0, 0), (0.03, 0.07, 0.07), 4, 6), (s * w * 0.77, math.cos(a) * 0.54, math.sin(a) * 0.54)), "#4a505c")
        m.add(xf(sphere((0, 0, 0), (0.05, 0.12, 0.12), 4, 10), (s * w * 1.26, 0, 0)), "#e2544a")
    return prop(m)


def wheel2():
    m = Model("TWheelTruck"); w = 0.34; m.add(turned([(0.55, -w * 0.9), (0.86, -w), (0.95, -w * 0.86), (0.97, -w * 0.5), (0.97, w * 0.5), (0.95, w * 0.86), (0.86, w), (0.55, w * 0.9)], 22), "#26272e")
    for i in range(11):
        a = i / 11 * 2 * math.pi
        for s in (1, -1): b = a + s * 0.14; m.add(block((s * w * 0.52, math.cos(b) * 0.955, math.sin(b) * 0.955), (w * 0.42, 0.05, 0.095), 0, rot(math.degrees(b), 0, 0)), "#2f3138")
    for s in (1, -1):
        m.add(xf(face([(0.62, w * 0.98), (0.6, w * 1.03), (0.56, w * 0.95), (0.52, w * 0.6), (0.3, w * 0.62), (0.24, w * 1.0), (0.0008, w * 1.05)], 16), (0, 0, 0), rot(0, 90 * s, 0)), "#d3d8df")
        for i in range(5): a = i / 5 * 2 * math.pi + 0.3; m.add(xf(sphere((0, 0, 0), (0.05, 0.085, 0.085), 4, 6), (s * w * 0.62, math.cos(a) * 0.41, math.sin(a) * 0.41)), "#3a3d47")
    return prop(m)


# ---------------------------------------------------------------- what stands on a roof or lies in a bed (origin = there)
def words(text, size, depth=0.006):
    """Letters as a mesh, upright, readable from the front (+y)."""
    cu = bpy.data.curves.new("w", 'FONT'); cu.body = text; cu.size = size; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.extrude = depth; cu.resolution_u = 3; o = bpy.data.objects.new("w", cu); bpy.context.scene.collection.objects.link(o)
    ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); bm = bmesh.new(); bm.from_mesh(ev.to_mesh()); ev.to_mesh_clear(); bpy.data.objects.remove(o); bpy.data.curves.remove(cu); p = from_bm(bm); return xf(p, (0, 0, 0), np.array([[-1, 0, 0], [0, 0, 1], [0, 1, 0]], float))


def taxi():
    m = Model("TRoofTaxi"); m.add(block((0, 0, 0.02), (0.34, 0.12, 0.022), 0.012), DARK); m.add(block((0, 0, 0.14), (0.31, 0.085, 0.1), 0.05), "#ffe27a", glow=0.45)
    for s in (1, -1): R = rot(0, 0, 0) if s > 0 else rot(0, 0, 180); m.add(xf(words("TAXI", 0.2, 0.004), V(0, s * 0.087, 0.14), R), "#23252d")
    return prop(m)


def police():
    m = Model("TRoofLights"); m.add(block((0, 0, 0.03), (0.52, 0.09, 0.028), 0.014), "#3a3f4b")
    for s, c in ((1, "#ff3434"), (-1, "#3a78ff")): m.add(block((s * 0.32, 0, 0.105), (0.18, 0.085, 0.055), 0.04), c, glow=0.7)
    m.add(lathe([(0.075, 0.05), (0.08, 0.06), (0.05, 0.13), (0.09, 0.17), (0.0008, 0.175)], 20), CHROME); return prop(m)


def cone():
    m = Model("TRoofCone"); m.add(lathe([(0.0008, 0.0), (0.2, 0.0), (0.2, 0.03), (0.06, 0.04), (0.055, 0.08)], 24), CHROME)
    prof = [(0.05, 0.06), (0.12, 0.2), (0.2, 0.36), (0.28, 0.52), (0.3, 0.55), (0.3, 0.6), (0.24, 0.61)]; m.add(lathe(prof, 28), "#e0a050")
    for i in range(10): a = i / 10 * 2 * math.pi; [m.add(tube([(math.cos(a + d * t) * (0.055 + 0.23 * t), math.sin(a + d * t) * (0.055 + 0.23 * t), 0.07 + 0.46 * t) for t in np.linspace(0, 1, 5)], 0.0085, 3), "#b87830") for d in (0.7, -0.7)]
    b = Body(); b.ell((0, 0, 0.7), (0.3, 0.3, 0.2), 0.06); [b.ell((math.cos(a) * 0.23, math.sin(a) * 0.23, 0.62), (0.1, 0.1, 0.08), 0.05) for a in np.arange(7) / 7 * 6.283]; b.ell((0.02, 0, 0.9), (0.21, 0.21, 0.17), 0.05); b.ell((0.0, 0.01, 1.06), (0.12, 0.12, 0.12), 0.05); b.ell((0.03, 0.02, 1.19), (0.05, 0.05, 0.08), 0.05)
    m.body(b, lambda P, N, *_: mix(full("#ffa9c6", P), "#fff4e2", sstep(0.8, 0.83, P[:, 2] + 0.02 * np.sin(np.arctan2(P[:, 1], P[:, 0]) * 6))), 0.022, 1500); m.add(sphere((0.1, 0.05, 1.18), 0.06, 9, 14), "#e03038"); rnd = np.random.default_rng(4)
    for i in range(18):
        a, h = rnd.uniform(0, 6.283), rnd.uniform(0.84, 1.02); d = V(math.cos(a), math.sin(a), (h - 0.9) * 2.2); d /= np.linalg.norm(d); p = V(0.02, 0, 0.9) + d * V(0.212, 0.212, 0.172); t = np.cross(d, rnd.normal(size=3)); t /= np.linalg.norm(t); m.add(tube([p - t * 0.02, p + t * 0.02], 0.008, 3), ["#4ac0e8", "#ffd23f", "#7a5af0", "#5ac878"][i % 4])
    return prop(m)


def rack(m, y0=-0.55, y1=0.55, w=0.5, h=0.07):
    for y in (y0, y1): m.add(tube(spline([(-w, y, 0.0), (-w, y, h), (w, y, h), (w, y, 0.0)], 3) if False else [(-w, y, -0.03), (-w * 0.99, y, h * 0.8), (-w * 0.94, y, h), (w * 0.94, y, h), (w * 0.99, y, h * 0.8), (w, y, -0.03)], 0.016, 8), "#5b616d")


def boards():
    m = Model("TRoofBoards"); rack(m)
    for x, c, c2, L, a in ((0.21, "#ff7a5a", "#fff4e2", 1.12, 1.5), (-0.23, "#35b8b0", "#ffd23f", 1.02, -2)):
        t = np.linspace(-1, 1, 25); wd = 0.21 * (1 - np.abs(t) ** 2.6) ** 0.62 * (1 - 0.12 * t); P = []; n = len(t)
        S = [(-1, 0), (-0.8, 0.024), (-0.35, 0.033), (0, 0.036), (0.35, 0.033), (0.8, 0.024), (1, 0), (0.8, -0.02), (0.3, -0.026), (-0.3, -0.026), (-0.8, -0.02)]
        for i in range(n): P += [(sx * wd[i], t[i] * L, sz * (0.35 + 0.65 * (1 - abs(t[i]) ** 6)) + 0.07 * max(0, t[i]) ** 3) for sx, sz in S]
        P = np.array(P); T = grid_tris(n, len(S), True); N = normals(P, T); T = T if (N * (P - P.mean(0)))[:, 2].sum() > 0 else T[:, ::-1]; N = normals(P, T); pt = lambda Q, _N, c=c, c2=c2, x=x: mix(full(c, Q), c2, np.maximum((np.abs(Q[:, 0] - x) < 0.028) * 1.0, (np.abs(Q[:, 1] - 0.62) < 0.07) * 1.0))
        m.add(xf((P, T, N), (x, 0, 0.125), rot(0, 0, a)), pt); m.add(leaf([(x, -L * 0.82, 0.15), (x, -L * 0.87, 0.21), (x, -L * 0.94, 0.28)], 0.05, 0.007, (1, 0, 0), 0, [1, 0.8, 0.2]), "#2c3350")
    for y in (-0.55, 0.55): m.add(tube([(-0.46, y, 0.09), (-0.4, y, 0.165), (0.38, y, 0.168), (0.46, y, 0.09)], 0.011, 6), "#2c3350")
    return prop(m)


def luggage():
    m = Model("TRoofLuggage"); rack(m, -0.42, 0.42, 0.48); [m.add(block((x, 0, 0.082), (0.018, 0.56, 0.012), 0.005), "#b08050") for x in (-0.36, -0.18, 0, 0.18, 0.36)]
    def case(c, h, col, band, a=0): R = rot(0, 0, a); m.add(block(c, h, 0.03, R), col); [m.add(xf(block((0, dy * h[1], 0), (h[0] * 1.02, 0.016, h[2] * 1.03), 0.008), c, R), band) for dy in (-0.55, 0.55)]; m.add(xf(tube(spline([(-0.05, h[1], 0), (-0.045, h[1] + 0.03, 0), (0.045, h[1] + 0.03, 0), (0.05, h[1], 0)], 3), 0.009, 6), c, R), "#3a2a20")
    case(V(0.2, -0.12, 0.19), (0.24, 0.34, 0.095), "#c8623a", "#7a3420", 3); case(V(-0.24, 0.12, 0.165), (0.17, 0.27, 0.07), "#3f7f9a", "#235064", -5); case(V(-0.22, 0.1, 0.285), (0.14, 0.2, 0.05), "#e8c468", "#9a7a30", 8)
    m.add(lathe([(0.0008, 0.0), (0.14, 0.0), (0.15, 0.015), (0.15, 0.03), (0.09, 0.035), (0.08, 0.1), (0.06, 0.125), (0.0008, 0.13)], 24, (0.2, -0.1, 0.285)), "#f0dcae"); m.add(lathe([(0.0905, 0.034), (0.094, 0.036), (0.09, 0.056), (0.086, 0.058)], 24, (0.2, -0.1, 0.285)), "#d8484a"); return prop(m)


def cargo():
    """In the pickup's bed: a crate, a bag and a fish tank somebody is taking home."""
    m = Model("TBedLoad")
    def crate(c, h, a):
        R = rot(0, 0, a); q = lambda p, e, col: m.add(xf(block(p, e, 0), c, R), col); q((0, 0, 0), (h[0] * 0.94, h[1] * 0.94, h[2] * 0.95), "#8a6236")
        for z in (-0.66, 0, 0.66):
            for s in (1, -1): q((s * h[0], 0, z * h[2]), (0.012, h[1], h[2] * 0.27), "#c8964e"); q((0, s * h[1], z * h[2]), (h[0], 0.012, h[2] * 0.27), "#c8964e")
        for sx in (1, -1): [q((sx * h[0], sy * h[1], 0), (0.03, 0.03, h[2] * 1.02), "#a87838") for sy in (1, -1)]
        for i in range(4): q(((-0.75 + 0.5 * i) * h[0], 0, h[2]), (h[0] * 0.21, h[1] * 1.0, 0.012), "#d4a45a")
    crate(V(0.3, 0.5, 0.21), (0.27, 0.27, 0.21), 6); crate(V(-0.34, 0.56, 0.16), (0.21, 0.2, 0.16), -9)
    w = V(-0.1, -0.24, 0.25); m.add(block(w - V(0, 0, 0.235), (0.42, 0.24, 0.018), 0.01), DARK); m.add(block(w - V(0, 0, 0.17), (0.395, 0.215, 0.045), 0.01), "#e2c488"); m.add(block(w + V(0, 0, 0.0), (0.395, 0.215, 0.13), 0.01), "#6ecbe8", glow=0.12); m.add(block(w + V(0, 0, 0.215), (0.42, 0.24, 0.022), 0.01), DARK)
    for sx in (1, -1): [m.add(block(w + V(sx * 0.4, sy * 0.222, 0), (0.014, 0.014, 0.22), 0.004), "#dff2f8") for sy in (1, -1)]
    for x, z, k in ((0.14, 0.03, 1), (-0.17, -0.03, -1)):
        for sy in (1, -1): p = w + V(x, sy * 0.218, z); m.add(sphere(p, (0.07, 0.008, 0.042), 8, 14), "#ff8a2a"); m.add(xf(leaf([(0, 0, 0), (0, 0, 0.03), (0, 0, 0.06)], 0.045, 0.006, (0, 1, 0), 0, [0.2, 0.7, 1.0]), p - V(k * 0.055, 0, 0), rot(0, -90 * k, 0)), "#ff8a2a"); m.add(sphere(p + V(k * 0.035, sy * 0.006, 0.012), (0.01, 0.005, 0.01), 5, 8), "#17171d")
    m.add(sphere((0.42, -0.35, 0.14), (0.16, 0.2, 0.14), 10, 16), "#d8c49a"); m.add(sphere((0.42, -0.35, 0.28), (0.05, 0.05, 0.05), 7, 10), "#b89a5a"); return prop(m)


# ---------------------------------------------------------------- the sign at the shop's door
FISH = [(0.31, 0.01), (0.26, 0.085), (0.15, 0.142), (0.0, 0.158), (-0.13, 0.132), (-0.225, 0.075), (-0.285, 0.1), (-0.345, 0.15), (-0.362, 0.13), (-0.332, 0.05), (-0.325, 0.0), (-0.335, -0.055), (-0.362, -0.13), (-0.34, -0.148), (-0.28, -0.1), (-0.225, -0.075), (-0.13, -0.132), (0.0, -0.158), (0.15, -0.142), (0.26, -0.085)]


def slab(s, y0, y1, c, bev=0.006):
    """The fish outline as a plate between y0 and y1 (s = its size)."""
    pts = spline([(x, 0, z) for x, z in FISH + FISH[:1]], 4)[:-1]; bm = bmesh.new(); a = [bm.verts.new((p[0] * s + c[0], y0, p[2] * s * (1.0 if s == 1 else 1.0) + c[1])) for p in pts]; f = bm.faces.new(a); bmesh.ops.recalc_face_normals(bm, faces=[f])
    g = bmesh.ops.extrude_face_region(bm, geom=[f])["geom"]; bmesh.ops.translate(bm, vec=(0, y1 - y0, 0), verts=[v for v in g if isinstance(v, bmesh.types.BMVert)]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if bev: bmesh.ops.bevel(bm, geom=[e for e in bm.edges if abs(e.verts[0].co.y - e.verts[1].co.y) < 1e-6 and e.is_manifold and e.calc_face_angle(0) > 0.6], offset=bev, segments=2, affect='EDGES')
    return from_bm(bm, crease=0.75)


def sign():
    """Hangs from its nail at the origin; OPEN looks to +y (the fish is awake), CLOSED to -y (asleep). The words are put on in the game."""
    m = Model("TShopSign"); c = (0.0, -0.262); m.add(slab(1.0, -0.014, 0.014, c), "#f0c860"); m.add(slab(0.925, 0.012, 0.021, c, 0.004), "#1f9a94"); m.add(slab(0.925, -0.021, -0.012, c, 0.004), "#d8574a")
    for s in (1, -1): m.add(tube(spline([(0.0, 0, 0.004), (s * 0.07, 0, -0.05), (s * 0.145, 0, -0.128)], 4), 0.0055, 6), "#8a6236"); m.add(xf(lathe([(0.012, -0.018), (0.016, 0.0), (0.012, 0.018)], 14), (s * 0.145, 0, -0.135), rot(-90, 0, 0)), "#c69a3a")
    e = V(0.215, 0, c[1] + 0.035)
    m.add(xf(sphere((0, 0, 0), (0.033, 0.008, 0.033), 8, 18), e + V(0, 0.021, 0)), "#ffffff"); m.add(sphere(e + V(0.007, 0.027, 0.0), (0.017, 0.006, 0.017), 7, 14), "#17171d"); m.add(sphere(e + V(0.012, 0.032, 0.007), (0.005, 0.003, 0.005), 5, 8), "#ffffff")
    m.add(tube(spline([e + V(-0.032, -0.023, 0.004), e + V(-0.012, -0.024, -0.012), e + V(0.012, -0.024, -0.012), e + V(0.032, -0.023, 0.004)], 4), 0.0055, 6), "#fff6e0")
    for y in (0.0225, -0.0225): m.add(tube(spline([V(0.292, y, c[1] - 0.035), V(0.262, y, c[1] - 0.05), V(0.235, y, c[1] - 0.045 if y > 0 else c[1] - 0.052)], 4), 0.0045, 6), "#fff6e0"); [m.add(tube([V(-0.255, y, c[1] + d * 0.35), V(-0.318, y, c[1] + d)], [0.0055, 0.003], 6), "#fff6e0") for d in (0.085, 0.0, -0.085)]
    return prop(m)


def nail(): m = Model("TSignNail"); m.add(xf(lathe([(0.007, 0.0), (0.007, 0.045), (0.02, 0.046), (0.022, 0.052), (0.016, 0.06), (0.0008, 0.063)], 16), (0, 0, 0), rot(-90, 0, 0)), "#c6ccd5"); return prop(m)


def neon():
    """OPEN in glass tubes, with a wave under it. Read from outside (+y): letters run from +x to -x."""
    m = Model("TNeonOpen"); pink, blue = "#ff4f86", "#35d6e8"; h = 0.13; w = 0.085; x0 = 0.36
    L = dict(O=[[(w * math.cos(a), h * math.sin(a)) for a in np.linspace(0.5 * math.pi, 2.42 * math.pi, 22)]], P=[[(-w, -h), (-w, h), (0.02, h), (w * 0.9, h * 0.72), (w * 0.9, h * 0.28), (0.02, 0.0), (-w * 0.7, 0.0)]], E=[[(w * 0.85, h), (-w, h), (-w, -h), (w * 0.85, -h)], [(-w * 0.8, 0), (w * 0.6, 0)]], N=[[(-w, -h), (-w, h), (w, -h), (w, h)]])
    for i, ch in enumerate("OPEN"):
        for st in L[ch]:
            q = [];
            for a, b in zip(st, st[1:]): q += [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for t in (0.08, 0.5, 0.92)] if ch != "O" else [a]
            q = st if ch == "O" else [st[0]] + q + [st[-1]]; P = [V(x0 - 0.24 * i - u, 0, v) for u, v in q]; m.add(tube(P, 0.0175, 8), pink, glow=0.92); [m.add(sphere(p, 0.021, 6, 9), "#3a3f4b") for p in (P[0], P[-1])]
    m.add(tube([V(x, 0, -0.215 + 0.022 * math.sin(x * 26)) for x in np.linspace(-0.47, 0.47, 40)], 0.015, 8), blue, glow=0.92)
    for z in (0.09, -0.09): m.add(tube([(-0.5, -0.03, z), (0.5, -0.03, z)], 0.007, 6), "#3a3f4b")
    for s in (1, -1): m.add(tube([(s * 0.48, -0.03, -0.12), (s * 0.48, -0.03, 0.62)], 0.0045, 5), "#3a3f4b")
    return prop(m)


# ---------------------------------------------------------------- only to look at: with wheels and paint
def look(fn, paint, second, wheel_fn, w, extra=None, at=None):
    was = Model; made = []

    class Shown(Model):
        def __init__(self, name): super().__init__("ZLook" + name); made.append(self)
    g = globals(); g["Model"] = Shown; keep = g["prop"]; g["prop"] = lambda m, *a: m
    try:
        car = fn(); wh = wheel_fn(); ex = extra() if extra else None
    finally: g["Model"] = was; g["prop"] = keep
    R, ax, tr = LAST
    for y, z in ax:
        for k in (1, -1): [car.pieces.append({**q, "m": xf(q["m"], (k * tr, y, z), None, (R * w, R, R))}) for q in wh.pieces]
    if ex: car.pieces += [{**q, "m": xf(q["m"], at)} for q in ex.pieces]
    for q in car.pieces:
        c = q["paint"]
        if isinstance(c, str) and c in (KEY, KEY2): q["paint"] = paint if c == KEY else second
        elif isinstance(c, tuple) and c[1] == 0: q["paint"] = tuple(hexc(paint) * c[0])
    return prop(car)


def look0(): return look(hatch, "#3a7ae0", "#f4f2ec", wheel, 1)
def look1(): return look(sedan, "#f2c43a", "#f2c43a", wheel, 1, taxi, V(0, -0.3, 1.56))
def look2(): return look(pickup, "#4ab07a", "#4ab07a", wheel2, 1, cargo, V(0, -1.45, 0.75))
def look3(): return look(van, "#ff8a3a", "#f6efdf", wheel, 1, boards, V(0, -0.2, 1.97))
