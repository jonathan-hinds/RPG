using System.Collections.Generic;
using System;
using UnityEngine;

namespace RPGClone.Player
{
    [Serializable]
    public sealed class MMOUpperBodyCounterYawBone
    {
        private const float AnimatedPoseMatchThreshold = 0.9995f;

        [SerializeField] private string boneName;
        [SerializeField] private Transform bone;
        [SerializeField, Range(0f, 1f)] private float weight = 1f;
        [SerializeField, Range(0f, 60f)] private float maxYawDegrees = 30f;

        [NonSerialized] private bool hasAppliedOffset;
        [NonSerialized] private Quaternion lastOffset = Quaternion.identity;
        [NonSerialized] private Quaternion lastFinalRotation = Quaternion.identity;

        public MMOUpperBodyCounterYawBone()
        {
        }

        public MMOUpperBodyCounterYawBone(string boneName, Transform bone, float weight, float maxYawDegrees)
        {
            this.boneName = boneName;
            this.bone = bone;
            this.weight = Mathf.Clamp01(weight);
            this.maxYawDegrees = Mathf.Max(0f, maxYawDegrees);
        }

        public string BoneName => boneName;
        public bool HasBone => bone != null;

        public void Resolve(Transform root)
        {
            if (bone != null || root == null || string.IsNullOrWhiteSpace(boneName))
            {
                return;
            }

            bone = FindDeepChildByName(root, boneName);
        }

        public void Apply(float yawDegrees, Transform axisRoot)
        {
            if (bone == null)
            {
                return;
            }

            Quaternion animatedRotation = ResolveAnimatedRotation();
            Vector3 parentSpaceUp = ResolveParentSpaceUp(axisRoot);
            float weightedYaw = Mathf.Clamp(yawDegrees * weight, -maxYawDegrees, maxYawDegrees);
            Quaternion offset = Mathf.Abs(weightedYaw) > 0.001f
                ? Quaternion.AngleAxis(weightedYaw, parentSpaceUp)
                : Quaternion.identity;

            bone.localRotation = offset * animatedRotation;
            lastOffset = offset;
            lastFinalRotation = bone.localRotation;
            hasAppliedOffset = true;
        }

        public void Clear()
        {
            if (bone != null && hasAppliedOffset && IsStillOurLastPose(bone.localRotation))
            {
                bone.localRotation = Quaternion.Inverse(lastOffset) * bone.localRotation;
            }

            hasAppliedOffset = false;
            lastOffset = Quaternion.identity;
            lastFinalRotation = Quaternion.identity;
        }

        private Quaternion ResolveAnimatedRotation()
        {
            if (!hasAppliedOffset || !IsStillOurLastPose(bone.localRotation))
            {
                return bone.localRotation;
            }

            return Quaternion.Inverse(lastOffset) * bone.localRotation;
        }

        private bool IsStillOurLastPose(Quaternion rotation)
        {
            return Mathf.Abs(Quaternion.Dot(rotation, lastFinalRotation)) >= AnimatedPoseMatchThreshold;
        }

        private Vector3 ResolveParentSpaceUp(Transform axisRoot)
        {
            Vector3 worldUp = axisRoot != null ? axisRoot.up : Vector3.up;
            Vector3 parentSpaceUp = bone.parent != null
                ? bone.parent.InverseTransformDirection(worldUp)
                : worldUp;

            return parentSpaceUp.sqrMagnitude > 0.0001f ? parentSpaceUp.normalized : Vector3.up;
        }

        private static Transform FindDeepChildByName(Transform root, string targetName)
        {
            if (root.name == targetName)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform match = FindDeepChildByName(root.GetChild(i), targetName);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }
    }

    [DisallowMultipleComponent]
    public sealed class MMOPlayerLocomotionAnimator : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash(MMOPlayerLocomotionAnimationSet.MoveSpeedParameter);
        private static readonly int JumpStartHash = Animator.StringToHash(MMOPlayerLocomotionAnimationSet.JumpStartParameter);
        private static readonly int JumpEndHash = Animator.StringToHash(MMOPlayerLocomotionAnimationSet.JumpEndParameter);
        private static readonly int LocomotionStateHash = Animator.StringToHash("Base Layer.Locomotion");

