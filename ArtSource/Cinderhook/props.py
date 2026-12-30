"""Create a one-metre jar in Blender for the Local Meshy texture stage."""
import bpy as B, math, pathlib

root=pathlib.Path.home()/'Desktop/Local Meshy/input'

B.ops.wm.read_factory_settings(use_empty=True)
n= 'PitchJar'
scene=B.context.scene
# radial section, from foot to crown
profile=[(0,.24),(.06,.28),(.1,.28),(.13,.262),(.25,.34),(.46,.379),(.48,.396),(.54,.395),(.55,.374),(.625,.35),(.74,.259),(.765,.17),(.85,.142),(.87,.186),(.93,.183),(.94,.113),(1,.122)]
v=[];f=[]
sides=16
for i,(z,r) in enumerate(profile):
 for j in range(sides):
  t=j*math.tau/sides
  v.append((r*math.cos(t),r*math.sin(t),z))
  a=i*sides+j;b=i*sides+(j+1)%sides
  if i:
   f.append((a-sides,b-sides,b,a))

f.extend([tuple(reversed(range(sides))),tuple(range(len(v)-sides,len(v)))])

mesh=B.data.meshes.new(n);mesh.from_pydata(v,[],f);mesh.update()
obj=B.data.objects.new(n,mesh);scene.collection.objects.link(obj);obj.select_set(True);B.context.view_layer.objects.active=obj
B.ops.object.mode_set(mode='EDIT');B.ops.mesh.select_all(action='SELECT');B.ops.uv.smart_project(angle_limit=1.05,island_margin=.008);B.ops.object.mode_set(mode='OBJECT')
B.ops.export_scene.gltf(filepath=str(root/'3d'/(n+'.glb')),export_materials='NONE')

