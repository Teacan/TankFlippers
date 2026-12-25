"""Fish and shrimp for the pools of the vivariums. Nose at y = +0.5, tail at -0.5; no skeleton: the game's fish shader bends them."""
from lizards import *

def sheet(rows, th=0.0022, side=(1, 0, 0)):
    """A thin fin from rows of points (base row first, tip row last), with two skins."""
    A = np.array(rows, float); n, k = A.shape[:2]; T0 = grid_tris(n, k); P0 = A.reshape(-1, 3); N0 = normals(P0, T0); s = V(*side); N0 = N0 * np.where((N0 @ s)[:, None] < 0, -1, 1); P = []; T = []; N = []
    for j, sg in enumerate((1, -1)): p = P0 + N0 * th * sg; nn = N0 * sg; f = np.cross(p[T0[:, 1]] - p[T0[:, 0]], p[T0[:, 2]] - p[T0[:, 0]]); t = T0.copy(); bad = (f * nn[T0].sum(1)).sum(-1) < 0; t[bad] = t[bad][:, ::-1]; P.append(p); T.append(t + j * len(p)); N.append(nn)
    return np.vstack(P), np.vstack(T).astype(np.int32), np.vstack(N)
def fan(base, tip, n=6, k=11, bow=0.0):
    """Between two curves [(x, y, z)...]."""
    B = spline(base, k); T = spline(tip, k); i = np.linspace(0, len(B) - 1, k); j = np.linspace(0, len(T) - 1, k); L = lambda C, u: np.stack([np.interp(u, np.arange(len(C)), C[:, a]) for a in range(3)], -1); B, T = L(B, i), L(T, j); return [B + (T - B) * u + V(0, 0, bow) * math.sin(u * math.pi) for u in np.linspace(0, 1, n)]
def rays(base, tip, dark=None, o=(0, 0, 0), f=46, edge=None):
    """Fin painter: rays running out from the point o."""
    o = V(*o)
    def g(P, N): d = P - o; r = np.linalg.norm(d, axis=-1); a = np.arctan2(d[:, 2], -d[:, 1] + 1e-9); C = mix(full(base, P), tip, sstep(0.05, 0.22, r)); C = mix(C, dark or "#1a1a20", sstep(0.45, 0.95, np.sin(a * f)) * 0.22); return edge(P, C) if edge else C
    return g
def fish(name, st, paint, skins, eyep, fins, sup=2.0, vox=0.0058, tris=3000, extra=None, parts=None, size=256):
    b = Body(); loft(b, st, 0.012, "body", ["body"], sup); b.bone("body", None, (0, 0, 0), (0, 0.3, 0))
    if parts: parts(b)
    ex, ey, ez, er = eyep.pop("at"); b.ell((ex * 1.05, ey, ez), (er * 0.98,) * 3, 0.002, "sock", "body", cut=True, sym=True); m = Model(name); m.body(b, paint, vox, tris, 1.2)
    for s in (1, -1): c = (s * ex, ey, ez); m.add(sphere(c, (er * 0.72, er, er), 12, 18), eye(c, (s * 1, 0.12, 0.05), **eyep), "body", tag="eye")
    for tag, rows, pt, *sd in fins:
        sides = (1, -1) if sd and sd[0] else (0,)
        for s in sides: A = np.array(rows) * (V(s, 1, 1) if s else 1); m.add(sheet(A, 0.0021, (s, 0, 0.4) if s else (1, 0, 0)), pt, "body", tag=tag)
    if extra: extra(m, b)
    return critter(m, skins, size)
def gill(P, y0, z0, r=0.05): return sstep(0.006, 0.003, np.abs(np.hypot((P[:, 1] - y0) * 1.0, (P[:, 2] - z0) * 0.8) - r)) * (P[:, 1] < y0)

