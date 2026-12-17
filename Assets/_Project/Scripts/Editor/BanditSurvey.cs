using RPGClone.Characters;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Player;
using RPGClone.Quests;
using Object = UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Atlas
    {
        const string Camp = "11 Cinderhook Hollow";

        [MenuItem(Menu + "Cinderhook/Validate saved camp")]
        static void CheckCamp()
        {
            CheckScene();
            var scene=SceneManager.GetActiveScene();
            if(scene.isDirty)throw new System.InvalidOperationException("Review unsaved scene edits.");
            scene=EditorSceneManager.OpenScene(Target);
            Physics.SyncTransforms();
            var camp=GameObject.Find(Camp);
            using var log=new StreamWriter("Library/cinderhook.txt"){AutoFlush=true};
            log.WriteLine($"{scene.path} roots {scene.rootCount}, dirty {scene.isDirty}");
            ground=All<Terrain>().Single().terrainData;
            var all=All<MMOEnemyController>().ToArray();
            var enemies=camp.GetComponentsInChildren<MMOEnemyController>();
            var prior=all.Except(enemies).ToArray();
            var quests=All<MMOQuestWorldInteractable>().ToArray();
            log.WriteLine($"{enemies.Length} new, {prior.Length} prior, {all.Select(e=>e.SpawnId).Distinct().Count()} distinct spawns, {quests.Length} objectives");
            log.WriteLine($"Closest prior enemy {enemies.Min(e=>prior.Min(a=>Vector3.Distance(a.transform.position,e.transform.position))):F2}, nearest objective {enemies.Min(e=>quests.Min(a=>Vector3.Distance(a.transform.position,e.transform.position))):F2}");
            var path=new NavMeshPath();
            NavMesh.SamplePosition(Ground(2070,445),out var start,2,-1);
            void Probe(string label,Vector3 dest)
            {
                bool valid=NavMesh.SamplePosition(dest,out var end,1,-1) && NavMesh.CalculatePath(start.position,end.position,-1,path) && path.status==NavMeshPathStatus.PathComplete;
                float dist=valid ? path.corners.Zip(path.corners.Skip(1),Vector3.Distance).Sum() : -1;
                var cols=Physics.OverlapCapsule(dest+Vector3.up*.76f,dest+Vector3.up*1.64f,.36f,~0,QueryTriggerInteraction.Ignore)
                    .Where(c=>!(c is TerrainCollider)&&!c.GetComponentInParent<MMOEnemyController>());
                log.WriteLine($"{label} {dest:F2} route {dist:F1} offset {end.distance:F2} obstacles {string.Join(",",cols.Select(c=>c.name))}");
            }
            foreach(var e in enemies)
            {
                Probe(e.name,e.transform.position);
                var gear=e.GetComponent<MMOPlayerEquipmentVisuals>();
                var npc=e.GetComponent<MMONpcVisualAuthoring>();
                if(!npc.ChestArmor||!npc.Gloves||!npc.Pants||!npc.Boots||!gear.FindActiveEquipmentVisual(MMOEquipmentSlotType.MainHand))
                    log.WriteLine("Missing gear "+e.name);
            }
            foreach(var t in camp.GetComponentsInChildren<Transform>().Where(t=>t.name=="Ledger shelf"||t.name=="Strongbox"))
                Probe(t.name,t.position);
            foreach(var (x,y,z,dx,dz) in new[]{(2559f,73.4f,603f,0,-1),(2571.89f,79.1f,640.64f,1,0)})
            {
                float step=0,last=-1; int count=0;
                var hits=new System.Collections.Generic.HashSet<string>();
                for(int i=0;i<=60;i++)
                {
                    var p=new Vector3(x+dx*i*.1f,y+1.15f,z+dz*i*.1f);
                    var floor=Physics.RaycastAll(p,Vector3.down,2,~0,QueryTriggerInteraction.Ignore)
                        .Where(h=>h.normal.y>.68f && (h.collider is MeshCollider || h.collider is TerrainCollider))
                        .OrderBy(h=>h.distance).FirstOrDefault();
                    if(!floor.collider)continue;
                    if(last>=0)step=Mathf.Max(step,Mathf.Abs(last-floor.point.y));
                    last=floor.point.y;
                    count++;
                    foreach(var c in Physics.OverlapCapsule(floor.point+Vector3.up*.78f,floor.point+Vector3.up*1.64f,.36f,~0,QueryTriggerInteraction.Ignore))
                        if(!(c is TerrainCollider)&& !c.GetComponentInParent<MMOEnemyController>())hits.Add(c.name);
                }
                log.WriteLine($"Door {x} samples {count}/61 max step {step:F3} obstacles {string.Join(",",hits)}");
            }
            Debug.Log($"Surveyed {enemies.Length} bandits. See Library/cinderhook.txt.");
            EditorApplication.delayCall += RenderBandits;
        }

        [MenuItem(Menu + "Cinderhook/Render camp")]
        static void RenderBandits()
        {
            CheckScene();
            ground=All<Terrain>().Single().terrainData;
            var root=GameObject.Find(Camp);
            var guard=root.GetComponentsInChildren<MMOHumanBandit>().First(a=>a.name=="Cinderhook Outrunner 01");
            var renderers=guard.GetComponentsInChildren<Renderer>().Where(r=>r.enabled);
            File.WriteAllLines("Library/cinderhook-materials.txt",renderers.Select(r=>$"{r.name} {r.sharedMaterial?.name} {r.sharedMaterial?.shader?.name}"));
            var cameraObject=EditorUtility.CreateGameObjectWithHideFlags("Camp survey",HideFlags.HideAndDontSave,typeof(Camera));
            try
            {
                var c=cameraObject.GetComponent<Camera>();c.enabled=false;c.fieldOfView=56;
                void Render(string file, Vector3 pos,Vector3 target)
                {
                    c.transform.position=pos;c.transform.LookAt(target);
                    Shot(c,"Library/"+file,1200,720);
                }
                var p=guard.transform.position;
                Render("outrunner",p+guard.transform.forward*3.6f+Vector3.up*1.6f,p+Vector3.up*1.1f);
                Render("camp",new Vector3(2500,132,643),new Vector3(2555,74,623));
                Render("lodge",Ground(2545,631)+Vector3.up*5,Ground(2581,638)+Vector3.up*6);
                Render("stores",Ground(2549,613)+Vector3.up*3,Ground(2559,594)+Vector3.up*5);
            }
            finally {Object.DestroyImmediate(cameraObject);}
        }
    }
}
