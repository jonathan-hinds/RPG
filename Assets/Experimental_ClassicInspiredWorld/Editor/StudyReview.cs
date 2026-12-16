using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using RPGClone.Enemies;
using RPGClone.Characters;
using RPGClone.Quests;
using Object=UnityEngine.Object;
namespace ClassicStudy {
public static partial class Atlas {
    static readonly (string name,float x,float z,float height,float yaw,float pitch)[] Stops={
        ("Oathfire",2070,436.92f,4.08f,0,16),
        ("Outer line",2070,480,3.2f,-8,4),
        ("Hide meadows",2182,520,4.4f,115,7),
        ("Raider spur",1801,611,3.7f,220,7),
        ("The pass",1650,832,4,335,5),
        ("Redwater",1093,1113,4,-70,5),
        ("Hunt",1170,1410,4,61,7),
        ("Furnace",450,1319,3.8f,270,4),
        ("Den",2473,720,3.9f,90,2),
        ("Western probes",691,1630,4,325,5),
        ("Sailwatch",1924,2266,4.4f,30,4),
        ("Market",1947,2293,3.6f,32,4),
        ("East mill",2144,2308,4,157,-9),
        ("Horn sentries",1147,2598,4,355,3),
        ("Vault",1316,2623,4.2f,4,2),
        ("Command cache",2524,720,3.4f,90,6),
        ("Breach",465,2497,5,292,5),
        ("Oathfire aerial",2098,370,73,-23,38),
        ("Sailwatch aerial",1900,2214,101,31,41),
        ("Hall",2084,470,3.6f,114,-8),
        ("West yard",2057,444,3.4f,-48,-6),
        ("Workshop",2069,446,3.2f,139,1),
        ("School",2061,443,3.2f,164,1),
        ("Rune mill",1840,453,4.5f,-37,-6),
        ("Pass mill",1980,675,4.6f,-52,-4),
        ("High mill",2159,721,4.4f,19,-10),
        ("Meadow mill",2336,487,5.4f,98,-17),
        ("Ash cut",1909,766,4.4f,-65,4),
        ("East pickets",2325,717,4.6f,49,4),
        ("Scout post",1988,703,3.7f,327,3),
        ("Outrider",2232,715,3.6f,60,3),
        ("Smithy patio",2095,444.5f,3.2f,162,6),
        ("Armoury interior",2112,440.6f,2.68f,211,9),
        ("Council interior",2100,463.4f,2.58f,115,6),
        ("Tailor interior",2037.4f,457.5f,2.45f,-58,5),
        ("School interior",2070.5f,415.7f,2.7f,177,7),
        ("Armoury door",2118,449.1f,4.15f,234,2),
        ("Garden",2087,447,3.2f,59,-4),
        ("East den grazing grounds",2314,604,2.2f,316,10),
        ("Redwater hunting grounds",1224,1466,2.3f,351,8),
        ("Sunscale near the pickets",1386,2207,2.2f,315,10),
        ("Oathfire Spring",2115,394,3.7f,181.6f,10),
        ("Copperstep Falls",1607,506,3.8f,-56.7f,-4),
        ("Reedmere",879,1252,3.6f,-114,8),
        ("Cloudbreak Falls",1700,1600,4,-35.1f,-9)
    };
    static void View(int i){
        CheckScene();var v=SceneView.lastActiveSceneView;var a=Stops[i];
        ground=All<Terrain>().Single().terrainData;
        var q=Quaternion.Euler(a.pitch,a.yaw,0);var p=Ground(a.x,a.z)+Vector3.up*a.height;
        v.sceneLighting=true;v.drawGizmos=false;v.sceneViewState.showFog=true;
        v.orthographic=false;v.LookAtDirect(p+q*Vector3.forward*15,q,7.5f);v.Repaint();
    }
    [MenuItem(Menu+"Tour")]
    static void Tour()=>EditorWindow.GetWindow<HighlandTour>(true,"Highlands | Edit Mode tour").Show();
    [MenuItem(Menu+"Go to start")]
    public static void StartView()=>View(0);
    public class HighlandTour:EditorWindow {
        Vector2 scroll;
        void OnGUI(){
            GUILayout.Label("RAZORCRAG   /   SCENE VIEW",EditorStyles.boldLabel);
            if(SceneManager.GetActiveScene().path!=Target||EditorApplication.isPlaying){
                EditorGUILayout.HelpBox("Open the experimental scene alone in Edit Mode.",MessageType.Info);return;
            }
            scroll=GUILayout.BeginScrollView(scroll);
            for(int i=0;i<Stops.Length;i++)if(GUILayout.Button($"{i+1:00}   {Stops[i].name}",GUILayout.Height(24)))View(i);
            GUILayout.EndScrollView();
        }
    }
    [MenuItem(Menu+"Capture")]
    static void Capture(){
        CheckScene();Directory.CreateDirectory(Work+"Views");ground=All<Terrain>().Single().terrainData;
        var go=EditorUtility.CreateGameObjectWithHideFlags("Study camera",HideFlags.HideAndDontSave,typeof(Camera));
        var c=go.GetComponent<Camera>();c.enabled=false;c.farClipPlane=1000;c.nearClipPlane=.15f;c.fieldOfView=57;
        var fog=RenderSettings.fog;
        try{
            int i=0;
            foreach(var a in Stops){
                c.transform.SetPositionAndRotation(Ground(a.x,a.z)+Vector3.up*a.height,Quaternion.Euler(a.pitch,a.yaw,0));
                // Images 20 and 21 are the overhead and portrait in the gallery.
                if (++i == 20) i = 22;
                Shot(c,Work+"Views/"+i.ToString("00")+" "+a.name,1600,900);
            }
            RenderSettings.fog=false;
            c.transform.SetPositionAndRotation(new Vector3(1536,1800,1536),Quaternion.Euler(90,0,0));
            c.orthographic=true;c.orthographicSize=1536;c.farClipPlane=2400;
            Shot(c,Work+"Views/20 Highlands",2048,2048);
        }finally{RenderSettings.fog=fog;Object.DestroyImmediate(go);}
    }
    [MenuItem(Menu+"Reopen and audit")]
    static void Audit(){
        CheckScene();
        if(SceneManager.GetActiveScene().isDirty)throw new Exception("Review unsaved changes before reopening.");
        var scene=EditorSceneManager.OpenScene(Target);CheckScene();
        Physics.SyncTransforms();
        ground=All<Terrain>().Single().terrainData;
        using var w=new StreamWriter(Work+"audit.txt");
        var all=All<Transform>().ToArray();
        var enemies=All<MMOEnemyController>().ToArray();
        var objs=All<MMOQuestWorldInteractable>().ToArray();
        var npc=All<MMOStandardNpcIdentity>().ToArray();
        w.WriteLine($"Scene {scene.path} roots {scene.rootCount}, transforms {all.Length}, terrain {ground.size}, tree instances {ground.treeInstanceCount}, tree GameObjects {all.Count(t=>t.name=="Trunk")}");
        w.WriteLine($"Creatures {enemies.Length}, unique IDs {enemies.Select(e=>e.SpawnId).Distinct().Count()}, NPCs {npc.Length}, world objects {objs.Length}, unique IDs {objs.Select(q=>q.InstanceId).Distinct().Count()}");
        foreach(var g in enemies.GroupBy(e=>e.Definition))w.WriteLine(g.Key.name+" "+g.Count());
        var trees=all.Where(t=>t.name=="Trunk").Select(t=>t.parent).ToArray();
        foreach(var group in trees.GroupBy(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)))
            w.WriteLine($"Tree model {group.Key} count {group.Count()}");
        w.WriteLine($"Unapproved tree models {trees.Count(t=>!ScenicGuids.Contains(AssetDatabase.AssetPathToGUID(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject))))}, non-unit root scales {trees.Count(t=>t.localScale!=Vector3.one)}");
        var misses=0;
        foreach(var t in all){
            if(PrefabUtility.IsPrefabAssetMissing(t.gameObject)||GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0){w.WriteLine("Broken "+PathOf(t));misses++;}
            foreach(var c in t.GetComponents<Component>()){
                if(!c||c is Transform)continue;
                using var so=new SerializedObject(c);var it=so.GetIterator();
                while(it.NextVisible(true))if(it.propertyType==SerializedPropertyType.ObjectReference&&it.objectReferenceValue==null&&it.objectReferenceInstanceIDValue!=0){
                    if(++misses<40)w.WriteLine("Missing "+PathOf(t)+" "+it.propertyPath);
                }
            }
        }
        w.WriteLine("Broken references "+misses);w.WriteLine("Road weight on centerline "+ground.alphamapTextures[0].GetPixel(1380,336)+" adjacent terrain "+ground.alphamapTextures[0].GetPixel(1300,500));
        var deps=AssetDatabase.GetDependencies(Target,true);
        w.WriteLine("Hut / old terrain / original scene dependencies "+string.Join(", ",deps.Where(p=>p.ToLowerInvariant().Contains("hut")||p==Source||p.Contains("Generated/Terrain/")&&p.EndsWith(".asset"))));
        var tc=All<TerrainCollider>().Single();w.WriteLine("Collider data match "+(tc.terrainData==ground));
        var origin=Ground(2070,445);
        var path=new NavMeshPath();
        bool Near(Vector3 p,out Vector3 v,float radius=2.5f){
            bool ok=NavMesh.SamplePosition(p,out var hit,radius,NavMesh.AllAreas);v=hit.position;return ok;
        }
        bool Linked(Vector3 a,Vector3 b){
            return Near(a,out var v)&&Near(b,out var u)&&NavMesh.CalculatePath(v,u,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
        }
        var network=all.Where(t=>t.name.StartsWith("Bend ")&&PathOf(t).StartsWith("01 Roads/")).Select(t=>t.position).ToList();
        var reached=new List<Vector3>{origin};
        for(int i=0;i<reached.Count;i++){
            var p=reached[i];
            for(int j=network.Count-1;j>=0;j--){
                if((network[j]-p).sqrMagnitude>320*320||!Linked(p,network[j]))continue;
                reached.Add(network[j]);network.RemoveAt(j);
            }
        }
        w.WriteLine($"Connected route anchors {reached.Count-1} isolated {network.Count}");
        foreach(var pt in network)w.WriteLine("Isolated "+pt);
        int total=0,ok=0,via=0;
        var verified=new List<Vector3>();
        var pending=new List<Component>();

        foreach(var c in enemies.Cast<Component>().Concat(objs).Concat(npc)){
            total++;var p=c.transform.position;
            if(Linked(origin,p)){ok++;verified.Add(p);}
            else if(reached.OrderBy(t=>(p-t).sqrMagnitude).Take(5).Any(v=>Linked(v,p))){via++;verified.Add(p);}
            else pending.Add(c);
            if(c is MMOEnemyController&&(!Near(p,out var v,1.1f)))w.WriteLine($"Check agent {c.name} {p}");
        }
        // A long detour around a ridge can exceed the pathfinder's single-query limits.
        // Only extend paths from positions already proven reachable, in the direction of travel.
        int legs=0;
        for(int i=0;i<verified.Count && pending.Count>0;i++){
            var from=verified[i];
            for(int j=pending.Count-1;j>=0;j--){
                var to=pending[j].transform.position;
                if((to-from).sqrMagnitude>250*250||!Linked(from,to))continue;
                verified.Add(to); pending.RemoveAt(j); legs++;
            }
        }
        foreach(var c in pending)w.WriteLine($"No spawn path {PathOf(c.transform)} {c.transform.position}");
        w.WriteLine($"Complete paths from player spawn {ok+via+legs}/{total} ({ok} single query, {via} via connected road anchors, {legs} via verified local paths)");
        foreach(var (x,z,dx,dz) in new[]{(2540,720,-1,0),(360,1320,1,0),(1320,2700,0,-1)}){
            float head=50;int clear=0;var p=Ground(x,z);
            for(int j=-6;j<=65;j++){
                var v=Ground(x+dx*j,z+dz*j)+Vector3.up*.12f;
                foreach(var hit in Physics.RaycastAll(v,Vector3.up,50).Where(h=>!h.collider.GetComponentInParent<MMOEnemyController>())){head=Mathf.Min(head,hit.distance);if(hit.distance<3)w.WriteLine($"Low roof {hit.collider.name} {v} {hit.distance}");}
                if(Near(v,out _,1.5f))clear++;else w.WriteLine("Cave sample not on mesh "+v);
            }
            w.WriteLine($"Chamber {x} {z} connected {Linked(p,Ground(x+dx*65,z+dz*65))} nav samples {clear}/72 min overhead {head:F1}");
        }
        int sampled=0,failed=0;
        foreach(var line in File.ReadLines(Folder+"Review/Centerlines.tsv")){
            var a=line.Split('\t');var p=Ground(Num(a[1]),Num(a[2]));sampled++;
            if(!Near(p,out _,1.5f)){failed++;w.WriteLine("Road gap "+line);}
        }
        w.WriteLine($"Road samples {sampled} gaps {failed}");
        w.WriteLine("Build list includes study "+EditorBuildSettings.scenes.Any(s=>s.path==Target));
        var alpha=ground.GetAlphamaps(0,0,ground.alphamapWidth,ground.alphamapHeight);
        double[] weights=new double[4];int holes=0;
        for(int z=0;z<alpha.GetLength(0);z++)for(int x=0;x<alpha.GetLength(1);x++){
            float sum=0;for(int k=0;k<4;k++){weights[k]+=alpha[z,x,k];sum+=alpha[z,x,k];}
            if(sum<.98f||sum>1.02f)holes++;
        }
        w.WriteLine("Surface coverage "+string.Join(", ",weights.Select((v,i)=>ground.terrainLayers[i].name+" "+(100*v/ground.alphamapWidth/ground.alphamapHeight).ToString("F2")+"%"))+" unnormalized texels "+holes);
        int solids=0,overlap=0;
        foreach(var target in npc.Cast<Component>().Concat(objs)){
            var p=target.transform.position+Vector3.up*.64f;
            foreach(var col in Physics.OverlapSphere(p,.32f,~0,QueryTriggerInteraction.Ignore)){
                if(col.transform.root==target.transform.root||col is TerrainCollider||col.GetComponentInParent<MMOEnemyController>())continue;
                w.WriteLine($"Inspect {target.name} near {col.name}");overlap++;
            }
        }
        foreach(var col in All<MeshCollider>())if(!col.sharedMesh)solids++;
        w.WriteLine($"Static overlaps at interaction centers {overlap}, empty mesh colliders {solids}");
        w.WriteLine("Audit finished");
    }
}
}
