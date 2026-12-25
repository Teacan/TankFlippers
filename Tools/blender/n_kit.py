"""People (clients, shopkeepers, passers-by): the kit. n_people.py and n_cast.py build with it, Art/Characters/NpcArt.cs puts them together.
A person is one skinned mesh made of closed shells. Every shell is one soft volume; its colours are cut INTO the mesh along smooth lines
(`regions`), so a collar, a stripe or a sock has a crisp edge without lying on top of anything.
Space: +Y = the way they look, +Z = up, +X = their right hand, feet on z = 0. A head part (hair, hat) stands on the neck joint: origin = that joint.
Bones have no turn of their own (the game turns them): Body > Chest > Head, ArmR/L > ForeR/L > HandR/L > GripR/L (the fingers), LegR/L > ShinR/L > FootR/L.
"J_name:stiff:damp:max" = a springy bone (CharJiggle), "@name" = not a bone but a place for the game (eyes, mouth)."""
from tflib import *

SLOTS = ["skin", "blush", "nose", "hair", "beard", "top", "top2", "bottom", "bottom2", "shoe", "sole", "accent", "metal", "dark", "white",
         "hat", "hat2", "glass", "gold", "extra", "extra2", "sock", "glow", "lips", "hair2", "top3"]
PAL = dict(skin="f0c49c", blush="ec9f86", nose="eda98a", hair="6a4326", beard="6a4326", top="4a90c8", top2="f2efe6", bottom="3c4c6c", bottom2="2e3a54",
           shoe="d8483c", sole="f2efe6", accent="ffb52e", metal="a8b4c0", dark="2a2630", white="f6f3ea", hat="d8483c", hat2="f2efe6", glass="b8e4f0",
           gold="f2bc3c", extra="58b070", extra2="8c5a3c", sock="f2efe6", glow="7cffa0", lips="c8605c", hair2="8a5a34", top3="2c5a86")


def rx(d): a = math.radians(d); return np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
def ry(d): a = math.radians(d); return np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
def rz(d): a = math.radians(d); return np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])


# ---------------------------------------------------------------- colours cut into the mesh
def split(P, T, N, S, E, q):
    """New points on the edges E (pairs of point numbers, sorted) at q: every triangle that has one is divided so that no gap opens."""
    n = len(P); key = E[:, 0].astype(np.int64) * n + E[:, 1]; o = np.argsort(key); key, E, q = key[o], E[o], q[o][:, None]
    PN = P[E[:, 0]] + (P[E[:, 1]] - P[E[:, 0]]) * q; NN = N[E[:, 0]] + (N[E[:, 1]] - N[E[:, 0]]) * q; NN /= np.maximum(np.linalg.norm(NN, axis=1, keepdims=True), 1e-9)
    e = np.sort(np.stack([T, np.roll(T, -1, 1)], 2), 2).astype(np.int64); k = e[..., 0] * n + e[..., 1]; i = np.searchsorted(key, k).clip(0, len(key) - 1); M = np.where(key[i] == k, i + n, -1)
    c = (M >= 0).sum(1); out = [T[c == 0]]; so = [S[c == 0]]
    def add(t, w): out.append(t); so.append(S[w])
    w = np.flatnonzero(c == 1)
    if len(w): r = M[w].argmax(1); g = np.arange(len(w)); a, b_, d, m = T[w][g, r], T[w][g, (r + 1) % 3], T[w][g, (r + 2) % 3], M[w][g, r]; add(np.stack([a, m, d], 1), w); add(np.stack([m, b_, d], 1), w)
    w = np.flatnonzero(c == 2)
    if len(w): r = (M[w] < 0).argmax(1); g = np.arange(len(w)); a, b_, d, m1, m2 = T[w][g, r], T[w][g, (r + 1) % 3], T[w][g, (r + 2) % 3], M[w][g, (r + 1) % 3], M[w][g, (r + 2) % 3]; add(np.stack([m1, d, m2], 1), w); add(np.stack([a, b_, m1], 1), w); add(np.stack([a, m1, m2], 1), w)
    w = np.flatnonzero(c == 3)
    if len(w): t, m = T[w], M[w]; add(np.stack([t[:, 0], m[:, 0], m[:, 2]], 1), w); add(np.stack([m[:, 0], t[:, 1], m[:, 1]], 1), w); add(np.stack([m[:, 2], m[:, 1], t[:, 2]], 1), w); add(m, w)
    return np.vstack([P, PN]), np.vstack(out).astype(np.int32), np.vstack([N, NN]), np.concatenate(so)
def edges(T): return np.unique(np.sort(np.vstack([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), 1), axis=0)

def cut(P, T, N, S, f, slot, only=None, fine=0.013):
    """Paints the triangles where f > 0 with `slot`, exactly up to the line f = 0 (only = just where one of these slots is now).
    Straight borders (f.lin) are cut as they are; round ones first get smaller triangles along the border."""
    fine = getattr(f, "fine", fine)
    for g in getattr(f, "lin", [f]):
        curved = not hasattr(f, "lin")
        for _ in range(3 if curved else 0):
            F = g(P, N); E = edges(T if only is None else T[np.isin(S, only)]); L = np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1); m = (L > fine) & (np.abs(F[E]).min(1) < L * 0.7)
            if not m.any(): break
            P, T, N, S = split(P, T, N, S, E[m], np.full(m.sum(), 0.5))
        E = edges(T if only is None else T[np.isin(S, only)]); F = g(P, N); F = np.where(np.abs(F) < 1e-4, 0.0, F); E = E[F[E[:, 0]] * F[E[:, 1]] < 0]
        if len(E):  # only where the colour really changes there, not all the way round on the line's far end
            q = F[E[:, 0]] / (F[E[:, 0]] - F[E[:, 1]]); A, B = P[E[:, 0]], P[E[:, 1]]; NA, NB = N[E[:, 0]], N[E[:, 1]]; e = np.minimum(0.0012 / np.maximum(np.linalg.norm(B - A, axis=1), 1e-6), 0.1); at = lambda u: f(A + (B - A) * u[:, None], NA + (NB - NA) * u[:, None]) > 0
            k = at(q - e) != at(q + e); E, q = E[k], q[k]
        if len(E): P, T, N, S = split(P, T, N, S, E, q.clip(0.03, 0.97))
    M = f(P[T].mean(1), N[T].mean(1)) > 0; S = S.copy(); S[M if only is None else M & np.isin(S, only)] = slot; return P, T, N, S


