"""What stands at the water's edge: waterfalls, mangroves, logs and stones to climb out on, floating plants, jungle plants (vivariums, docs/VIVARIUMS.md).
Pieces that float have their water line at z = 0. FALLS = where the water runs over a waterfall rock: (x, y, z, half width), the game draws it."""
from s_scapes import *

FALLS = {}
WETST = V(0.62, 0.68, 0.7); MOSSY = V(1.05, 1.12, 0.7); LUSH = V(1.0, 1.1, 0.75)

# ================================================================= falling water
def fallrock(name, seed, H, W, steps, w):
    """A mossy rock with ledges the water falls over. steps = [(height of the ledge, how far it stands out)] from the top down."""
    s = Piece(name, seed); q = rn(seed); n = len(steps); F = []
    # the rock behind and beside the water
    for i in range(int(H / 0.075) + 2):
        z = 0.02 + i * 0.075
        if z > H * 0.97: break
        for sd in (-1, 1): r = W * (0.3 - 0.1 * z / H) * (0.85 + 0.35 * q.rand()); m = s.rock((sd * (w * 1.25 + r * 0.55), 0.045 - 0.06 * (1 - z / H) + 0.02 * q.rand(), z), (r, r * 0.8, 0.06 + 0.02 * q.rand()), "boulder", 0, 0, q.rand() * 60 - 30, f=7, cuts=16, soft=0.07, rough=0.07, lay=0.12, nl=3, tint=WETST * (0.75 + 0.45 * q.rand())); mossy(s, m, ("java", "cushion", "star")[i % 3], 95, 0.02, 0.35, 0.8, 0.9, 13, MOSSY, bt=V(0.85, 0.95, 0.6))
        s.rock((0, 0.065, z), (w * 1.9, 0.055, 0.062), "slate", 0, 0, q.rand() * 20 - 10, f=7, cuts=16, rough=0.06, lay=0.1, nl=3, tint=WETST * 0.62)
    prev = None
    for i, (z, y) in enumerate(steps):
        s.rock((0, 0.03 - y * 0.5, z - 0.03), (w * 1.75, 0.045 + y * 0.52, 0.032), "slate", 0, 0, q.rand() * 8 - 4, f=9, cuts=14, soft=0.05, rough=0.04, flat=0.7, tint=WETST * (0.72 + 0.12 * i))
        top = z + 0.006; back = 0.04 if prev is None else prev[1] - 0.012; lip = -(y + 0.012)
        if prev is not None: F += [(0, prev[1] - 0.006, (prev[2] + top) / 2 + 0.01, w * 0.9), (0, prev[1] - 0.012, top + 0.004, w * 0.96)]
        F += [(0, back - 0.012 if prev is not None else back, top, w * 0.92), (0, (back + lip) / 2, top, w), (0, lip, top - 0.001, w * 0.9)]; prev = (0, lip, top)
    F += [(0, prev[1] - 0.007, prev[2] * 0.55, w * 0.86), (0, prev[1] - 0.011, -0.01, w * 0.98)]
    for sd in (-1, 1): # stones at the foot
        for k in range(3): r = 0.02 + 0.018 * q.rand(); s.rock((sd * (w * 1.1 + 0.035 * k), prev[1] + 0.005 - 0.012 * k, r * 0.4), (r * 1.3, r, r * 0.85), "river", 0, 0, q.rand() * 180, f=5, cuts=18, soft=0.12, tint=WETST * (0.7 + 0.5 * q.rand()))
    a = s_all(s); keepoff = lambda P, N: sstep(w * 1.15, w * 1.5, np.abs(P[:, 0])) * sstep(0.1, 0.45, N[:, 2]) * sstep(0.03, 0.08, P[:, 2]); ferns(s, a, max(5, int(H * 22)), 0.085, keepoff, "fern", 0.42, (5, 8), LUSH, (5, 70)); ferns(s, a, max(3, int(H * 10)), 0.05, keepoff, "fittonia", 0.55, (5, 8), 1.1); ferns(s, a, max(2, int(H * 7)), 0.09, keepoff, "brom", 0.24, (9, 13), 1.05, (12, 70), 0.35); sprigs(s, a, int(H * 60), 0.05, "selag", keepoff, LUSH, 0.95)
    FALLS[name] = F; return s.done()
def waterfall(): return fallrock("S_Waterfall", 301, 0.36, 0.3, [(0.31, 0.025), (0.19, 0.065), (0.085, 0.105)], 0.036)
def waterfalltall(): return fallrock("S_WaterfallTall", 302, 0.58, 0.36, [(0.52, 0.02), (0.36, 0.055), (0.19, 0.1), (0.08, 0.15)], 0.048)
def brookstones():
    """A little brook that runs down the bank: stands on the slope, its foot in the pond."""
    s = Piece("S_BrookStones", 303); q = rn(303); w = 0.03; F = []
    for i in range(4): z = 0.115 - 0.032 * i; y = 0.1 - 0.062 * i; s.rock((0.01 * math.sin(i * 2), y, z - 0.022), (w * 1.9, 0.052, 0.026), "slate", 0, 0, q.rand() * 14 - 7, f=8, cuts=14, soft=0.05, rough=0.04, flat=0.7, tint=WETST * 0.8); F += [(0.01 * math.sin(i * 2), y + 0.03, z + 0.004, w * 0.9), (0.01 * math.sin(i * 2), y - 0.043, z + 0.003, w), (0.01 * math.sin(i * 2 + 1), y - 0.053, z - 0.018, w * 0.85)]
    F += [(0.0, -0.15, -0.01, w)]
    for i in range(16): b = i / 15; sd = 1 if i % 2 else -1; r = 0.018 + 0.016 * q.rand(); y = 0.13 - 0.27 * b; m = s.rock((sd * (w * 1.35 + r * 0.8) + 0.01 * q.rand(), y, 0.11 - 0.125 * b + r * 0.2), (r * 1.25, r, r), "boulder" if i % 3 else "river", 0, 0, q.rand() * 180, f=5, cuts=18, soft=0.1, tint=WETST * (0.75 + 0.6 * q.rand())); mossy(s, m, "java", 130, 0.02, 0.35, 0.75, 0.8, 14, MOSSY) if i % 4 else None
    h = mound(s, (0, 0.05), (0.1, 0.11), 0.095, seed=6, f=7, tint=0.8); mk = lambda P, N: sstep(w * 1.2, w * 1.8, np.abs(P[:, 0])); s.mossbase(h, mk, "moss", 0.8); s.moss(h, "java", 100, 0.024, mk, MOSSY); ferns(s, h, 3, 0.07, mk, "fern", 0.42, (5, 8), LUSH); FALLS["S_BrookStones"] = F; return s.done()

