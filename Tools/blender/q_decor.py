"""Room decoration for the shop, the job houses and the stores (models Q…, 2026-12-25). Metres, front = +y.
Floor pieces stand on z = 0; wall pieces have their back in the plane y = 0 and the origin in their middle; ceiling pieces hang down from z = 0."""
from p_rooms import *

GOLD, NAVY2, TEAL, CORAL, SAND, WHITE2, PINK, ROPE = "#e6b23c", "#27406e", "#2a9a9a", "#e8705a", "#e8d2a0", "#f6f4ee", "#f29ab4", "#d8c08c"
AX = rot(-90, 0, 0)  # turns a lathe (axis up) to look out of the wall


def ring(c, R, r, a0=0, a1=360, n=36, nv=8, tilt=None):
    """Part of a torus in the wall's plane (x, z), or turned by tilt."""
    A = np.radians(np.linspace(a0, a1, n + 1))
    M = tilt if tilt is not None else np.eye(3)
    return tube([tuple(V(*c) + M @ V(math.cos(a) * R, 0, math.sin(a) * R)) for a in A], r, nv, cap=a1 - a0 < 359)


def loop(pts, r, nv=6, n=6):
    return tube(spline([V(*p) for p in pts], n), r, nv)


def plate(m, c, r, prof, col, nv=30, glow=0.0):
    """Something round that faces the room: prof = [(radius, how far it sticks out)…]."""
    m.add(xf(lathe(prof, nv), c, AX), col, glow=glow)


def star(c, r, thick, n=5, inner=0.45, R=None):
    """A soft star in the wall's plane."""
    P, T = [(0, thick, 0), (0, 0, 0)], []
    for i in range(2 * n):
        a = math.pi / 2 + math.pi * i / n
        q = r if i % 2 == 0 else r * inner
        P.append((q * math.cos(a), thick * 0.35, q * math.sin(a)))
    k = 2 * n
    for i in range(k):
        T += [(0, 2 + i, 2 + (i + 1) % k), (1, 2 + (i + 1) % k, 2 + i)]
    P, T = np.array(P, float), np.array(T, np.int32)
    N = normals(P, T)
    if N[0, 1] < 0:
        T = T[:, ::-1].copy()
        N = -N
    return xf((P, T, N), c, R)


def grain(c0, c1, f=9, axis=2):
    def p(P, N):
        Q = P.copy()
        Q[:, axis] *= 0.12
        return mix(full(c0, P), c1, sstep(-0.1, 0.35, fbm(Q, f, 3)))
    return p


def blade(o, tip, w, nrm):
    """A folded leaflet of eight triangles."""
    o, tip = V(*o), V(*tip)
    d = tip - o
    s = np.cross(d, nrm)
    s = s / max(1e-9, np.linalg.norm(s)) * w
    q = o + d * 0.45
    P = [o, q - s - nrm * w * 0.35, q + nrm * w * 0.15, q + s - nrm * w * 0.35, tip]
    T = [(0, 1, 2), (0, 2, 3), (1, 4, 2), (2, 4, 3)]
    e = nrm * 0.0008
    P = np.array([p + e for p in P] + [p - e for p in P])
    T = np.array(T + [(a + 5, c + 5, b + 5) for a, b, c in T], np.int32)
    N = np.array([nrm] * 5 + [-nrm] * 5, float)
    return P, _fix(P, T, N), N


def board(poly, y0, y1, holes=()):
    """A sawn board in the x-z plane: an outline [(x, z)…] and holes in it."""
    from mathutils.geometry import tessellate_polygon
    loops = [list(poly)] + [list(h) for h in holes]
    flat = [q for l in loops for q in l]
    tri = tessellate_polygon([[Vector((x, z, 0)) for x, z in l] for l in loops])
    n = len(flat)
    P = [(x, y1, z) for x, z in flat] + [(x, y0, z) for x, z in flat]
    N = [(0, 1, 0)] * n + [(0, -1, 0)] * n
    T = [tuple(t) for t in tri] + [tuple(i + n for i in t) for t in tri]
    for l in loops:
        area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(l, l[1:] + l[:1]))
        sg = (1 if area > 0 else -1) * (1 if l is loops[0] else -1)
        for a, b in zip(l, l[1:] + l[:1]):
            d = V(b[1] - a[1], 0, a[0] - b[0]) * sg
            d /= max(1e-9, np.linalg.norm(d))
            k = len(P)
            P += [(a[0], y0, a[1]), (b[0], y0, b[1]), (b[0], y1, b[1]), (a[0], y1, a[1])]
            N += [tuple(d)] * 4
            T += [(k, k + 1, k + 2), (k, k + 2, k + 3)]
    P, T, N = np.array(P, float), np.array(T, np.int32), np.array(N, float)
    ar = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1)
    T = T[ar > 1e-10]
    return P, _fix(P, T, N), N


def oval(cx, cz, rx, rz, n=40, a0=0.0):
    return [(cx + rx * math.cos(2 * math.pi * i / n + a0), cz + rz * math.sin(2 * math.pi * i / n + a0)) for i in range(n)]


def painted(m, on, fishes, col):
    """Painted fish on something curved: on(u, v) = (point, normal); fishes = [(u, v, size, direction)…]."""
    for u0, v0, s, d in fishes:
        for part in (0, 1):
            P, N, T = [], [], []
            if part == 0:
                nr, na = 4, 22
                for i in range(nr + 1):
                    for j in range(na):
                        a = 2 * math.pi * j / na
                        f = max(0.02, i / nr)
                        p, n = on(u0 + d * s * 0.36 * f * math.cos(a), v0 + s * 0.20 * f * math.sin(a))
                        P.append(p); N.append(n)
                T = grid_tris(nr + 1, na, True)
            else:
                for i in range(4):
                    for j in range(5):
                        f = i / 3
                        p, n = on(u0 - d * s * (0.30 + 0.26 * f), v0 + s * (j / 2 - 1) * (0.05 + 0.18 * f))
                        P.append(p); N.append(n)
                T = grid_tris(4, 5)
            P, N = np.array(P), np.array(N)
            m.add((P, _fix(P, T, N), N), col)
        p, n = on(u0 + d * s * 0.20, v0 + s * 0.05)
        m.add(sphere(tuple(p), s * 0.035, 5, 7), "#ffffff")


def potted(m, r, h, col, band=None):
    """A planter with earth in it, standing at the origin."""
    m.add(lathe([(0.001, 0), (r * 0.70, 0), (r * 0.74, 0.015), (r * 0.98, h * 0.92), (r, h * 0.94), (r, h), (r * 0.90, h), (r * 0.86, h - 0.05), (0.001, h - 0.05)], 28), col)
    m.add(lathe([(0.001, h - 0.028), (r * 0.6, h - 0.034), (r * 0.875, h - 0.046)], 22), "#4a3426")
    if band:
        m.add(lathe([(r * 0.830, h * 0.40), (r * 0.885, h * 0.41), (r * 0.945, h * 0.62), (r * 0.890, h * 0.63)], 28), band)


# ================================================================== standing on the floor
def bubble():
    """A tall glowing column in which bubbles rise past two small fish."""
    m = Model("QBubble")
    m.add(lathe([(0.001, 0), (0.215, 0), (0.22, 0.02), (0.205, 0.10), (0.165, 0.135), (0.001, 0.135)], 30), INK)
    m.add(lathe([(0.168, 0.118), (0.174, 0.122), (0.174, 0.142), (0.168, 0.146)], 30), GOLD)
    m.add(lathe([(0.14, 0.13), (0.145, 0.16), (0.145, 1.50), (0.14, 1.52)], 28), lambda P, N: mix(full("#2ab8d8", P), "#b05ae0", sstep(0.35, 1.45, P[:, 2])), glow=0.42)
    m.add(lathe([(0.001, 1.60), (0.10, 1.60), (0.165, 1.575), (0.17, 1.52), (0.15, 1.50), (0.001, 1.50)], 30), INK)
    rng = np.random.default_rng(4)
    for i in range(22):
        a, z, r = rng.uniform(0, 6.283), 0.22 + 1.22 * i / 22, rng.uniform(0.012, 0.028)
        m.add(sphere((0.142 * math.cos(a), 0.142 * math.sin(a), z), r, 6, 8), "#e8fbff", glow=0.5)
    for a, z, col, s in ((70, 0.62, "#ff9a3a", 1), (-30, 1.02, "#ffd84a", -1), (190, 0.86, "#ff7a9a", 1)):
        t = math.radians(a)
        fish(m, (0.148 * math.cos(t), 0.148 * math.sin(t), z), 0.13, col, R=rot(0, 0, a + 90 * s), mouth=False, fine=200)
    return prop(m)


def surf():
    """A surfboard on its tail in a little wooden stand."""
    m = Model("QSurf")
    n, k = 96, 26
    P, T = [], []
    for i in range(n):
        t = i / (n - 1)
        z = 0.05 + 2.02 * t
        w = 0.285 * max(0.02, math.sin(math.pi * (0.10 + 0.90 * t) ** 0.86)) ** 0.62
        for j in range(k):
            a = 2 * math.pi * j / k
            P.append((w * math.cos(a), 0.026 * math.sin(a) * min(1, w / 0.1) - 0.10 * (z - 1.0) / 2 + 0.05 * (t - 0.5) ** 2 * 4 * (-1), z))
    T = grid_tris(n, k, True)
    P = np.array(P)
    N = normals(P, T)
    if (N[:, 0] * P[:, 0]).sum() < 0:
        T, N = T[:, ::-1].copy(), -N
    def col(P, N):
        C = full("#fdf3dc", P)
        s = P[:, 2] + 0.25 * P[:, 0]
        for z0, z1, c in ((0.42, 0.56, CORAL), (0.58, 0.64, GOLD), (0.66, 0.70, TEAL), (1.42, 1.46, TEAL), (1.48, 1.54, GOLD), (1.56, 1.70, CORAL)):
            C = mix(C, c, sstep(z0 - 0.012, z0 + 0.012, s) * sstep(z1 + 0.012, z1 - 0.012, s))
        return mix(C, "#7a4a2a", sstep(0.014, 0.008, np.abs(P[:, 0])))
    m.add((P, T, N), col)
    y = lambda z: -0.10 * (z - 1.0) / 2 - 0.2 * ((z - 0.05) / 2.02 - 0.5) ** 2
    fish(m, (0.0, y(1.08) + 0.030, 1.08), 0.34, "#ff9a3a", R=rot(0, 0, 0), fine=300)
    for x in (-0.12, 0, 0.12):
        m.add(tube([(x, y(0.30) - 0.02, 0.34), (x, y(0.25) - 0.09, 0.26), (x, y(0.18) - 0.11, 0.19)], [0.035, 0.022, 0.008], 6, 0.35, up=(1, 0, 0)), INK)
    for s in (-1, 1):
        box(m, (s * 0.24, 0.0, 0.035), (0.035, 0.20, 0.035), WOOD, 0.01)
        box(m, (s * 0.24, 0.11, 0.17), (0.028, 0.025, 0.13), WOOD, 0.01)
        box(m, (s * 0.24, -0.09, 0.17), (0.028, 0.025, 0.13), WOOD, 0.01)
    box(m, (0, 0.11, 0.24), (0.262, 0.018, 0.028), WOOD2, 0.008)
    box(m, (0, -0.10, 0.24), (0.262, 0.018, 0.028), WOOD2, 0.008)
    return prop(m)


def helmet():
    """An old brass diving helmet on a wooden plinth, with somebody still inside."""
    m = Model("QHelmet")
    box(m, (0, 0, 0.03), (0.25, 0.25, 0.03), WOOD2, 0.012)
    box(m, (0, 0, 0.32), (0.20, 0.20, 0.27), grain(WOOD, WOOD2), 0.012)
    box(m, (0, 0, 0.60), (0.24, 0.24, 0.025), WOOD2, 0.012)
    box(m, (0, 0.203, 0.36), (0.12, 0.006, 0.05), GOLD, 0.004)
    B, B2 = "#d8963a", "#a8662a"
    m.add(lathe([(0.001, 0.625), (0.235, 0.625), (0.24, 0.65), (0.215, 0.70), (0.165, 0.745), (0.155, 0.76)], 32), B)
    m.add(lathe([(0.168, 0.742), (0.188, 0.745), (0.188, 0.775), (0.168, 0.778)], 32), B2)
    c = (0, 0, 0.95)
    m.add(sphere(c, (0.205, 0.205, 0.215), 16, 26), lambda P, N: mix(full(B, P), "#f0c06a", sstep(0.4, 0.95, N[:, 2])))
    def window(d, r, face=False):
        d = V(*d) / np.linalg.norm(V(*d))
        a = math.degrees(math.atan2(d[0], d[1]))
        e = math.degrees(math.asin(d[2]))
        R = rot(0, 0, -a) @ rot(-90 + e, 0, 0)
        o = V(*c) + d * 0.185
        m.add(xf(lathe([(r * 0.86, 0.0), (r * 1.18, 0.0), (r * 1.2, 0.035), (r * 1.05, 0.055), (r * 0.86, 0.045), (r * 0.84, 0.02)], 22), o, R), B2)
        m.add(xf(lathe([(0.001, 0.030), (r * 0.86, 0.026)], 22), o, R), "#18384a")
        for k in range(8):
            t = k * math.pi / 4
            m.add(sphere(tuple(o + R @ V(math.cos(t) * r * 1.11, math.sin(t) * r * 1.11, 0.046)), 0.011, 5, 6), GOLD)
        if face:
            for s in (-1, 1):
                q = o + R @ V(s * 0.032, 0.012, 0.045)
                m.add(sphere(tuple(q), 0.026, 8, 10), "#ffffff")
                m.add(sphere(tuple(q + d * 0.018 + V(0.004, 0, 0.004)), 0.013, 6, 8), "#14141c")
            m.add(xf(ring((0, 0, 0), 0.022, 0.006, 200, 340, 8, 5), o + R @ V(0, -0.022, 0.052), R @ rot(90, 0, 0)), CORAL)
    window((0, 1, 0.06), 0.085, True)
    window((0.96, 0.25, 0.05), 0.06)
    window((-0.96, 0.25, 0.05), 0.06)
    window((0, 0.62, 0.86), 0.05)
    m.add(tube(spline([(0.07, -0.17, 1.05), (0.12, -0.27, 1.08), (0.20, -0.30, 0.95), (0.23, -0.26, 0.75), (0.24, -0.18, 0.64)], 6), 0.02, 10), RED)
    for k in range(12):
        t = k * math.pi / 6
        m.add(sphere((0.205 * math.cos(t), 0.205 * math.sin(t), 0.708), 0.012, 5, 6), GOLD)
    return prop(m)