def tidy(P, T, N, S, angle=5.0):
    """Cutting leaves many small triangles lying in one plane: joins them again, but never across a colour's border."""
    import bmesh
    bm = bmesh.new(); i = bm.verts.layers.int.new("i"); vs = [bm.verts.new(p) for p in P]
    for k, v in enumerate(vs): v[i] = k
    for t, m in zip(T.tolist(), S.tolist()):
        try: bm.faces.new((vs[t[0]], vs[t[1]], vs[t[2]])).material_index = m
        except ValueError: pass
    bm.normal_update(); bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(angle), use_dissolve_boundaries=False, verts=bm.verts, edges=bm.edges, delimit={"MATERIAL"}); bmesh.ops.triangulate(bm, faces=bm.faces, quad_method="BEAUTY", ngon_method="BEAUTY")
    T2 = np.array([[v[i] for v in f.verts] for f in bm.faces], dtype=np.int32); S2 = np.array([f.material_index for f in bm.faces]); bm.free()
    a = P[T2]; f = np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]); ok = np.linalg.norm(f, axis=1) > 1e-10; T2, S2 = T2[ok], S2[ok]; u, v = np.unique(T2, return_inverse=True); return P[u], v.reshape(-1, 3).astype(np.int32), N[u], S2


# handy fields: > 0 inside
def _lin(f, *parts): f.lin = list(parts) or [f]; return f
def above(z): return _lin(lambda P, N: P[:, 2] - z)
def below(z): return _lin(lambda P, N: z - P[:, 2])
def band(z0, z1): return _lin(lambda P, N: np.minimum(P[:, 2] - z0, z1 - P[:, 2]), above(z0), above(z1))
def plane(p, n): p = V(*p); n = V(*n) / np.linalg.norm(n); return _lin(lambda P, N: (P - p) @ n)
def ahead(y): return _lin(lambda P, N: P[:, 1] - y)
def behind(y): return _lin(lambda P, N: y - P[:, 1])
def disc(x, z, r, front=1, rz_=None, sym=False):
    def f(P, N):
        X = np.abs(P[:, 0]) if sym else P[:, 0]
        d = 1 - np.hypot((X - x) / r, (P[:, 2] - z) / (rz_ or r))
        return np.where(P[:, 1] * front > 0, d * r, -9.0)
    return f
def ball(c, r): c = V(*c); return lambda P, N: r - np.linalg.norm(P - c, axis=1)
def vee(z0, w, top, front=1):
    """A V-neck: the point at z0, half as wide as `w` at height `top`."""
    k = w / (top - z0); return _lin(lambda P, N: np.where(P[:, 1] * front > 0, (P[:, 2] - z0) * k - np.abs(P[:, 0]), -0.05), lambda P, N: (P[:, 2] - z0) * k - P[:, 0], lambda P, N: (P[:, 2] - z0) * k + P[:, 0], ahead(0))
def strip(x, w, front=1): return _lin(lambda P, N: np.where(P[:, 1] * front > 0, w - np.abs(P[:, 0] - x), -w), lambda P, N: P[:, 0] - x - w, lambda P, N: P[:, 0] - x + w, ahead(0))
def poly(pts, front=1, axis=0):
    """A polygon in the picture plane (x, z), or (y, z) with axis = 1."""
    Q = np.array(pts, float)
    def f(P, N):
        p = P[:, [axis, 2]]; d = np.full(len(p), 9.0); ins = np.zeros(len(p), bool); j = len(Q) - 1
        for i in range(len(Q)):
            a, b = Q[i], Q[j]; e = b - a; w = p - a; t = np.clip((w @ e) / max(e @ e, 1e-12), 0, 1); d = np.minimum(d, np.linalg.norm(w - t[:, None] * e, axis=1))
            c = (a[1] > p[:, 1]) != (b[1] > p[:, 1]); x = (b[0] - a[0]) * (p[:, 1] - a[1]) / (b[1] - a[1] if abs(b[1] - a[1]) > 1e-9 else 1e-9) + a[0]; ins ^= c & (p[:, 0] < x); j = i
        d = np.where(ins, d, -d)
        return d if not front else np.where(P[:, 1 - axis] * front > 0, d, -9.0)
    return f
def stripes(z0, step, w, tilt=0.0, n=30, axis=2):
    """Every `step` metres one `w` wide, from z0 up and down (axis 0 = upright ones)."""
    h = lambda P: P[:, axis] - z0 + tilt * P[:, 2 - axis]; f = lambda P, N: w / 2 - np.abs((h(P) + step / 2) % step - step / 2)
    return _lin(f, *[(lambda P, N, o=k * step + q * w / 2: h(P) - o) for k in range(-n, n + 1) for q in (-1, 1)])
def _join(f, g):
    if all(hasattr(x, "lin") for x in g): f.lin = [y for x in g for y in x.lin]
    return f
def both(*f): return _join(lambda P, N: np.minimum.reduce([g(P, N) for g in f]), f)
def either(*f): return _join(lambda P, N: np.maximum.reduce([g(P, N) for g in f]), f)
def without(f, g): return _join(lambda P, N: np.minimum(f(P, N), -g(P, N)), (f, g))
def spots(pts, r, front=1): return either(*[disc(x, z, (q if np.ndim(r) else r), front) for (x, z), q in zip(pts, r if np.ndim(r) else [r] * len(pts))])
def fishes(pts, s=0.03, front=1):
    """Little fish: (x, z, +1 or -1 = the way it swims)."""
    f = either(*[disc(x, z, s, front, s * 0.62) for x, z, d in pts], *[poly([(x - d * s * 0.7, z), (x - d * s * 1.75, z + s * 0.62), (x - d * s * 1.45, z), (x - d * s * 1.75, z - s * 0.62)], front) for x, z, d in pts]); f.fine = 0.006; return f
def pins(x, y, n, w):
    """Pinstripes: n lines running down all round an axis."""
    def f(P, N): a = np.arctan2(P[:, 0] - x, P[:, 1] - y) * n / (2 * math.pi); return w - np.abs((a + 0.5) % 1 - 0.5) * 2 * math.pi / n * np.hypot(P[:, 0] - x, P[:, 1] - y)
    def ray(k, q): b = 2 * math.pi * k / n; d = V(math.sin(b), math.cos(b)); m = V(d[1], -d[0]); return lambda P, N: np.where((P[:, 0] - x) * d[0] + (P[:, 1] - y) * d[1] > 0, (P[:, 0] - x) * m[0] + (P[:, 1] - y) * m[1] - q, 9.0)
    return _lin(f, *[ray(k, q) for k in range(n) for q in (-w, w)])
