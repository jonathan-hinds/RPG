using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTests
{
    // Fixed contact with ordinary melee enemies. Timings are modeled, hits use the live resolver.
    public sealed class MMOPullRecoveryTests
    {
        private const string Root = "Assets/_Project/Configs/";
        private const int Trials = 128;
        private const int Pulls = 6;
        private const float Travel = 4f;
        private const string Maul = "cleavers_stone_maul";

        [TestCase(2, "Wolf", "", false)]
        [TestCase(3, "Wolf_Level3", Maul, false)]
        [TestCase(3, "Boar_Level3", Maul, false)]
        [TestCase(3, "Bristleback", "", false)]
        [TestCase(3, "Bristleback", Maul, false)]
        [TestCase(3, "Bristleback", Maul, true)]
        [TestCase(3, "Bristleback", "cleavers_stone_maul tollgate_gauntlets cloak_boarhide_cape", false)]
        [TestCase(4, "Bristleback", Maul, false)]
        [TestCase(4, "Orjin", Maul, false)]
        [TestCase(5, "Orjin_Level5", "tusknotch_saber cartside_shield ashguard_vest_mail", false)]
        [TestCase(5, "Ogre", Maul, false)]
        [TestCase(8, "Boar_Level8", "quarry_sledge scaleguard_hauberk", false)]
        [TestCase(10, "Ash_Canyon_Level10", "bellfoundry_maul last_stand_hauberk", false)]
        [TestCase(10, "Ash_Canyon_Level10", "bristleback_officers_saber gatekeepers_aegis last_stand_hauberk", false)]
        public void ConsecutivePulls(int level, string family, string upgrades, bool burst)
        {
            var definition = AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(Root + $"Enemies/{family}_Aggressive.asset");
            var archetype = AssetDatabase.LoadAssetAtPath<MMOCharacterArchetypeDefinition>(Root + "Archetypes/Orc_Warrior.asset");
            var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var player = new GameObject("Warrior");
            var creature = new GameObject(family);
            var random = Random.state;
            try
            {
                Random.InitState(733 + level);
                var hero = player.AddComponent<MMOCombatant>();
                var mob = creature.AddComponent<MMOCombatant>();
                player.AddComponent<MMOCharacterCustomization>().Configure(archetype.Race, archetype.CharacterClass);
                var actor = hero.Identity;
                actor.Configure(archetype.StartingProfile);
                for (int l = 2; l <= level; l++)
                {
                    actor.SetLevel(l);
                    actor.ApplyStatGrowth(archetype.Progression.GetStatGainsForLevel(l), true);
                }
                var gear = player.AddComponent<MMOCharacterEquipment>();
                foreach (var item in archetype.StartingEquipment) Assert.True(gear.TryEquip(item), item.name);
                var skills = player.AddComponent<MMOWeaponSkillController>();
                skills.LearnAtCap(archetype.StartingWeaponSkills);
                if (upgrades.Length > 0)
                    foreach (string key in upgrades.Split(' '))
                    {
                        var item = realm.FindItem(key);
                        Assert.True(gear.TryEquip(item), key);
                        if (item.IsWeapon) skills.SetSkillToCap(item.WeaponType);
                    }
                mob.Identity.Configure(definition.CharacterProfile);
                var swing = realm.FindAbility("auto_attack");
                var attack = definition.AutoAttackAbility;
                var bash = realm.FindAbility(level >= 8 ? "warrior_bash_rank2" : "warrior_bash");
                var charge = realm.FindAbility("warrior_charge");
                var clap = realm.FindAbility("warrior_thunderclap");
                var gouge = realm.FindAbility("warrior_gouge");
                var fury = realm.FindAbility("orc_blood_fury").Effects[0];
                var haste = realm.FindAbility("warrior_berzerkitis").Effects[0];
                var health = actor.Health;
                float interval = MMOCombatResolver.GetAttackSpeed(mob.Identity);
                int hits = 0, kills = 0, clears = 0, openings = 0;
                var rage = actor.Rage;
                int paid = 0, bashes = 0, claps = 0, gouges = 0;
                float firstBash = 0, afterFirst = 0;
                float cost = 0, duration = 0, left = 0, healed = 0;
                bool Strike(MMOAbilityDefinition ability)
                {
                    var e = ability.Effects[0];
                    return MMOCombatResolver.ApplyAbilityDamage(hero, mob, ability, e, e.CalculateAmount(actor)) > 0;
                }

                for (int n = 0; n < Trials; n++)
                {
                    actor.Stats.SetRuntimeModifiers(0, 1, 1, 1);
                    actor.RestoreResources();
                    rage.Reset();
                    bool usedBash = false;
                    float t = 0, ready = 0, nextSwing = 0, nextCharge = 0, nextBash = 0;
                    float nextClap = level >= 5 ? 0 : float.PositiveInfinity;
                    float nextGouge = level >= 7 ? 0 : float.PositiveInfinity;
                    float carry = 0;
                    for (int pull = 0; pull < Pulls; pull++)
                    {
                        mob.Identity.RestoreResources();
                        float start = t;
                        int initial = health.CurrentValue;
                        float nextEnemy = t + interval, slowUntil = 0;
                        float nextBleed = float.PositiveInfinity;
                        int tick = 0, bleed = 0;
                        if (burst && pull == 0)
                            actor.Stats.SetRuntimeModifiers(0, fury.AttackPowerMultiplier, fury.AttackSpeedMultiplier * haste.AttackSpeedMultiplier, 1);
                        else if (t >= fury.DurationSeconds)
                            actor.Stats.SetRuntimeModifiers(0, 1, 1, 1);
                        if (level >= 3 && t >= nextCharge && t >= ready)
                        {
                            Strike(charge);
                            nextCharge = t + charge.CooldownSeconds;
                            ready = t + 1.5f;
                        }
                        nextSwing = Mathf.Max(start, nextSwing);
                        while (hero.IsAlive && mob.IsAlive)
                        {
                            float Available(MMOAbilityDefinition spell, float cooldown) =>
                                spell.HasRequiredRage(actor) ? cooldown : float.PositiveInfinity;
                            float special = Mathf.Max(t, Mathf.Max(ready, Mathf.Min(Available(bash, nextBash),
                                Mathf.Min(Available(clap, nextClap), Available(gouge, nextGouge)))));
                            t = Mathf.Min(Mathf.Min(special, nextSwing), Mathf.Min(nextEnemy, nextBleed));
                            Assert.Less(t - start, 120);
                            bool boosted = burst && t < fury.DurationSeconds;
                            actor.Stats.SetRuntimeModifiers(0, boosted ? fury.AttackPowerMultiplier : 1,
                                (boosted ? fury.AttackSpeedMultiplier : 1) * (burst && t < haste.DurationSeconds ? haste.AttackSpeedMultiplier : 1), 1);
                            if (t == nextSwing)
                            {
                                MMOCombatResolver.ApplyWeaponDamage(hero, mob, swing, swing.Effects[0]);
                                nextSwing += MMOCombatResolver.GetAttackSpeed(actor);
                            }
                            if (mob.IsAlive && t == special)
                            {
                                if (t >= nextBash && rage.TrySpend(bash.RageCost))
                                {
                                    if (!usedBash) firstBash += t;
                                    usedBash = true;
                                    paid += bash.RageCost;
                                    bashes++;
                                    Strike(bash);
                                    nextBash = t + bash.CooldownSeconds;
                                }
                                else if (t >= nextGouge && rage.TrySpend(gouge.RageCost))
                                {
                                    paid += gouge.RageCost;
                                    gouges++;
                                    if (MMOCombatResolver.ApplyWeaponDamage(hero, mob, gouge, gouge.Effects[0]) > 0)
                                    {
                                        bleed = gouge.Effects[1].CalculateAmount(actor);
                                        nextBleed = t + gouge.Effects[1].TickSeconds;
                                        tick = 0;
                                    }
                                    nextGouge = t + gouge.CooldownSeconds;
                                }
                                else
                                {
                                    Assert.True(t >= nextClap && rage.TrySpend(clap.RageCost));
                                    paid += clap.RageCost;
                                    claps++;
                                    if (Strike(clap)) slowUntil = t + clap.Effects[1].DurationSeconds;
                                    nextClap = t + clap.CooldownSeconds;
                                }
                                ready = t + 1.5f;
                            }
                            if (mob.IsAlive && t == nextBleed)
                            {
                                mob.ApplyDamage(hero, gouge, bleed / 3 + (tick < bleed % 3 ? 1 : 0), periodic: true);
                                nextBleed = ++tick == 3 ? float.PositiveInfinity : t + gouge.Effects[1].TickSeconds;
                            }
                            if (mob.IsAlive && t == nextEnemy)
                            {
                                if (MMOCombatResolver.ApplyWeaponDamage(mob, hero, attack, attack.Effects[0]) > 0) hits++;
                                nextEnemy += interval / (t < slowUntil ? clap.Effects[1].AttackSpeedMultiplier : 1);
                            }
                        }
                        if (pull == 0)
                        {
                            cost += initial - health.CurrentValue;
                            duration += t - start;
                            afterFirst += rage.Points;
                            if (hero.IsAlive) openings++;
                        }
                        if (!hero.IsAlive) break;
                        kills++;
                        if (pull + 1 == Pulls) { clears++; break; }
                        int end = health.CurrentValue;
                        carry += Travel * actor.Stats.HealthRegenPerSecond;
                        health.SetCurrent(end + Mathf.FloorToInt(carry));
                        carry = health.CurrentValue == health.MaxValue ? 0 : carry - Mathf.Floor(carry);
                        healed += health.CurrentValue - end;
                        rage.Decay(Travel);
                        t += Travel;
                    }
                    left += health.CurrentValue;
                }
                string result = System.FormattableString.Invariant($"L{level} {family} [{upgrades}] boost={burst} HP={health.MaxValue} regen={actor.Stats.HealthRegenPerSecond:F2} first={duration/Trials:F1}s cost={cost/Trials:F1} win={openings} kills={kills/(float)Trials:F2} clears={clears}/{Trials} hpLeft={left/Trials:F1} recovered={healed/Trials:F1} hits={hits/(float)Trials:F1}");
                TestContext.WriteLine(result);
                TestContext.WriteLine(System.FormattableString.Invariant($"Rage firstBash={firstBash/Trials:F2} afterFirst={afterFirst/Trials:F2} paid={paid/(float)Trials:F2} bashes={bashes/(float)Trials:F2} claps={claps/(float)Trials:F2} gouges={gouges/(float)Trials:F2}"));
                Assert.Greater(bashes, 0);
                Assert.GreaterOrEqual(openings, Trials * .90f, result);
                if (!burst && level == 3 && family == "Bristleback" && upgrades == Maul)
                {
                    Assert.That(duration / Trials, Is.InRange(9.5f, 15f), result);
                    Assert.That(cost / Trials, Is.InRange(18f, 30f), result);
                    Assert.That(left / Trials / health.MaxValue, Is.InRange(.25f, .65f), result);
                }
                if (level >= 8)
                    Assert.That(kills / (float)Trials, Is.InRange(3f, 5.95f), result);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(creature);
                Random.state = random;
            }
        }
    }
}
