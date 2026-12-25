"""The vet case of the treatment jobs (docs/VET.md): body, lid with the symptom chart, and the six remedies that stand in its foam.
   go.sh vet.png 4 "[(22,28)]" "(1800,900)" p_vet.case p_vet.drops ...  (EXTRA="p_decor p_gear p_vet")

   Seen from the front (+y), the columns are the homes: fish left (+x), reptiles in the middle, amphibians right (-x); back row, front row.
   SLOTS, HINGE and FOAM are copied into Gameplay/Views/VetCaseView.cs."""
from p_gear import *

W, D, H, LID = 0.235, 0.15, 0.088, 0.080        # half width, half depth, height of the body, height of the lid
FOAM = 0.052                                    # top of the foam
STAND = 0.030                                   # where the bottom of a remedy is: 2 cm deep in the foam
HINGE = (0.0, -D + 0.004, H)
COLS = dict(ich="#2f8fe8", rot="#f5b82e", bone="#ff7f32", shed="#46b86a", fungus="#8f5fd8", red="#e5484d")
SLOTS = [("ich", 0.148, -0.066), ("rot", 0.148, 0.05), ("bone", 0.0, 0.05), ("shed", 0.0, -0.066), ("fungus", -0.148, -0.066), ("red", -0.148, 0.05)]
SHELL, TRIM, DARK, FOAMC = "#f6f8f9", "#1fa39a", "#17756f", "#37474f"


# ------------------------------------------------ building blocks
def ring(w, d, r, n=7):
    """A rounded rectangle, counter-clockwise."""
    r = max(r, 0.0015)
    out = []
    for cx, cy, a0 in ((w - r, d - r, 0), (-w + r, d - r, 90), (-w + r, -d + r, 180), (w - r, -d + r, 270)):
        for a in np.radians(np.linspace(a0, a0 + 90, n)):
            out.append((cx + r * np.cos(a), cy + r * np.sin(a)))
    return np.array(out)


def shell(w, d, r, prof, crease=0.75, cap=True):
    """Lathe for boxes: prof = [(inset, z), ...], the outline is a rounded rectangle instead of a circle."""
    bm = bmesh.new()
    rows = [[bm.verts.new((x, y, z)) for x, y in ring(w - i, d - i, r - i)] for i, z in prof]
    n = len(rows[0])
    for a, b in zip(rows, rows[1:]):
        for k in range(n):
            bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    if cap:
        bm.faces.new(rows[0][::-1])
        bm.faces.new(rows[-1])
    return from_bm(bm, crease=crease)


def disc(c, r, h=0.0006, n=20, R=None, sy=1.0):
    """A thin round chip lying in the xy plane."""
    p = lathe([(0.0002, h), (r - 0.0004, h), (r, h * 0.4), (r, -h), (0.0002, -h)], n)
    return xf(p, c, R, (1.0, sy, 1.0))


def plate(c, w, d, h=0.0006, r=0.003):
    return xf(shell(w, d, r, [(0.0003, -h), (0, 0), (0.0003, h)]), c)


def cross(m, c, s, col, up, h=0.0016):
    """The vet's cross; `up` = R that turns the xy plane to where it sits."""
    for w, d in ((s, s * 0.34), (s * 0.34, s)):
        m.add(xf(shell(w, d, s * 0.1, [(0.0006, 0), (0.0004, h), (0.0012, h + 0.0004)]), c, up), col)
        h += 0.00015