def dots(seed, n, r, lo, hi):
    """Balls strewn through a box: spots all round a body."""
    g = np.random.RandomState(seed); C = V(*lo) + g.rand(n, 3) * (V(*hi) - V(*lo))
    return lambda P, N: r - np.min(np.linalg.norm(P[:, None] - C[None], axis=2), axis=1)


def specks(b, seed, n, r, z0, z1, turn=2.4, off=None):
    """n round spots spread evenly over a volume between two heights."""
    g = np.random.RandomState(seed); C = []
    for i in range(n): a = i * turn + g.rand() * 0.5; q, _ = b.snap((math.sin(a) * 0.4, math.cos(a) * 0.4 + (off or 0), z0 + (z1 - z0) * (i + 0.2 + 0.6 * g.rand()) / n)); C.append(q)
    C = np.array(C); f = lambda P, N: r - np.min(np.linalg.norm(P[:, None] - C[None], axis=2), axis=1); f.fine = max(0.012, r * 0.55); return f


class Folk:
    """One person (or a body without a head, or something for a head): collects shells."""
    def __init__(s, name, pal=None):
        s.name = name; s.pal = dict(PAL); s.pal.update(pal or {}); s.sh = []; s.bones = []; s.J = {}; s.vol_ = {}
    # ---- skeleton
    def bone(s, name, parent, a, b=None):
        s.bones.append((name, parent, V(*a), V(*(b if b is not None else (a[0], a[1], a[2] + 0.05)))))
    def spring(s, name, parent, a, b, stiff=90, damp=8, most=30):
        """A springy bone from joint a to tip b; returns its full name."""
        n = "J_%s:%d:%d:%d" % (name, stiff, damp, most); s.bone(n, parent, a, b); return n
    def mark(s, name, a, b=(0, 0, 0)): s.bones.append(("@" + name, None, V(*a), V(*b)))
    def frame(s, hip, neck, arm, leg_x=0.1, chest=None, lean=0.0, head=1.0, elbow=0.5, knee=0.5, ankle=0.075, sh=None):
        """hip, neck = heights; arm = (x, z, length to the wrist) of the shoulder; lean = how far the neck sits in front; head = its size."""
        chest = chest if chest is not None else hip + (neck - hip) * 0.35
        ax, az, al = arm; ay = sh if sh is not None else lean * 0.6
        s.hip, s.neck, s.legx, s.ankle, s.chest, s.lean, s.hs = hip, neck, leg_x, ankle, chest, lean, head
        s.S = V(ax, ay, az); s.L = al; s.el = elbow; s.knee = ankle + (hip - ankle) * knee
        s.bone("Body", None, (0, 0, hip)); s.bone("Chest", "Body", (0, lean * 0.3, chest)); s.bone("Head", "Chest", (0, lean, neck), (0, lean, neck + head))
        for n, k in (("R", 1), ("L", -1)):
            s.bone("Arm" + n, "Chest", (k * ax, ay, az)); s.bone("Fore" + n, "Arm" + n, (k * ax, ay, az - al * elbow)); s.bone("Hand" + n, "Fore" + n, (k * ax, ay, az - al))
            s.bone("Grip" + n, "Hand" + n, (k * (ax - 0.004), ay, az - al - 0.098 * s.hand_k()))
            s.bone("Leg" + n, None, (k * leg_x, 0, hip)); s.bone("Shin" + n, "Leg" + n, (k * leg_x, 0, s.knee)); s.bone("Foot" + n, "Shin" + n, (k * leg_x, 0, ankle))
        return s
    HK = 1.0
    def hand_k(s): return s.HK
    # ---- shells
    def add(s, m, paint, bone, regions=(), ao=None, glow=0.0):
        """A finished mesh. paint = its slot; regions = [(slot, field) ...] painted over it one after the other, (slot, field, [slots]) = only there.
        bone = a name, or f(P) -> [(name, weight array) ...]."""
        P, T, N = m; S = np.full(len(T), SLOTS.index(paint))
        for r in regions:
            only = [SLOTS.index(x) for x in r[2]] if len(r) > 2 else None
            P, T, N, S = cut(P, T, N, S, r[1], SLOTS.index(r[0]), only)
        if len(regions) and len(T) > 400: P, T, N, S = tidy(P, T, N, S)
        A = np.ones(len(P)) if ao is None else ao(P, N)
        W = [(bone, np.ones(len(P)))] if isinstance(bone, str) else bone(P)
        s.sh.append((P, T, N, S, A, W, glow)); return s
    def vol(s, b, paint, bone, regions=(), vox=0.009, tris=1600, ao=True, smooth=2, soft=1.0, glow=0.0):
        """A soft volume (tflib.Body)."""
        def occ(P, N):
            a = 1.0
            for h in (0.02, 0.05): a = a * (0.74 + 0.26 * np.clip(b.dist(P + N * h) / h, 0, 1))
            return 0.55 + 0.45 * a
        return s.add(b.mesh(vox, tris, soft, smooth), paint, bone, regions, occ if ao else None, glow)
    def pair(s, fn):
        """fn(k, n) once for each side: k = +1 / -1, n = "R" / "L"."""
        for n, k in (("R", 1), ("L", -1)): fn(k, n)
    def mirror(s, i0):
        """Every shell added since number i0 (built for the right side) once more for the left."""
        for P, T, N, S, A, W, g in s.sh[i0:]:
            s.sh.append((P * V(-1, 1, 1), T[:, ::-1].copy(), N * V(-1, 1, 1), S.copy(), A.copy(), [(_left(b), w.copy()) for b, w in W], g))
    def patch(s, b, bone, slot, x, z, w, h, off=0.003, front=1, nu=8, nv=6, shape="rect", thick=0.01, regions=(), rot=0.0):
        """A piece lying on a volume (pocket, badge, plaster), seen from the front (or back: front = -1)."""
        u = np.linspace(-1, 1, nu + 1); v = np.linspace(-1, 1, nv + 1); U, W = np.meshgrid(u, v, indexing="ij")
        if shape == "disc": U, W = U * np.sqrt(1 - W * W / 2), W * np.sqrt(1 - U * U / 2)
        a = math.radians(rot); X = U * w / 2; Z = W * h / 2; X, Z = X * math.cos(a) - Z * math.sin(a), X * math.sin(a) + Z * math.cos(a)
        P = np.stack([x + X, np.full(X.shape, front * 0.6), z + Z], -1).reshape(-1, 3)
        for _ in range(60):   # walk in from outside until the skin
            d = b.dist(P); P[:, 1] -= front * np.maximum(d, 0) * 0.8
        N = b.grad(P, 0.008); T = grid_tris(nu + 1, nv + 1); T = _out(P, T, N)
        rim = np.array([i * (nv + 1) + j for i in range(nu + 1) for j in range(nv + 1) if i in (0, nu) or j in (0, nv)])
        lift = np.full(len(P), off + 0.004); lift[rim] = off; top = P + N * lift[:, None]; bot = P - N * thick
        T2 = np.vstack([T, T[:, ::-1] + len(P)]); ring = [i * (nv + 1) for i in range(nu + 1)] + [nu * (nv + 1) + j for j in range(1, nv + 1)] + [i * (nv + 1) + nv for i in range(nu - 1, -1, -1)] + list(range(nv - 1, 0, -1))
        side = []
        for i in range(len(ring)): a_, b_ = ring[i], ring[(i + 1) % len(ring)]; side += [(a_, b_, b_ + len(P)), (a_, b_ + len(P), a_ + len(P))]
        QP, QN = np.vstack([top, bot]), np.vstack([N, N]); side = np.array(side, dtype=np.int32); c = QP.mean(0); f = np.cross(QP[side[:, 1]] - QP[side[:, 0]], QP[side[:, 2]] - QP[side[:, 0]])
        o = QP[side].mean(1) - c; o -= N.mean(0) * (o @ N.mean(0))[:, None]; bad = (f * o).sum(1) < 0; side[bad] = side[bad][:, ::-1]
        return s.add((QP, np.vstack([T2, side]).astype(np.int32), QN), slot, bone, regions)
    # ---- who moves what
    def spine(s, lo=None, hi=None):
        """Weights of a torso: hips below, chest above."""
        lo = lo if lo is not None else s.chest - 0.08; hi = hi if hi is not None else s.chest + 0.12
        def f(P): t = sstep(lo, hi, P[:, 2]); return [("Body", 1 - t), ("Chest", t)]
        return f
    def limb(s, a, b, c, z1, z2, soft=0.035):
        """Three bones on top of each other, joints at heights z1 and z2."""
        def f(P): t = sstep(z1 + soft, z1 - soft, P[:, 2]); u = sstep(z2 + soft * 0.6, z2 - soft * 0.6, P[:, 2]); return [(a, 1 - t), (b, t * (1 - u)), (c, t * u)]
        return f
    # ---- finishing
    def flat(s):
        PP, NN, TT, CC, UU = [], [], [], [], []; names = [b[0] for b in s.bones if b[0][0] != "@"]; WW = []; base = 0
        lin = np.array([to_lin(hexc(s.pal[n])) for n in SLOTS])
        for P, T, N, S, A, W, g in s.sh:
            K = np.stack([T.ravel(), np.repeat(S, 3)], 1); U, inv = np.unique(K, axis=0, return_inverse=True); v = U[:, 0]; w = np.zeros((len(v), max(4, len(names))))
            for b, q in W: w[:, names.index(b)] += (q * np.ones(len(P)))[v]
            PP.append(P[v]); NN.append(N[v]); TT.append(inv.reshape(-1, 3) + base); CC.append(np.hstack([lin[U[:, 1]] * A[v][:, None], np.full((len(v), 1), 1.0 - g)]))
            UU.append(np.stack([U[:, 1].astype(float), A[v]], 1)); WW.append(w); base += len(v)
        W = np.vstack(WW); W /= np.maximum(W.sum(1, keepdims=True), 1e-9); BI = np.argsort(-W, 1)[:, :4]; BW = np.take_along_axis(W, BI, 1); BW /= BW.sum(1, keepdims=True)
        return np.vstack(PP), np.vstack(TT).astype(np.int32), np.vstack(NN), np.vstack(CC), np.vstack(UU), BI, BW
    def done(s, save=True):
        s.bones = [b for b in s.bones if b[0][0] != "@"] + [b for b in s.bones if b[0][0] == "@"]; P, T, N, C, UV, BI, BW = s.flat(); a = P[T]; ok = np.linalg.norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]), axis=1) > 1e-10; T = T[ok]
        if os.environ.get("TF_COUNT"): print("COUNT", s.name, [(SLOTS[np.bincount(q[3]).argmax()], len(q[1])) for q in s.sh if len(q[1]) > 700])
        if save: write(s.name, P, T, N, C, UV, s.bones, BI, BW)
        n = (len(P), len(T)); P, T, N, C = s.look(P, T, N, C)
        return make_obj(s.name, P, T, N, C, kind="people"), n[0], n[1]
    def look(s, P, T, N, C):
        """Eyes and a mouth for the picture only: in the game they are alive (HeroArt.Eyes / Faces)."""
        m = {b[0]: b for b in s.bones if b[0][0] == "@"}
        if "@eye" not in m: return P, T, N, C
        h = HeadSpace(s); (ex, _, ez), (rx_, k0, rz_) = m["@eye"][2], m["@eye"][3]; (_, _, mz), (mw, k1, _) = m["@mouth"][2], m["@mouth"][3]; ms = [(P, T, N)]; cs = [C]
        def put(q, c): q = h.place(q); ms.append(q); cs.append(np.tile(np.append(to_lin(hexc(c)), 1.0), (len(q[0]), 1)))
        def front(x, z):
            q = V(x, 0.5, z)[None]
            for _ in range(60): q[:, 1] -= max(s.skull_.dist(q)[0], 0) * 0.8
            return q[0, 1]
        for i, k in ((-1, k0), (1, k1)):
            y = front(i * ex, ez) - 0.016; put(sphere((i * ex, y, ez), (rx_ * k, 0.042, rz_ * k), 12, 18), "fdfaf4"); put(sphere((i * ex, y + 0.022, ez), (rx_ * 0.5 * k, 0.024, rz_ * 0.45 * k), 8, 14), "2a1c1a")
            put(tube([(i * (ex - 0.045), front(i * 0.03, ez + rz_ + 0.02), ez + rz_ + 0.022), (i * ex, front(i * ex, ez + rz_ + 0.03), ez + rz_ + 0.032), (i * (ex + 0.045), front(i * (ex + 0.045), ez + rz_ + 0.02), ez + rz_ + 0.02)], 0.011, 7), s.pal["hair"])
        put(tube([(u * mw, front(u * mw, mz + u * u * mw * 0.4) + 0.002, mz + u * u * mw * 0.4) for u in np.linspace(-1, 1, 9)], 0.006, 7), "5a2a2a"); P, T, N = merge(ms); return P, T, N, np.vstack(cs)


