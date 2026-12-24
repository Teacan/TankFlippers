"""Shore animals with ten legs: vampire crab, fiddler crab (and what the silly ones make of them)."""
from lizards import *

def limb(b, a, c, prof, thin=(0, 0, 1), ratio=1.0, k=0.006, tag="leg", bone="body", side=1):
    """One hard leg segment from a to c: `prof` = half widths along it, flattened to `ratio` along the direction `thin`. side -1 mirrors it."""
    a, c = V(*a), V(*c); d = c - a; L = np.linalg.norm(d); u = d / L; n = V(*thin); n = n - u * (n @ u); n /= np.linalg.norm(n); w = np.cross(u, n); S = V(side, 1, 1); pt = np.linspace(0, 1, len(prof))
    def fn(P):
        q = P * S - a; al = q @ u; t = np.clip(al / L, 0, 1); r = np.interp(t, pt, prof); rn = r * ratio; x, y = q @ n, q @ w; e = np.clip(al, 0, L) - al
        k0 = np.maximum(np.hypot(x / rn, y / r), 1e-6); g = np.hypot(x / (rn * rn), y / (r * r)) / k0; dd = (k0 - 1) / np.maximum(g, 1e-6); return np.where(np.abs(e) > 0, np.hypot(np.maximum(dd + r * 0.35, 0), e) - r * 0.35, dd)
    m = max(prof) * 1.1; A = np.stack([a * S, c * S]); b.fn(fn, A.min(0) - m, A.max(0) + m, k, tag, bone)

def carapace(b, st, sup=2.7, grooves=0.0045):
    """The back shell: stations (y, z, half width, height above, height below); flat and boxy in front, with the H-shaped furrows of a real one."""
    S = np.array(sorted(st), float); ys = S[:, 0]
    def fn(P):
        y = P[..., 1]; z0 = interp(y, ys, S[:, 1]); rx = np.maximum(interp(y, ys, S[:, 2]), 1e-3); up = P[..., 2] > z0; rz = np.maximum(np.where(up, interp(y, ys, S[:, 3]), interp(y, ys, S[:, 4])), 1e-3); a = np.abs(P[..., 0]) / rx; c = np.abs(P[..., 2] - z0) / rz
        k0 = np.maximum((a ** sup + c ** sup) ** (1 / sup), 1e-6); g = np.sqrt((a / rx) ** 2 + (c / rz) ** 2) / k0; d = (k0 - 1) / np.maximum(g, 1e-6); o = np.maximum(np.maximum(ys[0] - y, y - ys[-1]), 0)
        return np.where(o > 0, np.hypot(np.maximum(d, 0), o), d)
    b.fn(fn, (-S[:, 2].max(), ys[0], (S[:, 1] - S[:, 4]).min()), (S[:, 2].max(), ys[-1], (S[:, 1] + S[:, 3]).max()), 0.01, "shell", "body")
    if grooves: b.noise = lambda P: grooves * furrow(P) * sstep(0.10, 0.15, P[..., 2]) * sstep(0.19, 0.16, np.abs(P[..., 0]))

def furrow(P):
    """1 in the furrows between the stomach, heart and gill regions."""
    x = np.abs(P[..., 0]); y = P[..., 1]; r = np.zeros(P.shape[:-1])
    for a, c in (((0.052, 0.095), (0.047, 0.02)), ((0.047, 0.02), (0.03, -0.012)), ((0.03, -0.012), (0.0, -0.016)), ((0.03, -0.012), (0.05, -0.075)), ((0.05, 0.03), (0.125, 0.052)), ((0.0, 0.135), (0.0, 0.085))):
        a, c = np.array(a), np.array(c); d = c - a; t = np.clip(((x - a[0]) * d[0] + (y - a[1]) * d[1]) / (d @ d), 0, 1); r = np.maximum(r, sstep(0.013, 0.002, np.hypot(x - a[0] - d[0] * t, y - a[1] - d[1] * t)))
    return r

