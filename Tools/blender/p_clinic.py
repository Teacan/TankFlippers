"""Dr. Molar's practice: treatment chair, X-ray machine, steriliser, instruments, plaster jaws, the tooth in the hall. Metres, front = +y."""
from p_gear import *

WHITE, MINT, MINT2, STEEL, STEEL2, NAVY = "#f3f6f7", "#3fb3b8", "#2c8a92", "#c3ccd4", "#8d98a4", "#2b3a4a"
GUM, GUM2, IVORY = "#e8808c", "#c85a6c", "#fff8e6"


def pad(m, c, h, col, R=None, r=0.035):
    m.add(rbox(c, h, r, R), col)


# ------------------------------------------------ the chair: the seat's top is 0.56 m up, the head end points back (-y)
def chair():
    m = Model("DChair")
    m.add(lathe([(0.001, 0.0), (0.34, 0.0), (0.36, 0.012), (0.35, 0.04), (0.12, 0.07), (0.1, 0.1), (0.1, 0.36), (0.16, 0.4), (0.001, 0.4)], 30), WHITE)
    m.add(lathe([(0.102, 0.12), (0.112, 0.125), (0.112, 0.3), (0.102, 0.305)], 24), STEEL2)
    pad(m, (0, 0.12, 0.42), (0.2, 0.36, 0.035), STEEL, None, 0.02)
    pad(m, (0, 0.1, 0.505), (0.27, 0.34, 0.055), MINT)
    leg = rot(-6, 0, 0)
    pad(m, (0, 0.72, 0.47), (0.24, 0.3, 0.05), MINT, leg)
    pad(m, (0, 1.0, 0.44), (0.2, 0.07, 0.055), MINT2, leg)
    # the back lies 38 degrees above the floor
    a = math.radians(38)
    d, n = V(0, -math.cos(a), math.sin(a)), V(0, math.sin(a), math.cos(a))
    back = rot(-38, 0, 0)
    o = V(0, -0.2, 0.52)
    pad(m, tuple(o + d * 0.36 - n * 0.03), (0.26, 0.38, 0.055), MINT, back)
    pad(m, tuple(o + d * 0.36 - n * 0.095), (0.2, 0.34, 0.02), STEEL, back, 0.015)
    for s in (1, -1):
        pad(m, tuple(o + d * 0.36 + n * 0.012 + V(s * 0.225, 0, 0)), (0.045, 0.34, 0.045), MINT2, back)
    pad(m, tuple(o + d * 0.86 - n * 0.02), (0.15, 0.1, 0.05), MINT2, back)
    m.add(tube([tuple(o + d * 0.66 - n * 0.08), tuple(o + d * 0.88 - n * 0.08)], 0.018, 9), STEEL2)
    for s in (1, -1):
        m.add(tube(spline([(s * 0.29, -0.16, 0.5), (s * 0.34, -0.1, 0.66), (s * 0.34, 0.08, 0.7), (s * 0.34, 0.24, 0.69)], 6), 0.02, 10), STEEL2)
        pad(m, (s * 0.34, 0.08, 0.72), (0.045, 0.2, 0.022), NAVY, None, 0.018)
    # the unit beside it: a spittoon with a cup, a pole with the lamp and the tray
    x = 0.62
    m.add(lathe([(0.001, 0.0), (0.17, 0.0), (0.18, 0.015), (0.16, 0.05), (0.12, 0.09), (0.12, 0.6), (0.17, 0.7), (0.17, 0.74), (0.001, 0.74)], 26, (x, -0.1, 0)), WHITE)
    m.add(lathe([(0.001, 0.75), (0.05, 0.752), (0.13, 0.79), (0.165, 0.835), (0.185, 0.835), (0.185, 0.82), (0.15, 0.76), (0.1, 0.735)], 26, (x, -0.02, 0)), lambda P, N: mix(full("#e8f2f4", P), "#8fd8ec", ((P[:, 2] < 0.79) * (N[:, 2] > 0)) * 0.8))
    m.add(tube(spline([(x + 0.12, -0.14, 0.74), (x + 0.12, -0.14, 0.93), (x + 0.1, -0.1, 0.98), (x + 0.04, -0.06, 0.95)], 6), 0.011, 9), STEEL)
    m.add(lathe([(0.026, 0.745), (0.033, 0.83), (0.03, 0.83), (0.024, 0.76), (0.001, 0.757)], 18, (x - 0.1, -0.2, 0)), "#ff8a5a")
    m.add(tube([(x, -0.24, 0.6), (x, -0.24, 1.98)], 0.024, 12), STEEL)
    m.add(sphere((x, -0.24, 1.98), 0.036, 9, 12), STEEL2)
    m.add(tube(spline([(x, -0.24, 1.98), (x - 0.24, -0.34, 2.05), (0.12, -0.5, 1.98), (0.02, -0.52, 1.86)], 8), 0.018, 9), STEEL)
    lampR = rot(-24, 0, 0)
    pad(m, (0, -0.5, 1.8), (0.17, 0.085, 0.045), WHITE, lampR, 0.035)
    m.add(rbox((0, -0.482, 1.758), (0.13, 0.055, 0.006), 0.004, lampR), "#fffbe0", glow=0.95)
    for s in (1, -1):
        m.add(tube([(s * 0.17, -0.5, 1.8), (s * 0.23, -0.5, 1.8)], 0.012, 8), NAVY)
    # the tray swings in over the lap
    m.add(tube([(x, -0.24, 1.02), (x, -0.24, 1.08)], 0.036, 12), STEEL2)
    m.add(tube(spline([(x, -0.24, 1.05), (x + 0.02, 0.1, 1.04), (0.46, 0.4, 0.99)], 7), 0.017, 9), STEEL)
    pad(m, (0.34, 0.45, 0.97), (0.2, 0.13, 0.013), STEEL, None, 0.01)
    pad(m, (0.34, 0.45, 0.986), (0.18, 0.112, 0.004), "#dff2f4", None, 0.003)
    tools(m, (0.34, 0.45, 0.994))
    for i, c in enumerate((MINT, "#ffb52a", "#e8606c")):
        y = 0.52 - 0.055 * i
        m.add(tube([(0.545, y, 0.965), (0.6, y, 1.03)], [0.012, 0.009], 9), c)
        m.add(tube(spline([(0.545, y, 0.965), (0.58, y - 0.02, 0.8), (0.66, y - 0.2, 0.62), (0.66, -0.06, 0.5)], 7), 0.0055, 6), NAVY)
    return prop(m, "clinic")


