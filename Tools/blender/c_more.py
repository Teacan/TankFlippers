"""Chameleons, frogs, tortoises."""
from lizards import *

def chameleon(name, casque, paint, skins, crest="#d8efb0", iris="#e8c23a", extra=None, tex=512):
    b = Body(); gr = lambda s: [(0.0, 0.022 * s), (0.012, 0.018 * s)]
    st = [(-0.15, 0.2, 0.026, 0.045), (-0.08, 0.218, 0.038, 0.078), (0.0, 0.226, 0.045, 0.092), (0.08, 0.226, 0.04, 0.08), (0.145, 0.222, 0.031, 0.056)]
    b.bone("hips", None, (0, -0.01, 0.22), (0, -0.12, 0.205)); b.bone("chest", "hips", (0, -0.01, 0.22), (0, 0.12, 0.225)); b.bone("neck", "chest", (0, 0.12, 0.225), (0, 0.175, 0.23)); b.bone("head", "neck", (0, 0.185, 0.23), (0, 0.34, 0.215))
    loft(b, st, 0.03, "body", ["hips", "chest"]); loft(b, [(0.13, 0.226, 0.034, 0.05), (0.19, 0.232, 0.05, 0.05), (0.24, 0.232, 0.049, 0.046), (0.29, 0.222, 0.035, 0.034), (0.33, 0.214, 0.022, 0.021), (0.343, 0.212, 0.01, 0.01)], 0.03, "head", ["head"], 2.3)
    c = casque; loft(b, [(0.115, 0.27 + c, 0.006, 0.014), (0.15, 0.272 + c * 0.75, 0.014, 0.03 + c * 0.3), (0.2, 0.262 + c * 0.3, 0.024, 0.036 + c * 0.25), (0.26, 0.248, 0.02, 0.02)], 0.03, "casque", ["head"])
    b.chain([(0, 0.1, 0.225), (0, 0.17, 0.228)], [0.045, 0.042], 0.04, "neck", ["chest", "neck", "head"])
    th = np.linspace(0, 1, 40); an = -0.5 - th * 11.5; R = 0.098 * (1 - th * 0.86); sp = np.stack([0 * th, -0.36 - R * np.cos(an + 0.5) * -1, 0.13 + R * np.sin(an + 0.5) * -1 * -1], -1); ent = V(0, -0.262, 0.13)
    pts = [(0, -0.13, 0.195), (0, -0.19, 0.182), (0, -0.24, 0.158)] + [tuple(p) for p in sp[1:]]; C = spline(pts, 2); n = len(C); b.chain([tuple(p) for p in C], list(np.interp(np.linspace(0, 1, n), [0, 0.15, 0.5, 1], [0.034, 0.026, 0.017, 0.0065])), 0.008, "tail", ["hips"] + ["tail%d" % (i + 1) for i in range(8)]); ix = np.linspace(0, n - 1, 9).astype(int)
    for i in range(8): b.bone("tail%d" % (i + 1), "hips" if i == 0 else "tail%d" % i, tuple(C[ix[i]]), tuple(C[ix[i + 1]]))
    for nm, hip, knee, ank, par in (("f", (0.03, 0.085, 0.18), (0.085, 0.06, 0.125), (0.07, 0.1, 0.03), "chest"), ("h", (0.028, -0.1, 0.175), (0.09, -0.085, 0.125), (0.072, -0.12, 0.03), "hips")):
        n_ = nm + "leg*_"; b.bone(n_ + "1", par, hip, knee, True); b.bone(n_ + "2", n_ + "1", knee, ank, True); b.bone(n_ + "3", n_ + "2", ank, (ank[0], ank[1] + 0.03, 0.006), True)
        b.chain([hip, knee], [0.024, 0.016], 0.025, nm + "leg", n_ + "1", sym=True); b.chain([knee, ank], [0.016, 0.0125], 0.01, nm + "leg", n_ + "2", sym=True)
        for dx, dy, r in ((0.028, 0.012, 0.0125), (0.024, -0.012, 0.0115), (-0.024, 0.0, 0.0135)): b.chain([ank, (ank[0] + dx * 0.7, ank[1] + dy, 0.02), (ank[0] + dx * 1.05, ank[1] + dy * 1.4, 0.009)], [0.0125, r, r * 0.8], 0.007, nm + "foot", n_ + "3", sym=True)
    m = Model(name); m.body(b, paint(b), 0.0072, 6400, 1.3)
    # turret eyes: a cone of skin with a tiny window, each on its own bone so they swivel apart
    for s, n in ((1, "L"), (-1, "R")):
        e = V(s * 0.041, 0.245, 0.24); m.bones.append(("eye" + n, "head", e, e + V(s * 0.03, 0, 0)))
        def ep(P, N, e=e, s=s):
            d = P - e; d /= np.linalg.norm(d, axis=-1, keepdims=True); a = d @ (V(s, 0.32, 0.12) / np.linalg.norm(V(s, 0.32, 0.12))); C = m.pieces[0]["paint"](P, N, m.dummy) ; C = mix(C, crest, sstep(0.55, 0.62, a) * sstep(0.86, 0.8, a) * 0.55); C = mix(C, iris, sstep(0.875, 0.9, a)); return mix(C, "#0b0a0c", sstep(0.93, 0.945, a))
        class D: # stands in for the volume's part info
            is_ = staticmethod(lambda *t: 0.0 + ("head" in t)); d = staticmethod(lambda t: 9.0)
        m.dummy = D; m.add(sphere(e, (0.03, 0.033, 0.033), 12, 18), ep, "eye" + n, tag="turret"); 
    for i in range(15): # the crest, straight above the spine (not on the back of the helmet: that moves with the head)
        y = 0.115 - i * 0.021; p = V(0, y, 0.45)
        for _ in range(40): p[2] -= float(b.dist(p[None])[0]) * 0.8
        if p[2] < 0.326: m.add(thorn(b, tuple(p), 0.014 * (1 - 0.4 * abs(i - 5) / 10), 0.0062, (0, -0.4, 0.2), 5), crest, ["chest", "hips"], tag="crest")
    for i in range(7): y = 0.215 - i * 0.02; m.add(thorn(b, (0, y, 0.12), 0.013, 0.0056, (0, -0.2, -0.1), 5), crest, ["head", "neck", "chest"], tag="crest")
    m.bones.append(("tongue", "head", V(0, 0.32, 0.206), V(0, 0.36, 0.206))); m.add(tube([(0, 0.27, 0.207), (0, 0.3, 0.206), (0, 0.325, 0.206), (0, 0.332, 0.206)], [0.0055, 0.006, 0.0085, 0.004], 8), "#ff8fa8", "tongue", tag="tongue")
    if extra: extra(m, b)
    return critter(m, skins(b), tex)

