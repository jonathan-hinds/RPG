using System.Collections.Generic;
using System;
using System.Collections;
using RPGClone.Buffs;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Enemies;
using RPGClone.Player;
using RPGClone.Services;
using RPGClone.Vfx;
using UnityEngine;
using UnityEngine.AI;

namespace RPGClone.Abilities
{
    [RequireComponent(typeof(MMOCharacterIdentity))]
    [RequireComponent(typeof(MMOCombatant))]
    public sealed class MMOAbilitySystem : MonoBehaviour
    {
        [SerializeField] private List<MMOAbilityDefinition> startingAbilities = new();
        [SerializeField, Min(0f)] private float castKnockbackSeconds = 0.5f;
        [SerializeField, Min(0f)] private float maxCastKnockbackSeconds = 2f;

        private readonly Dictionary<MMOAbilityDefinition, float> cooldownReadyTimes = new();
        private MMOCharacterIdentity identity;
        private MMOCombatant combatant;
        private ActiveCast activeCast;
        private ActiveCharge activeCharge;
        internal float ChargeElapsed => activeCharge == null ? -1f : Time.time - activeCharge.Started;
        private ReplicatedCastPresentation replicatedCast;

        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity, string> AbilityFailed;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity> AbilityUsed;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity, float> CastStarted;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity, float> CastProgressed;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity, float> CastTimingChanged;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity, string> CastInterrupted;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity> CastCompleted;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity, Vector3, bool> AbilityReleased;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity> ChargeStarted;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity, float> ChargeImpactStarted;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition, MMOCharacterIdentity> ChargeCompleted;
        public event Action<MMOAbilitySystem, MMOAbilityDefinition> AbilityLearned;

        public IReadOnlyList<MMOAbilityDefinition> KnownAbilities => startingAbilities;
        public bool IsCasting => activeCast != null || activeCharge != null || replicatedCast != null;
        public MMOAbilityDefinition CurrentCastAbility => activeCast != null ? activeCast.Ability : replicatedCast?.Ability;
        public MMOCharacterIdentity CurrentCastTarget => activeCast != null ? activeCast.Target : replicatedCast?.Target;
        public bool CurrentCastHasGroundTarget => activeCast != null ? activeCast.HasGroundTarget : replicatedCast != null && replicatedCast.HasGroundTarget;
        public Vector3 CurrentCastGroundTargetPosition => activeCast != null && activeCast.HasGroundTarget
            ? activeCast.GroundTargetPosition
            : replicatedCast != null && replicatedCast.HasGroundTarget
                ? replicatedCast.GroundTargetPosition
                : transform.position;
        public float CurrentCastDuration => activeCast != null ? activeCast.Duration : replicatedCast != null ? replicatedCast.Duration : 0f;
        public float CurrentCastNormalized => activeCast != null
            ? Mathf.Clamp01((Time.time - activeCast.StartTime + activeCast.LostChannelTime) / activeCast.Duration)
            : replicatedCast != null
                ? Mathf.Clamp01((Time.time - replicatedCast.StartTime) / replicatedCast.Duration)
                : 0f;
        public MMOCharacterIdentity Identity
        {
            get
            {
                EnsureInitialized();
                return identity;
            }
        }

        public MMOCombatant Combatant
        {
            get
            {
                EnsureInitialized();
                return combatant;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
            EnsureVfxController();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            if (combatant != null)
            {
                combatant.DirectHit -= OnDamaged;
                combatant.DirectHit += OnDamaged;
                combatant.CriticalDamageDealt -= OnCriticalDamageDealt;
                combatant.CriticalDamageDealt += OnCriticalDamageDealt;
            }
        }

        private void OnDisable()
        {
            if (combatant != null)
            {
                combatant.DirectHit -= OnDamaged;
                combatant.CriticalDamageDealt -= OnCriticalDamageDealt;
            }
        }

        private void Update()
        {
            UpdateCast();
            UpdateReplicatedCastPresentation();
        }

        public bool KnowsAbility(MMOAbilityDefinition ability)
        {
            return ability != null && startingAbilities.Contains(ability);
        }

        public void LearnAbility(MMOAbilityDefinition ability)
        {
            if (ability != null && !startingAbilities.Contains(ability))
            {
                startingAbilities.Add(ability);
                AbilityLearned?.Invoke(this, ability);
            }
        }

        public void ReplaceKnownAbilities(IEnumerable<MMOAbilityDefinition> abilities)
        {
            startingAbilities.Clear();
            // Keep cooldowns for abilities that remain owned when a server
            // snapshot refreshes the presentation's known-ability list.
            activeCast = null;
            activeCharge = null;

            if (abilities == null)
            {
                return;
            }

            foreach (MMOAbilityDefinition ability in abilities)
            {
                if (ability != null && !startingAbilities.Contains(ability))
                {
                    startingAbilities.Add(ability);
                }
            }
        }

        internal bool RejectShot(MMOAbilityDefinition ability, MMOCharacterIdentity target)
            => Fail(ability, target, IsCasting ? "Already casting." : "Equip a wand in your ranged slot.", out _);

        public bool TryUseAbility(MMOAbilityDefinition ability, MMOCharacterIdentity target, out string failureReason)
        {
            EnsureInitialized();
            failureReason = string.Empty;
            if (ability != null && ability.IsWandShot)
            {
                if (!TryGetComponent(out MMOAutoAttackController attacks)) return false;
                if (!attacks.ReleasingShot) return attacks.StartAutoAttack(target, ability);
            }
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
                return ability != null && RPGClone.Multiplayer.MMORealmCommands.Send("ability.use", ability.AbilityId,
                    target: RPGClone.Multiplayer.MMORealmCommandRouter.TargetId(target));
            if (ability == null)
            {
                return Fail(null, target, "No ability was provided.", out failureReason);
            }

            if (!KnowsAbility(ability))
            {
                return Fail(ability, target, $"{identity.DisplayName} does not know {ability.DisplayName}.", out failureReason);
            }

            if (combatant == null || !combatant.IsAlive || combatant.IsPetrified)
            {
                return Fail(ability, target, $"{identity.DisplayName} cannot act.", out failureReason);
            }

            if (activeCast != null || activeCharge != null)
            {
                return Fail(ability, target, "Another action is in progress.", out failureReason);
            }

            if (ability.IsStance)
            {
                var buffs = GetComponent<MMOCharacterBuffController>();
                if (IsOnCooldown(ability, out _))
                    return Fail(ability, identity, "Protective Stance is not ready yet.", out failureReason);
                bool exiting = buffs && buffs.FindBuff(ability.AbilityId) != null;
                if (!exiting && StanceFailure() is string error)
                    return Fail(ability, identity, error, out failureReason);
                if (!MMOGameplaySessionService.IsHostAuthority) return false;
                if (!buffs) buffs = gameObject.AddComponent<MMOCharacterBuffController>();
                buffs.SetStance(exiting ? null : ability);
                return true;
            }

            MMOCharacterIdentity resolvedTarget = ResolveTarget(ability, target);
            if (ability.TargetType == MMOAbilityTargetType.Friendly && ability.CastOnSelfWhenFriendlyTargetInvalid && !IsFriendlyTarget(resolvedTarget))
            {
                resolvedTarget = identity;
            }

            if (ability.TargetType == MMOAbilityTargetType.Hostile && resolvedTarget == null)
            {
                resolvedTarget = target;
            }

            return TryPrepareAbility(ability, resolvedTarget, out failureReason, out MMOCombatant targetCombatant)
                ? StartOrExecuteAbility(ability, resolvedTarget, targetCombatant, out failureReason)
                : false;
        }

        public bool TryUseAbilityAtPosition(MMOAbilityDefinition ability, Vector3 targetPosition, out string failureReason)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
            {
                failureReason = string.Empty;
                return ability != null && RPGClone.Multiplayer.MMORealmCommands.Send("ability.use", ability.AbilityId, flag: true, position: targetPosition);
            }
            EnsureInitialized();
            failureReason = string.Empty;
            if (ability == null)
            {
                return Fail(null, null, "No ability was provided.", out failureReason);
            }

            if (!ability.RequiresGroundTarget)
            {
                return Fail(ability, null, $"{ability.DisplayName} does not target the ground.", out failureReason);
            }

            if (!KnowsAbility(ability))
            {
                return Fail(ability, null, $"{identity.DisplayName} does not know {ability.DisplayName}.", out failureReason);
            }

            if (combatant == null || !combatant.IsAlive || combatant.IsPetrified)
            {
                return Fail(ability, null, $"{identity.DisplayName} cannot act.", out failureReason);
            }

            if (activeCast != null || activeCharge != null)
            {
                return Fail(ability, null, "Another action is in progress.", out failureReason);
            }

            return TryPrepareGroundAbility(ability, targetPosition, out failureReason)
                ? StartOrExecuteGroundAbility(ability, targetPosition, out failureReason)
                : false;
        }

