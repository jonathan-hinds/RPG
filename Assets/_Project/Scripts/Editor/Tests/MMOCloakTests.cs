using System.Linq;
using NUnit.Framework;
using RPGClone.Inventory;
using RPGClone.Characters;
using RPGClone.Multiplayer;
using RPGClone.Player;
using RPGClone.Loot;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public class MMOCloakTests
    {
        static MMORealmContent Realm => Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
        static MMOItemDefinition[] Cloaks => Realm.items.Where(i => i && i.ItemId.StartsWith("cloak_")).ToArray();

        [Test]
        public void CloaksHaveOneSourceAndEarlyLevelStats()
        {
            var all = Cloaks;
            Assert.AreEqual(28, all.Length);
            Assert.AreEqual(26, all.Select(i => i.EquipmentVisual).Distinct().Count());
            var sewn = Crafting.MMOProfession.Tailoring.recipes.Select(r => r.output).Where(all.Contains).ToList();
            Assert.AreEqual(4, sewn.Count);
            var leather = Crafting.MMOProfession.Leatherworking.recipes.Select(r => r.output).Where(all.Contains).ToList();
            Assert.AreEqual(4, leather.Count);
            sewn.AddRange(leather);
            var choices = Realm.quests.SelectMany(q => q.Rewards.ChoiceItems).Where(all.Contains).ToList();
            Assert.AreEqual(8, choices.Count);
            var drops = AssetDatabase.FindAssets("t:MMOLootTable", new[]{"Assets/_Project/Configs/Loot"})
                .Select(g => AssetDatabase.LoadAssetAtPath<MMOLootTable>(AssetDatabase.GUIDToAssetPath(g)))
                .SelectMany(t => t.Entries).Where(e => e.DropChance > 0 && all.Contains(e.Item) && e.IncludesLevel(e.Item.RequiredLevel));
            CollectionAssert.AreEquivalent(all, choices.Concat(drops.Select(e => e.Item).Distinct()).Concat(sewn));
            foreach (var item in all)
            {
                Assert.AreSame(item, Realm.FindItem(item.ItemId));
                Assert.AreEqual(MMOEquipmentSlotType.Back, item.EquipmentSlot);
                Assert.That(item.RequiredLevel, Is.InRange(1, sewn.Contains(item) ? 12 : 10));
                Assert.IsTrue(item.Icon);
                foreach (var role in new[] { MMOPlayableClass.Shaman, MMOPlayableClass.Warrior, MMOPlayableClass.Mage })
                    Assert.IsTrue(MMOItemClassCompatibility.CanEquip(item, role));
                var b = item.StatBonuses;
                Assert.That(new[]{b.Strength,b.Agility,b.Stamina,b.Intellect,b.Spirit,b.BaseArmor,b.BaseAttackPower}
                    .Count(x => x != 0), Is.InRange(1,2));
            }
        }

        [Test]
        public void BackSlotAnimatesAndDoesNotMoveBareWeapons()
        {
            var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Player/Models/Idle.fbx"));
            try
            {
                var animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                    "Assets/Player/Animations/Controllers/CharacterTest_Layered.controller");
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.Update(0);
                var visuals = model.AddComponent<MMOPlayerEquipmentVisuals>();
                var blade = Realm.items.First(i => i && i.EquipmentVisual && i.EquipmentVisual.name == "EV_Recruits_Greatsword").EquipmentVisual;
                visuals.SetAttachmentPresentationOverride(MMOEquipmentAttachmentPresentationState.Stowed);
                foreach (var item in Cloaks)
                {
                    visuals.SetDirectVisualDefinitions(new[]{blade, item.EquipmentVisual});
                    var cloak = visuals.FindActiveEquipmentVisual(MMOEquipmentSlotType.Back).GetComponent<MMOCloak>();
                    Assert.AreEqual("cc_back.x", cloak.transform.parent.name);
                    var mesh = cloak.GetComponent<MeshFilter>().sharedMesh;
                    var before = mesh.vertices;
                    animator.Update(.17f);
                    cloak.ApplyPose();
                    Assert.That(mesh.bounds.size.magnitude, Is.InRange(.1f, 1f));
                    Assert.IsFalse(before.SequenceEqual(mesh.vertices), item.ItemId);
                    Assert.Greater(visuals.FindActiveEquipmentVisual(blade.EquipmentSlot).transform.localPosition.magnitude,.001f);
                }
                visuals.SetDirectVisualDefinitions(new[]{blade});
                Assert.IsNull(visuals.FindActiveEquipmentVisual(MMOEquipmentSlotType.Back));
                Assert.AreEqual(blade.LocalPosition, visuals.FindActiveEquipmentVisual(blade.EquipmentSlot).transform.localPosition);
            }
            finally { Object.DestroyImmediate(model); }
        }
    }
}

