using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using RPGClone.Enemies;
namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(Menu+"Finish courtyards")]
    static void Finish(){
        CheckScene();
        var s=SceneManager.GetActiveScene();
        if(GameObject.Find("10 Watch roofs"))throw new Exception("Courtyards already dressed");
        var terrain=All<Terrain>().Single();ground=terrain.terrainData;
        var mat=terrain.materialTemplate;
        if(!AssetDatabase.GetAssetPath(mat).StartsWith(Folder))throw new Exception("Expected isolated soil");
        mat.SetTexture("_StudyMap",ground.alphamapTextures[0]);
        EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);
        var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach(var m in All<TextMesh>().Where(x=>x.name=="Quest Marker")){
            m.font=font;m.GetComponent<Renderer>().sharedMaterial=font.material;m.fontStyle=FontStyle.Bold;
            m.transform.localPosition=Vector3.up*2.88f;m.characterSize=.115f;
            m.color=new Color(1,.8f,.12f);m.transform.rotation=Quaternion.identity;
        }
        var paths=Models().Take(39).ToArray();groups.Clear();
        for(int i=0;i<39;i++)models[i]=AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
        void Prop(int key,float x,float z,float yaw=0,float size=1,float up=0,string part="Market"){
            var parent=Group("10 Watch roofs/"+part);
            var g=(GameObject)PrefabUtility.InstantiatePrefab(models[key],parent);
            var t=g.transform;t.localScale*=size;t.rotation=Quaternion.Euler(0,yaw,0)*t.rotation;t.position=Ground(x,z);
            var b=BoundsOf(g);t.position+=Ground(x,z)-b.center+Vector3.up*(b.extents.y+up-.065f);
            if(key>6)foreach(var f in g.GetComponentsInChildren<MeshFilter>())if(f.sharedMesh)f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            Record(g);
        }
        foreach(var f in All<MeshFilter>().Where(f=>f.name.StartsWith("CAVE")).ToArray()){
            f.transform.position-=Vector3.up*1.6f;Record(f.gameObject);
        }
        foreach(var t in All<Transform>().Where(t=>t.name.StartsWith("Meshy_AI_Ropebound_Timber_Plat")).ToArray()){
            var p=t.position;float size=t.localScale.x/models[10].transform.localScale.x;
            float yaw=(t.rotation*Quaternion.Inverse(models[10].transform.rotation)).eulerAngles.y;
            if(PathOf(t).Contains("Territories")&&p.x>1500)continue;
            Prop(11,p.x,p.z,yaw,.77f*size,3.91f*size,"Lookouts");
        }
        Prop(27,2052,459,14);Prop(27,2054,459,35);Prop(18,2051,458,15);Prop(24,2061,453);
        Prop(27,2079,462,22);Prop(27,2081,461,-6);Prop(18,2080,460);Prop(31,2079,464);
        Prop(27,2061,476,-14);Prop(18,2059,477);Prop(27,2061,476,-8,.8f,.95f);
        Prop(19,2057,468,21,1.2f);Prop(19,2052,470,21,1.2f);Prop(19,2083,468,-21,1.2f);
        Prop(27,1077,1117,12);Prop(27,1079,1116,1);Prop(18,1080,1118);Prop(30,1074,1114,-36);
        Prop(27,1041,1120,13);Prop(18,1043,1120);Prop(19,1033,1153,-6,1.3f);Prop(19,1039,1154,-6,1.3f);
        Prop(35,1944,2305,-52);Prop(18,1947,2306);Prop(27,1947,2308,-16);Prop(18,1946,2309);
        Prop(11,1959,2334,-10,1.27f);Prop(30,1958,2331,16);Prop(27,1962,2332);Prop(27,1961,2334);Prop(18,1956,2332);
        Prop(11,1977,2291,-40,1.1f);Prop(27,1974,2291,55);Prop(18,1975,2289);Prop(35,1975,2295,134);
        Prop(33,1943,2274,35,.85f);Prop(31,1946,2272);Prop(31,1940,2276);
        Prop(19,1944,2265,25,1.38f);Prop(19,1949,2262,25,1.38f);
        RenderSettings.ambientSkyColor=new Color(.57f,.65f,.81f);RenderSettings.ambientEquatorColor=new Color(.53f,.44f,.37f);
        RenderSettings.fogEndDistance=740;RenderSettings.fogStartDistance=80;

        EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s,Target);
    }
}
}
