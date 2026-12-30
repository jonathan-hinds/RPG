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
    [MenuItem("Tools/Classic Study/Furnace/Survey")]
    static void SurveyKilns(){
        CheckScene();ground=All<Terrain>().Single().terrainData;
        using var w=new StreamWriter("Library/Furnace/site.txt");
        w.WriteLine("dirty "+SceneManager.GetActiveScene().isDirty+" "+Work);
        foreach(var a in All<CharacterController>().Take(3)) w.WriteLine(a.name+" "+a.height+" "+a.radius+" "+a.stepOffset);
        foreach(var c in All<Camera>()) w.WriteLine(c.name+" "+string.Join(",",c.GetComponents<Component>().Select(q=>q.GetType().Name)));
        foreach(var t in All<Transform>()){
            var p=t.position;
            if(p.x<300||p.x>570||p.z<1190||p.z>1470)continue;
            var m=t.GetComponent<MMOEnemyController>();
            if(m){var a=m.GetComponent<NavMeshAgent>();w.WriteLine($"HOME {p} {m.Definition.name} {m.SpawnId} {a.height}x{a.radius} {PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(m)}");}
            if(!t.parent || t.parent.position==Vector3.zero || t.name=="Trunk" || t.GetComponent<MMOQuestWorldInteractable>())w.WriteLine($"{p} {t.parent?.name}/{t.name}");
        }
        for(int z=1460;z>=1200;z-=20){w.Write(z+" ");for(int x=320;x<=560;x+=20)w.Write($"{Ground(x,z).y,5:F0}");w.WriteLine();}
    }
}}

