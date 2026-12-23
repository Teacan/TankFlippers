"""Terrarium decor: hides, wood, stones, bowls and the silly things. Foot at the origin, metres."""
from p_plants import *

def bark(a="#a8794e", b="#6a4630", c="#d8b07c", f=26):
    """Cork oak: long ridges, light plates, dark furrows."""
    def g(P, N, t=None, ax=(1, 0, 0)): q = P * (1 - 0.72 * V(*ax)); d, e, i = cells(q, f, 3, 0.8); C = lerp(full(a, P), full(c, P), np.clip(i * 0.8, 0, 1)); C = mix(C, b, sstep(0.16, 0.02, e - d)); return mix(C, b, sstep(0.45, 0.75, noise(q, f * 2.4, 6)) * 0.35)
    return g
def barkbump(f, amp, ax=(1, 0, 0), s=3): return lambda P: (lambda q: -amp * sstep(0.16, 0.0, (lambda r: r[1] - r[0])(cells(q, f, s, 0.8))) + (noise(q, f * 2.2, 7) - 0.5) * amp * 0.8)(P * (1 - 0.72 * V(*ax)))
def mossy(C, P, N, k=1.0, f=22): return mix(C, "#6fae34", sstep(0.35, 0.75, N[:, 2]) * sstep(0.45, 0.62, noise(P, f, 12)) * k)
def stone(a, b, c, f=14, band=None):
    def g(P, N, t=None):
        C = lerp(full(a, P), full(b, P), sstep(0.3, 0.7, fbm(P, f, 3))); C = mix(C, c, sstep(0.6, 0.72, noise(P, f * 5, 5)) * 0.5)
        if band: C = mix(C, band, sstep(0.3, 0.75, np.sin(P[:, 2] * 210 + 5 * noise(P, 12, 4))) * 0.7)
        return mix(C, "#ffffff", sstep(0.5, 1.0, N[:, 2]) * 0.12)
    return g

def corktunnel():
    m = Model("TCorkTunnel"); b = Body(); L = 0.17
    b.chain([(-L, 0, 0.062), (0, 0.004, 0.066), (L, 0, 0.06)], [0.088, 0.094, 0.086], 0.01); b.chain([(-L - 0.1, 0, 0.056), (0, 0.004, 0.058), (L + 0.1, 0, 0.054)], [0.068, 0.073, 0.066], 0.006, cut=True); b.box((0, 0, -0.1), (0.4, 0.3, 0.1), 0.001, cut=True); b.box((-L - 0.1, 0, 0.1), (0.085, 0.3, 0.3), 0.001, R=rot(0, 8, 6), cut=True); b.box((L + 0.1, 0, 0.1), (0.085, 0.3, 0.3), 0.001, R=rot(0, -6, 9), cut=True); b.box((0.05, 0.075, 0.13), (0.03, 0.05, 0.02), 0.018, 0.012, R=rot(-40, 0, 12), cut=True)
    b.noise = barkbump(26, 0.0085); g = bark(); m.body(b, lambda P, N, t: mossy(mix(g(P, N), "#7a5236", (np.linalg.norm((P - V(0, 0.003, 0.058))[:, 1:], axis=-1) < 0.077) * 0.75), P, N, 0.9), 0.006, 5200, 1.1); return prop(m, "decor")
def climbbranch():
    m = Model("TClimbBranch"); b = Body(); b.curve([(-0.16, 0.02, 0.012), (-0.09, 0.0, 0.07), (0.0, -0.01, 0.12), (0.09, 0.0, 0.2), (0.15, 0.02, 0.29)], [0.021, 0.024, 0.021, 0.017, 0.009], 6, k=0.02); b.curve([(0.01, -0.01, 0.125), (-0.04, 0.02, 0.19), (-0.1, 0.03, 0.235), (-0.15, 0.02, 0.3)], [0.017, 0.015, 0.012, 0.007], 5, k=0.02); b.curve([(0.1, 0.0, 0.21), (0.15, -0.03, 0.2), (0.2, -0.05, 0.225)], [0.013, 0.011, 0.006], 5, k=0.015); b.curve([(0.02, -0.01, 0.13), (0.07, 0.03, 0.07), (0.1, 0.05, 0.01)], [0.018, 0.017, 0.02], 5, k=0.02); b.curve([(-0.07, 0.03, 0.22), (-0.06, 0.05, 0.28), (-0.03, 0.05, 0.31)], [0.0095, 0.008, 0.005], 4, k=0.012); b.ell((-0.16, 0.02, 0.0), (0.04, 0.035, 0.018), 0.02); b.ell((0.1, 0.05, 0.0), (0.036, 0.032, 0.016), 0.02)
    b.noise = lambda P: (noise(P, 60, 3) - 0.5) * 0.005; m.body(b, lambda P, N, t: mossy(mix(lerp(full("#9a7350", P), full("#c49a6c", P), sstep(0.3, 0.7, fbm(P, 30, 4))), "#d4dcb0", spots_(P, 40, 8, 0.26)[0] * 0.8), P, N, 0.8, 26), 0.0052, 4200, 1.2)
    for p, s in (((0.1, 0.0, 0.215), 1), ((-0.1, 0.03, 0.24), 0.8)):
        for i in range(7): a = i * 51; blade(m, arc(p, a, 0.055 * s, 50, 90, 4), 0.006 * s, ramp("#3a8a3c", "#a8d85a"), 0.0014, nu=6, prof=[0.8, 1, 0.6, 0])
    return prop(m, "decor")
