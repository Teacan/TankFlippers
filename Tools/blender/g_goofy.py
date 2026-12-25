"""Six goofy animals, two per kind of home: Snorkel Bass, Taxi Boxfish (aquarium), Caravan Tortoise, Viking Dragon (terrarium),
Lifeguard Frog, Handbag Caiman (vivarium). Three of them are other animals in costume: dress() catches the finished model and adds to it."""
import c_lizards, c_more, v_shore
from v_fish import *

def dress(mod, fn, name):
    """Build another script's animal, but hand over its model before it is baked: (model, body)."""
    old = mod.critter; got = []
    mod.critter = lambda m, *a, **k: got.append(m)
    try: fn()
    finally: mod.critter = old
    m = got[0]; m.name = name; return m, m.pieces[0]["body"]
def repaint(m, f):
    """f(C, P, N, t) works on top of the coat the animal already has."""
    o = m.pieces[0]["paint"]; m.pieces[0]["paint"] = lambda P, N, t: f(o(P, N, t), P, N, t)
def torus(c, R, r, nu=28, nv=10, rz=None, M=None):
    """A ring lying flat (round the z axis); rz = second radius of an oval one, M turns it."""
    a = np.linspace(0, 2 * np.pi, nu, endpoint=False); b = np.linspace(0, 2 * np.pi, nv, endpoint=False); A, B = np.meshgrid(a, b, indexing="ij"); Ry = rz or R
    D = np.stack([np.cos(A) * np.cos(B), np.sin(A) * np.cos(B), np.sin(B)], -1).reshape(-1, 3); P = np.stack([np.cos(A) * R, np.sin(A) * Ry, 0 * A], -1).reshape(-1, 3) + D * r
    T = np.array([(i * nv + j, ((i + 1) % nu) * nv + j, ((i + 1) % nu) * nv + (j + 1) % nv, i * nv + (j + 1) % nv) for i in range(nu) for j in range(nv)]); T = np.vstack([T[:, [0, 1, 2]], T[:, [0, 2, 3]]]).astype(np.int32)
    if M is not None: P = P @ M.T; D = D @ M.T
    return P + V(*c), _flip(P, T, D), D
def _flip(P, T, N):
    f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); bad = (f * N[T].sum(1)).sum(-1) < 0; T = T.copy(); T[bad] = T[bad][:, ::-1]; return T
def aim(d, up=(0, 0, 1)):
    """A rotation that turns the z axis to d."""
    d = V(*d); d /= np.linalg.norm(d); x = np.cross(V(*up), d); x = V(1, 0, 0) if np.linalg.norm(x) < 1e-4 else x / np.linalg.norm(x); return np.stack([x, np.cross(d, x), d], 1)
def words(m, text, c, h, col, bone, R=None, depth=0.002):
    """Block letters from little boxes: they stay sharp on a 256 pixel skin. h = height; reads along +x of R."""
    L = {"T": ["111", "010", "010", "010", "010"], "A": ["010", "101", "111", "101", "101"], "X": ["101", "101", "010", "101", "101"], "I": ["1", "1", "1", "1", "1"]}; u = h / 5; R = np.eye(3) if R is None else R; w = sum(len(L[k][0]) + 1 for k in text) - 1; x0 = -w / 2; ms = []
    for k in text:
        for j, row in enumerate(L[k]):
            i = 0
            while i < len(row): # one box per run of dots
                if row[i] == "0": i += 1; continue
                e = i
                while e < len(row) and row[e] == "1": e += 1
                p = V((x0 + (i + e) / 2) * u, 0, (2 - j) * u); ms.append(rbox(V(*c) + R @ p, ((e - i) * u / 2, depth, u / 2), 0.0, R)); i = e
        x0 += len(L[k][0]) + 1
    m.add(merge(ms), col, bone, tag="text")

