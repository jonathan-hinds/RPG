using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using RPGClone.Enemies;
using RPGClone.Quests;
namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(Menu+"Place camp guards")]
    static void PlaceGuards(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        if(scene.isDirty)throw new InvalidOperationException("Review unsaved edits first.");
        ground=All<Terrain>().Single().terrainData;
        var enemies=All<MMOEnemyController>().ToDictionary(e=>e.name);
        var objectives=All<MMOQuestWorldInteractable>().Select(q=>q.transform.position).ToArray();
        var rows=File.ReadAllLines(Folder+"Review/Encounters.tsv");
        if(enemies.Count!=rows.Length)throw new InvalidDataException("Check study roster.");
        Physics.SyncTransforms();
        var moves=new List<(Transform t, Vector3 p, float yaw, string path)>();
        Directory.CreateDirectory(Work);
        using var report=new StreamWriter(Work+"guards.txt");
        bool Clear(Vector3 p){
            if(!NavMesh.SamplePosition(p,out _,.65f,NavMesh.AllAreas)||ground.GetSteepness(p.x/ground.size.x,p.z/ground.size.z)>26)return false;
            if(objectives.Any(o=>(o-p).sqrMagnitude<3.5f*3.5f))return false;
            return !Physics.OverlapCapsule(p+Vector3.up*.85f,p+Vector3.up*2.1f,.8f,~0,QueryTriggerInteraction.Ignore)
                .Any(c=>!(c is TerrainCollider)&&!c.GetComponentInParent<MMOEnemyController>());
        }
        for(int i=0;i<rows.Length;i++){
            var a=rows[i].Split('\t');
            if(!a[0].StartsWith("06 Territories/")||!a[1].StartsWith("!"))throw new InvalidDataException(rows[i]);
            var key=a[1].Substring(1);
            var e=enemies[key+" "+(i+1).ToString("D3")];
            if(e.Definition.name!=key)throw new InvalidDataException(e.name);
            var goal=Ground(Num(a[2]),Num(a[3]));
            if(Vector3.Distance(e.transform.position,goal)<.1f && PathOf(e.transform.parent)==a[0])continue;
            var p=goal;
            for(int j=1;!Clear(p);j++){
                if(j>500)throw new InvalidOperationException("No clear post near "+goal+" for "+e.name);
                float r=.6f*Mathf.Sqrt(j);
                p=Ground(goal.x+r*Mathf.Cos(j*2.4f),goal.z+r*Mathf.Sin(j*2.4f));
            }
            if(p!=goal)report.WriteLine($"{e.name} {goal} adjusted to {p}");
            moves.Add((e.transform,p,Num(a[4]),a[0]));
            a[2]=p.x.ToString("F3",System.Globalization.CultureInfo.InvariantCulture);
            a[3]=p.z.ToString("F3",System.Globalization.CultureInfo.InvariantCulture);
            rows[i]=string.Join("\t",a);
        }
        groups.Clear();
        var root=scene.GetRootGameObjects().Single(g=>g.name=="06 Territories").transform;
        groups[root.name]=root;
        foreach(Transform child in root)groups[PathOf(child)]=child;
        var oldGroups=moves.Select(m=>m.t.parent).Distinct().ToArray();
        foreach(var m in moves){
            m.t.SetParent(Group(m.path),true);
            m.t.SetPositionAndRotation(m.p,Quaternion.Euler(0,m.yaw,0));
            Record(m.t.gameObject);
        }
        foreach(var g in oldGroups)if(g.childCount==0 && g.parent==root && g.GetComponents<Component>().Length==1)
            UnityEngine.Object.DestroyImmediate(g.gameObject);
        File.WriteAllLines(Work+"posts.tsv",rows);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Target))throw new IOException("Cannot save study.");
        report.WriteLine($"Placed {moves.Count} of {rows.Length}. All moved posts clear of static collision, on navigation and away from interactions.");
    }
}
}
