"""What grows outside: grass (short, tall with seed heads), wild flowers, ferns, bushes, toadstools. Metres.
Grass, flowers, ferns: single-sided ribbons for Gameplay/Views/Meadow.cs (alpha 1 = takes the colour of the lawn it stands on, 0 = has its own).
Bushes, toadstools: closed models that are baked into the town (Art/Places/NatureArt.cs)."""
from p_gear import *


def ribbon(P, w, up=0.72):
    """A blade: two points per joint, one at the tip; the normals look up, so that it is lit like the lawn."""
    P = np.array(P, float)
    n = len(P)
    d = np.gradient(P, axis=0)
    side = np.cross(d, V(0, 0, 1.0))
    L = np.linalg.norm(side, axis=1, keepdims=True)
    side = np.where(L > 1e-6, side / np.maximum(L, 1e-6), V(1.0, 0, 0))
    side[0] = side[1]
    W = np.asarray(w, float)[:, None] / 2
    vs, ts = [], []
    for i in range(n - 1):
        vs += [P[i] - side[i] * W[i], P[i] + side[i] * W[i]]
    vs.append(P[-1])
    for i in range(n - 2):
        a = 2 * i
        ts += [(a, a + 1, a + 2), (a + 1, a + 3, a + 2)]
    a = 2 * (n - 2)
    ts.append((a, a + 1, a + 2))
    N = np.tile(V(0, -math.sqrt(1 - up * up), up), (len(vs), 1))
    return np.array(vs), np.array(ts, np.int32), N


def blades(m, rng, count, h, w, spread, lean, joints=3, col=None, glow=0.0):
    for i in range(count):
        a = 2 * math.pi * (i + rng.random() * 0.8) / count
        r = spread * math.sqrt(rng.random())
        o = V(math.cos(a) * r, math.sin(a) * r, -0.01)
        b = a + (rng.random() - 0.5) * 1.6
        out = V(math.cos(b), math.sin(b), 0)
        H = h * (0.65 + 0.5 * rng.random())
        k = lean * (0.5 + rng.random()) * H
        t = np.linspace(0, 1, joints)
        pts = [o + V(0, 0, H * (x - 0.12 * x * x * (k / H) * 2)) + out * k * x ** 2 for x in t]
        ws = [w * (1 - 0.35 * x ** 2) for x in t]
        # alpha says: colour of the lawn; the colour itself: dark at the foot, light at the tip
        g = lambda P, N, H=H: np.repeat((0.62 + 0.75 * np.clip(P[:, 2:3] / max(H, 0.01), 0, 1)), 3, 1) * 0.7 if col is None else full(col, P)
        m.add(ribbon(pts, ws), g, glow=glow)


def short(name, seed):
    m = Model(name)
    blades(m, np.random.default_rng(seed), 9, 0.15, 0.021, 0.075, 0.55, 3)
    return prop(m, "meadow")


def shorta(): return short("NGrassA", 3)
def shortb(): return short("NGrassB", 8)


def tall(name, seed, h, heads):
    m = Model(name)
    r = np.random.default_rng(seed)
    blades(m, r, 13, h, 0.024, 0.1, 0.42, 5)
    for i in range(heads):
        a = r.random() * 6.28
        H = h * (1.12 + 0.2 * r.random())
        out = V(math.cos(a), math.sin(a), 0)
        pts = [out * 0.04 + V(0, 0, -0.01), out * 0.06 + V(0, 0, H * 0.55), out * 0.12 + V(0, 0, H * 0.86), out * 0.17 + V(0, 0, H * 0.95)]
        m.add(ribbon(pts, [0.008, 0.007, 0.006, 0.004]), "#a9b356", glow=1.0)
        q = [pts[2] + out * -0.004, pts[2] + out * 0.028 + V(0, 0, H * 0.055), pts[3] + out * 0.03 + V(0, 0, H * 0.02), pts[3] + out * 0.07 - V(0, 0, H * 0.02)]
        m.add(ribbon(q, [0.006, 0.022, 0.019, 0.006]), "#dcbf6a", glow=1.0)
    return prop(m, "meadow")


def talla(): return tall("NTallA", 5, 0.78, 3)
def tallb(): return tall("NTallB", 12, 0.62, 0)


def petals(m, c, n, L, w, col, tilt=0.25, mid="#ffd23a", rmid=0.011):
    c = V(*c)
    for i in range(n):
        a = 2 * math.pi * i / n
        d = V(math.cos(a), math.sin(a), tilt)
        m.add(ribbon([c + d * 0.004, c + d * L * 0.55, c + d * L], [w * 0.5, w, w], 0.95), col, glow=1.0)
    P, T, N = sphere(tuple(c + V(0, 0, 0.004)), (rmid, rmid, rmid * 0.7), 4, 6)
    m.add((P, T, N), mid, glow=1.0)