LEGS = ((44, 0.92, 0.082), (12, 1.06, 0.045), (-18, 1.06, 0.002), (-50, 0.92, -0.045))
def walklegs(b, legs=LEGS, x0=0.105, z0=0.088, w=1.0, up=0.082):
    """Eight walking legs: a broad flat upper leg, a slim shin, a dagger to stand on."""
    J = []
    for i, (yaw, ln, y0) in enumerate(legs):
        a = math.radians(yaw); d = V(math.cos(a), math.sin(a), 0); thin = V(-math.sin(a), math.cos(a), 0.55); o = V(x0, y0, z0); k = o + d * 0.15 * ln + V(0, 0, up); c = k + d * 0.045 * ln + V(0, 0, -0.012); q = c + d * 0.075 * ln + V(0, 0, -0.062 - (up - 0.082) * 0.5); f = V(*(q + d * 0.04 * ln)); f[2] = 0.003
        n = "leg%d*" % (i + 1); b.bone(n + "_1", "body", o, k, True); b.bone(n + "_2", n + "_1", k, q, True); b.bone(n + "_3", n + "_2", q, f, True); J.append((o, k, c, q, f))
        for s, S in ((1, "L"), (-1, "R")):
            N = "leg%d%s" % (i + 1, S); limb(b, o - d * 0.02, o + d * 0.028 * ln + V(0, 0, 0.012), [0.021 * w, 0.02 * w], thin, 0.85, 0.006, "hip", N + "_1", s)
            limb(b, o + d * 0.03 * ln + V(0, 0, 0.016), k, [0.019 * w, 0.0285 * w, 0.0265 * w, 0.019 * w], thin, 0.5, 0.003, "thigh", N + "_1", s); limb(b, k, c, [0.0165 * w, 0.0185 * w, 0.0165 * w], thin, 0.75, 0.002, "knee", N + "_2", s)
            limb(b, c + d * 0.004, q, [0.0145 * w, 0.0165 * w, 0.0125 * w], thin, 0.62, 0.002, "shin", N + "_2", s); limb(b, q, f, [0.0095 * w, 0.0085 * w, 0.006 * w, 0.0034], thin, 0.85, 0.002, "toe", N + "_3", s)
    return J

def arm(b, side, sc=1.0, root=(0.092, 0.112, 0.088), elbow=(0.198, 0.158, 0.098), wrist=(0.206, 0.215, 0.092), tip=(0.112, 0.4, 0.082), fat=1.0, gape=0.5):
    """A claw arm. The finger on top moves (bone nip), the one below belongs to the hand."""
    S = "L" if side > 0 else "R"; M = V(side, 1, 1); r, e, w, t = V(*root), V(*elbow), V(*wrist), V(*tip); d = (t - w) / np.linalg.norm(t - w); ln = np.linalg.norm(t - w); u = V(0, 0, 1); pm = w + d * ln * 0.5; lat = np.cross(d, u)
    b.bone("arm%s_1" % S, "body", r * M, e * M); b.bone("arm%s_2" % S, "arm%s_1" % S, e * M, w * M); b.bone("claw" + S, "arm%s_2" % S, w * M, t * M); hinge = w + d * ln * 0.5 + u * 0.026 * fat * sc; b.bone("nip" + S, "claw" + S, hinge * M, (t + u * 0.02) * M)
    limb(b, r, e, [0.02, 0.0265, 0.0245], (0, 0, 1), 0.85, 0.006, "arm", "arm%s_1" % S, side); b.ell(tuple(((e + w) / 2) * M), (0.031 * (0.7 + 0.3 * sc), 0.036 * (0.7 + 0.3 * sc), 0.029 * (0.7 + 0.3 * sc)), 0.004, "wrist", "arm%s_2" % S)
    # the hand: a fat oval, thinner than high
    R = np.stack([lat * side if False else lat, d, u], 1)
    def hand(P, o=w + d * ln * 0.3, rr=V(0.031 * fat * sc, 0.314 * ln, 0.05 * fat * sc)):
        q = (P * M - o) @ R; q = q + 0; k0 = np.maximum((np.abs(q / rr) ** 2.3).sum(-1) ** (1 / 2.3), 1e-6); g = np.linalg.norm(q / (rr * rr), axis=-1) / k0; return (k0 - 1) / np.maximum(g, 1e-6)
    c = (w + d * ln * 0.3) * M; m = 0.08 * sc * fat + ln * 0.35; b.fn(hand, c - m, c + m, 0.004, "hand", "claw" + S)
    lo = [w + d * ln * 0.46 - u * 0.02 * fat * sc, w + d * ln * 0.72 - u * 0.031 * fat * sc, w + d * ln * 0.92 - u * 0.019 * sc, t - u * 0.001]; hi = [hinge, w + d * ln * 0.7 + u * (0.045 * fat + 0.012 * gape) * sc, w + d * ln * 0.9 + u * (0.035 + 0.01 * gape) * sc, t + u * 0.008 * gape * sc - d * 0.004]
    for pts, rad, tag, bn, k in ((lo, [0.024 * fat, 0.0175, 0.0115, 0.0035], "pollex", "claw" + S, 0.012), (hi, [0.019 * fat, 0.0165, 0.0112, 0.0035], "nip", "nip" + S, 0.002)): b.curve([tuple(p * M) for p in pts], [x * sc for x in rad], 7, k=k, tag=tag, bones=bn)
    # teeth along the lower finger
    for i in range(4): p = w + d * ln * (0.62 + i * 0.085) - u * (0.0145 * fat - i * 0.0012) * sc; b.ell(tuple(p * M), (0.0052 * sc, 0.0062 * sc, 0.0062 * sc), 0.003, "tooth", "claw" + S)
    return dict(w=w, t=t, d=d, ln=ln, hinge=hinge)