def arcade():
    """The arcade machine TANK INVADERS."""
    m = Model("QArcade")
    side = [(0.30, 0.0), (0.30, 0.78), (0.42, 0.92), (0.40, 1.00), (0.20, 1.16), (0.12, 1.56), (0.30, 1.72), (0.30, 1.92), (-0.34, 1.92), (-0.34, 0.0)]
    def slab(x0, x1, poly, col, inset=0.0):
        P, T, Nn = [], [], []
        c = np.mean(np.array(poly), 0)
        k = len(poly)
        q = [(c[0] + (y - c[0]) * (1 - inset), c[1] + (z - c[1]) * (1 - inset)) for y, z in poly]
        def quad(a, b, c_, d, n):
            i = len(P)
            P.extend([a, b, c_, d]); Nn.extend([n] * 4); T.extend([(i, i + 1, i + 2), (i, i + 2, i + 3)])
        for i in range(k):
            (y0, z0), (y1, z1) = q[i], q[(i + 1) % k]
            n = V(0, z1 - z0, -(y1 - y0)); n /= np.linalg.norm(n)
            quad((x0, y0, z0), (x1, y0, z0), (x1, y1, z1), (x0, y1, z1), n)
        bm = bmesh.new()
        for x, s in ((x0, -1), (x1, 1)):
            vs = [bm.verts.new((x, y, z)) for y, z in q]
            bm.faces.new(vs if s > 0 else vs[::-1])
        bm.normal_update()  # without it the hollow corners are filled with triangles on top of each other
        cap = from_bm(bm)
        P, T, Nn = np.array(P, float), np.array(T, np.int32), np.array(Nn, float)
        T = _fix(P, T, Nn)
        m.add((P, T, Nn), col)
        P2, T2, _ = cap
        N2 = np.where(P2[:, :1] > (x0 + x1) / 2, V(1, 0, 0), V(-1, 0, 0))
        m.add((P2, _fix(P2, T2, N2), N2), col)
    slab(-0.31, 0.31, side, INK, 0.03)
    for s in (-1, 1):
        slab(s * 0.33 - 0.022, s * 0.33 + 0.022, side, lambda P, N: mix(mix(full("#5a2ab0", P), "#e8408a", sstep(0.5, 0.52, P[:, 2] - 0.5 * P[:, 1])), "#ffb03a", sstep(1.25, 1.27, P[:, 2] - 0.5 * P[:, 1])))
    # marquee, screen, controls, coin door
    box(m, (0, 0.301, 1.82), (0.295, 0.012, 0.075), "#ffd84a", 0.006, None, 0.75)
    for i, w in enumerate((0.05, 0.03, 0.06, 0.04, 0.05)):
        box(m, (-0.20 + 0.10 * i, 0.316, 1.82), (w * 0.7, 0.004, 0.036), "#c02a5a", 0.003, None, 0.5)
    R = rot(11.3, 0, 0)
    o = V(0, 0.176, 1.36)
    box(m, tuple(o), (0.27, 0.012, 0.185), "#16161e", 0.01, R)
    box(m, tuple(o + R @ V(0, 0.010, 0)), (0.235, 0.010, 0.155), "#123a6a", 0.008, R, 0.7)
    rng = np.random.default_rng(3)
    for i in range(3):
        for j in range(5):
            q = o + R @ V(-0.16 + 0.08 * j, 0.024, 0.11 - 0.055 * i)
            box(m, tuple(q), (0.020, 0.003, 0.012), ("#ff7a3a", "#5ae08a", "#ffd84a")[i], 0.002, R, 0.9)
            box(m, tuple(q + R @ V(-0.026, 0, 0)), (0.007, 0.003, 0.012), ("#ff7a3a", "#5ae08a", "#ffd84a")[i], 0.002, R, 0.9)
    box(m, tuple(o + R @ V(0.03, 0.024, -0.12)), (0.030, 0.003, 0.010), "#f4f4ff", 0.002, R, 0.9)
    box(m, tuple(o + R @ V(0.03, 0.024, -0.04)), (0.004, 0.003, 0.020), "#f4f4ff", 0.002, R, 0.9)
    C = rot(-38, 0, 0)
    d = V(0, 0.305, 1.075)
    m.add(tube([tuple(d + V(-0.15, 0.0, 0.0)), tuple(d + V(-0.15, 0.03, 0.09))], 0.010, 8), STEEL)
    m.add(sphere(tuple(d + V(-0.15, 0.033, 0.10)), 0.028, 9, 12), RED)
    for i, c in enumerate(("#ff4a5a", "#4ad07a", "#ffd84a")):
        m.add(xf(lathe([(0.001, 0.022), (0.022, 0.018), (0.026, 0.0), (0.001, 0.0)], 14), d + V(0.04 + 0.075 * i, 0.012 - 0.02 * (i % 2), -0.004 + 0.018 * (i % 2)), rot(-39, 0, 0)), c, glow=0.35)
    box(m, (0, 0.293, 0.42), (0.13, 0.012, 0.17), "#3a3e4a", 0.008)
    for s in (-1, 1):
        box(m, (s * 0.055, 0.308, 0.47), (0.030, 0.005, 0.042), "#ff8a3a", 0.004, None, 0.4)
    box(m, (0, -0.02, 0.03), (0.33, 0.30, 0.03), "#14141a", 0.006)
    return prop(m)


def _fix(P, T, N):
    f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])
    bad = (f * N[T].sum(1)).sum(-1) < 0
    T = T.copy()
    T[bad] = T[bad][:, ::-1]
    return T


def _globe(m, what):
    """what: 1 = the stand, 2 = the ball, 3 = both."""
    c = V(0, 0, 0.80)
    t = rot(0, 23, 0)
    if what & 2:
        def land(P, N):
            k = fbm(N + 3.1, 2.1, 5, 4)
            k = k - np.quantile(k, 0.68) + 0.09
            C = mix(full("#2f7ab8", P), "#4aa0d0", sstep(-0.3, 0.1, k))
            C = mix(C, "#e8d8a0", sstep(0.085, 0.10, k))
            C = mix(C, "#6aa04a", sstep(0.12, 0.14, k))
            return mix(C, "#f6f8fa", sstep(0.86, 0.90, np.abs(N @ (t @ V(0, 0, 1)))))
        m.add(sphere(tuple(c), 0.255, 34, 56), land)
    if not what & 1:
        return
    for i in range(3):
        a = math.radians(90 + 120 * i)
        m.add(loop([(0.05 * math.cos(a), 0.05 * math.sin(a), 0.28), (0.14 * math.cos(a), 0.14 * math.sin(a), 0.17), (0.25 * math.cos(a), 0.25 * math.sin(a), 0.03), (0.29 * math.cos(a), 0.29 * math.sin(a), 0.02)], 0.022, 8), WOOD2)
        m.add(sphere((0.29 * math.cos(a), 0.29 * math.sin(a), 0.028), 0.03, 7, 9), WOOD2)
    m.add(lathe([(0.001, 0.22), (0.06, 0.23), (0.045, 0.30), (0.03, 0.36), (0.045, 0.42), (0.028, 0.47), (0.001, 0.47)], 18), WOOD)
    m.add(ring(tuple(c), 0.295, 0.014, -90, 90, 24, 8, t), GOLD)
    for s in (-1, 1):
        q = c + t @ V(0, 0, s * 0.28)
        m.add(sphere(tuple(q), 0.026, 7, 9), GOLD)
    m.add(tube([(0, 0, 0.46), tuple(c + t @ V(0.10, 0, -0.278))], 0.018, 8), GOLD)


def globe():
    """A globe that is mostly sea."""
    m = Model("QGlobe")
    _globe(m, 3)
    return prop(m)


def globe_body():
    m = Model("QGlobe_Body")
    _globe(m, 1)
    return prop(m)


def globe_part():
    """The ball by itself: the game spins it."""
    m = Model("QGlobe_Part")
    _globe(m, 2)
    return prop(m)


def anchor():
    """An anchor that has retired."""
    m = Model("QAnchor")
    I = "#3a4a5a"
    box(m, (0, 0, 0.035), (0.40, 0.17, 0.035), WOOD, 0.012)
    box(m, (0, 0.13, 0.085), (0.13, 0.012, 0.03), GOLD, 0.004)
    m.add(tube([(0, 0, 0.14), (0, 0, 1.13)], [0.05, 0.036], 10), I)
    m.add(ring((0, 0, 1.23), 0.085, 0.020, 0, 360, 22, 8, rot(0, 0, 90)), I)
    m.add(tube([(-0.27, 0, 1.0), (0.27, 0, 1.0)], 0.03, 9), WOOD2)
    for s in (-1, 1):
        m.add(sphere((s * 0.28, 0, 1.0), 0.045, 8, 10), I)
        m.add(tube(spline([(0, 0, 0.13), (s * 0.20, 0, 0.17), (s * 0.35, 0, 0.34), (s * 0.40, 0, 0.52)], 6), [0.055, 0.05, 0.042, 0.02], 9), I)
        m.add(cone((s * 0.36, 0, 0.40), (s * 0.43, 0, 0.62), 0.075, 8), I)
        m.add(cone((s * 0.38, 0, 0.46), (s * 0.24, 0, 0.44), 0.06, 8), I)
    A = np.linspace(0, 4.4 * math.pi, 60)
    m.add(tube([(0.062 * math.cos(a), 0.062 * math.sin(a), 0.42 + 0.036 * a) for a in A], 0.019, 7), lambda P, N: mix(full(ROPE, P), "#a8905a", sstep(-0.2, 0.5, np.sin(P @ V(90, 60, 130)))))
    m.add(loop([(0.05, 0.04, 0.44), (0.18, 0.10, 0.30), (0.26, 0.14, 0.09), (0.12, 0.15, 0.085), (-0.10, 0.12, 0.088), (-0.24, 0.10, 0.088)], 0.019, 7), ROPE)
    m.add(star((0.12, 0.052, 0.86), 0.07, 0.03), CORAL)
    return prop(m)


def beanbag():
    """A puffer to sit on. The spikes are soft."""
    m = Model("QPuffbag")
    b = Body()
    b.ell((0, 0, 0.30), (0.46, 0.46, 0.31)) if hasattr(b, "ell") else None
    rng = np.random.default_rng(7)
    def shape(D):
        r = V(0.47, 0.47, 0.34)
        P = D * r
        P[:, 2] = np.maximum(P[:, 2], -0.27)
        P[:, 2] -= 0.05 * np.exp(-((P[:, 0]) ** 2 + (P[:, 1] - 0.05) ** 2) / 0.05) * (P[:, 2] > 0)
        return P + V(0, 0, 0.275)
    P, T, N = sphere((0, 0, 0), 1.0, 26, 40)
    Q = shape(P)
    N = normals(Q, T)
    if (N * P).sum() < 0:
        N = -N
    def col(P, N):
        C = mix(full("#f4b63a", P), "#fff0cc", sstep(0.26, 0.16, P[:, 2]))
        d, e, i = cells(P, 7.0, 4, 0.8)
        return mix(C, "#c87a2a", sstep(0.34, 0.26, d) * sstep(0.26, 0.36, P[:, 2]))
    m.add((Q, _fix(Q, T, N), N), col)
    for i in range(46):
        z = 1 - 2 * (i + 0.5) / 60
        if z < -0.55:
            continue
        a = i * 2.39996
        d = V(math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a), z)
        if d[1] > 0.55 and abs(d[0]) < 0.62 and -0.35 < z < 0.6:
            continue
        o = shape(d[None, :].copy())[0]
        m.add(cone(o - d * 0.02, o + d * 0.055, 0.026, 7), "#fff0cc")
    for s in (-1, 1):
        m.add(sphere((s * 0.19, 0.40, 0.42), 0.085, 12, 16), "#ffffff")
        m.add(sphere((s * 0.185, 0.468, 0.43), 0.042, 9, 12), "#16161e")
        m.add(sphere((s * 0.185 + 0.014, 0.505, 0.445), 0.012, 5, 6), "#ffffff")
        m.add(sphere((s * 0.47, 0.05, 0.27), (0.10, 0.07, 0.05), 8, 10, rot(0, 0, s * 20)), "#e89a2a")
    m.add(ring((0, 0.462, 0.25), 0.05, 0.022, 0, 360, 16, 8, rot(-8, 0, 0)), CORAL)
    m.add(cone((0, -0.42, 0.30), (0, -0.62, 0.40), 0.10, 8), "#e89a2a")
    return prop(m)


def palm():
    """A kentia in a white pot."""
    m = Model("QPalm")
    potted(m, 0.215, 0.38, "#f2efe6", TEAL)
    rng = np.random.default_rng(5)
    for i in range(9):
        a = i * 2.4 + rng.uniform(-0.2, 0.2)
        h, l = rng.uniform(1.25, 1.75), rng.uniform(0.42, 0.62)
        d = V(math.cos(a), math.sin(a), 0)
        stem = spline([V(0.03 * d[0], 0.03 * d[1], 0.33), d * l * 0.22 + V(0, 0, h * 0.62), d * l * 0.62 + V(0, 0, h * 0.94), d * l + V(0, 0, h * 0.92), d * l * 1.32 + V(0, 0, h * 0.78)], 6)
        m.add(tube(stem, [0.014, 0.010, 0.005], 6), "#6a8a3a")
        n = len(stem)
        side = V(-d[1], d[0], 0)
        for j in range(int(n * 0.46), n):
            u = (j - n * 0.46) / (n * 0.54)
            L = 0.34 * (0.45 + math.sin(math.pi * min(1, 0.2 + u * 0.85)) * 0.6)
            for s in (-1, 1):
                o = V(*stem[j])
                tip = o + side * s * L + d * 0.10 + V(0, 0, -0.10 - 0.16 * u)
                mid = (o + tip) / 2 + V(0, 0, 0.045)
                nn = np.cross(tip - o, d)
                nn = nn / np.linalg.norm(nn)
                nn = nn if nn[2] > 0 else -nn
                c = "#3f8a42" if (i + j) % 3 else "#58a44a"
                m.add(blade(o, mid + (tip - mid) * 0.15, 0.021, nn), c)
                m.add(blade(mid - (tip - mid) * 0.35, tip, 0.017, nn), c)
    return prop(m)


def monstera():
    """The plant that is in every flat, with holes in the leaves."""
    m = Model("QMonstera")
    potted(m, 0.20, 0.32, "#d8745a", "#f4ead2")
    rng = np.random.default_rng(9)
    for i in range(10):
        a = i * 2.4
        h, l, w = 0.55 + 0.075 * i, 0.44 - 0.022 * i, 0.20 - 0.005 * i
        d = V(math.cos(a), math.sin(a), 0)
        o = d * l + V(0, 0, h)
        m.add(tube(spline([V(0, 0, 0.27), d * l * 0.35 + V(0, 0, h * 0.72), o], 6), [0.013, 0.008], 6), "#5a8a3a")
        # a heart-shaped blade with notches, made from fingers that fuse in the middle
        nrm = V(d[0] * 0.45, d[1] * 0.45, 0.9)
        nrm /= np.linalg.norm(nrm)
        ahead = d - nrm * (d @ nrm)
        ahead /= np.linalg.norm(ahead)
        side = np.cross(nrm, ahead)
        P, T = [], []
        k = 40
        P.append(o)
        for j in range(k):
            t = 2 * math.pi * j / k
            r = w * (1.0 + 0.25 * math.cos(t)) * (1 - 0.55 * math.exp(-((abs(math.pi - t)) / 0.22) ** 2))
            if j % 5 in (2,) and 4 < j < k - 4:
                r *= 0.60
            q = o + ahead * (r * math.cos(t) + w * 0.55) + side * r * math.sin(t) * 0.92
            q = q - nrm * 0.9 * (r * abs(math.sin(t))) ** 2 / w - V(0, 0, 1) * 0.5 * max(0, r * math.cos(t)) ** 2 / w * 0.5
            P.append(q)
        for j in range(k):
            T.append((0, 1 + j, 1 + (j + 1) % k))
        P, T = np.array(P), np.array(T, np.int32)
        Q = np.vstack([P, P - nrm * 0.004])
        TT = np.vstack([T, T[:, ::-1] + len(P)])
        NN = np.vstack([np.tile(nrm, (len(P), 1)), np.tile(-nrm, (len(P), 1))])
        c = "#2f7a3e" if i % 3 else "#48963f"
        m.add((Q, _fix(Q, TT, NN), NN), lambda p, n, o=o, s=side, c=c: mix(full(c, p), "#7ab85a", sstep(0.012, 0.004, np.abs((p - o) @ s))))
    return prop(m)


