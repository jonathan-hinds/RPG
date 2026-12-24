using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace RPGClone.Animation
{
    [DisallowMultipleComponent]
    public sealed class MMOCreatureAnimator : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash(MMOCreatureAnimationSet.MoveSpeedParameter);
        private static readonly int Attack1Hash = Animator.StringToHash(MMOCreatureAnimationSet.Attack1Parameter);
        private static readonly int Attack2Hash = Animator.StringToHash(MMOCreatureAnimationSet.Attack2Parameter);
        private static readonly int DamageHash = Animator.StringToHash(MMOCreatureAnimationSet.DamageParameter);
        private static readonly int DeathHash = Animator.StringToHash(MMOCreatureAnimationSet.DeathParameter);
        private static readonly int DeadHash = Animator.StringToHash(MMOCreatureAnimationSet.DeadParameter);
        private static readonly int ActionSpeedHash = Animator.StringToHash(MMOCreatureAnimationSet.ActionSpeedParameter);
        private static readonly int LocomotionHash = Animator.StringToHash(MMOCreatureAnimationSet.BaseLocomotionStatePath);
        private static readonly int Attack1StateHash = Animator.StringToHash(MMOCreatureAnimationSet.BaseAttack1StatePath);
        private static readonly int Attack2StateHash = Animator.StringToHash(MMOCreatureAnimationSet.BaseAttack2StatePath);
        private static readonly int DamageStateHash = Animator.StringToHash(MMOCreatureAnimationSet.BaseDamageStatePath);
        private static readonly int CastingStateHash = Animator.StringToHash(MMOCreatureAnimationSet.BaseCastingStatePath);
        private static readonly int CastStateHash = Animator.StringToHash(MMOCreatureAnimationSet.BaseCastStatePath);
        private static readonly int UpperBodyAttack1StateHash = Animator.StringToHash(MMOCreatureAnimationSet.UpperBodyAttack1StatePath);
        private static readonly int UpperBodyAttack2StateHash = Animator.StringToHash(MMOCreatureAnimationSet.UpperBodyAttack2StatePath);
        private static readonly int UpperBodyDamageStateHash = Animator.StringToHash(MMOCreatureAnimationSet.UpperBodyDamageStatePath);
        private static readonly int UpperBodyCastingStateHash = Animator.StringToHash(MMOCreatureAnimationSet.UpperBodyCastingStatePath);
        private static readonly int UpperBodyCastStateHash = Animator.StringToHash(MMOCreatureAnimationSet.UpperBodyCastStatePath);

        [SerializeField] private MMOCreatureAnimationSet animationSet;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private MonoBehaviour locomotionSourceBehaviour;
        [SerializeField] private MMOAbilitySystem abilitySystem;
        [SerializeField] private MMOCombatant combatant;
        [SerializeField] private float visualYawOffsetDegrees;

        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> clipOverrides = new();
        private readonly MMOLayeredActionPlayer layeredActionPlayer = new();
        private readonly MMOLayeredMovementState layeredMovementState = new();
        private AnimatorOverrideController overrideController;
        private IMMOCreatureLocomotionSource locomotionSource;
        private Vector3 lastPosition;
        private float attackPriorityUntil;
        private float nextDamageReactionTime;
        private int nextAttackIndex;
        private bool dead;
        private float castReturnTime;
        private float pendingAttackUntil;
        private MMOEnemyController enemy;
        private MMOEnemyGrounding grounding;
        private float restHeight;
        private float corpseLift;

        private void Awake()
        {
            enemy = GetComponent<MMOEnemyController>();
            EnsureReferences();
            if (visualRoot) restHeight = visualRoot.localPosition.y;
            ApplyCreatureSurfacePolicy();
            ApplyAnimationSet();
            layeredActionPlayer.Configure(animator, LocomotionHash);
            lastPosition = transform.position;
        }

        private void OnEnable()
        {
            EnsureReferences();
            ApplyCreatureSurfacePolicy();
            layeredActionPlayer.Configure(animator, LocomotionHash);
            if (abilitySystem != null)
            {
                abilitySystem.AbilityUsed -= OnAbilityUsed;
                abilitySystem.AbilityUsed += OnAbilityUsed;
                abilitySystem.CastStarted -= OnCastStarted;
                abilitySystem.CastStarted += OnCastStarted;
                abilitySystem.CastInterrupted -= OnCastInterrupted;
                abilitySystem.CastInterrupted += OnCastInterrupted;
                abilitySystem.CastCompleted -= OnCastCompleted;
                abilitySystem.CastCompleted += OnCastCompleted;
            }

            if (combatant != null)
            {
                combatant.Damaged -= OnDamaged;
                combatant.Damaged += OnDamaged;
                combatant.Died -= OnDied;
                combatant.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            pendingAttackUntil = 0;
            layeredActionPlayer.Reset();
            layeredMovementState.Reset();
            if (abilitySystem != null)
            {
                abilitySystem.AbilityUsed -= OnAbilityUsed;
                abilitySystem.CastStarted -= OnCastStarted;
                abilitySystem.CastInterrupted -= OnCastInterrupted;
                abilitySystem.CastCompleted -= OnCastCompleted;
            }

            if (combatant != null)
            {
                combatant.Damaged -= OnDamaged;
                combatant.Died -= OnDied;
            }
        }

        private void Update()
        {
            if (animator == null || animationSet == null)
            {
                return;
            }

            if (dead && combatant != null && combatant.IsAlive)
            {
                ResetAfterRespawn();
            }

            if (!dead && castReturnTime > 0f && Time.time >= castReturnTime)
            {
                castReturnTime = 0f;
                layeredActionPlayer.Stop(0.08f);
            }

            float worldSpeed = dead ? 0f : GetWorldSpeed();
            float blend = animationSet.NormalizeMoveSpeed(worldSpeed);
            if (enemy)
            {
                // The proxy already traverses a finite network segment. Filtering its
                // speed again lets an idle pose travel and a planted body keep running.
                animator.SetFloat(MoveSpeedHash, blend);
                if (pendingAttackUntil > 0 && (blend == 0 || Time.time >= pendingAttackUntil))
                {
                    pendingAttackUntil = 0;
                    PlayAttack();
                }
            }
            else
            {
                animator.SetFloat(MoveSpeedHash, blend, animationSet.MovementDampSeconds, Time.deltaTime);
            }

            bool moving = IsMovingForLayeredAction(worldSpeed);
            layeredActionPlayer.PromoteToUpperBodyIfMoving(moving);
            if (enemy && moving && layeredActionPlayer.ActionActive && !layeredActionPlayer.UsingUpperBodyLayer)
            {
                // Some quadrupeds have no usable mask. Restore the stride on renewed pursuit.
                layeredActionPlayer.Stop(.05f);
                castReturnTime = 0;
            }
            lastPosition = transform.position;
        }

        private void LateUpdate()
        {
            if (!enemy || !visualRoot || visualRoot == transform || !animationSet
                || Multiplayer.MMORealmConfiguration.IsServerProcess) return;
            Vector3 local = visualRoot.localPosition;
            float height = GroundedHeight() + corpseLift;
            if (Mathf.Abs(local.y - height) <= .0001f) return;
            local.y = height;
            visualRoot.localPosition = local;
        }

        private float GroundedHeight() => restHeight + grounding.Sample(transform) + animationSet.EnemyGroundOffset;

        // Death clips can roll the torso away from the feet and below the floor.
        // Sample under the fallen body and move only the visual rig and its pick surface.
        internal float GroundCorpse(Bounds body)
        {
            if (!dead || !visualRoot || visualRoot == transform || !animationSet) return 0f;
            Vector3 probe = body.center;
            probe.y = transform.position.y;
            if (!MMOEnemyGrounding.TryGround(probe, out var ground)) return 0f;

            // Allow some floor contact and cap the correction for tall bosses.
            // Solve from rest every time so repeated bakes don't accumulate height.
            float clearance = Mathf.Min(.25f, body.extents.y * .72f);
            float previous = visualRoot.position.y;
            float desiredY = previous + ground.point.y + clearance - body.center.y;
            Vector3 local = visualRoot.localPosition;
            float baseline = GroundedHeight();
            float scale = transform.lossyScale.y;
            corpseLift = Mathf.Clamp((desiredY - transform.position.y) / scale - baseline, 0f, .55f / scale);
            local.y = baseline + corpseLift;
            visualRoot.localPosition = local;
            return visualRoot.position.y - previous;
        }

        public void Configure(MMOCreatureAnimationSet newAnimationSet, Animator newAnimator, Transform newVisualRoot)
        {
            Configure(newAnimationSet, newAnimator, newVisualRoot, 0f);
        }

        public void Configure(MMOCreatureAnimationSet newAnimationSet, Animator newAnimator, Transform newVisualRoot, float newVisualYawOffsetDegrees)
        {
            animationSet = newAnimationSet;
            animator = newAnimator;
            if (newVisualRoot && newVisualRoot != visualRoot) restHeight = newVisualRoot.localPosition.y;
            visualRoot = newVisualRoot;
            visualYawOffsetDegrees = newVisualYawOffsetDegrees;
            layeredMovementState.Reset();
            ApplyCreatureSurfacePolicy();
            ApplyAnimationSet();
            layeredActionPlayer.Configure(animator, LocomotionHash);
        }

        private void ApplyCreatureSurfacePolicy()
        {
            MMOCharacterUnlitMaterialUtility.ApplyVisibleMeshSurfaces(visualRoot);
        }

        public void SetDeadState(bool shouldBeDead)
        {
            EnsureReferences();
            if (shouldBeDead)
            {
                if (dead)
                {
                    if (animator != null)
                    {
                        animator.SetBool(DeadHash, true);
                    }

                    return;
                }

                dead = true;
                pendingAttackUntil = 0;
                layeredMovementState.Reset();
                if (animator == null)
                {
                    return;
                }

                animator.ResetTrigger(Attack1Hash);
                animator.ResetTrigger(Attack2Hash);
                animator.ResetTrigger(DamageHash);
                layeredActionPlayer.Reset();
                animator.SetBool(DeadHash, true);
                animator.SetTrigger(DeathHash);
                return;
            }

            if (dead)
            {
                ResetAfterRespawn();
            }
            else if (animator != null)
            {
                animator.SetBool(DeadHash, false);
            }
        }

        private void ApplyAnimationSet()
        {
            if (animator == null || animationSet == null || animationSet.BaseController == null)
            {
                return;
            }

            if (!Application.isPlaying)
            {
                animator.runtimeAnimatorController = animationSet.BaseController;
                animator.applyRootMotion = animationSet.ApplyRootMotion;
                if (visualRoot != null)
                {
                    visualRoot.localRotation = Quaternion.Euler(0f, animationSet.ModelYawOffsetDegrees + visualYawOffsetDegrees, 0f);
                }

                return;
            }

            overrideController = new AnimatorOverrideController(animationSet.BaseController);
            overrideController.GetOverrides(clipOverrides);
            for (int i = 0; i < clipOverrides.Count; i++)
            {
                AnimationClip replacement = GetReplacementClip(clipOverrides[i].Key);
                if (replacement != null)
                {
                    clipOverrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(clipOverrides[i].Key, replacement);
                }
            }

            overrideController.ApplyOverrides(clipOverrides);
            animator.runtimeAnimatorController = overrideController;
            animator.applyRootMotion = animationSet.ApplyRootMotion;
            layeredActionPlayer.Configure(animator, LocomotionHash);
            animator.SetBool(DeadHash, dead);
            animator.SetFloat(ActionSpeedHash, 1f);

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, animationSet.ModelYawOffsetDegrees + visualYawOffsetDegrees, 0f);
            }
        }

        private AnimationClip GetReplacementClip(AnimationClip placeholder)
        {
            if (placeholder == null)
            {
                return null;
            }

            return placeholder.name switch
            {
                MMOCreatureAnimationSet.IdlePlaceholderName => animationSet.Idle,
                MMOCreatureAnimationSet.WalkPlaceholderName => animationSet.Walk,
                MMOCreatureAnimationSet.RunPlaceholderName => animationSet.Run,
                MMOCreatureAnimationSet.Attack1PlaceholderName => animationSet.Attack1,
                MMOCreatureAnimationSet.Attack2PlaceholderName => animationSet.Attack2,
                MMOCreatureAnimationSet.DamagePlaceholderName => animationSet.Damage,
                MMOCreatureAnimationSet.DeathPlaceholderName => animationSet.Death,
                MMOCreatureAnimationSet.CastingPlaceholderName => animationSet.Casting,
                MMOCreatureAnimationSet.CastPlaceholderName => animationSet.Cast,
                _ => null
            };
        }

        private float GetWorldSpeed()
        {
            if (locomotionSource != null)
            {
                return Mathf.Max(0f, locomotionSource.CurrentWorldSpeed);
            }

            if (agent != null && agent.enabled)
            {
                Vector3 velocity = agent.velocity.sqrMagnitude > 0.0001f ? agent.velocity : agent.desiredVelocity;
                velocity.y = 0f;
                return velocity.magnitude;
            }

            if (Time.deltaTime <= 0f)
            {
                return 0f;
            }

            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            return delta.magnitude / Time.deltaTime;
        }

        private void OnAbilityUsed(MMOAbilitySystem source, MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            if (source != abilitySystem || ability == null || !ability.IsAutoAttack || dead)
            {
                return;
            }

            // Reliable release and unreliable movement can arrive in either order.
            // Wait at most one snapshot plus its final step, never delay damage.
            if (enemy && !enemy.IsAuthorityOwner && GetWorldSpeed() > .03f)
            {
                pendingAttackUntil = Time.time + .15f;
                return;
            }

            PlayAttack();
        }

        private void PlayAttack()
        {
            if (animator == null || animationSet == null)
            {
                return;
            }

            bool useSecondAttack = animationSet.Attack2 != null
                && (!animationSet.AlternateAttacks || nextAttackIndex % 2 == 1);
            nextAttackIndex++;

            animator.ResetTrigger(DamageHash);
            int baseStateHash = useSecondAttack ? Attack2StateHash : Attack1StateHash;
            int upperBodyStateHash = useSecondAttack ? UpperBodyAttack2StateHash : UpperBodyAttack1StateHash;
            if (!layeredActionPlayer.Play(
                    baseStateHash,
                    upperBodyStateHash,
                    IsMovingForLayeredAction(GetWorldSpeed()),
                    0.05f))
            {
                return;
            }

            attackPriorityUntil = Time.time + animationSet.AttackPrioritySeconds;
            AnimationClip attackClip = useSecondAttack ? animationSet.Attack2 : animationSet.Attack1;
            castReturnTime = Time.time + Mathf.Max(
                0.1f,
                (attackClip != null ? attackClip.length : animationSet.AttackPrioritySeconds) * 0.9f);
        }

        private void OnCastStarted(MMOAbilitySystem source, MMOAbilityDefinition ability, MMOCharacterIdentity target, float duration)
        {
            if (source != abilitySystem || ability == null || animationSet == null || animationSet.Casting == null || dead || animator == null)
            {
                return;
            }

            animator.ResetTrigger(Attack1Hash);
            animator.ResetTrigger(Attack2Hash);
            animator.SetFloat(ActionSpeedHash, 1f);
            if (!layeredActionPlayer.Play(
                    CastingStateHash,
                    UpperBodyCastingStateHash,
                    IsMovingForLayeredAction(GetWorldSpeed()),
                    0.08f))
            {
                return;
            }

            attackPriorityUntil = Time.time + Mathf.Max(0.1f, duration);
            castReturnTime = 0f;
        }

        private void OnCastInterrupted(MMOAbilitySystem source, MMOAbilityDefinition ability, MMOCharacterIdentity target, string reason)
        {
            if (source != abilitySystem || dead || animator == null)
            {
                return;
            }

            attackPriorityUntil = 0f;
            castReturnTime = 0f;
            layeredActionPlayer.Stop(0.08f);
        }

        private void OnCastCompleted(MMOAbilitySystem source, MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            if (source != abilitySystem || ability == null || animationSet == null || animationSet.Cast == null || dead || animator == null)
            {
                return;
            }

            animator.SetFloat(ActionSpeedHash, 1f);
            if (!layeredActionPlayer.Play(
                    CastStateHash,
                    UpperBodyCastStateHash,
                    IsMovingForLayeredAction(GetWorldSpeed()),
                    0.04f))
            {
                return;
            }

            attackPriorityUntil = Time.time + Mathf.Max(0.2f, animationSet.AttackPrioritySeconds);
            castReturnTime = Time.time + Mathf.Max(0.1f, animationSet.Cast.length * 0.9f);
        }

        private void OnDamaged(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability, int amount)
        {
            if (target != combatant || amount <= 0 || dead || animator == null || animationSet == null)
            {
                return;
            }

            if (pendingAttackUntil > 0 || Time.time < nextDamageReactionTime || IsAttackTakingPriority())
            {
                return;
            }

            if (!layeredActionPlayer.Play(
                    DamageStateHash,
                    UpperBodyDamageStateHash,
                    IsMovingForLayeredAction(GetWorldSpeed()),
                    0.04f))
            {
                return;
            }

            nextDamageReactionTime = Time.time + animationSet.DamageReactionCooldownSeconds;
            castReturnTime = Time.time + Mathf.Max(
                0.1f,
                (animationSet.Damage != null ? animationSet.Damage.length : 0.45f) * 0.9f);
        }

        private bool IsAttackTakingPriority()
        {
            if (Time.time < attackPriorityUntil)
            {
                return true;
            }

            if (animator == null)
            {
                return false;
            }

            int actionLayerIndex = layeredActionPlayer.UsingUpperBodyLayer
                ? layeredActionPlayer.UpperBodyLayerIndex
                : 0;
            AnimatorStateInfo currentState = animator.GetCurrentAnimatorStateInfo(actionLayerIndex);
            if (currentState.IsTag("Attack") && currentState.normalizedTime < 0.9f)
            {
                return true;
            }

            return animator.IsInTransition(actionLayerIndex)
                && animator.GetNextAnimatorStateInfo(actionLayerIndex).IsTag("Attack");
        }

        private void OnDied(MMOCombatant deadCombatant)
        {
            if (deadCombatant != combatant)
            {
                return;
            }

            SetDeadState(true);
        }

        private void ResetAfterRespawn()
        {
            dead = false;
            corpseLift = 0f;
            layeredMovementState.Reset();
            nextAttackIndex = 0;
            attackPriorityUntil = 0f;
            castReturnTime = 0f;
            nextDamageReactionTime = 0f;
            lastPosition = transform.position;

            if (animator == null)
            {
                return;
            }

            animator.ResetTrigger(Attack1Hash);
            animator.ResetTrigger(Attack2Hash);
            animator.ResetTrigger(DamageHash);
            animator.ResetTrigger(DeathHash);
            layeredActionPlayer.Reset();
            animator.SetBool(DeadHash, false);
            animator.SetFloat(MoveSpeedHash, 0f);
            animator.SetFloat(ActionSpeedHash, 1f);

            if (animator.HasState(0, LocomotionHash))
            {
                animator.Play(LocomotionHash, 0, 0f);
            }
            else
            {
                animator.Rebind();
                animator.Update(0f);
            }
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

            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }

            if (locomotionSource == null)
            {
                locomotionSource = ResolveLocomotionSource();
            }

            if (abilitySystem == null)
            {
                abilitySystem = GetComponent<MMOAbilitySystem>();
            }

            if (combatant == null)
            {
                combatant = GetComponent<MMOCombatant>();
            }
        }

        private IMMOCreatureLocomotionSource ResolveLocomotionSource()
        {
            if (locomotionSourceBehaviour is IMMOCreatureLocomotionSource configuredSource)
            {
                return configuredSource;
            }

            MonoBehaviour[] behaviours = GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != this && behaviours[i] is IMMOCreatureLocomotionSource source)
                {
                    locomotionSourceBehaviour = behaviours[i];
                    return source;
                }
            }

            return null;
        }

        private bool IsMovingForLayeredAction(float worldSpeed)
        {
            if (enemy) return !dead && worldSpeed > .03f;
            return !dead
                && animationSet != null
                && layeredMovementState.Evaluate(
                    worldSpeed,
                    Time.time,
                    animationSet.LayeredMovementPolicy);
        }

        private void OnValidate()
        {
            locomotionSource = null;
            EnsureReferences();
            if (!Application.isPlaying)
            {
                ApplyAnimationSet();
            }
        }
    }
}
