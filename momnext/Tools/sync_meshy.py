"""Stage the verified mobile cast only. Keep source assets outside Unity Resources."""
from pathlib import Path
import re, struct, shutil
root = Path(__file__).resolve().parents[1]
src = root/'Meshy/out'
dst = root/'NextUnity/Assets/MomNext/Characters'
kids = 'boy sami zaid laith karam fahd rami yazan girl lulu noor salma dana mira jana tala'.split()
def stage(name):
    f = src/(name+'.fbx')
    data = f.read_bytes()
    if not data.startswith(b'Kaydara FBX Binary'): raise ValueError(f)
    clips = {s.decode() for s in re.findall(rb'\|([a-zA-Z]+)\x00\x01AnimStack', data)}
    needed = {'Run','Idle','Stumble'} | ({'Jump','Slide'} if name in kids else {'Throw'})
    if needed-clips: raise ValueError((name,needed-clips))
    embedded = re.search(rb'ContentR(.{4})(?=\xff\xd8\xff)',data,re.S)
    if not embedded: raise ValueError('No texture '+name)
    size = struct.unpack('<I',embedded[1])[0]
    tex = data[embedded.end():embedded.end()+size]
    if len(tex)!=size or not tex.endswith(b'\xff\xd9'): raise ValueError('Broken texture '+name)
    dst.mkdir(parents=True,exist_ok=True)
    (dst/(name+'.jpg')).write_bytes(tex)
    shutil.copyfile(f,dst/f.name)
    print(name,len(clips),len(tex))
if __name__=='__main__':
    for role in kids+['mom','grandma']:stage(role)

def side(f):
    data=f.read_bytes()
    m=re.search(rb'ContentR(.{4})(?=\xff\xd8\xff|\x89PNG)',data,re.S)
    if not m: raise ValueError(f)
    tex=data[m.end():m.end()+struct.unpack('<I',m[1])[0]]
    ext='.png' if tex.startswith(b'\x89PNG') else '.jpg'
    folder=dst/'Side'
    folder.mkdir(parents=True,exist_ok=True)
    (folder/(f.stem+ext)).write_bytes(tex)
    shutil.copyfile(f,folder/f.name)
if __name__=='__main__':
    extras=[f for f in sorted(src.glob('*.fbx')) if f.stem not in kids+['mom','grandma','classic_b','classic_g']]
    for f in extras:side(f)
    print('Sidewalk assets',len(extras))

if __name__=='__main__':
    icons=dst.parent/'Resources/Tour'
    icons.mkdir(parents=True,exist_ok=True)
    for icon in (src.parent/'thumbs').glob('*.png'):
        shutil.copyfile(icon,icons/icon.name)
