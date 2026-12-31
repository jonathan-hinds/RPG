using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    const string RedwaterData=Work+"Redwater/Crossroads.rgba";
    const string RedwaterArt=Folder+"Redwater/";
    const string RedwaterWorks="Crossroads and wards";

    [MenuItem(Menu+"Redwater/Import ground")]
    static void ImportCrossroads(){
        CheckScene();
        var terrain=All<Terrain>().Single();
        var mat=terrain.materialTemplate;
        if(AssetDatabase.GetAssetPath(mat)!=Folder+"Highland.mat" || !mat.HasProperty("_CrossroadsArea"))
            throw new InvalidOperationException("Expected Highlands material.");
        const string path=RedwaterArt+"Crossroads.png";
        var bytes=File.ReadAllBytes(RedwaterData);
        if(bytes.Length!=2048*2048*4)throw new InvalidDataException("Run ArtSource/Redwater/Crossroads.py");
        if(!AssetDatabase.IsValidFolder(Folder+"Redwater"))AssetDatabase.CreateFolder(Folder.TrimEnd('/'),"Redwater");
        var texture=new Texture2D(2048,2048,TextureFormat.RGBA32,false,true);
        try{
            texture.LoadRawTextureData(bytes);
            texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG());
        }finally{Object.DestroyImmediate(texture);}
        AssetDatabase.ImportAsset(path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.sRGBTexture=false;
        imp.mipmapEnabled=true;
        imp.wrapMode=TextureWrapMode.Clamp;
        imp.textureCompression=TextureImporterCompression.CompressedHQ;
        imp.alphaIsTransparency=false;
        imp.SaveAndReimport();
        mat.SetTexture("_CrossroadsMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        mat.SetVector("_CrossroadsArea",new Vector4(964,1024,1f/192,1));
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssetIfDirty(mat);
        terrain.Flush();
    }

    static void FitRedwaterCorners(Transform town,Transform group){
        var food=town.Find("Town quarters/06 Cloth market").Cast<Transform>().Single(t=>t.name.Contains("Charcuterie"));
        var source=PrefabUtility.GetCorrespondingObjectFromSource(food);
        food.SetPositionAndRotation(Ground(1036,1138.12f),Quaternion.Euler(0,169,0)*source.localRotation);
        food.position+=Vector3.up*(food.position.y-BoundsOf(food.gameObject).min.y-.048f);
        Record(food.gameObject);

        // A wedge of open ground on the approach keeps the horns visible.
        float pitch=ground.size.x/ground.detailWidth;
        int sx=(int)(1030/pitch),sz=(int)(1067/pitch);
        for(int k=1;k<=2;k++){
            var layer=ground.GetDetailLayer(sx,sz,20,39,k);
            for(int j=0;j<39;j++)for(int i=0;i<20;i++){
                float x=(sx+i+.5f)*pitch,z=(sz+j+.5f)*pitch;
                if(z>1152 && z<1167 && x>1049 && x<1065 && (z>1156 || x<1059) ||
                   z<1090 && x>1047 && x<1058 || z>1140 && z<1152 && x<1044 && (j+i)%3==0)
                    layer[j,i]=0;
            }
            ground.SetDetailLayer(sx,sz,k,layer);
        }
        // The guard detail uses a single dye. Leave the alternating panels to the merchants.
        var guard=group.Find("Guard muster").GetComponentInChildren<MeshRenderer>();
        var woad=AssetDatabase.LoadAssetAtPath<Material>(CourtArt+"Awning Woad.mat");
        var linen=AssetDatabase.LoadAssetAtPath<Material>(CourtArt+"Awning Linen.mat");
        guard.sharedMaterials=guard.sharedMaterials.Select(m=>m==linen?woad:m).ToArray();
        PrefabUtility.RecordPrefabInstancePropertyModifications(guard);

        // Grass follows the two returns of the lodge. Stop short of the door and road.
        for(int layer=0;layer<3;layer++){
            void Pocket(float x,float z,int amount){
                ground.SetDetailLayer((int)(x/pitch),(int)(z/pitch),layer,new int[,]{{amount}});
            }
            if(layer==0){
                Pocket(981,1121,11);Pocket(984,1117,9);Pocket(986,1117,6);
                Pocket(1001,1120,12);Pocket(1003,1120,10);Pocket(1007,1123,9);
            }else if(layer==1)Pocket(1001,1120,2);
            else Pocket(981,1121,3);
        }
        EditorUtility.SetDirty(ground);
    }

    [MenuItem(Menu+"Redwater/Refit corners")]
    static void RefitRedwater(){
        CheckScene();
        var s=SceneManager.GetActiveScene();
        if(s.isDirty)throw new InvalidOperationException("Unsaved changes");
        var town=GameObject.Find(RedwaterRoot).transform;
        var terrain=All<Terrain>().Single();
        ground=terrain.terrainData;
        var group=town.Find(RedwaterWorks);
        if(!group)throw new InvalidOperationException("Build the crossroads first.");
        FitRedwaterCorners(town,group);
        terrain.Flush();
        EditorSceneManager.MarkSceneDirty(s);
        AssetDatabase.SaveAssetIfDirty(ground);
        if(!EditorSceneManager.SaveScene(s))throw new IOException(s.path);
    }

    [MenuItem(Menu+"Redwater/Build crossroads")]
    static void BuildRedwater(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        var town=GameObject.Find(RedwaterRoot).transform;
        var terrain=All<Terrain>().Single();
        ground=terrain.terrainData;
        var watch=AssetDatabase.LoadAssetAtPath<GameObject>(NorthWatch);
        if(scene.isDirty || town.Find(RedwaterWorks) || !watch || AssetDatabase.GetAssetPath(ground)!=Folder+"Highland.asset"
            || ground.heightmapScale.x!=1.5f || Ground(1097,1157).y>33.1f)
            throw new InvalidOperationException("Needs the clean, unsculpted Redwater site.");
        var roofs=GameObject.Find("10 Watch roofs/Lookouts").transform;
        var market=GameObject.Find("10 Watch roofs/Market").transform;
        Transform At(Transform parent,string key,float x,float z)=>parent.Cast<Transform>().Single(t=>
            t.name.Contains(key)&&Abs(t.position.x-x)<.12f&&Abs(t.position.z-z)<.12f);
        var towers=new[]{("West watch",1012,1101,1010.2f,180),("East watch",1109,1126,1109f,-7),
                         ("Pass watch",1026,1165,1026f,-90)}
            .Select(s=>(name:s.Item1,x:s.Item4,z:s.Item3,yaw:s.Item5,
                floor:At(town,"Ropebound_Timber_Plat",s.Item2,s.Item3),
                roof:At(roofs,"Spiked_Timber_Canopy",s.Item2,s.Item3))).ToArray();

        var shade=new[]{At(town,"Spiked_Timber_Canopy",1039,1135),At(town,"Spiked_Timber_Canopy",1079,1105),
            At(town,"Spiked_Timber_Canopy",1035,1107)};
        ImportCrossroads();
        var group=new GameObject(RedwaterWorks).transform;
        group.SetParent(town,false);
        Transform Place(GameObject prefab,string label,Vector3 p,float yaw,float size=1){
            var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,group);
            g.name=label;
            g.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            g.transform.localScale=size*Vector3.one;
            Record(g);
            return g.transform;
        }
        Transform Kit(string key,string label,Vector3 p,float yaw,float size=1,bool blue=false){
            var obj=Place(AssetDatabase.LoadAssetAtPath<GameObject>(CourtArt+key+".fbx"),label,p,yaw,size);
            DressKit(obj.gameObject,blue);
            return obj;
        }
        foreach(var site in towers){
            Place(watch,site.name,Ground(site.x,site.z),site.yaw);
            Object.DestroyImmediate(site.floor.gameObject);
            Object.DestroyImmediate(site.roof.gameObject);
        }
        void Shade(string name,float x,float z,float yaw,float scale,bool blue){
            var t=Kit("DrapersRoof",name,Ground(x,z),yaw,scale,blue);
            foreach(int u in new[]{-1,1})foreach(int v in new[]{-1,1}){
                var box=t.gameObject.AddComponent<BoxCollider>();
                box.center=new(4.58f*u,2.2f,3.78f*v);box.size=new(.82f,4.55f,.82f);
            }
            var roof=t.gameObject.AddComponent<BoxCollider>();
            roof.center=new(0,4.68f,0);roof.size=new(10.7f,.38f,8.8f);
        }
        Shade("Inn cookhouse",1039,1135,169,.95f,false);
        Shade("Dispatch shelter",1079,1105,-35,1,true);
        Shade("Guard muster",1035.7f,1108.2f,0,.91f,true);
        foreach(var t in shade)Object.DestroyImmediate(t.gameObject);

        RedwaterLand(terrain,town,group);
        Kit("DyedLengths","Drying wool",new(1027.725f,40.24f,1134.11f),90);
        FitRedwaterCorners(town,group);
        var rail=Kit("HitchRail","Caravan hitch",Ground(1093.7f,1104.2f),-7);
        var bar=rail.gameObject.AddComponent<BoxCollider>();
        bar.center=new(0,.73f,0);bar.size=new(5.36f,1.53f,.64f);
        void Stock(Transform box,string key,string name,float scale){
            var b=BoundsOf(box.gameObject);
            Kit(key,name,new(b.center.x,b.max.y-.055f,b.center.z),box.eulerAngles.y,scale);
        }
        Stock(At(town.Find("Town quarters/06 Cloth market"),"Crate",1079,1143),"ClothStock","Cut lengths",1);
        Stock(At(market,"Crate",1082,1105),"Ledgers","Consignment books",.9f);
        Stock(At(town.Find("Town quarters/03 Smithy and guardhouse"),"Crate",1033.5f,1106),"Ledgers","Duty rolls",.84f);
        Physics.SyncTransforms();
        // Cast at the actual masonry, so the mounting plates sit against the
        // facade regardless of the building pivot or thickness of its trim.
        void Mount(float x,float z,float height,float yaw){
            const float size=.88f;
            var facing=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            var p=Ground(x,z)+Vector3.up*height;
            if(!Physics.Raycast(p,-facing,out var hit,7,~0,QueryTriggerInteraction.Ignore)
                || !hit.transform.IsChildOf(town)){ Debug.LogWarning("Missing mounting point "+p);return; }
            var obj=Kit("PorchLight","Door lantern",hit.point-facing*.055f,yaw,size);
            var light=new GameObject("Warm light").AddComponent<Light>();
            light.transform.SetParent(group,false);
            light.transform.position=obj.position+size*facing;
            light.type=LightType.Point;light.range=4.7f;light.intensity=3;
            light.color=new(1,.61f,.29f);light.shadows=LightShadows.None;
        }
        Mount(1059.25f,1134,3.4f,180);
        Mount(1064.1f,1134,3.4f,180);

        Mount(1031,1132.15f,3.28f,90);
        Mount(1079,1130,3.38f,-90);
        Mount(1079,1140,3.38f,-90);

        Mount(1061.6f,1097,3.19f,0);
        Mount(1111.65f,1101,3.21f,0);
        Mount(993.18f,1115,3.27f,180);

        Physics.SyncTransforms();
        EditorUtility.SetDirty(ground);
        AssetDatabase.SaveAssetIfDirty(ground);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
    }
}
}
