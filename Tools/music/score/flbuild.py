"""Writes real FL Studio projects (.flp) from Python: channels with factory presets or samples, patterns, playlist, mixer with
delay / reverb sends, and renders them with FL Studio itself (FL64.exe /R)."""
import flp, struct, subprocess, os, copy, time
FL=os.environ.get('FL_STUDIO','E:/Flstudio').replace('\\','/').rstrip('/')+'/'; GEN=FL+'Data/Patches/Plugin presets/Generators/'; EFF=FL+'Data/Patches/Plugin presets/Effects/'
PACK='%FLStudioFactoryData%\\Data\\Patches\\Packs\\'
PPQ=96; BAR=384; STEP=24
u16=lambda s:(s+'\0').encode('utf-16le')
def _cut():
    _,ev=flp.read(FL+'Data/Templates/Minimal/Basic with limiter/Basic with limiter.flp')
    at=[k for k,(i,v) in enumerate(ev) if i==64]; end=next(k for k,(i,v) in enumerate(ev) if i==99)
    ch=[ev[a:b] for a,b in zip(at,at[1:]+[end])]
    return ev[:at[0]],ch
HEAD,_CH=_cut(); SAMPLER=_CH[0]; PLUG=_CH[4]
_h,_m=flp.read(FL+'Data/Templates/Minimal/Delay and reverb/Delay and reverb.flp')
TAIL=_m[next(k for k,(i,v) in enumerate(_m) if i==99):]
# a pattern clip in the playlist is 88 bytes since version 26; the project says which version wrote it
_ITEM=bytes(36)+bytes.fromhex('000000000000000000000000000000000000803f0000000000000000000000000000f03f00000000ffffffff0000000000000000')
def preset(path):
    """(plugin name, wrapper, state) of a factory .fst"""
    _,ev=flp.read(path); nm=wr=st=None
    for i,v in ev:
        if i==201 and nm is None: nm=v.decode('utf-16le') if b'\0' in v[:2] else v.decode('latin1')
        if i==212 and wr is None: wr=v
        if i==213: st=v
    return nm.rstrip('\0'),wr,st
