using System;
using System.Collections.Generic;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Player;
using RPGClone.Services;
using UnityEngine;

namespace RPGClone.Multiplayer
{
    [DisallowMultipleComponent]
    public sealed partial class MMORealmActor : MonoBehaviour
    {
        private MMOCharacterPersistenceAgent persistence;
        private MMOCharacterIdentity identity;
        private readonly Water.MMOBreath breath = new();
        private Combat.MMOCombatant combatant;
        private float lastSentBreath = Water.MMOBreath.Capacity;
        public float AimPitch => Mathf.Clamp(controls?.pitch ?? 0, -89, 89);
        private MMOPlayerMotor motor;
        private Abilities.MMOAbilitySystem abilities;
        private uint poseSequence;
        private static int nextLifeRevision;
        private MMODeathWalk death;
        private double releaseAt;
        private Buffs.MMOCharacterBuffController buffs;
        private Crafting.MMOCrafting crafting;
        private static long activitySequence;
        public bool IsInteracting => interactionWorldId != null && Time.unscaledTime < interactionReadyAt;
        private float nextPublish;
        private float nextRuntime;
        private readonly HashSet<string> commands = new();
        private readonly Queue<string> commandOrder = new();
        private uint inputSequence;
        private Vector3 inputOrigin;
        private uint observedJumpSequence;
        private float inputAt;
        private MMORealmInput controls;
        private string interactionWorldId;
        private float interactionReadyAt;
        private float interactionExpiresAt;
        private Vector3 interactionOrigin;
        public ulong ClientId { get; private set; }
        public MMORealmAdmission Admission { get; private set; }
        public string CharacterId => Admission.characterData.characterId;
        public float AimYaw => controls?.yaw ?? transform.eulerAngles.y;
        private bool newFacing;

        public bool ConsumeFacing()
        {
            bool fresh = newFacing && Time.unscaledTime - inputAt <= .3f;
            newFacing = false;
            return fresh;
        }
        public MMOInputState MovementInput
        {
            get
            {
                if (controls == null || Time.unscaledTime - inputAt > 0.3f) return default;
                bool jump = controls.jump;
                controls.jump = false;
                return new MMOInputState(controls.forward, controls.strafe, controls.turn, jump, false, controls.facingCamera, Vector2.zero, 0, controls.ascend, controls.descend);
            }
        }

        public void ReceiveInput(MMORealmInput input)
        {
            if (input.sequence <= inputSequence) return;
            inputSequence = input.sequence;
            if (input.lifeRevision != death.revision || death.phase == MMOLifePhase.Fallen ||
                buffs && buffs.IsPetrified || abilities && abilities.ChargeElapsed >= 0f)
            {
                controls = null;
                newFacing = false;
                observedJumpSequence = input.jumpSequence;
                return;
            }
            newFacing = true;
            inputOrigin = transform.position;
            bool newJump = input.jumpSequence != observedJumpSequence;
            observedJumpSequence = input.jumpSequence;
            input.jump = newJump || controls != null && controls.jump;
            controls = input;
            inputAt = Time.unscaledTime;
        }

        public void BeginWorldInteraction(string worldId, float seconds, bool interruptOnCombat = false)
        {
            CompleteWorldInteraction();
            if (interruptOnCombat && TryGetComponent(out Combat.MMOCombatant fighter))
                fighter.CombatActivity += InterruptOpening;
            interactionWorldId = worldId;
            interactionReadyAt = Time.unscaledTime + Mathf.Max(0f, seconds);
            interactionExpiresAt = interactionReadyAt + 60f;
            interactionOrigin = transform.position;
        }

        public bool CanCompleteWorldInteraction(string worldId) => interactionWorldId == worldId
            && Time.unscaledTime + 0.15f >= interactionReadyAt && Time.unscaledTime <= interactionExpiresAt
            && (transform.position - interactionOrigin).sqrMagnitude <= 0.25f;