        [SerializeField] private MMOPlayerLocomotionAnimationSet animationSet;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private MMOPlayerMotor motor;

        [Header("Strafe Presentation")]
        [SerializeField] private bool enableDirectionalVisualYaw;
        [SerializeField, Min(0f)] private float visualYawSharpness = 16f;
        [SerializeField, Range(0f, 120f)] private float maxVisualYawDegrees = 78f;
        [SerializeField, Min(0f)] private float movingSpeedThreshold = 0.05f;
        [SerializeField] private bool enableUpperBodyCounterYaw;
        [SerializeField, Range(0f, 1f)] private float upperBodyCounterYawWeight = 0.65f;
        [SerializeField, Range(0f, 80f)] private float maxUpperBodyCounterYawDegrees = 42f;
        [SerializeField] private List<MMOUpperBodyCounterYawBone> upperBodyCounterYawBones = new();

        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> clipOverrides = new();
        private AnimatorOverrideController overrideController;
        private bool swimming;
        private readonly MMOGroundInteraction interaction = new();
        private Quests.MMOInteractionCastController interactionCaster;
        private Crafting.MMOCrafting crafting;
        internal bool UsingHands => interaction.UsingHands;
        private bool realmSeated;
        public void SetRealmSeated(bool value) => realmSeated = value;
        private float swimPitch;
        private Vector3 swimOffset;

        public void SetGroundPose(MMOGroundPose pose) => interaction.Request(pose);
        private AnimationClip idleOverride;
        private AnimationClip combatIdleOverride;
        private MMOPlayerCombatAnimationSet combatAnimationOverrideSet;
        private IMMOPlayerLocomotionSource locomotionSource;
        private float currentVisualYaw;
        private float movingLandingReturnTime = float.PositiveInfinity;

        public bool IsSwimming => locomotionSource != null && locomotionSource.IsSwimming;
        private float remoteChargeUntil;
        private bool fastRun;
        private float previousSpeed;
        internal bool Charging => (motor && motor.PlayingCharge) || Time.unscaledTime < remoteChargeUntil;
        internal void SetRemoteCharge(bool active) => remoteChargeUntil = active ? Time.unscaledTime + 4.1f : 0;

        private void SetFastRun(bool active)
        {
            if (active == fastRun || !animator) return;
            fastRun = active;
            if (active)
            {
                previousSpeed = animator.speed;
                animator.speed = 2.35f;
                ResetJumpTriggers();
                animator.CrossFadeInFixedTime(LocomotionStateHash, .04f, 0);
            }
            else animator.speed = previousSpeed;
        }

        public float CurrentPlanarSpeed => locomotionSource != null
            ? Mathf.Max(0f, locomotionSource.CurrentPlanarSpeed)
            : motor != null ? Mathf.Max(0f, motor.CurrentPlanarSpeed) : 0f;

        private void Awake()
        {
            EnsureReferences();
            ApplyAnimationSet();
        }

        private void OnEnable()
        {
            EnsureReferences();
            SubscribeToMotor();
        }