def _left(b): return b[:-1] + "L" if b[0] != "J" and b[-1] == "R" and b[:-1] in ("Arm", "Fore", "Hand", "Grip", "Leg", "Shin", "Foot") else b
def _out(P, T, N):
    f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); bad = (f * N[T].sum(1)).sum(-1) < 0; T = T.copy(); T[bad] = T[bad][:, ::-1]; return T


# ---------------------------------------------------------------- trunks
def trunk(p, hips=(0.175, 0.14), waist=(0.165, 0.135), chest=(0.18, 0.135), belly=0.0, bust=0.0, neck=0.07, sh=0.07, seat=0.0, hump=0.0, collar=0.0):
    """Hips, waist and chest as (half width, half depth), shoulders to the arms, a neck opening. belly, bust = size of the bulge."""
    b = Body(); h, n = p.hip, p.neck; H = n - h; y = lambda t: p.lean * t ** 1.4
    b.ell((0, 0, h + 0.03), (hips[0], hips[1], 0.13), k=0.06); b.ell((0, y(0.36), h + H * 0.36), (waist[0], waist[1], H * 0.3), k=0.08); b.ell((0, y(0.68), h + H * 0.66), (chest[0], chest[1], H * 0.24), k=0.08)
    if belly: b.ell((0, waist[1] * 0.62 + y(0.3), h + H * 0.27), (waist[0] * 0.98, belly, H * 0.32), k=0.09)
    if bust: b.ell((0, chest[1] * 0.68 + y(0.6), h + H * 0.585), (chest[0] * 0.86, bust, H * 0.155), k=0.08)
    if seat: b.ell((0, -hips[1] * 0.7, h + 0.05), (hips[0] * 0.9, seat, 0.11), k=0.06)
    if hump: b.ell((0, p.S[1] - hump * 0.9, h + H * 0.74), (chest[0] * 0.8, hump, H * 0.24), k=0.08)
    yoke(b, p, sh); b.chain([(0, p.lean * 0.8, n - 0.07), (0, p.lean, n - 0.012 + collar)], [neck * 1.12, neck], k=0.045); return b
