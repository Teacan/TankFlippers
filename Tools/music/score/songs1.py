from compose import *
FUNK,JAZZ,ROCK='HQ Funk Kit','HQ Jazz Kit','HQ Rock Kit'
MA='Drums (ModeAudio)/'
def funk():
    s=Arr('Scrub the Funk',104,'Funk',swing16=.56,seed=11); master(s)
    s.kit('Drums',FUNK,1.06,rev=.1); s.inst('Bass','Electric Finger Bass',-18); s.inst('Clav','Clavi',-25,pan=-22); s.inst('Sax','Tenor Sax',-21,rev=.25)
    s.inst('Brass','Brass Section 1',-19,pan=14,rev=.25); s.inst('Organ','Organ 3',-31,pan=24,rev=.2); s.inst('Guitar','Electric Muted Guitar',-28,pan=36); s.inst('Cowbell','Cowbell',-31,pan=-30); s.inst('Whistle','Whistle',-26,rev=.4)
    A=chords('Em9 | A13 | Em9 | A13 | Em9 | A13 | Cmaj9 | B7#9'); B=chords('Cmaj9 | D13 | Em9 | Em9 | Am9 | B7#9 | Em9 | A13')
    riff='e2!:.5 r:.25 e2:.25 r:.5 g2:.25 a2:.25 r:.5 e3!:.25 d3:.25 r:.25 b2:.25 d3:.5 | e2!:.5 r:.25 e2:.25 r:.5 g2:.25 a2:.25 bb2:.25 a2:.25 g2:.5 r:.25 e2:.25 d2:.25 d#2:.25'
    end='c2!:.5 r:.25 c2:.25 r:.5 e2:.25 g2:.25 r:.5 c3!:.25 b2:.25 r:.25 g2:.25 c3:.5 | b1!:.5 r:.25 b1:.25 r:.5 d#2:.25 f#2:.25 b2:.25 a2:.25 f#2:.5 r:.25 b1:.25 d2:.25 d#2:.25'
    ba=mel(riff+'|'+riff+'|'+riff+'|'+end,gate=.85)
    bb=mel('c2!:.75 c3:.25 r:.5 g2:.5 c2:.5 e2:.25 g2:.25 a2:.5 b2:.5 | d2!:.75 d3:.25 r:.5 a2:.5 d2:.5 f#2:.25 a2:.25 b2:.5 d#2:.5 | e2!:.5 r:.25 e2:.25 r:.5 b2:.5 e3:.5 d3:.25 b2:.25 a2:.5 g2:.5 | e2!:.5 r:.25 e2:.25 r:.5 g2:.5 bb2:.25 a2:.25 g2:.5 e2:.5 g#2:.5 | a2!:.75 a2:.25 r:.5 e2:.5 g2:.5 a2:.25 c3:.25 b2:.5 a2:.5 | b2!:.75 b2:.25 r:.5 f#2:.5 a2:.5 b2:.25 a2:.25 f#2:.5 d#2:.5 |'+riff,gate=.85)
    beat=drums({'k':(36,'X..x..x...x..x..  X..x..x.x.x.....'),'s':(38,'....X..g.g..X..g  ....X..g.g..X.gg'),'h':(42,'x.oxx.oxx.oxx.o.  x.oxx.oxx.oxx.ox'),'o':(46,'..............x.  ................')})
    fill=drums({'k':(36,'X..x..x.x.......'),'s':(38,'....X..g..xxX.xx'),'t':(45,'............x...'),'f':(43,'..............x.'),'h':(42,'x.oxx.ox........')})
    beat2=drums({'k':(36,'X..x..x...x..x..  X..x..x.x.x.....'),'s':(38,'....X..g.g..X..g  ....X..g.g..X.gg'),'r':(51,'x...x.x.x...x.x.'),'h':(44,'....x.......x...')})
    cr=drums({'c':(49,'X...............')})
    clav=comp(A,'x.xo..x..ox..xo.',84,lo=55,hi=72,n=3,gate=.55); clavB=comp(B,'x..x..x...x.x...',84,lo=55,hi=72,n=3,gate=.7)
    tune=mel('r:1 b4:.5 d5:.25 e5!:.75 r:.5 d5:.25 e5:.25 g5:.5 | e5:.5 d5:.25 b4:.25 a4:.5 bb4:.25 b4:.75 r:1.5 | r:1 b4:.5 d5:.25 e5!:.75 r:.5 g5:.25 a5:.25 b5!:.5 | a5:.5 g5:.25 e5:.25 d5:.5 ~e5:1.25 r:1.25 |'
             'r:1 b4:.5 d5:.25 e5!:.75 r:.5 d5:.25 e5:.25 g5:.5 | e5:.5 d5:.25 b4:.25 a4:.5 bb4:.25 b4:.75 r:1.5 | b5!:.75 a5:.25 g5:.5 a5:.25 g5:.25 e5:.5 d5:.5 b4:1 | d5:.25 ~d#5:1.25 r:2.5')
    hook=mel("b4!:.75 d5:.75 e5:1 r:.5 d5':.5 e5':.5 | f#5!:.75 e5:.75 d5:.5 b4:1 r:1 | r:.5 g5!:.5 r:.25 f#5:.25 e5:.5 d5:.5 b4:.5 d5:1 | e5!:1.5 r:2.5 | c5!:.75 e5:.75 g5:1 r:.5 e5':.5 g5':.5 | a5!:.75 f#5:.75 d#5:.5 b4:1 r:1 | r:.5 d5:.5 e5:.5 g5:.5 a5!:.5 bb5:.25 a5:.25 g5:.5 e5:.5 | f#5:.5 e5:.5 c#5:1 r:2")
    em=scale('e','dorian'); check('funk A',tune,A); check('funk B',hook,B)
    stab=[n for t,k in((7,A),(15,A),(23,A)) for n in comp(chords('A13' ),'x.x.............',96,lo=57,hi=76,gate=.6) for n in [(n[0]+t-7+4+2.5,n[1],n[2],n[3])]]
    solo=mel('r:.5 e5:.25 g5:.25 a5:.5 g5:.25 e5:.25 r:.5 d5:.25 e5:.25 g5:.5 b5:.5 | a5:.75 f#5:.25 e5:.5 d5:.5 r:.5 b4:.25 d5:.25 e5:.5 f#5:.5 | g5!:1 r:.25 b5:.25 a5:.25 g5:.25 e5:.5 d5:.25 b4:.25 d5:.5 e5:.5 | r:1 e6!:.5 d6:.25 b5:.25 a5:.5 g5:.25 e5:.25 g5:1 |'
             'e5:.25 g5:.25 a5:.25 c6:.25 b5:.5 g5:.5 e5:.5 c5:.5 a4:.5 b4:.5 | d#5:.5 f#5:.5 a5:.5 c6:.25 b5:.25 a5:.5 f#5:.5 d#5:.5 b4:.5 | e5!:.5 r:.25 e5:.25 g5:.5 a5:.25 bb5:.25 b5:.5 a5:.25 g5:.25 e5:.5 d5:.5 | e5!:1.5 r:2.5')
    s.put('Drums','Beat',beat,2,0,2,*range(4,10,2),*range(12,18,2),*range(28,34,2),*range(56,62,2)); s.put('Drums','Beat + Fill',beat[:]+[],1,10,18,34,62); s.put('Drums','Fill',fill,1,11,19,27,35,39,47,55,63)
    s.put('Drums','Ride beat',beat2,2,*range(20,26,2),*range(40,46,2),*range(48,54,2)); s.put('Drums','Ride beat 1',beat2,1,26,46,54); s.put('Drums','Crash',cr,1,4,12,20,28,40,48,56,64)
    s.put('Drums','Break',drums({'k':(36,'X.....x...x.....'),'s':(38,'....X..g.g..X..g'),'h':(42,'x.x.x.x.x.x.x.x.')}),1,36,37,38)
    s.put('Bass','Riff',ba[:],8,4,12,28,56); s.put('Bass','Riff intro',mel(riff,gate=.85),2,0,2); s.put('Bass','Chorus',bb,8,20,40,48); s.put('Bass','Last note',mel('e2!:1 r:3'),1,64)
    s.put('Clav','Verse',clav,8,4,12,28,56); s.put('Clav','Intro',clav,2,2,36,38); s.put('Clav','Chorus',clavB,8,20,40,48)
    s.put('Sax','Tune',tune,8,4,12,28,56); s.put('Sax','Chorus under',under(hook,em,2),8,48)
    s.put('Brass','Answers',[(t,l,k,v) for b in(1,3,5) for t,l,k,v in [(b*4+2.5,.3,x,80) for x in(67,71,74,78)]+[(b*4+3,.7,x,86) for x in(66,71,73,76)]],8,12,28,56)
    s.put('Brass','Hook',hook+under(hook,em,2),8,20,48); s.put('Brass','Ending',[(0,.8,x,115) for x in(62,66,67,71,76)],1,64)
    s.put('Organ','Pad',pad(A,55,74,82),8,12,28,56); s.put('Organ','Pad chorus',pad(B,55,74,82),8,20,48); s.put('Organ','Solo',tr(solo,0,.0+1),8,40)
    s.ch[s.parts['Organ']]['vol']*=1.02
    s.put('Guitar','Chicken picking',[(b*4+x*.25,.14,k,v) for b in range(8) for x,k,v in((2,64,88),(3,67,96),(6,64,80),(7,67,88),(10,71,96),(11,69,84),(14,67,90),(15,64,80))],8,12,20,28,48,56)
    s.inst('Bubbles','Sine Wave',-27,rev=.35,pan=-10); s.put('Bubbles','Blub',bubbles(4,11,3),4,36); s.put('Bubbles','Blub 2',bubbles(8,7,5),8,20,48)
    s.put('Cowbell','Quarter',[(b,.2,67,100 if b%2==0 else 84) for b in range(4)],1,*range(36,40),*range(48,56)); s.put('Whistle','Fweeep',mel('r:1 e5:.25 g5:.25 b5:.5 r:.5 b5:.25 a5:.25 g5:.5 e5:.5 | r:1 e5:.25 g5:.25 a5:.5 r:.5 bb5:.25 a5:.25 g5:.5 e5:.5'),2,36,38)
    return s
