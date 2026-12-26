"""The golf carts of Wildwood Zoo, in metres, nose to +y, wheels on z = 0: ZCart (frame, seats, two decks), ZCartSkin (the painted panels, one coat per
animal: '' zebra, giraffe, tiger, panda, keeper), ZCartHat0..4 (ears, horns, mane: on the roof), ZCartTail0..4, ZCartWheel (radius 1), ZCartSteer.
The numbers of wheels, seats and decks are in the game too (Art/Places/CartArt.cs): change both."""
from g_goofy import *

FRONT, REAR, WR, TRACK = 0.93, -0.82, 0.235, 0.52   # axles, wheel radius, half track
LOW, HIGH, DY0, DY1, DX = 0.56, 1.27, -1.52, -0.5, 0.56   # the two decks: heights, from-to, half width
IRON, WOOD, RUB = "#3c4450", "#c08a56", "#262830"

def coats():
    """f(P, N) per animal, in metres."""
    def zebra(P, N): w = noise(P, 3.2, 5); s = np.sin(P[:, 1] * 24 + np.abs(P[:, 0]) * 5 + P[:, 2] * 4 + (w - 0.5) * 7); return mix(full("#fbf8f0", P), "#26242c", sstep(0.12, 0.3, s))
    def giraffe(P, N): d, e, i = cells(P + V(0.3, 0.1, 0), 5.6, 7, 0.8); C = mix(full("#ffe6b0", P), "#c8752c", sstep(0.09, 0.15, e - d)); return mix(C, "#a85a20", sstep(0.35, 0.1, d) * sstep(0.09, 0.15, e - d) * 0.55)
    def tiger(P, N): w = noise(P, 3.4, 3); s = np.sin(P[:, 1] * 19 + np.abs(P[:, 0]) * 9 + (w - 0.5) * 6.5); C = mix(full("#ff922e", P), "#ffb458", sstep(0.35, 0.8, noise(P, 2.2, 9)) * 0.5); C = mix(C, "#fff2dc", sstep(0.42, 0.34, P[:, 2])); return mix(C, "#26202a", sstep(0.45, 0.62, s) * sstep(0.36, 0.44, P[:, 2]))
    def panda(P, N):
        C = full("#fdfaf4", P); C = mix(C, "#26242c", sstep(0.46, 0.44, P[:, 2] + 0.03 * np.sin(P[:, 1] * 9)) + sstep(-0.42, -0.44, P[:, 1]) * (P[:, 2] < 1.5)); eye_ = np.hypot((np.abs(P[:, 0]) - 0.345) * 1.0, (P[:, 2] - 0.63) * 0.85); return mix(C, "#26242c", sstep(0.185, 0.175, eye_) * sstep(1.0, 1.05, P[:, 1]))
    def keeper(P, N): C = mix(full("#2f8a5a", P), "#3fa86c", sstep(0.45, 0.5, noise(P, 4, 2))); C = mix(C, "#246c48", sstep(0.62, 0.66, noise(P, 5, 8))); return mix(C, "#ffd23f", sstep(0.02, 0.014, np.abs(P[:, 2] - 0.5)) * (P[:, 2] < 1))
    return dict(zip(("", "giraffe", "tiger", "panda", "keeper"), (zebra, giraffe, tiger, panda, keeper)))

