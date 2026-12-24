using System.Collections.Generic;
using System.Linq;
using RPGClone.Inventory;
using RPGClone.Crafting;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTools
{
    public static class MMOEnchantingAuthoring
    {
        const string Items = "Assets/_Project/Configs/Items/";
        const string JobPath = "Assets/Resources/RPGClone/Professions/Enchanting.asset";

        static Sprite Icon(string id)
        {
            string path = "Assets/_Project/UI/Icons/Items/Enchanting/" + id + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new System.Exception(path);
        }

        [MenuItem("Tools/RPG Clone/Author Enchanting")]
        public static void Author()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MMOItemCatalog>(Items + "Starter_Item_Catalog.asset");
            var items = catalog.Items.ToList();
            MMOItemDefinition Material(string id, string title, string description, MMOItemQuality quality)
            {
                string path = Items + id + ".asset";
                var item = AssetDatabase.LoadAssetAtPath<MMOItemDefinition>(path);
                if (!item)
                {
                    item = ScriptableObject.CreateInstance<MMOItemDefinition>();
                    AssetDatabase.CreateAsset(item, path);
                }
                item.Configure(id, title, description, MMOItemType.Material, quality, 40, 1, Icon(id));
                EditorUtility.SetDirty(item);
                if (!items.Contains(item)) items.Add(item);
                return item;
            }

            var dust = Material("glimmer_dust", "Glimmer Dust", "The foundation of permanent enchantments.", MMOItemQuality.Common);
            var residue = Material("imprint_residue", "Imprint Residue", "Combine three to form any imprint.", MMOItemQuality.Common);
            var W = Material("imprint_wisdom", "Imprint of Wisdom", "For magic and restoration. Disenchant for 1–2 residue.", MMOItemQuality.Uncommon);
            var F = Material("imprint_fortitude", "Imprint of Fortitude", "For power and defense. Disenchant for 1–2 residue.", MMOItemQuality.Uncommon);
            var C = Material("imprint_curiosity", "Imprint of Curiosity", "For agility and speed. Disenchant for 1–2 residue.", MMOItemQuality.Uncommon);
            var S = Material("small_prism_shard", "Small Prism Shard", "A rare fragment for powerful enchantments.", MMOItemQuality.Rare);
            var L = Material("large_prism_shard", "Large Prism Shard", "A rare crystal for masterwork enchantments.", MMOItemQuality.Rare);
            catalog.Configure(items);
            EditorUtility.SetDirty(catalog);

            var job = AssetDatabase.LoadAssetAtPath<MMOProfession>(JobPath);
            if (!job)
            {
                job = ScriptableObject.CreateInstance<MMOProfession>();
                AssetDatabase.CreateAsset(job, JobPath);
            }
            job.id = "enchanting";
            job.displayName = "Enchanting";
            job.icon = Icon(job.id);
            job.cap = 75;
            job.trainingCopper = 10;
            job.instructions = "Disenchant unequipped gear with bonus stats for dust, imprints and shards. Choose a slot to enchant worn or bagged gear. Learn more from Ilyra in Oathfire.";
            job.recipes = new();
            MMOIngredient Part(MMOItemDefinition item, int n) => new() { item = item, quantity = n };
            foreach (var imprint in new[] { W, F, C })
                job.recipes.Add(new MMORecipe { output = imprint, category = "Reconstruct imprints",
                    required = 1, yellow = 1, green = 1, gray = 1, ingredients = new() { Part(residue, 3) } });
            void Add(string category, MMOEnchantEffect effect, int amount, string text, int level, int powder,
                MMOItemDefinition imprint = null, int count = 0, MMOItemDefinition shard = null, string savedId = null)
            {
                var r = new MMORecipe {
                    // Some lessons predate their current slot. Keep the IDs in learned recipes and item variants.
                    actionId = savedId ?? (category.Replace(" ", "") + "_" + effect).ToLowerInvariant(),
                    category = category, effect = effect, magnitude = amount, effectText = text,
                    actionIcon = imprint ? imprint.Icon : job.icon, required = level, yellow = level + 15,
                    green = level + 25, gray = level + 35, trainingCopper = level == 1 ? 0 : level,
                    ingredients = new() { Part(dust, powder) }
                };
                if (imprint) r.ingredients.Add(Part(imprint, count));
                if (shard) r.ingredients.Add(Part(shard, 1));
                job.recipes.Add(r);
            }
            Add("Gloves", MMOEnchantEffect.Stamina, 2, "+2 Stamina", 1, 1);
            Add("Gloves", MMOEnchantEffect.AttackPower, 4, "+4 Attack Power", 16, 1, F, 1, savedId: "shoulders_strength");
            Add("Gloves", MMOEnchantEffect.Intellect, 3, "+3 Intellect", 39, 2, W, 1);
            Add("Boots", MMOEnchantEffect.Intellect, 2, "+2 Intellect", 1, 1);
            Add("Boots", MMOEnchantEffect.Spirit, 1, "+1 Spirit", 12, 1, savedId: "neck_spirit");
            Add("Boots", MMOEnchantEffect.Stamina, 2, "+2 Stamina", 26, 2, savedId: "waist_stamina");
            Add("Boots", MMOEnchantEffect.Movement, 2, "+2% Movement Speed", 55, 3, C, 2, S);
            Add("Chest", MMOEnchantEffect.Spirit, 3, "+3 Spirit", 10, 2);
            Add("Chest", MMOEnchantEffect.Strength, 2, "+2 Strength", 20, 1, F, 1);
            Add("Chest", MMOEnchantEffect.Armor, 24, "+24 Armor", 23, 2, F, 1, savedId: "wrists_stamina");
            Add("Chest", MMOEnchantEffect.SpellPower, 3, "+3 Spell Power", 60, 3, W, 2, L);
            Add("Pants", MMOEnchantEffect.Agility, 2, "+2 Agility", 15, 1, C, 1);
            Add("Pants", MMOEnchantEffect.Mana, 2, "+2 Mana per 5 sec", 35, 2, W, 1, savedId: "trinket_intellect");
            Add("Pants", MMOEnchantEffect.Stamina, 2, "+2 Stamina", 45, 2);
            Add("Shield", MMOEnchantEffect.Stamina, 2, "+2 Stamina", 5, 1);
            Add("Shield", MMOEnchantEffect.BlockChance, 2, "+2% Block Chance", 32, 2, F, 2, savedId: "ring_spirit");
            Add("Shield", MMOEnchantEffect.Mana, 3, "+3 Mana per 5 sec", 48, 2, W, 2);
            Add("1H Weapon", MMOEnchantEffect.HealingPower, 3, "+3 Healing Power", 20, 1, W, 1, savedId: "back_agility");
            Add("1H Weapon", MMOEnchantEffect.Strength, 2, "+2 Strength", 25, 2, F, 1);
            Add("1H Weapon", MMOEnchantEffect.Damage, 3, "+3 Weapon Damage", 65, 3, F, 2, L);
            Add("2H Weapon", MMOEnchantEffect.Strength, 2, "+2 Strength", 18, 2, F, 1);
            Add("2H Weapon", MMOEnchantEffect.SpellPower, 3, "+3 Spell Power", 40, 2, W, 2, savedId: "shirt_spirit");
            Add("2H Weapon", MMOEnchantEffect.MeleeCrit, 2, "+2% Melee Crit", 50, 3, C, 2, S, savedId: "tabard_stamina");
            Add("2H Weapon", MMOEnchantEffect.Haste, 3, "+3% Attack Speed", 65, 3, C, 2, L);
            Add("Wand", MMOEnchantEffect.Intellect, 1, "+1 Intellect", 8, 1, savedId: "head_intellect");
            Add("Wand", MMOEnchantEffect.SpellPower, 2, "+2 Spell Power", 30, 2, W, 1);
            Add("Wand", MMOEnchantEffect.Damage, 3, "+3 Weapon Damage", 58, 3, F, 2, S);
            job.recipes.Insert(0, new MMORecipe { actionId = "disenchant", actionIcon = Icon("disenchant"),
                category = "Salvage", required = 1, yellow = 16, green = 26, gray = 36 });
            EditorUtility.SetDirty(job);
            AssetDatabase.SaveAssets();
            Debug.Log($"Authored Enchanting, {job.recipes.Count} recipes, {items.Count} catalog items.");
        }
    }
}
