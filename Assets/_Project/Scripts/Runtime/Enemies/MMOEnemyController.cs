using System.Collections;
using System.Collections.Generic;
using System;
using RPGClone.Abilities;
using RPGClone.Animation;
using RPGClone.Buffs;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.Services;
using UnityEngine;
using UnityEngine.AI;

namespace RPGClone.Enemies
{
    [RequireComponent(typeof(MMOCharacterIdentity))]
    [RequireComponent(typeof(MMOCombatant))]
    [RequireComponent(typeof(MMOAbilitySystem))]
    [RequireComponent(typeof(MMOAutoAttackController))]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class MMOEnemyController : MonoBehaviour, IEnemySessionAuthority, IEnemyStateReplicator, IMMOCreatureLocomotionSource, IMMOHostileActionReceiver
    {
        private const int DetectionBufferSize = 16;
        private static readonly Dictionary<string, MMOEnemyController> ActiveEnemiesBySpawnId = new();

        [SerializeField] private MMOEnemyDefinition definition;
        [SerializeField] private string stableSpawnId;
        [SerializeField] private string displayNameOverride = string.Empty;
        [SerializeField] private LayerMask aggroMask = ~0;
        [SerializeField] private bool resetResourcesOnLeash = true;
        [SerializeField] private bool drawDebugGizmos = true;
        [SerializeField, Min(0.02f)] private float chaseRepathInterval = 0.2f;
        [SerializeField, Min(0.01f)] private float chaseRepathDistance = 0.35f;
        [SerializeField, Range(0.5f, 0.95f)] private float engagementRangeFraction = 0.85f;
        [SerializeField, Range(0.01f, 0.2f)] private float engagementStoppingDistanceFraction = 0.05f;
        [SerializeField, Min(0.02f)] private float proxyInterpolationSeconds = 0.18f;
        [SerializeField, Min(0.5f)] private float proxySnapDistance = 8f;
        [SerializeField] private MMORewardEligibilitySettings rewardEligibility = new();

        private readonly Collider[] detectionBuffer = new Collider[DetectionBufferSize];
        private readonly MMOEnemyLeashStateMachine leashState = new();
        private MMOCharacterIdentity identity;
        private MMOCombatant combatant;
        private MMOAbilitySystem abilitySystem;
        private MMOAutoAttackController autoAttackController;
        private MMOCreatureAnimator creatureAnimator;
        private MMOHumanBandit bandit;
        private MMOCharacterBuffController buffController;
        private NavMeshAgent agent;
        private MMOLootableCorpse lootableCorpse;
        private MMOCharacterIdentity currentTarget;
        private float challengeUntil;
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private float nextAggroScanTime;
        private float nextRoamDecisionTime;
        private bool waitingAtRoamPoint;
        private bool configured;
        private bool corpseActive;
        private MMOEnemyNavigation navigation;
        private float nextChaseRepathTime;
        private float committedUntil;
        private float lastInReach = float.NegativeInfinity;
        private bool pursuing;
        private bool roaming;
        [SerializeField, Min(0)] private float shoreWaitSeconds = 5;
        private float shoreArrival = -1;
        private float shoreApproach = -1;
        private float nextReturnRepathTime;
        private Vector3 lastChaseTargetPosition;
        private Coroutine despawnRoutine;
        private MMOCombatant lastDamageSource;
        private readonly Dictionary<MMOCharacterIdentity, float> attackThreat = new();
        private Renderer[] renderers;
        private Collider[] colliders;
        private bool respawning;
        private float corpseDespawnEndTime;
        private float respawnEndTime;
        private MMOEnemyMotion motion;
        private float proxyWorldSpeed;
        private bool proxyHasSnapshot;
        private bool authorityEventsSubscribed;
        private bool authorityModeInitialized;
        private bool lastAuthorityMode;
        private long lastAppliedSnapshotUtcTicks;

        public bool IsCorpse => corpseActive && !respawning;
        public MMOEnemyDefinition Definition => definition;
        public string SpawnId
        {
            get
            {
                EnsureSpawnId();
                return stableSpawnId;
            }
        }

        public MMOCharacterIdentity CurrentTarget => currentTarget;
        public bool IsInCombat => currentTarget != null && !corpseActive;
        public bool IsReturningHome => leashState.IsReturningHome;
        public bool CanReceiveHostileActions => !corpseActive
            && !respawning
            && combatant != null
            && combatant.IsAlive
            && shoreArrival < 0 && !leashState.IsReturningHome;
        public bool IsAuthorityOwner => MMOGameplaySessionService.IsHostAuthority;
        public float CurrentWorldSpeed => IsAuthorityOwner ? GetAuthoritativeWorldSpeed() : proxyWorldSpeed;

        public static IReadOnlyCollection<MMOEnemyController> ActiveEnemies => ActiveEnemiesBySpawnId.Values;

        public static bool TryGetEnemy(string spawnId, out MMOEnemyController enemy)
        {
            if (string.IsNullOrWhiteSpace(spawnId))
            {
                enemy = null;
                return false;
            }

            return ActiveEnemiesBySpawnId.TryGetValue(spawnId, out enemy) && enemy != null;
        }

        private void Awake()
        {
            bandit = GetComponent<MMOHumanBandit>();
            EnsureReferences();
            EnsureSpawnId();
            homePosition = transform.position;
            homeRotation = transform.rotation;
            leashState.Reset(homePosition);
            CachePresentationComponents();
            ConfigureFromDefinition(true);
        }

        private void OnEnable()
        {
            EnsureReferences();
            RegisterSpawn();
            RefreshAuthorityMode();
        }

        private void OnDisable()
        {
            UnregisterSpawn();
            SetAuthorityEventSubscriptions(false);
            authorityModeInitialized = false;
        }

        private void Update()
        {
            RefreshAuthorityMode();
            if (!IsAuthorityOwner)
            {
                UpdateProxyPresentation();
                return;
            }

            if (definition == null || corpseActive || !combatant.IsAlive)
            {
                StopMoving();
                return;
            }

            EnsureAgentOnNavMesh();
            if (IsMovementPrevented())
            {
                StopMoving();
                if (buffController.IsPetrified)
                {
                    leashState.RecordCombatActivity(transform.position, Time.time);
                    return;
                }
            }

            if (leashState.IsReturningHome)
            {
                UpdateReturnHome();
                return;
            }

            if (challengeUntil > 0 && (Time.time >= challengeUntil || !IsValidTarget(currentTarget)))
            {
                challengeUntil = 0;
                var leader = ThreatLeader(out _);
                if (leader) EnterCombat(leader);
            }

            if (leashState.Phase == MMOEnemyLeashPhase.Engaged && !IsValidTarget(currentTarget) && !TryRetarget())
            {
                BeginReturnHome();
                return;
            }

            if (currentTarget != null)
            {
                UpdateCombat();
                return;
            }

            if (definition.Disposition == MMOEnemyDisposition.Aggressive && Time.time >= nextAggroScanTime)
            {
                nextAggroScanTime = Time.time + definition.AggroScanInterval;
                TryAcquireAggroTarget();
                if (currentTarget != null) UpdateCombat();
            }

            if (currentTarget == null)
            {
                UpdateRoaming();
            }
        }

        public void SetDefinition(MMOEnemyDefinition newDefinition, bool resetResources = true)
        {
            definition = newDefinition;
            configured = false;
            ConfigureFromDefinition(resetResources);
        }

        public EnemySnapshot CreateSnapshot()
        {
            EnsureReferences();
            EnsureSpawnId();
            EnemyRuntimeState runtimeState = respawning
                ? EnemyRuntimeState.Respawning
                : corpseActive || !combatant.IsAlive
                    ? EnemyRuntimeState.Corpse
                    : EnemyRuntimeState.Alive;

            string currentTargetCharacterId = string.Empty;
            if (currentTarget != null && MMOGameplaySessionService.Players.TryGetParticipant(currentTarget, out MMOPlayerParticipant targetParticipant))
            {
                currentTargetCharacterId = targetParticipant.CharacterId;
            }

            MMOAbilityDefinition castAbility = abilitySystem != null ? abilitySystem.CurrentCastAbility : null;
            string castTargetCharacterId = string.Empty;
            MMOCharacterIdentity castTarget = abilitySystem != null ? abilitySystem.CurrentCastTarget : null;
            if (castTarget != null && MMOGameplaySessionService.Players.TryGetParticipant(castTarget, out MMOPlayerParticipant castTargetParticipant))
            {
                castTargetCharacterId = castTargetParticipant.CharacterId;
            }

            return new EnemySnapshot
            {
                sessionId = MMOGameplaySessionService.SessionId,
                spawnId = SpawnId,
                definitionId = definition != null ? definition.name : string.Empty,
                displayName = identity != null ? identity.DisplayName : gameObject.name,
                runtimeState = runtimeState,
                currentHealth = identity != null ? identity.Health.CurrentValue : 0,
                maxHealth = identity != null ? identity.Health.MaxValue : 0,
                currentMana = identity != null ? identity.Mana.CurrentValue : 0,
                maxMana = identity != null ? identity.Mana.MaxValue : 0,
                position = new Vector3SaveData(transform.position),
                rotationEuler = new Vector3SaveData(transform.eulerAngles),
                worldSpeed = runtimeState == EnemyRuntimeState.Alive ? GetAuthoritativeWorldSpeed() : 0f,
                appearanceSeed = bandit ? bandit.AppearanceSeed : 0,
                swingSequence = bandit ? bandit.SwingSequence : 0,
                swingDuration = bandit ? bandit.SwingDuration : 0f,
                currentTargetCharacterId = currentTargetCharacterId,
                petrifySeconds = buffController ? buffController.PetrifySeconds : 0f,
                inCombat = IsInCombat,
                leashing = leashState.IsReturningHome,
                leashAnchorPosition = new Vector3SaveData(leashState.AnchorPosition),
                castAbilityId = castAbility != null ? castAbility.AbilityId : string.Empty,
                castTargetCharacterId = castTargetCharacterId,
                castDurationSeconds = abilitySystem != null ? abilitySystem.CurrentCastDuration : 0f,
                castNormalizedProgress = abilitySystem != null ? abilitySystem.CurrentCastNormalized : 0f,
                corpseRemainingSeconds = Mathf.Max(0f, corpseDespawnEndTime - Time.time),
                respawnRemainingSeconds = Mathf.Max(0f, respawnEndTime - Time.time),
                updatedUtcTicks = DateTime.UtcNow.Ticks
            };
        }

        public void ApplySnapshot(EnemySnapshot snapshot)
        {
            if (snapshot == null
                || snapshot.spawnId != SpawnId
                || IsAuthorityOwner
                || snapshot.updatedUtcTicks <= lastAppliedSnapshotUtcTicks)
            {
                return;
            }

            EnsureReferences();
            // Only compare timestamps from the same sender. Playback uses local frame time.
            float sampleSeconds = (snapshot.updatedUtcTicks - lastAppliedSnapshotUtcTicks) / (float)TimeSpan.TicksPerSecond;
            lastAppliedSnapshotUtcTicks = snapshot.updatedUtcTicks;
            Vector3 snapshotPosition = snapshot.position.ToVector3();
            Quaternion snapshotRotation = Quaternion.Euler(snapshot.rotationEuler.ToVector3());
            bool wasRespawning = respawning;
            bool wasCorpse = corpseActive;
            ApplyResourceSnapshot(identity.Health, Mathf.Max(1, snapshot.maxHealth), snapshot.currentHealth);
            ApplyResourceSnapshot(identity.Mana, Mathf.Max(0, snapshot.maxMana), snapshot.currentMana);
            corpseActive = snapshot.runtimeState == EnemyRuntimeState.Corpse;
            respawning = snapshot.runtimeState == EnemyRuntimeState.Respawning;
            if (snapshot.petrifySeconds > 0 && !buffController)
                buffController = gameObject.AddComponent<MMOCharacterBuffController>();
            if (buffController) buffController.ProjectPetrify(snapshot.petrifySeconds);
            currentTarget = ResolveSnapshotTarget(snapshot);
            leashState.ApplyReplicatedState(
                snapshot.inCombat,
                snapshot.leashing,
                snapshot.leashAnchorPosition.ToVector3(),
                homePosition);
            creatureAnimator?.SetDeadState(snapshot.runtimeState != EnemyRuntimeState.Alive);
            bool firstSnapshot = !proxyHasSnapshot;
            bool shouldSnap = firstSnapshot
                || wasRespawning != respawning
                || wasCorpse != corpseActive
                || (transform.position - snapshotPosition).sqrMagnitude >= proxySnapDistance * proxySnapDistance;
            float speed = snapshot.runtimeState == EnemyRuntimeState.Alive ? Mathf.Max(0f, snapshot.worldSpeed) : 0f;
            motion.Receive(transform.position, transform.rotation, snapshotPosition, snapshotRotation,
                speed, sampleSeconds, proxyInterpolationSeconds, shouldSnap, snapshot.inCombat,
                definition ? definition.WalkSpeed : 1.5f);
            if (shouldSnap)
            {
                transform.SetPositionAndRotation(snapshotPosition, snapshotRotation);
                proxyWorldSpeed = 0f;
            }
            proxyHasSnapshot = true;
            MMOAbilityDefinition replicatedCastAbility = abilitySystem.FindKnownAbilityById(snapshot.castAbilityId);
            MMOCharacterIdentity replicatedCastTarget = null;
            if (!string.IsNullOrWhiteSpace(snapshot.castTargetCharacterId)
                && MMOGameplaySessionService.Players.TryGetParticipantByCharacterId(snapshot.castTargetCharacterId, out MMOPlayerParticipant castTargetParticipant))
            {
                replicatedCastTarget = castTargetParticipant.Identity;
            }

            abilitySystem.ApplyReplicatedCastSnapshot(
                replicatedCastAbility,
                replicatedCastTarget,
                snapshot.castDurationSeconds,
                snapshot.castNormalizedProgress);

            SetPresentationActive(snapshot.runtimeState != EnemyRuntimeState.Respawning);
            if (bandit) bandit.ApplyRemote(snapshot, currentTarget, firstSnapshot);
            if (lootableCorpse) lootableCorpse.SetCorpsePicking(IsCorpse, colliders);
            identity.SetSelectable(snapshot.runtimeState == EnemyRuntimeState.Alive);
            if (agent != null)
            {
                agent.enabled = false;
            }
        }

        private void UpdateProxyPresentation()
        {
            if (!proxyHasSnapshot || respawning || motion.Settled)
            {
                proxyWorldSpeed = 0f;
                return;
            }

            proxyWorldSpeed = motion.Advance(Time.deltaTime, out Vector3 position, out Quaternion rotation);
            if (transform.position != position || transform.rotation != rotation)
                transform.SetPositionAndRotation(position, rotation);
        }

        private void ConfigureFromDefinition(bool resetResources)
        {
            EnsureReferences();
            if (configured || definition == null)
            {
                return;
            }

            identity.Configure(definition.CharacterProfile, displayNameOverride, resetResources);
            abilitySystem.LearnAbility(definition.AutoAttackAbility);
            foreach (MMOAbilityDefinition ability in definition.Abilities)
            {
                abilitySystem.LearnAbility(ability);
            }

            autoAttackController.SetHandleRightClickInput(false);
            autoAttackController.SetFaceTargetWhileAttacking(false);
            autoAttackController.SetAutoAttackAbility(definition.AutoAttackAbility);

            agent.speed = definition.WalkSpeed * GetMovementSpeedMultiplier();
            agent.stoppingDistance = definition.StoppingDistance;
            // Reach cruising speed in about a tenth of a second. Combat stops are explicit.
            agent.acceleration = Mathf.Max(agent.acceleration, definition.ChaseSpeed * 10f);
            agent.angularSpeed = Mathf.Max(agent.angularSpeed, 1080f);
            agent.autoBraking = true;
            agent.updateRotation = true;

            configured = true;
        }

        private void ApproachShore(Water.MMOWaterBody water)
        {
            if (shoreApproach < 0)
            {
                StopMoving();
                shoreApproach = Time.time;
                nextChaseRepathTime = 0;
                autoAttackController.StopAutoAttack();
                abilitySystem.CancelActiveCast("Target entered water.");
            }
            if (shoreArrival >= 0)
            {
                FaceCurrentTarget();
                if (Time.time - shoreArrival >= shoreWaitSeconds) BeginReturnHome();
                return;
            }
            if (Time.time - shoreApproach > 12)
            {
                BeginReturnHome();
                return;
            }
            if (!CanMoveOnNavMesh() || Time.time < nextChaseRepathTime) return;
            nextChaseRepathTime = Time.time + .35f;
            Vector3 shore = water.Shore(transform.position, currentTarget.transform.position);
            if (NavMesh.SamplePosition(shore, out var hit, 6, agent.areaMask) &&
                (hit.position - transform.position).sqrMagnitude > 2.25f)
            {
                agent.speed = definition.ChaseSpeed * GetMovementSpeedMultiplier();
                agent.stoppingDistance = .6f;
                agent.isStopped = false;
                if (navigation.Route(agent, hit.position)) return;
            }
            StopMoving();
            shoreArrival = Time.time;
        }

        private void UpdateCombat(bool movementOnly = false)
        {
            if (!IsValidTarget(currentTarget))
            {
                BeginReturnHome();
                return;
            }

            var water = Water.MMOWaterBody.At(currentTarget.transform.position);
            if (movementOnly && (water || (bandit && bandit.Pursuit.Crossing) || abilitySystem.IsCasting)) return;
            if (water && !bandit)
            {
                ApproachShore(water);
                return;
            }
            if (shoreApproach >= 0)
            {
                StopMoving();
                shoreArrival = shoreApproach = -1;
                nextChaseRepathTime = 0;
            }

            if (leashState.ShouldReturnHome(
                    currentTarget.transform.position,
                    definition.LeashRadius,
                    definition.LeashGraceSeconds,
                    Time.time))
            {
                BeginReturnHome();
                return;
            }

            float sqrDistance = (currentTarget.transform.position - transform.position).sqrMagnitude;
            float attackRange = GetAttackRange();
            // Contact can hold the feet, never the weapon timer. Release the
            // plant as soon as the target leaves the small reach margin.
            if (Time.time < committedUntil)
            {
                if (WithinContactMargin(sqrDistance, attackRange)) return;
                committedUntil = 0f;
            }

            if (abilitySystem.IsCasting)
            {
                autoAttackController.StopAutoAttack();
                StopMoving();
                FaceCurrentTarget();
                return;
            }

            MMOAbilityDefinition readyAbility = FindReadyCombatAbility();
            if (readyAbility != null)
            {
                float abilityRange = GetCombatAbilityEngagementRange(readyAbility);
                bool inAbilityRange = sqrDistance <= abilityRange * abilityRange;
                if (!movementOnly) autoAttackController.StopAutoAttack();

                if (inAbilityRange)
                {
                    if (movementOnly) return;
                    StopMoving();
                    FaceCurrentTarget();
                    MMOCharacterIdentity abilityTarget =
                        readyAbility.TargetType == MMOAbilityTargetType.Self ? identity : currentTarget;
                    abilitySystem.TryUseAbility(readyAbility, abilityTarget, out _);
                }
                else
                {
                    ChaseTarget(abilityRange);
                }

                return;
            }

            bool inAttackRange = sqrDistance <= attackRange * attackRange;

            if (bandit && (water || bandit.Pursuit.Crossing))
            {
                if (pursuing) StopMoving();
                float speed = IsMovementPrevented() ? 0 : definition.ChaseSpeed * GetMovementSpeedMultiplier();
                if (!bandit.Pursuit.Chase(agent, water, currentTarget.transform.position, speed, inAttackRange))
                {
                    BeginReturnHome();
                    return;
                }
            }
            else
            {
                // A small step across the boundary must persist before starting a new
                // path. A target actually running away clears the margin immediately.
                if (inAttackRange) lastInReach = Time.time;
                bool hold = !pursuing && Time.time - lastInReach < .09f
                    && WithinContactMargin(sqrDistance, attackRange);
                ChaseTarget(attackRange, inAttackRange || hold);
            }
            if (inAttackRange) FaceCurrentTarget();

            if (!movementOnly && autoAttackController.CurrentTarget != currentTarget)
            {
                autoAttackController.StartAutoAttack(currentTarget);
            }
        }

        private static bool WithinContactMargin(float sqrDistance, float reach)
        {
            return sqrDistance < (reach + .18f) * (reach + .18f);
        }

        private void ChaseTarget(float desiredRange, bool? rangeOverride = null)
        {
            if (rangeOverride ?? abilitySystem.IsInRange(currentTarget, desiredRange))
            {
                StopMoving();
                return;
            }

            if (!CanMoveOnNavMesh()) return;
            bool starting = !pursuing;
            pursuing = true;
            if (agent.isStopped) agent.isStopped = false;
            agent.autoBraking = false;
            agent.speed = definition.ChaseSpeed * GetMovementSpeedMultiplier();
            agent.stoppingDistance = Mathf.Max(.01f, desiredRange * engagementStoppingDistanceFraction);

            Vector3 target = currentTarget.transform.position;
            if (!starting && Time.time < nextChaseRepathTime) return;
            bool moved = (target - lastChaseTargetPosition).sqrMagnitude >= chaseRepathDistance * chaseRepathDistance;
            bool usable = agent.hasPath && !agent.pathPending && !agent.isPathStale
                && agent.pathStatus == NavMeshPathStatus.PathComplete;
            bool shortOfTarget = usable && agent.remainingDistance <= agent.stoppingDistance + .05f;
            if (!starting && usable && !moved && !shortOfTarget && agent.velocity.sqrMagnitude > .01f) return;

            // For a fleeing target the last stand-off point may already be outside
            // reach by the time we get there. Aim deeper, still stopping on actual reach.
            float dy = target.y - transform.position.y;
            float planarReach = Mathf.Sqrt(Mathf.Max(0, desiredRange * desiredRange - dy * dy));
            Vector3 destination = !starting && (moved || shortOfTarget || !usable)
                ? target
                : CalculateEngagementDestination(transform.position, target, planarReach, engagementRangeFraction);

            nextChaseRepathTime = Time.time + Mathf.Min(.1f, chaseRepathInterval);
            if (navigation.Route(agent, destination, target))
                lastChaseTargetPosition = target;
        }

        private void OnEnemyRelease(MMOAbilitySystem source, MMOAbilityDefinition ability,
            MMOCharacterIdentity target, Vector3 position, bool groundTarget)
        {
            if (!ability || !ability.IsAutoAttack || !target || target != currentTarget) return;
            PlantForSwing(Mathf.Min(.34f, autoAttackController.CurrentSwingDuration * .35f));
        }

        internal void PlantForSwing(float seconds)
        {
            if (!IsAuthorityOwner || !currentTarget) return;
            StopMoving();
            FaceCurrentTarget();
            committedUntil = Time.time + seconds;
        }

        private static Vector3 CalculateEngagementDestination(
            Vector3 enemyPosition,
            Vector3 targetPosition,
            float desiredRange,
            float rangeFraction)
        {
            Vector3 directionFromTarget = enemyPosition - targetPosition;
            directionFromTarget.y = 0f;
            if (directionFromTarget.sqrMagnitude <= 0.0001f)
            {
                return enemyPosition;
            }

            float engagementDistance = Mathf.Max(0.1f, desiredRange)
                * Mathf.Clamp(rangeFraction, 0.5f, 0.95f);
            Vector3 destination = targetPosition + directionFromTarget.normalized * engagementDistance;
            destination.y = targetPosition.y;
            return destination;
        }

        private MMOAbilityDefinition FindReadyCombatAbility()
        {
            if (definition == null || identity == null || abilitySystem == null)
            {
                return null;
            }

            foreach (MMOAbilityDefinition ability in definition.Abilities)
            {
                if (ability == null
                    || ability == definition.AutoAttackAbility
                    || ability.IsAutoAttack
                    || ability.RequiresGroundTarget
                    || !IsSupportedCombatAbility(ability)
                    || ability.ManaCost > identity.Mana.CurrentValue
                    || abilitySystem.IsOnCooldown(ability, out _))
                {
                    continue;
                }

                return ability;
            }

            return null;
        }

        private static bool IsSupportedCombatAbility(MMOAbilityDefinition ability)
        {
            return ability != null
                && (ability.TargetType == MMOAbilityTargetType.Hostile
                    || (ability.TargetType == MMOAbilityTargetType.Self
                        && ability.HasArea
                        && ability.AreaTargetFilter == MMOAbilityAreaTargetFilter.Hostile));
        }

        private static float GetCombatAbilityEngagementRange(MMOAbilityDefinition ability)
        {
            if (ability != null && ability.TargetType == MMOAbilityTargetType.Self && ability.HasArea)
            {
                return Mathf.Max(0.1f, ability.AreaRadius);
            }

            return Mathf.Max(0.1f, ability != null ? ability.Range : 0f);
        }

        private void FaceCurrentTarget()
        {
            if (currentTarget == null)
            {
                return;
            }

            Vector3 direction = currentTarget.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            }
        }

