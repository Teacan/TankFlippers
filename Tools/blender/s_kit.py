"""Aquascape pieces: rocks, wood and foliage put together into one mesh per piece, with the shade of everything on everything baked in.
Pieces are built the way you look at them: x = right, y = away from you, z = up; a piece stands on z = 0, its foot goes a little deeper.
(In the game the front of a tank is +z and x runs to the left: `write2` turns everything round.)
A piece's texture coordinates say which material a triangle wears (TF_Natural.hlsl): three-sided solids 1.., solids along uv 16.., leaves 32.."""
from s_leaf import *
from tflib import _h, vdb
from mathutils.bvhtree import BVHTree

TRI = {n: 1 + i for i, n in enumerate(SOLIDS)}; ALONG = {n: 16 + i for i, n in enumerate(SOLIDS)}; LEAF = {"moss": 32, "leaf": 33, "pond": 34}
TILE_K = 5.0   # repeats per metre of the three-sided solids (_TileK)
UP = V(0, 0, 1)
def kindof(kind, cell): return kind if (kind, cell) in CELL else "pond"
def nz(a): return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-12)
def Rz(d): return rot(0, 0, d)
def col(c, n=1): """multiplier in linear light, 1 = as painted"""; return np.tile(np.asarray(c if np.ndim(c) else (c, c, c), float), (n, 1))

_geo = {}
def geo(f):
    """Unit sphere of 20 f^2 even triangles."""
    if f in _geo: return _geo[f]
    t = (1 + 5 ** 0.5) / 2; A = nz(np.array([(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)], float))
    F = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]; P = []; T = []
    for a, b, c in F:
        ix = {}; 
        for i in range(f + 1):
            for j in range(f + 1 - i): ix[i, j] = len(P); P.append(A[a] + (A[b] - A[a]) * i / f + (A[c] - A[a]) * j / f)
        for i in range(f):
            for j in range(f - i):
                T.append((ix[i, j], ix[i + 1, j], ix[i, j + 1]))
                if i + j < f - 1: T.append((ix[i + 1, j], ix[i + 1, j + 1], ix[i, j + 1]))
    P = nz(np.array(P)); K, i, inv = np.unique(np.round(P * 1e5).astype(int), axis=0, return_index=True, return_inverse=True); _geo[f] = (P[i], inv.reshape(-1)[np.array(T)].astype(np.int32)); return _geo[f]

def rock_mesh(c, r, R=None, seed=1, f=8, cuts=14, soft=0.06, rough=0.05, freq=3.0, lay=0.0, nl=7, floor=-0.012, flat=0.0):
    """A stone: a ball cut by random planes (more cuts = rounder), then roughened. lay = steps like slate, along the stone's own z. flat = how much the planes prefer its top and bottom."""
    D, T = geo(f); q = rn(seed); n = nz(q.normal(size=(cuts, 3)) * V(1, 1, 1 + flat * 3)); h = 0.72 + 0.28 * q.rand(cuts); d = np.maximum(D @ n.T, 1e-3); rr = h / d; m = rr.min(1, keepdims=True); w = np.exp(-(rr - m) / soft); s = (rr * w).sum(1) / w.sum(1); s = np.minimum(s, 1.25)
    P = D * s[:, None]; o = q.rand(3) * 50; P = P + nz(P) * ((fbm(P + o, freq, seed, 4) - 0.5) * 2 * rough * 1.6)[:, None]
    if lay: z = P[:, 2] * nl; st = np.floor(z); a = _h(st.astype(int), 0 * st.astype(int), 0 * st.astype(int), seed); e = noise(P * V(1, 1, 0) + st[:, None] * 7, 2.2, seed + 3); P[:, :2] *= (1 - lay * 0.5 + lay * (0.55 * a + 0.75 * e))[:, None]
    P = P * V(*(r if np.ndim(r) else (r, r, r))); 
    if R is not None: P = P @ np.asarray(R).T
    P = P + V(*c); return cut_floor(P, T, floor)
def cut_floor(P, T, floor):
    if floor is not None:
        P = P.copy(); lo = P[:, 2] < floor; P[lo, 2] = floor; T = T[~lo[T].all(1)]
    N = normals(P, T); f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); c = P[T].mean(1) - P.mean(0)
    if (f * c).sum() < 0: T = T[:, ::-1].copy(); N = -N
    return compact(P, T, N)
def compact(P, T, N): u, inv = np.unique(T, return_inverse=True); return P[u], inv.reshape(-1, 3).astype(np.int32), N[u]

