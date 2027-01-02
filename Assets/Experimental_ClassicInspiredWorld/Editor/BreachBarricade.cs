using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using RPGClone.Enemies;
using RPGClone.Quests;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        const string ReceivingYard="Broken Barricade - Cinderhook receiving yard";
        const string StudyPath="Assets/Experimental_ClassicInspiredWorld/";

        static void BarricadeViews(string tag)
        {
            Shot(tag+"Barricade",605,2433,13,259,68);
            Shot(tag+"Bread",575,2440,6,298,48);
            Shot(tag+"Outbound",586,2434,7,111,55);
            Shot(tag+"Picket",596,2433,90,0,190,68);
            Shot(tag+"Arrival",627,2438,3,251,48);
            Shot(tag+"Scales",601,2453,6,4,32);
            Shot(tag+"Turn",602,2422,7,11,44);
            Shot(tag+"Smoke",562,2413,7,198,34);
            Shot(tag+"Yards",590,2433,34,310,118);
        }

        // Only the ten homes on the approach from Broken Barricade to Final Picket.
        static bool OuterPicket(Vector3 p)=>p.x>519&&p.x<650&&p.z>2392&&p.z<2468;

        static void GradeBarricade(TerrainData d)
        {
            if(d.heightmapResolution!=2049 || d.alphamapWidth!=2048 || d.alphamapLayers!=4 ||
                d.size!=new Vector3(3072,400,3072))throw new InvalidDataException("Expected the Highlands terrain");
            const int left=347,bottom=1592,w=94,h=60;
            var heights=d.GetHeights(left,bottom,w,h);
            // Feather two working shelves into the banks. Leave the cart,
            // the striped counter, the lookout and all quest sites at grade.
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++){
                float x=(left+i)*1.5f,z=(bottom+j)*1.5f,y=400*heights[j,i];
                float grit=PerlinNoise(x*.16f,z*.16f)-.5f;
                float Bank(float a,float b,float u,float v)
                    =>Ease(1,.13f,new Vector2((x-a)/u,(z-b)/v).magnitude+.12f*grit);
                y+=3.4f*Bank(631,2422,9,12)+2.8f*Bank(623,2453,8,11)
                    +3.3f*Bank(578,2410,9,14)+3.9f*Bank(598,2469,19,8)
                    +2.7f*Bank(553,2401,9,11)+1.6f*Bank(582,2448,9,8)
                    +1.7f*Bank(610,2403,9,8);
                float Pad(float a,float b,float yaw,float u,float v,float fade){
                    float c=Cos(yaw*Deg2Rad),s=Sin(yaw*Deg2Rad);
                    return Ease(fade,0,Max(Abs((x-a)*c-(z-b)*s)-u,Abs((x-a)*s+(z-b)*c)-v));
                }
                y=Lerp(y,112.1f,Pad(627,2437.6f,252,11.6f,2.5f,6));
                y=Lerp(y,113.6f,Pad(561,2410,12,9.3f,7.6f,7));
                // The middle of the bank is a cart ramp, with a steeper
                // return beside the guard at the east end of the porch.
                y=Lerp(y,113.6f,Pad(562.7f,2418,12,5.3f,1.5f,5));
                float rise=Ease(2429,2418,z);
                float center=564.8f-2.1f*rise;
                y=Lerp(y,110.83f+2.77f*rise,Ease(6,2,Abs(x-center))*Ease(2416,2419,z)*Ease(2431,2428,z));
                y=Lerp(y,112.85f,Pad(600,2461.5f,187,10,5,6));
                y=Lerp(y,112.85f,Pad(600,2466.5f,187,5.5f,2.8f,4));
                y=Lerp(y,110.834f,Pad(611,2445,16,5,2.2f,3));
                float weight=1;
                foreach(var p in PicketHomes)
                    weight=Min(weight,Ease(2.2f,5.8f,new Vector2(x-p.x,z-p.y).magnitude));
                weight=Min(weight,Ease(5,9,new Vector2(x-548,z-2416).magnitude));
                weight=Min(weight,Ease(5,9,new Vector2(x-605,z-2413).magnitude));
                weight=Min(weight,Ease(1.2f,4,new Vector2(x-597,z-2451).magnitude));
                heights[j,i]=Lerp(heights[j,i],y/400,weight);
            }
            d.SetHeights(left,bottom,heights);
        }

        static readonly Vector2[] PicketHomes={
            new(647,2441),new(621,2419),new(617,2455),new(599,2399),new(586,2445),
            new(568,2423),new(545.6f,2415.3f),new(539,2451),new(574,2461),new(523,2453)
        };

        // Half-width, followed by the bends in the lane. The existing
        // through road stays continuous between the benches.
        static readonly float[][] PicketPaths={
            new float[]{4.7f,656,2449,638,2442,627,2437.6f,618,2435,605,2432,589,2430,573,2431,557,2434,541,2440,525,2447},
            new float[]{3.5f,590,2430,594,2410,597,2393},
            new float[]{2.3f,614,2434,613,2440,607,2446,606,2452,602,2462},
            new float[]{2,611,2442,601,2438,588,2436,574,2445,563,2453,549,2449,539,2446},
            new float[]{1.9f,574,2445,583,2443,594,2452,598,2462},
            new float[]{2.3f,575,2431,565,2427,563,2419,561,2410},
            new float[]{1.7f,563,2419,555,2423,545,2432,541,2440},
            new float[]{1.8f,605,2432,600,2425,601,2416,594,2410},
            new float[]{1.6f,605,2416,615,2418,623,2425,624,2437},
            new float[]{1.5f,592,2421,582,2424,568,2426}
        };

        static void TreadBarricade(TerrainData d,Transform yard)
        {
            const int left=347,bottom=1592,w=94,h=60;
            var layers=d.GetAlphamaps(left,bottom,w,h);
            var tracks=new List<FreightLane>();
            foreach(var line in PicketPaths)
            for(int i=1;i+3<line.Length;i+=2){
                Vector2 a=new(line[i],line[i+1]),b=new(line[i+2],line[i+3]);
                tracks.Add(new FreightLane{a=a,delta=b-a,width=line[0]});
            }
            float Distance(Vector2 p,bool main=false){
                float dist=100;
                foreach(var l in tracks)if(!main||l.width>3)dist=Min(dist,l.Distance(p));
                return dist;
            }
            var feet=yard.GetComponentsInChildren<Collider>().Select(c=>c.bounds).ToArray();
            float Edge(Vector2 p){
                float best=100;
                foreach(var b in feet)
                    best=Min(best,Max(Abs(b.center.x-p.x)-b.extents.x,Abs(b.center.z-p.y)-b.extents.z));
                return best;
            }
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++){
                float x=(left+i+.5f)*1.5f,z=(bottom+j+.5f)*1.5f;
                Vector2 pt=new(x,z);
                float noise=PerlinNoise(.13f*x,.13f*z)-.5f;
                float grain=PerlinNoise(.35f*x,.35f*z)-.5f;
                float warp=grain*1.55f+noise*2.4f;
                float edge=Edge(pt),dist=Distance(pt);
                float influence=Ease(0,9,Min(Min(x-523,657-x),Min(z-2390,2476-z)))*
                    Ease(10,3,Min(dist,edge)+warp);
                if(influence<=0)continue;
                float stone=Max(Ease(12,38,d.GetSteepness(x/3072,z/3072)+warp*3),.33f*Ease(2,-1,edge+warp));
                float traffic=Max(.94f*Ease(2,-2,Distance(pt,true)+warp),.7f*Ease(2,-1.6f,dist+warp));
                float path=Clamp01(traffic*(1+.15f*noise+.17f*grain))*(1-stone);
                float turf=Clamp01(.72f+noise+grain*.46f)*(1-stone-path)*Ease(-.5f,3.5f,edge+warp)*Ease(-1,3,dist+warp);
                layers[j,i,0]=Lerp(layers[j,i,0],turf,influence);
                layers[j,i,1]=Lerp(layers[j,i,1],1-turf-stone-path,influence);
                layers[j,i,2]=Lerp(layers[j,i,2],stone,influence);
                layers[j,i,3]=Lerp(layers[j,i,3],path,influence);
            }
            d.SetAlphamaps(left,bottom,layers);
            d.SetBaseMapDirty();
            d.alphamapTextures[0].Apply(true);
            float cell=3072f/d.detailWidth;
            int x0=FloorToInt(524/cell),z0=FloorToInt(2392/cell);
            int nx=CeilToInt(134/cell),nz=CeilToInt(85/cell);
            for(int k=0;k<d.detailPrototypes.Length;k++){
                var cells=d.GetDetailLayer(x0,z0,nx,nz,k);
                for(int j=0;j<nz;j++)
                for(int i=0;i<nx;i++){
                    float x=(x0+i+.5f)*cell,z=(z0+j+.5f)*cell;
                    Vector2 p=new(x,z);
                    if(Distance(p)<1.3f||Edge(p)<2||d.GetSteepness(x/3072,z/3072)>30||
                        Abs(x-561)<11&&Abs(z-2410)<10||Abs(x-600)<12&&Abs(z-2461.5f)<6)cells[j,i]=0;
                }
                d.SetDetailLayer(x0,z0,k,cells);
            }
        }

        static void BuildReceivingYard(Transform yard)
        {
            var stock=town.parent.Find(Fort).GetComponentsInChildren<Transform>();
            Transform Model(string key,float x,float z,float yaw){
                var prefab=Read<GameObject>(StudyPath+"Cinderhook/"+key+".fbx");
                var src=prefab.GetComponentInChildren<MeshFilter>();
                var t=Group(yard,key);
                t.SetPositionAndRotation(Ground(x,z),Quaternion.Euler(0,yaw,0));
                var mesh=src.sharedMesh;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var mr=t.gameObject.AddComponent<MeshRenderer>();
                Material Surface(Material source){
                    string id=source.name;
                    string folder=id switch {
                        "Wood"=>"Assets/House/", "Linen"=>StudyPath+"Oathfire/", _=>StudyPath+"Cinderhook/"
                    };
                    return Read<Material>(folder+id+".mat");
                }
                mr.sharedMaterials=src.GetComponent<MeshRenderer>().sharedMaterials.Select(Surface).ToArray();
                var lod=t.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.025f,new Renderer[]{mr})});
                lod.RecalculateBounds();
                void Box(Vector3 p,Vector3 size){
                    var c=t.gameObject.AddComponent<BoxCollider>();c.center=p;c.size=size;
                }
                switch(key){
                    case "TollFrame":
                        foreach(int s in new[]{-1,1}){
                            Box(new Vector3(s*9.15f,2.45f,0),new Vector3(5,7.7f,2.1f));
                            Box(new Vector3(s*7.65f,4.4f,0),new Vector3(1.24f,12,3.05f));
                        }
                        Box(new Vector3(0,8.9f,0),new Vector3(17,2.5f,2.6f));
                        break;
                    case "TollColour":Box(new Vector3(0,3,0),new Vector3(1.1f,8.5f,1.1f));break;
                    case "BrokenRail":Box(new Vector3(0,.38f,0),new Vector3(9.4f,2.8f,.64f));break;
                    case "RationScales":
                        foreach(int s in new[]{-1,1}){
                            Box(new Vector3(s*3.3f,2,0),new Vector3(.9f,7,1));
                            Box(new Vector3(s*2,2.52f,0),new Vector3(1.8f,2,1.8f));
                        }
                        Box(new Vector3(0,4.6f,0),new Vector3(7.7f,1.5f,.7f));
                        break;
                    case "RationSacks":Box(new Vector3(0,.79f,0),new Vector3(3.85f,1.75f,2.38f));break;
                }
                return t;
            }

            void Building(string name,float x,float z,float yaw){
                var src=stock.First(t=>t.name==name&&t.GetComponent<LODGroup>());
                var t=Object.Instantiate(src,yard);
                t.name=name;
                t.SetPositionAndRotation(Ground(x,z),Quaternion.Euler(0,yaw,0));
            }
            void Cargo(string id,float x,float z,float angle){
                var t=Object.Instantiate(stock.First(s=>s.name.StartsWith("Meshy_AI_"+id)),yard);
                t.name=id;
                t.rotation=Quaternion.Euler(0,angle,0)*Quaternion.Euler(-90,0,0);
                var b=BoundsOf(t);
                var at=Ground(x,z);
                t.position+=at-b.center+Vector3.up*(b.extents.y-.08f);
                var n=terrain.terrainData.GetInterpolatedNormal(x/3072,z/3072);
                t.RotateAround(at,Vector3.Cross(Vector3.up,n),Vector3.Angle(Vector3.up,n));
            }
            var shelves=stock.Where(a=>a.name=="Buried ledge").ToArray();
            void Bank(int i,float x,float z,float yaw,float w,float h,float depth){
                var t=Object.Instantiate(shelves[i],yard);
                t.name="Buried ledge";
                t.SetPositionAndRotation(Ground(x,z)-Vector3.up*h*.5f,Quaternion.Euler(0,yaw,0));
                t.localScale=new Vector3(w,h,depth);
            }

            // The missing fence runs give flanking routes on both sides.
            Model("TollFrame",627,2437.6f,252);
            Model("BrokenRail",631.9f,2422,83);
            Model("BrokenRail",622,2453.7f,257);
            Bank(0,630,2422,88,4.7f,3.9f,3.1f);
            Bank(1,624,2456,103,4.6f,3.2f,3.6f);
            Model("TollColour",646,2435,254);
            Cargo("Barbed_Timber",641,2434,11);
            Cargo("Barrel_of_Spears",630,2447,209);

            // Scales on the shoulder of the wheel lane, stores above the
            // barrel line, the original ration bench under its striped cloth.
            Model("RationScales",611,2445,16);
            Building("DryingShed",600,2461.5f,187);
            Model("RationSacks",605,2460.9f,97);
            Model("RationSacks",595,2462.1f,97);
            Model("TollColour",589,2453,136);
            Model("BrokenRail",584,2451,50);
            Bank(1,583,2448,40,4.1f,3.2f,3.1f);
            Bank(2,610,2468,125,4.5f,2.4f,3.5f);
            Model("RationSacks",568.8f,2456.4f,131);
            Court(yard,"HitchRail",Ground(578,2448),28);
            Model("TollColour",535,2450,102);
            Model("BrokenRail",533,2456,66);

            // The south branch has a broken picket and a smoke yard,
            // with a clear approach to the porter's jar and the old lookout.
            Model("TollColour",602,2402,13);
            Model("BrokenRail",608,2403,166);
            Model("BrokenRail",587,2408,101);
            Cargo("Ropebound_Armory",610,2415,101);
            Cargo("Barrel_of_Spears",610,2412,33);
            Building("Smokery",561,2410,12);
            Cargo("Rustic_Charcuterie",567,2416,15);
            Cargo("Rustic_Charcuterie",558,2418,21);
            Cargo("Campfire_Cauldron",573,2416,118);
            Bank(1,578,2411,99,5.2f,3.4f,3.1f);
            Bank(2,554,2403,23,5,3.4f,2.8f);
            Model("TollColour",553,2420,164);
            Model("BrokenRail",551,2414,74);
            Court(yard,"HitchRail",Ground(580,2422),174);
        }

        static void CheckReceivingYard(Transform yard,string tag)
        {
            using var log=new StreamWriter(Work+tag+"-yard.txt");
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            int failures=0;
            void Test(bool ok,string line){
                log.WriteLine((ok?"OK ":"FAIL ")+line);
                if(!ok)failures++;
            }
            Test(scene.rootCount>0&&!All<Transform>().Any(t=>PrefabUtility.IsPrefabAssetMissing(t.gameObject)),
                $"{scene.rootCount} roots and prefab integrity");
            var path=new NavMeshPath();
            float Walk(Vector3 a,Vector3 b,float radius=1.25f){
                if(!NavMesh.SamplePosition(a,out var h,radius,NavMesh.AllAreas)||
                    !NavMesh.SamplePosition(b,out var k,radius,NavMesh.AllAreas)||
                    !NavMesh.CalculatePath(h.position,k.position,NavMesh.AllAreas,path)||
                    path.status!=NavMeshPathStatus.PathComplete)return -1;
                var pts=path.corners;
                float sum=0;
                for(int i=1;i<pts.Length;i++)sum+=Vector3.Distance(pts[i-1],pts[i]);
                return sum;
            }
            var oven=Ground(711,2494);
            var guards=All<MMOEnemyController>().Where(t=>OuterPicket(t.transform.position)&&t.name.StartsWith("Cinderhook")).ToArray();
            Test(guards.Length==10,$"{guards.Length} outer guards");
            foreach(var g in guards){
                Vector3 p=g.transform.position;
                float dist=Walk(oven,p);
                var near=Physics.OverlapCapsule(p+Vector3.up*.8f,p+Vector3.up*1.65f,.65f,~0,QueryTriggerInteraction.Ignore)
                    .Where(c=>c.transform.IsChildOf(yard)).ToArray();
                int directions=0;
                for(int i=0;i<8;i++){
                    var q=p+Quaternion.Euler(0,i*45,0)*Vector3.forward*3;
                    if(Walk(p,q,1) is >=0 and <6)directions++;
                }
                float dy=Abs(Ground(p.x,p.z).y-p.y);
                Test(dist>=0&&near.Length==0&&directions>=4&&dy<.1f,$"{g.name} {p:F2}, oven {dist:F1} m, roam {directions}/8, lift {dy:F2} {g.SpawnId}");
            }
            foreach(var o in All<MMOQuestWorldInteractable>().Where(t=>OuterPicket(t.transform.position))){
                var p=o.transform.position;
                var center=o.GetComponent<BoxCollider>().bounds.center;
                int approaches=0;
                for(int i=0;i<32;i++){
                    var at=p+Quaternion.Euler(0,i*45,0)*Vector3.forward*(1.4f+i/8);
                    if(!NavMesh.SamplePosition(at,out var h,1,NavMesh.AllAreas)||Vector3.Distance(p,h.position)>4.1f)continue;
                    var eye=h.position+Vector3.up*1.6f;
                    if(Physics.Raycast(eye,center-eye,out var hit,6,~0,QueryTriggerInteraction.Collide)
                        &&hit.collider.GetComponentInParent<MMOQuestWorldInteractable>()==o&&Walk(oven,h.position)>0)approaches++;
                }
                Test(approaches>0,$"{o.name} {p:F2} reachable interaction rays {approaches}");
            }
            foreach(var line in PicketPaths.Take(2))
            for(int i=1;i+3<line.Length;i+=2){
                var a=Ground(line[i],line[i+1]);var b=Ground(line[i+2],line[i+3]);
                float d=Walk(a,b);
                Test(d>0&&d<Vector3.Distance(a,b)*1.3f,$"Road {a} to {b} {d:F1} m");
            }
            foreach(Transform t in yard){
                log.WriteLine($"{t.name} {t.position:F1} {BoundsOf(t).size:F1}");
                if(t.name=="Smokery"||t.name=="DryingShed"){
                    float u=t.name=="Smokery"?6.5f:5.5f;
                    var p=t.position+(t.name=="DryingShed"?t.right*2.3f:Vector3.zero);
                    var rear=p-t.forward*u;
                    var front=p+t.forward*u;
                    float dist=Walk(Ground(rear.x,rear.z),Ground(front.x,front.z));
                    log.WriteLine($"Rear {Ground(rear.x,rear.z)} front {Ground(front.x,front.z)}");
                    Test(dist>0&&dist<2.6f*u,$"Through {t.name} {dist:F1} m");
                    var foot=t.name=="Smokery"?Ground(565,2431):Ground(592,2449);
                    float climb=Walk(foot,p);
                    Test(climb>0&&climb<Vector3.Distance(foot,p)*1.5f,$"Up to {t.name} {climb:F1} m");
                }
            }
            foreach(var t in All<Transform>().Where(t=>t.name=="Trunk"&&t.position.x>=520&&t.position.x<=660&&t.position.z>=2388&&t.position.z<=2478))
                Test(Atlas.FullSizeScenic(t.parent),$"Tree {t.position:F1} {t.parent.name} {t.parent.lossyScale}");
            log.WriteLine($"{failures} failures");
        }

        [MenuItem("Tools/Classic Study/Cinderhook/Check Broken Barricade")]
        static void CheckBarricade()
        {
            Start(); Existing();
            var yard=field.Find(ReceivingYard);
            CheckReceivingYard(yard,"outer");
            BarricadeViews("outer");
        }

        [MenuItem("Tools/Classic Study/Cinderhook/Install Broken Barricade yard")]
        static void SaveBarricade()=>Barricade(true);
        [MenuItem("Tools/Classic Study/Cinderhook/Preview Broken Barricade yard")]
        static void ViewBarricade()=>Barricade(false);

        static void Barricade(bool save)
        {
            var scene=Start(); Existing();
            if(field.Find(ReceivingYard)||!town.parent.Find(Fort)?.Find(Works))
                throw new InvalidOperationException("Requires the regraded Breach without its receiving yard.");
            if(!save)BarricadeViews("bare");
            var source=terrain.terrainData;
            var d=save?source:Object.Instantiate(source);
            var mat=save?terrain.materialTemplate:new Material(terrain.materialTemplate);
            try{
                terrain.terrainData=d;
                terrain.GetComponent<TerrainCollider>().terrainData=d;
                GradeBarricade(d);
                var yard=Group(field,ReceivingYard);
                BuildReceivingYard(yard);
                Physics.SyncTransforms();
                TreadBarricade(d,yard);
                mat.SetTexture("_StudyMap",d.alphamapTextures[0]);
                terrain.materialTemplate=mat;
                terrain.Flush();
                if(!save){
                    // Build an unsaved local surface for the edited grades.
                    var surface=All<Unity.AI.Navigation.NavMeshSurface>().Single();
                    var area=new Bounds(new Vector3(620,112,2444),new Vector3(280,160,190));
                    var sources=new List<NavMeshBuildSource>();
                    UnityEngine.AI.NavMeshBuilder.CollectSources(area,surface.layerMask,surface.useGeometry,
                        surface.defaultArea,new List<NavMeshBuildMarkup>(),sources);
                    sources.RemoveAll(s=>s.component&&s.component.GetComponent<NavMeshAgent>());
                    var data=UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(surface.GetBuildSettings(),
                        sources,area,Vector3.zero,Quaternion.identity);
                    if(!data)throw new InvalidOperationException("Could not preview the receiving yard");
                    surface.RemoveData();
                    var instance=NavMesh.AddNavMeshData(data);
                    try{CheckReceivingYard(yard,"trialOuter");}
                    finally{instance.Remove();Object.DestroyImmediate(data);surface.AddData();}
                    BarricadeViews("trialOuter");
                    return;
                }
                EditorUtility.SetDirty(d.alphamapTextures[0]);
                EditorUtility.SetDirty(d);
                AssetDatabase.SaveAssetIfDirty(d);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Broken Barricade save failed");
            }
            finally{
                if(!save){
                    EditorSceneManager.OpenScene(ScenePath);
                    Object.DestroyImmediate(mat);
                    Object.DestroyImmediate(d);
                }
            }
        }
    }
}
