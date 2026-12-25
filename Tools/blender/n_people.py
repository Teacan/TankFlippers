"""Everybody without a name: bodies, heads, hair, hats, beards and glasses that all fit each other (n_kit.py). Art/Characters/Crowd.cs in the game picks
the pieces and the colours. A function without an argument exports its piece ("N_B_Tee"); with a person it puts it on that person (the pictures at the end)."""
import functools
from n_kit import *
from n_kit import _lin, _out


def piece(f):
    """b_tee -> model N_B_Tee, h_bob -> N_H_Bob ... Pieces for the head stand on the neck joint."""
    kind, name = f.__name__.split("_", 1); full = "N_%s_%s" % (kind.upper(), name.title().replace("_", ""))
    @functools.wraps(f)
    def g(p=None):
        if p is not None: f(p); return p
        p = Folk(full)
        if kind != "b": p.bone("Head", None, (0, 0, 0), (0, 0, 1))
        f(p); return p.done()
    return g
def spring_at(p, name, a, b, stiff, damp, most):
    """A springy bone given in head space."""
    H = HeadSpace(p); q = lambda v: H.place((V(*v)[None], None, np.ones((1, 3))))[0][0]; return p.spring(name, "Head", q(a), q(b), stiff, damp, most)


# ---------------------------------------------------------------- shoes
def sandal(p, x, out):
    b = Body(); b.ell((x, 0.045, 0.055), (0.052, 0.115, 0.042), k=0.03); b.chain([(x, -0.01, 0.06), (x, -0.004, p.ankle + 0.05)], [0.05, 0.048], k=0.03); b.box((x, 0, -0.08), (0.3, 0.4, 0.1), 0.004, k=0.01, cut=True)
    P, T, N = b.mesh(0.0085, 300); P2, _, N2 = turn((P, None, N), x, out); p.add((P2, T, N2), "sock", "FootR"); p.add(turn(xf(rbox((0, 0, 0), (0.07, 0.142, 0.014), 0.013), (x, 0.045, 0.015)), x, out), "sole", "FootR")
    for y, h in ((0.10, 0.075), (0.02, 0.105)): p.add(turn(tube(spline([(x - 0.066, y, 0.018), (x - 0.052, y, h - 0.018), (x, y, h + 0.012), (x + 0.052, y, h - 0.018), (x + 0.066, y, 0.018)], 4), 0.019, 7, flat=0.5, up=(0, 1, 0)), x, out), "shoe", "FootR")
def slipper(p, x, out): shoe(p, x, out, L=0.23, w=0.066, h=0.075, high=-0.035, sole_h=0.02); p.add(turn(sphere((x, 0.115, 0.082), 0.022, 7, 9), x, out), "sole", "FootR")
def welly(p, x, out): shoe(p, x, out, L=0.24, w=0.066, h=0.085, high=0.08)


# ---------------------------------------------------------------- bodies
@piece
def b_tee(p):
    """T-shirt with a fish on it, jeans, trainers."""
    p.frame(hip=0.62, neck=1.14, arm=(0.205, 1.02, 0.49), leg_x=0.092, chest=0.80, lean=0.01, head=1.10); b = trunk(p, (0.165, 0.13), (0.15, 0.122), (0.172, 0.128), neck=0.066, sh=0.068)
    p.vol(b, "top", p.spine(), [("bottom", below(0.645)), ("accent", fishes([(0.0, 0.93, 1)], 0.055), ["top"]), ("skin", above(1.075))], tris=1300)
    arm(p, "top", (0.074, 0.058, 0.05), 0.44, cuff="top2", tris=460); leg(p, "bottom", (0.10, 0.078, 0.072), 0.96, [("bottom2", below(0.125))], shoe=foot_wear(toe="white"), tris=460)

@piece
def b_stripes(p):
    """Striped long sleeves, rolled-up trousers, high-tops."""
    p.frame(hip=0.66, neck=1.17, arm=(0.185, 1.055, 0.50), leg_x=0.085, chest=0.84, lean=0.02, head=1.08); b = trunk(p, (0.16, 0.125), (0.13, 0.11), (0.155, 0.118), bust=0.062, neck=0.058, sh=0.06)
    st = stripes(0.86, 0.074, 0.032); p.vol(b, "top", p.spine(), [("bottom", below(0.70)), ("top2", st, ["top"]), ("skin", above(1.115))], tris=1300)
    arm(p, "top", (0.06, 0.054, 0.048), 0.95, regions=[("top2", st)], tris=460); leg(p, "bottom", (0.098, 0.074, 0.07), 0.84, [("bottom2", band(0.16, 0.21))], bare=(0.056, 0.052, 0.046), shoe=foot_wear(L=0.24, h=0.09, high=0.03, toe="white"), tris=460)

@piece
def b_hoodie(p):
    """Hoodie, joggers, big trainers, hands never far from the pouch."""
    p.frame(hip=0.56, neck=1.04, arm=(0.195, 0.925, 0.48), leg_x=0.09, chest=0.72, lean=0.05, head=1.13); b = trunk(p, (0.17, 0.135), (0.165, 0.135), (0.17, 0.13), belly=0.07, neck=0.072, hump=0.035, sh=0.072)
    p.vol(b, "top", p.spine(), [("bottom", below(0.545)), ("top2", either(band(0.55, 0.585), poly([(-0.10, 0.62), (0.10, 0.62), (0.075, 0.73), (-0.075, 0.73)])), ["top"]), ("accent", band(0.83, 0.90), ["top"])], tris=1300); n = p.neck
    c = Body(); c.curve([(-0.02, 0.115, n - 0.07), (-0.115, 0.045, n - 0.045), (-0.10, -0.055, n - 0.03), (0, -0.09, n - 0.04), (0.10, -0.055, n - 0.03), (0.115, 0.045, n - 0.045), (0.02, 0.115, n - 0.07)], [0.022, 0.034, 0.05, 0.062, 0.05, 0.034, 0.022]); c.ell((0, -0.115, n - 0.10), (0.095, 0.06, 0.10), k=0.05); p.vol(c, "top", "Chest", tris=520)
    for k in (1, -1): p.add(tube([(k * 0.03, 0.14, n - 0.08), (k * 0.036, 0.168, n - 0.14), (k * 0.032, 0.165, n - 0.21)], 0.0065, 6), "white", "Chest"); p.add(sphere((k * 0.032, 0.166, n - 0.215), 0.011, 6, 8), "white", "Chest")
    arm(p, "top", (0.072, 0.064, 0.052), 0.98, puff=0.014, cuff="top2", tris=460); leg(p, "bottom", (0.10, 0.086, 0.072), 0.94, [("white", poly([(-0.008, 0.0), (0.008, 0.0), (0.008, 0.7), (-0.008, 0.7)], 0, 1))], shoe=foot_wear(L=0.27, w=0.072, h=0.10, sole_h=0.042), tris=460)

@piece
def b_dress(p):
    """Summer dress with big dots; the skirt swings."""
    p.frame(hip=0.62, neck=1.13, arm=(0.17, 1.015, 0.49), leg_x=0.075, chest=0.82, lean=0.0, head=1.10); b = trunk(p, (0.155, 0.12), (0.12, 0.10), (0.15, 0.115), bust=0.07, neck=0.056, sh=0.058)
    p.vol(b, "top", p.spine(), [("top2", specks(b, 4, 13, 0.021, 0.80, 1.03)), ("skin", vee(0.97, 0.10, 1.12)), ("skin", above(1.055)), ("accent", band(0.775, 0.805))], tris=1300)
    cloth(p, [(0, 0.76), (0, 0.62), (0, 0.40)], [0.12, 0.185, 0.25], slot="top", regions=lambda s: [("top2", specks(s, 7, 26, 0.024, 0.45, 0.74)), ("accent", band(0.40, 0.425))], stiff=45, damp=5, most=22, wave=0.012, folds=8, tris=1000)
    arm(p, "top", (0.062, 0.05, 0.045), 0.26, bare=(0.044, 0.042, 0.038), tris=300); leg(p, "skin", to=0, bare=(0.055, 0.048, 0.04), shoe=foot_wear(L=0.22, w=0.052, h=0.062, high=-0.03, sole_h=0.018))

