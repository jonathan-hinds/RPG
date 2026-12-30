"""Run from the project root with Blender 5.1 --background --python Tools/Furnace/Fireworks.py."""
import bpy as B, math, random
from math import sin,cos,pi,tau
from mathutils import Vector as V
from pathlib import Path
P=Path(__file__).resolve().parents[2]
out=P/'Assets/Experimental_ClassicInspiredWorld/Furnace'
B.ops.wm.read_factory_settings(use_empty=True)
random.seed(142)
R=random.uniform
C,W,S,H,I,A,D,E,J='Fireclay Timber Footing Rawhide Bone Ash HideShadow Ember Rootbone'.split()
K,L,F="Cutstone","Slip","Fleece"
mats={}
assets={}
for k in [C,W,S,H,I,A,D,E,J,K,L,F]:
    m=B.data.materials.new(k);m.use_nodes=True
    nodes=m.node_tree.nodes
    t=nodes.new("ShaderNodeTexImage")
    path={A:out.parent/'Cinderhook/Quarry.png',K:out.parent/'Cinderhook/Quarry.png',
          S:P/'Assets/House/ChatGPT Image Jul 23, 2026, 10_09_45 PM.png'}.get(k,out/({D:"Lacing",E:S,J:I,L:"Pottery"}.get(k,k)+'.png'))
    t.image=B.data.images.load(str(path),check_existing=True)
    p=nodes.get('Principled BSDF')
    mix=nodes.new("ShaderNodeMixRGB");mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
    mix.inputs[2].default_value={I:(.48,.58,.65,1),J:(.16,.12,.105,1),A:(.13,.11,.13,1),D:(.75,.8,.9,1),E:(1,.22,.04,1)}.get(k,(1,1,1,1))
    link=m.node_tree.links.new
    link(t.outputs['Color'],mix.inputs[1]);link(mix.outputs[0],p.inputs['Base Color'])
    if k==E:link(t.outputs['Color'],p.inputs['Emission Color']);p.inputs['Emission Strength'].default_value=4
    p.inputs['Roughness'].default_value=.93
    mats[k]=m
from mathutils.bvhtree import BVHTree
from mathutils.geometry import normal,tessellate_polygon

# One repeat in metres. Unity applies the instance's uniform scale after import.
repeat={C:3.45,W:3.6,S:3.55,K:3.4,A:3.4,H:3.6,D:1.8,J:3.35,I:3.35,E:3.35,L:1.725,F:1.8}
wear=random.Random(837)
patina=random.Random(405)
U=patina.uniform
verts=[];faces=[];uvs=[];slots=[];values=[]
def face(ps,k,uv=None,value=1,marks=None):
    ps=list(map(V,ps))
    if marks is None:marks=[1 if k==I else 0]*len(ps)
    if not isinstance(value,list):value=[value]*len(ps)
    if k==D and len(ps)>4:
        for tri in tessellate_polygon([ps]):
            face([ps[i] for i in tri],k,value=[value[i] for i in tri],marks=[marks[i] for i in tri])
        return
    if uv is None:
        a=ps[0];x=(ps[1]-a).normalized();y=normal(ps).cross(x).normalized()
        uv=[((v-a).dot(x),(v-a).dot(y)) for v in ps]
    # Unfold twisted quads along their diagonal to keep both halves isometric.
    if len(ps)==4 and abs((ps[3]-ps[0]).dot(normal(ps[:3])))>(.00002 if k in (D,I,J,E) else .005):
        a,b,c,d=ps
        axis=(c-a).normalized()
        def unfold(p,sign):
            u=(p-a).dot(axis)
            return (u,sign*(p-a).cross(axis).length)
        base=V(uv[0]);along=(V(uv[2])-base).normalized()
        perp=V((-along.y,along.x))
        if perp.dot(V(uv[1])-base)>0:perp=-perp
        coords=[base+along*u+perp*v for u,v in [unfold(a,0),unfold(b,-1),unfold(c,0),unfold(d,1)]]
        for indices in [(0,1,2),(0,2,3)]:face([ps[i] for i in indices],k,[coords[i] for i in indices],[value[i] for i in indices],[marks[i] for i in indices])
        return
    faces.append(tuple(range(len(verts),len(verts)+len(ps))))
    verts.extend(ps);uvs.extend([(x/repeat[k],y/repeat[k]) for x,y in uv]);slots.append(k);values.extend(zip(value,marks))

def bake(name,mesh):
    # Local, short-range contact shadows, warm edges and soot. No sun direction baked.
    tree=BVHTree.FromPolygons(verts,faces)
    paint=mesh.color_attributes.new(name='Wear',type='BYTE_COLOR',domain='CORNER')
    dirs=[V((cos(i*2.4)*math.sqrt(i/10),sin(i*2.4)*math.sqrt(i/10),math.sqrt(1-i/10))) for i in range(10)]
    for f,k in zip(mesh.polygons,slots):
        n=f.normal
        axes=n.to_track_quat('Z','Y')
        rays=[axes@d for d in dirs]
        center=f.center
        for index in f.loop_indices:
            value,mark=values[index]
            p=verts[index];x,y,z=p
            origin=p.lerp(center,.036)+n*.015
            hits=[tree.ray_cast(origin,d,1.15)[3] for d in rays]
            shade=1-.069*sum(1-dist/1.15 for dist in hits if dist!=None)
            shade*=.96+.04*sin(3*x+2*y+z)
            if k==D:
                # Bring out burnished shoulders and push the buried lip into the join.
                shade*=.93+.07*sin(x*8.3+y*5-z*11)
                shade*=.86+.14*max(-.5,n.z)
            if k==I:shade*=1+.071*sin(x*13.2+y*7+z*1.1)
            if k==K:
                shade*=.86+.23*max(-.8,n.z)
                if name=='Heelstones':shade*=1.19
            if k==W:
                shade*=.97+.14*n.z
                if name=='KilnFuel':shade*=.68+.32*min(1,max(0,z))
            if name=='SleepingHide':shade*=.69+.31*min(1,max(0,z/.22))
            if k in [S,W,C,K] and name!='QuenchSpan':
                shade*=.71+.29*min(1,max(0,z+.08))
            if k==I:shade*=.87+.18*min(1,max(0,z*.28))
            if k==W and name=='QuenchSpan':
                shade*=.57+.43*min(1,max(0,(z+13)/8))
            if name.endswith('Kiln'):
                if k in [C,K,A]:
                    # Soot fan above the opening and around each flue.
                    soot=math.exp(-((x/.99)**2+((z-3.52)/1.52)**2))*max(0,min(1,-y-2))
                    shade*=1-.72*soot
                    shade*=1-.64*max(0,min(1,(z-{"MotherKiln":9.68,"BellKiln":9.01,"PitKiln":7.41}[name])*.6))
                    if abs(x)>1.73 and z>7:shade*=max(.43,1-(z-7.1)*.4)
                if k==E:shade=1 if z>5 else .88-.22*abs(x)
            v=min(1,max(.055,shade*value*.78))
            paint.data[index].color=(v,min(1,v*(.92+.09*v)),min(1,v*(.84+.21*v)),mark)
def distant(o):
    # Preserve the main outline and its colour ramps. Reproject decimated
    # triangles onto their tangent planes at the original physical repeat.
    far=o.copy()
    B.context.collection.objects.link(far)
    mod=far.modifiers.new('Distant','DECIMATE')
    if o.name=='RibGate':
        # Keep the contact loops and their bearing surfaces together. Give
        # the reducer the crown and lintel instead of collapsing a leather
        # edge into the gap between the post and the heel of the rib.
        far.data=o.data.copy()
        group=far.vertex_groups.new(name='Reduce above bindings')
        group.add([v.index for v in far.data.vertices if v.co.z>3.37 or v.co.y>-.84],1,'REPLACE')
        mod.vertex_group=group.name
        mod.vertex_group_factor=1000
    # Limit repeated large instances to their original distance budgets.
    target={'Stavewall':1650,'Roundhouse':3350,'DryingCourt':3000,'QuenchSpan':6000,
            'RibGate':3050,'Breach':740}
    total=sum(len(p.vertices)-2 for p in o.data.polygons)
    mod.ratio=target.get(o.name,total*(.48 if o.name in ('SlipJars','SleepingHide','MoldRack','KilnFuel') else .37))/total
    mod.use_collapse_triangulate=True
    dg=B.context.evaluated_depsgraph_get()
    mesh=B.data.meshes.new_from_object(far.evaluated_get(dg))
    far.modifiers.clear()
    source=far.data
    far.data=mesh
    if source!=o.data:B.data.meshes.remove(source)
    far.name=mesh.name=o.name+'Far'
    matNames=[m.name for m in mesh.materials]
    for f in mesh.polygons:
        corners=list(f.loop_indices)
        ps=[mesh.vertices[i].co for i in f.vertices]
        texels=mesh.uv_layers.active.data
        uv=[texels[i].uv.copy() for i in corners]
        i=max(range(len(ps)),key=lambda i:(ps[i]-ps[i-1]).length)
        x=(ps[i]-ps[i-1]).normalized()
        y=f.normal.cross(x)
        duv=(uv[i]-uv[i-1]).normalized()
        if duv.length<.01:duv=V((1,0))
        cross=V((-duv.y,duv.x))
        if (uv[(i+1)%len(ps)]-uv[i]).dot(cross)<0:cross.negate()
        size=repeat[matNames[f.material_index]]
        for c,p in zip(corners,ps):
            delta=p-ps[i]
            texels[c].uv=uv[i]+(duv*delta.dot(x)+cross*delta.dot(y))/size
    B.ops.object.select_all(action='DESELECT');far.select_set(True)
    B.context.view_layer.objects.active=far
    export(far.name)
    B.data.objects.remove(far,do_unlink=True)
    B.data.meshes.remove(mesh)

