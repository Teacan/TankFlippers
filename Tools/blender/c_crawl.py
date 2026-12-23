"""Snakes, tarantula, scorpion, mantis, snail, two more geckos and the silly ones."""
from lizards import *
from tflib import _h
import c_leopard

# ---------------------------------------------------------------- snakes: modelled straight, 18 bones, the game bends them
def snake(name, L, r, head, paint, skins, eyec, tris=2800, nb=18, tail=0.3, snout=None, vox=0.009, tongue="#2a1420", sup=2.2, extra=None, taper=0.5):
    """L = length, r = thickest radius, head = (length, width, height)."""
    b = Body(); hl, hw, hh = head; y1 = L / 2; y0 = -L / 2; neck = y1 - hl; b.rings = (y0 + 0.02, neck, 0.038)
    st = [(y0, r * 0.3, 0.003, 0.003), (y0 + L * tail * 0.25, r * 0.4, r * 0.3, r * 0.3), (y0 + L * tail, r * 0.72, r * 0.76, r * 0.74), (y0 + L * 0.52, r * 0.97, r, r * 0.97), (y0 + L * 0.7, r * 0.92, r * 0.94, r * 0.92), (neck - r * 1.2, r * 0.7, r * taper * 1.15, r * taper * 1.12), (neck, r * 0.7, r * taper, r * taper * 0.95)]
    hz = r * 0.72; hs = [(neck, hz, r * taper, r * taper * 0.95), (neck + hl * 0.32, hz + hh * 0.1, hw, hh), (neck + hl * 0.62, hz + hh * 0.08, hw * 0.86, hh * 0.92), (neck + hl * 0.88, hz - hh * 0.02, hw * 0.56, hh * 0.66), (y1 - 0.004, hz - hh * 0.05, hw * 0.3, hh * 0.38), (y1 + 0.004, hz - hh * 0.05, hw * 0.12, hh * 0.15)]
    bl = (neck - y0) / nb; nm = []
    for i in range(nb): n = "s%d" % (i + 1); ya, yb = neck - i * bl, neck - (i + 1) * bl; b.bone(n, "s%d" % i if i else None, (0, ya, hz), (0, yb, r * 0.75)); nm.append(n)
    b.bone("head", "s1", (0, neck + 0.005, hz), (0, y1, hz)); loft(b, st, 0.02, "body", nm); loft(b, hs, 0.03, "head", ["head"], sup)
    if snout: b.ell((0, y1 - 0.004, hz + hh * 0.28), snout, 0.012, "snout", "head")
    ex, ey, ez = hw * 0.76, neck + hl * 0.62, hz + hh * 0.42; er = eyec.pop("r"); b.ell((ex * 1.08, ey, ez), (er * 0.95,) * 3, 0.003, "sock", "head", cut=True, sym=True)
    m = Model(name); info = dict(neck=neck, y0=y0, y1=y1, hz=hz, hh=hh, hw=hw, hl=hl, r=r); m.body(b, paint(info), vox, tris, 1.4); eyes(m, (ex, ey, ez), er, (1, 0.38, 0.14), **eyec)
    m.bones.append(("tongue", "head", V(0, y1 - 0.03, hz - hh * 0.2), V(0, y1 + 0.05, hz - hh * 0.2))); z = hz - hh * 0.24; m.add(tube([(0, y1 - 0.045, z), (0, y1, z), (0, y1 + 0.026, z)], [0.006, 0.006, 0.0055], 6, 0.5), tongue, "tongue")
    for s in (1, -1): m.add(tube(spline([(0, y1 + 0.02, z), (s * 0.006, y1 + 0.036, z), (s * 0.02, y1 + 0.052, z + 0.004)], 3), [0.0055, 0.0045, 0.0018], 5, 0.5), tongue, "tongue")
    if extra: extra(m, b, info)
    return critter(m, skins(info))
def lips(P, i, dz=-0.2): y = P[:, 1]; t = np.clip((y - i["neck"]) / i["hl"], 0, 1); return sstep(0.0042, 0.002, np.abs(P[:, 2] - (i["hz"] + i["hh"] * (dz - 0.1 * np.sin(t * 3.0) + 0.16 * (t < 0.3) * (0.3 - t) / 0.3)))) * (t > 0.14)
def around(P, i): return np.arctan2(P[:, 0], P[:, 2] - i["r"] * 0.9) # 0 = spine, +-pi = belly

def ballpython():
    def paint(dk, tan, bel, wht=None, spot=1.0):
        def mk(i):
            def g(P, N, t):
                a = around(P, i); y = P[:, 1]; C = mix(full(dk, P), "#000000", sstep(0.3, 0.7, noise(P, 16, 2)) * 0.12); s = np.full(len(P), 9.0); sd = (P[:, 0] > 0) * 0.5; n0 = np.floor(y / 0.105 + sd)
                for o in (-1, 0, 1): n = n0 + o; h1 = _h(n.astype(np.int64), (sd * 2).astype(np.int64), 0 * n.astype(np.int64), 5); h2 = _h(n.astype(np.int64), (sd * 2).astype(np.int64), 0 * n.astype(np.int64), 9); s = np.minimum(s, np.hypot((y - (n + 0.5 - sd + (h1 - 0.5) * 0.35) * 0.105) / (0.034 + 0.016 * h2), (np.abs(a) - 1.15 - 0.3 * (h2 - 0.5)) / (0.62 + 0.2 * h1)))
                bl = sstep(1.0, 0.86, s); C = mix(C, tan, bl); C = mix(C, dk, sstep(0.36, 0.26, s) * spot)
                m = np.floor(y / 0.15); w = np.full(len(P), 9.0)
                for o in (-1, 0, 1): q = m + o; h3 = _h(q.astype(np.int64), 0 * q.astype(np.int64), 0 * q.astype(np.int64), 21); w = np.minimum(w, np.hypot((y - (q + 0.5 + (h3 - 0.5) * 0.4) * 0.15) / (0.03 + 0.03 * h3), a / 0.36))
                C = mix(C, tan, sstep(1.0, 0.8, w) * 0.9); hd = t.is_("head"); C = C + (full(dk, P) - C) * hd[:, None]; C = mix(C, tan, hd * sstep(0.0085, 0.005, np.abs(P[:, 2] - i["hz"] - i["hh"] * 0.42)) * (np.abs(P[:, 0]) > i["hw"] * 0.35)); C = mix(C, bel, belly(N, -0.35, -0.6)); C = mix(C, bel, hd * sstep(-0.1, -0.35, (P[:, 2] - i["hz"]) / i["hh"]))
                if wht: w = sstep(0.46, 0.5, noise(P * V(0, 1, 0), 3.2, 11)) * (1 - hd) * sstep(i["neck"] - 0.12, i["neck"] - 0.2, y); C = mix(C, wht, w)
                q, k = scales(P * V(1, 0.8, 1), 55, 3, 0.16); return mix(C * (0.95 + 0.1 * k)[:, None], "#1a120c", np.maximum(q * 0.18, lips(P, i) * hd * 0.85))
            return g
        return mk
    return snake("BallPython", 1.5, 0.082, (0.17, 0.062, 0.045), paint("#3a2618", "#c89a5a", "#f2e6cc"), lambda i: {"": None, "banana": {"body": paint("#d8a8b8", "#ffd84a", "#fff8e6", spot=0.5)(i)}, "pied": {"body": paint("#3a2618", "#d89a50", "#ffffff", "#fdfaf4")(i)}}, dict(r=0.0165, iris="#3a2a1a", ring="#1a100a", size=0.85, slit=0.5), taper=0.52)
