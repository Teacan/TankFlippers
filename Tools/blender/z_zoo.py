"""The new animals of Wildwood Zoo, in the tidy, rounded style of the older ones (Art/Animals/ZooArt.cs): rhino, tiger, bear, kangaroo (with and without
a joey), goat, sheep, llama, red panda, capybara / ostrich, peacock, duck / sea lion. Everybody is about one unit long (birds: one unit tall), the game
scales them. Bones: hips, chest, neck, head, jaw, tail1..n, legs f|h + L|R + 1 (from the hip) and 2 (from the knee), ears, wings, flippers."""
from lizards import *

DARK = "#17161c"

# ---------------------------------------------------------------- the common plan of everything on four legs
def leg(b, nm, par, hip, knee, ankle, r, foot, k=0.05, hoof=None, pad=1.25):
    """hip, knee, ankle = (x, y, z) of the left leg; r = radii there. hoof = its height, or paws of `pad` times the ankle."""
    n = nm + "*"; A, K, W = hip, knee, ankle
    b.bone(n + "1", par, A, K, True); b.bone(n + "2", n + "1", K, (W[0], W[1], 0.0), True)
    b.chain([A, K], [r[0], r[1]], k, nm + "leg", n + "1", sym=True); b.chain([K, W], [r[1], r[2]], 0.012, nm + "leg", n + "2", sym=True)
    if hoof: # a short pastern and a hoof under each leg
        b.chain([(W[0], W[1], W[2]), (W[0], W[1] + foot, hoof * 0.55)], [r[2], r[2] * 1.12], 0.006, nm + "leg", n + "2", sym=True)
        for s, S in ((1, "L"), (-1, "R")): b.box((s * W[0], W[1] + foot, hoof * 0.5), (r[2] * 1.2, r[2] * 1.3, hoof * 0.5), r[2] * 0.5, 0.003, "hoof", nm + S + "2")
    else: b.ell((W[0], W[1] + foot, r[2] * 0.72), (r[2] * pad, r[2] * pad * 1.35, r[2] * 0.74), 0.012, nm + "foot", n + "2", sym=True)
def spine(b, body, neck, head, tail, nr=None, sup=2.0, headsup=2.1, kn=0.05, tk=0.03):
    """body, head = stations (y, z, rx, rz); neck, tail = points (y, z, r)."""
    ys = [s[0] for s in sorted(body)]; zs = [s[1] for s in sorted(body)]; bz = lambda y: float(interp(np.array(y), ys, zs)); y0, y1 = ys[0], ys[-1]; ym = (y0 + y1) / 2
    b.bone("hips", None, (0, ym, bz(ym)), (0, y0, bz(y0))); b.bone("chest", "hips", (0, ym, bz(ym)), (0, y1, bz(y1)))
    a, e = neck[0], neck[-1]; hs = sorted(head); b.bone("neck", "chest", (0, a[0], a[1]), (0, e[0], e[1])); b.bone("head", "neck", (0, e[0], e[1]), (0, hs[-1][0], hs[-1][1]))
    par = "hips"; tb = []
    for i in range(len(tail) - 1): n = "tail%d" % (i + 1); b.bone(n, par, (0, tail[i][0], tail[i][1]), (0, tail[i + 1][0], tail[i + 1][1])); par = n; tb.append(n)
    loft(b, body, 0.03, "body", ["hips", "chest"], sup); loft(b, head, 0.03, "head", ["head"], headsup)
    b.chain([(0, p[0], p[1]) for p in neck], [p[2] for p in neck], kn, "neck", ["chest", "neck", "head"])
    if len(tail) > 1: b.chain([(0, p[0], p[1]) for p in tail], [p[2] for p in tail], tk, "tail", ["hips"] + tb)
def ears(b, at, r, R=None, k=0.012, tag="ear"):
    """One soft disc a side, on a bone of its own (earL / earR)."""
    b.bone("ear*", "head", at, (at[0] * 1.5, at[1], at[2] + r[2]), True); b.ell(at, r, k, tag, "ear*", R, sym=True)
def look(m, c, r, bone="head", d=(1, 0.45, 0.12), iris="#3a2418"):
    """Dark, friendly eyes with a glint."""
    eyes(m, c, r, d, iris, bone, ring="#0e0c10", size=0.7, white="#0e0c10")
def line(P, yz, w=0.005): return mouth(P, yz, w)
def dot(P, c, r, soft=0.3): return sstep(r * (1 + soft), r * (1 - soft), np.linalg.norm(np.abs(P * V(1, 0, 0)) + P * V(0, 1, 1) - V(*c), axis=-1))
def go(m, skins=None, size=512):
    m.pieces.sort(key=lambda q: q["body"] is None) # (the coats in `skins` are for piece 0)
    m.bones += [x for q in m.pieces if q["body"] for x in q["body"].bones if x[0] not in [y[0] for y in m.bones]]
    return critter(m, skins or {"": None}, size, "zoo")

# ---------------------------------------------------------------- hoofed and heavy
def rhino():
    b = Body(); body = [(-0.42, 0.27, 0.03, 0.04), (-0.38, 0.27, 0.105, 0.115), (-0.24, 0.272, 0.148, 0.152), (-0.05, 0.262, 0.158, 0.158), (0.1, 0.275, 0.142, 0.158), (0.19, 0.29, 0.1, 0.125), (0.235, 0.29, 0.05, 0.07)]
    head = [(0.24, 0.262, 0.05, 0.06), (0.29, 0.258, 0.082, 0.09), (0.36, 0.238, 0.078, 0.082), (0.43, 0.205, 0.062, 0.064), (0.485, 0.186, 0.055, 0.054), (0.51, 0.18, 0.025, 0.028)]
    spine(b, body, [(0.14, 0.29, 0.115), (0.28, 0.262, 0.082)], head, [(-0.41, 0.33, 0.018), (-0.45, 0.24, 0.012), (-0.455, 0.17, 0.009)])
    leg(b, "f", "chest", (0.082, 0.12, 0.2), (0.084, 0.115, 0.1), (0.084, 0.118, 0.045), (0.068, 0.05, 0.047), 0.006, 0.05, pad=1.12); leg(b, "h", "hips", (0.082, -0.29, 0.22), (0.086, -0.315, 0.11), (0.086, -0.315, 0.045), (0.085, 0.052, 0.047), 0.006, 0.06, pad=1.12)
    ears(b, (0.062, 0.268, 0.352), (0.02, 0.014, 0.036), rot(0, 18, 0)); b.ell((0, 0.475, 0.158), (0.05, 0.035, 0.022), 0.012, "lip", "head")
    def g(P, N, t):
        y, z = P[:, 1], P[:, 2]; C = mix(full("#9aa0ac", P), "#b9bdc6", sstep(0.45, 0.75, fbm(P, 9, 3)) * 0.5); C = mix(C, "#7d8390", belly(N, -0.2, -0.8) * 0.8); bd = t.is_("body", "neck", "fleg", "hleg")
        for y0, a in ((0.155, 0.35), (-0.2, -0.25)): C = mix(C, "#6d7380", bd * sstep(0.011, 0.004, np.abs(y - y0 - (z - 0.27) * a)) * (z > 0.13))
        C = mix(C, "#6d7380", t.is_("neck") * sstep(0.009, 0.004, np.abs(y - 0.235 + (z - 0.27) * 0.2)) * 0.8); C = mix(C, "#e8a8a0", t.is_("ear") * sstep(0.2, 0.7, N[:, 1])); C = mix(C, "#5a5f6a", line(P, [(0.42, 0.172), (0.47, 0.168), (0.515, 0.172)], 0.004)); C = mix(C, "#4a4e58", dot(P, (0.032, 0.505, 0.196), 0.009))
        foot = t.is_("ffoot", "hfoot"); return mix(C, "#efe6d4", foot * sstep(0.3, 0.6, N[:, 1]) * sstep(0.022, 0.018, z) * sstep(0.2, 0.7, np.sin((P[:, 0]) * 210)))
    m = Model("ZRhino"); m.body(b, g, 0.0095, 4200, 1.2)
    m.add(tube(spline([(0, 0.462, 0.225), (0, 0.487, 0.29), (0, 0.482, 0.355), (0, 0.462, 0.405)], 4), [0.034, 0.026, 0.017, 0.003], 10), lambda P, N: mix(full("#f2e6cc", P), "#c8b48c", sstep(0.3, 0.24, P[:, 2])), "head", tag="horn"); m.add(tube(spline([(0, 0.382, 0.292), (0, 0.392, 0.33), (0, 0.388, 0.362)], 4), [0.026, 0.017, 0.003], 9), "#ecdfc2", "head", tag="horn")
    m.add(sphere((0, -0.455, 0.155), (0.011, 0.011, 0.028), 7, 8), "#4a4e58", "tail2"); look(m, (0.071, 0.352, 0.262), 0.0125); return go(m)