def flower(name, seed, col, mid, n, L, w, H, tilt, k=3):
    m = Model(name)
    r = np.random.default_rng(seed)
    blades(m, r, 5, H * 0.45, 0.02, 0.05, 0.6, 3)
    for i in range(k):
        a = 2 * math.pi * (i + 0.5 * r.random()) / k
        o = V(math.cos(a), math.sin(a), 0) * 0.05
        h = H * (0.75 + 0.4 * r.random())
        top = o * 1.9 + V(0, 0, h)
        m.add(ribbon([o + V(0, 0, -0.01), o * 1.3 + V(0, 0, h * 0.55), top], [0.008, 0.007, 0.006]), "#4f8f3a", glow=1.0)
        petals(m, top, n, L, w, col, tilt, mid)
    return prop(m, "meadow")


def daisy(): return flower("NDaisy", 2, "#ffffff", "#ffc52a", 8, 0.034, 0.016, 0.24, 0.15)
def poppy(): return flower("NPoppy", 4, "#f0402e", "#2a1a20", 5, 0.036, 0.034, 0.34, 0.75, 2)
def cornflower(): return flower("NCornflower", 6, "#4a78f0", "#2a3aa0", 7, 0.03, 0.013, 0.3, 0.5)
def buttercup(): return flower("NButtercup", 9, "#ffd42a", "#f09a1a", 5, 0.024, 0.02, 0.2, 0.55, 4)


# ------------------------------------------------ bushes: a soft body, a skin of chunky leaves, berries or blossom
def leaf(c, n, up, L, w):
    """A round leaf that lies on the bush: six corners, its middle raised a little."""
    c, n = V(*c), V(*n)
    s = np.cross(n, up)
    s /= max(1e-6, np.linalg.norm(s))
    u = np.cross(s, n)
    P = [c + n * L * 0.1] + [c + u * math.cos(a) * L * 0.5 + s * math.sin(a) * w * 0.5 - n * 0.004 for a in [k * math.pi / 3 for k in range(6)]]
    T = [(0, 1 + k, 1 + (k + 1) % 6) for k in range(6)]
    return np.array(P), np.array(T, np.int32), np.tile(n, (7, 1))


def bush(name, seed, R, dark, light, extra=None, count=0, leaves=30, er=0.03):
    """A cloud of round tufts: big ones below, small ones on top; every tuft its own shade of green."""
    m = Model(name)
    r = np.random.default_rng(seed)
    b = Body()
    tufts = []

    def tuft(x, y, z, s):
        tufts.append((x, y, z, s, 0.9 + 0.2 * r.random()))
        b.ell((x, y, z), (s, s, s * 0.88), 0.022)
    top = max(R)
    tuft(0, 0, R[2] * 0.55, top * 0.62)
    n = 7
    for i in range(n):
        a = 2 * math.pi * (i + 0.4 * r.random()) / n
        s = top * (0.33 + 0.1 * r.random())
        tuft(math.cos(a) * R[0] * 0.74, math.sin(a) * R[1] * 0.74, R[2] * (0.26 + 0.1 * r.random()), s)
    n = 5
    for i in range(n):
        a = 2 * math.pi * (i + 0.5 + 0.4 * r.random()) / n
        s = top * (0.29 + 0.08 * r.random())
        tuft(math.cos(a) * R[0] * 0.48, math.sin(a) * R[1] * 0.48, R[2] * (0.78 + 0.14 * r.random()), s)
    tuft(top * 0.05, 0, R[2] * 1.06, top * 0.3)
    P, T, N = b.mesh(max(R) * 0.085, 330, 0.6, 1)
    P[:, 2] = np.maximum(P[:, 2], -0.04)
    C = np.array([t[:3] for t in tufts])
    S = np.array([t[3] for t in tufts])
    G = np.array([t[4] for t in tufts])

    def paint(p, nn):
        d = np.linalg.norm(p[:, None, :] - C[None], axis=2) / S[None]
        k = d.argmin(1)
        # light on the crown of every tuft, deep green in the folds and below
        crown = np.clip((p[:, 2] - C[k, 2]) / S[k] * 0.5 + 0.5, 0, 1)
        h = np.clip(p[:, 2] / (R[2] * 1.35), 0, 1)
        return np.clip(mix(full(dark, p), light, sstep(0.15, 1.0, crown * 0.55 + h * 0.5)) * G[k][:, None], 0, 1)
    m.add((P, T, N), paint)
    pick = r.permutation(len(P))
    used = 0
    for i in pick:
        if used >= leaves:
            break
        if P[i, 2] < R[2] * 0.25:
            continue
        L = top * (0.13 + 0.05 * r.random())
        c = paint(P[i:i + 1], None)[0] * (1.16 if r.random() < 0.7 else 0.84)
        m.add(leaf(P[i] + N[i] * 0.006, N[i], V(0, 0, 1.0) + r.normal(0, 0.5, 3), L, L * 0.62), np.clip(c, 0, 1))
        used += 1
    if extra:
        done = 0
        for i in pick[::-1]:
            if done >= count:
                break
            if P[i, 2] < R[2] * 0.3:
                continue
            m.add(sphere(tuple(P[i] + N[i] * er * 0.4), er * (0.85 + 0.3 * r.random()), 4, 6), extra[done % len(extra)])
            done += 1
    return prop(m, "nature")