def cornsnake():
    def paint(og, sad, ed, bel, bk):
        def mk(i):
            def g(P, N, t):
                a = np.abs(around(P, i)); y = P[:, 1]; C = mix(full(og, P), "#ffffff", sstep(0.4, 0.8, noise(P, 10, 5)) * 0.12); p = (y * 11.5) % 1.0 - 0.5; q = np.hypot(p / 0.36, a / 1.0); C = mix(C, ed, sstep(1.12, 1.04, q)); C = mix(C, sad, sstep(0.9, 0.82, q)); p2 = (y * 11.5 + 0.5) % 1.0 - 0.5; q2 = np.hypot(p2 / 0.2, (a - 1.35) / 0.34); C = mix(C, ed, sstep(1.2, 1.05, q2)); C = mix(C, sad, sstep(0.85, 0.75, q2)); hd = t.is_("head"); C = C + (full(og, P) - C) * hd[:, None]
                yy = (y - i["neck"]) / i["hl"]; ax = np.abs(P[:, 0]) / i["hw"]; C = mix(C, sad, hd * sstep(0.12, 0.08, np.abs(ax - np.clip(0.85 - yy * 1.1, 0, 1))) * (N[:, 2] > 0.2)); bw = belly(N, -0.45, -0.65) * (1 - hd); C = mix(C, bel, np.maximum(bw, belly(N) * hd)); C = mix(C, bk, bw * (np.sin(y * 105) * np.sign(P[:, 0]) > 0.1) * 0.9); q, k = scales(P * V(1, 0.8, 1), 62, 3, 0.16); return mix(C * (0.95 + 0.1 * k)[:, None], "#3a120a", np.maximum(q * 0.14, lips(P, i) * hd * 0.8))
            return g
        return mk
    return snake("CornSnake", 1.62, 0.052, (0.14, 0.044, 0.036), paint("#f0843a", "#c8301e", "#2a1210", "#fff4e2", "#2a1c1c"), lambda i: {"": None, "snow": {"body": paint("#fff0ee", "#ffc4c0", "#ffdcd6", "#ffffff", "#ffe4d8")(i)}, "ghost": {"body": paint("#b8a8a0", "#8a6a68", "#4a3c40", "#f4ece8", "#6a5c60")(i)}}, dict(r=0.0135, iris="#e0602a", ring="#2a0c08", size=0.72), taper=0.66, vox=0.0075)
def hognose():
    def paint(tan, br, dk, bel):
        def mk(i):
            def g(P, N, t):
                a = np.abs(around(P, i)); y = P[:, 1]; C = mix(full(tan, P), "#fff2d8", sstep(0.4, 0.8, noise(P, 12, 5)) * 0.25); p = (y * 13) % 1.0 - 0.5; q = np.hypot(p / 0.33, a / 0.72); C = mix(C, dk, sstep(1.15, 1.05, q)); C = mix(C, br, sstep(0.95, 0.85, q)); p2 = (y * 13 + 0.5) % 1.0 - 0.5; q2 = np.hypot(p2 / 0.2, (a - 1.15) / 0.24); C = mix(C, br, sstep(1.1, 0.95, q2)); hd = t.is_("head", "snout"); C = C + (full(tan, P) - C) * hd[:, None]; yy = (y - i["neck"]) / i["hl"]; ax = np.abs(P[:, 0]) / i["hw"]
                C = mix(C, br, hd * np.maximum(sstep(0.1, 0.06, np.abs(yy - 0.62 - 0.1 * ax)) * (N[:, 2] > 0.1), sstep(0.16, 0.1, np.abs(ax - 0.7 + yy * 0.5)) * (yy < 0.5) * (N[:, 2] > -0.1))); C = mix(C, bel, belly(N, -0.35, -0.6)); q, k = scales(P * V(1, 0.8, 1), 52, 3, 0.18); return mix(C * (0.94 + 0.12 * k)[:, None], "#2a1a10", np.maximum(q * 0.2, lips(P, i) * hd * 0.85))
            return g
        return mk
    return snake("HognoseSnake", 1.05, 0.066, (0.13, 0.055, 0.042), paint("#d8b684", "#8a5c34", "#4a2e1a", "#f6ead0"), lambda i: {"": None, "lavender": {"body": paint("#e4d4ec", "#a884c4", "#6a4a8a", "#fff6ff")(i)}}, dict(r=0.0165, iris="#7a5228", ring="#1a0e08", size=0.78), snout=(0.016, 0.02, 0.016), taper=0.72)
def treepython():
    def paint(gr, li, wh, bel):
        def mk(i):
            def g(P, N, t):
                a = np.abs(around(P, i)); y = P[:, 1]; C = mix(full(gr, P), li, sstep(0.35, 0.7, noise(P, 9, 5)) * 0.35 + sstep(1.0, 1.9, a) * 0.5); yy = y / 0.055; n = np.floor(yy).astype(np.int64); k = _h(n, 0 * n, 0 * n, 8); s = sstep(1.0, 0.8, np.hypot((yy - n - 0.5) / (0.16 + 0.26 * k), a / (0.16 + 0.2 * k))); C = mix(C, wh, s); s2, k2 = spots(P, 30, 6, 0.22); C = mix(C, wh, s2 * (k2 > 0.6) * sstep(1.9, 1.4, a)); C = mix(C, bel, belly(N, -0.5, -0.7)); q, k = scales(P * V(1, 0.8, 1), 58, 3, 0.18); hd = t.is_("head"); return mix(C * (0.95 + 0.1 * k)[:, None], "#123a1a" if gr[1] != "f" else "#7a5a10", np.maximum(q * 0.2, lips(P, i) * hd * 0.85))
            return g
        return mk
    return snake("GreenTreePython", 1.5, 0.063, (0.18, 0.062, 0.05), paint("#3fbf3a", "#a4e04a", "#fbfff0", "#f2f0a0"), lambda i: {"": None, "canary": {"body": paint("#ffd22a", "#ffe97a", "#8a3a1a", "#fff6c8")(i)}, "blue": {"body": paint("#2f7ae0", "#5fd0e8", "#f4fcff", "#d8f4ff")(i)}}, dict(r=0.0155, iris="#d8d0a0", ring="#2a2a14", size=0.84, slit=0.8), taper=0.5)
