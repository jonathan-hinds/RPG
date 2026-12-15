using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using RPGClone.Abilities;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorTools
{
    public static class MMODedicatedBuilds
    {
        [MenuItem("Tools/RPG Clone/Dedicated/Restart Editor For Build Modules")]
        public static void RestartForBuildModules()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save or review unsaved scene changes before restarting the editor.");
            EditorApplication.OpenProject(Directory.GetCurrentDirectory());
        }

        [MenuItem("Tools/RPG Clone/Dedicated/Prepare Build Content")]
        public static void PrepareContent()
        {
            MMOProjectileAuthoring.Prepare();
            const string path = "Assets/Resources/RPGClone/Realm/Content.asset";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            MMORealmContent content = AssetDatabase.LoadAssetAtPath<MMORealmContent>(path);
            bool create = content == null;
            if (create) content = ScriptableObject.CreateInstance<MMORealmContent>();
            content.items = Assets<MMOItemDefinition>();
            content.abilities = Assets<MMOAbilityDefinition>();
            content.quests = Assets<MMOQuestDefinition>();
            RequireUnique(content.items.Select(item => item.ItemId), "item");
            RequireUnique(content.abilities.Select(ability => ability.AbilityId), "ability");
            RequireUnique(content.quests.Select(quest => quest.QuestId), "quest");
            if (create) AssetDatabase.CreateAsset(content, path);
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
            ExportCreationTemplates();
            Directory.CreateDirectory("Library/DedicatedBuild");
            File.WriteAllText("Library/DedicatedBuild/preparation.json", JsonUtility.ToJson(new Preparation
            {
                linuxSupported = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64),
                sceneDirty = SceneManager.GetActiveScene().isDirty,
                items = content.items.Count, abilities = content.abilities.Count, quests = content.quests.Count
            }, true));
            Debug.Log($"Dedicated build content prepared: {content.items.Count} items, {content.abilities.Count} abilities, {content.quests.Count} quests.");
        }

        private static List<T> Assets<T>() where T : UnityEngine.Object => AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Project" })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal)
            .Select(AssetDatabase.LoadAssetAtPath<T>).Where(asset => asset != null).ToList();

        private static void RequireUnique(IEnumerable<string> ids, string type)
        {
            HashSet<string> seen = new(StringComparer.Ordinal);
            foreach (string id in ids)
                if (string.IsNullOrWhiteSpace(id) || !seen.Add(id)) throw new InvalidOperationException($"Missing or duplicate {type} ID: {id}");
        }

        private static void ExportCreationTemplates()
        {
            MMOCharacterArchetypeCatalog catalog = AssetDatabase.LoadAssetAtPath<MMOCharacterArchetypeCatalog>("Assets/_Project/Configs/Archetypes/Playable_Archetype_Catalog.asset");
            if (catalog == null) throw new InvalidOperationException("The playable archetype catalog is missing.");
            StringBuilder json = new("{");
            bool first = true;
            foreach (MMOCharacterArchetypeDefinition archetype in catalog.Archetypes)
            {
                if (archetype == null) continue;
                MMOCharacterSaveData character = new() { race = archetype.Race, characterClass = archetype.CharacterClass,
                    currentHealth = archetype.StartingProfile.MaxHealth, currentMana = archetype.StartingProfile.MaxMana };
                int index = 0;
                foreach (MMOItemStack stack in archetype.StartingInventoryItems)
                    if (stack != null && !stack.IsEmpty) character.inventory.Add(new MMOInventorySlotSaveData { slotIndex = index++, itemId = stack.Item.ItemId, quantity = stack.Quantity });
                foreach (MMOItemDefinition item in archetype.StartingEquipment)
                    if (item != null && item.IsEquipment) character.equipment.Add(new MMOEquipmentSlotSaveData { slotType = item.EquipmentSlot, itemId = item.ItemId });
                HashSet<MMOWeaponType> skills = new(archetype.StartingWeaponSkills) { MMOWeaponType.Unarmed };
                foreach (MMOItemDefinition item in archetype.StartingEquipment)
                    if (item != null && (item.IsWeapon || item.IsShield)) skills.Add(item.WeaponType);
                foreach (MMOWeaponType skill in skills.OrderBy(skill => (int)skill))
                    if (skill != MMOWeaponType.None) character.weaponSkills.Add(new MMOWeaponSkillSaveEntry { weaponType = skill, skillValue = 5 });
                if (!first) json.Append(',');
                first = false;
                json.Append('"').Append((int)archetype.Race).Append(':').Append((int)archetype.CharacterClass).Append("\":").Append(JsonUtility.ToJson(character));
            }
            json.Append('}');
            Directory.CreateDirectory("Server");
            File.WriteAllText("Server/creation_templates.json", json.ToString());
        }

        [Serializable] private sealed class Preparation { public bool linuxSupported; public bool sceneDirty; public int items; public int abilities; public int quests; }
    }
}
