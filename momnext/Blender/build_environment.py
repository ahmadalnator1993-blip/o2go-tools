"""Street environment kit for Run From Your Mom: Levantine old-town houses, street props, gameplay hazards.
Run headless:  blender -b --factory-startup -P build_environment.py -- <out dir> [model names...]
Writes per model: <name>.fbx (root EMPTY <name> + meshes + EMPTY 'front'), <name>.png preview;
plus contact_sheet.png (a little street) and env_kit.blend.
Everything is original procedural geometry: no downloaded assets, textures, fonts or text.
Conventions: metres, Z up, street side = -Y. Houses: facade plane y=0, building toward +Y, x in [-W/2, W/2].
Props/hazards: centred on x=y=0, bottom on z=0 (melon centre z=.45; slipper and coin centred at the origin).
UVs: world-scale box projection, 1 UV unit = 1 metre.
"""
import bpy, bmesh, sys, os, math, random
from mathutils import Vector, Matrix, Euler

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = os.path.abspath(ARGS[0] if ARGS else 'out/env')
ONLY = ARGS[1:]
os.makedirs(OUT, exist_ok=True)
SAMPLES = int(os.environ.get('ENV_SAMPLES', '32'))
PI = math.pi

# ---------------------------------------------------------------- materials
PAL = {  # name: (hex sRGB, roughness, metallic)
    'stone': (0xE6D7BC, .82, 0), 'stone_dark': (0xC9B593, .8, 0),
    'plaster_cream': (0xF2E2C0, .9, 0), 'plaster_peach': (0xF1B58E, .9, 0),
    'plaster_mint': (0xA6D9C1, .9, 0), 'plaster_sky': (0xA3CBEA, .9, 0),
    'wood': (0xB0743E, .7, 0), 'wood_dark': (0x6E4527, .7, 0),
    'shutter_green': (0x4F9E5B, .6, 0), 'shutter_blue': (0x3D73BD, .6, 0), 'shutter_teal': (0x23A09B, .6, 0),
    'metal_dark': (0x3A3A42, .45, .6), 'metal_light': (0xAEB3B8, .4, .6),
    'glass': (0x2C3E52, .06, .2),
    'awning_teal': (0x1FAE9F, .85, 0), 'awning_red': (0xDA4136, .85, 0), 'awning_yellow': (0xF4B42C, .85, 0),
    'fabric_white': (0xF5F0E4, .9, 0), 'fabric_red': (0xD7383B, .85, 0), 'fabric_blue': (0x3A6FD8, .85, 0),
    'fabric_yellow': (0xF6C443, .85, 0),
    'tank_black': (0x2A2A2E, .45, 0), 'tank_white': (0xEDEDE6, .5, 0),
    'plant': (0x62AE3F, .8, 0), 'plant_dark': (0x3B7D30, .8, 0), 'terracotta': (0xC96638, .85, 0),
    'sign_board': (0xF4EFE3, .7, 0),
    'fruit_orange': (0xF6891A, .5, 0), 'fruit_red': (0xC9232B, .4, 0), 'fruit_green': (0x86C23A, .45, 0),
    'fruit_yellow': (0xF4C22C, .35, .35),
    'cardboard': (0xC79B62, .9, 0), 'tape_amber': (0xF3A41B, .6, 0), 'rubber': (0x262628, .85, 0),
    'carpaint_red': (0xD9413A, .3, .1), 'carpaint_cream': (0xF0E3C1, .3, .1), 'carpaint_blue': (0x4A8FD6, .3, .1),
    'chrome': (0xDCE0E4, .15, 1.0), 'light_bulb': (0xFFE3A6, .4, 0),
    'rug_plum': (0x7C2A57, .9, 0), 'rug_gold': (0xE2A72C, .8, 0),
    'melon_green': (0x47A23E, .45, 0), 'melon_dark': (0x1E5A26, .45, 0),
    'slipper_blue': (0x3C82E6, .6, 0), 'skin_cat': (0xF2923A, .8, 0), 'white': (0xF7F6F0, .6, 0),
}
MATS = {}

def lin(h):
    c = [((h >> s) & 255) / 255 for s in (16, 8, 0)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)

def make_materials():
    for n, (h, rough, metal) in PAL.items():
        m = bpy.data.materials.new(n); m.use_nodes = True
        b = m.node_tree.nodes['Principled BSDF']
        col = (*lin(h), 1)
        b.inputs['Base Color'].default_value = col; m.diffuse_color = col
        b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
        if n == 'light_bulb':
            b.inputs['Emission Color'].default_value = col; b.inputs['Emission Strength'].default_value = 5.0
        MATS[n] = m

# ---------------------------------------------------------------- geometry accumulator
def V3(x, y, z): return Vector((x, y, z))

def newell(pts):
    n = Vector((0, 0, 0))
    for i in range(len(pts)):
        a, b = pts[i], pts[(i + 1) % len(pts)]
        n.x += (a.y - b.y) * (a.z + b.z); n.y += (a.z - b.z) * (a.x + b.x); n.z += (a.x - b.x) * (a.y + b.y)
    return n

def nrm(M, n):
    return (M.to_3x3().inverted_safe().transposed() @ Vector(n)) if M is not None else Vector(n)

class Geo:
    def __init__(s): s.V, s.F, s.M = [], [], []
    def face(s, pts, mat, want=None):
        pts = [Vector(p) for p in pts]
        if want is not None and newell(pts).dot(Vector(want)) < 0: pts = pts[::-1]
        b = len(s.V); s.V.extend(pts); s.F.append(list(range(b, b + len(pts)))); s.M.append(mat)
    def mesh(s, verts, faces, mats):
        b = len(s.V); s.V.extend(Vector(v) for v in verts)
        for i, f in enumerate(faces):
            s.F.append([b + k for k in f]); s.M.append(mats[i] if isinstance(mats, list) else mats)
    def add_bm(s, bm, mat):
        bm.verts.index_update(); b = len(s.V)
        s.V.extend(v.co.copy() for v in bm.verts)
        for f in bm.faces:
            s.F.append([b + v.index for v in f.verts]); s.M.append(mat(f) if callable(mat) else mat)
    def extend(s, o, M=None):
        b = len(s.V); s.V.extend((M @ v) if M else v.copy() for v in o.V)
        flip = M is not None and M.to_3x3().determinant() < 0   # a mirror turns faces inside out
        s.F.extend([[b + k for k in (f[::-1] if flip else f)] for f in o.F]); s.M.extend(o.M)

def TR(x=0, y=0, z=0, rx=0, ry=0, rz=0, s=None):
    m = Matrix.Translation((x, y, z)) @ Euler((rx, ry, rz), 'XYZ').to_matrix().to_4x4()
    if s is not None:
        sc = Matrix.Identity(4); sc[0][0], sc[1][1], sc[2][2] = s if isinstance(s, (tuple, list)) else (s, s, s)
        m = m @ sc
    return m

def bevel_bm(bm, off, seg=1, ang=.6, only=None):
    es = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > ang and (only is None or only(e))]
    if es and off > 0:
        bmesh.ops.bevel(bm, geom=es, offset=off, offset_type='OFFSET', segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)

def box(g, mat, c, s, bev=0., seg=1, M=None, front_only=False):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = V3(v.co.x * s[0], v.co.y * s[1], v.co.z * s[2])
    if bev:
        only = (lambda e: any(f.normal.y < -.9 for f in e.link_faces)) if front_only else None
        bevel_bm(bm, min(bev, min(s) * .45), seg, only=only)
    T = Matrix.Translation(c)
    if M is not None: T = M @ T
    bmesh.ops.transform(bm, matrix=T, verts=bm.verts)
    g.add_bm(bm, mat); bm.free()

def bx(g, mat, x0, x1, y0, y1, z0, z1, bev=0., seg=1, M=None, front_only=False):
    box(g, mat, ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)), bev, seg, M, front_only)

def quadbar(g, mat, p0, p1, w, d=None):
    """cheap 4-sided bar without caps between two points"""
    cyl(g, mat, p0, p1, w * .7071, seg=4, caps=False, phase=PI / 4, sx=1, sy=(d or w) / w)

def cyl(g, mat, p0, p1, r, r2=None, seg=12, caps=True, bev=0., M=None, phase=0., sx=1., sy=1.):
    p0, p1 = Vector(p0), Vector(p1); d = p1 - p0; L = d.length
    if L < 1e-6: return
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=caps, cap_tris=False, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=L)
    if phase: bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(phase, 3, 'Z'))
    if sx != 1 or sy != 1:
        for v in bm.verts: v.co.x *= sx; v.co.y *= sy
    if bev and caps: bevel_bm(bm, bev, 1, ang=.9)
    T = Matrix.Translation((p0 + p1) / 2) @ d.normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4()
    if M is not None: T = M @ T
    bmesh.ops.transform(bm, matrix=T, verts=bm.verts)
    g.add_bm(bm, mat); bm.free()

def lathe(g, mat, prof, seg=16, M=None, matf=None, twist=None, caps=True, phase=0.):
    """revolve (r, z) profile around local Z. Profile runs bottom -> top along the outside."""
    V, F, FM, rings = [], [], [], []
    for k, (r, z) in enumerate(prof):
        if r < 1e-6:
            rings.append([len(V)]); V.append(V3(0, 0, z)); continue
        tw = twist(k) if twist else 0.; ids = []
        for j in range(seg):
            a = phase + tw + 2 * PI * j / seg; ids.append(len(V)); V.append(V3(r * math.cos(a), r * math.sin(a), z))
        rings.append(ids)
    for k in range(len(rings) - 1):
        A, B = rings[k], rings[k + 1]
        if len(A) == 1 and len(B) == 1: continue
        for j in range(seg):
            jn = (j + 1) % seg
            f = [A[0], B[jn], B[j]] if len(A) == 1 else [A[j], A[jn], B[0]] if len(B) == 1 else [A[j], A[jn], B[jn], B[j]]
            F.append(f); FM.append(matf(k, j) if matf else mat)
    if caps:
        if len(rings[0]) > 1: F.append(rings[0][::-1]); FM.append(matf(-1, 0) if matf else mat)
        if len(rings[-1]) > 1: F.append(list(rings[-1])); FM.append(matf(len(rings) - 1, 0) if matf else mat)
    if M is not None: V = [M @ v for v in V]
    g.mesh(V, F, FM)

def sphere(g, mat, c, r, seg=12, rings=8, scale=(1, 1, 1), M=None, matf=None):
    prof = [(r * math.sin(PI * i / rings), -r * math.cos(PI * i / rings)) for i in range(rings + 1)]
    T = Matrix.Translation(c) @ TR(s=scale)
    if M is not None: T = M @ T
    lathe(g, mat, prof, seg, T, matf)

def blob(g, mat, c, r, sub=1, scale=(1, 1, 1), jit=.12, seed=0, M=None):
    rnd = random.Random(seed); bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    for v in bm.verts:
        k = 1 + rnd.uniform(-jit, jit); v.co = V3(v.co.x * k * scale[0], v.co.y * k * scale[1], v.co.z * k * scale[2])
    T = Matrix.Translation(c)
    if M is not None: T = M @ T
    bmesh.ops.transform(bm, matrix=T, verts=bm.verts)
    g.add_bm(bm, mat); bm.free()