        private bool StartOrExecuteAbility(MMOAbilityDefinition ability, MMOCharacterIdentity resolvedTarget, MMOCombatant targetCombatant, out string failureReason)
        {
            failureReason = string.Empty;
            if (TryGetChargeEffect(ability, out MMOAbilityEffectDefinition chargeEffect))
            {
                return TryStartChargeAbility(ability, resolvedTarget, targetCombatant, chargeEffect, out failureReason);
            }

            float duration = ability.CastTimeFor(identity);
            if (duration > 0f)
            {
                activeCast = new ActiveCast(ability, resolvedTarget, targetCombatant, transform.position, Time.time, duration, ability.IsChanneled);
                if (ability.IsChanneled)
                {
                    SpendResourceCost(ability);
                    StartCooldown(ability);
                    AbilityUsed?.Invoke(this, ability, resolvedTarget);
                    AbilityReleased?.Invoke(
                        this,
                        ability,
                        resolvedTarget,
                        resolvedTarget != null ? resolvedTarget.transform.position : transform.position,
                        false);
                    activeCast.AuthorityRouted = TrySubmitHostAuthorityRequest(
                        ability,
                        resolvedTarget,
                        resolvedTarget != null ? resolvedTarget.transform.position : transform.position,
                        false,
                        out _,
                        CombatActionRequestKind.ChannelStart);
                }

                CastStarted?.Invoke(this, ability, resolvedTarget, duration);
                PublishAuthorityEnemyCastEvent(CombatEventType.CastStarted, ability, resolvedTarget, duration);
                return true;
            }

            ExecutePreparedAbility(ability, resolvedTarget, targetCombatant);
            return true;
        }

        private bool StartOrExecuteGroundAbility(MMOAbilityDefinition ability, Vector3 targetPosition, out string failureReason)
        {
            failureReason = string.Empty;
            if (TryGetChargeEffect(ability, out _))
            {
                return Fail(ability, null, "Charge abilities require a target.", out failureReason);
            }

            float duration = ability.CastTimeFor(identity);
            if (duration > 0f)
            {
                activeCast = new ActiveCast(ability, null, null, transform.position, Time.time, duration, ability.IsChanneled, targetPosition, true);
                if (ability.IsChanneled)
                {
                    SpendResourceCost(ability);
                    StartCooldown(ability);
                    AbilityUsed?.Invoke(this, ability, null);
                    AbilityReleased?.Invoke(this, ability, null, targetPosition, true);
                    activeCast.AuthorityRouted = TrySubmitHostAuthorityRequest(
                        ability,
                        null,
                        targetPosition,
                        true,
                        out _,
                        CombatActionRequestKind.ChannelStart);
                }

                CastStarted?.Invoke(this, ability, null, duration);
                PublishAuthorityEnemyCastEvent(CombatEventType.CastStarted, ability, null, duration);
                return true;
            }

            ExecutePreparedGroundAbility(ability, targetPosition);
            return true;
        }

        private bool TryStartChargeAbility(MMOAbilityDefinition ability, MMOCharacterIdentity resolvedTarget, MMOCombatant targetCombatant, MMOAbilityEffectDefinition chargeEffect, out string failureReason)
        {
            if (!TryBuildChargePath(resolvedTarget, out Vector3[] pathCorners))
            {
                return Fail(ability, resolvedTarget, "No valid path found.", out failureReason);
            }

            SpendResourceCost(ability);
            StartCooldown(ability);
            combatant.EngageCombatWith(targetCombatant);

            activeCharge = new ActiveCharge(ability, resolvedTarget, targetCombatant, chargeEffect, pathCorners);
            StartCoroutine(RunCharge(activeCharge));
            ChargeStarted?.Invoke(this, ability, resolvedTarget);
            AbilityUsed?.Invoke(this, ability, resolvedTarget);
            failureReason = string.Empty;
            return true;
        }

        internal bool CanUseOnBar(MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            // The tint is a resource and range hint. Casting still validates the target separately.
            if (!ability || !Identity || !ability.HasRequiredRage(identity) || ability.CalculateManaCost(identity) > identity.Mana.CurrentValue)
                return false;
            if (ability.IsStance) return StanceFailure() == null;
            if (GuardFailure(ability, target) != null) return false;
            if (ability.IsWandShot && !MMOAutoAttackController.EquippedWand(this)) return false;
            if (!target || ability.RequiresGroundTarget || ability.TargetType == MMOAbilityTargetType.Self)
                return true;
            if (ability.TargetType == MMOAbilityTargetType.Friendly && ability.CastOnSelfWhenFriendlyTargetInvalid &&
                !IsFriendlyTarget(target)) return true;
            return IsInAbilityRange(ability, target);
        }

        private string GuardFailure(MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            if (ability.ProtectiveLevel == 0) return null;
            if (StanceFailure() is string reason) return reason;
            if (identity.Level < ability.ProtectiveLevel) return $"Requires level {ability.ProtectiveLevel}.";
            if (!TryGetComponent(out MMOCharacterBuffController guard) || !guard.Stance)
                return "Requires Protective Stance.";
            if (ability.AbilityId == MMOAbilityDefinition.ReprisalId && !guard.ReprisalReady)
                return "Requires a block within the last 5 seconds.";
            if (ability.AbilityId == MMOAbilityDefinition.ChallengeId && target &&
                (target.Faction != MMOEntityFaction.Hostile || !target.TryGetComponent(out MMOEnemyController enemy)
                 || !enemy.CanReceiveHostileActions))
                return "Challenge requires a hostile creature.";
            return null;
        }

        private string StanceFailure()
        {
            if (!TryGetComponent(out MMOCharacterCustomization character) || character.CharacterClass != MMOPlayableClass.Warrior)
                return "Requires a Warrior.";
            if (identity.Level < 9) return "Requires level 9.";
            return MMOCombatResolver.CanBlock(identity) ? null : "Requires a Shield Equipped";
        }

        private bool TryPrepareAbility(MMOAbilityDefinition ability, MMOCharacterIdentity resolvedTarget, out string failureReason, out MMOCombatant targetCombatant)
        {
            failureReason = string.Empty;
            targetCombatant = null;
            if (GuardFailure(ability, resolvedTarget) is string reason)
                return Fail(ability, resolvedTarget, reason, out failureReason);
            if (ability.RequiresGroundTarget)
            {
                return Fail(ability, null, "Choose an area to target.", out failureReason);
            }

            if (resolvedTarget == null)
            {
                return Fail(ability, null, "You have no target.", out failureReason);
            }

            targetCombatant = resolvedTarget.GetComponent<MMOCombatant>();
            if (targetCombatant == null || !targetCombatant.IsAlive)
            {
                return Fail(ability, resolvedTarget, "Invalid target.", out failureReason);
            }

            if (!IsTargetAllowed(ability, resolvedTarget))
            {
                return Fail(ability, resolvedTarget, "Cannot attack that target.", out failureReason);
            }

            if (!IsInAbilityRange(ability, resolvedTarget))
            {
                return Fail(ability, resolvedTarget, "Target is too far away.", out failureReason);
            }

            if (IsOnCooldown(ability, out float remainingSeconds))
            {
                return Fail(ability, resolvedTarget, $"{ability.DisplayName} is not ready yet.", out failureReason);
            }

            if (ability.CalculateManaCost(identity) > identity.Mana.CurrentValue)
            {
                return Fail(ability, resolvedTarget, "Not enough mana.", out failureReason);
            }

            if (!ability.HasRequiredRage(identity))
            {
                return Fail(ability, resolvedTarget, $"Not enough Rage. Requires {ability.RageCost}.", out failureReason);
            }

            return true;
        }

