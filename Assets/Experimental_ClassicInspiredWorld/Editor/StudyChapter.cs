using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using RPGClone.Characters;
using RPGClone.Enemies;
using RPGClone.Quests;

namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(Menu+"Measure chapter")]
    static void MeasureChapter(){
        CheckScene();
        Directory.CreateDirectory(Work);
        Physics.SyncTransforms();
        ground=All<Terrain>().Single().terrainData;
        var npcs=All<MMOStandardNpcIdentity>().Cast<Component>().Concat(All<MMOQuestWorldInteractable>()).ToArray();
        var mobs=All<MMOEnemyController>().ToArray();
        using var report=new StreamWriter(Work+"walk.tsv");
        report.WriteLine("Location\tX\tZ\tFrom spawn (m)\tNav offset (m)\tNearest foe (m)\tObstruction");
        var origin=Ground(2070,445);
        var path=new NavMeshPath();
        float Walk(Vector3 a,Vector3 b){
            if(!NavMesh.SamplePosition(a,out var start,2,NavMesh.AllAreas)||!NavMesh.SamplePosition(b,out var end,2,NavMesh.AllAreas)
                ||!NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)return -1;
            float length=0;var corners=path.corners;
            for(int i=1;i<corners.Length;i++)length+=Vector3.Distance(corners[i-1],corners[i]);
            return length;
        }
        var hostile=mobs.Where(e=>e.Definition.name.EndsWith("_Aggressive")).ToArray();
        foreach(var actor in npcs.Concat(mobs)){
            var pos=actor.transform.position;var p=actor is MMOStandardNpcIdentity ? pos : Ground(pos.x,pos.z);
            float near=hostile.Where(e=>e!=actor).Min(e=>Vector3.Distance(e.transform.position,p));
            var hits=Physics.OverlapCapsule(p+Vector3.up*.66f,p+Vector3.up*1.7f,.58f,~0,QueryTriggerInteraction.Ignore)
                .Where(c=>!(c is TerrainCollider)&&!c.GetComponentInParent<MMOEnemyController>()&&!c.transform.IsChildOf(actor.transform));
            var offset=NavMesh.SamplePosition(p,out var hit,3,NavMesh.AllAreas)?hit.distance:99;
            report.WriteLine(FormattableString.Invariant($"{actor.name}\t{p.x:F1}\t{p.z:F1}\t{Walk(origin,p):F1}\t{offset:F2}\t{near:F1}\t")+string.Join(",",hits.Select(c=>c.name)));
        }
        var mill=npcs.Where(t=>t.name.StartsWith("Windmill Repair Line")).OrderBy(t=>t.name).ToList();
        mill.Insert(0,npcs.Single(t=>t.name.EndsWith("Millwright")));mill.Add(mill[0]);
        using var legs=new StreamWriter(Work+"circuit.txt");
        for(int i=1;i<mill.Count;i++)legs.WriteLine($"{mill[i-1].name} to {mill[i].name}  {Walk(mill[i-1].transform.position,mill[i].transform.position):F0} m");
    }
}
}
