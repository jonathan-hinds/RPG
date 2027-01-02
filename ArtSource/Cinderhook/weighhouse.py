"""Breach weighhouse kit. Run with Blender 5.1 from the project root."""
from pathlib import Path
from mathutils.geometry import normal

# Share the fort's material table, block builder and UV conventions.
fort = Path(__file__).with_name("fort.py").read_text(encoding="utf-8")
exec(fort[:fort.index("def houses():")])
mats.append(B.data.materials.new("Linen"))
STONE, WOOD, IRON, RED, LINEN = 0, 4, 5, 6, 7
repeat = {STONE:(3.35,3.35), WOOD:(3.6,3.6), IRON:(1.8,.9), LINEN:(3.6,3.6)}

def panel(ids, k, uv=None):
    if uv is None:
        pts=[V(verts[j]) for j in ids]
        u=(pts[1]-pts[0]).normalized()
        v=normal(pts).cross(u)
        uv=[(p.dot(u),p.dot(v)) for p in pts]
    w,h=repeat[k]
    face(ids,[(a/w,b/h) for a,b in uv],k)

def strip(rows,k,base=True,top=True):
    # Walk around the section and along the grain in metres. Unfold the
    # second triangle about the shared diagonal on bowed and twisted faces.
    n=len(rows[0])
    off=len(verts)
    for row in rows:
        assert len(row)==n
        verts.extend(row)
    u=r.uniform(0,2)
    for i in range(n):
        j=(i+1)%n
        seam=None
        for level,(lo,hi) in enumerate(zip(rows,rows[1:])):
            a,b,c,d=lo[i],lo[j],hi[j],hi[i]
            m=off+level*n
            ids=[m+i,m+j,m+j+n,m+i+n]
            # Orient the first edge across the fibres, even if the saw cut
            # is oblique. Carry the previous edge through the next bend.
            if seam is None:
                along=((d-a)+(c-b)).normalized()
                rise=(b-a).dot(along)
                run=(b-a).cross(along).length
                seam=V((u,.43)),V((u+run,.43+rise))
            ua,ub=seam
            def unfold(p,q,t,up,uq):
                axis=(q-p).normalized()
                line=(uq-up).normalized()
                return up+line*(t-p).dot(axis)+V((-line.y,line.x))*(t-p).cross(axis).length
            uc=unfold(a,b,c,ua,ub)
            ud=unfold(a,c,d,ua,uc)
            uv=[ua,ub,uc,ud]
            if abs((d-a).dot(normal([a,b,c])))>.0001:
                for tri in ((0,1,2),(0,2,3)):
                    panel([ids[t] for t in tri],k,[uv[t] for t in tri])
            else:
                panel(ids,k,uv)
            seam=ud,uc
        u+=(rows[0][j]-rows[0][i]).length
    if base:panel(list(range(off,off+n))[::-1],k)
    if top:
        m=off+(len(rows)-1)*n
        panel(list(range(m,m+n)),k)

def section(sides):
    if sides==4:return [(-1,-1),(1,-1),(1,1),(-1,1)]
    if sides==6:return [(-1,-.62),(-.63,-1),(1,-1),(1,.55),(.68,1),(-1,1)]
    return [(cos(i*2*pi/sides),sin(i*2*pi/sides)) for i in range(sides)]

def spar(a,b,w,d=None,tip=.88,k=WOOD,sides=4,cut=0,bend=None,base=True):
    # A split timber has a broad sawn face and a narrower, adzed end.
    a,b=V(a),V(b)
    z=(b-a).normalized()
    x=V((0,1,0)).cross(z).normalized()
    if x.length<.01:x=V((1,0,0))
    y=z.cross(x)
    d=d or w
    def row(p,f,skew):
        return [p+x*(u*w*f*.5)+y*(v*d*f*.5)+z*(skew*(u+.35*v)) for u,v in section(sides)]
    rows=[row(a,1,0)]
    if bend:rows.append(row(a.lerp(b,.52)+V(bend),.54+.46*tip,0))
    strip(rows+[row(b,tip,cut)],k,base)

