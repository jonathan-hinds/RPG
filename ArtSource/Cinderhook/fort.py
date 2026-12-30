"""Cinderhook • Blender 5.1. Run in project root after the Local Meshy 03 pass."""
import bpy as B, pathlib, random as r, math
from math import sin,cos,pi
from mathutils import Vector as V, Euler
P=pathlib.Path.cwd()
out=P/'Assets/Experimental_ClassicInspiredWorld/Cinderhook'
src=P/'ArtSource/Cinderhook'
B.ops.wm.read_factory_settings(use_empty=True)
B.context.preferences.filepaths.save_version=0
scene=B.context.scene
r.seed(980)
# The same source bitmaps are shared with HouseTest and HouseTwoStory in Highlands.
house=P/'Assets/House'
surfaces={key:house/('ChatGPT Image Jul 23, 2026, '+time+' PM.png') for key,time in
 [('Stone','10_09_45'),('Wood','10_07_47'),('Clay','10_32_28'),('Roof','06_18_17')]}
def material(n):
 m=B.data.materials.new(n);m.use_nodes=True
 tree=m.node_tree
 bs=tree.nodes.get("Principled BSDF");bs.inputs['Roughness'].default_value=.88
 tex=tree.nodes.new('ShaderNodeTexImage');tex.image=B.data.images.load(str(surfaces.get(n,out/(n+'.png'))))
 if n=='Roof':
  mapping=tree.nodes.new('ShaderNodeMapping')
  mapping.inputs['Scale'].default_value=(.4,.4,1)
  tree.links.new(tree.nodes.new('ShaderNodeTexCoord').outputs['UV'], mapping.inputs[0]);tree.links.new(mapping.outputs[0],tex.inputs[0])
 tree.links.new(tex.outputs[0],bs.inputs[0]);return m
mats=[material(n) for n in ['Quarry','Stone','Roof','Clay','Wood','Iron','Cloth']]
assets={}
far=False
def start(n):
 global name,verts,faces,uvs,slots
 r.seed("Cinderhook"+n);name=n;verts=[];faces=[];uvs=[];slots=[]
def face(idx,uv,slot=0):
 faces.append(idx);uvs.extend([(u*2.5,v*2.5) for u,v in uv] if slot==2 else uv);slots.append(slot)
