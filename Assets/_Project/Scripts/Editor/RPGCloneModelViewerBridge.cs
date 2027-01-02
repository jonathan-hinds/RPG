using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

// Read-only snapshot for the standalone scenery viewer. No scene saves or asset imports.
[InitializeOnLoad]
public static class RPGCloneModelViewerBridge
{
    const string ScenePath = "Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity";
    static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "RPGClone3DAssets", "ModelViewer", "data");
    static double nextPoll;
    static RPGCloneModelViewerBridge() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        nextPoll = EditorApplication.timeSinceStartup + 1;
        var request = Path.Combine(Home, "sync.request");
        if (!File.Exists(request)) return;
        try {
            var token = File.ReadAllText(request).Trim();
            File.Delete(request);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) throw new Exception("Open Razorcrag Highlands in Unity, then sync again.");
            Export(scene);
            File.WriteAllText(Path.Combine(Home,"complete"),token);
        } catch(Exception e) { File.WriteAllText(Path.Combine(Home,"sync.error"), e.ToString()); }
    }
    static string Hierarchy(Transform t) => t.parent ? Hierarchy(t.parent) + "/" + t.name : t.name;
    static Mesh Geometry(Renderer r) => r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;

    [Serializable] class Catalog {
        public string project, scene, created;
        public bool unsaved;
        public List<Item> items = new();
    }
    [Serializable] class Item {
        public string id, path, label, category;
        public int triangles, painted;
        public string[] sources;
        public List<Place> places = new();
        public List<Part> parts = new();
    }
    [Serializable] class Place {
        public string name;
        public float x,y,z;
        public Place(Transform t) {
            name=Hierarchy(t);
            var p=t.position;
            x=p.x;y=p.y;z=p.z;
        }
    }
    [Serializable] class Part {
        public string mesh;
        public float[] matrix;
        public Surface[] materials;
    }
    [Serializable] class Surface {
        public string name, color, texture, shader;
        public float sx=1, sy=1, ox, oy, cut;
    }
    class Cache {
        readonly Dictionary<Mesh,string> meshes = new();
        readonly Dictionary<Material,Surface> materials = new();
        readonly Dictionary<Texture,string> textures = new();
        readonly string folder=Directory.CreateDirectory(Path.Combine(Home,"cache")).FullName;
        string Write(byte[] bytes,string extension,string overrideName=null) {
            var name=overrideName??(Hash128.Compute(bytes).ToString()+extension);
            var target=Path.Combine(folder,name);
            if(!File.Exists(target)) {
                File.WriteAllBytes(target+".tmp",bytes);
                File.Move(target+".tmp",target);
            }
            return name;
        }
        string TextureFile(Texture source) {
            if(textures.TryGetValue(source,out var hit))return hit;
            // Imported textures can be shared by many models. Reuse the GPU readback
            // only when the exact texture and its import dependencies are unchanged.
            string sourcePath = AssetDatabase.GetAssetPath(source);
            string cached = null;
            if(sourcePath.StartsWith("Assets/") &&
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long local)){
                cached=Hash128.Compute("v1/"+guid+"/"+local+"/"+AssetDatabase.GetAssetDependencyHash(sourcePath)+"/"+QualitySettings.activeColorSpace).ToString()+".png";
                if(File.Exists(Path.Combine(folder,cached)))return textures[source]=cached;
            }
            float scale=Mathf.Min(1f,1536f/Mathf.Max(source.width,source.height));
            int w=Mathf.Max(1,Mathf.RoundToInt(source.width*scale)),h=Mathf.Max(1,Mathf.RoundToInt(source.height*scale));
            var prior=RenderTexture.active;
            var temp=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var copy=new Texture2D(w,h,TextureFormat.RGBA32,false);
            bool previous=GL.sRGBWrite;
            try {
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(source,temp);
                RenderTexture.active=temp;
                copy.ReadPixels(new Rect(0,0,w,h),0,0,false);
                return textures[source]=Write(copy.EncodeToPNG(),".png",cached);
            } finally {
                GL.sRGBWrite=previous;
                RenderTexture.active=prior;
                RenderTexture.ReleaseTemporary(temp);
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }
        Surface Describe(Material m) {
            if(!m) return new Surface {color="bbbbbb"};
            if(materials.TryGetValue(m,out var hit))return hit;
            var c=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):m.HasProperty("_Color")?m.GetColor("_Color"):Color.white;
            var surface = new Surface { name=m.name, shader=m.shader.name, color=ColorUtility.ToHtmlStringRGB(c) };
            foreach(var key in new[]{"_BaseMap","_MainTex","_BaseColorMap","_Albedo","_SteepTex","_Paint","_AlbedoTex"}) {
                if(!m.HasProperty(key) || !(m.GetTexture(key) is Texture2D tex)) continue;
                surface.texture=TextureFile(tex);
                var scale=m.GetTextureScale(key); var offset=m.GetTextureOffset(key);
                surface.sx=scale.x; surface.sy=scale.y;surface.ox=offset.x;surface.oy=offset.y;
                if(m.IsKeywordEnabled("_ALPHATEST_ON") || m.renderQueue>=2450)
                    surface.cut=m.HasProperty("_Cutoff")?m.GetFloat("_Cutoff"):.35f;
                break;
            }
            return materials[m]=surface;
        }
        string MeshFile(Mesh mesh) {
            if(meshes.TryGetValue(mesh,out var hit))return hit;
            using var stream=new MemoryStream();
            using var output=new BinaryWriter(stream);
            var vs=mesh.vertices; var normals=mesh.normals; var uv=mesh.uv;
            output.Write(vs.Length);
            output.Write(mesh.subMeshCount);
            foreach(var v in vs){output.Write(v.x);output.Write(v.y);output.Write(v.z);}
            for(int i=0;i<vs.Length;i++){
                var n=i<normals.Length?normals[i]:Vector3.up;
                output.Write(n.x);output.Write(n.y);output.Write(n.z);
            }
            for(int i=0;i<vs.Length;i++){
                var u=i<uv.Length?uv[i]:Vector2.zero;
                output.Write(u.x);output.Write(u.y);
            }
            var colors=mesh.colors32;
            output.Write(colors.Length);
            foreach(var color in colors){output.Write(color.r);output.Write(color.g);output.Write(color.b);output.Write(color.a);}
            for(int i=0;i<mesh.subMeshCount;i++){
                var indices=mesh.GetTriangles(i);
                output.Write(indices.Length);
                foreach(var index in indices)output.Write(index);
            }
            return meshes[mesh]=Write(stream.ToArray(),".bin");
        }
        public void Add(Item item,Renderer r,Matrix4x4 matrix) {
            var mesh=Geometry(r);
            var mats=r.sharedMaterials;
            item.parts.Add(new Part {
                mesh=MeshFile(mesh),matrix=Enumerable.Range(0,16).Select(i=>matrix[i]).ToArray(),
                materials=Enumerable.Range(0,mesh.subMeshCount).Select(i=>Describe(mats.Length>0?mats[Math.Min(i,mats.Length-1)]:null)).ToArray()
            });
            for(int i=0;i<mesh.subMeshCount;i++)item.triangles+=(int)mesh.GetIndexCount(i)/3;
        }
    }

    static readonly HashSet<string> Entities = new() {
        "MMOCharacterIdentity","MMOEnemyController","MMOPlayerMotor","MMOCombatant","MMOQuestNpc",
        "MMONpcVisualAuthoring","MMOStandardNpcIdentity","MMOVendorNpc","MMOEquipmentVisualInstance",
        "MMOAppearanceVisualInstance","MMOQuestWorldInteractable"
    };
    static bool Entity(Renderer r) => r.GetComponentsInParent<MonoBehaviour>(true).Any(c=>c &&
        (Entities.Contains(c.GetType().Name) || c.GetType().Name.StartsWith("MMOQuestWorld")));
    static string Title(string s) => System.Text.RegularExpressions.Regex.Replace(s.Replace('_',' '),@"(?<=[a-z])(?=[A-Z])"," ");
    static readonly Dictionary<string,string> Names = new() {
        {"Platform","Timber Platform"},{"Tent","Spiked Canopy"},{"Windmill","Timber Windmill"},
        {"BonesSkill","Horned Skull"},{"BonesMisc","Scattered Bones"},{"BonesRibs","Fossilized Horns"},
        {"BonesSpine","Dragonbone Fossil"},{"Bucket","Wooden Bucket"},{"Barrel","Wooden Barrel"},
        {"Crate","Wooden Crate"},{"PikeBarrel","Barrel of Spears"},{"Barricade","Timber Barricade"},
        {"CampFireCauldran","Campfire Cauldron"},{"Wheel Barrow","Wooden Cart"},{"Well","Stone Well"},
        {"Fountain","Stone Fountain"},{"Forge","Infernal Forge"},{"CAVE","Cave"},
        {"HouseTest","Clay House"},{"HouseTest3","Clay House 3"},{"HouseTwoStory","Two-Story House"},
        {"scenictree_Optimized","Scenic Tree 1"},{"scenictree2_Optimized","Scenic Tree 2"},{"scenictree3_Optimized","Scenic Tree 3"}
    };
    static string Category(string path,string stem) {
        if(path.Contains("Scenic Trees")||stem.EndsWith("reeds"))return "Foliage";
        if(path.Contains("/Water/"))return "Water";
        if(stem=="Roadworks"||stem=="BreachStone")return "Earthworks";
        if(stem.StartsWith("Shelf ")||stem=="CAVE"||stem=="Bankwork")return "Landscape";
        if(path.Contains("/House/")||path.Contains("/Buildings/")||
           "Breach,Bunkhouse,Curtain,CustomsRuin,DryingShed,FallenPier,SignalWatch,Smokery,Spillway,Tollgate,TollFrame,BellKiln,DryingCourt,MotherKiln,PitKiln,QuenchSpan,RibGate,Roundhouse,Stavewall,DrapersRoof,North Watch,Lair,LeanTo".Split(',').Contains(stem))
            return "Structures";
        return "Props";
    }
    static void Export(Scene scene) {
        var roots=scene.GetRootGameObjects();
        var catalog=new Catalog {project=Directory.GetParent(Application.dataPath).FullName,scene=scene.path,
            created=DateTime.UtcNow.ToString("o"),unsaved=scene.isDirty};
        var cache=new Cache();
        // A distant renderer is a representation of the same placement.
        var lower=new HashSet<Renderer>();
        foreach(var group in roots.SelectMany(g=>g.GetComponentsInChildren<LODGroup>())){
            var levels=group.GetLODs();
            foreach(var level in levels.Skip(1))lower.UnionWith(level.renderers);
            if(levels.Length>0)lower.ExceptWith(levels[0].renderers);
        }
        var candidates=roots.SelectMany(g=>g.GetComponentsInChildren<Renderer>())
            .Where(r=>r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer) && !lower.Contains(r) &&
                r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly && Geometry(r) && !Entity(r))
            .Select(r=>new {r,mesh=Geometry(r),source=AssetDatabase.GetAssetPath(Geometry(r))}).ToArray();
        var groups=new Dictionary<string,Dictionary<Transform,List<Renderer>>>();
        foreach(var batch in candidates.Where(v=>v.source.StartsWith("Assets/")).GroupBy(v=>v.source)){
            var source=batch.Key;
            var stem=Path.GetFileNameWithoutExtension(source);
            bool parts=source.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase) && batch.Select(v=>v.mesh).Distinct().Skip(1).Any();
            foreach(var v in batch){
                var root=v.r.transform;
                string path=source, suffix="", title=stem;
                if(source.StartsWith("Assets/Scenic Trees/")){
                    var prefab=PrefabUtility.GetNearestPrefabInstanceRoot(v.r.gameObject);
                    if(prefab){
                        root=prefab.transform;
                        path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(prefab);
                        title=Path.GetFileNameWithoutExtension(path);
                    }
                } else if(parts && root.parent) {
                    var prefab=PrefabUtility.GetNearestPrefabInstanceRoot(v.r.gameObject);
                    root=prefab ? prefab.transform : root.parent;
                } else if(source.EndsWith(".asset")){
                    // A generated .asset can hold dozens of independently placed meshes.
                    if(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(v.mesh,out string _,out long local))suffix=":"+local;
                    if(stem=="Roadworks"||stem=="BreachStone"||stem=="Graveyards")
                        title=v.mesh.name==stem?root.name:v.mesh.name;
                }
                string id=AssetDatabase.AssetPathToGUID(path)+suffix;
                if(!groups.TryGetValue(id,out var placements)){
                    groups[id]=placements=new();
                    if(stem.StartsWith("Meshy_AI_"))title=Path.GetFileName(Path.GetDirectoryName(source));
                    if(stem=="Breach")title=Path.GetFileName(Path.GetDirectoryName(source))+" Breach";
                    catalog.items.Add(new Item {id=id,path=path,label=Names.TryGetValue(title,out var label)?label:Title(title),category=Category(path,stem)});
                }
                if(!placements.TryGetValue(root,out var renderers)) placements[root]=renderers=new();
                renderers.Add(v.r);
            }
        }
        foreach(var item in catalog.items){
            var placements=groups[item.id];
            item.places=placements.Keys.Select(t=>new Place(t)).ToList();
            var sample=placements.OrderByDescending(p=>p.Value.Count).First();
            item.sources=sample.Value.Select(r=>AssetDatabase.GetAssetPath(Geometry(r))).Distinct().ToArray();
            var center=Matrix4x4.Translate(-sample.Key.position);
            foreach(var r in sample.Value)cache.Add(item,r,center*r.localToWorldMatrix);
        }
        // Trail clue props are hand-built from primitives. Keep each assembly together.
        foreach(var set in candidates.Where(v=>v.source=="Library/unity default resources" &&
            Hierarchy(v.r.transform).Contains("/Trail clues/")).GroupBy(v=>v.r.transform.parent)){
            // Repeated clues have ground-conforming heights and location-specific root names.
            var label=set.Key.name switch {
                "Reed nest" or "Hill nest" => "Nest and Shells",
                "Dry bank" or "Reed crossing" => "Boot Prints",
                "Dry Falls lookout" => "Lookout Cairn",
                "Patrol camp" => "Patrol Camp",
                _ => set.Key.name
            };
            string id="trail:"+label;
            var existing=catalog.items.Find(m=>m.id==id);
            if(existing!=null){existing.places.Add(new Place(set.Key));continue;}
            var item=new Item {id=id,path=scene.path,label=label,category="Props"};
            item.places.Add(new Place(set.Key));
            foreach(var v in set)cache.Add(item,v.r,Matrix4x4.Translate(-set.Key.position)*v.r.localToWorldMatrix);
            catalog.items.Add(item);
        }
        foreach(var terrain in roots.SelectMany(g=>g.GetComponentsInChildren<Terrain>())){
            var data=terrain.terrainData;
            var layers=data.detailPrototypes;
            for(int i=0;i<layers.Length;i++){
                var go=layers[i].prototype;
                if(!go)continue;
                int count=0;
                foreach(int n in data.GetDetailLayer(0,0,data.detailWidth,data.detailHeight,i))count+=n;
                if(count==0)continue;
                var path=AssetDatabase.GetAssetPath(go);
                var item=new Item {id=AssetDatabase.AssetPathToGUID(path),path=path,label=Title(go.name.Replace("Classic_","")),category="Foliage",painted=count};
                item.places.Add(new Place(terrain.transform){name=Hierarchy(terrain.transform)+" / "+go.name});
                foreach(var r in go.GetComponentsInChildren<MeshRenderer>())if(r.enabled&&Geometry(r))cache.Add(item,r,r.localToWorldMatrix);
                if(item.parts.Count>0)catalog.items.Add(item);
            }
        }
        foreach(var repeated in catalog.items.GroupBy(i=>i.label).Where(g=>g.Count()>1)){
            int index=0;
            foreach(var item in repeated.OrderBy(i=>i.id)){
                string area=Path.GetFileNameWithoutExtension(item.path);
                item.label+=" · "+(area=="BreachStone"?"Breach":area=="Roadworks"?"Hollow":area);
                if(repeated.Count(i=>i.path==item.path)>1)item.label+=" "+(++index);
            }
        }
        if(catalog.items.Count==0 || catalog.items.GroupBy(m=>m.id).Any(g=>g.Count()>1))throw new Exception("Invalid or empty scene snapshot.");
        var target=Path.Combine(Home,"catalog.json");
        File.WriteAllText(target+".tmp",JsonUtility.ToJson(catalog));
        if(File.Exists(target)) File.Replace(target+".tmp",target,null);
        else File.Move(target+".tmp",target);
    }
}
