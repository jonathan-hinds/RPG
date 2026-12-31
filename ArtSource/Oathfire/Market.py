"""Blender 5.1 background script. Run from the repository root.
UVs are in physical units. Allow for the fitted scale of the roster, and use
the midpoint of the small placement range for the books and porch lamps.
The canopy, small fittings and paper use unmarked Cinderpost swatches.
"""
import bpy
from math import sin, cos, pi
from mathutils import Vector, Euler
from pathlib import Path
root = Path.cwd()
out = root/"Assets/Experimental_ClassicInspiredWorld/Oathfire"
out.mkdir(exist_ok=True)
slots=[]
bpy.ops.wm.read_factory_settings(use_empty=True)
verts, faces, coords = [], [], []
def vertex(v):
    verts.append(tuple(v))
    return len(verts)-1

def project(f):
    # Resolve a planar frame, including trapezoids, sloped braces and end caps.
    pts=[Vector(verts[i]) for i in f]
    x=(pts[1]-pts[0]).normalized()
    y=(pts[-1]-pts[0])
    y=(y-x*y.dot(x)).normalized()
    c=sum(pts,Vector())/len(pts)
    uv=[((p-c).dot(x),(p-c).dot(y)) for p in pts]
    # The house oak has seven vertical boards. V always follows the member.
    if max(abs(u) for u,v in uv)>max(abs(v) for u,v in uv):
        uv=[(-v,u) for u,v in uv]
    return uv