# ---------------------------------------------------------------- aquarium
def snorkel():
    """A round bass that would rather not get its face wet."""
    st = [(-0.34, 0.01, 0.018, 0.045), (-0.22, 0.004, 0.05, 0.09), (-0.05, 0.0, 0.1, 0.155), (0.12, 0.0, 0.122, 0.175), (0.27, 0.0, 0.115, 0.15), (0.39, -0.004, 0.085, 0.105), (0.455, -0.01, 0.05, 0.062), (0.482, -0.012, 0.02, 0.026)]
    def g(P, N, t):
        y, z = P[:, 1], P[:, 2]; C = mix(full("#4fb89a", P), "#2c7f86", sstep(0.02, 0.15, z) * 0.9); C = mix(C, "#fff2cf", sstep(-0.02, -0.1, z)); q, i = scales(P, 21, 3, 0.17); C = C * (0.93 + 0.13 * i)[:, None]; C = mix(C, "#1f5a62", q * 0.3 * (y < 0.27)); s = sstep(0.35, 0.8, np.sin(y * 44 + noise(P, 8, 4) * 2)) * sstep(-0.05, 0.02, z) * (y < 0.24) * sstep(0.16, 0.1, z); C = mix(C, "#1f5a62", s * 0.65)
        C = mix(C, "#ff9a8a", sstep(0.045, 0.02, np.hypot(y - 0.355, z + 0.055)) * 0.6); C = mix(C, "#1f5a62", gill(P, 0.255, -0.01, 0.105) * 0.6); return mix(C, "#7a2a30", sstep(0.0075, 0.004, np.abs(z + 0.046 + 0.022 * np.sin((y - 0.4) * 18))) * (y > 0.405))
    r = rays("#ffb84a", "#ff7a3a", "#a8421a"); F = [("tail", fan([(0, -0.325, 0.045), (0, -0.335, 0.01), (0, -0.325, -0.025)], [(0, -0.52, 0.15), (0, -0.45, 0.01), (0, -0.52, -0.13)]), r), ("dorsal", fan([(0, -0.24, 0.085), (0, -0.14, 0.125)], [(0, -0.34, 0.2), (0, -0.2, 0.235)]), r), ("anal", fan([(0, -0.24, -0.07), (0, -0.13, -0.115)], [(0, -0.3, -0.17), (0, -0.2, -0.2)]), r), ("pec", fan([(0.112, 0.17, -0.04), (0.11, 0.165, -0.085)], [(0.23, 0.06, -0.05), (0.2, 0.06, -0.15)], 5, 7), r, True)]
    def gear(m, b):
        # swimming ring with a duck's head
        c = V(0, 0.0, -0.002); m.add(torus(c, 0.142, 0.043, 30, 10, 0.192, rot(90, 0, 0)), lambda P, N: mix(full("#ffd21e", P), "#ffffff", sstep(0.6, 0.62, np.sin(np.arctan2(P[:, 0], P[:, 2]) * 6)) * 0.0), "body", tag="ring")
        h = V(0, 0.045, 0.262); m.add(sphere(h, (0.056, 0.06, 0.056), 12, 16), "#ffd21e", "body", tag="ring"); m.add(xf(sphere((0, 0, 0), (0.028, 0.036, 0.011), 8, 12), h + V(0, 0.066, -0.012), rot(-6, 0, 0)), "#ff7a1e", "body", tag="bill")
        for s in (1, -1): m.add(sphere(h + V(s * 0.033, 0.04, 0.018), 0.0105, 8, 10), "#16161c", "body")
        m.add(cone(h + V(0, -0.02, 0.05), h + V(0, -0.045, 0.082), 0.013, 6), "#ffd21e", "body", tag="ring")
        # mask: two round windows, a bridge, a strap round the head
        for s in (1, -1):
            e = V(s * 0.088, 0.352, 0.036); d = V(s * 0.86, 0.5, 0.12); m.add(xf(lathe([(0.049, -0.014), (0.054, -0.012), (0.055, 0.012), (0.05, 0.017), (0.045, 0.013), (0.045, -0.012), (0.049, -0.014)], 22), e + d * 0.012, aim(d)), "#ff4a5a", "body", tag="mask")
        m.add(tube(spline([(0.085, 0.4, 0.042), (0.05, 0.452, 0.056), (0, 0.468, 0.058), (-0.05, 0.452, 0.056), (-0.085, 0.4, 0.042)], 5), 0.013, 7), "#ff4a5a", "body", tag="mask"); S = []
        for a in np.linspace(-1.5, 1.5, 19): p, n = b.snap((math.sin(a) * 0.2, 0.285 + max(0, abs(a) - 0.9) * 0.05, 0.03 + math.cos(a) * 0.2)); S.append(p + n * 0.003)
        m.add(tube(S, 0.0115, 6, 0.45), "#22252e", "body", tag="strap")
        # snorkel: out of the corner of the mouth, up past the ear it hasn't got
        m.add(tube(spline([(0.028, 0.462, -0.04), (0.1, 0.44, -0.05), (0.158, 0.37, -0.02), (0.168, 0.32, 0.08), (0.158, 0.285, 0.2), (0.146, 0.265, 0.27)], 6), 0.0175, 9), "#22252e", "body", tag="snorkel"); m.add(tube([(0.1475, 0.267, 0.262), (0.14, 0.255, 0.315)], [0.0205, 0.0205], 10), "#ff7a1e", "body", tag="tip"); m.add(sphere((0.139, 0.2535, 0.318), 0.0165, 8, 10), "#40201a", "body")
    return fish("SnorkelBass", st, g, {"": None}, dict(at=(0.082, 0.352, 0.036, 0.044), iris="#ffe9a0", ring="#1a1a20", size=0.5, white="#ffffff"), F, 2.1, extra=gear, vox=0.0068, size=512)

