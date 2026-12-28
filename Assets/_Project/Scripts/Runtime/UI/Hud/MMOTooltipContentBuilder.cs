using System.Collections.Generic;
using System.Text;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Quests;
using RPGClone.Services;
using UnityEngine;

namespace RPGClone.UI
{
    public static class MMOTooltipContentBuilder
    {
        public static MMOTooltipContent BuildItem(
            MMOItemDefinition item,
            MMOQuestLog questLog = null,
            MMOTooltipTheme theme = null,
            int? viewerLevel = null)
        {
            if (item == null)
            {
                return null;
            }

            theme ??= MMOTooltipTheme.LoadDefault();
            MMOTooltipContent content = new(item.DisplayName, GetQualityColor(item.Quality));

            if (item.IsEquipment)
            {
                AddEquipmentDetails(content, item, theme, viewerLevel);
            }
            else
            {
                content.Add(GetItemCategoryLabel(item), theme.BodyFontSize, FontStyle.Normal, theme.PrimaryText);
            }

            if (item.IsConsumable)
            {
                string effect = BuildConsumableEffectText(item);
                content.Add(effect, theme.BodyFontSize, FontStyle.Normal, theme.PositiveText, theme.SectionSpacing);
            }

            foreach (string questLine in BuildQuestLines(item, questLog))
            {
                content.Add(questLine, theme.BodyFontSize, FontStyle.Normal, theme.DescriptionText, theme.SectionSpacing);
            }

            if (!string.IsNullOrWhiteSpace(item.Description))
            {
                content.Add(item.Description, theme.BodyFontSize, FontStyle.Normal, theme.DescriptionText, theme.SectionSpacing);
            }

            if (item.VendorValueCopper > 0)
            {
                content.Add(
                    $"Sell Price: {MMOCurrencyWallet.FormatCopper(item.VendorValueCopper)}",
                    theme.BodyFontSize,
                    FontStyle.Normal,
                    theme.PriceText,
                    theme.SectionSpacing);
            }

            return content;
        }

        public static MMOTooltipContent BuildComparison(MMOItemDefinition item, MMOCharacterEquipment gear,
            int? viewerLevel = null)
        {
            if (!gear || !item || !item.IsEquipment) return null;
            var worn = gear.ItemsReplacedBy(item);
            if (worn.Count == 0) return null;
            var theme = MMOTooltipTheme.LoadDefault();
            var panel = new MMOTooltipContent("Currently Equipped", theme.DescriptionText);
            foreach (var old in worn)
            {
                var details = BuildItem(old, theme: theme, viewerLevel: viewerLevel);
                panel.Add(details.Title, theme.TitleFontSize, FontStyle.Bold, details.TitleColor, theme.SectionSpacing);
                foreach (var line in details.Lines)
                    panel.AddDouble(line.Text, line.RightText, line.FontSize, line.Style, line.Color, line.SpacingBefore);
            }
            panel.Add("Stat Changes if Equipped", theme.BodyFontSize, FontStyle.Bold, theme.DescriptionText, theme.SectionSpacing);
            bool any = false;
            void Delta(string name, System.Func<MMOItemDefinition, float> value, string unit = "")
            {
                float change = value(item);
                foreach (var old in worn) change -= value(old);
                if (Mathf.Abs(change) < .005f) return;
                any = true;
                panel.Add($"{change:+0.##;-0.##}{unit} {name}", theme.BodyFontSize, FontStyle.Normal,
                    change > 0 ? theme.PositiveText : theme.NegativeText);
            }
            // Use the actual variants, including permanent enchants and both hands.
            Delta("Damage per second", i => i.WeaponDps);
            Delta("Armor", i => i.StatBonuses.BaseArmor);
            Delta("Block", i => i.ShieldBlockValue);
            Delta("Block Chance", i => i.StatBonuses.BlockChanceBonus, "%");
            Delta("Melee Crit", i => i.StatBonuses.enchantMeleeCrit, "%");
            Delta("Stamina", i => i.StatBonuses.Stamina);
            Delta("Strength", i => i.StatBonuses.Strength);
            Delta("Agility", i => i.StatBonuses.Agility);
            Delta("Intellect", i => i.StatBonuses.Intellect);
            Delta("Spirit", i => i.StatBonuses.Spirit);
            Delta("Attack Power", i => i.StatBonuses.BaseAttackPower);
            Delta("Spell Damage", i => i.StatBonuses.SpellDamage);
            Delta("Healing Power", i => i.StatBonuses.HealingPower);
            Delta("Mana per 5 sec", i => i.StatBonuses.ManaPerFive);
            Delta("Attack Speed", i => i.StatBonuses.enchantHaste, "%");
            Delta("Movement Speed", i => i.StatBonuses.enchantMovement, "%");
            if (!any) panel.Add("No stat changes", theme.BodyFontSize, FontStyle.Normal, theme.SecondaryText);
            return panel;
        }