def cactus():
    """A cactus with a hat. It waves."""
    m = Model("QCactus")
    potted(m, 0.165, 0.24, "#e0a03a", "#c8503a")
    G, G2 = "#4a9a58", "#2f7a44"
    def rib(P, N):
        return mix(full(G, P), G2, sstep(0.35, 0.8, np.cos(np.arctan2(N[:, 1], N[:, 0]) * 9)))
    m.add(tube(spline([(0, 0, 0.18), (0, 0, 0.6), (0.01, 0, 0.98), (0.01, 0, 1.06), (0.01, 0, 1.10)], 6), [0.115, 0.125, 0.12, 0.10, 0.03], 18), rib)
    m.add(tube(spline([(0.09, 0, 0.55), (0.22, 0, 0.58), (0.27, 0, 0.70), (0.275, 0, 0.88), (0.275, 0, 0.92)], 6), [0.05, 0.058, 0.058, 0.05, 0.015], 12), G)
    m.add(tube(spline([(-0.09, 0, 0.68), (-0.20, 0, 0.71), (-0.25, 0, 0.82), (-0.26, 0, 0.97), (-0.26, 0, 1.01)], 6), [0.045, 0.052, 0.052, 0.046, 0.014], 12), G)
    rng = np.random.default_rng(2)
    for i in range(44):
        a, z = rng.uniform(0, 6.283), rng.uniform(0.28, 1.0)
        d = V(math.cos(a), math.sin(a), 0.15)
        o = V(0.12 * math.cos(a), 0.12 * math.sin(a), z)
        m.add(cone(o - d * 0.005, o + d * 0.032, 0.004, 4), "#f4ead2")
    for s in (-1, 1):
        m.add(sphere((s * 0.045, 0.110, 0.86), 0.027, 8, 10), "#ffffff")
        m.add(sphere((s * 0.045, 0.133, 0.863), 0.013, 6, 8), "#16161e")
    m.add(xf(ring((0, 0, 0), 0.04, 0.007, 200, 340, 10, 6), (0, 0.124, 0.79)), "#1c4a2c")
    m.add(lathe([(0.001, 1.24), (0.05, 1.23), (0.085, 1.13), (0.10, 1.075), (0.24, 1.075), (0.265, 1.11), (0.27, 1.105), (0.24, 1.055), (0.001, 1.055)], 28, (0.01, 0, 0)), "#e8c878")
    m.add(lathe([(0.099, 1.082), (0.106, 1.083), (0.100, 1.112), (0.092, 1.113)], 28, (0.01, 0, 0)), RED)
    m.add(sphere((0.275, 0.0, 0.945), (0.03, 0.03, 0.022), 7, 9), PINK)
    return prop(m)


def coats():
    """The coat stand: raincoat, umbrella, diving goggles, somebody's hat."""
    m = Model("QCoats")
    m.add(lathe([(0.001, 0), (0.21, 0), (0.215, 0.02), (0.19, 0.045), (0.04, 0.06), (0.032, 0.09)], 28), WOOD2)
    m.add(tube([(0, 0, 0.05), (0, 0, 1.74)], [0.032, 0.026], 12), WOOD)
    m.add(sphere((0, 0, 1.78), 0.045, 9, 12), WOOD2)
    for i in range(5):
        a = math.radians(18 + 72 * i)
        m.add(loop([(0, 0, 1.52), (0.10 * math.cos(a), 0.10 * math.sin(a), 1.53), (0.17 * math.cos(a), 0.17 * math.sin(a), 1.60), (0.19 * math.cos(a), 0.19 * math.sin(a), 1.68)], 0.014, 7), WOOD2)
        m.add(sphere((0.19 * math.cos(a), 0.19 * math.sin(a), 1.69), 0.022, 6, 8), GOLD)
    # the raincoat
    Y = "#f2c22e"
    A = np.linspace(0, 2 * math.pi, 29)[:-1]
    P = []
    rows = [(1.50, 0.05, 0.05), (1.46, 0.13, 0.075), (1.34, 0.17, 0.095), (1.05, 0.18, 0.11), (0.72, 0.215, 0.14), (0.62, 0.225, 0.145)]
    for z, rx_, ry_ in rows:
        for a in A:
            f = 1 + 0.07 * math.sin(a * 6) * (1.5 - z) * 1.2
            P.append((0.17 + rx_ * f * math.cos(a), 0.09 + ry_ * f * math.sin(a), z))
    P = np.array(P)
    T = grid_tris(len(rows), len(A), True)
    N = normals(P, T)
    if ((P - V(0.17, 0.09, 1.0)) * N)[:, :2].sum() < 0:
        T, N = T[:, ::-1].copy(), -N
    m.add((P, T, N), lambda P, N: mix(full(Y, P), "#c8922a", sstep(0.012, 0.006, np.abs(P[:, 0] - 0.17)) * (P[:, 1] > 0.09)))
    m.add((P[-len(A):], *(lambda t, n: (t, n))(np.array([(0, j + 1, j) for j in range(1, len(A) - 1)], np.int32), np.tile(V(0, 0, -1), (len(A), 1)))), "#8a6a1e")
    for s in (-1, 1):
        m.add(tube(spline([(0.17 + s * 0.12, 0.09, 1.42), (0.17 + s * 0.19, 0.11, 1.20), (0.17 + s * 0.195, 0.14, 0.95)], 5), [0.055, 0.05, 0.048], 10), Y)
    for z in (1.30, 1.12, 0.94):
        m.add(sphere((0.19, 0.205, z), 0.013, 5, 7), INK)
    m.add(ring((0.16, 0.075, 1.50), 0.055, 0.022, 0, 360, 16, 7, rot(80, 0, 0)), Y)
    # goggles, umbrella, hat
    q = V(-0.115, 0.17, 1.50)
    for s in (-1, 1):
        m.add(xf(lathe([(0.001, 0.03), (0.035, 0.03), (0.045, 0.02), (0.045, 0.0), (0.001, 0.0)], 14), tuple(q + V(s * 0.045, 0, 0)), rot(-90, 0, 20)), "#4ac0d8")
    m.add(loop([tuple(q + V(-0.08, 0, 0)), (-0.17, 0.11, 1.56), (-0.10, 0.14, 1.62), tuple(q + V(0.08, 0, 0))], 0.008, 5), INK)
    m.add(tube([(-0.20, -0.02, 0.10), (-0.19, -0.02, 0.30), (-0.17, -0.02, 0.84), (-0.17, -0.02, 0.94)], [0.008, 0.038, 0.022, 0.012], 9), RED)
    m.add(loop([(-0.17, -0.02, 0.94), (-0.17, -0.02, 1.03), (-0.13, -0.02, 1.07), (-0.10, -0.02, 1.02)], 0.012, 7), WOOD2)
    m.add(ring((-0.03, -0.03, 0.40), 0.20, 0.010, 0, 360, 24, 6, rot(90, 0, 0)), GOLD)
    m.add(xf(lathe([(0.001, 0.12), (0.075, 0.115), (0.10, 0.06), (0.11, 0.015), (0.20, 0.0), (0.205, -0.012), (0.10, -0.006), (0.001, -0.006)], 26), (0.01, -0.01, 1.80), rot(12, 8, 0)), NAVY2)
    m.add(xf(lathe([(0.112, 0.016), (0.117, 0.016), (0.107, 0.050), (0.102, 0.050)], 26), (0.01, -0.01, 1.80), rot(12, 8, 0)), GOLD)
    return prop(m)


def grandclock():
    """The grandfather clock. The game puts the hands on it (middle of the dial: 0, 0.206, 1.69)."""
    m = Model("QGrandClock")
    W = grain("#7a4a2c", "#5a3420", 8)
    box(m, (0, 0, 0.07), (0.27, 0.19, 0.07), "#5a3420", 0.015)
    box(m, (0, 0, 0.30), (0.235, 0.165, 0.17), W, 0.012)
    box(m, (0, 0, 0.49), (0.25, 0.18, 0.025), "#5a3420", 0.010)
    box(m, (0, -0.015, 0.90), (0.18, 0.13, 0.40), W, 0.010)
    box(m, (0, 0, 1.33), (0.25, 0.18, 0.03), "#5a3420", 0.010)
    box(m, (0, 0, 1.69), (0.235, 0.17, 0.34), W, 0.012)
    box(m, (0, 0, 2.05), (0.27, 0.20, 0.03), "#5a3420", 0.010)
    m.add(xf(lathe([(0.001, 0.0), (0.20, 0.0), (0.20, 0.31), (0.001, 0.31)], 30), (0, -0.155, 2.06), rot(-90, 0, 0)), "#7a4a2c")
    for s in (-1, 1):
        m.add(lathe([(0.001, 2.08), (0.03, 2.08), (0.02, 2.12), (0.036, 2.16), (0.02, 2.20), (0.001, 2.22)], 12, (s * 0.23, 0.14, 0)), GOLD)
    fish(m, (0, 0.06, 2.31), 0.20, GOLD, belly="#f4d888", fine=300)
    plate(m, (0, 0.168, 1.69), 0, [(0.001, 0.022), (0.185, 0.022), (0.19, 0.030), (0.205, 0.028), (0.21, 0.0)], lambda P, N: mix(full(GOLD, P), "#fbf4e0", (np.hypot(P[:, 0], P[:, 2] - 1.69) < 0.187) * 1.0), 40)
    plate(m, (0, 0.1905, 1.69), 0, [(0.001, 0.0008), (0.180, 0.0008)], "#fbf4e0", 40)
    for i in range(12):
        a = math.pi / 6 * i
        L = 0.030 if i % 3 == 0 else 0.017
        box(m, (0.150 * math.sin(a), 0.1935, 1.69 + 0.150 * math.cos(a)), (0.006, 0.002, L * 0.62), INK, 0.0015, rot(0, math.degrees(a), 0))
    box(m, (0, 0.112, 0.92), (0.125, 0.006, 0.31), "#241a18", 0.004)
    m.add(tube([(0, 0.128, 1.20), (0, 0.128, 0.80)], 0.007, 6), GOLD)
    fish(m, (0, 0.135, 0.745), 0.17, GOLD, belly="#f4d888", fine=300)
    for s in (-1, 1):
        m.add(tube([(s * 0.075, 0.122, 1.20), (s * 0.075, 0.122, 0.98 + 0.06 * s)], 0.004, 5), GOLD)
        m.add(lathe([(0.001, 0.0), (0.018, 0.0), (0.018, 0.11), (0.001, 0.11)], 12, (s * 0.075, 0.130, 0.87 + 0.06 * s)), GOLD)
    return prop(m)


def vase():
    """A big vase with painted fish and dry reeds."""
    m = Model("QVase")
    def col(P, N):
        a, z = np.arctan2(P[:, 1], P[:, 0]), P[:, 2]
        C = full("#f4f2ea", P)
        B = "#2c5a9c"
        for z0 in (0.05, 0.62, 0.70):
            C = mix(C, B, sstep(0.012, 0.007, np.abs(z - z0)))
        w = 0.105 + 0.018 * np.sin(a * 10)
        C = mix(C, B, sstep(0.010, 0.005, np.abs(z - w)))
        return C
    pr = [(0.001, 0.0), (0.10, 0.0), (0.115, 0.02), (0.16, 0.14), (0.205, 0.30), (0.215, 0.42), (0.185, 0.56), (0.12, 0.66), (0.095, 0.72), (0.115, 0.78), (0.135, 0.80), (0.125, 0.805), (0.085, 0.74), (0.085, 0.68)]
    fine = []
    for (r0, z0), (r1, z1) in zip(pr[:-1], pr[1:]):
        k = max(1, int(abs(z1 - z0) / 0.012))
        fine += [(r0 + (r1 - r0) * i / k, z0 + (z1 - z0) * i / k) for i in range(k)]
    m.add(lathe(fine[::2] + [pr[-1]], 48), col)
    rr = lambda z: float(np.interp(z, [p[1] for p in pr[:10]], [p[0] for p in pr[:10]]))
    def on(u, v):
        a = u / 0.21
        return V((rr(v) + 0.0025) * math.cos(a), (rr(v) + 0.0025) * math.sin(a), v), V(math.cos(a), math.sin(a), 0.1)
    painted(m, on, [((k * math.pi / 2 + 0.75) * 0.21, 0.36 + 0.07 * (k % 2), 0.20, 1) for k in range(4)], "#2c5a9c")
    rng = np.random.default_rng(11)
    for i in range(9):
        a, l = rng.uniform(0, 6.283), rng.uniform(0.10, 0.34)
        h = rng.uniform(1.30, 1.72)
        q = [(0.02 * math.cos(a), 0.02 * math.sin(a), 0.70), (l * 0.4 * math.cos(a), l * 0.4 * math.sin(a), h * 0.72), (l * math.cos(a), l * math.sin(a), h)]
        S = spline([V(*p) for p in q], 6)
        m.add(tube(S, [0.006, 0.004], 5), "#a8925a")
        if i % 3 != 2:
            m.add(tube(S[-5:], [0.012, 0.030, 0.034, 0.022, 0.006], 8), "#e8d6b0" if i % 3 == 0 else "#d8b48a")
        else:
            m.add(tube(S[-4:-1], [0.018, 0.020, 0.018], 8), "#6a4426")
    return prop(m)


