"""Terrarium plants. Sizes in metres, foot at the origin."""
from tflib import *

def spk(a, b, r, nv=4): return tube([a, b], [r, r * 0.08], nv)
def rnd(s): return np.random.RandomState(s)
def blade(m, pts, w, paint, thick=0.0022, up=(0, 0, 1), fold=0.2, prof=None, nu=9, wave=0.0, tag=""):
    """A leaf whose painter gets t (0 foot .. 1 tip) and s (-1 .. 1 across)."""
    P, T, N = leaf(pts, w, thick, up, fold, prof, nu, wave); n = len(P) // 10; t = np.tile(np.repeat(np.linspace(0, 1, n), 5), 2); s = np.tile(np.array([-1, -0.5, 0, 0.5, 1.0]), n * 2); un = np.repeat([0, 1], n * 5); m.add((P, T, N), paint(t, s, un), tag=tag); return P
def ramp(a, b, mid=None, rim=None, under=0.86, kt=1.0):
    A, B = hexc(a), hexc(b)
    def f(t, s, u):
        C = A + (B - A) * (t ** kt)[:, None]
        if mid: C = mix(C, mid, (np.abs(s) < 0.2) * 0.8)
        if rim: C = mix(C, rim, sstep(0.75, 0.98, np.abs(s)))
        return C * np.where(u > 0, under, 1.0)[:, None]
    return f
def arc(o, yaw, ln, el, drop, n=5, side=0.0):
    """Points of a stem that leaves o upwards at angle el and bends over by drop (degrees)."""
    p = V(*o); out = [tuple(p)]; e = el; y = yaw
    for i in range(n - 1): d = V(math.cos(math.radians(e)) * math.sin(math.radians(y)), math.cos(math.radians(e)) * math.cos(math.radians(y)), math.sin(math.radians(e))); p = p + d * ln / (n - 1); out.append(tuple(p)); e -= drop / (n - 1); y += side / (n - 1)
    return out
def rosette(m, rings, seed=1, z=0.0):
    """rings = [(count, length, width, elevation, drop, painter, kw)]"""
    r = rnd(seed); a0 = 0
    for n, L, w, el, dr, pa, kw in rings:
        a0 += 23
        for i in range(n): k = 0.88 + 0.24 * r.rand(); blade(m, arc((0, 0, z), a0 + 360 * i / n + r.rand() * 14 - 7, L * k, el + r.rand() * 10 - 5, dr * (0.85 + 0.3 * r.rand())), w * (0.9 + 0.2 * r.rand()), pa, **kw)
def soil(m, r=0.05, c="#4a3524", h=0.012, seed=1):
    b = Body(); b.ell((0, 0, 0), (r, r, h), 0.01); b.noise = lambda P: (noise(P, 60, seed) - 0.5) * 0.008; m.body(b, lambda P, N, t: mix(full(c, P), "#7a5a3c", sstep(0.4, 0.7, noise(P, 90, 3)) * 0.6), 0.006, 420, 1.2)

def bromeliad():
    m = Model("TBromeliad"); g = dict(prof=[0.8, 0.95, 1, 0.98, 0.85, 0.5, 0.0], fold=0.35, nu=10)
    def bands(a, b, c): return lambda t, s, u: mix(ramp(a, b, rim=c)(t, s, u), c, (np.sin(t * 38) > 0.55) * 0.35)
    rosette(m, [(8, 0.2, 0.017, 34, 58, bands("#2f7a34", "#7ac04a", "#c8e890"), g), (7, 0.17, 0.017, 54, 60, ramp("#4a9a3c", "#a4d850", rim="#d8f0a0"), g), (6, 0.115, 0.016, 62, 40, ramp("#d8243c", "#ff7a3a", rim="#ffb45a"), g), (5, 0.07, 0.013, 76, 20, ramp("#ff3a6a", "#ffc83a"), g)], 3, 0.006)
    for i in range(6): a = i * 1.047; m.add(cone((math.sin(a) * 0.006, math.cos(a) * 0.006, 0.03), (math.sin(a) * 0.012, math.cos(a) * 0.012, 0.078), 0.005, 6), "#8a4ae0" if i % 2 else "#ffe04a")
    return prop(m, "plant")