def mopani():
    m = Model("TMopani"); b = Body(); K = dict(k=0.02)
    b.curve([(-0.13, 0.03, 0.02), (-0.06, 0.0, 0.065), (0.01, 0.005, 0.1), (0.07, -0.01, 0.085), (0.13, 0.0, 0.03), (0.16, 0.01, 0.0)], [0.026, 0.032, 0.036, 0.03, 0.024, 0.026], 5, **K); b.curve([(-0.05, 0.0, 0.07), (-0.08, -0.05, 0.03), (-0.1, -0.085, 0.0)], [0.026, 0.02, 0.022], 5, **K); b.curve([(0.02, 0.0, 0.095), (0.03, 0.06, 0.04), (0.03, 0.09, 0.0)], [0.027, 0.02, 0.022], 5, **K)
    b.curve([(0.0, 0.0, 0.11), (-0.02, 0.01, 0.16), (-0.065, 0.02, 0.195), (-0.085, 0.01, 0.23)], [0.026, 0.018, 0.012, 0.006], 5, **K); b.curve([(0.05, -0.005, 0.1), (0.075, -0.02, 0.15), (0.06, -0.03, 0.195)], [0.022, 0.014, 0.006], 5, **K); b.curve([(-0.02, 0.01, 0.16), (0.015, 0.03, 0.2), (0.02, 0.035, 0.225)], [0.013, 0.009, 0.005], 4, k=0.012); b.curve([(0.1, -0.005, 0.06), (0.13, -0.05, 0.05), (0.15, -0.075, 0.07)], [0.018, 0.012, 0.006], 4, k=0.015)
    b.ell((0.01, 0.035, 0.1), (0.016, 0.022, 0.014), 0.012, cut=True); b.ell((-0.055, 0.03, 0.06), (0.012, 0.018, 0.011), 0.01, cut=True); b.noise = lambda P: 0.0032 * np.sin(np.linalg.norm(P[..., 1:] - V(0, 0.05), axis=-1) * 420 + 5 * noise(P, 18, 3)) + (noise(P, 32, 6) - 0.5) * 0.005
    m.body(b, lambda P, N, t: mix(mix(lerp(full("#8a5636", P), full("#c89460", P), sstep(0.3, 0.7, noise(P, 26, 9))), "#5a3422", sstep(0.35, 0.95, -np.sin(np.linalg.norm(P[:, 1:] - V(0, 0.05), axis=-1) * 420 + 5 * noise(P, 18, 3))) * 0.6), "#ecd0a0", sstep(0.17, 0.23, P[:, 2]) * 0.7), 0.0054, 5200, 1.2); return prop(m, "decor")
def rocks_(name, specs, pa, vox=0.0062, tris=3600, rough=0.006, f=22):
    m = Model(name); b = Body()
    for c, h, r in specs: b.box(c, h, min(h) * 0.72, 0.004, R=rot(*r))
    b.box((0, 0, -0.1), (0.6, 0.6, 0.1), 0.0, cut=True); b.noise = lambda P: (fbm(P, f, 5) - 0.5) * rough * 2; m.body(b, pa, vox, tris, 1.1); return m, b
def baskrocks(): m, b = rocks_("TBaskRocks", [((0, 0, 0.03), (0.125, 0.09, 0.034), (0, 3, 8)), ((-0.015, -0.008, 0.083), (0.098, 0.07, 0.024), (3, -5, -14)), ((0.012, 0.004, 0.122), (0.078, 0.056, 0.017), (-4, 4, 22)), ((0.125, 0.05, 0.018), (0.036, 0.03, 0.022), (0, 0, 30))], stone("#c88a58", "#e4b684", "#9a5c3a", 12, "#b86a42")); return prop(m, "decor")
def slatecave(): m, b = rocks_("TSlateCave", [((-0.1, 0.0, 0.05), (0.022, 0.075, 0.055), (0, 10, 6)), ((0.105, -0.005, 0.045), (0.024, 0.07, 0.05), (0, -8, -8)), ((0.0, -0.062, 0.05), (0.09, 0.018, 0.05), (-6, 0, 2)), ((0.005, 0.004, 0.108), (0.15, 0.1, 0.0125), (3, 3, 5)), ((-0.012, -0.01, 0.133), (0.12, 0.08, 0.0115), (-3, -4, -12)), ((0.03, -0.015, 0.155), (0.07, 0.055, 0.0105), (2, 5, 20))], lambda P, N, t: mossy(stone("#4e5a6a", "#7a8696", "#a8b0ba", 16)(P, N), P, N, 0.75, 20), rough=0.004, f=30); return prop(m, "decor")
def waterbowl():
    m, b = rocks_("TWaterBowl", [((0, 0, 0.022), (0.105, 0.085, 0.032), (0, 0, 10)), ((0.075, 0.045, 0.026), (0.04, 0.034, 0.036), (0, 6, 30)), ((-0.08, 0.03, 0.02), (0.038, 0.04, 0.028), (4, 0, -20)), ((-0.05, -0.06, 0.018), (0.045, 0.03, 0.026), (0, 0, 14))], stone("#8a7a68", "#b4a48c", "#6a5c4e", 16), rough=0.005) if False else (Model("TWaterBowl"), Body())
    for c, h, r in [((0, 0, 0.018), (0.1, 0.082, 0.034), (0, 0, 10)), ((0.08, 0.045, 0.024), (0.036, 0.032, 0.034), (0, 6, 30)), ((-0.082, 0.034, 0.018), (0.034, 0.038, 0.028), (4, 0, -20)), ((-0.06, -0.06, 0.014), (0.042, 0.028, 0.026), (0, 0, 14))]: b.box(c, h, min(h) * 0.72, 0.012, R=rot(*r))
    b.ell((0, 0, 0.058), (0.078, 0.062, 0.036), 0.008, "bowl", cut=True); b.box((0, 0, -0.1), (0.6, 0.6, 0.1), 0.0, cut=True); b.noise = lambda P: (fbm(P, 24, 5) - 0.5) * 0.008; st = stone("#8a7a68", "#b8a890", "#6a5c4e", 16); m.body(b, lambda P, N, t: mossy(st(P, N), P, N, 0.55, 24), 0.0056, 3200, 1.1); a = np.linspace(0, 2 * np.pi, 25)[:-1]; P = np.vstack([[(0, 0, 0.043)], np.stack([np.cos(a) * 0.05, np.sin(a) * 0.04, 0 * a + 0.043], -1), np.stack([np.cos(a) * 0.079, np.sin(a) * 0.063, 0 * a + 0.0432], -1)]); T = [(0, 1 + i, 1 + (i + 1) % 24) for i in range(24)]; [T.extend([(1 + i, 25 + i, 25 + (i + 1) % 24), (1 + i, 25 + (i + 1) % 24, 1 + (i + 1) % 24)]) for i in range(24)]; C = np.vstack([full("#4fb8e4", P[:25]), full("#c4f0fb", P[25:])]); C[3] = C[4] = C[5] = (0.95, 1, 1); m.add((P, np.array(T, np.int32), np.tile(V(0, 0, 1.0), (len(P), 1))), C); return prop(m, "decor")
