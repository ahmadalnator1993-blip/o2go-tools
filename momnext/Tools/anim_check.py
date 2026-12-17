"""Measures how the Meshy cast clips move, so the game can play them without the feet sliding, and renders side-view
strips of the run cycles to look at. Runs in Blender (CI: .github/workflows/momnext-animcheck.yml).

Usage: blender -b --factory-startup -P momnext/Tools/anim_check.py -- <out_dir> <fbx> [<fbx> ...]

For every clip of every model it writes one JSON line to <out_dir>/clips.jsonl:
  id, clip, frames, fps, seconds, height (rest pose, metres),
  drift (hips travel over the clip in metres, x/y/z), fwd (the forward axis),
  stance_speed (how fast a planted foot moves backwards under the body, m/s at playback speed 1: the speed the body
  has to move for that foot to stay put), stride (one step, metres), steps (steps in the clip).
and renders <out_dir>/<id>_<clip>_side_NN.png (eight frames across the clip) for the clips named in RENDER."""
import bpy, json, math, os, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
OUT, FILES = argv[0], argv[1:]
os.makedirs(OUT, exist_ok=True)
RENDER = {"Run", "Sprint", "Walk", "Jog"}
FEET = ("LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase")


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def arm_and_meshes():
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    return arm, meshes


def world_bbox(meshes):
    dg = bpy.context.evaluated_depsgraph_get()
    lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
    for m in meshes:
        e = m.evaluated_get(dg)
        for c in e.bound_box:
            w = e.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
    return lo, hi


def bone_world(arm, name):
    pb = arm.pose.bones.get(name)
    if pb is None:   # Meshy rigs prefix every bone ("mixamorig:Hips")
        pb = next((b for b in arm.pose.bones if b.name.split(":")[-1] == name), None)
    return (arm.matrix_world @ pb.head).copy() if pb else None


def track(arm, act):
    arm.animation_data.action = act
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    sc = bpy.context.scene
    rows = []
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        rows.append({n: bone_world(arm, n) for n in ("Hips", "Head") + FEET})
    return f0, f1, rows


def axes(rows):
    """The clip's own up and forward directions. Meshy clips can come in rotated a quarter turn in Blender (Unity plays
    them upright), so up is where the head is above the hips, and forward is the way the feet swing, square to up."""
    ups = [r["Head"] - r["Hips"] for r in rows if r.get("Head") and r.get("Hips")]
    up = sum(ups, Vector((0, 0, 0)))
    up = up.normalized() if up.length > 1e-6 else Vector((0, 0, 1))
    best, fwd = -1, None
    for cand in (Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)), Vector((1, 1, 0)).normalized(), Vector((1, -1, 0)).normalized()):
        f = cand - up * cand.dot(up)
        if f.length < .3: continue
        f.normalize()
        vals = [(r[k] - r["Hips"]).dot(f) for r in rows for k in ("LeftFoot", "RightFoot") if r.get(k) and r.get("Hips")]
        sp = (max(vals) - min(vals)) if vals else 0
        if sp > best: best, fwd = sp, f
    return up, fwd or Vector((0, 1, 0))


