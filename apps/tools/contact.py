import sys,glob,os
from PIL import Image
d=sys.argv[1]; out=sys.argv[2]; w=int(sys.argv[3]) if len(sys.argv)>3 else 300
fs=sorted(glob.glob(d+'/*.png'),key=lambda f:int(os.path.basename(f).split('-')[0]) if os.path.basename(f).split('-')[0].isdigit() else 0)
ims=[Image.open(f).convert('RGB') for f in fs]; h=int(w*ims[0].height/ims[0].width); cols=min(4,len(ims)); rows=(len(ims)+cols-1)//cols
S=Image.new('RGB',(cols*w+(cols-1)*8,rows*h+(rows-1)*8),'white')
for i,im in enumerate(ims): S.paste(im.resize((w,h)),((i%cols)*(w+8),(i//cols)*(h+8)))
S.save(out)
