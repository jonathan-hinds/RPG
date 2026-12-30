using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    const string CampArt=Folder+"Bristlebacks/";

    // All dimensions are metres.
    sealed partial class Hidework {
        readonly bool distant;
        public Hidework(bool distant=false){this.distant=distant;}
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uv=new();
        readonly List<Color> paint=new();
        readonly Dictionary<string,List<int>> faces=new();
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        void Vertex(Vector3 v,float x,float y,Color color){
            vertices.Add(v);uv.Add(new Vector2(x,y));paint.Add(color);
        }
        void Quad(string mat,int a,int b,int c,int d){
            if(!faces.TryGetValue(mat,out var t))faces[mat]=t=new List<int>();
            t.Add(a);t.Add(b);t.Add(c);t.Add(c);t.Add(d);t.Add(a);
        }
        // UV guides describe the cut of a skin or grain along a stave in metres.
        // Unfold each face about its shared diagonal. Both triangles keep their
        // world lengths, even on a twisting strap or the last facet of a tooth.
        // Fit the island to the guide without rescaling it. Preserve the source
        // normals and paint at every split, including smooth hide folds.
        void Finish(Mesh mesh){
            var points=new List<Vector3>();
            var coords=new List<Vector2>();
            var tones=new List<Color>();
            var smooth=new Vector3[vertices.Count];
            var normals=new List<Vector3>();
            foreach(var batch in faces.Values)for(int j=0;j<batch.Count;j+=3){
                int a=batch[j],b=batch[j+1],c=batch[j+2];
                var n=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]).normalized;
                smooth[a]+=n;smooth[b]+=n;smooth[c]+=n;
            }
            foreach(var pair in weld){
                smooth[pair.Item1]=smooth[pair.Item2]=smooth[pair.Item1]+smooth[pair.Item2];
            }
            // Update the existing mesh streams in place so the editor replaces
            // its live vertex buffers as well as the serialized asset.
            mesh.Clear(false);
            mesh.subMeshCount=faces.Count;
            var indices=new List<int[]>();
            foreach(var batch in faces){
                // Furnace shader already compensates for uniform instance scale.
                float repeat=batch.Key switch{"Bone" or "Rootbone"=>3.35f,"HideShadow" or "Fleece"=>1.8f,_=>3.6f};
                var src=batch.Value;
                var dst=new List<int>();
                void Add(int i,Vector2 q){
                    points.Add(vertices[i]);coords.Add(q/repeat);tones.Add(paint[i]);normals.Add(smooth[i].normalized);
                }
                for(int k=0;k<src.Count;k+=6){
                    int a=src[k],b=src[k+1],c=src[k+2],d=src[k+4];
                    var e=vertices[c]-vertices[a];
                    float len=e.magnitude;
                    if(len<.00001f)continue;
                    e/=len;
                    Vector2 Flat(int id,float side){
                        var v=vertices[id]-vertices[a];
                        return new Vector2(Vector3.Dot(e,v),side*Vector3.Cross(e,v).magnitude);
                    }
                    var p=Flat(b,-1);var q=Flat(d,1);var end=new Vector2(len,0);
                    bool tri=d==a;
                    var mid=(p+end+q)/(tri?3:4);
                    var target=(uv[a]+uv[b]+uv[c]+(tri?Vector2.zero:uv[d]))/(tri?3:4);
                    var x=uv[c]-uv[a];
                    var y=uv[d]-uv[b];
                    float direction=x.x*y.y-x.y*y.x<0?-1:1;
                    Vector2 rot=default;
                    void Fit(Vector2 v,Vector2 guide){
                        v-=mid;v.y*=direction;guide-=target;
                        rot+=new Vector2(Vector2.Dot(v,guide),v.x*guide.y-v.y*guide.x);
                    }
                    Fit(default,uv[a]);Fit(p,uv[b]);Fit(end,uv[c]);if(!tri)Fit(q,uv[d]);
                    rot=rot.sqrMagnitude>1e-14f?rot/rot.magnitude:Vector2.right;
                    Vector2 Place(Vector2 v){
                        v-=mid;
                        return target+v.x*rot+direction*v.y*new Vector2(-rot.y,rot.x);
                    }
                    int at=points.Count;
                    Add(a,Place(default));Add(b,Place(p));Add(c,Place(end));
                    dst.Add(at);dst.Add(at+1);dst.Add(at+2);
                    if(!tri){
                        Add(d,Place(q));dst.Add(at+2);dst.Add(at+3);dst.Add(at);
                    }
                }
                indices.Add(dst.ToArray());
            }
            mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,coords);mesh.SetColors(tones);
            for(int i=0;i<indices.Count;i++)mesh.SetTriangles(indices[i],i);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
        }
        readonly List<(int,int)> weld=new();
        static Color Tone(float value,float mask=0)=>new Color(value,value,value,mask);
        static float Phase(Vector3 p)=>Repeat(Sin(Vector3.Dot(p,new Vector3(37.7f,51.13f,29.7f)))*238.76f,1);
        // Parallel-transported rings keep the grain running around the bend.
        void Shaft(string mat,Vector3 a,Vector3 b,float radius,float end,Vector3 bow=default,int steps=1,int sides=8){
            if(distant){
                steps=Max(1,(steps+1)/2);sides=Min(sides,6);
            }
            var line=b-a;
            float length=line.magnitude;
            if(length<.001f)return;
            bool wood=mat=="Timber",bone=mat=="Bone"||mat=="Rootbone",cord=mat=="HideShadow";
            float seed=Phase(a+b);
            bool lip=!distant&&wood&&radius>.074f&&end>.055f&&length>.6f;
            bool socket=!distant&&bone&&radius>.095f&&length>.34f;
            if(cord)sides=distant?(radius>.06f?7:3):5;
            var cuts=new List<float>{0};
            if(lip||socket)cuts.Add(Min(.085f,radius*.35f)/length);
            if(socket)cuts.Add(Min(.27f,radius*.94f)/length);
            for(int i=1;i<steps;i++)cuts.Add(i/(float)steps);
            if(!distant&&wood&&length>1.5f)cuts.Add(.37f+.24f*seed);
            if(lip)cuts.Add(1-Min(.084f,end*.36f)/length);
            cuts.Add(1);cuts.Sort();
            var right=Vector3.zero;
            var prev=a;
            float run=seed*3;
            int first=-1;
            for(int i=0;i<cuts.Count;i++){
                float h=cuts[i];
                if(i>0&&h<1&&(h-cuts[i-1])*length<.008f)continue;
                var center=a+line*h+4*h*(1-h)*bow;
                var dir=(line+4*(1-2*h)*bow).normalized;
                if(i==0)right=Vector3.Cross(dir,Abs(dir.y)>.9f?Z:Y).normalized;
                else right=Vector3.ProjectOnPlane(right,dir).normalized;
                var axis=Vector3.Cross(dir,right);
                run+=Vector3.Distance(center,prev);prev=center;
                float rad=Lerp(radius,end,h);
                float tone=(.87f+.2f*seed)*Lerp(.63f,1.07f,SmoothStep(0,1,h*2.8f));
                if(wood){
                    tone*=.95f;
                    if(lip&&(h==0||h==1)){rad*=.84f;tone*=1.34f;}
                    if(end<.05f)tone=1.31f+.38f*h;
                }
                if(socket){
                    if(i==0){rad*=.86f;tone*=.61f;}
                    if(i==1){rad*=1.09f;tone*=1.35f;}
                    if(i==2)tone*=.85f;
                }
                if(cord)tone=1.23f;
                int start=vertices.Count;
                for(int j=0;j<=sides;j++){
                    float t=2*PI*j/sides;
                    float wave=Cos(3*t+seed*6+h*.8f);
                    float r=rad*(1+.056f*wave+.034f*Sin(t*5+seed));
                    float light=tone*(.98f+.08f*wave+.055f*Cos(t+seed*4));
                    var p=center+r*(right*Cos(t)+axis*Sin(t));
                    float mask=bone?Clamp01(length*h/Min(1.25f,Max(.48f,length*.78f))):cord?.5f:0;
                    float u=seed*2+(t-PI)*.5f*(radius+end);
                    Vertex(p,cord?run:u,cord?u:run,Tone(light,mask));
                    int k=vertices.Count-1;
                    if(first>=0&&j>0)Quad(mat,first+j-1,first+j,k,k-1);
                }
                weld.Add((start,start+sides));first=start;
                if((h==0||h==1)&&rad>(distant?.106f:.042f)&&!cord){
                    // Separate planar end cuts use the Furnace half-width oak swatch.
                    int cap=vertices.Count;
                    var tint=Tone(tone*(wood?1.16f:.78f),wood?1:0);
                    for(int j=0;j<sides;j++){
                        var v=vertices[start+j]-center;
                        Vertex(center+v,Vector3.Dot(v,right)+.17f*(seed-.5f),Vector3.Dot(v,axis),tint);
                    }
                    for(int j=2;j<sides;j++){
                        int u=cap+j-1,v=cap+j;
                        Quad(mat,cap,h==0?v:u,h==0?u:v,cap);
                    }
                }
            }
        }
        // Overlapping, bias-cut turns with a rolled lip and a tucked end.
        void Tie(Vector3 p,Vector3 axis,float size){
            axis.Normalize();
            var x=Vector3.Cross(axis,Abs(axis.y)>.9f?Z:Y).normalized;var z=Vector3.Cross(axis,x);
            float seed=Phase(p),w=Clamp(size*.59f,.062f,.153f);
            if(distant){
                Shaft("HideShadow",p-axis*w*1.32f,p+axis*w*1.32f,size+.021f,size+.019f,default,1,7);
                return;
            }
            int n=size>.19f?12:9;
            for(int band=-1;band<=1;band++){
                float offset=seed*4+band*.54f;
                for(int i=0;i<=n+1;i++){
                    float t=i*2*PI/n+offset;
                    var normal=x*Cos(t)+z*Sin(t);
                    float h=w*(band*.81f+.34f*Sin(t+seed*7+band*.64f)+.2f*i/n);
                    for(int j=0;j<3;j++){
                        float v=j*.5f;
                        float r=size+(j==1?.028f:-.006f)+band*.008f+(i>=n?.016f:0);
                        Vertex(p+axis*(h+(v-.5f)*w)+normal*r,size*t,v*w,
                            Tone((j==0?.52f:j==1?1.57f:.86f)*(.92f+.16f*seed),v));
                        int k=vertices.Count-1;
                        if(i*j>0)Quad("HideShadow",k-4,k-1,k,k-3);
                    }
                }
            }
        }
        // Short lashings across intersecting pieces, pulled around both timbers.
        void CrossTie(Vector3 center,Vector3 lateral,Vector3 upright,Vector3 front){
            if(distant)return;
            for(int sign=-1;sign<=1;sign+=2){
                var end=(lateral*sign+upright)*.73f;
                var last=center+end;
                for(int i=1;i<=10;i++){
                    float t=i*PI/5;
                    var p=center+end*Cos(t)+front*(Sin(t)*.94f);
                    Shaft("HideShadow",last,p,.05f,.052f);
                    last=p;
                }
            }
        }
        // Edge bindings and repairs follow the bend of the leather.
        void Skin(float width,float height,float top,int style){
            const float sag=.39f;
            Vector3 Surface(float u,float v){
                float edge=Sin(PI*u);
                float cut=Abs(Sin(u*9.3f+style))*.41f;
                float bottom=cut+.13f*Sin(u*39)+.08f*Cos(u*71);
                float x=(u-.5f)*width*(1-v*.05f)+.12f*v*Sin(v*4+style);
                return new Vector3(x,top-sag*edge-v*(height-bottom),
                    (.11f*Sin(u*24+v*2)+.065f*Cos(41*u-v)+.23f*edge)*(.32f+v));
            }
            var dye=style switch{0=>new Color(1.45f,1.18f,.87f),1=>new Color(1.21f,.87f,.52f),
                _=>new Color(1.02f,.65f,.4f)};
            void Band(float left,float right,float start,float stop,Color color,float offset,int cols,int rows){
                if(distant){cols=Max(2,cols/2);rows=Max(1,rows/2);}
                for(int j=0;j<=rows;j++)for(int k=0;k<=cols;k++){
                    float t=(float)j/rows,v=Lerp(start,stop,t);
                    float u=Lerp(left,right,(float)k/cols);
                    float shade=(.85f+.15f*Cos(u*24+v*2))*(1-.36f*v);
                    var tint=color*shade;tint.a=1;
                    Vertex(Surface(u,v)-Z*offset,u*width,top-Surface(u,v).y,tint);
                    int n=vertices.Count-1;
                    if(j*k>0)Quad("Rawhide",n-cols-2,n-1,n,n-cols-1);
                }
            }
            // Stitched from three salvaged pieces with different amounts of sun bleaching.
            Band(0,.19f,0,1,dye*.68f,0,10,12);
            Band(.19f,.81f,0,1,dye,0,30,12);
            Band(.81f,1,0,1,dye*1.25f,0,10,12);
            // Bound on both sides so the seams also read from inside the canopy.
            foreach(float seam in new[]{.19f,.81f}){
                Hem(t=>Surface(seam,t)+Z*.042f,X*(seam<.5f?.108f:-.108f),12);
            }
            Hem(t=>Surface(t,.91f)+Z*.035f,Y*.083f,34,false);
            Color hem=new Color(.42f,.27f,.21f);
            Band(0,1,.08f,.115f,hem,.018f,48,1);
            Band(0,1,.87f,.932f,hem,.019f,48,1);
            foreach(float seam in new[]{.19f,.81f}){
                Band(seam-.012f,seam+.012f,.02f,.96f,hem,.023f,2,12);
                if(!distant)for(int j=0;j<10;j++){
                    float t=.09f+.083f*j;
                    Shaft("Rootbone",Surface(seam-.014f,t)-Z*.04f,Surface(seam+.014f,t+.026f)-Z*.04f,.023f,.024f,default,1,5);
                }
            }
            for(int j=0;j<9;j++){
                float u=(j+.5f)/9;
                Shaft("HideShadow",Surface(u,.065f)-Z*.026f,X*((u-.5f)*width)+Y*(top+.13f),.049f,.048f);
            }
        }
        // Run the guide along the surface. Measure low edges from the
        // centre out to avoid stretching a narrow neck to the full width.
        void Patch(int w,int h,System.Func<float,float,Vector3> position,Color color,string mat="Rawhide",float wear=.64f){
            if(distant){w=Max(2,w/2);h=Max(2,h/2);}
            var middle=position(.5f,.5f);
            float seed=Phase(middle);
            float along=seed*2.5f;
            var prev=position(.5f,0);
            for(int j=0;j<=h;j++){
                float v=j/(float)h;
                var row=position(.5f,v);
                along+=Vector3.Distance(prev,row);prev=row;
                var ps=new Vector3[w+1];
                var span=new float[w+1];
                for(int i=0;i<=w;i++){
                    ps[i]=position(i/(float)w,v);
                    if(i>0)span[i]=span[i-1]+Vector3.Distance(ps[i],ps[i-1]);
                }
                for(int i=0;i<=w;i++){
                    float u=i/(float)w;
                    var p=ps[i];
                    float x=span[i]-span[w/2];
                    float shade=(.66f+.37f*Clamp01(p.y/3.7f))*(.96f+.07f*Cos(x*4.5f+v*3+seed*4));
                    if(j==0||j==h||i==0||i==w)shade*=wear;
                    if(mat=="Fleece"){
                        float back=Exp(-x*x*5);
                        shade*=(1.25f-.65f*back-.18f*Cos(v*7+x*3))*(1+.15f*Cos(x*21+v*17));
                    }
                    Vertex(p,x+seed*3,along,color*shade);
                    int k=vertices.Count-1;
                    if(i*j>0)Quad(mat,k-w-2,k-1,k,k-w-1);
                }
            }
        }
        // Raised, dark rolled edges with a lighter hand-stitched return.
        void Hem(System.Func<float,Vector3> curve,Vector3 inset,int count,bool stitches=true){
            if(distant)return;
            var last=curve(0);
            for(int j=1;j<=count;j++){
                float t=j/(float)count;
                var p=curve(t);
                Shaft("HideShadow",last,p,.038f,.042f);
                if(stitches){
                    var a=Vector3.Lerp(last,p,.26f);
                    Shaft("Rootbone",a-inset*.16f,a+inset+(p-last)*.32f,.023f,.018f,default,1,4);
                }
                last=p;
            }
        }
        void Shelter(bool low){
            float ridge=low?3.73f:4.97f;
            // Three pairs of salvaged ribs, with overlapping skins tied along the spine.
            Vector3 Rib(int side,float t,float z){
                float f=(z+3)/6;
                float x=(1-t)*(low&&side<0?2.03f:3.46f)+1.02f*4*t*(1-t);
                return new Vector3(side*(x-.36f*t)+.29f*f,LerpUnclamped(-.67f,ridge-.67f*f,t)+1.58f*t*(1-t),z);
            }
            Shaft("Timber",new Vector3(0,ridge-.17f,-3.75f),new Vector3(.33f,ridge-.96f,3.48f),.17f,.126f);
            foreach(int side in new[]{-1,1}){
                foreach(float z in new[]{-2.86f,.13f,2.86f}){
                    var a=Rib(side,0,z);var b=Rib(side,1,z);
                    Shaft("Bone",a,b,.335f,.14f,Rib(side,.5f,z)-(a+b)*.5f,12,10);
                    Shaft("Bone",b,b+new Vector3(-side*.91f,1.02f-.22f*side,.05f),.145f,.009f,-Y*.19f,6);
                    Tie(Rib(side,.21f,z),(Rib(side,.25f,z)-Rib(side,.19f,z)).normalized,.333f);
                    Tie(Rib(side,.37f,z),(Rib(side,.41f,z)-Rib(side,.33f,z)).normalized,.302f);
                    if(z<0){
                        // Folded skirt on the front rib, with an exposed return.
                        Vector3 Lip(float u,float v){
                            float t=.19f+v*.75f;
                            var p=Rib(side,t,z);
                            var up=(Rib(side,t+.01f,z)-Rib(side,t-.01f,z)).normalized;
                            var inward=Vector3.Cross(up,Z)*-side;
                            return p+inward*(.14f+(.48f-.16f*v+.055f*Sin(v*25))*u)-Z*(.073f+.068f*Sin(PI*u));
                        }
                        Patch(5,25,Lip,low?new Color(1.03f,.51f,.25f):new Color(1.34f,.81f,.43f));
                        Hem(t=>Lip(.96f,t)-Z*.022f,X*side*.086f+Y*.043f,17);
                        CrossTie(Rib(side,.21f,z),Z*.33f,Y*.32f,X*.39f);
                    }
                    Tie(Rib(side,.92f,z),(Rib(side,.96f,z)-Rib(side,.88f,z)).normalized,.23f);
                }
                for(int j=0;j<2;j++){
                    var tint=low?new Color(1.45f,.95f,.55f):new Color(1.63f,1.31f,.96f);
                    if((side<0)==(j==0))tint*=.74f;
                    Vector3 SkinPoint(float u,float v){
                        float z=Lerp(j==0?-2.86f:.056f,j==0?.208f:2.86f,u);
                        float edge=.11f+.036f*Sin(u*19+side)+.03f*Sin(u*29)+.07f*u;
                        float t=Lerp(edge,.975f,v);
                        float sag=Sin(u*PI)*Sin(v*PI);
                        return Rib(side,t,z)-X*side*(.093f+.16f*sag)+Y*(.13f*v-.22f*sag+.046f*Sin(u*23+v*3)+j*.04f);
                    }
                    Patch(18,16,SkinPoint,tint);
                    Hem(u=>SkinPoint(u,.035f)+X*side*.034f,Y*.095f,13);
                    // A slightly lifted overfold where the next skin laps under.
                    Vector3 Over(float u,float v)=>SkinPoint(.49f+.07f*u+.018f*Sin(8*v),v)+side*X*.049f;
                    if(!distant)Patch(3,14,Over,tint*.69f);
                    Hem(t=>Over(.85f,t)+side*X*.025f,-Z*.086f,16);
                    if(!distant)for(int k=1;k<5;k++){
                        float u=.2f*k;
                        Shaft("HideShadow",SkinPoint(u,.025f),Rib(side,.21f,SkinPoint(u,0).z)+side*X*.11f,.042f,.035f);
                    }
                    if(!distant)for(int k=0;k<10;k++){
                        float u=.05f+.1f*k;
                        Shaft("HideShadow",SkinPoint(u,.95f),SkinPoint(u+.032f,1)+Y*.13f,.04f,.047f);
                    }
                }
                Shaft("Timber",Rib(side,.21f,-3.18f),Rib(side,.21f,3.28f),.147f,.09f);
            }
            Vector3 Back(float u,float v){
                float t=.055f+.865f*v;
                return Vector3.Lerp(Rib(-1,t,2.75f),Rib(1,t,2.75f),u)+Z*(.13f*Cos(22*u)-.16f*Sin(v*PI));
            }
            Patch(26,14,Back,new Color(1.2f,.79f,.47f));
            foreach(float seam in new[]{.32f,.71f})
                Hem(t=>Back(seam,t)-Z*.032f,X*.097f,13);
            // Timber sockets and a rolled lip across the rear foot.
            Hem(t=>Back(t,.22f)-Z*.038f,Y*.076f,22,false);
            // A second strip shelters the join at the ridge.
            Patch(8,32,(u,v)=>new Vector3((u-.5f)*1.58f+.29f*v,ridge+.21f-.69f*v-1.29f*Abs(u-.5f)+.063f*Sin(17*v),-3.22f+6.37f*v),
                new Color(1.12f,.52f,.28f));
            CrossTie(new Vector3(0,ridge-.26f,-2.89f),X*.43f,Y*.32f,Z*.33f);
        }
        void Stretcher(){
            foreach(int sign in new[]{-1,1}){
                Shaft("Timber",new Vector3(sign*2.3f,-.72f,-.18f),new Vector3(sign*2.04f,3.48f,.35f),.18f,.11f);
                Shaft("Bone",new Vector3(sign*2.1f,2.75f,.23f),new Vector3(sign*1.68f,4.25f,.34f),.19f,.013f,X*sign*.21f,6);
                Shaft("Timber",new Vector3(sign*2.3f,-.52f,1.62f),new Vector3(sign*2.12f,2.24f,.14f),.12f,.096f);
                Tie(new Vector3(sign*2.08f,3.16f,.29f),Y,.218f);
                CrossTie(new Vector3(sign*2.07f,3.15f-.06f*sign,.21f),X*.275f,Y*.235f,Z*.29f);
                CrossTie(new Vector3(sign*2.22f,.5f,-.12f),X*.2f,Y*.23f,Z*.28f);
                Tie(new Vector3(sign*2.14f,2.16f,.2f),Y,.19f);
            }
            Shaft("Timber",new Vector3(-2.57f,3.22f,.14f),new Vector3(2.62f,3.08f,.14f),.112f,.14f);
            Shaft("Timber",new Vector3(-2.5f,.45f,-.19f),new Vector3(2.5f,.54f,-.19f),.135f,.093f);
            Vector3 Pelt(float u,float v){
                float a=2*u-1,b=2*v-1;
                return new Vector3(a*(1.13f+.62f*Pow(b,4)+.1f*Cos(v*17)+.06f*Sin(v*37)),1.76f+b*(1.01f+.154f*Cos(u*12)+.061f*Sin(u*37)),.3f*v-.21f+.068f*Sin(u*9+v*5));
            }
            Patch(26,24,Pelt,new Color(1.83f,1.34f,.84f),"Fleece",.46f);
            // Pinched eyes at each tension point and two repairs in the belly.
            if(!distant)foreach(float v in new[]{.38f,.46f,.54f,.62f}){
                Shaft("HideShadow",Pelt(.62f,v)-Z*.021f,Pelt(.72f,v+.04f)-Z*.022f,.022f,.021f);
            }
            for(int j=0;j<=7;j++)foreach(int k in new[]{0,1}){
                float t=j/7f;
                if(!distant)foreach(var edge in new[]{Pelt(t,k),Pelt(k,t)})
                    Shaft("Rootbone",edge-Z*.05f,edge+Z*.054f,.072f,.063f,default,1,6);
                Shaft("HideShadow",Pelt(t,k),new Vector3((t-.5f)*3.95f,k==0?.51f:3.16f,k==0?-.2f:.13f),.028f,.025f);
                Shaft("HideShadow",Pelt(k,t),new Vector3((k-.5f)*(4.48f-.31f*t),.6f+2.47f*t,-.08f+.34f*t),.028f,.021f);
            }
        }
        void Screen(){
            for(int j=0;j<13;j++){
                float x=(j-6)*.49f;
                float h=2.18f+.34f*Cos(j*.85f)+.29f*Sin(2*j);
                var foot=new Vector3(x,-.64f,.098f*Sin(j));
                var tip=new Vector3(x*1.075f,h,-.21f+.12f*Cos(j));
                Shaft("Timber",foot,tip,.255f,.183f);
                Shaft(j%4==0?"Bone":"Timber",tip-Y*.11f,tip+Y*(j%4==0?1.2f:.37f)+X*.11f,.19f,.008f,Z*.087f,4);
                if(j%4==0)Tie(tip-Y*.17f,Y,.22f);
                if(j%3==0){
                    float y=j%2==0?.66f:1.51f;
                    var p=Vector3.Lerp(foot,tip,(y-foot.y)/(tip.y-foot.y));
                    CrossTie(p-Z*.15f,X*.26f,Y*.25f,Z*.42f);
                }
            }
            foreach(float h in new[]{.62f,1.46f})Shaft("Timber",new Vector3(-3.33f,h,-.39f),new Vector3(3.35f,h+.12f,-.39f),.112f,.131f);
        }
        // The litter has no wheels. Two poles drag behind the bearer and the
        // same hide thongs that hold a windbreak secure the rolled skin.
        void Litter(bool loaded){
            for(int side=-1;side<=1;side+=2){
                var toe=new Vector3(side*.55f,.18f,-2.78f);
                var back=new Vector3(side*1.17f,.19f,2.29f);
                Shaft("Timber",toe,back,.084f,.145f,Y*.09f,4);
                Shaft("Bone",back-Z*.74f,back+Z*.56f+Y*.38f,.16f,.018f,-Y*.17f,6);
                Tie(back-Z*.46f,Z,.178f);
            }
            for(int j=0;j<5;j++){
                float z=-.59f+j*.54f;
                float w=1.04f+j*.08f;
                Shaft("Timber",new Vector3(-w,.35f,z),new Vector3(w,.33f,z+.055f),.11f,.09f);
            }
            Vector3 Bed(float u,float v)=>new Vector3((u-.5f)*(1.81f+.42f*v),.45f+.046f*Sin(u*13+v),-.77f+v*2.63f);
            Patch(10,12,Bed,new Color(1.27f,.84f,.54f));
            foreach(int side in new[]{0,1}){
                Hem(v=>Bed(side,v),X*(side==0?.09f:-.09f)+Y*.023f,11);
                foreach(float v in new[]{.07f,.89f})CrossTie(Bed(side,v)-Y*.16f,X*.22f,Z*.25f,Y*.24f);
            }
            if(!loaded)return;
            for(int j=0;j<2;j++){
                float z=.06f+.96f*j;
                Patch(18,12,(u,v)=>new Vector3((u-.5f)*(2.17f-.45f*j),.91f+(.43f+.039f*Cos(u*14))*Cos(PI*2*v),z+.42f*Sin(PI*2*v)),
                    j==0?new Color(1.69f,1.32f,.93f):new Color(1.19f,.72f,.45f));
                foreach(int sign in new[]{-1,1}){
                    var p=new Vector3(.52f*sign,.91f,z);
                    Patch(7,16,(u,v)=>new Vector3(sign*(1.085f-.225f*j),.91f+.436f*u*Cos(2*PI*v),z+.42f*u*Sin(2*PI*v)),new Color(1.2f,.92f,.63f));
                    // Spiral of the cut edge is visible from the road.
                    Vector3 Roll(int a){
                        float t=a*.58f;
                        return new Vector3(sign*(1.096f-.225f*j),.91f,z)+(.07f+.014f*a)*(Y*Cos(t)+Z*Sin(t));
                    }
                    if(!distant)for(int k=0;k<24;k++)Shaft("HideShadow",Roll(k),Roll(k+1),.025f,.024f);
                    Shaft("HideShadow",p+Y*.439f-Z*.12f,new Vector3(sign*.84f,.25f,z-.39f),.043f,.039f,-Z*.24f,5);
                    if(!distant)for(int a=0;a<12;a++){
                        Vector3 At(float t)=>p+.467f*(Y*Cos(t)+Z*Sin(t));
                        Shaft("HideShadow",At(a*PI/6),At((a+1)*PI/6),.054f,.054f);
                    }
                }
            }
        }
        void Offcuts(){
            for(int j=0;j<4;j++){
                var p=new Vector3(.38f*j-.62f,.16f,.16f*Sin(j*7));
                var q=p+new Vector3(.54f-.31f*j,.03f,1.04f+.22f*j);
                Shaft("Bone",p,q,.17f,.032f,new Vector3(.24f,.11f,0),6);
            }
            Shaft("Bone",new Vector3(-1.21f,.15f,.44f),new Vector3(1.36f,.29f,.65f),.205f,.028f,new Vector3(0,.41f,-.16f),7);
        }
        // Spare hunting spears rest against a forked horizontal beam. The
        // thongs wrap the forks, while individual points lean at different angles.
        void SpearRest(){
            foreach(int side in new[]{-1,1}){
                var top=new Vector3(side*1.58f,2.34f,.07f);
                Shaft("Timber",new Vector3(side*1.68f,-.68f,-.38f),top,.205f,.137f);
                Shaft("Timber",new Vector3(side*1.76f,-.62f,1.19f),top,.155f,.102f);
                Shaft("Bone",top-Y*.53f,top+X*side*.62f+Y*.86f,.225f,.012f,-X*side*.24f,7);
                Tie(top-Y*.31f,Y,.232f);
                CrossTie(top-Y*.33f-Z*.09f,X*.31f,Y*.29f,Z*.34f);
                CrossTie(new Vector3(side*1.64f,.63f,-.24f),X*.23f,Y*.25f,Z*.3f);
            }
            Shaft("Timber",new Vector3(-2.2f,1.96f,-.14f),new Vector3(2.28f,2.06f,-.14f),.147f,.117f);
            Shaft("Timber",new Vector3(-1.82f,.61f,-.32f),new Vector3(1.91f,.64f,-.32f),.12f,.09f);
            for(int j=-2;j<=2;j++){
                var a=new Vector3(j*.43f,-.29f,-.64f);
                var b=new Vector3(j*.61f+.1f*Sin(j*3.8f),2.58f+.24f*Cos(j*2.2f)+.09f*j,-.29f+.05f*j);
                var axis=(b-a).normalized;
                Shaft("Timber",a,b,.072f,.058f);
                var shoulder=b+axis*.18f;
                Shaft("Rootbone",b-axis*.133f,shoulder,.092f,.143f,default,1,5);
                Shaft("Bone",shoulder-axis*.044f,b+axis*(.8f+.12f*Cos(j*4)),.158f,.009f,X*(j*.028f),4,5);
                Tie(b-axis*.089f,axis,.101f);
                Tie(Vector3.Lerp(a,b,.54f),axis,.074f);
            }
        }
        // A split carcass with uneven cut ends and a run of exposed vertebrae.
        void PickedClean(){
            for(int j=0;j<10;j++){
                float t=j/9f,x=(t-.5f)*6.82f;
                var p=new Vector3(x,.23f+.23f*Sin(PI*t),.34f*Sin(4*t));
                Shaft("Rootbone",p-X*.41f,p+X*.435f,.355f,.248f);
                Shaft("Bone",p-Y*.09f,p+Y*(.49f+.38f*Sin(PI*t))-X*.36f,.237f,.055f,default,1,6);
                if(j==0||j>7)continue;
                foreach(int s in new[]{-1,1}){
                    float r=.96f+1.04f*Sin(PI*t)+.092f*Sin(j*7+s*2);
                    bool snapped=s<0&&j is 2 or 3 or 6||s>0&&j==5;
                    var middle=p+new Vector3(.08f,r*.52f,s*r);
                    var end=p+new Vector3(.19f+.31f*Sin(j*1.9f),r*(snapped?.86f:1.59f),s*r*(snapped?1.06f:.46f));
                    Shaft("Rootbone",p,middle,.238f,.176f,-Y*.23f+Z*(s*.15f),5);
                    Shaft("Bone",middle-Y*.08f,end,.184f,snapped?.142f:.029f,Z*(s*(snapped?.03f:.51f)),7);
                    if(snapped&&!distant){
                        Shaft("Rootbone",end-Y*.078f,end+X*.071f+Y*.22f-Z*.073f,.098f,.017f,default,1,5);
                        Shaft("Bone",end-Y*.072f-X*.05f,end-X*.127f+Y*.13f+Z*.076f,.063f,.011f,default,1,5);
                    }
                }
            }
        }
        // A broken return for the old timber barricades. One jaw is still lashed on.
        void BrokenReturn(){
            for(int j=0;j<6;j++){
                float x=(j-2.5f)*.66f;
                var b=new Vector3(x,.43f+.37f*j+.27f*Cos(j*3),.02f);
                Shaft("Timber",new Vector3(x-.16f,-.67f,.15f),b,.219f,.166f);
                Shaft("Timber",b-Y*.05f,b+Y*.36f-X*.13f,.17f,.013f);
                if(j<4)Shaft("Timber",b-Y*.087f+Z*.083f,b+Y*.25f+X*.115f+Z*.099f,.092f,.017f);
                if(j==2||j==4||j==5)
                    CrossTie(new Vector3(x-.055f,.94f+.34f*x,-.089f),X*.234f,Y*.229f,Z*.33f);
            }
            Shaft("Timber",new Vector3(-2.63f,.04f,-.23f),new Vector3(2.36f,1.73f,-.23f),.174f,.116f);
            Shaft("Bone",new Vector3(.7f,-.47f,-.56f),new Vector3(2.26f,3.77f,-.35f),.41f,.018f,X*.59f,10);
            Tie(new Vector3(1.8f,1.48f,-.49f),Y,.32f);
        }
        void Model(string key){
            switch(key){
                case "SpearRest":SpearRest();break;
                case "Carcass":PickedClean();break;
                case "BrokenReturn":BrokenReturn();break;
                case "Drag":case "EmptyDrag":Litter(key=="Drag");break;
                case "Offcuts":Offcuts();break;
                case "Lair":case "LeanTo":Shelter(key=="LeanTo");break;
                case "StretchingFrame":Stretcher();break;
                case "Thornwork":Screen();break;
                case "Quills":
                    for(int j=-1;j<=1;j++){
                        var a=X*.39f*j-Y*.45f;
                        var b=Y*(j==0?3.2f:j<0?2.67f:3.5f)+X*j*.79f+Z*j*.23f;
                        Shaft("Timber",a,b,.105f,.072f);
                        Shaft("Bone",b-Y*.5f,b+Y*.71f+X*j*.24f,.151f,.009f,-X*j*.093f,4);
                        Tie(b-Y*.36f,(b-a).normalized,.153f);
                        Tie(Vector3.Lerp(a,b,.49f),(b-a).normalized,.098f);
                    }
                    break;
                default:
                    float width=key=="Flank"?6.62f:8.03f;
                    Shaft("Timber",-X*width*.5f+Y*4.32f,X*width*.5f+Y*4.32f,.084f,.10f);
                    Skin(width-.56f,key=="Flank"?2.28f:3.06f,4.16f,key=="Flank"?2:key=="Pelt"?0:1);
                    break;
            }
        }
        void Bind(GameObject piece,string key){
            Model(key);
            string id=distant?key+"Far":key;
            string path=CampArt+id+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)mesh=new Mesh{name=id};
            Finish(mesh);
            if(AssetDatabase.Contains(mesh)){
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }else AssetDatabase.CreateAsset(mesh,path);
            piece.GetComponent<MeshFilter>().sharedMesh=mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterials=faces.Keys.Select(m=>AssetDatabase.LoadAssetAtPath<Material>(Kilns+m+".mat")).ToArray();
        }
        public void Build(string key){
            var piece=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer),typeof(LODGroup));
            try{
                var r=piece.GetComponent<MeshRenderer>();
                Bind(piece,key);
                var far=new GameObject("Distance",typeof(MeshFilter),typeof(MeshRenderer));
                far.transform.SetParent(piece.transform,false);
                new Hidework(true).Bind(far,key);
                void Box(float x,float z,float width,float length,float height){
                    var c=piece.AddComponent<BoxCollider>();
                    c.center=new Vector3(x,height*.5f-.23f,z);c.size=new Vector3(width,height+.46f,length);
                }
                switch(key){
                    case "SpearRest":Box(0,.01f,3.52f,1.15f,2.38f);break;
                    case "Carcass":Box(-.3f,0,5.26f,3.38f,1.75f);break;
                    case "BrokenReturn":Box(0,-.1f,3.9f,.79f,1.52f);break;
                    case "Drag":Box(0,.5f,1.98f,2.05f,1.22f);break;
                    case "LeanTo":case "Lair":
                        bool low=key=="LeanTo";
                        Box(low?-2.14f:-3.12f,0,1.17f,6.2f,2.84f);
                        Box(3.32f,0,1.2f,6.2f,2.84f);
                        Box(low?.64f:.16f,2.72f,low?5.4f:6.42f,.54f,3.27f);
                        break;
                    case "StretchingFrame":Box(0,.19f,4.53f,.68f,3.14f);break;
                    case "Thornwork":Box(0,-.12f,6.3f,.81f,2.3f);break;
                }
                var lod=piece.GetComponent<LODGroup>();
                lod.SetLODs(new[]{
                    new LOD(.155f,new Renderer[]{r}),
                    new LOD(.027f,new Renderer[]{far.GetComponent<MeshRenderer>()})
                });
                lod.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(piece,CampArt+key+".prefab");
            }finally{Object.DestroyImmediate(piece);}
        }
    }
    [MenuItem(CampMenu+"Build hide and bone kit")]
    static void MakeHides(){
        if(!AssetDatabase.IsValidFolder(Folder+"Bristlebacks"))AssetDatabase.CreateFolder(Folder.TrimEnd('/'),"Bristlebacks");
        foreach(var piece in new[]{"SpearRest","Carcass","BrokenReturn","Drag","EmptyDrag","Offcuts","Lair","LeanTo","StretchingFrame","Thornwork","Quills","Pelt","Flank","Warhide"})new Hidework().Build(piece);
    }
}}