def veiled():
    def paint(gr, li, br, ye):
        def mk(b):
            def g(P, N, t):
                y, z = P[:, 1], P[:, 2]; C = mix(full(gr, P), li, sstep(0.3, 0.7, fbm(P, 9, 3)) * 0.7); w = np.sin(y * 62 + 1.3 * np.sin(z * 26) + 1.2 * noise(P, 14, 4)); bd = (t.is_("body") if hasattr(t, "is_") else 0); C = mix(C, br, sstep(0.45, 0.75, w) * bd * 0.85); C = mix(C, ye, sstep(-0.35, -0.7, w) * bd * 0.75); s, i = spots(P, 40, 6, 0.27); C = mix(C, ye, s * 0.7 * (i > 0.4)); tl = t.is_("tail") * 1.0; an = np.arctan2(z - 0.13, y + 0.36); C = mix(C, br, tl * sstep(0.2, 0.6, np.sin(an * 7)) * 0.65)
                C = mix(C, ye, t.is_("casque") * sstep(0.2, 0.7, np.sin(z * 95 - y * 60)) * 0.7); C = mix(C, br, t.is_("casque") * sstep(0.4, 0.8, -np.sin(z * 95 - y * 60)) * 0.6); return mix(C, "#24401c", mouth(P, [(0.2, 0.213), (0.25, 0.206), (0.343, 0.207)], 0.0034) * t.is_("head"))
            return g
        return mk
    p = paint("#4fae3a", "#8fd24c", "#7a5a2a", "#f2d44a"); q = paint("#2fa8a0", "#8fe6d0", "#3a4a9a", "#fff2a0"); return chameleon("VeiledChameleon", 0.055, p, lambda b: {"": None, "turquoise": {"body": q(b)}})