class Song:
    def __init__(s,title,bpm,genre=''):
        s.title,s.bpm,s.genre=title,bpm,genre; s.ch=[]; s.pats=[]; s.pl=[]; s.fx={}; s.swing=0; s.beats=4
    def synth(s,name,fst,vol=1.0,pan=0,insert=None,poly=0,rev=0,dly=0,eq=None,pitch=0):
        nm,wr,st=preset(fst if os.path.exists(fst) else GEN+fst); return s._add(dict(name=name,plug=nm,wr=wr,st=st,vol=vol,pan=pan,rev=rev,dly=dly,eq=eq,pitch=pitch,ins=insert))
    def sample(s,name,rel,vol=1.0,pan=0,insert=None,rev=0,dly=0,eq=None,pitch=0):
        p=FL+'Data/Patches/Packs/'+rel; assert os.path.exists(p),p
        return s._add(dict(name=name,smp=PACK+rel.replace('/','\\'),vol=vol,pan=pan,rev=rev,dly=dly,eq=eq,pitch=pitch,ins=insert))
    def _add(s,c):
        c['id']=len(s.ch); s.ch.append(c)
        if c['ins'] is None: c['ins']=len({x['ins'] for x in s.ch[:-1]})+1
        assert c['ins']<=16; return c['id']
    def pattern(s,name,notes):
        """notes: (channel, start in ticks, length in ticks, midi key, velocity 0..127[, pan -64..64])"""
        s.pats.append((name,sorted(notes,key=lambda n:(n[1],n[0])))); return len(s.pats)
    def place(s,pat,bar,bars,track=None): s.pl.append((int(round(bar*s.beats*PPQ)),pat,int(round(bars*s.beats*PPQ)),track if track is not None else pat))
    def save(s,path):
        ev=[]
        for i,v in HEAD:
            if i==199: v=b'26.1.99.5822\0'
            if i==159: v=5822
            if i==9: v=1 # song mode, not pattern mode
            if i==156: v=int(round(s.bpm*1000))
            if i==194: v=u16(s.title)
            if i==206: v=u16(s.genre)
            if i==207: v=u16('Tank Flippers')
            if i==17: v=s.beats
            ev.append((i,v))
        k=next(k for k,(i,v) in enumerate(ev) if i==226); pe=[]
        for n,(nm,notes) in enumerate(s.pats,1):
            b=b''.join(struct.pack('<IHHIHHBBBBBBBB',int(t[1]),0x4000,t[0],int(max(1,t[2])),int(t[3]),0,120,0,64,0,64+(int(t[5]) if len(t)>5 else 0),max(1,min(127,int(t[4]))),128,128) for t in notes)
            pe+=[(65,n),(224,b)]
        ev[k:k]=pe
        for n,(nm,_) in enumerate(s.pats,1): ev+=[(65,n),(193,u16(nm))]
        for c in s.ch:
            for i,v in (SAMPLER if 'smp' in c else PLUG):
                if i==64: v=c['id']
                elif i==203: v=u16(c['name'])
                elif i==104: v=c['ins']
                elif i==22: v=c['ins']
                elif i==219:
                    o=list(struct.unpack('<IIiIII',v)); o[0]=6400+int(64*c['pan']); o[1]=int(10000*min(1.28,c['vol']))
                    o[2]=int(c['pitch']); v=struct.pack('<IIiIII',*o)
                elif i==196: v=u16(c['smp'])
                elif i==201 and 'plug' in c: v=u16(c['plug'])
                elif i==212 and 'plug' in c: v=c['wr'] if len(c['wr'])==52 else v
                elif i==213 and 'plug' in c: v=c['st']
                ev.append((i,v))
        tail=copy.copy(TAIL); out=[]; ins=-1
        byins={}
        for c in s.ch: byins.setdefault(c['ins'],c)
        slot=0
        for i,v in tail:
            if i==233:
                b=b''
                for uid,(pos,pat,ln,tr) in enumerate(sorted(s.pl),3):
                    b+=struct.pack('<IHHIHH',pos,20480,20480+pat,ln,499-tr,0)+bytes.fromhex('7800400040648080')+struct.pack('<ii',0,ln)+struct.pack('<I',uid)+_ITEM[36:]
                v=b; assert len(b)==88*len(s.pl)
            if i==236: ins+=1; slot=0; 
            if i==98:
                fx=s.fx.get(ins,[])
                # effects of an insert go in front of its slot markers
                if slot<len(fx):
                    nm,wr,st=fx[slot]; w=bytearray(wr[:52].ljust(52,b'\0')); struct.pack_into('<II',w,0,ins,slot)
                    out+=[(201,u16(nm)),(212,bytes(w)),(155,0),(128,5656904),(41,0),(213,st)]
                slot+=1
            if i==225: v=s._params(v,byins)
            if i==204 : pass
            out.append((i,v))
        ev+=out
        flp.write(path,(0,len(s.ch),PPQ),ev)
    def _params(s,v,byins):
        o=[]
        for a in range(0,len(v),12):
            z,pid,f1,cd,val=struct.unpack('<IBBHi',v[a:a+12])
            if cd>=0x7000 and f1 in(31,32):
                n=(cd-0x7000)>>6 if cd>=0x7000 else -1; c=byins.get(n)
                if c:
                    if f1==32 and pid==17: val=int(12800*c['dly'])
                    elif f1==32 and pid==18: val=int(12800*c['rev'])
                    elif c['eq'] and 208<=pid<=210: val=int(c['eq'][pid-208]*100)
            o.append(struct.pack('<IBBHi',z,pid,f1,cd,val))
        return b''.join(o)
def render(flps,fmt='wav',timeout=170):
    """FL Studio's own command line renderer (it writes next to the project file)"""
    r=[]
    for f in flps:
        f=os.path.abspath(f).replace('/','\\'); w=os.path.splitext(f)[0]+'.'+fmt
        if os.path.exists(w): os.remove(w)
        t=time.time(); p=subprocess.Popen('"'+(FL+'FL64.exe').replace('/','\\')+f'" /R /E{fmt} "{f}"')
        try: p.wait(timeout)
        except subprocess.TimeoutExpired: p.kill(); print('TIMEOUT',f)
        r.append(w); print(os.path.basename(w),'%.1f MB'%(os.path.getsize(w)/1e6) if os.path.exists(w) else 'MISSING',f'{time.time()-t:.1f}s',flush=True)
    return r
def _flexstate():
    """the state of a FLEX instrument out of one of our own projects: the preset's name and pack get written into it"""
    _,ev=flp.read(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../projects/captain_flippers_polka.flp')); nm=b''
    for i,v in ev:
        if i==201: nm=v
        if i==213 and nm.startswith(u16('FLEX')[:-2]): return v
_FX=None
def flex(name,pack='General Midi Library',base='Flute'):
    """FLEX state that loads a preset of an installed pack by name"""
    global _FX; _FX=_FX or _flexstate()
    st=bytearray(_FX); p,a=16,1041
    st[p:p+64]=pack.encode().ljust(64,b'\0'); st[a:a+64]=name.encode().ljust(64,b'\0'); return bytes(st)
def _fxsynth(s,name,preset_name,pack='General Midi Library',base='Flute',**k):
    c=dict(name=name,plug='FLEX',wr=next(v for i,v in PLUG if i==212),st=flex(preset_name,pack,base),vol=1,pan=0,rev=0,dly=0,eq=None,pitch=0,ins=None); c.update(k); return s._add(c)
Song.flex=_fxsynth