def cat(name, coat, body, head, tail, f, h, muzzle, eye_at, eye_r, skins=None, extra=None, ear=None, er=None):
    b = Body(); spine(b, body, [(0.15, 0.325, 0.085), (0.26, 0.375, 0.07)], head, tail); leg(b, "f", "chest", *f); leg(b, "h", "hips", *h); ears(b, ear, er); b.ell(muzzle, (0.034, 0.03, 0.026), 0.02, "muzzle", "head", sym=True); b.ell((0, muzzle[1] - 0.012, muzzle[2] - 0.022), (0.03, 0.026, 0.016), 0.015, "muzzle", "head")
    m = Model(name); m.body(b, coat, 0.0085, 4400, 1.2); look(m, eye_at, eye_r, iris="#c8922a");
    if extra: extra(m, b)
    return go(m, skins)
def tiger():
    body = [(-0.4, 0.335, 0.03, 0.035), (-0.36, 0.33, 0.075, 0.085), (-0.25, 0.32, 0.1, 0.108), (-0.08, 0.308, 0.1, 0.108), (0.08, 0.315, 0.1, 0.118), (0.17, 0.33, 0.082, 0.102), (0.22, 0.34, 0.04, 0.06)]
    head = [(0.21, 0.385, 0.03, 0.035), (0.24, 0.39, 0.07, 0.074), (0.3, 0.392, 0.084, 0.08), (0.36, 0.382, 0.07, 0.066), (0.41, 0.366, 0.045, 0.044), (0.435, 0.36, 0.018, 0.02)]
    def g(P, N, t):
        x, y, z = P.T; w = noise(P, 7, 3); bd = t.is_("body", "neck"); lg = t.is_("fleg", "hleg", "ffoot", "hfoot"); hd = t.is_("head", "muzzle", "ear"); tl = t.is_("tail"); C = mix(full("#f58a2a", P), "#ffa84a", sstep(0.3, 0.8, w) * 0.5); C = mix(C, "#fff6e6", belly(N, -0.25, -0.6) * (bd + lg * 0.4)); C = mix(C, "#fff6e6", lg * sstep(0.06, 0.03, z) * 0.7)
        s = np.sin(y * 62 + np.abs(x) * 26 + (w - 0.5) * 5.5) ; st = sstep(0.42, 0.66, s) * sstep(0.2, 0.27, z + 0.05 * noise(P, 22, 8)); C = mix(C, "#231c20", bd * st); C = mix(C, "#231c20", lg * sstep(0.55, 0.75, np.sin(z * 105 + w * 4)) * sstep(0.06, 0.09, z) * (z < 0.3)); C = mix(C, "#231c20", tl * sstep(0.1, 0.4, np.sin(np.linalg.norm(P - V(0, -0.4, 0.33), axis=-1) * 92))); C = mix(C, "#231c20", tl * sstep(-0.63, -0.66, y - 0.0))
        fw = hd * (sstep(0.355, 0.34, z) * sstep(0.02, 0.05, np.abs(x)) + dot(P, (0.034, 0.36, 0.44), 0.02)); C = mix(C, "#fff6e6", np.clip(fw, 0, 1)); C = mix(C, "#fff6e6", t.is_("muzzle")); C = mix(C, "#231c20", hd * (1 - t.is_("muzzle", "ear")) * sstep(0.5, 0.75, np.sin(np.abs(x) * 0 + z * 150 + np.abs(x) * 90)) * (np.abs(x) > 0.052) * (y < 0.345) * 0.95)
        C = mix(C, "#231c20", hd * (np.abs(x) < 0.03) * sstep(0.45, 0.7, np.sin(y * 170)) * (z > 0.43)); C = mix(C, "#231c20", t.is_("ear") * sstep(0.2, -0.3, N[:, 1])); C = mix(C, "#ffb8a8", t.is_("ear") * sstep(0.35, 0.8, N[:, 1])); C = mix(C, "#e8788a", sstep(0.016, 0.011, np.hypot(x * 0.8, z - 0.38)) * (y > 0.42)); return mix(C, "#231c20", t.is_("muzzle") * (y > 0.4) * (sstep(0.0035, 0.002, np.abs(x)) * (z < 0.372) * (z > 0.345) + sstep(0.004, 0.002, np.abs(z - 0.345 - np.abs(x) * 0.35)) * (np.abs(x) < 0.04)))
    return cat("ZTiger", g, body, head, [(-0.39, 0.35, 0.026), (-0.48, 0.29, 0.02), (-0.57, 0.24, 0.018), (-0.67, 0.26, 0.018)], ((0.062, 0.12, 0.28), (0.064, 0.115, 0.15), (0.064, 0.118, 0.045), (0.062, 0.04, 0.033), 0.014, 0.05), ((0.062, -0.29, 0.3), (0.068, -0.29, 0.17), (0.066, -0.315, 0.05), (0.082, 0.045, 0.032), 0.02, 0.06), (0.018, 0.412, 0.353), (0.043, 0.372, 0.402), 0.0125, ear=(0.056, 0.268, 0.468), er=(0.028, 0.014, 0.03))