def export(name):
    B.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,bake_space_transform=True,
        axis_forward='-Z',axis_up='Y',path_mode='STRIP',bake_anim=False,use_mesh_modifiers=True,use_triangles=True,colors_type="LINEAR")
def finish(name):
    mesh=B.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces);mesh.update()
    lay=mesh.uv_layers.new()
    for i,t in enumerate(uvs):lay.data[i].uv=t
    keys=list(dict.fromkeys(slots))
    for k in keys:mesh.materials.append(mats[k])
    for f,k in zip(mesh.polygons,slots):
        f.material_index=keys.index(k)
        f.use_smooth=k in (L,F) or name=='SleepingHide' or (k in (I,J,D) and len(f.vertices)<5)
    bake(name,mesh)
    o=B.data.objects.new(name,mesh);B.context.collection.objects.link(o);assets[name]=o
    B.ops.object.select_all(action='DESELECT');o.select_set(True);B.context.view_layer.objects.active=o
    B.ops.object.mode_set(mode='EDIT');B.ops.mesh.select_all(action='SELECT')
    B.ops.mesh.remove_doubles(threshold=.0001);B.ops.object.mode_set(mode='OBJECT')
    export(name)
    if name=='RibLashFar':
        B.data.objects.remove(assets.pop(name),do_unlink=True)
        B.data.meshes.remove(mesh)
    elif name not in ('Heelstones','RibLash'):
        distant(o)
    verts.clear();faces.clear();uvs.clear();slots.clear();values.clear()

def arc(r,a,z):return V((r*sin(a),-r*cos(a),z))
def skin(rows,k,u=0,v=0,across=False,value=1,tones=None,marks=None):
    # Develop each panel in metres along its centreline. Keep both edges of
    # a taper at their own width instead of squeezing a rectangle into a cone.
    rows=[list(map(V,row)) for row in rows]
    stations=[0]
    for a,b in zip(rows[0],rows[0][1:]):stations.append(stations[-1]+(b-a).length)
    for i,(left,right) in enumerate(zip(stations,stations[1:])):
        run=v
        mid=(left+right)*.5+u
        for j,(a,b) in enumerate(zip(rows,rows[1:])):
            ps=[a[i],a[i+1],b[i+1],b[i]]
            x=((ps[1]-ps[0])+(ps[2]-ps[3])).normalized()
            y=normal(ps).cross(x).normalized()
            origin=(ps[0]+ps[1])*.5
            coords=[(mid+(p-origin).dot(x),run+(p-origin).dot(y)) for p in ps]
            if across:coords=[(-b,a) for a,b in coords]
            # Profile paint belongs to the form, independent of UV seams.
            levels=[j,j,j+1,j+1]
            tint=[value*tones[q] for q in levels] if tones is not None else value
            mask=[marks[q] for q in levels] if marks is not None else None
            face(ps,k,coords,tint,mask)
            run+=((ps[2]+ps[3])*.5-origin).dot(y)
def cap(ps,k,value=1):
    if k==W and len(ps)>=5:
        mid=sum(map(V,ps),V())/len(ps)
        axis=(V(ps[0])-mid).normalized()
        side=normal(list(map(V,ps))).cross(axis)
        # Different cuts through a log rarely hit the exact heart of the tree.
        phase=U(-pi,pi)
        shift=.173*sin(phase*2.39)
        spin=axis*cos(phase)+side*sin(phase)
        rise=side*cos(phase)-axis*sin(phase)
        face(ps,k,[((V(p)-mid).dot(spin)+shift,(V(p)-mid).dot(rise)+.106*cos(phase)) for p in ps],value,[1]*len(ps))
        return
    # The glowing bed follows the tilted chimney lip. Span it with radial
    # triangles so projection never flattens the creases across the mouth.
    if k==E and len(ps)>4 and max(v[2] for v in ps)-min(v[2] for v in ps)>.008 and max(v[1] for v in ps)-min(v[1] for v in ps)>.008:
        centre=sum(map(V,ps),V())/len(ps)
        for p,q in zip(ps,ps[1:]+ps[:1]):face([p,q,centre],k,value=value)
    else:face(ps,k,value=value)
def turn(x,y,profile,k,n=16,twist=0,lift=0,closed=True):
    rows=[[arc(r,i*tau/n+twist,z+lift*sin(i*3*tau/n))+V((x,y,0)) for i in range(n+1)] for r,z in profile]
    skin(rows,k,wear.uniform(0,3),wear.uniform(0,3))
    if closed:
        cap(rows[0][:-1][::-1],k);cap(rows[-1][:-1],k)
def rod(a,b,r,k=W,s=None,n=8):
    a,b=V(a),V(b);d=b-a;s=r if s is None else s
    q=d.to_track_quat('Z','Y')
    rows=[[p+q@arc(rad,tau*i/n,0) for i in range(n+1)] for p,rad in [(a,r),(b,s)]]
    u,v,tone=R(0,3.6),R(0,3.6),wear.uniform(.81,1.13)
    if k==W and r>.175 and d.length>r*4 and (d.length<4.5 or r>.35):
        # Taper the ends and darken contact where an upright meets a seat.
        shoulders=min(.082,r*.25)/d.length
        rows=[[a.lerp(b,t)+q@arc((r+(s-r)*t)*w,tau*i/n,0) for i in range(n+1)]
              for t,w in [(0,.9),(shoulders,1),(1-shoulders,1),(1,.91)]]
        skin(rows,k,u,v,value=tone,tones=[.58,1,1.09,1.21])
    else:skin(rows,k,u,v,across=k==D,value=tone)
    if k==W and r>=.18 and 3.96<d.length<5 and abs(d.z)<.2:
        # The squared-off ends have a freshly split lip and a warmer core.
        for j,rad in [(0,r),(1,s)]:
            edge=rows[-1] if j else rows[j][::-1]
            center=(a,b)[j]
            step=d.normalized()*(.032 if j else -.032)
            cut=[center+(p-center)*.84+step for p in edge]
            skin([edge,cut],k,value=1.35)
            cap(cut[:-1],k,1.2)
    else:
        cap(rows[0][:-1][::-1],k);cap(rows[-1][:-1],k)

def knotCord(points,r,k=D,sides=5,tint=1):
    # Continuous bent cords. Keep a transported section so joints cannot gap.
    ps=list(map(V,points));rows=[]
    for j,p in enumerate(ps):
        d=(ps[min(len(ps)-1,j+1)]-ps[max(j-1,0)]).normalized()
        if not j:x=d.orthogonal().normalized()
        x=(x-d*d.dot(x)).normalized();y=d.cross(x)
        rad=r[j] if isinstance(r,list) else r
        rows.append([p+rad*(x*cos(i*tau/sides)+y*sin(i*tau/sides)) for i in range(sides+1)])
    skin(rows,k,U(0,1),U(0,1),across=k==D,value=tint)
    cap(rows[0][:-1][::-1],k,tint*.68);cap(rows[-1][:-1],k,tint*1.14)

