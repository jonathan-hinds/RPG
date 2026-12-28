using NUnit.Framework;
using RPGClone.CharacterSelection;
using RPGClone.Combat;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.UI;
using System.Reflection;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public sealed class MMOCharacterStatisticsTests
    {
        private GameObject player;
        private MMOCombatant combatant;
        private MMOCurrencyWallet wallet;

        [SetUp]
        public void SetUp()
        {
            player = new GameObject("Statistics owner");
            combatant = player.AddComponent<MMOCombatant>();
            wallet = player.AddComponent<MMOCurrencyWallet>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(player);

        [Test]
        public void LegacyAdmissionAndRepeatedCheckpointsPreserveOnlyConnectedTimeAndGrossReceipts()
        {
            var admission = JsonUtility.FromJson<MMORealmAdmission>(
                "{\"characterData\":{\"characterId\":\"one\",\"copper\":100}}");
            var data = admission.characterData;
            wallet.SetCopper(data.copper);
            var tracker = new MMOStatisticsTracker(data.statistics, combatant, wallet, 10);
            Assert.IsTrue(wallet.TrySpendCopper(80));
            wallet.AddCopper(40);
            wallet.SetCopper(60);
            Assert.AreEqual(140, tracker.Capture(12).accumulatedCopper);
            Assert.AreEqual(2, tracker.Capture(12).playedSeconds);
            tracker.Stop(15.5);
            data.statistics = tracker.Capture(35);
            data.copper = wallet.Copper;
            var restored = JsonUtility.FromJson<MMORealmAdmission>(JsonUtility.ToJson(admission)).characterData;
            Assert.AreEqual("one", restored.characterId);
            Assert.AreEqual(60, restored.copper);
            var next = new MMOStatisticsTracker(restored.statistics, combatant, wallet, 1000);
            wallet.AddCopper(10);
            var totals = next.Capture(1002.5);
            Assert.AreEqual(8, totals.playedSeconds);
            Assert.AreEqual(150, totals.accumulatedCopper);
            Assert.AreEqual(140, tracker.Capture(1003).accumulatedCopper);
            Assert.AreEqual("300000g 2s 1c", MMOCurrencyWallet.FormatCopper(3000000201L));
        }

        [Test]
        public void CountsOutgoingHitsAndRealDeathsOnly()
        {
            var tracker = new MMOStatisticsTracker(default, combatant, wallet, 0);
            var enemy = new GameObject("Target").AddComponent<MMOCombatant>();
            try
            {
                enemy.ApplyResolvedDamage(combatant, null, 30, true, false);
                enemy.ApplyResolvedDamage(combatant, null, 12, false, false);
                combatant.ApplyResolvedDamage(null, null, 1000, false, false);
                combatant.ApplyResolvedDamage(null, null, 1000, false, false);
                var totals = tracker.Capture(1);
                Assert.AreEqual(42, totals.damageDealt);
                Assert.AreEqual(30, totals.highestHit);
                Assert.AreEqual(1, totals.deaths);
                Assert.AreEqual(0, totals.kills);
            }
            finally { Object.DestroyImmediate(enemy.gameObject); }
        }

        [Test]
        public void ClosedAndUnchangedPagesStaySilentAndBurstsCoalesce()
        {
            var tracker = new MMOStatisticsTracker(default, combatant, wallet, 0);
            tracker.RecordKill(false);
            Assert.IsFalse(tracker.TryPublish(1, out _));
            tracker.SetVisible(true);
            Assert.IsTrue(tracker.TryPublish(2, out var first));
            Assert.AreEqual(1, first.kills);
            Assert.IsFalse(tracker.TryPublish(60, out _));
            tracker.RecordKill(true);
            tracker.StartDuel();
            tracker.WinDuel();
            tracker.StartDuel();
            Assert.IsTrue(tracker.TryPublish(61, out var update));
            Assert.AreEqual(2, update.kills);
            Assert.AreEqual(1, update.killingBlows);
            Assert.AreEqual(2, update.duels);
            Assert.AreEqual(1, update.duelsWon);
            Assert.IsFalse(tracker.TryPublish(62, out _));
            tracker.SetVisible(false);
            wallet.AddCopper(500);
            Assert.IsFalse(tracker.TryPublish(63, out _));
            tracker.SetVisible(true);
            Assert.IsTrue(tracker.TryPublish(64, out var last));
            Assert.AreEqual(500, last.accumulatedCopper);
            Assert.AreEqual(64, last.playedSeconds);
        }

        [Test]
        public void PageDisplaysGroupedRowsWithinTheStandardWindow()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var window = MMOUiFactory.CreateRect("Character window", player.transform);
            window.sizeDelta = MMOStandardWindow.WindowSize;
            var type = typeof(MMOCharacterPanelPresenter).Assembly.GetType("RPGClone.UI.MMOStatisticsPage", true);
            var page = System.Activator.CreateInstance(type, flags, null, new object[] { window }, null);
            var root = window.Find("Statistics") as RectTransform;
            root.gameObject.SetActive(true);
            var totals = new MMOCharacterStatistics { playedSeconds = 93784, kills = 813, duels = 9, duelsWon = 2,
                accumulatedCopper = 3000000201L, damageDealt = 404200, highestHit = 380, deaths = 7 };
            type.GetMethod("Receive", flags).Invoke(page, new object[] { totals });
            type.GetMethod("Tick", flags).Invoke(page, new object[] { combatant.Identity });
            string Value(string path) => root.Find(path + "/Value").GetComponent<Text>().text;
            StringAssert.StartsWith("1d 2h 3m ", Value("ADVENTURE/Time played"));
            Assert.AreEqual("300000g 2s 1c", Value("WEALTH/Money accumulated"));
            Assert.AreEqual("380", Value("COMBAT/Highest single hit"));
            Assert.AreEqual("2", Value("DUELS/Duels won"));
            foreach (RectTransform child in root)
            {
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, child);
                Assert.LessOrEqual(bounds.max.y, root.rect.yMax + 1);
                Assert.GreaterOrEqual(bounds.min.y, root.rect.yMin - 1);
            }
        }

        [Test]
        public void SmallOwnerPayloadRoundTripsWithoutGrowingTheSharedSnapshot()
        {
            var data = new MMOCharacterStatistics { playedSeconds = 125.5, damageDealt = 3000000000L,
                accumulatedCopper = 4000000000L, kills = 80, killingBlows = 51, deaths = 9,
                highestHit = 302, duels = 20, duelsWon = 12 };
            using var writer = new FastBufferWriter(FastBufferWriter.GetWriteSize<MMOCharacterStatistics>(), Allocator.Temp);
            writer.WriteValueSafe(data);
            Assert.AreEqual(48, writer.Length);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadValueSafe(out MMOCharacterStatistics result);
            Assert.AreEqual(data, result);
            var shared = new MMOSessionParticipantSnapshot { characterData = new MMOCharacterSaveData() };
            StringAssert.DoesNotContain("statistics", JsonUtility.ToJson(shared));
        }
    }
}
