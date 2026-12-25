"""Shopkeepers and the staff at the dentist's (docs: n_kit.py). One function = one model N_<name>."""
from n_kit import *
from n_kit import _lin, _out


def marina():
    """Reef & Ripple: hair like a coral head with a clownfish living in it, rubber apron, one crab clip."""
    p = Folk("N_Marina", dict(skin="7c4c34", blush="94544a", nose="86523c", hair="ff7c6c", hair2="ffa890", top="2cc0c4", top2="f6f0e4", bottom="34547c", bottom2="28446a", accent="ffd04c", extra="ff8c2c", extra2="fffaf0", shoe="ffd04c", sole="d8a428", dark="2a2230", white="fffaf0", gold="ffd04c", metal="c8d0d8", glass="8ce0ec"))
    p.frame(hip=0.55, neck=1.06, arm=(0.20, 0.945, 0.48), leg_x=0.095, chest=0.74, lean=0.01, head=1.14)
    b = trunk(p, (0.20, 0.155), (0.155, 0.13), (0.17, 0.13), bust=0.082, seat=0.08, neck=0.07, sh=0.066)
    p.vol(b, "top", p.spine(), [("bottom", below(0.60)), ("top2", stripes(0.66, 0.07, 0.03), ["top"]), ("skin", vee(0.96, 0.07, 1.05))], tris=1400)
    q = Body(); q.fn(lambda P: b.dist(P) - 0.013, (-0.3, -0.1, 0.40), (0.3, 0.4, 0.95), 0); q.fn(lambda P: 0.03 - P[..., 1], (-0.5, -0.5, 0.2), (0.5, 0.03, 1.2), 0.004, cut=True); q.box((0, 0, 0.18), (0.5, 0.5, 0.26), 0.01, 0.006, cut=True); q.box((0, 0, 1.15), (0.5, 0.5, 0.25), 0.01, 0.006, cut=True); q.fn(lambda P: np.maximum(0.105 - np.abs(P[..., 0]), 0.74 - P[..., 2]), (-0.5, -0.5, 0.74), (0.5, 0.5, 1.2), 0.006, cut=True)
    p.vol(q, "accent", p.spine(), [("bottom", fishes([(0.0, 0.79, 1)], 0.05))], tris=800); p.patch(q, "Body", "accent", 0, 0.58, 0.19, 0.09, 0.007)
    for k in (1, -1): p.add(tube(spline([(k * 0.09, 0.15, 0.89), (k * 0.085, 0.085, 1.0), (k * 0.055, -0.02, 1.06), (0, -0.07, 1.06)], 5), 0.009, 7), "bottom", "Chest")
    arm(p, "top", (0.066, 0.06, 0.054), 0.45, cuff="top2", bare=(0.047, 0.045, 0.043), skin="skin", hand_slot="accent", k=1.08); leg(p, "bottom", (0.105, 0.08, 0.072), 0.82, bare=(0.062, 0.06, 0.056), shoe=lambda p, x, out: shoe(p, x, out, L=0.25, w=0.07, h=0.09, high=0.09))
    h = skull(jaw=(0.158, 0.148, 0.108), jz=0.112, cheeks=0.04, neck=0.055); nose(h, "wide", 0.16, 0.85); ears(h, 0.85); head(p, h, 0.034, 0.112, 0.125); face(p, 0.076, 0.214, 0.058, 0.064, 0.066, 0.058)
    a = scalp(0.335, 0.5, 0.01, 0.08, 0.02); g = np.random.RandomState(11)
    for i in range(34):   # knobs of coral
        t = g.rand() * 2 * np.pi; u = 0.05 + 0.95 * (i / 34) ** 0.7; d = V(math.sin(t) * math.sin(u * 1.75), math.cos(t) * math.sin(u * 1.75), math.cos(u * 1.75))
        if d[1] > 0.45 and d[2] < 0.55: continue
        o = CR + d * (CRR + 0.02); a.chain([o - d * 0.03, o + d * (0.05 + 0.055 * g.rand())], [0.036, 0.03 + 0.012 * g.rand()], k=0.016)
    on_head(p, a, "hair", tris=2300, vox=0.009, regions=[("hair2", lambda P, N: np.linalg.norm((P - CR) / (CRR + 0.02), axis=1) - 1.30)])
    f = p.spring("clown", "Head", (0.10, p.lean + 0.10, p.neck + 0.44), (0.17, p.lean + 0.14, p.neck + 0.52), 50, 3, 40); c = Body(); q0 = V(0.115, 0.13, 0.425); c.ell(q0, (0.052, 0.026, 0.036), k=0.01, R=ry(-22)); on_head(p, c, "extra", tris=340, vox=0.006, bone=f, regions=[("extra2", both(lambda P, N: 0.008 - np.abs(P[:, 0] - q0[0] - 0.012))), ("extra2", lambda P, N: 0.006 - np.abs(P[:, 0] - q0[0] + 0.026))])
    bit(p, leaf([q0 + V(-0.045, 0, -0.016), q0 + V(-0.075, 0, -0.03), q0 + V(-0.10, 0, -0.045)], 0.03, 0.006, up=(0, 1, 0), nu=6), "extra", f); bit(p, leaf([q0 + V(0.01, 0, 0.03), q0 + V(-0.005, 0, 0.055), q0 + V(-0.03, 0, 0.06)], 0.016, 0.005, up=(0, 1, 0), nu=6), "extra", f); bit(p, sphere(q0 + V(0.032, 0.020, 0.018), 0.011, 7, 10), "white", f); bit(p, sphere(q0 + V(0.034, 0.028, 0.019), 0.006, 6, 8), "dark", f); return p.done()