def baguette():
    def mk(i):
        def g(P, N, t):
            y = P[:, 1]; a = around(P, i); C = mix(full("#d8923f", P), "#b8641f", sstep(0.35, 0.75, fbm(P, 9, 3)) * 0.7); C = mix(C, "#f4cf8a", belly(N, -0.1, -0.6)); u = (y * 7.5 + a * 0.32) % 1.0 - 0.5; cut = sstep(1.0, 0.8, np.hypot(u / 0.23, a / 0.95)) * (y < i["neck"] - 0.05) * (y > i["y0"] + 0.1); C = mix(C, "#8a4214", sstep(1.0, 0.85, np.hypot(u / 0.3, a / 1.08)) * (y < i["neck"] - 0.05) * (y > i["y0"] + 0.1) * 0.8); C = mix(C, "#ffe9bd", cut); C = mix(C, "#fff8ea", sstep(0.62, 0.72, noise(P, 13, 21)) * sstep(0.2, 0.7, N[:, 2]) * 0.55); return mix(C, "#4a2008", lips(P, i) * t.is_("head"))
        return g
    def beret(m, b, i):
        c, n = b.snap((0.008, i["neck"] + i["hl"] * 0.36, i["hz"] + i["hh"] * 1.3)); m.add(xf(sphere((0, 0, 0), (0.056, 0.056, 0.021), 10, 18), c + V(0.01, 0, 0.012), rot(0, 14, 0)), "#c8202e", "head", tag="beret"); m.add(xf(lathe([(0.034, 0), (0.037, 0.004), (0.034, 0.011)], 16), c - V(0, 0, 0.003), rot(0, 8, 0)), "#8a1420", "head"); m.add(tube([(0.012, c[1], c[2] + 0.03), (0.014, c[1], c[2] + 0.046)], [0.0045, 0.004], 6), "#c8202e", "head")
        for s in (1, -1): m.add(tube(spline([(0, i["y1"] - 0.012, i["hz"] + 0.004), (s * 0.02, i["y1"] - 0.016, i["hz"] - 0.002), (s * 0.044, i["y1"] - 0.03, i["hz"] + 0.012)], 4), [0.0065, 0.0062, 0.0015], 6), "#2a1810", "head")
    return snake("BaguettePython", 1.36, 0.078, (0.15, 0.058, 0.048), mk, lambda i: {"": None}, dict(r=0.0185, iris="#3a2410", ring="#fff6e4", white="#fff6e4", size=0.6), extra=beret, taper=0.7)

# ---------------------------------------------------------------- geckos with other clothes
def gecko(name, scale_, head, tail, paint, skins, eye_, pads=0.016, extra=None, tris=6000, fr=None):
    b = Body(); F5 = [(0.05, -0.012), (0.056, 0.02), (0.038, 0.048), (0.008, 0.058), (-0.022, 0.044)]; H5 = [(0.056, -0.028), (0.066, 0.006), (0.054, 0.036), (0.026, 0.054), (-0.006, 0.05)]; w = scale_
    f = dict(hip=(0.045 * w, 0.12, 0.07), knee=(0.13 * w, 0.09, 0.09), ankle=(0.15 * w, 0.155, 0.02), r=(0.032, 0.023, 0.017), toes=F5, tr=0.0075, pad=pads); h = dict(hip=(0.045 * w, -0.11, 0.065), knee=(0.14 * w, -0.07, 0.095), ankle=(0.155 * w, -0.15, 0.022), r=(0.04, 0.027, 0.019), toes=H5, tr=0.0075, pad=pads)
    lizard(b, [(-0.17, 0.062, 0.042 * w, 0.036), (-0.09, 0.07, 0.07 * w, 0.05), (0.02, 0.074, 0.077 * w, 0.055), (0.11, 0.076, 0.062 * w, 0.05), (0.18, 0.086, 0.045 * w, 0.042)], head, tail, f, h, 6); e, er = eye_.pop("at"), eye_.pop("r")
    b.ell((e[0] * 0.94, e[1] - 0.005, e[2] + 0.01), (er * 1.1, er * 1.3, er), 0.02, "brow", "head", sym=True); b.ell((e[0] * 1.11, e[1], e[2] + 0.002), (er * 0.95, er * 1.06, er * 0.97), 0.003, "sock", "head", cut=True, sym=True)
    if fr: fr(b)
    m = Model(name); m.body(b, paint, 0.0088, tris, 1.3); eyes(m, e, er, (1, 0.38, 0.12), **eye_)
    if extra: extra(m, b)
    return critter(m, skins)
def tokay():
    def paint(bl, sp, li, dk):
        def g(P, N, t): C = mix(full(bl, P), li, sstep(0.3, 0.75, fbm(P, 7, 3)) * 0.5); s, i = spots(P, 21, 6, 0.36); s2, _ = spots(P, 34, 2, 0.27); C = mix(C, li, s2 * 0.9 * sstep(-0.3, 0.1, N[:, 2])); C = mix(C, sp, s * sstep(-0.35, 0.05, N[:, 2]) * (1 - t.is_("ffoot", "hfoot"))); C = mix(C, dk, t.is_("tail") * sstep(0.25, 0.6, np.sin(P[:, 1] * 40)) * 0.6); C = mix(C, "#eceade", belly(N)); return mix(C, "#1a2430", mouth(P, [(0.24, 0.1), (0.28, 0.086), (0.33, 0.08), (0.44, 0.083)], 0.0052))
        return g
    return gecko("TokayGecko", 1.12, [(0.18, 0.096, 0.056, 0.048), (0.24, 0.112, 0.1, 0.064), (0.3, 0.11, 0.098, 0.062), (0.365, 0.1, 0.07, 0.05), (0.425, 0.09, 0.045, 0.036), (0.445, 0.087, 0.02, 0.016)], [(-0.56, 0.018, 0.005, 0.005), (-0.46, 0.024, 0.019, 0.017), (-0.33, 0.042, 0.033, 0.03), (-0.16, 0.06, 0.042, 0.038)],
                 paint("#7f9fc4", "#f0642a", "#c4d8ea", "#3a4a6a"), {"": None, "powder": {"body": paint("#3fa8d8", "#fff2d8", "#a8e4f4", "#1c5a8a")}}, dict(at=(0.074, 0.308, 0.13), r=0.028, iris="#e8c03a", slit=0.85, size=0.88, gold="#8a5a14"))
