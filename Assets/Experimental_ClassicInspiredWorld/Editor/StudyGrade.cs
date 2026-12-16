using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(Menu+"Grade cave approaches")]
    static void Grade(){
        CheckScene();var t=All<Terrain>().Single();ground=t.terrainData;
        if(AssetDatabase.GetAssetPath(ground)!=Folder+"Highland.asset")throw new Exception("Wrong land");
        using var w=new StreamWriter(Work+"paint-test.txt");
        var m=t.materialTemplate;
        w.WriteLine($"{m} {m.shader.name} {ground.alphamapLayers} layers, {ground.alphamapWidth} wide, map {m.GetTexture("_StudyMap")}");
        void Inspect(){
            var tex=ground.alphamapTextures[0];
            w.WriteLine($"line {tex.GetPixel(1380,336)} land {tex.GetPixel(1300,500)} "+tex.format);
        }
        Inspect();
        var a=new float[2048,2048,4];
        Buffer.BlockCopy(File.ReadAllBytes(Work+"paint"),0,a,0,a.Length*4);
        ground.SetAlphamaps(0,0,a);ground.SetBaseMapDirty();
        var texture=ground.alphamapTextures[0];texture.Apply(true);
        EditorUtility.SetDirty(texture);EditorUtility.SetDirty(ground);AssetDatabase.SaveAssetIfDirty(ground);
        Inspect();
        m.SetTexture("_StudyMap",texture);EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);t.Flush();
        var vent=All<Transform>().First(x=>x.name=="Smoldering Vent 3");
        vent.position=Ground(423,1328)+Vector3.up*.14f;
        var tree=All<Transform>().FirstOrDefault(x=>x.name=="Trunk"&&Vector3.Distance(x.position,Ground(2475.9f,720.98f))<2);
        if(tree){
            tree.parent.position+=Ground(2458,746)-tree.position;Record(tree.parent.gameObject);
        }
        var anchor=All<Transform>().First(x=>x.name=="Bend 2"&&x.parent.name=="13 Ledger cut");
        anchor.position=Ground(1317,2668);
        foreach(var r in All<Transform>().Where(x=>x.name.StartsWith("Meshy_AI_Spiked_Timber")&&x.parent.name=="Lookouts")){
            r.position-=Vector3.up*.55f;Record(r.gameObject);
        }
        var scene=SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene,Target);
    }
}
}