class Limbs:
    """Branches and roots: polylines with a radius, each with its own frame, so that grain can run along them."""
    def __init__(s): s.L = []
    def add(s, pts, rad, n=8, wob=0.0, seed=0):
        C = spline(pts, n) if len(pts) > 2 else np.linspace(V(*pts[0]), V(*pts[1]), max(3, n)); u = np.linspace(0, 1, len(C)); R = np.interp(u, np.linspace(0, 1, len(rad)), rad)
        if wob: q = rn(seed + len(s.L) * 7).rand(3) * 9; arc = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]; C = C + np.stack([noise(np.stack([arc * 9 + q[k], 0 * arc + k * 5, 0 * arc], -1), 1.0, seed + k) - 0.5 for k in range(3)], 1) * 2 * wob * np.minimum(1, u * 4)[:, None]
        d = nz(np.gradient(C, axis=0)); x = nz(np.cross(d[0], V(0.31, 0.2, 0.93))); X = []
        for i in range(len(C)): x = nz(x - d[i] * (x @ d[i])); X.append(x)
        s.L.append(dict(C=C, R=R, X=np.array(X), D=d, s=np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))])); return s
    def par(s, P, i):
        """-> distance to the axis, radius there, way along, angle round limb i"""
        l = s.L[i]; best = np.full(len(P), 9.0); Rr = best.copy(); S = best * 0; X = np.zeros((len(P), 3)); O = X.copy(); Dd = X.copy()
        mid = (l["C"][1:] + l["C"][:-1]) / 2; near = np.linalg.norm(P[:, None, :].astype(np.float32) - mid[None].astype(np.float32), axis=2) if len(P) else np.zeros((0, len(mid))); lim = near.min(1) + np.linalg.norm(np.diff(l["C"], axis=0), axis=1).max() * 1.01 if len(P) else 0
        for a in range(len(l["C"]) - 1):
            j = np.flatnonzero(near[:, a] <= lim)
            if len(j) == 0: continue
            A, B = l["C"][a], l["C"][a + 1]; d, t = segdist(P[j], A, B); kk = d < best[j]; k = j[kk]; d = d[kk]; t = t[kk]; best[k] = d; tk = t; Rr[k] = l["R"][a] + (l["R"][a + 1] - l["R"][a]) * tk; S[k] = l["s"][a] + (l["s"][a + 1] - l["s"][a]) * tk; X[k] = l["X"][a]; Dd[k] = l["D"][a]; O[k] = A + (B - A) * tk[:, None]; continue
            k = d < best; best[k] = d[k]; tk = t[k]; Rr[k] = l["R"][a] + (l["R"][a + 1] - l["R"][a]) * tk; S[k] = l["s"][a] + (l["s"][a + 1] - l["s"][a]) * tk; X[k] = l["X"][a]; Dd[k] = l["D"][a]; O[k] = A + (B - A) * tk[:, None]
        q = P - O; Y = np.cross(Dd, X); return best, Rr, S, np.arctan2((q * Y).sum(1), (q * X).sum(1))
    def close(s, P, i, m):
        """Grid points near limb i: only blocks round its segments are looked at (the rest of the box is far away)."""
        l = s.L[i]; ax = (P[:, 0, 0, 0], P[0, :, 0, 1], P[0, 0, :, 2]); O = np.zeros(P.shape[:-1], bool)
        for a in range(len(l["C"]) - 1):
            A, B = l["C"][a], l["C"][a + 1]; r = max(l["R"][a], l["R"][a + 1]) * 1.4 + 0.012; q = tuple(slice(max(0, np.searchsorted(ax[k], min(A[k], B[k]) - r)), np.searchsorted(ax[k], max(A[k], B[k]) + r)) for k in range(3)); O[q] = True
        return O
    def body(s, k=0.012, bump=0.1, grain=(9, 2.2), knob=0.12, seed=3, twist=9.0):
        """bump, knob = depth of the grooves / the lumps as a share of the radius"""
        b = Body()
        for i, l in enumerate(s.L):
            m = l["R"].max() * 1.35 + 0.004
            def fn(P, i=i, m=m):
                sh = P.shape[:-1]; Q = P.reshape(-1, 3)
                if P.ndim == 4: near = s.close(P, i, m).ravel()
                else: near = np.ones(len(Q), bool)
                o_ = np.full(len(Q), m); Q = Q[near]
                if len(Q): d, r, S, a = s.par(Q, i); a2 = a + S * twist; c, e = np.cos(a2), np.sin(a2); g = fbm(np.stack([S * grain[0] + i * 7, c * grain[1], e * grain[1]], -1), 1.0, seed + i, 3) - 0.5; o = fbm(np.stack([S * 22 + i * 3, c * 0.8, e * 0.8], -1), 1.0, seed + 50 + i, 2) - 0.5; o_[near] = d - r * (1 + g * 2 * bump + o * 2 * knob)
                return o_.reshape(sh)
            b.fn(fn, l["C"].min(0) - m, l["C"].max(0) + m, k, "limb")
        return b

