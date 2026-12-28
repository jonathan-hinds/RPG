using NUnit.Framework;
using System.Linq;
using RPGClone.EditorTools;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using RPGClone.Buffs;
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
    // Fixed-contact measurement. Only the action schedule is modeled. Use the same
    // profiles, equipment, ability definitions and hit resolution as the realm.
    public sealed class MMOEncounterBalanceTests
    {
        const string Root = "Assets/_Project/Configs/";

        [Test]
        public void EveryHighlandsSpawnResolvesToACombatBuild()
        {
            var scene = SceneManager.GetSceneByPath(MMOOrjinAuthoringInstaller.WorldPath);
            bool open = !scene.IsValid() || !scene.isLoaded;
            if (open) scene = EditorSceneManager.OpenScene(MMOOrjinAuthoringInstaller.WorldPath, OpenSceneMode.Additive);
            var probe = new GameObject("Spawn statistics");
            try
            {
                var id = probe.AddComponent<MMOCharacterIdentity>();
                var enemies = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MMOEnemyController>(true)).ToList();
                Assert.That(enemies.Count, Is.GreaterThanOrEqualTo(732));
                Assert.AreEqual(enemies.Count, enemies.Select(e => e.SpawnId).Distinct().Count());
                foreach (var e in enemies)
                {
                    var d = e.Definition;
                    Assert.IsTrue(d && d.CharacterProfile && d.AutoAttackAbility && d.AutoAttackAbility.IsAutoAttack, e.name);
                    id.Configure(d.CharacterProfile);
                    Assert.AreEqual(d.Level, id.Level, e.name);
                    Assert.AreEqual(d.CharacterProfile.MaxHealth, id.Health.CurrentValue, e.name);
                    Assert.AreEqual(MMOEntityFaction.Hostile, id.Faction, e.name);
                    Assert.IsTrue(id.Stats.MeleeMinDamage > 0 && id.Stats.MeleeMaxDamage >= id.Stats.MeleeMinDamage, e.name);
                    foreach (var a in d.Abilities)
                        Assert.IsTrue(a && a.CalculateManaCost(id) <= id.Mana.MaxValue, e.name);
                    if (!e.TryGetComponent<MMOHumanBandit>(out _)) continue;
                    var weapon = MMOCombatResolver.GetWeaponSnapshot(e.GetComponent<MMOCharacterIdentity>());
                    Assert.AreNotEqual(MMOWeaponType.Unarmed, weapon.WeaponType, e.name);
                    Assert.AreEqual(id.Stats.BaseMeleeAttackSpeed, weapon.SpeedSeconds, .001f, e.name);
                    if (d.name.Contains("Mystic")) Assert.IsTrue(d.Abilities.Any(a => a.CastTimeSeconds > 0));
                }
                TestContext.WriteLine($"Verified {enemies.Count} placements and {enemies.Select(e => e.Definition).Distinct().Count()} definitions.");
            }
            finally
            {
                Object.DestroyImmediate(probe);
                if (open) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void InstantsShareRecoveryWithoutDelayingTheNextSwing()
        {
            var player = new GameObject("Warrior");
            var target = new GameObject("Boar");
            var random = Random.state;
            try
            {
                var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
                player.AddComponent<MMOCharacterCustomization>().Configure(default, MMOPlayableClass.Warrior);
                var system = player.AddComponent<MMOAbilitySystem>();
                system.Identity.Rage.Gain(40);
                system.Identity.Configure(AssetDatabase.LoadAssetAtPath<MMOCharacterProfile>(Root + "Characters/Orc_Warrior.asset"));
                var mob = target.AddComponent<MMOCombatant>();
                mob.Identity.Configure(AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(Root + "Enemies/Boar_Aggressive.asset").CharacterProfile);
                var bash = realm.FindAbility("warrior_bash");
                var gouge = realm.FindAbility("warrior_gouge");
                system.LearnAbility(bash);
                system.LearnAbility(gouge);
                Assert.IsTrue(system.TryUseAbility(bash, mob.Identity, out string error), error);
                Assert.That(system.GetCooldownRemaining(gouge), Is.EqualTo(1.5f).Within(.01f));
                Assert.IsFalse(system.TryUseAbility(gouge, mob.Identity, out _));
                Assert.Zero(system.GetCooldownRemaining(realm.FindAbility("auto_attack")));
                Assert.Zero(system.GetCooldownRemaining(realm.FindAbility("orc_blood_fury")));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(target);
                Random.state = random;
            }
        }

        [Test]
        public void FacingChangesParryAndOnlyWhiteHitsGlance()
        {
            var player = new GameObject("Warrior");
            var creature = new GameObject("Boar");
            var random = Random.state;
            try
            {
                var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
                var hero = player.AddComponent<MMOCombatant>();
                var mob = creature.AddComponent<MMOCombatant>();
                hero.Identity.Configure(AssetDatabase.LoadAssetAtPath<MMOCharacterProfile>(Root + "Characters/Orc_Warrior.asset"));
                var skills = player.AddComponent<MMOWeaponSkillController>();
                skills.SetSkillToCap(MMOWeaponType.Unarmed);
                mob.Identity.Configure(AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(Root + "Enemies/Boar_Level5_Aggressive.asset").CharacterProfile);
                var bash = realm.FindAbility("warrior_bash");
                var white = realm.FindAbility("auto_attack");
                int front = 0, back = 0, small = 0;
                Random.InitState(371);
                for (int i = 0; i < 2000; i++)
                {
                    mob.Identity.RestoreResources();
                    player.transform.position = Vector3.forward;
                    int amount = MMOCombatResolver.ApplyAbilityDamage(hero, mob, bash, bash.Effects[0], 20);
                    if (amount > 0)
                    {
                        front++;
                        Assert.GreaterOrEqual(amount, 14);
                    }
                    player.transform.position = Vector3.back;
                    if (MMOCombatResolver.ApplyAbilityDamage(hero, mob, bash, bash.Effects[0], 20) > 0) back++;
                    int hit = MMOCombatResolver.ApplyWeaponDamage(hero, mob, white, white.Effects[0]);
                    if (hit is > 0 and <= 3) small++;
                }
                Assert.That(front, Is.InRange(1280, 1480));
                Assert.That(back, Is.InRange(1550, 1770));
                Assert.That(small, Is.InRange(650, 1150));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(creature);
                Random.state = random;
            }
        }

        [TestCase(0, 4)]
        [TestCase(2, 6)]
        [TestCase(3, 17)]
        [TestCase(5, 39)]
        public void SpellMissChance(int gap, int chance) =>
            Assert.AreEqual(chance, MMOCombatResolver.SpellMissPercent(gap));

        [TestCase("Orc_Warrior", 1, "Wolf", 98, 100)]
        [TestCase("Orc_Warrior", 1, "Boar", 98, 100)]
        [TestCase("Orc_Warrior", 1, "Bristleback", 85, 100)]
        [TestCase("Orc_Warrior", 1, "Orjin", 5, 65)]
        [TestCase("Orc_Warrior", 1, "Orjin_Level5", 0, 5)]
        [TestCase("Troll_Warrior", 1, "Orjin_Level5", 0, 5)]
        // With fewer free HP per level, the starter loadout should be risky against
        // a +2 and a late-zone target. Keep the success floors for accessible upgrades.
        [TestCase("Orc_Warrior", 3, "Orjin_Level5", 50, 90)]
        [TestCase("Orc_Warrior", 3, "Orjin_Level5", 80, 100, "cleavers_stone_maul")]
        [TestCase("Orc_Warrior", 5, "Orjin_Level5", 95, 100)]
        [TestCase("Orc_Warrior", 5, "Ogre", 85, 100)]
        [TestCase("Orc_Warrior", 8, "Boar_Level8", 90, 100)]
        [TestCase("Orc_Warrior", 10, "Ash_Canyon_Level10", 30, 80)]
        [TestCase("Orc_Warrior", 10, "Ash_Canyon_Level10", 85, 100, "garrison_greatsword")]
        [TestCase("Orc_Warrior", 10, "Ash_Canyon_Level10", 85, 100, "patrol_hammer roadwardens_guard")]
        [TestCase("Orc_Warrior", 5, "Ogre", 95, 100, "tusknotch_saber cartside_shield ashguard_vest_mail")]
        [TestCase("Orc_Warrior", 8, "Boar_Level8", 95, 100, "quarry_sledge scaleguard_hauberk")]
        [TestCase("Orc_Warrior", 10, "Ash_Canyon_Level10", 95, 100, "bellfoundry_maul last_stand_hauberk")]
        [TestCase("Orc_Warrior", 10, "Ash_Canyon_Level10", 95, 100, "bristleback_officers_saber gatekeepers_aegis last_stand_hauberk")]
        [TestCase("Orc_Mage", 1, "Wolf", 95, 100)]
        [TestCase("Troll_Mage", 1, "Boar", 95, 100)]
        [TestCase("Orc_Mage", 1, "Orjin_Level5", 0, 15)]
        [TestCase("Orc_Mage", 5, "Ogre", 60, 100)]
        [TestCase("Orc_Mage", 10, "Ash_Canyon_Level10", 90, 100, "stormglass_tunic ashreaders_staff")]
        [TestCase("Orc_Shaman", 1, "Wolf", 95, 100)]
        [TestCase("Troll_Shaman", 1, "Boar", 95, 100)]
        [TestCase("Orc_Shaman", 1, "Orjin_Level5", 0, 5)]
        [TestCase("Orc_Shaman", 5, "Orjin_Level5", 85, 100, "briarwood_club cartside_shield")]
        [TestCase("Orc_Shaman", 8, "Boar_Level8", 90, 100, "quarry_sledge")]
        [TestCase("Orc_Shaman", 10, "Ash_Canyon_Level10", 90, 100, "ashguard_crusher gatekeepers_aegis")]
        public void FixedContact(string profile, int level, string family, int minimum, int maximum, string upgrades = "")
        {
            var definition = AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(Root + $"Enemies/{family}_Aggressive.asset");
            var archetype = AssetDatabase.LoadAssetAtPath<MMOCharacterArchetypeDefinition>(Root + $"Archetypes/{profile}.asset");
            var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var player = new GameObject(profile);
            var creature = new GameObject(family);
            var random = Random.state;
            try
            {
                Random.InitState(137 + level);
                var hero = player.AddComponent<MMOCombatant>();
                var mob = creature.AddComponent<MMOCombatant>();
                player.AddComponent<MMOCharacterCustomization>().Configure(archetype.Race, archetype.CharacterClass);
                hero.Identity.Configure(archetype.StartingProfile);
                for (int l = 2; l <= level; l++)
                {
                    hero.Identity.SetLevel(l);
                    hero.Identity.ApplyStatGrowth(archetype.Progression.GetStatGainsForLevel(l), true);
                }
                var equipment = player.AddComponent<MMOCharacterEquipment>();
                foreach (var item in archetype.StartingEquipment)
                    Assert.IsTrue(equipment.TryEquip(item), item.name);
                var skills = player.AddComponent<MMOWeaponSkillController>();
                skills.LearnAtCap(archetype.StartingWeaponSkills);
                if (upgrades.Length > 0)
                    foreach (string key in upgrades.Split(' '))
                    {
                        var item = realm.FindItem(key);
                        Assert.IsTrue(equipment.TryEquip(item), key);
                        if (item.IsWeapon) skills.SetSkillToCap(item.WeaponType);
                    }
                bool mage = archetype.CharacterClass == MMOPlayableClass.Mage;
                bool shaman = archetype.CharacterClass == MMOPlayableClass.Shaman;
                var fire = realm.FindAbility(level >= 8 ? "mage_fireball_rank2" : "mage_fireball");
                var bolt = realm.FindAbility("shaman_lightning_bolt");
                if (shaman) Assert.That(archetype.StartingAbilities, Does.Contain(bolt));
                var heal = realm.FindAbility(level >= 8 ? "shaman_healing_beam_rank2" : "shaman_healing_beam");
                if (shaman && level >= 8)
                    Assert.IsTrue(player.AddComponent<MMOCharacterBuffController>().ApplyTemporaryModifiers(
                        realm.FindAbility("shaman_empower_weapon"), hero));
                mob.Identity.Configure(definition.CharacterProfile);
                var swing = realm.FindAbility("auto_attack");
                var attack = definition.AutoAttackAbility;
                var bash = realm.FindAbility(level >= 8 ? "warrior_bash_rank2" : "warrior_bash");
                float speed = MMOCombatResolver.GetAttackSpeed(hero.Identity);
                float interval = MMOCombatResolver.GetAttackSpeed(mob.Identity);
                const int trials = 256;
                int won = 0, attempts = 0, landed = 0;
                float seconds = 0, remaining = 0, mobRemaining = 0, spent = 0;
                for (int n = 0; n < trials; ++n)
                {
                    hero.Identity.RestoreResources();
                    var rage = hero.Identity.Rage;
                    rage.Reset();
                    mob.Identity.RestoreResources();
                    // First contact is t=0. A ranged opener has finished casting by then.
                    float nextHero = 0, nextMob = interval, nextBash = mage || shaman ? float.PositiveInfinity : 0, t = 0;
                    var mana = hero.Identity.Mana;
                    bool healing = false;
                    while (hero.IsAlive && mob.IsAlive && t < 120)
                    {
                        float special = bash.HasRequiredRage(hero.Identity) ? nextBash : float.PositiveInfinity;
                        t = Mathf.Min(nextMob, Mathf.Min(nextHero, Mathf.Max(t, special)));
                        if (t == nextHero)
                        {
                            if (shaman && healing)
                            {
                                mana.SetCurrent(mana.CurrentValue - heal.ManaCost);
                                hero.ApplyHeal(hero, heal, heal.Effects[0].CalculateAmount(hero.Identity));
                                healing = false;
                                nextHero += speed;
                            }
                            else if ((mage && mana.CurrentValue >= fire.ManaCost) || (shaman && mana.CurrentValue >= bolt.ManaCost && t == 0))
                            {
                                var cast = mage ? fire : bolt;
                                mana.SetCurrent(mana.CurrentValue - cast.ManaCost);
                                attempts++;
                                var effect = cast.Effects[0];
                                if (MMOCombatResolver.ApplyAbilityDamage(hero, mob, cast, effect,
                                        effect.CalculateAmount(hero.Identity)) > 0) landed++;
                                nextHero += mage && mana.CurrentValue >= fire.ManaCost ? fire.CastTimeSeconds : speed;
                            }
                            else
                            {
                                attempts++;
                                if (MMOCombatResolver.ApplyWeaponDamage(hero, mob, swing, swing.Effects[0]) > 0) landed++;
                                healing = shaman && mana.CurrentValue >= heal.ManaCost &&
                                    hero.Identity.Health.CurrentValue < hero.Identity.Health.MaxValue * .55f;
                                nextHero += healing ? heal.CastTimeSeconds : speed;
                            }
                        }
                        if (mob.IsAlive && t >= nextBash && rage.TrySpend(bash.RageCost))
                        {
                            var effect = bash.Effects[0];
                            MMOCombatResolver.ApplyAbilityDamage(hero, mob, bash, effect, effect.CalculateAmount(hero.Identity));
                            nextBash = t + bash.CooldownSeconds;
                        }
                        if (mob.IsAlive && t == nextMob)
                        {
                            MMOCombatResolver.ApplyWeaponDamage(mob, hero, attack, attack.Effects[0]);
                            nextMob += interval;
                        }
                    }
                    if (hero.IsAlive && !mob.IsAlive) won++;
                    spent += mana.MaxValue - mana.CurrentValue;
                    seconds += t;
                    remaining += hero.Identity.Health.CurrentValue;
                    mobRemaining += mob.Identity.Health.CurrentValue;
                }
                string line = System.FormattableString.Invariant($"{profile} L{level} vs {family} {upgrades}  wins {won}/{trials}   seconds {seconds/trials:F1}   connected {100f*landed/attempts:F1}%   HP {remaining/trials:F1}/{hero.Identity.Health.MaxValue}   MP used {spent/trials:F1}   foe {mobRemaining/trials:F1}/{mob.Identity.Health.MaxValue}");
                TestContext.WriteLine(line);
                if (profile == "Orc_Warrior" && level == 1 && family == "Wolf")
                {
                    Assert.That(remaining / trials, Is.InRange(60f, 85f), line);
                    Assert.That(seconds / trials, Is.InRange(9f, 16f), line);
                }
                if (level == 1 && family == "Orjin_Level5" && !mage)
                    Assert.That(mobRemaining / trials, Is.GreaterThan(40f), line);
                Assert.That(won * 100f / trials, Is.InRange((float)minimum, (float)maximum), line);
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
