"""Plants of the aquascapes and the parts bigger pieces borrow from them."""
from s_kit import *

def dirv(a, e): a, e = math.radians(a), math.radians(e); return V(math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e))
def rosette(s, cell, p, n, L, w, el=(20, 75), prof=None, arch=0.3, up=UP, tint=1.0, stalk=0.0, seg=6, fold=0.12, sway=0.4, a0=None, spread=360, var=0.15, stc=(0.7, 1.0, 0.5)):
    """Leaves out of one spot. el = lowest / highest rise in degrees, arch = how much they bow down, stalk = share of the length that is a bare stalk."""
    p = V(*p); M = np.array(Vector((0, 0, 1)).rotation_difference(Vector(V(*up))).to_matrix()); a0 = s.r.rand() * 360 if a0 is None else a0
    for i in range(n):
        f = (i + 0.5) / n; a = a0 + (i * 137.5 if spread == 360 else (s.r.rand() - 0.5) * spread); e = el[1] + (el[0] - el[1]) * f + (s.r.rand() - 0.5) * 14; l = L * (0.72 + 0.4 * s.r.rand()); d = M @ dirv(a, e); u = M @ UP; g = (1 - var + 2 * var * s.r.rand()) * (np.asarray(tint, float) * np.ones(3)); q = p
        if stalk: q = p + d * l * stalk; s.twig([p, (p + q) / 2 + u * l * stalk * 0.06, q], w * 0.06, "drift", V(*stc) * 1.2, 4, sway * 0.3, dep=0.5); l2 = l * (1 - stalk)
        else: l2 = l
        o = nz(d - u * (d @ u)) if abs(d @ u) < 0.98 else M @ dirv(a, 0); s.blade(cell, [q, q + d * l2 * 0.45 + u * l2 * arch * 0.12, q + d * l2 * 0.82 + (o * 0.3 - u) * l2 * arch * 0.25, q + d * l2 * 0.98 + (o * 0.1 - u) * l2 * arch * 0.62], w * (0.85 + 0.3 * s.r.rand()), prof, u, seg, fold, g, (0.25 + 0.3 * f * 0, 1.0), sway, 0.3, nz(d * 0.5 + u))
def stems(s, cell, P, h, w, tint=1.0, lean=0.12, cross=3, seg=4, sway=0.8, bend=0.12, var=0.15, dep=(0.35, 1.0)):
    """Upright shoots: each is a few pictures standing crosswise in each other."""
    P = np.asarray(P, float); n = len(P); r = s.r; D = nz(UP + r.normal(size=(n, 3)) * V(lean, lean, 0)); h = np.broadcast_to(h, n) * (0.82 + 0.36 * r.rand(n)); g = (1 - var + 2 * var * r.rand(n, 1)) * np.asarray(tint, float); b = r.normal(size=(n, 3)) * V(bend, bend, 0); a0 = r.rand(n) * np.pi
    for k in range(cross): a = a0 + np.pi * k / cross; S = np.stack([np.cos(a), np.sin(a), 0 * a], 1); s.card("leaf", cell, P, D, nz(S - D * (S * D).sum(1, keepdims=True)), h, h * w, nz(np.stack([-np.sin(a), np.cos(a), 0 * a], 1) * 0.25 + UP * 0.6 + V(0, -0.35, 0)), g, dep, sway, b, seg)
def tuft(s, p, R, n, h, tint=1.0, sway=0.7, spread=0.55, w=0.95, seg=3, cell="grass", droop=0.25, base=None, dep=(0.15, 1.0)):
    """A round bush of grass: pictures that lean outwards from the middle."""
    r = s.r; a = r.rand(n) * 2 * np.pi; q = np.sqrt(r.rand(n)); O = np.stack([np.cos(a), np.sin(a), 0 * a], 1); B = V(*p) + O * (q * R)[:, None] * 0.8; D = nz(UP + O * (q * spread * 1.25)[:, None] + r.normal(size=(n, 3)) * 0.1); S = nz(np.cross(D, nz(O + r.normal(size=(n, 3)) * 0.7 + 1e-3))); hh = h * (0.7 + 0.45 * r.rand(n)) * (1 - 0.3 * q ** 3); s.card("leaf", cell, B, D, S, hh, hh * w, nz(O * (0.4 + 0.5 * q)[:, None] + UP * 0.7), (0.82 + 0.36 * r.rand(n, 1)) * np.asarray(tint, float), dep, sway, O * droop + V(0, 0, -droop * 0.45), seg)