def chili():
    st = [(-0.34, 0.0, 0.016, 0.036), (-0.24, 0.0, 0.03, 0.055), (-0.05, 0.0, 0.056, 0.106), (0.14, 0.0, 0.066, 0.118), (0.3, 0.0, 0.058, 0.096), (0.42, 0.002, 0.036, 0.056), (0.49, 0.004, 0.012, 0.016)]
    def paint(a, d, st_, g_):
        def g(P, N, t): y, z = P[:, 1], P[:, 2]; C = mix(full(a, P), d, sstep(0.01, 0.1, z) * 0.55); C = mix(C, "#ffd8b8", sstep(-0.05, -0.11, z) * 0.7); C = mix(C, "#ff8a5a", sstep(0.045, 0.03, np.abs(z - 0.028)) * 0.7); C = mix(C, st_, sstep(0.02, 0.013, np.abs(z + 0.002 - 0.012 * np.sin(y * 9)) * lerp(1.0, 1.6, sstep(0.1, -0.3, y))) * sstep(0.24, 0.2, y) * 0.95); C = mix(C, g_, sstep(0.0065, 0.003, np.abs(z - 0.018)) * sstep(0.2, 0.16, y) * 0.6); q, i = scales(P, 30, 3, 0.2); C = C * (0.94 + 0.12 * i)[:, None]; return mix(C, "#8a1a14", gill(P, 0.29, 0.0, 0.075) * 0.5)
        return g
    r = rays("#ff4a30", "#ffb8a0", "#7a1a10"); F = [("tail", fan([(0, -0.325, 0.03), (0, -0.335, 0.0), (0, -0.325, -0.03)], [(0, -0.52, 0.125), (0, -0.41, 0.0), (0, -0.52, -0.125)]), r), ("dorsal", fan([(0, -0.09, 0.09), (0, 0.04, 0.108)], [(0, -0.15, 0.2), (0, -0.02, 0.23)]), r), ("anal", fan([(0, -0.2, -0.062), (0, -0.05, -0.1)], [(0, -0.24, -0.16), (0, -0.12, -0.19)]), r), ("pec", fan([(0.055, 0.2, -0.03), (0.055, 0.2, -0.055)], [(0.12, 0.08, -0.05), (0.09, 0.1, -0.1)], 4, 6), r, True)]
    return fish("ChiliRasbora", st, paint("#f03a22", "#8a1c14", "#10141a", "#5ad8b8"), {"": None}, dict(at=(0.043, 0.375, 0.02, 0.031), iris="#e8d8b0", ring="#1a1010", size=0.56, white="#d8b890"), F)
def splash():
    st = [(-0.32, 0.004, 0.014, 0.028), (-0.18, 0.0, 0.03, 0.047), (0.0, 0.0, 0.05, 0.07), (0.2, 0.0, 0.054, 0.074), (0.34, 0.002, 0.046, 0.06), (0.44, 0.008, 0.028, 0.036), (0.5, 0.016, 0.01, 0.012)]
    def g(P, N, t): y, z = P[:, 1], P[:, 2]; C = mix(full("#c0a878", P), "#7a6a44", sstep(0.0, 0.06, z) * 0.75); C = mix(C, "#f2ecd8", sstep(-0.01, -0.055, z)); q, i = scales(P * V(1, 0.8, 1), 26, 3, 0.24); C = mix(C, "#4a4028", q * 0.32 * (y < 0.3)); C = mix(C, "#e8f4ff", sstep(0.3, 0.7, i) * 0.25 * (np.abs(z) < 0.04)); C = mix(C, "#2a2018", sstep(0.011, 0.007, np.abs(z - 0.012)) * sstep(0.3, 0.36, y) * 0.9); return mix(C, "#ff7a4a", t.is_("body") * gill(P, 0.31, 0.0, 0.05) * 0.4)
    rt = rays("#e8884a", "#ff4a28", "#7a2010"); dsp = lambda P, C: mix(mix(C, "#101014", sstep(0.032, 0.024, np.hypot(P[:, 1] + 0.05, P[:, 2] - 0.15))), "#ffffff", sstep(0.026, 0.02, np.hypot(P[:, 1] + 0.045, P[:, 2] - 0.095)))
    F = [("tail", fan([(0, -0.31, 0.026), (0, -0.32, 0.0), (0, -0.31, -0.022)], [(0, -0.62, 0.115), (0, -0.4, 0.0), (0, -0.52, -0.095)]), rt), ("dorsal", fan([(0, -0.09, 0.055), (0, 0.03, 0.068)], [(0, -0.18, 0.18), (0, -0.05, 0.22)]), rays("#f0b87a", "#ff6a3a", "#7a2010", edge=dsp)), ("anal", fan([(0, -0.2, -0.04), (0, -0.05, -0.066)], [(0, -0.26, -0.12), (0, -0.12, -0.15)]), rt), ("belly", fan([(0.02, 0.06, -0.066), (0.02, 0.12, -0.066)], [(0.05, -0.05, -0.13), (0.06, 0.03, -0.14)], 4, 6), rt, True), ("pec", fan([(0.05, 0.27, -0.03), (0.05, 0.26, -0.05)], [(0.115, 0.13, -0.045), (0.09, 0.14, -0.085)], 4, 6), rays("#f4e4c4", "#ffffff"), True)]
    return fish("SplashTetra", st, g, {"": None}, dict(at=(0.036, 0.392, 0.017, 0.026), iris="#f0d8a0", ring="#1a1410", size=0.56, white="#e8dcc0"), F)
