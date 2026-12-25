"""python Tools/art/make.py [name …]   draws the pictures for the walls (all, or the named ones) into Tools/out/art/pics, six at a time and at low priority.
python Tools/art/make.py --pack          puts them all onto one sheet: Resources/Art/Pictures.jpg + pictures.txt (name, x, y, width, height from the top left).
How the whole thing works: README.md next to this file."""
import os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
for v in ("OMP_NUM_THREADS", "OPENBLAS_NUM_THREADS", "MKL_NUM_THREADS"):
    os.environ.setdefault(v, "1")
from concurrent.futures import ProcessPoolExecutor
import gallery, posters, rugs
from paint import ROOT, shrink
from PIL import Image

PICS = os.path.join(ROOT, "Tools", "out", "art", "pics")
ART = os.path.join(ROOT, "Assets", "TankFlippers", "Resources", "Art")
ALL = dict(gallery.ALL)
ALL.update(posters.ALL)
ALL.update(rugs.ALL)


def one(n):
    import ctypes
    if os.name == "nt":
        ctypes.windll.kernel32.SetPriorityClass(ctypes.windll.kernel32.GetCurrentProcess(), 0x40)
    t = time.time()
    f, w, h = ALL[n]
    try:
        shrink(f(), w, h).save(os.path.join(PICS, n + ".png"))
        return "%-12s %4.1f s" % (n, time.time() - t)
    except Exception as e:
        import traceback
        return "%s FAIL %s" % (n, traceback.format_exc().splitlines()[-3:])


W, P, STRIP = 4096, 4, 64


def shelf(sizes):
    """Lowest place first, along the skyline: where each one goes, or None if the sheet is too small."""
    sky = [(0, 0, W)]  # (x, how high it is filled, how wide)
    spots = {}
    for n, (w, h) in sorted(sizes.items(), key=lambda a: (-a[1][1], -a[1][0])):
        best = None
        for i, (x, _, _) in enumerate(sky):
            if x + w > W:
                break
            top, k, left = 0, i, w
            while left > 0:
                top = max(top, sky[k][1])
                left -= sky[k][2]
                k += 1
            if best is None or top + h < best[0]:
                best = (top + h, x, top)
        if best is None or best[0] > W - STRIP:
            return None
        _, x, y = best
        spots[n] = (x, y)
        out = []
        for a, top, wide in sky:
            if a < x:
                out.append((a, top, min(wide, x - a)))
            if a + wide > x + w:
                c = max(a, x + w)
                out.append((c, top, a + wide - c))
        sky = sorted(out + [(x, y + h, w)])
    return spots


def pack():
    """One square sheet (only a power of two gets compressed on the graphics card: 21 MB instead of 96), every picture as large as fits;
    four pixels of its own rim round each, so nothing bleeds in from next door. The strip at the bottom stays white: frames are painted with it."""
    k = 1.0
    while True:
        size = {n: (round(a[1] * k), round(a[2] * k)) for n, a in ALL.items()}
        spots = shelf({n: (w + 2 * P, h + 2 * P) for n, (w, h) in size.items()})
        if spots:
            break
        k -= 0.005
    out = Image.new("RGB", (W, W), (255, 255, 255))
    lines = ["%d %d" % (W, W)]
    for n, (w, h) in size.items():
        im = Image.open(os.path.join(PICS, n + ".png")).convert("RGB")
        if im.size != (w, h):
            im = im.resize((w, h), Image.LANCZOS)
        x, y = spots[n][0] + P, spots[n][1] + P
        for r in range(P, 0, -1):
            out.paste(im.resize((w + 2 * r, h + 2 * r), Image.NEAREST), (x - r, y - r))
        out.paste(im, (x, y))
        lines.append("%s %d %d %d %d" % (n, x, y, w, h))
    os.makedirs(ART, exist_ok=True)
    out.save(os.path.join(ART, "Pictures.jpg"), quality=91, subsampling=0)
    open(os.path.join(ART, "pictures.txt"), "w", newline="\n").write("\n".join(lines) + "\n")
    print("sheet", W, "scale", round(k, 3), "pictures", len(ALL), "MB", round(os.path.getsize(os.path.join(ART, "Pictures.jpg")) / 1e6, 1), "used", round(sum(w * h for w, h in size.values()) / W / W, 2))


if __name__ == "__main__":
    a = sys.argv[1:]
    os.makedirs(PICS, exist_ok=True)
    if a == ["--pack"]:
        pack()
    else:
        with ProcessPoolExecutor(6) as ex:
            for r in ex.map(one, a or list(ALL)):
                print(r, flush=True)
