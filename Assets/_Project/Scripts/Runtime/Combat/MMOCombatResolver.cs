using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Inventory;
using UnityEngine;

namespace RPGClone.Combat
{
    public static class MMOCombatResolver
    {
        private const float AttackPowerDamageDivisor = 14f;
        private const float BaseMissChance = 5f;
        private const float BaseBlockChance = 5f;
        private const float UnarmedMinDamage = 1f;
        private const float UnarmedMaxDamage = 2f;
        private const float UnarmedSpeedSeconds = 2f;

        // Use the item that actually fired. Equipment can change during flight.
        internal static void ApplyWandDamage(MMOCombatant source, MMOCombatant target,
            MMOAbilityDefinition ability, MMOItemDefinition wand)
        {
            if (!source || !target || !target.IsAlive || !wand || !wand.IsWand) return;
            int skill = GetWeaponSkill(source.Identity, MMOWeaponType.Wand);
            if (RollMiss(skill, GetDefenseSkill(target.Identity)))
            {
                target.NotifyMiss(source, ability);
                return;
            }

            int amount = Random.Range(Mathf.RoundToInt(wand.WeaponMinDamage), Mathf.RoundToInt(wand.WeaponMaxDamage) + 1);
            target.ApplyDamage(source, ability, amount, RollSpellCritical(source.Identity), damageSchool: wand.WandSchool);
            GetOrAddWeaponSkills(source.Identity)?.TryAwardSkillUp(MMOWeaponType.Wand);
        }

        public static int ApplyWeaponDamage(
            MMOCombatant source,
            MMOCombatant target,
            MMOAbilityDefinition ability,
            MMOAbilityEffectDefinition effect)
        {
            if (source == null || target == null || source.Identity == null || target.Identity == null || effect == null)
            {
                return 0;
            }

            MMOWeaponSnapshot weapon = GetWeaponSnapshot(source.Identity);
            int weaponSkill = GetWeaponSkill(source.Identity, weapon.WeaponType);
            float scale = 1f;
            bool critical;
            if (PlayerAgainstCreature(source, target))
            {
                if (!RollMeleeContact(source, target, ability, weaponSkill, ability && ability.IsAutoAttack,
                        out scale, out critical)) return 0;
            }
            else
            {
                int defense = GetDefenseSkill(target.Identity);
                if (RollMiss(weaponSkill, defense) || RollDodge(target.Identity))
                {
                    target.NotifyMiss(source, ability);
                    return 0;
                }

                critical = RollCritical(source.Identity);
                if (!critical && source.Identity.Faction == MMOEntityFaction.Hostile &&
                    target.Identity.Faction == MMOEntityFaction.Player && ability && ability.IsAutoAttack &&
                    Random.value < CrushingChance(weaponSkill - defense))
                    scale = 1.5f;
            }

            var range = SwingRange(source.Identity, weapon, weaponSkill, effect.Coefficient);
            float amount = effect.FlatAmount + Random.Range(range.MinDamage, range.MaxDamage);
            MMOCharacterBuffController sourceBuffs = source.GetComponent<MMOCharacterBuffController>();
            int elementalBonus = sourceBuffs != null ? sourceBuffs.CalculateMeleeAttackBonusDamage() : 0;
            int damage = target.ApplyHit(source, ability, amount * scale, critical,
                publishToCombatEventStream: true, applyArmor: true, weaponSkill: weaponSkill, elementalBonus: elementalBonus);

            if (source.Identity.Faction == MMOEntityFaction.Player)
                GetOrAddWeaponSkills(source.Identity)?.TryAwardSkillUp(weapon.WeaponType);
            return damage;
        }

        public static int ApplyAbilityDamage(
            MMOCombatant source,
            MMOCombatant target,
            MMOAbilityDefinition ability,
            MMOAbilityEffectDefinition effect,
            int amount)
        {
            if (target == null || amount <= 0)
            {
                return 0;
            }

            bool physical = effect == null || effect.DamageSchool == MMODamageSchool.Physical;
            bool critical = false;
            if (physical && PlayerAgainstCreature(source, target))
            {
                int skill = GetWeaponSkill(source.Identity, GetWeaponSnapshot(source.Identity).WeaponType);
                if (!RollMeleeContact(source, target, ability, skill, false, out _, out critical)) return 0;
            }
            if (!physical && effect.EffectType == MMOAbilityEffectType.Damage)
            {
                if (!TrySpellContact(source, target, ability)) return 0;
                critical = RollSpellCritical(source ? source.Identity : null);
            }
            return target.ApplyHit(source, ability, amount, critical, true, physical);
        }

