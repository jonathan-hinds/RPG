using System;
using RPGClone.Abilities;
using RPGClone.Inventory;
using UnityEngine.InputSystem;

namespace RPGClone.UI
{
    public enum MMOActionBarSlotBindingType
    {
        Empty,
        Ability,
        Item,
        Profession,
        Disenchant
    }

    [Serializable]
    public sealed class MMOActionBarSlot
    {
        public MMOActionBarSlotBindingType bindingType = MMOActionBarSlotBindingType.Empty;
        public MMOAbilityDefinition ability;
        public MMOItemDefinition item;
        public Crafting.MMOProfession profession;
        public bool Disenchant => bindingType == MMOActionBarSlotBindingType.Disenchant;
        public void SetProfession(Crafting.MMOProfession job, bool disenchant)
        {
            ClearBinding();
            if (!job) return;
            profession = job;
            bindingType = disenchant ? MMOActionBarSlotBindingType.Disenchant : MMOActionBarSlotBindingType.Profession;
        }

        public Key key = Key.None;

        public bool IsEmpty => bindingType == MMOActionBarSlotBindingType.Empty || (ability == null && item == null && !profession);

        public void SetAbility(MMOAbilityDefinition newAbility)
        {
            profession = null;
            ability = newAbility;
            item = null;
            bindingType = ability != null ? MMOActionBarSlotBindingType.Ability : MMOActionBarSlotBindingType.Empty;
        }

        public void SetItem(MMOItemDefinition newItem)
        {
            profession = null;
            item = newItem;
            ability = null;
            bindingType = item != null ? MMOActionBarSlotBindingType.Item : MMOActionBarSlotBindingType.Empty;
        }

        public void CopyBindingFrom(MMOActionBarSlot source)
        {
            if (source == null)
            {
                ClearBinding();
                return;
            }

            bindingType = source.bindingType;
            ability = source.ability;
            item = source.item;
            profession = source.profession;
        }

        public void ClearBinding()
        {
            profession = null;
            bindingType = MMOActionBarSlotBindingType.Empty;
            ability = null;
            item = null;
        }
    }
}