# Physical repeats follow the measured UV density of the two original houses.
def block(x,y,z,w,d,h,kind='stone',rot=(0,0,0),cut=None):
 if far and (kind=='iron' and min(w,d,h)<.35 or max(w,d,h)<.58):return
 q=Euler(rot).to_matrix()
 a,b,c=w/2,d/2,h/2
 k=min(a,b,c)*.22
 k=min(k,.066 if kind=='stone' else .055) if cut is None else cut
 base=len(verts);local=[]
 for zz,m in [(-c,k),(-c+k,0),(c-k,0),(c,k)]:
  for sx,sy in [(-1,-1),(1,-1),(1,1),(-1,1)]:
   p=V(((a-m)*sx,(b-m)*sy,zz))
   if kind=='stone':p+=V([r.uniform(-k*.33,k*.33) for _ in range(3)])
   local.append(p);verts.append(q@p+V((x,y,z)))
 slot={'stone':0,'wood':4,'iron':5,'wall':1,'tile':2,'plaster':3,'rough':1}[kind]
 def panel(ix,axes):
  ax,ay=axes
  dims=(w,d,h)
  flip=r.choice([-1,1])
  # Resolve the local face frame even on angled bevels. Do not normalise by face dimensions.
  tangent=local[ix[1]]-local[ix[0]]
  if abs(tangent[ax])<.001:tangent=local[ix[-1]]-local[ix[0]]
  tangent.normalize()
  if tangent[ax]<0:tangent.negate()
  normal=(local[ix[1]]-local[ix[0]]).cross(local[ix[-1]]-local[ix[0]]).normalized()
  across=normal.cross(tangent).normalized()
  if across[ay]<0:across.negate()
  def uv(p):
   u,v=p.dot(tangent),p.dot(across)
   if kind=='wood':
    if dims[ax]>dims[ay]:u,v=v,u
    return (u/3.60+.27*sin(x*8.7+y*4.1),v/3.60+.5*cos(z*3.2+x))
   if kind=='iron':return (u/1.80,v/.90)
   if kind=='stone':return (u/3.35+.46*sin(x+z*4.6),v/3.35+.45*cos(3.7*y+z))
   if kind=='tile':return (u/9.15,v/9.15)
   span=3.45 if kind=='plaster' else 3.55
   return ((u+(x,y,z)[ax])/span,(v+(x,y,z)[ay])/span)
  face([base+i for i in ix],[uv(local[i]) for i in ix],slot)
 # Keep the same seed regardless of stripping hidden geometry.
 # Plain hardware, step blocks and foundation footings only require six faces.
 simple=far or kind!='stone' or z<-.6 or (name=='SignalWatch' and h<.65)
 if simple:
  for i in range(4,12):
   local[i].z=(-c if i<8 else c)
   verts[base+i]=q@local[i]+V((x,y,z))
  for i in range(4):
   j=(i+1)%4
   panel([4+i,4+j,8+j,8+i],(i%2,2))
  panel([7,6,5,4],(0,1));panel([8,9,10,11],(0,1))
  for _ in range(8):r.choice([-1,1])
  return
 for j in range(3):
  for i in range(4):
   a1=j*4+i;b1=j*4+(i+1)%4
   panel([a1,b1,b1+4,a1+4],(i%2,2))
 panel([3,2,1,0],(0,1));panel([12,13,14,15],(0,1))
def beam(p,t,size,kind='wood'):
 a=V(p);b=V(t);v=b-a
 block(*((a+b)*.5),size,size,v.length,kind,v.to_track_quat('Z','Y').to_euler())
def flag(x,y,z,w=2.4):
 if far:
  a=len(verts)
  verts.extend([(x-w/2,y,z-1.74*w),(x+w/2,y,z-1.9*w),(x+w/2,y,z),(x-w/2,y,z)])
  face(list(range(a,a+4)),[(0,0),(1,0),(1,1),(0,1)],6)
  return
 base=len(verts)
 for j in range(13):
  for i in range(9):
   u=i/8;v=j/12
   hem=[1,.78,.39,.74,1,.44,.17,.8,.64][i]+(.08*r.random() if j==12 else 0)
   verts.append((x+w*(u-.5)+.14*v*v,y+.11*sin(u*9+v*4)-.22*v*v,z-2*w*(v-.36*v**10*(1.2-hem))))
   if i and j:
    k=base+j*9+i
    face([k-9,k-10,k-1,k],[(u,1-v+1/12),(u-1/8,1-v+1/12),(u-1/8,1-v),(u,1-v)],6)
 block(x,y,z,w+.75,.22,.23,'wood')
def end():
 mesh=B.data.meshes.new(name);indices=sorted({v for f in faces for v in f})
 ids={i:j for j,i in enumerate(indices)}
 mesh.from_pydata([verts[i] for i in indices],[],[[ids[i] for i in f] for f in faces]);mesh.update()
 obj=B.data.objects.new(name,mesh);scene.collection.objects.link(obj)
 uv=mesh.uv_layers.new();uv.data.foreach_set('uv',[f for p in uvs for f in p])
 used=sorted(set(slots))
 for i in used:mesh.materials.append(mats[i])
 mesh.polygons.foreach_set('material_index',[used.index(i) for i in slots])
 assets[name]=obj