def taxi():
    """A boxfish: square, yellow, four wheels, always has the meter running."""
    st = [(-0.36, 0.02, 0.026, 0.03), (-0.3, 0.012, 0.055, 0.06), (-0.24, 0.0, 0.112, 0.118), (-0.1, 0.0, 0.142, 0.138), (0.1, 0.0, 0.147, 0.14), (0.27, -0.006, 0.14, 0.128), (0.36, -0.022, 0.12, 0.1), (0.405, -0.03, 0.085, 0.07), (0.42, -0.032, 0.05, 0.045)]
    def g(P, N, t):
        x, y, z = P.T; C = mix(full("#ffc61a", P), "#ffdc5a", sstep(0.4, 0.7, noise(P, 7, 3)) * 0.4); C = mix(C, "#fff3c4", belly(N, -0.5, -0.8)); side = (np.abs(N[:, 0]) > 0.45) * (y < 0.33) * (y > -0.235); k = (np.floor(y / 0.03) + np.floor((z + 0.012) / 0.03)) % 2; band = side * (z < 0.018) * (z > -0.042); C = mix(C, "#1b1b20", band * k); return mix(C, "#ffffff", band * (1 - k))
    r = rays("#ffcf3a", "#fff0a8", "#c8860a"); F = [("tail", fan([(0, -0.35, 0.048), (0, -0.36, 0.02), (0, -0.35, -0.008)], [(0, -0.52, 0.12), (0, -0.55, 0.02), (0, -0.52, -0.08)]), r), ("dorsal", fan([(0, -0.27, 0.085), (0, -0.2, 0.118)], [(0, -0.37, 0.18), (0, -0.29, 0.205)]), r), ("anal", fan([(0, -0.27, -0.075), (0, -0.21, -0.105)], [(0, -0.35, -0.15), (0, -0.28, -0.17)]), r), ("pec", fan([(0.14, 0.13, 0.03), (0.14, 0.125, -0.01)], [(0.235, 0.04, 0.06), (0.225, 0.03, -0.03)], 4, 7), r, True)]
    def car(m, b):
        gl = "#2c4a60"; ch = "#c9d2da"
        def pane(q, th=0.004): # a window: corners on the skin, pushed out a little
            A = [b.snap(p) for p in q]; P0 = np.array([a + n * th for a, n in A]); n = sum(n for _, n in A); n /= np.linalg.norm(n); c = P0.mean(0); X = []; k = 7
            G = np.array([[(P0[0] * (1 - u) + P0[1] * u) * (1 - v) + (P0[3] * (1 - u) + P0[2] * u) * v for v in np.linspace(0, 1, k)] for u in np.linspace(0, 1, k)]).reshape(-1, 3)
            for i in range(len(G)): p, nn = b.snap(G[i]); G[i] = p + nn * th
            T = grid_tris(k, k); nn = normals(G, T); T = T if (nn @ n).mean() > 0 else T[:, ::-1]; nn = nn if (nn @ n).mean() > 0 else -nn; e = G - nn * th * 2.2; m.add((np.vstack([G, e]), np.vstack([T, T[:, ::-1] + len(G)]).astype(np.int32), np.vstack([nn, -nn])), lambda P, N, c=c: mix(full(gl, P), "#a8dcf0", sstep(0.35, 0.6, np.sin((P[:, 1] - P[:, 2] * 0.8) * 55 + 1)) * 0.75), "body", tag="glass")
        for s in (1, -1): # side windows behind the eye, door handle
            for y0, y1 in ((0.13, 0.02), (-0.005, -0.12)): pane([(s * 0.2, y0, 0.038), (s * 0.2, y1, 0.038), (s * 0.2, y1 - 0.004, 0.096), (s * 0.2, y0 - 0.012, 0.096)])
            for y in (0.045, -0.095): p, n = b.snap((s * 0.2, y, 0.027)); m.add(rbox(p + n * 0.004, (0.004, 0.016, 0.0042), 0.002), ch, "body")
        pane([(-0.085, 0.42, 0.055), (0.085, 0.42, 0.055), (0.085, 0.27, 0.16), (-0.085, 0.27, 0.16)]) # windscreen
        z = 0.139; m.add(rbox((0, 0.02, z + 0.006), (0.066, 0.026, 0.008), 0.003), "#1b1b20", "body", tag="base"); m.add(rbox((0, 0.02, z + 0.046), (0.088, 0.02, 0.034), 0.01), "#fff0b0", "body", glow=0.85, tag="sign")
        words(m, "TAXI", (0, 0.0405, z + 0.046), 0.044, "#1b1b20", "body", rot(0, 0, 180)); words(m, "TAXI", (0, -0.0005, z + 0.046), 0.044, "#1b1b20", "body")
        for s in (1, -1): # wheels, lamps
            for y in (0.21, -0.14):
                x = s * 0.118; m.add(xf(lathe([(0.0, -0.022), (0.045, -0.022), (0.053, -0.014), (0.053, 0.014), (0.045, 0.022), (0.03, 0.024), (0.0, 0.024)], 20), (x, y, -0.142), rot(0, 90 * s, 0)), lambda P, N, y=y: mix(full("#22232a", P), ch, sstep(0.0305, 0.0285, np.hypot(P[:, 1] - y, P[:, 2] + 0.142))), "body", tag="wheel")
            p, n = b.snap((s * 0.075, 0.45, -0.02)); m.add(xf(lathe([(0.0, 0.012), (0.018, 0.01), (0.026, 0.004), (0.028, -0.006), (0.0, -0.008)], 18), p, aim(n)), lambda P, N, p=p: mix(full("#fffbe0", P), ch, sstep(0.0215, 0.0235, np.linalg.norm(P - p, axis=-1))), "body", glow=0.5, tag="lamp")
            p, n = b.snap((s * 0.095, -0.3, 0.03)); m.add(xf(sphere((0, 0, 0), (0.017, 0.017, 0.008), 7, 12), p, aim(n)), "#ff2a2a", "body", glow=0.5, tag="rear")
        B = [];
        for a in np.linspace(-1.0, 1.0, 13): p, n = b.snap((math.sin(a) * 0.16, 0.3 + 0.16 * math.cos(a), -0.078)); B.append(p + n * 0.006)
        m.add(tube(B, 0.0125, 8, 0.8), ch, "body", tag="bumper"); m.add(tube(spline([(-0.045, 0.424, -0.05), (0, 0.431, -0.061), (0.045, 0.424, -0.05)], 5), 0.006, 6), "#7a3a10", "body", tag="grin")
        m.add(tube([(0.075, -0.2, -0.118), (0.08, -0.33, -0.112)], [0.014, 0.014], 10), ch, "body", tag="pipe"); m.add(sphere((0.0805, -0.334, -0.112), (0.011, 0.004, 0.011), 6, 10), "#1b1b20", "body")
        m.add(tube([(-0.1, -0.12, 0.13), (-0.112, -0.2, 0.25)], [0.004, 0.0022], 5), "#22232a", "body", tag="aerial"); m.add(sphere((-0.112, -0.2, 0.254), 0.01, 7, 9), "#ff4a3a", "body", tag="aerial")
    return fish("TaxiBoxfish", st, g, {"": None}, dict(at=(0.118, 0.312, 0.042, 0.034), iris="#ffffff", ring="#1a1a20", size=0.55, white="#ffffff"), F, 5.0, extra=car, vox=0.0068, tris=3600, size=512)

