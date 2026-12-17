"""Builds the three original characters for Run From Your Mom: boy, girl and Mom (white isdal + white headscarf).
Run headless:  blender -b -P build_characters.py -- <out dir>
Writes per character: <name>.blend (editable, textures packed), <name>.fbx and <name>.glb (rig + actions), and preview PNGs.
Method: the body is sculpted from overlapping capsules, fused with a voxel remesh into ONE seamless skin (no gaps at
shoulders, neck or knees), re-coloured per region, weighted to a game rig by distance to each bone, then animated.
"""
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix, Euler

OUT = os.path.abspath(sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else 'out')
os.makedirs(OUT, exist_ok=True)

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name, rgb, rough=.6):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*rgb, 1)
    b.inputs['Roughness'].default_value = rough
    return m

def hexc(h):
    r, g, b = ((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255
    lin = lambda c: c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
    return (lin(r), lin(g), lin(b))

def capsule(a, b, r, segs=20):
    """a mesh capsule from point a to b (world), radius r"""
    a, b = Vector(a), Vector(b)
    L = (b - a).length
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=segs // 2, radius=r)
    o = bpy.context.object
    if L > 1e-4:
        bm = bmesh.new(); bm.from_mesh(o.data)
        for v in bm.verts:
            if v.co.z > 0: v.co.z += L
        bm.to_mesh(o.data); bm.free()
        d = (b - a).normalized()
        o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d)
    o.location = a
    return o

def ellipsoid(c, s, segs=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=segs // 2, radius=1, location=c)
    o = bpy.context.object; o.scale = s; return o

def seg_dist(p, a, b):
    ab = b - a; t = max(0, min(1, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (p - (a + ab * t)).length

# ---------------- body plans (metres, Z up, character faces -Y; .L is +X) ----------------
def kid_plan(girl):
    J = dict(hips=(0, 0, .53), spine=(0, 0, .62), chest=(0, 0, .78), neck=(0, 0, .9), head=(0, 0, .97), headtop=(0, 0, 1.3),
             shoulder=(.17, 0, .86), elbow=(.22, .01, .69), wrist=(.25, -.01, .53), hand=(.26, -.02, .47),
             hip=(.08, 0, .49), knee=(.085, -.01, .28), ankle=(.085, .01, .07), toe=(.085, -.11, .03))
    return J

def mom_plan():
    J = dict(hips=(0, 0, .95), spine=(0, 0, 1.08), chest=(0, 0, 1.3), neck=(0, 0, 1.5), head=(0, 0, 1.58), headtop=(0, 0, 1.88),
             shoulder=(.21, 0, 1.43), elbow=(.27, .01, 1.15), wrist=(.3, -.01, .9), hand=(.31, -.02, .82),
             hip=(.11, 0, .9), knee=(.115, -.01, .5), ankle=(.115, .01, .09), toe=(.115, -.14, .04))
    return J

def mirror(p): return (-p[0], p[1], p[2])

def body_parts(J, kind):
    """list of (shape builder, region) ; region picks the material"""
    V = lambda k: Vector(J[k])
    kid = kind != 'mom'
    P = []
    hr = .175 if kid else .13
    P.append(('ell', (0, -.005, J['head'][2] + hr * .95), (hr, hr * .97, hr * 1.04), 'skin'))       # skull
    P.append(('ell', (0, -.03, J['head'][2] + hr * .55), (hr * .86, hr * .82, hr * .78), 'skin'))    # cheeks / jaw
    P.append(('cap', V('neck') - Vector((0, 0, .04)), V('head') + Vector((0, 0, .03)), hr * .36, 'skin'))
    tw = .15 if kid else .17
    P.append(('ell', (0, 0, (J['chest'][2] + J['spine'][2]) / 2 + .02), (tw, tw * .72, (J['neck'][2] - J['spine'][2]) * .62), 'top'))
    P.append(('ell', (0, 0, J['hips'][2] + .01), (tw * .95, tw * .7, .09 if kid else .12), 'bottom'))
    for s in (1, -1):
        f = (lambda k: Vector(J[k])) if s > 0 else (lambda k: Vector(mirror(J[k])))
        ar = .042 if kid else .048
        P.append(('ell', tuple(f('shoulder')), (ar * 1.22, ar * 1.12, ar * 1.18), 'top'))
        P.append(('cap', f('shoulder'), f('elbow'), ar, 'sleeve'))
        P.append(('cap', f('elbow'), f('wrist'), ar * .88, 'forearm'))
        P.append(('ell', tuple(f('hand')), (ar * .9, ar * .55, ar * 1.25), 'skin'))
        lr = .052 if kid else .065
        P.append(('cap', f('hip'), f('knee'), lr, 'bottom'))
        P.append(('cap', f('knee'), f('ankle'), lr * .82, 'shin'))
        a = f('ankle'); t = f('toe')
        P.append(('ell', tuple((a + t) / 2 + Vector((0, 0, -.005))), (lr * 1.05, (a - t).length * .62, lr * .75), 'shoe'))
    return P

# ---------------- Mom: isdal and hood fused into the one skin ----------------
def smooth(e0, e1, x):
    t = max(0., min(1., (x - e0) / (e1 - e0))); return t * t * (3 - 2 * t)

def loft(a, b, prof, sy=1., segs=40):
    """closed surface of revolution along a->b, flat-capped; prof = [(t 0..1 along the axis, radius)], y radius = r*sy"""
    a, b = Vector(a), Vector(b); L = (b - a).length
    me = bpy.data.meshes.new('loft'); bm = bmesh.new(); rings = []
    for t, r in prof:
        rings.append([bm.verts.new((math.cos(2 * math.pi * i / segs) * r, math.sin(2 * math.pi * i / segs) * r * sy, t * L)) for i in range(segs)])
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(segs):
            j = (i + 1) % segs; bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    bm.faces.new(list(reversed(rings[0]))); bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('loft', me); bpy.context.collection.objects.link(o)
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference((b - a).normalized()); o.location = a
    return o

def part_dist(p, c):
    """signed-ish distance from point p to the surface of part c, and whether p sits on a loft's end cap"""
    if c['k'] == 'ell':
        q = Vector(c['c']); s = Vector(c['s'])
        return (Vector(((p.x - q.x) / s.x, (p.y - q.y) / s.y, (p.z - q.z) / s.z)).length - 1) * min(s), False
    if c['k'] == 'cap':
        return seg_dist(p, Vector(c['a']), Vector(c['b'])) - c['r'], False
    a, b = Vector(c['a']), Vector(c['b']); ax = b - a; L = ax.length
    loc = Vector((0, 0, 1)).rotation_difference(ax.normalized()).inverted() @ (p - a)
    t = loc.z / L; tc = max(0., min(1., t)); pr = c['prof']
    for (t0, r0), (t1, r1) in zip(pr, pr[1:]):
        if t0 <= tc <= t1: R = r0 + (r1 - r0) * (tc - t0) / max(t1 - t0, 1e-9); break
    else: R = pr[-1][1]
    sy = c.get('sy', 1.); rr = math.hypot(loc.x, loc.y / sy)
    dr = (rr - R) * min(1., sy); da = max(-loc.z, loc.z - L)
    if dr > 0 and da > 0: return math.hypot(dr, da), True
    return max(dr, da), da > dr

def axis_t(p, a, b):
    a, b = Vector(a), Vector(b); ab = b - a
    return (p - a).dot(ab) / ab.length_squared

FACE_OVAL = (.098, .124, .097)   # Mom's face opening: half width, half height, centre above the head joint

def mom_parts(J):
    """Mom's body as primitives, each with its material region and its own smooth bone weights.
    The gown, the sleeves and the hood are part of the same fused skin as the face and hands, so they bend with the body."""
    hz = J['head'][2]; hr = .13; hipz = J['hips'][2]
    SC = [('hips', hipz + .05), ('spine', (J['spine'][2] + J['chest'][2]) / 2), ('chest', J['chest'][2] + .08), ('neck', J['neck'][2] + .02), ('head', hz + .03)]
    def spine_w(z):
        if z <= SC[0][1]: return {'hips': 1.}
        for (n0, z0), (n1, z1) in zip(SC, SC[1:]):
            if z <= z1: s = smooth(z0, z1, z); return {n0: 1 - s, n1: s}
        return {'head': 1.}
    def gown_w(p):
        w = spine_w(p.z)
        t = smooth(0, 1, (hipz - p.z) / (hipz - .15)) if p.z < hipz else 0.
        if t <= 0: return w
        leg, sk = .5 * t, .2 * t
        w = {k: v * (1 - leg - sk) for k, v in w.items()}
        side = smooth(-.12, .12, p.x); front = smooth(.1, -.1, p.y)
        w['thigh.L'] = leg * side; w['thigh.R'] = leg * (1 - side)
        w['skirt.F'] = sk * front; w['skirt.B'] = sk * (1 - front)
        return w
    sw = lambda p: spine_w(p.z)
    head = lambda p: {'head': 1.}
    P = []
    # the scarf's rolled edge round the face: a thin tube on the oval where skin meets cloth, so that edge reads clean
    def front_y(x, z):
        ys = []
        for c, sc in (((0, -.005, hz + hr * .95), (hr, hr * .97, hr * 1.04)), ((0, -.03, hz + hr * .55), (hr * .86, hr * .82, hr * .78)), ((0, .05, hz + .13), (.165, .16, .168))):
            k = 1 - (x / sc[0]) ** 2 - ((z - c[2]) / sc[2]) ** 2
            if k > 0: ys.append(c[1] - sc[1] * math.sqrt(k))
        if J['neck'][2] - .03 < z < hz + .03 and abs(x) < .07: ys.append(-.005 - math.sqrt(.07 ** 2 - x ** 2))
        return min(ys) if ys else -.07
    ax, az, zc = FACE_OVAL[0] + .017, FACE_OVAL[1] + .017, hz + FACE_OVAL[2]
    ring = [(ax * math.sin(a), 0, zc + az * math.cos(a)) for a in (2 * math.pi * i / 30 for i in range(30))]
    ring = [Vector((x, front_y(x, z) + .006, z)) for x, _, z in ring]
    for i in range(30):
        P.append(dict(k='cap', a=tuple(ring[i]), b=tuple(ring[(i + 1) % 30]), r=.015, reg='isdal', W=head, hd=1))
    # face: the same skull and jaw as before (eyes and mouth sit on them); the hood sits behind and around it
    P.append(dict(k='ell', c=(0, -.005, hz + hr * .95), s=(hr, hr * .97, hr * 1.04), reg='skin', W=head, hd=1))
    P.append(dict(k='ell', c=(0, -.03, hz + hr * .55), s=(hr * .86, hr * .82, hr * .78), reg='skin', W=head, hd=1))
    P.append(dict(k='ell', c=(0, .05, hz + .13), s=(.165, .16, .168), reg='isdal', W=sw, hd=1))                                  # hood
    P.append(dict(k='cap', a=(0, -.005, J['neck'][2] - .03), b=(0, -.005, hz + .03), r=.07, reg='isdal', W=sw, hd=1))           # wrap under the chin
    P.append(dict(k='ell', c=(0, .09, J['neck'][2] + .01), s=(.13, .1, .09), reg='isdal', W=sw, hd=1))                           # nape
    P.append(dict(k='ell', c=(0, .03, J['neck'][2] - .03), s=(.175, .15, .1), reg='isdal', W=sw, hd=1))                          # scarf falling from the hood to the shoulders
    # the gown: one flared shape from the hood down to the ankles
    z0, z1 = .11, hz - .01
    # (it stays a hand's width inside the hanging arms, so arms and gown only fuse at the shoulders and never pull a web)
    prof = [(.11, .33), (.135, .36), (.2, .365), (.45, .32), (.65, .262), (.8, .205), (.92, .172), (1.05, .165), (1.2, .17), (1.3, .18), (1.38, .2), (1.44, .18), (1.5, .13), (z1, .07)]
    P.append(dict(k='loft', a=(0, .01, z0), b=(0, .01, z1), prof=[((z - z0) / (z1 - z0), r) for z, r in prof], sy=.78, reg='isdal', end='isdal_in', W=gown_w))
    P.append(dict(k='ell', c=(0, .01, J['shoulder'][2] - .03), s=(.27, .16, .085), reg='isdal', W=sw, hd=1))                     # sloped shoulders
    for s, sfx in ((1, '.L'), (-1, '.R')):
        f = (lambda k: Vector(J[k])) if s > 0 else (lambda k: Vector(mirror(J[k])))
        sh, el, wr, hd = f('shoulder'), f('elbow'), f('wrist'), f('hand')
        def up_w(p, sh=sh, el=el, sfx=sfx):
            u = .5 * smooth(.6, 1., axis_t(p, sh, el)); return {'upper_arm' + sfx: 1 - u, 'forearm' + sfx: u}
        def lo_w(p, el=el, wr=wr, sfx=sfx):
            u = .5 * (1 - smooth(0, .4, axis_t(p, el, wr))); return {'upper_arm' + sfx: u, 'forearm' + sfx: 1 - u}
        def hand_w(p, wr=wr, hd=hd, sfx=sfx):
            u = smooth(-.4, .4, axis_t(p, wr, hd)); return {'forearm' + sfx: 1 - u, 'hand' + sfx: u}
        P.append(dict(k='cap', a=tuple(sh + (el - sh) * .1), b=tuple(el), r=.064, reg='isdal', W=up_w, arm=sh))          # upper sleeve
        we = wr + (wr - el).normalized() * .025
        P.append(dict(k='loft', a=tuple(el), b=tuple(we), prof=[(0, .058), (.12, .07), (.6, .08), (1, .098)], reg='isdal', end='isdal_in', W=lo_w, arm=sh))  # wide cuff
        P.append(dict(k='cap', a=tuple(wr - (hd - wr).normalized() * .04), b=tuple(hd), r=.026, reg='skin', W=hand_w, arm=sh))
        P.append(dict(k='ell', c=tuple(hd + Vector((0, -.003, -.008))), s=(.04, .025, .052), reg='skin', W=hand_w, arm=sh))
    return P

def build_mom(J, arm, palette):
    parts = mom_parts(J)
    objs = []
    for c in parts:
        if c['k'] == 'ell': objs.append(ellipsoid(c['c'], c['s']))
        elif c['k'] == 'cap': objs.append(capsule(c['a'], c['b'], c['r']))
        else: objs.append(loft(c['a'], c['b'], c['prof'], c.get('sy', 1.)))
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    skin = bpy.context.object; skin.name = 'mom_body'
    rm = skin.modifiers.new('fuse', 'REMESH'); rm.mode = 'VOXEL'; rm.voxel_size = .0105; rm.adaptivity = 0
    bpy.ops.object.modifier_apply(modifier='fuse')
    sm = skin.modifiers.new('soft', 'CORRECTIVE_SMOOTH'); sm.iterations = 6; sm.smooth_type = 'LENGTH_WEIGHTED'
    bpy.ops.object.modifier_apply(modifier='soft')
    dc = skin.modifiers.new('lod', 'DECIMATE'); dc.ratio = min(1., 5000 / max(1, len(skin.data.polygons)))
    bpy.ops.object.modifier_apply(modifier='lod')
    bpy.ops.object.shade_smooth()
    names = ['skin', 'isdal', 'isdal_in']
    hz = J['head'][2]
    def face_open(c):   # the oval left open by the headscarf: brow to chin, cheek to cheek, front only
        return c.y < -.05 and (c.x / FACE_OVAL[0]) ** 2 + ((c.z - hz - FACE_OVAL[2]) / FACE_OVAL[1]) ** 2 < 1
    for r in names: skin.data.materials.append(palette[r])
    for poly in skin.data.polygons:
        best, bd, be = None, 1e9, False
        for c in parts:
            d, on_end = part_dist(poly.center, c)
            if d < bd: bd, best, be = d, c, on_end
        reg = best.get('end', best['reg']) if be else best['reg']
        if best.get('hd'): reg = 'skin' if face_open(poly.center) else 'isdal'
        poly.material_index = names.index(reg)
    # tidy the face edge: a head triangle takes the colour most of its neighbours have
    nb = {}
    for e in skin.data.edges: nb.setdefault(e.key, [])
    for poly in skin.data.polygons:
        for ek in poly.edge_keys: nb[ek].append(poly.index)
    polys = skin.data.polygons
    for _ in range(2):
        cur = [q.material_index for q in polys]; new = cur[:]
        for q in polys:
            if q.center.z < J['neck'][2] - .08 or cur[q.index] == 2: continue
            votes = {}
            for ek in q.edge_keys:
                for o in nb[ek]:
                    if o != q.index and cur[o] != 2: votes[cur[o]] = votes.get(cur[o], 0) + 1
            if votes:
                m = max(votes, key=votes.get)
                if votes[m] >= 2 and m != cur[q.index]: new[q.index] = m
        for q in polys: q.material_index = new[q.index]
    # weights: each part has its own smooth weights; where parts fuse, blend them by how close the vertex is to each surface
    groups = {}
    for v in skin.data.vertices:
        p = v.co; ds = [part_dist(p, c)[0] for c in parts]; dm = min(ds)
        acc = {}
        own = parts[ds.index(dm)].get('arm')
        for c, d in zip(parts, ds):
            a = math.exp(-((d - dm) / .03) ** 2)
            if c.get('arm') is not own:   # arm and body only share weights around the shoulder joint
                sh = c.get('arm') or own; a *= 1 - smooth(.08, .15, (p - sh).length)
            if a < .01: continue
            for k, w in c['W'](p).items(): acc[k] = acc.get(k, 0) + a * w
        tot = sum(acc.values())
        for k, w in acc.items():
            if w / tot < .01: continue
            if k not in groups: groups[k] = skin.vertex_groups.new(name=k)
            groups[k].add([v.index], w / tot, 'REPLACE')
    md = skin.modifiers.new('rig', 'ARMATURE'); md.object = arm; skin.parent = arm
    return skin

def build_skin(name, J, kind, palette):
    objs, regions = [], []
    for p in body_parts(J, kind):
        if p[0] == 'ell': o = ellipsoid(p[1], p[2])
        else: o = capsule(p[1], p[2], p[3])
        objs.append(o); regions.append(p)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    skin = bpy.context.object; skin.name = name + '_body'
    rm = skin.modifiers.new('fuse', 'REMESH'); rm.mode = 'VOXEL'; rm.voxel_size = .011 if kind != 'mom' else .014; rm.adaptivity = 0
    bpy.ops.object.modifier_apply(modifier='fuse')
    sm = skin.modifiers.new('soft', 'CORRECTIVE_SMOOTH'); sm.iterations = 6; sm.smooth_type = 'LENGTH_WEIGHTED'
    bpy.ops.object.modifier_apply(modifier='soft')
    dc = skin.modifiers.new('lod', 'DECIMATE'); dc.ratio = .22
    bpy.ops.object.modifier_apply(modifier='lod')
    bpy.ops.object.shade_smooth()
    # colour regions: nearest original part centre, weighted by the part's size
    names = list(dict.fromkeys(p[-1] for p in regions))
    for r in names: skin.data.materials.append(palette[r])
    idx = {r: i for i, r in enumerate(names)}
    parts = body_parts(J, kind)
    for poly in skin.data.polygons:
        c = poly.center; best, bd = None, 1e9
        for p in parts:
            if p[0] == 'ell':
                q = Vector(p[1]); s = Vector(p[2]); d = Vector(((c.x - q.x) / s.x, (c.y - q.y) / s.y, (c.z - q.z) / s.z)).length - 1
                d *= min(s)
            else: d = seg_dist(c, Vector(p[1]), Vector(p[2])) - p[3]
            if d < bd: bd, best = d, p[-1]
        poly.material_index = idx.get(best, 0)
    return skin

def add_rig(name, J, kind):
    bpy.ops.object.armature_add(location=(0, 0, 0))
    arm = bpy.context.object; arm.name = name + '_rig'; arm.data.name = name + '_rig'
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones
    eb.remove(eb[0])
    def B(n, h, t, parent=None, roll=0):
        b = eb.new(n); b.head = Vector(h); b.tail = Vector(t); b.roll = roll
        if parent: b.parent = eb[parent]; b.use_connect = False
        return b
    B('root', (0, 0, 0), (0, .2, 0))
    B('hips', J['hips'], J['spine'], 'root')
    B('spine', J['spine'], J['chest'], 'hips')
    B('chest', J['chest'], J['neck'], 'spine')
    B('neck', J['neck'], J['head'], 'chest')
    B('head', J['head'], J['headtop'], 'neck')
    hz = J['head'][2]
    for s, sfx in ((1, '.L'), (-1, '.R')):
        f = (lambda k: J[k]) if s > 0 else (lambda k: mirror(J[k]))
        B('upper_arm' + sfx, f('shoulder'), f('elbow'), 'chest')
        B('forearm' + sfx, f('elbow'), f('wrist'), 'upper_arm' + sfx)
        B('hand' + sfx, f('wrist'), f('hand'), 'forearm' + sfx)
        B('thigh' + sfx, f('hip'), f('knee'), 'hips')
        B('shin' + sfx, f('knee'), f('ankle'), 'thigh' + sfx)
        B('foot' + sfx, f('ankle'), f('toe'), 'shin' + sfx)
        B('brow' + sfx, (s * .06, -.2 if kind != 'mom' else -.15, hz + (.25 if kind != 'mom' else .19)), (s * .06, -.26, hz + (.25 if kind != 'mom' else .19)), 'head')
    B('mouth', (0, -.19 if kind != 'mom' else -.14, hz + (.1 if kind != 'mom' else .08)), (0, -.25, hz + .1), 'head')
    if kind == 'girl': B('pony', (0, .16, hz + .26), (0, .24, hz + .08), 'head')
    if kind == 'mom':
        B('skirt.F', (0, -.05, J['hips'][2]), (0, -.3, .15), 'hips'); B('skirt.B', (0, .05, J['hips'][2]), (0, .3, .15), 'hips')
    bpy.ops.object.mode_set(mode='OBJECT')
    return arm

DEFORM = ['hips', 'spine', 'chest', 'neck', 'head'] + [b + s for b in ('upper_arm', 'forearm', 'hand', 'thigh', 'shin', 'foot') for s in ('.L', '.R')]

def weight(obj, arm, bones=DEFORM, falloff=.045, only=None):
    """smooth weights by distance to each bone segment (blends across joints, no seams)"""
    segs = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones if b.name in bones}
    groups = {n: obj.vertex_groups.new(name=n) for n in segs}
    for v in obj.data.vertices:
        p = obj.matrix_world @ v.co
        if only: n = only(p)
        else: n = None
        ds = sorted(((seg_dist(p, a, b), k) for k, (a, b) in segs.items()))
        if n: groups[n].add([v.index], 1, 'REPLACE'); continue
        d0 = ds[0][0]; ws = [(k, math.exp(-((d - d0) / falloff) ** 2)) for d, k in ds[:3]]
        tot = sum(w for _, w in ws)
        for k, w in ws:
            if w / tot > .02: groups[k].add([v.index], w / tot, 'REPLACE')
    md = obj.modifiers.new('rig', 'ARMATURE'); md.object = arm; obj.parent = arm

def rigid(obj, arm, bone):
    obj.parent = arm; g = obj.vertex_groups.new(name=bone); g.add([v.index for v in obj.data.vertices], 1, 'REPLACE')
    md = obj.modifiers.new('rig', 'ARMATURE'); md.object = arm

def join_into(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.object; o.name = name; bpy.ops.object.shade_smooth(); return o

def face(J, kind, arm, palette, angry):
    """eyes (white, iris, pupil, glint), brows, nose, mouth"""
    hz = J['head'][2]; kid = kind != 'mom'; hr = .175 if kid else .13
    fy = -hr * .93; ez = hz + hr * (1.02 if kid else .98)
    parts = []
    for s, sfx in ((1, '.L'), (-1, '.R')):
        ex = s * hr * .4
        w = ellipsoid((ex, fy + .01, ez), (hr * .2, hr * .1, hr * .25)); w.data.materials.append(palette['eye']); parts.append(('head', w))
        i = ellipsoid((ex - s * .004, fy - .006, ez - .004), (hr * .13, hr * .06, hr * .15)); i.data.materials.append(palette['iris']); parts.append(('head', i))
        p = ellipsoid((ex - s * .004, fy - .012, ez - .004), (hr * .07, hr * .04, hr * .08)); p.data.materials.append(palette['pupil']); parts.append(('head', p))
        g = ellipsoid((ex + .01, fy - .018, ez + .012), (hr * .03, hr * .02, hr * .03)); g.data.materials.append(palette['eye']); parts.append(('head', g))
        b = capsule((ex - s * hr * .18, fy - .004, ez + hr * .33), (ex + s * hr * .18, fy - .004, ez + hr * (.33 + (.12 if angry else -.02))), hr * .05)
        b.data.materials.append(palette['brow']); parts.append(('brow' + sfx, b))
    n = ellipsoid((0, fy - .02, ez - hr * .28), (hr * .13, hr * .12, hr * .1)); n.data.materials.append(palette['skin']); parts.append(('head', n))
    m = ellipsoid((0, fy + .005, ez - hr * .6), (hr * .26, hr * .06, hr * (.12 if angry else .09))); m.data.materials.append(palette['mouth']); parts.append(('mouth', m))
    out = []
    for bone, o in parts:
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); bpy.ops.object.shade_smooth()
        rigid(o, arm, bone); out.append(o)
    return out

def hair_cap(hz, hr, front, back, thick=.018):
    """hair that hugs the skull: the skull ellipsoid grown a little, cut along a hairline that is high at the
    forehead (front) and low at the nape (back), then given thickness so no skin shows through the top"""
    c = Vector((0, -.005, hz + hr * .95))
    o = ellipsoid(tuple(c), (hr * 1.06, hr * 1.04, hr * 1.1), segs=40)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.transform_apply(location=False, scale=True)
    bm = bmesh.new(); bm.from_mesh(o.data)
    kill = []
    for v in bm.verts:
        w = o.matrix_world @ v.co; t = max(-1, min(1, (w.y - c.y) / hr))   # -1 front .. +1 back
        zc = hz + hr * ((front + back) / 2 - t * (front - back) / 2)
        if w.z < zc: kill.append(v)
    bmesh.ops.delete(bm, geom=kill, context='VERTS'); bm.to_mesh(o.data); bm.free()
    sd = o.modifiers.new('thick', 'SOLIDIFY'); sd.thickness = thick; sd.offset = 1
    bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='thick')
    return o

def hair_and_cloth(J, kind, arm, palette):
    hz = J['head'][2]; kid = kind != 'mom'; hr = .175 if kid else .13
    objs = []
    if kind == 'boy':
        cap = hair_cap(hz, hr, front=1.42, back=.5)
        fringe = ellipsoid((0, -hr * .8, hz + hr * 1.52), (hr * .84, hr * .28, hr * .22)); fringe.rotation_euler = (-.45, 0, 0)
        crown = capsule((.01, .02, hz + hr * 1.9), (.04, .05, hz + hr * 2.08), hr * .09)
        h = join_into([cap, fringe, crown], 'boy_hair'); h.data.materials.append(palette['hair']); rigid(h, arm, 'head'); objs.append(h)
    if kind == 'girl':
        cap = hair_cap(hz, hr, front=1.38, back=.35)
        back = ellipsoid((0, .06, hz + hr * .55), (hr * .98, hr * .7, hr * .9))
        fr = capsule((-.09, -hr * .86, hz + hr * 1.45), (.07, -hr * .95, hz + hr * 1.3), hr * .2)
        h = join_into([cap, back, fr], 'girl_hair'); h.data.materials.append(palette['hair']); rigid(h, arm, 'head'); objs.append(h)
        pony = join_into([capsule((0, .17, hz + hr * 1.5), (0, .27, hz + hr * .7), hr * .26), ellipsoid((0, .16, hz + hr * 1.52), (hr * .2, hr * .2, hr * .2))], 'girl_pony')
        pony.data.materials.append(palette['hair']); rigid(pony, arm, 'pony'); objs.append(pony)
        for s in (1, -1):
            bw = ellipsoid((s * .05, .12, hz + hr * 1.72), (hr * .22, hr * .09, hr * .14)); bw.rotation_euler = (0, s * .4, 0)
            bw = join_into([bw], 'bow' + str(s)); bw.data.materials.append(palette['bow']); rigid(bw, arm, 'head'); objs.append(bw)
    if kind == 'mom':
        # the isdal and the hood are part of Mom's skin (build_mom). Under the gown: plain legs and shoes, each rigid on
        # its own bone, so whatever peeks out under the hem when she runs never stretches
        for s in (1, -1):
            sfx = '.L' if s > 0 else '.R'
            f = (lambda k: Vector(J[k])) if s > 0 else (lambda k: Vector(mirror(J[k])))
            for bone, o in (('thigh' + sfx, capsule(f('hip'), f('knee'), .052, 16)), ('shin' + sfx, capsule(f('knee'), f('ankle'), .042, 16))):
                o = join_into([o], 'mom_' + bone); o.data.materials.append(palette['shin']); rigid(o, arm, bone); objs.append(o)
            a = f('ankle'); t = f('toe')
            sh = ellipsoid(tuple((a + t) / 2 + Vector((0, -.01, -.01))), (.06, (a - t).length * .62, .045), segs=16)
            sh = join_into([sh], 'mom_shoe' + sfx); sh.data.materials.append(palette['shoe']); rigid(sh, arm, 'foot' + sfx); objs.append(sh)
    return objs

# ---------------- animation ----------------
def key(arm, f, poses):
    for bn, rot in poses.items():
        pb = arm.pose.bones.get(bn)
        if not pb: continue
        if bn == 'root_loc':
            continue
        pb.rotation_mode = 'XYZ'; pb.rotation_euler = Euler(rot); pb.keyframe_insert('rotation_euler', frame=f)

def keyloc(arm, bn, f, loc):
    pb = arm.pose.bones[bn]; pb.location = loc; pb.keyframe_insert('location', frame=f)

def keyscale(arm, bn, f, s):
    pb = arm.pose.bones.get(bn)
    if pb: pb.scale = s; pb.keyframe_insert('scale', frame=f)

def action(arm, name, frames, fn, loop=True):
    a = bpy.data.actions.new(name); arm.animation_data_create(); arm.animation_data.action = a
    for pb in arm.pose.bones: pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    for f in range(0, frames + 1, 2 if frames > 8 else 1):
        fn(f / frames, f)
    a.use_fake_user = True
    t = arm.animation_data.nla_tracks.new(); t.name = name; t.strips.new(name, 0, a); arm.animation_data.action = None
    return a

def anims(arm, kind):
    mom = kind == 'mom'
    # build poses explicitly (clearer than one big expression)
    def run(t, f):
        s = math.sin(t * 2 * math.pi); c = math.cos(t * 2 * math.pi); a = .75 if not mom else .45
        P = {'thigh.L': (-s * a, 0, 0), 'thigh.R': (s * a, 0, 0),
             'shin.L': (max(0, s) * 1.35 * a + .15, 0, 0), 'shin.R': (max(0, -s) * 1.35 * a + .15, 0, 0),
             'foot.L': (-.25 * s, 0, 0), 'foot.R': (.25 * s, 0, 0),
             'upper_arm.L': (s * .9 * a, 0, 0), 'forearm.L': (-1.0, 0, 0),
             'spine': (.12, -.1 * s, 0), 'chest': (0, -.12 * s, 0), 'neck': (-.05, .08 * s, 0), 'hips': (0, .08 * s, 0)}
        if mom: P.update({'upper_arm.R': (-2.6 + .5 * c, 0, 0), 'forearm.R': (-.4 - .3 * c, 0, 0), 'upper_arm.L': (.3, 0, .3), 'forearm.L': (-.6, 0, 0)})
        else: P.update({'upper_arm.R': (-s * .9 * a, 0, 0), 'forearm.R': (-1.0, 0, 0)})
        key(arm, f, P); keyloc(arm, 'hips', f, (0, abs(c) * .04, 0))
        if 'pony' in arm.pose.bones: key(arm, f, {'pony': (.3 * s, 0, .2 * c)})
        if mom: key(arm, f, {'skirt.F': (.15 * s, 0, 0), 'skirt.B': (-.15 * s, 0, 0)})
        keyscale(arm, 'mouth', f, (1, 1, 1 + (abs(s) * 1.5 if mom else .3)))
    action(arm, 'Run', 16, run)
    def idle(t, f):
        b = math.sin(t * 2 * math.pi)
        key(arm, f, {'chest': (.02 * b, 0, 0), 'head': (0, .06 * b, 0), 'upper_arm.L': (0, 0, -.08), 'upper_arm.R': (0, 0, .08), 'forearm.L': (-.15, 0, 0), 'forearm.R': (-.15, 0, 0)})
        keyscale(arm, 'brow.L', f, (1, 1, 1)); keyscale(arm, 'brow.R', f, (1, 1, 1))
    action(arm, 'Idle', 48, idle)
    lk = .5 if mom else 1.   # Mom's long gown: smaller leg lifts so knees stay inside it
    def jump(t, f):  # takeoff, tuck, reach for landing
        up, down = t < .2, t > .72
        key(arm, f, {'thigh.L': (lk * (.15 if up else -.35 if down else -1.0), 0, 0), 'thigh.R': (lk * (-.35 if up else .2 if down else -.5), 0, 0),
                     'shin.L': (lk * (.15 if up else .45 if down else 1.4), 0, 0), 'shin.R': (lk * (.6 if up else .3 if down else .9), 0, 0),
                     'upper_arm.L': (-2.8 if up else -1.2 if down else -2.3, 0, .3), 'upper_arm.R': (-2.8 if up else -1.2 if down else -2.3, 0, -.3),
                     'spine': (-.1 if up else .25, 0, 0), 'head': (-.15 if up else 0, 0, 0)})
    action(arm, 'Jump', 16, jump, loop=False)
    def slide(t, f):
        key(arm, f, {'hips': (-1.1, 0, 0), 'thigh.L': (1.2 * (.6 if mom else 1), 0, 0), 'thigh.R': (1.2 * (.6 if mom else 1), 0, 0), 'shin.L': (.1, 0, 0), 'shin.R': (.1, 0, 0),
                     'upper_arm.L': (-2.9, 0, .4), 'upper_arm.R': (-2.9, 0, -.4), 'head': (.5, 0, 0)})
    action(arm, 'Slide', 12, slide, loop=False)
    def stumble(t, f):
        w = math.sin(t * 6 * math.pi); k = 1 - t
        key(arm, f, {'spine': (.5 * k, 0, 0), 'head': (.3 * k, 0, .15 * w * k), 'upper_arm.L': (-2.2 + .7 * w * k, 0, .7 * k), 'upper_arm.R': (-2.2 - .7 * w * k, 0, -.7 * k),
                     'thigh.L': (-.4 * w, 0, 0), 'thigh.R': (.4 * w, 0, 0)})
    action(arm, 'Stumble', 20, stumble, loop=False)
    def look(t, f):
        k = math.sin(t * math.pi)
        key(arm, f, {'head': (0, 0, 1.2 * k), 'chest': (0, 0, .35 * k), 'upper_arm.L': (-1.5 * k, 0, .6 * k), 'forearm.L': (-.3 - .35 * math.sin(t * 12 * math.pi) * k, 0, 0)})
        keyscale(arm, 'mouth', f, (1, 1, 1 + 2.2 * k * abs(math.sin(t * 10 * math.pi))))
    action(arm, 'LookBackLaugh', 26, look, loop=False)
    if mom:
        def throw(t, f):
            if t < .3: e = t / .3; P = {'upper_arm.R': (-2.6 - .7 * e, 0, -.2 * e), 'forearm.R': (-.3 - 1.2 * e, 0, 0), 'chest': (0, 0, -.35 * e)}
            else: e = min(1, (t - .3) / .35); P = {'upper_arm.R': (-3.3 + 2.6 * e, 0, -.2 * (1 - e)), 'forearm.R': (-1.5 + 1.4 * e, 0, 0), 'chest': (0, 0, -.35 + .65 * e)}
            key(arm, f, P); keyscale(arm, 'mouth', f, (1, 1, 2.4))
        action(arm, 'Throw', 16, throw, loop=False)
    def poses(name, P):
        def p(t, f): key(arm, f, P)
        action(arm, name, 1, p, loop=False)
    poses('Pose_Suspicious', {'head': (.1, 0, .35), 'brow.L': (0, 0, .3), 'upper_arm.L': (-.6, 0, .5), 'forearm.L': (-1.6, 0, 0)})
    poses('Pose_MockOutrage', {'upper_arm.L': (-2.5, 0, .6), 'upper_arm.R': (-2.5, 0, -.6), 'forearm.L': (-.6, 0, 0), 'forearm.R': (-.6, 0, 0), 'spine': (-.15, 0, 0)})
    poses('Pose_RelievedGrin', {'spine': (.3, 0, 0), 'upper_arm.L': (.2, 0, .3), 'upper_arm.R': (.2, 0, -.3), 'head': (-.2, 0, 0)})

# ---------------- characters ----------------
PAL = {
    'boy': dict(skin=0xe0ac7e, top=0xe53935, sleeve=0xe53935, forearm=0xe0ac7e, bottom=0x2f3b52, shin=0x2f3b52, shoe=0xfafafa, hair=0x2b1d14),
    'girl': dict(skin=0xe4b48a, top=0xec407a, sleeve=0xec407a, forearm=0xe4b48a, bottom=0x7986cb, shin=0x7986cb, shoe=0xffffff, hair=0x4e342e, bow=0xfdd835),
    'mom': dict(skin=0xd9a066, isdal=0xf4f0e8, isdal_in=0xd2cabb, shin=0xe6e0d4, shoe=0x6d4c41),
}

def lights_and_camera():
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.device = 'CPU'
    sc.render.resolution_x, sc.render.resolution_y = 600, 900; sc.render.film_transparent = False
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.62, .8, .92, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
    bpy.ops.object.light_add(type='SUN', location=(2, -3, 4)); sun = bpy.context.object; sun.data.energy = 3.2; sun.rotation_euler = (.75, .15, .5)
    bpy.ops.object.light_add(type='AREA', location=(-1.5, 2.5, 2.4)); rim = bpy.context.object; rim.data.energy = 120; rim.data.size = 2; rim.rotation_euler = (-1.0, 0, -2.6)
    bpy.ops.mesh.primitive_plane_add(size=8); fl = bpy.context.object; fl.data.materials.append(mat('floor', hexc(0xe6dcc6), .9))
    bpy.ops.object.camera_add(); cam = bpy.context.object; sc.camera = cam; cam.data.lens = 70
    return cam

def shoot(cam, target_h, name, angle, zoom=1.0, look_z=None):
    d = (5.2 if target_h > 1.6 else 4.2) * zoom
    lz = look_z if look_z is not None else target_h * .52
    cam.location = (math.sin(angle) * d, -math.cos(angle) * d, lz + .25 * zoom)
    direction = Vector((0, 0, lz)) - cam.location
    cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.render.filepath = os.path.join(OUT, name + '.png')
    bpy.ops.render.render(write_still=True)

def build(kind):
    clear()
    J = mom_plan() if kind == 'mom' else kid_plan(kind == 'girl')
    pal = {k: mat(kind + '_' + k, hexc(v)) for k, v in PAL[kind].items()}
    pal.update(eye=mat('eye', hexc(0xffffff), .2), iris=mat('iris', hexc(0x5d4037), .2), pupil=mat('pupil', hexc(0x111111), .1),
               brow=mat(kind + '_brow', hexc(0x3e2723 if kind == 'mom' else PAL[kind]['hair'])), mouth=mat('mouth', hexc(0x6d1f1f)))
    arm = add_rig(kind, J, kind)
    if kind == 'mom':
        for k in ('isdal', 'isdal_in'):   # matte, fully opaque cloth: no glassy highlights
            b = pal[k].node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .88
            for n, v in (('Specular IOR Level', .2), ('Sheen Weight', .35), ('Transmission Weight', 0.), ('Alpha', 1.)):
                if n in b.inputs: b.inputs[n].default_value = v
        build_mom(J, arm, pal)
    else:
        body = build_skin(kind, J, kind, pal)
        weight(body, arm, only=lambda p: 'head' if p.z > J['head'][2] + .02 else None)
    face(J, kind, arm, pal, angry=kind == 'mom')
    hair_and_cloth(J, kind, arm, pal)
    anims(arm, kind)
    for t in arm.animation_data.nla_tracks: t.mute = True   # shots show one clip at a time; rest pose otherwise
    H = J['headtop'][2]
    cam = lights_and_camera()
    for nm, ang in (('front', .35), ('side', 1.57), ('back', math.pi + .4)):
        shoot(cam, H, f'{kind}-{nm}', ang)
    shoot(cam, H, f'{kind}-face', .2, zoom=.32, look_z=J['head'][2] + .12)
    for act, fr in (('Run', 4), ('Jump', 8), ('LookBackLaugh', 13), ('Throw', 5)):
        a = bpy.data.actions.get(act)
        if not a: continue
        for pb in arm.pose.bones: pb.rotation_euler = (0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)   # no pose left over from the last clip
        arm.animation_data.action = a; bpy.context.scene.frame_set(fr)
        shoot(cam, H, f'{kind}-{act.lower()}', .6)
    arm.animation_data.action = None
    for t in arm.animation_data.nla_tracks: t.mute = False
    for o in [o for o in bpy.data.objects if o.name.startswith('Plane') or o.type in ('CAMERA', 'LIGHT')]:
        bpy.data.objects.remove(o, do_unlink=True)   # the preview floor must never ship with the character (it rode along as a slab)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, kind + '.blend'))
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, kind + '.fbx'), use_selection=False, object_types={'ARMATURE', 'MESH'},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_nla_strips=True, bake_anim_use_all_actions=False, path_mode='COPY', embed_textures=True)
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, kind + '.glb'), export_format='GLB', export_animations=True, export_animation_mode='NLA_TRACKS')
    stats = sum(len(o.data.polygons) for o in bpy.data.objects if o.type == 'MESH')
    print(f'CHAR {kind}: tris~{stats * 2} bones={len(arm.data.bones)} actions={[a.name for a in bpy.data.actions]}')

if __name__ == '__main__':
    for k in (sys.argv[sys.argv.index('--') + 2:] if '--' in sys.argv and len(sys.argv) > sys.argv.index('--') + 2 else ['boy', 'girl', 'mom']):
        build(k)
    print('BLENDER BUILD OK')