def heartleaf(m, stem, w, L, yaw, pa, r):
    """A drooping heart on the end of a stem."""
    o = V(*stem); d = V(math.sin(yaw), math.cos(yaw), 0); pts = [tuple(o - d * L * 0.12 + V(0, 0, 0.004)), tuple(o + d * L * 0.3 + V(0, 0, 0.006)), tuple(o + d * L * 0.7 - V(0, 0, 0.008)), tuple(o + d * L - V(0, 0, 0.03 * L / 0.06))]; blade(m, pts, w, pa, 0.0022, prof=[0.3, 0.86, 1, 0.9, 0.68, 0.36, 0.0], fold=0.28, nu=9)
def pothos():
    m = Model("TPothos"); r = rnd(4); soil(m, 0.06)
    def pa(t, s, u): v = noise(np.stack([t * 3, s * 1.3, 0 * t + r.rand() * 9], -1), 1.6, 5); return mix(ramp("#2f8a34", "#5cba3c", mid="#a4dc6a")(t, s, u), "#f6f2a0", sstep(0.5, 0.62, v) * 0.85)
    for k in range(7):
        a = k * 0.898 + r.rand() * 0.4; L = 0.13 + 0.09 * r.rand(); C = spline(arc((0, 0, 0.012), math.degrees(a), L, 62 - 26 * (k % 2), 110 + 30 * r.rand(), 6, 40 * r.rand() - 20), 4); C[:, 2] = np.maximum(C[:, 2], 0.008); m.add(tube(C, [0.0042, 0.0026], 6), "#7aa848")
        for i in range(2, len(C), 3): p = C[i]; yw = a + (0.9 if i % 2 else -0.9) + r.rand() * 0.3; heartleaf(m, p + V(0, 0, 0.006), 0.021 + 0.006 * r.rand(), 0.052 + 0.014 * r.rand(), yw, pa, r)
    return prop(m, "plant")
def fern():
    m = Model("TFern"); r = rnd(6); soil(m, 0.045)
    for i in range(13):
        ring = i % 3; L = (0.24, 0.2, 0.13)[ring] * (0.9 + 0.2 * r.rand()); pts = arc((0, 0, 0.01), i * 137.5, L, (42, 60, 76)[ring], (92, 84, 50)[ring], 6); n = 25; prof = [0.12] + [(1.0 if j % 2 else 0.42) * math.sin(math.pi * min(1, (j / (n - 1)) ** 0.75 * 0.92 + 0.08)) for j in range(1, n - 1)] + [0.0]
        blade(m, pts, 0.034 * L / 0.2, ramp("#1f7a30", "#8ad84a", mid="#3a6a28"), 0.0018, prof=prof, fold=0.12, nu=n + 4)
    for i in range(3): a = i * 2.1; m.add(tube(spline([(0, 0, 0.01), (math.sin(a) * 0.012, math.cos(a) * 0.012, 0.06), (math.sin(a) * 0.02, math.cos(a) * 0.02, 0.085), (math.sin(a) * 0.032, math.cos(a) * 0.032, 0.084), (math.sin(a) * 0.03, math.cos(a) * 0.03, 0.073)], 4), [0.004, 0.0035, 0.0045], 7), "#a8e060")
    return prop(m, "plant")