# ---------------------------------------------------------------- terrarium
def caravan():
    """A tortoise that took 'mobile home' at its word."""
    W, L, Z0, Z1 = 0.235, 0.315, 0.098, 0.392
    def van(b):
        b.box((0, 0, (Z0 + Z1) / 2), (W, L, (Z1 - Z0) / 2), 0.085, 0.004, "van", "hips"); b.box((0, 0, 0.1), (W + 0.012, L + 0.01, 0.013), 0.011, 0.004, "floor", "hips"); b.ell((0, 0, 0.088), (0.2, 0.27, 0.036), 0.012, "plastron", "hips")
    def g(P, N, t):
        C = mix(full("#8fae5a", P), "#c3d68a", sstep(0.3, 0.7, noise(P, 12, 3)) * 0.45); q, _ = scales(P, 30, 3, 0.16); C = mix(C, "#56722f", q * 0.3); v = t.is_("van"); z = P[:, 2]; r = mix(full("#fff6e0", P), "#2fb7b0", sstep(0.2065, 0.2045, z)); r = mix(r, "#ff7a5a", sstep(0.008, 0.007, np.abs(z - 0.213))); r = mix(r, "#ffffff", sstep(0.33, 0.36, z) * 0.6); r = mix(r, "#d8c8a8", sstep(0.0035, 0.0015, np.abs(z - 0.334)) * 0.7); C = C + (r - C) * v[:, None]; C = mix(C, "#8a929c", t.is_("floor")); C = mix(C, "#d8c88a", t.is_("plastron") * 0.8); return mix(C, "#3a4a1c", mouth(P, [(0.34, 0.147), (0.38, 0.14), (0.452, 0.142)], 0.0036) * t.is_("head"))
    def home(m, b):
        wh = "#fffaf0"; gl = lambda P, N: mix(full("#8fdcf0", P), "#e8fbff", sstep(0.3, 0.6, np.sin((P[:, 1] + P[:, 0] + P[:, 2]) * 60)) * 0.8)
        def window(c, w, h, R, cur="#ff9a8a"): # frame, pane, two little curtains; R: x along the wall, y out of it
            q = lambda x, y, z: V(*c) + R @ V(x, y, z); m.add(rbox(c, (w + 0.009, 0.005, h + 0.009), 0.003, R), wh, "hips", tag="frame"); m.add(rbox(q(0, 0.0045, 0), (w, 0.003, h), 0.001, R), gl, "hips", tag="pane")
            for s in (1, -1): m.add(rbox(q(s * w * 0.72, 0.0075, h * 0.1), (w * 0.24, 0.002, h * 0.86), 0.001, R), cur, "hips", tag="curtain")
            m.add(rbox(q(0, 0.0085, h * 0.86), (w, 0.0024, h * 0.16), 0.001, R), cur, "hips", tag="curtain"); m.add(rbox(q(0, 0.006, -h - 0.012), (w + 0.014, 0.011, 0.0045), 0.002, R), wh, "hips", tag="sill")
        rt, lf = rot(0, 0, -90), rot(0, 0, 90); window((W - 0.002, -0.13, 0.283), 0.062, 0.042, rt); window((-W + 0.002, -0.105, 0.283), 0.07, 0.042, lf, "#ffd23f"); window((-W + 0.002, 0.115, 0.283), 0.05, 0.042, lf, "#ffd23f"); window((0, L - 0.002, 0.29), 0.1, 0.036, np.eye(3), "#8ad0ff"); window((0, -L + 0.002, 0.283), 0.09, 0.042, rot(0, 0, 180))
        # door with a round window, a knob and a step
        d = V(W, 0.1, 0.232); m.add(rbox(d, (0.056, 0.0055, 0.108), 0.004, rt), "#ff7a5a", "hips", tag="door"); m.add(xf(lathe([(0.0, 0.009), (0.019, 0.009), (0.019, 0.006), (0.0265, 0.0065), (0.0265, 0.0)], 18), d + V(0, 0, 0.045), aim((1, 0, 0))), lambda P, N: mix(full(wh, P), "#8fdcf0", sstep(0.0195, 0.0185, np.hypot(P[:, 1] - d[1], P[:, 2] - d[2] - 0.045))), "hips", tag="porthole"); m.add(sphere(d + V(0.01, 0.04, -0.015), 0.0072, 7, 9), "#ffd23f", "hips"); m.add(rbox((W + 0.03, 0.1, 0.106), (0.026, 0.045, 0.007), 0.003), "#8a929c", "hips", tag="step")
        # striped awning over door and window
        n = 11; y0, y1 = -0.215, 0.17
        for i in range(n):
            a = y0 + (y1 - y0) * i / n; e = y0 + (y1 - y0) * (i + 1) / n; mid = (a + e) / 2; hw = (e - a) / 2; col = "#ff5a5a" if i % 2 == 0 else "#ffffff"; R = rot(0, 24, 0); m.add(rbox((W + 0.044, mid, 0.352), (0.054, hw, 0.0035), 0.0, R), col, "hips", tag="awning"); m.add(xf(sphere((0, 0, 0), (0.0035, hw, 0.015), 7, 10), (W + 0.093, mid, 0.328)), col, "hips", tag="awning")
        # roof: hatch, dish, chimney with a hat
        m.add(rbox((-0.05, 0.09, Z1 + 0.006), (0.06, 0.06, 0.011), 0.005), "#d8dee4", "hips", tag="roof"); m.add(tube([(0.1, 0.17, Z1 - 0.01), (0.1, 0.17, Z1 + 0.05)], 0.013, 9), "#8a929c", "hips", tag="chimney"); m.add(xf(lathe([(0.024, 0), (0.0, 0.02), (0.0, 0), (0.024, 0)], 12), (0.1, 0.17, Z1 + 0.056)), "#5a626c", "hips", tag="chimney")
        o = V(0.03, -0.17, Z1 + 0.05); m.add(tube([(0.03, -0.17, Z1 - 0.01), tuple(o)], 0.006, 6), "#8a929c", "hips"); D = aim((0.35, -0.75, 0.6)); m.add(xf(lathe([(0.0, -0.004), (0.03, 0.002), (0.055, 0.018), (0.052, 0.02), (0.028, 0.007), (0.0, 0.003)], 20), o, D), "#f4f6f8", "hips", tag="dish"); m.add(tube([tuple(o), tuple(o + D @ V(0, 0, 0.042))], [0.003, 0.006], 6), "#5a626c", "hips")
        # fairy lights round the roof edge
        K = [(W * 0.99 * sx, y, 0.351) for sx, ys in ((-1, np.linspace(-0.25, 0.25, 8)), ) for y in ys]
        for i, p in enumerate(K): p, nn = b.snap(p); m.add(sphere(p + nn * 0.007, 0.0095, 7, 9), ["#ffe14a", "#ff6a8a", "#6af0a0", "#6ac8ff"][i % 4], "hips", glow=0.8, tag="light")
        m.add(tube([tuple(b.snap(p)[0] + V(-0.003, 0, 0.004 + 0.004 * (i % 2))) for i, p in enumerate(K)], 0.0024, 5), "#3a4048", "hips")
        for s in (1, -1): # wheel with its arch
            m.add(xf(lathe([(0.0, 0.02), (0.02, 0.02), (0.026, 0.016), (0.048, 0.02), (0.058, 0.012), (0.058, -0.014), (0.0, -0.014)], 22), (s * (W + 0.004), -0.02 - 0.015 * s, 0.078), rot(0, 90 * s, 0)), lambda P, N, s=s: mix(full("#26272e", P), "#e8edf2", sstep(0.03, 0.028, np.hypot(P[:, 1] + 0.02 + 0.015 * s, P[:, 2] - 0.078))), "hips", tag="wheel")
        for s in (1, -1): p, nn = b.snap((s * 0.16, -L, 0.165)); m.add(sphere(p, (0.017, 0.007, 0.012), 7, 10), "#ff3a3a", "hips", glow=0.5, tag="rear")
        m.add(rbox((0, -L - 0.002, 0.17), (0.042, 0.004, 0.017), 0.002), "#ffffff", "hips", tag="plate")
    return c_more.tortoise("CaravanTortoise", g, {"": None}, shellfn=van, extra=home)

