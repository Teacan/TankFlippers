"""Furniture for the back rooms of the job houses: restaurant kitchen, mad lab, hatchery, pump room, keeper's cabin, changing rooms,
stock rooms. Metres, front = +y, back at the wall (-y), origin on the floor."""
from p_clinic import *

INK, WOOD, WOOD2, RED, CREAM, BRASS, GREEN = "#2b2f38", "#9a6a40", "#6e4a2c", "#d8404c", "#f4ead2", "#e0a83a", "#4fae5a"


def box(m, c, h, col, b=0.02, R=None, glow=0.0):
    m.add(rbox(c, h, b, R), col, glow=glow)


def pot(m, c, r, h, col, fill=None, glow=0.0):
    x, y, z = c
    m.add(lathe([(0.001, z), (r * 0.94, z), (r, z + 0.02), (r, z + h), (r * 0.93, z + h), (r * 0.9, z + h - 0.03), (0.001, z + h - 0.03)], 22, (x, y, 0)), col)
    if fill:
        m.add(lathe([(0.001, z + h - 0.024), (r * 0.9, z + h - 0.026)], 20, (x, y, 0)), fill, glow=glow)


def wheel(m, c, r, col, R=None):
    """A valve's hand wheel, its axis along +y."""
    R = R if R is not None else np.eye(3)
    C = V(*c)
    A = [2 * math.pi * i / 18 for i in range(19)]
    m.add(tube([tuple(C + R @ V(math.cos(a) * r, 0, math.sin(a) * r)) for a in A], r * 0.13, 8), col)
    for k in range(3):
        a = math.pi * k / 3
        d = V(math.cos(a) * r, 0, math.sin(a) * r)
        m.add(tube([tuple(C - R @ d), tuple(C + R @ d)], r * 0.08, 6), col)
    m.add(sphere(tuple(C), r * 0.22, 7, 10), INK)


def fish(m, c, L, col, belly="#f4f0e0", R=None, eyes=1.0, mouth=True, fine=1100):
    """A lying, rather surprised fish, `L` long, its head towards +x."""
    R = R if R is not None else np.eye(3)
    C = V(*c)
    T = lambda x, y, z: tuple(C + R @ V(x * L, y * L, z * L))
    b = Body()
    b.chain([(0.36, 0, 0), (0.12, 0, 0.0), (-0.18, 0, 0), (-0.38, 0, 0)], [0.1, 0.165, 0.11, 0.035], 0.12)
    P, Tt, N = b.mesh(0.03 if fine > 500 else 0.05, fine, 1.0, 2)
    nu, nv = (8, 12) if fine > 500 else (5, 7)
    m.add(xf((P, Tt, N), tuple(C), R, L), lambda p, n: mix(full(col, p), belly, sstep(0.1, -0.6, n @ (R @ V(0, 0, 1)))))
    m.add(cone(T(-0.36, 0, 0), T(-0.54, 0, 0.17), 0.05 * L, 7), col)
    m.add(cone(T(-0.36, 0, 0), T(-0.54, 0, -0.15), 0.05 * L, 7), col)
    m.add(cone(T(0.04, 0, 0.13), T(-0.14, 0, 0.27), 0.06 * L, 7), col)
    for s in (1, -1):
        m.add(sphere(T(0.3, s * 0.085, 0.055), 0.048 * L * eyes, nu, nv), "#ffffff")
        m.add(sphere(T(0.325, s * 0.122, 0.06), 0.022 * L * eyes, nu - 1, nv - 1), "#14141c")
    if mouth:
        m.add(tube([T(0.455 + 0.016 * math.cos(a), 0.03 * math.cos(a), 0.03 * math.sin(a) - 0.02) for a in np.linspace(0, 6.283, nv + 1)], 0.012 * L, 5), "#c0505a")


# ================================================================== 5: Sushi Zen
def range_():
    """The stove: two woks over a flame that is too big, a stock pot, the hood above. 1.7 m wide."""
    m = Model("RRange")
    box(m, (0, 0, 0.45), (0.85, 0.36, 0.41), STEEL, 0.02)
    box(m, (0, 0.01, 0.06), (0.8, 0.33, 0.05), INK, 0.01)
    box(m, (0, 0, 0.88), (0.87, 0.38, 0.025), "#aab4be", 0.012)
    for x in (-0.42, 0.42):
        box(m, (x, 0.365, 0.42), (0.36, 0.012, 0.22), "#aeb8c2", 0.01)
        m.add(tube([(x - 0.26, 0.4, 0.58), (x + 0.26, 0.4, 0.58)], 0.013, 8), INK)
    for i in range(5):
        m.add(xf(lathe([(0.001, 0.0), (0.034, 0.0), (0.03, 0.03), (0.001, 0.03)], 14), (-0.6 + 0.3 * i, 0.375, 0.76), rot(-90, 0, 0)), RED)
    for x, k in ((-0.5, 0), (0.06, 1)):
        for i in range(8):
            a = 6.283 * i / 8
            m.add(cone((x + math.cos(a) * 0.1, math.sin(a) * 0.1, 0.9), (x + math.cos(a) * 0.17, math.sin(a) * 0.17, 1.02 + 0.03 * (i % 3)), 0.03, 6), "#ff9a2a", glow=0.95)
        m.add(lathe([(0.001, 0.945), (0.1, 0.955), (0.2, 1.01), (0.25, 1.08), (0.24, 1.085), (0.19, 1.03), (0.1, 0.985), (0.001, 0.98)], 24, (x, 0, 0)), INK)
        m.add(tube([(x, 0.24, 1.07), (x, 0.46, 1.14)], 0.017, 8), WOOD)
        for i in range(7):
            a = 0.9 * i + k
            m.add(sphere((x + math.cos(a) * 0.09, math.sin(a) * 0.09, 1.025 + 0.012 * (i % 2)), (0.045, 0.035, 0.025), 6, 8), ("#ff9a6a", "#8ad05a", "#ffd84a")[i % 3])
    pot(m, (0.58, -0.02, 0.905), 0.2, 0.34, "#c8d0d8", "#d8a05a")
    m.add(sphere((0.56, 0.02, 1.235), (0.08, 0.06, 0.035), 7, 10), "#ff8a7a")
    m.add(tube([(0.38, -0.02, 1.13), (0.34, -0.02, 1.13), (0.34, -0.02, 1.08), (0.38, -0.02, 1.08)], 0.012, 6), INK)
    # the hood
    m.add(from_quads([(-0.88, -0.36, 1.86), (0.88, -0.36, 1.86), (0.88, 0.36, 1.86), (-0.88, 0.36, 1.86)],
                     [(-0.4, -0.36, 2.22), (0.4, -0.36, 2.22), (0.4, 0.06, 2.22), (-0.4, 0.06, 2.22)]), "#b4bec8")
    box(m, (0, 0, 1.83), (0.89, 0.37, 0.045), STEEL, 0.012)
    box(m, (0, -0.16, 2.5), (0.2, 0.17, 0.3), STEEL2, 0.015)
    box(m, (0, 0.05, 1.782), (0.5, 0.1, 0.006), "#fff4d0", 0.004, None, 0.9)
    return prop(m, "rooms")


def from_quads(lo, hi):
    """A frustum between two rectangles (counter-clockwise seen from above)."""
    lo, hi = [V(*p) for p in lo], [V(*p) for p in hi]
    Q = [(lo[i], lo[(i + 1) % 4], hi[(i + 1) % 4], hi[i]) for i in range(4)] + [tuple(hi), tuple(lo[::-1])]
    P, T, N = [], [], []
    for a, b, c, d in Q:
        n, k = np.cross(b - a, c - a), len(P)
        n = n / (np.linalg.norm(n) + 1e-12)
        P += [a, b, c, d]
        N += [n] * 4
        T += [(k, k + 1, k + 2), (k, k + 2, k + 3)]
    return np.array(P), np.array(T, dtype=np.int32), np.array(N)


def tuna():
    """The prep table: a whole tuna, not consulted, and a knife made for whales."""
    m = Model("RTuna")
    box(m, (0, 0, 0.87), (0.95, 0.36, 0.025), "#c8d2da", 0.012)
    box(m, (0, 0, 0.3), (0.9, 0.32, 0.015), "#aab4be", 0.008)
    for x in (-0.88, 0.88):
        for y in (-0.3, 0.3):
            m.add(tube([(x, y, 0.0), (x, y, 0.86)], 0.024, 9), STEEL2)
    box(m, (-0.12, 0, 0.915), (0.7, 0.26, 0.022), "#e0b878", 0.012)
    fish(m, (-0.1, 0.0, 1.06), 1.15, "#3a5a88", R=rot(0, 0, 0))
    R = rot(0, 0, 8)
    m.add(tube([(0.0, 0.02, 1.42), (0.0, 0.02, 1.62)], [0.026, 0.03], 9), INK)
    box(m, (0.0, 0.02, 1.27), (0.055, 0.006, 0.16), "#eef4f8", 0.004)
    for i in range(4):
        x = 0.74 + 0.0 * i
        m.add(tube([(x, -0.2 + 0.13 * i, 0.93), (x + 0.12, -0.2 + 0.13 * i, 0.93)], 0.045, 14), "#1e3a2c")
        m.add(tube([(x + 0.119, -0.2 + 0.13 * i, 0.93), (x + 0.124, -0.2 + 0.13 * i, 0.93)], 0.038, 14), "#ffffff")
        m.add(sphere((x + 0.124, -0.2 + 0.13 * i, 0.93), (0.005, 0.014, 0.014), 5, 8), "#ff8a5a")
    pot(m, (-0.6, 0.05, 0.315), 0.17, 0.2, "#e8eef0", "#ff9a7a")
    pot(m, (-0.18, 0.02, 0.315), 0.14, 0.16, "#3a9ae0", "#f4f0e8")
    box(m, (0.45, 0, 0.42), (0.26, 0.24, 0.105), "#ffffff", 0.03)
    box(m, (0.45, 0, 0.53), (0.275, 0.255, 0.02), "#58a8d8", 0.012)
    return prop(m, "rooms")