@piece
def b_dad(p):
    """Polo shirt over a belly, shorts, bum bag, white socks in sandals."""
    p.frame(hip=0.55, neck=1.10, arm=(0.225, 0.975, 0.48), leg_x=0.098, chest=0.74, lean=0.0, head=1.10); b = trunk(p, (0.19, 0.155), (0.195, 0.165), (0.195, 0.145), belly=0.13, neck=0.074, sh=0.076)
    p.vol(b, "top", p.spine(), [("bottom", below(0.575)), ("top2", both(strip(0, 0.022), above(0.92)), ["top"]), ("top2", band(0.80, 0.85), ["top"]), ("skin", vee(1.0, 0.045, 1.09))], tris=1300)
    p.add(lathe([(0.076, -0.022), (0.098, -0.03), (0.102, -0.022), (0.082, 0.014), (0.074, 0.016)], 22, (0, p.lean * 0.9, p.neck - 0.045)), "top2", "Chest"); j = p.spring("bag", "Body", (0, 0.24, 0.63), (0, 0.29, 0.55), 80, 5, 14); c = Body(); c.ell((0.02, 0.262, 0.60), (0.085, 0.042, 0.045), k=0.01); p.vol(c, "accent", j, [("dark", band(0.612, 0.62))], tris=300)
    arm(p, "top", (0.084, 0.066, 0.056), 0.45, cuff="top2", tris=460, k=1.05); leg(p, "bottom", (0.115, 0.108, 0.10), 0.52, [("bottom2", band(0.30, 0.33))], flare=0.01, bare=(0.062, 0.056, 0.046), sock="sock", sock_to=0.30, shoe=sandal, out=11, tris=460)

@piece
def b_office(p):
    """Shirt, tie, badge on a string, coffee stain."""
    p.frame(hip=0.68, neck=1.23, arm=(0.20, 1.10, 0.52), leg_x=0.085, chest=0.88, lean=0.01, head=1.06); b = trunk(p, (0.15, 0.12), (0.145, 0.12), (0.168, 0.125), belly=0.05, neck=0.064, sh=0.066)
    p.vol(b, "top", p.spine(), [("bottom", below(0.70)), ("accent", poly([(-0.018, 1.17), (0.018, 1.17), (0.012, 1.125), (0.032, 0.80), (0, 0.76), (-0.032, 0.80), (-0.012, 1.125)])), ("extra2", spots([(0.08, 0.92), (0.10, 0.895)], [0.016, 0.009]))], tris=1300)
    p.add(xf(lathe([(0.140, -0.016), (0.154, -0.014), (0.154, 0.014), (0.140, 0.016)], 26), (0, 0, 0.705), None, (1.0, 0.82, 1)), "dark", "Body"); p.add(rbox((0, 0.127, 0.705), (0.022, 0.008, 0.018), 0.004), "gold", "Body")
    p.add(lathe([(0.066, -0.026), (0.086, -0.034), (0.09, -0.026), (0.072, 0.012), (0.064, 0.014)], 22, (0, p.lean * 0.9, p.neck - 0.04)), "top", "Chest"); j = p.spring("badge", "Chest", (-0.05, 0.16, 1.02), (-0.05, 0.18, 0.86), 40, 3, 30)
    p.add(tube(spline([(-0.075, 0.06, 1.17), (-0.082, 0.13, 1.08), (-0.055, 0.155, 0.95)], 4), 0.005, 5), "extra", "Chest"); p.add(rbox((-0.055, 0.165, 0.905), (0.03, 0.005, 0.042), 0.005), "white", j, [("extra", band(0.92, 0.95))])
    arm(p, "top", (0.064, 0.056, 0.05), 0.95, cuff="top", tris=460); leg(p, "bottom", (0.088, 0.068, 0.062), 0.98, [("bottom2", poly([(-0.005, 0.0), (0.005, 0.0), (0.005, 0.8), (-0.005, 0.8)], 0, 1))], shoe=foot_wear(L=0.26, w=0.054, h=0.068, high=-0.02, sole_h=0.018), tris=460)

@piece
def b_puffer(p):
    """A puffer jacket, three sizes of air; thin legs."""
    p.frame(hip=0.60, neck=1.10, arm=(0.235, 0.955, 0.46), leg_x=0.085, chest=0.78, lean=0.0, head=1.09); b = trunk(p, (0.18, 0.145), (0.18, 0.15), (0.18, 0.14), neck=0.08, sh=0.08, collar=0.03)
    for i in range(5): z = 0.62 + i * 0.088; r = [0.205, 0.222, 0.226, 0.215, 0.19][i]; b.ell((0, 0, z), (r, r * 0.84, 0.05), k=0.014)
    p.vol(b, "top", p.spine(), [("bottom", below(0.572)), ("top2", both(strip(0, 0.008), above(0.572))), ("top2", band(0.572, 0.592))], tris=1700); c = Body(); n = p.neck
    c.curve([(0, 0.105, n - 0.04), (-0.105, 0.03, n - 0.012), (0, -0.095, n + 0.005), (0.105, 0.03, n - 0.012), (0.012, 0.11, n - 0.04)], [0.036, 0.036], k=0.012); j = p.spring("scarf", "Chest", (0.03, 0.14, n - 0.06), (0.05, 0.24, n - 0.26), 45, 3, 34); p.vol(c, "accent", "Chest", tris=460); c = Body(); c.chain([(0.03, 0.13, n - 0.05), (0.045, 0.21, n - 0.13), (0.055, 0.235, n - 0.24)], [0.03, 0.036, 0.034], k=0.02, flat=(1, 0.6)); p.vol(c, "accent", j, [("white", band(n - 0.225, n - 0.205))], tris=300)
    arm(p, "top", (0.082, 0.076, 0.068), 0.95, cuff="top2", rings=4, tris=620); leg(p, "bottom", (0.086, 0.064, 0.058), 0.90, shoe=foot_wear(L=0.26, w=0.072, h=0.10, high=0.05, sole_h=0.04), tris=420)

@piece
def b_tourist(p):
    """A shirt louder than the parrots, camera, shorts, sunburn."""
    p.frame(hip=0.54, neck=1.06, arm=(0.215, 0.94, 0.47), leg_x=0.095, chest=0.72, lean=0.0, head=1.12); b = trunk(p, (0.185, 0.15), (0.18, 0.15), (0.185, 0.138), belly=0.105, neck=0.07, sh=0.074)
    p.vol(b, "top", p.spine(), [("accent", specks(b, 3, 15, 0.036, 0.54, 0.99)), ("top2", specks(b, 9, 13, 0.024, 0.55, 0.97, turn=2.1)), ("extra", specks(b, 15, 9, 0.017, 0.56, 0.98, turn=1.9)), ("bottom", below(0.515)), ("blush", vee(0.86, 0.075, 1.05))], tris=1400)
    j = p.spring("cam", "Chest", (0, 0.15, 0.96), (0, 0.29, 0.74), 55, 4, 20); y = 0.285
    p.add(rbox((0, y, 0.755), (0.062, 0.028, 0.042), 0.010), "dark", j); p.add(rbox((0.0, y, 0.803), (0.024, 0.02, 0.012), 0.006), "dark", j); p.add(xf(lathe([(0, -0.02), (0.030, -0.02), (0.033, 0.026), (0.026, 0.028), (0.024, 0.018), (0, 0.018)], 16), (0, y + 0.036, 0.752), rx(-90)), "metal", j, [("glass", ball((0, y + 0.056, 0.752), 0.024))]); p.add(sphere((0.042, y + 0.012, 0.80), (0.01, 0.01, 0.007), 6, 8), "extra", j)
    for k in (1, -1): p.add(tube(spline([(k * 0.058, y - 0.012, 0.785), (k * 0.10, 0.19, 0.92), (k * 0.085, 0.05, 1.035), (k * 0.03, -0.075, 1.05)], 4), 0.0075, 6), "dark", "Chest")
    arm(p, "top", (0.08, 0.064, 0.055), 0.42, regions=[("accent", dots(5, 5, 0.036, (0.27, -0.07, 0.76), (0.30, 0.09, 0.92))), ("top2", dots(6, 4, 0.024, (0.17, 0.05, 0.76), (0.29, 0.08, 0.92)))], tris=460); leg(p, "bottom", (0.11, 0.104, 0.098), 0.50, [("bottom2", stripes(0.4, 0.05, 0.02))], flare=0.012, bare=(0.058, 0.054, 0.044), sock="sock", sock_to=0.10, shoe=sandal, out=12, tris=460)

