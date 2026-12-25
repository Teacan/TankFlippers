"""Who sits for which picture (runs in Blender, see stage.py; start it with sit.sh). Everybody faces +y until `put` turns them to the painter at -y."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from stage import *

P45, SQ, WIDE = (1024, 1280), (1024, 1024), (1536, 960)


def bust(coat, trim=None, wide=0.62, deep=0.42, pos=(0, 0, 0), buttons=0, col=None, lapel=None, **k):
    """Shoulders and chest for a head at 0,0,0."""
    prof = [(0.10, -0.16), (0.20, -0.20), (0.34, -0.25), (0.52, -0.34), (0.61, -0.47), (0.64, -0.66), (0.62, -0.95), (0.60, -1.5)]
    b = lathe(coat, [(r / 0.62, h) for r, h in prof], pos, (wide, deep, 1), rough=0.75, **k)
    if col:
        lathe(col, [(0.19, -0.27), (0.27, -0.14), (0.25, -0.13), (0.17, -0.25)], pos, (1, 0.9, 1), rough=0.8)
    if lapel:
        for s in (-1, 1):
            put(ball(lapel, (0, 0, 0), 1), (pos[0] + s * 0.13, pos[1] - deep * 0.86, pos[2] - 0.55), (12, s * 16, 0), (0.09, 0.05, 0.32))
    for i in range(buttons):
        for s in (-1, 1):
            ball(trim or "#e8c050", (pos[0] + s * 0.13, pos[1] - deep * 1.02, pos[2] - 0.52 - 0.17 * i), 0.034, metal=0.7, rough=0.25)
    return b


def fish(name, yaw=30, pitch=18, pos=(0, 0, 0), s=1.0, roll=0):
    """A fish as a head: nose to the painter, turned aside by yaw, nose up by pitch."""
    return put(load("fish_" + name), pos, (pitch, roll, 180 + yaw), s)


def upper(o, share):
    """Frame of the upper part of somebody: middle and width for shoot()."""
    lo, hi = bounds()
    return hi[2] - (hi[2] - lo[2]) * share, hi[2], (lo[0] + hi[0]) / 2


def person(name, out, share=0.55, yaw=0, res=P45, pad=1.1, turn=0, extra=None, light=None, pitch=4, shift=0.0):
    clear()
    o = put(load(name), rot=(0, 0, 180 + turn))
    z0, z1, x = upper(o, share)
    if extra:
        extra(o, z1)
    lights(**(light or {}))
    h = (z1 - z0) * pad
    shoot(out, res, (x + shift, 0, (z0 + z1) / 2 + h * 0.01), span=h * res[0] / res[1], pitch=pitch, yaw=yaw)


def recolor(o, rules):
    """rules = [(colour, new colour, how close)…] on the vertex colours."""
    a = o.data.color_attributes["Col"]
    C = np.zeros(len(a.data) * 4)
    a.data.foreach_get("color", C)
    C = C.reshape(-1, 4)
    D = C.copy()
    for was, new, tol in rules:
        w, n = np.array(lin(was)), np.array(lin(new))
        u = C[:, :3] / (np.linalg.norm(C[:, :3], axis=1, keepdims=True) + 1e-6)
        k = (np.linalg.norm(u - w / np.linalg.norm(w), axis=1) < tol) & (np.linalg.norm(C[:, :3], axis=1) > 0.05)
        f = np.linalg.norm(C[k, :3], axis=1, keepdims=True) / np.linalg.norm(w)
        D[k, :3] = n * np.clip(f, 0.3, 1.8)
    a.data.foreach_set("color", D.ravel())


def eyes(o):
    """Where a fish's eyes are (its own space): right one, left one."""
    n = len(o.data.vertices)
    P, C = np.zeros(n * 3), np.zeros(n * 4)
    o.data.vertices.foreach_get("co", P)
    o.data.color_attributes["Col"].data.foreach_get("color", C)
    P, C = P.reshape(-1, 3), C.reshape(-1, 4)
    k = (np.arange(n) >= n // 2) & (C[:, :3].min(1) > 0.6) & (P[:, 1] > 0.1)
    return [P[k & (P[:, 0] * s > 0)].mean(0) for s in (1, -1)]


def spectacles(o, r, col="#d8c060"):
    a = np.linspace(0, 2 * math.pi, 33)
    e = eyes(o)
    for s, c in zip((1, -1), e):
        inside(tube(col, [(c[0] + s * 0.075 + 0.35 * r * math.cos(q) * s, c[1] + 0.05 + r * 0.8 * math.cos(q), c[2] + r * math.sin(q)) for q in a], 0.011, metal=0.6, rough=0.3), o)
    inside(tube(col, curve((e[0][0] + 0.07, e[0][1] + 0.13, e[0][2]), (0, e[0][1] + 0.2, e[0][2] + 0.09), (e[1][0] - 0.07, e[1][1] + 0.13, e[1][2])), 0.011, metal=0.6, rough=0.3), o)


def bicorne(pos, s, col="#1d2438", trim="#e2b64a", rot=(0, 0, 0)):
    """An admiral's hat, points to the sides."""
    a = np.linspace(-1, 1, 25)
    V, n = [], 9
    for x in a:
        h = 0.62 * (1 - abs(x) ** 2.2) + 0.12 + 0.10 * abs(x) ** 3
        w = 0.34 * (1 - abs(x) ** 3) + 0.03
        for t in np.linspace(-1, 1, n):
            V.append((x, w * t * (1 - 0.0 * h), h * (1 - abs(t) ** 1.6) - 0.10 * (1 - x * x) + 0.22 * abs(x) ** 2.5))
    T = np.array([t for i in range(24) for j in range(n - 1) for t in ((i * n + j, i * n + j + 1, (i + 1) * n + j + 1), (i * n + j, (i + 1) * n + j + 1, (i + 1) * n + j))])
    h = put(build("hat", V, T, [mat(col, rough=0.8)]), pos, rot, s)
    e = [V[i * n + 1] for i in range(25)]
    tube(trim, [(p[0], p[1] - 0.02, p[2]) for p in e], 0.028, pos, s, rot, metal=0.6, rough=0.3)
    c = ball("#c8403c", (0, 0, 0), 1)
    c.matrix_world = h.matrix_world @ Matrix.Translation((0.0, -0.33, 0.33)) @ Matrix.Diagonal((0.1, 0.05, 0.1, 1))
    c = ball("#f2ead8", (0, 0, 0), 1)
    c.matrix_world = h.matrix_world @ Matrix.Translation((0.0, -0.37, 0.33)) @ Matrix.Diagonal((0.055, 0.05, 0.055, 1))
    return h


# ---------------------------------------------------------------- the great masters
def barnaby():
    clear()
    o = put(load("hero_2"), rot=(0, 0, 180 - 14))
    recolor(o, [("#e8c23a", "#27406e", 0.17), ("#c89a28", "#1e3258", 0.10)])
    lights((-48, 42), 3.4, 0.35, 2.2, sky="#a08a70")
    shoot("barnaby", P45, (0.02, 0, 1.17), span=1.06, pitch=2)


def pearl():
    clear()
    g = fish("Goldfish", 44, 4)
    b, y = "#3f6fb4", "#e6c65c"
    inside(ball(b, (0, 0.10, 0.075), (0.262, 0.17, 0.262), rough=0.8), g)
    for i, (at, tilt) in enumerate(((0.225, 6), (0.16, -4), (0.02, 4))):
        a = np.linspace(-0.62 * math.pi, 0.62 * math.pi, 40)
        inside(tube("#5b8ccc" if i % 2 == 0 else "#34609e", [(0.262 * math.sin(q), at + 0.03 * math.sin(q * 2 + tilt), 0.06 + 0.265 * math.cos(q)) for q in a], 0.026, rough=0.8), g)
    inside(ball(y, (0.02, -0.03, 0.3), (0.13, 0.12, 0.09), rough=0.8), g)
    inside(tube(y, curve((0.0, -0.05, 0.33), (0.02, -0.2, 0.26), (0.05, -0.27, 0.0), (0.05, -0.26, -0.35), (0.07, -0.3, -0.75), n=40), np.r_[np.linspace(0.05, 0.12, 20), np.linspace(0.12, 0.17, 20)], rough=0.8), g)
    ball("#f8f4ec", (0.135, -0.205, -0.19), 0.05, rough=0.1, spec=1.0)
    lathe("#8a6a34", [(0.16, -0.16), (0.22, -0.2), (0.42, -0.36), (0.56, -0.6), (0.6, -1.1)], (0.1, 0.1, 0), (1, 0.8, 1), rough=0.85)
    lathe("#efe7d6", [(0.20, -0.21), (0.27, -0.12), (0.25, -0.1), (0.18, -0.2)], (0.09, 0.05, -0.02), (1, 0.9, 1), rough=0.8)
    lights((-62, 32), 3.8, 0.12, 0.4, sky="#40464a")
    shoot("pearl", P45, (0.06, 0, -0.06), span=1.02, pitch=0)


def mona():
    clear()
    k = fish("Koi", 15, -3, s=2.6, pos=(0, 0.45, 0.12))
    hair = "#2a1a12"
    inside(ball(hair, (0, 0.16, 0.012), (0.158, 0.15, 0.172), rough=0.6), k)
    for s in (-1, 1):
        tube(hair, curve((0.0, -0.36, 0.50), (s * 0.30, -0.18, 0.38), (s * 0.43, 0.02, 0.05), (s * 0.44, 0.02, -0.3), (s * 0.36, -0.1, -0.56), n=40), np.r_[np.linspace(0.03, 0.12, 20), np.linspace(0.12, 0.05, 20)], rough=0.6)
    tube("#1a120c", curve((-0.34, -0.2, 0.34), (0.0, -0.42, 0.52), (0.36, -0.2, 0.34)), 0.012)
    bust("#3a3a22", wide=0.78, deep=0.42, pos=(0, 0.12, -0.2))
    tube("#7a6a34", curve((-0.34, -0.16, -0.5), (-0.18, -0.27, -0.66), (0.0, -0.31, -0.7), (0.18, -0.27, -0.66), (0.34, -0.16, -0.5)), 0.022, rough=0.7)
    for s in (-1, 1):
        tube("#4a4020", curve((s * 0.7, 0.0, -0.7), (s * 0.74, -0.25, -1.08), (s * 0.34, -0.5, -1.15), (s * 0.08, -0.54, -1.1)), np.linspace(0.18, 0.12, 24), rough=0.8)
    for i in range(3):
        put(ball("#f2e2d8", (0, 0, 0), 1), (-0.14 + 0.05 * i, -0.62 - 0.015 * i, -1.09 - 0.035 * i), (0, 14, 12), (0.2, 0.035, 0.045))
        put(ball("#e87a5a", (0, 0, 0), 1), (0.12 - 0.03 * i, -0.66 + 0.02 * i, -1.05 - 0.035 * i), (0, -12, -14), (0.2, 0.03, 0.045))
    lights((-36, 48), 2.7, 0.45, 0.6, sky="#a09070")
    shoot("mona", P45, (0, 0, -0.37), span=1.62, pitch=2)


def admiral():
    clear()
    fish("Pufferfish", 26, 4, s=1.0)
    bicorne((0.0, 0.0, 0.33), 0.52, rot=(6, 4, 10))
    bust("#22386a", "#e8c050", wide=0.8, deep=0.5, pos=(0, 0.12, -0.24), buttons=3, col="#c8a040", lapel="#c03a34")
    for s in (-1, 1):
        ball("#e2b64a", (s * 0.66, 0.08, -0.55), (0.2, 0.17, 0.07), metal=0.5, rough=0.35)
        for i in range(9):
            a = math.pi * i / 8
            tube("#e2b64a", [(s * (0.66 + 0.18 * math.sin(a)), 0.08 - 0.16 * math.cos(a), -0.57), (s * (0.68 + 0.2 * math.sin(a)), 0.08 - 0.18 * math.cos(a), -0.76)], 0.02, metal=0.4, rough=0.4)
    tube("#5a9ad0", curve((-0.62, -0.05, -0.5), (-0.25, -0.44, -0.75), (0.2, -0.47, -1.02), (0.62, -0.25, -1.3)), 0.06, rough=0.7)
    ball("#e8c050", (-0.42, -0.46, -0.86), (0.085, 0.03, 0.085), metal=0.7, rough=0.25)
    ball("#c03a34", (-0.42, -0.49, -0.86), (0.04, 0.02, 0.04))
    lights((-44, 40), 3.4, 0.3, 1.6, sky="#807868")
    shoot("admiral", P45, (0.02, 0, -0.18), span=1.62, pitch=2)


def vincent():
    clear()
    g = fish("Goldfish", 34, 10, s=1.15)
    a = np.linspace(0, 2 * math.pi, 49)
    for i, (at, lean) in enumerate(((0.05, 0.05), (0.10, -0.03), (0.14, 0.02))):
        inside(tube("#efe6d2" if i != 1 else "#ddd0b8", [(0.250 * math.sin(q), at + lean * math.cos(q), 0.018 + 0.226 * math.cos(q)) for q in a], 0.03, rough=0.9), g)
    inside(ball("#f6f0e0", (0.255, 0.08, -0.03), (0.03, 0.085, 0.09), rough=0.9), g)
    inside(ball("#f6f0e0", (-0.255, 0.08, -0.03), (0.03, 0.085, 0.09), rough=0.9), g)
    ball("#2a3a5c", (0.05, 0.0, 0.27), (0.29, 0.27, 0.16), (0, 4, 0), cut=-0.2, rough=0.9)
    lathe("#1a1c22", [(0.27, -0.02), (0.33, 0.0), (0.335, 0.06), (0.28, 0.09)], (0.05, 0.0, 0.215), (1, 0.95, 1), (0, 4, 0), wave=lambda a, i: (1 + 0.03 * math.sin(a * 17) + 0.02 * math.sin(a * 31), 0), rough=0.95)
    bust("#4a6a4a", "#c8a050", wide=0.68, deep=0.42, pos=(0.04, 0.12, -0.12), col="#35523a", lapel="#5c7f56", buttons=1)
    tube("#6a4426", curve((-0.2, -0.47, -0.11), (-0.28, -0.62, -0.15), (-0.32, -0.7, -0.15)), 0.017)
    lathe("#8a5a30", [(0.03, -0.05), (0.05, 0.0), (0.05, 0.07), (0.038, 0.07), (0.035, 0.02)], (-0.33, -0.72, -0.13))
    lights((-40, 40), 3.3, 0.45, 1.2, sky="#90a8a0")
    shoot("vincent", P45, (0.02, 0, -0.17), span=1.3, pitch=2)


def kiss():
    clear()
    fish("DwarfGourami", 78, 10, (-0.40, 0, 0.0))
    fish("Goldfish", -78, 14, (0.42, 0.06, 0.02))
    lights((-20, 50), 3.0, 0.6, 1.0)
    shoot("kiss", WIDE, (0, 0, 0.02), span=2.1, pitch=0)


def scream():
    clear()
    fish("Blobfish", 0, 0, (0, 0.1, 0.0), (0.92, 1, 1.15))
    ball("#2a1210", (0.0, -0.44, -0.2), (0.075, 0.05, 0.13), rough=0.9)
    prof = [(0.12, -0.18), (0.26, -0.3), (0.33, -0.5), (0.3, -0.8), (0.24, -1.1), (0.3, -1.9)]
    lathe("#2c2a38", prof, (0.0, 0.15, -0.1), (1, 0.7, 1), rough=0.9)
    for s in (-1, 1):
        tube("#2c2a38", curve((s * 0.26, 0.05, -0.62), (s * 0.55, -0.12, -0.72), (s * 0.5, -0.3, -0.36)), np.linspace(0.1, 0.07, 24), rough=0.9)
        put(ball("#e0a8a0", (0, 0, 0), 1), (s * 0.42, -0.34, -0.12), (0, s * -8, 0), (0.05, 0.07, 0.2))
        for i in range(3):
            put(ball("#e0a8a0", (0, 0, 0), 1), (s * (0.40 - 0.02 * i), -0.36 - 0.035 * i, 0.03), (0, s * (-10 - 8 * i), 0), (0.028, 0.03, 0.12))
    lights((-30, 40), 2.8, 0.6, 0.8, sky="#b09080")
    shoot("scream", P45, (0, 0, -0.35), span=1.45, pitch=2)


def gothic():
    clear()
    c = fish("BusinessCarp", 16, 10, (0.42, 0.12, 0.13), 1.6)
    spectacles(c, 0.075)
    bust("#23262e", wide=0.6, deep=0.4, pos=(0.42, 0.12, 0.0), lapel="#14161c")
    lathe("#f0ece0", [(0.05, -0.55), (0.15, -0.3), (0.14, -0.2)], (0.42, -0.1, 0), (1, 1.4, 1))
    tube("#8a6a40", [(-0.02, -0.52, -1.6), (-0.02, -0.52, -0.1)], 0.026)
    for x in (-0.1, -0.02, 0.06):
        tube("#a8b0b8", curve((-0.02, -0.52, -0.12), (x, -0.52, -0.06), (x, -0.52, 0.1), (x, -0.52, 0.34)), 0.014, metal=0.5, rough=0.35)
    put(ball("#c8d0d8", (0, 0, 0), 1), (0.03, -0.55, -0.85), (0, 20, 0), (0.12, 0.05, 0.06))
    fish("Goldfish", -26, 12, (-0.5, 0.12, -0.04), 1.05)
    bust("#54402c", wide=0.56, deep=0.36, pos=(-0.5, 0.22, -0.14), col="#f0ece0")
    ball("#8a6a34", (-0.47, 0.12, 0.2), (0.25, 0.27, 0.17), rough=0.7)
    ball("#8a6a34", (-0.42, 0.34, 0.27), (0.13, 0.13, 0.13), rough=0.7)
    ball("#f0e8da", (-0.5, -0.17, -0.5), (0.06, 0.03, 0.075))
    ball("#a85a48", (-0.5, -0.2, -0.5), (0.035, 0.02, 0.05))
    lights((-34, 46), 3.0, 0.5, 0.8, sky="#a8b0b0")
    shoot("gothic", P45, (-0.02, 0, -0.16), span=1.62, pitch=1)


def adam():
    clear()
    fish("Axolotl", -62, 14, (-0.95, 0.1, 0.0), 1.3)
    lights((-30, 50), 3.0, 0.55, 1.2, sky="#a8a8a0")
    shoot("adam_a", (1024, 768), fit=1.04)
    clear()
    c, d = "#b8486a", "#f0b8c0"
    P = np.array(curve((1.0, 0, 0.5), (0.7, 0, 0.42), (0.42, 0, 0.12), (0.12, 0, 0.1), (-0.12, 0, 0.18), (-0.3, 0, 0.1), n=60))
    R = np.linspace(0.17, 0.022, 60)
    tube(c, P, R, rough=0.4)
    for i in range(4, 57, 3):
        d2 = P[min(i + 1, 59)] - P[i - 1]
        a = math.degrees(math.atan2(d2[2], d2[0]))
        r = R[i]
        nrm = np.array([-d2[2], 0, d2[0]]) / np.linalg.norm(d2)
        ball(d, P[i] + nrm * r * 0.9 + np.array((0, -r * 0.35, 0)), (r * 0.42, r * 0.42, r * 0.3), (0, -a, 0), rough=0.4)
    ball(c, (1.25, 0.1, 0.62), (0.4, 0.4, 0.46), rough=0.4)
    for s in (-0.15, 0.2):
        ball("#f8f4ec", (1.06 + s, -0.25, 0.78), 0.1, rough=0.2)
        ball("#181018", (1.03 + s, -0.33, 0.78), 0.05, rough=0.2)
    lights((-30, 50), 3.0, 0.5, 1.4, sky="#a8a8a0")
    shoot("adam_b", (1024, 768), fit=1.04, pitch=0)


def watch():
    """The night shift: a whole company stepping out of the dark."""
    clear()
    who = [("npc_Shark", -0.1, -0.7, 8), ("npc_Police", 0.85, -0.55, -14), ("hero_2", -1.05, -0.3, 20), ("npc_Butler", -1.75, 0.35, 24), ("npc_Ranger", 1.7, 0.1, -22), ("hero_6", 0.42, 0.45, -6),
           ("npc_Chef", -0.6, 0.6, 10), ("hero_10", 2.35, 0.5, -28), ("npc_Keeper", -2.45, 0.2, 30), ("npc_Dentist", 1.25, 1.0, -10), ("hero_7", -1.25, 1.3, 16), ("npc_Kraken", 2.1, 1.5, -18), ("hero_8", -2.2, 1.5, 24), ("npc_Tanaka", 0.05, 1.7, 0),
           ("npc_Moss", 0.85, 2.2, -8), ("npc_Director", -0.75, 2.3, 8)]
    for n, x, y, t in who:
        put(load(n), (x, y, 0.16 * max(0, y)), (0, 0, 180 + t))
    tube("#6a4a2a", [(-1.55, 0.9, 0.6), (-1.75, 1.2, 3.0)], 0.03)
    tube("#8a6a3a", [(1.95, 0.6, 0.4), (2.5, 0.9, 2.9)], 0.02)
    tube("#8a6a3a", [(1.55, 1.7, 0.6), (1.35, 1.8, 3.0)], 0.02)
    lights((-52, 40), 4.2, 0.10, 0.7, warm="#ffdc9c", cool="#7088a8", sky="#6a5a40")
    shoot("watch", (1792, 896), (0, 0, 1.12), span=5.3, pitch=5, dist=14)


def keeper():
    person("npc_Keeper", "keeper", 0.86, turn=12, light=dict(key=(-40, 36), power=2.6, fill=0.35, rim=2.6, sky="#7090a0"))


def lady():
    person("npc_Lady", "lady", 0.62, turn=-16, light=dict(key=(-40, 42), power=3.0, fill=0.4, rim=1.2, sky="#a09080"))


def baroness():
    person("npc_Baroness", "baroness", 0.62, turn=14, light=dict(key=(46, 38), power=2.9, fill=0.22, rim=2.0, sky="#605068"))


def rider():
    """Napoleon crossing the reef."""
    clear()
    put(load("fish_Seahorse"), (0, 0, 0), (-16, 0, 90), 2.1)
    c = put(load("fish_Clownfish"), (0.27, -0.02, 0.62), (34, 0, 112), 0.86)
    was = set(bpy.data.objects)
    bicorne((0, 0, 0), 1, rot=(0, 0, 0))
    for o in set(bpy.data.objects) - was:
        o.matrix_world = c.matrix_world @ Matrix.Translation((0, 0.17, 0.20)) @ Euler((0.25, 0, math.radians(90))).to_matrix().to_4x4() @ Matrix.Diagonal((0.33, 0.40, 0.36, 1)) @ o.matrix_world
    a = np.linspace(0, 1, 30)
    V = []
    for q in a:
        for t in np.linspace(-1, 1, 9):
            w = 0.09 + 0.3 * q
            V.append((0.36 + q * 1.0, 0.05 + 0.06 * math.sin(q * 9 + t), 0.72 + t * w + 0.18 * math.sin(q * 4.2) + 0.05 * math.sin(q * 16 + t * 3)))
    T = np.array([t for i in range(29) for j in range(8) for t in ((i * 9 + j, i * 9 + j + 1, (i + 1) * 9 + j + 1), (i * 9 + j, (i + 1) * 9 + j + 1, (i + 1) * 9 + j))])
    build("cape", V, T, [mat("#c8542c", rough=0.8)])
    tube("#3a2a1c", curve((-0.26, -0.1, 0.72), (0.0, -0.2, 0.62), (0.1, -0.2, 0.68)), 0.014)
    lights((-40, 46), 3.4, 0.4, 1.8, sky="#90a0b0")
    shoot("rider", P45, (0.27, 0, 0.0), span=2.5, pitch=3)


def lion():
    clear()
    put(load("zoo_Lion"), rot=(0, 0, 180 + 28))
    lathe("#f6f2e6", [(0.30, -0.02), (0.62, -0.06), (0.66, 0.0), (0.62, 0.05), (0.30, 0.03)], (0.34, -0.50, 0.80), (0.80, 0.80, 1), (62, 0, 28), n=96,
          wave=lambda a, i: (1 + (0.05 * math.sin(a * 22) if 0 < i < 4 else 0), 0.05 * math.cos(a * 22) if 0 < i < 4 else 0), rough=0.8)
    lights((-44, 42), 3.2, 0.35, 1.4, sky="#9a8a70")
    shoot("lion", P45, (0.34, 0, 0.92), span=1.5, pitch=2)


def frogking():
    clear()
    put(load("fish_FrogPrince"), rot=(0, 0, 180 + 34))
    lights((-40, 46), 3.2, 0.4, 1.4, sky="#90a090")
    shoot("frogking", SQ, fit=1.12, pitch=6)


def rex():
    clear()
    put(load("fish_TinyTRex"), rot=(0, 0, 180))
    lights((-40, 40), 2.6, 0.9, 1.0)
    shoot("rex", SQ, fit=1.05, pitch=2)


def family():
    clear()
    put(load("npc_Mum"), (-0.42, 0, 0), (0, 0, 188))
    put(load("npc_Student"), (0.42, 0.1, 0), (0, 0, 172))
    put(load("npc_Edna"), (0.0, 0.62, 0.3), (0, 0, 180))
    fish("Goldfish", -30, 5, (0.02, -0.6, 0.75), 0.42)
    lights((-30, 44), 3.0, 0.5, 1.0)
    shoot("family", (1280, 1024), (0, 0, 1.15), span=1.9, pitch=4)


# ---------------------------------------------------------------- posters: single figures
def single(name, out, yaw, res=SQ, pitch=0, roll=0, cam=0, light=None, fit=1.04):
    clear()
    put(load(name), rot=(pitch, roll, 180 + yaw))
    lights(**(light or dict(key=(-36, 46), power=3.1, fill=0.55, rim=1.8)))
    shoot(out, res, fit=fit, pitch=cam)


def goldies():
    for i, n in enumerate(["Goldfish", "CometGoldfish", "Shubunkin", "MimicGoldfish", "GoldenOrfe", "GooglyGus"]):
        single("fish_" + n, "goldie%d" % i, -90 + [30, 52, -50, 40, -36, 34][i] + (180 if i % 2 else 0) * 0, (512, 512), cam=4)


FISH12 = "Goldfish NeonTetra Guppy Betta Angelfish Discus Clownfish BlueTang Pufferfish Koi Axolotl Lionfish".split()
LAND12 = "LeopardGecko BeardedDragon CrestedGecko PantherChameleon RedeyedTreeFrog PacmanFrog BallPython HermannsTortoise FireSalamander RedkneeTarantula EmperorScorpion TinyTRex".split()


def charts():
    for n in FISH12:
        single("fish_" + n, "side_" + n, 90, (512, 384), cam=2)
    for n in LAND12:
        single("fish_" + n, "top_" + n, 60, (512, 384), cam=38)


def ray():
    single("fish_SpottedEagleRay", "ray_top", 60, (1024, 768), cam=48)


def cast():
    for n, y in (("Goldfish", 90), ("Bananafish", 90), ("Blobfish", 22), ("BoneKoi", 60), ("SirReginaldGillsworthIII", 40), ("ToothyTetra", 56), ("HumanTeethPacu", 58), ("SpottedEagleRay", 40),
                 ("BambooShark", 62), ("AtlanticMudskipper", 90), ("FirebelliedNewt", 90), ("TinyTRex", 90), ("Clownfish", 60), ("GoldenOrfe", 90), ("KuhliLoach", 90), ("Kingfish", 48), ("AbyssalAngler", 52), ("Seahorse", 60),
                 ("LeviathanGuppy", 90), ("LochMess", 90)):
        if os.path.exists(os.path.join(MODELS, "fish_" + n + ".tfx")):
            single("fish_" + n, "c_" + n, y, cam=2)
    single("fish_CherryShrimp", "c_CherryShrimp", 76, cam=6)
    single("fish_SpottedEagleRay", "ray_top", 60, (1024, 768), cam=48)
    single("fish_Koi", "koi_top", 90, (1024, 512), cam=86)
    single("fish_Koi", "koi_top2", 90, (1024, 512), cam=70)
    single("fish_CrestedGecko", "gecko_hang", 0, (512, 1024), pitch=86, cam=0, roll=0)
    for n, y, c in (("Elephant", 32, 4), ("Giraffe", 40, 3), ("Lion", 30, 4), ("Flamingo", 60, 3), ("Penguin", 24, 3), ("Monkey", 20, 3), ("Macaw", 40, 3), ("Panda", 34, 4), ("Tortoise", 40, 8), ("Meerkat", 24, 3)):
        single("zoo_" + n, "z_" + n, y, cam=c)
    for i, y in ((0, 14), (1, -12), (2, 8), (3, 0), (4, 0), (5, 10), (6, 0), (7, 0), (8, -10), (9, 8), (10, -14), (11, 12)):
        single("hero_%d" % i, "h_%d" % i, y, (768, 1024), cam=3)
    for n, y in (("Shark", 10), ("Farmer", -8), ("Dentist", 12), ("Moss", 0), ("Chef", 8), ("Kraken", -8), ("Tanaka", 0), ("Dave", 8), ("Ranger", 0), ("Director", 0), ("Curator", 12)):
        single("npc_" + n, "n_" + n, y, (768, 1024), cam=3)
    for n, y, c in (("Lighthouse", 0, 3), ("PirateShip", 62, 4), ("Submarine", 62, 8), ("FilterCanister", 14, 8), ("Skull", 24, 6), ("Conch", 60, 14), ("RubberDuck", 40, 8), ("Anemone", 0, 12), ("Rowboat", 70, 14), ("Castle", 16, 10),
                    ("Diver", 14, 4), ("Gnome", 0, 4), ("Volcano", 0, 8), ("TreasureChest", 24, 10)):
        single("prop_" + n, "o_" + n, y, cam=c)


MASTERS = [barnaby, pearl, mona, admiral, vincent, kiss, scream, gothic, adam, watch, keeper, lady, baroness, rider, lion, frogking, rex, family]


def masters():
    for f in MASTERS:
        f()


if __name__ == "__main__":
    clear()
    for f in sys.argv[sys.argv.index("--") + 1:]:
        globals()[f]()
    print("DONE", flush=True)