        public static MMOTooltipContent BuildAbility(
            MMOAbilityDefinition ability,
            MMOCharacterIdentity caster,
            MMOTooltipTheme theme = null)
        {
            if (ability == null)
            {
                return null;
            }

            theme ??= MMOTooltipTheme.LoadDefault();
            MMOTooltipContent content = new(ability.DisplayName, theme.PrimaryText);
            int manaCost = ability.CalculateManaCost(caster);
            content.AddDouble(
                manaCost > 0 ? $"{manaCost} Mana" : ability.RageHint,
                ability.Range > 0f ? $"{ability.Range:0.#} yd range" : string.Empty,
                theme.BodyFontSize,
                FontStyle.Normal,
                theme.PrimaryText);
            content.AddDouble(
                FormatCastTime(ability, caster),
                ability.CooldownSeconds > 0f ? $"{FormatDuration(ability.CooldownSeconds)} cooldown" : string.Empty,
                theme.BodyFontSize,
                FontStyle.Normal,
                theme.PrimaryText);

            if (!string.IsNullOrWhiteSpace(ability.Description))
            {
                content.Add(
                    ability.Description,
                    theme.BodyFontSize,
                    FontStyle.Normal,
                    theme.DescriptionText,
                    theme.SectionSpacing);
            }

            bool firstEffect = string.IsNullOrWhiteSpace(ability.Description);
            foreach (MMOAbilityEffectDefinition effect in ability.Effects)
            {
                string summary = BuildAbilityEffectSummary(ability, effect, caster);
                if (string.IsNullOrWhiteSpace(summary))
                {
                    continue;
                }

                content.Add(
                    summary,
                    theme.BodyFontSize,
                    FontStyle.Normal,
                    theme.DescriptionText,
                    firstEffect ? theme.SectionSpacing : theme.LineSpacing);
                firstEffect = false;
            }

            return content;
        }

        public static MMOTooltipContent BuildBuff(MMOActiveBuff buff, MMOTooltipTheme theme = null)
        {
            if (buff == null)
            {
                return null;
            }

            theme ??= MMOTooltipTheme.LoadDefault();
            Color titleColor = buff.IsHarmful ? theme.NegativeText : theme.PrimaryText;
            MMOTooltipContent content = new(buff.DisplayName, titleColor);
            content.Add(buff.Description, theme.BodyFontSize, FontStyle.Normal, theme.PrimaryText);
            if (buff.DurationSeconds <= 0) return content;
            content.Add(
                $"Remaining: {FormatDuration(buff.RemainingSeconds)}",
                theme.BodyFontSize,
                FontStyle.Normal,
                buff.IsNearExpiry ? theme.NegativeText : theme.SecondaryText,
                theme.SectionSpacing);
            return content;
        }