@piece
def b_kid(p):
    """Dungarees, striped shirt and a rucksack that is a frog."""
    p.frame(hip=0.32, neck=0.70, arm=(0.155, 0.61, 0.33), leg_x=0.075, chest=0.45, lean=0.01, head=1.12); b = trunk(p, (0.145, 0.12), (0.142, 0.12), (0.142, 0.11), belly=0.075, neck=0.056, sh=0.056); st = stripes(0.42, 0.058, 0.026)
    p.vol(b, "top", p.spine(), [("top2", st), ("bottom", below(0.445)), ("bottom", poly([(-0.085, 0.43), (0.085, 0.43), (0.075, 0.565), (-0.075, 0.565)])), ("skin", above(0.665))], tris=1200); p.patch(b, p.spine(), "bottom2", 0, 0.505, 0.075, 0.05, 0.006)
    for k in (1, -1): p.add(tube(spline([(k * 0.066, 0.135, 0.555), (k * 0.08, 0.075, 0.655), (k * 0.076, -0.03, 0.665), (k * 0.06, -0.115, 0.55), (k * 0.05, -0.12, 0.43)], 4), 0.014, 7, flat=0.5), "bottom", "Chest"); button(p, b, k * 0.066, 0.55, 0.014, "gold", "Chest")
    j = p.spring("bag", "Chest", (0, -0.10, 0.60), (0, -0.22, 0.42), 90, 6, 12); c = Body(); c.ell((0, -0.185, 0.515), (0.115, 0.07, 0.12), k=0.02); c.ell((0.062, -0.18, 0.635), 0.038, k=0.02, sym=True); p.vol(c, "extra", j, [("top2", both(below(0.485), behind(-0.17)))], tris=640)
    for k in (1, -1): p.add(sphere((k * 0.066, -0.212, 0.648), 0.022, 7, 10), "white", j); p.add(sphere((k * 0.068, -0.232, 0.650), 0.011, 6, 8), "dark", j); p.add(tube(spline([(k * 0.05, -0.12, 0.62), (k * 0.10, -0.02, 0.665), (k * 0.115, 0.085, 0.60), (k * 0.135, 0.02, 0.49), (k * 0.09, -0.12, 0.45)], 4), 0.010, 6), "accent", "Chest")
    p.add(tube([(-0.05, -0.249, 0.53), (0, -0.258, 0.518), (0.05, -0.249, 0.53)], 0.0045, 5), "dark", j)
    arm(p, "top", (0.055, 0.05, 0.044), 0.55, regions=[("top2", st)], bare=(0.04, 0.038, 0.035), k=0.84, tris=400); leg(p, "bottom", (0.085, 0.072, 0.07), 0.80, [("bottom2", disc(0.08, 0.20, 0.024))], bare=(0.045, 0.042, 0.038), sock="sock", sock_to=0.4, shoe=foot_wear(L=0.20, w=0.058, h=0.078, sole_h=0.03), tris=400)

@piece
def b_toddler(p):
    """A dinosaur, size 92, with a tail that has a mind of its own."""
    p.frame(hip=0.20, neck=0.49, arm=(0.125, 0.425, 0.22), leg_x=0.066, chest=0.32, lean=0.01, head=1.02, ankle=0.06); b = trunk(p, (0.145, 0.13), (0.142, 0.125), (0.12, 0.10), belly=0.09, seat=0.10, neck=0.05, sh=0.05)
    p.vol(b, "top", p.spine(0.30, 0.42), [("top2", disc(0, 0.315, 0.10, 1, 0.115)), ("accent", without(specks(b, 3, 10, 0.02, 0.20, 0.43), disc(0, 0.315, 0.12, 1, 0.135)))], tris=1100)
    j1 = p.spring("tail1", "Body", (0, -0.13, 0.21), (0, -0.27, 0.17), 60, 4, 30); j2 = p.spring("tail2", j1, (0, -0.27, 0.17), (0, -0.40, 0.21), 45, 3, 40); c = Body(); c.curve([(0, -0.08, 0.235), (0, -0.20, 0.175), (0, -0.31, 0.165), (0, -0.41, 0.215)], [0.095, 0.066, 0.04, 0.012], n=5, k=0.02)
    w = lambda P: [("Body", sstep(-0.18, -0.10, P[:, 1])), (j1, (1 - sstep(-0.18, -0.10, P[:, 1])) * sstep(-0.31, -0.23, P[:, 1])), (j2, 1 - sstep(-0.31, -0.23, P[:, 1]))]; p.vol(c, "top", w, tris=500)
    for (y, z), r, bo in (((-0.115, 0.44), 0.034, "Chest"), ((-0.165, 0.355), 0.04, "Body"), ((-0.20, 0.262), 0.038, j1), ((-0.29, 0.215), 0.03, j1), ((-0.365, 0.225), 0.022, j2)): d = V(0, -0.62, 0.78) if z < 0.3 else V(0, -0.95, 0.35); q = V(0, y, z); p.add(cone(q - d * r * 0.7, q + d * r * 1.35, r, 8), "accent", bo)
    arm(p, "top", (0.056, 0.05, 0.045), 0.92, cuff="top2", k=0.70, tris=360)
    def paw(p, x, out): shoe(p, x, out, L=0.17, w=0.058, h=0.07, slot="top", sole="top2", sole_h=0.018, high=0.0, tris=340); [p.add(turn(sphere((x + i * 0.03, 0.078 - abs(i) * 0.008, 0.022), (0.013, 0.018, 0.013), 6, 8), x, out), "white", "FootR") for i in (-1, 0, 1)]
    leg(p, "top", (0.078, 0.066, 0.06), 0.98, shoe=paw, out=14, tris=340)

@piece
def b_granny(p):
    """A cardigan, a sensible skirt, a handbag with everything in it."""
    p.frame(hip=0.44, neck=0.88, arm=(0.175, 0.775, 0.42), leg_x=0.08, chest=0.60, lean=0.085, head=1.12); b = trunk(p, (0.185, 0.155), (0.175, 0.15), (0.17, 0.13), belly=0.09, bust=0.085, neck=0.06, hump=0.075, sh=0.064)
    p.vol(b, "top", p.spine(), [("top2", vee(0.52, 0.09, 0.87)), ("bottom", below(0.50)), ("accent", specks(b, 12, 11, 0.0145, 0.54, 0.80), ["top"])], tris=1300); [button(p, b, 0.045, z, 0.012, "gold") for z in (0.54, 0.60)]
    cloth(p, [(0, 0.53), (0, 0.43), (0, 0.22)], [0.17, 0.205, 0.215], regions=[("bottom2", stripes(0.24, 0.07, 0.012)), ("bottom2", stripes(0.0, 0.07, 0.012, axis=0))], most=12, tris=760); necklace(p, b, 0.088, 0.045, 13, 0.0125)
    x, z = -p.S[0] - 0.004, p.S[2] - p.L * 0.80; j = p.spring("bag", "ForeL", (x, 0.05, z), (x, 0.06, z - 0.2), 30, 2, 40); p.add(tube([(x - 0.004, 0.052 + math.sin(t) * 0.066, z - 0.028 + math.cos(t) * 0.062) for t in np.linspace(-2.2, 2.2, 15)], 0.009, 6), "shoe", j); c = Body(); c.ell((x, 0.052, z - 0.135), (0.05, 0.10, 0.075), k=0.01); p.vol(c, "shoe", j, [("gold", band(z - 0.092, z - 0.08))], tris=340); p.add(sphere((x, 0.052, z - 0.062), 0.014, 7, 9), "gold", j)
    arm(p, "top", (0.062, 0.058, 0.05), 0.95, cuff="top2", tris=420, k=0.95); leg(p, "sock", to=0, bare=(0.058, 0.054, 0.05), skin="sock", shoe=slipper, out=12); p.mark("prop", (1, 0, 0))

@piece
def b_grandpa(p):
    """Trousers up to the armpits, braces, slippers, a stick."""
    p.frame(hip=0.48, neck=0.95, arm=(0.175, 0.845, 0.45), leg_x=0.082, chest=0.64, lean=0.095, head=1.12); b = trunk(p, (0.17, 0.145), (0.17, 0.145), (0.165, 0.125), belly=0.115, neck=0.06, hump=0.07, sh=0.062)
    p.vol(b, "top", p.spine(), [("top2", stripes(0.0, 0.05, 0.012, axis=0)), ("bottom", below(0.70)), ("skin", vee(0.87, 0.045, 0.95))], tris=1300); p.add(xf(lathe([(0.166, -0.014), (0.180, -0.012), (0.180, 0.012), (0.166, 0.014)], 28), (0, 0.022, 0.70), rx(4), (1.0, 1.05, 1)), "dark", p.spine())
    for k in (1, -1): p.add(tube(spline([(k * 0.085, 0.175, 0.705), (k * 0.09, 0.17, 0.80), (k * 0.085, 0.075, 0.915), (k * 0.075, -0.085, 0.86), (k * 0.055, -0.155, 0.70)], 5), 0.012, 7, flat=0.5), "accent", "Chest"); button(p, b, k * 0.085, 0.70, 0.012, "gold")
    p.add(sphere((0, 0.155, 0.905), (0.013, 0.013, 0.013), 7, 9), "accent", "Chest"); [p.add(sphere((k * 0.034, 0.152, 0.905), (0.029, 0.013, 0.021), 8, 10, ry(k * -12)), "accent", "Chest") for k in (1, -1)]
    x, y, z = -p.S[0] + 0.03, p.S[1] + 0.01, p.S[2] - p.L - 0.085; p.add(tube(spline([(x, y - 0.075, z - 0.012), (x, y - 0.05, z + 0.012), (x, y + 0.02, z + 0.016), (x, y + 0.05, z - 0.02), (x, y + 0.052, z - 0.12), (x, y + 0.055, 0.02)], 5), 0.0125, 8), "extra2", "HandL"); p.add(sphere((x, y + 0.055, 0.014), 0.017, 7, 9), "dark", "HandL"); p.mark("prop", (2, 0, 0))
    arm(p, "top", (0.062, 0.058, 0.052), 0.92, cuff="top2", regions=[("top2", stripes(0.0, 0.05, 0.012, axis=0))], tris=420, k=0.98); leg(p, "bottom", (0.10, 0.085, 0.08), 0.97, shoe=slipper, out=14, tris=420)