ORG = {}
class Piece:
    def __init__(s, name, seed=1): s.name = name; s.r = rn(seed); s.q = []; s.solids = []
    # one part: P, T, N, tint (n, 3), dep = how far out of the clump (0..1) or None for a solid, sway 0..1, slice, uv
    def put(s, P, T, N, sl, tint=1.0, uv=None, dep=None, sway=0.0, ao=1.0):
        n = len(P); t = tint(P, N) if callable(tint) else tint; t = np.broadcast_to(np.asarray(t, float) if np.ndim(t) else np.full(3, float(t)), (n, 3)); s.q.append(dict(P=np.asarray(P, float), T=np.asarray(T, np.int32), N=np.asarray(N, float), t=t, uv=np.zeros((n, 2)) if uv is None else uv, dep=dep, sway=np.broadcast_to(np.asarray(sway, float), n), sl=sl, ao=ao)); return len(s.q) - 1
    def solid(s, m, mat, tint=1.0): return s.put(*m, TRI[mat], tint)
    def rock(s, c, r, mat="river", rx=0, ry=0, rz=0, tint=1.0, **k): m = rock_mesh(c, r, rot(rx, ry, rz), seed=k.pop("seed", s.r.randint(1 << 30)), **k); s.solid(m, mat, tint); return m
    def shard(s, a, b, w, th, mat="shard", up=UP, tint=1.0, f=5, seed=None, floor=-0.012, taper=0.55, rough=0.08, uk=6.0):
        """A long flake from a to b whose texture runs along it."""
        a, b = V(*a), V(*b); L = np.linalg.norm(b - a); x = (b - a) / L; z = V(*up) - x * (V(*up) @ x); z = nz(z); y = np.cross(z, x); q = seed if seed is not None else s.r.randint(1 << 30); P, T, _ = rock_mesh((0, 0, 0), (1, 1, 1), None, q, f, 11, 0.05, rough, 2.6, 0.25, 5, None); P = np.sign(P) * np.abs(P) ** V(0.86, 1, 1); g = 1 - taper * sstep(-0.3, 1.0, P[:, 0]); P = P * V(L / 2, w / 2, th / 2) * np.stack([0 * g + 1, g, g], 1); arc = P[:, 0].copy(); an = np.arctan2(P[:, 2] / th, P[:, 1] / w); P = P @ np.stack([x, y, z]) + (a + b) / 2
        P, T, N = keep(P, T, floor); return s.along((P, T, N), lambda Q: (lambda l: (l[:, 0] + L / 2 + 0.05, np.arctan2(l[:, 2] / th, l[:, 1] / w)))((Q - (a + b) / 2) @ np.stack([x, y, z]).T), max(1, round(uk * (w + th) * 0.9)), uk, mat, tint)
    def along(s, m, par, turns, uk, mat, tint):
        P, T, N = m; S, A = par(P); a = A[T]; a = a[:, :1] + np.mod(a - a[:, :1] + np.pi, 2 * np.pi) - np.pi; u = S[T] * uk + s.r.rand(); v = (a / (2 * np.pi) + 1.5) * turns; K = np.stack([T.ravel(), np.round(v.ravel() * 4096).astype(np.int64)], 1); K, ix, inv = np.unique(K, axis=0, return_index=True, return_inverse=True); uv = np.stack([u.ravel()[ix], v.ravel()[ix]], 1); uv[:, 1] -= np.floor(uv[:, 1].min()); i = K[:, 0]; t = tint(P[i], N[i]) if callable(tint) else tint; s.put(P[i], inv.reshape(-1, 3), N[i], ALONG[mat], t, uv); return m
    def wood(s, L, mat="drift", tris=4000, vox=None, tint=1.0, uk=7.0, k=0.012, bump=0.1, knob=0.12, grain=(9, 2.2), seed=3, floor=-0.012, twist=9.0, smooth=1):
        b = L.body(k, bump, grain, knob, seed, twist); vox = vox or max(0.0028, min(l["R"].min() for l in L.L) * 0.55); P, T, N = b.mesh(vox, tris, 1.2, smooth); P, T, N = keep(P, T, floor, N); c = P[T].mean(1); D = np.stack([(lambda q: q[0] - q[1])(L.par(c, i)) for i in range(len(L.L))], 1); own = D.argmin(1); out = []
        for i, l in enumerate(L.L):
            k_ = own == i
            if not k_.any(): continue
            p, t, n = compact(P, T[k_], N); s.along((p, t, n), lambda Q, i=i: (lambda q: (q[2], q[3] + q[2] * twist * 0.0))(L.par(Q, i)), max(1, int(round(2 * np.pi * l["R"].mean() * uk))), uk, mat, tint)
        s.solids.append((P, T, N)); return P, T, N
    # ---- foliage
    def card(s, kind, cell, B, D, S, h, w, N, tint, dep=(0.0, 1.0), sway=0.6, bend=None, seg=1, flip=True):
        kind = kindof(kind, cell)
        """n cut-out pictures: B = foot, D = up, S = side, h, w = size, N = the clump's normal there; bend = where the tip leans to (n, 3) in shares of h"""
        n = len(B); 
        if n == 0: return
        x0, y0, x1, y1 = [q / 8 for q in CELL[(kind, cell)]]; e = 0.004; h = np.broadcast_to(h, n)[:, None]; w = np.broadcast_to(w, n)[:, None]; P = []; U = []; Q = []; A = []; W = []; fl = (s.r.rand(n) < 0.5)[:, None] if flip else np.zeros((n, 1), bool)
        for j in range(seg + 1):
            v = j / seg; c = B + D * h * v + (bend * h * v * v if bend is not None else 0)
            for k in (0, 1): P.append(c + S * w * (k - 0.5)); kk = np.where(fl, 1 - k, k); U.append(np.hstack([x0 + e + (x1 - x0 - 2 * e) * kk, np.full((n, 1), y0 + (y1 - y0 - e) * v + 0.001)])); Q.append(N); A.append(np.full(n, dep[0] + (dep[1] - dep[0]) * v)); W.append(np.full(n, sway * v))
        m = 2 * (seg + 1); f = lambda a: np.stack(a, 1).reshape((n * m,) + np.asarray(a[0]).shape[1:]); t = np.array([q for j in range(seg) for q in ((2 * j, 2 * j + 1, 2 * j + 3), (2 * j, 2 * j + 3, 2 * j + 2))]); T = (np.arange(n)[:, None, None] * m + t[None]).reshape(-1, 3); tt = np.repeat(np.broadcast_to(tint, (n, 3)), m, 0); s.put(f(P), T, f(Q), LEAF[kind], tt, f(U), f(A), f(W))
    def scatter(s, m, n, mask=None):
        """n points on a mesh, likelier where mask(P, N) is high -> P, N, m"""
        P, T, N = m; a = P[T]; ar = np.linalg.norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]), axis=1); c = a.mean(1); nn = nz(N[T].mean(1)); k = np.ones(len(T)) if mask is None else np.clip(mask(c, nn), 0, 1); w = ar * k
        if w.sum() < 1e-10 or n < 1: return np.zeros((0, 3)), np.zeros((0, 3)), np.zeros(0)
        i = s.r.choice(len(T), int(n), p=w / w.sum()); b = s.r.rand(int(n), 2); b = np.where(b.sum(1, keepdims=True) > 1, 1 - b, b); q = a[i, 0] + (a[i, 1] - a[i, 0]) * b[:, :1] + (a[i, 2] - a[i, 0]) * b[:, 1:]; return q, nz(N[T[i, 0]] * (1 - b.sum(1, keepdims=True)) + N[T[i, 1]] * b[:, :1] + N[T[i, 2]] * b[:, 1:]), k[i]
    def moss(s, m, kind, dens, h, mask=None, tint=1.0, lift=0.3, lean=0.45, var=0.22, aspect=1.15, droop=0.0, sink=0.12, seg=1, sway=0.5, hue=0.12):
        """Moss on a mesh: dens = cards per 100 cm2 where the mask is 1."""
        P, T, N = m; a = P[T]; ar = np.linalg.norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]), axis=1) / 2; k = np.ones(len(T)) if mask is None else np.clip(mask(a.mean(1), nz(N[T].mean(1))), 0, 1); n = int((ar * k).sum() * 1e4 / 100 * dens); B, Nn, kk = s.scatter(m, n, mask); n = len(B)
        if n == 0: return
        r = s.r; D = nz(Nn + nz(r.normal(size=(n, 3))) * lean + UP * lift); S = nz(np.cross(D, nz(r.normal(size=(n, 3))))); hh = h * (0.65 + 0.6 * r.rand(n)) * (0.55 + 0.45 * kk); g = (1 - var + 2 * var * r.rand(n))[:, None] * (1 + hue * (r.rand(n, 1) - 0.5) * 2 * V(1.0, 0.0, -0.5)) * (tint(B, Nn) if callable(tint) else np.asarray(tint, float)); s.card("moss", kind, B - D * hh[:, None] * sink, D, S, hh, hh * aspect, nz(Nn * 0.8 + D * 0.35 + UP * 0.15), g, (0.0, 1.0), sway, None if not droop else np.tile(V(0, 0, -droop), (n, 1)) + Nn * droop * 0.5, seg)
    def mossbase(s, m, mask, mat="moss", tint=1.0, lift=0.002):
        """The parts of a solid that are overgrown wear the moss mat itself: nothing bare shows between the tufts."""
        P, T, N = m; k = mask(P[T].mean(1), nz(N[T].mean(1))) > 0.5
        if k.any(): p, t, n = compact(P, T[k], N); s.put(p + n * lift, t, n, TRI[mat], tint)
    def blade(s, cell, pts, w, prof=None, up=UP, n=6, fold=0.12, tint=1.0, dep=(0.2, 1.0), sway=0.5, nmix=0.35, cn=None, twist=0.0, kind="leaf"):
        kind = kindof(kind, cell)
        """One real leaf: a bent strip that wears its picture. cn = direction of the clump (softens the light)."""
        C = spline(pts, max(2, n // max(1, len(pts) - 1))) if len(pts) > 2 else np.linspace(V(*pts[0]), V(*pts[1]), n); m = len(C); u = np.linspace(0, 1, m); d = nz(np.gradient(C, axis=0)); x = np.cross(d, V(*up)); l = np.linalg.norm(x, axis=1, keepdims=True); x = np.where(l < 0.05, nz(np.cross(d, V(0.3, 1, 0.2))), x / np.maximum(l, 1e-9)); nn = np.cross(x, d)
        if twist: a = np.radians(twist) * u[:, None]; x, nn = x * np.cos(a) + nn * np.sin(a), nn * np.cos(a) - x * np.sin(a)
        W = w * (np.ones(m) if prof is None else np.interp(u, np.linspace(0, 1, len(prof)), prof)); x0, y0, x1, y1 = [q / 8 for q in CELL[(kind, cell)]]; e = 0.004; P = np.stack([C + x * (W * k / 2)[:, None] + nn * (W * abs(k) * fold)[:, None] for k in (-1, 0, 1)], 1).reshape(-1, 3); T = grid_tris(m, 3); U = np.stack([np.stack([np.full(m, x0 + e + (x1 - x0 - 2 * e) * (k + 1) / 2), y0 + 0.001 + (y1 - y0 - e) * u], 1) for k in (-1, 0, 1)], 1).reshape(-1, 2); nn = nn * np.where(nn @ (V(*cn) if cn is not None else UP) < 0, -1, 1)[:, None]; Nn = np.stack([nz(nn - x * k * 0.35) for k in (-1, 0, 1)], 1).reshape(-1, 3); Nn = nz(Nn * (1 - nmix) + (V(*cn) if cn is not None else UP) * nmix); s.put(P, T, Nn, LEAF[kind], tint, U, np.repeat(dep[0] + (dep[1] - dep[0]) * u, 3), np.repeat(sway * u ** 1.5, 3))
    def twig(s, pts, r, mat="bark", tint=1.0, nv=5, sway=0.0, uk=9.0, dep=None):
        """A thin branch as a plain tube."""
        C = np.array(pts, float); P, T, N = tube(C, r, nv); n = len(C); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]; uv = np.stack([np.r_[np.repeat(d, nv), 0, d[-1]] * uk, np.r_[np.tile(np.abs(np.arange(nv) / nv * 2 - 1), n), 0, 0]], 1); sw = np.r_[np.repeat(np.linspace(0, 1, n), nv), 0, 1] * sway; s.put(P, T, N, ALONG[mat], tint, uv, None if dep is None else np.full(len(P), dep), sw)
    # ---- the whole thing
    def bake(s, ao=1.0, reach=0.2, rays=20, dens_k=0.5, floor=True, dark=0.2):
        q = [p for p in s.q if p["dep"] is None]; b = 0; VV = []; TT = []
        for p in q: VV.append(p["P"]); TT.append(p["T"] + b); b += len(p["P"])
        if floor: n = b; VV.append(np.array([(-2, -2, 0), (2, -2, 0), (2, 2, 0), (-2, 2, 0)], float)); TT.append(np.array([(n, n + 1, n + 2), (n, n + 2, n + 3)]))
        bv = BVHTree.FromPolygons(np.vstack(VV).tolist(), np.vstack(TT).tolist()) if VV else None; r = rn(5); H = nz(r.normal(size=(rays, 3))); H = nz(H + np.where((H @ UP)[:, None] < 0, 0, 0) + 0)
        # foliage: how much of it is above a point
        leaves = [p for p in s.q if p["dep"] is not None]; G = None
        if leaves:
            c = np.vstack([p["P"][p["T"]].mean(1) for p in leaves]); a = np.concatenate([np.linalg.norm(np.cross(p["P"][p["T"][:, 1]] - p["P"][p["T"][:, 0]], p["P"][p["T"][:, 2]] - p["P"][p["T"][:, 0]]), axis=1) / 2 for p in leaves]) * 0.45; g = 0.012; lo = c.min(0) - 3 * g; ns = np.ceil((c.max(0) + 3 * g - lo) / g).astype(int) + 1; G = np.zeros(ns); i = ((c - lo) / g).astype(int); np.add.at(G, tuple(i.T), a / (g * g))
            for ax in (0, 1, 2): G = (np.roll(G, 1, ax) + 2 * G + np.roll(G, -1, ax)) / 4
            A = np.cumsum(G[:, :, ::-1], 2)[:, :, ::-1] - G * 0.5
            for ax in (0, 1): A = (np.roll(A, 1, ax) + 2 * A + np.roll(A, -1, ax)) / 4
        def shade(P):
            if G is None: return np.ones(len(P))
            i = np.round((P - lo) / g - 0.5).astype(int); ok = ((i[:, 0] >= 0) & (i[:, 1] >= 0) & (i[:, 0] < ns[0]) & (i[:, 1] < ns[1])); j = np.clip(i, 0, ns - 1); return np.where(ok & (i[:, 2] < ns[2]), dark + (1 - dark) * np.exp(-dens_k * A[tuple(j.T)]), 1.0)
        out = []; b = 0; TT = []
        for p in s.q:
            P, N = p["P"], p["N"]
            if p["dep"] is None and bv is not None:
                a = np.zeros(len(P)); ax = nz(N + UP * 0.5); o = P + N * 0.0025
                for k in range(len(P)):
                    acc = 0.0; D = nz(H + ax[k] * 1.02); vo = Vector(o[k])
                    for d in D:
                        h = bv.ray_cast(vo, Vector(d), reach)
                        if h[0] is not None: acc += 1 - 0.6 * h[3] / reach
                    a[k] = 1 - acc / rays
                sh = (0.16 + 0.84 * np.clip(a, 0, 1) ** 1.3) * shade(P)
            elif p["dep"] is not None: sh = (0.34 + 0.66 * p["dep"] ** 0.8) * shade(P)
            else: sh = np.ones(len(P))
            sh = 1 - (1 - sh) * ao * p["ao"]; C = np.clip(p["t"] * sh[:, None] * 0.5, 0, 1); out.append((P, N, np.hstack([C, 1 - p["sway"][:, None]]), p["uv"], np.full(len(P), p["sl"]))); TT.append(p["T"] + b); b += len(P)
        return [np.concatenate(x) for x in zip(*out)] + [np.vstack(TT)]
    def done(s, org=(0, 0), **k):
        """org = the spot of the scape this piece was built at (pieces that belong together are built in the same space)"""
        P, N, C, UV, SL, T = s.bake(**k); P = P - V(org[0], org[1], 0); ORG[s.name] = tuple(org); write2(s.name, P, T, N, C, UV, SL); o = show_obj(s.name, P, T, N, C, UV, SL); return o, len(P), len(T)
def keep(P, T, floor, N=None):
    if floor is not None: P = P.copy(); lo = P[:, 2] < floor; P[lo, 2] = floor; T = T[~lo[T].all(1)]
    if N is None:
        N = normals(P, T); f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); c = P[T].mean(1) - P.mean(0)
        if (f * c).sum() < 0: T = T[:, ::-1].copy(); N = -N
    return compact(P, T, N)

