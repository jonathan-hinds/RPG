using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using RPGClone.Characters;
using RPGClone.Crafting;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Quests;
using RPGClone.Trainers;
using RPGClone.Vendors;
using Object = UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        static void Existing()
        {
            var root=GameObject.Find(District).transform;
            town=root.Find("Town");
            field=root.Find("Expeditions");
            homes=root.Find("Homes");
        }
        public static void Review()
        {
            var scene=Start();
            Existing();
            using var f=new StreamWriter(Work+"review.txt");
            foreach(var t in All<Transform>().Where(t=>Mathf.Abs(t.position.x-1960)<110&&Mathf.Abs(t.position.z-2310)<110
                &&(t.name.Contains("Canopy")||t.name.Contains("Tent")||t.name.Contains("shelter")||t.name.Contains("Draper"))))
                f.WriteLine($"{t.parent.name}/{t.name} {t.position} {t.eulerAngles} {t.gameObject.activeInHierarchy}");
            void Check(string title,Vector3 p,float radius)
            {
                if(!NavMesh.SamplePosition(p,out var hit,radius,NavMesh.AllAreas))f.WriteLine($"nav {title} {p}");
                foreach(var collider in Physics.OverlapCapsule(p+Vector3.up*.55f,p+Vector3.up*1.62f,.37f,~0,QueryTriggerInteraction.Ignore))
                    if(!collider.GetComponentInParent<MMOQuestWorldInteractable>()&&!(collider is TerrainCollider)&&!collider.GetComponentInParent<MMOEnemyController>()&&
                       !collider.GetComponentInParent<MMOQuestNpc>()&&!collider.GetComponentInParent<MMOClassTrainerNpc>()&&!collider.GetComponentInParent<MMOVendorNpc>())
                        f.WriteLine($"hit {title} {p}: {collider.transform.parent?.name}/{collider.name}");
            }
            foreach(var trainer in MMOHighlandPatrols.SailwatchTrainers())Check(trainer.person.Name,Ground(trainer.site.x,trainer.site.z),1);
            Check("Nima",Ground(1932,2336),1);
            Check("Mail",Ground(1936,2338),1);
            foreach(var e in homes.GetComponentsInChildren<MMOEnemyController>())Check(e.name,e.transform.position,.85f);
            foreach(var t in town.parent.GetComponentsInChildren<MonoBehaviour>().Where(t=>t is MMOQuestWorldInteractable or MMOQuestNpc or MMOClassTrainerNpc or MMOVendorNpc))
                Check(t.name,t.transform.position,1.8f);
            var path=new NavMeshPath();
            void PathBetween(string name,Vector3 start,Vector3 end)
            {
                if(!NavMesh.SamplePosition(start,out var a,3,NavMesh.AllAreas)||!NavMesh.SamplePosition(end,out var b,2,NavMesh.AllAreas)
                    || !NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)
                    f.WriteLine("path failed "+name);
                else f.WriteLine("connected "+name+" "+path.corners.Length+" corners");
            }
            PathBetween("loft",Ground(452,2515),field.Find("Sorting loft accounts").position);
            PathBetween("vault",Ground(1323,2558),field.Find("Inner Vault peg").position);
            PathBetween("north",Ground(1950,2379),Ground(1947,2432));
            PathBetween("south",Ground(1930,2270),Ground(1910,2230));
            PathBetween("west",Ground(1907,2320),Ground(1821,2340));
            PathBetween("east",Ground(2010,2322),Ground(2075,2333));
            var square=Ground(1951,2315);
            PathBetween("millers' lane",square,Ground(1893,2381));
            PathBetween("sail loft",square,Ground(2031,2346));
            PathBetween("bank",square,Ground(1932,2336));
            PathBetween("post",square,Ground(1936,2338));
            foreach(var trainer in MMOHighlandPatrols.SailwatchTrainers())
                PathBetween(trainer.person.Name,square,Ground(trainer.site.x,trainer.site.z));
            foreach(var npc in town.GetComponentsInChildren<MonoBehaviour>()
                .Where(n=>n is MMOQuestNpc or MMOClassTrainerNpc or MMOVendorNpc))
                PathBetween(npc.name,square,npc.transform.position);
            foreach(var watch in town.Cast<Transform>().SelectMany(ward=>ward.Cast<Transform>()).Where(t=>t.name=="North Watch"))
                PathBetween(watch.parent.name+" stair landing "+watch.position,square,
                    watch.TransformPoint(new Vector3(1.65f,6.49f,-2.65f)));
            Atlas.VerifyStarterCover(terrain);
            var verges=town.Find(Banks+"/Sheltered verges");
            if (verges)
            {
                CheckBuildingAccess();
                f.WriteLine("House scales, collision, thresholds and approaches passed");
                var original=GameObject.Find("03 Sailwatch/scenictree_Optimized").transform;
                foreach(Transform tree in verges)
                {
                    var trunk=tree.Find("Trunk").position;
                    if(tree.lossyScale!=original.lossyScale || AbsGap(trunk)>.05f)
                        f.WriteLine($"Check tree at {trunk}, scale {tree.lossyScale}");
                }
                float AbsGap(Vector3 p)=>Mathf.Abs(p.y-Ground(p.x,p.z).y);
                foreach(var t in town.GetComponentsInChildren<Transform>().Where(t=>t.name=="DrapersRoof"))
                foreach(int i in new[]{-1,1})
                foreach(int j in new[]{-1,1})
                {
                    var p=t.TransformPoint(new Vector3(i*4.58f,0,j*3.78f));
                    if(AbsGap(p)>.12f) f.WriteLine($"Check canopy foot at {p}, gap {AbsGap(p):F2}");
                }
                foreach(var npc in town.Cast<Transform>().Where(t=>t.GetComponent<MonoBehaviour>()))
                    if(AbsGap(npc.position)>.05f) f.WriteLine($"Check footing for {npc.name}");
            }
            var tower=field.Find("The second payroll").Cast<Transform>().Single(t=>t.name=="North Watch");
            var approach=tower.TransformPoint(new Vector3(-1.65f,0,-8));
            for(int flight=0;flight<2;flight++)
            for(int k=0;k<=10;k++)
            {
                var p=tower.TransformPoint(new Vector3(flight==0?-1.65f:1.65f,flight*3.24f+.324f*k,
                    (flight==0?1:-1)*(-2.65f+.53f*k)));
                if(!NavMesh.SamplePosition(p,out var h,.85f,NavMesh.AllAreas))f.WriteLine("Off stair "+p);
                else if(NavMesh.SamplePosition(approach,out var origin,1,NavMesh.AllAreas)){
                    NavMesh.CalculatePath(origin.position,h.position,NavMesh.AllAreas,path);
                    if(path.status!=NavMeshPathStatus.PathComplete)
                        f.WriteLine($"Stair {flight}/{k} {path.status} at {path.corners.LastOrDefault()} toward {h.position}");
                }
            }
            foreach(var o in field.GetComponentsInChildren<MMOQuestWorldInteractable>())
            {
                var c=o.GetComponent<BoxCollider>();
                bool hit=false;
                for(int i=0;i<24&&!hit;i++){
                    var at=o.transform.position+Quaternion.Euler(0,15*i,0)*Vector3.forward*3.8f;
                    if(!NavMesh.SamplePosition(at,out var h,1.1f,NavMesh.AllAreas))continue;
                    var eye=h.position+Vector3.up*1.6f;
                    hit=Physics.Raycast(eye,c.bounds.center-eye,out var ray,6,~0,QueryTriggerInteraction.Collide)
                        &&ray.collider.GetComponentInParent<MMOQuestWorldInteractable>()==o;
                }
                if(!hit)f.WriteLine("Unreachable click "+o.name);
            }
            try { new RPGClone.EditorTools.MMODedicatedSceneProcessor().OnProcessScene(scene,null);f.WriteLine("Build checks passed"); }
            catch(Exception ex){f.WriteLine(ex);}
            try { RPGClone.EditorTests.MMOHighlandPatrolTests.CheckRoutes();f.WriteLine("Routes OK");}
            catch(Exception ex){f.WriteLine(ex.Message);}
        }
        public static void Photos()
        {
            Start();
            float original=QualitySettings.lodBias;
            try{
                QualitySettings.lodBias=8;
                Shot("market",1945,2327,20,322,35);
                Shot("arrival",1930,2258,12,27,31);
                Shot("village",1950,2310,62,0,171,110);
                Shot("breach",454,2526,14,331,29);
                Shot("row",1898,2376,17,93,42);
            }finally{QualitySettings.lodBias=original;}
        }
    }
}