def sparky():
    """Sparky himself: never switches the mains off first. The hair stays up, one eyebrow is gone, the boiler suit smokes."""
    p = Folk("N_Sparky", dict(skin="f0c49c", blush="4a4248", nose="ec9474", hair="3a3440", hair2="ffd040", top="f28a2c", top2="ffd040", bottom="f28a2c", bottom2="d8721c", accent="2c3038", extra="58606c", extra2="e84c3c", shoe="2c3038", sole="ffd040", dark="2c3038", metal="b8c2cc", white="f6f0e4", glass="8ce4ff", gold="ffd040", glow="8ce4ff"))
    p.frame(hip=0.50, neck=1.04, arm=(0.195, 0.925, 0.50), leg_x=0.09, chest=0.70, lean=0.03, head=1.17)
    b = trunk(p, (0.18, 0.15), (0.175, 0.145), (0.18, 0.14), belly=0.08, neck=0.084, sh=0.07, collar=0.01)
    bolt = poly([(-0.105, 0.90), (-0.07, 0.90), (-0.085, 0.862), (-0.058, 0.862), (-0.108, 0.795), (-0.092, 0.845), (-0.118, 0.845)])
    p.vol(b, "top", p.spine(), [("metal", both(strip(0, 0.007), above(0.55))), ("top2", bolt), ("bottom2", either(disc(0.11, 0.66, 0.026), disc(0.09, 0.635, 0.018)))], tris=1400)
    p.add(xf(lathe([(0.168, -0.028), (0.190, -0.026), (0.190, 0.026), (0.168, 0.028)], 30), (0, 0, 0.575), None, (1.0, 0.86, 1)), "accent", "Body")
    for x, c_, l in ((0.13, "extra2", 0.10), (0.165, "metal", 0.12)): p.add(tube([(x, 0.115 - (x - 0.13) * 1.2, 0.60), (x + 0.004, 0.122 - (x - 0.13) * 1.2, 0.60 - l)], [0.012, 0.010], 8), c_, "Body")
    j = p.spring("cable", "Body", (-0.15, 0.11, 0.57), (-0.16, 0.13, 0.42), 40, 3, 40); p.add(tube([(-0.155 + math.cos(t) * 0.042, 0.125 + 0.006 * math.sin(t * 0.5), 0.50 + math.sin(t) * 0.055) for t in np.linspace(0, 6 * np.pi, 44)], 0.0085, 6), "extra2", j)
    arm(p, "top", (0.07, 0.066, 0.058), 0.86, cuff="bottom2", hand_slot="accent", skin="accent", bare=(0.05, 0.048, 0.05), k=1.15); leg(p, "bottom", (0.105, 0.088, 0.08), 0.95, [("bottom2", disc(0.095, 0.30, 0.034))], shoe=foot_wear(L=0.26, w=0.07, h=0.10, high=0.02))
    h = skull(jaw=(0.158, 0.148, 0.115), jz=0.108, chin=0.03, chinw=0.05); nose(h, "ball", 0.162, 0.9); ears(h, 1.2, 0.006); head(p, h, 0.03, 0.115, 0.115, regions=[("extra", either(disc(-0.13, 0.27, 0.026, 1, 0.034), disc(-0.10, 0.305, 0.03, 1, 0.02), disc(0.055, 0.045, 0.018)), ["skin"])]); face(p, 0.076, 0.215, 0.054, 0.058, 0.066, 0.058, k=(1.18, 0.92))
    a = scalp(0.335, 0.5, 0.02, 0.10, 0.012); g = np.random.RandomState(5)
    for i, (t, u) in enumerate([(0, 0.0), (0.4, 0.35), (1.3, 0.4), (2.3, 0.35), (3.3, 0.4), (4.4, 0.35), (5.5, 0.4), (0.9, 0.75), (1.7, 0.85), (2.6, 0.8), (3.6, 0.85), (4.6, 0.8), (5.4, 0.78), (1.5, 1.2), (4.75, 1.2), (2.4, 1.25), (3.9, 1.25)]):
        d = V(math.sin(t) * math.sin(u), math.cos(t) * math.sin(u), math.cos(u)); o = CR + d * CRR; e = o + (d + V(0, 0, 0.5)) * 0.15; m = (o + e) / 2 + V(g.rand() - 0.5, g.rand() - 0.5, 0) * 0.06; a.chain([o - d * 0.03, m, e], [0.052, 0.033, 0.004], k=0.02)
    on_head(p, a, "hair", tris=2000, regions=[("hair2", lambda P, N: np.linalg.norm(P - CR - V(0, 0, 0.03), axis=1) - 0.318)])
    # goggles on the forehead
    bit(p, xf(lathe([(0.190, -0.014), (0.206, -0.014), (0.200, 0.014), (0.184, 0.014)], 32), (0, -0.006, 0.325), rx(-12)), "accent")
    for k in (1, -1): q = V(k * 0.058, 0.196, 0.352); R = rz(-k * 14) @ rx(-90 + 22); bit(p, xf(lathe([(0.036, -0.02), (0.05, -0.018), (0.053, 0.016), (0.047, 0.024), (0.038, 0.024), (0.038, 0.012)], 18), q, R), "extra2"); bit(p, xf(sphere((0, 0, 0.013), (0.039, 0.039, 0.010), 7, 16), q, R), "glass", glow=0.3)
    return p.done()