def carpet(s, m, dens=130, h=0.024, mask=None, tint=1.0, cell="carpet", kind="leaf", lean=0.4):
    """Ground cover on a mesh."""
    B, N, k = s.scatter(m, int(dens * area(m, mask) * 100), mask); n = len(B); r = s.r
    if n == 0: return
    D = nz(N + nz(r.normal(size=(n, 3))) * lean + UP * 0.3); S = nz(np.cross(D, nz(r.normal(size=(n, 3))))); hh = h * (0.7 + 0.6 * r.rand(n)) * (0.6 + 0.4 * k); s.card(kind, cell, B - D * hh[:, None] * 0.15, D, S, hh, hh * 1.25, nz(N * 0.7 + UP * 0.4 + D * 0.3), (0.8 + 0.4 * r.rand(n, 1)) * np.asarray(tint, float), (0.05, 1.0), 0.35)
def area(m, mask=None):
    P, T, N = m; a = P[T]; ar = np.linalg.norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]), axis=1) / 2; return (ar * (1 if mask is None else np.clip(mask(a.mean(1), nz(N[T].mean(1))), 0, 1))).sum()  # m2 -> dens is per dm2
def mound(s, c, r, h, mat="soil", seed=1, f=10, bumps=0.25, tint=1.0, shape=None):
    """A low hill of soil: a grid, highest in the middle, that dives below the floor at its rim."""
    n = f * 2 + 1; g = np.linspace(-1, 1, n); X, Y = np.meshgrid(g, g); k = np.maximum(np.abs(X), np.abs(Y)); l = np.hypot(X, Y) + 1e-9; X, Y = X * k / l, Y * k / l; R = np.hypot(X, Y); q = np.stack([X * 2 + seed * 3.1, Y * 2, 0 * X + seed], -1); e = 1 + bumps * (fbm(np.stack([np.cos(np.arctan2(Y, X)) * 1.3 + seed, np.sin(np.arctan2(Y, X)) * 1.3, 0 * X], -1), 1, seed) - 0.5) * 2; Z = h * (1 - R ** 2.2) * (1 + bumps * (fbm(q, 1.4, seed + 5) - 0.5) * 1.6) - 0.012 * R ** 4 - 0.004; P = np.stack([c[0] + X * r[0] * e, c[1] + Y * r[1] * e, Z + (c[2] if len(c) > 2 else 0)], -1).reshape(-1, 3); T = grid_tris(n, n); N = normals(P, T)
    if N[:, 2].mean() < 0: T = T[:, ::-1].copy(); N = -N
    m = (P, T, N); s.solid(m, mat, tint); return m

# ------------------------------------------------ single plants for the shop
def javafern():
    s = Piece("S_JavaFern", 11); L = Limbs().add([(-0.06, 0.0, 0.004), (-0.02, 0.005, 0.017), (0.03, 0, 0.018), (0.07, 0.01, 0.004)], [0.007, 0.011, 0.01, 0.005], wob=0.004); s.wood(L, "bark", 500)
    for x, y, n, l in ((-0.03, 0, 9, 0.17), (0.02, 0.01, 11, 0.21), (0.05, -0.01, 8, 0.15)): rosette(s, "javafern", (x, y, 0.018), n, l, 0.036, (18, 82), None, 0.45, seg=7, sway=0.5)
    return s.done()
def bolbitis():
    s = Piece("S_Bolbitis", 12); s.rock((0, 0, 0.012), (0.06, 0.045, 0.026), "boulder", f=6, cuts=18)
    for x, y, n, l in ((-0.02, 0, 10, 0.2), (0.025, 0.012, 9, 0.17)): rosette(s, "bolbitis", (x, y, 0.03), n, l, 0.085, (15, 80), None, 0.4, seg=6, sway=0.5)
    return s.done()
