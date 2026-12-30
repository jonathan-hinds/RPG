"""Blender 5.1 headless authoring. Run at project root before Texture.py."""
import bpy as b, sys, shutil
from math import sin, cos, pi, exp, atan2
from pathlib import Path
root=Path.cwd()/'ArtSource/Totems'
inputs=Path.home()/'Desktop/Local Meshy/input'
R=.222
def sat(x):return min(1,max(0,x))
def gauss(x,w):return exp(-(x/w)**2)
def blade(x,z,w,h,dx,dz,depth):
    return depth*gauss(z-dz,h)*gauss(x-dx,w)
def body(name):
    N=68; rows=90
    verts=[]; faces=[]; uv=[]
    for j in range(rows+1):
        z=j/rows
        for i in range(N):
            a=(i/N-.5)*2*pi
            x=abs(sin(a))
            front=max(0,cos(a))
            # Long gouges, a small bevel and the ridges of a cloth binding
            r=R+.0027*sin(13*a+z*2)+.0018*sin(23*a-z*4)-.014*sat(1-min(z,1-z)*54)
            r-=.009*gauss(sin(a*8+.22),.19)*gauss(z-1,.097)
            r+=.008*sat((.197-z)*110)*sat((z-.06)*110)
            r+=.004*sin(146*z+2*sin(a*1.5))*gauss(z-.13,.067)
            r+=.024*sat(1-abs(z-.239)/.037-x*3.9)*front
            if name=='Wolf':
                line=.568+.135*x
                r+=front*(.03*gauss(z-line-.038,.039)-.066*gauss(z-line,.028)*gauss(x-.51,.34))
            else:
                r+=relief(name,x,z,front)
            verts.append((r*sin(a),-r*cos(a),z))
    for j in range(rows):
        for i in range(N):
            k=j*N+i;l=j*N+(i+1)%N
            faces.append((k,l,l+N,k+N))
            uv.extend([(.012+.973*u/N,.012+.713*v/rows) for u,v in ((i,j),(i+1,j),(i+1,j+1),(i,j+1))])
    for top in [0,1]:
        ring=[top*rows*N+i for i in range(N)]
        if not top:ring.reverse()
        faces.append(ring)
        uv.extend([(.144+top*.258+verts[k][0]*.54,.86+verts[k][1]*.54) for k in ring])
    return mesh(name,verts,faces,uv)
def mesh(name,v,f,uv):
    m=b.data.meshes.new(name);m.from_pydata(v,[],f)
    layer=m.uv_layers.new(name='Paint')
    for i,p in enumerate(uv):layer.data[i].uv=p
    o=b.data.objects.new(name,m);b.context.collection.objects.link(o)
    o.select_set(True);b.context.view_layer.objects.active=o
    for p in m.polygons:p.use_smooth=len(p.vertices)==4
    return o
def fin(side,pts,depth,mid):
    verts=[];faces=[];uv=[]
    for y in [-1,1]:
        verts.extend((side*x,y*depth,z) for x,z in pts)
        verts.append((side*mid[0],y*depth*2.35,mid[1]))
    n=len(pts);s=n+1
    for j in range(n):
        k=(j+1)%n
        for face in [(j,k,n),(k+s,j+s,n+s),(j,j+s,k+s,k)]:
            faces.append(face)
            for v in face:
                x,y,z=verts[v]
                u=(abs(x)-.145)/(.205 if len(pts)==5 else .40)
                uv.append((.529+(.23 if side>0 else 0)+(.095 if y>0 else 0)+.086*(u if y<0 else 1-u),.76+.216*(z-.48)/.52))
    mesh('Ear' if len(pts)==5 else 'Wing',verts,faces,uv)
def relief(name,x,z,f):
    if name=='Snapper':
        jaw=.615+.042*sin(7*x)
        return f*(.081*gauss(z-.68,.064)*gauss(x,.58)-.025*gauss(z-jaw,.018)
            -.038*gauss(z-.735,.025)*gauss(x-.55,.2)+.013*gauss(z-.83,.06)*cos(x*13))
    if name=='Lion':
        mouth=max(x/.48,abs(z-.724)/.098)
        return f*(.027*gauss(mouth-1.12,.22)-.093*sat((1.04-mouth)*6)
            +.045*gauss(x-.31,.069)*gauss(abs(z-.724)-.061,.027)
            +.023*sin(20*x+8*z)*gauss(mouth-1.7,.59))
    return f*(.064*gauss(x,.15)*gauss(z-.695,.057)-.045*gauss(z-.735-.102*x,.022)*gauss(x-.5,.3))
def project(name,x,y,z):
    w,h,t,base,d={'Snapper':(849,1852,280,1635,501),'Lion':(845,1860,303,1672,498),'Falcon':(849,1852,425,1453,406)}[name]
    if name=='Falcon' and abs(x)>.217 and z>.5:d=414
    return (.5+x*d/(2*R*w),1-(base+(t-base)*z)/h)
def wings():
    for s in [-1,1]:
        fin(s,[(.158,.54),(.246,.547),(.284,.577),(.269,.587),(.336,.615),(.354,.662),
            (.316,.664),(.382,.696),(.411,.75),(.352,.736),(.419,.788),(.434,.821),
            (.327,.793),(.176,.76)],.032,(.249,.701))

for name,elem in zip(['Wolf','Snapper','Lion','Falcon'],['Earth','Water','Fire','Wind']):
    if '--' in sys.argv and name not in sys.argv:continue
    b.ops.wm.read_factory_settings(use_empty=True)
    if name=='Wolf':
        for side in [-1,1]:fin(side,[(.166,.637),(.289,.777),(.343,.955),(.248,.918),(.154,.849)],.053,(.24,.823))
    if name=='Falcon':wings()
    o=body(name)
    b.ops.object.join()
    b.ops.object.mode_set(mode='EDIT')
    b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.object.mode_set(mode='OBJECT')
    # Bake a second UV channel for a hand-painted finish over the generated base.
    b.ops.export_scene.gltf(filepath=str(inputs/'3d'/('Elder'+name+'.glb')),use_selection=True,export_materials='NONE')
    m=o.data
    paint=m.uv_layers.new(name='Finish')
    for loop in m.loops:
        x,y,z=m.vertices[loop.vertex_index].co
        if loop.vertex_index < 68*91: x=R*sin(atan2(x,-y))
        if name=='Wolf':
            h=(82+z*1670) if z<.34 else (1860-(1-z)*966)
            paint.data[loop.index].uv=(.5+x*1.108,h/1984)
        else:paint.data[loop.index].uv=project(name,x,y,z)
    b.ops.export_scene.fbx(filepath=str(root/(name+'.fbx')),use_selection=True,bake_space_transform=True,axis_forward='-Z',axis_up='Y')
    b.context.preferences.filepaths.save_version=0
    b.ops.wm.save_as_mainfile(filepath=str(root/(name+'.blend')))
    shutil.copyfile(Path.cwd()/'Assets/Resources/Totems'/(elem+'.png'),inputs/('Elder'+name+'.png'))


