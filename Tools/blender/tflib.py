"""Tank Flippers modelling kit for Blender (run through the Blender MCP, see README.md).

Organic bodies are smooth-blended volumes (OpenVDB), cleaned up as a mesh, painted into a texture,
rigged with an armature and written both into the .blend and into Resources/Terra/*.bytes + *.png.
Blender space: +Y = forward, +Z = up, X = right. Unity gets (x, z, y).
"""
import bpy, bmesh, math, os, struct, zlib
import numpy as np
import openvdb as vdb
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "TankFlippers", "Resources", "Terra")
SHOTS = os.path.join(ROOT, "Tools", "out", "blender", "shots")
os.makedirs(OUT, exist_ok=True)

def V(*a): return np.array(a, dtype=np.float64)
def hexc(h):
    h = h.lstrip("#"); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def lerp(a, b, t):
    t = np.asarray(t)
    if np.ndim(a) and np.shape(a)[-1] == 3 or np.ndim(b) and np.shape(b)[-1] == 3: t = t[..., None] if t.ndim else t
    return a + (b - a) * t
def sstep(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def to_lin(c): c = np.asarray(c); return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)

# ---------------------------------------------------------------- noise
def _h(ix, iy, iz, s):
    n = (ix.astype(np.int64) * 374761393 + iy.astype(np.int64) * 668265263 + iz.astype(np.int64) * 2147483647 + s * 1274126177) & 0xffffffff
    n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff; n = ((n ^ (n >> 16)) * 2246822519) & 0xffffffff
    return ((n ^ (n >> 15)) & 0xffffff) / 0xffffff
def noise(P, f=1.0, seed=0):
    p = np.asarray(P) * f; i = np.floor(p).astype(np.int64); q = p - i; q = q * q * (3 - 2 * q); r = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (q[..., 0] if dx else 1 - q[..., 0]) * (q[..., 1] if dy else 1 - q[..., 1]) * (q[..., 2] if dz else 1 - q[..., 2])
                r = r + w * _h(i[..., 0] + dx, i[..., 1] + dy, i[..., 2] + dz, seed)
    return r
def fbm(P, f=1.0, seed=0, o=3):
    r = 0; a = 0.5; t = 0
    for k in range(o): r = r + a * noise(P, f * 2 ** k, seed + k * 7); t += a; a *= 0.5
    return r / t
def cells(P, f=1.0, seed=0, jit=0.85):
    """Worley: distance to the nearest and second nearest point, random value of the nearest cell."""
    p = np.asarray(P) * f; i = np.floor(p).astype(np.int64)
    d1 = np.full(p.shape[:-1], 9.0); d2 = d1.copy(); idv = np.zeros_like(d1)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                a, b, c = i[..., 0] + dx, i[..., 1] + dy, i[..., 2] + dz
                q = np.stack([a + 0.5 + (_h(a, b, c, seed) - 0.5) * jit, b + 0.5 + (_h(a, b, c, seed + 1) - 0.5) * jit, c + 0.5 + (_h(a, b, c, seed + 2) - 0.5) * jit], -1)
                d = np.linalg.norm(q - p, axis=-1); n = d < d1
                d2 = np.where(n, d1, np.minimum(d2, d)); idv = np.where(n, _h(a, b, c, seed + 3), idv); d1 = np.where(n, d, d1)
    return d1, d2, idv

# ---------------------------------------------------------------- volumes
def rot(rx=0, ry=0, rz=0): return np.array(Matrix.Rotation(math.radians(rz), 3, 'Z') @ Matrix.Rotation(math.radians(ry), 3, 'Y') @ Matrix.Rotation(math.radians(rx), 3, 'X'))
def segdist(P, a, b):
    ab = b - a; t = np.clip(((P - a) @ ab) / max(ab @ ab, 1e-12), 0, 1); return np.linalg.norm(P - a - t[..., None] * ab, axis=-1), t