def snakeplant():
    m = Model("TSnakePlant"); r = rnd(2); soil(m, 0.055)
    def pa(t, s, u): w = np.sin(t * 34 + 1.4 * np.sin(s * 4 + t * 9)); C = mix(ramp("#2c6a44", "#4f9a5a")(t, s, u), "#a8d8a0", sstep(0.35, 0.7, w) * 0.75); return mix(C, "#f2e27a", sstep(0.62, 0.8, np.abs(s)))
    for i in range(10): a = i * 137.5; d = 0.012 + 0.018 * r.rand(); o = (math.sin(a) * d, math.cos(a) * d, 0.004); L = 0.15 + 0.13 * r.rand(); ya = r.rand() * 180; blade(m, arc(o, a * 57.3, L, 84 - 9 * r.rand(), 4, 5, 0), 0.0155, pa, 0.003, up=(math.sin(ya), math.cos(ya), 0.02), prof=[0.62, 0.86, 1, 1, 0.94, 0.7, 0.0], fold=0.24, nu=17)
    return prop(m, "plant")
def aloe():
    m = Model("TAloe"); r = rnd(8); soil(m, 0.05, "#b8925c")
    for n, L, w, el, dr in ((7, 0.15, 0.02, 30, -28), (6, 0.145, 0.019, 52, -16), (4, 0.11, 0.016, 72, -6)):
        for i in range(n):
            a = 360 * i / n + n * 13 + r.rand() * 10; pts = arc((0, 0, 0.008), a, L * (0.9 + 0.2 * r.rand()), el, dr, 5); C = spline(pts, 4); W = np.interp(np.linspace(0, 1, len(C)), [0, 0.25, 0.7, 1], [0.85, 1, 0.55, 0.04]) * w; P, T, N = tube(C, W, 8, 0.42); t = np.concatenate([np.repeat(np.linspace(0, 1, len(C)), 8), [0, 1]]); K = lerp(full("#4f9a6a", P), full("#a4d48a", P), t); s, _ = spots_(P, 60, 3, 0.3); K = mix(K, "#e4f4cc", s * (N[:, 2] > -0.1)); K = mix(K, "#e88a5a", sstep(0.86, 1, t)); m.add((P, T, N), K)
            for j in range(3, len(C) - 2, 2):
                d = C[j + 1] - C[j]; x = np.cross(d, V(0, 0, 1)); x /= np.linalg.norm(x)
                for s_ in (1, -1): m.add(spk(C[j] + x * s_ * W[j] * 0.86, C[j] + x * s_ * (W[j] + 0.006) + d * 0.3, 0.0026), "#f0e8b8")
    for i in range(1): C = spline([(0, 0, 0.03), (0.006, 0.004, 0.12), (0.016, 0.006, 0.2)], 5); m.add(tube(C, [0.004, 0.003], 6), "#9aa85a"); [m.add(cone(C[-1] + V(math.sin(k * 2.4) * 0.006, math.cos(k * 2.4) * 0.006, -k * 0.0062), C[-1] + V(math.sin(k * 2.4) * 0.02, math.cos(k * 2.4) * 0.02, -k * 0.0062 - 0.02), 0.0052, 6), "#ff6a3a" if k > 3 else "#ffa04a") for k in range(12)]
    return prop(m, "plant")