        private void InterruptOpening(Combat.MMOCombatant fighter)
        {
            if (IsInteracting) CompleteWorldInteraction();
        }

        public void CompleteWorldInteraction()
        {
            if (interactionWorldId != null && TryGetComponent(out Combat.MMOCombatant fighter))
                fighter.CombatActivity -= InterruptOpening;
            interactionWorldId = null;
        }

        public bool RememberCommand(string requestId)
        {
            if (!commands.Add(requestId)) return false;
            commandOrder.Enqueue(requestId);
            while (commandOrder.Count > 2048) commands.Remove(commandOrder.Dequeue());
            return true;
        }

        public bool SetActionBarPreferences(List<MMOActionBarSlotSaveData> slots)
        {
            if (slots == null || slots.Count > 128) return false;
            HashSet<int> indices = new();
            foreach (MMOActionBarSlotSaveData slot in slots)
            {
                if (slot == null || slot.slotIndex < 0 || slot.slotIndex >= 128 || !indices.Add(slot.slotIndex)
                    || !Enum.IsDefined(typeof(RPGClone.UI.MMOActionBarSlotBindingType), slot.bindingType)
                    || !Enum.IsDefined(typeof(UnityEngine.InputSystem.Key), slot.key)) return false;
            }
            persistence.SetRealmActionBarPreferences(slots);
            return true;
        }

        public MMORealmMail Mail { get; } = new();
        public Inventory.MMOBank Bank { get; private set; }
        public MMOStatisticsTracker Statistics { get; private set; }