def tools(m, o, big=1.0):
    """A mirror, a hook, pliers that are far too big and a tooth with a root."""
    O = V(*o)
    T = lambda *p: tuple(O + V(*p) * big)
    m.add(tube([T(-0.13, -0.08, 0.004), T(-0.13, 0.045, 0.004)], 0.004 * big, 7), STEEL2)
    m.add(xf(lathe([(0.001, 0.0), (0.02, 0.0), (0.022, 0.003), (0.02, 0.006), (0.001, 0.006)], 16), T(-0.13, 0.066, 0.002), None, big), "#eafaff")
    m.add(tube(spline([T(-0.085, -0.08, 0.004), T(-0.085, 0.05, 0.004), T(-0.078, 0.07, 0.004), T(-0.064, 0.066, 0.004)], 5), [0.004 * big] * 11 + [0.003 * big] * 4 + [0.0012 * big], 7), STEEL2)
    for s in (1, -1):
        m.add(tube(spline([T(0.02 + s * 0.045, -0.085, 0.006), T(0.02 + s * 0.03, -0.03, 0.006), T(0.02 - s * 0.006, 0.028, 0.008), T(0.02 - s * 0.018, 0.055, 0.008), T(0.02 - s * 0.004, 0.08, 0.008)], 6), 0.0065 * big, 8), "#d8404c")
    m.add(sphere(T(0.02, 0.028, 0.009), 0.011 * big, 7, 10), STEEL)
    tooth(m, T(0.12, 0.0, 0.012), 0.028 * big, rot(90, 0, 30))