def lofi():
    s=Arr('Lazy Goldfish',78,'Lofi',swing16=.61,seed=5); master(s)
    s.kit('Drums',JAZZ,.98,eq=(1,0,-3),rev=.1); s.inst('Bass','Acoustic Bass 1',-19.5); s.inst('Rhodes','Detuned EP 1',-26,rev=.25,eq=(0,0,-6)); s.inst('Vibes','Vibraphone',-23,rev=.45,pan=10); s.inst('Flute','Flute',-22.5,rev=.5,pan=-8)
    s.inst('Guitar','Jazz Guitar',-27,rev=.3,pan=-28); s.inst('Kalimba','Kalimba',-27,rev=.5,pan=30); s.inst('Pad','Warm Pad',-32,rev=.4)
    s.fx[s.ch[s.parts['Rhodes']]['ins']]=[preset(EFF+'Vintage Chorus/Juno 6 Mode I.fst')]
    A=chords('Fmaj9 | Em7b5 A7b9 | Dm9 | Cm9 F13 | Bbmaj9 | Am7 D7b9 | Gm9 | C13sus C7b9'); B=chords('Bbmaj9 | C9 | Am7 | Dm9 | Gm9 | A7b13 | Dm9 | G13 C13sus')
    tune=mel('r:.5 a4:.5 c5:.5 e5!:1 d5:.5 c5:1 | bb4:.75 a4:.25 g4:1 c#5:.5 e5:.5 g5:.5 f5:.5 | e5!:1.5 d5:.5 a4:2 | r:.5 eb5:.5 d5:.5 c5:.5 a4:1 g4:1 | r:.5 f4:.5 a4:.5 c5!:1 d5:.5 a4:1 | g4:.75 a4:.25 c5:1 eb5:.5 c5:.5 a4:.5 f#4:.5 | a4:1.5 bb4:.5 d5!:2 | r:.5 d5:.5 c5:.5 a4:.5 bb4:1 g4:1')
    tune2=mel('r:.5 a4:.5 c5:.5 e5!:.5 f5:.25 e5:.25 d5:.5 c5:1 | bb4:.75 a4:.25 g4:1 c#5:.5 e5:.5 bb5:.5 a5:.5 | g5!:.5 f5:.5 e5:.5 d5:.5 a4:2 | r:.5 g5:.5 eb5:.5 d5:.5 c5:.5 a4:.5 d5:1 | r:.5 c5:.5 d5:.5 f5!:1 a5:.5 f5:1 | e5:.75 c5:.25 g4:1 a4:.5 c5:.5 eb5:.5 f#5:.5 | a5!:1.5 f5:.5 d5:2 | r:.5 bb4:.5 d5:.5 f5:.5 e5:1 db5:1')
    fl=mel('f5!:1.5 d5:.5 c5:1 a4:1 | bb4:.5 c5:.5 e5:1 g5:1.5 r:.5 | e5:1.5 c5:.5 a4:1 g4:1 | a4:1 c5:.5 e5:.5 f5!:1.5 r:.5 | bb5!:1.5 a5:.5 f5:1 d5:1 | c#5:.5 e5:.5 g5:1 f5:1.5 r:.5 | e5:1 f5:.5 e5:.5 a4:1.5 c5:.5 | b4:1 d5:1 bb4:1 r:1')
    for n,m,c in(('lofi A',tune,A),('lofi A2',tune2,A),('lofi B',fl,B)): check(n,m,c)
    beat=drums({'k':(36,'x.....x...x.....  x..o..x...x....o'),'s':(38,'....x.......x..g  ....x..g....x...'),'h':(42,'o.xoo.xoo.xoo.xo  o.xoo.xoo.xoo.x.'),'o':(46,'................  ..............o.')})
    fill=drums({'k':(36,'x.....x...x.....'),'s':(38,'....x..g..g.x.gg'),'h':(42,'o.xoo.xo........'),'t':(45,'...........o..o.')})
    bas=bassline(A,['R!:1.25 R?:.25 5:.5 8:1 r:.5 a:.5','R!:1.5 a:.5','R!:1.25 R?:.25 5:.5 7:.75 5:.25 a:1','R!:1.5 a:.5','R!:1.25 R?:.25 5:.5 8:1 r:.5 a:.5','R!:1.5 a:.5','R!:1.25 R?:.25 5:.5 8:1 5:.5 a:.5','R!:1.5 a:.5'],29,45)
    bas=bassline(A,'R!:1.25 R?:.25 5:.5 8:1 r:.5 a:.5',29,45); basB=bassline(B,'R!:1.25 R?:.25 5:.5 8:1 5:.5 a:.5',29,45)
    s.put('Rhodes','Verse',comp(A,'x--.....x-o-.---' .replace('.---','x---'),82,.012,lo=53,hi=71,gate=.98),8,4,12,28); s.put('Rhodes','Bridge',comp(B,'x-----x-..x-----',82,.012,lo=53,hi=71,gate=.98),8,20); s.put('Rhodes','Intro',comp(A,'x-------x-------',98,.02,lo=53,hi=71,gate=.99),4,0,36)
    s.put('Bass','Verse',bas,8,4,12,28); s.put('Bass','Bridge',basB,8,20); s.put('Bass','Outro',bassline(A,'R!:4 ',29,45),4,36)
    s.put('Vibes','Tune',tune,8,4,28); s.put('Vibes','Tune 2',tune2,8,12); s.put('Vibes','Outro',mel('r:.5 a4:.5 c5:.5 e5!:1 d5:.5 c5:1 | bb4:.75 a4:.25 g4:1 r:2 | r:4 | r:4'),4,36)
    s.put('Flute','Bridge',fl,8,20); s.put('Flute','Under',under(tune,scale('f'),2,.9),8,28)
    s.put('Guitar','Chops',comp(A,'....x.......x...',80,.01,lo=57,hi=74,n=3,gate=.6),8,12,28); s.put('Guitar','Chops bridge',comp(B,'....x.......x...',80,.01,lo=57,hi=74,n=3,gate=.6),8,20)
    s.put('Kalimba','Bubbles',arp(A,'.0.2.1.3..2.3+..',.25,72,89,80),8,12,28); s.inst('Rain','Rain',-37); s.put('Rain','Rain',[(0,16,60,100),(0,16,67,90)],4,*range(0,40,4)); s.inst('Bubbles','Sine Wave',-31,rev=.5,pan=22); s.put('Bubbles','Blub',bubbles(8,6,9),8,0,12,28); s.put('Kalimba','Intro',arp(A,'0.1.2.3.2...1...',.25,72,89,98),4,0,36); s.put('Pad','Bridge',pad(B,55,74,90),8,20); s.put('Pad','Verse',pad(A,55,74,82),8,28)
    s.put('Drums','Beat',beat,2,4,6,8,12,14,16,20,22,24,28,30,32); s.put('Drums','Beat 1',beat,1,10,18,26,34); s.put('Drums','Fill',fill,1,11,19,27,35); s.put('Drums','Pickup',drums({'s':(38,'............g.ox'),'k':(36,'................')}),1,3); s.put('Drums','Hats',drums({'h':(42,'o.xoo.xoo.xoo.xo')}),1,2,3)
    return s
