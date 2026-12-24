"""The aquascapes: every piece of a scape is built where it stands in the finished picture (x right, y away from you, z up from the
floor, metres) and then moved to its own origin. `SCAPES` = the finished pictures; `export()` writes them for the game (Resources/Scape, read by Game/Scapes.cs)."""
from s_plants import *

def xz(x, z, y=0.0): return V(x, y, z)
def upm(lo=0.35, hi=0.75, n=0.0, f=16, seed=3): """mask: what looks up, frayed by noise""" ; return lambda P, N: sstep(lo, hi, N[:, 2] + (noise(P, f, seed) - 0.5) * n)
def mossy(s, m, kind="java", dens=130, h=0.022, lo=0.3, hi=0.7, n=0.8, f=16, tint=1.0, base="moss", bt=1.0, **k): u = upm(lo, hi, n, f, s.r.randint(99)); s.mossbase(m, u, base, bt); s.moss(m, kind, dens, h, u, tint, **k)
def pad(s, c, r, kind="java", dens=150, h=0.024, tint=1.0, seed=None, f=5, **k):
    """A cushion of moss (the crown of a moss tree, a hummock)."""
    m = rock_mesh(c, r, None, s.r.randint(1 << 30) if seed is None else seed, f, 30, 0.2, 0.12, 2.0, floor=k.pop("floor", None)); s.solid(m, "moss", V(1.0, 0.36, 0.3) * 0.6 if kind == "red" else 0.55 * np.ones(3) * tint); s.moss(m, kind, dens, h, None, tint, lift=0.35, **k); return m
def drape(s, m, kind, dens, h, mask=None, tint=1.0, w=0.5):
    """Moss that hangs down in curtains."""
    P, T, N = m; mk = mask or (lambda P, N: sstep(0.95, 0.5, np.abs(N[:, 2]))); n = int(area(m, mk) * 100 * dens); B, Nn, kk = s.scatter(m, n, mk); n = len(B)
    if n == 0: return
    r = s.r; D = nz(V(0, 0, -1.0) + Nn * 0.25 + r.normal(size=(n, 3)) * 0.12); S = nz(np.cross(D, Nn + r.normal(size=(n, 3)) * 0.25)); hh = h * (0.35 + 0.9 * r.rand(n) ** 1.5); s.card("moss", kind, B - Nn * 0.004, D, S, hh, np.minimum(hh, h * 0.7) * w, nz(Nn * 0.8 + UP * 0.4), (0.78 + 0.44 * r.rand(n, 1)) * np.asarray(tint, float) * np.ones(3), (0.35, 1.0), 0.7, None, 2)
def ferns(s, m, n, L, mask=None, cell="fern", w=0.45, k=(5, 8), tint=1.0, el=(8, 70), arch=0.55, seg=5):
    B, N, _ = s.scatter(m, n, mask or upm(0.1, 0.4))
    for b, q in zip(B, N): rosette(s, cell, b, s.r.randint(*k), L * (0.7 + 0.5 * s.r.rand()), L * w, el, None, arch, nz(q * 0.6 + UP), (0.85 + 0.3 * s.r.rand()) * np.asarray(tint, float) * np.ones(3), seg=seg)
def sprigs(s, m, n, h, cell="ficus", mask=None, tint=1.0, w=0.9, lean=0.5, seg=1, sway=0.5, dep=(0.3, 1.0)):
    """Leafy twigs all over a surface."""
    B, N, _ = s.scatter(m, n, mask); n = len(B); r = s.r; D = nz(N * 0.7 + UP * 0.6 + nz(r.normal(size=(n, 3))) * lean); S = nz(np.cross(D, r.normal(size=(n, 3)) + 1e-3)); hh = h * (0.7 + 0.6 * r.rand(n)); s.card("leaf", cell, B - D * hh[:, None] * 0.1, D, S, hh, hh * w, nz(N * 0.6 + UP * 0.6 + V(0, -0.2, 0)), (0.78 + 0.44 * r.rand(n, 1)) * np.asarray(tint, float) * np.ones(3), dep, sway, None, seg)
def pebbles(s, c, R, n, r0, mats=("river", "boulder"), tint=(0.7, 1.2), sq=0.6):
    for i in range(n): a = s.r.rand() * 6.28; d = math.sqrt(s.r.rand()); q = r0 * (0.5 + 0.9 * s.r.rand() ** 2); s.rock((c[0] + math.cos(a) * d * R[0], c[1] + math.sin(a) * d * R[1], q * 0.25), (q * 1.2, q, q * sq), mats[s.r.randint(len(mats))], rz=s.r.rand() * 360, f=2, cuts=16, soft=0.12, tint=tint[0] + (tint[1] - tint[0]) * s.r.rand())

GREY = V(0.92, 0.95, 1.02); DARKST = V(0.55, 0.6, 0.68); BROWN = V(1.15, 0.95, 0.75); GOLDM = V(1.35, 1.12, 0.55); YELL = V(1.25, 1.1, 0.6)
# ================================================================= 1 zen garden
def zenstones():
    s = Piece("S_ZenStones", 31)
    for c, r, t in (((0.0, -0.03, 0.018), (0.085, 0.05, 0.026), 0.8), ((0.105, 0.035, 0.012), (0.045, 0.03, 0.017), 1.0), ((-0.03, 0.055, 0.02), (0.05, 0.036, 0.022), 0.72)): s.rock(c, r, "river", rz=s.r.rand() * 40 - 20, f=8, cuts=60, soft=0.25, rough=0.012, tint=t * GREY)
    for c, r in (((-0.1, 0.03, 0.002), (0.055, 0.045, 0.032)), ((0.04, 0.09, 0.0), (0.05, 0.036, 0.028)), ((-0.085, -0.04, 0.0), (0.035, 0.028, 0.02))): pad(s, c, r, "cushion", 230, 0.016, GOLDM, floor=-0.01)
    return s.done()
def zenupright():
    s = Piece("S_ZenUpright", 32)
    for c, r, rz, rx in (((0.0, 0.02, 0.055), (0.038, 0.026, 0.085), 10, 4), ((-0.085, -0.015, 0.035), (0.036, 0.026, 0.06), -20, -5), ((0.07, 0.045, 0.03), (0.026, 0.02, 0.045), 30, 3)): s.rock(c, r, "river", rx, 0, rz, f=8, cuts=22, soft=0.1, rough=0.03, tint=0.62 * GREY)
    for c, r, k in (((-0.03, -0.04, 0.0), (0.06, 0.036, 0.028), "cushion"), ((0.06, -0.01, 0.0), (0.052, 0.04, 0.026), "java"), ((-0.13, 0.02, 0.0), (0.04, 0.036, 0.026), "java"), ((-0.05, 0.06, 0.0), (0.06, 0.035, 0.026), "cushion")): pad(s, c, r, k, 220, 0.018, GOLDM if k == "cushion" else YELL, floor=-0.01)
    stems(s, "feather", [(-0.13, 0.05, 0.0), (-0.1, 0.06, 0.0), (0.03, 0.08, 0.0)], [0.2, 0.15, 0.17], 0.36, (1.15, 1.15, 0.8), 0.1, 2); return s.done()
def zenbranch():
    s = Piece("S_ZenBranch", 33); L = Limbs()
    L.add([(0.27, 0.03, -0.01), (0.265, 0.03, 0.09), (0.25, 0.03, 0.175), (0.2, 0.02, 0.2), (0.05, 0.0, 0.2), (-0.1, -0.01, 0.235), (-0.23, -0.02, 0.255), (-0.36, -0.03, 0.29)], [0.024, 0.02, 0.022, 0.02, 0.017, 0.013, 0.005], 7, 0.012, 3)
    L.add([(-0.17, -0.015, 0.247), (-0.215, -0.03, 0.285), (-0.225, -0.03, 0.325)], [0.012, 0.009, 0.005], 6, 0.006, 5)
    L.add([(0.23, 0.03, 0.14), (0.12, 0.03, 0.125), (0.0, 0.02, 0.17), (-0.1, 0.0, 0.225)], [0.014, 0.018, 0.013, 0.008], 6, 0.01, 6)
    L.add([(0.31, 0.02, 0.085), (0.2, 0.0, 0.1), (0.05, -0.02, 0.105), (-0.1, -0.03, 0.12)], [0.018, 0.017, 0.012, 0.004], 6, 0.01, 7)
    L.add([(0.08, 0.0, 0.1), (0.075, 0.01, 0.05), (0.09, 0.0, -0.01)], [0.014, 0.018, 0.022], 6, 0.004, 8)
    m = s.wood(L, "drift", 4200, tint=0.42 * V(1.05, 0.95, 0.9), bump=0.16, knob=0.2); mossy(s, m, "java", 90, 0.015, 0.75, 0.95, 1.1, 22, YELL)
    pad(s, (0.27, -0.01, 0.0), (0.06, 0.045, 0.03), "cushion", 220, 0.018, GOLDM, floor=-0.01); pad(s, (0.1, 0.04, 0.0), (0.06, 0.04, 0.026), "java", 220, 0.018, YELL, floor=-0.01); return s.done()