def hull(P, T, tris=520):
    """A light, closed skin round the whole piece (leaves too): what the player aims at and touches."""
    d = (P.max(0) - P.min(0)).max(); g = min(0.015, max(0.005, d / 40)); a = P[T]; ar = np.linalg.norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]), axis=1) / 2; n = np.minimum(np.ceil(ar / (g * g) * 4).astype(int) + 1, 4000); i = np.repeat(np.arange(len(T)), n); b = rn(3).rand(len(i), 2); b = np.where(b.sum(1, keepdims=True) > 1, 1 - b, b); q = a[i, 0] + (a[i, 1] - a[i, 0]) * b[:, :1] + (a[i, 2] - a[i, 0]) * b[:, 1:]
    lo = P.min(0) - 3 * g; ns = np.ceil((P.max(0) + 3 * g - lo) / g).astype(int) + 1; O = np.zeros(ns, np.float32); O[tuple(((q - lo) / g).round().astype(int).T)] = 1
    for ax in (0, 1, 2): O = (np.roll(O, 1, ax) + 2 * O + np.roll(O, -1, ax)) / 4
    f = vdb.FloatGrid(0.0); f.copyFromArray(0.2 - O); vp, vq = f.convertToQuads(isovalue=0.0); me = bpy.data.meshes.new("h"); me.from_pydata((vp * g + lo).tolist(), [], vq.tolist()); ob = bpy.data.objects.new("h", me); bpy.context.scene.collection.objects.link(ob); m = ob.modifiers.new("d", "DECIMATE"); m.ratio = min(1.0, tris / max(1, len(vq) * 2)); ob.modifiers.new("t", "TRIANGULATE"); dg = bpy.context.evaluated_depsgraph_get(); ev = ob.evaluated_get(dg); m2 = ev.to_mesh(); V_ = np.empty(len(m2.vertices) * 3); m2.vertices.foreach_get("co", V_); V_ = V_.reshape(-1, 3); t = np.empty(len(m2.polygons) * 3, np.int32); m2.loops.foreach_get("vertex_index", t); t = t.reshape(-1, 3); ev.to_mesh_clear(); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    c = V_[t]; vol = (c[:, 0] * np.cross(c[:, 1], c[:, 2])).sum()
    return np.clip(V_, P.min(0), P.max(0)), t[:, ::-1] if vol < 0 else t