        public static string BuildAbilityEffectSummary(
            MMOAbilityDefinition ability,
            MMOAbilityEffectDefinition effect,
            MMOCharacterIdentity caster)
        {
            if (effect == null)
            {
                return string.Empty;
            }

            MMOAbilityAmountRange amount = ResolveAmountRange(ability, effect, caster);
            string amountText = FormatAmount(amount);
            string school = MMOUiFactory.FormatEnumLabel(effect.DamageSchool);
            string area = ability != null && ability.HasArea
                ? $" to targets within {ability.AreaRadius:0.#} yd"
                : string.Empty;

            switch (effect.EffectType)
            {
                case MMOAbilityEffectType.Damage:
                    return $"Deals {amountText} {school} damage{area}.";
                case MMOAbilityEffectType.Heal when effect.IsPeriodicHeal:
                    return $"Heals {amountText} health over {FormatDuration(effect.DurationSeconds)}, once every {FormatDuration(effect.TickSeconds)}.";
                case MMOAbilityEffectType.Heal:
                    return $"Heals {amountText} health{area}.";
                case MMOAbilityEffectType.Charge:
                    return $"Charges the target and deals {amountText} {school} damage.";
                case MMOAbilityEffectType.PeriodicDamage:
                    string stackText = effect.StackLimit > 1
                        ? $" Stacks up to {effect.StackLimit} times."
                        : string.Empty;
                    return $"Deals {amountText} {school} damage over {FormatDuration(effect.DurationSeconds)}{area}.{stackText}";
                case MMOAbilityEffectType.Petrify:
                    return $"{school} • Up to {FormatDuration(effect.DurationSeconds)}. Repeated casts are shorter and more likely to miss.";
                case MMOAbilityEffectType.TemporaryStatModifier:
                    if (ability && ability.AbilityId == MMOAbilityDefinition.MoltenArmorId)
                        return $"{amountText} {school} damage per melee hit. Lasts {FormatDuration(effect.DurationSeconds)}.";
                    return BuildTemporaryModifierSummary(effect);
                default:
                    return string.Empty;
            }
        }

        public static string FormatAmount(MMOAbilityAmountRange amount)
        {
            return amount.IsRange ? $"{amount.Minimum}-{amount.Maximum}" : amount.Minimum.ToString();
        }

