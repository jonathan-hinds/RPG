using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using RPGClone.Characters;

namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(Menu+"Oathfire/Check court and capture views")]
    static void ReviewCourt(){
        CheckScene();
        ground=All<Terrain>().Single().terrainData;
        const string dir=Work+"Hub/";
        Directory.CreateDirectory(dir);
        DoorChecks();
        SurveyYards();
        Physics.SyncTransforms();
        using var log=new StreamWriter(dir+"access.txt");
        var path=new NavMeshPath();
        bool reached=NavMesh.SamplePosition(Ground(2070,445),out var start,1,NavMesh.AllAreas);
        void Service(string name,Vector3 p){
            var solids=Physics.OverlapCapsule(p+Vector3.up*.44f,p+Vector3.up*1.54f,.41f,~0,QueryTriggerInteraction.Ignore)
                .Where(c=>!(c is TerrainCollider) && !c.GetComponentInParent<MMOStandardNpcIdentity>());
            bool ok=reached && NavMesh.SamplePosition(p,out var hit,1.25f,NavMesh.AllAreas)
                && NavMesh.CalculatePath(start.position,hit.position,NavMesh.AllAreas,path)
                && path.status==NavMeshPathStatus.PathComplete;
            log.WriteLine($"{name} {p:F2} path {ok}, obstructions [{string.Join(", ",solids.Select(c=>c.name))}]");
        }
        foreach(var npc in All<MMOStandardNpcIdentity>().Where(n=>n.transform.position.z<490 && n.transform.position.z>400 && Mathf.Abs(n.transform.position.x-2070)<55))
            Service(npc.name,npc.transform.position);
        var post=MMOPatrolWorld.OathfireMailboxLocation;
        Service("Mailbox approach",Ground(post.x-1.4f,post.z));
        foreach(var v in new[]{ MMOPatrolWorld.OathfireBankerLocation,
                MMOPatrolWorld.OathfireHerbalistLocation,MMOPatrolWorld.OathfireEnchanterLocation,
                MMOPatrolWorld.OathfireAlchemistLocation,MMOPatrolWorld.OathfireCookLocation,
                MMOPatrolWorld.OathfireTailorLocation,MMOPatrolWorld.OathfireSkinnerLocation,
                MMOPatrolWorld.OathfireLeatherworkerLocation })
            Service("Service",Ground(v.x,v.z));
        foreach(var id in new[]{"quartermaster_grakka","oathfire_weapon_merchant","blacksmith_durgan","tailor_velara","huntsman_roka"}){
            var p=MMOPatrolWorld.VendorSite(id);
            Service(id,MMOPatrolWorld.TradePosition(All<Terrain>().Single(),p));
        }
        var group=GameObject.Find(CourtRoot+"/"+CourtGroup);
        foreach(var r in group.GetComponentsInChildren<Renderer>()){
            if(r.sharedMaterials.Any(m=>!m||!m.shader||!m.shader.isSupported))log.WriteLine("Missing material "+r.name);
            if(r.name.Contains("light")||r.name=="Lantern")log.WriteLine($"{r.name} {r.bounds}");
        }
        var go=EditorUtility.CreateGameObjectWithHideFlags("Survey lens",HideFlags.HideAndDontSave,typeof(Camera));
        var c=go.GetComponent<Camera>();c.enabled=false;c.farClipPlane=850;c.nearClipPlane=.15f;c.fieldOfView=57;
        try{
            void ViewHub(string name,float x,float z,float y,float yaw,float pitch){
                c.transform.SetPositionAndRotation(new Vector3(x,49.4f+y,z),Quaternion.Euler(pitch,yaw,0));
                Shot(c,dir+name,1600,900);
            }
            ViewHub("arrival",2070,437,4,0,10);
            ViewHub("council",2076,468,3.3f,98,1);
            ViewHub("west",2061,449,3.2f,-56,1);
            ViewHub("south",2060,443,3.2f,157,4);
            ViewHub("east",2087,447,3.7f,132,6);
            ViewHub("return",2068,491,4,179,7);
            ViewHub("bird",2092,375,61,-18,39);
            ViewHub("centre",2088,436,4,-46,8);
            ViewHub("roster",2087,465,2.5f,103,-7);
            ViewHub("gates",2070,464,3,1,2);
            ViewHub("cloth",2047,454,2.9f,-57,-13);
            ViewHub("school",2070,429,2.6f,180,-7);
            ViewHub("market",2075,471,6,-143,11);
            ViewHub("well",2047,441,2.8f,113,2);
            ViewHub("back",2120,487,4,219,-3);
            foreach(int i in new[]{31,32,33,34,35,36}){
                var a=Stops[i]; ViewHub(a.name,a.x,a.z,a.height,a.yaw,a.pitch);
            }
            c.orthographic=true;c.orthographicSize=53;
            c.transform.SetPositionAndRotation(new Vector3(2070,170,449),Quaternion.Euler(90,0,0));
            Shot(c,dir+"plan",1560,1200);
        }finally{Object.DestroyImmediate(go);}
    }
}}

