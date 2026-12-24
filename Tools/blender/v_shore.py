"""Shore animals with four legs (or fins, or none): newt, fire-bellied toad, mudskipper, water dragon, basilisk, three pond turtles, mourning gecko,
emerald tree boa, dwarf caiman and the thing from the loch."""
from lizards import *
from tflib import _h
import c_more, c_crawl

def blade(b, y0, y1, z, up, dn, th, tag, bones, k=0.012, prof=(0.0, 0.8, 1.0, 0.95, 0.6, 0.0), wave=0.0):
    """A thin upright fin along the body from y0 (back) to y1: `up` / `dn` = how far it stands above / below the centre line z(y)."""
    zf = z if callable(z) else (lambda y: np.full(np.shape(y), float(z))); pr = np.array(prof); X = np.linspace(y0, y1, len(pr))
    def fn(P):
        y = P[..., 1]; h = np.interp(y, X, pr) * (1 + wave * np.sin(y * 190)); c = zf(np.clip(y, y0, y1)) + (up - dn) * 0.5 * h; hh = np.maximum((up + dn) * 0.5 * h, 1e-4); o = np.maximum(np.maximum(y0 - y, y - y1), 0); q = np.maximum(np.abs(P[..., 2] - c) - hh, 0); t = th * (1 - 0.6 * np.clip(np.abs(P[..., 2] - c) / hh, 0, 1)); return np.sqrt(P[..., 0] ** 2 + q * q + o * o) - t
    zs = zf(np.linspace(y0, y1, 9)); b.fn(fn, (-th, y0, zs.min() - dn), (th, y1, zs.max() + up), k, tag, bones)

# ---------------------------------------------------------------- newt
def newt():
    b = Body(); F5 = [(0.03, -0.006), (0.036, 0.014), (0.024, 0.034), (0.004, 0.038)]; H5 = [(0.032, -0.018), (0.04, 0.004), (0.034, 0.028), (0.012, 0.04), (-0.01, 0.034)]
    f = dict(hip=(0.038, 0.115, 0.045), knee=(0.1, 0.1, 0.056), ankle=(0.112, 0.145, 0.016), r=(0.0235, 0.0175, 0.014), toes=F5, tr=0.0068); h = dict(hip=(0.038, -0.105, 0.044), knee=(0.105, -0.08, 0.058), ankle=(0.114, -0.135, 0.016), r=(0.027, 0.019, 0.015), toes=H5, tr=0.0068)
    lizard(b, [(-0.17, 0.046, 0.034, 0.034), (-0.08, 0.05, 0.05, 0.042), (0.03, 0.052, 0.054, 0.045), (0.12, 0.052, 0.045, 0.04), (0.18, 0.054, 0.04, 0.036)], [(0.17, 0.056, 0.044, 0.037), (0.225, 0.06, 0.06, 0.04), (0.27, 0.058, 0.058, 0.036), (0.315, 0.051, 0.043, 0.028), (0.344, 0.046, 0.026, 0.019), (0.356, 0.044, 0.012, 0.01)],
           [(-0.6, 0.034, 0.003, 0.004), (-0.48, 0.038, 0.006, 0.014), (-0.34, 0.042, 0.012, 0.024), (-0.22, 0.046, 0.02, 0.031), (-0.16, 0.046, 0.032, 0.034)], f, h, 7)
    blade(b, -0.61, -0.17, lambda y: np.interp(y, [-0.6, -0.16], [0.036, 0.047]), 0.05, 0.04, 0.0065, "fin", ["tail%d" % i for i in range(1, 8)], 0.012, (0.0, 0.55, 0.85, 1.0, 0.95, 0.75, 0.4, 0.0)); b.chain([(0, -0.15, 0.077), (0, -0.08, 0.09), (0, 0.0, 0.0955), (0, 0.09, 0.09), (0, 0.15, 0.079)], [0.003, 0.0055, 0.0065, 0.0055, 0.003], 0.02, "ridge", ["hips", "chest"])
    b.ell((0.041, 0.272, 0.083), (0.0165, 0.018, 0.015), 0.012, "brow", "head", sym=True); b.ell((0.047, 0.278, 0.083), (0.0145, 0.0155, 0.0145), 0.003, "sock", "head", cut=True, sym=True); m = Model("FireBellyNewt")
    def paint(top, mid, red, blk):
        def g(P, N, t):
            C = mix(full(top, P), mid, sstep(0.4, 0.75, fbm(P, 11, 4)) * 0.7); d, _, i = cells(P, 90, 5, 0.85); C = C * (0.86 + 0.26 * i * sstep(0.7, 0.2, d))[:, None]; n = (fbm(P, 14, 8) - 0.5) * 0.5; low = sstep(-0.05, -0.32, N[:, 2] + n) * sstep(0.062, 0.045, P[:, 2] + n * 0.05); s, k = spots(P, 21, 6, 0.38); s2, _ = spots(P, 40, 2, 0.3)
            r = mix(full(red, P), blk, np.maximum(s * (k > 0.35), s2 * 0.7 * (k > 0.6))); bk = sstep(-0.13, -0.26, P[:, 1]); C = mix(C, red, s2 * (k > 0.3) * sstep(0.35, 0.0, np.abs(N[:, 2])) * 0.55 * (1 - low)); C = C + (r - C) * (low * (1 - bk))[:, None]; C = mix(C, red, bk * sstep(0.022, 0.012, P[:, 2] + n * 0.02) * 0.9); C = mix(C, red, t.is_("ffoot", "hfoot") * belly(N) * 0.8); return mix(C, blk, mouth(P, [(0.24, 0.05), (0.28, 0.0435), (0.32, 0.0405), (0.356, 0.042)], 0.0032))
        return g
    m.body(b, paint("#2a1f1c", "#4a3830", "#f0421c", "#1a1010"), 0.0072, 6400, 1.3); eyes(m, (0.0445, 0.278, 0.0825), 0.0148, (1, 0.45, 0.2), "#e0a02a", ring="#140e0c", size=0.8, pupil="#050506")
    return critter(m, {"": None, "golden": {"body": paint("#d89a3a", "#f4cc74", "#ff6a1e", "#8a4a14")}})

