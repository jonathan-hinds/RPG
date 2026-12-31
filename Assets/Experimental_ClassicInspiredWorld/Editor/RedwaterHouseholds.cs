using System;
using System.IO;
using System.Linq;
using UnityEditor;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    // Use the same source instances and authored material slots as Oathfire.
    // Keep the original imports at world scale even in the smaller houses.
    static void HouseholdStores(Transform set,Transform[] houses){
        var yards=GameObject.Find(CourtRoot+"/Household yards").transform;
        var stock=yards.Find("Council hall/Stores").Cast<Transform>().ToArray();
        Transform Source(string part)=>stock.First(t=>t.name.Contains(part));
        var caseSource=Source("Wooden_Crate");
        var cask=Source("Wooden_Barrel");
        var spears=Source("of_Spears");
        var pail=yards.Find("Cloth and hides/Stores").Cast<Transform>().First(t=>t.name.Contains("Bucket"));
        var kettle=yards.Find("Apprentices/Stores").Cast<Transform>().First(t=>t.name.Contains("Campfire"));
        Transform Bay(string label,int i){
            var pose=RoomPose(houses[i],i);
            var root=new GameObject(label).transform;
            root.SetParent(set,false);
            root.SetPositionAndRotation(pose.position,pose.rotation);
            return root;
        }
        Bounds Stock(Transform bay,Transform example,float x,float z,float yaw,float floor=0){
            var prefab=PrefabUtility.GetCorrespondingObjectFromSource(example.gameObject);
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,bay);
            var t=obj.transform;
            t.localScale=example.localScale;
            t.localRotation=Quaternion.Euler(0,yaw,0)*prefab.transform.localRotation;
            var b=BoundsOf(obj);
            t.position+=bay.TransformPoint(x,floor-.018f+b.extents.y,z)-b.center;
            foreach(var f in obj.GetComponentsInChildren<MeshFilter>())
                if(f.sharedMesh&&!f.GetComponent<Collider>())f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            Record(obj);
            return BoundsOf(obj);
        }
        void Goods(Transform bay,string key,string name,Vector3 p,float yaw,float scale){
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(CourtArt+key+".fbx");
            var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,bay);
            g.name=name;
            g.transform.SetLocalPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            g.transform.localScale=scale*Vector3.one;
            DressKit(g,false);
            Record(g);
        }
        // The petitions are visible across the hall from the stairs. Keep the
        // wing open. The roster fits the same porch panel used at Oathfire.
        var council=Bay("Petitions",0);
        var box=Stock(council,caseSource,-3.28f,-3.72f,2,.035f);
        Goods(council,"Ledgers","Petitions received",new(-3.28f,box.max.y-council.position.y-.043f,-3.72f),2,.91f);
        Stock(council,spears,-4.57f,-2.79f,17,.035f);
        Goods(council,"Notices","Courier notices",new(-.83f,1.97f,5.55f),0,.69f);

        // A delivery from the cookhouse turns the corner into the pantry.
        var inn=Bay("Inn cellar",1);
        Stock(inn,cask,-4.21f,2.52f,9,.034f);
        Stock(inn,cask,-3.21f,3.14f,-21,.034f);
        Stock(inn,caseSource,-8.54f,-2.998f,5);
        Stock(inn,pail,-6.735f,-2.48f,-17);
        var arms=Bay("Guard relief",2);
        Stock(arms,spears,3.92f,-.367f,-8);
        Stock(arms,caseSource,-2.78f,-3.98f,4);
        var guild=Bay("Apprentices",3);
        Stock(guild,kettle,2.627f,-2.26f,38);
        var embers=new GameObject("Hearth light").AddComponent<Light>();
        embers.transform.SetParent(guild,false);
        embers.transform.localPosition=new(2.37f,.92f,-1.609f);
        embers.type=LightType.Point;embers.range=4.1f;embers.intensity=3.25f;
        embers.shadows=LightShadows.None;embers.color=new(1,.52f,.24f);
        Stock(guild,pail,3.669f,-.641f,-15);
        Stock(guild,caseSource,3.827f,2.826f,-92);

        // Empty cases face the carters. The packed load waits at the wall
        // of the store, clear of the long axis through the door.
        var drivers=Bay("Carters",4);
        Stock(drivers,caseSource,-3.32f,-3.04f,4,.031f);
        Stock(drivers,cask,-1.776f,-3.197f,18,.031f);
        var store=Bay("Bales for dispatch",5);
        box=Stock(store,caseSource,1.338f,3.926f,177);
        Goods(store,"ClothStock","Packed lengths",new(1.338f,box.max.y-store.position.y-.047f,3.926f),177,.965f);
        Stock(store,caseSource,3.302f,3.878f,-1);
        Stock(store,cask,3.611f,2.57f,-26);

        // The arcade, registry and lodge already have full-size counters.
        var hall=Bay("Trading hall",6);
        Goods(hall,"ClothStock","Woad and madder",new(.602f,1.136f,7.828f),90,.94f);
        Goods(hall,"Ledgers","Deposits",new(8.62f,1.14f,-1.136f),90,.87f);
        Stock(hall,caseSource,-4.89f,-8.35f,6);
        Stock(hall,cask,-5.12f,-6.82f,22);
        var lodge=Bay("Wayfarers",7);
        Stock(lodge,cask,5.771f,3.832f,-24);
        Stock(lodge,cask,5.409f,4.942f,12);
        Stock(lodge,pail,8.091f,1.074f,8);
        Goods(lodge,"Ledgers","Guest register",new(1.688f,5.304f,7.635f),180,.87f);
    }

    static void StreetFronts(Transform town,Transform group){
        var quarters=town.Find("Town quarters");
        var market=GameObject.Find("10 Watch roofs/Market").transform;
        Transform Find(Transform parent,string kind,float x,float z)=>parent.Cast<Transform>()
            .Where(t=>t.name.Contains(kind)).OrderBy(t=>(t.position-Ground(x,z)).sqrMagnitude).First();
        void Set(Transform t,Vector3 p,float yaw){
            t.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            Record(t.gameObject);
        }
        void Foot(Transform t,float x,float z,float yaw){
            var prefab=PrefabUtility.GetCorrespondingObjectFromSource(t);
            var p=Ground(x,z);
            t.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0)*prefab.localRotation);
            t.position+=Vector3.up*(p.y-BoundsOf(t.gameObject).min.y-.043f);
            Record(t.gameObject);
        }
        // Bring the wet lengths up over the existing balcony rail. The gap
        // at the courtyard wall now frames the market steps from the well.
        Set(group.Find("Drying wool"),new(1027.725f,40.24f,1134.11f),90);
        Set(group.Find("Caravan hitch"),Ground(1096.26f,1097.84f),78);
        var inn=quarters.Find("02 Canyon inn");
        Foot(Find(inn,"Bucket",1042,1134),1043.284f,1131.728f,22);
        var cloth=quarters.Find("06 Cloth market");
        var goods=Find(cloth,"Wooden_Crate",1079,1143);
        Foot(goods,1078.376f,1141.68f,6);
        Foot(Find(cloth,"Wooden_Barrel",1081,1143),1077.73f,1140.19f,11);
        var b=BoundsOf(goods.gameObject);
        Set(group.Find("Cut lengths"),new(b.center.x,b.max.y-.046f,b.center.z),6);
        Foot(Find(market,"Wooden_Crate",1082,1103),1080.52f,1103.305f,7);
        Foot(Find(market,"Wooden_Barrel",1082,1107),1081.96f,1106.578f,11);
        Foot(Find(market,"Charcuterie",1076,1105),1076.97f,1103.49f,144);
        // Avoid a line of identical spear tubs along the cloth stalls.
        var sentries=town.Cast<Transform>().Where(t=>t.name.Contains("of_Spears")&&t.position.z>1135).OrderBy(t=>t.position.z).ToArray();
        if(sentries.Length==2){
            Foot(sentries[0],1105.273f,1121.356f,16);
            Foot(sentries[1],1013.166f,1105.43f,53);
        }
    }

    static void FootingCover(Terrain terrain){
        // One patch on the sheltered side of each return. Pull back the
        // old full-height brush where it hides the stone or the opening.
        VerifyStarterCover(terrain);
        var cell=ground.size.x/ground.detailWidth;
        void Edge(float x,float z,int low,int shrub=0,int gold=0){
            int u=(int)(x/cell),v=(int)(z/cell);
            ground.SetDetailLayer(u,v,0,new int[,]{{low}});
            ground.SetDetailLayer(u,v,1,new int[,]{{shrub}});
            ground.SetDetailLayer(u,v,2,new int[,]{{gold}});
        }
        Edge(1114,1121,12,1);Edge(1116,1122,9);Edge(1117,1125,13,0,1);
        Edge(1103,1120,10);Edge(1101,1121,14,1);
        Edge(1015,1105,10);Edge(1017,1106,15,0,1);Edge(1006,1105,13,1);
        Edge(1030,1170,9);Edge(1026,1171,13,0,1);
        Edge(1054,1136,12);Edge(1054,1139,14,1);
        Edge(1069,1138,11);Edge(1072,1138,8);
        Edge(1075,1136,11);Edge(1076,1142,9,0,1);
        Edge(1082,1126,10);Edge(1085,1123,15,1);
        Edge(1030,1139,10);Edge(1026,1137,9);
        Edge(1042,1139,9);Edge(1045,1138,14,1);
        Edge(1085,1109,11);Edge(1097,1094,7);
        Edge(1094,1089,0);Edge(1093,1094,0);
        Edge(1005,1127,0);Edge(1003,1127,0);Edge(992,1137,0);
        Edge(1054,1093,10,1);Edge(1057,1096,11);Edge(1069,1095,12);
        terrain.Flush();
        EditorUtility.SetDirty(ground);
        AssetDatabase.SaveAssetIfDirty(ground);
    }

    [MenuItem(Menu+"Redwater/Furnish houses")]
    static void FurnishRedwater(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        if(scene.isDirty)throw new InvalidOperationException("Save pending edits first.");
        var town=GameObject.Find(RedwaterRoot).transform;
        var houses=HousesOfRedwater();
        var group=town.Find(RedwaterWorks);
        if(!group||houses.Length!=8||houses[7].name!="WayfarersLodge")
            throw new InvalidOperationException("Expected the Redwater crossroads and eight houses");
        var terrain=All<Terrain>().Single();
        ground=terrain.terrainData;
        var factor=GameObject.Find("12 Redwater routes/People/Factor Sorra");
        if(!factor || !factor.GetComponent<RPGClone.Characters.MMOCharacterIdentity>() || !factor.GetComponent<CapsuleCollider>())
            throw new InvalidOperationException("Expected the trading hall character.");
        Physics.SyncTransforms();
        var old=town.Find("Households");
        var set=new GameObject("Households").transform;
        set.SetParent(town,false);
        try{
            HouseholdStores(set,houses);
            StreetFronts(town,group);
        }catch{Object.DestroyImmediate(set.gameObject);throw;}
        if(old)Object.DestroyImmediate(old.gameObject);
        // The runtime character layer ignores other characters. Avoid baking
        // this actor's capsule into the narrow shop door as a permanent wall.
        var actor=factor.GetComponent<NavMeshModifier>()??factor.AddComponent<NavMeshModifier>();
        actor.applyToChildren=false;
        actor.ignoreFromBuild=true;
        EditorUtility.SetDirty(actor);
        FootingCover(terrain);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
    }
}
}