        private void UpdateRoaming()
        {
            if (!definition.CanRoam || definition.RoamRadius <= 0f || !CanMoveOnNavMesh())
            {
                StopMoving();
                return;
            }

            agent.speed = definition.WalkSpeed * GetMovementSpeedMultiplier();
            agent.stoppingDistance = 0.15f;

            if (agent.pathPending) return;
            if (roaming)
            {
                if (agent.hasPath && agent.remainingDistance > .25f) return;
                StopMoving();
                waitingAtRoamPoint = true;
                nextRoamDecisionTime = Time.time + UnityEngine.Random.Range(definition.MinRoamIdleSeconds, definition.MaxRoamIdleSeconds);
                return;
            }

            if (waitingAtRoamPoint && Time.time < nextRoamDecisionTime)
            {
                agent.isStopped = true;
                return;
            }

            if (TryGetRandomNavMeshPoint(homePosition, definition.RoamRadius, out Vector3 destination))
            {
                waitingAtRoamPoint = false;
                agent.isStopped = false;
                roaming = agent.SetDestination(destination);
            }
        }

        private void TryAcquireAggroTarget()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                definition.AggroRadius + 4f,
                detectionBuffer,
                aggroMask,
                QueryTriggerInteraction.Ignore);

            MMOCharacterIdentity bestTarget = null;
            float bestSqrDistance = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                MMOCharacterIdentity candidate = detectionBuffer[i].GetComponentInParent<MMOCharacterIdentity>();
                if (!IsValidTarget(candidate) || (!bandit && Water.MMOWaterBody.At(candidate.transform.position)))
                {
                    continue;
                }

                float sqrDistance = (candidate.transform.position - transform.position).sqrMagnitude;
                float radius = Mathf.Max(1f, definition.AggroRadius + Mathf.Clamp(identity.Level - candidate.Level, -4, 4));
                if (sqrDistance <= radius * radius && sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    bestTarget = candidate;
                }
            }

            if (bestTarget != null)
            {
                EnterCombat(bestTarget);
            }
        }

        internal void EngagePetrify(MMOCharacterIdentity caster)
        {
            // A control opener attracts attention, without damage credit or a forced taunt.
            if (!currentTarget) EnterCombat(caster);
            attackThreat.TryAdd(caster, 0f);
            StopMoving();
            leashState.RecordCombatActivity(transform.position, Time.time);
        }

        internal bool HoldsThreat(MMOCharacterIdentity player) =>
            IsInCombat && (currentTarget == player || attackThreat.ContainsKey(player));

        private void EnterCombat(MMOCharacterIdentity target)
        {
            if (!IsValidTarget(target) || !leashState.BeginEngagement(transform.position, Time.time))
            {
                return;
            }

            if (target == currentTarget) return;
            committedUntil = 0f;
            lastInReach = float.NegativeInfinity;
            StopMoving();
            currentTarget = target;
            MMOCombatant targetCombatant = target.GetComponent<MMOCombatant>();
            combatant.EngageCombatWith(targetCombatant);
            waitingAtRoamPoint = false;
            nextRoamDecisionTime = 0f;
            nextChaseRepathTime = 0f;
        }

        private void BeginReturnHome()
        {
            if (leashState.IsReturningHome)
            {
                return;
            }

            leashState.BeginReturnHome();
            ClearCombat(true);
            waitingAtRoamPoint = false;
            nextChaseRepathTime = 0f;
            nextReturnRepathTime = 0f;
            SetReturnDestination();
        }

        // Keep recording damage during a Challenge. Re-evaluate even if nobody hits on expiry.
        private MMOCharacterIdentity ThreatLeader(out float highest)
        {
            highest = -1;
            MMOCharacterIdentity leader = null;
            foreach (var pair in attackThreat)
            {
                if (pair.Value < highest || (pair.Value == highest && pair.Key != currentTarget)
                    || !IsValidTarget(pair.Key)) continue;
                highest = pair.Value;
                leader = pair.Key;
            }
            return leader;
        }

        internal void Challenge(MMOCharacterIdentity caster)
        {
            if (!IsAuthorityOwner || !CanReceiveHostileActions || !IsValidTarget(caster)) return;
            ThreatLeader(out float highest);
            EnterCombat(caster);
            if (currentTarget != caster) return;
            attackThreat[caster] = Mathf.Max(0f, highest);
            challengeUntil = Time.time + 3f;
            leashState.RecordCombatActivity(transform.position, Time.time);
        }

        private bool TryRetarget()
        {
            float highest = 0;
            MMOCharacterIdentity next = null;
            foreach (var pair in attackThreat)
            {
                if (pair.Value <= highest || !IsValidTarget(pair.Key)) continue;
                highest = pair.Value;
                next = pair.Key;
            }
            if (!next) return false;
            if (!ReferenceEquals(currentTarget, null)) attackThreat.Remove(currentTarget);
            EnterCombat(next);
            return currentTarget == next;
        }

        private void ClearCombat(bool evading)
        {
            challengeUntil = 0;
            attackThreat.Clear();
            shoreArrival = shoreApproach = -1;
            committedUntil = 0f;
            StopMoving();
            abilitySystem.CancelActiveCast(evading ? "Casting interrupted by evading." : "Casting interrupted.");
            currentTarget = null;
            autoAttackController.StopAutoAttack();
            combatant.DisengageFromAllCombat();

            if (!evading)
            {
                leashState.Reset(homePosition);
            }
        }

        private static void ApplyResourceSnapshot(MMOCharacterResource resource, int maxValue, int currentValue)
        {
            if (resource == null
                || (resource.MaxValue == maxValue && resource.CurrentValue == Mathf.Clamp(currentValue, 0, maxValue)))
            {
                return;
            }

            resource.Configure(maxValue, currentValue);
        }

        private void UpdateReturnHome()
        {
            if (bandit && bandit.Pursuit.Crossing)
            {
                bandit.Pursuit.Return(agent, IsMovementPrevented() ? 0 :
                    definition.ChaseSpeed * GetMovementSpeedMultiplier() * .6746f);
                return;
            }
            if (!CanMoveOnNavMesh())
            {
                return;
            }

            if (leashState.IsAtHome(transform.position, homePosition, definition.LeashReturnArrivalDistance))
            {
                agent.isStopped = true;
                agent.ResetPath();
                transform.rotation = homeRotation;
                leashState.CompleteReturnHome(homePosition);
                if (resetResourcesOnLeash)
                {
                    identity.RestoreResources();
                }

                nextAggroScanTime = Time.time + definition.AggroScanInterval;
                waitingAtRoamPoint = false;
                return;
            }

            agent.speed = definition.ChaseSpeed
                * definition.LeashReturnSpeedMultiplier
                * GetMovementSpeedMultiplier();
            agent.stoppingDistance = definition.LeashReturnArrivalDistance;
            agent.isStopped = false;
            if ((!agent.hasPath || agent.pathPending || agent.isPathStale) && Time.time >= nextReturnRepathTime)
            {
                SetReturnDestination();
            }
        }

        private void SetReturnDestination()
        {
            if (!CanMoveOnNavMesh())
            {
                return;
            }

            agent.speed = definition.ChaseSpeed
                * definition.LeashReturnSpeedMultiplier
                * GetMovementSpeedMultiplier();
            agent.stoppingDistance = definition.LeashReturnArrivalDistance;
            agent.isStopped = false;
            navigation.Route(agent, homePosition);
            nextReturnRepathTime = Time.time + chaseRepathInterval;
        }

        // A failed pull still alerts the creature. Only damage establishes loot credit.
        private void OnMissed(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability)
        {
            if (target == combatant && IsAuthorityOwner && !currentTarget && CanReceiveHostileActions &&
                source && IsValidTarget(source.Identity)) EnterCombat(source.Identity);
        }

        private static float AttackThreat(MMOCharacterStats stats, MMOAbilityDefinition ability, int amount)
        {
            if (amount <= 0) return 0;
            float threat = amount * stats.AttackThreatMultiplier;
            // Flat threat is per damaged creature, after all multipliers. It never awards kill credit.
            if (!ability || !stats.protectiveStance) return threat;
            return threat + (ability.AbilityId switch
            {
                "warrior_thunderclap" => 15,
                MMOAbilityDefinition.ReprisalId => 25,
                _ => 0
            });
        }

        private void OnDamaged(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability, int amount)
        {
            if (target != combatant || source == null || source.Identity == null)
            {
                return;
            }

            if (!IsAuthorityOwner || amount <= 0) return;
            lastDamageSource = source;
            if (CanReceiveHostileActions && IsValidTarget(source.Identity))
            {
                // Credit stays with the actual damage source. Threat is accumulated at impact.
                attackThreat.TryGetValue(source.Identity, out float score);
                score += AttackThreat(source.Identity.Stats, ability, amount);
                attackThreat[source.Identity] = score;
                bool acquired = currentTarget != source.Identity;
                if (challengeUntil > Time.time && IsValidTarget(currentTarget)) acquired = false;
                else if (!currentTarget || !attackThreat.TryGetValue(currentTarget, out float held) || score > held)
                    EnterCombat(source.Identity);
                leashState.RecordCombatActivity(transform.position, Time.time);
                // The AI update may already have run this tick. Start the approach
                // at impact without releasing an ability inside a damage callback.
                if (acquired && currentTarget == source.Identity)
                    UpdateCombat(movementOnly: true);
            }
        }

        private void OnDamageDealt(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability, int amount)
        {
            if (source == combatant && amount > 0 && IsAuthorityOwner && CanReceiveHostileActions)
            {
                leashState.RecordCombatActivity(transform.position, Time.time);
            }
        }

        private void OnDied(MMOCombatant deadCombatant)
        {
            if (deadCombatant != combatant)
            {
                return;
            }

            ClearCombat(false);
            StopMoving();
            AwardDeathRewards();
            BecomeCorpse();
        }

        private void AwardDeathRewards()
        {
            if (definition == null || !TryResolveLastDamageParticipant(out MMOPlayerParticipant sourceParticipant))
            {
                return;
            }

            Vector3 eventPosition = transform.position;
            MMOPartyExperienceRewardService.AwardEnemyExperience(
                definition,
                sourceParticipant,
                eventPosition,
                rewardEligibility.PartyExperienceRadius);
            MMOPartyQuestCreditService.AwardKillCredit(
                definition,
                definition != null ? definition.name : gameObject.name,
                SpawnId,
                sourceParticipant,
                eventPosition,
                rewardEligibility.PartyCreditRadius);
            if (MMOGameplaySessionService.IsHostAuthority)
                RPGClone.Multiplayer.MMORealmServer.RequestCheckpoint();
        }

        private void BecomeCorpse()
        {
            corpseActive = true;
            creatureAnimator?.SetDeadState(true);
            if (bandit) bandit.SetDead(true);
            if (!MMORealmConfiguration.IsServerProcess) lootableCorpse.SetCorpsePicking(true, colliders);
            identity.SetSelectable(false);
            if (agent != null)
            {
                agent.enabled = false;
            }

            lootableCorpse.LootEmptied -= OnCorpseLooted;
            lootableCorpse.AllPersonalLootEmptied -= OnAllPersonalLooted;

            MMOCorpseLootState corpseLoot = null;
            if (TryResolveLastDamageParticipant(out MMOPlayerParticipant sourceParticipant))
            {
                corpseLoot = MMOPersonalLootService.GenerateCorpseLoot(
                    SpawnId,
                    definition,
                    sourceParticipant,
                    transform.position,
                    rewardEligibility.PartyLootRadius);
                MMOPersonalLootService.PublishCorpseLoot(corpseLoot);
                lootableCorpse.SetPersonalLoot(corpseLoot);
            }
            else
            {
                lootableCorpse.ClearLoot();
            }

            if (corpseLoot != null && (corpseLoot.HasSkin || corpseLoot.HasAnyUnlootedItems()))
            {
                lootableCorpse.AllPersonalLootEmptied += OnAllPersonalLooted;
                BeginDespawn(corpseLoot.HasAnyUnlootedItems() ? definition.UnlootedCorpseDespawnSeconds : 20f);
            }
            else
            {
                BeginDespawn(definition.EmptyCorpseDespawnSeconds);
            }
        }

        private void OnCorpseLooted(MMOLootableCorpse corpse)
        {
            lootableCorpse.LootEmptied -= OnCorpseLooted;
            BeginDespawn(definition != null ? definition.LootedCorpseDespawnSeconds : 2.5f);
        }

        private void OnAllPersonalLooted(MMOLootableCorpse corpse)
        {
            if (corpse.HasSkin)
            {
                BeginDespawn(20f);
                return;
            }
            lootableCorpse.LootEmptied -= OnCorpseLooted;
            lootableCorpse.AllPersonalLootEmptied -= OnAllPersonalLooted;
            BeginDespawn(definition != null ? definition.LootedCorpseDespawnSeconds : 2.5f);
        }

        private void BeginDespawn(float delaySeconds)
        {
            if (despawnRoutine != null)
            {
                StopCoroutine(despawnRoutine);
            }

            corpseDespawnEndTime = Time.time + Mathf.Max(0f, delaySeconds);
            despawnRoutine = StartCoroutine(DespawnAndRespawn(delaySeconds));
        }

        private IEnumerator DespawnAndRespawn(float corpseDelaySeconds)
        {
            if (corpseDelaySeconds > 0f)
            {
                yield return new WaitForSeconds(corpseDelaySeconds);
            }

            SetPresentationActive(false);
            lootableCorpse.SetCorpsePicking(false, colliders);
            lootableCorpse.ClearLoot();
            respawning = true;

            float respawnDelay = definition != null
                ? definition.RespawnSeconds
                : MMOClassicRespawnDefaults.StandardOutdoorSeconds;
            respawnEndTime = Time.time + Mathf.Max(0f, respawnDelay);
            if (respawnDelay > 0f)
            {
                yield return new WaitForSeconds(respawnDelay);
            }

            Respawn();
            despawnRoutine = null;
        }

        private void Respawn()
        {
            corpseActive = false;
            respawning = false;
            creatureAnimator?.SetDeadState(false);
            if (bandit)
            {
                bandit.SetDead(false);
                bandit.RollSpawn();
            }
            corpseDespawnEndTime = 0f;
            respawnEndTime = 0f;
            lastDamageSource = null;
            currentTarget = null;
            leashState.Reset(homePosition);
            waitingAtRoamPoint = false;
            nextRoamDecisionTime = 0f;
            transform.SetPositionAndRotation(homePosition, homeRotation);
            SetPresentationActive(true);
            configured = false;
            ConfigureFromDefinition(true);

            if (agent != null)
            {
                agent.enabled = true;
                EnsureAgentOnNavMesh();
                if (agent.isOnNavMesh)
                {
                    agent.Warp(homePosition);
                    agent.ResetPath();
                    agent.isStopped = false;
                }
            }

            identity.SetSelectable(true);
            identity.RestoreResources();
        }

        private bool TryResolveLastDamageParticipant(out MMOPlayerParticipant participant)
        {
            participant = default;
            if (lastDamageSource == null || lastDamageSource.Identity == null)
            {
                return false;
            }

            if (MMOGameplaySessionService.Players.TryGetParticipant(lastDamageSource.Identity, out participant))
            {
                return true;
            }

            participant = new MMOPlayerParticipant(
                MMOGameplaySessionService.LocalPlayer.ParticipantId,
                MMOGameplaySessionService.LocalPlayer.CharacterId,
                lastDamageSource.Identity == MMOGameplaySessionService.LocalPlayer.Identity,
                MMOGameplaySessionService.IsHostAuthority,
                lastDamageSource.Identity);
            return participant.IsValid;
        }

        private bool IsValidTarget(MMOCharacterIdentity target)
        {
            if (target == null || target == identity || !MMOFactionRules.CanDamage(identity, target))
            {
                return false;
            }

            MMOCombatant targetCombatant = target.GetComponent<MMOCombatant>();
            return targetCombatant != null && targetCombatant.IsAlive;
        }

        private float GetAttackRange()
        {
            if (identity.Stats != null)
            {
                return identity.Stats.MeleeRange;
            }

            return definition.AutoAttackAbility != null ? definition.AutoAttackAbility.Range : definition.StoppingDistance;
        }

        private float GetMovementSpeedMultiplier()
        {
            return identity != null && identity.Stats != null ? identity.Stats.MovementSpeedMultiplier : 1f;
        }

        private float GetAuthoritativeWorldSpeed()
        {
            if (Time.time < committedUntil) return 0f;
            if (bandit && bandit.Pursuit.Crossing) return bandit.Pursuit.Speed;
            if (corpseActive || respawning || combatant == null || !combatant.IsAlive || !CanMoveOnNavMesh())
            {
                return 0f;
            }

            if (agent.isStopped)
            {
                return 0f;
            }

            Vector3 velocity = agent.velocity;
            velocity.y = 0f;
            return velocity.magnitude;
        }

        private bool TryGetRandomNavMeshPoint(Vector3 origin, float radius, out Vector3 point)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * radius;
                Vector3 candidate = origin + new Vector3(offset.x, 0f, offset.y);
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, agent.areaMask))
                {
                    point = hit.position;
                    return true;
                }
            }

            point = origin;
            return false;
        }

        private void EnsureAgentOnNavMesh()
        {
            if (agent == null || !agent.enabled || agent.isOnNavMesh)
            {
                return;
            }

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, agent.areaMask))
            {
                agent.Warp(hit.position);
            }
        }

        private bool CanMoveOnNavMesh()
        {
            return agent != null && agent.enabled && agent.isOnNavMesh && !IsMovementPrevented();
        }

        private void StopMoving()
        {
            roaming = pursuing = false;
            if (!agent || !agent.enabled || !agent.isOnNavMesh) return;
            if (!agent.isStopped) agent.isStopped = true;
            if (agent.hasPath || agent.pathPending) agent.ResetPath();
            if (!agent.autoBraking) agent.autoBraking = true;
        }

        private bool IsMovementPrevented()
        {
            if (buffController == null)
            {
                buffController = GetComponent<MMOCharacterBuffController>();
            }

            return buffController != null && buffController.IsMovementPrevented;
        }

        private void EnsureReferences()
        {
            if (identity == null)
            {
                identity = GetComponent<MMOCharacterIdentity>();
            }

            if (combatant == null)
            {
                combatant = GetComponent<MMOCombatant>();
            }

            if (abilitySystem == null)
            {
                abilitySystem = GetComponent<MMOAbilitySystem>();
            }

            if (autoAttackController == null)
            {
                autoAttackController = GetComponent<MMOAutoAttackController>();
            }

            if (creatureAnimator == null)
            {
                creatureAnimator = GetComponent<MMOCreatureAnimator>();
            }

            if (buffController == null)
            {
                buffController = GetComponent<MMOCharacterBuffController>();
            }

            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }

            if (lootableCorpse == null)
            {
                lootableCorpse = GetComponent<MMOLootableCorpse>();
                if (lootableCorpse == null)
                {
                    lootableCorpse = gameObject.AddComponent<MMOLootableCorpse>();
                }
            }
        }

        private MMOCharacterIdentity ResolveSnapshotTarget(EnemySnapshot snapshot)
        {
            if (snapshot == null
                || !snapshot.inCombat
                || string.IsNullOrWhiteSpace(snapshot.currentTargetCharacterId)
                || !MMOGameplaySessionService.Players.TryGetParticipantByCharacterId(
                    snapshot.currentTargetCharacterId,
                    out MMOPlayerParticipant participant))
            {
                return null;
            }

            return participant.Identity;
        }

        private void RefreshAuthorityMode()
        {
            bool isAuthority = IsAuthorityOwner;
            if (authorityModeInitialized && lastAuthorityMode == isAuthority)
            {
                return;
            }

            authorityModeInitialized = true;
            lastAuthorityMode = isAuthority;
            SetAuthorityEventSubscriptions(isAuthority);

            if (agent == null)
            {
                return;
            }

            if (!isAuthority)
            {
                committedUntil = 0;
                pursuing = roaming = false;
                if (agent.enabled && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.ResetPath();
                }

                agent.enabled = false;
                return;
            }

            if (bandit && bandit.AppearanceSeed == 0) bandit.RollSpawn();
            proxyHasSnapshot = false;
            proxyWorldSpeed = 0f;
            lastAppliedSnapshotUtcTicks = 0;
            if (!corpseActive && !respawning && combatant != null && combatant.IsAlive)
            {
                agent.enabled = true;
                EnsureAgentOnNavMesh();
            }
        }

        private void SetAuthorityEventSubscriptions(bool subscribe)
        {
            if (combatant == null || authorityEventsSubscribed == subscribe)
            {
                return;
            }

            if (abilitySystem) abilitySystem.AbilityReleased -= OnEnemyRelease;
            combatant.Damaged -= OnDamaged;
            combatant.Missed -= OnMissed;
            combatant.DamageDealt -= OnDamageDealt;
            combatant.Died -= OnDied;
            if (subscribe)
            {
                abilitySystem.AbilityReleased += OnEnemyRelease;
                combatant.Damaged += OnDamaged;
                combatant.Missed += OnMissed;
                combatant.DamageDealt += OnDamageDealt;
                combatant.Died += OnDied;
            }

            authorityEventsSubscribed = subscribe;
        }

        private void EnsureSpawnId()
        {
            if (!string.IsNullOrWhiteSpace(stableSpawnId))
            {
                return;
            }

            string sceneKey = gameObject.scene.IsValid()
                ? string.IsNullOrWhiteSpace(gameObject.scene.path) ? gameObject.scene.name : gameObject.scene.path
                : "runtime";
            stableSpawnId = $"{sceneKey}:{BuildHierarchyPath(transform)}";
        }

        private static string BuildHierarchyPath(Transform current)
        {
            if (current == null)
            {
                return string.Empty;
            }

            Stack<string> segments = new();
            Transform walker = current;
            while (walker != null)
            {
                int siblingIndex = walker.GetSiblingIndex();
                segments.Push($"{walker.name}[{siblingIndex}]");
                walker = walker.parent;
            }

            return string.Join("/", segments);
        }

        private void RegisterSpawn()
        {
            EnsureSpawnId();
            if (!string.IsNullOrWhiteSpace(stableSpawnId))
            {
                ActiveEnemiesBySpawnId[stableSpawnId] = this;
            }
        }

        private void UnregisterSpawn()
        {
            if (!string.IsNullOrWhiteSpace(stableSpawnId)
                && ActiveEnemiesBySpawnId.TryGetValue(stableSpawnId, out MMOEnemyController registered)
                && registered == this)
            {
                ActiveEnemiesBySpawnId.Remove(stableSpawnId);
            }
        }

        private void CachePresentationComponents()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
        }

        private void SetPresentationActive(bool active)
        {
            renderers ??= GetComponentsInChildren<Renderer>(true);
            colliders ??= GetComponentsInChildren<Collider>(true);

            if (bandit)
            {
                bandit.SetVisible(active);
            }
            else
            {
                foreach (Renderer cachedRenderer in renderers)
                {
                    if (cachedRenderer != null) cachedRenderer.enabled = active;
                }
            }

            foreach (Collider cachedCollider in colliders)
            {
                if (cachedCollider != null)
                {
                    cachedCollider.enabled = active && !IsCorpse;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawDebugGizmos || definition == null)
            {
                return;
            }

            Vector3 origin = Application.isPlaying ? homePosition : transform.position;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(origin, definition.RoamRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, definition.AggroRadius);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(origin, definition.LeashRadius);
            if (Application.isPlaying && leashState.Phase == MMOEnemyLeashPhase.Engaged)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(leashState.AnchorPosition, definition.LeashRadius);
            }
        }
    }
}
