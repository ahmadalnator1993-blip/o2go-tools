import math, sys
from PIL import Image, ImageDraw, ImageFilter
S=1024
def slipper(size, angle):
    """Flip-flop seen from above: white/blue two-tone sole, navy strap with white trim."""
    W,H=size, int(size*0.42)
    im=Image.new("RGBA",(W*2,W*2),(0,0,0,0)); d=ImageDraw.Draw(im)
    cx,cy=W,W
    # foot-shaped sole: ellipse union (heel narrower)
    def sole(off, col, shrink=0):
        pts=[]
        for i in range(181):
            t=i/180*2*math.pi
            x=math.cos(t)*(W*0.48-shrink)
            w=(H*0.46 if x>0 else H*0.36)-shrink
            # waist near middle
            w*=1-0.24*math.exp(-((x+W*0.02)/(W*0.16))**2)
            y=math.sin(t)*w
            pts.append((cx+x, cy+y+off))
        d.polygon(pts, fill=col)
    sole(int(H*0.08),(21,101,192,255))     # blue underside (thickness)
    sole(0,(245,247,250,255))              # white top
    sole(0,(232,238,246,255),shrink=int(H*0.07))
    # strap: V from toe post to both sides
    post=(cx+W*0.25, cy)
    lw=int(H*0.17)
    for side in (-1,1):
        end=(cx-W*0.06, cy+side*H*0.42)
        mid=(cx+W*0.10, cy+side*H*0.30)
        d.line([post,mid,end], fill=(26,35,126,255), width=lw, joint="curve")
        d.line([post,mid,end], fill=(255,255,255,255), width=max(3,lw//5), joint="curve")
    r=lw*0.55; d.ellipse([post[0]-r,post[1]-r,post[0]+r,post[1]+r], fill=(26,35,126,255))
    im=im.rotate(angle, resample=Image.BICUBIC, expand=False)
    return im.crop(im.getbbox())

def shadowed(img, blur=18, off=(14,22), alpha=110):
    sh=Image.new("RGBA", img.size, (0,0,0,0))
    a=img.split()[3].point(lambda v: alpha if v>0 else 0)
    sh.putalpha(a); sh=sh.filter(ImageFilter.GaussianBlur(blur))
    pad=60; out=Image.new("RGBA",(img.width+pad*2,img.height+pad*2),(0,0,0,0))
    out.alpha_composite(sh,(pad+off[0],pad+off[1])); out.alpha_composite(img,(pad,pad)); return out

def icon():
    im=Image.new("RGBA",(S,S)); d=ImageDraw.Draw(im)
    for y in range(S):  # warm sunset gradient
        t=y/S; c=(int(255-20*t), int(196-70*t), int(77-40*t), 255); d.line([(0,y),(S,y)], fill=c)
    # sun burst rays
    rays=Image.new("RGBA",(S,S),(0,0,0,0)); rd=ImageDraw.Draw(rays)
    for k in range(16):
        a=k*math.pi/8; a2=a+math.pi/16
        rd.polygon([(S*0.42,S*0.55),(S*0.42+math.cos(a)*S,S*0.55+math.sin(a)*S),(S*0.42+math.cos(a2)*S,S*0.55+math.sin(a2)*S)], fill=(255,255,255,34))
    im.alpha_composite(rays)
    # speed lines behind slipper (it flies to the right-up)
    for i,(y,l) in enumerate([(0.36,0.30),(0.47,0.40),(0.58,0.34),(0.69,0.24)]):
        x0=S*0.05; d.rounded_rectangle([x0,S*y,x0+S*l,S*y+S*0.035], radius=int(S*0.02), fill=(255,255,255,200))
    sp=shadowed(slipper(700,24))
    im.alpha_composite(sp,(int(S*0.56-sp.width/2), int(S*0.50-sp.height/2)))
    # motion "!" mark
    return im

ic=icon()
out=sys.argv[1]
ic.convert("RGB").save(out+"/icon-1024.png")
ic.resize((512,512),Image.LANCZOS).convert("RGB").save(out+"/icon-512.png")
for n,s in [("mdpi",48),("hdpi",72),("xhdpi",96),("xxhdpi",144),("xxxhdpi",192)]:
    m=Image.new("L",(s*4,s*4),0); ImageDraw.Draw(m).rounded_rectangle([0,0,s*4-1,s*4-1],radius=int(s*4*0.22),fill=255)
    m=m.resize((s,s),Image.LANCZOS)
    r=ic.resize((s,s),Image.LANCZOS); r.putalpha(m)
    r.save(f"{out}/ic_launcher-{n}.png")
logo=shadowed(slipper(600,24),blur=12,off=(8,14),alpha=90)
logo.thumbnail((512,512),Image.LANCZOS); logo.save(out+"/splash_logo.png")