def with_legs(p, w, z0, k=0.7):
    """Weights w(P) of cloth over the thighs: each side goes along with its leg, the middle with both."""
    def f(P):
        q = k * sstep(p.hip + 0.05, p.hip - 0.16, P[:, 2]) * sstep(z0 + 0.02, z0 - 0.10, P[:, 2]); r = sstep(-0.09, 0.09, P[:, 0])
        return [(b, v * (1 - q)) for b, v in w(P)] + [("LegR", q * r), ("LegL", q * (1 - r))]
    return f
def cloth(p, pts, rad, name="skirt", stiff=70, damp=7, most=16, slot="bottom", regions=(), tris=900, flat=1.0, wave=0.0, folds=9, spring=True, sway=None, legs=0.7):
    """A skirt, coat tail or gown hanging from the body: straight hem, moves on a spring. pts = (y, z) from the waist down."""
    s = Body(); s.chain([(0, y, z) for y, z in pts], rad, k=0.02, flat=(1, flat) if flat != 1.0 else None); z0, z1 = pts[0][1], pts[-1][1]
    if wave: s.noise = lambda P: wave * np.sin(np.arctan2(P[..., 0], P[..., 1]) * folds) * np.clip((z0 - P[..., 2]) / (z0 - z1), 0, 1)
    s.box((0, 0, z1 - 0.3), (0.6, 0.6, 0.3), 0.012, k=0.018, cut=True)
    if callable(regions): regions = regions(s)
    if not spring: return p.vol(s, slot, "Body", regions, tris=tris)
    j = p.spring(name, "Body", (0, pts[0][0], z0), (0, pts[-1][0], z1), stiff, damp, most); a, c = z0 - (z0 - z1) * 0.75, z0 - (z0 - z1) * 0.1
    w = with_legs(p, lambda P: [("Body", sstep(a, c, P[:, 2])), (j, 1 - sstep(a, c, P[:, 2]))], z0, legs)
    p.jcloth = (j, w); p.vcloth = s; return p.vol(s, slot, w, regions, tris=tris)
def necklace(p, b, r=0.115, drop=0.05, n=17, size=0.0145, slot="white", z=None, y=None, a0=108):
    z = z if z is not None else p.neck - 0.035; y = y if y is not None else p.lean * 0.9
    for i in range(n):
        a = math.radians(-a0 + i * 2 * a0 / (n - 1)); q, m = b.snap((math.sin(a) * r, y + math.cos(a) * r, z - drop * (0.5 + 0.5 * math.cos(a)))); p.add(sphere(q + m * size * 0.55, size, 6, 9), slot, "Chest")

# ---------------------------------------------------------------- limbs
def hand(p, slot="skin", k=1.0, regions=()):
    """The right hand (mirror() makes the left): three fat fingers and a thumb, half open."""
    x, y, z = p.S[0], p.S[1], p.S[2] - p.L; b = Body()
    b.chain([(x, y, z + 0.03), (x, y, z - 0.02)], [0.03 * k, 0.032 * k], k=0.02)
    b.ell((x, y, z - 0.055 * k), (0.03 * k, 0.05 * k, 0.055 * k), k=0.02)
    for i, l in ((-1, 0.066), (0, 0.075), (1, 0.068)):
        c = y + i * 0.032 * k; q = z - 0.093 * k
        b.chain([(x - 0.002, c, q + 0.01), (x - 0.006, c + i * 0.003, q - l * 0.5 * k), (x - 0.02 * k, c + i * 0.004, q - l * k)], [0.0185 * k, 0.0185 * k, 0.017 * k], k=0.008)
    b.chain([(x - 0.004, y + 0.03 * k, z - 0.03 * k), (x - 0.012, y + 0.064 * k, z - 0.058 * k), (x - 0.02, y + 0.072 * k, z - 0.092 * k)], [0.021 * k, 0.019 * k, 0.0175 * k], k=0.014)
    kn = z - 0.098 * k
    def w(P): t = sstep(kn + 0.012, kn - 0.012, P[:, 2]) * (P[:, 1] < y + 0.052 * k); return [("HandR", 1 - t), ("GripR", t)]
    return p.vol(b, slot, w, regions, vox=0.0062, tris=460, smooth=1)

