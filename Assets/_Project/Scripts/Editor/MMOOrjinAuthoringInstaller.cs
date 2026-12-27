using System;
using System.IO;
using System.Linq;
using System.Text;
using RPGClone.Animation;
using RPGClone.Characters;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Multiplayer;
using RPGClone.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RPGClone.EditorTools
{
    public static class MMOOrjinAuthoringInstaller
    {
        public const string Folder = "Assets/Characters/Orjin";
        public const string SunFolder = "Assets/Characters/SunscaleOrjin";
        public const string ModelPath = Folder + "/Models/Orjin.fbx";
        public const string ClipFolder = Folder + "/Animations/Clips";
        public const string AnimationSetPath = ClipFolder + "/Orjin_AnimationSet.asset";
        public const string VisualPath = Folder + "/Orjin_Visual.asset";
        public const string SunVisualPath = SunFolder + "/SunscaleOrjin_Visual.asset";
        public const string PrefabPath = Folder + "/Prefabs/OrjinEnemy.prefab";
        public const string SunPrefabPath = SunFolder + "/Prefabs/SunscaleOrjinEnemy.prefab";
        public const string EnemyPath = "Assets/_Project/Configs/Enemies/Orjin_Aggressive.asset";
        public const string SunEnemyPath = "Assets/_Project/Configs/Enemies/SunscaleOrjin_Aggressive.asset";
        public const string WorldPath = "Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity";
        public const string ReportFolder = "Library/OrjinIntegration";
        private static readonly string[] Roles = { "Idle", "Walk", "Run", "Attack1", "Attack2", "Damage", "Death" };

        [MenuItem("Tools/RPG Clone/Creatures/Orjin/Install Orjin And Sunscale In Active World")]
        public static void Install()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != WorldPath || scene.rootCount == 0)
                throw new InvalidOperationException("Open Experimental_ClassicInspiredWorld in Edit Mode.");
            Directory.CreateDirectory(ReportFolder);
            var oldEnemies = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MMOEnemyController>(true))
                .Where(e => e.Definition != null && !e.Definition.name.StartsWith("Orjin_") && !e.Definition.name.StartsWith("SunscaleOrjin_"))
                .ToDictionary(e => e, e => (e.transform.position, e.transform.rotation, e.transform.localScale, e.Definition, JsonUtility.ToJson(e.GetComponent<MMOCharacterIdentity>())));
            foreach (string folder in new[] { Folder, Folder + "/Models", Folder + "/textures", ClipFolder, Folder + "/Animations/Controllers", Folder + "/Materials", Folder + "/Prefabs", SunFolder, SunFolder + "/textures", SunFolder + "/Materials", SunFolder + "/Prefabs" }) EnsureFolder(folder);
            ConfigureModel();
            ConfigureTexture(Folder + "/textures/Orjin_BaseColor.jpg", false);
            ConfigureTexture(Folder + "/textures/Orjin_Normal.jpg", true);
            ConfigureTexture(SunFolder + "/textures/SunscaleOrjin_BaseColor.png", false);
            AnimationClip[] clips = Roles.Select((role, index) => ExtractClip(role, index < 3)).ToArray();
            var set = CloneOrLoad<MMOCreatureAnimationSet>("Assets/Characters/Wolf/Animations/Clips/Wolf_AnimationSet.asset", AnimationSetPath);
            var controller = MMOLayeredAnimationInstaller.RebuildRigController("Orjin");
            var wolfSet = AssetDatabase.LoadAssetAtPath<MMOCreatureAnimationSet>("Assets/Characters/Wolf/Animations/Clips/Wolf_AnimationSet.asset");
            set.Configure(controller, clips[0], clips[1], clips[2], clips[3], clips[4], clips[5], clips[6], 1.65f, 8.7f,
                wolfSet.AttackPrioritySeconds, wolfSet.DamageReactionCooldownSeconds, wolfSet.MovementDampSeconds, false, 0);
            set.ConfigureCasting(null, null); EditorUtility.SetDirty(set);
            var greenLoot = CreateLoot("Orjin", false);
            var sunLoot = CreateLoot("SunscaleOrjin", true);
            UpdateRuntimeLootReferences();
            var green4 = CreateDefinition(false, 4, greenLoot);
            var green5 = CreateDefinition(false, 5, greenLoot);
            var sun7 = CreateDefinition(true, 7, sunLoot);
            var sun8 = CreateDefinition(true, 8, sunLoot);
            var greenVisual = ConfigureVisual(false, set, green4, green5);
            var sunVisual = ConfigureVisual(true, set, sun7, sun8);
            GameObject greenPrefab = BuildGrounded(greenVisual);
            GameObject sunPrefab = BuildGrounded(sunVisual);
            CreateLevelPrefab(greenPrefab, green5, Folder + "/Prefabs/Orjin_Level5Enemy.prefab");
            CreateLevelPrefab(sunPrefab, sun8, SunFolder + "/Prefabs/SunscaleOrjin_Level8Enemy.prefab");
            Transform parent = scene.GetRootGameObjects().Single(r => r.name == "06 Territories").transform.Find("Orjin Review");
            if (parent == null)
            {
                var group = new GameObject("Orjin Review"); Undo.RegisterCreatedObjectUndo(group, "Create Orjin review group");
                group.transform.SetParent(scene.GetRootGameObjects().Single(r => r.name == "06 Territories").transform, false); parent = group.transform;
            }
            WorldRegionMarker start = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<WorldRegionMarker>(true)).Single(m => m.MarkerType == WorldRegionMarkerType.PlayerSpawn);
            PlaceOne(scene, parent, greenPrefab, green4, "Orjin", start.transform.position + new Vector3(-6, 0, 18));
            PlaceOne(scene, parent, sunPrefab, sun7, "Sunscale Orjin", start.transform.position + new Vector3(7, 0, 21));
            foreach (var old in oldEnemies)
            {
                var e = old.Key; var b = old.Value;
                if (e.transform.position != b.Item1 || e.transform.rotation != b.Item2 || e.transform.localScale != b.Item3 || e.Definition != b.Item4 || JsonUtility.ToJson(e.GetComponent<MMOCharacterIdentity>()) != b.Item5)
                    throw new InvalidOperationException("Unrelated enemy changed: " + e.name);
            }
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the two Orjin review placements.");
            File.WriteAllText(ReportFolder + "/installation.txt", $"Installed Orjin level 4 (level 5 prefab/definition available) and Sunscale Orjin level 7 (level 8 prefab/definition available).\nScene: {scene.path}\nUnchanged existing enemies: {oldEnemies.Count}\nSeven ARP clips, shared Generic Avatar/controller, two material variants. No builds.\n");
            Inspect(); Debug.Log("Orjin and Sunscale Orjin installed through the shared creature pipeline.");
        }

        private static void ConfigureModel()
        {
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null) throw new FileNotFoundException("ARP Orjin FBX missing", ModelPath);
            importer.animationType = ModelImporterAnimationType.Generic; importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true; importer.optimizeGameObjects = false;
            importer.importCameras = false; importer.importLights = false; importer.importVisibility = false; importer.importConstraints = false;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal; importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var clips = importer.defaultClipAnimations;
            if (clips.Length != 7) throw new InvalidOperationException($"Expected seven ARP takes, found {clips.Length}.");
            foreach (var clip in clips)
            {
                string take = clip.takeName.Split('|').Last();
                string role = take == "Stand" ? "Idle" : take == "AttackUnarmed_0" ? "Attack1" : take == "AttackUnarmed_1" ? "Attack2" : take == "CombatCritical" ? "Damage" : take;
                if (!Roles.Contains(role)) throw new InvalidOperationException("Unexpected exported take: " + take);
                clip.name = "Orjin_" + role; clip.loopTime = role is "Idle" or "Walk" or "Run"; clip.loopPose = clip.loopTime;
                clip.lockRootRotation = true; clip.lockRootHeightY = true; clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true; clip.keepOriginalPositionY = true; clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips; importer.SaveAndReimport();
        }

        private static AnimationClip ExtractClip(string role, bool loop)
        {
            string name = "Orjin_" + role;
            var source = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Single(c => c.name == name);
            string path = ClipFolder + "/" + name + ".anim";
            var output = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (output == null) { output = new AnimationClip(); AssetDatabase.CreateAsset(output, path); }
            EditorUtility.CopySerialized(source, output); output.name = name;
            var settings = AnimationUtility.GetAnimationClipSettings(output); settings.loopTime = loop; settings.loopBlend = loop;
            AnimationUtility.SetAnimationClipSettings(output, settings); EditorUtility.SetDirty(output); return output;
        }

        private static MMOEnemyDefinition CreateDefinition(bool sun, int level, MMOLootTable loot)
        {
            string id = sun ? "SunscaleOrjin" : "Orjin";
            string suffix = level == 4 || level == 7 ? "" : "_Level" + level;
            var profile = CloneOrLoad<MMOCharacterProfile>("Assets/_Project/Configs/Characters/Wolf.asset", $"Assets/_Project/Configs/Characters/{id}{suffix}.asset");
            var stats = new MMOCharacterStats(); int hp;
            switch (level)
            {
                case 4: stats.Configure(12, 15, 15, 3, 6, 52, 17, 0, 8, 11, 2.3f, 3.1f); hp = 92; break;
                case 5: stats.Configure(14, 17, 16, 3, 7, 106, 20, 0, 10, 14, 2.3f, 3.1f); hp = 109; break;
                case 7: stats.Configure(18, 22, 19, 3, 9, 199, 29, 0, 13, 18, 2.3f, 3.2f); hp = 142; break;
                case 8: stats.Configure(21, 25, 21, 3, 10, 253, 33, 0, 15, 20, 2.3f, 3.2f); hp = 162; break;
                default: throw new ArgumentOutOfRangeException(nameof(level));
            }
            profile.Configure(sun ? "Sunscale Orjin" : "Orjin", level, hp, 0, sun ? new Color(.75f, .26f, .13f) : new Color(.35f, .55f, .17f), null, true, MMOEntityFaction.Hostile, stats); EditorUtility.SetDirty(profile);
            var enemy = CloneOrLoad<MMOEnemyDefinition>("Assets/_Project/Configs/Enemies/Wolf_Aggressive.asset", $"Assets/_Project/Configs/Enemies/{id}{suffix}_Aggressive.asset");
            var e = new SerializedObject(enemy); e.FindProperty("characterProfile").objectReferenceValue = profile; e.FindProperty("experienceReward").intValue = RPGClone.Quests.MMOExperienceScaling.NormalKillExperience(level); e.FindProperty("lootTable").objectReferenceValue = loot; e.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(enemy); return enemy;
        }

        private static MMOLootTable CreateLoot(string id, bool sun)
        {
            string itemPath = $"Assets/_Project/Configs/Items/{id}_Scale.asset";
            var item = CloneOrLoad<MMOItemDefinition>("Assets/_Project/Configs/Items/Crumbled_Ashstone.asset", itemPath);
            var source = AssetDatabase.LoadAssetAtPath<MMOItemDefinition>("Assets/_Project/Configs/Items/Crumbled_Ashstone.asset");
            item.Configure(sun ? "sunscale_orjin_scale" : "orjin_scale", sun ? "Sunscale Orjin Scale" : "Orjin Scale", sun ? "A sun-reddened scale shed by a Sunscale Orjin." : "A tough green scale from an Orjin.", source.ItemType, source.Quality, 20, sun ? 14 : 8, source.Icon); EditorUtility.SetDirty(item);
            var catalog = AssetDatabase.LoadAssetAtPath<MMOItemCatalog>("Assets/_Project/Configs/Items/Starter_Item_Catalog.asset");
            catalog.Configure(catalog.Items.Where(i => i != null && i.ItemId != item.ItemId).Append(item)); EditorUtility.SetDirty(catalog);
            string path = $"Assets/_Project/Configs/Loot/{id}_Trash_Loot.asset";
            var table = AssetDatabase.LoadAssetAtPath<MMOLootTable>(path);
            if (table == null) { table = ScriptableObject.CreateInstance<MMOLootTable>(); AssetDatabase.CreateAsset(table, path); }
            var meat = AssetDatabase.LoadAssetAtPath<MMOItemDefinition>("Assets/_Project/Configs/Items/orjin_meat.asset");
            table.Configure(new[] { new MMOLootTableEntry(item, .65f, 1, 2), new MMOLootTableEntry(meat, .75f, 1, 2) }); EditorUtility.SetDirty(table); return table;
        }

        [MenuItem("Tools/RPG Clone/Creatures/Orjin/Update Runtime Loot References")]
        public static void UpdateRuntimeLootReferences()
        {
            var content = AssetDatabase.LoadAssetAtPath<MMORealmContent>("Assets/Resources/RPGClone/Realm/Content.asset");
            if (content == null) throw new InvalidOperationException("The existing shared runtime content asset is missing.");
            foreach (string id in new[] { "Orjin", "SunscaleOrjin" })
            {
                var item = AssetDatabase.LoadAssetAtPath<MMOItemDefinition>($"Assets/_Project/Configs/Items/{id}_Scale.asset");
                if (item == null) throw new InvalidOperationException("Install the Orjin loot assets first.");
                if (!content.items.Contains(item)) content.items.Add(item);
            }
            EditorUtility.SetDirty(content); AssetDatabase.SaveAssetIfDirty(content);
        }

        private static MMOCreatureVisualDefinition ConfigureVisual(bool sun, MMOCreatureAnimationSet set, params MMOEnemyDefinition[] definitions)
        {
            string id = sun ? "SunscaleOrjin" : "Orjin"; string path = sun ? SunVisualPath : VisualPath;
            var visual = AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>(path);
            if (visual == null) { visual = ScriptableObject.CreateInstance<MMOCreatureVisualDefinition>(); AssetDatabase.CreateAsset(visual, path); }
            visual.Configure(id, sun ? "Sunscale Orjin" : "Orjin", AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath),
                AssetDatabase.LoadAssetAtPath<Texture2D>(sun ? SunFolder + "/textures/SunscaleOrjin_BaseColor.png" : Folder + "/textures/Orjin_BaseColor.jpg"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/textures/Orjin_Normal.jpg"), set, definitions[0], definitions, new[] { sun ? "Sunscale Orjin" : "Orjin" },
                MMOCreatureBodyType.Quadruped, 1.65f, .50f, 2.2f, new Vector3(0, .98f, .06f), Vector3.zero, Vector3.zero, 0, .25f, 0);
            EditorUtility.SetDirty(visual); return visual;
        }

        private static GameObject BuildGrounded(MMOCreatureVisualDefinition visual)
        {
            var prefab = MMOCreatureVisualAuthoringInstaller.BuildCreaturePrefab(visual);
            if (prefab == null) throw new InvalidOperationException("Shared prefab generation failed.");
            var temp = Object.Instantiate(prefab); temp.hideFlags = HideFlags.HideAndDontSave;
            float min;
            try { var model = temp.GetComponentInChildren<Animator>(true).gameObject; visual.AnimationSet.Idle.SampleAnimation(model, 0); min = MeshFloor(temp); }
            finally { Object.DestroyImmediate(temp); }
            var so = new SerializedObject(visual); so.FindProperty("visualLocalOffset").vector3Value = new Vector3(0, .008f - min, 0); so.ApplyModifiedPropertiesWithoutUndo();
            return MMOCreatureVisualAuthoringInstaller.BuildCreaturePrefab(visual);
        }

        public static float MeshFloor(GameObject root)
        {
            float min = float.PositiveInfinity;
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = new Mesh(); r.BakeMesh(mesh);
                foreach (Vector3 v in mesh.vertices) min = Mathf.Min(min, r.transform.TransformPoint(v).y - root.transform.position.y);
                Object.DestroyImmediate(mesh);
            }
            return min;
        }

        private static void CreateLevelPrefab(GameObject source, MMOEnemyDefinition definition, string path)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                root.name = Path.GetFileNameWithoutExtension(path); var controller = root.GetComponent<MMOEnemyController>(); controller.SetDefinition(definition, true);
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller); PrefabUtility.RecordPrefabInstancePropertyModifications(root.GetComponent<MMOCharacterIdentity>());
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void PlaceOne(Scene scene, Transform parent, GameObject prefab, MMOEnemyDefinition definition, string name, Vector3 desired)
        {
            if (scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MMOEnemyController>(true)).Any(e => e.Definition == definition)) return;
            Vector3 position = default; bool found = false;
            var terrains = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Terrain>(true)).ToArray();
            foreach (var offset in new[] { Vector3.zero, new Vector3(2,0,0), new Vector3(-2,0,2), new Vector3(0,0,4) })
            {
                Vector3 p = desired + offset;
                var terrain = terrains.FirstOrDefault(t => p.x >= t.transform.position.x && p.z >= t.transform.position.z && p.x <= t.transform.position.x + t.terrainData.size.x && p.z <= t.transform.position.z + t.terrainData.size.z);
                if (terrain != null) p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
                if (NavMesh.SamplePosition(p, out var hit, 3, NavMesh.AllAreas)) { position = hit.position; found = true; break; }
            }
            if (!found) throw new InvalidOperationException("No existing walkable review position near PlayerSpawn for " + name);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(instance, "Place " + name); instance.name = name; instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 180, 0));
            var c = instance.GetComponent<MMOEnemyController>(); var so = new SerializedObject(c); so.FindProperty("stableSpawnId").stringValue = Guid.NewGuid().ToString("N"); so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(c); PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        }

        private static T CloneOrLoad<T>(string source, string path) where T : ScriptableObject
        {
            var result = AssetDatabase.LoadAssetAtPath<T>(path);
            if (result == null) { result = ScriptableObject.CreateInstance<T>(); EditorUtility.CopySerialized(AssetDatabase.LoadAssetAtPath<T>(source), result); result.name = Path.GetFileNameWithoutExtension(path); AssetDatabase.CreateAsset(result, path); }
            return result;
        }
        private static void ConfigureTexture(string path, bool normal)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("Texture missing", path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; importer.sRGBTexture = !normal; importer.SaveAndReimport();
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        [MenuItem("Tools/RPG Clone/Creatures/Orjin/Inspect Import And Scene")]
        public static void Inspect()
        {
            var report = new StringBuilder(); var scene = SceneManager.GetActiveScene(); report.AppendLine($"Scene {scene.path}; roots {scene.rootCount}; dirty {scene.isDirty}");
            foreach (var c in AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__"))) report.AppendLine($"{c.name}: {c.length:F4}s; {AnimationUtility.GetCurveBindings(c).Length} bindings");
            foreach (var e in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MMOEnemyController>(true)).Where(e => e.Definition != null && (e.Definition.name.StartsWith("Orjin_") || e.Definition.name.StartsWith("SunscaleOrjin_")))) report.AppendLine($"{e.name}: level {e.Definition.Level}, {e.Definition.CharacterProfile.MaxHealth} HP; {e.transform.position:F3}; spawn {e.SpawnId}");
            Directory.CreateDirectory(ReportFolder); File.WriteAllText(ReportFolder + "/inspection.txt", report.ToString()); Debug.Log(report.ToString());
        }
    }
}
