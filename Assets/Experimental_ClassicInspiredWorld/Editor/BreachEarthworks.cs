using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RPGClone.Enemies;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        const string Works = "06 Earthworks and thresholds";
        const string Stonework = "Assets/Experimental_ClassicInspiredWorld/Cinderhook/BreachStone.asset";

        // Displacements from the installed Breach, in metres. The exchange, old
        // sorting loft and all the quest interactions stay on their original bench.
        static float Relief(float x,float z)
        {
            float west=Ease(381,338,x)*Ease(259,304,x);
            float south=Ease(2491,2444,z)*Ease(492,444,x)*Ease(273,311,x);
            float dy=Max(6.6f*west,7.8f*south)*Ease(2391,2423,z)*Ease(2566,2529,z);
            dy+=4.8f*Ease(462,485,x)*Ease(529,502,x)*Ease(2499,2525,z)*Ease(2571,2544,z);
            // The crossroad is the low point. The bridge stays level, with
            // space for a second, continuous freight route beneath the arch.
            dy-=2.4f*Ease(29,5,new Vector2(x-379,z-2499).magnitude);
            float crossing=Ease(316,357,x)*Ease(434,391,x);
            dy=Max(dy,3.6f*crossing*Ease(2507,2540,z)*Ease(2568,2553,z));
            dy+=crossing*(3.6f*Ease(2580,2597,z)-1.5f*Ease(15,6,Abs(z-2574)));
            float high=Ease(238,274,x)*Ease(503,465,x);
            float rise=4.6f+4.1f*Ease(388,302,x)+2.7f*Ease(409,458,x);
            dy=Lerp(dy,high*rise,Ease(2598,2655,z));
            dy*=Ease(2724,2684,z);

            // Outer shoulders interrupt long wall runs. The inside of each
            // bend stays lower so the next opening remains visible.
            float Bank(float a,float b,float w,float h,float angle)
            {
                float u=x-a,v=z-b,c=Cos(angle*Deg2Rad),s=Sin(angle*Deg2Rad);
                return Ease(1,.13f,new Vector2((u*c-v*s)/w,(u*s+v*c)/h).magnitude
                    +.14f*(PerlinNoise(.1f*x,.1f*z)-.5f));
            }
            return dy+4.7f*Bank(487,2445,13,23,116)+3.4f*Bank(507,2481,12,16,120)
                +3.7f*Bank(510,2517,15,36,100)+3*Bank(472,2544,11,12,32)
                +3.1f*Bank(390,2482,17,12,23)+3.6f*Bank(385,2536,12,18,103)
                +3.8f*Bank(351,2512,12,8,32)+2.8f*Bank(409,2474,10,16,65)
                +4.5f*Bank(364,2459,12,15,32)+3.7f*Bank(309,2478,22,15,77)
                +3*Bank(332,2549,17,11,9)+3.8f*Bank(403,2602,22,11,8)
                +4.8f*Bank(290,2676,18,14,29)+4.4f*Bank(355,2687,36,15,7)
                +4.5f*Bank(411,2684,28,15,161)+3.6f*Bank(462,2664,20,13,60)
                +3.9f*Bank(481,2617,28,17,86)+3.5f*Bank(279,2629,14,19,14);
        }

        static void BenchBreach(TerrainData d,List<BreachPlot> plots)
        {
            const int left=152,bottom=1588,w=208,h=234;
            if(d.heightmapResolution!=2049 || d.alphamapWidth!=2048 || d.size!=new Vector3(3072,400,3072))
                throw new InvalidDataException("Unexpected Highlands terrain");
            var grid=d.GetHeights(left,bottom,w,h);
            var pads=plots.Where(p=>p.rx>0).ToArray();
            var level=pads.Select(p=>p.key=="Tollgate" && p.x>480 ? 0 : Relief(p.x,p.z)).ToArray();
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++){
                float x=(left+i)*1.5f,z=(bottom+j)*1.5f;
                float add=Relief(x,z),nearest=1.6f,inside=add;
                for(int k=0;k<pads.Length;k++){
                    var p=pads[k];
                    if(Abs(x-p.x)>40||Abs(z-p.z)>40)continue;
                    float e=p.Edge(x,z);
                    if(p.key=="Tollgate" && p.x>480)
                        e=Max(Abs((x-p.x)*p.cos-(z-p.z)*p.sin)-5,Abs((x-p.x)*p.sin+(z-p.z)*p.cos)-5);
                    add=Lerp(add,level[k],Ease(9,1.6f,e));
                    if(e<nearest){ nearest=e;inside=level[k]; }
                }
                if(nearest<1.6f)add=inside;
                float landing=Max(Abs(x-372)-6,Abs(Abs(z-2574)-24)-3);
                add=Lerp(add,3.6f,Ease(6,0,landing));
                // Protect the exchange and the sightline to the hidden jar.
                add*=1-Ease(7,0,Max(Max(406-x,x-462),Max(2487-z,z-2531)));
                add*=1-Ease(12,5,new Vector2(x-476.6f,z-2493).magnitude);
                add*=1-Ease(12,4,new Vector2(x-453.6f,z-2472).magnitude);
                add*=1-Ease(9,3,new Vector2(x-516.6f,z-2467).magnitude);
                float y=grid[j,i]*400+add;
                void Hearth(float a,float b,float height){
                    y=Lerp(y,height,Ease(5.7f,2.4f,new Vector2(x-a,z-b).magnitude));
                }
                Hearth(330,2503,120.65f);
                Hearth(435,2475,114.65f);
                Hearth(327,2655,133.35f);
                Hearth(380,2488,112.5f);
                Hearth(349,2502,117.7f);
                Hearth(319,2634,124.9f);
                Hearth(326,2581,98.8f);
                Hearth(329,2582,98.8f);
                Hearth(331,2657,132.9f);
                Hearth(322,2634,124.15f);
                Hearth(311,2623,120.7f);
                Hearth(354,2488,113.45f);
                // Carry a consistent rolling grade through the switchbacks,
                // including the split below the lodge and the two gully exits.
                void Rise(float a,float b,float start,float u,float v,float end,float radius=3.2f){
                    Vector2 axis=new(u-a,v-b),r=new(x-a,z-b);
                    float t=Clamp01(Vector2.Dot(r,axis)/axis.sqrMagnitude);
                    y=Lerp(y,Lerp(start,end,t),Ease(radius+4,radius,(r-t*axis).magnitude));
                }
                Rise(306,2591,111.9f,296,2606,116.5f);
                Rise(301,2627,120.4f,316,2641,129.4f);
                Rise(332,2647,130.7f,316,2641,129.4f);
                Rise(316,2641,129.4f,303,2648,135.3f,2.7f);
                Rise(316,2641,129.4f,326,2648,131.45f,2.7f);
                Rise(437,2587,106.97f,439,2604,113.4f);
                Rise(439,2604,113.4f,446,2620,116.7f);
                Rise(322,2535,118.2f,315,2559,107.8f,4.6f);
                Rise(312,2538,117.8f,314,2554,110.1f,3.4f);
                Rise(335,2485,120.9f,353,2483,113.46f);
                Rise(301,2627,120.4f,316,2641,129.4f,3.6f);
                Rise(372,2530,113.02f,385,2536,113.64f);
                Rise(385,2536,113.64f,402,2540,113.1f);
                Rise(452,2576,109.22f,452,2593,109.22f,4);
                Rise(498,2507,114.8f,499,2518,116.7f,4);
                Rise(316,2641,129.4f,303,2648,135.3f,3.1f);
                // Join the watch toes to the adjacent lane at walking grade.
                Rise(439,2604,116.3f,446,2620,117.4f,3.6f);
                Rise(437,2587,107.1f,439,2604,116.3f,3.5f);
                Rise(440,2604,116.6f,447,2604,117.95f,3.5f);
                Rise(445,2604,117.95f,453,2608,117.95f,3);
                Rise(297,2644,133.36f,301,2644,133.36f,3.1f);
                Hearth(453,2641,129.95f);

                // Finish the full footing, including the two porch posts.
                for(int k=0;k<pads.Length;k++){
                    var p=pads[k];
                    if(p.key is not ("Bunkhouse" or "Smokery")||Abs(x-p.x)>17||Abs(z-p.z)>17)continue;
                    float u=Abs((x-p.x)*p.cos-(z-p.z)*p.sin),v=(x-p.x)*p.sin+(z-p.z)*p.cos;
                    float edge=Min(Max(u-p.rx+.7f,Abs(v)-(p.rz-2.4f)),Max(u-4.1f,Abs(v-6)-4));
                    float fixedY=p.x switch{345=>120.09f,478=>113.03f,433=>115.29f,318=>121.70f,455=>131.83f,_=>0};
                    if(fixedY>0)y=Lerp(y,fixedY,Ease(3.5f,1.2f,edge));
                }
                grid[j,i]=y/400;
            }
            d.SetHeights(left,bottom,grid);
        }

        // Start climbing before the turn. A shorter ramp leaves the lane
        // disconnected at the toe of the east watch after voxelization.
        static void FreightAscent(TerrainData d)
        {
            const int left=287,bottom=1715,w=11,h=25;
            var heights=d.GetHeights(left,bottom,w,h);
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++){
                float x=(left+i)*1.5f,z=(bottom+j)*1.5f;
                float centre=437.5f+1.6f*Ease(2587,2603,z);
                float f=Ease(6.3f,3.5f,Abs(x-centre))*Ease(2574,2582,z)*Ease(2607,2602,z);
                float y=Lerp(105.55f,116.85f,InverseLerp(2578,2603,z));
                heights[j,i]=Lerp(heights[j,i],y/400,f);
            }
            d.SetHeights(left,bottom,heights);
        }

        // Keep the broadest, palest strip for wagons. Short cross-grain paths
        // connect the work fronts, with patches of old turf between them.
        static void BreachMargins(TerrainData d,List<BreachPlot> plots,List<FreightLane> lanes)
        {
            const int left=160,bottom=1598,w=194,h=213;
            var layers=d.GetAlphamaps(left,bottom,w,h);
            var paths=new List<FreightLane>();
            void Path(float x,float z,float u,float v,float r=1.45f){
                paths.Add(new FreightLane{a=new(x,z),delta=new(u-x,v-z),width=r});
            }
            Path(385,2519,392,2519,2.3f); Path(390,2518,406,2506);
            Path(306,2662,317,2655,2); Path(323,2498,331,2502,2.1f);
            Path(338,2498,333,2495); Path(432,2467,436,2476,1.8f);
            Path(380,2488,390,2480,2); Path(375,2654,386,2650);
            Path(399,2632,401,2643,2); Path(403,2655,405,2642,2.3f);
            Path(428,2661,430,2648); Path(364,2663,363,2650);
            Path(348,2524,353,2517,1.9f); Path(349,2473,353,2484);
            Path(447,2650,456,2650,2); Path(475,2510,474,2503);
            Path(358,2634,364,2633,2.4f); Path(444,2580,453,2584);
            Path(410,2454,407,2469); Path(392,2498,396,2480);
            Path(383,2536,372,2540); Path(432,2522,446,2525);
            float Edge(Vector2 pt,List<FreightLane> lines){
                float near=200;
                foreach(var l in lines)near=Min(near,l.Distance(pt));
                return near;
            }
            var primary=lanes.Where(l=>l.width>=4||l.a.y==2574&&l.a.x>=315&&l.a.x<419).ToList();
            var walls=plots.Where(p=>p.key is "Curtain" or "Breach").ToArray();
            var pads=plots.Where(p=>p.rx>0).ToArray();
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++){
                float x=(left+i+.5f)*1.5f,z=(bottom+j+.5f)*1.5f;
                float blend=Ease(0,13,Min(Min(x-241,528-x),Min(z-2402,2710-z)));
                if(blend<=0)continue;
                Vector2 pt=new(x,z);
                float grain=PerlinNoise(.31f*x,.31f*z)-.5f,tuft=PerlinNoise(.093f*x,.093f*z)-.5f;
                float drift=grain*2+tuft*3, slope=d.GetSteepness(x/3072,z/3072);
                float trunk=Ease(2.4f,-1.9f,Edge(pt,primary)+drift);
                float minor=Ease(1.8f,-1.8f,Edge(pt,lanes)+drift+.65f);
                float foot=Ease(1.8f,-1.5f,Edge(pt,paths)+drift*.7f);
                float traffic=Max(trunk*.97f,Max(minor*.66f,foot*.7f))*(.94f+.19f*grain+.22f*tuft);
                float baseEdge=100;
                foreach(var p in pads)baseEdge=Min(baseEdge,p.Edge(x,z));
                float wall=100;
                foreach(var p in walls)wall=Min(wall,Max(Abs((x-p.x)*p.cos-(z-p.z)*p.sin)-10,Abs((x-p.x)*p.sin+(z-p.z)*p.cos)-2));
                float gravel=Max(Ease(15,40,slope+drift*4),.56f*Ease(4,0,wall+drift));
                float road=Clamp01(traffic)*(1-.86f*gravel);
                float rock=gravel*(.82f+.28f*grain)*(1-road);
                float grass=Clamp01(.8f+tuft*1.3f+grain*.4f)*Ease(-2,2.8f,baseEdge+drift)
                    *(1-rock-road)*(1-.73f*Max(trunk,minor));
                layers[j,i,0]=Lerp(layers[j,i,0],grass,blend);
                layers[j,i,1]=Lerp(layers[j,i,1],1-grass-rock-road,blend);
                layers[j,i,2]=Lerp(layers[j,i,2],rock,blend);
                layers[j,i,3]=Lerp(layers[j,i,3],road,blend);
            }
            d.SetAlphamaps(left,bottom,layers);
            d.SetBaseMapDirty();
            d.alphamapTextures[0].Apply(true);
            float cell=3072f/d.detailWidth;
            int x0=CeilToInt(254/cell),z0=CeilToInt(2410/cell);
            int nx=FloorToInt(518/cell)-x0,nz=FloorToInt(2698/cell)-z0;
            var rng=new System.Random(8762);
            for(int k=0;k<d.detailPrototypes.Length;k++){
                var cells=d.GetDetailLayer(x0,z0,nx,nz,k);
                for(int j=0;j<nz;j++)
                for(int i=0;i<nx;i++){
                    float x=(x0+i+.5f)*cell,z=(z0+j+.5f)*cell;
                    Vector2 pt=new(x,z);
                    float gap=Min(Edge(pt,lanes),Edge(pt,paths));
                    if(gap<1.2f || Abs(x-372)<8&&Abs(z-2574)<29 ||
                        plots.Any(p=>p.Edge(x,z)<1.5f) || d.GetSteepness(x/3072,z/3072)>30 ||
                        x>403&&x<483&&z>2482&&z<2534){
                        cells[j,i]=0;
                        continue;
                    }
                    bool bank=walls.Any(p=>new Vector2(x-p.x,z-p.z).magnitude<14)
                        || pads.Any(p=>p.Edge(x,z)<6) || d.GetSteepness(x/3072,z/3072)>10;
                    if(!bank)continue;
                    float patch=PerlinNoise(x*.16f,z*.16f);
                    cells[j,i]=k==0 ? RoundToInt(Ease(.25f,.72f,patch)*7) :
                        gap>2.7f&&patch>.47f&&rng.NextDouble()<.17 ? 1 : 0;
                }
                d.SetDetailLayer(x0,z0,k,cells);
            }
        }

        // Each stretch is batched separately for frustum and distance culling.
        // Pavers follow the sampled earth at each corner. Wall courses stay level.
        static void QuarryWork(Transform parent,bool save)
        {
            var stone=Read<Material>("Assets/Experimental_ClassicInspiredWorld/Cinderhook/Quarry.mat");
            var rng=new System.Random(438);
            float Rand(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var indices=new List<int>();
            Vector3 origin=default;
            bool first=true;
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                int n=vertices.Count;
                vertices.Add(a-origin);vertices.Add(b-origin);vertices.Add(c-origin);vertices.Add(d-origin);
                float u=Rand(0,1),v=Rand(0,1),du=(b-a).magnitude*.48f,dv=(d-a).magnitude*.48f;
                uv.Add(new(u,v));uv.Add(new(u+du,v));uv.Add(new(u+du,v+dv));uv.Add(new(u,v+dv));
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
            }
            void Block(Vector3 at,Quaternion q,float width,float depth,float height,bool paving){
                float w=width*.5f,d=depth*.5f,lip=Rand(.038f,.076f);
                Vector3 Corner(float a,float b){
                    var p=at+q*new Vector3(a*(w-Rand(0,.036f)),0,b*(d-Rand(0,.028f)));
                    if(paving)p.y+=Ground(p.x,p.z).y;
                    return p;
                }
                var ring=new[]{Corner(-1,-1),Corner(-1,1),Corner(1,1),Corner(1,-1)};
                Vector3 Top(Vector3 v)=>v+Vector3.up*lip+Vector3.Scale(at-v,new Vector3(lip/w,0,lip/d));
                Face(Top(ring[0]),Top(ring[1]),Top(ring[2]),Top(ring[3]));
                for(int i=0;i<4;i++){
                    var a=ring[i];var b=ring[(i+1)%4];
                    Face(a,b,Top(b),Top(a));
                    Face(a-Vector3.up*height,b-Vector3.up*height,b,a);
                }
            }
            void Finish(string label,bool solid){
                var mesh=new Mesh{name=label};
                mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();mesh.RecalculateTangents();
                if(save){
                    if(first)AssetDatabase.CreateAsset(mesh,Stonework);
                    else AssetDatabase.AddObjectToAsset(mesh,Stonework);
                    first=false;
                }
                var t=Group(parent,label);
                t.position=origin;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=t.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=stone;
                if(solid)t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
                else renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var lod=t.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(solid?.022f:.065f,new Renderer[]{renderer})});
                lod.RecalculateBounds();
                vertices.Clear();uv.Clear();indices.Clear();
            }
            void Pave(string label,float x,float z,float yaw,int rows,int count,float loss){
                origin=Ground(x,z);
                var q=Quaternion.Euler(0,yaw,0);
                for(int j=0;j<rows;j++)
                for(int i=0;i<count;i++){
                    float u=(i-(count-1)*.5f)*1.07f+(j%2)*.42f;
                    float v=(j-(rows-1)*.5f)*.79f;
                    float edge=Max(Abs(u)/(.54f*count),Abs(v)/(.4f*rows));
                    if(Rand(0,1)<loss+.5f*Pow(edge,4))continue;
                    var p=origin+q*new Vector3(u,0,v);
                    p.y=Rand(-.038f,.022f);
                    Block(p,q*Quaternion.Euler(0,Rand(-4,4),0),1.04f,.77f,.34f,true);
                }
                Finish(label,false);
            }
            void Hold(string label,float x,float z,float u,float v,float height){
                origin=Ground(x,z);
                var axis=new Vector3(u-x,0,v-z);
                var q=Quaternion.FromToRotation(Vector3.right,axis.normalized);
                int n=RoundToInt(axis.magnitude/1.38f);
                float step=axis.magnitude/n;
                for(int i=0;i<n;i++){
                    var p=origin+axis*((i+.5f)/n);
                    int courses=RoundToInt((Ground(p.x,p.z).y-origin.y+height)/.61f);
                    float top=origin.y+courses*.61f;
                    for(int j=0;j<10;j++){
                        var b=p+axis.normalized*((j%2)*.33f);
                        b.y=top-.61f*j+Rand(-.026f,.026f);
                        if(j>3 && b.y<Ground(b.x,b.z).y-3.5f)break;
                        Block(b,q,step-.015f,j==0?1.24f:1.08f,.64f,false);
                    }
                }
                Finish(label,true);
            }
            Pave("Picket arch",495,2465,120,13,7,.09f);
            Pave("Old toll road",485,2471,120,11,5,.42f);
            Pave("Drovers bend",374,2500,287,14,6,.47f);
            Pave("Counting steps",387,2520,90,7,5,.18f);
            Pave("South bridgehead",372,2546,0,14,8,.16f);
            Pave("North bridgehead",372,2603,0,12,9,.05f);
            Pave("High toll",372,2614,0,15,7,.22f);
            Pave("Lodge forecourt",308,2660,135,9,6,.14f);
            Pave("Winter stores",403,2653,10,9,6,.31f);
            Pave("Customs court",410,2455,28,8,6,.3f);
            Pave("Watch kitchen",328,2500,78,8,4,.4f);
            Pave("Haulage bay",451,2582,75,7,5,.28f);
            Hold("Picket south return",493,2452,501,2454,.95f);
            Hold("Picket north return",504,2472,511,2470,1.28f);
            Hold("Fork retaining course",384,2492,397,2493,1.1f);
            Hold("Counting house terrace",387,2514,387,2509,.85f);
            Hold("Watch terrace",336,2520,330,2516,.89f);
            Hold("South wing",366,2552,364,2542,1.23f);
            Hold("South broken wing",378,2552,379,2547,.73f);
            Hold("North wing",366,2596,365,2601,1.3f);
            Hold("North toll curb",378,2596,379,2600,1.1f);
            Hold("Winter stores terrace",408,2652,417,2656,.86f);
            Hold("Lodge terrace",314,2650,322,2651,1.27f);
            Hold("Garrison footing",469,2515,466,2527,1.18f);
            if(save)AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<Mesh>(Stonework));
        }

        static void Shoulder(Transform parent)
        {
            var stock=GameObject.Find("11 Cinderhook Hollow").transform.Find("08 Roadworks and banks")
                .Cast<Transform>().ToArray();
            var shelves=stock.Where(t=>t.name=="Buried ledge").ToArray();
            void Shelf(int n,float x,float z,float yaw,float w,float h,float depth){
                var t=Object.Instantiate(shelves[n],parent);
                t.name="Buried ledge";
                t.SetPositionAndRotation(Ground(x,z)-Vector3.up*h*.42f,Quaternion.Euler(0,yaw,0));
                t.localScale=new Vector3(w,h,depth);
            }
            Shelf(0,490,2448,118,7,5.2f,4); Shelf(2,494,2449,138,3.4f,2.1f,2.9f);
            Shelf(4,509,2478,121,6,3.6f,3.2f); Shelf(1,514,2476,153,3.4f,2.2f,2.8f);
            Shelf(3,465,2525,102,4.8f,3.1f,2.8f);
            Shelf(4,398,2492,10,3.5f,3.6f,2.9f); Shelf(1,384,2490,23,3,2.4f,2.7f);
            Shelf(2,354,2509,8,4,3.5f,3); Shelf(0,362,2457,98,6,4.7f,3.3f);
            Shelf(1,384,2544,144,4.6f,3.1f,3); Shelf(3,360,2546,55,4,2.5f,2.7f);
            Shelf(4,361,2564,15,6,4.5f,3); Shelf(2,355,2566,35,3.1f,2.8f,2);
            Shelf(1,381,2584,17,6,4.5f,3.4f); Shelf(2,389,2583,65,3.4f,2.5f,2);
            Shelf(3,382,2607,140,3.4f,2.4f,2.7f); Shelf(4,398,2599,72,6.3f,4,4.1f);
            Shelf(4,320,2650,10,3,3.5f,2.4f); Shelf(3,313,2651,21,2.4f,2.4f,2);
            Shelf(3,419,2658,138,4.4f,3.1f,3.1f); Shelf(1,395,2660,40,3,1.9f,2);
            Shelf(1,334,2518,169,4.7f,3.5f,2.6f);
            // Room for full crowns on the ridges. Keep the centre of the
            // fork, the upper crossing and both stair approaches clear.
            void Tree(float x,float z,int yaw)=>Atlas.PlantScenic(36,parent,Ground(x,z),yaw);
            Tree(425,2431,32); Tree(362,2460,201); Tree(393,2544,312);
            Tree(296,2584,162); Tree(405,2601,52); Tree(476,2567,254);
            Tree(302,2696,193); Tree(465,2686,12); Tree(490,2444,17);
            Tree(255,2603,77); Tree(366,2697,151); Tree(513,2481,74);
            foreach(var p in new[]{new Vector3(322,0,2494),new Vector3(436.9f,0,2468),new Vector3(459.5f,0,2650)}){
                var t=Object.Instantiate(stock.First(a=>a.name=="Split fuel 495"),parent);
                t.name="Seasoned firewood";
                t.position+=Ground(p.x,p.z)-BoundsOf(t).center+Vector3.up*.78f;
            }
        }

        [MenuItem("Tools/Classic Study/Sailwatch/Grade installed Breach")]
        static void GradeInstalledBreach()=>GradeFort(true);

        static void GradeFort(bool save)
        {
            var scene=Start();
            Existing();
            var root=town.parent.Find(Fort);
            if(!root||root.Find(Works)||File.Exists(Stonework))
                throw new InvalidOperationException("Requires the first installed Breach, before the earthworks.");
            var plots=new List<BreachPlot>();
            var roads=new List<FreightLane>();
            ReadBreach(plots,roads);
            var source=terrain.terrainData;
            var d=save?source:Object.Instantiate(source);
            var mat=save?terrain.materialTemplate:new Material(terrain.materialTemplate);
            var groups=root.Cast<Transform>().Where(t=>t.name!="Garrison");
            var parts=groups.SelectMany(g=>g.Cast<Transform>()).ToArray();
            var adjacent=All<Transform>().Where(t=>!t.IsChildOf(root)&&t.position.x>230&&t.position.x<540&&
                t.position.z>2380&&t.position.z<2730&&(t.Find("Trunk")||t.name=="Weathered shelf")).ToArray();
            var pieces=parts.Concat(adjacent).ToArray();
            float Height(Transform t){
                var trunk=t.Find("Trunk");
                var p=trunk?trunk.position:t.position;
                return Ground(p.x,p.z).y;
            }
            var old=pieces.ToDictionary(t=>t,t=>Height(t));
            var homes=All<MMOEnemyController>().Select(e=>e.transform).Where(t=>t.position.x>230&&
                t.position.x<540&&t.position.z>2380&&t.position.z<2730).ToDictionary(t=>t,t=>Height(t));
            var work=Group(root,Works);
            try{
                terrain.terrainData=d;
                terrain.GetComponent<TerrainCollider>().terrainData=d;
                BenchBreach(d,plots);
                FreightAscent(d);
                BreachMargins(d,plots,roads);
                mat.SetTexture("_StudyMap",d.alphamapTextures[0]);
                terrain.materialTemplate=mat;
                terrain.Flush();
                foreach(var t in pieces){
                    if(t.name is "Wheel stones" or "Postern sill" or "Bank tree" || (t.IsChildOf(root)&&t.Find("Trunk"))){
                        Object.DestroyImmediate(t.gameObject);
                        continue;
                    }
                    if(t.Find("Trunk")){
                        var trunk=t.Find("Trunk");
                        t.position+=Ground(trunk.position.x,trunk.position.z)-trunk.position;
                    }
                    else if(t.name.StartsWith("Meshy")){
                        var p=t.position;
                        var plan=plots.Where(a=>t.name.StartsWith("Meshy_AI_"+a.key))
                            .OrderBy(a=>new Vector2(p.x-a.x,p.z-a.z).sqrMagnitude).First();
                        float x=plan.x,z=plan.z;
                        if(x==349&&z==2600){x=354;z=2601;}
                        if(x==313&&z==2636){x=319;z=2634;}
                        if(x==498&&z==2450){x=502;z=2451;}
                        if(x==441&&z==2579){x=458;z=2587;}
                        if(x==444&&z==2579){x=445;z=2583;}
                        var at=Ground(x,z);
                        t.rotation=Quaternion.Euler(0,plan.yaw,0)*Quaternion.Euler(-90,0,0);
                        var b=BoundsOf(t);
                        t.position+=at-b.center+Vector3.up*(b.extents.y-.08f);
                        if(b.extents.y<2.2f){
                            var normal=d.GetInterpolatedNormal(x/3072,z/3072);
                            t.RotateAround(at,Vector3.Cross(Vector3.up,normal),Vector3.Angle(Vector3.up,normal));
                        }
                    }
                    else{
                        float delta=t.name=="Spillway"?3.6f:Height(t)-old[t];
                        if(Abs(delta)<.001f)continue;
                        t.position+=Vector3.up*delta;
                    }
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                foreach(var pair in homes){
                    var t=pair.Key;
                    if(Abs(Height(t)-pair.Value)<.001f)continue;
                    t.position=Ground(t.position.x,t.position.z);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                Shoulder(work);
                QuarryWork(work,save);
                Physics.SyncTransforms();
                if(!save){
                    CaptureBreach("trial");
                    return;
                }
                EditorUtility.SetDirty(d.alphamapTextures[0]);
                EditorUtility.SetDirty(d);
                AssetDatabase.SaveAssetIfDirty(d);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Earthworks scene save failed");
            }
            finally{
                if(!save){
                    foreach(var f in work.GetComponentsInChildren<MeshFilter>())
                        if(!AssetDatabase.Contains(f.sharedMesh))Object.DestroyImmediate(f.sharedMesh);
                    EditorSceneManager.OpenScene(ScenePath);
                    Object.DestroyImmediate(mat);
                    Object.DestroyImmediate(d);
                }
            }
        }


        [MenuItem("Tools/Classic Study/Sailwatch/Photograph Breach")]
        static void PhotographBreach()
        {
            Start();
            Existing();
            CaptureBreach(town.parent.Find(Fort).Find(Works)?"new":"old");
            Shot("HollowGate",519,950,6,257,36);
            Shot("HollowCounting",438,975,8,330,42);
            Shot("HollowRidge",391,910,24,310,155);
        }

        static void CaptureBreach(string tag)
        {
            BreachViews(tag);
            Shot(tag+"lodge",302,2666,3,316,35);
            Shot(tag+"fork",374,2519,5,349,31);
            Shot(tag+"cook",321,2495,7,259,30);
            Shot(tag+"exit",351,2638,7,298,34);
            Shot(tag+"store",405,2662,5,28,30);
            Shot(tag+"lower",402,2520,6,59,38);
            Shot(tag+"wall",498,2464,9,318,57);
            Shot(tag+"yard",462,2504,10,23,58);
        }

        [MenuItem("Tools/Classic Study/Preview earthworks")]
        static void ReviewFort()=>GradeFort(false);
    }
}
