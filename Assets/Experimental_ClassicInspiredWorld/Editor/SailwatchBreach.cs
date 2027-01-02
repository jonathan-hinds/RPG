using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using RPGClone.Enemies;
using RPGClone.Quests;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        const string Fort = "The Breach - Cinderhook encampment";
        const string Plan = "Docs/Cinderhook/Breach.txt";

        // Distances are measured in the local floor plane. The front of a watch
        // includes the entire stair flight and its landing, not just the walls.
        class BreachPlot
        {
            public string key, yard;
            public float x,z,yaw,rx,rz,offset;
            public float sin,cos;
            public float Edge(float px,float pz)
            {
                float dx=px-x,dz=pz-z;
                return Max(Abs(dx*cos-dz*sin)-rx,Abs(dx*sin+dz*cos-offset)-rz);
            }
        }

        class FreightLane
        {
            public Vector2 a,delta;
            public float width;
            public float Distance(Vector2 p)
            {
                Vector2 v=p-a;
                return (v-delta*Clamp01(Vector2.Dot(v,delta)/delta.sqrMagnitude)).magnitude-width;
            }
        }

        static void ReadBreach(List<BreachPlot> plots,List<FreightLane> roads)
        {
            string yard=null;
            foreach(string raw in File.ReadLines(Plan))
            {
                var line=raw.Trim();
                if(line.Length==0||line.StartsWith("#"))continue;
                if(line.StartsWith("[")){yard=line.Trim('[',']');continue;}
                var row=line.Split(' ',StringSplitOptions.RemoveEmptyEntries);
                int first=Array.FindIndex(row,s=>char.IsDigit(s[0]));
                string key=string.Join(" ",row,0,first);
                var n=row.Skip(first).Select(s=>float.Parse(s,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                if(key=="road"){
                    for(int i=1;i+3<n.Length;i+=2){
                        Vector2 a=new(n[i],n[i+1]),b=new(n[i+2],n[i+3]);
                        roads.Add(new FreightLane{a=a,delta=b-a,width=n[0]});
                    }
                    continue;
                }
                for(int i=0;i<n.Length;i+=3){
                    var p=new BreachPlot{key=key,yard=yard,x=n[i],z=n[i+1],yaw=n[i+2]};
                    p.sin=Sin(p.yaw*Deg2Rad);p.cos=Cos(p.yaw*Deg2Rad);
                    (p.rx,p.rz,p.offset)=p.key switch {
                        "SignalWatch"=>(8,19,11), "NorthWatch"=>(8,10,0),
                        "HouseTest" or "HouseTwoStory"=>(11,11,0),
                        "Bunkhouse"=>(11,9,2), "Smokery"=>(8,8,2),
                        "DryingShed"=>(9,5,0), "CustomsRuin"=>(12,10,0),
                        "Tollgate"=>(13,6,0),"Spiked_Timber_Canopy"=>(6,6,0),
                        _=>(0,0,0)
                    };
                    plots.Add(p);
                }
            }
        }

        // A dry ravine runs under the high crossing. Feather its ends into the
        // two pack roads. The centre of the arch carries no terrain or foliage.
        static float BreachGrade(float x,float z,float original)
        {
            float grain=PerlinNoise(x*.068f,z*.068f)-.5f;
            float west=Ease(211,258,x+grain*9), east=Ease(527,480,x-grain*8);
            float south=Ease(2378,2424,z+grain*8),north=Ease(2740,2690,z+grain*13);
            float influence=west*east*south*north;
            if(influence==0)return original;
            float high=Ease(2599,2659,z);
            float top=110.04f+high*(10+8*Ease(367,301,x)+7*Ease(421,472,x));
            float sw=Ease(381,321,x)*Ease(2550,2500,z);
            top+=sw*(5+5*Ease(2485,2422,z));
            // Preserve the picket, loft, fossil and bread jar levels.
            float fall=Ease(21,5,Abs(z-2574)+grain*2)*Ease(280,346,x)*Ease(466,399,x);
            top-=fall*14.4f;
            top+=grain*(.5f+1.6f*high)*Ease(416,384,x);
            top+=Ease(2685,2720,z+grain*6)*(8+8*PerlinNoise(x*.03f,z*.04f));
            top+=Ease(275,236,x+grain*9)*Ease(2470,2560,z)*11;
            // Break up the parade grounds with remnants of the original bank.
            float Bank(float cx,float cz,float rx,float rz,float height){
                float u=(x-cx)/rx,v=(z-cz)/rz;
                return Ease(1,0,Sqrt(u*u+v*v)+grain*.17f)*height;
            }
            top+=Bank(424,2431,26,18,4.3f)+Bank(363,2459,12,9,2.4f)
                +Bank(390,2538,13,11,2.7f)+Bank(404,2599,20,14,3.3f)
                +Bank(301,2584,17,21,4.6f)+Bank(476,2564,21,10,4.1f)
                +Bank(321,2682,15,13,4.8f)+Bank(450,2678,25,15,5.2f)
                +Bank(309,2475,14,10,3)+Bank(442,2601,12,11,1.8f);
            return Lerp(original,top,influence);
        }

        // The freight path must remain continuous where level building pads
        // meet steep shoulders. Keep the travelled portion of these bends wide.
        static float LaneGrade(float x,float z,float y)
        {
            float Ramp(float x1,float z1,float h1,float x2,float z2,float h2,float radius)
            {
                var v=new Vector2(x-x1,z-z1);
                var dir=new Vector2(x2-x1,z2-z1);
                float u=Clamp01(Vector2.Dot(v,dir)/dir.sqrMagnitude);
                float distance=(v-dir*u).magnitude;
                return Lerp(y,Lerp(h1,h2,u),Ease(radius+4,radius,distance));
            }
            y=Ramp(407,2574,96.4f,440,2571,105.8f,3.3f);
            y=Ramp(322,2536,111.8f,315,2559,107.2f,3.5f);
            y=Ramp(315,2559,107.2f,315,2574,102.2f,3);
            y=Ramp(315,2641,123.4f,308,2649,127.6f,2.6f);
            y=Ramp(315,2641,123.4f,329,2647,123.6f,2.5f);
            y=Ramp(379,2534,110,397,2538,110,2.5f);
            y=Ramp(299,2625,115.65f,317,2643,124.1f,3.7f);
            // Match the foot of the western stair to its level stone base.
            float toe=Max(Abs(x-298)-3.6f,Abs(z-2644)-3.6f);
            return Lerp(y,125.65f,Ease(3.6f,0,toe));
        }

        // A stair or a neighbouring pad can feather into the corner of a
        // house. Seat the whole plinth and the outboard porch posts last.
        static float HouseFootings(float x,float z,float y,List<BreachPlot> plots)
        {
            foreach(var p in plots){
                if(p.key is not ("Smokery" or "Bunkhouse") || Abs(x-p.x)>19 || Abs(z-p.z)>19)continue;
                float height=p.x switch {
                    345=>113.96f,318=>115.10f,340=>122.53f,326=>117.63f,455=>124.39f,_=>0
                };
                if(height==0)continue;
                float u=Abs((x-p.x)*p.cos-(z-p.z)*p.sin);
                float v=(x-p.x)*p.sin+(z-p.z)*p.cos;
                float edge=Min(Max(u-p.rx,Abs(v)-(p.rz-2.5f)),Max(u-4.3f,Abs(v-6)-4));
                y=Lerp(y,height,Ease(4.7f,1.25f,edge));
            }
            return y;
        }

        static void CarveBreach(TerrainData d,List<BreachPlot> plots,List<FreightLane> roads)
        {
            const int left=132,bottom=1574,w=248,h=262;
            if(d.heightmapResolution!=2049||d.alphamapWidth!=2048||d.size!=new Vector3(3072,400,3072))
                throw new InvalidDataException("Expected the Highlands height and layer maps");
            var heights=d.GetHeights(left,bottom,w,h);
            var map=d.GetAlphamaps(left,bottom,w,h);
            var flats=plots.Where(p=>p.rx>0).ToArray();
            var pads=flats.Select(p=>BreachGrade(p.x,p.z,Ground(p.x,p.z).y)).ToArray();
            float Road(float x,float z)
            {
                float best=100;
                foreach(var lane in roads)best=Min(best,lane.Distance(new Vector2(x,z)));
                return best;
            }
            float Floor(float x,float z)
            {
                float best=100;
                foreach(var p in flats)best=Min(best,p.Edge(x,z));
                return best;
            }
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++){
                float x=(left+i)*1.5f,z=(bottom+j)*1.5f;
                float y=BreachGrade(x,z,heights[j,i]*400);
                for(int k=0;k<flats.Length;k++)
                    y=Lerp(y,pads[k],Ease(10,1,flats[k].Edge(x,z)));
                // Both 44 m bridge ends meet the same grade, flush with the deck.
                float landing=Max(Abs(x-372)-6,Abs(Abs(z-2574)-24)-3);
                y=Lerp(y,110.04f,Ease(5,0,landing));
                heights[j,i]=HouseFootings(x,z,LaneGrade(x,z,y),plots)/400;
            }
            d.SetHeights(left,bottom,heights);
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++){
                float x=(left+i+.5f)*1.5f,z=(bottom+j+.5f)*1.5f;
                float grit=PerlinNoise(.21f*x,.21f*z),patch=PerlinNoise(.066f*x,.066f*z);
                float lane=Road(x,z),floor=Floor(x,z);
                float wear=Ease(2.5f,-1.4f,lane+2.6f*(grit-.5f))*(.68f+.32f*patch);
                float yard=Ease(6,0,floor+grit*2);
                float rock=Ease(15,42,d.GetSteepness(x/3072,z/3072))*(.6f+.4f*grit);
                float path=wear*(1-rock);
                float grass=(.18f+.76f*patch)*(1-rock-path)*(1-yard*.98f);
                float edge=Max(Max(240-x,x-493),Max(2410-z,z-2706));
                float blend=Max(Ease(18,1,edge),Max(Ease(6,2,lane),yard));
                if(blend<=0)continue;
                map[j,i,0]=Lerp(map[j,i,0],grass,blend);
                map[j,i,1]=Lerp(map[j,i,1],1-rock-path-grass,blend);
                map[j,i,2]=Lerp(map[j,i,2],rock,blend);
                map[j,i,3]=Lerp(map[j,i,3],path,blend);
            }
            d.SetAlphamaps(left,bottom,map);
            float cell=d.size.x/d.detailWidth;
            int sx=FloorToInt(left*1.5f/cell),sz=FloorToInt(bottom*1.5f/cell);
            int nx=CeilToInt(w*1.5f/cell),nz=CeilToInt(h*1.5f/cell);
            for(int k=0;k<d.detailPrototypes.Length;k++){
                var layer=d.GetDetailLayer(sx,sz,nx,nz,k);
                for(int j=0;j<nz;j++)
                for(int i=0;i<nx;i++){
                    float x=(sx+i+.5f)*cell,z=(sz+j+.5f)*cell;
                    if(Road(x,z)<1.8f||Floor(x,z)<2||plots.Any(p=>p.Edge(x,z)<2.2f))
                        layer[j,i]=0;
                }
                d.SetDetailLayer(sx,sz,k,layer);
            }
            d.SetBaseMapDirty();
            d.alphamapTextures[0].Apply(true);
            EditorUtility.SetDirty(d.alphamapTextures[0]);
            EditorUtility.SetDirty(d);
            terrain.Flush();
        }

        static void BreachKit(Transform root,List<BreachPlot> plots)
        {
            var stock=GameObject.Find("11 Cinderhook Hollow").GetComponentsInChildren<Transform>();
            var groups=plots.Select(p=>p.yard).Distinct().ToDictionary(s=>s,s=>Group(root,s));
            foreach(var p in plots){
                var group=groups[p.yard];
                string key=p.key;
                if(key is "Factor" or "Axleguard" or "Glasskeeper")continue;
                if(key=="Tree"){
                    Atlas.PlantScenic(36,group,Ground(p.x,p.z),p.yaw);
                    continue;
                }
                if(key=="NorthWatch"){
                    var tower=Kit(group,"Oathfire/North Watch",p.x,p.z,p.yaw);
                    tower.localScale=new Vector3(1.19f,1,1.19f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tower);
                    BridgeThreshold(tower);
                    continue;
                }
                var src=stock.FirstOrDefault(t=>t.name==key && (t.GetComponent<LODGroup>() ||
                    key is "HouseTest" or "HouseTwoStory" or "PitchJar" or "Buried ledge" or "Wheel stones" or "Postern sill"));
                bool cargo=!src;
                if(cargo)src=stock.FirstOrDefault(t=>t.name.StartsWith("Meshy_AI_"+key));
                if(!src)throw new InvalidDataException("No prototype for "+key);
                var t=Object.Instantiate(src,group);
                t.name=src.name;
                var turn=Quaternion.Euler(0,p.yaw,0);
                var at=Ground(p.x,p.z);
                if(cargo){
                    t.rotation=turn*Quaternion.Euler(-90,0,0);
                    var b=BoundsOf(t);
                    t.position+=at-b.center+Vector3.up*(b.extents.y-.08f);
                    // Small goods follow the grade. Solid buildings stay plumb.
                    if(b.extents.y<2.2f){
                        var normal=terrain.terrainData.GetInterpolatedNormal(p.x/3072,p.z/3072);
                        t.RotateAround(at,Vector3.Cross(Vector3.up,normal),Vector3.Angle(Vector3.up,normal));
                    }
                    continue;
                }
                if(key is "Wheel stones" or "Postern sill"){
                    var b=BoundsOf(src);
                    var center=new Vector3(b.center.x,src.position.y,b.center.z);
                    t.SetPositionAndRotation(at+turn*(src.position-center)+Vector3.up*.055f,turn);
                    continue;
                }
                if(key is "Curtain" or "Breach" or "FallenPier" or "Spillway")t.localScale=Vector3.one;
                at.y+=key switch {
                    "HouseTest"=>-.43f,"HouseTwoStory"=>-.19f,"PitchJar"=>.01f,
                    "Curtain"=>-.42f,"Breach"=>-.7f,"FallenPier"=>-.32f,
                    "Buried ledge"=>-2.25f,_=>0
                };
                if(key=="Spillway")at.y=110.04f;
                t.SetPositionAndRotation(at,turn);
            }
        }

        // Return displaced wildlife to the open aprons without changing its IDs.
        static void BreachSites(Transform fort,List<BreachPlot> plots)
        {
            var guards=Group(fort,"Garrison");
            var old=All<MMOEnemyController>();
            var natives=old.Where(e=>e.transform.parent.name=="Breach flats").ToArray();
            var moves=new (int id,int x,int z)[]{
                (396,266,2510),(397,288,2460),(398,288,2414),(531,472,2724),
                (532,431,2723),(533,391,2734),(639,259,2561),(545,328,2388)};
            foreach(var (id,x,z) in moves){
                var t=natives.Single(e=>e.name.EndsWith(" "+id)).transform;
                t.position=Ground(x,z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            AlignBreachHomes(old);
            Physics.SyncTransforms();
            var occupied=old.Select(e=>e.transform.position).ToList();
            var props=All<MMOQuestWorldInteractable>().Select(o=>o.transform.position).ToArray();
            var counts=new Dictionary<string,int>();
            foreach(var p in plots.Where(p=>p.key is "Factor" or "Glasskeeper" or "Axleguard")){
                var model=old.First(e=>e.name.StartsWith("Cinderhook "+p.key+" "));
                counts.TryGetValue(p.key,out int count);
                counts[p.key]=++count;
                Vector3 site=default;
                for(int i=0;i<640;i++){
                    float r=Sqrt(i)*.5f;
                    var q=Ground(p.x+r*Sin(i*2.4f),p.z+r*Cos(i*2.4f));
                    if(terrain.terrainData.GetSteepness(q.x/3072,q.z/3072)>18 ||
                        occupied.Any(a=>(q-a).sqrMagnitude<24*24) || props.Any(a=>(q-a).sqrMagnitude<25))continue;
                    if(Physics.OverlapCapsule(q+Vector3.up,q+Vector3.up*1.85f,.9f,~0,QueryTriggerInteraction.Ignore)
                        .Any(c=>c is not TerrainCollider))continue;
                    site=q;break;
                }
                if(site==default)throw new InvalidOperationException($"No clearance for {p.key} near {p.x} {p.z}");
                occupied.Add(site);
                var guard=Object.Instantiate(model,site,Quaternion.Euler(0,p.yaw,0),guards);
                guard.name=$"Cinderhook {p.key} - Breach {count:00} (L{model.Definition.Level})";
                var so=new SerializedObject(guard);
                so.FindProperty("stableSpawnId").stringValue=Stable("breach/"+p.key+"/"+count);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void AlignBreachHomes(MMOEnemyController[] all)
        {
            foreach(var e in all){
                var t=e.transform;
                var p=t.position;
                if(e.name=="Cinderhook Glasskeeper 3 (L12)")p=new Vector3(489,0,2481);
                else if(e.name.StartsWith("Cinderhook Glasskeeper - Breach 10"))p=new Vector3(431,0,2667);
                else if(!t.IsChildOf(town.parent.Find(Fort))&&e.name!="Boar_Level5_Aggressive 646")continue;
                t.position=Ground(p.x,p.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
        }

        static void SeatBreachScenery(List<BreachPlot> plots,List<FreightLane> roads)
        {
            var trees=new Queue<Vector2>(new Vector2[]{new(486,2596),new(282,2628),new(417,2701),
                new(282,2535),new(296,2513),new(456,2697),new(484,2401)});
            foreach(var t in All<Transform>()){
                var p=t.position;
                if(p.x<208||p.x>527||p.z<2378||p.z>2742)continue;
                bool tree=t.name.StartsWith("scenictree");
                if(!tree && t.name!="Weathered shelf" && t.name!="MoldRack")continue;
                bool conflict=plots.Any(a=>a.Edge(p.x,p.z)<(tree?9:4))||
                    roads.Any(r=>r.Distance(new Vector2(p.x,p.z))<(tree?6:3));
                float dy=p.y-Ground(p.x,p.z).y;
                if(conflict && tree){
                    var next=trees.Dequeue();
                    p.x=next.x; p.z=next.y;
                }
                if(conflict && t.name=="Weathered shelf" && t.parent.name=="Scree"){
                    // Move loose boulders to the foot of the high bank.
                    p.x=239+Repeat(p.x,20);p.z=2594+Repeat(p.z*1.7f,98);
                    dy=-.75f;
                }
                t.position=new Vector3(p.x,dy,p.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
        }

        [MenuItem("Tools/Classic Study/Sailwatch/Preview Breach")]
        static void PreviewBreach()=>BuildBreach(false);

        [MenuItem("Tools/Classic Study/Sailwatch/Install Breach")]
        static void InstallBreach()=>BuildBreach(true);

        static void BuildBreach(bool save)
        {
            var scene=Start();
            Existing();
            if(town.parent.Find(Fort))throw new InvalidOperationException("Breach already installed");
            var plots=new List<BreachPlot>();
            var roads=new List<FreightLane>();
            ReadBreach(plots,roads);
            var d=Object.Instantiate(terrain.terrainData);
            var previewMat=new Material(terrain.materialTemplate);
            var source=terrain.terrainData;
            var collider=terrain.GetComponent<TerrainCollider>();
            var scenery=All<Transform>().Where(t=>t.position.x>=208&&t.position.x<=527&&t.position.z>=2378&&t.position.z<=2742&&
                (t.name.StartsWith("scenictree")||t.name=="Weathered shelf"||t.name=="MoldRack")).ToArray();
            try{
                SeatBreachScenery(plots,roads);
                terrain.terrainData=d;
                collider.terrainData=d;
                CarveBreach(d,plots,roads);
                foreach(var t in scenery){
                    t.position+=Vector3.up*Ground(t.position.x,t.position.z).y;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                var root=Group(town.parent,Fort);
                BreachKit(root,plots);
                BreachSites(root,plots);
                Physics.SyncTransforms();
                if(!save){
                    previewMat.SetTexture("_StudyMap",d.alphamapTextures[0]);
                    terrain.materialTemplate=previewMat;
                    BreachViews("trial");
                    return;
                }
                terrain.terrainData=source;
                collider.terrainData=source;
                CarveBreach(source,plots,roads);
                AssetDatabase.SaveAssetIfDirty(source);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Breach save failed");
            }
            finally{
                if(EditorSceneManager.OpenScene(ScenePath).rootCount==0)throw new Exception("Empty scene");
                Object.DestroyImmediate(previewMat);
                Object.DestroyImmediate(d);
            }
        }

        [MenuItem("Tools/Classic Study/Sailwatch/Bake Breach wear")]
        static void BakeBreachWear(){
            Start();
            Existing();
            Atlas.BakeSoil(town.parent.Find(Fort),true);
        }

        static void BreachViews(string prefix)
        {
            Shot(prefix+"map",388,2556,90,0,355,164);
            Shot(prefix+"vista",437,2526,34,321,206);
            Shot(prefix+"gate",495,2465,6,299,36);
            Shot(prefix+"span",372,2574,8,280,39);
            Shot(prefix+"rear",363,2636,16,346,89);
            Shot(prefix+"street",373,2502,4,272,22);
            Shot(prefix+"road",372,2615,2,0,77);
            Shot(prefix+"high",387,2564,41,340,233);
        }

        [MenuItem("Tools/Classic Study/Sailwatch/Check Breach")]
        static void CheckBreach()
        {
            Start();
            var scene=EditorSceneManager.OpenScene(ScenePath);
            Start();
            Existing();
            var root=town.parent.Find(Fort);
            using var log=new StreamWriter(Work+"Breach-check.txt");
            int errors=0;
            void Report(bool ok,string label){
                log.WriteLine((ok?"OK ":"FAIL ")+label);
                if(!ok)errors++;
            }
            var all=All<MMOEnemyController>();
            Report(scene.rootCount>0&&!All<Transform>().Any(t=>PrefabUtility.IsPrefabAssetMissing(t.gameObject)),
                $"{scene.rootCount} roots, prefab integrity");
            var trees=All<Transform>().Where(t=>t.name=="Trunk"&&t.parent)
                .Where(t=>t.IsChildOf(root) || t.position.x>=208&&t.position.x<=527&&t.position.z>=2378&&t.position.z<=2742)
                .Select(t=>t.parent).Distinct().ToArray();
            Report(trees.Length>0,"Scenic trees in the Breach and approaches "+trees.Length);
            foreach(var tree in trees)
                Report(Atlas.FullSizeScenic(tree),$"Full-size tree {tree.name} {tree.position:F1} scale {tree.lossyScale:F2}");
            Report(all.Select(e=>e.SpawnId).Distinct().Count()==all.Length && all.All(e=>!string.IsNullOrEmpty(e.SpawnId)),
                $"{all.Length} unique spawn IDs");
            var path=new NavMeshPath();
            float Walk(Vector3 a,Vector3 b,float tolerance=1.25f){
                if(!NavMesh.SamplePosition(a,out var start,tolerance,NavMesh.AllAreas)||
                    !NavMesh.SamplePosition(b,out var end,tolerance,NavMesh.AllAreas)||
                    !NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)||
                    path.status!=NavMeshPathStatus.PathComplete)return -1;
                var pts=path.corners;
                float d=0;
                for(int i=1;i<pts.Length;i++)d+=Vector3.Distance(pts[i-1],pts[i]);
                return d;
            }
            var origin=Ground(711,2494);
            var camp=all.Where(e=>e.transform.position.x<660&&e.transform.position.z>2370).ToArray();
            foreach(var e in camp){
                var p=e.transform.position;
                float nearest=all.Where(a=>a!=e).Min(a=>Vector3.Distance(p,a.transform.position));
                float walk=Walk(origin,p);
                var blocked=Physics.OverlapCapsule(p+Vector3.up*.8f,p+Vector3.up*1.65f,.65f,~0,QueryTriggerInteraction.Ignore)
                    .FirstOrDefault(c=>c is not TerrainCollider&&!c.GetComponentInParent<MMOEnemyController>());
                int roam=0;
                for(int j=0;j<8;j++){
                    var q=p+Quaternion.Euler(0,j*45,0)*Vector3.forward*3;
                    if(Walk(p,q,1) is >=0 and <6)roam++;
                }
                Report(walk>=0 && !blocked && nearest>15 && roam>=4,
                    $"{e.name} {p:F1} from oven {walk:F1} nearest {nearest:F1} roam {roam} {blocked?.name}");
            }
            foreach(var t in root.GetComponentsInChildren<Transform>()){
                if(t.name=="North Watch"&&t.parent.parent==root){
                    var deck=t.TransformPoint(-1.8f,6.49f,-.7f);
                    Report(Walk(origin,deck)>0,"North watch "+t.position);
                }
                if(t.name is "HouseTwoStory" or "HouseTest")
                    Report(Walk(origin,t.position,2)>0,t.name+" entry "+t.position);
                if(!t.GetComponent<LODGroup>())continue;
                if(t.name=="SignalWatch"){
                    float distance=Walk(t.TransformPoint(0,0,29),t.TransformPoint(0,11.45f,0));
                    Report(distance>0&&distance<36&&Walk(origin,t.TransformPoint(0,11.45f,0))>0,$"Watch {t.position} {distance:F1} m");
                }
                if(t.name is "Bunkhouse" or "Smokery" or "DryingShed" or "Tollgate" or "CustomsRuin"){
                    float u=t.name switch { "DryingShed"=>5.5f,"Smokery"=>6.5f,"CustomsRuin"=>9.6f,_=>9 };
                    var p=t.position+(t.name=="DryingShed"?t.right*3:Vector3.zero);
                    float len=Walk(p-t.forward*u,p+t.forward*u);
                    Report(len>0 && len<2.6f*u && Walk(origin,p)>0,$"Through {t.name} {p} {len:F1} m");
                }
            }
            var goals=field.GetComponentsInChildren<MMOQuestWorldInteractable>().Where(o=>o.transform.position.x<650).ToArray();
            foreach(var o in goals){
                var p=o.transform.position;
                var center=o.GetComponent<BoxCollider>().bounds.center;
                bool ok=false;
                for(int i=0;i<32&&!ok;i++){
                    var at=p+Quaternion.Euler(0,i*45,0)*Vector3.forward*(1.4f+i/8);
                    if(!NavMesh.SamplePosition(at,out var h,1,NavMesh.AllAreas)||Vector3.Distance(p,h.position)>4.1f)continue;
                    var eye=h.position+Vector3.up*1.6f;
                    ok=Physics.Raycast(eye,center-eye,out var hit,6,~0,QueryTriggerInteraction.Collide)
                        &&hit.collider.GetComponentInParent<MMOQuestWorldInteractable>()==o && Walk(origin,h.position)>0;
                }
                Report(ok,o.name+" "+p);
            }
            var lanes=new List<FreightLane>();
            ReadBreach(new List<BreachPlot>(),lanes);
            foreach(var r in lanes){
                var b=r.a+r.delta;
                var a=Ground(r.a.x,r.a.y);
                var end=Ground(b.x,b.y);
                float distance=Walk(a,end,1.75f);
                Report(distance>=0&&distance<r.delta.magnitude*1.65f,$"Road {a} to {end} {distance:F1} m");
            }
            foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t.name is "Bunkhouse" or "Smokery" or "CustomsRuin" or "DryingShed"||t.name.StartsWith("Meshy_AI_"))){
                if(!t.name.StartsWith("Meshy_AI_")&&!t.GetComponent<LODGroup>())continue;
                var b=BoundsOf(t);
                if(t.name.StartsWith("Meshy_AI_")){
                    if(b.min.y-Ground(b.center.x,b.center.z).y>.09f)
                        Report(false,"Floating "+t.name+" "+t.position);
                    continue;
                }
                float worst=-100;
                var mesh=t.GetComponentInChildren<MeshFilter>();
                foreach(var v in mesh.sharedMesh.vertices){
                    var q=mesh.transform.TransformPoint(v);
                    if(q.y<t.position.y+.07f)worst=Max(worst,q.y-Ground(q.x,q.z).y);
                }
                if(worst>.13f)Report(false,$"Foot {t.name} {t.position} gap {worst:F2}");
            }
            log.WriteLine($"{errors} failures");
            BreachViews("final");
        }
    }
}
