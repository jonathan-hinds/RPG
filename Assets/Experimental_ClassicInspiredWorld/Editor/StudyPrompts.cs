using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(Menu+"Inspect surfaces")]
    static void InspectSurfaces(){
        CheckScene();
        using var w=new System.IO.StreamWriter(Work+"surfaces.txt");
        var npc=All<Transform>().First(t=>t.name=="Quest Giver - Scout");
        foreach(var r in All<Renderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&(r is MeshRenderer||r is SkinnedMeshRenderer))){
            if(r.transform.IsChildOf(npc)||r.sharedMaterials.Length==0||r.sharedMaterials.Any(m=>!m||!m.shader||!m.shader.isSupported||m.shader.name.Contains("Error")))
                w.WriteLine(PathOf(r.transform)+" "+r.bounds+" "+string.Join(", ",r.sharedMaterials.Select(m=>m?m.name+" "+m.shader.name:"NULL")));
        }
        var go=EditorUtility.CreateGameObjectWithHideFlags("Study",HideFlags.HideAndDontSave,typeof(Camera));
        try{
            var c=go.GetComponent<Camera>();c.enabled=false;
            c.transform.position=npc.position+npc.forward*3+Vector3.up*1.6f;
            c.transform.LookAt(npc.position+Vector3.up*1.45f);Shot(c,Work+"npc",640,580);
        }finally{Object.DestroyImmediate(go);}
    }
    [MenuItem(Menu+"Clear serialized quest prompts")]
    static void ClearStale(){
        CheckScene();
        // Availability is computed by MMOQuestNpc at runtime from the actual character.
        foreach(var m in All<TextMesh>().Where(t=>t.name=="Quest Marker")){
            m.text="";m.gameObject.SetActive(false);
        }
        var scene=SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene,Target);
    }
}
}
