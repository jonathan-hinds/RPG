using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using RPGClone.Enemies;

namespace ClassicStudy {
public static partial class Atlas {
    const string Folder="Assets/Experimental_ClassicInspiredWorld/", Work="Library/ClassicStudy/";
    const string Source="Assets/Scenes/OrcishStarterValley.unity", Target=Folder+"Experimental_ClassicInspiredWorld.unity";
    const string Menu="Tools/Classic Study/";
    static IEnumerable<T> All<T>() where T:Component => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true));
    static string PathOf(Transform t)=>t.parent ? PathOf(t.parent)+"/"+t.name : t.name;
    static Bounds BoundsOf(GameObject g){
        var r=g.GetComponentsInChildren<Renderer>(true).Where(x=>x is MeshRenderer || x is SkinnedMeshRenderer).ToArray();
        if(r.Length==0) return new Bounds(g.transform.position,Vector3.zero);
        var b=r[0].bounds;foreach(var m in r)b.Encapsulate(m.bounds);return b;
    }
    static IEnumerable<string> Models()=>AssetDatabase.GetAllAssetPaths().Where(p=>
        ((p.StartsWith("Assets/Misc/")||p.StartsWith("Assets/House/")||p.StartsWith("Assets/Buildings/")||p.StartsWith("Assets/TripoModels/")||p=="Assets/CAVE.fbx")&&p.EndsWith(".fbx"))||
        ((p.StartsWith("Assets/Scenic Trees/")||p.StartsWith("Assets/_Project/Generated/Foliage/"))&&p.EndsWith(".prefab"))).OrderBy(x=>x);
    [MenuItem(Menu+"Survey")]
    public static void Survey(){
        Directory.CreateDirectory(Work);
        using var w=new StreamWriter(Work+"survey.txt");
        var s=SceneManager.GetActiveScene();
        w.WriteLine($"{s.path} dirty={s.isDirty} roots={s.rootCount} scenes={SceneManager.sceneCount}");
        foreach(var t in All<Terrain>()){
            var d=t.terrainData;
            w.WriteLine($"{t.name} {t.transform.position} {d.size} {d.bounds} trees {d.treeInstanceCount} {string.Join(",",d.terrainLayers.Select(x=>x.name))} details {string.Join(",",d.detailPrototypes.Select(x=>x.prototype?x.prototype.name:"tex"))}");
        }
        foreach(var t in All<Transform>()){
            var e=t.GetComponent<MMOEnemyController>();
            if(t.parent==null || e || t.GetComponent<RPGClone.Quests.MMOQuestWorldInteractable>() || t.GetComponent<RPGClone.Characters.MMOStandardNpcIdentity>() || t.GetComponent<RPGClone.World.WorldRegionMarker>() || t.GetComponent<Unity.AI.Navigation.NavMeshSurface>() || t.name.Contains("CAVE") || t.GetComponent<CharacterController>())
                w.WriteLine($"{PathOf(t)} {t.position:F2} {t.localScale} {(e&&e.Definition?e.Definition.name:"")} {string.Join(",", t.GetComponents<Component>().Select(x=>x?x.GetType().Name:"MISSING"))}");
        }
        foreach(var g in All<MeshFilter>().Where(x=>x.sharedMesh).GroupBy(m=>m.sharedMesh)){
            var t=g.First().transform;var r=t.GetComponent<Renderer>();
            w.WriteLine($"mesh {g.Count()} {PathOf(t)} {AssetDatabase.GetAssetPath(g.Key)} {t.lossyScale} {(r?r.bounds.size:Vector3.zero)} {(r&&r.sharedMaterial?AssetDatabase.GetAssetPath(r.sharedMaterial):"-")}");
        }
        var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        try{
            int i=0;
            foreach(string p in Models()){
                var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p),preview);
                var mm=g.GetComponentsInChildren<MeshFilter>();
                w.WriteLine($"asset {i++} {p} {BoundsOf(g)} {g.transform.eulerAngles} mesh={mm.Sum(m=>m.sharedMesh?m.sharedMesh.vertexCount:0)} cols={g.GetComponentsInChildren<Collider>().Length} {string.Join(",",g.GetComponentsInChildren<Renderer>().Select(x=>x.sharedMaterial?x.sharedMaterial.name:"NONE").Distinct())}");
                Object.DestroyImmediate(g);
            }
        }finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);}
    }
}
}
