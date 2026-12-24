using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Animation;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Player;
using RPGClone.Water;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public class MMOCinderhookTests
    {
        private const string Root = "Assets/Characters/Cinderhook/Cinderhook_";

        [TestCase("Outrunner", 8, MMOWeaponType.OneHandSword, 2.1f, "Cinderweave")]
        [TestCase("Mystic", 9, MMOWeaponType.Staff, 2.9f, "Tribal")]
        [TestCase("Roadman", 10, MMOWeaponType.TwoHandSword, 3.3f, "Wolfpelt")]
        public void LoadoutMatchesAttackAndPreview(string role, int level, MMOWeaponType type, float speed, string set)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + role + ".prefab");
            var def = prefab.GetComponent<MMOEnemyController>().Definition;
            var npc = prefab.GetComponent<MMONpcVisualAuthoring>();
            var weapon = MMOCombatResolver.GetWeaponSnapshot(prefab.GetComponent<MMOCharacterIdentity>());
            var visual = AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>("Assets/_Project/Configs/CreatureInventory/Cinderhook_" + role + "_Visual.asset");
            var rig = prefab.transform.Find("Character Visual").GetComponent<Animator>();
            Assert.IsNotNull(prefab.GetComponent<MMOHumanBandit>());
            Assert.AreEqual(level, def.Level);
            var identity = prefab.GetComponent<MMOCharacterIdentity>();
            Assert.AreEqual(def.CharacterProfile, identity.Profile);
            Assert.AreEqual(level, identity.Level);
            Assert.AreEqual(def.CharacterProfile.MaxHealth, identity.Health.MaxValue);
            Assert.AreEqual(MMOEntityFaction.Hostile, def.CharacterProfile.Faction);
            Assert.IsTrue(def.AutoAttackAbility.IsAutoAttack && def.CanRoam && def.ChaseSpeed > def.WalkSpeed);
            Assert.AreEqual(type, weapon.WeaponType);
            Assert.AreEqual(speed, weapon.SpeedSeconds, .001f);
            foreach (var part in new[] {npc.ChestArmor, npc.Gloves, npc.Pants, npc.Boots})
                StringAssert.StartsWith("EV_" + set + "_", part.name);

            var combat = new SerializedObject(prefab.GetComponent<MMOPlayerCombatAnimator>());
            var motion = new SerializedObject(prefab.GetComponent<MMOPlayerLocomotionAnimator>());
            Assert.AreEqual(rig, combat.FindProperty("animator").objectReferenceValue);
            Assert.AreEqual(rig, motion.FindProperty("animator").objectReferenceValue);
            var attacks = (MMOPlayerCombatAnimationSet)combat.FindProperty("animationSet").objectReferenceValue;
            var moves = (MMOPlayerLocomotionAnimationSet)motion.FindProperty("animationSet").objectReferenceValue;
            Assert.IsNotNull(attacks.GetCombatIdleClip(type));
            Assert.AreEqual(def, visual.DefaultEnemyDefinition);
            Assert.AreEqual(prefab, visual.ModelPrefab);
            Assert.AreEqual(attacks.GetAttackClip(type), visual.AnimationSet.Attack1);
            Assert.AreEqual(moves.NpcWalk, visual.AnimationSet.Walk);
            Assert.AreEqual(moves.Run, visual.AnimationSet.Run);
            Assert.AreEqual("CharacterTest_Death", visual.AnimationSet.Death.name);
            Assert.AreNotSame(moves.NpcWalk, moves.Run);
            Assert.AreNotEqual(moves.Idle, moves.GetSwimClip(moves.BaseController.animationClips
                .First(c=>c.name == MMOCreatureAnimationSet.IdlePlaceholderName), 0));
        }

        [Test]
        public void AppearanceVariesAcrossSpawnsAndReconstructsForLateJoin()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Mystic.prefab")
                .GetComponent<MMONpcVisualAuthoring>().AppearanceCatalog;
            var looks = Enumerable.Range(1, 128).Select(i=>MMOHumanBandit.ResolveAppearance(catalog,i)).ToArray();
            Assert.Greater(looks.Select(a=>a.hair).Distinct().Count(),1);
            Assert.Greater(looks.Select(a=>a.face).Distinct().Count(),1);
            Assert.AreEqual(looks[41],MMOHumanBandit.ResolveAppearance(catalog,42));
        }

        [TestCase(MMOGroundPose.Using)]
        [TestCase(MMOGroundPose.Looting)]
        public void InteractionPoseRoundTripsThroughRuntimeCodec(MMOGroundPose pose)
        {
            var source = new MMOSessionParticipantRuntimeSnapshot { sessionId="session", characterId="player",
                groundPose=pose, updatedUtcTicks=45, poseSequence=5 };
            var codec=typeof(MMONetcodeSharedSessionTransport);
            const BindingFlags flags=BindingFlags.NonPublic | BindingFlags.Static;
            using var writer=(FastBufferWriter)codec.GetMethod("CreateParticipantRuntimeWriter",flags)
                .Invoke(null,new object[] {source});
            using var reader=new FastBufferReader(writer,Allocator.Temp);
            object[] args = {reader,null};
            Assert.IsTrue((bool)codec.GetMethod("TryReadParticipantRuntime",flags).Invoke(null,args));
            Assert.AreEqual(pose, ((MMOSessionParticipantRuntimeSnapshot)args[1]).groundPose);
        }

        [TestCase(0)]
        [TestCase(17936820)]
        public void EnemyPacketRoundTripsThroughRuntimeCodec(int seed)
        {
            var source = new EnemySnapshot { sessionId="session", spawnId="spawn", updatedUtcTicks=45,
                appearanceSeed=seed, swingSequence=seed==0 ? 0 : 8, swingDuration=seed==0 ? 0 : 2.9f, inCombat=true };
            var codec=typeof(MMONetcodeSharedSessionTransport);
            const BindingFlags flags=BindingFlags.NonPublic | BindingFlags.Static;
            using var writer=(FastBufferWriter)codec.GetMethod("CreateEnemyRuntimeWriter",flags)
                .Invoke(null,new object[] {source});
            using var reader=new FastBufferReader(writer,Allocator.Temp);
            object[] args = {reader,null};
            Assert.IsTrue((bool)codec.GetMethod("TryReadEnemyRuntime",flags).Invoke(null,args));
            var result=(EnemySnapshot)args[1];
            Assert.AreEqual(seed,result.appearanceSeed);
            Assert.AreEqual(source.swingSequence,result.swingSequence);
            Assert.AreEqual(source.swingDuration,result.swingDuration);
            Assert.IsTrue(result.inCombat);
        }

        [Test]
        public void SwimFollowsDepthAndResurfacesAtPlayerFloatDepth()
        {
            const float level = 50;
            var start=Vector3.up*(level-MMOWaterBody.FloatDepth);
            var deep=start+Vector3.down*6;
            var step=MMOShorePursuit.WaterStep(start,deep,level,true,true,1);
            Assert.AreEqual(.6746f,start.y-step.y,.001f);
            Assert.AreEqual(start,MMOShorePursuit.WaterStep(deep,start+Vector3.up*3,level,true,false,12));
            Assert.AreEqual(start,MMOShorePursuit.WaterStep(start,deep,level,false,true,1));
        }
    }
}
