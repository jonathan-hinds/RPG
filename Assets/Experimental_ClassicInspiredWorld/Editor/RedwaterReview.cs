using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RPGClone.Characters;
using RPGClone.Multiplayer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(Menu+"Redwater/Reopen and check town")]
    static void CheckRedwater(){
        CheckScene();
        if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save pending edits first.");
        var scene=EditorSceneManager.OpenScene(Target);
        CheckScene();
        Physics.SyncTransforms();
        var terrain=All<Terrain>().Single();
        ground=terrain.terrainData;
        VerifyStarterCover(terrain);
        Directory.CreateDirectory(Work+"Redwater");
        using var w=new StreamWriter(Work+"Redwater/routes.txt"){AutoFlush=true};
        int failures=0;
        void Test(bool ok,string label){
            w.WriteLine((ok?"PASS ":"FAIL ")+label);
            if(!ok)failures++;
        }
        Test(scene.rootCount>0,$"{scene.path} roots {scene.rootCount}");
        var town=GameObject.Find(RedwaterRoot).transform;
        var group=town.Find(RedwaterWorks);
        Test(!town.GetComponentsInChildren<Transform>(true).Any(t=>PrefabUtility.IsPrefabAssetMissing(t.gameObject)
            || GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0),"Local prefab and component references");
        Test(!town.GetComponentsInChildren<Renderer>(true).Any(r=>r.sharedMaterials.Any(m=>!m||!m.shader.isSupported)),
            "Town renderer materials");
        Test(!All<Transform>().Any(t=>Abs(t.position.x-1060)<80 && Abs(t.position.z-1120)<70 &&
            (t.name.Contains("Ropebound_Timber_Plat") || t.name.Contains("Spiked_Timber_Canopy"))),"Old kits removed");
        var origin=Ground(1060,1120);
        var path=new NavMeshPath();
        bool Linked(Vector3 p,Vector3 q,float tolerance)=>
            NavMesh.SamplePosition(p,out var a,tolerance,NavMesh.AllAreas)
            && NavMesh.SamplePosition(q,out var b,tolerance,NavMesh.AllAreas)
            && NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)
            && path.status==NavMeshPathStatus.PathComplete;
        void Visit(string name,Vector3 p,float tolerance=.8f){
            Test(Linked(origin,p,tolerance)&&Linked(p,origin,tolerance),name+" both ways "+p);
        }
        foreach(Transform t in GameObject.Find("12 Redwater routes/People").transform)
            if(Abs(t.position.x-1060)<80 && Abs(t.position.z-1120)<70)Visit(t.name,t.position,1.5f);
        Visit("Graveyard",MMODeathWalk.Redwater.Arrival);
        // Match MMOBankTests. The clerk stands behind the counter.
        var clerk=MMOPatrolWorld.RedwaterBankerLocation;
        var customer=clerk+Vector3.left*3;
        Visit("Registry customer",customer);
        Test((clerk-customer).sqrMagnitude<=MMOPatrolWorld.BankRangeSquared &&
            !Physics.Linecast(customer+Vector3.up*1.6f,clerk+Vector3.up*1.55f) &&
            Physics.Raycast(clerk+Vector3.up,Vector3.left,out var desk,.8f) && desk.collider.name.Contains("Registry desk"),
            "Registry counter, sightline and talk range");
        var post=MMOPatrolWorld.RedwaterMailboxLocation;
        Visit("Mail",Ground(post.x,post.z));
        Visit("Well",Ground(1069,1123));
        foreach(var (x,z) in new[]{(969,1110),(1031,1186),(1132,1094),(1028,1129),(1062,1136),(1081,1135)})
            Visit("Approach",Ground(x,z));
        var capsule=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/PlayerCapsule.prefab").GetComponent<CharacterController>();
        var actor=EditorUtility.CreateGameObjectWithHideFlags("Check stair clearance",HideFlags.HideAndDontSave,typeof(CharacterController));
        var cc=actor.GetComponent<CharacterController>();
        cc.enabled=false;cc.height=capsule.height;cc.radius=capsule.radius;cc.center=capsule.center;
        cc.slopeLimit=capsule.slopeLimit;cc.stepOffset=capsule.stepOffset;cc.skinWidth=capsule.skinWidth;cc.minMoveDistance=0;
        try{
            foreach(string name in new[]{"East watch","West watch","Pass watch"}){
                var tower=group.Find(name);
                Test(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(tower.gameObject)==NorthWatch,name+" shared prefab");
                var stops=new Vector3[]{
                    new(-StairLane,0,-8),new(-StairLane,0,-HalfRun),new(-StairLane,HalfRise,HalfRun),
                    new(-StairLane,HalfRise,4.15f),new(StairLane,HalfRise,4.15f),new(StairLane,HalfRise,HalfRun),
                    new(StairLane,Gallery,-HalfRun),new(StairLane,Gallery,-4.16f),
                    new(-StairLane,Gallery,-4.16f),new(-StairLane,Gallery,3.05f)
                }.Select(p=>tower.TransformPoint(p)).ToArray();
                Visit(name,stops.Last());
                for(int pass=0;pass<2;pass++){
                    if(pass==1)Array.Reverse(stops);
                    actor.transform.position=stops[0]+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();
                    float worst=0;
                    foreach(var target in stops.Skip(1)){
                        for(int j=0;j<300;j++){
                            var delta=Vector3.ProjectOnPlane(target-actor.transform.position,Vector3.up);
                            if(delta.magnitude<.047f)break;
                            cc.Move(Vector3.ClampMagnitude(delta,.08f)-Vector3.up*.065f);
                        }
                        worst=Max(worst,Vector3.Distance(actor.transform.position,target));
                    }
                    Test(worst<.25f,$"{name} controller {(pass==0?"up":"down")} max error {worst:F3} m");
                    cc.enabled=false;
                }
            }
        }finally{UnityEngine.Object.DestroyImmediate(actor);}
        // Include moving road travellers. Check only new obstructions, leaving
        // unrelated route issues elsewhere in the zone to their own checks.
        var obstacles=new HashSet<Collider>(group.GetComponentsInChildren<Collider>());
        var rack=town.Find("Town quarters/06 Cloth market").Cast<Transform>().Single(t=>t.name.Contains("Charcuterie"));
        obstacles.UnionWith(rack.GetComponentsInChildren<Collider>());
        var homes=town.Find("Households");
        if(homes){
            var furniture=homes.GetComponentsInChildren<Collider>();
            obstacles.UnionWith(furniture);
            var houses=HousesOfRedwater();
            foreach(var (id,x,z) in new[]{
                (0,.55f,3.02f),(1,.55f,3.02f),(2,-1f,0f),(3,-1f,0f),
                (4,.55f,3.02f),(5,-1f,0f),(6,-2f,6.3f),(6,-2f,-6.3f),
                (7,.35f,-3.52f),(7,1.37f,7.65f),(7,9.52f,-.55f)
            }){
                var pose=RoomPose(houses[id],id);
                var p=pose.position+pose.rotation*new Vector3(x,0,z)*pose.scale;
                Visit(houses[id].parent.name,p);
            }
            foreach(var (name,p) in new[]{
                ("Registry clerk",clerk),("Bank customer",customer)
            }.Concat(GameObject.Find("12 Redwater routes/People").transform.Cast<Transform>()
                .Where(t=>Abs(t.position.x-1060)<80 && Abs(t.position.z-1120)<70)
                .Select(t=>(t.name,t.position)))){
                Test(!Physics.OverlapCapsule(p+Vector3.up*.49f,p+Vector3.up*1.63f,.4f)
                    .Any(c=>furniture.Contains(c)),name+" furniture clearance");
            }
        }
        foreach(var walker in MMOHighlandPatrols.Create()){
            var hits=new HashSet<string>();
            int count=0;
            for(double time=0;time<walker.Route.Duration;time+=.16){
                var point=walker.Route.Sample(time,out _);
                if(Abs(point.x-1060)>85 || Abs(point.y-1120)>72)continue;
                var p=Ground(point.x,point.y);
                count++;
                foreach(var c in Physics.OverlapCapsule(p+Vector3.up*.48f,p+Vector3.up*1.63f,.4f,~0,QueryTriggerInteraction.Ignore))
                    if(obstacles.Contains(c))hits.Add(c.name+" "+c.transform.position);
            }
            if(count>0)Test(hits.Count==0,$"{walker.Name} {count} samples against new colliders "+string.Join(", ",hits));
        }
        w.WriteLine($"Failures {failures}");
        if(failures!=0)throw new InvalidOperationException("See Redwater/routes.txt for "+failures+" failures.");
    }
    const string RedwaterRoot="02 Settlements/02 Redwater";
    [MenuItem(Menu+"Redwater/Review town")]
    static void ReviewRedwater(){
        CheckScene();
        ground=All<Terrain>().Single().terrainData;
        var town=GameObject.Find(RedwaterRoot).transform;
        string dir=Work+"Redwater/";
        Directory.CreateDirectory(dir);
        using var report=new StreamWriter(dir+"town.txt");
        var s=SceneManager.GetActiveScene();
        report.WriteLine($"{s.path} {s.rootCount} dirty={s.isDirty} {ground.size} height {ground.heightmapResolution} paint {ground.alphamapWidth} detail {ground.detailWidth} {string.Join(",",ground.terrainLayers.Select(t=>t.name))}");
        foreach(var t in All<Transform>()){
            var p=t.position;
            if(Abs(p.x-1060)>79 || Abs(p.z-1120)>72)continue;
            if(t.parent!=town && !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) &&
                !t.GetComponent<MonoBehaviour>() && !t.GetComponent<Light>() && !t.GetComponent<Collider>() && !t.GetComponent<Renderer>() && !t.name.StartsWith("Bend"))continue;
            if(PrefabUtility.IsPartOfPrefabInstance(t.gameObject)&&!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))continue;
            var b=BoundsOf(t.gameObject);
            if(t.name.Contains("Fence") || b.size.y>7 || t.name.Contains("Crank"))report.WriteLine($"Bounds {t.name} {b.min:F2} to {b.max:F2}");
            report.WriteLine($"{PathOf(t)} {p:F2} {t.eulerAngles.y:F1} sc {t.localScale.x:F2} box {b.size:F1} base {b.min.y-Ground(p.x,p.z).y:F2} col {t.GetComponentsInChildren<Collider>().Length}");
        }
        var go=EditorUtility.CreateGameObjectWithHideFlags("Town view",HideFlags.HideAndDontSave,typeof(Camera));
        var c=go.GetComponent<Camera>();
        c.enabled=false;c.nearClipPlane=.16f;c.farClipPlane=950;c.fieldOfView=58;
        void View(string name,float x,float z,float h,float yaw,float pitch=4){
            c.transform.SetPositionAndRotation(Ground(x,z)+Vector3.up*h,Quaternion.Euler(pitch,yaw,0));
            Shot(c,dir+name,1120,630);
        }
        try{
            View("duty",1040,1116,2.7f,205,13);
            View("wool",1075,1134,2.2f,39,10);
            View("kitchen",1043,1131,2.5f,-40,11);
            View("guild",1065,1104,3,189,5);
            View("western",1023,1118,3,-132);
            View("water",1075,1121,3.2f,-43,13);
            View("east",1117,1110,3.3f,-78);
            View("well",1087,1115,2.6f,-73);
            View("south",1053,1066,3,0);
            View("inn",1048,1118,3,-46);
            View("bank",1103,1117,3,-20);
            View("draw",1060,1117,3,28);
            View("trade",1071,1121,3,44);
            View("yard",1097,1114,3,-142);
            View("lodge",1006,1113,3,-51);
            View("pass",1036,1183,4,161,7);
            View("canyon",985,1110,4,92);
            View("oathroad",1138,1088,4,-47);
            View("verge",1101,1177,15,-143,15);
            View("west",1011,1115,3.5f,83);
            View("north",1063,1170,4,183);
            View("court",1041,1124,3,106);
            View("smith",1060,1121,2.5f,240);
            View("ridge",1105,1066,29,-39,25);
            c.orthographic=true;c.orthographicSize=57;
            View("plan",1060,1120,145,0,90);
        }finally{UnityEngine.Object.DestroyImmediate(go);}
    }
}
}