def course(x,y,z,L,D,H=.97,count=0,side=False):
 if name in ('CustomsRuin','Breach') and z>=0:
  block(x,y,z,D if side else L,L if side else D,H,'wall')
  if not far and z>1 and side and z>3:
   block(x,y-L/2+.41,z,D+.09,.96,H)
  return
 if far or z<0:
  block(x,y,z,D if side else L,L if side else D,H,'wall' if z<0 or name in ('CustomsRuin','Breach') else 'stone')
  return
 count=count or max(1,round(L/2.35))
 left=-L/2
 for i in range(count):
  right=-L/2+(i+1)*L/count+(r.uniform(-.39,.39) if i<count-1 else 0)
  u=(right+left)/2;w=right-left+.018;d=D+r.uniform(-.06,.06)
  if side:block(x,y+u,z,d,w,H)
  else:block(x+u,y,z,w,d,H)
  left=right
def post(x,y,z,h,s=.62):
 block(x,y,z+h/2,s,s,h,'wood')
 for dz in [.58,h-.57]:
  block(x,y,z+dz,s+.12,s+.12,.24,'iron')
  for sign in [-1,1]:block(x,y+sign*(s*.5+.067),z+dz,.117,.06,.117,'iron',(0,pi/4,0))
def arch(x,y,z,rx,rz,t,d,n):
 # Radial voussoirs with deep extrados. Keystones extend below the ring.
 for i in range(n):
  a=pi*(i+.5)/n
  dl=math.hypot(rx*sin(a),rz*cos(a))
  width=(dl+t*.87)*pi/n
  block(x+(rx+t/2)*cos(a),y,z+(rz+t/2)*sin(a),width,d+(.3 if i==n//2 else 0),t*(1.38 if i==n//2 else 1.06),'stone',(0,math.atan2(rz*cos(a),rx*sin(a)),0))
def coping(x,y,z,L):
 course(x,y,z,L,3.06,.55)
 for i in range(round(L/3)):
  if r.Random(300+i).random()<.17:continue
  pos=x-L/2+1.45+3*i
  block(pos,y,z+.85,1.56,2.45,1.31)
  block(pos,y,z+1.65,1.77,2.7,.39)
def skirt(x,y,h):
 for s in [-1,1]:
  post(x,y+s*1.5,-5,h+5.65,.78)
  beam((x,y+s*3.15,-.46),(x,y+s*1.58,h*.7),.65)
  block(x,y+s*2.89,-2.1,1.39,1.75,5.94,"wall")
def roof(cx,cy,eave,w,d,rise,broken=False):
 # Curved eaves, tapered ridge and upturned ends. Give the shingles a consistent pitch.
 def point(s,i,j):
  x=j/6-1;f=i/4
  a=w*.5+1.58-.79*f
  return (cx+x*a,cy+s*(d*.5+1.36)*(1-f),eave-.5+rise*(.5*f+.5*f*f)+(.43+.48*f)*x**4)
 for s in [-1,1]:
  path=[0.]
  for i in range(4):path.append(path[-1]+(V(point(s,i+1,6))-V(point(s,i,6))).length)
  for i in range(4):
   for j in range(12):
    if broken and s<0 and j<3+i:continue
    k=len(verts)
    coords=[(i,j),(i,j+1),(i+1,j+1),(i+1,j)]
    verts.extend(point(s,u,v) for u,v in coords)
    inds=list(range(k,k+4));uv=[(point(s,u,v)[0]/9.15,path[u]/9.15) for u,v in coords]
    if s>0:inds.reverse();uv.reverse()
    face(inds,uv,2)
    verts.extend((a,b,c-.13) for a,b,c in verts[k:k+4])
    face([idx+4 for idx in inds[::-1]],[(v*2.54,u*2.54) for u,v in uv[::-1]],4)
    if i==0 or (broken and s<0 and j==3+i):
     for i1,i2 in [(0,1)] if i==0 else [(3,0)]:
      face([k+i1,k+i1+4,k+i2+4,k+i2],[(.036,0),(0,0),(0,(V(verts[k+i2])-V(verts[k+i1])).length/3.6),(.036,(V(verts[k+i2])-V(verts[k+i1])).length/3.6)],4)
  for j in [0,12]:
   if broken and s<0 and j==0:continue
   for i in range(4):beam(point(s,i,j),point(s,i+1,j),.46)
  for j in range(0,12,2):
   if broken and s<0 and j<3:continue
   beam(point(s,0,j),point(s,0,j+2),.44)
 for j in range(0,12,2):beam(point(1,4,j),point(1,4,j+2),.57)
 for j in [0,12]:
  p=V(point(1,4,j))
  beam(p-V((0,0,.65)),p+V(((-1 if j==0 else 1)*.48,0,1.11)),.42)
  block(*p,.69,.7,.5,'iron')
def window(x,y,z):
 # Recessed, cross-barred shutters under oversized sills
 block(x,y,z,1.95,.21,2.49,'iron')
 for s in [-1,1]:
  block(x+1.18*s,y-.09,z,.29,.34,2.7,'wood')
  block(x,y-.13,z+s*1.29,2.95,.53,.32,'stone')
 for a in [-.59,0,.59]:block(x+a,y-.18,z,.105,.18,2.42,'wood')
 block(x,y-.17,z-.09,2.55,.19,.19,'wood')
def kiln(x,y,z):
 block(x,y,z,1.65,1.86,6,'wall')
 block(x,y,z+2.72,2.16,2.33,.52)
 block(x,y,z+3.26,1.73,1.92,.65,'wall')
 block(x,y,z+3.61,2.07,2.24,.29)
 block(x,y,z+3.77,1.56,1.67,.07,'iron')
def houses():
 # Two open ends support through traffic. Old limewash above a heavy stone plinth.
 for long in [False,True]:
  start('Bunkhouse' if long else 'Smokery')
  w=19 if long else 13;d=11 if long else 9
  a=w/2;b=d/2;top=9.25 if long else 6.43
  for s in [-1,1]:
   for xx in [-1,1]:
    x=xx*(a+2.28)*.5
    block(x,s*b,-.97,a-2.28,1.04,5.36,'wall')
    block(x,s*b,3.69,a-2.28,.81,4.06,'plaster')
    block(x,s*b,1.54,a-2.12,1.14,.31)
    post(xx*(a-.18),s*b,-.7,top+1,.73)
    post(xx*2.47,s*b,-.66,6.25,.67)
    beam((xx*2.45,s*(b+.39),3.32),(xx*4.36,s*(b+.39),5.2),.39)
   block(0,s*b,5.42,w+1.6,1.06,.7,'wood')
   if long:
    block(0,s*b,7.28,w+.78,1.05,3.24,'plaster')
    for x in [-a,0,a]:block(x,s*(b+.48),7.12,.65,.54,3.66,'wood')
    for x in [-a+1.6,a-1.6]:beam((x,s*b,3.79),(x,s*(b+1.18),5.82),.5)
   else:block(0,s*b,5.94,w,.77,.69,'plaster')
   block(s*a,0,-.86,1.13,d,5.34,'wall')
   block(s*a,0,(top+1.54)/2,.82,d,top-1.47,'plaster')
   block(s*a,0,1.58,1.2,d+.31,.32)
   block(s*(a+.36),0,top+.05,.7,d+.68,.98,'wood')
   for sy in [-1,1]:
    beam((s*(a+.48),0,top+3.79),(s*(a+.48),sy*b,top-.28),.45)
    beam((s*(a+.5),0,top-.37),(s*(a+.5),sy*(b-.23),1.68),.39)
   post(s*(a+.45),0,-.53,top+4.48,.59)
   base=len(verts)
   verts.extend([(s*a,-b,top+.43),(s*a,b,top+.43),(s*a,0,top+4.65)])
   face([base,base+1,base+2],[(-b/3.45,0),(b/3.45,0),(0,4.22/3.45)],3)
   verts.extend([(x-.14*s,y,z) for x,y,z in verts[base:base+3]])
   face([base+5,base+4,base+3],[(0,4.22/3.45),(b/3.45,0),(-b/3.45,0)],3)
  if long:
   for x in [-6.83,-3.28,3.28,6.83]:window(x,-b-.6,7.4)
   for x in [-6.54,6.54]:window(x,-b-.45,3.43)
  else:
   for x in [-4.39,4.39]:window(x,-b-.45,3.47)
  roof(0,0,top,w,d,5.3)
  kiln(a-2.2,1.14,top+3.28)
  # Front loading apron with a sagging shed roof.
  for s in [-1,1]:
   post(s*3.74,-b-3.95,-.64,5.53)
   beam((s*3.74,-b-3.95,3.12),(s*3.74,-b-1.68,4.82),.36)
   beam((s*4.18,-b-4.51,4.4),(s*4.18,-b,5.49),.44)
  block(0,-b-2.26,5.07,8.38,4.69,.25,'tile',(.238,0,0))
  block(0,-b-4.39,4.29,9.04,.47,.49,'wood')
  end()
 start('DryingShed')
 for x in [-7,0,7]:
  for y in [-3.24,3.24]:
   post(x,y,-1,6.15)
   block(x,y,-.4,1.12,1.12,2.38,'wall')
   for s in [-1,1]:
    if abs(x+s*1.9)<8:beam((x,y,3.05),(x+s*1.89,y,4.85),.39)
  block(x,0,4.89,.56,7.46,.54,'wood')
  for s in [-1,1]:beam((x,3.8*s,4.77),(x,0,7.92),.42)
 for s in [-1,1]:
  block(0,s*3.24,4.88,15,.55,.6,'wood')
  block(7*s,0,-.68,1,6.49,3.51,'wall')
  block(7*s,0,1.28,1.23,6.51,.43)
  for d in [-1,1]:beam((7*s,3*d,1.44),(7*s,-3*d,4.78),.27)
 roof(0,0,5.12,14.1,6.5,3.45)
 end()
houses()


for damaged in [False,True]:
 start('Breach' if damaged else 'Curtain')
 # A continuous buried fieldstone foot runs below the changing grade.
 block(0,0,-5,20,2.96,11,'wall')
 if not damaged:
  block(0,0,4.16,20,2.57,7.95,'wall')
  block(0,0,.34,20,3.07,2.87,'rough')
  for s in [-1,1]:
   for x in [-7,0,7]:
    block(x,s*1.61,2,1.45,1.37,13,'wall',(-s*.048,0,0))
    block(x,s*1.6,7.62,1.82,1.6,.72)
    block(x,s*2.04,-1.45,2.05,1.9,7,'rough')
 for i in range(0,8 if damaged else 0):
  L=20 if not damaged or i<1 else 20-i*2.44
  course((L-20)/2,0,i+.5,L,2.54,1.036,max(1,round(L/2.4)+i%2))
 if not damaged:
  coping(0,0,8.18,20)
  for s in [-1,1]:
   for z in [1.65,6.83]:block(0,1.32*s,z,19.98,.38,.46,'wood')
   for x in [-6.5,0,6.5]:
    beam((x-2.8,s*1.39,1.63),(x+2.8,s*1.39,6.92),.35)
  for x in [-9,-3,3,9]:skirt(x,0,7.45)
 else:
  skirt(-8,0,7.65);skirt(-2,0,4)
  beam((-9,-1.5,6.98),(6,-1.73,.24),.5)
  for i in range(13):block(r.uniform(2,10),r.uniform(-3,3),r.uniform(-.2,.5),r.uniform(.8,2.6),1.3,1.2,rot=tuple(r.random() for _ in range(3)))
 end()
start('Tollgate')
for s in [-1,1]:
 block(s*8,0,1.47,7.25,6.39,18.98,'wall')
 block(s*8,0,-1.4,7.98,7.18,6.02,'rough')
 for i in [0,7,10]:
  if i in (0,7,10):course(s*8,0,i+.65,7.97,7.15,.68)
 coping(s*8,0,11.23,7.6)
 for x in [5.5,10.55]:skirt(s*x,1.94,10)
 for dx in [-2.81,2.81]:
  post(8*s+dx,-3.4,-1,12.8,.69)
  beam((8*s+dx,-3.68,6.4),(8*s+dx*.43,-4.6,8.4),.46)
 flag(8*s,-3.93,10,2.9)
 for i in range(5):block(4.34*s,0,i+.45,.97,6.82,.94)
arch(0,0,4.5,3.9,3.4,1.22,6.47,15)
for sign in [-1,1]:
 block(sign*3.98,0,7.72,2.6,5.97,2.31)
 block(sign*2.47,0,8.33,1.39,5.97,1.1)
for i in range(2):course(0,0,9.18+i*.86,9.3,5.84,.95)
for s in [-1,1]:
 block(0,s*3.02,9.86,12,.69,.71,'wood')
 for x in range(-5,6,2):block(x,s*3.12,10.59,.52,1.55,1.6,'wood')
# Guard gallery over the passage
for sign in [-1,1]:
 for x in [-4.83,-1.7,1.7,4.83]:post(x,sign*2.7,10,3.76,.42)
 block(0,sign*2.7,13.22,11,.53,.68,"wood")
block(0,-2.8,11.14,10.4,.45,1.48,'wood')
roof(0,0,13.27,10.3,5.1,3.5)
for i in range(-4,5):
 block(i*.8,-2.4,7.7,.33,.38,2.9+r.random()*.85,'iron')
end()
start('SignalWatch')
# A solid stone base supports the open, shattered lookout. Five metres of clear stair.
block(0,0,2.5,13.24,13.24,17.04,'wall')
block(0,0,-2.1,14.34,14.34,7.44,'rough')
for i in [1,6,10]:
 for s in [-1,1]:
  course(0,5.6*s,i+.53,14.15,2.84,.69)
  course(5.6*s,0,i+.53,9.2,2.82,.69,side=True)
for x in [-6.35,6.35]:
 for y in [-6.35,6.35]:
  block(x,y,3,1.62,1.62,16,'rough')
  block(x,y,10.78,2.09,2.09,1.23)
for s in [-1,1]:
 for j in [-1,1]:
  beam((s*6.83,j*4.96,2.03),(s*6.83,0,6.55),.44)
  beam((s*6.8,j*5.06,7.1),(s*7.44,j*1.45,10.82),.47)
for i in range(6):course(0,-5.25+i*2.1,11.19,13.25,2.15,.52,6)
for s in [-1,1]:
 for x in [-5,5]:post(x,6.72*s,-.56,12.88,.86)
 for y in [-5,5]:post(s*6.72,y,-.56,12.88,.86)
 for z in [2.3,8.8]:block(s*6.65,0,z,.43,12.8,.54,'wood')
 for j in range(5):
  L=12.9-j*(1 if s<0 else 2.1)
  course(5.86*s,(12.9-L)*.5,11.94+j,L,1.6,1.04,side=True)
  if j<2:
   if s==1:course(0,5.87,11.94+j,10.3,1.65,1.04)
  else:course(s*3.18,5.87,11.94+j,4.05,1.65,1.04)
 for j in range(3 if s<0 else 2):block(s*5.8,5.36-2.83*j,16.91 if j==0 else 16.63,1.72,1.56,1.78-j*.33)
 block(s*4.72,-5.95,12.12,3.55,1.5,1.46)
 flag(s*4.58,-7.32,11.3,2.18)
arch(0,5.87,16.38,1.15,1.25,.71,1.8,7)
for s in [-1,1]:
 post(s*4.76,5.64,11.2,9.04)
 beam((s*4.76,5.64,15.3),(s*1.45,5.64,18.35),.45)
block(0,5.64,18.34,11.8,.69,.74,'wood')
flag(0,6.98,18.0,3.85)
# A half-roof survived above the observation slit.
for x in [-4.82,4.82]:
 post(x,1.06,11.13,9.31,.54)
 beam((x,1,16.3),(x,4.65,18.55),.44)
for yy in [1.06,5.64]:block(0,yy,19.26,12,.64,.62,"wood")
roof(0,3.3,18.65,11.2,5.93,4.2,True)
# pitch 0.55, wide battered stringers
if far:block(0,-17.03,5.42,5.6,24,.57,rot=(.497,0,0))
for i in range(0 if far else 48):
 y=-27.6+(i+.5)*.44
 block(0,y,(i+1)*11.45/48-.285,5.63,.48,.57,'stone',cut=.027)
for s in [-1,1]:
 for i in range(6):
  y=-27.6+(i+.5)*3.52;z=(i+.5)*11.45/6
  block(2.92*s,y,z-.26,.82,4.03,.95,'wood',(.497,0,0))
  if i>0:post(2.92*s,y,-1,z+2.1,.59)
 beam((2.92*s,-27.5,.84),(2.92*s,-6.4,12.3),.28)
end()
start('Spillway')
# 44 m cut. Single open span leaves the water clear from end to end.
arch(0,0,-10.4,16.5,8.54,1.51,8.7,35)
for s in [-1,1]:
 for j in range(10):
  a=j*1.55+.775
  low=-10.4+8.92*math.sqrt(1-(a/16.8)**2)
  block(s*a,0,(low-.27)/2,1.6,7.77,-low-.27)
 block(s*19.11,0,-11.78,5.88,8.43,23.59,'wall')
 block(s*19.11,0,-8.84,6.56,9,1.03,'rough')
 for y in [-3.89,3.89]:block(s*17.62,y,-12.81,2.3,2.45,22.12,'wall')
 for y in [-4,4]:
  post(s*16.86,y,-11.4,12.84,.67)
  beam((s*17,y,-6.1),(s*12,y,-.55),.55)
for i in range(20):
 course(-20.9+2.2*i,0,-.34,8.42,2.23,.66,4,True)
 for s in [-1,1]:
  if i in ([7,8,9,10] if s==-1 else [14,15]):continue
  block(-20.9+2.2*i,3.92*s,.41,2.21,.74,1)
  if i%4==0:block(-20.9+2.2*i,3.92*s,1.02,.99,1,.74)
end()
start('CustomsRuin')
for s in [-1,1]:
 for j in range(-3,7):
  L=16 if s==1 else max(2,14-j*1.89)
  course(s*10,(16-L)*.5,j+.51,L,1.67,1.04,side=True)
  course(s*7,7.2,j+.51,6.1,1.69,1.04)
  if j<4:course(7*s,-7.23,j+.5,6.27,1.69,1.04)
 for y in [-7.24,7.24]:post(4.1*s,y,-.52,7.2,.66)
 post(s*9,6.6,-.52,10.1,.71)
 beam((s*9,6.64,7.25),(0,6.64,11.83),.63)
 for i in range(7):
  y=7.34-i*1.11
  if i<3 or s==1:
   beam((s*10.8,y,6.4),(s*r.uniform(1,6),y,11-i*.14),.38)
 for j in range(4):
  for i in range(3 if s==1 else 1):
   block(s*(10.1-i*1.52),6.9-j*1.38,7.08+.78*i,1.91,1.43,.19,'tile',(0,s*.47,0))
block(0,6.63,7.37,20,.72,.73,'wood')
arch(0,7.27,3.72,3.7,2.4,.95,1.8,13)
block(0,-7.29,5.68,19.61,.8,.82,'wood')
flag(6.79,-8.32,5.88,2.45)
for i in range(16):block(r.uniform(-11,-7),r.uniform(-6,1),r.uniform(-.17,.68),2,1.12,.93,rot=tuple(r.random() for _ in range(3)))
end()
start('FallenPier')
for j in range(3):
 for i in range(3-j):block(-3+i*2.34+j*.72,0,.31+j*.93,2.36,2.6,1.03,rot=(0,.05,.05))
r.seed(7983)
for i in range(9 if far else 23):
 t=r.uniform(-pi,pi);l=r.uniform(.88,1.93)
 block(4.67*cos(t),2.6*sin(t),r.uniform(-.38,.12),l,l*.71,l*.82,rot=tuple(r.random()*2 for _ in range(3)))
beam((-4.5,-1.2,2.33),(3.3,-1.15,.09),.54)
end()
for n in ['PitchJar']:
 path=src

 B.ops.import_scene.gltf(filepath=str(path/'HollowTar.glb'))
 obj=next(o for o in B.context.selected_objects if o.type=='MESH')
 obj.name=n;obj.data.materials.clear();obj.data.materials.append(material(n));assets[n]=obj
for n,o in assets.items():
 B.ops.object.select_all(action='DESELECT');o.select_set(True);B.context.view_layer.objects.active=o
 B.ops.export_scene.fbx(filepath=str(out/(n+'.fbx')),use_selection=True,bake_space_transform=True,axis_forward='-Z',axis_up='Y',path_mode='STRIP',bake_anim=False)
 o.hide_render=True
scene.world=B.data.worlds.new("Dusk");scene.world.color=(.49,.46,.48)
B.ops.object.camera_add();c=scene.camera=B.context.object;c.data.type='ORTHO';c.data.clip_end=2000
for pos,power,tint in [((-4,-6,8),3.05,(1,.81,.62)),((2,4,5),2.15,(1,.91,.81))]:
 B.ops.object.light_add(type='SUN',location=pos);l=B.context.object;l.data.energy=power;l.data.color=tint;l.data.angle=.16
 l.rotation_euler=(-l.location).to_track_quat('-Z','Y').to_euler()
scene.render.engine='CYCLES';scene.cycles.samples=6;scene.cycles.max_bounces=3;scene.render.resolution_x=1000;scene.render.resolution_y=800
scene.view_settings.look='AgX - Medium High Contrast'
B.ops.mesh.primitive_plane_add(size=600);floor=B.context.object
ground=B.data.materials.new('Basalt');ground.diffuse_color=(.125,.098,.084,1);floor.data.materials.append(ground)
for n,o in assets.items():
 o.hide_render=False
 floor.location.z={'Spillway':-11.77,'SignalWatch':-.025}.get(n,0)-.008
 center=sum((V(x) for x in o.bound_box),V())/8
 angle=V((.54,-1,.47)) if n!='SignalWatch' else V((.87,-.83,.53))
 c.rotation_euler=(-angle).to_track_quat('-Z','Y').to_euler()
 c.location=center+angle*55;B.context.view_layer.update()
 points=[c.matrix_world.inverted()@(o.matrix_world@v.co) for v in o.data.vertices if v.co.z>=floor.location.z-.12]
 for axis in [0,1]:
  lo,hi=min(p[axis] for p in points),max(p[axis] for p in points)
  c.location+=c.rotation_euler.to_matrix().col[axis]*((hi+lo)/2)
  span=(hi-lo)*(1.25 if axis else 1)*1.14
  c.data.ortho_scale=max(c.data.ortho_scale if axis else 0,span)
 scene.render.filepath=str(P/'Docs/Cinderhook'/(n+'.png'));B.ops.render.render(write_still=True)
 o.hide_render=True
B.data.objects.remove(floor,do_unlink=True)
for i,o in enumerate(assets.values()):o.hide_render=False;o.location.x+=i*48
B.ops.file.pack_all()
B.ops.wm.save_as_mainfile(filepath=str(src/'Hollow.blend'))
