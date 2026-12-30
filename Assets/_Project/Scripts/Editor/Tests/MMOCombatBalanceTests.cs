using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Enemies;
using RPGClone.Quests;
using RPGClone.Services;
using UnityEditor;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Multiplayer;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMOCombatBalanceTests
    {
        [TestCase("warrior_charge", MMOAbilityAmountSource.AttackPower, 1f, .05f)]
        [TestCase("warrior_thunderclap", MMOAbilityAmountSource.AttackPower, 5f, .075f)]
        [TestCase("warrior_gouge", MMOAbilityAmountSource.WeaponDamage, 2f, .56f)]
        public void WarriorDirectHit(string id, MMOAbilityAmountSource source, float flat, float coefficient)
        {
            var ability = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility(id);
            var hit = ability.Effects.Single(e => e.EffectType == MMOAbilityEffectType.Damage
                || e.EffectType == MMOAbilityEffectType.Charge);
            Assert.AreEqual(source, hit.AmountSource);
            Assert.AreEqual(flat, hit.FlatAmount);
            Assert.AreEqual(coefficient, hit.Coefficient);
        }

        [Test]
        public void GougeBleedKeepsItsOwnScalingAndStacks()
        {
            var gouge = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility("warrior_gouge");
            var bleed = gouge.Effects.Single(e => e.EffectType == MMOAbilityEffectType.PeriodicDamage);
            Assert.AreEqual(MMOAbilityAmountSource.AttackPower, bleed.AmountSource);
            Assert.AreEqual(10f, bleed.FlatAmount);
            Assert.AreEqual(.12f, bleed.Coefficient);
            Assert.AreEqual(2f, bleed.WeaponDpsCoefficient);
            Assert.AreEqual(9f, bleed.DurationSeconds);
            Assert.AreEqual(3f, bleed.TickSeconds);
            Assert.AreEqual(3, bleed.StackLimit);
        }

        [TestCase("Boar_Level8", 13, 18, 2.1f)]
        [TestCase("Ogre", 14, 21, 2.8f)]
        [TestCase("Trog_Caster", 4, 7, 2.5f)]
        public void NaturalAttacksUseProfileOnce(string name, int low, int high, float seconds)
        {
            var actor = new GameObject(name);
            try
            {
                var identity = actor.AddComponent<MMOCharacterIdentity>();
                var enemy = AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(
                    $"Assets/_Project/Configs/Enemies/{name}_Aggressive.asset");
                identity.Configure(enemy.CharacterProfile);
                identity.Stats.SetRuntimeModifiers(100, 1f, .75f, 1f);
                var range = MMOCombatResolver.CalculateWeaponDamageRange(identity, enemy.AutoAttackAbility.Effects[0]);
                Assert.AreEqual(low, range.Minimum);
                Assert.AreEqual(high, range.Maximum);
                Assert.AreEqual(seconds / .75f, MMOCombatResolver.GetAttackSpeed(identity), .001f);
                Assert.IsNull(actor.GetComponent<MMOWeaponSkillController>());
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void BoarHitsMatchTheAuthoredRangeAcrossSeededRolls()
        {
            var attacker = new GameObject("Boar");
            var defender = new GameObject("Target");
            var random = Random.state;
            try
            {
                Random.InitState(8128);
                var enemy = AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(
                    "Assets/_Project/Configs/Enemies/Boar_Level8_Aggressive.asset");
                var source = attacker.AddComponent<MMOCombatant>();
                var target = defender.AddComponent<MMOCombatant>();
                source.Identity.Configure(enemy.CharacterProfile);
                var stats = new MMOCharacterStats();
                stats.Configure(10, 10, 0, 0, 0, 0, 0, 0, 1f, 2f, 2f, 3f);
                target.Identity.Configure("Target", 8, null, Color.white, MMOEntityFaction.Player, true, stats, 100000, 0);
                const int attempts = 2500;
                for (int i = 0; i < attempts; ++i)
                    MMOCombatResolver.ApplyWeaponDamage(source, target, enemy.AutoAttackAbility, enemy.AutoAttackAbility.Effects[0]);
                // 15.5 raw, 5% miss, 3% dodge, 6% crit. Allow sampling and rounding noise.
                float mean = (100000 - target.Identity.Health.CurrentValue) / (float)attempts;
                Assert.That(mean, Is.EqualTo(15.5f * .95f * .97f * 1.06f).Within(.45f));
            }
            finally
            {
                Object.DestroyImmediate(attacker);
                Object.DestroyImmediate(defender);
                Random.state = random;
            }
        }

        [TestCase("Warrior", 1650, 0)]
        [TestCase("Shaman", 1215, 1815)]
        [TestCase("Mage", 740, 2755)]
        public void BothRacesUseTheFullProgression(string job, int health, int mana)
        {
            const string folder = "Assets/_Project/Configs/";
            var growth = AssetDatabase.LoadAssetAtPath<MMOLevelProgressionDefinition>(folder + $"Progression/{job}_Level_Progression.asset");
            Assert.AreEqual(60, growth.MaxLevel);
            Assert.AreEqual(4084700, Enumerable.Range(1, 59).Sum(growth.GetExperienceRequiredForNextLevel));
            Assert.Zero(growth.GetExperienceRequiredForNextLevel(60));
            foreach (var race in new[] { "Orc", "Troll" })
            {
                var actor = new GameObject(job);
                try
                {
                    var identity = actor.AddComponent<MMOCharacterIdentity>();
                    identity.Configure(AssetDatabase.LoadAssetAtPath<MMOCharacterProfile>(folder + $"Characters/{race}_{job}.asset"));
                    if (job == "Mage") Assert.AreEqual(100, identity.Mana.MaxValue);
                    for (int level = 2; level <= 60; ++level)
                    {
                        identity.SetLevel(level);
                        identity.ApplyStatGrowth(growth.GetStatGainsForLevel(level), true);
                    }
                    Assert.AreEqual(health, identity.Health.MaxValue);
                    Assert.AreEqual(mana, identity.Mana.MaxValue);
                }
                finally { Object.DestroyImmediate(actor); }
            }
        }

        [Test]
        public void AllNormalOutdoorRewardsUseOneCurve()
        {
            var roots = new[] { "Assets/_Project/Configs/Enemies", "Assets/Characters/Cinderhook" };
            var ids = AssetDatabase.FindAssets("t:MMOEnemyDefinition", roots);
            Assert.GreaterOrEqual(ids.Length, 42);
            foreach (var guid in ids)
            {
                var enemy = AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy.name == "Training_Dummy_Docile") Assert.Zero(enemy.ExperienceReward);
                else if (enemy.name == "AshGeneral_Aggressive") Assert.AreEqual(100, enemy.ExperienceReward);
                else Assert.AreEqual(MMOExperienceScaling.NormalKillExperience(enemy.Level), enemy.ExperienceReward, enemy.name);
            }
        }

        [Test]
        public void LevelGapAndPartyAreEachAppliedOnce()
        {
            for (int level = 1; level <= 60; ++level)
            {
                int normal = 45 + level * 5;
                Assert.AreEqual(normal, MMOExperienceScaling.CalculateMobExperience(normal, level, level));
                Assert.AreEqual(Mathf.RoundToInt(normal * 1.2f),
                    MMOExperienceScaling.CalculateMobExperience(normal + 25, level, level + 5));
            }
            Assert.Zero(MMOExperienceScaling.CalculateMobExperience(65, 10, 4));
            Assert.AreEqual(81, MMOExperienceScaling.CalculateMobExperience(90, 10, 9));
            Assert.AreEqual(55, MMOPartyExperienceRewardService.CalculatePartyExperience(100, 2));
            Assert.AreEqual(28, MMOPartyExperienceRewardService.CalculatePartyExperience(100, 5));
            Assert.AreEqual(100, MMOExperienceScaling.CalculateQuestExperience(100, 25, 20));
            Assert.AreEqual(80, MMOExperienceScaling.CalculateQuestExperience(100, 26, 20));
            Assert.AreEqual(10, MMOExperienceScaling.CalculateQuestExperience(100, 30, 20));
        }

        [TestCase(1, "", 16330)]
        [TestCase(1, "c", 17456)]
        [TestCase(2, "bce", 16598)]
        [TestCase(5, "abcdef", 16685)]
        public void RedwaterRouteUsesActualTurnInsAndLevelTransitions(int party, string optional, int expected)
        {
            var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var growth = AssetDatabase.LoadAssetAtPath<MMOLevelProgressionDefinition>(
                "Assets/_Project/Configs/Progression/Warrior_Level_Progression.asset");
            int level = 7, xp = 0, total = 0;
            void Add(int amount)
            {
                total += amount;
                xp += amount;
                while (xp >= growth.GetExperienceRequiredForNextLevel(level))
                    xp -= growth.GetExperienceRequiredForNextLevel(level++);
            }
            void TurnIn(string id)
            {
                var q = realm.quests.Single(q => q.QuestId == "redwater_" + id);
                Add(MMOExperienceScaling.CalculateQuestExperience(q.Rewards.Experience, level, q.QuestLevel));
            }
            // Seven round trips. X is a level 10 guard. Side hunts are completed before turning in.
            string[] fights = { "77777777777", "7777777", "7888888", "88888999998889", "88999XXX", "9999XXX", "8999999XXXXXX" };
            string[] extra = { "", "77777", "88888", "", "99999", "99999", "" };
            TurnIn("road");
            for (int trip = 0; trip < fights.Length; ++trip)
            {
                char key = "abcdefg"[trip];
                bool side = optional.Contains(key);
                foreach (char mark in fights[trip] + (side ? extra[trip] : ""))
                {
                    int enemy = mark == 'X' ? 10 : mark - '0';
                    int reward = MMOExperienceScaling.CalculateMobExperience(
                        MMOExperienceScaling.NormalKillExperience(enemy), level, enemy);
                    Add(MMOPartyExperienceRewardService.CalculatePartyExperience(reward, party));
                }
                for (int i = 1; i <= (trip < 4 ? 3 : 2) + (side ? 1 : 0); i++) TurnIn($"{key}{i}");
            }
            Assert.AreEqual(expected, total);
        }

        [TestCase(MMOEntityFaction.Player, 12)]
        [TestCase(MMOEntityFaction.Hostile, 10)]
        public void ManaFollowsSpendAndHealthFollowsCombatExit(MMOEntityFaction faction, int expected)
        {
            var actor = new GameObject("Regeneration");
            try
            {
                var combat = actor.AddComponent<MMOCombatant>();
                var identity = combat.Identity;
                identity.Configure("Actor", 5, null, Color.white, faction, true, new MMOCharacterStats(), 100, 100);
                identity.Health.SetCurrent(10);
                identity.Mana.SetCurrent(10);
                var regen = actor.AddComponent<MMOCharacterRegeneration>();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(MMOCharacterRegeneration).GetMethod("EnsureReferences", flags).Invoke(regen, null);
                void Tick(float t) => typeof(MMOCharacterRegeneration).GetMethod("Regenerate", flags)
                    .Invoke(regen, new object[] { t });
                combat.RegisterCombatActivity();
                regen.RecordManaSpend();
                Tick(Time.time + 4.99f);
                Assert.AreEqual(10, identity.Mana.CurrentValue);
                Tick(Time.time + 5f);
                Assert.AreEqual(expected, identity.Mana.CurrentValue);
                Assert.AreEqual(10, identity.Health.CurrentValue);
                combat.DisengageFromAllCombat();
                Tick(Time.time + 6f);
                Assert.AreEqual(10, identity.Health.CurrentValue, "Natural health uses two-second pulses.");
                Tick(Time.time + 7f);
                Assert.AreEqual(17, identity.Health.CurrentValue, "one two-second pulse at 3.5 HP per second");
                Assert.Greater(identity.Mana.CurrentValue, expected);
            }
            finally { Object.DestroyImmediate(actor); }
        }
    }
}