def leaftail():
    def paint(a, c, d):
        def g(P, N, t):
            y = P[:, 1]; ax = np.abs(P[:, 0]); C = mix(full(a, P), c, sstep(0.35, 0.7, fbm(P, 9, 7)) * 0.8); C = mix(C, d, sstep(0.55, 0.7, fbm(P, 16, 3)) * 0.6 * sstep(-0.3, 0.2, N[:, 2])); lf = t.is_("leaf"); v = np.minimum(np.abs(ax), np.abs(((-y - ax * 0.7) * 22) % 1 - 0.5) / 22 * 0.8); C = mix(C, d, lf * sstep(0.0042, 0.002, v) * 0.85); s, _ = spots(P, 24, 4, 0.22); C = mix(C, d, lf * s * 0.5); C = mix(C, d, sstep(0.004, 0.002, ax) * t.is_("body", "neck") * (N[:, 2] > 0.3) * 0.7); C = mix(C, c, belly(N) * 0.6); return mix(C, "#2a1810", mouth(P, [(0.24, 0.09), (0.28, 0.079), (0.33, 0.074), (0.425, 0.077)]))
        return g
    def leaf_(b):
        Y = [-0.52, -0.5, -0.44, -0.36, -0.28, -0.21, -0.17]; W = [0.012, 0.03, 0.062, 0.078, 0.066, 0.03, 0.02]
        def fn(P): y = P[..., 1]; w = interp(y, Y, W) * (1 + 0.16 * np.sign(np.sin(y * 95)) * sstep(0.3, 0.9, np.abs(np.sin(y * 95)))); z = 0.045 + 0.02 * np.sin((y + 0.17) * 9); q = np.maximum(np.abs(P[..., 0]) - w, 0); o = np.maximum(np.maximum(Y[0] - y, y - Y[-1]), 0); return np.sqrt(q * q + (P[..., 2] - z) ** 2 + o * o) - 0.0085
        b.fn(fn, (-0.1, -0.54, 0.0), (0.1, -0.15, 0.08), 0.015, "leaf", ["tail1", "tail2", "tail3", "tail4", "tail5"])
        for s in (1, -1): b.ell((s * 0.066, 0.292, 0.158), (0.008, 0.011, 0.022), 0.012, "horn", "head")
    return gecko("LeafTailedGecko", 0.96, [(0.18, 0.094, 0.05, 0.042), (0.235, 0.108, 0.082, 0.055), (0.29, 0.106, 0.086, 0.052), (0.35, 0.095, 0.06, 0.04), (0.41, 0.084, 0.036, 0.028), (0.43, 0.081, 0.016, 0.013)], [(-0.5, 0.045, 0.004, 0.006), (-0.36, 0.048, 0.008, 0.012), (-0.22, 0.055, 0.02, 0.022), (-0.16, 0.06, 0.036, 0.034)],
                 paint("#a8693a", "#dba25c", "#5a3020"), {"": None, "autumn": {"body": paint("#d8482a", "#f8a83a", "#7a1c18")}}, dict(at=(0.068, 0.298, 0.121), r=0.0285, iris="#e0903a", slit=0.85, size=0.9, gold="#a83a1a"), fr=leaf_)
def business():
    def g(P, N, t):
        y = P[:, 1]; ax = np.abs(P[:, 0]); C = mix(full("#f2b43c", P), "#f8d670", sstep(0.35, 0.65, fbm(P, 7, 4))); s, _ = spots(P, 26, 5, 0.33); C = mix(C, "#4a2e22", s * sstep(-0.3, 0.1, N[:, 2]) * t.is_("head", "brow", "tail")); C = mix(C, "#fdf3e4", belly(N) * t.is_("head", "tail")); su = t.is_("body", "neck", "fleg", "hleg") * sstep(-0.19, -0.185, y) * sstep(0.205, 0.2, y); suit = mix(full("#26324a", P), "#4a5c80", sstep(0.93, 0.98, np.sin(P[:, 0] * 420)) * 0.7 * t.is_("body")); C = C + (suit - C) * su[:, None]
        cu = t.is_("fleg", "hleg") * sstep(0.034, 0.03, np.abs(P[:, 2] - 0.045) + 0.022) ; C = mix(C, "#ffffff", cu); C = mix(C, "#ffffff", t.is_("body", "neck") * sstep(-0.45, -0.6, N[:, 2]) * su); C = mix(C, "#ffffff", sstep(0.011, 0.009, np.abs(y - 0.196)) * t.is_("body", "neck", "head")); return mix(C, "#4a2a1a", mouth(P, [(0.24, 0.09), (0.28, 0.079), (0.33, 0.074), (0.425, 0.077)]))
    def office(m, b):
        kn, _ = b.snap((0, 0.2, 0.02)); z0 = kn[2]; m.add(xf(rbox((0, 0, 0), (0.014, 0.011, 0.012), 0.005), (0, 0.202, z0)), "#d8202e", ["neck", "chest"], tag="tie"); P0 = [(0, 0.204, z0), (0, 0.21, z0 - 0.02), (0, 0.222, 0.012), (0, 0.262, 0.005), (0, 0.285, 0.005)]; m.add(tube(spline(P0, 4), [0.009, 0.014, 0.018, 0.021, 0.003], 8, 0.25, up=(1, 0, 0)) if False else leaf(P0, 0.024, 0.004, (0, -0.4, 1), 0.0, [0.4, 0.62, 0.8, 0.98, 0.95, 0.0]), "#d8202e", "chest", tag="tie")
        for s in (1, -1): c = V(s * 0.079, 0.302, 0.123); R = rot(0, 0, -s * 70); m.add(xf(lathe([(0.03, -0.004), (0.0345, 0), (0.03, 0.004), (0.0268, 0), (0.03, -0.004)], 22), c + V(s * 0.012, 0.004, 0), R @ rot(90, 0, 0)), "#1c1c22", "head", tag="glasses")
        m.add(tube(spline([(0.066, 0.333, 0.133), (0.03, 0.345, 0.14), (0, 0.349, 0.14), (-0.03, 0.345, 0.14), (-0.066, 0.333, 0.133)], 4), 0.0048, 6), "#1c1c22", "head", tag="glasses"); c, n = b.snap((0, 0.262, 0.25)); m.add(xf(lathe([(0.0, 0.052), (0.02, 0.05), (0.036, 0.04), (0.042, 0.022), (0.043, 0.006), (0.066, 0.003), (0.068, -0.002), (0.05, -0.006), (0.0, -0.006)], 22), c + V(0, 0, 0.004), rot(-8, 6, 0)), lambda P, N: mix(full("#2a2a32", P), "#d8202e", sstep(0.006, 0.005, np.abs((P - c) @ V(0, 0, 1) - 0.018)) * (np.linalg.norm((P - c)[:, :2], axis=-1) < 0.05)), "head", tag="hat")
        m.bones.append(("case", "chest", V(0.215, 0.03, 0.05), V(0.215, 0.03, 0.09))); m.add(rbox((0.215, 0.03, 0.036), (0.014, 0.05, 0.034), 0.006), "#7a4a24", "case"); m.add(tube(spline([(0.215, 0.012, 0.07), (0.215, 0.014, 0.084), (0.215, 0.046, 0.084), (0.215, 0.048, 0.07)], 3), 0.0042, 6), "#3a2414", "case"); m.add(rbox((0.23, 0.03, 0.05), (0.002, 0.007, 0.006), 0.001), "#f0c84a", "case")
    return gecko("BusinessGecko", 1.0, [(0.18, 0.094, 0.05, 0.042), (0.235, 0.108, 0.088, 0.058), (0.29, 0.106, 0.09, 0.056), (0.35, 0.095, 0.064, 0.043), (0.41, 0.084, 0.04, 0.03), (0.43, 0.081, 0.018, 0.014)], [(-0.52, 0.02, 0.004, 0.004), (-0.46, 0.024, 0.018, 0.017), (-0.37, 0.034, 0.044, 0.036), (-0.28, 0.045, 0.052, 0.042), (-0.2, 0.055, 0.042, 0.037), (-0.16, 0.06, 0.042, 0.038)], g, {"": None}, dict(at=(0.07, 0.298, 0.122), r=0.027, iris="#c9c2a6", slit=0.7, size=0.86), pads=0, extra=office)

