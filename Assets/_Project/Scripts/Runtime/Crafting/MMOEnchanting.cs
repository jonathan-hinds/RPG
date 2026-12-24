using System.Collections.Generic;
using RPGClone.Inventory;
using UnityEngine;

namespace RPGClone.Crafting
{
    public enum MMOEnchantEffect
    {
        None, Stamina, Strength, Agility, Intellect, Spirit, SpellPower, Damage, Haste, Movement, Mana,
        AttackPower, HealingPower, Armor, BlockChance, MeleeCrit
    }

    public static class MMOEnchanting
    {
        public static string Category(MMOItemDefinition item)
        {
            if (item.IsWand) return "Wand";
            if (item.IsShield) return "Shield";
            if (item.IsWeapon) return item.IsTwoHandedWeapon ? "2H Weapon" : "1H Weapon";
            return item.EquipmentSlot switch
            {
                MMOEquipmentSlotType.Hands => "Gloves",
                MMOEquipmentSlotType.Feet => "Boots",
                MMOEquipmentSlotType.Legs => "Pants",
                MMOEquipmentSlotType.Finger1 or MMOEquipmentSlotType.Finger2 => "Ring",
                MMOEquipmentSlotType.Trinket1 or MMOEquipmentSlotType.Trinket2 => "Trinket",
                _ => item.EquipmentSlot.ToString()
            };
        }

        public static bool Fits(MMORecipe recipe, MMOItemDefinition item) =>
            recipe != null && recipe.Targeted && recipe.effect != MMOEnchantEffect.None &&
            item && item.IsEquipment && recipe.category == Category(item);

        public static bool IsImprint(MMOItemDefinition item) => item &&
            item.ItemId is "imprint_wisdom" or "imprint_fortitude" or "imprint_curiosity";

        // One baseline ticket per family keeps off-stat outcomes possible.
        public static Vector3 Weights(MMOItemDefinition item)
        {
            var gear = item.Intrinsic;
            var s = gear.StatBonuses;
            float wisdom = s.Intellect + s.Spirit + s.SpellDamage + s.HealingPower - s.BaseSpellPower;
            float fortitude = s.Stamina + s.Strength + s.BaseAttackPower * .5f;
            float curiosity = s.Agility + .2f * (s.Intellect + s.Spirit);
            return new Vector3(1 + 3 * wisdom, 1 + 3 * fortitude, 1 + 3 * curiosity);
        }

        public static bool CanDisenchant(MMOItemDefinition item) =>
            IsImprint(item) || item && item.IsEquipment && !item.VendorPurchase && Weights(item) != Vector3.one;

        public static string Imprint(Vector3 weights, float roll)
        {
            float pick = roll * (weights.x + weights.y + weights.z);
            return pick < weights.x ? "imprint_wisdom" :
                pick < weights.x + weights.y ? "imprint_fortitude" : "imprint_curiosity";
        }

        // Nonnegative positions are bag indices. Negative ones encode worn slots by complement.
        public static MMOItemDefinition At(MMOInventoryContainer bags, int index) => index >= 0
            ? bags.GetSlot(index)?.Item
            : bags.GetComponent<MMOCharacterEquipment>()?.GetEquippedItem((MMOEquipmentSlotType)~index);

        public static bool Check(MMOInventoryContainer bags, MMORecipe recipe, int index, string expected,
            bool confirmed, out string reason)
        {
            var item = At(bags, index);
            if (!item || item.ItemId != expected || index >= 0 && bags.GetSlot(index).IsEmpty)
                reason = "The target changed. Select it again.";
            else if (recipe.Disenchant && (index < 0 || !CanDisenchant(item)))
                reason = "Choose a bagged imprint or gear with bonus stats from loot or rewards.";
            else if (!recipe.Disenchant && (!Fits(recipe, item) || index >= 0 && bags.GetSlot(index).Quantity != 1))
                reason = "That equipment does not match.";
            else if ((recipe.Disenchant || item.Enchantment != null) && !confirmed)
                reason = "Confirm this permanent change.";
            else if (recipe.Available(bags) < 1)
                reason = "Missing reagents.";
            else
            {
                reason = null;
                return true;
            }
            return false;
        }

        public static bool Finish(MMOInventoryContainer bags, MMORecipe recipe, int index,
            string expected, bool confirmed, out string result, out bool skillRoll)
        {
            skillRoll = false;
            if (!Check(bags, recipe, index, expected, confirmed, out result)) return false;
            var item = At(bags, index);
            if (recipe.Disenchant)
            {
                skillRoll = !IsImprint(item);
                return BreakDown(bags, index, item, out result);
            }

            var enchanted = item.WithEnchant(recipe);
            // Revalidate immediately before committing on the realm's main thread.
            // No inventory notifications run until the target and its costs have changed together.
            using (bags.BeginUpdate())
            {
                if (index < 0)
                {
                    if (!bags.GetComponent<MMOCharacterEquipment>().TryEquip(enchanted))
                    {
                        result = "Cannot equip that item.";
                        return false;
                    }
                }
                else bags.SetSlot(index, enchanted, 1);
                foreach (var part in recipe.ingredients) bags.TryRemoveItem(part.item, part.quantity);
            }
            skillRoll = true;
            result = $"{item.DisplayName} gained {recipe.effectText}.";
            return true;
        }

        private static bool BreakDown(MMOInventoryContainer bags, int index, MMOItemDefinition item, out string result)
        {
            var slots = new List<MMOItemStack>();
            foreach (var slot in bags.Slots) slots.Add(slot.Clone());
            var source = slots[index];
            if (source.Quantity == 1) source.Clear();
            else source.Configure(item, source.Quantity - 1);
            var rewards = new List<string>();
            bool Add(string id, int count)
            {
                var material = MMOItemCatalog.FindLoadedById(id);
                if (!material) return false;
                rewards.Add($"{count} {material.DisplayName}");
                while (count-- > 0)
                {
                    var dest = slots.Find(s => s.Item == material && s.RemainingStackSpace > 0)
                        ?? slots.Find(s => s.IsEmpty);
                    if (dest == null) return false;
                    dest.Configure(material, dest.Quantity + 1);
                }
                return true;
            }

            result = "Make room in your bags for the materials.";
            if (IsImprint(item))
            {
                if (!Add("imprint_residue", Random.Range(1, 3))) return false;
            }
            else
            {
                var weights = Weights(item);
                float strength = (weights.x + weights.y + weights.z - 3) / 3;
                if (!Add("glimmer_dust", Random.Range(1, 3) + (strength >= 3 ? 1 : 0))) return false;
                if (Random.value < .35f && !Add(Imprint(weights, Random.value), 1)) return false;
                if (Random.value < .09f && !Add(Random.value < (strength >= 3 ? .45f : .2f)
                    ? "large_prism_shard" : "small_prism_shard", 1)) return false;
            }

            using (bags.BeginUpdate())
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].Item != bags.Slots[i].Item || slots[i].Quantity != bags.Slots[i].Quantity)
                        bags.SetSlot(i, slots[i].Item, slots[i].Quantity);
            result = "Received " + string.Join(", ", rewards) + ".";
            return true;
        }
    }
}
