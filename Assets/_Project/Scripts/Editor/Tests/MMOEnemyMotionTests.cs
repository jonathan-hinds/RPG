using NUnit.Framework;
using RPGClone.Enemies;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMOEnemyMotionTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void ChaseKeepsPaceThenPlantsWithinFiftyMilliseconds(int fps)
        {
            MMOEnemyMotion motion = new();
            Vector3 p = Vector3.zero;
            Quaternion facing = Quaternion.identity;
            for (int n = 1; n <= 12; n++)
            {
                motion.Receive(p, facing, Vector3.forward * (.8f * n), facing, 8, .1f, .18f, false);
                for (int frame = 0; frame < fps / 10; frame++)
                {
                    float speed = motion.Advance(1f / fps, out p, out facing);
                    if (n > 1) Assert.That(speed, Is.EqualTo(8).Within(.001));
                }
            }
            Vector3 plant = Vector3.forward * 10.2f;
            Quaternion target = Quaternion.Euler(0, 90, 0);
            motion.Receive(p, facing, plant, target, 0, .1f, .18f, false);
            Assert.That(motion.Advance(.05f, out p, out facing), Is.Zero);
            Assert.That(p, Is.EqualTo(plant));
            Assert.That(Quaternion.Angle(facing, target), Is.LessThan(.1f));
            Assert.That(motion.Advance(.6f, out p, out _), Is.Zero);
            Assert.That(p, Is.EqualTo(plant));
        }

        [Test]
        public void LossBoundsPredictionAndRespawnClearsIt()
        {
            MMOEnemyMotion motion = new();
            Quaternion q = Quaternion.identity;
            motion.Receive(Vector3.zero, q, Vector3.right, q, 10, .1f, .18f, false);
            Assert.That(motion.Advance(.8f, out Vector3 p, out _), Is.Zero);
            Assert.That(p.x, Is.InRange(1f, 2.251f));
            motion.Receive(p, q, Vector3.back, q, 10, .1f, .18f, true);
            Assert.That(motion.Advance(.01f, out p, out _), Is.Zero);
            Assert.That(p, Is.EqualTo(Vector3.back));
        }

        [TestCase(1.65f, false)] // roam
        [TestCase(8.7f, true)]   // chase
        [TestCase(12.4f, false)] // leash return
        public void IrregularArrivalDoesNotChangeStrideOrPulseIdle(float speed, bool combat)
        {
            MMOEnemyMotion motion = new();
            Vector3 p = Vector3.zero;
            Quaternion q = Quaternion.identity;
            float senderTime = 0;
            // Three and four server frames per sample, with alternating transit delays.
            int[] ticks = { 3, 4, 3, 4, 4, 3 };
            int[] delays = { 0, 2, 0, 2, 0, 0 };
            const float frame = 1f / 60;
            for (int n = 0; n < 60; ++n)
            {
                int i = n % ticks.Length, next = (i + 1) % ticks.Length;
                float interval = ticks[i] / 30f;
                senderTime += interval;
                motion.Receive(p, q, Vector3.forward * (senderTime * speed), q, speed, interval, .18f, false, combat);
                int frames = 2 * ticks[next] + delays[next] - delays[i];
                for (int j = 0; j < frames; ++j)
                {
                    float z = p.z;
                    float gait = motion.Advance(frame, out p, out q);
                    Assert.That(gait, Is.EqualTo(speed).Within(.001));
                    Assert.That((p.z - z) / frame, Is.EqualTo(speed).Within(.005));
                }
            }
        }

        [Test]
        public void MissedWalkPacketKeepsStrideThenRealStopAndRenewedChaseTakeEffect()
        {
            MMOEnemyMotion motion = new();
            Quaternion q = Quaternion.identity;
            motion.Receive(Vector3.zero, q, Vector3.right * .15f, q, 1.5f, .1f, .18f, false, false);
            Assert.That(motion.Advance(.21f, out var p, out _), Is.EqualTo(1.5f));
            Assert.That(p.x, Is.EqualTo(.315f).Within(.001f));
            motion.Receive(p, q, Vector3.right * .45f, q, 1.5f, .2f, .18f, false, false);
            Assert.That(motion.Advance(.05f, out p, out _), Is.EqualTo(1.5f));
            Assert.That(p.x, Is.EqualTo(.39f).Within(.001f));
            motion.Receive(p, q, Vector3.right * .46f, q, 0f, .1f, .18f, false);
            Assert.That(motion.Advance(.05f, out p, out _), Is.Zero);
            Assert.That(p.x, Is.EqualTo(.46f));
            motion.Receive(p, q, p + Vector3.forward * .8f, q, 8f, .1f, .18f, false);
            Assert.That(motion.Advance(.016f, out p, out _), Is.EqualTo(8f));
            Assert.That(p.z, Is.GreaterThan(0));
        }

        [Test]
        public void SparseWalkDoesNotCompressSeveralMetresIntoOneUpdate()
        {
            MMOEnemyMotion motion = new();
            Quaternion q = Quaternion.identity;
            motion.Receive(Vector3.zero, q, Vector3.right * 3, q, 1.5f, 4.6f, .18f, false, false);
            Assert.That(motion.Advance(.1f, out var p, out _), Is.EqualTo(1.5f));
            Assert.That(p.x, Is.EqualTo(.15f).Within(.001f));
            Assert.That(motion.Advance(2, out p, out _), Is.Zero);
            Assert.That(p.x, Is.EqualTo(3));
        }

        [Test]
        public void BackgroundRefreshDoesNotPredictAcrossLongGap()
        {
            MMOEnemyMotion motion = new();
            Quaternion q = Quaternion.identity;
            motion.Receive(Vector3.zero, q, Vector3.left, q, 8, 4.6f, .18f, false);
            Assert.That(motion.Advance(.2f, out Vector3 p, out _), Is.Zero);
            Assert.That(p, Is.EqualTo(Vector3.left));
        }
    }
}