# ------------------------------------------------ the case
def body_(m):
    m.add(shell(W, D, 0.034, [(0.016, 0.0), (0.005, 0.003), (0.0, 0.012), (0.0, H - 0.004), (0.0015, H), (0.0075, H), (0.0095, H - 0.004), (0.0095, FOAM - 0.004)]), SHELL)
    m.add(xf(shell(W + 0.0025, D + 0.0025, 0.036, [(0.0026, 0.0), (0.0, 0.0008), (0.0, 0.0077), (0.0026, 0.0085)], cap=False), (0, 0, 0.02)), TRIM)
    m.add(shell(W - 0.0098, D - 0.0098, 0.026, [(0.0, FOAM - 0.006), (0.0, FOAM - 0.002), (0.0022, FOAM)]), lambda P, N: mix(full(FOAMC, P), "#2a363d", noise(P, 260, 3) * 0.6))
    for sx in (1, -1):
        for sy in (1, -1):
            m.add(lathe([(0.0008, -0.004), (0.013, -0.004), (0.015, -0.001), (0.015, 0.004)], 14, (sx * (W - 0.05), sy * (D - 0.04), 0.0)), "#2b2f38")
    # a hole for every remedy, a dot of its colour in front of it
    for k, x, y in SLOTS:
        m.add(disc((x, y, FOAM + 0.0003), 0.0285, 0.0005, 26), "#1b242a")
        m.add(lathe([(0.0275, 0.0), (0.0275, 0.0016), (0.0305, 0.0016), (0.0312, 0.0)], 26, (x, y, FOAM)), "#4d606b")
        m.add(plate((x, y + 0.041, FOAM + 0.0008), 0.016, 0.0042, 0.0009, 0.004), COLS[k])
    tools_(m)
    # front: cross and the lower half of the latches
    cross(m, (0, D + 0.0002, 0.052), 0.017, TRIM, rot(-90, 0, 0))
    for s in (1, -1):
        m.add(rbox((s * 0.125, D + 0.003, H - 0.018), (0.02, 0.005, 0.011), 0.003), "#c4ccd2")


def tools_(m):
    """Between the columns: bandage, thermometer, tweezers, magnifying glass."""
    z = FOAM
    x = 0.074
    m.add(xf(lathe([(0.004, -0.02), (0.0165, -0.02), (0.0172, -0.018), (0.0172, 0.018), (0.0165, 0.02), (0.004, 0.02), (0.004, -0.02)], 22), (x, -0.066, z + 0.0085), rot(90, 0, 0)),
          lambda P, N: mix(full("#fff6e6", P), "#e8d8bc", (np.sin(np.arctan2(P[:, 2] - z - 0.0085, P[:, 0] - x) * 1.0 + np.hypot(P[:, 0] - x, P[:, 2] - z - 0.0085) * 3200) > 0.55) * 0.8))
    m.add(tube([(x, 0.0, z + 0.003), (x, 0.052, z + 0.003), (x, 0.098, z + 0.003)], [0.0052, 0.0052, 0.0026], 10), "#ffffff")
    m.add(rbox((x, 0.014, z + 0.0075), (0.0032, 0.011, 0.001), 0.0008), "#7fe0a8", glow=0.55)
    m.add(tube([(x, 0.095, z + 0.003), (x, 0.106, z + 0.003)], [0.0026, 0.0018], 8), "#c4ccd2")
    x = -0.074
    for s in (1, -1):
        m.add(tube(spline([(x, 0.0, z + 0.003), (x + s * 0.0062, 0.03, z + 0.003), (x + s * 0.0055, 0.062, z + 0.003), (x + s * 0.0008, 0.1, z + 0.003)], 5), [0.0026, 0.003, 0.0026, 0.0011], 7), "#aab6bf")
    a = np.linspace(0, 2 * np.pi, 22)
    m.add(tube(np.stack([x + np.cos(a) * 0.0165, -0.083 + np.sin(a) * 0.0165, np.full(22, z + 0.004)], -1), 0.0027, 7, cap=False), "#2b2f38")
    m.add(disc((x, -0.083, z + 0.004), 0.0155, 0.0008), "#cfeef6")
    m.add(tube([(x, -0.066, z + 0.004), (x, -0.032, z + 0.004)], [0.003, 0.0042], 9), TRIM)