def strap(path,width,normalHint=(0,-1,0),tint=1):
    # Bias-cut ribbon with pinched edges, drawn along the actual brace.
    ps=list(map(V,path));rails=[[],[],[],[]]
    for j,p in enumerate(ps):
        d=(ps[min(j+1,len(ps)-1)]-ps[max(j-1,0)]).normalized()
        cross=V(normalHint).cross(d).normalized()
        out=d.cross(cross).normalized()
        w=width*(.86 if j in (0,len(ps)-1) else 1)
        for rail,t,raiseBy in zip(rails,[-.5,-.37,.39,.5],[0,.12,.14,0]):
            rail.append(p+cross*(t*w)+out*(raiseBy*w))
    skin(rails,D,U(0,1.8),U(0,1.8),value=tint,tones=[.45,1.07,1.19,.57],marks=[0,.12,.88,1])

def wrap(a,b,r,k=D,n=10,fasten=False):
    a,b=V(a),V(b)
    axis=(b-a).to_track_quat('Z','Y')
    phase=U(-.86,.52)
    bulge=min(.047,r*.13)
    width=(b-a).length
    def point(t,f,roll):
        theta=phase+f*tau
        slope=width*(.18*sin(theta+phase)+.067*sin(3*theta+.7)+.08*(f-.5))
        lift=bulge*(roll+(.47 if f>1 else 0)+.075*cos(3*theta))
        return a.lerp(b,t)+axis@arc(r+lift,theta,slope)
    # The free end climbs back over the starting edge and turns under.
    stations=[i/n for i in range(n+1)]+[1+.76/n]
    rows=[]
    heavy=fasten or width>.19
    profile=[(0,-1.05),(.15,.03),(.88,.11),(1,-.9)] if heavy else [(0,-.78),(.61,.29),(1,-.58)]
    for t,roll in profile:
        rows.append([point(t,f,roll+(.56 if f>=1 else 0)-(.53 if f==stations[-1] else 0)) for f in stations])
    skin(rows,D,wear.uniform(0,3.5),U(0,1.8),value=(1.31 if k==H else .91)*U(.89,1.11),
         tones=[.34,1.08,1.26,.48] if heavy else [.61,1.37,.68],marks=[0,.14,.87,1] if heavy else [0,.61,1])
    if fasten:
        knotCord([point(.82,.993,.85),point(.59,1.022,1.31),point(.08,1.053,1.06)],
                 [width*.11,width*.17,width*.089],J,3,1.49)
        knotCord([point(.88,1.042,1.02),point(.53,1.021,1.42),point(.04,.99,.86)],width*.093,H,3)
def fang(x,y,z,r,h):
    rows=[]
    curl=wear.uniform(-.46,.51)
    for t,w in [(0,.77),(.29,.66),(.69,.31),(1,.026)]:
        center=V((x+curl*h*t*t,y+.18*h*t*t,z+t*h))
        rows.append([center+arc(w*r,i*tau/6,.05*r*w*cos(i*tau/3) if 0<t<1 else 0) for i in range(7)])
    skin(rows,I,wear.uniform(0,3),value=wear.uniform(.8,1.11),tones=[.62,.99,1.08,1.19],marks=[0,.22,.72,1])
    cap(rows[0][:-1][::-1],J)
    cap(rows[-1][:-1],I)
def timber(x,y,h,r=.32,base=-1,lean=0,spike=0,foot=0):
    rod((x,y+foot,base),(x+lean,y,h),r,W,r*.84)
    for j,z in enumerate([h-.48,h-.31,h-.14]):
        a=x+lean*(z-base)/(h-base)
        tilt=.012 if j!=1 else -.016
        b=y+foot*(h-z)/(h-base)
        wrap((a,b,z),(a+tilt,b,z+.145),r*(1.005 if j==1 else .962),H if j==1 else D,8,fasten=j==1)
    if spike:
        fang(x+lean,y,h-.021,r,spike)
def block(x,y,z,w,d,h,k=W,rot=0,taper=1):
    c=min(.21,min(w,d)*wear.uniform(.105,.23))
    loop=[(-w/2+c,-d/2),(w/2-c,-d/2),(w/2,-d/2+c),(w/2,d/2-c),(w/2-c,d/2),(-w/2+c,d/2),(-w/2,d/2-c),(-w/2,-d/2+c)]
    bevel=min(.057,h*.18,min(w,d)*.08)
    right=V((cos(rot),sin(rot),0));up=V((-sin(rot),cos(rot),0))
    rows=[[V((x,y,z+height))+right*(a*(scale-2*cut/w))+up*(b*(scale-2*cut/d))
        for a,b in loop] for height,scale,cut in [(-h/2,1,0),(h/2-bevel,taper,0),(h/2,taper,bevel)]]
    val=wear.uniform(.83,1.16)
    offset=wear.uniform(0,3.6)
    for j in range(2):
        for i in range(8):
            pts=[rows[j][i-1],rows[j][i],rows[j+1][i],rows[j+1][i-1]]
            axis=((pts[1]-pts[0])+(pts[2]-pts[3])).normalized()
            across=normal(pts).cross(axis)
            uv=[((p-pts[0]).dot(axis)+offset,(p-pts[0]).dot(across)+.5) for p in pts]
            if k==W:uv=[(-b,a) for a,b in uv]
            if k==W and i in ((1,5) if d>w else (3,7)):
                # Saw across the fibres on the two plank ends.
                base=V((x,y,z))
                # Measure the sloping lip along its own tangent plane too.
                uv=[((p-base).dot(axis)+.29*sin(offset*9),
                     (p-pts[0]).dot(across)+pts[0].z-z+.365*cos(offset*7)) for p in pts]
                face(pts,k,uv,val*(1.24 if j else .83),[1]*4)
            else:face(pts,k,uv,val*(1.35 if j else .83))
    for idx in [0,-1]:
        pts=rows[idx] if idx else rows[idx][::-1]
        face(pts,k,[(p.dot(right)+offset,p.dot(up)+offset) if d>w else (-p.dot(up)+offset,p.dot(right)+offset) for p in pts],val)
def cinch(cuffs,uv,reduced):
    # A taut winding follows the outer arcs of both bones. Choose the tangents
    # once at mid-width, then carry all four leather edges over the same path.
    from mathutils.geometry import convex_hull_2d
    sections=[section for cuff in cuffs for section in zip(*(row[:-1] for row in cuff))]
    path=convex_hull_2d([section[1].lerp(section[2],.5).xy for section in sections])
    path.append(path[0])
    rows=[[sections[i][j] for i in path] for j in range(4)]
    if reduced:
        # Keep every tangent and lose only the rolled edge. Collapsing these
        # vertices independently of the bone makes the wrap disappear in pieces.
        skin([rows[1],rows[2]],D,*uv,tones=[.78,1.14],marks=[0,1])
    else:
        skin(rows,D,*uv,tones=[.46,1.13,1.21,.51],marks=[0,.14,.86,1])
    corners=len(cuffs[0][0])-1
    joins=[k for k,(a,b) in enumerate(zip(path,path[1:])) if (a<corners)!=(b<corners)]
    return rows,joins

def rib(x,y,z,s,scale,lean=0,pairedLift=None):
    # Chipped elliptical base, iron-stained root, broad flat bend and narrow tip.
    pts=[(0,0,.45),(-.09,.36,.54),(-.13,.56,.42),(-.24,1.16,.34),(-.2,2.1,.3),(.15,3,.267),(.82,3.72,.2),(1.74,4.27,.13),(2.54,4.47,.018)]
    rings=[]
    for t,(a,b,r) in enumerate(pts):
        angle=math.atan2(pts[min(8,t+1)][0]-pts[max(0,t-1)][0],pts[min(8,t+1)][1]-pts[max(0,t-1)][1])
        loop=[]
        for i in range(10):
            u=math.cos(i*tau/9)*r*(1+.065*sin(t*3+i*tau/3))
            loop.append(V((x+s*scale*(a+cos(angle)*u),y+scale*(.68*r*sin(i*tau/9)+lean*b),z+scale*(b-sin(angle)*u))))
        rings.append(loop if s==1 else loop[::-1])
    skin(rings[:3],J,.82,.24,tones=[.62,1.13,.78])
    skin(rings[2:],I,.55,1.56,tones=[.53,.93,1,1.14,1.02,1.18,1.29],marks=[0,.43,.71,.87,.93,.98,1])
    for t in (() if pairedLift is not None else (.08,.34)):
        bands=ribBand(rings,t)
        skin(bands,D,U(0,1.8),U(0,1.8),tones=[.46,1.13,1.21,.51],marks=[0,.14,.86,1])
        if t<.1:
            p=min(bands[2],key=lambda p:p.y)
            strap([p+V((-.047,.023,-.112)),p+V((.022,-.039,.076)),p+V((.073,.022,.21))],.086,tint=1.39)
    cap(rings[0][:-1][::-1],J)
    cap(rings[-1][:-1],I)
    if pairedLift is not None:
        return [ribBand(rings,t+pairedLift) for t in (.08,.38)]
    return rings

