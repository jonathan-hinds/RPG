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
using RPGClone.Characters;
using RPGClone.EditorTools;
using RPGClone.Water;
using RPGClone.Quests;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem("Tools/Classic Study/Furnace/Check scale")]
    static void CheckScale(){
        CheckScene();
        Directory.CreateDirectory(ReviewPath);
        Directory.CreateDirectory("Library/Furnace");
        var fields=KilnTown().GetComponentsInChildren<MeshFilter>().Where(f=>Pieces.Contains(f.name)).ToArray();
        using var log=new StreamWriter(ReviewPath+"Scale.txt");
        log.WriteLine($"Placed meshes {fields.Length}. Area-weighted pixels/m from imported mip 0, including instance scale.");
        log.WriteLine("Material          p10   p50   p90   stretch99   area (m2)   area outside 240-330 px/m or >1.15 stretch");
        var far=fields.Select(f=>f.transform.Find("Distance")).Where(t=>t).Select(t=>t.GetComponent<MeshFilter>()).ToArray();
        log.WriteLine($"Detailed triangles {fields.Sum(f=>f.sharedMesh.triangles.Length/3)}, {far.Length} distance replacements, including small props {far.Sum(f=>f.sharedMesh.triangles.Length/3)+fields.Where(f=>!f.transform.Find("Distance")).Sum(f=>f.sharedMesh.triangles.Length/3)} triangles.");
        var samples=new Dictionary<string,List<(float px,float ratio,float area)>>();
        foreach(var f in fields.Concat(far)){
            var mesh=f.sharedMesh;
            var materials=f.GetComponent<MeshRenderer>().sharedMaterials;
            if(!mesh||mesh.subMeshCount!=materials.Length||materials.Any(m=>!m||m.shader.name!="Classic Study/Furnace"))
                throw new InvalidOperationException("Unbound finish "+f.name);
            var imported=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(mesh))
                .GetComponentInChildren<MeshRenderer>().sharedMaterials;
            if(!imported.Select(m=>m.name).SequenceEqual(materials.Select(m=>m.name)))
                throw new InvalidOperationException("Mismatched submesh order on "+mesh.name);
            var scale=f.transform.lossyScale;
            if((scale-Vector3.one*scale.x).sqrMagnitude>.00001f)throw new InvalidOperationException("Nonuniform "+f.name+scale);
            var v=mesh.vertices.Select(a=>f.transform.TransformVector(a)).ToArray();
            var uv=mesh.uv;
            for(int j=0;j<mesh.subMeshCount;j++){
                var m=materials[j];
                var slot=f.name=="Distance"?"Far/"+m.name:m.name;
                if(!samples.TryGetValue(slot,out var rows))samples.Add(slot,rows=new());
                var tri=mesh.GetTriangles(j);
                var tex=m.mainTexture;
                var keyword=m.name switch {
                    "Bone"=>"_FURNACE_TOOTH","Slip"=>"_FURNACE_SLIP",
                    "HideShadow"=>"_FURNACE_LASH","Timber"=>"_FURNACE_CUT",_=>null
                };
                if(keyword!=null&&!m.IsKeywordEnabled(keyword))
                    throw new InvalidOperationException("Missing surface treatment "+slot);
                if(m.name=="Timber"){
                    var cut=m.GetTexture("_DetailAlbedoMap");
                    if(!cut||cut.width*2!=tex.width||cut.height*2!=tex.height)
                        throw new InvalidOperationException("Cut grain density mismatch "+slot);
                }
                var px=Vector2.Scale(m.mainTextureScale,new Vector2(tex.width,tex.height));
                if(m.shader.name=="Classic Study/Furnace"){
                    px*=scale.x;
                    if(!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)||ShaderUtil.ShaderHasError(m.shader)||
                        tex.wrapMode!=TextureWrapMode.Repeat||f.GetComponent<MeshRenderer>().isPartOfStaticBatch)
                        throw new InvalidOperationException(f.name+" invalid coating or transform");
                }
                for(int i=0;i<tri.Length;i+=3){
                    int a=tri[i],b=tri[i+1],c=tri[i+2];
                    var x=v[b]-v[a];var y=v[c]-v[a];
                    float twice=Vector3.Cross(x,y).magnitude;
                    if(twice<1e-7f)continue;
                    // Columns of the map from an orthonormal surface frame to texels.
                    var u=Vector2.Scale(uv[b]-uv[a],px)/x.magnitude;
                    var t=(Vector2.Scale(uv[c]-uv[a],px)-u*Vector3.Dot(x.normalized,y))*x.magnitude/twice;
                    float det=Abs(u.x*t.y-u.y*t.x),sum=u.sqrMagnitude+t.sqrMagnitude;
                    rows.Add((Sqrt(det),(sum+Sqrt(Max(0,sum*sum-4*det*det)))/(2*Max(.0001f,det)),twice*.5f));
                }
            }
        }
        foreach(var entry in samples.OrderBy(p=>p.Key)){
            var rows=entry.Value;
            float total=rows.Sum(r=>r.area);
            float P(float p,bool stretch=false){
                double remaining=p*total;
                foreach(var r in rows.OrderBy(r=>stretch?r.ratio:r.px)){
                    remaining-=r.area;
                    if(remaining<=0)return stretch?r.ratio:r.px;
                }
                return 0;
            }
            float bad=rows.Where(r=>r.px<240||r.px>330||r.ratio>1.15f).Sum(r=>r.area);
            log.WriteLine($"{entry.Key,-15} {P(.1f),5:F0} {P(.5f),5:F0} {P(.9f),5:F0} {P(.99f,true),11:F3} {total,11:F2} {bad,12:F3}");
        }
        foreach(string k in Pieces.Concat(Drafts)){
            var group=fields.Where(f=>Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(f.sharedMesh))==k).ToArray();
            if(group.Length==0)throw new InvalidOperationException("Missing placements for "+k);
            var mesh=group.First().sharedMesh;
            var reduced=group.First().transform.Find("Distance")?.GetComponent<MeshFilter>().sharedMesh;
            foreach(var f in group){
                var levels=f.GetComponent<LODGroup>().GetLODs();
                if(levels.Length!=(reduced?2:1)||levels[0].renderers[0]!=f.GetComponent<MeshRenderer>())
                    throw new InvalidOperationException("Check LODs for "+k);
                if(reduced&&(levels[1].renderers[0].GetComponent<MeshFilter>().sharedMesh!=reduced||
                    !AssetDatabase.GetAssetPath(reduced).EndsWith("/"+k+"Far.fbx")))
                    throw new InvalidOperationException("Check distance model for "+k);
            }
            log.WriteLine($"{k,-15} {group.Length,3} instances {group.Min(f=>f.transform.lossyScale.x):F2} to {group.Max(f=>f.transform.lossyScale.x):F2}, {mesh.triangles.Length/3} triangles each, distance {(reduced?reduced.triangles.Length/3:0)}");
        }
        ScaleWalk(log);
    }
    static void ScaleWalk(TextWriter log){
        ground=All<Terrain>().Single().terrainData;
        var cam=All<Camera>().Single(c=>c.name=="Main Camera");
        var g=EditorUtility.CreateGameObjectWithHideFlags("Scale camera",HideFlags.HideAndDontSave,typeof(Camera));
        var asyncShaders=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
        var marker=EditorUtility.CreateGameObjectWithHideFlags("Player visual only",HideFlags.HideAndDontSave);
        try{
            var c=g.GetComponent<Camera>();c.CopyFrom(cam);c.enabled=false;
            var data=g.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            EditorUtility.CopySerialized(cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(),data);
            var player=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/PlayerCapsule.prefab");
            var archetype=AssetDatabase.LoadAssetAtPath<MMOCharacterArchetypeDefinition>("Assets/_Project/Configs/Archetypes/Orc_Warrior.asset");
            var catalog=AssetDatabase.LoadAssetAtPath<MMOCharacterAppearanceCatalog>("Assets/Resources/RPGClone/Character_Appearance_Catalog.asset");
            void Frame(string label,float x,float z,float yaw,float pitch=18,float? deck=null){
                var p=Ground(x,z);if(deck.HasValue)p.y=deck.Value;
                marker.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
                // Give each view its own skinned renderer to avoid reusing matrices
                // from the previous position within the same editor frame.
                var actor=RPGClone.CharacterSelection.MMOCharacterPreviewActor.Create(player,marker.transform,archetype.Race,
                    archetype.CharacterClass,archetype.StartingEquipment,catalog,catalog.DefaultHairstyleId,scaleMultiplier:1);
                actor.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                var model=actor.transform.Find("Character Visual");
                var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/Player/Models/Idle.fbx").OfType<AnimationClip>().First(a=>!a.name.StartsWith("__"));
                clip.SampleAnimation(model.gameObject,.3f);
                foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;
                var rot=Quaternion.Euler(pitch,yaw,0);
                c.transform.SetPositionAndRotation(p+Vector3.up*1.45f-rot*Vector3.forward*8.5f,rot);
                Shot(c,ReviewPath+"Scale"+label,1600,900);
                if(label=="Hollow"){
                    log.WriteLine($"Orc Warrior in starting gear, controller height {player.GetComponent<CharacterController>().height}");
                    log.WriteLine($"PlayerCapsule visual, {clip.name}, scale {model.localScale}, camera FOV {c.fieldOfView}, 8.5 m orbit, 1.45 m target. Pitch in degrees.");
                }
                Object.DestroyImmediate(actor);
                log.WriteLine($"{label} {p} yaw {yaw} pitch {pitch}");
            }
            Frame("Hollow",526,952,-95);
            Frame("Gate",532,1273,-45);
            Frame("Court",505,1277,170);
            Frame("Kiln",522,1311,-25,6);
            Frame("Bridge",457.47f,1286.61f,-23,18,64.14f);
            Frame("Stores",515,1310,14,18);
            Frame("Hut",441,1290,197,10);
        }finally{ShaderUtil.allowAsyncCompilation=asyncShaders;Object.DestroyImmediate(marker);Object.DestroyImmediate(g);}
    }
}}
