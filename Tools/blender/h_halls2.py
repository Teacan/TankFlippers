"""What fills the big halls of the job houses, part two (models H…, 2026-12-25): the aquariums, the water park, the lighthouse, the zoo.
Metres, front = +y, standing on z = 0, the origin in the middle of the floor."""
from h_halls import *
from tflib import _out

STONE, STONE2, SEA, YELLOW = "#8a8f98", "#6e747e", "#58c0d8", "#ffcf3a"


def sweep(path, sec, up=(0, 0, 1)):
    """A closed cross-section [(sideways, up)…] pulled along a path."""
    C = np.array(path, float)
    d = np.gradient(C, axis=0)
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    x = np.cross(d, V(*up))
    x /= np.linalg.norm(x, axis=1, keepdims=True)
    y = np.cross(x, d)
    S = np.array(sec, float)
    P = (C[:, None] + S[None, :, 0:1] * x[:, None] + S[None, :, 1:2] * y[:, None]).reshape(-1, 3)
    n, k = len(C), len(S)
    T = grid_tris(n, k, True)
    mid = C + y * S[:, 1].mean()
    N = normals(P, T)
    # which way round: the outside of the first section's outer edge
    if (N.reshape(n, k, 3)[:, 0] * (P.reshape(n, k, 3)[:, 0] - mid)).sum() < 0:
        N, T = -N, T[:, ::-1].copy()
    return P, T.astype(np.int32), N


def plush(m, c, s, kind, a=0):
    """A soft toy to sit on a shelf: 0 shark, 1 whale, 2 octopus, 3 duck, 4 puffer."""
    R = rot(0, 0, a)
    C = V(*c)
    T = lambda x, y, z: tuple(C + R @ V(x, y, z) * s)
    b = Body()
    if kind == 0:
        b.chain([T(0, 0.3, 0.2), T(0, 0, 0.22), T(0, -0.36, 0.2)], [0.13 * s, 0.2 * s, 0.05 * s], 0.06 * s)
        m.body(b, lambda P, N, t: mix(full("#7a9ab8", P), "#ffffff", sstep(0.17 * s, 0.1 * s, P[:, 2] - C[2])), 0.03 * s ** 0.5, 420, 1.0)
        m.add(cone(T(0, 0, 0.36), T(0, -0.12, 0.58), 0.09 * s, 7), "#7a9ab8")
        for k in (-1, 1):
            m.add(cone(T(0, -0.34, 0.2), T(k * 0.16, -0.5, 0.3), 0.06 * s, 6), "#7a9ab8")
            m.add(cone(T(k * 0.14, 0.02, 0.16), T(k * 0.36, -0.06, 0.06), 0.07 * s, 6), "#7a9ab8")
        e, z, w = 0.36, 0.28, 0.1
    elif kind == 1:
        b.ell(T(0, 0.02, 0.22), (0.25 * s, 0.25 * s, 0.21 * s), 0.02)
        b.chain([T(0, -0.2, 0.2), T(0, -0.4, 0.34)], [0.12 * s, 0.04 * s], 0.08 * s)
        m.body(b, lambda P, N, t: mix(full("#4a8ad8", P), "#f4f8ff", sstep(0.17 * s, 0.1 * s, P[:, 2] - C[2])), 0.03 * s ** 0.5, 420, 1.0)
        for k in (-1, 1):
            m.add(cone(T(0, -0.38, 0.34), T(k * 0.2, -0.5, 0.42), 0.06 * s, 6), "#4a8ad8")
        e, z, w = 0.22, 0.27, 0.13
    elif kind == 2:
        b.ell(T(0, 0, 0.32), (0.2 * s, 0.2 * s, 0.23 * s), 0.02)
        for k in range(6):
            q = math.radians(30 + 60 * k)
            b.chain([T(math.cos(q) * 0.1, math.sin(q) * 0.1, 0.13), T(math.cos(q) * 0.3, math.sin(q) * 0.3, 0.06)], [0.08 * s, 0.055 * s], 0.04 * s)
        m.body(b, "#e86a9a", 0.03 * s ** 0.5, 560, 1.0)
        e, z, w = 0.18, 0.36, 0.09
    elif kind == 3:
        b.ell(T(0, -0.04, 0.17), (0.2 * s, 0.25 * s, 0.17 * s), 0.02)
        b.ell(T(0, 0.12, 0.42), (0.15 * s, 0.15 * s, 0.14 * s), 0.05 * s)
        m.body(b, "#ffd83a", 0.03 * s ** 0.5, 420, 1.0)
        m.add(sphere(T(0, 0.28, 0.39), (0.075 * s, 0.075 * s, 0.03 * s), 7, 10), "#ff8a2a")
        e, z, w = 0.24, 0.47, 0.07
    else:
        m.add(sphere(T(0, 0, 0.24), 0.23 * s, 11, 15), lambda P, N: mix(full("#f4b63a", P), "#fff0cc", sstep(0.2 * s, 0.1 * s, P[:, 2] - C[2])))
        for k in range(14):
            zz = 1 - 2 * (k + 0.5) / 16
            q = k * 2.4
            d = V(math.sqrt(1 - zz * zz) * math.cos(q), math.sqrt(1 - zz * zz) * math.sin(q), zz)
            if d[1] < 0.6:
                m.add(cone(T(*(d * 0.21 + V(0, 0, 0.24))), T(*(d * 0.3 + V(0, 0, 0.24))), 0.03 * s, 5), "#fff0cc")
        e, z, w = 0.19, 0.3, 0.09
    for k in (-1, 1):
        m.add(sphere(T(k * w, e, z), 0.05 * s, 7, 9), "#ffffff")
        m.add(sphere(T(k * w, e + 0.035, z), 0.026 * s, 5, 7), "#14141c")


# ================================================================== 9, 18: the aquariums
def touch():
    """The touch pool: rocks round a shallow sea with a starfish, an urchin, anemones and a crab that touches back. 3.2 x 2.3."""
    m = Model("HTouch")
    A, B = 1.32, 0.86
    def ell(r, z0, z1, n=44):
        return slab([(math.cos(q) * A * r, math.sin(q) * B * r) for q in np.linspace(0, 2 * math.pi, n, endpoint=False)], z0, z1)
    m.add(ell(1.0, 0.0, 0.42), "#e8d2a0")
    m.add(ell(0.985, 0.42, 0.485), lambda P, N: mix(full("#62c8dc", P), "#b8ecf2", sstep(0.35, 0.9, np.sin(P[:, 0] * 9 + 2 * np.sin(P[:, 1] * 6))) * 0.6), glow=0.1)
    r = np.random.default_rng(4)
    n = 25
    for i in range(n):
        q = 2 * math.pi * i / n + r.uniform(-0.05, 0.05)
        s = r.uniform(0.17, 0.235)
        P, T, N = sphere((0, 0, 0), 1.0, 9, 13)
        k = 1 + 0.22 * fbm(P + i * 3.1, 1.3, i, 2)
        Q = P * k[:, None] * V(s * 1.05, s * 0.92, s * r.uniform(1.25, 1.5))
        N = normals(Q, T)
        N = -N if (N * P).sum() < 0 else N
        c = V(math.cos(q) * (A + 0.13), math.sin(q) * (B + 0.13), 0.26)
        col = (STONE, "#9a9488", STONE2)[i % 3]
        m.add(xf((Q, T, N), tuple(c), rot(0, 0, r.uniform(0, 360))), lambda P, N, col=col: mix(full(col, P), "#6a9a5a", sstep(0.55, 0.95, N[:, 2]) * sstep(-0.1, 0.3, fbm(P, 3.0, 5)) * 0.8))
    for x, y, z, k, c, a in ((-0.55, 0.3, 0.5, 0.2, "#ff7a4a", 20), (0.62, -0.28, 0.5, 0.17, "#e85a8a", 50), (1.24, 0.62, 0.57, 0.14, "#ffb03a", 5)):
        star2(m, (x, y, z), k, c, "#ffe8c0", a)
    # an urchin with a hat, anemones
    m.add(sphere((0.12, 0.42, 0.53), (0.1, 0.1, 0.075), 9, 13), "#4a2a6a")
    for i in range(34):
        zz = 1 - 1.15 * (i + 0.5) / 34
        q = i * 2.4
        d = V(math.sqrt(1 - zz * zz) * math.cos(q), math.sqrt(1 - zz * zz) * math.sin(q), zz)
        o = V(0.12, 0.42, 0.53) + d * V(0.09, 0.09, 0.065)
        m.add(cone(tuple(o), tuple(o + d * 0.1), 0.011, 4), "#6a4a9a")
    for x, y, c in ((-0.05, -0.42, "#ff9ac0"), (-0.86, -0.18, "#a8e07a")):
        m.add(lathe([(0.001, 0), (0.08, 0), (0.07, 0.06), (0.085, 0.09), (0.001, 0.09)], 14, (x, y, 0.48)), Mix(c))
        for i in range(13):
            q = i * 2.4
            l = 0.03 + 0.045 * (i % 3) / 2
            m.add(tube(spline([(x + l * math.cos(q), y + l * math.sin(q), 0.56), (x + l * 1.6 * math.cos(q), y + l * 1.6 * math.sin(q), 0.65), (x + l * 2.3 * math.cos(q + 0.5), y + l * 2.3 * math.sin(q + 0.5), 0.69)], 3), [0.015, 0.013, 0.017], 5), c)
    # the crab
    b = Body()
    b.ell((0.55, 0.32, 0.575), (0.16, 0.115, 0.075), 0.02)
    for s in (-1, 1):
        b.chain([(0.55 + s * 0.12, 0.36, 0.58), (0.55 + s * 0.24, 0.43, 0.63), (0.55 + s * 0.23, 0.49, 0.72)], [0.028, 0.024, 0.03], 0.015)
        b.ell((0.55 + s * 0.22, 0.5, 0.79), (0.055, 0.03, 0.075), 0.015)
        for k in range(3):
            b.chain([(0.55 + s * 0.12, 0.3 - 0.05 * k, 0.56), (0.55 + s * 0.24, 0.29 - 0.08 * k, 0.6), (0.55 + s * 0.29, 0.28 - 0.1 * k, 0.49)], [0.018, 0.014, 0.009], 0.01)
    m.body(b, lambda P, N, t: mix(full("#e8553a", P), "#ffb08a", sstep(0.56, 0.5, P[:, 2])), 0.016, 2400, 1.0)
    for s in (-1, 1):
        m.add(tube([(0.55 + s * 0.055, 0.4, 0.62), (0.55 + s * 0.065, 0.42, 0.7)], 0.012, 6), "#e8553a")
        eye(m, (0.55 + s * 0.065, 0.42, 0.73), 0.036, (0, 1, 0.1))
    fish(m, (-0.35, -0.12, 0.5), 0.34, "#ffd23a", "#fff4e0", rot(0, 0, 160), 1.3, False, 380)
    # shells, a step for the little ones, a bucket
    for x, y in ((-1.2, 0.72), (-1.42, -0.2), (0.1, -1.0)):
        m.add(sphere((x, y, 0.58), (0.09, 0.07, 0.045), 7, 11), "#f4d8c8")
    for x in (-0.62, 0.62):
        m.add(slab([(x - 0.42, 1.0), (x - 0.36, 1.4), (x + 0.36, 1.4), (x + 0.42, 1.0)], 0.0, 0.16), "#4a9ad0")
        for k in range(3):
            box(m, (x - 0.2 + 0.2 * k, 1.24, 0.163), (0.06, 0.11, 0.004), "#bfe4f6", 0.003)
    return prop(m, "halls")