def ribBand(rings,t):
    bands=[]
    for amount,extra in [(t,-.002),(t+.032,.036),(t+.175,.047),(t+.202,-.003)]:
        row=[a.lerp(b,amount+.036*sin(i*tau/9+7*t)) for i,(a,b) in enumerate(zip(rings[2],rings[3]))]
        mid=sum(row[:-1],V((0,0,0)))/9
        bands.append([p+(p-mid).normalized()*extra for p in row])
    return bands


def teeth(x,y,z,w,count):
    last=None
    for i in range(count):
        t=i/(count-1)
        p=V((x+w*(t-.5),y-.09*cos(t*4),z-(.59 if w>5 else .45)*sin(pi*t)))
        if last is not None:knotCord([last,p],.041,D,4,1.27)
        if i==0 or i==count-1:
            # Recess both ends into the beam or the flanking gateposts.
            attach=V((x+(.23 if i else -.23),-1.54,z-.13)) if w<3 else p+V((0,.56,.082))
            knotCord([p,attach],.044,D)
        last=p
        b=p+V((U(-.047,.047),-.031,-U(.09,.28)))
        r=U(.089,.143)
        h=r*U(3.42,5.15)
        # The twine returns over the tendon. A swollen root sits above a hooked crown.
        knotCord([b+V((.052,.018,-.036)),p+V((.035,.046,-.009)),p+V((0,-.007,.059)),
                  p+V((-.041,-.066,-.016)),b+V((-.041,-.057,-.035))],.023,H,4,.83)
        drift=U(-.19,.21)
        curl=[-.26,.24,.13,-.15,.24,-.27,-.105,.26,-.31,.126,.22,-.17,.24][i]
        twist=sin(4.38*i+x)
        rows=[]
        for depth,rad in [(-.04,.62),(.074,1.04),(.18,.84),(.255,1),(.49,.79),(.79,.39),(1,.039)]:
            center=b+V((h*(drift*depth-curl*sin(pi*depth)*min(1,.31+depth*1.33)),-h*(.08*depth+.17*twist*depth**3),-depth*h))
            rows.append([center+V((cos(a)*rad*r*(1+.12*twist),-sin(a)*rad*r*.76,r*.21*sin(a+depth*3)*rad))
                         for a in [j*tau/6+drift for j in range(7)]])
        cap(rows[0][:-1][::-1],J)
        skin(rows[:3],J,U(0,2),tones=[.74,1.21,.53])
        skin(rows[2:],I,U(0,2),U(0,2),tones=[.6,1.03,1.12,1.2,1.06],marks=[0,.21,.48,.83,1])
        cap(rows[-1][:-1],I)
def tusk(x,y,z,s,scale):
    rows=[]
    # The flattened inner face twists outwards as the tip curls over.
    drift=wear.uniform(-.4,.42)
    reach=wear.uniform(.76,1.06)
    lift=wear.uniform(.8,1.19)
    for a,h,r,tilt in [(0,-.21,.41,0),(.02,.19,.56,.07),(.055,.42,.43,.19),
                       (.23,.96,.36,.42),(.63,1.58,.336,.72),(1.11,2.05,.21,1.01),
                       (1.74,2.32,.128,1.36),(2.31,2.34,.049,1.72),(2.58,2.26,.008,1.89)]:
        row=[]
        for i in range(9):
            theta=i*tau/8+drift*h*.48
            u=r*cos(theta)*(.89 if i%8==3 else 1.02)
            v=r*sin(theta)*(.82+.11*sin(theta*3))
            row.append(V((x+s*scale*(a*reach+cos(tilt)*u),y+scale*(v+drift*h*.53),z+scale*(lift*h-sin(tilt)*u))))
        rows.append(row if s>0 else row[::-1])
    skin(rows[:3],J)
    skin(rows[2:],I,tones=[.68,.97,1,1.12,1.09,1.21,1.12],marks=[0,.3,.52,.73,.89,.96,1])
    cap(rows[0][:-1][::-1],J);cap(rows[-1][:-1],I)
def gateSeat(side):
    # A battered stone toe continues the tower footing down below the bank.
    # Keep the heel of the rib embedded while exposing its swollen shoulder.
    origin=V((4.83*side,-1.93,0))
    rim=[(-1,-.24),(-.68,-.89),(.18,-.95),(.97,-.71),(1.28,-.05),
         (1.25,.85),(.39,1.11),(-.6,.89),(-1.03,.36)]
    if side<0:rim.reverse()
    rows=[]
    for z,w in [(-2.6,1.11),(.36,1),(.57,1.03),(.72,.89)]:
        rows.append([origin+V((side*x*w,y*w,z+.042*sin(4*x+y+side))) for x,y in rim+[rim[0]]])
    skin(rows,S,.85*side,.42,tones=[.59,.89,1.19,1.31])
    cap(rows[-1][:-1],S,1.12)
    cap(rows[0][:-1][::-1],S,.61)

def gateWrap(side,rings,t):
    # Follow the swept bone on one side and the leaning, tapered upright on
    # the other. The two straight runs are common tangents to those sections.
    bone=ribBand(rings[1:],t)
    post=[]
    for row,lift in zip(bone,(-.005,.034,.041,-.006)):
        z=sum(p.z for p in row[:-1])/9+.091*side
        u=(z+.55)/8.95
        center=V((side*(5.8+.51*u),-1.53-.92*(1-u),z))
        post.append([center+arc(.51*(1-.16*u)+lift,tau*j/8,.025*sin(tau*j/8+t*7)) for j in range(9)])
    cinch([bone,post],(U(0,1.8),U(0,1.8)),False)

# Gate reclaimed from a giant rib cage.
for s in [-1,1]:
    x=s*5.8
    turn(x,0,[(2.2,-2.6),(2.2,1.3),(2,1.6)],S,9)
    turn(x,0,[(1.99,1.42),(1.7,4.9),(1.35,6.65),(1.58,6.9)],C,9)
    turn(x,0,[(1.7,5.75),(1.85,6.3),(1.82,6.5)],S,9)
    timber(x,-1.53,8.4,.51,-.55,s*.51,1.27,foot=-.92)
    for a in [-1,1]:
        timber(x+a*1.31,-1.11,6.45,.28,-.42,a*.28,.5)
        tusk(x+a*.86,-.3,6.81,a,.94)
    rod((x,-1.21,3.8),(s*2,-1.21,7.62),.34)
    gateSeat(s)
    rings=rib(x-1.26*s,-2.01,.35,-s,1.37+.08*s,.02)
    for t in [.087,.342,.612]:
        # Preserve the material sequence of the other structures.
        for j in range(2):R(0,3.6)
        wear.uniform(.81,1.13)
        gateWrap(s,rings,t)
    teeth(x,-2.38,5.92,2.17,6)
for s in [-1,1]:
    for j in [-1,1]:
        for offset in [-.13,.12]:
            strap([(6.24*s+offset+f,y,7.71-s*.069+f*j*.56) for f,y in
                   [(-.68,-1),(-.58,-1.48),(-.34,-1.98),(0,-2.12+.045*j),(.34,-1.98),(.58,-1.48),(.68,-1)]],
                  .181,tint=1+.18*j)
            x=s*(4.83+j*.19)
            z=7.37-x*.01125
            wrap((x,-1,z),(x+.155,-1,z-.002),.394-.004375*x,H)
for i in range(2):
    rod((-8,-1,7.46+i*.68),(8,-1,7.28+i*.68),.41,W,.34,10)

teeth(0,-1.59,7.18,6.18,13)
finish("RibGate")
# Wattle palisade, made in 12 m lengths.
block(0,0,-.66,12,1.87,3.31,S,taper=.87)
block(0,0,1.28,11.97,1.44,1.06,C,taper=.8)
for i in range(18):
    x=(i-8.5)*.665;h=R(2.52,3.46)+.72*cos(i*.73)
    timber(x,R(-.23,.23),h,R(.31,.42),1.15,R(-.17,.17),R(.3,.91))
for y in [-.54,.54]:rod((-6,y,2.19),(6,y,1.93),.16)
for x in [-5.5,0,5.5]:
    for s in [-1,1]:rod((x,s*1.4,-.88),(x,s*.54,2.61),.24)