def feeder():
    """The gumball machine: one coin, one handful of fish food. Children know."""
    m = Model("QFeeder")
    m.add(lathe([(0.001, 0), (0.19, 0), (0.195, 0.02), (0.17, 0.05), (0.05, 0.07), (0.04, 0.10), (0.04, 0.52), (0.07, 0.56), (0.001, 0.56)], 26), INK)
    m.add(lathe([(0.001, 0.55), (0.12, 0.55), (0.15, 0.58), (0.14, 0.78), (0.17, 0.84), (0.175, 0.86), (0.001, 0.86)], 28), RED)
    rng = np.random.default_rng(8)
    m.add(sphere((0, 0, 1.03), 0.185, 14, 22), "#dff2f6")
    cols = ("#ff8a3a", "#ffd84a", "#6ad07a", "#ff6a8a", "#5ab8f0", "#b07ae0")
    for i in range(120):
        z = 1 - 2 * (i + 0.5) / 120
        a = i * 2.39996
        if z > 0.35:
            continue
        r = 0.183
        m.add(sphere((r * math.sqrt(1 - z * z) * math.cos(a), r * math.sqrt(1 - z * z) * math.sin(a), 1.03 + r * z), 0.0265, 5, 7), cols[(i * 7) % 6])
    m.add(lathe([(0.001, 1.30), (0.03, 1.295), (0.04, 1.26), (0.10, 1.245), (0.13, 1.20), (0.115, 1.185), (0.001, 1.185)], 26), RED)
    m.add(sphere((0, 0, 1.31), 0.028, 7, 9), GOLD)
    plate(m, (0, 0.138, 0.70), 0, [(0.001, 0.018), (0.045, 0.016), (0.052, 0.0)], "#d8dee4", 20)
    box(m, (0, 0.166, 0.70), (0.034, 0.010, 0.009), STEEL2, 0.004, rot(0, 35, 0))
    box(m, (0, 0.142, 0.605), (0.045, 0.030, 0.028), "#d8dee4", 0.008)
    m.add(sphere((0.09, 0.115, 0.64), 0.016, 6, 8), "#ffd84a")
    return prop(m)


def cutout():
    """Put your face through the hole: a board to be photographed with."""
    m = Model("QCutout")
    F = [(x, z) for x, z in oval(-0.02, 0.66, 0.60, 0.33, 48)]
    m.add(board([(-0.50, 0.66), (-0.74, 1.00), (-0.98, 1.04), (-0.86, 0.68), (-0.98, 0.30), (-0.74, 0.36)], -0.012, 0.006), "#ffc04a")
    m.add(board([(-0.30, 0.90), (-0.36, 1.08), (-0.26, 1.13), (-0.05, 0.96)], -0.012, 0.004), "#ffc04a")
    m.add(board(F, -0.006, 0.014), "#ff9a34")
    m.add(board([(x, z) for x, z in [(0.52 * math.cos(t) - 0.02, 0.60 + 0.25 * math.sin(t)) for t in np.linspace(math.pi, 2 * math.pi, 24)]], 0.010, 0.018), "#ffd07a")
    m.add(board(oval(0.36, 0.74, 0.088, 0.088, 26), 0.010, 0.022), "#ffffff")
    m.add(board(oval(0.375, 0.745, 0.044, 0.044, 20), 0.018, 0.027), "#16161e")
    m.add(ring((0.50, 0.024, 0.60), 0.040, 0.012, 200, 340, 10, 6), "#c84a3a")
    m.add(board([(-0.10, 0.62), (-0.24, 0.52), (-0.30, 0.60), (-0.22, 0.72), (-0.08, 0.72)], 0.010, 0.026), "#ffc04a")
    # the diver: suit, arm, leg, belt, helmet with the hole
    m.add(board([(-0.20, 0.84), (-0.24, 1.10), (-0.19, 1.32), (0.0, 1.38), (0.16, 1.36), (0.29, 1.28), (0.32, 1.08), (0.27, 0.84)], -0.010, 0.010), "#2c4a6a")
    m.add(board([(0.24, 1.18), (0.50, 1.48), (0.60, 1.42), (0.34, 1.04)], -0.010, 0.018), "#2c4a6a")
    m.add(board(oval(0.57, 1.50, 0.070, 0.075, 18), -0.008, 0.024), "#f2c22e")
    m.add(board([(-0.04, 0.86), (0.16, 0.90), (0.24, 0.56), (0.32, 0.50), (0.28, 0.44), (0.10, 0.44)], 0.012, 0.030), "#2c4a6a")
    m.add(board([(0.10, 0.46), (0.30, 0.46), (0.44, 0.36), (0.40, 0.32), (0.10, 0.36)], 0.012, 0.034), "#f2c22e")
    m.add(board([(-0.235, 0.98), (-0.235, 1.04), (0.315, 1.04), (0.305, 0.98)], 0.008, 0.016), "#f2c22e")
    H = oval(0.05, 1.575, 0.143, 0.165, 36)
    m.add(board(oval(0.05, 1.575, 0.265, 0.275, 44), -0.012, 0.016, [H]), "#d8963a")
    m.add(board(oval(0.05, 1.575, 0.178, 0.200, 36), 0.012, 0.030, [oval(0.05, 1.575, 0.144, 0.166, 36)]), "#8a5a2a")
    for i in range(10):
        a = math.pi * 2 * i / 10 + 0.3
        m.add(sphere((0.05 + 0.222 * math.cos(a), 0.017, 1.575 + 0.238 * math.sin(a)), 0.015, 5, 7), "#f4d070")
    W = [(-0.62, 0.0), (0.62, 0.0)] + [(0.62 - 1.24 * i / 40, 0.30 + 0.035 * math.sin(i / 40 * 26)) for i in range(41)]
    m.add(board(W, 0.030, 0.052), "#48b0c8")
    m.add(tube([(0.61 - 1.22 * i / 40, 0.055, 0.245 + 0.030 * math.sin(i / 40 * 26 + 0.5)) for i in range(41)], 0.013, 6, 0.4, up=(0, 1, 0)), "#f4f6f0")
    for s in (-1, 1):
        box(m, (s * 0.36, -0.16, 0.03), (0.025, 0.19, 0.03), WOOD, 0.008)
        m.add(tube([(s * 0.36, -0.32, 0.05), (s * 0.36, -0.020, 0.72)], 0.016, 6), WOOD)
    return prop(m)


def neptune():
    """Neptune in marble (his trident was borrowed and never came back; he makes do with a mop)."""
    m = Model("QNeptune")
    def marble(P, N):
        k = np.abs(fbm(P * V(1, 1, 0.7), 3.0, 6, 4))
        return mix(full("#f2efe8", P), "#b8b8bc", sstep(0.05, 0.0, k) * 0.8)
    m.add(lathe([(0.001, 0), (0.33, 0), (0.34, 0.03), (0.33, 0.09), (0.29, 0.11), (0.27, 0.15), (0.27, 0.40), (0.30, 0.43), (0.31, 0.48), (0.001, 0.48)], 32), marble)
    box(m, (0, 0.272, 0.28), (0.12, 0.012, 0.045), GOLD, 0.004)
    b = Body()
    z0 = 0.48
    S = 1.0
    b.chain([(-0.10, 0, z0 + 0.05), (-0.11, 0.0, z0 + 0.42), (-0.08, 0, z0 + 0.74)], [0.075, 0.09, 0.115], 0.05)
    b.chain([(0.12, 0.05, z0 + 0.05), (0.13, 0.08, z0 + 0.40), (0.08, 0.02, z0 + 0.74)], [0.075, 0.088, 0.115], 0.05)
    b.chain([(0, 0, z0 + 0.76), (0, -0.01, z0 + 0.98), (0, 0, z0 + 1.20)], [0.185, 0.18, 0.20], 0.08)
    b.chain([(0, 0, z0 + 1.28), (0, 0.01, z0 + 1.42)], [0.08, 0.075], 0.05)
    b.chain([(0, 0.02, z0 + 1.55), (0, 0.02, z0 + 1.62)], [0.135, 0.13], 0.03)
    b.chain([(-0.20, 0, z0 + 1.24), (-0.34, 0.03, z0 + 1.05), (-0.36, 0.14, z0 + 1.26)], [0.075, 0.058, 0.05], 0.04)
    b.chain([(0.20, 0, z0 + 1.24), (0.32, -0.02, z0 + 1.0), (0.21, 0.13, z0 + 0.86)], [0.075, 0.058, 0.05], 0.04)
    b.chain([(0, 0.10, z0 + 1.50), (0, 0.15, z0 + 1.38), (0.01, 0.14, z0 + 1.22), (0.02, 0.17, z0 + 1.12)], [0.105, 0.105, 0.075, 0.03], 0.03)
    b.chain([(-0.12, 0.02, z0 + 0.10), (0.02, 0.06, z0 + 0.10), (0.16, 0.05, z0 + 0.06)], [0.05, 0.05, 0.05], 0.03)
    b.chain([(-0.10, 0.0, z0 + 0.035), (-0.12, 0.13, z0 + 0.025)], [0.06, 0.045], 0.03)
    b.chain([(0.12, 0.05, z0 + 0.035), (0.15, 0.19, z0 + 0.025)], [0.06, 0.045], 0.03)
    m.add(b.mesh(0.016, 5200, 1.0, 2), marble)
    # the cloth, the crown, the face, the mop
    A = np.linspace(-0.3, math.pi * 1.35, 26)
    for k in range(4):
        m.add(tube([(0.205 * math.cos(a) * (1 + 0.02 * k), 0.185 * math.sin(a) * (1 + 0.02 * k), z0 + 0.86 - 0.045 * k - 0.05 * a / 3) for a in A], 0.036, 8), marble)
    m.add(tube(spline([(-0.12, 0.17, z0 + 0.80), (-0.14, 0.19, z0 + 0.55), (-0.10, 0.17, z0 + 0.30)], 6), [0.055, 0.075, 0.05], 9), marble)
    for i in range(7):
        a = math.pi * 2 * i / 7 + 0.22
        m.add(cone((0.125 * math.cos(a), 0.02 + 0.125 * math.sin(a), z0 + 1.66), (0.155 * math.cos(a), 0.02 + 0.155 * math.sin(a), z0 + 1.80), 0.035, 7), GOLD)
    m.add(ring((0, 0.02, z0 + 1.665), 0.130, 0.020, 0, 360, 24, 8, rot(90, 0, 0)), GOLD)
    for s in (-1, 1):
        m.add(sphere((s * 0.052, 0.142, z0 + 1.60), (0.034, 0.022, 0.036), 8, 10), "#fbfaf6")
        m.add(tube([(s * 0.018, 0.158, z0 + 1.655), (s * 0.085, 0.140, z0 + 1.665)], 0.014, 6), marble)
        m.add(tube(spline([(0.0, 0.180, z0 + 1.52), (s * 0.06, 0.182, z0 + 1.525), (s * 0.12, 0.150, z0 + 1.48)], 4), [0.024, 0.024, 0.006], 7), marble)
    m.add(sphere((0, 0.172, z0 + 1.565), (0.030, 0.034, 0.036), 8, 10), marble)
    m.add(tube([(-0.36, 0.17, z0 + 0.02), (-0.36, 0.17, z0 + 1.62)], 0.018, 8), WOOD)
    rng = np.random.default_rng(3)
    for i in range(16):
        a = i * 2.4
        l = 0.05 + 0.055 * (i % 4) / 3
        m.add(tube(spline([(-0.36, 0.17, z0 + 1.66), (-0.36 + l * math.cos(a), 0.17 + l * math.sin(a), z0 + 1.69), (-0.36 + l * 1.7 * math.cos(a), 0.17 + l * 1.7 * math.sin(a), z0 + 1.52), (-0.36 + l * 1.6 * math.cos(a), 0.17 + l * 1.6 * math.sin(a), z0 + 1.42)], 4), 0.016, 6), "#f4ead2" if i % 3 else "#8ad0d8")
    return prop(m)


def flamingo():
    """A plastic flamingo that glows in the dark."""
    m = Model("QFlamingo")
    m.add(lathe([(0.001, 0), (0.19, 0), (0.195, 0.015), (0.17, 0.035), (0.001, 0.04)], 26), "#4f9a58")
    for s, k in ((-1, 0), (1, 1)):
        m.add(tube(spline([(s * 0.035, 0.0, 0.03), (s * 0.035, 0.03 * k, 0.38), (s * 0.04, -0.01, 0.62)], 5), 0.011, 7), "#e0708c")
        m.add(sphere((s * 0.035, 0.028 * k, 0.37), 0.02, 6, 8), "#e0708c")
    b = Body()
    b.chain([(0, 0.13, 0.74), (0, 0.0, 0.73), (0, -0.18, 0.80), (0, -0.29, 0.86)], [0.085, 0.135, 0.09, 0.025], 0.06)
    b.chain([(0, 0.15, 0.78), (0, 0.25, 0.92), (0, 0.17, 1.08), (0, 0.15, 1.20), (0, 0.22, 1.28)], [0.07, 0.045, 0.038, 0.038, 0.056], 0.05)
    m.add(b.mesh(0.014, 2200, 1.0, 2), lambda P, N: mix(full("#ff86a8", P), "#ffc2d2", sstep(0.72, 0.62, P[:, 2])), glow=0.42)
    for s in (-1, 1):
        m.add(sphere((s * 0.115, -0.04, 0.77), (0.03, 0.15, 0.075), 9, 12, rot(-12, 0, 0)), "#ff6f98", glow=0.35)
        m.add(sphere((s * 0.047, 0.245, 1.295), 0.014, 6, 8), "#16161e")
    m.add(tube(spline([(0, 0.265, 1.275), (0, 0.335, 1.255), (0, 0.355, 1.195)], 5), [0.032, 0.026, 0.008], 8), lambda P, N: mix(full("#fff4e0", P), INK, sstep(0.325, 0.335, P[:, 1])))
    return prop(m)


# ================================================================== on the wall
def _bassboard(m):
    m.add(xf(lathe([(0.001, 0.0), (0.98, 0.0), (1.0, 0.03), (0.94, 0.05), (0.001, 0.05)], 40), (0, 0, 0), AX, (0.36, 0.19, 1)), grain(WOOD, WOOD2, 7, 0))
    box(m, (0.0, 0.052, -0.135), (0.085, 0.007, 0.020), GOLD, 0.003)
    m.add(xf(lathe([(0.001, 0.02), (0.016, 0.018), (0.02, 0.0), (0.001, 0.0)], 12), (0.15, 0.047, -0.115), AX), RED, glow=0.4)


def _bassfish(m):
    fish(m, (0.0, 0.085, 0.015), 0.56, "#5a9a6a", belly="#f0ead0", R=rot(8, -6, 6))
    for i in range(6):
        m.add(sphere((-0.14 + 0.055 * i, 0.150 - 0.004 * abs(i - 2), 0.030 + 0.006 * i), 0.013, 5, 7), "#2f6a44")


def bass():
    """A singing bass on its board."""
    m = Model("QBass")
    _bassboard(m)
    _bassfish(m)
    return prop(m)


def bass_body():
    """What hangs still while he sings."""
    m = Model("QBass_Body")
    _bassboard(m)
    return prop(m)


def bass_part():
    m = Model("QBass_Part")
    _bassfish(m)
    return prop(m)


