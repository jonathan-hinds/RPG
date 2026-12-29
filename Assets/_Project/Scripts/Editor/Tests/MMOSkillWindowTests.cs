using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.UI;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public class MMOSkillWindowTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void SkillPageReadsTheActualSkillListAndNeverTrainsAWeapon()
        {
            var player = new GameObject("Character");
            try
            {
                var weapons = player.AddComponent<MMOWeaponSkillController>();
                weapons.Identity.SetLevel(7);
                weapons.SetSkill(MMOWeaponType.TwoHandMace, 19);
                var jobs = player.AddComponent<MMOCrafting>();
                jobs.Restore(new() { new() { id = "herbalism", skill = 0 }, new() { id = "cooking", skill = 46 } });
                var window = MMOUiFactory.CreateRect("Sheet", player.transform);
                window.sizeDelta = MMOStandardWindow.WindowSize;
                var type = typeof(MMOCharacterPanelPresenter).Assembly.GetType("RPGClone.UI.MMOSkillsPage", true);
                var page = System.Activator.CreateInstance(type, Instance, null, new object[] { window }, null);
                void Open() => type.GetMethod("SetVisible", Instance).Invoke(page, new object[] { true, weapons.Identity });
                Open();
                string[] Labels() => window.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
                CollectionAssert.IsSubsetOf(new[] { "WEAPONS", "Two-Handed Mace", "19 / 35", "PROFESSIONS",
                    "Herbalism", "0 / 75", "SECONDARY SKILLS", "Cooking", "46 / 75" }, Labels());
                Assert.AreEqual(1, weapons.WeaponSkills.Count);
                var buttons = window.GetComponentsInChildren<Button>().Where(b => b.name.StartsWith("Unlearn ")).ToList();
                Assert.AreEqual(2, buttons.Count);
                weapons.Identity.SetLevel(8);
                weapons.SetSkill(MMOWeaponType.TwoHandMace, 20);
                jobs.Unlearn(MMOProfession.Herbalism, out _);
                Open();
                CollectionAssert.Contains(Labels(), "20 / 40");
                CollectionAssert.DoesNotContain(Labels(), "Herbalism");
            }
            finally { Object.DestroyImmediate(player); }
        }

        [TestCase("herbalism")]
        [TestCase("skinning")]
        public void GatherResultsAreRemoteLootAndCannotGrantItemsLocally(string profession)
        {
            var type = typeof(IMMOLootSource).Assembly.GetType("RPGClone.Loot.MMOGatherOffer", true);
            var data = JsonUtility.FromJson("{\"profession\":\"" + profession + "\",\"quantity\":1}", type);
            var source = (IMMOLootSource)data;
            Assert.IsInstanceOf<IMMORemoteLootSource>(data);
            Assert.AreEqual(MMOProfession.FindProfession(profession).displayName, source.DisplayName);
            var player = new GameObject("Bags");
            try
            {
                var bags = player.AddComponent<MMOInventoryContainer>();
                Assert.IsFalse(source.TryLootStackToInventory(0, bags));
                Assert.IsFalse(source.TryLootToInventory(bags));
                Assert.IsTrue(bags.Slots.All(slot => slot.IsEmpty));
            }
            finally { Object.DestroyImmediate(player); }
        }
    }
}