# ---------------------------------------------------------------- many legs
def legset(b, legs, r, par="body", tag="leg", k=(0.012, 0.008), bend=None):
    """legs = [(name, root, knee, ankle, foot)] for the right side, mirrored: three bones each."""
    for n, a, p, q, f in legs:
        b.bone(n + "*_1", par, a, p, True); b.bone(n + "*_2", n + "*_1", p, q, True); b.bone(n + "*_3", n + "*_2", q, f, True)
        b.chain([a, p], [r[0], r[1]], k[0], tag, n + "*_1", sym=True); b.chain([p, q], [r[1], r[2]], k[1], tag, n + "*_2", sym=True); b.chain([q, f], [r[2], r[3]], k[1], tag, n + "*_3", sym=True)
def tarantula():
    b = Body(); b.bone("body", None, (0, 0.0, 0.1), (0, 0.13, 0.1)); b.bone("abd", "body", (0, -0.02, 0.11), (0, -0.24, 0.13)); b.ell((0, 0.055, 0.1), (0.082, 0.1, 0.05), 0.02, "ceph", "body"); b.ell((0, 0.11, 0.115), (0.04, 0.04, 0.032), 0.03, "ceph", "body"); b.ell((0, -0.155, 0.125), (0.115, 0.15, 0.098), 0.025, "abd", "abd"); b.chain([(0.022, 0.14, 0.1), (0.026, 0.175, 0.075)], [0.027, 0.018], 0.012, "chel", "body", sym=True)
    L = []
    for i, (yaw, ln) in enumerate(((58, 1.0), (22, 0.93), (-14, 0.93), (-50, 1.05))):
        a = math.radians(yaw); d = V(math.cos(a), math.sin(a), 0); o = V(0.06 * math.cos(a), 0.055 + 0.075 * math.sin(a), 0.092); L.append(("leg%d" % (i + 1), tuple(o), tuple(o + d * 0.13 * ln + V(0, 0, 0.09)), tuple(o + d * 0.255 * ln + V(0, 0, 0.025)), tuple(o + d * 0.345 * ln + V(0, 0, -0.083))))
    legset(b, L, (0.026, 0.029, 0.023, 0.016)); P_ = [("palp", (0.03, 0.135, 0.092), (0.066, 0.195, 0.13), (0.062, 0.235, 0.075), (0.056, 0.255, 0.012))]; legset(b, P_, (0.017, 0.019, 0.016, 0.012), tag="palp"); m = Model("RedkneeTarantula")
    def paint(bk, kn, rim, fu):
        def g(P, N, t):
            C = mix(full(bk, P), fu, sstep(0.4, 0.75, noise(P * V(1, 1, 1), 30, 3)) * 0.35); rk = np.zeros(len(P))
            for n, a, p, q, f in L + P_:
                a, p, q, f = map(V, (a, p, q, f)); A = np.abs(P) * V(1, 0, 0) + P * V(0, 1, 1); d = np.linalg.norm(A - p, axis=-1); rk = np.maximum(rk, sstep(0.05, 0.04, d)); d2 = np.linalg.norm(A - q, axis=-1); rk = np.maximum(rk, sstep(0.034, 0.028, d2)); rk = np.maximum(rk, sstep(0.016, 0.01, np.abs(np.linalg.norm(A - (q * 0.4 + f * 0.6), axis=-1) - 0.0)) * 0.7)
            C = mix(C, kn, rk * t.is_("leg", "palp")); ce = t.is_("ceph"); rr = np.hypot(P[:, 0] / 0.082, (P[:, 1] - 0.055) / 0.1); C = mix(C, rim, ce * sstep(0.74, 0.84, rr)); st = sstep(0.3, 0.8, noise(np.stack([np.arctan2(P[:, 0], P[:, 1] + 0.155) * 4, 0 * P[:, 0], P[:, 2] * 5], -1), 3.2, 8)); return mix(C, fu, t.is_("abd") * st * 0.5)
        return g
    m.body(b, paint("#2a1f1e", "#f0702a", "#d8a878", "#6a4a40"), 0.0085, 8200, 1.4); ek = dict(iris="#16161c", ring="#0c0c10", size=0.9)
    for s in (1, -1):
        for x, y, z, r in ((0.017, 0.142, 0.147, 0.0145), (0.038, 0.13, 0.143, 0.0095), (0.016, 0.122, 0.16, 0.0075), (0.034, 0.114, 0.156, 0.007)): c = (s * x, y, z); m.add(sphere(c, r, 9, 12), eye(c, (s * 0.35, 1, 0.35), **ek), "body", tag="eye")
        m.add(cone((s * 0.026, 0.178, 0.072), (s * 0.02, 0.17, 0.034), 0.0095, 7, (0, 0.008, 0)), "#120c0c", "body"); m.add(cone((s * 0.018, -0.292, 0.12), (s * 0.026, -0.325, 0.112), 0.009, 6), "#4a342c", "abd")
    return critter(m, {"": None, "cobalt": {"body": paint("#1c2a6a", "#3f7af0", "#8ab0ff", "#3a5ac8")}, "greenbottle": {"body": paint("#1a5a5a", "#ff8a2a", "#3fd0b0", "#e8602a")}})