        private static bool PlayerAgainstCreature(MMOCombatant source, MMOCombatant target) =>
            source && source.Identity && source.Identity.Faction == MMOEntityFaction.Player &&
            target && target.Identity && target.Identity.Faction == MMOEntityFaction.Hostile;

        // Percentages occupy adjacent segments. A glancing blow cannot also crit.
        private static bool RollMeleeContact(MMOCombatant source, MMOCombatant target,
            MMOAbilityDefinition ability, int skill, bool white, out float scale, out bool critical)
        {
            scale = 1f;
            critical = false;
            int defense = GetDefenseSkill(target.Identity);
            int deficit = defense - skill;
            int gap = target.Identity.Level - source.Identity.Level;
            float roll = Random.value * 100f - CalculateMissChance(skill, defense);
            // Even a fresh weapon must occasionally connect to earn skill at high levels.
            float dodge = Mathf.Clamp(5f + .1f * deficit, 0f, 14f);
            bool front = Vector3.Dot(target.transform.forward, source.transform.position - target.transform.position) >= 0;
            roll -= dodge;
            if (front) roll -= gap >= 3 ? 14f : dodge;
            if (roll < 0)
            {
                target.NotifyMiss(source, ability);
                return false;
            }

            if (white && gap >= 0)
            {
                roll -= Mathf.Min(60f, 10f + 2f * deficit);
                if (roll < 0)
                {
                    scale = Random.Range(Mathf.Clamp(1.3f - .05f * deficit, .01f, .91f),
                        Mathf.Clamp(1.2f - .03f * deficit, .2f, .99f));
                    return true;
                }
            }
            critical = roll < Mathf.Max(0, source.Identity.Stats.CriticalStrikeChance - Mathf.Max(0, gap));
            return true;
        }

        // Incoming white hits only. Conditional on passing avoidance and not critting.
        private static float CrushingChance(int advantage) =>
            advantage < 15 ? 0f : Mathf.Min(.85f, .02f * advantage - .15f);

        public static float SpellMissPercent(int levelGap) =>
            levelGap <= 2 ? Mathf.Max(1, 4 + levelGap) : Mathf.Min(99, 6 + 11 * (levelGap - 2));

        internal static bool TrySpellContact(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability)
        {
            if (!PlayerAgainstCreature(source, target) ||
                Random.value * 100f >= SpellMissPercent(target.Identity.Level - source.Identity.Level)) return true;
            target.NotifyMiss(source, ability);
            return false;
        }

        public static MMOWeaponSnapshot GetWeaponSnapshot(MMOCharacterIdentity identity)
        {
            MMOCharacterEquipment equipment = identity != null ? identity.GetComponent<MMOCharacterEquipment>() : null;
            MMOItemDefinition mainHand = equipment != null ? equipment.GetEquippedItem(MMOEquipmentSlotType.MainHand) : null;
            if (mainHand != null && mainHand.IsWeapon)
            {
                return new MMOWeaponSnapshot(mainHand.WeaponType, mainHand.WeaponMinDamage, mainHand.WeaponMaxDamage, mainHand.WeaponSpeedSeconds);
            }

            // Natural attacks are authored as final, unmitigated hit ranges. Haste affects cadence only.
            if (identity && identity.Faction == MMOEntityFaction.Hostile && identity.Stats is { } natural)
                return new MMOWeaponSnapshot(MMOWeaponType.Unarmed, natural.MeleeMinDamage,
                    natural.MeleeMaxDamage, natural.BaseMeleeAttackSpeed);

            return new MMOWeaponSnapshot(MMOWeaponType.Unarmed, UnarmedMinDamage, UnarmedMaxDamage, UnarmedSpeedSeconds);
        }

        public static float GetAttackSpeed(MMOCharacterIdentity identity)
        {
            MMOWeaponSnapshot weapon = GetWeaponSnapshot(identity);
            float multiplier = identity != null && identity.Stats != null
                ? identity.Stats.AttackSpeedMultiplier
                : 1f;
            return weapon.SpeedSeconds / Mathf.Max(0.1f, multiplier);
        }

        public static MMOAbilityAmountRange CalculateWeaponDamageRange(
            MMOCharacterIdentity source,
            MMOAbilityEffectDefinition effect)
        {
            if (source == null || effect == null)
            {
                return effect != null
                    ? effect.CalculateAmountRange(source)
                    : new MMOAbilityAmountRange(0, 0);
            }

            return PreviewSwing(source, effect.FlatAmount, effect.Coefficient);
        }

