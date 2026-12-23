import sys; sys.path.insert(0, TF_TOOLS)
import tflib; b=tflib.bpy
# the file for people: every kind in rows of its own, tiles and posters beside them
y=0
for kind in ("critter","prop","decor","gear","part","food","misc","piece","tile"):
    c=b.data.collections.get(kind)
    if not c: continue
    x=0; h=0
    for o in sorted([o for o in c.objects if o.parent is None], key=lambda o:o.name):
        os_=[o]+list(o.children); w=max([max(q.dimensions[0],q.dimensions[1]) for q in os_ if q.type=='MESH'] or [0.2]); o.location=(x+w/2,y,0) if kind!="tile" else (x,y,0); x+=w*1.25+0.03; h=max(h,w)
        if x>9: x=0; y-=h*1.3+0.1; h=0
    y-=h*1.3+0.3

for k in ("tile","poster","po_TPDesert","po_TPSavanna","po_TPRainforest"):
    c=b.data.collections.get(k)
    if c:
        for o in list(c.objects): b.data.objects.remove(o)
        b.data.collections.remove(c)
b.ops.outliner.orphans_purge(do_recursive=True)
tflib.save(); result=dict(n=len(b.data.objects), kinds={c.name:len(c.objects) for c in b.data.collections})