def volta():
    """At Sparky's till: more headphones than head, braces, keyboard on the shirt, thumbs that never rest."""
    p = Folk("N_Volta", dict(skin="d8a078", blush="cc7c68", nose="cc8868", hair="6c48d8", hair2="48e0d0", top="2a2c3c", top2="48e0d0", bottom="ff5c8c", bottom2="d8406c", accent="48e0d0", extra="ff5c8c", extra2="ffd040", shoe="f4f0ff", sole="48e0d0", dark="22222e", metal="c0c8d8", white="f4f0ff", glow="48f0e0", sock="ffd040", gold="ffd040", glass="8cf4ff"))
    p.frame(hip=0.50, neck=0.96, arm=(0.17, 0.86, 0.45), leg_x=0.085, chest=0.67, lean=0.05, head=1.18)
    b = trunk(p, (0.16, 0.13), (0.15, 0.125), (0.155, 0.12), neck=0.068, hump=0.03, sh=0.062)
    keys = lambda x, z: poly([(x - 0.015, z - 0.013), (x + 0.015, z - 0.013), (x + 0.015, z + 0.013), (x - 0.015, z + 0.013)]); f = either(*[keys(-0.075 + i * 0.038 + (j % 2) * 0.012, 0.80 - j * 0.034) for i in range(4) for j in range(3)]); f.fine = 0.008
    p.vol(b, "top", p.spine(), [("bottom", below(0.545)), ("top2", f), ("top2", band(0.55, 0.575))], tris=1300)
    arm(p, "top", (0.062, 0.062, 0.056), 0.60, puff=0.012, cuff="top2", bare=(0.042, 0.041, 0.038)); leg(p, "bottom", (0.092, 0.07, 0.062), 0.62, [("bottom2", either(both(band(0.25, 0.262)), disc(0.10, 0.36, 0.03)))], bare=(0.05, 0.047, 0.04), sock="sock", sock_to=0.40, shoe=foot_wear(L=0.27, w=0.076, h=0.10, sole_h=0.045, high=0.02))
    for w in (0.62, 0.78): z = p.S[2] - p.L * w
    h = skull(jaw=(0.152, 0.146, 0.106), jz=0.115, cheeks=0.04, neck=0.05); nose(h, "button", 0.158, 0.95); ears(h, 0.8); head(p, h, 0.032, 0.11, 0.126); face(p, 0.077, 0.214, 0.06, 0.066, 0.066, 0.055)
    a = scalp(0.322, 0.4, 0.02, 0.12, 0.022); tufts(a, [([(-0.12, 0.11, 0.38), (-0.09, 0.18, 0.33), (-0.05, 0.205, 0.295)], [0.055, 0.045, 0.012]), ([(-0.04, 0.13, 0.39), (0.0, 0.19, 0.34), (0.03, 0.212, 0.30)], [0.055, 0.045, 0.012]), ([(0.05, 0.12, 0.39), (0.09, 0.18, 0.34), (0.115, 0.185, 0.29)], [0.055, 0.045, 0.012])]); on_head(p, a, "hair", tris=1200)
    H = HeadSpace(p)
    for k in (1, -1):   # two buns, tips dipped in turquoise
        o = V(k * 0.135, -0.05, 0.43); j = p.spring("bun%s" % ("R" if k > 0 else "L"), "Head", H.place((o[None], None, np.ones((1, 3))))[0][0], H.place(((o + V(k * 0.06, -0.02, 0.10))[None], None, np.ones((1, 3))))[0][0], 90, 6, 20); c = Body(); c.ell(o + V(k * 0.02, -0.01, 0.035), (0.07, 0.07, 0.066), k=0.01); tufts(c, [([o + V(k * 0.03, 0, 0.08), o + V(k * 0.07, -0.01, 0.13), o + V(k * 0.12, 0.0, 0.135)], [0.03, 0.018, 0.004])]); on_head(p, c, "hair", tris=520, bone=j, regions=[("hair2", lambda P, N, o=o: P[:, 2] - o[2] - 0.088)])
    # the headphones, glowing
    bit(p, tube(spline([(-0.232, -0.01, 0.21), (-0.225, -0.01, 0.35), (-0.13, -0.01, 0.462), (0, -0.01, 0.492), (0.13, -0.01, 0.462), (0.225, -0.01, 0.35), (0.232, -0.01, 0.21)], 5), 0.021, 8, flat=0.6, up=(0, 1, 0)), "dark")
    for k in (1, -1): q = V(k * 0.225, -0.005, 0.195); R = ry(k * 90); bit(p, xf(lathe([(0, -0.03), (0.062, -0.03), (0.072, -0.012), (0.072, 0.014), (0.056, 0.032), (0, 0.034)], 20), q, R), "extra"); bit(p, xf(lathe([(0.044, 0.024), (0.058, 0.026), (0.058, 0.036), (0.044, 0.038)], 20), q, R), "glow", glow=0.9)
    return p.done()


