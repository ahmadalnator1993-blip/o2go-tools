"""Builds the V3 cast of Run From Your Mom from cast_spec.py: 16 playable kids, the family and street people,
the football kids and little sister, pets, the six rides and the slipper prop.
Run headless:  blender -b --factory-startup -P build_cast.py -- <out dir> <id or group ...>
Groups: boys girls adults others. Writes <out>/<id>.blend (editable), <id>.fbx (rig, LOD0 and LOD1, every clip) and previews.

Method (same as build_characters.py): the body is sculpted from overlapping primitives, fused by a voxel remesh into one
seamless skin, re-coloured per region (clothes, socks, stripes and patterns come from the region map), weighted to a
game rig, then hair, faces, hats and accessories are added as rigid parts on their bones. Every design is original.
"""
import bpy, bmesh, sys, os, math, random, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_characters as BC
from cast_spec import ALL, GROUPS
from mathutils import Vector, Euler, Matrix

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['out/cast']
OUT = os.path.abspath(ARGS[0]); os.makedirs(OUT, exist_ok=True)
PREV = os.path.join(OUT, 'previews'); os.makedirs(PREV, exist_ok=True)

# ------------------------------------------------------------------ materials
_MATS = {}
def M(h, rough=.6, name=None, emit=0., metal=0.):
    key = (h, rough, emit, metal, name)
    if key in _MATS: return _MATS[key]
    rgb = BC.hexc(h)
    m = bpy.data.materials.new(name or 'c%06x' % h)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*rgb, 1); b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    if emit > 0:
        for n in ('Emission Color', 'Emission'):
            if n in b.inputs: b.inputs[n].default_value = (*rgb, 1)
        if 'Emission Strength' in b.inputs: b.inputs['Emission Strength'].default_value = emit
    if 'Specular IOR Level' in b.inputs: b.inputs['Specular IOR Level'].default_value = .3
    m.diffuse_color = (*rgb, 1); m.roughness = rough
    _MATS[key] = m
    return m

def paint(o, h, **kw):
    o.data.materials.clear(); o.data.materials.append(M(h, **kw)); return o

def apply_all(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o

def join(objs, name):
    objs = [o for o in objs if o]
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.object; o.name = name; return o

def smooth_shade(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.shade_smooth()

def ell(c, s, segs=20): return BC.ellipsoid(tuple(c), tuple(s), segs)
def cap(a, b, r, segs=16): return BC.capsule(tuple(a), tuple(b), r, segs)

def torus(c, R, r, rot=(0, 0, 0), seg=(32, 10)):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=seg[0], minor_segments=seg[1], location=tuple(c), rotation=tuple(rot))
    return bpy.context.object

def cyl(c, r, d, rot=(0, 0, 0), n=20, fill='NGON'):
    bpy.ops.mesh.primitive_cylinder_add(vertices=n, radius=r, depth=d, end_fill_type=fill, location=tuple(c), rotation=tuple(rot))
    return bpy.context.object

def cone(c, r1, r2, d, rot=(0, 0, 0), n=8, fill='NGON'):
    bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r1, radius2=r2, depth=d, end_fill_type=fill, location=tuple(c), rotation=tuple(rot))
    return bpy.context.object

def box(c, s, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=tuple(c), rotation=tuple(rot)); o = bpy.context.object; o.scale = s; return o

def aim(o, d):
    """turn an object built along +Z so it points along d"""
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(Vector(d).normalized())

def shell(center, size, keep, thick=.012, segs=36):
    """an ellipsoid shell: the vertices where keep(world point) is False are cut away, then given thickness"""
    o = ell(center, size, segs); apply_all(o)
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not keep(v.co)], context='VERTS')
    bm.to_mesh(o.data); bm.free()
    sd = o.modifiers.new('t', 'SOLIDIFY'); sd.thickness = thick; sd.offset = 1
    bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='t')
    return o

def fib(n):
    g = math.pi * (3 - math.sqrt(5))
    for i in range(n):
        z = 1 - 2 * (i + .5) / n; r = math.sqrt(max(0, 1 - z * z)); a = i * g
        yield Vector((math.cos(a) * r, math.sin(a) * r, z))

# ------------------------------------------------------------------ flat decals (bolt, star ...)
def star_pts(n=5, ro=.5, ri=.22, rot=math.pi / 2):
    return [((ro if i % 2 == 0 else ri) * math.cos(rot + i * math.pi / n), (ro if i % 2 == 0 else ri) * math.sin(rot + i * math.pi / n)) for i in range(2 * n)]

def circle_pts(r=.5, n=18, cx=0, cy=0):
    return [(cx + r * math.cos(2 * math.pi * i / n), cy + r * math.sin(2 * math.pi * i / n)) for i in range(n)]

SHAPES = {
    'bolt': [[(-.12, .5), (.3, .5), (.08, .12), (.32, .12), (-.22, -.5), (-.02, -.04), (-.26, -.04)]],
    'star': [star_pts()],
    'chevron': [[(-.5, -.05), (0, .3), (.5, -.05), (.5, -.25), (0, .1), (-.5, -.25)], [(-.5, -.38), (0, -.03), (.5, -.38), (.5, -.58), (0, -.23), (-.5, -.58)]],
    'arrow': [[(-.14, -.5), (.14, -.5), (.14, .08), (.38, .08), (0, .5), (-.38, .08), (-.14, .08)]],
    'shield': [[(-.42, .45), (.42, .45), (.42, .02), (0, -.5), (-.42, .02)]],
    'eye': [[(-.5, 0), (-.25, .22), (0, .28), (.25, .22), (.5, 0), (.25, -.22), (0, -.28), (-.25, -.22)]],
    's': [circle_pts(.45)],
    'drop': [[(0, .5)] + [(.3 * math.cos(a), -.12 + .3 * math.sin(a)) for a in [math.pi * (i / 10.) - math.pi * .1 for i in range(12, -1, -1)]]],
    'num7': [[(-.35, .5), (.35, .5), (.35, .34), (-.02, -.5), (-.24, -.5), (.1, .32), (-.35, .32)]],
    'num11': [[(-.38, .3), (-.2, .5), (-.08, .5), (-.08, -.5), (-.24, -.5), (-.24, .25)], [(.08, .3), (.26, .5), (.38, .5), (.38, -.5), (.22, -.5), (.22, .25)]],
    'wing': [[(0, .12), (.58, .48), (.5, .3), (.68, .28), (.56, .1), (.66, .02), (.48, -.12), (0, -.12)]],
}

def flat(polys, c, sc, h, thick=.008, curve=.12, back=False, rot=0.):
    """flat badge in the XZ plane at c facing -Y (or +Y when back), bent to hug a body of radius `curve`"""
    me = bpy.data.meshes.new('decal'); bm = bmesh.new()
    sgn = 1 if back else -1
    for poly in polys:
        pts = []
        for u, v in poly:
            uu, vv = u * math.cos(rot) - v * math.sin(rot), u * math.sin(rot) + v * math.cos(rot)
            x = uu * sc * (-1 if back else 1); z = vv * sc
            y = -sgn * (x * x) / (2 * curve) if curve else 0
            pts.append((c[0] + x, c[1] + y, c[2] + z))
        vs = [bm.verts.new(p) for p in pts]
        f = bm.faces.new(vs if not back else list(reversed(vs)))
        ext = bmesh.ops.extrude_face_region(bm, geom=[f])
        nv = [e for e in ext['geom'] if isinstance(e, bmesh.types.BMVert)]
        bmesh.ops.translate(bm, verts=nv, vec=(0, -sgn * thick, 0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='BEAUTY', ngon_method='BEAUTY')
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('decal', me); bpy.context.collection.objects.link(o)
    return paint(o, h, rough=.5)

# ------------------------------------------------------------------ body plans
def plan(sp):
    adult = sp.get('adult'); girl = sp.get('girl')
    if adult:
        J = dict(hips=(0, 0, .95), spine=(0, 0, 1.08), chest=(0, 0, 1.28), neck=(0, 0, 1.47), head=(0, 0, 1.55), headtop=(0, 0, 1.87),
                 shoulder=(.19 if girl else .21, 0, 1.42), elbow=(.25, .01, 1.15), wrist=(.28, -.01, .9), hand=(.29, -.02, .82),
                 hip=(.1, 0, .9), knee=(.105, -.01, .5), ankle=(.105, .01, .09), toe=(.105, -.15, .04))
        s = sp.get('height', 1.) * (.95 if girl else 1.); hr = .145
    else:
        J = dict(hips=(0, 0, .5), spine=(0, 0, .58), chest=(0, 0, .7), neck=(0, 0, .82), head=(0, 0, .9), headtop=(0, 0, 1.33),
                 shoulder=(.15 if girl else .16, 0, .79), elbow=(.205, .01, .63), wrist=(.23, -.01, .49), hand=(.24, -.02, .43),
                 hip=(.08, 0, .47), knee=(.085, -.01, .27), ankle=(.085, .01, .075), toe=(.085, -.13, .035))
        s = sp.get('scale', 1.); hr = .205
    J = {k: (v[0] * s, v[1] * s, v[2] * s) for k, v in J.items()}
    return J, hr * s, s

def mir(p): return (-p[0], p[1], p[2])
def V(p): return Vector(p)

def torso_dims(sp, s):
    adult = sp.get('adult'); b = sp.get('build', 'normal')
    tw = (.17 if not sp.get('girl') else .155) if adult else (.14 if sp.get('girl') else .145)
    if b == 'slim': tw *= .93
    if b == 'chubby': tw *= 1.12
    belly = {'belly': 1.35, 'chubby': 1.25}.get(b, 1.)
    return tw * s, belly

def body_parts(sp, J, hr, s):
    """the fused skin as parts: {'k': ell|cap|loft, ..., 'reg': region}"""
    adult = sp.get('adult'); top = sp['top']; bot = sp.get('bottom', {}); P = []
    E = lambda c, sz, reg, **kw: P.append(dict(k='ell', c=tuple(c), s=tuple(sz), reg=reg, **kw))
    C = lambda a, b, r, reg, **kw: P.append(dict(k='cap', a=tuple(a), b=tuple(b), r=r, reg=reg, **kw))
    L = lambda a, b, prof, reg, sy=1., **kw: P.append(dict(k='loft', a=tuple(a), b=tuple(b), prof=prof, sy=sy, reg=reg, **kw))
    hz = J['head'][2]
    E((0, -.005, hz + hr * .95), (hr, hr * .96, hr * (1.02 if adult else 1.)), 'skin')
    E((0, -.035 * s, hz + hr * .55), (hr * .86, hr * .8, hr * (.8 if adult else .72)), 'skin')
    C(V(J['neck']) - Vector((0, 0, .03 * s)), V(J['head']) + Vector((0, 0, .04 * s)), hr * (.4 if adult else .3), 'skin')
    tw, bb = torso_dims(sp, s)
    cz = (J['chest'][2] + J['spine'][2]) / 2 + .02 * s; sz = (J['neck'][2] - J['spine'][2]) * .62
    kind = top['kind']; sleeve = top.get('sleeve', 'short'); tank = kind == 'tank'
    E((0, 0, cz), (tw, tw * .72, sz), 'top')
    E((0, -tw * .08 * (bb - 1) * 3, J['spine'][2]), (tw * .93 * min(bb, 1.15), tw * .76 * bb, .11 * s * (1.25 if adult else 1)), 'top')
    E((0, 0, J['hips'][2] + .01 * s), (tw * .92, tw * .7, (.12 if adult else .085) * s), 'bottom')
    if kind == 'hoodie': E((0, tw * .66, J['neck'][2] - .015 * s), (tw * .82, tw * .36, .07 * s), 'top')
    if top.get('collar') and not adult: E((0, -tw * .42, J['neck'][2] - .035 * s), (tw * .62, tw * .34, .032 * s), 'collar')
    if top.get('vest'):
        E((0, 0, cz - .01 * s), (tw * 1.08, tw * .8, sz * 1.03), 'vest')
        E((0, -tw * .08 * (bb - 1) * 3, J['spine'][2]), (tw * 1.0 * min(bb, 1.15), tw * .84 * bb, .115 * s), 'vest')
    open_front = top.get('vest') or kind in ('varsity', 'raincoat', 'racing')
    if open_front and top.get('inner') is not None:
        fy = -tw * (.8 if top.get('vest') else .72) - .002
        C((0, fy, cz + sz * .55), (0, fy - (.02 if bb > 1.1 else 0), J['spine'][2] - .04 * s), .028 * s, 'inner')
    # skirts, tunics, coats and gowns: one flared loft from the chest down
    hipz = J['hips'][2]
    if kind == 'dress':
        L((0, 0, cz), (0, 0, J['knee'][2] + .04 * s), [(0, tw * .98), (.35, tw * .92), (.62, tw * 1.18), (1, tw * 1.6)], 'dress', sy=.82)
    if kind in ('tunic', 'raincoat'):
        L((0, 0, cz), (0, 0, (J['hip'][2] + J['knee'][2]) / 2), [(0, tw * 1.0), (.5, tw * 1.0), (1, tw * 1.22)], 'top', sy=.8)
    if kind == 'gown':
        L((0, 0, cz + .04 * s), (0, 0, J['ankle'][2] + .05 * s), [(0, tw * 1.0), (.3, tw * .96), (.5, tw * 1.15), (1, tw * 1.55)], 'dress', sy=.82)
    for sg in (1, -1):
        f = (lambda k: V(J[k])) if sg > 0 else (lambda k: V(mir(J[k])))
        ar = (.048 if adult else .043) * s * (1.08 if sp.get('build') == 'chubby' else 1)
        E(f('shoulder'), (ar * 1.25, ar * 1.15, ar * 1.2), 'skin' if tank else 'top')
        sh, el, wr = f('shoulder'), f('elbow'), f('wrist')
        if sleeve == 'short' and not tank:
            mid = sh + (el - sh) * .55
            C(sh, mid, ar * 1.06, 'sleeve'); C(mid, el, ar * .9, 'skin')
        elif sleeve == 'long' and not tank:
            C(sh, el, ar, 'sleeve')
        else:
            C(sh, el, ar * .92, 'skin')
        long_ = sleeve == 'long' and not tank
        C(el, wr, ar * (.9 if long_ else .82), 'forearm' if long_ else 'skin')
        if long_: C(wr + (el - wr).normalized() * .035 * s, wr, ar * .93, 'cuff')
        hd = f('hand')
        E(hd, (ar * .95, ar * .62, ar * 1.22), 'skin')
        C(wr + Vector((-sg * .012, -.02, -.012)) * s, wr + Vector((-sg * .02, -.05, -.045)) * s, ar * .34, 'skin')
        lr = (.062 if adult else .052) * s * (1.1 if sp.get('build') == 'chubby' else 1)
        hp, kn, an, to = f('hip'), f('knee'), f('ankle'), f('toe')
        bk = bot.get('kind', 'pants')
        if bk in ('shorts', 'cuffed'):
            hem = kn + (hp - kn) * .22
            C(hp, hem, lr * 1.08, 'bottom'); C(hem, kn, lr * .9, 'skin'); C(kn, an, lr * .8, 'skin')
            if bk == 'cuffed': C(hem, hem + Vector((0, 0, .028 * s)), lr * 1.16, 'cuffband')
        else:
            C(hp, kn, lr * (1.02 if bk in ('pants', 'joggers') else .95), 'bottom')
            C(kn, an, lr * (.84 if bk in ('pants', 'joggers') else .78), 'shin')
            if bk == 'joggers': C(an + Vector((0, 0, .03 * s)), an + Vector((0, 0, .055 * s)), lr * .86, 'shin')
        if sp.get('socks') is not None and bk in ('shorts', 'cuffed'):
            C(an - Vector((0, 0, .01 * s)), an + Vector((0, 0, .085 * s)), lr * .84, 'sock')
        foot = (an + to) / 2
        Lf = (an - to).length
        E(foot + Vector((0, -.01, -.012)) * s, (lr * 1.28, Lf * .74, lr * .86), 'shoe')
        E(Vector((foot.x, foot.y - .015 * s, .02 * s)), (lr * 1.36, Lf * .8, lr * .42), 'sole')
        E(to + Vector((0, .0, .008 * s)), (lr * 1.05, lr * .82, lr * .58), 'sole' if not sp.get('boots') else 'shoe')
        if sp.get('hightop'): C(an, an + Vector((0, 0, .085 * s)), lr * 1.12, 'trim' if sp.get('shoe_trim') else 'shoe')
        if sp.get('boots'): C(an, an + Vector((0, 0, .13 * s)), lr * 1.14, 'shoe')
    return P, tw, bb, cz, sz

LOFT_REGIONS = ('dress',)

def regions(sp):
    top, bot = sp['top'], sp.get('bottom', {})
    skin = sp['skin']; tc = top['color']; sc = top.get('sleeve_color', tc)
    bc = bot.get('color', 0x424242)
    shin = bc
    R = dict(skin=skin, top=tc, sleeve=sc, forearm=sc, cuff=top.get('cuff', sc), inner=top.get('inner', 0xffffff),
             vest=top.get('vest', tc), bottom=bc, shin=shin, cuffband=bot.get('cuff', bc), sock=sp.get('socks') or 0xffffff,
             sockstripe=sp.get('sock_stripe') or sp.get('socks') or 0xffffff, shoe=sp.get('shoes', 0x424242), sole=sp.get('sole', 0xffffff),
             trim=sp.get('shoe_trim', sp.get('shoes', 0x424242)), stripe=top.get('stripe', 0xffffff), stripe2=bot.get('stripe', 0xffffff),
             pat=top.get('pattern_color', 0xffffff), pat2=0x111111, collar=top.get('collar', tc), dress=tc,
             emb=top.get('embroidery', tc))
    if top['kind'] == 'dress': R['top'] = tc
    if bot.get('kind') == 'tights': R['bottom'] = R['shin'] = bc
    return R

def recolour(sp, skin, parts, J, hr, tw):
    """region per polygon from the nearest part, then stripes, checkers and sock bands by position and normal"""
    R = regions(sp); top = sp['top']; bot = sp.get('bottom', {})
    names = list(R.keys()); idx = {n: i for i, n in enumerate(names)}
    # named <id>_<region> so the game's outfit painter (it looks for _top, _sleeve, _bottom, _shin, _shoe) can dress the classic kids
    for n in names: skin.data.materials.append(M(R[n], rough=.45 if n in ('skin',) else .75 if n not in ('shoe', 'sole') else .5,
                                                 name='%s_%s' % (sp['id'], 'sleeve_fore' if n == 'forearm' else n)))
    hz = J['head'][2]
    for poly in skin.data.polygons:
        c = poly.center; n = poly.normal
        best, bd = 'skin', 1e9
        for p in parts:
            d = BC.part_dist(c, p)[0]
            if d < bd: bd, best = d, p['reg']
        reg = best
        side = 1 if c.x >= 0 else -1
        if top.get('stripe') and reg in ('sleeve', 'forearm') and n.x * side > .72: reg = 'stripe'
        if bot.get('stripe') and reg in ('bottom', 'shin') and n.x * side > .8: reg = 'stripe2'
        pat = top.get('pattern')
        if pat == 'stripes_h' and reg in ('top', 'dress') and c.z < J['neck'][2] - .03:
            if int(math.floor((c.z - J['hips'][2]) / (.045 * (hr / .205)))) % 2 == 0: reg = 'pat'
        if pat == 'checker_sleeves' and reg in ('sleeve', 'forearm'):
            a = math.atan2(c.y, c.x - side * .2)
            reg = 'pat2' if (int(math.floor(c.z / .03)) + int(math.floor(a / (math.pi / 4)))) % 2 == 0 else 'stripe'
        if reg == 'sock' and sp.get('sock_stripe') and int(math.floor(c.z / .016)) % 2 == 0 and c.z > J['ankle'][2] + .02: reg = 'sockstripe'
        if top.get('embroidery') and reg == 'dress':
            fz = J['ankle'][2] + .12 * (hr / .145)
            if abs(c.z - fz) < .025 or (c.z > J['chest'][2] - .02 and c.z < J['chest'][2] + .04 and abs(c.x) < tw * .5 and n.y < -.5): reg = 'emb'
        poly.material_index = idx.get(reg, 0)
    return R

def build_body(sp, J, hr, s, arm):
    parts, tw, bb, cz, sz = body_parts(sp, J, hr, s)
    objs = []
    for p in parts:
        if p['k'] == 'ell': o = ell(p['c'], p['s'], 24)
        elif p['k'] == 'cap': o = cap(p['a'], p['b'], p['r'], 20)
        else: o = BC.loft(p['a'], p['b'], p['prof'], p.get('sy', 1.))
        objs.append(o)
    skin = join(objs, sp['id'] + '_body')
    rm = skin.modifiers.new('fuse', 'REMESH'); rm.mode = 'VOXEL'; rm.voxel_size = (.0095 if not sp.get('adult') else .012) * s; rm.adaptivity = 0
    bpy.ops.object.modifier_apply(modifier='fuse')
    sm = skin.modifiers.new('soft', 'CORRECTIVE_SMOOTH'); sm.iterations = 6; sm.smooth_type = 'LENGTH_WEIGHTED'
    bpy.ops.object.modifier_apply(modifier='soft')
    dc = skin.modifiers.new('lod', 'DECIMATE'); dc.ratio = .2
    bpy.ops.object.modifier_apply(modifier='lod')
    smooth_shade(skin)
    recolour(sp, skin, parts, J, hr, tw)
    weight_body(skin, arm, J, parts)
    return skin, tw, bb, cz, sz

DEFORM = ['hips', 'spine', 'chest', 'neck', 'head'] + [b + x for b in ('upper_arm', 'forearm', 'hand', 'thigh', 'shin', 'foot') for x in ('.L', '.R')]

def weight_body(obj, arm, J, parts):
    segs = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in arm.data.bones if b.name in DEFORM}
    groups = {n: obj.vertex_groups.new(name=n) for n in segs}
    hz = J['head'][2]; hips = J['hips'][2]
    lofts = [p for p in parts if p['k'] == 'loft']
    for v in obj.data.vertices:
        p = v.co
        if p.z > hz + .02: groups['head'].add([v.index], 1, 'REPLACE'); continue
        if lofts and p.z < hips:
            ld = min(BC.part_dist(p, q)[0] for q in lofts)
            other = min(BC.part_dist(p, q)[0] for q in parts if q['k'] != 'loft')
            if ld < other - .004:
                lp = lofts[0]; a = V(lp['a']); b = V(lp['b']); t = max(0, min(1, (a.z - p.z) / max(1e-4, a.z - b.z)))
                R = max(.05, abs(p.x) + .02); side = max(-1, min(1, p.x / (R + .05)))
                k = BC.smooth(0, 1, (hips - p.z) / max(.05, hips - b.z)) * .55
                wl, wr = max(0, side) * k, max(0, -side) * k
                for n, w in (('hips', 1 - wl - wr), ('thigh.L', wl), ('thigh.R', wr)):
                    if w > .01: groups[n].add([v.index], w, 'REPLACE')
                continue
        ds = sorted(((BC.seg_dist(p, a, b), k) for k, (a, b) in segs.items()))
        d0 = ds[0][0]; ws = [(k, math.exp(-((d - d0) / .04) ** 2)) for d, k in ds[:3]]
        tot = sum(w for _, w in ws)
        for k, w in ws:
            if w / tot > .02: groups[k].add([v.index], w / tot, 'REPLACE')
    md = obj.modifiers.new('rig', 'ARMATURE'); md.object = arm; obj.parent = arm