def fishclock():
    """A wall clock in the shape of a fish. Hands by the game (0.02, 0.055, 0)."""
    m = Model("QFishClock")
    m.add(xf(lathe([(0.001, 0.0), (0.96, 0.0), (1.0, 0.018), (0.93, 0.042), (0.001, 0.042)], 44), (0, 0, 0), AX, (0.30, 0.225, 1)), CORAL)
    for q in ([(-0.27, 0.02, 0.0), (-0.38, 0.02, 0.10), (-0.46, 0.02, 0.17)], [(-0.27, 0.02, 0.0), (-0.38, 0.02, -0.10), (-0.46, 0.02, -0.17)]):
        m.add(tube(spline([V(*p) for p in q], 5), [0.045, 0.065, 0.075, 0.02], 9, 0.28, up=(0, 1, 0)), "#f2905e")
    m.add(tube(spline([(-0.10, 0.02, 0.20), (0.02, 0.02, 0.30), (0.12, 0.02, 0.20)], 5), [0.02, 0.05, 0.02], 8, 0.4, up=(0, 1, 0)), "#f2905e")
    plate(m, (0.02, 0.036, 0.0), 0, [(0.001, 0.012), (0.158, 0.012), (0.163, 0.018), (0.175, 0.016), (0.18, 0.0)], "#f6c04a", 40)
    plate(m, (0.02, 0.0485, 0.0), 0, [(0.001, 0.0008), (0.156, 0.0008)], "#fffaf0", 40)
    for i in range(12):
        a = math.pi / 6 * i
        k = i % 3 == 0
        m.add(sphere((0.02 + 0.133 * math.sin(a), 0.0495, 0.133 * math.cos(a)), (0.010 if k else 0.006, 0.003, 0.010 if k else 0.006), 5, 8), INK)
    m.add(sphere((0.235, 0.050, 0.065), 0.036, 9, 12), "#ffffff")
    m.add(sphere((0.243, 0.078, 0.068), 0.018, 7, 9), "#16161e")
    m.add(ring((0.29, 0.035, -0.03), 0.024, 0.010, 0, 360, 12, 6), "#c84a4a")
    return prop(m)


def lifering():
    m = Model("QLifeRing")
    A = np.radians(np.linspace(0, 360, 49))
    def col(P, N):
        a = np.degrees(np.arctan2(P[:, 2], P[:, 0])) % 90
        return mix(full("#f8f6f0", P), RED, sstep(28, 31, a) * sstep(62, 59, a))
    m.add(tube([(0.27 * math.cos(a), 0.062, 0.27 * math.sin(a)) for a in A], 0.062, 14, 0.85, up=(0, 1, 0), cap=False), col)
    for k in range(4):
        t = math.radians(45 + 90 * k)
        o = V(0.27 * math.cos(t), 0.062, 0.27 * math.sin(t))
        R = rot(0, -math.degrees(t), 0)
        m.add(ring(tuple(o), 0.067, 0.010, 0, 360, 14, 6, R @ rot(90, 0, 0)), ROPE)
        t2 = math.radians(135 + 90 * k)
        p0, p1 = V(0.345 * math.cos(t), 0.062, 0.345 * math.sin(t)), V(0.345 * math.cos(t2), 0.062, 0.345 * math.sin(t2))
        mid = (p0 + p1) / 2
        mid = mid / np.linalg.norm(mid * V(1, 0, 1)) * 0.375
        mid[1] = 0.05
        m.add(tube(spline([p0, mid, p1], 7), 0.011, 6), ROPE)
    return prop(m)


def oars():
    """Two oars, crossed, and the name of the boat they are all that is left of."""
    m = Model("QOars")
    for s, c, y in ((1, TEAL, 0.030), (-1, CORAL, 0.072)):
        R = rot(0, s * 58, 0)
        T_ = lambda q: tuple(R @ V(*q) + V(0, y, 0))
        m.add(tube([T_((0, 0, -0.72)), T_((0, 0, 0.42))], [0.016, 0.021], 9), WOOD)
        m.add(tube([T_((0, 0, -0.86)), T_((0, 0, -0.72))], 0.022, 9), INK)
        m.add(tube([T_((0, 0, 0.36)), T_((0, 0, 0.46)), T_((0, 0, 0.62)), T_((0, 0, 0.80)), T_((0, 0, 0.88))], [0.022, 0.050, 0.082, 0.080, 0.045], 10, 0.24, up=(0, 1, 0)), lambda P, N, c=c, R=R: mix(full("#f6f0e0", P), c, sstep(0.60, 0.61, (P @ R)[:, 2])))
    box(m, (0, 0.105, 0), (0.24, 0.016, 0.062), grain(WOOD2, "#4a2e1c", 7, 0), 0.008)
    box(m, (0, 0.122, 0), (0.205, 0.004, 0.040), "#f4ead2", 0.003)
    for i, w in enumerate((0.020, 0.030, 0.014, 0.026, 0.020, 0.030)):
        box(m, (-0.155 + 0.062 * i, 0.127, 0), (w * 0.72, 0.002, 0.016), NAVY2, 0.0015)
    m.add(ring((0, 0.088, 0.02), 0.09, 0.012, 0, 360, 20, 6), ROPE)
    return prop(m)


def porthole():
    """A porthole with a view of the sea that shouldn't be there."""
    m = Model("QPorthole")
    B = "#d89a3c"
    plate(m, (0, 0, 0), 0, [(0.225, 0.0), (0.33, 0.0), (0.335, 0.03), (0.32, 0.055), (0.255, 0.060), (0.235, 0.050), (0.225, 0.010)], B, 44)
    def sea(P, N):
        z = P[:, 2] / 0.23
        C = mix(full("#0f4a78", P), "#58c8e0", sstep(-0.8, 0.9, z))
        k = np.sin(P[:, 0] * 30 + P[:, 2] * 12) * 0.5 + 0.5
        C = mix(C, "#c8f4f8", sstep(0.75, 0.95, k) * sstep(-0.1, 0.9, z) * 0.6)
        return mix(C, "#e0c890", sstep(-0.62, -0.68, z + 0.08 * np.sin(P[:, 0] * 14)))
    A, Rr = np.linspace(0, 2 * np.pi, 41)[:-1], np.linspace(0, 0.236, 12)
    P = np.array([(r * math.cos(a), 0.012, r * math.sin(a)) for r in Rr for a in A])
    T = grid_tris(len(Rr), len(A), True)
    N = np.tile(V(0, 1, 0), (len(P), 1))
    m.add((P, _fix(P, T, N), N), sea, glow=0.35)
    fish(m, (0.05, 0.030, 0.04), 0.17, "#ff9a3a", R=rot(0, 0, 0), fine=300)
    fish(m, (-0.10, 0.024, -0.07), 0.10, "#ffe05a", R=rot(0, 0, 180), fine=200, mouth=False)
    for x, h in ((-0.15, 0.10), (-0.11, 0.07), (0.14, 0.12), (0.17, 0.07)):
        m.add(tube(spline([(x, 0.02, -0.17), (x + 0.015, 0.025, -0.17 + h * 0.5), (x - 0.008, 0.022, -0.17 + h)], 4), [0.011, 0.009, 0.003], 6), "#3a9a5a")
    for i in range(8):
        a = math.pi / 4 * i + 0.39
        m.add(xf(lathe([(0.001, 0.018), (0.015, 0.014), (0.018, 0.0), (0.001, 0.0)], 10), (0.292 * math.cos(a), 0.054, 0.292 * math.sin(a)), AX), "#f0c870")
    box(m, (0.352, 0.03, 0), (0.030, 0.026, 0.055), B, 0.008)
    m.add(tube([(-0.345, 0.055, -0.03), (-0.345, 0.085, 0.0), (-0.345, 0.055, 0.03)], 0.014, 7), B)
    return prop(m)


def net():
    """A fishing net with everything that got stuck in it."""
    m = Model("QNet")
    def at(u, v):
        x = (u - 0.5) * 1.62 * (1 - 0.16 * v)
        z = 0.42 - v * (0.84 - 0.30 * abs(2 * u - 1) ** 1.6) - 0.17 * math.sin(math.pi * ((u * 2) % 1)) * (1 - v) * 0.9
        y = 0.018 + 0.030 * math.sin(math.pi * v) * (0.6 + 0.4 * math.sin(u * 9))
        return V(x, y, z)
    nu, nv = 17, 9
    for k in range(-nv, nu + 1):
        a = [at((k + j) / nu, j / nv) for j in range(nv + 1) if 0 <= k + j <= nu]
        b = [at((nu - k - j) / nu, j / nv) for j in range(nv + 1) if 0 <= nu - k - j <= nu]
        for q in (a, b):
            if len(q) > 1:
                m.add(tube(q, 0.0052, 4), "#b89a66")
    m.add(tube([at(t, 0) for t in np.linspace(0, 1, 33)], 0.013, 7), ROPE)
    m.add(tube([at(t, 1) for t in np.linspace(0, 1, 25)], 0.010, 6), ROPE)
    for t in (0.0, 0.5, 1.0):
        p = at(t, 0)
        m.add(xf(lathe([(0.001, 0.05), (0.02, 0.045), (0.022, 0.0), (0.001, 0.0)], 10), (p[0], 0, p[2]), AX), WOOD2)
    for u, v, c, r in ((0.18, 0.62, "#4ab8a0", 0.070), (0.80, 0.55, "#e8a03a", 0.060), (0.62, 0.86, "#5a9ad8", 0.050)):
        p = at(u, v)
        m.add(sphere((p[0], 0.07, p[2]), r, 12, 16), c)
        for R in (np.eye(3), rot(0, 0, 90)):
            m.add(ring((p[0], 0.07, p[2]), r * 1.03, 0.005, 0, 360, 18, 5, R), "#8a6e42")
    for u, v, c, r, a in ((0.40, 0.52, CORAL, 0.10, 12), (0.66, 0.34, "#f2b23a", 0.075, -20), (0.30, 0.22, "#d86a8a", 0.055, 30)):
        p = at(u, v)
        m.add(star((p[0], 0.040, p[2]), r, 0.035, R=rot(0, a, 0)), c)
    p = at(0.90, 0.80)
    fish(m, (p[0] - 0.05, 0.060, p[2] + 0.02), 0.20, "#8ab8d8", R=rot(0, 25, 0), fine=300)
    p = at(0.50, 0.80)
    m.add(tube(spline([V(p[0] + 0.05 * math.cos(a) * (1 - a / 9), 0.055, p[2] + 0.05 * math.sin(a) * (1 - a / 9)) for a in np.linspace(0, 8, 14)], 2), [0.010, 0.022, 0.030], 8), "#f0dcc0")
    return prop(m)


def flags():
    """Signal flags on a line, 2.4 m. They spell FISH, more or less."""
    m = Model("QFlags")
    X = np.linspace(-1.2, 1.2, 41)
    sag = lambda x: 0.13 * ((x / 1.2) ** 2 - 1)
    m.add(tube([(x, 0.012, 0.13 + sag(x)) for x in X], 0.007, 6), ROPE)
    for s in (-1, 1):
        m.add(sphere((s * 1.2, 0.012, 0.13), 0.018, 6, 8), WOOD2)
    pal = [(RED, "#ffffff"), (NAVY2, "#f2c22e"), ("#ffffff", RED), (TEAL, "#ffffff"), ("#f2c22e", NAVY2), (CORAL, "#f4ead2"), (NAVY2, "#ffffff"), ("#5aa04a", "#f2c22e"), (RED, "#f2c22e")]
    for i, (a, b) in enumerate(pal):
        x0 = -1.08 + 0.27 * i
        z0 = 0.125 + sag(x0)
        t = math.degrees(math.atan(0.13 * 2 * x0 / 1.44))
        R = rot(0, -t, 0) @ rot(6, 0, 0)
        P, T = [], []
        for u in range(9):
            for v in range(9):
                P.append((-0.095 + 0.19 * u / 8, 0.010 + 0.010 * math.sin(u * 0.9 + i) * v / 8, -0.21 * v / 8))
        T = grid_tris(9, 9)
        P = np.array(P)
        N = np.tile(V(0, 1, 0), (81, 1))
        P2 = np.vstack([P, P - V(0, 0.004, 0)])
        N2 = np.vstack([N, -N])
        T2 = np.vstack([T, T[:, ::-1] + 81])
        k = i % 5
        def col(p, n, a=a, b=b, k=k, o=V(x0, 0.0, z0), R=R):
            q = (p - o) @ R
            u, v = q[:, 0] / 0.095, (q[:, 2] + 0.105) / 0.105
            f = {0: np.abs(u) + np.abs(v) < 0.72, 1: (np.abs(u) < 0.30) | (np.abs(v) < 0.30), 2: np.abs(v) < 0.36, 3: np.hypot(u, v) < 0.55, 4: u > 0}[k]
            return mix(full(a, p), b, f * 1.0)
        m.add(xf((P2, _fix(P2, T2, N2), N2), (x0, 0.0, z0), R), col)
    return prop(m)


def lightsline():
    """A string of paper-lantern fish, lit. 2.4 m."""
    m = Model("QLights")
    X = np.linspace(-1.2, 1.2, 41)
    sag = lambda x: 0.10 * math.cos(x / 1.2 * math.pi * 2) - 0.02
    m.add(tube([(x, 0.03, 0.09 + sag(x)) for x in X], 0.006, 6), INK)
    cols = ("#ffb03a", "#ff6f7a", "#ffe05a", "#6ad0c0", "#ff9a4a", "#8ab8ff", "#ffd050")
    for i in range(7):
        x = -1.02 + 0.34 * i
        z = 0.09 + sag(x)
        m.add(tube([(x, 0.03, z), (x, 0.045, z - 0.05)], 0.006, 5), INK)
        m.add(sphere((x, 0.05, z - 0.115), (0.075, 0.045, 0.060), 11, 16), cols[i], glow=0.62)
        m.add(cone((x - 0.065, 0.05, z - 0.115), (x - 0.125, 0.05, z - 0.075), 0.026, 6), cols[i], glow=0.5)
        m.add(cone((x - 0.065, 0.05, z - 0.115), (x - 0.125, 0.05, z - 0.155), 0.026, 6), cols[i], glow=0.5)
        m.add(sphere((x + 0.040, 0.088, z - 0.100), 0.013, 6, 8), "#ffffff")
        m.add(sphere((x + 0.043, 0.098, z - 0.099), 0.007, 5, 6), "#16161e")
    return prop(m)


def neon(m, pts, col, r=0.013, y=0.045, n=7):
    S = spline([V(p[0], y, p[1]) for p in pts], n) if len(pts) > 2 else [V(p[0], y, p[1]) for p in pts]
    m.add(tube(S, r, 8), col, glow=0.92)
    for q in (S[0], S[-1]):
        m.add(tube([tuple(q), (q[0], 0.012, q[2])], 0.006, 5), INK)


def neonfish():
    """FRESH, says the neon fish."""
    m = Model("QNeonFish")
    box(m, (0, 0.008, 0), (0.47, 0.008, 0.27), "#1c1e28", 0.006)
    neon(m, [(-0.20, -0.02), (-0.06, 0.13), (0.14, 0.14), (0.31, 0.02), (0.14, -0.13), (-0.06, -0.12), (-0.20, 0.03), (-0.38, 0.14), (-0.33, 0.0), (-0.38, -0.12), (-0.20, -0.02)], "#ff8a3a")
    neon(m, [(-0.02, 0.145), (0.05, 0.215), (0.13, 0.15)], "#ff8a3a")
    neon(m, [(0.09, 0.09), (0.05, 0.02), (0.09, -0.08)], "#ff5a8a", 0.010)
    neon(m, [(0.205 + 0.026 * math.cos(a), 0.045 + 0.026 * math.sin(a)) for a in np.linspace(0, 6.2, 9)], "#e8fbff", 0.009, n=3)
    for x, z, r in ((0.36, 0.09, 0.024), (0.40, 0.16, 0.018), (0.365, 0.215, 0.012)):
        neon(m, [(x + r * math.cos(a), z + r * math.sin(a)) for a in np.linspace(0, 6.2, 8)], "#4ad8ff", 0.007, n=2)
    return prop(m)