def anubias():
    s = Piece("S_Anubias", 13); L = Limbs().add([(-0.07, 0.0, 0.004), (-0.02, 0.004, 0.02), (0.04, 0, 0.018), (0.075, 0.01, 0.004)], [0.006, 0.0095, 0.009, 0.005], wob=0.004); s.wood(L, "bark", 460, tint=V(0.8, 1.0, 0.6))
    for x, y, n, l in ((-0.045, 0, 6, 0.09), (-0.005, 0.005, 9, 0.12), (0.04, -0.005, 7, 0.095)): rosette(s, "anubias", (x, y, 0.02), n, l, 0.044, (8, 78), None, 0.5, stalk=0.42, seg=5, sway=0.25)
    return s.done()
def buce():
    s = Piece("S_Buce", 14); m = s.rock((0, 0, 0.018), (0.062, 0.048, 0.034), "river", f=7, cuts=20)
    for i in range(7): B, N, _ = s.scatter(m, 1, lambda P, N: N[:, 2] > 0.35); rosette(s, "buce", B[0], 7, 0.062, 0.02, (10, 75), None, 0.45, up=nz(N[0] + UP), stalk=0.2, seg=4, sway=0.2, tint=[(1, 1, 1), (1.25, 0.95, 0.8), (0.9, 1.15, 1.1)][i % 3])
    return s.done()
def vallis():
    s = Piece("S_Vallis", 15); r = s.r; carpet(s, mound(s, (0, 0), (0.07, 0.05), 0.014, seed=3, f=5), 60, 0.02)
    for i in range(34):
        c = V((r.rand() - 0.5) * 0.09, (r.rand() - 0.5) * 0.05, 0.004); h = 0.26 + 0.17 * r.rand(); a = r.rand() * 360; o = dirv(a, 0); k = 0.05 + 0.1 * r.rand(); g = 0.8 + 0.4 * r.rand(); s.blade("vallis", [c, c + V(0, 0, h * 0.4) + o * k * 0.12, c + V(0, 0, h * 0.8) + o * k * 0.5, c + V(0, 0, h * 0.97) + o * k * 1.2], 0.0115, None, o, 9, 0.1, g, (0.2, 1), 1.0, 0.3, nz(o * 0.5 + UP * 0.6 + V(0, -0.4, 0)), (r.rand() - 0.5) * 120)
    return s.done()
def hygro():
    s = Piece("S_Hygro", 16); r = s.r; carpet(s, mound(s, (0, 0), (0.075, 0.055), 0.014, seed=4, f=5), 60, 0.02)
    for i in range(11):
        c = V((r.rand() - 0.5) * 0.11, (r.rand() - 0.5) * 0.06, 0.004); h = 0.2 + 0.16 * r.rand(); o = V((r.rand() - 0.5), (r.rand() - 0.5), 0) * 0.09; C = spline([c, c + V(0, 0, h * 0.5) + o * 0.3, c + V(0, 0, h) + o], 5); s.twig(C, [0.0028, 0.0018], "drift", V(1.1, 1.6, 0.6), 4, 0.8, dep=0.6); n = 8
        for j in range(2, n + 1):
            t = j / n; q = C[int(t * (len(C) - 1))]; a = 90 * j + i * 40
            for sd in (0, 180): d = dirv(a + sd, 22 + 48 * t ** 3); l = 0.062 * (1.05 - 0.45 * t ** 4); s.blade("hygro", [q, q + d * l * 0.5 + UP * 0.004, q + d * l - UP * l * 0.2 * (1 - t)], 0.0225, None, UP, 4, 0.12, 0.85 + 0.35 * t, (0.45 + 0.4 * t, 1), 0.8 * t, 0.4, nz(d + UP))
    return s.done()