# ---------------------------------------------------------------- toad
def toad():
    def paint(gr, li, blk, bel, spot):
        def mk(b):
            def g(P, N, t):
                C = mix(full(gr, P), li, sstep(0.35, 0.7, fbm(P, 9, 6)) * 0.55); s, i = spots(P, 11.5, 9, 0.4, 0.05); s2, k = spots(P, 21, 4, 0.33); up = sstep(-0.25, 0.05, N[:, 2]); C = mix(C, blk, np.maximum(s * (i > 0.2), s2 * (k > 0.45)) * up); q, w = spots(P, 34, 13, 0.27); C = mix(C, li, q * (w > 0.4) * up * (1 - s) * 0.6)
                bw = belly(N, -0.2, -0.5); s3, j = spots(P, 13, 15, 0.42, 0.05); r = mix(full(bel, P), spot, s3 * (j > 0.25)); C = C + (r - C) * bw[:, None]; C = mix(C, bel, t.is_("ffoot", "hfoot") * belly(N, 0.35, 0.0) * 0.9); return mix(C, blk, smile(P))
            return g
        return mk
    smile = lambda P: c_more.smile(P, 0.106); a = paint("#5fae32", "#a4d85a", "#15180f", "#f2381c", "#1a1010")
    def warts(m, b):
        rng = np.random.default_rng(3); n = 0; seen = []
        for _ in range(110):
            if n >= 30: break
            x, y = rng.uniform(0.01, 0.15), rng.uniform(-0.25, 0.14); o, nn = b.snap((x, y, 0.3)); 
            if nn[2] < 0.1 or any(np.linalg.norm(o - e) < 0.031 for e in seen): continue
            seen.append(o)
            r = rng.uniform(0.0065, 0.0125); n += 1
            for s in (1, -1): p = o * V(s, 1, 1) - nn * V(s, 1, 1) * r * 0.35; m.add(sphere(p, (r, r, r * 0.8), 6, 8), warts.paint(b), ["hips", "chest"] if y < 0.09 else "head", tag="wart")
    warts.paint = lambda b: (lambda P, N, f=None: np.tile(hexc("#7cc044"), (len(P), 1)) * (0.8 + 0.3 * np.clip(N[:, 2], 0, 1))[:, None])
    q = {"iris": "#e8b04a", "ring": "#1a140c", "size": 0.86, "pupil": "#0a0806", "lid": "#5fae32"}
    def skins(b): return {"": None, "yellow": {"body": paint("#8a7a5c", "#b4a480", "#4a4030", "#ffc21e", "#2a3040")(b), "wart": "#a89a78", "lid": "#8a7a5c"}, "azure": {"body": paint("#2f9ab8", "#8ae0e0", "#0c1c2c", "#ff6a2a", "#1a1420")(b), "wart": "#5cc4d0", "lid": "#2f9ab8"}}
    return c_more.frog("FireBelliedToad", 0.98, 0.9, a, skins, q, extra=warts, eyer=0.041, eo=(0.092, 0.185, 0.188), look=(0.8, 0.5, 0.35), legs=0.98, slim=1.0, mouthz=0.1)

# ---------------------------------------------------------------- mudskipper
def mudskipper():
    b = Body(); b.bone("hips", None, (0, -0.02, 0.085), (0, -0.16, 0.075)); b.bone("chest", "hips", (0, -0.02, 0.085), (0, 0.17, 0.1)); b.bone("head", "chest", (0, 0.19, 0.1), (0, 0.42, 0.11)); Y = [-0.16, -0.25, -0.33, -0.4]; par = "hips"
    for i in range(3): b.bone("tail%d" % (i + 1), par, (0, Y[i], 0.072), (0, Y[i + 1], 0.07)); par = "tail%d" % (i + 1)
    T = ["tail1", "tail2", "tail3"]; loft(b, [(-0.4, 0.07, 0.008, 0.022), (-0.3, 0.072, 0.022, 0.034), (-0.16, 0.078, 0.042, 0.048), (0.0, 0.086, 0.058, 0.06), (0.13, 0.096, 0.07, 0.07), (0.24, 0.104, 0.082, 0.078), (0.33, 0.104, 0.084, 0.074), (0.39, 0.094, 0.07, 0.056), (0.42, 0.086, 0.042, 0.032), (0.432, 0.084, 0.02, 0.014)], 0.02, "body", ["hips", "chest", "head"] + T, 2.15)
    b.ell((0.05, 0.315, 0.095), (0.05, 0.075, 0.05), 0.03, "cheek", "head", sym=True); b.ell((0.032, 0.325, 0.186), (0.027, 0.03, 0.026), 0.018, "brow", "head", sym=True); b.ell((0.0415, 0.332, 0.196), (0.0235, 0.0245, 0.0235), 0.003, "sock", "head", cut=True, sym=True); b.ell((0, 0.425, 0.07), (0.034, 0.012, 0.008), 0.012, "lip", "head")
    # the arms: muscular fins it walks on
    b.bone("fleg*_1", "chest", (0.066, 0.14, 0.075), (0.115, 0.165, 0.055), True); b.bone("fleg*_2", "fleg*_1", (0.115, 0.165, 0.055), (0.135, 0.12, 0.02), True); b.bone("fleg*_3", "fleg*_2", (0.135, 0.12, 0.02), (0.17, 0.05, 0.006), True); b.chain([(0.06, 0.14, 0.078), (0.115, 0.165, 0.055)], [0.032, 0.024], 0.02, "arm", "fleg*_1", sym=True); b.chain([(0.115, 0.165, 0.055), (0.135, 0.12, 0.022)], [0.024, 0.02], 0.01, "arm", "fleg*_2", sym=True)
    m = Model("Mudskipper")
    def paint(a, d, li, dot, fin):
        def g(P, N, t):
            y = P[:, 1]; C = mix(full(a, P), d, sstep(0.45, 0.75, fbm(P, 8, 5)) * 0.7); C = mix(C, d, sstep(0.35, 0.75, np.sin((y + P[:, 2] * 0.9) * 42)) * 0.45 * sstep(0.25, 0.1, y)); C = mix(C, li, belly(N, -0.05, -0.6)); s, i = spots(P, 33, 6, 0.24); C = mix(C, dot, s * (i > 0.35) * sstep(-0.6, -0.2, N[:, 2])); s2, j = spots(P, 52, 4, 0.2); C = mix(C, dot, s2 * (j > 0.55) * t.is_("cheek", "brow", "body") * (y > 0.12) * 0.9)
            return mix(C, "#3a2a1c", mouth(P, [(0.3, 0.075), (0.36, 0.077), (0.4, 0.078), (0.44, 0.078)], 0.0045) * (P[:, 1] > 0.31))
        return g
    m.body(b, paint("#8f8260", "#4f4a38", "#e8dcc0", "#4ac8f0", "#3a6a9a"), 0.0082, 6000, 1.3)
    ek = dict(iris="#e8b83a", ring="#2a2014", size=0.8, slit=0.0, pupil="#0a0806"); 
    for s, S in ((1, "L"), (-1, "R")):
        c = (s * 0.0395, 0.332, 0.196); m.bones.append(("eye" + S, "head", V(s * 0.034, 0.325, 0.178), V(s * 0.039, 0.332, 0.21))); m.add(sphere(c, 0.0236, 14, 20), eye(c, (s * 1, 0.6, 0.25), **ek), "eye" + S, tag="eye")
    def finc(base, tip):
        def f(P, N): r = np.arctan2(P[:, 2] - 0.05, P[:, 1] + 0.1); q = sstep(0.25, 0.8, np.sin(P[:, 1] * 260 + P[:, 2] * 70)); s, i = spots(P, 38, 8, 0.28); C = mix(full(base, P), "#1c2a3a", q * 0.35); C = mix(C, tip, s * (i > 0.2)); return C
        return f
    def sail(y0, y1, z0, h, bone, tag, lean=0.05, n=10, prof=None):
        U = np.linspace(0, 1, n); pr = np.interp(U, np.linspace(0, 1, len(prof)), prof); base = np.stack([0 * U, lerp(y1, y0, U), z0 + 0 * U], -1); rows = []
        for k in np.linspace(0, 1, 6): rows.append(base + np.stack([0 * U, -lean * k * np.ones(n), pr * h * k * (1 + 0.06 * np.sin(U * 40) * (k > 0.9))], -1))
        A = np.stack(rows, 1); nv = 6; T0 = grid_tris(n, nv); P = []; Tt = []; Nn = []
        for j, sg in enumerate((1, -1)): p = A.reshape(-1, 3) + V(sg * 0.0022, 0, 0); nn = np.tile(V(sg, 0, 0), (len(p), 1)); P.append(p); Tt.append(_o(p, T0, nn) + j * len(p)); Nn.append(nn)
        m.add((np.vstack(P), np.vstack(Tt), np.vstack(Nn)), finc("#4a5a7a", "#5ad4ff"), bone, tag="fin")
    m.bones.append(("dorsal1", "chest", V(0, 0.09, 0.145), V(0, 0.05, 0.24))); m.bones.append(("dorsal2", "hips", V(0, -0.05, 0.12), V(0, -0.1, 0.18)))
    sail(-0.005, 0.115, 0.138, 0.125, "dorsal1", "fin", 0.045, 9, (0.55, 1.0, 0.95, 0.8, 0.55, 0.2)); sail(-0.27, -0.045, 0.1, 0.075, "dorsal2", "fin", 0.03, 12, (0.6, 0.95, 1.0, 0.95, 0.85, 0.5))
    # tail fan
    U = np.linspace(-1, 1, 11); A = np.stack([np.stack([0 * U, -0.385 - k * 0.125 * np.sqrt(np.maximum(1 - (U * 0.86) ** 2, 0)), 0.072 + U * lerp(0.02, 0.066, k)], -1) for k in np.linspace(0, 1, 6)], 0); T0 = grid_tris(6, 11)
    for sg in (1, -1): p = A.reshape(-1, 3) + V(sg * 0.0022, 0, 0); nn = np.tile(V(sg, 0, 0), (len(p), 1)); m.add((p, _o(p, T0, nn), nn), finc("#4a5a7a", "#5ad4ff"), "tail3", tag="fin")
    # pectoral fans lie on the mud
    for s, S in ((1, "L"), (-1, "R")):
        a = np.radians(np.linspace(-95, 25, 9)); rows = [np.stack([s * (0.13 + np.cos(a) * r), 0.12 + np.sin(a) * r, 0.02 - r * 0.13 + 0 * a], -1) for r in np.linspace(0.0, 0.095, 5)]; A = np.stack(rows, 0); T0 = grid_tris(5, 9)
        for sg in (1, -1): p = A.reshape(-1, 3) + V(0, 0, sg * 0.0022); nn = np.tile(V(0, 0, sg), (len(p), 1)); m.add((p, _o(p, T0, nn), nn), finc("#8a7a58", "#4ac8f0"), "fleg%s_3" % S, tag="pec")
    return critter(m, {"": None, "gold": {"body": paint("#e0b04a", "#a8742a", "#fff0cc", "#ff6a3a", "#c85a2a"), "fin": finc("#d8742a", "#ffe06a"), "pec": finc("#e0b04a", "#ff6a3a")}})
