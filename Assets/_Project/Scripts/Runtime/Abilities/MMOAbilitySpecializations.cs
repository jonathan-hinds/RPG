using System;
using System.Collections.Generic;
using RPGClone.Characters;

namespace RPGClone.Abilities
{
    public enum MMOSpecialization
    {
        General,
        EarthsHealing, EarthsShattering, EarthsManifestation,
        Arcanic, Frozen, Molten,
        Guardian, Berzerking, Strategist
    }

    // Group known abilities without changing which abilities a character can learn or use.
    public static class MMOAbilitySpecializations
    {
        private static readonly MMOSpecialization[] Shaman =
        {
            MMOSpecialization.General, MMOSpecialization.EarthsHealing,
            MMOSpecialization.EarthsShattering, MMOSpecialization.EarthsManifestation
        };
        private static readonly MMOSpecialization[] Mage =
        {
            MMOSpecialization.General, MMOSpecialization.Arcanic, MMOSpecialization.Frozen, MMOSpecialization.Molten
        };
        private static readonly MMOSpecialization[] Warrior =
        {
            MMOSpecialization.General, MMOSpecialization.Guardian, MMOSpecialization.Berzerking, MMOSpecialization.Strategist
        };
        private static readonly MMOSpecialization[] General = { MMOSpecialization.General };

        public static IReadOnlyList<MMOSpecialization> ForClass(MMOPlayableClass? characterClass) => characterClass switch
        {
            MMOPlayableClass.Shaman => Shaman,
            MMOPlayableClass.Mage => Mage,
            MMOPlayableClass.Warrior => Warrior,
            _ => General
        };

        public static string DisplayName(MMOSpecialization category) => category switch
        {
            MMOSpecialization.EarthsHealing => "Earth's Healing",
            MMOSpecialization.EarthsShattering => "Earth's Shattering",
            MMOSpecialization.EarthsManifestation => "Earth's Manifestation",
            _ => category.ToString()
        };

        public static MMOSpecialization ForAbility(MMOPlayableClass? characterClass, MMOAbilityDefinition ability)
        {
            if (!ability || ability.IsAutoAttack) return MMOSpecialization.General;
            string id = ability.AbilityId;
            switch (characterClass)
            {
                case MMOPlayableClass.Warrior:
                    return id switch
                    {
                        MMOAbilityDefinition.ProtectiveStanceId or "warrior_bash" or "warrior_bash_rank2"
                            or "warrior_thunderclap" or MMOAbilityDefinition.ChallengeId
                            or MMOAbilityDefinition.BraceId or MMOAbilityDefinition.ReprisalId => MMOSpecialization.Guardian,
                        "warrior_berzerkitis" or "warrior_gouge" => MMOSpecialization.Berzerking,
                        "warrior_charge" or "warrior_press_the_attack" => MMOSpecialization.Strategist,
                        _ => MMOSpecialization.General
                    };
                case MMOPlayableClass.Mage when id.StartsWith("mage_", StringComparison.Ordinal):
                    if (id == MMOAbilityDefinition.MageArmorId) return MMOSpecialization.Arcanic;
                    foreach (var effect in ability.Effects)
                    {
                        if (effect == null) continue;
                        switch (effect.DamageSchool)
                        {
                            case MMODamageSchool.Arcane: return MMOSpecialization.Arcanic;
                            case MMODamageSchool.Frost: return MMOSpecialization.Frozen;
                            case MMODamageSchool.Fire: return MMOSpecialization.Molten;
                        }
                    }
                    break;
                case MMOPlayableClass.Shaman when id.StartsWith("shaman_", StringComparison.Ordinal):
                    if (Totem.Index(id) >= 0) return MMOSpecialization.EarthsManifestation;
                    if (id == "shaman_water_shield") return MMOSpecialization.EarthsHealing;
                    if (id == "shaman_empower_weapon") return MMOSpecialization.EarthsShattering;
                    foreach (var effect in ability.Effects)
                        if (effect?.EffectType == MMOAbilityEffectType.Heal) return MMOSpecialization.EarthsHealing;
                    foreach (var effect in ability.Effects)
                        if (effect?.EffectType is MMOAbilityEffectType.Damage or MMOAbilityEffectType.PeriodicDamage)
                            return effect.AmountSource is MMOAbilityAmountSource.WeaponDamage or MMOAbilityAmountSource.AttackPower
                                ? MMOSpecialization.EarthsShattering : MMOSpecialization.EarthsManifestation;
                    break;
            }

            // Racials, profession skills and unclassified abilities must stay accessible.
            return MMOSpecialization.General;
        }
    }
}
