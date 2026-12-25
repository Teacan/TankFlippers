"""The people with a name (docs: n_kit.py). One function = one model N_<name>: clients here, shopkeepers and staff in n_shops.py."""
from n_kit import *
from n_kit import _lin, _out


def edna():
    """Grandma Edna: tiny, bent, a bun as big as her head with the knitting still in it, goldfish slippers."""
    p = Folk("N_Edna", dict(skin="f4d2b4", blush="f09c90", nose="f0ac94", hair="eceaf2", hair2="d4d0de", beard="eceaf2", top="d8688c", top2="f6d8dc", bottom="7c5a94", bottom2="6a4a82",
                            accent="58b8a0", dark="4a3444", gold="f0b848", extra="ff9a3c", extra2="fff4e0", shoe="ff9a3c", sole="e0702c", metal="b8a8c8", white="fffaf0"))
    p.frame(hip=0.38, neck=0.80, arm=(0.185, 0.70, 0.37), leg_x=0.075, chest=0.52, lean=0.07, head=1.12, ankle=0.06)
    b = Body(); b.ell((0, 0.0, 0.42), (0.185, 0.165, 0.15), k=0.06); b.ell((0, 0.015, 0.60), (0.165, 0.15, 0.15), k=0.08); b.ell((0, 0.02, 0.68), (0.13, 0.11, 0.08), k=0.06); yoke(b, p, 0.062)
    b.ell((0.066, 0.115, 0.565), (0.07, 0.062, 0.068), k=0.05, sym=True); b.chain([(0, 0.05, 0.74), (0, 0.066, 0.795)], [0.08, 0.068], k=0.04); b.ell((0, -0.085, 0.68), (0.12, 0.07, 0.09), k=0.06)
    p.vol(b, "top", p.spine(), [("top2", both(strip(0, 0.05), above(0.36))), ("accent", disc(-0.115, 0.49, 0.036)), ("extra2", both(stripes(0.49, 0.024, 0.006), disc(-0.115, 0.49, 0.030)))], tris=1500)
    for z in (0.46, 0.54, 0.62): button(p, b, 0.062, z, 0.012, "white")
    necklace(p, b, 0.115, 0.06, 15, 0.015)
    cloth(p, [(0, 0.40), (0, 0.15)], [0.165, 0.205], regions=[("bottom2", band(0.165, 0.195))])
    arm(p, "top", (0.06, 0.056, 0.05), 0.96, cuff="top2")
    def slipper(p, x, out):   # googly eyes on top, the tail behind
        shoe(p, x, out, L=0.24, w=0.07, h=0.10, sole_h=0.018, high=-0.03)
        for k in (1, -1):
            p.add(turn(sphere((x + k * 0.036, 0.085, 0.092), 0.026, 8, 12), x, out), "white", "FootR"); p.add(turn(sphere((x + k * 0.04, 0.102, 0.098), 0.014, 7, 10), x, out), "dark", "FootR")
            p.add(turn(leaf([(x, -0.075, 0.05), (x + k * 0.02, -0.12, 0.075), (x + k * 0.035, -0.16, 0.11)], 0.03, 0.008, up=(1, 0, 0), nu=7), x, out), "shoe", "FootR")
    leg(p, "skin", to=0, bare=(0.05, 0.046, 0.04), sock="white", sock_to=0.8, shoe=slipper, out=12)
    h = skull(jaw=(0.17, 0.15, 0.1), jz=0.115, cheeks=0.055, neck=0.055); nose(h, "ball", 0.15, 0.85); ears(h, 1.05); head(p, h, 0.04, 0.112, 0.118); face(p, 0.078, 0.205, 0.062, 0.066, 0.062, 0.05)
    a = scalp(0.34, 0.45, 0.03)
    for i in range(5): t = -0.13 + i * 0.065; a.ell((t, 0.135 - abs(t) * 0.35, 0.345 - abs(t) * 0.25), (0.042, 0.05, 0.036), k=0.012)
    on_head(p, a, "hair", tris=1000); jb = p.spring("bun", "Head", (0, p.lean - 0.06, p.neck + 0.44), (0, p.lean - 0.10, p.neck + 0.64), 60, 6, 14)
    c = Body(); c.ell((0, -0.075, 0.50), (0.145, 0.14, 0.125), k=0.02); c.noise = lambda P: 0.006 * np.sin(np.arctan2(P[..., 0], P[..., 2] - 0.5) * 3 + np.hypot(P[..., 0], P[..., 2] - 0.5) * 70)
    on_head(p, c, "hair", tris=1100, bone=jb); bit(p, xf(lathe([(0.10, -0.018), (0.118, -0.012), (0.122, 0), (0.118, 0.012), (0.10, 0.018)], 20), (0, -0.05, 0.40), rx(14)), "accent", jb)
    for d in (26, -34):
        q = V(0, -0.06, 0.51); r = V(math.sin(math.radians(d)), 0.25, math.cos(math.radians(d))); r /= np.linalg.norm(r); bit(p, tube([q - r * 0.2, q + r * 0.22], 0.0075, 7), "gold", jb); bit(p, sphere(q + r * 0.225, 0.018, 7, 10), "accent", jb)
    glasses(p, r=0.082, x=0.088, z=0.205, y=0.212, wire=0.0105, slot="accent"); return p.done()


def student():
    """Kevin, dorm room 4B: never slept, hoodie, pyjama trousers with fish on them, one shoe and one bunny slipper, an energy drink."""
    p = Folk("N_Student", dict(skin="f0c6a2", hair="7a4a28", hair2="8e5a34", top="5c6a80", top2="4a566a", accent="ff5a4c", bottom="8ec8e8", bottom2="ff9a4c", shoe="6cc060", sole="4a9a44", extra="f6c8d8", extra2="fbe6ee",
                               dark="26242e", metal="c8ccd4", white="f4f2ea", glow="7dff5a", sock="f2efe6"))
    p.frame(hip=0.60, neck=1.10, arm=(0.185, 0.985, 0.52), leg_x=0.088, chest=0.76, lean=0.085, head=1.13)
    b = trunk(p, (0.165, 0.13), (0.155, 0.125), (0.165, 0.125), belly=0.07, neck=0.075, hump=0.05)
    p.vol(b, "top", p.spine(), [("top2", below(0.60)), ("top2", poly([(-0.10, 0.63), (0.10, 0.63), (0.075, 0.75), (-0.075, 0.75)]))], tris=1500)
    # the hood lies on his back
    c = Body(); c.curve([(-0.02, 0.13, 1.03), (-0.115, 0.06, 1.055), (-0.10, -0.04, 1.07), (0, -0.075, 1.06), (0.10, -0.04, 1.07), (0.115, 0.06, 1.055), (0.02, 0.13, 1.03)], [0.022, 0.034, 0.05, 0.062, 0.05, 0.034, 0.022]); c.ell((0, -0.10, 1.0), (0.095, 0.06, 0.10), k=0.05); p.vol(c, "top", "Chest", tris=700)
    for k in (1, -1): p.add(tube([(k * 0.03, 0.155, 1.02), (k * 0.036, 0.185, 0.96), (k * 0.032, 0.18, 0.89)], 0.0065, 6), "white", "Chest"); p.add(sphere((k * 0.032, 0.18, 0.885), 0.011, 6, 8), "accent", "Chest")
    # headphones round the neck
    p.add(tube(spline([(-0.125, 0.12, 1.075), (-0.135, 0.02, 1.115), (0, -0.09, 1.145), (0.135, 0.02, 1.115), (0.125, 0.12, 1.075)], 6), 0.012, 7), "dark", "Chest")
    for k in (1, -1): p.add(xf(lathe([(0.0, -0.022), (0.042, -0.022), (0.046, -0.01), (0.046, 0.01), (0.034, 0.024), (0, 0.026)], 16), (k * 0.115, 0.15, 1.055), rx(-62) @ ry(k * 20)), "accent", "Chest")
    arm(p, "top", (0.068, 0.062, 0.05), 1.02, puff=0.016, cuff="top2")
    leg(p, "bottom", (0.095, 0.082, 0.07), 0.98, [("bottom2", either(fishes([(0.10, 0.47, 1), (0.075, 0.33, -1), (0.115, 0.20, 1)], 0.026), fishes([(0.08, 0.42, -1), (0.11, 0.26, 1)], 0.026, -1)))], flare=0.02)
    # one clog, one bunny slipper
    i0 = len(p.sh); shoe(p, p.legx, 10, L=0.25, w=0.066, h=0.09, high=-0.03); p.mirror(i0); del p.sh[i0]; shoe(p, p.legx, 10, L=0.25, w=0.072, h=0.105, slot="extra", sole="extra2", sole_h=0.02, high=-0.02)
    for k in (1, -1): p.add(turn(tube([(p.legx + k * 0.025, 0.05, 0.10), (p.legx + k * 0.04, 0.02, 0.155), (p.legx + k * 0.06, -0.02, 0.17)], [0.014, 0.02, 0.012], 8), p.legx, 10), "extra", "FootR"); p.add(turn(sphere((p.legx + k * 0.024, 0.125, 0.082), 0.010, 6, 8), p.legx, 10), "dark", "FootR")
    # the drink, in his left hand (held upright: the elbow is bent)
    x, z = -p.S[0] + 0.035, p.S[2] - p.L - 0.075; R = rx(-90); p.add(xf(lathe([(0, -0.055), (0.024, -0.055), (0.029, -0.047), (0.029, 0.047), (0.024, 0.055), (0, 0.053)], 16), (x, p.S[1] + 0.005, z), R), "dark", "HandL", [("glow", band(z - 0.012, z + 0.012)), ("metal", ahead(p.S[1] + 0.052))])
    h = skull(jaw=(0.15, 0.145, 0.115), jz=0.105, chin=0.03, chinw=0.04); nose(h, "long", 0.158, 0.85); ears(h, 1.15); head(p, h, 0.026, 0.11, 0.115, regions=[("blush", disc(0.078, 0.147, 0.05, 1, 0.022, True), ["skin"])]); face(p, 0.074, 0.21, 0.056, 0.058, 0.055, 0.045)
    a = scalp(0.325, 0.3, 0.02, 0.09, 0.02); tufts(a, [([(0, 0, 0.44), (0.03, 0.02, 0.50), (0.075, 0.04, 0.53)], [0.05, 0.036, 0.008]), ([(-0.06, -0.02, 0.43), (-0.10, -0.03, 0.49), (-0.16, -0.02, 0.51)], [0.05, 0.034, 0.008]), ([(0.10, -0.03, 0.40), (0.17, -0.05, 0.45), (0.22, -0.04, 0.44)], [0.05, 0.034, 0.008]),
        ([(-0.02, -0.12, 0.42), (-0.03, -0.18, 0.47), (0.0, -0.23, 0.47)], [0.05, 0.036, 0.008]), ([(-0.08, 0.12, 0.385), (-0.05, 0.19, 0.36), (0.0, 0.215, 0.315)], [0.045, 0.036, 0.01]), ([(0.06, 0.12, 0.39), (0.095, 0.18, 0.365), (0.12, 0.195, 0.32)], [0.045, 0.034, 0.01]), ([(-0.14, 0.05, 0.36), (-0.20, 0.08, 0.32), (-0.225, 0.075, 0.26)], [0.04, 0.03, 0.01])])
    on_head(p, a, "hair", tris=1400); return p.done()


def dentist():
    """Dr. Molar: more teeth than anybody needs, a quiff like a tooth, mirror on the forehead, a drill in the pocket."""
    p = Folk("N_Dentist", dict(skin="e8b48c", blush="e08c74", nose="e0987a", hair="f7f3e6", hair2="e6decb", top="f3fafa", top2="4cc4c8", bottom="4cc4c8", bottom2="3aa8ac", shoe="f3fafa", sole="4cc4c8", metal="b4c2cc", glass="d8f4fa", extra="58d0d4", accent="ff6a5c", dark="2c3440"))
    p.frame(hip=0.54, neck=1.06, arm=(0.215, 0.945, 0.46), leg_x=0.092, chest=0.72, lean=0.0, head=1.18)
    b = trunk(p, (0.17, 0.14), (0.155, 0.13), (0.195, 0.145), neck=0.082, collar=0.012)
    p.vol(b, "top", p.spine(0.66, 0.84), [("top2", above(1.035)), ("top2", either(strip(-0.075, 0.007), both(band(0.80, 0.812), strip(-0.12, 0.05))))], tris=1500)
    cloth(p, [(0, 0.60), (0, 0.45)], [0.168, 0.185], slot="top", name="coat", most=12, tris=600, regions=[("top2", strip(-0.075, 0.007)), ("top2", band(0.45, 0.47))])
    for z in (0.62, 0.72, 0.82, 0.92): button(p, b, -0.045, z, 0.012, "top2")
    p.patch(b, "Chest", "top", 0.095, 0.83, 0.088, 0.075, 0.006); p.patch(b, "Chest", "top2", 0.095, 0.862, 0.09, 0.014, 0.009)
    p.add(tube([(0.075, 0.152, 0.83), (0.073, 0.162, 0.915)], 0.007, 7), "accent", "Chest"); p.add(tube([(0.112, 0.146, 0.83), (0.114, 0.155, 0.90), (0.118, 0.178, 0.925)], 0.0055, 7), "metal", "Chest"); p.add(sphere((0.119, 0.182, 0.927), (0.016, 0.006, 0.016), 7, 12), "glass", "Chest")
    arm(p, "top", (0.07, 0.06, 0.053), 0.80, cuff="top2", hand_slot="extra", bare=(0.05, 0.048, 0.045), skin="extra", k=1.05)
    leg(p, "bottom", (0.095, 0.078, 0.07), 0.97, [("bottom2", below(0.115))], shoe=foot_wear(h=0.08, L=0.25))
    h = skull(jaw=(0.178, 0.155, 0.12), jz=0.10, chin=0.045, chinw=0.07); nose(h, "point", 0.165, 0.95); ears(h, 0.95); head(p, h, 0.03, 0.125, 0.14); face(p, 0.075, 0.225, 0.052, 0.058, 0.082, 0.088)
    a = scalp(0.345, 0.5, 0.03, 0.115); a.curve([(0, 0.10, 0.40), (0.0, 0.17, 0.44), (0.0, 0.16, 0.52), (0.0, 0.08, 0.56), (0.0, 0.05, 0.50)], [0.10, 0.095, 0.085, 0.062, 0.03], n=6, k=0.05); a.ell((0.06, 0.13, 0.49), (0.05, 0.06, 0.06), k=0.05, sym=True); on_head(p, a, "hair", tris=1400)
    # the forehead mirror
    bit(p, xf(lathe([(0.196, -0.013), (0.208, -0.013), (0.204, 0.013), (0.192, 0.013)], 34), (0, -0.006, 0.325), rx(-9)), "dark"); m = rx(-90 - 14); bit(p, xf(lathe([(0, 0.006), (0.044, 0.006), (0.052, 0.016), (0.056, 0.006), (0.05, -0.008), (0, -0.01)], 22), (0.07, 0.205, 0.352), rz(-16) @ m), "metal"); bit(p, xf(sphere((0, 0, 0.007), (0.043, 0.043, 0.004), 6, 18), (0.07, 0.205, 0.352), rz(-16) @ m), "glass"); return p.done()