def zenstump():
    s = Piece("S_ZenStump", 34); L = Limbs(); L.add([(0.02, 0.0, -0.01), (0.0, 0.0, 0.06), (-0.045, 0.0, 0.13), (-0.02, 0.0, 0.2), (0.05, 0.0, 0.225), (0.09, 0.0, 0.29)], [0.038, 0.034, 0.028, 0.03, 0.022, 0.006], 7, 0.012, 4); L.add([(-0.02, 0.0, 0.19), (-0.07, -0.02, 0.235), (-0.075, -0.02, 0.29)], [0.02, 0.012, 0.004], 6, 0.01, 2)
    for a, l in ((200, 0.13), (330, 0.12), (270, 0.1), (60, 0.1)): d = dirv(a, 0); L.add([(0.01, 0, 0.05), tuple(d * l * 0.5 + V(0, 0, 0.022)), tuple(d * l + V(0, 0, -0.008))], [0.026, 0.014, 0.005], 6, 0.008, a)
    m = s.wood(L, "drift", 3400, tint=0.42 * V(1.05, 0.95, 0.9), bump=0.18, knob=0.22); mossy(s, m, "java", 80, 0.015, 0.7, 0.95, 1.0, 22, YELL); pad(s, (-0.07, -0.04, 0.0), (0.05, 0.04, 0.026), "cushion", 220, 0.018, GOLDM, floor=-0.01); pad(s, (0.09, 0.02, 0.0), (0.045, 0.045, 0.024), "java", 220, 0.018, YELL, floor=-0.01); stems(s, "feather", [(0.08, 0.05, 0.0), (0.11, 0.04, 0.0)], [0.22, 0.17], 0.36, (1.15, 1.15, 0.8), 0.1, 2); return s.done()
def mossisland():
    s = Piece("S_MossIsland", 35)
    for c, r, k, t in (((0, 0, 0), (0.075, 0.05, 0.034), "cushion", GOLDM), ((0.075, 0.03, 0), (0.05, 0.04, 0.028), "java", YELL), ((-0.07, 0.025, 0), (0.05, 0.036, 0.026), "star", YELL), ((0.02, -0.045, 0), (0.04, 0.026, 0.018), "java", YELL)): pad(s, c, r, k, 230, 0.017, t, floor=-0.01)
    return s.done()

# ================================================================= 2 bonsai arch
def tree(s, L, pads, kind="java", tint=1.0, dens=150, h=0.024, mat="bark", bark=1.0, tris=2600):
    m = s.wood(L, mat, tris, tint=0.62 * bark * np.ones(3), bump=0.2, knob=0.2)
    for c, r in pads:
        pad(s, c, r, kind, dens, h, tint, f=4, lean=0.4)
    return m
def bonsail():
    s = Piece("S_BonsaiL", 41); L = Limbs(); o = (0.17, 0.09)
    L.add([(0.2, 0.09, -0.01), (0.19, 0.09, 0.14), (0.15, 0.08, 0.25), (0.13, 0.07, 0.33), (0.17, 0.07, 0.4)], [0.026, 0.022, 0.017, 0.014, 0.008], 7, 0.012, 1); L.add([(0.14, 0.08, 0.3), (0.2, 0.07, 0.33), (0.29, 0.06, 0.345)], [0.012, 0.009, 0.005], 6, 0.008, 2); L.add([(0.15, 0.08, 0.26), (0.09, 0.05, 0.3), (0.05, 0.04, 0.31)], [0.012, 0.008, 0.005], 6, 0.006, 3); L.add([(0.135, 0.075, 0.33), (0.09, 0.08, 0.38), (0.06, 0.08, 0.41)], [0.01, 0.007, 0.004], 6, 0.006, 4); L.add([(0.2, 0.09, 0.07), (0.27, 0.07, 0.16), (0.3, 0.06, 0.25)], [0.013, 0.009, 0.005], 6, 0.01, 5)
    tree(s, L, [((0.13, 0.07, 0.435), (0.1, 0.075, 0.036)), ((0.05, 0.07, 0.415), (0.062, 0.055, 0.026)), ((0.21, 0.07, 0.42), (0.06, 0.055, 0.026)), ((0.3, 0.055, 0.355), (0.065, 0.055, 0.026)), ((0.235, 0.05, 0.335), (0.05, 0.045, 0.022)), ((0.04, 0.035, 0.315), (0.045, 0.04, 0.02)), ((0.31, 0.055, 0.26), (0.04, 0.036, 0.018))], tint=V(1.1, 1.12, 0.75)); return s.done(o)
def bonsais():
    s = Piece("S_BonsaiS", 42); L = Limbs(); o = (-0.2, 0.08)
    L.add([(-0.22, 0.08, -0.01), (-0.2, 0.08, 0.13), (-0.16, 0.07, 0.22), (-0.12, 0.06, 0.3)], [0.022, 0.018, 0.013, 0.006], 7, 0.012, 1); L.add([(-0.2, 0.08, 0.14), (-0.27, 0.07, 0.22), (-0.29, 0.07, 0.3)], [0.013, 0.01, 0.005], 6, 0.01, 2); L.add([(-0.18, 0.075, 0.2), (-0.23, 0.05, 0.245), (-0.25, 0.04, 0.25)], [0.01, 0.007, 0.005], 6, 0.006, 3)
    tree(s, L, [((-0.12, 0.06, 0.315), (0.082, 0.062, 0.032)), ((-0.295, 0.07, 0.32), (0.055, 0.048, 0.026)), ((-0.24, 0.04, 0.262), (0.056, 0.048, 0.024)), ((-0.18, 0.05, 0.285), (0.05, 0.045, 0.022))], tint=V(1.1, 1.12, 0.75)); return s.done(o)
def archbridge():
    s = Piece("S_ArchBridge", 43); L = Limbs(); q = rn(7)
    for k in range(4):
        y = -0.045 + 0.034 * k; j = (q.rand(8) - 0.5) * 0.024; L.add([(-0.2 + j[0], y, -0.012), (-0.18 + j[1], y, 0.1), (-0.125 + j[2], y, 0.2 + j[6]), (0.0, y + 0.006, 0.26 + j[3]), (0.12 + j[4], y, 0.2 + j[7]), (0.17 + j[5], y, 0.1), (0.185 + j[6], y, -0.012)], [0.03, 0.026, 0.026, 0.024, 0.027, 0.028, 0.033], 6, 0.018, k)
    for a, b, c in (((-0.17, -0.05, 0.12), (-0.21, -0.08, 0.05), (-0.25, -0.1, -0.01)), ((0.16, -0.05, 0.12), (0.2, -0.08, 0.05), (0.23, -0.1, -0.01)), ((-0.1, -0.05, 0.215), (-0.06, -0.07, 0.17), (-0.07, -0.075, 0.13))): L.add([a, b, c], [0.018, 0.012, 0.005], 6, 0.01, 9)
    m = s.wood(L, "bark", 5200, tint=0.6, bump=0.22, knob=0.25); up = lambda P, N: sstep(0.05, 0.5, N[:, 2] + (noise(P, 20, 3) - 0.5) * 0.7) * sstep(0.1, 0.17, P[:, 2]); s.mossbase(m, up); s.moss(m, "flame", 150, 0.032, up, V(1.05, 1.1, 0.8), lift=0.6, lean=0.35); s.moss(m, "java", 60, 0.026, up, V(1.1, 1.12, 0.75))
    for x, z in ((-0.09, 0.265), (0.03, 0.285), (0.1, 0.25)): pad(s, (x, 0.0, z), (0.055, 0.06, 0.03), "java", 150, 0.026, V(1.1, 1.12, 0.75), f=4)
    drape(s, m, "weeping", 40, 0.05, lambda P, N: sstep(0.5, 0.1, np.abs(N[:, 2])) * sstep(0.14, 0.2, P[:, 2])); return s.done((0, 0))
def archside(name, sx, seed):
    s = Piece(name, seed); X = lambda x: sx * x; T = V(0.95, 0.78, 0.62)
    for c, r, rz in (((0.3, 0.02, 0.05), (0.13, 0.11, 0.1), 10), ((0.42, 0.0, 0.025), (0.1, 0.1, 0.075), 40), ((0.24, -0.06, 0.02), (0.08, 0.06, 0.055), -20), ((0.36, 0.05, 0.12), (0.085, 0.07, 0.07), 60)): s.last = s.rock((X(c[0]), c[1], c[2]), r, "boulder", 0, 0, rz, f=8, cuts=16, soft=0.05, rough=0.1, tint=T * 0.8, lay=0.12, nl=5); mossy(s, s.last, "java", 110, 0.02, 0.45, 0.8, 0.9, 18, V(1.0, 1.08, 0.75))
    L = Limbs(); q = rn(seed)
    for i in range(9): a = 20 + 320 * i / 9 + q.rand() * 20; t = V(X(0.32), 0.02, 0.15) + V(math.cos(math.radians(a)) * 0.05, math.sin(math.radians(a)) * 0.04, 0.02 * q.rand()); d = dirv(a, 0) * V(0.17, 0.13, 0); L.add([tuple(t), tuple(t + d * 0.6 + V(0, 0, -0.045)), tuple(V(X(0.32), 0.02, 0) + d * 1.08 + V(0, 0, 0.02)), tuple(V(X(0.32), 0.02, 0) + d * 1.3 + V(0, 0, -0.012))], [0.014 + 0.008 * q.rand(), 0.017, 0.013, 0.006], 5, 0.016, i)
    w = s.wood(L, "bark", 3600, tint=V(1.05, 0.85, 0.68) * 0.85, bump=0.22, knob=0.25); mossy(s, w, "java", 70, 0.018, 0.6, 0.9, 1.0, 22, V(1.0, 1.08, 0.75))
    f = lambda P, N: sstep(0.0, 0.5, N[:, 2]) * sstep(0.05, -0.02, P[:, 1]); ferns(s, s.last, 3, 0.075, f, "javafern", 0.2, (6, 9)); ferns(s, w, 4, 0.06, f, "anubias", 0.42, (5, 7)); tuft(s, (X(0.21), -0.11, 0.0), 0.03, 16, 0.05, (0.95, 1.1, 0.75)); pebbles(s, (X(0.24), -0.13), (0.1, 0.035), 12, 0.018, ("boulder", "river"), (0.8, 1.25)); return s.done((X(0.32), 0))
def archleft(): return archside("S_ArchLeft", -1, 44)
def archright(): return archside("S_ArchRight", 1, 47)