def iron(x,y,z,w,d,h,angle=0):
    block(x,y,z,w,d,h,'iron',(0,angle,0))

def shoe(x,y,w):
    # The buried footing and a smaller chipped cap replace three nested boxes.
    edge=[(-.92,-.64),(-.56,-1),(.84,-.93),(1,-.34),(.87,.91),(-.78,1),(-1,.67)]
    strip([[V((x+u*w*f,y+v*w*f,z+tilt*(u-.4*v))) for u,v in edge]
           for z,f,tilt in [(-1.54,1.1,0),(.43,.96,.074),(.63,.79,.057)]],STONE,False)

def post(x,y,h,w,lean=0):
    def at(z):return x+lean*z/h
    spar((at(-.6),y,-.6),(at(h),y,h),w*1.14,w,tip=.87,sides=6,cut=.067,base=False)
    for z,scale in [(.86,1.18),(h-.48,1)]:
        iron(at(z),y,z,w*scale+.065,w*scale+.05,.17+.105*w,-lean/h)
    shoe(x,y,w*.56+.49)

def banner(x,y,z,w,drop,side,tear):
    # Deep Vs in the last two rows carry the silhouette. Fold crests
    # converge on the suspension points and billow out from the posts.
    edge=[
        [.76,.92,.78,.48,.89,1,.74,.84,.61],
        [1,.87,.52,.69,.78,.62,.85,.68,.48],
        [.66,.84,.68,.94,1,.65,.36,.83,.75],
        [.8,.64,.93,.8,.54,.63,.9,.96,.68]
    ][tear]
    idx=len(verts)
    for j,t in enumerate((0,.25,.5,.75,1)):
        for i,tail in enumerate(edge):
            u=i/8
            v=t*(1-(1-tail)*t**4)
            breeze=(.085+.052*tear)*sin(3*u+tear)*v*v+.108*v*v
            fold=(.056+.038*v)*sin(10.8*u+v*2.2+tear*.45)+.047*sin(20*u-2*v)
            verts.append((x+w*((u-.5)*(1-.089*v)+breeze),
                y+side*w*(.018+(fold+.105)*min(1,4*t)+.091*v*v),
                z-drop*v-.09*sin(pi*u)*(1-t)))
            if i and j:
                a=idx+9*j+i
                ids=[a-10,a-9,a,a-1]
                uv=[(l/8,1-q*(1-(1-edge[l])*q**4)) for l,q in
                    [(i-1,(j-1)*.25),(i,(j-1)*.25),(i,j*.25),(i-1,j*.25)]]
                # A double-sided cloth material. Face normals point outwards.
                face(ids[::side],uv[::side],RED)

def crown(x,y,z,w,tilt):
    # A short, iron-shod wedge follows the grain of each through tenon.
    spar((x,y,z-.12),(x+tilt,y,z+.48*w),w,w,.57,sides=6,cut=.085)
    iron(x,y,z-.09,w*1.1,w*1.07,.21)

