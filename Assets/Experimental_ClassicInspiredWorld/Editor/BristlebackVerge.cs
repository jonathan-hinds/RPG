using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using RPGClone.Enemies;
using RPGClone.Quests;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    // Small finds in the verge. No gathering spaces between the actual sites.
    static readonly (int camp,string prop,int x,int z,int angle,float size)[] Traces={
        (0,"Drag",1847,619,54,.93f),(1,"Offcuts",1819,622,32,.87f),
        (1,"EmptyDrag",1759,596,74,.89f),(2,"Offcuts",1712,563,51,1.16f),
        (3,"EmptyDrag",702,1570,-31,.82f),(4,"Quills",687,1624,24,.65f),
        (5,"Offcuts",1540,2337,90,1),(8,"EmptyDrag",1368,2248,65,.9f),
        (6,"Drag",1404,2541,85,.84f),(9,"Offcuts",1274,2571,0,1.05f),
        (7,"Quills",1143,2553,61,.8f),
        (10,"Offcuts",2365,733,92,.82f),(12,"EmptyDrag",2421,679,43,.83f),
        (13,"Offcuts",2466,712,27,.97f)
    };
    static void CampVerge(Transform[] sites){
        var guards=All<MMOEnemyController>().Select(e=>e.transform.position)
            .Concat(All<MMOQuestWorldInteractable>().Select(q=>q.transform.position)).ToArray();
        Physics.SyncTransforms();
        Directory.CreateDirectory("Library/Bristlebacks");
        using var w=new StreamWriter("Library/Bristlebacks/Verge.txt");
        foreach(var t in Traces){
            Vector3 best=default;
            float score=float.MaxValue;
            Quaternion facing=default;
            var turn=Quaternion.Euler(0,t.angle,0);
            for(int z=-4;z<=4;z++)for(int x=-4;x<=4;x++){
                var p=Ground(t.x+x,t.z+z);
                float steep=ground.GetSteepness(p.x/3072,p.z/3072);
                if(steep>23||guards.Any(g=>(g-p).sqrMagnitude<81))continue;
                var normal=ground.GetInterpolatedNormal(p.x/3072,p.z/3072);
                var rot=t.prop=="Quills"?turn:Quaternion.FromToRotation(Vector3.up,normal)*turn;
                float high=0,low=0;
                if(t.prop!="Quills")foreach(int side in new[]{-1,1})foreach(int j in new[]{-2,0,2}){
                    var q=p+rot*new Vector3(.89f*side,0,j)*(t.prop=="Offcuts"?.58f:1)*t.size;
                    float gap=q.y-Ground(q.x,q.z).y;
                    high=Max(high,gap);low=Min(low,gap);
                }
                float quality=Sqrt(x*x+z*z)+steep*.19f+45*(high-low);
                if(quality>=score||high-low>.38f)continue;
                var hits=Physics.OverlapSphere(p+Vector3.up,2.65f,-1,QueryTriggerInteraction.Ignore);
                if(hits.Any(c=>!(c is TerrainCollider)))continue;
                best=p-Vector3.up*(high+.052f);score=quality;facing=rot;
            }
            if(score==float.MaxValue){w.WriteLine($"Skipped {t.prop} {t.x} {t.z}");continue;}
            var piece=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CampArt+t.prop+".prefab"),
                sites[t.camp].Find(Dressed));
            piece.transform.SetPositionAndRotation(best,facing);piece.transform.localScale=Vector3.one*t.size;
            Record(piece);
            w.WriteLine($"{Camps[t.camp].name} {t.prop} {best:F2}, nearest home or interaction {guards.Min(g=>Vector3.Distance(g,best)):F1} m");
        }
    }
    // Cut out the actual sleeping floors after painting the sheltered banks.
    static void BedFloors(Transform[] sites){
        float cell=ground.size.x/ground.detailWidth;
        foreach(var site in sites)foreach(Transform t in site.Find(Dressed)){
            if(t.name is not ("Lair" or "LeanTo"))continue;
            int x0=FloorToInt(t.position.x/cell)-4,z0=FloorToInt(t.position.z/cell)-4;
            for(int k=0;k<3;k++){
                var map=ground.GetDetailLayer(x0,z0,9,9,k);
                for(int z=0;z<9;z++)for(int x=0;x<9;x++){
                    var p=t.InverseTransformPoint(new Vector3((x+x0+.5f)*cell,t.position.y,(z+z0+.5f)*cell));
                    if(Abs(p.x)<4.16f&&Abs(p.z)<4.32f)map[z,x]=0;
                }
                ground.SetDetailLayer(x0,z0,k,map);
            }
        }
        EditorUtility.SetDirty(ground);
    }
}}