def tube(g, mat, pts, r, seg=6, caps=True, radii=None, matf=None):
    pts = [Vector(p) for p in pts]; n = len(pts)
    T = [(pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized() for i in range(n)]
    ref = V3(0, 0, 1) if abs(T[0].z) < .9 else V3(1, 0, 0)
    N = (ref - T[0] * ref.dot(T[0])).normalized()
    V, F, FM, rings = [], [], [], []
    for i in range(n):
        t = T[i]; N = (N - t * N.dot(t)).normalized(); B = t.cross(N); rr = radii[i] if radii else r
        ids = []
        for j in range(seg):
            a = 2 * PI * j / seg; ids.append(len(V)); V.append(pts[i] + (N * math.cos(a) + B * math.sin(a)) * rr)
        rings.append(ids)
    for i in range(n - 1):
        for j in range(seg):
            jn = (j + 1) % seg; F.append([rings[i][j], rings[i][jn], rings[i + 1][jn], rings[i + 1][j]])
            FM.append(matf(i, j) if matf else mat)
    if caps:
        F.append(rings[0][::-1]); FM.append(mat); F.append(list(rings[-1])); FM.append(mat)
    g.mesh(V, F, FM)

def area2(pts):
    return sum(pts[i][0] * pts[(i + 1) % len(pts)][1] - pts[(i + 1) % len(pts)][0] * pts[i][1] for i in range(len(pts))) / 2

def prism(g, mat, pts, d, M=None, sidemat=None, front=True, back=True):
    """2D polygon (x,z) extruded along +Y from 0 to d, then transformed by M"""
    M = M if M is not None else Matrix.Identity(4)
    F = [M @ V3(x, 0, z) for x, z in pts]; B = [M @ V3(x, d, z) for x, z in pts]
    if front: g.face(F, mat, nrm(M, (0, -1, 0)))
    if back: g.face(B, mat, nrm(M, (0, 1, 0)))
    ccw = area2(pts) > 0; n = len(pts)
    for i in range(n):
        j = (i + 1) % n; dx, dz = pts[j][0] - pts[i][0], pts[j][1] - pts[i][1]
        w = (dz, 0, -dx) if ccw else (-dz, 0, dx)
        g.face([F[i], F[j], B[j], B[i]], sidemat or mat, nrm(M, w))

def band(g, mat, inner, outer, y0, y1, M=None, iside=True, oside=True, ends=True, front=True):
    """a frame strip between two open chains of (x,z) points, from y0 (front) to y1"""
    M = M if M is not None else Matrix.Identity(4); n = len(inner)
    fi = [M @ V3(x, y0, z) for x, z in inner]; fo = [M @ V3(x, y0, z) for x, z in outer]
    bi = [M @ V3(x, y1, z) for x, z in inner]; bo = [M @ V3(x, y1, z) for x, z in outer]
    for i in range(n - 1):
        mi = ((inner[i][0] + inner[i + 1][0]) / 2, (inner[i][1] + inner[i + 1][1]) / 2)
        mo = ((outer[i][0] + outer[i + 1][0]) / 2, (outer[i][1] + outer[i + 1][1]) / 2)
        din = (mi[0] - mo[0], 0, mi[1] - mo[1])
        if front: g.face([fi[i], fi[i + 1], fo[i + 1], fo[i]], mat, nrm(M, (0, -1, 0)))
        if iside: g.face([fi[i], fi[i + 1], bi[i + 1], bi[i]], mat, nrm(M, din))
        if oside: g.face([fo[i], fo[i + 1], bo[i + 1], bo[i]], mat, nrm(M, (-din[0], 0, -din[2])))
    if ends:
        for i, k in ((0, 1), (n - 1, n - 2)):
            dx, dz = inner[i][0] - inner[k][0], inner[i][1] - inner[k][1]
            g.face([fi[i], fo[i], bo[i], bi[i]], mat, nrm(M, (dx, 0, dz)))

def gpanel(g, mat, x0, x1, z0, z1, y0=0., d=.2, grooves=(), gd=.03, gw=.035, sides='lr', axis='z', M=None, back=False):
    """slab with V-grooves on its front face. axis='z': grooves are horizontal lines at the given z values;
    axis='x': vertical lines at the given x values. sides: any of l r t b."""
    M = M if M is not None else Matrix.Identity(4)
    if axis == 'z': s0, s1, t0, t1 = z0, z1, x0, x1; P = lambda t, s, y: M @ V3(t, y, s)
    else: s0, s1, t0, t1 = x0, x1, z0, z1; P = lambda t, s, y: M @ V3(s, y, t)
    prof = [(s0, 0.)]
    for q in sorted(grooves):
        if s0 + gw * 1.5 < q < s1 - gw * 1.5: prof += [(q - gw, 0.), (q, gd), (q + gw, 0.)]
    prof.append((s1, 0.))
    tdir = (1, 0, 0) if axis == 'z' else (0, 0, 1); sdir = (0, 0, 1) if axis == 'z' else (1, 0, 0)
    neg = lambda v: tuple(-c for c in v)
    for i in range(len(prof) - 1):
        (sa, oa), (sb, ob) = prof[i], prof[i + 1]
        g.face([P(t0, sa, y0 + oa), P(t1, sa, y0 + oa), P(t1, sb, y0 + ob), P(t0, sb, y0 + ob)], mat, nrm(M, (0, -1, 0)))
    side_t0 = 'l' if axis == 'z' else 'b'; side_t1 = 'r' if axis == 'z' else 't'
    side_s0 = 'b' if axis == 'z' else 'l'; side_s1 = 't' if axis == 'z' else 'r'
    for tt, key, w in ((t0, side_t0, neg(tdir)), (t1, side_t1, tdir)):
        if key in sides:
            g.face([P(tt, s0, y0), P(tt, s1, y0), P(tt, s1, y0 + d), P(tt, s0, y0 + d)], mat, nrm(M, w))
    for ss, key, w in ((s0, side_s0, neg(sdir)), (s1, side_s1, sdir)):
        if key in sides:
            g.face([P(t0, ss, y0), P(t1, ss, y0), P(t1, ss, y0 + d), P(t0, ss, y0 + d)], mat, nrm(M, w))
    if back:
        g.face([P(t0, s0, y0 + d), P(t1, s0, y0 + d), P(t1, s1, y0 + d), P(t0, s1, y0 + d)], mat, nrm(M, (0, 1, 0)))

def arc(cx, cz, r, a0, a1, n):
    return [(cx + r * math.cos(a0 + (a1 - a0) * i / n), cz + r * math.sin(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]

def outline(x0, x1, zb, zt, arch, off=0., n=6, top_extra=0.):
    """open chain round an opening from bottom-left, over the top, to bottom-right (offset outward by off)"""
    if not arch:
        return [(x0 - off, zb), (x0 - off, zt + off + top_extra), (x1 + off, zt + off + top_extra), (x1 + off, zb)]
    r = (x1 - x0) / 2; cx = (x0 + x1) / 2; zs = zt - r
    return [(x0 - off, zb)] + arc(cx, zs, r + off, PI, 0, n) + [(x1 + off, zb)]
ARCH_N = 6

# ---------------------------------------------------------------- architecture pieces
SK = .2        # facade skin depth (window reveal)
GLY = .165     # glass plane
COURSE = .5    # stone course height

class Op:
    def __init__(s, kind, x, w, zb, h, arch=False, **kw):
        s.kind, s.x, s.w, s.arch = kind, x, w, arch
        s.x0, s.x1 = x - w / 2, x + w / 2
        s.zb_rel, s.h = zb, h; s.kw = kw

def courses_for(z0, z1, on):
    if not on: return ()
    return [k * COURSE for k in range(int(z0 / COURSE) + 1, int(z1 / COURSE) + 1)]

def wall_floor(g, W, z0, z1, ops, wall, stone):
    gr = courses_for(z0, z1, stone)
    cur = -W / 2
    for op in sorted(ops, key=lambda o: o.x0):
        if op.x0 > cur + 1e-4: gpanel(g, wall, cur, op.x0, z0, z1, 0, SK, gr, sides='lr')
        if op.zb > z0 + 1e-3: gpanel(g, wall, op.x0, op.x1, z0, op.zb, 0, SK, gr, sides='t')
        if op.zt < z1 - 1e-3: gpanel(g, wall, op.x0, op.x1, op.zt, z1, 0, SK, gr, sides='b')
        if op.arch:
            r = op.w / 2; cx = op.x; zs = op.zt - r
            inner = arc(cx, zs, r, PI, 0, 6); outer = []
            for (px, pz) in inner:
                dx, dz = px - cx, pz - zs; t = min(r / abs(dx) if abs(dx) > 1e-6 else 9, r / dz if dz > 1e-6 else 9)
                outer.append((cx + dx * t, zs + dz * t))
            band(g, wall, inner, outer, 0, SK, oside=False, ends=False)
        cur = op.x1
    if cur < W / 2 - 1e-4: gpanel(g, wall, cur, W / 2, z0, z1, 0, SK, gr, sides='lr')

def surround(g, op, trim, f=.15, sill=True, lintel=True):
    if op.arch:
        inner = outline(op.x0, op.x1, op.zb, op.zt, True); outer = outline(op.x0, op.x1, op.zb, op.zt, True, f)
        band(g, trim, inner, outer, -.06, 0, ends=True)
        box(g, trim, (op.x, -.06, op.zt + f * .55), (.2, .1, f * 1.5), bev=.02, front_only=True)   # keystone
    else:
        inner = outline(op.x0, op.x1, op.zb, op.zt, False)
        outer = outline(op.x0, op.x1, op.zb, op.zt, False, f, top_extra=.08 if lintel else 0)
        band(g, trim, inner, outer, -.06, 0, ends=True)
    if sill:
        bx(g, trim, op.x0 - f - .06, op.x1 + f + .06, -.14, .04, op.zb - .1, op.zb + .005, bev=.025, front_only=True)

def joinery(g, op, mat='white', mull=True, transom=True):
    inner = outline(op.x0, op.x1, op.zb, op.zt, op.arch, -.07); outer = outline(op.x0, op.x1, op.zb, op.zt, op.arch)
    band(g, mat, inner, outer, .1, GLY, oside=False)
    bx(g, mat, op.x0 + .07, op.x1 - .07, .1, .1, op.zb, op.zb + .07) if False else None
    pane = inner[1:-1] if op.arch else inner
    pts = [V3(x, GLY, z) for x, z in ([(op.x0 + .07, op.zb + .07)] + pane[1:-1] + [(op.x1 - .07, op.zb + .07)] if not op.arch else
                                      [(op.x0 + .07, op.zb + .07)] + pane + [(op.x1 - .07, op.zb + .07)])]
    if not op.arch:
        pts = [V3(op.x0 + .07, GLY, op.zb + .07), V3(op.x1 - .07, GLY, op.zb + .07), V3(op.x1 - .07, GLY, op.zt - .07), V3(op.x0 + .07, GLY, op.zt - .07)]
    g.face(pts, 'glass', (0, -1, 0))
    top = op.zt - .07
    if mull: quadbar(g, mat, (op.x, .135, op.zb + .07), (op.x, .135, top), .05)
    if transom:
        zt = (op.zt - op.w / 2) if op.arch else op.zb + (op.zt - op.zb) * .68
        quadbar(g, mat, (op.x0 + .07, .135, zt), (op.x1 - .07, .135, zt), .05)

def shutter_leaf(g, mat, w, h, M, d=.04):
    n = max(3, round(h / .17)); lv = [h * k / n for k in range(1, n)]
    gpanel(g, mat, 0, w, 0, h, 0, d, lv, gd=.016, gw=.045, sides='lrtb', M=M, back=True)
    bx(g, mat, 0, w, -.012, 0, h * .48, h * .52, M=M)   # mid rail

def shutters(g, op, mat, state, rnd):
    zt = (op.zt - op.w / 2) if op.arch else op.zt
    h = zt - op.zb - .02; lw = op.w / 2 - .005
    for side in (0, 1):
        st = {'half': ('closed', 'open'), 'half2': ('open', 'closed')}.get(state, (state, state))[side]
        hx = op.x0 if side == 0 else op.x1
        if st == 'closed':
            x0 = op.x0 + .002 if side == 0 else op.x + .003
            shutter_leaf(g, mat, lw, h, TR(x0, .025, op.zb + .01))
        else:
            ang = rnd.choice((178, 172, 150, 125))
            ang = math.radians(ang) * (-1 if side == 0 else 1)
            # mirrored leaf so its louvred face looks at the street once swung open
            M = TR(hx, -.108, op.zb + .01, rz=ang) @ TR(s=(1 if side == 0 else -1, -1, 1))
            shutter_leaf(g, mat, lw, h, M)

def grille(g, op):
    zt = (op.zt - op.w / 2) if op.arch else op.zt
    n = max(3, int(op.w / .13)); y = .02
    for i in range(1, n):
        x = op.x0 + op.w * i / n; quadbar(g, 'metal_dark', (x, y, op.zb), (x, y, zt), .022)
    for z in (op.zb + .25, (op.zb + zt) / 2, zt - .25):
        quadbar(g, 'metal_dark', (op.x0, y, z), (op.x1, y, z), .03)

def door(g, op, trim, wood='wood', lamp=True, step=True, double=True):
    surround(g, op, trim, f=.2, sill=False)
    zt = (op.zt - op.w / 2) if op.arch else op.zt
    y0 = .1
    leaves = [(op.x0, op.x), (op.x, op.x1)] if double else [(op.x0, op.x1)]
    for a, b in leaves:
        bx(g, wood, a + .005, b - .005, y0, y0 + .06, op.zb, zt)
        pw = b - a
        for (pz0, pz1) in ((op.zb + .18, op.zb + .95), (op.zb + 1.1, zt - .18)):
            if pz1 - pz0 > .2:
                bx(g, wood, a + .1, b - .1, y0 - .03, y0 + .01, pz0, pz1, bev=.02, front_only=True)
        bx(g, 'metal_light', (a + b) / 2 + (pw * .35 if b == op.x1 or not double else -pw * .35) - .02, (a + b) / 2 + (pw * .35 if b == op.x1 or not double else -pw * .35) + .02,
           y0 - .06, y0 - .02, op.zb + 1.0, op.zb + 1.15)
    if op.arch:   # fanlight with a sunburst grille
        r = op.w / 2; zs = zt
        g.face([V3(x, GLY, z) for x, z in arc(op.x, zs, r - .02, 0, PI, 10)], 'glass', (0, -1, 0))
        bx(g, wood, op.x0, op.x1, y0, y0 + .06, zs - .02, zs + .05)
        for k in range(1, 6):
            a = PI * k / 6; cyl(g, 'metal_dark', (op.x, .14, zs), (op.x + (r - .05) * math.cos(a), .14, zs + (r - .05) * math.sin(a)), .015, seg=4, caps=False)
        lathe(g, 'metal_dark', [(0, 0), (.12, 0), (.12, .02), (0, .02)], 10, TR(op.x, .14, zs, rx=PI / 2))
    if step:
        bx(g, 'stone_dark', op.x0 - .25, op.x1 + .25, -.45, .1, 0, .16, bev=.025)
    if lamp:
        wall_lamp(g, op.x1 + .5, op.zb + 2.45 if not op.arch else op.zb + 2.15)

def wall_lamp(g, x, z):
    bx(g, 'metal_dark', x - .07, x + .07, -.03, 0, z - .12, z + .12, bev=.01)
    tube(g, 'metal_dark', [(x, -.02, z), (x, -.2, z + .06), (x, -.33, z + .02), (x, -.36, z - .05)], .018, seg=5)
    lathe(g, 'metal_dark', [(0, 0), (.12, 0), (.09, .05), (.02, .09)], 8, TR(x, -.36, z - .16))
    sphere(g, 'light_bulb', (x, -.36, z - .25), .085, seg=8, rings=5)

def ac_unit(g, x, z, y=0.):
    w, h, d = .82, .56, .28
    bx(g, 'white', x - w / 2, x + w / 2, y - d - .04, y - .04, z, z + h, bev=.025)
    cyl(g, 'metal_dark', (x + .14, y - d - .045, z + h / 2), (x + .14, y - d - .035, z + h / 2), .19, seg=10)
    for k in range(3):
        zz = z + .17 + k * .1; bx(g, 'white', x - .05, x + .33, y - d - .06, y - d - .04, zz, zz + .025)
    for xx in (x - .22,):
        bx(g, 'metal_light', xx - .14, xx + .14, y - d - .046, y - d - .04, z + .12, z + .44)
    for xx in (x - w / 2 + .1, x + w / 2 - .1):   # brackets
        bx(g, 'metal_dark', xx - .02, xx + .02, y - d - .02, y, z - .04, z)
        cyl(g, 'metal_dark', (xx, y, z - .3), (xx, y - d + .02, z - .02), .015, seg=4, caps=False)
    tube(g, 'white', [(x - w / 2, y - .17, z + .2), (x - w / 2 - .18, y - .17, z + .2), (x - w / 2 - .22, y - .08, z + .2),
                      (x - w / 2 - .22, y - .03, z + .2)], .03, seg=6)
    tube(g, 'metal_dark', [(x + w / 2 - .1, y - .15, z), (x + w / 2 - .1, y - .12, z - .25), (x + w / 2 - .02, y - .06, z - .5)], .01, seg=4)

def potted(g, x, y, z, r=.17, flowers='fabric_red', seed=1):
    lathe(g, 'terracotta', [(0, 0), (r * .7, 0), (r, r * 1.3), (r * 1.12, r * 1.4), (r * 1.1, r * 1.55), (0, r * 1.5)], 8, TR(x, y, z))
    blob(g, 'plant', (x, y, z + r * 2.3), r * 1.5, 1, (1, 1, .85), .2, seed)
    rnd = random.Random(seed)
    for k in range(3):
        a = rnd.uniform(-PI * .9, -PI * .1); e = rnd.uniform(.2, .9)
        blob(g, flowers, (x + math.cos(a) * r * 1.25 * math.cos(e), y + math.sin(a) * r * 1.25 * math.cos(e) - .05, z + r * 2.3 + r * 1.1 * math.sin(e)), r * .32, 0, jit=.1, seed=seed + k)

def balcony(g, x, w, zf, trim, plant_side=1, seed=0, depth=.85):
    x0, x1 = x - w / 2, x + w / 2
    bx(g, trim, x0, x1, -depth, .02, zf - .04, zf + .14, bev=.03)
    for xx in ([x0 + .25, x1 - .25] if w < 2.6 else [x0 + .25, x, x1 - .25]):
        pts = [(0, 0)] + [(.62 * math.cos(t), -.42 * math.sin(t)) for t in [PI / 2 * i / 5 for i in range(6)]][::-1]
        pts = [(0, 0), (0, -.45)] + [(.6 * math.sin(t), -.45 * math.cos(t)) for t in [PI / 2 * i / 5 for i in range(1, 6)]]
        prism(g, trim, pts, .14, TR(xx - .07, 0, zf - .04, rz=-PI / 2) @ TR(rz=0))
    rh = 1.0; zr = zf + .14
    path = [(x0 + .06, .0, 0), (x0 + .06, -depth + .06, 0), (x1 - .06, -depth + .06, 0), (x1 - .06, 0, 0)]
    for zz, rr in ((zr + rh, .03), (zr + .1, .018)):
        tube(g, 'metal_dark', [(p[0], p[1], zz) for p in path], rr, seg=6)
    segs = [(path[i], path[i + 1]) for i in range(3)]
    for a, b in segs:
        L = math.hypot(b[0] - a[0], b[1] - a[1]); n = max(2, int(L / .17))
        for i in range(n + 1):
            t = i / n; px, py = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            quadbar(g, 'metal_dark', (px, py, zr), (px, py, zr + rh), .018)
    tube(g, 'metal_dark', [(p[0], p[1], zr + rh - .16) for p in path], .012, seg=4, caps=False)
    potted(g, (x1 - .32) if plant_side > 0 else (x0 + .32), -depth + .32, zr, seed=seed)

def string_course(g, W, z, trim, h=.16, d=.08):
    bx(g, trim, -W / 2, W / 2, -d, .01, z - h / 2, z + h / 2, bev=.025, front_only=True)

def quoins(g, W, z0, z1, trim, hgt=.6):
    k = 0; z = z0
    while z < z1 - .05:
        zz = min(z + hgt, z1)
        for side in (-1, 1):
            w = .55 if (k + (side > 0)) % 2 == 0 else .32
            xa, xb = (-W / 2, -W / 2 + w) if side < 0 else (W / 2 - w, W / 2)
            bx(g, trim, xa, xb, -.04, .01, z + .012, zz - .012)
        z = zz; k += 1

def bougainvillea(g, x, ztop, spread, seed, dirx=1):
    """woody vine climbing the wall, then a cascading mass of leaves and magenta-red bracts"""
    rnd = random.Random(seed)
    pts = [(x, -.1, 0)] + [(x + dirx * .12 * math.sin(i * 1.3), -.12, ztop * i / 6) for i in range(1, 7)]
    tube(g, 'wood_dark', pts, .05, seg=5, radii=[.075, .06, .055, .05, .045, .04, .035])
    spots = [(-.05, ztop - 1.6, .32), (.0, ztop - .9, .4)] + [(spread * i / 5 - .15, ztop + .15 * math.sin(i * 1.7) - .1 * (i % 2), .42) for i in range(6)]
    spots = spots[:2] + spots[3:7] + [(spread * .8, ztop - .55, .34)]
    for i, (dx, cz, r) in enumerate(spots):
        cx = x + dirx * dx
        blob(g, 'plant_dark' if i % 3 else 'plant', (cx, -.22, cz), r, 1, (1.3, .55, .95), .25, seed + i)
        for k in range(2):
            a = rnd.uniform(-.4, PI + .4)
            blob(g, 'fabric_red', (cx + math.cos(a) * r * .75, -.22 - r * .42, cz + math.sin(a) * r * .5), rnd.uniform(.16, .23), 0, (1.25, .7, 1), .12, seed * 31 + i * 7 + k)

# ---------------------------------------------------------------- roof
def tank(g, kind, x, y, z, r=.55, h=1.05):
    mat = 'tank_black' if kind == 'black' else 'tank_white'
    nr = 4 if kind == 'black' else 3
    prof = [(0, 0), (r * .92, 0)]
    for i in range(nr + 1):
        zz = .06 + (h - .12) * i / nr; prof.append((r, zz))
        if i < nr: prof.append((r * 1.035, zz + (h - .12) / nr / 2))
    prof += [(r * .97, h), (r * .8, h + .1), (r * .38, h + .15), (r * .38, h + .22), (0, h + .24)]
    lathe(g, mat, prof, 12, TR(x, y, z))
    cyl(g, 'metal_light', (x + r * .7, y - r * .5, z + .12), (x + r * 1.2, y - r * .9, z + .12), .03, seg=5, caps=False)

def stand(g, x, y, z, w, d, h):
    for sx in (-1, 1):
        for sy in (-1, 1):
            bx(g, 'metal_dark', x + sx * w / 2 - .03, x + sx * w / 2 + .03, y + sy * d / 2 - .03, y + sy * d / 2 + .03, z, z + h)
    for sy in (-1, 1):
        bx(g, 'metal_dark', x - w / 2 - .03, x + w / 2 + .03, y + sy * d / 2 - .03, y + sy * d / 2 + .03, z + h - .06, z + h)
    for sx in (-1, 1):
        bx(g, 'metal_dark', x + sx * w / 2 - .03, x + sx * w / 2 + .03, y - d / 2, y + d / 2, z + h - .06, z + h)
    quadbar(g, 'metal_dark', (x - w / 2, y - d / 2, z + .05), (x + w / 2, y - d / 2, z + h - .06), .03)

def dish(g, x, y, z, s=1.):
    cyl(g, 'metal_light', (x, y, z), (x, y, z + .7 * s), .025, seg=6)
    M = TR(x, y - .08, z + .75 * s, rx=1.0, s=s)
    lathe(g, 'white', [(0, -.03), (.22, -.01), (.4, .06), (.42, .09), (.21, .025), (0, .005)], 14, M)
    tube(g, 'metal_light', [M @ V3(0, -.38, -.0), M @ V3(0, -.2, .2), M @ V3(0, 0, .34)], .012, seg=4)
    box(g, 'metal_dark', (0, 0, .36), (.06, .06, .1), M=M)

def solar_heater(g, x, y, z):
    for sx in (-.85, .85):
        prism(g, 'metal_light', [(0, 0), (1.0, 0), (1.0, .78), (0, .05)], .05, TR(x + sx, y - .5, z, rz=PI / 2) @ TR(-.0, 0, 0))
    M = TR(x, y - .5, z + .1, rx=math.radians(38))
    box(g, 'metal_light', (0, .5, .03), (1.9, 1.05, .06), M=M)
    box(g, 'glass', (0, .5, .065), (1.8, .95, .02), M=M)
    for k in range(1, 6):
        box(g, 'metal_light', (-.9 + 1.8 * k / 6, .5, .08), (.02, .95, .02), M=M)
    lathe(g, 'tank_white', [(0, 0), (.24, 0), (.27, .05), (.27, 1.85), (.24, 1.9), (0, 1.9)], 12, TR(x - .95, y + .35, z + .95, ry=PI / 2))

def rebar_column(g, x, y, z, h, rnd):
    bx(g, 'stone_dark', x - .16, x + .16, y - .16, y + .16, z, z + h)
    for sx, sy in ((-1, -1), (1, -1), (1, 1)):
        if True:
            L = rnd.uniform(.45, .8); bend = rnd.uniform(-.12, .12)
            px, py = x + sx * .09, y + sy * .09
            tube(g, 'metal_dark', [(px, py, z + h - .05), (px, py, z + h + L * .6), (px + bend, py + bend * .5, z + h + L)], .016, seg=4, caps=False)

def hut(g, x0, x1, y0, y1, zr, h, wall, trim, door_mat):
    bx(g, wall, x0, x1, y0, y1, zr, zr + h)
    bx(g, trim, x0 - .06, x1 + .06, y0 - .06, y1 + .06, zr + h, zr + h + .12, bev=.02)
    cx = x0 + .55
    bx(g, trim, cx - .5, cx + .5, y0 - .05, y0 + .01, zr, zr + 2.1)
    bx(g, door_mat, cx - .4, cx + .4, y0 - .07, y0 - .02, zr, zr + 2.0, bev=.01)
    if x1 - x0 > 2:
        wx = x1 - .7; bx(g, trim, wx - .35, wx + .35, y0 - .05, y0 + .01, zr + 1.0, zr + 1.7)
        bx(g, 'glass', wx - .26, wx + .26, y0 - .055, y0 - .02, zr + 1.08, zr + 1.62)

def roof(g, W, D, H, wall, trim, stone, spec, rnd):
    ph = spec.get('parapet', .8)
    bx(g, trim, -W / 2, W / 2, -.16, .02, H - .2, H, bev=.04, seg=1, front_only=True)
    bx(g, trim, -W / 2, W / 2, -.09, .02, H - .32, H - .2)
    style = spec.get('style', 'plain')
    if style == 'pierced':
        gpanel(g, wall, -W / 2, W / 2, H, H + .3, 0, .25, sides='lr', back=True)
        n = int(W / .5); pw = .14
        for i in range(n + 1):
            px = -W / 2 + .07 + (W - .14) * i / n
            bx(g, wall, px - pw / 2, px + pw / 2, .03, .22, H + .3, H + ph)
            if i < n:
                qx = px + (W - .14) / n / 2
                lathe(g, trim, [(0, 0), (.06, 0), (.06, .04), (.035, .1), (.05, .25), (.03, .38), (.05, .42), (.05, ph - .3), (0, ph - .3)], 6, TR(qx, .12, H + .3))
    else:
        gpanel(g, wall, -W / 2, W / 2, H, H + ph, 0, .25, courses_for(H, H + ph, stone), sides='lr', back=True)
    bx(g, trim, -W / 2 - .02, W / 2 + .02, -.07, .3, H + ph, H + ph + .1, bev=.025)
    if style == 'crenel':
        n = int(W / 1.25)
        for i in range(n):
            px = -W / 2 + .45 + (W - .9) * i / max(1, n - 1)
            bx(g, trim, px - .22, px + .22, -.04, .27, H + ph + .1, H + ph + .38, bev=.025, front_only=True)
            bx(g, trim, px - .1, px + .1, -.03, .26, H + ph + .38, H + ph + .52)
    for xa, xb in ((-W / 2, -W / 2 + .22), (W / 2 - .22, W / 2)):
        bx(g, wall, xa, xb, .25, D, H, H + ph); bx(g, trim, xa - .02, xb + .02, .3, D, H + ph, H + ph + .08)
    bx(g, wall, -W / 2 + .22, W / 2 - .22, D - .22, D, H, H + ph); bx(g, trim, -W / 2 + .2, W / 2 - .2, D - .24, D, H + ph, H + ph + .08)
    for it in spec.get('items', []):
        k = it[0]
        if k == 'tank':
            _, kind, x, y, sh = it
            if sh > 0: stand(g, x, y, H, 1.25, 1.25, sh)
            tank(g, kind, x, y, H + sh, r=.55 if kind == 'black' else .5, h=1.05 if kind == 'black' else .95)
        elif k == 'dish': dish(g, it[1], it[2], H, it[3] if len(it) > 3 else 1.)
        elif k == 'solar': solar_heater(g, it[1], it[2], H)
        elif k == 'hut': hut(g, it[1], it[2], it[3], it[4], H, it[5], wall, trim, it[6])
        elif k == 'rebar':
            for (x, y) in it[1]: rebar_column(g, x, y, H, it[2], rnd)
            if len(it) > 3:   # half-built block course between two columns
                xa, xb, y = it[3]
                for row in range(3):
                    n = int((xb - xa) / .42); off = .21 if row % 2 else 0
                    for i in range(n - (1 if row % 2 else 0)):
                        bx(g, 'stone_dark', xa + off + i * .42 + .01, xa + off + (i + 1) * .42 - .01, y - .1, y + .1, H + row * .21 + .005, H + (row + 1) * .21 - .005)

# ---------------------------------------------------------------- shopfront
def shopfront(g, sx0, sx1, zt, Gh, W, D, wall, trim, aw, rnd, sign):
    """lit interior box, half-open rolling shutter, scalloped awning, blank sign board"""
    ID = 2.4; yb = SK + ID
    g.face([V3(sx0, 0, .005), V3(sx1, 0, .005), V3(sx1, yb, .005), V3(sx0, yb, .005)], 'stone_dark', (0, 0, 1))
    bx(g, 'stone_dark', sx0 - .05, sx1 + .05, -.12, .05, 0, .06, bev=.015)    # threshold
    # shelves on the back wall and goods
    gcol = ['cardboard', 'fabric_red', 'fruit_yellow', 'fabric_blue', 'white', 'fruit_orange', 'shutter_teal', 'fruit_green']
    for k, zz in enumerate((.55, 1.15, 1.75)):
        bx(g, 'wood_dark', sx0 + .1, sx1 - .1, yb - .45, yb, zz - .04, zz)
        x = sx0 + .2
        while x < sx1 - .4:
            w = rnd.uniform(.26, .5); h = rnd.uniform(.2, .42)
            bx(g, rnd.choice(gcol), x, x + w, yb - .4, yb - .1, zz, zz + h); x += w + rnd.uniform(.03, .12)
    for side in (-1, 1):   # side shelves with jars
        xs = sx0 if side < 0 else sx1
        for zz in (.8, 1.45):
            bx(g, 'wood_dark', xs - side * .35, xs, SK + .5, yb - .5, zz - .04, zz)
            for j in range(2):
                yy = SK + .8 + j * (ID - 1.4) / 2
                bx(g, rnd.choice(gcol), xs - side * .3, xs - side * .06, yy - .12, yy + .12, zz, zz + rnd.uniform(.18, .32))
    bx(g, 'wood', sx0 + .5, sx0 + 1.6, SK + .8, SK + 1.4, 0, .95, bev=.02, front_only=True)    # counter
    bx(g, 'light_bulb', (sx0 + sx1) / 2 - 1, (sx0 + sx1) / 2 + 1, SK + .9, SK + 1.1, zt - .04, zt - .005)
    for xb in (sx0 + .8, sx1 - .8):
        cyl(g, 'metal_dark', (xb, SK + .5, zt), (xb, SK + .5, zt - .45), .008, seg=4, caps=False)
        sphere(g, 'light_bulb', (xb, SK + .5, zt - .52), .07, seg=6, rings=4)
    # rolling shutter, half way down
    sz = zt - 1.15
    gpanel(g, 'metal_light', sx0 + .03, sx1 - .03, sz, zt, .02, .03, [sz + k * .085 for k in range(1, 15)], gd=.012, gw=.03, sides='b')
    bx(g, 'metal_dark', sx0 + .03, sx1 - .03, .0, .06, sz - .06, sz + .02, bev=.01)
    for hx in (sx0 + .5, sx1 - .5):
        tube(g, 'metal_light', [(hx - .1, .0, sz - .06), (hx - .1, -.05, sz - .1), (hx + .1, -.05, sz - .1), (hx + .1, 0, sz - .06)], .012, seg=4)
    for xs in (sx0, sx1 - .05):
        bx(g, 'metal_dark', xs, xs + .05, -.01, .07, 0, zt)
    bx(g, 'metal_light', sx0 - .08, sx1 + .08, -.24, .0, zt, zt + .3, bev=.03)
    # awning: sloped striped canopy + scalloped valance
    za = zt + .34; drop = .38; out = 1.05
    ax0, ax1 = sx0 - .12, sx1 + .12; n = max(4, round((ax1 - ax0) / .52)); sw = (ax1 - ax0) / n
    def P(x, t): return V3(x, -out * t, za - drop * t - .05 * math.sin(PI * t))
    for i in range(n):
        a, b = ax0 + sw * i, ax0 + sw * (i + 1); m = aw[i % 2]
        for t0, t1 in ((0, .5), (.5, 1)):
            q = [P(a, t0), P(b, t0), P(b, t1), P(a, t1)]
            g.face(q, m, (0, -.4, 1)); g.face([p - V3(0, 0, .02) for p in q], m, (0, .4, -1))
        zf = za - drop - .0
        pts = [(a, zf - .15)] + [((a + b) / 2 + sw / 2 * math.cos(u), zf - .15 + sw * .55 * math.sin(u)) for u in [PI + PI * k / 5 for k in range(1, 5)]] + [(b, zf - .15), (b, zf), (a, zf)]
        prism(g, m, pts, .025, TR(0, -out - .012, 0))
    for side in (ax0, ax1):
        pts = [(0, za), (out, za - drop - .02), (out, za - drop - .17)]
        prism(g, aw[0], [(y, z) for y, z in pts], .02, TR(side - .01, 0, 0, rz=-PI / 2))
        tube(g, 'metal_dark', [(side, 0, za - .75), (side, -out * .55, za - .55), (side, -out + .02, za - drop - .04)], .02, seg=5)
    # sign board (front face is the separate object 'sign_face')
    sb0, sb1, sz0, sz1 = sign
    for q, w in (([V3(sb0, -.1, sz1), V3(sb1, -.1, sz1), V3(sb1, 0, sz1), V3(sb0, 0, sz1)], (0, 0, 1)),
                 ([V3(sb0, -.1, sz0), V3(sb1, -.1, sz0), V3(sb1, 0, sz0), V3(sb0, 0, sz0)], (0, 0, -1)),
                 ([V3(sb0, -.1, sz0), V3(sb0, -.1, sz1), V3(sb0, 0, sz1), V3(sb0, 0, sz0)], (-1, 0, 0)),
                 ([V3(sb1, -.1, sz0), V3(sb1, -.1, sz1), V3(sb1, 0, sz1), V3(sb1, 0, sz0)], (1, 0, 0))):
        g.face(q, 'sign_board', w)
    inner = [(sb0, sz0), (sb0, sz1), (sb1, sz1), (sb1, sz0), (sb0, sz0)]
    f = .06; outer = [(sb0 - f, sz0 - f), (sb0 - f, sz1 + f), (sb1 + f, sz1 + f), (sb1 + f, sz0 - f), (sb0 - f, sz0 - f)]
    band(g, 'wood_dark', inner, outer, -.13, -.0, ends=False)
    for xx in (sb0 + .3, sb1 - .3):   # little gooseneck lamps over the sign
        tube(g, 'metal_dark', [(xx, 0, sz1 + .25), (xx, -.25, sz1 + .3), (xx, -.4, sz1 + .2)], .015, seg=4)
        lathe(g, 'metal_dark', [(0, .1), (.07, .1), (.1, 0), (0, 0)][::-1], 8, TR(xx, -.42, sz1 + .1))
        lathe(g, 'light_bulb', [(0, 0), (.07, 0), (.07, .01), (0, .01)], 8, TR(xx, -.42, sz1 + .095))

def sign_quad(sb0, sb1, sz0, sz1):
    s = Geo(); s.face([V3(sb0, -.1, sz0), V3(sb1, -.1, sz0), V3(sb1, -.1, sz1), V3(sb0, -.1, sz1)], 'sign_board', (0, -1, 0)); return s

# ---------------------------------------------------------------- house
def house(spec):
    rnd = random.Random(spec['seed'])
    g = Geo(); W, D = spec['W'], spec.get('D', 6.)
    wall, trim, stone = spec['wall'], spec['trim'], spec.get('stone', False)
    hs = spec['floors']; zf = [0.]
    for h in hs: zf.append(zf[-1] + h)
    H = zf[-1]; shop = spec.get('shop')
    # body behind the facade skin
    if shop:
        sx0, sx1, szt = shop['x0'], shop['x1'], shop['zt']
        ID = 2.4
        bx(g, lambda f: 'plaster_cream' if f.normal.x > .9 else wall, -W / 2, sx0, SK, D, 0, szt)
        bx(g, lambda f: 'plaster_cream' if f.normal.x < -.9 else wall, sx1, W / 2, SK, D, 0, szt)
        bx(g, lambda f: 'plaster_cream' if f.normal.y < -.9 else wall, sx0, sx1, SK + ID, D, 0, szt)
        bx(g, lambda f: 'plaster_cream' if f.normal.z < -.9 else wall, -W / 2, W / 2, SK, D, szt, H)
    else:
        bx(g, wall, -W / 2, W / 2, SK, D, 0, H)
    sign_geo = None
    for fi in range(len(hs)):
        z0, z1 = zf[fi], zf[fi + 1]; ops = []
        for o in spec['ops'][fi]:
            op = Op(*o[:6], **(o[6] if len(o) > 6 else {})); op.zb = z0 + op.zb_rel; op.zt = op.zb + op.h; ops.append(op)
        if fi == 0 and shop:
            ops.append(Op('shop', (sx0 + sx1) / 2, sx1 - sx0, 0, szt)); ops[-1].zb = 0; ops[-1].zt = szt
        wall_floor(g, W, z0, z1, ops, wall, stone)
        for op in ops:
            kw = op.kw
            if op.kind == 'win':
                surround(g, op, trim, f=kw.get('f', .15), lintel=not op.arch)
                joinery(g, op, kw.get('frame', 'white'))
                if kw.get('sh'): shutters(g, op, kw['shm'], kw['sh'], rnd)
                if kw.get('grille'): grille(g, op)
                if kw.get('box'):   # flower box on the sill
                    bx(g, 'terracotta', op.x0 - .02, op.x1 + .02, -.32, -.1, op.zb - .02, op.zb + .18, bev=.02)
                    for k in range(4):
                        blob(g, 'plant' if k % 2 else 'plant_dark', (op.x0 + .1 + (op.w - .2) * k / 3, -.22, op.zb + .26), .16, 1, (1.2, .9, .9), .2, spec['seed'] + k)
                        blob(g, 'fabric_red' if k % 2 else 'fabric_yellow', (op.x0 + .2 + (op.w - .3) * k / 3, -.33, op.zb + .3), .07, 0, seed=k)
            elif op.kind == 'door':
                door(g, op, trim, kw.get('wood', 'wood'), lamp=kw.get('lamp', True), double=op.w > 1.15)
            elif op.kind == 'bdoor':
                surround(g, op, trim, f=.15, sill=False, lintel=not op.arch)
                joinery(g, op, kw.get('frame', 'white'), transom=True)
                zt = (op.zt - op.w / 2) if op.arch else op.zt
                for a, b in ((op.x0 + .07, op.x - .03), (op.x + .03, op.x1 - .07)):
                    bx(g, kw.get('frame', 'white'), a, b, .11, .15, op.zb + .07, op.zb + .9)
                if kw.get('sh'): shutters(g, op, kw['shm'], kw['sh'], rnd)
                balcony(g, op.x, kw.get('bw', 2.2), z0, trim, kw.get('plant', 1), spec['seed'] + fi)
        if fi > 0:
            string_course(g, W, z0, trim)
    if spec.get('quoins'): quoins(g, W, 0, H - .32, trim)
    if shop:
        sg = shop['sign']
        shopfront(g, sx0, sx1, szt, zf[1], W, D, wall, trim, shop['aw'], rnd, sg)
        sign_geo = sign_quad(*sg)
    for a in spec.get('ac', []):
        ac_unit(g, a[0], a[1])
    if spec.get('vine'): bougainvillea(g, *spec['vine'])
    dp = spec.get('pipe')
    if dp is not None:   # rain downpipe from the roof edge, with brackets
        tube(g, 'metal_light', [(dp, -.24, H - .05), (dp, -.24, H - .45), (dp, -.1, H - .6), (dp, -.1, .25), (dp, -.2, .05)], .045, seg=6)
        lathe(g, 'metal_light', [(.0, 0), (.12, 0), (.07, -.12), (0, -.12)][::-1], 6, TR(dp, -.24, H + .02))
        for zz in [H * k / 4 for k in range(1, 4)]:
            bx(g, 'metal_dark', dp - .06, dp + .06, -.16, 0, zz - .02, zz + .02)
    cr = spec.get('cable')
    if cr:   # electricity cable stapled along the facade to a junction box
        x0, x1, zc = cr
        tube(g, 'rubber', [(x0, -.03, zc), (x1, -.03, zc), (x1, -.03, zc - .6)], .012, seg=4)
        bx(g, 'white', x1 - .12, x1 + .12, -.1, 0, zc - .9, zc - .6, bev=.015, front_only=True)
        tube(g, 'rubber', [(x1, -.05, zc - .9), (x1 + .02, -.05, zc - 1.6), (x1 + .1, -.05, zc - 1.9)], .012, seg=4)
    for pd in spec.get('pots', []):
        potted(g, pd[0], -.55, 0, .22, pd[1], seed=spec['seed'] + 7)
    if spec.get('plinth', True):
        bx(g, 'stone_dark', -W / 2, W / 2, -.05, .02, 0, .35, bev=.02, front_only=True) if not shop else None
    roof(g, W, D, H, wall, trim, stone, spec['roof'], rnd)
    return g, sign_geo

HOUSES = {
    'house_a': dict(seed=11, pipe=3.25, cable=(-3.4, 2.9, 3.25), pots=[(-2.1, 'fabric_red')],  W=7., wall='stone', trim='stone_dark', stone=True, floors=[3.4, 3.0, 3.0],
        ops=[[('door', -1.2, 1.3, 0, 2.75, True, dict(wood='wood')), ('win', 1.8, .9, 1.0, 1.35, False, dict(grille=True, frame='wood'))],
             [('win', -2.15, .9, .9, 1.85, True, dict(sh='open', shm='shutter_green', frame='wood')),
              ('bdoor', .55, 1.1, .05, 2.45, True, dict(sh='open', shm='shutter_green', frame='wood', bw=2.3)),
              ('win', 2.55, .8, .9, 1.7, True, dict(sh='closed', shm='shutter_green', frame='wood'))],
             [('win', -2.15, .9, .9, 1.75, True, dict(sh='half', shm='shutter_green', frame='wood')),
              ('win', .2, .9, .9, 1.75, True, dict(sh='closed', shm='shutter_green', frame='wood')),
              ('win', 2.45, .9, .9, 1.75, True, dict(sh='open', shm='shutter_green', frame='wood'))]],
        ac=[(2.45, 6.4 + .12)], vine=(-2.95, 3.3, 2.2, 5, 1),
        roof=dict(parapet=.85, style='plain', items=[('tank', 'black', -1.9, 2.4, .7), ('tank', 'white', -.4, 2.6, .7), ('dish', 1.8, 1.8, 1.0), ('tank', 'black', 2.4, 4.4, 0)])),
    'house_b': dict(seed=23, pipe=-4.25, cable=(-4.4, -1.9, 3.1), pots=[(-1.85, 'fabric_yellow')],  W=9., wall='plaster_peach', trim='stone', quoins=True, floors=[3.2, 3.0, 3.0, 3.0],
        ops=[[('door', -2.9, 1.3, 0, 2.4, False, dict(wood='wood_dark')), ('win', .3, 1.1, 1.0, 1.3, False, dict(grille=True)), ('win', 2.9, 1.1, 1.0, 1.3, False, dict(grille=True))],
             [('win', -3.0, 1.0, .9, 1.5, False, dict(sh='open', shm='shutter_blue')), ('bdoor', 0, 1.2, .05, 2.3, False, dict(sh='open', shm='shutter_blue', bw=2.6)),
              ('win', 3.0, 1.0, .9, 1.5, False, dict(sh='closed', shm='shutter_blue'))],
             [('win', -3.0, 1.0, .9, 1.5, False, dict(sh='closed', shm='shutter_blue')), ('win', 0, 1.0, .9, 1.5, False, dict(sh='open', shm='shutter_blue', box=True)),
              ('win', 3.0, 1.0, .9, 1.5, False, dict(sh='half', shm='shutter_blue'))],
             [('bdoor', -1.6, 1.1, .05, 2.3, False, dict(sh='open', shm='shutter_blue', bw=2.2, plant=-1)), ('win', 2.2, 1.0, .9, 1.5, False, dict(sh='open', shm='shutter_blue'))]],
        ac=[(2.2, 9.2 + .12), (-3.0, 6.2 + .12)],
        roof=dict(parapet=.6, style='plain', items=[('rebar', [(-4.3, .4), (-1.5, .4), (1.5, .4), (4.3, .4), (-4.3, 5.6), (4.3, 5.6)], 1.15, (-4.15, -1.65, .4)),
                                                   ('tank', 'white', 2.8, 3.3, .6), ('tank', 'black', 1.2, 3.6, .6), ('tank', 'white', -2.6, 3.4, 0)])),
    'house_c': dict(seed=37, pipe=2.75,  W=6., wall='stone', trim='stone_dark', stone=True, floors=[3.75, 3.1],
        shop=dict(x0=-2.1, x1=2.1, zt=2.6, aw=('awning_red', 'fabric_white'), sign=(-1.9, 1.9, 3.0, 3.55)),
        ops=[[], [('win', -2.05, .7, 1.0, 1.55, True, dict(sh='closed', shm='shutter_teal', frame='wood')), ('bay', 0, 2.2, .7, 2.0, False),
                  ('win', 2.05, .7, 1.0, 1.55, True, dict(sh='open', shm='shutter_teal', frame='wood'))]],
        roof=dict(parapet=.7, style='pierced', items=[('hut', -1.2, 1.6, 3.2, 5.6, 2.4, 'shutter_teal'), ('tank', 'black', -2.0, 2.0, 0), ('dish', 2.1, 1.6, .9)])),
    'house_d': dict(seed=41, pipe=-3.75, cable=(-4.0, 3.6, 6.6),  W=8., wall='plaster_mint', trim='stone', quoins=True, floors=[3.75, 3.0, 3.0],
        shop=dict(x0=-3.2, x1=1.4, zt=2.6, aw=('awning_teal', 'fabric_white'), sign=(-3.0, 1.2, 3.0, 3.55)),
        ops=[[('door', 2.75, 1.0, 0, 2.4, False, dict(wood='shutter_teal', lamp=False))],
             [('win', -2.7, 1.0, .9, 1.45, False, dict(sh='open', shm='shutter_teal')), ('bdoor', 0, 1.15, .05, 2.3, False, dict(sh='open', shm='shutter_teal', bw=2.2)),
              ('win', 2.7, 1.0, .9, 1.45, False, dict(sh='closed', shm='shutter_teal'))],
             [('win', -2.7, 1.0, .9, 1.45, False, dict(sh='half', shm='shutter_teal')), ('win', 0, 1.0, .9, 1.45, False, dict(sh='closed', shm='shutter_teal')),
              ('win', 2.7, 1.0, .9, 1.45, False, dict(sh='open', shm='shutter_teal', box=True))]],
        ac=[(0, 6.75 + .12), (2.7, 6.75 + .12)],
        roof=dict(parapet=.8, style='plain', items=[('tank', 'black', -2.6, 2.2, .7), ('tank', 'black', -1.1, 2.2, .7), ('tank', 'white', 2.4, 3.0, 0), ('dish', .9, 1.5, .9)])),
    'house_e': dict(seed=53, pipe=4.75, cable=(-5.0, 2.4, 6.8), pots=[(2.45, 'fabric_red')],  W=10., wall='stone', trim='stone_dark', stone=True, floors=[3.75, 3.2, 3.0],
        shop=dict(x0=-4.0, x1=1.8, zt=2.6, aw=('awning_yellow', 'fabric_white'), sign=(-3.8, 1.6, 3.0, 3.6)),
        ops=[[('door', 3.4, 1.3, 0, 2.75, True, dict(wood='wood_dark'))],
             [('win', -3.3, .9, 1.0, 1.75, True, dict(sh='open', shm='shutter_green', frame='wood')),
              ('bdoor', 0, 1.1, .05, 2.5, True, dict(sh='open', shm='shutter_green', frame='wood', bw=3.2)),
              ('win', 3.3, .9, 1.0, 1.75, True, dict(sh='half2', shm='shutter_green', frame='wood'))],
             [('win', -3.3, .9, .9, 1.7, True, dict(sh='half', shm='shutter_green', frame='wood')), ('win', 0, .9, .9, 1.7, True, dict(sh='closed', shm='shutter_green', frame='wood')),
              ('win', 3.3, .9, .9, 1.7, True, dict(sh='open', shm='shutter_green', frame='wood', box=True))]],
        ac=[(-3.3, 6.95 + .12)],
        roof=dict(parapet=.55, style='crenel', items=[('solar', -2.3, 2.6), ('tank', 'white', 1.4, 3.4, 0), ('tank', 'black', 2.9, 2.4, .7)])),
    'house_f': dict(seed=67, cable=(-3.5, -.6, 6.6),  W=7., wall='plaster_sky', trim='stone', quoins=True, floors=[3.75, 3.0, 3.0, 3.0],
        shop=dict(x0=-2.9, x1=1.1, zt=2.6, aw=('awning_teal', 'awning_yellow'), sign=(-2.7, .9, 3.0, 3.55)),
        ops=[[('door', 2.35, .95, 0, 2.4, False, dict(wood='wood', lamp=False))],
             [('win', -2.0, 1.0, .9, 1.45, False, dict(sh='open', shm='shutter_green')), ('win', 1.8, 1.0, .9, 1.45, False, dict(sh='closed', shm='shutter_green', box=True))],
             [('bdoor', -1.2, 1.15, .05, 2.3, False, dict(sh='open', shm='shutter_green', bw=2.6)), ('win', 2.2, 1.0, .9, 1.45, False, dict(sh='half', shm='shutter_green'))],
             [('win', -2.0, 1.0, .9, 1.45, False, dict(sh='open', shm='shutter_green')), ('win', 1.8, 1.0, .9, 1.45, False, dict(sh='open', shm='shutter_green'))]],
        ac=[(1.8, 3.75 + .12)], vine=(3.25, 4.2, 2.6, 9, -1),
        roof=dict(parapet=.75, style='plain', items=[('hut', -3.0, -.2, 2.6, 5.4, 2.5, 'shutter_green'), ('tank', 'black', 1.2, 2.2, .6), ('tank', 'white', 2.6, 2.4, .6), ('dish', -1.6, 1.2, .8)])),
}

def bay_window(g, op, trim):
    """projecting wooden lattice bay (a classic old-town oriel)"""
    x0, x1, zb, zt = op.x0, op.x1, op.zb, op.zt; d = .55
    gpanel(g, 'stone', x0, x1, zb, zt, 0, SK, sides='lr')   # back wall inside opening (closed)
    bx(g, 'wood_dark', x0 - .1, x1 + .1, -d - .1, .02, zb - .12, zb, bev=.02)
    bx(g, 'wood_dark', x0 - .15, x1 + .15, -d - .16, .02, zt, zt + .14, bev=.03)
    prism(g, 'wood_dark', [(x0 - .15, zt + .14), (x1 + .15, zt + .14), (x1 - .2, zt + .42), (x0 + .2, zt + .42)], d + .14, TR(0, -d - .16, 0))
    for side in (-1, 1):
        for xx in ((x0 + .4) if side < 0 else (x1 - .4),):
            pts = [(0, 0), (0, -.5)] + [(.55 * math.sin(t), -.5 * math.cos(t)) for t in [PI / 2 * i / 4 for i in range(1, 5)]]
            prism(g, 'wood_dark', pts, .12, TR(xx - .06, 0, zb - .12, rz=-PI / 2))
    # lattice panels: front and sides, with a lower solid apron
    for (a, b, y0, y1, ori) in ((x0, x1, -d, -d, 'f'), (x0, x0, -d, 0, 's'), (x1, x1, -d, 0, 's')):
        pass
    bx(g, 'wood', x0, x1, -d, -d + .04, zb, zb + .55, bev=.01)
    for sx in (x0, x1 - .04):
        bx(g, 'wood', sx, sx + .04, -d, 0, zb, zb + .55)
    g.face([V3(x0 + .04, -d + .06, zb + .55), V3(x1 - .04, -d + .06, zb + .55), V3(x1 - .04, -d + .06, zt), V3(x0 + .04, -d + .06, zt)], 'glass', (0, -1, 0))
    n = 9
    for i in range(n + 1):
        x = x0 + (x1 - x0) * i / n; quadbar(g, 'wood', (x, -d - .01, zb + .55), (x, -d - .01, zt), .04)
    for k in range(6):
        z = zb + .55 + (zt - zb - .55) * k / 5; quadbar(g, 'wood', (x0, -d - .01, z), (x1, -d - .01, z), .04)
    for sx in (x0 + .02, x1 - .02):
        for k in range(6):
            z = zb + .55 + (zt - zb - .55) * k / 5; quadbar(g, 'wood', (sx, -d, z), (sx, 0, z), .04)
        for yy in (-d * .66, -d * .33):
            quadbar(g, 'wood', (sx, yy, zb + .55), (sx, yy, zt), .04)

def build_house(name):
    spec = HOUSES[name]
    # bay windows are handled as a plain opening in the wall plus a projecting box
    bays = []
    for fi, ops in enumerate(spec['ops']):
        for i, o in enumerate(ops):
            if o[0] == 'bay': bays.append((fi, o))
    g, sg = house(spec)
    zf = [0.]
    for h in spec['floors']: zf.append(zf[-1] + h)
    for fi, o in bays:
        op = Op('bay', o[1], o[2], o[3], o[4]); op.zb = zf[fi] + op.zb_rel; op.zt = op.zb + op.h
        bay_window(g, op, spec['trim'])
    parts = {name + '_geo': g}
    if sg: parts['sign_face'] = sg
    return parts

# ---------------------------------------------------------------- props
def build_lamp_post():
    g = Geo()
    prof = [(0, 0), (.22, 0), (.22, .1), (.17, .14), (.17, .42), (.13, .5), (.1, .52), (.085, .58), (.075, .62), (.068, 1.55),
            (.09, 1.6), (.09, 1.68), (.068, 1.72), (.058, 3.5), (.08, 3.55), (.08, 3.62), (.05, 3.66), (0, 3.66)]
    lathe(g, 'metal_dark', prof, 12)
    for k in range(4):   # fluting fins on the base
        a = PI / 4 + k * PI / 2
        prism(g, 'metal_dark', [(0, 0), (.16, 0), (.05, .5), (0, .55)], .03, TR(0, 0, .02, rz=a) @ TR(0, -.015, 0))
    for side in (-1, 1):   # S-scrolls under the lantern
        pts = []
        for k in range(9):
            t = k / 8; pts.append((side * (.06 + .3 * math.sin(t * PI / 2)), 0, 2.95 + .62 * t))
        c = V3(side * .3, 0, 3.47)
        pts += [tuple(c + V3(side * .1 * math.cos(a), 0, .1 * math.sin(a))) for a in [PI * .5 - PI * 1.5 * k / 6 * (1 if side > 0 else -1) + (0 if side > 0 else PI) for k in range(1, 7)]]
        tube(g, 'metal_dark', pts, .022, seg=5)
        sphere(g, 'metal_dark', (side * .06, 0, 2.93), .035, seg=6, rings=4)
    lathe(g, 'metal_dark', [(0, 0), (.06, 0), (.15, .1), (.17, .16), (.12, .16), (0, .14)], 12, TR(0, 0, 3.62))
    sphere(g, 'light_bulb', (0, 0, 4.0), .21, seg=14, rings=9, scale=(1, 1, 1.08))
    lathe(g, 'metal_dark', [(.2, 0), (.24, .02), (.16, .12), (.05, .22), (.04, .3), (.06, .34), (0, .38)], 12, TR(0, 0, 4.2))
    for k in range(4):
        a = k * PI / 2 + PI / 4
        tube(g, 'metal_dark', [(math.cos(a) * .16, math.sin(a) * .16, 3.76), (math.cos(a) * .23, math.sin(a) * .23, 4.0), (math.cos(a) * .2, math.sin(a) * .2, 4.22)], .012, seg=4)
    return {'lamp_post_geo': g}

def build_power_pole():
    g = Geo()
    lathe(g, 'wood_dark', [(0, 0), (.15, 0), (.14, 2.0), (.12, 5.0), (.095, 8.0), (0, 8.0)], 10)
    lathe(g, 'metal_light', [(0, 8.0), (.11, 8.0), (.11, 8.06), (0, 8.1)], 10)
    bx(g, 'wood', -.95, .95, -.06, .06, 7.35, 7.48, bev=.015)
    for x in (-.8, -.25, .8):
        cyl(g, 'metal_light', (x, 0, 7.48), (x, 0, 7.6), .015, seg=5)
        lathe(g, 'white', [(0, 0), (.04, 0), (.08, .04), (.05, .06), (.08, .1), (.05, .12), (.07, .16), (.03, .2), (0, .2)], 8, TR(x, 0, 7.6))
    for s in (-1, 1):
        quadbar(g, 'metal_dark', (s * .55, 0, 7.36), (0, 0, 6.85), .035)
    lathe(g, 'metal_light', [(0, 0), (.24, 0), (.26, .05), (.26, .8), (.22, .86), (.1, .88), (0, .88)], 12, TR(0, -.42, 5.4))
    for x in (-.1, .1):
        lathe(g, 'white', [(0, 0), (.03, 0), (.05, .04), (.03, .06), (.05, .1), (0, .14)], 6, TR(x, -.42, 6.28))
    bx(g, 'metal_dark', -.05, .05, -.22, -.1, 5.5, 6.2)
    for z in (5.6, 6.1):
        bx(g, 'metal_dark', -.08, .08, -.2, .02, z - .03, z + .03)
    for k in range(10):
        z = 2.6 + k * .4; a = (k % 2) * PI
        cyl(g, 'metal_light', (0, 0, z), (math.cos(a) * .3, math.sin(a) * .3 * 0 + 0, z), .016, seg=4)
    tube(g, 'rubber', [(.8, 0, 7.75), (.6, -.05, 7.4), (.2, -.2, 6.9), (0, -.38, 6.32)], .015, seg=4)
    bx(g, 'sign_board', -.16, .16, -.16, -.14, 2.2, 2.6)
    return {'power_pole_geo': g}

def rrect(hw, z0, z1, r, n=3):
    """closed rounded rectangle in (x,z), CCW seen from -Y"""
    r = min(r, hw * .95, (z1 - z0) / 2 * .95); pts = []
    for cx, cz, a0 in ((hw - r, z0 + r, -PI / 2), (hw - r, z1 - r, 0), (-hw + r, z1 - r, PI / 2), (-hw + r, z0 + r, PI)):
        for i in range(n + 1):
            a = a0 + PI / 2 * i / n; pts.append((cx + r * math.cos(a), cz + r * math.sin(a)))
    return pts

def loft(g, mat, secs, matf=None, caps=True):
    """secs: list of (y, [(x,z)...]) with equal point counts; builds a closed skin along Y"""
    n = len(secs[0][1]); V = []; F = []; FM = []
    for y, pts in secs:
        V.extend(V3(x, y, z) for x, z in pts)
    for k in range(len(secs) - 1):
        for i in range(n):
            j = (i + 1) % n; a, b = k * n, (k + 1) * n
            F.append([a + i, b + i, b + j, a + j]); FM.append(matf(k, i) if matf else mat)
    if caps:
        F.append(list(range(n))[::-1] if False else list(range(n))); FM.append(matf(-1, 0) if matf else mat)
        F.append([(len(secs) - 1) * n + i for i in range(n)][::-1]); FM.append(matf(len(secs) - 1, 0) if matf else mat)
    # orient every face outward from the loft axis
    cy = sum(s[0] for s in secs) / len(secs)
    cz = sum(p[1] for s in secs for p in s[1]) / (n * len(secs))
    for idx, f in enumerate(F):
        pts = [V[i] for i in f]; c = sum(pts, Vector()) / len(pts)
        out = c - V3(0, c.y if idx < len(F) - (2 if caps else 0) else cy, cz)
        if newell(pts).dot(out) < 0: F[idx] = f[::-1]
    g.mesh(V, F, FM)

def wheel(g, x, y, r, w, side, hub='chrome'):
    prof = [(r * .6, -w / 2), (r * .9, -w / 2), (r, -w / 2 + .05), (r, w / 2 - .05), (r * .9, w / 2), (r * .6, w / 2)]
    M = TR(x, y, r, ry=PI / 2 * side)
    lathe(g, 'rubber', prof, 12, M, caps=False)
    lathe(g, hub, [(r * .6, 0), (r * .5, .03), (r * .2, .06), (0, .07)], 8, M @ TR(0, 0, w / 2), caps=False)
    lathe(g, 'rubber', [(0, 0), (r * .6, 0)], 8, M @ TR(0, 0, -w / 2), caps=False)

def car_body(g, body_secs, cab_secs, bodymat, roofmat, glass_zone):
    loft(g, bodymat, body_secs)
    # cabin: built in bmesh so glass panes can be inset with a frame
    n = len(cab_secs[0][1]); verts = []; faces = []
    bm = bmesh.new(); rings = []
    for y, pts in cab_secs:
        rings.append([bm.verts.new(V3(x, y, z)) for x, z in pts])
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n
            try: bm.faces.new([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]])
            except ValueError: pass
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
    bm.normal_update()
    c = sum((v.co for v in bm.verts), Vector()) / len(bm.verts)
    for f in bm.faces:
        if f.normal.dot(f.calc_center_median() - c) < 0: f.normal_flip()
    bm.normal_update()
    gl = [f for f in bm.faces if glass_zone(f)]
    res = bmesh.ops.inset_individual(bm, faces=gl, thickness=.045, depth=-.012)
    glass = set(gl)
    def mf(f):
        if f in glass: return 'glass'
        return roofmat if f.normal.z > .85 else bodymat
    g.add_bm(bm, mf); bm.free()

def build_car_small():
    g = Geo(); L = 1.8
    def S(y, hw, zb, zt, r=.17): return (y, rrect(hw, zb, zt, r, 3))
    body = [S(-1.82, .66, .36, .66, .12), S(-1.78, .78, .3, .76, .16), S(-1.6, .84, .27, .82), S(-1.0, .86, .27, .86), S(.6, .86, .27, .88),
            S(1.5, .85, .27, .9), S(1.72, .8, .29, .88), S(1.8, .7, .34, .82, .14)]
    loft(g, 'carpaint_red', body)
    def C(y, hb, ht, zb, zt): return (y, [(hb, zb), (ht, zt - .08), (ht - .08, zt), (-ht + .08, zt), (-ht, zt - .08), (-hb, zb)])
    cab = [C(-.75, .8, .74, .84, .98), C(-.2, .8, .7, .84, 1.42), C(.35, .8, .7, .84, 1.46), C(.45, .8, .7, .84, 1.46), C(1.35, .8, .7, .84, 1.45), C(1.62, .8, .72, .84, 1.0)]
    def zone(f):
        cc = f.calc_center_median(); nz = f.normal
        if nz.z > .9 or cc.z < .95: return False
        if abs(nz.x) > .8: return not (.33 < cc.y < .47)
        return abs(nz.y) > .3
    n = 6; bm = bmesh.new(); rings = []
    for y, pts in cab: rings.append([bm.verts.new(V3(x, y, z)) for x, z in pts])
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n; bm.faces.new([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]])
    bm.faces.new(rings[0]); bm.faces.new(rings[-1][::-1]); bm.normal_update()
    c = V3(0, .45, 1.1)
    for f in bm.faces:
        if f.normal.dot(f.calc_center_median() - c) < 0: f.normal_flip()
    bm.normal_update()
    gl = [f for f in bm.faces if zone(f)]
    bmesh.ops.inset_individual(bm, faces=gl, thickness=.05, depth=-.015)
    glass = set(gl)
    g.add_bm(bm, lambda f: 'glass' if f in glass else ('carpaint_cream' if f.normal.z > .8 else 'carpaint_red'))
    bm.free()
    for x in (-.8, .8):
        for y in (-1.15, 1.15):
            wheel(g, x, y, .31, .22, 1 if x > 0 else -1)
            tube(g, 'rubber', [(x * 1.085, y + .4 * math.cos(a), .3 + .4 * math.sin(a)) for a in [PI * k / 6 for k in range(7)]], .035, seg=4)
    for y, s in ((-1.86, -1), (1.86, 1)):
        bx(g, 'chrome', -.82, .82, y - .07, y + .07, .3, .44, bev=.04)
    for x in (-.55, .55):
        lathe(g, 'chrome', [(.12, 0), (.15, 0), (.15, .04), (.12, .05)], 10, TR(x, -1.77, .64, rx=PI / 2), caps=False)
        sphere(g, 'white', (x, -1.82, .64), .12, seg=10, rings=4, scale=(1, .35, 1))
        bx(g, 'fruit_red', x - .1 + (.03 if x > 0 else -.03), x + .1 + (.03 if x > 0 else -.03), 1.79, 1.83, .58, .72, bev=.015)
    bx(g, 'metal_dark', -.3, .3, -1.84, -1.78, .5, .7, bev=.02)
    for k in range(3):
        bx(g, 'chrome', -.28, .28, -1.86, -1.83, .53 + k * .06, .55 + k * .06)
    bx(g, 'white', -.3, .3, 1.84, 1.88, .46, .6, bev=.01)
    for s in (-1, 1):
        bx(g, 'carpaint_red', s * .82, s * .96, -.62, -.5, .95, 1.05, bev=.02)
        bx(g, 'chrome', s * .855, s * .875, .1, .3, .72, .75)
        bx(g, 'chrome', s * .855, s * .875, .95, 1.15, .72, .75)
    for x in (-.45, .45):   # roof rack rails
        cyl(g, 'metal_dark', (x, -.05, 1.5), (x, 1.15, 1.5), .02, seg=5)
    for y in (.1, .95):
        cyl(g, 'metal_dark', (-.5, y, 1.5), (.5, y, 1.5), .02, seg=5)
    return {'car_small_geo': g}

def crate(g, x, y, z, w=.55, d=.4, h=.3, rz=0., fill=None, seed=0):
    M = TR(x, y, z, rz=rz)
    for (a, b) in ((0, .4), (.55, .95)):
        for side in (-1, 1):
            bx(g, 'wood', -w / 2 + .02, w / 2 - .02, side * d / 2 - .012, side * d / 2 + .012, h * a + .005, h * b - .005, M=M)
            bx(g, 'wood', side * w / 2 - .012, side * w / 2 + .012, -d / 2 + .02, d / 2 - .02, h * a + .005, h * b - .005, M=M)
    for sx in (-1, 1):
        for sy in (-1, 1):
            bx(g, 'wood_dark', sx * w / 2 - .025 * (sx > 0), sx * w / 2 + .025 * (sx < 0), sy * d / 2 - .025 * (sy > 0), sy * d / 2 + .025 * (sy < 0), 0, h, M=M)
    bx(g, 'wood', -w / 2, w / 2, -d / 2, d / 2, .0, .02, M=M)
    if fill:
        rnd = random.Random(seed); fr = .068 if fill != 'melon_green' else .14
        if fill == 'melon_green':
            for i, (px, py) in enumerate(((-.12, 0), (.13, .02))):
                melon(g, M @ V3(px, py, h * .75), .13, seed + i)
        else:
            nx, ny = int(w / (fr * 2.05)), int(d / (fr * 2.05))
            for i in range(nx):
                for j in range(ny):
                    px = -w / 2 + fr * 1.1 + i * (w - fr * 2.2) / max(1, nx - 1); py = -d / 2 + fr * 1.1 + j * (d - fr * 2.2) / max(1, ny - 1)
                    blob(g, fill, tuple(M @ V3(px + rnd.uniform(-.01, .01), py, h * .82 + rnd.uniform(0, .03))), fr, 0 if fill != 'fruit_yellow' else 0, (1, 1, .92), .08, seed + i * 7 + j)

def melon(g, c, r, seed=0, seg=10, rings=6, M=None, ax='x'):
    """striped watermelon around local X axis"""
    rot = TR(ry=PI / 2) if ax == 'x' else TR()
    T = Matrix.Translation(c) @ rot @ TR(s=(1, 1, 1.18))
    if M is not None: T = M @ T
    prof = [(r * math.sin(PI * i / rings), -r * math.cos(PI * i / rings)) for i in range(rings + 1)]
    lathe(g, 'melon_green', prof, seg, T, matf=lambda k, j: 'melon_dark' if (j % 3) == 0 else 'melon_green',
          twist=lambda k: .12 * math.sin(k * 1.7))

def build_pickup_truck():
    g = Geo()
    def S(y, hw, zb, zt, r=.15): return (y, rrect(hw, zb, zt, r, 3))
    loft(g, 'carpaint_blue', [S(-2.3, .76, .42, .8, .12), S(-2.25, .86, .36, .92), S(-1.2, .9, .36, 1.0), S(-.5, .9, .36, 1.02), S(-.45, .9, .36, .72, .08), S(2.3, .9, .36, .72, .08)])
    n = 6; bm = bmesh.new(); rings = []
    def C(y, hb, ht, zb, zt): return (y, [(hb, zb), (ht, zt - .08), (ht - .08, zt), (-ht + .08, zt), (-ht, zt - .08), (-hb, zb)])
    cab = [C(-1.25, .84, .78, .98, 1.02), C(-.75, .84, .76, .98, 1.68), C(.15, .84, .76, .98, 1.7), C(.3, .84, .78, .98, 1.0)]
    for y, pts in cab: rings.append([bm.verts.new(V3(x, y, z)) for x, z in pts])
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n; bm.faces.new([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]])
    bm.faces.new(rings[0]); bm.faces.new(rings[-1][::-1]); bm.normal_update()
    c = V3(0, -.4, 1.3)
    for f in bm.faces:
        if f.normal.dot(f.calc_center_median() - c) < 0: f.normal_flip()
    bm.normal_update()
    gl = [f for f in bm.faces if f.normal.z < .85 and f.calc_center_median().z > 1.1]
    bmesh.ops.inset_individual(bm, faces=gl, thickness=.05, depth=-.015); glass = set(gl)
    g.add_bm(bm, lambda f: 'glass' if f in glass else ('white' if f.normal.z > .8 else 'carpaint_blue')); bm.free()
    # bed walls
    for s in (-1, 1):
        bx(g, 'carpaint_blue', s * .9 - .05 * (s > 0), s * .9 + .05 * (s < 0), .35, 2.3, .72, 1.12, bev=.02)
    bx(g, 'carpaint_blue', -.9, .9, 2.22, 2.3, .72, 1.12, bev=.02)
    bx(g, 'carpaint_blue', -.9, .9, .3, .38, .72, 1.12, bev=.02)
    bx(g, 'metal_dark', -.86, .86, .38, 2.22, .72, .76)
    for x in (-.8, .8):
        for y in (-1.45, 1.45):
            wheel(g, x, y, .34, .24, 1 if x > 0 else -1, hub='metal_light')
            tube(g, 'rubber', [(x * 1.13, y + .45 * math.cos(a), .34 + .45 * math.sin(a)) for a in [PI * k / 6 for k in range(7)]], .04, seg=4)
    bx(g, 'chrome', -.85, .85, -2.4, -2.26, .35, .5, bev=.04, seg=2)
    bx(g, 'metal_dark', -.85, .85, 2.3, 2.4, .38, .5, bev=.02)
    for x in (-.55, .55):
        lathe(g, 'chrome', [(0, 0), (.14, 0), (.14, .04), (0, .05)], 12, TR(x, -2.26, .7, rx=PI / 2))
        sphere(g, 'white', (x, -2.31, .7), .11, seg=10, rings=6, scale=(1, .35, 1))
        bx(g, 'fruit_red', x - .09, x + .09, 2.3, 2.34, .58, .74, bev=.01)
    bx(g, 'metal_dark', -.32, .32, -2.31, -2.25, .55, .8, bev=.02)
    for s in (-1, 1):
        bx(g, 'carpaint_blue', s * .86, s * 1.0, -.95, -.82, 1.15, 1.26, bev=.02)
    crate(g, -.4, .9, .76, .7, .5, .34, .1, 'fruit_orange', 3)
    crate(g, .38, .95, .76, .7, .5, .34, -.08, 'melon_green', 4)
    crate(g, -.35, 1.7, .76, .7, .5, .34, -.05, 'fruit_red', 5)
    crate(g, .4, 1.75, .76, .7, .5, .34, .12)
    return {'pickup_truck_geo': g}