# ================================================================= wood
def mangrove(name, seed, R, H, n, top):
    s = Piece(name, seed); L = Limbs(); q = rn(seed); c = V(0.0, 0.02, 0); L.add([(0.0, 0.02, H * 0.42), (0.012, 0.02, H * 0.62), (-0.012, 0.025, H * 0.82), (0.01, 0.03, H)], [0.026, 0.024, 0.019, 0.011], 7, 0.012, 1)
    for i in range(n):
        a = i * 360 / n + q.rand() * 22; d = dirv(a, 0) * V(1.25, 0.85, 1); r = R * (0.62 + 0.45 * q.rand()); z = H * (0.42 + 0.2 * q.rand()); L.add([tuple(c + V(0, 0, z)), tuple(c + d * r * 0.42 + V(0, 0, z * 0.93)), tuple(c + d * r * 0.82 + V(0, 0, z * 0.5)), tuple(c + d * r + V(0, 0, -0.012))], [0.015, 0.0125, 0.0105, 0.0085], 7, 0.01, i + 3)
        if i % 3 == 0: p = c + d * r * 0.6 + V(0, 0, z * 0.78); e = c + dirv(a + 38, 0) * r * 1.0; L.add([tuple(p), tuple((p + e) / 2 + V(0, 0, 0.025)), tuple(e + V(0, 0, -0.012))], [0.009, 0.0075, 0.006], 6, 0.008, i + 40)
    m = s.wood(L, "bark", 5200, tint=V(0.95, 0.72, 0.58), bump=0.16, knob=0.16); s.moss(m, "java", 70, 0.012, lambda P, N: sstep(0.03, 0.0, P[:, 2]) * 0 + sstep(0.5, 0.9, N[:, 2]) * sstep(0.45, 0.6, noise(P, 14, 5)) * 0.8, MOSSY)
    if top:
        for i in range(7): a = i * 137.5; e = c + V(0.005, 0.01, H * (0.86 + 0.02 * i)); d = dirv(a, 28 + 5 * i); C = spline([e, e + d * 0.05, e + d * 0.1 + V(0, 0, 0.012)], 4); s.twig(C, [0.0045, 0.0025], "bark", V(0.95, 0.8, 0.6), 5, 0.05); k = rock_mesh(C[-1], (0.055, 0.05, 0.034), None, i + 5, 3, 20, 0.2, 0.1, floor=None); sprigs(s, k, 17, 0.085, "mangrove", None, V(1.05, 1.08, 0.9), 0.95, 0.5, sway=0.12)
    return s.done()
def mangroves(): return mangrove("S_MangroveRoots", 311, 0.17, 0.26, 11, False)
def mangrovetree(): return mangrove("S_MangroveTree", 312, 0.2, 0.42, 13, True)
def breathroots():
    s = Piece("S_BreathRoots", 313); q = rn(313); h = mound(s, (0, 0), (0.15, 0.085), 0.016, seed=8, f=7, tint=V(0.62, 0.55, 0.5))
    for i in range(30): a = i * 2.39996; d = math.sqrt((i + 0.5) / 30); x, y = d * math.cos(a) * 0.14, d * math.sin(a) * 0.075; l = (0.03 + 0.06 * q.rand()) * (1.15 - 0.4 * d); e = V(x + (q.rand() - 0.5) * 0.016, y + (q.rand() - 0.5) * 0.016, l); s.twig(spline([(x, y, -0.01), tuple((V(x, y, 0) + e) / 2 + V((q.rand() - 0.5) * 0.008, 0, 0)), tuple(e)], 4), [0.0058, 0.0048, 0.0022], "bark", V(0.85, 0.72, 0.62) * (0.8 + 0.4 * q.rand()), 6)
    pebbles(s, (0, 0), (0.13, 0.07), 9, 0.007, ("river",), (0.6, 1.0)); return s.done()
def basklog():
    s = Piece("S_BaskLog", 321); L = Limbs(); L.add([(-0.27, 0.02, 0.012), (-0.14, 0.01, 0.055), (0.0, 0.0, 0.095), (0.14, 0.0, 0.13), (0.25, 0.005, 0.155)], [0.034, 0.037, 0.039, 0.037, 0.034], 7, 0.012, 1); L.add([(0.06, 0.0, 0.12), (0.1, -0.03, 0.17), (0.11, -0.035, 0.2)], [0.02, 0.014, 0.009], 6, 0.006, 2); L.add([(-0.1, 0.01, 0.07), (-0.12, 0.05, 0.12), (-0.11, 0.06, 0.145)], [0.016, 0.011, 0.007], 6, 0.006, 3); L.add([(0.19, 0.0, 0.13), (0.2, 0.0, 0.06), (0.21, 0.005, -0.012)], [0.026, 0.024, 0.027], 6, 0.008, 4)
    m = s.wood(L, "drift", 4200, tint=V(1.0, 0.98, 0.95), bump=0.16, knob=0.2); mossy(s, m, "java", 80, 0.018, 0.55, 0.95, 1.2, 12, MOSSY, bt=V(0.85, 0.95, 0.6)); s.rock((0.215, 0.01, 0.018), (0.055, 0.045, 0.034), "boulder", 0, 0, 20, f=6, cuts=18, tint=WETST); return s.done()