        private void Update()
        {
            if (animator == null || animationSet == null || locomotionSource == null)
            {
                return;
            }

            if (swimming != locomotionSource.IsSwimming)
            {
                bool entering = !swimming && locomotionSource.IsSwimming;
                swimming = locomotionSource.IsSwimming;
                ApplyClipOverrides();
                if (entering)
                {
                    movingLandingReturnTime = float.PositiveInfinity;
                    ResetJumpTriggers();
                    animator.CrossFadeInFixedTime(LocomotionStateHash, .12f, 0);
                }
            }
            SetFastRun(Charging);
            if (fastRun)
            {
                animator.SetFloat(MoveSpeedHash, 1f);
                interaction.Request(MMOGroundPose.Standing);
                interaction.Tick(animator, true, false, Time.deltaTime);
                UpdateVisualYaw(0);
                return;
            }
            bool moving = swimming || locomotionSource.IsGrounded;
            float planarSpeed = moving ? locomotionSource.CurrentPlanarSpeed : 0f;
            Vector2 localVelocity = locomotionSource.CurrentLocalPlanarVelocity;
            bool movingBackward = moving && localVelocity.y < -movingSpeedThreshold;

            float normalizedMoveSpeed = animationSet.NormalizeMoveSpeed(planarSpeed, movingBackward);
            if (swimming)
                normalizedMoveSpeed = planarSpeed <= movingSpeedThreshold ? 0f : movingBackward ? -.5f : 1f;
            if (moving)
            {
                animator.SetFloat(
                    MoveSpeedHash,
                    normalizedMoveSpeed,
                    animationSet.MovementDampSeconds,
                    Time.deltaTime);
            }
            else
            {
                animator.SetFloat(MoveSpeedHash, normalizedMoveSpeed);
            }

            if (locomotionSource is MMOPlayerMotor)
            {
                if (!interactionCaster) TryGetComponent(out interactionCaster);
                if (!crafting) TryGetComponent(out crafting);
                interaction.Request(MMOGroundInteraction.Resolve(realmSeated,
                    interactionCaster && interactionCaster.IsCasting || crafting && crafting.Activity?.crafts > 0,
                    UI.MMOLootWindowPresenter.IsLooting || crafting && crafting.ShowGatherLoot));
            }
            interaction.Tick(animator, planarSpeed > movingSpeedThreshold, !locomotionSource.IsGrounded || swimming, Time.deltaTime);
            UpdateVisualYaw(planarSpeed);
            UpdateMovingLandingReturn();
        }

        private void LateUpdate()
        {
            ApplyUpperBodyCounterYaw();
        }

        private void OnDisable()
        {
            UnsubscribeFromMotor();
            ClearUpperBodyCounterYaw();
            SetFastRun(false);
            interaction.Reset();
            if (visualRoot != null) visualRoot.localPosition -= swimOffset;
            swimOffset = Vector3.zero;
            swimPitch = 0f;
        }

        public void Configure(
            MMOPlayerLocomotionAnimationSet newAnimationSet,
            Animator newAnimator,
            Transform newVisualRoot,
            MMOPlayerMotor newMotor)
        {
            UnsubscribeFromMotor();
            animationSet = newAnimationSet;
            animator = newAnimator;
            visualRoot = newVisualRoot;
            motor = newMotor;
            locomotionSource = newMotor;
            currentVisualYaw = 0f;
            movingLandingReturnTime = float.PositiveInfinity;
            SubscribeToMotor();
            ApplyAnimationSet();
        }

        public void ConfigureStrafePresentation(
            bool shouldEnableDirectionalVisualYaw,
            float newVisualYawSharpness,
            float newMaxVisualYawDegrees,
            bool shouldEnableUpperBodyCounterYaw,
            float newUpperBodyCounterYawWeight,
            float newMaxUpperBodyCounterYawDegrees,
            IEnumerable<MMOUpperBodyCounterYawBone> newUpperBodyCounterYawBones)
        {
            ClearUpperBodyCounterYaw();
            enableDirectionalVisualYaw = shouldEnableDirectionalVisualYaw;
            visualYawSharpness = Mathf.Max(0f, newVisualYawSharpness);
            maxVisualYawDegrees = Mathf.Clamp(newMaxVisualYawDegrees, 0f, 120f);
            enableUpperBodyCounterYaw = shouldEnableUpperBodyCounterYaw;
            upperBodyCounterYawWeight = Mathf.Clamp01(newUpperBodyCounterYawWeight);
            maxUpperBodyCounterYawDegrees = Mathf.Clamp(newMaxUpperBodyCounterYawDegrees, 0f, 80f);
            upperBodyCounterYawBones.Clear();

            if (newUpperBodyCounterYawBones != null)
            {
                upperBodyCounterYawBones.AddRange(newUpperBodyCounterYawBones);
            }

            ResolveUpperBodyCounterYawBones();
        }