def bear():
    body = [(-0.4, 0.33, 0.04, 0.05), (-0.35, 0.33, 0.12, 0.125), (-0.2, 0.325, 0.152, 0.15), (0.0, 0.318, 0.15, 0.15), (0.12, 0.345, 0.132, 0.158), (0.2, 0.35, 0.09, 0.115), (0.24, 0.35, 0.04, 0.06)]
    head = [(0.22, 0.375, 0.05, 0.05), (0.26, 0.38, 0.088, 0.088), (0.32, 0.378, 0.095, 0.09), (0.38, 0.36, 0.07, 0.066), (0.44, 0.338, 0.046, 0.044), (0.48, 0.33, 0.036, 0.034), (0.495, 0.328, 0.014, 0.016)]
    def g(P, N, t):
        x, y, z = P.T; C = mix(full("#8a5630", P), "#a8703e", sstep(0.35, 0.75, fbm(P * V(1, 1, 0.5), 11, 4)) * 0.75); C = mix(C, "#5a3620", t.is_("fleg", "hleg") * sstep(0.2, 0.08, z) * 0.75 + t.is_("ffoot", "hfoot") * 0.85); C = mix(C, "#d8a870", t.is_("head") * sstep(0.385, 0.425, y)); C = mix(C, "#e0b888", t.is_("ear") * sstep(0.4, 0.8, N[:, 1])); C = mix(C, "#221a1c", sstep(0.024, 0.018, np.hypot(x * 0.8, z - 0.348)) * (y > 0.466)); C = mix(C, "#221a1c", sstep(0.0038, 0.002, np.abs(z - 0.318 + 0.0 * y)) * (y > 0.415)); return mix(C, "#efe0c4", t.is_("ffoot", "hfoot") * sstep(0.3, 0.6, N[:, 1]) * sstep(0.02, 0.015, z) * sstep(0.1, 0.6, np.sin(x * 260)))
    return cat("ZBear", g, body, head, [(-0.4, 0.37, 0.034), (-0.445, 0.36, 0.03)], ((0.085, 0.13, 0.28), (0.09, 0.13, 0.15), (0.09, 0.135, 0.05), (0.082, 0.058, 0.052), 0.02, 0.06), ((0.085, -0.27, 0.28), (0.094, -0.27, 0.15), (0.092, -0.28, 0.05), (0.1, 0.062, 0.052), 0.022, 0.06), (0.0, 0.45, 0.33), (0.045, 0.39, 0.392), 0.0125, ear=(0.074, 0.272, 0.462), er=(0.032, 0.018, 0.032))

def capybara():
    b = Body(); body = [(-0.42, 0.25, 0.04, 0.05), (-0.37, 0.25, 0.115, 0.13), (-0.22, 0.25, 0.148, 0.152), (-0.02, 0.245, 0.145, 0.148), (0.12, 0.262, 0.118, 0.128), (0.18, 0.28, 0.07, 0.09)]; head = [(0.18, 0.325, 0.045, 0.05), (0.22, 0.33, 0.082, 0.082), (0.3, 0.322, 0.082, 0.082), (0.39, 0.308, 0.07, 0.074), (0.455, 0.302, 0.066, 0.072), (0.49, 0.3, 0.05, 0.056), (0.503, 0.3, 0.022, 0.026)]
    spine(b, body, [(0.1, 0.27, 0.105), (0.21, 0.318, 0.08)], head, [(-0.4, 0.26, 0.02), (-0.43, 0.25, 0.018)], headsup=2.6); leg(b, "f", "chest", (0.075, 0.1, 0.18), (0.08, 0.095, 0.1), (0.08, 0.1, 0.035), (0.055, 0.034, 0.028), 0.018, 0.05); leg(b, "h", "hips", (0.08, -0.27, 0.19), (0.088, -0.26, 0.1), (0.086, -0.29, 0.035), (0.08, 0.04, 0.03), 0.024, 0.06); ears(b, (0.062, 0.215, 0.408), (0.02, 0.013, 0.024))
    def g(P, N, t):
        x, y, z = P.T; C = mix(full("#a87848", P), "#c8955c", sstep(0.35, 0.75, fbm(P * V(1, 0.5, 1.5), 14, 4)) * 0.7); C = mix(C, "#d8ac74", belly(N, -0.2, -0.7) * 0.8); C = mix(C, "#7a5230", t.is_("ffoot", "hfoot", "ear") * 0.8); C = mix(C, "#7a5230", t.is_("head") * sstep(0.44, 0.49, y) * 0.75); C = mix(C, "#2a1c18", dot(P, (0.026, 0.497, 0.325), 0.011)); return mix(C, "#4a3020", sstep(0.0042, 0.002, np.abs(z - 0.268 - 0.014 * np.cos(x * 40))) * (y > 0.43) + sstep(0.003, 0.0015, np.abs(x)) * (z < 0.31) * (z > 0.283) * (y > 0.48))
    m = Model("ZCapybara"); m.body(b, g, 0.0085, 3600, 1.2)
    for s in (1, -1): c = (s * 0.0735, 0.292, 0.362); m.add(sphere(c, 0.0125, 12, 14), lambda P, N, c=c: mix(eye(c, (c[0] / 0.0735, 0.4, -0.05), "#2a1a14", ring="#0e0c10", size=0.7, white="#0e0c10")(P, N), "#a87848", sstep(c[2] + 0.002, c[2] + 0.004, P[:, 2])), "head", tag="eye") # (heavy lids: nothing can upset it)
    return go(m)

def goat():
    b = Body(); body = [(-0.36, 0.43, 0.03, 0.04), (-0.32, 0.43, 0.09, 0.1), (-0.18, 0.42, 0.115, 0.118), (0.02, 0.415, 0.112, 0.118), (0.14, 0.43, 0.088, 0.105), (0.2, 0.44, 0.04, 0.06)]; head = [(0.24, 0.6, 0.03, 0.035), (0.27, 0.605, 0.058, 0.062), (0.33, 0.595, 0.057, 0.058), (0.4, 0.565, 0.042, 0.043), (0.45, 0.545, 0.034, 0.034), (0.47, 0.54, 0.014, 0.016)]
    spine(b, body, [(0.13, 0.46, 0.078), (0.2, 0.52, 0.062), (0.28, 0.595, 0.05)], head, [(-0.35, 0.47, 0.022), (-0.385, 0.53, 0.024), (-0.4, 0.56, 0.012)]); leg(b, "f", "chest", (0.055, 0.1, 0.36), (0.056, 0.1, 0.2), (0.056, 0.1, 0.06), (0.05, 0.026, 0.021), 0.006, k=0.05, hoof=0.045); leg(b, "h", "hips", (0.058, -0.25, 0.38), (0.06, -0.24, 0.22), (0.06, -0.275, 0.06), (0.066, 0.03, 0.021), 0.006, k=0.05, hoof=0.045); ears(b, (0.082, 0.262, 0.612), (0.04, 0.012, 0.018), rot(0, 14, -14))
    def coat(base, patch, dark):
        def g(P, N, t):
            x, y, z = P.T; C = full(base, P); w = noise(P + V(3, 1, 2), 5.5, 9); C = mix(C, patch, t.is_("body", "neck", "hleg") * sstep(0.52, 0.56, w)); C = mix(C, patch, t.is_("head") * sstep(0.02, 0.026, np.abs(x)) * (y < 0.4)); C = mix(C, patch, t.is_("ear")); C = mix(C, "#e8a8a0", t.is_("ear") * sstep(0.45, 0.85, N[:, 1])); C = mix(C, dark, t.is_("fleg", "hleg") * sstep(0.15, 0.11, z)); C = mix(C, "#3a302e", t.is_("hoof")); C = mix(C, "#d8a098", sstep(0.45, 0.462, y) * (z > 0.53)); return mix(C, "#4a3a38", line(P, [(0.41, 0.538), (0.44, 0.528), (0.475, 0.532)], 0.0035))
        return g
    m = Model("ZGoat"); m.body(b, coat("#fbf4e6", "#b0703a", "#8a5630"), 0.0085, 3600, 1.2)
    for s in (1, -1): m.add(tube(spline([(s * 0.026, 0.288, 0.655), (s * 0.036, 0.268, 0.73), (s * 0.052, 0.215, 0.775), (s * 0.07, 0.16, 0.765)], 5), [0.017, 0.015, 0.011, 0.003], 8), lambda P, N: mix(full("#8a7a68", P), "#5a4c40", sstep(0.2, 0.7, np.sin((P[:, 1] - P[:, 2]) * 190))), "head", tag="horn")
    m.add(cone((0, 0.4, 0.53), (0, 0.41, 0.45), 0.02, 7), "#e8dcc8", "head", tag="beard"); look(m, (0.05, 0.328, 0.612), 0.0115, iris="#c8a03a"); return go(m, {"": None, "dark": {"body": coat("#4a4048", "#2c262e", "#f0e4d0")}, "brown": {"body": coat("#c08a50", "#fbf0dc", "#5a3a24")}})