finish("Stavewall")
def flake(pos,size,k=K,yaw=0,roll=0,pitch=0,n=7):
    # Battered arrises, one long shear plane and an off-centre crown.
    from mathutils import Euler
    m=Euler((pitch,roll,yaw)).to_matrix()
    w,d,h=size
    points=[(sin(a)*w*.5*wear.uniform(.9,1.21),-cos(a)*d*.5*wear.uniform(.92,1.19))
            for a in [(i+wear.uniform(-.18,.18))*tau/n for i in range(n)]]
    rows=[]
    for z,f in [(-.51,.84),(.16,1),(.48,.79)]:
        row=[V(pos)+m@V((x*f+.086*z*w,y*f+.041*z*d,(z+wear.uniform(-.13,.13))*h)) for x,y in points]
        rows.append(row+[row[0]])
    tone=wear.uniform(.8,1.12)
    skin(rows,k,wear.uniform(0,3),wear.uniform(0,3),value=tone)
    for idx,order in [(0,-1),(2,1)]:
        row=rows[idx][::order]
        center=sum(row[:-1],V())/n
        for a,b in zip(row,row[1:]):face([a,b,center],k,value=tone)

# Broken rammed-earth parapet. Draw the fracture in elevation from both sides.
# A deep shear at the left reveals stakes and wicker inside the daub.
breakline=[(-5.99,3.05),(-5.76,3.45),(-4.81,3.52),(-3.8,3.37),(-3.09,3.44),
           (-2.62,3.16),(-2.52,2.76),(-2.38,2.63),(-2.16,2.18),(-1.69,2.08),
           (-1.45,1.69),(-.86,1.44),(-.42,1.51),(.11,1.19),(.86,1.13),
           (1.44,1.46),(1.87,1.4),(2.56,1.93),(3.02,2.01),(3.26,2.52),
           (3.85,2.74),(4.02,3.04),(4.88,3.11),(5.68,2.93),(5.99,2.56)]
# Cut the undercut back to avoid overlapping the internal faces.
profiles=[]
for i,(x,h) in enumerate(breakline):
    y=.105*sin(x*1.63)
    ridge=wear.uniform(.42,.67)
    base=x
    profiles.append([V((base,y-.87,.31)),V((x,y-.79,h-.31)),
                     V((x,y-ridge,h-.04)),V((x+.025,y+.11,h+.076)),
                     V((base,y+ridge,h+wear.uniform(-.25,.15))),V((base,y+.84,.31))])
for j in range(5):
    for i,(aa,bb) in enumerate(zip(profiles,profiles[1:])):
        pts=[aa[j],bb[j],bb[j+1],aa[j+1]]
        k=K if j in [2,3] and i in [6,7,12,14,18] else C
        # Height is the datum for both exposed faces of the wall.
        x=(pts[1]-pts[0]).normalized()
        y=normal(pts).cross(x)
        uv=[(p.dot(x),p.dot(y)) for p in pts]
        if j in [0,4]:
            up=V((0,0,1));u=up.cross(normal(pts)).normalized();v=normal(pts).cross(u)
            uv=[(aa[j].x*(1 if j==0 else -1)+(p-aa[j]).dot(u),aa[j].z+(p-aa[j]).dot(v)) for p in pts]
        face(pts,k,uv,[.89,.99,1.25,1.16,.97][j])
# Close the underside inside the stone footing. Traverse the two end
# profiles in opposite directions so both caps face out of the wall.
for aa,bb in zip(profiles,profiles[1:]):
    bottom=[aa[-1],bb[-1],bb[0],aa[0]]
    face(bottom,C,[(p.x,-p.y) for p in bottom])
for side,end in [(-1,profiles[0]),(1,profiles[-1][::-1])]:
    mid=sum(end,V())/len(end)
    for a,b in zip(end,end[1:]+end[:1]):
        pts=[a,b,mid]
        assert side*normal(pts).x>0, "Inward Breach end cap"
        face(pts,C,[(side*p.y,p.z) for p in pts])
block(0,0,-1.02,12,1.98,3.09,S,taper=.95)
for x,z,w,tilt in [(-4.98,3.53,2.41,.03),(-3.34,3.48,1.47,.15),(4.87,3.09,2.26,.09)]:
    flake((x,.03,z),(w,2.07,.49),K,.073,tilt,-.082,8)
for x,h,skew in [(-5.4,3.47,-.23),(-3.13,3.64,.23),(3.72,3.22,.42),(5.52,2.95,-.11)]:
    y=-.86
    rod((x,y,-.18),(x+skew,y+.18,h),.195,W,.133,7)
    wrap((x+skew*.77,y+.14,h-.83),(x+skew*.84,y+.16,h-.54),.18,D,7)
    flake((x-.08,y,.38),(.98,.82,1.11),K,.12,-skew)
for x,z,dx in [(-2.01,2.38,.34),(-1.41,1.97,.12),(2.51,2.22,-.47)]:
    rod((x,-.38,.87),(x+dx,-.57,z),.126,W,.061,6)
    rod((x+dx,-.57,z),(x+dx+.071,-.53,z+.22),.075,W,.009,5)
for z in [1.85,2.13]:
    rod((-3.2,-.75,z+.36),(-1.46,-.67,z-.21),.063,W,.041,6)
for i in range(8):
    x=-5.51+i*1.51
    flake((x,-.8,.49+wear.uniform(-.09,.08)),(1.79,.75,.5),K,wear.uniform(-.16,.16),wear.uniform(-.18,.16))
for x,y,z,w,h,a in [(-1.39,-.87,.81,1.53,.64,.62),(.6,-.96,.55,1.49,.81,-.34),
                       (1.84,-.81,.82,1.36,.84,-.51),(-2.31,-1.16,.2,1.03,.73,.15)]:
    flake((x,y,z),(w,1.07,h),C if x>.1 else K,.39,a,.27)
for i in range(10):
    x=wear.uniform(-2.9,2.16)
    flake((x,wear.uniform(-1.59,-1.2),.071),(wear.uniform(.25,.75),.48,wear.uniform(.24,.51)),K if i%3 else C,x,.13,.32,5)
finish("Breach")



def lodge(openwork):
    n=16
    for i in range(n):
        a,b=i*tau/n,(i+1)*tau/n
        if not (i+2)%4 or i%4==2:
            timber(*arc(6,a,0)[:2],4.89,.28,-.96,0,.62)
        if i%8 not in (0,7) and (not openwork or i in (2,3,10,11)):
            for r,l,h,k in [(6.28,-1.8,1.14,S),(6.12,1.08,3.98,C),(6.23,3.72,4.17,W)]:
                rows=[]
                for z,s in [(l,r),(h,r-.13),(h,r-.69),(l,r-.67)]:
                    rows.append([arc(s,a+v*(b-a),z) for v in [0,1]])
                skin(rows+[rows[0]],k,i*2.39,l,across=k==W)
                cap([q[0] for q in rows],k);cap([q[1] for q in rows[::-1]],k)
    for i in range(8):
        a=i*tau/8
        if i%4:
            p=arc(6.99,a,4.47);rod(arc(7.53,a,-1.34),p,.29,W,.21)
            rod(p,arc(7.44,a,4.82),.24,H,.034)
        for j in [0,1]:
            b=a+j*pi/8
            rod(arc(7.5,b,4.14),arc(1.16,b,7.07),.16)
            rod(arc(7.31,b,4.14),arc(7.31,b+pi/8,4.14),.125)
    for i in range(16):
        a=i*tau/16
        if openwork and i in (4,5,10):continue
        def sheet(r,z,dip):
            return [arc(r+sin(pi*j/4)*.07,a+j*tau/64,z-dip*sin(pi*j/4)) for j in range(5)]
        skin([sheet(7.26,4.08,.43),sheet(5.61,4.49,.31),sheet(3.26,5.61,.28),sheet(1.15,7.13,.07)],H,i*.92,value=wear.uniform(.92,1.17)*(.59 if i%5 in (1,4) else 1),tones=[.78,1.09,1,.63])
        skin([sheet(7.28,3.71,.48),sheet(7.26,4.08,.43)],D,i*.37,.89,tones=[.63,1.13],marks=[0,1])
        # Fold the hide over a dark hem. Interrupted pairs of pale sinew stitches follow its sag.
        skin([sheet(7.315,3.74,.48),sheet(7.31,3.82,.47)],H,i*.67,value=1.21)
        for j in [1,3,6]:
            t=(j+wear.uniform(-.15,.15))/8
            z=4.08-.43*sin(pi*t)
            b=a+t*tau/16
            knotCord([arc(7.249,b-.012,z-.164),arc(7.377,b-.006,z-.114),
                      arc(7.354,b+.008,z+.051),arc(7.169,b+.011,z+.085)],.026,I,3,.84)

        for j in range(2):
            rod(arc([7.29,5.64][j],a,[4.1,4.51][j]),arc([5.64,3.27][j],a,[4.51,5.63][j]),.057,W)
    for i in range(8):
        a=i*tau/8
        if i%4:
            wrap(arc(7.09,a,3.47),arc(7.061,a,3.76),.28,D)
            wrap(arc(7.05,a,3.79),arc(7.04,a,3.88),.291,H)
    turn(0,0,[(1.16,6.71),(1.41,7.28),(1.28,7.65),(.89,7.63),(.83,6.72),(1.16,6.71)],C,12,closed=False)
    turn(0,0,[(1.34,7.48),(1.43,7.56),(1.43,7.67),(1.27,7.73),(.9,7.69),(.89,7.62)],K,12,closed=False)
    for i in range(16):
        if openwork and i in (4,5,10):continue
        a=i*tau/16
        wrap(arc(7.46,a,4.158),arc(7.24,a,4.26),.196,D,7)
    for s in [-1,1]:
        rib(5.45*s,-4.73,.04,-s,1.18,-.1)
        for t in [-1,1]:
            timber(2.66*s,6.11*t,5.12,.33,-1,s*.14,.83)
            rod((2.66*s,6.09*t,2.7),(1.54*s,6.09*t,4.19),.19)
        rod((-3.16,6.13*s,4.17),(3.16,6.13*s,4.24),.28)
    teeth(0,-6.46,4.26,4.96,9)
    finish('DryingCourt' if openwork else 'Roundhouse')
