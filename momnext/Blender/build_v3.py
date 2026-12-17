# Run blender -b -P build_v3.py -- out/v3
from pathlib import Path
here=Path(__file__).resolve().parent
exec((here/'build_characters.py').read_text().split('\nfor k in (sys.argv')[0])
colors={'sami':(0x188244,0x333548,0xb46c42),'zaid':(0xff600c,0x151c46,0x914926),'laith':(0x7723cb,0x462177,0xeab077),'karam':(0x008e9f,0x146b83,0xce8256),'omar':(0xf4a41b,0x17325c,0xeeaf74),'rami':(0x9463d9,0x373342,0xc68a59),'yazan':(0xd4ac78,0x556333,0x914e2a),'lulu':(0xef3475,0xf9eded,0xe8aa74),'noor':(0xffb109,0x203555,0xf4bf8f),'salma':(0xd92039,0xb71f29,0x753517),'dana':(0x238fdd,0x0c2150,0xefb380),'mira':(0x9144b0,0x542873,0xd59568),'jana':(0xfb5740,0x37343a,0xc98753),'tala':(0x4bd4b7,0xc698ef,0xe7a677)}
def build_variant(k):
 base='boy' if list(colors).index(k)<7 else 'girl'
 bpy.ops.wm.open_mainfile(filepath=str(here/'out'/(base+'.blend')))
 arm=bpy.data.objects[base+'_rig']
 top,pants,skin=colors[k];white=0xfff9eb;gold=0xffc314;hair=0x562819 if k in ('tala','omar','dana','jana') else 0x231724
 for key,c in dict(top=top,bottom=pants,shin=pants,sleeve=top,hair=hair,skin=skin,forearm=skin,shoe=gold if k=='dana' else top,bow=gold).items():
  m=bpy.data.materials.get(base+'_'+key)
  if m:m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(*hexc(c),1)
 if base=='girl' and k!='lulu':
  for o in list(bpy.data.objects):
   if o.name.startswith(('girl_pony','bow')) or (k=='mira' and o.name=='girl_hair'):bpy.data.objects.remove(o,do_unlink=True)
 groups={}
 def add(o,c,bone='head'):
  groups.setdefault((c,bone),[]).append(o);return o
 def ball(c,x,y,z,w,d,h,bone='head'):return add(ellipsoid((x,y,z),(w,d,h),16),c,bone)
 def ring(c,x,y,z,r,t):
  bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=t,major_segments=24,minor_segments=8,location=(x,y,z),rotation=(math.pi/2,0,0));add(bpy.context.object,c)
 # Lower and blend the shoulder line into the jersey.
 for v in bpy.data.objects[base+'_body'].data.vertices:
  x,y,z=v.co
  if .66<z<.96 and abs(x)>.062:
   w=max(0,1-abs(z-.89)/.23)*min(1,(abs(x)-.062)/.06)
   v.co.z-=.051*w
   v.co.x*=1-.11*w
 for o in list(bpy.data.objects):
  if o.type=='MESH' and o.vertex_groups.get('mouth'):
   for v in o.data.vertices:
    x,y,z=v.co
    v.co.z+=.019*(x/.045)**2-.006
    v.co.y-=.009
 accent=0x162349 if k in ('omar','yazan','noor','tala') else white
 for s,side in ((1,'.L'),(-1,'.R')):
  foot='foot'+side
  x=.085*s
  ball(white,x,-.049,.017,.068,.126,.019,foot)
  ball(top,x,-.046,.052,.065,.119,.048,foot)
  for j in range(3):ball(accent,x,-.102+j*.024,.095+j*.003,.036,.006,.006,foot)
  ball(skin,.26*s,-.024,.477,.045,.037,.056,'hand'+side)
  ball(skin,.237*s,-.049,.493,.02,.02,.026,'hand'+side)
  ball(top,.131*s,0,.798,.077,.073,.071,'chest')
  ball(accent,.243*s,-.006,.554,.044,.043,.018,'forearm'+side).rotation_euler.y=-s*.16
  if k!='mira':
   ball(skin,.17*s,-.007,1.115,.032,.026,.047)
 if k in ('omar','noor','yazan','karam','jana','tala','lulu','salma','zaid'):
  for j in range(9):
   a=(j-4)*.365
   r=.054+.009*math.cos(j*3)
   z=1.252+.024*math.sin(2*a)+(.043 if k in ('zaid','salma') else 0)
   ball(hair,.154*math.sin(a),-.142*math.cos(a),z,r,.049,r*1.15).rotation_euler.y=a*.58
  if k in ('omar','yazan','noor'):
   for j in range(12):
    a=j*.524
    ball(hair,.117*math.sin(a),.113*math.cos(a),1.305+.012*math.sin(j*4),.07,.068,.067)
 if k in ('sami','rami','dana'):
  ball(accent,0,-.199,1.268,.045,.009,.034)
  ball(top,0,-.208,1.268,.022,.005,.017)
 # Emblems, with matching graphics visible from chase camera.
 for sign in (-1,1):
  if sign==1 and k in ('omar','tala','jana','zaid','laith','salma','karam','mira'):continue
  ball(accent,0,sign*.106,.72,.076,.016,.078,'chest')
  pts=[(.013,.061),(-.044,-.002),(-.009,-.002),(-.018,-.059),(.045,.012),(.007,.012)]
  if k in ('lulu','noor','mira','jana','rami','omar','dana'):
   pts=[(math.sin(j*math.pi/5)*r,math.cos(j*math.pi/5)*r) for j,r in enumerate([.062,.028]*5)]
  mesh=bpy.data.meshes.new('Team')
  mesh.from_pydata([(x,sign*.123,.72+z) for x,z in pts],[],[list(range(len(pts)))[::(sign if len(pts)==10 else -sign)]])
  mesh.update()
  ob=bpy.data.objects.new('Badge',mesh);bpy.context.collection.objects.link(ob);add(ob,top,'chest')
 if k in ('noor','yazan'):
  c=gold if k=='noor' else 0x302337
  for s in [-1,1]:ring(c,.07*s,-.187,1.148,.057,.008);add(capsule((s*.127,-.187,1.15),(s*.178,0,1.14),.006),c)
  add(capsule((-.016,-.185,1.15),(.016,-.185,1.15),.006),c)
 if k in ('sami','rami','dana'):
  ball(top,0,.005,1.257,.21,.21,.125)
  if k=='sami':ball(top,0,.175,1.231,.157,.14,.018)
  if k=='dana':ball(top,0,0,1.241,.255,.255,.024)
  if k=='rami':
   for x in [-.08,0,.08]:ball(0xafff18,x,.197,1.268,.022,.017,.046)
 if k in ('zaid','salma'):
  ball(top,0,0,1.234,.201,.206,.038)
  for s in [-1,1]:ball(top,s*.046,.192,1.173,.028,.021,.09).rotation_euler.y=-s*.55
 if k=='salma':ball(hair,0,.09,1.34,.136,.129,.12)
 if k=='laith':
  for i in range(-2,3):
   bpy.ops.mesh.primitive_cone_add(vertices=12,radius1=.066,radius2=.008,depth=.165,location=(i*.067,0,1.34-.016*i*i),rotation=(-.3,i*.28,0));add(bpy.context.object,hair)
 if k=='karam':
  for s in [-1,1]:
   ball(0x193443,s*.182,0,1.146,.056,.074,.09);ball(0x12e2da,s*.22,0,1.146,.03,.061,.07)
  ring(top,0,.011,1.158,.197,.013)
 if k=='mira':
  add(hair_cap(.97,.175,1.42,.04,.038),0xc88bea)
  ball(0xc88bea,0,.075,1.078,.212,.155,.224)
  ball(0xc88bea,0,0,.953,.21,.151,.092)
 if k=='jana':
  for i in range(9):ball(hair,.016*(-1)**i,.207,1.17-.062*i,.069-.003*i,.06,.067,'chest' if i>4 else 'head')
  ball(top,0,.207,.675,.046,.056,.025,'chest')
 if k in ('tala','omar'):
  ball(0x0d8294 if k=='tala' else 0xae211a,0,.115,.735,.145,.084,.167,'chest')
  if k=='omar':ball(gold,0,.193,.749,.078,.015,.093,'chest')
  else:
   for s in [-1,1]:
    ball(hair,.135*s,.081,1.292,.09,.093,.092);ball(top,.142*s,.144,1.25,.068,.034,.036)
    for i in range(3):ball(white,s*(.115+i*.027),.169,.79+i*.038,.028,.021,.101,'chest').rotation_euler.y=s*.77
 if k=='yazan':
  add(capsule((-.12,-.083,.862),(.12,-.112,.571),.016),0x683d23,'chest')
  ball(gold,.12,-.11,.566,.064,.028,.064,'hips')
 if k in ('zaid','laith','salma','karam','mira'):
  for s in [-1,1]:add(capsule((0,.106,.727),(.075*s,.099,.727+(.066 if k=='zaid' else -.066)),.013),white,'chest')
 for (c,b),parts in groups.items():
  o=join_into(parts,k+'_'+b);o.data.materials.append(mat(k+'_%06x'%c,hexc(c)));rigid(o,arm,b)
 bpy.context.view_layer.update()
 bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,k+'.blend'),compress=True)
 bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,k+'.fbx'),use_selection=False,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=True,bake_anim_use_all_actions=False)
 print('BUILT',k,flush=True)
for k in colors:build_variant(k)