def shoreroot():
    """Hangs over the edge of the bank with its roots in the water."""
    s = Piece("S_ShoreRoot", 322); L = Limbs(); L.add([(0.0, 0.15, 0.19), (0.0, 0.08, 0.17), (-0.01, 0.0, 0.14), (-0.01, -0.06, 0.08), (0.0, -0.1, -0.01)], [0.036, 0.034, 0.028, 0.021, 0.012], 7, 0.014, 1)
    for i, (x, y, r) in enumerate(((-0.17, -0.07, 0.014), (-0.1, -0.12, 0.013), (0.08, -0.13, 0.013), (0.16, -0.08, 0.015), (0.2, 0.02, 0.013), (-0.21, 0.03, 0.012))): L.add([(0, 0.06, 0.155), (x * 0.4, 0.03 + y * 0.2, 0.15), (x * 0.8, y * 0.7, 0.09), (x, y, -0.012)], [0.024, 0.018, r, 0.006], 7, 0.014, i + 5)
    m = s.wood(L, "bark", 4600, tint=0.72 * V(1.05, 0.95, 0.85), bump=0.2, knob=0.24); mossy(s, m, "java", 80, 0.02, 0.45, 0.85, 1.0, 14, MOSSY, bt=V(0.9, 0.95, 0.6)); ferns(s, m, 4, 0.08, lambda P, N: sstep(0.3, 0.6, N[:, 2]) * sstep(0.1, 0.14, P[:, 2]), "fern", 0.42, (5, 8), LUSH); return s.done()