def rice():
    """The rice cooker for two hundred, and the sack."""
    m = Model("RRice")
    m.add(lathe([(0.001, 0.0), (0.25, 0.0), (0.28, 0.03), (0.29, 0.42), (0.27, 0.47), (0.001, 0.47)], 26, (-0.32, 0, 0)), "#f0f2f4")
    m.add(lathe([(0.29, 0.44), (0.3, 0.45), (0.3, 0.49), (0.26, 0.56), (0.12, 0.61), (0.001, 0.615)], 26, (-0.32, 0, 0)), RED)
    m.add(tube(spline([(-0.42, 0, 0.6), (-0.4, 0, 0.67), (-0.24, 0, 0.67), (-0.22, 0, 0.6)], 5), 0.016, 8), INK)
    box(m, (-0.32, 0.285, 0.2), (0.08, 0.015, 0.07), INK, 0.012)
    m.add(sphere((-0.32, 0.302, 0.225), (0.016, 0.006, 0.016), 6, 9), "#ffb02a", glow=0.9)
    b = Body()
    b.box((0.34, 0, 0.3), (0.2, 0.13, 0.26), 0.11, 0.05)
    b.box((0.34, 0, 0.62), (0.13, 0.05, 0.05), 0.04, 0.09)
    m.body(b, lambda P, N, t: mix(full("#efe6cc", P), RED, (np.abs(P[:, 2] - 0.32) < 0.09) * (N[:, 1] > 0.5) * 1.0), 0.022, 1400, 1.0)
    m.add(tube([(0.24, 0, 0.6), (0.44, 0, 0.6)], 0.018, 7), RED)
    return prop(m, "rooms")


def tatami():
    """A low table for four with cushions, tea and what's left of the menu."""
    m = Model("RTatami")
    box(m, (0, 0, 0.33), (0.7, 0.42, 0.03), "#5a3420", 0.018)
    for x in (-0.58, 0.58):
        for y in (-0.31, 0.31):
            box(m, (x, y, 0.15), (0.04, 0.04, 0.15), "#46281a", 0.012)
    for x, y, c in ((-0.36, 0.74, RED), (0.36, 0.74, "#2f5a8a"), (-0.36, -0.74, "#2f5a8a"), (0.36, -0.74, RED)):
        b = Body()
        b.box((x, y, 0.055), (0.25, 0.25, 0.045), 0.045, 0.02)
        m.body(b, c, 0.026, 500, 1.0)
        m.add(sphere((x, y, 0.098), (0.022, 0.022, 0.01), 5, 8), "#f0d070")
    m.add(lathe([(0.001, 0.36), (0.06, 0.36), (0.092, 0.41), (0.085, 0.46), (0.045, 0.485), (0.001, 0.487)], 20), "#3a4a52")
    m.add(sphere((0, 0, 0.5), 0.018, 6, 9), "#3a4a52")
    m.add(tube(spline([(0.08, 0, 0.41), (0.13, 0, 0.43), (0.15, 0, 0.475)], 4), [0.02] * 5 + [0.013] * 4, 8), "#3a4a52")
    m.add(tube(spline([(-0.06, 0, 0.47), (-0.05, 0, 0.56), (0.05, 0, 0.56), (0.06, 0, 0.47)], 6), 0.009, 7), BRASS)
    for x, y in ((-0.42, 0.22), (0.4, 0.24), (-0.4, -0.24), (0.43, -0.2)):
        pot(m, (x, y, 0.36), 0.036, 0.06, "#e8f0e8", "#8ab85a")
        box(m, (x + 0.16, y, 0.368), (0.1, 0.07, 0.008), "#2a2a30", 0.006)
        m.add(sphere((x + 0.13, y, 0.39), (0.035, 0.022, 0.016), 6, 9), "#ffffff")
        m.add(sphere((x + 0.13, y, 0.405), (0.039, 0.024, 0.01), 6, 9), "#ff8a5a")
    return prop(m, "rooms")


def cat():
    """The lucky cat: 80 cm of confidence."""
    m = Model("RCat")
    box(m, (0, 0, 0.05), (0.26, 0.22, 0.05), RED, 0.03)
    b = Body()
    b.ell((0, 0, 0.33), (0.21, 0.18, 0.24), 0.05)
    b.ell((0, 0.02, 0.66), (0.225, 0.19, 0.18), 0.03)
    for s in (1, -1):
        b.chain([(s * 0.13, 0.0, 0.78), (s * 0.165, 0.0, 0.885)], [0.07, 0.018], 0.03)
        b.ell((s * 0.13, 0.15, 0.14), (0.08, 0.1, 0.05), 0.03)
    b.chain([(0.17, 0.04, 0.45), (0.27, 0.08, 0.6), (0.27, 0.1, 0.84)], [0.06, 0.055, 0.065], 0.03)
    b.chain([(-0.16, 0.08, 0.42), (-0.13, 0.18, 0.34)], [0.06, 0.06], 0.03)
    m.body(b, lambda P, N, t: mix(mix(full("#fffaf0", P), "#ffb8a8", sstep(1, 0.4, ((np.abs(P[:, 0]) - 0.15) / 0.05) ** 2 + ((P[:, 2] - 0.61) / 0.032) ** 2) * (P[:, 1] > 0.1)),
                                  "#ff9a3a", (P[:, 0] < -0.06) * (P[:, 2] > 0.76) * 1.0), 0.016, 4200, 1.0)
    for s in (1, -1):
        m.add(tube([(s * (0.055 + 0.045 * t), 0.2 - 0.012 * t, 0.675 + 0.026 * math.sin(t * 3.1416)) for t in np.linspace(0, 1, 7)], 0.009, 6), "#2a2028")
        m.add(tube(spline([(0, 0.212, 0.62), (s * 0.025, 0.212, 0.598), (s * 0.055, 0.205, 0.612)], 4), 0.007, 6), "#2a2028")
    m.add(sphere((0, 0.213, 0.635), (0.02, 0.012, 0.014), 6, 9), "#ff7a8a")
    m.add(tube([(math.cos(a) * 0.165, 0.01 + math.sin(a) * 0.155, 0.505) for a in np.linspace(0, 6.283, 25)], 0.018, 8), RED)
    m.add(sphere((0, 0.18, 0.478), 0.034, 8, 11), "#ffd040")
    m.add(rbox((0.0, 0.205, 0.3), (0.075, 0.02, 0.11), 0.03, rot(-8, 0, 0)), "#ffd040")
    m.add(rbox((0.0, 0.228, 0.3), (0.012, 0.006, 0.07), 0.004, rot(-8, 0, 0)), "#a8701a")
    return prop(m, "rooms")


def shoji():
    """A paper wall with a landscape, 1.8 x 2.1 m, thin."""
    m = Model("RShoji")
    box(m, (0, 0, 1.05), (0.88, 0.012, 1.02), "#fbf4e2", 0.005, None, 0.18)
    for x in (-0.89, 0, 0.89):
        box(m, (x, 0, 1.05), (0.025, 0.025, 1.05), "#4a2c1c", 0.006)
    for z in (0.025, 0.55, 1.07, 1.59, 2.075):
        box(m, (0, 0, z), (0.9, 0.022, 0.018 if 0.1 < z < 2 else 0.026), "#4a2c1c", 0.006)
    m.add(sphere((0.45, 0.013, 1.62), (0.2, 0.004, 0.2), 8, 26), "#e8504a")
    for x, h, w in ((-0.5, 0.52, 0.36), (0.1, 0.36, 0.3)):
        m.add(from_quads([(x - w, 0.0, 0.62), (x + w, 0.0, 0.62), (x + w, 0.017, 0.62), (x - w, 0.017, 0.62)], [(x - 0.05, 0.0, 0.62 + h), (x + 0.05, 0.0, 0.62 + h), (x + 0.05, 0.017, 0.62 + h), (x - 0.05, 0.017, 0.62 + h)]), "#7a9ab8")
    return prop(m, "rooms")


