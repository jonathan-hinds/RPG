using System;
using System.IO;
using System.Linq;
using System.Text;
using RPGClone.Animation;
using RPGClone.Enemies;
using RPGClone.Characters;
using RPGClone.Inventory;
using RPGClone.Loot;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;

namespace RPGClone.EditorTools
{
    public static class MMOBoarAuthoringInstaller
    {
        public const string Folder = "Assets/Characters/Boar";
        public const string ModelPath = Folder + "/Models/Boar.fbx";
        public const string ClipFolder = Folder + "/Animations/Clips";
        public const string AnimationSetPath = ClipFolder + "/Boar_AnimationSet.asset";
        public const string VisualPath = Folder + "/Boar_Visual.asset";
        public const string PrefabPath = Folder + "/Prefabs/BoarEnemy.prefab";
        public const string EnemyPath = "Assets/_Project/Configs/Enemies/Boar_Aggressive.asset";
        public const string ProfilePath = "Assets/_Project/Configs/Characters/Boar.asset";
        public const string LootPath = "Assets/_Project/Configs/Loot/Boar_Trash_Loot.asset";
        private const string ReportFolder = "Library/BoarIntegration";

        [MenuItem("Tools/RPG Clone/Creatures/Boar/Set Windmill Boars To Levels 4 And 5")]
        public static void SetWindmillBoarLevels()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/OrcishStarterValley.unity" || scene.rootCount == 0)
                throw new InvalidOperationException("Open OrcishStarterValley in Edit Mode before tuning its Boars.");

            int[] level4Numbers = { 12, 15, 17 };
            int[] level5Numbers = { 13, 14, 16 };
            MMOEnemyController[] allEnemies = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MMOEnemyController>(true)).ToArray();
            var targets = level4Numbers.Concat(level5Numbers).ToDictionary(
                number => number,
                number => allEnemies.Single(enemy => enemy.name == $"Boar ({number})"));
            if (targets.Values.Any(enemy => enemy.Definition?.CharacterProfile?.DisplayName != "Boar"))
                throw new InvalidOperationException("A selected windmill spawn is not configured as a Boar.");

            var originalTransforms = allEnemies.ToDictionary(enemy => enemy,
                enemy => (enemy.transform.position, enemy.transform.rotation, enemy.transform.localScale));
            var untouched = allEnemies.Except(targets.Values).ToDictionary(enemy => enemy,
                enemy => (enemy.Definition, JsonUtility.ToJson(enemy.GetComponent<MMOCharacterIdentity>())));
            MMOEnemyDefinition level4 = CreateBoarLevelVariant(4);
            MMOEnemyDefinition level5 = CreateBoarLevelVariant(5);

            // Register both variants with the same visual definition used by the shared rebuild tools.
            var visual = AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>(VisualPath);
            var serializedVisual = new SerializedObject(visual);
            SerializedProperty matches = serializedVisual.FindProperty("matchingEnemyDefinitions");
            foreach (MMOEnemyDefinition variant in new[] { level4, level5 })
            {
                bool present = Enumerable.Range(0, matches.arraySize)
                    .Any(index => matches.GetArrayElementAtIndex(index).objectReferenceValue == variant);
                if (!present)
                {
                    int index = matches.arraySize++;
                    matches.GetArrayElementAtIndex(index).objectReferenceValue = variant;
                }
            }
            serializedVisual.ApplyModifiedPropertiesWithoutUndo();

            var report = new StringBuilder();
            foreach (var target in targets.OrderBy(pair => pair.Key))
            {
                MMOEnemyController enemy = target.Value;
                var identity = enemy.GetComponent<MMOCharacterIdentity>();
                Undo.RecordObjects(new UnityEngine.Object[] { enemy, identity }, "Set windmill Boar level and stats");
                MMOEnemyDefinition definition = level4Numbers.Contains(target.Key) ? level4 : level5;
                enemy.SetDefinition(definition, true);
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
                PrefabUtility.RecordPrefabInstancePropertyModifications(identity);
                EditorUtility.SetDirty(enemy);
                EditorUtility.SetDirty(identity);
                if (identity.Level != definition.Level || identity.Profile != definition.CharacterProfile
                    || identity.Health.MaxValue != definition.CharacterProfile.MaxHealth)
                    throw new InvalidOperationException($"{enemy.name} did not receive its level and stats.");
                report.AppendLine($"{enemy.name}: level {identity.Level}, HP {identity.Health.MaxValue}, " +
                    $"base damage {identity.Stats.MeleeMinDamage}-{identity.Stats.MeleeMaxDamage}, " +
                    $"base armor {identity.Stats.BaseArmor}, base attack power {identity.Stats.BaseAttackPower}, " +
                    $"XP {definition.ExperienceReward}; profile={identity.Profile.name}");
            }

