import sys, importlib, time, traceback
sys.path.insert(0, TF_TOOLS); sys.dont_write_bytecode=True
import tflib, lizards, c_leopard, c_lizards, c_more, c_crawl, p_plants
for x in EXTRA: globals()[x]=importlib.import_module(x)
for m in [tflib, lizards, c_leopard, c_lizards, c_more, c_crawl, p_plants]+[globals()[x] for x in EXTRA]: importlib.reload(m)
t=time.time(); r={}; names=[]
if CLEAR: tflib.clear()
for w in WHAT:
    mo,fn=w.split("."); t0=time.time()
    try: o,v,n=getattr(globals()[mo],fn)(); r[fn]=(v,n,round(time.time()-t0,1)); names.append(o.name)
    except Exception: r[fn]=traceback.format_exc()[-700:]
if names: tflib.shot([names[i:i+PER] for i in range(0,len(names),PER)],SHOT,res=RES,views=VIEWS)
r["all"]=round(time.time()-t,1); result=r