def crystal():
    """Glass Act: everything about her is cut, polished and has an edge. The hair is one facet."""
    p = Folk("N_Crystal", dict(skin="f2dcc8", blush="eab0a8", nose="eebcac", hair="bfe4f0", hair2="8cc8e0", top="2c4c8c", top2="e8f4fa", bottom="2c4c8c", bottom2="223c70", accent="8ce8f4", glass="a8ecf8", metal="d8e4ec", shoe="a8ecf8", sole="6cb8d0", white="f4fafc", dark="1c2438", gold="d8e4ec", extra="8ce8f4", lips="d85c78", extra2="6cb8d0"))
    p.frame(hip=0.68, neck=1.24, arm=(0.165, 1.115, 0.53), leg_x=0.065, chest=0.90, lean=-0.015, head=1.08)
    b = trunk(p, (0.15, 0.12), (0.11, 0.095), (0.15, 0.115), bust=0.068, neck=0.058, sh=0.054)
    p.vol(b, "top", p.spine(), [("skin", vee(1.06, 0.10, 1.22)), ("accent", without(vee(1.035, 0.115, 1.22), vee(1.06, 0.10, 1.22)))], tris=1200)
    # a skirt like a cut stone: eight flat sides
    n = 8; a_ = np.linspace(0, 2 * np.pi, n, endpoint=False) + np.pi / 8; rows = [(0.112, 0.84), (0.20, 0.72), (0.265, 0.40), (0.215, 0.34)]; Pq, Tq, Nq = [], [], []
    def quad(a, b, c, d, out):
        m = np.cross(b - a, d - a); m /= np.linalg.norm(m); k = len(Pq); ps = [a, b, c, d] if m @ out > 0 else [a, d, c, b]; m = m if m @ out > 0 else -m; Pq.extend(ps); Nq.extend([m] * 4); Tq.extend([(k, k + 1, k + 2), (k, k + 2, k + 3)])
    for (r0, z0), (r1, z1) in zip(rows[:-1], rows[1:]):
        for i in range(n): q = lambda r, z, t: V(math.sin(t) * r, math.cos(t) * r * 0.86, z); t0, t1 = a_[i], a_[(i + 1) % n]; o = V(math.sin((t0 + a_[i] + np.pi / 4) / 2), math.cos((t0 + a_[i] + np.pi / 4) / 2), -0.6 if r1 < r0 else 0.1); quad(q(r0, z0, t0), q(r0, z0, t1), q(r1, z1, t1), q(r1, z1, t0), o)
    c = len(Pq); r, z = rows[-1]; Pq += [V(math.sin(t) * r, math.cos(t) * r * 0.86, z) for t in a_] + [V(0, 0, z)]; Nq += [V(0, 0, -1)] * (n + 1); Tq += [(c + i, c + (i + 1) % n, c + n) for i in range(n)]
    j = p.spring("skirt", "Body", (0, 0, 0.80), (0, 0, 0.36), 90, 7, 10); P, T, N = np.array(Pq), np.array(Tq, dtype=np.int32), np.array(Nq); p.add((P, _out(P, T, N), N), "bottom", with_legs(p, lambda P: [("Body", sstep(0.50, 0.80, P[:, 2])), (j, 1 - sstep(0.50, 0.80, P[:, 2]))], 0.80), [("accent", band(0.40, 0.43))])
    arm(p, "top", (0.052, 0.046, 0.042), 0.99, hand_slot="skin", k=0.94); leg(p, "skin", to=0, bare=(0.054, 0.046, 0.036), shoe=foot_wear(L=0.23, w=0.046, h=0.06, high=-0.035, sole_h=0.018))
    # a stone on a chain, as big as the invoice
    def gem(c, r, h_): m = lathe([(0, -h_), (r, 0.0), (r * 0.62, h_ * 0.5), (0, h_ * 0.5)], 6); P, T, N = m; a = P[T]; f = np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]); f /= np.linalg.norm(f, axis=1, keepdims=True); P2 = a.reshape(-1, 3); N2 = np.repeat(f, 3, 0); T2 = np.arange(len(P2)).reshape(-1, 3); o = (N2 * P2).sum() < 0; return (P2 + V(*c), T2[:, ::-1].astype(np.int32) if o else T2.astype(np.int32), -N2 if o else N2)
    p.add(gem((0, 0.135, 1.045), 0.03, 0.045), "glass", "Chest", glow=0.25); p.add(tube(spline([(-0.05, 0.0, 1.235), (-0.05, 0.085, 1.15), (0, 0.128, 1.07), (0.05, 0.085, 1.15), (0.05, 0.0, 1.235)], 6), 0.0045, 5), "metal", "Chest")
    h = skull(jaw=(0.138, 0.142, 0.115), jz=0.106, chin=0.04, chinw=0.032, neck=0.048); nose(h, "point", 0.16, 0.95); ears(h, 0.75); head(p, h, 0.03, 0.104, 0.12); face(p, 0.075, 0.214, 0.056, 0.057, 0.056, 0.036)
    # a wedge of hair
    q = Body(); q.fn(lambda P: np.maximum.reduce([np.abs(P[..., 0]) * 0.93 + (P[..., 2] - 0.30) * 0.36 - 0.222, P[..., 1] - 0.20, -P[..., 1] - 0.235 + (0.30 - P[..., 2]) * 0.15, P[..., 2] - 0.455, 0.055 + 0.32 * (0.21 - P[..., 1]) - P[..., 2] + 0.02, (np.abs(P[..., 0]) + np.abs(P[..., 1])) * 0.707 - 0.255, (P[..., 1] + P[..., 2] - 0.545) * 0.707, (-P[..., 1] + P[..., 2] - 0.60) * 0.707]), (-0.32, -0.3, -0.02), (0.32, 0.24, 0.5), 0)
    q.fn(lambda P: np.maximum.reduce([P[..., 2] - 0.325 - 0.25 * P[..., 0], 0.055 - P[..., 1], np.abs(P[..., 0]) - 0.165]), (-0.2, 0.05, -0.2), (0.2, 0.4, 0.4), 0.004, cut=True); q.ell(CR + V(0, 0.01, -0.05), CRR * 0.94, k=0.004, cut=True)
    on_head(p, q, "hair", tris=1500, vox=0.007, smooth=0, ao=False, regions=[("hair2", lambda P, N: P[:, 0] * 0.6 + P[:, 2] - 0.41 - 0.1 * P[:, 1])])
    for k in (1, -1): bit(p, gem((k * 0.2, 0.0, 0.092), 0.017, 0.03), "glass", glow=0.25)
    glasses(p, r=0.07, x=0.078, z=0.212, y=0.212, wire=0.006, slot="metal", square=True, rh=0.05); return p.done()


