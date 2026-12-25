"""Which parts of the exported props are inside out?  python Tools/blender/check_out.py [name ...]   (needs numpy)
Every closed shell of a model in Resources/Terra gets its signed volume, wound the way BlendArt.cs loads it: negative = its faces look inwards,
so the game (which draws only the front of a face) shows the far inner wall instead of the near outer one. Blender draws both sides and hides it."""
import glob, os, struct, sys
import numpy as np

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/TankFlippers/Resources/Terra")
SHEETS = ("TBeachChair", "THammock", "TTent", "TWaterBowl", "TJungleRuin")  # cloth, a water surface, a splinter: no closed shells to measure
# Animals wear cloth, fins and window panes: thin sheets with an open edge, which measure as nothing in particular. So many triangles are those.
THIN = {"ChiliRasbora": 30, "CountCrabula": 816, "FrilledDragon": 672, "FrogPrince": 308, "Halfbeak": 30, "MarbledHatchetfish": 112, "Mudskipper": 128,
        "N_Baroness": 432, "N_G_Sun": 52,
        "SilverMono": 30, "SnorkelBass": 48, "SplashTetra": 60, "TaxiBoxfish": 396,
        "TWheelCar": 320, "TWheelTruck": 384,  # (the rims: dishes, open at the back)
        # flags, a towel, leaves, a lampshade, sails: two layers a hair apart, each facing out
        "QFlags": 1152, "QHooks": 336, "QMonstera": 400, "QSconce": 512, "QShip": 856}


def load(path):
    d = open(path, "rb").read()
    if d[:4] != b"TFM1":
        return None
    flags = d[4]
    nv, nt = struct.unpack_from("<II", d, 5)
    p = 13
    P = np.frombuffer(d, "<f4", nv * 3, p).reshape(-1, 3).astype(float)
    p += nv * 12 + nv * 3 + (nv * 4 if flags & 1 else 0) + (nv * 8 if flags & 2 else 0)
    T = np.frombuffer(d, "<u2" if nv < 65535 else "<u4", nt * 3, p).reshape(-1, 3).astype(int)
    return P, T[:, [0, 2, 1]], flags


def shells(P, T):
    """Shells = triangles joined by points in the same place."""
    q = np.unique(np.round(P * 1e5).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1)
    t = q[T]
    root = np.arange(q.max() + 1)
    while True:
        low = root[t].min(1)
        new = root.copy()
        for i in range(3):
            np.minimum.at(new, t[:, i], low)
        new = new[new]
        if (new == root).all():
            return root[t[:, 0]], t
        root = new


def bad_shells(P, T):
    """The numbers of all triangles that belong to a shell wound inwards."""
    lab, _ = shells(P, T)
    bad = [np.zeros(0, int)]
    for s in np.unique(lab):
        i = np.flatnonzero(lab == s)
        k = T[i]
        a, b, c = P[k[:, 0]], P[k[:, 1]], P[k[:, 2]]
        area = np.linalg.norm(np.cross(b - a, c - a), axis=1).sum() / 2
        # (Unity is left-handed: a face is seen from where its corners run clockwise, which is what cross(b - a, c - a) points at there)
        vol = np.einsum("ij,ij->i", a - a.mean(0), np.cross(b - a, c - a)).sum() / 6
        if vol < -1e-3 * area ** 1.5 / 6 and len(k) > 12:
            bad.append(i)
    return np.concatenate(bad)


if __name__ == "__main__":
    names = sys.argv[1:]
    n = 0
    for f in sorted(glob.glob(ROOT + "/*.bytes")):
        name = os.path.basename(f)[:-6]
        m = load(f)
        if names and name not in names or name in SHEETS or m is None:
            continue
        b = bad_shells(m[0], m[1])
        if len(b) > THIN.get(name, 0):
            n += 1
            print(name, len(b), "of", len(m[1]), "triangles inside out, e.g. at", np.round(m[0][m[1][b[0], 0]], 2).tolist())
    print("INSIDE OUT", n, "OK" if n == 0 else "FAIL")