def tooth(m, c, s, R=None, col=IVORY):
    """A molar, `s` = half its width."""
    b = Body()
    b.box((0, 0, 0.35), (0.82, 0.74, 0.5), 0.42, 0.1)
    for x in (1, -1):
        for y in (1, -1):
            b.ell((x * 0.5, y * 0.42, 0.78), (0.46, 0.42, 0.34), 0.16)
    for x in (1, -1):
        b.chain([(x * 0.44, 0, 0.1), (x * 0.58, 0, -0.55), (x * 0.42, 0, -1.05)], [0.42, 0.33, 0.13], 0.18)
    P, T, N = b.mesh(0.085, 1500, 1.0, 2)
    m.add(xf((P, T, N), c, R, s), lambda p, n: mix(full(col, p), "#f0d8a8", sstep(0.2, -0.9, ((p - V(*c)) @ (R if R is not None else np.eye(3)))[:, 2] / s) * 0.8))


# ------------------------------------------------ the mascot in the hall: a proud molar with a toothbrush
def mascot():
    m = Model("DMascot")
    m.add(lathe([(0.001, 0.0), (0.42, 0.0), (0.44, 0.02), (0.42, 0.1), (0.36, 0.13), (0.001, 0.13)], 34), MINT2)
    m.add(lathe([(0.375, 0.128), (0.385, 0.135), (0.375, 0.145), (0.001, 0.145)], 34), WHITE)
    b = Body()
    b.box((0, 0, 0.86), (0.27, 0.2, 0.2), 0.15, 0.03, "body")
    for x in (1, -1):
        for y in (1, -1):
            b.ell((x * 0.15, y * 0.09, 1.08), (0.15, 0.13, 0.11), 0.05, "body")
        b.chain([(x * 0.14, 0, 0.74), (x * 0.19, 0, 0.46), (x * 0.16, 0.02, 0.19)], [0.15, 0.115, 0.085], 0.06, "body")
        b.ell((x * 0.17, 0.07, 0.18), (0.1, 0.15, 0.055), 0.02, "body")
    b.chain([(0.3, 0.02, 0.86), (0.42, 0.08, 0.8), (0.46, 0.17, 0.92)], [0.05, 0.043, 0.045], 0.03, "body")
    b.chain([(-0.3, 0.02, 0.88), (-0.41, 0.06, 0.98), (-0.47, 0.1, 1.13)], [0.05, 0.043, 0.045], 0.03, "body")
    b.ell((0.46, 0.18, 0.96), (0.062, 0.06, 0.066), 0.015, "body")
    b.ell((-0.48, 0.11, 1.19), (0.06, 0.055, 0.07), 0.015, "body")

    def paint(P, N, t):
        C = mix(full("#fffdf4", P), "#dfeaf0", sstep(0.4, -0.9, N[:, 2]) * 0.55)
        f = P[:, 1] > 0.12
        for s in (1, -1):
            C = mix(C, "#ffb4b0", sstep(1.0, 0.5, ((P[:, 0] - s * 0.2) / 0.06) ** 2 + ((P[:, 2] - 0.83) / 0.036) ** 2) * f)
        return C
    m.body(b, paint, 0.013, 9000, 1.1)
    for s in (1, -1):
        m.add(sphere((s * 0.095, 0.197, 0.94), (0.047, 0.022, 0.066), 10, 14), "#1b2430")
        m.add(sphere((s * 0.095 - 0.014, 0.2165, 0.964), (0.0145, 0.007, 0.019), 7, 9), "#ffffff")
        m.add(tube(spline([(s * 0.14, 0.196, 1.04), (s * 0.1, 0.207, 1.062), (s * 0.05, 0.207, 1.05)], 5), 0.0095, 7), "#5a4a40")
    # the grin
    X = np.linspace(-0.115, 0.115, 13)
    up = [(x, 0.21 - 0.35 * x * x, 0.842 + 0.4 * x * x) for x in X]
    m.add(tube(up, 0.011, 7), "#a83a48")
    m.add(tube([(x, 0.207 - 0.35 * x * x, 0.80 + 2.6 * x * x) for x in X], 0.011, 7), "#a83a48")
    for i in range(6):
        x = -0.075 + 0.03 * i
        lo = 0.812 + 2.6 * x * x
        hi = 0.838 + 0.4 * x * x
        m.add(rbox((x, 0.208 - 0.35 * x * x, (lo + hi) / 2), (0.0138, 0.008, max(0.004, (hi - lo) / 2)), 0.003), "#ffffff" if i != 3 else "#ffcf4a")
    brush(m, (0.47, 0.2, 0.96), rot(0, 8, 0), 0.62)
    return prop(m, "clinic")


