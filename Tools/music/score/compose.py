"""Small composing kit on top of flbuild: note strings, chord symbols with voice leading, drum grids, swing, human timing,
an arranger that places patterns in the playlist and a checker for wrong notes."""
from flbuild import *
import re, random, itertools, math, json
LEVEL=json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'level.json')))
NM={'c':0,'d':2,'e':4,'f':5,'g':7,'a':9,'b':11}
def key(t):
    m=re.fullmatch(r"([a-g])([#b]?)(-?\d)",t); assert m,t
    return 12*(int(m[3])+1)+NM[m[1]]+{'#':1,'b':-1,'':0}[m[2]]
Q={'':[0,4,7],'m':[0,3,7],'7':[0,4,7,10],'maj7':[0,4,7,11],'m7':[0,3,7,10],'9':[0,4,7,10,14],'maj9':[0,4,7,11,14],'m9':[0,3,7,10,14],'13':[0,4,10,14,21],
   '7b9':[0,4,7,10,13],'7#9':[0,4,7,10,15],'m7b5':[0,3,6,10],'dim7':[0,3,6,9],'6':[0,4,7,9],'69':[0,4,7,9,14],'m6':[0,3,7,9],'sus':[0,5,7],'7sus':[0,5,7,10],
   '13sus':[0,5,10,14,21],'9sus':[0,5,7,10,14],'add9':[0,4,7,14],'maj7#11':[0,4,7,11,18],'9#11':[0,4,10,14,18],'7b13':[0,4,10,20],'m11':[0,3,7,10,14,17],'mmaj7':[0,3,7,11]}
class Chord:
    def __init__(s,t):
        m=re.fullmatch(r'([A-G])([#b]?)([^/]*)(?:/([A-G])([#b]?))?',t); assert m and m[3] in Q,t
        acc=lambda a:{'#':1,'b':-1,'':0,None:0}[a]
        s.name=t; s.root=(NM[m[1].lower()]+acc(m[2]))%12; s.iv=Q[m[3]]; s.pc=[(s.root+i)%12 for i in s.iv]
        s.bass=(NM[m[4].lower()]+acc(m[5]))%12 if m[4] else s.root; s.minor=3 in s.iv and 4 not in s.iv
def chords(t,beats=4):
    """'Dm7 G7 | Cmaj7' -> [(start beat, length, Chord)]"""
    o=[]
    for b,bar in enumerate(x.split() for x in t.split('|')):
        for i,c in enumerate(bar): o.append((b*beats+i*beats/len(bar),beats/len(bar),Chord(c)))
    return o
def mel(t,beats=4,vel=100,gate=.92,oct=0):
    """'c5:1 e5:.5 r | g5!:2' -> [(beat, length, key, velocity)]. ! accent, ? soft, ~ grace note, ' short, bars are checked"""
    o=[]; p=0
    for b,bar in enumerate(t.split('|')):
        d=1; s=0
        for w in bar.split():
            m=re.fullmatch(r"(~?)(r|[a-g][#b]?-?\d)([!?']*)(?::([\d.]+))?",w); assert m,(w,bar)
            if m[4]: d=float(m[4])
            if m[2]!='r':
                k=key(m[2])+12*oct; v=vel*(1.1 if '!' in m[3] else .8 if '?' in m[3] else 1); g=.4 if "'" in m[3] else gate
                if m[1]: o.append((b*beats+s-.09,.11,k-1,v*.75))
                o.append((b*beats+s,d*g,k,v))
            s+=d
        assert abs(s-beats)<1e-6,f'bar {b+1} has {s} beats: {bar}'
    return o