def bossa():
    s=Arr('Algae Bossa',134,'Bossa Nova',seed=8); master(s)
    s.kit('Drums',JAZZ,.92,rev=.15); s.inst('Bass','Acoustic Bass 1',-18.5); s.inst('Guitar','Nylon Guitar',-23.5,pan=-16,rev=.15); s.inst('Flute','Flute',-23.5,rev=.4,pan=8); s.inst('Whistle','Whistle',-22,rev=.4); s.inst('Vibes','Vibraphone',-25,rev=.35,pan=26)
    s.inst('Strings','Strings 2',-32,rev=.4); s.smp('Shaker',MA+'Shakers/Attack Shaker 03.wv',.42,pan=34); s.inst('Sax','Soprano Sax',-23,rev=.35,pan=-6)
    A=chords('Gmaj9 | Gmaj9 | F#m7 | B7b9 | Em9 | A13 | Dmaj9 | D13sus D7b9 | Gmaj9 | Gm6 | F#m7 | Fdim7 | Em9 | A13 | Dmaj9 | A13sus'); B=chords('Cmaj9 | Cmaj9 | Bm7 | E7b9 | Am9 | D13 | Gmaj9 | A13')
    tune=mel('r:.5 f#5!:1 a5:.5 f#5:.5 d5:1.5 | d5:.5 b4:1 d5:2.5 | r:.5 e5!:1 f#5:.5 e5:.5 c#5:1.5 | a4:.5 c5:1 b4:2.5 | r:.5 b4:1 d5:.5 f#5!:.5 g5:1.5 | f#5:.5 e5:1 c#5:.5 b4:2 | a4:.5 c#5:1 e5:.5 a5!:2 | r:1 g5:.5 f#5:.5 eb5:.5 d5:.5 c5:1 |'
             'r:.5 f#5!:1 a5:.5 b5:.5 a5:1.5 | bb5!:.5 a5:1 g5:.5 e5:2 | r:.5 a5:1 f#5:.5 e5:.5 c#5:1.5 | d5:.5 b4:1 g#4:.5 b4:2 | r:.5 g4:.5 b4:.5 d5:.5 f#5!:1 e5:1 | c#5:.5 e5:1 g5:.5 f#5:2 | e5:.5 d5:.5 a4:3 | r:4',gate=.95)
    mid=mel('e5!:1.5 d5:.5 b4:1 g4:1 | r:.5 e5:.5 d5:.5 b4:.5 e5:2 | d5!:1.5 a4:.5 f#4:1 a4:1 | r:.5 g#4:.5 b4:.5 d5:.5 f5:1 e5:1 | c5!:1.5 b4:.5 g4:1 e4:1 | f#4:.5 a4:.5 b4:.5 e5:.5 d5:2 | b4:.5 d5:.5 f#5:.5 a5:.5 g5!:1.5 f#5:.5 | e5:.5 c#5:.5 b4:.5 c#5:.5 a4:2',gate=.95)
    solo=mel('r:.5 d5:.5 f#5:.5 a5:.5 b5!:.5 a5:.5 f#5:.5 d5:.5 | e5:1 r:.5 b4:.5 d5:.5 e5:.5 f#5:.5 a5:.5 | g#5:.5 a5:1 e5:.5 c#5:.5 e5:.5 f#5:1 | r:.5 a5:.5 c6!:.5 b5:.5 a5:.5 f#5:.5 d#5:.5 b4:.5 | d5:1.5 f#5:.5 g5:1 b5:1 | a5:.5 f#5:.5 e5:.5 c#5:.5 b4:.5 c#5:.5 e5:1 | r:.5 f#5:.5 a5:.5 c#6!:1 a5:.5 f#5:.5 e5:.5 | d5:.5 e5:.5 g5:.5 f#5:.5 eb5:.5 c5:.5 a4:1 |'
             'b4:1 r:.5 d5:.5 f#5:.5 a5:.5 d6!:1 | r:.5 bb5:.5 g5:.5 e5:.5 d5:.5 e5:.5 g5:1 | a5:1.5 e5:.5 f#5:1 c#5:1 | r:.5 d5:.5 f5:.5 g#5:.5 b5!:1 g#5:1 | g5:.5 f#5:.5 e5:.5 d5:.5 b4:1 d5:1 | c#5:.5 e5:.5 g5:.5 b5:.5 a5!:1.5 f#5:.5 | e5:1 c#5:.5 e5:.5 a5:2 | r:4')
    for n,m,c in(('bossa A',tune,A),('bossa B',mid,B),('bossa solo',solo,A)): check(n,m,c)
    gt='x..x..x..x..x...' ; g8='x.xx..x.x..xx.x.'
    G=lambda c:comp(c,'x..x.x..x.x..x..'[:16],84,.008,step=.5,lo=55,hi=71,n=3,gate=.75)
    basA=bassline(A,'R!:1.5 R?:.5 5:1.5 a?:.5',28,43); basB=bassline(B,'R!:1.5 R?:.5 5:1.5 a?:.5',28,43)
    beat=drums({'k':(36,'o..oo..oo..oo..o'),'r':(37,'x..x..x...x..x..'),'h':(42,'xoxoxoxoxoxoxoxo')},step=.5); beatB=drums({'k':(36,'o..oo..oo..oo..o'),'r':(37,'x..x..x...x..x..'),'c':(51,'x.xxx.xxx.xxx.xx'),'p':(44,'..x...x...x...x.')},step=.5)
    fill=drums({'k':(36,'o..oo..o'),'r':(37,'x..x....'),'s':(38,'.....ooo'),'h':(42,'xoxo....'),'t':(45,'......x.')},step=.5)
    sh=[(b*.5,.3,60,(104 if b%2==0 else 74)) for b in range(8)]
    s.put('Guitar','Verse',G(A),16,4,28,52); s.put('Guitar','Bridge',G(B),8,20,44); s.put('Guitar','Intro',G(chords('Gmaj9 | A13 | Dmaj9 | A13')),4,0); s.put('Guitar','Outro',G(chords('Gmaj9 | A13 | Dmaj9 | Dmaj9')),4,68)
    s.put('Bass','Verse',basA,16,4,28,52); s.put('Bass','Bridge',basB,8,20,44); s.put('Bass','Intro',bassline(chords('Gmaj9 | A13 | Dmaj9 | A13'),'R!:1.5 R?:.5 5:1.5 a?:.5',28,43),2,2); s.put('Bass','Outro',mel('g2:1.5 g2?:.5 d2:1.5 g#2?:.5 | a2:1.5 a2?:.5 e2:1.5 c#2?:.5 | d2:1.5 d2?:.5 a2:1.5 c#2?:.5 | d2!:3 r:1'),4,68)
    s.put('Flute','Tune',tune,16,4,52); s.put('Whistle','Bridge',mid,8,20,44); s.put('Sax','Solo',solo,16,28); s.put('Sax','Under',under(tune,scale('d'),2,.8),16,52)
    s.put('Vibes','Bridge',comp(B,'....x.....x.....',80,.02,step=.5,lo=60,hi=79,gate=2),8,20,44); s.put('Vibes','Verse',comp(A,'x.......x..x....',76,.02,step=.5,lo=60,hi=79,gate=1.5),16,28); s.put('Vibes','End',arp(chords('Dmaj9'),'0.1.2.3.0+......',.25,67,86,90,3),1,71)
    s.inst('Sea','Seashore',-37); s.put('Sea','Waves',[(0,15,60,100)],4,0,68)
    s.put('Strings','Bridge',pad(B,60,79,84),8,20,44); s.put('Strings','Verse',pad(A,60,79,78),16,52)
    s.put('Shaker','Eights',sh,1,*range(0,71)); s.put('Drums','Verse',beat,2,*range(2,18,2),*range(28,42,2),*range(52,66,2),68); s.put('Drums','Bridge',beatB,2,20,22,24,44,46,48); s.put('Drums','Bridge 1',beatB,1,26,50); s.put('Drums','Verse 1',beat,1,18,42,66,70); s.put('Drums','Fill',fill,1,19,27,43,51,67)
    s.put('Drums','Crash',drums({'c':(55,'o.......')},step=.5),1,20,44,52,71)
    return s