        public void SetIdleOverride(AnimationClip newIdleOverride)
        {
            if (idleOverride == newIdleOverride)
            {
                return;
            }

            idleOverride = newIdleOverride;
            ApplyClipOverrides();
        }

        public void SetCombatIdleOverride(AnimationClip newCombatIdleOverride)
        {
            if (combatIdleOverride == newCombatIdleOverride)
            {
                return;
            }

            combatIdleOverride = newCombatIdleOverride;
            ApplyClipOverrides();
        }

        public void SetCombatAnimationOverrideSet(MMOPlayerCombatAnimationSet newCombatAnimationOverrideSet)
        {
            if (combatAnimationOverrideSet == newCombatAnimationOverrideSet)
            {
                return;
            }

            combatAnimationOverrideSet = newCombatAnimationOverrideSet;
            ApplyClipOverrides();
        }

        private void UpdateVisualYaw(float planarSpeed)
        {
            float targetVisualYaw = 0f;
            if ((enableDirectionalVisualYaw || swimming) && planarSpeed > movingSpeedThreshold)
            {
                Vector2 localVelocity = locomotionSource.CurrentLocalPlanarVelocity;
                targetVisualYaw = ResolveLowerBodyYaw(localVelocity);
            }

            currentVisualYaw = Mathf.LerpAngle(
                currentVisualYaw,
                targetVisualYaw,
                1f - Mathf.Exp(-visualYawSharpness * Time.deltaTime));

            if (visualRoot != null)
            {
                float pitch = swimming ? SwimPitch(locomotionSource.CurrentLocalPlanarVelocity,
                    locomotionSource.VerticalVelocity, movingSpeedThreshold) : 0f;
                swimPitch = Mathf.Lerp(swimPitch, pitch, 1f - Mathf.Exp(-12f * Time.deltaTime));
                if (Mathf.Abs(swimPitch) < .01f) swimPitch = 0f;
                Quaternion facing = Quaternion.Euler(0f, animationSet.ModelYawOffsetDegrees + currentVisualYaw, 0f);
                visualRoot.localRotation = facing * Quaternion.Euler(swimPitch, 0f, 0f);
                // Pitch the mesh around the hips. Leave the capsule and gameplay facing upright.
                if (swimPitch != 0f || swimOffset != Vector3.zero)
                {
                    Vector3 pivot = Vector3.up * (.49f * visualRoot.localScale.y);
                    Vector3 offset = pivot - visualRoot.localRotation * pivot;
                    visualRoot.localPosition += offset - swimOffset;
                    swimOffset = offset;
                }
            }
        }

        public static float SwimPitch(Vector2 localVelocity, float vertical, float threshold)
        {
            float speed = localVelocity.magnitude;
            if (speed <= threshold || Mathf.Abs(vertical) < .1f) return 0;
            float slope = Mathf.Atan2(vertical, speed) * Mathf.Rad2Deg;
            return localVelocity.y < -threshold ? Mathf.Clamp(slope, -45, 45) : Mathf.Clamp(-slope, -80, 80);
        }

        private void ApplyUpperBodyCounterYaw()
        {
            if (!enableUpperBodyCounterYaw || upperBodyCounterYawBones.Count == 0)
            {
                ClearUpperBodyCounterYaw();
                return;
            }

            ResolveUpperBodyCounterYawBones();
            float counterYaw = Mathf.Clamp(
                -currentVisualYaw * upperBodyCounterYawWeight,
                -maxUpperBodyCounterYawDegrees,
                maxUpperBodyCounterYawDegrees);

            for (int i = 0; i < upperBodyCounterYawBones.Count; i++)
            {
                upperBodyCounterYawBones[i]?.Apply(counterYaw, visualRoot);
            }
        }