# ------------------------------------------------------------------ rig
def add_rig(sp, J, hr, s):
    name = sp['id']
    bpy.ops.object.armature_add(location=(0, 0, 0))
    arm = bpy.context.object; arm.name = name + '_rig'; arm.data.name = name + '_rig'
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones; eb.remove(eb[0])
    def B(n, h, t, parent=None):
        b = eb.new(n); b.head = Vector(h); b.tail = Vector(t)
        if parent: b.parent = eb[parent]; b.use_connect = False
        return b
    B('root', (0, 0, 0), (0, .2 * s, 0))
    B('hips', J['hips'], J['spine'], 'root'); B('spine', J['spine'], J['chest'], 'hips'); B('chest', J['chest'], J['neck'], 'spine')
    B('neck', J['neck'], J['head'], 'chest'); B('head', J['head'], J['headtop'], 'neck')
    hz = J['head'][2]; fy = -hr * .9; ez = hz + hr * .98
    for sg, sfx in ((1, '.L'), (-1, '.R')):
        f = (lambda k: J[k]) if sg > 0 else (lambda k: mir(J[k]))
        B('upper_arm' + sfx, f('shoulder'), f('elbow'), 'chest'); B('forearm' + sfx, f('elbow'), f('wrist'), 'upper_arm' + sfx)
        B('hand' + sfx, f('wrist'), f('hand'), 'forearm' + sfx)
        B('thigh' + sfx, f('hip'), f('knee'), 'hips'); B('shin' + sfx, f('knee'), f('ankle'), 'thigh' + sfx); B('foot' + sfx, f('ankle'), f('toe'), 'shin' + sfx)
        ex = sg * hr * .38
        B('eye' + sfx, (ex, fy + .02 * s, ez), (ex, fy - .05 * s, ez), 'head')
        B('brow' + sfx, (ex, fy, ez + hr * .33), (ex, fy - .06 * s, ez + hr * .33), 'head')
    B('mouth', (0, fy, ez - hr * .6), (0, fy - .06 * s, ez - hr * .6), 'head')
    st = sp.get('hair', {}).get('style')
    if st in ('ponytail', 'braid'):
        B('pony', (0, hr * .85, hz + hr * 1.35), (0, hr * 1.05, hz + hr * .7), 'head')
        B('pony2', (0, hr * 1.05, hz + hr * .7), (0, hr * 1.1, hz + (-.05 if st == 'ponytail' else -hr * .8)), 'pony')
    if st in ('pigtails', 'curlytails'):
        for sg, sfx in ((1, '.L'), (-1, '.R')):
            B('tail' + sfx, (sg * hr * .95, .03 * s, hz + hr * 1.2), (sg * hr * 1.35, .06 * s, hz + hr * .7), 'head')
    if sp.get('head', {}).get('tails'):
        B('band_tail', (0, hr * 1.02, hz + hr * 1.35), (0, hr * 1.35, hz + hr * .95), 'head')
    if sp['top']['kind'] in ('dress', 'gown') or sp.get('extras', {}).get('apron'):
        B('skirt.F', (0, -.05 * s, J['hips'][2]), (0, -.25 * s, J['knee'][2]), 'hips'); B('skirt.B', (0, .05 * s, J['hips'][2]), (0, .25 * s, J['knee'][2]), 'hips')
    bpy.ops.object.mode_set(mode='OBJECT')
    return arm

def rigid(o, arm, bone):
    o.parent = arm
    g = o.vertex_groups.new(name=bone); g.add([v.index for v in o.data.vertices], 1, 'REPLACE')
    md = o.modifiers.new('rig', 'ARMATURE'); md.object = arm
    return o

def put(objs, arm, bone, h, name='part', **kw):
    o = join(objs if isinstance(objs, list) else [objs], name); paint(o, h, **kw); smooth_shade(o); return rigid(o, arm, bone)

# ------------------------------------------------------------------ face
def build_face(sp, J, hr, s, arm):
    hz = J['head'][2]; adult = sp.get('adult'); girl = sp.get('girl')
    fy = -hr * .9; ez = hz + hr * .98; out = []
    hair = sp.get('hair', {}).get('color', 0x2b1d14)
    head = sp.get('head', {}).get('kind')
    for sg, sfx in ((1, '.L'), (-1, '.R')):
        ex = sg * hr * .38
        k = .78 if adult else 1.
        w = ell((ex, fy + .012 * s, ez), (hr * .2 * k, hr * .1, hr * .25 * k)); out.append(put(w, arm, 'eye' + sfx, 0xffffff, 'eye', rough=.2))
        i = ell((ex - sg * .003 * s, fy - .004 * s, ez - .006 * s), (hr * .135 * k, hr * .06, hr * .155 * k)); out.append(put(i, arm, 'eye' + sfx, sp.get('eyes', 0x5d4037), 'iris', rough=.2))
        p = ell((ex - sg * .003 * s, fy - .01 * s, ez - .006 * s), (hr * .07 * k, hr * .04, hr * .08 * k)); out.append(put(p, arm, 'eye' + sfx, 0x111111, 'pupil', rough=.1))
        g = ell((ex + sg * .01 * s, fy - .016 * s, ez + .014 * s), (hr * .035, hr * .02, hr * .035)); out.append(put(g, arm, 'eye' + sfx, 0xffffff, 'glint', rough=.05))
        lash = cap((ex - sg * hr * .2 * k, fy - .002 * s, ez + hr * .17 * k), (ex + sg * hr * .2 * k, fy - .002 * s, ez + hr * .21 * k), hr * (.03 if girl else .02))
        parts = [lash]
        if girl: parts.append(cap((ex + sg * hr * .2 * k, fy - .002 * s, ez + hr * .2 * k), (ex + sg * hr * .3 * k, fy, ez + hr * .27 * k), hr * .02))
        out.append(put(parts, arm, 'eye' + sfx, 0x1a1210, 'lash'))
        bw = cap((ex - sg * hr * .17, fy - .004 * s, ez + hr * .34), (ex + sg * hr * .19, fy - .004 * s, ez + hr * .37), hr * .045)
        out.append(put(bw, arm, 'brow' + sfx, hair if head not in ('hijab',) or True else hair, 'brow'))
        if head not in ('hijab', 'keffiyeh'):
            ear = ell((sg * hr * .97, .01 * s, hz + hr * .8), (hr * .1, hr * .07, hr * .19)); out.append(put(ear, arm, 'head', sp['skin'], 'ear', rough=.45))
    nose = ell((0, fy - .02 * s, ez - hr * .28), (hr * .12, hr * .11, hr * .1)); out.append(put(nose, arm, 'head', sp['skin'], 'nose', rough=.45))
    # a grin: a dark mouth bent upward at the corners, with a band of teeth
    m = ell((0, fy + .006 * s, ez - hr * .6), (hr * .28, hr * .06, hr * .11)); apply_all(m)
    for v in m.data.vertices: v.co.z += (v.co.x / (hr * .28)) ** 2 * hr * .07
    t = ell((0, fy + .0 * s, ez - hr * .53), (hr * .2, hr * .05, hr * .035)); apply_all(t)
    for v in t.data.vertices: v.co.z += (v.co.x / (hr * .28)) ** 2 * hr * .05
    out.append(put(m, arm, 'mouth', 0x6d1f1f, 'mouth', rough=.4)); out.append(put(t, arm, 'mouth', 0xffffff, 'teeth', rough=.3))
    ex = sp.get('extras', {})
    if ex.get('mustache'):
        ms = [ell((sg * hr * .14, fy - .012 * s, ez - hr * .44), (hr * .17, hr * .06, hr * .06)) for sg in (1, -1)]
        ms[0].rotation_euler = (0, -.25, 0); ms[1].rotation_euler = (0, .25, 0)
        out.append(put(ms, arm, 'head', ex['mustache'], 'mustache', rough=.8))
    if ex.get('beard'):
        bd = shell((0, -.01 * s, hz + hr * .55), (hr * .92, hr * .9, hr * .78), lambda p: p.y < -hr * .1 and p.z < hz + hr * .58 and not (abs(p.x) < hr * .3 and p.z > hz + hr * .3), thick=.012 * s)
        out.append(put(bd, arm, 'head', ex['beard'], 'beard', rough=.85))
    if ex.get('glasses') or ex.get('sunglasses'):
        gc = ex.get('glasses') or ex.get('sunglasses'); gp = []
        for sg in (1, -1):
            gp.append(torus((sg * hr * .38, fy - .035 * s, ez), hr * .25, hr * .028, rot=(math.pi / 2, 0, 0), seg=(24, 6)))
            gp.append(cap((sg * hr * .62, fy - .03 * s, ez + .01 * s), (sg * hr * .98, .0, ez + .02 * s), hr * .022, 8))
        gp.append(cap((-hr * .13, fy - .04 * s, ez + .01 * s), (hr * .13, fy - .04 * s, ez + .01 * s), hr * .025, 8))
        out.append(put(gp, arm, 'head', gc, 'glasses', rough=.3))
        if ex.get('sunglasses'):
            ln = [cyl((sg * hr * .38, fy - .033 * s, ez), hr * .24, .004, rot=(math.pi / 2, 0, 0)) for sg in (1, -1)]
            out.append(put(ln, arm, 'head', 0x111111, 'lens', rough=.05))
    return out