def mum():
    """Mrs. Pemberton: three kids, no sleep. Bun with a pencil and a crayon in it, food on the apron, a toy fish in the pocket, odd socks."""
    p = Folk("N_Mum", dict(skin="f2cba8", hair="b8542c", hair2="a04622", top="f0a040", top2="f8d488", bottom="4c6a98", bottom2="3e5880", accent="fff2d8", extra="e85c7c", extra2="6cb85c", shoe="fff2d8", sole="e85c7c", gold="f2c23c", dark="3a2a30", glass="60c0e8", sock="e85c7c"))
    p.frame(hip=0.53, neck=1.03, arm=(0.195, 0.92, 0.46), leg_x=0.092, chest=0.72, lean=0.025, head=1.15)
    b = trunk(p, (0.205, 0.155), (0.16, 0.13), (0.165, 0.13), bust=0.082, seat=0.09, neck=0.076, sh=0.063)
    p.vol(b, "top", p.spine(), [("top2", stripes(0.6, 0.05, 0.012)), ("bottom", below(0.575)), ("skin", vee(0.93, 0.07, 1.02))], tris=1700)
    # the apron, with breakfast on it
    a = Body(); a.parts = list(b.parts); q = Body(); g = lambda P: b.dist(P) - 0.013
    q.fn(g, (-0.3, -0.1, 0.44), (0.3, 0.4, 0.95), 0); q.fn(lambda P: np.maximum(0.03 - P[..., 1], -9), (-0.5, -0.5, 0.2), (0.5, 0.03, 1.2), 0.004, cut=True); q.box((0, 0, 0.20), (0.5, 0.5, 0.24), 0.01, 0.006, cut=True); q.box((0, 0, 1.15), (0.5, 0.5, 0.25), 0.01, 0.006, cut=True)
    q.fn(lambda P: np.maximum(0.105 - np.abs(P[..., 0]), 0.75 - P[..., 2]), (-0.5, -0.5, 0.75), (0.5, 0.5, 1.2), 0.006, cut=True)
    p.vol(q, "accent", p.spine(), [("extra", either(disc(-0.07, 0.83, 0.03), disc(-0.045, 0.80, 0.02), disc(-0.09, 0.795, 0.013))), ("extra2", either(disc(0.10, 0.60, 0.03), disc(0.125, 0.57, 0.017))), ("gold", disc(0.03, 0.70, 0.021))], tris=900)
    p.patch(q, "Body", "accent", -0.03, 0.60, 0.15, 0.095, 0.006); p.patch(q, "Body", "extra", -0.03, 0.642, 0.152, 0.014, 0.010)
    f = V(-0.06, 0.225, 0.665); p.add(sphere(f, (0.026, 0.012, 0.034), 8, 12, ry(-14)), "glass", "Body"); p.add(leaf([f + V(-0.006, 0, 0.03), f + V(-0.018, 0, 0.055), f + V(-0.034, 0, 0.078)], 0.026, 0.006, up=(0, 1, 0), nu=6), "glass", "Body"); p.add(sphere(f + V(0.004, 0.011, 0.012), 0.0075, 6, 8), "white", "Body")
    for k in (1, -1): p.add(tube(spline([(k * 0.09, 0.15, 0.89), (k * 0.085, 0.085, 0.985), (k * 0.055, -0.02, 1.035), (0, -0.06, 1.035)], 5), 0.009, 7), "extra", "Chest")
    p.add(tube(spline([(-0.195, 0.04, 0.665), (-0.12, -0.13, 0.68), (0, -0.165, 0.69), (0.12, -0.13, 0.68), (0.195, 0.04, 0.665)], 5), 0.011, 7), "extra", "Body")
    for k in (1, -1): p.add(leaf([(0, -0.175, 0.69), (k * 0.05, -0.205, 0.72), (k * 0.09, -0.19, 0.69)], 0.03, 0.007, up=(0, -1, 0), nu=7), "extra", "Body")
    arm(p, "top", (0.062, 0.058, 0.054), 0.62, cuff="top2", regions=[("top2", stripes(0.6, 0.05, 0.012))], bare=(0.046, 0.043, 0.04)); leg(p, "bottom", (0.105, 0.078, 0.068), 0.84, [("bottom2", band(0.13, 0.165))], bare=(0.05, 0.046, 0.04), sock="sock", sock_to=0.3, shoe=foot_wear(h=0.075, high=-0.02))
    h = skull(jaw=(0.158, 0.148, 0.108), jz=0.115, cheeks=0.03, neck=0.055); nose(h, "button", 0.16, 1.0); ears(h, 0.85); head(p, h, 0.032, 0.11, 0.128, regions=[("blush", disc(0.076, 0.150, 0.045, 1, 0.017, True), ["skin"])]); face(p, 0.074, 0.212, 0.058, 0.064, 0.07, 0.05)
    a = scalp(0.335, 0.5, 0.02, 0.11, 0.022); tufts(a, [([(-0.10, 0.10, 0.39), (-0.16, 0.13, 0.33), (-0.185, 0.11, 0.24)], [0.05, 0.036, 0.012]), ([(0.02, 0.13, 0.40), (0.10, 0.165, 0.37), (0.17, 0.13, 0.30), (0.19, 0.10, 0.22)], [0.045, 0.045, 0.035, 0.010]), ([(0.0, 0.14, 0.40), (0.02, 0.20, 0.42), (0.05, 0.23, 0.39)], [0.02, 0.012, 0.004]), ([(-0.15, -0.10, 0.18), (-0.18, -0.10, 0.12), (-0.17, -0.07, 0.07)], [0.03, 0.02, 0.005])])
    on_head(p, a, "hair", tris=1300); jb = p.spring("bun", "Head", (0, -0.06, p.neck + 0.44), (0.03, -0.10, p.neck + 0.60), 70, 6, 18); c = Body(); c.ell((0.02, -0.07, 0.47), (0.085, 0.085, 0.075), k=0.02)
    tufts(c, [([(0.05, -0.07, 0.52), (0.09, -0.06, 0.57), (0.13, -0.05, 0.57)], [0.03, 0.016, 0.004]), ([(-0.02, -0.08, 0.53), (-0.05, -0.09, 0.58), (-0.09, -0.07, 0.59)], [0.03, 0.016, 0.004]), ([(0.02, -0.14, 0.49), (0.03, -0.20, 0.50), (0.02, -0.23, 0.46)], [0.03, 0.016, 0.004])]); on_head(p, c, "hair", tris=800, bone=jb)
    bit(p, tube([(-0.10, -0.03, 0.44), (0.15, -0.10, 0.535)], 0.0095, 6), "gold", jb); bit(p, cone((0.148, -0.0995, 0.5345), (0.185, -0.11, 0.549), 0.0098, 6), "skin", jb); bit(p, tube([(0.12, -0.02, 0.42), (-0.075, -0.115, 0.56)], 0.012, 7), "glass", jb); return p.done()


def chef():
    """Chef Takumi: a barrel with forearms, a hat as tall as his patience is short, a fish trying to leave the apron pocket."""
    p = Folk("N_Chef", dict(skin="eebc90", hair="26222c", hair2="26222c", beard="26222c", top="f6f3ec", top2="d8463c", bottom="3a4254", bottom2="2c3242", accent="d8463c", extra="6cb0d8", extra2="d8eaf4", shoe="2c2a34", sole="54505c", hat="fbf9f4", hat2="d8463c", dark="26222c", gold="f0b848"))
    p.frame(hip=0.44, neck=1.02, arm=(0.27, 0.90, 0.46), leg_x=0.115, chest=0.64, lean=0.02, head=1.18, elbow=0.46)
    jb = p.spring("belly", "Body", (0, 0.05, 0.60), (0, 0.30, 0.58), 90, 7, 10)
    b = trunk(p, (0.225, 0.19), (0.25, 0.215), (0.235, 0.185), belly=0.17, neck=0.10, sh=0.09, collar=0.01)
    def w(P): t = sstep(0.62, 0.86, P[:, 2]); g = np.exp(-((P[:, 2] - 0.6) / 0.13) ** 2 - (P[:, 0] / 0.17) ** 2) * sstep(0.10, 0.28, P[:, 1]) * 0.9; return [("Body", (1 - t) * (1 - g)), ("Chest", t * (1 - g)), (jb, g)]
    p.vol(b, "top", w, [("bottom", below(0.45)), ("top2", above(0.985)), ("top2", both(strip(0.0, 0.008), above(0.8)))], tris=1700)
    q = Body(); q.fn(lambda P: b.dist(P) - 0.014, (-0.4, -0.1, 0.30), (0.4, 0.6, 0.9), 0); q.fn(lambda P: 0.02 - P[..., 1], (-0.6, -0.6, 0.1), (0.6, 0.02, 1.2), 0.006, cut=True); q.box((0, 0, 0.12), (0.6, 0.6, 0.255), 0.01, 0.008, cut=True); q.box((0, 0, 1.02), (0.6, 0.6, 0.30), 0.01, 0.008, cut=True)
    p.vol(q, "accent", w, tris=1000); p.patch(q, w, "accent", 0.075, 0.55, 0.15, 0.10, 0.008); p.patch(q, w, "top", 0.075, 0.594, 0.155, 0.016, 0.012)
    p.add(tube(spline([(-0.25, 0.03, 0.70), (-0.17, -0.17, 0.70), (0, -0.225, 0.70), (0.17, -0.17, 0.70), (0.25, 0.03, 0.70)], 5), 0.014, 7), "accent", "Body")
    # the fish: only its tail and a very worried back half
    f = p.spring("fish", jb, (0.075, 0.32, 0.60), (0.10, 0.345, 0.78), 60, 4, 30); c = Body(); c.chain([(0.07, 0.31, 0.56), (0.08, 0.322, 0.64), (0.092, 0.33, 0.69)], [0.045, 0.036, 0.015], k=0.02); p.vol(c, "extra", f, [("extra2", lambda P, N: N[:, 1] - 0.55)], tris=260)
    for k in (1, -1): p.add(leaf([(0.092, 0.33, 0.685), (0.092 + k * 0.028, 0.334, 0.735), (0.092 + k * 0.05, 0.33, 0.79)], 0.034, 0.008, up=(0, 1, 0), nu=7), "extra", f)
    for z in (0.82, 0.90): button(p, b, -0.06, z, 0.016, "top2"); button(p, b, 0.06, z, 0.016, "top2")
    arm(p, "top", (0.092, 0.08, 0.074), 0.46, cuff="top2", bare=(0.066, 0.078, 0.052), k=1.22); leg(p, "bottom", (0.13, 0.10, 0.088), 0.96, [("bottom2", pins(p.legx, 0, 10, 0.005))], shoe=foot_wear(h=0.10, L=0.27, w=0.072))
    h = skull(jaw=(0.19, 0.165, 0.115), jz=0.115, cheeks=0.06, neck=0.08); nose(h, "wide", 0.162, 1.05); ears(h, 1.0); head(p, h, 0.036, 0.13, 0.125); face(p, 0.078, 0.222, 0.05, 0.052, 0.066, 0.052)
    on_head(p, scalp(0.31, 0.5, 0.02, 0.12, 0.012), "hair", tris=700)
    m = Body(); m.curve([(0, 0.215, 0.118), (0.05, 0.215, 0.115), (0.10, 0.20, 0.10), (0.135, 0.185, 0.06), (0.13, 0.19, 0.02)], [0.016, 0.018, 0.014, 0.010, 0.003], n=5, k=0.01); m.curve([(0, 0.215, 0.118), (-0.05, 0.215, 0.115), (-0.10, 0.20, 0.10), (-0.135, 0.185, 0.06), (-0.13, 0.19, 0.02)], [0.016, 0.018, 0.014, 0.010, 0.003], n=5, k=0.01); on_head(p, m, "beard", tris=420, vox=0.006, ao=False)
    # the hat: a band and a cloud on a spring
    p.add(HeadSpace(p).place(xf(lathe([(0.196, -0.03), (0.21, -0.032), (0.215, 0.05), (0.20, 0.06)], 32), (0, -0.01, 0.34), rx(-6))), "hat", "Head", [("hat2", HeadSpace(p).field(band(0.330, 0.352)))])
    jh = p.spring("hat", "Head", (0, p.lean, p.neck + 0.45), (0, p.lean - 0.02, p.neck + 0.82), 45, 4, 24); c = Body(); c.chain([(0, -0.012, 0.36), (0, -0.012, 0.60)], [0.19, 0.205], k=0.03); c.box((0, 0, 0.14), (0.5, 0.5, 0.24), 0.01, 0.02, cut=True)
    for i in range(7): a_ = i * 2 * math.pi / 7; c.ell((math.sin(a_) * 0.13, -0.012 + math.cos(a_) * 0.13, 0.665 + 0.012 * (i % 3)), (0.095, 0.095, 0.075), k=0.03)
    c.ell((0, -0.012, 0.72), (0.12, 0.12, 0.07), k=0.05); on_head(p, c, "hat", tris=1300, vox=0.010, bone=lambda P: [("Head", 1 - sstep(0.36, 0.50, P[:, 2])), (jh, sstep(0.36, 0.50, P[:, 2]))]); return p.done()


