using NUnit.Framework;
using RPGClone.Characters;
using RPGClone.Inventory;
using RPGClone.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.Tests
{
    public sealed class MMOPlayerWeaponPoseTests
    {
        private Scene preview;
        private GameObject actor;
        private MMOPlayerCombatAnimationSet combat;

        [SetUp]
        public void SetUp()
        {
            preview = EditorSceneManager.NewPreviewScene();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Player/Models/Idle.fbx");
            actor = (GameObject)PrefabUtility.InstantiatePrefab(model, preview);
            PrefabUtility.UnpackPrefabInstance(actor, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            combat = AssetDatabase.LoadAssetAtPath<MMOPlayerCombatAnimationSet>(
                "Assets/Player/Animations/Clips/CharacterTest_PlayerCombat.asset");
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }

        [TestCase("Hearthtwig Wand")]
        [TestCase("Dusknut Wand")]
        [TestCase("Rimepoint Wand")]
        [TestCase("Cinderpeak Wand")]
        [TestCase("Violet Watch Wand")]
        public void WandHandleStaysInRightHandThroughShotAndRecovery(string folder)
        {
            var visual = AssetDatabase.LoadAssetAtPath<MMOEquipmentVisualDefinition>(
                $"Assets/_Project/Equipment/Weapons/Wands/{folder}/EV_{folder.Replace(' ', '_')}.asset");
            var shoot = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Player/Animations/Clips/CharacterTest_Shoot.anim");
            var equipment = actor.AddComponent<MMOPlayerEquipmentVisuals>();
            equipment.SetAttachmentPresentationOverride(MMOEquipmentAttachmentPresentationState.Ready);
            equipment.SetDirectVisualDefinitions(new[] { visual });
            var marker = equipment.FindActiveEquipmentVisual(visual.EquipmentSlot);
            Transform socket = marker.transform.parent;
            Transform hand = socket.parent;
            Assert.AreEqual("cc_weapon.r", socket.name);
            Assert.AreEqual("hand.r", hand.name);

            Transform model = marker.GetComponentInChildren<MeshFilter>().transform;
            // The wrap on both starter meshes runs from 30 to 142 mm along the shaft.
            Vector3 middle = Vector3.up * 0.086f;
            var rest = combat.GetCombatIdleClip(MMOWeaponType.Wand);
            rest.SampleAnimation(actor, 0f);
            Vector3 grip = hand.InverseTransformPoint(model.TransformPoint(middle));
            Quaternion rotation = Quaternion.Inverse(hand.rotation) * model.rotation;
            foreach (var clip in new[] { shoot, rest })
            {
                for (int i = 0; i <= 45; i++)
                {
                    clip.SampleAnimation(actor, clip.length * i / 45f);
                    float drift = Vector3.Distance(hand.TransformPoint(grip), model.TransformPoint(middle));
                    Assert.Less(drift, 0.0015f, $"{clip.name} frame {i}");
                    Assert.Less(Quaternion.Angle(rotation, Quaternion.Inverse(hand.rotation) * model.rotation), 0.1f);
                }
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AttackSwingsFromWindupThroughForwardImpact(bool twoHands)
        {
            AnimationClip clip = twoHands ? combat.TwoHandAttack : combat.OneHandAttack;
            Transform socket = actor.transform.Find(
                "root/root.x/spine_01.x/spine_02.x/shoulder.r/arm_stretch.r/forearm_stretch.r/hand.r/cc_weapon.r");
            clip.SampleAnimation(actor, clip.length * 0.28f);
            Vector3 start = socket.up;
            clip.SampleAnimation(actor, clip.length * 0.65f);
            Assert.That(Vector3.Dot(socket.up, actor.transform.forward), Is.GreaterThan(0.85f));
            Assert.That(Vector3.Angle(start, socket.up), Is.GreaterThan(65f));
        }

        [TestCase("Recruit's Greatsword", "Recruits_Greatsword")]
        [TestCase("Valley Greatsword", "Valley_Greatsword")]
        [TestCase("Tollroad Greatsword", "Tollroad_Greatsword")]
        public void GreatswordLiesFlatOnBack(string folder, string stem)
        {
            var visual = AssetDatabase.LoadAssetAtPath<MMOEquipmentVisualDefinition>(
                $"Assets/_Project/Equipment/Weapons/Two-Handed Swords/{folder}/EV_{stem}.asset");
            var equipment = actor.AddComponent<MMOPlayerEquipmentVisuals>();
            equipment.SetAttachmentPresentationOverride(MMOEquipmentAttachmentPresentationState.Stowed);
            equipment.SetDirectVisualDefinitions(new[] { visual });
            var marker = equipment.FindActiveEquipmentVisual(visual.EquipmentSlot);
            Transform socket = marker.transform.parent;
            Assert.That(socket.name, Is.EqualTo("cc_back.x"));
            var filter = marker.GetComponentInChildren<MeshFilter>();
            Bounds bounds = new Bounds();
            bool first = true;
            foreach (var vertex in filter.sharedMesh.vertices)
            {
                Vector3 local = socket.InverseTransformPoint(filter.transform.TransformPoint(vertex));
                if (first) bounds.center = local;
                bounds.Encapsulate(local);
                first = false;
            }
            Assert.That(bounds.size.z, Is.LessThan(bounds.size.x * 0.35f));
        }

        [TestCase("Base Layer")]
        [TestCase("Upper Body")]
        public void CastingAndReleaseFreeTheHandsUntilTheNextAttack(string layer)
        {
            var animator = actor.GetComponent<Animator>() ?? actor.AddComponent<Animator>();
            animator.runtimeAnimatorController = combat.BaseController;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);
            var player = actor.AddComponent<MMOPlayerCombatAnimator>();
            player.Configure(combat, animator, null, null, null, null);
            int index = animator.GetLayerIndex(layer);
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            animator.SetLayerWeight(index, 1f);
            foreach (string state in new[] { "Attack1H", "Casting", "Cast", "Attack2H", "Casting", "Attack1H" })
            {
                animator.Play(layer + "." + state, index, 0.35f);
                animator.Update(0.001f);
                Assert.That(player.UsesCastingPose, Is.EqualTo(state == "Casting" || state == "Cast"), state);
            }
        }
    }
}