def spots_(P, f, seed, r=0.3): d, _, i = cells(P, f, seed); return sstep(r, r - 0.06, d - (i - 0.5) * 0.16), i
def barrel():
    m = Model("TBarrelCactus"); n = 13; nu, nv = 18, n * 4; P = []; u = np.linspace(0.02, math.pi * 0.94, nu)
    for a in u: 
        for j in range(nv): b = 2 * math.pi * j / nv; rib = 0.86 + 0.14 * abs(math.cos(b * n / 2)) ** 0.6; R = 0.075 * math.sin(a) ** 0.85 * rib; P.append((R * math.cos(b), R * math.sin(b), 0.074 + 0.082 * math.cos(a) - 0.01 * math.exp(-(a / 0.25) ** 2)))
    P = np.array(P); T = grid_tris(nu, nv, True); N = normals(P, T); T = _o(P, T, N); N = normals(P, T); ang = np.arctan2(P[:, 1], P[:, 0]); rb = np.abs(np.cos(ang * n / 2)); m.add((P, T, N), mix(mix(full("#2f7a4a", P), "#7cc05a", sstep(0.35, 1, rb)), "#e8f0b0", sstep(0.14, 0.155, P[:, 2]) * 0.7))
    for j in range(n):
        b = 2 * math.pi * j / n
        for a in np.linspace(0.42, 2.35, 7):
            R = 0.075 * math.sin(a) ** 0.85; o = V(R * math.cos(b), R * math.sin(b), 0.074 + 0.082 * math.cos(a)); nn = V(math.sin(a) * math.cos(b), math.sin(a) * math.sin(b), math.cos(a) * 0.9); t = V(-math.sin(b), math.cos(b), 0)
            for k in (-1, 1): d = nn * 0.7 + t * k * 0.8 + V(0, 0, 0.25); m.add(spk(o * 0.99, o + d / np.linalg.norm(d) * 0.017, 0.0022), "#ffe9b0")
    for k in range(5):
        a = k * 1.257; c = V(math.sin(a) * 0.02, math.cos(a) * 0.02, 0.15)
        for i in range(6): q = i * 1.047; d = V(math.sin(q) * 0.7, math.cos(q) * 0.7, 0.75); blade(m, [tuple(c), tuple(c + d * 0.01), tuple(c + d * 0.017 + V(math.sin(q), math.cos(q), 0) * 0.003)], 0.0052, ramp("#ff4a8a", "#ffc0d8"), 0.0012, nu=5, prof=[0.4, 1, 0.8, 0])
        m.add(sphere(c + V(0, 0, 0.006), 0.0042, 6, 8), "#ffe04a")
    return prop(m, "plant")
def _o(P, T, N):
    c = P.mean(0); f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); return T[:, ::-1].copy() if (f * (P[T].mean(1) - c)).sum() < 0 else T
def pear():
    m = Model("TPricklyPear"); b = Body(); soil(m, 0.05, "#c89a5c"); r = rnd(5); pads = [((0, 0, 0.055), 0.05, 0.062, 0, 0), ((-0.048, 0.004, 0.13), 0.042, 0.05, -32, 14), ((0.046, -0.006, 0.135), 0.044, 0.053, 30, -18), ((0.002, 0.012, 0.15), 0.036, 0.044, 4, 40), ((-0.088, 0.01, 0.19), 0.031, 0.037, -28, 30), ((0.084, -0.016, 0.2), 0.032, 0.038, 24, -30), ((0.034, 0.0, 0.225), 0.029, 0.035, -8, 10)]
    for c, w, h, ry, rz in pads: b.ell(c, (w, 0.0135, h), 0.008, "pad", R=rot(0, ry, rz))
    m.body(b, lambda P, N, t: mix(mix(full("#4f9e5c", P), "#93cc6a", sstep(0.3, 0.7, noise(P, 16, 4)) * 0.6), "#f0e8a8", spots_(P * V(1, 0.4, 1), 46, 2, 0.17)[0] * 0.8), 0.0062, 2600, 1.2)
    for c, w, h, ry, rz in pads:
        R = rot(0, ry, rz)
        for i in range(9):
            a = i * 2.4; q = 0.25 + 0.66 * math.sqrt(i / 9)
            for sy in (1, -1): o, n = b.snap(tuple(V(*c) + R @ V(math.sin(a) * w * q, sy * 0.014, math.cos(a) * h * q))); m.add(spk(o, o + n * 0.012 + V(0, 0, 0.003), 0.0017), "#fff4cc")
    for k, (c, w, h, ry, rz) in enumerate(pads[3:]):
        R = rot(0, ry, rz)
        for dx in (-0.45, 0.1, 0.55): o = V(*c) + R @ V(dx * w, 0, h * math.sqrt(1 - dx * dx) * 0.98); d = R @ V(dx * 0.6, 0, 1); d /= np.linalg.norm(d); m.add(sphere(tuple(o + d * 0.007), (0.0072, 0.0072, 0.0105), 7, 9, rot(0, math.degrees(math.atan2(d[0], d[2])), 0)), "#e0305a")
        if k % 2 == 0: o = V(*c) + R @ V(-0.1 * w, 0, h); [blade(m, [tuple(o), tuple(o + V(math.sin(q) * 0.008, math.cos(q) * 0.008, 0.012)), tuple(o + V(math.sin(q) * 0.019, math.cos(q) * 0.019, 0.017))], 0.0066, ramp("#ffb01e", "#fff07a"), 0.0012, nu=5, prof=[0.4, 1, 0.8, 0]) for q in np.arange(6) * 1.047]
    return prop(m, "plant")
