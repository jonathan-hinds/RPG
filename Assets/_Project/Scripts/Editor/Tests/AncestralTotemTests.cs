using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.PlayerInteraction;
using RPGClone.Trainers;
using RPGClone.UI;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public class AncestralTotemTests
    {
        [Test]
        public void AllOrdersAndRepeatedCastsKeepOneCopy()
        {
            for (int sequence=0;sequence<4096;sequence++)
            {
                var pole = new TotemPole();
                var expected = new System.Collections.Generic.List<int>();
                for (int i=0;i<6;i++)
                {
                    int animal=1+((sequence>>(2*i)) & 3);
                    expected.Remove(animal);
                    expected.Add(animal);
                    pole.Summon(animal-1,i);
                    Assert.AreEqual(string.Concat(expected),pole.order.ToString());
                }
                Assert.AreEqual(6,pole.revision);
            }
        }

        [Test]
        public void SmallAdjustmentsAndBriefRunsCannotToggleThePole()
        {
            var pole=new TotemPole();
            pole.Summon(0,10);
            var motion=new TotemMotion();
            motion.Reset(Vector3.zero,10);
            for (int i=1;i<30;i++)
                Assert.IsFalse(motion.Step(ref pole,Vector3.right*.2f,15,10+i*.1));
            Assert.IsTrue(motion.Step(ref pole,Vector3.zero,0,13));
            Vector3 anchor=pole.anchor;
            for (int i=1;i<=16;i++)motion.Step(ref pole,Vector3.right*(i*.23f),0,13+i*.125);
            motion.Step(ref pole,Vector3.right*3.68f,0,16);
            Assert.IsTrue(pole.planted);
            for (int i=1;i<24;i++)Assert.IsFalse(motion.Step(ref pole,Vector3.right*(3.68f+i*.3f),0,16+i*.125));
            Assert.AreEqual(anchor,pole.anchor);
            Assert.IsFalse(motion.Step(ref pole,Vector3.right*10.88f,0,19));
            Assert.IsFalse(motion.Step(ref pole,Vector3.right*11.18f,0,19.125));
            Assert.IsTrue(motion.Step(ref pole,Vector3.right*11.48f,0,19.25));
            Assert.IsFalse(pole.planted);
            Assert.IsFalse(motion.Step(ref pole,Vector3.right*11.48f,0,22.24));
            Assert.IsTrue(motion.Step(ref pole,Vector3.right*11.48f,0,22.25));
        }

        [Test]
        public void DuelWithdrawsBothDirectionsWithoutPenalizingOtherMembers()
        {
            var group=new MMORealmGroup {members=new(){"caster","opponent","ally"}};
            MMORealmGroups.State.groups.Add(group);
            var duel=new MMODuelSessionSnapshot {duelId="totem-test",challengerCharacterId="caster",challengedCharacterId="opponent"};
            var prior=MMOPlayerInteractionState.CreateNetworkSnapshotJson();
            try
            {
                foreach(var state in new[]{MMODuelSessionStatus.Pending,MMODuelSessionStatus.Countdown,
                    MMODuelSessionStatus.Active,MMODuelSessionStatus.Won})
                {
                    duel.status=state;
                    duel.revision++;
                    MMOPlayerInteractionState.Upsert(duel);
                    bool allowed=state is MMODuelSessionStatus.Pending or MMODuelSessionStatus.Won;
                    Assert.AreEqual(allowed,MMORealmActor.GrantsPartyTotems("caster","opponent"));
                    Assert.AreEqual(allowed,MMORealmActor.GrantsPartyTotems("opponent","caster"));
                    Assert.IsTrue(MMORealmActor.GrantsPartyTotems("caster","ally"));
                    Assert.IsFalse(MMORealmActor.GrantsPartyTotems("caster","outsider"));
                }
            }
            finally
            {
                MMORealmGroups.State.groups.Remove(group);
                MMOPlayerInteractionState.ApplyNetworkSnapshotJson(prior);
            }
        }

        [Test]
        public void TrainerAndResourcesUseSeparateArt()
        {
            var catalog=Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var offers=Resources.Load<MMOTrainerOfferCatalog>("RPGClone/Starter_Trainer_Offer_Catalog");
            var icons=new System.Collections.Generic.HashSet<Sprite>();
            foreach(var animal in Totem.All)
            {
                var ability=catalog.FindAbility(animal.Id);
                var entry=offers.Offers.Single(o=>o.Ability==ability);
                Assert.AreEqual(MMOPlayableClass.Shaman,entry.RequiredClass);
                Assert.AreEqual(animal.Level,entry.RequiredLevel);
                Assert.AreEqual(MMOSpecialization.EarthsShattering,MMOAbilitySpecializations.ForAbility(entry.RequiredClass,ability));
                Assert.AreEqual(MMOAbilityTargetType.Self,ability.TargetType);
                Assert.IsTrue(MMOSessionCombatAuthority.RequiresHostResolution(ability));
                Assert.AreEqual(0,ability.CastTimeSeconds);
                Assert.AreEqual(animal.Mana,ability.CalculateManaCost(null));
                icons.Add(ability.Icon);
                foreach(var form in new[]{"Spirit","Planted"}) icons.Add(Resources.Load<Sprite>("Totems/"+animal.Beast+form));
                var mesh=Resources.Load<GameObject>("Totems/"+animal.Beast).GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.AreEqual(1,mesh.bounds.size.y,.001);
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1));
            }
            Assert.AreEqual(12,icons.Count);
            Assert.IsFalse(icons.Contains(null));
        }

        [Test]
        public void OpenCharacterSheetTracksSpiritPlantedAndRemovedBonuses()
        {
            const BindingFlags methods = BindingFlags.Instance | BindingFlags.NonPublic;
            var actor = new GameObject("Totem recipient");
            var window = Object.Instantiate(Resources.Load<GameObject>("RPGClone/UI/Windows/CharacterWindow"));
            var shield = ScriptableObject.CreateInstance<MMOItemDefinition>();
            try
            {
                actor.AddComponent<MMOCharacterCustomization>().Configure(MMOPlayableRace.Orc, MMOPlayableClass.Shaman);
                var identity = actor.AddComponent<MMOCharacterIdentity>();
                var stats = new MMOCharacterStats();
                stats.Configure(10, 18, 10, 10, 10, 100, 0, 0, 1, 2, 2, 3);
                identity.Configure("Test", 10, null, Color.white, MMOEntityFaction.Player, true, stats, 240, 315);
                var equipment = actor.AddComponent<MMOCharacterEquipment>();
                window.SetActive(true);
                var panel = window.AddComponent<MMOCharacterPanelPresenter>();
                panel.Configure(identity, equipment);
                var frame = window.GetComponent<MMOStandardWindow>();
                typeof(MMOCharacterPanelPresenter).GetMethod("StyleCharacter", methods).Invoke(panel,
                    new object[] { frame.ContentRoot, frame.FindRect("Paper Doll") });
                Text attributes = frame.FindText("Base Stats Values"), combat = frame.FindText("Combat Stats Values");
                string Row(Text values, string label)
                {
                    var names = frame.FindText(values.name.Replace("Values", "Labels")).text.Split('\n');
                    return values.text.Split('\n')[System.Array.IndexOf(names, label)];
                }
                // The controller can arrive with the first party blessing, after the panel opens.
                var buffs = actor.AddComponent<MMOCharacterBuffController>();
                void Apply(int self, int party)
                {
                    typeof(MMOCharacterBuffController).GetMethod("SetTotems", methods).Invoke(buffs,
                        new object[] { MMOCharacterBuffController.CombineTotems(self, party) });
                    typeof(MMOCharacterPanelPresenter).GetMethod("LateUpdate", methods).Invoke(panel, null);
                }
                Apply(4, 0);
                StringAssert.StartsWith("5 ", Row(combat, "Thorns"));
                Apply(15, 0);
                StringAssert.StartsWith("160 ", Row(attributes, "Armor"));
                StringAssert.Contains("(+40)", Row(attributes, "Armor"));
                StringAssert.Contains("(+5)", Row(attributes, "Mana per 5 s"));
                StringAssert.StartsWith("105% ", Row(attributes, "Move speed"));
                Assert.AreEqual("100%", Row(combat, "Cast speed"));
                Apply(0, 15);
                StringAssert.StartsWith("200 ", Row(attributes, "Armor"));
                StringAssert.Contains("(+80)", Row(attributes, "Armor"));
                Assert.AreEqual("0", Row(attributes, "Shield block"));
                Assert.AreEqual("100%", Row(attributes, "Move speed"));
                StringAssert.StartsWith("23 ", Row(attributes, "Strength"));
                StringAssert.StartsWith("15 ", Row(attributes, "Intellect"));
                StringAssert.StartsWith("3 ", Row(combat, "Thorns"));
                foreach (var label in new[] { "Attack speed", "Cast speed" })
                {
                    StringAssert.StartsWith("105% ", Row(combat, label));
                    StringAssert.Contains("(+5%)", Row(combat, label));
                }
                shield.ConfigureShield("shield", "Shield", "", MMOItemQuality.Common, 37, 6, null, 0);
                Assert.IsTrue(equipment.TryEquip(shield));
                Apply(0, 15);
                StringAssert.StartsWith("12 ", Row(attributes, "Shield block"));
                StringAssert.Contains("(+6)", Row(attributes, "Shield block"));
                foreach (var text in new[] { attributes, combat, frame.FindText("Base Stats Labels"), frame.FindText("Combat Stats Labels") })
                {
                    Assert.AreEqual(10, text.text.Split('\n').Length);
                    Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height, text.name);
                    Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width, text.name);
                }
                Apply(0, 0);
                Assert.AreEqual("6", Row(attributes, "Shield block"));
                Assert.AreEqual("0", Row(combat, "Thorns"));
                Assert.AreEqual("0", Row(attributes, "Mana per 5 s"));
                StringAssert.DoesNotContain("(+", attributes.text + combat.text);
            }
            finally
            {
                Object.DestroyImmediate(window);
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(shield);
            }
        }

        [Test]
        public void BothBuffSetsReplaceCleanlyAndNeverPrintMana()
        {
            var obj=new GameObject();
            try
            {
                var id=obj.AddComponent<MMOCharacterIdentity>();
                id.Configure("Test",10,null,Color.white,MMOEntityFaction.Player,true,new MMOCharacterStats(),240,315);
                var buffs=obj.AddComponent<MMOCharacterBuffController>();
                var apply=typeof(MMOCharacterBuffController).GetMethod("SetTotems",BindingFlags.Instance|BindingFlags.NonPublic);
                void Set(int self,int party)=>apply.Invoke(buffs,new object[]{MMOCharacterBuffController.CombineTotems(self,party)});
                var s=id.Stats;
                int armor=s.Armor,str=s.Strength,intel=s.Intellect;
                id.Mana.SetCurrent(34);
                Set(15,0);
                Assert.AreEqual(armor+40,s.Armor);
                Assert.AreEqual(5,s.ManaPerFive);
                Assert.AreEqual(5,buffs.MeleeRetaliationDamage);
                Assert.AreEqual(1.05f,s.MovementSpeedMultiplier,.001);
                Assert.AreEqual(4,buffs.ActiveBuffs.Count);
                Set(15,15);
                Assert.AreEqual(4,buffs.ActiveBuffs.Count);
                Assert.AreEqual(armor+80,s.Armor);
                Assert.AreEqual(intel+5,s.Intellect);
                Assert.AreEqual(390,id.Mana.MaxValue);
                Assert.AreEqual(34,id.Mana.CurrentValue);
                Assert.AreEqual(str+5,s.Strength);
                Assert.AreEqual(3,buffs.MeleeRetaliationDamage);
                Assert.AreEqual(5,s.ManaPerFive);
                Assert.AreEqual(1,s.MovementSpeedMultiplier);
                Assert.AreEqual(1.05f,s.CastSpeedMultiplier,.001);
                Assert.AreEqual(1.05f,s.AttackSpeedMultiplier,.001);
                foreach(var animal in Totem.All)
                {
                    var buff=buffs.FindBuff(animal.Id);
                    Assert.AreEqual(animal.Planted,buff.Description);
                    Assert.AreEqual(0,buff.DurationSeconds);
                    Assert.IsTrue(buff.Icon);
                }
                Set(0,0);
                Assert.IsEmpty(buffs.ActiveBuffs);
                Assert.AreEqual(315,id.Mana.MaxValue);
                Assert.AreEqual(armor,s.Armor);
                Assert.AreEqual(0,s.ManaPerFive);
                Assert.AreEqual(0,buffs.MeleeRetaliationDamage);
            }
            finally {Object.DestroyImmediate(obj);}
        }
    }
}
