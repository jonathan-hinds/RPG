using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using RPGClone.Enemies;
using RPGClone.Quests;

namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(CampMenu+"Reopen and check")]
    static void CheckPickets(){
        CheckScene();
        if(SceneManager.GetActiveScene().isDirty)throw new System.InvalidOperationException("Save scene first.");
        EditorSceneManager.OpenScene(Target);
        CampRoutes();CampSurvey();
    }
    [MenuItem(CampMenu+"Check routes")]
    static void CampRoutes(){
        CheckScene();
        Physics.SyncTransforms();
        var land=All<Terrain>().Single();
        ground=land.terrainData;
        VerifyStarterCover(land);
        var s=SceneManager.GetActiveScene();
        var homes=All<MMOEnemyController>().Where(e=>e.name.StartsWith("Bristleback_")).OrderBy(e=>e.name).ToArray();
        var quests=All<MMOQuestWorldInteractable>().Where(q=>q.name.StartsWith("Bristleback")).OrderBy(q=>q.name).ToArray();
        string phase=CampGroup(0).Find(Dressed)?"After":"Before";
        Directory.CreateDirectory("Library/Bristlebacks");
        using var log=new StreamWriter("Library/Bristlebacks/"+phase+".txt");
        log.WriteLine($"Roots {s.rootCount}, dirty {s.isDirty}, missing prefabs {All<Transform>().Count(t=>PrefabUtility.IsPrefabAssetMissing(t.gameObject))}, homes {homes.Length}, quest objects {quests.Length}");
        var path=new NavMeshPath();
        bool Route(Vector3 start,Vector3 end,float tolerance=1.4f){
            return NavMesh.SamplePosition(start,out var a,2,-1)&&NavMesh.SamplePosition(end,out var b,tolerance,-1)
                &&NavMesh.CalculatePath(a.position,b.position,-1,path)&&path.status==NavMeshPathStatus.PathComplete;
        }
        var origin=Ground(2070,445);
        Vector3 Region(Vector3 p)=>p.z<1300?origin:p.z<2000?Ground(1060,1120):Ground(1947,2293);
        var highway=new[]{origin,Ground(1663,831),Ground(1060,1120),Ground(877,1573),Ground(1350,1927),Ground(1947,2293)};
        for(int j=1;j<highway.Length;j++)log.WriteLine($"Road leg {highway[j-1]:F1} to {highway[j]:F1} {Route(highway[j-1],highway[j],4)}");
        foreach(var e in homes){
            var p=e.transform.position;
            int free=0;
            for(int j=0;j<12;j++){
                var d=p+Quaternion.Euler(0,30*j,0)*Vector3.forward*e.Definition.RoamRadius;
                if(Route(p,Ground(d.x,d.z)))free++;
            }
            var obstacle=Physics.OverlapCapsule(p+Vector3.up*.74f,p+Vector3.up*1.65f,.6f,-1,QueryTriggerInteraction.Ignore)
                .FirstOrDefault(c=>!(c is TerrainCollider)&&!c.GetComponentInParent<MMOEnemyController>()&&!c.GetComponentInParent<MMOQuestWorldInteractable>());
            log.WriteLine($"{e.name} {e.SpawnId} {p:F3} route {Route(origin,p)} regional {Route(Region(p),p)} spoke ends {free}/12 obstruction {obstacle?.name??"clear"}");
        }
        foreach(var q in quests){
            var p=q.transform.position;
            log.WriteLine($"{q.name} {q.InstanceId} {p:F3} route {Route(origin,p,2)}");
        }
        for(int i=0;i<Camps.Length;i++){
            var p=CampPoint(i,0,i<10?8:0);
            log.WriteLine($"{Camps[i].name} {p:F2} route {Route(origin,p,2)} regional {Route(Region(p),p,2)}");
            if(!CampGroup(i).Find(Dressed))continue;
            foreach(Transform t in CampGroup(i).Find(Dressed)){
                if(t.name is "Lair" or "LeanTo"){
                    var entry=t.position-t.forward*4;
                    log.WriteLine($"  {t.name} {t.position:F2} court to bed {Route(p,t.position,.95f)} entry {Route(entry,t.position,.95f)}");
                }
            }
        }
    }
}}

