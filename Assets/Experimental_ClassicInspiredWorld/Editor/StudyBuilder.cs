using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using RPGClone.World;
using RPGClone.Enemies;
using RPGClone.Quests;
using RPGClone.Characters;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    static TerrainData ground;
    static readonly Dictionary<string,Transform> groups=new();
    static readonly Dictionary<string,GameObject> actors=new();
    static readonly Dictionary<string,GameObject> templates=new();
    static readonly Dictionary<int,GameObject> models=new();
    static Material rock;
    static Mesh[] mesas;
    static int serial;
    static float Num(string value)=>float.Parse(value,CultureInfo.InvariantCulture);
    static Transform Group(string path){
        if(groups.TryGetValue(path,out var t))return t;
        int slash=path.LastIndexOf('/');
        t=new GameObject(path.Substring(slash+1)).transform;
        if(slash>=0)t.SetParent(Group(path.Substring(0,slash)),false);
        return groups[path]=t;
    }
    static Vector3 Ground(float x,float z)=>new Vector3(x,ground.GetInterpolatedHeight(x/3072,z/3072),z);
    static T Save<T>(T a,string name) where T:Object{
        AssetDatabase.CreateAsset(a,Folder+name);
        AssetDatabase.SaveAssetIfDirty(a);
        return a;
    }
    static void Land(Terrain old){
        var src=old.terrainData;
        ground=new TerrainData {heightmapResolution=2049,alphamapResolution=2048,baseMapResolution=1024,size=new Vector3(3072,400,3072)};
        ground.terrainLayers=src.terrainLayers;
        var h=new float[2049,2049];var a=new float[2048,2048,4];
        Buffer.BlockCopy(File.ReadAllBytes(Work+"height"),0,h,0,h.Length*4);
        Buffer.BlockCopy(File.ReadAllBytes(Work+"paint"),0,a,0,a.Length*4);
        ground.SetHeights(0,0,h);ground.SetAlphamaps(0,0,a);
        var profile=AssetDatabase.LoadAssetAtPath<RPGClone.World.Foliage.MMOClassicGrassFoliageProfile>(GrassProfile);
        int[,] Mask(int i){
            var m=new int[2048,2048];var b=File.ReadAllBytes(Work+"grass"+i);
            for(int j=0;j<b.Length;j++)m[j>>11,j&2047]=b[j];
            return m;
        }
        PaintStarterCover(src,ground,profile,2048,Mask,src.detailPrototypes.Take(7).Select(d=>d.prototype.name).ToArray(),Array.Empty<Transform>());
        var soil=new Material(old.materialTemplate){shader=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Highland.shader")};
        soil.SetColor("_PathTint",new Color(1.12f,1.04f,.94f));
        soil.SetFloat("_MacroVariationStrength",.51f);
        soil.SetFloat("_SteepTilingSize",23);
        rock=new Material(old.materialTemplate);
        rock.SetTexture("_FlatTex",rock.GetTexture("_SteepTex"));rock.SetFloat("_FlatTilingSize",21);
        rock.SetFloat("_SteepTilingSize",24);rock.SetFloat("_FlatVariationBlendStrength",.15f);
        rock.SetColor("_SteepTint",new Color(.94f,.85f,.81f));
        Save(soil,"Highland.mat");Save(rock,"Ochre shelf.mat");
        Save(ground,"Highland.asset");
        var t=Terrain.CreateTerrainGameObject(ground).GetComponent<Terrain>();
        t.name="Razorcrag Highlands";t.transform.SetParent(Group("00 Land"));t.materialTemplate=soil;
        t.basemapDistance=1100;ApplyCoverSettings(t,profile);
        t.drawInstanced=old.drawInstanced;t.shadowCastingMode=old.shadowCastingMode;t.Flush();
        mesas=Enumerable.Range(0,6).Select(Mesa).ToArray();
    }
    // Fractured ledges, with connected sloped shoulders. Shared meshes and the project's triplanar cliff surface.
    static Mesh Mesa(int n){
        var rng=new System.Random(420+n);
        float R()=>(float)rng.NextDouble();
        int count=9+n;
        var vs=new List<Vector3>();var tri=new List<int>();
        var shape=Enumerable.Range(0,count).Select(i=>.8f+R()*.35f).ToArray();
        var edges=new[]{(-1.1f,1.16f),(.04f,1.08f),(.27f,.94f),(.33f,.82f),(.38f,.91f),(.70f,.79f),(.73f,.68f),(.81f,.74f),(.97f,.66f),(1f,.52f)};
        float lean=.26f*R()-.13f;
        for(int j=0;j<edges.Length;j++) for(int i=0;i<count;i++){
            float ang=2*Mathf.PI*i/count;
            var (y,r)=edges[j];r*=shape[i]+R()*.066f;
            float x=r*Mathf.Cos(ang),z=r*Mathf.Sin(ang);
            vs.Add(new Vector3(x+lean*y,y+x*(n%3==0?.22f:.065f)+z*.056f+R()*.025f,z*(.67f+.05f*n)));
            if(j==0)continue;
            int a=j*count+i,b=j*count+(i+1)%count;
            tri.AddRange(new[]{a-count,a,b,b,b-count,a-count});
        }
        int top=vs.Count-count;
        for(int i=1;i<count-1;i++)tri.AddRange(new[]{top,top+i+1,top+i,0,i,i+1});
        var m=new Mesh{vertices=vs.ToArray(),triangles=tri.ToArray()};m.RecalculateNormals();m.RecalculateBounds();
        return Save(m,"Shelf "+n+".asset");
    }
    static void Prepare(Scene s){
        var roots=s.GetRootGameObjects();
        var old=All<Terrain>().First(t=>t.name=="Orcish Starter Valley Terrain");
        var npcs=All<MMOStandardNpcIdentity>().Select(n=>n.gameObject);
        foreach(var g in npcs.Concat(All<MMOQuestWorldInteractable>().Select(q=>q.gameObject)).ToArray()){
            g.transform.SetParent(Group("04 People"),true);actors.Add(g.name,g);
        }
        foreach(var e in All<MMOEnemyController>().ToArray()){
            if(!e.Definition || templates.ContainsKey(e.Definition.name))continue;
            templates[e.Definition.name]=e.gameObject;
            e.transform.SetParent(Group("06 Territories"),true);
        }
        var mk=new Dictionary<string,Vector2>{{"PlayerSpawn",new(2070,445)},{"AshCanyon",new(492,1310)},{"BristlebackField",new(1780,600)},{"SmolderingCave",new(360,1320)}};
        foreach(var m in All<WorldRegionMarker>().ToArray()){
            var p=mk[m.name];m.transform.SetParent(Group("01 Roads/Markers"),false);m.transform.position=Ground(p.x,p.y);
        }
        var keep=new[]{"00 Land","Player","Main Camera","Zone Service","HUD Canvas","EventSystem","Sun","Global Volume","Ambient Dust - Starter Valley"};
        foreach(var g in roots){
            if(!g || g.transform.parent || g==old.gameObject || keep.Contains(g.name))continue;
            Object.DestroyImmediate(g);
        }
        Object.DestroyImmediate(old.gameObject);
        var player=roots.First(g=>g&&g.name=="Player");
        player.transform.SetPositionAndRotation(Ground(2070,445)+Vector3.up*.06f,Quaternion.identity);
        var cam=All<Camera>().First(x=>x.name=="Main Camera");
        cam.transform.SetPositionAndRotation(Ground(2070,437)+Vector3.up*4.3f,Quaternion.Euler(10,0,0));
        cam.farClipPlane=1000;
        All<Transform>().First(t=>t.name=="Ambient Dust - Starter Valley").position=player.transform.position;
        var zone=ScriptableObject.CreateInstance<MMOZoneDefinition>();
        zone.Configure("razorcrag_study","Razorcrag Highlands",new Bounds(new Vector3(1536,200,1536),new Vector3(3072,400,3072)));
        Save(zone,"Highlands zone.asset");
        var service=new SerializedObject(All<MMOZoneService>().Single());
        service.FindProperty("zones").GetArrayElementAtIndex(0).objectReferenceValue=zone;
        service.FindProperty("currentZone").objectReferenceValue=zone;service.ApplyModifiedPropertiesWithoutUndo();
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogColor=new Color(.79f,.59f,.43f);RenderSettings.fogStartDistance=55;RenderSettings.fogEndDistance=635;
        var sun=All<Light>().First(l=>l.name=="Sun");sun.transform.rotation=Quaternion.Euler(38,-39,0);sun.intensity=1.46f;
        sun.shadows=LightShadows.Soft;sun.shadowStrength=.8f;
    }
    static void Record(GameObject g){
        if(PrefabUtility.IsPartOfPrefabInstance(g)){
            PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(g);
        }
    }
    static void Place(string row){
        var a=row.Split('\t');string k=a[1];var parent=Group(a[0]);var p=Ground(Num(a[2]),Num(a[3]));var rot=Quaternion.Euler(0,Num(a[4]),0);
        float s=Num(a[5]),offset=Num(a[6]);GameObject g;
        if(k.StartsWith("@")){
            g=actors[k.Substring(1)];actors.Remove(g.name);
            g.transform.SetParent(parent,true);g.transform.SetPositionAndRotation(p+Vector3.up*offset,rot);Record(g);return;
        }
        if(k.StartsWith("!")){
            string id=k.Substring(1);
            var original=templates[id=="Bristleback_Docile"?"Bristleback_Aggressive":id];
            g=Object.Instantiate(original,parent);g.name=id+" "+(++serial).ToString("D3");
            g.transform.SetPositionAndRotation(p,rot);
            var so=new SerializedObject(g.GetComponent<MMOEnemyController>());
            so.FindProperty("stableSpawnId").stringValue=System.Guid.NewGuid().ToString("N");
            so.FindProperty("drawDebugGizmos").boolValue=false;
            if(id=="Bristleback_Docile")so.FindProperty("definition").objectReferenceValue=AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>("Assets/_Project/Configs/Enemies/"+id+".asset");
            so.ApplyModifiedPropertiesWithoutUndo();Record(g);return;
        }
        if(k=="rock"){
            g=new GameObject("Weathered shelf",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
            var m=mesas[(int)(p.x+p.z)%mesas.Length];
            g.GetComponent<MeshFilter>().sharedMesh=m;g.GetComponent<MeshRenderer>().sharedMaterial=rock;
            g.GetComponent<MeshCollider>().sharedMesh=m;g.transform.SetParent(parent,false);
            g.transform.SetPositionAndRotation(p,rot);g.transform.localScale=new Vector3(s,offset,s);return;
        }
        int i=int.Parse(k);
        if(i>=36){Plant(i,parent,p,rot);return;}
        if(i>=7&&i<=9)throw new InvalidDataException("Regenerate the layout with the scenic tree placement file.");
        g=(GameObject)PrefabUtility.InstantiatePrefab(models[i],parent);
        var t=g.transform;t.localScale*=s;t.rotation=rot*t.rotation;t.position=p;
        {
            var b=BoundsOf(g);
            if(i==13){
                t.position+=p-b.center+Vector3.up*1.19f*s;
                var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=rock;PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }else{
                t.position+=p-b.center+Vector3.up*(b.extents.y-(i==32?.42f:i==14||i==17?.25f:.06f)*s);
            }
            if(i==14||i==17){
                var box=g.AddComponent<BoxCollider>();var bounds=BoundsOf(g);
                box.center=t.InverseTransformPoint(bounds.center);
                
                box.size=new Vector3(15,12,11)/models[i].transform.localScale.x;
            }else foreach(var f in g.GetComponentsInChildren<MeshFilter>()){
                if(f.sharedMesh&&!f.GetComponent<Collider>())f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            }
        }
        Record(g);
    }
    static void CheckScene(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().path!=Target)
            throw new InvalidOperationException("Open the isolated study alone in Edit Mode.");
    }
    [MenuItem(Menu+"Construct new study")]
    public static void Construct(){
        if(File.Exists(Target)||SceneManager.sceneCount!=1||EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().path!=Source||SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Requires a clean open source and a new destination.");
        if(!File.Exists(Work+"places.tsv")||!AssetDatabase.CopyAsset(Source,Target))throw new IOException("Missing placements or unable to create the scene copy.");
        var s=EditorSceneManager.OpenScene(Target);CheckScene();
        groups.Clear();actors.Clear();templates.Clear();models.Clear();serial=0;
        var paths=Models().Take(39).ToArray();
        if(!paths[13].EndsWith("/CAVE.fbx")||!paths[17].EndsWith("HouseTwoStory.fbx")||!paths[38].Contains("scenictree3_"))throw new Exception("Model list changed. Review the survey.");
        for(int i=0;i<39;i++)models[i]=AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
        Land(All<Terrain>().First(t=>t.name=="Orcish Starter Valley Terrain"));
        Prepare(s);
        foreach(string row in File.ReadLines(Work+"places.tsv"))Place(row);
        if(actors.Count>0)throw new Exception(string.Join(",",actors.Keys));
        foreach(var g in templates.Values)Object.DestroyImmediate(g);
        foreach(var route in File.ReadLines(Work+"roads.tsv").Select(line=>line.Split('\t')).GroupBy(t=>t[0])){
            var node=Group("01 Roads/"+route.Key);
            int j=0;foreach(var a in route.Where((x,i)=>i%6==0)){
                var t=new GameObject("Bend "+(++j)).transform;t.SetParent(node);t.position=Ground(Num(a[1]),Num(a[2]));
            }
        }
        var surface=Group("00 Land/Navigation").gameObject.AddComponent<NavMeshSurface>();
        surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.collectObjects=CollectObjects.All;
        surface.overrideVoxelSize=true;surface.voxelSize=.36f;surface.minRegionArea=15;
        EditorSceneManager.MarkSceneDirty(s);
        if(!EditorSceneManager.SaveScene(s,Target))throw new IOException("Study save failed");
        File.WriteAllText(Work+"built.txt",s.rootCount+" roots, "+serial+" creatures");
    }
    [MenuItem(Menu+"Bake study navigation")]
    static void Bake(){
        CheckScene();var s=SceneManager.GetActiveScene();
        Physics.SyncTransforms();var surface=All<NavMeshSurface>().Single();
        Directory.CreateDirectory(Work);
        var data=AssetDatabase.LoadAssetAtPath<NavMeshData>(Folder+"Highland navigation.asset");
        if(data){
            // Update the existing asset in place so rebaking never deletes a referenced file.
            if(surface.navMeshData!=data){
                surface.RemoveData();surface.navMeshData=data;surface.AddData();
                EditorSceneManager.MarkSceneDirty(s);
            }
            surface.UpdateNavMesh(data).completed+=_=>{
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssetIfDirty(data);
                File.WriteAllText(Work+"baked.txt",DateTime.Now.ToString());
            };
            return;
        }
        surface.BuildNavMesh();
        if(!surface.navMeshData)throw new Exception("Bake failed");
        Save(surface.navMeshData,"Highland navigation.asset");
        EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s,Target);
        File.WriteAllText(Work+"baked.txt",DateTime.Now.ToString());
    }
}
}