        private static void AddEquipmentDetails(
            MMOTooltipContent content,
            MMOItemDefinition item,
            MMOTooltipTheme theme,
            int? viewerLevel)
        {
            if (item.IsWeapon)
            {
                content.AddDouble(
                    item.IsWand ? "Ranged" : item.IsTwoHandedWeapon ? "Two-Hand" : "Main Hand",
                    MMOUiFactory.FormatEnumLabel(item.WeaponType),
                    theme.BodyFontSize,
                    FontStyle.Normal,
                    theme.PrimaryText);
                content.AddDouble(
                    $"{item.Intrinsic.WeaponMinDamage:0}-{item.Intrinsic.WeaponMaxDamage:0}{(item.IsWand ? " " + item.WandSchool : "")} Damage",
                    $"Speed {item.WeaponSpeedSeconds:0.00}",
                    theme.BodyFontSize,
                    FontStyle.Normal,
                    theme.PrimaryText);
                content.Add(
                    $"({item.Intrinsic.WeaponDps:0.0} damage per second)",
                    theme.BodyFontSize,
                    FontStyle.Normal,
                    theme.PrimaryText);
            }
            else if (item.IsShield)
            {
                content.AddDouble(
                    "Off Hand",
                    "Shield",
                    theme.BodyFontSize,
                    FontStyle.Normal,
                    theme.PrimaryText);
                content.Add($"{item.StatBonuses.BaseArmor} Armor", theme.BodyFontSize, FontStyle.Normal, theme.PrimaryText);
                content.Add($"{item.ShieldBlockValue} Block", theme.BodyFontSize, FontStyle.Normal, theme.PrimaryText);
            }
            else
            {
                content.AddDouble(
                    FormatEquipmentSlot(item.EquipmentSlot),
                    MMOUiFactory.FormatEnumLabel(item.ArmorWeight),
                    theme.BodyFontSize,
                    FontStyle.Normal,
                    theme.PrimaryText);
            }

            string classLine = FormatAllowedClasses(item);
            if (!string.IsNullOrWhiteSpace(classLine))
            {
                content.Add(classLine, theme.BodyFontSize, FontStyle.Normal, theme.PrimaryText, theme.SectionSpacing);
            }

            if (item.RequiredLevel > 1)
            {
                bool requirementMet = !viewerLevel.HasValue
                    || viewerLevel.Value >= item.RequiredLevel;
                content.Add(
                    $"Requires Level {item.RequiredLevel}",
                    theme.BodyFontSize,
                    FontStyle.Normal,
                    requirementMet ? theme.PrimaryText : theme.NegativeText,
                    string.IsNullOrWhiteSpace(classLine) ? theme.SectionSpacing : theme.LineSpacing);
            }

            bool hasStats = false;
            if (item.Enchantment != null)
                content.Add("Enchanted  " + item.Enchantment.effectText, theme.BodyFontSize, FontStyle.Bold, new Color(.73f,.59f,1f));
            if (item.VendorPurchase)
                content.Add("Vendor gear • Cannot disenchant", theme.BodyFontSize, FontStyle.Normal, theme.PrimaryText);
            foreach (string statLine in BuildStatLines(item.Intrinsic.StatBonuses, item.IsShield))
            {
                content.Add(
                    statLine,
                    theme.BodyFontSize,
                    FontStyle.Normal,
                    theme.PositiveText,
                    hasStats ? theme.LineSpacing : theme.SectionSpacing);
                hasStats = true;
            }
        }

        private static MMOAbilityAmountRange ResolveAmountRange(
            MMOAbilityDefinition ability,
            MMOAbilityEffectDefinition effect,
            MMOCharacterIdentity caster)
        {
            bool usesCombatWeaponResolution = effect.EffectType == MMOAbilityEffectType.Damage
                && effect.DamageSchool == MMODamageSchool.Physical
                && (ability != null && ability.IsAutoAttack
                    || effect.AmountSource == MMOAbilityAmountSource.WeaponDamage);
            var amount = usesCombatWeaponResolution
                ? MMOCombatResolver.CalculateWeaponDamageRange(caster, effect)
                : effect.CalculateAmountRange(caster);
            if (effect.EffectType is not (MMOAbilityEffectType.Damage or MMOAbilityEffectType.Charge or MMOAbilityEffectType.PeriodicDamage))
                return amount;
            float scale = MMOCombatResolver.OutgoingDamageMultiplier(caster);
            return new MMOAbilityAmountRange(Mathf.RoundToInt(amount.Minimum * scale), Mathf.RoundToInt(amount.Maximum * scale));
        }

        private static string BuildTemporaryModifierSummary(MMOAbilityEffectDefinition effect)
        {
            List<string> clauses = new();
            if (effect.AttackPowerBonus > 0)
            {
                clauses.Add($"increases attack power by {effect.AttackPowerBonus}");
            }

            AddMultiplierClause(clauses, "attack power", effect.AttackPowerMultiplier);
            AddMultiplierClause(clauses, "attack speed", effect.AttackSpeedMultiplier);
            AddMultiplierClause(clauses, "health regeneration", effect.HealthRegenMultiplier);
            AddMultiplierClause(clauses, "mana regeneration", effect.ManaRegenMultiplier);
            AddMultiplierClause(clauses, "movement speed", effect.MovementSpeedMultiplier);
            if (effect.DamageTakenAsManaPercent > 0f)
            {
                clauses.Add($"converts {effect.DamageTakenAsManaPercent * 100f:0.#}% of damage taken into mana");
            }

            if (effect.MeleeDamageFromMaximumManaPercent > 0f)
            {
                clauses.Add($"adds {effect.MeleeDamageFromMaximumManaPercent * 100f:0.#}% of maximum Mana as damage per {MMOCharacterBuffController.EmpowerReferenceSeconds:0.#} seconds of base weapon speed");
            }

            if (effect.PreventsMovement)
            {
                clauses.Add("prevents movement");
            }

            if (clauses.Count == 0)
            {
                return $"Applies an effect for {FormatDuration(effect.DurationSeconds)}.";
            }

            string joined = JoinClauses(clauses);
            StringBuilder result = new();
            result.Append(char.ToUpperInvariant(joined[0]));
            result.Append(joined.Substring(1));
            result.Append($" for {FormatDuration(effect.DurationSeconds)}.");
            return result.ToString();
        }