def info():
    """The round information desk under a globe of fish. The bell is for emergencies. 3.0 across, open at the back, 2.75 high."""
    m = Model("HInfo")
    a0, a1 = -55, 235
    m.add(arc(1.2, 1.36, 0.08, 0.98, a0, a1, 42), "#1f7aa8")
    m.add(arc(1.24, 1.33, 0.0, 0.08, a0, a1, 42), INK)
    m.add(arc(1.1, 1.5, 0.98, 1.05, a0, a1, 42), "#f2f6f8")
    m.add(arc(1.36, 1.375, 0.5, 0.56, a0, a1, 42), "#40e0ff", glow=0.7)
    A = np.radians(np.linspace(a0 + 3, a1 - 3, 64))
    m.add(tube([(math.cos(a) * 1.366, math.sin(a) * 1.366, 0.3 + 0.07 * math.sin(a * 9)) for a in A], 0.035, 7), "#8fdcf4")
    m.add(arc(0.9, 1.2, 0.68, 0.71, a0 + 8, a1 - 8, 36), "#d8e4ea")
    # the globe on its post
    m.add(lathe([(0.001, 0), (0.3, 0), (0.32, 0.03), (0.1, 0.12), (0.075, 0.3), (0.075, 1.72), (0.13, 1.8), (0.001, 1.82)], 24), "#d4dce2")
    m.add(sphere((0, 0, 2.25), 0.47, 22, 32), lambda P, N: mix(full("#2a9ad0", P), "#bff2ff", sstep(1.8, 2.7, P[:, 2])), glow=0.45)
    m.add(ring((0, 0, 2.25), 0.6, 0.04, 0, 360, 44, 9, rot(68, 14, 0)), YELLOW)
    for q, z, L, c, d in ((95, 2.28, 0.44, "#ff8a2a", 1), (20, 2.12, 0.34, "#ffd23a", -1), (165, 2.4, 0.34, "#ff6a9a", 1), (255, 2.2, 0.44, "#ffd23a", 1), (320, 2.42, 0.32, "#ff8a2a", -1)):
        a = math.radians(q)
        w = math.sqrt(max(0.01, 0.47 ** 2 - (z - 2.25) ** 2))
        fish(m, (math.cos(a) * w, math.sin(a) * w, z), L, c, "#fff4e0", rot(0, 0, q - 90 + (0 if d > 0 else 180)), 1.4, True, 380)
    # on the counter: two screens, leaflets, the bell, a jar of fish biscuits
    for q in (52, 128):
        a = math.radians(q)
        c = V(math.cos(a) * 1.24, math.sin(a) * 1.24, 0)
        R = rot(0, 0, q - 90)
        box(m, tuple(c + V(0, 0, 1.06)), (0.09, 0.07, 0.012), INK, 0.006, R)
        box(m, tuple(c + V(0, 0, 1.15)), (0.015, 0.015, 0.09), INK, 0.004, R)
        box(m, tuple(c + V(0, 0, 1.36)), (0.24, 0.018, 0.15), INK, 0.012, R)
        box(m, tuple(c - R @ V(0, 0.02, 0) + V(0, 0, 1.36)), (0.22, 0.002, 0.13), "#5ad0f0", 0.001, R, 0.6)
    for i, q in enumerate((8, 20, 160, 172)):
        a = math.radians(q)
        c = V(math.cos(a) * 1.33, math.sin(a) * 1.33, 1.05)
        for k in range(3):
            box(m, tuple(c + V(0, 0, 0.09 + 0.03 * k) - V(math.cos(a), math.sin(a), 0) * 0.035 * k), (0.06, 0.006, 0.09), ("#ff8a5a", "#ffd23a", "#7ad0a0", "#f29ab4")[(i + k) % 4], 0.003, rot(0, 0, q - 90) @ rot(12, 0, 0))
    m.add(lathe([(0.001, 0), (0.07, 0), (0.075, 0.015), (0.062, 0.06), (0.03, 0.082), (0.001, 0.085)], 18, (0.05, 1.36, 1.05)), GOLD)
    m.add(sphere((0.05, 1.36, 1.145), 0.014, 6, 8), GOLD)
    m.add(lathe([(0.001, 0), (0.08, 0), (0.09, 0.02), (0.09, 0.16), (0.07, 0.19), (0.001, 0.19)], 18, (-0.28, 1.3, 1.05)), "#f4d8a8")
    m.add(lathe([(0.001, 0.18), (0.08, 0.18), (0.075, 0.22), (0.001, 0.23)], 18, (-0.28, 1.3, 1.05)), RED)
    # the chair of whoever is on a break
    m.add(lathe([(0.001, 0.02), (0.22, 0.02), (0.05, 0.08), (0.035, 0.44), (0.001, 0.45)], 16, (0.55, 0.3, 0)), INK)
    m.add(lathe([(0.001, 0.44), (0.2, 0.44), (0.22, 0.48), (0.2, 0.53), (0.001, 0.54)], 20, (0.55, 0.3, 0)), "#e8743a")
    return prop(m, "halls")


def gifts():
    """The souvenir tower: three round shelves of soft toys who all saw you first. 1.6 across, 2.2 high."""
    m = Model("HGifts")
    m.add(lathe([(0.001, 0), (0.74, 0), (0.78, 0.03), (0.76, 0.16), (0.001, 0.17)], 36), "#1f7aa8")
    m.add(lathe([(0.12, 0.16), (0.12, 1.8), (0.001, 1.81)], 18), "#f2f6f8")
    for z, r in ((0.62, 0.68), (1.12, 0.56)):
        m.add(lathe([(0.001, z), (r, z), (r + 0.03, z + 0.02), (r, z + 0.045), (0.001, z + 0.045)], 36), "#f2f6f8")
        m.add(lathe([(r + 0.012, z - 0.03), (r + 0.045, z + 0.0), (r + 0.045, z + 0.045), (r + 0.02, z + 0.05)], 36), "#ff8a5a")
    for z, r, n, s, k0 in ((0.17, 0.5, 7, 0.68, 0), (0.665, 0.43, 7, 0.62, 2), (1.165, 0.34, 6, 0.56, 4)):
        for i in range(n):
            a = 360 * i / n + 40 * k0
            plush(m, (math.cos(math.radians(a + 90)) * r, math.sin(math.radians(a + 90)) * r, z), s, (i + k0) % 5, a)
    # the roof
    m.add(lathe([(0.001, 1.74), (0.62, 1.7), (0.64, 1.74), (0.36, 1.86), (0.1, 2.0), (0.001, 2.02)], 24), lambda P, N: mix(full("#ff8a5a", P), "#fff6e8", (np.sin(np.arctan2(P[:, 1], P[:, 0]) * 6) > 0) * 1.0))
    plush(m, (0, 0, 1.97), 0.75, 0, 0)
    return prop(m, "halls")


def sub():
    """The Institute's first submarine. Crew: one. He is not certain how he got in. 3.3 long (nose +x), 1.6 deep, 2.35 high."""
    m = Model("HSub")
    for x in (-0.85, 0.75):
        m.add(xf(board([(-0.66, 0.0), (0.66, 0.0), (0.62, 0.2), (0.5, 0.52), (0.3, 0.38), (0, 0.32), (-0.3, 0.38), (-0.5, 0.52), (-0.62, 0.2)], -0.07, 0.07), (x, 0, 0), rot(0, 0, 90)), WOOD)
    for s in (-1, 1):
        box(m, (-0.05, s * 0.5, 0.1), (0.95, 0.06, 0.06), WOOD2, 0.015)
    b = Body()
    b.chain([(0.72, 0, 1.0), (0.2, 0, 1.02), (-0.5, 0, 1.03), (-1.15, 0, 1.08)], [0.58, 0.69, 0.62, 0.24], 0.1)
    b.box((-0.18, 0, 1.78), (0.34, 0.24, 0.2), 0.13, 0.08)
    m.body(b, lambda P, N, t: mix(full(YELLOW, P), "#e8952a", sstep(0.72, 0.58, P[:, 2])), 0.045, 4200, 1.0)
    for s in (-1, 1):
        m.add(tube(spline([(0.7, s * 0.565, 0.86), (0.2, s * 0.665, 0.87), (-0.5, s * 0.6, 0.9), (-1.0, s * 0.33, 0.96)], 6), 0.05, 7, 0.5, (0, 1, 0)), "#fff6dc")
    # the dome with its pilot
    m.add(ring((1.0, 0, 1.0), 0.45, 0.06, 0, 360, 32, 10, rot(0, 0, 90)), "#c8742a")
    P, T, N = sphere((1.0, 0, 1.0), (0.36, 0.42, 0.42), 16, 24)
    m.add((P, T, N), lambda P, N: mix(full("#4ab0d8", P), "#d4f4fe", sstep(0.7, 1.4, P[:, 2])), glow=0.2)
    fish(m, (1.2, 0, 0.94), 0.5, "#ff8a2a", "#ffe8c8", rot(0, 0, 0), 1.9, True, 700)
    m.add(lathe([(0.001, 0), (0.1, 0), (0.105, 0.05), (0.13, 0.08), (0.12, 0.13), (0.001, 0.15)], 18, (1.27, 0, 1.03)), "#ffffff")
    m.add(lathe([(0.1, 0.0), (0.145, 0.0), (0.145, 0.015), (0.1, 0.02)], 18, (1.29, 0, 1.03)), INK)
    # portholes, rivets, lamps like eyes, arms, screw, periscope
    for s in (-1, 1):
        for x in (0.3, -0.25, -0.75):
            w = 0.685 if x > -0.1 else 0.655 if x > -0.5 else 0.5
            Q = AX if s > 0 else rot(90, 0, 0)
            m.add(xf(lathe([(0.17, 0), (0.17, 0.035), (0.13, 0.045), (0.12, 0.01)], 22), (x, s * (w - 0.05), 1.18), Q), "#c8742a")
            m.add(xf(lathe([(0.13, 0.02), (0.08, 0.035), (0.001, 0.04)], 18), (x, s * (w - 0.05), 1.18), Q), "#8ad8f0", glow=0.35)
        m.add(tube([(0.4, s * 0.36, 1.46), (0.5, s * 0.41, 1.68)], 0.035, 8), INK)
        m.add(xf(lathe([(0.001, -0.1), (0.1, -0.08), (0.14, 0.02), (0.14, 0.05), (0.001, 0.045)], 18), (0.52, s * 0.42, 1.72), rot(0, 90, 0)), "#c8742a")
        m.add(sphere((0.57, s * 0.42, 1.72), (0.03, 0.115, 0.115), 8, 14), "#fff4c0", glow=0.85)
        m.add(xf(board([(0.0, -0.06), (0.0, 0.06), (-0.46, 0.1), (-0.52, -0.1)], -0.025, 0.025), (-0.72, s * 0.52, 0.98), rot(90, 0, 0)), "#e8952a")
    m.add(tube(spline([(0.6, 0.5, 0.62), (0.95, 0.72, 0.5), (1.3, 0.66, 0.62), (1.42, 0.5, 0.78)], 5), 0.04, 8), "#8d98a4")
    for k in (-1, 1):
        m.add(tube(spline([(1.42, 0.5, 0.78), (1.48 + 0.05 * k, 0.45 + 0.06 * k, 0.86), (1.5, 0.42, 0.95)], 4), [0.03, 0.02], 6), "#8d98a4")
    m.add(tube([(1.5, 0.28, 0.9), (1.5, 0.62, 1.02)], 0.014, 6), WOOD)
    m.add(sphere((1.5, 0.23, 0.88), (0.06, 0.09, 0.06), 7, 10), "#f4ead2")
    m.add(xf(board([(-0.05, 0.0), (-0.36, 0.42), (-0.5, 0.42), (-0.32, 0.0)], -0.03, 0.03), (-0.95, 0, 1.2)), "#e8952a")
    m.add(tube([(-1.3, 0, 1.08), (-1.5, 0, 1.09)], 0.045, 9), INK)
    for i in range(4):
        q = math.pi / 2 * i + 0.4
        m.add(sphere((-1.5, math.cos(q) * 0.2, 1.09 + math.sin(q) * 0.2), (0.03, 0.075, 0.17), 7, 10, rot(-math.degrees(q) + 90 + 180, 0, 18)), "#c8742a")
    m.add(tube(spline([(-0.25, 0, 1.95), (-0.25, 0, 2.25), (-0.22, 0, 2.32), (-0.1, 0, 2.33)], 5), 0.045, 9), INK)
    m.add(sphere((-0.09, 0, 2.33), (0.03, 0.05, 0.05), 7, 10), "#8ad8f0", glow=0.5)
    m.add(lathe([(0.001, 0), (0.17, 0), (0.17, 0.035), (0.001, 0.05)], 20, (0.02, 0, 1.965)), "#c8742a")
    return prop(m, "halls")


