using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace ClassicStudy {
public static partial class Sailwatch {
    [InitializeOnLoadMethod] static void ReviewWork(){EditorApplication.update+=RunWork;}
    static void RunWork(){
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(Work+"env.job"))return;
        string key=File.ReadAllText(Work+"env.job").Trim();
        File.Delete(Work+"env.job");
        try{
            var scene=Start();
            Existing();
            switch(key){
            case "outposts": SaveOutposts();break;
            case "campcheck": CheckOutposts();break;
            case "before": InspectTown(); Views("before");break;
            case "after": Views("after");break;
            case "refresh": AssetDatabase.Refresh();break;
            case "verify":
                scene=EditorSceneManager.OpenScene(ScenePath);
                if(scene.rootCount==0)throw new Exception("No roots");
                Review();break;
            case "bake":
                typeof(Atlas).GetMethod("Bake",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,null);break;
            case "paint":case "shape":case "refine":
                typeof(Sailwatch).GetMethod("Town"+key,System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,null);break;
            }
            File.WriteAllText(Work+key+".result",DateTime.Now+" roots="+scene.rootCount+" dirty="+scene.isDirty);
        }catch(Exception e){File.WriteAllText(Work+key+".result",e.ToString());}
    }
    static void Views(string folder){
        Directory.CreateDirectory(Work+folder);
        string s=folder+"/";
        float old=QualitySettings.lodBias;
        try{
            QualitySettings.lodBias=8;
            Shot(s+"market",1945,2327,20,322,35);
            Shot(s+"arrival",1930,2258,12,27,31);
            Shot(s+"village",1950,2310,62,0,171,110);
            Shot(s+"row",1898,2376,17,93,42);
            Shot(s+"well",1980,2336,13,41,18);
            Shot(s+"north",1947,2395,8,172,33);
            Shot(s+"street",1944,2325,6,327,17);
            Shot(s+"gate",1932,2256,6,26,17);
            Shot(s+"water",1968,2300,13,45,21);
            Shot(s+"west",1855,2340,9,106,31);
            Shot(s+"loft",2030,2326,8,266,32);
            Shot(s+"mills",1894,2387,8,322,14);
            Shot(s+"plan",1952,2323,90,0,170,115);
        } finally{QualitySettings.lodBias=old;}
    }
    static void InspectTown(){
        using var w=new StreamWriter(Work+"plots.txt");
        var data=terrain.terrainData;
        w.WriteLine($"{data.size} {data.heightmapScale} {data.detailWidth} {data.detailPrototypes.Length}");
        var old=GameObject.Find("03 Sailwatch").transform;
        foreach(var t in old.Cast<Transform>().Concat(town.Cast<Transform>().SelectMany(g=>g.Cast<Transform>())).Where(t=>t.gameObject.activeInHierarchy)){
            var b=BoundsOf(t);
            if(b.size.y<.3f||b.center.x>2070||b.center.x<1830)continue;
            w.WriteLine($"{t.name} {t.position:F2} {t.eulerAngles.y:F2} {b.center:F2} {b.size:F2}");
            if(b.size.y>7&&t.name!="Curtain")foreach(var c in t.GetComponentsInChildren<Collider>().Where(c=>c.bounds.min.y<105))w.WriteLine($"  {c.name} {c.bounds.center:F2} {c.bounds.size:F2}");
        }
        using var m=new BinaryWriter(File.Open(Work+"ground.bin",FileMode.Create));
        var a=data.GetAlphamaps(1200,1450,200,200);
        w.WriteLine("alpha "+data.alphamapWidth+" "+a.GetLength(2));
        foreach(float n in a)m.Write(n);
    }
}}