@piece
def b_gym(p):
    """Never skips arm day. Legs: next week."""
    p.frame(hip=0.60, neck=1.16, arm=(0.27, 1.03, 0.50), leg_x=0.085, chest=0.80, lean=0.02, head=1.02, elbow=0.48); b = trunk(p, (0.145, 0.12), (0.145, 0.12), (0.235, 0.17), neck=0.088, sh=0.09); b.ell((0.095, 0.10, 0.98), (0.10, 0.09, 0.085), k=0.03, sym=True)
    p.vol(b, "skin", p.spine(), [("top", below(1.045)), ("skin", vee(0.90, 0.10, 1.05)), ("skin", vee(0.90, 0.12, 1.05, -1)), ("skin", both(lambda P, N: np.abs(P[:, 0]) - 0.185, above(0.92))), ("accent", disc(0.0, 0.80, 0.045), ["top"]), ("bottom", below(0.635)), ("bottom2", band(0.615, 0.635))], tris=1500)
    def pump(b, x, y, z): b.ell((x + 0.006, y, z - 0.03), (0.092, 0.10, 0.085), k=0.03); b.ell((x + 0.004, y + 0.016, z - 0.15), (0.08, 0.094, 0.082), k=0.035)
    arm(p, "skin", (0.105, 0.09, 0.066), 0, bare=(0.088, 0.088, 0.062), k=1.18, more=pump)
    leg(p, "bottom", (0.094, 0.088, 0.082), 0.44, [("bottom2", poly([(-0.012, 0.0), (0.012, 0.0), (0.012, 0.7), (-0.012, 0.7)], 0, 1))], flare=0.008, bare=(0.046, 0.042, 0.036), sock="sock", sock_to=0.22, shoe=foot_wear(L=0.27, w=0.07, h=0.095, sole_h=0.04, toe="accent"), out=12, tris=420)

@piece
def b_rain(p):
    """A raincoat down to the knees and rubber boots, whatever the forecast."""
    p.frame(hip=0.54, neck=1.02, arm=(0.185, 0.905, 0.46), leg_x=0.085, chest=0.70, lean=0.01, head=1.12); b = trunk(p, (0.18, 0.145), (0.165, 0.135), (0.165, 0.125), neck=0.066, sh=0.066, collar=0.01)
    p.vol(b, "top", p.spine(), [("top2", strip(0, 0.007))], tris=1200); cloth(p, [(0, 0.64), (0, 0.50), (0, 0.27)], [0.165, 0.205, 0.255], slot="top", name="coat", regions=[("top2", strip(0, 0.007)), ("top2", band(0.27, 0.29))], stiff=60, damp=6, most=14, wave=0.006, folds=7, tris=800)
    for z in (0.62, 0.72, 0.82): button(p, b, 0.04, z, 0.017, "accent")
    for k in (1, -1): p.patch(p.vcloth, p.jcloth[1], "top", k * 0.115, 0.475, 0.10, 0.075, 0.008, rot=k * 6)
    n = p.neck; c = Body(); c.curve([(-0.03, 0.105, n - 0.075), (-0.115, 0.04, n - 0.05), (-0.10, -0.065, n - 0.035), (0, -0.10, n - 0.045), (0.10, -0.065, n - 0.035), (0.115, 0.04, n - 0.05), (0.03, 0.105, n - 0.075)], [0.02, 0.032, 0.046, 0.056, 0.046, 0.032, 0.02]); c.ell((0, -0.12, n - 0.10), (0.085, 0.055, 0.09), k=0.05); p.vol(c, "top", "Chest", [("top2", below(n - 0.165))], tris=460)
    arm(p, "top", (0.068, 0.064, 0.062), 0.92, cuff="top2", tris=420); leg(p, "bottom", (0.085, 0.066, 0.06), 0.72, bare=(0.055, 0.056, 0.054), skin="bottom", shoe=welly, tris=360)

@piece
def b_work(p):
    """Dungarees, checked shirt, tool belt."""
    p.frame(hip=0.57, neck=1.10, arm=(0.225, 0.975, 0.49), leg_x=0.10, chest=0.76, lean=0.01, head=1.09); b = trunk(p, (0.185, 0.15), (0.185, 0.155), (0.195, 0.145), belly=0.11, neck=0.076, sh=0.078); ch = [("top2", stripes(0.02, 0.085, 0.014)), ("top2", stripes(0.03, 0.085, 0.014, axis=0))]
    p.vol(b, "top", p.spine(), ch + [("bottom", below(0.76)), ("bottom", poly([(-0.10, 0.74), (0.10, 0.74), (0.088, 0.93), (-0.088, 0.93)])), ("skin", vee(1.0, 0.045, 1.09))], tris=1400); p.patch(b, p.spine(), "bottom2", 0.0, 0.845, 0.11, 0.075, 0.007); p.add(tube([(0.03, 0.207, 0.84), (0.032, 0.196, 0.905)], 0.009, 6), "accent", "Chest")
    for k in (1, -1): p.add(tube(spline([(k * 0.078, 0.17, 0.92), (k * 0.095, 0.10, 1.045), (k * 0.09, -0.03, 1.065), (k * 0.065, -0.15, 0.92), (k * 0.045, -0.17, 0.74)], 5), 0.0155, 7, flat=0.5), "bottom", "Chest"); button(p, b, k * 0.078, 0.915, 0.015, "gold", "Chest")
    p.add(xf(lathe([(0.180, -0.024), (0.197, -0.022), (0.197, 0.022), (0.180, 0.024)], 30), (0, 0.004, 0.615), None, (1.0, 0.92, 1)), "extra2", "Body"); c = Body(); c.box((0.165, 0.09, 0.565), (0.028, 0.045, 0.045), 0.014, 0.01, R=rz(-48)); p.vol(c, "extra2", "Body", tris=240); p.add(tube([(0.172, 0.105, 0.57), (0.176, 0.108, 0.665)], [0.010, 0.012], 7), "accent", "Body"); p.add(rbox((0.176, 0.108, 0.675), (0.035, 0.012, 0.013), 0.005, R=rz(40)), "metal", "Body")
    arm(p, "top", (0.082, 0.07, 0.06), 0.62, regions=[("top2", stripes(0.02, 0.085, 0.014)), ("top2", stripes(0.03, 0.085, 0.014, axis=1))], cuff="top", bare=(0.056, 0.056, 0.05), tris=460, k=1.08); leg(p, "bottom", (0.112, 0.09, 0.082), 0.95, [("bottom2", disc(0.105, 0.33, 0.036))], shoe=foot_wear(L=0.27, w=0.074, h=0.10, high=0.03, sole_h=0.034), tris=460)

@piece
def b_coat(p):
    """A trench coat with a belt, tights, a handbag over the shoulder: on her way to something important."""
    p.frame(hip=0.68, neck=1.20, arm=(0.17, 1.08, 0.51), leg_x=0.072, chest=0.88, lean=0.0, head=1.07); b = trunk(p, (0.15, 0.12), (0.122, 0.105), (0.155, 0.115), bust=0.058, neck=0.056, sh=0.058)
    p.vol(b, "top", p.spine(), [("accent", vee(0.98, 0.07, 1.19)), ("top2", both(strip(0.05, 0.0045), below(0.985)))], tris=1200); [p.patch(b, "Chest", "top2", k * 0.078, 1.06, 0.05, 0.15, 0.007, rot=k * -20) for k in (1, -1)]
    p.add(xf(lathe([(0.118, -0.018), (0.136, -0.016), (0.136, 0.016), (0.118, 0.018)], 28), (0, 0, 0.845), None, (1.0, 0.88, 1)), "extra2", "Body"); p.add(rbox((0.0, 0.122, 0.845), (0.022, 0.008, 0.021), 0.005), "gold", "Body")
    cloth(p, [(0, 0.83), (0, 0.70), (0, 0.44)], [0.12, 0.165, 0.215], slot="top", name="coat", regions=[("top2", strip(0.05, 0.0045))], stiff=55, damp=6, most=16, wave=0.007, folds=6, tris=800); [button(p, b, x, z, 0.012, "gold") for x in (-0.03,) for z in (0.90, 0.955)]
    x, z = -0.205, 0.70; j = p.spring("bag", "Body", (-0.16, 0.0, 0.86), (x, 0.0, z), 45, 4, 24); c = Body(); c.ell((x - 0.01, 0.0, z), (0.045, 0.10, 0.07), k=0.01); p.vol(c, "shoe", j, [("gold", disc(x, z, 0.0))][:0], tris=320); p.add(tube(spline([(x + 0.02, 0.05, z + 0.05), (-0.15, 0.10, 0.92), (-0.02, 0.115, 1.09), (0.075, 0.035, 1.165), (0.05, -0.085, 1.10), (-0.10, -0.10, 0.92), (x + 0.02, -0.05, z + 0.05)], 5), 0.008, 6), "shoe", "Chest")
    arm(p, "top", (0.06, 0.054, 0.05), 0.95, cuff="top2", tris=420); leg(p, "bottom", to=0, bare=(0.054, 0.046, 0.038), skin="bottom", shoe=foot_wear(L=0.23, w=0.05, h=0.062, high=-0.03, sole_h=0.018))