def build_dumpster():
    g = Geo()
    def R(y, hw, z0, z1): return (y, [(hw, z0), (hw, z1), (-hw, z1), (-hw, z0)])
    secs = [(-.5, [(.88, .22), (.95, 1.2), (-.95, 1.2), (-.88, .22)]), (.5, [(.88, .22), (.95, 1.2), (-.95, 1.2), (-.88, .22)])]
    bm = bmesh.new()
    vs = [[bm.verts.new(V3(x, y, z)) for x, z in pts] for y, pts in [(-.48, secs[0][1]), (.48, secs[1][1])]]
    for i in range(4):
        j = (i + 1) % 4; bm.faces.new([vs[0][i], vs[0][j], vs[1][j], vs[1][i]])
    bm.faces.new(vs[0]); bm.faces.new(vs[1][::-1]); bm.normal_update()
    for f in bm.faces:
        if f.normal.dot(f.calc_center_median() - V3(0, 0, .7)) < 0: f.normal_flip()
    top = [f for f in bm.faces if f.normal.z > .9]
    bmesh.ops.delete(bm, geom=top, context='FACES_ONLY')
    bevel_bm(bm, .04, 2)
    g.add_bm(bm, 'metal_light'); bm.free()
    for x in (-.6, 0, .6):
        bx(g, 'metal_dark', x - .05, x + .05, -.56, -.48, .3, 1.15, bev=.015)
    bx(g, 'metal_dark', -.97, .97, -.56, .56, 1.12, 1.2, bev=.02)
    bx(g, 'rubber', -.96, -.02, -.58, .58, 1.2, 1.27, bev=.03)
    M = TR(0, .58, 1.2, rx=-1.15)      # right lid propped open on its back hinge
    box(g, 'rubber', (.49, -.58, .035), (.94, 1.16, .07), bev=.03, M=M)
    for x in (-.7, -.3, .3, .7):
        cyl(g, 'metal_dark', (x, .6, 1.2), (x, .6, 1.27), .03, seg=6)
    for s in (-1, 1):
        bx(g, 'metal_dark', s * .97 - .03, s * .97 + .03, -.4, .4, .9, .98)
    for x in (-.75, .75):
        for y in (-.35, .35):
            bx(g, 'metal_dark', x - .05, x + .05, y - .05, y + .05, .14, .22)
            cyl(g, 'rubber', (x - .03, y, .08), (x + .03, y, .08), .08, seg=10)
    blob(g, 'tank_black', (.45, -.1, 1.25), .3, 1, (1.1, 1, .8), .12, 3)
    box(g, 'cardboard', (0, 0, 0), (.5, .4, .45), bev=.01, M=TR(.55, .2, 1.3, rx=.3, rz=.35))
    blob(g, 'tank_black', (1.3, -.2, .3), .32, 1, (1, 1, .95), .15, 4)
    blob(g, 'tank_black', (1.28, .35, .26), .27, 1, (1, 1, .9), .15, 5)
    for (x, y, z) in ((1.3, -.2, .58), (1.28, .35, .49)):
        lathe(g, 'tank_black', [(0, 0), (.06, 0), (.03, .05), (.06, .11), (0, .12)], 6, TR(x, y, z))
    return {'dumpster_geo': g}