        private static void AddMultiplierClause(List<string> clauses, string label, float multiplier)
        {
            float percentage = (multiplier - 1f) * 100f;
            if (Mathf.Abs(percentage) < 0.05f)
            {
                return;
            }

            clauses.Add(
                percentage > 0f
                    ? $"increases {label} by {percentage:0.#}%"
                    : $"reduces {label} by {Mathf.Abs(percentage):0.#}%");
        }

        private static string JoinClauses(IReadOnlyList<string> clauses)
        {
            if (clauses.Count == 1)
            {
                return clauses[0];
            }

            if (clauses.Count == 2)
            {
                return $"{clauses[0]} and {clauses[1]}";
            }

            return $"{string.Join(", ", new List<string>(clauses).GetRange(0, clauses.Count - 1))}, and {clauses[clauses.Count - 1]}";
        }

        private static string GetItemCategoryLabel(MMOItemDefinition item)
        {
            if (item.IsContainer)
            {
                return $"{item.ContainerSlotCount} Slot Bag";
            }

            return item.ItemType switch
            {
                MMOItemType.Material => "Crafting Reagent",
                MMOItemType.Quest => "Quest Item",
                MMOItemType.Consumable => MMOUiFactory.FormatEnumLabel(item.ConsumableType),
                MMOItemType.Trash => "Trash",
                _ => MMOUiFactory.FormatEnumLabel(item.ItemType)
            };
        }

        private static string FormatEquipmentSlot(MMOEquipmentSlotType slot)
        {
            return slot switch
            {
                MMOEquipmentSlotType.Finger1 or MMOEquipmentSlotType.Finger2 => "Finger",
                MMOEquipmentSlotType.Trinket1 or MMOEquipmentSlotType.Trinket2 => "Trinket",
                MMOEquipmentSlotType.MainHand => "Main Hand",
                MMOEquipmentSlotType.OffHand => "Off Hand",
                _ => MMOUiFactory.FormatEnumLabel(slot)
            };
        }

        private static string FormatAllowedClasses(MMOItemDefinition item)
        {
            if (item.AllowedClasses == null || item.AllowedClasses.Count == 0)
            {
                return string.Empty;
            }

            List<string> classNames = new();
            foreach (MMOPlayableClass playableClass in item.AllowedClasses)
            {
                classNames.Add(MMOUiFactory.FormatEnumLabel(playableClass));
            }

            return $"Classes: {string.Join(", ", classNames)}";
        }

        private static IEnumerable<string> BuildStatLines(MMOCharacterStats stats, bool armorAlreadyShown)
        {
            if (stats == null)
            {
                yield break;
            }

            if (stats.Stamina > 0) yield return $"+{stats.Stamina} Stamina";
            if (stats.Strength > 0) yield return $"+{stats.Strength} Strength";
            if (stats.Agility > 0) yield return $"+{stats.Agility} Agility";
            if (stats.Intellect > 0) yield return $"+{stats.Intellect} Intellect";
            if (stats.Spirit > 0) yield return $"+{stats.Spirit} Spirit";
            if (!armorAlreadyShown && stats.BaseArmor > 0) yield return $"{stats.BaseArmor} Armor";
            if (stats.BaseAttackPower > 0) yield return $"+{stats.BaseAttackPower} Attack Power";
            foreach (string effect in BuildPowerEffects(stats)) yield return effect;
        }