# ---------------------------------------------------------------- heads
@piece
def f_ball(p): h = skull(); nose(h, "ball"); ears(h); head(p, h, tris=1200); face(p, 0.075, 0.215, 0.056, 0.062, 0.072, 0.055)
@piece
def f_round(p): h = skull(jaw=(0.178, 0.155, 0.112), jz=0.115, cheeks=0.055, neck=0.058); nose(h, "button", 0.158, 1.1); ears(h, 0.95); head(p, h, 0.042, 0.115, 0.125, tris=1200); face(p, 0.077, 0.214, 0.054, 0.06, 0.066, 0.058)
@piece
def f_long(p): h = skull(jaw=(0.146, 0.146, 0.128), jz=0.095, chin=0.042, chinw=0.045); nose(h, "long", 0.156, 1.0); ears(h, 1.12); head(p, h, 0.03, 0.106, 0.11, tris=1200); face(p, 0.073, 0.216, 0.052, 0.06, 0.046, 0.044)
@piece
def f_wide(p): h = skull(jaw=(0.186, 0.158, 0.115), jz=0.11, chin=0.03, chinw=0.08, neck=0.066, brow=0.02); nose(h, "wide", 0.16, 1.05); ears(h, 1.0); head(p, h, 0.034, 0.12, 0.122, tris=1200); face(p, 0.078, 0.216, 0.052, 0.054, 0.062, 0.062)
@piece
def f_fine(p): h = skull(jaw=(0.146, 0.143, 0.112), jz=0.108, chin=0.034, chinw=0.034, neck=0.052); nose(h, "point", 0.16, 0.95); ears(h, 0.82); head(p, h, 0.032, 0.106, 0.12, tris=1200); face(p, 0.075, 0.214, 0.057, 0.065, 0.058, 0.044)
@piece
def f_drop(p): h = skull(jaw=(0.165, 0.152, 0.118), jz=0.108, cheeks=0.03, brow=0.024, neck=0.064); nose(h, "drop", 0.165, 1.0); ears(h, 1.12); head(p, h, 0.034, 0.118, 0.134, tris=1200); face(p, 0.075, 0.218, 0.05, 0.054, 0.066, 0.052)
@piece
def f_old(p): h = skull(jaw=(0.158, 0.152, 0.108), jz=0.108, chin=0.036, chinw=0.055, cheeks=0.036, neck=0.05); nose(h, "hook", 0.158, 1.1); ears(h, 1.32, 0.004); head(p, h, 0.038, 0.115, 0.122, tris=1200, regions=[("nose", stripes(0.352, 0.022, 0.0035, n=3), ["skin"])][:0]); face(p, 0.074, 0.212, 0.048, 0.05, 0.060, 0.046)
@piece
def f_kid(p): h = skull(jaw=(0.172, 0.152, 0.10), jz=0.122, cheeks=0.05, neck=0.046); nose(h, "button", 0.158, 0.78); ears(h, 0.92); head(p, h, 0.04, 0.113, 0.128, tris=1200, regions=[("nose", spots([(0.075, 0.155), (0.094, 0.163), (0.11, 0.154), (-0.075, 0.155), (-0.094, 0.163), (-0.11, 0.154)], 0.0048), ["skin", "blush"])]); face(p, 0.078, 0.212, 0.062, 0.072, 0.074, 0.05)


# ---------------------------------------------------------------- hair
@piece
def h_part(p): a = scalp(0.335, 0.45, 0.02, 0.10, 0.018); a.curve([(-0.10, 0.12, 0.385), (0.02, 0.165, 0.405), (0.13, 0.14, 0.375), (0.185, 0.06, 0.31)], [0.034, 0.05, 0.046, 0.022], n=5, k=0.035); on_head(p, a, "hair", tris=900)
@piece
def h_quiff(p): a = scalp(0.345, 0.45, 0.02, 0.10, 0.014); a.curve([(-0.09, 0.11, 0.37), (-0.03, 0.16, 0.42), (0.05, 0.165, 0.475), (0.12, 0.10, 0.49)], [0.045, 0.062, 0.058, 0.012], n=5, k=0.04); a.chain([(0, 0.05, 0.42), (0, -0.10, 0.40)], [0.085, 0.07], k=0.04); on_head(p, a, "hair", tris=1000)
@piece
def h_messy(p):
    a = scalp(0.33, 0.35, 0.02, 0.09, 0.02); g = np.random.RandomState(8)
    for t, u in ((0.2, 0.2), (1.1, 0.5), (2.2, 0.55), (3.2, 0.5), (4.3, 0.55), (5.3, 0.5), (0.0, 0.8), (0.75, 0.85), (-0.75, 0.85), (1.6, 1.15), (-1.6, 1.15), (2.5, 1.2), (3.8, 1.2)): d = V(math.sin(t) * math.sin(u), math.cos(t) * math.sin(u), math.cos(u)); o = CR + d * (CRR + 0.012); f = V(math.sin(t + 0.6) * 0.5, math.cos(t + 0.6) * 0.5, 0.35 if u < 0.7 else -0.35); a.chain([o - d * 0.02, o + d * 0.03 + f * 0.05, o + d * 0.035 + f * 0.115], [0.048, 0.034, 0.007], k=0.02)
    on_head(p, a, "hair", tris=1300)
@piece
def h_bob(p):
    a = scalp(0.325, 0.12, 0.015, 0.02, 0.034, k=0.02); a.ell((0, -0.03, 0.13), (0.215, 0.185, 0.14), k=0.05); a.fn(lambda P: np.maximum(P[..., 2] - 0.325, 0.045 - P[..., 1]), (-0.4, 0.02, -0.2), (0.4, 0.4, 0.34), k=0.02, cut=True); a.box((0, 0, -0.26), (0.5, 0.5, 0.3), 0.01, k=0.02, cut=True); a.ell(CR + V(0, 0.01, -0.06), CRR * 0.93, k=0.01, cut=True); on_head(p, a, "hair", tris=1200)
@piece
def h_long(p):
    a = scalp(0.34, 0.5, 0.0, 0.05, 0.026); a.curve([(0.0, 0.15, 0.40), (0.11, 0.14, 0.37), (0.19, 0.08, 0.28), (0.215, 0.02, 0.15)], [0.035, 0.045, 0.042, 0.03], n=5, k=0.025, sym=True); on_head(p, a, "hair", tris=900)
    j = spring_at(p, "locks", (0, -0.12, 0.10), (0, -0.15, -0.22), 45, 5, 20); c = Body(); c.ell((0, -0.115, 0.13), (0.205, 0.105, 0.16), k=0.05); c.chain([(0.10, -0.12, 0.05), (0.105, -0.13, -0.12), (0.075, -0.135, -0.24)], [0.10, 0.085, 0.03], k=0.05, sym=True); c.chain([(0, -0.13, 0.05), (0, -0.15, -0.15), (0.01, -0.15, -0.28)], [0.10, 0.09, 0.03], k=0.05); on_head(p, c, "hair", tris=900, bone=lambda P: [("Head", sstep(0.0, 0.14, P[:, 2])), (j, 1 - sstep(0.0, 0.14, P[:, 2]))])
@piece
def h_pony(p):
    a = scalp(0.345, 0.55, 0.03, 0.09, 0.016); a.curve([(-0.10, 0.13, 0.365), (0.0, 0.17, 0.375), (0.10, 0.15, 0.35), (0.165, 0.10, 0.27)], [0.03, 0.036, 0.034, 0.014], n=5, k=0.025); on_head(p, a, "hair", tris=800)
    j = spring_at(p, "pony", (0, -0.19, 0.34), (0, -0.30, 0.10), 40, 4, 45); c = Body(); c.curve([(0, -0.17, 0.335), (0, -0.265, 0.37), (0, -0.325, 0.28), (0.01, -0.325, 0.13), (0.03, -0.295, 0.02)], [0.036, 0.06, 0.068, 0.052, 0.008], n=5, k=0.02); on_head(p, c, "hair", tris=560, bone=j); bit(p, sphere((0, -0.205, 0.352), (0.046, 0.022, 0.046), 8, 12, rx(25)), "accent")