def panther():
    def paint(a, c, r, w):
        def mk(b):
            def g(P, N, t):
                y, z = P[:, 1], P[:, 2]; C = mix(full(a, P), c, sstep(0.3, 0.75, fbm(P, 7, 13)) * 0.75); bd = t.is_("body", "tail"); v = np.sin(y * 48 + 1.1 * noise(P, 16, 4) + (z - 0.2) * 9); C = mix(C, r, sstep(0.35, 0.65, v) * bd * 0.9); C = mix(C, w, sstep(0.011, 0.007, np.abs(z - 0.246 - 0.008 * np.sin(y * 40))) * t.is_("body") * 0.95); s, i = spots(P, 46, 6, 0.25); C = mix(C, w, s * 0.6 * (i > 0.45)); hd = t.is_("head", "casque") * 1.0; C = mix(C, r, hd * sstep(0.35, 0.7, noise(P, 34, 9)) * 0.7); C = mix(C, w, sstep(0.006, 0.003, np.abs(z - 0.217 - (y - 0.25) * -0.05)) * hd * (y > 0.19) * (y < 0.33)); return mix(C, "#102a3a", mouth(P, [(0.2, 0.213), (0.25, 0.206), (0.343, 0.207)], 0.0034) * t.is_("head"))
            return g
        return mk
    p = paint("#1f9e8c", "#2fc6c0", "#e0402c", "#f6f2dc"); q = paint("#e8502a", "#ffa02a", "#c0182a", "#fff4c8"); return chameleon("PantherChameleon", 0.012, p, lambda b: {"": None, "sunset": {"body": q(b)}}, crest="#c8f0e4", iris="#f0a030")
def disco():
    def mk(b):
        def g(P, N, t):
            K = np.floor(P * 62 + 0.5); h = (K[:, 0] * 0.31 + K[:, 1] * 0.17 + K[:, 2] * 0.23) % 1.0; f = np.max(np.abs(P * 62 - K) * (np.abs(N) < 0.75), -1); a = np.stack([np.sin(6.283 * (h + o)) * 0.5 + 0.5 for o in (0, 0.33, 0.67)], -1); v = _h(K[:, 0], K[:, 1], K[:, 2], 5)[:, None]; C = 0.35 + 0.65 * a; C = C * (0.65 + 0.35 * v) + (v > 0.86) * 0.4; return mix(C, "#3a3a5a", sstep(0.42, 0.48, f) * 0.8)
        return g
    from tflib import _h as h_; globals()["_h"] = h_; return chameleon("DiscoChameleon", 0.05, mk, lambda b: {"": None}, crest="#ffffff", iris="#ff4ad0")