# ================================================================= 3 the wave
def wave_parts(s, part, k=0.0):
    """-> the shards of one part: (a, b, width, thickness)"""
    q = rn({"curl": 61, "fan": 62, "crest": 63, "base": 64}[part]); O = []; add = lambda x, z, y, a, l, w, t: O.append((V(x, y, z) - dirx(a) * l * 0.42, V(x, y, z) + dirx(a) * l * 0.58, w, t))
    if part == "curl":
        cx, cz, R = -0.12, 0.2, 0.082
        for i in range(17):
            u = i / 16; a = 238 - 330 * u; r = R * (1 - 0.3 * max(0, u - 0.72) / 0.28); 
            for y in ((-0.035, 0.0, 0.035) if u < 0.8 else (0.0,)): add(cx + r * math.cos(math.radians(a)), cz + r * math.sin(math.radians(a)), y + (q.rand() - 0.5) * 0.02, a - 90 - 8 + q.rand() * 8, 0.085 - 0.03 * u + 0.02 * q.rand(), 0.042, 0.034 - 0.012 * u)
        for i in range(14): x = -0.22 + 0.2 * q.rand(); add(x, 0.03 + 0.08 * q.rand(), -0.04 + 0.1 * q.rand(), 160 - 25 * q.rand() + (x + 0.12) * -120, 0.13 + 0.05 * q.rand(), 0.055, 0.04)
        for i in range(7): add(-0.06 + 0.1 * i / 6, 0.285 - 0.004 * i, -0.04 + 0.08 * q.rand(), 24 - 3 * i, 0.12, 0.05, 0.034)
    if part == "fan":
        for i in range(46):
            u = i / 45; y = (q.rand() - 0.5) * 0.2; bx = np.interp(u, (0, 0.3, 0.6, 1), (0.02, 0.18, 0.3, 0.2)); bz = np.interp(u, (0, 0.3, 0.6, 1), (0.27, 0.27, 0.17, 0.07)); a = np.interp(u, (0, 0.3, 0.6, 1), (34, 20, -22, -66)); l = 0.15 + 0.09 * q.rand(); add(bx + (q.rand() - 0.5) * 0.09, bz + (q.rand() - 0.5) * 0.06, y * (1 - 0.3 * u), a + (q.rand() - 0.5) * 16, l, 0.055 + 0.02 * q.rand(), 0.036 + 0.014 * q.rand())
        for x, z, a, l in ((0.37, 0.31, 10, 0.24), (0.45, 0.2, -24, 0.27), (0.5, 0.14, -30, 0.24), (0.25, 0.335, 26, 0.2), (0.42, 0.08, -52, 0.2)): add(x, z, -0.02, a, l, 0.05, 0.036)
        for i in range(9): add(0.02 + 0.28 * i / 8, 0.05 + 0.1 * q.rand(), 0.03, -80 + 40 * q.rand(), 0.2, 0.09, 0.07)
    if part == "crest":
        C = spline([(-0.22, 0, 0.03), (-0.36, 0, 0.12), (-0.45, 0, 0.25), (-0.53, 0, 0.4)], 12); D = nz(np.gradient(C, axis=0))
        for i in range(34): u = q.rand() ** 0.8; j = int(u * (len(C) - 1)); a = math.degrees(math.atan2(D[j][2], D[j][0])); w = 0.06 * (1 - 0.5 * u); add(C[j][0] + (q.rand() - 0.5) * 2 * w, C[j][2] + (q.rand() - 0.5) * 0.03, (q.rand() - 0.5) * 0.17 * (1 - 0.55 * u), a + (q.rand() - 0.5) * 16, 0.13 + 0.07 * q.rand(), 0.055 - 0.015 * u, 0.04 - 0.01 * u)
        for x, z, a, l in ((-0.475, 0.4, 60, 0.13), (-0.44, 0.425, 15, 0.12), (-0.39, 0.415, -28, 0.12), (-0.345, 0.375, -52, 0.11), (-0.42, 0.37, 30, 0.12), (-0.38, 0.38, -10, 0.1)): add(x, z, 0.0, a, l, 0.044, 0.032)
        for i in range(8): add(-0.42 + 0.2 * i / 7, 0.03, -0.09 + 0.16 * q.rand(), 170 - 30 * q.rand(), 0.17, 0.07, 0.05)
    if part == "base":
        for i in range(24): x = -0.24 + 0.5 * i / 23; add(x + (q.rand() - 0.5) * 0.06, 0.012 + 0.035 * q.rand() * (1 - abs(x) * 2), (q.rand() - 0.5) * 0.12, 180 + (q.rand() - 0.5) * 22 + 10 * math.sin(x * 9), 0.13 + 0.07 * q.rand(), 0.055, 0.04)
    return O
def dirx(a): a = math.radians(a); return V(math.cos(a), 0, math.sin(a))
def wave(part, green, org, seed):
    s = Piece({"curl": "S_WaveCurl", "fan": "S_WaveFan", "crest": "S_WaveCrest", "base": "S_WaveBase"}[part] + ("Moss" if green else ""), seed); t = V(0.95, 0.9, 0.92) if not green else V(0.5, 0.56, 0.66); q = rn(seed)
    for a, b, w, th in wave_parts(s, part):
        yy = (q.rand() - 0.5) * 0.35; b = b + V(0, yy * np.linalg.norm(b - a), 0); m = s.shard(a, b, w * 1.15, th * 1.2, "shard", up=(0.1, -0.35, 1.0), tint=t * (0.72 + 0.5 * q.rand()), f=3 if green or part == "fan" else 4, seed=q.randint(1 << 30), taper=0.5, rough=0.13)
        if green: mossy(s, m, ("java", "christmas", "weeping")[q.randint(3)], 95, 0.02, 0.5, 0.85, 1.0, 14, V(0.85, 1.0, 0.8), lift=0.2)
    if green and part != "base": ferns(s, s_all(s), 3, 0.06, None, "javafern", 0.2, (5, 8), 0.9)
    if green: lo = lambda P, N: sstep(0.1, 0.02, P[:, 2]) * sstep(0.2, 0.6, N[:, 2]); s.moss(s_all(s), "java", 80, 0.026, lo, V(0.8, 1.0, 0.7))
    return s.done(org, reach=0.1)
def s_all(s):
    P = []; T = []; N = []; b = 0
    for p in s.q:
        if p["dep"] is None: P.append(p["P"]); N.append(p["N"]); T.append(p["T"] + b); b += len(p["P"])
    return np.vstack(P), np.vstack(T), np.vstack(N)
W_ORG = dict(curl=(-0.12, 0.0), fan=(0.24, 0.0), crest=(-0.4, 0.0), base=(0.0, 0.0))
WAVE = [lambda k=k, g=g, i=i: wave(k, g, W_ORG[k], 65 + i) for g in (False, True) for i, k in enumerate(("crest", "curl", "fan", "base"))]

# ================================================================= 4 moss cliffs
def cliff(name, stones, seed, org=(0, 0), hang=0.085):
    s = Piece(name, seed)
    for c, r, rz, ry in stones:
        m = s.rock(c, r, "boulder", 0, ry, rz, f=11, cuts=12, soft=0.035, rough=0.17, freq=2.6, tint=V(0.42, 0.46, 0.42)); mossy(s, m, "java", 150, 0.022, 0.25, 0.65, 0.9, 16, V(1.15, 1.15, 0.65)); z = c[2] + r[2] * 0.8; drape(s, m, "weeping", 95, hang, lambda P, N, z=z: sstep(0.85, 0.3, np.abs(N[:, 2])) * sstep(0.42, 0.6, noise(P * V(1, 1, 0.22), 24, seed)) * sstep(z * 0.2, z * 0.75, P[:, 2]), V(1.15, 1.15, 0.65), 0.42)
    b = min(c[1] - r[1] for c, r, _, _ in stones); x0 = min(c[0] - r[0] for c, r, _, _ in stones); x1 = max(c[0] + r[0] for c, r, _, _ in stones)
    for i in range(4): pad(s, (x0 + (x1 - x0) * (i + 0.5) / 4, b + 0.02 + 0.02 * s.r.rand(), 0.0), (0.038, 0.03, 0.02), "java", 200, 0.018, V(1.15, 1.15, 0.65), f=4, floor=-0.01)
    return s.done(org)
def clifftall(): return cliff("S_CliffTall", [((0.0, 0.03, 0.16), (0.085, 0.07, 0.24), 12, 3), ((0.095, 0.0, 0.1), (0.06, 0.055, 0.16), -15, -4), ((-0.1, 0.0, 0.11), (0.06, 0.055, 0.17), 30, 5), ((-0.035, -0.06, 0.05), (0.055, 0.04, 0.09), 0, 0)], 71)
def clifftwin(): return cliff("S_CliffTwin", [((-0.035, 0.0, 0.12), (0.05, 0.05, 0.19), 10, -3), ((0.055, 0.015, 0.1), (0.045, 0.045, 0.15), -25, 4), ((0.12, -0.01, 0.05), (0.05, 0.045, 0.085), 15, 0)], 72)
def mossslab():
    s = Piece("S_MossSlab", 73); m = s.rock((0, 0, 0.018), (0.115, 0.075, 0.034), "slate", 3, -4, 10, f=9, cuts=20, soft=0.05, rough=0.07, tint=V(0.62, 0.66, 0.6), lay=0.25, nl=3, flat=1.0); mossy(s, m, "star", 200, 0.016, 0.45, 0.75, 0.45, 12, V(1.15, 1.12, 0.65)); s.moss(m, "java", 60, 0.02, lambda P, N: sstep(0.3, 0.6, N[:, 2]) * sstep(0.05, 0.09, np.hypot(P[:, 0], P[:, 1] * 1.4)), V(1.1, 1.12, 0.7)); return s.done()