def brush(m, o, R, L, handle=MINT, bristle="#ffffff"):
    """A toothbrush as long as `L`, held in the middle, the bristles look back at its owner (-x)."""
    O = V(*o)
    T = lambda x, y, z: tuple(O + R @ V(x * L, y * L, z * L))
    m.add(tube([T(0, 0, -0.5), T(0, 0, -0.44), T(0, 0, -0.1), T(0, 0, 0.16), T(0, 0, 0.27)], [0.02 * L, 0.033 * L, 0.036 * L, 0.022 * L, 0.019 * L], 12), handle)
    m.add(rbox(T(0, 0, 0.39), (0.018 * L, 0.04 * L, 0.125 * L), 0.014 * L, R), handle)
    for i in range(5):
        m.add(rbox(T(-0.055, 0, 0.3 + 0.045 * i), (0.038 * L, 0.034 * L, 0.018 * L), 0.006 * L, R), bristle if i % 2 == 0 else "#8fe0e6")


def bigbrush():
    """For the wall above the sink: 1.5 m of toothbrush, lying, with a swirl of paste. Its back is at y = 0."""
    m = Model("DBigBrush")
    R = np.array([[0, 0, 1.0], [0, 1.0, 0], [-1.0, 0, 0]]) @ np.eye(3)
    m.add(tube([(-0.75, 0.06, 0), (-0.68, 0.06, 0), (-0.2, 0.06, 0.012), (0.18, 0.06, 0), (0.34, 0.06, 0)], [0.03, 0.052, 0.056, 0.034, 0.03], 16), MINT)
    m.add(tube([(-0.62, 0.105, 0.0), (-0.2, 0.11, 0.012)], [0.016, 0.018], 8), "#ffffff")
    m.add(rbox((0.53, 0.06, 0), (0.2, 0.05, 0.034), 0.026), MINT)
    for i in range(7):
        m.add(rbox((0.38 + 0.05 * i, 0.06, 0.085), (0.021, 0.045, 0.06), 0.008), "#ffffff" if i % 2 else "#8fe0e6")
    P = [(0.36 + 0.34 * t, 0.06 + 0.02 * math.sin(t * 19), 0.165 + 0.022 * math.cos(t * 19)) for t in np.linspace(0, 1, 34)]
    m.add(tube(P + [(0.74, 0.06, 0.2)], [0.02] + [0.034] * 32 + [0.02, 0.004], 11), lambda p, n: mix(full("#ffffff", p), "#ff6a78", sstep(0.35, 0.6, np.sin(p[:, 0] * 90 + p[:, 1] * 60))))
    return prop(m, "clinic")