def _o(P, T, N):
    f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); bad = (f * N[T].sum(1)).sum(-1) < 0; T = T.copy(); T[bad] = T[bad][:, ::-1]; return T

# ---------------------------------------------------------------- lizards that love water
def spines(m, b, ys, z0, hh, col, bones, r=0.3, lean=-0.4, nv=5, thin=0.7):
    for y in ys:
        o, _ = b.snap((0, y, z0(y))); h = hh(y); bn = [n for lim, n in bones if y > lim][0]; m.add(xf(cone((0, 0, 0), (0, lean, 1), r, nv), (0, y, o[2] - h * 0.12), None, (h * thin, h, h)), col, bn, tag="crest")

def waterdragon():
    b = Body(); F5 = [(0.036, -0.02), (0.048, 0.004), (0.046, 0.03), (0.026, 0.046), (0.0, 0.04)]; H5 = [(0.042, -0.03), (0.058, 0.0), (0.066, 0.036), (0.044, 0.066), (0.006, 0.05)]
    f = dict(hip=(0.042, 0.085, 0.1), knee=(0.118, 0.055, 0.106), ankle=(0.128, 0.12, 0.022), r=(0.032, 0.022, 0.016), toes=F5, tr=0.007); h = dict(hip=(0.042, -0.12, 0.095), knee=(0.142, -0.06, 0.122), ankle=(0.146, -0.15, 0.024), r=(0.046, 0.027, 0.018), toes=H5, tr=0.0074)
    lizard(b, [(-0.18, 0.09, 0.032, 0.04), (-0.1, 0.1, 0.044, 0.06), (-0.01, 0.108, 0.05, 0.068), (0.08, 0.116, 0.045, 0.06), (0.15, 0.14, 0.036, 0.048)],
           [(0.15, 0.152, 0.04, 0.05), (0.195, 0.17, 0.058, 0.06), (0.24, 0.17, 0.054, 0.056), (0.29, 0.16, 0.04, 0.044), (0.335, 0.149, 0.027, 0.032), (0.352, 0.147, 0.012, 0.014)],
           [(-0.92, 0.012, 0.003, 0.004), (-0.7, 0.024, 0.008, 0.012), (-0.48, 0.046, 0.014, 0.022), (-0.3, 0.072, 0.021, 0.031), (-0.16, 0.088, 0.032, 0.04)], f, h, 7)
    b.ell((0.046, 0.198, 0.15), (0.02, 0.03, 0.03), 0.012, "jowl", "head", sym=True); b.ell((0.047, 0.254, 0.184), (0.0165, 0.018, 0.017), 0.003, "sock", "head", cut=True, sym=True); b.ell((0, 0.2, 0.104), (0.02, 0.05, 0.03), 0.02, "throat", ["head", "neck"]); m = Model("WaterDragon")
    def paint(gr, li, tq, dk, th):
        def g(P, N, t):
            y, z = P[:, 1], P[:, 2]; C = mix(full(gr, P), li, sstep(0.3, 0.7, fbm(P, 7, 6)) * 0.5 + sstep(0.2, -0.5, N[:, 2]) * 0.45); bar = sstep(0.75, 0.95, np.sin((y * 0.9 + z * 0.7) * 58)) * t.is_("body") * sstep(0.17, 0.05, z); C = mix(C, tq, bar * 0.85); C = mix(C, dk, sstep(-0.1, 0.25, np.sin(y * 36)) * t.is_("tail") * sstep(-0.24, -0.34, y) * 0.85)
            q, i = scales(P, 52, 2, 0.16); C = C * (0.94 + 0.12 * i)[:, None]; C = mix(C, dk, q * 0.22); s, k = spots(P, 30, 6, 0.33); C = mix(C, tq, t.is_("jowl") * s * 0.8 + t.is_("jowl") * 0.25); C = mix(C, th, t.is_("throat") * 0.75); C = mix(C, "#e8f4b0", sstep(0.004, 0.0022, np.abs(z - 0.166 - (y - 0.25) * 0.05)) * t.is_("head", "jowl") * (y < 0.24) * 0.35)
            return mix(C, "#1a3018", mouth(P, [(0.2, 0.157), (0.23, 0.147), (0.28, 0.141), (0.352, 0.1425)], 0.0036))
        return g
    m.body(b, paint("#3f9e34", "#93d455", "#4fd8d0", "#5a4426", "#ffd27a"), 0.0083, 6800, 1.3); eyes(m, (0.042, 0.254, 0.184), 0.017, (1, 0.35, 0.12), "#c8682a", size=0.72, ring="#1a120c"); Y = np.arange(0.2, -0.5, -0.0215)
    spines(m, b, Y, lambda y: 0.3 if y > -0.1 else 0.2, lambda y: 0.05 * (1.0 if y > 0.1 else 0.62 if y > -0.14 else 0.45) * (0.85 + 0.3 * abs(math.sin(y * 170))), "#dff0b8", [(0.1, "neck"), (0.0, "chest"), (-0.18, "hips"), (-0.3, "tail1"), (-0.42, "tail2"), (-9, "tail3")]); claws(m, f, "f", "#2a2a1c", 0.013, 0.004); claws(m, h, "h", "#2a2a1c", 0.013, 0.004)
    return critter(m, {"": None, "cobalt": {"body": paint("#1f6a9e", "#58b8dc", "#b8fff0", "#1c2c4a", "#ffb0c4"), "crest": "#d4f8ff"}})