def bruno():
    """The glass worker: hands like shovels with a plaster on every finger ("I've cut myself zero times. Today."), mask up on his forehead."""
    p = Folk("N_Bruno", dict(skin="d89a70", blush="c87858", nose="cc8060", hair="b8683c", beard="b8683c", top="e8e0d0", top2="c8bca8", bottom="4c5868", bottom2="3c4654", accent="8c5c38", extra="f2dcb0", extra2="6c442a", hat="38485c", hat2="ffd040", shoe="5c4030", sole="2c2420", dark="24222a", glass="58e0a0", metal="a8b4c0", gold="ffd040", white="f6f0e4"))
    p.frame(hip=0.52, neck=1.18, arm=(0.32, 1.03, 0.56), leg_x=0.105, chest=0.78, lean=0.045, head=0.98, elbow=0.47)
    b = trunk(p, (0.20, 0.165), (0.235, 0.19), (0.30, 0.215), belly=0.10, neck=0.10, sh=0.115, hump=0.06)
    p.vol(b, "top", p.spine(), [("bottom", below(0.56)), ("skin", vee(1.04, 0.07, 1.17)), ("top2", either(disc(0.17, 1.0, 0.03), disc(0.20, 0.965, 0.018)))], tris=1500)
    q = Body(); q.fn(lambda P: b.dist(P) - 0.016, (-0.4, -0.1, 0.30), (0.4, 0.5, 1.06), 0); q.fn(lambda P: 0.03 - P[..., 1], (-0.6, -0.6, 0.1), (0.6, 0.03, 1.3), 0.005, cut=True); q.box((0, 0, 0.10), (0.6, 0.6, 0.275), 0.01, 0.006, cut=True); q.box((0, 0, 1.31), (0.6, 0.6, 0.30), 0.01, 0.006, cut=True); q.fn(lambda P: np.maximum(0.15 - np.abs(P[..., 0]), 0.80 - P[..., 2]), (-0.6, -0.6, 0.8), (0.6, 0.6, 1.3), 0.008, cut=True)
    p.vol(q, "accent", p.spine(), [("extra2", either(both(strip(0.0, 0.004), below(0.66)), disc(-0.09, 0.90, 0.02), disc(-0.06, 0.875, 0.012)))], tris=900); p.patch(q, p.spine(), "accent", 0.0, 0.70, 0.24, 0.12, 0.008); p.patch(q, p.spine(), "extra2", 0.0, 0.755, 0.245, 0.016, 0.012); p.add(tube([(0.06, 0.262, 0.70), (0.062, 0.272, 0.81)], [0.011, 0.011], 7), "hat2", "Body")
    for k in (1, -1): p.add(tube(spline([(k * 0.13, 0.205, 1.0), (k * 0.125, 0.10, 1.13), (k * 0.09, -0.03, 1.175), (0, -0.13, 1.12)], 5), 0.012, 7), "extra2", "Chest")
    arm(p, "top", (0.115, 0.10, 0.085), 0.44, cuff="top2", bare=(0.08, 0.085, 0.062), k=1.42)
    # plasters
    i0 = len(p.sh); x, y, z = p.S[0], p.S[1], p.S[2] - p.L; k = 1.42
    for i, l in ((-1, 0.066), (0, 0.075), (1, 0.068)): c = y + i * 0.034 * k; q_ = z - (0.093 + l * (0.42 + 0.12 * i)) * k; p.add(xf(lathe([(0.0225 * k * 0.86, -0.012), (0.0225 * k * 0.93, -0.010), (0.0225 * k * 0.93, 0.010), (0.0225 * k * 0.86, 0.012)], 12), (x - 0.007 * k * 0.7, c, q_), ry(6)), "extra", "GripR")
    p.mirror(i0); leg(p, "bottom", (0.12, 0.095, 0.085), 0.95, [("bottom2", disc(0.11, 0.33, 0.045))], shoe=foot_wear(L=0.29, w=0.082, h=0.11, high=0.03, toe="metal"), out=12)
    h = skull(jaw=(0.19, 0.165, 0.13), jz=0.10, chin=0.05, chinw=0.095, neck=0.095, brow=0.022); nose(h, "wide", 0.165, 1.0); ears(h, 1.0); head(p, h, 0.032, 0.125, 0.14); face(p, 0.074, 0.222, 0.046, 0.05, 0.062, 0.055)
    on_head(p, scalp(0.32, 0.5, 0.02, 0.10, 0.012, under=0.40), "hair", tris=600); c = Body(); c.ell((0, 0.03, 0.055), (0.20, 0.18, 0.115), k=0.03); c.fn(lambda P: 0.112 + 1.0 * np.clip(np.abs(P[..., 0]) - 0.05, 0, 1) - P[..., 2], (-0.4, -0.4, -0.2), (0.4, 0.4, 0.5), 0.02, cut=True); c.box((0, -0.22, 0.1), (0.4, 0.23, 0.4), 0.01, 0.02, cut=True); c.ell((0, 0.21, 0.064), (0.07, 0.055, 0.028), k=0.012, cut=True)
    on_head(p, c, "beard", tris=900)
    # the mask, folded up
    j = p.spring("mask", "Head", (0, p.lean + 0.02, p.neck + 0.37), (0, p.lean + 0.20, p.neck + 0.55), 120, 6, 10);
    u = rx(66) @ V(0, 1, 0); q1 = CR + V(0, -0.02, 0.02)
    c = Body(); c.fn(lambda P: np.maximum.reduce([np.abs(np.linalg.norm(P - q1, axis=-1) - 0.262) - 0.009, 0.13 - (P - q1) @ u, np.abs((P - q1)[..., 0]) - 0.185]) - 0.004, (-0.3, -0.2, 0.2), (0.3, 0.4, 0.6), 0); on_head(p, c, "hat", tris=900, vox=0.008, bone=j)
    bit(p, xf(rbox((0, 0, 0), (0.095, 0.045, 0.012), 0.006), q1 + u * 0.272, rx(66 - 90)), "glass", j); bit(p, xf(lathe([(0.205, -0.014), (0.216, -0.014), (0.212, 0.014), (0.201, 0.014)], 32), (0, -0.008, 0.31), rx(-6)), "dark"); return p.done()