def lady():
    """Lady Goldfinch: an opera singer's chest, a tower of hair with a nest in it, and somebody lives in the nest."""
    p = Folk("N_Lady", dict(skin="f6d6bc", blush="f0a0a0", nose="f2b4a0", hair="f2c860", hair2="dca83c", top="a02850", top2="f2c23c", bottom="a02850", bottom2="82203f", accent="f7efe2", extra="ffd84a", extra2="8a5a34", gold="f2c23c", white="fffaf0", dark="2c1c28", lips="d83c54", shoe="f2c23c", sole="c8942c", glass="7ce0e8"))
    p.frame(hip=0.52, neck=1.10, arm=(0.205, 0.955, 0.47), leg_x=0.08, chest=0.74, lean=-0.03, head=1.10, sh=-0.01)
    b = trunk(p, (0.17, 0.145), (0.158, 0.138), (0.19, 0.155), bust=0.105, neck=0.064, sh=0.066)
    p.vol(b, "top", p.spine(), [("skin", either(above(0.985), ball((0, 0.10, 1.03), 0.12)))], tris=1700)
    cloth(p, [(0, 0.66), (0, 0.56), (-0.005, 0.34), (-0.02, 0.10), (-0.03, 0.03)], [0.165, 0.222, 0.235, 0.28, 0.31], regions=[("gold", band(0.05, 0.075)), ("bottom2", stripes(0.0, 0.11, 0.02, axis=0))], stiff=50, wave=0.012, folds=9, tris=1300)
    # a fur (it used to be somebody)
    c = Body(); n = 15
    for i in range(n): a_ = math.radians(-150 + i * 300 / (n - 1)); c.ell((math.sin(a_) * 0.185, -0.005 + math.cos(a_) * 0.165, 0.955 - 0.045 * math.cos(a_)), (0.06, 0.06, 0.052), k=0.02)
    p.vol(c, "accent", "Chest", tris=1300, vox=0.010)
    p.pearls = necklace(p, b, 0.088, 0.03, 13, 0.015, "white", z=1.055); p.add(sphere((0, 0.135, 0.985), (0.022, 0.012, 0.028), 8, 12), "glass", "Chest")
    arm(p, "skin", (0.056, 0.05, 0.045), 0, bare=(0.054, 0.052, 0.045), skin="accent", k=0.95); leg(p, "skin", to=0, bare=(0.05, 0.046, 0.04), shoe=foot_wear(h=0.07, high=-0.03, L=0.22, w=0.052))
    h = skull(jaw=(0.158, 0.15, 0.11), jz=0.112, cheeks=0.045, chin=0.035, neck=0.054, neck_to=-0.13); nose(h, "point", 0.168, 0.9); ears(h, 0.8); head(p, h, 0.036, 0.115, 0.125); face(p, 0.075, 0.218, 0.056, 0.06, 0.066, 0.042)
    p.add(HeadSpace(p).place(sphere((0.062, 0.176, 0.098), 0.0085, 6, 8)), "dark", "Head")
    for k in (1, -1): bit(p, sphere((k * 0.222, 0.0, 0.118), (0.015, 0.015, 0.024), 7, 10), "gold")
    a = scalp(0.335, 0.5, 0.02, 0.10, 0.02); a.ell((0, 0.09, 0.39), (0.15, 0.10, 0.07), k=0.04); on_head(p, a, "hair", tris=900)
    jt = p.spring("tower", "Head", (0, p.lean - 0.02, p.neck + 0.44), (0, p.lean - 0.05, p.neck + 0.85), 70, 5, 12); c = Body(); c.chain([(0, -0.03, 0.40), (0, -0.045, 0.54), (0, -0.05, 0.66)], [0.17, 0.165, 0.12], k=0.05)
    c.noise = lambda P: 0.007 * np.sin(P[..., 2] * 95 + np.arctan2(P[..., 0], P[..., 1] + 0.04) * 1.0); on_head(p, c, "hair", tris=1700, vox=0.009, bone=lambda P: [("Head", 1 - sstep(0.38, 0.5, P[:, 2])), (jt, sstep(0.38, 0.5, P[:, 2]))])
    # tiara, nest, goldfinch
    bit(p, xf(lathe([(0.176, -0.012), (0.188, -0.012), (0.188, 0.012), (0.176, 0.012)], 30), (0, -0.02, 0.425), rx(-12)), "gold")
    for i in range(-2, 3): a_ = i * 0.33; q = V(math.sin(a_) * 0.183, -0.02 + math.cos(a_) * 0.183, 0.445 + math.cos(a_) * 0.035); bit(p, cone(q, q + V(0, 0.012, 0.075 - abs(i) * 0.018), 0.02, 8), "gold"); bit(p, sphere(q + V(0, 0.014, 0.012), 0.012, 7, 9), "glass" if i % 2 == 0 else "lips")
    c = Body(); c.ell((0.02, -0.05, 0.775), (0.10, 0.10, 0.05), k=0.01); c.ell((0.02, -0.05, 0.81), (0.07, 0.07, 0.045), k=0.012, cut=True); c.noise = lambda P: 0.0045 * np.sin(P[..., 2] * 260 + np.arctan2(P[..., 0] - 0.02, P[..., 1] + 0.05) * 5); on_head(p, c, "extra2", tris=700, vox=0.006, bone=jt)
    c = Body(); c.ell((0.02, -0.045, 0.825), (0.045, 0.056, 0.045), k=0.02); c.ell((0.02, -0.015, 0.885), (0.037, 0.037, 0.036), k=0.018); c.chain([(0.02, -0.10, 0.84), (0.02, -0.16, 0.875)], [0.018, 0.012], k=0.02); jf = p.spring("finch", jt, (0.02 * p.hs, p.lean - 0.05, p.neck + 0.88), (0.02 * p.hs, p.lean - 0.02, p.neck + 1.02), 160, 6, 30)
    on_head(p, c, "extra", tris=520, vox=0.006, bone=jf, regions=[("dark", behind(-0.11)), ("lips", both(ahead(0.0), below(0.905), above(0.862)))]); bit(p, cone((0.02, 0.016, 0.884), (0.02, 0.05, 0.878), 0.012, 8), "accent", jf)
    for k in (1, -1): bit(p, sphere((0.02 + k * 0.022, 0.012, 0.898), 0.0075, 6, 8), "dark", jf)
    return p.done()


def kraken():
    """Dr. Kraken: hair like a squid, one eye bigger than the other, and something green growing out of his left sleeve."""
    p = Folk("N_Kraken", dict(skin="e6d2b8", blush="d89c94", nose="d8a08c", hair="e8f2f4", hair2="bcd8e0", top="f2f4f2", top2="d8e0de", bottom="463c5c", bottom2="38304a", accent="48e080", extra="3cb878", extra2="a8f0c0", shoe="2e2a36", sole="48e080", dark="2a2834", metal="94a0ac", glow="6cff9c", glass="6cff9c", gold="c8943c"))
    p.frame(hip=0.50, neck=0.97, arm=(0.195, 0.865, 0.49), leg_x=0.08, chest=0.66, lean=0.12, head=1.22)
    b = trunk(p, (0.155, 0.13), (0.145, 0.125), (0.165, 0.13), neck=0.072, hump=0.085, sh=0.064)
    p.vol(b, "top", p.spine(), [("dark", vee(0.62, 0.085, 0.96)), ("accent", poly([(-0.018, 0.93), (0.018, 0.93), (0.026, 0.70), (0.0, 0.665), (-0.026, 0.70)]))], tris=1500)
    cloth(p, [(0.0, 0.56), (0.0, 0.36), (-0.02, 0.20)], [0.158, 0.185, 0.215], slot="top", name="coat", stiff=45, damp=5, most=26, regions=[("top2", band(0.20, 0.222)), ("dark", strip(0.0, 0.012)), ("extra", either(disc(0.12, 0.35, 0.034), disc(0.085, 0.31, 0.018)))], wave=0.010, folds=7, tris=1000)
    for k in (1, -1): p.patch(b, "Chest", "top2", k * 0.082, 0.865, 0.05, 0.15, 0.007, rot=k * -24)
    arm(p, "top", (0.064, 0.062, 0.06), 0.98, cuff="top2", hand_slot="dark", k=1.12)
    # the left hand did not make it: a tentacle did
    i = [n for n, q in enumerate(p.sh) if q[5][0][0] == "HandL"]; [p.sh.pop(n) for n in reversed(i)]; x, y, z = -p.S[0], p.S[1], p.S[2] - p.L; j1 = p.spring("ten1", "ForeL", (x, y, z), (x, y + 0.02, z - 0.13), 55, 4, 40); j2 = p.spring("ten2", j1, (x, y + 0.02, z - 0.13), (x + 0.02, y + 0.09, z - 0.26), 40, 3, 55)
    c = Body(); c.curve([(x, y, z + 0.05), (x, y + 0.01, z - 0.08), (x - 0.01, y + 0.04, z - 0.19), (x + 0.01, y + 0.105, z - 0.235), (x + 0.02, y + 0.13, z - 0.17), (x + 0.01, y + 0.10, z - 0.155)], [0.047, 0.042, 0.032, 0.024, 0.017, 0.010], n=6, k=0.012); p.vol(c, "extra", lambda P: [("ForeL", sstep(z - 0.02, z + 0.03, P[:, 2])), (j1, (1 - sstep(z - 0.02, z + 0.03, P[:, 2])) * sstep(z - 0.17, z - 0.09, P[:, 2])), (j2, 1 - sstep(z - 0.17, z - 0.09, P[:, 2]))], tris=620, vox=0.007)
    for t in range(5): q, m = c.snap((x + 0.006, y + 0.055 + t * 0.018, z - 0.03 - t * 0.036)); p.add(sphere(q, 0.0135 - t * 0.0012, 7, 10), "extra2", j1 if t < 3 else j2)
    leg(p, "bottom", (0.085, 0.066, 0.06), 0.96, shoe=foot_wear(h=0.10, high=0.05, sole_h=0.03))
    # a flask on the belt
    f = p.spring("flask", "LegR", (0.15, 0.10, 0.52), (0.16, 0.12, 0.40), 60, 4, 35); p.add(xf(lathe([(0, 0), (0.045, 0.0), (0.05, 0.012), (0.018, 0.075), (0.018, 0.10), (0, 0.10)], 16), (0.158, 0.125, 0.40)), "glow", f, glow=0.7); p.add(xf(lathe([(0, 0.095), (0.022, 0.095), (0.02, 0.125), (0, 0.125)], 12), (0.158, 0.125, 0.40)), "gold", f)
    h = skull(jaw=(0.142, 0.14, 0.12), jz=0.095, chin=0.05, chinw=0.035, brow=0.02); nose(h, "hook", 0.155, 1.15); ears(h, 1.25); head(p, h, 0.024, 0.10, 0.115, regions=[("blush", disc(0.078, 0.15, 0.045, 1, 0.018, True), ["skin"])]); face(p, 0.076, 0.215, 0.054, 0.056, 0.045, 0.058, k=(0.78, 1.22))
    a = scalp(0.385, 0.75, -0.01, 0.13, 0.014); on_head(p, a, "hair", tris=600)
    # eight arms of hair
    for i, (ang, up) in enumerate(((-62, 0.05), (-100, -0.03), (-140, -0.06), (180, -0.03), (140, -0.06), (100, -0.03), (62, 0.05), (-15, 0.16), (25, 0.17))):
        s, c_ = math.sin(math.radians(ang)), math.cos(math.radians(ang)); r = V(s, c_, 0); o = V(0, -0.02, 0.36) + r * 0.14 + V(0, 0, up * 0.5); e = o + r * 0.16 + V(0, 0, up + 0.03); t = V(-c_, s, 0) * (0.05 if i % 2 else -0.05)
        j = p.spring("hair%d" % i, "Head", HeadSpace(p).place((o[None], None, np.ones((1, 3))))[0][0], HeadSpace(p).place((e[None], None, np.ones((1, 3))))[0][0], 60, 5, 32)
        c = Body(); c.curve([o - r * 0.05, o + r * 0.06 + V(0, 0, up * 0.2), o + r * 0.12 + V(0, 0, up * 0.6 - 0.02) + t * 0.3, e + t * 0.4 + V(0, 0, 0.02), e + t + V(0, 0, 0.065), e - r * 0.03 + t * 1.1 + V(0, 0, 0.075)], [0.056, 0.05, 0.04, 0.03, 0.02, 0.010], n=5, k=0.01); on_head(p, c, "hair", tris=360, vox=0.008, bone=j, regions=[("hair2", lambda P, N: -N[:, 2] - 0.55)])
    # goggles, pushed up
    bit(p, xf(lathe([(0.184, -0.014), (0.199, -0.014), (0.195, 0.014), (0.180, 0.014)], 32), (0, -0.006, 0.335), rx(-13)), "dark")
    for k in (1, -1): q = V(k * 0.062, 0.196, 0.372); R = rz(-k * 16) @ rx(-90 + 24); bit(p, xf(lathe([(0.034, -0.02), (0.052, -0.018), (0.056, 0.012), (0.05, 0.024), (0.040, 0.024), (0.040, 0.01)], 20), q, R), "metal"); bit(p, xf(sphere((0, 0, 0.012), (0.041, 0.041, 0.010), 7, 18), q, R), "glass", glow=0.35)
    return p.done()