def crabface(m, b, eye_, stalk, face="#d8c4d8", feel="#3a2040"):
    """Eye stalks (with bones, so they can look about and duck), feelers and the two doors of the mouth."""
    (x0, y0, z0), (x1, y1, z1), r, er = stalk
    for s, S in ((1, "L"), (-1, "R")):
        m.bones.append(("eye" + S, "body", V(s * x0, y0, z0), V(s * x1, y1, z1 + er))); m.add(tube(spline([(s * x0, y0, z0 - 0.004), (s * (x0 + x1) / 2, (y0 + y1) / 2 + 0.002, (z0 + z1) / 2), (s * x1, y1, z1)], 4), [r * 1.15, r, r * 1.05], 10), eye_["stalk"], "eye" + S, tag="stalk")
        c = (s * x1, y1, z1); m.add(sphere(c, (er, er, er * 1.08), 16, 22), eye(c, (s * 0.36, 1, 0.2), **{k: v for k, v in eye_.items() if k != "stalk"}), "eye" + S, tag="eye")
        for j in range(2): m.add(tube(spline([(s * (0.022 + j * 0.018), 0.142, 0.1), (s * (0.03 + j * 0.022), 0.166 - j * 0.004, 0.112), (s * (0.036 + j * 0.03), 0.184 - j * 0.008, 0.108 + j * 0.012)], 4), [0.0038, 0.0028, 0.001], 6), feel, "body", tag="feeler")