def yoke(b, p, r=0.07, drop=0.0, k=0.06, inn=0.03):
    """Shoulders: from the neck down to the joints of the arms, so that sleeve and shirt meet in one line."""
    x, y, z = p.S; n = p.neck; b.chain([(-(x - inn), y, z - drop), (0, y * 0.8, min(z + 0.035, n - r - 0.01)), (x - inn, y, z - drop)], [r * 0.92, r * 1.06, r * 0.92], k=k); return b

def arm(p, slot="top", r=(0.066, 0.052, 0.046), sleeve=1.0, regions=(), cuff=None, skin="skin", hand_slot=None, k=1.0, puff=0.0, bare=None, tris=620, rings=0, more=None):
    """Right arm with its hand, then mirrored. sleeve = how far down it reaches (0..1), below it bare skin of radii `bare`; cuff = slot of a rolled edge."""
    i0 = len(p.sh); x, y, z = p.S; L = p.L; e = z - L * p.el; w = p.limb("ArmR", "ForeR", "HandR", e, z - L)
    if sleeve < 0.97:
        q = bare or (r[0] * 0.72, r[1] * 0.78, r[2] * 0.8); b = Body(); t0 = z - L * sleeve + 0.04 if sleeve > 0 else z; fz = z - L * 0.62
        b.chain([(x + 0.004, y, t0)] + ([(x + 0.004, y, e)] if t0 > e + 0.02 else []) + [(x, y, z - L - 0.005)], q if t0 > e + 0.02 else q[1:], k=0.02)
        if fz < t0 - 0.04: b.ell((x, y + 0.004, fz), (q[1] * 1.08, q[1] * 1.12, L * 0.17), k=0.03)
        if more: more(b, x, y, z)
        p.vol(b, skin, w, vox=0.008, tris=620 if more else 380, ao=False)
    if sleeve > 0:
        zz = z - L * sleeve; b = Body(); ps = [(x - 0.028, y, z - 0.004), (x + 0.004, y, z - L * 0.17), (x + 0.008, y, (z + e) / 2)]; rs = [r[0] * 0.82, r[0], r[0] * 0.97]
        if sleeve > p.el: ps += [(x + 0.006, y, e), (x, y, zz)]; rs += [r[1] + puff * 0.4, r[2]]
        else: ps[2] = (x + 0.008, y, zz); rs[2] = r[0] * 0.98
        b.chain(ps, rs, k=0.03)
        for i in range(rings): t = (i + 0.5) / rings; b.ell((x + 0.004, y, z - 0.02 - (L * sleeve - 0.03) * t), (r[0] * 1.12 - (r[0] - r[2]) * t * 0.8, r[0] * 1.12 - (r[0] - r[2]) * t * 0.8, L * sleeve / rings * 0.5), k=0.012)
        if puff: b.ell((x, y, zz + 0.05), (r[2] + puff, r[2] + puff, 0.06), k=0.04)
        b.box((x, y, zz - 0.2), (0.2, 0.2, 0.2), 0.012, k=0.012, cut=True)   # a straight hem
        p.vol(b, slot, w, regions, vox=0.009, tris=tris)
        if cuff: rr = r[2] if sleeve > p.el else r[0] * 0.98; m = lathe([(rr * 0.6, 0.002), (rr + 0.004, 0), (rr + 0.012, 0.008), (rr + 0.012, 0.03), (rr + 0.004, 0.038), (rr * 0.6, 0.036)], 18, (x, y, zz - 0.004)); p.add(m, cuff, w)
    hand(p, hand_slot or skin, k); p.mirror(i0); return p

def leg(p, slot="bottom", r=(0.092, 0.072, 0.066), to=1.0, regions=(), skin="skin", bare=(0.062, 0.05, 0.042), shoe=None, sock=None, sock_to=0.3, out=8.0, tris=560, flare=0.0):
    """Right leg and shoe, then mirrored. to = how far down the trousers reach (1 = the ankle), sock_to = how far up a sock comes."""
    i0 = len(p.sh); x = p.legx; h = p.hip; a = p.ankle; kn = p.knee; w = p.limb("LegR", "ShinR", "FootR", kn, a + 0.01, 0.045)
    if to < 0.95:
        # (it ends a hand's breadth inside the trousers, or it comes through them at the knee)
        t = h - 0.05 if to <= 0 else min(h - 0.05, h - (h - a) * to + 0.04); b = Body()
        b.chain([(x, 0, h - 0.05), (x, 0.004, kn), (x, 0, a - 0.02)], bare, k=0.02); b.ell((x, -0.012, kn - (kn - a) * 0.4), (bare[1] * 1.06, bare[1] * 1.14, (kn - a) * 0.36), k=0.03)
        if to > 0: b.box((x, 0, t + 0.3), (0.25, 0.25, 0.3), 0.006, k=0.01, cut=True)
        p.vol(b, skin, w, [(sock, below(a + (h - a) * sock_to))] if sock else (), vox=0.009, tris=420, ao=False)
    if to > 0:
        zz = h - (h - a) * to; b = Body(); ps = [(x * 0.92, 0, h), (x, 0.004, max(kn, zz + 0.01))]; rs = [r[0], r[1]]
        if zz < kn - 0.02: ps.append((x, 0, zz + 0.012)); rs.append(r[2] + flare)
        else: rs[1] = r[1] + flare
        b.chain(ps, rs, k=0.03); b.box((x, 0, zz - 0.2), (0.25, 0.25, 0.2), 0.012, k=0.014, cut=True)
        p.vol(b, slot, w, regions, vox=0.0095, tris=tris)
    if shoe: shoe(p, x, out)
    p.mirror(i0); return p

def turn(m, x, deg):
    """Toes out: turns a mesh round the ankle at x."""
    P, T, N = m; R = rz(-deg); return (P - V(x, 0, 0)) @ R.T + V(x, 0, 0), T, N @ R.T