def frog(name, W, H, paint, skins, eye_, pad=0.0, fat=1.0, legs=1.0, extra=None, sm=0.0088, headw=1.0, eyer=0.05, look=(1, 0.35, 0.18), eo=(0.105, 0.17, 0.215), toes=3, slim=1.0, mouthz=0.115, tris=5200):
    """Sitting frog, snout at y = 0.33, hind end at -0.3."""
    b = Body(); b.bone("hips", None, (0, -0.02, 0.14 * H), (0, -0.24, 0.085 * H)); b.bone("chest", "hips", (0, -0.02, 0.14 * H), (0, 0.1, 0.15 * H)); b.bone("head", "chest", (0, 0.1, 0.15 * H), (0, 0.32, 0.13 * H))
    loft(b, [(-0.305, 0.06 * H, 0.012, 0.01), (-0.285, 0.065 * H, 0.055 * W, 0.036), (-0.2, 0.09 * H, 0.11 * W, 0.075 * H), (-0.07, 0.13 * H, 0.16 * W * fat, 0.11 * H), (0.06, 0.145 * H, 0.155 * W * fat, 0.115 * H), (0.16, 0.15 * H, 0.15 * W * headw, 0.105 * H), (0.25, 0.14 * H, 0.118 * W * headw, 0.078 * H), (0.31, 0.127 * H, 0.066 * W * headw, 0.05 * H), (0.334, 0.122 * H, 0.025 * W, 0.02)], 0.03, "body", ["hips", "chest", "head"])
    ex, ey, ez = eo; b.ell((ex * 0.93, ey - 0.004, ez - 0.012), (eyer * 1.12, eyer * 1.2, eyer * 1.05), 0.03, "brow", "head", sym=True); b.ell((ex * 1.1, ey + 0.006, ez + 0.004), (eyer, eyer * 1.02, eyer), 0.004, "sock", "head", cut=True, sym=True)
    q = 0.028 * slim; fw = 0.115 * W * fat; F = dict(ankle=(fw + 0.075, 0.165, 0.02)); b.bone("fleg*_1", "chest", (fw, 0.075, 0.1 * H), (fw + 0.075, 0.055, 0.075), True); b.bone("fleg*_2", "fleg*_1", (fw + 0.075, 0.055, 0.075), F["ankle"], True); b.bone("fleg*_3", "fleg*_2", F["ankle"], (fw + 0.08, 0.21, 0.006), True)
    b.chain([(fw, 0.075, 0.1 * H), (fw + 0.075, 0.055, 0.075)], [q * 1.25, q * 0.95], 0.03, "fleg", "fleg*_1", sym=True); b.chain([(fw + 0.075, 0.055, 0.075), F["ankle"]], [q * 0.95, q * 0.75], 0.012, "fleg", "fleg*_2", sym=True)
    hw = 0.085 * W; k = (hw + 0.13 * legs, 0.0, 0.105); a = (hw + 0.075 * legs, -0.22, 0.045); f0 = (hw + 0.12 * legs, -0.06, 0.018); b.bone("hleg*_1", "hips", (hw, -0.2, 0.085 * H), k, True); b.bone("hleg*_2", "hleg*_1", k, a, True); b.bone("hleg*_3", "hleg*_2", a, (hw + 0.15 * legs, 0.02, 0.008), True)
    b.chain([(hw, -0.2, 0.085 * H), k], [q * 1.75 * legs ** 0.5, q * 1.25], 0.03, "hleg", "hleg*_1", sym=True); b.chain([k, a], [q * 1.2, q * 0.85], 0.01, "hleg", "hleg*_2", sym=True); b.chain([a, f0], [q * 0.8, q * 0.6], 0.01, "hfoot", "hleg*_3", sym=True)
    for (cx, cy, cz), T, bn, tg in ((F["ankle"], [(0.045, 0.022), (0.03, 0.052), (0.002, 0.058), (-0.026, 0.04)], "fleg*_3", "ffoot"), (f0, [(0.075, 0.03), (0.066, 0.075), (0.036, 0.1), (0.0, 0.082)], "hleg*_3", "hfoot")):
        for dx, dy in T:
            e = (cx + dx, cy + dy, 0.0095); b.chain([(cx, cy, 0.018), (cx + dx * 0.6, cy + dy * 0.6, 0.014), e], [q * 0.42, 0.0098, 0.0085], 0.008, tg, bn, sym=True)
            if pad: b.ell((e[0], e[1], pad * 0.55), (pad, pad, pad * 0.55), 0.005, tg, bn, sym=True)
    m = Model(name); m.body(b, paint(b), sm, tris, 1.4)
    for s in (1, -1): c = (s * ex, ey, ez); m.add(sphere(c, eyer, 14, 20), eye(c, (look[0] * s, look[1], look[2]), **eye_), "head", tag="eye")
    if extra: extra(m, b)
    sk = skins(b)
    for v in sk.values(): # another skin colour needs another eyelid (and maybe another iris)
        if v and "lid" in v:
            e2 = dict(eye_, lid=v.pop("lid"), **({"iris": v.pop("iris")} if "iris" in v else {})); fs = [eye((s * ex, ey, ez), (look[0] * s, look[1], look[2]), **e2) for s in (1, -1)]; v["eye"] = lambda P, N, fs=fs: np.where(P[:, :1] > 0, fs[0](P, N), fs[1](P, N))
    return critter(m, sk)
def smile(P, z, y0=0.13, dip=0.02): y = P[:, 1]; t = np.clip((y - y0) / 0.2, 0, 1); return sstep(0.0065, 0.003, np.abs(P[:, 2] - (z - dip * np.sin(t * 2.6)))) * (y > y0)
def dartfrog():
    def paint(a, d, k):
        def mk(b):
            def g(P, N, t): C = mix(full(a, P), d, t.is_("fleg", "hleg", "ffoot", "hfoot") * 0.75 + sstep(-0.1, -0.7, N[:, 2]) * 0.6); s, i = spots(P, 15, 7, 0.37); s2, _ = spots(P, 27, 3, 0.25); C = mix(C, k, np.maximum(s, s2 * 0.95) * sstep(-0.35, 0.05, N[:, 2]) * (1 - t.is_("ffoot", "hfoot"))); return mix(C, k, smile(P, 0.112))
            return g
        return mk
    q = {"iris": "#16161f", "ring": "#101018", "size": 0.8, "pupil": "#08080c", "lid": "#2a80f0"}; p = paint("#2f8cff", "#1a4fd0", "#0a1030"); return frog("DartFrog", 0.92, 1.0, p, lambda b: {"": None, "golden": {"body": paint("#ffc81e", "#ffb000", "#e09000")(b), "lid": "#ffc81e"}, "strawberry": {"body": paint("#ff3b2a", "#2a5ae0", "#7a0a14")(b), "lid": "#ff3b2a"}}, q, pad=0.012, eyer=0.044, eo=(0.1, 0.18, 0.205), legs=0.95, slim=0.92)
