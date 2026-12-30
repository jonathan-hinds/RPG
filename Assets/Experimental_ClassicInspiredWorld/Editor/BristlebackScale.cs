using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using RPGClone.Characters;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(CampMenu+"Check kit scale")]
    static void CheckBristlebackScale(){
        CheckScene();
        const string path="Library/Bristlebacks/Finish/";
        Directory.CreateDirectory(path);
        using var log=new StreamWriter(path+"Scale.txt");
        var fields=All<MeshFilter>().Where(f=>f.sharedMesh&&AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(CampArt)).ToArray();
        var near=fields.Where(f=>f.name!="Distance").ToArray();
        foreach(var f in near){
            var levels=f.GetComponent<LODGroup>().GetLODs();
            var far=f.transform.Find("Distance");
            if(levels.Length!=2||levels[0].renderers.Single()!=f.GetComponent<MeshRenderer>()||!far||
                levels[1].renderers.Single()!=far.GetComponent<MeshRenderer>()||
                far.GetComponent<MeshFilter>().sharedMesh.name!=f.sharedMesh.name+"Far")
                throw new InvalidDataException(f.name+" distance mesh");
        }
        log.WriteLine($"{near.Length} placements with distance meshes, area-weighted mip 0 texels per metre. Stretch is the ratio of principal scales.");
        MeasureSurfaces(fields,log);
        foreach(var set in fields.GroupBy(f=>f.sharedMesh).OrderBy(g=>g.Key.name)){
            log.WriteLine($"{set.Key.name,-16} {set.Count(),4} placed, scale {set.Min(f=>f.transform.lossyScale.x):F2} to {set.Max(f=>f.transform.lossyScale.x):F2}, {set.Key.triangles.Length/3} triangles");
        }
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
            void Frame(string label,float x,float z,float yaw,float pitch=18,float orbit=8.5f){
                var p=Ground(x,z);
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
                if(label=="Hide"){
                    log.WriteLine($"Orc Warrior in starting gear, controller height {player.GetComponent<CharacterController>().height}");
                    log.WriteLine($"PlayerCapsule visual, {clip.name}, scale {model.localScale}, camera FOV {c.fieldOfView}, 8.5 m orbit, 1.45 m target. Pitch in degrees.");
                }
                Object.DestroyImmediate(actor);
                log.WriteLine($"{label} {p} yaw {yaw} pitch {pitch} orbit {orbit}");
            }

            void Sight(string label,Vector3 eye,Vector3 target,float pitch=14,float orbit=8.5f){
                Frame(label,eye.x,eye.z,Quaternion.LookRotation(target-eye).eulerAngles.y,pitch,orbit);
            }
            void Camp(string label,int i,float x,float z,float tx,float tz,float pitch=14,float orbit=8.5f)
                =>Sight(label,CampPoint(i,x,z),CampPoint(i,tx,tz),pitch,orbit);
            Camp("Hide",0,-6,10,-10,15,11);
            Camp("Court",1,13,10,19,16,11);
            Camp("Ridge",6,-6,12,-12,16,10);
            Camp("Canopy",1,5,11,6,18,9);
            Camp("Flank",3,1,11,6,16,12);
            Camp("Posts",3,9,11,15,15,15);
            Camp("Stake",4,13,6,16,9,12);
            Camp("Gate",2,10,10,15,16,10);
            Frame("Spears",701,1576,-137,13);
            Frame("Ribs",692,1599,53,13);
            Frame("Skins",1851,629,151,12);
            Frame("Sled",1554,2437,84,19);
            Frame("Break",1533,2450,-81,14);
            Frame("Unload",1760,591,-28,18);
            Frame("Furnace",532,1273,-45);
            // Closer passes check the surfaces beside a player.
            Frame("Fork",700,1574,-128,10,4.25f);
            Camp("Door",6,-8,13,-12.5f,16,9,4.25f);
            Frame("Pelt",1853,627,157,12,4.25f);
            Frame("Haul",1556,2437,84,22,4.25f);
            Camp("Eave",4,10,16,17,22,9,6);
            Camp("Wall",3,11,13,14,16,11,5);
            Camp("Shelter",1,18,11,22,16,7,6);
            Camp("Wind",2,5,15,7,22,8,5);
            Frame("Remains",694,1600,37,16,5);
            Frame("Torn",1529,2446,-8,16,5);
            Frame("Cargo",1558,2441,198,23,5);
            Frame("Bone",1826,617,-15,14,6);
            Frame("Road",711,1566,-67,9);
            Camp("Valley",6,2,-5,-7,17,9);
            // Inspect the simplified versions directly, independent of quality bias.
            try{
                foreach(var f in near)f.GetComponent<LODGroup>().ForceLOD(1);
                Frame("FarRack",701,1576,-137,13);
                Camp("FarCamp",6,-6,12,-12,16,10);
            }finally{
                foreach(var f in near)f.GetComponent<LODGroup>().ForceLOD(-1);
            }
        }finally{ShaderUtil.allowAsyncCompilation=asyncShaders;Object.DestroyImmediate(marker);Object.DestroyImmediate(g);}
    }
    static void MeasureSurfaces(MeshFilter[] fields,TextWriter log){
        log.WriteLine("Surface           p10   p50   p90   stretch99   area (m2)   area outside 240-330 px/m or >1.15 stretch");
        // Same basis and thresholds as the Furnace scale survey.
        var samples=new Dictionary<string,List<(float px,float ratio,float area)>>();
        foreach(var f in fields){
            var mesh=f.sharedMesh;
            var materials=f.GetComponent<MeshRenderer>().sharedMaterials;
            if(!mesh||mesh.subMeshCount!=materials.Length||materials.Any(m=>!m||m.shader.name!="Classic Study/Furnace"))
                throw new InvalidOperationException("Unbound finish "+f.name);
            var scale=f.transform.lossyScale;
            if((scale-Vector3.one*scale.x).sqrMagnitude>.00001f)throw new InvalidOperationException("Nonuniform "+f.name+scale);
            var v=mesh.vertices.Select(a=>f.transform.TransformVector(a)).ToArray();
            var uv=mesh.uv;
            for(int j=0;j<mesh.subMeshCount;j++){
                var m=materials[j];
                var slot=(f.name=="Distance"||f.transform.parent?.name=="Distance"?"Far/":"")+m.name;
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
                    var density=(Sqrt(det),(sum+Sqrt(Max(0,sum*sum-4*det*det)))/(2*Max(.0001f,det)),twice*.5f);
                    rows.Add(density);
                    string key="Kit/"+mesh.name;
                    if(!samples.TryGetValue(key,out var piece))samples.Add(key,piece=new());
                    piece.Add(density);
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
    }
}}
