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

        [TestCase("One-Handed Swords", "Reedcutter Falchion", false)]
        [TestCase("One-Handed Swords", "Ferry Watch Blade", false)]
        [TestCase("Two-Handed Swords", "Drover Greatblade", true)]
        [TestCase("Two-Handed Maces", "Quarry Sledge", true)]
        public void WorkingFacePointsForwardAtRestAndLeadsTheCut(string category, string name, bool twoHands)
        {
            var visual = AssetDatabase.LoadAssetAtPath<MMOEquipmentVisualDefinition>(
                $"Assets/_Project/Equipment/Weapons/{category}/{name}/EV_{name.Replace(' ', '_')}.asset");
            var equipment = actor.AddComponent<MMOPlayerEquipmentVisuals>();
            equipment.SetAttachmentPresentationOverride(MMOEquipmentAttachmentPresentationState.Ready);
            equipment.SetDirectVisualDefinitions(new[] { visual });
            var marker = equipment.FindActiveEquipmentVisual(visual.EquipmentSlot);
            Assert.AreEqual("cc_weapon.r", marker.transform.parent.name);
            var grip = marker.GetComponent<MMODirectionalWeaponGrip>();
            Transform model = marker.GetComponentInChildren<MeshFilter>().transform;
            var idle = twoHands ? combat.TwoHandCombatIdle : combat.CombatIdle;
            var attack = twoHands ? combat.TwoHandAttack : combat.OneHandAttack;
            // The sharpened bevel or flat hammer face is on mesh +X after FBX import.
            for (int frame = 0; frame <= 50; frame++)
            {
                idle.SampleAnimation(actor, idle.length * frame / 50f);
                grip.ApplySocketPose();
                Assert.Greater(Vector3.Dot(model.right, actor.transform.forward), 0.5f, $"Guard frame {frame}");
            }

            var animator = actor.GetComponent<Animator>() ?? actor.AddComponent<Animator>();
            var controller = new AnimatorOverrideController(combat.BaseController);
            try
            {
                controller[MMOPlayerCombatAnimationSet.CombatIdlePlaceholderName] = idle;
                controller[MMOPlayerCombatAnimationSet.OneHandAttackPlaceholderName] = combat.OneHandAttack;
                controller[MMOPlayerCombatAnimationSet.TwoHandAttackPlaceholderName] = combat.TwoHandAttack;
                controller[RPGClone.Animation.MMOCreatureAnimationSet.RunPlaceholderName] =
                    AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Player/Animations/Clips/CharacterTest_Run.anim");
                animator.runtimeAnimatorController = controller;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.SetBool(MMOPlayerCombatAnimationSet.InCombatParameter, true);
                animator.SetFloat(MMOPlayerCombatAnimationSet.ActionSpeedParameter, 1f);
                foreach (string layer in new[] { "Base Layer", "Upper Body" })
                {
                    int index = animator.GetLayerIndex(layer);
                    Assert.GreaterOrEqual(index, 0);
                    animator.SetLayerWeight(animator.GetLayerIndex("Upper Body"), index == 0 ? 0f : 1f);
                    if (index != 0)
                    {
                        animator.SetFloat(RPGClone.Animation.MMOCreatureAnimationSet.MoveSpeedParameter, 1f);
                        animator.Play(MMOPlayerCombatAnimationSet.LocomotionStatePath, 0, 0f);
                        animator.Update(0f);
                    }
                    Vector3 previous = default;
                    string state = layer + (twoHands ? ".Attack2H" : ".Attack1H");
                    animator.Play(state, index, 0f);
                    // Step through the windup so locomotion advances under the masked swing.
                    for (int frame = 0; frame <= 26; frame++)
                    {
                        animator.Update(frame == 0 ? 0f : 1f / attack.frameRate);
                        grip.ApplySocketPose();
                        var point = model.TransformPoint(Vector3.up * (twoHands ? 0.73f : 0.45f));
                        if (frame > 21)
                        {
                            var cut = Vector3.ProjectOnPlane(point - previous, model.up);
                            Assert.Greater(Vector3.Dot(model.right, cut.normalized), 0.75f, $"{state} frame {frame}");
                        }
                        previous = point;
                    }
                }
            }
            finally
            {
                animator.runtimeAnimatorController = null;
                Object.DestroyImmediate(controller);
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