# ------------------------------------------------ X-ray: a column, a swinging arm with camera and tube, a chin rest. The patient stands at y = 0.45
def xray():
    m = Model("DXray")
    pad(m, (0, 0.05, 0.025), (0.36, 0.36, 0.025), STEEL2, None, 0.02)
    pad(m, (0, -0.2, 1.08), (0.1, 0.075, 1.04), WHITE, None, 0.04)
    pad(m, (0, -0.12, 1.08), (0.05, 0.012, 0.9), "#dbe4e8", None, 0.006)
    pad(m, (0, 0.05, 2.0), (0.11, 0.28, 0.07), WHITE, None, 0.045)
    m.add(lathe([(0.001, 1.9), (0.12, 1.9), (0.13, 1.91), (0.13, 1.94), (0.001, 1.94)], 24, (0, 0.22, 0)), MINT)
    pad(m, (0, 0.22, 1.86), (0.42, 0.08, 0.05), WHITE, None, 0.04)
    pad(m, (-0.36, 0.22, 1.6), (0.075, 0.11, 0.26), WHITE, None, 0.045)
    pad(m, (-0.283, 0.22, 1.55), (0.006, 0.05, 0.12), NAVY, None, 0.004)
    pad(m, (0.37, 0.22, 1.6), (0.055, 0.09, 0.25), WHITE, None, 0.04)
    pad(m, (0.312, 0.22, 1.55), (0.006, 0.065, 0.16), MINT2, None, 0.004)
    pad(m, (0, 0.02, 1.32), (0.05, 0.16, 0.03), STEEL, None, 0.02)
    m.add(lathe([(0.001, 1.34), (0.03, 1.34), (0.055, 1.36), (0.06, 1.385), (0.03, 1.375), (0.001, 1.372)], 18, (0, 0.17, 0)), MINT)
    m.add(tube([(0, 0.17, 1.37), (0, 0.17, 1.45)], 0.007, 7), "#ffffff")
    for s in (1, -1):
        m.add(tube(spline([(s * 0.05, -0.1, 1.24), (s * 0.24, 0.02, 1.22), (s * 0.26, 0.14, 1.24), (s * 0.26, 0.16, 1.4)], 7), 0.016, 9), STEEL)
        m.add(tube([(s * 0.26, 0.155, 1.31), (s * 0.26, 0.16, 1.42)], 0.022, 10), NAVY)
    pad(m, (0.17, -0.17, 1.42), (0.09, 0.016, 0.065), NAVY, None, 0.012)
    m.add(rbox((0.17, -0.152, 1.43), (0.075, 0.002, 0.045), 0.0015), "#9af0ff", glow=0.8)
    m.add(sphere((0.12, -0.15, 1.368), 0.0065, 6, 8), "#58e07a", glow=0.8)
    m.add(sphere((0.15, -0.15, 1.368), 0.0065, 6, 8), "#ff5a5a", glow=0.8)
    return prop(m, "clinic")


def apron():
    """A lead apron on a hook."""
    m = Model("DApron")
    m.add(rbox((0, 0.01, 0.36), (0.05, 0.01, 0.025), 0.006), STEEL)
    m.add(tube(spline([(0, 0.02, 0.36), (0, 0.06, 0.35), (0, 0.065, 0.385)], 4), 0.007, 7), STEEL)
    b = Body()
    b.box((0, 0.045, -0.2), (0.25, 0.022, 0.36), 0.03, 0.02)
    b.box((0, 0.045, 0.2), (0.13, 0.02, 0.14), 0.03, 0.05)
    b.ell((0, 0.045, 0.36), (0.07, 0.08, 0.075), 0.01, cut=True)
    m.body(b, lambda P, N, t: mix(full("#3a6a8a", P), "#8ac0d8", (np.abs(P[:, 2] + 0.05) < 0.014) * 1.0), 0.013, 1800, 1.0)
    return prop(m, "clinic")


def lightbox():
    """The panorama picture of somebody with one tooth too many, lit from behind. 0.9 x 0.42 m, its back at y = 0."""
    m = Model("DLightbox")
    pad(m, (0, 0.025, 0), (0.46, 0.025, 0.22), "#e4eaee", None, 0.012)
    m.add(rbox((0, 0.052, 0), (0.43, 0.002, 0.19), 0.001), "#16324a", glow=0.55)
    f = lambda x, z: (x, 0.056, z)
    jaw = [f(0.38 * math.sin(t), -0.13 + 0.17 * (1 - math.cos(t))) for t in np.linspace(-1.35, 1.35, 23)]
    m.add(tube(jaw, 0.03, 8, 0.14, (0, 1, 0)), "#5a8cae", glow=0.6)
    m.add(tube([(x, y, z + 0.115 - 0.4 * x * x) for x, y, z in jaw[3:-3]], 0.022, 8, 0.14, (0, 1, 0)), "#4a7a9c", glow=0.6)
    for i, t in enumerate(np.linspace(-1.05, 1.05, 14)):
        x, z = 0.35 * math.sin(t), -0.13 + 0.16 * (1 - math.cos(t))
        k = 1.25 if abs(t) > 0.6 else 1.0
        gold = i == 4
        for up in (0, 1):
            zz = z + (0.036 if up == 0 else 0.082 - 0.12 * x * x)
            m.add(sphere((x, 0.0585, zz), (0.0125 * k, 0.003, 0.021), 6, 9), "#ffffff" if gold and up else "#cfeaf6", glow=0.85)
            s = -1 if up == 0 else 1
            m.add(tube([(x, 0.0585, zz + s * 0.012), (x * 1.02, 0.0585, zz + s * 0.045)], [0.008 * k, 0.002], 6, 0.4, (0, 1, 0)), "#a8d0e4", glow=0.75)
    # the one that grew sideways
    m.add(sphere((0.315, 0.0585, 0.03), (0.026, 0.003, 0.014), 6, 9), "#ffd0c8", glow=0.9)
    m.add(tube([(0.37 * math.cos(t) * 0.14 + 0.315, 0.06, 0.03 + 0.038 * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 17)], 0.0035, 5), "#ff4a4a", glow=0.9)
    return prop(m, "clinic")