        internal static IEnumerable<string> BuildPowerEffects(MMOCharacterStats stats)
        {
            int damage = stats.SpellDamage;
            int healing = stats.HealingPower;
            if (damage > 0 && damage == healing)
            {
                yield return $"Equip: Increases damage and healing done by magical spells and effects by up to {damage}.";
            }
            else if (damage > 0 && healing > 0)
            {
                yield return $"Equip: Increases healing done by up to {healing} and damage done by up to {damage} for all magical spells and effects.";
            }
            else if (healing > 0)
            {
                yield return $"Equip: Increases healing done by magical spells and effects by up to {healing}.";
            }
            else if (damage > 0)
            {
                yield return $"Equip: Increases damage done by magical spells and effects by up to {damage}.";
            }
        }

        private static string BuildConsumableEffectText(MMOItemDefinition item)
        {
            if (item.IsBrew) return item.BrewTooltip;
            if (item.ExperienceRewardAmount > 0)
            {
                return $"Use: Grants {item.ExperienceRewardAmount} experience.";
            }

            List<string> effects = new();
            if (item.RestoreHealthAmount > 0)
            {
                effects.Add($"{item.RestoreHealthAmount} health");
            }

            if (item.RestoreManaAmount > 0)
            {
                effects.Add($"{item.RestoreManaAmount} mana");
            }

            if (effects.Count == 0)
            {
                return string.Empty;
            }

            string stationary = item.RequiresStationary ? " Must remain stationary." : string.Empty;
            return $"Use: Restores {string.Join(" and ", effects)} over {item.ConsumeDurationSeconds:0.#} sec.{stationary}{item.WellFedText}";
        }

        private static IEnumerable<string> BuildQuestLines(MMOItemDefinition item, MMOQuestLog questLog)
        {
            if (item.ItemType != MMOItemType.Quest)
            {
                yield break;
            }

            if (questLog == null)
            {
                yield break;
            }

            foreach (MMOQuestRuntimeState state in questLog.ActiveQuests)
            {
                MMOQuestDefinition quest = state.Quest;
                if (quest == null)
                {
                    continue;
                }

                foreach (MMOQuestObjectiveDefinition objective in quest.Objectives)
                {
                    if (objective.RequiredItem == item || objective.UsableItem == item)
                    {
                        yield return $"Quest: {quest.DisplayName}";
                        break;
                    }
                }
            }
        }

        private static string FormatCastTime(MMOAbilityDefinition ability, MMOCharacterIdentity caster)
        {
            if (ability.IsChanneled)
            {
                return $"{ability.CastTimeFor(caster):0.#} sec channel";
            }

            return ability.CastTimeSeconds > 0f
                ? $"{ability.CastTimeFor(caster):0.#} sec cast"
                : "Instant";
        }

        private static string FormatDuration(float seconds)
        {
            if (seconds >= 60f)
            {
                float minutes = seconds / 60f;
                return Mathf.Approximately(minutes, Mathf.Round(minutes))
                    ? $"{Mathf.RoundToInt(minutes)} min"
                    : $"{minutes:0.#} min";
            }

            return $"{seconds:0.#} sec";
        }

        private static Color GetQualityColor(MMOItemQuality quality)
        {
            return quality switch
            {
                MMOItemQuality.Common => Color.white,
                MMOItemQuality.Uncommon => new Color(0.12f, 1f, 0f, 1f),
                MMOItemQuality.Rare => new Color(0f, 0.44f, 0.87f, 1f),
                MMOItemQuality.Epic => new Color(0.64f, 0.21f, 0.93f, 1f),
                _ => new Color(0.62f, 0.62f, 0.62f, 1f)
            };
        }
    }
}
