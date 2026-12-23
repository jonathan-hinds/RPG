using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RPGClone.Multiplayer;
using RPGClone.Player;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public class MMOMovementNetworkTests
    {
        [Test]
        public void ChargeFollowsServerPathAcrossDroppedSamplesThenReleasesMotor()
        {
            var playback = new MMOChargePlayback();
            var face = Quaternion.identity;
            Vector3 last = default;
            for (int tick = 0; tick < 25; tick++)
            {
                if (tick <= 20 && tick != 6 && tick != 12)
                    playback.Receive(last, face, Vector3.forward * tick * .9f, face, tick * .05f);
                if (tick == 21) playback.Receive(last, face, Vector3.forward * 18, face, -1);
                for (int i = 0; i < 3 && playback.Active; i++)
                {
                    playback.Advance(1f / 60f, out var position, out _);
                    if (tick >= 3 && tick < 20) Assert.That(position.z - last.z, Is.EqualTo(.3f).Within(.001f));
                    last = position;
                }
            }
            Assert.False(playback.Active);
            Assert.AreEqual(18f, last.z);
            playback.Receive(last, face, last, face, 0);
            playback.Advance(1f, out _, out _);
            Assert.False(playback.Active);
        }

        [Test]
        public void ChargeDropsWalkingCorrectionsAndInflightSamples()
        {
            var sync = new MMOMovementReconciliation();
            sync.Record(1, Vector3.zero);
            sync.Record(2, Vector3.zero);
            sync.Acknowledge(1, Vector3.back, Vector3.zero, out _);
            sync.ResetPrediction();
            Assert.False(sync.Acknowledge(2, Vector3.forward * 15, Vector3.zero, out _));
            Assert.AreEqual(Vector3.zero, sync.Step(.1f));
        }

        [TestCase(3)]
        [TestCase(8)]
        [TestCase(21)]
        public void LateMessagesDoNotRewindMotion(int lag)
        {
            var sync = new MMOMovementReconciliation();
            Vector3 Position(uint i) => new Vector3(0, Mathf.Sin(i * .2f), i * .05f * 7.25f);
            for (uint i = 1; i < 200; i++)
            {
                sync.Record(i, Position(i));
                if (i <= lag || i % 5 == 0) continue;
                uint ack = i - (uint)lag;
                Assert.IsFalse(sync.Acknowledge(ack, Position(ack), Position(i), out _));
                Assert.IsFalse(sync.Acknowledge(ack - 1, Vector3.back * 20, Position(i), out _));
                Assert.AreEqual(Vector3.zero, sync.Step(.05f));
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void CorrectionsAreBoundedAndConvergeWithoutStacking(int fps)
        {
            var sync = new MMOMovementReconciliation();
            Vector3 position = Vector3.zero;
            var target = Vector3.back;
            for (uint i = 1; i <= fps * 2; i++)
            {
                sync.Record(i, position);
                if (i > 6)
                    Assert.IsFalse(sync.Acknowledge(i - 6, target, position, out _));
                var step = sync.Step(1f / fps);
                Assert.LessOrEqual(step.magnitude, 2.001f / fps);
                position += step;
                Assert.GreaterOrEqual(position.z, -1.001f);
            }
            Assert.Less(Vector3.Distance(position, target), .03f);
        }

        [Test]
        public void WarpClearsPendingAndPreWarpHistory()
        {
            var sync = new MMOMovementReconciliation();
            sync.Record(1, Vector3.zero);
            sync.Record(2, Vector3.zero);
            Assert.IsTrue(sync.Acknowledge(1, Vector3.up * 15, Vector3.zero, out var warp));
            Assert.AreEqual(Vector3.up * 15, warp);
            Assert.IsFalse(sync.Acknowledge(2, warp, warp, out _));
            Assert.AreEqual(Vector3.zero, sync.Step(.1f));
        }

        [Test]
        public void EnemyTrafficIsBoundedAndCoversAllSpawnsEvenInACrowd()
        {
            var budget = new MMOEnemyReplicationBudget();
            var seen = new HashSet<int>();
            for (int start = 0; start < 670; start += MMOEnemyReplicationBudget.BackgroundCount)
            {
                budget.Begin();
                for (int i = 0; i < 670; i++)
                    budget.Consider(i, (669 - i) * (669 - i), i == 0);
                var sent = budget.Select(670, start);
                Assert.LessOrEqual(sent.Count, 56);
                Assert.AreEqual(sent.Count, sent.Distinct().Count());
                CollectionAssert.Contains(sent, 0);
                CollectionAssert.Contains(sent, 669);
                seen.UnionWith(sent);
            }
            Assert.AreEqual(670, seen.Count);
        }
    }
}