def write2(name, P, T, N, C, UV, SL):
    """Resources/Scape/<name>.bytes (TFM2): packed positions, normals, colours, material and uv; read by Art/Kit/BlendArt.cs."""
    HP, HT = hull(P, T); F = V(-1, 1, -1); HP = HP[:, [0, 2, 1]] * F; P, N = P[:, [0, 2, 1]] * F, N[:, [0, 2, 1]] * F; n = len(P); lo, hi = P.min(0), P.max(0); q = np.round((P - lo) / np.maximum(hi - lo, 1e-6) * 65535); assert UV.min() > -1e-3 and UV.max() < 16, (name, UV.min(), UV.max())
    open(os.path.join(SOUT, name + ".bytes"), "wb").write(b"TFM2" + struct.pack("<II6f", n, len(T), *lo, *hi) + q.astype("<u2").tobytes() + np.clip(np.round(N * 127), -127, 127).astype("i1").tobytes() + (np.clip(C, 0, 1) * 255 + 0.5).astype("u1").tobytes() + SL.astype("u1").tobytes() + np.clip(np.round(UV * 4096), 0, 65535).astype("<u2").tobytes() + T.astype("<u2" if n < 65535 else "<u4").tobytes() + struct.pack("<II", len(HP), len(HT)) + np.round((HP - lo) / np.maximum(hi - lo, 1e-6) * 65535).astype("<u2").tobytes() + HT.astype("<u2").tobytes())