        private void ClearUpperBodyCounterYaw()
        {
            for (int i = 0; i < upperBodyCounterYawBones.Count; i++)
            {
                upperBodyCounterYawBones[i]?.Clear();
            }
        }

        private void SubscribeToMotor()
        {
            if (locomotionSource == null)
            {
                return;
            }

            locomotionSource.Jumped -= OnJumped;
            locomotionSource.BecameAirborne -= OnBecameAirborne;
            locomotionSource.Landed -= OnLanded;
            locomotionSource.Jumped += OnJumped;
            locomotionSource.BecameAirborne += OnBecameAirborne;
            locomotionSource.Landed += OnLanded;
        }

        private void UnsubscribeFromMotor()
        {
            if (locomotionSource == null)
            {
                return;
            }

            locomotionSource.Jumped -= OnJumped;
            locomotionSource.BecameAirborne -= OnBecameAirborne;
            locomotionSource.Landed -= OnLanded;
        }

        private void OnJumped()
        {
            PlayJumpHoldPose();
        }

        private void OnBecameAirborne()
        {
            PlayJumpHoldPose();
        }

        private void PlayJumpHoldPose()
        {
            if (animator == null || animationSet == null || animationSet.JumpStart == null)
            {
                return;
            }

            animator.ResetTrigger(JumpEndHash);
            movingLandingReturnTime = float.PositiveInfinity;
            animator.SetTrigger(JumpStartHash);
        }

        private void OnLanded()
        {
            if (animator == null || animationSet == null)
            {
                return;
            }

            if (ShouldPrioritizeLocomotionOnLanding())
            {
                ResetJumpTriggers();
                animator.SetTrigger(JumpEndHash);
                movingLandingReturnTime = Time.time + animationSet.MovingLandingHoldSeconds;
                return;
            }

            if (animationSet.JumpEnd == null)
            {
                return;
            }

            ResetJumpTriggers();
            movingLandingReturnTime = float.PositiveInfinity;
            animator.SetTrigger(JumpEndHash);
        }

        private void UpdateMovingLandingReturn()
        {
            if (Time.time < movingLandingReturnTime)
            {
                return;
            }

            movingLandingReturnTime = float.PositiveInfinity;
            if (!ShouldPrioritizeLocomotionOnLanding())
            {
                return;
            }

            SetImmediateMoveSpeed();
            if (animator.HasState(0, LocomotionStateHash))
            {
                animator.CrossFadeInFixedTime(
                    LocomotionStateHash,
                    animationSet.MovingLandingTransitionSeconds,
                    0,
                    0f);
            }
        }

        private bool ShouldPrioritizeLocomotionOnLanding()
        {
            return motor != null
                && locomotionSource.CurrentPlanarSpeed >= animationSet.MovingLandingPlanarSpeedThreshold;
        }

        private void SetImmediateMoveSpeed()
        {
            if (locomotionSource == null)
            {
                return;
            }

            Vector2 localVelocity = locomotionSource.CurrentLocalPlanarVelocity;
            bool movingBackward = localVelocity.y < -movingSpeedThreshold;
            animator.SetFloat(MoveSpeedHash, animationSet.NormalizeMoveSpeed(locomotionSource.CurrentPlanarSpeed, movingBackward));
        }

        private void ResetJumpTriggers()
        {
            animator.ResetTrigger(JumpStartHash);
            animator.ResetTrigger(JumpEndHash);
        }

        private float ResolveLowerBodyYaw(Vector2 localVelocity)
        {
            if (localVelocity.sqrMagnitude <= 0.0001f)
            {
                return 0f;
            }

            if (localVelocity.y < -0.05f && Mathf.Abs(localVelocity.x) < 0.05f)
            {
                return 0f;
            }

            float strafe = localVelocity.y < -0.05f ? -localVelocity.x : localVelocity.x;
            float forward = Mathf.Abs(localVelocity.y) > 0.05f ? localVelocity.y : 0.001f;
            float yaw = Mathf.Atan2(strafe, forward) * Mathf.Rad2Deg;
            return Mathf.Clamp(yaw, -maxVisualYawDegrees, maxVisualYawDegrees);
        }