def voicings(ch,lo=52,hi=74,n=4,root=False):
    """closest moving voicing for every chord"""
    out=[]; prev=None
    for t,l,c in ch:
        iv=list(c.iv)
        if not root and len(iv)>3: iv=iv[1:]
        while len(iv)>n: iv.remove(next((x for x in iv if x in(7,)),iv[-1]))
        pcs=[(c.root+i)%12 for i in iv]; best=None
        for combo in itertools.product(*[[k for k in range(lo,hi+1) if k%12==p] for p in pcs]):
            k=sorted(combo); gaps=[b-a for a,b in zip(k,k[1:])]
            if not gaps or min(gaps)<1 or k[-1]-k[0]>17: continue
            cost=abs(sum(k)/len(k)-(lo+hi)/2)*.35+(k[-1]-k[0])*.12+4*sum(g==1 for g in gaps)+(6 if gaps[-1]==1 else 0)+(3 if gaps[0]<3 and k[0]<55 else 0)
            if prev: cost+=sum(min(abs(x-y) for y in prev) for x in k)+abs(k[-1]-prev[-1])*.5
            if best is None or cost<best[0]: best=(cost,k)
        prev=best[1]; out.append((t,l,prev,c))
    return out
def comp(ch,rhythm,vel=88,strum=0,step=.25,lo=52,hi=74,n=4,gate=.9,root=False,top=0):
    """chord rhythm: x hit, X accent, o soft, - hold, . rest (one char per step, repeats)"""
    o=[]; V=voicings(ch,lo,hi,n,root); end=V[-1][0]+V[-1][1]; T=int(round(end/step)); up=0
    for i in range(T):
        r=rhythm[i%len(rhythm)]
        if r not in 'xXo': continue
        j=i+1
        while j<T and rhythm[j%len(rhythm)]=='-': j+=1
        t=i*step; k=next(v[2] for v in reversed(V) if v[0]<=t+1e-6+(.5 if r in 'xX' and 0 else 0)); L=(j-i)*step*gate
        ks=k if not up%2 or not strum else k[::-1]; up+=1
        for a,x in enumerate(ks): o.append((t+a*strum,max(.06,L-a*strum),x,vel*{'x':1,'X':1.12,'o':.78}[r]+(top if x==k[-1] else 0)))
    return o
def drums(rows,step=.25,rep=1):
    """{'kick':(36,'x...x...'),..} X 116 x 100 o 78 g 46"""
    V={'X':116,'x':100,'o':78,'g':48}; o=[]
    n=max(len(s.replace(' ','')) for _,s in rows.values())
    for k,s in rows.values():
        s=s.replace(' ','')
        for i in range(n*rep):
            c=s[i%len(s)]
            if c in V: o.append((i*step,step*1.6,k,V[c]))
    return o
def bassline(ch,pat,lo=28,hi=43,vel=100,gate=.9,beats=4):
    """pattern per chord: 'R:1 5:.5 8:.5 a:1' R root, 3 5 6 7 chord steps, 8 octave, a/A chromatic step into the next root from below/above, r rest"""
    o=[]; N=len(ch); prev=None
    for i,(t,l,c) in enumerate(ch):
        p=pat[i%len(pat)] if isinstance(pat,list) else pat; s=0; d=1
        base=lo+((c.bass-lo)%12); 
        if base>hi-7: base-=12 if base-12>=lo-4 else 0
        nx=ch[(i+1)%N][2]; nb=lo+((nx.bass-lo)%12)
        if nb>hi-7: nb-=12 if nb-12>=lo-4 else 0
        third=next((x for x in c.iv if x in(3,4,5)),4); fifth=next((x for x in c.iv if x in(6,7,8)),7); sev=next((x for x in c.iv if x in(9,10,11)),10 if c.minor else 9)
        for w in p.split():
            m=re.fullmatch(r"([R35678aArx])([!?']*)(?::([\d.]+))?",w); assert m,w
            if m[3]: d=float(m[3])
            if s>=l-1e-6: break
            if m[1]!='r':
                k={'R':base,'3':base+third,'5':base+fifth,'6':base+9,'7':base+sev,'8':base+12,'a':nb-1,'A':nb+1,'x':base}[m[1]]
                if m[1]=='5' and base+fifth>hi: k-=12
                o.append((t+s,min(d,l-s)*(.4 if "'" in m[2] else gate),k,vel*(1.1 if '!' in m[2] else .75 if '?' in m[2] else 1)))
            s+=d
    return o