def cloth(P0, nu, nv, col, th=0.0032):
    P = P0.reshape(-1, 3); T = grid_tris(nu, nv); N = normals(P, T); fl = N[:, 2].mean() < 0; T = T[:, ::-1] if fl else T; N = -N if fl else N; Q = P - N * th; rim = [];
    return (np.vstack([P, Q]), np.vstack([T, T[:, ::-1] + len(P)]).astype(np.int32), np.vstack([N, -N])), np.vstack([col, col * 0.86])
def hammock():
    m = Model("THammock"); b = Body()
    for s in (1, -1): b.chain([(s * 0.16, 0, 0), (s * 0.145, 0, 0.09), (s * 0.15, 0.0, 0.13)], [0.0125, 0.011, 0.0095], 0.01); b.chain([(s * 0.147, 0, 0.1), (s * 0.158, 0.052, 0.17)], [0.0095, 0.0075], 0.01); b.chain([(s * 0.147, 0, 0.1), (s * 0.158, -0.052, 0.17)], [0.0095, 0.0075], 0.01); b.ell((s * 0.16, 0, 0), (0.034, 0.034, 0.012), 0.014)
    b.noise = lambda P: (noise(P, 70, 3) - 0.5) * 0.0032; m.body(b, lambda P, N, t: lerp(full("#7a5538", P), full("#b0855a", P), sstep(0.3, 0.7, noise(P, 46, 4))), 0.005, 2400, 1.2); nu, nv = 25, 9; u = np.linspace(-1, 1, nu)[:, None]; v = np.linspace(-1, 1, nv)[None]; X = np.stack([u * 0.142 + 0 * v, v * (0.062 - 0.022 * u ** 4), 0.075 + 0.082 * u ** 2 + 0.024 * v ** 2 * (1 - 0.4 * u ** 2)], -1); st = np.repeat(np.arange(nu), nv); pal = [hexc(c) for c in ("#e8503a", "#fff1d8", "#f2b63c", "#fff1d8", "#2fa8a0", "#fff1d8")]; q, C = cloth(X, nu, nv, np.array([pal[(i // 2) % 6] for i in st])); m.add(q, C)
    for s in (1, -1):
        for w in (1, -1): m.add(tube([(s * 0.139, w * 0.038, 0.156), (s * 0.157, w * 0.05, 0.168)], 0.0026, 6), "#e8d8b0")
    return prop(m, "decor")
def coconut():
    m = Model("TCoconutHide"); b = Body(); b.ell((0, 0, 0.052), (0.082, 0.076, 0.072), 0.01); b.ell((0, 0, 0.05), (0.069, 0.064, 0.06), 0.004, cut=True); b.ell((0.0, 0.08, 0.024), (0.036, 0.05, 0.04), 0.006, cut=True); b.box((0, 0, -0.1), (0.3, 0.3, 0.1), 0.001, cut=True); b.noise = lambda P: (noise(P * V(1, 1, 0.3), 90, 3) - 0.5) * 0.0045
    m.body(b, lambda P, N, t: mix(mix(lerp(full("#6a4226", P), full("#b07c48", P), sstep(0.35, 0.7, noise(P * V(1, 1, 0.22), 110, 5))), "#fff6e4", ((np.linalg.norm((P - V(0, 0, 0.05)) / V(0.069, 0.064, 0.06), axis=-1) < 1.045) & (N @ V(0, 0, 0) == 0)) * (np.einsum("ij,ij->i", N, P - V(0, 0, 0.05)) < 0) * 0.92), "#3a2214", sstep(0.012, 0.009, np.min([np.linalg.norm(P - V(*c), axis=-1) for c in ((0.012, -0.022, 0.121), (-0.016, -0.02, 0.121), (-0.002, 0.006, 0.124))], 0))), 0.005, 3600, 1.1)
    for i in range(6): a = i * 60; blade(m, arc((0.03, -0.04, 0.115), a, 0.05, 40, 80, 4), 0.006, ramp("#4a9a3c", "#b4e06a"), 0.0014, nu=6, prof=[0.8, 1, 0.6, 0])
    return prop(m, "decor")
def sandarch():
    m = Model("TSandArch"); b = Body(); b.curve([(-0.13, 0.01, 0.0), (-0.115, 0.0, 0.08), (-0.05, -0.005, 0.15), (0.035, 0.0, 0.16), (0.1, 0.01, 0.1), (0.125, 0.01, 0.0)], [0.055, 0.042, 0.035, 0.034, 0.04, 0.052], 6, k=0.02); b.ell((-0.15, 0.02, 0.0), (0.07, 0.06, 0.035), 0.03); b.ell((0.15, 0.0, 0.0), (0.06, 0.07, 0.028), 0.03); b.box((0, 0, -0.1), (0.5, 0.4, 0.1), 0.0, cut=True); b.noise = lambda P: 0.0042 * np.sin(P[..., 2] * 230 + 4 * noise(P, 12, 4)) + (noise(P, 26, 6) - 0.5) * 0.006; m.body(b, stone("#d8783e", "#f0aa62", "#b4532a", 13, "#b8502c"), 0.0062, 4600, 1.1); return prop(m, "decor")
def cowskull():
    m = Model("TCowSkull"); b = Body(); b.ell((0, -0.03, 0.055), (0.052, 0.05, 0.042), 0.02); b.chain([(0, 0.0, 0.05), (0, 0.085, 0.032), (0, 0.125, 0.026)], [0.037, 0.025, 0.02], 0.02); b.ell((0.036, -0.005, 0.066), (0.024, 0.024, 0.02), 0.014, sym=True); b.ell((0.042, 0.004, 0.064), (0.0185, 0.018, 0.016), 0.006, "eye", cut=True, sym=True); b.ell((0.0105, 0.118, 0.044), (0.0072, 0.022, 0.013), 0.004, cut=True, sym=True); b.curve([(0.035, -0.055, 0.075), (0.085, -0.06, 0.085), (0.13, -0.045, 0.105), (0.15, -0.02, 0.145)], [0.0165, 0.0145, 0.0095, 0.002], 5, k=0.012, tag="horn", sym=True) if False else None
    for s in (1, -1): b.curve([(s * 0.035, -0.055, 0.075), (s * 0.085, -0.06, 0.085), (s * 0.13, -0.045, 0.105), (s * 0.15, -0.02, 0.145)], [0.0165, 0.0145, 0.0095, 0.002], 5, k=0.012, tag="horn")
    b.box((0, 0, -0.1), (0.4, 0.4, 0.1), 0.0, cut=True); b.noise = lambda P: (noise(P, 60, 3) - 0.5) * 0.002; m.body(b, lambda P, N, t: mix(mix(mix(full("#f4ead4", P), "#d8c4a0", sstep(0.45, 0.75, noise(P, 26, 4)) * 0.6), "#5a4030", sstep(0.004, -0.001, np.linalg.norm((np.abs(P) * V(1, 0, 0) + P * V(0, 1, 1) - V(0.042, 0.004, 0.064)) / V(0.0185, 0.018, 0.016), axis=-1) * 0.018 - 0.0185) * 0.85), "#8a6a4a", t.is_("horn") * (0.25 + 0.7 * sstep(0.09, 0.15, np.abs(P[:, 0])))), 0.0052, 3800, 1.1)
    m.add(tube(spline([(-0.02, -0.05, 0.095), (0.004, -0.02, 0.099), (0.012, 0.02, 0.078)], 4), [0.0016, 0.0009], 5), "#a08a68"); return prop(m, "decor")
def ruin():
    m = Model("TJungleRuin"); b = Body(); r = rnd(3)
    def block(c, h, R=0): b.box(c, h, 0.007, 0.0015, "stone", R=rot(0, 0, R))
    for s in (1, -1):
        for j in range(3): block((s * (0.082 - 0.004 * j), 0.0, 0.024 + j * 0.045), (0.031 - 0.002 * j, 0.056, 0.0215), r.rand() * 5 - 2.5)
        block((s * 0.125, 0.045, 0.018), (0.024, 0.026, 0.02), s * 20)
    for j in range(2): block((-0.0 + 0.0 * j, -0.05, 0.03 + 0.055 * j), (0.06, 0.012, 0.027))
    block((0, 0.0, 0.153), (0.118, 0.066, 0.0165), 1.5); block((0.0, -0.004, 0.186), (0.082, 0.05, 0.0165), -2); b.ell((0, 0.038, 0.195), (0.036, 0.026, 0.036), 0.008, "face"); b.ell((0.0125, 0.0635, 0.203), (0.0075, 0.006, 0.0065), 0.003, "face", cut=True, sym=True); b.box((0, 0.066, 0.182), (0.017, 0.006, 0.0036), 0.002, 0.002, "face", cut=True); b.chain([(0, 0.06, 0.203), (0, 0.068, 0.192)], [0.004, 0.0062], 0.004, "face"); b.ell((0, 0.02, 0.233), (0.03, 0.02, 0.013), 0.008, "face"); b.box((0, 0, -0.1), (0.4, 0.4, 0.1), 0.0, cut=True)
    b.noise = lambda P: (noise(P, 45, 5) - 0.5) * 0.0045; st = stone("#8a8674", "#aeaa94", "#6c6a5c", 20); m.body(b, lambda P, N, t: mossy(mix(st(P, N), "#565444", sstep(0.45, 0.7, noise(P * V(1, 1, 0.3), 30, 7)) * 0.4), P, N, 1.0, 16), 0.0056, 6200, 1.1)
    for a, p in ((150, (0.095, 0.05, 0.168)), (20, (-0.1, 0.055, 0.165)), (200, (-0.06, 0.05, 0.2))):
        C = spline([p, V(*p) + V(0.005, 0.024, -0.02), V(*p) + V(-0.006, 0.026, -0.075), V(*p) + V(0.004, 0.024, -0.12)], 4); m.add(tube(C, [0.0026, 0.0016], 5), "#5a7a34"); [blade(m, [tuple(C[i]), tuple(C[i] + V((-1) ** i * 0.012, 0.008, 0.002)), tuple(C[i] + V((-1) ** i * 0.022, 0.009, -0.007))], 0.0088, ramp("#3a8a34", "#8ed04a"), 0.0012, nu=5, prof=[0.4, 1, 0.8, 0]) for i in range(2, len(C), 2)]
    return prop(m, "decor")
def bamboo():
    m = Model("TBamboo"); r = rnd(5); soil(m, 0.055)
    for i, (x, y, H, R) in enumerate(((0, 0, 0.31, 0.0125), (0.034, 0.014, 0.25, 0.0105), (-0.032, 0.01, 0.28, 0.011), (0.012, -0.03, 0.22, 0.0095), (-0.018, -0.026, 0.18, 0.009))):
        l = 0.052; z = 0; lx, ly = (r.rand() - 0.5) * 0.05, (r.rand() - 0.5) * 0.05; pr = []
        while z < H: pr += [(R * 1.22, z), (R, z + 0.004), (R * 0.95, z + l * 0.5), (R, z + l - 0.004)]; z += l
        pr += [(R * 1.1, z), (R * 0.6, z + 0.001), (0.001, z - 0.006)]; P, T, N = lathe(pr, 12); hz = (P[:, 2] % l) / l; C = mix(lerp(full("#7ab84a", P), full("#b4d86a", P), sstep(0.2, 0.8, hz)), "#e8e8a0", (np.minimum(hz, 1 - hz) < 0.09) * 0.75); P = P + np.stack([x + lx * P[:, 2], y + ly * P[:, 2], 0 * P[:, 2]], -1); m.add((P, T, N), C)
        for k in range(3): zz = H * (0.55 + 0.2 * k); a = r.rand() * 360; o = V(x + lx * zz, y + ly * zz, zz); st = arc(o, a, 0.045, 40, 30, 4); m.add(tube(st, [0.0022, 0.0012], 5), "#8ab84a"); [blade(m, arc(st[j], a + w, 0.052, 12, 60, 4), 0.0062, ramp("#4a9a38", "#a4dc5c"), 0.0012, nu=6, prof=[0.5, 1, 0.7, 0]) for j, w in ((2, 50), (3, -8), (2, -55))]
    return prop(m, "decor")
def liana():
    m = Model("TLiana"); b = Body(); u = np.linspace(0, 1, 40); C0 = np.stack([np.interp(u, [0, 0.2, 0.5, 0.8, 1], [-0.17, -0.14, 0.0, 0.14, 0.175]), 0 * u, 0.0 + 0.225 * np.sin(math.pi * u) ** 0.7], -1)
    for k in range(3): a = u * 15 + k * 2.09; b.chain([tuple(p) for p in C0 + np.stack([np.cos(a) * 0.0105 * 0.6, np.sin(a) * 0.0125, np.cos(a) * 0.0105], -1)], [0.0098] * 40, 0.003, "v%d" % k)
    for s in (1, -1): b.ell((s * 0.172, 0, 0.0), (0.036, 0.032, 0.018), 0.02)
    m.body(b, lambda P, N, t: mossy(mix(lerp(full("#8a6238", P), full("#a9804e", P), sstep(0.3, 0.7, noise(P, 50, 4))), "#6a4a2c", t.is_("v1") * 0.6), P, N, 0.85, 24), 0.0054, 5200, 1.2); r = rnd(6)
    for i in range(5, 36, 3): p = C0[i]; a = r.rand() * 6.28; heartleaf(m, p + V(math.sin(a) * 0.016, math.cos(a) * 0.018, 0.008), 0.0125, 0.032, a, ramp("#2f8a34", "#7ccc48", mid="#b8e87a"), r)
    for i, a in ((14, 0.3), (24, 3.4)): p = C0[i] + V(0, 0, 0.012); [blade(m, [tuple(p), tuple(p + V(math.sin(a + q) * 0.012, math.cos(a + q) * 0.012, 0.008)), tuple(p + V(math.sin(a + q) * 0.023, math.cos(a + q) * 0.023, 0.007))], 0.0072, ramp("#ff5a8a", "#ffd0e0"), 0.0012, nu=5, prof=[0.4, 1, 0.8, 0]) for q in np.arange(5) * 1.257]; m.add(sphere(tuple(p + V(0, 0, 0.006)), 0.005, 6, 8), "#ffe04a")
    return prop(m, "decor")
def mushrooms():
    m = Model("TMushrooms"); b = Body(); b.chain([(-0.06, 0, 0.012), (0.06, 0.006, 0.014)], [0.024, 0.02], 0.01); b.noise = lambda P: (noise(P * V(0.4, 1, 1), 60, 3) - 0.5) * 0.007; m.body(b, lambda P, N, t: mossy(lerp(full("#6a4a34", P), full("#94704e", P), noise(P * V(0.3, 1, 1), 70, 4)), P, N, 1.0, 30), 0.0055, 1000, 1.2)
    for x, y, H, R, lx in ((0, 0.004, 0.115, 0.034, 0.012), (-0.036, 0.008, 0.08, 0.026, -0.02), (0.036, 0.0, 0.07, 0.023, 0.022), (0.014, 0.024, 0.046, 0.016, 0.004), (-0.016, 0.026, 0.036, 0.013, -0.006), (0.055, 0.012, 0.038, 0.013, 0.012)):
        t_ = V(x + lx, y, H); m.add(tube(spline([(x, y, 0.02), (x + lx * 0.3, y, H * 0.5), tuple(t_)], 4), [R * 0.24, R * 0.17, R * 0.2], 9), lambda P, N: lerp(full("#dff4ea", P), full("#9fe8d8", P), sstep(0.02, 0.1, P[:, 2]))); L = xf(lathe([(R * 0.2, -R * 0.02), (R * 0.75, -R * 0.12), (R, -R * 0.06), (R * 1.02, R * 0.04), (R * 0.86, R * 0.36), (R * 0.5, R * 0.62), (0.0004, R * 0.72)], 20), tuple(t_), rot(0, 60 * lx * 10, 0)); P = L[0]; q = spots_(P, 0.62 / R, 4, 0.33)[0]; C = mix(full("#3ad0c8", P), "#eafff4", q * (P[:, 2] > H + R * 0.05)); C = mix(C, "#1c8a9a", sstep(H + R * 0.3, H - R * 0.05, P[:, 2]) * 0.5); m.add(L, C, glow=0.62)
    return prop(m, "decor")
def termite():
    m = Model("TTermiteMound"); b = Body(); r = rnd(2)
    for x, y, H, R in ((0, 0, 0.26, 0.052), (0.048, 0.012, 0.18, 0.038), (-0.046, 0.0, 0.2, 0.04), (0.012, -0.038, 0.15, 0.036), (-0.022, 0.04, 0.12, 0.034)): b.chain([(x * 1.3, y * 1.3, 0), (x, y, H * 0.5), (x * 0.8, y * 0.8, H)], [R * 1.25, R * 0.8, R * 0.24], 0.02)
    b.ell((0, 0.075, 0.03), (0.026, 0.05, 0.03), 0.01, "door", cut=True)
    for p in ((0.03, 0.05, 0.1), (-0.05, 0.035, 0.12), (0.0, 0.045, 0.17), (0.07, 0.03, 0.07)): b.ell(p, (0.0085, 0.02, 0.0085), 0.004, cut=True)
    b.box((0, 0, -0.1), (0.4, 0.4, 0.1), 0.0, cut=True); b.noise = lambda P: (fbm(P * V(1, 1, 0.6), 34, 5) - 0.5) * 0.017; m.body(b, stone("#b4623a", "#d88a56", "#8a4226", 18), 0.006, 5200, 1.1); return prop(m, "decor")
def leafpile():
    m = Model("TLeafPile"); r = rnd(8); cs = [("#8a4a1e", "#d88a3a"), ("#a8381c", "#f07a2c"), ("#7a5a2a", "#d8b050"), ("#5e3a20", "#a8703c"), ("#c8881c", "#ffd04a")]
    for i in range(44): q = 0.105 * math.sqrt(r.rand()); a = r.rand() * 6.28; z = 0.004 + 0.034 * (1 - q / 0.105) * r.rand() + 0.003 * (i % 4); y = r.rand() * 360; c = V(math.sin(a) * q, math.cos(a) * q, z); d = V(math.sin(math.radians(y)), math.cos(math.radians(y)), (r.rand() - 0.5) * 0.5); L = 0.036 + 0.024 * r.rand(); w = r.rand() * 0.01; k = cs[r.randint(5)]; blade(m, [tuple(c - d * L * 0.5), tuple(c + V(0, 0, w)), tuple(c + d * L * 0.5 + V(0, 0, -w * 0.4 + 0.004))], L * 0.27, ramp(k[0], k[1], mid=k[0]), 0.0011, up=((r.rand() - 0.5) * 0.6, (r.rand() - 0.5) * 0.6, 1), nu=9, prof=[0.16, 0.7, 1, 0.8, 0.42, 0.0], fold=0.26)
    for i in range(2): m.add(sphere((0.03 - 0.07 * i, 0.03 * i - 0.01, 0.032), (0.0098, 0.0098, 0.012), 8, 10, rot(60, 20, 0)), "#b07838"); m.add(xf(lathe([(0.0008, 0.011), (0.0085, 0.008), (0.0112, 0.0), (0.0095, -0.001)], 10), (0.03 - 0.07 * i, 0.03 * i - 0.01, 0.032), rot(60, 20, 0)), "#6a4424")
    return prop(m, "decor")
def beachchair():
    m = Model("TBeachChair"); w = "#e8d2a4"
    for s in (1, -1): m.add(tube([(s * 0.036, 0.07, 0.02), (s * 0.036, -0.03, 0.036), (s * 0.036, -0.088, 0.1)], 0.0042, 7), w); m.add(tube([(s * 0.036, 0.055, 0.0), (s * 0.036, 0.055, 0.024)], 0.004, 7), w); m.add(tube([(s * 0.036, -0.045, 0.0), (s * 0.036, -0.03, 0.036)], 0.004, 7), w)
    nu, nv = 19, 5; u = np.linspace(0, 1, nu); C = np.stack([0 * u, np.interp(u, [0, 0.6, 1], [0.068, -0.03, -0.086]), np.interp(u, [0, 0.6, 1], [0.022, 0.036, 0.1]) - 0.007 * np.sin(np.clip(u / 0.6, 0, 1) * math.pi) + 0.004], -1); X = C[:, None] + np.linspace(-0.034, 0.034, nv)[None, :, None] * V(1, 0, 0); q, K = cloth(X, nu, nv, np.array([hexc("#2f9fe0") if (i // 2) % 2 else hexc("#ffffff") for i in np.repeat(np.arange(nu), nv)])); m.add(q, K); m.add(rbox((0, -0.076, 0.098), (0.026, 0.006, 0.011), 0.005, rot(-49, 0, 0)), "#ffd23a")
    m.add(tube([(0.075, -0.03, 0.0), (0.07, -0.034, 0.19)], 0.0036, 7), "#f4f0e8"); n = 16; a = np.linspace(0, 2 * np.pi, n + 1)[:-1]; P = [(0.07, -0.034, 0.2)]; T = []; 
    top = V(0.07, -0.034, 0.2); K = [];
    for i in range(8):
        f = []; 
        for j in range(4):
            for k in range(3): ph = (i + k / 2) * math.pi / 4; rr = j / 3; sc = 1 - 0.05 * (1 - abs(k - 1)) * 0; f.append(top + V(math.sin(ph) * 0.088 * rr * (0.965 if k == 1 else 1), math.cos(ph) * 0.088 * rr * (0.965 if k == 1 else 1), -0.036 * rr ** 1.8))
        f = np.array(f); t = grid_tris(4, 3); N = normals(f, t); up = N[:, 2].mean() > 0; t = t if up else t[:, ::-1]; N = N if up else -N; m.add((np.vstack([f, f - N * 0.0016]), np.vstack([t, t[:, ::-1] + 12]).astype(np.int32), np.vstack([N, -N])), "#ff5a4a" if i % 2 else "#fff4e0")
    m.add(sphere((0.07, -0.034, 0.203), 0.005, 7, 9), "#ffd23a"); m.add(xf(lathe([(0.0005, 0), (0.007, 0.001), (0.0085, 0.02), (0.0072, 0.02), (0.0065, 0.004)], 12), (-0.058, 0.0, 0.0)), "#c4f4ff"); m.add(sphere((-0.058, 0, 0.015), (0.0066, 0.0066, 0.004), 6, 10), "#ff9a2a"); m.add(tube([(-0.06, 0, 0.008), (-0.052, 0.004, 0.034)], 0.0012, 5), "#ff4a7a"); return prop(m, "decor")
def campfire():
    m = Model("TCampfire"); r = rnd(4)
    for i in range(9): a = i * 0.698; m.add(sphere((math.sin(a) * 0.062, math.cos(a) * 0.062, 0.008), (0.0165 + 0.003 * r.rand(), 0.0145, 0.0125), 7, 9, rot(0, 0, -math.degrees(a))), "#8a8a92" if i % 2 else "#a8a4a0")
    for i in range(5): a = i * 1.257; m.add(tube([(math.sin(a) * 0.046, math.cos(a) * 0.046, 0.006), (math.sin(a) * -0.006, math.cos(a) * -0.006, 0.046)], [0.0095, 0.0082], 8), "#7a4a2a"); m.add(sphere((math.sin(a) * 0.0466, math.cos(a) * 0.0466, 0.0056), (0.0078, 0.0078, 0.0078), 6, 8), "#e0b078")
    def flame(o, h, w, c, lean): C = spline([o, V(*o) + V(0, 0, h * 0.35), V(*o) + V(lean * 0.6, 0, h * 0.7), V(*o) + V(lean, 0, h)], 4); P, T, N = tube(C, [w * 0.5, w, w * 0.92, w * 0.5, 0.0008], 9); m.add((P, T, N), lerp(full(c[0], P), full(c[1], P), np.clip((P[:, 2] - o[2]) / h, 0, 1)), glow=0.85)
    flame((0, 0, 0.022), 0.098, 0.023, ("#ffd23a", "#ff6a1e"), 0.008); flame((0.017, 0.006, 0.02), 0.066, 0.015, ("#ffb52a", "#ff4a1a"), 0.012); flame((-0.018, 0.004, 0.02), 0.074, 0.016, ("#ffb52a", "#ff4a1a"), -0.01); flame((0.0, 0.017, 0.02), 0.05, 0.013, ("#fff4b0", "#ffb52a"), 0.004)
    m.add(tube([(0.095, 0.03, 0.0), (0.035, 0.01, 0.105)], [0.003, 0.0022], 6), "#a87a4a"); [m.add(rbox((0.035 + 0.009 * (i - 0.4), 0.01 + 0.003 * i, 0.105 - 0.0155 * i), (0.0072, 0.0072, 0.0068), 0.003, rot(0, 30, 10)), "#fff8ec" if i % 2 == 0 else "#ffe0d0") for i in range(2)]; return prop(m, "decor")
def tent():
    m = Model("TTent"); nu, nv = 15, 17; W, H, D = 0.085, 0.115, 0.1; a = np.linspace(-1, 1, nu); X = []
    for u in a:
        for v in np.linspace(-1, 1, nv): k = abs(u); X.append((math.copysign(k, u) * W * (1 - 0.06 * math.sin(math.pi * k)), v * D, H * (1 - k) ** 0.92 * (1 - 0.05 * (1 - v * v)) + 0.0))
    X = np.array(X); q, C = cloth(X, nu, nv, np.where(((np.tile(np.arange(nv), nu) // 4) % 2)[:, None] == 0, hexc("#ff8a3a")[None], hexc("#ffd89a")[None]), 0.004); m.add(q, C)
    P = np.array([(-W * 0.97, -D * 0.97, 0), (W * 0.97, -D * 0.97, 0), (0, -D * 0.97, H * 0.96)]); m.add((np.vstack([P, P - V(0, 0.003, 0)]), np.array([(0, 1, 2), (5, 4, 3)], np.int32)[:, ::-1], np.vstack([np.tile(V(0, 1, 0), (3, 1)), np.tile(V(0, -1, 0), (3, 1))])), "#d8662a"); 
    for s in (1, -1): f = np.array([(s * W * 0.97, D * 0.99, 0), (s * W * 0.42, D * 1.18, 0), (0, D * 0.99, H * 0.95)]); n = np.cross(f[1] - f[0], f[2] - f[0]); n /= np.linalg.norm(n); n = n if n[1] > 0 else -n; t = np.array([(0, 1, 2)], np.int32); t = t if np.cross(f[1] - f[0], f[2] - f[0]) @ n > 0 else t[:, ::-1]; m.add((np.vstack([f, f - n * 0.003]), np.vstack([t, t[:, ::-1] + 3]), np.vstack([np.tile(n, (3, 1)), np.tile(-n, (3, 1))])), "#ffb86a")
    m.add(rbox((0, 0, 0.004), (W * 0.93, D * 0.95, 0.004), 0.003), "#4a7ab0"); m.add(rbox((0, -0.05, 0.016), (0.035, 0.018, 0.009), 0.008), "#ffffff"); m.add(tube([(0, D, 0.0), (0, D, H + 0.012)], 0.0035, 7), "#a87a4a"); m.add(tube([(0, -D, 0.0), (0, -D, H + 0.012)], 0.0035, 7), "#a87a4a")
    fl = np.array([(0, D, H + 0.012), (0, D, H - 0.0), (0.0, D + 0.032, H + 0.006)]) + V(0, 0, 0.018); m.add(tube([(0, D, H), (0, D, H + 0.032)], 0.0022, 6), "#a87a4a"); m.add((np.vstack([fl, fl + V(0.0012, 0, 0)]), np.array([(0, 1, 2), (5, 4, 3)], np.int32), np.vstack([np.tile(V(-1, 0, 0), (3, 1)), np.tile(V(1, 0, 0), (3, 1))])), "#e8303a")
    for sx in (1, -1):
        for sy in (1, -1): e = V(sx * 0.115, sy * 0.115, 0.0); m.add(tube([(sx * W * 0.8, sy * D * 0.98, H * 0.18), tuple(e + V(0, 0, 0.006))], 0.0012, 4), "#f0e8d0"); m.add(tube([tuple(e), tuple(e + V(sx * 0.003, sy * 0.003, 0.014))], 0.0028, 6), "#8a8a92")
    return prop(m, "decor")
def pyramid():
    m = Model("TPyramid"); b = Body(); n = 6
    for i in range(n): h = 0.0165; w = 0.125 - i * 0.0205; b.box((0, 0, h * (2 * i + 1)), (w, w, h + 0.0005), 0.004, 0.0, "s%d" % i)
    b.box((0, 0.13, 0.03), (0.034, 0.05, 0.042), 0.012, 0.002, "door"); b.box((0, 0.1, 0.02), (0.021, 0.1, 0.036), 0.006, 0.002, "d2", cut=True); b.box((0, 0, -0.1), (0.3, 0.3, 0.1), 0.0, cut=True); b.noise = lambda P: (noise(P, 55, 4) - 0.5) * 0.0032
    m.body(b, lambda P, N, t: mix(lerp(full("#e0b46a", P), full("#f4d494", P), _h2(np.floor(P[:, 0] / 0.034 + 0.5 * (np.floor(P[:, 2] / 0.033) % 2)), np.floor(P[:, 1] / 0.034), np.floor(P[:, 2] / 0.033))), "#a87a3c", sstep(0.0028, 0.0014, np.minimum(np.abs(((P[:, 0] / 0.034 + 0.5 * (np.floor(P[:, 2] / 0.033) % 2)) % 1 - 0.0)) * 0.034, np.abs((P[:, 1] / 0.034) % 1) * 0.034)) * (np.abs(N[:, 2]) < 0.5) * 0.8), 0.0056, 5200, 1.0); m.add(xf(lathe([(0.0008, 0.03), (0.02, 0.0), (0.018, -0.002)], 4), (0, 0, 0.196), rot(0, 0, 45)), "#ffc83a", glow=0.25); return prop(m, "decor")
def _h2(a, b, c): from tflib import _h; return _h(a.astype(np.int64), b.astype(np.int64), c.astype(np.int64), 7)
def hottub():
    m = Model("THotTub"); n = 16
    for i in range(n): a = i * 2 * math.pi / n; m.add(rbox((math.sin(a) * 0.078, math.cos(a) * 0.078, 0.034), (0.0158, 0.0055, 0.034), 0.003, rot(0, 0, -math.degrees(a))), "#b87a48" if i % 2 else "#a4683a")
    for z in (0.014, 0.054): m.add(lathe([(0.0835, z - 0.0035), (0.0865, z - 0.003), (0.0865, z + 0.003), (0.0835, z + 0.0035)], 32), "#5a5e68")
    a = np.linspace(0, 2 * np.pi, 33)[:-1]; P = np.vstack([[(0, 0, 0.055)]] + [np.stack([np.cos(a) * r, np.sin(a) * r, 0.055 + 0.0016 * np.sin(a * 5 + r * 90)], -1) for r in (0.026, 0.052, 0.074)]); T = [(0, 1 + i, 1 + (i + 1) % 32) for i in range(32)]; [T.extend([(1 + j * 32 + i, 33 + j * 32 + i, 33 + j * 32 + (i + 1) % 32), (1 + j * 32 + i, 33 + j * 32 + (i + 1) % 32, 1 + j * 32 + (i + 1) % 32)]) for j in range(2) for i in range(32)]; m.add((P, np.array(T, np.int32), np.tile(V(0, 0, 1.0), (len(P), 1))), mix(full("#4ac4dc", P), "#e4fbff", sstep(0.45, 0.6, noise(P, 60, 4))))
    r = rnd(3); [m.add(sphere((math.sin(q) * w, math.cos(q) * w, 0.0565), 0.0035 + 0.004 * r.rand(), 6, 8), "#f4feff") for q, w in ((r.rand() * 6.28, 0.062 * math.sqrt(r.rand())) for _ in range(18))]
    m.add(rbox((0, 0.1, 0.012), (0.03, 0.016, 0.012), 0.003), "#c89058"); m.add(sphere((0.034, -0.02, 0.0605), (0.0095, 0.0085, 0.0062), 8, 10), "#ffd83a"); m.add(sphere((0.04, -0.017, 0.069), 0.0058, 8, 10), "#ffd83a"); m.add(cone((0.045, -0.0145, 0.069), (0.051, -0.0125, 0.0685), 0.0024, 5), "#ff8a2a"); [m.add(sphere((0.0432, -0.0155 + s * 0.0045, 0.0712), 0.0012, 5, 6), "#1a1a22") for s in (1, -1)]; m.add(rbox((-0.081, 0.0, 0.071), (0.012, 0.026, 0.0045), 0.003), "#ff6a8a"); return prop(m, "decor")
ALL = [corktunnel, climbbranch, mopani, baskrocks, slatecave, waterbowl, hammock, coconut, sandarch, cowskull, ruin, bamboo, liana, mushrooms, termite, leafpile, beachchair, campfire, tent, pyramid, hottub]
