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
    public static class MMOEmbercrestAuthoringInstaller
    {

        public const string Folder = "Assets/Characters/Embercrest";
        public const string ModelPath = Folder + "/Models/Embercrest.fbx";
        public const string ClipFolder = Folder + "/Animations/Clips";
        public const string AnimationSetPath = ClipFolder + "/Embercrest_AnimationSet.asset";
        public const string VisualPath = Folder + "/Embercrest_Visual.asset";
        public const string PrefabPath = Folder + "/Prefabs/EmbercrestEnemy.prefab";
        public const string VariantPath = Folder + "/Prefabs/Embercrest_Level8Enemy.prefab";
        private const string TexturePath = Folder + "/textures/Embercrest_BaseColor.png";
        private const string ReportFolder = "Library/EmbercrestIntegration";
        private const string Menu = "Tools/RPG Clone/Creatures/Embercrest/";
        private static readonly string[] Roles = { "Idle", "Walk", "Run", "Attack1", "Attack2", "Damage", "Death" };

        [MenuItem(Menu + "Build Assets")]
        public static void BuildAssets()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Use Edit Mode.");
            foreach (var folder in new[] { ClipFolder, Folder + "/Animations/Controllers", Folder + "/Materials", Folder + "/Prefabs" })
                EnsureFolder(folder);
            ConfigureModel();
            ConfigureTexture(TexturePath, false);
            var clips = Roles.Select((role, index) => ExtractClip(role, index < 3)).ToArray();
            var set = CloneOrLoad<MMOCreatureAnimationSet>(MMOOrjinAuthoringInstaller.AnimationSetPath, AnimationSetPath);
            var controller = MMOLayeredAnimationInstaller.RebuildRigController("Embercrest");
            var template = AssetDatabase.LoadAssetAtPath<MMOCreatureAnimationSet>(MMOOrjinAuthoringInstaller.AnimationSetPath);
            set.Configure(controller, clips[0], clips[1], clips[2], clips[3], clips[4], clips[5], clips[6],
                1.65f, 8.7f, template.AttackPrioritySeconds,
                template.DamageReactionCooldownSeconds, template.MovementDampSeconds, false, 0);
            set.ConfigureCasting(null, null);
            EditorUtility.SetDirty(set);
            var loot = CreateLoot();
            var baseEnemy = CreateDefinition(7, loot);
            var variant = CreateDefinition(8, loot);
            var visual = AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>(VisualPath);
            if (visual == null)
            {
                visual = ScriptableObject.CreateInstance<MMOCreatureVisualDefinition>();
                AssetDatabase.CreateAsset(visual, VisualPath);
            }
            visual.Configure("Embercrest", "Embercrest", AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath),
                AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath), null, set, baseEnemy, new[] { baseEnemy, variant },
                new[] { "Embercrest" }, MMOCreatureBodyType.Biped, 2.15f, .53f, 2.15f,
                new Vector3(0, 1.075f, 0), Vector3.zero, Vector3.zero, 0, .30f, 0);
            EditorUtility.SetDirty(visual);
            var prefab = BuildGrounded(visual);
            CreateLevelPrefab(prefab, variant, VariantPath);
            AssetDatabase.SaveAssets();
            Inspect();
        }

        private static MMOEnemyDefinition CreateDefinition(int level, MMOLootTable loot)
        {
            string suffix = level == 7 ? "" : "_Level8";
            var profile = CloneOrLoad<MMOCharacterProfile>(
                $"Assets/_Project/Configs/Characters/SunscaleOrjin{suffix}.asset",
                $"Assets/_Project/Configs/Characters/Embercrest{suffix}.asset");
            var data = new SerializedObject(profile);
            data.FindProperty("displayName").stringValue = "Embercrest";
            data.FindProperty("portraitTint").colorValue = new Color(.85f, .38f, .12f);
            data.ApplyModifiedPropertiesWithoutUndo();
            var enemy = CloneOrLoad<MMOEnemyDefinition>(
                $"Assets/_Project/Configs/Enemies/SunscaleOrjin{suffix}_Aggressive.asset",
                $"Assets/_Project/Configs/Enemies/Embercrest{suffix}_Aggressive.asset");
            var definition = new SerializedObject(enemy);
            definition.FindProperty("characterProfile").objectReferenceValue = profile;
            definition.FindProperty("lootTable").objectReferenceValue = loot;
            definition.ApplyModifiedPropertiesWithoutUndo();
            return enemy;
        }

        private static MMOLootTable CreateLoot()
        {
            const string path = "Assets/_Project/Configs/Items/Embercrest_Scale.asset";
            var item = CloneOrLoad<MMOItemDefinition>("Assets/_Project/Configs/Items/SunscaleOrjin_Scale.asset", path);
            item.Configure("embercrest_scale", "Embercrest Scale", "A coppery scale from an Embercrest.",
                item.ItemType, item.Quality, 20, 14, item.Icon);
            EditorUtility.SetDirty(item);
            var catalog = AssetDatabase.LoadAssetAtPath<MMOItemCatalog>("Assets/_Project/Configs/Items/Starter_Item_Catalog.asset");
            if (!catalog.Items.Contains(item))
            {
                catalog.Configure(catalog.Items.Append(item).ToArray());
                EditorUtility.SetDirty(catalog);
            }
            var content = AssetDatabase.LoadAssetAtPath<MMORealmContent>("Assets/Resources/RPGClone/Realm/Content.asset");
            if (!content.items.Contains(item))
            {
                content.items.Add(item);
                EditorUtility.SetDirty(content);
            }
            const string tablePath = "Assets/_Project/Configs/Loot/Embercrest_Trash_Loot.asset";
            var table = CloneOrLoad<MMOLootTable>("Assets/_Project/Configs/Loot/SunscaleOrjin_Trash_Loot.asset", tablePath);
            table.Configure(new[] { new MMOLootTableEntry(item, .65f, 1, 2) });
            EditorUtility.SetDirty(table);
            return table;
        }

        private static void ConfigureModel()
        {
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null) throw new FileNotFoundException("ARP Embercrest FBX missing", ModelPath);
            importer.animationType = ModelImporterAnimationType.Generic; importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true; importer.optimizeGameObjects = false;
            importer.importCameras = false; importer.importLights = false; importer.importVisibility = false; importer.importConstraints = false;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal; importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var clips = importer.defaultClipAnimations;
            if (clips.Length != 7) throw new InvalidOperationException($"Expected seven ARP takes, found {clips.Length}.");
            foreach (var clip in clips)
            {
                string take = clip.takeName.Split('|').Last();
                string role = take == "Ready1H" ? "Idle" : take == "Attack1H_0" ? "Attack1" : take == "Attack1H_1" ? "Attack2" : take == "CombatWound" ? "Damage" : take;
                if (!Roles.Contains(role)) throw new InvalidOperationException("Unexpected exported take: " + take);
                clip.name = "Embercrest_" + role; clip.loopTime = role is "Idle" or "Walk" or "Run"; clip.loopPose = clip.loopTime;
                clip.lockRootRotation = true; clip.lockRootHeightY = true; clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true; clip.keepOriginalPositionY = true; clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips; importer.SaveAndReimport();
        }

        private static AnimationClip ExtractClip(string role, bool loop)
        {
            string name = "Embercrest_" + role;
            var source = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Single(c => c.name == name);
            string path = ClipFolder + "/" + name + ".anim";
            var output = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (output == null) { output = new AnimationClip(); AssetDatabase.CreateAsset(output, path); }
            EditorUtility.CopySerialized(source, output); output.name = name;
            var settings = AnimationUtility.GetAnimationClipSettings(output); settings.loopTime = loop; settings.loopBlend = loop;
            AnimationUtility.SetAnimationClipSettings(output, settings); EditorUtility.SetDirty(output); return output;
        }

        private static GameObject BuildGrounded(MMOCreatureVisualDefinition visual)
        {
            var prefab = MMOCreatureVisualAuthoringInstaller.BuildCreaturePrefab(visual);
            if (prefab == null) throw new InvalidOperationException("Shared prefab generation failed.");
            var temp = Object.Instantiate(prefab); temp.hideFlags = HideFlags.HideAndDontSave;
            float min;
            try { var model = temp.GetComponentInChildren<Animator>(true).gameObject; visual.AnimationSet.Idle.SampleAnimation(model, 0); min = MMOOrjinAuthoringInstaller.MeshFloor(temp); }
            finally { Object.DestroyImmediate(temp); }
            var so = new SerializedObject(visual); so.FindProperty("visualLocalOffset").vector3Value = new Vector3(0, .008f - min, 0); so.ApplyModifiedPropertiesWithoutUndo();
            return MMOCreatureVisualAuthoringInstaller.BuildCreaturePrefab(visual);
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

        private static Scene CurrentWorld()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != MMOOrjinAuthoringInstaller.WorldPath || scene.rootCount == 0)
                throw new InvalidOperationException("Open Experimental_ClassicInspiredWorld in Edit Mode.");
            return scene;
        }

        [MenuItem(Menu + "Place One Near Start")]
        public static void Place()
        {
            Scene scene = CurrentWorld();
            var roots = scene.GetRootGameObjects();
            var enemies = roots.SelectMany(g => g.GetComponentsInChildren<MMOEnemyController>(true)).ToArray();
            var existing = enemies.FirstOrDefault(e => e.Definition != null && e.Definition.name.StartsWith("Embercrest_"));
            if (existing != null) { Frame(existing.gameObject); return; }
            var start = roots.SelectMany(g => g.GetComponentsInChildren<WorldRegionMarker>(true))
                .Single(m => m.MarkerType == WorldRegionMarkerType.PlayerSpawn).transform.position;
            var territories = roots.Single(g => g.name == "06 Territories").transform;
            var terrains = roots.SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).Where(t => t.isActiveAndEnabled).ToArray();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab || prefab.GetComponent<MMOEnemyController>().Definition.Level != 7)
                throw new InvalidOperationException("Build the level 7 prefab first.");
            Physics.SyncTransforms();
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(start, out var origin, 8, NavMesh.AllAreas))
                throw new InvalidOperationException("Spawn is outside navigation.");
            for (int radius = 23; radius <= 31; radius += 2)
            for (int i = 0; i < 36; i++)
            {
                float yaw = i % 2 == 0 ? i * 5 : -(i + 1) * 5;
                var p = start + Quaternion.Euler(0, yaw, 0) * Vector3.forward * radius;
                var terrain = terrains.FirstOrDefault(t => p.x >= t.transform.position.x && p.z >= t.transform.position.z &&
                    p.x <= t.transform.position.x + t.terrainData.size.x && p.z <= t.transform.position.z + t.terrainData.size.z);
                if (!terrain) continue;
                p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
                if (!NavMesh.SamplePosition(p, out var hit, 1, NavMesh.AllAreas)) continue;
                p = hit.position;
                if (enemies.Any(e => Vector3.Distance(e.transform.position, p) < 5)) continue;
                if (!NavMesh.CalculatePath(origin.position, p, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                if (Physics.CheckCapsule(p + Vector3.up * .88f, p + Vector3.up * 1.8f, .72f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Linecast(start + Vector3.up * 1.6f, p + Vector3.up * 1.2f, ~0, QueryTriggerInteraction.Ignore)) continue;
                var parent = territories.Find("Embercrest Review");
                if (parent == null)
                {
                    var group = new GameObject("Embercrest Review");
                    Undo.RegisterCreatedObjectUndo(group, "Create Embercrest review group");
                    group.transform.SetParent(territories, false);
                    parent = group.transform;
                }
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                Undo.RegisterCreatedObjectUndo(instance, "Place Embercrest");
                instance.name = "Embercrest";
                instance.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(start - p, Vector3.up)));
                var enemy = instance.GetComponent<MMOEnemyController>();
                var data = new SerializedObject(enemy);
                data.FindProperty("stableSpawnId").stringValue = Guid.NewGuid().ToString("N");
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                EditorSceneManager.MarkSceneDirty(scene);
                Frame(instance);
                Inspect();
                return;
            }
            throw new InvalidOperationException("No clear reachable position found near PlayerSpawn.");
        }

        private static void Frame(GameObject instance)
        {
            Selection.activeGameObject = instance;
            var view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                var angle = instance.transform.rotation * Quaternion.Euler(10, 155, 0);
                view.LookAt(instance.transform.position + Vector3.up * 1.05f, angle, 2.6f, false, true);
                view.Repaint();
            }
        }

        [MenuItem(Menu + "Inspect")]
        public static void Inspect()
        {
            var scene = SceneManager.GetActiveScene();
            var report = new StringBuilder();
            report.AppendLine($"{scene.path} roots={scene.rootCount} dirty={scene.isDirty}");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!model || !prefab) throw new InvalidOperationException("Missing Embercrest model or prefab.");
            var anim = prefab.GetComponentInChildren<Animator>(true);
            if (!anim.avatar || !anim.avatar.isValid || anim.avatar.isHuman || !anim.runtimeAnimatorController)
                throw new InvalidOperationException("Invalid Generic Avatar or controller.");
            var skin = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
            report.AppendLine($"Skin {skin.sharedMesh.vertexCount} vertices, {skin.bones.Length} bones, {skin.sharedMaterial.shader.name}");
            foreach (var asset in new[] { prefab, AssetDatabase.LoadAssetAtPath<GameObject>(VariantPath) })
            {
                var enemy = asset.GetComponent<MMOEnemyController>().Definition;
                if (!asset.GetComponent<NavMeshAgent>() || !asset.GetComponent<MMOCreatureAnimator>() ||
                    asset.GetComponent<MMOCharacterIdentity>().Level != enemy.Level || enemy.LootTable.Entries.Count == 0 ||
                    asset.GetComponent<CapsuleCollider>().direction != 1 || asset.GetComponentsInChildren<Component>(true).Any(c => !c))
                    throw new InvalidOperationException("Incomplete prefab " + asset.name);
                report.AppendLine($"{asset.name} level {enemy.Level} HP {enemy.CharacterProfile.MaxHealth} XP {enemy.ExperienceReward}");
            }
            var temp = Object.Instantiate(prefab);
            temp.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var visual = temp.GetComponentInChildren<Animator>(true).gameObject;
                foreach (var role in Roles)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/Embercrest_{role}.anim");
                    var bindings = AnimationUtility.GetCurveBindings(clip);
                    if (bindings.Length < 50 || bindings.Any(b => b.path.Length != 0 && !model.transform.Find(b.path)))
                        throw new InvalidOperationException("Broken bone bindings for " + role);
                    float floor = float.PositiveInfinity;
                    for (int i = 0; i <= 24; i++)
                    {
                        clip.SampleAnimation(visual, clip.length * i / 24f);
                        floor = Mathf.Min(floor, MMOOrjinAuthoringInstaller.MeshFloor(temp));
                    }
                    report.AppendLine($"{role} {clip.length:F3}s loop={clip.isLooping} bindings={bindings.Length} floor={floor:F4}");
                }
            }
            finally { Object.DestroyImmediate(temp); }
            var world = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MMOEnemyController>(true)).ToArray();
            report.AppendLine($"World enemy count {world.Length}");
            foreach (var enemy in world.Where(e => e.Definition != null && e.Definition.name.StartsWith("Embercrest_")))
                report.AppendLine($"Placed {enemy.name} level {enemy.Definition.Level} at {enemy.transform.position:F3} ID {enemy.SpawnId}");
            Directory.CreateDirectory(ReportFolder);
            File.WriteAllText(ReportFolder + "/inspection.txt", report.ToString());
            Debug.Log(report.ToString());
        }

    }
}
