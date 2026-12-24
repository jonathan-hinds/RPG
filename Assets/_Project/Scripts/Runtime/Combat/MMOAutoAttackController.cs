using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Services;
using RPGClone.Inventory;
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
        internal const float WandLead = 0.45f;
        private MMOAbilityDefinition shoot;
        private MMOItemDefinition firingWand;
        private Vector3 aimPosition;
        internal bool ReleasingShot { get; private set; }
        private bool remoteWand;
        private bool confirmedAttack;
        private long wandSequence;
        public bool IsShooting => remoteWand || (shoot != null && currentTarget != null);

        // The draw state lasts for the entire auto-repeat, independently of the swing clip.
        // The server sends it alongside the ordered participant activity, including on late join.
        internal void ProjectWand(bool active, long sequence, bool attacking = false)
        {
            if (sequence <= wandSequence) return;
            wandSequence = sequence;
            if (MMOGameplaySessionService.LocalPlayer.PlayerObject != gameObject)
            {
                remoteWand = active;
                return;
            }
            if (!currentTarget) return;
            if (attacking && active == (shoot != null)) confirmedAttack = true;
            else if (confirmedAttack) ClearAttack();
        }

        internal void ShowRemoteWeapon(bool wand)
        {
            if (MMOGameplaySessionService.LocalPlayer.PlayerObject != gameObject && !MMOGameplaySessionService.IsHostAuthority)
                remoteWand = wand;
        }

        internal void CancelShooting()
        {
            if (shoot) StopAutoAttack();
        }

        public MMOAbilityDefinition AutoAttackAbility => shoot != null ? shoot : autoAttackAbility;
        public MMOAbilityDefinition ActiveAttack => currentTarget != null ? AutoAttackAbility : null;

        internal static MMOItemDefinition EquippedWand(Component owner)
        {
            var wand = owner.GetComponent<MMOCharacterEquipment>()?.GetEquippedItem(MMOEquipmentSlotType.Ranged);
            return wand != null && wand.IsWand ? wand : null;
        }

        private bool LostAim => shoot != null && ((transform.position - aimPosition).sqrMagnitude > 0.0004f
            || !firingWand || EquippedWand(this) != firingWand || abilitySystem.IsCasting);

        private void OnEnable()
        {
            EnsureInitialized();
            abilitySystem.AbilityUsed += OnUsed;
            abilitySystem.CastStarted += OnCasting;
        }

        private void OnDisable()
        {
            if (!abilitySystem) return;
            abilitySystem.AbilityUsed -= OnUsed;
            abilitySystem.CastStarted -= OnCasting;
        }

        private void OnCasting(MMOAbilitySystem system, MMOAbilityDefinition ability, MMOCharacterIdentity target, float duration)
        {
            remoteWand = false;
            CancelShooting();
        }

        private void OnUsed(MMOAbilitySystem system, MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            if (ability != null && !ability.IsWandShot)
            {
                remoteWand = false;
                CancelShooting();
            }
        }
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
                if (LostAim || (shoot && !currentTarget)) StopAutoAttack();
                else if (currentTarget != null) UpdateAutoAttack();
                return;
            }

            if ((handleRightClickInput || currentTarget != null || shoot) && MMOGameplaySessionService.LocalPlayer.PlayerObject == gameObject)
            {
                if (LostAim || (shoot && !currentTarget)) StopAutoAttack();
                HandleRightClickAttack();
                if (currentTarget != null && (!combatant.IsAlive || currentTarget.Health.CurrentValue <= 0))
                    StopAutoAttack();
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

        public void ToggleSelectedAttack(MMOAbilityDefinition ability)
        {
            if (targetSelectionController) ToggleAutoAttack(targetSelectionController.CurrentTarget, ability);
        }

        public void ToggleAutoAttack(MMOCharacterIdentity target, MMOAbilityDefinition requested = null)
        {
            if (IsAutoAttacking && currentTarget == target && AutoAttackAbility == (requested ?? autoAttackAbility))
            {
                StopAutoAttack();
                return;
            }

            StartAutoAttack(target, requested);
        }

        public bool StartAutoAttack(MMOCharacterIdentity target, MMOAbilityDefinition requested = null)
        {
            EnsureInitialized();
            if (!combatant || !combatant.IsAlive || combatant.IsPetrified || !abilitySystem || !autoAttackAbility || !target || target == combatant.Identity)
                return false;
            bool routed = Multiplayer.MMORealmCommands.ShouldRoute(this);
            var next = requested != null && requested.IsWandShot ? requested : null;
            // Like targeted spells, let the realm decide whether a player is a legal duel
            // opponent. The local duel snapshot can still be on the countdown revision.
            bool playerMeleeRequest = routed && !next && MMOGameplaySessionService.Players.TryGetParticipant(target, out _);
            if (!playerMeleeRequest && !IsValidAttackTarget(combatant.Identity, target)) return false;
            var wand = next ? EquippedWand(this) : null;
            if (next && (!wand || !abilitySystem.KnowsAbility(next) || abilitySystem.IsCasting
                || GetComponent<MMOCharacterCustomization>()?.CharacterClass != MMOPlayableClass.Mage
                || !GetComponent<MMOCharacterEquipment>().CanEquip(wand)))
                return abilitySystem.RejectShot(next, target);

            if (currentTarget == target && shoot == next && firingWand == wand)
            {
                if (routed && !next) RequestAttack(target, false, ++attackRequest);
                return true;
            }
            shoot = next;
            confirmedAttack = false;
            firingWand = wand;
            aimPosition = transform.position;
            if (routed)
            {
                currentTarget = target;
                hasSwingTimer = nextSwingTime > Time.time;
                RequestAttack(target, next != null, ++attackRequest);
                return true;
            }
            if (!shoot && !abilitySystem.KnowsAbility(autoAttackAbility)) abilitySystem.LearnAbility(autoAttackAbility);
            if (shoot)
            {
                currentSwingDuration = wand.WeaponSpeedSeconds;
                nextSwingTime = Mathf.Max(nextSwingTime, Time.time + WandLead);
            }
            currentTarget = target;
            // Arming an attack is not a hit. Damage and enemy aggro own combat membership.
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

        private int attackRequest;

        private async void RequestAttack(MMOCharacterIdentity target, bool wand, int request)
        {
            bool accepted = await Multiplayer.MMORealmMessages.SendAndWaitAsync(new Multiplayer.MMORealmCommand
            {
                kind = wand ? "ability.use" : "attack.start", id = wand ? MMOAbilityDefinition.ShootId : null,
                target = Multiplayer.MMORealmCommandRouter.TargetId(target)
            });
            if (this && request == attackRequest && currentTarget == target && !accepted && !confirmedAttack)
                ClearAttack();
        }

        public void StopAutoAttack()
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
                RPGClone.Multiplayer.MMORealmCommands.Send("attack.stop");
            ClearAttack();
        }

        private void ClearAttack()
        {
            attackRequest++;
            confirmedAttack = remoteWand = false;
            currentTarget = null;
            shoot = null;
            firingWand = null;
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
            if (mouse == null || !mouse.rightButton.wasPressedThisFrame || RPGClone.UI.MMOEnchantTarget.BlocksClick)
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

            // An ordinary right-click on a friendly player should only select them.
            if (target.Faction == MMOEntityFaction.Player
                && !MMOFactionRules.CanDamage(combatant.Identity, target)) return;
            StartAutoAttack(target);
        }

        private void UpdateAutoAttack()
        {
            EnsureInitialized();
            if (currentTarget == null || autoAttackAbility == null)
            {
                return;
            }

            if (combatant == null || !combatant.IsAlive || !IsValidAttackTarget(combatant.Identity, currentTarget))
            {
                StopAutoAttack();
                return;
            }

            if (combatant.Identity.Faction == MMOEntityFaction.Player &&
                currentTarget.TryGetComponent(out Enemies.MMOEnemyController enemy) && !enemy.CanReceiveHostileActions)
            {
                StopAutoAttack();
                return;
            }

            if (IsAutoAttackSuspendedByAbility())
            {
                swingWindupStarted = false;
                return;
            }

            if (!abilitySystem.IsInAbilityRange(AutoAttackAbility, currentTarget))
            {
                // A range miss is not a swing. Check again on the next server tick.
                if (shoot)
                {
                    swingWindupStarted = false;
                    nextSwingTime = Mathf.Max(nextSwingTime, Time.time + WandLead);
                }
                else if (Time.time >= nextSwingTime) swingWindupStarted = false;
                return;
            }

            // A server-only turn reverses forward input when a player runs through the target.
            if (combatant.Identity.Faction != MMOEntityFaction.Player) FaceCurrentTarget();
            TryStartSwingWindup();

            if (Time.time < nextSwingTime)
            {
                return;
            }

            // Sample once so the release event and the server's next swing use the same speed.
            currentSwingDuration = GetSwingDuration();
            bool released;
            ReleasingShot = shoot != null;
            try { released = abilitySystem.TryUseAbility(AutoAttackAbility, currentTarget, out _); }
            finally { ReleasingShot = false; }
            if (!released)
            {
                nextSwingTime = Time.time + failedAttemptRetrySeconds;
                swingWindupStarted = false;
                return;
            }

            ScheduleNextSwing(currentSwingDuration);
        }

        private float GetSwingDuration()
        {
            return firingWand ? firingWand.WeaponSpeedSeconds : Mathf.Max(0.1f, MMOCombatResolver.GetAttackSpeed(combatant.Identity));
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

            float leadSeconds = shoot ? WandLead : attackPresentation != null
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
                AutoAttackAbility,
                currentTarget,
                currentSwingDuration,
                nextSwingTime);
            AutoAttackWindupStarted?.Invoke(this, AutoAttackAbility, currentTarget, currentSwingDuration, nextSwingTime);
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
            return MMOTargetSelectionController.RaycastUnit(ray, out RaycastHit hit, maxInteractionDistance, interactionMask)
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