def crabpaint(c, J, ey=0.075):
    """c: dark, mid, light (back shell), claw, clawlt, tip, leg, legspot, joint, under + how far the pale saddle reaches."""
    def g(P, N, t):
        x, y, z = P[:, 0], P[:, 1], P[:, 2]; ax = np.abs(x); f1 = fbm(P, 13, 3); f2 = fbm(P, 34, 7); C = mix(full(c["dark"], P), c["mid"], sstep(0.42, 0.72, f1) * 0.75)
        top = sstep(-0.05, 0.35, N[:, 2]); sh = t.is_("shell"); e = y + (f1 - 0.5) * 0.13 + (f2 - 0.5) * 0.045 + (ax - 0.08) * c.get("tilt", 0.32) - 0.02 * np.cos(ax * 62)
        pale = sstep(c["edge"] + 0.012, c["edge"] - 0.012, e) * top; C2 = mix(full(c["light"], P), c["light2"], sstep(0.4, 0.75, f2) * 0.8); C2 = mix(C2, c["mid"], sstep(0.55, 0.62, fbm(P, 22, 19)) * sstep(c["edge"] - 0.09, c["edge"] - 0.01, e) * 0.85)
        C = C + (C2 - C) * (pale * sh)[:, None]; d, _, i = cells(P, 95, 5, 0.8); C = C * (0.9 + 0.2 * i * sstep(0.7, 0.2, d))[:, None]; C = mix(C, c["spark"], sstep(0.32, 0.16, d) * (i > 0.35) * sh * top * (1 - pale) * (0.3 + 0.5 * i)); C = mix(C, c["mid"], sstep(0.3, 0.14, d) * (i > 0.7) * sh * pale * 0.6)
        C = mix(C, c["dark"], furrow(P) * sh * top * 0.45); C = mix(C, c["under"], sstep(-0.2, -0.6, N[:, 2]) * np.maximum(sh, t.is_("face", "belly")) * 0.85); jw = sstep(0.0035, 0.0005, t.d("jaw")) * (z < 0.108); C = mix(C, c["jaw"], jw); C = mix(C, c["dark"], jw * sstep(0.5, 0.75, f2) * 0.4 + sstep(0.004, 0.002, ax) * jw)
        rim = sh * sstep(0.022, 0.006, np.abs(z - 0.118)) * sstep(0.2, 0.7, np.abs(N[:, 0]) + np.maximum(N[:, 1], 0)); C = mix(C, c["mid"], rim * 0.55)
        # claws: bright, paler above, light finger tips and teeth
        cl = t.is_("hand", "pollex", "nip", "wrist", "arm"); K = mix(full(c["claw"], P), c["clawlt"], sstep(0.0, 0.8, N[:, 2]) * 0.6 + sstep(0.5, 0.8, f1) * 0.35); K = mix(K, c["dark"], t.is_("arm") * 0.6 + t.is_("wrist") * 0.2); C = C + (K - C) * cl[:, None]
        for q in J["claws"]: a = (P * V(q["s"], 1, 1) - q["w"]) @ q["d"] / q["ln"]; C = mix(C, c["tip"], (np.sign(x) == q["s"]) * t.is_("pollex", "nip") * sstep(0.66, 0.9, a) * 0.9)
        C = mix(C, c["tip"], t.is_("tooth")); C = mix(C, c["clawlt"], cl * sstep(0.2, 0.1, d) * (i > 0.5) * 0.6)
        # legs: mottled, bright at the joints, dark daggers
        lg = t.is_("hip", "thigh", "knee", "shin", "toe"); Q = mix(full(c["leg"], P), c["legspot"], sstep(0.5, 0.62, fbm(P, 26, 11)) * 0.8); Q = mix(Q, c["joint"], t.is_("knee") * 0.7)
        A = P * V(0, 1, 1) + np.stack([ax, 0 * ax, 0 * ax], -1); jn = np.zeros(len(P))
        ring = np.zeros(len(P))
        for o, k, cc, q, f in J["legs"]:
            for pt, ot, w in ((k, o, 0.0045), (q, f, 0.0032)): dr = (pt - ot) / np.linalg.norm(pt - ot); al = (A - pt) @ dr; ring = np.maximum(ring, sstep(w, w * 0.4, np.abs(al + 0.004)) * sstep(0.05, 0.04, np.linalg.norm(A - pt, axis=-1)))
            jn = np.maximum(jn, np.maximum(sstep(0.024, 0.012, np.linalg.norm(A - cc, axis=-1)), sstep(0.016, 0.009, np.linalg.norm(A - q, axis=-1))))
        Q = mix(Q, c["joint"], jn * 0.75); Q = mix(Q, c["dark"], ring * 0.7); Q = mix(Q, c["toe"], t.is_("toe") * sstep(0.03, 0.008, z)); return C + (Q - C) * lg[:, None]
    return g