def skin():
    b = Body(); b.bone("root", None, (0, 0, 0.3), (0, 0.5, 0.3)); wide = 0.6
    def cowl(P): # the bonnet: a round nose that falls away to the front
        q = P - V(0, 0.93, 0.56); top = 0.29 - 0.5 * np.maximum(q[..., 1], 0) ** 2 * 1.6; h = V(wide, 0.41, 0.29); rd = 0.17; z = np.where(q[..., 2] > 0, q[..., 2] * 0.29 / np.maximum(top, 0.05), q[..., 2]); a = np.abs(np.stack([q[..., 0], q[..., 1], z], -1)) - h + rd
        return np.linalg.norm(np.maximum(a, 0), axis=-1) + np.minimum(a.max(-1), 0) - rd
    b.fn(cowl, (-wide, 0.52, 0.27), (wide, 1.34, 0.86), 0.05, "nose", "root")
    b.box((0, -0.16, 0.42), (wide - 0.02, 0.3, 0.17), 0.06, 0.03, "seatbox", "root"); b.box((0, -1.0, 0.4), (wide, 0.52, 0.12), 0.07, 0.04, "tail", "root"); b.box((0, 0.3, 0.275), (wide - 0.02, 0.4, 0.035), 0.03, 0.03, "sill", "root"); b.box((0, 0.13, 1.93), (0.64, 0.66, 0.045), 0.045, 0.0, "roof", "root"); b.ell((0, 0.13, 1.94), (0.58, 0.6, 0.075), 0.05, "roof", "root")
    for y in (FRONT, REAR):
        for s in (1, -1): b.chain([(s * 0.3, y, WR), (s * 0.8, y, WR)], 0.295, 0.02, "arch", None, cut=True)
    m = Model("ZCartSkin"); K = coats(); g = lambda f: (lambda P, N, t: f(P, N)); m.body(b, g(K[""]), 0.021, 5200, 1.0); return critter(m, {k: None if k == "" else {"body": g(f)} for k, f in K.items()}, 1024, "zoo")