# ------------------------------------------------------------------ hair and hats
def hairline_keep(C, hr, hz, front, back):
    def keep(p):
        t = max(-1, min(1, (p.y - C.y) / hr)); zc = hz + hr * ((front + back) / 2 - t * (front - back) / 2)
        return p.z >= zc
    return keep

def hair_cap(J, hr, s, front, back, thick=.016):
    hz = J['head'][2]; C = Vector((0, -.005 * s, hz + hr * .95))
    return shell(C, (hr * 1.06, hr * 1.04, hr * 1.1), hairline_keep(C, hr, hz, front, back), thick * s, 40)

def curls(J, hr, s, n, rad, front, back, scale=(1.07, 1.05, 1.1), seed=1, clear_face=True, center=None, within=None):
    hz = J['head'][2]; C = center or Vector((0, -.005 * s, hz + hr * .95)); keep = hairline_keep(Vector((0, -.005 * s, hz + hr * .95)), hr, hz, front, back)
    rnd = random.Random(seed); out = []
    for d in fib(n):
        p = C + Vector((d.x * hr * scale[0], d.y * hr * scale[1], d.z * hr * scale[2]))
        if within is None and not keep(p): continue
        if clear_face and d.y < -.55 and p.z < hz + hr * 1.5: continue
        r = rad * (.8 + .4 * rnd.random())
        out.append(ell(p, (r, r, r * 1.05), 10))
    return out

def build_hair(sp, J, hr, s, arm):
    h = sp.get('hair', {}); st = h.get('style', 'short'); col = h.get('color', 0x2b1d14); hz = J['head'][2]
    C = Vector((0, -.005 * s, hz + hr * .95)); out = []
    seed = sum(ord(c) for c in sp['id'])
    def add(objs, bone='head', colour=col, name='hair'):
        out.append(put(objs, arm, bone, colour, name, rough=.7))
    covered = sp.get('head', {}).get('kind') in ('hijab', 'keffiyeh')
    if covered or st == 'none': return out
    if st == 'curly':
        small = h.get('small')
        add([hair_cap(J, hr, s, 1.36, .55)] + curls(J, hr, s, 70 if small else 95, hr * (.15 if small else .2), 1.36, .55, seed=seed))
    elif st == 'short':
        fr = ell((0, -hr * .84, hz + hr * 1.5), (hr * .78, hr * .26, hr * .18)); fr.rotation_euler = (-.5, 0, 0)
        add([hair_cap(J, hr, s, 1.45, .55, .018), fr])
        if h.get('grey_temples'):
            gt = [ell((sg * hr * .98, .0, hz + hr * 1.0), (hr * .1, hr * .35, hr * .22)) for sg in (1, -1)]
            add(gt, colour=0x9e9e9e, name='temples')
    elif st == 'spiky':
        cones = []
        for d in fib(40):
            if d.z < .25 or (d.y < -.6 and d.z < .55): continue
            p = C + Vector((d.x * hr, d.y * hr, d.z * hr * 1.05))
            dirn = (d + Vector((0, .35, .9))).normalized()
            c = cone(p + dirn * hr * .12, hr * .17, 0, hr * .5, n=6); aim(c, dirn); cones.append(c)
        add([hair_cap(J, hr, s, 1.42, .6, .02)] + cones)
    elif st == 'wavy':
        w = []
        for i, a in enumerate((-.95, -.6, -.25, .1, .45, .8)):
            for sg in (-1, 0, 1):
                d = Vector((sg * .45, a, math.sqrt(max(0, 1 - a * a - .2 * sg * sg)))).normalized()
                o = ell(C + Vector((d.x * hr * 1.04, d.y * hr * 1.02, d.z * hr * 1.08)), (hr * .28, hr * .36, hr * .16), 14)
                o.rotation_euler = (-.6 * a, .3 * sg, 0); w.append(o)
        add([hair_cap(J, hr, s, 1.4, .5, .02)] + w)
    elif st == 'bob':
        parts = [hair_cap(J, hr, s, 1.36, .05, .02)]
        for sg in (1, -1): parts.append(ell((sg * hr * .97, .02 * s, hz + hr * .62), (hr * .22, hr * .55, hr * .48)))
        parts.append(ell((0, hr * .55, hz + hr * .62), (hr * .92, hr * .38, hr * .5)))
        parts.append(ell((0, -hr * .86, hz + hr * 1.42), (hr * .82, hr * .22, hr * .2)))
        add(parts)
    elif st in ('pigtails', 'curlytails'):
        add([hair_cap(J, hr, s, 1.38, .4)] + (curls(J, hr, s, 40, hr * .14, 1.38, .4, seed=seed) if st == 'curlytails' else []))
        for sg, sfx in ((1, '.L'), (-1, '.R')):
            base = Vector((sg * hr * 1.0, .03 * s, hz + hr * 1.2))
            if st == 'curlytails':
                puff = [ell(base + Vector((sg * hr * .25, 0, -hr * .2)) + Vector((d.x, d.y, d.z)) * hr * .28, (hr * .14,) * 3, 10) for d in fib(18)]
            else:
                puff = [cap(base, base + Vector((sg * hr * .4, .03 * s, -hr * .55)), hr * .2)]
            add(puff, 'tail' + sfx)
            if h.get('bow'):
                bw = [ell(base + Vector((0, 0, hr * .02 + i * 0)) + Vector((0, (-1) ** i * hr * .12, 0)), (hr * .1, hr * .14, hr * .09)) for i in range(2)]
                out.append(put(bw, arm, 'head', h['bow'], 'bow', rough=.5))
    elif st == 'ponytail':
        add([hair_cap(J, hr, s, 1.38, .35), ell((0, .05 * s, hz + hr * .6), (hr * .96, hr * .68, hr * .85))])
        add([cap((0, hr * .9, hz + hr * 1.4), (0, hr * 1.1, hz + hr * .7), hr * .26)], 'pony')
        add([cap((0, hr * 1.1, hz + hr * .7), (0, hr * 1.15, hz - .02 * s), hr * .2)], 'pony2')
        if h.get('bow'):
            bw = [ell((sg * hr * .16, hr * .92, hz + hr * 1.42), (hr * .15, hr * .07, hr * .11)) for sg in (1, -1)] + [ell((0, hr * .92, hz + hr * 1.42), (hr * .06,) * 3)]
            out.append(put(bw, arm, 'head', h['bow'], 'bow', rough=.5))
    elif st == 'bun':
        bun = [ell((0, hr * .45, hz + hr * 1.9), (hr * .32, hr * .3, hr * .28))]
        if h.get('braided'): bun.append(torus((0, hr * .45, hz + hr * 1.9), hr * .27, hr * .07, rot=(.4, 0, 0), seg=(18, 8)))
        add([hair_cap(J, hr, s, 1.4, .55)] + bun)
    elif st == 'spacebuns':
        parts = [hair_cap(J, hr, s, 1.38, .5)] + curls(J, hr, s, 50, hr * .13, 1.38, .5, seed=seed)
        for sg in (1, -1):
            b = Vector((sg * hr * .58, .03 * s, hz + hr * 1.86))
            parts += [ell(b + d * hr * .26, (hr * .12,) * 3, 10) for d in fib(22)] + [ell(b, (hr * .27,) * 3)]
            if h.get('bow'):
                bw = [ell(b + Vector((sg * hr * .26, 0, -hr * .14)) + Vector((0, (-1) ** i * hr * .1, 0)), (hr * .07, hr * .12, hr * .08)) for i in range(2)]
                out.append(put(bw, arm, 'head', h['bow'], 'bow', rough=.5))
        add(parts)
    elif st == 'braid':
        add([hair_cap(J, hr, s, 1.38, .45, .02), ell((0, .05 * s, hz + hr * .7), (hr * .96, hr * .7, hr * .8))])
        top = Vector((0, hr * .9, hz + hr * 1.15)); bot = Vector((0, hr * 1.12, hz - hr * .9))
        seg = [ell(top + (bot - top) * (i / 7), (hr * (.2 - i * .012), hr * .16, hr * .2)) for i in range(8)]
        add(seg[:4], 'pony'); add(seg[4:], 'pony2')
        out.append(put([ell(bot + Vector((0, 0, -.01 * s)), (hr * .1,) * 3)], arm, 'pony2', 0xff7043, 'tie'))
    elif st == 'ring':
        keep = lambda p: hz + hr * .5 < p.z < hz + hr * 1.32 and p.y > -hr * .35
        add([shell(C, (hr * 1.05, hr * 1.04, hr * 1.08), keep, .016 * s)])
    return out

def build_head(sp, J, hr, s, arm, tw, cz, sz):
    hd = sp.get('head') or {}; k = hd.get('kind'); hz = J['head'][2]; out = []
    if not k: return out
    C = Vector((0, -.005 * s, hz + hr * .95)); col = hd.get('color', 0xffffff); c2 = hd.get('color2', col)
    if k == 'cap':
        dome = shell(C, (hr * 1.1, hr * 1.09, hr * 1.12), lambda p: p.z > hz + hr * 1.22, .014 * s)
        out.append(put(dome, arm, 'head', col, 'cap'))
        brim = ell((0, -hr * 1.18, hz + hr * 1.3), (hr * .72, hr * .55, hr * .05)); brim.rotation_euler = (-.12, 0, 0)
        out.append(put([brim, ell((0, 0, hz + hr * 2.07), (hr * .09, hr * .09, hr * .05))], arm, 'head', c2, 'brim'))
    elif k == 'helmet':
        dome = shell(C, (hr * 1.17, hr * 1.15, hr * 1.2), lambda p: p.z > hz + hr * (1.08 if p.y < 0 else .95), .03 * s)
        out.append(put(dome, arm, 'head', col, 'helmet', rough=.3))
        st = shell(C, (hr * 1.205, hr * 1.19, hr * 1.235), lambda p: abs(p.x) < hr * .16 and p.z > hz + hr * 1.1, .006 * s)
        bolt = []
        for sg in (1, -1):
            d = flat(SHAPES['bolt'], (sg * hr * 1.19, .0, hz + hr * 1.45), hr * .45, c2, thick=.006 * s, curve=0)
            d.rotation_euler = (0, 0, sg * math.pi / 2); bolt.append(d)
        out.append(put([st] + bolt, arm, 'head', c2, 'stripe', rough=.4))
    elif k == 'bucket':
        dome = shell(C, (hr * 1.12, hr * 1.1, hr * 1.12), lambda p: p.z > hz + hr * 1.25, .016 * s)
        brim = cone((C.x, C.y, hz + hr * 1.2), hr * 1.55, hr * 1.1, hr * .25, n=28, fill='NOTHING')
        apply_all(brim); sd = brim.modifiers.new('t', 'SOLIDIFY'); sd.thickness = .012 * s; bpy.ops.object.modifier_apply(modifier='t')
        out.append(put([dome, brim], arm, 'head', col, 'bucket'))
        out.append(put(flat(SHAPES['drop'], (0, -hr * 1.13, hz + hr * 1.45), hr * .42, hd.get('badge', 0xffffff), thick=.006 * s, curve=hr), arm, 'head', hd.get('badge', 0xffffff), 'badge'))
    elif k in ('hijab', 'keffiyeh'):
        fc = hz + hr * .78
        def keep(p):
            if p.z < hz - hr * .05: return False
            if p.y < C.y - hr * .15 and (p.x / (hr * (.7 if k == 'hijab' else .76))) ** 2 + ((p.z - fc) / (hr * (.8 if k == 'hijab' else .82))) ** 2 < 1: return False
            return True
        sh = shell((0, .0, hz + hr * .93), (hr * 1.15, hr * 1.13, hr * 1.18), keep, .016 * s, 44)
        out.append(put(sh, arm, 'head', col, k, rough=.8))
        drape = BC.loft((0, .01 * s, hz + hr * .2), (0, .02 * s, cz + sz * (.35 if not sp.get('adult') else .2)),
                        [(0, hr * .98), (.5, tw * 1.08), (1, tw * 1.28)], sy=.86)
        dr = put(drape, arm, 'chest', col, k + '_drape', rough=.8); out.append(dr)
        if hd.get('edge'):
            dots = []
            for i in range(20):
                a = 2 * math.pi * i / 20
                dots.append(ell((math.cos(a) * hr * .72, C.y - hr * .9, fc + math.sin(a) * hr * .82), (.008 * s,) * 3, 8))
            out.append(put(dots, arm, 'head', hd['edge'], 'edge'))
        if k == 'keffiyeh':
            # red checks on the white cloth, then the black agal
            for o in out[-2:]:
                o.data.materials.append(M(c2, rough=.8))
                for poly in o.data.polygons:
                    c = poly.center
                    if (int(math.floor(c.x / .03)) + int(math.floor(c.z / .03))) % 2 == 0: poly.material_index = 1
            ag = [torus((0, .02 * s, hz + hr * 1.62 + i * .022 * s), hr * .96, .011 * s, seg=(32, 8)) for i in range(2)]
            out.append(put(ag, arm, 'head', 0x111111, 'agal'))
    elif k == 'headband':
        b = torus((0, -.005 * s, hz + hr * 1.38), hr * 1.05, hr * .075, rot=(-.22, 0, 0), seg=(32, 10)); b.scale = (1, .98, 1)
        parts = [b]
        if hd.get('tails'):
            out.append(put([cap((sg * .02 * s, hr * 1.05, hz + hr * 1.38), (sg * .05 * s, hr * 1.35, hz + hr * .98), hr * .06) for sg in (1, -1)], arm, 'band_tail', col, 'tails'))
        out.append(put(parts, arm, 'head', col, 'band'))
    elif k == 'headphones':
        band = torus(C, hr * 1.14, hr * .055, rot=(0, math.pi / 2, 0), seg=(32, 8)); apply_all(band)
        bm = bmesh.new(); bm.from_mesh(band.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < C.z - hr * .05], context='VERTS'); bm.to_mesh(band.data); bm.free()
        out.append(put(band, arm, 'head', col, 'band'))
        cups = [cyl((sg * hr * 1.07, .0, hz + hr * .85), hr * .3, hr * .2, rot=(0, math.pi / 2, 0)) for sg in (1, -1)]
        out.append(put(cups, arm, 'head', c2, 'cups'))
        out.append(put([cyl((sg * hr * 1.18, .0, hz + hr * .85), hr * .2, hr * .02, rot=(0, math.pi / 2, 0)) for sg in (1, -1)], arm, 'head', col, 'cupface'))
    elif k == 'whitecap':
        out.append(put(shell(C, (hr * 1.08, hr * 1.06, hr * 1.0), lambda p: p.z > hz + hr * 1.38, .02 * s), arm, 'head', col, 'whitecap'))
    elif k == 'flatcap':
        d = shell(C, (hr * 1.12, hr * 1.12, hr * .95), lambda p: p.z > hz + hr * 1.3, .016 * s)
        br = ell((0, -hr * 1.05, hz + hr * 1.35), (hr * .7, hr * .35, hr * .04)); br.rotation_euler = (-.2, 0, 0)
        out.append(put([d, br], arm, 'head', col, 'flatcap', rough=.85))
    return out

