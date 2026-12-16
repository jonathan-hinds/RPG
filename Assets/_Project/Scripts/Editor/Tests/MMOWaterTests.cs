using NUnit.Framework;
using RPGClone.Water;
using RPGClone.Player;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public class MMOWaterTests
    {
        [Test]
        public void DrowningUsesOnlyExpiredTimeAndStopsAtAir()
        {
            var breath = new MMOBreath();
            Assert.AreEqual(0, breath.Advance(true, 59.5f, 100));
            Assert.AreEqual(0, breath.Advance(true, 1, 100));
            Assert.AreEqual(40, breath.Advance(true, 1.5f, 100));
            Assert.AreEqual(0, breath.Advance(false, .2f, 100));
            Assert.AreEqual(2, breath.Seconds);
            Assert.AreEqual(0, breath.Advance(true, 2.9f, 100));
            Assert.AreEqual(0, breath.Advance(false, 10, 100));
            Assert.AreEqual(60, breath.Seconds);
        }

        [Test]
        public void SteeringUsesMousePitchOnlyWhenFacingCamera()
        {
            Vector3 Direction(bool look, bool rise, bool sink, float pitch) =>
                MMOPlayerMotor.SwimDirection(new MMOInputState(1,0,0,false,true,look,Vector2.zero,0,rise,sink),pitch);
            Assert.AreEqual(Vector3.forward, Direction(false,false,false,60));
            Assert.Less(Direction(true,false,false,60).y, -.8f);
            Assert.Greater(Direction(true,true,false,60).y, .6f);
            Assert.Less(Direction(true,false,true,-60).y, -.6f);
            Assert.AreEqual(1, Direction(true,true,false,60).magnitude, .001);
        }

        [Test]
        public void RotatedShoreStopsBeforeWater()
        {
            var go = new GameObject("Shore test");
            try
            {
                go.transform.SetPositionAndRotation(new Vector3(7,5,4),Quaternion.Euler(0,33,0));
                var body = go.AddComponent<MMOWaterBody>();
                body.halfSize = new Vector2(18,12);
                foreach (MMOWaterBody.Outline shape in System.Enum.GetValues(typeof(MMOWaterBody.Outline)))
                {
                    body.outline = shape;
                    for (int i=0;i<360;i+=10)
                    {
                        Vector3 p = body.Shore(go.transform.position+Quaternion.Euler(0,i,0)*Vector3.forward*40,go.transform.position);
                        Assert.Greater(body.Fraction(go.transform.InverseTransformPoint(p)),1);
                    }
                }
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