def sheep():
    b = Body(); body = [(-0.38, 0.42, 0.05, 0.06), (-0.33, 0.42, 0.13, 0.14), (-0.18, 0.42, 0.17, 0.168), (0.0, 0.42, 0.17, 0.168), (0.13, 0.43, 0.14, 0.15), (0.2, 0.44, 0.06, 0.08)]; head = [(0.2, 0.545, 0.03, 0.035), (0.23, 0.55, 0.06, 0.064), (0.29, 0.54, 0.062, 0.064), (0.36, 0.505, 0.048, 0.05), (0.405, 0.485, 0.036, 0.036), (0.42, 0.48, 0.014, 0.016)]
    spine(b, body, [(0.1, 0.46, 0.12), (0.2, 0.53, 0.085)], head, [(-0.37, 0.45, 0.04), (-0.42, 0.4, 0.034)]); leg(b, "f", "chest", (0.062, 0.09, 0.32), (0.062, 0.09, 0.19), (0.062, 0.09, 0.06), (0.05, 0.027, 0.023), 0.004, 0.02, hoof=0.045); leg(b, "h", "hips", (0.066, -0.24, 0.32), (0.066, -0.235, 0.19), (0.066, -0.25, 0.06), (0.055, 0.03, 0.023), 0.006, 0.02, hoof=0.045); ears(b, (0.082, 0.232, 0.552), (0.04, 0.014, 0.02), rot(0, 20, -10)); b.ell((0, 0.218, 0.607), (0.056, 0.05, 0.036), 0.012, "wool", "head"); K = V(1, 1, 1)
    old = b.dist
    b.noise = lambda P: -0.016 * np.sqrt(np.clip(1 - cells(P, 15, 2)[0] * 1.35, 0, 1)) * sstep(0.27, 0.31, P[..., 2]) * sstep(0.2, 0.14, P[..., 1]) # curls: a bump per cell, not on the face and the legs
    def g(P, N, t):
        x, y, z = P.T; d, e, i = cells(P, 15, 2); C = mix(full("#fffaf0", P), "#e0d4c4", sstep(0.3, 0.75, d) * 0.8); bare = np.clip(t.is_("head", "ear", "fleg", "hleg") * ((y > 0.21) + (z < 0.285)), 0, 1); C = mix(C, "#4a424c", bare); C = mix(C, "#2c262e", t.is_("hoof")); C = mix(C, "#e0a8a4", t.is_("ear") * sstep(0.5, 0.9, N[:, 1]) * 0.7); return mix(C, "#231c20", line(P, [(0.36, 0.478), (0.39, 0.466), (0.425, 0.47)], 0.0035) + dot(P, (0.014, 0.415, 0.494), 0.006))
    m = Model("ZSheep"); m.body(b, g, 0.0085, 4400, 1.0, 1); look(m, (0.054, 0.298, 0.558), 0.0125, iris="#e8c050"); return go(m)

def llama():
    b = Body(); body = [(-0.37, 0.53, 0.04, 0.05), (-0.33, 0.53, 0.115, 0.13), (-0.18, 0.525, 0.142, 0.148), (0.0, 0.52, 0.14, 0.146), (0.12, 0.535, 0.115, 0.135), (0.19, 0.55, 0.06, 0.08)]; head = [(0.2, 1.0, 0.03, 0.035), (0.225, 1.01, 0.058, 0.064), (0.28, 1.005, 0.058, 0.058), (0.34, 0.98, 0.042, 0.043), (0.39, 0.965, 0.035, 0.035), (0.41, 0.96, 0.014, 0.016)]
    spine(b, body, [(0.1, 0.57, 0.105), (0.17, 0.7, 0.076), (0.205, 0.86, 0.064), (0.235, 0.99, 0.056)], head, [(-0.35, 0.58, 0.045), (-0.4, 0.55, 0.045), (-0.42, 0.48, 0.03)]); leg(b, "f", "chest", (0.062, 0.09, 0.44), (0.062, 0.09, 0.25), (0.062, 0.09, 0.06), (0.062, 0.03, 0.023), 0.008, 0.05, hoof=0.04); leg(b, "h", "hips", (0.066, -0.25, 0.46), (0.068, -0.235, 0.27), (0.066, -0.265, 0.06), (0.078, 0.035, 0.023), 0.01, 0.05, hoof=0.04); ears(b, (0.036, 0.222, 1.1), (0.016, 0.012, 0.052), rot(0, 8, 0)); b.ell((0, 0.225, 1.06), (0.044, 0.042, 0.034), 0.014, "tuft", "head")
    b.noise = lambda P: -0.011 * np.sqrt(np.clip(1 - cells(P * V(1, 1, 0.7), 17, 4)[0] * 1.3, 0, 1)) * sstep(0.33, 0.4, P[..., 2]) * sstep(0.27, 0.23, P[..., 1])
    def coat(a, c, face):
        def g(P, N, t):
            x, y, z = P.T; d, e, i = cells(P * V(1, 1, 0.7), 17, 4); C = mix(full(a, P), c, sstep(0.3, 0.8, d) * 0.7); C = mix(C, face, t.is_("head", "ear") * sstep(0.24, 0.27, y + t.is_("ear") * 0.1) + t.is_("fleg", "hleg") * sstep(0.27, 0.22, z)); C = mix(C, "#e8b0a4", t.is_("ear") * sstep(0.45, 0.85, N[:, 1])); C = mix(C, "#3a302e", t.is_("hoof")); return mix(C, "#4a3434", line(P, [(0.34, 0.955), (0.38, 0.946), (0.415, 0.95)], 0.0035) + dot(P, (0.014, 0.402, 0.974), 0.006))
        return g
    m = Model("ZLlama"); m.body(b, coat("#f6e6cc", "#d8bc94", "#fff6e6"), 0.0095, 4400, 1.0, 1); look(m, (0.05, 0.285, 1.018), 0.012);
    n = b.snap((0.0, 0.2, 0.86)); R = [b.snap((math.sin(a) * 0.12, 0.2 + math.cos(a) * 0.12, 0.84 - 0.02 * math.cos(a)))[0] for a in np.linspace(0, 2 * math.pi, 23)]; m.add(tube(R, 0.011, 6), lambda P, N: mix(full("#e8485a", P), "#ffd23f", sstep(0.2, 0.5, np.sin(np.arctan2(P[:, 0], P[:, 1] - 0.2) * 9))), "neck", tag="collar"); m.add(sphere((0, b.snap((0, 0.32, 0.815))[0][1] + 0.012, 0.81), 0.019, 9, 12), "#ffd23f", "neck", tag="bell")
    return go(m, {"": None, "brown": {"body": coat("#a8683a", "#7a4826", "#f0d8b4")}, "dark": {"body": coat("#5a4c54", "#3a3038", "#e8dcd0")}})