class Body:
    """A soup of soft primitives. k = how far a part melts into the rest, tag = name for the painter, bones = who moves it."""
    def __init__(s): s.parts = []; s.bones = []; s.extra = []; s.noise = None; s.rings = None
    def _add(s, fn, lo, hi, k, tag, bones, cut=False): s.parts.append(dict(fn=fn, lo=np.array(lo), hi=np.array(hi), k=k, tag=tag, bones=bones, cut=cut))
    def ell(s, c, r, k=0.03, tag="body", bones=None, R=None, cut=False, sym=False):
        c = V(*c); r = V(*(r if np.ndim(r) else (r, r, r))); M = np.eye(3) if R is None else R
        def fn(P, c=c, M=M, r=r):
            q = (P - c) @ M; k0 = np.linalg.norm(q / r, axis=-1); k1 = np.linalg.norm(q / (r * r), axis=-1); return k0 * (k0 - 1) / np.maximum(k1, 1e-9)
        m = r.max(); s._add(fn, c - m, c + m, k, tag, _side(bones, "L" if sym else None), cut)
        if sym:
            F = np.diag([-1., 1, 1]); s.ell((-c[0], c[1], c[2]), r, k, tag, _side(bones, "R"), F @ M @ F, cut)
    def chain(s, pts, rad, k=0.03, tag="body", bones=None, cut=False, sym=False, flat=None):
        """Round cones through the points. flat = (axis, factor): squash the section along a world axis."""
        pts = [V(*p) for p in pts]; rad = list(rad) if np.ndim(rad) else [rad] * len(pts)
        ax, fa = flat if flat else (None, 1)
        def fn(P, pts=pts, rad=rad):
            d = None; S = np.ones(3)
            if ax is not None: S[ax] = 1 / fa
            for a, b, ra, rb in zip(pts[:-1], pts[1:], rad[:-1], rad[1:]):
                q = P
                if ax is not None:
                    q = P.copy(); ab = b - a; t = np.clip(((P - a) @ ab) / max(ab @ ab, 1e-12), 0, 1); mid = a[ax] + ab[ax] * t; q[..., ax] = mid + (P[..., ax] - mid) * S[ax]
                e, t = segdist(q, a, b); e = e - (ra + (rb - ra) * t); d = e if d is None else np.minimum(d, e)
            return d
        A = np.array(pts); m = max(rad) * max(1, fa); s._add(fn, A.min(0) - m, A.max(0) + m, k, tag, _side(bones, "L" if sym else None), cut)
        if sym: s.chain([(-p[0], p[1], p[2]) for p in pts], rad, k, tag, _side(bones, "R"), cut, False, flat)
    def curve(s, pts, rad, n=10, **kw):
        P = spline(pts, n); R = np.interp(np.linspace(0, 1, len(P)), np.linspace(0, 1, len(rad)), rad); s.chain([tuple(p) for p in P], list(R), **kw)
    def box(s, c, h, rd=0.01, k=0.0, tag="body", bones=None, R=None, cut=False):
        c = V(*c); h = V(*h); M = np.eye(3) if R is None else R
        def fn(P):
            q = np.abs((P - c) @ M) - h + rd; return np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - rd
        m = np.linalg.norm(h); s._add(fn, c - m, c + m, k, tag, bones, cut)
    def fn(s, f, lo, hi, k=0.0, tag="body", bones=None, cut=False): s._add(f, lo, hi, k, tag, bones, cut)
    def bone(s, name, parent, a, b, sym=False):
        if sym:
            s.bone(_n(name, "L"), _n(parent, "L") if parent and "*" in parent else parent, a, b)
            s.bone(_n(name, "R"), _n(parent, "R") if parent and "*" in parent else parent, (-a[0], a[1], a[2]), (-b[0], b[1], b[2])); return
        s.bones.append((name, parent, V(*a), V(*b)))
    # ---- evaluation
    def dist(s, P, each=False):
        D = np.full(P.shape[:-1], 9.0); E = []
        for p in s.parts:
            d = p["fn"](P)
            if p["cut"]: D = smax(D, -d, p["k"]); E.append(np.full(D.shape, 9.0)); continue
            E.append(d); D = smin(D, d, p["k"])
        if s.noise is not None: D = D + s.noise(P)
        return (D, np.stack(E, -1)) if each else D
    def grid(s, vox, pad=0.04):
        lo = np.min([p["lo"] for p in s.parts if not p["cut"]], 0) - pad; hi = np.max([p["hi"] for p in s.parts if not p["cut"]], 0) + pad
        n = np.ceil((hi - lo) / vox).astype(int) + 1
        X = [lo[i] + np.arange(n[i]) * vox for i in range(3)]; D = np.full(n, 9.0, dtype=np.float64)
        for p in s.parts:
            m = p["k"] + pad; a = np.clip(np.floor((p["lo"] - m - lo) / vox).astype(int), 0, n - 1); b = np.clip(np.ceil((p["hi"] + m - lo) / vox).astype(int) + 1, 1, n)
            G = np.stack(np.meshgrid(X[0][a[0]:b[0]], X[1][a[1]:b[1]], X[2][a[2]:b[2]], indexing="ij"), -1); d = p["fn"](G); sl = tuple(slice(a[i], b[i]) for i in range(3))
            D[sl] = smax(D[sl], -d, p["k"]) if p["cut"] else smin(D[sl], d, p["k"])
        if s.noise is not None:
            G = np.stack(np.meshgrid(*X, indexing="ij"), -1); near = np.abs(D) < vox * 8; D[near] += s.noise(G[near])
        return lo, D
    def mesh(s, vox=0.01, tris=5000, soft=1.0, smooth=2):
        """-> verts, tris, normals (from the volume's gradient, so a light mesh still shades smoothly)"""
        lo, D = s.grid(vox); g = vdb.FloatGrid(9.0); g.copyFromArray(np.clip(D, -vox * 6, vox * 6).astype(np.float32)); p, q = g.convertToQuads(isovalue=0.0)
        p = p * vox + lo; me = bpy.data.meshes.new("tmp"); me.from_pydata(p.tolist(), [], q.tolist()); me.update()
        ob = bpy.data.objects.new("tmp", me); bpy.context.scene.collection.objects.link(ob)
        if smooth: m = ob.modifiers.new("s", "SMOOTH"); m.iterations = smooth; m.factor = 0.5
        nt = len(q) * 2
        if nt > tris: m = ob.modifiers.new("d", "DECIMATE"); m.ratio = tris / nt
        m = ob.modifiers.new("t", "TRIANGULATE"); dg = bpy.context.evaluated_depsgraph_get(); ev = ob.evaluated_get(dg); m2 = ev.to_mesh()
        P = np.empty(len(m2.vertices) * 3); m2.vertices.foreach_get("co", P); P = P.reshape(-1, 3); T = np.empty(len(m2.polygons) * 3, dtype=np.int32); m2.loops.foreach_get("vertex_index", T); T = T.reshape(-1, 3)
        ev.to_mesh_clear(); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
        if s.rings: # a long body that bends: cut a ring every so often, or the flat belly keeps huge triangles that can't follow a curve
            y0, y1, step = s.rings; bm = bmesh.new(); vs = [bm.verts.new(v) for v in P.tolist()]
            for t in T.tolist():
                try: bm.faces.new([vs[i] for i in t])
                except ValueError: pass
            for y in np.arange(y0 + step * 0.5, y1, step): bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=step * 0.12, plane_co=(0, float(y), 0), plane_no=(0, 1, 0))
            bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.verts.index_update(); P = np.array([v.co[:] for v in bm.verts]); T = np.array([[v.index for v in f.verts] for f in bm.faces], dtype=np.int32); bm.free()
        N = s.grad(P, vox * soft)
        # winding: outward
        fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); flip = (fn * (N[T].sum(1))).sum(-1) < 0
        if flip.mean() > 0.5: T = T[:, ::-1].copy()
        return P, T, N
    def snap(s, p, n=8):
        """The skin point nearest to p, and its normal: seat for spikes, horns, hats."""
        p = V(*p)[None]
        for _ in range(n): p = p - s.dist(p)[:, None] * s.grad(p, 0.004) * 0.9
        return p[0], s.grad(p, 0.006)[0]
    def grad(s, P, e):
        N = np.stack([s.dist(P + V(*(e if j == i else 0 for j in range(3)))) - s.dist(P - V(*(e if j == i else 0 for j in range(3)))) for i in range(3)], -1); return N / np.maximum(np.linalg.norm(N, axis=-1, keepdims=True), 1e-9)