def build_plant_pot_big():
    g = Geo()
    lathe(g, 'terracotta', [(0, 0), (.24, 0), (.26, .05), (.36, .6), (.42, .62), (.43, .75), (.38, .76), (.37, .7), (0, .7)], 16)
    lathe(g, 'terracotta', [(.31, .3), (.34, .32), (.34, .36), (.315, .38)], 16, caps=False)
    lathe(g, 'wood_dark', [(.37, .69), (0, .69)][::-1], 16)
    tube(g, 'wood_dark', [(0, 0, .6), (.04, 0, .9), (-.02, .02, 1.2), (.05, -.02, 1.45)], .06, seg=6, radii=[.08, .065, .05, .035])
    tube(g, 'wood_dark', [(.0, 0, 1.15), (-.2, .05, 1.4), (-.3, .05, 1.55)], .03, seg=5)
    tube(g, 'wood_dark', [(.03, 0, 1.25), (.22, -.05, 1.45)], .03, seg=5)
    for i, (x, y, z, r) in enumerate(((0, 0, 1.7, .38), (-.32, .05, 1.55, .28), (.28, -.05, 1.52, .26), (.1, .12, 1.95, .24), (-.12, -.15, 1.85, .22))):
        blob(g, 'plant_dark' if i % 2 == 0 else 'plant', (x, y, z), r, 1, (1.2, 1.1, .8), .22, 40 + i)
    return {'plant_pot_big_geo': g}