lodge(False);lodge(True)
# A hand-coiled shell. The centre wanders as the weight settles and the
# shoulder is pulled into a lip. Individual coping stones follow that lip.


def furnace(name,style):
    n=17
    shift=[.54,-.61,.24][style]
    summit=[11.02,10.39,8.62][style]
    throat=[1.57,1.88,2.1][style]
    def coil(r,z,n=n):
        def point(i):
            a=tau*i/n+.09
            weight=max(.0,min(1,(z+.1)*.31))
            rise=max(0,(z-3.8)/(summit-3.8))
            radial=r*(1+weight*(.039*sin(3*a+style)+.027*cos(5*a-z*.32)+.024*sin(a*2+z*.51)))
            sag=weight*(.119*sin(2*a+.62*z)+.083*cos(5*a-1.2)+rise*.32*sin(a-.83+style))
            return arc(radial,a,z+sag)+V((shift*rise-.16*sin(z*.6),.25*rise+.073*sin(z),0))
        return [point(i) for i in range(n+1)]
    def clay(profile,k,n=n,close=False):
        rows=[coil(r,z,n) for r,z in profile]
        skin(rows,k,u=.91,v=.22)
        if close:
            cap(rows[0][:-1][::-1],k)
            cap(rows[-1][:-1],k)
    clay([(4.48,-2.6),(4.41,.54),(4.19,.98)],S,close=True)
    clay([(4.03,.68),(4.22,1.71),(4.06,3.03),(3.71,4.46),(3.08,5.34),
          (2.43+style*.16,6.04),(throat+.17,6.87),(throat-.16,max(7.18,summit-1.35)),
          (throat+.11,summit-.36),(throat+.19,summit-.04),
          (throat-.28,summit+.06),(throat-.49,summit-.72)],C)
    clay([(throat-.5,summit-.84),(throat-.33,summit-.57)],E,close=True)
    clay([(throat+.04,summit-.99),(throat+.26,summit-.73),
          (throat+.31,summit-.46),(throat+.13,summit-.32)],A)
    clay([(throat+.18,summit-.83),(throat+.32,summit-.74),(throat+.29,summit-.64)],K)
    # Two ridges from a different coil of clay sag across the base of the throat.
    if style!=2:
        clay([(throat+.14,6.64),(throat+.42,6.91),(throat+.3,7.13),(throat+.11,7.24)],K)
        clay([(throat+.17,7.17),(throat+.23,7.31),(throat+.072,7.49)],A)
    # Ash-blackened broken chimney crown, missing a low wedge on the far side.
    cnt=[10,11,12][style]
    lip=coil(throat-.028,summit,cnt)
    for i,(a,b) in enumerate(zip(lip,lip[1:])):
        angle=(i+.5)*tau/cnt+.09
        h=wear.uniform(.53,.94) if i!=cnt-3 else .33
        flake((a+b)*.5+V((0,0,h*.23)),((b-a).length*1.43,1.06,h),K,angle,
              wear.uniform(-.19,.19),wear.uniform(-.23,.22),6)
    # Slanted clay piers spread the thrust into a toe of piled stone.
    for i,a in enumerate([.84,1.61,2.66,3.58,4.28,5.31]):
        rise=[4.74,5.54,4.94,5.91,4.23,5.31][i]
        rows=[]
        for r,z,w,d in [(3.91,.45,.91,.56),(4,1.29,.71,.53),(3.71,3.32,.55,.53),(3.02,rise-.58,.47,.43),(2.54,rise,.26,.34)]:
            angle=a+sin(z+2*i)*.05
            t=V((cos(angle),sin(angle),0));front=arc(1,angle,0)
            rows.append([arc(r,angle,z)+t*(w*sin(j*tau/7))+front*(d*cos(j*tau/7)) for j in range(8)])
        skin(rows,C,i*.54,value=.84)
        cap(rows[-1][:-1],K)
        for j in range(2):
            flake(arc(4.11-j*.07,a,.62+j*.71),(1.73-j*.4,1.34-j*.16,.97),K,a,.19*sin(i),.08)
    # A pitched side draught and a much shorter flue, built on different days.
    for s in ([-1,1] if style==0 else [1] if style==1 else []):
        top=(8.76 if s<0 else 6.72)+style*1.46
        def cheek(profile,k,seal=False):
            rows=[]
            for r,z in profile:
                skew=(z-3.2)/(top-3.2)
                center=V((s*(2.33+.42*skew+.66*skew**3),s*.69+.22-.54*skew*skew,z))
                rows.append([center+arc(r*(1+.088*sin(3*i*tau/10+skew)+.043*sin(4*i*tau/10)),i*tau/10,.256*sin(i*tau/10+s*1.36)+.081*sin(4*i*tau/10)) for i in range(11)])
            skin(rows,k)
            if seal:cap(rows[-1][:-1],k)
        cheek([(1.55,3.14),(1.19,5.17),(.67,top-1.03),(.97,top-.39),(1.13,top),(.64,top+.06),(.49,top-.47)],C)
        cheek([(.82,top-.82),(1.07,top-.55),(1.19,top-.23),(1.09,top-.13)],A)
        cheek([(.85,top-.88),(1.072,top-.612),(1.123,top-.51)],K)
        cheek([(.59,top-.43),(.55,top-.34)],E,True)
    for s in [-1,1]:
        rib(s*3.19,-2.63,.92,-s,1.35,.074)
        flake((s*3.25,-2.52,.89),(1.52,1.41,1.37),K,.13,s*.16)
    # Firebox voussoirs. Tuck the back into the kiln, bevel each exposed edge.
    for j in range(11):
        a=pi*(j+.21*sin(j*pi*6/11))/11;b=pi*(j+1+.21*sin((j+1)*pi*6/11))/11
        outer=2.81 if j==5 else wear.uniform(2.18,2.47)
        front=-4.99 if j==5 else wear.uniform(-4.87,-4.74)
        def brick(y,inset):
            return [V((r*cos(t)-.18*sin(t),y,1.03+r*sin(t)*1.065)) for t,r in [
                (a+inset*.48,1.6+inset),(a+inset*.48,outer-inset),
                (b-inset*.48,outer-inset),(b-inset*.48,1.6+inset)]]
        p,q,t=brick(front,.068),brick(front+.082,0),brick(-2.92,0)
        face(p,K,value=[.61,1.15,1.24,.75]);cap(t[::-1],K)
        skin([q+[q[0]],p+[p[0]]],K,j*.32,value=1.38)
        skin([t+[t[0]],q+[q[0]]],K,j*.32,tones=[.42,.91])
    for r,y,k in [(1.71,-4.3,A),(1.46,-4.33,E)]:
        cap([(r*cos(i*pi/14),y,1+r*sin(i*pi/14)) for i in range(15)],k)
    for i in range(3):
        z=1.04+i*.36
        knotCord([(-1.58,-4.52,z),(-.63,-4.58,z-.061),(.52,-4.56,z+.025),
                  (1.58,-4.49,z+(.16 if i==2 else -.05))],[.115,.092,.079,.12],A,7)
        for s in [-1,1]:
            block(1.385*s,-4.53,z+.037*s*(i-1),.207,.292,.226,A,.047)
    for j in range(9):
        x=(j-4)*.31
        block(x,-4.51,1.09,.34,wear.uniform(.39,.62),wear.uniform(.18,.39),A,wear.uniform(-.34,.34),.73)
        if j%2:rod((x-.17,-4.68,1.24),(x+.26,-4.61,1.49),.07,E,.032,6)
    block(0,-4.37,.15,4.73,2.17,1.6,S)
    for i in [-1,0,1]:flake((i*1.53,-4.48,.87),(2.02,2.36,.32),K,.08,.034*i,.015,8)
    finish(name)