@piece
def h_bun(p):
    a = scalp(0.345, 0.55, 0.03, 0.09, 0.016); a.curve([(0.02, 0.165, 0.375), (-0.09, 0.15, 0.36), (-0.17, 0.09, 0.27)], [0.036, 0.036, 0.014], n=5, k=0.025); on_head(p, a, "hair", tris=800); j = spring_at(p, "bun", (0, -0.05, 0.42), (0, -0.08, 0.54), 110, 7, 10); c = Body(); c.ell((0, -0.07, 0.475), (0.088, 0.086, 0.076), k=0.01); tufts(c, [([(0.05, -0.09, 0.52), (0.09, -0.10, 0.56), (0.14, -0.10, 0.565)], [0.024, 0.016, 0.004])]); on_head(p, c, "hair", tris=460, bone=j); bit(p, xf(lathe([(0.052, -0.012), (0.066, -0.01), (0.066, 0.012), (0.052, 0.014)], 20), (0, -0.06, 0.428), rx(12)), "accent")
@piece
def h_afro(p):
    a = scalp(0.34, 0.45, 0.0, 0.10, 0.03); a.ell((0, -0.045, 0.345), (0.265, 0.235, 0.205), k=0.05); a.fn(lambda P: np.maximum(P[..., 2] - 0.345 - 0.35 * (P[..., 1] - 0.16), 0.02 - P[..., 1]), (-0.4, 0.0, -0.1), (0.4, 0.4, 0.42), k=0.03, cut=True); a.noise = lambda P: 0.0045 * np.sin(P[..., 0] * 62) * np.sin(P[..., 1] * 58 + 1) * np.sin(P[..., 2] * 60); on_head(p, a, "hair", tris=1400)
@piece
def h_curls(p):
    a = scalp(0.335, 0.5, 0.0, 0.07, 0.02); g = np.random.RandomState(17)
    for i in range(30):
        t = g.rand() * 2 * np.pi; u = 0.2 + 1.65 * (i / 30) ** 0.8; d = V(math.sin(t) * math.sin(u), math.cos(t) * math.sin(u), math.cos(u))
        if d[1] > 0.30 and d[2] < 0.60: continue
        a.ell(CR + d * (CRR + 0.022), 0.052 + 0.018 * g.rand(), k=0.012)
    on_head(p, a, "hair", tris=1700, vox=0.009)
@piece
def h_mohawk(p):
    a = scalp(0.33, 0.5, 0.03, 0.12, 0.007); on_head(p, a, "hair2", tris=460); j = spring_at(p, "comb", (0, 0, 0.42), (0, -0.05, 0.62), 150, 7, 9); c = Body()
    for i in range(7): t = -0.75 + i * 0.42; d = V(0, -math.sin(t), math.cos(t)); o = CR + d * CRR; c.chain([o - d * 0.02, o + d * 0.08, o + d * (0.185 - abs(i - 2.4) * 0.014) + V(0, -0.02, 0)], [0.044, 0.036, 0.007], k=0.02)
    on_head(p, c, "hair", tris=900, bone=lambda P: [("Head", 1 - sstep(0.40, 0.52, P[:, 2])), (j, sstep(0.40, 0.52, P[:, 2]))])
@piece
def h_bald(p):
    """A wreath of hair and three strands that are combed over every morning."""
    a = Body(); a.ell(CR + V(0, -0.02, 0.0), CRR + 0.022, k=0.02); a.box((0, 0, 0.60), (0.5, 0.5, 0.32), 0.01, k=0.03, cut=True); a.box((0, 0.28, 0.2), (0.5, 0.25, 0.5), 0.01, k=0.03, cut=True); a.box((0, 0, -0.18), (0.5, 0.5, 0.3), 0.01, k=0.03, cut=True); a.ell((0.205, -0.045, 0.215), (0.036, 0.055, 0.058), k=0.02, sym=True); on_head(p, a, "hair", tris=700)
    for i, y in enumerate((0.058, 0.018, -0.022)): bit(p, tube(spline([(-0.165, y - 0.01, 0.345), (-0.07, y, 0.428), (0.05, y + 0.012, 0.438), (0.135, y + 0.02, 0.392)], 5), [0.013] * 13 + [0.009, 0.005, 0.002], 7), "hair")
@piece
def h_curlers(p):
    """Rollers in: she did not expect to meet anybody."""
    a = scalp(0.345, 0.5, 0.01, 0.08, 0.022); on_head(p, a, "hair", tris=700)
    for y, z, w, r in ((0.125, 0.395, 0.052, 0.040), (0.045, 0.450, 0.058, 0.044), (-0.05, 0.450, 0.058, 0.044), (-0.135, 0.395, 0.055, 0.042), (-0.185, 0.31, 0.05, 0.038)):
        for x in ((0, 0.118, -0.118) if z > 0.42 else (0.06, -0.06)):
            R = ry(90 + x * 190); q = V(x, y, z - (0.028 if abs(x) > 0.1 else 0)); bit(p, xf(lathe([(r * 0.9, -w * 0.7), (r, -w * 0.62), (r, w * 0.62), (r * 0.9, w * 0.7)], 10), q, R), "hair"); bit(p, xf(lathe([(0, -w), (r * 0.76, -w), (r * 0.8, -w * 0.8), (r * 0.8, w * 0.8), (r * 0.76, w), (0, w)], 9), q, R), "accent")
@piece
def h_granny(p):
    a = scalp(0.345, 0.5, 0.0, 0.08, 0.018)
    for i in range(9): t = -1.25 + i * 0.3125; a.ell((math.sin(t) * 0.185, math.cos(t) * 0.155, 0.362 - 0.10 * abs(t) ** 2.2 * 0.62), 0.047, k=0.014)
    for i in range(7): t = 1.9 + i * 0.41; a.ell((math.sin(t) * 0.18, math.cos(t) * 0.17, 0.20), 0.055, k=0.014)
    a.ell((0, -0.07, 0.46), (0.085, 0.08, 0.06), k=0.02); on_head(p, a, "hair", tris=1400)
@piece
def h_tails(p):
    """Two bunches."""
    a = scalp(0.335, 0.4, 0.03, 0.11, 0.018); a.curve([(-0.09, 0.15, 0.36), (0.0, 0.18, 0.345), (0.09, 0.15, 0.36)], [0.034, 0.038, 0.034], n=5, k=0.025); on_head(p, a, "hair", tris=760)
    for k in (1, -1): j = spring_at(p, "tail%s" % ("R" if k > 0 else "L"), (k * 0.19, -0.03, 0.33), (k * 0.33, -0.03, 0.20), 42, 4, 42); c = Body(); c.curve([(k * 0.175, -0.03, 0.335), (k * 0.255, -0.03, 0.365), (k * 0.315, -0.025, 0.28), (k * 0.31, -0.015, 0.165)], [0.032, 0.054, 0.056, 0.008], n=5, k=0.02); on_head(p, c, "hair", tris=420, bone=j); bit(p, sphere((k * 0.205, -0.03, 0.35), (0.021, 0.042, 0.042), 8, 11, ry(-k * 18)), "accent")
@piece
def h_bowl(p): a = scalp(0.318, 0.05, 0.0, 0.14, 0.03, k=0.012); a.box((0, 0, -0.03), (0.5, 0.5, 0.20), 0.01, k=0.015, cut=True); on_head(p, a, "hair", tris=900)
@piece
def h_under(p): on_head(p, scalp(0.31, 0.5, 0.02, 0.09, 0.012, under=0.36), "hair", tris=460)   # beneath a hat
@piece
def h_underlong(p):
    a = scalp(0.31, 0.5, 0.0, 0.0, 0.018, under=0.36); on_head(p, a, "hair", tris=460); j = spring_at(p, "locks", (0, -0.12, 0.12), (0, -0.15, -0.20), 45, 5, 20); c = Body(); c.ell((0, -0.115, 0.13), (0.20, 0.10, 0.13), k=0.05); c.chain([(0.115, -0.09, 0.08), (0.13, -0.09, -0.06), (0.10, -0.10, -0.18)], [0.09, 0.075, 0.02], k=0.05, sym=True); c.chain([(0, -0.13, 0.05), (0, -0.14, -0.10), (0.01, -0.14, -0.21)], [0.09, 0.08, 0.025], k=0.05); on_head(p, c, "hair", tris=760, bone=lambda P: [("Head", sstep(0.0, 0.14, P[:, 2])), (j, 1 - sstep(0.0, 0.14, P[:, 2]))])


# ---------------------------------------------------------------- hats
@piece
def c_cap(p):
    """A baseball cap."""
    c = cap_shell(0.03, 0.315, -5, 0.004, 0.95); on_head(p, c, "hat", tris=640, regions=[("hat2", both(disc(0, 0.385, 0.052, 1, 0.036)))]); P, T, N = sphere((0, 0, 0), (0.155, 0.135, 0.012), 8, 24); P = P + np.stack([0 * P[:, 0], 0 * P[:, 0], -1.5 * P[:, 0] ** 2], 1); bit(p, xf((P, T, normals(P, T)), (0, 0.235, 0.33), rx(-10)), "hat2"); bit(p, sphere((0, -0.01, 0.468), (0.018, 0.018, 0.009), 6, 10), "hat2")
