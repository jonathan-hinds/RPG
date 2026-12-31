using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    const string CourtArt = Folder + "Oathfire/";
    const string CourtRoot = "02 Settlements/01 Oathfire";
    const string CourtGroup = "Market and doorways";

    [MenuItem(Menu+"Oathfire/Import ground channels")]
    static void ImportCourt(){
        CheckScene();
        var terrain=All<Terrain>().Single();
        var mat=terrain.materialTemplate;
        if(AssetDatabase.GetAssetPath(mat)!=Folder+"Highland.mat" || !mat.HasProperty("_CourtArea"))
            throw new InvalidOperationException("Expected the Highlands court shader.");
        const string path=CourtArt+"Court.png";
        var bytes=File.ReadAllBytes(Work+"Hub/Court.rgba");
        if(bytes.Length!=2048*2048*4)throw new InvalidDataException("Rebuild Court.py from the repository root.");
        var texture=new Texture2D(2048,2048,TextureFormat.RGBA32,false,true);
        try{
            texture.LoadRawTextureData(bytes);
            texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG());
        }finally{ Object.DestroyImmediate(texture); }
        AssetDatabase.ImportAsset(path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.sRGBTexture=false;
        imp.mipmapEnabled=true;
        imp.wrapMode=TextureWrapMode.Clamp;
        imp.textureCompression=TextureImporterCompression.CompressedHQ;
        imp.alphaIsTransparency=false;
        imp.SaveAndReimport();
        mat.SetTexture("_CourtMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        mat.SetVector("_CourtArea",new Vector4(2008,388,1f/128,1));
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssetIfDirty(mat);
        terrain.Flush();
    }

    [MenuItem(Menu+"Oathfire/Refresh market materials")]
    static void MarketMaterials(){
        const string path=CourtArt+"Canvas.png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        if(!imp)throw new FileNotFoundException(path);
        if(imp.maxTextureSize!=1024 || imp.wrapMode!=TextureWrapMode.Mirror || !imp.mipmapEnabled){
            imp.maxTextureSize=1024;
            imp.wrapMode=TextureWrapMode.Mirror;
            imp.mipmapEnabled=true;
            imp.textureCompression=TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        CourtDyes(false);
        CourtDyes(true);
        CourtTint("Glass",Color.white,true);
    }

    // Fold the outside of each plot into the level building pad. Never raise the
    // floors, patrol line, practice targets, road crossings or shop approaches.
    static void CourtBanks(Terrain terrain){
        const int ix=1342, iz=266, cols=76, rows=60;
        var heights=ground.GetHeights(ix,iz,cols,rows);
        float Rise(float x,float z){
            float Bank(float a,float b,float w,float d,float h){
                float u=(x-a)/w, v=(z-b)/d;
                float f=Clamp01(1-u*u-v*v);
                return h*f*f;
            }
            float rise=Bank(2021,468,10,15,1.55f)+Bank(2034,479,16,7,1.15f)
                +Bank(2042,474,8,4,.5f)+Bank(2027,437,13,6,.8f)
                +Bank(2036,415,14,9,1.18f)+Bank(2057,411,9,10,.91f)
                +Bank(2074,402,13,4,.89f)+Bank(2086,412,8,9,.64f)
                +Bank(2105,422,14,10,1.64f)+Bank(2124,436,9,14,1.46f)
                +Bank(2117,464,10,16,1.45f)+Bank(2106,478,15,10,1.52f)
                +Bank(2098,473,7,6,.43f)+Bank(2090,454,4,6,.29f)
                +Bank(2079,421,6,5,.4f)+Bank(2090,436,5,7,.5f)
                +Bank(2051,486,8,4,.23f)+Bank(2089,484,7,5,.26f);
            rise*=.82f+.42f*PerlinNoise(x*.22f,z*.22f);
            rise*=Falloff(2014,2020,x)*Falloff(2125,2119,x)*Falloff(400,404,z)*Falloff(487,482,z);
            rise*=Falloff(.3f,3.5f,EdgeGap(Foundations,x,z));
            return Min(rise,1.68f);
        }
        for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
            float x=(ix+i)*1.5f, z=(iz+j)*1.5f;
            heights[j,i]+=Rise(x,z)/ground.size.y;
        }
        ground.SetHeights(ix,iz,heights);

        // Plant the shoulders in irregular clumps. Open the foliage that was
        // scattered across the live trade court and the smithy approach.
        float pitch=ground.size.x/ground.detailWidth;
        int sx=(int)(2015/pitch), sz=(int)(400/pitch);
        for(int k=0;k<3;k++){
            var layer=ground.GetDetailLayer(sx,sz,41,32,k);
            for(int j=0;j<32;j++)for(int i=0;i<41;i++){
                float x=(i+sx+.5f)*pitch, z=(j+sz+.5f)*pitch;
                if(x>2039 && x<2056 && z>448 && z<463 ||
                   z>441 && z<448 && x>2091 && x<2114 ||
                   Abs(x-2071)<2.45f && z>418 && z<430)layer[j,i]=0;
                float gap=EdgeGap(Foundations,x,z);
                if(gap<(k==0?2.92f:4.96f) || Rise(x,z)<.09f)continue;
                float n=PerlinNoise(.26f*x,.24f*z);
                if(k==0)layer[j,i]=Max(layer[j,i],RoundToInt(7+13*n));
                else if(n>.54f && k==1+(i/3+j/2)%2)layer[j,i]=Max(layer[j,i],3);
            }
            ground.SetDetailLayer(sx,sz,k,layer);
        }
        terrain.Flush();
        EditorUtility.SetDirty(ground);
        AssetDatabase.SaveAssetIfDirty(ground);
    }

    static void CourtDyes(bool canopy){
        CourtTint("Madder",new Color(.48f,.147f,.082f),canopy:canopy);
        CourtTint("Linen",new Color(.76f,.73f,.67f),canopy:canopy);
        CourtTint("Woad",new Color(.108f,.28f,.36f),canopy:canopy);
    }

    static Material CourtTint(string name, Color tint, bool glow=false,bool canopy=false){
        if(canopy)name="Awning "+name;
        const string source="Assets/_Project/Art/Oathfire/Oathfire.mat";
        string path=CourtArt+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){
            mat=new Material(AssetDatabase.LoadAssetAtPath<Material>(source)){name=name};
            AssetDatabase.CreateAsset(mat,path);
        }
        if(!glow && !canopy){
            mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(CourtArt+"Canvas.png");
            mat.SetFloat("_Smoothness",.02f);
        }
        mat.SetColor("_BaseColor",tint);
        mat.SetColor("_Color",tint);
        if(glow){
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
            mat.SetTexture("_EmissionMap",mat.GetTexture("_BaseMap"));
            mat.SetColor("_EmissionColor",new Color(1.35f,.78f,.34f));
            mat.EnableKeyword("_EMISSION");
        }
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssetIfDirty(mat);
        return mat;
    }

    internal static void DressKit(GameObject kit,bool blue){
        // Read the FBX slots, since existing instances can still carry a
        // serialized array from an older version of the same model.
        var r=kit.GetComponentsInChildren<MeshRenderer>().Single();
        var source=PrefabUtility.GetCorrespondingObjectFromSource(r);
        bool canopy=AssetDatabase.GetAssetPath(source)==CourtArt+"DrapersRoof.fbx";
        Material Resolve(Material slot){
            string path=slot.name switch {
                "Oak"=>"Assets/House/Wood.mat",
                "Quarry"=>Folder+"Cinderhook/Quarry.mat",
                "Oathfire"=>"Assets/_Project/Art/Oathfire/Oathfire.mat",
                "Glass"=>CourtArt+"Glass.mat",
                "Linen" or "Woad" or "Madder"=>CourtArt+(canopy?"Awning ":"")+
                    (blue&&slot.name=="Madder"?"Woad":slot.name)+".mat",
                _=>throw new InvalidDataException("Unexpected market material "+slot.name)
            };
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            return mat?mat:throw new FileNotFoundException(path);
        }
        r.sharedMaterials=source.sharedMaterials.Select(Resolve).ToArray();
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
    }

    [MenuItem(Menu+"Oathfire/Refresh canopy fabric")]
    static void RefreshCanopyFabric(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        if(scene.isDirty)throw new InvalidOperationException("Save local edits before refreshing the awnings.");
        var market=GameObject.Find(CourtRoot+"/"+CourtGroup).transform;
        CourtDyes(true);
        foreach(string name in new[]{"Dispatch shelter","Drapers' court"}){
            var roof=market.Find(name).gameObject;
            if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(roof)!=CourtArt+"DrapersRoof.fbx")
                throw new InvalidDataException(name);
            DressKit(roof,name=="Dispatch shelter");
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
    }

    [MenuItem(Menu+"Oathfire/Refresh built surfaces")]
    static void RefreshBuiltSurfaces(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        if(scene.isDirty)throw new InvalidOperationException("Save or discard local edits first.");
        var market=GameObject.Find(CourtRoot+"/"+CourtGroup).transform;
        var bell=GameObject.Find("Oathfire graveyard/Passing bell").GetComponent<MeshRenderer>();
        MarketMaterials();
        var preview=EditorSceneManager.NewPreviewScene();
        try{
            var root=new GameObject("Bell finish");
            SceneManager.MoveGameObjectToScene(root,preview);
            // Only update the two renderer bindings on the existing prefab.
            // Regenerating its hierarchy would reassign repeated collider IDs.
            GateMason.Build(root.transform);
            using(var edit=new PrefabUtility.EditPrefabContentsScope(NorthWatch)){
                foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
                    var saved=edit.prefabContentsRoot.transform.Find(r.name).GetComponent<MeshRenderer>();
                    saved.sharedMaterials=r.sharedMaterials;
                }
            }
            GateMason.BuildBell(root.transform);
            bell.sharedMaterials=root.transform.Find("Passing bell").GetComponent<MeshRenderer>().sharedMaterials;
        }finally{EditorSceneManager.ClosePreviewScene(preview);}
        foreach(Transform t in market){
            string asset=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
            if(asset!=null && asset.StartsWith(CourtArt) && asset.EndsWith(".fbx"))
                DressKit(t.gameObject,t.name=="Dispatch shelter");
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
    }

    [MenuItem(Menu+"Oathfire/Build market and banks once")]
    static void BuildCourt(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        var town=GameObject.Find(CourtRoot).transform;
        var terrain=All<Terrain>().Single();
        ground=terrain.terrainData;
        if(scene.isDirty || town.Find(CourtGroup) || AssetDatabase.GetAssetPath(ground)!=Folder+"Highland.asset" ||
            Ground(2106,478).y>49.5f)throw new InvalidOperationException("Requires the clean, original level town site.");
        var market=GameObject.Find("10 Watch roofs/Market").transform;
        var crate=market.Cast<Transform>().Single(a=>Vector3.Distance(a.position,new Vector3(2054,49.33f,459))<.1f);
        ImportCourt();
        MarketMaterials();
        var group=new GameObject(CourtGroup).transform;
        group.SetParent(town,false);
        Transform PlaceKit(string key,string name,Vector3 p,float yaw=0,float scale=1,bool blue=false){
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(CourtArt+key+".fbx");
            var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,group);
            g.name=name;
            var t=g.transform;
            t.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            t.localScale=Vector3.one*scale;
            DressKit(g,blue);
            Record(g);
            return t;
        }
        void LightAt(string name,Vector3 p,float range,float intensity){
            var l=new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(group,false); l.transform.position=p;
            l.type=LightType.Point;l.range=range;l.color=new Color(1,.65f,.32f);
            l.shadows=LightShadows.None;l.intensity=intensity;
        }
        foreach(var can in town.Cast<Transform>().Where(a=>a.name.Contains("Spiked_Timber_Canopy") && a.position.z>445).ToArray()){
            bool east=can.position.x>2070;
            var p=Ground(can.position.x,can.position.z);
            float scale=east?.961f:1;
            var stall=PlaceKit("DrapersRoof",east?"Dispatch shelter":"Drapers' court",p,can.eulerAngles.y,scale,east);
            var b=BoundsOf(stall.gameObject);
            if(b.size.y<6 || b.size.y>7)throw new InvalidDataException("Canopy scale "+b);
            // Keep the four feet separate so the side approaches stay open.
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){
                var box=stall.gameObject.AddComponent<BoxCollider>();
                box.center=new Vector3(x*4.58f,2.2f,z*3.78f);
                box.size=new Vector3(.82f,4.55f,.82f);
            }
            var roof=stall.gameObject.AddComponent<BoxCollider>();
            roof.center=new Vector3(0,4.68f,0);roof.size=new Vector3(10.7f,.38f,8.8f);
            can.gameObject.SetActive(false);Record(can.gameObject);
        }
        // Runa stands exactly where the old crate was. Pack it under the
        // dispatch shelter, with the day book on top.
        crate.SetPositionAndRotation(Ground(2084.6f,456.8f)-Vector3.up*.06f,Quaternion.Euler(0,7,0));
        Record(crate.gameObject);
        void OnCase(Transform parent,float x,float z,string kit,string name,float size){
            var box=parent.Cast<Transform>().Single(a=>a.name.Contains("Crate") &&
                Abs(a.position.x-x)<.2f && Abs(a.position.z-z)<.2f);
            var b=BoundsOf(box.gameObject);
            PlaceKit(kit,name,new Vector3(b.center.x,b.max.y-.048f,b.center.z),box.eulerAngles.y,size);
        }
        OnCase(market,2084.6f,456.8f,"Ledgers","Outbound tally",1);
        OnCase(market,2052,459,"ClothStock","Lengths for sale",1);
        OnCase(Yard("Cloth and hides/Stores"),2033,462.64f,"ClothStock","Orders ready to collect",.93f);
        OnCase(Yard("Apprentices/Stores"),2074.36f,411.3f,"Ledgers","Lesson books",1);
        OnCase(Yard("Council hall/Stores"),2107.44f,459.45f,"Ledgers","Council minutes",1);
        OnCase(Yard("Armoury/Stores"),2102,437.79f,"Ledgers","Forge orders",.8f);
        PlaceKit("DyedLengths","Cloth drying on the rail",new Vector3(2041.44f,56.14f,461.9f),90);
        PlaceKit("Notices","Watch roster",new Vector3(2098.26f,52.07f,461.41f),-90,.69f);

        void Porch(float x,float y,float z,float yaw,float scale=1){
            var t=PlaceKit("PorchLight","Lantern",new Vector3(x,y,z),yaw,scale);
            LightAt("Porch light",t.position+t.forward*(1.01f*scale),4,2.45f);
        }
        Porch(2096.49f,52.42f,462.94f,-90);
        Porch(2096.49f,52.42f,466.89f,-90);
        Porch(2040.8f,52.19f,458.39f,90,.83f);
        Porch(2068.65f,52.48f,417.65f,0,.93f);
        Porch(2113.2f,52.46f,442.03f,0,.93f);
        LightAt("Forge mouth",new Vector3(2097,51.4f,433.64f),5,4.7f);
        LightAt("Cooking coals",new Vector3(2063,50,453),3,1.55f);
        LightAt("Council hearth",new Vector3(2104,53,460),6,3.9f);
        LightAt("Reading light",new Vector3(2070,52.5f,411),6,3);
        LightAt("Work light",new Vector3(2033,52.6f,460),5,3);

        CourtBanks(terrain);
        // Bring the valley's exposed ochre ledges up through the new banks.
        void Shelf(int i,float x,float z,float yaw,float w,float h,float depth){
            var g=new GameObject("Exposed shoulder");
            g.transform.SetParent(group,false);
            g.transform.SetPositionAndRotation(Ground(x,z)-Vector3.up*h*.28f,Quaternion.Euler(0,yaw,0));
            g.transform.localScale=new Vector3(w,h,depth);
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Shelf "+i+".asset");
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Ochre shelf.mat");
            g.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        Shelf(2,2022,470,13,2.7f,1.77f,5.8f);
        Shelf(4,2028,479,31,4.1f,1.34f,2.88f);
        Shelf(1,2039,477,8,3.5f,.76f,1.95f);
        Shelf(1,2057,411,21,2.26f,1.3f,4);
        Shelf(0,2085,415,12,1.74f,.81f,3.28f);
        Shelf(3,2101,422,150,4,1.54f,2.42f);
        Shelf(0,2123,432,47,2.1f,1.4f,3.23f);
        Shelf(1,2115,470,156,2.6f,2.32f,5.8f);
        Shelf(2,2106,476,15,4.25f,1.83f,3.04f);
        Shelf(3,2100,473,46,2.5f,1.24f,1.95f);
        FinishCourt(town,group,terrain);
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save the court.");
    }
    static void FinishCourt(Transform town, Transform group, Terrain terrain){
        var market=GameObject.Find("10 Watch roofs/Market").transform;
        // Replace only the three loose internal hurdles. The repair line and
        // both watch platforms keep their existing approaches and defences.
        foreach(var hurdle in market.Cast<Transform>().Where(t=>t.name.Contains("Barbed") && Abs(t.position.z-469)<2 && Abs(t.position.x-2070)<22)){
            var p=hurdle.position;
            var rail=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CourtArt+"HitchRail.fbx"),group);
            rail.name="Delivery rail";
            rail.transform.SetPositionAndRotation(Ground(p.x,p.z),Quaternion.Euler(0,hurdle.eulerAngles.y,0));
            DressKit(rail,false);
            var box=rail.AddComponent<BoxCollider>();
            box.center=new Vector3(0,.7f,0);box.size=new Vector3(5.3f,1.48f,.62f);
            Record(rail);
            hurdle.gameObject.SetActive(false);Record(hurdle.gameObject);
        }

        // Seat the brackets on the plaster. Keep the lights just outside the glass.
        Physics.SyncTransforms();
        foreach(var mount in group.Cast<Transform>().Where(a=>a.name=="Lantern" && a.eulerAngles.y<1)){
            var lamp=group.Cast<Transform>().Where(a=>a.name=="Porch light").OrderBy(a=>Vector3.Distance(mount.position,a.position)).First();
            var p=mount.position;
            if(Physics.Raycast(p+Vector3.forward*2,Vector3.back,out var wall,3,~0,QueryTriggerInteraction.Ignore)){
                mount.position=wall.point-Vector3.forward*.04f;
                Record(mount.gameObject);
                lamp.position=mount.position+Vector3.forward*.99f;
            }
        }
        // Lanterns hang off the road-facing corners of the two timber platforms.
        foreach(var tower in town.Cast<Transform>().Where(t=>t.name.Contains("Timber_Plat"))){
            var p=tower.position;
            int sign=p.x<2070?1:-1;
            var axis=Quaternion.Euler(0,tower.eulerAngles.y,0);
            var towardRoad=axis*Vector3.right*sign;
            var origin=p+Vector3.up*3.26f+towardRoad*6;
            var body=tower.GetComponentInChildren<MeshCollider>();
            RaycastHit contact=default;
            for(int j=0;j<28;j++){
                var ray=new Ray(origin-axis*Vector3.forward*(3.7f-.055f*j),-towardRoad);
                if(!body.Raycast(ray,out var hit,4))continue;
                if(contact.collider==null || hit.distance<contact.distance)contact=hit;
            }
            if(contact.collider==null)continue;
            var lamp=Object.Instantiate(group.Find("Lantern").gameObject,group);
            lamp.name="Watch light";
            lamp.transform.SetPositionAndRotation(contact.point-towardRoad*.13f,Quaternion.LookRotation(towardRoad));
            lamp.transform.localScale=Vector3.one*1.15f;
        }

        // Small pockets of grass where hooves and boots seldom pass.
        float step=ground.size.x/ground.detailWidth;
        int sx=(int)(2040/step),sz=(int)(421/step);
        var grass=ground.GetDetailLayer(sx,sz,24,26,0);
        var scrub=ground.GetDetailLayer(sx,sz,24,26,1);
        void Pocket(float x,float z,int blades,int brush=0){
            int i=(int)(x/step)-sx,j=(int)(z/step)-sz;
            float a=(sx+i+.5f)*step,b=(sz+j+.5f)*step;
            float gap=EdgeGap(Foundations,a,b);
            if(gap>2.94f)grass[j,i]=blades;
            if(brush>0 && gap>4.96f)scrub[j,i]=brush;
        }
        Pocket(2052,472,15,3);Pocket(2056,470,11);Pocket(2059,470,6);
        Pocket(2085,471,16,3);Pocket(2082,470,9);Pocket(2088,474,12);
        Pocket(2087,480,15,3);Pocket(2084,481,8);Pocket(2054,480,16,3);
        Pocket(2050,482,15,2);Pocket(2058,482,9);Pocket(2051,478,8);
        Pocket(2063,473,7);Pocket(2060,466,6);Pocket(2062,462,7);
        Pocket(2084,449,9);Pocket(2089,451,13,2);Pocket(2088,457,14);
        Pocket(2087,439,12,2);Pocket(2081,437,6);Pocket(2083,434,11);
        Pocket(2051,439,13,2);Pocket(2054,442,7);Pocket(2062,433,9);
        Pocket(2065,431,12,2);Pocket(2077,433,8);Pocket(2077,429,12,2);
        Pocket(2075,425,6);Pocket(2099,444,9);Pocket(2103,444,10);
        ground.SetDetailLayer(sx,sz,0,grass);
        ground.SetDetailLayer(sx,sz,1,scrub);
        terrain.Flush();
        EditorUtility.SetDirty(ground);
        AssetDatabase.SaveAssetIfDirty(ground);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}}