def farmer():
    """Farmer Bertha: wide, cheerful, dungarees with patches, a straw hat that a duck considers hers."""
    p = Folk("N_Farmer", dict(skin="e8b088", blush="e07860", nose="e08c70", hair="d88a3c", top="d8504a", top2="f4ead8", bottom="5078a8", bottom2="3e6090", accent="f2c23c", hat="ecc870", hat2="c85048", extra="fbf6ea", extra2="f2943c", shoe="4a7a4c", sole="2e4c34", gold="f2c23c", dark="2a2630", white="fbf6ea"))
    p.frame(hip=0.42, neck=0.98, arm=(0.285, 0.86, 0.45), leg_x=0.12, chest=0.62, lean=0.0, head=1.12, elbow=0.46)
    b = trunk(p, (0.255, 0.205), (0.255, 0.20), (0.24, 0.18), belly=0.12, bust=0.11, seat=0.12, neck=0.085, sh=0.088)
    plaid = [("top2", both(stripes(0.02, 0.10, 0.016), above(0.40))), ("top2", stripes(0.05, 0.10, 0.016, axis=0))]
    p.vol(b, "top", p.spine(), plaid + [("bottom", below(0.60)), ("bottom", both(poly([(-0.135, 0.59), (0.135, 0.59), (0.115, 0.80), (-0.115, 0.80)]))), ("skin", vee(0.86, 0.075, 0.97)), ("accent", disc(-0.16, 0.50, 0.04))], tris=1500)
    p.patch(b, p.spine(), "bottom2", 0.0, 0.70, 0.13, 0.085, 0.007)
    for k in (1, -1): p.add(tube(spline([(k * 0.105, 0.245, 0.785), (k * 0.125, 0.16, 0.92), (k * 0.12, 0.02, 0.965), (k * 0.10, -0.13, 0.90), (k * 0.07, -0.20, 0.72), (k * 0.05, -0.235, 0.60)], 5), 0.018, 8, flat=0.5), "bottom", "Chest"); button(p, b, k * 0.105, 0.775, 0.020, "gold", "Chest")
    arm(p, "top", (0.092, 0.082, 0.072), 0.56, regions=[("top2", stripes(0.02, 0.10, 0.016)), ("top2", stripes(0.05, 0.10, 0.016, axis=1))], cuff="top", bare=(0.066, 0.068, 0.055), k=1.18)
    def welly(p, x, out): shoe(p, x, out, L=0.27, w=0.08, h=0.095, high=0.10, sole_h=0.03, tris=520)
    leg(p, "bottom", (0.145, 0.112, 0.094), 0.80, [("accent", disc(0.12, 0.27, 0.036))], bare=(0.07, 0.065, 0.06), shoe=welly, out=12)
    h = skull(jaw=(0.20, 0.165, 0.12), jz=0.115, cheeks=0.072, neck=0.075); nose(h, "button", 0.16, 1.25); ears(h, 0.95); head(p, h, 0.047, 0.135, 0.13); face(p, 0.076, 0.222, 0.052, 0.058, 0.068, 0.066)
    a = scalp(0.31, 0.5, 0.03, 0.10, 0.016, under=0.35); on_head(p, a, "hair", tris=800)
    for k in (1, -1):
        j = p.spring("plait%s" % ("R" if k > 0 else "L"), "Head", HeadSpace(p).place((np.array([[k * 0.19, -0.02, 0.14]]), None, np.ones((1, 3))))[0][0], HeadSpace(p).place((np.array([[k * 0.225, 0.03, -0.08]]), None, np.ones((1, 3))))[0][0], 55, 5, 35); c = Body()
        for i in range(4): c.ell((k * (0.198 + 0.008 * i), -0.02 + 0.012 * i, 0.125 - i * 0.05), (0.036 - i * 0.003, 0.034 - i * 0.003, 0.034), k=0.012)
        c.ell((k * 0.232, 0.032, -0.085), (0.022, 0.022, 0.032), k=0.008); on_head(p, c, "hair", tris=420, vox=0.007, bone=j); bit(p, xf(sphere((0, 0, 0), (0.026, 0.026, 0.012), 7, 12), (k * 0.229, 0.027, -0.052)), "hat2", j)
    # a straw in the mouth, the hat, the duck
    bit(p, tube(spline([(0.035, 0.175, 0.066), (0.075, 0.25, 0.075), (0.13, 0.30, 0.10)], 5), 0.0055, 6), "accent"); bit(p, sphere((0.135, 0.304, 0.104), (0.02, 0.012, 0.012), 6, 8), "accent")
    c = cap_shell(0.034, 0.30, -6, 0.015, 0.95, 0.01); c.noise = lambda P: 0.0022 * np.sin(P[..., 2] * 220); on_head(p, c, "hat", tris=800, regions=[("hat2", tilted(0.325, -6, 0.042))])
    br = lathe([(0.17, -0.004), (0.26, -0.016), (0.345, -0.012), (0.352, -0.003), (0.342, 0.006), (0.26, 0.004), (0.17, 0.014)], 40); P, T, N = br; P = P + np.stack([0 * P[:, 0], 0 * P[:, 0], 0.045 * (np.abs(P[:, 0]) / 0.35) ** 2 - 0.02 * np.sin(np.arctan2(P[:, 0], P[:, 1]) * 5) * (np.hypot(P[:, 0], P[:, 1]) / 0.35) ** 3], 1); bit(p, xf((P, T, normals(P, T)), (0, -0.012, 0.325), rx(-6)), "hat")
    j = p.spring("duck", "Head", (0, 0, p.neck + 0.53), (0, 0.06, p.neck + 0.68), 120, 6, 18); c = Body(); c.ell((0.02, -0.02, 0.51), (0.066, 0.088, 0.055), k=0.02); c.chain([(0.02, -0.09, 0.525), (0.02, -0.13, 0.56)], [0.03, 0.012], k=0.03); c.chain([(0.02, 0.035, 0.53), (0.02, 0.05, 0.60)], [0.03, 0.026], k=0.03); c.ell((0.02, 0.055, 0.625), (0.040, 0.042, 0.038), k=0.015); c.ell((0.075, -0.03, 0.518), (0.02, 0.055, 0.032), k=0.01); c.ell((-0.035, -0.03, 0.518), (0.02, 0.055, 0.032), k=0.01)
    on_head(p, c, "extra", tris=800, vox=0.007, bone=j); bit(p, sphere((0.02, 0.108, 0.617), (0.021, 0.030, 0.009), 8, 12), "extra2", j)
    for k in (1, -1): bit(p, sphere((0.02 + k * 0.029, 0.082, 0.638), 0.008, 6, 8), "dark", j)
    return p.done()


def curator():
    """Curator Ines: one long black line with red glasses, a haircut drawn with a ruler and an earring that is probably art."""
    p = Folk("N_Curator", dict(skin="9c6844", blush="b8705a", nose="a86c50", hair="1e1c26", top="2c2c3a", top2="e8443c", bottom="2c2c3a", bottom2="20202c", accent="e8443c", shoe="e8443c", sole="b02c28", white="f6f3ea", gold="f2c23c", glass="8ce0ec", dark="1e1c26", lips="d8443c", extra="f6f3ea"))
    p.frame(hip=0.80, neck=1.40, arm=(0.165, 1.27, 0.60), leg_x=0.07, chest=1.0, lean=-0.01, head=1.06)
    b = trunk(p, (0.145, 0.115), (0.115, 0.095), (0.145, 0.11), neck=0.064, sh=0.055, collar=0.045)
    p.vol(b, "top", p.spine(), [("top2", both(lambda P, N: 0.0055 - np.abs(P[:, 0] * 0.7 + (P[:, 2] - 1.08) * 0.7), above(0.9)))] if False else [], tris=1100)
    cloth(p, [(0, 0.88), (0, 0.72), (0, 0.44)], [0.128, 0.142, 0.098], name="skirt", most=6, tris=700, regions=[("accent", poly([(0.02, 0.43), (0.13, 0.43), (0.13, 0.60)]))])
    for k, r, z in ((0, 0.034, 1.02),): p.add(xf(lathe([(0.018, -0.008), (r, -0.008), (r, 0.008), (0.018, 0.008)], 24), (0, 0.128, z), rx(-90)), "gold", "Chest")
    p.add(tube(spline([(-0.05, -0.02, 1.415), (-0.075, 0.07, 1.30), (0, 0.128, 1.052), (0.075, 0.07, 1.30), (0.05, -0.02, 1.415)], 6), 0.005, 6), "gold", "Chest")
    arm(p, "top", (0.053, 0.048, 0.042), 0.97, k=0.95); leg(p, "bottom", (0.068, 0.052, 0.046), 1.0, shoe=foot_wear(L=0.24, w=0.05, h=0.065, high=-0.03, sole_h=0.02))
    h = skull(jaw=(0.14, 0.142, 0.118), jz=0.105, chin=0.04, chinw=0.04, neck=0.05); nose(h, "point", 0.16, 1.25); ears(h, 0.8); head(p, h, 0.028, 0.105, 0.12); face(p, 0.076, 0.215, 0.054, 0.055, 0.052, 0.036)
    # the bob: short on one side, long on the other
    a = scalp(0.318, 0.12, 0.01, 0.13, 0.03, k=0.012); q = Body(); q.fn(lambda P: np.linalg.norm((P - CR - V(0, -0.012, -0.03)) / V(1.16, 1.12, 1.18), axis=-1) - 0.2, (-0.3, -0.3, -0.05), (0.3, 0.3, 0.5), 0)
    q.fn(lambda P: np.maximum(P[..., 2] - 0.325, 0.075 - P[..., 1]), (-0.4, 0.05, -0.2), (0.4, 0.4, 0.34), 0.012, cut=True); q.fn(lambda P: (P[..., 2] - (0.125 + 0.42 * P[..., 0])) * 0.9, (-0.4, -0.4, -0.3), (0.4, 0.4, 0.3), 0.010, cut=True); q.fn(lambda P: np.linalg.norm((P - CR - V(0, 0, -0.03)) / V(1.0, 1.0, 1.0), axis=-1) - 0.185, (-0.2, -0.2, 0), (0.2, 0.2, 0.42), 0.01, cut=True)
    on_head(p, q, "hair", tris=1500)
    H = HeadSpace(p); j = p.spring("ear", "Head", H.place((np.array([[0.215, 0.02, 0.15]]), None, np.ones((1, 3))))[0][0], H.place((np.array([[0.225, 0.02, 0.0]]), None, np.ones((1, 3))))[0][0], 40, 3, 40); bit(p, sphere((0.215, 0.02, 0.125), 0.022, 8, 12), "accent", j); bit(p, rbox((0.216, 0.02, 0.07), (0.007, 0.034, 0.034), 0.004, R=rx(45)), "gold", j); bit(p, sphere((0.217, 0.02, 0.003), 0.017, 8, 12), "white", j)
    glasses(p, r=0.082, x=0.09, z=0.213, y=0.222, wire=0.0125, slot="accent"); return p.done()


def keeper():
    """The Keeper (?), vanished in 1887: no legs since, a beard that turns into mist and a lantern that still burns."""
    p = Folk("N_Keeper", dict(skin="b8ecec", blush="8cd4dc", nose="98dce0", hair="ecfcfa", beard="ecfcfa", top="4c7c98", top2="b0e4e8", bottom="8cd8dc", bottom2="b8f0ee", accent="f2d060", hat="35607c", hat2="ecfcfa", gold="f2d878", glow="fff0a0", dark="284860", metal="6c98a8", white="ecfcfa", glass="fff6c8", extra="d8fbf6"))
    p.frame(hip=0.50, neck=1.05, arm=(0.24, 0.92, 0.47), leg_x=0.09, chest=0.70, lean=0.02, head=1.16)
    b = trunk(p, (0.20, 0.165), (0.195, 0.165), (0.21, 0.16), belly=0.09, neck=0.08, sh=0.078)
    p.vol(b, "top", p.spine(), [("top2", strip(0, 0.006))], tris=1400)
    for z in (0.62, 0.72, 0.82): button(p, b, 0.07, z, 0.017, "gold"); button(p, b, -0.07, z, 0.017, "gold")
    # from the coat down he is mist
    j1 = p.spring("mist1", "Body", (0, 0, 0.52), (0, -0.04, 0.26), 40, 4, 26); j2 = p.spring("mist2", j1, (0, -0.04, 0.26), (0, -0.16, 0.05), 26, 3, 45); c = Body(); c.chain([(0, 0, 0.56), (0, 0, 0.42), (0, -0.03, 0.27), (0.02, -0.10, 0.15), (-0.01, -0.19, 0.10), (0.01, -0.26, 0.13)], [0.19, 0.20, 0.155, 0.095, 0.05, 0.012], k=0.04)
    for a_ in (40, 110, 180, 250, 320): s, q = math.sin(math.radians(a_)), math.cos(math.radians(a_)); c.chain([(s * 0.13, q * 0.12, 0.40), (s * 0.165, q * 0.15 - 0.02, 0.26), (s * 0.15, q * 0.13 - 0.06, 0.17)], [0.07, 0.045, 0.008], k=0.05)
    p.vol(c, "bottom", lambda P: [("Body", sstep(0.40, 0.52, P[:, 2])), (j1, (1 - sstep(0.40, 0.52, P[:, 2])) * sstep(0.16, 0.28, P[:, 2])), (j2, 1 - sstep(0.16, 0.28, P[:, 2]))], [("bottom2", below(0.24)), ("top", above(0.44)), ("top2", band(0.425, 0.445))], tris=1300)
    arm(p, "top", (0.078, 0.07, 0.062), 0.97, cuff="top2", k=1.1)
    # the lantern in his left hand, hanging from the ring
    x, z = -p.S[0] + 0.02, p.S[2] - p.L - 0.125; y = p.S[1]; j = p.spring("lamp", "HandL", (x, y, z), (x, y, z - 0.2), 30, 2, 60); p.add(xf(tube([(math.cos(t) * 0.036, 0, math.sin(t) * 0.036) for t in np.linspace(0, 2 * math.pi, 17)], 0.007, 6, cap=False), (x, y, z), rz(90)), "metal", j)
    q = V(x, y, z - 0.16); p.add(xf(lathe([(0, 0.122), (0.02, 0.12), (0.062, 0.078), (0.062, 0.066), (0, 0.066)], 16), q), "hat", j); p.add(xf(lathe([(0, -0.052), (0.06, -0.052), (0.066, -0.045), (0.066, -0.032), (0, -0.032)], 16), q), "hat", j); p.add(sphere(q + V(0, 0, 0.018), (0.045, 0.045, 0.05), 10, 14), "glow", j, glow=0.95)
    for i in range(4): a_ = i * math.pi / 2 + 0.6; p.add(tube([q + V(math.cos(a_) * 0.057, math.sin(a_) * 0.057, -0.035), q + V(math.cos(a_) * 0.057, math.sin(a_) * 0.057, 0.07)], 0.0055, 5), "metal", j)
    h = skull(jaw=(0.165, 0.15, 0.115), jz=0.11, cheeks=0.03, brow=0.026); nose(h, "drop", 0.168, 1.05); ears(h, 1.1); head(p, h, 0.036, 0.115, 0.14); face(p, 0.075, 0.215, 0.054, 0.058, 0.07, 0.05)
    a = scalp(0.31, 0.5, 0.02, 0.08, 0.018); on_head(p, a, "hair", tris=600)
    jb = p.spring("beard", "Head", (0, p.lean + 0.12, p.neck + 0.05), (0, p.lean + 0.20, p.neck - 0.28), 45, 4, 26); c = Body(); c.ell((0, 0.085, 0.045), (0.165, 0.115, 0.095), k=0.03); c.curve([(0, 0.13, 0.0), (0.02, 0.165, -0.12), (-0.02, 0.19, -0.24), (0.03, 0.20, -0.36)], [0.12, 0.09, 0.055, 0.008], n=5, k=0.05); c.curve([(0.09, 0.12, 0.0), (0.12, 0.15, -0.10), (0.09, 0.18, -0.20)], [0.06, 0.045, 0.006], n=5, k=0.03); c.curve([(-0.09, 0.12, 0.0), (-0.13, 0.15, -0.09), (-0.10, 0.18, -0.18)], [0.06, 0.045, 0.006], n=5, k=0.03)
    c.ell((0, 0.21, 0.072), (0.062, 0.06, 0.024), k=0.014, cut=True); c.curve([(0, 0.205, 0.118), (0.06, 0.20, 0.112), (0.12, 0.165, 0.075)], [0.028, 0.026, 0.014], n=5, k=0.012); c.curve([(0, 0.205, 0.118), (-0.06, 0.20, 0.112), (-0.12, 0.165, 0.075)], [0.028, 0.026, 0.014], n=5, k=0.012)
    on_head(p, c, "beard", tris=1300, vox=0.008, bone=lambda P: [("Head", sstep(-0.10, 0.02, P[:, 2])), (jb, 1 - sstep(-0.10, 0.02, P[:, 2]))], regions=[("bottom", below(-0.24))])
    # the captain's cap, a little too big and a little crooked
    R = rx(-7) @ ry(6); m = lambda pr, z: bit(p, xf(lathe(pr, 34), (0, -0.01, z), R), "hat2" if z > 0.38 else "hat"); m([(0.205, -0.03), (0.218, -0.03), (0.222, 0.03), (0.21, 0.035)], 0.345); m([(0.0, 0.078), (0.12, 0.076), (0.235, 0.058), (0.262, 0.036), (0.25, 0.012), (0.212, -0.004), (0, -0.004)], 0.385)
    P, T, N = sphere((0, 0, 0), (0.155, 0.10, 0.013), 9, 26); P = P + np.stack([0 * P[:, 0], 0 * P[:, 0], -0.9 * P[:, 0] ** 2], 1); bit(p, xf((P, T, normals(P, T)), (0.0, 0.225, 0.318), R @ rx(-14)), "dark"); bit(p, xf(sphere((0, 0, 0), (0.026, 0.012, 0.026), 8, 12), (0.0, 0.205, 0.372)), "gold"); return p.done()