def hatchet():
    st = [(-0.34, 0.075, 0.014, 0.026), (-0.2, 0.066, 0.024, 0.05), (-0.04, 0.03, 0.036, 0.11), (0.12, -0.012, 0.042, 0.172), (0.24, -0.008, 0.045, 0.165), (0.34, 0.032, 0.044, 0.118), (0.44, 0.072, 0.03, 0.06), (0.49, 0.092, 0.011, 0.014)]
    def g(P, N, t):
        y, z = P[:, 1], P[:, 2]; C = mix(full("#e4d8a8", P), "#fff8e0", sstep(0.0, -0.12, z) * 0.5); C = mix(C, "#8a7a4a", sstep(0.08, 0.13, z) * 0.8); u = y * 9.5 + z * 6.5 + (fbm(P, 7, 3) - 0.5) * 3.2; band = sstep(0.05, 0.3, np.sin(u * 3.3)) * sstep(0.34, 0.26, y) * sstep(0.115, 0.09, z); C = mix(C, "#2e2214", band * 0.9); s = sstep(0.009, 0.005, np.abs(z - 0.098 + 0.06 * sstep(0.0, -0.3, y) * 0.3)); C = mix(C, "#ffd84a", s * 0.8); C = mix(C, "#2e2214", sstep(0.007, 0.004, np.abs(z - 0.084)) * 0.6); return mix(C, "#2e2214", sstep(0.012, 0.007, np.abs(y - 0.4 + (z - 0.05) * 0.2)) * (np.abs(z - 0.06) > 0.03) * 0.7)
    cl = rays("#e8e0c0", "#fffaf0", "#8a7a50"); F = [("tail", fan([(0, -0.33, 0.096), (0, -0.34, 0.075), (0, -0.33, 0.055)], [(0, -0.52, 0.17), (0, -0.43, 0.075), (0, -0.52, -0.02)]), cl), ("dorsal", fan([(0, -0.16, 0.108), (0, -0.07, 0.125)], [(0, -0.24, 0.185), (0, -0.15, 0.205)]), cl), ("anal", fan([(0, -0.3, 0.04), (0, -0.17, 0.0), (0, 0.0, -0.1)], [(0, -0.34, -0.02), (0, -0.23, -0.085), (0, -0.07, -0.17)]), cl), ("wing", fan([(0.04, 0.27, 0.045), (0.04, 0.25, 0.01)], [(0.2, 0.0, 0.17), (0.17, -0.06, 0.05)], 5, 8, 0.02), rays("#f4ecc8", "#ffffff", "#6a5a34", (0.04, 0.27, 0.03)), True)]
    return fish("MarbledHatchetfish", st, g, {"": None}, dict(at=(0.0365, 0.375, 0.072, 0.033), iris="#f4e8c0", ring="#181410", size=0.56, white="#d8d0a8"), F, 2.15)