# ================================================================= 8 nature corner
def cornerroot():
    s = Piece("S_CornerRoot", 81); L = Limbs(); o = (-0.22, 0.03)
    L.add([(-0.5, 0.1, 0.36), (-0.45, 0.09, 0.27), (-0.36, 0.06, 0.19), (-0.24, 0.03, 0.125), (-0.12, 0.0, 0.06), (-0.02, -0.04, -0.01)], [0.012, 0.022, 0.028, 0.032, 0.026, 0.012], 7, 0.016, 1); L.add([(-0.24, 0.03, 0.12), (-0.13, 0.04, 0.17), (0.0, 0.03, 0.22), (0.12, 0.01, 0.235)], [0.026, 0.02, 0.014, 0.006], 7, 0.014, 2); L.add([(-0.03, 0.03, 0.205), (0.03, 0.01, 0.255), (0.07, 0.0, 0.29)], [0.012, 0.008, 0.003], 6, 0.01, 3); L.add([(-0.3, 0.04, 0.15), (-0.32, 0.0, 0.07), (-0.36, -0.03, -0.01)], [0.024, 0.02, 0.016], 6, 0.01, 4); L.add([(-0.2, 0.03, 0.11), (-0.17, 0.09, 0.05), (-0.13, 0.12, -0.01)], [0.02, 0.017, 0.012], 6, 0.01, 5)
    m = s.wood(L, "bark", 4000, tint=0.66 * V(1.05, 0.95, 0.85), bump=0.2, knob=0.22); mossy(s, m, "christmas", 80, 0.022, 0.5, 0.9, 1.0, 16)
    for p, c, n, l, w in (((-0.3, 0.05, 0.17), "javafern", 11, 0.17, 0.036), ((-0.2, 0.05, 0.14), "javafern", 11, 0.19, 0.038), ((-0.12, 0.05, 0.18), "bolbitis", 9, 0.15, 0.065), ((-0.25, 0.0, 0.12), "bolbitis", 8, 0.13, 0.058), ((-0.38, 0.05, 0.21), "javafern", 9, 0.15, 0.033), ((-0.08, 0.0, 0.07), "javafern", 7, 0.1, 0.024)): rosette(s, c, p, n, l, w, (5, 80), None, 0.45, seg=5, sway=0.45)
    r = s.rock((-0.2, -0.05, 0.03), (0.065, 0.045, 0.05), "boulder", f=7, cuts=14, tint=V(0.7, 0.78, 0.78)); mossy(s, r, "java", 100, 0.018, 0.5, 0.8, 0.9)
    for p in ((-0.33, -0.04, 0.0), (-0.42, 0.02, 0.0), (-0.12, -0.06, 0.0), (-0.28, -0.08, 0.0)): rosette(s, "anubias", p, 8, 0.11, 0.042, (10, 75), None, 0.5, stalk=0.4, seg=4, sway=0.25, tint=V(1.05, 1.1, 0.85))
    return s.done(o)
def boulders():
    s = Piece("S_Boulders", 82)
    for c, r, rz in (((-0.075, 0.0, 0.04), (0.062, 0.055, 0.066), 20), ((0.045, 0.01, 0.05), (0.072, 0.06, 0.078), -30), ((0.14, -0.015, 0.02), (0.04, 0.036, 0.038), 50)): m = s.rock(c, r, "boulder", 0, 0, rz, f=8, cuts=30, soft=0.12, rough=0.04, tint=V(0.55, 0.68, 0.7)); mossy(s, m, "minichristmas", 60, 0.012, 0.8, 0.97, 1.2, 20)
    pebbles(s, (0.02, -0.06), (0.13, 0.03), 11, 0.013, ("boulder", "river"), (0.6, 1.1)); return s.done()
def stones():
    s = Piece("S_Stones", 83)
    for c, r, rz, t in (((0, 0, 0.02), (0.05, 0.036, 0.034), 20, 0.9), ((0.06, 0.02, 0.014), (0.034, 0.028, 0.024), -30, 1.1), ((-0.055, 0.01, 0.01), (0.03, 0.026, 0.018), 50, 0.75), ((0.02, -0.04, 0.008), (0.026, 0.02, 0.016), 5, 1.2)): s.rock(c, r, "boulder", 0, 0, rz, f=6, cuts=18, soft=0.07, tint=t * V(0.95, 1.0, 1.0))
    pebbles(s, (0.01, -0.01), (0.1, 0.06), 12, 0.011, ("boulder", "river"), (0.7, 1.25)); return s.done()

# ================================================================= 9 jungle
def jungleroot():
    s = Piece("S_JungleRoot", 91); L = Limbs()
    L.add([(0.03, 0.0, -0.012), (0.02, 0.0, 0.08), (-0.03, 0.0, 0.17), (-0.11, 0.0, 0.235), (-0.17, 0.0, 0.28), (-0.13, 0.02, 0.345), (-0.05, 0.03, 0.38)], [0.045, 0.036, 0.028, 0.024, 0.022, 0.018, 0.008], 7, 0.018, 1); L.add([(0.0, 0.0, 0.11), (0.05, 0.01, 0.17), (0.09, 0.02, 0.24)], [0.026, 0.022, 0.016], 6, 0.012, 2); L.add([(-0.15, 0.0, 0.27), (-0.22, -0.01, 0.3), (-0.27, -0.01, 0.36)], [0.016, 0.01, 0.004], 6, 0.01, 3)
    for a, l in ((170, 0.15), (215, 0.17), (265, 0.13), (320, 0.17), (10, 0.15), (80, 0.13)): d = dirv(a, 0); L.add([(0.02, 0, 0.09), tuple(V(0.02, 0, 0.045) + d * l * 0.42), tuple(V(0.02, 0, -0.01) + d * l)], [0.03, 0.02, 0.007], 6, 0.012, a)
    m = s.wood(L, "bark", 4600, tint=0.68 * V(1.05, 0.95, 0.88), bump=0.24, knob=0.25); mossy(s, m, "java", 60, 0.018, 0.6, 0.9, 1.0, 18); tuft(s, (0.08, 0.02, 0.23), 0.1, 150, 0.17, (0.98, 1.12, 0.7), spread=0.95, droop=0.4); ferns(s, m, 4, 0.08, lambda P, N: sstep(0.2, 0.6, N[:, 2]) * sstep(0.1, 0.2, P[:, 2]), "javafern", 0.2, (5, 8)); return s.done()

# ================================================================= 10 sunroom
def pot(s, c, r, h, col=V(1.2, 0.62, 0.42)): P, T, N = lathe_([(r * 0.7, 0), (r * 0.92, h * 0.8), (r * 1.08, h * 0.8), (r * 1.1, h), (r * 0.95, h), (r * 0.9, h * 0.86), (0.0005, h * 0.86)], 20); s.put(P + V(*c), T, N, TRI["river"], col * 1.6)
def lathe_(pr, n):
    p = np.array(pr, float); m = len(p); a = np.linspace(0, 2 * np.pi, n + 1); P = np.stack([np.outer(p[:, 0], np.cos(a)), np.outer(p[:, 0], np.sin(a)), np.repeat(p[:, 1:2], n + 1, 1)], -1).reshape(-1, 3); T = grid_tris(m, n + 1); Q = P[T].reshape(-1, 3); f = np.cross(Q[1::3] - Q[::3], Q[2::3] - Q[::3]); N = np.repeat(nz(f), 3, 0); T2 = np.arange(len(Q)).reshape(-1, 3); c = Q[::3] * V(1, 1, 0)
    if (N[::3][:n * 4] * c[:n * 4]).sum() < 0: T2 = T2[:, ::-1].copy(); N = -N
    return Q, T2, N
def potshelf():
    """Stands on the floor of the tank; the board with the pots is above the water."""
    s = Piece("S_PotShelf", 101); z = 0.41; w = "drift"
    for x in (-0.13, 0.13): s.twig([(x, 0.02, -0.012), (x * 1.01, 0.021, 0.2), (x, 0.02, z)], 0.007, w, 0.6, 7)
    for y in (-0.028, 0.022): P, T, N = box_((0, y, z + 0.006), (0.36, 0.045, 0.012)); s.put(P, T, N, ALONG[w], 0.85, np.stack([(P[:, 0] + 0.3) * 7, (P[:, 1] + P[:, 2] + 1) * 7], 1))
    for i, x in enumerate((-0.115, 0.0, 0.115)):
        pot(s, (x, -0.004, z + 0.012), 0.035, 0.055); c = V(x, -0.004, z + 0.06); q = s.r
        for j in range(5): a = q.rand() * 360; d = dirv(a, 35 + 45 * q.rand()); l = 0.08 + 0.06 * q.rand(); C = spline([c, c + d * l * 0.6, c + d * l + V(0, 0, 0.01)], 4); s.twig(C, [0.0025, 0.0014], "bark", V(1.0, 1.2, 0.7), 4, 0.1, dep=0.6)
        k = rock_mesh(c + V(0, 0, 0.055), (0.052, 0.045, 0.05), None, i + 5, 3, 20, 0.2, 0.1, floor=None); sprigs(s, k, 34, 0.075, "ficus", None, (V(1.05, 1.1, 0.85), V(1.2, 1.15, 0.9), V(0.95, 1.05, 0.8))[i], sway=0.1)
        if i != 1: B = c + V(0.02, -0.03, -0.01); s.card("leaf", "ivy", np.array([B, B + V(-0.03, 0.0, 0.0)]), np.array([[0.1, -0.12, -1.0], [-0.15, -0.1, -1.0]]), np.array([[1.0, 0, 0.1], [1.0, 0, -0.1]]), np.array([0.13, 0.1]), 0.07, np.tile([0, -0.8, 0.6], (2, 1)), np.ones((2, 3)), (0.7, 1.0), 0.15, None, 2)
    return s.done()
