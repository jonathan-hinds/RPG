using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    const string NorthWatch=CourtArt+"North Watch.prefab";
    const float HalfRun=2.65f, HalfRise=3.24f, Gallery=HalfRise*2, StairLane=1.65f;
    static readonly Vector2[] GateSites={new(2058,484),new(2082,483)};

    // Metre-based UVs on the existing house materials. The tower and belfry
    // share roof profiles, masonry and the Cinderpost metalwork swatches.
    sealed class GateMason {
        enum Surface { Stone, Oak, Tile, Clay, Metal, Glass, Dressing }
        const Surface S=Surface.Stone,W=Surface.Oak,R=Surface.Tile,C=Surface.Clay,K=Surface.Dressing,M=Surface.Metal,G=Surface.Glass;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        readonly List<Vector3> points=new();
        readonly List<Vector2> uv=new();
        readonly Dictionary<Surface,List<int>> faces=new();
        readonly Transform body;
        readonly bool far;
        GateMason(Transform collision,bool distant){body=collision;far=distant;}

        void Face(Surface m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal,Vector2 phase=default){
            int start=points.Count;
            if(!faces.TryGetValue(m,out var triangles))faces[m]=triangles=new List<int>();
            var u=(b-a).normalized;
            var n=Vector3.Cross(u,d-a);
            if(n.sqrMagnitude<.000001f)n=Vector3.Cross(u,c-a);
            var v=Vector3.Cross(n.normalized,u);
            // The houses use vertical oak grain, rubble infill and split shingles.
            // Work in metres, even on tapered faces. Preserve mortar phase across
            // the wall segments. Project cut blocks separately from the infill.
            var centre=(a+b+c+d)*.25f;
            bool grainU=(b-a).sqrMagnitude>(d-a).sqrMagnitude;
            foreach(var p in new[]{a,b,c,d}){
                points.Add(p);
                var plane=new Vector2(Vector3.Dot(p,u),Vector3.Dot(p,v));
                var local=new Vector2(Vector3.Dot(p-centre,u),Vector3.Dot(p-centre,v));
                switch(m){
                    case S:
                        uv.Add((Abs(n.normalized.z)>.99f?new Vector2(p.x,p.y):plane)/3.2f);
                        break;
                    case K:
                        uv.Add(plane/3.5f+phase);
                        break;
                    case W:
                        var board=grainU?new Vector2(local.y,local.x):local;
                        uv.Add(board/3.6f+phase);
                        break;
                    case R:
                        // House/Roof scales UVs by 0.4. Unroll from the eave so
                        // the kicked edge continues the same course on both roofs.
                        uv.Add(new Vector2(plane.x,Vector3.Dot(p-a,v)+phase.y)/3.2f);
                        break;
                    case M:
                    case G:
                        uv.Add(new Vector2(m==G?.875f:.625f,.625f)+local/3.65f);
                        break;
                    default: uv.Add(plane/3.45f);break;
                }
            }
            bool flip=Vector3.Dot(n,normal)<0;
            void Tri(int i,int j,int k){
                if(Vector3.Cross(points[start+j]-points[start+i],points[start+k]-points[start+i]).sqrMagnitude<1e-10f)return;
                triangles.Add(start+i);triangles.Add(start+(flip?k:j));triangles.Add(start+(flip?j:k));
            }
            Tri(0,1,2);Tri(0,2,3);
        }
        void Solid(string label,Vector3 p,Vector3 size,Quaternion rotation=default){
            if(!body)return;
            var t=new GameObject(label).transform;t.SetParent(body,false);
            t.SetLocalPositionAndRotation(p,rotation.Equals(default(Quaternion))?Quaternion.identity:rotation);
            t.gameObject.AddComponent<BoxCollider>().size=size;
        }
        void Box(Surface m,Vector3 p,Vector3 size,Quaternion q=default){
            if(q.Equals(default(Quaternion)))q=Quaternion.identity;
            var x=q*X*size.x*.5f;var y=q*Y*size.y*.5f;var z=q*Z*size.z*.5f;
            // Sample different boards on adjacent posts without scaling the knots.
            float seed=p.x*5.72f+p.y*2.24f+p.z*1.83f;
            float lane=Sin(seed);
            float plank=lane<-.6f?.214f:lane<0?.534f:lane<.75f?.861f:.364f;
            var phase=m==W?new Vector2(plank,Cos(seed)*.47f):
                m==K?new Vector2(Sin(seed),Cos(seed))*.38f:Vector2.zero;
            void Side(Vector3 v,Vector3 a,Vector3 b){
                Face(m,p+v-a-b,p+v+a-b,p+v+a+b,p+v-a+b,v,phase);
            }
            Side(x,z,y);Side(-x,z,y);Side(z,x,y);Side(-z,x,y);Side(y,x,z);Side(-y,x,z);
        }
        void B(Surface m,float x,float y,float z,float w,float h,float d)=>Box(m,new(x,y,z),new(w,h,d));
        void Beam(Vector3 a,Vector3 b,float w,float depth=0,Surface m=W){
            var delta=b-a;
            Box(m,(a+b)*.5f,new(w,depth==0?w:depth,delta.magnitude),
                Quaternion.LookRotation(delta,Abs(delta.normalized.y)>.98f?Z:Y));
        }
        void Lathe(Surface m,Vector3 p,float low,float high,float r,float top,int count=8){
            for(int i=0;i<count;i++){
                Vector3 At(int k)=>Quaternion.AngleAxis(360f*k/count,Y)*X;
                var a=At(i);var b=At(i+1);
                Face(m,p+a*r+Y*low,p+b*r+Y*low,p+b*top+Y*high,p+a*top+Y*high,(a+b)*Sign(high-low));
            }
        }
        void Hip(float x,float z,float y,float rise,float ridge){
            // Broad eaves over the gallery, then a steeper pitch to the ridge.
            for(int side=-1;side<=1;side+=2){
                Vector3 End(int i,float h)=>new(side*x*(1-h),y+rise*h,i*Lerp(z,ridge,h));
                Vector3 Lip(int i)=>new(side*x*1.078f,y-.17f,i*(z+.42f));
                Vector3 Tip(int sign)=>new(sign*x,y,side*z);
                var a=End(-1,0);var b=End(1,0);var c=End(1,1);var d=End(-1,1);
                Face(R,a,b,c,d,Y);
                Face(R,Tip(-1),Tip(1),new Vector3(0,y+rise,ridge*side),new(0,y+rise,ridge*side),Y);
                Face(R,Lip(-1),Lip(1),b,a,Y,new(0,-new Vector2(.078f*x,.17f).magnitude));
                Face(R,new(-x*1.078f,y-.17f,side*(z+.42f)),new(x*1.078f,y-.17f,side*(z+.42f)),Tip(1),Tip(-1),Y,new(0,-new Vector2(.42f,.17f).magnitude));
                Face(W,a,b,c,d,-Y);
                Face(W,Tip(-1),Tip(1),new(0,y+rise,ridge*side),new(0,y+rise,ridge*side),-Y);
                B(W,side*x*1.078f,y-.26f,0,.21f,.28f,2*z+.97f);
                B(W,0,y-.26f,side*(z+.42f),2*x*1.078f,.28f,.22f);
                if(!far){
                    Beam(a,d,.18f,.16f);Beam(b,c,.18f,.16f);
                    foreach(int k in new[]{-1,1})Beam(End(k,0),Lip(k),.18f);
                    var p=new Vector3(0,y+rise,ridge*side);
                    B(W,0,p.y+.12f,p.z,.33f,.61f,.33f);
                    Lathe(M,p,.32f,.75f,.24f,.025f,6);
                }
            }
            B(W,0,y+rise,0,.31f,.31f,2*ridge+.66f);
        }
        void Portal(){
            // A real arched reveal, with a projecting ring and a proud key.
            const float r=1.39f,h=2.55f,front=-6.42f,back=-5.78f;
            int n=far?7:13;
            Vector3 Arch(float a,float radius,float z)=>new(-StairLane+Cos(a)*radius,h+Sin(a)*radius,z);
            for(int i=0;i<n;i++){
                float t=PI*i/n,u=PI*(i+1)/n;
                var a=Arch(t,r,front);var b=Arch(u,r,front);
                foreach(float z in new[]{front,back}){
                    var p=Arch(t,r,z);var q=Arch(u,r,z);
                    Face(S,p,q,new(q.x,Gallery,z),new(p.x,Gallery,z),z==front?-Z:Z);
                }
                Face(K,a,b,Arch(u,r,back),Arch(t,r,back),-Y);
                float outR=i==n/2?2.02f:1.82f;
                float edge=i==n/2?front-.29f:front-.18f;
                var p0=Arch(t+.005f,r,edge);var p1=Arch(u-.005f,r,edge);
                var p2=Arch(u-.005f,outR,edge);var p3=Arch(t+.005f,outR,edge);
                // A narrow chamfer catches light on each voussoir. Return both
                // ends to the wall so the key also reads from the stair side.
                var block=new[]{p0,p1,p2,p3};
                var mid=(p0+p1+p2+p3)*.25f;
                var cut=block.Select(p=>Vector3.MoveTowards(p,mid,.036f)-Z*.026f).ToArray();
                Face(K,cut[0],cut[1],cut[2],cut[3],-Z);
                for(int j=0;j<4;j++){
                    int k=(j+1)%4;
                    var x=block[j];var y=block[k];
                    var outward=(x+y)*.5f-mid;
                    Face(K,x,y,y+Z*(front-edge),x+Z*(front-edge),outward);
                    Face(K,x,cut[j],cut[k],y,-Z);
                }
            }
            foreach(int s in new[]{-1,1}){
                float x=-StairLane+s*1.59f;
                for(int k=0;k<4;k++)B(K,x,.75f+k*.466f,-6.48f,.42f,.455f,.32f);
                B(K,x,.24f,-6.48f,.61f,.58f,.58f);
                B(K,x,2.51f,-6.48f,.64f,.25f,.54f);
            }
            B(S,-3.46f,3,-6.10f,.84f,6.96f,.64f);
            B(S,.47f,3,-6.10f,1.46f,6.96f,.64f);
            B(S,3.02f,3,-6.10f,1.72f,6.96f,.64f);
            B(S,1.68f,.66f,-6.10f,.96f,2.28f,.64f);
            B(S,1.68f,5.28f,-6.10f,.96f,2.4f,.64f);
            B(K,1.68f,1.74f,-6.45f,1.39f,.21f,.4f);
            B(K,1.68f,4.14f,-6.45f,1.4f,.25f,.4f);
            B(W,1.68f,2.94f,-6.17f,.1f,2.4f,.12f);
            Solid("Left jamb",new(-3.46f,3,-6.1f),new(.84f,7,.64f));
            Solid("Right jamb",new(1.81f,3,-6.1f),new(4.14f,7,.64f));
            Solid("Lintel",new(-StairLane,4.99f,-6.1f),new(2.78f,3,.64f));
        }
        void Quoin(Vector3 centre,bool across){
            // Offset alternating long and short returns to bond the corners.
            float x=across?.57f:.517f,z=across?.552f:.605f;
            var rim=new[]{new Vector3(-x,0,-z),new(x,0,-z),new(x,0,z),new(-x,0,z)};
            var shift=new Vector2(.33f*Sin(centre.y*3),.43f*Cos(centre.x+centre.z));
            Vector3 P(int j,float h,float scale=1)=>centre+rim[j]*scale+Y*h;
            for(int j=0;j<4;j++){
                int k=(j+1)%4;
                Face(K,P(j,-.258f),P(k,-.258f),P(k,.211f),P(j,.211f),rim[j]+rim[k],shift);
                Face(K,P(j,.211f),P(k,.211f),P(k,.258f,.937f),P(j,.258f,.937f),Y,shift);
            }
            Face(K,P(0,.258f,.937f),P(1,.258f,.937f),P(2,.258f,.937f),P(3,.258f,.937f),Y,shift);
            Face(K,P(0,-.258f),P(1,-.258f),P(2,-.258f),P(3,-.258f),-Y,shift);
        }
        void Keep(){
            Portal();
            foreach(int s in new[]{-1,1}){
                float x=s*3.59f;
                // Daylight slots follow the rising stair on each side.
                for(int bay=0;bay<3;bay++){
                    float z=(bay-1)*3.84f;
                    float sill=(s<0?.94f+bay*1.15f:4.27f+(2-bay)*.44f);
                    float head=Min(5.94f,sill+1.95f);
                    B(S,x,3,z-1.17f,.62f,6.96f,1.54f);
                    B(S,x,3,z+1.17f,.62f,6.96f,1.54f);
                    B(S,x,(sill-.48f)/2,z,.62f,sill+.48f,.84f);
                    B(S,x,(6.48f+head)/2,z,.62f,6.48f-head,.84f);
                    if(!far){
                        B(K,x+s*.32f,sill,z,.46f,.195f,1.23f);
                        B(K,x+s*.32f,head,z,.40f,.23f,1.23f);
                        B(W,x,(head+sill)*.5f,z,.12f,head-sill,.1f);
                    }
                }
                Solid("Curtain",new(x,3,0),new(.62f,7,11.6f));
                B(S,s*2.51f,3,6.10f,2.78f,6.96f,.64f);
                B(S,x,.24f,0,1.01f,1.05f,11.62f);
                // The sloped water table sheds rain clear of the rubble footing.
                if(!far){
                    var top=new Vector3(x+s*.29f,.92f,0);
                    var lip=new Vector3(x+s*.651f,.798f,0);
                    var edge=Z*5.8f;
                    Face(K,top-edge,top+edge,lip+edge,lip-edge,Y);
                    B(K,x+s*.554f,.731f,0,.194f,.134f,11.6f);
                }
                B(K,x,6.25f,0,1.03f,.49f,13.1f);
                B(K,0,6.25f,s*6.10f,8.16f,.49f,1.04f);
                B(W,x,6.61f,0,1.23f,.33f,13.59f);
                B(W,0,6.61f,s*6.10f,8.5f,.33f,1.24f);
                foreach(int k in new[]{-1,1}){
                    float a=s*3.65f,z=k*6.11f;
                    B(S,a,2.89f,z,.97f,6.34f,1.05f);
                    B(K,a,.35f,z,1.34f,1.38f,1.38f);
                    B(K,a,5.97f,z,1.36f,.48f,1.41f);
                    Solid("Buttress",new(a,2.94f,z),new(1.18f,6.5f,1.26f));
                    if(!far){
                        B(K,a,1.11f,z,1.23f,.16f,1.25f);
                        B(K,a,5.61f,z,1.17f,.28f,1.25f);
                        for(int i=0;i<8;i++)
                            Quoin(new(a,1.466f+i*.536f,z),i%2==0);
                    }
                }
            }
            B(S,0,1.69f,6.10f,2.24f,4.34f,.64f);
            B(S,0,6.02f,6.10f,2.24f,.92f,.64f);
            B(S,0,4.7f,6.10f,.29f,1.89f,.64f);
            B(K,0,3.81f,6.10f,2.86f,.21f,1.04f);
            B(S,0,.28f,6.10f,7.5f,1.13f,1.05f);
            B(K,0,.84f,6.5f,7.56f,.14f,.38f);
            B(K,1.78f,.84f,-6.5f,3.59f,.14f,.38f);
            B(S,1.8f,.28f,-6.10f,3.98f,1.13f,1.05f);
            Solid("Rear wall",new(0,3,6.1f),new(7.8f,7,.64f));
        }
        void Stairs(){
            for(int i=0;i<2;i++){
                int dir=i==0?1:-1;
                var a=new Vector3(-StairLane*dir,i*HalfRise,-HalfRun*dir);
                var delta=new Vector3(0,HalfRise,HalfRun*2*dir);
                var q=Quaternion.LookRotation(delta);
                Solid("Stair flight",a+delta*.5f-q*Y*.14f,new(3.23f,.28f,delta.magnitude+.012f),q);
                const int n=15;
                if(far)Box(K,a+delta*.5f-q*Y*.17f,new(3.23f,.34f,delta.magnitude),q);
                else for(int k=0;k<n;k++){
                    var p=a+delta*((k+.5f)/n);
                    Box(K,p-Y*.086f,new(3.21f,.39f,HalfRun*2/n+.012f));
                    Box(W,p+Y*.11f-Z*(.145f*dir),new(3.22f,.052f,.092f));
                }
                foreach(float dx in new[]{-1.28f,1.28f})Beam(a+X*dx-Y*.37f,a+delta+X*dx-Y*.37f,.22f,.32f);
            }
            // The first flight is filled in, with a cross landing at its head.
            B(S,0,3.16f,0,.19f,6.64f,5.3f);
            Solid("Spine",new(0,3.16f,0),new(.19f,6.64f,5.3f));
            void Floor(float x,float y,float z,float w,float d,Surface mat){
                B(mat,x,y-.17f,z,w,.34f,d);
                Solid("Landing",new(x,y-.17f,z),new(w,.34f,d));
            }
            Floor(0,HalfRise,4.23f,6.62f,3.16f,K);
            Floor(0,Gallery,-4.23f,6.62f,3.16f,W);
            Floor(0,Gallery,4.23f,6.62f,3.16f,W);
            Floor(-1.65f,Gallery,0,3.3f,5.3f,W);
            // Close the void under the return stair. Its timber screen is
            // recessed from the entry, leaving a turning bay at the foot.
            B(W,1.69f,1.52f,-2.56f,3.19f,3.18f,.18f);
            Solid("Lower screen",new(1.69f,1.52f,-2.56f),new(3.19f,3.18f,.18f));
            Beam(new(.2f,.14f,-2.69f),new(3.18f,2.91f,-2.69f),.21f);
            for(int i=0;i<2;i++){
                float z=i==0?0:2.69f;
                var p=i==0?new Vector3(-.06f,Gallery+.6f,0):new Vector3(1.61f,Gallery+.6f,z);
                var size=i==0?new Vector3(.16f,1.2f,5.46f):new Vector3(3.19f,1.2f,.16f);
                Solid("Stairwell rail",p,size);
                foreach(float y in new[]{.34f,1.14f})
                    Box(W,p+Y*(y-.6f),new(size.x,.16f,size.z));
                for(int k=0;k<=(i==0?4:2);k++)
                    Box(W,p+(i==0?Z*(k-2)*1.31f:X*(k-1)*1.49f),new(.185f,1.32f,.185f));
            }
        }

        void Crown(){
            for(int side=-1;side<=1;side+=2){
                float x=side*3.57f,z=side*6.10f;
                var along=new Vector3(x,Gallery+.54f,0);
                var end=new Vector3(0,Gallery+.54f,z);
                foreach(bool length in new[]{true,false}){
                    var p=length?along:end;
                    Vector3 Size(float w,float h)=>length?new(w,h,12.22f):new(7.64f,h,w);
                    Solid("Breastwork",p,Size(.64f,1.14f));
                    Box(C,p,Size(.42f,.88f));
                    Box(W,p+.47f*Y,Size(.64f,.19f));
                    Box(W,p+3.28f*Y,Size(.52f,.39f));
                    Box(W,p+3.55f*Y,Size(.68f,.17f));
                }
                for(int i=-1;i<=1;i++){
                    var p=new Vector3(x,Gallery,i*6.10f);
                    Box(W,p+2.02f*Y,new(.43f,4.08f,.43f));
                    Solid("King post",p+2.2f*Y,new(.43f,4.4f,.43f));
                    if(!far){
                        Box(W,p+1.06f*Y,new(.59f,.37f,.59f));
                        Box(W,p+3.58f*Y,new(.62f,.24f,.62f));
                        Box(M,p+1.24f*Y,new(.54f,.12f,.54f));
                    }
                    Beam(p+Y*2.54f,p+Y*3.79f-X*side*1.36f,.24f);
                    foreach(int k in new[]{-1,1})
                        if(i!=k) Beam(p+Y*2.54f,p+Y*3.79f+Z*k*1.25f,.24f);
                }
                if(!far){
                    for(int k=-3;k<=3;k++)
                        B(W,x,7.06f,1.53f*k,.51f,1,.17f);
                    for(int k=-1;k<=1;k++)
                        B(W,k*1.74f,7.06f,z,.18f,1,.51f);
                    // An iron wall arm supports the watch lamp.
                    float a=side<0?.63f:1.84f;
                    B(W,a,3.06f,side*6.78f,.15f,.14f,.95f);
                    B(W,a,3.18f,side*6.47f,.24f,.59f,.16f);
                    Beam(new(a,3.4f,side*6.47f),new(a,3.08f,side*6.92f),.096f);
                    Lamp(new(a,2.48f,side*7.11f));
                }
            }
            B(W,0,10.32f,0,8.31f,.36f,.43f);
            B(W,0,12.34f,0,.3f,4.16f,.3f);
            Solid("Roof",new(0,10.8f,0),new(8.3f,.43f,13.65f));
            Hip(4.41f,6.88f,10.8f,3.6f,2.15f);
        }
        void Lamp(Vector3 p){
            Box(G,p,new(.36f,.58f,.36f));
            Box(W,p-.32f*Y,new(.49f,.12f,.49f));
            Box(M,p-.257f*Y,new(.41f,.048f,.41f));
            Box(M,p+.277f*Y,new(.43f,.048f,.43f));
            Lathe(M,p,.29f,.55f,.39f,.065f);
            for(int i=0;i<4;i++)
                Box(W,p+Quaternion.AngleAxis(i*90,Y)*new Vector3(.17f,0,.17f),new(.05f,.63f,.05f));
        }
        void Bell(){
            foreach(int s in new[]{-1,1}){
                float x=s*1.45f;
                B(K,x,.23f,0,.87f,.72f,.91f);
                B(S,x,1.17f,0,.61f,1.44f,.64f);
                B(K,x,1.9f,0,.76f,.23f,.82f);
                B(W,x,3.64f,0,.41f,3.49f,.43f);
                foreach(float y in new[]{2.23f,4.94f})B(M,x,y,0,.45f,.16f,.47f);
                Beam(new(x,4.29f,0),new(x*.34f,5.31f,0),.2f);
                B(W,x,5.32f,0,.36f,.36f,2.16f);
            }
            B(W,0,5.38f,0,4.21f,.39f,.39f);
            B(W,0,4.91f,0,.29f,.61f,.29f);
            Lathe(M,Vector3.zero,3.53f,3.63f,.65f,.68f,12);
            Lathe(M,Vector3.zero,3.63f,3.9f,.68f,.49f,12);
            Lathe(M,Vector3.zero,3.9f,4.55f,.49f,.39f,12);
            Lathe(M,Vector3.zero,4.55f,4.73f,.39f,.14f,12);
            Lathe(M,Vector3.zero,4.12f,4.18f,.48f,.48f,12);
            // Bell throat, inward facing, split to keep the brass trim inside its swatch.
            Lathe(M,Vector3.zero,4.52f,4.02f,.35f,.485f,12);
            Lathe(M,Vector3.zero,4.02f,3.53f,.485f,.65f,12);
            Lathe(M,Vector3.zero,3.3f,3.44f,.035f,.16f);
            Lathe(M,Vector3.zero,3.44f,3.62f,.16f,.08f);
            B(W,0,3.87f,0,.13f,.74f,.13f);
            Hip(2.04f,1.15f,5.81f,1.46f,.19f);
        }
        Renderer Save(Transform parent,string label){
            const string house="Assets/House/";
            var path=CourtArt+label+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create=!mesh;
            if(create)mesh=new Mesh{name=label};
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0,uv);
            mesh.subMeshCount=faces.Count;
            var materials=new List<Material>();
            foreach(var group in faces){
                mesh.SetTriangles(group.Value,materials.Count);
                string asset=group.Key switch {
                    S=>house+"Stone.mat",W=>house+"Wood.mat",
                    R=>house+"Roof.mat",C=>house+"Clay.mat",
                    K=>Folder+"Cinderhook/Quarry.mat",
                    M=>"Assets/_Project/Art/Oathfire/Oathfire.mat",_=>CourtArt+"Glass.mat"
                };
                var mat=AssetDatabase.LoadAssetAtPath<Material>(asset);
                if(!mat)throw new FileNotFoundException(asset);
                materials.Add(mat);
            }
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            mesh.Optimize();
            if(create)AssetDatabase.CreateAsset(mesh,path);
            else {EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);}
            var t=new GameObject(label).transform;
            t.SetParent(parent,false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterials=materials.ToArray();
            Debug.Log($"{label}: {mesh.triangles.Length/3} triangles in {mesh.subMeshCount} submeshes");
            return r;
        }
        public static void Build(Transform root){
            var shapes=new GameObject("Walkable structure").transform;
            shapes.SetParent(root,false);
            LOD Level(bool simple,float fraction){
                var kit=new GateMason(simple?null:shapes,simple);
                kit.Keep();kit.Stairs();kit.Crown();
                var renderer=kit.Save(root,simple?"North Watch distant":"North Watch");
                return new LOD(fraction,new[]{renderer});
            }
            var group=root.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]{Level(false,.18f),Level(true,.009f)});
            group.RecalculateBounds();
        }
        public static void BuildBell(Transform root){
            var kit=new GateMason(null,false);
            kit.Bell();
            var bell=kit.Save(root,"Passing bell");
            bell.transform.localPosition=new Vector3(0,0,-4.38f);
        }
    }
    [MenuItem(Menu+"Oathfire/Rebuild north watch")]
    static void BuildNorthWatch(){
        var preview=EditorSceneManager.NewPreviewScene();
        try{
            var root=new GameObject("North Watch");
            SceneManager.MoveGameObjectToScene(root,preview);
            GateMason.Build(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root,NorthWatch,out var ok);
            if(!ok)throw new IOException(NorthWatch);
        }finally{EditorSceneManager.ClosePreviewScene(preview);}
    }
}}
