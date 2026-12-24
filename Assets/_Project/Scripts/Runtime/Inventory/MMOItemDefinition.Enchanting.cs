using System.Collections.Generic;
using RPGClone.Crafting;
using UnityEngine;

namespace RPGClone.Inventory
{
    public sealed partial class MMOItemDefinition
    {
        // The complete immutable variant ID travels through the existing inventory, trade,
        // action bar and equipment records. Never change the shared catalog definition.
        private MMOItemDefinition intrinsic;
        private Dictionary<string, MMOItemDefinition> variants;
        public MMOItemDefinition Intrinsic => intrinsic ? intrinsic : this;
        // Unity hot reload otherwise reconstructs a null inline recipe as an empty one.
        [field: System.NonSerialized] public MMORecipe Enchantment { get; private set; }
        public bool VendorPurchase { get; private set; }

        public static MMOItemDefinition ResolveVariant(List<MMOItemDefinition> items, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            int marker = id.IndexOf('~');
            string key = marker < 0 ? id : id.Substring(0, marker);
            var original = items.Find(i => i && i.ItemId == key);
            if (!original || marker < 0) return original;
            if (!original.IsEquipment) return null;
            var parts = id.Split('~');
            if (parts.Length != 3 || (parts[1] != "v" && parts[1] != "d")) return null;
            if (parts[2] == "") return parts[1] == "v" ? original.AsVendorPurchase() : null;
            var recipe = MMOProfession.Enchanting?.Find(parts[2]);
            return MMOEnchanting.Fits(recipe, original) ? original.Variant(parts[1] == "v", recipe) : null;
        }

        public MMOItemDefinition AsVendorPurchase() => IsEquipment ? Intrinsic.Variant(true, Enchantment) : this;

        public MMOItemDefinition WithEnchant(MMORecipe recipe) =>
            MMOEnchanting.Fits(recipe, this) ? Intrinsic.Variant(VendorPurchase, recipe) : null;

        private MMOItemDefinition Variant(bool vendor, MMORecipe recipe)
        {
            string id = ItemId + (vendor ? "~v~" : "~d~") + recipe?.Id;
            variants ??= new();
            if (variants.TryGetValue(id, out var existing) && existing) return existing;
            var copy = Instantiate(this);
            copy.hideFlags = HideFlags.DontSave;
            copy.intrinsic = this;
            copy.itemId = id;
            copy.VendorPurchase = vendor;
            copy.Enchantment = recipe;
            if (recipe != null)
            {
                int n = recipe.magnitude;
                var effect = recipe.effect;
                int Bonus(MMOEnchantEffect type) => effect == type ? n : 0;
                copy.statBonuses.AddValues(Bonus(MMOEnchantEffect.Stamina), Bonus(MMOEnchantEffect.Strength),
                    Bonus(MMOEnchantEffect.Agility), Bonus(MMOEnchantEffect.Intellect), Bonus(MMOEnchantEffect.Spirit),
                    Bonus(MMOEnchantEffect.Armor), Bonus(MMOEnchantEffect.AttackPower),
                    Bonus(MMOEnchantEffect.SpellPower), 0, 0, healingPowerBonus: Bonus(MMOEnchantEffect.HealingPower));
                copy.statBonuses.enchantBlock = Bonus(MMOEnchantEffect.BlockChance);
                copy.statBonuses.enchantMeleeCrit = Bonus(MMOEnchantEffect.MeleeCrit);
                copy.statBonuses.enchantMovement = Bonus(MMOEnchantEffect.Movement);
                copy.statBonuses.enchantHaste = Bonus(MMOEnchantEffect.Haste);
                copy.statBonuses.manaPerFive = Bonus(MMOEnchantEffect.Mana);
                copy.weaponMinDamage += Bonus(MMOEnchantEffect.Damage);
                copy.weaponMaxDamage += Bonus(MMOEnchantEffect.Damage);
            }
            return variants[id] = copy;
        }
    }
}
