from songs3 import *
def jingles():
    s=Arr('Flipper FM Jingles',120,'Jingle',seed=2); master(s)
    s.inst('Brass','Brass Section 1',-21,rev=.3); s.inst('Glock','Glockenspeil',-23,rev=.4,pan=20); s.inst('Accordion','Accordion 1',-23,rev=.2,pan=-14); s.inst('Bass','Electric Finger Bass',-19); s.kit('Drums',FUNK,.95,rev=.2); s.inst('Bubbles','Sine Wave',-22,rev=.3); s.inst('Whistle','Whistle',-22,rev=.4); s.inst('Steel','Steel Drums',-20,rev=.3,pan=10); s.inst('Voices','Choir Aahs',-23,rev=.4)
    blub=lambda t,k,st=3:[(t+i*.036,.04,k+i*st,104-i*5) for i in range(6)]
    # 1: brass fanfare  Flip-per F M!   (2 bars, each jingle starts on bar 0, 4, 8, 12)
    h1=mel("g4':.5 g4':.25 a4':.25 c5':.5 e5!:1.25 d5':.25 e5!:1 | r:4"); s.put('Brass','Fanfare',h1+under(h1,scale('c'),2,.95)+[(2.75,1.2,k,112) for k in(60,64,67,72,76)],2,0); s.put('Glock','Fanfare',tr(h1,12)+[(2.75,1,k,110) for k in(84,88)],2,0); s.put('Bass','Fanfare',mel("c2!':.5 r:.5 g2:.5 c3:.5 r:.25 a#2:.25 b2:.25 c2!:1.25 | r:4"),2,0)
    s.put('Drums','Fanfare',[(0,.3,36,112),(0,.6,49,96),(.5,.2,38,70),(.75,.2,38,80),(1,.2,38,112),(1.5,.2,36,104),(2,.2,38,100),(2.25,.2,45,100),(2.5,.2,43,104),(2.75,1,49,112),(2.75,.3,36,116)],2,0); s.put('Bubbles','Fanfare',blub(3.5,72)+blub(3.75,79),2,0)
    # 2: whistle and steel drums
    h2=mel("e5':.25 g5':.25 a5':.25 g5':.25 c6!:.75 a5':.25 g5!:1 r:1 | r:4"); s.put('Whistle','Ditty',h2,2,4); s.put('Steel','Ditty',under(h2,scale('c'),2,1)+[(2,1,k,104) for k in(60,64,67,74)],2,4); s.put('Bass','Ditty',mel("c2!':.5 g2':.5 f2':.5 g2':.5 c2!:1 r:1 | r:4"),2,4); s.put('Drums','Ditty',[(0,.3,36,104),(.5,.2,42,90),(1,.2,38,100),(1.5,.2,42,90),(1.75,.2,38,70),(2,.3,36,112),(2,.6,55,100)],2,4); s.put('Bubbles','Ditty',blub(2.5,70)+blub(2.75,75)+blub(3,82),2,4)
    # 3: accordion: shave and a haircut, two blubs
    s.put('Accordion','Haircut',mel("c5!':.5 g4':.25 g4':.25 a4!':.5 g4':.5 r:.5 b4!':.5 c5!':.5 r:.5 | r:4"),2,8); s.put('Bass','Haircut',mel("c2!':.5 r:.5 f2':.5 c2':.5 r:.5 g2!':.5 c2!':.5 r:.5 | r:4"),2,8); s.put('Drums','Haircut',[(0,.2,36,104),(1,.2,38,96),(2.5,.2,38,112),(3,.3,36,112),(3,.5,55,96)],2,8); s.put('Bubbles','Haircut',blub(3.5,74)+blub(3.75,81),2,8)
    # 4: dreamy choir
    s.put('Voices','Aah',[(0,1,k,104) for k in(60,64,67)]+[(1,1,k,104) for k in(62,65,69)]+[(2,1.8,k,112) for k in(64,67,71,76)],2,12); s.put('Glock','Aah',arp(chords('Cmaj9'),'0123',.25,72,91,96,1.5),1,12); s.put('Bubbles','Aah',blub(2.5,76)+blub(3.1,84),2,12); s.put('Bass','Aah',mel('c2!:3.5 r:.5 | r:4'),2,12)
    return s