# ---------------------------------------------------------------- the same look in Blender
def _mat(sl):
    nm = "S%d" % sl; m = bpy.data.materials.get(nm)
    if m: return m
    m = bpy.data.materials.new(nm); m.use_nodes = True; nt = m.node_tree; L = nt.links; bs = nt.nodes["Principled BSDF"]; bs.inputs["Roughness"].default_value = 0.62; bs.inputs["Specular IOR Level"].default_value = 0.3; f = os.path.join(SOUT, ("L_moss.png", "L_leaf.png", "L_pond.png")[sl - 32] if sl >= 32 else "N_%s.png" % SOLIDS[(sl - 1) if sl < 16 else sl - 16]); im = bpy.data.images.load(f, check_existing=True); t = nt.nodes.new("ShaderNodeTexImage"); t.image = im; c = nt.nodes.new("ShaderNodeVertexColor"); c.layer_name = "Col"; x = nt.nodes.new("ShaderNodeMix"); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; x2 = nt.nodes.new("ShaderNodeMix"); x2.data_type = 'RGBA'; x2.blend_type = 'ADD'; x2.inputs[0].default_value = 1; L.new(t.outputs[0], x.inputs[6]); L.new(c.outputs[0], x.inputs[7]); L.new(x.outputs[2], x2.inputs[6]); L.new(x.outputs[2], x2.inputs[7]); L.new(x2.outputs[2], bs.inputs[0])
    if sl < 16: g = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (TILE_K,) * 3; L.new(g.outputs["Object"], mp.inputs[0]); L.new(mp.outputs[0], t.inputs[0]); t.projection = 'BOX'; t.projection_blend = 0.3; im.alpha_mode = 'CHANNEL_PACKED'
    if sl < 32: im.alpha_mode = 'CHANNEL_PACKED'; b = nt.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = 0.75; b.inputs["Distance"].default_value = 0.004; L.new(t.outputs[1], b.inputs["Height"]); L.new(b.outputs[0], bs.inputs["Normal"])
    else: L.new(t.outputs[1], bs.inputs["Alpha"]); m.surface_render_method = 'DITHERED'
    return m
