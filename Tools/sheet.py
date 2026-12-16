"""Tools/sheet.py <out.png> <glob>... : contact sheet of screenshots (4 columns, 480x270 cells, labelled)."""
import sys, glob
from PIL import Image, ImageDraw
out = sys.argv[1]
files = sorted(f for g in sys.argv[2:] for f in glob.glob(g))
cols, w, h = 4, 480, 270
rows = (len(files) + cols - 1) // cols
sheet = Image.new('RGB', (cols * w, rows * h), (20, 20, 30))
d = ImageDraw.Draw(sheet)
for i, f in enumerate(files):
    im = Image.open(f).convert('RGB').resize((w, h))
    x, y = (i % cols) * w, (i // cols) * h
    sheet.paste(im, (x, y))
    d.rectangle([x, y, x + 150, y + 18], fill=(0, 0, 0))
    d.text((x + 4, y + 3), f.split('/')[-1].split('\\')[-1][:24], fill=(255, 255, 0))
sheet.save(out)
print(out, len(files))