def halfbeak():
    st = [(-0.4, 0.0, 0.01, 0.022), (-0.28, 0.0, 0.024, 0.038), (-0.1, 0.0, 0.038, 0.056), (0.1, 0.0, 0.043, 0.06), (0.22, 0.002, 0.038, 0.05), (0.3, 0.006, 0.026, 0.034), (0.345, 0.01, 0.01, 0.014)]
    def jaw(b): b.chain([(0, 0.27, -0.016), (0, 0.38, -0.012), (0, 0.5, -0.004)], [0.019, 0.0105, 0.0045], 0.012, "beak", "body")
    def paint(sil, ol, red):
        def g(P, N, t): y, z = P[:, 1], P[:, 2]; C = mix(full(sil, P), ol, sstep(0.005, 0.045, z) * 0.85); C = mix(C, "#ffffff", sstep(-0.01, -0.045, z) * 0.6); C = mix(C, "#4ac8d8", sstep(0.008, 0.004, np.abs(z - 0.012)) * (y < 0.24) * 0.7); q, i = scales(P * V(1, 0.7, 1), 30, 3, 0.2); C = C * (0.95 + 0.1 * i)[:, None]; C = mix(C, red, t.is_("beak") * sstep(0.31, 0.36, y) * 0.95); return mix(C, "#2a2a24", t.is_("beak") * sstep(0.47, 0.49, y) * 0.8)
        return g
    r = rays("#ffd06a", "#ff5a34", "#8a3014", edge=lambda P, C: mix(C, "#1a1a20", sstep(0.006, 0.0, np.abs(np.abs(P[:, 2]) - 0.07)) * 0.4)); F = [("tail", fan([(0, -0.39, 0.02), (0, -0.4, 0.0), (0, -0.39, -0.02)], [(0, -0.49, 0.07), (0, -0.53, 0.0), (0, -0.49, -0.07)]), r), ("dorsal", fan([(0, -0.31, 0.034), (0, -0.16, 0.05)], [(0, -0.36, 0.1), (0, -0.23, 0.12)]), r), ("anal", fan([(0, -0.31, -0.034), (0, -0.17, -0.05)], [(0, -0.36, -0.09), (0, -0.23, -0.11)]), r), ("pec", fan([(0.036, 0.17, 0.0), (0.036, 0.165, -0.018)], [(0.1, 0.06, 0.03), (0.09, 0.05, -0.02)], 4, 6), rays("#e8f0e0", "#ffffff"), True)]
    return fish("Halfbeak", st, paint("#c8d8d0", "#6a7a4a", "#ff4a2a"), {"": None}, dict(at=(0.0275, 0.262, 0.014, 0.0245), iris="#d8e8f0", ring="#14181a", size=0.55, white="#b8ccd0"), F, vox=0.005, parts=jaw)
def mono():
    st = [(-0.32, 0.0, 0.013, 0.036), (-0.22, 0.0, 0.026, 0.09), (-0.05, 0.0, 0.05, 0.2), (0.12, 0.0, 0.06, 0.238), (0.27, -0.002, 0.058, 0.19), (0.39, -0.012, 0.042, 0.105), (0.46, -0.018, 0.026, 0.05), (0.496, -0.02, 0.01, 0.014)]
    def g(P, N, t): y, z = P[:, 1], P[:, 2]; C = mix(full("#d4dee4", P), "#a8b8c0", sstep(0.05, 0.2, z) * 0.7); C = mix(C, "#ffffff", sstep(0.35, 0.7, fbm(P, 6, 4)) * 0.4); q, i = scales(P, 32, 3, 0.18); C = C * (0.94 + 0.12 * i)[:, None]; C = mix(C, "#1a1c22", sstep(0.024, 0.016, np.abs(y - 0.385 - z * 0.1 + z * z * 1.2)) * 0.95); C = mix(C, "#1a1c22", sstep(0.02, 0.012, np.abs(y - 0.225 - z * 0.12 + z * z * 0.8)) * 0.9); return mix(C, "#f8e27a", sstep(-0.2, -0.3, y) * 0.7)
    ye = rays("#ffd22a", "#ffe98a", "#a87a10", edge=lambda P, C: mix(C, "#1a1c22", sstep(0.26, 0.33, np.abs(P[:, 2])) * 0.75)); F = [("tail", fan([(0, -0.31, 0.034), (0, -0.32, 0.0), (0, -0.31, -0.034)], [(0, -0.5, 0.12), (0, -0.45, 0.0), (0, -0.5, -0.12)]), rays("#ffd22a", "#ffe98a", "#a87a10")), ("dorsal", fan([(0, -0.24, 0.075), (0, -0.05, 0.19), (0, 0.13, 0.232)], [(0, -0.29, 0.13), (0, -0.2, 0.31), (0, -0.04, 0.385)]), ye), ("anal", fan([(0, -0.24, -0.075), (0, -0.05, -0.19), (0, 0.13, -0.232)], [(0, -0.29, -0.13), (0, -0.2, -0.31), (0, -0.04, -0.385)]), ye), ("pec", fan([(0.055, 0.19, -0.03), (0.055, 0.18, -0.07)], [(0.12, 0.05, -0.04), (0.1, 0.06, -0.11)], 4, 6), rays("#ffe27a", "#fff6d0"), True)]
    return fish("SilverMono", st, g, {"": None}, dict(at=(0.0475, 0.382, 0.018, 0.04), iris="#e8eef2", ring="#101014", size=0.55, white="#aab4bc"), F, 2.15, vox=0.0066)