def juno():
    """Scales & Tails: half her wardrobe is alive. A gecko for a hat, a snake for a scarf, moss-green knitwear."""
    p = Folk("N_Juno", dict(skin="eec09a", blush="e08c78", nose="e49a80", hair="3c7c4c", hair2="58a060", top="7ca04c", top2="5c8038", bottom="a86c44", bottom2="8c5636", accent="f2b83c", extra="f2c83c", extra2="e86c2c", shoe="4c5c3c", sole="2e3a28", dark="22281e", white="f6f4e4", gold="f2c23c", hat="58c0c8", hat2="f0e8b0", metal="c0c8c4", glass="d8f0b0"))
    p.frame(hip=0.54, neck=1.03, arm=(0.195, 0.915, 0.48), leg_x=0.09, chest=0.73, lean=0.03, head=1.17)
    b = trunk(p, (0.19, 0.15), (0.165, 0.135), (0.17, 0.13), bust=0.075, seat=0.05, neck=0.075, sh=0.068)
    p.vol(b, "top", p.spine(), [("bottom", below(0.555)), ("top2", either(band(0.57, 0.60), stripes(0.70, 0.10, 0.028)), ["top"]), ("accent", either(*[disc(-0.12 + i * 0.06, 0.75, 0.0125) for i in range(5)]), ["top"])], tris=1500)
    arm(p, "top", (0.07, 0.068, 0.058), 0.98, puff=0.02, cuff="top2", regions=[("top2", stripes(0.70, 0.10, 0.028))]); leg(p, "bottom", (0.105, 0.085, 0.076), 0.78, [("bottom2", disc(0.10, 0.32, 0.035))], bare=(0.062, 0.06, 0.056), shoe=lambda p, x, out: shoe(p, x, out, L=0.25, w=0.07, h=0.095, high=0.09))
    # the scarf looks at you
    j = p.spring("snake", "Chest", (0.07, 0.15, 0.98), (0.10, 0.22, 0.78), 45, 3, 32); pts = spline([(-0.09, 0.115, 0.985), (-0.12, 0.0, 1.03), (0, -0.115, 1.055), (0.125, 0.0, 1.03), (0.07, 0.13, 0.975), (-0.02, 0.17, 0.955), (-0.085, 0.165, 0.90), (-0.075, 0.19, 0.80), (-0.10, 0.20, 0.71)], 6); c = Body(); c.chain([tuple(q) for q in pts], list(np.interp(np.linspace(0, 1, len(pts)), [0, 0.15, 0.7, 0.9, 1], [0.012, 0.03, 0.036, 0.028, 0.024])), k=0.012); c.ell((-0.10, 0.215, 0.69), (0.036, 0.042, 0.027), k=0.02)
    def ring(P, N): d, i = np.min(np.linalg.norm(P[:, None] - pts[None], axis=2), axis=1), np.argmin(np.linalg.norm(P[:, None] - pts[None], axis=2), axis=1); return np.where(i % 8 < 3, 0.01, -0.01)
    p.vol(c, "extra", lambda P: [("Chest", sstep(0.80, 0.94, P[:, 2])), (j, 1 - sstep(0.80, 0.94, P[:, 2]))], [("extra2", ring)], tris=1300, vox=0.008)
    for k in (1, -1): p.add(sphere((-0.10 + k * 0.024, 0.238, 0.703), 0.0105, 7, 9), "dark", j); 
    p.add(tube([(-0.10, 0.25, 0.682), (-0.10, 0.275, 0.672), (-0.108, 0.292, 0.668)], [0.004, 0.004, 0.0015], 5), "extra2", j); p.add(tube([(-0.10, 0.275, 0.672), (-0.092, 0.292, 0.668)], [0.004, 0.0015], 5), "extra2", j)
    h = skull(jaw=(0.158, 0.148, 0.108), jz=0.112, cheeks=0.045, neck=0.055); nose(h, "button", 0.158, 1.05); ears(h, 0.9); head(p, h, 0.036, 0.112, 0.124, regions=[("nose", spots([(0.075, 0.150), (0.095, 0.158), (0.112, 0.150), (-0.075, 0.150), (-0.095, 0.158), (-0.112, 0.150)], 0.005), ["skin", "blush"])]); face(p, 0.076, 0.212, 0.059, 0.065, 0.064, 0.056)
    a = scalp(0.335, 0.5, 0.0, 0.06, 0.02); g = np.random.RandomState(21)
    for i in range(44):
        t = g.rand() * 2 * np.pi; u = 0.25 + 1.75 * (i / 44) ** 0.8; d = V(math.sin(t) * math.sin(u), math.cos(t) * math.sin(u), math.cos(u))
        if d[1] > 0.30 and d[2] < 0.62: continue
        a.ell(CR + d * (CRR + 0.035), 0.05 + 0.022 * g.rand(), k=0.012)
    on_head(p, a, "hair", tris=2300, vox=0.009, regions=[("hair2", dots(6, 12, 0.05, (-0.26, -0.25, 0.10), (0.26, 0.2, 0.50)))]); glasses(p, r=0.068, x=0.079, z=0.212, y=0.21, wire=0.0085, slot="accent")
    # the gecko: flat out on top, tail over her ear
    jt = p.spring("gecko", "Head", (0.02, p.lean + 0.02, p.neck + 0.55), (0.04, p.lean + 0.17, p.neck + 0.58), 120, 6, 16); c = Body(); y0 = 0.485; c.curve([(0.0, -0.09, y0), (0.01, 0.0, y0 + 0.022), (0.02, 0.09, y0 + 0.006)], [0.028, 0.042, 0.032], n=6, k=0.01); c.ell((0.026, 0.145, y0 + 0.002), (0.044, 0.050, 0.030), k=0.02); c.curve([(0.0, -0.09, y0), (-0.02, -0.17, y0 - 0.05), (-0.09, -0.225, y0 - 0.12), (-0.17, -0.20, y0 - 0.20)], [0.026, 0.022, 0.014, 0.004], n=6, k=0.01)
    for s, y in ((1, 0.06), (-1, 0.05), (1, -0.06), (-1, -0.055)): e = V(0.012 + s * 0.095, y + 0.02, y0 - 0.035); c.chain([(0.012, y, y0 + 0.004), (0.012 + s * 0.06, y - 0.004, y0 + 0.004), e], [0.018, 0.013, 0.011], k=0.008); [c.ell(e + V(s * 0.012 * math.cos(q), 0.014 * math.sin(q) + 0.006, -0.004), 0.0085, k=0.004) for q in (-1.0, 0.0, 1.0)]
    on_head(p, c, "hat", tris=1200, vox=0.0065, bone=lambda P: [("Head", 1 - sstep(0.02, 0.10, P[:, 1])), (jt, sstep(0.02, 0.10, P[:, 1]))], regions=[("hat2", dots(9, 14, 0.013, (-0.03, -0.16, 0.46), (0.07, 0.13, 0.535)))])
    for k in (1, -1): bit(p, sphere((0.026 + k * 0.036, 0.158, y0 + 0.018), 0.0165, 8, 11), "white", jt); bit(p, sphere((0.026 + k * 0.042, 0.169, y0 + 0.021), 0.0095, 7, 9), "dark", jt)
    return p.done()