def box_(c, z): x, y, h = [q / 2 for q in z]; F = [((1, 0, 0), (0, 1, 0), (0, 0, 1)), ((-1, 0, 0), (0, -1, 0), (0, 0, 1)), ((0, 1, 0), (-1, 0, 0), (0, 0, 1)), ((0, -1, 0), (1, 0, 0), (0, 0, 1)), ((0, 0, 1), (1, 0, 0), (0, 1, 0)), ((0, 0, -1), (-1, 0, 0), (0, 1, 0))]; H = V(x, y, h); P = np.array([(V(*n) + a * V(*u) + b * V(*v)) * H + V(*c) for n, u, v in F for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]); T = np.array([(4 * i, 4 * i + 1, 4 * i + 2, 4 * i, 4 * i + 2, 4 * i + 3) for i in range(6)]).reshape(-1, 3); return P, T, np.repeat(np.array([f[0] for f in F], float), 4, 0)
def marsh():
    s = Piece("S_MarshTangle", 102); L = Limbs(); L.add([(-0.2, 0.0, -0.01), (-0.12, 0.0, 0.05), (0.0, 0.02, 0.085), (0.12, 0.03, 0.14), (0.2, 0.04, 0.22)], [0.012, 0.02, 0.024, 0.02, 0.008], 6, 0.018, 1); L.add([(0.2, 0.0, -0.01), (0.12, 0.0, 0.06), (0.03, 0.03, 0.13), (-0.04, 0.04, 0.22)], [0.016, 0.02, 0.016, 0.006], 6, 0.018, 2); L.add([(0.0, 0.08, -0.01), (0.03, 0.05, 0.08), (0.09, 0.02, 0.2)], [0.02, 0.018, 0.007], 6, 0.014, 3)
    m = s.wood(L, "bark", 2800, tint=0.62, bump=0.2, knob=0.22); mossy(s, m, "java", 90, 0.022, 0.35, 0.75, 0.9); h = mound(s, (0.02, 0.03), (0.21, 0.12), 0.035, seed=4, f=7); carpet(s, h, 90, 0.026); ferns(s, m, 7, 0.12, None, "fern", 0.42, (5, 8), V(1.1, 1.1, 0.75)); ferns(s, m, 6, 0.09, None, "anubias", 0.4, (5, 7)); u = rock_mesh((0.06, 0.05, 0.14), (0.1, 0.05, 0.07), None, 8, 4, 20, 0.2, 0.1, floor=None); sprigs(s, u, 60, 0.07, "ficus", None, V(1.05, 1.1, 0.75)); return s.done()

# ================================================================= 13 root cube, 14 root hill
def rootknot():
    s = Piece("S_RootKnot", 131); L = Limbs(); q = rn(5)
    for i in range(6): a = i * 60 + q.rand() * 25; t = V(-0.03 + math.cos(a) * 0.035, 0.03 + math.sin(a) * 0.03, 0); L.add([tuple(t * V(1.3, 1.3, 0) + V(0, 0, 0.09)), tuple(t + V(0.01 * math.sin(a * 3), 0, 0.18)), tuple(t * 1.2 + V(-0.02, 0, 0.27)), tuple(t * 1.7 + V(-0.01, 0, 0.34 + 0.05 * q.rand()))], [0.024, 0.026, 0.024, 0.008], 6, 0.022, i)
    for a, l in ((250, 0.17), (285, 0.2), (310, 0.24), (335, 0.27), (0, 0.24), (205, 0.17), (170, 0.15), (100, 0.13)): d = dirv(a, 0); L.add([(-0.02, 0.02, 0.17), tuple(V(-0.02, 0.02, 0.1) + d * l * 0.4), tuple(V(-0.02, 0.02, 0.035) + d * l * 0.78), tuple(V(-0.02, 0.02, -0.012) + d * l)], [0.02, 0.015, 0.01, 0.005], 6, 0.014, a)
    m = s.wood(L, "bark", 5200, tint=V(0.62, 0.5, 0.42), bump=0.25, knob=0.28)
    for c, r in (((-0.06, 0.02, 0.375), (0.07, 0.055, 0.03)), ((0.045, 0.0, 0.25), (0.045, 0.04, 0.026)), ((-0.01, 0.03, 0.39), (0.05, 0.045, 0.026)), ((0.09, 0.0, 0.13), (0.032, 0.03, 0.018))): pad(s, c, r, "red", 230, 0.045, V(1.35, 1.1, 0.9), f=4, lean=0.55)
    s.moss(m, "red", 26, 0.04, lambda P, N: sstep(0.1, 0.5, N[:, 2]) * sstep(0.1, 0.2, P[:, 2])); return s.done()
def leafbush():
    s = Piece("S_LeafBush", 132); q = s.r
    for c, r in (((0, 0, 0.055), (0.085, 0.065, 0.06)), ((-0.03, 0.015, 0.14), (0.065, 0.055, 0.06)), ((-0.045, 0.02, 0.215), (0.045, 0.04, 0.045)), ((0.07, -0.01, 0.03), (0.055, 0.045, 0.036))): k = rock_mesh(c, r, None, q.randint(999), 4, 22, 0.2, 0.12, floor=-0.005); s.solid(k, "moss", 0.4); sprigs(s, k, int(area(k) * 1e4 / 100 * 34), 0.078, "carpet", None, V(1.05, 1.08, 0.8), 1.0, 0.5)
    return s.done()
def hillside(name, seed, hi, x0, x1, roots, org):
    """The slope of the root hill: stones at its foot, wood that sticks out, leaves of all kinds above."""
    s = Piece(name, seed); q = rn(seed); n = max(3, int((x1 - x0) / 0.085)); H = lambda x: np.interp(x, (x0, x1), hi)
    for i in range(n): x = x0 + (x1 - x0) * (i + 0.5) / n; r = 0.042 + 0.022 * q.rand(); s.rock((x, -0.1 + 0.03 * q.rand(), r * 0.55), (r * 1.15, r * 0.9, r * 0.95), "boulder", 0, 0, q.rand() * 180, f=6, cuts=18, soft=0.09, tint=V(0.75, 0.82, 0.84) * (0.8 + 0.4 * q.rand()))
    c = [(x0 + (x1 - x0) * (i + 0.5) / n) for i in range(n)]; core = []
    for x in c: h = H(x); m = rock_mesh((x, 0.04, h * 0.3), (0.075, 0.11, h * 0.52), None, q.randint(999), 5, 20, 0.15, 0.12, floor=-0.012); s.solid(m, "soil", 0.6); core.append(m)
    L = Limbs(); [L.add(p, r, 6, 0.012, i) for i, (p, r) in enumerate(roots)]; w = s.wood(L, "bark", 2600, tint=V(0.55, 0.42, 0.36), bump=0.2, knob=0.22)
    for m, x in zip(core, c):
        h = H(x); up = lambda P, N: sstep(-0.35, 0.3, N[:, 2] - N[:, 1] * 0.6); s.moss(m, "christmas", 45, 0.045, up, V(0.95, 1.05, 0.85)); sprigs(s, m, 26, 0.075, "ficus", lambda P, N, h=h: up(P, N) * sstep(h * 0.95, h * 0.3, P[:, 2]), V(0.95, 1.05, 0.8)); ferns(s, m, 4, 0.08 + 0.12 * h, lambda P, N, h=h: up(P, N) * sstep(h * 0.35, h * 0.7, P[:, 2]), "fern", 0.4, (6, 9), V(0.95, 1.05, 0.8), (0, 80)); ferns(s, m, 2, 0.1, up, "bolbitis", 0.42, (5, 8), 1.1)
    for i in range(n + 1): rosette(s, "anubias", (x0 + (x1 - x0) * i / n, -0.13 + 0.02 * q.rand(), 0.004), 6, 0.055, 0.024, (15, 70), None, 0.5, stalk=0.35, seg=3, sway=0.2, tint=V(1.1, 1.15, 0.8))
    return s.done(org)
def hillr(): return hillside("S_HillR", 141, (0.24, 0.33), 0.1, 0.46, [([(0.3, 0.0, 0.2), (0.25, -0.09, 0.1), (0.27, -0.16, -0.01)], [0.022, 0.018, 0.012]), ([(0.42, 0.0, 0.1), (0.43, -0.02, 0.24), (0.44, 0.0, 0.42)], [0.016, 0.014, 0.008]), ([(0.16, -0.02, 0.14), (0.12, -0.11, 0.06), (0.08, -0.18, -0.005)], [0.018, 0.013, 0.006]), ([(0.2, 0.0, 0.18), (0.14, 0.0, 0.29), (0.09, 0.0, 0.37)], [0.02, 0.015, 0.006])], (0.28, 0.0))
def hilll(): return hillside("S_HillL", 142, (0.07, 0.2), -0.22, 0.1, [([(-0.02, 0.0, 0.1), (-0.13, -0.02, 0.2), (-0.23, -0.03, 0.27)], [0.021, 0.016, 0.006]), ([(-0.08, 0.0, 0.07), (-0.18, -0.02, 0.13), (-0.27, -0.03, 0.155)], [0.017, 0.012, 0.005]), ([(0.04, 0.0, 0.16), (-0.02, 0.0, 0.26), (-0.07, 0.0, 0.33)], [0.019, 0.014, 0.006]), ([(-0.12, -0.02, 0.05), (-0.24, -0.08, 0.025), (-0.34, -0.12, 0.002)], [0.017, 0.012, 0.005]), ([(-0.16, 0.0, 0.05), (-0.29, 0.02, 0.045), (-0.42, 0.02, 0.005)], [0.013, 0.008, 0.004]), ([(0.0, -0.05, 0.06), (0.0, -0.13, 0.03), (-0.03, -0.18, -0.005)], [0.016, 0.013, 0.007])], (-0.06, 0.0))