def viking():
    """A bearded dragon that took the beard seriously."""
    m, b = dress(c_lizards, c_lizards.bearded, "VikingDragon"); m.pieces = [q for q in m.pieces if q["tag"] != "beardspike"]
    def coat(C, P, N, t):
        G = C.mean(1, keepdims=True); C = C * 0.45 + (G * hexc("#c8bfb4") * 1.25) * 0.55; y, z = P[:, 1], P[:, 2]; hd = t.is_("head", "brow"); C = mix(C, "#2f7fd0", hd * sstep(0.0085, 0.006, np.abs(y - 0.352)) * (z > 0.1) + hd * sstep(0.0085, 0.006, np.abs(y - 0.377)) * (z > 0.095)); return mix(C, "#8a5a30", t.is_("body", "neck") * sstep(0.1, 0.13, y) * 0.75)
    repaint(m, coat); st = "#aab4c0"; go = "#e8b23a"; rng = np.random.default_rng(5)
    # helmet: a dome with a band, rivets, a nose guard and two proper horns
    c = V(0, 0.232, 0.142); R = rot(-7, 0, 0); pr = [(0.0, 0.078), (0.022, 0.075), (0.046, 0.062), (0.064, 0.041), (0.074, 0.014), (0.075, 0.0), (0.069, 0.0), (0.0, 0.05)]; m.add(xf(lathe(pr, 26), c, R, (1.03, 0.86, 1)), lambda P, N: mix(full(st, P), "#7c8794", sstep(0.0065, 0.004, np.abs(P[:, 0]))), "head", tag="steel"); m.add(xf(torus((0, 0, 0.004), 0.0755, 0.0095, 30, 8), c, R, (1.03, 0.86, 1)), go, "head", tag="gold"); m.add(sphere(c + R @ V(0, 0, 0.08), 0.0115, 8, 10), go, "head", tag="gold")
    for i in range(12): a = i * math.pi / 6 + 0.26; m.add(sphere(c + R @ V(math.cos(a) * 0.0865, math.sin(a) * 0.0735, 0.005), 0.0052, 6, 8), "#fff0c0", "head")
    m.add(rbox(c + R @ V(0, 0.0725, -0.012), (0.0095, 0.0055, 0.026), 0.003, R), go, "head", tag="gold")
    for s in (1, -1):
        H = spline([(s * 0.066, 0.225, 0.17), (s * 0.115, 0.222, 0.183), (s * 0.147, 0.228, 0.222), (s * 0.146, 0.245, 0.272)], 7); m.add(tube(H, [0.0215, 0.02, 0.0165, 0.012, 0.0015], 10), lambda P, N: mix(mix(full("#fff2d0", P), "#c89a5a", sstep(0.24, 0.272, P[:, 2])), "#c8a870", sstep(0.5, 0.9, np.sin(P[:, 2] * 260 + np.abs(P[:, 0]) * 120)) * 0.35), "head", tag="horn"); m.add(tube(H[:3], 0.0245, 10), go, "head", tag="gold")
    # beard: a bush of locks under the chin, two plaits with rings, a moustache
    ha = "#d8602a"; h2 = "#f08a3a"
    for i in range(46):
        a = rng.uniform(-1.25, 1.25); u = rng.uniform(0, 1); o = V(math.sin(a) * 0.075, 0.262 + math.cos(a) * 0.075 * (0.6 + 0.5 * u), 0.084 - 0.022 * u); d = V(math.sin(a) * 0.5, 0.55 * math.cos(a) + 0.12, -0.62) * rng.uniform(0.05, 0.072); d[2] = max(d[2], 0.016 - o[2]); m.add(cone(o, o + d, rng.uniform(0.013, 0.018), 4, (math.sin(a) * 0.006, 0.01, 0.006)), h2 if i % 3 == 0 else ha, "head", tag="beard")
    for s in (1, -1):
        B = spline([(s * 0.03, 0.352, 0.08), (s * 0.052, 0.388, 0.055), (s * 0.074, 0.408, 0.03), (s * 0.092, 0.424, 0.018)], 4); n = len(B)
        for i, p in enumerate(B): m.add(sphere(p + V(0, 0, 0.0025 * (-1) ** i), 0.0145 * (1 - 0.42 * i / n), 7, 9), h2 if i % 2 else ha, "head", tag="beard")
        m.add(torus(B[-3], 0.0105, 0.0045, 12, 6, None, aim(B[-2] - B[-4])), go, "head", tag="gold"); m.add(cone(B[-1], B[-1] + V(s * 0.02, 0.016, -0.004), 0.01, 6), ha, "head", tag="beard"); m.add(tube(spline([(0, 0.415, 0.098), (s * 0.03, 0.402, 0.094), (s * 0.058, 0.37, 0.086), (s * 0.078, 0.35, 0.098)], 5), [0.0085, 0.0125, 0.0095, 0.0015], 7), ha, "head", tag="beard")
    # fur round the shoulders
    for i in range(56):
        a = rng.uniform(-1.9, 1.9); y = rng.uniform(0.1, 0.185); w = lerp(0.1, 0.066, (y - 0.09) / 0.09); q = V(math.sin(a) * w * 1.3, y, 0.085 + math.cos(a) * 0.1); m.add(thorn(b, q, rng.uniform(0.028, 0.044), 0.017, (math.sin(a) * 0.2, -0.9, 0.35), 4), ["#7a4e2c", "#94643a", "#5f3b20"][i % 3], ["chest", "neck"], tag="fur")
    m.add(sphere(b.snap((0.06, 0.18, 0.13))[0] + V(0.008, 0.012, 0.006), 0.0165, 8, 12), go, "chest", tag="gold")
    # round shield on the back
    o, n = b.snap((0, -0.045, 0.2)); R = aim(n + V(0.12, 0, 0)); o = o + n * 0.017
    def boards(P, N):
        q = (P - o) @ R; a = np.arctan2(q[:, 1], q[:, 0]); r = np.hypot(q[:, 0], q[:, 1]); C = full("#f4ead2", P); C = mix(C, "#c8303a", ((np.floor(a / (math.pi / 2)) % 2) == 0).astype(float)); C = mix(C, "#5a3a20", sstep(0.0035, 0.0015, np.abs(((q[:, 0] / 0.034) % 1) - 0.5) * 0.034) * 0.55); return mix(C, "#7a5230", sstep(0.1, 0.103, r))
    m.add(xf(lathe([(0.0, 0.017), (0.05, 0.014), (0.103, 0.004), (0.117, -0.002), (0.117, -0.009), (0.0, -0.006)], 32), o, R), boards, ["chest", "hips"], tag="shield"); m.add(xf(torus((0, 0, -0.003), 0.117, 0.0075, 34, 7), o, R), st, ["chest", "hips"], tag="steel"); m.add(xf(sphere((0, 0, 0.014), (0.031, 0.031, 0.022), 9, 16), o, R), st, ["chest", "hips"], tag="steel")
    for i in range(8): a = i * math.pi / 4 + 0.39; m.add(sphere(o + R @ V(math.cos(a) * 0.092, math.sin(a) * 0.092, 0.008), 0.006, 6, 8), go, ["chest", "hips"])
    return critter(m, {"": None})