def measure(cid, arm, meshes, act, fps, height):
    f0, f1, rows = track(arm, act)
    n = len(rows); secs = max(1, f1 - f0) / fps
    up, fwd = axes(rows)
    hips = [r["Hips"] for r in rows if r["Hips"] is not None]
    drift = (hips[-1] - hips[0]) if len(hips) > 1 else Vector((0, 0, 0))
    tall = max([(r["Head"] - r["Hips"]).dot(up) for r in rows if r.get("Head") and r.get("Hips")] or [height * .4])
    # planted foot: lowest few centimetres of each foot's own height range; its speed relative to the hips
    speeds, steps = [], 0
    for k in ("LeftToeBase", "RightToeBase") if rows[0].get("LeftToeBase") else ("LeftFoot", "RightFoot"):
        zs = [r[k].dot(up) for r in rows if r.get(k)]
        if not zs: continue
        zmin = min(zs); thr = zmin + max(.02, .03 * height)
        planted_prev = False
        for i in range(1, n):
            a, b = rows[i - 1], rows[i]
            if not (a.get(k) and b.get(k)): continue
            planted = b[k].dot(up) < thr and a[k].dot(up) < thr
            if planted and not planted_prev: steps += 1
            planted_prev = planted
            if planted:
                rel_a = (a[k] - a["Hips"]).dot(fwd); rel_b = (b[k] - b["Hips"]).dot(fwd)
                world_v = (b[k] - a[k]).dot(fwd) * fps
                rel_v = (rel_b - rel_a) * fps
                speeds.append((abs(rel_v), abs(world_v)))
    speeds.sort()
    med_rel = speeds[len(speeds) // 2][0] if speeds else 0
    med_world = sorted(s[1] for s in speeds)[len(speeds) // 2] if speeds else 0
    drift_speed = abs(drift.dot(fwd)) / secs
    # how much the body bobs and leans: a real run bobs a few cm and leans forward; a glide does neither
    hz = [r["Hips"].dot(up) for r in rows if r.get("Hips")]
    lean = [math.degrees(math.atan2((r["Head"] - r["Hips"]).dot(fwd), (r["Head"] - r["Hips"]).dot(up))) for r in rows if r.get("Head") and r.get("Hips")]
    rec = {"id": cid, "clip": act.name, "frames": n, "fps": fps, "seconds": round(secs, 3), "height": round(height, 3),
           "up": [round(c, 2) for c in up], "fwd": [round(c, 2) for c in fwd],
           "drift": [round(drift.x, 3), round(drift.y, 3), round(drift.z, 3)],
           "drift_speed": round(drift_speed, 3), "stance_speed_rel": round(med_rel, 3),
           "planted_foot_world_speed": round(med_world, 3), "steps": steps,
           "stride": round((med_rel * secs / steps) if steps else 0, 3),
           "bob": round((max(hz) - min(hz)) if hz else 0, 3), "lean_deg": round(sum(lean) / len(lean), 1) if lean else 0,
           "hips_to_head": round(tall, 3)}
    return rec, rows, (up, fwd)


def render_strip(cid, arm, meshes, act, frame, height):
    up, fwd = frame
    side = up.cross(fwd).normalized()
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "TEXTURE"
    sc.render.resolution_x = 360; sc.render.resolution_y = 480; sc.render.film_transparent = False
    if not sc.world: sc.world = bpy.data.worlds.new("w")
    cam_data = bpy.data.cameras.new("c"); cam_data.type = "ORTHO"; cam_data.ortho_scale = height * 1.5
    cam = bpy.data.objects.new("cam", cam_data); sc.collection.objects.link(cam); sc.camera = cam
    arm.animation_data.action = act
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    for i in range(8):
        f = f0 + round((f1 - f0) * i / 8)
        sc.frame_set(f)
        hip = bone_world(arm, "Hips") or Vector((0, 0, height / 2))
        cam.location = hip - side * 6
        look = side.copy()   # camera looks along +side, its up is the clip's up
        m = __import__("mathutils").Matrix((look.cross(up).normalized(), up, -look)).transposed()
        cam.rotation_euler = m.to_euler()
        sc.render.filepath = os.path.join(OUT, f"{cid}_{act.name}_side_{i:02d}.png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)


with open(os.path.join(OUT, "clips.jsonl"), "w") as log:
    for path in FILES:
        reset()
        cid = os.path.splitext(os.path.basename(path))[0]
        bpy.ops.import_scene.fbx(filepath=path, automatic_bone_orientation=False)
        arm, meshes = arm_and_meshes()
        sc = bpy.context.scene; fps = sc.render.fps / sc.render.fps_base
        if not arm.animation_data: arm.animation_data_create()
        for tr in list(arm.animation_data.nla_tracks): arm.animation_data.nla_tracks.remove(tr)
        acts = [a for a in bpy.data.actions]
        arm.animation_data.action = None
        sc.frame_set(0)
        lo, hi = world_bbox(meshes); height = hi.z - lo.z
        for act in acts:
            name = act.name.split("|")[-1]
            act.name = name
            rec, rows, frame = measure(cid, arm, meshes, act, fps, height)
            log.write(json.dumps(rec) + "\n"); log.flush()
            print("ANIM", json.dumps(rec))
            if name in RENDER: render_strip(cid, arm, meshes, act, frame, height)
print("ANIM CHECK OK")