def lid_(m):
    """In the closed pose, so the closed case is body + lid; the export moves it to its hinge."""
    z = H
    m.add(xf(shell(W, D, 0.034, [(0.0095, LID - 0.0065), (0.0095, 0.004), (0.0075, 0.0004), (0.0015, 0.0004), (0.0, 0.004), (0.0, LID - 0.016), (0.0045, LID - 0.005), (0.016, LID)]), (0, 0, z)), SHELL)
    m.add(xf(shell(W + 0.0025, D + 0.0025, 0.036, [(0.0026, 0.0), (0.0, 0.0008), (0.0, 0.0077), (0.0026, 0.0085)], cap=False), (0, 0, z + 0.022)), TRIM)
    # emblem and handle on top
    m.add(xf(shell(0.052, 0.052, 0.014, [(0, 0), (0.0, 0.0012), (0.0008, 0.0018)]), (0.13, 0.0, z + LID)), TRIM)
    cross(m, (0.13, 0.0, z + LID + 0.0018), 0.034, "#ffffff", None)
    paw_(m, (-0.13, -0.004, z + LID + 0.0002))
    for s in (1, -1):
        m.add(rbox((s * 0.062, 0, z + LID + 0.004), (0.011, 0.015, 0.006), 0.003), DARK)
    m.add(tube(spline([(-0.062, 0, z + LID + 0.006), (-0.058, 0, z + LID + 0.031), (-0.04, 0, z + LID + 0.041), (0.04, 0, z + LID + 0.041), (0.058, 0, z + LID + 0.031), (0.062, 0, z + LID + 0.006)], 6),
               [0.0072, 0.0082, 0.0095, 0.0098, 0.0095, 0.0082, 0.0072], 11), DARK)
    for s in (1, -1):
        m.add(rbox((s * 0.125, D + 0.0035, z + 0.007), (0.0155, 0.0045, 0.013), 0.003), TRIM)
        m.add(tube([(s * 0.19 - 0.018, -D - 0.001, z), (s * 0.19 + 0.018, -D - 0.001, z)], 0.0052, 10), "#aab6bf")
    chart_(m, z + LID - 0.0075)


def paw_(m, c):
    x, y, z = c
    m.add(disc((x, y + 0.012, z + 0.0007), 0.0185, 0.0009, 22, sy=0.84), TRIM)
    for dx, dy, r in ((-0.0235, 0.007, 0.0072), (-0.0088, 0.0195, 0.0082), (0.0088, 0.0195, 0.0082), (0.0235, 0.007, 0.0072)):
        m.add(disc((x + dx, y - dy, z + 0.0007), r, 0.0009, 16, sy=1.25), TRIM)


# ------------------------------------------------ the chart in the lid: which sign, which colour
def chart_(m, z):
    """A card that looks down (-z) while the case is shut and at you when it is open; up on the card = +y."""
    m.add(plate((0, 0, z), W - 0.012, D - 0.012, 0.0008, 0.024), "#fdfaf2")
    zz = z - 0.0014
    for k, x, y in SLOTS:
        yy = 0.056 if y < 0 else -0.05
        m.add(plate((x, yy, zz), 0.063, 0.044, 0.0005, 0.01), {"ich": "#d8ecfb", "rot": "#fdf0cc", "bone": "#ffe3d0", "shed": "#d9f2e0", "fungus": "#e8dffa", "red": "#fbdcdc"}[k])
        m.add(plate((x, yy - 0.0345, zz - 0.0009), 0.026, 0.0052, 0.0005, 0.005), COLS[k])
        SIGNS[k](m, x, yy + 0.007, zz - 0.0012)


def chip(m, x, y, z, r, col, sy=1.0, a=0.0):
    m.add(disc((x, y, z), r, 0.0005, 18, rot(0, 0, a), sy), col)


def fishsign(m, x, y, z, col, fins):
    """A fish that swims to the reader's left (+x)."""
    m.add(leafplate([(-0.022, 0), (-0.045, 0.019), (-0.041, 0.0), (-0.045, -0.019)], x, y, z), fins)
    m.add(leafplate([(0.012, 0.012), (-0.004, 0.027), (-0.016, 0.022), (-0.012, 0.01)], x, y, z), fins)
    m.add(leafplate([(0.004, -0.012), (-0.008, -0.024), (-0.014, -0.02), (-0.009, -0.01)], x, y, z), fins)
    chip(m, x + 0.004, y, z - 0.0007, 0.0335, col, 0.52)
    chip(m, x + 0.0245, y + 0.004, z - 0.0014, 0.0037, "#1c2530")