# ================================================================== 7: Dr. Kraken's lab
def pod(name="RPod", water="#2fd87a", light="#b8ffcc", C="#8a4ac8", dark="#5a2a90", dots="#e0b0ff", eyes=((0.08, 1.42, 1.0), (-0.08, 1.42, 1.35))):
    """A specimen tube. The specimen would like a word."""
    m = Model(name)
    m.add(lathe([(0.001, 0.0), (0.46, 0.0), (0.48, 0.03), (0.46, 0.2), (0.4, 0.3), (0.001, 0.3)], 30), "#4a5460")
    m.add(lathe([(0.001, 2.0), (0.4, 2.0), (0.46, 2.1), (0.46, 2.24), (0.3, 2.36), (0.001, 2.38)], 30), "#4a5460")
    m.add(lathe([(0.36, 0.29), (0.365, 0.6), (0.365, 1.7), (0.36, 2.02)], 30), lambda P, N: mix(full(water, P), light, sstep(0.3, 2.1, P[:, 2]) * 0.7), glow=0.62)
    for i in range(4):
        a = 0.785 + 1.5708 * i
        m.add(tube([(math.cos(a) * 0.4, math.sin(a) * 0.4, 0.26), (math.cos(a) * 0.4, math.sin(a) * 0.4, 2.05)], 0.026, 9), STEEL2)
    # pressed against the glass
    b = Body()
    b.ell((0, 0.32, 1.36), (0.2, 0.09, 0.25), 0.03)
    for i, (x, z, e) in enumerate(((-0.14, 0.78, -0.24), (-0.05, 0.68, -0.09), (0.05, 0.72, 0.1), (0.14, 0.8, 0.25))):
        b.chain([(x * 0.7, 0.33, 1.2), (x * 1.3, 0.35, 0.98), (x, 0.36, z), (e, 0.3, z - 0.1 + 0.05 * (i % 2))], [0.06, 0.05, 0.036, 0.02], 0.04)
    m.body(b, C, 0.018, 3200, 1.0)
    for x, z, k in eyes:
        m.add(sphere((x, 0.4, z), (0.062 * k, 0.026, 0.062 * k), 9, 14), "#ffffff")
        m.add(sphere((x + 0.01, 0.424, z - 0.005), (0.022 * k ** 0.5, 0.008, 0.022 * k ** 0.5), 6, 9), "#14141c")
    m.add(tube([(0.06 * math.cos(a), 0.41, 1.26 + 0.035 * math.sin(a)) for a in np.linspace(0, 6.283, 15)], 0.013, 6), dark)
    for x, z in ((-0.13, 0.92), (0.12, 0.94), (-0.1, 0.8), (0.1, 0.83)):
        m.add(sphere((x, 0.395, z), (0.024, 0.01, 0.024), 6, 10), dots)
    box(m, (0, 0.44, 0.14), (0.16, 0.02, 0.05), "#ffd23a", 0.01)
    for i in range(3):
        m.add(sphere((-0.09 + 0.09 * i, 0.462, 0.14), 0.018, 6, 9), (RED, "#58d070", "#3a9ae0")[i], glow=0.8)
    m.add(tube(spline([(0.0, -0.1, 2.36), (0.0, -0.18, 2.6), (0.0, -0.4, 2.66), (0.0, -0.46, 2.66)], 6), 0.05, 10), INK)
    return prop(m, "rooms")


def podb(): return pod("RPodB", "#ff9a3a", "#ffe0a8", "#2f8ac8", "#1a4a78", "#a8e0ff", ((0.0, 1.43, 2.0),))


def optable():
    """The operating table: half trout, half goldfish, wholly unconvinced."""
    m = Model("ROpTable")
    m.add(lathe([(0.001, 0.0), (0.3, 0.0), (0.32, 0.03), (0.1, 0.1), (0.08, 0.72), (0.001, 0.72)], 24), STEEL2)
    box(m, (0, 0, 0.8), (0.95, 0.34, 0.05), "#8a96a2", 0.03)
    box(m, (0, 0, 0.865), (0.9, 0.3, 0.02), "#5a8a78", 0.012)
    C = V(0, 0, 1.03)
    b = Body()
    b.chain([(0.36, 0, 0), (0.12, 0, 0.0), (-0.18, 0, 0), (-0.38, 0, 0)], [0.1, 0.165, 0.11, 0.035], 0.12)
    P, T, N = b.mesh(0.03, 1400, 1.0, 2)
    L = 1.2
    m.add(xf((P, T, N), tuple(C), None, L), lambda p, n: mix(full("#6a9a5a", p), "#ff9a2a", (p[:, 0] > 0.02) * 1.0))
    for z in (0.14, -0.13):
        m.add(cone((-0.43, 0, 1.03), (-0.65, 0, 1.03 + z * L), 0.06, 7), "#6a9a5a")
    m.add(cone((0.12, 0, 1.19), (-0.06, 0, 1.36), 0.075, 7), "#ff9a2a")
    for a in np.linspace(-1.0, 1.0, 6):
        y, z = math.sin(a) * 0.195, math.cos(a) * 0.19
        m.add(tube([(-0.035, y, 1.035 + z), (0.075, y, 1.035 + z)], 0.009, 6), INK)
    for s in (1, -1):
        m.add(sphere((0.36, s * 0.1, 1.1), 0.062, 9, 12), "#ffffff")
        m.add(sphere((0.385, s * 0.142 + 0.01, 1.105 + 0.02 * s), 0.026, 6, 9), "#14141c")
    m.add(tube(spline([(0.52, 0.08, 0.97), (0.55, 0.0, 1.0), (0.52, -0.08, 0.97)], 4), 0.012, 6), "#a83a48")
    for x in (-0.22, 0.24):
        A = np.linspace(-0.2, math.pi + 0.2, 13)
        m.add(tube([(x, math.cos(a) * 0.235, 0.92 + math.sin(a) * 0.32) for a in A], 0.02, 6, 2.2, (1, 0, 0)), "#7a4a2a")
    # the lamp on its arm
    m.add(tube(spline([(-0.7, -0.3, 0.8), (-0.72, -0.36, 1.6), (-0.5, -0.3, 2.06), (-0.12, -0.05, 2.1)], 8), 0.022, 9), STEEL2)
    m.add(lathe([(0.001, 2.13), (0.1, 2.12), (0.25, 2.03), (0.26, 2.0), (0.001, 2.01)], 24), "#dfe6ea")
    m.add(sphere((0, 0, 2.0), (0.21, 0.21, 0.018), 6, 20), "#fffbe0", glow=0.95)
    return prop(m, "rooms")