def build_palm_tree():
    g = Geo(); H = 5.2
    prof = []
    for k in range(12):
        z = H * k / 11; r = .22 - .07 * k / 11
        prof += [(r, z), (r * 1.2, z + H / 22)]
    prof = [(0, 0)] + prof + [(0, H + .1)]
    V0 = len(g.V)
    lathe(g, 'wood', prof, 8)
    for v in g.V[V0:]:   # gentle lean
        v.x += .35 * (v.z / H) ** 2
    top = V3(.35, 0, H)
    blob(g, 'wood_dark', tuple(top + V3(0, 0, .05)), .28, 1, (1, 1, .8), .1, 2)
    rnd = random.Random(5)
    for i in range(13):
        a = 2 * PI * i / 13 + rnd.uniform(-.12, .12); lift = rnd.uniform(.5, 1.0) if i % 2 else rnd.uniform(.0, .5)
        L = rnd.uniform(2.5, 3.1); nseg = 8; pts = []
        d = V3(math.cos(a), math.sin(a), 0)
        for s in range(nseg + 1):
            t = s / nseg; pts.append(top + d * (L * t) + V3(0, 0, lift * math.sin(t * 2.4) * 1.1 - 1.5 * t * t + .15))
        side = d.cross(V3(0, 0, 1)).normalized()
        V = []; F = []
        for s, p in enumerate(pts):
            t = s / nseg; w = .5 * math.sin(PI * min(1, t * 1.1)) + .03
            w *= (1.0 if s % 2 == 0 else .62)
            V += [p - side * w + V3(0, 0, -.05 * w), p + V3(0, 0, .06), p + side * w + V3(0, 0, -.05 * w)]
        for s in range(nseg):
            a0 = s * 3
            F += [[a0, a0 + 3, a0 + 4, a0 + 1], [a0 + 1, a0 + 4, a0 + 5, a0 + 2]]
        m = 'plant' if i % 2 else 'plant_dark'
        g.mesh(V, F, m)
        Vb = [v - V3(0, 0, .025) for v in V]; g.mesh(Vb, [f[::-1] for f in F], m)
    for i in range(4):
        a = 2 * PI * i / 4 + .4
        sphere(g, 'wood_dark', tuple(top + V3(.16 * math.cos(a), .16 * math.sin(a), -.18)), .11, seg=8, rings=5)
    return {'palm_tree_geo': g}