def cart():
    m = Model("ZCart"); box = lambda c, h, col, b=0.012, R=None: m.add(rbox(c, h, b, R), col); pipe = lambda pts, r, col, nv=8: m.add(tube(pts, r, nv), col)
    box((0, -0.1, 0.23), (0.46, 1.25, 0.045), IRON); box((0, 0.33, 0.318), (0.55, 0.38, 0.012), RUB, 0.006) # frame, rubber mat on the floor
    for i in range(6): box((0, 0.06 + i * 0.1, 0.334), (0.5, 0.018, 0.006), "#3a3d48", 0.003)
    for y in (FRONT, REAR): pipe([(-TRACK, y, WR), (TRACK, y, WR)], 0.03, IRON)
    for s in (1, -1): # inside of the arches: dark, so no light shines through; front lamps; tail lamps; mud flaps
        for y in (FRONT, REAR): m.add(xf(lathe([(0.0, 0.0), (0.29, 0.0), (0.29, 0.2), (0.27, 0.2), (0.27, 0.02), (0.0, 0.02)], 20), (s * 0.31, y, WR), rot(0, 90 * s, 0)), "#1c1e26")
        c = V(s * 0.345, 1.305, 0.63); m.add(xf(lathe([(0.0, -0.05), (0.13, -0.05), (0.135, 0.0), (0.125, 0.025), (0.112, 0.028), (0.108, 0.012), (0.0, 0.012)], 26), c, rot(-78, 0, 0) @ rot(0, 0, 0)), "#d2d8de"); d = V(0, 0.98, 0.2); m.add(xf(sphere((0, 0, 0), (0.107, 0.107, 0.05), 10, 24), c + d * 0.012, aim(d)), "#fffbe8", glow=0.25)
        q = c + d * 0.05 + V(-s * 0.02, 0, 0.004); m.add(xf(sphere((0, 0, 0), (0.056, 0.056, 0.022), 8, 20), q, aim(d)), "#22202a"); m.add(xf(sphere((0, 0, 0), (0.019, 0.019, 0.008), 7, 12), q + d * 0.018 + V(0.02, 0, 0.022), aim(d)), "#ffffff", glow=0.3) # (they look a little cross-eyed)
        m.add(rbox((s * 0.48, -1.525, 0.42), (0.06, 0.015, 0.035), 0.01), "#ff3a3a", glow=0.35); m.add(rbox((s * 0.34, -1.525, 0.42), (0.05, 0.015, 0.035), 0.01), "#ffb02a", glow=0.3); box((s * 0.5, REAR - 0.32, 0.2), (0.075, 0.008, 0.09), RUB, 0.004)
    m.add(tube(spline([(-0.6, 1.2, 0.41), (-0.45, 1.35, 0.375), (0, 1.41, 0.345), (0.45, 1.35, 0.375), (0.6, 1.2, 0.41)], 7), 0.036, 10), "#e6eaee"); box((0, 1.40, 0.45), (0.13, 0.012, 0.045), "#ffffff", 0.008) # a bumper that smiles, a plate
    pipe([(-0.56, -1.55, 0.31), (0.56, -1.55, 0.31)], 0.03, "#e6eaee"); box((0, -1.535, 0.43), (0.13, 0.01, 0.045), "#ffffff", 0.008)
    # bench for two: cushions, back rests, hand rails
    for s in (1, -1):
        m.add(rbox((s * 0.275, -0.12, 0.635), (0.262, 0.265, 0.055), 0.045), "#f6ead2"); m.add(rbox((s * 0.275, -0.41, 0.93), (0.255, 0.05, 0.2), 0.045, rot(-8, 0, 0)), "#f6ead2"); m.add(rbox((s * 0.275, -0.12, 0.692), (0.2, 0.2, 0.006), 0.005), "#e8d4ae"); m.add(rbox((s * 0.275, -0.358, 0.94), (0.19, 0.006, 0.14), 0.005, rot(-8, 0, 0)), "#e8d4ae")
        pipe(spline([(s * 0.575, -0.38, 0.6), (s * 0.59, -0.36, 0.8), (s * 0.59, -0.14, 0.82), (s * 0.575, -0.02, 0.62)], 5), 0.018, IRON); pipe([(s * 0.57, 0.66, 0.84), (s * 0.57, 0.48, 1.9)], 0.022, IRON); pipe([(s * 0.57, -0.46, 0.55), (s * 0.57, -0.46, 1.9)], 0.022, IRON)
    pipe([(-0.57, -0.46, 1.16), (0.57, -0.46, 1.16)], 0.018, IRON); pipe([(-0.57, 0.475, 1.88), (0.57, 0.475, 1.88)], 0.02, IRON)
    # dashboard with a tray, two cups, a gauge, a horn button; the column of the wheel; pedals
    box((0, 0.575, 0.84), (0.55, 0.07, 0.055), "#4a3a34", 0.03); box((0.26, 0.55, 0.9), (0.2, 0.05, 0.012), "#2c2a32", 0.008); m.add(xf(lathe([(0.0, 0.0), (0.05, 0.0), (0.055, 0.01), (0.048, 0.016), (0.0, 0.014)], 18), (-0.28, 0.507, 0.86), aim((0, -1, 0.25))), "#fff6e0"); pipe([(-0.28, 0.508, 0.862), (-0.262, 0.494, 0.885)], 0.004, "#e8485a", 5); m.add(xf(lathe([(0.0, 0.0), (0.04, 0.0), (0.045, 0.1), (0.038, 0.1), (0.034, 0.02), (0.0, 0.02)], 16), (0.4, 0.5, 0.865)), "#ff8a5a"); pipe([(0.41, 0.5, 0.88), (0.425, 0.5, 1.03)], 0.005, "#ffffff", 5); pipe([(-0.28, 0.6, 0.72), (-0.28, 0.46, 0.93)], 0.024, IRON)
    for x in (-0.36, -0.2): box((x, 0.62, 0.42), (0.04, 0.012, 0.055), "#8a929c", 0.006, rot(-35, 0, 0))
    # the two decks: planks in a frame, a low rail so that nothing slides off
    for z, under in ((LOW, 0.05), (HIGH, 0.035)):
        cy = (DY0 + DY1) / 2; hl = (DY1 - DY0) / 2
        for i in range(6): x = -DX + DX / 6 + i * DX / 3; m.add(rbox((x, cy, z - 0.014), (DX / 6 - 0.006, hl - 0.012, 0.014), 0.005), lambda P, N, i=i: mix(full(WOOD, P), "#a87444" if i % 2 else "#cf9a64", np.full(len(P), 0.55)))
        for s in (1, -1): box((s * (DX + 0.008), cy, z - 0.012), (0.014, hl + 0.014, under * 0.8), IRON, 0.006); pipe([(s * DX, DY0, z + 0.075), (s * DX, DY1, z + 0.075)], 0.012, IRON, 7)
        for y in (DY0, DY1): box((0, y, z - 0.012), (DX, 0.014, under * 0.8), IRON, 0.006); pipe([(-DX, y, z + 0.075), (DX, y, z + 0.075)], 0.012, IRON, 7)
        box((0, cy - 0.23, z + 0.002), (DX - 0.03, 0.2, 0.004), "#3f8a7a", 0.003); box((0, cy + 0.23, z + 0.002), (DX - 0.03, 0.2, 0.004), "#3f8a7a", 0.003) # two grip mats
    for s in (1, -1):
        for y in (DY0, DY1): pipe([(s * DX, y, 0.42), (s * DX, y, HIGH + 0.075)], 0.02, IRON); m.add(sphere((s * DX, y, HIGH + 0.08), 0.028, 8, 10), "#ffd23f")
    return prop(m, "zoo")