for style,name in enumerate(('MotherKiln','BellKiln','PitKiln')):furnace(name,style)
# 44 m trestle bridge. Four low rails and one open drop per side.
for i in range(74):
    x=(i-36.5)*44/74
    block(x,R(-.13,.13),R(-.18,-.152),.57,R(6.89,7.46),.34,W,R(-.009,.009))
for s in [-1,1]:
    for y in [s*2.7,s*.86]:rod((-22,y,-.62),(22,y,-.62),.43)
    block(s*19.3,0,-8.04,5.12,7.11,14.4,S,taper=.93)
    for i in range(9):
        x=(i-4)*5.21;y=3.19*s
        timber(x,y,1.53 if i%4 else 2.43,.26,-1.62,0,.41)
        if i==0 or i==8:rib(x,y,-.2,1 if x<0 else -1,.95,.07*s)
        for z in [.48,1.04]:
            wrap((x,y,z-.117),(x+.018,y,z+.107),.282,D,8,False)
        if i in (1,3,5,7):
            for z in [-1.76,-1.48,-1.19]:wrap((x,y,z),(x,y,z+.226),.448,D,9,z==-1.48)
            for side in [-1,1]:
                for direction in [-1,1]:
                    strap([(x+direction*f,y+side*bulge,-1.21+f*1.4)
                          for f,bulge in [(-.4,.084),(-.26,.392),(0,.474+direction*.018),(.26,.395),(.391,.073)]],
                          .15,(0,side,0),1.33)
            rod((x,y,-24.8),(x,y,-.64),.53,W,.4)
            for a in [-1,1]:rod((x,y,-5.94),(x+a*4.62,y,-.64),.24)
            rod((x,y,-7),(x,-y,-1),.25)
        if i<8 and i!=(4 if s==1 else 2):
            for z,r in [(.46,.102),(1.06,.137)]:
                rod((x,y,z),(x+2.6,y,z-.19),r)
                rod((x+2.6,y,z-.19),(x+5.22,y,z),r)
finish('QuenchSpan')
# Three thrown silhouettes. Shape and wear follow the foot, belly, handle seats,
# shoulder, compressed neck, rolled lip and dark interior in that order.

def pot(x,y,h,belly,neck,opening,style):
    n=[14,12,11][style]
    shoulder=[.618,.53,.49][style]
    phase=style*2.28
    def loop(r,z):
        row=[]
        for i in range(n+1):
            a=i*tau/n
            w=r*h*(1+.025*sin(3*a+phase+z)+.014*sin(5*a+.3))
            lift=.012*sin(2*a+phase)*z+.008*cos(3*a+phase+z)
            row.append(arc(w,a,h*(z+lift))+V((x+.027*h*sin(phase+z*2),y+.014*h*z,0)))
        return row
    profile=[(.548*belly,-.069),(.62*belly,.059),(.559*belly,.093),(.813*belly,.19),
             (belly*.962,.315),(belly,.43),(.976*belly,shoulder),
             (.925*belly,shoulder+.068),((neck+belly)*.49,.763 if style!=2 else .706),
             (neck,.825),(neck*.97,.895),(opening+.028,.914),
             (opening+.044,.953),(opening+.025,.995),(opening-.019,1.001),
             (opening-.041,.963),(neck-.034,.868),(.89*belly,.51)]
    tones=[.32,.82,.58,.97,1.08,.95,.99,1.29,1.12,.73,.51,.71,1.22,1.43,1.16,.49,.21,.1]
    rows=[loop(r,z) for r,z in profile]
    skin(rows,L,style*.47,.15,tones=tones,marks=[max(0,z) for r,z in profile],value=[1,.73,1.11][style])
    cap(rows[0][:-1][::-1],L,.33);cap(rows[-1][:-1],L,.13)
    if style<2:
        # Loop handles widen as the clay is pressed back into the shoulder.
        for side in ([1,-1] if not style else [1]):
            direction=V((side*.967,-.255,0))
            path=[(neck*.79,.842),(neck+.055,.866),(neck+.146,.885),
                  (belly+.016,.876),(belly+.077,.843),(belly+.109,.789),
                  (belly+.111,.739),(belly+.091,.685),(belly+.041,.621),(.92*belly,.554)]
            points=[V((x+.027*h*sin(phase+2*z),y+.014*h*z,h*z))+direction*(r*h) for r,z in path]
            knotCord(points,[u*h for u in [.087,.061,.047,.041,.04,.041,.042,.045,.055,.08]],L,6,.93)
        # A narrow binding hangs below the shoulder, with loops at the seam.
        belt=[loop(belly+extra,z) for z,extra in [(.43,-.004),(.449,.016),(.51,.015),(.527,-.014)]]
        skin(belt,D,.84*style,.23,tones=[.42,1.08,1.14,.54],marks=[0,.15,.85,1])
        for delta in [-.025,.029]:
            a=.24+delta if not style else -.39+delta
            knotCord([arc((belly+extra)*h,a+.05*t,h*t)+V((x+.027*h*sin(phase+1),y,0))
                      for t,extra in [(.412,-.012),(.453,.019),(.518,.023),(.546,-.022)]],.014*h,H,5)
    else:
        skin([loop(neck*.982,.845),loop(neck+.017,.88),loop(neck,.899)],L,.7,.37,tones=[.51,1.33,.77])
pot(-.52,.25,1.44,.407,.182,.221,0)
pot(.587,.385,1.08,.373,.135,.17,1)
pot(.17,-.54,.552,.613,.37,.43,2)
finish("SlipJars")

for i in range(4):
    for j in range(6-i):
        y=(j-2.5+i*.5)*.44
        rod((-1.62+R(-.23,.16),y,.17+i*.39),(R(1.26,1.84),y,.17+i*.39),R(.19,.236),W,n=7)
for x in [-1.06,1.06]:
    for s in [-1,1]:
        strap([(x,s*y,z) for y,z in [(1.18,-.056),(1.321,.238),(1.1,.652),(.905,1.032),(.623,1.471),(.43,1.552),(-.013,1.564)]],
              .128,(0,s,.41),1.15)
    knotCord([(x-.13,-.13,1.491),(x,.02,1.61),(x+.118,.034,1.48)],.049,H,6)
finish("KilnFuel")
# The two shelves carry nesting bowls and deep pressed stamp moulds.
for x in [-1.91,1.91]:
    timber(x,0,2.14,.154,-.64)
    for z in [.59,1.37]:
        knotCord([(x*.819,-.39,z-.1),(x,-.06,z-.35),(x,.431,z-.108)],.081,W)
        wrap((x,0,z-.21),(x,0,z-.115),.175,D,8)
for step,z in enumerate([.59,1.37]):
    block(0,0,z,3.9,1.23,.21,W)
    for j in range(5):
        x=(j-2)*.69+U(-.021,.021)
        y=U(-.19,.163)
        radius=U(.258,.314)
        height=(.197 if step else .134)*U(.92,1.2)
        rows=[[arc(w*radius,i*tau/9,z+.107+height*(f+.043*sin(i*tau*2/9)))+V((x,y,0)) for i in range(10)]
              for w,f in [(.48,-.04),(.62,.11),(1,.79),(.95,1),(.789,.91),(.52,.34)]]
        skin(rows,L,U(0,1.7),U(0,1.7),tones=[.47,.75,.89,1.36,.87,.4],marks=[0,.17,.62,.94,1,1])
        cap(rows[-1][:-1],A,.92)
        cap(rows[0][:-1][::-1],L)
finish("MoldRack")