        private bool TryPrepareGroundAbility(MMOAbilityDefinition ability, Vector3 targetPosition, out string failureReason)
        {
            failureReason = string.Empty;
            if (!IsPositionInRange(targetPosition, ability.Range))
            {
                return Fail(ability, null, "Target area is too far away.", out failureReason);
            }

            if (IsOnCooldown(ability, out _))
            {
                return Fail(ability, null, $"{ability.DisplayName} is not ready yet.", out failureReason);
            }

            if (ability.CalculateManaCost(identity) > identity.Mana.CurrentValue)
            {
                return Fail(ability, null, "Not enough mana.", out failureReason);
            }

            if (!ability.HasRequiredRage(identity))
            {
                return Fail(ability, null, $"Not enough Rage. Requires {ability.RageCost}.", out failureReason);
            }

            return true;
        }

        private void ExecutePreparedAbility(MMOAbilityDefinition ability, MMOCharacterIdentity resolvedTarget, MMOCombatant targetCombatant)
        {
            SpendResourceCost(ability);
            StartCooldown(ability);

            if (ability.HasArea)
            {
                Vector3 center = resolvedTarget != null ? resolvedTarget.transform.position : transform.position;
                AbilityReleased?.Invoke(this, ability, resolvedTarget, center, true);
                PublishAuthorityEnemyAbilityReleased(ability, resolvedTarget, center, true);
                if (TrySubmitHostAuthorityRequest(ability, resolvedTarget, center, true, out _))
                {
                    AbilityUsed?.Invoke(this, ability, resolvedTarget);
                    return;
                }

                ApplyAreaEffects(ability, center);
            }
            else
            {
                Vector3 targetPosition = resolvedTarget != null ? resolvedTarget.transform.position : transform.position;
                AbilityReleased?.Invoke(
                    this,
                    ability,
                    resolvedTarget,
                    targetPosition,
                    false);
                PublishAuthorityEnemyAbilityReleased(ability, resolvedTarget, targetPosition, false);
                if (TrySubmitHostAuthorityRequest(ability, resolvedTarget, targetPosition, false, out _))
                {
                    AbilityUsed?.Invoke(this, ability, resolvedTarget);
                    return;
                }

                if (ability.IsWandShot)
                {
                    var wand = MMOAutoAttackController.EquippedWand(this);
                    MMOProjectileSimulation.Launch(this, ability, resolvedTarget,
                        () => MMOCombatResolver.ApplyWandDamage(combatant, targetCombatant, ability, wand));
                }
                else if (ability.Projectile.Enabled)
                    MMOProjectileSimulation.Launch(this, ability, resolvedTarget, () => ApplyEffects(ability, targetCombatant));
                else ApplyEffects(ability, targetCombatant);
            }

            AbilityUsed?.Invoke(this, ability, resolvedTarget);
        }

        private void ExecutePreparedGroundAbility(MMOAbilityDefinition ability, Vector3 targetPosition)
        {
            SpendResourceCost(ability);
            StartCooldown(ability);

            AbilityReleased?.Invoke(this, ability, null, targetPosition, true);
            PublishAuthorityEnemyAbilityReleased(ability, null, targetPosition, true);
            if (TrySubmitHostAuthorityRequest(ability, null, targetPosition, true, out _))
            {
                AbilityUsed?.Invoke(this, ability, null);
                return;
            }

            ApplyAreaEffects(ability, targetPosition);
            AbilityUsed?.Invoke(this, ability, null);
        }

        public bool IsInAbilityRange(MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            if (ability == null || target == null) return false;
            if (!ability.IsAutoAttack || ability.IsWandShot) return IsInRange(target, ability.Range);

            MMOCharacterIdentity source = Identity;
            float reach = source.Stats != null ? source.Stats.MeleeRange : ability.Range;
            bool withinReach = IsInRange(target, reach);
            if (withinReach || source.Faction != MMOEntityFaction.Player) return withinReach;

            // Measure the gap between the bodies, keeping the full height difference on slopes.
            Vector3 offset = target.transform.position - transform.position;
            float horizontal = new Vector2(offset.x, offset.z).magnitude;
            float gap = Mathf.Max(0f, horizontal - BodyRadius(source) - BodyRadius(target));
            return gap * gap + offset.y * offset.y <= reach * reach;
        }