def basilisk():
    b = Body(); F5 = [(0.03, -0.018), (0.042, 0.004), (0.04, 0.026), (0.022, 0.04), (0.0, 0.034)]; H5 = [(0.04, -0.03), (0.062, 0.004), (0.078, 0.046), (0.054, 0.082), (0.008, 0.058)]
    f = dict(hip=(0.036, 0.1, 0.106), knee=(0.1, 0.065, 0.104), ankle=(0.112, 0.13, 0.02), r=(0.025, 0.017, 0.013), toes=F5, tr=0.0056); h = dict(hip=(0.036, -0.1, 0.1), knee=(0.15, -0.03, 0.142), ankle=(0.152, -0.15, 0.022), r=(0.043, 0.024, 0.0145), toes=H5, tr=0.0066)
    lizard(b, [(-0.16, 0.096, 0.027, 0.034), (-0.08, 0.106, 0.038, 0.05), (0.0, 0.112, 0.042, 0.055), (0.09, 0.122, 0.036, 0.048), (0.155, 0.148, 0.028, 0.036)],
           [(0.155, 0.16, 0.03, 0.036), (0.2, 0.176, 0.042, 0.044), (0.245, 0.176, 0.041, 0.042), (0.3, 0.166, 0.031, 0.034), (0.35, 0.155, 0.02, 0.024), (0.37, 0.152, 0.009, 0.011)],
           [(-0.98, 0.012, 0.003, 0.003), (-0.72, 0.026, 0.0066, 0.008), (-0.48, 0.052, 0.011, 0.014), (-0.28, 0.08, 0.017, 0.022), (-0.14, 0.095, 0.026, 0.033)], f, h, 7)
    b.ell((0.036, 0.252, 0.187), (0.0155, 0.017, 0.016), 0.003, "sock", "head", cut=True, sym=True)
    blade(b, -0.14, 0.115, lambda y: np.interp(y, [-0.14, 0.0, 0.115], [0.125, 0.163, 0.165]), 0.098, 0.012, 0.005, "sail", ["hips", "chest"], 0.01, (0.0, 0.6, 0.9, 1.0, 0.95, 0.72, 0.12)); blade(b, -0.52, -0.17, lambda y: np.interp(y, [-0.52, -0.17], [0.055, 0.112]), 0.064, 0.008, 0.0046, "sail", ["tail1", "tail2", "tail3"], 0.01, (0.0, 0.45, 0.8, 1.0, 0.95, 0.6, 0.0)); blade(b, 0.115, 0.235, lambda y: np.interp(y, [0.115, 0.235], [0.175, 0.208]), 0.088, 0.012, 0.006, "crest", "head", 0.01, (0.0, 0.7, 1.0, 0.95, 0.65, 0.1)); m = Model("GreenBasilisk")
    def paint(gr, li, sp, dk):
        def g(P, N, t):
            y, z = P[:, 1], P[:, 2]; C = mix(full(gr, P), li, sstep(0.3, 0.7, fbm(P, 7, 9)) * 0.45 + sstep(0.2, -0.5, N[:, 2]) * 0.4); sl = t.is_("sail", "crest"); ray = np.abs(((y * 1.0 + (z - 0.12) * 0.28) * 34) % 1 - 0.5); C = mix(C, dk, sl * sstep(0.12, 0.05, ray) * 0.5); s, i = spots(P, 21, 11, 0.32); C = mix(C, sp, s * (i > 0.35) * sstep(-0.35, 0.0, N[:, 2]) * t.is_("body", "neck", "sail", "crest", "tail", "hleg") * sstep(-0.6, -0.4, y)); C = mix(C, dk, sstep(0.55, 0.85, np.sin(y * 40)) * t.is_("tail") * sstep(-0.2, -0.35, y) * 0.6)
            q, k = scales(P, 56, 2, 0.15); C = C * (0.95 + 0.1 * k)[:, None]; C = mix(C, dk, q * 0.2); return mix(C, "#163020", mouth(P, [(0.21, 0.162), (0.25, 0.156), (0.31, 0.149), (0.37, 0.149)], 0.0034))
        return g
    m.body(b, paint("#27b24a", "#8ee05a", "#c8fbff", "#0f5c34"), 0.0076, 8200, 1.2); eyes(m, (0.0325, 0.252, 0.187), 0.0158, (1, 0.35, 0.12), "#ffd21e", size=0.86, ring="#12240f"); claws(m, f, "f", "#24301c", 0.01, 0.0032); claws(m, h, "h", "#24301c", 0.012, 0.0036)
    return critter(m, {"": None, "teal": {"body": paint("#14a0a4", "#7af0d0", "#fff6b0", "#0c4a66")}})