def lily():
    s = Piece("S_Lily", 17); r = s.r; carpet(s, mound(s, (0, 0), (0.06, 0.045), 0.014, seed=5, f=5), 60, 0.02)
    for i in range(11):
        c = V((r.rand() - 0.5) * 0.05, (r.rand() - 0.5) * 0.03, 0.004); a = i * 137.5; k = 0.05 + 0.12 * r.rand(); h = 0.2 + 0.24 * r.rand(); o = dirv(a, 0); e = c + o * k + V(0, 0, h); s.twig(spline([c, c + V(0, 0, h * 0.5) + o * k * 0.25, e], 5), [0.0016, 0.0011], "drift", V(1.0, 1.5, 0.6), 4, 0.9, dep=0.7); n = nz(UP + o * 0.35 + r.normal(size=3) * 0.15); x = nz(np.cross(V(o[1], -o[0], 0.01), n)); R = 0.034 + 0.016 * r.rand(); s.card("leaf", "lily", (e - x * R)[None], x[None], np.cross(x, n)[None], 2 * R, 2 * R, n[None], np.full((1, 3), 0.85 + 0.3 * r.rand()), (0.9, 1.0), 0.95, None, 1)
    return s.done()
def feather():
    s = Piece("S_Feather", 18); r = s.r; P = np.stack([(r.rand(9) - 0.5) * 0.13, (r.rand(9) - 0.5) * 0.07, np.zeros(9)], 1); carpet(s, mound(s, (0, 0), (0.08, 0.055), 0.014, seed=6, f=5), 60, 0.02); stems(s, "feather", P, 0.3 * (0.6 + 0.55 * r.rand(9)), 0.36, (1.0, 1.0, 1.0), 0.12); return s.done()
def rotala():
    s = Piece("S_Rotala", 19); r = s.r; carpet(s, mound(s, (0, 0), (0.085, 0.06), 0.014, seed=7, f=5), 60, 0.02)
    for lv in range(3): # shoots in three storeys, the tallest at the back
        n = 26; P = np.stack([(r.rand(n) - 0.5) * 0.15, (r.rand(n) - 0.5) * 0.05 + 0.02 * lv - 0.02, np.full(n, 0.045 * lv)], 1); stems(s, "rotala", P, 0.09 + 0.02 * lv, 0.5, (1.1, 0.95 - 0.05 * lv, 0.9), 0.2, 2, 2, dep=(0.3 + 0.1 * lv, 1.0))
    return s.done()
def grass(): s = Piece("S_Grass", 20); tuft(s, (0, 0, 0), 0.055, 70, 0.125, (0.95, 1.08, 0.8)); return s.done()
def grassbig(): s = Piece("S_GrassBush", 21); tuft(s, (0, 0, 0), 0.12, 190, 0.21, (0.95, 1.1, 0.75), spread=0.75, droop=0.35); return s.done()
def carpetpatch():
    s = Piece("S_Carpet", 22); m = mound(s, (0, 0), (0.125, 0.085), 0.026, seed=9, f=9); carpet(s, m, 190, 0.02, lambda P, N: P[:, 2] > -0.004); return s.done()
def frogbit():
    """Floats: its waterline is z = 0."""
    s = Piece("S_Frogbit", 23); r = s.r
    for i in range(15):
        a = i * 2.4; d = 0.115 * math.sqrt(i / 14); x, y = d * math.cos(a) * 1.3, d * math.sin(a); R = 0.034 + 0.012 * r.rand(); b = r.rand() * 6.28; X = V(math.cos(b), math.sin(b), 0); s.card("leaf", "frogbit", (V(x, y, 0.002 + 0.0007 * i) - X * R)[None], X[None], np.cross(X, UP)[None], 2 * R, 2 * R, UP[None], np.full((1, 3), 0.85 + 0.3 * r.rand()), (0.95, 1.0), 0.0, None, 1)
        n = 3; k = r.rand(n) * 3.14; S = np.stack([np.cos(k), np.sin(k), 0 * k], 1); s.card("moss", "roots", np.tile([x, y, 0.001], (n, 1)), np.tile([0, 0, -1.0], (n, 1)), S, 0.05 + 0.08 * r.rand(n), 0.05, np.tile([0, -0.7, 0.7], (n, 1)), np.tile([1.0, 1.05, 0.9], (n, 1)), (0.95, 0.75), 1.0, None, 2)
    return s.done(floor=False)
PLANTS = [javafern, bolbitis, anubias, buce, vallis, hygro, lily, feather, rotala, grass, grassbig, carpetpatch, frogbit]