def airplant():
    m = Model("TAirPlant"); b = Body(); b.chain([(-0.07, 0.01, 0.018), (0, 0, 0.026), (0.075, -0.012, 0.018)], [0.016, 0.022, 0.013], 0.01); b.chain([(0.02, 0, 0.03), (0.04, 0.012, 0.055)], [0.011, 0.006], 0.012); b.noise = lambda P: (noise(P * V(0.4, 1, 1), 70, 3) - 0.5) * 0.007; m.body(b, lambda P, N, t: mix(full("#8a6a4c", P), "#5a4230", sstep(0.4, 0.65, noise(P * V(0.3, 1, 1), 90, 3))), 0.0055, 1100, 1.2); r = rnd(3)
    for i in range(24): k = i / 24; a = i * 137.5; L = 0.1 + 0.04 * r.rand(); blade(m, arc((0, 0, 0.044), a, L, 14 + 66 * k, 80 * (1 - k) - 70 * (i % 3 == 0), 6, 60 * r.rand() - 30), 0.0062, ramp("#9ab8a0" if k < 0.7 else "#e88aa8", "#d8e8d0" if k < 0.7 else "#ffc0b0"), 0.0016, prof=[1, 0.9, 0.7, 0.45, 0.2, 0], fold=0.5, nu=11)
    for i in range(3): a = i * 2.09; m.add(tube(spline([(0, 0, 0.09), (math.sin(a) * 0.006, math.cos(a) * 0.006, 0.12), (math.sin(a) * 0.012, math.cos(a) * 0.012, 0.138)], 3), [0.0036, 0.0042, 0.0015], 6), "#7a3ae0")
    return prop(m, "plant")
def monstera():
    m = Model("TMonstera"); r = rnd(9); soil(m, 0.055); n = 21
    for i in range(8):
        a = i * 137.5; L = 0.11 + 0.1 * (i / 8) + 0.02 * r.rand(); st = arc((0, 0, 0.01), a, L, 74 - 24 * (i % 2), 22, 5); m.add(tube(spline(st, 3), [0.0042, 0.003], 6), "#5a9a48"); o = V(*st[-1]); y = math.radians(a); d = V(math.sin(y), math.cos(y), 0); S = 0.07 + 0.03 * r.rand(); pts = [tuple(o - d * S * 0.1), tuple(o + d * S * 0.4 + V(0, 0, 0.004)), tuple(o + d * S * 0.8 - V(0, 0, 0.014)), tuple(o + d * S * 1.12 - V(0, 0, 0.04))]
        prof = [0.42, 0.82] + [(1.0 if j % 3 else 0.42) * (1 - ((j - 4) / 18) ** 2 * 0.95 if j > 4 else 1) for j in range(2, n - 2)] + [0.2, 0.0]; blade(m, pts, S * 0.56, ramp("#1f7a3a", "#3fae46", mid="#a8e078"), 0.0022, prof=prof, fold=0.22, nu=n + 6)
    return prop(m, "plant")