def build_extras(sp, J, hr, s, arm, tw, bb, cz, sz):
    ex = sp.get('extras', {}) or {}; out = []; hips = J['hips'][2]
    front = lambda z, w=1.: -tw * .72 * w * math.sqrt(max(0, 1 - ((z - cz) / sz) ** 2))
    vest = 1.12 if sp['top'].get('vest') else 1.
    for d in sp.get('decals', []) or []:
        shp, h, where = d
        if where in ('chest', 'chest_left'):
            z = cz + sz * (.12 if where == 'chest' else .38); x = 0 if where == 'chest' else tw * .42
            y = front(z, vest) - .004 * s
            o = flat(SHAPES[shp], (x, y, z), tw * (.85 if where == 'chest' else .38), h, thick=.008 * s, curve=tw * .9)
            if shp == 'eye':
                o2 = flat([circle_pts(.17)], (x, y - .007 * s, z), tw * .85, sp['top']['color'], thick=.004 * s, curve=tw * .9)
                o3 = flat([circle_pts(.08)], (x, y - .01 * s, z), tw * .85, h, thick=.004 * s, curve=tw * .9)
                out.append(put([o2], arm, 'chest', sp['top']['color'], 'decal2')); out.append(put([o3], arm, 'chest', h, 'decal3'))
            out.append(put(o, arm, 'chest', h, 'decal_' + shp))
        elif where == 'hem':
            kz = J['knee'][2] + .1 * s; objs = []
            for i in range(8):
                a = 2 * math.pi * i / 8 + .2
                r = tw * 1.42 * .82
                p = (math.cos(a) * tw * 1.42, math.sin(a) * r, kz)
                fl = flat([circle_pts(.22, 10, .28 * math.cos(j * 1.257), .28 * math.sin(j * 1.257)) for j in range(5)], (0, 0, 0), tw * .28, h, thick=.004 * s, curve=0)
                fl.location = p; fl.rotation_euler = (0, 0, a + math.pi / 2); objs.append(fl)
            out.append(put(objs, arm, 'hips', h, 'flowers'))
    if ex.get('backpack'):
        py = tw * .72 + .045 * s
        pk = ell((0, py, cz - .01 * s), (tw * .78, tw * .38, sz * .95), 24)
        straps = [cap((sg * tw * .45, tw * .55, J['neck'][2] - .02 * s), (sg * tw * .52, -tw * .78, cz - sz * .3), .011 * s, 8) for sg in (1, -1)]
        out.append(put([pk] + straps, arm, 'chest', ex['backpack'], 'backpack'))
        for d in sp.get('decals', []) or []:
            if d[2] != 'pack': continue
            if d[0] == 'wings':
                ws = [flat(SHAPES['wing'], (sg * .005, py + tw * .38 + .002 * s, cz), tw * .6, d[1], thick=.006 * s, curve=tw * .7, back=True) for sg in (1,)]
                w2 = flat([[(-u, v) for u, v in SHAPES['wing'][0]]], (0, py + tw * .38 + .002 * s, cz), tw * .6, d[1], thick=.006 * s, curve=tw * .7, back=True)
                out.append(put(ws + [w2], arm, 'chest', d[1], 'wings'))
            else:
                out.append(put(flat(SHAPES[d[0]], (0, py + tw * .38 + .002 * s, cz), tw * .55, d[1], thick=.006 * s, curve=tw * .7, back=True), arm, 'chest', d[1], 'emblem'))
    if sp['top'].get('vest') and not sp.get('adult'):
        lines = [torus((0, 0, cz - sz * .5 + i * sz * .35), 1, .004 * s, seg=(32, 4)) for i in range(4)]
        for i, l in enumerate(lines): l.scale = (tw * 1.09, tw * .82, 1)
        out.append(put(lines, arm, 'chest', 0xcc9a2a if sp['top']['vest'] == 0xfbc02d else 0xb8a47a, 'quilt'))
    if sp['top'].get('buttons'):
        bt = [cyl((0, front(cz + sz * .4 - i * sz * .3) - .016 * s, cz + sz * .4 - i * sz * .3), .012 * s, .008 * s, rot=(math.pi / 2, 0, 0), n=12) for i in range(4)]
        out.append(put(bt, arm, 'chest', sp['top']['buttons'], 'buttons'))
    if sp['top']['kind'] == 'hoodie':
        dz = J['neck'][2] - .03 * s
        st = [cap((sg * tw * .17, front(dz) - .004 * s, dz), (sg * tw * .2, front(dz - .07 * s) - .006 * s, dz - .07 * s), .005 * s, 6) for sg in (1, -1)]
        out.append(put(st, arm, 'chest', 0xffffff, 'strings'))
    for side, sfx in ((1, '.L'), (-1, '.R')):
        f = (lambda k: V(J[k])) if side > 0 else (lambda k: V(mir(J[k])))
        if ex.get('wristbands'):
            wr = f('wrist') + (f('elbow') - f('wrist')).normalized() * .02 * s
            t = torus(wr, .047 * s, .012 * s, seg=(20, 6)); aim(t, f('elbow') - f('wrist'))
            out.append(put(t, arm, 'forearm' + sfx, ex['wristbands'], 'wristband'))
        if ex.get('pads'):
            out.append(put(ell(f('knee') + Vector((0, -.04 * s, 0)), (.05 * s, .03 * s, .055 * s)), arm, 'shin' + sfx, ex['pads'], 'kneepad', rough=.4))
            out.append(put(ell(f('elbow') + Vector((0, .03 * s, 0)), (.04 * s, .03 * s, .045 * s)), arm, 'forearm' + sfx, ex['pads'], 'elbowpad', rough=.4))
    if ex.get('watch'):
        wr = V(J['wrist']) + (V(J['elbow']) - V(J['wrist'])).normalized() * .03 * s
        t = torus(wr, .05 * s, .01 * s, seg=(20, 6)); aim(t, V(J['elbow']) - V(J['wrist']))
        out.append(put(t, arm, 'forearm.L', ex['watch'], 'watch', rough=.25, metal=.6))
    if ex.get('pouch'):
        out.append(put(ell((tw * .9, -.03 * s, hips + .02 * s), (.045 * s, .03 * s, .05 * s)), arm, 'hips', ex['pouch'], 'pouch', rough=.35, metal=.3))
    if ex.get('belt'):
        b = torus((0, 0, hips + .055 * s), 1, .016 * s, seg=(32, 6)); b.scale = (tw * .98 * min(bb, 1.15), tw * .76 * bb, 1)
        out.append(put([b], arm, 'hips', ex['belt'], 'belt'))
        out.append(put(box((0, -tw * .76 * bb - .01 * s, hips + .055 * s), (.05 * s, .01 * s, .035 * s)), arm, 'hips', 0xbdbdbd, 'buckle', rough=.3, metal=.7))
    if ex.get('suspenders'):
        sus = [cap((sg * tw * .45, -tw * .5, J['neck'][2] - .03 * s), (sg * tw * .42, -tw * .76 * bb - .004, hips + .06 * s), .01 * s, 6) for sg in (1, -1)]
        out.append(put(sus, arm, 'chest', ex['suspenders'], 'suspenders'))
    if ex.get('bowtie'):
        bz = J['neck'][2] - .01 * s; by = -hr * .42
        bt = [ell((sg * .03 * s, by, bz), (.03 * s, .012 * s, .02 * s)) for sg in (1, -1)] + [ell((0, by - .004, bz), (.01 * s,) * 3)]
        out.append(put(bt, arm, 'chest', ex['bowtie'], 'bowtie'))
    if ex.get('apron'):
        az0, az1 = cz + sz * .5, J['knee'][2] + .02 * s
        ap = BC.loft((0, -.004, az0), (0, -.004, az1), [(0, tw * .78), (.3, tw * .9 * bb), (1, tw * .95)], sy=1.)
        apply_all(ap)
        bm = bmesh.new(); bm.from_mesh(ap.data)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.y > -tw * .3], context='VERTS'); bm.to_mesh(ap.data); bm.free()
        for v in ap.data.vertices:
            v.co.y = min(v.co.y, -tw * .72 * (bb if v.co.z < cz else 1) - .01 * s) if v.co.z > hips else v.co.y - .02 * s
        sd = ap.modifiers.new('t', 'SOLIDIFY'); sd.thickness = .006 * s; bpy.context.view_layer.objects.active = ap; bpy.ops.object.modifier_apply(modifier='t')
        paint(ap, ex['apron'], rough=.85)
        if ex.get('apron_stripe'):
            ap.data.materials.append(M(ex['apron_stripe']))
            for poly in ap.data.polygons:
                if int(math.floor(poly.center.x / (.035 * s))) % 2 == 0: poly.material_index = 1
        smooth_shade(ap)
        segs = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in arm.data.bones if b.name in ('chest', 'spine', 'hips', 'skirt.F')}
        gs = {n: ap.vertex_groups.new(name=n) for n in segs}
        for v in ap.data.vertices:
            if v.co.z > cz: gs['chest'].add([v.index], 1, 'REPLACE')
            elif v.co.z > hips: gs['spine'].add([v.index], 1, 'REPLACE')
            else:
                k = BC.smooth(hips, az1, v.co.z)
                gs['hips'].add([v.index], k, 'REPLACE'); gs['skirt.F'].add([v.index], 1 - k, 'REPLACE')
        md = ap.modifiers.new('rig', 'ARMATURE'); md.object = arm; ap.parent = arm; out.append(ap)
    if ex.get('cane'):
        hd = V(mir(J['hand']))
        out.append(put([cap(hd + Vector((0, -.02 * s, .03 * s)), Vector((hd.x - .03 * s, hd.y - .12 * s, .02)), .012 * s, 8),
                         torus(hd + Vector((0, -.02 * s, .06 * s)), .03 * s, .011 * s, rot=(0, math.pi / 2, 0), seg=(16, 6))], arm, 'hand.R', ex['cane'], 'cane'))
    if ex.get('kaak'):
        hd = V(J['hand'])
        tray = cyl(hd + Vector((0, -.12 * s, .02 * s)), .14 * s, .012 * s, n=24)
        out.append(put(tray, arm, 'hand.L', 0xb0844a, 'tray', rough=.7))
        rings = [torus(hd + Vector((math.cos(a) * .07 * s, -.12 * s + math.sin(a) * .07 * s, .045 * s)), .05 * s, .016 * s, seg=(20, 8)) for a in (0, 2.1, 4.2)]
        rings[0].rotation_euler = (.3, 0, 0)
        out.append(put(rings, arm, 'hand.L', ex['kaak'], 'kaak', rough=.6))
    if sp['top'].get('collar') and sp.get('adult'):
        c = torus((0, -.01 * s, J['neck'][2] - .015 * s), hr * .45, .014 * s, rot=(.25, 0, 0), seg=(24, 6))
        out.append(put(c, arm, 'chest', sp['top']['collar'], 'collar'))
    return out

# ------------------------------------------------------------------ animation library
K, KL, KS, ACT = BC.key, BC.keyloc, BC.keyscale, BC.action
LIMBS = ['hips', 'spine', 'chest', 'neck', 'head'] + [b + x for b in ('upper_arm', 'forearm', 'hand', 'thigh', 'shin', 'foot') for x in ('.L', '.R')]

def has(arm, n): return n in arm.pose.bones

def blink(arm, f, closed):
    for x in ('.L', '.R'): KS(arm, 'eye' + x, f, (1, 1, .08 if closed else 1))

def sec(arm, f, s, c, amp=1.):
    """secondary motion: ponytail, pigtails, headband tails and skirts swing behind the motion"""
    if has(arm, 'pony'): K(arm, f, {'pony': (.35 * s * amp, 0, .2 * c * amp), 'pony2': (.3 * s * amp, 0, .25 * c * amp)})
    if has(arm, 'tail.L'): K(arm, f, {'tail.L': (.3 * s * amp, .2 * c * amp, 0), 'tail.R': (-.3 * s * amp, -.2 * c * amp, 0)})
    if has(arm, 'band_tail'): K(arm, f, {'band_tail': (.4 * s * amp - .3, 0, .2 * c * amp)})
    if has(arm, 'skirt.F'): K(arm, f, {'skirt.F': (.15 * s * amp, 0, 0), 'skirt.B': (-.15 * s * amp, 0, 0)})

def mouth(arm, f, open_):
    KS(arm, 'mouth', f, (1 + .15 * open_, 1, 1 + 1.6 * open_))

def brows(arm, f, up):
    for x in ('.L', '.R'): KL(arm, 'brow' + x, f, (0, 0, .012 * up))

def run_cycle(a=.75, lean=.12, arms=.9, bounce=.04):
    def fn(arm, t, f):
        s = math.sin(t * 2 * math.pi); c = math.cos(t * 2 * math.pi)
        K(arm, f, {'thigh.L': (-s * a, 0, 0), 'thigh.R': (s * a, 0, 0),
                   'shin.L': (max(0, s) * 1.35 * a + .15, 0, 0), 'shin.R': (max(0, -s) * 1.35 * a + .15, 0, 0),
                   'foot.L': (-.25 * s, 0, 0), 'foot.R': (.25 * s, 0, 0),
                   'upper_arm.L': (s * arms * a, 0, -.12), 'upper_arm.R': (-s * arms * a, 0, .12), 'forearm.L': (-1.1, 0, 0), 'forearm.R': (-1.1, 0, 0),
                   'spine': (lean, -.1 * s, 0), 'chest': (0, -.12 * s, 0), 'neck': (-.05, .08 * s, 0), 'hips': (0, .08 * s, 0), 'head': (-.04, 0, 0)})
        KL(arm, 'hips', f, (0, abs(c) * bounce, 0)); sec(arm, f, s, c); mouth(arm, f, .15)
    return fn