def desk():
    """The receptionist at the dentist's: phone voice, stacked hair, nails, a cardigan the colour of the walls."""
    p = Folk("N_Desk", dict(skin="e8b890", blush="e08478", nose="de9478", hair="8c3a44", hair2="a84c54", top="f6c0c8", top2="fff4f0", bottom="6a4c7c", bottom2="583e6a", accent="4cc4c8", shoe="4cc4c8", sole="3aa0a4", gold="f2c23c", white="fff8f2", dark="2c2230", lips="d83c5c", extra="d83c5c", metal="b8c0cc", glass="d8f4fa"))
    p.frame(hip=0.52, neck=1.03, arm=(0.195, 0.915, 0.47), leg_x=0.085, chest=0.71, lean=0.02, head=1.14)
    b = trunk(p, (0.205, 0.16), (0.165, 0.14), (0.175, 0.135), bust=0.09, seat=0.08, neck=0.07, sh=0.066)
    p.vol(b, "top", p.spine(), [("top2", vee(0.62, 0.095, 1.02)), ("skin", vee(0.93, 0.055, 1.02)), ("bottom", below(0.615))], tris=1400); necklace(p, b, 0.10, 0.05, 15, 0.0135, "accent")
    cloth(p, [(0, 0.605), (0, 0.56), (0, 0.27)], [0.192, 0.212, 0.172], name="skirt", most=8, tris=700, regions=[("bottom2", band(0.275, 0.295))])
    p.patch(b, "Chest", "white", -0.115, 0.83, 0.075, 0.036, 0.010); arm(p, "top", (0.063, 0.058, 0.052), 0.90, cuff="top2"); leg(p, "skin", to=0, bare=(0.052, 0.048, 0.04), shoe=foot_wear(L=0.23, w=0.052, h=0.06, high=-0.03))
    h = skull(jaw=(0.165, 0.15, 0.108), jz=0.112, cheeks=0.05, neck=0.056); nose(h, "point", 0.16, 0.8); ears(h, 0.8); head(p, h, 0.040, 0.115, 0.124); face(p, 0.076, 0.212, 0.058, 0.062, 0.062, 0.042)
    a = scalp(0.34, 0.5, 0.01, 0.06, 0.03); a.ell((0, -0.04, 0.44), (0.17, 0.16, 0.10), k=0.05); a.curve([(-0.02, 0.15, 0.40), (0.10, 0.16, 0.39), (0.19, 0.10, 0.30), (0.225, 0.04, 0.17), (0.235, 0.05, 0.07), (0.205, 0.075, 0.05)], [0.05, 0.06, 0.055, 0.045, 0.035, 0.015], n=5, k=0.02); a.curve([(0.02, 0.15, 0.40), (-0.10, 0.16, 0.39), (-0.19, 0.10, 0.30), (-0.225, 0.04, 0.17), (-0.235, 0.05, 0.07), (-0.205, 0.075, 0.05)], [0.05, 0.06, 0.055, 0.045, 0.035, 0.015], n=5, k=0.02); a.ell((0, -0.12, 0.13), (0.18, 0.09, 0.12), k=0.05)
    on_head(p, a, "hair", tris=1700); glasses(p, r=0.07, x=0.08, z=0.206, y=0.215, wire=0.008, slot="extra", rh=0.05)
    for k in (1, -1): bit(p, cone((k * 0.14, 0.198, 0.24), (k * 0.175, 0.185, 0.285), 0.010, 7), "extra")
    # the headset: always on another call
    bit(p, tube(spline([(0.205, 0.03, 0.17), (0.20, 0.13, 0.10), (0.11, 0.215, 0.045)], 6), 0.006, 6), "dark"); bit(p, sphere((0.105, 0.218, 0.043), (0.018, 0.013, 0.013), 7, 10), "dark"); return p.done()