def build_bench():
    g = Geo()
    for x in (-.8, .8):
        pts = [(-.28, 0), (-.2, 0), (-.08, .3), (.12, .3), (.2, 0), (.28, 0), (.18, .42), (.22, .46), (.26, .9), (.2, .92), (.14, .46), (-.22, .42)]
        prism(g, 'metal_dark', pts, .06, TR(x + .03, 0, 0, rz=PI / 2) @ TR(0, 0, 0))
        tube(g, 'metal_dark', [(x, -.28, .42), (x, -.32, .6), (x, -.2, .66), (x, .1, .64)], .025, seg=6)
    for k in range(4):
        y = -.24 + k * .12
        bx(g, 'wood', -1.0, 1.0, y - .05, y + .05, .43, .47, bev=.015)
    for k in range(3):
        z = .58 + k * .13
        box(g, 'wood', (0, .22 + (z - .58) * .12, z), (2.0, .04, .1), bev=.015)
    return {'bench_geo': g}

def gas_cyl(g, x, y, mat, h=1.0, r=.16):
    prof = [(0, 0), (r * .92, 0), (r * .92, .07), (r * .85, .08), (r, .1), (r, h - .18), (r * .85, h - .06), (r * .45, h), (r * .25, h + .01), (0, h + .01)]
    lathe(g, mat, prof, 12, TR(x, y, 0))
    lathe(g, 'metal_dark', [(r * .93, 0), (r * .93, .07)], 12, TR(x, y, 0), caps=False)
    tube(g, 'metal_dark', [(x + .1 * math.cos(a), y + .1 * math.sin(a), h + .1 + .04 * math.sin(a * 2) * 0) for a in [2 * PI * k / 10 for k in range(11)]], .014, seg=4, caps=False)
    for a in (0, PI):
        cyl(g, 'metal_dark', (x + .1 * math.cos(a), y + .1 * math.sin(a), h - .02), (x + .1 * math.cos(a), y + .1 * math.sin(a), h + .1), .012, seg=4)
    lathe(g, 'chrome', [(0, 0), (.035, 0), (.035, .06), (.05, .07), (.05, .1), (0, .1)], 8, TR(x, y, h))
    cyl(g, 'chrome', (x, y, h + .05), (x + .06, y - .03, h + .05), .012, seg=5)

def build_gas_cylinders():
    g = Geo()
    gas_cyl(g, -.2, -.05, 'carpaint_red'); gas_cyl(g, .18, -.08, 'metal_light', .95); gas_cyl(g, 0, .25, 'carpaint_blue', 1.02)
    return {'gas_cylinders_geo': g}

def build_fruit_stand():
    g = Geo()
    W, D = 1.9, 1.0
    for x in (-W / 2 + .05, W / 2 - .05):
        for y in (-D / 2 + .05, D / 2 - .05):
            bx(g, 'wood_dark', x - .04, x + .04, y - .04, y + .04, 0, .75 if y < 0 else 1.05)
    bx(g, 'wood', -W / 2, W / 2, -D / 2, D / 2, .62, .68, bev=.015)
    for s in (-1, 1):
        bx(g, 'wood', -W / 2, W / 2, s * D / 2 - .02, s * D / 2 + .02, .3, .4)
    M = TR(0, 0, .68, rx=math.radians(14))
    fills = ['fruit_orange', 'fruit_red', 'fruit_green', 'fruit_yellow']
    for i, f in enumerate(fills[:3]):
        crate(g, 0, 0, 0, .58, .42, .18, fill=f, seed=i * 9) if False else None
    for row, yy in ((0, -.22), (1, .24)):
        for i in range(3):
            x = -.62 + i * .62; fill = (fills + ['fruit_orange', 'fruit_red'])[row * 3 + i]
            sub = Geo(); crate(sub, x, yy, 0, .58, .44, .16, fill=fill, seed=row * 10 + i)
            g.extend(sub, TR(0, 0, .02 + row * .1) @ M if True else None)
    melon(g, (-.65, -.25, .23), .2, 7); melon(g, (-.25, -.3, .21), .18, 8)
    crate(g, .55, -.3, 0, .58, .44, .3, fill='fruit_orange', seed=21)
    cyl(g, 'metal_light', (.0, .47, .62), (.0, .47, 2.55), .025, seg=6)
    lathe(g, 'fabric_red', [(1.25, 2.12), (1.2, 2.2), (.8, 2.42), (.35, 2.55), (.06, 2.6), (0, 2.62)], 16, TR(0, .47, 0),
          matf=lambda k, j: 'fabric_red' if j % 2 == 0 else 'fabric_white', caps=False)
    lathe(g, 'fabric_red', [(0, 2.55), (.06, 2.57), (.35, 2.51), (.8, 2.38), (1.2, 2.17), (1.25, 2.12)], 16, TR(0, .47, 0),
          matf=lambda k, j: 'fabric_red' if j % 2 == 0 else 'fabric_white', caps=False)
    for j in range(16):
        a0 = 2 * PI * j / 16; a1 = 2 * PI * (j + 1) / 16
        pts = [V3(1.25 * math.cos(a0), .47 + 1.25 * math.sin(a0), 2.12), V3(1.25 * math.cos(a1), .47 + 1.25 * math.sin(a1), 2.12),
               V3(1.2 * math.cos((a0 + a1) / 2), .47 + 1.2 * math.sin((a0 + a1) / 2), 1.98)]
        m = 'fabric_red' if j % 2 == 0 else 'fabric_white'
        mid = V3(math.cos((a0 + a1) / 2), math.sin((a0 + a1) / 2), 0)
        g.face(pts, m, mid); g.face([p + mid * .005 * 0 - mid * .004 for p in pts], m, -mid)
    sphere(g, 'metal_light', (0, .47, 2.64), .04, seg=6, rings=4)
    return {'fruit_stand_geo': g}

def build_crate_stack():
    g = Geo()
    crate(g, -.32, 0, 0, .6, .45, .34, 0)
    crate(g, .32, .02, 0, .6, .45, .34, .05)
    crate(g, .0, .0, .34, .6, .45, .34, .12)
    crate(g, -.05, .0, .68, .6, .45, .3, -.1, 'fruit_orange', 3)
    crate(g, .75, -.25, 0, .6, .45, .3, .9, 'fruit_red', 4)
    bx(g, 'cardboard', -.95, -.6, -.2, .2, 0, .35, bev=.015)
    bx(g, 'tape_amber', -.95, -.6, -.03, .03, .35, .356)
    return {'crate_stack_geo': g}

def build_bike():
    g = Geo(); R = .33
    def ring(cx, cz, r, rr, mat, seg=18, s=5):
        tube(g, mat, [(cx + r * math.cos(a), 0, cz + r * math.sin(a)) for a in [2 * PI * k / seg for k in range(seg + 1)]], rr, seg=s, caps=False)
    for cx in (-.52, .52):
        ring(cx, R, R, .028, 'rubber'); ring(cx, R, R - .04, .012, 'metal_light', 18, 4)
        for k in range(8):
            a = 2 * PI * k / 8; cyl(g, 'metal_light', (cx, 0, R), (cx + (R - .04) * math.cos(a), 0, R + (R - .04) * math.sin(a)), .004, seg=3, caps=False)
        cyl(g, 'metal_dark', (cx, -.04, R), (cx, .04, R), .025, seg=8)
    bb = V3(-.05, 0, .3); seat = V3(-.18, 0, .82); head = V3(.38, 0, .82); rear = V3(-.52, 0, R); front = V3(.52, 0, R)
    for a, b in ((bb, seat), (bb, head), (seat + V3(.02, 0, -.06), head + V3(0, 0, -.04)), (bb, rear), (seat + V3(.02, 0, -.06), rear)):
        cyl(g, 'carpaint_blue', a, b, .022, seg=6)
    cyl(g, 'carpaint_blue', head, head + V3(-.04, 0, .12), .026, seg=6)
    for s in (-1, 1):
        cyl(g, 'metal_light', head + V3(0, s * .03, -.02), front + V3(0, s * .03, 0), .012, seg=5)
    tube(g, 'chrome', [(.33, -.28, 1.0), (.36, -.1, .97), (.36, .1, .97), (.33, .28, 1.0)], .014, seg=5)
    for s in (-1, 1):
        cyl(g, 'rubber', (.33, s * .26, 1.0), (.32, s * .36, 1.01), .02, seg=6)
    cyl(g, 'chrome', head + V3(-.04, 0, .12), V3(.35, 0, .97), .016, seg=5)
    cyl(g, 'chrome', seat, seat + V3(-.02, 0, .1), .014, seg=5)
    blob(g, 'rubber', tuple(seat + V3(-.02, 0, .13)), .1, 1, (1.4, .7, .35), .05, 1)
    cyl(g, 'metal_dark', bb + V3(0, -.07, 0), bb + V3(0, .07, 0), .05, seg=10)
    for s, ang in ((-1, .4), (1, .4 + PI)):
        p = bb + V3(.15 * math.cos(ang), s * .08, .15 * math.sin(ang))
        cyl(g, 'metal_dark', bb + V3(0, s * .07, 0), p, .012, seg=4)
        bx(g, 'rubber', p.x - .05, p.x + .05, p.y + s * .0 - .03, p.y + .03 + s * .04, p.z - .012, p.z + .012)
    # front basket
    bx(g, 'metal_light', .45, .75, -.17, .17, .78, .8)
    for x in (.45, .75):
        for y in (-.17, .17):
            cyl(g, 'metal_light', (x, y, .79), (x, y, 1.0), .008, seg=3)
    tube(g, 'metal_light', [(.45, -.17, 1.0), (.75, -.17, 1.0), (.75, .17, 1.0), (.45, .17, 1.0), (.45, -.17, 1.0)], .01, seg=4, caps=False)
    sphere(g, 'fruit_red', (.58, -.05, .86), .07, seg=8, rings=5); sphere(g, 'fruit_orange', (.65, .06, .86), .07, seg=8, rings=5)
    for v in g.V: v.rotate(Euler((-.17, 0, 0)))
    return {'bike_geo': g}

def build_cat_sitting():
    g = Geo()
    sphere(g, 'skin_cat', (0, .06, .17), .16, seg=12, rings=7, scale=(.85, 1, 1.05))
    sphere(g, 'white', (0, -.06, .2), .1, seg=12, rings=7, scale=(.8, .6, 1.1))
    for s in (-1, 1):
        sphere(g, 'skin_cat', (s * .1, .1, .1), .1, seg=10, rings=6, scale=(.7, 1.1, .9))
        tube(g, 'skin_cat', [(s * .05, -.07, .2), (s * .055, -.1, .1), (s * .055, -.1, .03)], .033, seg=7)
        sphere(g, 'white', (s * .055, -.12, .025), .038, seg=8, rings=5, scale=(1, 1.3, .7))
    sphere(g, 'skin_cat', (0, -.05, .41), .13, seg=12, rings=8, scale=(1.1, .95, .93))
    for s in (-1, 1):
        lathe(g, 'skin_cat', [(0, 0), (.05, 0), (.0, .1)], 6, TR(s * .075, -.04, .49, ry=s * .35, rx=-.15))
        lathe(g, 'fabric_red', [(0, 0), (.028, 0), (.0, .065)], 5, TR(s * .075, -.058, .5, ry=s * .35, rx=-.15))
        sphere(g, 'rubber', (s * .052, -.16, .43), .03, seg=8, rings=5, scale=(.85, .5, 1.15))
        sphere(g, 'white', (s * .046, -.175, .445), .009, seg=6, rings=3)
        sphere(g, 'white', (s * .028, -.165, .37), .035, seg=8, rings=5, scale=(1, .8, .8))
        for k in (-1, 1):
            cyl(g, 'white', (s * .05, -.18, .37 + k * .01), (s * .15, -.19, .38 + k * .03), .003, seg=3, caps=False)
    sphere(g, 'fabric_red', (0, -.182, .39), .016, seg=6, rings=4, scale=(1.3, .8, .8))
    tail = [(.1 + .12 * math.cos(a), -.0 + .17 * math.sin(a) * -1, .03 + .02 * a) for a in [-.3 + 1.0 * i / 5 * PI for i in range(7)]]
    tail = [(.12, .17, .05), (.22, .12, .03), (.25, -.0, .03), (.2, -.12, .03), (.1, -.17, .035), (.0, -.18, .05)]
    tube(g, 'skin_cat', tail, .03, seg=7, radii=[.035, .034, .032, .03, .027, .022])
    for k, z in enumerate((.18, .24, .3)):   # tabby stripes on the back
        tube(g, 'fruit_orange', [(-.12 * math.cos(a) * .85, .06 + .16 * math.sin(a) * 1.0 + .005, z) for a in [PI * (.15 + .7 * i / 6) for i in range(7)]], .012, seg=4)
    return {'cat_sitting_geo': g}

def build_water_tank_stand():
    g = Geo(); h = 1.6
    stand(g, 0, 0, 0, 1.4, 1.4, h)
    for sy in (-1, 1):
        quadbar(g, 'metal_dark', (-.7, sy * .7, .1), (.7, sy * .7, h - .1), .03)
    bx(g, 'metal_light', -.75, .75, -.75, .75, h, h + .05)
    tank(g, 'black', -.05, .05, h + .05, .6, 1.15)
    tube(g, 'metal_light', [(.35, -.45, h + .2), (.6, -.6, h + .1), (.68, -.68, h - .1), (.68, -.68, 0.05)], .03, seg=6)
    tube(g, 'metal_light', [(-.4, -.45, h + .15), (-.6, -.65, h), (-.6, -.72, .6), (-.6, -.72, .05)], .025, seg=6)
    lathe(g, 'chrome', [(0, 0), (.05, 0), (.05, .08), (0, .08)], 8, TR(-.6, -.72, .5, rx=PI / 2))
    return {'water_tank_stand_geo': g}

def sag_line(n, L=10., sag=.6):
    return [(-L / 2 + L * i / n, 0., -sag * (1 - (2 * i / n - 1) ** 2)) for i in range(n + 1)]

def build_bunting():
    g = Geo(); pts = sag_line(24, 10, .55)
    tube(g, 'fabric_white', pts, .012, seg=4)
    cols = ['fabric_red', 'fabric_yellow', 'fabric_blue', 'fabric_white']
    nf = 22
    for i in range(nf):
        t0 = (i + .1) / nf; t1 = (i + .9) / nf
        def at(t):
            x = -5 + 10 * t; return V3(x, 0, -.55 * (1 - (2 * t - 1) ** 2))
        a, b = at(t0), at(t1); m = (a + b) / 2
        tip = m + V3(0, 0, -.36)
        sub = Geo(); prism(sub, cols[i % 4], [(a.x, a.z - .01), (tip.x, tip.z), (b.x, b.z - .01)], .008, TR(0, -.004, 0))
        g.extend(sub, Matrix.Translation(m) @ TR(rx=.12 * math.sin(i * 1.3)) @ Matrix.Translation(-m))
    for x in (-5, 5):
        sphere(g, 'metal_dark', (x, 0, 0), .04, seg=6, rings=4)
    return {'bunting_geo': g}

def cloth(g, mat, poly, c, rx=0.):
    sub = Geo(); prism(sub, mat, poly, .015, TR(0, -.0075, 0))
    g.extend(sub, Matrix.Translation(c) @ TR(rx=rx))

def build_laundry_line():
    g = Geo(); sag = .5
    tube(g, 'fabric_white', sag_line(24, 10, sag), .01, seg=4)
    def zat(x): t = (x + 5) / 10; return -sag * (1 - (2 * t - 1) ** 2)
    items = [(-3.9, 'shirt', 'fabric_blue'), (-2.85, 'towel', 'fabric_yellow'), (-1.9, 'trousers', 'shutter_blue'), (-.9, 'shirt', 'fabric_red'),
             (.05, 'towel', 'fabric_white'), (1.0, 'shirt', 'fabric_yellow'), (2.0, 'trousers', 'wood'), (3.0, 'towel', 'fabric_red'), (3.95, 'shirt', 'white')]
    for i, (x, kind, m) in enumerate(items):
        z = zat(x) - .01; rx = .1 * math.sin(i * 2.1)
        if kind == 'shirt':
            poly = [(-.22, -.62), (.22, -.62), (.22, -.2), (.36, -.32), (.44, -.18), (.24, .0), (.08, .0), (0, -.06), (-.08, 0), (-.24, 0), (-.44, -.18), (-.36, -.32), (-.22, -.2)]
            cloth(g, m, poly, V3(x, 0, z), rx)
        elif kind == 'towel':
            cloth(g, m, [(-.28, -.75), (.28, -.72), (.28, 0), (-.28, 0)], V3(x, 0, z), rx)
            cloth(g, 'fabric_white' if m != 'fabric_white' else 'fabric_blue', [(-.28, -.66), (.28, -.63), (.28, -.6), (-.28, -.63)], V3(x, -.012, z), rx)
        else:
            poly = [(-.2, 0), (.2, 0), (.22, -.85), (.06, -.85), (0, -.25), (-.06, -.85), (-.22, -.85)]
            cloth(g, m, poly, V3(x, 0, z), rx)
        for px in (x - .2, x + .2):
            bx(g, 'wood', px - .012, px + .012, -.02, .02, zat(px) - .08, zat(px) + .03)
    for x in (-5, 5):
        sphere(g, 'metal_dark', (x, 0, 0), .035, seg=6, rings=4)
    return {'laundry_line_geo': g}

