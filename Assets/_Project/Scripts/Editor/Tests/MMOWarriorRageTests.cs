using System.Reflection;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Crafting;
using RPGClone.Multiplayer;
using RPGClone.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public sealed class MMOWarriorRageTests
    {
        private GameObject warrior, foe;
        private MMOAbilitySystem system;
        private MMOCombatant target;
        private MMORealmContent realm;
        private MMOCharacterIdentity Hero => system.Identity;
        private MMOWarriorRage Rage => Hero.Rage;
        private Random.State random;

        [SetUp]
        public void SetUp()
        {
            random = Random.state;
            Random.InitState(474);
            realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            warrior = new GameObject("Tank");
            warrior.AddComponent<MMOCharacterCustomization>().Configure(default, MMOPlayableClass.Warrior);
            system = warrior.AddComponent<MMOAbilitySystem>();
            Hero.Configure("Tank", 10, null, Color.white, MMOEntityFaction.Player, true, null, 250, 0);
            foe = new GameObject("Attacker");
            target = foe.AddComponent<MMOCombatant>();
            target.Identity.Configure("Attacker", 10, null, Color.white, MMOEntityFaction.Hostile, true, null, 500, 0);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(warrior);
            Object.DestroyImmediate(foe);
            Random.state = random;
        }

        [TestCase(6, 6)]
        [TestCase(10, 10)]
        [TestCase(18, 10)]
        [TestCase(0, 0)]
        public void HealingBarrierPreservesFullIncomingCredit(int afterMitigation, int expectedAbsorbed)
        {
            var healer = foe.AddComponent<MMOCharacterBuffController>();
            var receiver = warrior.AddComponent<MMOCharacterBuffController>();
            healer.ProjectBrews(new MMOActivitySnapshot { sequence = 1, brews = new() {
                effects = new() { new() { itemId = "dawnfire_potion", seconds = 3600 } } } }, 0);
            var heal = realm.FindAbility("shaman_healing_beam");
            var defense = typeof(MMOCombatant).GetMethod("ResolveBarrier", BindingFlags.Instance | BindingFlags.NonPublic);
            int Resolve() => (int)defense.Invoke(system.Combatant, new object[] { true, 24f, 0f, afterMitigation, receiver });
            Assert.Zero(Resolve());
            float expected = Rage.Points;
            Assert.That(expected, Is.GreaterThan(.75f));
            Rage.Reset();
            for (int i = 1; i <= 20; ++i)
            {
                float before = Rage.Points;
                receiver.ApplyGuardianShieldFrom(healer, heal);
                Assert.AreEqual(before, Rage.Points, "Refreshing a barrier must not itself generate Rage.");
                Assert.AreEqual(expectedAbsorbed, Resolve());
                Assert.AreEqual(i * expected, Rage.Points, .0001f);
            }
        }

        [Test]
        public void CostsAreCheckedBeforeCooldownAndPaidOnce()
        {
            var bash = realm.FindAbility("warrior_bash");
            system.LearnAbility(bash);
            Rage.Gain(bash.RageCost - .1f);
            Assert.False(system.TryUseAbility(bash, target.Identity, out string reason));
            StringAssert.Contains("Rage", reason);
            Assert.Zero(system.GetCooldownRemaining(bash));
            Rage.Gain(1);
            Assert.True(system.TryUseAbility(bash, target.Identity, out reason), reason);
            Assert.AreEqual(.9f, Rage.Points, .001f);
            Assert.False(system.TryUseAbility(bash, target.Identity, out _));
            Assert.AreEqual(.9f, Rage.Points, .001f);
        }

        [Test]
        public void ChargeCreditsOnlyLandedImpactAndReplaysDoNotPay()
        {
            var charge = realm.FindAbility("warrior_charge");
            target.NotifyMiss(system.Combatant, charge);
            Assert.Zero(Rage.Points);
            target.ApplyResolvedDamage(system.Combatant, charge, 3, false, false);
            Assert.Zero(Rage.Points);
            target.ApplyDamage(system.Combatant, charge, 3);
            Assert.AreEqual(charge.RageOnImpact, Rage.Points);
            target.ApplyDamage(system.Combatant, realm.FindAbility("warrior_gouge"), 5, periodic: true);
            Assert.AreEqual(10, Rage.Points);
        }

        [Test]
        public void OnlyWarriorsGainAndDeathClearsThePool()
        {
            var hero = system.Combatant;
            hero.ApplyDamage(target, null, 10);
            Assert.That(Rage.Points, Is.GreaterThan(0));
            float gain = Rage.Points;
            hero.ApplyDamage(target, null, 10, damageSchool: MMODamageSchool.Fire);
            Assert.AreEqual(3 * gain, Rage.Points, .0001f);
            hero.ApplyDamage(target, null, 9000);
            Assert.Zero(Rage.Points);
            Hero.RestoreResources();
            warrior.GetComponent<MMOCharacterCustomization>().Configure(default, MMOPlayableClass.Shaman);
            hero.ApplyDamage(target, null, 10);
            Assert.Zero(Rage.Points);
        }

        [Test]
        public void FractionsCapAndOutOfCombatDecay()
        {
            Assert.Zero(Rage.Meter.CurrentValue);
            Assert.AreEqual(6.92f, MMOWarriorRage.SwingGain(2, false, false), .001f);
            Assert.AreEqual(31.5f, MMOWarriorRage.SwingGain(3.5f, true, true), .001f);
            Rage.Gain(22.9f);
            Hero.RestoreResources();
            Assert.AreEqual(22, Rage.Meter.CurrentValue);
            Rage.Gain(99);
            Rage.Decay(4);
            Assert.AreEqual(96, Rage.Points);
            Rage.Decay(200);
            Assert.Zero(Rage.Meter.CurrentValue);
            Assert.False(Rage.TrySpend(-3));
        }

        [TestCase(0)]
        [TestCase(56)]
        [TestCase(100)]
        [TestCase(101)]
        public void LivePoseCarriesBoundedRageOnly(int value)
        {
            var pose = new MMOSessionParticipantRuntimeSnapshot { sessionId="session", characterId="player",
                updatedUtcTicks=45, poseSequence=5, currentRage=(byte)value, petrifySeconds=4 };
            StringAssert.DoesNotContain("currentRage", JsonUtility.ToJson(pose));
            var codec = typeof(MMONetcodeSharedSessionTransport);
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            using var writer = (FastBufferWriter)codec.GetMethod("CreateParticipantRuntimeWriter",flags)
                .Invoke(null,new object[] {pose});
            using var reader = new FastBufferReader(writer,Allocator.Temp);
            object[] args = {reader,null};
            Assert.AreEqual(value <= 100, (bool)codec.GetMethod("TryReadParticipantRuntime",flags).Invoke(null,args));
            if (value > 100) return;
            var decoded = (MMOSessionParticipantRuntimeSnapshot)args[1];
            Assert.AreEqual(value, decoded.currentRage);
            Assert.AreEqual(4, decoded.petrifySeconds);
        }

        [TestCase(1)]
        [TestCase(3)]
        public void ProtectiveStanceRotationIsIndependentOfHealAbsorbs(int attackers)
        {
            var gear = warrior.AddComponent<RPGClone.Inventory.MMOCharacterEquipment>();
            var weapon = realm.FindItem("bristleback_officers_saber");
            Assert.True(gear.TryEquip(weapon));
            Assert.True(gear.TryEquip(realm.FindItem("gatekeepers_aegis")));
            var skills = warrior.GetComponent<MMOWeaponSkillController>() ?? warrior.AddComponent<MMOWeaponSkillController>();
            skills.SetSkillToCap(weapon.WeaponType);
            var healer = foe.AddComponent<MMOCharacterBuffController>();
            var buffs = warrior.AddComponent<MMOCharacterBuffController>();
            healer.ProjectBrews(new MMOActivitySnapshot { sequence = 1, brews = new() {
                effects = new() { new() { itemId = "dawnfire_potion", seconds = 3600 } } } }, 0);
            var heal = realm.FindAbility("shaman_healing_beam");
            const BindingFlags local = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(MMOCharacterBuffController).GetMethod("SetStance", local)
                .Invoke(buffs, new object[] { realm.FindAbility("warrior_protective_stance") });
            Assert.AreEqual(3f, Hero.Stats.AttackThreatMultiplier);
            var barrier = typeof(MMOCombatant).GetMethod("ResolveBarrier", local);
            var swing = realm.FindAbility("auto_attack");
            var clap = realm.FindAbility("warrior_thunderclap");
            var bash = realm.FindAbility("warrior_bash_rank2");
            var gouge = realm.FindAbility("warrior_gouge");

            // One minute of contact using actual swing rolls and a fixed incoming
            // hit schedule. Compare the exact cast sequence with absorption on/off.
            string Minute(bool shielding)
            {
                Random.InitState(196);
                Rage.Reset();
                Rage.Gain(realm.FindAbility("warrior_charge").RageOnImpact);
                int spent = 0, absorbed = 0;
                float ready = 1.5f, nextSwing = 0, nextClap = 0, nextBash = 0, nextGouge = 0;
                string actions = "";
                for (int step = 0; step < 600; step++)
                {
                    float t = step / 10f;
                    if (t >= nextSwing)
                    {
                        target.Identity.RestoreResources();
                        MMOCombatResolver.ApplyWeaponDamage(system.Combatant, target, swing, swing.Effects[0]);
                        nextSwing += MMOCombatResolver.GetAttackSpeed(Hero);
                    }
                    if (step % 24 == 0)
                    {
                        if (shielding) buffs.ApplyGuardianShieldFrom(healer, heal);
                        for (int n = 0; n < attackers; n++)
                            absorbed += (int)barrier.Invoke(system.Combatant, new object[] { true, 22f, 0f, 14, buffs });
                    }
                    if (t < ready) continue;
                    var action = t >= nextClap ? clap : t >= nextBash ? bash : t >= nextGouge ? gouge : null;
                    if (!action || !Rage.TrySpend(action.RageCost)) continue;
                    if (action == clap) nextClap = t + clap.CooldownSeconds;
                    if (action == bash) nextBash = t + bash.CooldownSeconds;
                    if (action == gouge) nextGouge = t + gouge.CooldownSeconds;
                    spent += action.RageCost;
                    actions += step + action.AbilityId + " ";
                    ready = t + 1.5f;
                }
                TestContext.WriteLine($"attackers={attackers} shield={shielding} absorbed={absorbed} spent={spent} remaining={Rage.Points:F2} actions={actions}");
                Assert.AreEqual(shielding ? 250 : 0, absorbed);
                Assert.GreaterOrEqual(spent, 150);
                return actions + Rage.Points;
            }
            Assert.AreEqual(Minute(false), Minute(true));
        }

        [TestCase("Player")]
        [TestCase("Target")]
        [TestCase("Party")]
        public void FrameDisplaysRageAndRestoresMana(string role)
        {
            var prefab = Resources.Load<GameObject>($"RPGClone/UI/UnitFrames/{role}UnitFrame");
            var obj = Object.Instantiate(prefab);
            try
            {
                var view = obj.GetComponent<MMOUnitFrameView>();
                var bar = obj.transform.Find("Content/Resource Bar");
                var text = bar.GetComponentInChildren<Text>(true);
                Rage.Gain(23);
                view.Bind(Hero);
                Assert.True(bar.gameObject.activeSelf);
                Assert.AreEqual("23/100", text.text);
                Rage.Gain(2);
                Assert.AreEqual("25/100", text.text);
                var fill = bar.Find("Fill Area/Fill").GetComponent<Image>();
                Assert.Greater(fill.color.r, fill.color.b);
                target.Identity.Mana.Configure(90, 25);
                view.Bind(target.Identity);
                Assert.AreEqual("25/90", text.text);
                Assert.Greater(fill.color.b, fill.color.r);
            }
            finally { Object.DestroyImmediate(obj); }
        }
    }
}