IDLES = {
    'bounce': lambda arm, t, f: (K(arm, f, {'thigh.L': (-.05, 0, .03), 'thigh.R': (-.05, 0, -.03), 'shin.L': (.12 + .1 * abs(math.sin(t * 4 * math.pi)), 0, 0), 'shin.R': (.12 + .1 * abs(math.sin(t * 4 * math.pi)), 0, 0),
                                       'upper_arm.L': (0, 0, -.12), 'upper_arm.R': (0, 0, .12), 'forearm.L': (-.4, 0, 0), 'forearm.R': (-.4, 0, 0), 'head': (0, .1 * math.sin(t * 2 * math.pi), 0)}),
                                  KL(arm, 'hips', f, (0, -.012 + .012 * abs(math.cos(t * 4 * math.pi)), 0))),
    'bounce2': lambda arm, t, f: IDLES['bounce'](arm, t, f) or K(arm, f, {'chest': (0, .15 * math.sin(t * 2 * math.pi), 0)}),
    'cool': lambda arm, t, f: K(arm, f, {'upper_arm.L': (-.6, 0, .55), 'forearm.L': (-2.0, 0, 0), 'upper_arm.R': (-.6, 0, -.55), 'forearm.R': (-2.0, 0, 0),
                                         'hips': (0, 0, .06), 'thigh.R': (-.15, 0, -.1), 'shin.R': (.3, 0, 0), 'head': (-.05 + .05 * math.sin(t * 2 * math.pi), .15, 0)}),
    'nod': lambda arm, t, f: K(arm, f, {'head': (.12 * abs(math.sin(t * 4 * math.pi)), 0, 0), 'upper_arm.L': (0, 0, -.1), 'upper_arm.R': (0, 0, .1), 'forearm.L': (-.3, 0, 0), 'forearm.R': (-.3, 0, 0),
                                        'hips': (0, .1 * math.sin(t * 2 * math.pi), 0), 'thigh.L': (-.08 * math.sin(t * 2 * math.pi), 0, 0)}),
    'hop': lambda arm, t, f: (K(arm, f, {'shin.L': (.3 * (1 - abs(math.sin(t * 4 * math.pi))), 0, 0), 'shin.R': (.3 * (1 - abs(math.sin(t * 4 * math.pi))), 0, 0), 'thigh.L': (-.15 * (1 - abs(math.sin(t * 4 * math.pi))), 0, 0), 'thigh.R': (-.15 * (1 - abs(math.sin(t * 4 * math.pi))), 0, 0),
                                    'upper_arm.L': (-.3 * abs(math.sin(t * 4 * math.pi)), 0, -.3), 'upper_arm.R': (-.3 * abs(math.sin(t * 4 * math.pi)), 0, .3), 'forearm.L': (-.6, 0, 0), 'forearm.R': (-.6, 0, 0)}),
                               KL(arm, 'hips', f, (0, .03 * abs(math.sin(t * 4 * math.pi)), 0))),
    'hop2': lambda arm, t, f: IDLES['hop'](arm, t, f) or K(arm, f, {'head': (0, 0, .2 * math.sin(t * 2 * math.pi))}),
    'stretch': lambda arm, t, f: K(arm, f, {'upper_arm.L': (-2.8 * BC.smooth(.1, .45, t) * (1 - BC.smooth(.6, .9, t)), 0, .2), 'upper_arm.R': (-2.8 * BC.smooth(.1, .45, t) * (1 - BC.smooth(.6, .9, t)), 0, -.2),
                                            'forearm.L': (-.2, 0, 0), 'forearm.R': (-.2, 0, 0), 'spine': (-.12 * BC.smooth(.1, .45, t) * (1 - BC.smooth(.6, .9, t)), 0, 0)}),
    'proud': lambda arm, t, f: K(arm, f, {'upper_arm.L': (.2, 0, .7), 'forearm.L': (-1.7, 0, 0), 'hand.L': (0, 0, .6), 'upper_arm.R': (.2, 0, -.7), 'forearm.R': (-1.7, 0, 0), 'hand.R': (0, 0, -.6),
                                          'spine': (-.08, 0, 0), 'head': (-.12, .1 * math.sin(t * 2 * math.pi), 0), 'thigh.L': (0, 0, .08), 'thigh.R': (0, 0, -.08)}),
    'shy': lambda arm, t, f: K(arm, f, {'upper_arm.L': (.5, 0, .1), 'forearm.L': (-.3, 0, 0), 'upper_arm.R': (.5, 0, -.1), 'forearm.R': (-.3, 0, 0),
                                        'hips': (0, .12 * math.sin(t * 2 * math.pi), 0), 'head': (.1, 0, .12 * math.sin(t * 2 * math.pi)), 'thigh.L': (0, 0, -.06), 'shin.L': (.2, 0, 0)}),
    'shy2': lambda arm, t, f: IDLES['shy'](arm, t, f) or K(arm, f, {'chest': (.05, 0, .06 * math.sin(t * 2 * math.pi))}),
    'think': lambda arm, t, f: K(arm, f, {'upper_arm.R': (-1.2, 0, -.1), 'forearm.R': (-2.3, 0, 0), 'hand.R': (.3, 0, 0), 'upper_arm.L': (-.3, 0, .4), 'forearm.L': (-1.4, 0, 0),
                                          'head': (-.12, .15 * math.sin(t * 2 * math.pi), .1)}),
    'look': lambda arm, t, f: K(arm, f, {'head': (0, 0, .7 * math.sin(t * 2 * math.pi)), 'chest': (0, 0, .2 * math.sin(t * 2 * math.pi)), 'upper_arm.L': (0, 0, -.1), 'upper_arm.R': (-1.6 * BC.smooth(.2, .35, t) * (1 - BC.smooth(.55, .7, t)), 0, -.3), 'forearm.R': (-1.6, 0, 0)}),
}

def victory(kind):
    def fn(arm, t, f):
        e = BC.smooth(0, .25, t); w = math.sin(t * 6 * math.pi)
        if kind == 'fist': P = {'upper_arm.R': (-2.6 * e, 0, -.2), 'forearm.R': (-.6 - .5 * w * e, 0, 0), 'upper_arm.L': (-.3, 0, .3), 'forearm.L': (-1.2, 0, 0), 'spine': (-.15 * e, 0, 0)}
        elif kind == 'cheer': P = {'upper_arm.L': (-2.8 * e, 0, .4), 'upper_arm.R': (-2.8 * e, 0, -.4), 'forearm.L': (-.2 + .2 * w, 0, 0), 'forearm.R': (-.2 - .2 * w, 0, 0), 'spine': (-.2 * e, 0, 0)}
        elif kind == 'spin': P = {'hips': (0, 2 * math.pi * BC.smooth(.1, .7, t), 0), 'upper_arm.L': (0, 0, 1.2 * e), 'upper_arm.R': (0, 0, -1.2 * e)}
        elif kind == 'jump': P = {'upper_arm.L': (0, 0, 2.2 * abs(w)), 'upper_arm.R': (0, 0, -2.2 * abs(w)), 'thigh.L': (0, 0, .4 * abs(w)), 'thigh.R': (0, 0, -.4 * abs(w))}
        elif kind == 'flex': P = {'upper_arm.L': (0, 0, 1.4 * e), 'forearm.L': (-2.2 * e, 0, 0), 'upper_arm.R': (0, 0, -1.4 * e), 'forearm.R': (-2.2 * e, 0, 0), 'chest': (-.1 * e, .1 * w, 0)}
        elif kind == 'wave': P = {'upper_arm.R': (-2.4 * e, 0, -.4), 'forearm.R': (-.3, 0, .6 * w), 'upper_arm.L': (0, 0, .1), 'head': (0, 0, -.15 * e)}
        elif kind == 'salute': P = {'upper_arm.R': (-1.3 * e, 0, -1.0 * e), 'forearm.R': (-2.3 * e, 0, 0), 'hand.R': (0, 0, -.3), 'spine': (-.1 * e, 0, 0), 'head': (-.1 * e, 0, 0)}
        else: P = {'hips': (0, .3 * w, 0), 'upper_arm.L': (-1.2, 0, .6 * w), 'upper_arm.R': (-1.2, 0, -.6 * w), 'forearm.L': (-1.3, 0, 0), 'forearm.R': (-1.3, 0, 0), 'thigh.L': (-.3 * max(0, w), 0, 0), 'thigh.R': (-.3 * max(0, -w), 0, 0)}
        K(arm, f, P); mouth(arm, f, .7 * e); brows(arm, f, e)
        if kind == 'jump': KL(arm, 'hips', f, (0, .12 * abs(w), 0))
    return fn

def laugh(kind):
    def fn(arm, t, f):
        sh = math.sin(t * 16 * math.pi) * .06; e = BC.smooth(0, .15, t) * (1 - BC.smooth(.85, 1, t))
        if kind == 'point': P = {'upper_arm.R': (-1.6 * e, 0, -.1), 'forearm.R': (-.1, 0, 0), 'upper_arm.L': (.2, 0, .5 * e), 'forearm.L': (-1.6 * e, 0, 0), 'spine': (.2 * e + sh, 0, 0)}
        elif kind == 'giggle': P = {'upper_arm.R': (-1.3 * e, 0, -.4 * e), 'forearm.R': (-2.4 * e, 0, 0), 'head': (.15 * e, 0, .15 * e), 'chest': (sh, 0, 0)}
        elif kind == 'slap': P = {'upper_arm.R': (-.6 * e - 3 * sh, 0, -.2), 'forearm.R': (-.4, 0, 0), 'spine': (.35 * e, 0, 0), 'thigh.R': (-.4 * e, 0, 0), 'shin.R': (.5 * e, 0, 0), 'head': (-.2 * e, 0, 0)}
        else: P = {'upper_arm.L': (-.5 * e, 0, .3), 'forearm.L': (-1.8 * e, 0, 0), 'upper_arm.R': (-.5 * e, 0, -.3), 'forearm.R': (-1.8 * e, 0, 0), 'spine': (-.2 * e + sh, 0, 0), 'head': (-.3 * e, 0, 0)}
        K(arm, f, P); mouth(arm, f, e * (.8 + 4 * abs(sh))); blink(arm, f, e > .5 and kind in ('giggle', 'belly'))
    return fn