@piece
def c_beanie(p):
    c = cap_shell(0.032, 0.30, -7, 0.012, 1.0); c.chain([(0, -0.02, 0.44), (0, -0.05, 0.50)], [0.10, 0.05], k=0.05); on_head(p, c, "hat", tris=640, regions=[("hat2", stripes(0.40, 0.06, 0.018))]); bit(p, xf(lathe([(0.205, -0.03), (0.229, -0.032), (0.236, -0.012), (0.234, 0.016), (0.222, 0.028), (0.205, 0.026)], 34), (0, -0.006, 0.325), rx(-7)), "hat2")
    j = spring_at(p, "bobble", (0, -0.05, 0.51), (0, -0.07, 0.62), 60, 4, 40); c = Body(); c.ell((0, -0.06, 0.55), 0.052, k=0.01); c.noise = lambda P: 0.006 * np.sin(P[..., 0] * 170) * np.sin(P[..., 1] * 170) * np.sin(P[..., 2] * 170); on_head(p, c, "hat2", tris=460, vox=0.007, bone=j)
@piece
def c_bucket(p): c = cap_shell(0.032, 0.315, -4, 0.0, 1.0); on_head(p, c, "hat", tris=560, regions=[("hat2", tilted(0.325, -4, 0.034))]); P, T, N = lathe([(0.20, 0.012), (0.225, 0.004), (0.29, -0.055), (0.287, -0.067), (0.222, -0.016), (0.20, -0.008)], 34); bit(p, xf((P, T, N), (0, -0.01, 0.335), rx(-4)), "hat")
@piece
def c_sun(p):
    """A straw hat as wide as a parasol."""
    c = cap_shell(0.03, 0.31, -6, 0.008, 1.0); on_head(p, c, "hat", tris=560, regions=[("hat2", tilted(0.325, -6, 0.042))]); P, T, N = lathe([(0.17, -0.004), (0.27, -0.014), (0.385, -0.012), (0.392, -0.003), (0.382, 0.006), (0.27, 0.004), (0.17, 0.012)], 40); a_ = np.arctan2(P[:, 0], P[:, 1]); r = np.hypot(P[:, 0], P[:, 1]); P = P + np.stack([0 * r, 0 * r, 0.024 * np.sin(a_ * 4 + 0.5) * (r / 0.385) ** 3], 1); bit(p, xf((P, T, normals(P, T)), (0, -0.012, 0.325), rx(-6)), "hat"); [bit(p, sphere((-0.14 + 0.026 * math.cos(q), 0.182 + 0.012 * math.cos(q), 0.365 + 0.026 * math.sin(q)), (0.017, 0.010, 0.017), 6, 8), "accent") for q in np.linspace(0, 2 * np.pi, 6)[:-1]]; bit(p, sphere((-0.142, 0.192, 0.365), 0.013, 6, 8), "gold")
@piece
def c_dino(p):
    """The hood that goes with the dinosaur."""
    c = Body(); c.ell(CR + V(0, -0.02, 0.012), CRR + V(0.062, 0.045, 0.045), k=0.02); c.ell((0, 0.06, 0.40), (0.15, 0.17, 0.07), k=0.05); c.fn(lambda P: np.maximum(np.hypot(P[..., 0] / 1.02, (P[..., 2] - 0.175) / 1.0) - 0.185, 0.03 - P[..., 1]), (-0.3, 0.0, -0.1), (0.3, 0.4, 0.5), 0.012, cut=True); c.box((0, 0, -0.24), (0.5, 0.5, 0.25), 0.01, 0.02, cut=True); c.ell(CR + V(0, 0, -0.01), CRR * 0.93, k=0.005, cut=True); on_head(p, c, "top", tris=1300)
    for k in (1, -1): bit(p, sphere((k * 0.092, 0.155, 0.468), (0.036, 0.034, 0.036), 9, 13), "white"); bit(p, sphere((k * 0.096, 0.180, 0.474), (0.017, 0.015, 0.02), 7, 10), "dark")
    for i in range(7): t = -1.02 + i * 0.34; o = V(math.sin(t) * 0.186, 0.182 - 0.10 * abs(t) ** 1.6, 0.175 + math.cos(t) * 0.186); bit(p, cone(o, o + V(-math.sin(t) * 0.028, 0.004, -math.cos(t) * 0.032), 0.0165, 7), "white")
    for y, z, r in ((0.05, 0.475, 0.036), (-0.06, 0.475, 0.044), (-0.165, 0.42, 0.046), (-0.225, 0.32, 0.042), (-0.235, 0.205, 0.034)): d = V(0, y * 0.9 - 0.02, z - 0.25); d /= np.linalg.norm(d); q = V(0, y, z); bit(p, cone(q - d * r * 0.8, q + d * r * 1.35, r, 8), "accent")
@piece
def c_phones(p):
    """Headphones: goes over any hair that lies flat."""
    bit(p, tube(spline([(-0.232, -0.01, 0.21), (-0.225, -0.01, 0.35), (-0.13, -0.01, 0.462), (0, -0.01, 0.49), (0.13, -0.01, 0.462), (0.225, -0.01, 0.35), (0.232, -0.01, 0.21)], 5), 0.018, 8, flat=0.6, up=(0, 1, 0)), "dark")
    for k in (1, -1): bit(p, xf(lathe([(0, -0.03), (0.058, -0.03), (0.068, -0.012), (0.068, 0.014), (0.052, 0.03), (0, 0.032)], 18), (k * 0.222, -0.005, 0.195), ry(k * 90)), "hat")
@piece
def c_propeller(p):
    """A cap with a propeller. It turns when he runs."""
    c = cap_shell(0.028, 0.32, -5, 0.004, 0.95); on_head(p, c, "hat", tris=640, regions=[("hat2", either(both(lambda P, N: P[:, 0], lambda P, N: P[:, 1]), both(lambda P, N: -P[:, 0], lambda P, N: -P[:, 1])))]); P, T, N = sphere((0, 0, 0), (0.12, 0.08, 0.012), 8, 20); bit(p, xf((P, T, N), (0, 0.215, 0.335), rx(-10)), "accent"); bit(p, tube([(0, -0.01, 0.455), (0, -0.01, 0.515)], 0.008, 6), "metal")
    p.bone("spin", "Head", *(HeadSpace(p).place((np.array([[0, -0.01, 0.512], [0, -0.01, 0.56]]), None, np.ones((2, 3))))[0])); [bit(p, leaf([(k * 0.008, -0.01, 0.514), (k * 0.06, -0.01, 0.52), (k * 0.12, -0.01, 0.514)], 0.026, 0.006, up=(0, k * 0.5, 1), nu=7), "accent" if k > 0 else "hat2", "spin") for k in (1, -1)]; bit(p, sphere((0, -0.01, 0.518), 0.014, 7, 9), "gold", "spin")
@piece
def c_sweat(p): bit(p, xf(lathe([(0.200, -0.024), (0.220, -0.024), (0.224, 0.0), (0.217, 0.024), (0.196, 0.024)], 30), (0, -0.006, 0.315), rx(-10)), "hat", regions=[("hat2", band(0.31, 0.32))][:0])
@piece
def c_flat(p):
    """Grandpa's flat cap."""
    c = Body(); c.ell((0, 0.0, 0.385), (0.222, 0.215, 0.075), k=0.02, R=rx(-9)); c.ell((0, 0.115, 0.365), (0.17, 0.115, 0.045), k=0.05, R=rx(-14)); c.box((0, 0, 0.03), (0.6, 0.6, 0.30), 0.01, 0.012, R=rx(-6), cut=True); on_head(p, c, "hat", tris=760, regions=[("hat2", stripes(0.0, 0.05, 0.008, axis=0)), ("hat2", stripes(0.0, 0.05, 0.008, axis=1))]); P, T, N = sphere((0, 0, 0), (0.14, 0.085, 0.010), 8, 22); P = P + np.stack([0 * P[:, 0], 0 * P[:, 0], -1.1 * P[:, 0] ** 2], 1); bit(p, xf((P, T, normals(P, T)), (0, 0.215, 0.334), rx(-16)), "hat2")
@piece
def c_ache(p):
    """Toothache: a cloth round the jaw, tied on top, and the cheek has doubled."""
    c = Body(); c.fn(lambda P: np.maximum(np.abs(np.hypot(P[..., 0] / 0.228, (P[..., 2] - 0.205) / 0.262) - 1.0) * 0.228 - 0.012, np.abs(P[..., 1] - 0.045 + 0.05 * (P[..., 2] - 0.2)) - 0.05) - 0.004, (-0.27, -0.05, -0.10), (0.27, 0.16, 0.50), 0); on_head(p, c, "white", tris=1000, vox=0.0085); bit(p, sphere((0, 0.035, 0.485), (0.026, 0.024, 0.022), 8, 10), "white")
    for k in (1, -1): bit(p, leaf([(k * 0.015, 0.035, 0.49), (k * 0.075, 0.035, 0.545), (k * 0.13, 0.03, 0.525)], 0.042, 0.012, up=(0, 1, 0), nu=8), "white")
    bit(p, sphere((0.135, 0.105, 0.095), (0.075, 0.07, 0.07), 11, 16), "blush")


