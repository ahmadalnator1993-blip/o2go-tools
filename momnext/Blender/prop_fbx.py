"""A Meshy prop (model.glb) as one FBX mesh with its texture packed, standing on the ground at the origin.
HaraPalette.Props fits it into the box of its move at run time, so the size here does not matter.
Usage: blender -b --factory-startup -P prop_fbx.py -- <model.glb> <out.fbx>"""
import sys, bpy
from mathutils import Vector

src, out = sys.argv[sys.argv.index("--") + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
if not meshes: raise SystemExit("PROP no mesh in " + src)
bpy.ops.object.select_all(action="DESELECT")
for o in meshes: o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1: bpy.ops.object.join()
ob = bpy.context.view_layer.objects.active
ob.parent = None
ob.matrix_world = ob.matrix_world.copy()
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in list(bpy.data.objects):
    if o is not ob: bpy.data.objects.remove(o, do_unlink=True)
pts = [v.co for v in ob.data.vertices]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
shift = Vector((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z))
for v in ob.data.vertices: v.co += shift
ob.name = "prop"
for i in bpy.data.images:
    if i.users and not i.packed_file:
        try: i.pack()
        except Exception as e: print("PROP texture not packed", i.name, e)
bpy.ops.export_scene.fbx(filepath=out, use_selection=False, add_leaf_bones=False, bake_anim=False,
                         path_mode="COPY", embed_textures=True, apply_scale_options="FBX_SCALE_UNITS")
print("PROP OK", out, len(ob.data.polygons), "faces", tuple(round(x, 2) for x in (hi - lo)))