        private static float BodyRadius(MMOCharacterIdentity character)
        {
            // Only root movement capsules count. Never derive reach from a visual or interaction trigger.
            float radius;
            if (character.TryGetComponent(out CharacterController controller))
                radius = controller.radius;
            else if (character.TryGetComponent(out CapsuleCollider capsule) && !capsule.isTrigger)
                radius = capsule.radius;
            else
                return 0f;

            Vector3 scale = character.transform.lossyScale;
            return Mathf.Min(0.8f, radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)));
        }

        public bool IsInRange(MMOCharacterIdentity target, float range)
        {
            if (target == null)
            {
                return false;
            }

            float sqrRange = range * range;
            return (target.transform.position - transform.position).sqrMagnitude <= sqrRange;
        }

        public bool IsPositionInRange(Vector3 targetPosition, float range)
        {
            Vector3 offset = targetPosition - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= range * range;
        }

        public bool IsOnCooldown(MMOAbilityDefinition ability, out float remainingSeconds)
        {
            remainingSeconds = GetCooldownRemaining(ability);
            return remainingSeconds > 0f;
        }

        private const float GlobalCooldown = 1.5f;
        private float globalReadyTime;

        private bool UsesGlobalCooldown(MMOAbilityDefinition ability) =>
            identity && identity.Faction == MMOEntityFaction.Player && !ability.IsAutoAttack &&
            !ability.IsStance && ability.AbilityId is not ("orc_blood_fury" or "troll_regeneration" or "track_herbs");

        public float GetCooldownRemaining(MMOAbilityDefinition ability)
        {
            if (!ability) return 0;
            if (ability.IsStance && TryGetComponent(out MMOCharacterBuffController guard))
                return guard.SwitchRemaining;
            cooldownReadyTimes.TryGetValue(ability, out float ready);
            if (UsesGlobalCooldown(ability)) ready = Mathf.Max(ready, globalReadyTime);
            return Mathf.Max(0f, ready - Time.time);
        }

        public float GetCooldownNormalized(MMOAbilityDefinition ability)
        {
            if (!ability) return 0;
            if (ability.IsStance && ability.CooldownSeconds > 0)
                return Mathf.Clamp01(GetCooldownRemaining(ability) / ability.CooldownSeconds);
            float own = ability.CooldownSeconds > 0 && cooldownReadyTimes.TryGetValue(ability, out float ready)
                ? (ready - Time.time) / ability.CooldownSeconds : 0;
            float global = UsesGlobalCooldown(ability) ? (globalReadyTime - Time.time) / GlobalCooldown : 0;
            return Mathf.Clamp01(Mathf.Max(own, global));
        }

        public void ResetCooldown(MMOAbilityDefinition ability)
        {
            if (ability != null)
            {
                cooldownReadyTimes.Remove(ability);
            }
        }

        public void PlayReplicatedCastStarted(
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            float durationSeconds,
            Vector3 groundTargetPosition = default,
            bool hasGroundTarget = false)
        {
            if (ability == null)
            {
                return;
            }

            float duration = Mathf.Max(0.01f, durationSeconds);
            if (replicatedCast != null && replicatedCast.Ability == ability)
            {
                replicatedCast.Target = target;
                replicatedCast.Duration = duration;
                replicatedCast.GroundTargetPosition = groundTargetPosition;
                replicatedCast.HasGroundTarget = hasGroundTarget;
                return;
            }

            replicatedCast = new ReplicatedCastPresentation(ability, target, Time.time, duration, groundTargetPosition, hasGroundTarget);
            CastStarted?.Invoke(this, ability, target, Mathf.Max(0.01f, durationSeconds));
        }

        public void ApplyReplicatedCastSnapshot(
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            float durationSeconds,
            float normalizedProgress)
        {
            if (ability == null || durationSeconds <= 0f)
            {
                if (replicatedCast != null)
                {
                    PlayReplicatedCastInterrupted(replicatedCast.Ability, replicatedCast.Target, "Casting stopped.");
                }

                return;
            }

            float duration = Mathf.Max(0.01f, durationSeconds);
            float synchronizedStartTime = Time.time - Mathf.Clamp01(normalizedProgress) * duration;
            if (replicatedCast != null && replicatedCast.Ability == ability)
            {
                replicatedCast.Target = target;
                replicatedCast.Duration = duration;
                replicatedCast.StartTime = synchronizedStartTime;
                return;
            }

            replicatedCast = new ReplicatedCastPresentation(ability, target, synchronizedStartTime, duration, Vector3.zero, false);
            CastStarted?.Invoke(this, ability, target, duration);
            CastProgressed?.Invoke(this, ability, target, normalizedProgress);
        }

        public void PlayReplicatedCastInterrupted(
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            string reason)
        {
            MMOAbilityDefinition interruptedAbility = replicatedCast != null ? replicatedCast.Ability : ability;
            MMOCharacterIdentity interruptedTarget = replicatedCast != null ? replicatedCast.Target : target;
            replicatedCast = null;
            if (interruptedAbility != null)
            {
                CastInterrupted?.Invoke(this, interruptedAbility, interruptedTarget, reason);
            }
        }

        public void PlayReplicatedAbilityReleased(
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            Vector3 targetPosition,
            bool hasGroundTarget)
        {
            if (ability == null)
            {
                return;
            }

            if (RPGClone.Multiplayer.MMONetcodeSessionService.IsClientOnly) StartCooldown(ability);
            AbilityReleased?.Invoke(this, ability, target, targetPosition, hasGroundTarget);
            AbilityUsed?.Invoke(this, ability, target);
        }

        public void PlayReplicatedCastCompleted(MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            if (ability == null)
            {
                return;
            }

            replicatedCast = null;
            CastCompleted?.Invoke(this, ability, target);
        }

        public void PlayReplicatedChargeStarted(MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            if (ability == null)
            {
                return;
            }

            StartCooldown(ability);
            if (TryGetComponent(out MMOPlayerLocomotionAnimator motion) && (!TryGetComponent(out MMOPlayerMotor motor) || !motor.enabled))
                motion.SetRemoteCharge(true);
            ChargeStarted?.Invoke(this, ability, target);
            AbilityUsed?.Invoke(this, ability, target);
        }

        public void PlayReplicatedChargeImpactStarted(
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            float impactDelaySeconds)
        {
            if (ability != null)
            {
                if (TryGetComponent(out MMOPlayerLocomotionAnimator motion)) motion.SetRemoteCharge(false);
                ChargeImpactStarted?.Invoke(this, ability, target, Mathf.Max(0f, impactDelaySeconds));
            }
        }

        public void PlayReplicatedChargeCompleted(MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            if (ability != null)
            {
                if (TryGetComponent(out MMOPlayerLocomotionAnimator motion)) motion.SetRemoteCharge(false);
                ChargeCompleted?.Invoke(this, ability, target);
            }
        }

        public MMOAbilityDefinition FindKnownAbilityById(string abilityId)
        {
            return FindKnownAbility(abilityId);
        }

        internal void InterruptForPetrify()
        {
            activeCharge = null; // RunCharge restores the motor and skips its pending impact.
            CancelActiveCast("Petrified.");
        }

        public void CancelActiveCast(string reason)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
            {
                RPGClone.Multiplayer.MMORealmCommands.Send("ability.cancel");
                return;
            }
            if (activeCast != null)
            {
                InterruptCast(string.IsNullOrWhiteSpace(reason) ? "Casting interrupted." : reason);
            }
        }

        public bool TryResolveAuthorityRequest(CombatActionRequest request, MMOCharacterIdentity target, out string failureReason)
        {
            EnsureInitialized();
            failureReason = string.Empty;
            if (!combatant || !combatant.IsAlive || combatant.IsPetrified) { failureReason = "Cannot act."; return false; }
            if (request == null || string.IsNullOrWhiteSpace(request.abilityId))
            {
                failureReason = "Invalid combat request.";
                return false;
            }

            MMOAbilityDefinition ability = FindKnownAbility(request.abilityId);
            if (ability == null)
            {
                failureReason = $"{identity.DisplayName} does not know the requested ability.";
                return false;
            }

            if (ability.ProtectiveLevel > 0 && request.hasGroundTarget)
            {
                failureReason = "Invalid ground target.";
                return false;
            }
            if (ability.IsStance)
                return !request.hasGroundTarget && TryUseAbility(ability, null, out failureReason);
            if (ability.IsWandShot)
                return !request.hasGroundTarget && GetComponent<MMOAutoAttackController>().StartAutoAttack(target, ability);

            if (request.requestKind == CombatActionRequestKind.ChannelCancel)
            {
                if (activeCast != null && activeCast.Ability == ability && activeCast.IsChanneled)
                {
                    InterruptCast("Channel canceled by the casting player.");
                }

                return true;
            }

            if (request.hasGroundTarget)
            {
                Vector3 groundTarget = request.requestedTargetPosition.ToVector3();
                if (!TryPrepareGroundAbility(ability, groundTarget, out failureReason))
                {
                    return false;
                }

                if (request.requestKind == CombatActionRequestKind.ChannelStart)
                {
                    if (!ability.IsChanneled)
                    {
                        failureReason = $"{ability.DisplayName} is not a channeled ability.";
                        return false;
                    }

                    return StartOrExecuteGroundAbility(ability, groundTarget, out failureReason);
                }

                ExecutePreparedGroundAbility(ability, groundTarget);
                return true;
            }

            MMOCharacterIdentity resolvedTarget = ResolveTarget(ability, target);
            if (ability.TargetType == MMOAbilityTargetType.Hostile && resolvedTarget == null)
            {
                resolvedTarget = target;
            }

            if (!TryPrepareAbility(ability, resolvedTarget, out failureReason, out MMOCombatant targetCombatant))
            {
                return false;
            }

            if (request.requestKind == CombatActionRequestKind.ChannelStart)
            {
                if (!ability.IsChanneled)
                {
                    failureReason = $"{ability.DisplayName} is not a channeled ability.";
                    return false;
                }

                return StartOrExecuteAbility(ability, resolvedTarget, targetCombatant, out failureReason);
            }

            if (request.requestKind == CombatActionRequestKind.ChargeImpact)
            {
                if (!TryGetChargeEffect(ability, out MMOAbilityEffectDefinition chargeEffect))
                {
                    failureReason = $"{ability.DisplayName} has no charge impact effect.";
                    return false;
                }

                if (!IsInRange(resolvedTarget, chargeEffect.ChargeStopDistance + 0.75f))
                {
                    failureReason = "Charge impact target is out of range.";
                    return false;
                }

                SpendResourceCost(ability);
                StartCooldown(ability);
                MMOCombatResolver.ApplyAbilityDamage(combatant, targetCombatant, ability, chargeEffect, chargeEffect.CalculateAmount(identity));
                return true;
            }

            if (ability.IsChanneled || TryGetChargeEffect(ability, out _))
            {
                failureReason = $"{ability.DisplayName} requires a specialized authority request.";
                return false;
            }

            ExecutePreparedAbility(ability, resolvedTarget, targetCombatant);
            return true;
        }

        private void SpendResourceCost(MMOAbilityDefinition ability)
        {
            if (ability && ability.AbilityId == MMOAbilityDefinition.ReprisalId)
                GetComponent<MMOCharacterBuffController>().ConsumeReprisal();
            // Preparation validates every cast path immediately before this debit.
            // The cost belongs to the action, including a miss or a multi-target cast.
            if (ability && ability.RageCost > 0)
                identity.Rage.TrySpend(ability.RageCost);
            int manaCost = ability != null ? ability.CalculateManaCost(identity) : 0;
            if (manaCost > 0)
            {
                identity.Mana.SetCurrent(identity.Mana.CurrentValue - manaCost);
                if (identity.TryGetComponent(out MMOCharacterRegeneration regeneration))
                    regeneration.RecordManaSpend();
            }
        }

        private void StartCooldown(MMOAbilityDefinition ability)
        {
            // Casts occupy the caster already. Only instant releases start a fresh lock.
            if (ability && ability.CastTimeSeconds <= 0 && UsesGlobalCooldown(ability))
                globalReadyTime = Time.time + GlobalCooldown;
            if (ability != null && ability.CooldownSeconds > 0f)
            {
                float ready = Time.time + ability.CooldownSeconds;
                cooldownReadyTimes[ability] = ready;
                // Both ranks use the recovery time of the Bash that was used.
                if (ability.AbilityId is "warrior_bash" or "warrior_bash_rank2")
                    foreach (var known in startingAbilities)
                        if (known && known.AbilityId is "warrior_bash" or "warrior_bash_rank2")
                            cooldownReadyTimes[known] = ready;
            }
        }

        private MMOCharacterIdentity ResolveTarget(MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            return ability.TargetType == MMOAbilityTargetType.Self ? identity : target;
        }

        private bool IsFriendlyTarget(MMOCharacterIdentity target)
        {
            return target != null && MMOFactionRules.CanAssist(identity, target);
        }

        private bool IsTargetAllowed(MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            return ability.TargetType switch
            {
                MMOAbilityTargetType.Self => target == identity,
                MMOAbilityTargetType.Friendly => MMOFactionRules.CanAssist(identity, target),
                MMOAbilityTargetType.Hostile => MMOFactionRules.CanDamage(identity, target),
                MMOAbilityTargetType.AnyCharacter => target != null,
                _ => false
            };
        }

        private void ApplyEffects(MMOAbilityDefinition ability, MMOCombatant target)
        {
            if (ability.AbilityId == MMOAbilityDefinition.ChallengeId)
            {
                target.GetComponent<MMOEnemyController>().Challenge(identity);
                return;
            }
            bool appliedTemporaryModifiers = false;
            bool appliedPeriodicEffect = false;
            foreach (MMOAbilityEffectDefinition effect in ability.Effects)
            {
                if (effect.EffectType == MMOAbilityEffectType.Petrify)
                {
                    if (MMOGameplaySessionService.IsHostAuthority)
                    {
                        var buffs = target.GetComponent<MMOCharacterBuffController>() ??
                            target.gameObject.AddComponent<MMOCharacterBuffController>();
                        if (!MMOCombatResolver.TrySpellContact(combatant, target, ability)) return;
                        buffs.TryPetrify(combatant, ability, effect, UnityEngine.Random.value);
                    }
                    continue;
                }

                if (effect.EffectType == MMOAbilityEffectType.TemporaryStatModifier)
                {
                    if (!appliedTemporaryModifiers)
                    {
                        MMOCharacterBuffController buffController = target.GetComponent<MMOCharacterBuffController>();
                        if (buffController == null)
                        {
                            buffController = target.gameObject.AddComponent<MMOCharacterBuffController>();
                        }

                        appliedTemporaryModifiers = buffController.ApplyTemporaryModifiers(ability, combatant);
                    }

                    continue;
                }

                if (effect.EffectType == MMOAbilityEffectType.PeriodicDamage || effect.IsPeriodicHeal)
                {
                    MMOCharacterBuffController buffController = target.GetComponent<MMOCharacterBuffController>();
                    if (buffController == null)
                    {
                        buffController = target.gameObject.AddComponent<MMOCharacterBuffController>();
                    }

                    buffController.ApplyBuff(MMOBuffApplication.FromAbility(ability, effect, combatant));
                    appliedPeriodicEffect = true;
                    continue;
                }

                if (effect.EffectType == MMOAbilityEffectType.Charge)
                {
                    continue;
                }

                if (ShouldUseWeaponResolution(ability, effect))
                {
                    // A missed, dodged or fully blocked strike cannot leave an on-hit bleed.
                    if (MMOCombatResolver.ApplyWeaponDamage(combatant, target, ability, effect) <= 0 || !target.IsAlive)
                        break;
                    continue;
                }

                int amount = effect.CalculateAmount(identity);
                if (effect.EffectType == MMOAbilityEffectType.Heal)
                    target.ApplyHeal(combatant, ability, amount);
                else if (MMOCombatResolver.ApplyAbilityDamage(combatant, target, ability, effect, amount) <= 0 || !target.IsAlive)
                    break; // No periodic damage or snare after a miss.
            }

            if (appliedTemporaryModifiers || appliedPeriodicEffect)
            {
                PublishBuffAppliedEvent(ability, target);
            }
        }

        private void PublishBuffAppliedEvent(MMOAbilityDefinition ability, MMOCombatant target)
        {
            if (!MMOGameplaySessionService.IsHostAuthority || ability == null || target == null)
            {
                return;
            }

            CombatEventRecord record = CombatEventRecord.Create(CombatEventType.BuffApplied);
            record.sessionId = MMOGameplaySessionService.SessionId ?? string.Empty;
            record.abilityId = ability.AbilityId;
            record.targetPosition = new Vector3SaveData(target.transform.position);
            PopulateCombatEndpoint(record, combatant, true);
            PopulateCombatEndpoint(record, target, false);
            MMOCombatEventStream.PublishCombatEvent(record, combatant, target, ability);
        }

        private void ApplyAreaEffects(MMOAbilityDefinition ability, Vector3 center)
        {
            float radius = Mathf.Max(0.1f, ability.AreaRadius);
            float sqrRadius = radius * radius;
            foreach (MMOCombatant candidate in MMOCombatant.ActiveCombatants)
            {
                if (candidate == null || !candidate.IsAlive || candidate.Identity == null)
                {
                    continue;
                }

                Vector3 offset = candidate.transform.position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > sqrRadius || !IsAreaTargetAllowed(ability, candidate.Identity))
                {
                    continue;
                }

                ApplyEffects(ability, candidate);
            }
        }

        private void ApplyAreaEffect(MMOAbilityDefinition ability, MMOAbilityEffectDefinition effect, Vector3 center, int amount)
        {
            float radius = Mathf.Max(0.1f, ability.AreaRadius);
            float sqrRadius = radius * radius;
            foreach (MMOCombatant candidate in MMOCombatant.ActiveCombatants)
            {
                if (candidate == null || !candidate.IsAlive || candidate.Identity == null)
                {
                    continue;
                }

                Vector3 offset = candidate.transform.position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > sqrRadius || !IsAreaTargetAllowed(ability, candidate.Identity))
                {
                    continue;
                }

                if (effect.EffectType == MMOAbilityEffectType.Heal)
                {
                    candidate.ApplyHeal(combatant, ability, amount);
                }
                else
                {
                    MMOCombatResolver.ApplyAbilityDamage(combatant, candidate, ability, effect, amount);
                }
            }
        }

        private bool IsAreaTargetAllowed(MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            if (target == null)
            {
                return false;
            }

            return ability.AreaTargetFilter switch
            {
                MMOAbilityAreaTargetFilter.Hostile => MMOFactionRules.CanDamage(identity, target),
                MMOAbilityAreaTargetFilter.Friendly => MMOFactionRules.CanAssist(identity, target),
                MMOAbilityAreaTargetFilter.AnyCharacter => true,
                _ => false
            };
        }

        private static bool ShouldUseWeaponResolution(MMOAbilityDefinition ability, MMOAbilityEffectDefinition effect)
        {
            return effect.EffectType == MMOAbilityEffectType.Damage
                && effect.DamageSchool == MMODamageSchool.Physical
                && (ability.IsAutoAttack || effect.AmountSource == MMOAbilityAmountSource.WeaponDamage);
        }

        private bool TryGetChargeEffect(MMOAbilityDefinition ability, out MMOAbilityEffectDefinition chargeEffect)
        {
            foreach (MMOAbilityEffectDefinition effect in ability.Effects)
            {
                if (effect.EffectType == MMOAbilityEffectType.Charge)
                {
                    chargeEffect = effect;
                    return true;
                }
            }

            chargeEffect = null;
            return false;
        }

        private bool TryBuildChargePath(MMOCharacterIdentity target, out Vector3[] pathCorners)
        {
            pathCorners = Array.Empty<Vector3>();
            if (target == null)
            {
                return false;
            }

            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit startHit, 4f, NavMesh.AllAreas)
                || !NavMesh.SamplePosition(target.transform.position, out NavMeshHit targetHit, 4f, NavMesh.AllAreas))
            {
                return false;
            }

            NavMeshPath path = new();
            if (!NavMesh.CalculatePath(startHit.position, targetHit.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete
                || path.corners == null
                || path.corners.Length == 0)
            {
                return false;
            }

            pathCorners = path.corners;
            return true;
        }

        private IEnumerator RunCharge(ActiveCharge charge)
        {
            MMOPlayerMotor playerMotor = GetComponent<MMOPlayerMotor>();
            bool restorePlayerMotor = playerMotor != null && playerMotor.enabled;
            if (restorePlayerMotor)
            {
                playerMotor.ResetForCharge();
                playerMotor.enabled = false;
            }

            CharacterController characterController = GetComponent<CharacterController>();
            int cornerIndex = charge.Corners.Length > 1 ? 1 : 0;

            // A blocked path or a fleeing target cannot take the motor away indefinitely.
            while (activeCharge == charge && ChargeElapsed < 4f && charge.Target != null
                && charge.TargetCombatant != null && charge.TargetCombatant.IsAlive)
            {
                float stopDistance = charge.Effect.ChargeStopDistance;
                Vector3 toTarget = charge.Target.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude <= stopDistance * stopDistance)
                {
                    break;
                }

                Vector3 destination = cornerIndex < charge.Corners.Length ? charge.Corners[cornerIndex] : charge.Target.transform.position;
                Vector3 toDestination = destination - transform.position;
                toDestination.y = 0f;
                if (toDestination.sqrMagnitude <= 0.04f)
                {
                    cornerIndex++;
                    continue;
                }

                Vector3 planarDirection = toDestination.normalized;
                float step = charge.Effect.ChargeSpeed * Time.deltaTime;
                // Corners describe the route. Their elevation can be an entire hillside away.
                float travel = Mathf.Min(step, toDestination.magnitude, toTarget.magnitude - stopDistance);
                int groundMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask(MMOCharacterCollisionPolicy.CharacterLayerName);
                bool blocked = false;
                while (travel > .001f)
                {
                    float stride = Mathf.Min(.35f, travel);
                    Vector3 delta = planarDirection * stride;
                    Vector3 probe = transform.position + delta + Vector3.up * .75f;
                    if (!Physics.Raycast(probe, Vector3.down, out var ground, 1.6f, groundMask,
                            QueryTriggerInteraction.Ignore) || ground.normal.y < .5f)
                    {
                        blocked = true;
                        break;
                    }
                    delta.y = ground.point.y - transform.position.y - .05f;
                    MoveChargeStep(characterController, delta);
                    travel -= stride;
                }
                if (blocked) break;
                FaceChargeDirection(planarDirection);
                yield return null;
            }

            if (activeCharge == charge && charge.TargetCombatant != null && charge.TargetCombatant.IsAlive && IsInRange(charge.Target, charge.Effect.ChargeStopDistance + 0.25f))
            {
                float impactDelaySeconds = charge.Effect.ChargeImpactDelaySeconds;
                ChargeImpactStarted?.Invoke(this, charge.Ability, charge.Target, impactDelaySeconds);
                if (impactDelaySeconds > 0f)
                {
                    yield return new WaitForSeconds(impactDelaySeconds);
                }

                if (activeCharge == charge && charge.TargetCombatant != null && charge.TargetCombatant.IsAlive)
                {
                    int amount = charge.Effect.CalculateAmount(identity);
                    if (!TrySubmitHostAuthorityRequest(
                            charge.Ability,
                            charge.Target,
                            charge.Target.transform.position,
                            false,
                            out _,
                            CombatActionRequestKind.ChargeImpact))
                    {
                        MMOCombatResolver.ApplyAbilityDamage(combatant, charge.TargetCombatant, charge.Ability, charge.Effect, amount);
                    }

                    ChargeCompleted?.Invoke(this, charge.Ability, charge.Target);
                }
            }

            if (restorePlayerMotor && playerMotor != null)
            {
                playerMotor.enabled = true;
            }

            if (activeCharge == charge)
            {
                activeCharge = null;
            }
        }

        private void MoveChargeStep(CharacterController characterController, Vector3 delta)
        {
            if (characterController != null && characterController.enabled)
            {
                characterController.Move(delta);
                return;
            }

            transform.position += delta;
        }

        private void FaceChargeDirection(Vector3 planarDirection)
        {
            if (planarDirection.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            transform.rotation = Quaternion.LookRotation(planarDirection, Vector3.up);
        }

        private void UpdateCast()
        {
            if (activeCast == null)
            {
                return;
            }

            if (activeCast.Ability.InterruptOnMovement && (transform.position - activeCast.StartPosition).sqrMagnitude > 0.0004f)
            {
                InterruptCast("Casting interrupted.");
                return;
            }

            // Preserve work already done when a casting slow is applied or expires.
            if (!activeCast.IsChanneled)
            {
                float duration = Mathf.Max(.01f, activeCast.Ability.CastTimeFor(identity));
                if (!Mathf.Approximately(duration, activeCast.Duration))
                {
                    activeCast.StartTime = Time.time - CurrentCastNormalized * duration;
                    activeCast.Duration = duration;
                    CastTimingChanged?.Invoke(this, activeCast.Ability, activeCast.Target, duration);
                }
            }

            if (activeCast.IsChanneled)
            {
                if (!TryValidateChannel(activeCast, out string channelFailureReason))
                {
                    InterruptCast(channelFailureReason);
                    return;
                }

                TickChanneledEffects(activeCast);
                CastProgressed?.Invoke(this, activeCast.Ability, activeCast.Target, CurrentCastNormalized);
                if (Time.time - activeCast.StartTime + activeCast.LostChannelTime < activeCast.Duration)
                {
                    return;
                }

                MMOAbilityDefinition completedChannel = activeCast.Ability;
                MMOCharacterIdentity channelTarget = activeCast.Target;
                activeCast = null;
                CastCompleted?.Invoke(this, completedChannel, channelTarget);
                PublishAuthorityEnemyCastEvent(CombatEventType.CastCompleted, completedChannel, channelTarget, 0f);
                return;
            }

            CastProgressed?.Invoke(this, activeCast.Ability, activeCast.Target, CurrentCastNormalized);
            if (Time.time - activeCast.StartTime < activeCast.Duration)
            {
                return;
            }

            MMOAbilityDefinition ability = activeCast.Ability;
            MMOCharacterIdentity target = activeCast.Target;
            Vector3 groundTargetPosition = activeCast.GroundTargetPosition;
            bool hasGroundTarget = activeCast.HasGroundTarget;
            activeCast = null;

            if (hasGroundTarget)
            {
                if (!TryPrepareGroundAbility(ability, groundTargetPosition, out string groundFailureReason))
                {
                    NotifyCastInterrupted(ability, null, groundFailureReason);
                    return;
                }

                ExecutePreparedGroundAbility(ability, groundTargetPosition);
                CastCompleted?.Invoke(this, ability, null);
                PublishAuthorityEnemyCastEvent(CombatEventType.CastCompleted, ability, null, 0f);
                return;
            }

            if (!TryPrepareAbility(ability, target, out string failureReason, out MMOCombatant targetCombatant))
            {
                NotifyCastInterrupted(ability, target, failureReason);
                return;
            }

            ExecutePreparedAbility(ability, target, targetCombatant);
            CastCompleted?.Invoke(this, ability, target);
            PublishAuthorityEnemyCastEvent(CombatEventType.CastCompleted, ability, target, 0f);
        }

        private void UpdateReplicatedCastPresentation()
        {
            if (replicatedCast == null)
            {
                return;
            }

            CastProgressed?.Invoke(this, replicatedCast.Ability, replicatedCast.Target, CurrentCastNormalized);
        }

        private bool TryValidateChannel(ActiveCast channel, out string failureReason)
        {
            failureReason = string.Empty;
            if (channel == null || channel.Ability == null)
            {
                failureReason = "Channel interrupted.";
                return false;
            }

            if (channel.HasGroundTarget)
            {
                return true;
            }

            if (channel.TargetCombatant == null || !channel.TargetCombatant.IsAlive)
            {
                failureReason = "Target is invalid.";
                return false;
            }

            if (!IsTargetAllowed(channel.Ability, channel.Target))
            {
                failureReason = "Cannot attack that target.";
                return false;
            }

            if (!IsInRange(channel.Target, channel.Ability.Range))
            {
                failureReason = "Target is too far away.";
                return false;
            }

            return true;
        }

        private void TickChanneledEffects(ActiveCast channel)
        {
            if (channel.AuthorityRouted)
            {
                return;
            }

            for (int i = 0; i < channel.Ability.Effects.Count; i++)
            {
                MMOAbilityEffectDefinition effect = channel.Ability.Effects[i];
                if (effect == null || effect.EffectType != MMOAbilityEffectType.PeriodicDamage || Time.time < channel.NextEffectTickTimes[i]
                    || (channel.LostChannelTime > 0f && channel.NextEffectTickTimes[i] > channel.StartTime + channel.Duration - channel.LostChannelTime))
                {
                    continue;
                }

                int tickAmount = CalculateChannelTickAmount(channel, effect, i);
                if (tickAmount > 0)
                {
                    ApplyChanneledTick(channel, effect, tickAmount);
                }

                channel.NextEffectTickTimes[i] = Time.time + effect.TickSeconds * channel.TickScale;
            }
        }

        private int CalculateChannelTickAmount(ActiveCast channel, MMOAbilityEffectDefinition effect, int effectIndex)
        {
            int totalAmount = effect.CalculateAmount(identity);
            if (totalAmount <= 0)
            {
                return 0;
            }

            float elapsedAfterTick = Mathf.Clamp(Time.time - channel.StartTime + effect.TickSeconds * channel.TickScale, 0f, channel.Duration);
            int expectedTotal = Mathf.RoundToInt(totalAmount * (elapsedAfterTick / channel.Duration));
            int tickAmount = Mathf.Max(0, expectedTotal - channel.AppliedChannelAmounts[effectIndex]);
            channel.AppliedChannelAmounts[effectIndex] += tickAmount;
            return tickAmount;
        }

        private void ApplyChanneledTick(ActiveCast channel, MMOAbilityEffectDefinition effect, int amount)
        {
            if (channel.Ability.HasArea)
            {
                Vector3 center = channel.HasGroundTarget
                    ? channel.GroundTargetPosition
                    : channel.Target != null
                        ? channel.Target.transform.position
                        : transform.position;
                ApplyAreaEffect(channel.Ability, effect, center, amount);
                return;
            }

            if (TrySubmitHostAuthorityRequest(channel.Ability, channel.Target, channel.Target.transform.position, false, out _))
            {
                return;
            }

            if (!MMOCombatResolver.TrySpellContact(combatant, channel.TargetCombatant, channel.Ability)) return;
            channel.TargetCombatant.ApplyDamage(combatant, channel.Ability, amount, damageSchool: effect.DamageSchool, periodic: true);
        }

        private MMOAbilityDefinition FindKnownAbility(string abilityId)
        {
            if (string.IsNullOrWhiteSpace(abilityId))
            {
                return null;
            }

            foreach (MMOAbilityDefinition ability in startingAbilities)
            {
                if (ability != null && ability.AbilityId == abilityId)
                {
                    return ability;
                }
            }

            return null;
        }

        private bool TrySubmitHostAuthorityRequest(
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            Vector3 targetPosition,
            bool hasGroundTarget,
            out string failureReason,
            CombatActionRequestKind? requestKindOverride = null)
        {
            CombatActionRequestKind requestKind = requestKindOverride
                ?? (ability != null && ability.IsAutoAttack
                    ? CombatActionRequestKind.AutoAttack
                    : CombatActionRequestKind.Ability);
            if (!MMOSessionCombatAuthority.ShouldRouteThroughHost(combatant, ability, target))
            {
                failureReason = string.Empty;
                return false;
            }

            bool submitted = MMOSessionCombatAuthority.TrySubmitRequest(
                combatant,
                ability,
                target,
                targetPosition,
                hasGroundTarget,
                requestKind,
                out failureReason);
            if (!submitted && !string.IsNullOrWhiteSpace(failureReason))
            {
                AbilityFailed?.Invoke(this, ability, target, failureReason);
            }

            return true;
        }

        private void PublishAuthorityEnemyAbilityReleased(
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            Vector3 targetPosition,
            bool hasGroundTarget)
        {
            if (!MMOGameplaySessionService.IsHostAuthority
                || ability == null
                || combatant == null
                || combatant.GetComponent<MMOEnemyController>() == null)
            {
                return;
            }

            MMOCombatant targetCombatant = target != null ? target.GetComponent<MMOCombatant>() : null;
            CombatEventRecord record = CombatEventRecord.Create(CombatEventType.AbilityReleased);
            record.sessionId = MMOGameplaySessionService.SessionId ?? string.Empty;
            record.abilityId = ability.AbilityId;
            record.targetPosition = new Vector3SaveData(targetPosition);
            record.hasGroundTarget = hasGroundTarget;
            PopulateCombatEndpoint(record, combatant, true);
            PopulateCombatEndpoint(record, targetCombatant, false);
            MMOCombatEventStream.PublishCombatEvent(record, combatant, targetCombatant, ability);
        }

        private void PublishAuthorityEnemyCastEvent(
            CombatEventType eventType,
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            float durationSeconds)
        {
            if (!MMOGameplaySessionService.IsHostAuthority
                || ability == null
                || combatant == null
                || combatant.GetComponent<MMOEnemyController>() == null)
            {
                return;
            }

            MMOCombatant targetCombatant = target != null ? target.GetComponent<MMOCombatant>() : null;
            CombatEventRecord record = CombatEventRecord.Create(eventType);
            record.sessionId = MMOGameplaySessionService.SessionId ?? string.Empty;
            record.abilityId = ability.AbilityId;
            record.castDurationSeconds = Mathf.Max(0f, durationSeconds);
            record.targetPosition = new Vector3SaveData(CurrentCastGroundTargetPosition);
            record.hasGroundTarget = CurrentCastHasGroundTarget;
            PopulateCombatEndpoint(record, combatant, true);
            PopulateCombatEndpoint(record, targetCombatant, false);
            MMOCombatEventStream.PublishCombatEvent(record, combatant, targetCombatant, ability);
        }

        private static void PopulateCombatEndpoint(CombatEventRecord record, MMOCombatant endpoint, bool sourceEndpoint)
        {
            if (record == null || endpoint == null || endpoint.Identity == null)
            {
                return;
            }

            if (MMOGameplaySessionService.Players.TryGetParticipant(endpoint.Identity, out MMOPlayerParticipant participant))
            {
                if (sourceEndpoint)
                {
                    record.sourceCharacterId = participant.CharacterId;
                }
                else
                {
                    record.targetCharacterId = participant.CharacterId;
                }
            }

            MMOEnemyController enemy = endpoint.GetComponent<MMOEnemyController>();
            if (enemy == null)
            {
                return;
            }

            if (sourceEndpoint)
            {
                record.sourceEnemySpawnId = enemy.SpawnId;
            }
            else
            {
                record.targetEnemySpawnId = enemy.SpawnId;
            }
        }

        private void OnCriticalDamageDealt(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability, int amount)
        {
            if (ability != null && ability.ResetCooldownOnCriticalHit)
            {
                ResetCooldown(ability);
            }
        }

        private void OnDamaged(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability, int amount)
        {
            var cast = activeCast;
            if (cast == null || !source || amount <= 0 || castKnockbackSeconds <= 0f ||
                cast.PushbackHits >= 2 || CurrentCastNormalized >= 1f) return;

            // Direct hits erase completed work. For channels remove time from the tail
            // without advancing the tick schedule or redistributing skipped damage.
            cast.PushbackHits++;
            if (cast.IsChanneled)
                cast.LostChannelTime += cast.Duration * .25f;
            else
            {
                float budget = Mathf.Max(0f, maxCastKnockbackSeconds - cast.AppliedKnockbackSeconds);
                float loss = Mathf.Min(castKnockbackSeconds, budget, Mathf.Max(0f, Time.time - cast.StartTime));
                cast.StartTime += loss;
                cast.AppliedKnockbackSeconds += loss;
            }
            CastProgressed?.Invoke(this, cast.Ability, cast.Target, CurrentCastNormalized);
            CastTimingChanged?.Invoke(this, cast.Ability, cast.Target, cast.Duration);
        }

        private void InterruptCast(string reason)
        {
            if (activeCast == null)
            {
                return;
            }

            ActiveCast interruptedCast = activeCast;
            MMOAbilityDefinition ability = interruptedCast.Ability;
            MMOCharacterIdentity target = interruptedCast.Target;
            activeCast = null;
            if (interruptedCast.AuthorityRouted)
            {
                TrySubmitHostAuthorityRequest(
                    ability,
                    target,
                    interruptedCast.HasGroundTarget ? interruptedCast.GroundTargetPosition : target != null ? target.transform.position : transform.position,
                    interruptedCast.HasGroundTarget,
                    out _,
                    CombatActionRequestKind.ChannelCancel);
            }

            NotifyCastInterrupted(ability, target, reason);
            AbilityFailed?.Invoke(this, ability, target, reason);
        }

        private void NotifyCastInterrupted(MMOAbilityDefinition ability, MMOCharacterIdentity target, string reason)
        {
            CastInterrupted?.Invoke(this, ability, target, reason);
            PublishAuthorityEnemyCastEvent(CombatEventType.CastInterrupted, ability, target, 0f);
        }

        private bool Fail(MMOAbilityDefinition ability, MMOCharacterIdentity target, string reason, out string failureReason)
        {
            failureReason = reason;
            AbilityFailed?.Invoke(this, ability, target, reason);
            return false;
        }

        private void EnsureInitialized()
        {
            if (identity == null)
            {
                identity = GetComponent<MMOCharacterIdentity>();
            }

            if (combatant == null)
            {
                combatant = GetComponent<MMOCombatant>();
            }
        }

        private void EnsureVfxController()
        {
            if (RPGClone.Multiplayer.MMORealmConfiguration.IsServerProcess) return;
            if (GetComponent<MMOAbilityVfxController>() == null)
            {
                gameObject.AddComponent<MMOAbilityVfxController>();
            }
        }

        private sealed class ActiveCast
        {
            public readonly MMOAbilityDefinition Ability;
            public readonly MMOCharacterIdentity Target;
            public readonly MMOCombatant TargetCombatant;
            public readonly Vector3 StartPosition;
            public readonly Vector3 GroundTargetPosition;
            public readonly bool HasGroundTarget;
            public readonly bool IsChanneled;
            public float Duration;
            public int PushbackHits;
            public float LostChannelTime;
            public readonly float TickScale;
            public readonly float[] NextEffectTickTimes;
            public readonly int[] AppliedChannelAmounts;
            public float StartTime;
            public float AppliedKnockbackSeconds;
            public bool AuthorityRouted;

            public ActiveCast(MMOAbilityDefinition ability, MMOCharacterIdentity target, Vector3 startPosition, float startTime, float duration)
                : this(ability, target, null, startPosition, startTime, duration, false, Vector3.zero, false)
            {
            }

            public ActiveCast(
                MMOAbilityDefinition ability,
                MMOCharacterIdentity target,
                MMOCombatant targetCombatant,
                Vector3 startPosition,
                float startTime,
                float duration,
                bool isChanneled)
                : this(ability, target, targetCombatant, startPosition, startTime, duration, isChanneled, Vector3.zero, false)
            {
            }

            public ActiveCast(
                MMOAbilityDefinition ability,
                MMOCharacterIdentity target,
                MMOCombatant targetCombatant,
                Vector3 startPosition,
                float startTime,
                float duration,
                bool isChanneled,
                Vector3 groundTargetPosition,
                bool hasGroundTarget)
            {
                Ability = ability;
                Target = target;
                TargetCombatant = targetCombatant;
                StartPosition = startPosition;
                GroundTargetPosition = groundTargetPosition;
                HasGroundTarget = hasGroundTarget;
                IsChanneled = isChanneled;
                StartTime = startTime;
                Duration = Mathf.Max(0.01f, duration);
                // Snapshot haste at cast start so the channel and its ticks finish together.
                TickScale = isChanneled && ability && ability.CastTimeSeconds > 0f ? Duration / ability.CastTimeSeconds : 1f;
                int effectCount = ability != null ? ability.Effects.Count : 0;
                NextEffectTickTimes = new float[effectCount];
                AppliedChannelAmounts = new int[effectCount];
                for (int i = 0; i < effectCount; i++)
                {
                    MMOAbilityEffectDefinition effect = ability.Effects[i];
                    NextEffectTickTimes[i] = startTime + (effect != null ? effect.TickSeconds * TickScale : 1f);
                }
            }
        }

        private sealed class ActiveCharge
        {
            public readonly float Started = Time.time;
            public readonly MMOAbilityDefinition Ability;
            public readonly MMOCharacterIdentity Target;
            public readonly MMOCombatant TargetCombatant;
            public readonly MMOAbilityEffectDefinition Effect;
            public readonly Vector3[] Corners;

            public ActiveCharge(MMOAbilityDefinition ability, MMOCharacterIdentity target, MMOCombatant targetCombatant, MMOAbilityEffectDefinition effect, Vector3[] corners)
            {
                Ability = ability;
                Target = target;
                TargetCombatant = targetCombatant;
                Effect = effect;
                Corners = corners ?? Array.Empty<Vector3>();
            }
        }

        private sealed class ReplicatedCastPresentation
        {
            public readonly MMOAbilityDefinition Ability;
            public MMOCharacterIdentity Target;
            public float StartTime;
            public float Duration;
            public Vector3 GroundTargetPosition;
            public bool HasGroundTarget;

            public ReplicatedCastPresentation(
                MMOAbilityDefinition ability,
                MMOCharacterIdentity target,
                float startTime,
                float duration,
                Vector3 groundTargetPosition,
                bool hasGroundTarget)
            {
                Ability = ability;
                Target = target;
                StartTime = startTime;
                Duration = Mathf.Max(0.01f, duration);
                GroundTargetPosition = groundTargetPosition;
                HasGroundTarget = hasGroundTarget;
            }
        }
    }
}