# ------------------------------------------------ the little things
def cart():
    """A trolley with drawers; on it everything nobody wants to see."""
    m = Model("DCart")
    pad(m, (0, 0, 0.44), (0.24, 0.2, 0.34), WHITE, None, 0.02)
    for i in range(4):
        z = 0.2 + 0.155 * i
        m.add(rbox((0, 0.202, z), (0.215, 0.006, 0.066), 0.005), "#e2ecee" if i else MINT)
        m.add(rbox((0, 0.214, z + 0.03), (0.075, 0.007, 0.008), 0.005), STEEL2)
    for x in (1, -1):
        for y in (1, -1):
            m.add(tube([(x * 0.19, y * 0.15, 0.1), (x * 0.19, y * 0.15, 0.06)], 0.012, 8), STEEL2)
            m.add(xf(lathe([(0.001, -0.014), (0.036, -0.014), (0.04, 0.0), (0.036, 0.014), (0.001, 0.014)], 14), (x * 0.19, y * 0.15, 0.04), rot(0, 90, 0)), NAVY)
    pad(m, (0, 0, 0.795), (0.26, 0.22, 0.014), STEEL, None, 0.01)
    tools(m, (-0.06, 0.03, 0.81), 1.15)
    m.add(lathe([(0.001, 0.0), (0.03, 0.0), (0.034, 0.004), (0.034, 0.075), (0.031, 0.075), (0.03, 0.01), (0.001, 0.008)], 18, (0.18, -0.1, 0.81)), "#8fe0e6")
    for i, c in enumerate(("#ff8a5a", "#ffb52a", MINT)):
        m.add(tube([(0.18 + 0.01 * (i - 1), -0.1, 0.82), (0.18 + 0.034 * (i - 1), -0.1 + 0.012 * i, 0.93)], 0.0055, 7), c)
    return prop(m, "clinic")


def steri():
    """The steriliser: a round door with a window, a gauge and a lever."""
    m = Model("DSteri")
    pad(m, (0, 0, 0.21), (0.27, 0.24, 0.19), WHITE, None, 0.035)
    for x in (1, -1):
        for y in (1, -1):
            m.add(tube([(x * 0.21, y * 0.18, 0.0), (x * 0.21, y * 0.18, 0.03)], 0.02, 9), NAVY)
    R = rot(-90, 0, 0)
    m.add(xf(lathe([(0.001, 0.0), (0.135, 0.0), (0.15, 0.01), (0.15, 0.035), (0.13, 0.045), (0.085, 0.048), (0.08, 0.04), (0.001, 0.04)], 30), (-0.075, 0.236, 0.21), R), lambda P, N: mix(full(STEEL, P), "#ffb27a", (np.hypot(P[:, 0] + 0.075, P[:, 2] - 0.21) < 0.079) * 1.0))
    m.add(tube([(0.055, 0.285, 0.3), (0.055, 0.29, 0.13)], 0.014, 9), NAVY)
    m.add(rbox((0.175, 0.241, 0.32), (0.062, 0.004, 0.03), 0.002), "#9af0ff", glow=0.75)
    for i, c in enumerate(("#58e07a", "#ffb52a", "#ff5a5a")):
        m.add(sphere((0.135 + 0.04 * i, 0.243, 0.245), 0.011, 7, 9), c, glow=0.5)
    m.add(xf(lathe([(0.001, 0.0), (0.036, 0.0), (0.038, 0.008), (0.001, 0.009)], 20), (0.175, 0.24, 0.165), R), "#ffffff")
    m.add(tube([(0.175, 0.251, 0.165), (0.192, 0.251, 0.186)], 0.003, 5), "#e8404c")
    return prop(m, "clinic")