            foreach (var entry in originalTransforms)
            {
                var transform = entry.Key.transform;
                if (transform.position != entry.Value.Item1 || transform.rotation != entry.Value.Item2
                    || transform.localScale != entry.Value.Item3)
                    throw new InvalidOperationException($"Placement changed for {entry.Key.name}.");
            }
            foreach (var entry in untouched)
                if (entry.Key.Definition != entry.Value.Item1
                    || JsonUtility.ToJson(entry.Key.GetComponent<MMOCharacterIdentity>()) != entry.Value.Item2)
                    throw new InvalidOperationException($"Unrelated enemy changed: {entry.Key.name}.");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the Boar level overrides.");
            Directory.CreateDirectory(ReportFolder);
            report.AppendLine($"Validated six targeted Boars, {untouched.Count} unchanged enemies, and unchanged placements for all {allEnemies.Length} enemies. Scene roots: {scene.rootCount}.");
            File.WriteAllText(ReportFolder + "/windmill-boar-levels.txt", report.ToString());
            Debug.Log(report.ToString());
        }

        private static MMOEnemyDefinition CreateBoarLevelVariant(int level)
        {
            string profilePath = $"Assets/_Project/Configs/Characters/Boar_Level{level}.asset";
            string enemyPath = $"Assets/_Project/Configs/Enemies/Boar_Level{level}_Aggressive.asset";
            var sourceProfile = AssetDatabase.LoadAssetAtPath<MMOCharacterProfile>(ProfilePath);
            var profile = CloneOrLoad<MMOCharacterProfile>(ProfilePath, profilePath);
            var stats = new MMOCharacterStats();
            if (level == 4)
                stats.Configure(12, 14, 15, 3, 6, 75, 16, 0, 7f, 10f, 2.1f, 2.8f);
            else if (level == 5)
                stats.Configure(14, 16, 16, 3, 7, 123, 19, 0, 9f, 12f, 2.1f, 2.8f);
            else
                throw new ArgumentOutOfRangeException(nameof(level));
            profile.Configure("Boar", level, level == 4 ? 94 : 114, 0, sourceProfile.PortraitTint,
                sourceProfile.Portrait, sourceProfile.Selectable, sourceProfile.Faction, stats);
            EditorUtility.SetDirty(profile);

            var definition = CloneOrLoad<MMOEnemyDefinition>(EnemyPath, enemyPath);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("characterProfile").objectReferenceValue = profile;
            serialized.FindProperty("experienceReward").intValue = RPGClone.Quests.MMOExperienceScaling.NormalKillExperience(level);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            return definition;
        }

        [MenuItem("Tools/RPG Clone/Creatures/Boar/Install Boar In Active World")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Install Boar in Edit Mode.");
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/OrcishStarterValley.unity") throw new InvalidOperationException("Open OrcishStarterValley before installing Boar.");
            foreach (string folder in new[] {Folder, Folder+"/Models", Folder+"/textures", ClipFolder, Folder+"/Animations/Controllers", Folder+"/Materials", Folder+"/Prefabs"}) EnsureFolder(folder);
            ConfigureModel();
            ConfigureTexture(Folder+"/textures/Boar_BaseColor.jpg",false);
            ConfigureTexture(Folder+"/textures/Boar_Normal.jpg",true);
            string[] roles = {"Idle","Walk","Run","Attack1","Attack2","Damage","Death"};
            AnimationClip[] clips = roles.Select((role,index) => ExtractClip(role,index<3)).ToArray();
            var set = CloneOrLoad<MMOCreatureAnimationSet>("Assets/Characters/Wolf/Animations/Clips/Wolf_AnimationSet.asset",AnimationSetPath);
            var controller = MMOLayeredAnimationInstaller.RebuildRigController("Boar");
            var wolfSet = AssetDatabase.LoadAssetAtPath<MMOCreatureAnimationSet>("Assets/Characters/Wolf/Animations/Clips/Wolf_AnimationSet.asset");
            var wolfSettings = new SerializedObject(wolfSet);
            set.Configure(controller,clips[0],clips[1],clips[2],clips[3],clips[4],clips[5],clips[6],wolfSettings.FindProperty("walkSpeed").floatValue,wolfSettings.FindProperty("runSpeed").floatValue,wolfSet.AttackPrioritySeconds,wolfSet.DamageReactionCooldownSeconds,wolfSet.MovementDampSeconds,false,0);
            set.ConfigureCasting(null,null); EditorUtility.SetDirty(set);
            var profile=CloneOrLoad<MMOCharacterProfile>("Assets/_Project/Configs/Characters/Wolf.asset",ProfilePath);
            var p=new SerializedObject(profile);p.FindProperty("displayName").stringValue="Boar";p.FindProperty("maxHealth").intValue=90;
            p.FindProperty("portraitTint").colorValue=new Color(.52f,.32f,.18f);p.ApplyModifiedPropertiesWithoutUndo();
            var loot=AssetDatabase.LoadAssetAtPath<MMOLootTable>(LootPath);
            if(loot==null){loot=ScriptableObject.CreateInstance<MMOLootTable>();AssetDatabase.CreateAsset(loot,LootPath);}
            loot.Configure(new[]
            {
                new MMOLootTableEntry(AssetDatabase.LoadAssetAtPath<MMOItemDefinition>("Assets/_Project/Configs/Items/Cracked_Tusk.asset"), .4f, 1, 1),
                new MMOLootTableEntry(AssetDatabase.LoadAssetAtPath<MMOItemDefinition>("Assets/_Project/Configs/Items/Matted_Pelt.asset"), .45f, 1, 1),
                new MMOLootTableEntry(AssetDatabase.LoadAssetAtPath<MMOItemDefinition>("Assets/_Project/Configs/Items/boar_meat.asset"), .75f, 1, 2)
            });
            EditorUtility.SetDirty(loot);
            var enemy=CloneOrLoad<MMOEnemyDefinition>("Assets/_Project/Configs/Enemies/Wolf_Aggressive.asset",EnemyPath);
            var e=new SerializedObject(enemy);e.FindProperty("characterProfile").objectReferenceValue=profile;e.FindProperty("lootTable").objectReferenceValue=loot;e.ApplyModifiedPropertiesWithoutUndo();
            var visual=AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>(VisualPath);
            if(visual==null){visual=ScriptableObject.CreateInstance<MMOCreatureVisualDefinition>();AssetDatabase.CreateAsset(visual,VisualPath);}
            visual.Configure("Boar","Boar",AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath),AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/textures/Boar_BaseColor.jpg"),AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/textures/Boar_Normal.jpg"),set,enemy,new[]{enemy},new[]{"Boar"},MMOCreatureBodyType.Quadruped,1.15f,.43f,1.9f,new Vector3(0,.55f,.15f),new Vector3(0,0,-.2f),Vector3.zero,0,.25f,0);
            EditorUtility.SetDirty(visual);
            GameObject prefab=MMOCreatureVisualAuthoringInstaller.BuildCreaturePrefab(visual);
            if(prefab==null) throw new InvalidOperationException("Shared creature prefab authoring failed.");
            var boars=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MMOEnemyController>(true)).Where(c=>c.Definition==enemy).ToArray();
            if(boars.Length==0)
            {
                Vector3 position=FindSpawnPosition();
                var parent=GameObject.Find("Starter World/Placeholder Creature Spawns");
                if(parent==null)throw new InvalidOperationException("The existing creature spawn parent is missing.");
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent.transform);
                Undo.RegisterCreatedObjectUndo(instance,"Place Boar");instance.name="Boar";
                instance.transform.SetPositionAndRotation(position,Quaternion.Euler(0,198,0));
                var identity=new SerializedObject(instance.GetComponent<MMOEnemyController>());
                identity.FindProperty("stableSpawnId").stringValue=Guid.NewGuid().ToString("N");identity.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.GetComponent<MMOEnemyController>());
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject=instance;
            }
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save the active world.");
            Debug.Log("Boar installed through the shared creature pipeline with seven animations. Existing world placements were preserved.");
            Inspect();
        }

        private static void ConfigureModel()
        {
            var importer=AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if(importer==null)throw new FileNotFoundException("Auto-Rig Pro Boar FBX is missing.",ModelPath);
            importer.animationType=ModelImporterAnimationType.Generic;
            importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation=true;importer.optimizeGameObjects=false;
            importer.importCameras=false;importer.importLights=false;importer.importVisibility=false;importer.importConstraints=false;
            importer.animationCompression=ModelImporterAnimationCompression.Optimal;
            importer.materialImportMode=ModelImporterMaterialImportMode.None;
            var clips=importer.defaultClipAnimations;
            if(clips.Length!=7)throw new InvalidOperationException($"Expected seven ARP takes; found {clips.Length}.");
            foreach(var clip in clips)
            {
                string name=clip.takeName.Split('|').Last();
                clip.name="Boar_"+(name=="Stand"?"Idle":name=="AttackUnarmed_0"?"Attack1":name=="AttackUnarmed_1"?"Attack2":name=="CombatWound"?"Damage":name);
                clip.loopTime=name=="Stand"||name=="Walk"||name=="Run";clip.loopPose=clip.loopTime;
                clip.lockRootRotation=true;clip.lockRootHeightY=true;clip.lockRootPositionXZ=true;
                clip.keepOriginalOrientation=true;clip.keepOriginalPositionY=true;clip.keepOriginalPositionXZ=true;
            }
            importer.clipAnimations=clips;importer.SaveAndReimport();
        }

        private static AnimationClip ExtractClip(string role,bool loop)
        {
            string outputName="Boar_"+role;
            var source=AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Single(c=>c.name==outputName);
            string path=ClipFolder+"/"+outputName+".anim";
            var output=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(output==null){output=new AnimationClip();AssetDatabase.CreateAsset(output,path);}
            EditorUtility.CopySerialized(source,output);output.name=outputName;
            var settings=AnimationUtility.GetAnimationClipSettings(output);settings.loopTime=loop;settings.loopBlend=loop;
            AnimationUtility.SetAnimationClipSettings(output,settings);EditorUtility.SetDirty(output);
            return output;
        }

        private static T CloneOrLoad<T>(string referencePath,string outputPath) where T:ScriptableObject
        {
            T result=AssetDatabase.LoadAssetAtPath<T>(outputPath);
            if(result==null){result=ScriptableObject.CreateInstance<T>();EditorUtility.CopySerialized(AssetDatabase.LoadAssetAtPath<T>(referencePath),result);result.name=Path.GetFileNameWithoutExtension(outputPath);AssetDatabase.CreateAsset(result,outputPath);}
            return result;
        }

        private static void ConfigureTexture(string path,bool normal)
        {
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new FileNotFoundException("Boar texture missing.",path);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!normal;importer.SaveAndReimport();
        }

        private static Vector3 FindSpawnPosition()
        {
            foreach(Vector2 candidate in new[]{new Vector2(-35,-159),new Vector2(-33,-158),new Vector2(-31,-163)})
            {
                var terrain=Terrain.activeTerrain;
                Vector3 p=new Vector3(candidate.x,terrain!=null?terrain.SampleHeight(new Vector3(candidate.x,0,candidate.y))+terrain.transform.position.y:16,candidate.y);
                if(NavMesh.SamplePosition(p,out NavMeshHit hit,5,NavMesh.AllAreas))return hit.position;
            }
            throw new InvalidOperationException("No walkable Boar position near the player start was found on the existing NavMesh.");
        }

        private static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path))return;
            string parent=Path.GetDirectoryName(path).Replace('\\','/');EnsureFolder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }

        [MenuItem("Tools/RPG Clone/Creatures/Boar/Inspect Import And Scene")]
        public static void Inspect()
        {
            Directory.CreateDirectory(ReportFolder);
            var report = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            report.AppendLine($"Scene: {scene.path}; dirty: {scene.isDirty}; playing: {EditorApplication.isPlaying}");
            foreach (MMOEnemyController enemy in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MMOEnemyController>(true)))
                report.AppendLine($"Enemy: {enemy.name}; position: {enemy.transform.position:F3}; definition: {enemy.Definition?.name}; spawn: {enemy.SpawnId}");
            foreach (string path in new[] { ModelPath, "Assets/Characters/Wolf/Models/wolf2.fbx" })
            {
                report.AppendLine("MODEL " + path);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                report.AppendLine($"Importer: {importer?.animationType}; avatarSetup: {importer?.avatarSetup}; scale: {importer?.globalScale}");
                if (importer != null)
                    foreach (var clip in importer.defaultClipAnimations) report.AppendLine($"TAKE {clip.name} / {clip.takeName}: {clip.firstFrame}-{clip.lastFrame}");
                foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
                    report.AppendLine($"CLIP {clip.name}: {clip.length:F4}s, {clip.frameRate}fps; bindings {AnimationUtility.GetCurveBindings(clip).Length}; paths: " + string.Join(", ", AnimationUtility.GetCurveBindings(clip).Select(b => b.path).Distinct().Take(9)));
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model != null)
                {
                    report.AppendLine("BONES " + string.Join("\n", model.GetComponentsInChildren<Transform>(true).Select(t => AnimationUtility.CalculateTransformPath(t,model.transform))));
                    foreach (var avatar in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>()) report.AppendLine($"AVATAR {avatar.name}: valid={avatar.isValid} humanoid={avatar.isHuman}");
                }
            }
            foreach (string path in new[] {"Assets/Characters/Wolf/Prefabs/WolfEnemy.prefab", "Assets/Characters/Bristleback/Prefabs/BristlebackEnemy.prefab"})
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                report.AppendLine(path + ": " + string.Join(", ",p.GetComponents<Component>().Select(c => c.GetType().Name)));
            }
            File.WriteAllText(ReportFolder + "/inspection.txt",report.ToString());
            Debug.Log("Boar import and enemy pattern inspection written to " + ReportFolder + "/inspection.txt");
        }
    }
}