def _n(b, side): return b.replace("*", side)
def _side(b, side):
    if b is None or side is None: return b
    return [_n(x, side) for x in ([b] if isinstance(b, str) else b)]
def smin(a, b, k):
    if k <= 1e-6: return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * h * k / 6
def smax(a, b, k): return -smin(-a, -b, k)
def spline(pts, n=10):
    P = np.array(pts, float); Q = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); out = []
    for i in range(1, len(Q) - 2):
        t = np.linspace(0, 1, n, endpoint=False)[:, None]; a, b, c, d = Q[i - 1:i + 3]
        out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.vstack(out + [P[-1:]])

# ---------------------------------------------------------------- plain mesh pieces (P, T, N, tag)
def grid_tris(nu, nv, wrap=False):
    T = []
    for i in range(nu - 1):
        for j in range(nv if wrap else nv - 1):
            a, b, c, d = i * nv + j, (i + 1) * nv + j, (i + 1) * nv + (j + 1) % nv, i * nv + (j + 1) % nv; T += [(a, b, c), (a, c, d)]
    return np.array(T, dtype=np.int32)
def normals(P, T):
    f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); N = np.zeros_like(P)
    for i in range(3): np.add.at(N, T[:, i], f)
    return N / np.maximum(np.linalg.norm(N, axis=-1, keepdims=True), 1e-12)
def sphere(c, r, nu=10, nv=14, R=None):
    c = V(*c); r = V(*(r if np.ndim(r) else (r, r, r))); u = np.linspace(0, np.pi, nu); v = np.linspace(0, 2 * np.pi, nv, endpoint=False)
    U, W = np.meshgrid(u, v, indexing="ij"); D = np.stack([np.sin(U) * np.cos(W), np.sin(U) * np.sin(W), np.cos(U)], -1).reshape(-1, 3); T = grid_tris(nu, nv, True)[:, ::-1].copy()
    P = D * r; N = D / r; N /= np.linalg.norm(N, axis=-1, keepdims=True)
    if R is not None: P = P @ R.T; N = N @ R.T
    a = P[T]; ar = np.linalg.norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]), axis=-1); T = T[ar > 1e-12]; T = _out(P, T, N)
    return P + c, T, N
def _out(P, T, N):
    f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); bad = (f * N[T].sum(1)).sum(-1) < 0; T = T.copy(); T[bad] = T[bad][:, ::-1]; return T
def tube(pts, rad, nv=8, flat=1.0, up=(0, 0, 1), cap=True, twist=0.0):
    """Sweep along points; flat squashes the section along the frame's second axis."""
    C = np.array(pts, float); n = len(C); R = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(rad)), rad) if np.ndim(rad) else np.full(n, float(rad))
    d = np.gradient(C, axis=0); d /= np.maximum(np.linalg.norm(d, axis=-1, keepdims=True), 1e-9); u = V(*up); P = []; N = []; px = None
    for i in range(n):
        x = np.cross(d[i], u) if px is None else px - d[i] * (px @ d[i]); l = np.linalg.norm(x)
        x = np.cross(d[i], V(1, 0, 0.01)) if l < 1e-6 else x; x /= np.linalg.norm(x); px = x; y = np.cross(x, d[i]); a = np.linspace(0, 2 * np.pi, nv, endpoint=False) + twist * i / n
        P.append(C[i] + (np.cos(a)[:, None] * x + np.sin(a)[:, None] * y * flat) * R[i]); nn = np.cos(a)[:, None] * x * flat + np.sin(a)[:, None] * y; N.append(nn / np.linalg.norm(nn, axis=-1, keepdims=True))
    P = np.vstack(P); N = np.vstack(N); T = grid_tris(n, nv, True)
    if cap:
        b = len(P); P = np.vstack([P, C[:1], C[-1:]]); N = np.vstack([N, -d[:1], d[-1:]])
        T = np.vstack([T, [(b, j, (j + 1) % nv) for j in range(nv)], [(b + 1, (n - 1) * nv + (j + 1) % nv, (n - 1) * nv + j) for j in range(nv)]])
    return P, _out(P, T.astype(np.int32), N), N
def thorn(b, p, L, r, lean=(0, 0, 0), nv=6, sink=0.25):
    """A cone standing on the skin of volume b, leaning by `lean`."""
    o, n = b.snap(p); d = n + V(*lean); d /= np.linalg.norm(d); return cone(o - d * r * sink * 2, o + d * L, r, nv)