def arch(m, up, open_, s, gum, teeth, o=(0, 0, 0), gold=-1):
    """One row of teeth in its gum: a horseshoe, `up` = hanging down from above."""
    k = -1.0 if up else 1.0
    R = rot(open_ if up else 0, 0, 0)
    G = [(0.9 * math.sin(t), 0.95 * math.cos(t) - 0.25, 0.0) for t in np.linspace(-1.62, 1.62, 19)]
    piv = V(0, -0.9, 0.0)
    T = lambda p: tuple(V(*o) + s * (R @ (V(*p) - piv) + piv + V(0, 0, 0.16 if up else 0)))
    base = [(x, y, k * -0.13) for x, y, z in G]
    m.add(tube([T(p) for p in base], 0.2 * s, 10), gum)
    m.add(tube([T((x, y, k * -0.27)) for x, y, z in G], 0.19 * s, 10), gum)
    for i, t in enumerate(np.linspace(-1.5, 1.5, 12)):
        w = 0.135 if 3 < i < 8 else 0.155
        c = T((0.9 * math.sin(t), 0.95 * math.cos(t) - 0.25, k * 0.05))
        m.add(rbox(c, (w * s, 0.085 * s if 3 < i < 8 else 0.13 * s, 0.15 * s), 0.05 * s, R @ rot(0, 0, -math.degrees(t))), "#ffc93a" if i == gold else teeth)


def jaws():
    """A demonstration jaw, open, on a stand: as big as a head."""
    m = Model("DJaws")
    m.add(lathe([(0.001, 0.0), (0.1, 0.0), (0.105, 0.008), (0.09, 0.022), (0.001, 0.022)], 24), NAVY)
    m.add(tube([(0, -0.07, 0.02), (0, -0.085, 0.13)], 0.01, 9), STEEL)
    arch(m, False, 0, 0.1, GUM, IVORY, (0, 0, 0.075), 9)
    arch(m, True, 30, 0.1, GUM, IVORY, (0, 0, 0.09))
    return prop(m, "clinic")


def plaster():
    """Three casts out of white and yellow plaster for a shelf (each 10 cm)."""
    m = Model("DPlaster")
    for x, c, op in ((-0.14, "#f0ece0", 0), (0.0, "#e8d8a0", 16), (0.14, "#dfe6ea", 8)):
        arch(m, False, 0, 0.048, c, c, (x, 0, 0.026))
        arch(m, True, op, 0.048, c, c, (x, 0, 0.032))
    return prop(m, "clinic")


def glassteeth():
    """Somebody's teeth in a glass of water."""
    m = Model("DGlassTeeth")
    m.add(lathe([(0.001, 0.0), (0.036, 0.0), (0.04, 0.004), (0.044, 0.1), (0.041, 0.1), (0.037, 0.008), (0.001, 0.007)], 22), "#a8e0f0")
    arch(m, False, 0, 0.026, GUM2, "#ffffff", (0, 0, 0.1))
    arch(m, True, 20, 0.026, GUM2, "#ffffff", (0, 0, 0.104), 5)
    return prop(m, "clinic")


def stool():
    m = Model("DStool")
    for i in range(5):
        a = 2 * math.pi * i / 5
        m.add(tube([(0, 0, 0.1), (0.24 * math.cos(a), 0.24 * math.sin(a), 0.065)], [0.02, 0.014], 8), STEEL2)
        m.add(sphere((0.24 * math.cos(a), 0.24 * math.sin(a), 0.032), 0.032, 8, 10), NAVY)
    m.add(tube([(0, 0, 0.08), (0, 0, 0.47)], 0.024, 12), STEEL)
    m.add(lathe([(0.001, 0.46), (0.17, 0.465), (0.195, 0.49), (0.195, 0.52), (0.17, 0.545), (0.001, 0.55)], 28), MINT)
    return prop(m, "clinic")


