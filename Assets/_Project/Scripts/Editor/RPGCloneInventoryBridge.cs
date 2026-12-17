// Read-only editor bridge for the external RPG Clone Creature Inventory desktop app.
// Reads imported meshes and animation curves; assembles dressed humans only in an isolated preview scene.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class RPGCloneInventoryBridge
{
    [Serializable] public class Request { public string token; public string home; public Entry[] entries; public bool includeEquipment; }
    [Serializable] public class Entry { public string id; public string modelPath; public string signature; public ClipRequest[] clips; }
    [Serializable] public class ClipRequest { public string role; public string path; }
    [Serializable] public class Result { public string token; public bool running; public string message; public ExportResult[] entries; public Equipment[] equipment; public string panel; public string error; }
    [Serializable] public class ExportResult { public string id; public string signature; public string error; public int meshCount; public int triangles; public int boneCount; public int modelBytes; public float fps; public ClipInfo[] animations; }
    [Serializable] public class ClipInfo { public string name; public float duration; public int frames; }
    [Serializable] public class Model { public Node[] nodes; public Geometry[] meshes; public Clip[] animations; }
    [Serializable] public class Node { public string name; public string path; public int parent; public float[] position; public float[] rotation; public float[] scale; }
    [Serializable] public class Geometry { public int node; public float[] vertices; public float[] normals; public float[] uv; public int[] indices; public int[] groups; public int[] bones; public int[] skinIndex; public float[] skinWeight; public float[] bindposes; public string[] textures; }
    [Serializable] public class Clip { public string name; public float duration; public float[] times; public Channel[] channels; }
    [Serializable] public class Channel { public int node; public string property; public float[] values; }
    [Serializable] public class ItemLine {
        public string text, right, color;
        public int size;
        public float spacing;
    }
    [Serializable] public class Equipment {
        public string guid, id, name, quality, color, icon, visual, slot, type;
        public int level, sellCopper;
        public ItemLine[] lines;
    }
    // Use the same build catalog and tooltip formatter as RPG Clone. No player
    // is selected in the desktop app, so level requirements are shown neutrally.
    static void ExportEquipment(Result result)
    {
        var realm = Resources.Load<RPGClone.Multiplayer.MMORealmContent>("RPGClone/Realm/Content");
        if (!realm) throw new Exception("RPG Clone realm content is missing.");
        var theme = RPGClone.UI.MMOTooltipTheme.LoadDefault();
        result.panel = AssetDatabase.GetAssetPath(theme.PanelSprite);
        result.equipment = realm.items.Where(item => item && item.IsEquipment).Distinct().Select(item => {
            var tip = RPGClone.UI.MMOTooltipContentBuilder.BuildItem(item, theme: theme);
            return new Equipment {
                guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(item)),
                id = item.ItemId, name = tip.Title, level = item.RequiredLevel,
                quality = item.Quality.ToString(), color = "#" + ColorUtility.ToHtmlStringRGB(tip.TitleColor),
                icon = AssetDatabase.GetAssetPath(item.Icon), visual = AssetDatabase.GetAssetPath(item.EquipmentVisual),
                slot = tip.Lines[0].Text, type = tip.Lines[0].RightText, sellCopper = item.VendorValueCopper,
                lines = tip.Lines.Select(line => new ItemLine {
                    text = line.Text, right = line.RightText, size = line.FontSize, spacing = line.SpacingBefore,
                    color = "#" + ColorUtility.ToHtmlStringRGB(line.Color)
                }).ToArray()
            };
        }).ToArray();
    }

    private static double nextPoll;
    private static string lastToken;
    private static readonly string DefaultHome = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "RPGClone3DAssets", "CreatureInventory");
    static RPGCloneInventoryBridge() { EditorApplication.update += Poll; }
    static void Atomic(string path, object data) { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path + ".tmp", JsonUtility.ToJson(data)); if (File.Exists(path)) File.Delete(path); File.Move(path + ".tmp", path); }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        nextPoll = EditorApplication.timeSinceStartup + 1;
        string home = Environment.GetEnvironmentVariable("RPG_INVENTORY_HOME") ?? DefaultHome;
        Directory.CreateDirectory(Path.Combine(home,"data"));
        File.WriteAllText(Path.Combine(home,"data","unity-bridge.json"),"{\"projectPath\":\"" + Directory.GetParent(Application.dataPath).FullName.Replace("\\","/") + "\",\"updatedAt\":\"" + DateTime.UtcNow.ToString("o") + "\"}");
        string requestPath = Path.Combine(home,"data","unity-export-request.json");
        if (!File.Exists(requestPath)) return;
        try {
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(requestPath));
            if (request == null || request.token == lastToken) return;
            string completedPath=Path.Combine(home,"data","unity-export-result.json");
            if (File.Exists(completedPath)) { var completed=JsonUtility.FromJson<Result>(File.ReadAllText(completedPath)); if (completed.token==request.token && !completed.running) { lastToken=request.token; return; } }
            // Requests can write only within this inventory's model directory.
            if (Path.GetFullPath(request.home).TrimEnd(Path.DirectorySeparatorChar) != Path.GetFullPath(home).TrimEnd(Path.DirectorySeparatorChar)) return;
            lastToken = request.token;
            var results = new List<ExportResult>();
            string resultPath = Path.Combine(home,"data","unity-export-result.json");
            foreach (var entry in request.entries ?? Array.Empty<Entry>()) {
                Atomic(resultPath,new Result { token=request.token,running=true,message="Exporting " + entry.id,entries=results.ToArray() });
                try { results.Add(Export(entry,home)); }
                catch (Exception error) { results.Add(new ExportResult { id=entry.id,error=error.ToString() }); }
            }
            var completedResult = new Result {token=request.token, entries=results.ToArray(), message="Unity inventory export complete."};
            if (request.includeEquipment) {
                try { ExportEquipment(completedResult); }
                catch (Exception error) { completedResult.error=error.Message; }
            }
            Atomic(resultPath,completedResult);
        } catch (Exception error) { Debug.LogWarning("Creature inventory bridge: " + error.Message); }
    }
    static float[] V(Vector3 value) { return new[] { value.x,value.y,value.z }; }
    static float[] Q(Quaternion value) { return new[] { value.x,value.y,value.z,value.w }; }
    static ExportResult Export(Entry entry, string home)
    {
        if (string.IsNullOrEmpty(entry.id) || entry.id.Any(c=>!char.IsLetterOrDigit(c) && c!='-')) throw new Exception("Invalid inventory ID");
        if (string.IsNullOrEmpty(entry.modelPath) || !entry.modelPath.StartsWith("Assets/")) throw new Exception("No game model assigned to this enemy definition.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.modelPath);
        if (!prefab) throw new Exception("Model could not be loaded: " + entry.modelPath);
        if (!prefab.GetComponent<RPGClone.Enemies.MMOHumanBandit>()) return ReadModel(entry,home,prefab,false);
        var preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        try {
            var actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            actor.GetComponent<RPGClone.Characters.MMONpcVisualAuthoring>().ApplySelections();
            actor.GetComponent<RPGClone.Player.MMOPlayerEquipmentVisuals>().SetAttachmentPresentationOverride(
                RPGClone.Characters.MMOEquipmentAttachmentPresentationState.Ready);
            return ReadModel(entry,home,actor,true);
        } finally {
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
        }
    }
    static ExportResult ReadModel(Entry entry,string home,GameObject prefab,bool human)
    {
        var transforms = prefab.GetComponentsInChildren<Transform>(true);
        var map = transforms.Select((t,i)=>new {t,i}).ToDictionary(v=>v.t,v=>v.i);
        var paths = transforms.GroupBy(t=>AnimationUtility.CalculateTransformPath(t,prefab.transform)).ToDictionary(g=>g.Key,g=>map[g.First()]);
        var nodes = transforms.Select(t=>new Node { name=t.name,path=AnimationUtility.CalculateTransformPath(t,prefab.transform),parent=t==prefab.transform?-1:map[t.parent],position=V(t.localPosition),rotation=Q(t.localRotation),scale=V(t.localScale) }).ToArray();
        var meshes = new List<Geometry>(); int triangles=0;
        foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true)) {
            if (human && (!renderer.enabled || !renderer.gameObject.activeInHierarchy)) continue;
            var skin = renderer as SkinnedMeshRenderer;
            var filter = renderer.GetComponent<MeshFilter>();
            var mesh = skin ? skin.sharedMesh : filter ? filter.sharedMesh : null;
            if (!mesh) continue;
            var vertices = mesh.vertices; var normals = mesh.normals; var uv = mesh.uv;
            var indices = new List<int>(); var groups = new List<int>();
            for (int sub=0;sub<mesh.subMeshCount;sub++) { int[] tris=mesh.GetTriangles(sub); groups.Add(indices.Count); groups.Add(tris.Length); groups.Add(sub); indices.AddRange(tris); }
            var weights = skin ? mesh.boneWeights : Array.Empty<BoneWeight>();
            var bindposes = skin ? mesh.bindposes : Array.Empty<Matrix4x4>();
            var geometry = new Geometry { node=map[renderer.transform],vertices=vertices.SelectMany(V).ToArray(),normals=normals.SelectMany(V).ToArray(),uv=uv.SelectMany(v=>new[] {v.x,v.y}).ToArray(),indices=indices.ToArray(),groups=groups.ToArray(),bones=skin?skin.bones.Select(b=>b&&map.ContainsKey(b)?map[b]:0).ToArray():Array.Empty<int>(),skinIndex=weights.SelectMany(w=>new[]{w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3}).ToArray(),skinWeight=weights.SelectMany(w=>new[]{w.weight0,w.weight1,w.weight2,w.weight3}).ToArray(),bindposes=bindposes.SelectMany(m=>Enumerable.Range(0,16).Select(i=>m[i])).ToArray(),textures=Textures(renderer,human) };
            triangles += indices.Count/3; meshes.Add(geometry);
        }
        if (meshes.Count==0) throw new Exception("Game model contains no renderable meshes.");
        var clips = new List<Clip>();
        foreach (var input in entry.clips ?? Array.Empty<ClipRequest>()) {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(input.path);
            if (!clip || clip.length<=0) continue;
            int frames = Math.Max(2,Mathf.CeilToInt(clip.length*Mathf.Min(clip.frameRate,30))+1);
            var times = Enumerable.Range(0,frames).Select(i=>clip.length*i/(frames-1)).ToArray();
            var channels = new List<Channel>();
            var bindings = AnimationUtility.GetCurveBindings(clip).Where(b=>b.type==typeof(Transform)).GroupBy(b=>b.path+"|"+b.propertyName.Substring(0,b.propertyName.LastIndexOf('.')));
            foreach (var group in bindings) {
                var first = group.First();
                if (!paths.TryGetValue(human ? "Character Visual/"+first.path : first.path,out int target)) continue;
                string prop = first.propertyName.Substring(0,first.propertyName.LastIndexOf('.'));
                bool rotation=prop.Contains("Rotation"),euler=prop.Contains("Euler"),position=prop.Contains("Position"),scale=prop.Contains("Scale");
                if (!rotation && !euler && !position && !scale) continue;
                int components=rotation?4:3;
                var curves=new AnimationCurve[components];
                foreach (var binding in group) { int component="xyzw".IndexOf(binding.propertyName[binding.propertyName.Length-1]); if (component>=0 && component<components) curves[component]=AnimationUtility.GetEditorCurve(clip,binding); }
                float[] defaults=rotation?nodes[target].rotation:position?nodes[target].position:scale?nodes[target].scale:V(transforms[target].localEulerAngles);
                var values=new List<float>();
                foreach (float t in times) { var sample=Enumerable.Range(0,components).Select(i=>curves[i]!=null?curves[i].Evaluate(t):defaults[i]).ToArray(); if (euler) sample=Q(Quaternion.Euler(sample[0],sample[1],sample[2])); values.AddRange(sample); }
                channels.Add(new Channel { node=target,property=rotation||euler?"quaternion":position?"position":"scale",values=values.ToArray() });
            }
            clips.Add(new Clip { name=char.ToUpperInvariant(input.role[0])+input.role.Substring(1),duration=clip.length,times=times,channels=channels.ToArray() });
        }
        var model=new Model { nodes=nodes,meshes=meshes.ToArray(),animations=clips.ToArray() };
        string outPath=Path.Combine(home,"models",entry.id+".unity.json");
        Atomic(outPath,model);
        return new ExportResult { id=entry.id,signature=entry.signature,meshCount=meshes.Count,triangles=triangles,boneCount=meshes.SelectMany(m=>m.bones).Distinct().Count(),modelBytes=(int)new FileInfo(outPath).Length,fps=30,animations=clips.Select(c=>new ClipInfo { name=c.name,duration=c.duration,frames=c.times.Length }).ToArray() };
    }
    static string[] Textures(Renderer renderer,bool human) {
        var maps=renderer.sharedMaterials.Select(TexturePath).ToArray();
        if (human && renderer.HasPropertyBlock()) {
            var block=new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            var texture=block.GetTexture("_BaseMap");
            if (texture && maps.Length>0 && AssetDatabase.Contains(texture)) maps[0]=AssetDatabase.GetAssetPath(texture);
        }
        return maps;
    }
    static string TexturePath(Material material) {
        if (!material) return null;
        foreach (string property in new[]{"_BaseMap","_MainTex"}) if (material.HasProperty(property) && material.GetTexture(property)) return AssetDatabase.GetAssetPath(material.GetTexture(property));
        return null;
    }
}
