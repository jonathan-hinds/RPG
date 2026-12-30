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
    static MMOQuestDefinition FurnaceQuest(int i)=>AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/Redwater/redwater_f"+i+".asset");
    static readonly (int x,int z)[] StalkerPosts={
        (356,1320),(500,1297),(439,1307),(433,1334),(402,1323),(379,1316),
        (527,1280),(489,1265),(532,1310),(500,1329),(533,1340),(511,1358),(533,1377),(502,1399),(478,1427),
        (451,1274),(417,1277),(442,1364),(412,1359),(439,1398),(409,1386),(385,1369)
    };
    static readonly string[] NewStalkerIds={
        "ba5dbf04c6d5440e9dd0173c05e04683",
        "a99c405f4b1a471184cbe4ed6b88db4d",
        "d706d0ad58bc49b0b5ebe91cb2a99cd4",
        "aae058f051cf4e2ab7e98e5deb550d01",
        "9d2efcb6dd8d42dca2d8bc52acbdd6ee",
        "9b2d0eeacb88431282613d1027c7c831",
        "072a133a43f04f5bbbec206a69260b4f",
        "da53d2b6ea3d45c2bf53917c01fdebed",
        "64c8512608bf46d18a0436283ce0673d",
        "fee847e3b2ca4d97bd0172b34cfe2c17",
        "45018a782d2841b59e492552ef3cd18e",
        "beb7fc5cd3954eeb83f46ba051222ae8",
        "e8243fce4fd34149976619cf70d52919",
        "3298e8be7fef4f2890c69eaf4fb8572c",
        "bb5ba818c74d43b4842a4ffb30543201",
        "ef62580f40b34c349e62fd3c5b1e2137",
    };
    static void StaffKilns(Transform root){
        // Original homes in StalkerPosts order. The installer uses these as placement and cloning sources only.
        string[] originals={
            "aa7d49e0ddd64fb098347d1243893ad0","f6ee9c3018d54119b35669c3a107cf0c",
            "25895c54adc64fe483b240253f1d17a6","1f049d48af3b444aa8be7d44afef9882",
            "1a06d2e750074a2f89971c9529657215","3de32e987e1346f5bac8d37160188812"
        };
        var all=All<MMOEnemyController>().ToDictionary(e=>e.SpawnId);
        var posts=originals.Select(id=>all[id]).ToList();
        for(int i=0;i<StalkerPosts.Length;i++){
            var p=StalkerPosts[i];
            if(i>=posts.Count){
                var mob=Object.Instantiate(posts[i>=17?4:1],root);
                mob.name="Furnace Stalker "+(i+1).ToString("00");
                var so=new SerializedObject(mob);
                so.FindProperty("stableSpawnId").stringValue=NewStalkerIds[i-6];
                so.ApplyModifiedPropertiesWithoutUndo();posts.Add(mob);
            }
            var t=posts[i].transform;t.position=Ground(p.x,p.z)+Vector3.up*.055f;
            t.rotation=Quaternion.Euler(0,i<6?94:i*137,0);Record(t.gameObject);
        }
        var molds=All<MMOQuestWorldInteractable>().Where(o=>o.WorldObjectId=="rw_lenses").ToDictionary(o=>o.InstanceId);
        var side=FurnaceQuest(3);
        foreach(var target in side.Objectives.SelectMany(o=>o.Targets)){
            var o=molds[target.instanceId];
            var p=o.name=="Outer mold"?Ground(506,1267):Ground(486,1439);
            o.transform.position=target.position=p+Vector3.up*.03f;Record(o.gameObject);
        }
        EditorUtility.SetDirty(side);AssetDatabase.SaveAssetIfDirty(side);
    }
    static void SetKilns(Transform site){
        Transform Area(string name){
            var t=new GameObject(name).transform;t.SetParent(site,false);return t;
        }
        Transform a=Area("01 Southern works");
        Transform Place(string key,float x,float z,float yaw=0,float scale=1,float? y=null){
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Kilns+key+".prefab"));
            var t=g.transform;t.SetParent(a,false);
            t.SetPositionAndRotation(new Vector3(x,y??Ground(x,z).y,z),Quaternion.Euler(0,yaw,0));
            t.localScale=Vector3.one*scale;Record(g);return t;
        }
        void House(float x,float z,float yaw,float scale=1,bool workshop=false){
            var t=Place(workshop?"DryingCourt":"Roundhouse",x,z,yaw,scale);
            void Inside(string k,float u,float v,float rot){
                var p=t.TransformPoint(u,0,v);Place(k,p.x,p.z,yaw+rot,scale);
            }
            Inside(workshop?"MoldRack":"SleepingHide",3.68f,.34f,90);
            Inside(workshop?"SlipJars":"SleepingHide",-3.72f,-.14f,-91);
            Inside("SlipJars",2.69f,-3.01f,44);
        }
        void Kiln(float x,float z,float yaw,float scale=1){
            var t=Place("MotherKiln",x,z,yaw,scale);
            foreach(int sign in new[]{-1,1}){
                var p=t.TransformPoint(sign*5.16f,0,3.04f);
                Place(sign>0?"KilnFuel":"SlipJars",p.x,p.z,yaw+sign*47,scale);
            }
        }
        void Rock(float x,float z,float w,float h,float d,float yaw){
            var g=new GameObject("Fractured ochre",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
            var t=g.transform;t.SetParent(a);t.SetPositionAndRotation(Ground(x,z)-Vector3.up*.31f,Quaternion.Euler(0,yaw,0));
            t.localScale=new Vector3(w,h,d);
            var mesh=mesas[(int)(x+z)%6];g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshCollider>().sharedMesh=mesh;
            g.GetComponent<MeshRenderer>().sharedMaterial=rock;
        }
        Place("RibGate",526,1280,135,1.1f);
        Place("Stavewall",515,1270,-44);Place("Stavewall",536,1291,-54);
        Place("Stavewall",543,1301,-57);Place("Breach",549,1312,-70);
        Place("Stavewall",508,1259,-69);Place("Breach",498,1252,-7);
        Place("RibLash",532,1279,132,.87f);
        House(506,1267,-10,1,true);House(533,1296,-63,.91f);
        Kiln(496,1278,73,.67f);
        Place("MoldRack",502,1277,10);Place("KilnFuel",490,1280,76,.83f);
        Rock(518,1258,9,8,5,47);Rock(551,1297,9,8,6,20);
        a=Area("02 Lower crossing");
        Place("QuenchSpan",471,1310,0,1,64.14f);
        Place("RibLash",495,1315,99);Place("RibLash",446,1305,79,.87f);
        Kiln(517,1321,153,1.32f);House(543,1322,-89,.95f);
        Place("Stavewall",512,1300,-25);Place("Breach",524,1330,-19);
        Place("Breach",495,1320,70,.77f);
        Place("MoldRack",510,1313,34);
        Rock(519,1339,8,8,6,-38);Rock(512,1336,5,4,5,15);
        Rock(545,1341,10,6,6,63);
        a=Area("03 Upper firing terraces");
        Place("QuenchSpan",471,1362,0,1,71.14f);
        House(526,1361,-33,1.04f);
        House(505,1382,134,.94f,true);Kiln(541,1387,-119,.87f);
        Place("RibLash",496,1357,91);Place("RibLash",447,1367,90);
        Place("Stavewall",532,1349,-16);Place("Breach",546,1368,-65);
        Place("Breach",499,1371,-29,.72f);
        Place("Stavewall",523,1391,32);Place("Breach",513,1398,37,.81f);
        Rock(538,1401,11,9,8,-14);Rock(496,1348,4,5,6,-23);
        a=Area("04 West hearths");
        House(421,1369,83);Kiln(444,1379,192,1.12f);House(413,1397,128,1.06f);
        Place("Breach",434,1381,63,.76f);Place("Stavewall",426,1405,12);
        Place("Breach",400,1395,54);Place("RibLash",407,1375,89);
        Place("KilnFuel",450,1385,20);Place("SlipJars",434,1372,71);
        Rock(403,1406,8,8,7,-17);Rock(447,1346,5,5,6,-31);
        Rock(451,1350,3,3,4,26);
        a=Area("05 Ash altar");
        Place("RibGate",416,1320,90,.8f);
        Kiln(449,1327,233,.78f);
        House(438,1280,17,.94f);Place("Stavewall",424,1298,-28);
        Place("Breach",435,1296,32,.8f);Place("Breach",451,1294,86,.78f);
        Place("RibLash",411,1270,47,.85f);
        Place("KilnFuel",414,1337,35);Place("SlipJars",416,1335,54);
        Rock(452,1258,6,5,6,28);Rock(423,1265,5,7,6,75);
        a=Area("06 Quarry spur");
        House(486,1438,161,.89f,true);Place("Breach",498,1436,-75,.93f);
        Place("RibLash",482,1427,172,.87f);Place("MoldRack",492,1430,105);
        Place("SlipJars",480,1446,23);
        StaffKilns(Area("07 Stalker posts"));
    }
    [MenuItem("Tools/Classic Study/Furnace/Install on original Highlands")]
    static void EstablishKilns(){
        CheckScene();var s=SceneManager.GetActiveScene();var terrain=All<Terrain>().Single();ground=terrain.terrainData;
        if(s.isDirty||s.GetRootGameObjects().Any(g=>g.name==PlaceName)||AssetDatabase.GetAssetPath(ground)!=Folder+"Highland.asset"
            ||All<MMOEnemyController>().Count(e=>e.Definition&&e.Definition.PopulationId=="furnace_stalker")!=6||Pieces.Any(k=>!AssetDatabase.LoadAssetAtPath<GameObject>(Kilns+k+".prefab")))
            throw new InvalidOperationException("Requires the original saved Furnace and complete kit");
        var root=new GameObject(PlaceName).transform;
        var body=new GameObject("Quenching pool").AddComponent<MMOWaterBody>();body.transform.SetParent(root);
        body.transform.position=new Vector3(471,53,1336);body.halfSize=new Vector2(11.3f,48);body.phase=.62f;body.volumeDepth=8;
        var neighbours=All<Transform>().Where(t=>KilnWeight(t.position.x,t.position.z)>0&&
            (t.name=="Weathered shelf"||t.name=="Trunk"||t.GetComponent<MMOEnemyController>()||t.parent&&
            (t.parent.name=="Ash altar"||t.parent.name=="08 Canyon road"||t.parent.name=="21 Quarry descent")))
            .Select(t=>(t,p:t.position,h:Ground(t.position.x,t.position.z).y)).ToArray();
        CutPool(terrain,body);
        foreach(var (t,p,h) in neighbours){
            var a=t.name=="Trunk"?t.parent:t;
            float x=p.x,z=p.z;
            if(t.name=="Weathered shelf"&&t.parent.name=="Scree"){
                if(Abs(x-488)<1){x=486;z=1287;}
                if(Abs(x-440)<1){x=446;z=1297;}
                if(Abs(x-503)<1){x=527;z=1401;}
                if(Abs(x-492)<1){x=492;z=1378;}
                if(Abs(x-482)<1){x=503;z=1427;}
            }
            if(t.TryGetComponent<MMOEnemyController>(out var e)){
                switch(e.SpawnId.Substring(0,6)){
                    case "17953d":x=513;z=1447;break;
                    case "61fc1e":x=566;z=1319;break;
                    case "ee6de6":x=582;z=1350;break;
                }
            }
            if(t.parent.name=="08 Canyon road"&&t.name=="Bend 7"){x=500;z=1308;}
            if(t.parent.name=="21 Quarry descent"&&t.name=="Bend 1"){x=500;z=1308;}
            a.position+=Ground(x,z)-new Vector3(p.x,h,p.z);Record(a.gameObject);
        }
        MMOWaterBuilder.Build(body,terrain,0,0,0,SaveHighlandMesh);
        foreach(var v in body.GetComponentsInChildren<NavMeshModifierVolume>()){
            v.center-=Vector3.up*3;v.size=new Vector3(v.size.x,14,v.size.z);
        }
        rock=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Ochre shelf.mat");
        mesas=Enumerable.Range(0,6).Select(i=>AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Shelf "+i+".asset")).ToArray();
        Banks(body,12,0,0,AssetDatabase.LoadAssetAtPath<Material>(MMOWaterBuilder.Folder+"Reeds.mat"));
        SetKilns(root);SweepKilns(root);terrain.Flush();
        AssetDatabase.SaveAssetIfDirty(ground);EditorSceneManager.MarkSceneDirty(s);
        if(!EditorSceneManager.SaveScene(s))throw new IOException("Furnace save failed");
        Bake();
    }
}}