def orchid():
    m = Model("TOrchid"); b = Body(); b.ell((0, 0, 0.016), (0.05, 0.04, 0.02), 0.01); b.noise = lambda P: (noise(P, 55, 3) - 0.5) * 0.014; m.body(b, lambda P, N, t: mix(full("#5c9a3c", P), "#a4d860", sstep(0.4, 0.75, noise(P, 70, 3))), 0.006, 900, 1.2)
    for i in range(6): blade(m, arc((0, 0, 0.026), i * 60 + 12, 0.1, 40, 78, 5), 0.0165, ramp("#2f8044", "#6cba58", mid="#234f30"), 0.0032, prof=[0.7, 0.95, 1, 0.98, 0.8, 0.0], fold=0.3)
    for sd, mir in ((1, 1), (-1, 0.8)):
        C = spline([(0, 0, 0.03), (sd * 0.018, 0.004, 0.13 * mir), (sd * 0.05, 0.016, 0.21 * mir), (sd * 0.1, 0.03, 0.225 * mir), (sd * 0.135, 0.04, 0.195 * mir)], 5); m.add(tube(C, [0.0034, 0.0022], 6), "#6a8a4a")
        for k, i in enumerate((10, 13, 16, 19)):
            c = C[i] + V(0, 0.012, -0.01); s = 0.021 - 0.002 * k; f = rot(-12, 0, -sd * 20); 
            for q, wd, ln in ((90, 0.5, 1.0), (215, 0.5, 0.95), (325, 0.5, 0.95), (15, 0.78, 1.05), (165, 0.78, 1.05)): dd = f @ V(math.cos(math.radians(q)), 0.12, math.sin(math.radians(q))); nn = f @ V(0, 1, 0); blade(m, [tuple(c), tuple(c + dd * s * ln * 0.5 + nn * 0.002), tuple(c + dd * s * ln)], s * wd * 0.62, ramp("#ff7ac0", "#fff0fa" if sd > 0 else "#ffd0ea"), 0.0011, up=tuple(nn), nu=7, prof=[0.35, 0.9, 1, 0.75, 0.0], fold=0.08)
            m.add(sphere(tuple(c + f @ V(0, 0.005, -0.003)), (0.005, 0.0055, 0.0062), 7, 9), "#e0206a"); m.add(sphere(tuple(c + f @ V(0, 0.009, 0.0015)), 0.0028, 6, 8), "#ffd83a")
    return prop(m, "plant")
def moss(name="TMoss", seed=3, R=0.085):
    m = Model(name); b = Body(); r = rnd(seed); b.ell((0, 0, 0.004), (R, R * 0.8, 0.026), 0.02)
    for i in range(9): a = i * 2.4; q = R * 0.72 * math.sqrt((i + 0.5) / 9); w = 0.024 + 0.014 * r.rand(); b.ell((math.sin(a) * q, math.cos(a) * q * 0.8, 0.014), (w, w, w * 0.8), 0.012)
    b.noise = lambda P: (noise(P, 150, 3) - 0.5) * 0.0046; m.body(b, lambda P, N, t: mix(mix(full("#3f8a2c", P), "#86c83c", sstep(0.25, 0.7, noise(P, 34, 5))), "#c8ec6a", sstep(0.55, 0.85, noise(P, 150, 3)) * (N[:, 2] > 0.2)), 0.0052, 3400, 1.0)
    for i in range(13): a = i * 2.4 + 0.5; q = R * 0.75 * math.sqrt(i / 13); p, n = b.snap((math.sin(a) * q, math.cos(a) * q * 0.8, 0.06)); d = V((r.rand() - 0.5) * 0.4, (r.rand() - 0.5) * 0.4, 1) * (0.018 + 0.012 * r.rand()); m.add(tube([p, p + d * 0.6, p + d], [0.0013, 0.0011], 5), "#c87a3a"); m.add(sphere(p + d, (0.0026, 0.0026, 0.0042), 6, 7), "#e8a84a")
    return prop(m, "plant")
