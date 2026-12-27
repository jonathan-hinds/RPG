using System;
using System.Linq;
using NUnit.Framework;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMOMailTests
    {
        private GameObject player;
        private MMOInventoryContainer pack;
        private MMOCurrencyWallet wallet;
        private MMORealmContent catalog;
        private MMOItemDefinition dust;

        [SetUp] public void Setup()
        {
            player = new GameObject("Mail customer");
            pack = player.AddComponent<MMOInventoryContainer>();
            wallet = player.AddComponent<MMOCurrencyWallet>();
            wallet.SetCopper(500);
            catalog = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            dust = catalog.FindItem("glimmer_dust");
            pack.SetSlot(0, dust, 4);
        }

        [TearDown] public void Cleanup() => UnityEngine.Object.DestroyImmediate(player);

        [Test]
        public void RetiredTestStockCannotChargeCodOrBlockValidAttachments()
        {
            var letter = new MMOLetter { id = "test", cod = 20, stacks = new[] {
                new MMOMailStack { item = CharacterSelection.MMOCharacterSaveData.RetiredTestCoin, quantity = 10 },
                new MMOMailStack { item = dust.ItemId, quantity = 2 } } };
            var command = new MMORealmCommand { id = letter.id, index = -1, flag = true, quantity = 20 };
            Assert.Throws<InvalidOperationException>(() => MMORealmMail.Take(pack, wallet, letter, command, catalog));
            Assert.AreEqual(500, wallet.Copper);
            letter.cod = 0;
            Assert.AreEqual(-1, MMORealmMail.Take(pack, wallet, letter, command, catalog).index);
            Assert.AreEqual(6, pack.CountItem(dust));
            Assert.AreEqual(500, wallet.Copper);
        }

        private MMOMailStack At(int slot) => new()
        {
            slot = slot, item = pack.GetSlot(slot).Item.ItemId, quantity = pack.GetSlot(slot).Quantity
        };

        private MMOMailTransfer Send(int money, params MMOMailStack[] items) =>
            MMORealmMail.Send(pack, wallet, "alt-id", new MMORealmCommand
            {
                target = "Alt", letter = new MMOLetter { copper = money, subject = "Gift", stacks = items }
            });

        [Test] public void QuestMixedStaleDuplicateAndOverflowLoseNothing()
        {
            pack.SetSlot(1, catalog.items.First(i => i.ItemType == MMOItemType.Quest), 1);
            Assert.Throws<InvalidOperationException>(() => Send(0, At(0), At(1)));
            Assert.Throws<InvalidOperationException>(() => Send(0, At(0), At(0)));
            var stale = At(0);
            stale.quantity++;
            Assert.Throws<InvalidOperationException>(() => Send(0, stale));
            Assert.Throws<InvalidOperationException>(() => Send(int.MaxValue, At(0)));
            Assert.Throws<InvalidOperationException>(() => Send(-1, At(0)));
            Assert.AreEqual(500, wallet.Copper);
            Assert.AreEqual(4, pack.CountItem(dust));
        }

        [Test] public void RoundTripFullStacksMoneyAndProvenance()
        {
            var item = catalog.items.First(i => i.IsEquipment).AsVendorPurchase();
            pack.SetSlot(1, item, 1);
            var transfer = Send(100, At(0), At(1));
            Assert.AreEqual(340, wallet.Copper);
            Assert.IsTrue(pack.GetSlot(0).IsEmpty && pack.GetSlot(1).IsEmpty);
            var saved = JsonUtility.FromJson<MMOMailTransfer>(JsonUtility.ToJson(transfer));
            var msg = saved.parcel;
            msg.id = "parcel";
            MMORealmMail.Take(pack, wallet, msg, new MMORealmCommand { id = msg.id, index = -1 }, catalog);
            Assert.AreEqual(440, wallet.Copper);
            Assert.AreEqual(4, pack.CountItem(dust));
            Assert.AreEqual(1, pack.CountItem(item));
        }

        [Test] public void BulkClaimPreflightsAllStacksBeforeCodDebit()
        {
            var item = catalog.items.First(i => i.IsEquipment);
            for (int i = 0; i < pack.SlotCount - 1; i++) pack.SetSlot(i,item,1);
            var msg = new MMOLetter { id = "x", stacks = new[] { At(0), At(1) }, cod = 200 };
            var cmd = new MMORealmCommand { id = "x", index = -1, quantity = 200, flag = true };
            Assert.Throws<InvalidOperationException>(() => MMORealmMail.Take(pack,wallet,msg,cmd,catalog));
            Assert.AreEqual(500, wallet.Copper);
            Assert.IsTrue(pack.GetSlot(pack.SlotCount-1).IsEmpty);
            cmd.index = 0;
            cmd.flag = false;
            Assert.Throws<InvalidOperationException>(() => MMORealmMail.Take(pack,wallet,msg,cmd,catalog));
            cmd.flag = true;
            MMORealmMail.Take(pack,wallet,msg,cmd,catalog);
            Assert.AreEqual(300, wallet.Copper);
            Assert.AreEqual(pack.SlotCount, pack.CountItem(item));
        }

        [Test] public void DepartingActorRetiresOnlyCapturedTransfer()
        {
            var mail = new MMORealmMail();
            var transfer = Send(0, At(0));
            typeof(MMORealmMail).GetProperty(nameof(MMORealmMail.Pending)).SetValue(mail, transfer);
            mail.Saved(null, null, null);
            Assert.AreSame(transfer, mail.Pending);
            mail.Saved(null, transfer, null);
            Assert.IsNull(mail.Pending);
        }

        [Test] public void PrefabIsInRuntimeResourcesWithRendererTextureAndHitbox()
        {
            var box = Resources.Load<GameObject>("RPGClone/Cinderpost");
            Assert.IsNotNull(box.GetComponent<BoxCollider>());
            var renderer = box.GetComponentInChildren<MeshRenderer>();
            Assert.IsNotNull(renderer.sharedMaterial.mainTexture);
            Assert.Greater(renderer.bounds.size.y, 1f);
            Assert.Less(renderer.bounds.size.y, 2.2f);
        }
    }
}
