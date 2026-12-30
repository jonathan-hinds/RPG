using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using Unity.AI.Navigation;
using RPGClone.Enemies;
using RPGClone.EditorTools;
using RPGClone.Water;
using RPGClone.Quests;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
namespace ClassicStudy {
public static partial class Atlas {
    const string ReviewPath="Docs/Furnace/";
    static Transform KilnTown()=>SceneManager.GetActiveScene().GetRootGameObjects().Single(g=>g.name==PlaceName).transform;
    [MenuItem("Tools/Classic Study/Furnace/Photograph")]
    static void Photograph(){
        CheckScene();Directory.CreateDirectory(ReviewPath);Directory.CreateDirectory("Library/Furnace");ground=All<Terrain>().Single().terrainData;
        var cam=All<Camera>().Single(c=>c.name=="Main Camera");
        var g=EditorUtility.CreateGameObjectWithHideFlags("Furnace survey",HideFlags.HideAndDontSave,typeof(Camera));
        var c=g.GetComponent<Camera>();c.CopyFrom(cam);c.enabled=false;
        var data=g.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        EditorUtility.CopySerialized(cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(),data);
        try{
            c.nearClipPlane=.1f;c.farClipPlane=880;c.fieldOfView=58;
            void View(string name,Vector3 p,Vector3 target){
                c.transform.SetPositionAndRotation(p,Quaternion.LookRotation(target-p));
                Shot(c,ReviewPath+name,1600,900);
            }
            void Walk(string name,float x,float z,float y,float tx,float ty,float tz)=>View(name,Ground(x,z)+Vector3.up*y,new Vector3(tx,ty,tz));
            File.WriteAllText("Library/Furnace/camera.txt",$"Main Camera post-processing {data.renderPostProcessing}, fog {RenderSettings.fog}");
            foreach(var ps in KilnTown().GetComponentsInChildren<ParticleSystem>())ps.Simulate(4.3f,true,true);
            View("Crossings",new Vector3(497,105,1253),new Vector3(469,60,1336));
            foreach(var ps in KilnTown().GetComponentsInChildren<ParticleSystem>())ps.Simulate(4.3f,true,true);
            View("Terraces",new Vector3(445,116,1425),new Vector3(480,62,1332));
            View("Plan",new Vector3(466,245,1340),new Vector3(466,60,1340.01f));
            Walk("Gate",540,1266,2.3f,524,64.7f,1281);
            Walk("FirstFire",525,1304,2.3f,517,71,1321);
            Walk("Shards",510.8f,1308.3f,1.18f,512.1f,64.52f,1311.6f);
            Walk("Workshop",504,1280,2.1f,506,62,1266);
            Walk("Threshold",506,1273,1.85f,508,61.6f,1266);
            Walk("LowBridge",462.55f,1274.65f,2.3f,441,65,1325);
            View("Water",new Vector3(472,55,1299),new Vector3(465,61,1330));
            View("Inlet",new Vector3(463,56,1299),new Vector3(438,61,1297));
            View("Spring",new Vector3(462,59,1320),new Vector3(484,59,1336));
            View("Reach",new Vector3(497,109,1286),new Vector3(455,59,1313));
            View("Cut",new Vector3(435,89,1347),new Vector3(472,58,1336));
            View("HighBridge",new Vector3(477,73.25f,1362),new Vector3(443,70,1349));
            Walk("Crown",435,1361,2.2f,437,75,1378);
            Walk("Cave",435,1321,2.25f,414,66.6f,1321);
            Walk("Hearths",406,1380,2.4f,426,72,1375);
            Walk("Quarry",491,1424,2.2f,485,62,1437);
            Walk("Yard",506,1347,2.4f,520,73,1362);
            Walk("Chamber",387,1321,2.1f,360,65.6f,1325);
            Walk("Beacon",368,1321,2.1f,358,65.6f,1326);
            View("Bankwork",new Vector3(470,61,1304),new Vector3(444,61,1306));
            Walk("NorthBank",471,1401,2.2f,471,59,1362);
            Walk("SouthBank",469,1275,2.3f,475,57,1312);
            Walk("Palisade",545,1264,3.6f,523,64,1286);
            Walk("Ribs",534,1357,3.2f,546,70,1351);
            Walk("Lodge",418,1369,2.01f,423,72.1f,1371);
            var wall=KilnTown().GetComponentsInChildren<LODGroup>().Where(l=>l.name=="Breach")
                .OrderBy(l=>Vector3.Distance(l.transform.position,new Vector3(495,64,1320))).First().transform;
            View("BrokenBank",wall.TransformPoint(3,7.1f,12),wall.TransformPoint(0,1.51f,0));
            c.cullingMask=1<<31;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.2f,.225f,.24f);
            var fill=new GameObject("Preview fill").AddComponent<Light>();
            fill.transform.SetParent(g.transform,false);fill.type=LightType.Directional;fill.intensity=.72f;
            fill.transform.localRotation=Quaternion.Euler(15,-25,0);fill.cullingMask=1<<31;
            c.orthographic=true;
            foreach(string k in Pieces.Concat(Drafts)){
                var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Kilns+(Drafts.Contains(k)?"MotherKiln":k)+".prefab"));
                try{
                    if(Drafts.Contains(k))SetDraft(model,k,false);
                    model.GetComponent<LODGroup>().ForceLOD(0);
                    model.layer=31;model.transform.position=Vector3.up*380;
                    var b=model.GetComponent<Renderer>().bounds;
                    Vector3 look=new Vector3(k=="QuenchSpan"?.53f:.46f,k=="SleepingHide"?1.45f:.38f,1);
                    c.transform.SetPositionAndRotation(b.center+look.normalized*48,Quaternion.LookRotation(-look));
                    var mesh=model.GetComponent<MeshFilter>().sharedMesh;
                    using var arr=MeshUtility.AcquireReadOnlyMeshData(mesh);
                    using var vs=new Unity.Collections.NativeArray<Vector3>(arr[0].vertexCount,Unity.Collections.Allocator.Temp);
                    arr[0].GetVertices(vs);
                    Bounds frame=new Bounds(Vector3.zero,Vector3.zero);
                    foreach(var v in vs){
                        
                        var p=c.transform.InverseTransformPoint(model.transform.TransformPoint(v));p.z=0;frame.Encapsulate(p);
                    }
                    c.transform.position+=c.transform.rotation*frame.center;
                    c.orthographicSize=1.17f*Max(frame.extents.x*.75f,frame.extents.y);
                    Shot(c,ReviewPath+k,1200,900);
                    if(k=="MotherKiln"||k=="Breach"||k=="RibLash"||k=="RibGate"){
                        // Fixed camera and framing for comparing exterior profiles.
                        var target=model.transform.position+Vector3.up*(k=="MotherKiln"?4.6f:k=="Breach"?.97f:k=="RibGate"?4:2.68f);
                        var side=new Vector3(k=="MotherKiln"?-.84f:-.21f,.18f,1f);
                        c.transform.SetPositionAndRotation(target+side.normalized*48,Quaternion.LookRotation(-side));
                        c.orthographicSize=k=="MotherKiln"?8.42f:k=="Breach"?4.96f:k=="RibGate"?7.47f:3.99f;
                        Shot(c,ReviewPath+k+"Profile",1200,900);
                    }
                }finally{Object.DestroyImmediate(model);}
            }
        }finally{
            foreach(var ps in KilnTown().GetComponentsInChildren<ParticleSystem>())ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            Object.DestroyImmediate(g);
        }
    }
    [MenuItem("Tools/Classic Study/Furnace/Check saved routes")]
    static void CheckFurnace(){
        CheckScene();if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Unsaved changes");
        var s=EditorSceneManager.OpenScene(Target);Physics.SyncTransforms();ground=All<Terrain>().Single().terrainData;
        Directory.CreateDirectory(ReviewPath);
        using var w=new StreamWriter(ReviewPath+"Routes.txt");
        int failures=0;
        void Test(bool ok,string what){if(!ok){w.WriteLine("FAIL "+what);failures++;}}
        var town=KilnTown();var homes=All<MMOEnemyController>().ToArray();
        var decks=town.GetComponentsInChildren<LODGroup>().Where(o=>o.name=="QuenchSpan")
            .OrderBy(o=>o.transform.position.y).ToArray();
        Test(decks.Length==2&&decks.All(o=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(o.gameObject)==Kilns+"QuenchSpan.prefab"
            &&o.transform.lossyScale==Vector3.one),"Original timber bridges");
        foreach(var deck in decks)w.WriteLine($"Timber trestle {deck.transform.position}, yaw {Mathf.DeltaAngle(0,deck.transform.eulerAngles.y):F0} degrees");
        var stalkers=homes.Where(e=>e.Definition&&e.Definition.PopulationId=="furnace_stalker").ToArray();
        var pool=FurnaceQuest(1).Objectives.Single();
        int missing=All<Transform>().Count(t=>PrefabUtility.IsPrefabAssetMissing(t.gameObject));
        w.WriteLine($"Saved roots {s.rootCount}, missing prefabs {missing}, enemies {homes.Length}, distinct IDs {homes.Select(e=>e.SpawnId).Distinct().Count()}");
        Test(s.rootCount>0&&missing==0&&homes.All(e=>!string.IsNullOrWhiteSpace(e.SpawnId))&&homes.Select(e=>e.SpawnId).Distinct().Count()==homes.Length,"Scene integrity");
        Test(stalkers.Length==22&&pool.RequiredCount==5&&homes.All(e=>pool.MatchesKillPopulation(e.Definition)==stalkers.Contains(e)),"Stalker population");
        var start=Ground(1060,1120);
        float Route(Vector3 a,Vector3 b,float tolerance=1.3f){
            var path=new NavMeshPath();
            if(!NavMesh.SamplePosition(a,out var from,tolerance,-1)||!NavMesh.SamplePosition(b,out var to,tolerance,-1))return -1;
            if(!NavMesh.CalculatePath(from.position,to.position,-1,path)||path.status!=NavMeshPathStatus.PathComplete)return -2;
            var pts=path.corners;float d=0;for(int i=1;i<pts.Length;i++)d+=Vector3.Distance(pts[i],pts[i-1]);return d;
        }
        string Block(Vector3 p,float radius=.6f,float height=2.25f){
            var b=Physics.OverlapCapsule(p+Vector3.up*(radius+.14f),p+Vector3.up*(height-radius),radius,-1,QueryTriggerInteraction.Ignore)
                .FirstOrDefault(c=>!(c is TerrainCollider)&&!c.GetComponentInParent<MMOEnemyController>()&&!c.GetComponentInParent<MMOQuestWorldInteractable>());
            return b?b.name+" at "+b.transform.position:"";
        }
        foreach(var e in homes.Where(e=>stalkers.Contains(e)||e.transform.position is {x:>375 and <590,z:>1240 and <1456})){
            var p=e.transform.position;
            var near=homes.Where(o=>o!=e&&o.Definition&&o.Definition.Disposition==MMOEnemyDisposition.Aggressive).Min(o=>Vector3.Distance(p,o.transform.position));
            var dist=Route(start,p);var blocked=Block(p);int roam=0;
            for(int i=0;i<12;i++){
                var q=p+Quaternion.Euler(0,i*30,0)*Vector3.forward*e.Definition.RoamRadius;
                var d=Route(p,Ground(q.x,q.z),1.3f);if(d>0&&d<e.Definition.RoamRadius*1.8f)roam++;
            }
            w.WriteLine($"{e.name} L{e.Definition.Level} {p}, route {dist:F1} m, nearest {near:F1} m, roaming {roam}/12");
            Test(dist>0&&near>18&&blocked==""&&roam>=4,e.name+" "+blocked);
        }
        var qs=All<MMOQuestWorldInteractable>().Where(q=>q.WorldObjectId=="rw_beacon"||q.WorldObjectId=="rw_lenses").ToDictionary(q=>q.InstanceId);
        var targets=new[]{2,3}.SelectMany(i=>FurnaceQuest(i).Objectives).SelectMany(o=>o.Targets).ToArray();
        Test(targets.Length==3&&qs.Count==3,"Site count");
        foreach(var t in targets){
            var d=Route(start,t.position,1.6f);
            w.WriteLine($"{t.label} {t.position} from Redwater {d:F1} m");
            Test(d>0&&Vector3.Distance(t.position,qs[t.instanceId].transform.position)<.02f,t.label);
        }
        foreach(var a in targets)foreach(var b in targets)if(string.CompareOrdinal(a.key,b.key)<0)
            w.WriteLine($"{a.label} to {b.label} {Route(a.position,b.position,1.6f):F1} m");
        foreach(var lod in town.GetComponentsInChildren<LODGroup>()){
            var t=lod.transform;bool bridge=t.name=="QuenchSpan";
            if(!bridge&&t.name!="Roundhouse"&&t.name!="DryingCourt"&&t.name!="RibGate")continue;
            float len=bridge?24:9;var axis=bridge?Vector3.right:Vector3.forward;
            Vector3 Floor(float u){
                var p=t.TransformPoint(axis*u);
                var floor=Ground(p.x,p.z);
                if(bridge){
                    // Measure the supporting collider, including the deck lip at both landings.
                    foreach(var hit in Physics.RaycastAll(p+Vector3.up,Vector3.down,2,-1,QueryTriggerInteraction.Ignore))
                        if(hit.collider.transform.IsChildOf(t)&&hit.point.y>floor.y)floor=hit.point;
                }
                return floor;
            }
            var d=Route(Floor(-len),Floor(len));float step=0;int clear=0;
            for(int i=0;i<=len*4;i++){
                float u=i*.5f-len;var p=Floor(u);
                if(i>0)step=Max(step,Abs(p.y-Floor(u-.5f).y));
                if(Block(p)==""&&NavMesh.SamplePosition(p,out var nav,.85f,-1))clear++;
                else w.WriteLine($"  sample {p} {Block(p)}");
            }
            w.WriteLine($"{t.name} {t.position} route {d:F1} m, max rise per 0.5 {step:F2}, clear {clear}/{len*4+1}");
            Test(clear==len*4+1&&step<.42f&&d>0&&d<2.7f*len,t.name);
        }
        int total=0;float longest=0;
        foreach(var lane in FurnaceLanes)for(int i=0;i+3<lane.Length;i+=2){
            var a=Ground(lane[i],lane[i+1]);var b=Ground(lane[i+2],lane[i+3]);var d=Route(a,b);
            float ratio=d/Vector3.Distance(a,b);longest=Max(longest,ratio);total++;
            Test(d>0&&ratio<1.85f,$"lane {a} to {b} {d:F1} m");
        }
        w.WriteLine($"{total} travel segments, longest ratio {longest:F2}");
        var poolBody=town.Find("Quenching pool").GetComponent<MMOWaterBody>();
        var volumes=town.GetComponentsInChildren<MMOWaterBody>();
        Test(volumes.Length==2&&volumes.All(b=>b.ripples&&b.spray&&b.underwater&&b.Level==53),"inlet volumes");
        // OnEnable populates the live water registry in Play Mode. Inspect
        // the serialized outlines directly in this Edit Mode survey.
        int swim=0;
        for(int i=0;i<=90;i++){
            var p=Vector3.Lerp(new Vector3(434,52,1295.6f),new Vector3(471,52,1300.2f),i/90f);
            if(volumes.Any(b=>b.Fraction(b.transform.InverseTransformPoint(p))<=1)&&Ground(p.x,p.z).y<51.55f&&Block(p,.36f,2)=="")swim++;
            else w.WriteLine("  inlet "+p+" "+Ground(p.x,p.z).y+" "+Block(p,.36f,2));
        }
        w.WriteLine($"Cave reach swim line {swim}/91");
        Test(swim==91,"cave reach swim");
        foreach(int direction in new[]{-1,1}){
            int paths=0;
            for(int x=467;x<=475;x++){
                float rise=0;bool clear=true;float prior=poolBody.Level-1;
                for(int i=0;i<=152;i++){
                    var p=Ground(x,1336+direction*i*.5f);
                    p.y=Max(p.y,poolBody.Level-1);
                    if(Block(p,.36f,2)!="")clear=false;
                    rise=Max(rise,p.y-prior);prior=p.y;
                }
                var a=Ground(x,1336+direction*76);
                if(clear&&rise<=.4f&&Route(a,start,1.6f)>0){
                    paths++;
                    w.WriteLine($"Pool to bank {a}, max 0.5 m rise {rise:F2}, return {Route(a,start,1.6f):F1} m");
                }
            }
            Test(paths>=3,"pool exit "+direction);
        }
        w.WriteLine("Failures "+failures);
    }
}}