def neonwave():
    m = Model("QNeonWave")
    box(m, (0, 0.008, 0), (0.55, 0.008, 0.23), "#1c1e28", 0.006)
    neon(m, [(-0.50, -0.08), (-0.34, -0.06), (-0.20, 0.06), (-0.06, 0.16), (0.09, 0.15), (0.15, 0.06), (0.09, 0.02), (0.05, 0.07), (0.09, 0.10)], "#3ac8ff", 0.014)
    neon(m, [(0.06, -0.03), (0.16, -0.08), (0.28, -0.06), (0.38, 0.03), (0.47, 0.02), (0.47, -0.05), (0.42, -0.03)], "#3ac8ff", 0.014)
    neon(m, [(-0.50, -0.15), (-0.30, -0.13), (-0.10, -0.16), (0.10, -0.13), (0.30, -0.16), (0.50, -0.14)], "#8a6aff", 0.012)
    neon(m, [(0.34 + 0.05 * math.cos(a), 0.145 + 0.05 * math.sin(a)) for a in np.linspace(0, 6.2, 10)], "#ffd84a", 0.012, n=3)
    return prop(m)


def shelfof(m, w, z=0.0, d=0.17):
    box(m, (0, d / 2, z), (w, d / 2, 0.018), grain(WOOD, WOOD2, 7, 0), 0.006)
    for s in (-1, 1):
        m.add(loop([(s * (w - 0.10), 0.012, z - 0.13), (s * (w - 0.10), 0.03, z - 0.10), (s * (w - 0.10), 0.10, z - 0.035), (s * (w - 0.10), d - 0.03, z - 0.022)], 0.010, 6), INK)


def trinkets():
    """A shelf of things nobody may touch: ship in a bottle, a duck, a cup, a shell."""
    m = Model("QTrinkets")
    shelfof(m, 0.50, -0.14)
    z = -0.122
    # the ship in its bottle
    for x in (-0.36, -0.22):
        box(m, (x, 0.085, z + 0.012), (0.012, 0.045, 0.012), WOOD2, 0.004)
    m.add(xf(lathe([(0.001, -0.13), (0.045, -0.128), (0.058, -0.10), (0.058, 0.05), (0.040, 0.085), (0.018, 0.10), (0.018, 0.14), (0.022, 0.15), (0.001, 0.15)], 22), (-0.29, 0.085, z + 0.080), rot(0, 90, 0)), "#b8dcd8")
    m.add(xf(lathe([(0.001, 0.0), (0.016, 0.0), (0.014, 0.03), (0.001, 0.03)], 10), (-0.143, 0.085, z + 0.080), rot(0, 90, 0)), "#b8864a")
    m.add(tube([(-0.36, 0.140, z + 0.060), (-0.32, 0.146, z + 0.053), (-0.26, 0.146, z + 0.053), (-0.22, 0.140, z + 0.066)], [0.006, 0.012, 0.012, 0.005], 6), WOOD2)
    for x, h in ((-0.32, 0.040), (-0.28, 0.048), (-0.25, 0.034)):
        box(m, (x, 0.147, z + 0.066 + h * 0.5), (0.011, 0.002, h * 0.40), "#fbf6e8", 0.0015)
    # a duck, a cup for third place, a shell, a small globe
    m.add(sphere((-0.02, 0.085, z + 0.045), (0.056, 0.042, 0.042), 10, 14), "#ffd43a")
    m.add(sphere((0.022, 0.085, z + 0.100), 0.032, 9, 12), "#ffd43a")
    m.add(cone((0.045, 0.085, z + 0.096), (0.078, 0.085, z + 0.092), 0.015, 7), "#ff8a2a")
    m.add(sphere((0.034, 0.113, z + 0.108), 0.006, 5, 6), INK)
    m.add(lathe([(0.001, z), (0.032, z), (0.032, z + 0.022), (0.010, z + 0.030), (0.010, z + 0.060), (0.038, z + 0.082), (0.046, z + 0.135), (0.040, z + 0.135), (0.001, z + 0.09)], 18, (0.18, 0.085, 0)), "#c88a4a")
    for s in (-1, 1):
        m.add(ring((0.18 + s * 0.046, 0.085, z + 0.108), 0.022, 0.006, 0, 360, 10, 5), "#c88a4a")
    m.add(tube(spline([V(0.36 + 0.055 * math.cos(a) * (1 - a / 11), 0.085, z + 0.055 + 0.055 * math.sin(a) * (1 - a / 11)) for a in np.linspace(-1.5, 8, 16)], 2), [0.012, 0.024, 0.034], 9), lambda P, N: mix(full("#f4dcc0", P), "#d88a6a", sstep(0.2, 0.8, np.sin(P[:, 0] * 160 + P[:, 2] * 90))))
    return prop(m)


def books():
    """A shelf with the five books everybody pretends to have read."""
    m = Model("QBooks")
    shelfof(m, 0.42, -0.15)
    x, z = -0.36, -0.132
    rng = np.random.default_rng(5)
    for i, c in enumerate((RED, NAVY2, "#e0a83a", TEAL, "#7a4a8a", CREAM, "#4f8a4a", CORAL)):
        w, h = rng.uniform(0.016, 0.026), rng.uniform(0.095, 0.130)
        lean = 0 if i < 6 else 12
        x += w
        box(m, (x + (0.02 if lean else 0), 0.085, z + h), (w * 0.94, 0.062, h), c, 0.004, rot(0, lean, 0))
        box(m, (x + (0.02 if lean else 0), 0.149, z + h * 1.35), (w * 0.60, 0.0015, h * 0.12), "#f6e8c0", 0.001, rot(0, lean, 0))
        x += w + 0.002
    # a trailing plant and a small bowl with nobody in it
    m.add(lathe([(0.001, z), (0.045, z), (0.060, z + 0.085), (0.052, z + 0.085), (0.001, z + 0.07)], 16, (0.29, 0.085, 0)), "#f2efe6")
    for i in range(16):
        a = i * 2.4
        l = 0.05 + 0.02 * (i % 3)
        dn = 0.10 + 0.13 * ((i * 5) % 7) / 7 if math.sin(a) > -0.2 else 0.02
        p = [(0.29, 0.085, z + 0.08), (0.29 + l * math.cos(a), 0.085 + l * max(-0.6, math.sin(a)), z + 0.115), (0.29 + l * 1.5 * math.cos(a), 0.095 + l * 1.5 * max(-0.2, math.sin(a)), z + 0.10 - dn)]
        S = spline([V(*q) for q in p], 4)
        m.add(tube(S, 0.003, 4), "#4a8a3e")
        for j in range(2, len(S), 2):
            d = V(math.cos(a + j), 0.4, -0.5)
            m.add(leaf([tuple(S[j]), tuple(S[j] + d * 0.022), tuple(S[j] + d * 0.044)], 0.017, 0.0015, nu=5), "#58a44a" if (i + j) % 2 else "#3f8a42")
    m.add(sphere((0.12, 0.09, z + 0.058), 0.058, 12, 16), "#cfe8ee")
    m.add(ring((0.12, 0.09, z + 0.108), 0.032, 0.006, 0, 360, 16, 5, rot(90, 0, 0)), "#e8f6fa")
    return prop(m)