def redpanda():
    b = Body(); body = [(-0.27, 0.215, 0.04, 0.045), (-0.23, 0.215, 0.085, 0.09), (-0.12, 0.21, 0.098, 0.1), (0.02, 0.208, 0.094, 0.098), (0.12, 0.22, 0.075, 0.085), (0.17, 0.235, 0.04, 0.05)]; head = [(0.17, 0.28, 0.05, 0.05), (0.21, 0.285, 0.092, 0.084), (0.27, 0.28, 0.1, 0.084), (0.33, 0.262, 0.07, 0.06), (0.375, 0.25, 0.038, 0.036), (0.395, 0.248, 0.016, 0.018)]
    spine(b, body, [(0.1, 0.235, 0.075), (0.2, 0.27, 0.07)], head, [(-0.25, 0.225, 0.04), (-0.36, 0.2, 0.06), (-0.48, 0.19, 0.068), (-0.6, 0.2, 0.06), (-0.67, 0.21, 0.035)]); leg(b, "f", "chest", (0.055, 0.09, 0.17), (0.06, 0.09, 0.1), (0.06, 0.095, 0.035), (0.045, 0.034, 0.03), 0.012, 0.04); leg(b, "h", "hips", (0.058, -0.18, 0.17), (0.066, -0.17, 0.1), (0.064, -0.19, 0.035), (0.062, 0.038, 0.031), 0.014, 0.05); ears(b, (0.08, 0.222, 0.365), (0.036, 0.016, 0.04), rot(0, 26, 0)); b.ell((0, 0.355, 0.246), (0.036, 0.03, 0.026), 0.016, "muzzle", "head")
    def g(P, N, t):
        x, y, z = P.T; ax = np.abs(x); C = mix(full("#d8602a", P), "#f08a44", sstep(0.35, 0.75, fbm(P, 12, 4)) * 0.7); C = mix(C, "#33201e", belly(N, -0.05, -0.45) * t.is_("body", "neck") + t.is_("fleg", "hleg", "ffoot", "hfoot")); tl = t.is_("tail"); C = mix(C, "#f8d8a8", tl * sstep(0.1, 0.5, np.sin(y * 62 + 1))); C = mix(C, "#5a2c1c", tl * sstep(-0.63, -0.65, y))
        hd = t.is_("head", "muzzle"); C = mix(C, "#fff6ea", hd * (sstep(0.045, 0.06, ax) * sstep(0.29, 0.275, z) * (y > 0.225)) + t.is_("muzzle") + hd * dot(P, (0.044, 0.31, 0.336), 0.02)); C = mix(C, "#b8441e", hd * sstep(0.012, 0.007, np.abs(ax - 0.05 - (0.29 - z) * 0.28)) * (z < 0.292) * (z > 0.2)); C = mix(C, "#fff6ea", t.is_("ear") * sstep(0.015, 0.02, np.hypot(ax - 0.088, z - 0.368))); C = mix(C, "#4a2420", t.is_("ear") * sstep(0.02, 0.016, np.hypot(ax - 0.086, z - 0.366)) * (N[:, 1] > 0.2)); return mix(C, "#1c1418", sstep(0.016, 0.012, np.hypot(x * 0.8, z - 0.256)) * (y > 0.378) + sstep(0.003, 0.0018, np.abs(z - 0.236 - ax * 0.25)) * (y > 0.36) * (ax < 0.03))
    m = Model("ZRedPanda"); m.body(b, g, 0.0085, 3800, 1.2); look(m, (0.044, 0.335, 0.288), 0.0125); return go(m)

# ---------------------------------------------------------------- the one that hops
def roo(name="ZKangaroo", joey=False):
    """Upright on its long feet, the tail on the ground behind. The front legs are the arms."""
    b = Body(); F = lambda y, z: (0, y, z); b.bone("hips", None, F(-0.08, 0.36), F(-0.12, 0.3)); b.bone("chest", "hips", F(-0.06, 0.4), F(0.02, 0.62)); b.bone("neck", "chest", F(0.03, 0.66), F(0.09, 0.8)); b.bone("head", "neck", F(0.09, 0.8), F(0.24, 0.82))
    b.curve([(0, -0.13, 0.27), (0, -0.09, 0.38), (0, -0.03, 0.5), (0, 0.02, 0.62), (0, 0.05, 0.7)], [0.115, 0.14, 0.118, 0.088, 0.055], 6, k=0.05, tag="body", bones=["hips", "chest"]); b.chain([(0, 0.04, 0.68), (0, 0.085, 0.8)], [0.056, 0.046], 0.04, "neck", ["chest", "neck", "head"])
    loft(b, [(0.045, 0.83, 0.025, 0.03), (0.07, 0.835, 0.052, 0.055), (0.12, 0.832, 0.054, 0.054), (0.185, 0.808, 0.038, 0.038), (0.235, 0.796, 0.029, 0.029), (0.252, 0.793, 0.012, 0.014)], 0.03, "head", ["head"])
    T = [(-0.17, 0.27, 0.075), (-0.3, 0.13, 0.055), (-0.45, 0.05, 0.04), (-0.6, 0.032, 0.028), (-0.72, 0.04, 0.014)]; par = "hips"; tb = []
    for i in range(4): n = "tail%d" % (i + 1); b.bone(n, par, F(*T[i][:2]), F(*T[i + 1][:2])); par = n; tb.append(n)
    b.curve([F(p[0], p[1]) for p in T], [p[2] for p in T], 6, k=0.05, tag="tail", bones=["hips"] + tb)
    b.bone("h*1", "hips", (0.09, -0.1, 0.32), (0.105, 0.07, 0.25), True); b.bone("h*2", "h*1", (0.105, 0.07, 0.25), (0.1, -0.1, 0.06), True); b.bone("h*3", "h*2", (0.1, -0.1, 0.06), (0.1, 0.12, 0.02), True)
    b.chain([(0.085, -0.1, 0.31), (0.105, 0.05, 0.26)], [0.095, 0.058], 0.04, "hleg", "h*1", sym=True); b.chain([(0.105, 0.05, 0.25), (0.1, -0.1, 0.065)], [0.05, 0.028], 0.02, "hleg", "h*2", sym=True); b.chain([(0.1, -0.1, 0.045), (0.1, 0.04, 0.026), (0.1, 0.13, 0.02)], [0.032, 0.027, 0.018], 0.015, "foot", "h*3", sym=True)
    b.bone("f*1", "chest", (0.075, 0.03, 0.62), (0.095, 0.075, 0.5), True); b.bone("f*2", "f*1", (0.095, 0.075, 0.5), (0.06, 0.15, 0.45), True); b.chain([(0.07, 0.02, 0.62), (0.095, 0.075, 0.5)], [0.036, 0.024], 0.03, "fleg", "f*1", sym=True); b.chain([(0.095, 0.075, 0.5), (0.062, 0.15, 0.46)], [0.023, 0.018], 0.01, "fleg", "f*2", sym=True); b.ell((0.058, 0.166, 0.448), (0.018, 0.022, 0.018), 0.01, "hand", "f*2", sym=True)
    ears(b, (0.042, 0.062, 0.935), (0.024, 0.014, 0.066), rot(0, 14, 0))
    if joey: b.ell((0, 0.075, 0.4), (0.075, 0.045, 0.075), 0.03, "pouch", "hips"); b.ell((0, 0.115, 0.478), (0.034, 0.04, 0.034), 0.004, "kid", "hips"); b.ell((0, 0.15, 0.466), (0.02, 0.026, 0.018), 0.015, "kid", "hips"); b.ell((0.026, 0.1, 0.525), (0.012, 0.008, 0.026), 0.006, "kid", "hips", rot(0, 18, 0), sym=True)
    def g(P, N, t):
        x, y, z = P.T; C = mix(full("#b87848", P), "#d09660", sstep(0.35, 0.75, fbm(P, 9, 5)) * 0.6); fr = t.is_("body", "neck", "pouch") * sstep(0.25, 0.65, N[:, 1]) * sstep(0.075, 0.055, np.abs(x)); C = mix(C, "#f6e0c0", fr); C = mix(C, "#7a4a2c", t.is_("foot", "hand") * 0.8); C = mix(C, "#7a4a2c", t.is_("tail") * sstep(-0.5, -0.66, y)); C = mix(C, "#f6e0c0", t.is_("head") * sstep(0.805, 0.79, z)); C = mix(C, "#e8a898", t.is_("ear") * sstep(0.4, 0.8, N[:, 1])); C = mix(C, "#2a1c1c", sstep(0.014, 0.01, np.hypot(x * 0.8, z - 0.802)) * (y > 0.236)); C = mix(C, "#5a3424", line(P, [(0.19, 0.788), (0.22, 0.779), (0.255, 0.782)], 0.0035)); C = mix(C, "#8a5230", t.is_("pouch") * sstep(0.008, 0.004, np.abs(z - 0.452)) * (y > 0.06)); C = mix(C, "#d8a070", t.is_("kid")); return mix(C, "#2a1c1c", t.is_("kid") * (dot(P, (0.024, 0.141, 0.488), 0.0085) + sstep(0.01, 0.007, np.hypot(x, z - 0.47)) * (y > 0.168)))
    m = Model(name); m.body(b, g, 0.0085, 4000, 1.2); look(m, (0.047, 0.128, 0.85), 0.0125); return go(m)