def cage():
    """The shark cage. Safest place in the hall, says the diver, who won't come out. 1.6 x 1.6, 2.6 high."""
    m = Model("HCage")
    for x in (-0.72, 0.72):
        for y in (-0.72, 0.72):
            m.add(tube([(x, y, 0.0), (x, y, 2.1)], 0.05, 9), "#e8743a")
            m.add(tube(spline([(x, y, 2.1), (x * 0.7, y * 0.7, 2.32), (0, 0, 2.42)], 5), 0.03, 8), STEEL2)
    for z in (0.06, 0.9, 2.08):
        for s in (-1, 1):
            if not (z == 0.9):
                m.add(tube([(-0.72, s * 0.72, z), (0.72, s * 0.72, z)], 0.045, 8), "#e8743a")
            m.add(tube([(s * 0.72, -0.72, z), (s * 0.72, 0.72, z)], 0.045 if z != 0.9 else 0.025, 8), "#e8743a" if z != 0.9 else STEEL)
    for i in range(6):
        t = -0.51 + 0.204 * i
        for s in (-1, 1):
            m.add(tube([(s * 0.72, t, 0.06), (s * 0.72, t, 2.08)], 0.017, 6), STEEL)
            if s > 0 and i in (2, 3):
                # bent: something had a look inside
                k = -1 if i == 2 else 1
                m.add(tube(spline([(t, 0.72, 0.06), (t + k * 0.02, 0.72, 0.7), (t + k * 0.15, 0.78, 1.15), (t + k * 0.02, 0.72, 1.6), (t, 0.72, 2.08)], 6), 0.017, 6), STEEL)
            else:
                m.add(tube([(t, s * 0.72, 0.06), (t, s * 0.72, 2.08)], 0.017, 6), STEEL)
    box(m, (0, 0, 0.05), (0.68, 0.68, 0.02), "#5a6672", 0.01)
    m.add(ring((0, 0, 2.5), 0.09, 0.03, 0, 360, 18, 8), STEEL2)
    for i in range(3):
        m.add(ring((0, 0, 2.63 + 0.1 * i), 0.05, 0.017, 0, 360, 12, 6, rot(0, 0, 90 * (i % 2))), STEEL2)
    # the diver, arms round himself
    b = Body()
    b.chain([(0, 0, 0.85), (0, 0, 1.2)], [0.2, 0.22], 0.05, "s")
    for s in (-1, 1):
        b.chain([(s * 0.1, 0.02, 0.8), (s * 0.13, 0.1, 0.45), (s * 0.08, 0.04, 0.14)], [0.11, 0.08, 0.065], 0.04, "s")
        b.chain([(s * 0.22, 0, 1.28), (s * 0.3, 0.12, 1.06), (-s * 0.04, 0.24, 1.1 + 0.05 * s)], [0.08, 0.06, 0.05], 0.03, "s")
    b.ell((0, 0.02, 1.6), (0.18, 0.18, 0.2), 0.03, "h")
    m.body(b, lambda P, N, t: mix(full("#26303c", P), "#3ac0e0", sstep(0.42, 0.34, P[:, 2]) * 0.9), 0.026, 3000, 1.0)
    m.add(ring((0, 0.01, 1.4), 0.135, 0.035, 0, 360, 22, 8, rot(90, 0, 0)), "#3ac0e0")
    m.add(xf(lathe([(0.15, 0.0), (0.16, 0.05), (0.13, 0.065), (0.001, 0.06)], 22), (0, 0.13, 1.63), AX @ rot(0, 0, 0)), "#ffd23a")
    m.add(xf(lathe([(0.125, 0.0), (0.001, 0.012)], 20), (0, 0.186, 1.63), AX), "#dff4fb")
    for s in (-1, 1):
        eye(m, (s * 0.058, 0.2, 1.635), 0.055, (0, 1, 0), 0.24)
        box(m, (s * 0.12, 0.24, 0.07), (0.075, 0.2, 0.012), "#ffd23a", 0.01, rot(0, 0, -s * 14))
    m.add(tube(spline([(0.0, 0.18, 1.47), (0.12, 0.2, 1.42), (0.26, 0.05, 1.4), (0.18, -0.2, 1.42)], 5), 0.022, 7), INK)
    m.add(sphere((0, 0.195, 1.47), (0.05, 0.035, 0.035), 7, 10), INK)
    m.add(lathe([(0.001, 0.0), (0.1, 0.0), (0.11, 0.03), (0.11, 0.5), (0.05, 0.6), (0.001, 0.61)], 16, (0, -0.28, 0.85)), "#ffd23a")
    return prop(m, "halls")


def bottles():
    """Filled bottles in a rack and the compressor that shakes the wall. 1.9 wide, back at y = -0.28."""
    m = Model("HBottles")
    for z in (0.12, 0.62):
        box(m, (-0.3, 0, z), (0.62, 0.2, 0.02), STEEL2, 0.01)
        for s in (-1, 1):
            m.add(tube([(-0.92, s * 0.2, z + 0.12), (0.32, s * 0.2, z + 0.12)], 0.016, 7), STEEL2)
    posts(m, (-0.92, 0.32), (-0.2, 0.2), 0, 1.2, 0.025, STEEL2)
    for i in range(5):
        x, c = -0.78 + 0.24 * i, ("#ffd040", "#3ac0e0", "#e8743a", "#ffd040", "#7ac85a")[i]
        m.add(lathe([(0.001, 0.0), (0.085, 0.0), (0.095, 0.02), (0.095, 0.6), (0.06, 0.7), (0.03, 0.72), (0.03, 0.78), (0.001, 0.78)], 20, (x, 0, 0.14)), c)
        m.add(lathe([(0.096, 0.36), (0.101, 0.365), (0.101, 0.43), (0.096, 0.435)], 20, (x, 0, 0.14)), "#ffffff")
        m.add(tube([(x - 0.045, 0, 0.915), (x + 0.045, 0, 0.915)], 0.018, 7), INK)
    m.add(tube([(0.42, 0, 0.42), (0.98, 0, 0.42)], 0.2, 20), "#d8504a")
    for x in (0.52, 0.88):
        for s in (-1, 1):
            m.add(tube([(x, s * 0.1, 0.28), (x, s * 0.17, 0.0)], 0.022, 7), INK)
    box(m, (0.62, 0, 0.7), (0.14, 0.13, 0.1), "#5a6672", 0.03)
    for i in range(4):
        box(m, (0.62, 0, 0.64 + 0.045 * i), (0.155, 0.145, 0.009), "#77848f", 0.005)
    m.add(xf(lathe([(0.001, 0.0), (0.15, 0.0), (0.15, 0.05), (0.001, 0.05)], 20), (0.86, 0.0, 0.72), rot(0, 0, 0) @ AX), INK)
    m.add(xf(lathe([(0.001, 0.02), (0.06, 0.018), (0.07, 0.0), (0.07, -0.03)], 18), (0.7, 0.21, 0.45), AX), "#fbfaf4")
    m.add(tube([(0.7, 0.236, 0.45), (0.735, 0.236, 0.485)], 0.006, 5), RED)
    m.add(tube(spline([(0.55, 0.1, 0.78), (0.4, 0.22, 1.05), (0.05, 0.16, 1.1), (-0.06, 0.02, 0.97)], 6), 0.02, 7), INK)
    return prop(m, "halls")


# ================================================================== 11: Splashtopia
def slide():
    """The octopus slide: up its back, down its tongue, into the paddling pool. 5 long (x from -1.9 to 3.1), 2.3 deep, 3.3 high."""
    m = Model("HSlide")
    H = 1.62
    C = "#8a5ad0"
    b = Body()
    b.ell((-0.55, 0, H + 0.82), (0.82, 0.86, 0.86), 0.1, "h")
    b.ell((-0.5, 0, H + 0.15), (0.72, 0.8, 0.34), 0.12, "h")
    for i in range(6):
        q = math.radians(35 + 58 * i)
        d = V(math.cos(q), math.sin(q), 0)
        o = V(-0.5, 0, 0)
        pts = [tuple(o + d * 0.55 + V(0, 0, H + 0.1)), tuple(o + d * 0.98 + V(0, 0, H - 0.35)), tuple(o + d * 0.92 + V(0, 0, 0.6)), tuple(o + d * 1.12 + V(0, 0, 0.12)), tuple(o + d * 1.32 + V(0, 0, 0.2))]
        b.chain([tuple(p) for p in spline([V(*p) for p in pts], 4)], list(np.interp(np.linspace(0, 1, 17), [0, 0.4, 0.8, 1], [0.24, 0.18, 0.15, 0.07])), 0.05, "a")
    m.body(b, lambda P, N, t: mix(mix(full(C, P), "#b48af0", sstep(0.2, 0.75, fbm(P, 1.6, 3)) * 0.7), "#ffc0dc", (P[:, 2] < H + 0.45) * (P[:, 0] > -0.1) * (np.abs(P[:, 1]) < 0.4) * (P[:, 2] > H - 0.1) * 0.0), 0.06, 7600, 1.0)
    for s in (-1, 1):
        eye(m, (0.12, s * 0.36, H + 1.16), 0.25, (1, s * 0.12, -0.12), 0.4)
        m.add(tube(spline([(0.24, s * 0.16, H + 1.33), (0.19, s * 0.33, H + 1.43), (0.08, s * 0.56, H + 1.38)], 4), [0.05, 0.065, 0.03], 7), "#5a2f9a")
    # the mouth: a red hall with the tongue coming out
    m.add(ring((0.23, 0, H + 0.42), 0.36, 0.085, 0, 360, 28, 10, rot(0, 0, 90)), "#ffc0dc")
    m.add(xf(lathe([(0.35, 0.0), (0.001, 0.02)], 26), (0.2, 0, H + 0.42), rot(0, 90, 0)), "#5a1a3a")
    path = spline([V(0.1, 0, H + 0.16), V(0.5, 0, H + 0.1), V(1.0, 0, H - 0.5), V(1.55, 0, 0.72), V(1.95, 0, 0.5), V(2.25, 0, 0.5)], 6)
    w, h, t = 0.32, 0.24, 0.045
    sec = [(-w - t, h), (-w - t, 0.02), (-w + 0.06, -t), (w - 0.06, -t), (w + t, 0.02), (w + t, h), (w, h), (w, 0.07), (w - 0.09, 0.0), (-w + 0.09, 0.0), (-w, 0.07), (-w, h)]
    m.add(sweep(path, sec), "#ff6a8a")
    m.add(tube(spline([V(0.55, 0, H + 0.08), V(1.0, 0, H - 0.475), V(1.55, 0, 0.745), V(1.95, 0, 0.525), V(2.27, 0, 0.51), V(2.42, 0, 0.4), V(2.46, 0, 0.19)], 5), [0.03, 0.09, 0.12, 0.13, 0.14, 0.13, 0.15], 8, 0.14, (0, 1, 0)), "#bff0fa", glow=0.2)
    m.add(sphere((2.47, 0, 0.21), (0.2, 0.2, 0.03), 6, 12), "#eefcff", glow=0.2)
    for x, z in ((1.0, H - 0.56), (1.55, 0.68)):
        for s in (-1, 1):
            m.add(tube([(x, s * 0.36, z + 0.05), (x, s * 0.42, 0.0)], 0.035, 8), YELLOW)
    # the pool
    P0 = (2.15, 0, 0)
    m.add(lathe([(0.001, 0.0), (0.92, 0.0), (0.98, 0.03), (1.0, 0.14), (0.98, 0.25), (0.92, 0.28), (0.84, 0.25), (0.8, 0.14), (0.001, 0.13)], 44, P0), lambda P, N: mix(full(YELLOW, P), "#40c8e0", (np.sin(np.arctan2(P[:, 1], P[:, 0] - 2.15) * 9) > 0) * 1.0))
    disc(m, (2.15, 0, 0.2), 0.87, "#62d0e8", 36, 0.12)
    for r in (0.3, 0.52):
        m.add(tube([(2.2 + math.cos(a) * r, math.sin(a) * r, 0.203) for a in np.linspace(0, 6.283, 27)], 0.011, 5), "#e0fbff", glow=0.2)
    plush(m, (2.5, 0.35, 0.14), 0.55, 3, 200)
    # the ladder up its back
    for s in (-1, 1):
        m.add(tube(spline([(-1.88, s * 0.24, 0.0), (-1.55, s * 0.24, H - 0.1), (-1.42, s * 0.24, H + 0.6), (-1.2, s * 0.24, H + 0.72)], 5), 0.035, 8), YELLOW)
    for i in range(6):
        k = (i + 0.6) / 6
        m.add(tube([(-1.88 + 0.33 * k, -0.24, k * (H - 0.1)), (-1.88 + 0.33 * k, 0.24, k * (H - 0.1))], 0.028, 7), "#ffffff")
    for x, y, z, r in ((-0.9, 0.62, H + 1.0, 0.1), (-0.65, 0.76, H + 0.7, 0.07), (-0.95, -0.6, H + 1.05, 0.09), (-1.1, 0.3, H + 1.2, 0.08)):
        m.add(sphere((x, y, z), r, 8, 11), "#c8a4ff")
    return prop(m, "halls")


