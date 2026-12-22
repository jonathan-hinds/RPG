using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Services;
using RPGClone.Targeting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RPGClone.Combat
{
    [RequireComponent(typeof(MMOAbilitySystem))]
    [RequireComponent(typeof(MMOCombatant))]
    public sealed class MMOAutoAttackController : MonoBehaviour
    {
        [SerializeField] private MMOAbilityDefinition autoAttackAbility;
        [SerializeField] private MMOTargetSelectionController targetSelectionController;
        [SerializeField] private Camera interactionCamera;
        [SerializeField] private bool handleRightClickInput = true;
        [SerializeField] private LayerMask interactionMask = ~0;
        [SerializeField, Min(1f)] private float maxInteractionDistance = 250f;
        [SerializeField] private bool selectRightClickedTarget = true;
        [SerializeField] private bool ignorePointerOverUi = true;
        [SerializeField] private bool faceTargetWhileAttacking = true;
        [SerializeField, Min(0f)] private float facingDegreesPerSecond = 720f;
        [SerializeField, Min(0.1f)] private float failedAttemptRetrySeconds = 0.5f;

        private MMOAbilitySystem abilitySystem;
        private MMOCombatant combatant;
        private IMMOAutoAttackPresentation attackPresentation;
        private MMOCharacterIdentity currentTarget;
        private float nextSwingTime;
        private float currentSwingDuration = 2f;
        private bool hasSwingTimer;
        private bool swingWindupStarted;

        public event System.Action<MMOAutoAttackController, MMOAbilityDefinition, MMOCharacterIdentity, float, float> AutoAttackWindupStarted;
        public MMOAbilityDefinition AutoAttackAbility => autoAttackAbility;
        public MMOCharacterIdentity CurrentTarget => currentTarget;
        public bool IsAutoAttacking => currentTarget != null;
        public bool IsAutoAttackSuspended => IsAutoAttackSuspendedByAbility();
        public bool HasActiveSwingTimer => hasSwingTimer && currentTarget != null;
        public float NextSwingTime => nextSwingTime;
        public float CurrentSwingDuration => Mathf.Max(0.1f, currentSwingDuration);

        private void Awake()
        {
            EnsureInitialized();
            if (interactionCamera == null)
            {
                interactionCamera = MMORuntimeSceneReferences.MainCamera;
            }
        }

        private void Update()
        {
            if (MMOGameplaySessionService.IsHostAuthority)
            {
                if (currentTarget != null) UpdateAutoAttack();
                return;
            }

            if ((handleRightClickInput || currentTarget != null) && MMOGameplaySessionService.LocalPlayer.PlayerObject == gameObject)
            {
                HandleRightClickAttack();
                if (currentTarget != null && (!combatant.IsAlive || currentTarget.Health.CurrentValue <= 0))
                    currentTarget = null;
            }
        }

        public void SetAutoAttackAbility(MMOAbilityDefinition ability)
        {
            autoAttackAbility = ability;
            if (abilitySystem != null)
            {
                abilitySystem.LearnAbility(ability);
            }
        }

        public void SetTargetSelectionController(MMOTargetSelectionController controller)
        {
            targetSelectionController = controller;
        }

        public void SetInteractionCamera(Camera camera)
        {
            interactionCamera = camera;
        }

        internal void SetFaceTargetWhileAttacking(bool value) => faceTargetWhileAttacking = value;

        public void SetHandleRightClickInput(bool value)
        {
            handleRightClickInput = value;
        }

        public void ToggleAutoAttack(MMOCharacterIdentity target)
        {
            if (IsAutoAttacking && currentTarget == target)
            {
                StopAutoAttack();
                return;
            }

            StartAutoAttack(target);
        }

        public bool StartAutoAttack(MMOCharacterIdentity target)
        {
            EnsureInitialized();
            if (combatant == null || !combatant.IsAlive || !IsValidAttackTarget(combatant.Identity, target)) return false;
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
            {
                if (!RPGClone.Multiplayer.MMORealmCommands.Send("attack.start", target: RPGClone.Multiplayer.MMORealmCommandRouter.TargetId(target))) return false;
                currentTarget = target;
                hasSwingTimer = nextSwingTime > Time.time;
                return true;
            }
            if (abilitySystem == null || autoAttackAbility == null) return false;

            if (!abilitySystem.KnowsAbility(autoAttackAbility))
            {
                abilitySystem.LearnAbility(autoAttackAbility);
            }

            if (currentTarget == target) return true;
            currentTarget = target;
            combatant.EngageCombatWith(target.GetComponent<MMOCombatant>());
            swingWindupStarted = false;
            if (combatant.Identity.Faction == MMOEntityFaction.Player)
            {
                // A ready weapon can swing immediately. Retargeting never resets its recovery.
                if (nextSwingTime <= Time.time)
                {
                    currentSwingDuration = GetSwingDuration();
                    nextSwingTime = Time.time;
                }
                hasSwingTimer = true;
            }
            else if (!hasSwingTimer || nextSwingTime <= Time.time)
            {
                ScheduleNextSwing(GetSwingDuration());
                if (!abilitySystem.IsInAbilityRange(autoAttackAbility, target))
                    nextSwingTime = Time.time + failedAttemptRetrySeconds;
            }

            return true;
        }

        public void StopAutoAttack()
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
                RPGClone.Multiplayer.MMORealmCommands.Send("attack.stop");
            MMOCombatant targetCombatant = currentTarget != null ? currentTarget.GetComponent<MMOCombatant>() : null;
            combatant?.DisengageCombatWith(targetCombatant);
            currentTarget = null;
            hasSwingTimer = false;
            // Keep the player's last weapon recovery even across stop/start or a killing blow.
            if (combatant == null || combatant.Identity.Faction != MMOEntityFaction.Player)
                nextSwingTime = 0f;
            swingWindupStarted = false;
        }

        public static bool IsValidAttackTarget(MMOCharacterIdentity source, MMOCharacterIdentity target)
        {
            MMOCombatant targetCombatant = target != null ? target.GetComponent<MMOCombatant>() : null;
            return source != null && target != source && targetCombatant != null && targetCombatant.IsAlive
                && MMOFactionRules.CanDamage(source, target);
        }

        public bool StopAutoAttackAgainst(MMOCharacterIdentity target)
        {
            if (target == null || currentTarget != target)
            {
                return false;
            }

            StopAutoAttack();
            return true;
        }

        public float GetAutoAttackCooldownRemaining()
        {
            return HasActiveSwingTimer ? Mathf.Max(0f, nextSwingTime - Time.time) : 0f;
        }

        public float GetAutoAttackCooldownNormalized()
        {
            return Mathf.Clamp01(GetAutoAttackCooldownRemaining() / CurrentSwingDuration);
        }

        private void HandleRightClickAttack()
        {
            if (!handleRightClickInput)
            {
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.wasPressedThisFrame)
            {
                return;
            }

            if (ignorePointerOverUi && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            MMOCharacterIdentity target = RaycastCharacter(mouse.position.ReadValue());
            if (target == null || target == combatant.Identity)
            {
                return;
            }

            if (selectRightClickedTarget && targetSelectionController != null)
            {
                targetSelectionController.SelectTarget(target);
            }

            StartAutoAttack(target);
        }

        private void UpdateAutoAttack()
        {
            EnsureInitialized();
            if (currentTarget == null || autoAttackAbility == null)
            {
                return;
            }

            MMOCombatant targetCombatant = currentTarget.GetComponent<MMOCombatant>();
            if (combatant == null || !combatant.IsAlive || targetCombatant == null || !targetCombatant.IsAlive)
            {
                StopAutoAttack();
                return;
            }

            if (IsAutoAttackSuspendedByAbility())
            {
                swingWindupStarted = false;
                return;
            }

            if (!abilitySystem.IsInAbilityRange(autoAttackAbility, currentTarget))
            {
                // A range miss is not a swing. Check again on the next server tick.
                if (Time.time >= nextSwingTime) swingWindupStarted = false;
                return;
            }

            FaceCurrentTarget();
            TryStartSwingWindup();

            if (Time.time < nextSwingTime)
            {
                return;
            }

            // Sample once so the release event and the server's next swing use the same speed.
            currentSwingDuration = GetSwingDuration();
            if (!abilitySystem.TryUseAbility(autoAttackAbility, currentTarget, out _))
            {
                nextSwingTime = Time.time + failedAttemptRetrySeconds;
                swingWindupStarted = false;
                return;
            }

            ScheduleNextSwing(currentSwingDuration);
        }

        private float GetSwingDuration()
        {
            return Mathf.Max(0.1f, MMOCombatResolver.GetAttackSpeed(combatant.Identity));
        }

        private void ScheduleNextSwing(float duration)
        {
            currentSwingDuration = duration;
            nextSwingTime = Time.time + currentSwingDuration;
            hasSwingTimer = true;
            swingWindupStarted = false;
        }

        private void TryStartSwingWindup()
        {
            if (swingWindupStarted || currentTarget == null || autoAttackAbility == null)
            {
                return;
            }

            float leadSeconds = attackPresentation != null
                ? attackPresentation.GetAutoAttackLeadSeconds(currentSwingDuration)
                : 0f;
            leadSeconds = Mathf.Clamp(leadSeconds, 0f, currentSwingDuration);
            if (Time.time < nextSwingTime - leadSeconds)
            {
                return;
            }

            swingWindupStarted = true;
            attackPresentation?.NotifyAutoAttackWindup(
                this,
                autoAttackAbility,
                currentTarget,
                currentSwingDuration,
                nextSwingTime);
            AutoAttackWindupStarted?.Invoke(this, autoAttackAbility, currentTarget, currentSwingDuration, nextSwingTime);
        }

        // Called only for a replicated release. A windup alone doesn't spend the swing.
        internal void ShowReplicatedSwing(float duration)
        {
            ScheduleNextSwing(duration > 0f ? duration : GetSwingDuration());
        }

        private bool IsAutoAttackSuspendedByAbility()
        {
            return abilitySystem != null && abilitySystem.IsCasting;
        }

        private void FaceCurrentTarget()
        {
            if (!faceTargetWhileAttacking || currentTarget == null)
            {
                return;
            }

            Vector3 direction = currentTarget.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                facingDegreesPerSecond * Time.deltaTime);
        }

        private MMOCharacterIdentity RaycastCharacter(Vector2 pointerPosition)
        {
            if (interactionCamera == null)
            {
                interactionCamera = MMORuntimeSceneReferences.MainCamera;
            }

            if (interactionCamera == null)
            {
                return null;
            }

            Ray ray = interactionCamera.ScreenPointToRay(pointerPosition);
            return Physics.Raycast(ray, out RaycastHit hit, maxInteractionDistance, interactionMask, QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<MMOCharacterIdentity>()
                : null;
        }

        private void EnsureInitialized()
        {
            if (abilitySystem == null)
            {
                abilitySystem = GetComponent<MMOAbilitySystem>();
            }

            if (combatant == null)
            {
                combatant = GetComponent<MMOCombatant>();
            }

            if (attackPresentation == null)
            {
                attackPresentation = GetComponent<IMMOAutoAttackPresentation>();
            }
        }
    }
}
