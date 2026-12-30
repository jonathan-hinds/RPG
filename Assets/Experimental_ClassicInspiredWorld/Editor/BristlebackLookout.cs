using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    const string WatchDir=Folder+"BristlebackLookout/";
    const string WatchAsset=WatchDir+"Bristleback Lookout.prefab";
    const float Lift=3.9f, Watch=3*Lift, Run=6.5f, Lane=1.52f, TurnZ=5.02f;
    // Three switchbacks, no ladder, jumps, scripts or baked links. All units in metres.
    static Vector3 Foot(int i)=>new Vector3(i==1?Lane:-Lane,i*Lift,i==1?Run/2:-Run/2);
    static Vector3 Climb(int i)=>new Vector3(0,Lift,i==1?-Run:Run);
    sealed partial class Hidework {
        Transform solid;
        void Block(string name,Vector3 center,Vector3 size,Quaternion rot=default){
            if(!solid)return;
            var g=new GameObject(name,typeof(BoxCollider));
            g.transform.SetParent(solid,false);
            g.transform.localPosition=center;g.transform.localRotation=rot==default?Quaternion.identity:rot;
            g.GetComponent<BoxCollider>().size=size;
        }
        // The brick's top face spans the entire run, flush to both landings.
        void Incline(Vector3 a,Vector3 b,float width,float thick,string name){
            var d=b-a;var rot=Quaternion.LookRotation(d,Y);
            Block(name,(a+b)*.5f-rot*Y*(.5f*thick),new Vector3(width,thick,d.magnitude+.014f),rot);
        }
        // A few facets around a crooked, tapering trunk. Keep the end-grain
        // swatch and the camp kit's metre-based UVs, without extra bevel rings.
        void Pole(Vector3 a,Vector3 b,float r,float tip=-1,Vector3 bow=default){
            if(tip<0)tip=r*.81f;
            var line=b-a;
            var axis=line.normalized;
            var x=Vector3.Cross(axis,Abs(axis.y)>.93f?Z:Y).normalized;
            var z=Vector3.Cross(axis,x);
            float seed=Phase(a+b);
            int sides=r>.44f?(distant?6:9):r>.24f?(distant?5:7):(distant?4:5);
            int rings=bow==default||distant&&bow.magnitude<.14f?1:2;
            int start=vertices.Count;
            for(int i=0;i<=rings;i++){
                float v=i/(float)rings;
                var center=a+v*line+4*v*(1-v)*bow;
                for(int j=0;j<=sides;j++){
                    float t=2*PI*j/sides+seed;
                    float kink=Sin(t*3+seed*7+v);
                    var cut=(x*Cos(t)+z*Sin(t))*Lerp(r,tip,v)*(1+.073f*kink);
                    float tone=(.91f+.25f*seed+.095f*kink)*(i==0?.68f:1f);
                    Vertex(center+cut+axis*r*.104f*Cos(t*2+v),r*t,seed*2+line.magnitude*v,Tone(tone));
                    int n=vertices.Count-1;
                    if(j*i>0)Quad("Timber",n-sides-2,n-sides-1,n,n-1);
                }
                weld.Add((vertices.Count-1-sides,vertices.Count-1));
            }
            if(distant&&r<.21f)return;
            for(int k=0;k<2;k++){
                int cap=vertices.Count;
                for(int j=0;j<sides;j++){
                    var p=vertices[start+k*rings*(sides+1)+j];
                    var off=p-(k==0?a:b);
                    Vertex(p,Vector3.Dot(x,off),Vector3.Dot(z,off),Tone(k==0?.81f:1.15f,1));
                    if(j>1)Quad("Timber",cap,k==0?cap+j:cap+j-1,k==0?cap+j-1:cap+j,cap);
                }
            }
        }
        // Torn hide strips in broad, uneven turns at load-bearing joints.
        void Strap(Vector3 p,Vector3 axis,float r){
            axis.Normalize();
            var x=Vector3.Cross(axis,Abs(axis.y)>.92f?Z:Y).normalized;
            var z=Vector3.Cross(axis,x);
            float width=Min(r*.42f,.234f);
            if(distant&&r<.31f)return;
            int n=distant?6:8;
            int count=distant||r<.32f?1:2;
            for(int k=0;k<count;k++){
                for(int i=0;i<=n;i++){
                    float t=2*PI*i/n;
                    var side=x*Cos(t)+z*Sin(t);
                    for(int j=0;j<2;j++){
                        float d=(k*.84f+(j-.5f)*(distant?1.85f:1)-.41f+.26f*Sin(t+k*3))*width;
                        Vertex(p+axis*d+side*(r*1.065f+k*.018f),r*t,d,Tone(j==0?.77f:1.54f,j));
                        int h=vertices.Count-1;
                        if(i*j>0)Quad("HideShadow",h-3,h-1,h,h-2);
                    }
                }
            }
        }
        // Split trunks. The long edges wander but the top faces remain level.
        void Slab(Vector3 a,Vector3 b,float depth,float thickness){
            var x=(b-a).normalized;
            var z=Vector3.Cross(x,Y);
            float seed=Phase(a+b);
            var p=new Vector3[8];
            for(int i=0;i<4;i++){
                float s=i<2?-1:1;
                var end=i==0||i==3?a:b;
                p[i]=end+z*s*depth*.5f+x*(Phase(end+z*s)-.5f)*.126f;
                p[i+4]=p[i]-Y*thickness-z*s*.037f;
            }
            void Face(int i,int j,int k,int l,Vector3 u,Vector3 v,float shade,bool cap=false){
                int at=vertices.Count;
                void Corner(int id){
                    var d=p[id]-a;
                    Vertex(p[id],Vector3.Dot(d,u)+seed*.41f,Vector3.Dot(d,v)+seed*2,
                        Tone(shade*(.82f+.31f*seed)*(id>=4?.74f:1),cap?1:0));
                }
                Corner(i);Corner(j);Corner(k);Corner(l);
                Quad("Timber",at,at+1,at+2,at+3);
            }
            Face(0,3,2,1,z,x,1.17f);
            Face(4,5,6,7,z,x,.67f);
            Face(0,1,5,4,Y,x,1.03f);
            Face(2,3,7,6,Y,x,1.03f);
            Face(3,0,4,7,z,Y,1.14f,true);
            Face(1,2,6,5,z,Y,1.14f,true);
        }
        void Boards(float lo,float hi,float back,float front,float y,int n){
            if(distant)n=Max(2,n/2);
            float pitch=(front-back)/n;
            for(int i=0;i<n;i++){
                var p=new Vector3(0,y,back+pitch*(i+.5f));
                Slab(p+X*(lo-.224f*Phase(p)),p+X*(hi+.263f*Phase(p+X)),pitch-.014f,.31f);
            }
            Block("Floor",new Vector3((lo+hi)/2,y-.155f,(front+back)/2),new Vector3(hi-lo,.31f,front-back));
        }
        void Treads(){
            for(int i=0;i<3;i++){
                var a=Foot(i);var d=Climb(i);var b=a+d;
                Incline(a,b,2.96f,.27f,"Flight "+(i+1));
                const int count=16;
                for(int j=0;j<count;j++){
                    var p=a+d*((j+.5f)/count);
                    Slab(p-X*(1.45f+.14f*Phase(p)),p+X*(1.46f+.17f*Phase(p+Z)),Run/count+.008f,.25f);
                }
                foreach(int s in new[]{-1,1}){
                    var under=X*(s*1.13f)-Y*.38f;
                    Pole(a+under,b+under,.212f,.175f);
                }
            }
            for(int j=1;j<3;j++){
                int s=j==1?1:-1;
                float y=j*Lift;
                Boards(-3.04f,3.04f,s==1?Run/2:-7.05f,s==1?7.05f:-Run/2,y,6);
                var p=new Vector3(0,y,6.89f*s);
                foreach(int k in new[]{-1,1}){
                    var a=p+X*k*2.92f;
                    var r=a-Y*.51f;
                    Pole(r+Z*s*.28f,r-Z*s*3.85f,.201f);
                    var heel=new Vector3(k*3.51f,y-2.82f,s*6.05f);
                    Pole(heel,r-Z*s*3.35f,.248f,.17f);
                }
                var bearer=new Vector3(0,y-.49f,s*(j==1?5.97f:5.65f));
                Pole(bearer-X*4.03f,bearer+X*4.11f,.294f,.249f);
                var lintel=new Vector3(0,y-.45f,s*3.5f);
                Pole(lintel-X*3.33f,lintel+X*3.38f,.237f,.222f);
            }
        }
        void Frame(){
            void Brace(Vector3 a,Vector3 b,float r){
                Pole(a,b,r,r*.72f,Y*.123f);
                Block("Brace",(a+b)*.5f,new Vector3(r*1.8f,r*1.8f,(b-a).magnitude),Quaternion.LookRotation(b-a));
            }
            foreach(int s in new[]{-1,1}){
                foreach(int k in new[]{-1,1}){
                    var a=new Vector3(s*(4.06f+.19f*k),-.61f,k*6.29f);
                    var b=new Vector3(s*3.19f,Watch+.14f,k*5.27f);
                    var d=b-a;
                    Pole(a,b,.76f,.403f,X*s*.108f);
                    Block("Trunk",(a+b)*.5f,new Vector3(1.05f,d.magnitude,1.05f),Quaternion.FromToRotation(Y,d));
                    foreach(float h in new[]{k<0?7.28f:3.41f,10.99f}){
                        float v=(h-a.y)/d.y;
                        Strap(a+d*v+X*s*.09f,d,Lerp(.76f,.403f,v)+.028f);
                    }
                }
                // The front is braced across the full span. Enter beside either
                // foot of the frame and turn round the foot of the first stair.
                Brace(new Vector3(s*3.94f,.56f,-6.43f+s*.19f),
                    new Vector3(-s*3.61f,7.33f,-5.81f+s*.19f),s==1?.318f:.262f);
                Brace(new Vector3(s*4.03f,.42f,6.39f+s*.14f),
                    new Vector3(-s*3.81f,3.37f,6.11f+s*.14f),.253f);
                Brace(new Vector3(s*4.04f,3.37f,5.98f),new Vector3(s*3.56f,11.31f,-5.37f),.264f);
                var joist=new Vector3(s*3.07f,Watch-.55f,0);
                Pole(joist-Z*7.33f,joist+Z*7.28f,.311f,.272f);
            }
            Strap(new Vector3(.1f,4.04f,-6.33f),new Vector3(.72f,.69f,0),.287f);
            // Straps at the deck corners and the bases of the salvaged tusks.
            foreach(int s in new[]{-1,1}){
                var trunk=new Vector3(s*3.87f,.83f,-6.17f);
                Strap(trunk,Y,.758f);
                Strap(trunk+new Vector3(s*.44f,0,-.53f),Y,s<0?.373f:.333f);
                foreach(int k in new[]{-1,1}){
                    var socket=new Vector3(s*3.38f,Watch+.95f,k*6.82f);
                    Strap(socket,Y,.275f);
                }
            }
            // A few rough infill poles keep the low end of the stair from
            // looking like a wall. Close only the part with too little headroom.
            for(int j=0;j<5;j++){
                var p=Foot(0)+Z*(.64f+j*.81f);
                float h=Lift*(.64f+j*.81f)/Run;
                foreach(int k in new[]{-1,1}){
                    var a=p+X*k*1.15f;
                    Pole(a-Y*.35f,a+Y*(h-.11f),.206f,.19f);
                }
            }
            for(int i=1;i<3;i++){
                float y=i*Lift/4;
                Block("Low stair",new Vector3(-Lane,y*.5f-.2f,-Run/2+Run*(i+.5f)/4),
                    new Vector3(2.63f,y,Run/4));
            }
        }
        void Platform(){
            Boards(-3.52f,3.52f,-7.05f,-Run/2,Watch,6);
            Boards(-3.52f,3.52f,Run/2,7.05f,Watch,6);
            Boards(-.04f,3.52f,-Run/2,Run/2,Watch,11);
            Boards(-3.52f,-2.99f,-Run/2,Run/2,Watch,11);
            foreach(int s in new[]{-1,1}){
                foreach(float z in new[]{3.53f,6.61f}){
                    var p=new Vector3(0,Watch-.46f,s*z);
                    Pole(p-X*3.94f,p+X*4.04f,.259f,.208f);
                }
            }
            Pole(new Vector3(.21f,Watch-.45f,-3.72f),new Vector3(.21f,Watch-.45f,3.72f),.237f);
        }
        // Wind-bent timber between the deck's tusk uprights. Leave an open
        // sight line above the high spar, with a lighter split pole below it.
        void WatchRails(){
            foreach(int s in new[]{-1,1}){
                var a=new Vector3(-3.33f,Watch,s*6.8f);
                var b=new Vector3(3.33f,Watch,s*6.8f);
                Pole(a-X*.37f+Y*1.06f,b+X*.39f+Y*.99f,.196f,.15f,-Y*.083f);
                Pole(b+X*.21f+Y*.41f,a-X*.18f+Y*.51f,.117f,.083f);
                Incline(a+Y*1.15f,b+Y*1.15f,.34f,1.16f,"Watch rail");
                var side=new Vector3(3.33f*s,Watch,0);
                Pole(side-Z*7.02f+Y*1.06f,side+Z*7.09f+Y*.99f,.171f,.138f,-Y*.102f);
                Pole(side-Z*6.81f+Y*.46f,side+Z*6.9f+Y*.4f,.108f,.077f);
                Incline(side-Z*6.81f+Y*1.11f,side+Z*6.81f+Y*1.11f,.31f,1.12f,"Watch rail");
            }
        }
        // The stained sockets and ivory tips use the camp bone shader. Three
        // rings and one point keep the hooked silhouette inexpensive.
        void Tusk(Vector3 basePoint,Vector3 reach,Vector3 bend,float radius){
            int sides=distant?4:6;
            int rings=distant?2:3;
            var axis=reach.normalized;
            var x=Vector3.Cross(axis,Z).normalized;
            var z=Vector3.Cross(axis,x);
            int first=vertices.Count;
            float seed=Phase(basePoint);
            for(int i=0;i<rings;i++){
                float t=distant?i*.53f:i*.334f;
                var center=basePoint+reach*t+4*t*(1-t)*bend;
                float r=radius*(1-.45f*t-.53f*t*t);
                for(int j=0;j<=sides;j++){
                    float angle=j*PI*2/sides+seed;
                    float ripple=Sin(angle*3+seed);
                    var point=center+r*(1+.046f*ripple)*(x*Cos(angle)+z*Sin(angle));
                    Vertex(point,angle*radius*.72f,seed+reach.magnitude*t,
                        Tone((i==0?.72f:1.05f)+.069f*ripple,Clamp01(t*2.46f)));
                    int n=vertices.Count-1;
                    if(i*j>0)Quad("Bone",n-sides-2,n-sides-1,n,n-1);
                }
                weld.Add((vertices.Count-1-sides,vertices.Count-1));
            }
            int last=vertices.Count-1-sides;
            int end=vertices.Count;
            Vertex(basePoint+reach,PI*radius*.72f,seed+reach.magnitude,Tone(1.16f,1));
            for(int j=0;j<sides;j++)Quad("Bone",last+j,last+j+1,end,last+j);
            // Close cut ends that project below the timber.
            for(int j=2;j<sides;j++)Quad("Bone",first,first+j,first+j-1,first);
        }
        void BoneSpars(){
            foreach(int s in new[]{-1,1}){
                var outwards=X*s;
                // The taller tusk marks the entrance. The other is a shorter
                // mismatched splint, both lashed to the foot of a trunk.
                var basePoint=new Vector3(s*4.33f,-.12f,-6.64f);
                Tusk(basePoint,outwards*(s<0?.9f:.71f)+Y*(s<0?3.25f:2.59f)-Z*.28f,
                    -outwards*.31f-Z*.062f,s<0?.426f:.387f);
                for(int k=-1;k<=1;k+=2){
                    var corner=new Vector3(s*3.27f,Watch-.51f,k*6.69f);
                    Tusk(corner,outwards*1.01f+Y*(2.52f+.16f*k*s)+Z*k*.49f,
                        -outwards*.43f-Z*k*.16f,.373f);
                }
                var flank=new Vector3(s*3.24f,Watch-.24f,s*.49f);
                Tusk(flank,outwards*.54f+Y*1.94f-Z*s*.51f,-outwards*.215f+Z*s*.19f,.259f);
                // A pair of split jawbones rises from the crossed ends of the ridge.
                var ridge=new Vector3(-.77f,Watch+6.79f,-6.86f);
                Tusk(ridge-outwards*.26f-Y*.18f,outwards*(s<0?2.13f:1.81f)+Y*(s<0?2.05f:1.69f)-Z*.27f,
                    outwards*.29f-Y*.26f,.285f);
            }
        }
        // Two uneven pairs of forked poles carry an off-centre ridge.
        // Old skins hang lower on the windward side. The lookout can see
        // under the torn edge at the front and rear.
        void Crown(){
            Vector3 Ridge(float t)=>new Vector3(-.77f+.96f*t,Watch+6.79f-.83f*t-.38f*Sin(PI*t),-6.57f+t*13.14f);
            Vector3 Edge(int s,float t)=>new Vector3(s*(4.32f-.17f*t),Watch+3.59f+.27f*s-.42f*Sin(PI*t)+.24f*t,-6.57f+13.14f*t);
            Vector3 SkinAt(int s,float t,float v){
                var p=Vector3.Lerp(Ridge(t),Edge(s,t),v);
                return p-Y*(.29f*Sin(v*PI)+.092f*Sin(t*16)*Sin(v*PI));
            }
            var sun=new Color(1.44f,1.13f,.82f);
            var russet=new Color(.99f,.36f,.22f);
            var smoke=new Color(.89f,.56f,.32f);
            Pole(Ridge(0)-Z*.53f,Ridge(1)+Z*.69f,.246f,.163f,-Y*.47f);
            Strap(Ridge(0)-Z*.34f,Z,.257f);
            foreach(int s in new[]{-1,1}){
                Pole(Edge(s,0)-Z*.32f-Y*.14f,Edge(s,1)+Z*.49f-Y*.11f,.194f,.145f,-Y*.4f);
                for(int i=0;i<2;i++){
                    int k=2*i-1;
                    var a=new Vector3(s*3.22f,Watch-.26f,k*5.33f);
                    var b=SkinAt(s,i,.78f)-Z*k*1.19f-Y*.23f;
                    Pole(a,b,.307f,.213f);
                    Strap(b-Y*.34f,b-a,.248f);
                    Block("Fork",(a+b)*.5f,new Vector3(.52f,(b-a).magnitude,.52f),Quaternion.FromToRotation(Y,b-a));
                    var low=Edge(s,i)-Y*.183f;
                    var high=Ridge(i)-Y*.126f;
                    var axis=(high-low).normalized;
                    float spur=i==0?.4f:.7f;
                    var e=low-axis*(s<0?.68f:.37f)+Z*k*.168f;
                    var f=high+axis*spur+Y*.11f+Z*k*.2f;
                    Pole(e,f,.249f,.155f,-Y*.378f);
                    Strap(Vector3.Lerp(e,f,.16f)-Y*.201f,axis,.259f);
                    var cross=low+axis*1.15f;
                    Pole(b-Y*.84f,cross,.166f,.14f);
                    // A narrow slot between two ragged lower corners, cut
                    // higher in the middle for sight lines over the plain.
                    Vector3 Brow(float u,float v){
                        var p=SkinAt(s,i,u);
                        float tear=Abs(Sin(10*u+.7f*s))*.42f+.25f*Cos(26*u+s);
                        float hem=Watch+3.13f-1.34f*SmoothStep(0,1,Clamp01((u-.37f)*2.8f))+tear;
                        return new Vector3(p.x+s*v*.13f*Sin(u*5)-s*.033f*(1-u),Lerp(p.y,hem,v),p.z+k*(.08f+s*.014f+v*(.14f*Sin(21*u+s)-.2f)));
                    }
                    Patch(14,4,Brow,s==1?sun:sun*.89f);
                    // A shorter overlapping scrap at the brow, cut from a darker hide.
                    Vector3 Flap(float u,float v){
                        var p=Brow(u,0)+Z*k*.23f;
                        float cut=.55f+1.71f*Abs(Sin(6*u+.92f*s))+.49f*Sin(PI*u)+.22f*Cos(24*u);
                        return p-Y*v*cut+Z*k*v*.14f*Sin(u*15);
                    }
                    Patch(14,2,Flap,russet);
                }
                for(int j=0;j<3;j++){
                    Vector3 Sheet(float u,float v){
                        float t=(j+u)/3;
                        var p=SkinAt(s,t,v);
                        float spread=.13f*Sin(15*t+s)+.09f*Cos(34*t);
                        return p+X*s*spread*v*v+Y*(.04f*Sin(t*33+v*4)-.09f*Sin(u*PI)*Sin(v*PI));
                    }
                    var dye=j==1?smoke:j==0?russet:sun*.8f;
                    Patch(6,5,Sheet,dye);
                    Vector3 Fringe(float u,float v){
                        float drop=.68f+1.36f*Sin(PI*u)+.38f*Sin(16*u+j)+.19f*Cos(31*u+s);
                        return Sheet(u,1)+v*(-Y*drop-X*s*(.14f-.19f*Sin(13*u+j)));
                    }
                    Patch(10,2,Fringe,dye);
                }
                // Shelter one side of each corner without closing the gallery.
                for(int k=-1;k<=1;k+=2){
                    Vector3 Blind(float u,float v){
                        float t=k<0?u*.32f:1-u*.31f;
                        var p=SkinAt(s,t,.78f)-Y*.12f;
                        float bottom=Watch+.1f+.56f*Sin(PI*u)+.36f*Sin(15*u)+2.69f*Pow(u,4);
                        return new Vector3(s*(3.39f+.15f*Sin(17*u+v)),Lerp(p.y,bottom,v),p.z-k*.22f*Sin(v*3));
                    }
                    Patch(10,4,Blind,s*k>0?smoke:sun*.78f);
                    Block("Hide screen",new Vector3(s*3.42f,Watch+2.12f,k*5.01f),new Vector3(.21f,3.64f,3.2f));
                }
                Incline(Ridge(.5f),Edge(s,.5f),13.11f,.198f,"Hide roof");
            }
            for(int k=-1;k<=1;k+=2){
                Block("Brow",new Vector3(0,Watch+3.91f,k*6.56f),new Vector3(7.11f,1.68f,.19f));
                Block("Crown",new Vector3(0,Watch+5.26f,k*6.56f),new Vector3(3.3f,1.21f,.18f));
            }
        }
        public MeshRenderer WatchSection(Transform parent,string id,Action<Hidework> draw,Transform collisions){
            solid=collisions;
            draw(this);
            string file=WatchDir+id+(distant?" Far":"")+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(file);
            if(!mesh)mesh=new Mesh{name="Lookout "+id+(distant?" Far":"")};
            Finish(mesh);
            if(AssetDatabase.Contains(mesh)){
                EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);
            }else AssetDatabase.CreateAsset(mesh,file);
            var obj=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterials=faces.Keys.Select(m=>AssetDatabase.LoadAssetAtPath<Material>(Kilns+m+".mat")).ToArray();
            if(renderer.sharedMaterials.Any(m=>!m))throw new InvalidOperationException(file);
            return renderer;
        }
        public static void Generate(GameObject root){
            Transform Group(string id){
                var t=new GameObject(id).transform;t.SetParent(root.transform,false);return t;
            }
            var close=Group("Near");var far=Group("Distance");var body=Group("Collision");
            Renderer[] Draw(Transform group,bool simple){
                var list=new List<Renderer>();
                void Part(string label,Action<Hidework> draw){
                    list.Add(new Hidework(simple).WatchSection(group,label,draw,simple?null:body));
                }
                Part("Trusses",w=>w.Frame());
                Part("Switchbacks",w=>w.Treads());
                Part("Gallery",w=>{w.Platform();w.WatchRails();});
                Part("Mantle",w=>w.Crown());
                Part("Spars",w=>w.BoneSpars());
                return list.ToArray();
            }
            var lod=root.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.21f,Draw(close,false)),new LOD(.014f,Draw(far,true))});
            lod.RecalculateBounds();
        }
    }
    [MenuItem(CampMenu+"Build standalone lookout")]
    static void BuildWatch(){
        if(!AssetDatabase.IsValidFolder(WatchDir.TrimEnd('/')))
            AssetDatabase.CreateFolder(Folder.TrimEnd('/'),"BristlebackLookout");
        var preview=EditorSceneManager.NewPreviewScene();
        try{
            var root=new GameObject("Bristleback Lookout");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,preview);
            Hidework.Generate(root);
            if(!PrefabUtility.SaveAsPrefabAsset(root,WatchAsset))throw new InvalidOperationException(WatchAsset);
        }finally{EditorSceneManager.ClosePreviewScene(preview);}
    }
}}
