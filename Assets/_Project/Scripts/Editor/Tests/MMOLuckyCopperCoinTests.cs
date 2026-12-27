#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using RPGClone.Inventory;
using RPGClone.CharacterSelection;
using RPGClone.Multiplayer;
using RPGClone.Vendors;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorTests
{
    public sealed class MMOLuckyCopperCoinTests
    {
        [Test]
        public void TestCoinIsRetiredWithoutChangingOtherSlotsOrEarnedExperience()
        {
            var content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            const string retired = MMOCharacterSaveData.RetiredTestCoin;
            Assert.IsNull(content.FindItem(retired));
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<MMOItemCatalog>(
                "Assets/_Project/Configs/Items/Starter_Item_Catalog.asset").FindById(retired));
            var save = new MMOCharacterSaveData { level = 7, currentExperience = 900, bank = new MMOBankData() };
            save.inventory.Add(new() { slotIndex = 1, itemId = retired, quantity = 20 });
            save.inventory.Add(new() { slotIndex = 3, itemId = "rock_salt", quantity = 4 });
            save.bank.items.Add(new() { itemId = retired, quantity = 1 });
            save.actionBarSlots.Add(new() { itemId = retired, bindingType = UI.MMOActionBarSlotBindingType.Item });
            save.RetireTestStock();
            save.RetireTestStock();
            Assert.AreEqual(3, save.inventory.Single().slotIndex);
            Assert.AreEqual(4, save.inventory.Single().quantity);
            Assert.IsEmpty(save.bank.items);
            Assert.AreEqual(UI.MMOActionBarSlotBindingType.Empty, save.actionBarSlots.Single().bindingType);
            Assert.AreEqual(7, save.level);
            Assert.AreEqual(900, save.currentExperience);
        }

        [Test]
        public void ConsumableUseRequest_DoesNotCarryClientAuthoredRewardAmount()
        {
            MMOConsumableUseRequest request = new()
            {
                requestId = "request",
                sessionId = "session",
                characterId = "character",
                itemId = "lucky_copper_coin"
            };

            MMOConsumableUseRequest clone = JsonUtility.FromJson<MMOConsumableUseRequest>(JsonUtility.ToJson(request));

            Assert.That(clone.requestId, Is.EqualTo(request.requestId));
            Assert.That(clone.sessionId, Is.EqualTo(request.sessionId));
            Assert.That(clone.characterId, Is.EqualTo(request.characterId));
            Assert.That(clone.itemId, Is.EqualTo(request.itemId));
            Assert.That(JsonUtility.ToJson(request), Does.Not.Contain("experience"));
        }

        [TestCase("Assets/Scenes/OrcishStarterValley.unity", 1)]
        [TestCase("Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity", 2)]
        public void GeneralMerchantsHaveNoFreeTestStock(string path, int count)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Assert.Greater(scene.rootCount, 0);
                var vendors = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MMOVendorNpc>(true))
                    .Where(v => v.VendorId is "quartermaster_grakka" or "rw_general").ToArray();
                Assert.AreEqual(count, vendors.Length);
                foreach (var vendor in vendors)
                {
                    Assert.IsNotEmpty(vendor.Stock);
                    Assert.IsTrue(vendor.Stock.All(row => row.IsValid && row.PriceCopper > 0 && row.Item.ExperienceRewardAmount == 0));
                }
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
#endif
