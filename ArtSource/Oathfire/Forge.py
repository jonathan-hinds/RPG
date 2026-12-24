"""Blender 5.1, from the repository root after Post.py."""
import bpy
from math import sin, cos, pi
from mathutils import Vector, Euler
from pathlib import Path
root = Path.cwd()
out = root/"Assets/_Project/Art/Oathfire"
bpy.ops.wm.read_factory_settings(use_empty=True)
verts, faces, coords = [], [], []
def vertex(v):
    verts.append(tuple(v))
    return len(verts)-1

def face(f,t,uv=None):
    faces.append(f)
    if uv is None:
        uv = [(0,0),(1,0),(1,1),(0,1)] if len(f)==4 else [(.5+.46*cos(2*pi*i/len(f)), .5+.46*sin(2*pi*i/len(f))) for i in range(len(f))]
    if t=='flag':
        coords.append([(.504+.492*u,.495-.491*v) for u,v in uv])
    else:
        coords.append([((t%4+.025+.95*u)/4,1-(t//4+.025+.95*v)/4) for u,v in uv])

def box(c, dims, t, rot=(0,0,0)):
    a,b,h = (x*.5 for x in dims)
    m = Euler(rot).to_matrix()
    vs = [vertex(Vector(c)+m@Vector((x,y,z))) for z in [-h,h] for x,y in [(-a,-b),(a,-b),(a,b),(-a,b)]]
    for j in range(4):
        k=(j+1)%4
        f=[vs[j],vs[k],vs[k+4],vs[j+4]]
        if h>max(a,b): f=f[1:]+f[:1]
        face(f,t)
    face(vs[:4][::-1],t)
    face(vs[4:],t)

def tube(points, radii, t, n=8, closed=False):
    path=list(map(Vector,points))
    rings=[]
    for j,p in enumerate(path):
        tangent=(path[(j+1)%len(path) if closed else min(j+1,len(path)-1)]-path[j-1 if closed else max(0,j-1)]).normalized()
        axis=Vector((0,1,0)) if abs(tangent.y)<.95 else Vector((1,0,0))
        if j: axis=right
        right=(axis-tangent*axis.dot(tangent)).normalized()
        up=tangent.cross(right)
        rings.append([vertex(p+radii[j]*(right*cos(2*pi*(k+.5)/n)+up*sin(2*pi*(k+.5)/n))) for k in range(n)])
    if not closed:
        face(rings[0][::-1],t)
        face(rings[-1],t)
    for j in range(len(path) if closed else len(path)-1):
        a,b=rings[j],rings[(j+1)%len(path)]
        for k in range(n):
            l=(k+1)%n
            face([a[k],a[l],b[l],b[k]],t,[(0,0),(0,1),(1,1),(1,0)])

def ring(h,z,r,t):
    tube([(0,0,z-h*.5),(0,0,z+h*.5)],[r,r],t,10)

def stud(x,y,z,r=.028):
    tube([(x,y,z),(x,y-.016,z),(x,y-.034,z)],[r*1.18,r,r*.52],6,6)

# Buried footing, flared stave post and hammered ferrules.
tube([(0,0,z) for z in [-.14,.16,.62,.84]],[.356,.318,.252,.33],1,10)
for z,r,h,t in [(.08,.368,.12,4),(.153,.355,.028,6),(.59,.296,.105,4),(.65,.296,.028,6),(.754,.35,.117,3),(.825,.39,.062,5)]:
    ring(h,z,r,t)
for i in range(10):
    a=2*pi*i/10
    tube([(r*sin(a),r*cos(a),.59) for r in [.274,.305]],[.029,.017],7,5)

# Iron-bound collection chest, with an actual recessed dark slot.
box((0,.018,1.118),(.94,.586,.57),3)
for i in range(4):
    box((0,.322,.916+.137*i),(.942,.06,.133),[0,1,2,0][i])
    for s in [-1,1]:
        box((s*.483,0,.916+.137*i),(.67,.054,.134),[1,0,2,0][i],(0,0,pi/2))
for z,h,t in [(.928,.182,0),(1.076,.106,2),(1.334,.141,0)]:
    box((0,-.315,z),(.968,.084,h),t)
box((0,-.287,1.198),(.68,.02,.146),9)
for s in [-1,1]:
    box((s*.4,-.319,1.195),(.18,.08,.145),1)
    box((s*.324,-.367,1.195),(.038,.05,.156),6)
    for y in [-.36,.352]:
        box((s*.427,y,1.119),(.098,.065,.61),4)
        for z in [.92,1.17,1.348]:
            if y<0: stud(s*.427,y-.029,z)
    box((s*.508,0,1.123),(.045,.16,.55),4)
    for z in [.989,1.265]:
        tube([(s*.525,0,z),(s*.555,0,z)],[.044,.02],6,6)
for z in [1.131,1.263]:
    box((0,-.37,z),(.682,.073,.036),6)
box((0,-.388,1.113),(.704,.114,.034),2)
for z in [.853,1.401]:
    box((0,0,z),(1.093,.807,.078),4)
    box((0,0,z+.038),(1.105,.817,.02),6)
# Shallow gable, ridge cap and raised tusk finials.
for s in [-1,1]:
    for j in range(5):
        box((s*.295,(j-2)*.188,1.501),(.644,.186,.092),[2,0,1,0,2][j],(0,s*.24,0))
    box((s*.304,-.473,1.495),(.646,.057,.102),1,(0,s*.24,0))
    box((s*.302,-.502,1.476),(.65,.022,.035),6,(0,s*.24,0))
    box((s*.58,0,1.441),(.96,.083,.115),4,(-s*.24,0,pi/2))
    for x in [.155,.52]:
        stud(s*x,-.505,1.57-.235*x,.027)
    # Curved sun-bleached horn.
    tube([(s*x,-.222,z) for x,z in [(.47,1.438),(.545,1.568),(.613,1.692),(.638,1.785),(.63,1.91)]],
         [.103,.091,.067,.042,.003],8)
    for h,r,t in [(0,.122,4),(.049,.113,6)]:
        tube([(s*(.487+h*.53+d*.53),-.222,1.476+h+d) for d in [0,.041]],[r,r-.001],t)
    for j in range(4):
        a=j*pi/2+.31
        path=[(s*.55+.045*cos(k*pi/6)*cos(a),-.347+.045*cos(k*pi/6)*sin(a),1.399-.097*j+.074*sin(k*pi/6)) for k in range(12)]
        tube(path,[.015]*12,4,6,True)
    tube([(s*.55,-.347,z) for z in [1.069,1.011,.927]],[.015,.041,.002],6,5)
box((0,0,1.592),(.991,.128,.095),4,(0,0,pi/2))
box((0,-.524,1.529),(.125,.048,.125),6,(0,pi/4,0))
box((0,-.553,1.529),(.081,.025,.081),9,(0,pi/4,0))
box((0,-.568,1.529),(.047,.014,.047),7,(0,pi/4,0))
# Banner, two brass nails, stitched hem cut into swallowtails.
box((0,-.414,1.017),(.775,.084,.074),3)
for s in [-1,1]:
    box((s*.345,-.416,1.017),(.058,.099,.092),6)
    stud(s*.231,-.472,1.012,.035)
for side in [1,-1]:
    rings=[]
    for v in [0,.08,.25,.46,.65,.72,.82,1]:
        row=[]
        for i in range(17):
            u=i/16
            bottom=[.91,.89,.85,.72,.805,.86,.89,.965,1,.974,.92,.87,.80,.74,.85,.88,.94][i]
            w=v if v<=.72 else .72+(bottom-.72)*(v-.72)/.28
            x=(u-.5)*(.599-.10*w)
            y=-.472+.128*w+.017*sin(u*15+w*3)*(.3+w)+.013*sin(w*9)
            z=1.046-w*.784-.042*sin(pi*u)*(1-w)**3
            row.append((vertex((x,y+.007*side,z)),(u,w)))
        if rings:
            for i in range(16):
                quad=[rings[-1][i],row[i],row[i+1],rings[-1][i+1]][::-side]
                face([a for a,b in quad],"flag",[b for a,b in quad])
        rings.append(row)

mesh=bpy.data.meshes.new("Cinderpost")
mesh.from_pydata(verts,[],faces)
layer=mesh.uv_layers.new()
for poly,uv in zip(mesh.polygons,coords):
    for i,co in zip(poly.loop_indices,uv):
        layer.data[i].uv=co
obj=bpy.data.objects.new("Cinderpost",mesh)
bpy.context.collection.objects.link(obj)
bpy.context.view_layer.objects.active=obj
obj.select_set(True)
bev=obj.modifiers.new("Planed edges","BEVEL")
bev.width=.007
bev.segments=1
bev.angle_limit=.99
bev.use_clamp_overlap=False
bev.limit_method="ANGLE"
mat=bpy.data.materials.new("Oathfire")
mat.use_nodes=True
tex=mat.node_tree.nodes.new("ShaderNodeTexImage")
tex.image=bpy.data.images.load(str(out/"Oathfire.png"))
mat.node_tree.links.new(tex.outputs[0],mat.node_tree.nodes.get("Principled BSDF").inputs[0])
obj.data.materials.append(mat)
bpy.ops.export_scene.fbx(filepath=str(out/"Cinderpost.fbx"),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True, bake_anim=False, path_mode='STRIP')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/"ArtSource/Oathfire/Cinderpost.blend"))