def show_obj(name, P, T, N, C, UV, SL):
    drop(name); me = bpy.data.meshes.new(name); me.from_pydata(P.tolist(), [], T.tolist()); me.update(); me.polygons.foreach_set("use_smooth", np.ones(len(T), bool)); me.normals_split_custom_set_from_vertices(N.tolist()); a = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.hstack([C[:, :3], np.ones((len(C), 1))]).astype(np.float32).ravel()); l = me.uv_layers.new(name="UV"); l.data.foreach_set("uv", UV[T.ravel()].astype(np.float32).ravel()); u, inv = np.unique(SL[T[:, 0]], return_inverse=True)
    for x in u: me.materials.append(_mat(int(x)))
    me.polygons.foreach_set("material_index", inv.astype(np.int32)); ob = bpy.data.objects.new(name, me); ob["tf"] = name; c = bpy.data.collections.get("scape") or bpy.data.collections.new("scape")
    if "scape" not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    c.objects.link(ob); return ob

def view(names, file, res=(1500, 700), yaw=20, pitch=14, gap=0.05, bg="#c9d6da", per=6, zoom=1.0, floor="#d8c8a4"):
    """Pieces next to each other, in light like under a tank lamp."""
    sc = bpy.context.scene; tmp = []; colr = bpy.data.collections.new("shot"); sc.collection.children.link(colr); vis = {c.name: c.hide_render for c in sc.collection.children}
    for c in sc.collection.children: c.hide_render = c != colr
    ry = math.radians(yaw); X = 0; Z = 0; W = 0
    for i, n in enumerate(names):
        o0 = bpy.data.objects[n]; bb = np.array([v[:] for v in o0.bound_box]); q = bb @ Rz(yaw).T; w = q[:, 0].max() - q[:, 0].min()
        if i % per == 0 and i: Z -= mh + gap * 1.6; X = 0
        if i % per == 0: mh = max((lambda b: b[:, 2].max() - b[:, 2].min())(np.array([v[:] for v in bpy.data.objects[m].bound_box])) for m in names[i:i + per])
        o = bpy.data.objects.new("s", o0.data); o.rotation_euler = (0, 0, ry); o.location = (X - q[:, 0].min(), 0, Z); colr.objects.link(o); tmp.append(o); X += w + gap; W = max(W, X); bot = Z
    top = (lambda i: max((lambda b: b[:, 2].max())(np.array([v[:] for v in bpy.data.objects[m].bound_box])) for m in names[:per]))(0); cz = (top + bot) / 2; cx = (W - gap) / 2; H = top - bot + 0.05; cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; asp = res[0] / res[1]; cam.ortho_scale = max(W + 0.03, H * asp) / zoom; co = bpy.data.objects.new("c", cam); p = math.radians(pitch); co.location = (cx, -6 * math.cos(p), cz + 6 * math.sin(p)); co.rotation_euler = (math.pi / 2 - p, 0, 0); colr.objects.link(co); sc.camera = co; light(colr, bg); go(sc, file, res); 
    for o in list(colr.objects): bpy.data.objects.remove(o)
    bpy.data.collections.remove(colr)
    for c in sc.collection.children: c.hide_render = vis.get(c.name, False)