# ---------------------------------------------------------------- vivarium
def lifeguard():
    """On duty at the pool: ring, whistle, sunglasses, no hurry whatsoever."""
    base = "#58b86a"; eo = (0.098, 0.18, 0.21); er = 0.05
    def mk(b):
        def g(P, N, t):
            x, y, z = P.T; C = mix(full(base, P), "#a6e07a", sstep(0.3, 0.75, fbm(P, 6, 5)) * 0.6); s, i = spots(P, 15, 9, 0.28); C = mix(C, "#2f8450", s * (i > 0.35) * sstep(0, 0.4, N[:, 2])); C = mix(C, "#fdf6d8", belly(N, -0.15, -0.55)); C = mix(C, "#1f5a34", c_more.smile(P, 0.112)); C = mix(C, "#ffffff", t.is_("body") * sstep(0.015, 0.011, np.abs(y - 0.258)) * sstep(0.35, 0.5, N[:, 2]) * sstep(0.046, 0.04, np.abs(x)))
            tr = np.clip(t.is_("body") * sstep(-0.095, -0.1, y) + t.is_("hleg") * sstep(-0.02, -0.03, y) * (z > 0.05), 0, 1); r = mix(full("#e8323a", P), "#ffffff", t.is_("hleg") * sstep(0.013, 0.01, np.abs(y + 0.045))); r = mix(r, "#ffffff", t.is_("body") * sstep(0.012, 0.009, np.abs(y + 0.112))); return C + (r - C) * tr[:, None]
        return g
    def duty(m, b):
        look = V(0.72, 0.66, 0.1); look /= np.linalg.norm(look); L = []
        for s in (1, -1): # sunglasses
            c = V(s * eo[0], eo[1], eo[2]) + look * V(s, 1, 1) * er * 0.92; R = aim(look * V(s, 1, 1)); L.append(c); m.add(xf(sphere((0, 0, 0), (0.047, 0.04, 0.012), 9, 18), c, R), lambda P, N, c=c: mix(full("#1a1a24", P), "#ff8a3a", sstep(-0.02, 0.036, P[:, 2] - c[2]) * 0.85), "head", tag="glass"); m.add(xf(torus((0, 0, -0.002), 0.0465, 0.0062, 22, 6, 0.0395), c, R), "#fffdf5", "head", tag="rim"); m.add(tube(spline([tuple(c + V(s * 0.034, -0.03, 0.006)), (s * 0.158, 0.17, 0.214), (s * 0.15, 0.09, 0.205)], 5), 0.006, 6), "#fffdf5", "head", tag="rim")
        m.add(tube(spline([tuple(L[0] + V(-0.034, 0.028, 0.004)), (0, 0.262, 0.235), tuple(L[1] + V(0.034, 0.028, 0.004))], 5), 0.007, 6), "#fffdf5", "head", tag="rim")
        for i, (x, dx) in enumerate(((-0.034, -0.02), (-0.018, 0.012), (0.0, -0.012), (0.018, 0.02), (0.034, 0.03), (0.008, 0.035), (-0.012, -0.03))): # surfer's hair
            o, n = b.snap((x, 0.15 + 0.012 * (i % 2), 0.3)); m.add(leaf([tuple(o - n * 0.006), tuple(o + V(dx * 0.4, 0.02, 0.045)), tuple(o + V(dx, 0.062, 0.052)), tuple(o + V(dx * 1.6, 0.092, 0.028))], 0.0155, 0.006, (0, -0.3, 1), 0.2, [0.7, 1.0, 0.85, 0.05]), "#ffd85a" if i % 2 else "#ffc23a", "head", tag="hair")
        S = []; tr = Body(); tr.parts = [p for p in b.parts if p["tag"] == "body"] # whistle on a red cord round the neck (not round the arms)
        for a in np.linspace(-2.75, 2.75, 29): p, n = tr.snap((math.sin(a) * 0.24, 0.1 + 0.11 * (1 - math.cos(a)) / 2, 0.15 + math.cos(a) * 0.2)); S.append(p + n * 0.004)
        k = V(0, 0.262, 0.034); m.add(tube(S, 0.0055, 6), "#e8323a", ["chest", "head"], tag="cord"); m.add(tube([tuple(S[0]), tuple(k + V(-0.004, 0, 0.014))], 0.0045, 5), "#e8323a", "chest", tag="cord"); m.add(tube([tuple(S[-1]), tuple(k + V(0.004, 0, 0.014))], 0.0045, 5), "#e8323a", "chest", tag="cord"); m.add(xf(lathe([(0.0, -0.012), (0.02, -0.012), (0.022, -0.008), (0.022, 0.008), (0.02, 0.012), (0.0, 0.012)], 16), k, rot(0, 90, 0)), "#ffd23f", "chest", tag="whistle"); m.add(rbox(k + V(0, 0.026, 0.0125), (0.0105, 0.022, 0.0065), 0.002), "#ffd23f", "chest", tag="whistle")
        o, n = b.snap((0, -0.1, 0.3)); R = aim(n + V(0.06, 0, 0)); o = o + n * 0.007; m.add(xf(torus((0, 0, 0), 0.088, 0.031, 34, 11), o, R), lambda P, N: mix(full("#ffffff", P), "#ff4a3a", sstep(0.36, 0.42, np.cos(np.arctan2(((P - o) @ R)[:, 1], ((P - o) @ R)[:, 0]) * 4))), ["hips", "chest"], tag="lifebuoy") # the ring on its back
        for i in range(4): a = i * math.pi / 2 + math.pi / 4; q = [o + R @ V(math.cos(a + d) * rr, math.sin(a + d) * rr, 0.006) for d, rr in ((-0.62, 0.118), (-0.3, 0.135), (0.0, 0.14), (0.3, 0.135), (0.62, 0.118))]; m.add(tube(spline([tuple(p) for p in q], 3), 0.0042, 5), "#c8a860", ["hips", "chest"], tag="rope")
    return c_more.frog("LifeguardFrog", 0.98, 1.0, mk, lambda b: {"": None}, {"iris": "#e8b84a", "ring": "#20160c", "size": 0.8, "lid": base}, pad=0.013, eyer=er, eo=eo, extra=duty)