def kangaroo(): return roo()
def kangaroo_mum(): return roo("ZKangarooMum", True)

# ---------------------------------------------------------------- feathers
def birdlegs(b, m, x, y, z, foot, r, col, toes=((-0.4, 1.0), (0.05, 1.15), (0.5, 0.95)), knee=None):
    """Thin legs as tubes on bones of their own. foot = length of the toes."""
    ky = y - 0.03 * z if knee is None else knee; b.bone("f*1", "hips", (x, y, z), (x, ky, z * 0.52), True); b.bone("f*2", "f*1", (x, ky, z * 0.52), (x, y, 0), True)
    for s, S in ((1, "L"), (-1, "R")):
        m.add(tube([(s * x, y, z), (s * x, ky, z * 0.52)], [r * 1.5, r * 1.05], 7), col, "f%s1" % S, tag="shin"); m.add(tube([(s * x, ky, z * 0.52), (s * x, y, r)], [r * 1.15, r], 7), col, "f%s2" % S, tag="shin"); m.add(sphere((s * x, ky, z * 0.52), r * 1.35, 7, 9), col, "f%s1" % S)
        for a, l in toes: m.add(tube([(s * x, y, r * 1.1), (s * x + a * foot * 0.55, y + foot * l * 0.55, r * 0.9), (s * x + a * foot, y + foot * l, r * 0.5)], [r * 1.1, r * 0.9, r * 0.35], 6), col, "f%s2" % S, tag="toe")
def ostrich():
    b = Body(); b.bone("hips", None, (0, -0.03, 0.55), (0, -0.2, 0.55)); b.bone("chest", "hips", (0, -0.03, 0.55), (0, 0.12, 0.56)); b.bone("neck", "chest", (0, 0.13, 0.6), (0, 0.165, 0.78)); b.bone("head", "neck", (0, 0.175, 0.93), (0, 0.27, 0.93)); b.bone("wing*", "chest", (0.1, 0.08, 0.6), (0.17, -0.12, 0.56), True)
    loft(b, [(-0.25, 0.58, 0.04, 0.05), (-0.2, 0.575, 0.105, 0.105), (-0.08, 0.565, 0.145, 0.138), (0.05, 0.565, 0.132, 0.13), (0.13, 0.585, 0.08, 0.09), (0.165, 0.6, 0.035, 0.045)], 0.03, "body", ["hips", "chest"]); b.curve([(0, 0.12, 0.6), (0, 0.17, 0.68), (0, 0.155, 0.8), (0, 0.175, 0.92)], [0.05, 0.03, 0.022, 0.024], 7, k=0.04, tag="neck", bones=["chest", "neck", "head"]); loft(b, [(0.15, 0.94, 0.02, 0.022), (0.17, 0.945, 0.036, 0.036), (0.2, 0.943, 0.036, 0.034), (0.23, 0.935, 0.024, 0.022), (0.25, 0.93, 0.012, 0.01)], 0.02, "head", ["head"])
    b.ell((0.132, -0.02, 0.575), (0.036, 0.15, 0.09), 0.012, "wing", "wing*", rot(0, 0, 6), sym=True); b.chain([(0.06, -0.02, 0.5), (0.07, -0.03, 0.4)], [0.075, 0.04], 0.03, "thigh", "f*1", sym=True)
    for i, (x, z) in enumerate(((0, 0.66), (0.06, 0.645), (-0.06, 0.645), (0.035, 0.6), (-0.035, 0.6))): b.chain([(x * 0.6, -0.19, 0.58), (x, -0.27, z), (x * 1.3, -0.33, z + 0.01)], [0.04, 0.04, 0.02], 0.012, "plume", "hips")
    b.noise = lambda P: -0.01 * np.sqrt(np.clip(1 - cells(P * V(1, 0.6, 1), 17, 6)[0] * 1.3, 0, 1)) * sstep(0.44, 0.47, P[..., 2]) * sstep(0.66, 0.62, P[..., 2]) * sstep(0.12, 0.06, P[..., 1])
    def coat(a, c, tip):
        def g(P, N, t):
            x, y, z = P.T; d, e, i = cells(P * V(1, 0.6, 1), 17, 6); C = mix(full(a, P), c, sstep(0.3, 0.8, d) * 0.6); skin = t.is_("neck", "head", "thigh") * np.clip(sstep(0.135, 0.15, y) + (z > 0.66) + (z < 0.5), 0, 1); C = mix(C, "#f0b8a4", skin); C = mix(C, tip, t.is_("plume") + t.is_("wing") * sstep(-0.09, -0.12, y)); C = mix(C, "#fff6ea", t.is_("neck") * sstep(0.012, 0.007, np.abs(z - 0.655 + (y - 0.15) * 0.5))); C = mix(C, "#6a5048", t.is_("head") * sstep(0.955, 0.968, z)); return mix(C, "#e88a5a", t.is_("head") * sstep(0.222, 0.228, y))
        return g
    m = Model("ZOstrich"); birdlegs(b, m, 0.072, -0.02, 0.42, 0.075, 0.0145, "#e8a890", ((-0.1, 1.2), (0.55, 0.75))); m.body(b, coat("#2c2a32", "#4a4854", "#fffaf0"), 0.0085, 4200, 1.0, 1); look(m, (0.033, 0.205, 0.952), 0.0135)
    for s in (1, -1):
        for i in range(3): m.add(tube([(s * 0.034, 0.2 + i * 0.008, 0.965), (s * 0.05, 0.204 + i * 0.012, 0.972)], [0.002, 0.0008], 5), DARK, "head")
    return go(m, {"": None, "grey": {"body": coat("#a08a78", "#c0aa94", "#f0e4d4")}})