def tank(names, file, size=(1.2, 0.5, 0.45), floor="sand", bg="#dfe8ee", res=(1500, 760), cam_=(0, 1.25, 0.3), look=None, slope=0.03, sun=3.2, amb=0.6, zoom=1.0, fcol=1.0):
    """A whole scape: [(piece, x, y, yaw[, sink])] on its floor in front of its background, from the front. cam_ = x, distance, height"""
    sc = bpy.context.scene; colr = bpy.data.collections.new("shot"); sc.collection.children.link(colr); vis = {c.name: c.hide_render for c in sc.collection.children}
    for c in sc.collection.children: c.hide_render = c != colr
    w, h, d = size; bed = lambda x, y: 0.045 + slope * (y / d + 0.5) + 0.006 * (fbm(np.array([[x * 6, y * 6, 1.0]]), 1, 3)[0] - 0.5)
    for q in names:
        n, x, y, yaw = q[:4]; o = bpy.data.objects.new("s", bpy.data.objects[n].data); o.location = (x, y, bed(x, y) - (q[4] if len(q) > 4 else 0.006)); o.rotation_euler = (0, 0, math.radians(yaw)); colr.objects.link(o)
    nx, ny = 60, 30; gx, gy = np.meshgrid(np.linspace(-w / 2, w / 2, nx), np.linspace(-d / 2, d / 2, ny)); P = np.stack([gx, gy, np.vectorize(bed)(gx, gy)], -1).reshape(-1, 3); T = grid_tris(ny, nx); N = normals(P, T); T = T[:, ::-1] if N[:, 2].mean() < 0 else T; N = N * np.sign(N[:, 2:3]); n = len(P); f = show_obj("_floor", P, T, N, np.full((n, 4), 0.5 * fcol), np.zeros((n, 2)), np.full(n, TRI[floor])); [c.objects.unlink(f) for c in list(f.users_collection)]; colr.objects.link(f)
    k = [(-w / 2, d / 2, 0), (w / 2, d / 2, 0), (w / 2, d / 2, h), (-w / 2, d / 2, h)]; me = bpy.data.meshes.new("_bg"); me.from_pydata(k, [], [(0, 1, 2, 3)]); bo = bpy.data.objects.new("_bg", me); m = bpy.data.materials.new("_bg"); m.use_nodes = True; e = m.node_tree.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (*to_lin(hexc(bg)), 1); m.node_tree.links.new(e.outputs[0], m.node_tree.nodes["Material Output"].inputs[0]); me.materials.append(m); colr.objects.link(bo)
    cam = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", cam); lk = Vector(look or (0, 0, h * 0.45)); co.location = (cam_[0], -d / 2 - cam_[1], cam_[2]); co.rotation_euler = (lk - co.location).to_track_quat('-Z', 'Y').to_euler(); cam.angle = 2 * math.atan(max(w / 2 * 1.06, h / 2 * 1.1 * res[0] / res[1]) / (cam_[1] + 0.02) / zoom); colr.objects.link(co); sc.camera = co; light(colr, "#e8f0f4", sun, amb); go(sc, file, res); drop("_floor")
    for o in list(colr.objects): bpy.data.objects.remove(o)
    bpy.data.collections.remove(colr); bpy.data.materials.remove(m)
    for c in sc.collection.children: c.hide_render = vis.get(c.name, False)
def light(colr, bg, sun=3.2, amb=0.55):
    sc = bpy.context.scene; su = bpy.data.lights.new("l", 'SUN'); su.energy = sun; su.angle = 0.35; so = bpy.data.objects.new("l", su); so.rotation_euler = (math.radians(28), math.radians(14), 0); colr.objects.link(so); w = sc.world or bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (*to_lin(hexc(bg)), 1); w.node_tree.nodes["Background"].inputs[1].default_value = amb
def go(sc, file, res): sc.view_settings.view_transform = 'Standard'; sc.render.film_transparent = False; sc.render.image_settings.color_mode = 'RGB'; sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = res; sc.render.filepath = os.path.join(SHOTS, file); sc.eevee.taa_render_samples = 24; bpy.ops.render.render(write_still=True)
def save(): bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "Tools", "blender", "scapes.blend"), compress=True)