def shells():
    """The shell collection, pinned in a case and labelled wrong."""
    m = Model("QShells")
    box(m, (0, 0.012, 0), (0.33, 0.012, 0.25), "#f4ecd8", 0.003)
    for q, h in (((0, 0.03, 0.262), (0.355, 0.03, 0.022)), ((0, 0.03, -0.262), (0.355, 0.03, 0.022)), ((0.338, 0.03, 0), (0.022, 0.03, 0.245)), ((-0.338, 0.03, 0), (0.022, 0.03, 0.245))):
        box(m, q, h, WOOD2, 0.006)
    cols = [("#f2a0a0", "#fff0e0"), ("#e8b86a", "#fff4d8"), ("#a8c8d8", "#f4fafc"), ("#d88a6a", "#fbe8d0"), ("#c8a0d8", "#f8f0fc"), ("#f4d0a0", "#ffffff")]
    for i in range(6):
        x, z = -0.20 + 0.20 * (i % 3), 0.115 - 0.205 * (i // 3)
        a, b = cols[i]
        if i in (0, 2, 4):  # a scallop
            P, T = [(x, 0.030, z - 0.052)], []
            for k in range(25):
                t = math.radians(18 + 144 * k / 24)
                r = 0.105 * (1 + 0.035 * math.cos(k * math.pi))
                P.append((x + r * math.cos(t) * 0.80, 0.030 + 0.006 * math.cos(k * math.pi), z - 0.052 + r * math.sin(t)))
                P.append((x + 0.55 * r * math.cos(t) * 0.80, 0.056 + 0.005 * math.cos(k * math.pi), z - 0.052 + 0.55 * r * math.sin(t)))
            for k in range(24):
                o, n_, o2, n2 = 1 + 2 * k, 2 + 2 * k, 3 + 2 * k, 4 + 2 * k
                T += [(0, n_, n2), (n_, o, o2), (n_, o2, n2)]
            P, T = np.array(P), np.array(T, np.int32)
            N = np.tile(V(0, 1, 0.1), (len(P), 1))
            T = _fix(P, T, N)
            N = normals(P, T)
            m.add((P, T, N), lambda p, n, a=a, b=b, x=x, z=z: mix(full(a, p), b, sstep(0.2, 0.8, np.sin(np.hypot(p[:, 0] - x, p[:, 2] - z + 0.052) * 150) * 0.5 + 0.5)))
        elif i == 5:
            m.add(star((x, 0.026, z), 0.062, 0.03), CORAL)
        else:
            m.add(tube(spline([V(x + 0.045 * math.cos(q) * (1 - q / 11), 0.045, z + 0.045 * math.sin(q) * (1 - q / 11)) for q in np.linspace(-1.2, 8, 16)], 2), [0.010, 0.020, 0.028], 9), a)
        box(m, (x, 0.0255, z - 0.080), (0.045, 0.0015, 0.009), "#c8b890", 0.001)
    return prop(m)


def cork():
    """The notice board: nobody has ever taken a note down."""
    m = Model("QCork")
    box(m, (0, 0.012, 0), (0.44, 0.012, 0.29), lambda P, N: mix(full("#c8965a", P), "#a87844", sstep(0.0, 0.5, fbm(P, 40, 2))), 0.003)
    for q, h in (((0, 0.018, 0.30), (0.46, 0.018, 0.018)), ((0, 0.018, -0.30), (0.46, 0.018, 0.018)), ((0.45, 0.018, 0), (0.018, 0.018, 0.29)), ((-0.45, 0.018, 0), (0.018, 0.018, 0.29))):
        box(m, q, h, WOOD2, 0.006)
    rng = np.random.default_rng(6)
    for i, (x, z, w, h, a, c) in enumerate(((-0.32, 0.13, 0.070, 0.085, 4, "#ffffff"), (-0.33, -0.12, 0.060, 0.060, -6, "#ffe87a"), (-0.18, -0.15, 0.065, 0.065, 5, "#9ae0c8"), (0.02, 0.15, 0.095, 0.070, -3, "#fbf4e0"), (0.05, -0.13, 0.085, 0.105, 3, "#ffffff"),
                                               (0.24, 0.13, 0.060, 0.060, 7, "#ffb0c0"), (0.36, 0.14, 0.045, 0.080, -5, "#bcd8f8"), (0.29, -0.12, 0.100, 0.080, -4, "#fbf4e0"), (-0.16, 0.10, 0.055, 0.075, 6, "#ffd8a0"))):
        R = rot(0, a, 0)
        box(m, (x, 0.0265 + 0.0006 * i, z), (w, 0.0012, h), c, 0.001, R)
        for k in range(3):
            q = V(x, 0.0290 + 0.0006 * i, z) + R @ V(-w * 0.12 * (k % 2), 0, h * (0.35 - 0.32 * k))
            box(m, tuple(q), (w * (0.68 - 0.14 * (k % 2)), 0.0006, 0.0035), "#5a6a7a" if i % 2 else "#b0483a", 0.0004, R)
        m.add(sphere(tuple(V(x, 0.036, z) + R @ V(0, 0, h * 0.82)), 0.010, 6, 8), (RED, TEAL, "#f2c22e")[i % 3])
    m.add(loop([(-0.32, 0.038, 0.20), (-0.15, 0.036, 0.12), (0.02, 0.038, 0.207), (0.18, 0.036, 0.12), (0.29, 0.038, -0.055)], 0.0028, 4), RED)
    fish(m, (0.02, 0.040, 0.135), 0.075, "#ff9a3a", fine=200, mouth=False)
    return prop(m)


def hooks():
    """Hooks with a towel, fins, a mask and a snorkel."""
    m = Model("QHooks")
    box(m, (0, 0.014, 0.28), (0.52, 0.014, 0.050), grain(WOOD, WOOD2, 7, 0), 0.006)
    for i in range(5):
        x = -0.42 + 0.21 * i
        m.add(loop([(x, 0.028, 0.285), (x, 0.065, 0.275), (x, 0.085, 0.295), (x, 0.088, 0.325)], 0.0085, 7), GOLD)
        m.add(sphere((x, 0.088, 0.330), 0.013, 6, 8), GOLD)
    # the towel hangs double
    P, T = [], []
    for v in range(15):
        for u in range(13):
            s = u / 12
            P.append((-0.42 + (s - 0.5) * (0.10 + 0.16 * min(1, v / 5)), 0.055 + 0.022 * math.sin(s * 14) * min(1, v / 4) + 0.018, 0.30 - 0.040 * v))
    P = np.array(P)
    T = grid_tris(15, 13)
    N = normals(P, T)
    if N[:, 1].sum() < 0:
        T, N = T[:, ::-1].copy(), -N
    P2, N2, T2 = np.vstack([P, P - V(0, 0.008, 0)]), np.vstack([N, -N]), np.vstack([T, T[:, ::-1] + len(P)])
    m.add((P2, T2, N2), lambda p, n: mix(full("#f6f0e0", p), "#3aa0b8", (np.sin(p[:, 2] * 55) > 0.1) * 1.0))
    # two fins on one strap
    for k, x in enumerate((-0.262, -0.158)):
        R = rot(0, 5 - 10 * k, 0)
        o = V(x, 0.072, 0.285)
        q = lambda dx, dz, dy=0.0: tuple(o + R @ V(dx, dy, dz))
        c = "#f2a02e"
        m.add(ring(q(0, -0.028), 0.024, 0.006, 0, 360, 12, 5), INK)
        m.add(tube([q(0, -0.05), q(0, -0.09), q(0, -0.17), q(0, -0.20)], [0.026, 0.034, 0.038, 0.030], 10, 0.75, up=(0, 1, 0)), INK)
        m.add(tube([q(0, -0.17), q(0, -0.24), q(0, -0.42), q(0, -0.47)], [0.036, 0.040, 0.062, 0.058], 10, 0.22, up=(0, 1, 0)), c)
        for s in (-0.030, 0.0, 0.030):
            m.add(tube([q(s * 0.8, -0.20, 0.010), q(s * 1.35, -0.45, 0.014)], 0.0055, 5), "#c8701a")
    # mask and snorkel
    q = V(0.0, 0.085, 0.17)
    m.add(xf(rbox((0, 0, 0), (0.085, 0.022, 0.048), 0.020), tuple(q)), INK)
    for s in (-1, 1):
        m.add(xf(rbox((0, 0, 0), (0.034, 0.006, 0.032), 0.010), tuple(q + V(s * 0.040, 0.020, 0.002))), "#7ad0e8")
        m.add(loop([tuple(q + V(s * 0.083, 0, 0)), (s * 0.045, 0.085, 0.28), (0, 0.082, 0.312)], 0.006, 5), INK)
    m.add(loop([(0.21, 0.075, 0.33), (0.215, 0.075, 0.10), (0.225, 0.080, -0.04), (0.255, 0.085, -0.085), (0.30, 0.085, -0.06), (0.30, 0.085, -0.03)], 0.014, 9), CORAL)
    m.add(tube([(0.21, 0.075, 0.30), (0.21, 0.075, 0.345)], 0.017, 9), "#ffe05a")
    # a whistle and somebody's keys
    m.add(loop([(0.42, 0.075, 0.30), (0.39, 0.070, 0.18), (0.42, 0.072, 0.10), (0.45, 0.070, 0.18), (0.42, 0.075, 0.30)], 0.004, 5), RED)
    m.add(sphere((0.42, 0.075, 0.075), (0.028, 0.016, 0.020), 8, 10), "#f2c22e")
    return prop(m)


def plates():
    """Three plates from three holidays."""
    m = Model("QPlates")
    for i, (x, z, r, a, b) in enumerate(((-0.27, -0.02, 0.135, "#2c5a9c", "#f6f4ec"), (0.04, 0.10, 0.160, "#c84a3a", "#fbf2dc"), (0.33, -0.05, 0.125, "#2a8a7a", "#f2f8f0"))):
        prof = [(0.001, 0.016), (r * 0.55, 0.014), (r * 0.66, 0.018), (r * 0.97, 0.034), (r, 0.032), (r * 0.70, 0.004), (0.001, 0.002)]
        fine = [(p0[0] + (p1[0] - p0[0]) * k / 4, p0[1] + (p1[1] - p0[1]) * k / 4) for p0, p1 in zip(prof[:-1], prof[1:]) for k in range(4)] + [prof[-1]]
        def col(P, N, x=x, z=z, r=r, a=a, b=b, i=i):
            u, v = (P[:, 0] - x) / r, (P[:, 2] - z) / r
            d, t = np.hypot(u, v), np.arctan2(v, u)
            C = full(b, P)
            C = mix(C, a, sstep(0.035, 0.02, np.abs(d - 0.93)))
            C = mix(C, a, sstep(0.10, 0.05, np.abs(d - 0.80 - 0.03 * np.sin(t * 12))) * (np.sin(t * 12) > -0.2))
            return C
        m.add(xf(lathe(fine, 48), (x, 0.0, z), AX), col)
        painted(m, lambda u, v, x=x, z=z: (V(x + u, 0.0195, z + v), V(0, 1, 0)), [(0.0, 0.0, r * 0.95, 1)], a)
    return prop(m)


def cuckoo():
    """The cuckoo has the day off. Hands by the game (0, 0.118, 0.02)."""
    m = Model("QCuckoo")
    W = grain("#8a5a34", "#6a4226", 9)
    box(m, (0, 0.055, 0.0), (0.150, 0.055, 0.165), W, 0.008)
    for s in (-1, 1):
        R = rot(0, s * 40, 0)
        box(m, tuple(V(s * 0.095, 0.070, 0.225)), (0.148, 0.082, 0.014), "#a8433a", 0.005, R)
    P = np.array([(-0.15, 0.108, 0.16), (0.15, 0.108, 0.16), (0, 0.108, 0.29), (-0.15, 0.0, 0.16), (0.15, 0.0, 0.16), (0, 0.0, 0.29)])
    T = np.array([(0, 1, 2), (5, 4, 3)], np.int32)
    N = np.array([(0, 1, 0)] * 3 + [(0, -1, 0)] * 3, float)
    m.add((P, _fix(P, T, N), N), "#7a4e2c")
    plate(m, (0, 0.108, 0.02), 0, [(0.001, 0.008), (0.088, 0.008), (0.092, 0.012), (0.100, 0.010), (0.102, 0.0)], "#5a3420", 30)
    plate(m, (0, 0.1165, 0.02), 0, [(0.001, 0.0008), (0.086, 0.0008)], "#fbf4e0", 30)
    for i in range(12):
        a = math.pi / 6 * i
        box(m, (0.073 * math.sin(a), 0.1185, 0.02 + 0.073 * math.cos(a)), (0.0032, 0.0012, 0.009 if i % 3 == 0 else 0.005), INK, 0.001, rot(0, math.degrees(a), 0))
    box(m, (0, 0.108, 0.180), (0.040, 0.004, 0.034), "#2a1a14", 0.003)
    m.add(tube([(0, 0.10, 0.170), (0, 0.165, 0.172)], 0.007, 6), GOLD)
    fish(m, (0.0, 0.185, 0.185), 0.095, "#ff9a3a", R=rot(0, 0, 62), fine=300)
    for x, z, a in ((-0.13, 0.13, 30), (0.13, 0.13, -30), (-0.14, -0.13, 140), (0.14, -0.13, -140), (0, -0.18, 180)):
        for t in (-28, 0, 28):
            d = rot(0, a + t, 0) @ V(0, 0, 1)
            o = V(x, 0.112, z)
            m.add(leaf([tuple(o), tuple(o + d * 0.028 + V(0, 0.010, 0)), tuple(o + d * 0.056)], 0.015, 0.003, up=(0, 1, 0), nu=5), "#5a8a44")
    for s, l in ((-1, 0.30), (1, 0.38)):
        m.add(tube([(s * 0.055, 0.055, -0.165), (s * 0.055, 0.055, -0.165 - l + 0.09)], 0.0035, 4), GOLD)
        m.add(sphere((s * 0.055, 0.055, -0.165 - l + 0.045), (0.020, 0.020, 0.052), 9, 10), "#6a4a30")
    m.add(tube([(0, 0.030, -0.165), (0, 0.030, -0.33)], 0.0045, 5), GOLD)
    plate(m, (0, 0.024, -0.35), 0, [(0.001, 0.012), (0.030, 0.010), (0.034, 0.0)], GOLD, 18)
    return prop(m)


def sconce():
    """A lamp in a scallop."""
    m = Model("QSconce")
    plate(m, (0, 0, -0.08), 0, [(0.001, 0.020), (0.045, 0.018), (0.050, 0.0)], GOLD, 20)
    m.add(loop([(0, 0.018, -0.08), (0, 0.075, -0.10), (0, 0.095, -0.05)], 0.010, 7), GOLD)
    P, T = [], []
    nu, nv = 9, 33
    for i in range(nu):
        u = i / (nu - 1)
        for k in range(nv):
            t = math.radians(12 + 156 * k / (nv - 1))
            r = 0.03 + 0.185 * u * (1 + 0.03 * math.cos(k * math.pi / 2))
            y = 0.055 + 0.105 * math.sin(math.pi * 0.5 * (1 - u) + 0.25) * math.sin(t) ** 0.5 * 0.9 + 0.006 * math.cos(k * math.pi / 2)
            P.append((r * math.cos(t), y, -0.085 + r * math.sin(t)))
    P = np.array(P)
    T = grid_tris(nu, nv)
    N = np.tile(V(0, 1, 0.15), (len(P), 1))
    T = _fix(P, T, N)
    N = normals(P, T)
    Q = np.vstack([P, P - V(0, 0.010, 0)])
    m.add((Q, np.vstack([T, T[:, ::-1] + len(P)]), np.vstack([N, -N])), lambda p, n: mix(full("#ffe0a8", p), "#ffb878", sstep(0.02, 0.17, np.hypot(p[:, 0], p[:, 2] + 0.085))), glow=0.62)
    return prop(m)


def fern():
    """A fern in a net of string, on a hook."""
    m = Model("QFern")
    m.add(loop([(0, 0.0, 0.42), (0, 0.10, 0.44), (0, 0.17, 0.43), (0, 0.18, 0.39)], 0.011, 7), INK)
    plate(m, (0, 0, 0.42), 0, [(0.001, 0.014), (0.026, 0.012), (0.03, 0.0)], INK, 14)
    c = V(0, 0.18, -0.02)
    m.add(lathe([(0.001, -0.11), (0.060, -0.105), (0.100, -0.04), (0.108, 0.035), (0.098, 0.035), (0.085, 0.010), (0.001, 0.010)], 22, tuple(c)), "#e8b06a")
    m.add(lathe([(0.001, 0.018), (0.095, 0.014)], 18, tuple(c)), "#4a3426")
    for i in range(4):
        a = math.pi / 4 + math.pi / 2 * i
        m.add(tube(spline([V(0, 0.18, 0.39), c + V(0.112 * math.cos(a), 0.112 * math.sin(a), 0.04), c + V(0.085 * math.cos(a + 0.3), 0.085 * math.sin(a + 0.3), -0.07), c + V(0, 0, -0.125)], 5), 0.0055, 5), "#f4ead2")
    m.add(tube([tuple(c + V(0, 0, -0.12)), tuple(c + V(0.004, 0, -0.24))], [0.010, 0.022], 7), "#f4ead2")
    rng = np.random.default_rng(12)
    for i in range(20):
        a = i * 2.4
        d = V(math.cos(a), math.sin(a), 0)
        if d[1] < -0.45:
            d = V(d[0], d[1] * 0.45, 0)
        L = rng.uniform(0.17, 0.30)
        h = rng.uniform(0.07, 0.19)
        S = spline([c + V(0, 0, 0.0) + d * 0.03, c + d * L * 0.5 + V(0, 0, h), c + d * L + V(0, 0, h - 0.10 - 0.05 * (i % 3))], 6)
        m.add(tube(S, 0.003, 4), "#4a7a34")
        side = V(-d[1], d[0], 0) / max(1e-6, np.linalg.norm(d))
        for j in range(3, len(S)):
            l = 0.052 * math.sin(math.pi * min(1, (j - 1) / len(S) + 0.12))
            for s in (-1, 1):
                q = V(*S[j])
                m.add(blade(q, q + side * s * l + d * 0.010 + V(0, 0, -0.010), 0.0115, V(0, 0, 1)), "#5aa048" if i % 3 else "#79b85a")
    return prop(m)


def swordfish():
    """The big catch over the fireplace. He wears a bow tie to it."""
    m = Model("QSwordfish")
    m.add(xf(lathe([(0.001, 0.0), (0.97, 0.0), (1.0, 0.025), (0.95, 0.045), (0.001, 0.045)], 44), (-0.05, 0, -0.01), AX, (0.50, 0.20, 1)), grain(WOOD2, "#4a2c1a", 7, 0))
    b = Body()
    b.chain([(0.46, 0.10, 0.02), (0.30, 0.10, 0.03), (0.0, 0.10, 0.02), (-0.34, 0.09, 0.01), (-0.56, 0.08, 0.03)], [0.055, 0.105, 0.125, 0.070, 0.025], 0.06)
    m.add(b.mesh(0.016, 2400, 1.0, 2), lambda P, N: mix(full("#3a6a98", P), "#e8eef0", sstep(0.05, -0.35, N[:, 2])))
    m.add(tube([(0.48, 0.10, 0.02), (0.66, 0.105, 0.035), (0.92, 0.11, 0.05)], [0.030, 0.014, 0.003], 9), "#3a6a98")
    m.add(tube(spline([(0.10, 0.09, 0.12), (0.03, 0.09, 0.26), (-0.10, 0.09, 0.30)], 5), [0.08, 0.05, 0.01], 9, 0.25, up=(0, 1, 0)), "#2c5480")
    for s in (1, -1):
        m.add(tube(spline([(-0.54, 0.08, 0.03), (-0.64, 0.08, 0.03 + s * 0.11), (-0.76, 0.08, 0.03 + s * 0.20)], 5), [0.030, 0.038, 0.006], 8, 0.35, up=(0, 1, 0)), "#2c5480")
    m.add(tube(spline([(0.16, 0.19, -0.05), (0.08, 0.22, -0.13), (-0.04, 0.22, -0.18)], 5), [0.035, 0.030, 0.004], 8, 0.35), "#2c5480")
    m.add(sphere((0.38, 0.185, 0.065), 0.036, 9, 12), "#ffffff")
    m.add(sphere((0.388, 0.215, 0.068), 0.018, 7, 9), "#16161e")
    for s in (-1, 1):
        m.add(cone((0.255, 0.205, -0.085), (0.255 + s * 0.085, 0.215, -0.085), 0.006, 6), RED)
        m.add(tube([(0.255, 0.212, -0.085), (0.255 + s * 0.075, 0.212, -0.085)], [0.010, 0.040], 8, 0.4, up=(0, 1, 0)), RED)
    m.add(sphere((0.255, 0.222, -0.085), 0.017, 7, 9), "#a82a38")
    box(m, (-0.05, 0.050, -0.170), (0.10, 0.006, 0.018), GOLD, 0.003)
    return prop(m)


def shield():
    """The arms of the house: a fish, a sponge, two plungers."""
    m = Model("QShield")
    P, T = [], []
    out = []
    for k in range(37):
        t = k / 36
        a = math.pi * (0.5 - 2 * t)
        x, z = math.cos(a), math.sin(a)
        if z > 0:
            q = (np.sign(x) * min(1, abs(x) * 1.35) * 0.22, min(1, z * 1.5) * 0.22)
        else:
            q = (0.22 * x * (1 - 0.0 * z), 0.32 * z)
        out.append(q)
    pts = [tuple(q) for q in out[:-1]]
    m.add(board([(x * 1.10, z * 1.10 + 0.004) for x, z in pts], 0.0, 0.036), GOLD)
    def cut(poly, ax, lim, sg):
        """What is left of an outline on one side of a line."""
        res = []
        for a, b in zip(poly, poly[1:] + poly[:1]):
            da, db = (a[ax] - lim) * sg, (b[ax] - lim) * sg
            if da >= 0:
                res.append(a)
            if da * db < 0:
                t = da / (da - db)
                res.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
        return res
    for sx in (1, -1):
        for sz in (1, -1):
            m.add(board(cut(cut(pts, 0, 0.0, sx), 1, -0.02, sz), 0.030, 0.050), "#a82a38" if sx * sz > 0 else NAVY2)
    for sgn in (1, -1):  # plungers behind
        R = rot(0, sgn * 42, 0)
        q = lambda z: tuple(R @ V(0, 0, z) + V(0, 0.016, 0))
        m.add(tube([q(-0.42), q(0.36)], 0.012, 8), WOOD)
        m.add(xf(lathe([(0.001, 0.09), (0.022, 0.085), (0.030, 0.05), (0.062, 0.0), (0.050, 0.0), (0.001, 0.03)], 18), V(*q(-0.42)) - R @ V(0, 0, 0.01), R @ rot(0, 0, 0) @ np.diag([1, 0.45, 1]) if False else R), RED)
    fish(m, (0, 0.085, 0.045), 0.23, GOLD, belly="#f4d888", fine=300)
    box(m, (0, 0.070, -0.105), (0.050, 0.020, 0.028), "#f2d23a", 0.010)
    box(m, (0, 0.070, -0.139), (0.050, 0.018, 0.010), "#4a9a58", 0.006)
    m.add(tube(spline([(-0.30, 0.030, -0.345), (-0.15, 0.050, -0.385), (0.0, 0.055, -0.395), (0.15, 0.050, -0.385), (0.30, 0.030, -0.345)], 6), 0.040, 8, 0.28, up=(0, 1, 0)), CREAM)
    return prop(m)


# ================================================================== from the ceiling
def mobile():
    """Seven fish on strings, 1.15 m long."""
    m = Model("QMobile")
    m.add(lathe([(0.001, -0.03), (0.045, -0.025), (0.055, 0.0), (0.001, 0.0)], 16), WOOD2)
    m.add(tube([(0, 0, -0.02), (0, 0, -0.30)], 0.004, 5), INK)
    for a in (0, 90):
        d = V(math.cos(math.radians(a + 20)), math.sin(math.radians(a + 20)), 0)
        m.add(tube([tuple(-d * 0.44 + V(0, 0, -0.33)), (0, 0, -0.29), tuple(d * 0.44 + V(0, 0, -0.33))], 0.010, 7), WOOD)
    hang_ = [(20, 0.42, -0.62, "#ff9a3a", 0.23), (110, 0.42, -0.78, "#4ab0d8", 0.21), (200, 0.42, -0.56, "#ffd84a", 0.20), (290, 0.42, -0.88, "#f27a9a", 0.23), (110, 0.18, -1.02, "#7ac87a", 0.17), (290, 0.18, -0.66, "#b08ae0", 0.16), (0, 0.0, -0.84, "#f4f4ee", 0.25)]
    for i, (a, r, z, c, L) in enumerate(hang_):
        x, y = r * math.cos(math.radians(a)), r * math.sin(math.radians(a))
        m.add(tube([(x, y, -0.32), (x, y, z + 0.03)], 0.0026, 4), "#8a8a90")
        fish(m, (x, y, z), L, c, R=rot(0, 0, a + 74 + 24 * i), fine=300, mouth=False)
    return prop(m)


def whale():
    """The skeleton of a small whale, 2.9 m, with a smile."""
    m = Model("QWhale")
    B, B2 = "#efe6d0", "#cdbf9c"
    bone = lambda P, N: mix(full(B, P), B2, sstep(0.1, -0.7, N[:, 2]) * 0.6)
    z0 = -0.75
    S = spline([V(0.62, 0, z0 + 0.02), V(0.2, 0, z0 + 0.10), V(-0.4, 0, z0 + 0.08), V(-1.0, 0, z0 - 0.02), V(-1.5, 0, z0 - 0.02)], 8)
    m.add(tube(S, [0.034, 0.045, 0.042, 0.028, 0.012], 8), bone)
    n = len(S)
    for i in range(1, n, 1):
        r = float(np.interp(i / n, [0, 0.3, 1], [0.070, 0.074, 0.020]))
        m.add(sphere(tuple(S[i]), (r * 0.55, r, r), 7, 9), bone)
        m.add(cone(tuple(S[i]), tuple(S[i] + V(-0.05, 0, 0.10 * (1 - i / n) + 0.045)), r * 0.42, 5), bone)
    for i in range(9):
        o = S[2 + int(i * 1.7)]
        l = 0.40 * math.sin(math.pi * (0.22 + 0.66 * i / 9)) + 0.05
        for s in (-1, 1):
            m.add(tube(spline([o, o + V(-0.02, s * l * 0.62, -l * 0.18), o + V(-0.05, s * l * 0.72, -l * 0.75), o + V(-0.03, s * l * 0.40, -l * 1.22)], 5), [0.020, 0.018, 0.015, 0.006], 6), bone)
    # skull: beak and jaw
    b = Body()
    b.chain([(0.72, 0, z0 + 0.05), (0.92, 0, z0 + 0.05), (1.20, 0, z0 - 0.01), (1.42, 0, z0 - 0.05)], [0.13, 0.155, 0.095, 0.035], 0.06)
    b.chain([(0.80, -0.15, z0 - 0.0), (0.80, 0.15, z0 - 0.0)], [0.06, 0.06], 0.04)
    m.add(b.mesh(0.02, 1600, 1.0, 2), bone)
    for s in (-1, 1):
        m.add(tube(spline([(0.72, s * 0.16, z0 - 0.06), (0.95, s * 0.175, z0 - 0.14), (1.25, s * 0.09, z0 - 0.15), (1.42, 0, z0 - 0.12)], 6), [0.030, 0.034, 0.026, 0.018], 7), bone)
        m.add(sphere((0.93, s * 0.150, z0 + 0.045), 0.045, 8, 10), "#2a2420")
        m.add(sphere((0.945, s * 0.183, z0 + 0.052), 0.018, 6, 8), "#fff4c0", glow=0.4)
        for k in range(5):  # flippers
            t = k * 0.16 - 0.32
            m.add(tube(spline([(0.40, s * 0.33, z0 - 0.10), (0.28 - 0.05 * k, s * (0.46 + 0.02 * k), z0 - 0.24), (0.10 - 0.09 * k, s * (0.56 + 0.012 * k), z0 - 0.36 - 0.03 * k)], 4), [0.022, 0.015, 0.007], 5), bone)
        m.add(tube(spline([(-1.48, 0, z0 - 0.02), (-1.58, s * 0.16, z0), (-1.70, s * 0.33, z0 + 0.03)], 4), [0.03, 0.026, 0.006], 6), bone)
    for x in (0.55, -0.75):
        q = S[int(np.argmin(np.abs(np.array([p[0] for p in S]) - x)))]
        m.add(tube([(x, 0, 0), tuple(q)], 0.006, 5), INK)
        m.add(lathe([(0.001, -0.025), (0.035, -0.02), (0.045, 0.0), (0.001, 0.0)], 12, (x, 0, 0)), INK)
    return prop(m)


def ship():
    """A model ship under the ceiling, for luck."""
    m = Model("QShip")
    z0 = -0.92
    n, k = 15, 11
    P = []
    for i in range(n):
        t = i / (n - 1)
        x = -0.46 + 0.92 * t
        w = 0.125 * max(0.03, math.sin(math.pi * (0.16 + 0.84 * (1 - t)) ** 1.0)) ** 0.55
        top = 0.06 + 0.10 * (2 * t - 1) ** 2 + (0.05 if t < 0.2 else 0)
        dp = 0.17 * max(0.12, math.sin(math.pi * min(1, 0.12 + 0.88 * (1 - t)))) ** 0.6
        for j in range(k):
            a = math.pi * j / (k - 1)
            P.append((x, w * math.cos(a) * (1 if j in (0, k - 1) else 1), z0 + top - (top + dp) * math.sin(a) ** 0.75))
    P = np.array(P)
    T = grid_tris(n, k)
    N = normals(P, T)
    if ((P - V(0, 0, z0 + 0.05)) * N).sum() < 0:
        T, N = T[:, ::-1].copy(), -N
    m.add((np.vstack([P, P * V(0.97, 0.90, 1) + V(0, 0, 0.004)]), np.vstack([T, T[:, ::-1] + len(P)]), np.vstack([N, -N])),
          lambda p, q: mix(mix(full("#8a4a2c", p), "#f4ead2", sstep(0.012, 0.006, np.abs(p[:, 2] - z0 - 0.02))), "#2c4a5a", sstep(z0 - 0.05, z0 - 0.06, p[:, 2])))
    box(m, (-0.02, 0, z0 + 0.045), (0.38, 0.105, 0.008), WOOD, 0.004)
    box(m, (-0.36, 0, z0 + 0.10), (0.085, 0.088, 0.055), "#7a3e24", 0.008)
    m.add(tube([(0.42, 0, z0 + 0.13), (0.66, 0, z0 + 0.22)], [0.012, 0.006], 7), WOOD2)
    for x, h, w in ((0.18, 0.62, 0.17), (-0.09, 0.70, 0.19), (-0.33, 0.52, 0.13)):
        m.add(tube([(x, 0, z0 + 0.04), (x, 0, z0 + 0.04 + h)], [0.012, 0.007], 7), WOOD2)
        for r in range(2):
            zz = z0 + 0.04 + h * (0.42 + 0.34 * r)
            ww, hh = w * (1 - 0.25 * r), h * 0.155
            m.add(tube([(x + 0.012, -ww * 1.05, zz + hh), (x + 0.012, ww * 1.05, zz + hh)], 0.006, 5), WOOD2)
            Q = np.array([(x + 0.016 + 0.055 * math.sin(math.pi * v / 6) * math.sin(math.pi * u / 8), -ww + 2 * ww * u / 8, zz + hh - 2 * hh * v / 6) for v in range(7) for u in range(9)])
            t2 = grid_tris(7, 9)
            nn = normals(Q, t2)
            if nn[:, 0].sum() < 0:
                t2, nn = t2[:, ::-1].copy(), -nn
            m.add((np.vstack([Q, Q - V(0.004, 0, 0)]), np.vstack([t2, t2[:, ::-1] + 63]), np.vstack([nn, -nn])), lambda p, q, r=r, x=x: mix(full("#fbf4e0", p), RED, (np.abs(np.sin(p[:, 1] * 38)) > 0.86) * (0.8 if r == 0 else 0.0)))
        box(m, (x - 0.045, 0, z0 + 0.05 + h), (0.042, 0.002, 0.016), RED if x > 0 else TEAL, 0.001)
    for x in (0.30, -0.36):
        m.add(tube([(x, 0, z0 + 0.10), (x * 0.25, 0, -0.01)], 0.0032, 4), "#6a6a70")
    m.add(lathe([(0.001, -0.025), (0.035, -0.02), (0.045, 0.0), (0.001, 0.0)], 14), WOOD2)
    return prop(m)


def lanterns():
    """Three paper lanterns, one of them a koi."""
    m = Model("QLanterns")
    m.add(tube([(-0.42, 0, -0.012), (0.42, 0, -0.012)], 0.012, 7), WOOD2)
    def paper(m, x, y, z, r, h, c, glow=0.55):
        n = 13
        prof = [(0.001, z - h)] + [(r * (0.35 + 0.65 * math.sin(math.pi * (0.10 + 0.80 * i / n)) ** 0.7) * (1 - 0.03 * (i % 2)), z - h + 2 * h * i / n) for i in range(n + 1)] + [(0.001, z + h)]
        m.add(lathe(prof, 24, (x, y, 0)), c, glow=glow)
        for q in (-1, 1):
            m.add(lathe([(0.001, z + q * h - 0.010), (r * 0.42, z + q * h - 0.010), (r * 0.42, z + q * h + 0.010), (0.001, z + q * h + 0.010)], 18, (x, y, 0)), INK)
        m.add(tube([(x, y, -0.01), (x, y, z + h)], 0.004, 5), INK)
        m.add(tube([(x, y, z - h - 0.01), (x, y, z - h - 0.13)], [0.004, 0.012], 6), RED)
    paper(m, -0.34, 0.0, -0.46, 0.155, 0.135, "#ff6a4a")
    paper(m, 0.34, 0.02, -0.62, 0.130, 0.185, "#ffe0a0")
    m.add(tube([(0.0, 0.0, -0.01), (0.0, 0.0, -0.72)], 0.004, 5), INK)
    m.add(tube(spline([(0.15, 0, -0.80), (0.06, 0, -0.79), (-0.08, 0, -0.80), (-0.18, 0, -0.80)], 6), [0.03, 0.082, 0.072, 0.028], 16), lambda P, N: mix(full("#fff4e8", P), "#ff5a3a", sstep(0.05, 0.12, fbm(P, 8, 4))), glow=0.5)
    for s in (-1, 1):
        m.add(tube(spline([(-0.17, 0, -0.80), (-0.24, 0, -0.80 + s * 0.055), (-0.30, 0, -0.80 + s * 0.085)], 4), [0.024, 0.028, 0.006], 7, 0.35, up=(0, 1, 0)), "#ff5a3a", glow=0.4)
        m.add(sphere((0.105, s * 0.055, -0.775), 0.022, 7, 9), "#ffffff")
        m.add(sphere((0.114, s * 0.072, -0.774), 0.011, 6, 7), "#16161e")
    return prop(m)


def mirrorball():
    m = Model("QMirrorBall")
    m.add(lathe([(0.001, -0.05), (0.03, -0.045), (0.04, 0.0), (0.001, 0.0)], 14), INK)
    m.add(tube([(0, 0, -0.04), (0, 0, -0.36)], 0.006, 6), INK)
    m.add(lathe([(0.001, -0.34), (0.035, -0.345), (0.035, -0.375), (0.001, -0.38)], 14), STEEL)
    c, r = V(0, 0, -0.60), 0.24
    P, T, N, G = [], [], [], []
    rng = np.random.default_rng(1)
    rows = 13
    cols = []
    for i in range(rows):
        a0, a1 = math.pi * (i + 0.04) / rows, math.pi * (i + 0.96) / rows
        k = max(5, int(round(26 * math.sin((a0 + a1) / 2))))
        for j in range(k):
            b0, b1 = 2 * math.pi * (j + 0.04) / k, 2 * math.pi * (j + 0.96) / k
            q = [V(math.sin(a) * math.cos(b), math.sin(a) * math.sin(b), math.cos(a)) * r for a, b in ((a0, b0), (a1, b0), (a1, b1), (a0, b1))]
            n = sum(q)
            n = n / np.linalg.norm(n)
            o = len(P)
            P += [c + x for x in q]
            N += [n] * 4
            T += [(o, o + 1, o + 2), (o, o + 2, o + 3)]
            v = rng.uniform(0.55, 1.0)
            cols += [(v * 0.92, v * 0.97, v)] * 4 if rng.random() > 0.12 else [((1.0, 0.75, 0.85), (0.7, 0.95, 1.0), (1.0, 0.95, 0.7))[rng.integers(0, 3)]] * 4
    P, T, N = np.array(P), np.array(T, np.int32), np.array(N)
    cc = np.array(cols)
    m.add(sphere(tuple(c), r * 0.975, 16, 24), "#4a505c")
    m.add((P, _fix(P, T, N), N), lambda p, n: cc)
    return prop(m)


FLOOR = [bubble, surf, helmet, arcade, globe, anchor, beanbag, palm, monstera, cactus, coats, grandclock, vase, feeder, cutout, neptune, flamingo]
WALL = [bass, fishclock, lifering, oars, porthole, net, flags, lightsline, neonfish, neonwave, trinkets, books, shells, cork, hooks, plates, cuckoo, sconce, fern, swordfish, shield]
CEIL = [mobile, whale, ship, lanterns, mirrorball]
