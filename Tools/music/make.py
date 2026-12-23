"""The radio's songs, from the score to the game (needs FL Studio 2026, Python with numpy, ffmpeg):

  python Tools/music/make.py                        every song: score -> FL Studio project -> render -> Resources/Music
  python Tools/music/make.py scrub_the_funk         only this one
  python Tools/music/make.py --edited surf_n_scrub  you changed the project by hand in FL Studio: leave the score out of it, just
                                                    render projects/surf_n_scrub.flp and put it into the game
  python Tools/music/make.py --score                only write the projects, render nothing

FL Studio is looked for in E:/Flstudio (set FL_STUDIO elsewhere). Close it first: a second one refuses to start."""
import sys, os, shutil
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,os.path.join(HERE,'score')); os.chdir(HERE)
from songs3 import SONGS; from jingle import jingles; from flbuild import render; from measure import export
NAMES=dict(scrub_the_funk='funk',lazy_goldfish='lofi',algae_bossa='bossa',surf_n_scrub='surf',bubble_disco='disco',night_shift_shrimp='sneaky',
    captain_flippers_polka='polka',moonjelly_waltz='waltz',coral_skank='reggae',pressure_washer='synthwave',jingles=None)
GAME=os.path.join(HERE,'../../Assets/TankFlippers/Resources/Music'); OUT='out'
def main():
    a=sys.argv[1:]; names=[x for x in a if not x.startswith('-')] or list(NAMES); bad=[x for x in names if x not in NAMES]
    if bad or '-h' in a or '--help' in a: print(__doc__,'\nsongs:',', '.join(NAMES)); return
    os.makedirs(OUT,exist_ok=True)
    if '--edited' not in a:
        made=[(n,jingles() if n=='jingles' else SONGS[NAMES[n]]()) for n in names]
        for n,s in made: s.save(f'projects/{n}.flp')
    if '--score' in a: return
    for n in names: shutil.copy(f'projects/{n}.flp',f'{OUT}/{n}.flp')
    for n,w in zip(names,render([f'{OUT}/{n}.flp' for n in names])):
        if n=='jingles':
            for k in range(4): export(w,f'{GAME}/jingle_{k+1}.ogg',k*8,k*8+8,fade=.3)
        else: export(w,f'{GAME}/{n}.ogg')
if __name__=='__main__': main()