# ---------------------------------------------------------------- beards and glasses
@piece
def w_full(p):
    c = Body(); c.fn(lambda P: np.linalg.norm((P - V(0, 0.022, 0.095)) / V(1.12, 1.08, 0.98), axis=-1) - 0.168, (-0.25, -0.2, -0.1), (0.25, 0.25, 0.3), 0); c.fn(lambda P: 0.120 + 0.9 * np.clip(np.abs(P[..., 0]) - 0.05, 0, 1) - P[..., 2], (-0.4, -0.4, -0.2), (0.4, 0.4, 0.5), 0.02, cut=True); c.box((0, -0.22, 0.1), (0.4, 0.21, 0.4), 0.01, 0.02, cut=True); c.ell((0, 0.205, 0.070), (0.07, 0.05, 0.028), k=0.014, cut=True)
    c.curve([(0, 0.20, 0.118), (0.055, 0.20, 0.114), (0.115, 0.165, 0.085)], [0.024, 0.024, 0.014], n=5, k=0.012, sym=True); on_head(p, c, "beard", tris=900)
@piece
def w_tash(p): c = Body(); c.curve([(0.0, 0.20, 0.118), (0.05, 0.215, 0.112), (0.105, 0.20, 0.088), (0.15, 0.17, 0.10)], [0.026, 0.032, 0.024, 0.006], n=5, k=0.012, sym=True); on_head(p, c, "beard", tris=460, vox=0.007)
@piece
def w_goatee(p): c = Body(); c.curve([(0, 0.165, 0.02), (0, 0.19, -0.02), (0.005, 0.195, -0.065)], [0.046, 0.036, 0.008], n=5, k=0.02); c.curve([(0.0, 0.20, 0.116), (0.045, 0.205, 0.110), (0.082, 0.19, 0.085)], [0.016, 0.017, 0.008], n=5, k=0.010, sym=True); on_head(p, c, "beard", tris=460, vox=0.007)
@piece
def w_walrus(p): c = Body(); c.curve([(0.0, 0.20, 0.125), (0.055, 0.215, 0.105), (0.095, 0.205, 0.045), (0.10, 0.19, 0.0)], [0.036, 0.042, 0.036, 0.012], n=5, k=0.016, sym=True); on_head(p, c, "beard", tris=560, vox=0.007)
@piece
def g_round(p): glasses(p, r=0.070, x=0.078, z=0.213, y=0.214, wire=0.0078, slot="extra")
@piece
def g_square(p): glasses(p, r=0.072, x=0.080, z=0.213, y=0.214, wire=0.0095, slot="dark", square=True, rh=0.058)
@piece
def g_sun(p): glasses(p, r=0.074, x=0.080, z=0.216, y=0.262, wire=0.010, slot="extra", rh=0.058, lens="dark")
@piece
def g_half(p): glasses(p, r=0.052, x=0.066, z=0.176, y=0.228, wire=0.006, slot="gold", rh=0.034)


# ---------------------------------------------------------------- pictures: some of them dressed
def who(name, pal, *ps):
    def f(): p = Folk("N_" + name, pal); [q(p) for q in ps]; return p.done(save=False)
    return f
A1 = who("a1", dict(top="f0643c", top2="fbeccc", accent="fbeccc", bottom="3c5c8c", bottom2="6c8cb8", shoe="f2c23c", hair="4a2c20", skin="e8b088"), b_tee, f_ball, h_part)
A2 = who("a2", dict(top="f4ead8", top2="d84c5c", bottom="4a6a94", bottom2="7898bc", shoe="d84c5c", hair="d87c34", skin="f6d0b0", extra="3c4c6c"), b_stripes, f_fine, h_pony, g_round)
A3 = who("a3", dict(top="6cb87c", top2="54a068", accent="f2efe0", bottom="4a4a5c", shoe="f0f0f0", sole="6cb87c", hair="241c20", skin="8c5a3c", blush="a4644c", nose="98604a", hat="e8504c"), b_hoodie, f_wide, h_bowl, c_phones)
A4 = who("a4", dict(top="f8c03c", top2="fdf4dc", accent="e8604c", shoe="e8604c", hair="6c3a24", skin="b87850", blush="c4705c", nose="bc7458"), b_dress, f_round, h_afro)
B1 = who("b1", dict(top="5cb0c8", top2="f6f0e0", bottom="c8b088", bottom2="a89068", accent="e8604c", shoe="6a4a34", sole="4a3426", hair="8a8078", beard="8a8078", skin="f0bc98"), b_dad, f_drop, h_bald, w_tash)
B2 = who("b2", dict(top="d0e4f4", accent="c84858", bottom="4a5468", bottom2="3c4658", shoe="4a3428", sole="2c2020", extra="48a0d0", extra2="b08c5c", hair="2c2420", skin="d8a078"), b_office, f_long, h_quiff, g_square)
B3 = who("b3", dict(top="e85c8c", top2="b83c68", bottom="38405c", accent="f8d048", shoe="6a4a38", hat="3ca8a8", hat2="f4f0e0", hair="e8b04c", skin="f8d8bc"), b_puffer, f_kid, h_underlong, c_beanie)
B4 = who("b4", dict(top="2c9c8c", accent="f8604c", top2="f8d048", extra="fbf4e0", bottom="e0c898", bottom2="c8ac78", shoe="7a5438", sole="5a3c28", hair="c88444", skin="f4a888", blush="e8604c", nose="e8705c", hat="f0dca0", hat2="e8604c"), b_tourist, f_ball, h_under, c_sun, g_sun)
C1 = who("c1", dict(top="f8f0dc", top2="4ca0d8", bottom="e8703c", bottom2="c85828", extra="6cc060", accent="f8d048", shoe="4ca0d8", hair="a85c2c", skin="f4c8a4", hat="4ca0d8", hat2="f8d048"), b_kid, f_kid, h_under, c_propeller)
C2 = who("c2", dict(top="6cc070", top2="e0f0b0", accent="f89048", skin="9c6844", blush="b46c54", nose="a4684c", hair="2c2020"), b_toddler, f_kid, c_dino)
C3 = who("c3", dict(top="b494cc", top2="f8f0ec", accent="e8d4f4", bottom="7c5c74", bottom2="98748c", shoe="8c4c54", sole="f0d8d8", sock="e0c8b4", hair="e4e4ec", skin="f4d0b8", gold="e8c058"), b_granny, f_old, h_curlers, g_half)
C4 = who("c4", dict(top="f4ecd8", top2="b8a888", bottom="8c7858", accent="b83c3c", shoe="6c4c3c", sole="d8c0a0", hair="dcdce0", beard="dcdce0", skin="ecc0a0", hat="7c7464", hat2="645c50"), b_grandpa, f_old, h_under, w_walrus, c_flat)
D1 = who("d1", dict(top="f8d048", bottom="2c3448", bottom2="f8d048", accent="2c3448", shoe="f0f0f0", sole="e8504c", hat="e8504c", hair="d8a850", skin="d89060", blush="cc7050", nose="d07c58"), b_gym, f_wide, h_messy, c_sweat)
D2 = who("d2", dict(top="f8c830", top2="e0a818", accent="f8f0dc", bottom="4a6a94", shoe="e8504c", sole="b83434", hair="3c2c48", skin="f8dcc4"), b_rain, f_round, h_bob)
D3 = who("d3", dict(top="c84c44", top2="f4e4c8", bottom="4c6c94", bottom2="3c5a80", accent="f8d048", extra2="8c5c38", shoe="7c5438", sole="3c2c24", hair="7c4c2c", beard="7c4c2c", hat="f8b030", hat2="d88c18", skin="e8ac84"), b_work, f_drop, h_under, w_full, c_cap)
D4 = who("d4", dict(top="d8bc90", top2="b89868", accent="d84c5c", extra2="7c5438", bottom="3c3444", shoe="9c3c44", hair="5c2c24", skin="fad8bc", lips="d84c5c"), b_coat, f_fine, h_long)
E1 = who("e1", dict(hair="e84c8c", hair2="4c2c44", skin="f0c8a8"), b_hoodie, f_long, h_mohawk, w_goatee)
E2 = who("e2", dict(hair="e4e4ec", skin="f4d0b8"), b_granny, f_round, h_granny)
E3 = who("e3", dict(hair="8c4c24", skin="f4c8a4", hat="8cc8b0"), b_kid, f_round, h_tails)
E4 = who("e4", dict(hair="3c2820", skin="c88c60", blush="b87050"), b_dad, f_wide, h_curls, c_ache)