def biped_anims(arm, sp):
    adult = sp.get('adult'); s = 1.
    lk = .55 if sp['top']['kind'] in ('gown',) else 1.
    def idle(t, f):
        IDLES.get(sp.get('idle', 'bounce'), IDLES['bounce'])(arm, t, f); blink(arm, f, .86 < t < .92); sec(arm, f, .2 * math.sin(t * 2 * math.pi), .2, .5)
    ACT(arm, 'Idle', 48, idle)
    ACT(arm, 'Walk', 32, lambda t, f: run_cycle(.38 * lk, .03, .6, .015)(arm, t, f))
    ACT(arm, 'Run', 16, lambda t, f: run_cycle(.75 * lk)(arm, t, f))
    ACT(arm, 'Sprint', 12, lambda t, f: run_cycle(.95 * lk, .28, 1.1, .05)(arm, t, f))
    for nm, sg in (('LaneLeft', -1), ('LaneRight', 1)):
        def lane(t, f, sg=sg):
            e = math.sin(t * math.pi)
            K(arm, f, {'spine': (.1, 0, sg * .35 * e), 'hips': (0, 0, -sg * .15 * e), 'upper_arm.L': (0, 0, .6 * e if sg < 0 else .1), 'upper_arm.R': (0, 0, -.6 * e if sg > 0 else -.1),
                       'thigh.L': (-.3 * e, 0, 0), 'shin.L': (.6 * e, 0, 0), 'head': (0, 0, sg * .2 * e)}); sec(arm, f, sg * e, 0)
        ACT(arm, nm, 8, lane, loop=False)
    def jump(t, f):
        up, down = t < .2, t > .72
        K(arm, f, {'thigh.L': (lk * (.15 if up else -.35 if down else -1.0), 0, 0), 'thigh.R': (lk * (-.35 if up else .2 if down else -.5), 0, 0),
                   'shin.L': (lk * (.15 if up else .45 if down else 1.4), 0, 0), 'shin.R': (lk * (.6 if up else .3 if down else .9), 0, 0),
                   'upper_arm.L': (-2.8 if up else -1.2 if down else -2.3, 0, .3), 'upper_arm.R': (-2.8 if up else -1.2 if down else -2.3, 0, -.3),
                   'spine': (-.1 if up else .25, 0, 0), 'head': (-.15 if up else 0, 0, 0)}); mouth(arm, f, .4); sec(arm, f, -1 if up else 1, 0)
    ACT(arm, 'Jump', 16, jump, loop=False)
    def djump(t, f):
        r = 2 * math.pi * BC.smooth(.05, .8, t)
        K(arm, f, {'hips': (-r, 0, 0), 'thigh.L': (-1.6 * lk, 0, 0), 'thigh.R': (-1.6 * lk, 0, 0), 'shin.L': (2.2 * lk, 0, 0), 'shin.R': (2.2 * lk, 0, 0),
                   'upper_arm.L': (-1.4, 0, .3), 'upper_arm.R': (-1.4, 0, -.3), 'forearm.L': (-1.6, 0, 0), 'forearm.R': (-1.6, 0, 0), 'head': (.4, 0, 0)}); mouth(arm, f, .9)
    ACT(arm, 'DoubleJump', 16, djump, loop=False)
    def land(t, f):
        e = math.sin(t * math.pi)
        K(arm, f, {'thigh.L': (-.7 * e, 0, 0), 'thigh.R': (-.7 * e, 0, 0), 'shin.L': (1.2 * e, 0, 0), 'shin.R': (1.2 * e, 0, 0), 'foot.L': (-.4 * e, 0, 0), 'foot.R': (-.4 * e, 0, 0),
                   'spine': (.35 * e, 0, 0), 'upper_arm.L': (0, 0, .7 * e), 'upper_arm.R': (0, 0, -.7 * e)}); KL(arm, 'hips', f, (0, -.08 * e, 0))
    ACT(arm, 'Land', 8, land, loop=False)
    def slide(t, f):
        K(arm, f, {'hips': (-1.1, 0, 0), 'thigh.L': (1.2 * lk, 0, 0), 'thigh.R': (1.0 * lk, 0, 0), 'shin.L': (.1, 0, 0), 'shin.R': (.5, 0, 0),
                   'upper_arm.L': (-2.9, 0, .4), 'upper_arm.R': (-2.9, 0, -.4), 'head': (.5, 0, 0)}); sec(arm, f, 1, 0); mouth(arm, f, .5)
    ACT(arm, 'Slide', 12, slide, loop=False)
    def roll(t, f):
        r = 2 * math.pi * BC.smooth(0, 1, t)
        K(arm, f, {'hips': (r, 0, 0), 'spine': (.6, 0, 0), 'thigh.L': (-1.8 * lk, 0, 0), 'thigh.R': (-1.8 * lk, 0, 0), 'shin.L': (2.3 * lk, 0, 0), 'shin.R': (2.3 * lk, 0, 0),
                   'upper_arm.L': (-1.0, 0, 0), 'upper_arm.R': (-1.0, 0, 0), 'forearm.L': (-1.8, 0, 0), 'forearm.R': (-1.8, 0, 0), 'head': (.6, 0, 0)}); KL(arm, 'hips', f, (0, -.18 * math.sin(t * math.pi), 0))
    ACT(arm, 'Roll', 14, roll, loop=False)
    def drop(t, f):
        K(arm, f, {'thigh.L': (.1, 0, 0), 'thigh.R': (.1, 0, 0), 'upper_arm.L': (-2.9, 0, .2), 'upper_arm.R': (-2.9, 0, -.2), 'spine': (-.1, 0, 0), 'head': (.2, 0, 0)}); sec(arm, f, -1, 0); mouth(arm, f, .6)
    ACT(arm, 'FastDrop', 8, drop, loop=False)
    def look(t, f):
        k = math.sin(t * math.pi)
        K(arm, f, {'head': (0, 0, 1.2 * k), 'chest': (0, 0, .35 * k), 'upper_arm.L': (-1.5 * k, 0, .6 * k), 'forearm.L': (-.3 - .35 * math.sin(t * 12 * math.pi) * k, 0, 0)})
        mouth(arm, f, k * (.5 + .5 * abs(math.sin(t * 10 * math.pi))))
    ACT(arm, 'LookBack', 26, look, loop=False)
    ACT(arm, 'LookBackLaugh', 26, look, loop=False)
    ACT(arm, 'Laugh', 24, lambda t, f: laugh(sp.get('laugh', 'point'))(arm, t, f), loop=False)
    def tease(t, f):
        w = math.sin(t * 8 * math.pi); e = BC.smooth(0, .2, t) * (1 - BC.smooth(.8, 1, t))
        K(arm, f, {'upper_arm.R': (-1.5 * e, 0, -.6 * e), 'forearm.R': (-2.4 * e, 0, 0), 'hand.R': (0, .6 * w * e, 0), 'upper_arm.L': (-1.5 * e, 0, .6 * e), 'forearm.L': (-2.4 * e, 0, 0), 'hand.L': (0, -.6 * w * e, 0),
                   'head': (0, .25 * w * e, 0), 'hips': (0, .2 * w * e, 0)}); mouth(arm, f, .4 * e); brows(arm, f, e)
    ACT(arm, 'Tease', 24, tease, loop=False)
    def stumble(t, f):
        w = math.sin(t * 6 * math.pi); k = 1 - t
        K(arm, f, {'spine': (.5 * k, 0, 0), 'head': (.3 * k, 0, .15 * w * k), 'upper_arm.L': (-2.2 + .7 * w * k, 0, .7 * k), 'upper_arm.R': (-2.2 - .7 * w * k, 0, -.7 * k),
                   'thigh.L': (-.4 * w, 0, 0), 'thigh.R': (.4 * w, 0, 0)}); mouth(arm, f, .8 * k); brows(arm, f, k)
    ACT(arm, 'Stumble', 20, stumble, loop=False)
    def recover(t, f):
        k = 1 - BC.smooth(0, 1, t)
        K(arm, f, {'spine': (.5 * k, 0, 0), 'thigh.L': (-.5 * k, 0, 0), 'shin.L': (.8 * k, 0, 0), 'upper_arm.L': (0, 0, .8 * k), 'upper_arm.R': (0, 0, -.8 * k), 'head': (-.2 * (1 - k), 0, 0)})
        KL(arm, 'hips', f, (0, -.06 * k, 0)); blink(arm, f, .3 < t < .4)
    ACT(arm, 'Recover', 16, recover, loop=False)
    def fall(t, f):
        e = BC.smooth(0, .6, t)
        K(arm, f, {'hips': (1.45 * e, 0, 0), 'upper_arm.L': (-2.8 * e, 0, .5), 'upper_arm.R': (-2.8 * e, 0, -.5), 'thigh.L': (.3 * e, 0, 0), 'shin.R': (.9 * e, 0, 0), 'head': (-.5 * e, 0, 0)})
        KL(arm, 'hips', f, (0, -.33 * e * (1.6 if adult else 1), -.25 * e)); mouth(arm, f, e); brows(arm, f, e)
    ACT(arm, 'Fall', 20, fall, loop=False)
    ACT(arm, 'Victory', 30, lambda t, f: victory(sp.get('victory', 'cheer'))(arm, t, f))
    def defeat(t, f):
        e = BC.smooth(0, .4, t)
        K(arm, f, {'spine': (.35 * e, 0, 0), 'head': (.45 * e, 0, 0), 'upper_arm.L': (.1, 0, -.05), 'upper_arm.R': (.1, 0, .05), 'thigh.L': (-.1, 0, 0)})
        KL(arm, 'hips', f, (0, -.02 * e, 0)); brows(arm, f, -e); mouth(arm, f, .1); blink(arm, f, .7 < t < .76)
    ACT(arm, 'Defeat', 30, defeat, loop=False)
    def select(t, f):
        e = BC.smooth(0, .25, t) * (1 - BC.smooth(.75, 1, t)); w = math.sin(t * 6 * math.pi)
        K(arm, f, {'upper_arm.R': (-2.4 * e, 0, -.4), 'forearm.R': (-.3, 0, .5 * w * e), 'hips': (0, .2 * e, 0), 'head': (0, -.15 * e, -.1 * e), 'thigh.L': (-.2 * e, 0, .1)}); mouth(arm, f, .5 * e)
    ACT(arm, 'Select', 48, select)
    # rides: the vehicle lines up with the kid's root (see the vehicles' Mount empty)
    def rb(t, f):
        s_ = math.sin(t * 2 * math.pi); c = math.cos(t * 2 * math.pi)
        K(arm, f, {'thigh.L': (-1.25 - .35 * s_, 0, .05), 'thigh.R': (-1.25 + .35 * s_, 0, -.05), 'shin.L': (1.3 + .35 * s_, 0, 0), 'shin.R': (1.3 - .35 * s_, 0, 0),
                   'spine': (.45, 0, 0), 'upper_arm.L': (-1.25, 0, .25), 'upper_arm.R': (-1.25, 0, -.25), 'forearm.L': (-.3, 0, 0), 'forearm.R': (-.3, 0, 0), 'head': (-.35, 0, 0)})
        sec(arm, f, s_, c, .6); mouth(arm, f, .4)
    ACT(arm, 'Ride_Bike', 16, rb)
    def rs(t, f):
        s_ = math.sin(t * 2 * math.pi); push = max(0, s_)
        K(arm, f, {'thigh.L': (-.1, 0, 0), 'shin.L': (.25, 0, 0), 'thigh.R': (.5 * push - .1, 0, 0), 'shin.R': (.4 * push + .1, 0, 0),
                   'spine': (.2, 0, 0), 'upper_arm.L': (-1.1, 0, .2), 'upper_arm.R': (-1.1, 0, -.2), 'forearm.L': (-.5, 0, 0), 'forearm.R': (-.5, 0, 0)}); sec(arm, f, s_, 0, .6)
    ACT(arm, 'Ride_Scooter', 16, rs)
    def re(t, f):
        b = math.sin(t * 2 * math.pi)
        K(arm, f, {'thigh.L': (-.2, 0, 0), 'shin.L': (.35, 0, 0), 'thigh.R': (.1, 0, 0), 'shin.R': (.3, 0, 0), 'spine': (.15, 0, 0),
                   'upper_arm.L': (-1.1, 0, .2), 'upper_arm.R': (-1.1, 0, -.2), 'forearm.L': (-.5, 0, 0), 'forearm.R': (-.5, 0, 0), 'head': (0, .08 * b, 0)}); sec(arm, f, .5, b, .5); mouth(arm, f, .5)
    ACT(arm, 'Ride_EScooter', 16, re)
    def rk(t, f):
        b = math.sin(t * 2 * math.pi)
        K(arm, f, {'hips': (0, 1.2, 0), 'chest': (0, -.9, 0), 'thigh.L': (-.45, 0, .25), 'thigh.R': (-.45, 0, -.25), 'shin.L': (.8, 0, 0), 'shin.R': (.8, 0, 0),
                   'upper_arm.L': (0, 0, 1.1 + .15 * b), 'upper_arm.R': (0, 0, -1.1 + .15 * b), 'head': (0, 0, -.9)}); KL(arm, 'hips', f, (0, -.08, 0)); sec(arm, f, b, 0, .5)
    ACT(arm, 'Ride_Skate', 16, rk)
    def rr(t, f):
        s_ = math.sin(t * 2 * math.pi)
        K(arm, f, {'spine': (.45, 0, 0), 'thigh.L': (-.4, 0, .45 * max(0, s_)), 'thigh.R': (-.4, 0, -.45 * max(0, -s_)), 'shin.L': (.6, 0, 0), 'shin.R': (.6, 0, 0),
                   'upper_arm.L': (s_ * .9, 0, .2), 'upper_arm.R': (-s_ * .9, 0, -.2), 'forearm.L': (-.6, 0, 0), 'forearm.R': (-.6, 0, 0), 'hips': (0, .25 * s_, 0)})
        KL(arm, 'hips', f, (0, -.05, 0)); sec(arm, f, s_, 0)
    ACT(arm, 'Ride_Roller', 16, rr)
    def rc(t, f):
        w = math.sin(t * 4 * math.pi)
        K(arm, f, {'thigh.L': (-1.55, 0, .15), 'thigh.R': (-1.55, 0, -.15), 'shin.L': (2.0, 0, 0), 'shin.R': (2.0, 0, 0),
                   'upper_arm.L': (-2.6, 0, .5 + .1 * w), 'upper_arm.R': (-2.6, 0, -.5 - .1 * w), 'forearm.L': (-.3, 0, 0), 'forearm.R': (-.3, 0, 0), 'head': (-.25, .1 * w, 0)})
        KL(arm, 'hips', f, (0, -.22, 0)); mouth(arm, f, .9)
    ACT(arm, 'Ride_Cart', 16, rc)
    def crash(t, f):
        e = BC.smooth(0, .5, t)
        K(arm, f, {'spine': (-.4 * e, 0, .3 * e), 'upper_arm.L': (-2.6 * e, 0, .9), 'upper_arm.R': (-2.6 * e, 0, -.9), 'thigh.L': (-.8 * e, 0, 0), 'head': (-.3 * e, 0, 0)}); mouth(arm, f, e); brows(arm, f, e)
    ACT(arm, 'Ride_Crash', 16, crash, loop=False)
    for nm, P in (('Pose_Suspicious', {'head': (.1, 0, .35), 'upper_arm.L': (-.6, 0, .5), 'forearm.L': (-1.6, 0, 0)}),
                  ('Pose_MockOutrage', {'upper_arm.L': (-2.5, 0, .6), 'upper_arm.R': (-2.5, 0, -.6), 'forearm.L': (-.6, 0, 0), 'forearm.R': (-.6, 0, 0), 'spine': (-.15, 0, 0)}),
                  ('Pose_RelievedGrin', {'spine': (.3, 0, 0), 'upper_arm.L': (.2, 0, .3), 'upper_arm.R': (.2, 0, -.3), 'head': (-.2, 0, 0)})):
        ACT(arm, nm, 1, lambda t, f, P=P: K(arm, f, P), loop=False)
    role = sp.get('role')
    if role:
        def rolefn(t, f):
            w = math.sin(t * 4 * math.pi); e = BC.smooth(0, .2, t)
            if role == 'shout': P = {'upper_arm.R': (-1.7 * e, 0, -.2), 'forearm.R': (-.1, 0, 0), 'spine': (.15 * e, 0, 0), 'head': (-.15 * e, 0, 0)}; mouth(arm, f, 1.2 * e * (.7 + .3 * abs(w))); brows(arm, f, -e)
            elif role == 'shoo': P = {'upper_arm.R': (-1.6, 0, -.3), 'forearm.R': (-.8 - .6 * w, 0, 0), 'upper_arm.L': (.2, 0, .6), 'forearm.L': (-1.7, 0, 0)}; mouth(arm, f, .6)
            elif role == 'call': P = {'upper_arm.R': (-1.2 * e, 0, -.5), 'forearm.R': (-2.4 * e, 0, 0), 'head': (-.25 * e, 0, .2 * w)}; mouth(arm, f, 1.0 * e)
            elif role == 'dance': P = {'thigh.L': (-.5 * max(0, w), 0, 0), 'shin.L': (.8 * max(0, w), 0, 0), 'thigh.R': (-.5 * max(0, -w), 0, 0), 'shin.R': (.8 * max(0, -w), 0, 0),
                                       'upper_arm.L': (0, 0, 1.2), 'upper_arm.R': (0, 0, -1.2), 'forearm.L': (-.5, 0, 0), 'forearm.R': (-.5, 0, 0), 'hips': (0, .15 * w, 0)}; mouth(arm, f, .6)
            elif role == 'kick': kk = BC.smooth(.2, .45, t) * (1 - BC.smooth(.5, .8, t)); P = {'thigh.R': (-1.5 * kk + .5 * BC.smooth(0, .2, t) * (1 - BC.smooth(.2, .4, t)), 0, 0), 'shin.R': (.4 * (1 - kk), 0, 0), 'upper_arm.L': (-1.0 * kk, 0, .5), 'upper_arm.R': (.5 * kk, 0, -.5), 'spine': (-.2 * kk, 0, 0)}
            elif role == 'tattle': P = {'upper_arm.R': (-1.6 * e, 0, -.1), 'forearm.R': (-.2, 0, 0), 'upper_arm.L': (.3, 0, .3), 'forearm.L': (-1.5, 0, 0), 'head': (0, 0, .4 * e)}; mouth(arm, f, .7 * abs(w))
            else: P = {'upper_arm.R': (-2.4 * e, 0, -.4), 'forearm.R': (-.3, 0, .6 * w)}; mouth(arm, f, .5)
            K(arm, f, P)
        ACT(arm, 'Role', 32, rolefn)