def caiman():
    b = Body(); F5 = [(0.034, -0.012), (0.044, 0.01), (0.036, 0.034), (0.014, 0.042)]; H5 = [(0.038, -0.022), (0.05, 0.004), (0.046, 0.034), (0.02, 0.046)]
    f = dict(hip=(0.06, 0.09, 0.06), knee=(0.13, 0.07, 0.066), ankle=(0.142, 0.122, 0.02), r=(0.032, 0.025, 0.019), toes=F5, tr=0.0085); h = dict(hip=(0.06, -0.13, 0.06), knee=(0.142, -0.1, 0.07), ankle=(0.15, -0.165, 0.021), r=(0.042, 0.029, 0.021), toes=H5, tr=0.009)
    lizard(b, [(-0.2, 0.062, 0.05, 0.044), (-0.11, 0.066, 0.076, 0.052), (0.0, 0.068, 0.082, 0.054), (0.1, 0.07, 0.068, 0.05), (0.16, 0.076, 0.052, 0.046)],
           [(0.15, 0.08, 0.052, 0.044), (0.2, 0.088, 0.066, 0.046), (0.25, 0.086, 0.062, 0.042), (0.3, 0.074, 0.05, 0.031), (0.36, 0.066, 0.043, 0.025), (0.405, 0.064, 0.04, 0.024), (0.428, 0.062, 0.02, 0.014)],
           [(-0.62, 0.03, 0.004, 0.006), (-0.5, 0.036, 0.01, 0.022), (-0.36, 0.046, 0.022, 0.034), (-0.24, 0.056, 0.038, 0.04), (-0.17, 0.061, 0.05, 0.043)], f, h, 6, headsup=2.7)
    b.ell((0.036, 0.238, 0.124), (0.021, 0.025, 0.02), 0.014, "brow", "head", sym=True); b.ell((0.046, 0.246, 0.127), (0.0175, 0.0185, 0.0175), 0.003, "sock", "head", cut=True, sym=True); b.ell((0.012, 0.41, 0.088), (0.009, 0.011, 0.007), 0.01, "nose", "head", sym=True); m = Model("DwarfCaiman")
    def paint(br, li, dk, bel):
        def g(P, N, t):
            y, z = P[:, 1], P[:, 2]; C = mix(full(br, P), li, sstep(0.3, 0.7, fbm(P, 8, 6)) * 0.5); C = mix(C, dk, sstep(0.2, 0.7, np.sin(y * 44 + noise(P, 9, 3) * 3)) * t.is_("body", "tail", "neck") * sstep(-0.2, 0.3, N[:, 2]) * 0.6); q, i = scales(P * V(1, 1.2, 1), 30, 3, 0.15); C = C * (0.9 + 0.2 * i)[:, None]; C = mix(C, dk, q * 0.4); C = mix(C, bel, belly(N)); C = mix(C, bel, t.is_("head") * sstep(0.072, 0.066, z - (y < 0.28) * 0.0) * (N[:, 2] < 0.2) * 0.8)
            return mix(C, "#2a1c12", mouth(P, [(0.2, 0.082), (0.24, 0.068), (0.29, 0.0655), (0.34, 0.06), (0.428, 0.061)], 0.0036))
        return g
    m.body(b, paint("#6e6238", "#a8965a", "#33301e", "#ecdfb4"), 0.0085, 6600, 1.2); eyes(m, (0.0425, 0.246, 0.127), 0.0178, (1, 0.5, 0.25), "#d8a42a", size=0.86, slit=0.8, ring="#1c160c")
    for i in range(8): # little crooked teeth
        for s in (1, -1): y = 0.29 + i * 0.0165; x = float(interp(np.array(y), [0.28, 0.3, 0.36, 0.405, 0.428], [0.053, 0.0495, 0.043, 0.0395, 0.02])); m.add(cone((s * x, y, 0.063), (s * (x + 0.002), y, 0.063 - (0.0125 if i % 3 == 1 else 0.008)), 0.0036, 5), "#fff8e4", "head", tag="tooth")
    prof = [(-0.56, 0.05), (-0.44, 0.066), (-0.3, 0.085), (-0.2, 0.104), (-0.11, 0.116), (0.0, 0.12), (0.1, 0.118), (0.15, 0.12)]; Yp = [p[0] for p in prof]; Zp = [p[1] for p in prof]
    for i in range(24): # rows of keeled plates
        y = 0.135 - i * 0.028; z = float(interp(np.array(y), Yp, Zp)); w = 0.05 if y > -0.2 else 0.05 * max(0.12, (0.5 + y) / 0.3); bn = "chest" if y > 0 else "hips" if y > -0.18 else "tail%d" % min(6, 1 + int((-y - 0.18) / 0.075))
        for x in ((-w, -w * 0.36, w * 0.36, w) if y > -0.2 else (-w * 0.5, w * 0.5)): o, n = b.snap((x, y, z + 0.02)); hh = 0.02 if y > -0.2 else 0.027; m.add(xf(cone((0, 0.35, 0), (0, -0.55, 1), 0.52, 5), o - n * hh * 0.12, None, (hh * 0.55, hh * 0.8, hh)), "#4a4226", bn, tag="armour")
    claws(m, f, "f", "#d8ccaa", 0.013, 0.005); claws(m, h, "h", "#d8ccaa", 0.013, 0.005)
    return critter(m, {"": None, "sunny": {"body": paint("#d8b24a", "#ffe694", "#8a5a1e", "#fffbe8"), "armour": "#a8782a"}})

def mourninggecko():
    def paint(a, li, dk):
        def g(P, N, t):
            y = P[:, 1]; ax = np.abs(P[:, 0]); C = mix(full(a, P), li, sstep(0.35, 0.65, fbm(P, 9, 4)) * 0.6); w = np.abs(((y + 0.55 * np.abs(ax - 0.03)) * 13.5) % 1 - 0.5); C = mix(C, dk, sstep(0.13, 0.07, w) * t.is_("body", "neck", "tail") * sstep(0.0, 0.35, N[:, 2]) * 0.9); C = mix(C, li, sstep(0.26, 0.2, np.abs(w - 0.24)) * sstep(0.12, 0.2, w) * 0.0); C = mix(C, dk, sstep(0.007, 0.004, np.abs(P[:, 2] - 0.107 - (y - 0.3) * 0.04)) * t.is_("head", "neck") * (y > 0.17) * 0.8); s, i = spots(P, 26, 8, 0.24); C = mix(C, dk, s * (i > 0.5) * 0.6 * sstep(-0.2, 0.1, N[:, 2])); C = mix(C, "#f8ecdc", belly(N)); return mix(C, "#4a2c1c", mouth(P, [(0.24, 0.092), (0.28, 0.083), (0.34, 0.077), (0.43, 0.079)], 0.0034))
        return g
    return c_crawl.gecko("MourningGecko", 0.84, [(0.18, 0.094, 0.042, 0.036), (0.235, 0.106, 0.07, 0.047), (0.29, 0.104, 0.069, 0.045), (0.35, 0.093, 0.048, 0.034), (0.41, 0.083, 0.028, 0.023), (0.43, 0.08, 0.013, 0.011)], [(-0.62, 0.016, 0.004, 0.004), (-0.48, 0.022, 0.012, 0.011), (-0.3, 0.04, 0.022, 0.02), (-0.16, 0.06, 0.032, 0.03)],
                          paint("#b98a62", "#ecd0a8", "#4a2c1e"), {"": None, "dusk": {"body": paint("#8a7a98", "#d0c0dc", "#2e2440")}}, dict(at=(0.056, 0.3, 0.121), r=0.025, iris="#d8b070", slit=0.7, size=0.9, gold="#6a4424"), pads=0.013)