def redeye():
    def paint(gr, li, bl, ye, og):
        def mk(b):
            def g(P, N, t):
                C = mix(full(gr, P), li, sstep(0.3, 0.75, fbm(P, 6, 3)) * 0.6); side = t.is_("body") * sstep(0.35, 0.05, N[:, 2]) * (P[:, 1] < 0.09) * (P[:, 1] > -0.2) * sstep(0.135, 0.12, P[:, 2]); st = sstep(0.1, 0.5, np.sin(P[:, 1] * 62 + P[:, 2] * 14)); C = mix(C, bl, side); C = mix(C, ye, side * st); C = mix(C, "#fdf8ea", belly(N, -0.35, -0.7) * t.is_("body")); C = mix(C, bl, t.is_("hleg") * sstep(0.2, -0.3, N[:, 2]) * 0.9); return mix(mix(C, og, t.is_("ffoot", "hfoot") * 1.0), "#1c5a2a", smile(P, 0.112))
            return g
        return mk
    return frog("RedEyedTreeFrog", 0.86, 1.0, paint("#4cc83c", "#8ee84c", "#2a4fd8", "#ffe24a", "#ff8a1e"), lambda b: {"": None, "moonlight": {"body": paint("#6f86e8", "#a8b8ff", "#3a2a9a", "#e8e0ff", "#ff9ad0")(b), "lid": "#6f86e8", "iris": "#ffd23a"}}, {"iris": "#e8181c", "ring": "#5a0a10", "slit": 0.7, "size": 0.86, "lid": "#4cc83c"}, pad=0.018, eyer=0.058, eo=(0.104, 0.18, 0.218), legs=1.08, slim=0.85)
def whites():
    def mk(b):
        def g(P, N, t): C = mix(full("#6fc2a0", P), "#a4dcae", sstep(0.3, 0.75, fbm(P, 5, 3)) * 0.7); s, i = spots(P, 24, 5, 0.18); C = mix(C, "#ffffff", s * (i > 0.5) * sstep(0.0, 0.4, N[:, 2])); C = mix(C, "#fbf4e2", belly(N, -0.2, -0.65)); return mix(C, "#2f6a58", smile(P, 0.122, 0.09, 0.026))
        return g
    def fat(m, b): pass
    return frog("WhitesTreeFrog", 1.12, 1.12, mk, lambda b: {"": None, "snowflake": {"body": (lambda P, N, t: mix(mk(b)(P, N, t), "#f4fbff", 0.55 + 0.3 * noise(P, 9, 2))), "lid": "#d4f0ec"}}, {"iris": "#e0bc48", "ring": "#2a2414", "slit": 0.75, "size": 0.8, "lid": "#78c8a4"}, pad=0.02, fat=1.12, eyer=0.046, eo=(0.115, 0.19, 0.228), headw=1.12, slim=1.15)
def pacman():
    def paint(gr, li, br, be):
        def mk(b):
            def g(P, N, t): C = mix(full(gr, P), li, sstep(0.3, 0.7, fbm(P, 6, 8)) * 0.7); s, i = spots(P, 9.5, 21, 0.42); e, _ = spots(P, 9.5, 21, 0.47); C = mix(C, be, e * 0.85 * sstep(-0.2, 0.1, N[:, 2])); C = mix(C, br, s * sstep(-0.2, 0.1, N[:, 2])); C = mix(C, be, belly(N, -0.15, -0.6)); return mix(C, "#3a1810", sstep(0.009, 0.005, np.abs(P[:, 2] - (0.14 - 0.02 * np.cos(P[:, 1] * 9)))) * (P[:, 1] > 0.05) * t.is_("body"))
            return g
        return mk
    def horns(m, b):
        for s in (1, -1): m.add(thorn(b, (s * 0.118, 0.13, 0.33), 0.036, 0.022, (s * 0.5, 0.1, 0.5), 8), "#a8c84a", "head", tag="horn")
    return frog("PacmanFrog", 1.42, 1.22, paint("#69b03a", "#a8d84a", "#a83a1e", "#fbf0c4"), lambda b: {"": None, "strawberry": {"body": paint("#ff9a6a", "#ffc07a", "#d8384a", "#fff4e0")(b), "horn": "#ffb080", "lid": "#ff9a6a"}, "samurai": {"body": paint("#2fa0b8", "#7fd8d8", "#3a3aa0", "#f4fbea")(b), "horn": "#7fd8d8", "lid": "#2fa0b8"}}, {"iris": "#e0a83a", "ring": "#2a1a0c", "size": 0.8, "slit": 0.35, "lid": "#7cc03c"}, eyer=0.045, eo=(0.108, 0.17, 0.282), headw=1.3, legs=0.72, slim=1.2, fat=1.12, look=(0.8, 0.45, 0.35))