def nurse():
    """The nurse: only the eyes show between cap and mask, and they say it won't hurt a bit."""
    p = Folk("N_Nurse", dict(skin="c08860", blush="b87058", nose="8cd4d8", hair="3a2a24", top="58c4b0", top2="fffaf4", bottom="58c4b0", bottom2="44a894", accent="ff8c7c", hat="58c4b0", hat2="fffaf4", shoe="fffaf4", sole="ff8c7c", extra="9ce0e4", extra2="7cccd0", white="fffaf4", dark="2c2a30", gold="f2c23c", metal="b8c4cc", glass="d8f4fa"))
    p.frame(hip=0.55, neck=1.06, arm=(0.20, 0.945, 0.49), leg_x=0.092, chest=0.74, lean=0.02, head=1.13)
    b = trunk(p, (0.185, 0.145), (0.165, 0.135), (0.175, 0.13), bust=0.06, neck=0.072, sh=0.066); teeth = lambda x, z, s: either(disc(x - s * 0.45, z + s * 0.2, s * 0.62), disc(x + s * 0.45, z + s * 0.2, s * 0.62), poly([(x - s, z + s * 0.2), (x + s, z + s * 0.2), (x + s * 0.75, z - s * 0.95), (x + s * 0.22, z - s * 0.15), (x - s * 0.22, z - s * 0.15), (x - s * 0.75, z - s * 0.95)]))
    f = either(teeth(-0.09, 0.90, 0.02), teeth(0.09, 0.84, 0.02), teeth(-0.05, 0.75, 0.02), teeth(0.10, 0.70, 0.02), teeth(0.02, 0.92, 0.02)); f.fine = 0.006; p.vol(b, "top", p.spine(), [("skin", vee(0.95, 0.07, 1.05)), ("bottom2", band(0.555, 0.565)), ("top2", f, ["top"])], tris=1500); cloth(p, [(0, 0.62), (0, 0.50)], [0.186, 0.196], slot="top", name="coat", most=8, tris=420)
    p.patch(b, "Chest", "top", 0.0, 0.64, 0.2, 0.075, 0.007); arm(p, "top", (0.07, 0.064, 0.056), 0.42, cuff="bottom2", bare=(0.047, 0.045, 0.043), hand_slot="extra"); leg(p, "bottom", (0.10, 0.082, 0.078), 0.95, shoe=foot_wear(L=0.24, h=0.08, high=-0.02))
    h = skull(jaw=(0.158, 0.148, 0.108), jz=0.112, cheeks=0.035, neck=0.055); h.ell((0, 0.19, 0.158), (0.03, 0.026, 0.026), k=0.03, tag="jaw"); ears(h, 0.9); head(p, h, 0.03, 0.125, 0.165); face(p, 0.076, 0.218, 0.060, 0.066, 0.075, 0.05)
    # the mask follows the face; its loops go round the ears
    c = Body(); c.fn(lambda P: np.abs(h.dist(P) - 0.006) - 0.006, (-0.2, 0.04, -0.02), (0.2, 0.30, 0.2), 0); c.fn(lambda P: 0.055 - P[..., 1], (-0.5, -0.5, -0.5), (0.5, 0.06, 0.6), 0.004, cut=True); c.box((0, 0, 0.372), (0.4, 0.4, 0.2), 0.01, 0.006, cut=True); c.box((0, 0, -0.185), (0.4, 0.4, 0.2), 0.01, 0.006, cut=True)
    on_head(p, c, "extra", tris=1100, vox=0.007, ao=False, regions=[("extra2", stripes(0.06, 0.038, 0.007))])
    for k in (1, -1): bit(p, tube(spline([(k * 0.166, 0.07, 0.15), (k * 0.205, 0.0, 0.20), (k * 0.212, -0.03, 0.18), (k * 0.20, 0.0, 0.12), (k * 0.155, 0.07, 0.05)], 4), 0.004, 5), "white")
    c = Body(); c.ell(CR + V(0, -0.03, 0.055), CRR * V(1.14, 1.16, 1.02), k=0.02); c.fn(lambda P: np.maximum((P[..., 2] - 0.315 - 0.35 * (P[..., 1] - 0.16)), -0.02 - P[..., 1]), (-0.4, -0.03, -0.1), (0.4, 0.4, 0.5), 0.02, cut=True); c.box((0, 0, -0.13), (0.5, 0.5, 0.3), 0.01, 0.03, cut=True); c.noise = lambda P: 0.0035 * np.sin(np.arctan2(P[..., 0], P[..., 1]) * 16) * np.clip((0.36 - P[..., 2]) / 0.1, 0, 1); on_head(p, c, "hat", tris=1300, regions=[("hat2", dots(12, 16, 0.02, (-0.25, -0.25, 0.2), (0.25, 0.2, 0.5)))])
    return p.done()