def wheel():
    """Axle along x, radius 1, outside = +x."""
    m = Model("ZCartWheel"); R = rot(0, 90, 0); m.add(xf(lathe([(0.0, -0.36), (0.7, -0.36), (0.93, -0.3), (1.0, -0.16), (1.0, 0.16), (0.93, 0.3), (0.72, 0.34), (0.66, 0.28), (0.0, 0.28)], 26), (0, 0, 0), R), RUB); m.add(xf(lathe([(0.0, 0.29), (0.64, 0.29), (0.66, 0.33), (0.6, 0.35), (0.5, 0.29), (0.2, 0.31), (0.17, 0.37), (0.0, 0.38)], 24), (0, 0, 0), R), "#fff6e6")
    for i in range(5): a = i * 2 * math.pi / 5; m.add(xf(sphere((0, 0, 0), (0.1, 0.1, 0.03), 6, 12), (0.3, math.cos(a) * 0.38, math.sin(a) * 0.38), R), "#5a626e")
    for i in range(18): a = i * 2 * math.pi / 18; m.add(rbox((0, math.cos(a) * 0.995, math.sin(a) * 0.995), (0.24, 0.05, 0.03), 0.01, rot(math.degrees(a) - 90, 0, 0)), "#30333e")
    return prop(m, "zoo")
def steer():
    """Centre at the hub, turns round its own z axis."""
    m = Model("ZCartSteer"); m.add(torus((0, 0, 0), 0.165, 0.017, 26, 8), "#2a2c36"); m.add(xf(sphere((0, 0, 0), (0.05, 0.05, 0.026), 8, 14), (0, 0, 0)), "#e8485a")
    for a in (90, 210, 330): d = V(math.cos(math.radians(a)), math.sin(math.radians(a)), 0); m.add(tube([tuple(d * 0.03), tuple(d * 0.16)], 0.011, 7), "#c8ced6")
    return prop(m, "zoo")

# ---------------------------------------------------------------- ears and tails (seat of the ears: the front of the roof, (0, 0.62, 1.96); of the tail: (0, -1.55, 0.5))
def ear_(m, x, z, r, col, inner, lean=18, y=0.0):
    for s in (1, -1): R = rot(8, 0, 0) @ rot(0, s * lean, 0); c = V(s * x, y, z); m.add(xf(sphere((0, 0, 0), r, 10, 16), c, R), col); m.add(xf(sphere((0, 0, 0), (r[0] * 0.66, r[1] * 0.5, r[2] * 0.72), 9, 14), c + V(0, r[1] * 0.72, -r[2] * 0.06), R), inner)