        public void Initialize(ulong clientId, MMORealmAdmission admission, Vector3 spawn)
        {
            ClientId = clientId;
            Admission = admission;
            identity = GetComponent<MMOCharacterIdentity>();
            combatant = GetComponent<Combat.MMOCombatant>();
            motor = GetComponent<MMOPlayerMotor>();
            abilities = GetComponent<Abilities.MMOAbilitySystem>();
            buffs = GetComponent<Buffs.MMOCharacterBuffController>() ?? gameObject.AddComponent<Buffs.MMOCharacterBuffController>();
            persistence = GetComponent<MMOCharacterPersistenceAgent>();
            admission.characterData.RetireTestStock();
            Bank = new Inventory.MMOBank(admission.characterData.bank, MMORealmContent.Current.FindItem);
            // Public participant snapshots must never contain the contents of the vault.
            admission.characterData.bank = null;
            persistence.ApplyRealmState(admission.characterData, true);
            Statistics = new MMOStatisticsTracker(admission.characterData.statistics, combatant,
                GetComponent<Quests.MMOCurrencyWallet>(), Time.unscaledTimeAsDouble);
            identity.Rage.Reset();
            if (buffs && admission.characterData.brews != null)
            {
                long elapsed = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - admission.characterData.brewSavedAt;
                buffs.RestoreBrews(admission.characterData.brews, Mathf.Max(0, elapsed / 1000f));
            }
            crafting = GetComponent<Crafting.MMOCrafting>();
            persistence.enabled = false;
            bool sameWorld = admission.characterData.sceneName == MMORealmConfiguration.WorldScene;
            Vector3 position = sameWorld ? admission.characterData.position.ToVector3() : spawn;
            if (MMORealmConfiguration.UseHighlands && sameWorld && position != Vector3.zero && admission.characterData.currentHealth <= 0)
            {
                death = admission.characterData.death;
                // Older checkpoints have a position and zero HP but no graveyard data.
                if (death.phase == MMOLifePhase.Living)
                    death = MMODeathWalk.Fallen(position, admission.characterData.rotationEuler.ToVector3().y);
                else
                    death.Resume(admission.characterData.deathSavedAt, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                releaseAt = Time.unscaledTimeAsDouble + death.secondsLeft;
                if (death.phase == MMOLifePhase.Fallen) position = death.corpse;
            }
            else if (position == Vector3.zero || admission.characterData.currentHealth <= 0)
            {
                position = spawn;
                identity.Health.SetCurrent(identity.Health.MaxValue);
                identity.Mana.SetCurrent(identity.Mana.MaxValue);
            }
            transform.SetPositionAndRotation(position, sameWorld ? Quaternion.Euler(admission.characterData.rotationEuler.ToVector3()) : transform.rotation);
            if (MMORealmConfiguration.UseHighlands)
            {
                combatant.Died += OnDeath;
                StartLifePhase(position);
            }
            MMOGameplaySessionService.RegisterPlayerCharacter(identity, admission.characterData.accountId, CharacterId, false, true);
            if (!TryGetComponent(out MMOSharedSessionReplicator _)) gameObject.AddComponent<MMOSharedSessionReplicator>();
        }

        private void OnDeath(Combat.MMOCombatant target)
        {
            if (death.phase != MMOLifePhase.Living) return;
            var point = transform.position;
            // Keep the body on a surface even if the lethal hit landed during a jump.
            bool grounded = false;
            foreach (var hit in Physics.RaycastAll(point + Vector3.up * .15f, Vector3.down, 200,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<Combat.MMOCombatant>() || hit.point.y > transform.position.y + .15f) continue;
                if (!grounded || hit.point.y > point.y) point = hit.point;
                grounded = true;
            }
            pole = default;
            buffs.SetTotems(0);
            death = MMODeathWalk.Fallen(point, transform.eulerAngles.y);
            releaseAt = Time.unscaledTimeAsDouble + MMODeathWalk.ReleaseDelay;
            abilities.CancelActiveCast("You died.");
            GetComponent<Combat.MMOAutoAttackController>().StopAutoAttack();
            CompleteWorldInteraction();
            StartLifePhase(point);
            nextPublish = 0;
            MMORealmServer.RequestCheckpoint();
        }

        private void StartLifePhase(Vector3 destination)
        {
            death.revision = ++nextLifeRevision;
            controls = null;
            newFacing = false;
            inputOrigin = destination;
            motor.SetLife(death, destination, transform.rotation);
        }

        public bool TryDeathAction(string action, int revision)
        {
            if (combatant.IsAlive || !death.TryChange(action, revision, transform.position, out var destination)) return false;
            if (death.phase == MMOLifePhase.Living)
            {
                identity.Health.SetCurrent((identity.Health.MaxValue + 1) / 2);
                identity.Mana.SetCurrent((identity.Mana.MaxValue + 1) / 2);
                identity.Rage.Reset();
            }
            if (death.phase == MMOLifePhase.Spirit)
                transform.rotation = death.Graveyard.Facing * Quaternion.Euler(0, 180, 0);
            StartLifePhase(destination);
            return true;
        }

        private MMODeathWalk CurrentLife()
        {
            if (death.phase == MMOLifePhase.Fallen)
                death.secondsLeft = Mathf.Max(0, (float)(releaseAt - Time.unscaledTimeAsDouble));
            return death;
        }

        // Final checkpoints may wait for an earlier save to finish after disconnect.
        private void OnDisable() => Statistics?.Stop(Time.unscaledTimeAsDouble);

        // Only realm checkpoints use wall time. Clients receive durations with the activity sequence.
        public MMORealmCharacterData Capture()
        {
            var data = new MMORealmCharacterData();
            persistence.Capture(data);
            data.death = CurrentLife();
            data.deathSavedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            data.bank = Bank.Capture();
            data.statistics = Statistics.Capture(Time.unscaledTimeAsDouble);
            data.brews = buffs ? buffs.CaptureBrews() : null;
            data.brewSavedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return data;
        }

        public void PublishCharacter()
        {
            MMOCharacterSaveData state = persistence.CaptureCurrentCharacterData();
            state.bank = null;
            var activity = new Crafting.MMOActivitySnapshot { sequence = ++activitySequence, death = CurrentLife() };
            crafting.Capture(activity);
            if (buffs)
            {
                activity.pole = pole;
                activity.totemEffects = buffs.TotemEffects;
                buffs.CaptureStance(activity);
                buffs.CaptureMeals(activity);
                activity.brews = buffs.CaptureBrews();
            }
            MMOSharedSessionState.UpsertParticipant(new MMOSessionParticipantSnapshot
            {
                participantId = state.accountId, accountId = state.accountId, characterId = CharacterId,
                inCombat = combatant.IsInCombat,
                attacking = GetComponent<Combat.MMOAutoAttackController>()?.IsAutoAttacking == true,
                shootingWand = GetComponent<Combat.MMOAutoAttackController>()?.IsShooting == true,
                activity = activity, characterData = state, sceneName = MMORealmConfiguration.WorldScene,
                sessionId = MMORealmConfiguration.RealmId, isHost = false
            });
        }

        private MMOGroundPose ResolveGroundPose()
        {
            if (!combatant.IsAlive || !motor || !motor.IsGrounded || motor.CurrentPlanarSpeed > .05f)
                return MMOGroundPose.Standing;
            if (!buffs) buffs = GetComponent<Buffs.MMOCharacterBuffController>();
            bool fresh = controls != null && Time.unscaledTime - inputAt <= .3f;
            // The owner starts the bar after world.begin is acknowledged. Only replicate
            // the visual intent while this actor has an accepted interaction.
            bool opening = fresh && controls.interactionCasting && interactionWorldId != null
                && Time.unscaledTime <= interactionExpiresAt;
            return MMOGroundInteraction.Resolve(buffs && buffs.IsEatingOrDrinking,
                opening || crafting.Busy, fresh && controls.lootWindowOpen);
        }

        private void Update()
        {
            if (MMORealmConfiguration.UseHighlands && death.phase == MMOLifePhase.Living && !combatant.IsAlive)
                OnDeath(combatant);
            if (death.phase == MMOLifePhase.Fallen && Time.unscaledTimeAsDouble >= releaseAt &&
                TryDeathAction("death.release", death.revision))
            {
                nextPublish = 0;
                MMORealmServer.RequestCheckpoint();
            }
            crafting.Tick(this);
            if (interactionWorldId != null && (!combatant.IsAlive || (transform.position - interactionOrigin).sqrMagnitude > .25f))
                CompleteWorldInteraction();
            bool submerged = combatant.IsAlive && Water.MMOWaterBody.At(transform.position, Water.MMOWaterBody.BreathDepth);
            int damage = breath.Advance(submerged, Time.deltaTime, identity.Health.MaxValue);
            if (damage > 0) combatant.ApplyResolvedDamage(null, null, damage);
            if (lastSentBreath != breath.Seconds && (Mathf.Abs(lastSentBreath - breath.Seconds) >= .24f ||
                breath.Seconds == 0 || breath.Seconds == Water.MMOBreath.Capacity))
            {
                lastSentBreath = breath.Seconds;
                MMORealmMessages.SendBreath(ClientId, lastSentBreath);
            }

            if (Time.unscaledTime >= nextPublish)
            {
                nextPublish = Time.unscaledTime + 0.5f;
                if (combatant.IsAlive && TryGetComponent(out RPGClone.Quests.MMOQuestLog quests))
                    quests.CheckDiscoveries(transform.position);
                PublishCharacter();
                if (Statistics.TryPublish(Time.unscaledTimeAsDouble, out var totals))
                    MMORealmMessages.SendStatistics(ClientId, totals);
            }
            if (Time.unscaledTime >= nextRuntime)
            {
                nextRuntime = Time.unscaledTime + 0.05f;
                MMOSharedSessionState.UpsertParticipantRuntime(MMORealmConfiguration.RealmId, CharacterId,
                    transform.position, transform.eulerAngles, identity.Health.CurrentValue, identity.Mana.CurrentValue, ResolveGroundPose(),
                    inputSequence, inputOrigin, ++poseSequence, abilities.ChargeElapsed, buffs ? buffs.PetrifySeconds : 0,
                    (byte)identity.Rage.Meter.CurrentValue, death.revision);
            }
        }
    }
}