def walk(ch,lo=30,hi=48,vel=96,seed=3):
    """walking bass: chord tone on the strong beats, steps between, chromatic approach"""
    rd=random.Random(seed); o=[]; pos=None; N=len(ch)
    for i,(t,l,c) in enumerate(ch):
        n=int(round(l)); nx=ch[(i+1)%N][2]
        near=lambda pc,ref:min((k for k in range(lo,hi+1) if k%12==pc),key=lambda k:abs(k-ref))
        k=near(c.bass,pos if pos is not None else 36); target=near(nx.bass,k); line=[k]
        for b in range(1,n):
            if b==n-1: line.append(target+(1 if line[-1]>target else -1) if target!=line[-1] else target+rd.choice((-2,-1)))
            else:
                opts=[x for x in range(lo,hi+1) if x%12 in c.pc[:4] and 0<abs(x-line[-1])<=7]
                goal=k+(target-k)*b/n+(5 if b==1 else 3)*(1 if k<40 else -1); line.append(min(opts,key=lambda x:abs(x-goal)+rd.random()*2))
        for b,x in enumerate(line): o.append((t+b,.86,x,vel*(1 if b%2==0 else .95)))
        pos=line[-1]
    return o
def arp(ch,pat,step=.25,lo=60,hi=84,vel=84,gate=1.4,n=4):
    """broken chords: digits pick the voice of the voicing (0 lowest), + an octave up, . rest"""
    V=voicings(ch,lo,hi,n); end=V[-1][0]+V[-1][1]; o=[]; pat=re.findall(r'[0-9]\+?|\.',pat)
    for i in range(int(round(end/step))):
        w=pat[i%len(pat)]
        if w=='.': continue
        t=i*step; k=next(v[2] for v in reversed(V) if v[0]<=t+1e-6); d=int(w[0]); x=k[d%len(k)]+12*(d//len(k))+(12 if '+' in w else 0); o.append((t,step*gate,x,vel*(1.06 if i%4==0 else .94)))
    return o
def pad(ch,lo=55,hi=76,vel=80,n=4,gate=.98): return [(t,l*gate,k,vel) for t,l,v,_ in voicings(ch,lo,hi,n) for k in v]
def under(m,scale,steps=2,vel=.85):
    """second voice: so many scale steps below (or above) the tune"""
    o=[]
    for t,l,k,v in m:
        if l<.12: continue
        s=sorted({12*q+p for q in range(12) for p in scale}|{k}); i=s.index(k); x=s[i-steps]
        if k%12 not in scale: x=k-3
        o.append((t,l,x,v*vel))
    return o
def tr(n,semi,vel=1): return [(t,l,k+semi,v*vel) for t,l,k,v in n]
def shift(n,b): return [(t+b,l,k,v) for t,l,k,v in n]
def scale(root,mode='major'):
    M={'major':[0,2,4,5,7,9,11],'minor':[0,2,3,5,7,8,10],'dorian':[0,2,3,5,7,9,10],'mixo':[0,2,4,5,7,9,10],'harm':[0,2,3,5,7,8,11]}[mode]
    r=NM[root[0]]+(1 if '#' in root else -1 if root.endswith('b') and len(root)>1 else 0); return [(r+i)%12 for i in M]
def check(name,m,ch,beats=4):
    """long notes on the beat that rub a semitone above a chord tone"""
    bad=[]
    for t,l,k,v in m:
        c=next((c for a,b,c in reversed(ch) if a<=t+1e-6),None)
        if c and l>=.45 and (t%1<.01 or l>=.9) and k%12 not in c.pc and (k-1)%12 in c.pc: bad.append(f'bar {int(t//beats)+1} beat {t%beats+1:.1f} key {k} over {c.name}')
    if bad: print('   CHECK',name,bad)
TRIM=-3.5
def knob(db):
    """channel knob position for a gain in dB (0 dB = 1.0)"""
    a=min(1,10**(db/20)*.505); return 1.28*math.log(16.3*a+1)/math.log(17.3)
def gain(v): return 20*math.log10(max(1e-5,(17.3**(v/1.28)-1)/16.3/.505))
# some library instruments are a little out of tune: put them right (cents)
TUNE={'Accordion 1':8,'Acoustic Bass 1':10,'Banjo':9,'Brass Section 1':-8,'Brass Section 2':-8,'Clarinet 2':6,'Cowbell':-13,'Electric 60s Guitar':29,'Electric Finger Bass':-13,'Electric Muted Guitar':16,'Electric Pick Bass':-19,'Kalimba':17,
      'Nylon Guitar':-6,'Organ 3':-8,'Pan Flute':-11,'Pizzcato Strings':14,'Saw Wave':17,'Solo Vox':16,'Synth Strings 2':8,'Trombone':-6,'Voice Oohs':-10,'Xylophone':-10}
class Arr(Song):
    def __init__(s,title,bpm,genre,beats=4,swing8=.5,swing16=.5,seed=1):
        super().__init__(title,bpm,genre); s.beats=beats; s.sw8,s.sw16=swing8,swing16; s.rd=random.Random(seed); s.parts={}; s.end=0
    def inst(s,part,preset,db=-24,pack='General Midi Library',ref=None,**k):
        """channel with a library instrument, set to a loudness"""
        g=db-(ref if ref is not None else LEVEL[preset]); a=min(1,10**(g/20)*.505); x=math.log(16.3*a+1)/math.log(17.3); k.setdefault('pitch',TUNE.get(preset,0)); c=s.flex(part,preset,pack,vol=1.28*x,**k); s.parts[part]=c; s.ch[c]['db']=db
        if g>6: print('   quiet:',part,preset,f'needs {g:.0f} dB')
        return c
    def kit(s,part,name,vol=1.0,**k): s.parts[part]=s.synth(part,FL+'Data/Patches/Packs/Drums/Kits/'+name+'.fst',vol=vol,**k)
    def smp(s,part,rel,vol=1.0,**k): s.parts[part]=s.sample(part,rel,vol,**k)
    def save(s,path):
        keep=[c['vol'] for c in s.ch]
        for c in s.ch: c['vol']=knob(gain(c['vol'])+TRIM)
        super().save(path)
        for c,v in zip(s.ch,keep): c['vol']=v
    def sw(s,t):
        def f(t,u,r):
            if r==.5: return t
            b=math.floor(t/u+1e-6); x=t/u-b; return (b+(x*2*r if x<.5 else r+(x-.5)*2*(1-r)))*u
        return f(f(t,1,s.sw8),.5,s.sw16)
    def put(s,part,name,notes,bars,*at,loose=1.0):
        c=s.parts[part]; o=[]; L=bars*s.beats
        for t,l,k,v in notes:
            if t>=L-1e-6: continue
            a=s.sw(max(0,t)); b=s.sw(t+l); q=max(0,a*PPQ+s.rd.gauss(0,1.0)*loose*(1 if t>.01 else .3))
            o.append((c,int(round(q)),max(3,int(round((b-a)*PPQ))),max(0,min(127,k)),max(1,min(127,v+s.rd.gauss(0,3)*loose))))
        p=s.pattern(f'{part} - {name}',o); tr_=list(s.parts).index(part)+1
        for b in at: s.place(p,b,bars,tr_); s.end=max(s.end,b+bars)
def bubbles(bars,n,seed=1,beats=4,lo=70,hi=88):
    """blub! a very quick run up on a sine wave"""
    rd=random.Random(seed); o=[]
    for t in sorted(rd.sample(range(bars*beats*4),n)):
        k=rd.randint(lo,hi); st=rd.choice((2,3,3,4)); v=rd.randint(72,104)
        for i in range(rd.choice((4,5,6))): o.append((t*.25+i*.036,.04,k+i*st,v-i*5))
    return o
def master(s,preset_path='Fruity Limiter/Default.fst'): s.fx[0]=[preset(EFF+preset_path)]
