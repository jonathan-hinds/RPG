using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorAssets
{
    // Asset-only preparation. Instances exist exclusively in disposable preview scenes.
    public static class VillageBuildingSetup
    {
        const string Root = "Assets/House/VillageBuildings";
        static readonly string[] Buildings = { "CrossroadsTradingHall", "WayfarersLodge" };
        static readonly string[] Sources = { "Village2_Clay_Game", "Village2_Wood_Game", "Village2_Stone_Game", "Village2_Roof_Game", "Window_Game", "Window.001_Game" };
        static readonly string[] Names = { "VB_Plaster", "VB_Timber", "VB_Masonry", "VB_ClayTiles", "VB_Window_Arched", "VB_Window_Wide" };
        static readonly string[] Templates = { "Clay", "Wood", "Stone", "Roof", "Window", "Window.001" };
        static readonly string[] Images = { "Plaster.png", "Wood.png", "Stone.png", "Roof.png", "Window_Arched_BaseColor.jpg", "Window_Wide_BaseColor.jpg" };

        [Serializable] class BuildingReport
        {
            public string prefab;
            public int meshParts, meshColliders, triangles;
            public Vector3 dimensions;
            public string[] materials;
        }
        [Serializable] class Report
        {
            public bool passed, loadedScenesUnchanged;
            public string[] scenesBefore, scenesAfter;
            public BuildingReport[] buildings;
        }

        static string[] SceneSnapshot()
        {
            var result = new List<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                result.Add(s.path + "|" + s.rootCount + "|dirty=" + s.isDirty + "|active=" + (s == SceneManager.GetActiveScene()));
            }
            return result.ToArray();
        }

        [MenuItem("Tools/RPG Clone/Village Buildings/Prepare Assets")]
        public static void Prepare()
        {
            string[] before = SceneSnapshot();
            EnsureFolder(Root + "/Materials");
            EnsureFolder(Root + "/Prefabs");
            foreach (string image in Images.Concat(new[] { "RoofNormal.png" }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Root + "/SharedTextures/" + image);
                bool normal = image == "RoofNormal.png";
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal;
                importer.convertToNormalmap = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.alphaIsTransparency = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(importer.assetPath) == null)
                    throw new InvalidOperationException("Texture failed to import: " + image);
            }
            var materials = new Dictionary<string, Material>();
            for (int i = 0; i < Names.Length; i++)
            {
                string path = Root + "/Materials/" + Names[i] + ".mat";
                Material template = AssetDatabase.LoadAssetAtPath<Material>("Assets/House/" + Templates[i] + ".mat");
                if (template == null) throw new InvalidOperationException("Missing material template: " + Templates[i]);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(template); AssetDatabase.CreateAsset(mat, path); }
                else mat.CopyPropertiesFromMaterial(template);
                mat.name = Names[i];
                mat.shaderKeywords = Array.Empty<string>();
                foreach (string property in mat.GetTexturePropertyNames())
                {
                    mat.SetTexture(property, null);
                    mat.SetTextureScale(property, Vector2.one);
                    mat.SetTextureOffset(property, Vector2.zero);
                }
                Texture2D color = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/SharedTextures/" + Images[i]);
                mat.SetTexture("_BaseMap", color);
                mat.SetTexture("_MainTex", color);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetColor("_Color", Color.white);
                mat.SetFloat("_Smoothness", 0);
                mat.SetFloat("_Metallic", 0);
                mat.SetColor("_EmissionColor", Color.black);
                if (i == 3)
                {
                    mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/SharedTextures/RoofNormal.png"));
                    mat.SetFloat("_BumpScale", 1);
                    mat.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
                materials.Add(Sources[i], mat);
            }
            var reports = new List<BuildingReport>();
            for (int b = 0; b < Buildings.Length; b++)
            {
                string modelPath = Root + "/Models/" + Buildings[b] + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.addCollider = false; // The scoped postprocessor supplies one per mesh.
                importer.isReadable = true; // Required for collision cooking under scaled instances.
                foreach (var mapping in materials)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mapping.Key), mapping.Value);
                importer.SaveAndReimport();
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                Scene preview = EditorSceneManager.NewPreviewScene();
                string prefabPath = Root + "/Prefabs/" + Buildings[b] + ".prefab";
                try
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, preview);
                    instance.name = Buildings[b];
                    Validate(instance, b == 0 ? 290 : 331, materials.Values);
                    PrefabUtility.SaveAsPrefabAsset(instance, prefabPath, out bool success);
                    if (!success) throw new InvalidOperationException("Could not save " + prefabPath);
                }
                finally { EditorSceneManager.ClosePreviewScene(preview); }
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                BuildingReport report = Validate(prefab, b == 0 ? 290 : 331, materials.Values);
                report.prefab = prefabPath;
                reports.Add(report);
            }
            string[] after = SceneSnapshot();
            var result = new Report { passed = true, loadedScenesUnchanged = before.SequenceEqual(after), scenesBefore = before, scenesAfter = after, buildings = reports.ToArray() };
            if (!result.loadedScenesUnchanged) throw new InvalidOperationException("Loaded scene state changed.");
            File.WriteAllText("Library/VillageBuildingsSetupReport.json", JsonUtility.ToJson(result, true));
            Debug.Log("Village buildings ready: two prefabs, seven shared texture maps, 621 matching MeshColliders; loaded scenes unchanged.");
        }

        static BuildingReport Validate(GameObject root, int expectedMeshes, IEnumerable<Material> allowedMaterials)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            MeshCollider[] colliders = root.GetComponentsInChildren<MeshCollider>(true);
            if (filters.Length != expectedMeshes || colliders.Length != filters.Length)
                throw new InvalidOperationException(root.name + ": mesh/collider count mismatch: " + filters.Length + "/" + colliders.Length);
            int triangles = 0;
            var allowed = new HashSet<Material>(allowedMaterials);
            var used = new HashSet<string>();
            Bounds bounds = default;
            bool first = true;
            foreach (MeshFilter part in filters)
            {
                MeshCollider collider = part.GetComponent<MeshCollider>();
                MeshRenderer renderer = part.GetComponent<MeshRenderer>();
                if (!part.sharedMesh || !collider || collider.sharedMesh != part.sharedMesh || !collider.enabled || collider.convex || collider.isTrigger)
                    throw new InvalidOperationException("Invalid collider: " + part.name);
                if (part.sharedMesh.uv.Length != part.sharedMesh.vertexCount) throw new InvalidOperationException("Missing UVs: " + part.name);
                if (!renderer || renderer.sharedMaterials.Length != part.sharedMesh.subMeshCount) throw new InvalidOperationException("Missing renderer/material slots: " + part.name);
                foreach (Material mat in renderer.sharedMaterials)
                {
                    if (!mat || !allowed.Contains(mat) || !mat.shader || !mat.shader.isSupported || !mat.GetTexture("_BaseMap"))
                        throw new InvalidOperationException("Invalid material on " + part.name + ": " + (mat ? mat.name : "NULL"));
                    if (mat.GetTextureScale("_BaseMap") != Vector2.one) throw new InvalidOperationException("UV scale applied twice: " + mat.name);
                    used.Add(AssetDatabase.GetAssetPath(mat));
                }
                triangles += part.sharedMesh.triangles.Length / 3;
                if (first) { bounds = renderer.bounds; first = false; } else bounds.Encapsulate(renderer.bounds);
            }
            if (root.GetComponentsInChildren<Rigidbody>(true).Length != 0) throw new InvalidOperationException("Static building has a Rigidbody.");
            if (used.Count != 6) throw new InvalidOperationException("Expected six shared materials, got " + used.Count);
            return new BuildingReport { meshParts = filters.Length, meshColliders = colliders.Length, triangles = triangles, dimensions = bounds.size, materials = used.OrderBy(x => x).ToArray() };
        }

        [MenuItem("Tools/RPG Clone/Village Buildings/Render Asset Previews")]
        public static void RenderPreviews()
        {
            string[] before = SceneSnapshot();
            Directory.CreateDirectory("Library/VillageBuildingPreviews");
            foreach (string building in Buildings)
            {
                var preview = new PreviewRenderUtility();
                try
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + building + ".prefab");
                    GameObject instance = preview.InstantiatePrefabInScene(prefab);
                    Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                    Bounds bounds = renderers[0].bounds;
                    foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
                    preview.cameraFieldOfView = 35;
                    preview.camera.fieldOfView = 35;
                    preview.camera.clearFlags = CameraClearFlags.SolidColor;
                    preview.camera.backgroundColor = new Color(.16f, .18f, .20f, 1);
                    Vector3 direction = new Vector3(-1.15f, .78f, -1.4f).normalized;
                    float distance = bounds.extents.magnitude / Mathf.Sin(17.5f * Mathf.Deg2Rad) * 1.03f;
                    preview.camera.transform.position = bounds.center + direction * distance;
                    preview.camera.transform.LookAt(bounds.center);
                    preview.camera.nearClipPlane = .1f;
                    preview.camera.farClipPlane = distance * 3;
                    preview.lights[0].intensity = 1.2f;
                    preview.lights[0].transform.rotation = Quaternion.Euler(45, -35, 0);
                    preview.lights[1].intensity = .55f;
                    preview.ambientColor = new Color(.4f, .4f, .4f, 1);
                    preview.BeginStaticPreview(new Rect(0, 0, 1100, 850));
                    preview.Render(true);
                    Texture2D image = preview.EndStaticPreview();
                    File.WriteAllBytes("Library/VillageBuildingPreviews/" + building + ".png", image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                }
                finally { preview.Cleanup(); }
            }
            if (!before.SequenceEqual(SceneSnapshot())) throw new InvalidOperationException("Loaded scene state changed.");
            Debug.Log("Village building Unity previews rendered in isolated preview scenes.");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}