        private void ApplyAnimationSet()
        {
            if (animator == null || animationSet == null || animationSet.BaseController == null)
            {
                return;
            }

            animator.applyRootMotion = animationSet.ApplyRootMotion;
            if (!Application.isPlaying)
            {
                animator.runtimeAnimatorController = animationSet.BaseController;
                return;
            }

            overrideController = new AnimatorOverrideController(animationSet.BaseController);
            overrideController.GetOverrides(clipOverrides);
            ApplyClipOverrides();
            animator.runtimeAnimatorController = overrideController;
        }

        public void SetLocomotionSource(IMMOPlayerLocomotionSource newLocomotionSource)
        {
            if (ReferenceEquals(locomotionSource, newLocomotionSource))
            {
                return;
            }

            UnsubscribeFromMotor();
            locomotionSource = newLocomotionSource;
            SetFastRun(false);
            interaction.Reset();
            ApplyClipOverrides();
            currentVisualYaw = 0f;
            movingLandingReturnTime = float.PositiveInfinity;
            SubscribeToMotor();
        }

        private void ApplyClipOverrides()
        {
            if (overrideController == null || animationSet == null)
            {
                return;
            }

            for (int i = 0; i < clipOverrides.Count; i++)
            {
                AnimationClip replacement = GetReplacementClip(clipOverrides[i].Key);
                clipOverrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(
                    clipOverrides[i].Key,
                    replacement != null ? replacement : clipOverrides[i].Key);
            }

            overrideController.ApplyOverrides(clipOverrides);
        }

        private AnimationClip GetReplacementClip(AnimationClip placeholder)
        {
            if (swimming && placeholder != null)
            {
                var clip = animationSet.GetSwimClip(placeholder, 0);
                if (clip) return clip;
            }
            if (placeholder != null
                && placeholder.name == RPGClone.Animation.MMOCreatureAnimationSet.IdlePlaceholderName
                && idleOverride != null)
            {
                return idleOverride;
            }

            if (placeholder != null
                && placeholder.name == MMOPlayerCombatAnimationSet.CombatIdlePlaceholderName
                && combatIdleOverride != null)
            {
                return combatIdleOverride;
            }

            AnimationClip combatReplacement = combatAnimationOverrideSet != null
                ? combatAnimationOverrideSet.GetReplacementClip(placeholder)
                : null;
            if (combatReplacement != null)
            {
                return combatReplacement;
            }

            if (locomotionSource is Characters.MMONpcVisualAuthoring && placeholder != null
                && placeholder.name == RPGClone.Animation.MMOCreatureAnimationSet.WalkPlaceholderName)
                return animationSet.NpcWalk;
            return animationSet.GetReplacementClip(placeholder);
        }

        private void EnsureReferences()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>(true);
            }

            if (visualRoot == null && animator != null)
            {
                visualRoot = animator.transform;
            }

            if (motor == null)
            {
                motor = GetComponent<MMOPlayerMotor>();
            }

            if (locomotionSource == null)
            {
                locomotionSource = motor != null ? motor : ResolveLocomotionSource();
            }

            ResolveUpperBodyCounterYawBones();
        }

        private IMMOPlayerLocomotionSource ResolveLocomotionSource()
        {
            MonoBehaviour[] behaviours = GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IMMOPlayerLocomotionSource source)
                {
                    return source;
                }
            }

            return null;
        }

        private void ResolveUpperBodyCounterYawBones()
        {
            if (visualRoot == null)
            {
                return;
            }

            for (int i = 0; i < upperBodyCounterYawBones.Count; i++)
            {
                upperBodyCounterYawBones[i]?.Resolve(visualRoot);
            }
        }

        private void OnValidate()
        {
            EnsureReferences();
            if (!Application.isPlaying)
            {
                ApplyAnimationSet();
            }
        }
    }
}