def boundRibs(reduced):
    for i in range(3):
        x=(i-1)*.89
        cuffs=rib(x,i*.39,.06,1,[1.23,.93,.61][i],.06,pairedLift=[0,.12,.31][i])
        # Stagger the long turns. The middle bone shares one with each neighbour.
        grain=[(U(0,1.8),U(0,1.8)) for _ in range(3)]
        if i==0:cinch([cuffs[1]],grain[1],reduced)
        else:loop,spans=cinch([previous[i-1],cuffs[i-1]],grain[i-1],reduced)
        if i==2:cinch([cuffs[0]],grain[0],reduced)
        previous=cuffs
        y=.57*i+.24
        h=1.96-i*.38
        if reduced:
            # Replace the three knotted turns on each stake by one broad cuff.
            shaft=[[arc(r,j*tau/6,z)+V((u,y,0)) for j in range(7)]
                   for u,r,z in [(x,.21,-1.44),(x-.12,.176,h)]]
            skin(shaft,W,*grain[0])
            cap(shaft[-1][:-1],W)
            edge=[[arc(.211,j*tau/6,z)+V((x-.11,y,0)) for j in range(7)] for z in (h-.46,h-.16,h-.04)]
            skin(edge[:2],D,*grain[2],marks=[0,1])
            skin(edge[1:],H,*grain[2],value=.62)
            rod((x-.12,y,h-.02),(x-.12,y,h+.16),.16,I,.012,5)
        else:
            timber(x,y,h,.21,-1.44,-.12,.16)
        if i:
            # Two narrow frapping turns hug the free span. Each closes on the
            # underside so that there is no cut end or unsupported tab.
            assert len(spans)==2
            k=min(spans,key=lambda j:loop[1][j].y+loop[1][j+1].y)
            for at in (.43,.51):
                inset=U(.014,.022)
                tint=U(1.13,1.47)
                if reduced:continue
                a,b,c,d=[row[k].lerp(row[k+1],at) for row in loop]
                out=(b+c-a-d).normalized()*inset
                along=(loop[1][k+1]-loop[1][k]).normalized()*.021
                rim=[a-out,a,b+out,c+out,d,d-out,a-out]
                skin([[p-along,p+along] for p in rim],D,*grain[2],value=tint,across=True)
    if not reduced:
        flake((0,.31,-.23),(3.76,1.87,1.56),K,.14,.081,-.12,9)
    else:
        # Copy the stone unchanged so the contact edge stays put across LODs.
        base=assets["RibLash"].data
        for f in base.polygons:
            if base.materials[f.material_index].name==K:
                face([base.vertices[j].co for j in f.vertices],K,
                     [base.uv_layers.active.data[j].uv*repeat[K] for j in f.loop_indices])
    finish('RibLashFar' if reduced else 'RibLash')

boundRibs(False)
states=[rng.getstate() for rng in (random,patina,wear)]
boundRibs(True)
for rng,state in zip((random,patina,wear),states):rng.setstate(state)
# Pelt resting on a stuffed hide with a turned-back, stitched foot.
# Each edge sags separately and the headrest compresses under both ties.

def sleeper():
    stations=[(-1.6,.69,.135),(-1.49,.89,.19),(-1.14,.975,.18),(-.66,.924,.151),
              (-.21,.961,.104),(.28,.934,.126),(.58,.97,.148),(.87,.951,.143),
              (1.36,.89,.121),(1.49,.69,.074)]
    rows=[]
    for y,w,z in stations:
        row=[]
        # Order the cross section counter-clockwise when viewed from the head.
        for f,dz in [(-.9,-.22),(-1,-.085),(-.95,.008),(-.81,.047),(-.56,.011),
                     (-.28,-.013),(.16,-.016),(.47,.017),(.79,.056),(.96,.019),(1,-.062),(.92,-.22)]:
            row.append(V((f*w+.036*sin(4*y+f),y+.063*sin(f*4.4+2*y),z+dz+.022*cos(f*7.4+4*y))))
        rows.append(row)
    skin(rows,D,.43,.12,value=.92)
    cap(rows[0][::-1],D,.72);cap(rows[-1],D,.72)
    # A tawny lining follows the compression of the mat.
    fur=[]
    for j,row in enumerate(rows[1:-1]):
        line=[]
        for i,p in enumerate(row[3:9]):
            line.append(p+V((U(-.04,.04),U(-.043,.043),.046+U(-.005,.013))))
        fur.append(line)
    skin(fur,F,.11,.27,tones=[.38,.66,.73,.52,.77,.67,.41,.29])
    # A folded flap with a high, uneven leading edge and a welt.
    foot=[]
    for y,w,z in [(-1.55,.69,.014),(-1.56,.86,.188),(-1.465,.89,.298),(-1.16,.935,.32),(-.991,.913,.34),(-.936,.897,.296),(-.895,.84,.209)]:
        foot.append([V((f*w,y+.053*cos(f*4)+.115*f,z+.041*sin(f*5+2*y))) for f in [-1,-.69,-.32,.06,.43,.76,1]])
    skin(foot,H,.55,.48,tones=[.38,.76,1.21,.87,1.27,1.01,.48])
    for i in [0,-1]:
        edge=[row[i] for row in foot]
        cap(edge if i==0 else edge[::-1],D)
    skin([[p+V((0,0,.014)) for p in row] for row in foot[4:6]],D,.27,.3,marks=[0,1])
    for s in [-1,1]:
        # Whip stitches turn over the raised seam and bite back into the hide.
        for j in range(2,7):
            p=rows[j][3 if s<0 else 8]
            knotCord([p+V((-.06*s,-.09,.013)),p+V((-.029*s,-.046,.061)),
                      p+V((.085*s,.041,.043)),p+V((.15*s,.086,-.054))],.018,I,4,.81)
    # Rolled hood. The recessed spiral shows which way the hide was wound.
    def roll(x,r):
        return [V((x,.989+sin(t)*r,.331-cos(t)*r*.892+.019*sin(x*6))) for t in [i*tau/11 for i in range(12)]]
    rolls=[roll(x,r) for x,r in [(-.999,.269),(-.91,.352),(-.724,.29),(-.49,.344),(.12,.368),
                                 (.52,.326),(.694,.285),(.89,.347),(.97,.27)]]
    skin(rolls,H,.71,.29,tones=[.79,1.1,.49,.95,1.1,1,.54,1.04,.8])
    for s in [-1,1]:
        x=-.999 if s<0 else .97
        edge=roll(x,.269)
        cap(edge[:-1] if s==1 else edge[:-1][::-1],D,.48)
        path=[]
        for i in range(15):
            a=i*.751;r=.246-.014*i
            path.append((x+s*.008,.989+r*sin(a),.333-r*.89*cos(a)))
        knotCord(path,.028,H,4,.96)
        wrap((.704*s-.066,.99,.33),(.704*s+.076,.99,.33),.332,D,11,True)
sleeper()
finish("SleepingHide")
# Hand-split footstones, an imperfect flaked perimeter and an abraded walking plane.
for j in range(3):
    for i in range(5):
        if j==2 and i in [1,4]:continue
        x=(i-2)*1.07+.27*(j%2)
        w=U(.404,.52);d=U(.286,.364);z=U(.046,.089)
        yaw=U(-.151,.151)
        corners=[(-.79,-1),(.65,-.98),(.99,-.58),(1,.64),(.61,.98),(-.82,.94),(-1,.42),(-.97,-.46)]
        ring=[V((w*(a+U(-.096,.079)),d*(b+U(-.099,.091)),0)) for a,b in corners]
        rows=[]
        for wide,h in [(.97,-.295),(1,z-.076),(.864,z)]:
            row=[V((x+wide*(p.x*cos(yaw)-p.y*sin(yaw)),j*.77-1+wide*(p.y*cos(yaw)+p.x*sin(yaw)),h+U(-.019,.019))) for p in ring]
            rows.append(row+[row[0]])
        skin(rows,K,U(0,3),U(0,3),tones=[.31,.83,1.27])
        centre=V((x,j*.77-1,z+.012))
        for a,b in zip(rows[-1],rows[-1][1:]):
            pts=[a,b,centre]
            face(pts,K,[(p.x,p.y) for p in pts],[1.11,1.11,.89])
        cap(rows[0][:-1][::-1],K)
finish("Heelstones")
for i,o in enumerate(assets.values()):
    o.location.x=i*53
    print(o.name,len(o.data.polygons))
for img in B.data.images:
    if img.filepath:img.filepath='//../../'+Path(img.filepath).relative_to(P).as_posix()
B.context.preferences.filepaths.save_version=0
B.ops.wm.save_as_mainfile(filepath=str(P/'Tools/Furnace/Kilnworks.blend'))