        internal static float RollSwing(MMOCharacterIdentity source, float coefficient)
        {
            var weapon = GetWeaponSnapshot(source);
            var range = SwingRange(source, weapon, GetWeaponSkillForPreview(source, weapon.WeaponType), coefficient);
            return Random.Range(range.MinDamage, range.MaxDamage);
        }

        public static MMOAbilityAmountRange PreviewSwing(MMOCharacterIdentity source, float flat = 0f, float coefficient = 1f)
        {
            var weapon = GetWeaponSnapshot(source);
            var range = SwingRange(source, weapon, GetWeaponSkillForPreview(source, weapon.WeaponType), coefficient);
            return new MMOAbilityAmountRange(Mathf.Max(0, Mathf.RoundToInt(flat + range.MinDamage)),
                Mathf.Max(0, Mathf.RoundToInt(flat + range.MaxDamage)));
        }

        // The sheet, tooltips and the realm all use the same pre-crit, pre-mitigation endpoints.
        private static MMOWeaponSnapshot SwingRange(MMOCharacterIdentity source, MMOWeaponSnapshot weapon,
            int weaponSkill, float coefficient)
        {
            bool natural = source.Faction == MMOEntityFaction.Hostile && weapon.WeaponType == MMOWeaponType.Unarmed;
            float bonus = natural || source.Stats == null ? 0f
                : source.Stats.AttackPower / AttackPowerDamageDivisor * weapon.SpeedSeconds;
            float skill = Mathf.Clamp(weaponSkill / (float)GetDefenseSkill(source), .5f, 1f);
            float scale = Mathf.Max(0, coefficient) * skill;
            return new MMOWeaponSnapshot(weapon.WeaponType, (weapon.MinDamage + bonus) * scale,
                (weapon.MaxDamage + bonus) * scale, weapon.SpeedSeconds);
        }

        public static float OutgoingDamageMultiplier(MMOCharacterIdentity source, MMOCharacterIdentity target = null)
        {
            if (!source) return 1f;
            // Resolve per victim, including mixed Thunderclap hits, bleeds and retaliation.
            if (target && target.Faction == MMOEntityFaction.Player &&
                (source.Stats.protectiveStance || source.TryGetComponent(out MMOCharacterBuffController guard) && guard.EarlyShieldExit))
                return .5f;
            return source.Stats.protectiveStance ? .75f : 1f;
        }

        public static float ArmorReduction(int armor, int attackerLevel)
        {
            float rating = Mathf.Max(0, armor);
            return Mathf.Min(0.75f, rating / (rating + 400f + 85f * Mathf.Max(1, attackerLevel)));
        }

        public static bool CanBlock(MMOCharacterIdentity identity)
        {
            if (identity == null)
            {
                return false;
            }

            MMOCharacterCustomization customization = identity.GetComponent<MMOCharacterCustomization>();
            MMOPlayableClass characterClass = customization != null ? customization.CharacterClass : MMOPlayableClass.Warrior;
            if (characterClass != MMOPlayableClass.Warrior && characterClass != MMOPlayableClass.Shaman)
            {
                return false;
            }

            MMOCharacterEquipment equipment = identity.GetComponent<MMOCharacterEquipment>();
            MMOItemDefinition shield = equipment != null ? equipment.GetEquippedItem(MMOEquipmentSlotType.OffHand) : null;
            return shield != null && shield.IsShield;
        }

        public static int GetBlockValue(MMOCharacterIdentity identity) => GetBlockValue(identity, out _);

        internal static int GetBlockValue(MMOCharacterIdentity identity, out int totemBonus)
        {
            totemBonus = 0;
            if (!CanBlock(identity))
            {
                return 0;
            }

            MMOCharacterEquipment equipment = identity.GetComponent<MMOCharacterEquipment>();
            MMOItemDefinition shield = equipment != null ? equipment.GetEquippedItem(MMOEquipmentSlotType.OffHand) : null;
            int shieldValue = shield != null ? shield.ShieldBlockValue : 0;
            var stats = identity.Stats;
            if (stats == null) return Mathf.Max(0, shieldValue);
            int multiplier = stats.protectiveStance ? (stats.braced ? 3 : 2) : 1;
            int Block(int strength, int bonus) =>
                Mathf.Max(0, shieldValue + Mathf.FloorToInt(strength / 20f) + bonus) * multiplier;
            int total = Block(stats.Strength, stats.totemBlock);
            totemBonus = total - Block(stats.Strength - stats.totemStrength, 0);
            return total;
        }

