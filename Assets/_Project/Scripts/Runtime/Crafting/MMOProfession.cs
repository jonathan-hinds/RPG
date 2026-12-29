using System;
using System.Collections.Generic;
using RPGClone.Inventory;
using UnityEngine;

namespace RPGClone.Crafting
{
    [CreateAssetMenu(menuName = "RPG Clone/Crafting/Profession")]
    public sealed class MMOProfession : ScriptableObject
    {
        public string id, displayName;
        public Sprite icon;
        public bool secondary;
        public bool gathering;
        public Abilities.MMOAbilityDefinition trackingAbility;
        public static MMOProfession Herbalism => FindProfession("herbalism");

        public static MMOProfession Tracker(Abilities.MMOAbilityDefinition ability)
        {
            if (!ability || !ability.IsToggled) return null;
            catalog ??= Resources.LoadAll<MMOProfession>("RPGClone/Professions");
            foreach (var job in catalog) if (job && job.trackingAbility == ability) return job;
            return null;
        }
        [TextArea] public string instructions;
        [Min(1)] public int cap = 75;
        [Min(0)] public int trainingCopper = 10;
        public List<MMORecipe> recipes = new();

        public MMORecipe Find(string recipeId) => recipes.Find(r => r.Id == recipeId);
        private static MMOProfession[] catalog;
        public static MMOProfession FindProfession(string id)
        {
            catalog ??= Resources.LoadAll<MMOProfession>("RPGClone/Professions");
            foreach (var job in catalog) if (job && job.id == id) return job;
            return null;
        }
        public static MMOProfession Enchanting => FindProfession("enchanting");
        public static MMOProfession Tailoring => FindProfession("tailoring");
        public static MMOProfession Leatherworking => FindProfession("leatherworking");
        public static MMOProfession Alchemy => FindProfession("alchemy");
        public static MMOProfession Cooking => FindProfession("cooking");
        public static MMOProfession Skinning => FindProfession("skinning");
    }

    [Serializable]
    public sealed class MMOIngredient
    {
        public MMOItemDefinition item;
        [Min(1)] public int quantity = 1;
    }

    [Serializable]
    public sealed class MMORecipe
    {
        public MMOItemDefinition output;
        public int required, yellow, green, gray, trainingCopper;
        public float seconds = 3;
        public List<MMOIngredient> ingredients = new();
        public string actionId, category, effectText;
        public Sprite actionIcon;
        public MMOEnchantEffect effect;
        public int magnitude;
        public bool Targeted => !string.IsNullOrEmpty(actionId);
        public bool Disenchant => actionId == "disenchant";
        public string Id => Targeted ? actionId : output.ItemId;
        public string Title => !Targeted ? output.DisplayName : Disenchant ? "Disenchant" : $"{category}  {effectText}";
        public Sprite Icon => Targeted ? actionIcon : output.Icon;

        public float Chance(int skill, int cap) =>
            skill < required || skill >= cap || skill >= gray ? 0 :
            skill >= green ? .25f : skill >= yellow ? .65f : 1f;

        public int Available(MMOInventoryContainer bags)
        {
            if (!bags || (!Targeted && !output)) return 0;
            if (ingredients.Count == 0) return Disenchant ? 1 : 0;
            int count = int.MaxValue;
            foreach (var part in ingredients)
            {
                if (!part.item || part.quantity <= 0) return 0;
                count = Math.Min(count, bags.CountItem(part.item) / part.quantity);
            }
            return count;
        }

        // Plan the complete exchange on copies. An ingredient can free the last bag slot.
        public bool TryMake(MMOInventoryContainer bags, bool commit, out string failure)
        {
            failure = "Missing ingredients.";
            if (Targeted || Available(bags) == 0) return false;
            var slots = new List<MMOItemStack>();
            foreach (var slot in bags.Slots) slots.Add(slot.Clone());
            foreach (var part in ingredients)
            {
                int left = part.quantity;
                for (int i = slots.Count - 1; i >= 0 && left > 0; --i)
                {
                    var slot = slots[i];
                    if (slot.Item != part.item) continue;
                    int used = Math.Min(left, slot.Quantity);
                    if (used == slot.Quantity) slot.Clear();
                    else slot.Configure(slot.Item, slot.Quantity - used);
                    left -= used;
                }
                if (left != 0) return false;
            }

            var target = slots.Find(s => s.Item == output && s.RemainingStackSpace > 0)
                ?? slots.Find(s => s.IsEmpty);
            if (target == null)
            {
                failure = "Your bags are full.";
                return false;
            }
            target.Configure(output, target.Quantity + 1);
            if (commit)
            {
                using (bags.BeginUpdate())
                    for (int i = 0; i < slots.Count; ++i)
                        if (slots[i].Item != bags.Slots[i].Item || slots[i].Quantity != bags.Slots[i].Quantity)
                            bags.SetSlot(i, slots[i].Item, slots[i].Quantity);
            }
            failure = null;
            return true;
        }
    }

    [Serializable]
    public sealed class MMOProfessionProgress
    {
        public string id;
        public int skill;
        // A retrained apprentice starts at zero but can still use rank-one training.
        public int WorkingRank => Mathf.Max(1, skill);
        public List<string> recipes = new();

        public static List<MMOProfessionProgress> Copy(List<MMOProfessionProgress> source)
        {
            var result = new List<MMOProfessionProgress>();
            if (source != null)
                foreach (var entry in source)
                    if (entry != null) result.Add(new MMOProfessionProgress {
                        id = entry.id, skill = entry.skill,
                        recipes = entry.recipes == null ? new() : new(entry.recipes)
                    });
            return result;
        }
    }
}