def shoe(p, x, out, L=0.25, w=0.062, h=0.085, slot="shoe", sole="sole", toe=None, sole_h=0.032, regions=(), high=0.0, heel=0.0, tris=460):
    """A chunky trainer: puffy, a big toe box, a thick sole that is part of the same shell."""
    y0 = -0.085; b = Body(); m = y0 + L * 0.5
    b.ell((x, y0 + L * 0.30, h * 0.52), (w * 0.95, L * 0.31, h * 0.62), k=0.03); b.ell((x, y0 + L * 0.70, h * 0.40), (w * 1.12, L * 0.31, h * 0.52), k=0.05)
    b.chain([(x, -0.012, h * 0.6), (x, -0.004, p.ankle + 0.035 + high)], [w * 0.86, w * 0.84], k=0.03); b.box((x, 0, -0.1), (0.3, 0.4, 0.1), 0.004, k=0.01, cut=True)
    if high >= 0: b.box((x, 0, p.ankle + 0.03 + high + 0.1), (0.2, 0.2, 0.1), 0.006, k=0.012, cut=True)
    reg = [(sole, below(sole_h))] + ([(toe, lambda P, N: P[:, 1] - (m + L * 0.24), [slot])] if toe else []) + list(regions); P, T, N = b.mesh(0.0085, tris)
    n0 = len(p.sh); p.add((P, T, N), slot, "FootR", reg, None); q = p.sh[n0]; P2, _, N2 = turn((q[0], None, q[2]), x, out); p.sh[n0] = (P2, q[1], N2) + q[3:]
    if high >= 0: r, z = w * 0.84, p.ankle + 0.03 + high; p.add(lathe([(r * 0.7, -0.008), (r + 0.003, -0.012), (r + 0.009, -0.002), (r + 0.006, 0.009), (r * 0.7, 0.012)], 16, (x, -0.004, z)), slot, "FootR")   # a rolled rim round the leg
def foot_wear(**kw): return lambda p, x, out: shoe(p, x, out, **kw)


# ---------------------------------------------------------------- heads
CR = V(0, 0.0, 0.232)      # middle of everybody's cranium above the neck joint: hair and hats of the crowd are made for this one
CRR = V(0.196, 0.19, 0.2)  # its half sizes

def skull(jaw=(0.165, 0.15, 0.11), jz=0.12, jy=0.022, chin=0.0, chinw=0.05, cheeks=0.0, brow=0.0, top=1.0, neck=0.06, neck_to=-0.09, wide=1.0):
    """The head without nose and ears."""
    b = Body(); b.ell(CR, CRR * V(wide, 1, top), k=0.05, tag="skull"); b.ell((0, jy, jz), jaw, k=0.09, tag="jaw")
    if chin > 0: b.ell((0, jy + jaw[1] * 0.72, jz - jaw[2] * 0.72), (chinw, 0.045, chin), k=0.05, tag="jaw")
    if cheeks > 0: b.ell((0.105, 0.105, 0.135), (cheeks, cheeks * 0.8, cheeks * 0.9), k=0.05, tag="jaw", sym=True)
    if brow > 0: b.chain([(-0.09, 0.16, 0.305), (0.09, 0.16, 0.305)], brow, k=0.05, tag="skull")
    b.chain([(0, -0.012, neck_to), (0, -0.005, 0.07)], [neck * 1.1, neck], k=0.045, tag="neck"); return b
def nose(b, kind, z=0.165, s=1.0):
    y = 0.178
    if kind == "button": b.ell((0, y + 0.012, z), (0.032 * s, 0.03 * s, 0.028 * s), k=0.014, tag="nose")
    elif kind == "ball": b.ell((0, y + 0.03 * s, z), (0.047 * s, 0.045 * s, 0.043 * s), k=0.016, tag="nose")
    elif kind == "long": b.chain([(0, y - 0.01, z + 0.05), (0, y + 0.045 * s, z + 0.012), (0, y + 0.075 * s, z - 0.03 * s)], [0.018, 0.026 * s, 0.036 * s], k=0.02, tag="nose")
    elif kind == "point": b.chain([(0, y - 0.01, z + 0.03), (0, y + 0.075 * s, z + 0.012)], [0.03 * s, 0.011 * s], k=0.02, tag="nose")
    elif kind == "wide": b.ell((0, y + 0.018, z), (0.05 * s, 0.034 * s, 0.03 * s), k=0.02, tag="nose"); b.ell((0.036 * s, y + 0.008, z - 0.006), (0.024 * s, 0.024 * s, 0.021 * s), k=0.014, tag="nose", sym=True)
    elif kind == "hook": b.chain([(0, y - 0.01, z + 0.06), (0, y + 0.05 * s, z + 0.035), (0, y + 0.062 * s, z - 0.012), (0, y + 0.04 * s, z - 0.035 * s)], [0.018, 0.025 * s, 0.025 * s, 0.018 * s], k=0.018, tag="nose")
    elif kind == "drop": b.chain([(0, y - 0.01, z + 0.045), (0, y + 0.03 * s, z - 0.004), (0, y + 0.034 * s, z - 0.035 * s)], [0.02, 0.034 * s, 0.044 * s], k=0.02, tag="nose")
    return b
def ears(b, s=1.0, out=0.0, z=0.185, y=-0.01):
    b.ell((0.196 + 0.02 * s + out, y, z), (0.025 * s + 0.008, 0.036 * s, 0.05 * s), k=0.02, tag="ear", sym=True, R=rz(-22))
    b.ell((0.196 + 0.05 * s + out, y + 0.022 * s, z + 0.004), (0.02 * s, 0.018 * s, 0.03 * s), k=0.012, tag="ear", cut=True); b.ell((-(0.196 + 0.05 * s + out), y + 0.022 * s, z + 0.004), (0.02 * s, 0.018 * s, 0.03 * s), k=0.012, tag="ear", cut=True); return b

def at_head(p, m): return xf(m, (0, p.lean, p.neck), None, p.hs) if hasattr(p, "neck") else m
class HeadSpace:
    """Volumes and fields of a head are written round the neck joint; this moves them onto the person."""
    def __init__(s, p): s.p = p; s.o = V(0, p.lean, p.neck) if hasattr(p, "neck") else V(0, 0, 0); s.k = p.hs if hasattr(p, "hs") else 1.0
    def field(s, f):
        g = lambda P, N: f((P - s.o) / s.k, N) * s.k
        if hasattr(f, "lin"): g.lin = [(lambda P, N, q=q: q((P - s.o) / s.k, N) * s.k) for q in f.lin]
        return g
    def place(s, m): return xf(m, s.o, None, s.k)
