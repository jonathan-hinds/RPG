using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RPGClone.EditorTools
{
    /// <summary>Copies authored detail appearance, never regenerates painted foliage.</summary>
    public static class MMOTerrainFoliageIdentityUtility
    {
        private const string SourcePath = "Assets/_Project/Generated/Terrain/OrcishStarterValleyTerrain.asset";
        private const string ReportPath = "Library/TerrainFoliageIdentityAudit.txt";

        [MenuItem("Tools/RPG Clone/Terrain/Sync Foliage Identity From Starter Terrain")]
        public static void SyncActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Foliage identity must be authored outside Play Mode.");
            Terrain[] terrains = SceneTerrains();
            Terrain source = terrains.FirstOrDefault(t => AssetDatabase.GetAssetPath(t.terrainData) == SourcePath);
            if (source == null)
                throw new InvalidOperationException("The starter reference terrain must be loaded; no fallback reference is used.");
            Terrain[] targets = terrains.Where(t => t != source && t.gameObject.scene == source.gameObject.scene).ToArray();
            // Preflight every terrain before modifying any of them.
            foreach (Terrain target in targets)
                ValidateCompatible(source.terrainData, target.terrainData);
            bool renderingChanged = targets.Any(target => RenderingDiffers(source, target));
            Audit();
            File.Copy(ReportPath, "Library/TerrainFoliageIdentityBeforeSync.txt", true);
            foreach (Terrain target in targets)
            {
                SyncFromSource(source, target);
                AssetDatabase.SaveAssetIfDirty(target.terrainData);
            }
            if (renderingChanged)
                EditorSceneManager.SaveScene(source.gameObject.scene);
            SceneView.RepaintAll();
            Audit();
            Debug.Log($"Matched foliage appearance on {targets.Length} neighbor terrains to {source.name}. Painted detail layers were verified unchanged; the reference TerrainData was not edited.");
        }

        /// <summary>Match by asset, keeping target layer indices and their density maps intact.</summary>
        public static void SyncFromSource(Terrain source, Terrain target)
        {
            if (source == target || source.terrainData == target.terrainData)
                return;
            TerrainData sourceData = source.terrainData;
            TerrainData data = target.terrainData;
            ValidateCompatible(sourceData, data);
            // The first entry is the authored reference when Unity has appended duplicate prototypes.
            DetailPrototype[] reference = sourceData.detailPrototypes
                .GroupBy(DetailAsset).Select(group => group.First()).ToArray();
            var prototypes = new List<DetailPrototype>(data.detailPrototypes);
            string[] before = Enumerable.Range(0, prototypes.Count)
                .Select(i => Hash(data.GetDetailLayer(0, 0, data.detailWidth, data.detailHeight, i))).ToArray();
            for (int i = 0; i < prototypes.Count; i++)
            {
                DetailPrototype match = reference.FirstOrDefault(p => DetailAsset(p) == DetailAsset(prototypes[i]));
                if (match != null)
                    prototypes[i] = new DetailPrototype(match);
            }
            foreach (DetailPrototype prototype in reference)
            {
                if (!prototypes.Any(p => DetailAsset(p) == DetailAsset(prototype)))
                    prototypes.Add(new DetailPrototype(prototype));
            }
            Undo.RegisterCompleteObjectUndo(data, "Sync Terrain Foliage Identity");
            data.detailPrototypes = prototypes.ToArray();
            data.wavingGrassTint = sourceData.wavingGrassTint;
            data.wavingGrassStrength = sourceData.wavingGrassStrength;
            data.wavingGrassAmount = sourceData.wavingGrassAmount;
            data.wavingGrassSpeed = sourceData.wavingGrassSpeed;
            data.RefreshPrototypes();
            for (int i = 0; i < before.Length; i++)
            {
                if (before[i] != Hash(data.GetDetailLayer(0, 0, data.detailWidth, data.detailHeight, i)))
                    throw new InvalidOperationException($"Painted detail layer {i} unexpectedly changed on {target.name}; stop and undo before saving.");
            }
            if (RenderingDiffers(source, target))
            {
                Undo.RecordObject(target, "Sync Terrain Foliage Rendering");
                target.detailObjectDensity = source.detailObjectDensity;
                target.detailObjectDistance = source.detailObjectDistance;
                target.drawTreesAndFoliage = source.drawTreesAndFoliage;
                EditorUtility.SetDirty(target);
                EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
            }
            EditorUtility.SetDirty(data);
            target.Flush();
        }

        private static bool RenderingDiffers(Terrain source, Terrain target) =>
            target.detailObjectDensity != source.detailObjectDensity
            || target.detailObjectDistance != source.detailObjectDistance
            || target.drawTreesAndFoliage != source.drawTreesAndFoliage;

        private static UnityEngine.Object DetailAsset(DetailPrototype prototype) => prototype.usePrototypeMesh
            ? (UnityEngine.Object)prototype.prototype : prototype.prototypeTexture;

        private static void ValidateCompatible(TerrainData source, TerrainData target)
        {
            if (target.detailResolution != source.detailResolution
                || target.detailResolutionPerPatch != source.detailResolutionPerPatch
                || target.detailScatterMode != source.detailScatterMode || target.size != source.size)
                throw new InvalidOperationException($"Cannot safely sync {target.name}: detail grid, scatter mode, or size differs. No paint resolution conversion is performed.");
            if (source.detailPrototypes.Any(p => DetailAsset(p) == null)
                || target.detailPrototypes.Any(p => DetailAsset(p) == null))
                throw new InvalidOperationException("Repair missing detail assets before synchronizing foliage identity.");
        }

        [MenuItem("Tools/RPG Clone/Terrain/Audit Foliage Identity")]
        public static void Audit()
        {
            var report = new StringBuilder();
            foreach (Terrain terrain in SceneTerrains())
            {
                TerrainData data = terrain.terrainData;
                report.AppendLine($"TERRAIN {terrain.name}: {AssetDatabase.GetAssetPath(data)}");
                report.AppendLine($"position={terrain.transform.position} size={data.size} resolution={data.detailResolution} patch={data.detailResolutionPerPatch} scatter={data.detailScatterMode} density={terrain.detailObjectDensity} distance={terrain.detailObjectDistance} draw={terrain.drawTreesAndFoliage}");
                report.AppendLine($"wind={data.wavingGrassTint}/{data.wavingGrassStrength}/{data.wavingGrassAmount}/{data.wavingGrassSpeed}");
                report.AppendLine($"PAINT heights={Hash(data.GetHeights(0, 0, data.heightmapResolution, data.heightmapResolution))} surface={Hash(data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight))} trees={HashTrees(data.treeInstances)}");
                DetailPrototype[] prototypes = data.detailPrototypes;
                for (int i = 0; i < prototypes.Length; i++)
                {
                    DetailPrototype prototype = prototypes[i];
                    report.Append($"  {i}: ");
                    foreach (var property in typeof(DetailPrototype).GetProperties().Where(p => p.GetIndexParameters().Length == 0 && p.Name != "bendFactor"))
                        report.Append($"{property.Name}={property.GetValue(prototype)}; ");
                    int[,] details = data.GetDetailLayer(0, 0, data.detailWidth, data.detailHeight, i);
                    report.AppendLine($"PAINT total={details.Cast<int>().Sum(n => (long)n)} hash={Hash(details)}");
                }
            }
            File.WriteAllText(ReportPath, report.ToString());
            Debug.Log($"Terrain foliage identity audit written to {ReportPath}.");
        }

        private static Terrain[] SceneTerrains() => UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include)
            .Where(t => t.terrainData != null && t.gameObject.scene.IsValid() && t.gameObject.scene.isLoaded)
            .OrderBy(t => AssetDatabase.GetAssetPath(t.terrainData)).ToArray();

        private static string Hash(Array values)
        {
            byte[] bytes = new byte[Buffer.ByteLength(values)];
            Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
        }

        private static string HashTrees(TreeInstance[] trees)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(trees.Length);
                foreach (TreeInstance tree in trees)
                {
                    writer.Write(tree.prototypeIndex);
                    writer.Write(tree.position.x);
                    writer.Write(tree.position.y);
                    writer.Write(tree.position.z);
                    writer.Write(tree.rotation);
                    writer.Write(tree.widthScale);
                    writer.Write(tree.heightScale);
                    writer.Write(tree.color.r); writer.Write(tree.color.g);
                    writer.Write(tree.color.b); writer.Write(tree.color.a);
                    writer.Write(tree.lightmapColor.r); writer.Write(tree.lightmapColor.g);
                    writer.Write(tree.lightmapColor.b); writer.Write(tree.lightmapColor.a);
                }
                writer.Flush();
                return Hash(stream.ToArray());
            }
        }
    }
}