# ================================================================= 15 floating isles
def isle(name, seed, tops):
    s = Piece(name, seed); q = rn(seed)
    for x, y, z, w, d, t in tops:
        m = s.rock((x, y, z - t * 0.35), (w / 2, d / 2, t * 0.8), "boulder", 0, 0, q.rand() * 20 - 10, f=9, cuts=12, soft=0.035, rough=0.15, tint=V(0.3, 0.34, 0.32), flat=0.8); P, T, N = m
        k = max(w, d) / 0.17; h = z - t * 0.7 # a rock stem, thin in the middle, on a foot with moss: the island seems to float
        s.rock((x + 0.004, y + 0.012, h * 0.66), (0.0135 * k ** 0.5, 0.012 * k ** 0.5, h * 0.46), "boulder", q.rand() * 8 - 4, q.rand() * 8 - 4, q.rand() * 180, f=6, cuts=9, soft=0.03, rough=0.22, tint=V(0.1, 0.12, 0.115))
        fm = s.rock((x, y + 0.012, 0.003), (0.027 * k ** 0.5, 0.023 * k ** 0.5, 0.016), "boulder", 0, 0, q.rand() * 180, f=5, cuts=9, soft=0.03, rough=0.2, tint=V(0.3, 0.34, 0.32)); fu = upm(0.3, 0.7, 0.4, 16, seed); s.mossbase(fm, fu); s.moss(fm, "java", 45, 0.02, fu, V(1.1, 1.12, 0.6))
        up = lambda P, N: sstep(0.35, 0.7, N[:, 2] + (noise(P, 14, seed) - 0.5) * 0.3); s.mossbase(m, up); s.moss(m, "star", 150, 0.019, up, V(1.15, 1.15, 0.6)); s.moss(m, "java", 55, 0.024, up, V(1.15, 1.15, 0.62)); drape(s, m, "java", 34, 0.026, lambda P, N, a=z - t * 0.1: sstep(0.7, 0.2, np.abs(N[:, 2])) * sstep(a - 0.02, a, P[:, 2]), V(1.0, 1.05, 0.6), 1.1)
    return s.done()
def islel(): return isle("S_IsleL", 151, [(0, 0, 0.29, 0.27, 0.18, 0.1)])
def islem(): return isle("S_IsleM", 152, [(-0.055, 0.02, 0.2, 0.17, 0.13, 0.06), (0.075, -0.03, 0.13, 0.15, 0.11, 0.05)])
def isles_(): return isle("S_IsleS", 153, [(-0.08, 0.02, 0.095, 0.12, 0.09, 0.04), (0.04, -0.035, 0.06, 0.12, 0.085, 0.035), (0.11, 0.045, 0.085, 0.1, 0.08, 0.035)])
def skybonsai():
    s = Piece("S_SkyBonsai", 154); L = Limbs(); L.add([(0.0, 0.0, -0.012), (0.0, 0.0, 0.2), (0.0, 0.0, 0.4), (0.04, 0.0, 0.5), (0.13, 0.0, 0.565), (0.3, 0.0, 0.575), (0.48, 0.0, 0.555), (0.64, 0.0, 0.575)], [0.02, 0.019, 0.018, 0.017, 0.014, 0.01, 0.007, 0.003], 7, 0.012, 1); q = s.r; tips = []
    for x, y, z, u in ((0.12, 0.05, 0.68, 0.12), (0.06, -0.04, 0.66, 0.07), (0.22, -0.05, 0.655, 0.18), (0.32, 0.05, 0.64, 0.28), (0.42, -0.05, 0.62, 0.38), (0.54, 0.03, 0.63, 0.48), (0.02, 0.03, 0.6, 0.05)): z0 = np.interp(u, (0.04, 0.13, 0.3, 0.48, 0.64), (0.5, 0.565, 0.575, 0.555, 0.575)); L.add([(u, 0, z0), ((x + u) / 2, y * 0.6, (z + z0) / 2 + 0.005), (x, y, z)], [0.008, 0.006, 0.0035], 5, 0.008, int(x * 99)); tips.append((x, y, z))
    s.wood(L, "bark", 3000, tint=V(0.9, 0.8, 0.7), bump=0.16, knob=0.18)
    for x, y, z in tips + [(0.62, 0, 0.585), (0.48, 0.0, 0.575), (0.15, 0, 0.6), (0.3, 0, 0.6)]: k = rock_mesh((x, y, z), (0.062, 0.05, 0.036), None, q.randint(999), 3, 20, 0.2, 0.1, floor=None); sprigs(s, k, 22, 0.062, "ficus", None, V(1.25, 1.18, 0.6), 0.95, 0.7, sway=0.12, dep=(0.45, 1.0))
    return s.done()

# ================================================================= 5 moss canyon (terrarium)
def slatewall(name, sx, seed):
    """One side of the canyon: soil and moss with slates sticking out of it."""
    s = Piece(name, seed); q = rn(seed); X = lambda x: sx * x; T = V(1.1, 1.18, 1.2)
    for i, (z, r) in enumerate(((0.12, 0.09), (0.3, 0.075), (0.48, 0.07), (0.63, 0.062))): m = rock_mesh((X(0.05), 0.02, z), (r * 1.0, 0.17, 0.13), None, seed + i, 7, 22, 0.15, 0.16, 2.4, floor=-0.012); s.solid(m, "soil", 0.7); mk = lambda P, N: sstep(0.05, 0.4, noise(P, 9, seed) - 0.15 + N[:, 2] * 0.3 - sx * N[:, 0] * 0.35); s.mossbase(m, mk, "moss", V(0.9, 0.9, 0.55)); s.moss(m, "java", 60, 0.036, mk, V(1.3, 1.15, 0.5), lift=0.2); s.moss(m, "cushion", 40, 0.03, mk, V(1.25, 1.1, 0.55), lift=0.4)
    S = [((-0.0, -0.09, -0.01), (-0.01, -0.09, 0.2), 0.13, 0.05), ((0.0, 0.06, 0.2), (-0.05, 0.03, 0.44), 0.16, 0.04), ((0.03, -0.1, 0.24), (0.0, -0.1, 0.42), 0.1, 0.04), ((0.05, -0.05, 0.47), (-0.09, -0.06, 0.53), 0.12, 0.035), ((0.05, 0.08, 0.6), (-0.07, 0.07, 0.65), 0.13, 0.035), ((0.05, 0.02, 0.13), (-0.08, 0.0, 0.16), 0.12, 0.035), ((0.02, 0.13, 0.05), (-0.04, 0.12, 0.27), 0.12, 0.045)]
    for i, (a, b, w, t) in enumerate(S): m = s.shard((X(a[0]), a[1], a[2]), (X(b[0]), b[1], b[2]), w * 1.25, t * 1.2, "slate", up=(-sx, -0.3, 0.3 if abs(b[2] - a[2]) > 0.1 else 3.0), tint=T * (0.8 + 0.5 * q.rand()), f=5, seed=seed + i * 7, taper=0.35, rough=0.1); mossy(s, m, "java", 90, 0.024, 0.7, 0.95, 0.8, 14, V(1.3, 1.15, 0.5), bt=V(0.9, 0.9, 0.55))
    return s.done()
def slatewl(): return slatewall("S_SlateWallL", -1, 51)
def slatewr(): return slatewall("S_SlateWallR", 1, 57)
def slatebridge():
    s = Piece("S_SlateBridge", 53); q = rn(53); T = V(0.75, 0.8, 0.82)
    for x in (-0.13, 0.14):
        for i in range(5): m = s.rock((x + (q.rand() - 0.5) * 0.045, 0.015 + (q.rand() - 0.5) * 0.03, 0.03 + 0.066 * i), (0.075 - 0.007 * i + 0.02 * q.rand(), 0.06, 0.05), "slate", q.rand() * 16 - 8, q.rand() * 16 - 8, q.rand() * 180, f=6, cuts=11, soft=0.035, rough=0.12, tint=T * (0.6 + 0.45 * q.rand()), lay=0.12, nl=3); mossy(s, m, "java", 90, 0.026, 0.55, 0.85, 0.9, 12, V(1.35, 1.2, 0.5), bt=V(0.9, 0.9, 0.55))
    for a, b, w, t in (((-0.2, 0.0, 0.33), (0.08, 0.01, 0.37), 0.13, 0.05), ((0.22, 0.0, 0.31), (-0.03, 0.0, 0.345), 0.13, 0.05), ((-0.1, 0.02, 0.41), (0.16, 0.02, 0.43), 0.11, 0.045)): m = s.shard(a, b, w * 1.25, t * 1.2, "slate", up=(0, -0.15, 1), tint=T * (0.8 + 0.4 * q.rand()), f=6, seed=q.randint(999), taper=0.3, rough=0.1); drape(s, m, "weeping", 60, 0.06, lambda P, N: sstep(0.7, 0.2, np.abs(N[:, 2])) * sstep(0.4, 0.6, noise(P, 14, 4)), V(1.3, 1.2, 0.55)); mk = upm(0.3, 0.7, 0.9, 9, 5); s.mossbase(m, mk, "moss", V(0.9, 0.9, 0.55)); s.moss(m, "java", 110, 0.036, mk, V(1.35, 1.2, 0.5)); s.moss(m, "cushion", 60, 0.03, mk, V(1.3, 1.15, 0.55))
    for c, r in (((-0.08, -0.01, 0.42), (0.07, 0.05, 0.035)), ((0.1, 0.0, 0.46), (0.065, 0.05, 0.034))): pad(s, c, r, "java", 110, 0.034, V(1.35, 1.2, 0.5), f=4)
    return s.done()
def slatepool():
    s = Piece("S_SlatePool", 54); q = rn(54); n = 26; a = np.linspace(0, 2 * np.pi, n, endpoint=False); R = 0.1 * (1 + 0.14 * np.sin(a * 3 + 1)); P = np.vstack([[(0, 0, 0.012)], np.stack([R * 1.5 * np.cos(a), R * 0.8 * np.sin(a), 0 * a + 0.012], 1)]); s.put(P, [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)], np.tile(UP, (n + 1, 1)), TRI["river"], V(0.16, 0.22, 0.24))
    for i in range(13): b = i / 13 * 6.283 + q.rand() * 0.2; r = 0.03 + 0.022 * q.rand(); m = s.rock((0.165 * math.cos(b), 0.092 * math.sin(b), r * 0.3), (r * 1.3, r, r * (0.6 + 0.7 * q.rand())), "slate", 0, 0, q.rand() * 180, f=5, cuts=14, rough=0.09, tint=V(0.75, 0.82, 0.84) * (0.7 + 0.6 * q.rand()), lay=0.15, nl=3); (mossy(s, m, "java", 120, 0.026, 0.4, 0.8, 0.8, 12, V(1.35, 1.2, 0.5), bt=V(0.9, 0.9, 0.55)) if i % 2 else None)
    pebbles(s, (0, 0), (0.12, 0.06), 10, 0.01, ("river", "boulder"), (0.4, 0.8)); return s.done()