VAMP = dict(dark="#24122f", mid="#5b2a78", light="#efe2c2", light2="#cfae8e", claw="#7a35ae", clawlt="#c48bee", tip="#f4e6f6", leg="#35194a", legspot="#8a5aa8", joint="#a873c8", toe="#160b1e", under="#b99ac0", jaw="#8d62a6", spark="#a274c4", edge=0.03)
def vampire():
    b = Body(); b.bone("body", None, (0, -0.02, 0.1), (0, 0.13, 0.1))
    carapace(b, [(-0.128, 0.108, 0.062, 0.03, 0.026), (-0.108, 0.108, 0.094, 0.05, 0.04), (-0.05, 0.11, 0.128, 0.076, 0.05), (0.02, 0.112, 0.151, 0.083, 0.052), (0.08, 0.114, 0.157, 0.071, 0.05), (0.115, 0.115, 0.148, 0.05, 0.046), (0.134, 0.115, 0.133, 0.026, 0.036), (0.142, 0.113, 0.118, 0.012, 0.024)])
    b.ell((0, 0.0, 0.082), (0.112, 0.125, 0.042), 0.02, "belly", "body"); b.chain([(-0.06, 0.134, 0.121), (0.0, 0.139, 0.123), (0.06, 0.134, 0.121)], 0.0125, 0.012, "shell", "body")  # the brow over the face
    for s in (1, -1):
        b.ell((s * 0.092, 0.137, 0.128), (0.03, 0.022, 0.02), 0.006, "orbit", "body", cut=True)
        for j, (tx, ty) in enumerate(((0.136, 0.13), (0.16, 0.098), (0.162, 0.066))): b.chain([(s * (tx - 0.02), ty - 0.012, 0.119), (s * (tx + 0.008), ty + 0.012, 0.121)], [0.012, 0.0035], 0.006, "shell", "body")
        b.box((s * 0.0265, 0.1345, 0.079), (0.0235, 0.0085, 0.0235), 0.0075, 0.0025, "jaw", "body", rot(-8, 0, s * -10)); b.ell((s * 0.0295, 0.1435, 0.083), (0.0035, 0.004, 0.017), 0.004, "jaw", "body", rot(0, s * 14, 0)); b.ell((s * 0.07, 0.125, 0.082), (0.034, 0.02, 0.03), 0.012, "face", "body")
    J = dict(legs=walklegs(b, w=1.22), claws=[])
    for s in (1, -1): q = arm(b, s, 1.0); q["s"] = s; J["claws"].append(q)
    m = Model("VampireCrab"); m.body(b, crabpaint(VAMP, J), 0.0052, 11500, 1.5)
    crabface(m, b, dict(iris="#ffd21c", gold="#ff9a10", ring="#94501a", pupil="#120808", size=0.96, stalk="#7a3f98"), ((0.08, 0.128, 0.128), (0.1, 0.146, 0.151), 0.0135, 0.0268))
    red = dict(VAMP, dark="#3a0f10", mid="#a82418", light="#ffb25a", light2="#f0702a", claw="#e0301c", clawlt="#ff8a5a", tip="#ffeedd", leg="#7a1a14", legspot="#e8562c", joint="#ff8a4a", toe="#2a0a08", under="#f0b890", jaw="#d8784a", spark="#ff7a4a", edge=-0.01)
    man = dict(VAMP, dark="#17161f", mid="#343248", light="#ff9a1e", light2="#ffc04a", claw="#ff8412", clawlt="#ffc668", tip="#fff2dc", leg="#23222e", legspot="#5a566e", joint="#ff9a32", toe="#0c0c12", under="#c8b8a8", jaw="#8a7a80", spark="#6a6684", edge=0.045)
    return critter(m, {"": None, "devil": {"body": crabpaint(red, J), "stalk": "#a03020", "feeler": "#5a1a14"}, "mandarin": {"body": crabpaint(man, J), "stalk": "#c8701c", "feeler": "#23222e"}})

FIDD = dict(dark="#1f3a78", mid="#3f7ad0", light="#d6ecff", light2="#8fc4f0", claw="#f07a1e", clawlt="#ffd08a", tip="#fff6ea", leg="#7a3a2a", legspot="#d8854a", joint="#f0a860", toe="#3a1a14", under="#d8c8b0", jaw="#7aa4d8", spark="#bfe4ff", edge=-0.045)
def fiddler():
    """The male: one claw as big as the rest of him (his right, the viewer's left), eyes on long stalks."""
    b = Body(); b.bone("body", None, (0, -0.02, 0.1), (0, 0.13, 0.1))
    carapace(b, [(-0.118, 0.108, 0.045, 0.026, 0.024), (-0.098, 0.108, 0.074, 0.044, 0.038), (-0.04, 0.11, 0.1, 0.07, 0.05), (0.03, 0.112, 0.127, 0.078, 0.052), (0.085, 0.114, 0.144, 0.066, 0.05), (0.112, 0.116, 0.15, 0.046, 0.044), (0.13, 0.117, 0.146, 0.022, 0.034), (0.137, 0.116, 0.13, 0.01, 0.022)], sup=2.5)
    b.ell((0, 0.0, 0.082), (0.095, 0.115, 0.042), 0.02, "belly", "body"); b.chain([(0.0, 0.128, 0.122), (0.0, 0.14, 0.105)], [0.02, 0.012], 0.014, "shell", "body")
    for s in (1, -1):
        b.chain([(s * 0.05, 0.134, 0.122), (s * 0.13, 0.13, 0.124)], [0.0125, 0.0105], 0.005, "orbit", "body", cut=True); b.chain([(s * 0.132, 0.106, 0.118), (s * 0.158, 0.126, 0.122)], [0.013, 0.0035], 0.008, "shell", "body")
        b.box((s * 0.025, 0.129, 0.079), (0.022, 0.0085, 0.0235), 0.0075, 0.0025, "jaw", "body", rot(-8, 0, s * -10)); b.ell((s * 0.066, 0.118, 0.082), (0.036, 0.02, 0.028), 0.012, "face", "body")
    J = dict(legs=walklegs(b, LEGS, 0.092, 0.088, 1.02, 0.074), claws=[])
    q = arm(b, 1, 1.62, (0.092, 0.108, 0.088), (0.218, 0.142, 0.104), (0.236, 0.22, 0.112), (-0.085, 0.44, 0.14), 0.92, 1.1); q["s"] = 1; J["claws"].append(q); q = arm(b, -1, 0.5, (0.085, 0.11, 0.084), (0.142, 0.15, 0.086), (0.142, 0.19, 0.078), (0.085, 0.272, 0.068)); q["s"] = -1; J["claws"].append(q)
    m = Model("FiddlerCrab"); m.body(b, clawfix(crabpaint(FIDD, J), J, FIDD), 0.0052, 11500, 1.5)
    crabface(m, b, dict(iris="#2a2018", gold="#8a5a20", ring="#1a120c", pupil="#050404", size=0.94, stalk="#8fc4f0"), ((0.036, 0.126, 0.122), (0.058, 0.138, 0.236), 0.0085, 0.02))
    red = dict(FIDD, dark="#6a1430", mid="#d83a5a", light="#ffd8dc", light2="#ff9aa8", claw="#ff4a6a", clawlt="#ffc0cc", tip="#fff4f4", leg="#4a1a2c", legspot="#b04a6a", joint="#ff8aa0", toe="#240a14", jaw="#ff9aa8", spark="#ffc8d0")
    return critter(m, {"": None, "coral": {"body": clawfix(crabpaint(red, J), J, red), "stalk": "#ff9aa8"}})