def scorpion():
    b = Body(); b.bone("body", None, (0, -0.02, 0.06), (0, 0.14, 0.06)); b.ell((0, 0.09, 0.062), (0.062, 0.062, 0.034), 0.012, "ceph", "body"); T = [(0, -0.2, 0.062), (0, -0.265, 0.092), (0, -0.315, 0.145), (0, -0.33, 0.215), (0, -0.3, 0.28), (0, -0.24, 0.318), (0, -0.175, 0.316)]
    for i in range(6): y = 0.035 - i * 0.043; w = 0.07 - abs(i - 1.8) * 0.0065; b.ell((0, y, 0.062), (w, 0.0275, 0.036 - abs(i - 2) * 0.002), 0.004, "seg", "body")
    par = "body"
    for i in range(6): n = "tail%d" % (i + 1); b.bone(n, par, T[i], T[i + 1]); par = n; a, c = V(*T[i]), V(*T[i + 1]); r = 0.0275 - i * 0.0012; b.chain([tuple(a + (c - a) * 0.22), tuple(a + (c - a) * 0.8)], [r, r * 1.08], 0.005, "tail", n) if i < 5 else b.ell(tuple((a + c) / 2), (0.027, 0.036, 0.027), 0.005, "tail", n)
    L = []
    for i, (yaw, ln) in enumerate(((38, 0.9), (8, 0.98), (-22, 1.05), (-50, 1.15))): a = math.radians(yaw); d = V(math.cos(a), math.sin(a), 0); o = V(0.05, 0.085 - i * 0.036, 0.052); L.append(("leg%d" % (i + 1), tuple(o), tuple(o + d * 0.085 * ln + V(0, 0, 0.055)), tuple(o + d * 0.15 * ln + V(0, 0, 0.018)), tuple(o + d * 0.19 * ln + V(0, 0, -0.044))))
    legset(b, L, (0.0165, 0.016, 0.0125, 0.008)); b.bone("arm*_1", "body", (0.045, 0.13, 0.06), (0.125, 0.18, 0.075), True); b.bone("arm*_2", "arm*_1", (0.125, 0.18, 0.075), (0.13, 0.255, 0.07), True); b.bone("claw*", "arm*_2", (0.13, 0.255, 0.07), (0.1, 0.42, 0.065), True); b.bone("nip*", "claw*", (0.09, 0.335, 0.065), (0.07, 0.42, 0.062), True)
    b.chain([(0.045, 0.13, 0.06), (0.125, 0.18, 0.075)], [0.019, 0.023], 0.01, "arm", "arm*_1", sym=True); b.chain([(0.125, 0.18, 0.075), (0.13, 0.25, 0.07)], [0.023, 0.026], 0.006, "arm", "arm*_2", sym=True); b.ell((0.124, 0.308, 0.068), (0.048, 0.06, 0.034), 0.012, "claw", "claw*", sym=True); b.chain([(0.148, 0.345, 0.066), (0.15, 0.395, 0.064), (0.124, 0.438, 0.062)], [0.022, 0.017, 0.006], 0.012, "claw", "claw*", sym=True); b.chain([(0.092, 0.345, 0.066), (0.08, 0.392, 0.064), (0.098, 0.43, 0.062)], [0.018, 0.013, 0.005], 0.005, "claw", "nip*", sym=True); m = Model("EmperorScorpion")
    def paint(bk, sh, tip):
        def g(P, N, t): C = mix(full(bk, P), sh, sstep(0.35, 0.95, N[:, 2]) * 0.55); C = mix(C, sh, sstep(0.45, 0.8, noise(P, 26, 4)) * 0.18); s, _ = spots(P, 48, 7, 0.24); C = mix(C, sh, s * t.is_("claw") * 0.6); return mix(C, tip, t.is_("leg") * sstep(0.05, 0.015, P[:, 2]) * 0.7)
        return g
    m.body(b, paint("#171c26", "#3f5470", "#8a5a3a"), 0.0078, 8000, 1.2); a = V(0, -0.172, 0.316); m.add(tube(spline([a, a + V(0, 0.035, -0.004), a + V(0, 0.058, -0.026), a + V(0, 0.062, -0.052)], 4), [0.017, 0.013, 0.008, 0.001], 8), "#a8481e", "tail6", tag="sting")
    for s in (1, -1): c = (s * 0.0135, 0.118, 0.094); m.add(sphere(c, 0.0115, 9, 12), eye(c, (s * 0.5, 0.8, 0.5), iris="#0c0c10", ring="#0c0c10", size=0.9), "body", tag="eye")
    return critter(m, {"": None, "uv": {"body": paint("#12b8c8", "#9affe8", "#e8fff4"), "sting": "#eaffd0"}, "desert": {"body": paint("#c8923a", "#f4d488", "#7a4a1c"), "sting": "#5a2c14"}})
def mantis():
    b = Body(); b.bone("body", None, (0, -0.02, 0.15), (0, 0.03, 0.16)); b.bone("thorax", "body", (0, 0.03, 0.16), (0, 0.1, 0.3)); b.bone("head", "thorax", (0, 0.1, 0.31), (0, 0.135, 0.33)); b.bone("abd", "body", (0, -0.02, 0.15), (0, -0.24, 0.22)); b.chain([(0, -0.01, 0.15), (0, 0.045, 0.2), (0, 0.1, 0.3)], [0.03, 0.024, 0.02], 0.02, "thorax", ["body", "thorax"]); b.curve([(0, -0.03, 0.15), (0, -0.12, 0.155), (0, -0.2, 0.2), (0, -0.225, 0.262)], [0.034, 0.055, 0.045, 0.01], 6, k=0.02, tag="abd", bones="abd", flat=(0, 1.35))
    b.ell((0, 0.115, 0.335), (0.044, 0.026, 0.028), 0.012, "head", "head"); b.ell((0, 0.124, 0.312), (0.016, 0.018, 0.02), 0.02, "head", "head"); b.chain([(0, 0.112, 0.35), (0, 0.112, 0.378)], [0.012, 0.004], 0.012, "head", "head"); b.ell((0, 0.075, 0.262), (0.05, 0.012, 0.034), 0.015, "shield", "thorax", rot(35, 0, 0))
    b.bone("arm*_1", "thorax", (0.02, 0.095, 0.27), (0.06, 0.15, 0.2), True); b.bone("arm*_2", "arm*_1", (0.06, 0.15, 0.2), (0.055, 0.235, 0.29), True); b.bone("arm*_3", "arm*_2", (0.055, 0.235, 0.29), (0.05, 0.225, 0.19), True); b.chain([(0.02, 0.095, 0.27), (0.06, 0.15, 0.2)], [0.014, 0.012], 0.008, "arm", "arm*_1", sym=True); b.chain([(0.06, 0.15, 0.2), (0.057, 0.19, 0.245), (0.055, 0.235, 0.29)], [0.014, 0.024, 0.012], 0.006, "arm", "arm*_2", sym=True); b.chain([(0.055, 0.235, 0.29), (0.053, 0.24, 0.24), (0.05, 0.222, 0.185)], [0.012, 0.012, 0.005], 0.004, "arm", "arm*_3", sym=True)
    L = [("leg1", (0.018, 0.015, 0.14), (0.135, 0.08, 0.2), (0.185, 0.105, 0.09), (0.205, 0.12, 0.008)), ("leg2", (0.018, -0.025, 0.14), (0.13, -0.09, 0.21), (0.185, -0.13, 0.09), (0.21, -0.15, 0.008))]; legset(b, L, (0.011, 0.012, 0.01, 0.0075), tag="leg")
    for n, a, p, q, f in L: a, p = V(*a), V(*p); c = a * 0.35 + p * 0.65; dd = p - a; yaw = math.degrees(math.atan2(dd[1], dd[0])); b.ell(tuple(c - V(0, 0, 0.012)), (0.044, 0.007, 0.034), 0.006, "petal", n + "*_1", rot(0, -22, yaw), sym=True)
    m = Model("OrchidMantis")
    def paint(wh, pk, ye, dp):
        def g(P, N, t): C = mix(full(wh, P), pk, sstep(0.35, 0.75, fbm(P, 9, 3)) * 0.65); C = mix(C, pk, t.is_("petal") * sstep(0.0, 0.03, 0.02 - np.abs(P[:, 2] - 0.17)) * 0.6 + t.is_("arm") * 0.35); C = mix(C, dp, t.is_("abd") * sstep(0.25, 0.75, np.sin((P[:, 1] - P[:, 2]) * 95)) * 0.5); C = mix(C, ye, t.is_("shield") * 0.45 + t.is_("head") * 0.3); return mix(C, dp, t.is_("leg") * sstep(0.03, 0.01, P[:, 2]) * 0.8 + sstep(0.0035, 0.0018, np.abs(P[:, 2] - 0.303 - 14 * P[:, 0] ** 2)) * t.is_("head") * (N[:, 1] > 0.2) * 0.9)
        return g
    m.body(b, paint("#fff6f6", "#ffb4d2", "#ffe9a0", "#e0609a"), 0.0068, 7600, 1.3)
    for s in (1, -1): c = (s * 0.043, 0.122, 0.345); m.add(sphere(c, (0.0205, 0.0215, 0.027), 12, 16), eye(c, (s * 0.35, 1, 0.1), iris="#e878b4", ring="#ffd6ea", white="#ffd6ea", size=0.92, pupil="#2a1024"), "head", tag="eye"); m.add(tube(spline([(s * 0.01, 0.132, 0.362), (s * 0.035, 0.16, 0.41), (s * 0.07, 0.16, 0.44)], 4), [0.0045, 0.0038, 0.002], 5), "#e0609a", "head")
    return critter(m, {"": None, "leafgreen": {"body": paint("#b4e47a", "#6fc04a", "#e8f4a0", "#2f7a34")}})
