"""Generate the original animated Srom sprites and eight water variants with Pillow."""
from math import sin, cos, pi, hypot
from pathlib import Path
from random import Random
import json
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3] / "Resources/Textures/_WG/Srom"
ROOT.mkdir(exist_ok=True, parents=True)
ICE, GOLD, WHITE = "#9dfbff", "#ffcc80", "#fffce5"
NAVY, PLUM = "#110e36", "#35305f"


def canvas(n):
    im = Image.new("RGBA", (n, n))
    return im, ImageDraw.Draw(im)


def rsi(folder, *states, speed=.16):
    base = ROOT / (folder + ".rsi")
    base.mkdir(exist_ok=True)
    items = []
    for fn in states:
        frames = [fn(i) for i in range(8)]
        n = frames[0].width
        img = Image.new("RGBA", (4*n, 2*n))
        for i, frame in enumerate(frames):
            img.paste(frame, ((i%4)*n, (i//4)*n))
        img.save(base / (fn.__name__ + ".png"), optimize=True)
        items.append(dict(name=fn.__name__, delays=[[speed]*8]))
    meta = dict(version=1, license="CC-BY-SA-3.0",
                copyright="Original artwork by Dot for Wolfgate. Tools/_WG/Srom/shallows.py",
                size=dict(x=n, y=n), states=items)
    (base / "meta.json").write_text(json.dumps(meta, indent=2)+"\n", encoding="utf8")


def glow(im, x, y, r, color, strength=145):
    rgb = bytes.fromhex(color[1:])
    for i in range(max(0, x-r), min(x+r+1, im.width)):
        for j in range(max(0, y-r), min(y+r+1, im.height)):
            a = 1-hypot(i-x, j-y)/r
            if a > 0:
                im.putpixel((i, j), (*rgb, int(a*a*strength)))


def star(d, x, y, c, r=2):
    d.line((x-r+1, y, x+r-1, y), c)
    d.line((x, y-r, x, y+r), c)
    d.point((x, y), WHITE)


def petal(d, x, y, u, v, w, fill, outline=None):
    """A leaf shape from base to tip, as wide lying flat as it is standing up."""
    n = hypot(u-x, v-y) or 1
    a, b = (v-y)/n*w, (x-u)/n*w
    m, k = (x+u)/2, (y+v)/2
    d.polygon([(x, y), (round(m+a), round(k+b)), (u, v), (round(m-a), round(k-b))], fill, outline)


def waves(d, x, y, r, i, color=ICE):
    for n in range(3):
        w = r-2*n+int(sin((i+n)*pi/4)*2)
        d.arc((x-w, y-n-3, x+w, y+n+3), 14+n*6, 159-n*6, [color, "#529aaa", "#387895"][n])
    d.line((x-r+4, y-1, x-r+10, y-1), color)
    d.line((x+r-8, y-2, x+r-4, y-2), WHITE)


def water(name, palette):
    out = Image.new("RGBA", (256, 32))
    for i in range(8):
        rng = Random(901+i)
        # The swell is flat at the edges, so each variant can carry its own and still join up.
        p, q, tide = i*2.4, i*1.7, (1, -.7)[i % 2]
        im, d = canvas(32)
        for y in range(32):
            for x in range(32):
                a, b = x*pi/16, y*pi/16
                v = tide*(sin(a+p+sin(3*b+q))+cos(3*b+q+sin(a+p))+.4*sin(6*b+a+q))*sin(a/2)*sin(b/2)
                d.point((x,y), palette[max(0, min(3, round(1.28+v*.89)))])
        for j in range(23):
            x, y = rng.randrange(32), rng.randrange(32)
            d.line((x, y, min(31, x+rng.randrange(5)), y), rng.choice(palette[1:5]))
        for j in range(6):
            x,y = rng.randrange(32),rng.randrange(32)
            d.point((x,y), rng.choice(palette[4:]))
        if i in (2,5,6):
            star(d, rng.randrange(3,29), rng.randrange(3,29), palette[5], 1+(i==5))
        out.paste(im,(32*i,0))
    out.save(ROOT / (name+".png"))


def moon(i):
    im,d = canvas(160)
    glow(im,80,69,80,"#46dbf2",202)
    # A pearl orrery above a broken reflection.
    for r in [45,49,57]:
        for j in range(8):
            a = j*45 + (r%3)*7
            d.arc((80-r,65-r,80+r,65+r),a,a+(33 if r==49 else 19),
                  {45:"#65b9c2",49:"#ffe1a4",57:"#7685ac"}[r])
    for j in range(12):
        a = j*pi/6
        x,y=80+round(49*cos(a)),65+round(49*sin(a))
        star(d,x,y,GOLD,3 if j%3==0 else 2)
    for side in [-1,1]:
        for k in range(3):
            x,y = 80+side*(47+6*k),52+8*k
            d.line((x,y,x,y+33), "#9d88a1")
            d.polygon([(x-2,y+33),(x,y+28),(x+2,y+33),(x,y+39)],GOLD)
            d.point((x,y+33), WHITE)
    for y in range(23,107):
        for x in range(40,120):
            a,b=hypot(x-80,y-63),hypot(x-94,y-54)
            if a<=39 and b>=33:
                c=WHITE if min(39-a,b-33)<2 else ["#fff5c5","#ffe394","#ffc284","#ed9391"][int((y-23)/21)]
                if (x+y*4)%35<3 and a>30:
                    c=WHITE
                d.point((x,y),c)
    for x,y,r in [(93,57,9),(108,41,3),(87,34,2),(106,73,3),(33,29,3),(136,44,2),(59,7,2)]:
        star(d,x,y,WHITE if r==9 else ICE,r+int(i==4))
        if r==9:
            d.polygon([(x-3,y),(x,y-6),(x+3,y),(x,y+6)], WHITE)
    for j in range(30):
        y=119+j
        shift=round(4*sin((i+j)*pi/4))
        x=80+shift
        t=Random(49+j)
        w=t.randrange(6,37)*(33-j)//33
        if j%3:
            d.line((x-w,y,x+w,y),[GOLD,"#ffe5b8","#e59691","#8b819d"][j//8])
        if j%2:
            d.line((x-w-7,y,x-w-3,y),ICE)
    waves(d,80,119,59,i)
    return im


def willow(i):
    im,d=canvas(144)
    glow(im,72,51,70,"#9469ff",126)
    rng=Random(941)
    sway=sin(i*pi/4)
    # Roots wind around a small island.
    d.ellipse((31,95,112,118),NAVY)
    d.ellipse((33,93,110,113),"#254170","#4991a0")
    for j in range(28):
        x=rng.randrange(39,106)
        y=rng.randrange(98,110)
        d.ellipse((x-4,y-2,x+4,y),rng.choice(["#357789","#61c6b8","#256374"]))
    for side in [-1,1]:
        for j in range(4):
            x=72+side*(13+j*6)
            p=[(x,107-j),(x-side*10,102-j),(72,97),(72,86)]
            d.line(p,NAVY,4)
            d.line([(a,b-1) for a,b in p],PLUM,2)
            d.line([(a,b-2) for a,b in p],"#93558c")
    trunk=[(58,103),(68,87),(65,72),(49,58),(28,52),(48,53),(58,56),(46,39),
           (63,54),(72,65),(77,51),(76,33),(82,44),(101,29),(84,51),(82,62),
           (110,50),(95,64),(79,71),(74,84),(81,101),(91,105),(72,101)]
    d.polygon(trunk,PLUM,NAVY)
    d.line([(59,102),(70,87),(67,71),(51,57)],"#bb669c",2)
    d.line([(69,100),(73,87),(71,75),(79,56),(78,39)],"#704074",2)
    d.line([(76,96),(73,84),(77,71),(93,63),(106,53)],"#ffabbe")
    for cx,cy,w in [(100,34,25),(57,33,24),(82,20,23),(34,45,29),(110,50,27),(69,43,18)]:
        for q in range(65):
            x=cx+rng.randint(-w,w)
            y=cy+int(7*((x-cx)/w)**2)+rng.randrange(-7,8)
            c=["#523a85","#8150aa","#bd6bc3","#ff9bcf","#ffe7df"][max(0,min(4,(cy+11-y)//4))]
            d.ellipse((x-4,y-2,x+3,y+2),c)
        for k in range(-w+3,w,4):
            x=cx+k
            y=cy+int(7*(k/w)**2)+rng.randrange(0,8)
            h=rng.randrange(11,43) if abs(x-72)>18 else rng.randrange(7,16)
            for j in range(h):
                u=x+int((j/h)**2*(sway+sin((x+i+j/7)*.7))*2)
                c=["#7243a4","#b257bb","#ef87ce","#ffc7d8","#fff3de"][int(j/h*4.4)]
                if rng.random()<.8:
                    d.line((u,y+j,u+int(j%3==1),y+j),c)
            if (k+cx)%3==0:
                d.point((u,y+h+3),WHITE)
    for j in range(12):
        x,y,k=rng.randint(15,130),rng.randint(50,96),(i+j*3)%8
        # Each petal lands and is gone before it falls again, never all at once.
        if k<6:
            d.line((x,y+k,x+1,y+k-1),"#ffbec9")
    waves(d,72,114,56,i)
    for j in range(13):
        x=rng.randrange(46,96)+round(3*sway)
        d.line((x,121+j,x+rng.randrange(1,12),121+j),rng.choice(["#8e659e","#b06ba6","#4b6394"]))
    return im


def lotus(i):
    im,d=canvas(64)
    glow(im,32,32,32,"#45ffdd")
    for x,y,w in [(16,32,11),(45,28,12),(26,43,14),(49,44,9),(11,47,6)]:
        d.ellipse((x-w,y-w//2,x+w,y+w//2+2),"#112947")
        d.pieslice((x-w,y-w//2,x+w,y+w//2),28,350,"#227e86","#55d4bf")
        d.line((x-w//2,y+2,x,y),"#66bbb5")
    for x,y,r in [(32,34,17),(47,40,7),(13,29,6)]:
        for a in (-1.1,1.1,-.62,.62,0,-1.35,1.35):
            u,v=x+round(r*sin(a)), y-round((r+sin(i*pi/4))*cos(a))
            petal(d,x,y,u,v,max(1.5,r/5),"#f781be","#ffc3d5")
            d.line(((x+u)//2,(y+v)//2,u,v),WHITE)
        d.ellipse((x-3,y-2,x+3,y+1),GOLD)
    waves(d,32,49,28,i)
    return im


def lantern(i):
    im,d=canvas(64)
    glow(im,32,30,32,"#ff9147",200)
    y=round(sin(pi*i/4)*2)
    d.ellipse((20,41,44,48),NAVY,"#f4ac66")
    d.line((32,43,32,29),PLUM,3)
    d.polygon([(32,9+y),(43,17+y),(39,33+y),(32,38+y),(25,33+y),(21,17+y)], NAVY,GOLD)
    d.polygon([(24,20+y),(40,20+y),(37,32+y),(32,35+y),(27,32+y)], "#ff843f",GOLD)
    d.rectangle((29,21+y,35,32+y),"#ffe396")
    star(d,32,25+y,WHITE,4)
    d.line((20,18+y,44,18+y),GOLD)
    star(d,32,7+y,WHITE)
    for j in range(6):
        x=round(sin((j+i)*pi/4)*2)
        d.line((29+x+j//2,49+j*2,35+x-j//2,49+j*2),GOLD if j%2 else "#ec8a62")
    return im


def glint(i):
    im,d=canvas(64)
    for j,(x,y) in enumerate([(13,22),(34,16),(38,40),(55,24),(17,56)]):
        r=round(1+1.6*sin((i+j*3)*pi/4))
        if r>0:
            star(d,x,y,ICE if j%2 else GOLD,r)
    return im


def reef(i):
    im,d=canvas(96)
    glow(im,48,48,47,"#6ca7ff",106)
    for a in range(3):
        for j in range(6):
            turn = 60*j+a*12+round(7*sin((i+a)*pi/4))
            d.arc((9+a*4,27+a*2,87-a*4,69-a*2), turn, turn+35,
                  ["#418dbe","#61cbc8","#31518a"][a])
    for k in range(5):
        u=(i+k*2)*pi/4
        x=49+round(26*cos(k*1.23)+4*sin(u))
        y=48+round(14*sin(k*1.23)+2*cos(u))
        tail=round(3*sin(u))
        c=GOLD if k==3 else ICE
        d.polygon([(x-5,y),(x-12,y-4+tail),(x-11,y+tail),(x-12,y+4+tail)],c)
        d.polygon([(x-5,y),(x+1,y-3),(x+6,y-1),(x+6,y+1),(x+1,y+3)],"#52a8b9" if k!=3 else "#e56967",c)
        d.line((x-2,y,x+3,y),WHITE)
        d.point((x+4,y-1),NAVY)
    star(d,48,49,WHITE,3)
    return im


def icons():
    base=ROOT / "icons.rsi"
    base.mkdir(exist_ok=True)
    items=[]
    for name in ("willow","lotus","lantern"):
        im,d=canvas(32)
        if name=="willow":
            d.line((5,27,26,27),ICE)
            d.line((13,26,16,21,15,16,21,9),GOLD,3)
            d.line((7,11,15,18),GOLD,2)
            for x,y in [(10,9),(22,8),(15,5),(7,13),(24,12)]:
                d.ellipse((x-5,y-3,x+5,y+2),"#e79cd6",WHITE)
                for j in (-4,-1,2,4):
                    d.line((x+j,y+2,x+j,y+7+j%4),"#ffd0e6")
        if name=="lotus":
            d.ellipse((2,19,29,27),"#27888e",ICE)
            for x,y in [(3,14),(28,14),(7,8),(24,8),(16,4)]:
                petal(d,16,23,x,y,2.5,"#fc77b1",WHITE)
            d.ellipse((12,19,20,23),GOLD,WHITE)
        if name=="lantern":
            d.polygon([(6,10),(16,3),(26,10),(22,25),(16,29),(10,25)],"#f58b54",GOLD)
            d.line((4,10,28,10),WHITE,2)
            d.rectangle((13,13,19,23),WHITE)
            star(d,16,18,GOLD,3)
        im.save(base/(name+".png"))
        items.append(dict(name=name))
    meta=dict(version=1,license="CC-BY-SA-3.0",
              copyright="Original artwork by Dot for Wolfgate. Tools/_WG/Srom/shallows.py",
              size=dict(x=32,y=32),states=items)
    (base/"meta.json").write_text(json.dumps(meta,indent=2)+"\n",encoding="utf8")


def ray(i):
    im,d=canvas(48)
    glow(im,24,23,24,"#26eaff",179)
    sway=round(sin(i*pi/4)*4)
    d.line([(24,24),(24,30),(24+sway,37),(23+sway,42),(21,45)], ICE,2)
    for side in (-1,1):
        def p(x,y):
            return 24+side*x,y
        pts=[p(0,10),p(5,12),p(10,16),p(17,17),p(22,14+sway),p(17,22+sway//2),p(9,26),p(5,31),p(0,28)]
        d.polygon(pts,"#1470ac",WHITE)
        d.line([p(5,13),p(11,17),p(19,18+sway)],ICE,2)
        d.line([p(8,23),p(14,21+sway//2)],"#48c9ff",2)
        for x,y in [(5,18),(10,20),(6,24),(3,28)]:
            d.point(p(x,y),WHITE)
        d.line([p(3,12),p(6,7)],ICE,2)
    d.ellipse((19,11,29,24),"#044975")
    star(d,24,17,WHITE,4)
    d.line((22,24,24,27,26,24),GOLD)
    return im


def bell(i):
    im,d=canvas(48)
    glow(im,24,23,24,"#f986e5",195)
    sway=sin(i*pi/4)
    h=round(sway*2)
    for j in range(-3,4):
        for t in range(19-abs(j)*2):
            x=24+j*3+round(2*sin((i+j)*.78+t*.48))
            y=23+t+h
            d.line((x,y,x+1,y),[ICE,"#ffa7d5","#d88de8"][j%3])
    d.pieslice((10-h,7+h,38+h,36+h),180,360,"#9762c2",WHITE,2)
    for j in range(-2,3):
        x=24+j*5
        d.ellipse((x-3,19+h,x+3,25+h),"#e88bd3",WHITE)
    d.arc((15,8+h,33,31+h),189,351,"#ffb9e2",2)
    star(d,24,15+h,WHITE,3)
    return im


def moth(i):
    im,d=canvas(48)
    glow(im,24,23,24,"#ffb35e",190)
    sweep=sin(i*pi/4)
    for side in (-1,1):
        def p(x,y):
            return 24+side*round(x*(.76+.24*sweep)), y
        d.polygon([p(1,23),p(11,18),p(17,31),p(12,39),p(10,33),p(4,31)],"#d54a64",GOLD)
        d.polygon([p(0,20),p(11,12),p(22,7),p(20,20),p(12,26),p(1,25)],"#e98753",WHITE,2)
        d.polygon([p(5,21),p(17,12),p(14,20)],"#fff39d")
        star(d,*p(11,27),ICE,2)
        d.line([p(1,18),p(8,9)],GOLD)
    d.ellipse((21,15,27,32),NAVY,WHITE)
    star(d,24,20,GOLD,2)
    return im


def abyss(i, quiet):
    im,d = canvas(64)
    t = i*pi/4
    y = 29 if quiet else 28+round(2*sin(t))
    glow(im,32,30,31,"#41cffd",175+int(25*cos(t)))
    if quiet:
        d.ellipse((8,33,56,49),(11,27,63,176),(97,216,245,74))
        d.line((17,42,47,42),"#387895")
    else:
        waves(d,32,40,24,i)
        d.arc((14,32,50,46),180,333,"#3cadd4")
    for j,width in enumerate((7,5,4,2)):
        x = 32 if quiet else 32+int(2*sin(t+j))
        d.line((x-width,41+j*2,x+width,41+j*2),["#80eeef","#58becf","#5476ba","#505590"][j])
    # Bands of nacre, the lower one catching the reflected light of the sea.
    for dx,dy,r,c in [(0,0,11,NAVY),(0,0,10,"#7188ce"),(0,0,9,"#65d7ef"),
                      (0,-1,8,"#588ace"),(1,-2,7,"#be93e8"),(-1,-3,6,"#a5e2fa"),(-2,-4,4,"#edfbfd")]:
        d.ellipse((32+dx-r,y+dy-r,32+dx+r,y+dy+r),c)
    d.arc((23,y-9,41,y+9),182,314,WHITE)
    d.arc((25,y-7,39,y+7),14,123,"#ffc7e5",2)
    d.arc((24,y-8,40,y+8),88,166,"#62fff3")
    star(d,29,y-5,WHITE,3)
    d.point((37,y+2),WHITE)
    if not quiet:
        for x,a in ((17,0),(46,4),(42,2)):
            step = (i+a)%8
            d.ellipse((x,31-3*step,x+2,33-3*step),outline=(*[174,249,255],230-24*step))
    return im


def pearl(i):
    return abyss(i,False)


def still(i):
    return abyss(i,True)


def pads(i):
    im,d = canvas(64)
    glow(im,32,29,31,"#92cafe",165)
    for x,y,w in [(17,36,12),(47,36,10),(30,42,16)]:
        d.ellipse((x-w,y-5,x+w,y+7),NAVY)
        d.pieslice((x-w,y-6,x+w,y+5),22,351,"#16556b","#56d4bd")
        d.line((x-w+3,y+1,x,y-2),"#429a9c")
    waves(d,32,47,24,i)
    return im


def tips(i):
    for a in (0,-.46,.46,-.92,.92,-1.36,1.36,-.66,.66):
        yield 32+round(22*sin(a)), 38-round((21+sin(i*pi/4))*cos(a))


def petals(i):
    im,d = canvas(64)
    for x,y in tips(i):
        u,v = (32+x)//2,(39+y)//2
        d.polygon([(32,39),(u-5,v+1),(x,y),(u+5,v-2)],"#c8c8c8","#ffffff")
        d.polygon([(32,38),(x,y),(u+4,v-2)],"#ffffff")
    return im


def heart(i):
    im,d = canvas(64)
    glow(im,32,32,19,"#ffffff",180)
    d.ellipse((26,28,38,37),WHITE)
    return im


def dew(i):
    im,d = canvas(64)
    for x,y in tips(i):
        d.line((x,y,(x+32)//2,(y+38)//2),(255,252,237,175))
        d.point((x,y-1),WHITE)
    d.ellipse((26,28,38,37),outline=WHITE)
    d.arc((28,29,36,35),192,292,WHITE)
    star(d,45,16,ICE,1+(i//2)%2)
    star(d,16,25,WHITE,1)
    return im


def keepsakes():
    rsi("keepsakes", pearl, still, pads, petals, heart, dew, speed=.24)


if __name__ == "__main__":
    keepsakes()
    water("lagoon", ["#0e193a","#0e2043","#10274c","#122f52","#1d4762","#3a7a96","#79bdc8"])
    water("dusk", ["#211438","#2c1a49","#351d51","#422455","#563362","#a9638b","#ebabbd"])
    water("dawn", ["#123449","#133d51","#174858","#1b5362","#33747b","#78b4a8","#ffdaa0"])
    rsi("souls", ray, bell, moth)
    icons()
    for fn in (moon, willow, lotus, lantern, glint, reef):
        rsi(fn.__name__, fn, speed=.24)