def clawfix(f, J, c):
    """The painter for the fiddler: the giant claw reaches over the middle line, so it is told apart by its tag, not by its side."""
    q = J["claws"][0]
    def g(P, N, t): C = f(P, N, t); a = (P - q["w"]) @ q["d"] / q["ln"]; big = t.is_("pollex", "nip") * (P[:, 1] > 0.2); return mix(C, c["tip"], big * sstep(0.45, 0.8, a) * 0.95)
    return g

def crabula():
    """Count Crabula: the vampire crab takes his name seriously. Cape with a stand-up collar, bow tie, fangs, widow's peak."""
    b = Body(); b.bone("body", None, (0, -0.02, 0.1), (0, 0.13, 0.1))
    carapace(b, [(-0.128, 0.108, 0.062, 0.03, 0.026), (-0.108, 0.108, 0.094, 0.05, 0.04), (-0.05, 0.11, 0.128, 0.076, 0.05), (0.02, 0.112, 0.151, 0.083, 0.052), (0.08, 0.114, 0.157, 0.073, 0.05), (0.115, 0.115, 0.15, 0.056, 0.046), (0.134, 0.115, 0.137, 0.034, 0.036), (0.144, 0.113, 0.12, 0.014, 0.024)], grooves=0)
    b.ell((0, 0.0, 0.082), (0.112, 0.125, 0.042), 0.02, "belly", "body")
    for s in (1, -1): b.ell((s * 0.092, 0.137, 0.128), (0.03, 0.022, 0.02), 0.006, "orbit", "body", cut=True); b.ell((s * 0.07, 0.125, 0.082), (0.034, 0.02, 0.03), 0.012, "face", "body")
    b.ell((0, 0.134, 0.082), (0.052, 0.013, 0.022), 0.006, "jaw", "body"); J = dict(legs=walklegs(b, w=1.22), claws=[])
    for s in (1, -1): q = arm(b, s, 1.0); q["s"] = s; J["claws"].append(q)
    c = dict(VAMP, dark="#dcd4e4", mid="#c4b4d4", light="#efe8f4", light2="#e0d4ea", claw="#e8e0f0", clawlt="#ffffff", tip="#b0182c", leg="#241a2e", legspot="#3a2a48", joint="#5a4470", toe="#b0182c", under="#c4b4d4", jaw="#f4eef8", spark="#ffffff", edge=-1.0); base = crabpaint(c, J)
    def g(P, N, t): # slicked black hair with a widow's peak
        C = base(P, N, t); ax = np.abs(P[:, 0]); y = P[:, 1]; line = 0.128 - 0.62 * np.abs(ax - 0.0) * (ax < 0.075) - 0.0465 * (ax >= 0.075) + 0.016 * sstep(0.02, 0.0, ax); h = t.is_("shell") * sstep(0.0, 0.004, line - y) * sstep(-0.1, 0.1, N[:, 2]); hc = mix(full("#15101c", P), "#5a4a78", sstep(0.62, 0.9, np.sin(P[:, 0] * 190 + y * 20) * 0.5 + 0.5) * 0.5); C = C + (hc - C) * h[:, None]
        return mix(C, "#5a0f1e", t.is_("jaw") * sstep(0.0032, 0.0018, np.abs(P[:, 2] - (0.081 + 2.2 * P[:, 0] ** 2))) * (ax < 0.04) * (N[:, 1] > 0.2))
    m = Model("CountCrabula"); m.body(b, g, 0.0052, 11000, 1.5)
    crabface(m, b, dict(iris="#e01c2c", gold="#ff7a3a", ring="#3a0a12", pupil="#0c0406", size=0.94, stalk="#c4b4d4", lid="#6a5a80"), ((0.08, 0.128, 0.128), (0.1, 0.146, 0.151), 0.0135, 0.0268), feel="#241a2e")
    for s in (1, -1): m.add(cone((s * 0.018, 0.146, 0.08), (s * 0.017, 0.15, 0.055), 0.0055, 7), "#ffffff", "body", tag="fang")
    # bow tie under the chin
    for s in (1, -1): m.add(leaf([(s * 0.003, 0.147, 0.05), (s * 0.024, 0.149, 0.051), (s * 0.042, 0.146, 0.052)], 0.016, 0.004, (0, 1, 0), 0.1, [0.25, 0.75, 1.0]), "#c01c30", "body", tag="tie")
    m.add(sphere((0, 0.15, 0.05), (0.008, 0.007, 0.009), 8, 10), "#e83048", "body", tag="tie")
    # the cape: a bone of its own, so it swings
    m.bones.append(("cape", "body", V(0, 0.03, 0.2), V(0, -0.24, 0.1))); nu, nv = 15, 25; T0 = grid_tris(nu, nv); U, W = np.meshgrid(np.linspace(0, 1, nu), np.linspace(-1, 1, nv), indexing="ij"); out = []
    for off, colr in ((0.0045, "#16101e"), (-0.0045, "#b8162c")):
        wd = lerp(0.118, 0.235, sstep(0, 1, U)); x = W * wd; y = 0.04 - U * 0.3 - 0.03 * (1 - W * W) * U; z = lerp(0.208, 0.05, U ** 1.25) - W * W * lerp(0.05, 0.028, U) + 0.012 * np.sin(W * 13) * U; y = y - 0.028 * U * (np.abs(np.sin((W + 1) * np.pi * 2.0)) ** 0.6) * (U > 0.9)
        P = np.stack([x, y, z], -1).reshape(-1, 3); N = normals(P, T0); N = N * np.sign(N[:, 2:3] + 1e-9); P = P + N * off
        for _ in range(4): dd = b.dist(P); P = P + V(0, 0, 1) * (np.clip((0.013 if off > 0 else 0.006) - dd, 0, 0.05) * (P[:, 1] > -0.16))[:, None]
        N2 = N if off > 0 else -N; m.add((P, tf_out(P, T0, N2), N2), colr, ["body", "cape"], tag="cape")
    # collar
    a = np.linspace(-2.05, 2.05, 25); T1 = grid_tris(4, 25)
    for r0, colr, sg in ((0.0, "#16101e", 1), (-0.006, "#b8162c", -1)):
        U, A = np.meshgrid(np.linspace(0, 1, 4), a, indexing="ij"); hgt = 0.062 * (0.55 + 0.45 * np.abs(np.sin(A * 0.78))) ; r = 1 + U * 0.16; P = np.stack([np.sin(A) * (0.118 + r0) * r, 0.045 - np.cos(A) * (0.055 + r0) * r, 0.138 + 0.035 * np.cos(A * 0.6) + U * (hgt + 0.027)], -1).reshape(-1, 3); N = np.stack([np.sin(A), -np.cos(A), 0 * A], -1).reshape(-1, 3) * sg; m.add((P, tf_out(P, T1, N), N), colr, "body", tag="cape")
    return critter(m, {"": None})
def tf_out(P, T, N):
    f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); bad = (f * N[T].sum(1)).sum(-1) < 0; T = T.copy(); T[bad] = T[bad][:, ::-1]; return T
ALL = [vampire, fiddler, crabula]
