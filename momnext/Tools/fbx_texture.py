"""Writes the largest picture embedded in a binary FBX (the Meshy base colour) next to it as <out>.jpg/.png.
Unity's FBX importer does not always hand embedded pictures to the material on a fresh CI import, which left every
Meshy character white; CharacterImport.cs puts this file on the material instead.
Usage: python3 fbx_texture.py <model.fbx> <out_without_ext>   (prints the written path, or nothing)"""
import struct, sys

src, out = sys.argv[1], sys.argv[2]
d = open(src, "rb").read()
best = b""
i = 0
while True:
    i = d.find(b"ContentR", i + 1)
    if i < 0: break
    n = struct.unpack("<I", d[i + 8:i + 12])[0]
    blob = d[i + 12:i + 12 + n]
    if (blob[:3] == b"\xff\xd8\xff" or blob[:4] == b"\x89PNG") and len(blob) > len(best): best = blob
if best:
    path = out + (".png" if best[:4] == b"\x89PNG" else ".jpg")
    open(path, "wb").write(best)
    print(path)