def peacock():
    """The train is folded; the open fan is a model of its own (peafan), the game opens it."""
    b = Body(); b.bone("hips", None, (0, -0.02, 0.3), (0, -0.16, 0.3)); b.bone("chest", "hips", (0, -0.02, 0.3), (0, 0.1, 0.34)); b.bone("neck", "chest", (0, 0.1, 0.36), (0, 0.15, 0.52)); b.bone("head", "neck", (0, 0.15, 0.56), (0, 0.22, 0.56)); b.bone("wing*", "chest", (0.06, 0.08, 0.34), (0.09, -0.14, 0.29), True)
    b.curve([(0, -0.17, 0.3), (0, -0.05, 0.295), (0, 0.06, 0.32), (0, 0.11, 0.4), (0, 0.125, 0.48), (0, 0.15, 0.565)], [0.05, 0.095, 0.085, 0.05, 0.03, 0.026], 7, k=0.03, tag="body", bones=["hips", "chest", "neck", "head"]); b.ell((0, 0.163, 0.572), (0.031, 0.038, 0.031), 0.012, "head", "head"); b.ell((0.072, -0.03, 0.305), (0.03, 0.13, 0.062), 0.01, "wing", "wing*", rot(8, 0, 5), sym=True)
    def coat(neck, wing, back, face):
        def g(P, N, t):
            x, y, z = P.T; C = full(neck, P); C = mix(C, "#22c0c8", sstep(0.35, 0.75, noise(P, 14, 2)) * 0.45 * (neck[1] == "1")); C = mix(C, back, t.is_("body") * sstep(0.03, -0.03, y)); q, i = scales(P * V(1, 0.7, 1), 34, 4, 0.2); C = mix(C, "#0e4a5a", q * 0.4); C = mix(C, wing, t.is_("wing")); C = mix(C, "#6a5038", t.is_("wing") * sstep(0.2, 0.7, np.sin((z + y * 0.3) * 170)) * 0.7); C = mix(C, "#ffffff", t.is_("head") * (dot(P, (0.024, 0.172, 0.592), 0.011) + dot(P, (0.026, 0.166, 0.562), 0.012))); return C
        return g
    m = Model("ZPeacock"); birdlegs(b, m, 0.036, -0.01, 0.2, 0.045, 0.0075, "#a89a88"); m.body(b, coat("#1a5ad8", "#d8c4a0", "#1f8a5a", "#ffffff"), 0.0065, 3000, 1.2); look(m, (0.028, 0.178, 0.577), 0.0085); m.add(cone((0, 0.19, 0.568), (0, 0.24, 0.556), 0.0125, 7), "#d8ccb0", "head", tag="beak")
    for i in range(5): a = (i - 2) * 0.24; p = V(math.sin(a) * 0.06, 0.135 - 0.012, 0.655 - 0.006 * i * i * 0.2); m.add(tube([(0, 0.155, 0.6), tuple(p)], 0.0018, 5), "#1a3a8a", "head"); m.add(sphere(p, (0.0105, 0.005, 0.012), 6, 8), "#22c0c8", "head")
    return go(m, {"": None, "hen": {"body": coat("#4a8a6a", "#a08468", "#a08468", "#ffffff")}}, 256)
def eyespot(P, c, R, r): # one eye of the train: gold, bronze, turquoise, deep blue
    d = (P - V(*c)) @ R; q = np.hypot(d[:, 0], (d[:, 2]) * 0.8) / r; return q
def peatrain():
    """The folded train, lying behind the bird (hangs on its hips at (0, -0.12, 0.31))."""
    m = Model("ZPeaTrain"); rng = np.random.default_rng(3)
    for i in range(34):
        u = rng.random(); a = (rng.random() - 0.5) * 2; L = 0.42 + 0.36 * u; w = 0.05 + 0.1 * u; z = 0.004 * i * 0.25; e = (a * w, -L, -0.2 * u - 0.02 + z); p = [(a * 0.02, 0.02, 0.0 + z), (a * w * 0.6, -L * 0.5, -0.05 - 0.05 * u + z), e]
        def g(P, N, e=e): q = np.hypot((P[:, 0] - e[0]) * 1.0, (P[:, 1] - e[1] - 0.034) * 0.8); C = mix(full("#2f9a58", P), "#7ab84a", sstep(0.35, 0.7, noise(P, 30, 3))); C = mix(C, "#e0b040", sstep(0.03, 0.026, q)); C = mix(C, "#18b0b8", sstep(0.021, 0.018, q)); return mix(C, "#1a2a80", sstep(0.0115, 0.0095, q))
        m.add(leaf(p, 0.027, 0.0016, prof=[0.35, 0.5, 0.6, 0.75, 1.0, 1.0, 0.35], nu=13, fold=0.12), g)
    return prop(m, "zoo")
def peafan():
    """The open fan: upright, facing +y, centre at the root of the tail."""
    m = Model("ZPeaFan")
    for ring, (L, n, off) in enumerate(((0.56, 17, 0.0), (0.45, 14, 0.5), (0.33, 11, 0.0))):
        for i in range(n):
            a = math.radians(-98 + 196 * (i + off) / (n - 1)); d = V(math.sin(a), -0.12, math.cos(a)); s = V(math.cos(a), 0, -math.sin(a)); o = V(0, 0.012 * ring, 0); e = o + d * L; p = [tuple(o + d * 0.03), tuple(o + d * L * 0.55), tuple(e)]
            def g(P, N, o=o, d=d, s=s, L=L): r = (P - o) @ d / (d @ d); x = (P - o) @ s; q = np.hypot(x, (r - L + 0.055) * 0.8); C = mix(full("#1f7a4a", P), "#6ab84a", sstep(0.3, 0.75, np.sin(r * 160 + np.abs(x) * 120) * 0.5 + 0.5) * 0.55); C = mix(C, "#1a5a3a", sstep(0.004, 0.002, np.abs(x)) * 0.8); C = mix(C, "#e0b040", sstep(0.043, 0.039, q)); C = mix(C, "#18b0b8", sstep(0.03, 0.027, q)); return mix(C, "#1a2a80", sstep(0.017, 0.0145, q))
            m.add(leaf(p, 0.042, 0.0016, up=(0, 1, 0), prof=[0.2, 0.3, 0.42, 0.55, 0.8, 1.0, 1.0, 0.4], nu=17, fold=0.05), g)
    return prop(m, "zoo")