def on_head(p, b, paint, regions=(), vox=0.0085, tris=1200, ao=True, bone="Head", smooth=2, glow=0.0):
    """A volume in head space (hair, hat, beard)."""
    h = HeadSpace(p); m = b.mesh(vox, tris, 1.0, smooth)
    def occ(P, N):
        Q = (P - h.o) / h.k; a = 1.0
        for e in (0.02, 0.05): a = a * (0.74 + 0.26 * np.clip(b.dist(Q + N * e) / e, 0, 1))
        return 0.55 + 0.45 * a
    if callable(bone): g = bone; bone = lambda P: g((P - h.o) / h.k)
    return p.add(h.place(m), paint, bone, [(r[0], h.field(r[1])) + tuple(r[2:]) for r in regions], occ if ao else None, glow)
def bit(p, m, paint, bone="Head", regions=(), glow=0.0):
    """A plain mesh in head space (glasses, earrings, needles)."""
    h = HeadSpace(p); return p.add(h.place(m), paint, bone, [(r[0], h.field(r[1])) + tuple(r[2:]) for r in regions], None, glow)

def scalp(line=0.335, slope=0.4, ear=0.035, back=0.1, grow=0.018, k=0.03, lift=0.012, under=None):
    """A cap of hair: line = height of the hairline above the eyes, slope = how it falls towards the ears, ear = where the face ends, back = its lower edge,
    under = cut off above this height (a hat sits on it)."""
    b = Body(); b.ell(CR + V(0, -0.01, lift), CRR + grow, k=0.02); q = math.sqrt(1 + slope * slope)
    b.fn(lambda P: np.maximum((P[..., 2] - line - slope * (P[..., 1] - 0.16)) / q, ear - P[..., 1]), (-0.4, ear - 0.02, -0.1), (0.4, 0.4, 0.5), k=k, cut=True)
    if under: b.box((0, 0, under + 0.3), (0.5, 0.5, 0.3), 0.01, k=0.01, cut=True)
    b.box((0, 0, back - 0.3), (0.5, 0.5, 0.3), 0.01, k=k, cut=True); return b
def tilted(z, tilt=0.0, h=0.03):
    """A hat's ribbon: a band h high from height z up, tilted like the hat."""
    n = rx(tilt) @ V(0, 0, 1); return _lin(lambda P, N: np.minimum((P - V(0, 0, z)) @ n, (P - V(0, 0, z + h)) @ -n), lambda P, N: (P - V(0, 0, z)) @ n, lambda P, N: (P - V(0, 0, z + h)) @ n)
def tufts(b, pts, k=0.02):
    """Locks: each a list of points followed by its radii."""
    for q, r in pts: b.chain(q, r, k=k)
    return b
def cap_shell(grow=0.03, z=0.25, tilt=0.0, lift=0.01, top=1.0, back=0.0):
    """The part of a hat that sits round the cranium, cut off at height z (tilt = degrees, front up)."""
    b = Body(); b.ell(CR + V(0, -0.005 - back, lift), (CRR + grow) * V(1, 1, top), k=0.02); b.box((0, 0, z - 0.3), (0.6, 0.6, 0.3), 0.012, k=0.016, R=rx(tilt), cut=True); return b

def head(p, b, blush=0.034, bx=0.105, bz=0.128, tris=1500, regions=(), nose_slot="nose"):
    """The skin of a head: nose and cheeks a little redder, cut in with soft round edges."""
    def nf(P, N):
        E = [q["fn"](P) for q in b.parts if q["tag"] == "nose"]
        return 0.004 - np.minimum.reduce(E) if E else np.full(len(P), -1.0)
    reg = [(nose_slot, nf)] + ([("blush", disc(bx, bz, blush, 1, blush * 0.8, True), ["skin"])] if blush else []) + list(regions)
    p.skull_ = b; return on_head(p, b, "skin", reg, vox=0.0085, tris=tris)

def face(p, ex=0.074, ez=0.215, rx_=0.056, rz_=0.064, mz=0.075, mw=0.055, k=(1.0, 1.0)):
    """Where the game puts eyes and mouth (head space). k = size of the left and the right eye."""
    p.mark("eye", (ex, 0, ez), (rx_, k[0], rz_)); p.mark("mouth", (0, 0, mz), (mw, k[1], 0)); return p

def hold(p, y=0.0):
    """Closed fingers do not need a volume: nothing to do, here for symmetry."""
    return p

def glasses(p, r=0.07, x=0.076, z=0.215, y=0.205, wire=0.008, slot="dark", square=False, lens=None, rh=None, arm_z=0.0):
    """Frames in front of the eyes, with arms to the ears."""
    rh = rh or r; n = 26; a = np.linspace(0, 2 * np.pi, n + 1); e = 4.0 if square else 2.0
    for k in (1, -1):
        c, s_ = np.cos(a), np.sin(a); X = np.sign(c) * np.abs(c) ** (2 / e) * r; Z = np.sign(s_) * np.abs(s_) ** (2 / e) * rh; pts = np.stack([k * x + X, y - 0.35 * (np.abs(k * x + X) - 0.02).clip(0) ** 1.6 * 2.2, z + Z], 1)
        bit(p, tube(pts, wire, 7, cap=False), slot)
        xo = x + r; yo = pts[:, 1][np.argmax(np.abs(pts[:, 0]))]; bit(p, tube(spline([(k * xo, yo, z + 0.012 + arm_z), (k * 0.205, 0.08, z + 0.012 + arm_z), (k * 0.212, -0.03, z - 0.005 + arm_z)], 4), wire * 0.85, 6), slot)
        if lens:
            q = np.stack([k * x + X[:-1] * 0.96, pts[:-1, 1] - 0.002, z + Z[:-1] * 0.96], 1); c0 = q.mean(0) + V(0, 0.004, 0); P = np.vstack([q, c0]); T = np.array([(i, (i + 1) % n, n) for i in range(n)], dtype=np.int32); N = np.tile(V(0, 1.0, 0), (len(P), 1)); T = _out(P, T, N)
            bit(p, (np.vstack([P, P - V(0, 0.004, 0)]), np.vstack([T, T[:, ::-1] + len(P)]), np.vstack([N, -N])), lens)
    bit(p, tube(spline([(-x + r * 0.96, y, z + 0.012), (0, y + 0.012, z + 0.022), (x - r * 0.96, y, z + 0.012)], 5), wire, 7), slot); return p

def button(p, b, x, z, r=0.013, slot="white", bone=None, front=1):
    q = V(x, front * 0.6, z)[None]
    for _ in range(60): q[:, 1] -= front * max(b.dist(q)[0], 0) * 0.8
    n = b.grad(q, 0.008)[0]; return p.add(sphere(q[0] + n * 0.003, (r, r * 0.55, r), 7, 12), slot, bone or p.spine())
