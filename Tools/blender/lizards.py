"""Lizards: one body plan with many knobs, a painter per species."""
import sys, importlib
import tflib; importlib.reload(tflib)
from tflib import *

def interp(y, ys, vs):
    """Smooth (monotone) interpolation through profile stations; ys ascending."""
    ys = np.asarray(ys, float); vs = np.asarray(vs, float); h = np.diff(ys); dl = np.diff(vs) / h; m = np.zeros(len(ys)); m[0], m[-1] = dl[0], dl[-1]
    for i in range(1, len(ys) - 1): m[i] = 0 if dl[i - 1] * dl[i] <= 0 else 2 * dl[i - 1] * dl[i] / (dl[i - 1] + dl[i])
    y = np.clip(y, ys[0], ys[-1]); i = np.clip(np.searchsorted(ys, y) - 1, 0, len(ys) - 2); t = (y - ys[i]) / h[i]
    return vs[i] * (1 + 2 * t) * (1 - t) ** 2 + h[i] * m[i] * t * (1 - t) ** 2 + vs[i + 1] * t * t * (3 - 2 * t) + h[i] * m[i + 1] * t * t * (t - 1)

def loft(b, st, k=0.03, tag="body", bones=None, sup=2.0, bend=None):
    """Stations (y, z, rx, rz) from tail to head: an elliptical (sup > 2: boxier) section swept along y. bend(y) -> x offset."""
    st = sorted(st); S = np.array(st, float); ys = S[:, 0]
    def fn(P):
        y = P[..., 1]; z0 = interp(y, ys, S[:, 1]); rx = np.maximum(interp(y, ys, S[:, 2]), 1e-3); rz = np.maximum(interp(y, ys, S[:, 3]), 1e-3); x = P[..., 0] - (bend(np.clip(y, ys[0], ys[-1])) if bend else 0)
        a = np.abs(x) / rx; c = np.abs(P[..., 2] - z0) / rz; k0 = np.maximum((a ** sup + c ** sup) ** (1 / sup), 1e-6); g = np.sqrt((a / rx) ** 2 + (c / rz) ** 2) / k0; d = (k0 - 1) / np.maximum(g, 1e-6)
        o = np.maximum(np.maximum(ys[0] - y, y - ys[-1]), 0); return np.where(o > 0, np.hypot(np.maximum(d, 0), o), d)
    m = max(S[:, 2].max(), S[:, 3].max()); mx = abs(bend(ys)).max() if bend else 0
    b.fn(fn, (-S[:, 2].max() - mx, ys[0], (S[:, 1] - S[:, 3]).min()), (S[:, 2].max() + mx, ys[-1], (S[:, 1] + S[:, 3]).max()), k, tag, bones)

