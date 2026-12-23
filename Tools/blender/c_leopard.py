from lizards import *
def make():
    b = Body(); P5 = [(0.045, -0.005), (0.042, 0.022), (0.026, 0.042), (0.004, 0.047), (-0.018, 0.036)]; H5 = [(0.05, -0.02), (0.056, 0.006), (0.046, 0.03), (0.024, 0.044), (-0.002, 0.044)]
    f = dict(hip=(0.045, 0.145, 0.075), knee=(0.125, 0.12, 0.085), ankle=(0.14, 0.175, 0.022), r=(0.034, 0.024, 0.018), toes=P5, tr=0.0085)
    h = dict(hip=(0.045, -0.105, 0.07), knee=(0.135, -0.075, 0.09), ankle=(0.145, -0.145, 0.024), r=(0.042, 0.029, 0.02), toes=H5, tr=0.0085)
    lizard(b, [(-0.17, 0.068, 0.045, 0.042), (-0.1, 0.072, 0.066, 0.052), (0.02, 0.078, 0.078, 0.06), (0.12, 0.08, 0.066, 0.055), (0.2, 0.09, 0.045, 0.042)],
           [(0.2, 0.095, 0.05, 0.042), (0.265, 0.108, 0.086, 0.06), (0.32, 0.108, 0.084, 0.06), (0.385, 0.097, 0.058, 0.045), (0.435, 0.088, 0.038, 0.032), (0.455, 0.086, 0.017, 0.015)],
           [(-0.56, 0.02, 0.004, 0.004), (-0.5, 0.024, 0.018, 0.017), (-0.4, 0.034, 0.044, 0.036), (-0.3, 0.045, 0.056, 0.045), (-0.215, 0.055, 0.043, 0.038), (-0.16, 0.065, 0.044, 0.04)], f, h)
    b.ell((0.058, 0.323, 0.138), (0.031, 0.036, 0.03), 0.02, "brow", "head", sym=True); b.ell((0.067, 0.327, 0.129), (0.028, 0.03, 0.028), 0.004, "sock", "head", cut=True, sym=True)
    m = Model("LeopardGecko")
    def paint(base, dark, band, bel, spot=1.0, tailband=1.0):
        B, D, Y, W = map(hexc, (base, dark, band, bel))
        def f_(P, N, t):
            y = P[:, 1]; C = lerp(np.tile(B, (len(P), 1)), np.tile(Y, (len(P), 1)), sstep(0.35, 0.65, fbm(P, 7, 4)))
            bd = np.sin((y + 0.02 * noise(P, 14, 9)) * 21 + 1.2) * (t.is_("body", "tail", "neck")); wide = sstep(0.1, 0.6, bd) * sstep(0.2, -0.05, N[:, 2] * -1); C = lerp(C, np.tile(lerp(Y, V(1, 1, 1), 0.35), (len(P), 1)), wide * 0.55)
            s, i = spots(P, 24, 5, 0.37); C = lerp(C, np.tile(D, (len(P), 1)), s * spot * sstep(-0.35, 0.1, N[:, 2]) * (1 - t.is_("tail") * 0.35)); s2, _ = spots(P, 46, 11, 0.3); C = lerp(C, np.tile(D, (len(P), 1)), s2 * spot * 0.8 * t.is_("head", "brow", "fleg", "hleg") * sstep(-0.2, 0.2, N[:, 2]))
            tb = t.is_("tail") * sstep(0.25, 0.55, np.sin(y * 44)) * tailband * sstep(-0.5, 0.2, N[:, 2]); C = lerp(C, np.tile(lerp(D, W, 0.12), (len(P), 1)), tb * 0.75)
            C = lerp(C, np.tile(W, (len(P), 1)), np.maximum(belly(N), t.is_("ffoot", "hfoot") * 0.55)); C = lerp(C, np.tile(W, (len(P), 1)), sstep(0.012, 0.004, np.abs(t.d("brow"))) * 0 + sstep(0.036, 0.031, np.linalg.norm((np.abs(P) - V(0.067, 0.327, 0.131)) * V(1, 1, 1), axis=-1)) * 0.9 * (P[:, 2] > 0.1))
            C = lerp(C, np.tile(D * 0.55, (len(P), 1)), mouth(P, [(0.285, 0.092), (0.31, 0.083), (0.35, 0.079), (0.4, 0.0765), (0.455, 0.081)]) * 0.9); return lerp(C, np.tile(D * 0.4, (len(P), 1)), sstep(0.006, 0.004, np.linalg.norm(np.abs(P) - V(0.018, 0.446, 0.098), axis=-1)))
        return f_
    m.body(b, paint("#f2b43c", "#3a2a2a", "#f8d670", "#fdf3e4"), 0.0085, 6000, 1.3); eyes(m, (0.06, 0.327, 0.128), 0.029, (1, 0.45, 0.12), "#c9c2a6", slit=0.75, size=0.86, pupil="#120e14"); claws(m, f, "f", s=0.012, r=0.004); claws(m, h, "h", s=0.012, r=0.004)
    return critter(m, {"": None, "albino": {"body": paint("#ffd9a0", "#f0a070", "#fff0b8", "#fff8f0", 0.8), "eye": paint_eye("#ff8fa0")}, "blizzard": {"body": paint("#e9e6ea", "#d8d4dc", "#f4f2f6", "#ffffff", 0.35, 0.3), "eye": "#1a1822"}})
def paint_eye(c):
    """Same eyes, other colour: used by the morph skins (both sides share one painter)."""
    fs = [eye((s * 0.06, 0.327, 0.128), (s, 0.45, 0.12), c, slit=0.75, size=0.86, pupil="#a02838") for s in (1, -1)]
    return lambda P, N: np.where(P[:, :1] > 0, fs[0](P, N), fs[1](P, N))