def console():
    """The computer that runs it all. One button is for guests."""
    m = Model("RConsole")
    box(m, (0, -0.1, 0.42), (0.95, 0.26, 0.42), "#5a6672", 0.03)
    box(m, (0, 0.14, 0.86), (0.95, 0.2, 0.03), "#77848f", 0.02, rot(-16, 0, 0))
    box(m, (0, -0.26, 1.35), (0.95, 0.1, 0.52), "#4a5560", 0.03)
    for x, w in ((-0.48, 0.36), (0.44, 0.24)):
        box(m, (x, -0.155, 1.45), (w + 0.03, 0.012, 0.29), INK, 0.02)
        box(m, (x, -0.14, 1.45), (w, 0.004, 0.26), "#1a5a48", 0.003, None, 0.55)
    X = np.linspace(-0.8, -0.16, 26)
    m.add(tube([(x, -0.134, 1.45 + 0.14 * math.sin(x * 22) * math.exp(-((x + 0.48) * 3.4) ** 2) + 0.012 * math.sin(x * 60)) for x in X], 0.009, 6), "#7affb0", glow=0.95)
    for i in range(4):
        box(m, (0.27 + 0.11 * i, -0.134, 1.3 + 0.05 * (i % 3)), (0.034, 0.004, 0.08 + 0.05 * (i % 3)), ("#ffb02a", "#ff5a6a", "#4ad8ff", "#b07aff")[i], 0.003, None, 0.9)
    for i in range(14):
        x, y = -0.82 + 0.11 * (i % 7), 0.2 - 0.11 * (i // 7)
        box(m, (x, y, 0.9 + (0.2 - y) * 0.28), (0.034, 0.03, 0.014), ("#ff5a6a", "#ffd040", "#4ad8ff", "#7ae07a", "#f0f0f0")[(i * 3) % 5], 0.008, rot(-16, 0, 0), 0.4)
    m.add(lathe([(0.001, 0.885), (0.13, 0.885), (0.135, 0.9), (0.12, 0.93), (0.001, 0.93)], 22, (0.35, 0.14, 0)), "#ffd23a")
    m.add(lathe([(0.001, 0.92), (0.092, 0.92), (0.092, 0.96), (0.06, 0.995), (0.001, 1.002)], 22, (0.35, 0.14, 0)), "#ff2f3a", glow=0.35)
    box(m, (0.72, 0.13, 0.905), (0.05, 0.09, 0.02), INK, 0.01)
    m.add(tube([(0.72, 0.13, 0.91), (0.72, 0.03, 1.12)], 0.017, 8), STEEL)
    m.add(sphere((0.72, 0.03, 1.13), 0.042, 8, 11), RED)
    for x in (-0.6, 0.0, 0.6):
        box(m, (x, 0.165, 0.42), (0.24, 0.008, 0.28), "#4a5560", 0.006)
    return prop(m, "rooms")


def coil():
    """It hums in B flat."""
    m = Model("RCoil")
    m.add(lathe([(0.001, 0.0), (0.4, 0.0), (0.42, 0.03), (0.38, 0.22), (0.2, 0.3), (0.001, 0.3)], 28), "#4a5460")
    m.add(lathe([(0.13, 0.28), (0.13, 1.55), (0.001, 1.56)], 22), lambda P, N: mix(full("#c8742a", P), "#7a3a12", (np.sin(P[:, 2] * 150) > 0.1) * 0.8))
    for z, r in ((0.42, 0.2), (0.62, 0.185), (0.82, 0.17)):
        m.add(tube([(math.cos(a) * r, math.sin(a) * r, z) for a in np.linspace(0, 6.283, 23)], 0.02, 8), BRASS)
    m.add(tube([(math.cos(a) * 0.3, math.sin(a) * 0.3, 1.66) for a in np.linspace(0, 6.283, 29)], 0.11, 13), "#c8d0d8")
    m.add(sphere((0, 0, 1.7), (0.23, 0.23, 0.1), 8, 18), "#aab4be")
    r = np.random.RandomState(4)
    for i in range(5):
        a = 1.257 * i + 0.3
        p, d = V(math.cos(a) * 0.4, math.sin(a) * 0.4, 1.68), V(math.cos(a), math.sin(a), 0.35)
        pts = [tuple(p)]
        for k in range(4):
            p = p + d * 0.11 + r.uniform(-0.075, 0.075, 3)
            pts.append(tuple(p))
        m.add(tube(pts, [0.016, 0.014, 0.012, 0.009, 0.002], 5), "#c8b0ff", glow=1.0)
    return prop(m, "rooms")


# ================================================================== 8: BigFin Fish Farm
def jars():
    """The hatchery: five jars of eggs with water bubbling through, a trough below. 2.4 m wide."""
    m = Model("RJars")
    box(m, (0, -0.1, 0.36), (1.18, 0.24, 0.1), "#3a7ab0", 0.03)
    box(m, (0, -0.1, 0.452), (1.12, 0.19, 0.01), "#8fdcf4", 0.005, None, 0.25)
    for x in (-1.1, 0, 1.1):
        for y in (-0.28, 0.08):
            m.add(tube([(x, y, 0), (x, y, 0.3)], 0.026, 8), STEEL2)
    for x in (-1.14, 1.14):
        m.add(tube([(x, -0.26, 0.3), (x, -0.26, 1.72)], 0.024, 8), STEEL2)
    box(m, (0, -0.12, 0.76), (1.18, 0.16, 0.02), WOOD, 0.012)
    m.add(tube([(-1.2, -0.26, 1.7), (1.2, -0.26, 1.7)], 0.045, 11), "#3a7ab0")
    r = np.random.RandomState(8)
    for i in range(5):
        x = -0.92 + 0.46 * i
        E = ("#ff9a3a", "#ffb85a", "#ff7a4a", "#ffc87a", "#ff8a3a")[i]
        m.add(lathe([(0.001, 0.79), (0.06, 0.8), (0.13, 0.94), (0.15, 1.1), (0.15, 1.36), (0.135, 1.36), (0.001, 1.355)], 22, (x, -0.1, 0)), lambda P, N, E=E: mix(mix(full("#a8e4f4", P), E, sstep(1.2, 1.12, P[:, 2])), "#ffffff", (P[:, 2] > 1.34) * 0.4), glow=0.22)
        for k in range(9):
            a, z = r.uniform(0.35, 2.8), r.uniform(0.95, 1.14)
            m.add(sphere((x + math.cos(a) * 0.142, -0.1 + math.sin(a) * 0.142, z), 0.02, 5, 7), "#ffe0a8")
        for z in (0.79, 1.36):
            m.add(tube([(x + math.cos(a) * 0.152, -0.1 + math.sin(a) * 0.152, z) for a in np.linspace(0, 6.283, 19)], 0.014, 6), "#e8eef2")
        m.add(tube(spline([(x, -0.26, 1.68), (x, -0.2, 1.62), (x, -0.11, 1.56), (x, -0.1, 1.3)], 5), 0.016, 7), INK)
        m.add(xf(lathe([(0.001, 0), (0.03, 0), (0.03, 0.02), (0.001, 0.02)], 12), (x, -0.22, 1.7), rot(-90, 0, 0)), RED)
    return prop(m, "rooms")


def frytub():
    """A round tub full of youngsters who have just heard the word 'food'. 1.5 m across."""
    m = Model("RFryTub")
    m.add(lathe([(0.001, 0.0), (0.66, 0.0), (0.72, 0.05), (0.73, 0.58), (0.77, 0.62), (0.77, 0.68), (0.69, 0.68), (0.68, 0.58), (0.001, 0.57)], 36), lambda P, N: mix(full("#58b07a", P), "#8fdcf4", (np.hypot(P[:, 0], P[:, 1]) < 0.685) * (N[:, 2] > 0.5) * (P[:, 2] > 0.3) * 1.0))
    r = np.random.RandomState(6)
    for i in range(11):
        a = 6.283 * i / 8 if i < 8 else 2.1 * i
        d = 0.46 if i < 8 else 0.17
        fish(m, (math.cos(a) * d, math.sin(a) * d, 0.6), 0.34, ("#ff9a3a", "#ffc84a", "#ff7a5a")[i % 3], "#fff0d0", rot(0, 0, r.uniform(0, 360)) @ rot(0, -78, 0), 1.25, True, 240)
    return prop(m, "rooms")


def sacks():
    """A pallet of fish feed, one sack has given up."""
    m = Model("RSacks")
    for y in (-0.38, 0, 0.38):
        box(m, (0, y, 0.04), (0.6, 0.045, 0.04), WOOD2, 0.008)
    for i in range(5):
        box(m, (-0.52 + 0.26 * i, 0, 0.095), (0.1, 0.44, 0.012), WOOD, 0.006)
    cols = ("#e8d8b0", "#d8c89a", "#efe2c0")
    k = 0
    for z, L in ((0.2, ((-0.3, -0.2, 0), (0.3, -0.2, 0), (-0.3, 0.22, 0), (0.3, 0.22, 0))), (0.4, ((-0.3, 0.0, 90), (0.3, 0.02, 90))), (0.6, ((0.02, 0.0, 6),))):
        for x, y, a in L:
            b = Body()
            b.box((0, 0, 0), (0.27, 0.185, 0.085), 0.08, 0.02)
            P, T, N = b.mesh(0.035, 420, 1.0, 2)
            R = rot(0, 0, a)
            m.add(xf((P, T, N), (x, y, z), R), lambda p, n, k=k, x=x, y=y: mix(full(cols[k % 3], p), "#3a8ab8", sstep(0.13, 0.11, np.hypot(p[:, 0] - x, p[:, 1] - y)) * (n[:, 2] > 0.6)))
            k += 1
    r = np.random.RandomState(3)
    for i in range(16):
        a, d = r.uniform(0, 1.6), r.uniform(0.0, 0.26)
        m.add(sphere((0.6 + math.cos(a) * d, 0.42 + math.sin(a) * d * 0.7, 0.018 + 0.05 * max(0, 1 - d * 6)), 0.026, 5, 7), "#b0703a")
    m.add(xf(lathe([(0.001, 0), (0.09, 0.0), (0.12, 0.2), (0.11, 0.2), (0.085, 0.02), (0.001, 0.02)], 16), (0.78, -0.2, 0.0)), "#3a9ae0")
    return prop(m, "rooms")


def boots():
    """Rubber boots in every size and a pair of waders on the hook. 1.8 m, back at y = 0."""
    m = Model("RBoots")
    box(m, (0, 0.02, 1.75), (0.9, 0.02, 0.06), WOOD, 0.012)
    for i in range(5):
        m.add(tube([(-0.72 + 0.36 * i, 0.03, 1.75), (-0.72 + 0.36 * i, 0.11, 1.74), (-0.72 + 0.36 * i, 0.12, 1.79)], 0.013, 7), INK)
    for i, (c, s) in enumerate((("#3a7a4a", 1.0), ("#ffc02a", 0.82), ("#3a7a4a", 1.05), ("#e8606c", 0.6))):
        for q in (0, 1):
            x = -0.68 + 0.4 * i + q * 0.15 * s
            b = Body()
            b.chain([(0, 0, 0.36), (0, 0, 0.1)], [0.062, 0.058], 0.02)
            b.chain([(0, 0.0, 0.06), (0, 0.13, 0.05)], [0.055, 0.052], 0.05)
            P, T, N = b.mesh(0.022, 600, 1.0, 2)
            m.add(xf((P, T, N), (x, 0.17, 0.0), rot(0, 0, 6 * (1 - 2 * q)), s), lambda p, n, c=c, s=s: mix(full(c, p), "#2a2a30", ((p[:, 2] < 0.03 * s) | ((p[:, 2] > 0.4 * s) * (n[:, 2] > 0.4))) * 1.0))
    b = Body()
    b.box((0.36, 0.1, 1.36), (0.17, 0.05, 0.2), 0.05, 0.03)
    for s in (1, -1):
        b.chain([(0.36 + s * 0.09, 0.1, 1.2), (0.36 + s * 0.1, 0.1, 0.7)], [0.075, 0.07], 0.04)
        b.chain([(0.36 + s * 0.1, 0.1, 0.64), (0.36 + s * 0.12, 0.22, 0.6)], [0.07, 0.055], 0.03)
    m.body(b, lambda P, N, t: mix(full("#5a7a4a", P), "#3a4a34", (P[:, 2] < 0.72) * 1.0), 0.022, 1900, 1.0)
    for s in (1, -1):
        m.add(tube([(0.36 + s * 0.12, 0.1, 1.54), (0.36, 0.08, 1.77)], 0.014, 6), RED)
    b = Body()
    b.box((-0.36, 0.09, 1.4), (0.19, 0.045, 0.28), 0.05, 0.03)
    for s in (1, -1):
        b.chain([(-0.36 + s * 0.17, 0.09, 1.6), (-0.36 + s * 0.23, 0.1, 1.2)], [0.06, 0.055], 0.04)
    m.body(b, lambda P, N, t: mix(full("#ffcf3a", P), "#e8a81a", (np.abs(P[:, 0] + 0.36) < 0.014) * (N[:, 1] > 0.3) * 1.0), 0.022, 1500, 1.0)
    return prop(m, "rooms")


def trophy():
    """First prize, 'Fish, Large', 1998. It sings if you press the button. Back at y = 0."""
    m = Model("RTrophy")
    m.add(xf(lathe([(0.001, 0.0), (0.98, 0.0), (1.0, 0.02), (0.96, 0.06), (0.001, 0.06)], 34), (0, 0, 0), rot(-90, 0, 0), (0.52, 0.3, 1.0)), WOOD2)
    fish(m, (0, 0.13, 0.02), 0.8, "#e8a83a", "#fff0c0", None, 1.2)
    box(m, (0, 0.075, -0.2), (0.12, 0.012, 0.035), BRASS, 0.008)
    m.add(sphere((0.28, 0.07, -0.17), 0.022, 6, 9), RED)
    return prop(m, "rooms")


# ================================================================== 9: Oceanarium
def pumps():
    """Two pumps, a manifold, a gauge in the red and wheels nobody may turn. 2.6 m wide."""
    m = Model("RPumps")
    box(m, (0, 0, 0.06), (1.3, 0.4, 0.06), "#6a747e", 0.02)
    for i, x in enumerate((-0.66, 0.5)):
        c = ("#2f8fd0", "#e8743a")[i]
        m.add(tube([(x - 0.34, 0.05, 0.42), (x + 0.16, 0.05, 0.42)], 0.2, 22), c)
        for k in range(5):
            m.add(tube([(x - 0.28 + 0.1 * k, 0.05, 0.42), (x - 0.25 + 0.1 * k, 0.05, 0.42)], 0.216, 22), c)
        m.add(xf(lathe([(0.001, 0.0), (0.24, 0.0), (0.27, 0.05), (0.27, 0.16), (0.24, 0.21), (0.001, 0.21)], 26), (x + 0.18, 0.05, 0.42), rot(0, 90, 0)), "#4a5560")
        box(m, (x, 0.05, 0.16), (0.4, 0.17, 0.06), "#4a5560", 0.02)
        m.add(tube(spline([(x + 0.28, 0.05, 0.62), (x + 0.28, 0.02, 0.95), (x + 0.28, -0.2, 1.2), (x + 0.28, -0.24, 1.5)], 7), 0.085, 14), "#d8e0e6")
        m.add(tube([(x + 0.28, 0.04, 0.78), (x + 0.28, 0.035, 0.84)], 0.12, 18), STEEL2)
        wheel(m, (x + 0.28, -0.04, 1.42), 0.14, RED)
        m.add(tube([(x + 0.28, -0.2, 1.42), (x + 0.28, -0.04, 1.42)], 0.024, 8), STEEL2)
    m.add(tube([(-1.3, -0.24, 1.62), (1.3, -0.24, 1.62)], 0.13, 18), "#d8e0e6")
    for x in (-1.1, -0.1, 1.05):
        m.add(tube([(x, -0.24, 1.62), (x + 0.06, -0.24, 1.62)], 0.165, 18), STEEL2)
    m.add(xf(lathe([(0.001, 0), (0.15, 0), (0.16, 0.02), (0.15, 0.06), (0.135, 0.065), (0.001, 0.062)], 26), (0.16, -0.08, 1.72), rot(-90, 0, 0)), lambda P, N: mix(full("#ffffff", P), INK, (np.hypot(P[:, 0] - 0.16, P[:, 2] - 1.72) > 0.137) * 1.0))
    m.add(tube([(0.16, -0.01, 1.72), (0.235, -0.01, 1.78)], [0.014, 0.004], 6), RED)
    m.add(tube([(0.16 + 0.105 * math.cos(a), -0.013, 1.72 + 0.105 * math.sin(a)) for a in np.linspace(-0.4, 0.9, 8)], 0.009, 5), "#ff5a4a")
    m.add(tube([(0.16, -0.2, 1.68), (0.16, -0.1, 1.7)], 0.02, 7), STEEL2)
    return prop(m, "rooms")


def quarantine():
    """The sick bay: a tub, and in it a fish with a thermometer and an ice bag. 1.7 m across."""
    m = Model("RSickTub")
    m.add(lathe([(0.001, 0.0), (0.78, 0.0), (0.84, 0.05), (0.85, 0.66), (0.89, 0.7), (0.89, 0.76), (0.8, 0.76), (0.79, 0.66), (0.001, 0.65)], 40), lambda P, N: mix(full("#2f8fd0", P), "#8fdcf4", (np.hypot(P[:, 0], P[:, 1]) < 0.795) * (N[:, 2] > 0.5) * (P[:, 2] > 0.3) * 1.0))
    m.add(lathe([(0.852, 0.3), (0.862, 0.31), (0.862, 0.42), (0.852, 0.43)], 40), "#ffffff")
    b = Body()
    b.ell((0, 0.05, 0.7), (0.4, 0.27, 0.27), 0.04)
    b.chain([(-0.36, 0.05, 0.72), (-0.55, 0.05, 0.86)], [0.09, 0.04], 0.07)
    m.body(b, lambda P, N, t: mix(mix(full("#ffb04a", P), "#a8d85a", sstep(0.35, 0.0, np.hypot(P[:, 0] - 0.22, P[:, 2] - 0.75)) * 0.75), "#fff0c8", sstep(0.68, 0.6, P[:, 2])), 0.026, 2600, 1.0)
    m.add(cone((-0.52, 0.05, 0.83), (-0.68, 0.05, 1.12), 0.09, 8), "#ff8a2a")
    m.add(cone((-0.52, 0.05, 0.83), (-0.78, 0.05, 0.84), 0.08, 8), "#ff8a2a")
    for s in (1, -1):
        m.add(sphere((0.26, 0.05 + s * 0.17, 0.86), 0.078, 10, 13), "#ffffff")
        m.add(sphere((0.31, 0.05 + s * 0.215, 0.845), 0.028, 7, 9), "#14141c")
        m.add(sphere((0.265, 0.05 + s * 0.174, 0.888), (0.082, 0.082, 0.058), 8, 12), "#e09a3a")
    m.add(tube([(0.38, 0.1, 0.74), (0.66, 0.2, 0.86)], 0.014, 8), "#ffffff")
    m.add(sphere((0.665, 0.202, 0.862), 0.026, 7, 9), RED)
    b = Body()
    b.ell((0.05, 0.05, 1.02), (0.16, 0.14, 0.09), 0.02)
    b.ell((0.05, 0.05, 1.12), (0.05, 0.05, 0.045), 0.03)
    m.body(b, "#6ac0f0", 0.022, 700, 1.0)
    box(m, (-0.14, 0.3, 0.78), (0.075, 0.012, 0.028), "#ffd8b0", 0.01, rot(-28, 0, 40))
    box(m, (-0.14, 0.302, 0.78), (0.075, 0.012, 0.028), "#ffd8b0", 0.01, rot(-28, 0, 40) @ rot(0, 90, 0))
    return prop(m, "rooms")


def suits():
    """The diving rack: three suits, two bottles, one pair of fins too few. 2 m, back at y = -0.25."""
    m = Model("RSuits")
    for x in (-1.0, 1.0):
        m.add(tube([(x, 0, 0), (x, 0, 1.85)], 0.026, 9), STEEL2)
        box(m, (x, 0, 0.02), (0.03, 0.26, 0.02), STEEL2, 0.01)
    m.add(tube([(-1.0, 0, 1.82), (1.0, 0, 1.82)], 0.022, 9), STEEL2)
    for x, c, d in ((-0.68, "#26303c", "#3ac0e0"), (-0.16, "#26303c", "#ffb02a"), (0.36, "#3a2a48", "#ff6a9a")):
        b = Body()
        b.box((x, 0, 1.36), (0.15, 0.05, 0.22), 0.05, 0.03)
        for s in (1, -1):
            b.chain([(x + s * 0.14, 0, 1.54), (x + s * 0.21, 0.02, 1.06)], [0.055, 0.042], 0.03)
            b.chain([(x + s * 0.08, 0, 1.18), (x + s * 0.09, 0, 0.5)], [0.07, 0.05], 0.03)
        m.body(b, lambda P, N, t, x=x, c=c, d=d: mix(full(c, P), d, ((np.abs(P[:, 0] - x) > 0.105) * (P[:, 2] > 1.15) * (np.abs(P[:, 0] - x) < 0.155)) * 1.0), 0.024, 1500, 1.0)
        m.add(tube(spline([(x - 0.12, 0, 1.6), (x, 0, 1.68), (x + 0.12, 0, 1.6)], 4), 0.012, 6), WOOD)
        m.add(tube([(x, 0, 1.68), (x, 0, 1.8), (x, 0.02, 1.84)], 0.009, 6), INK)
    for x, c in ((0.68, "#ffd040"), (0.88, "#3ac0e0")):
        m.add(lathe([(0.001, 0.0), (0.085, 0.0), (0.095, 0.02), (0.095, 0.54), (0.06, 0.64), (0.03, 0.66), (0.03, 0.72), (0.001, 0.72)], 20, (x, 0.05, 0)), c)
        m.add(lathe([(0.096, 0.3), (0.101, 0.305), (0.101, 0.36), (0.096, 0.365)], 20, (x, 0.05, 0)), INK)
        m.add(tube([(x - 0.05, 0.05, 0.7), (x + 0.05, 0.05, 0.7)], 0.016, 7), INK)
    for x, a in ((-0.75, 8), (-0.5, -6)):
        box(m, (x, 0.16, 0.012), (0.055, 0.1, 0.012), "#ff6a4a", 0.01, rot(0, 0, a))
        box(m, (x + 0.02 * (1 if a < 0 else -1), 0.36, 0.01), (0.1, 0.14, 0.008), "#ff6a4a", 0.006, rot(0, 0, a))
    return prop(m, "rooms")


# ================================================================== 10: the lighthouse
def stove():
    """A cast-iron stove with a kettle; it was lit in 1887 and nobody dared to put it out."""
    m = Model("RStove")
    for x in (-0.24, 0.24):
        for y in (-0.18, 0.18):
            m.add(cone((x, y, 0.2), (x * 1.18, y * 1.18, 0.0), 0.035, 7), INK)
    box(m, (0, 0, 0.5), (0.34, 0.27, 0.32), "#3a3e46", 0.05)
    box(m, (0, 0, 0.84), (0.38, 0.31, 0.025), "#2a2e36", 0.015)
    box(m, (0, 0.275, 0.5), (0.2, 0.014, 0.16), "#24282e", 0.02)
    for i in range(4):
        box(m, (-0.12 + 0.08 * i, 0.288, 0.5), (0.024, 0.005, 0.1), "#ff8a2a", 0.004, None, 0.95)
    m.add(sphere((0.17, 0.3, 0.5), 0.02, 6, 9), BRASS)
    m.add(tube([(0, -0.14, 0.86), (0, -0.14, 3.2)], 0.075, 16), "#2a2e36")
    m.add(tube([(0, -0.14, 1.9), (0, -0.14, 1.95)], 0.09, 16), "#3a3e46")
    m.add(lathe([(0.001, 0.866), (0.13, 0.866), (0.15, 0.9), (0.13, 1.0), (0.06, 1.05), (0.001, 1.055)], 22, (0.14, 0.06, 0)), "#4a8aa8")
    m.add(sphere((0.14, 0.06, 1.07), 0.021, 6, 9), INK)
    m.add(tube(spline([(0.26, 0.06, 0.92), (0.33, 0.06, 0.96), (0.35, 0.06, 1.04)], 4), [0.028] * 4 + [0.018] * 5, 8), "#4a8aa8")
    m.add(tube(spline([(0.04, 0.06, 1.02), (0.05, 0.06, 1.15), (0.23, 0.06, 1.15), (0.24, 0.06, 1.02)], 6), 0.012, 7), INK)
    pot(m, (-0.18, 0.04, 0.866), 0.1, 0.14, "#8a4a3a", "#7a9a4a")
    m.add(sphere((-0.2, 0.05, 0.99), (0.028, 0.028, 0.022), 6, 9), "#ffffff")
    m.add(sphere((-0.195, 0.07, 1.0), 0.011, 5, 7), "#14141c")
    return prop(m, "rooms")


def spiral():
    """The stairs to the lamp, 1.7 m across, 3.2 m up. Nobody has come down since."""
    m = Model("RSpiral")
    m.add(tube([(0, 0, 0), (0, 0, 3.25)], 0.07, 14), "#3a4a52")
    n = 15
    rail = []
    for i in range(n):
        a0 = math.radians(-60 + 26 * i)
        z = 0.2 + 0.205 * i
        R = rot(0, 0, math.degrees(a0))
        p = R @ V(0.45, 0, 0)
        m.add(rbox((p[0], p[1], z), (0.4, 0.17, 0.02), 0.01, R), "#7a5a3a" if i % 2 else "#86643f")
        q = R @ V(0.83, 0, 0)
        m.add(tube([(q[0], q[1], z), (q[0], q[1], z + 0.85)], 0.013, 6), "#3a4a52")
        rail.append((q[0], q[1], z + 0.87))
    m.add(tube(spline(rail, 4), 0.026, 8), BRASS)
    return prop(m, "rooms")


def seachest():
    """The keeper's chest, an oilskin hat on top and a ship in a bottle."""
    m = Model("RSeaChest")
    box(m, (0, 0, 0.2), (0.5, 0.28, 0.2), "#7a4e2c", 0.02)
    b = Body()
    b.box((0, 0, 0.42), (0.5, 0.28, 0.07), 0.065, 0.0)
    m.body(b, "#8a5a34", 0.03, 700, 1.0)
    for x in (-0.33, 0.33):
        box(m, (x, 0, 0.255), (0.035, 0.29, 0.25), "#3a3e46", 0.012)
    box(m, (0, 0.285, 0.35), (0.05, 0.015, 0.06), BRASS, 0.01)
    m.add(lathe([(0.001, 0.49), (0.2, 0.49), (0.21, 0.5), (0.12, 0.53), (0.105, 0.6), (0.06, 0.64), (0.001, 0.645)], 22, (-0.24, 0, 0)), "#ffcf3a")
    m.add(tube([(0.08, 0.02, 0.56), (0.36, 0.02, 0.56), (0.4, 0.02, 0.56), (0.47, 0.02, 0.56)], [0.075, 0.075, 0.03, 0.026], 14), "#b8e4ec", glow=0.1)
    m.add(tube([(0.47, 0.02, 0.56), (0.5, 0.02, 0.56)], 0.028, 9), WOOD)
    for x in (0.12, 0.34):
        box(m, (x, 0.02, 0.5), (0.02, 0.07, 0.016), WOOD2, 0.006)
    return prop(m, "rooms")


def helm():
    """A ship's wheel for the wall. Back at y = 0, 1.1 m across."""
    m = Model("RHelm")
    A = np.linspace(0, 6.283, 33)
    m.add(tube([(math.cos(a) * 0.38, 0.07, math.sin(a) * 0.38) for a in A], 0.036, 10), "#8a5a34")
    m.add(tube([(math.cos(a) * 0.38, 0.105, math.sin(a) * 0.38) for a in A], 0.012, 6), BRASS)
    for k in range(8):
        a = math.pi * k / 4
        d = V(math.cos(a), 0, math.sin(a))
        o = V(0, 0.07, 0)
        m.add(tube([tuple(o + d * t) for t in (0.08, 0.3, 0.42, 0.47, 0.55)], [0.022, 0.018, 0.02, 0.032, 0.02], 9), "#6e4428")
    m.add(xf(lathe([(0.001, 0.0), (0.11, 0.0), (0.11, 0.1), (0.05, 0.14), (0.001, 0.145)], 22), (0, 0, 0), rot(-90, 0, 0)), BRASS)
    return prop(m, "rooms")


# ================================================================== 11: Splashtopia
def lockers():
    """Four lockers, one with a towel that wants out, one with somebody's rubber shark. 1.8 m wide."""
    m = Model("RLockers")
    box(m, (0, 0, 0.98), (0.9, 0.22, 0.94), "#e8eef2", 0.015)
    box(m, (0, 0, 0.04), (0.88, 0.2, 0.04), "#5a6a78", 0.01)
    for i in range(4):
        x = -0.665 + 0.443 * i
        c = ("#ff60a0", "#40c8e0", "#ffd040", "#7ad85a")[i]
        if i == 1:
            R = rot(0, 0, -58)
            h = V(x - 0.205, 0.225, 0.98)
            box(m, tuple(h + R @ V(0.205, 0, 0)), (0.205, 0.014, 0.88), c, 0.008, R)
            box(m, (x, 0.222, 0.98), (0.2, 0.004, 0.87), "#33404c", 0.002)
            b = Body()
            b.chain([(x - 0.02, 0.24, 1.25), (x + 0.03, 0.33, 1.1), (x + 0.02, 0.34, 0.7), (x - 0.02, 0.33, 0.5)], [0.09, 0.1, 0.09, 0.08], 0.04, flat=None)
            m.body(b, lambda P, N, t: mix(full("#ffffff", P), "#ff8a5a", (np.sin(P[:, 2] * 34) > 0.3) * 1.0), 0.024, 1000, 1.0)
        else:
            box(m, (x, 0.232, 0.98), (0.205, 0.014, 0.88), c, 0.008)
            for k in range(3):
                box(m, (x, 0.248, 1.68 - 0.06 * k), (0.11, 0.003, 0.012), Mix(c), 0.002)
            m.add(tube([(x + 0.14, 0.25, 0.95), (x + 0.14, 0.275, 0.95), (x + 0.14, 0.275, 1.07), (x + 0.14, 0.25, 1.07)], 0.011, 7), "#5a6a78")
    fish(m, (0.3, 0.0, 2.05), 0.75, "#6a8ab0", "#f0f4f8", None, 1.0)
    m.add(cone((0.32, 0, 2.15), (0.24, 0, 2.36), 0.09, 8), "#6a8ab0")
    return prop(m, "rooms")


def Mix(c, k=0.72):
    v = hexc(c) * k
    return "#%02x%02x%02x" % tuple(int(max(0, min(1, x)) * 255) for x in v)


def showers():
    """Three showers on a wall panel, 3 m wide, back at y = 0; the third one never stops."""
    m = Model("RShowers")
    for i in range(3):
        x = -1.0 + i
        box(m, (x, 0.03, 1.35), (0.1, 0.03, 0.75), ("#ff60a0", "#ffd040", "#40c8e0")[i], 0.02)
        m.add(tube(spline([(x, 0.06, 2.0), (x, 0.12, 2.16), (x, 0.3, 2.18), (x, 0.4, 2.12)], 6), 0.02, 9), STEEL)
        m.add(xf(lathe([(0.001, 0.0), (0.12, 0.0), (0.125, 0.015), (0.05, 0.06), (0.001, 0.07)], 22), (x, 0.42, 2.05), rot(-14, 0, 0)), STEEL2)
        m.add(xf(lathe([(0.001, 0), (0.055, 0), (0.05, 0.04), (0.001, 0.045)], 16), (x, 0.06, 1.12), rot(-90, 0, 0)), STEEL)
        m.add(tube([(x, 0.1, 1.12), (x + 0.06, 0.11, 1.17)], 0.012, 7), INK)
        m.add(lathe([(0.001, 0.012), (0.09, 0.012), (0.1, 0.004), (0.1, 0.0)], 18, (x, 0.5, 0)), STEEL2)
        if i < 2:
            box(m, (x + 0.5, 0.42, 1.1), (0.02, 0.42, 0.95), "#d8f0f6", 0.015)
    for k in range(9):
        a = 0.7 * k
        x, y = 1.0 + 0.07 * math.cos(a) * (0.4 + 0.07 * k), 0.44 + 0.07 * math.sin(a) * (0.4 + 0.07 * k)
        m.add(tube([(x, y, 2.0), (1.0 + (x - 1.0) * 1.7, y + 0.05, 0.02)], 0.006, 5), "#a8e8ff", glow=0.4)
    m.add(sphere((1.0, 0.5, 0.0), (0.42, 0.34, 0.014), 6, 24), "#8adcf8", glow=0.2)
    m.add(sphere((1.12, 0.6, 0.05), (0.075, 0.055, 0.05), 8, 11), "#ffd23a")
    m.add(sphere((1.17, 0.63, 0.115), 0.036, 8, 10), "#ffd23a")
    m.add(cone((1.195, 0.645, 0.112), (1.235, 0.665, 0.108), 0.016, 6), "#ff8a2a")
    return prop(m, "rooms")


def popcorn():
    """The popcorn machine, over-full."""
    m = Model("RPopcorn")
    box(m, (0, 0, 0.1), (0.3, 0.24, 0.1), RED, 0.02)
    box(m, (0, 0, 0.75), (0.3, 0.24, 0.05), RED, 0.02)
    m.add(from_quads([(-0.3, -0.24, 0.79), (0.3, -0.24, 0.79), (0.3, 0.24, 0.79), (-0.3, 0.24, 0.79)], [(-0.16, -0.12, 0.92), (0.16, -0.12, 0.92), (0.16, 0.12, 0.92), (-0.16, 0.12, 0.92)]), "#ffffff")
    for x in (-0.28, 0.28):
        for y in (-0.22, 0.22):
            box(m, (x, y, 0.45), (0.014, 0.014, 0.27), BRASS, 0.005)
    b = Body()
    b.box((0, 0, 0.3), (0.255, 0.195, 0.1), 0.06, 0.05)
    b.ell((0.05, 0, 0.42), (0.2, 0.16, 0.09), 0.05)
    m.body(b, lambda P, N, t: mix(full("#fff2c8", P), "#ffd05a", (noise(P, 26, 3) > 0.62) * 0.9), 0.024, 1200, 1.0)
    r = np.random.RandomState(5)
    for i in range(16):
        x, y = r.uniform(-0.24, 0.24), r.uniform(-0.18, 0.2)
        m.add(sphere((x, y, 0.41 + 0.1 * max(0, 1 - abs(x - 0.05) * 4)), 0.03, 5, 7), "#fff8e0")
    for i in range(5):
        m.add(sphere((r.uniform(-0.25, 0.25), 0.3 + r.uniform(0, 0.1), 0.02), 0.022, 5, 7), "#fff2c8")
    m.add(lathe([(0.001, 0.56), (0.1, 0.56), (0.11, 0.62), (0.1, 0.66), (0.001, 0.66)], 18), STEEL)
    box(m, (0, 0.245, 0.1), (0.2, 0.006, 0.05), "#ffffff", 0.004)
    return prop(m, "rooms")


def slush():
    """Two flavours: blue and other."""
    m = Model("RSlush")
    box(m, (0, 0, 0.2), (0.28, 0.24, 0.2), "#e8eef2", 0.03)
    box(m, (0, 0.03, 0.03), (0.288, 0.268, 0.03), INK, 0.015)
    for x, c in ((-0.14, "#3ab8ff"), (0.14, "#ff5a8a")):
        m.add(lathe([(0.11, 0.4), (0.125, 0.42), (0.125, 0.72), (0.11, 0.76), (0.001, 0.765)], 20, (x, 0, 0)), c, glow=0.3)
        m.add(lathe([(0.001, 0.76), (0.125, 0.76), (0.12, 0.8), (0.001, 0.82)], 20, (x, 0, 0)), INK)
        m.add(tube([(x, 0.24, 0.33), (x, 0.31, 0.33), (x, 0.31, 0.27)], 0.02, 8), INK)
        m.add(tube([(x, 0.3, 0.34), (x, 0.32, 0.43)], 0.012, 7), c)
    return prop(m, "rooms")


def rings():
    """A pile of swim rings, a duck and a flamingo with ambitions."""
    m = Model("RRings")
    def ring(c, r, t, a, b, R=None):
        C = V(*c)
        R = R if R is not None else np.eye(3)
        A = np.linspace(0, 6.2832, 29)
        P = [tuple(C + R @ V(math.cos(q) * r, math.sin(q) * r, 0)) for q in A]
        inv = R.T
        m.add(tube(P, t, 12), lambda p, n: mix(full(a, p), b, (np.sin(np.arctan2(((p - C) @ R)[:, 1], ((p - C) @ R)[:, 0]) * 4) > 0) * 1.0))
    ring((-0.3, 0, 0.12), 0.33, 0.12, "#ff60a0", "#ffffff")
    ring((-0.27, 0.03, 0.34), 0.32, 0.115, "#40c8e0", "#ffffff")
    ring((-0.32, 0, 0.555), 0.3, 0.11, "#ffd040", "#ff8a2a")
    ring((0.42, -0.12, 0.44), 0.33, 0.115, "#7ad85a", "#ffffff", rot(72, 0, -12))
    b = Body()
    b.chain([(-0.32, 0.24, 0.66), (-0.32, 0.36, 0.85), (-0.32, 0.3, 1.08), (-0.32, 0.36, 1.2)], [0.085, 0.07, 0.06, 0.085], 0.04)
    m.body(b, "#ff8ab8", 0.022, 900, 1.0)
    m.add(tube(spline([(-0.32, 0.42, 1.21), (-0.32, 0.5, 1.2), (-0.32, 0.53, 1.13)], 4), [0.042] * 4 + [0.03, 0.024, 0.018, 0.012, 0.006], 9), "#2a2a30")
    for s in (1, -1):
        m.add(sphere((-0.32 + s * 0.07, 0.4, 1.235), 0.024, 7, 9), "#ffffff")
        m.add(sphere((-0.32 + s * 0.088, 0.412, 1.236), 0.011, 5, 7), "#14141c")
    for i, c in enumerate(("#ff60a0", "#40c8e0", "#ffd040")):
        m.add(tube(spline([(0.2 + 0.14 * i, 0.2, 0.05), (0.26 + 0.12 * i, 0.12, 0.7), (0.3 + 0.14 * i, -0.1, 1.45)], 6), 0.045, 9), c)
    return prop(m, "rooms")


def cot():
    """The first-aid couch with a cabinet above; 'brain freeze' is the usual reason."""
    m = Model("RCot")
    for x in (-0.8, 0.8):
        for y in (-0.26, 0.26):
            m.add(tube([(x, y, 0), (x, y, 0.5)], 0.024, 8), STEEL2)
    box(m, (0, 0, 0.5), (0.95, 0.34, 0.03), STEEL, 0.012)
    b = Body()
    b.box((0.0, 0, 0.6), (0.94, 0.33, 0.075), 0.06, 0.0)
    m.body(b, "#e8505c", 0.045, 700, 1.0)
    b = Body()
    b.box((-0.66, 0, 0.72), (0.2, 0.26, 0.06), 0.055, 0.0)
    m.body(b, "#ffffff", 0.035, 420, 1.0)
    box(m, (0.0, -0.31, 1.6), (0.32, 0.1, 0.3), "#ffffff", 0.02)
    for h in ((0.13, 0.008, 0.045), (0.045, 0.008, 0.13)):
        box(m, (0.0, -0.208, 1.6), h, RED, 0.004)
    m.add(tube([(0.25, -0.2, 1.54), (0.25, -0.2, 1.66)], 0.012, 7), INK)
    b = Body()
    b.chain([(0.45, 0.02, 0.71), (0.72, 0.05, 0.71)], [0.045, 0.045], 0.02)
    m.body(b, "#f4f0e4", 0.022, 260, 1.0)
    return prop(m, "rooms")


# ================================================================== everywhere: stock rooms, staff corners, the zoo's kitchen
def stock():
    """A warehouse rack with boxes and tubs, 2 m wide, 2.1 m high."""
    m = Model("RStock")
    for x in (-0.98, 0.98):
        for y in (-0.24, 0.24):
            box(m, (x, y, 1.05), (0.022, 0.022, 1.05), "#3a5a8a", 0.006)
    for z in (0.16, 0.8, 1.44, 2.02):
        box(m, (0, 0, z), (1.0, 0.27, 0.02), "#e8843a", 0.008)
    r = np.random.RandomState(12)
    for z in (0.18, 0.82, 1.46):
        x = -0.92
        while x < 0.7:
            w, h, d = r.uniform(0.14, 0.24), r.uniform(0.13, 0.26), r.uniform(0.17, 0.23)
            if x + 2 * w > 0.95:
                break
            k = r.randint(0, 5)
            if k == 0:
                m.add(lathe([(0.001, z), (0.12, z), (0.14, z + 0.02), (0.15, z + 0.28), (0.001, z + 0.29)], 18, (x + 0.16, 0, 0)), "#f0f2f4")
                m.add(lathe([(0.155, z + 0.26), (0.165, z + 0.27), (0.165, z + 0.31), (0.001, z + 0.32)], 18, (x + 0.16, 0, 0)), ("#3a9ae0", "#58b07a", RED)[r.randint(0, 3)])
                x += 0.36
                continue
            c = ("#c89a62", "#b88750", "#d8ac74", "#7ab0c8")[k % 4]
            box(m, (x + w, r.uniform(-0.03, 0.02), z + h), (w, d, h), c, 0.012, rot(0, 0, r.uniform(-4, 4)))
            box(m, (x + w, 0.0, z + 2 * h + 0.001), (w * 0.16, d * 0.98, 0.003), "#efe0c0", 0.002)
            x += 2 * w + r.uniform(0.03, 0.09)
    return prop(m, "rooms")


def coffee():
    """The staff corner: a coffee machine, mugs, a cake with a note on it. 1.2 m wide, goes on the floor."""
    m = Model("RCoffee")
    box(m, (0, 0, 0.42), (0.6, 0.27, 0.42), "#e0e6ea", 0.015)
    box(m, (0, 0, 0.865), (0.62, 0.29, 0.025), WOOD, 0.012)
    for x in (-0.3, 0.3):
        box(m, (x, 0.272, 0.44), (0.27, 0.008, 0.36), "#c4ced6", 0.006)
        m.add(tube([(x - 0.08, 0.3, 0.7), (x + 0.08, 0.3, 0.7)], 0.01, 7), INK)
    box(m, (-0.32, -0.04, 1.1), (0.15, 0.17, 0.21), INK, 0.03)
    box(m, (-0.32, 0.07, 0.96), (0.11, 0.09, 0.055), "#4a5058", 0.01)
    m.add(lathe([(0.001, 0.9), (0.06, 0.9), (0.075, 0.95), (0.06, 1.01), (0.001, 1.012)], 16, (-0.32, 0.11, 0)), "#5a3018")
    m.add(sphere((-0.23, 0.13, 1.22), 0.014, 6, 8), "#ff4a3a", glow=0.9)
    for i, c in enumerate((RED, "#3a9ae0", "#ffd040")):
        pot(m, (-0.04 + 0.1 * i, 0.13 - 0.05 * (i % 2), 0.89), 0.04, 0.09, c, "#3a2010")
    m.add(lathe([(0.001, 0.895), (0.15, 0.895), (0.155, 0.905), (0.001, 0.91)], 24, (0.38, -0.04, 0)), "#ffffff")
    m.add(lathe([(0.001, 0.91), (0.115, 0.91), (0.12, 0.99), (0.105, 1.01), (0.001, 1.012)], 24, (0.38, -0.04, 0)), "#ffb0c8")
    m.add(sphere((0.38, -0.04, 1.025), 0.024, 6, 9), RED)
    box(m, (0.47, 0.13, 0.96), (0.05, 0.004, 0.06), "#fff8a8", 0.002, rot(18, 0, -12))
    return prop(m, "rooms")


def feed():
    """The animals' kitchen: melons, bananas, a bucket of fish that knows what it's for. 1.9 m wide."""
    m = Model("RFeed")
    box(m, (0, 0, 0.87), (0.95, 0.36, 0.025), "#c8d2da", 0.012)
    box(m, (0, 0, 0.26), (0.9, 0.32, 0.015), "#aab4be", 0.008)
    for x in (-0.88, 0.88):
        for y in (-0.3, 0.3):
            m.add(tube([(x, y, 0.0), (x, y, 0.86)], 0.024, 9), STEEL2)
    box(m, (-0.08, 0.05, 0.91), (0.34, 0.24, 0.018), "#e0b878", 0.01)
    def melon(c, r, half=False):
        m.add(sphere(c, (r, r * 0.85, r * 0.85), 12, 20), lambda P, N: mix(full("#3a8a3a", P), "#8ad05a", (np.sin(np.arctan2(P[:, 2] - c[2], P[:, 1] - c[1]) * 9) > 0.35) * 0.9))
    melon((-0.68, -0.05, 1.04), 0.19)
    m.add(xf(sphere((0, 0, 0), (0.15, 0.15, 0.075), 10, 20), (-0.16, 0.06, 0.965), rot(24, 0, 0)), lambda P, N: mix(full("#3a8a3a", P), "#ff5a5a", ((N @ V(0, -math.sin(math.radians(24)), math.cos(math.radians(24)))) > 0.75) * 1.0))
    for i in range(5):
        a = -0.5 + 0.25 * i
        m.add(tube(spline([(0.12, 0.1, 1.02), (0.2 + 0.03 * i, 0.16 + 0.03 * i, 0.99), (0.29, 0.12 + 0.045 * i, 0.945)], 4), [0.012, 0.024, 0.03, 0.032, 0.032, 0.03, 0.026, 0.018, 0.008], 8), "#ffd83a")
    for i in range(4):
        y = -0.14 + 0.075 * i
        m.add(tube([(0.32, y - 0.1, 0.92), (0.52, y - 0.08, 0.925)], [0.03, 0.006], 8), "#ff8a2a")
        m.add(cone((0.31, y - 0.1, 0.92), (0.23, y - 0.11, 0.95), 0.024, 6), "#58b04a")
    pot(m, (0.72, -0.02, 0.895), 0.17, 0.26, "#d8dee4", "#6a8aa8")
    for x, y, a in ((0.66, 0.02, 70), (0.76, -0.06, 95), (0.75, 0.06, 60)):
        fish(m, (x, y, 1.2), 0.3, "#8aa8c8", "#f0f4f8", rot(0, -a, 0), 1.2)
    pot(m, (-0.5, 0, 0.275), 0.18, 0.3, "#58b07a", "#c89a5a")
    pot(m, (0.0, 0, 0.275), 0.18, 0.3, "#e8606c", "#8ad05a")
    box(m, (0.52, 0, 0.42), (0.26, 0.24, 0.14), "#c89a62", 0.015)
    return prop(m, "rooms")


ALL = [range_, tuna, rice, tatami, cat, shoji, pod, podb, optable, console, coil, jars, frytub, sacks, boots, trophy, pumps, quarantine, suits, stove, spiral, seachest, helm, lockers, showers,
       popcorn, slush, rings, cot, stock, coffee, feed]