def emeraldboa():
    def paint(gr, li, wh, bel):
        def mk(i):
            def g(P, N, t):
                a = np.abs(c_crawl.around(P, i)); y = P[:, 1]; C = mix(full(gr, P), li, sstep(0.35, 0.7, noise(P, 9, 5)) * 0.35 + sstep(1.1, 1.9, a) * 0.5); u = y / 0.105; n = np.floor(u).astype(np.int64); k = _h(n, 0 * n, 0 * n, 8); d = np.abs(u - n - 0.5)
                bolt = np.minimum(np.abs(a - 0.12 - d * 1.9 * (0.8 + 0.5 * k)), np.hypot(a / 0.3, d / 0.09) * 0.2); C = mix(C, wh, sstep(0.17, 0.09, bolt) * (a < 1.25) * (1 - t.is_("head"))); s, k2 = spots(P, 40, 6, 0.25); C = mix(C, wh, s * (k2 > 0.6) * sstep(1.7, 1.2, a) * 0.8); C = mix(C, bel, belly(N, -0.3, -0.55)); C = mix(C, bel, t.is_("head") * sstep(-0.15, -0.4, (P[:, 2] - i["hz"]) / i["hh"]))
                q, k = c_crawl.scales(P * V(1, 0.8, 1), 55, 3, 0.16); C = mix(C * (0.95 + 0.1 * k)[:, None], "#0e3a1a", np.maximum(q * 0.18, c_crawl.lips(P, i) * t.is_("head") * 0.8)); pit = sstep(0.0036, 0.002, np.abs(P[:, 2] - i["hz"] - i["hh"] * 0.02)) * (np.sin(y * 330) > 0.35) * t.is_("head") * (y > i["neck"] + i["hl"] * 0.45); return mix(C, "#0e3a1a", pit * 0.6)
            return g
        return mk
    return c_crawl.snake("EmeraldTreeBoa", 1.42, 0.07, (0.19, 0.07, 0.054), paint("#17993f", "#5cd05a", "#f8fff4", "#f6e84a"), lambda i: {"": None, "lagoon": {"body": paint("#128a96", "#5ce0d0", "#f8ffff", "#ffd04a")(i)}}, dict(r=0.0165, iris="#d8c878", ring="#1c240e", size=0.86, slit=0.85), taper=0.5)

# ---------------------------------------------------------------- pond turtles
def turtle(name, paint, skins, dome=0.115, w=0.25, l=0.32, flare=0.02, keel=0.0, neck=0.0, headr=1.0, saw=0.0, eyec="#e8d23a", bar=True, grooves=1.0, extra=None, tris=7600):
    """A swimmer: flat streamlined shell with a flared rim, webbed paddles, a long neck. Nose at y = 0.5."""
    b = Body(); hz = 0.115; b.bone("hips", None, (0, 0.0, 0.1), (0, -0.2, 0.1)); ny = 0.26 + neck * 0.3; b.bone("neck", "hips", (0, l * 0.72, 0.095), (0, l + 0.06 + neck * 0.5, hz + 0.02)); b.bone("head", "neck", (0, l + 0.06 + neck * 0.5, hz + 0.02), (0, l + 0.19 + neck, hz + 0.03)); b.bone("tail1", "hips", (0, -l * 0.9, 0.075), (0, -l - 0.08, 0.055))
    b.ell((0, 0, 0.085), (w, l, dome), 0.014, "shell", "hips"); H = hz + 0.02
    def rim(P):
        x, y = P[..., 0], P[..., 1]; a = np.arctan2(x, y); ww = w + flare; ll = l + flare; r = np.hypot(x / ww, y / ll); s = 1 + saw * sstep(1.4, 2.6, np.abs(a)) * (((np.abs(a) * 5.6) % 1) - 0.5); z0 = 0.083 - 0.012 * np.clip(r, 0, 1); q = (r - s) * min(ww, ll); dz = np.abs(P[..., 2] - z0) - 0.0125; return np.where(q > 0, np.hypot(q, np.maximum(dz, 0)), np.maximum(dz, q)) - 0.004
    b.fn(rim, (-w - flare - 0.03, -l - flare - 0.03, 0.05), (w + flare + 0.03, l + flare + 0.03, 0.12), 0.03, "rim", "hips"); b.box((0, 0, -0.1), (0.5, 0.6, 0.15), 0.002, 0.03, cut=True); b.ell((0, 0, 0.07), (w * 0.83, l * 0.86, 0.034), 0.012, "plastron", "hips")
    if keel: b.chain([(0, l * 0.62, 0.085 + dome * 0.76), (0, 0, 0.085 + dome * 0.985), (0, -l * 0.7, 0.085 + dome * 0.68)], [0.006, 0.012, 0.008], keel, "shell", "hips")
    S = V(0.3 / (w + flare), 0.36 / (l + flare), 1)
    def bump(P): q = P.reshape(-1, 3) * S; d, e, i = c_more.shell(q); z = q[:, 2] > 0.09; return (grooves * (sstep(0.022, 0.0, e) * 0.0062) * z * (np.linalg.norm(q[:, :2] / V(0.3, 0.36), axis=-1) < 1.0)).reshape(P.shape[:-1])
    b.noise = bump; hy = l + 0.05 + neck; hr = headr
    b.chain([(0, l * 0.55, 0.09), (0, l + 0.02 + neck * 0.5, hz + 0.004), (0, hy + 0.01, H)], [0.062, 0.043 * hr, 0.04 * hr], 0.015, "neck", ["neck"]); loft(b, [(hy - 0.005, H + 0.004, 0.038 * hr, 0.036 * hr), (hy + 0.04, H + 0.012, 0.052 * hr, 0.045 * hr), (hy + 0.085, H + 0.01, 0.046 * hr, 0.041 * hr), (hy + 0.118, H + 0.004, 0.03 * hr, 0.03 * hr), (hy + 0.137, H + 0.0, 0.012, 0.014)], 0.02, "head", ["head"], 2.2)
    ey = hy + 0.078; ez = H + 0.026 * hr; ex = 0.0385 * hr; b.ell((ex * 1.1, ey, ez), (0.0145, 0.0155, 0.0145), 0.003, "sock", "head", cut=True, sym=True); b.chain([(0, -l * 0.86, 0.078), (0, -l - 0.09, 0.05)], [0.028, 0.008], 0.01, "tail", ["tail1"])
    F = [(0.038, 0.012), (0.034, 0.04), (0.012, 0.055), (-0.012, 0.045)]; G = [(0.05, -0.028), (0.06, 0.004), (0.046, 0.036), (0.016, 0.044)]
    for nm, hip, knee, ank, T, r in (("f", (w * 0.62, l * 0.52, 0.082), (w + 0.045, l * 0.62, 0.072), (w + 0.062, l * 0.78, 0.026), F, 0.037), ("h", (w * 0.6, -l * 0.58, 0.08), (w + 0.03, -l * 0.72, 0.07), (w + 0.04, -l * 0.86, 0.026), G, 0.044)):
        n = nm + "leg*_"; b.bone(n + "1", "hips", hip, knee, True); b.bone(n + "2", n + "1", knee, ank, True); b.bone(n + "3", n + "2", ank, (ank[0] + 0.03, ank[1] + 0.03, 0.006), True); b.chain([hip, knee], [r * 1.2, r], 0.02, nm + "leg", n + "1", sym=True); b.chain([knee, ank], [r, r * 0.72], 0.012, nm + "leg", n + "2", sym=True); b.ell((ank[0] + 0.012, ank[1] + 0.012, 0.016), (0.034, 0.036, 0.013), 0.014, nm + "foot", n + "3", R=rot(0, 0, 0), sym=True)
        for dx, dy in T: b.chain([(ank[0], ank[1], 0.018), (ank[0] + dx, ank[1] + dy, 0.0095)], [0.013, 0.0072], 0.016, nm + "foot", n + "3", sym=True)
    m = Model(name); m.body(b, paint, 0.0088, tris, 1.0); eyes(m, (ex, ey, ez), 0.0148, (1, 0.42, 0.2), eyec, size=0.86, ring="#10120c")
    for nm, ax, ay, T in (("f", w + 0.062, l * 0.78, F), ("h", w + 0.04, -l * 0.86, G)):
        for dx, dy in T:
            q = math.hypot(dx, dy)
            for s, SS in ((1, "L"), (-1, "R")): m.add(cone((s * (ax + dx), ay + dy, 0.0095), (s * (ax + dx + dx / q * 0.02), ay + dy + dy / q * 0.02, 0.004), 0.0046, 6), "#2a261c", nm + "leg%s_3" % SS, tag="claw")
    if extra: extra(m, b, dict(hy=hy, H=H, hr=hr))
    turtle.S = S; return critter(m, skins)