def prince():
    base = "#58c04a"
    def mk(b):
        def g(P, N, t): C = mix(full(base, P), "#9ae05a", sstep(0.3, 0.7, fbm(P, 6, 5)) * 0.6); s, i = spots(P, 13, 9, 0.3); C = mix(C, "#2f8a3a", s * sstep(0, 0.4, N[:, 2])); C = mix(C, "#fff8d8", belly(N, -0.2, -0.6)); return mix(C, "#1c4a24", smile(P, 0.112))
        return g
    def royal(m, b):
        g = "#ffc93a"; c = V(0, 0.135, 0.262); a = np.linspace(0, 2 * np.pi, 21)[:-1]; m.add(xf(lathe([(0.052, -0.012), (0.056, -0.012), (0.058, 0.02), (0.05, 0.02), (0.048, -0.01)], 20), c), g, "head", tag="gold")
        for i in range(5): t = i * 2 * math.pi / 5 + math.pi / 2; o = c + V(math.cos(t) * 0.053, math.sin(t) * 0.053, 0.014); m.add(cone(o, o + V(math.cos(t) * 0.008, math.sin(t) * 0.008, 0.042), 0.017, 6), g, "head", tag="gold"); m.add(sphere(o + V(math.cos(t) * 0.01, math.sin(t) * 0.01, 0.045), 0.009, 7, 8), "#ff3a5a" if i % 2 else "#3aa0ff", "head")
        nu, nv = 15, 12; P = np.array([(u * (0.1 + 0.07 * v), 0.085 - v * 0.44, 0.42) for u in np.linspace(-1, 1, nu) for v in np.linspace(0, 1, nv)])
        for _ in range(26): P[:, 2] = np.maximum(P[:, 2] - np.maximum(b.dist(P) - 0.012, -0.02) * 0.8, 0.02 + 0.3 * np.maximum(0, -0.27 - P[:, 1]) * 0) # let it fall onto the back
        Z = P[:, 2].reshape(nu, nv)
        for _ in range(2): Z[:, 1:-1] = np.maximum(Z[:, 1:-1], (Z[:, :-2] + Z[:, 2:]) / 2); Z[1:-1] = np.maximum(Z[1:-1], (Z[:-2] + Z[2:]) / 2)
        for j in range(1, nv): Z[:, j] = np.maximum(Z[:, j], Z[:, j - 1] - 0.05)
        P[:, 2] = Z.ravel(); T = grid_tris(nu, nv); N1 = normals(P, T); up = N1[:, 2].mean() > 0; T1 = T if up else T[:, ::-1]; N1 = N1 if up else -N1; Q = P - N1 * 0.007
        m.add((np.vstack([P, Q]), np.vstack([T1, T1[:, ::-1] + len(P)]).astype(np.int32), np.vstack([N1, -N1])), lambda P, N: mix(full("#c4203a", P), "#fff4e0", sstep(-0.315, -0.32, P[:, 1])), ["chest", "hips"], tag="cape")
    return frog("FrogPrince", 0.95, 1.0, mk, lambda b: {"": None}, {"iris": "#ffb81e", "ring": "#2a1c08", "size": 0.8, "lid": "#58c04a"}, pad=0.013, eyer=0.052, extra=royal)