def snail():
    b = Body(); B_ = ["foot1", "foot2", "foot3", "foot4"]; Y = [0.3, 0.13, -0.04, -0.2, -0.36]; b.bone("root", None, (0, 0, 0.05), (0, 0.05, 0.05)); par = "root"
    for i in range(4): b.bone(B_[i], "root" if i in (0, 1) else B_[i - 1], (0, Y[i + 1] if i < 1 else Y[i], 0.035), (0, Y[i] if i < 1 else Y[i + 1], 0.035))
    loft(b, [(-0.4, 0.012, 0.012, 0.01), (-0.33, 0.022, 0.045, 0.02), (-0.15, 0.034, 0.075, 0.034), (0.06, 0.042, 0.08, 0.042), (0.2, 0.052, 0.068, 0.05), (0.29, 0.066, 0.052, 0.05), (0.325, 0.066, 0.03, 0.032)], 0.02, "foot", B_); b.ell((0, -0.02, 0.028), (0.105, 0.31, 0.022), 0.02, "skirt", B_)
    b.bone("stalk*_1", "foot1", (0.022, 0.29, 0.1), (0.042, 0.33, 0.165), True); b.bone("stalk*_2", "stalk*_1", (0.042, 0.33, 0.165), (0.055, 0.352, 0.225), True); b.chain([(0.022, 0.285, 0.095), (0.042, 0.33, 0.165)], [0.017, 0.0115], 0.02, "stalk", "stalk*_1", sym=True); b.chain([(0.042, 0.33, 0.165), (0.055, 0.352, 0.222)], [0.0115, 0.0105], 0.005, "stalk", "stalk*_2", sym=True); b.chain([(0.02, 0.32, 0.055), (0.032, 0.36, 0.04)], [0.013, 0.008], 0.012, "stalk", "foot1", sym=True)
    # shell: a coil that winds up to the side
    b.bone("shell", "root", (0, 0.0, 0.08), (0, -0.05, 0.28)); th = np.linspace(0, 1, 46); an = th * 2 * math.pi * 2.9; g_ = 0.165 * np.exp(-th * 2.5); CX = 0.035 - 0.2 * (1 - np.exp(-th * 2.2)) + 0.03; cx, cy, cz = 0, -0.055, 0.225; R0 = np.stack([CX, cy + np.cos(an + 0.6) * g_ * 0.86, cz - np.sin(an + 0.6 + math.pi) * g_ * -0.86 * -1 * -1], -1); rr = np.maximum(g_ * 0.79, 0.014); b.chain([tuple(p) for p in R0], list(rr), 0.004, "shell", "shell"); m = Model("GiantSnail")
    def paint(sk, sh, st, li):
        def g(P, N, t):
            C = mix(full(sk, P), li, sstep(0.35, 0.7, noise(P, 22, 5)) * 0.35); q, k = scales(P, 34, 2, 0.2); C = mix(C, "#2a1c14", q * 0.22 * t.is_("foot", "skirt", "stalk")); d = np.linalg.norm(P[:, None] - R0[None], axis=-1) - rr; i = np.argmin(d, 1); L_ = np.cumsum(np.r_[0, np.linalg.norm(np.diff(R0, axis=0), axis=-1)])[i] + (P[:, 0] - R0[i, 0]) * 0.3; f = 70 / (0.35 + rr[i] * 6); C2 = mix(full(sh, P), li, sstep(0.3, 0.7, noise(P, 14, 9)) * 0.5); C2 = mix(C2, st, sstep(0.15, 0.6, np.sin(L_ * f + 3 * noise(P, 16, 4))) * 0.85); return C + (C2 - C) * t.is_("shell")[:, None]
        return g
    m.body(b, paint("#a88a6a", "#e8b46a", "#6a3418", "#f8e0ae"), 0.0088, 7000, 1.2)
    for s in (1, -1): c = (s * 0.0555, 0.354, 0.232); m.add(sphere(c, 0.0165, 9, 12), eye(c, (s * 0.35, 1, 0.1), iris="#1c1418", ring="#f4e8d4", white="#f4e8d4", size=0.6), "stalk%s_2" % ("L" if s > 0 else "R"), tag="eye")
    return critter(m, {"": None, "jade": {"body": paint("#f4ead8", "#5fc49a", "#1f7a6a", "#d8fff0")}})
