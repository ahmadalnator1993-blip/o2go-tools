"""Merges one Meshy character (rig.fbx + clip_<Name>.fbx files) into a single FBX whose actions are named
Idle, Run, Jump, ... so CastPrefabs.cs can build its Animator from them.
Usage: blender -b --factory-startup -P merge_meshy.py -- <char_dir> <out.fbx>"""
import bpy, os, sys, glob

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = argv[0], argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)

def armatures(): return [o for o in bpy.data.objects if o.type == "ARMATURE"]

bpy.ops.import_scene.fbx(filepath=os.path.join(src, "rig.fbx"), automatic_bone_orientation=False)
for i in bpy.data.images:
    if not i.packed_file:
        try: i.pack()
        except Exception as e: print("CAST texture not packed", i.name, e)
arm = armatures()[0]
keep = set(bpy.data.objects)
for a in list(bpy.data.actions): bpy.data.actions.remove(a)  # rest pose only from the rig file

clips = sorted(glob.glob(os.path.join(src, "clip_*.fbx")))
for f in clips:
    name = os.path.basename(f)[5:-4]
    before = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=f, automatic_bone_orientation=False)
    new = [a for a in bpy.data.actions if a not in before]
    if not new: print("CAST no action in", f); continue
    act = max(new, key=lambda a: a.frame_range[1] - a.frame_range[0])
    act.name = name; act.use_fake_user = True
    for a in new:
        if a is not act: bpy.data.actions.remove(a)
    for o in list(bpy.data.objects):
        if o not in keep: bpy.data.objects.remove(o, do_unlink=True)
    print("CAST clip", name, int(act.frame_range[1] - act.frame_range[0]), "frames")

arm.animation_data_create()
for a in bpy.data.actions:
    tr = arm.animation_data.nla_tracks.new(); tr.name = a.name
    tr.strips.new(a.name, int(a.frame_range[0]), a); tr.mute = True
idle = bpy.data.actions.get("Idle") or (bpy.data.actions[0] if bpy.data.actions else None)
arm.animation_data.action = idle
bpy.ops.export_scene.fbx(filepath=out, use_selection=False, add_leaf_bones=False, bake_anim=True,
                         bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.5,
                         path_mode="COPY", embed_textures=True, apply_scale_options="FBX_SCALE_UNITS")
print("CAST MERGE OK", out, len(bpy.data.actions), "clips,", sum(1 for i in bpy.data.images if i.users), "textures,",
      sum(len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"), "faces")
