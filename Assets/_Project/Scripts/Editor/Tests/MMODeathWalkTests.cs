using System.Reflection;
using NUnit.Framework;
using RPGClone.CharacterSelection;
using RPGClone.Crafting;
using RPGClone.Multiplayer;
using RPGClone.World;
using RPGClone.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMODeathWalkTests
    {
        [TestCase(2050,450,"Oathfire")]
        [TestCase(1050,1130,"Redwater")]
        public void ReleaseKeepsBodyAndSelectsNearestSite(int x,int z,string name)
        {
            var point = new Vector3(x,30,z);
            var life = MMODeathWalk.Fallen(point,151);
            Assert.AreEqual(name,life.Graveyard.Name);
            Assert.IsFalse(life.TryChange("death.recover",0,point,out _));
            Assert.IsFalse(life.TryChange("death.healer",0,life.Graveyard.Healer,out _));
            Assert.IsTrue(life.TryChange("death.release",0,point,out var spawn));
            Assert.AreEqual(life.Graveyard.Arrival,spawn);
            Assert.AreEqual(point,life.corpse);
            Assert.AreEqual(151,life.yaw);
            Assert.IsTrue(life.CanTalk(spawn));
            Assert.IsFalse(life.TryChange("death.release",0,spawn,out _));
        }

        [Test]
        public void ReclaimUsesActualSpiritPositionAndRejectsStaleOrDistantRequests()
        {
            var point = new Vector3(1500,55,300);
            var life = MMODeathWalk.Fallen(point,0);
            life.TryChange("death.release",0,point,out var yard);
            life.revision = 34;
            Assert.IsFalse(life.TryChange("death.recover",34,yard,out _));
            Assert.IsFalse(life.TryChange("death.recover",34,point+Vector3.up*36,out _));
            Assert.IsFalse(life.TryChange("death.recover",31,point,out _));
            Assert.IsFalse(life.TryChange("death.healer",34,point,out _));
            var spot = point + Vector3.left*35;
            Assert.IsTrue(life.TryChange("death.recover",34,spot,out var alive));
            Assert.AreEqual(spot,alive);
            Assert.AreEqual(MMOLifePhase.Living,life.phase);
            Assert.AreEqual(Vector3.zero,life.corpse);
            Assert.IsFalse(life.TryChange("death.recover",34,point,out _));
        }

        [Test]
        public void OtherHealerDoesNotGiveFreeTravel()
        {
            var life = MMODeathWalk.Fallen(new Vector3(2030,50,400),0);
            life.TryChange("death.release",0,life.corpse,out var yard);
            Assert.IsTrue(life.TryChange("death.healer",0,MMODeathWalk.Redwater.Healer,out var revived));
            Assert.AreEqual(yard,revived);
            Assert.AreEqual(MMOLifePhase.Living,life.phase);
        }

        [TestCase(0,120)]
        [TestCase(41000,79)]
        [TestCase(120000,0)]
        [TestCase(360000,0)]
        public void CheckpointCountsOfflineTimeOnce(int elapsed,int remaining)
        {
            var saved = new MMORealmCharacterData { death = MMODeathWalk.Fallen(Vector3.right,15), deathSavedAt=10000 };
            var restored = JsonUtility.FromJson<MMORealmCharacterData>(JsonUtility.ToJson(saved));
            restored.death.Resume(restored.deathSavedAt,10000+elapsed);
            Assert.AreEqual(remaining,restored.death.secondsLeft);
            Assert.AreEqual(Vector3.right,restored.death.corpse);
        }

        [Test]
        public void ReliableStateAndLiveMovementCarrySameLifeRevision()
        {
            var state = new MMOActivitySnapshot { sequence=87,death=MMODeathWalk.Fallen(Vector3.forward,89) };
            state.death.TryChange("death.release",0,Vector3.forward,out _);
            state.death.revision=19;
            var roster = JsonUtility.FromJson<MMOActivitySnapshot>(JsonUtility.ToJson(state));
            Assert.AreEqual(MMOLifePhase.Spirit,roster.death.phase);
            Assert.AreEqual(Vector3.forward,roster.death.corpse);
            var pose = new MMOSessionParticipantRuntimeSnapshot { sessionId=new string('s',64),characterId=new string('c',64),
                lifeRevision=19, updatedUtcTicks=32, poseSequence=403 };
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
            var codec=typeof(MMONetcodeSharedSessionTransport);
            using var writer=(FastBufferWriter)codec.GetMethod("CreateParticipantRuntimeWriter",flags).Invoke(null,new object[]{pose});
            using var reader=new FastBufferReader(writer,Allocator.Temp);
            object[] args={reader,null};
            Assert.IsTrue((bool)codec.GetMethod("TryReadParticipantRuntime",flags).Invoke(null,args));
            Assert.AreEqual(roster.death.revision,((MMOSessionParticipantRuntimeSnapshot)args[1]).lifeRevision);
        }

        [Test]
        public void CorpseArrowTracksBearingAndBecomesUprightTombstoneWithinMinimap()
        {
            var root = new GameObject("Map projection", typeof(RectTransform));
            try
            {
                var map = root.AddComponent<MMOMapHudPresenter>();
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                void Set(string field, object value) => typeof(MMOMapHudPresenter).GetField(field,flags).SetValue(map,value);
                void Call(string method, params object[] args) => typeof(MMOMapHudPresenter).GetMethod(method,flags).Invoke(map,args);
                var player = MMOUiFactory.CreateRect("Viewer",root.transform);
                var mini = MMOUiFactory.CreateRect("Minimap",root.transform);
                var large = MMOUiFactory.CreateRect("Large",root.transform);
                var body = new Vector3(1450,5,1230);
                var marker = new MMOMapMarkerData("corpse","Your body","",body,0,MMOMapMarkerType.Corpse,Color.cyan,false);
                map.Configure(null,player,null);
                Set("minimapMarkerLayer",mini);
                Set("largeMapMarkerLayer",large);
                Call("AddMinimapMarker",marker);
                Call("AddLargeMapMarker",marker);
                var pin = (RectTransform)mini.GetChild(0);
                var worldPin = (RectTransform)large.GetChild(0);
                string Symbol(RectTransform rect)
                {
                    var glyph = rect.GetChild(0).GetComponent<UnityEngine.UI.Graphic>();
                    return glyph.GetType().GetField("shape",flags).GetValue(glyph).ToString();
                }
                player.rotation = Quaternion.Euler(0,135,0);
                foreach (var dir in new[]{Vector2.up,Vector2.right,Vector2.down,Vector2.left,new Vector2(-.6f,.8f)})
                {
                    player.position = body - new Vector3(dir.x*200,70,dir.y*200);
                    Call("UpdateMarkerPositions");
                    Assert.AreEqual("CorpseArrow",Symbol(pin));
                    Assert.Less(Vector2.Distance(dir * 85,pin.anchoredPosition),.01f);
                    Assert.Less(Vector2.Distance(dir,pin.up),.001f);
                    Assert.AreEqual("Tombstone",Symbol(worldPin));
                    Assert.AreEqual(Quaternion.identity,worldPin.localRotation);
                }
                var zoomButton = MMOUiFactory.CreateRect("Zoom",mini);
                zoomButton.sizeDelta = new Vector2(29,29);
                zoomButton.anchoredPosition = new Vector2(81,65.5f);
                Set("minimapButtons",new[]{zoomButton});
                player.position = body - new Vector3(180,0,120);
                Call("UpdateMarkerPositions");
                Assert.Greater(Vector2.Distance(pin.anchoredPosition,zoomButton.anchoredPosition),32);
                Assert.Less(Vector2.Distance(new Vector2(180,120).normalized,pin.up),.001f);

                player.position = body - new Vector3(36,120,0);
                Set("minimapZoom",36f);
                Call("UpdateMarkerPositions");
                Assert.AreEqual("CorpseArrow",Symbol(pin));
                Set("minimapZoom",72f);
                Call("UpdateMarkerPositions");
                Assert.AreEqual("Tombstone",Symbol(pin));
                Assert.AreEqual(Quaternion.identity,pin.localRotation);
                Assert.AreEqual(new Vector2(47.5f,0),pin.anchoredPosition);
                player.position = body;
                Call("UpdateMarkerPositions");
                Assert.AreEqual(Vector2.zero,pin.anchoredPosition);
                Assert.AreEqual("Tombstone",Symbol(pin));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void CopiedBodyHasPlayerCompatibleDeathAnimationAndIndependentBones()
        {
            var actor = Object.Instantiate(Resources.Load<GameObject>("RPGClone/HighlandWalker"));
            GameObject body = null;
            try
            {
                var life = MMODeathWalk.Fallen(new Vector3(2,5,8), 45);
                body = MMODeathPresentation.CreateBody(actor.transform, life, out var rig);
                // Editor sampling alone would also succeed without this required component.
                var animator = rig.GetComponent<Animator>();
                Assert.IsNotNull(animator);
                Assert.IsNull(animator.runtimeAnimatorController);
                Assert.IsFalse(animator.applyRootMotion);
                Assert.AreEqual(AnimatorCullingMode.AlwaysAnimate, animator.cullingMode);
                const string path = "root/root.x/spine_01.x/spine_02.x/neck.x/head.x";
                var head = rig.Find(path);
                var original = actor.GetComponentInChildren<Animator>().transform.Find(path);
                var initial = original.position;
                var clip = MMOGraveyardArt.Load().death;
                clip.SampleAnimation(rig.gameObject, 0);
                var standing = head.position;
                clip.SampleAnimation(rig.gameObject, clip.length * .5f);
                var middle = head.position;
                clip.SampleAnimation(rig.gameObject, clip.length);
                Assert.Greater(Vector3.Distance(standing, middle), .1f);
                Assert.Greater(standing.y - head.position.y, .5f);
                Assert.AreEqual(life.corpse, body.transform.position);
                Assert.AreEqual(initial, original.position);
            }
            finally
            {
                if (body) Object.DestroyImmediate(body);
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void ArtAndHealerAreReachableFromBuildResources()
        {
            var art = MMOGraveyardArt.Load();
            Assert.AreEqual("CharacterTest_Death",art.death.name);
            Assert.IsFalse(art.death.isLooping);
            Assert.IsTrue(art.stone.GetTexture("_Bake"));
            Assert.IsTrue(art.stone.GetTexture("_Paint"));
            foreach(var mesh in new[]{art.spire,art.arch,art.tablet,art.rail,art.pillar})
            {
                Assert.Greater(mesh.vertexCount,100);
                Assert.AreEqual(mesh.vertexCount,mesh.uv.Length,mesh.name);
                Assert.AreEqual(mesh.vertexCount,mesh.uv2.Length,mesh.name);
            }
            foreach(var shader in new[]{art.spirit,art.stone.shader,art.veil.shader})
                Assert.IsTrue(shader && shader.isSupported);
            var content=Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            foreach(var suffix in new[]{"robe","sandals","trousers","handwraps"})
                Assert.IsNotNull(content.FindItem("cinderweave_"+suffix)?.EquipmentVisual,suffix);
        }
    }
}