def shark():
    """Gillbert Sharkowitz, AquaCorp: a shark in a pinstripe suit who thinks nobody has noticed the fin."""
    p = Folk("N_Shark", dict(skin="8ca8bc", blush="7490a8", nose="7490a8", hair="5c7890", top="3a3650", top2="5a5478", bottom="3a3650", bottom2="5a5478", accent="d8344c", white="f4f0e6", hat="2c283c", hat2="d8344c", gold="f2c23c", shoe="2a2434", sole="f4f0e6", dark="2a2434", glass="d8f4fa", extra="e4ecf0", extra2="f2c23c", lips="b03048"))
    p.frame(hip=0.34, neck=0.98, arm=(0.30, 0.85, 0.44), leg_x=0.105, chest=0.58, lean=0.0, head=1.24, elbow=0.48)
    jb = p.spring("belly", "Body", (0, 0.05, 0.52), (0, 0.34, 0.50), 80, 6, 10); b = trunk(p, (0.24, 0.20), (0.285, 0.245), (0.255, 0.20), belly=0.18, neck=0.115, sh=0.095)
    def w(P): t = sstep(0.54, 0.80, P[:, 2]); g = np.exp(-((P[:, 2] - 0.52) / 0.15) ** 2 - (P[:, 0] / 0.19) ** 2) * sstep(0.10, 0.30, P[:, 1]) * 0.9; return [("Body", (1 - t) * (1 - g)), ("Chest", t * (1 - g)), (jb, g)]
    p.vol(b, "top", w, [("top2", pins(0, 0, 26, 0.003)), ("white", vee(0.54, 0.105, 0.96)), ("accent", poly([(-0.02, 0.93), (0.02, 0.93), (0.036, 0.62), (0.0, 0.565), (-0.036, 0.62)])), ("bottom", below(0.33))], tris=1700)
    for k in (1, -1): p.patch(b, "Chest", "top2", k * 0.115, 0.81, 0.062, 0.17, 0.008, rot=k * -24)
    for z in (0.505, 0.425): button(p, b, 0.0, z, 0.02, "gold", w)
    p.patch(b, "Chest", "accent", -0.165, 0.765, 0.05, 0.032, 0.012, rot=-12)
    # a watch chain, the fin through the back of the jacket
    p.add(tube([V(*(lambda q, m: q + m * 0.004)(*b.snap((x, 0.5, 0.505 - 0.05 * math.sin(math.pi * x / 0.16))))) for x in np.linspace(0.0, 0.16, 9)], 0.007, 6), "gold", jb); f = p.spring("fin", "Chest", (0, -0.18, 0.72), (0, -0.40, 0.86), 130, 8, 12)
    c = Body(); c.fn(lambda P: np.maximum.reduce([np.abs(P[..., 0]) - 0.028 * np.clip((P[..., 1] + 0.46) / 0.25, 0.25, 1), -(P[..., 1] + 0.16) * 0.0 + P[..., 1] + 0.12, 0.60 - P[..., 2] - (P[..., 1] + 0.18) * 0.35, (P[..., 2] - 0.80 + (P[..., 1] + 0.16) * 0.55) * 0.87, np.hypot(P[..., 1] + 0.10, P[..., 2] - 0.66) - 0.34, 0.17 - np.hypot(P[..., 1] + 0.42, P[..., 2] - 0.62)]) - 0.012, (-0.06, -0.46, 0.55), (0.06, -0.10, 0.98), 0)
    p.vol(c, "skin", f, tris=380, ao=False)
    arm(p, "top", (0.098, 0.082, 0.066), 0.96, cuff="white", regions=[("top2", pins(p.S[0] + 0.004, p.S[1], 8, 0.003))], k=1.12); leg(p, "bottom", (0.135, 0.105, 0.09), 0.97, [("bottom2", pins(p.legx, 0, 9, 0.003))], shoe=foot_wear(L=0.26, w=0.066, h=0.075, high=-0.02))
    # the head: a snout, gills, no neck
    h = Body(); h.ell(CR, CRR * V(1.0, 1, 0.98), k=0.05, tag="skull"); h.ell((0, 0.03, 0.10), (0.20, 0.175, 0.125), k=0.10, tag="jaw"); h.ell((0, 0.17, 0.165), (0.105, 0.085, 0.042), k=0.06, tag="jaw"); h.chain([(0, 0.0, -0.08), (0, 0, 0.06)], [0.105, 0.10], k=0.05, tag="neck"); p.skull_ = h
    on_head(p, h, "skin", [("extra", both(below(0.128), lambda P, N: P[:, 1] - 0.02)), ("dark", either(*[both(lambda P, N, o=o: 0.0055 - np.abs(P[:, 1] + 0.005 - o + 0.12 * (P[:, 2] - 0.13)), band(0.085 + 0.004, 0.185), lambda P, N: np.abs(P[:, 0]) - 0.12) for o in (0.0, -0.028, -0.056)])), ("blush", either(disc(0.03, 0.188, 0.009, 1, 0.007, True)))], tris=1500); face(p, 0.078, 0.245, 0.05, 0.052, 0.068, 0.105)
    # top hat, monocle on a chain
    R = rx(-6) @ ry(-5); bit(p, xf(lathe([(0.0, 0.27), (0.19, 0.27), (0.206, 0.262), (0.186, 0.05), (0.19, 0.0), (0, 0.0)], 34), (0, -0.01, 0.375), R), "hat"); bit(p, xf(lathe([(0.188, 0.012), (0.199, 0.012), (0.198, 0.062), (0.188, 0.064)], 34), (0, -0.01, 0.375), R), "hat2")
    P, T, N = lathe([(0.15, -0.012), (0.27, -0.006), (0.30, 0.008), (0.27, 0.012), (0.15, 0.010)], 38); P = P + np.stack([0 * P[:, 0], 0 * P[:, 0], 0.35 * P[:, 0] ** 2], 1); bit(p, xf((P, T, normals(P, T)), (0, -0.01, 0.372), R), "hat")
    a_ = np.linspace(0, 2 * np.pi, 25); q = V(0.082, 0.222, 0.245); bit(p, tube([q + V(math.cos(t) * 0.068, -abs(math.cos(t)) * 0.012 * (1 + math.cos(t)), math.sin(t) * 0.068) for t in a_], 0.0095, 7, cap=False), "gold"); bit(p, tube(spline([(0.145, 0.195, 0.215), (0.185, 0.17, 0.12), (0.17, 0.17, 0.02), (0.13, 0.20, -0.06)], 5), 0.0045, 5), "gold"); return p.done()


def dave():
    """Dave Henderson: king of the barbecue. The shirt gave up two sizes ago; socks in sandals; the mug says it all."""
    p = Folk("N_Dave", dict(skin="f0bc94", blush="e88c70", nose="ec9478", hair="8a5230", beard="8a5230", top="f0823c", top2="fbe8c8", bottom="7c9c5c", bottom2="6a884c", accent="fbe8c8", hat="4c88b0", hat2="fbe8c8", shoe="7a5238", sole="4a3226", sock="f6f3ea", extra="d8483c", white="f6f3ea", dark="2c2428", metal="c8ccd4", extra2="6b4630"))
    p.frame(hip=0.47, neck=1.03, arm=(0.265, 0.905, 0.47), leg_x=0.105, chest=0.67, lean=0.0, head=1.17)
    jb = p.spring("belly", "Body", (0, 0.05, 0.60), (0, 0.32, 0.56), 70, 5, 12); b = trunk(p, (0.215, 0.18), (0.24, 0.205), (0.225, 0.17), belly=0.19, neck=0.09, sh=0.085)
    def w(P): t = sstep(0.62, 0.86, P[:, 2]); g = np.exp(-((P[:, 2] - 0.6) / 0.13) ** 2 - (P[:, 0] / 0.16) ** 2) * sstep(0.10, 0.28, P[:, 1]) * 0.95; return [("Body", (1 - t) * (1 - g)), ("Chest", t * (1 - g)), (jb, g)]
    hem = _lin(lambda P, N: 0.575 + 0.10 * np.clip(P[:, 1], 0, 1) * 0.6 - P[:, 2])
    p.vol(b, "top", w, [("skin", hem), ("bottom", lambda P, N: 0.495 - 0.16 * np.clip(P[:, 1], 0, 1) - P[:, 2]), ("dark", disc(0, 0.535, 0.012)), ("top2", either(*[both(lambda P, N, o=o: 0.007 - np.abs(P[:, 0] - o - 0.012 * np.sin(P[:, 2] * 60)), poly([(-0.09, 0.80), (0.09, 0.80), (0.09, 0.885), (-0.09, 0.885)])) for o in (-0.05, 0.0, 0.05)])), ("top2", poly([(-0.10, 0.735), (0.10, 0.735), (0.085, 0.77), (-0.085, 0.77)]))], tris=1700)
    arm(p, "top", (0.092, 0.082, 0.074), 0.40, cuff="top2", bare=(0.066, 0.066, 0.052), k=1.15)
    def sandal(p, x, out):
        b = Body(); b.ell((x, 0.045, 0.055), (0.052, 0.115, 0.042), k=0.03); b.chain([(x, -0.01, 0.06), (x, -0.004, p.ankle + 0.05)], [0.05, 0.048], k=0.03); b.box((x, 0, -0.08), (0.3, 0.4, 0.1), 0.004, k=0.01, cut=True); P, T, N = b.mesh(0.0085, 340); P2, _, N2 = turn((P, None, N), x, out); p.add((P2, T, N2), "sock", "FootR")
        p.add(turn(xf(rbox((0, 0, 0), (0.07, 0.142, 0.014), 0.013), (x, 0.045, 0.015)), x, out), "sole", "FootR")
        for y, hh in ((0.10, 0.075), (0.02, 0.105)): p.add(turn(tube(spline([(x - 0.066, y, 0.018), (x - 0.052, y, hh - 0.018), (x, y, hh + 0.012), (x + 0.052, y, hh - 0.018), (x + 0.066, y, 0.018)], 4), 0.019, 8, flat=0.5, up=(0, 1, 0)), x, out), "shoe", "FootR")
    leg(p, "bottom", (0.125, 0.12, 0.11), 0.52, [("bottom2", either(strip(0.17, 0.02), band(0.24, 0.26)))], flare=0.012, bare=(0.064, 0.058, 0.044), sock="sock", sock_to=0.30, shoe=sandal, out=12)
    # the mug, left hand
    x, y, z = -p.S[0] + 0.045, p.S[1], p.S[2] - p.L - 0.08; p.add(xf(lathe([(0, -0.048), (0.044, -0.048), (0.047, -0.042), (0.047, 0.05), (0.040, 0.05), (0.040, 0.03), (0, 0.03)], 20), (x + 0.012, y + 0.01, z), rx(-90)), "extra", "HandL", [("extra2", both(lambda P, N: 0.0405 - np.hypot(P[:, 0] - x - 0.012, P[:, 2] - z), ahead(y + 0.03))), ("white", both(ahead(y - 0.018), behind(y + 0.034), lambda P, N: P[:, 0] - x - 0.022))])
    h = skull(jaw=(0.182, 0.16, 0.115), jz=0.115, cheeks=0.05, neck=0.075); nose(h, "ball", 0.16, 0.95); ears(h, 1.1); head(p, h, 0.036, 0.125, 0.148); face(p, 0.076, 0.222, 0.054, 0.058, 0.075, 0.062)
    a = scalp(0.31, 0.5, 0.02, 0.10, 0.014, under=0.35); on_head(p, a, "hair", tris=500)
    c = Body(); c.fn(lambda P: np.linalg.norm((P - V(0, 0.022, 0.095)) / V(1.15, 1.10, 0.98), axis=-1) - 0.168, (-0.25, -0.2, -0.1), (0.25, 0.25, 0.3), 0); c.fn(lambda P: np.maximum(P[..., 2] - 0.118 - 0.5 * np.abs(P[..., 0]) ** 1.3 * 1.6, -9), (-0.4, -0.4, -0.2), (0.4, 0.4, 0.5), 0.02, cut=False) if False else None
    c.fn(lambda P: 0.122 + 0.9 * np.clip(np.abs(P[..., 0]) - 0.05, 0, 1) - P[..., 2], (-0.4, -0.4, -0.2), (0.4, 0.4, 0.5), 0.02, cut=True); c.box((0, -0.22, 0.1), (0.4, 0.21, 0.4), 0.01, 0.02, cut=True); c.ell((0, 0.205, 0.078), (0.074, 0.05, 0.026), k=0.014, cut=True)
    c.curve([(0, 0.205, 0.122), (0.055, 0.205, 0.118), (0.115, 0.17, 0.085)], [0.026, 0.026, 0.014], n=5, k=0.012); c.curve([(0, 0.205, 0.122), (-0.055, 0.205, 0.118), (-0.115, 0.17, 0.085)], [0.026, 0.026, 0.014], n=5, k=0.012); on_head(p, c, "beard", tris=1200, vox=0.008)
    # a bucket hat with a fish hook and a tiny flag of smoke-proof pride
    c = cap_shell(0.032, 0.315, -4, 0.0, 1.0); on_head(p, c, "hat", tris=600, regions=[("hat2", tilted(0.325, -4, 0.034))]); P, T, N = lathe([(0.20, 0.012), (0.225, 0.004), (0.30, -0.052), (0.297, -0.064), (0.222, -0.016), (0.20, -0.008)], 36); bit(p, xf((P, T, N), (0, -0.01, 0.335), rx(-4)), "hat")
    bit(p, sphere((0.10, 0.185, 0.36), (0.028, 0.010, 0.017), 7, 12, rz(-28)), "extra"); bit(p, leaf([(0.12, 0.175, 0.36), (0.14, 0.165, 0.366), (0.155, 0.155, 0.38)], 0.018, 0.005, up=(0, 1, 0), nu=6), "extra"); return p.done()