def face(f,t,uv=None):
    faces.append(f)
    uv=project(f) if uv is None else uv
    if t in (0,1,2,3):
        # Centre structural timbers within boards of the shared oak tile.
        center=[.684,.534,.855,.215][t]
        slot,base,span='Oak',(center,.36*sin(verts[f[0]][0]*7+verts[f[0]][2])),3.6
    elif t==5:
        slot,base,span='Quarry',(.21,.49),3.5
    elif t in ('Woad','Madder','Linen'):
        slot,base,span=t,(.33,.24),3.5
    else:
        slot='Glass' if t=='Glass' else 'Oathfire'
        if t=='Glass': t=7
        base=((t%4+.5)/4,1-(t//4+.5)/4)
        span=3.65
    slots.append(slot)
    coords.append((base,span,uv))

def box(c, dims, t, rot=(0,0,0)):
    a,b,h = (x*.5 for x in dims)
    m = Euler(rot).to_matrix()
    vs = [vertex(Vector(c)+m@Vector((x,y,z))) for z in [-h,h] for x,y in [(-a,-b),(a,-b),(a,b),(-a,b)]]
    for j in range(4):
        k=(j+1)%4
        f=[vs[j],vs[k],vs[k+4],vs[j+4]]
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
            ids=[a[k],a[l],b[l],b[k]]
            if t in ('Linen','Madder','Woad'):
                step=2*radii[j]*sin(pi/n)
                length=(path[j+1]-path[j]).length
                face(ids,t,[(k*step,0),((k+1)*step,0),((k+1)*step,length),(k*step,length)])
            else:
                face(ids,t)


def save(name):
    mesh=bpy.data.meshes.new(name)
    # The FBX basis maps Blender +Y to Unity -Z. Face brackets out from the wall.
    points=[(-x,-y,z) for x,y,z in verts] if name in ('PorchLight','Notices','DyedLengths') else verts
    mesh.from_pydata(points,[],faces)
    layer=mesh.uv_layers.new()
    mats=list(dict.fromkeys(slots))
    for m in mats:
        mesh.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
    scale={'Notices':.69,'PorchLight':.91,'Ledgers':.9,'ClothStock':.965,'DrapersRoof':.98}.get(name,1)
    for poly,(base,span,uv),slot in zip(mesh.polygons,coords,slots):
        poly.material_index=mats.index(slot)
        for i,(u,v) in zip(poly.loop_indices,uv):
            if name=='DrapersRoof' and slot in ('Madder','Linen'):
                # Original painted fabric, unmarked Cinderpost swatch 8.
                if not (0<=u<=1 and 0<=v<=1):
                    raise ValueError(('canopy swatch overflow',u,v))
                layer.data[i].uv=((.03+.94*u)/4,1-(2.03+.94*v)/4)
                continue
            a,b=u*scale/span,v*scale/span
            if slot in ('Oathfire','Glass') and max(abs(a),abs(b))>.114:
                raise ValueError((name,slot,a,b,'trim exceeds its swatch'))
            layer.data[i].uv=(base[0]+a,base[1]+b)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj
    obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,
        axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,bake_anim=False,path_mode='STRIP')
    obj.select_set(False)
    verts.clear()
    faces.clear()
    slots.clear()
    coords.clear()

def beam(a,b,r,t=1):
    tube([a,b],[r,r],t,4)

def lantern(x,y,h,drop):
    def lathe(z,r,t):
        tube([(x,y,h+a) for a in z],r,t,6)
    lathe([0,.085,.15],[.08,.37,.34],4)
    lathe([.15,.24,.69,.78],[.26,.31,.35,.32],'Glass')
    for j in range(6):
        a=pi*(j+.5)/3
        tube([(x+r*cos(a),y+r*sin(a),h+e) for r,e in [(.28,.12),(.37,.8)]],[.039,.044],4,5)
    for z,r in [(.17,.32),(.74,.39)]:
        lathe([z-.03,z+.03],[r,r],6)
    lathe([.78,.84,1.07,1.18],[.411,.405,.146,.11],4)
    lathe([1.05,1.16],[.17,.16],6)
    lathe([1.16,drop],[.044,.044],4)

# Half-hipped canvas over two braced trestles. The ends are high and open
# to keep both the tailor's porch and the way to the council in view.
for sign in [-1,1]:
    x=sign*4.58
    for side in [-1,1]:
        y=side*3.78
        box((x,y,2.18),(.435,.435,4.65),1)
        for z,d,w,t in [(.18,.84,.52,5),(.5,.71,.18,4),(.67,.59,.13,6),
                        (3.54,.58,.17,4),(4.03,.68,.23,2),(4.28,.74,.17,4)]:
            box((x,y,z),(d,d,w),t)
        # Oak pegs pin the two knee braces into the post.
        for z in (3.27,3.44):
            tube([(x,y-.244,z),(x,y+.244,z)],[.054,.054],3,6)
        beam((x,y,3.02),(x-1.28*sign,y,4.35),.21)
        beam((x,y,3.13),(x,y-side*1.13,4.41),.2)
    box((x,0,4.39),(.32,8.7,.33),3)
    box((0,sign*3.78,4.48),(10.45,.34,.31),1)
    box((x,0,5.37),(.31,.31,2.03),2)
    for side in [-1,1]:
        beam((x,0,6.17),(x,side*4.27,4.48),.24,1)
    lantern(-3.27,sign*3.78,2.83,1.64)
box((0,0,6.22),(10.88,.32,.33),3)

def sheet(fun,nu,nv,t,canopy=False):
    # Unroll the cloth along a continuous warp. The hanging hem is cut to a
    # scallop, so project its true height instead of squeezing the weave.
    rows=[[vertex(fun(i/nu,j/nv)) for i in range(nu+1)] for j in range(nv+1)]
    warp=[[0.]*(nu+1)]
    for a,b in zip(rows,rows[1:]):
        warp.append([warp[-1][i]+(Vector(verts[q])-Vector(verts[p])).length
                     for i,(p,q) in enumerate(zip(a,b))])
    def unwrap(i,j):
        p=verts[rows[j][i]]
        if canopy:
            # Mirror the old painted patch once per panel-width down the slope.
            # Keep the skirt at the same scale, including the curved lower edge.
            return i/nu, (verts[rows[0][i]][2]-p[2])/(10.88/13) if callable(t) else j%2
        return p[0],warp[j][i]
    for j in range(nv):
        for i in range(nu):
            ids=[rows[j][i],rows[j][i+1],rows[j+1][i+1],rows[j+1][i]]
            slot=t(j) if callable(t) else t
            uv=project(ids) if slot==6 else [unwrap(i,j),unwrap(i+1,j),unwrap(i+1,j+1),unwrap(i,j+1)]
            face(ids,slot,uv)
            face(ids[::-1],slot,uv[::-1])

for side in [-1,1]:
    for j in range(13):
        cloth='Madder' if j%2==0 else 'Linen'
        def fly(u,v):
            x=10.88*((j+u)/13-.5)
            sag=.17*max(0,1-(x/4.58)**2)*sin(pi*v)
            # The six-section skirt meets the three-section roof on this edge.
            crown=min(1,3*u,3*(1-u))*.055*sin(pi/3)
            return x,side*4.53*v,6.52-1.95*v-sag+crown
        sheet(fly,3,6,cloth,canopy=True)
        # Sew the binding into the skirt instead of floating a second strip.
        def skirt(u,v):
            x,y,z=fly(u,1)
            drop=.36+.22*sin(pi*u)
            depth=(0,.46*drop,drop-.092,drop-.052,drop)[round(v*4)]
            return x,y+side*.044*sin(pi*depth/drop),z-depth
        sheet(skirt,6,4,lambda k:6 if k==2 else cloth,canopy=True)
save('DrapersRoof')


# Bracket origin is the mounting face. Its arm extends in local +Z in Unity.
box((0,0,.82),(.27,.15,1.09),1)
box((0,.54,1.27),(.18,1.38,.2),2)
beam((0,0,.49),(0,.69,1.25),.105,3)
for y in [.14,1.13]:
    box((0,y,1.27),(.22,.12,.23),4)
lantern(0,1.01,-.42,1.63)
save('PorchLight')

# Cloth draped over the tailor's upper rail, with woven selvedges.
for j,(x,w,t,length) in enumerate([(-1.18,.82,'Woad',1.48),(-.13,1.03,'Linen',1.97),(1.08,.93,'Madder',1.69)]):
    def fold(u,v):
        y,z=[(-.21,-.54),(-.2,.08),(-.13,.18),(.1,.18),(.21,.08),(.21,-.19),
             (.24,-length*.55),(.25,-length*.88),(.28,-length*.92),(.29,-length)][round(v*9)]
        # Hold the cloth flat on the bar. Folds open below the contact line.
        fall=max(0,(v-4/9)*1.8)
        return x+(u-.5)*w, y+.032*sin(12*u+j)*fall, z+.052*sin(5*u+j)*fall
    sheet(fold,12,9,lambda k:6 if k==7 else t)
save('DyedLengths')

# Bound bolts and folded swatches sit on the existing wooden packing cases.
for j,(y,z,t) in enumerate([(-.26,.16,'Madder'),(.07,.16,'Woad'),(-.09,.43,'Linen')]):
    tube([(-.65,y,z),(.65,y,z)],[.156,.156],t,12)
    tube([(-.71,y,z),(.71,y,z)],[.051,.051],1)
    for x in [-.42,.42]:
        tube([(x-.028,y,z),(x+.028,y,z)],[.164,.164],6,12)
for j,t in enumerate(['Linen','Madder','Woad']):
    box((.06,.39,.05+.095*j),(1.07,.28,.094),t,(0,0,.06*sin(4*j)))
save('ClothStock')

for x,y,h in [(-.5,0,4),(.10,.06,2)]:
    for i in range(h):
        yaw=.23*cos(3*i+x*5)
        for z,t,d,b in [(.014,'Woad' if i%2 else 3,.028,0),(.084,8,.112,.04),(.154,'Woad' if i%2 else 3,.028,0)]:
            box((x,y,z+i*.168),(.54-b,.68-b,d),t,(0,0,yaw))
for i in range(3):
    tube([(.47+i*.148,-.35,.084),(.51+i*.148,.36,.084)],[.07,.07],8,8)
    tube([(.49+i*.148,-.08,.084),(.496+i*.148,0,.084)],[.074,.074],3,8)
save('Ledgers')

# Supply lists pegged to a plank backboard with a little shingled hood.
for i in range(7):
    box((.3*(i-3),0,0),(.296,.105,1.45),i%3)
for z in [-.65,.65]:
    box((0,.06,z),(2.24,.1,.14),3)
for i in range(6):
    for side in [-1,1]:
        box((.38*(i-2.5),side*.18,.87),(.37,.49,.094),i%3,(-side*.52,0,0))
box((0,0,1.015),(2.4,.15,.14),1)
for x,y,w,h,r in [(-.59,.04,.55,.86,-.08),(-.07,.2,.39,.53,.08),(.53,-.03,.65,.87,.14)]:
    box((x,.11,y),(w,.028,h),8,(0,r,0))
    for j in range(5):
        box((x,.13,y+.16-j*.068),(w*(.48+.19*sin(j)),.011,.023 if j==0 else .011),3,(0,r,0))
    tube([(x,.14,y+h*.39),(x,.177,y+h*.39)],[.042,.034],4)
save('Notices')

# Low hitch rails. Paired iron rings and a sagging lead distinguish the
# delivery side of the market from the sharpened defences further north.
for x in [-2.36,2.36]:
    for z,r,t in [(-.12,.54,5),(.18,.49,5),(.43,.426,5),(.57,.446,4)]:
        tube([(x,0,z-.125),(x,0,z+.122)],[r,r*.96],t,8)
    box((x,0,1.02),(.4,.4,1.02),3)
    for z,w,h,t in [(.72,.46,.12,4),(1.32,.47,.11,4),(1.45,.53,.13,1),(1.55,.42,.08,6)]:
        box((x,0,z),(w,w,h),t)
    tube([(x,0,1.59),(x,0,1.77)],[.295,.087],1,4)
for z in [.58,1.12]:
    box((0,0,z),(4.78,.21,.23),1)
for x in [-1.72,0,1.72]:
    box((x,0,1.12),(.13,.26,.29),4)
    tube([(x,.155,.992),(x,.155,1.29)],[.042,.042],6,6)
    tube([(x+.118*cos(i*pi/6),.18,1.01+.118*sin(i*pi/6)) for i in range(12)],[.024]*12,4,5,True)
tube([(1.72*i/12,.18+.05*sin(i*pi/12),.98-.42*sin(i*pi/12)) for i in range(13)],[.035]*13,2,6)
save('HitchRail')