def pitcher():
    m = Model("TPitcher"); r = rnd(5); soil(m, 0.05, "#5a4432"); 
    for i in range(6): blade(m, arc((0, 0, 0.01), i * 60 + 20, 0.11, 34, 60, 5), 0.012, ramp("#3f8a3c", "#86c850", mid="#c86a4a"), 0.002)
    for i, (a, H, k) in enumerate(((10, 0.17, 1.0), (125, 0.14, 0.9), (240, 0.12, 0.82), (305, 0.09, 0.66))):
        y = math.radians(a); o = V(math.sin(y) * 0.026, math.cos(y) * 0.026, 0.005); pr = [(0.004, 0), (0.007, 0.15), (0.013, 0.4), (0.0185, 0.66), (0.018, 0.86), (0.0205, 0.97), (0.0255, 1.0), (0.0245, 1.03), (0.0185, 0.98), (0.0155, 0.8), (0.004, 0.62)]; L = xf(lathe([(x * k, z * H) for x, z in pr], 18), tuple(o), rot(-9 * math.cos(y), 9 * math.sin(y), 0)); P = L[0]; t = (P[:, 2] - 0.005) / H; C = lerp(full("#9ad04a", P), full("#e8485a", P), sstep(0.35, 0.95, t)); v = noise(P * V(1, 1, 0.45), 95, 4); C = mix(C, "#a01838", sstep(0.52, 0.62, v) * sstep(0.2, 0.7, t) * 0.8); C = mix(C, "#ffd0a0", sstep(0.965, 0.98, t)); rr = np.linalg.norm(P[:, :2] - (o[:2] + (P[:, 2:3] - 0.005) * V(math.sin(y), math.cos(y))[None] * 0.157), axis=-1); m.add(L, C)
        T_ = o + rot(-9 * math.cos(y), 9 * math.sin(y), 0) @ V(-math.sin(y) * 0.02 * k, -math.cos(y) * 0.02 * k, H); f = V(math.sin(y), math.cos(y), 0); blade(m, [tuple(T_), tuple(T_ + V(0, 0, 0.018 * k)), tuple(T_ + f * 0.018 * k + V(0, 0, 0.032 * k)), tuple(T_ + f * 0.046 * k + V(0, 0, 0.03 * k))], 0.0235 * k, lambda t, s, u: mix(ramp("#e85a5a", "#c8d850")(t, s, u), "#a01838", (np.abs(np.sin(s * 5 + t * 2)) < 0.35) * 0.6), 0.002, prof=[0.3, 0.5, 0.95, 1, 0.8, 0.0], fold=0.2, nu=11)
    return prop(m, "plant")
def flytrap():
    m = Model("TFlytrap"); r = rnd(7); soil(m, 0.05, "#5a4432")
    for i in range(8):
        a = i * 137.5; L = 0.05 + 0.055 * ((i * 5) % 8) / 8; el = 26 + 46 * ((i * 3) % 8) / 8; pts = arc((0, 0, 0.01), a, L, el, 16, 4); blade(m, pts, 0.0105, ramp("#4f9a3a", "#9ad84a"), 0.0022, prof=[0.35, 0.6, 0.95, 0.9, 0.25], nu=8); o = V(*pts[-1]); y = math.radians(a); f = V(math.sin(y), math.cos(y), 0.25); f /= np.linalg.norm(f); x = np.cross(f, V(0, 0, 1)); x /= np.linalg.norm(x); u = np.cross(x, f); S = 0.021 + 0.006 * r.rand()
        for s in (1, -1):
            nu, nv = 9, 6; P = []
            for p in np.linspace(0, math.pi, nu):
                for q in np.linspace(0, 1, nv): w = q * math.radians(66); P.append(o + f * (S * 0.95 - S * 0.95 * math.cos(p)) + (x * s * math.sin(w) * 0.75 + u * (1.02 - math.cos(w)) * 0.55 + x * s * 0.02) * S * math.sin(p) ** 0.75 * 1.25)
            P = np.array(P); T = grid_tris(nu, nv); N = normals(P, T); up = (N @ u).mean() > 0; T = T if up else T[:, ::-1]; N = N if up else -N; Q = P - N * 0.0022; rm = np.tile(np.linspace(0, 1, nv), nu); m.add((np.vstack([P, Q]), np.vstack([T, T[:, ::-1] + len(P)]), np.vstack([N, -N])), np.vstack([mix(full("#ff4a5c", P), "#ffb09a", sstep(0.7, 1, rm)), mix(full("#8ad04a", P), "#c8ec7a", sstep(0.6, 1, rm))]))
            for i2 in range(1, nu - 1): e = P[i2 * nv + nv - 1]; m.add(spk(e, e + u * S * 0.42 + x * s * S * 0.16, 0.0014), "#e4f4a0")
    return prop(m, "plant")