def tanaka():
    """Mrs. Tanaka: small, calm, sun visor, a jacket with koi swimming round it, secateurs always within reach."""
    p = Folk("N_Tanaka", dict(skin="f2cca4", blush="eea08c", nose="eeae90", hair="b8bcc8", top="34507c", top2="f6f0e4", bottom="4a5a6c", bottom2="3c4a5a", accent="f08048", extra="f6f0e4", extra2="78a868", shoe="d8574a", sole="8c342c", hat="9cc88c", hat2="7cb070", metal="c0c8d0", dark="2c2830", gold="e8b850", white="f6f0e4", glass="9cc88c"))
    p.frame(hip=0.41, neck=0.86, arm=(0.17, 0.765, 0.40), leg_x=0.075, chest=0.56, lean=0.015, head=1.12)
    b = trunk(p, (0.175, 0.15), (0.165, 0.14), (0.16, 0.13), neck=0.066, sh=0.062)
    koi = lambda pts, front: fishes(pts, 0.034, front)
    p.vol(b, "top", p.spine(), [("accent", koi([(0.085, 0.60, -1), (-0.09, 0.50, 1)], 1)), ("extra", koi([(0.08, 0.47, 1)], 1)), ("accent", koi([(0.06, 0.62, 1), (-0.05, 0.50, -1)], -1)), ("extra", koi([(-0.07, 0.68, 1)], -1)), ("top2", vee(0.62, 0.08, 0.85)), ("top2", both(lambda P, N: 0.013 - np.abs(P[:, 0] - (P[:, 2] - 0.62) * 0.348) , above(0.62), ahead(0)))], tris=1500)
    cloth(p, [(0, 0.46), (0, 0.29)], [0.172, 0.20], slot="top", name="coat", most=12, regions=[("extra", band(0.30, 0.318)), ("accent", koi([(-0.08, 0.38, -1)], 1)), ("extra", koi([(0.07, 0.385, 1)], -1))], tris=700)
    p.add(xf(lathe([(0.158, -0.028), (0.176, -0.026), (0.176, 0.026), (0.158, 0.028)], 30), (0, 0, 0.475), None, (1.0, 0.9, 1)), "accent", "Body"); q = V(0.13, 0.125, 0.45); p.add(tube([q + V(0, 0.01, 0.05), q + V(-0.006, 0.015, -0.03)], [0.011, 0.012], 7), "extra", "Body"); p.add(tube([q + V(0.02, 0.0, 0.045), q + V(0.0, 0.012, -0.03)], [0.011, 0.012], 7), "extra", "Body"); p.add(leaf([q + V(-0.004, 0.014, -0.02), q + V(-0.008, 0.018, -0.055), q + V(-0.004, 0.02, -0.09)], 0.016, 0.005, up=(0, 1, 0), nu=6), "metal", "Body")
    arm(p, "top", (0.058, 0.062, 0.066), 0.78, cuff="top2", bare=(0.045, 0.045, 0.046), skin="extra2", k=1.0); leg(p, "bottom", (0.09, 0.075, 0.07), 0.75, bare=(0.055, 0.052, 0.05), shoe=lambda p, x, out: shoe(p, x, out, L=0.23, w=0.066, h=0.08, high=0.07))
    h = skull(jaw=(0.165, 0.15, 0.105), jz=0.115, cheeks=0.05, neck=0.052); nose(h, "button", 0.155, 0.9); ears(h, 0.9); head(p, h, 0.038, 0.118, 0.125); face(p, 0.076, 0.208, 0.05, 0.05, 0.068, 0.046)
    a = scalp(0.335, 0.5, 0.03, 0.10, 0.018); a.curve([(-0.02, 0.17, 0.38), (0.07, 0.17, 0.375), (0.16, 0.12, 0.30), (0.195, 0.05, 0.22)], [0.04, 0.045, 0.035, 0.02], n=5, k=0.03); on_head(p, a, "hair", tris=900)
    jb = p.spring("bun", "Head", (0, -0.12, p.neck + 0.30), (0, -0.28, p.neck + 0.34), 90, 6, 12); c = Body(); c.ell((0, -0.225, 0.27), (0.075, 0.065, 0.07), k=0.02); on_head(p, c, "hair", tris=420, bone=jb); bit(p, tube([(-0.10, -0.23, 0.32), (0.10, -0.235, 0.225)], 0.0075, 6), "accent", jb)
    # the visor: a band and a big green peak
    bit(p, xf(lathe([(0.196, -0.020), (0.212, -0.020), (0.203, 0.024), (0.186, 0.024)], 34), (0, -0.01, 0.325), rx(-8)), "hat2"); P, T, N = sphere((0, 0, 0), (0.205, 0.165, 0.012), 9, 30); P = P + np.stack([0 * P[:, 0], 0 * P[:, 0], -1.3 * P[:, 0] ** 2], 1); bit(p, xf((P, T, normals(P, T)), (0, 0.205, 0.335), rx(-10)), "hat"); return p.done()


def ranger():
    """Ranger Rick: ninety percent chest, ten percent legs, a moustache with its own postcode."""
    p = Folk("N_Ranger", dict(skin="d89c70", blush="cc7c5c", nose="cc8060", hair="7a4a2a", beard="7a4a2a", top="c8b078", top2="a8905c", bottom="6c7a48", bottom2="5a663a", hat="a87c4c", hat2="5c4028", accent="5c8a4c", shoe="6a4630", sole="3a281e", sock="5c8a4c", gold="f2c23c", dark="2c2824", metal="8c949c", glass="8cc8d8", white="f6f0e4", extra="d8483c"))
    p.frame(hip=0.58, neck=1.16, arm=(0.285, 1.03, 0.52), leg_x=0.085, chest=0.80, lean=0.02, head=1.10, sh=-0.01)
    b = trunk(p, (0.155, 0.13), (0.16, 0.14), (0.26, 0.20), neck=0.088, sh=0.092); b.ell((0, 0.075, 0.95), (0.19, 0.16, 0.14), k=0.08)
    p.vol(b, "top", p.spine(), [("top2", both(strip(0, 0.007), above(0.6))), ("bottom", below(0.60)), ("top2", either(both(poly([(-0.20, 0.99), (-0.07, 0.99), (-0.07, 1.012), (-0.20, 1.012)])), poly([(0.07, 0.99), (0.20, 0.99), (0.20, 1.012), (0.07, 1.012)])))], tris=1600)
    for z in (0.70, 0.79, 0.88): button(p, b, 0, z, 0.013, "hat2")
    p.patch(b, "Chest", "top", -0.135, 0.95, 0.10, 0.085, 0.006); p.patch(b, "Chest", "gold", 0.135, 0.955, 0.055, 0.062, 0.010, shape="disc"); p.add(xf(lathe([(0.145, -0.022), (0.163, -0.020), (0.163, 0.020), (0.145, 0.022)], 30), (0, 0, 0.61), None, (1.0, 0.86, 1)), "hat2", "Body"); p.add(rbox((0, 0.138, 0.61), (0.03, 0.012, 0.026), 0.005), "gold", "Body")
    c = Body(); c.curve([(-0.02, 0.145, 1.08), (-0.10, 0.09, 1.135), (0, -0.09, 1.145), (0.10, 0.09, 1.135), (0.02, 0.145, 1.08)], [0.02, 0.026, 0.032, 0.026, 0.02], k=0.01); c.chain([(0, 0.155, 1.075), (0.01, 0.20, 1.02)], [0.024, 0.03], k=0.02); p.vol(c, "extra", "Chest", tris=420)
    # binoculars
    j = p.spring("bino", "Chest", (0, 0.14, 1.06), (0, 0.27, 0.86), 60, 4, 20)
    for k in (1, -1): p.add(xf(lathe([(0, -0.045), (0.024, -0.045), (0.026, 0.0), (0.036, 0.01), (0.037, 0.05), (0.030, 0.05), (0.030, 0.043), (0, 0.043)], 16), (k * 0.036, 0.262, 0.855), rx(-168)), "dark", j, [("glass", ball((k * 0.036, 0.255, 0.815), 0.032))]); p.add(tube(spline([(k * 0.036, 0.255, 0.89), (k * 0.09, 0.21, 1.0), (k * 0.10, 0.09, 1.11), (k * 0.05, -0.06, 1.15)], 5), 0.0065, 6), "hat2", "Chest")
    p.add(rbox((0, 0.262, 0.86), (0.02, 0.012, 0.014), 0.004), "dark", j)
    arm(p, "top", (0.09, 0.078, 0.068), 0.44, cuff="top2", bare=(0.064, 0.07, 0.05), k=1.16)
    leg(p, "bottom", (0.092, 0.098, 0.095), 0.46, [("bottom2", band(0.34, 0.365))], bare=(0.046, 0.044, 0.038), sock="sock", sock_to=0.36, shoe=lambda p, x, out: shoe(p, x, out, L=0.28, w=0.076, h=0.10, high=0.03, tris=520), out=16)
    h = skull(jaw=(0.178, 0.16, 0.125), jz=0.095, chin=0.052, chinw=0.085, neck=0.078); nose(h, "drop", 0.165, 1.0); ears(h, 1.0); head(p, h, 0.03, 0.125, 0.145); face(p, 0.074, 0.222, 0.05, 0.05, 0.055, 0.052); on_head(p, scalp(0.31, 0.5, 0.025, 0.12, 0.012, under=0.36), "hair", tris=500)
    c = Body()
    for k in (1, -1): c.curve([(k * 0.004, 0.215, 0.118), (k * 0.05, 0.235, 0.112), (k * 0.12, 0.215, 0.082), (k * 0.185, 0.18, 0.095), (k * 0.215, 0.165, 0.13)], [0.034, 0.042, 0.036, 0.022, 0.006], n=5, k=0.012)
    on_head(p, c, "beard", tris=700, vox=0.007)
    # the campaign hat: a flat brim and four dents
    P, T, N = lathe([(0.15, -0.006), (0.30, -0.012), (0.345, -0.004), (0.345, 0.006), (0.30, 0.004), (0.15, 0.012)], 44); P = P + np.stack([0 * P[:, 0], 0 * P[:, 0], 0.25 * P[:, 0] ** 2 - 0.10 * np.clip(P[:, 1], 0, 1) ** 2], 1); bit(p, xf((P, T, normals(P, T)), (0, -0.01, 0.335), rx(-5)), "hat")
    c = Body(); c.chain([(0, -0.012, 0.33), (0, -0.02, 0.47)], [0.205, 0.135], k=0.03); c.box((0, 0, 0.03), (0.6, 0.6, 0.30), 0.01, 0.01, cut=True)
    for a_ in (45, 135, 225, 315): s, q = math.sin(math.radians(a_)), math.cos(math.radians(a_)); c.ell((s * 0.155, q * 0.155 - 0.02, 0.555), (0.075, 0.075, 0.075), k=0.06, cut=True)
    on_head(p, c, "hat", tris=900, regions=[("hat2", band(0.335, 0.375))]); bit(p, sphere((0, 0.194, 0.372), (0.022, 0.012, 0.022), 7, 12), "gold"); return p.done()