# ------------------------------------------------------------------ pets
def build_pet(sp):
    cat = sp['kind'] == 'cat'; s = sp.get('scale', 1.)
    L, Hh = (.42, .24) if cat else (.62, .38)
    L *= s; Hh *= s
    bpy.ops.object.armature_add(location=(0, 0, 0)); arm = bpy.context.object; arm.name = sp['id'] + '_rig'
    bpy.ops.object.mode_set(mode='EDIT'); eb = arm.data.edit_bones; eb.remove(eb[0])
    def B(n, h, t, p=None):
        b = eb.new(n); b.head = Vector(h); b.tail = Vector(t)
        if p: b.parent = eb[p]
        return b
    hz = Hh; B('root', (0, 0, 0), (0, -.1, 0)); B('hips', (0, L * .45, hz), (0, 0, hz), 'root'); B('chest', (0, 0, hz), (0, -L * .42, hz + .02 * s), 'hips')
    B('neck', (0, -L * .42, hz + .02 * s), (0, -L * .55, hz + Hh * .45), 'chest'); B('head', (0, -L * .55, hz + Hh * .45), (0, -L * .8, hz + Hh * .5), 'neck')
    B('tail1', (0, L * .5, hz + .01), (0, L * .75, hz + Hh * (.5 if cat else .25)), 'hips'); B('tail2', (0, L * .75, hz + Hh * (.5 if cat else .25)), (0, L * .85, hz + Hh * (1.0 if cat else .45)), 'tail1')
    B('jaw', (0, -L * .62, hz + Hh * .38), (0, -L * .78, hz + Hh * .36), 'head')
    for sg, sfx in ((1, '.L'), (-1, '.R')):
        lx = sg * L * .17
        B('front' + sfx, (lx, -L * .35, hz - .02), (lx, -L * .36, Hh * .45), 'chest'); B('front2' + sfx, (lx, -L * .36, Hh * .45), (lx, -L * .38, .02), 'front' + sfx)
        B('back' + sfx, (lx, L * .38, hz - .02), (lx, L * .33, Hh * .45), 'hips'); B('back2' + sfx, (lx, L * .33, Hh * .45), (lx, L * .38, .02), 'back' + sfx)
        B('ear' + sfx, (sg * L * .1, -L * .6, hz + Hh * .7), (sg * L * .13, -L * .62, hz + Hh * (.95 if cat else .78)), 'head')
    bpy.ops.object.mode_set(mode='OBJECT')
    hp = Vector((0, -L * .66, hz + Hh * .55)); hrr = (.085 if cat else .11) * s
    parts = [dict(k='ell', c=(0, 0, hz), s=(L * .2, L * .55, Hh * .3), reg='fur'),
             dict(k='ell', c=tuple(hp), s=(hrr * 1.05, hrr * .95, hrr * .9), reg='fur'),
             dict(k='ell', c=tuple(hp + Vector((0, -hrr * .85, -hrr * .25))), s=(hrr * (.45 if cat else .5), hrr * (.4 if cat else .65), hrr * (.35 if cat else .42)), reg='belly'),
             dict(k='cap', a=(0, -L * .4, hz + .02), b=tuple(hp + Vector((0, .02, -.03))), r=hrr * .6, reg='fur'),
             dict(k='ell', c=(0, -L * .12, hz - Hh * .18), s=(L * .15, L * .4, Hh * .14), reg='belly')]
    for sg in (1, -1):
        lx = sg * L * .17
        parts += [dict(k='cap', a=(lx, -L * .35, hz - .02), b=(lx, -L * .37, .025 * s), r=.028 * s * (1 if cat else 1.4), reg='fur'),
                  dict(k='cap', a=(lx, L * .36, hz - .02), b=(lx, L * .37, .025 * s), r=.032 * s * (1 if cat else 1.4), reg='fur'),
                  dict(k='ell', c=(lx, -L * .4, .02 * s), s=(.03 * s * (1 if cat else 1.4),) * 2 + (.02 * s,), reg='paw'),
                  dict(k='ell', c=(lx, L * .35, .02 * s), s=(.03 * s * (1 if cat else 1.4),) * 2 + (.02 * s,), reg='paw')]
    objs = [ell(p['c'], p['s'], 20) if p['k'] == 'ell' else cap(p['a'], p['b'], p['r'], 16) for p in parts]
    body = join(objs, sp['id'] + '_body')
    rm = body.modifiers.new('f', 'REMESH'); rm.mode = 'VOXEL'; rm.voxel_size = .008 * s; bpy.ops.object.modifier_apply(modifier='f')
    sm = body.modifiers.new('s', 'CORRECTIVE_SMOOTH'); sm.iterations = 6; bpy.ops.object.modifier_apply(modifier='s')
    dc = body.modifiers.new('d', 'DECIMATE'); dc.ratio = .25; bpy.ops.object.modifier_apply(modifier='d'); smooth_shade(body)
    R = dict(fur=sp['color'], belly=sp.get('belly', sp['color']), paw=sp.get('belly', sp['color']), stripe=sp.get('color2', sp['color']))
    names = list(R); [body.data.materials.append(M(R[n], rough=.85)) for n in names]
    for poly in body.data.polygons:
        c = poly.center; best, bd = 'fur', 1e9
        for p in parts:
            d = BC.part_dist(c, p)[0]
            if d < bd: bd, best = d, p['reg']
        if best == 'fur' and sp.get('stripes') and c.z > hz - .02 and int(math.floor((c.y + 1) / (.045 * s))) % 2 == 0 and abs(c.x) < L * .2: best = 'stripe'
        if best == 'fur' and not cat and c.y < -L * .5 and c.z > hz + Hh * .6 and abs(c.x) > .02: best = 'stripe'
        poly.material_index = names.index(best)
    segs = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in arm.data.bones if b.name not in ('root', 'jaw') and not b.name.startswith('ear')}
    gs = {n: body.vertex_groups.new(name=n) for n in segs}
    for v in body.data.vertices:
        ds = sorted((BC.seg_dist(v.co, a, b), k) for k, (a, b) in segs.items())
        d0 = ds[0][0]; ws = [(k, math.exp(-((d - d0) / .025) ** 2)) for d, k in ds[:3]]; tot = sum(w for _, w in ws)
        for k, w in ws:
            if w / tot > .02: gs[k].add([v.index], w / tot, 'REPLACE')
    md = body.modifiers.new('rig', 'ARMATURE'); md.object = arm; body.parent = arm
    out = [body]
    # face, ears, tail, whiskers, collar
    ey = hp.y - hrr * .78; ez = hp.z + hrr * .22
    for sg, sfx in ((1, '.L'), (-1, '.R')):
        out.append(put(ell((sg * hrr * .42, ey, ez), (hrr * .2, hrr * .1, hrr * .22)), arm, 'head', 0x9ccc65 if cat else 0x3e2723, 'eye', rough=.1))
        out.append(put(ell((sg * hrr * .42, ey - .006 * s, ez), (hrr * .06 if cat else hrr * .1, hrr * .05, hrr * .19 if cat else hrr * .12)), arm, 'head', 0x111111, 'pupil', rough=.1))
        out.append(put(ell((sg * hrr * .45, ey - .009 * s, ez + hrr * .08), (hrr * .04,) * 3), arm, 'head', 0xffffff, 'glint', rough=.1))
        if cat: ear = cone(hp + Vector((sg * hrr * .55, .0, hrr * .75)), hrr * .38, 0, hrr * .7, rot=(-.2, sg * .35, 0), n=3)
        else: ear = ell(hp + Vector((sg * hrr * .85, .01, hrr * .1)), (hrr * .2, hrr * .35, hrr * .55)); ear.rotation_euler = (0, sg * .35, 0)
        out.append(put(ear, arm, 'ear' + sfx, sp['color'] if cat else sp.get('color2', sp['color']), 'ear', rough=.85))
        if cat:
            wk = [cap((sg * hrr * .3, ey - hrr * .2, ez - hrr * .45 + i * hrr * .1), (sg * hrr * 1.2, ey - hrr * .1, ez - hrr * .4 + i * hrr * .2), .0015 * s, 6) for i in range(3)]
            out.append(put(wk, arm, 'head', 0xffffff, 'whisker'))
    out.append(put(ell((0, ey - hrr * (.35 if cat else .6), ez - hrr * .3), (hrr * .14, hrr * .1, hrr * .1)), arm, 'head', 0xf48fb1 if cat else 0x111111, 'nose', rough=.3))
    out.append(put(ell((0, ey - hrr * (.25 if cat else .45), ez - hrr * .62), (hrr * .2, hrr * .1, hrr * .06)), arm, 'jaw', 0x5d2a2a, 'mouth', rough=.4))
    tl = [cap((0, L * .5, hz + .01), (0, L * .75, hz + Hh * (.5 if cat else .25)), .02 * s * (1 if cat else 1.3), 10)]
    out.append(put(tl, arm, 'tail1', sp['color'], 'tail', rough=.85))
    out.append(put([cap((0, L * .75, hz + Hh * (.5 if cat else .25)), (0, L * .85, hz + Hh * (1. if cat else .45)), .02 * s * (1 if cat else 1.2), 10)], arm, 'tail2', sp.get('color2', sp['color']) if cat else sp['color'], 'tail2', rough=.85))
    if sp.get('collar'):
        c = torus(hp + Vector((0, .045 * s, -hrr * .72)), hrr * .62, .01 * s, rot=(.9, 0, 0), seg=(24, 6))
        out.append(put(c, arm, 'neck', sp['collar'], 'collar', rough=.4))
        out.append(put(ell(hp + Vector((0, -.01 * s, -hrr * 1.15)), (.012 * s,) * 3), arm, 'neck', 0xffd54f, 'tag', rough=.2, metal=.8))
    # clips
    def legs(f, a, ph=0.):
        s_ = math.sin(f + ph)
        return {'front.L': (a * s_, 0, 0), 'front.R': (-a * s_, 0, 0), 'back.L': (-a * s_, 0, 0), 'back.R': (a * s_, 0, 0),
                'front2.L': (-max(0, -s_) * a, 0, 0), 'front2.R': (-max(0, s_) * a, 0, 0), 'back2.L': (max(0, s_) * a, 0, 0), 'back2.R': (max(0, -s_) * a, 0, 0)}
    ACT(arm, 'Idle', 48, lambda t, f: (K(arm, f, {'chest': (.02 * math.sin(t * 2 * math.pi), 0, 0), 'tail1': (.2, 0, .3 * math.sin(t * 2 * math.pi)), 'tail2': (0, 0, .4 * math.sin(t * 2 * math.pi + 1)),
                                                     'head': (0, 0, .2 * math.sin(t * 2 * math.pi)), 'ear.L': (.2 * (.9 < t), 0, 0)})))
    ACT(arm, 'Walk', 24, lambda t, f: K(arm, f, dict(legs(t * 2 * math.pi, .35), tail1=(.15, 0, .2 * math.sin(t * 2 * math.pi)), head=(0, 0, .08 * math.sin(t * 2 * math.pi)))))
    def run(t, f):
        a = t * 2 * math.pi
        P = {'front.L': (-.7 * math.sin(a), 0, 0), 'front.R': (-.7 * math.sin(a + .4), 0, 0), 'back.L': (.7 * math.sin(a + math.pi), 0, 0), 'back.R': (.7 * math.sin(a + math.pi + .4), 0, 0),
             'front2.L': (-.5 * max(0, math.sin(a)), 0, 0), 'front2.R': (-.5 * max(0, math.sin(a + .4)), 0, 0), 'back2.L': (.6 * max(0, math.sin(a)), 0, 0), 'back2.R': (.6 * max(0, math.sin(a + .4)), 0, 0),
             'hips': (.12 * math.sin(a), 0, 0), 'chest': (-.12 * math.sin(a), 0, 0), 'tail1': (-.3, 0, .2 * math.cos(a)), 'tail2': (-.3, 0, .3 * math.cos(a)), 'ear.L': (-.4, 0, 0), 'ear.R': (-.4, 0, 0)}
        K(arm, f, P); KL(arm, 'hips', f, (0, 0, .03 * abs(math.cos(a))))
    ACT(arm, 'Run', 12, run)
    ACT(arm, 'Sit', 1, lambda t, f: (K(arm, f, {'hips': (-.7, 0, 0), 'back.L': (1.1, 0, 0), 'back.R': (1.1, 0, 0), 'back2.L': (-1.6, 0, 0), 'back2.R': (-1.6, 0, 0), 'front.L': (-.6, 0, 0), 'front.R': (-.6, 0, 0), 'neck': (-.4, 0, 0), 'tail1': (.9, 0, .8)}),
                                     KL(arm, 'hips', f, (0, -Hh * .4, Hh * .1))), loop=False)
    def act(t, f):
        e = math.sin(t * math.pi)
        if cat: K(arm, f, {'front.L': (-1.0 * e, 0, 0), 'front.R': (-1.0 * e, 0, 0), 'back.L': (.6 * e, 0, 0), 'back.R': (.6 * e, 0, 0), 'chest': (-.3 * e, 0, 0), 'tail1': (-.6 * e, 0, 0), 'jaw': (.3 * e, 0, 0)}); KL(arm, 'hips', f, (0, 0, .1 * e))
        else: K(arm, f, {'neck': (-.2 * e, 0, 0), 'jaw': (.5 * abs(math.sin(t * 4 * math.pi)), 0, 0), 'tail1': (-.2, 0, .5 * math.sin(t * 8 * math.pi)), 'front.L': (-.2 * e, 0, 0), 'front.R': (-.2 * e, 0, 0)})
    ACT(arm, 'Pounce' if cat else 'Bark', 20, act, loop=False)
    ACT(arm, 'Meow' if cat else 'Pant', 24, lambda t, f: K(arm, f, {'jaw': (.4 * math.sin(t * math.pi) if cat else .25 + .1 * math.sin(t * 8 * math.pi), 0, 0), 'head': (-.2 * math.sin(t * math.pi), 0, 0)}))
    return arm, out, Hh * 2.2

# ------------------------------------------------------------------ rides
def empty(name, loc, arm):
    o = bpy.data.objects.new(name, None); o.empty_display_size = .05; bpy.context.collection.objects.link(o)
    o.parent = arm; o.parent_type = 'BONE'; o.parent_bone = 'root'; o.location = Vector(loc) - Vector((0, .2, 0))   # bone parenting offsets to the root bone's tail
    return o

def wheel(c, r, w, tire, hub, spokes=0, rot=(0, math.pi / 2, 0)):
    parts = [torus(c, r * .82, r * .18, rot=rot, seg=(28, 10))]
    hubs = [cyl(c, r * .25, w, rot=rot, n=16)]
    if spokes:
        for i in range(spokes):
            a = math.pi * i / spokes
            sp_ = cyl(c, .0035, r * 1.6, rot=(a, 0, 0), n=6); sp_.rotation_euler = (a, 0, 0); hubs.append(sp_)
    else: hubs.append(cyl(c, r * .65, w * .9, rot=rot, n=24))
    return paint(join(parts, 'tire'), tire, rough=.8), paint(join(hubs, 'hub'), hub, rough=.35, metal=.3)