def tstripes(P, t, col, C, hy, H, f=1.0, w=1.0):
    """Yellow lines running back over head, neck and legs."""
    a = np.arctan2(P[:, 0], P[:, 2] - H - 0.004) ; hn = t.is_("head", "neck"); s = sstep(0.16 * w, 0.09 * w, np.abs(((np.abs(a) * 2.35 * f + 0.25) % 1) - 0.5)); C = mix(C, col, s * hn * (P[:, 1] < hy + 0.1)); lg = t.is_("fleg", "hleg", "ffoot", "hfoot"); s2 = sstep(0.15, 0.09, np.abs(((P[:, 1] * 24 + P[:, 2] * 10) % 1) - 0.5)); return C, s2 * lg
def painted():
    """Painted turtle: olive shell with fine yellow seams, red marks round the rim, yellow stripes on the head, red ones on the legs."""
    w, l, fl = 0.245, 0.32, 0.018; S = V(0.3 / (w + fl), 0.36 / (l + fl), 1); hy, H = l + 0.05 + 0.02, 0.135
    def paint(sh, seam, red, sk, ye):
        def g(P, N, t):
            q = P * S; d, e, i = c_more.shell(q); top = t.is_("shell", "rim") * (P[:, 2] > 0.075); C = mix(full(sk, P), "#5a6a4a", sstep(0.4, 0.8, noise(P, 14, 3)) * 0.3); C, lg = tstripes(P, t, ye, C, hy, H); C = mix(C, red, lg * 0.95); a = np.arctan2(P[:, 0] / (w + fl), P[:, 1] / (l + fl)); r = np.hypot(P[:, 0] / (w + fl), P[:, 1] / (l + fl))
            K = mix(full(sh, P), "#5a6636", sstep(0.35, 0.8, fbm(P, 8, 4)) * 0.45); K = mix(K, seam, sstep(0.012, 0.005, e) * (r < 0.8) * 0.8); K = mix(K, red, sstep(0.0072, 0.004, np.abs(P[:, 0])) * (r < 0.86) * 0.75); u = ((a / np.pi * 12.5) % 1) - 0.5; bow = sstep(0.05, 0.02, np.abs(np.abs(u) - 0.16 - 1.6 * (r - 0.9) ** 2)) + sstep(0.035, 0.015, np.abs(u)); K = mix(K, red, bow * sstep(0.81, 0.85, r) * 0.95); K = mix(K, seam, sstep(0.028, 0.01, np.abs(r - 0.82)) * 0.55); C = C + (K - C) * top[:, None]
            C = mix(C, "#f0b84a", t.is_("plastron", "rim") * (P[:, 2] < 0.075) * 0.95); return mix(C, "#14160e", mouth(P, [(hy + 0.05, H - 0.006), (hy + 0.09, H - 0.012), (hy + 0.137, H - 0.008)], 0.0032) * t.is_("head"))
        return g
    return turtle("PaintedTurtle", paint("#2f3c2a", "#c8c25a", "#e8401f", "#22281e", "#ffd93a"), {"": None, "pastel": {"body": paint("#c8a868", "#fff0b4", "#ff7a4a", "#d0b888", "#fff6c0")}}, 0.105, w, l, fl, neck=0.02)
def maptu():
    """Map turtle: a keel, a saw-toothed back rim and contour lines like a hiking map."""
    w, l, fl = 0.24, 0.315, 0.024; S = V(0.3 / (w + fl), 0.36 / (l + fl), 1); hy, H = l + 0.05 + 0.025, 0.135
    def paint(sh, line, sk, ye, dk):
        def g(P, N, t):
            q = P * S; d, e, i = c_more.shell(q); top = t.is_("shell", "rim") * (P[:, 2] > 0.075); C = full(sk, P); C, lg = tstripes(P, t, ye, C, hy, H, 1.5, 0.9); C = mix(C, ye, lg * 0.9); blob = sstep(0.0165, 0.013, np.linalg.norm((np.abs(P) * V(1, 0, 0) + P * V(0, 1, 1) - V(0.043, hy + 0.045, H + 0.028)) * V(0.6, 1, 1), axis=-1)); C = mix(C, ye, blob * t.is_("head"))
            f = fbm(P, 4.5, 21); K = mix(full(sh, P), dk, sstep(0.35, 0.75, fbm(P, 9, 2)) * 0.5); c = np.abs(((d * 26 + f * 5.5) % 1) - 0.5); K = mix(K, line, sstep(0.13, 0.06, c) * 0.85); K = mix(K, dk, sstep(0.011, 0.004, e) * 0.85); K = mix(K, dk, sstep(0.03, 0.012, np.hypot(P[:, 0], ((P[:, 1] + 0.05) % 0.15) - 0.075)) * 0.9); C = C + (K - C) * top[:, None]
            C = mix(C, "#e8d08a", t.is_("plastron", "rim") * (P[:, 2] < 0.075) * 0.95); return mix(C, "#14160e", mouth(P, [(hy + 0.05, H - 0.006), (hy + 0.09, H - 0.012), (hy + 0.137, H - 0.008)], 0.0032) * t.is_("head"))
        return g
    return turtle("MapTurtle", paint("#6a7048", "#e8d06a", "#2a3626", "#f4e05a", "#343a24"), {"": None}, 0.13, w, l, fl, 0.03, 0.025, 0.95, 0.09, eyec="#f0f0d0")
def musk():
    """Musk turtle: a brown pebble with a big striped head and a smell of its own."""
    w, l, fl = 0.2, 0.3, 0.006; S = V(0.3 / (w + fl), 0.36 / (l + fl), 1); hy, H = l + 0.05 + 0.035, 0.135
    def g(P, N, t):
        q = P * S; d, e, i = c_more.shell(q); top = t.is_("shell", "rim") * (P[:, 2] > 0.075); C = mix(full("#3e3a34", P), "#6a6254", sstep(0.4, 0.75, fbm(P, 14, 3)) * 0.6); hn = t.is_("head", "neck"); y, z = P[:, 1], P[:, 2]
        for z0, sl in ((H + 0.041, -0.18), (H - 0.002, 0.02)): C = mix(C, "#f2e8b8", hn * sstep(0.0062, 0.0035, np.abs(z - z0 - sl * (y - hy - 0.06))) * (y > hy - 0.03) * (np.abs(P[:, 0]) > 0.012) * (y < hy + 0.12))
        K = mix(full("#5e4a30", P), "#8a7048", sstep(0.3, 0.7, noise(P * V(1, 0.5, 1), 13, 2)) * 0.6); st = sstep(0.55, 0.8, noise(np.stack([np.arctan2(P[:, 0], P[:, 1]) * 9, d * 18, 0 * d], -1), 1.7, 8)); K = mix(K, "#2a2014", st * 0.65); K = mix(K, "#1e160e", sstep(0.011, 0.004, e) * 0.8); K = mix(K, "#5a7a3a", sstep(0.55, 0.75, fbm(P, 6, 12)) * sstep(0.2, 0.7, N[:, 2]) * 0.5); C = C + (K - C) * top[:, None]
        C = mix(C, "#d8b878", t.is_("plastron", "rim") * (z < 0.075) * 0.9); return mix(C, "#14100c", mouth(P, [(hy + 0.05, H - 0.012), (hy + 0.09, H - 0.018), (hy + 0.137, H - 0.012)], 0.0032) * t.is_("head"))
    def beard(m, b, i):
        for s in (1, -1): m.add(cone((s * 0.012, i["hy"] + 0.1, i["H"] - 0.032), (s * 0.015, i["hy"] + 0.106, i["H"] - 0.052), 0.0042, 6), "#8a8270", "head")
    return turtle("MuskTurtle", g, {"": None}, 0.155, w, l, fl, 0.03, 0.035, 1.18, eyec="#c8a83a", extra=beard)