def shrimp():
    """A dwarf shrimp: hunchbacked, feelers longer than itself, always picking at something."""
    b = Body(); b.bone("body", None, (0, 0, 0), (0, 0.3, 0)); b.curve([(0, 0.24, 0.02), (0, 0.12, 0.05), (0, 0.0, 0.052), (0, -0.12, 0.022), (0, -0.24, -0.035), (0, -0.32, -0.08)], [0.03, 0.062, 0.066, 0.056, 0.042, 0.028], 6, k=0.01, tag="body", bones="body"); b.chain([(0, 0.2, 0.052), (0, 0.33, 0.056)], [0.014, 0.0035], 0.012, "nose", "body")
    def seg(P): s = np.sin((P[..., 1] - P[..., 2] * 0.5) * 95); return 0.0045 * sstep(0.3, 0.95, s) * sstep(0.03, -0.02, P[..., 1])
    b.noise = seg; m = Model("CherryShrimp")
    def paint(a, d, li):
        def g(P, N, t): C = mix(full(a, P), d, sstep(0.4, 0.7, fbm(P, 12, 4)) * 0.6); C = mix(C, li, sstep(0.0085, 0.004, np.abs(P[:, 0])) * sstep(0.2, 0.6, N[:, 2]) * 0.7); s = np.sin((P[:, 1] - P[:, 2] * 0.5) * 95); C = mix(C, d, sstep(0.75, 0.98, s) * sstep(0.03, -0.02, P[:, 1]) * 0.7); q, i = spots(P, 40, 6, 0.24); C = mix(C, li, q * (i > 0.6) * 0.8); return mix(C, li, belly(N) * 0.4)
        return g
    m.body(b, paint("#e8301c", "#a01410", "#ffb49a"), 0.0056, 2200, 1.2); L = "#f0563c"
    for s in (1, -1):
        c = (s * 0.036, 0.235, 0.052); m.add(tube([(s * 0.018, 0.225, 0.048), c], [0.011, 0.012], 7), "#c02a1a", "body", tag="limb"); m.add(sphere(c, 0.0185, 9, 12), eye(c, (s * 1, 0.6, 0.2), iris="#141418", ring="#0c0c10", size=0.9), "body", tag="eye")
        for j, (dx, dz, ln) in enumerate(((0.12, 0.05, 0.4), (0.22, 0.0, 0.34), (0.03, 0.09, 0.2))): m.add(tube(spline([(s * 0.012, 0.25, 0.034), (s * dx * 0.4, 0.25 + ln * 0.42, 0.034 + dz), (s * dx, 0.25 + ln, 0.02 + dz * 0.6)], 5), [0.0042, 0.0028, 0.0012], 5), L, "body", tag="limb")
        for j in range(5): y = 0.19 - j * 0.045; m.add(tube(spline([(s * 0.03, y, 0.012), (s * 0.075, y + 0.018, -0.02), (s * (0.085 + 0.006 * j), y + 0.022 - j * 0.01, -0.085)], 4), [0.0072, 0.0058, 0.0024], 5), L, "body", tag="limb")
        for j in range(4): y = -0.06 - j * 0.052; z = 0.0 - j * 0.026; m.add(sheet(fan([(s * 0.022, y + 0.018, z - 0.012), (s * 0.026, y - 0.014, z - 0.016)], [(s * 0.034, y - 0.004, z - 0.075), (s * 0.036, y - 0.036, z - 0.066)], 3, 4), 0.002, (s, 0, 0)), L, "body", tag="limb")
    for a, ln in ((0, 0.12), (24, 0.13), (-24, 0.13), (48, 0.12), (-48, 0.12)): an = math.radians(a); d = V(math.sin(an), -math.cos(an) * 0.86, -math.cos(an) * 0.4); m.add(leaf([(0, -0.31, -0.076), tuple(V(0, -0.31, -0.076) + d * ln * 0.55), tuple(V(0, -0.31, -0.076) + d * ln)], 0.026, 0.003, (0, 0.3, 1), 0.05), "#d8402a", "body", tag="fan")
    return critter(m, {"": None, "blue": {"body": paint("#2a5ae8", "#14308a", "#a8d0ff"), "limb": "#4a80f0", "fan": "#3a6ae0"}}, 256)
ALL = [chili, splash, hatchet, halfbeak, mono, shrimp]