def lizard(b, body, head, tail, f, h, tailn=5, kh=0.03, headsup=2.2):
    """body / head / tail = stations. f, h = legs: dict(hip, knee, ankle, r=(..), toes=[(dx,dy)..], tl, tr, pad)."""
    bz = lambda y: float(interp(np.array(y), [s[0] for s in sorted(body)], [s[1] for s in sorted(body)])); y0 = f["hip"][1]; y1 = h["hip"][1]
    ym = (y0 + y1) / 2; b.bone("hips", None, (0, ym, bz(ym)), (0, y1, bz(y1))); b.bone("chest", "hips", (0, ym, bz(ym)), (0, y0, bz(y0)))
    hs = sorted(head); hb = hs[0]; b.bone("neck", "chest", (0, y0, bz(y0)), (0, hb[0], hb[1])); b.bone("head", "neck", (0, hb[0] + 0.02, hb[1]), (0, hs[-1][0], hs[-1][1]))
    ts = sorted(tail)[::-1]; ta, te = ts[0], ts[-1]; Y = np.linspace(ta[0], te[0], tailn + 1); Z = interp(Y, [s[0] for s in ts[::-1]], [s[1] for s in ts[::-1]]); par = "hips"; tb = []
    for i in range(tailn): n = "tail%d" % (i + 1); b.bone(n, par, (0, Y[i], Z[i]), (0, Y[i + 1], Z[i + 1])); par = n; tb.append(n)
    loft(b, body, 0.03, "body", ["hips", "chest"]); loft(b, head, kh, "head", ["head"], headsup); loft(b, tail, 0.03, "tail", ["hips"] + tb)
    hz = hb; b.chain([(0, y0, bz(y0)), (0, hb[0] + 0.03, hb[1])], [min(hb[2], 0.8 * hb[3] + 0.2 * hb[2]) * 0.95] * 2, 0.04, "neck", ["chest", "neck", "head"])
    for nm, L, par in (("f", f, "chest"), ("h", h, "hips")):
        r = L["r"]; A, K, W = L["hip"], L["knee"], L["ankle"]; n = nm + "leg*_"
        b.bone(n + "1", par, A, K, True); b.bone(n + "2", n + "1", K, W, True); T = L["toes"]; mx = np.mean([t[0] for t in T]); my = np.mean([t[1] for t in T]); b.bone(n + "3", n + "2", W, (W[0] + mx, W[1] + my, 0.004), True)
        b.chain([A, K], [r[0], r[1]], 0.035, nm + "leg", n + "1", sym=True); b.chain([K, W], [r[1], r[2]], 0.012, nm + "leg", n + "2", sym=True)
        b.ell((W[0] + mx * 0.3, W[1] + my * 0.3, L.get("fz", r[2] * 0.75)), (r[2] * 1.25, r[2] * 1.35, r[2] * 0.75), 0.012, nm + "foot", n + "3", sym=True)
        for dx, dy in T:
            e = (W[0] + dx, W[1] + dy, L["tr"] * 0.85); b.chain([(W[0] + dx * 0.25, W[1] + dy * 0.25, r[2] * 0.6), (W[0] + dx * 0.62, W[1] + dy * 0.62, L["tr"] * 1.5), e], [L["tr"] * 1.15, L["tr"], L["tr"] * 0.8], 0.007, nm + "foot", n + "3", sym=True)
            if L.get("pad"): b.ell((e[0], e[1], L["pad"] * 0.5), (L["pad"], L["pad"], L["pad"] * 0.5), 0.004, nm + "foot", n + "3", sym=True)

def eyes(m, c, r, look, iris, bone="head", **kw):
    for s in (1, -1): cc = (c[0] * s, c[1], c[2]); m.add(sphere(cc, r, 14, 18), eye(cc, (look[0] * s, look[1], look[2]), iris, **kw), bone, tag="eye")
def claws(m, L, nm, col="#e8dcc4", s=0.02, r=0.0055):
    for dx, dy in L["toes"]:
        l = math.hypot(dx, dy); ux, uy = dx / l, dy / l
        for sd, S in (("L", 1), ("R", -1)): a = (S * (L["ankle"][0] + dx), L["ankle"][1] + dy, L["tr"]); m.add(cone(a, (a[0] + S * ux * s, a[1] + uy * s, 0.001), r, 6), col, nm + "leg%s_3" % sd)
def mouth(P, yz, w=0.0045, xs=None):
    """1 on the mouth line: z = f(y) on the side of the head."""
    y = P[..., 1]; z = np.interp(y, [a[0] for a in yz], [a[1] for a in yz]); return sstep(w, w * 0.4, np.abs(P[..., 2] - z)) * (y > yz[0][0]) * (y <= yz[-1][0] + 0.02)
def belly(N, a=-0.15, b=-0.65): return sstep(a, b, N[..., 2])
def spots(P, f, seed, r=0.3, soft=0.06, jit=0.85): d, _, i = cells(P, f, seed, jit); return sstep(r, r - soft, d - (i - 0.5) * 0.16), i
