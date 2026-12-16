using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using RPGClone.World.Foliage;

namespace ClassicStudy {
// Check the scene copy used for either player. Never modify it here.
public sealed class HighlandCoverCheck : UnityEditor.Build.IProcessSceneWithReport {
    public int callbackOrder=>-10;
    public void OnProcessScene(UnityEngine.SceneManagement.Scene scene,UnityEditor.Build.Reporting.BuildReport report){
        if(report==null || scene.path!="Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity")return;
        var roots=scene.GetRootGameObjects();
        var terrain=roots.SelectMany(r=>r.GetComponentsInChildren<Terrain>(true)).Single();
        Atlas.VerifyStarterCover(terrain);
        if(roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).Any(f=>f.sharedMesh &&
           (f.sharedMesh.name.StartsWith("Classic_Grass_") || f.sharedMesh.name.StartsWith("Classic_Bush_"))))
            throw new UnityEditor.Build.BuildFailedException("Paint Highlands ground cover with Terrain details.");
    }
}
public static partial class Atlas {
    internal static void VerifyStarterCover(Terrain terrain){
        var src=AssetDatabase.LoadAssetAtPath<TerrainData>(OriginalGround);
        var data=terrain.terrainData;
        var profile=AssetDatabase.LoadAssetAtPath<MMOClassicGrassFoliageProfile>(GrassProfile);
        var filter=terrain.GetComponent<MMOTerrainDetailSlopeFilter>();
        var layers=data.detailPrototypes;
        if(!filter || filter.FoliageProfile!=profile || terrain.detailObjectDensity!=profile.terrainDetailDensity ||
            terrain.detailObjectDistance!=profile.detailDrawDistance || data.detailResolutionPerPatch!=src.detailResolutionPerPatch ||
            data.detailScatterMode!=src.detailScatterMode || data.wavingGrassStrength!=src.wavingGrassStrength ||
            data.wavingGrassSpeed!=src.wavingGrassSpeed || data.wavingGrassAmount!=src.wavingGrassAmount ||
            data.wavingGrassTint!=src.wavingGrassTint || layers.Length!=StarterIndices.Length)
            throw new UnityEditor.Build.BuildFailedException("Highlands ground cover differs from the starter terrain.");
        for(int i=0;i<layers.Length;i++){
            var original=src.detailPrototypes[StarterIndices[i]];
            var layer=layers[i];
            if(!layer.Equals(original) || layer.prototype!=original.prototype ||
                layer.useInstancing!=original.useInstancing || layer.alignToGround!=original.alignToGround ||
                layer.positionJitter!=original.positionJitter || layer.useDensityScaling!=original.useDensityScaling)
                throw new UnityEditor.Build.BuildFailedException("Unexpected ground cover in Highlands layer "+i);
        }
    }
    const string OriginalGround="Assets/_Project/Generated/Terrain/OrcishStarterValleyTerrain.asset";
    const string GrassProfile="Assets/_Project/Configs/World/Foliage/ClassicGrassFoliageProfile.asset";
    static void AuditDetailGround(TerrainData data,TextWriter w){
        float step=data.size.x/data.detailResolution;
        w.WriteLine($"{data.name} height {data.heightmapResolution}, height spacing {data.heightmapScale.x}, detail {data.detailResolution} patch {data.detailResolutionPerPatch}, detail spacing {step}, mode {data.detailScatterMode}");
        var prototypes=data.detailPrototypes;
        for(int k=0;k<prototypes.Length;k++){
            var d=prototypes[k];int count=0,above=0,below=0,steep=0;
            float worst=-1000,min=1000,maxSlope=0;var point=Vector3.zero;
            for(int z=0;z<data.detailPatchCount;z++)for(int x=0;x<data.detailPatchCount;x++){
                var poses=data.ComputeDetailInstanceTransforms(x,z,k,.36f,out var bounds);
                foreach(var p in poses){
                    float u=p.posX/data.size.x,v=p.posZ/data.size.z;
                    float delta=p.posY-data.GetInterpolatedHeight(u,v);
                    float slope=data.GetSteepness(u,v);
                    if(delta>worst){worst=delta;point=new Vector3(p.posX,p.posY,p.posZ);}
                    min=Mathf.Min(delta,min);maxSlope=Mathf.Max(slope,maxSlope);
                    if(delta>.025f)above++;
                    if(delta<-.025f)below++;
                    if(slope>30)steep++;
                    count++;
                }
            }
            if(count==0){w.WriteLine($"{k} {d.prototype.name} unused");continue;}
            w.WriteLine($"{k} {d.prototype.name} {count} above {above}, below {below} range {min:F4}..{worst:F4} worst {point} >30deg {steep} max {maxSlope:F1} size {d.minWidth}-{d.maxWidth} x {d.minHeight}-{d.maxHeight} jitter {d.positionJitter} align {d.alignToGround} noise {d.noiseSpread} density {d.density} scale {d.useDensityScaling} mode {d.renderMode}");
        }
    }
    [MenuItem(Menu+"Inspect ground cover")]
    static void CheckGroundCover(){
        CheckScene();
        var terrain=All<Terrain>().Single();ground=terrain.terrainData;
        VerifyStarterCover(terrain);
        Directory.CreateDirectory(Work);
        using var w=new StreamWriter(Work+"groundcover.txt"){AutoFlush=true};
        var src=AssetDatabase.LoadAssetAtPath<TerrainData>(OriginalGround);
        foreach(var path in AssetDatabase.FindAssets("t:TerrainData",new[]{"Assets/_Project/Generated/Terrain"})){
            var tile=AssetDatabase.LoadAssetAtPath<TerrainData>(AssetDatabase.GUIDToAssetPath(path));
            var names=tile.detailPrototypes;var used=new System.Collections.Generic.List<string>();
            for(int i=0;i<names.Length;i++){
                var cells=tile.GetDetailLayer(0,0,tile.detailWidth,tile.detailHeight,i);
                long total=0;foreach(int a in cells)total+=a;
                if(total>0)used.Add(names[i].prototype.name+"="+total);
            }
            w.WriteLine(tile.name+" painted "+string.Join(", ",used));
        }
        AuditDetailGround(src,w);AuditDetailGround(ground,w);
        w.WriteLine($"Terrain density {terrain.detailObjectDensity}, distance {terrain.detailObjectDistance}, pixel error {terrain.heightmapPixelError}, slope limit {terrain.GetComponent<MMOTerrainDetailSlopeFilter>()?.MaximumAllowedSlopeDegrees}");
        var loose=All<MeshFilter>().Where(f=>f.sharedMesh && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(f.gameObject).StartsWith("Assets/_Project/Generated/Foliage/Prefabs/Classic_")).ToArray();
        w.WriteLine("Standalone grass/bush meshes "+loose.Length);
        foreach(var g in loose.GroupBy(f=>PathOf(f.transform.parent))){
            var offsets=g.Select(f=>{var p=f.transform.position;return p.y-Ground(p.x,p.z).y;}).ToArray();
            w.WriteLine($"{g.Key} loose {offsets.Length}, y gap {offsets.Min():F2}..{offsets.Max():F2}, floating {offsets.Count(n=>n>.01f)}");
        }
        var go=EditorUtility.CreateGameObjectWithHideFlags("Grass camera",HideFlags.HideAndDontSave,typeof(Camera));
        try{
            var cam=go.GetComponent<Camera>();cam.enabled=false;cam.fieldOfView=62;cam.nearClipPlane=.08f;
            int i=0;
            foreach(var (x,z,yaw) in new[]{(2182,520,115),(1170,1410,61),(2144,2308,157),(2240,485,72),(2015,465,275),(2166,575,19),(2020,425,215),(1085,1045,125)}){
                var rot=Quaternion.Euler(9,yaw,0);var p=Ground(x,z);
                cam.transform.SetPositionAndRotation(p+Vector3.up*1.05f,rot);
                Shot(cam,Work+"grassview"+i++,1280,720);
            }
        }finally{UnityEngine.Object.DestroyImmediate(go);}
    }
}
}
