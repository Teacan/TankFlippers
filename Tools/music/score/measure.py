"""reading sound files, loudness, and the last step: rendered wav -> trimmed, evenly loud ogg for the game"""
import numpy as np, subprocess, re, os
def load(p,sr=44100):
    r=subprocess.run(['ffmpeg','-v','error','-i',p,'-f','f32le','-ac','2','-ar',str(sr),'-'],capture_output=True); return np.frombuffer(r.stdout,np.float32).reshape(-1,2)
def lufs(p):
    """integrated loudness, loudness range, true peak"""
    r=subprocess.run(['ffmpeg','-hide_banner','-nostats','-i',p,'-af','ebur128=peak=true','-f','null','-'],capture_output=True,text=True,errors='replace').stderr
    r=r[r.rfind('Summary'):]; g=lambda k:float(re.search(k+r':\s+(-?[\d.]+|-inf)',r)[1]); return g('I'),g('LRA'),g('Peak')
def export(src,dst,a=0,b=None,I=-16,fade=1.2,q=5.5):
    """cut out seconds a..b, drop the silence at the end, set the loudness (LUFS), catch the peaks, write an ogg"""
    x=load(src)[int(a*44100):None if b is None else int(b*44100)]
    e=np.array([abs(x[i:i+4410]).max() for i in range(0,len(x)-4410,4410)]); end=(np.nonzero(e>.0025)[0][-1]+2)*4410; x=x[:end].copy(); f=int(fade*44100); x[-f:]*=np.linspace(1,0,f)[:,None]**1.5
    p=os.path.splitext(src)[0]+'_cut.wav'; subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar','44100','-ac','2','-i','-',p],input=x.astype('<f4').tobytes()); g=I-lufs(p)[0]
    subprocess.run(['ffmpeg','-v','error','-y','-i',p,'-af',f'volume={g:.2f}dB,alimiter=limit=0.82:attack=4:release=60:level=false','-c:a','libvorbis','-q:a',str(q),'-map_metadata','-1',dst]); os.remove(p)
    i,l,t=lufs(dst); print(f'{os.path.basename(dst):28s} {len(x)/44100:6.1f} s  {i:.1f} LUFS  range {l}  peak {t} dB  {os.path.getsize(dst)/1e6:.2f} MB',flush=True)