# ================================================================= 6 cork canyon
def roottrunk():
    s = Piece("S_RootTrunk", 161); L = Limbs(); L.add([(0.1, 0.06, 0.62), (0.075, 0.03, 0.5), (0.05, 0.0, 0.4), (-0.05, -0.02, 0.3), (-0.16, -0.03, 0.22), (-0.22, -0.03, 0.12), (-0.2, -0.03, -0.012)], [0.052, 0.05, 0.036, 0.042, 0.036, 0.03, 0.036], 7, 0.02, 1); L.add([(-0.05, -0.01, 0.3), (0.03, -0.03, 0.18), (0.1, -0.04, 0.09), (0.14, -0.05, -0.012)], [0.032, 0.034, 0.03, 0.026], 6, 0.016, 2); L.add([(0.06, 0.02, 0.44), (0.14, 0.01, 0.38), (0.19, -0.01, 0.36)], [0.03, 0.02, 0.007], 6, 0.014, 3); L.add([(-0.17, -0.03, 0.22), (-0.25, -0.04, 0.27), (-0.28, -0.04, 0.34)], [0.022, 0.014, 0.005], 6, 0.012, 4); L.add([(0.1, 0.05, 0.6), (0.14, 0.09, 0.4), (0.15, 0.1, -0.012)], [0.034, 0.03, 0.03], 6, 0.012, 5)
    m = s.wood(L, "drift", 6000, tint=V(0.95, 1.08, 1.25), bump=0.22, knob=0.3, uk=6); mossy(s, m, "java", 85, 0.026, 0.35, 0.8, 1.1, 13, V(1.0, 1.1, 0.7)); mossy(s, m, "minichristmas", 40, 0.02, 0.5, 0.9, 1.1, 19); return s.done()
def rootwall():
    s = Piece("S_RootWall", 162); q = rn(162)
    for i, (x, z) in enumerate(((-0.14, 0.12), (0.12, 0.13), (-0.12, 0.34), (0.13, 0.36), (-0.02, 0.54), (0.15, 0.56), (-0.17, 0.52))): m = rock_mesh((x, 0.02, z), (0.14, 0.055, 0.14), None, i + 5, 7, 24, 0.15, 0.16, 2.6, floor=-0.012); s.solid(m, "soil", V(0.95, 0.75, 0.6)); mk = lambda P, N: sstep(0.42, 0.56, noise(P, 10, 6)) * sstep(0.2, -0.3, N[:, 1]); s.mossbase(m, mk, "moss", 0.8); s.moss(m, "java", 80, 0.032, mk, V(1.0, 1.1, 0.7), lift=0.35)
    for i, (x, z, a, l) in enumerate(((-0.17, 0.1, 70, 0.2), (0.16, 0.16, 105, 0.24), (-0.05, 0.27, 40, 0.22), (0.1, 0.42, 150, 0.2), (-0.16, 0.44, 85, 0.17), (0.03, 0.07, 10, 0.18))): d = dirx(a) * l / 2; c = V(x, -0.045, z); m = s.shard(c - d, c + d, 0.12, 0.036, "bark", up=(0, -1, 0.15), tint=V(0.95, 0.82, 0.7), f=6, seed=i, taper=0.15, rough=0.16); mossy(s, m, "java", 90, 0.026, 0.35, 0.7, 1.0, 12, V(1.0, 1.1, 0.7))
    ferns(s, m, 2, 0.09, None, "fern", 0.42, (5, 7), V(1.1, 1.1, 0.75)); return s.done()

# ================================================================= 7 cork ledges
CORKT = V(1.12, 1.0, 0.82)
def corkrock(s, c, r, rz=0, ry=0, t=1.0, f=8, lay=0.35, nl=4, rough=0.12, **k): return s.rock(c, r, "cork", 0, ry, rz, f=f, cuts=20, soft=0.08, rough=rough, tint=CORKT * t, lay=lay, nl=nl, **k)
def corkshelves():
    s = Piece("S_CorkShelves", 171); q = rn(171)
    for i in range(5): corkrock(s, (0.03 - 0.004 * i, 0.05, 0.035 + 0.08 * i), (0.1 - 0.006 * i, 0.05, 0.062), rz=q.rand() * 10 - 5, ry=q.rand() * 10 - 5, t=0.42 + 0.12 * q.rand(), f=9, lay=0.3, nl=5, rough=0.14) # the dark bark they lean on
    for i in range(10): z = 0.026 + 0.0385 * i; corkrock(s, (0.028 * math.sin(i * 0.7) - 0.01 * i + 0.045, 0.012 * math.cos(i) - 0.006, z), (0.142 - 0.007 * i, 0.088 - 0.004 * i, 0.025), rz=-22 + 8 * i, ry=-7 + 1.6 * i, t=0.8 + 0.4 * q.rand(), f=7, lay=0.2, nl=2, rough=0.14)
    return s.done()
def corkcliff():
    s = Piece("S_CorkCliff", 172); q = rn(172)
    for i, (x, z, w, h) in enumerate(((-0.13, 0.09, 0.15, 0.1), (0.12, 0.08, 0.13, 0.09), (-0.02, 0.21, 0.18, 0.075), (-0.17, 0.3, 0.13, 0.08), (0.12, 0.31, 0.16, 0.07), (-0.06, 0.41, 0.19, 0.075), (0.14, 0.45, 0.12, 0.07), (-0.15, 0.52, 0.12, 0.07), (0.03, 0.55, 0.16, 0.06))): corkrock(s, (x, 0.02 - 0.035 * q.rand(), z), (w, 0.075, h), rz=q.rand() * 16 - 8, ry=q.rand() * 14 - 7, t=0.75 + 0.45 * q.rand(), f=9, lay=0.3, nl=6, rough=0.14)
    m = s_all(s); pad(s, (0.1, -0.03, 0.535), (0.055, 0.04, 0.03), "cushion", 200, 0.022, V(1.4, 1.2, 0.6)); return s.done()
def corkrocks():
    s = Piece("S_CorkRocks", 173); q = rn(173)
    for i in range(7): x = -0.24 + 0.08 * i; r = 0.04 + 0.014 * q.rand(); corkrock(s, (x, 0.02 * math.sin(i * 2.0), r * 0.62), (r, r * 0.9, r * 1.05), rz=q.rand() * 180, ry=q.rand() * 30 - 15, t=0.8 + 0.4 * q.rand(), f=8, lay=0.25, nl=3, rough=0.13)
    return s.done()
def paleroot():
    s = Piece("S_PaleRoot", 174); L = Limbs(); L.add([(0.03, 0, -0.012), (0.01, 0, 0.09), (0.03, 0, 0.17), (-0.005, 0, 0.26), (0.035, 0.01, 0.33), (0.0, 0.01, 0.42), (0.025, 0.02, 0.52)], [0.021, 0.018, 0.02, 0.013, 0.01, 0.006, 0.002], 6, 0.018, 1); L.add([(0.02, 0, 0.18), (0.07, -0.01, 0.24), (0.075, -0.01, 0.27)], [0.016, 0.017, 0.008], 6, 0.008, 2); L.add([(0.0, 0, 0.26), (-0.05, 0, 0.31), (-0.055, 0, 0.36)], [0.009, 0.005, 0.002], 6, 0.01, 3); L.add([(0.01, 0, 0.06), (-0.04, -0.02, 0.02), (-0.08, -0.03, -0.01)], [0.014, 0.01, 0.004], 6, 0.006, 4); L.add([(0.02, 0, 0.05), (0.07, -0.02, 0.02), (0.1, -0.02, -0.01)], [0.014, 0.01, 0.004], 6, 0.006, 5)
    s.wood(L, "drift", 3000, tint=V(1.35, 1.5, 1.7), bump=0.18, knob=0.3); return s.done()

# ================================================================= 12 misty corner, 16 mossy riverbank
def mossbranch():
    s = Piece("S_MossBranch", 121); L = Limbs(); L.add([(-0.22, 0.04, -0.012), (-0.2, 0.04, 0.15), (-0.14, 0.02, 0.33), (-0.02, 0.0, 0.46), (0.1, 0.0, 0.54), (0.2, 0.02, 0.68)], [0.022, 0.019, 0.017, 0.015, 0.012, 0.006], 7, 0.024, 1); L.add([(-0.05, 0.0, 0.44), (0.05, -0.02, 0.4), (0.16, -0.03, 0.42), (0.23, -0.03, 0.4)], [0.012, 0.01, 0.007, 0.003], 7, 0.02, 2); L.add([(-0.17, 0.03, 0.25), (-0.05, -0.01, 0.23), (0.08, -0.03, 0.27), (0.2, -0.03, 0.25)], [0.013, 0.011, 0.009, 0.003], 7, 0.02, 3); L.add([(-0.12, 0.02, 0.36), (-0.19, 0.02, 0.48), (-0.18, 0.02, 0.6)], [0.011, 0.008, 0.003], 6, 0.016, 4)
    m = s.wood(L, "bark", 3600, tint=0.7, bump=0.2, knob=0.25); mk = lambda P, N: sstep(-0.35, 0.35, N[:, 2] + (noise(P, 13, 3) - 0.5) * 1.6); s.mossbase(m, mk, "moss", V(0.85, 0.95, 0.6)); s.moss(m, "java", 150, 0.026, mk, V(1.15, 1.15, 0.65)); drape(s, m, "weeping", 70, 0.06, lambda P, N: sstep(-0.1, -0.5, N[:, 2]) * sstep(0.45, 0.6, noise(P, 12, 9)), V(1.1, 1.15, 0.7), 0.5); return s.done()