def cooler():
    m = Model("DCooler")
    pad(m, (0, 0, 0.47), (0.16, 0.155, 0.47), WHITE, None, 0.03)
    pad(m, (0, 0.135, 0.68), (0.11, 0.03, 0.1), NAVY, None, 0.02)
    for s, c in ((1, "#e8505c"), (-1, "#3a9ae0")):
        m.add(tube([(s * 0.045, 0.16, 0.74), (s * 0.045, 0.195, 0.725)], 0.013, 8), c)
    pad(m, (0, 0.175, 0.585), (0.1, 0.03, 0.01), STEEL2, None, 0.006)
    m.add(lathe([(0.05, 0.94), (0.06, 0.97), (0.135, 1.03), (0.14, 1.06), (0.132, 1.12), (0.14, 1.14), (0.132, 1.2), (0.14, 1.22), (0.138, 1.31), (0.11, 1.345), (0.001, 1.35)], 26), lambda P, N: mix(full("#6ac4ee", P), "#d4f2fc", sstep(1.235, 1.24, P[:, 2]) * 0.8))
    for i in range(3):
        m.add(lathe([(0.026, 0.0), (0.033, 0.06), (0.03, 0.06), (0.024, 0.005)], 14, (0.19, -0.04 + 0.0 * i, 0.62 + 0.024 * i)), "#ffffff")
    return prop(m, "clinic")


def magazines():
    """The pile that has lain here since 2009."""
    m = Model("DMagazines")
    cols = ("#e8606c", "#3a9ae0", "#ffb52a", "#58b07a", "#8a5ac8", "#f0ece4")
    for i, (x, y, a) in enumerate(((0, 0, 8), (0.012, -0.01, -14), (-0.01, 0.008, 22), (0.3, 0.05, -30), (0.31, 0.04, 6), (-0.3, -0.03, 40))):
        z = 0.005 + 0.0105 * (i if i < 3 else i - 3 if i < 5 else 0)
        R = rot(0, 0, a)
        m.add(rbox((x, y, z), (0.105, 0.145, 0.0048), 0.002, R), cols[i])
        m.add(rbox(tuple(V(x, y, z + 0.0052) + R @ V(0, 0.095, 0)), (0.085, 0.026, 0.0006), 0.0004, R), "#ffffff")
        m.add(xf(sphere((0, 0, 0), (0.05, 0.055, 0.0011), 5, 14), tuple(V(x, y, z + 0.005) + R @ V(0.008, -0.03, 0)), R), "#ffe0c0")
    return prop(m, "clinic")


def beads():
    """The wire toy with wooden beads every waiting room has."""
    m = Model("DBeads")
    pad(m, (0, 0, 0.025), (0.24, 0.16, 0.025), "#d8a868", None, 0.018)
    W = [("#e8505c", [(-0.2, -0.05, 0.04), (-0.19, -0.05, 0.3), (-0.05, 0.05, 0.38), (0.02, -0.06, 0.18), (0.12, 0.04, 0.34), (0.2, 0.05, 0.04)]),
         ("#3a9ae0", [(-0.18, 0.08, 0.04), (-0.12, 0.1, 0.24), (0.0, 0.08, 0.14), (0.1, -0.06, 0.28), (0.19, -0.08, 0.04)]),
         ("#ffb52a", [(-0.08, -0.11, 0.04), (-0.08, -0.1, 0.2), (0.03, -0.1, 0.26), (0.08, -0.11, 0.04)])]
    for k, (c, p) in enumerate(W):
        q = spline(p, 8)
        m.add(tube(q, 0.005, 7), c)
        for i in (3, 5, 7, len(q) // 2, len(q) // 2 + 3):
            a = q[i]
            m.add(sphere(tuple(a), 0.019 if i % 2 else 0.016, 8, 10), ("#58b07a", "#ff8a5a", "#8a5ac8", "#ffd84a", "#e8606c")[(i + k) % 5])
    return prop(m, "clinic")


ALL = [chair, stool, mascot, bigbrush, xray, apron, lightbox, cart, steri, jaws, plaster, glassteeth, cooler, magazines, beads]
