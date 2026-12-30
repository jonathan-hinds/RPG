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
    [MenuItem("Tools/Classic Study/Furnace/Fit terraces")]
    static void FinishTerraces(){
        CheckScene();var s=SceneManager.GetActiveScene();var root=KilnTown();
        var land=All<Terrain>().Single();ground=land.terrainData;
        if(s.isDirty||root.Find("08 Footings"))throw new InvalidOperationException("Expects unmodified first cut");
        var group=new GameObject("08 Footings").transform;group.SetParent(root,false);
        // Recut the drying floor where the north bank grades back to water.
        const int x0=320,z0=906,n=34,m=30;
        var heights=ground.GetHeights(x0,z0,n,m);
        for(int j=0;j<m;j++)for(int i=0;i<n;i++){
            float d=new Vector2((x0+i)*1.5f-505,(z0+j)*1.5f-1382).magnitude;
            heights[j,i]=Lerp(70/400f,heights[j,i],Falloff(10,19,d));
        }
        ground.SetHeights(x0,z0,heights);land.Flush();
        Transform Add(string k,float x,float z,float yaw,float scale=1,float? y=null){
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Kilns+k+".prefab"));
            var t=g.transform;t.SetParent(group);t.SetPositionAndRotation(new Vector3(x,y??Ground(x,z).y,z),Quaternion.Euler(0,yaw,0));
            t.localScale=scale*Vector3.one;Record(g);return t;
        }
        void Move(Transform t,float x,float z,float? yaw=null){
            t.position=Ground(x,z);if(yaw.HasValue)t.rotation=Quaternion.Euler(0,yaw.Value,0);Record(t.gameObject);
        }
        foreach(var lod in root.GetComponentsInChildren<LODGroup>().ToArray()){
            var t=lod.transform;var p=t.position;
            if(t.name=="QuenchSpan"){t.position=new Vector3(471,p.z<1336?64.14f:71.14f,p.z);Record(t.gameObject);}
            if(t.name=="Stavewall"&&p.x==508)Move(t,513,1256,-53);
            if(t.name=="Stavewall"&&p.x==536)Move(t,541,1286,-34);
            if(new Vector2(p.x-505,p.z-1382).magnitude<16)Move(t,p.x,p.z);
        }
        var ledge=All<Transform>().Single(t=>t.name=="Weathered shelf"&&Abs(t.position.x-542)<.1f&&Abs(t.position.z-1296)<.1f);
        ledge.localScale*=.68f;Move(ledge,554,1281);
        var pig=All<MMOEnemyController>().Single(e=>e.SpawnId.StartsWith("ee6de64b"));
        Move(pig.transform,568,1273);
        foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Fractured ochre")){
            if(t.position.x==447)Move(t,452,1345);
            if(t.position.x==403)Move(t,394,1403);
            if(t.position.x==452)if(t.position.z==1258)Move(t,451,1249);
        }
        void Fossil(string id,float x,float z,float yaw,float scale,float lift){
            string path=Directory.GetFiles("Assets/Misc/Bones/"+id,"*.fbx").Single().Replace('\\','/');
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var t=g.transform;t.SetParent(group,false);t.rotation=Quaternion.Euler(0,yaw,0)*t.rotation;t.localScale*=scale;
            t.position=Ground(x,z)+Vector3.up*lift;Record(g);
        }
        Fossil("BonesSkill",527.19f,1278.81f,135,.64f,7.89f);
        Fossil("BonesRibs",546,1350,28,.98f,-1.42f);
        Fossil("BonesSpine",397,1383,4,.67f,-1.49f);
        Fossil("BonesMisc",451,1293,-3,.56f,-.51f);
        Fossil("BonesMisc",494,1378,-91,.66f,-.51f);
        Fossil("BonesRibs",404,1271,53,1.08f,-1.07f);
        Add("MotherKiln",351,1327,132,.48f);
        Add("KilnFuel",355,1329,170,.78f);Add("SlipJars",361,1328,74,.83f);Add("MoldRack",366,1328,191);
        Add("RibLash",373,1312,63,.87f);Add("RibLash",385,1327,262,.72f);
        Add("KilnFuel",377,1315,90,.66f);
        Add("Breach",390,1376,35,.76f);Add("RibLash",398,1369,114,.93f);
        Add("Stavewall",393,1398,42,.87f);
        Add("Breach",453,1402,-46,.85f);
        Add("RibLash",550,1307,32,1.32f);Add("RibLash",518,1275,147,1.14f);
        Add("SlipJars",440,1333,32);Add("KilnFuel",539,1314,72);
        foreach(var l in root.GetComponentsInChildren<LODGroup>()){
            var t=l.transform;
            if(t.name=="QuenchSpan"){
                foreach(int side in new[]{-1,1}){
                    var p=t.TransformPoint(side*22.9f,0,0);
                    Add("Heelstones",p.x,p.z,side*90,1.15f,p.y-.125f);
                }
            }
            if(t.name=="Roundhouse"||t.name=="DryingCourt"||t.name=="MotherKiln"||t.name=="RibGate"){
                var p=t.TransformPoint(0,0,t.name=="RibGate"?1.23f:6.48f);
                Add("Heelstones",p.x,p.z,t.eulerAngles.y,t.name=="RibGate"?1.25f:.86f);
            }
        }
        SweepKilns(root);land.Flush();AssetDatabase.SaveAssetIfDirty(ground);
        EditorSceneManager.MarkSceneDirty(s);if(!EditorSceneManager.SaveScene(s))throw new IOException("Save failed");
        Bake();
    }
}}