def hats():
    o = None
    for i in range(5):
        m = Model("ZCartHat%d" % i)
        if i == 0: # zebra: tall ears and a mane down the middle of the roof
            ear_(m, 0.24, 0.13, (0.062, 0.035, 0.15), "#fbf8f0", "#e8a8a0")
            for k in range(11): m.add(rbox((0, -0.04 - k * 0.105, 0.1), (0.026, 0.05, 0.085 - abs(k - 4) * 0.005), 0.02), "#26242c" if k % 2 else "#fbf8f0")
        if i == 1: # giraffe: horns with knobs, ears that stick out
            ear_(m, 0.4, 0.07, (0.15, 0.032, 0.058), "#e8b060", "#ffd8c0", -20)
            for s in (1, -1): m.add(tube([(s * 0.14, 0, 0.0), (s * 0.155, 0.0, 0.21)], [0.036, 0.028], 9), "#e8b060"); m.add(sphere((s * 0.157, 0, 0.23), 0.052, 9, 12), "#7a4a24")
        if i == 2: ear_(m, 0.33, 0.085, (0.12, 0.05, 0.115), "#26202a", "#ffb8a8", 20)
        if i == 3: ear_(m, 0.36, 0.085, (0.135, 0.06, 0.125), "#26242c", "#4a4854", 22)
        if i == 4: # the keeper's: a yellow lamp and a coil of hose
            m.add(xf(lathe([(0.0, 0.11), (0.05, 0.1), (0.075, 0.05), (0.08, 0.0), (0.0, 0.0)], 18), (0, -0.05, 0.035)), "#ffb02a", glow=0.6); m.add(xf(lathe([(0.0, 0.04), (0.1, 0.04), (0.1, 0.0), (0.0, 0.0)], 18), (0, -0.05, 0.0)), IRON)
            for k in range(3): m.add(torus((0.1, -0.55, 0.045 + k * 0.045), 0.2 - k * 0.012, 0.026, 26, 7), "#3f8a7a")
        o = prop(m, "zoo")
    return o
def tails():
    o = None
    for i, (c, tip) in enumerate((("#fbf8f0", "#26242c"), ("#e8b060", "#7a4a24"), ("#ff922e", "#26202a"), ("#fdfaf4", "#fdfaf4"), ("#c8a070", "#c8a070"))):
        m = Model("ZCartTail%d" % i)
        if i == 3: m.add(sphere((0, -0.05, 0.02), (0.085, 0.08, 0.08), 9, 14), c)
        elif i == 2: m.add(tube(spline([(0, 0.02, 0), (0, -0.14, -0.05), (0, -0.24, 0.05), (0, -0.27, 0.2), (0, -0.22, 0.3)], 6), [0.034, 0.032, 0.03, 0.03, 0.02], 9), lambda P, N: mix(full(c, P), tip, np.maximum(sstep(0.0, 0.4, np.sin((P[:, 2] - P[:, 1]) * 48)), sstep(0.24, 0.26, P[:, 2]))))
        elif i == 4: m.add(tube(spline([(0, 0.02, 0), (0, -0.05, -0.1), (0.02, -0.05, -0.2)], 5), 0.012, 6), "#e8d8b8"); m.add(torus((0.02, -0.05, -0.25), 0.05, 0.012, 16, 6, None, rot(90, 0, 0)), "#e8d8b8")
        else: m.add(tube(spline([(0, 0.02, 0), (0, -0.08, -0.08), (0, -0.1, -0.24)], 5), [0.024, 0.017, 0.013], 7), c); m.add(sphere((0, -0.1, -0.29), (0.036, 0.036, 0.085), 8, 10), tip)
        o = prop(m, "zoo")
    return o
ALL = [cart, skin, wheel, steer, hats, tails]
def look0(k=""):
    """A picture of the whole cart (exports nothing the game reads: delete ZLook...)."""
    import bpy
    for f in ALL: f()
    obs = []; names = ["ZCart", "ZCartSkin"]; j = bpy.data.objects
    def put(n, loc, sc=1.0, R=(0, 0, 0)): o = j[n].copy(); o.data = j[n].data.copy(); o.location = loc; o.scale = (sc,) * 3; o.rotation_euler = R; bpy.context.scene.collection.objects.link(o); obs.append(o)
    put("ZCart", (0, 0, 0)); put("ZCartSkin", (0, 0, 0)); put("ZCartHat0", (0, 0.62, 1.96)); put("ZCartTail0", (0, -1.55, 0.5)); put("ZCartSteer", (-0.28, 0.45, 0.945), 1, (math.radians(35), 0, 0))
    for y in (FRONT, REAR):
        for s in (1, -1): put("ZCartWheel", (s * TRACK, y, WR), WR, (0, 0, 0 if s > 0 else math.pi))
    for o in obs: o.parent = None
    deselect()
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.context.view_layer.update(); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    deselect()
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    for o in obs: [o.modifiers.remove(x) for x in list(o.modifiers)]
    bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; o.name = "ZLook"; return o, len(o.data.vertices), len(o.data.polygons)
