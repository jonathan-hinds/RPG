using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using RPGClone.World.Foliage;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClassicStudy {
public static partial class Atlas {
    // These are the three actually painted prototypes on the starter tile.
    // The other grass cards contain empty rows below their visible blades.
    static readonly int[] StarterIndices={0,4,6};
    static int CoverLayer(string name){
        switch(name){
            case "Classic_Grass_01_Clump":
            case "Classic_Grass_02_Clump":
            case "Classic_Grass_03_Clump":
            case "Classic_Grass_04_Clump":return 0;
            case "Classic_Bush_01_Clump":
            case "Classic_Bush_02_Clump":return 1;
            case "Classic_Bush_03_Clump":return 2;
            default:throw new InvalidDataException(name);
        }
    }
    static void PaintStarterCover(TerrainData src,TerrainData dst,MMOClassicGrassFoliageProfile profile,
        int resolution,Func<int,int[,]> read,string[] names,IEnumerable<Transform> loose){
        if(src==dst || !profile || src.detailScatterMode!=DetailScatterMode.InstanceCountMode)
            throw new InvalidDataException("Check the source terrain and profile.");
        var source=src.detailPrototypes;
        var layers=StarterIndices.Select(i=>new DetailPrototype(source[i])).ToArray();
        var expected=new[]{"Classic_Grass_01_Clump","Classic_Bush_01_Clump","Classic_Bush_03_Clump"};
        if(!layers.Select(l=>l.prototype.name).SequenceEqual(expected))throw new InvalidDataException("Check starter layers.");
        int patch=src.detailResolutionPerPatch;
        int width=patch*Mathf.RoundToInt(dst.size.x/src.size.x*src.detailResolution/patch);
        var maps=layers.Select(_=>new int[width,width]).ToArray();
        int Index(int value)=>(int)((value+.5f)*width/resolution);
        for(int i=0;i<names.Length;i++){
            var from=read(i);
            var to=maps[CoverLayer(names[i])];
            for(int z=0;z<resolution;z++)for(int x=0;x<resolution;x++)
                if(from[z,x]>0)to[Index(z),Index(x)]+=from[z,x];
        }
        foreach(var t in loose){
            var p=t.position;
            var prefab=PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
            var to=maps[CoverLayer(prefab.name)];
            to[(int)(p.z/dst.size.z*width),(int)(p.x/dst.size.x*width)]+=3;
        }
        float limit=profile.maximumDetailSlopeDegrees;
        for(int z=0;z<width;z++)for(int x=0;x<width;x++){
            if(maps[0][z,x]+maps[1][z,x]+maps[2][z,x]==0)continue;
            float slope=dst.GetSteepness((x+.5f)/width,(z+.5f)/width);
            if(MMOTerrainDetailSlopePolicy.EvaluateDensityMultiplier(slope,limit,0)==0){
                foreach(var map in maps)map[z,x]=0;
            }
        }
        dst.SetDetailResolution(width,patch);
        dst.SetDetailScatterMode(src.detailScatterMode);
        dst.wavingGrassStrength=src.wavingGrassStrength;
        dst.wavingGrassAmount=src.wavingGrassAmount;
        dst.wavingGrassSpeed=src.wavingGrassSpeed;
        dst.wavingGrassTint=src.wavingGrassTint;
        dst.detailPrototypes=layers;
        dst.RefreshPrototypes();
        // Inspect the jittered locations too, since a cell may straddle a ledge.
        for(int k=0;k<layers.Length;k++){
            var map=maps[k];
            dst.SetDetailLayer(0,0,k,map);
            for(int pass=0;pass<4;pass++){
                int removed=0;
                for(int z=0;z<dst.detailPatchCount;z++)for(int x=0;x<dst.detailPatchCount;x++)
                    foreach(var v in dst.ComputeDetailInstanceTransforms(x,z,k,1f,out _)){
                        float a=v.posX/dst.size.x,b=v.posZ/dst.size.z;
                        if(dst.GetSteepness(a,b)<=limit)continue;
                        int row=Mathf.Clamp((int)(b*width),0,width-1),col=Mathf.Clamp((int)(a*width),0,width-1);
                        if(map[row,col]>0){map[row,col]=0;removed++;}
                    }
                if(removed==0)break;
                dst.SetDetailLayer(0,0,k,map);
            }
        }
    }
    static void ApplyCoverSettings(Terrain t,MMOClassicGrassFoliageProfile profile){
        t.detailObjectDensity=profile.terrainDetailDensity;
        t.detailObjectDistance=profile.detailDrawDistance;
        t.heightmapPixelError=5;
        var filter=t.GetComponent<MMOTerrainDetailSlopeFilter>();
        if(!filter)filter=t.gameObject.AddComponent<MMOTerrainDetailSlopeFilter>();
        filter.Configure(profile);
        t.Flush();
    }
    static void DescribeFoliage(TextWriter writer,string label,TerrainData data){
        writer.WriteLine($"{label} wind strength {data.wavingGrassStrength}, amount {data.wavingGrassAmount}, speed {data.wavingGrassSpeed}, tint {data.wavingGrassTint}, mode {data.detailScatterMode}");
        foreach(var p in data.detailPrototypes.Take(7))
            writer.WriteLine($"{p.prototype.name} height {p.minHeight}-{p.maxHeight} width {p.minWidth}-{p.maxWidth} ground alignment {p.alignToGround} jitter {p.positionJitter} mode {p.renderMode}");
    }
    static void CheckRoots(TextWriter writer,Terrain terrain){
        var trees=All<Transform>().Where(t=>t.name=="Trunk").Select(t=>t.parent);
        foreach(var group in trees.GroupBy(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject))){
            var depths=new List<float>();
            var tree=group.First();
            var bark=new List<Vector3>();
            foreach(var f in tree.GetComponentsInChildren<MeshFilter>()){
                if(!f.sharedMesh || !f.GetComponent<Renderer>().sharedMaterials.Any(m=>m && m.name.Contains("Bark")))continue;
                using var md=Mesh.AcquireReadOnlyMeshData(f.sharedMesh);
                using var vertices=new Unity.Collections.NativeArray<Vector3>(md[0].vertexCount,Unity.Collections.Allocator.Temp);
                md[0].GetVertices(vertices);
                var local=tree.worldToLocalMatrix*f.transform.localToWorldMatrix;
                foreach(var v in vertices)bark.Add(local.MultiplyPoint3x4(v));
            }
            var low=bark.OrderBy(v=>v.y).First();
            var high=bark.OrderByDescending(v=>v.y).First();
            float Depth(Vector3 p)=>terrain.SampleHeight(p)+terrain.transform.position.y-p.y;
            foreach(var instance in group){
                var depth=Depth(instance.TransformPoint(low));
                if(depth<1 || Depth(instance.TransformPoint(high))>=0)
                    writer.WriteLine($"Check bark at {instance.position}, depth {depth}");
                depths.Add(depth);
            }
            writer.WriteLine($"{Path.GetFileName(group.Key)} count {depths.Count}, depth at lowest bark vertex {depths.Min():F2} to {depths.Max():F2} units below local terrain.");
        }
    }
    [MenuItem(Menu+"Match starter foliage")]
    static void MatchFoliage(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        var terrain=All<Terrain>().Single();
        var data=terrain.terrainData;
        if(scene.isDirty || EditorUtility.IsDirty(data) || AssetDatabase.GetAssetPath(data)!=Folder+"Highland.asset")
            throw new InvalidOperationException("Requires a clean study and its own terrain.");
        var source=AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Project/Generated/Terrain/OrcishStarterValleyTerrain.asset");
        Directory.CreateDirectory(Work);
        using var writer=new StreamWriter(Work+"foliage.txt");
        DescribeFoliage(writer,"Starter valley",source);
        DescribeFoliage(writer,"Study before",data);
        writer.WriteLine($"Before density {terrain.detailObjectDensity}, distance {terrain.detailObjectDistance}");
        var profile=AssetDatabase.LoadAssetAtPath<MMOClassicGrassFoliageProfile>(GrassProfile);
        var root=GameObject.Find("10 Watch roofs/Bramble");
        var loose=root?root.transform.Cast<Transform>().ToArray():Array.Empty<Transform>();
        foreach(var t in loose)
            if(!PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject).StartsWith("Assets/_Project/Generated/Foliage/Prefabs/Classic_Bush_"))
                throw new InvalidDataException("Review non-foliage objects before repainting.");
        int n=data.detailResolution;
        PaintStarterCover(source,data,profile,n,i=>data.GetDetailLayer(0,0,n,n,i),
            data.detailPrototypes.Select(d=>d.prototype.name).ToArray(),loose);
        ApplyCoverSettings(terrain,profile);
        if(root)UnityEngine.Object.DestroyImmediate(root);
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssetIfDirty(data);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Target))throw new IOException("Failed to save study foliage.");
        DescribeFoliage(writer,"Study after",data);
        writer.WriteLine($"After density {terrain.detailObjectDensity}, distance {terrain.detailObjectDistance}");
        CheckRoots(writer,terrain);
        SceneView.RepaintAll();
    }
}
}