def leafplate(pts, x, y, z, h=0.0005):
    """A flat polygon."""
    bm = bmesh.new()
    top = [bm.verts.new((x + p[0], y + p[1], z - h)) for p in pts]
    bot = [bm.verts.new((x + p[0], y + p[1], z + h)) for p in pts]
    n = len(pts)
    bm.faces.new(top)
    bm.faces.new(bot[::-1])
    for i in range(n):
        bm.faces.new((top[(i + 1) % n], top[i], bot[i], bot[(i + 1) % n]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return from_bm(bm)


def s_ich(m, x, y, z):
    fishsign(m, x, y, z, "#3b7fc4", "#2a5f9c")
    for dx, dy in ((0.012, 0.009), (0.001, 0.002), (0.013, -0.006), (-0.009, 0.0075), (-0.012, -0.005), (0.002, -0.011), (-0.02, 0.001), (0.004, 0.0125), (-0.036, 0.007), (-0.037, -0.007)):
        chip(m, x + dx, y + dy, z - 0.0016, 0.0024, "#ffffff")


def s_rot(m, x, y, z):
    fishsign(m, x, y, z, "#e0a63a", "#c98a24")
    for px, py in ((-0.045, 0.019), (-0.047, 0.009), (-0.046, -0.002), (-0.047, -0.011), (-0.044, -0.02), (-0.004, 0.0275), (-0.013, 0.025), (-0.009, -0.025)):
        chip(m, x + px, y + py, z - 0.0012, 0.0042, "#b8352c")
    for px, py in ((-0.0475, 0.014), (-0.048, 0.003), (-0.0475, -0.0065), (-0.0475, -0.016), (-0.009, 0.0285)):
        chip(m, x + px, y + py, z - 0.0019, 0.0028, "#fdf0cc")


def lizardsign(m, x, y, z, col, bent=False):
    m.add(xf(tube(spline([(-0.014, 0.0, 0), (-0.032, 0.004, 0), (-0.046, -0.006, 0), (-0.05, -0.016, 0)], 5), [0.0085, 0.006, 0.0038, 0.0015], 8, 0.1), (x, y, z)), col)
    chip(m, x, y, z - 0.0007, 0.0205, col, 0.52)
    chip(m, x + 0.028, y + 0.005, z - 0.001, 0.0125, col, 0.72, 8)
    chip(m, x + 0.032, y + 0.0085, z - 0.0018, 0.0024, "#1c2530")
    for lx, out in ((0.012, 0.007), (-0.011, -0.004)):
        for s in (1, -1):
            k = [(lx, s * 0.006, 0), (lx + out * 0.8, s * 0.018, 0), (lx + (out * 0.2 if bent else out * 1.8), s * 0.026, 0)]
            m.add(xf(tube(k, [0.0044, 0.0036, 0.003], 7, 0.12), (x, y, z)), col)


def s_bone(m, x, y, z):
    lizardsign(m, x, y, z, "#d9793a", True)
    # a bone in its belly, cracked
    for s in (1, -1):
        m.add(leafplate([(s * 0.0012, 0.0024), (s * 0.0125, 0.0024), (s * 0.0125, -0.0024), (s * 0.0026, -0.0024)], x, y, z - 0.0016), "#fffaf0")
        chip(m, x + s * 0.0135, y + 0.0028, z - 0.0018, 0.0034, "#fffaf0")
        chip(m, x + s * 0.0135, y - 0.0028, z - 0.0018, 0.0034, "#fffaf0")


def s_shed(m, x, y, z):
    lizardsign(m, x, y, z, "#3f9a5c")
    for dx, dy, r, a in ((0.007, 0.002, 0.0072, 20), (-0.008, 0.0035, 0.006, -30), (-0.002, -0.0055, 0.0052, 10), (-0.0275, 0.003, 0.0045, 0), (0.0235, 0.0025, 0.0046, 40)):
        chip(m, x + dx, y + dy, z - 0.0018, r, "#fff8e8", 0.7, a)


def frogsign(m, x, y, z, col, legs, belly):
    for s in (1, -1):
        m.add(xf(tube(spline([(s * 0.013, -0.009, 0), (s * 0.034, -0.004, 0), (s * 0.026, -0.0215, 0), (s * 0.041, -0.024, 0)], 5), [0.0085, 0.0074, 0.005, 0.0038], 8, 0.1), (x, y, z)), legs)
        m.add(xf(tube(spline([(s * 0.014, 0.004, 0), (s * 0.027, 0.008, 0), (s * 0.033, 0.0185, 0)], 5), [0.0052, 0.0042, 0.0034], 8, 0.1), (x, y, z)), col)
    chip(m, x, y - 0.003, z - 0.0007, 0.0205, col, 0.95)
    chip(m, x, y - 0.0085, z - 0.0014, 0.0135, belly, 0.85)
    for s in (1, -1):
        chip(m, x + s * 0.0105, y + 0.0175, z - 0.0012, 0.0062, col)
        chip(m, x + s * 0.0105, y + 0.0182, z - 0.0019, 0.003, "#1c2530")


def s_fungus(m, x, y, z):
    frogsign(m, x, y, z, "#6aa84a", "#6aa84a", "#cfe0a4")
    for dx, dy, r in ((-0.0115, 0.006, 0.0052), (0.009, -0.001, 0.0062), (-0.004, -0.0125, 0.0055), (0.028, -0.006, 0.0042), (-0.03, -0.005, 0.0046), (0.0, 0.0085, 0.0036)):
        chip(m, x + dx, y + dy, z - 0.0021, r, "#8a5a3c")
        chip(m, x + dx + 0.0008, y + dy + 0.0006, z - 0.0027, r * 0.55, "#d8c8b8")


def s_red(m, x, y, z):
    frogsign(m, x, y, z, "#6aa84a", "#d8433c", "#ea6a5c")
    for dx, dy in ((-0.0045, -0.006), (0.004, -0.0095), (-0.002, -0.0135), (0.0065, -0.004), (0.03, -0.007), (-0.031, -0.0075)):
        chip(m, x + dx, y + dy, z - 0.0021, 0.0016, "#a01c1c")


SIGNS = dict(ich=s_ich, rot=s_rot, bone=s_bone, shed=s_shed, fungus=s_fungus, red=s_red)


def case():
    m = Model("VetCase")
    body_(m)
    lid_(m)
    return prop(m, "gear")


def casebody():
    m = Model("VetCaseBody")
    body_(m)
    return prop(m, "gear")


def caselid():
    m = Model("VetCaseLid")
    lid_(m)
    for q in m.pieces:
        c = eval_paint(q, q["m"][0], q["m"][2])
        q["m"] = xf(q["m"], (-HINGE[0], -HINGE[1], -HINGE[2]))
        q["paint"] = (lambda col: lambda P, N: col)(c)
    return prop(m, "gear")


# ------------------------------------------------ the six remedies: origin = bottom centre, about 2.5 cm of each stand in the foam
def label(m, r, z0, z1, col, sign, tilt=0.0):
    """A paper label round a bottle with a stripe of the colour code and a little sign on the front."""
    zc = z1 - 0.0065
    m.add(lathe([(r, z0), (r + 0.0006, z0 + 0.0006), (r + 0.0006, zc)], 26), "#fdfaf2")
    m.add(lathe([(r + 0.0006, zc), (r + 0.0006, z1 - 0.0006), (r, z1)], 26), col)
    sign(m, r + 0.0012, zc - 0.0125)


def dots(col, back, spots):
    """A round badge on the label with a few dots in it."""
    def f(m, y, z):
        R = rot(-90, 0, 0)
        m.add(disc((0, y, z), 0.0092, 0.0007, 20, R), back)
        for x, h, r in spots:
            m.add(disc((x, y + 0.0009, z + h), r, 0.0005, 12, R), col)
    return f


def drops():
    """White spot: a blue dropper bottle."""
    m = Model("VetDrops")
    glass = lambda P, N: mix(full("#1f6fd0", P), "#123f8a", sstep(0.05, 0.0, P[:, 2]) * 0.7)
    m.add(lathe([(0.0008, 0.0), (0.021, 0.0006), (0.0235, 0.004), (0.0235, 0.056), (0.0205, 0.0655), (0.0105, 0.071), (0.0098, 0.077)], 24), glass)
    label(m, 0.0236, 0.014, 0.052, COLS["ich"], dots("#ffffff", COLS["ich"], ((-0.004, 0.002, 0.0017), (0.003, 0.0045, 0.0017), (0.0008, -0.0015, 0.0017), (0.0052, -0.002, 0.0015), (-0.0035, -0.0045, 0.0015))))
    m.add(lathe([(0.0118, 0.0735), (0.0132, 0.0745), (0.0132, 0.0865), (0.0118, 0.0885)], 20), "#f4f6f8")
    for i in range(10):
        a = i / 10 * 2 * np.pi
        m.add(rbox((np.cos(a) * 0.0132, np.sin(a) * 0.0132, 0.0805), (0.0012, 0.0012, 0.005), 0.0006), "#d8dee3")
    m.add(lathe([(0.0088, 0.0875), (0.0092, 0.091), (0.0086, 0.104), (0.0062, 0.1105), (0.0008, 0.112)], 18), "#20242c")
    return prop(m, "gear")


def jar():
    """Fin rot: an amber jar with a sprinkle lid."""
    m = Model("VetJar")
    m.add(lathe([(0.0008, 0.0), (0.0235, 0.0008), (0.026, 0.004), (0.026, 0.055), (0.0225, 0.0605)], 26), lambda P, N: mix(full("#e89a24", P), "#fff0c8", sstep(0.034, 0.03, P[:, 2] + noise(P, 130, 2) * 0.006) * 0.75))
    label(m, 0.0261, 0.012, 0.047, COLS["rot"], dots("#b8352c", COLS["rot"], ((-0.0045, 0.0036, 0.002), (-0.0052, 0.0, 0.002), (-0.0045, -0.0036, 0.002), (0.0022, 0.0, 0.0036))))
    m.add(lathe([(0.0262, 0.0585), (0.0272, 0.0605), (0.0272, 0.0725), (0.0245, 0.0765), (0.0008, 0.0775)], 26), "#fbfcfd")
    for i in range(18):
        a = i / 18 * 2 * np.pi
        m.add(rbox((np.cos(a) * 0.0272, np.sin(a) * 0.0272, 0.0662), (0.0013, 0.0013, 0.005), 0.0006), "#dfe5ea")
    for i in range(7):
        a = i / 6 * 2 * np.pi
        r = 0.0 if i == 6 else 0.0115
        m.add(disc((np.cos(a) * r, np.sin(a) * r, 0.0779), 0.0026, 0.0004, 10), "#5a4a20")
    return prop(m, "gear")


def syringe():
    """Bone disease: calcium with vitamin D3 in a syringe without a needle, standing on its plunger."""
    m = Model("VetSyringe")
    m.add(lathe([(0.0008, 0.0), (0.0135, 0.0004), (0.0145, 0.002), (0.0135, 0.0042), (0.0008, 0.0046)], 22), "#f4f6f8")
    for a in (0, 90):
        m.add(rbox((0, 0, 0.022), (0.0068, 0.0015, 0.019), 0.0006, rot(0, 0, a)), "#e2e8ec")
    m.add(rbox((0, 0, 0.0375), (0.0265, 0.0105, 0.0019), 0.0015), "#dce8ee")
    m.add(lathe([(0.0008, 0.0395), (0.0128, 0.0395), (0.0128, 0.098), (0.0105, 0.1045), (0.0048, 0.107), (0.0042, 0.108)], 22),
          lambda P, N: mix(mix(full("#ff9a4a", P), "#ffc07a", sstep(0.05, 0.1, P[:, 2])), "#3a4048", sstep(0.0476, 0.0472, P[:, 2])))
    m.add(lathe([(0.0129, 0.05), (0.0133, 0.0504), (0.0133, 0.0545), (0.0129, 0.055)], 22), COLS["bone"])
    for i in range(6):
        m.add(rbox((0.0, 0.0129, 0.061 + 0.0062 * i), (0.0048 if i % 2 == 0 else 0.003, 0.0006, 0.0006), 0.0003), "#3a2a20")
    m.add(lathe([(0.0044, 0.107), (0.004, 0.121), (0.0032, 0.1225), (0.0008, 0.1227)], 14), "#f4f6f8")
    m.add(lathe([(0.0052, 0.1135), (0.0062, 0.1145), (0.0058, 0.127), (0.0044, 0.129), (0.0008, 0.1295)], 16), COLS["bone"])
    return prop(m, "gear")


def soak():
    """Stuck shed: a green pump bottle, a lukewarm bath to go."""
    m = Model("VetSoak")
    m.add(lathe([(0.0008, 0.0), (0.0225, 0.0008), (0.0252, 0.005), (0.0252, 0.07), (0.0215, 0.081), (0.011, 0.0865), (0.0105, 0.091)], 24), lambda P, N: mix(full("#7fd69a", P), "#4bb86e", sstep(0.075, 0.0, P[:, 2]) * 0.8))
    label(m, 0.0253, 0.018, 0.064, COLS["shed"], dots("#fff8e8", COLS["shed"], ((-0.0034, 0.0026, 0.0031), (0.0036, 0.0012, 0.0026), (-0.001, -0.0042, 0.0024))))
    m.add(lathe([(0.0122, 0.0885), (0.0136, 0.0895), (0.0136, 0.1005), (0.0118, 0.103), (0.0052, 0.1035)], 20), "#fbfcfd")
    m.add(lathe([(0.0046, 0.103), (0.0046, 0.1165)], 12), "#d8dee3")
    m.add(rbox((0, 0.004, 0.1205), (0.0098, 0.0135, 0.0052), 0.0036), "#fbfcfd")
    m.add(tube(spline([(0, 0.013, 0.1212), (0, 0.027, 0.1212), (0, 0.0345, 0.1175)], 5), [0.0046, 0.0042, 0.0034], 10), "#fbfcfd")
    return prop(m, "gear")


def spray():
    """Skin fungus: a purple mist sprayer."""
    m = Model("VetSpray")
    m.add(lathe([(0.0008, 0.0), (0.0195, 0.0008), (0.0218, 0.0045), (0.0218, 0.082), (0.0188, 0.09), (0.0125, 0.0935)], 24), lambda P, N: mix(full("#a884e8", P), "#7a4cc8", sstep(0.08, 0.0, P[:, 2]) * 0.8))
    label(m, 0.0219, 0.018, 0.068, COLS["fungus"], dots("#fdfaf2", COLS["fungus"], ((0.0, 0.0, 0.0036), (-0.0052, 0.0034, 0.0015), (0.0052, 0.0034, 0.0015), (0.0, -0.0062, 0.0015), (0.0046, -0.004, 0.0013), (-0.0046, -0.004, 0.0013), (0.0, 0.0062, 0.0013))))
    m.add(lathe([(0.0132, 0.0915), (0.0146, 0.0925), (0.0146, 0.102), (0.0132, 0.104), (0.0085, 0.1045)], 20), "#4a2f86")
    m.add(lathe([(0.0082, 0.1035), (0.0104, 0.1055), (0.0104, 0.1205), (0.0092, 0.1245), (0.0008, 0.126)], 20), "#fbfcfd")
    m.add(disc((0, 0.0104, 0.1148), 0.0034, 0.0009, 14, rot(-90, 0, 0)), "#4a2f86")
    m.add(disc((0, 0.0115, 0.1148), 0.0013, 0.0006, 10, rot(-90, 0, 0)), "#20242c")
    return prop(m, "gear")


def gel():
    """Red leg: antibiotic gel, a white tube that stands on its red cap."""
    m = Model("VetGel")
    m.add(lathe([(0.0008, 0.0), (0.0148, 0.0005), (0.0162, 0.0025), (0.0155, 0.0225), (0.0008, 0.0232)], 22), COLS["red"])
    for i in range(12):
        a = i / 12 * 2 * np.pi
        m.add(rbox((np.cos(a) * 0.0157, np.sin(a) * 0.0157, 0.012), (0.0011, 0.0011, 0.0085), 0.0005), "#b8343a")
    m.add(tubebody(0.0195, 0.0265, 0.024, 0.112), lambda P, N: mix(mix(full("#fdfdfd", P), COLS["red"], sstep(0.084, 0.085, P[:, 2]) * sstep(0.1005, 0.1, P[:, 2])), "#dfe5ea", sstep(0.105, 0.106, P[:, 2])))
    dots("#a01c1c", COLS["red"], ((0.0, 0.0, 0.0036), (-0.0046, 0.0034, 0.0014), (0.0044, 0.0026, 0.0014), (0.0012, -0.0056, 0.0014), (-0.004, -0.0034, 0.0014)))(m, 0.0168, 0.066)
    return prop(m, "gear")


def tubebody(r, w, z0, z1, n=24):
    """Round at the bottom, pressed flat at the top."""
    P = []
    ts = (np.array([0.024, 0.027, 0.031, 0.038, 0.05, 0.062, 0.074, 0.0838, 0.0852, 0.0925, 0.0998, 0.1007, 0.1048, 0.1062, 0.112]) - z0) / (z1 - z0)
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    P.append(np.stack([np.cos(a) * 0.006, np.sin(a) * 0.006, np.full(n, z0 - 0.002)], -1))
    for t in ts:
        k = min(1.0, 0.55 + t * 5)
        rx, ry = (r + (w - r) * t) * k, max(0.0012, r * (1 - t ** 1.6)) * k
        P.append(np.stack([np.cos(a) * rx, np.sin(a) * ry, np.full(n, z0 + (z1 - z0) * t)], -1))
    P.append(np.stack([np.cos(a) * w * 0.98, np.sin(a) * 0.0004, np.full(n, z1 + 0.0002)], -1))
    P = np.vstack(P)
    T = grid_tris(len(ts) + 2, n, True)
    N = normals(P, T)
    if (N * (P - P.mean(0))).sum() < 0:
        T = T[:, ::-1].copy()
        N = -N
    return P, T, N


ALL = [case, casebody, caselid, drops, jar, syringe, soak, spray, gel]


def show(file="vet_open.png", angle=104, res=(1500, 1050), eye_=(0.34, 0.95, 0.74), at=(0.0, -0.03, 0.14), missing=(), lens=50):
    """The open case with everything in it, seen by somebody who kneels in front of it."""
    sc = bpy.context.scene
    col = bpy.data.collections.new("vetshow")
    sc.collection.children.link(col)
    vis = {c.name: c.hide_render for c in sc.collection.children if c != col}
    for c in sc.collection.children:
        c.hide_render = c != col
    def put(name, M):
        o = bpy.data.objects.new("v", bpy.data.objects[name].data)
        col.objects.link(o)
        o.matrix_world = M
    put("VetCaseBody", Matrix())
    put("VetCaseLid", Matrix.Translation(HINGE) @ Matrix.Rotation(math.radians(angle), 4, 'X'))
    for k, n in dict(ich="VetDrops", rot="VetJar", bone="VetSyringe", shed="VetSoak", fungus="VetSpray", red="VetGel").items():
        x, y = [(a, b) for q, a, b in SLOTS if q == k][0]
        if k not in missing:
            put(n, Matrix.Translation((x, y, STAND)))
    me = bpy.data.meshes.new("vf")
    me.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)])
    fl = bpy.data.objects.new("vf", me)
    col.objects.link(fl)
    cam = bpy.data.cameras.new("vc")
    cam.lens = lens
    co = bpy.data.objects.new("vc", cam)
    col.objects.link(co)
    co.location = eye_
    co.rotation_euler = (Vector(at) - Vector(eye_)).to_track_quat('-Z', 'Y').to_euler()
    su = bpy.data.lights.new("vl", 'SUN')
    su.energy = 2.6
    so = bpy.data.objects.new("vl", su)
    col.objects.link(so)
    so.rotation_euler = (math.radians(-38), math.radians(20), 0)
    sc.camera = co
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.filepath = os.path.join(SHOTS, file)
    bpy.ops.render.render(write_still=True)
    for o in list(col.objects):
        bpy.data.objects.remove(o)
    bpy.data.collections.remove(col)
    bpy.data.cameras.remove(cam)
    bpy.data.lights.remove(su)
    bpy.data.meshes.remove(me)
    for c in sc.collection.children:
        c.hide_render = vis.get(c.name, False)
