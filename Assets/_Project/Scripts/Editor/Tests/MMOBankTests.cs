using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.UI;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.Linq;

namespace RPGClone.EditorTests
{
    public sealed class MMOBankTests
    {
        private GameObject player;
        private MMOInventoryContainer pack;
        private MMOCurrencyWallet wallet;
        private MMOBank bank;
        private MMORealmContent catalog;
        private MMOItemDefinition dust, bag;

        [SetUp]
        public void Setup()
        {
            player = new GameObject("Bank customer");
            pack = player.AddComponent<MMOInventoryContainer>();
            wallet = player.AddComponent<MMOCurrencyWallet>();
            catalog = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            dust = catalog.FindItem("glimmer_dust");
            bag = catalog.FindItem("brown_leather_satchel");
            bank = new MMOBank(null, catalog.FindItem);
        }

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(player);

        private bool Move(string kind, int index, int other = -1, MMOItemDefinition item = null, int count = 1) =>
            bank.TryApply(new MMORealmCommand { kind = "bank." + kind, index = index, otherIndex = other,
                id = item ? item.ItemId : null, stackCount = count, bankRevision = bank.Revision, flag = kind == "unlock" },
                pack, wallet, out _);

        [Test]
        public void SaleRequiresFundsAndCannotReplay()
        {
            Assert.AreEqual(24, bank.Slots.Count);
            Assert.IsFalse(Move("unlock", 0));
            wallet.SetCopper(3000000);
            Assert.IsFalse(Move("unlock", 1));
            for (int i = 0; i < 6; i++) Assert.IsTrue(Move("unlock", i));
            Assert.IsFalse(Move("unlock", 6));
            Assert.AreEqual(1139000, wallet.Copper);
            Assert.IsFalse(Move("unlock", 0));
        }

        [Test]
        public void OccupiedBagCannotDisappearAndBankSurvivesSave()
        {
            wallet.SetCopper(1000);
            pack.SetSlot(0, bag, 1);
            Assert.IsFalse(Move("equip", 0, 0, bag));
            Assert.IsTrue(Move("unlock", 0));
            Assert.IsTrue(Move("equip", 0, 0, bag));
            Assert.AreEqual(32, bank.Slots.Count);
            var item = catalog.items.First(i => i.IsEquipment && i.EquipmentSlot == MMOEquipmentSlotType.Chest)
                .AsVendorPurchase().WithEnchant(MMOProfession.Enchanting.Find("chest_strength"));
            pack.SetSlot(0, item, 1);
            Assert.IsTrue(Move("deposit", 0, 31, item));
            Assert.IsFalse(Move("remove", 0, -1, bag));
            bank = new MMOBank(JsonUtility.FromJson<MMOBankData>(JsonUtility.ToJson(bank.Capture())), catalog.FindItem);
            Assert.AreSame(item, bank.Slots[31].Item);
            Assert.IsTrue(Move("move", 31, 17, item));
            Assert.IsTrue(Move("remove", 0, -1, bag));
            Assert.AreEqual(24, bank.Slots.Count);
            Assert.IsTrue(Move("withdraw", 17, -1, item));
            Assert.AreEqual(1, pack.CountItem(bag));
            Assert.AreEqual(1, pack.CountItem(item));
        }

        [Test]
        public void FullBankRollsBackPartialMerges()
        {
            var data = new MMOBankData();
            for (int i = 0; i < 24; i++) data.items.Add(new() { slotIndex = i, itemId = dust.ItemId,
                quantity = dust.MaxStackSize - (i == 0 ? 1 : 0) });
            bank = new MMOBank(data, catalog.FindItem);
            pack.SetSlot(0, dust, 2);
            Assert.IsFalse(Move("deposit", 0, -1, dust, 2));
            Assert.AreEqual(dust.MaxStackSize - 1, bank.Slots[0].Quantity);
            Assert.AreEqual(2, pack.CountItem(dust));
            Assert.IsFalse(Move("deposit", 0, -1, dust, 1));
            Assert.IsTrue(Move("deposit", 0, 0, dust, 2));
            Assert.AreEqual(1, pack.CountItem(dust));
            Assert.IsFalse(bank.TryApply(new MMORealmCommand { kind = "bank.withdraw", index = 0, otherIndex = -1,
                stackCount = dust.MaxStackSize, id = dust.ItemId, bankRevision = 0 }, pack, wallet, out _));
        }

        [Test]
        public void FullBackpackRejectsWithdrawal()
        {
            pack.SetSlot(0, dust, 3);
            Assert.IsTrue(Move("deposit", 0, -1, dust, 3));
            for (int i = 0; i < pack.Slots.Count; i++) pack.SetSlot(i, bag, 1);
            Assert.IsFalse(Move("withdraw", 0, -1, dust, 3));
            Assert.AreEqual(3, bank.Slots[0].Quantity);
            Assert.AreEqual(0, pack.CountItem(dust));
        }