def jade():
    m = Model("TJade"); b = Body(); r = rnd(4); soil(m, 0.05, "#a8845c"); tips = []
    def grow(p, d, L, w, k):
        q = p + d * L; b.chain([tuple(p), tuple(q)], [w, w * 0.78], 0.008)
        if k == 0: tips.append((q, d)); return
        for s in range(2 + (k > 1)): a = s * 2.1 + r.rand() * 1.5 + k; e = V(math.sin(a), math.cos(a), 0.9 + 0.4 * r.rand()); e = d * 0.55 + e / np.linalg.norm(e); grow(q, e / np.linalg.norm(e), L * 0.68, w * 0.7, k - 1)
    grow(V(0, 0, 0.0), V(0.08, 0, 1) / 1.003, 0.052, 0.0145, 2); m.body(b, lambda P, N, t: mix(full("#8a6a4a", P), "#5f4630", sstep(0.4, 0.7, noise(P * V(1, 1, 0.4), 100, 3))), 0.0055, 1400, 1.2)
    for q, d in tips:
        for i in range(9): a = i * 2.4; e = V(math.sin(a), math.cos(a), 0.15 + 0.16 * i); e /= np.linalg.norm(e); c = q + e * (0.013 + 0.004 * r.rand()) + V(0, 0, i * 0.0016); R = np.array(Vector(e).to_track_quat('Y', 'Z').to_matrix()); P, T, N = sphere(tuple(c), (0.0092, 0.0125, 0.0046), 7, 9, R); m.add((P, T, N), mix(mix(full("#4fa05a", P), "#8ed078", sstep(0, 1, N[:, 2])), "#e8604a", sstep(0.006, 0.0115, (P - c) @ e) * 0.85))
    return prop(m, "plant")
def savanna():
    m = Model("TSavannaGrass"); r = rnd(4); soil(m, 0.045, "#b88a50")
    for i in range(46): a = i * 137.5; k = r.rand(); d = 0.004 + 0.022 * r.rand(); y = math.radians(a); pts = arc((math.sin(y) * d, math.cos(y) * d, 0.004), a + 30 * r.rand(), 0.11 + 0.13 * k, 86 - 26 * r.rand(), 20 + 50 * r.rand(), 5); q = hexc("#c8a040") * (0.86 + 0.25 * r.rand()); blade(m, pts, 0.0036, lambda t, s, u: np.clip(q + (hexc("#fbe6a0") - q) * (t ** 1.3)[:, None], 0, 1), 0.0012, prof=[0.9, 1, 0.8, 0.5, 0.0], fold=0.4, nu=8)
    for i in range(5): a = i * 1.3; C = spline(arc((0, 0, 0.01), math.degrees(a), 0.23, 84, 24, 5), 3); m.add(tube(C, [0.0018, 0.0014], 5), "#c8a85a"); e = C[-1]; m.add(sphere(tuple(e), (0.0052, 0.0052, 0.018), 7, 8, rot(-12 * math.cos(a), 12 * math.sin(a), 0)), "#a8703a")
    return prop(m, "plant")
ALL = [bromeliad, pothos, fern, snakeplant, aloe, barrel, pear, airplant, monstera, orchid, moss, pitcher, flytrap, jade, savanna]