# ---------------------------------------------------------------- hazards
def build_haz_box():
    g = Geo()
    # striped sawhorse barrier in front
    y0 = -.32; px0, px1, pz0, pz1 = -.85, .85, .52, .8
    stripes = []
    k = -6
    while k < 14:
        x = px0 + k * .17
        quad = [(x, pz0), (x + .17, pz0), (x + .17 + .28, pz1), (x + .28, pz1)]
        stripes.append((quad, 'tape_amber' if k % 2 == 0 else 'rubber')); k += 1
    def clip(poly, x0, x1):
        out = poly
        for edge, keep in ((x0, lambda p: p[0] >= x0), (x1, lambda p: p[0] <= x1)):
            res = []
            for i in range(len(out)):
                a, b = out[i], out[(i + 1) % len(out)]
                if keep(a): res.append(a)
                if keep(a) != keep(b):
                    t = (edge - a[0]) / (b[0] - a[0]); res.append((edge, a[1] + (b[1] - a[1]) * t))
            out = res
            if not out: break
        return out
    for quad, m in stripes:
        c = clip(quad, px0, px1)
        if len(c) >= 3: g.face([V3(x, y0, z) for x, z in c], m, (0, -1, 0))
    for (q, w) in (([V3(px0, y0, pz1), V3(px1, y0, pz1), V3(px1, y0 + .05, pz1), V3(px0, y0 + .05, pz1)], (0, 0, 1)),
                   ([V3(px0, y0, pz0), V3(px1, y0, pz0), V3(px1, y0 + .05, pz0), V3(px0, y0 + .05, pz0)], (0, 0, -1)),
                   ([V3(px0, y0 + .05, pz0), V3(px1, y0 + .05, pz0), V3(px1, y0 + .05, pz1), V3(px0, y0 + .05, pz1)], (0, 1, 0)),
                   ([V3(px0, y0, pz0), V3(px0, y0, pz1), V3(px0, y0 + .05, pz1), V3(px0, y0 + .05, pz0)], (-1, 0, 0)),
                   ([V3(px1, y0, pz0), V3(px1, y0, pz1), V3(px1, y0 + .05, pz1), V3(px1, y0 + .05, pz0)], (1, 0, 0))):
        g.face(q, 'tape_amber', w)
    for x in (-.7, .7):
        for s in (-1, 1):
            cyl(g, 'wood', (x, y0 + .08 + s * .22, 0), (x, y0 + .08, .78), .03, seg=6, bev=.0)
        cyl(g, 'wood', (x, y0 + .08 - .16, .25), (x, y0 + .08 + .16, .25), .02, seg=5)
        sphere(g, 'rubber', (x, y0 + .08 - .22, .02), .04, seg=6, rings=3, scale=(1, 1, .5))
        sphere(g, 'rubber', (x, y0 + .08 + .22, .02), .04, seg=6, rings=3, scale=(1, 1, .5))
    def cbox(cx, cy, cz, sx, sy, sz, rz=0.):
        M = TR(cx, cy, cz, rz=rz)
        box(g, 'cardboard', (0, 0, sz / 2), (sx, sy, sz), bev=.018, M=M)
        bx(g, 'tape_amber', -sx / 2 - .003, sx / 2 + .003, -.045, .045, sz - .001, sz + .004, M=M)
        bx(g, 'tape_amber', -sx / 2 - .004, -sx / 2 + .002, -.045, .045, sz - .16, sz, M=M)
        bx(g, 'tape_amber', sx / 2 - .002, sx / 2 + .004, -.045, .045, sz - .16, sz, M=M)
        bx(g, 'tape_amber', -.06, .06, -sy / 2 - .004, -sy / 2 + .002, sz * .25, sz * .45, M=M) if sx > .5 else None
    cbox(-.42, .15, 0, .75, .6, .5, .04); cbox(.4, .12, 0, .7, .58, .46, -.05)
    cbox(-.05, .15, .48, .62, .52, .42, .12)
    return {'haz_box_geo': g}

def build_haz_rug():
    g = Geo(); W = 1.8; z0, z1 = 1.1, 2.58; zb = 2.72
    for x in (-1.05, 1.05):
        lathe(g, 'wood_dark', [(0, 0), (.13, 0), (.13, .08), (.09, .12), (.06, .2), (.055, 2.75), (.07, 2.8), (.07, 2.86), (.04, 2.9), (.06, 2.95), (0, 3.0)], 10, TR(x, 0, 0))
        bx(g, 'stone_dark', x - .2, x + .2, -.2, .2, 0, .08, bev=.02)
    cyl(g, 'wood', (-1.12, 0, zb), (1.12, 0, zb), .045, seg=10, bev=.01)
    lathe(g, 'rug_plum', [(0, -.95), (.08, -.95), (.08, .95), (0, .95)], 10, TR(0, 0, zb - .02, ry=PI / 2), caps=True)
    # carpet body with a gentle wave, front face split into pattern zones
    nx, nz = 12, 8; y0 = .02
    def wv(x, z): return y0 - .035 * math.sin(x * 4.2) * ((z1 - z) / (z1 - z0)) - .01
    def mat_at(x, z):
        bxw = .12
        if x < -W / 2 + bxw or x > W / 2 - bxw or z < z0 + bxw or z > z1 - bxw: return 'rug_gold'
        return 'rug_plum'
    xs = [-W / 2, -W / 2 + .12] + [(-W / 2 + .12) + (W - .24) * i / nx for i in range(1, nx)] + [W / 2 - .12, W / 2]
    zs = [z0, z0 + .12] + [(z0 + .12) + (z1 - z0 - .24) * i / nz for i in range(1, nz)] + [z1 - .12, z1]
    for i in range(len(xs) - 1):
        for j in range(len(zs) - 1):
            a, b, c, d = xs[i], xs[i + 1], zs[j], zs[j + 1]
            q = [V3(a, wv(a, c), c), V3(b, wv(b, c), c), V3(b, wv(b, d), d), V3(a, wv(a, d), d)]
            m = mat_at((a + b) / 2, (c + d) / 2)
            g.face(q, m, (0, -1, 0)); g.face([p + V3(0, .03, 0) for p in q], 'rug_plum', (0, 1, 0))
    for a in (xs[0], xs[-1]):
        for j in range(len(zs) - 1):
            c, d = zs[j], zs[j + 1]
            g.face([V3(a, wv(a, c), c), V3(a, wv(a, d), d), V3(a, wv(a, d) + .03, d), V3(a, wv(a, c) + .03, c)], 'rug_gold', (1 if a > 0 else -1, 0, 0))
    for i in range(len(xs) - 1):
        a, b = xs[i], xs[i + 1]
        g.face([V3(a, wv(a, z0), z0), V3(b, wv(b, z0), z0), V3(b, wv(b, z0) + .03, z0), V3(a, wv(a, z0) + .03, z0)], 'rug_gold', (0, 0, -1))
    # raised downward chevrons (point down = duck!)
    for k, (zc, m) in enumerate(((2.25, 'rug_gold'), (1.85, 'rug_gold'), (1.45, 'rug_gold'))):
        for s in (-1, 1):
            p = [(0, zc - .24), (s * .62, zc + .14), (s * .62, zc + .28), (0, zc - .08)]
            if s > 0: p = p[::-1]
            pts = [V3(x, wv(x, z) - .018, z) for x, z in p]
            sub = Geo(); prism(sub, m, [(x, z) for x, z in p], .02, TR(0, 0, 0))
            for v in sub.V: v.y += wv(v.x, v.z) - .022
            g.extend(sub)
    for k in range(4):   # little diamond medallions between the borders
        x = -.55 + k * .366
        sub = Geo(); prism(sub, 'rug_gold', [(x, 1.25), (x + .06, 1.31), (x, 1.37), (x - .06, 1.31)], .02)
        for v in sub.V: v.y += wv(v.x, v.z) - .022
        g.extend(sub)
    for i in range(19):   # fringe tassels
        x = -W / 2 + .05 + (W - .1) * i / 18
        lathe(g, 'rug_gold', [(0, 0), (.025, .02), (.018, .1), (.012, .13), (0, .14)], 5, TR(x, wv(x, z0) + .015, z0 - .14))
    return {'haz_rug_geo': g}

def build_haz_wall():
    g = Geo()
    # cart bed
    bx(g, 'wood', -.92, .92, -.55, .55, .55, .62, bev=.015)
    gpanel(g, 'wood', -.92, .92, .62, 1.12, -.6, .05, [.62 + k * .125 for k in range(1, 4)], gd=.012, gw=.02, sides='lrtb', back=True)
    gpanel(g, 'wood', -.92, .92, .62, 1.12, .55, .05, [.62 + k * .125 for k in range(1, 4)], gd=.012, gw=.02, sides='lrtb', back=True)
    for s in (-1, 1):
        bx(g, 'wood', s * .92 - .025, s * .92 + .025, -.55, .55, .62, 1.12, bev=.008)
        bx(g, 'wood_dark', s * .92 - .04, s * .92 + .04, -.62, -.52, .5, 1.25, bev=.01)
        bx(g, 'wood_dark', s * .92 - .04, s * .92 + .04, .52, .62, .5, 1.25, bev=.01)
    # big wooden wheels with spokes
    for s in (-1, 1):
        x = s * 1.0; R = .5
        tube(g, 'wood_dark', [(x, R * math.cos(a), R + R * math.sin(a)) for a in [2 * PI * k / 14 for k in range(15)]], .05, seg=5, caps=False)
        tube(g, 'metal_dark', [(x + s * .025, (R + .035) * math.cos(a), R + (R + .035) * math.sin(a)) for a in [2 * PI * k / 14 for k in range(15)]], .02, seg=4, caps=False)
        for k in range(8):
            a = 2 * PI * k / 8; quadbar(g, 'wood', (x, 0, R), (x, R * math.cos(a), R + R * math.sin(a)), .035)
        cyl(g, 'wood_dark', (x - .08, 0, R), (x + .08, 0, R), .09, seg=10)
    cyl(g, 'metal_dark', (-1.05, 0, .5), (1.05, 0, .5), .03, seg=6)
    for s in (-1, 1):   # pushing handles at the back, prop leg at the front
        cyl(g, 'wood_dark', (s * .7, .55, .9), (s * .75, 1.15, .95), .035, seg=6)
        cyl(g, 'wood_dark', (s * .7, -.45, .55), (s * .7, -.5, .0), .035, seg=6)
    # produce pile
    rnd = random.Random(9)
    blob(g, 'plant_dark', (0, 0, 1.15), .78, 1, (1.15, .7, .55), .12, 2)
    for i, (x, y) in enumerate(((-.55, -.25), (-.1, -.3), (.4, -.28), (.62, .2), (-.5, .22), (.05, .25))):
        melon(g, (x, y, 1.42 if abs(y) < .26 else 1.3), .2, i)
    for i in range(4):
        x = -.5 + i * .33; blob(g, 'plant', (x, .1, 1.7 + rnd.uniform(-.05, .08)), .2, 1, (1, 1, .9), .2, 10 + i)
    for i in range(10):
        a = rnd.uniform(0, 2 * PI); rr = rnd.uniform(0, .5)
        blob(g, 'fruit_orange' if i % 2 else 'fruit_red', (rr * math.cos(a) * 1.3, -.38 + rnd.uniform(-.05, .05), 1.55 + rnd.uniform(0, .2)), .09, 0, jit=.06, seed=30 + i)
    for i in range(6):
        blob(g, 'fruit_green', (-.6 + i * .24, -.5, 1.2), .085, 0, jit=.06, seed=60 + i)
    # little shade canopy on poles makes the whole thing read as a tall wall
    for x in (-.88, .88):
        for y in (-.5, .5):
            cyl(g, 'wood_dark', (x, y, 1.1), (x, y, 2.05), .025, seg=6)
    for i in range(5):
        x0 = -.98 + 1.96 * i / 5; x1 = -.98 + 1.96 * (i + 1) / 5
        m = 'fabric_red' if i % 2 == 0 else 'fabric_yellow'
        for (ya, yb, za, zb2) in ((-.62, 0, 2.02, 2.2), (0, .62, 2.2, 2.02)):
            q = [V3(x0, ya, za), V3(x1, ya, za), V3(x1, yb, zb2), V3(x0, yb, zb2)]
            g.face(q, m, (0, -.3 if ya < 0 else .3, 1)); g.face([p - V3(0, 0, .015) for p in q], m, (0, .3 if ya < 0 else -.3, -1))
        pts = [(x0, 1.92), (x1, 1.92), (x1, 2.02), (x0, 2.02)]
        prism(g, m, [(x0, 1.96 - .07), ((x0 + x1) / 2, 1.88), (x1, 1.96 - .07), (x1, 2.02), (x0, 2.02)], .015, TR(0, -.635, 0))
    return {'haz_wall_geo': g}

def build_haz_melon():
    g = Geo(); r = .45
    rings, seg = 12, 22
    prof = [(r * math.sin(PI * i / rings), -r * math.cos(PI * i / rings)) for i in range(rings + 1)]
    T = Matrix.Translation((0, 0, .45)) @ TR(ry=PI / 2) @ TR(s=(.93, .93, 1.12))
    lathe(g, 'melon_green', prof, seg, T, matf=lambda k, j: 'melon_dark' if (j % 2) == 0 else 'melon_green', twist=lambda k: .14 * math.sin(k * 1.9))
    lathe(g, 'melon_dark', [(0, 0), (.05, 0), (.04, .03), (0, .035)], 6, TR(.5, 0, .45, ry=PI / 2))
    tube(g, 'wood_dark', [(.53, 0, .45), (.58, .02, .48), (.6, .05, .5)], .012, seg=4)
    return {'haz_melon_geo': g}

def slipper_outline(n=28):
    pts = []
    for i in range(n):
        t = 2 * PI * i / n; y = -math.cos(t) * .175
        w = .062 + .028 * math.cos(t * 1.0 + .0) * 0
        u = (y + .175) / .35   # 0 at toe .. 1 at heel
        w = .068 - .022 * math.exp(-((u - .58) / .16) ** 2) + .006 * (1 - u)
        pts.append((math.sin(t) * w * 1.0 if True else 0, y))
    return pts