def surf():
    s=Arr("Surf 'n' Scrub",168,'Surf Rock',seed=21); master(s)
    s.kit('Drums',ROCK,1.06,rev=.18); s.inst('Bass','Electric Pick Bass',-19); s.inst('Lead','Electric 60s Guitar',-13.5,rev=.5,pan=-8); s.inst('Rhythm','Electric Guitar Clean',-27,rev=.4,pan=30); s.inst('Organ','Organ 4',-28,rev=.25,pan=-26); s.inst('Sax','Baritone Sax',-25,rev=.2,pan=16); s.inst('Whistle','Ocarina',-26,rev=.5)
    A=chords('Em | Em | D | D | C | C | B7 | B7'); B=chords('G | D | Am | Em | C | G | A7 | B7')
    a=mel('e4!:.5 e4:.5 g4:.5 a4:.5 b4!:1 b4:.5 a4:.5 | g4:.5 a4:.5 g4:.5 f#4:.5 e4:2 | d4!:.5 d4:.5 f#4:.5 g4:.5 a4!:1 a4:.5 g4:.5 | f#4:.5 g4:.5 f#4:.5 e4:.5 d4:2 | c4!:.5 c4:.5 e4:.5 f#4:.5 g4!:1 g4:.5 f#4:.5 | e4:.5 f#4:.5 g4:.5 a4:.5 b4:2 | b4!:.5 c5:.5 b4:.5 a#4:.5 b4:.5 a4:.5 g4:.5 f#4:.5 | d#4:.5 f#4:.5 b4!:1 r:2')
    b=mel('b4!:1.5 d5:.5 d5:1 b4:1 | a4:1.5 b4:.5 a4:2 | c5!:1.5 e5:.5 e5:1 c5:1 | b4:3 r:1 | g4!:.5 a4:.5 b4:.5 c5:.5 e5:2 | d5:.5 c5:.5 b4:.5 a4:.5 g4:2 | a4!:.5 b4:.5 c#5:.5 e5:.5 g5:1 e5:1 | f#5!:1 d#5:1 b4:2')
    org=mel("e5':.5 r:.5 e5':.5 g5:.5 e5:1 b4:1 | d5:.5 e5:.5 d5:.5 b4:.5 a4:.5 b4:1.5 | d5':.5 r:.5 d5':.5 f#5:.5 d5:1 a4:1 | c5:.5 d5:.5 c5:.5 a4:.5 f#4:.5 a4:1.5 | c5':.5 r:.5 c5':.5 e5:.5 g5:1 e5:1 | a5:.5 g5:.5 e5:.5 c5:.5 g4:.5 c5:1.5 | b4:.5 d#5:.5 f#5:.5 a5:.5 b5!:1 a5:1 | f#5:.5 d#5:.5 c5:.5 a4:.5 b4:2")
    check('surf A',a,A); check('surf B',b,B); check('surf organ',org,A)
    trem=lambda m:[(t+i*.25,.2,k,v*(1 if i%2==0 else .9)) for t,l,k,v in m for i in range(max(1,int(round((l/.92)/.25))))]
    beat=drums({'k':(36,'X...x.x.X...x...'),'s':(38,'..X..x....X..xx.'.replace('xx.','x..')),'h':(42,'x.x.x.x.x.x.x.x.')},step=.5); beat=drums({'k':(36,'X...X.x.'),'s':(38,'..Xx..X.'),'r':(51,'x.x.x.x.')},step=.5); hat=drums({'k':(36,'X...X.x.'),'s':(38,'..Xx..X.'),'r':(42,'xoxoxoxo')},step=.5)
    roll=drums({'s':(38,'xoxoxoxoXoXoXXXX'),'k':(36,'X...X...X...X...')}); tom=drums({'a':(48,'xxxx............'),'b':(45,'....xxxx........'),'c':(43,'........xxxx....'),'s':(38,'............XXXX'),'k':(36,'X...X...X...X...')}); cr=drums({'c':(49,'X.......')},step=.5)
    bl="R!:.5 R:.5 R:.5 5:.5 8:.5 8:.5 5:.5 R:.5"
    U=1
    def block(at,up=0,parts='BLRDO',ch=A,m=a,nm='A'):
        c=[(t,l,x) for t,l,x in ch]; T=lambda n:tr(n,up); suf=nm+(' +1' if up else '')
        if 'B' in parts: s.put('Bass',suf,T(bassline(c,bl,28,43)),8,*at)
        if 'L' in parts: s.put('Lead',suf,T(m),8,*at)
        if 'T' in parts: s.put('Lead',suf+' tremolo',T(trem(m)),8,*at)
        if 'R' in parts: s.put('Rhythm',suf,T(comp(c,'..x...x.' if nm!='B' else 'x..x..x.',88,.01,step=.5,lo=55,hi=74,n=3,gate=.6)),8,*at)
        if 'O' in parts: s.put('Organ',suf+' pad',T(pad(c,57,76,76,3)),8,*at)
    block([4,20+8]); block([12],parts='BTRO'); block([20],ch=B,m=b,nm='B',parts='BLRO')
    # break: bass, drums and a silly ocarina, then the organ takes over
    s.put('Bass','Break',bassline(A,'R!:.5 r:1 R:.5 r:.5 5:.5 8:.5 r:.5',28,43),8,36); oc=mel("r:2 b4':.5 e5':.5 g5':.5 b5':.5 | a5:.5 g5:.5 e5:1 r:2 | r:2 a4':.5 d5':.5 f#5':.5 a5':.5 | g5:.5 f#5:.5 d5:1 r:2 | r:2 g4':.5 c5':.5 e5':.5 g5':.5 | f#5:.5 e5:.5 c5:1 r:2 | b4:.5 d#5:.5 f#5:.5 a5:.5 b5:1 a5:.5 f#5:.5 | ~b5!:2 r:2"); s.put('Whistle','Ocarina',oc,8,36)
    s.put('Organ','Solo',tr(org,0,1.0),8,44); block([44],parts='BR',nm='A solo'); block([52],ch=B,m=b,nm='B2',parts='BLRO')
    block([60],1,parts='BLRO'); block([68],1,parts='BTRO')
    s.put('Lead','Intro slide',[(0,2.8,40,112)]+[(8+i*.25,.2,int(76-i*1.1),100) for i in range(32)],4,0); s.put('Lead','Ending',tr(mel('e4!:.5 e4:.5 g4:.5 a4:.5 b4!:1 b4:.5 a4:.5 | g4:.5 a4:.5 g4:.5 f#4:.5 e4!:2 | e4!:1 r:3'),1),3,76)
    s.put('Bass','Ending',tr(mel('e2!:.5 e2:.5 e2:.5 e2:.5 e2:.5 e2:.5 g2:.5 g#2:.5 | a2:.5 a2:.5 b2:.5 b2:.5 e2!:2 | e2!:1 r:3'),1),3,76); s.put('Rhythm','Ending',[(8,2,k+1,110) for k in(52,59,64,67,71)],3,76)
    s.put('Sax','Honk B',[(t,.45,k-12,v) for t,l,k,v in bassline(B,"R!':1 r:1 R:.5 R:.5 r:1",40,55)],8,20,52); s.put('Sax','Honk A',tr([(t,.45,k-12,v) for t,l,k,v in bassline(A,"R!':1 r:1 R:.5 R:.5 r:1",40,55)],1),8,60,68)
    s.inst('Sea','Seashore',-31); s.put('Sea','Waves',[(0,15,60,104)],4,0); s.inst('Bubbles','Sine Wave',-26,rev=.4,pan=14); s.put('Bubbles','Blub',bubbles(8,14,6),8,36)
    s.put('Drums','Roll in',roll,1,3); s.put('Drums','Tom intro',tom,1,1); s.put('Drums','Surf beat',beat,1,*[x for x in range(4,76) if not 36<=x<44 and x not in(11,19,27,35,51,59,67,75)],76,77); s.put('Drums','Break beat',hat,1,*range(36,43)); s.put('Drums','Tom fill',tom,1,19,35,59,75); s.put('Drums','Snare fill',roll,1,11,27,43,51,67); s.put('Drums','Crash',cr,1,0,4,12,20,28,36,44,52,60,68,78)
    return s