def mossbow():
    s = Piece("S_MossBow", 122); L = Limbs(); L.add([(-0.4, 0.0, -0.012), (-0.41, 0.0, 0.11), (-0.35, 0.0, 0.23), (-0.24, 0.0, 0.3), (-0.08, 0.0, 0.27), (0.08, 0.0, 0.18), (0.22, -0.01, 0.13), (0.36, -0.01, 0.15), (0.44, 0.0, 0.24)], [0.04, 0.036, 0.034, 0.032, 0.028, 0.024, 0.02, 0.013, 0.005], 7, 0.022, 1); L.add([(-0.38, 0.0, 0.17), (-0.32, -0.03, 0.1), (-0.17, -0.05, 0.055), (0.0, -0.05, 0.03), (0.16, -0.05, -0.01)], [0.028, 0.027, 0.026, 0.021, 0.01], 7, 0.018, 2); L.add([(0.2, 0.0, 0.135), (0.24, 0.01, 0.06), (0.25, 0.01, -0.012)], [0.016, 0.017, 0.02], 6, 0.01, 3); L.add([(-0.3, 0.0, 0.27), (-0.31, 0.01, 0.36), (-0.27, 0.01, 0.43)], [0.022, 0.014, 0.005], 6, 0.012, 4)
    m = s.wood(L, "bark", 4600, tint=V(0.8, 0.66, 0.56), bump=0.22, knob=0.28); mk = lambda P, N: sstep(0.0, 0.5, N[:, 2] + (noise(P, 9, 4) - 0.5) * 1.3); s.mossbase(m, mk, "moss", V(0.95, 1.0, 0.6)); s.moss(m, "java", 130, 0.03, mk, V(1.25, 1.2, 0.6)); s.moss(m, "cushion", 50, 0.026, mk, V(1.3, 1.2, 0.65)); pad(s, (-0.31, 0.0, 0.29), (0.055, 0.05, 0.036), "cushion", 170, 0.028, V(1.35, 1.2, 0.6)); drape(s, m, "weeping", 45, 0.05, lambda P, N: sstep(-0.1, -0.5, N[:, 2]) * sstep(0.45, 0.6, noise(P, 12, 9)) * sstep(0.1, 0.15, P[:, 2]), V(1.1, 1.15, 0.7), 0.5); ferns(s, m, 5, 0.08, None, "fern", 0.42, (4, 7), V(1.15, 1.15, 0.75)); return s.done()
def fernbank():
    s = Piece("S_FernBank", 123); q = rn(123); T = V(1.0, 1.1, 0.7)
    for i, (x, y, r, h) in enumerate(((-0.14, 0.03, 0.1, 0.1), (0.0, 0.05, 0.11, 0.15), (0.14, 0.04, 0.09, 0.11), (0.05, -0.04, 0.12, 0.05), (-0.1, -0.05, 0.09, 0.04))): m = rock_mesh((x, y, h * 0.3), (r, r * 0.7, h * 0.75), None, i + 3, 6, 24, 0.15, 0.14, floor=-0.012); s.solid(m, "soil", 0.8); mk = upm(0.0, 0.4, 0.9, 11, 7); s.mossbase(m, mk, "moss", 0.9); s.moss(m, "java", 110, 0.028, mk, T); s.moss(m, "star", 50, 0.02, mk, V(1.1, 1.15, 0.7)); ferns(s, m, 2, 0.15, mk, "fern", 0.42, (6, 9), V(1.1, 1.12, 0.75), (5, 75)); sprigs(s, m, 7, 0.07, "ivy", mk, T, 0.95); ferns(s, m, 1, 0.09, mk, "anubias", 0.42, (5, 7))
    for x, y in ((-0.2, -0.05), (0.16, -0.06)): s.rock((x, y, 0.02), (0.045, 0.036, 0.036), "boulder", 0, 0, q.rand() * 90, f=6, tint=V(0.7, 0.78, 0.74))
    return s.done()
def stream():
    """A shallow brook: golden gravel under a thin sheet of water, stones and moss at its banks."""
    s = Piece("S_Stream", 124); q = rn(124); nx, ny = 29, 9; u = np.linspace(-1, 1, nx); v = np.linspace(-1, 1, ny); U, W = np.meshgrid(u, v, indexing="ij"); X = U * 0.27; Y = W * 0.075 * (1 + 0.2 * np.sin(U * 4)) + 0.022 * np.sin(U * 3.2); Z = 0.012 + 0.01 * (fbm(np.stack([U * 4, W * 2, 0 * U], -1), 1, 5) - 0.5) - 0.024 * np.maximum(np.abs(W), np.abs(U) ** 3) ** 6; P = np.stack([X, Y, Z], -1).reshape(-1, 3); T = grid_tris(nx, ny); N = normals(P, T)
    if N[:, 2].mean() < 0: T = T[:, ::-1].copy(); N = -N
    s.solid((P, T, N), "gravel", V(0.74, 0.62, 0.46))
    for i in range(20): b = i / 20 * 2 - 1; sd = 1 if i % 2 else -1; r = 0.015 + 0.018 * q.rand(); y = sd * 0.086 * (1 + 0.2 * math.sin(b * 4)) + 0.022 * math.sin(b * 3.2); m = s.rock((b * 0.26, y, r * 0.3), (r * 1.4, r, r * 0.9), "boulder", 0, 0, q.rand() * 180, f=4, cuts=18, soft=0.1, tint=V(0.8, 0.82, 0.76) * (0.6 + 0.6 * q.rand())); (mossy(s, m, "java", 140, 0.022, 0.35, 0.75, 0.8, 14, V(1.2, 1.18, 0.62)) if i % 3 else None)
    return s.done()

def mosspanel():
    """A piece of living wall: stands at the back of a terrarium, several side by side make a jungle."""
    s = Piece("S_MossPanel", 125); q = rn(125)
    for i, (x, z, r, h) in enumerate(((-0.1, 0.1, 0.13, 0.13), (0.1, 0.12, 0.13, 0.14), (-0.09, 0.3, 0.13, 0.13), (0.11, 0.33, 0.12, 0.13), (0.0, 0.43, 0.15, 0.09))): m = rock_mesh((x, 0.03, z), (r, 0.045, h), None, i + 9, 6, 26, 0.16, 0.14, 2.6, floor=-0.012); s.solid(m, "soil", 0.7); mk = lambda P, N: sstep(0.3, -0.1, N[:, 1]) * sstep(0.22, 0.36, noise(P, 9, 8)); s.mossbase(m, mk, "moss", 0.85); s.moss(m, ("java", "christmas", "java", "peacock", "java")[i], 75, 0.034, mk, V(1.05, 1.12, 0.7), lift=0.3); ferns(s, m, 1, 0.12, lambda P, N: sstep(0.0, -0.6, N[:, 1]), "fern", 0.42, (5, 8), V(1.1, 1.12, 0.75), (10, 70)); sprigs(s, m, 4, 0.06, "ivy", lambda P, N: sstep(0.0, -0.6, N[:, 1]), V(1.0, 1.1, 0.75), 0.95)
    return s.done()

# ================================================================= the moss chart
MOSSES = [("Riccardia", "riccardia", 260, 0.02, 1.0), ("Java", "java", 170, 0.034, 1.0), ("Pellia", "pellia", 190, 0.024, 1.0), ("Spiky", "spiky", 170, 0.036, 1.1), ("Weeping", "weeping", 0, 0.05, 1.1), ("Riccia", "riccia", 210, 0.026, 1.05), ("Flame", "flame", 220, 0.034, 1.1), ("Fissidens", "fissidens", 190, 0.028, 1.0), ("Christmas", "christmas", 150, 0.036, 1.1), ("Star", "star", 260, 0.02, 1.1), ("Peacock", "peacock", 160, 0.036, 1.05), ("MiniChristmas", "minichristmas", 240, 0.022, 1.1)]
def mosscushion(i):
    n, cell, dens, h, t = MOSSES[i]; s = Piece("S_M" + n, 200 + i); k = i % 3
    if k == 0: m = s.rock((0, 0, 0.022), (0.058, 0.046, 0.036), "boulder", 0, 0, i * 40, f=7, cuts=24, tint=0.6)
    elif k == 1: m = s.rock((0, 0, 0.026), (0.052, 0.046, 0.04), "river", 0, 0, i * 40, f=7, cuts=30, soft=0.14, tint=0.7)
    else: L = Limbs().add([(-0.075, 0, 0.0), (-0.02, 0.005, 0.034), (0.04, 0, 0.036), (0.085, -0.005, 0.008)], [0.016, 0.022, 0.021, 0.013], 6, 0.008, i); m = s.wood(L, "bark", 900, tint=0.65)
    mk = upm(-0.15, 0.25, 0.4, 20, i); s.mossbase(m, mk, "moss", 0.7)
    if cell == "weeping": s.moss(m, "java", 90, 0.022, mk, t); drape(s, m, "weeping", 330, h, lambda P, N: sstep(-0.3, 0.2, N[:, 2]), t, 0.6)
    else: s.moss(m, cell, dens, h, mk, t * np.ones(3), lift={"flame": 0.9, "riccia": 0.6}.get(cell, 0.3), lean=0.35 if cell == "flame" else 0.45)
    return s.done()
CUSHIONS = [lambda i=i: mosscushion(i) for i in range(12)]
AQUA = [zenstones, zenupright, zenbranch, zenstump, mossisland, archleft, archright, archbridge, bonsail, bonsais] + WAVE + [clifftall, clifftwin, mossslab, cornerroot, boulders, stones, jungleroot, potshelf, marsh, rootknot, leafbush, hillr, hilll, islel, islem, isles_, skybonsai]
LAND = [slatewl, slatewr, slatebridge, slatepool, roottrunk, rootwall, corkshelves, corkcliff, corkrocks, paleroot, mossbranch, mossbow, fernbank, stream, mosspanel]
ALL = AQUA + LAND + PLANTS + CUSHIONS