def scutes():
    c = [(0, y, 0.0) for y in (0.235, 0.12, 0.0, -0.12, -0.235)] + [(s * 0.17, y, 0) for y in (0.17, 0.055, -0.065, -0.18) for s in (1, -1)]; a = np.linspace(0, 2 * np.pi, 25)[:-1] + 0.13; rim = [(math.sin(t) * 0.31, math.cos(t) * 0.36, 1) for t in a]; return np.array(c + rim)
SC = scutes()
def shell(P):
    d = np.sqrt(((P[:, None, :2] - SC[None, :, :2]) * V(1.12, 1)) ** 2 @ np.ones(2)); o = np.sort(d, 1); return o[:, 0], o[:, 1] - o[:, 0], np.argmin(d, 1)
def tortoise(name, paint, skins, dome=1.0, longer=1.0, skin="#b8a060", eyec="#2a1c10", extra=None, shellfn=None):
    b = Body(); f = [(0.03, 0.02), (0.012, 0.034), (-0.012, 0.034), (-0.03, 0.022)]
    b.bone("hips", None, (0, 0.0, 0.14), (0, -0.2, 0.12)); b.bone("neck", "hips", (0, 0.2, 0.11), (0, 0.31, 0.15)); b.bone("head", "neck", (0, 0.31, 0.15), (0, 0.44, 0.165)); b.bone("tail1", "hips", (0, -0.28, 0.08), (0, -0.37, 0.05))
    if shellfn is None:
        b.ell((0, 0, 0.12), (0.245, 0.315 * longer, 0.2 * dome), 0.02, "shell", "hips"); b.ell((0, 0, 0.115), (0.29, 0.345 * longer, 0.045), 0.05, "rim", "hips"); b.box((0, 0, -0.1), (0.5, 0.5, 0.162), 0.002, 0.03, cut=True); b.ell((0, 0, 0.09), (0.2, 0.27 * longer, 0.036), 0.012, "plastron", "hips")
        def bump(P): q = P.reshape(-1, 3); d, e, i = shell(q); z = q[:, 2] > 0.1; return ((sstep(0.035, 0.0, e) * 0.011 - sstep(0.1, 0.0, d) * 0.006) * z * (np.linalg.norm(q[:, :2] / V(0.3, 0.36), axis=-1) < 1.05) * (np.abs(q[:, 0]) < 0.32) * (q[:, 1] < 0.36)).reshape(P.shape[:-1])
        b.noise = bump
    else: shellfn(b)
    b.chain([(0, 0.17, 0.115), (0, 0.3, 0.145), (0, 0.33, 0.155)], [0.07, 0.052, 0.05], 0.015, "neck", ["neck"]); loft(b, [(0.29, 0.155, 0.045, 0.043), (0.345, 0.166, 0.062, 0.054), (0.395, 0.163, 0.057, 0.05), (0.435, 0.152, 0.036, 0.034), (0.452, 0.147, 0.015, 0.015)], 0.02, "head", ["head"], 2.2); b.chain([(0, -0.27, 0.085), (0, -0.38, 0.05)], [0.034, 0.012], 0.01, "tail", ["tail1"]); b.ell((0.05, 0.375, 0.182), (0.0165, 0.018, 0.0165), 0.003, "sock", "head", cut=True, sym=True)
    for nm, hip, knee, ank in (("f", (0.14, 0.17, 0.11), (0.215, 0.215, 0.085), (0.225, 0.24, 0.035)), ("h", (0.13, -0.19, 0.105), (0.2, -0.225, 0.08), (0.205, -0.245, 0.035))):
        n = nm + "leg*_"; b.bone(n + "1", "hips", hip, knee, True); b.bone(n + "2", n + "1", knee, ank, True); b.bone(n + "3", n + "2", ank, (ank[0], ank[1] + 0.03, 0.006), True); b.chain([hip, knee], [0.062, 0.05], 0.02, nm + "leg", n + "1", sym=True); b.chain([knee, ank], [0.05, 0.04], 0.012, nm + "leg", n + "2", sym=True); b.ell((ank[0], ank[1] + 0.006, 0.026), (0.046, 0.05, 0.028), 0.012, nm + "foot", n + "3", sym=True)
    m = Model(name); m.body(b, paint, 0.0092, 6400, 1.0); eyes(m, (0.046, 0.375, 0.181), 0.0175, (1, 0.42, 0.18), eyec, size=0.8, ring="#120c08")
    for nm, ax, ay in (("f", 0.225, 0.24), ("h", 0.205, -0.245)):
        for dx, dy in f:
            for s, S in ((1, "L"), (-1, "R")): m.add(cone((s * (ax + dx), ay + 0.012 + dy, 0.016), (s * (ax + dx * 1.35), ay + 0.018 + dy * 1.6, 0.003), 0.0095, 6), "#e8dcc0", nm + "leg%s_3" % S, tag="claw")
    if extra: extra(m, b)
    return critter(m, skins)