def busha(): return bush("NBushA", 21, (0.46, 0.42, 0.52), "#2f6f34", "#6fbf4a")


def bushb(): return bush("NBushB", 34, (0.62, 0.5, 0.44), "#2c6a3a", "#5fae48", ("#f04a5a", "#e03048"), 9, 0, 0.026)
def bushc(): return bush("NBushC", 47, (0.4, 0.4, 0.68), "#3a7a38", "#8ccc52", None, 0, 0)
def bushd(): return bush("NBushD", 55, (0.56, 0.52, 0.6), "#2f7040", "#66b552", ("#ff9ac4", "#ffc4de", "#ffffff"), 10, 0, 0.042)


def bushes():
    bush("NBushA", 21, (0.46, 0.42, 0.52), "#2f6f34", "#6fbf4a")
    bush("NBushB", 34, (0.62, 0.5, 0.44), "#2c6a3a", "#5fae48", ("#f04a5a", "#e03048"), 9, 0, 0.026)
    bush("NBushC", 47, (0.4, 0.4, 0.68), "#3a7a38", "#8ccc52", None, 0, 0)
    bush("NBushD", 55, (0.56, 0.52, 0.6), "#2f7040", "#66b552", ("#ff9ac4", "#ffc4de", "#ffffff"), 10, 0, 0.042)
    return bush("NBushE", 68, (0.5, 0.46, 0.46), "#356f3a", "#74b85a", ("#ffe06a", "#ffd23a"), 10, 0, 0.034)


def fern():
    m = Model("NFern")
    r = np.random.default_rng(4)
    for i in range(13):
        a = 2 * math.pi * (i + 0.4 * r.random()) / 13
        o = V(math.cos(a), math.sin(a), 0)
        L = 0.5 + 0.16 * r.random()
        t = np.linspace(0, 1, 5)
        pts = [o * (0.03 + L * x) + V(0, 0, L * ((1.5 if i % 2 else 1.1) * x - 1.05 * x * x)) for x in t]
        m.add(ribbon(pts, [0.03, 0.12, 0.13, 0.09, 0.0], 0.8),
              lambda p, n: mix(full("#2f7a34", p), "#82c84e", np.clip(np.hypot(p[:, 0], p[:, 1]) / 0.6, 0, 1)), glow=1.0)
    return prop(m, "meadow")


def toadstools():
    m = Model("NToadstools")
    for x, y, h, R in ((0, 0, 0.17, 0.1), (0.11, 0.05, 0.1, 0.062), (-0.07, 0.09, 0.07, 0.045)):
        m.add(tube([(x, y, -0.02), (x + 0.004, y, h * 0.6), (x, y, h)], [R * 0.32, R * 0.26, R * 0.24], 7, cap=False), "#fff4e0")
        m.add(lathe([(R * 0.26, h * 0.93), (R * 0.95, h * 0.9), (R, h * 0.98), (R * 0.82, h * 1.22), (R * 0.42, h * 1.38), (0.0005, h * 1.42)], 10, (x, y, 0)), "#e0402e")
        for i in range(4):
            a = i * 1.7 + x * 9
            q = R * (0.72 if i else 0.0)
            z = h * (1.24 if i else 1.4)
            m.add(sphere((x + math.cos(a) * q, y + math.sin(a) * q, z), (R * 0.15, R * 0.15, R * 0.08), 3, 5), "#ffffff")
    return prop(m, "nature")


def stump():
    m = Model("NStump")
    m.add(lathe([(0.27, -0.03), (0.22, 0.06), (0.19, 0.2), (0.19, 0.31), (0.17, 0.33), (0.0005, 0.33)], 14), lambda P, N: mix(full("#7a5436", P), "#d9b27c", (P[:, 2] > 0.325) * 1.0))
    m.add(lathe([(0.1, 0.331), (0.115, 0.334), (0.13, 0.331)], 14), "#a87c4c")
    for i in range(5):
        a = 6.28 * i / 5 + 0.4
        m.add(cone((math.cos(a) * 0.14, math.sin(a) * 0.14, 0.1), (math.cos(a) * 0.42, math.sin(a) * 0.42, -0.03), 0.07, 6), "#6e4a30")
    return prop(m, "nature")