def leafcrown(s, p, up, L, n, red=0.45, tint=1.0):
    """A bromeliad: a funnel of stiff leaves, the heart is red."""
    rosette(s, "brom", p, n, L, L * 0.24, (8, 66), None, 0.42, up, np.asarray(tint, float) * 1.4, seg=5, sway=0.06, fold=0.22); rosette(s, "bromred", V(*p) + nz(V(*up)) * L * 0.03, max(5, n // 2), L * red, L * 0.16, (30, 80), None, 0.25, up, 1.5, seg=4, sway=0.03, fold=0.25)
def brombranch():
    s = Piece("S_BromBranch", 331); L = Limbs(); L.add([(-0.2, 0.03, -0.012), (-0.17, 0.02, 0.1), (-0.08, 0.0, 0.2), (0.04, 0.0, 0.26), (0.17, 0.01, 0.35)], [0.026, 0.023, 0.021, 0.018, 0.01], 7, 0.02, 1); L.add([(-0.02, 0.0, 0.235), (0.07, -0.02, 0.2), (0.16, -0.03, 0.21)], [0.015, 0.012, 0.005], 6, 0.014, 2); L.add([(-0.14, 0.02, 0.14), (-0.21, 0.01, 0.2), (-0.23, 0.01, 0.27)], [0.016, 0.011, 0.005], 6, 0.012, 3)
    m = s.wood(L, "bark", 3200, tint=0.72 * V(1.05, 0.95, 0.85), bump=0.2, knob=0.24); mossy(s, m, "java", 95, 0.022, 0.2, 0.7, 1.1, 13, MOSSY, bt=V(0.9, 0.95, 0.6))
    for p, u, l, n in (((-0.07, -0.005, 0.225), (-0.1, -0.25, 1), 0.125, 15), ((0.05, 0.0, 0.283), (0.1, -0.3, 1), 0.105, 14), ((0.13, -0.03, 0.225), (0.25, -0.4, 1), 0.075, 12), ((-0.205, 0.005, 0.215), (-0.4, -0.3, 1), 0.085, 12), ((0.155, 0.005, 0.355), (0.25, -0.1, 1), 0.08, 12)): leafcrown(s, p, V(*u), l, n)
    return s.done()
def brom(): s = Piece("S_Bromeliad", 332); m = s.rock((0, 0.0, 0.012), (0.055, 0.045, 0.03), "boulder", f=6, tint=0.7); mossy(s, m, "java", 120, 0.018, 0.2, 0.6, 0.8, 14, MOSSY); leafcrown(s, (0, 0, 0.035), UP, 0.15, 18, 0.48); leafcrown(s, (0.07, -0.02, 0.015), nz(V(0.5, -0.3, 1)), 0.075, 11, 0.5, V(1.1, 1.05, 0.9)); return s.done()
def spray(s, C, n, sz, tint=1.0):
    """Orchid flowers along the end of a bent stalk."""
    s.twig(C, [0.0024, 0.0014], "bark", V(0.8, 1.25, 0.6), 4, 0.35, dep=0.8); k = np.linspace(len(C) * 0.42, len(C) - 1, n).astype(int)
    for j, i in enumerate(k):
        f = nz(V((-1) ** j * 0.45, -1.0, 0.18) + s.r.normal(size=3) * 0.12); x = nz(np.cross(f, UP)); u = nz(np.cross(x, f)); u = u if u[2] > 0 else -u; r = sz * (1.05 - 0.35 * j / n); c = C[i] + f * r * 0.22 + u * -r * 0.12; s.card("pond", "orchid", (c - u * r * 0.5)[None], u[None], x[None], r, r, nz(f + UP * 0.5)[None], (0.95 + 0.25 * s.r.rand()) * np.ones((1, 3)) * np.asarray(tint, float), (0.95, 1.0), 0.4, (f * 0.12)[None], 1)
def orchid():
    s = Piece("S_OrchidBranch", 333); L = Limbs(); L.add([(-0.16, 0.02, -0.012), (-0.12, 0.01, 0.07), (-0.03, 0.0, 0.13), (0.08, 0.0, 0.16), (0.18, 0.01, 0.23)], [0.022, 0.021, 0.019, 0.015, 0.006], 7, 0.018, 1); L.add([(-0.08, 0.0, 0.1), (-0.13, 0.0, 0.17), (-0.12, 0.0, 0.25)], [0.014, 0.01, 0.004], 6, 0.01, 2); L.add([(0.03, 0.0, 0.15), (0.06, -0.01, 0.07), (0.08, -0.01, -0.012)], [0.014, 0.014, 0.017], 6, 0.01, 3)
    m = s.wood(L, "bark", 2800, tint=0.8 * V(1.05, 0.95, 0.85), bump=0.18, knob=0.2); mossy(s, m, "java", 100, 0.02, 0.2, 0.7, 1.0, 13, MOSSY, bt=V(0.9, 0.95, 0.6)); q = s.r
    for x, z, sd in ((-0.05, 0.135, -1), (0.07, 0.172, 1)):
        p = V(x, -0.004, z); rosette(s, "anubias", p, 6, 0.085, 0.034, (6, 40), None, 0.35, UP, V(0.95, 1.1, 0.95), seg=5, sway=0.05)
        for j in range(2): e = p + V(sd * (0.05 + 0.05 * j), -0.02 - 0.02 * j, 0.14 - 0.03 * j); spray(s, spline([p, p + V(sd * 0.01, -0.01, 0.09), e, e + V(sd * 0.055, -0.02, -0.035)], 6), 6 - j, 0.046, V(1.35, 1.35, 1.35) if sd > 0 else V(1.5, 1.4, 1.25))
        s.card("moss", "roots", np.tile(p, (3, 1)), np.array([[0.1, -0.2, -1.0], [-0.2, -0.1, -1], [0.3, 0, -1]]), np.array([[1.0, 0, 0], [0.7, 0.7, 0], [0.7, -0.7, 0]]), 0.09, 0.05, np.tile([0, -0.8, 0.6], (3, 1)), np.tile([1.4, 1.4, 1.2], (3, 1)), (0.7, 1.0), 0.2, None, 2)
    return s.done()

# ================================================================= stone
def slab(s, c, r, rz, t, mat="slate", moss=True, thick=0.02): m = s.rock(c, (r[0], r[1], thick), mat, 0, 0, rz, f=9, cuts=16, soft=0.05, rough=0.045, flat=0.8, lay=0.05, nl=2, tint=WETST * t); (mossy(s, m, "java", 70, 0.014, 0.4, 0.9, 1.3, 11, MOSSY, bt=V(0.85, 0.95, 0.6)) if moss else None); return m
def baskstones():
    s = Piece("S_BaskStones", 341); q = rn(341)
    for x, y, z, r in ((-0.06, 0.02, 0.03, 0.05), (0.07, 0.03, 0.035, 0.05), (0.0, -0.03, 0.025, 0.045), (0.0, 0.045, 0.045, 0.05)): s.rock((x, y, z), (r * 1.1, r, r * 0.8), "boulder", 0, 0, q.rand() * 90, f=6, cuts=18, tint=WETST * 0.8)
    slab(s, (0.0, 0.0, 0.082), (0.15, 0.095), 6, 1.15, "slate", False, 0.024); slab(s, (0.03, 0.03, 0.122), (0.105, 0.065), -14, 1.3, "slate", False, 0.02); slab(s, (-0.12, -0.045, 0.028), (0.075, 0.05), 20, 1.0, "slate", False); pebbles(s, (0, -0.05), (0.17, 0.05), 14, 0.011, ("river", "boulder"), (0.6, 1.1)); a = s_all(s); ferns(s, a, 3, 0.06, lambda P, N: sstep(0.0, 0.05, P[:, 1]) * sstep(0.3, 0.6, N[:, 2]) * (P[:, 2] < 0.09), "fern", 0.42, (5, 7), LUSH); return s.done()
def stepstones():
    s = Piece("S_StepStones", 342); q = rn(342)
    for x, y, h, r in ((-0.2, -0.02, 0.07, 0.045), (-0.105, 0.025, 0.085, 0.05), (0.0, -0.015, 0.095, 0.055), (0.105, 0.02, 0.11, 0.05), (0.2, -0.01, 0.125, 0.055)): s.rock((x, y, h * 0.32), (r * 0.9, r * 0.85, h * 0.62), "river", 0, 0, q.rand() * 90, f=7, cuts=20, soft=0.1, tint=WETST * (0.7 + 0.2 * q.rand())); m = slab(s, (x, y, h), (r * 1.1, r), q.rand() * 180, 1.0 + 0.25 * q.rand(), "slate", False, 0.017); (s.moss(m, "java", 90, 0.014, lambda P, N, x=x, y=y, r=r: sstep(0.45, 0.85, np.hypot(P[:, 0] - x, P[:, 1] - y) / r) * sstep(0.3, 0.7, noise(P, 14, 5)) * sstep(0.0, 0.4, N[:, 2]), MOSSY))
    pebbles(s, (0, 0), (0.24, 0.05), 16, 0.011, ("river", "boulder"), (0.6, 1.1)); return s.done()
def pebbleshore():
    s = Piece("S_PebbleShore", 343); q = rn(343)
    for i in range(58): u = q.rand() * 2 - 1; v = (q.rand() + q.rand() - 1) * (1 - 0.6 * abs(u) ** 2.5); r = (0.007 + 0.017 * q.rand() ** 2.2) * (1.15 - 0.4 * abs(v)); s.rock((u * 0.21, v * 0.055 + 0.02 * math.sin(u * 2.4), r * 0.3), (r * 1.3, r, r * 0.68), ("river", "boulder", "river", "slate")[i % 4], 0, 0, q.rand() * 180, f=3 if r < 0.015 else 5, cuts=22, soft=0.16, rough=0.03, tint=(V(0.95, 0.95, 0.95), V(1.3, 1.1, 0.85), V(0.62, 0.68, 0.75), V(1.15, 1.0, 0.95))[q.randint(4)] * (0.75 + 0.5 * q.rand()))
    return s.done()
def mudbank():
    """Mud with burrows in it: crabs and mudskippers sit in the doors."""
    s = Piece("S_MudBank", 344); q = rn(344); H = [(-0.085, -0.035, 0.026), (0.05, -0.05, 0.03), (0.125, 0.0, 0.021), (-0.02, 0.015, 0.02)]; n = 61; g = np.linspace(-1, 1, n); X, Y = np.meshgrid(g, g); k = np.maximum(np.abs(X), np.abs(Y)); l = np.hypot(X, Y) + 1e-9; X, Y = X * k / l, Y * k / l; R = np.hypot(X, Y); x, y = X * 0.21, Y * 0.125; e = np.stack([x, y, 0 * x], -1); Z = 0.075 * (1 - R ** 2.4) * (0.75 + 0.5 * fbm(e + 3, 9, 4)) * (0.72 + 0.4 * sstep(-0.1, 0.09, y)) + 0.008 * (fbm(e, 38, 7) - 0.5) - 0.012 * R ** 4 - 0.004; dark = np.zeros_like(Z)
    for hx, hy, hr in H: d = np.hypot(x - hx, (y - hy) * 1.15); Z = Z + 0.016 * np.exp(-((d - hr * 1.25) / (hr * 0.42)) ** 2) - 0.058 * sstep(hr * 1.02, hr * 0.62, d); dark = np.maximum(dark, sstep(hr * 1.0, hr * 0.6, d))
    P = np.stack([x, y, np.maximum(Z, -0.012)], -1).reshape(-1, 3); T = grid_tris(n, n); N = normals(P, T)
    if N[:, 2].mean() < 0: T = T[:, ::-1].copy(); N = -N
    wet = sstep(0.05, 0.01, P[:, 2]); t = (V(1.0, 0.86, 0.74)[None] * (1 - 0.35 * wet)[:, None]) * (1 - 0.82 * dark.ravel())[:, None]; s.solid((P, T, N), "sand", t * V(0.5, 0.46, 0.44))
    for hx, hy, hr in H:  # the balls a crab leaves at its door
        for j in range(9): a = q.rand() * 6.28; d = hr * (1.7 + 0.9 * q.rand()); px, py = hx + d * math.cos(a), hy + d * math.sin(a); i = np.argmin(np.hypot(P[:, 0] - px, P[:, 1] - py)); r = 0.0035 + 0.0025 * q.rand(); s.rock((px, py, P[i, 2] + r * 0.4), (r, r, r), "sand", f=2, cuts=20, soft=0.2, floor=None, tint=V(0.5, 0.44, 0.4))
    for i in range(7): px, py = (q.rand() - 0.5) * 0.32, 0.03 + 0.05 * q.rand(); j = np.argmin(np.hypot(P[:, 0] - px, P[:, 1] - py)); b = P[j]; l = 0.03 + 0.04 * q.rand(); s.twig([tuple(b - UP * 0.006), tuple(b + V((q.rand() - 0.5) * 0.01, 0, l * 0.6)), tuple(b + V((q.rand() - 0.5) * 0.016, 0, l))], [0.0048, 0.004, 0.0018], "bark", V(0.85, 0.72, 0.62), 6)
    s.rock((-0.15, 0.03, 0.02), (0.035, 0.03, 0.022), "river", 0, 0, 30, f=5, cuts=20, soft=0.14, tint=0.8); return s.done()

# ================================================================= plants that stand on the bank
def cattail():
    s = Piece("S_Cattail", 351); q = s.r; r = q
    for i in range(34): a = r.rand() * 6.28; d = math.sqrt(r.rand()) * 0.055; p = V(math.cos(a) * d * 1.3, math.sin(a) * d, -0.008); h = 0.24 + 0.16 * r.rand(); o = V(math.cos(a), math.sin(a), 0) * h * (0.08 + 0.3 * r.rand()); up = nz(V(-math.sin(a), math.cos(a), 0.2)); s.blade("reed", [p, p + V(0, 0, h * 0.45) + o * 0.2, p + V(0, 0, h * 0.82) + o * 0.62, p + V(0, 0, h * (0.98 - 0.12 * r.rand())) + o * 1.1], 0.026, None, up, 7, 0.25, (0.85 + 0.35 * r.rand()) * V(1.0, 1.05, 0.85), (0.3, 1.0), 0.22, 0.3, nz(o + UP * 0.02 + V(0, -0.01, 0.01)))
    for i in range(6): a = i * 137.5; o = dirv(a, 0) * 0.03; e = o * 1.6 + V(0, 0, 0.3 + 0.085 * r.rand()); s.twig([tuple(o * 0.6), tuple(e)], [0.0028, 0.0022], "drift", V(0.9, 1.2, 0.6), 5, 0.12); s.twig([tuple(e), tuple(e + V(0, 0, 0.003)), tuple(e + V(0, 0, 0.049)), tuple(e + V(0, 0, 0.053))], [0.004, 0.0098, 0.0098, 0.003], "soil", V(1.5, 0.95, 0.62), 9, 0.12, uk=20); s.twig([tuple(e + V(0, 0, 0.052)), tuple(e + V(0, 0, 0.085))], [0.0016, 0.0009], "drift", V(1.4, 1.3, 0.8), 4, 0.15)
    return s.done()
def papyrus():
    s = Piece("S_Papyrus", 352); r = s.r
    for i in range(17):
        a = i * 137.5 + r.rand() * 20; k = math.sqrt((i + 0.5) / 17); o = dirv(a, 0); h = 0.2 + 0.24 * r.rand() * (1.1 - 0.5 * k) + 0.06 * (1 - k); p = o * k * 0.045; e = p + o * k * h * 0.42 + V(0, 0, h); s.twig(spline([p - UP * 0.008, p + V(0, 0, h * 0.5) + o * k * h * 0.12, e], 5), [0.0028, 0.0018], "drift", V(0.75, 1.25, 0.5), 5, 0.25); R = 0.055 + 0.03 * r.rand(); n = nz(UP + o * 0.45 * k); x = nz(np.cross(n, V(0.3, 0.5, 0.1))); y = np.cross(n, x)
        for d, g in ((0.0, 1.0), (0.35, 0.8)): X = x * math.cos(d) + y * math.sin(d); Y = np.cross(n, X); s.card("pond", "papyrus", (e - X * R * g * 0.84 + n * 0.004 * (1 + d))[None], X[None], Y[None], 2 * R * g, 2 * R * g, n[None], np.full((1, 3), 0.95 + 0.3 * r.rand()), (0.85, 1.0), 0.25, None, 1)
    return s.done()
def stalked(s, cell, n, h, L, w, tint=1.0, spread=0.035, el=(18, 80), r0=0.0045, sway=0.2, col=V(0.75, 1.2, 0.5), tilt=0.75):
    """Big leaves on stalks (taro, monstera, peace lily): every leaf looks outwards and a little up."""
    r = s.r
    for i in range(n):
        f = (i + 0.5) / n; a = i * 137.5 + r.rand() * 25; o = dirv(a, 0); e = math.radians(el[1] + (el[0] - el[1]) * f); H = h * (0.72 + 0.4 * r.rand()) * (0.55 + 0.45 * math.sin(e)); p = o * spread * math.sqrt(f); t = p + o * H * math.cos(e) * 0.95 + V(0, 0, H * math.sin(e)); s.twig(spline([p - UP * 0.008, p + V(0, 0, H * math.sin(e) * 0.6) + o * H * math.cos(e) * 0.3, t], 5), [r0, r0 * 0.6], "drift", col, 5, sway * 0.6); l = L * (0.72 + 0.45 * r.rand()); d = nz(o * tilt + V(0, 0, -0.55 + 0.35 * r.rand())); n_ = nz(o * 0.35 + UP); q = t - d * l * 0.33; s.blade(cell, [q, q + d * l * 0.5 + n_ * l * 0.05, q + d * l * 0.98 - UP * l * 0.06], w * l / L, None, n_, 7, 0.1, (0.85 + 0.3 * r.rand()) * np.asarray(tint, float) * np.ones(3), (0.55, 1.0), sway, 0.35, nz(n_ + V(0, -0.2, 0)))
def taro(): s = Piece("S_Taro", 353); stalked(s, "taro", 13, 0.26, 0.15, 0.145, V(1.0, 1.1, 0.95)); carpet(s, mound(s, (0, 0), (0.07, 0.055), 0.016, seed=5, f=5), 90, 0.022); return s.done()
def monstera(): s = Piece("S_Monstera", 354); stalked(s, "monstera", 15, 0.27, 0.165, 0.165, V(1.05, 1.12, 0.95), 0.04, (10, 78), 0.005); m = mound(s, (0, 0), (0.08, 0.06), 0.018, seed=6, f=5); carpet(s, m, 90, 0.022); sprigs(s, m, 6, 0.05, "selag"); return s.done()
def peacelily():
    s = Piece("S_PeaceLily", 355); rosette(s, "anubias", (0, 0, 0), 26, 0.19, 0.05, (18, 80), None, 0.5, stalk=0.42, seg=5, sway=0.15, tint=V(0.8, 1.0, 0.8)); r = s.r
    for i in range(7): a = i * 137.5; o = dirv(a, 0); h = 0.2 + 0.07 * r.rand(); e = o * (0.035 + 0.05 * r.rand()) + V(0, -0.01, h); s.twig(spline([V(0, 0, 0), e * V(0.4, 0.4, 0.6), e], 4), [0.0022, 0.0016], "drift", V(0.8, 1.25, 0.55), 4, 0.2); f = nz(o + V(0, -0.7, 0.1)); x = nz(np.cross(f, UP)); s.blade("spathe", [e - UP * 0.004, e + V(0, 0, 0.032) - f * 0.004, e + V(0, 0, 0.064) + f * 0.004], 0.046, None, f, 5, 0.2, 1.5, (0.9, 1.0), 0.25, 0.3, nz(f + UP * 0.4))
    return s.done(dark=0.5)
def junglemix():
    s = Piece("S_JungleMix", 356); m = mound(s, (0, 0), (0.17, 0.1), 0.03, seed=11, f=8); s.mossbase(m, lambda P, N: 1 + 0 * P[:, 0], "moss", 0.75); s.moss(m, "java", 70, 0.02, None, MOSSY); T = V(1.05, 1.1, 0.9)
    for x, y, c, n, L, w, tn in ((-0.11, 0.02, "croton", 11, 0.11, 0.034, 1.15), (0.0, 0.05, "calathea", 13, 0.13, 0.046, T), (0.12, 0.02, "fittonia", 13, 0.065, 0.034, 1.1), (-0.03, -0.04, "fittonia", 12, 0.055, 0.03, 1.1), (0.06, -0.035, "calathea", 9, 0.08, 0.03, T), (-0.09, -0.05, "anubias", 7, 0.07, 0.03, T)): rosette(s, c, (x, y, 0.02), n, L, w, (12, 78), None, 0.45, stalk=0.3, seg=5, sway=0.12, tint=tn)
    sprigs(s, m, 16, 0.055, "selag", None, LUSH, 0.95); return s.done()
def pothos():
    s = Piece("S_Pothos", 357); r = s.r; m = s.rock((0, 0.0, 0.03), (0.065, 0.055, 0.05), "boulder", f=7, tint=0.7); mossy(s, m, "java", 120, 0.018, 0.2, 0.6, 0.8, 14, MOSSY); rosette(s, "pothos", (0, 0, 0.07), 13, 0.105, 0.075, (0, 70), None, 0.5, stalk=0.45, seg=5, sway=0.15)
    for k in range(6):
        a = -90 + (k - 2.5) * 38; o = dirv(a, 0); l = 0.13 + 0.09 * r.rand(); C = spline([V(0, 0, 0.075), o * 0.055 + V(0, 0, 0.08), o * 0.09 + V(0, 0, 0.04), o * (0.1 + l * 0.35) + V(0, 0, 0.006), o * (0.1 + l) + V(0.02 * (k % 2), 0, 0.006)], 5); s.twig(C, [0.0022, 0.0014], "drift", V(0.8, 1.2, 0.5), 4, 0.0); n = 8
        for i in range(n): j = int((i + 1) / n * (len(C) - 1)); d = nz(C[j] - C[j - 1]); sd = nz(np.cross(d, UP)) * (1 if i % 2 else -1); q = C[j]; dd = nz(d * 0.5 + sd + UP * 0.35); lf = 0.045 * (1.1 - 0.4 * i / n); s.blade("pothos", [q, q + dd * lf * 0.5 + UP * 0.004, q + dd * lf - UP * 0.002], lf * 0.92, None, nz(UP + o * 0.4), 4, 0.1, 0.85 + 0.35 * r.rand(), (0.7, 1.0), 0.1, 0.4, nz(UP + o * 0.4))
    return s.done()
def leaflitter():
    s = Piece("S_LeafLitter", 358); r = s.r; m = mound(s, (0, 0), (0.17, 0.11), 0.007, seed=13, f=6, tint=0.6)
    for i in range(150): a = r.rand() * 6.28; d = math.sqrt(r.rand()); p = V(math.cos(a) * d * 0.165, math.sin(a) * d * 0.105, 0.008 + 0.012 * r.rand() * (1.1 - d)); b = r.rand() * 6.28; o = V(math.cos(b), math.sin(b), (r.rand() - 0.5) * 0.35); l = 0.036 + 0.034 * r.rand(); u = nz(UP + r.normal(size=3) * 0.3); s.blade(("dead", "deadoak", "dead")[i % 3], [p, p + o * l * 0.5 + u * l * 0.09 * (r.rand() - 0.2), p + o * l], l * 0.52, None, u, 4, 0.16 * (r.rand() + 0.3), (V(1.0, 1.0, 1.0), V(1.25, 1.05, 0.8), V(0.75, 0.7, 0.7), V(1.3, 0.95, 0.6))[r.randint(4)] * (0.8 + 0.4 * r.rand()), (0.35 + 0.6 * i / 150, 0.4 + 0.6 * i / 150), 0.0)
    for i in range(5): a = r.rand() * 6.28; p = V((r.rand() - 0.5) * 0.24, (r.rand() - 0.5) * 0.14, 0.014); d = V(math.cos(a), math.sin(a), 0.05) * (0.04 + 0.04 * r.rand()); s.twig(spline([p - d, p + V(0, 0, 0.004), p + d], 4), [0.0028, 0.0016], "bark", 0.8, 5)
    pebbles(s, (0, 0), (0.15, 0.09), 5, 0.01, ("river",), (0.6, 1.0)); return s.done()

# ================================================================= what floats (the water line is z = 0)
def flower(s, c, R, tint=1.0, tilt=UP):
    M = np.array(Vector((0, 0, 1)).rotation_difference(Vector(V(*tilt))).to_matrix())
    for k, (n, e, l) in enumerate(((9, 16, 1.0), (8, 40, 0.92), (6, 63, 0.78), (4, 80, 0.55))):
        for i in range(n): d = M @ dirv(i * 360 / n + k * 21, e); o = M @ dirv(i * 360 / n + k * 21, 0); u = nz(M @ UP - o * 0.5); L = R * l; s.blade("petal", [c + d * L * 0.06, c + d * L * 0.55 - o * L * 0.03, c + d * L * 0.95 + (M @ UP) * L * 0.1], L * 0.38, None, u, 5, 0.25, np.asarray(tint, float) * (0.92 + 0.16 * s.r.rand()) * np.ones(3), (0.6 + 0.1 * k, 1.0), 0.0, 0.35, nz(M @ UP + d * 0.4))
    m = rock_mesh(c + (M @ UP) * R * 0.2, (R * 0.17, R * 0.17, R * 0.14), None, 4, 3, 24, 0.2, 0.2, floor=None); s.solid(m, "gravel", V(2.4, 1.7, 0.4))
def pondlily():
    s = Piece("S_PondLily", 361); r = s.r; q = [(-0.1, 0.01, 0.062), (0.0, 0.06, 0.055), (0.09, 0.015, 0.066), (-0.02, -0.055, 0.058), (0.13, -0.065, 0.045), (-0.13, -0.075, 0.042), (0.08, 0.1, 0.04)]
    for i, (x, y, R) in enumerate(q): c = V(x, y, 0.003 + 0.0012 * i); b = r.rand() * 6.28; X = V(math.cos(b), math.sin(b), 0); Y = np.cross(X, UP); s.card("pond", "lotus", (c - X * R)[None], X[None], Y[None], 2 * R, 2 * R, UP[None], np.full((1, 3), 0.85 + 0.3 * r.rand()), (0.95, 1.0), 0.0, None, 1); s.twig(spline([c, c * V(0.7, 0.7, 1) - UP * 0.045, V(x * 0.3, y * 0.3, -0.095)], 4), [0.0016, 0.0014], "drift", V(0.7, 1.0, 0.5), 4, 0.3, dep=0.7)
    flower(s, V(0.005, 0.002, 0.012), 0.046, 1.45); flower(s, V(-0.095, 0.062, 0.008), 0.034, V(1.6, 1.5, 1.45), nz(V(-0.3, -0.2, 1))); return s.done(floor=False, dark=0.8)
def waterlettuce():
    s = Piece("S_WaterLettuce", 362); r = s.r
    for i, (x, y, L) in enumerate(((-0.07, 0.01, 0.062), (0.045, 0.03, 0.055), (0.03, -0.055, 0.045), (0.115, -0.02, 0.04), (-0.045, -0.075, 0.034), (-0.02, 0.085, 0.036))):
        rosette(s, "lettuce", (x, y, 0.003), 13, L, L * 0.72, (12, 72), None, -0.15, UP, V(1.35, 1.35, 1.25), seg=4, fold=-0.1, sway=0.0); n = 4; k = r.rand(n) * 3.14; s.card("moss", "roots", np.tile([x, y, 0.001], (n, 1)), np.tile([0, 0, -1.0], (n, 1)), np.stack([np.cos(k), np.sin(k), 0 * k], 1), L * 1.4, L * 0.9, np.tile([0, -0.7, 0.7], (n, 1)), np.tile([1.1, 1.1, 0.95], (n, 1)), (0.95, 0.75), 1.0, None, 2)
    return s.done(floor=False, dark=0.65)
def duckweed():
    s = Piece("S_Duckweed", 363); r = s.r
    for i in range(9): a = i * 2.4; d = 0.1 * math.sqrt(i / 8); x, y = d * math.cos(a) * 1.35, d * math.sin(a); R = 0.055 + 0.02 * r.rand(); b = r.rand() * 6.28; X = V(math.cos(b), math.sin(b), 0); s.card("pond", "duckweed", (V(x, y, 0.0015 + 0.0008 * i) - X * R)[None], X[None], np.cross(X, UP)[None], 2 * R, 2 * R, UP[None], np.full((1, 3), 0.9 + 0.3 * r.rand()), (0.95, 1.0), 0.0, None, 1)
    return s.done(floor=False)
def raft():
    """The turtles' dock: cork logs side by side, one end dips into the water."""
    s = Piece("S_TurtleRaft", 364); q = rn(364); L = Limbs()
    for i in range(5): y = -0.066 + 0.033 * i; l = 0.13 + 0.02 * q.rand(); L.add([(-l, y, 0.0 - 0.006), (0, y + 0.002, 0.006), (l * 0.98, y, 0.012)], [0.0165, 0.018, 0.0168], 6, 0.004, i)
    m = s.wood(L, "bark", 4200, tint=V(1.15, 1.0, 0.82), bump=0.16, knob=0.12, k=0.004, floor=None)
    for x in (-0.085, 0.085): s.twig([(x, -0.086, 0.004), (x + 0.002, -0.07, 0.027), (x, 0.0, 0.031), (x - 0.002, 0.07, 0.029), (x, 0.086, 0.006)], 0.0042, "drift", V(1.3, 1.15, 0.8), 6)
    s.moss(m, "java", 120, 0.014, lambda P, N: sstep(0.3, 0.7, N[:, 2]) * sstep(0.5, 0.62, noise(P, 11, 5)) * sstep(0.03, 0.09, np.abs(P[:, 0])), MOSSY); return s.done(floor=False)
def lotuspad():
    """Giant water lily with its rim turned up: small frogs sit on it."""
    s = Piece("S_GiantPad", 365); r = s.r
    for x, y, R in ((-0.05, 0.0, 0.1), (0.1, 0.05, 0.07), (0.09, -0.075, 0.055)):
        n = 40; a = np.linspace(0, 2 * np.pi, n + 1); K = [(0.0, 0.004), (0.5, 0.003), (0.9, 0.003), (1.0, 0.006), (1.03, 0.02), (1.035, 0.024)]; P = np.array([[(x + R * k * math.cos(t), y + R * k * math.sin(t), z) for t in a] for k, z in K]); T = grid_tris(len(K), n + 1); Q = P.reshape(-1, 3); N = normals(Q, T); 
        if N[:n].mean(0)[2] < 0: T = T[:, ::-1].copy(); N = -N
        x0, y0, x1, y1 = [c / 8 for c in CELL[("pond", "lotus")]]; k = np.repeat(np.minimum([c[0] for c in K], 0.93), n + 1) * 0.47; t = np.tile(a, len(K)); t2 = np.where(True, (t * 0.86 - np.pi / 2 + 0.44), t); U = np.stack([(x0 + x1) / 2 + (x1 - x0) * k * np.cos(t2), (y0 + y1) / 2 + (y1 - y0) * k * np.sin(t2)], 1); rim = np.repeat(np.array([c[0] for c in K]) > 1.02, n + 1); s.put(Q, T, N, LEAF["pond"], np.where(rim[:, None], V(1.6, 0.6, 0.7), V(1.0, 1.05, 0.9)), U, np.full(len(Q), 0.97), np.zeros(len(Q)))
    flower(s, V(0.03, -0.035, 0.012), 0.045, V(1.6, 1.5, 1.45)); return s.done(floor=False, dark=0.8)
ALL = [waterfall, waterfalltall, brookstones, mangroves, mangrovetree, breathroots, basklog, shoreroot, brombranch, brom, orchid, baskstones, stepstones, pebbleshore, mudbank, cattail, papyrus, taro, monstera, peacelily, junglemix, pothos, leaflitter, pondlily, waterlettuce, duckweed, raft, lotuspad]
