using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    // These are the three optimized prefab variants referenced by OrcishStarterValley.
    static readonly string[] ScenicGuids = {
        "5eaac89f51535d145a26e12828992508",
        "a82ec6fc43c58b14ca5476f952e72e45",
        "cfaef86f4913ddb4a9fd6ad5f416d23b"
    };
    static readonly Dictionary<int,Vector3> rootOffsets = new();

    // Model origins and lowest roots are offset from the trunk. Sample the bark at
    // the soil line once per model, before rotating each instance around its base.
    static Vector3 RootOffset(GameObject tree,int model){
        if(rootOffsets.TryGetValue(model,out var result))return result;
        var points=new List<Vector3>();
        foreach(var f in tree.GetComponentsInChildren<MeshFilter>()){
            if(!f.sharedMesh || !f.GetComponent<Renderer>().sharedMaterials.Any(m=>m && m.name.Contains("Bark")))continue;
            using var md=MeshUtility.AcquireReadOnlyMeshData(f.sharedMesh);
            using var verts=new Unity.Collections.NativeArray<Vector3>(md[0].vertexCount,Unity.Collections.Allocator.Temp);
            md[0].GetVertices(verts);
            foreach(var v in verts)points.Add(f.transform.TransformPoint(v));
        }
        var floor=points.Min(p=>p.y)+(model==37?18f:model==36?16.8f:11.2f);
        var ring=points.Where(p=>Mathf.Abs(p.y-floor)<3.5f).ToArray();
        if(ring.Length==0)ring=points.OrderBy(p=>Mathf.Abs(p.y-floor)).Take(12).ToArray();
        float Median(IEnumerable<float> values)=>values.OrderBy(a=>a).ElementAt(ring.Length/2);
        result=new Vector3(Median(ring.Select(p=>p.x)),floor,Median(ring.Select(p=>p.z)));
        rootOffsets[model]=result;
        return result;
    }

    internal static bool FullSizeScenic(Transform tree){
        var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(tree.gameObject);
        return ScenicGuids.Contains(AssetDatabase.AssetPathToGUID(path)) &&
            tree.localScale==Vector3.one && tree.lossyScale==Vector3.one;
    }

    internal static void PlantScenic(int model,Transform parent,Vector3 position,float yaw){
        var path=AssetDatabase.GUIDToAssetPath(ScenicGuids[model-36]);
        models[model]=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Plant(model,parent,position,Quaternion.Euler(0,yaw,0));
    }

    static void Plant(int model,Transform parent,Vector3 p,Quaternion rotation){
        if(model<36||model>38)throw new InvalidDataException("Expected a full-size Scenic Tree.");
        var prefab=models[model];
        if(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab))!=ScenicGuids[model-36])
            throw new InvalidDataException("Unexpected scenic prefab.");
        var tree=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
        if(!FullSizeScenic(tree.transform))throw new InvalidOperationException("Scenic trees require unit scale.");
        tree.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        var offset=RootOffset(tree,model);
        tree.transform.SetPositionAndRotation(p-rotation*offset,rotation);
        var trunk=new GameObject("Trunk");
        trunk.transform.position=p;
        trunk.transform.SetParent(tree.transform,true);
        var capsule=trunk.AddComponent<CapsuleCollider>();
        capsule.radius=model==37?2.9f:2.55f;
        capsule.height=16;capsule.center=Vector3.up*6;
        int layer=LayerMask.NameToLayer("TreeTrunk");
        if(layer>=0)trunk.layer=layer;
        Record(tree);
    }

    [MenuItem(Menu+"Apply scenic tree layout")]
    static void ApplyGroves(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        if(scene.isDirty)throw new InvalidOperationException("Review the scene's unsaved edits first.");
        ground=All<Terrain>().Single().terrainData;
        groups.Clear();rootOffsets.Clear();
        foreach(var t in All<Transform>().Where(t=>t.name!="Trunk"&&
            (t.root.name=="09 Groves"||t.root.name=="02 Settlements"||t.root.name=="07 Waysides")))
            groups.TryAdd(PathOf(t),t);
        var old=All<Transform>().Where(t=>t.name=="Trunk").Select(t=>t.parent.gameObject).ToArray();
        bool Known(GameObject g){
            var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g);
            return ScenicGuids.Contains(AssetDatabase.AssetPathToGUID(path))||
                path.StartsWith("Assets/_Project/Generated/Foliage/Prefabs/Orcish_Ember_Tree_");
        }
        if(old.Length==0 || !old.All(Known))throw new InvalidOperationException("Unexpected trunk parent.");
        for(int i=0;i<3;i++){
            var path=AssetDatabase.GUIDToAssetPath(ScenicGuids[i]);
            models[36+i]=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!models[36+i])throw new FileNotFoundException(path);
        }
        var rows=File.ReadAllLines(Folder+"Review/ScenicTrees.tsv");
        if(rows.Length==0)throw new InvalidDataException();
        foreach(var row in rows)Place(row);
        foreach(var g in old)Object.DestroyImmediate(g);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Target))throw new IOException("Failed to save the tree layout.");
    }
}
}