start("TollFrame")
for s in (-1,1):
    h=10.58 if s<0 else 10.96
    for y in (-.98,.98):
        post(7.65*s,y,h,1.04,.25*s)
        # Broad haunch to the inside, narrower raking shore to the outside.
        spar((7.7*s,y,4.38),(4.1*s,y,8.08),.92,.65,.62,sides=6,bend=(s*.32,0,.03))
        spar((7.77*s,y,8.42),(11.1*s,y*.4,6.33),.53,.48,.74)
        iron(7.75*s,y,4.51,1.18,1.1,.41)
        crown(7.9*s,y,h-.12,.97,.13*s)
    for z in (1.44,5.2,9.3):
        spar((7.78*s,-1.74,z),(7.78*s,1.74,z),1.26,.49,1)
    for i in range(5):
        block(7.65*s+.06*sin(i),0,.83+i*.78,1.57-i*.08,1.55,.81,rot=(0,0,.045*cos(i)))
    for side in (-1,1):
        y=side*1.81
        spar((7.72*s-2,y,8.49),(7.72*s+2,y,8.49),.26,.33,.91,cut=.076)
        # Key the banner bar into the upright behind it.
        spar((7.8*s,side*1.23,8.56),(7.8*s,side*1.99,8.49),.39,.47,.93,IRON)
        for u in (-1.52,1.52):
            iron(7.72*s+u,y,8.51,.21,.45,.49)
        banner(7.72*s,y,8.44,3.14,5.77 if s<0 else 5.03,side,(s+1)+(side+1)//2)
    post(11*s,0,7.3 if s<0 else 6.8,.86,.38*s)
    top=[5.7,5.14,5.5,4.68,5.15,5.62] if s<0 else [4.46,3.23,2.63,3.33,4.14,3.8]
    for i,hp in enumerate(top):
        x=(8.35+i*.478)*s
        spar((x,.06,-1.36),(x+.09*s,.08,hp),.52,.47,.79,cut=.24*sin(3.5*i+.8),base=False)
    for z in (1.13,3.08,6.47):
        spar((7.65*s,0,z),(11.74*s,0,z-(.53 if s>0 and z==3.08 else .04)),.62,.74,.82,cut=.08)
    for side in (-1,1):
        spar((7.63*s,side*.93,1.49),(11.26*s,side*.57,6.49),.67,.51,.75)

# A sagging double truss bears on paired uprights. The scarf at the centre
# is held with iron, leaving the openings between the braces readable.
for side in (-1,1):
    y=side*.98
    for s in (-1,1):
        for z,rise in ((7.97,.24),(9.34,.69)):
            spar((0,y,z),(s*9.59,y,z+rise),.75,.8,.85,sides=6,cut=.1*s,bend=(0,0,-rise*.25))
            iron(s*8.92,y,z+rise-.1,.47,.92,.89,-s*.08)
        for j in range(3):
            x=j*2.53
            spar((s*(x+.05),y,8.01+.16*(x/8)**2),(s*(x+2.5),y,9.36+.64*((x+2.5)/9)**2),.4,.43,.81)
    iron(0,y,8.68,.61,.94,2.27)
    spar((0,y+side*.57,8.03),(0,y+side*.57,9.46),1.04,.26,.68,IRON,6)
    for s in (-1,1):
        spar((s*3.94,y+side*.43,7.76),(s*3.94,y+side*.43,9.66),.38,.21,.89,IRON)
for i in range(-7,8):
    x=i*1.22
    block(x,0,9.8+.64*(x/9)**2,1.19,3.62+.24*cos(4.4*i),.29,'wood',(0,-x*.016,0))
end()

start("TollColour")
post(0,0,7.94,.62,.17)
crown(.17,0,7.79,.78,.09)
spar((-1.84,0,6.94),(1.92,0,7.1),.46,.55,.78,sides=6,cut=-.1)
for s in (-1,1):
    spar((.12,0,5.41),(s*1.32,0,7+s*.06),.37,.3,.61)
    iron(s*1.56,0,7+s*.072,.24,.61,.53,-.046)
    # Mounting arms carry the cloth clear of the pole on both faces.
    for dx in (-1,1):
        spar((dx*1.04,0,7.1),(dx*1.04,s*.55,6.96),.165,.19,.93,IRON)
    spar((-1.42,s*.44,6.85),(1.45,s*.44,6.85),.19,.24,.91,cut=.05)
    banner(0,s*.44,6.85,2.45 if s<0 else 2.25,4.79 if s<0 else 4.34,s,1+s)
end()

start("BrokenRail")
# A cart has pulled the crosspiece out of its middle mortise. The two
# skewed posts move with it. Keep the low rail attached at both ends.
for x,h,lean,w in [(-4.49,2.66,-.11,.53),(-1.5,3.04,.065,.55),(1.46,2.16,.23,.48),(4.45,1.44,.36,.46)]:
    spar((x-lean,.03,-2.18),(x+lean,0,h),w*1.23,.58,.81,cut=.073,base=False)
    iron(x+lean*.87,0,h-.32,w+.098,.63,.27,-lean*.28)
# Deliberate notches break up the silhouette without thinning the foot.
for x,w,h,dx,split in [
    (-3.95,.55,1.88,.07,-.15),(-3.38,.61,2.37,.01,.22),(-2.75,.65,2.26,-.06,-.21),
    (-2.13,.51,1.99,.05,.05),(-.9,.69,2.23,-.04,.28),(-.23,.61,2.56,-.06,-.13),
    (.38,.62,2.28,.04,-.23),(.99,.54,1.76,.12,.28),(1.96,.4,1.45,.13,-.33),
    (2.42,.48,.8,.19,-.19),(3.3,.56,.95,.27,.29),(3.89,.64,1.24,.26,.1)]:
    spar((x,0,-1.72),(x+dx,.026*sin(x),h),w,.34,.84,cut=split,base=False)
for side in (-1,1):
    y=side*.31
    spar((-4.96,y,.44),(4.91,y,.32),.38,.34,.85,cut=.07,bend=(0,0,-.08))
    spar((-4.85,y,1.71),(1.87,y,1.62),.47,.37,.76,cut=-.21)
    spar((1.44,y,1.22),(4.94,y,.62),.31,.34,1.26,cut=.1)
    spar((-4.53,y*1.8,.31),(-1.29,y*1.8,2.37),.4,.24,.73,cut=.085)
    for x,z in [(-1.57,2.06),(1.65,1.42)]:
        iron(x,side*(.69 if x<0 else .48),z,.21,.132,.24,-.18)
end()

def ring(center,radius,n,angle=0):
    return [V(center)+V((cos(a),sin(a),0))*radius for a in [angle+i*2*pi/n for i in range(n)]]

folds=set()

def sack(x,y,z,h,w,lean,angle,ears):
    # Squared-off heel, low belly and a gather pulled to one side. Carry
    # alternating pleats up into two splayed corners above the binding.
    n=10
    def local(u,v,t):
        return V((x+w*(u*cos(angle)-v*sin(angle)), y+w*(v*cos(angle)+u*sin(angle)),z+h*t))
    rows=[]
    for t,radius,fold in [(0,.78,0),(.135,1,.039),(.4,.985,.083),(.57,.79,.139),(.69,.602,.33),
                          (.805,.235,.12),(.868,.231,.09),(.947,.404,.23)]:
        row=[]
        for i in range(n):
            a=i*2*pi/n+(.13+angle*.41)*sin(t*4.5)
            f=radius*(1+fold*((-1)**i+.26*sin(a*3+angle)))
            u=cos(a)*f*(1+.09*cos(t*5+a*2))
            v=sin(a)*f*(.86-.2*max(0,(t-.8)*6))
            lift=.024*sin(3*a+angle)*sin(t*pi)
            if t>.9:lift+=.027*cos(2*a)+.032*ears*cos(a+angle)+.024*sin(4*a)
            if .45<t<.72:lift+=.057*sin(2*a+angle)
            row.append(local(u+lean*t*t,v-.155*t**3,t+lift))
        rows.append(row)
    strip(rows,LINEN,False,False)
    # Fold the mouth inward instead of capping it with a horizontal disc.
    center=local(lean,-.155,.89)
    folds.update((name,i) for i in range(len(faces),len(faces)+n))
    m=len(verts)
    verts.append(center)
    for i in range(n):
        panel([m-n+i,m-n+(i+1)%n,m],LINEN)
    knot=local(lean*.706,-.091,.836)
    strip([ring(knot+V((0,0,dz)),w*rad,7) for dz,rad in [(-.042,.3),(.034,.29)]],WOOD,False,False)
    spar(knot+V((0,-.1,.036)),knot+V((.104,-.23,-.127)),.079,.059,.66)

start("RationSacks")
for x in (-1.25,0,1.25):
    spar((x,-1.34,.02),(x,1.34,.02),.27,.52,.94)
for i in range(6):
    y=(i-2.5)*.42
    spar((-1.98+.04*cos(i*2),y,.3),(1.98+.072*sin(4*i),y,.3),.18,.404,.95,cut=.034)
for spec in [(-1.19,.51,1.29,.6,-.26,.2,-1),(-.01,.51,1.47,.606,.18,-.4,1),
             (1.23,.51,1.16,.635,.41,.23,1),(-1.08,-.53,.94,.67,.32,-.24,-1),
             (.36,-.53,1.29,.64,-.35,.48,1)]:
    sack(spec[0],spec[1],.375,*spec[2:])
end()

start("RationScales")
for s in (-1,1):
    post(3.3*s,0,5.68,.56,.094*s)
    spar((3.32*s,0,3.36),(1.73*s,0,5.05),.54,.46,.62,sides=6,bend=(s*.16,0,0))
    iron(3.36*s,0,3.57,.68,.63,.215)
    iron(3.82*s,0,5.23,.24,.84,.71)
spar((-4.16,0,5.12),(4.18,0,5.23),.68,.73,.86,sides=6,cut=.097,bend=(0,0,-.12))
# A broad iron fork carries the axle in double shear. The tongue points
# past the bracket and the loaded pan pulls its arm visibly down.
for s in (-1,1):
    spar((0,.248*s,5.28),(0,.248*s,3.69),.59,.165,.51,IRON)
spar((0,-.49,3.91),(0,.49,3.91),.47,.47,1,IRON,8)
spar((0,.395,3.89),(.134,.395,4.85),.22,.112,.25,IRON)
iron(0,0,5.02,.78,.87,.58)
for s in (-1,1):
    z=3.91-.286*s
    spar((0,0,3.91),(2.53*s,0,3.91-.362*s),.37,.29,.47,sides=6,cut=.045)
    iron(2.07*s,0,z,.27,.43,.41,.143)
    x=s*2.07
    for i in range(3):
        a=2*pi*i/3+.24
        spar((x,0,z),(x+.866*cos(a),.866*sin(a),z-1.93),.072,.072,1,IRON)
    pan=z-2.30
    strip([ring((x,0,pan+h),r,12) for h,r in [(0,.49),(.27,.95),(.412,.98),(.412,.81),(.121,.48)]],IRON)
    if s>0:
        sack(x,0,pan+.107,1.23,.58,-.31,.28,1)
    else:
        for dx,rad,height in [(-.251,.237,.54),(.234,.181,.38)]:
            strip([ring((x+dx,0,pan+.11+h*height),rad*r,7)
                   for h,r in [(0,1),(.72,.77),(.8,.43),(1,.48)]],IRON,False)
end()

limits={"TollFrame":3076,"TollColour":584,"BrokenRail":384,"RationSacks":1078,"RationScales":1086}
for n,obj in assets.items():
    mesh=obj.data
    count=sum(len(f.vertices)-2 for f in mesh.polygons)
    print(n,count,"triangles", [m.name for m in mesh.materials])
    assert count<=limits[n],n
    assert not mesh.validate(verbose=True),n
    assert min(f.area for f in mesh.polygons)>1e-7,n
    for f in mesh.polygons:
        k=mesh.materials[f.material_index].name
        f.use_smooth=k in ("Linen","Cloth")
        if (n,f.index) in folds:
            # Break the normals only where the fabric turns back into the mouth.
            f.use_smooth=False
for n,obj in assets.items():
    B.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    B.context.view_layer.objects.active=obj
    B.ops.export_scene.fbx(filepath=str(out/(n+'.fbx')),use_selection=True,bake_space_transform=True,
        axis_forward='-Z',axis_up='Y',path_mode='STRIP',bake_anim=False,use_triangles=True)