def tort_paint(sh, dk, li, sk, spot=None, face=None):
    def g(P, N, t):
        S = t.is_("shell", "rim") * (P[:, 2] > 0.085); d, e, i = shell(P); C = mix(full(sk, P), li, sstep(0.3, 0.7, noise(P, 12, 3)) * 0.35); q, _ = scales(P, 30, 3, 0.16); C = mix(C, dk, q * 0.3); r = mix(full(sh, P), dk, sstep(0.05, 0.085, d) * 0.85); r = mix(r, li, sstep(0.05, 0.02, d) * 0.6); r = mix(r, dk, sstep(0.35, 0.8, np.sin(d * 170)) * 0.25); r = mix(r, dk, sstep(0.014, 0.006, e)); C = C + (r - C) * S[:, None]; C = mix(C, li, t.is_("plastron") * 0.7)
        if spot: s, k = spots(P, 26, 5, 0.33); C = mix(C, spot, s * t.is_("fleg", "ffoot", "head", "hleg"))
        if face: C = mix(C, face, t.is_("head") * sstep(0.38, 0.42, P[:, 1]) * 0.9)
        return mix(C, "#2a1a10", mouth(P, [(0.34, 0.147), (0.38, 0.14), (0.452, 0.142)], 0.0036) * t.is_("head"))
    return g
def hermann(): return tortoise("HermannsTortoise", tort_paint("#d9a93c", "#4a3418", "#f4d77a", "#b39a5a"), {"": None, "ivory": {"body": tort_paint("#fff0c8", "#d8b880", "#fffaf0", "#f0dcc0")}})
def redfoot(): return tortoise("RedFootedTortoise", tort_paint("#e8a030", "#1c1818", "#ffc85a", "#2e2826", "#e8342a", "#ffb03a"), {"": None}, 0.95, 1.06)
def pancake():
    H = [0.075, 0.115, 0.155, 0.195]
    def sh(b):
        for i, z in enumerate(H): b.ell((0.012 * (-1) ** i, 0.01 * (i % 2), z), (0.292 - i * 0.012, 0.315 - i * 0.012, 0.0265), 0.002, "cake", "hips")
        b.box((0, 0, -0.1), (0.5, 0.5, 0.15), 0.002, 0.01, cut=True); b.ell((0, 0, 0.219), (0.17, 0.19, 0.012), 0.004, "syrup", "hips")
        for a, l in ((0.3, 0.09), (1.25, 0.13), (2.2, 0.07), (3.3, 0.12), (4.2, 0.08), (5.3, 0.14)): x, y = math.sin(a), math.cos(a); b.chain([(x * 0.15, y * 0.17, 0.221), (x * 0.255, y * 0.275, 0.212), (x * 0.285, y * 0.306, 0.2 - l * 0.35), (x * 0.29, y * 0.311, 0.2 - l)], [0.026, 0.022, 0.016, 0.019], 0.02, "syrup", "hips")
    def g(P, N, t):
        C = mix(full("#a8bc6a", P), "#c8d88a", sstep(0.3, 0.7, noise(P, 12, 3)) * 0.4); q, _ = scales(P, 30, 3, 0.16); C = mix(C, "#6a7a3a", q * 0.25); k = t.is_("cake"); r = mix(full("#f2c474", P), "#c47a34", sstep(0.35, 0.6, np.abs(N[:, 2])) * 0.85); C = C + (r - C) * k[:, None]; C = mix(C, "#8a3f12", t.is_("syrup") * 0.95); return mix(C, "#3a4a1c", mouth(P, [(0.34, 0.147), (0.38, 0.14), (0.452, 0.142)], 0.0036) * t.is_("head"))
    def butter(m, b): m.add(rbox((0.01, 0.0, 0.246), (0.05, 0.05, 0.02), 0.008, rot(4, -5, 25)), "#ffe98a", "hips", tag="butter")
    return tortoise("PancakeTortoise", g, {"": None}, shellfn=sh, extra=butter)
ALL = [veiled, panther, disco, dartfrog, redeye, whites, pacman, prince, hermann, redfoot, pancake]