        [Test]
        public void ChargeStartsCooldownOnReplica()
        {
            var ability = catalog.FindAbility("warrior_charge");
            var system = player.AddComponent<MMOAbilitySystem>();
            system.PlayReplicatedChargeStarted(ability, null);
            Assert.Greater(system.GetCooldownRemaining(ability), 14);
            Assert.AreEqual(5, ability.Effects[0].FlatAmount);
            Assert.AreEqual(.175f, ability.Effects[0].Coefficient);
        }

        [Test]
        public void TwoRowsPreserveProfessionBindingsAndUpdateItemCounts()
        {
            var root = new GameObject("Actions", typeof(RectTransform));
            root.transform.SetParent(player.transform);
            var bar = root.AddComponent<MMOActionBarPresenter>();
            var slots = Enumerable.Range(0, 24).Select(i => new MMOActionBarSlot
                { key = UnityEngine.InputSystem.Key.Digit1 }).ToArray();
            slots[0].SetItem(dust);
            slots[12].SetProfession(MMOProfession.Enchanting, true);
            pack.SetSlot(0, dust, 2);
            bar.Configure(player.AddComponent<MMOAbilitySystem>(), null, null, slots);
            typeof(MMOActionBarPresenter).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(bar, null);
            Assert.AreEqual(24, bar.Slots.Count);
            Assert.AreEqual(UnityEngine.InputSystem.Key.None, bar.Slots[12].key);
            Assert.IsTrue(bar.Slots[12].Disenchant);
            Assert.IsFalse(bar.Slots[12].IsEmpty);
            void Check(int n)
            {
                typeof(MMOActionBarPresenter).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(bar, null);
                var labels = root.transform.Find("Action Slot 1").GetComponentsInChildren<UnityEngine.UI.Text>(true);
                Assert.IsTrue(labels.Any(t => t.text == n.ToString()), string.Join(",", labels.Select(t => t.text)));
            }
            Check(2);
            pack.SetSlot(1, dust, 3);
            Check(5);
            pack.TryRemoveItem(dust, 5);
            Check(0);
        }

        [Test]
        public void RedwaterServicesFitTheRegistryAndLeaveTheStepsClear()
        {
            const string path = "Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity";
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Physics.SyncTransforms();
                var clerk = MMOPatrolWorld.RedwaterBankerLocation;
                Assert.IsTrue(Physics.Raycast(clerk + Vector3.up * .2f, Vector3.down, out var floor, .25f));
                StringAssert.Contains("Registry Walkable floor", floor.collider.name);
                Assert.AreEqual(floor.point.y, clerk.y, .005f);
                Assert.IsFalse(Physics.CheckCapsule(clerk + Vector3.up * .38f, clerk + Vector3.up * 1.64f,
                    .36f, ~0, QueryTriggerInteraction.Ignore));
                Assert.IsTrue(Physics.Raycast(clerk + Vector3.up, Vector3.left, out var desk, .8f));
                StringAssert.Contains("Registry desk", desk.collider.name);
                var customer = clerk + Vector3.left * 3;
                Assert.IsFalse(Physics.Linecast(customer + Vector3.up * 1.6f, clerk + Vector3.up * 1.55f));

                var post = MMOPatrolWorld.RedwaterMailboxLocation;
                var terrain = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Terrain>()).First();
                post.y = terrain.SampleHeight(post) + terrain.transform.position.y;
                var box = Resources.Load<GameObject>("RPGClone/Cinderpost").GetComponent<BoxCollider>();
                var rotation = Quaternion.Euler(0, 90, 0);
                Assert.IsFalse(Physics.CheckBox(post + rotation * box.center + Vector3.up * .02f,
                    box.size * .5f, rotation, ~0, QueryTriggerInteraction.Ignore));
                Assert.IsTrue(Physics.Raycast(post + Vector3.up * .1f, Vector3.forward, out var steps, 1.5f));
                StringAssert.Contains("Registry rear exit Approach step", steps.collider.name);
                Assert.Greater(steps.distance, box.size.x * .5f);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void BankerHasClearGround()
        {
            const string path = "Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity";
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Physics.SyncTransforms();
                var roots = scene.GetRootGameObjects();
                var terrain = roots.SelectMany(o => o.GetComponentsInChildren<Terrain>()).First();
                var spot = MMOPatrolWorld.OathfireBankerLocation;
                spot.y = terrain.SampleHeight(spot) + terrain.transform.position.y;
                Assert.IsEmpty(Physics.OverlapCapsule(spot + Vector3.up * .55f, spot + Vector3.up * 1.62f,
                    .37f, ~0, QueryTriggerInteraction.Ignore).Where(c => !(c is TerrainCollider)).Select(c => c.name));
                var enemies = roots.SelectMany(o => o.GetComponentsInChildren<Enemies.MMOEnemyController>(true)).ToList();
                Assert.IsNotEmpty(enemies);
                var missing = enemies.Where(o => !o.GetComponentInChildren<SkinnedMeshRenderer>(true) &&
                    !o.GetComponentsInChildren<MeshFilter>(true).Any(m => m.sharedMesh && m.GetComponent<MeshRenderer>()))
                    .Select(o => o.name).Distinct().Take(6).ToArray();
                Assert.IsEmpty(missing, "Missing corpse surfaces: " + string.Join(", ", missing));
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