def police():
    """Officer Dunkin: the cap is bigger than the budget, powdered sugar all over the uniform."""
    p = Folk("N_Police", dict(skin="8a5a3c", blush="a0604c", nose="94604a", hair="2a2028", beard="2a2028", top="4c70b0", top2="36548c", bottom="2c3a5c", bottom2="222e4a", hat="2c3a5c", hat2="f2c23c", accent="f2c23c", shoe="24222c", sole="3c3a46", gold="f2c23c", dark="24222c", white="fbf6f0", metal="b8c0c8", extra="f08cb0", extra2="d89c5c"))
    p.frame(hip=0.47, neck=1.05, arm=(0.25, 0.92, 0.47), leg_x=0.10, chest=0.68, lean=0.0, head=1.15)
    b = trunk(p, (0.205, 0.175), (0.225, 0.19), (0.215, 0.165), belly=0.155, neck=0.085, sh=0.082)
    p.vol(b, "top", p.spine(), [("top2", both(strip(0, 0.007), above(0.6))), ("bottom", below(0.50)), ("dark", poly([(-0.018, 1.0), (0.018, 1.0), (0.03, 0.72), (0, 0.69), (-0.03, 0.72)])), ("white", spots([(0.07, 0.80), (0.10, 0.76), (0.05, 0.745), (-0.06, 0.70), (0.09, 0.70), (-0.08, 0.78)], [0.012, 0.009, 0.008, 0.01, 0.007, 0.007]))], tris=1500)
    p.patch(b, "Chest", "gold", -0.115, 0.88, 0.062, 0.07, 0.010, shape="disc"); p.patch(b, "Chest", "top2", 0.115, 0.875, 0.085, 0.07, 0.007); p.add(xf(lathe([(0.196, -0.026), (0.214, -0.024), (0.214, 0.024), (0.196, 0.026)], 30), (0, 0, 0.515), None, (1.0, 0.87, 1)), "dark", "Body"); p.add(rbox((0, 0.19, 0.515), (0.034, 0.012, 0.028), 0.005), "gold", "Body")
    p.add(rbox((0.205, 0.03, 0.47), (0.022, 0.034, 0.055), 0.008), "dark", "Body"); p.add(tube([(0.205, 0.045, 0.52), (0.205, 0.045, 0.60)], 0.006, 6), "dark", "Body")
    for k in (1, -1): p.add(rbox((k * 0.20, -0.0, 1.005), (0.048, 0.035, 0.008), 0.006, R=ry(k * 22)), "gold", "Chest")
    arm(p, "top", (0.086, 0.076, 0.066), 0.44, cuff="top2", bare=(0.06, 0.06, 0.05), k=1.1); leg(p, "bottom", (0.12, 0.092, 0.082), 0.98, [("bottom2", poly([(0.06, 0.1), (0.075, 0.1), (0.075, 0.5), (0.06, 0.5)], 0, 1))], shoe=foot_wear(L=0.26, h=0.085, w=0.068))
    h = skull(jaw=(0.18, 0.155, 0.115), jz=0.112, cheeks=0.055, neck=0.07); nose(h, "wide", 0.16, 0.95); ears(h, 1.0); head(p, h, 0.034, 0.12, 0.125); face(p, 0.075, 0.215, 0.052, 0.056, 0.062, 0.05); on_head(p, scalp(0.31, 0.5, 0.025, 0.12, 0.012, under=0.35), "hair", tris=450)
    c = Body(); c.curve([(-0.085, 0.185, 0.095), (0, 0.215, 0.122), (0.085, 0.185, 0.095)], [0.018, 0.028, 0.018], n=6, k=0.01); on_head(p, c, "beard", tris=300, vox=0.007)
    R_ = rx(-6); bit(p, xf(lathe([(0.205, -0.03), (0.220, -0.03), (0.224, 0.035), (0.21, 0.04)], 34), (0, -0.01, 0.34), R_), "hat", regions=[("hat2", tilted(0.338, -6, 0.02))]); bit(p, xf(lathe([(0, 0.088), (0.14, 0.09), (0.245, 0.080), (0.278, 0.055), (0.262, 0.024), (0.214, 0.0), (0, 0.0)], 34), (0, -0.01, 0.375), R_), "hat")
    P, T, N = sphere((0, 0, 0), (0.15, 0.095, 0.012), 9, 26); P = P + np.stack([0 * P[:, 0], 0 * P[:, 0], -0.9 * P[:, 0] ** 2], 1); bit(p, xf((P, T, normals(P, T)), (0.0, 0.225, 0.318), rx(-20)), "dark"); bit(p, xf(sphere((0, 0, 0), (0.034, 0.012, 0.036), 8, 12), (0.0, 0.232, 0.405), rx(8)), "gold")
    # breakfast, in the left hand
    x, y, z = -p.S[0] + 0.035, p.S[1] + 0.045, p.S[2] - p.L - 0.09; a_ = np.linspace(0, 2 * np.pi, 19); t = tube([(x, y + math.cos(q) * 0.042, z + math.sin(q) * 0.042) for q in a_], 0.026, 10, cap=False, up=(1, 0, 0)); p.add(t, "extra2", "HandL", [("extra", lambda P, N: P[:, 0] - x - 0.004)]); return p.done()


def butler():
    """Jenkins: six feet of disapproval, a face like a closed door, gloves whiter than your future."""
    p = Folk("N_Butler", dict(skin="ecd0b4", blush="e0ac94", nose="e4b096", hair="4a4854", top="2a2a34", top2="f6f3ea", bottom="4a4a58", bottom2="3c3c4a", accent="b8a04c", shoe="1e1e28", sole="3a3a46", white="fbf9f2", dark="1e1e28", gold="e8c050", extra="fbf9f2", metal="c8d0d8", extra2="7c2c3c"))
    p.frame(hip=0.76, neck=1.36, arm=(0.185, 1.225, 0.58), leg_x=0.075, chest=0.97, lean=-0.025, head=1.10)
    b = trunk(p, (0.14, 0.115), (0.13, 0.11), (0.165, 0.125), neck=0.066, sh=0.064, collar=0.02)
    p.vol(b, "top", p.spine(), [("white", vee(0.90, 0.075, 1.34)), ("extra2", both(vee(0.90, 0.075, 1.34), below(1.10))), ("white", above(1.335)), ("bottom", below(0.80))], tris=1400)
    for k in (1, -1): p.patch(b, "Chest", "dark", k * 0.078, 1.155, 0.04, 0.24, 0.007, rot=k * -11)
    for z in (0.96, 1.02, 1.08): button(p, b, 0, z, 0.0095, "gold")
    p.add(sphere((0, 0.075, 1.325), (0.013, 0.013, 0.013), 7, 9), "dark", "Chest")
    for k in (1, -1): p.add(sphere((k * 0.034, 0.075, 1.326), (0.030, 0.012, 0.021), 8, 12, ry(k * -12)), "dark", "Chest")
    # tails
    for k in (1, -1): j = p.spring("tail%s" % ("R" if k > 0 else "L"), "Body", (k * 0.06, -0.09, 0.84), (k * 0.07, -0.12, 0.46), 40, 4, 34); p.add(leaf([(k * 0.045, -0.095, 0.90), (k * 0.062, -0.125, 0.68), (k * 0.07, -0.13, 0.42)], 0.066, 0.012, up=(0, -1, 0), fold=-0.15, prof=[0.9, 1.0, 0.95, 0.8, 0.45], nu=11), "top", lambda P, j=j: [("Body", sstep(0.70, 0.86, P[:, 2])), (j, 1 - sstep(0.70, 0.86, P[:, 2]))])
    arm(p, "top", (0.06, 0.054, 0.05), 0.94, cuff="white", hand_slot="white", k=1.05); leg(p, "bottom", (0.078, 0.062, 0.058), 0.99, [("bottom2", poly([(-0.01, 0.0), (0.01, 0.0), (0.01, 0.9), (-0.01, 0.9)], 0, 1))], shoe=foot_wear(L=0.27, w=0.052, h=0.065, high=-0.02, sole_h=0.018))
    # a very long face
    h = Body(); h.ell(CR + V(0, 0, 0.01), CRR * V(0.90, 0.98, 1.0), k=0.05, tag="skull"); h.ell((0, 0.03, 0.07), (0.128, 0.142, 0.15), k=0.09, tag="jaw"); h.ell((0, 0.135, -0.03), (0.055, 0.04, 0.045), k=0.05, tag="jaw"); h.chain([(0, -0.012, -0.10), (0, -0.005, 0.05)], [0.06, 0.054], k=0.045, tag="neck"); nose(h, "long", 0.158, 1.35); ears(h, 1.15, -0.015); head(p, h, 0.0, regions=[("blush", disc(0.078, 0.150, 0.045, 1, 0.018, True), ["skin"])]); face(p, 0.07, 0.218, 0.05, 0.05, 0.028, 0.035)
    a = scalp(0.36, 0.7, 0.0, 0.10, 0.010); on_head(p, a, "hair", tris=900, regions=[("skin", both(strip(0.055, 0.0055), above(0.3)))]); return p.done()


def baroness():
    """Baroness Castellane: arrives a second after her collar. Nobody has seen her in daylight; nobody has asked."""
    p = Folk("N_Baroness", dict(skin="ece4e8", blush="dca8bc", nose="e4bcc8", hair="2e2438", hair2="f2f0f6", top="5c3484", top2="3c2060", bottom="5c3484", bottom2="482870", accent="d83c5c", gold="e8c050", extra="f4f0f8", white="f4f0f8", glass="d83c5c", dark="241a2e", lips="b82848", shoe="3c2060", sole="241a2e", metal="c8c4d4"))
    p.frame(hip=0.68, neck=1.28, arm=(0.17, 1.145, 0.54), leg_x=0.07, chest=0.92, lean=-0.02, head=1.08)
    b = trunk(p, (0.165, 0.13), (0.115, 0.10), (0.155, 0.12), bust=0.07, neck=0.06, sh=0.06)
    p.vol(b, "top", p.spine(), [("top2", poly([(-0.045, 1.2), (0.045, 1.2), (0.03, 0.74), (0.0, 0.69), (-0.03, 0.74)])), ("gold", either(*[both(poly([(-0.045, 1.2), (0.045, 1.2), (0.03, 0.74), (0.0, 0.69), (-0.03, 0.74)]), lambda P, N, o=o: 0.004 - np.abs(np.abs(P[:, 0]) * 0.9 - (P[:, 2] - o) )) for o in (0.76, 0.83, 0.90, 0.97, 1.04)]))], tris=1500)
    cloth(p, [(0, 0.80), (0, 0.66), (-0.01, 0.34), (-0.02, 0.03)], [0.12, 0.20, 0.285, 0.335], slot="bottom", regions=[("top2", poly([(-0.02, 0.8), (0.02, 0.8), (0.13, 0.0), (-0.13, 0.0)])), ("gold", band(0.045, 0.07))], stiff=45, wave=0.014, folds=11, tris=1700)
    # the ruff: a pleated wheel standing up behind her head
    n = 72; a_ = np.linspace(0, 2 * np.pi, n, endpoint=False); Pp = []
    for r, dz in ((0.055, 0.0), (0.12, 0.010), (0.20, 0.016), (0.255, 0.018)): w_ = np.sin(a_ * 18) * dz; Pp.append(np.stack([np.sin(a_) * r, np.cos(a_) * r * 0.92, w_ + 0.42 * np.clip(-np.cos(a_), -0.25, 1) * (r - 0.055)], 1))
    top_ = np.vstack(Pp); T0 = grid_tris(4, n, True); Nn = normals(top_, T0); Nn = Nn * np.sign(Nn[:, 2].mean()); T0 = _out(top_, T0, Nn); R_ = rx(-4); m = (np.vstack([top_ + Nn * 0.004, top_ - Nn * 0.004]), np.vstack([T0, T0[:, ::-1] + len(top_)]).astype(np.int32), np.vstack([Nn, -Nn])); p.add(xf(m, (0, p.lean - 0.005, 1.262), R_), "extra", "Chest"); p.add(sphere((0, 0.085, 1.225), (0.022, 0.012, 0.027), 8, 12), "glass", "Chest")
    arm(p, "top", (0.075, 0.05, 0.043), 0.99, puff=0.03, hand_slot="skin", k=0.98); leg(p, "skin", to=0, bare=(0.05, 0.046, 0.04), shoe=foot_wear(L=0.22, w=0.05, h=0.06, high=-0.03))
    h = skull(jaw=(0.142, 0.143, 0.118), jz=0.105, chin=0.045, chinw=0.032, neck=0.05); nose(h, "hook", 0.16, 0.85); ears(h, 0.85); head(p, h, 0.03, 0.108, 0.118, regions=[("dark", disc(0.0, 0.0, 0.0001))] if False else ()); face(p, 0.073, 0.215, 0.054, 0.056, 0.055, 0.036)
    a = scalp(0.36, 0.55, 0.02, 0.09, 0.016); a.chain([(0, 0.135, 0.385), (0, 0.183, 0.325)], [0.075, 0.006], k=0.05); on_head(p, a, "hair", tris=900)
    j = p.spring("hair", "Head", (0, p.lean, p.neck + 0.44), (0, p.lean - 0.06, p.neck + 0.80), 90, 6, 9); c = Body(); c.chain([(0, -0.02, 0.40), (0, -0.045, 0.56), (0, -0.075, 0.70)], [0.165, 0.150, 0.115], k=0.03); c.ell((0.075, -0.08, 0.74), (0.085, 0.085, 0.07), k=0.05); c.ell((-0.075, -0.08, 0.74), (0.085, 0.085, 0.07), k=0.05); c.box((0, -0.05, 0.90), (0.03, 0.3, 0.14), 0.02, 0.05, cut=True)
    def streak(P, N): d = np.abs(P[:, 0] - 0.05 - 0.035 * np.sin((P[:, 2] - 0.36) * 14)); return np.where(P[:, 1] > -0.09, 0.02 - d, -9.0)
    on_head(p, c, "hair", tris=1300, vox=0.0095, bone=lambda P: [("Head", 1 - sstep(0.36, 0.5, P[:, 2])), (j, sstep(0.36, 0.5, P[:, 2]))], regions=[("hair2", streak)])
    for i in range(-2, 3): t = i * 0.30; q = V(math.sin(t) * 0.19, -0.02 + math.cos(t) * 0.19, 0.395 + math.cos(t) * 0.03); bit(p, cone(q, q + V(0, 0.016, 0.095 - abs(i) * 0.022), 0.017, 8), "gold"); bit(p, sphere(q + V(0, 0.014, 0.008), 0.0115, 7, 9), "glass")
    bit(p, tube(spline([(math.sin(t) * 0.186, -0.02 + math.cos(t) * 0.186, 0.392 + math.cos(t) * 0.03) for t in np.linspace(-1.3, 1.3, 9)], 3), 0.0095, 7), "gold")
    for k in (1, -1): bit(p, cone((k * 0.212, 0.0, 0.135), (k * 0.215, 0.0, 0.055), 0.017, 8), "glass")
    return p.done()