def cone(a, b, r, nv=7, bend=None):
    a, b = V(*a), V(*b); pts = [a, (a + b) / 2 + (V(*bend) if bend is not None else 0), b]; return tube(spline(pts, 3), [r, r * 0.62, r * 0.06], nv)
def leaf(pts, width, thick=0.004, up=(0, 0, 1), fold=0.25, prof=None, nu=9, wave=0.0):
    """A closed leaf along a midrib: two skins that meet at the rim. fold = V-shape of the blade."""
    C = spline(pts, max(2, nu // max(1, len(pts) - 1))); n = len(C); t = np.linspace(0, 1, n); w = width * (np.sin(np.pi * np.clip(t * 0.93 + 0.07, 0, 1)) ** 0.8 if prof is None else np.interp(t, np.linspace(0, 1, len(prof)), prof))
    d = np.gradient(C, axis=0); d /= np.linalg.norm(d, axis=-1, keepdims=True); u = V(*up); x = np.cross(d, u); l = np.linalg.norm(x, axis=-1, keepdims=True); x = np.where(l < 1e-5, V(1, 0, 0), x / np.maximum(l, 1e-9)); nrm = np.cross(x, d)
    S = np.array([-1, -0.5, 0, 0.5, 1.0]); top = []; bot = []
    for s in S:
        rim = 1 - abs(s) ** 2; o = C + x * (w * s)[:, None] + nrm * ((abs(s) * fold) * w + wave * width * np.sin(t * 9 + s * 2) * abs(s))[:, None]; top.append(o + nrm * thick * rim); bot.append(o - nrm * thick * rim)
    A = np.stack(top, 1); B = np.stack(bot, 1); m = len(S); P = np.vstack([A.reshape(-1, 3), B.reshape(-1, 3)]); T0 = grid_tris(n, m); T = np.vstack([T0, T0[:, ::-1] + n * m]); Na = normals(A.reshape(-1, 3), T0)
    if (Na * np.repeat(nrm, m, 0)).sum() < 0: Na = -Na; T = T[:, ::-1]
    return P, T.astype(np.int32), np.vstack([Na, -Na])
def lathe(prof, nv=16, c=(0, 0, 0)):
    """Turn a profile [(radius, z)...] round the z axis. It may run up or down: the faces always look outwards (check_out.py)."""
    pr = np.array(prof, float); a = np.linspace(0, 2 * np.pi, nv, endpoint=False); P = np.stack([pr[:, 0:1] * np.cos(a), pr[:, 0:1] * np.sin(a), np.repeat(pr[:, 1:2], nv, 1)], -1).reshape(-1, 3) + V(*c)
    T = grid_tris(len(pr), nv, True); r, z = pr.T
    if np.sum(np.diff(z) * (r[1:] ** 2 + r[1:] * r[:-1] + r[:-1] ** 2)) > 0: T = T[:, ::-1].copy()  # (or the game shows the inside of every cup)
    a3 = P[T]; T = T[np.linalg.norm(np.cross(a3[:, 1] - a3[:, 0], a3[:, 2] - a3[:, 0]), axis=-1) > 1e-12]; N = normals(P, T); return P, T, N
def rbox(c, h, b=0.004, R=None):
    """Bevelled box: flat faces with a chamfer (hard edges stay crisp)."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2); [setattr(v, "co", Vector((v.co.x * h[0], v.co.y * h[1], v.co.z * h[2]))) for v in bm.verts]
    if b > 0: bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(b, min(h) * 0.9), segments=2, profile=0.6, affect='EDGES')
    return from_bm(bm, c, R)
def from_bm(bm, c=(0, 0, 0), R=None, crease=0.6):
    """Split at sharp edges so faces stay flat."""
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.normal_update(); P = []; N = []; T = []
    for f in bm.faces:
        for l in f.loops:
            n = Vector((0, 0, 0)); [n.__iadd__(g.normal * g.calc_area()) for g in l.vert.link_faces if g.normal.dot(f.normal) > crease]; P.append(l.vert.co[:]); N.append(n.normalized()[:])
        T.append((len(P) - 3, len(P) - 2, len(P) - 1))
    bm.free(); P = np.array(P); N = np.array(N); T = np.array(T, dtype=np.int32)
    K = np.round(np.hstack([P, N]) * 1e4).astype(np.int64); _, ix, inv = np.unique(K, axis=0, return_index=True, return_inverse=True); P, N, T = P[ix], N[ix], inv.reshape(-1)[T]
    if R is not None: P = P @ R.T; N = N @ R.T
    return P + V(*c), T.astype(np.int32), N
def xf(m, pos=(0, 0, 0), R=None, s=1.0):
    P, T, N = m; S = V(*(s if np.ndim(s) else (s, s, s))); P = P * S; N = N / S; N = N / np.linalg.norm(N, axis=-1, keepdims=True)
    if R is not None: P = P @ R.T; N = N @ R.T
    return P + V(*pos), T, N
def merge(ms):
    P = []; T = []; N = []; b = 0
    for p, t, n in ms: P.append(p); T.append(t + b); N.append(n); b += len(p)
    return np.vstack(P), np.vstack(T), np.vstack(N)

# ---------------------------------------------------------------- assembling, painting, rigging
class Model:
    """Collects painted pieces. paint = sRGB triple / hex, or a function f(P, N) -> (n,3) sRGB."""
    def __init__(s, name): s.name = name; s.pieces = []; s.bones = []
    def add(s, m, paint, bones=None, glow=0.0, tag="", tip=None, chain=False): s.pieces.append(dict(m=m, paint=paint, bones=bones, glow=glow, tag=tag, tip=tip, body=None, chain=chain)); return s
    def body(s, b, paint, vox=0.01, tris=5000, soft=1.0, smooth=2, glow=0.0):
        """paint(P, N, part) gets the tag index per point: use b.is_(part, 'leg')."""
        m = b.mesh(vox, tris, soft, smooth); s.pieces.append(dict(m=m, paint=paint, bones=None, glow=glow, tag="", tip=None, body=b)); s.bones += [x for x in b.bones if x[0] not in [y[0] for y in s.bones]]; return s
    def flat(s, k=0.35):
        """Vertex colours (props): one colour per vertex, linear, with a touch of occlusion from the volume."""
        PP, TT, NN, CC = [], [], [], []; b = 0
        for q in s.pieces:
            P, T, N = q["m"]; C = eval_paint(q, P, N); A = np.full(len(P), 1 - q["glow"])
            if q["tip"] is not None: A = np.clip(1 - q["tip"](P), 0, 1)
            PP.append(P); TT.append(T + b); NN.append(N); CC.append(np.hstack([np.clip(to_lin(C), 0, 1), A[:, None]])); b += len(P)
        return np.vstack(PP), np.vstack(TT), np.vstack(NN), np.vstack(CC)

def tags(b, E):
    names = []; ids = np.zeros(E.shape[-1], int)
    for i, p in enumerate(b.parts):
        if p["tag"] not in names: names.append(p["tag"])
        ids[i] = names.index(p["tag"])
    return names, ids[np.argmin(E, -1)]
class Part:
    def __init__(s, names, idx, E, b): s.names = names; s.idx = idx; s.E = E; s.b = b
    def is_(s, *t): return np.isin(s.idx, [s.names.index(x) for x in t if x in s.names]).astype(float)
    def d(s, tag): return np.min(s.E[..., [i for i, p in enumerate(s.b.parts) if p["tag"] == tag]], -1)
def eval_paint(q, P, N):
    f = q["paint"]; b = q["body"]
    if isinstance(f, str): return np.tile(hexc(f), (len(P), 1))
    if isinstance(f, np.ndarray) and f.shape == P.shape: return np.clip(f, 0, 1)
    if not callable(f): return np.tile(np.asarray(f, float), (len(P), 1))
    if b is None: return np.clip(f(P, N), 0, 1)
    D, E = b.dist(P, True); nm, ix = tags(b, E); C = np.clip(f(P, N, Part(nm, ix, E, b)), 0, 1)
    ao = 1.0
    for h in (0.02, 0.05): ao = ao * (0.72 + 0.28 * np.clip(b.dist(P + N * h) / h, 0, 1))
    return C * (0.45 + 0.55 * ao)[:, None]

def weights(model, P, q):
    """Per vertex: up to four bones."""
    names = [b[0] for b in model.bones]; W = np.zeros((len(P), len(names)))
    if q["body"] is None:
        bl = q["bones"] or [names[0]]; bl = [bl] if isinstance(bl, str) else bl
        if q.get("chain"): # a long chain: blend linearly from joint middle to joint middle
            ix = [names.index(b) for b in bl]; mid = np.array([(model.bones[i][2] + model.bones[i][3])[1] / 2 for i in ix]); o = np.argsort(mid); t = np.interp(P[:, 1], mid[o], np.arange(len(o))); a = np.clip(np.floor(t).astype(int), 0, len(o) - 2); u = np.clip(t - a, 0, 1); r = np.arange(len(P)); I = np.array(ix)[o]; W[r, I[a]] += 1 - u; W[r, I[a + 1]] += u
        else:
            for b in bl: i = names.index(b); d, _ = segdist(P, model.bones[i][2], model.bones[i][3]); W[:, i] = 1 / (d + 1e-3) ** 4
    else:
        D, E = q["body"].dist(P, True); m = E.min(-1, keepdims=True); PW = np.exp(-(E - m) / 0.012); PW /= PW.sum(-1, keepdims=True)
        for k, part in enumerate(q["body"].parts):
            if part["cut"]: continue
            bl = part["bones"] or [names[0]]; bl = [bl] if isinstance(bl, str) else bl; w = np.zeros((len(P), len(bl))); 
            if len(bl) > 9: # a snake: blend linearly along y from bone middle to bone middle
                mid = np.array([(model.bones[names.index(b)][2] + model.bones[names.index(b)][3])[1] / 2 for b in bl]); o = np.argsort(mid); t = np.interp(P[:, 1], mid[o], np.arange(len(o))); a = np.clip(np.floor(t).astype(int), 0, len(o) - 2); u = np.clip(t - a, 0, 1); r = np.arange(len(P)); w[r, o[a]] += 1 - u; w[r, o[a + 1]] += u
            else:
                for j, b in enumerate(bl): i = names.index(b); d, _ = segdist(P, model.bones[i][2], model.bones[i][3]); w[:, j] = 1 / (d + 1e-3) ** 5
            w /= w.sum(-1, keepdims=True)
            for j, b in enumerate(bl): W[:, names.index(b)] += w[:, j] * PW[:, k]
        T = q["m"][1]
        for _ in range(3): # a little smoothing over the surface
            S = W.copy(); c = np.ones(len(P))
            for a, b in ((0, 1), (1, 2), (2, 0)): np.add.at(S, T[:, a], W[T[:, b]]); np.add.at(S, T[:, b], W[T[:, a]]); np.add.at(c, T[:, a], 1); np.add.at(c, T[:, b], 1)
            W = S / c[:, None]
    W /= W.sum(-1, keepdims=True); ix = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, ix, 1); w /= w.sum(-1, keepdims=True); 
    if ix.shape[1] < 4: ix = np.pad(ix, ((0, 0), (0, 4 - ix.shape[1]))); w = np.pad(w, ((0, 0), (0, 4 - w.shape[1])))
    return ix, w

def deselect():
    bpy.context.view_layer.update()
    for o in list(bpy.context.view_layer.objects):
        if o: o.select_set(False)

def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for c in (bpy.data.meshes, bpy.data.armatures, bpy.data.materials, bpy.data.images, bpy.data.cameras, bpy.data.lights):
        for x in list(c):
            if x.users == 0: c.remove(x)
def drop(name):
    for o in [o for o in bpy.data.objects if o.name == name or o.name.startswith(name + "_") and o.get("tf") == name]: bpy.data.objects.remove(o)
    for c in (bpy.data.meshes, bpy.data.armatures, bpy.data.materials):
        for x in [x for x in c if x.users == 0]: c.remove(x)

def make_obj(name, P, T, N, col=None, uv=None, img=None, kind="prop", srgb=False):
    drop(name); me = bpy.data.meshes.new(name); me.from_pydata(P.tolist(), [], T.tolist()); me.update(); me.polygons.foreach_set("use_smooth", np.ones(len(T), bool)); me.normals_split_custom_set_from_vertices(N.tolist())
    mat = bpy.data.materials.new(name); mat.use_nodes = True; nt = mat.node_tree; bs = nt.nodes["Principled BSDF"]; bs.inputs["Roughness"].default_value = 0.75
    if col is not None:
        a = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.hstack([(to_lin(col[:, :3]) if srgb else col[:, :3]), np.ones((len(col), 1))]).astype(np.float32).ravel()); n = nt.nodes.new("ShaderNodeVertexColor"); n.layer_name = "Col"; nt.links.new(n.outputs[0], bs.inputs[0])
    if uv is not None:
        l = me.uv_layers.new(name="UV"); l.data.foreach_set("uv", uv[T.ravel()].astype(np.float32).ravel())
        if img is not None: n = nt.nodes.new("ShaderNodeTexImage"); n.image = img; nt.links.new(n.outputs[0], bs.inputs[0])
    me.materials.append(mat); ob = bpy.data.objects.new(name, me); ob["tf"] = name; col_ = bpy.data.collections.get(kind) or bpy.data.collections.new(kind)
    if kind not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col_)
    col_.objects.link(ob); return ob

def unwrap(P, T, angle=60, margin=0.006):
    """Smart UV project; splits vertices along the seams. -> remap (new vertex -> old), T, uv"""
    me = bpy.data.meshes.new("uv"); me.from_pydata(P.tolist(), [], T.tolist()); me.update(); ob = bpy.data.objects.new("uv", me); bpy.context.scene.collection.objects.link(ob)
    deselect()
    bpy.context.view_layer.objects.active = ob; ob.select_set(True); me.uv_layers.new(name="UV"); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(angle), island_margin=margin, area_weight=0.2); bpy.ops.object.mode_set(mode='OBJECT')
    U = np.empty(len(T) * 6, dtype=np.float32); ob.data.uv_layers[0].data.foreach_get("uv", U); U = U.reshape(-1, 2); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    K = np.hstack([T.reshape(-1, 1).astype(np.int64), np.round(U * 16384).astype(np.int64)]); K, ix, inv = np.unique(K, axis=0, return_index=True, return_inverse=True)
    return K[:, 0].astype(int), inv.reshape(-1, 3).astype(np.int32), U[ix].astype(np.float64)

def bake(size, uv, T, attrs):
    """Rasterise per-vertex attributes into the atlas. -> mask, arrays"""
    M = np.zeros((size, size), bool); O = [np.zeros((size, size, a.shape[1])) for a in attrs]; X = uv * size - 0.5
    for t in T:
        a, b, c = X[t]; x0 = max(int(min(a[0], b[0], c[0]) - 1), 0); x1 = min(int(max(a[0], b[0], c[0]) + 2), size - 1); y0 = max(int(min(a[1], b[1], c[1]) - 1), 0); y1 = min(int(max(a[1], b[1], c[1]) + 2), size - 1)
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-9: continue
        gx = np.arange(x0, x1 + 1); gy = np.arange(y0, y1 + 1)[:, None]; u = ((b[1] - c[1]) * (gx - c[0]) + (c[0] - b[0]) * (gy - c[1])) / den; v = ((c[1] - a[1]) * (gx - c[0]) + (a[0] - c[0]) * (gy - c[1])) / den; w = 1 - u - v; e = -0.75 / max(math.sqrt(abs(den)), 1)
        k = (u >= e) & (v >= e) & (w >= e)
        if not k.any(): continue
        sl = (slice(y0, y1 + 1), slice(x0, x1 + 1)); inside = (u >= 0) & (v >= 0) & (w >= 0); k &= inside | ~M[sl]; M[sl] |= k
        for o, at in zip(O, attrs): o[sl][k] = (u[..., None] * at[t[0]] + v[..., None] * at[t[1]] + w[..., None] * at[t[2]])[k]
    return M, O
def dilate(img, M, n=6):
    M = M.copy()
    for _ in range(n):
        S = np.zeros_like(img); c = np.zeros(M.shape)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): m = np.roll(M, (dy, dx), (0, 1)); S += np.roll(img, (dy, dx), (0, 1)) * m[..., None]; c += m
        k = ~M & (c > 0); img[k] = S[k] / c[k][:, None]; M |= k
    img[~M] = img[M].mean(0); return img
def png(path, img):
    """8-bit sRGB PNG; row 0 of img = bottom."""
    a = (np.clip(img[::-1], 0, 1) * 255 + 0.5).astype(np.uint8); h, w = a.shape[:2]; raw = b"".join(b"\0" + a[y].tobytes() for y in range(h))
    ck = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + ck(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + ck(b"IDAT", zlib.compress(raw, 9)) + ck(b"IEND", b""))

def write(name, P, T, N, C=None, UV=None, bones=None, BI=None, BW=None):
    """Resources/Terra/<name>.bytes, read by Art/Kit/BlendArt.cs."""
    P, N = P[:, [0, 2, 1]], N[:, [0, 2, 1]]; n = len(P); f = (1 if C is not None else 0) | (2 if UV is not None else 0) | (4 if bones else 0)
    b = [b"TFM1", struct.pack("<BII", f, n, len(T)), P.astype("<f4").tobytes(), np.clip(np.round(N * 127), -127, 127).astype("i1").tobytes()]
    if C is not None: b.append((np.clip(C, 0, 1) * 255 + 0.5).astype("u1").tobytes())
    if UV is not None: b.append(UV.astype("<f4").tobytes())
    b.append(T.astype("<u2" if n < 65535 else "<u4").tobytes())
    if bones:
        nm = [x[0] for x in bones]; b.append(struct.pack("<B", len(bones)))
        for x in bones:
            s = x[0].encode(); b.append(struct.pack("<B", len(s)) + s + struct.pack("<b6f", nm.index(x[1]) if x[1] else -1, x[2][0], x[2][2], x[2][1], x[3][0], x[3][2], x[3][1]))
        q = np.round(BW * 255).astype(int); q[:, 0] += 255 - q.sum(1); b.append(BI.astype("u1").tobytes()); b.append(np.clip(q, 0, 255).astype("u1").tobytes())
    open(os.path.join(OUT, name + ".bytes"), "wb").write(b"".join(b))

def prop(model, kind="prop"):
    """Static vertex-coloured model."""
    P, T, N, C = model.flat(); write(model.name, P, T, N, C); return make_obj(model.name, P, T, N, C, kind=kind), len(P), len(T)

def critter(model, skins, size=512, kind="critter"):
    """Rigged, textured. skins = {suffix: {piece tag or index: paint}} ('' = the painted-on look)."""
    P, T, N = merge([q["m"] for q in model.pieces]); BI = []; BW = []; src = []
    for i, q in enumerate(model.pieces):
        a, w = weights(model, q["m"][0], q); BI.append(a); BW.append(w); src.append(np.full(len(q["m"][0]), i))
    BI = np.vstack(BI); BW = np.vstack(BW); src = np.concatenate(src); re, T2, uv = unwrap(P, T); P2, N2, s2 = P[re], N[re], src[re]
    glow = np.array([q["glow"] for q in model.pieces])[s2]; C = np.hstack([np.ones((len(P2), 3)), 1 - glow[:, None]])
    M, (Pt, Nt, St) = bake(size, uv, T2, [P2, N2, s2[:, None].astype(float)]); Nt /= np.maximum(np.linalg.norm(Nt, axis=-1, keepdims=True), 1e-9); St = np.round(St[..., 0]).astype(int); ob = None
    for suf, over in skins.items():
        img = np.zeros((size, size, 3))
        for i, q in enumerate(model.pieces):
            k = M & (St == i)
            if not k.any(): continue
            r = dict(q); 
            if over and (q["tag"] in over or i in over): r["paint"] = over.get(q["tag"], over.get(i))
            elif over and i == 0 and "body" in over: r["paint"] = over["body"]
            img[k] = eval_paint(r, Pt[k], Nt[k])
        img = dilate(img, M); nm = model.name + ("_" + suf if suf else ""); png(os.path.join(OUT, nm + ".png"), img)
        if suf == "":
            old = bpy.data.images.get(nm)
            if old: bpy.data.images.remove(old)
            im = bpy.data.images.new(nm, size, size); im.pixels.foreach_set(np.dstack([img, np.ones((size, size))]).astype(np.float32).ravel()); im.pack(); ob = make_obj(model.name, P2, T2, N2, None, uv, im, kind)
        else:
            old = bpy.data.images.get(nm)
            if old: bpy.data.images.remove(old)
            im = bpy.data.images.new(nm, size, size); im.pixels.foreach_set(np.dstack([img, np.ones((size, size))]).astype(np.float32).ravel()); im.pack(); im.use_fake_user = True
    write(model.name, P2, T2, N2, C, uv, model.bones, BI[re], BW[re]); rig(ob, model, BI[re], BW[re]); return ob, len(P2), len(T2)

def rig(ob, model, BI, BW):
    ar = bpy.data.armatures.new(ob.name + "_rig"); ao = bpy.data.objects.new(ob.name + "_rig", ar); ao["tf"] = ob.name; ob.users_collection[0].objects.link(ao); ao.show_in_front = True
    deselect()
    bpy.context.view_layer.objects.active = ao; ao.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
    for n, p, a, b in model.bones:
        e = ar.edit_bones.new(n); e.head = a; e.tail = b if np.linalg.norm(b - a) > 1e-4 else b + V(0, 0, 0.01)
        if p: e.parent = ar.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT'); vg = [ob.vertex_groups.new(name=x[0]) for x in model.bones]
    for j in range(4):
        for g in range(len(vg)):
            k = np.nonzero((BI[:, j] == g) & (BW[:, j] > 0.004))[0]
            for w in np.unique(np.round(BW[k, j], 2)): vg[g].add(k[np.round(BW[k, j], 2) == w].tolist(), float(w), 'ADD')
    m = ob.modifiers.new("rig", "ARMATURE"); m.object = ao; ob.parent = ao

# ---------------------------------------------------------------- looking at it
def shot(names, file, views=((38, 24), (90, 6), (90, 89), (8, 8)), res=(1900, 420), gap=1.12, bg="#cfe6ea", zoom=1.0):
    """Every model in several views (yaw, pitch) side by side: one picture."""
    sc = bpy.context.scene; tmp = []; W = 0; rows = [names] if isinstance(names[0], str) else names; colr = bpy.data.collections.new("shot"); sc.collection.children.link(colr); vis = {}
    for c in list(sc.collection.children):
        if c != colr: vis[c.name] = c.hide_render; c.hide_render = True
    y = 0; W = 0
    for row in rows:
        x = 0; hh = 0
        for n in row:
            src = bpy.data.objects[n]; co = np.array([v.co[:] for v in src.data.vertices]); lo, hi = co.min(0), co.max(0); c = (lo + hi) / 2
            for yaw, pit in views:
                R = np.array(Matrix.Rotation(math.radians(pit), 3, 'X') @ Matrix.Rotation(math.radians(yaw + 180), 3, 'Z')); q = (co - c) @ R.T; w = q[:, 0].max() - q[:, 0].min(); h = q[:, 2].max() - q[:, 2].min()
                o = bpy.data.objects.new("s", src.data); colr.objects.link(o); tmp.append(o); M = Matrix(R.tolist()).to_4x4(); ox = x - q[:, 0].min(); o.matrix_world = Matrix.Translation((ox, 0, y - q[:, 2].max())) @ M @ Matrix.Translation(tuple(-c)); x += w * gap + 0.02; hh = max(hh, h)
        W = max(W, x); y -= hh * gap + 0.02
    H = -y; cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; co = bpy.data.objects.new("c", cam); colr.objects.link(co); co.location = (W / 2, -8, -H / 2); co.rotation_euler = (math.pi / 2, 0, 0); asp = res[0] / res[1]; cam.ortho_scale = max(W, H * asp) * 1.02 / zoom; cam.clip_end = 50; sc.camera = co
    su = bpy.data.lights.new("l", 'SUN'); su.energy = 3.0; so = bpy.data.objects.new("l", su); colr.objects.link(so); so.rotation_euler = (math.radians(48), math.radians(12), math.radians(-25))
    w = sc.world or bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (*to_lin(hexc(bg)), 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    sc.view_settings.view_transform = 'Standard'; sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = res; sc.render.filepath = os.path.join(SHOTS, file); sc.eevee.taa_render_samples = 16; bpy.ops.render.render(write_still=True)
    for o in tmp + [co, so]: bpy.data.objects.remove(o)
    bpy.data.cameras.remove(cam); bpy.data.lights.remove(su); bpy.data.collections.remove(colr)
    for c in sc.collection.children: c.hide_render = vis.get(c.name, False)

def save(): bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "Tools", "blender", "terrarium.blend"), compress=True)

# ---------------------------------------------------------------- paint helpers
def full(c, P): return np.tile(hexc(c) if isinstance(c, str) else np.asarray(c, float), (len(P), 1))
def mix(C, c, t): return C + (full(c, C) - C) * np.clip(t, 0, 1)[:, None]
def scales(P, f, seed=1, w=0.10): d, e, i = cells(P, f, seed, 0.55); return sstep(w, 0.0, e - d), i   # 1 in the grooves between scales
def eye(center, look, iris, pupil="#0c0c10", ring="#1a1420", slit=0.0, size=0.62, white=None, gold=None, shine=(0.35, 0.55), lid=None):
    """An eyeball painter: iris disc round `look`, round or slit pupil, a hard white glint."""
    c = V(*center); l = V(*look); l = l / np.linalg.norm(l); up = V(0, 0, 1) - l * l[2]; up /= np.linalg.norm(up); si = np.cross(l, up); ir = hexc(iris); pu = hexc(pupil); rg = hexc(ring); wh = hexc(white) if white else rg
    def f(P, N, *a):
        d = P - c; d = d / np.maximum(np.linalg.norm(d, axis=-1, keepdims=True), 1e-9); z = d @ l; x = d @ si; y = d @ up; r = np.hypot(x, y) + (z < 0) * 9
        C = np.tile(wh, (len(P), 1)); C = lerp(C, np.tile(rg, (len(P), 1)), sstep(size + 0.1, size + 0.04, r))
        if lid: C = lerp(C, np.tile(hexc(lid), (len(P), 1)), sstep(size + 0.07, size + 0.11, r))
        base = np.tile(ir, (len(P), 1))
        if gold: base = lerp(base, np.tile(hexc(gold), (len(P), 1)), sstep(0.35, 0.75, noise(np.stack([np.arctan2(y, x) * 3, r * 2, r * 0], -1), 2.2, 3)))
        base = base * (1.12 - 0.3 * np.clip(r / size, 0, 1))[:, None]; C = lerp(C, base, sstep(size + 0.02, size - 0.03, r)); pr = np.hypot(x / (1 - slit * 0.82), y) if slit else r; C = lerp(C, np.tile(pu, (len(P), 1)), sstep(0.40 + slit * 0.12, 0.35 + slit * 0.12, pr))
        s = -1 if c[0] < 0 else 1; g = np.hypot(x - shine[0] * 0.55 * -s * (1 if si @ V(0, 1, 0) * s < 0 else -1), y - shine[1] * 0.55); return lerp(C, np.ones((len(P), 3)), sstep(0.17, 0.13, g + (z < 0) * 9))
    return f
