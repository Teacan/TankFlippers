"""Outline shimmer metric: share of pixels that change between neighbouring shots of a creeping camera.
Usage: python Tools/flicker.py Tools/out/shots  (reads o_<view>_<i>.png written by -tf_test outline)"""
import sys, glob, os, re
from PIL import Image, ImageChops

d = sys.argv[1] if len(sys.argv) > 1 else "Tools/out/shots"
views = {}
for f in glob.glob(os.path.join(d, "o_*_*.png")):
    m = re.match(r"o_(.+)_(\d+)\.png", os.path.basename(f))
    if m: views.setdefault(m.group(1), []).append((int(m.group(2)), f))
total = []
for v, fs in sorted(views.items()):
    fs.sort()
    imgs = [Image.open(f).convert("L") for _, f in fs]
    w, h = imgs[0].size
    box = (0, int(h * 0.22), w, int(h * 0.86))  # skip the HUD bands
    rates = []
    for a, b in zip(imgs, imgs[1:]):
        diff = ImageChops.difference(a.crop(box), b.crop(box)).point(lambda x: 255 if x > 48 else 0)
        hist = diff.histogram()
        rates.append(hist[255] / float(sum(hist)))
    r = sum(rates) / len(rates)
    total.append(r)
    print("%-8s %.3f%% of pixels flip per step" % (v, r * 100))
if total: print("mean     %.3f%%" % (sum(total) / len(total) * 100))