def handbag():
    """A caiman with a handbag. Not the other way round."""
    m, b = dress(v_shore, v_shore.caiman, "HandbagCaiman")
    def coat(C, P, N, t):
        y, z = P[:, 1], P[:, 2]; C = C * hexc("#d4ecc0") * 1.08; C = mix(C, "#7fae6a", 0.35 * (1 - belly(N))); hd = t.is_("head"); C = mix(C, "#e01f4a", hd * mouth(P, [(0.2, 0.082), (0.24, 0.068), (0.29, 0.0655), (0.34, 0.06), (0.428, 0.061)], 0.0115) * (y > 0.255)); C = mix(C, "#ff8fa8", hd * sstep(0.024, 0.01, np.hypot(y - 0.222, z - 0.092)) * 0.6); return mix(C, "#7a5ae0", t.is_("brow") * sstep(0.12, 0.128, z) * 0.95)
    repaint(m, coat)
    for q in m.pieces:
        if q["tag"] == "armour": q["paint"] = "#5a7a48"
    for s in (1, -1): # eyelashes
        for i in range(4): a = -0.75 + i * 0.42; o = V(s * 0.0555, 0.247 + math.sin(a) * 0.013, 0.132); m.add(cone(o, o + V(s * 0.021, math.sin(a) * 0.022, 0.009), 0.0028, 5, (s * 0.002, 0, -0.003)), "#15121a", "head", tag="lash")
    for i in range(22): a = i * 2 * math.pi / 22; p, n = b.snap((math.sin(a) * 0.1, 0.166, 0.08 + math.cos(a) * 0.1)); m.add(sphere(p + n * 0.0065, 0.0092, 8, 10), "#fff6ee", ["neck", "chest"], tag="pearl")
    # a sun hat with a ribbon and a flower
    c, n = b.snap((0, 0.168, 0.2)); c = c + V(0, 0, 0.02); R = rot(17, -8, 0); st = lambda P, N: mix(full("#f6dfa2", P), "#d8b068", sstep(0.3, 0.8, np.sin(np.linalg.norm((P - c)[:, :2], axis=-1) * 620)) * 0.5)
    pr = [(0.0, 0.05), (0.024, 0.049), (0.042, 0.041), (0.049, 0.024), (0.0505, 0.006), (0.062, 0.002), (0.078, 0.0), (0.09, -0.005), (0.089, -0.009), (0.076, -0.005), (0.05, -0.004), (0.0, -0.004)]; m.add(xf(lathe(pr, 30), c, R), st, "head", tag="straw"); m.add(xf(lathe([(0.0515, 0.002), (0.0535, 0.004), (0.052, 0.02), (0.048, 0.019)], 26), c, R), "#ff5a8a", "head", tag="ribbon")
    f = c + R @ V(0.045, 0.034, 0.014)
    for i in range(5): a = i * 2 * math.pi / 5; m.add(xf(sphere((0.0125, 0, 0), (0.012, 0.0085, 0.004), 6, 9), f, aim((0.75, 0.62, 0.2)) @ rot(0, 0, math.degrees(a))), "#ffffff", "head", tag="flower")
    m.add(sphere(f + V(0.004, 0.003, 0.001), 0.0065, 7, 9), "#ffc83a", "head", tag="flower")
    # the handbag: cut from a holiday shirt
    B = V(0.215, 0.05, 0.044); m.bones.append(("case", "chest", V(0.215, 0.05, 0.05), V(0.215, 0.05, 0.1)))
    def shirt(P, N):
        C = full("#1fa8c4", P); q = np.stack([P[:, 1] + P[:, 0] * 0.6, P[:, 2]], -1)
        for k, (u, v, col) in enumerate(((0.155, 0.03, "#ff5a6a"), (0.205, 0.056, "#ffd23f"), (0.19, 0.018, "#ffffff"), (0.225, 0.03, "#ff5a6a"), (0.15, 0.064, "#ffffff"))):
            d = q - V(u, v); a = np.arctan2(d[:, 1], d[:, 0]); r = np.linalg.norm(d, axis=-1); C = mix(C, col, sstep(0.0165, 0.0145, r / (0.72 + 0.28 * np.cos(a * 5 + k)))); C = mix(C, "#ff8a1e" if col != "#ffd23f" else "#d8202e", sstep(0.004, 0.003, r))
        return C
    bm = rbox((0, 0, 0), (0.021, 0.058, 0.038), 0.008); P0, T0, N0 = bm; k = 1 - 0.2 * (P0[:, 2:3] / 0.038 * 0.5 + 0.5); P0 = P0 * np.hstack([k, k, np.ones_like(k)]); m.add((P0 + B, T0, N0), shirt, "case", tag="bag"); m.add(rbox(B + V(0, 0, 0.0285), (0.0205, 0.0505, 0.0125), 0.005), "#ff5a8a", "case", tag="flap"); m.add(sphere(B + V(0.021, 0, 0.0185), 0.0085, 8, 10), "#ffd23f", "case", tag="clasp")
    m.add(tube(spline([tuple(B + V(0, 0.036, 0.034)), tuple(B + V(0, 0.034, 0.066)), tuple(B + V(0, 0, 0.082)), tuple(B + V(0, -0.034, 0.066)), tuple(B + V(0, -0.036, 0.034))], 6), 0.0055, 7), "#ff5a8a", "case", tag="strap")
    for s in (1, -1): m.add(torus(B + V(0, s * 0.036, 0.04), 0.0075, 0.0026, 12, 6, None, rot(90, 0, 0)), "#ffd23f", "case", tag="clasp")
    return critter(m, {"": None})

ALL = [snorkel, taxi, caravan, viking, lifeguard, handbag]