def trex():
    b = Body(); b.bone("hips", None, (0, -0.02, 0.24), (0, -0.1, 0.24)); b.bone("chest", "hips", (0, -0.02, 0.24), (0, 0.09, 0.28)); b.bone("neck", "chest", (0, 0.09, 0.29), (0, 0.14, 0.36)); b.bone("head", "neck", (0, 0.14, 0.38), (0, 0.33, 0.38)); b.bone("jaw", "head", (0, 0.165, 0.345), (0, 0.32, 0.325))
    Yt = np.linspace(-0.1, -0.46, 6); Zt = [0.235, 0.232, 0.225, 0.22, 0.222, 0.235]; par = "hips"
    for i in range(5): n = "tail%d" % (i + 1); b.bone(n, par, (0, Yt[i], Zt[i]), (0, Yt[i + 1], Zt[i + 1])); par = n
    loft(b, [(-0.12, 0.232, 0.06, 0.065), (-0.05, 0.235, 0.078, 0.084), (0.03, 0.25, 0.075, 0.083), (0.09, 0.278, 0.055, 0.064), (0.12, 0.3, 0.043, 0.05)], 0.03, "body", ["hips", "chest"]); b.chain([(0, 0.08, 0.285), (0, 0.13, 0.35), (0, 0.16, 0.38)], [0.056, 0.048, 0.05], 0.04, "neck", ["chest", "neck", "head"]); loft(b, [(-0.47, 0.236, 0.005, 0.005), (-0.36, 0.222, 0.02, 0.021), (-0.22, 0.226, 0.041, 0.044), (-0.1, 0.234, 0.06, 0.064)], 0.03, "tail", ["hips"] + ["tail%d" % (i + 1) for i in range(5)])
    loft(b, [(0.12, 0.392, 0.05, 0.048), (0.18, 0.402, 0.068, 0.056), (0.245, 0.394, 0.06, 0.045), (0.3, 0.385, 0.047, 0.036), (0.332, 0.38, 0.03, 0.024), (0.342, 0.378, 0.013, 0.01)], 0.02, "head", ["head"], 2.6); loft(b, [(0.155, 0.345, 0.05, 0.02), (0.24, 0.334, 0.05, 0.02), (0.3, 0.33, 0.038, 0.016), (0.325, 0.329, 0.02, 0.01)], 0.006, "jaw", ["jaw"], 2.6); b.ell((0.047, 0.205, 0.44), (0.021, 0.03, 0.019), 0.015, "brow", "head", sym=True); b.ell((0.066, 0.212, 0.421), (0.0195, 0.021, 0.02), 0.003, "sock", "head", cut=True, sym=True)
    b.bone("hleg*_1", "hips", (0.055, -0.03, 0.22), (0.088, 0.045, 0.14), True); b.bone("hleg*_2", "hleg*_1", (0.088, 0.045, 0.14), (0.09, -0.035, 0.065), True); b.bone("hleg*_3", "hleg*_2", (0.09, -0.035, 0.065), (0.092, 0.04, 0.01), True); b.chain([(0.055, -0.03, 0.215), (0.088, 0.045, 0.14)], [0.064, 0.04], 0.03, "leg", "hleg*_1", sym=True); b.chain([(0.088, 0.045, 0.14), (0.09, -0.035, 0.065)], [0.037, 0.022], 0.012, "leg", "hleg*_2", sym=True); b.chain([(0.09, -0.035, 0.065), (0.091, 0.008, 0.024)], [0.022, 0.022], 0.01, "leg", "hleg*_3", sym=True)
    for dx, dy in ((-0.028, 0.045), (0.0, 0.058), (0.028, 0.045)): b.chain([(0.091, 0.006, 0.02), (0.091 + dx, 0.006 + dy, 0.013)], [0.019, 0.012], 0.01, "leg", "hleg*_3", sym=True)
    b.bone("arm*_1", "chest", (0.05, 0.1, 0.25), (0.066, 0.135, 0.215), True); b.bone("arm*_2", "arm*_1", (0.066, 0.135, 0.215), (0.06, 0.17, 0.225), True); b.chain([(0.048, 0.1, 0.25), (0.066, 0.135, 0.215)], [0.018, 0.012], 0.014, "arm", "arm*_1", sym=True); b.chain([(0.066, 0.135, 0.215), (0.061, 0.168, 0.224)], [0.012, 0.0095], 0.006, "arm", "arm*_2", sym=True); b.chain([(0.061, 0.166, 0.224), (0.054, 0.182, 0.212)], [0.0075, 0.0055], 0.005, "arm", "arm*_2", sym=True); b.chain([(0.061, 0.166, 0.224), (0.068, 0.184, 0.218)], [0.0075, 0.0055], 0.005, "arm", "arm*_2", sym=True); m = Model("TinyTRex")
    def paint(gr, li, st, bel):
        def g(P, N, t): y = P[:, 1]; C = mix(full(gr, P), li, sstep(0.35, 0.7, fbm(P, 8, 3)) * 0.6); d = np.sin(y * 48 + P[:, 2] * 10); C = mix(C, st, sstep(0.25, 0.6, d) * t.is_("body", "tail", "neck", "head", "brow") * sstep(-0.1, 0.45, N[:, 2]) * 0.8); C = mix(C, bel, belly(N, 0.0, -0.5) * t.is_("body", "tail", "neck", "jaw") + t.is_("body") * sstep(0.27, 0.22, P[:, 2]) * (N[:, 1] > 0.3)); q, k = scales(P, 42, 3, 0.16); C = mix(C * (0.95 + 0.1 * k)[:, None], st, q * 0.2); return mix(C, "#1a2a18", sstep(0.006, 0.004, np.linalg.norm(np.abs(P) - V(0.016, 0.334, 0.396), axis=-1)))
        return g
    m.body(b, paint("#5fa84a", "#94cc5a", "#2f6a3a", "#f4eab8"), 0.0085, 7200, 1.3); eyes(m, (0.06, 0.212, 0.421), 0.0195, (1, 0.5, 0.05), "#ffb42a", size=0.8, slit=0.4)
    for s in (1, -1):
        for i in range(6): t = i / 5; y = 0.325 - 0.125 * t; x = float(np.interp(y, [0.18, 0.245, 0.3, 0.335], [0.062, 0.054, 0.042, 0.02])); m.add(cone((s * x, y, 0.36), (s * x * 1.0, y + 0.002, 0.34), 0.0075, 6), "#fffbea", "head", tag="tooth")
        for dx, dy in ((-0.028, 0.045), (0.0, 0.058), (0.028, 0.045)): m.add(cone((s * (0.091 + dx * 1.1), 0.012 + dy, 0.013), (s * (0.091 + dx * 1.35), 0.034 + dy, 0.003), 0.0085, 6), "#f4ecd4", "hleg%s_3" % ("L" if s > 0 else "R"), tag="tooth")
    return critter(m, {"": None, "magma": {"body": paint("#3a2430", "#6a3040", "#ff6a1e", "#ffb45a")}})
ALL = [ballpython, cornsnake, hognose, treepython, baguette, tokay, leaftail, business, tarantula, scorpion, mantis, snail, trex]