def icecream():
    """The ice cream cart. The penguin takes orders; what you get is another matter. 1.9 wide, 2.35 high."""
    m = Model("HIceCart")
    box(m, (0, 0, 0.62), (0.68, 0.36, 0.33), "#fff6e8", 0.04)
    for i in range(6):
        box(m, (-0.565 + 0.226 * i, 0.362, 0.6), (0.056, 0.008, 0.29), "#ff8ab8", 0.005)
    box(m, (0, 0, 0.965), (0.74, 0.42, 0.03), "#40c8e0", 0.02)
    for s in (-1, 1):
        for x in (-0.42, 0.42):
            wheel(m, (x, s * 0.42, 0.2), 0.19, "#ff60a0")
    m.add(tube(spline([(-0.68, -0.2, 0.75), (-0.92, -0.2, 0.92), (-0.96, 0, 0.95), (-0.92, 0.2, 0.92), (-0.68, 0.2, 0.75)], 5), 0.025, 8), "#8d98a4")
    # six kinds
    for i in range(6):
        x, y = -0.44 + 0.22 * (i % 3), -0.12 + 0.24 * (i // 3)
        m.add(lathe([(0.001, 0), (0.085, 0), (0.09, 0.03), (0.075, 0.03), (0.001, 0.02)], 16, (x, y, 0.995)), SILVER)
        m.add(sphere((x, y, 1.03), (0.075, 0.075, 0.05), 8, 12), ("#ffb8d0", "#bff0d8", "#fff0b0", "#c89a6a", "#b8d4ff", "#ff9a8a")[i])
    # the penguin
    b = Body()
    b.ell((0.36, 0.02, 1.2), (0.14, 0.13, 0.21), 0.02)
    b.ell((0.36, 0.03, 1.42), (0.11, 0.11, 0.1), 0.03)
    for s in (-1, 1):
        b.chain([(0.36 + s * 0.13, 0.02, 1.28), (0.36 + s * 0.21, 0.07, 1.16)], [0.035, 0.022], 0.02)
    m.body(b, lambda P, N, t: mix(full("#26303c", P), "#ffffff", (N[:, 1] > 0.35) * (np.abs(P[:, 0] - 0.36) < 0.095) * (P[:, 2] < 1.44) * 1.0), 0.018, 1900, 1.0)
    m.add(cone((0.36, 0.13, 1.41), (0.36, 0.22, 1.395), 0.034, 7), "#ff9a2a")
    for s in (-1, 1):
        eye(m, (0.36 + s * 0.045, 0.118, 1.46), 0.032, (0, 1, 0))
        m.add(sphere((0.36 + s * 0.07, 0.12, 1.0), (0.05, 0.07, 0.02), 6, 9), "#ff9a2a")
    m.add(lathe([(0.001, 0), (0.085, 0), (0.085, 0.05), (0.001, 0.055)], 16, (0.36, 0.02, 1.5)), "#ffffff")
    m.add(cone((0.57, 0.09, 1.32), (0.58, 0.11, 1.14), 0.045, 9), "#e0a860")
    m.add(sphere((0.57, 0.09, 1.35), 0.055, 8, 11), "#ffb8d0")
    # the awning and the big cone on top
    for x in (-0.66, 0.66):
        m.add(tube([(x, -0.3, 0.9), (x, -0.3, 1.95)], 0.022, 8), "#8d98a4")
    n = 9
    for i in range(n):
        x0, x1 = -0.85 + 1.7 * i / n, -0.85 + 1.7 * (i + 1) / n
        c = "#ff60a0" if i % 2 == 0 else "#fffaf0"
        m.add(from_quads([(x0, -0.42, 1.98), (x1, -0.42, 1.98), (x1, 0.55, 1.72), (x0, 0.55, 1.72)], [(x0, -0.42, 2.03), (x1, -0.42, 2.03), (x1, 0.55, 1.77), (x0, 0.55, 1.77)]), c)
        m.add(tube([((x0 + x1) / 2, 0.55, 1.75), ((x0 + x1) / 2, 0.56, 1.63)], [0.094, 0.08], 9, 0.2, (1, 0, 0)), c)
    m.add(cone((0, -0.3, 2.42), (0, -0.3, 1.96), 0.17, 14), "#e0a860")
    m.add(sphere((0, -0.3, 2.46), 0.19, 11, 15), "#ffb8d0")
    m.add(sphere((0.02, -0.3, 2.66), 0.15, 10, 14), "#bff0e0")
    m.add(sphere((0.04, -0.3, 2.83), 0.045, 7, 9), RED)
    return prop(m, "halls")


def picnic():
    """A round table under a parasol, four stools, lunch, and the gull that wasn't invited. 2.5 across, 2.5 high."""
    m = Model("HPicnic")
    m.add(lathe([(0.001, 0), (0.3, 0), (0.32, 0.03), (0.08, 0.08), (0.06, 0.68), (0.001, 0.69)], 22), "#f4fcff")
    m.add(lathe([(0.001, 0.68), (0.62, 0.68), (0.66, 0.7), (0.65, 0.74), (0.001, 0.745)], 36), "#ffffff")
    m.add(tube([(0, 0, 0.7), (0, 0, 2.42)], 0.028, 9), "#f4fcff")
    n = 10
    for i in range(n):
        a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        c = "#ff60a0" if i % 2 == 0 else "#fffaf0"
        prof = [(0.04, 2.5), (0.5, 2.36), (0.95, 2.12), (1.22, 1.9), (1.2, 1.87), (0.94, 2.085), (0.49, 2.325), (0.03, 2.465)]
        P = np.array([(r * math.cos(a), r * math.sin(a), z) for a in np.linspace(a0, a1, 5) for r, z in prof])
        T = grid_tris(5, 8, True)
        N = normals(P, T)
        if N.reshape(5, 8, 3)[:, 1, 2].sum() < 0:
            N, T = -N, T[:, ::-1].copy()
        m.add((P, T.astype(np.int32), N), c)
    m.add(sphere((0, 0, 2.54), 0.05, 7, 10), YELLOW)
    for i in range(4):
        q = math.radians(45 + 90 * i)
        x, y = math.cos(q) * 1.02, math.sin(q) * 1.02
        c = ("#40c8e0", "#ffd040", "#ff60a0", "#7ad85a")[i]
        m.add(lathe([(0.001, 0), (0.16, 0), (0.05, 0.05), (0.045, 0.38), (0.001, 0.39)], 16, (x, y, 0)), "#f4fcff")
        m.add(lathe([(0.001, 0.38), (0.19, 0.38), (0.21, 0.42), (0.19, 0.47), (0.001, 0.48)], 22, (x, y, 0)), c)
    # lunch
    Z = 0.745
    for x, y, c in ((0.36, 0.14, "#ff8a5a"), (-0.3, 0.3, "#8ad8f0"), (-0.2, -0.38, "#ffd23a")):
        m.add(lathe([(0.001, 0), (0.035, 0), (0.05, 0.13), (0.045, 0.13), (0.001, 0.11)], 14, (x, y, Z)), c)
        m.add(tube([(x, y, Z + 0.08), (x + 0.03, y + 0.02, Z + 0.21)], 0.007, 5), "#ff60a0")
    m.add(lathe([(0.001, 0), (0.1, 0), (0.14, 0.02), (0.1, 0.012), (0.001, 0.012)], 20, (0.12, 0.42, Z)), "#fff6e8")
    r = np.random.default_rng(5)
    for i in range(12):
        box(m, (0.12 + r.uniform(-0.07, 0.07), 0.42 + r.uniform(-0.07, 0.07), Z + 0.03 + 0.004 * i), (0.05, 0.009, 0.009), "#ffc84a", 0.004, rot(r.uniform(-20, 20), r.uniform(-20, 20), r.uniform(0, 180)))
    m.add(lathe([(0.001, 0), (0.1, 0), (0.14, 0.02), (0.1, 0.012), (0.001, 0.012)], 20, (0.42, -0.2, Z)), "#fff6e8")
    for z, k, c in ((0.018, 0.075, "#e0a860"), (0.04, 0.085, "#6ab84a"), (0.055, 0.08, "#8a4a2a"), (0.075, 0.075, "#e8b06a")):
        m.add(sphere((0.42, -0.2, Z + z + 0.012), (k, k, 0.02 if c != "#e8b06a" else 0.042), 7, 12), c)
    # the gull with somebody's chip
    b = Body()
    b.ell((-0.05, -0.16, Z + 0.2), (0.11, 0.16, 0.105), 0.02)
    b.ell((-0.02, 0.0, Z + 0.35), (0.075, 0.08, 0.075), 0.05)
    b.chain([(-0.06, -0.3, Z + 0.2), (-0.08, -0.42, Z + 0.19)], [0.06, 0.025], 0.04)
    m.body(b, lambda P, N, t: mix(full("#ffffff", P), "#9aa4b0", (P[:, 1] < -0.1) * sstep(0.17, 0.24, P[:, 2] - Z) * 1.0), 0.02, 1100, 1.0)
    for s in (-1, 1):
        m.add(tube([(-0.05 + s * 0.045, -0.14, Z + 0.11), (-0.05 + s * 0.05, -0.13, Z + 0.004)], 0.01, 5), "#ff9a2a")
        eye(m, (-0.02 + s * 0.05, 0.055, Z + 0.38), 0.026, (s * 0.7, 0.7, 0))
    m.add(cone((-0.02, 0.06, Z + 0.345), (0.0, 0.17, Z + 0.33), 0.026, 7), "#ff9a2a")
    box(m, (0.0, 0.15, Z + 0.325), (0.055, 0.01, 0.01), "#ffc84a", 0.004)
    return prop(m, "halls")


def lounger():
    """A sun lounger, taken. The cod was here before the towel. 0.75 wide, y from -1.0 (head) to 1.0."""
    m = Model("HLounger")
    for s in (-1, 1):
        m.add(tube([(s * 0.33, 1.0, 0.33), (s * 0.33, -0.3, 0.33)], 0.028, 8), "#ffffff")
        m.add(tube([(s * 0.33, -0.3, 0.33), (s * 0.33, -1.0, 0.78)], 0.028, 8), "#ffffff")
        for y in (0.85, -0.25):
            m.add(tube([(s * 0.33, y, 0.33), (s * 0.35, y + 0.05, 0.0)], 0.025, 7), "#ffffff")
        m.add(tube([(s * 0.33, -0.72, 0.6), (s * 0.34, -0.62, 0.0)], 0.02, 7), "#ffffff")
    for i in range(13):
        y = 0.94 - 0.1 * i
        box(m, (0, y, 0.345), (0.33, 0.045, 0.012), "#40c8e0" if i % 2 else "#fffaf0", 0.008)
    R = rot(-32.7, 0, 0)
    for i in range(8):
        k = (i + 0.4) / 8
        box(m, (0, -0.3 - 0.7 * k, 0.345 + 0.45 * k), (0.33, 0.045, 0.012), "#40c8e0" if i % 2 else "#fffaf0", 0.008, R)
    # the towel and its owner
    m.add(sweep([V(0, y, 0.372 + max(0, -0.3 - y) * 0.643) for y in np.linspace(0.75, -0.95, 18)], [(-0.27, -0.008), (0.27, -0.008), (0.27, 0.008), (-0.27, 0.008)]), lambda P, N: mix(full("#ff60a0", P), "#fff0f8", (np.sin(P[:, 1] * 21) > 0.2) * 1.0))
    b = Body()
    b.chain([(0, -0.62, 0.78), (0, -0.35, 0.6), (0, 0.1, 0.5), (0, 0.42, 0.45)], [0.13, 0.19, 0.14, 0.05], 0.08)
    for s in (-1, 1):
        b.chain([(s * 0.15, -0.35, 0.62), (s * 0.27, -0.52, 0.66), (s * 0.12, -0.7, 0.8)], [0.045, 0.035, 0.03], 0.03)
    m.body(b, lambda P, N, t: mix(full("#7ab0c8", P), "#fff0d8", sstep(0.25, 0.75, N[:, 2]) * (np.abs(P[:, 0]) < 0.13) * 1.0), 0.026, 2200, 1.0)
    for s in (-1, 1):
        m.add(cone((0, 0.4, 0.45), (s * 0.17, 0.66, 0.44), 0.06, 7), "#7ab0c8")
        m.add(sphere((s * 0.062, -0.66, 0.905), (0.062, 0.05, 0.022), 8, 11, rot(-40, 0, 0)), INK)
    m.add(tube([(-0.03, -0.66, 0.915), (0.03, -0.66, 0.915)], 0.009, 5), INK)
    m.add(tube(spline([(-0.05, -0.52, 0.86), (0, -0.5, 0.85), (0.05, -0.52, 0.86)], 4), 0.011, 6), "#c0505a")
    # a drink within reach
    m.add(lathe([(0.001, 0), (0.12, 0), (0.12, 0.35), (0.14, 0.37), (0.001, 0.38)], 18, (0.52, -0.45, 0)), YELLOW)
    m.add(lathe([(0.001, 0), (0.04, 0), (0.055, 0.13), (0.05, 0.13), (0.001, 0.11)], 14, (0.52, -0.45, 0.38)), "#ff8a5a")
    m.add(tube([(0.52, -0.45, 0.45), (0.55, -0.42, 0.6)], 0.007, 5), "#ffffff")
    m.add(sphere((0.485, -0.45, 0.515), (0.012, 0.03, 0.03), 6, 9), "#ffd23a")
    return prop(m, "halls")


def duck():
    """The duck. He answers to Admiral. 2 m across, 2.6 high."""
    m = Model("HDuck")
    b = Body()
    b.ell((0, -0.08, 0.62), (0.86, 1.0, 0.64), 0.05)
    b.ell((0, 0.4, 1.62), (0.57, 0.57, 0.54), 0.14)
    b.chain([(0, -0.8, 0.86), (0, -1.1, 1.24)], [0.32, 0.1], 0.2)
    for s in (-1, 1):
        b.ell((s * 0.8, -0.12, 0.76), (0.16, 0.5, 0.3), 0.06)
        b.chain([(s * 0.86, -0.4, 0.86), (s * 0.84, -0.72, 1.06)], [0.13, 0.05], 0.08)
    m.body(b, lambda P, N, t: mix(full("#ffd83a", P), "#f0b42a", sstep(0.25, 0.0, P[:, 2])), 0.06, 6400, 1.0)
    b = Body()
    b.ell((0, 0.98, 1.52), (0.25, 0.24, 0.075), 0.02)
    b.ell((0, 0.94, 1.43), (0.19, 0.18, 0.05), 0.03)
    m.body(b, lambda P, N, t: mix(full("#ff8a2a", P), "#c85a14", (np.abs(P[:, 2] - 1.462) < 0.012) * 1.0), 0.03, 900, 1.0)
    for s in (-1, 1):
        eye(m, (s * 0.25, 0.84, 1.8), 0.13, (s * 0.25, 1, 0.05), 0.5)
    # his hat
    m.add(xf(lathe([(0.001, 0), (0.44, 0), (0.45, 0.05), (0.44, 0.14), (0.56, 0.26), (0.54, 0.36), (0.3, 0.42), (0.001, 0.43)], 34), (0, 0.34, 2.06), rot(6, 0, 0)), lambda P, N: mix(full("#ffffff", P), NAVY2, (P[:, 2] < 2.2 - (P[:, 1] - 0.34) * -0.1) * 1.0))
    P = [(math.cos(a) * 0.44, math.sin(a) * 0.44 + 0.02) for a in np.radians(np.linspace(35, 145, 14))] + [(math.cos(a) * 0.62, math.sin(a) * 0.68 + 0.06) for a in np.radians(np.linspace(138, 42, 14))]
    m.add(xf(slab(P, -0.015, 0.02), (0, 0.34, 2.08), rot(-8, 0, 0)), INK)
    m.add(xf(star((0, 0, 0), 0.12, 0.05, 5, 0.5), (0, 0.8, 2.24), rot(14, 0, 0)), GOLD)
    return prop(m, "halls")


# ================================================================== 10: the lighthouse
def lens():
    """The old lamp of the lighthouse, taken down in 1911 and never switched off. 1.35 across, 2.15 high."""
    m = Model("HLens")
    m.add(lathe([(0.001, 0), (0.62, 0), (0.66, 0.04), (0.64, 0.12), (0.5, 0.16), (0.46, 0.4), (0.54, 0.5), (0.001, 0.51)], 34), "#5a3a24")
    m.add(lathe([(0.47, 0.22), (0.5, 0.23), (0.49, 0.33), (0.465, 0.34)], 34), BRASS)
    m.add(lathe([(0.001, 0.5), (0.56, 0.5), (0.58, 0.53), (0.56, 0.58), (0.001, 0.58)], 34), BRASS)
    # stacked rings of glass that bulge towards the middle
    Zs = [0.6, 0.72, 0.84, 0.96, 1.08, 1.34, 1.46, 1.58, 1.70, 1.80]
    for i in range(len(Zs) - 1):
        z0, z1 = Zs[i] + 0.008, Zs[i + 1] - 0.008
        zc = (z0 + z1) / 2
        q = 0.36 + 0.17 * math.cos((zc - 1.21) / 0.62 * 1.25)
        bul = 0.1 if i == 4 else 0.045
        m.add(lathe([(q * 0.7, z0), (q, z0), (q + bul, zc), (q, z1), (q * 0.7, z1)], 34), lambda P, N: mix(full("#a8dce0", P), "#fff2c0", sstep(0.62, 0.0, np.abs(P[:, 2] - 1.21))), glow=0.5)
    for i in range(8):
        a = 2 * math.pi * i / 8
        pts = [(0.36 + 0.17 * math.cos((z - 1.21) / 0.62 * 1.25) + 0.055, z) for z in np.linspace(0.58, 1.82, 11)]
        m.add(tube([(math.cos(a) * r, math.sin(a) * r, z) for r, z in pts], 0.017, 6), BRASS)
    m.add(lathe([(0.001, 1.8), (0.32, 1.8), (0.34, 1.84), (0.2, 1.93), (0.08, 2.02), (0.001, 2.03)], 28), BRASS)
    m.add(sphere((0, 0, 2.07), 0.06, 9, 12), BRASS)
    m.add(tube(spline([(0.5, 0.36, 0.3), (0.66, 0.5, 0.3), (0.68, 0.52, 0.42)], 4), 0.02, 7), BRASS)
    m.add(sphere((0.68, 0.52, 0.45), 0.035, 7, 10), WOOD)
    # the hermit crab who lives in the base
    m.add(sphere((0.2, 0.68, 0.09), (0.1, 0.1, 0.09), 9, 12), "#d8b088")
    m.add(sphere((0.14, 0.67, 0.16), (0.055, 0.055, 0.05), 7, 10), "#c89868")
    for s in (-1, 1):
        eye(m, (0.24 + s * 0.028, 0.785, 0.1), 0.02, (0, 1, 0.3))
        m.add(cone((0.22 + s * 0.06, 0.75, 0.045), (0.24 + s * 0.12, 0.83, 0.012), 0.022, 6), "#e8553a")
    return prop(m, "halls")


def chart():
    """The chart table: one island, one X, one tea stain that three expeditions looked for. 1.5 wide, back at y = -0.4."""
    m = Model("HChart")
    R = rot(12, 0, 0)
    for x in (-0.64, 0.64):
        m.add(tube([(x, -0.3, 0), (x, -0.3, 0.92)], 0.035, 8), WOOD2)
        m.add(tube([(x, 0.3, 0), (x, 0.3, 0.76)], 0.035, 8), WOOD2)
        m.add(tube([(x, -0.3, 0.2), (x, 0.3, 0.2)], 0.022, 7), WOOD2)
    m.add(tube([(-0.64, 0, 0.2), (0.64, 0, 0.2)], 0.022, 7), WOOD2)
    T = lambda x, y, z=0.0: tuple(V(0, 0, 0.87) + rot(-12, 0, 0) @ V(x, y, z))
    Q = rot(-12, 0, 0)
    m.add(rbox(T(0, 0), (0.75, 0.42, 0.025), 0.014, Q), grain("#7a5030", "#5a3820", 6, 0))
    m.add(rbox(T(0, 0.41, 0.03), (0.75, 0.015, 0.02), 0.008, Q), WOOD2)
    # the map
    m.add(rbox(T(-0.12, 0.02, 0.028), (0.5, 0.31, 0.003), 0.002, Q), "#f0dfb4")
    for x, y, a, b in ((-0.32, 0.08, 0.13, 0.09), (-0.2, 0.0, 0.1, 0.07), (0.16, 0.12, 0.09, 0.06), (0.05, -0.16, 0.12, 0.05)):
        m.add(xf(lathe([(0.001, 0.002), (1.0, 0.0)], 16), T(x, y, 0.0325), Q @ np.diag([a, b, 1.0])), "#a8b878")
    for i in range(8):
        k = i / 7
        m.add(rbox(T(-0.3 + 0.44 * k, 0.05 + 0.09 * math.sin(k * 5), 0.034), (0.018, 0.005, 0.002), 0.001, Q @ rot(0, 0, 40 * math.cos(k * 5))), RED)
    for s in (-1, 1):
        m.add(rbox(T(0.17, 0.13, 0.036), (0.045, 0.009, 0.003), 0.002, Q @ rot(0, 0, 45 * s)), RED)
    m.add(xf(lathe([(0.05, 0.0), (0.056, 0.002), (0.062, 0.0)], 20), T(-0.43, -0.16, 0.033), Q), "#b88a50")
    # brass things
    m.add(xf(lathe([(0.001, 0), (0.07, 0), (0.075, 0.02), (0.06, 0.03), (0.001, 0.028)], 22), T(0.5, 0.12, 0.026), Q), BRASS)
    m.add(xf(lathe([(0.001, 0.031), (0.055, 0.03)], 18), T(0.5, 0.12, 0.026), Q), "#fffaf0")
    m.add(rbox(T(0.5, 0.12, 0.06), (0.04, 0.006, 0.002), 0.001, Q @ rot(0, 0, 35)), RED)
    m.add(tube([T(0.42, -0.12, 0.06), T(0.62, -0.2, 0.06)], [0.045, 0.035], 12), BRASS)
    m.add(tube([T(0.6, -0.19, 0.06), T(0.7, -0.23, 0.06)], 0.028, 11), WOOD2)
    # rolled charts in a barrel, a stool, the lamp
    m.add(lathe([(0.001, 0), (0.14, 0), (0.165, 0.18), (0.15, 0.36), (0.13, 0.36), (0.12, 0.04), (0.001, 0.04)], 20, (0.98, 0, 0)), WOOD)
    for z in (0.08, 0.28):
        m.add(lathe([(0.15, z - 0.015), (0.17, z - 0.012), (0.172, z + 0.012), (0.155, z + 0.015)], 20, (0.98, 0, 0)), INK)
    for i, (a, l) in enumerate(((0.3, 0.72), (1.6, 0.84), (3.0, 0.68), (4.4, 0.78))):
        o = V(0.98 + math.cos(a) * 0.05, math.sin(a) * 0.05, 0.1)
        m.add(tube([tuple(o), tuple(o + V(math.cos(a) * 0.09, math.sin(a) * 0.09, l))], 0.032, 9), ("#f4e8c8", "#ecdcb0", "#f8f0d8", "#e8d4a0")[i])
    m.add(tube([(-0.6, -0.33, 0.95), (-0.6, -0.33, 1.05)], 0.03, 8), BRASS)
    m.add(lathe([(0.001, 0), (0.07, 0), (0.08, 0.03), (0.06, 0.05), (0.07, 0.16), (0.05, 0.22), (0.02, 0.24), (0.001, 0.24)], 16, (-0.6, -0.33, 1.02)), lambda P, N: mix(full("#ffd890", P), BRASS, ((P[:, 2] < 1.075) | (P[:, 2] > 1.21)) * 1.0), glow=0.7)
    m.add(lathe([(0.001, 0.42), (0.17, 0.42), (0.18, 0.45), (0.17, 0.48), (0.001, 0.485)], 20, (-0.1, 0.72, 0)), WOOD)
    for i in range(3):
        a = 2.1 * i + 0.5
        m.add(tube([(-0.1 + math.cos(a) * 0.1, 0.72 + math.sin(a) * 0.1, 0.42), (-0.1 + math.cos(a) * 0.17, 0.72 + math.sin(a) * 0.17, 0)], 0.02, 7), WOOD2)
    return prop(m, "halls")


def cargo():
    """What the last ship left: a crate, a barrel, a rope, and the gull that signed for it. 1.7 wide, back at y = -0.45."""
    m = Model("HCargo")
    def crate(c, h, a=0):
        R = rot(0, 0, a)
        C = V(*c)
        box(m, tuple(C + V(0, 0, h)), (h * 0.95, h * 0.95, h * 0.95), "#a87848", 0.01, R)
        for sx in (-1, 1):
            for sy in (-1, 1):
                box(m, tuple(C + R @ V(sx * h * 0.93, sy * h * 0.93, h)), (h * 0.1, h * 0.1, h), WOOD2, 0.01, R)
            for z in (0.1, 1.9):
                box(m, tuple(C + R @ V(0, sx * h * 0.95, z * h)), (h * 0.9, h * 0.07, h * 0.1), WOOD2, 0.008, R)
                box(m, tuple(C + R @ V(sx * h * 0.95, 0, z * h)), (h * 0.07, h * 0.9, h * 0.1), WOOD2, 0.008, R)
    crate((-0.42, 0, 0), 0.38, 4)
    crate((-0.46, -0.04, 0.765), 0.24, -16)
    m.add(lathe([(0.001, 0), (0.24, 0), (0.29, 0.16), (0.31, 0.4), (0.29, 0.64), (0.24, 0.8), (0.21, 0.8), (0.21, 0.77), (0.001, 0.77)], 28, (0.42, -0.1, 0)), grain("#a87040", "#7a4e2a", 8, 2))
    for z, r in ((0.14, 0.29), (0.3, 0.312), (0.52, 0.31), (0.68, 0.285)):
        m.add(lathe([(r - 0.01, z - 0.022), (r + 0.008, z - 0.02), (r + 0.008, z + 0.02), (r - 0.01, z + 0.022)], 28, (0.42, -0.1, 0)), INK)
    X = np.linspace(0, 1, 88)
    m.add(tube([(0.36 + math.cos(t * 28) * (0.27 - 0.035 * math.floor(t * 28 / 6.283) * 0.25), 0.44 + math.sin(t * 28) * 0.2, 0.05 + 0.19 * t) for t in X], 0.036, 6), ROPE)
    # the lantern
    m.add(lathe([(0.001, 0), (0.08, 0), (0.085, 0.03), (0.06, 0.04), (0.065, 0.17), (0.075, 0.19), (0.03, 0.24), (0.001, 0.25)], 16, (0.44, -0.12, 0.775)), lambda P, N: mix(full(INK, P), "#ffc860", (P[:, 2] > 0.82) * (P[:, 2] < 0.94) * 1.0), glow=0.45)
    m.add(ring((0.44, -0.12, 1.05), 0.055, 0.008, -20, 200, 14, 5), INK)
    # the gull
    Z = 1.245
    b = Body()
    b.ell((-0.46, -0.04, Z + 0.21), (0.11, 0.17, 0.11), 0.02)
    b.ell((-0.44, 0.1, Z + 0.37), (0.08, 0.085, 0.08), 0.05)
    b.chain([(-0.47, -0.18, Z + 0.21), (-0.48, -0.31, Z + 0.2)], [0.065, 0.025], 0.04)
    m.body(b, lambda P, N, t: mix(full("#ffffff", P), "#8a94a0", (P[:, 1] < 0.02) * sstep(0.18, 0.25, P[:, 2] - Z) * 1.0), 0.02, 1200, 1.0)
    for s in (-1, 1):
        m.add(tube([(-0.46 + s * 0.045, -0.03, Z + 0.12), (-0.46 + s * 0.05, -0.02, Z + 0.004)], 0.011, 5), "#ff9a2a")
        eye(m, (-0.44 + s * 0.052, 0.155, Z + 0.4), 0.028, (s * 0.6, 0.8, 0))
    m.add(cone((-0.44, 0.16, Z + 0.36), (-0.43, 0.28, Z + 0.34), 0.028, 7), "#ff9a2a")
    m.add(lathe([(0.001, 0), (0.075, 0), (0.078, 0.03), (0.09, 0.05), (0.085, 0.08), (0.001, 0.085)], 16, (-0.44, 0.09, Z + 0.43)), NAVY2)
    fish(m, (-0.42, 0.27, Z + 0.335), 0.26, "#9ab4c8", "#f4f8fa", rot(0, 0, 8), 1.4, False, 300)
    return prop(m, "halls")


# ================================================================== 17: the zoo's rainforest house
def treeseat():
    """The big tree in the middle of the hall, a bench all round it, a frog who gives directions and a sloth who doesn't. 3 across, 4 high."""
    m = Model("HTreeSeat")
    bark = lambda P, N, t=None: mix(full("#7a5636", P), "#5a3c22", sstep(-0.05, 0.3, fbm(P * V(1, 1, 0.25), 5.0, 3, 3)))
    m.add(lathe([(0.001, 0), (0.78, 0), (0.8, 0.04), (0.78, 0.3), (0.72, 0.31), (0.001, 0.31)], 34), "#8a8478")
    m.add(lathe([(0.001, 0.335), (0.74, 0.3)], 28), "#4a3426")
    b = Body()
    b.chain([(0, 0, 0.2), (0.02, 0.0, 1.2), (-0.04, 0.02, 2.4), (0.05, 0, 3.4)], [0.36, 0.27, 0.23, 0.17], 0.1)
    for i in range(6):
        q = math.radians(20 + 60 * i)
        b.chain([(math.cos(q) * 0.6, math.sin(q) * 0.6, 0.26), (math.cos(q) * 0.36, math.sin(q) * 0.36, 0.46), (math.cos(q) * 0.16, math.sin(q) * 0.16, 1.05)], [0.07, 0.1, 0.09], 0.1)
    for a, z, l, h in ((25, 2.35, 0.85, 0.55), (150, 2.65, 0.8, 0.5), (265, 2.2, 0.9, 0.5), (80, 3.1, 0.6, 0.5)):
        q = math.radians(a)
        b.chain([(math.cos(q) * 0.1, math.sin(q) * 0.1, z - 0.1), (math.cos(q) * l * 0.55, math.sin(q) * l * 0.55, z + h * 0.35), (math.cos(q) * l, math.sin(q) * l, z + h)], [0.12, 0.085, 0.05], 0.08)
    m.body(b, bark, 0.05, 5200, 1.0)
    # crowns of big leaves
    r = np.random.default_rng(9)
    for a, z, l, h, n in ((25, 2.35, 0.85, 0.55, 9), (150, 2.65, 0.8, 0.5, 9), (265, 2.2, 0.9, 0.5, 9), (80, 3.1, 0.6, 0.5, 8), (0, 2.9, 0.05, 0.6, 9)):
        o = V(math.cos(math.radians(a)) * l, math.sin(math.radians(a)) * l, z + h)
        for i in range(n):
            q = 2 * math.pi * i / n + r.uniform(-0.2, 0.2)
            L = r.uniform(0.55, 0.8)
            d = V(math.cos(q), math.sin(q), 0)
            m.add(leaf([o, o + d * L * 0.5 + V(0, 0, 0.17), o + d * L + V(0, 0, -0.08 - 0.12 * (i % 2))], 0.17, 0.008, nu=8, fold=0.2), ("#3f9a48", "#58b050", "#2f7f40")[(i + int(a)) % 3])
    # the bench
    m.add(arc(0.98, 1.4, 0.42, 0.475, 0, 359.5, 48), "#c08a50")
    for i in range(8):
        q = math.radians(45 * i + 10)
        box(m, (math.cos(q) * 1.2, math.sin(q) * 1.2, 0.21), (0.17, 0.045, 0.21), WOOD2, 0.012, rot(0, 0, 45 * i + 10))
    for r0 in (1.12, 1.26):
        m.add(arc(r0 - 0.006, r0 + 0.006, 0.475, 0.4775, 0, 359.5, 48), WOOD2)
    # the frog
    b = Body()
    b.ell((0.0, 1.2, 0.62), (0.17, 0.17, 0.13), 0.02)
    b.ell((0.0, 1.28, 0.76), (0.15, 0.13, 0.1), 0.05)
    for s in (-1, 1):
        b.chain([(s * 0.12, 1.12, 0.6), (s * 0.26, 1.22, 0.62), (s * 0.2, 1.34, 0.5)], [0.07, 0.05, 0.035], 0.03)
        b.ell((s * 0.085, 1.3, 0.85), (0.05, 0.05, 0.05), 0.02)
    b.chain([(0.12, 1.28, 0.66), (0.28, 1.36, 0.74), (0.42, 1.36, 0.88)], [0.035, 0.028, 0.03], 0.02)
    b.chain([(-0.12, 1.28, 0.62), (-0.13, 1.37, 0.5)], [0.035, 0.03], 0.02)
    m.body(b, lambda P, N, t: mix(full("#5ac04a", P), "#f0f0a0", sstep(0.68, 0.58, P[:, 2]) * (P[:, 1] > 1.2) * 1.0), 0.02, 2600, 1.0)
    for s in (-1, 1):
        eye(m, (s * 0.09, 1.335, 0.87), 0.045, (0, 1, 0), 0.5)
    m.add(tube(spline([(-0.1, 1.38, 0.755), (0, 1.415, 0.73), (0.1, 1.38, 0.755)], 5), 0.012, 6), "#2f7f30")
    for k in range(3):
        m.add(sphere((0.425 + 0.035 * (k - 1), 1.365, 0.93), 0.022, 6, 8), "#ff9a3a")
    # the sloth, hanging from a branch
    c = V(math.cos(math.radians(25)) * 0.62, math.sin(math.radians(25)) * 0.62, 2.3)
    b = Body()
    b.ell(tuple(c + V(0, 0, -0.02)), (0.24, 0.16, 0.15), 0.03, "f")
    b.ell(tuple(c + V(0.28, 0.06, 0.06)), (0.13, 0.12, 0.12), 0.04, "f")
    for dx in (-0.17, 0.14):
        for s in (-1, 1):
            b.chain([tuple(c + V(dx, s * 0.1, 0.02)), tuple(c + V(dx * 1.2, s * 0.14, 0.24)), tuple(c + V(dx * 1.1, s * 0.03, 0.42 + (0.06 if dx > 0 else 0)))], [0.055, 0.045, 0.04], 0.03, "f")
    m.body(b, "#a8916e", 0.024, 1900, 1.0)
    f = c + V(0.36, 0.13, 0.05)
    m.add(sphere(tuple(f), (0.085, 0.06, 0.085), 9, 12, rot(0, 0, -30)), "#efe2c4")
    for s in (-1, 1):
        m.add(sphere(tuple(f + V(0.035 - 0.035 * s, 0.045 + 0.02 * s, 0.015)), (0.026, 0.02, 0.018), 7, 9), "#4a3a2a")
    m.add(sphere(tuple(f + V(0.045, 0.06, -0.015)), 0.016, 6, 8), INK)
    return prop(m, "halls")


def classroom():
    """The school corner: a low table, five toadstools, drawings of Mr Moss. 2.2 across."""
    m = Model("HClass")
    m.add(lathe([(0.001, 0.0), (0.24, 0.0), (0.26, 0.04), (0.2, 0.2), (0.22, 0.46), (0.001, 0.46)], 22), "#7a5636")
    m.add(lathe([(0.001, 0.46), (0.66, 0.46), (0.7, 0.485), (0.68, 0.525), (0.001, 0.53)], 40), "#e0b070")
    for i in range(5):
        q = math.radians(18 + 72 * i)
        x, y = math.cos(q) * 1.0, math.sin(q) * 1.0
        c = ("#e0483a", "#f0a030", "#5a9ad0", "#e0483a", "#8a5ac0")[i]
        m.add(lathe([(0.001, 0), (0.09, 0), (0.075, 0.06), (0.08, 0.24), (0.001, 0.24)], 16, (x, y, 0)), "#f4ead2")
        m.add(lathe([(0.001, 0.22), (0.18, 0.22), (0.21, 0.26), (0.18, 0.33), (0.1, 0.375), (0.001, 0.39)], 24, (x, y, 0)), c)
        for k in range(5):
            a = 1.257 * k + i
            m.add(sphere((x + math.cos(a) * 0.12, y + math.sin(a) * 0.12, 0.357), (0.032, 0.032, 0.014), 5, 9), "#fffaf0")
    # paper with the works of great artists
    Z = 0.53
    r = np.random.default_rng(8)
    for i, (x, y, a) in enumerate(((0.36, 0.2, 20), (-0.05, 0.42, 80), (-0.4, 0.06, 170), (-0.12, -0.4, 250), (0.34, -0.26, 310))):
        R = rot(0, 0, a - 90)
        o = V(x, y, Z)
        box(m, tuple(o + V(0, 0, 0.003 + 0.001 * i)), (0.13, 0.095, 0.002), "#fffef8", 0.001, R)
        c = ("#3a9a4a", "#e0483a", "#3a7ad0", "#f0a030", "#8a5ac0")[i]
        for k in range(3):
            w = V(-0.05 + 0.05 * k, 0.01 * (k % 2), 0.0065 + 0.001 * i)
            m.add(sphere(tuple(o + R @ w), (0.03 - 0.006 * k, 0.025, 0.002), 5, 10, R), c)
        m.add(rbox(tuple(o + R @ V(0, -0.055, 0.0065 + 0.001 * i)), (0.09, 0.006, 0.0015), 0.001, R), "#7ab84a")
        q = V(*r.uniform(-0.05, 0.05, 2), 0)
        m.add(tube([tuple(o * 1.0 + R @ V(0.16, -0.05, 0.014)), tuple(o + R @ V(0.18, 0.05, 0.014))], 0.012, 7), c)
    pot(m, (0.0, 0.02, Z), 0.07, 0.12, "#5a9ad0", "#2b2f38")
    for k in range(6):
        a = k * 1.05
        m.add(tube([(math.cos(a) * 0.03, 0.02 + math.sin(a) * 0.03, Z + 0.05), (math.cos(a) * 0.075, 0.02 + math.sin(a) * 0.075, Z + 0.21)], 0.011, 6), ("#e0483a", "#f0a030", "#ffd83a", "#3a9a4a", "#3a7ad0", "#8a5ac0")[k])
    # a tapir who sits on the last stool
    x, y = math.cos(math.radians(306)) * 1.0, math.sin(math.radians(306)) * 1.0
    d = V(-x, -y, 0)
    b = Body()
    b.ell((x, y, 0.53), (0.14, 0.14, 0.15), 0.02)
    b.ell((x + d[0] * 0.06, y + d[1] * 0.06, 0.73), (0.11, 0.11, 0.105), 0.03)
    b.chain([(x + d[0] * 0.12, y + d[1] * 0.12, 0.71), (x + d[0] * 0.24, y + d[1] * 0.24, 0.66)], [0.06, 0.035], 0.04)
    m.body(b, lambda P, N, t: mix(full("#4a4a54", P), "#f4f4f0", (np.abs(P[:, 2] - 0.54) < 0.085) * 1.0), 0.02, 1300, 1.0)
    side = V(-d[1], d[0], 0)
    for s in (-1, 1):
        p = V(x, y, 0.77) + d * 0.13 + side * s * 0.065
        eye(m, tuple(p), 0.026, tuple(d + side * s * 0.4))
        m.add(sphere(tuple(V(x, y, 0.835) + side * s * 0.085), (0.035, 0.035, 0.045), 7, 9), "#4a4a54")
    return prop(m, "halls")


def eggs():
    """Whose egg is this? Four nests on a stepped stand. Number three would like some privacy. 2.0 wide, back at y = -0.35, 1.75 high."""
    m = Model("HEggs")
    box(m, (0, -0.3, 0.95), (1.0, 0.035, 0.78), "#3a6a4a", 0.02)
    m.add(xf(board([(-1.0, 0.0), (1.0, 0.0), (0.8, 0.2), (0.3, 0.26), (0, 0.3), (-0.3, 0.26), (-0.8, 0.2)], -0.034, 0.034), (0, -0.3, 1.71)), "#3a6a4a")
    for s in (-1, 1):
        box(m, (s * 0.94, -0.24, 0.45), (0.05, 0.06, 0.45), WOOD2, 0.015)
    # their parents, as shadows on the board
    def fig(pts, x, z, s):
        m.add(xf(board([(a * s, b * s) for a, b in pts], 0.0, 0.012), (x, -0.262, z)), "#a8d08a")
    fig([(-0.5, 0), (-0.42, 0.25), (-0.1, 0.42), (0.2, 0.42), (0.34, 0.62), (0.52, 0.62), (0.56, 0.48), (0.4, 0.4), (0.44, 0.12), (0.5, 0), (0.3, 0), (0.22, 0.12), (-0.2, 0.12), (-0.3, 0)], -0.72, 1.3, 0.32)
    fig([(-0.3, 0), (-0.32, 0.3), (-0.05, 0.42), (0.04, 0.95), (0.2, 1.02), (0.36, 0.9), (0.18, 0.86), (0.16, 0.4), (0.1, 0.2), (0.04, 0.0), (-0.02, 0.0), (0.0, 0.18), (-0.18, 0.18), (-0.2, 0.0)], -0.24, 1.24, 0.34)
    fig([(-0.6, 0.0), (-0.5, 0.14), (-0.2, 0.2), (0.2, 0.22), (0.4, 0.18), (0.62, 0.1), (0.6, 0.02), (0.36, 0.0), (0.3, -0.1), (0.2, 0.0), (-0.2, 0.0), (-0.28, -0.1), (-0.36, 0.0)], 0.24, 1.36, 0.36)
    fig([(-0.3, 0.05), (-0.45, 0.3), (-0.2, 0.55), (0.1, 0.55), (0.25, 0.45), (0.3, 0.2), (0.45, 0.0), (0.2, 0.05), (0.1, -0.02), (-0.1, 0.05), (-0.25, -0.05)], 0.72, 1.3, 0.34)
    for i, (x, h) in enumerate(((-0.72, 0.42), (-0.24, 0.62), (0.24, 0.5), (0.72, 0.7))):
        box(m, (x, 0.05, h / 2), (0.21, 0.25, h / 2), ("#a87848", "#c09058")[i % 2], 0.02)
        box(m, (x, 0.302, h - 0.13), (0.1, 0.006, 0.06), "#f4ead2", 0.004)
        for k in range(i + 1):
            m.add(sphere((x + 0.045 * (k - i / 2), 0.31, h - 0.13), 0.014, 5, 7), INK)
        rr = np.random.default_rng(i)
        for k in range(15):
            a = 2 * math.pi * k / 15 + rr.uniform(-0.1, 0.1)
            c0 = V(x + math.cos(a) * 0.145, 0.05 + math.sin(a) * 0.145, h + 0.02 + 0.02 * (k % 3))
            t = V(-math.sin(a), math.cos(a), rr.uniform(-0.25, 0.25)) * 0.1
            m.add(tube([tuple(c0 - t), tuple(c0 + t)], 0.013, 5), ("#c8a060", "#a87f44", "#e0c080")[k % 3])
        m.add(lathe([(0.001, 0.012), (0.14, 0.0)], 16, (x, 0.05, h)), "#a87f44")
    def egg(x, h, r, z, col, spots=None):
        P, T, N = sphere((0, 0, 0), 1.0, 16, 22)
        Q = P * V(r, r, r * 1.3)
        Q[:, :2] *= (1 - 0.2 * P[:, 2:3])
        N = normals(Q, T)
        N = -N if (N * P).sum() < 0 else N
        def c(P, N):
            C = full(col, P)
            if spots:
                C = mix(C, spots, sstep(0.36, 0.28, cells(P, 1.1 / r * 0.35, 3)[0]))
            return C
        m.add(xf((Q, T, N), (x, 0.05, h + z)), c)
    egg(-0.72, 0.42, 0.1, 0.12, "#f4f0e0", "#a8b878")
    egg(-0.24, 0.62, 0.135, 0.16, "#5aa088", "#3a7a68")
    egg(0.72, 0.7, 0.075, 0.09, "#f0a8b8", "#d86a88")
    # number three: hatched as far as the eyes
    egg(0.24, 0.5, 0.115, 0.14, "#f4e4c0", "#d8a860")
    box(m, (0.24, 0.155, 0.665), (0.085, 0.02, 0.038), INK, 0.03)
    for s in (-1, 1):
        eye(m, (0.24 + s * 0.036, 0.17, 0.668), 0.03, (0.3, 1, 0))
        m.add(cone((0.24 + s * 0.09, 0.15, 0.665), (0.24 + s * 0.12, 0.13, 0.7), 0.014, 4), INK)
    return prop(m, "halls")


def dig():
    """A sandpit with half a dinosaur in it: skull, spine and ribs come out of the sand, one short arm waves. Bucket, brush and trowel lie
    where somebody was called to lunch. 2.6 x 1.8, the frame 0.3 high, the skull 0.72."""
    m = Model("HDig")
    A, B, BONE, BONE2 = 1.3, 0.9, "#f4e9cf", "#cdb98e"
    for s in (-1, 1):
        box(m, (0, s * (B - 0.06), 0.15), (A, 0.06, 0.15), "#b07a48", 0.025)
        box(m, (s * (A - 0.06), 0, 0.15), (0.06, B - 0.12, 0.15), "#a06c3e", 0.025)
        for t in (-1, 1):
            box(m, (s * (A - 0.07), t * (B - 0.07), 0.18), (0.09, 0.09, 0.18), "#7c4f2c", 0.03)
    # the sand: heaped up at the edges, swept away round the bones
    nx, ny = 44, 30
    X, Y = np.meshgrid(np.linspace(-A + 0.1, A - 0.1, nx), np.linspace(-B + 0.1, B - 0.1, ny), indexing="ij")
    P = np.stack([X, Y, np.zeros_like(X)], -1).reshape(-1, 3)
    spine = lambda x: 0.08 + 0.16 * np.sin(1.7 * x + 0.4)
    near = np.abs(P[:, 1] - spine(P[:, 0]))
    P[:, 2] = 0.2 + 0.05 * fbm(P, 2.6, 4) - 0.075 * sstep(0.5, 0.2, near) + 0.05 * sstep(0.62, 0.8, np.abs(P[:, 1]))
    P[:, 2] += 0.12 * np.exp(-((P[:, 0] + 0.75) ** 2 + (P[:, 1] + 0.5) ** 2) / 0.05)
    T = grid_tris(nx, ny)
    N = normals(P, T)
    if N[:, 2].mean() < 0:
        N, T = -N, T[:, ::-1].copy()
    # (a closed heap: a skirt down to the floor behind the frame, and a lid below)
    G = np.arange(nx * ny).reshape(nx, ny)
    rim = np.concatenate([G[:, 0], G[-1, 1:], G[-2::-1, -1], G[0, -2:0:-1]])
    k, low = len(rim), P[rim] * V(1, 1, 0) + V(0, 0, 0.03)
    side = np.array([t for i in range(k) for t in ((i, i + k, (i + 1) % k), ((i + 1) % k, i + k, (i + 1) % k + k))])
    SP = np.vstack([P[rim], low])
    SN = SP * V(1, 1, 0)
    SN /= np.linalg.norm(SN, axis=1, keepdims=True)
    m.add((SP, _out(SP, side, SN).astype(np.int32), SN), "#d2ab6a")
    fan = np.array([(i, (i + 1) % k, k) for i in range(k)])
    BP = np.vstack([low, V(0, 0, 0.03)[None]])
    BN = np.tile(V(0, 0, -1.0), (k + 1, 1))
    m.add((BP, _out(BP, fan, BN).astype(np.int32), BN), "#d2ab6a")
    m.add((P, T.astype(np.int32), N), lambda P, N: mix(mix(full("#e8c98c", P), "#d2ab6a", sstep(0.45, 0.65, noise(P, 9, 2))), "#b98f56",
        sstep(0.19, 0.13, P[:, 2])))
    z = lambda x: 0.21 + 0.035 * math.cos(3 * x)
    # the spine, down to the tip of the tail, and its thorns
    xs = np.linspace(-1.02, 0.5, 15)
    for i, x in enumerate(xs):
        r = 0.026 + 0.03 * sstep(-1.05, -0.1, x)
        m.add(sphere((x, spine(x), z(x)), (r * 1.15, r, r), 6, 8), BONE)
        if i > 2:
            m.add(cone((x, spine(x), z(x) + r * 0.6), (x - 0.03, spine(x), z(x) + r * 2.4), r * 0.55, 5), BONE2)
    # ribs: out of the spine, over the sand and back into it
    for i, x in enumerate((-0.32, -0.19, -0.06, 0.07, 0.2)):
        w = (0.2, 0.27, 0.31, 0.3, 0.24)[i]
        for s in (-1, 1):
            q = [(x - 0.02 * k / 6, spine(x) + s * w * math.sin(k / 6 * 1.75), z(x) + 0.15 * math.sin(k / 6 * math.pi) - 0.1 * (k / 6) ** 2) for k in range(7)]
            m.add(tube(q, np.interp(np.linspace(0, 1, 7), (0, 0.5, 1), (0.026, 0.024, 0.014)), 7), BONE)
    # the skull looks up: is it lunch time already?
    b = Body()
    R = rot(0, -16, 14)
    C = V(0.72, 0.2, 0.42)
    at = lambda x, y, zz: tuple(C + R @ V(x, y, zz))
    b.ell(at(-0.06, 0, 0.06), (0.17, 0.145, 0.14), 0.02, R=R)
    b.chain([at(0.02, 0, 0.03), at(0.3, 0, -0.01)], [0.115, 0.085], 0.05, flat=(2, 0.85))
    b.chain([at(-0.14, 0.09, -0.02), at(-0.12, 0.1, -0.13)], [0.045, 0.035], 0.04)
    b.chain([at(-0.14, -0.09, -0.02), at(-0.12, -0.1, -0.13)], [0.045, 0.035], 0.04)
    for s in (-1, 1):
        b.ell(at(0.0, s * 0.125, 0.08), 0.062, 0.015, cut=True)
        b.ell(at(-0.15, s * 0.15, 0.02), (0.05, 0.05, 0.04), 0.015, cut=True)
        b.ell(at(0.34, s * 0.05, 0.05), 0.024, 0.01, cut=True)
    m.body(b, lambda P, N, t: mix(full(BONE, P), BONE2, sstep(0.55, 0.7, noise(P, 14, 5))), 0.014, 1500, 1.0)
    j = Body()
    for s in (-1, 1):
        j.chain([at(-0.13, s * 0.1, -0.16), at(0.05, s * 0.085, -0.21), at(0.28, s * 0.035, -0.17)], [0.04, 0.038, 0.034], 0.03)
    m.body(j, BONE, 0.014, 500, 1.0)
    for s in (-1, 1):
        # eye sockets that still manage to look surprised
        m.add(sphere(at(0.0, s * 0.088, 0.08), 0.052, 7, 10), "#33261a")
        m.add(sphere(at(0.022, s * 0.128, 0.098), 0.017, 6, 8), "#fff6dc")
        for k in range(6):
            x = 0.06 + k * 0.05
            y = s * (0.088 - 0.028 * (k / 5) ** 2)
            m.add(cone(at(x, y, -0.05), at(x, y, -0.05 - (0.062, 0.05, 0.07, 0.05, 0.062, 0.045)[k]), 0.018, 5), "#fffaf0")
            if k % 2:
                m.add(cone(at(x - 0.02, y * 0.86, -0.17), at(x - 0.02, y * 0.86, -0.115), 0.014, 5), "#fffaf0")
    m.add(tube([(0.5, spine(0.5), z(0.5)), (0.58, 0.2, 0.33), tuple(C + R @ V(-0.17, 0, 0.0))], (0.05, 0.045, 0.045), 8), BONE)
    # the famous little arm
    arm = [(0.33, -0.19, 0.16), (0.37, -0.25, 0.32), (0.45, -0.27, 0.44)]
    m.add(tube(arm[:2], (0.024, 0.02), 7), BONE)
    m.add(tube(arm[1:], (0.02, 0.017), 7), BONE)
    m.add(sphere(arm[1], 0.03, 6, 8), BONE)
    for a in (-0.5, 0.45):
        m.add(cone(arm[2], (0.45 + 0.09 * math.sin(a) + 0.02, -0.27, 0.44 + 0.1 * math.cos(a)), 0.016, 5), "#fffaf0")
    # tools: a bucket with sand, a brush, a trowel stuck in the heap
    m.add(lathe([(0.001, 0.0), (0.085, 0.0), (0.115, 0.17), (0.125, 0.175), (0.125, 0.19), (0.105, 0.19), (0.1, 0.15), (0.001, 0.17)], 18,
        (0.98, -0.52, 0.2)), lambda P, N: mix(full("#e2543e", P), "#e8c98c", (np.hypot(P[:, 0] - 0.98, P[:, 1] + 0.52) < 0.101) * (P[:, 2] > 0.33)))
    m.add(tube([(0.98 + 0.118 * math.cos(q), -0.52 - 0.05 * math.sin(q), 0.385 + 0.1 * math.sin(q)) for q in np.linspace(0, math.pi, 9)], 0.007, 5),
        "#f4ead2")
    Q = rot(0, 0, 28)
    box(m, (0.38, -0.6, 0.232), (0.11, 0.018, 0.014), "#3a7ac0", 0.012, Q)
    box(m, tuple(V(0.38, -0.6, 0.232) + Q @ V(0.15, 0, 0)), (0.05, 0.034, 0.013), "#f0dfb0", 0.008, Q)
    m.add(tube([(-0.75, -0.5, 0.33), (-0.79, -0.52, 0.47)], 0.009, 6), "#8a8f98")
    m.add(tube([(-0.79, -0.52, 0.46), (-0.825, -0.54, 0.585)], (0.02, 0.024), 9), "#3a9a6a")
    # string on pegs, very scientific
    pegs = [(-1.05, 0.62), (-0.1, 0.64), (0.95, 0.6)]
    for x, y in pegs:
        m.add(cone((x, y, 0.44), (x, y, 0.16), 0.02, 6), "#b07a48")
        m.add(sphere((x, y, 0.44), 0.024, 5, 7), "#ff7a3a")
    for (a, c), (d, e) in zip(pegs[:-1], pegs[1:]):
        m.add(tube([(a + (d - a) * t, c + (e - c) * t, 0.41 - 0.05 * math.sin(math.pi * t)) for t in np.linspace(0, 1, 7)], 0.005, 4), "#fff2d0")
    return prop(m, "halls")