def moss():
    """Keeper Moss: has stood still in the rainforest house for so long that things started growing on him. A frog moved in."""
    p = Folk("N_Moss", dict(skin="c89468", blush="bc7454", nose="c07c5c", hair="6c8c44", hair2="8cb050", beard="6c8c44", top="a8a068", top2="8a8250", bottom="6c6848", bottom2="58543a", hat="8a7c4c", hat2="5c5434", accent="6cbc4c", extra="58c868", extra2="e8f4b0", shoe="5c4838", sole="7c684c", dark="2a2820", gold="e8b848", metal="9ca4a8", white="f4f0e0", glass="60a8c8"))
    p.frame(hip=0.50, neck=1.04, arm=(0.225, 0.915, 0.50), leg_x=0.10, chest=0.70, lean=0.045, head=1.16)
    b = trunk(p, (0.19, 0.155), (0.19, 0.155), (0.19, 0.145), belly=0.10, neck=0.08, hump=0.05, sh=0.075)
    leafy = lambda s, n, lo, hi: dots(s, n, 0.03, lo, hi)
    p.vol(b, "top", p.spine(), [("top2", both(strip(0, 0.007), above(0.6))), ("bottom", below(0.545)), ("hair", leafy(5, 7, (-0.22, -0.2, 0.80), (0.22, 0.05, 1.0)))], tris=1500)
    p.patch(b, "Chest", "top", 0.10, 0.80, 0.10, 0.09, 0.007); p.patch(b, "Chest", "top2", 0.10, 0.842, 0.102, 0.02, 0.011); p.patch(b, "Chest", "white", -0.10, 0.83, 0.075, 0.034, 0.008); p.add(xf(lathe([(0.176, -0.022), (0.196, -0.02), (0.196, 0.02), (0.176, 0.022)], 30), (0, 0, 0.555), None, (1.0, 0.84, 1)), "hat2", "Body")
    # a sprout grows out of the pocket; keys on the belt
    j = p.spring("sprout", "Chest", (0.10, 0.17, 0.84), (0.11, 0.20, 0.96), 50, 4, 30); p.add(tube([(0.10, 0.165, 0.82), (0.105, 0.18, 0.90), (0.11, 0.195, 0.935)], 0.006, 6), "accent", j)
    for k in (1, -1): p.add(leaf([(0.11, 0.195, 0.93), (0.11 + k * 0.03, 0.205, 0.955), (0.11 + k * 0.065, 0.21, 0.95)], 0.018, 0.005, up=(0, 1, 0), nu=7), "accent", j)
    f = p.spring("keys", "Body", (-0.15, 0.115, 0.54), (-0.15, 0.13, 0.43), 40, 3, 40); p.add(tube([(-0.15 + math.cos(t) * 0.026, 0.13, 0.515 + math.sin(t) * 0.026) for t in np.linspace(0, 2 * np.pi, 17)], 0.0045, 5, cap=False), "metal", f)
    for i in range(3): q = V(-0.165 + i * 0.015, 0.132 + i * 0.004, 0.49); p.add(rbox(q + V((i - 1) * 0.012, 0, -0.035), (0.006, 0.003, 0.032), 0.002, R=ry((i - 1) * -18)), "gold" if i == 1 else "metal", f)
    arm(p, "top", (0.08, 0.07, 0.064), 0.62, cuff="top2", regions=[("hair", dots(9, 4, 0.03, (0.18, -0.08, 0.72), (0.30, 0.08, 0.98)))], bare=(0.056, 0.054, 0.048), k=1.12); leg(p, "bottom", (0.115, 0.092, 0.084), 0.80, [("bottom2", disc(0.10, 0.31, 0.04))], bare=(0.065, 0.062, 0.058), shoe=lambda p, x, out: shoe(p, x, out, L=0.27, w=0.076, h=0.10, high=0.09, tris=520))
    h = skull(jaw=(0.168, 0.152, 0.115), jz=0.112, cheeks=0.03, brow=0.028); nose(h, "drop", 0.165, 1.1); ears(h, 1.15); head(p, h, 0.036, 0.12, 0.142); face(p, 0.075, 0.218, 0.05, 0.052, 0.072, 0.05); on_head(p, scalp(0.31, 0.5, 0.02, 0.05, 0.026, under=0.36), "hair", tris=700)
    c = Body(); c.ell((0, 0.075, 0.03), (0.175, 0.13, 0.12), k=0.03); c.ell((0, 0.205, 0.072), (0.07, 0.06, 0.026), k=0.014, cut=True); c.box((0, -0.25, 0.1), (0.4, 0.2, 0.5), 0.01, 0.02, cut=True); g = np.random.RandomState(4)
    for i in range(16): t = -1.35 + 2.7 * (i % 8) / 7 + g.rand() * 0.1; zz = 0.05 - 0.09 * (i // 8) - g.rand() * 0.05; c.ell((math.sin(t) * 0.155, 0.055 + math.cos(t) * 0.125, zz), 0.042 + g.rand() * 0.012, k=0.012)
    c.curve([(0, 0.205, 0.120), (0.06, 0.20, 0.112), (0.12, 0.165, 0.08)], [0.030, 0.030, 0.018], n=5, k=0.012); c.curve([(0, 0.205, 0.120), (-0.06, 0.20, 0.112), (-0.12, 0.165, 0.08)], [0.030, 0.030, 0.018], n=5, k=0.012)
    jb = p.spring("beard", "Head", (0, p.lean + 0.10, p.neck + 0.05), (0, p.lean + 0.17, p.neck - 0.15), 80, 6, 12); on_head(p, c, "beard", tris=1700, vox=0.0085, bone=lambda P: [("Head", sstep(-0.08, 0.05, P[:, 2])), (jb, 1 - sstep(-0.08, 0.05, P[:, 2]))], regions=[("hair2", dots(8, 9, 0.028, (-0.16, 0.10, -0.10), (0.16, 0.24, 0.08)))])
    for x, z in ((0.09, -0.02), (-0.07, -0.065)):
        q = V(x, 0.225 - abs(x) * 0.5, z)
        for i in range(5): t = i * 2 * np.pi / 5; bit(p, sphere(q + V(math.cos(t) * 0.0165, 0.003, math.sin(t) * 0.0165), (0.0115, 0.006, 0.0115), 6, 8), "white", jb)
        bit(p, sphere(q + V(0, 0.007, 0), 0.0085, 6, 8), "gold", jb)
    # a floppy hat, and the frog on it
    c = cap_shell(0.034, 0.315, -4, 0.0, 1.0); on_head(p, c, "hat", tris=700, regions=[("hat2", tilted(0.325, -4, 0.036)), ("hair", dots(3, 5, 0.035, (-0.2, -0.2, 0.40), (0.2, 0.1, 0.48)))]); P, T, N = lathe([(0.20, 0.012), (0.23, 0.006), (0.325, -0.036), (0.324, -0.05), (0.225, -0.012), (0.20, -0.006)], 40); a_ = np.arctan2(P[:, 0], P[:, 1]); P = P + np.stack([0 * a_, 0 * a_, 0.016 * np.sin(a_ * 3 + 0.8) * (np.hypot(P[:, 0], P[:, 1]) / 0.325) ** 3], 1); bit(p, xf((P, T, normals(P, T)), (0, -0.01, 0.335), rx(-4)), "hat")
    j = p.spring("frog", "Head", (0.03, p.lean, p.neck + 0.54), (0.03, p.lean + 0.05, p.neck + 0.66), 150, 7, 14); c = Body(); c.ell((0.03, 0.0, 0.495), (0.062, 0.070, 0.048), k=0.02); c.ell((0.03, 0.045, 0.52), (0.052, 0.045, 0.036), k=0.02); c.ell((0.058, 0.055, 0.553), 0.021, k=0.01); c.ell((0.002, 0.055, 0.553), 0.021, k=0.01)
    for k in (1, -1): c.ell((0.03 + k * 0.058, -0.015, 0.478), (0.026, 0.042, 0.028), k=0.012); c.chain([(0.03 + k * 0.045, 0.045, 0.485), (0.03 + k * 0.055, 0.075, 0.462)], [0.014, 0.013], k=0.01)
    on_head(p, c, "extra", tris=700, vox=0.0065, bone=j, regions=[("extra2", both(below(0.508), ahead(0.03)))])
    for k in (1, -1): bit(p, sphere((0.03 + k * 0.028, 0.069, 0.557), 0.0125, 7, 10), "white", j); bit(p, sphere((0.03 + k * 0.028, 0.078, 0.557), 0.0068, 6, 8), "dark", j)
    return p.done()


def director():
    """Director Marlow, Sea Life Bay: hair like a breaking wave, a dolphin on the lapel, a smile for every camera."""
    p = Folk("N_Director", dict(skin="b87c54", blush="c06c54", nose="bc7456", hair="2c7ca4", hair2="d8f4fa", top="24466c", top2="f4f0e6", bottom="f0e8d4", bottom2="d8ceb4", accent="30b8c4", gold="f2c23c", shoe="24466c", sole="f4f0e6", white="fbf8f0", dark="1e2c3e", metal="c8d0d8", glass="70e0f0", extra="8cb4d4", extra2="24466c", lips="b84c58"))
    p.frame(hip=0.64, neck=1.22, arm=(0.19, 1.085, 0.53), leg_x=0.082, chest=0.86, lean=0.0, head=1.12)
    b = trunk(p, (0.165, 0.13), (0.13, 0.11), (0.17, 0.125), bust=0.075, neck=0.064, sh=0.066)
    p.vol(b, "top", p.spine(), [("white", vee(0.88, 0.075, 1.20)), ("accent", both(vee(0.88, 0.075, 1.20), stripes(0.0, 0.04, 0.018))), ("skin", vee(1.10, 0.05, 1.22)), ("top2", both(strip(0, 0.004), below(0.885)))], tris=1500)
    cloth(p, [(0, 0.74), (0, 0.60)], [0.148, 0.172], slot="top", name="coat", most=8, tris=500, regions=[("top2", strip(0, 0.004)), ("gold", band(0.605, 0.618))])
    for k in (1, -1): p.patch(b, "Chest", "top2", k * 0.085, 1.05, 0.045, 0.18, 0.007, rot=k * -15)
    for z in (0.80, 0.73): button(p, b, 0.04, z, 0.013, "gold"); button(p, b, -0.04, z, 0.013, "gold")
    # the dolphin on her lapel
    q = V(-0.095, 0.150, 1.09); p.add(tube(spline([q + V(-0.035, 0, -0.012), q + V(0.0, 0.004, 0.014), q + V(0.036, 0, -0.008)], 5), [0.004, 0.012, 0.004], 7), "metal", "Chest"); p.add(cone(q + V(0.0, 0.003, 0.018), q + V(-0.012, 0.003, 0.036), 0.008, 6), "metal", "Chest")
    arm(p, "top", (0.064, 0.057, 0.052), 0.95, cuff="white", regions=[("gold", band(0.615, 0.625)), ("gold", band(0.64, 0.65))]); leg(p, "bottom", (0.09, 0.07, 0.074), 0.98, [("bottom2", poly([(-0.006, 0.0), (0.006, 0.0), (0.006, 0.8), (-0.006, 0.8)], 0, 1))], shoe=foot_wear(L=0.25, w=0.054, h=0.07, high=-0.02))
    h = skull(jaw=(0.150, 0.147, 0.115), jz=0.108, chin=0.032, chinw=0.05, neck=0.052); nose(h, "button", 0.158, 1.0); ears(h, 0.85); head(p, h, 0.032, 0.11, 0.122); face(p, 0.075, 0.214, 0.056, 0.06, 0.062, 0.062)
    # the wave
    a = scalp(0.335, 0.5, 0.0, 0.05, 0.020); a.curve([(-0.17, 0.06, 0.30), (-0.13, 0.12, 0.43), (0.0, 0.13, 0.50), (0.13, 0.12, 0.49), (0.215, 0.11, 0.41), (0.20, 0.13, 0.33), (0.155, 0.16, 0.335)], [0.06, 0.085, 0.092, 0.075, 0.052, 0.032, 0.012], n=6, k=0.035); a.ell((0, -0.10, 0.20), (0.19, 0.11, 0.16), k=0.05); a.curve([(-0.15, -0.05, 0.14), (-0.13, -0.10, 0.03), (0, -0.15, 0.0), (0.13, -0.10, 0.03), (0.15, -0.05, 0.14)], [0.05, 0.055, 0.06, 0.055, 0.05], k=0.04)
    on_head(p, a, "hair", tris=1700); c = Body(); g = np.random.RandomState(2)   # foam along the crest
    for i, q in enumerate(spline([(-0.10, 0.17, 0.545), (0.02, 0.18, 0.592), (0.14, 0.17, 0.565), (0.235, 0.155, 0.475), (0.245, 0.165, 0.375), (0.19, 0.19, 0.315), (0.145, 0.19, 0.345)], 3)): c.ell(q + (g.rand(3) - 0.5) * 0.016, 0.014 + 0.018 * min(i / 9, 1) + 0.006 * g.rand(), k=0.012)
    on_head(p, c, "hair2", tris=900, vox=0.007)
    for k in (1, -1): bit(p, sphere((k * 0.215, 0.012, 0.135), 0.016, 8, 10), "white")
    return p.done()