def build_haz_slipper():
    g = Geo(); outl = slipper_outline()
    bm = bmesh.new(); vb = [bm.verts.new(V3(x, y, 0)) for x, y in outl]; vt = [bm.verts.new(V3(x, y, .032)) for x, y in outl]
    bm.faces.new(vb[::-1]); top = bm.faces.new(vt)
    n = len(outl)
    for i in range(n):
        j = (i + 1) % n; bm.faces.new([vb[i], vb[j], vt[j], vt[i]])
    bm.normal_update()
    c = V3(0, 0, .016)
    for f in bm.faces:
        if f.normal.dot(f.calc_center_median() - c) < 0: f.normal_flip()
    bevel_bm(bm, .008, 1, ang=.9)
    for v in bm.verts:   # toe spring
        u = (v.co.y + .175) / .35
        if u < .25: v.co.z += (.25 - u) ** 2 * .5
    g.add_bm(bm, 'slipper_blue'); bm.free()
    ins = [(x * .86, y * .93 - .002) for x, y in outl]
    pts = [V3(x, y, .0325 + (max(0, .25 - (y + .175) / .35) ** 2 * .5)) for x, y in ins]
    g.face(pts, 'white', (0, 0, 1))
    # wide strap over the forefoot
    prof = [(-math.cos(PI * k / 8) * .072, .028 + math.sin(PI * k / 8) * .048) for k in range(9)]
    inn = [(x * .82, .028 + (z - .028) * .78) for x, z in prof]
    for k in range(8):
        for (A, B, sgn) in ((prof, prof, 1), (inn, inn, -1)):
            p0, p1 = A[k], A[k + 1]; mx, mz = (p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2 - .028
            g.face([V3(p0[0], -.125, p0[1]), V3(p1[0], -.125, p1[1]), V3(p1[0], -.025, p1[1]), V3(p0[0], -.025, p0[1])], 'slipper_blue', (sgn * mx, 0, sgn * mz))
        for yy, w in ((-.125, -1), (-.025, 1)):
            g.face([V3(prof[k][0], yy, prof[k][1]), V3(prof[k + 1][0], yy, prof[k + 1][1]), V3(inn[k + 1][0], yy, inn[k + 1][1]), V3(inn[k][0], yy, inn[k][1])], 'slipper_blue', (0, w, 0))
    bx(g, 'white', -.075, .075, -.08, -.07, .035, .07) if False else None
    sub = g
    zmin = min(v.z for v in g.V); zmax = max(v.z for v in g.V); ymin = min(v.y for v in g.V); ymax = max(v.y for v in g.V)
    off = V3(0, -(ymin + ymax) / 2, -(zmin + zmax) / 2)
    for v in g.V: v += off
    return {'haz_slipper_geo': g}

def build_coin():
    g = Geo(); R = .3
    prof = [(0, -.024), (.205, -.024), (.222, -.052), (.282, -.052), (R, -.036), (R, .036), (.282, .052), (.222, .052), (.205, .024), (0, .024)]
    lathe(g, 'fruit_yellow', prof, 24, TR(rx=PI / 2))
    # stylised flip-flop: foot-shaped sole (wide toe) with a V strap, on both faces
    sole = []
    for i in range(22):
        t = 2 * PI * i / 22; u = (1 - math.cos(t)) / 2          # 0 heel .. 1 toe
        w = .048 + .034 * u ** .7 - .012 * math.exp(-((u - .4) / .16) ** 2)
        sole.append((math.sin(t) * w, -.16 + .32 * u))
    for y0, sgn in ((-.024, -1), (.024, 1)):
        sub = Geo(); prism(sub, 'fruit_yellow', sole, .03, TR(0, -.03, 0))
        post = V3(0, -.042, .1)
        for sx in (-1, 1):
            cyl(sub, 'fruit_yellow', post, V3(sx * .062, -.042, -.01), .017, seg=6)
        sphere(sub, 'fruit_yellow', tuple(post), .024, seg=8, rings=4)
        M = TR(0, y0, 0, ry=-.45) if sgn < 0 else TR(0, y0, 0, ry=.45) @ TR(s=(1, -1, 1))
        g.extend(sub, M)
    return {'coin_geo': g}

def build_haz_stall():
    g = Geo(); W, D, H = 1.7, .85, .76
    bx(g, 'wood', -W / 2, W / 2, -D / 2, D / 2, H - .04, H, bev=.01)
    # cloth: top + pleated skirt down to a few cm above the ground
    g.face([V3(-W / 2 - .03, -D / 2 - .03, H + .005), V3(W / 2 + .03, -D / 2 - .03, H + .005), V3(W / 2 + .03, D / 2 + .03, H + .005), V3(-W / 2 - .03, D / 2 + .03, H + .005)], 'fabric_white', (0, 0, 1))
    def skirt(p0, p1, outn, n):
        p0, p1 = Vector(p0), Vector(p1); outn = Vector(outn)
        for i in range(n):
            a = p0 + (p1 - p0) * (i / n); b = p0 + (p1 - p0) * ((i + .5) / n); c = p0 + (p1 - p0) * ((i + 1) / n)
            for (u, v, du, dv) in ((a, b, 0, .025), (b, c, .025, 0)):
                g.face([u + outn * du + V3(0, 0, H + .005), v + outn * dv + V3(0, 0, H + .005), v + outn * (dv + .04) + V3(0, 0, .05), u + outn * (du + .04) + V3(0, 0, .05)], 'fabric_white', outn)
    skirt((-W / 2 - .03, -D / 2 - .03, 0), (W / 2 + .03, -D / 2 - .03, 0), (0, -1, 0), 12)
    skirt((W / 2 + .03, D / 2 + .03, 0), (-W / 2 - .03, D / 2 + .03, 0), (0, 1, 0), 12)
    skirt((-W / 2 - .03, D / 2 + .03, 0), (-W / 2 - .03, -D / 2 - .03, 0), (-1, 0, 0), 6)
    skirt((W / 2 + .03, -D / 2 - .03, 0), (W / 2 + .03, D / 2 + .03, 0), (1, 0, 0), 6)
    # festive swag ribbon along the front edge
    pts = [(-W / 2 - .07 + (W + .14) * i / 16, -D / 2 - .075, H - .06 - .12 * abs(math.sin(PI * i / 4))) for i in range(17)]
    tube(g, 'fabric_red', pts, .025, seg=5)
    for i in range(5):
        x = -W / 2 - .07 + (W + .14) * i / 4
        sphere(g, 'rug_gold', (x, -D / 2 - .08, H - .06), .045, seg=8, rings=5)
    # tiered trays of sweets
    def tray(x, y, z, r, fill, seed):
        lathe(g, 'chrome', [(0, 0), (r * .92, 0), (r, .04), (r * 1.02, .05), (r * .9, .015), (0, .015)], 14, TR(x, y, z))
        rnd = random.Random(seed)
        if fill == 'knafeh':
            lathe(g, 'fruit_orange', [(r * .88, .015), (r * .88, .045), (r * .8, .05), (0, .05)], 14, TR(x, y, z), caps=False)
            for k in range(10):
                a = rnd.uniform(0, 2 * PI); rr = rnd.uniform(0, r * .7)
                bx(g, 'fruit_green', x + rr * math.cos(a) - .015, x + rr * math.cos(a) + .015, y + rr * math.sin(a) - .015, y + rr * math.sin(a) + .015, z + .05, z + .062)
        else:
            k = 0
            for ring_r, cnt in ((r * .66, 8), (r * .3, 4), (0, 1)):
                for i in range(cnt):
                    a = 2 * PI * i / max(1, cnt) + ring_r
                    cx, cy = x + ring_r * math.cos(a), y + ring_r * math.sin(a)
                    m = fill[k % len(fill)]; k += 1
                    if m == 'rug_gold':
                        box(g, m, (cx, cy, z + .045), (.07, .07, .045))
                    else:
                        blob(g, m, (cx, cy, z + .05), .036, 0, (1, 1, .8), .05, k)
    tray(-.48, -.05, H + .01, .32, 'knafeh', 1)
    x0 = .3
    lathe(g, 'chrome', [(0, 0), (.1, 0), (.12, .02), (.03, .04), (.025, .52), (0, .52)], 10, TR(x0, .02, H))
    tray(x0, .02, H + .03, .36, ['rug_gold', 'white', 'fabric_red', 'rug_gold'], 2)
    tray(x0, .02, H + .22, .26, ['white', 'fruit_yellow', 'fabric_red'], 3)
    tray(x0, .02, H + .38, .17, ['fabric_red', 'white'], 4)
    sphere(g, 'fabric_red', (x0, .02, H + .55), .04, seg=8, rings=5)
    # a jug and a small stack of glasses
    lathe(g, 'chrome', [(0, 0), (.06, 0), (.08, .08), (.05, .18), (.045, .24), (.06, .26), (0, .25)], 10, TR(-.6, .25, H))
    for k, (gx, gy) in enumerate(((-.3, .28), (-.22, .32), (-.38, .3))):
        lathe(g, 'glass', [(0, 0), (.025, 0), (.03, .08), (0, .08)], 8, TR(gx, gy, H))
    return {'haz_stall_geo': g}

def build_contact_shadow():
    g = Geo(); g.face([V3(-.5, -.5, .01), V3(.5, -.5, .01), V3(.5, .5, .01), V3(-.5, .5, .01)], 'white', (0, 0, 1))
    return {'contact_shadow_geo': g}

BUILDERS = {**{k: (lambda k=k: build_house(k)) for k in HOUSES},
    'lamp_post': build_lamp_post, 'power_pole': build_power_pole, 'car_small': build_car_small, 'pickup_truck': build_pickup_truck,
    'dumpster': build_dumpster, 'plant_pot_big': build_plant_pot_big, 'palm_tree': build_palm_tree, 'bench': build_bench,
    'gas_cylinders': build_gas_cylinders, 'fruit_stand': build_fruit_stand, 'crate_stack': build_crate_stack, 'bike': build_bike,
    'cat_sitting': build_cat_sitting, 'water_tank_stand': build_water_tank_stand, 'bunting': build_bunting, 'laundry_line': build_laundry_line,
    'haz_box': build_haz_box, 'haz_rug': build_haz_rug, 'haz_wall': build_haz_wall, 'haz_melon': build_haz_melon,
    'haz_slipper': build_haz_slipper, 'coin': build_coin, 'haz_stall': build_haz_stall, 'contact_shadow': build_contact_shadow}
CENTRED = {'haz_slipper', 'coin', 'haz_melon', 'bunting', 'laundry_line', 'contact_shadow'}
UV01 = {'sign_face', 'contact_shadow_geo'}

# ---------------------------------------------------------------- mesh objects, normals, UVs
def to_object(oname, g, col):
    me = bpy.data.meshes.new(oname)
    me.from_pydata([tuple(v) for v in g.V], [], g.F)
    names = list(dict.fromkeys(g.M))
    for n in names: me.materials.append(MATS[n])
    idx = {n: i for i, n in enumerate(names)}
    me.polygons.foreach_set('material_index', [idx[m] for m in g.M])
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-6)
    bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='BEAUTY', ngon_method='BEAUTY')
    bm.to_mesh(me); bm.free()
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    try: me.set_sharp_from_angle(angle=math.radians(46))
    except Exception: pass
    # world-scale box UVs (1 unit = 1 m); sign/shadow quads get 0..1 style offsets from their own corner
    uv = me.uv_layers.new(name='UVMap')
    co = [v.co for v in me.vertices]
    if oname in UV01:
        xs = [c.x for c in co]; zs = [c.z for c in co]; ys = [c.y for c in co]
        for p in me.polygons:
            for li in p.loop_indices:
                c = co[me.loops[li].vertex_index]
                uv.data[li].uv = (c.x - min(xs), (c.z - min(zs)) if oname == 'sign_face' else (c.y - min(ys)))
    else:
        for p in me.polygons:
            n = p.normal; ax = max(range(3), key=lambda i: abs(n[i]))
            for li in p.loop_indices:
                c = co[me.loops[li].vertex_index]
                if ax == 2: u, v = c.x * (1 if n.z > 0 else -1), c.y
                elif ax == 0: u, v = c.y * (1 if n.x > 0 else -1), c.z
                else: u, v = c.x * (-1 if n.y > 0 else 1), c.z
                uv.data[li].uv = (u, v)
    ob = bpy.data.objects.new(oname, me); col.objects.link(ob)
    m = ob.modifiers.new('WN', 'WEIGHTED_NORMAL'); m.keep_sharp = True; m.weight = 50; m.mode = 'FACE_AREA'
    try:
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
            bpy.ops.object.modifier_apply(modifier='WN')
    except Exception as e:
        print('ENV warn: weighted normals', oname, e); ob.modifiers.remove(m)
    return ob

def build_model(name):
    col = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(col)
    parts = BUILDERS[name]()
    root = bpy.data.objects.new(name, None); root.empty_display_size = .5; col.objects.link(root)
    front = bpy.data.objects.new('front', None); front.location = (0, -1, 0); front.empty_display_size = .25; col.objects.link(front)
    front.parent = root
    objs = []
    # props sit on the ground (except the explicitly centred ones)
    allv = [v for g in parts.values() for v in g.V]
    if name not in CENTRED and not name.startswith('house'):
        zmin = min(v.z for v in allv)
        for g in parts.values():
            for v in g.V: v.z -= zmin
    for oname, g in parts.items():
        ob = to_object(oname, g, col); ob.parent = root; objs.append(ob)
    tris = 0; lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
    for ob in objs:
        ob.data.calc_loop_triangles(); tris += len(ob.data.loop_triangles)
        for v in ob.data.vertices:
            lo = Vector(map(min, lo, v.co)); hi = Vector(map(max, hi, v.co))
    return col, root, front, objs, tris, lo, hi

def export_fbx(name, root, objs, front):
    bpy.ops.object.select_all(action='DESELECT')
    for o in [root, front] + objs: o.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'), use_selection=True, object_types={'EMPTY', 'MESH'},
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='COPY', embed_textures=False)

# ---------------------------------------------------------------- preview rendering
def setup_render():
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = SAMPLES
    sc.cycles.use_denoising = True
    try: sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    except Exception: pass
    sc.cycles.max_bounces = 4; sc.cycles.diffuse_bounces = 2; sc.cycles.glossy_bounces = 2; sc.cycles.transparent_max_bounces = 2
    sc.render.resolution_x = sc.render.resolution_y = 512; sc.render.film_transparent = False
    try:
        sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Punchy'
    except Exception:
        pass
    sc.view_settings.exposure = .1
    w = bpy.data.worlds.new('sky'); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes['Background']; bg.inputs['Color'].default_value = (*lin(0x93C4F0), 1); bg.inputs['Strength'].default_value = .8
    prev = bpy.data.collections.new('Preview'); sc.collection.children.link(prev)
    sd = bpy.data.lights.new('sun', 'SUN'); sd.energy = 5.2; sd.angle = math.radians(3); sd.color = (1.0, .88, .72)
    sun = bpy.data.objects.new('sun', sd); prev.objects.link(sun)
    sun.rotation_euler = Vector((-.5, .68, -.62)).normalized().to_track_quat('-Z', 'Y').to_euler()
    fd = bpy.data.lights.new('fill', 'SUN'); fd.energy = .5; fd.color = (.75, .85, 1.0); fd.angle = math.radians(20)
    fill = bpy.data.objects.new('fill', fd); prev.objects.link(fill)
    fill.rotation_euler = Vector((.6, .5, -.4)).normalized().to_track_quat('-Z', 'Y').to_euler()
    gm = bpy.data.meshes.new('ground'); gm.from_pydata([(-80, -80, 0), (80, -80, 0), (80, 80, 0), (-80, 80, 0)], [], [(0, 1, 2, 3)])
    mg = bpy.data.materials.new('preview_ground'); mg.use_nodes = True
    mg.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*lin(0xD8C7A8), 1)
    mg.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .95
    gm.materials.append(mg)
    ground = bpy.data.objects.new('preview_ground', gm); prev.objects.link(ground)
    cd = bpy.data.cameras.new('cam'); cam = bpy.data.objects.new('cam', cd); prev.objects.link(cam); sc.camera = cam
    return cam, ground

def render_preview(cam, name, lo, hi):
    c = (lo + hi) / 2; ext = hi - lo
    R = max(ext.length / 2, .25)
    cam.data.lens = 50; half = math.atan(18 / 50)
    az = math.radians(-32); el = math.radians(16 if name.startswith('house') else 22)
    d = R / math.sin(half) * .98
    if name in ('bunting', 'laundry_line'):
        el = math.radians(8); az = math.radians(-14); d = ext.x / 2 / math.tan(half) * 1.08
    dirv = V3(math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el))
    cam.location = c + dirv * d
    cam.rotation_euler = (-dirv).to_track_quat('-Z', 'Y').to_euler()
    cam.data.clip_end = 500
    sc = bpy.context.scene; sc.render.resolution_x = sc.render.resolution_y = 512
    sc.render.filepath = os.path.join(OUT, name + '.png')
    bpy.ops.render.render(write_still=True)

def place_copy(name, objs_by_model, x, y, rz, col, z=0.):
    root = bpy.data.objects.new('st_' + name, None); col.objects.link(root)
    root.location = (x, y, z); root.rotation_euler = (0, 0, rz)
    for ob in objs_by_model[name]:
        o2 = ob.copy(); col.objects.link(o2); o2.parent = root; o2.matrix_parent_inverse = Matrix.Identity(4)
    return root

def contact_sheet(cam, ground, objs_by_model, widths):
    sc = bpy.context.scene; ground.hide_render = True
    for c in bpy.data.collections:
        if c.name in objs_by_model: c.hide_render = True
    st = bpy.data.collections.new('Street'); sc.collection.children.link(st)
    road, walk = 3.2, 1.6
    def slab(nm, x0, x1, y0, y1, z0, z1, rgb, mat=None):
        me = bpy.data.meshes.new(nm); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
        for v in bm.verts: v.co = V3((x0 + x1) / 2 + v.co.x * (x1 - x0), (y0 + y1) / 2 + v.co.y * (y1 - y0), (z0 + z1) / 2 + v.co.z * (z1 - z0))
        bm.to_mesh(me); bm.free()
        if mat is None:
            mat = bpy.data.materials.new(nm); mat.use_nodes = True
            mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*lin(rgb), 1)
            mat.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .9
        me.materials.append(mat); o = bpy.data.objects.new(nm, me); st.objects.link(o)
    slab('road', -road, road, -10, 90, -.05, 0, 0x8C8780)
    slab('backdrop', -60, 60, -20, 120, -.3, -.06, 0xD8C7A8)
    for s in (-1, 1):
        slab('walk%d' % s, s * road if s > 0 else -road - walk, s * road + walk if s > 0 else -road, -10, 90, 0, .14, 0xD9CDB5)
        slab('curb%d' % s, s * road - .12 if s > 0 else -road, s * road if s > 0 else -road + .12, -10, 90, 0, .16, 0, MATS['stone_dark'])
    left = ['house_a', 'house_c', 'house_b', 'house_e', 'house_d', 'house_f', 'house_c', 'house_a', 'house_b']
    right = ['house_d', 'house_f', 'house_e', 'house_a', 'house_c', 'house_b', 'house_d', 'house_e', 'house_f']
    for side, seq in ((-1, left), (1, right)):
        y = -4.0
        for nm in seq:
            if nm not in objs_by_model: continue
            w = widths[nm]
            x = side * (road + walk)
            place_copy(nm, objs_by_model, x, y + w / 2, PI / 2 if side < 0 else -PI / 2, st)
            y += w
    props = [('lamp_post', -road - .5, 4, 0), ('lamp_post', road + .5, 14, 0), ('palm_tree', road + .8, 5, 0), ('cat_sitting', -road - .6, 9.6, -PI / 2.5),
             ('fruit_stand', -road - .9, 13.5, -PI / 2), ('crate_stack', road + .8, 9.5, PI / 2), ('gas_cylinders', road + .7, 20.5, 0),
             ('car_small', road - 1.2, 26, 0), ('plant_pot_big', -road - .7, 2.2, 0), ('bench', -road - .6, 19, -PI / 2), ('power_pole', road + .45, 31, 0),
             ('dumpster', -road - .7, 28, -PI / 2), ('bike', -road - .5, 22.5, -PI / 2)]
    for nm, x, y, rz in props:
        if nm in objs_by_model: place_copy(nm, objs_by_model, x, y, rz, st)
    for nm, x, y in (('haz_box', -1.9, 8.5), ('haz_rug', 0, 15), ('haz_wall', 1.9, 21), ('haz_stall', -1.9, 27), ('haz_melon', 1.9, 11)):
        if nm in objs_by_model: place_copy(nm, objs_by_model, x, y, 0, st, z=0)
    for k in range(6):
        if 'coin' in objs_by_model: place_copy('coin', objs_by_model, 0, 3 + k * 1.4, 0, st, z=.6)
    if 'bunting' in objs_by_model:
        b = place_copy('bunting', objs_by_model, 0, 12, 0, st, z=7.4); b.scale = (.98, 1, 1)
    if 'laundry_line' in objs_by_model:
        place_copy('laundry_line', objs_by_model, 0, 24, 0, st, z=6.6)
    sc.render.resolution_x, sc.render.resolution_y = 900, 1300
    cam.data.lens = 26
    cam.location = (0, -7.5, 4.6)
    cam.rotation_euler = (V3(0, 16, 1.2) - V3(0, -7.5, 4.6)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(OUT, 'contact_sheet.png')
    bpy.ops.render.render(write_still=True)

# ---------------------------------------------------------------- main
def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'; bpy.context.scene.unit_settings.scale_length = 1.0
    make_materials()
    cam, ground = setup_render()
    names = [n for n in BUILDERS if not ONLY or n in ONLY]
    objs_by_model = {}; widths = {}; roots = {}
    for name in names:
        col, root, front, objs, tris, lo, hi = build_model(name)
        export_fbx(name, root, objs, front)
        ext = hi - lo
        print(f'ENV {name} tris={tris} size={ext.x:.2f}x{ext.y:.2f}x{ext.z:.2f} mats={sorted({m.name for o in objs for m in o.data.materials})}')
        lift = -lo.z + .002 if lo.z < 0 else 0.
        root.location.z = lift; lo2, hi2 = lo + V3(0, 0, lift), hi + V3(0, 0, lift)
        render_preview(cam, name, lo2, hi2)
        root.location.z = 0
        col.hide_render = True
        objs_by_model[name] = objs; widths[name] = ext.x; roots[name] = root
        front.name = 'front_' + name   # Blender needs unique names; the FBX files keep 'front'/'sign_face'
        for o in objs:
            if o.name.startswith('sign_face'): o.name = 'sign_face_' + name
    if os.environ.get('ENV_SHEET', '1') == '1':
        contact_sheet(cam, ground, objs_by_model, widths)
    for i, name in enumerate(names):   # spread the originals out in the .blend
        roots[name].location = ((i % 8) * 14., -30. - (i // 8) * 16., 0)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'env_kit.blend'))
    print('ENV BUILD OK')

main()