def duck():
    b = Body(); b.bone("hips", None, (0, -0.02, 0.36), (0, -0.25, 0.4)); b.bone("chest", "hips", (0, -0.02, 0.36), (0, 0.2, 0.38)); b.bone("neck", "chest", (0, 0.2, 0.44), (0, 0.26, 0.6)); b.bone("head", "neck", (0, 0.26, 0.64), (0, 0.42, 0.64)); b.bone("wing*", "chest", (0.12, 0.12, 0.42), (0.17, -0.25, 0.44), True)
    loft(b, [(-0.44, 0.52, 0.02, 0.02), (-0.38, 0.49, 0.07, 0.05), (-0.25, 0.41, 0.155, 0.13), (-0.05, 0.37, 0.195, 0.165), (0.12, 0.375, 0.18, 0.16), (0.22, 0.4, 0.12, 0.12), (0.27, 0.42, 0.05, 0.06)], 0.04, "body", ["hips", "chest"]); b.chain([(0, 0.18, 0.44), (0, 0.24, 0.56), (0, 0.26, 0.64)], [0.1, 0.066, 0.07], 0.05, "neck", ["chest", "neck", "head"]); b.ell((0, 0.275, 0.665), (0.092, 0.108, 0.094), 0.03, "head", "head"); b.ell((0.152, -0.09, 0.43), (0.052, 0.235, 0.098), 0.014, "wing", "wing*", rot(-8, 0, 4), sym=True); b.chain([(0, -0.38, 0.5), (0, -0.44, 0.57), (0, -0.41, 0.6)], [0.03, 0.02, 0.012], 0.012, "curl", "hips")
    def coat(k):
        def g(P, N, t):
            x, y, z = P.T
            if k == 2: C = mix(full("#ffd84a", P), "#fff0a0", belly(N, 0.0, -0.6)); return mix(C, "#c89a2a", t.is_("wing") * 0.5 + t.is_("head") * sstep(0.71, 0.73, z) * 0.6)
            if k == 1: C = mix(full("#b08a5e", P), "#7a5a3c", sstep(0.4, 0.6, noise(P, 26, 3)) * 0.8); C = mix(C, "#d8bc90", belly(N, -0.2, -0.7)); C = mix(C, "#6a4c34", t.is_("head") * sstep(0.02, 0.012, np.abs(z - 0.68)) * 0.9); return mix(C, "#3a6ad8", t.is_("wing") * sstep(0.03, 0.02, np.abs(y + 0.22)))
            C = full("#e4e0da", P); C = mix(C, "#7a4632", t.is_("body", "neck") * sstep(0.1, 0.17, y)); C = mix(C, "#1c8a5a", t.is_("head") + t.is_("neck") * sstep(0.53, 0.545, z)); C = mix(C, "#ffffff", t.is_("neck") * sstep(0.018, 0.012, np.abs(z - 0.535))); C = mix(C, "#b8aca0", t.is_("wing")); C = mix(C, "#3a6ad8", t.is_("wing") * sstep(0.034, 0.026, np.abs(y + 0.2))); C = mix(C, "#ffffff", t.is_("wing") * sstep(0.012, 0.006, np.abs(np.abs(y + 0.2) - 0.04))); return mix(C, "#2c2a32", t.is_("body") * sstep(-0.3, -0.34, y) * (z > 0.45) + t.is_("curl"))
        return g
    m = Model("ZDuck"); m.body(b, coat(0), 0.011, 2600, 1.2); m.add(xf(sphere((0, 0, 0), (0.05, 0.085, 0.017), 9, 14), (0, 0.4, 0.635), rot(-6, 0, 0)), lambda P, N: mix(full("#ffb02a", P), "#c8781a", sstep(0.004, 0.002, np.abs(P[:, 2] - 0.634 + (P[:, 1] - 0.4) * 0.1))), "head", tag="bill"); look(m, (0.074, 0.325, 0.7), 0.017)
    birdlegs(b, m, 0.07, 0.0, 0.24, 0.1, 0.016, "#ff8a2a", ((-0.45, 0.95), (0.0, 1.15), (0.45, 0.95)));
    for s, S in ((1, "L"), (-1, "R")): c = s * 0.07; P = np.array([(c, 0.0, 0.012), (c - 0.045, 0.09, 0.008), (c, 0.11, 0.008), (c + 0.045, 0.09, 0.008)]); P = np.vstack([P, P - V(0, 0, 0.006)]); T = np.array([(0, 2, 1), (0, 3, 2), (4, 5, 6), (4, 6, 7)]); m.add((P, T.astype(np.int32), np.vstack([np.tile(V(0, 0, 1), (4, 1)), np.tile(V(0, 0, -1), (4, 1))])), "#ff8a2a", "f%s2" % S, tag="web")
    return go(m, {"": None, "hen": {"body": coat(1)}, "chick": {"body": coat(2)}}, 256)

# ---------------------------------------------------------------- the star of the show
def sealion():
    """Lies on its belly with the chest up; stretched out it swims (the spine is a chain: hips, chest, neck, head)."""
    b = Body(); F = lambda y, z: (0, y, z); b.bone("chest", None, F(0.02, 0.16), F(0.18, 0.22)); b.bone("hips", "chest", F(0.02, 0.15), F(-0.2, 0.1)); b.bone("tail1", "hips", F(-0.2, 0.1), F(-0.36, 0.055)); b.bone("tail2", "tail1", F(-0.36, 0.05), F(-0.5, 0.03)); b.bone("neck", "chest", F(0.18, 0.24), F(0.26, 0.38)); b.bone("head", "neck", F(0.27, 0.42), F(0.44, 0.42))
    b.curve([F(-0.42, 0.045), F(-0.3, 0.07), F(-0.12, 0.12), F(0.06, 0.165), F(0.17, 0.23), F(0.225, 0.31), F(0.265, 0.4)], [0.035, 0.062, 0.115, 0.138, 0.118, 0.088, 0.068], 7, k=0.04, tag="body", bones=["tail2", "tail1", "hips", "chest", "neck", "head"]); loft(b, [(0.215, 0.43, 0.035, 0.035), (0.245, 0.435, 0.066, 0.064), (0.3, 0.432, 0.066, 0.06), (0.355, 0.418, 0.045, 0.043), (0.4, 0.41, 0.036, 0.034), (0.42, 0.408, 0.014, 0.016)], 0.04, "head", ["head"])
    b.bone("f*1", "chest", (0.1, 0.1, 0.14), (0.22, 0.02, 0.04), True); b.bone("f*2", "f*1", (0.2, 0.04, 0.045), (0.33, -0.08, 0.012), True); b.bone("h*1", "tail2", (0.03, -0.42, 0.035), (0.09, -0.54, 0.015), True)
    b.chain([(0.08, 0.1, 0.13), (0.17, 0.06, 0.055)], [0.055, 0.04], 0.03, "flip", "f*1", sym=True); b.chain([(0.17, 0.06, 0.05), (0.26, 0.0, 0.022), (0.33, -0.09, 0.016)], [0.05, 0.05, 0.03], 0.012, "flip", ["f*1", "f*2"], sym=True, flat=(2, 0.34)); b.chain([(0.02, -0.41, 0.035), (0.07, -0.5, 0.02), (0.1, -0.56, 0.016)], [0.03, 0.038, 0.024], 0.012, "flip", "h*1", sym=True, flat=(2, 0.42)); b.ell((0.018, 0.4, 0.402), (0.024, 0.024, 0.02), 0.01, "muzzle", "head", sym=True); b.ell((0.066, 0.262, 0.42), (0.008, 0.018, 0.009), 0.004, "ear", "head", rot(-30, 0, 0), sym=True)
    def coat(a, c, d):
        def g(P, N, t): x, y, z = P.T; C = mix(full(a, P), c, sstep(0.35, 0.75, fbm(P, 6, 3)) * 0.4); C = mix(C, c, belly(N, -0.05, -0.7) * t.is_("body")); C = mix(C, d, t.is_("flip") * 0.85); C = mix(C, c, t.is_("muzzle") * 0.8); C = mix(C, "#17161c", sstep(0.013, 0.009, np.hypot(x * 0.75, z - 0.42)) * (y > 0.408)); return mix(C, "#17161c", sstep(0.0035, 0.002, np.abs(z - 0.393 + np.abs(x) * 0.12)) * (y > 0.36))
        return g
    m = Model("ZSeaLion"); m.body(b, coat("#5a4a4e", "#8a7672", "#3a3036"), 0.0085, 4000, 1.2); look(m, (0.052, 0.335, 0.447), 0.0145)
    for s in (1, -1):
        for i in range(4): a = V(s * 0.034, 0.402 - i * 0.004, 0.404 - i * 0.005); m.add(tube([tuple(a), tuple(a + V(s * 0.05, -0.006 - i * 0.004, -0.008 - i * 0.01))], [0.0014, 0.0006], 5), "#f0e8dc", "head")
    return go(m, {"": None, "pup": {"body": coat("#7a5c48", "#a88a70", "#4a362c")}})

ALL = [rhino, tiger, bear, capybara, goat, sheep, llama, redpanda, kangaroo, kangaroo_mum, ostrich, peacock, peatrain, peafan, duck, sealion]