def build_ride(sp):
    k = sp['kind']; col, c2 = sp['color'], sp.get('color2', 0xffffff)
    bpy.ops.object.armature_add(location=(0, 0, 0)); arm = bpy.context.object; arm.name = sp['id'] + '_rig'
    bpy.ops.object.mode_set(mode='EDIT'); eb = arm.data.edit_bones; eb.remove(eb[0])
    wheels = {'bike': [(0, -.42, .26, .26), (0, .42, .26, .26)], 'scooter': [(0, -.36, .06, .06), (0, .36, .06, .06)], 'escooter': [(0, -.42, .1, .1), (0, .42, .1, .1)],
              'skate': [(sx, sy, .03, .03) for sx in (-.08, .08) for sy in (-.25, .25)], 'cart': [(sx, sy, .05, .05) for sx in (-.22, .22) for sy in (-.28, .28)],
              'roller': [(sx, sy, .028, .028) for sx in (-.085, .085) for sy in (-.08, -.025, .025, .08)]}[k]
    b = eb.new('root'); b.head = (0, 0, 0); b.tail = (0, .2, 0)
    if k in ('bike', 'scooter', 'escooter'):
        st = eb.new('steer'); st.head = (0, wheels[0][1], wheels[0][2]); st.tail = (0, wheels[0][1] + .05, .9 if k != 'bike' else .78); st.parent = b
    for i, (x, y, z, r) in enumerate(wheels):
        w = eb.new('wheel%d' % i); w.head = (x, y, z); w.tail = (x + .1, y, z); w.parent = eb['steer'] if (i == 0 and 'steer' in eb) else b
    if k == 'bike':
        cr = eb.new('crank'); cr.head = (0, .02, .26); cr.tail = (.1, .02, .26); cr.parent = b
    bpy.ops.object.mode_set(mode='OBJECT')
    out = []
    for i, (x, y, z, r) in enumerate(wheels):
        t, h = wheel((x, y, z), r, .03 if k != 'cart' else .025, 0x212121 if k not in ('roller', 'skate', 'scooter') else c2, 0xbdbdbd if k == 'bike' else c2 if k == 'escooter' else 0xeeeeee, spokes=12 if k == 'bike' else 0)
        out += [rigid(t, arm, 'wheel%d' % i), rigid(h, arm, 'wheel%d' % i)]
    if k == 'bike':
        fr = [cap((0, -.36, .5), (0, .02, .28), .018), cap((0, .02, .28), (0, .38, .27), .016), cap((0, .02, .28), (0, .05, .62), .018), cap((0, .05, .6), (0, -.33, .56), .018), cap((0, .05, .6), (0, .4, .28), .013)]
        out.append(put(fr, arm, 'root', col, 'frame', rough=.3, metal=.3))
        out.append(put([flat(SHAPES['bolt'], (sg * .022, -.12, .44), .14, c2, thick=.004, curve=0) for sg in (1,)], arm, 'root', c2, 'bolt'))
        bl = flat(SHAPES['bolt'], (-.022, -.12, .44), .14, c2, thick=.004, curve=0); bl.rotation_euler = (0, 0, math.pi); out.append(put(bl, arm, 'root', c2, 'bolt2'))
        for o in out[-2:]: o.rotation_euler = (0, 0, math.pi / 2) if o.name.startswith('bolt') and False else o.rotation_euler
        out.append(put([cap((0, -.42, .26), (0, -.38, .6), .014), cap((-.24, -.33, .72), (.24, -.33, .72), .014), cap((0, -.38, .6), (0, -.33, .72), .014)], arm, 'steer', col, 'fork', rough=.3, metal=.3))
        out.append(put([cap((sg * .24, -.33, .72), (sg * .3, -.33, .72), .022) for sg in (1, -1)], arm, 'steer', 0x212121, 'grips', rough=.8))
        out.append(put([ell((0, .07, .68), (.065, .13, .03))], arm, 'root', sp.get('seat', 0x212121), 'seat', rough=.7))
        out.append(put([cap((0, .02, .26), (0, .02 + .12 * math.cos(a), .26 + .12 * math.sin(a)), .01) for a in (0, math.pi)] + [box((sg * .07, .02 + sg * .12, .26), (.06, .04, .015)) for sg in (1, -1)], arm, 'crank', c2, 'pedals', rough=.5))
        anchors = dict(Mount=(0, .07, .2), HandL=(.24, -.33, .72), HandR=(-.24, -.33, .72), FootL=(.07, .14, .26), FootR=(-.07, -.1, .26))
    elif k in ('scooter', 'escooter'):
        e = k == 'escooter'; L = .42 if e else .36
        deck = box((0, 0, .1 if e else .07), (.14, L * 1.85, .035))
        out.append(put([deck], arm, 'root', col, 'deck', rough=.4))
        out.append(put([box((0, 0, (.1 if e else .07) + .02), (.13, L * 1.6, .006))], arm, 'root', 0x111111, 'grip', rough=.9))
        out.append(put([cap((0, -L, .1), (0, -L + .04, .9), .02), cap((-.24, -L + .04, .9), (.24, -L + .04, .9), .016)], arm, 'steer', col if not e else 0x212121, 'stem', rough=.35, metal=.4))
        out.append(put([cap((sg * .24, -L + .04, .9), (sg * .3, -L + .04, .9), .022) for sg in (1, -1)], arm, 'steer', c2, 'grips'))
        out.append(put([box((0, L * .95, .16 if e else .12), (.08, .12, .02))], arm, 'root', c2 if not e else 0x212121, 'fender'))
        if e:
            out.append(put([box((0, 0, .065), (.12, L * 1.4, .04))], arm, 'root', c2, 'battery', rough=.4))
            out.append(put([cyl((0, -L + .01, .8), .03, .02, rot=(math.pi / 2, 0, 0))], arm, 'steer', 0xffffee, 'headlight', emit=4.))
            out.append(put([box((0, L * 1.02, .17), (.06, .015, .02))], arm, 'root', 0xff1744, 'taillight', emit=3.))
        anchors = dict(Mount=(0, 0, (.1 if e else .07) + .02), HandL=(.24, -L + .04, .9), HandR=(-.24, -L + .04, .9), FootL=(.04, -.08, .12), FootR=(-.04, .1, .12))
    elif k == 'skate':
        deck = ell((0, 0, .075), (.11, .4, .012), 24); apply_all(deck)
        for v in deck.data.vertices: v.co.z += max(0, abs(v.co.y) - .3) * .6
        out.append(put([deck], arm, 'root', col, 'deck', rough=.5))
        out.append(put([flat(SHAPES['star'], (0, 0, .06), .14, sp.get('decal', 0xffffff), thick=.003, curve=0)], arm, 'root', sp.get('decal', 0xffffff), 'star'))
        out[-1].rotation_euler = (math.pi / 2, 0, 0)
        out.append(put([box((0, sy, .05), (.12, .03, .02)) for sy in (-.25, .25)], arm, 'root', 0xbdbdbd, 'trucks', rough=.3, metal=.6))
        anchors = dict(Mount=(0, 0, .09), FootL=(.0, -.18, .09), FootR=(0, .18, .09))
    elif k == 'cart':
        bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, .55)); bk = bpy.context.object; bk.scale = (.5, .7, .42); apply_all(bk)
        bm = bmesh.new(); bm.from_mesh(bk.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z > .9], context='FACES')
        bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=5, use_grid_fill=True); bm.to_mesh(bk.data); bm.free()
        wf = bk.modifiers.new('w', 'WIREFRAME'); wf.thickness = .008; bpy.context.view_layer.objects.active = bk; bpy.ops.object.modifier_apply(modifier='w')
        out.append(put([bk], arm, 'root', col, 'basket', rough=.2, metal=.9))
        out.append(put([cap((sx, sy, .08), (sx * .9, sy * .9, .34), .012) for sx in (-.22, .22) for sy in (-.28, .28)] + [box((0, 0, .2), (.48, .62, .01))], arm, 'root', col, 'chassis', rough=.2, metal=.9))
        out.append(put([cap((-.25, .42, .85), (.25, .42, .85), .022), cap((-.24, .35, .76), (-.25, .42, .85), .012), cap((.24, .35, .76), (.25, .42, .85), .012)], arm, 'root', c2, 'handle', rough=.4))
        anchors = dict(Mount=(0, 0, .36), HandL=(.2, -.3, .78), HandR=(-.2, -.3, .78))
    else:   # rollerblades: two boots that the runtime puts on the kid's feet
        for sg, nm in ((1, 'L'), (-1, 'R')):
            x = sg * .085
            bt = [ell((x, 0, .12), (.05, .1, .07)), cap((x, .02, .12), (x, .03, .23), .05), box((x, 0, .055), (.035, .21, .02))]
            o = put(bt, arm, 'root', col, 'skate_' + nm, rough=.45); out.append(o)
            out.append(put([torus((x, .03, .2 - i * .045), .052, .009, seg=(20, 6)) for i in range(2)], arm, 'root', sp.get('strap', 0xffffff), 'strap_' + nm))
        anchors = dict(Mount=(0, 0, .06), FootL=(.085, 0, .08), FootR=(-.085, 0, .08))
    for n, p in anchors.items(): empty(n, p, arm)
    for i, (x, y, z, r) in enumerate(wheels):
        pass
    def roll(t, f):
        P = {'wheel%d' % i: (2 * math.pi * t * (1 if k != 'roller' else 3), 0, 0) for i in range(len(wheels))}
        for bn, rot in P.items():
            pb = arm.pose.bones[bn]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, rot[0], 0); pb.keyframe_insert('rotation_euler', frame=f)
        if 'crank' in arm.pose.bones:
            pb = arm.pose.bones['crank']; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 2 * math.pi * t, 0); pb.keyframe_insert('rotation_euler', frame=f)
        if 'steer' in arm.pose.bones: K(arm, f, {'steer': (0, .08 * math.sin(t * 2 * math.pi), 0)})
    ACT(arm, 'Roll', 16, roll)
    ACT(arm, 'Idle', 16, lambda t, f: K(arm, f, {'root': (0, 0, 0)}))
    ACT(arm, 'Crash', 20, lambda t, f: K(arm, f, {'root': (0, 1.3 * BC.smooth(0, .7, t), .4 * BC.smooth(0, .7, t))}), loop=False)
    return arm, out, 1.0

def build_slipper(sp):
    bpy.ops.object.armature_add(location=(0, 0, 0)); arm = bpy.context.object; arm.name = 'slipper_rig'
    bpy.ops.object.mode_set(mode='EDIT'); eb = arm.data.edit_bones; b = eb[0]; b.name = 'root'; b.head = (0, 0, 0); b.tail = (0, .1, 0); bpy.ops.object.mode_set(mode='OBJECT')
    sole = ell((0, 0, .012), (.05, .13, .012), 28); apply_all(sole)
    for v in sole.data.vertices: v.co.x *= 1 + .25 * max(0, -v.co.y / .13); v.co.x *= 1 - .2 * max(0, v.co.y / .13)
    out = [put(sole, arm, 'root', sp['color'], 'sole', rough=.5)]
    out.append(put([ell((0, 0, .0), (.052, .132, .005), 28)], arm, 'root', 0x00838f, 'tread', rough=.9))
    straps = [cap((0, -.075, .02), (sg * .045, .01, .03), .008, 10) for sg in (1, -1)] + [cyl((0, -.075, .02), .006, .025, n=8)]
    out.append(put(straps, arm, 'root', sp['color2'], 'strap', rough=.4))
    ACT(arm, 'Spin', 12, lambda t, f: K(arm, f, {'root': (2 * math.pi * t, 0, .3)}))
    return arm, out, .3

# ------------------------------------------------------------------ finishing, previews, export
def finish(name, arm, meshes, lod=True):
    meshes = [o for o in meshes if o and o.type == 'MESH']
    body = join(meshes, name + '_LOD0')   # keeps every vertex group and material; the armature modifier stays
    if not any(m.type == 'ARMATURE' for m in body.modifiers):
        md = body.modifiers.new('rig', 'ARMATURE'); md.object = arm
    body.parent = arm
    for m in body.modifiers:
        if m.type == 'ARMATURE': m.object = arm
    try:
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.01); bpy.ops.object.mode_set(mode='OBJECT')
    except Exception as e:
        bpy.ops.object.mode_set(mode='OBJECT'); print('UV skipped', e)
    smooth_shade(body)
    tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
    l1 = None
    if lod:
        l1 = body.copy(); l1.data = body.data.copy(); l1.name = name + '_LOD1'; bpy.context.collection.objects.link(l1)
        bpy.ops.object.select_all(action='DESELECT'); l1.select_set(True); bpy.context.view_layer.objects.active = l1
        dc = l1.modifiers.new('lod', 'DECIMATE'); dc.ratio = .4
        bpy.ops.object.modifier_move_to_index(modifier='lod', index=0); bpy.ops.object.modifier_apply(modifier='lod')
    return body, l1, tris

def setup_scene():
    sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y = 480, 720
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.62, .8, .92, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
    bpy.ops.object.light_add(type='SUN', location=(2, -3, 4)); sun = bpy.context.object; sun.data.energy = 3.2; sun.rotation_euler = (.75, .15, .5)
    bpy.ops.object.light_add(type='AREA', location=(-1.5, 2.5, 2.4)); rim = bpy.context.object; rim.data.energy = 120; rim.data.size = 2; rim.rotation_euler = (-1.0, 0, -2.6)
    bpy.ops.mesh.primitive_plane_add(size=8); fl = bpy.context.object; fl.name = 'PreviewFloor'; fl.data.materials.append(M(0xe6dcc6, .9))
    bpy.ops.object.camera_add(); cam = bpy.context.object; sc.camera = cam; cam.data.lens = 60
    sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'MATERIAL'; sh.show_cavity = True; sh.show_shadows = True
    sc.display.shading.cavity_type = 'BOTH'
    return cam

def shoot(cam, H, name, angle, cycles=False, zoom=1., look_z=None):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES' if cycles else 'BLENDER_WORKBENCH'
    if cycles: sc.cycles.samples = 20; sc.cycles.device = 'CPU'
    d = (2.2 + H * 1.9) * zoom; lz = look_z if look_z is not None else H * .5
    cam.location = (math.sin(angle) * d, -math.cos(angle) * d, lz + .2 * zoom)
    cam.rotation_euler = (Vector((0, 0, lz)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(PREV, name + '.png'); bpy.ops.render.render(write_still=True)

def pose(arm, act, frame):
    for pb in arm.pose.bones: pb.rotation_euler = (0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    a = bpy.data.actions.get(act)
    if a: arm.animation_data.action = a; bpy.context.scene.frame_set(frame)

def build(cid):
    t0 = time.time()
    BC.clear(); _MATS.clear()
    sp = ALL[cid]; kind = sp.get('kind')
    if kind in ('cat', 'dog'): arm, parts, H = build_pet(sp)
    elif kind in ('bike', 'scooter', 'escooter', 'skate', 'cart', 'roller'): arm, parts, H = build_ride(sp)
    elif kind == 'slipper': arm, parts, H = build_slipper(sp)
    else:
        J, hr, s = plan(sp)
        arm = add_rig(sp, J, hr, s)
        body, tw, bb, cz, sz = build_body(sp, J, hr, s, arm)
        parts = [body] + build_face(sp, J, hr, s, arm) + build_hair(sp, J, hr, s, arm) + build_head(sp, J, hr, s, arm, tw, cz, sz) + build_extras(sp, J, hr, s, arm, tw, bb, cz, sz)
        biped_anims(arm, sp); H = J['headtop'][2]
    lod0, lod1, tris = finish(cid, arm, parts, lod=kind not in ('slipper',))
    for t in arm.animation_data.nla_tracks: t.mute = True
    cam = setup_scene()
    shoot(cam, H, cid + '-front', .4, cycles=True)
    if lod1: lod1.hide_render = True
    if not kind:
        shoot(cam, H, cid + '-back', math.pi + .5)
        shoot(cam, H, cid + '-face', .15, zoom=.42, look_z=H - .25 * (H / 1.33))
        for act, fr in (('Run', 4), ('Victory', 12), ('Ride_Bike', 4), ('Laugh', 12), ('DoubleJump', 7)):
            pose(arm, act, fr); shoot(cam, H, f'{cid}-{act.lower()}', .7)
    elif kind in ('cat', 'dog'):
        pose(arm, 'Run', 3); shoot(cam, H, cid + '-run', 1.2)
    elif kind != 'slipper':
        shoot(cam, H, cid + '-side', 1.57)
    arm.animation_data.action = None
    for t in arm.animation_data.nla_tracks: t.mute = False
    if lod1: lod1.hide_render = False
    for o in [o for o in bpy.data.objects if o.name.startswith('PreviewFloor') or o.type in ('CAMERA', 'LIGHT')]:
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, cid + '.blend'), compress=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, cid + '.fbx'), use_selection=False, object_types={'ARMATURE', 'MESH', 'EMPTY'},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_nla_strips=True, bake_anim_use_all_actions=False, bake_anim_simplify_factor=1.0)
    acts = [a.name for a in bpy.data.actions]
    print(f'CAST {cid}: tris={tris} bones={len(arm.data.bones)} clips={len(acts)} {acts} {time.time() - t0:.0f}s')

if __name__ == '__main__':
    ids = []
    for a in ARGS[1:] or ['boys', 'girls', 'adults', 'others']:
        ids += GROUPS.get(a, [a])
    failed = []
    for cid in ids:
        try: build(cid)
        except Exception as e:
            import traceback; traceback.print_exc(); failed.append(cid); print('CAST FAILED', cid, e)
    print('CAST FAILED LIST', failed)
    if not failed: print('BLENDER BUILD OK')