        private static bool RollMiss(int weaponSkill, int defenseSkill)
        {
            float missChance = CalculateMissChance(weaponSkill, defenseSkill);
            return Random.value < missChance / 100f;
        }

        private static bool RollCritical(MMOCharacterIdentity source)
        {
            float criticalChance = source != null && source.Stats != null ? source.Stats.CriticalStrikeChance : 0f;
            return Random.value < Mathf.Clamp(criticalChance, 0f, 100f) / 100f;
        }

        private static bool RollSpellCritical(MMOCharacterIdentity source)
        {
            float criticalChance = source != null && source.Stats != null
                ? source.Stats.SpellCriticalStrikeChance
                : 0f;
            return Random.value < Mathf.Clamp(criticalChance, 0f, 100f) / 100f;
        }

        private static bool RollDodge(MMOCharacterIdentity target)
        {
            float dodgeChance = target != null && target.Stats != null ? target.Stats.DodgeChance : 0f;
            return Random.value < Mathf.Clamp(dodgeChance, 0f, 100f) / 100f;
        }

        private static float CalculateMissChance(int weaponSkill, int defenseSkill)
        {
            int difference = Mathf.Max(0, defenseSkill - weaponSkill);
            float chance = difference <= 10
                ? BaseMissChance + difference * 0.1f
                : BaseMissChance + 1f + (difference - 10) * 0.4f;
            return Mathf.Clamp(chance, 0f, 60f);
        }

        internal static int TryApplyBlock(MMOCharacterIdentity target, int attackerWeaponSkill, ref int amount)
        {
            if (amount <= 0 || !CanBlock(target))
            {
                return 0;
            }

            int shieldSkill = GetWeaponSkill(target, MMOWeaponType.Shield);
            float blockChance = BaseBlockChance + (target.Stats?.BlockChanceBonus ?? 0) + (shieldSkill - attackerWeaponSkill) * 0.1f;
            blockChance = Mathf.Clamp(blockChance, 0f, 75f);
            if (Random.value >= blockChance / 100f)
            {
                return 0;
            }

            int blockedAmount = Mathf.Min(amount, GetBlockValue(target));
            amount = Mathf.Max(0, amount - blockedAmount);
            MMOWeaponSkillController targetSkillController = GetOrAddWeaponSkills(target);
            targetSkillController?.TryAwardSkillUp(MMOWeaponType.Shield);
            return blockedAmount;
        }

        private static int GetWeaponSkill(MMOCharacterIdentity identity, MMOWeaponType weaponType)
        {
            if (identity && identity.Faction == MMOEntityFaction.Hostile) return GetDefenseSkill(identity);
            MMOWeaponSkillController skills = GetOrAddWeaponSkills(identity);
            if (skills == null)
            {
                return GetDefenseSkill(identity);
            }

            return skills.GetSkill(weaponType);
        }

        private static int GetWeaponSkillForPreview(MMOCharacterIdentity identity, MMOWeaponType weaponType)
        {
            if (identity.Faction == MMOEntityFaction.Hostile) return GetDefenseSkill(identity);
            var skills = identity.GetComponent<MMOWeaponSkillController>();
            return skills ? skills.PreviewSkill(weaponType)
                : weaponType == MMOWeaponType.Unarmed ? GetDefenseSkill(identity) : 1;
        }

        private static MMOWeaponSkillController GetOrAddWeaponSkills(MMOCharacterIdentity identity)
        {
            if (identity == null)
            {
                return null;
            }

            MMOWeaponSkillController skills = identity.GetComponent<MMOWeaponSkillController>();
            return skills != null ? skills : identity.gameObject.AddComponent<MMOWeaponSkillController>();
        }

        private static int GetDefenseSkill(MMOCharacterIdentity identity)
        {
            return Mathf.Max(5, (identity != null ? identity.Level : 1) * 5);
        }
    }

    public readonly struct MMOWeaponSnapshot
    {
        public readonly MMOWeaponType WeaponType;
        public readonly float MinDamage;
        public readonly float MaxDamage;
        public readonly float SpeedSeconds;

        public MMOWeaponSnapshot(MMOWeaponType weaponType, float minDamage, float maxDamage, float speedSeconds)
        {
            WeaponType = weaponType;
            MinDamage = Mathf.Max(0f, minDamage);
            MaxDamage = Mathf.Max(MinDamage, maxDamage);
            SpeedSeconds = Mathf.Max(0.1f, speedSeconds);
        }
    }
}
