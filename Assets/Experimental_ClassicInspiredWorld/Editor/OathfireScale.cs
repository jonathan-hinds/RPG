using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using Unity.Collections;
using UnityEngine;
using RPGClone.Characters;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(Menu+"Oathfire/Check material scale")]
    static void CheckOathfireScale(){
        CheckScene();
        const string path=Work+"Surfaces/";
        Directory.CreateDirectory(path);
        using var log=new StreamWriter(path+"Scale.txt");
        var fields=All<MeshFilter>().Where(f=>f.gameObject.activeInHierarchy&&f.sharedMesh&&
            AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(CourtArt)).ToArray();
        foreach(var f in fields)
            log.WriteLine($"{f.name} {f.sharedMesh.name} {f.transform.position} {f.transform.lossyScale} {Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(j=>f.sharedMesh.GetSubMesh(j).indexCount)/3} triangles");
        MeasureCourt(fields,log);
        var yards=GameObject.Find(CourtRoot+"/Household yards");
        foreach(Transform yard in yards.transform){
            foreach(Transform house in yard){
                if(!house.name.StartsWith("House"))continue;
                log.WriteLine(yard.name+" / "+house.name);
                MeasureCourt(house.GetComponentsInChildren<MeshFilter>(),log,true);
            }
        }
        WithScaleCamera(path,log,Frame=>{
            Frame("Approach",2063,470,-20,1);
            Frame("Entry",2057,475,-8,4,5);
            Frame("Deck",2056,486,164,13,3.8f,Gallery);
            Frame("Dispatch",2078,455,84,3,7);
            Frame("Rails",2059,465,-28,10,5);
            Frame("Eaves",2067,464,-35,-5,8);
            Frame("Trade",2056,454,-65,8);
            Frame("Drapers",2053,456,-66,6,5);
            Frame("Council",2093,463,99,6,5);
            Frame("Bell",2078,498,90,5,6);
            Frame("Belfry",2085,496,67,1,5);
            Frame("Loom",2047,460,-73,-1,4);
            Frame("Roster",2096,461,98,2,3.5f);
            Frame("Bolts",2053,458,-38,18,3.5f);
        });
    }

    delegate void ScaleView(string label,float x,float z,float yaw,float pitch=18,float orbit=8.5f,float rise=0);
    static void WithScaleCamera(string path,TextWriter log,Action<ScaleView> views){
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
            void Frame(string label,float x,float z,float yaw,float pitch,float orbit,float rise){
                var p=Ground(x,z)+Vector3.up*rise;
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
                c.transform.SetPositionAndRotation(p+Vector3.up*1.45f-rot*Vector3.forward*orbit,rot);
                Shot(c,path+label,1600,900);
                if(label=="Approach"){
                    log.WriteLine($"Orc Warrior in starting gear, controller height {player.GetComponent<CharacterController>().height}");
                    log.WriteLine($"PlayerCapsule visual, {clip.name}, scale {model.localScale}, camera FOV {c.fieldOfView}, 1.45 m target. Pitch in degrees.");
                }
                Object.DestroyImmediate(actor);
                log.WriteLine($"{label} {p} yaw {yaw} pitch {pitch} orbit {orbit}");
            }

            views(Frame);
        }finally{ShaderUtil.allowAsyncCompilation=asyncShaders;Object.DestroyImmediate(marker);Object.DestroyImmediate(g);}
    }
    // Triangle UV derivatives in world metres. Include material tiling, imported
    // texture resolution and the complete instance transform, including FBX axes.
    static void MeasureCourt(MeshFilter[] fields,TextWriter log,bool reference=false){
        log.WriteLine("Surface / material          px/m p10 p50 p90   stretch99     area (m2)   texture  repeat at p50");
        var samples=new Dictionary<string,List<(float px,float ratio,float area)>>();
        var textures=new Dictionary<string,Texture>();
        foreach(var f in fields){
            var mesh=f.sharedMesh;
            if(!mesh || !f.TryGetComponent<MeshRenderer>(out var renderer))continue;
            var materials=renderer.sharedMaterials;
            if(mesh.subMeshCount!=materials.Length||materials.Any(m=>!m||!m.mainTexture)){
                if(reference)continue;
                throw new InvalidOperationException("Unbound finish "+f.name);
            }
            using var data=MeshUtility.AcquireReadOnlyMeshData(mesh);
            var surface=data[0];
            using var positions=new NativeArray<Vector3>(surface.vertexCount,Allocator.Temp);
            using var uv=new NativeArray<Vector2>(surface.vertexCount,Allocator.Temp);
            surface.GetVertices(positions);
            surface.GetUVs(0,uv);
            var v=new Vector3[positions.Length];
            for(int i=0;i<v.Length;i++)v[i]=f.transform.TransformVector(positions[i]);
            for(int j=0;j<mesh.subMeshCount;j++){
                var m=materials[j];
                var slot=reference?m.name:mesh.name+"/"+m.name;
                if(!samples.TryGetValue(slot,out var rows))samples.Add(slot,rows=new());
                using var tri=new NativeArray<int>(surface.GetSubMesh(j).indexCount,Allocator.Temp);
                surface.GetIndices(tri,j);
                var tex=textures[slot]=m.mainTexture;
                var px=Vector2.Scale(m.mainTextureScale,new Vector2(tex.width,tex.height));
                for(int i=0;i<tri.Length;i+=3){
                    int a=tri[i],b=tri[i+1],c=tri[i+2];
                    var x=v[b]-v[a];var y=v[c]-v[a];
                    float twice=Vector3.Cross(x,y).magnitude;
                    if(twice<1e-7f)continue;
                    // Columns of the map from an orthonormal surface frame to texels.
                    var u=Vector2.Scale(uv[b]-uv[a],px)/x.magnitude;
                    var t=(Vector2.Scale(uv[c]-uv[a],px)-u*Vector3.Dot(x.normalized,y))*x.magnitude/twice;
                    float det=Abs(u.x*t.y-u.y*t.x),sum=u.sqrMagnitude+t.sqrMagnitude;
                    var density=(Sqrt(det),(sum+Sqrt(Max(0,sum*sum-4*det*det)))/(2*Max(.0001f,det)),twice*.5f);
                    rows.Add(density);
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
            if(total<=0)throw new InvalidDataException("Empty surface "+entry.Key);
            var tex=textures[entry.Key];
            log.WriteLine($"{entry.Key,-30} {P(.1f),5:F0} {P(.5f),5:F0} {P(.9f),5:F0} {P(.99f,true),11:F3} {total,11:F2} {tex.width}x{tex.height} {tex.width/P(.5f):F2} m {tex.name}");
        }
    }
}}