# ---------------------------------------------------------------- the thing from the loch
def nessie():
    b = Body(); b.bone("hips", None, (0, 0.0, 0.12), (0, -0.2, 0.11)); N_ = [(0, 0.17, 0.15), (0, 0.245, 0.23), (0, 0.27, 0.33), (0, 0.285, 0.43), (0, 0.32, 0.51)]; par = "hips"; nb = []
    for i in range(4): b.bone("nk%d" % (i + 1), par, N_[i], N_[i + 1]); par = "nk%d" % (i + 1); nb.append(par)
    b.bone("head", "nk4", N_[4], (0, 0.44, 0.52)); Y = [-0.2, -0.32, -0.42, -0.52]; tb = []; par = "hips"
    for i in range(3): b.bone("tail%d" % (i + 1), par, (0, Y[i], 0.09 - i * 0.008), (0, Y[i + 1], 0.082 - i * 0.008)); par = "tail%d" % (i + 1); tb.append(par)
    loft(b, [(-0.53, 0.06, 0.006, 0.006), (-0.4, 0.07, 0.026, 0.026), (-0.26, 0.09, 0.062, 0.058), (-0.12, 0.115, 0.115, 0.098), (0.02, 0.122, 0.128, 0.112), (0.13, 0.122, 0.1, 0.092), (0.21, 0.135, 0.05, 0.055)], 0.03, "body", ["hips"] + tb); b.curve([(0, 0.13, 0.13)] + N_, [0.075, 0.058, 0.044, 0.037, 0.034, 0.036], 8, k=0.04, tag="neck", bones=["hips"] + nb)
    loft(b, [(0.27, 0.51, 0.032, 0.034), (0.315, 0.53, 0.056, 0.05), (0.36, 0.528, 0.056, 0.046), (0.41, 0.515, 0.048, 0.037), (0.445, 0.507, 0.034, 0.026), (0.458, 0.505, 0.014, 0.012)], 0.02, "head", ["head"], 2.2)
    for y, z, r in ((-0.09, 0.212, 0.036), (0.03, 0.222, 0.042), (-0.2, 0.158, 0.026)): b.ell((0, y, z), (r * 1.1, r * 1.3, r), 0.05, "hump", "hips")
    b.ell((0.052, 0.355, 0.549), (0.022, 0.025, 0.023), 0.003, "sock", "head", cut=True, sym=True)
    for s in (1, -1): b.chain([(s * 0.022, 0.3, 0.57), (s * 0.03, 0.29, 0.605)], [0.008, 0.0105], 0.008, "horn", "head")
    for nm, y, L, a in (("f", 0.1, 0.17, 20), ("h", -0.16, 0.14, -25)):
        an = math.radians(a); d = V(math.cos(an), math.sin(an) * -1, 0); o = V(0.085, y, 0.07); k = o + d * L * 0.5 + V(0, -0.01, -0.02); e = o + d * L + V(0.01, -0.05, -0.045); n = nm + "leg*_"; b.bone(n + "1", "hips", o, k, True); b.bone(n + "2", n + "1", k, e, True); b.chain([tuple(o), tuple(k), tuple(e)], [0.044, 0.04, 0.016], 0.02, nm + "leg", [n + "1", n + "2"], sym=True, flat=(2, 0.36))
    m = Model("LochMess")
    def paint(a, d, li, sp):
        def g(P, N, t): C = mix(full(a, P), d, sstep(0.35, 0.75, fbm(P, 7, 5)) * 0.5 + t.is_("hump") * 0.25); C = mix(C, li, belly(N, -0.1, -0.6) * t.is_("body", "head", "neck", "fleg", "hleg")); C = mix(C, li, t.is_("neck") * sstep(0.35, 0.75, N[:, 1]) * 0.8); s, i = spots(P, 15, 5, 0.33); C = mix(C, sp, s * (i > 0.4) * sstep(-0.2, 0.2, N[:, 2]) * 0.8); C = mix(C, sp, t.is_("horn") * 0.7); return mix(C, "#14303a", mouth(P, [(0.32, 0.508), (0.36, 0.494), (0.41, 0.49), (0.458, 0.4965)], 0.0044) * t.is_("head"))
        return g
    m.body(b, paint("#2f8f86", "#1c5f66", "#d8f0c8", "#7ae0c0"), 0.0088, 8200, 1.3); eyes(m, (0.0475, 0.355, 0.549), 0.0225, (1, 0.5, 0.15), "#ffcf3a", size=0.8, ring="#123038", white="#f4fbf0")
    # a tam o' shanter, because of course
    def tartan(P, N): u = (P[:, 0] * 46) % 1; v = (P[:, 1] * 46) % 1; C = full("#c0202e", P); C = mix(C, "#1c3a5a", sstep(0.5, 0.46, np.abs(u - 0.5) * 2) * 0.55); C = mix(C, "#1c3a5a", sstep(0.5, 0.46, np.abs(v - 0.5) * 2) * 0.55); return mix(C, "#ffd84a", np.maximum(sstep(0.1, 0.06, np.abs(u - 0.5)), sstep(0.1, 0.06, np.abs(v - 0.5))) * 0.9)
    c = V(0.008, 0.318, 0.578); R = rot(-14, 9, 0); m.add(xf(sphere((0, 0, 0), (0.066, 0.066, 0.024), 12, 20), c + V(0.008, 0, 0.018), R), tartan, "head", tag="hat"); m.add(xf(lathe([(0.04, 0), (0.044, 0.006), (0.04, 0.014)], 18), c - V(0, 0, 0.002), R), "#1c3a5a", "head", tag="hat"); m.add(sphere(tuple(c + V(0.014, -0.006, 0.047)), 0.0165, 8, 12), "#ffd84a", "head", tag="hat")
    return critter(m, {"": None, "pink": {"body": paint("#f08ab0", "#c85a90", "#fff0e8", "#ffd0dc")}})
ALL = [newt, toad, mudskipper, waterdragon, basilisk, caiman, mourninggecko, emeraldboa, painted, maptu, musk, nessie]
