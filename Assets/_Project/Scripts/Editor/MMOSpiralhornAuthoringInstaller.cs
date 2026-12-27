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
using RPGClone.Crafting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RPGClone.EditorTools
{
    public static class MMOSpiralhornAuthoringInstaller
    {
        public const string Folder = "Assets/Characters/Spiralhorn";
        public const string RedFolder = "Assets/Characters/RustmaneSpiralhorn";
        public const string ModelPath = Folder + "/Models/Spiralhorn.fbx";
        public const string ClipFolder = Folder + "/Animations/Clips";
        public const string AnimationSetPath = ClipFolder + "/Spiralhorn_AnimationSet.asset";
        public const string VisualPath = Folder + "/Spiralhorn_Visual.asset";
        public const string RedVisualPath = RedFolder + "/RustmaneSpiralhorn_Visual.asset";
        public const string PrefabPath = Folder + "/Prefabs/SpiralhornEnemy.prefab";
        public const string RedPrefabPath = RedFolder + "/Prefabs/RustmaneSpiralhornEnemy.prefab";
        public const string EnemyPath = "Assets/_Project/Configs/Enemies/Spiralhorn_Docile.asset";
        public const string RedEnemyPath = "Assets/_Project/Configs/Enemies/RustmaneSpiralhorn_Docile.asset";
        public const string WorldPath = "Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity";
        public const string ReportFolder = "Library/SpiralhornIntegration";
        private static readonly string[] Roles = { "Idle", "Walk", "Run", "Attack1", "Attack2", "Damage", "Death" };


        private const string Menu = "Tools/RPG Clone/Creatures/Spiralhorn/";
        public const string VariantPath = Folder + "/Prefabs/Spiralhorn_Level5Enemy.prefab";
        public const string RedVariantPath = RedFolder + "/Prefabs/RustmaneSpiralhorn_Level8Enemy.prefab";

        [MenuItem(Menu + "Build Assets")]
        public static void BuildAssets()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Use Edit Mode.");
            foreach (string folder in new[] { Folder, Folder + "/Models", Folder + "/textures", ClipFolder, Folder + "/Animations/Controllers", Folder + "/Materials", Folder + "/Prefabs", RedFolder, RedFolder + "/textures", RedFolder + "/Materials", RedFolder + "/Prefabs" }) EnsureFolder(folder);
            ConfigureModel();
            ConfigureTexture(Folder + "/textures/Spiralhorn_BaseColor.png", false);
            BakeRustmane();
            ConfigureTexture(RedFolder + "/textures/RustmaneSpiralhorn_BaseColor.png", false);
            AnimationClip[] clips = Roles.Select((role, index) => ExtractClip(role, index < 3)).ToArray();
            var set = CloneOrLoad<MMOCreatureAnimationSet>("Assets/Characters/Orjin/Animations/Clips/Orjin_AnimationSet.asset", AnimationSetPath);
            var controller = MMOLayeredAnimationInstaller.RebuildRigController("Spiralhorn");
            var template = AssetDatabase.LoadAssetAtPath<MMOCreatureAnimationSet>("Assets/Characters/Orjin/Animations/Clips/Orjin_AnimationSet.asset");
            set.Configure(controller, clips[0], clips[1], clips[2], clips[3], clips[4], clips[5], clips[6], 1.65f, 8.7f,
                template.AttackPrioritySeconds, template.DamageReactionCooldownSeconds, template.MovementDampSeconds, false, 0);
            set.ConfigureCasting(null, null); EditorUtility.SetDirty(set);

            var meat = InstallCooking();
            var baseLoot = CreateLoot("Spiralhorn", meat);
            var redLoot = CreateLoot("RustmaneSpiralhorn", meat);
            ConfigureWildlife(baseLoot, redLoot, set);
            Inspect();
        }

        private static void ConfigureWildlife(MMOLootTable baseLoot, MMOLootTable redLoot, MMOCreatureAnimationSet set)
        {
            var base4 = CreateDefinition(false, 4, baseLoot);
            var base5 = CreateDefinition(false, 5, baseLoot);
            var base7 = CreateDefinition(false, 7, baseLoot);
            var base8 = CreateDefinition(false, 8, baseLoot);
            var red9 = CreateDefinition(true, 9, redLoot);
            var red7 = CreateDefinition(true, 7, redLoot);
            var red8 = CreateDefinition(true, 8, redLoot);
            var baseVisual = ConfigureVisual(false, set, base4, base5, base7, base8);
            var redVisual = ConfigureVisual(true, set, red7, red8, red9);
            GameObject basePrefab = BuildGrounded(baseVisual);
            GameObject redPrefab = BuildGrounded(redVisual);
            CreateLevelPrefab(basePrefab, base5, Folder + "/Prefabs/Spiralhorn_Level5Enemy.prefab");
            CreateLevelPrefab(redPrefab, red8, RedFolder + "/Prefabs/RustmaneSpiralhorn_Level8Enemy.prefab");

            CreateLevelPrefab(basePrefab, base7, Folder + "/Prefabs/Spiralhorn_Level7Enemy.prefab");
            CreateLevelPrefab(basePrefab, base8, Folder + "/Prefabs/Spiralhorn_Level8Enemy.prefab");
            CreateLevelPrefab(redPrefab, red9, RedFolder + "/Prefabs/RustmaneSpiralhorn_Level9Enemy.prefab");
            var table = AssetDatabase.LoadAssetAtPath<MMOSkinningTable>(Professions + "SkinningTable.asset");
            foreach (var enemy in new[] { base4, base5, base7, base8, red7, red8, red9 })
                if (!table.wildlife.Contains(enemy)) table.wildlife.Add(enemy);
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureModel()
        {
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null) throw new FileNotFoundException("ARP Spiralhorn FBX missing", ModelPath);
            importer.animationType = ModelImporterAnimationType.Generic; importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true; importer.isReadable = true; importer.optimizeGameObjects = false;
            importer.importCameras = false; importer.importLights = false; importer.importVisibility = false; importer.importConstraints = false;
            importer.animationCompression = ModelImporterAnimationCompression.Off; importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var clips = importer.defaultClipAnimations;
            if (clips.Length != 7) throw new InvalidOperationException($"Expected seven ARP takes, found {clips.Length}.");
            foreach (var clip in clips)
            {
                string take = clip.takeName.Split('|').Last();
                string role = take == "Stand" ? "Idle" : take == "AttackUnarmed_0" ? "Attack1" : take == "AttackUnarmed_1" ? "Attack2" : take == "CombatWound" ? "Damage" : take;
                if (!Roles.Contains(role)) throw new InvalidOperationException("Unexpected exported take: " + take);
                clip.name = "Spiralhorn_" + role; clip.loopTime = role is "Idle" or "Walk" or "Run"; clip.loopPose = clip.loopTime;
                clip.lockRootRotation = true; clip.lockRootHeightY = true; clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true; clip.keepOriginalPositionY = true; clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips; importer.SaveAndReimport();
        }

        private static AnimationClip ExtractClip(string role, bool loop)
        {
            string name = "Spiralhorn_" + role;
            var source = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Single(c => c.name == name);
            string path = ClipFolder + "/" + name + ".anim";
            var output = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (output == null) { output = new AnimationClip(); AssetDatabase.CreateAsset(output, path); }
            EditorUtility.CopySerialized(source, output); output.name = name;
            var settings = AnimationUtility.GetAnimationClipSettings(output); settings.loopTime = loop; settings.loopBlend = loop;
            AnimationUtility.SetAnimationClipSettings(output, settings); EditorUtility.SetDirty(output); return output;
        }

        private static MMOEnemyDefinition CreateDefinition(bool red, int level, MMOLootTable loot)
        {
            string id = red ? "RustmaneSpiralhorn" : "Spiralhorn";
            string suffix = level == (red ? 7 : 4) ? "" : "_Level" + level;
            var profile = CloneOrLoad<MMOCharacterProfile>("Assets/_Project/Configs/Characters/Wolf.asset", $"Assets/_Project/Configs/Characters/{id}{suffix}.asset");
            var stats = new MMOCharacterStats(); int hp;
            switch (level)
            {
                case 4: stats.Configure(12, 15, 15, 3, 6, 44, 17, 0, 7, 10, 2.3f, 3.1f); hp = 98; break;
                case 5: stats.Configure(14, 17, 16, 3, 7, 86, 20, 0, 9, 13, 2.3f, 3.1f); hp = 116; break;
                case 7: stats.Configure(18, 22, 19, 3, 9, red ? 173 : 147, 29, 0, red ? 12 : 11, red ? 17 : 16, 2.3f, 3.2f); hp = red ? 156 : 151; break;
                case 8: stats.Configure(21, 25, 21, 3, 10, red ? 229 : 188, 33, 0, red ? 14 : 13, red ? 19 : 18, 2.3f, 3.2f); hp = red ? 179 : 172; break;
                case 9: stats.Configure(24, 28, 23, 3, 11, 296, 37, 0, 16, 22, 2.3f, 3.2f); hp = 201; break;
                default: throw new ArgumentOutOfRangeException(nameof(level));
            }
            profile.Configure(red ? "Rustmane Spiralhorn" : "Spiralhorn", level, hp, 0, red ? new Color(.71f, .19f, .10f) : new Color(.73f, .48f, .23f), null, true, MMOEntityFaction.Hostile, stats); EditorUtility.SetDirty(profile);
            var enemy = CloneOrLoad<MMOEnemyDefinition>("Assets/_Project/Configs/Enemies/Wolf_Aggressive.asset", $"Assets/_Project/Configs/Enemies/{id}{suffix}_Docile.asset");
            var e = new SerializedObject(enemy);
            e.FindProperty("characterProfile").objectReferenceValue = profile;
            e.FindProperty("disposition").intValue = (int)MMOEnemyDisposition.Docile;
            e.FindProperty("experienceReward").intValue = RPGClone.Quests.MMOExperienceScaling.NormalKillExperience(level);
            e.FindProperty("lootTable").objectReferenceValue = loot;
            e.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(enemy);
            return enemy;
        }

        private const string Items = "Assets/_Project/Configs/Items/";
        private const string Meat = "spiralhorn_meat";
        private const string Professions = "Assets/Resources/RPGClone/Professions/";

        private static MMOItemDefinition InstallCooking()
        {
            var book = AssetDatabase.LoadAssetAtPath<MMOProfession>(Professions + "Cooking.asset");
            var content = AssetDatabase.LoadAssetAtPath<MMORealmContent>("Assets/Resources/RPGClone/Realm/Content.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<MMOItemCatalog>(Items + "Starter_Item_Catalog.asset");
            if (!book || book.recipes.Count != 10 || !content || !catalog)
                throw new InvalidOperationException("Review the cooking book or item catalog before rebuilding.");
            const string icon = "Assets/_Project/UI/Icons/Items/Cooking/spiralhorn_meat.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(icon);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 256;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(icon);
            if (!sprite) throw new InvalidOperationException("Meat icon missing.");

            MMOItemDefinition Register(string source, string id, string title, string description, Sprite image = null)
            {
                var item = CloneOrLoad<MMOItemDefinition>(Items + source + ".asset", Items + id + ".asset");
                var data = new SerializedObject(item);
                data.FindProperty("itemId").stringValue = id;
                data.FindProperty("displayName").stringValue = title;
                data.FindProperty("description").stringValue = description;
                if (image) data.FindProperty("icon").objectReferenceValue = image;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item);
                if (!content.items.Contains(item)) content.items.Add(item);
                if (!catalog.Items.Contains(item)) catalog.Configure(catalog.Items.Append(item).ToArray());
                return item;
            }

            var meat = Register("orjin_meat", Meat, "Spiralhorn Meat",
                "A lean haunch from a Spiralhorn or Rustmane Spiralhorn. Used in Cooking.", sprite);
            void ReplaceRecipe(int skill, string oldId, string newId, string title, string oldMeat)
            {
                var recipe = book.recipes.Single(r => r.required == skill && (r.Id == oldId || r.Id == newId));
                var cut = recipe.ingredients.Single(p => p.item.ItemId == oldMeat || p.item == meat);
                recipe.output = Register(oldId, newId, title, "");
                cut.item = meat;
            }
            ReplaceRecipe(26, "salt_cured_wolf", "spiralhorn_jerky", "Spiralhorn Jerky", "wolf_ribs");
            ReplaceRecipe(60, "razorcrag_roast", "sage_roasted_spiralhorn", "Sage-Roasted Spiralhorn", "boar_meat");
            EditorUtility.SetDirty(book);
            EditorUtility.SetDirty(content);
            EditorUtility.SetDirty(catalog);
            return meat;
        }

        private static MMOLootTable CreateLoot(string id, MMOItemDefinition meat)
        {
            string path = $"Assets/_Project/Configs/Loot/{id}_Trash_Loot.asset";
            var table = AssetDatabase.LoadAssetAtPath<MMOLootTable>(path);
            if (!table) { table = ScriptableObject.CreateInstance<MMOLootTable>(); AssetDatabase.CreateAsset(table, path); }
            table.Configure(new[] { new MMOLootTableEntry(meat, .75f, 1, 2) });
            EditorUtility.SetDirty(table);
            return table;
        }

        // Bake the coat once. Both variants use the standard creature shader in the player.
        [MenuItem(Menu + "Bake Rustmane Coat")]
        private static void BakeRustmane()
        {
            const string path = RedFolder + "/textures/RustmaneSpiralhorn_BaseColor.png";
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!src.LoadImage(File.ReadAllBytes(Folder + "/textures/Spiralhorn_BaseColor.png")))
                    throw new InvalidOperationException("Missing Spiralhorn albedo");
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var mesh = skin.sharedMesh;
                var uv = mesh.uv;
                var tris = mesh.triangles;
                var vert = mesh.vertices.Select(v => skin.transform.TransformPoint(v).y).ToArray();
                float lo = vert.Min(), hi = vert.Max();
                int w = src.width, h = src.height;
                var mask = new byte[w*h];
                for (int i=0; i<uv.Length; i++) uv[i] = new Vector2(uv[i].x*w, uv[i].y*h);
                for (int i=0; i<tris.Length; i+=3)
                {
                    int a=tris[i], b=tris[i+1], c=tris[i+2];
                    if (Mathf.Max(vert[a], vert[b], vert[c]) < Mathf.Lerp(lo,hi,.72f)) continue;
                    Vector2 p=uv[a], d=uv[b]-p, e=uv[c]-p;
                    float det=d.x*e.y-e.x*d.y;
                    if (Mathf.Abs(det)<.0001f) continue;
                    var min=Vector2.Min(p,Vector2.Min(uv[b],uv[c]));
                    var max=Vector2.Max(p,Vector2.Max(uv[b],uv[c]));
                    for(int y=Mathf.Max(0,(int)min.y); y<Mathf.Min(h,max.y); y++)
                    for(int x=Mathf.Max(0,(int)min.x); x<Mathf.Min(w,max.x); x++)
                    {
                        float dx=x+.5f-p.x, dy=y+.5f-p.y;
                        float u=(dx*e.y-dy*e.x)/det, v=(dy*d.x-dx*d.y)/det;
                        if (u<0 || v<0 || u+v>1) continue;
                        float height = Mathf.InverseLerp(lo,hi,vert[a]*(1-u-v)+vert[b]*u+vert[c]*v);
                        mask[y*w+x]=(byte)(255*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,.798f,height)));
                    }
                }
                var pixels=src.GetPixels32();
                for(int i=0; i<pixels.Length; i++)
                {
                    var p=pixels[i];
                    // Chestnut from the original albedo. Keep the golden horns, cream
                    // markings and teal paws while carrying the painted shading through.
                    float warm = Mathf.InverseLerp(3, 30, p.r - p.g);
                    float cream = Mathf.InverseLerp(144, 204, p.g);
                    float strength = warm * (1 - cream * .95f) * (1 - mask[i] / 255f);
                    float value = .80f * (.26f * p.r + .62f * p.g + .12f * p.b);
                    float chroma = p.r - p.b;
                    float undertone = p.g - .5f * (p.r + p.b);
                    Color32 chestnut = new Color(
                        (value + .19f * chroma) / 255f,
                        (value - .08f * chroma + .35f * undertone) / 255f,
                        (value - .18f * chroma) / 255f, p.a / 255f);
                    pixels[i] = Color32.Lerp(p, chestnut, strength);
                }
                src.SetPixels32(pixels);
                File.WriteAllBytes(path,src.EncodeToPNG());
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
            finally { Object.DestroyImmediate(src); }
        }


        private static MMOCreatureVisualDefinition ConfigureVisual(bool red, MMOCreatureAnimationSet set, params MMOEnemyDefinition[] definitions)
        {
            string id = red ? "RustmaneSpiralhorn" : "Spiralhorn"; string path = red ? RedVisualPath : VisualPath;
            var visual = AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>(path);
            if (visual == null) { visual = ScriptableObject.CreateInstance<MMOCreatureVisualDefinition>(); AssetDatabase.CreateAsset(visual, path); }
            visual.Configure(id, red ? "Rustmane Spiralhorn" : "Spiralhorn", AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath),
                AssetDatabase.LoadAssetAtPath<Texture2D>(red ? RedFolder + "/textures/RustmaneSpiralhorn_BaseColor.png" : Folder + "/textures/Spiralhorn_BaseColor.png"),
                null, set, definitions[0], definitions, new[] { red ? "Rustmane Spiralhorn" : "Spiralhorn" },
                MMOCreatureBodyType.Quadruped, 1.86f, .46f, 1.95f, new Vector3(0, .84f, .05f), Vector3.zero, Vector3.zero, 0, .25f, 0);
            EditorUtility.SetDirty(visual); return visual;
        }

        private static GameObject BuildGrounded(MMOCreatureVisualDefinition visual)
        {
            var prefab = MMOCreatureVisualAuthoringInstaller.BuildCreaturePrefab(visual);
            if (prefab == null) throw new InvalidOperationException("Shared prefab generation failed.");
            var temp = Object.Instantiate(prefab); temp.hideFlags = HideFlags.HideAndDontSave;
            float min;
            try { var model = temp.GetComponentInChildren<Animator>(true).gameObject; visual.AnimationSet.Idle.SampleAnimation(model, 0); min = MMOOrjinAuthoringInstaller.MeshFloor(temp); }
            finally { Object.DestroyImmediate(temp); }
            var so = new SerializedObject(visual); so.FindProperty("visualLocalOffset").vector3Value = new Vector3(0, .010f - min, 0); so.ApplyModifiedPropertiesWithoutUndo();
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

        [MenuItem(Menu + "Place Pair Near Start")]
        public static void Place()
        {
            var scene = CurrentWorld();
            PlaceNearStart(scene, false);
            PlaceNearStart(scene, true);
            Inspect();
            var pair = scene.GetRootGameObjects().Single(g => g.name == "06 Territories").transform.Find("Spiralhorn Review");
            if (pair && pair.childCount == 2 && SceneView.lastActiveSceneView)
            {
                var mid = (pair.GetChild(0).position + pair.GetChild(1).position) * .5f;
                var size = Vector3.Distance(pair.GetChild(0).position, pair.GetChild(1).position) * .65f + 1.5f;
                SceneView.lastActiveSceneView.LookAt(mid + Vector3.up * .9f, Quaternion.Euler(12, 0, 0), size, false, true);
            }
        }

        private static void PlaceNearStart(Scene scene, bool red)
        {
            var title = red ? "Rustmane Spiralhorn" : "Spiralhorn";
            var roots = scene.GetRootGameObjects();
            var enemies = roots.SelectMany(g => g.GetComponentsInChildren<MMOEnemyController>(true)).ToArray();
            var existing = enemies.FirstOrDefault(e => e.Definition != null && e.Definition.name.StartsWith(red ? "RustmaneSpiralhorn_" : "Spiralhorn_"));
            if (existing != null) { Frame(existing.gameObject); return; }
            var start = roots.SelectMany(g => g.GetComponentsInChildren<WorldRegionMarker>(true))
                .Single(m => m.MarkerType == WorldRegionMarkerType.PlayerSpawn).transform.position;
            var territories = roots.Single(g => g.name == "06 Territories").transform;
            var terrains = roots.SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).Where(t => t.isActiveAndEnabled).ToArray();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(red ? RedPrefabPath : PrefabPath);
            if (!prefab || prefab.GetComponent<MMOEnemyController>().Definition.Level != (red ? 7 : 4))
                throw new InvalidOperationException("Build the creature prefabs first.");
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
                var parent = territories.Find("Spiralhorn Review");
                if (parent == null)
                {
                    var group = new GameObject("Spiralhorn Review");
                    Undo.RegisterCreatedObjectUndo(group, "Create Spiralhorn review group");
                    group.transform.SetParent(territories, false);
                    parent = group.transform;
                }
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                Undo.RegisterCreatedObjectUndo(instance, "Place Spiralhorn");
                instance.name = title;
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
            if (!model || !prefab) throw new InvalidOperationException("Missing Spiralhorn model or prefab.");
            var anim = prefab.GetComponentInChildren<Animator>(true);
            if (!anim.avatar || !anim.avatar.isValid || anim.avatar.isHuman || !anim.runtimeAnimatorController)
                throw new InvalidOperationException("Invalid Generic Avatar or controller.");
            var skin = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
            report.AppendLine($"Skin {skin.sharedMesh.vertexCount} vertices, {skin.bones.Length} bones, {skin.sharedMaterial.shader.name}");
            foreach (var asset in new[]
            {
                prefab, AssetDatabase.LoadAssetAtPath<GameObject>(VariantPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Prefabs/Spiralhorn_Level7Enemy.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Prefabs/Spiralhorn_Level8Enemy.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(RedPrefabPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(RedVariantPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(RedFolder + "/Prefabs/RustmaneSpiralhorn_Level9Enemy.prefab")
            })
            {
                var enemy = asset.GetComponent<MMOEnemyController>().Definition;
                if (enemy.Disposition != MMOEnemyDisposition.Docile || !asset.GetComponent<NavMeshAgent>() || !asset.GetComponent<MMOCreatureAnimator>() ||
                    asset.GetComponent<MMOCharacterIdentity>().Level != enemy.Level || enemy.LootTable.Entries.Count == 0 ||
                    asset.GetComponent<CapsuleCollider>().direction != 2 || asset.GetComponentsInChildren<Component>(true).Any(c => !c))
                    throw new InvalidOperationException("Incomplete prefab " + asset.name);
                if (!MMOSkinningTable.Current.wildlife.Contains(enemy) ||
                    !enemy.LootTable.Entries.Any(entry => entry.Item.ItemId == Meat && entry.DropChance > 0))
                    throw new InvalidOperationException("Missing skinning or meat " + asset.name);
                report.AppendLine($"{asset.name} level {enemy.Level} HP {enemy.CharacterProfile.MaxHealth} XP {enemy.ExperienceReward}");
            }
            var temp = Object.Instantiate(prefab);
            temp.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var visual = temp.GetComponentInChildren<Animator>(true).gameObject;
                foreach (var role in Roles)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/Spiralhorn_{role}.anim");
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
            foreach (var enemy in world.Where(e => e.Definition != null && e.Definition.name.Contains("Spiralhorn_")))
                report.AppendLine($"Placed {enemy.name} level {enemy.Definition.Level} at {enemy.transform.position:F3} ID {enemy.SpawnId}");
            var book = MMOProfession.Cooking;
            var content = AssetDatabase.LoadAssetAtPath<MMORealmContent>("Assets/Resources/RPGClone/Realm/Content.asset");
            if (book.recipes.Count != 10 || book.recipes.Count(r => r.ingredients.Any(p => p.item.ItemId == Meat)) != 2 ||
                book.recipes.Any(r => content.FindItem(r.Id) != r.output || !r.output.Icon ||
                    r.ingredients.Any(p => !p.item.Icon || content.FindItem(p.item.ItemId) != p.item)))
                throw new InvalidOperationException("Cooking or realm catalog mismatch.");
            report.AppendLine($"Cooking {book.recipes.Count} recipes, both Spiralhorn dishes and material registered.");
            Directory.CreateDirectory(ReportFolder);
            File.WriteAllText(ReportFolder + "/inspection.txt", report.ToString());
            Debug.Log(report.ToString());
        }
    }
}
