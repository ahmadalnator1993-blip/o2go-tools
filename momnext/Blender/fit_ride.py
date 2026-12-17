"""Puts a Meshy ride model (static GLB) on the Blender ride's skeleton: the Blender ride (momnext/Blender/out/cast/ride_*.fbx)
keeps its armature, anchors (Mount, HandL/R, FootL/R) and clips (Roll, Idle, Crash); its meshes are replaced by the Meshy
model, turned to match the Blender ride's shape (the yaw whose height profile fits best), scaled to its length and set
on the same ground point. Rollerblades ("pair") get one Meshy boot fitted into each side.
Usage: blender -b --factory-startup -P fit_ride.py -- <model.glb> <blender_ride.fbx> <out.fbx> [one|pair]"""
import bpy, bmesh, math, sys
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
glb, ride, out = argv[:3]
mode = argv[3] if len(argv) > 3 else "one"
bpy.ops.wm.read_factory_settings(use_empty=True)

bpy.ops.import_scene.fbx(filepath=ride, automatic_bone_orientation=False)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
olds = [o for o in bpy.data.objects if o.type == "MESH"]

def verts(objs):
    dg = bpy.context.evaluated_depsgraph_get(); pts = []
    for o in objs:
        e = o.evaluated_get(dg); m = e.to_mesh()
        pts += [o.matrix_world @ v.co for v in m.vertices]
        e.to_mesh_clear()
    return pts

def box(pts):
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi

def profile(pts, lo, hi, axis, bins=12):
    """Highest point in each slice along the long axis, as a fraction of the height."""
    h = max(hi.z - lo.z, 1e-6); L = max(hi[axis] - lo[axis], 1e-6); prof = [0.0] * bins
    for p in pts:
        i = min(bins - 1, int((p[axis] - lo[axis]) / L * bins)); prof[i] = max(prof[i], (p.z - lo.z) / h)
    return prof

before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=glb)
new = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
for o in bpy.data.objects:
    if o not in before and o.type != "MESH": o.select_set(False)
bpy.ops.object.select_all(action="DESELECT")
for o in new: o.select_set(True)
bpy.context.view_layer.objects.active = new[0]
if len(new) > 1: bpy.ops.object.join()
src = bpy.context.view_layer.objects.active
src.parent = None
src.matrix_world = src.matrix_world.copy()
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in list(bpy.data.objects):
    if o not in before and o is not src: bpy.data.objects.remove(o, do_unlink=True)

if mode == "pair":
    groups = {s: [o for o in olds if o.name.split("_LOD")[0].endswith("_" + s)] for s in ("L", "R")}
else:
    groups = {"": olds}

for side, tgt in groups.items():
    if not tgt: continue
    ob = src if side in ("", "L") else src.copy()
    if ob is not src: ob.data = src.data.copy(); bpy.context.collection.objects.link(ob)
    tp = verts(tgt); tlo, thi = box(tp)
    axis = 0 if (thi.x - tlo.x) >= (thi.y - tlo.y) else 1
    tprof = profile(tp, tlo, thi, axis)
    base = [v.co.copy() for v in ob.data.vertices]
    best = None
    for k in range(4):
        R = Matrix.Rotation(k * math.pi / 2, 4, "Z")
        pts = [R @ v for v in base]; lo, hi = box(pts)
        long = 0 if (hi.x - lo.x) >= (hi.y - lo.y) else 1
        if long != axis: continue
        err = sum(abs(a - b) for a, b in zip(profile(pts, lo, hi, axis), tprof))
        if best is None or err < best[0]: best = (err, k, lo, hi)
    if best is None:   # the Meshy model's long side is the other way round: fall back to a quarter turn
        R = Matrix.Rotation(math.pi / 2, 4, "Z"); pts = [R @ v for v in base]; lo, hi = box(pts); best = (0, 1, lo, hi)
    err, k, lo, hi = best
    R = Matrix.Rotation(k * math.pi / 2, 4, "Z")
    s = (thi[axis] - tlo[axis]) / max(hi[axis] - lo[axis], 1e-6)
    c = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z)); tc = Vector(((tlo.x + thi.x) / 2, (tlo.y + thi.y) / 2, tlo.z))
    M = Matrix.Translation(tc) @ Matrix.Scale(s, 4) @ R @ Matrix.Translation(-c)
    for v, b in zip(ob.data.vertices, base): v.co = M @ b
    ob.matrix_world = Matrix.Identity(4)
    ob.name = "meshy" + ("_" + side if side else "")
    ob.parent = arm; ob.matrix_parent_inverse = arm.matrix_world.inverted()
    bone = f"skate_{side}" if side and f"skate_{side}" in arm.data.bones else "root"
    vg = ob.vertex_groups.new(name=bone); vg.add(list(range(len(ob.data.vertices))), 1.0, "REPLACE")
    md = ob.modifiers.new("Armature", "ARMATURE"); md.object = arm
    print(f"RIDE fit {side or 'one'}: turn {k * 90} deg, scale {s:.3f}, profile error {err:.2f}, {len(ob.data.polygons)} faces")

for o in olds: bpy.data.objects.remove(o, do_unlink=True)
for i in bpy.data.images:
    if i.users and not i.packed_file:
        try: i.pack()
        except Exception as e: print("RIDE texture not packed", i.name, e)
bpy.ops.export_scene.fbx(filepath=out, use_selection=False, add_leaf_bones=False, bake_anim=True,
                         bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.5,
                         path_mode="COPY", embed_textures=True, apply_scale_options="FBX_SCALE_UNITS")
print("RIDE FIT OK", out, len(bpy.data.actions), "clips")
