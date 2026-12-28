using System;
using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Enemies;
using RPGClone.Services;
using RPGClone.PlayerInteraction;
using UnityEngine;

namespace RPGClone.Combat
{
    [RequireComponent(typeof(MMOCharacterIdentity))]
    public sealed class MMOCombatant : MonoBehaviour
    {
        private static readonly HashSet<MMOCombatant> ActiveCombatantSet = new();

        [SerializeField, Min(0.1f)] private float combatDropDelaySeconds = 5f;

        private readonly HashSet<MMOCombatant> combatOpponents = new();
        private MMOCharacterIdentity identity;
        private float lastCombatActivityTime = float.NegativeInfinity;
        private bool inCombat;
        private float physicalRoundingRemainder;

        public static event Action<MMOCombatant> CombatantEnabled;
        public static event Action<MMOCombatant> CombatantDisabled;
        public event Action<MMOCombatant, MMOCombatant, MMOAbilityDefinition, int> Damaged;
        internal event Action<MMOCombatant, MMOCombatant, MMOAbilityDefinition, int> DirectHit;
        public event Action<MMOCombatant, MMOCombatant, MMOAbilityDefinition, int> DamageDealt;
        public event Action<MMOCombatant, MMOCombatant, MMOAbilityDefinition, int> CriticallyDamaged;
        public event Action<MMOCombatant, MMOCombatant, MMOAbilityDefinition, int> CriticalDamageDealt;
        public event Action<MMOCombatant, MMOCombatant, MMOAbilityDefinition, int> Healed;
        public event Action<MMOCombatant, MMOCombatant, MMOAbilityDefinition> Missed;
        public event Action<MMOCombatant, MMOCombatant, MMOAbilityDefinition, int> Blocked;
        public event Action<MMOCombatant> Died;
        public event Action<MMOCombatant> CombatActivity;
        public event Action<MMOCombatant, bool> CombatStateChanged;
        public static IReadOnlyCollection<MMOCombatant> ActiveCombatants => ActiveCombatantSet;
        public bool IsInCombat => inCombat;
        internal MMOCharacterBuffController PetrifiedTarget { get; set; }
        internal bool IsPetrified => TryGetComponent(out MMOCharacterBuffController buffs) && buffs.IsPetrified;

        public MMOCharacterIdentity Identity
        {
            get
            {
                EnsureInitialized();
                return identity;
            }
        }

        public bool IsAlive
        {
            get
            {
                EnsureInitialized();
                return identity != null && identity.Health.CurrentValue > 0;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            if (ActiveCombatantSet.Add(this))
            {
                CombatantEnabled?.Invoke(this);
            }
        }

        private void OnDisable()
        {
            ForceLeaveCombat();
            if (ActiveCombatantSet.Remove(this))
            {
                CombatantDisabled?.Invoke(this);
            }
        }

        private void Update()
        {
            if (!inCombat && identity && identity.Rage.Points > 0 && !Multiplayer.MMONetcodeSessionService.IsClientOnly)
                identity.Rage.Decay(Time.deltaTime);
            if (!inCombat)
            {
                return;
            }

            if (!IsAlive)
            {
                ForceLeaveCombat();
                return;
            }

            if (Multiplayer.MMONetcodeSessionService.IsClientOnly && identity.Faction == MMOEntityFaction.Player)
                return;

            PruneCombatOpponents();
            if (combatOpponents.Count == 0 && Time.time - lastCombatActivityTime >= combatDropDelaySeconds)
            {
                SetInCombat(false);
            }
        }

        public void ApplyDamage(MMOCombatant source, MMOAbilityDefinition ability, int amount, bool isCritical = false,
            bool publishToCombatEventStream = true, MMODamageSchool damageSchool = MMODamageSchool.Physical, bool periodic = false)
        {
            // Periodic effects are bleeds or spells. Only a direct physical impact checks armor.
            ApplyHit(source, ability, amount, isCritical, publishToCombatEventStream,
                !periodic && damageSchool == MMODamageSchool.Physical, periodic: periodic);
        }

        internal int ApplyHit(MMOCombatant source, MMOAbilityDefinition ability, float amount, bool isCritical,
            bool publishToCombatEventStream, bool applyArmor, int? weaponSkill = null, int elementalBonus = 0, bool periodic = false)
        {
            if (RPGClone.Multiplayer.MMONetcodeSessionService.IsClientOnly && publishToCombatEventStream) return 0;
            if (!IsAlive || amount <= 0 || !CanReceiveHostileActions()
                || (source != null && !MMOFactionRules.CanDamage(source.Identity, Identity)))
            {
                return 0;
            }

            // Apply once at impact, including periodic hits, elixirs and elemental weapon bonuses.
            // Replicated damage is already final and bypasses this method.
            float multiplier = (isCritical ? 2f : 1f) * MMOCombatResolver.OutgoingDamageMultiplier(source ? source.Identity : null, identity);
            // Only accepted, live contacts earn Rage. Misses exit in the resolver,
            // and replayed combat events never enter this path.
            bool liveHit = publishToCombatEventStream && source && source != this;
            if (liveHit && !periodic && source.Identity.UsesRage && ability)
            {
                if (weaponSkill.HasValue && ability.IsAutoAttack && !ability.IsWandShot)
                {
                    var weapon = MMOCombatResolver.GetWeaponSnapshot(source.Identity);
                    source.Identity.Rage.Gain(MMOWarriorRage.SwingGain(weapon.SpeedSeconds,
                        Inventory.MMOItemDefinition.IsTwoHandedWeaponType(weapon.WeaponType), isCritical));
                }
                else if (ability.RageOnImpact > 0) source.Identity.Rage.Gain(ability.RageOnImpact);
            }

            int mitigatedAmount = applyArmor
                ? CalculatePhysicalMitigation(amount * multiplier, source != null ? source.Identity.Level : identity.Level)
                : Mathf.RoundToInt(amount * multiplier);
            if (weaponSkill.HasValue)
            {
                int blocked = MMOCombatResolver.TryApplyBlock(identity, weaponSkill.Value, ref mitigatedAmount);
                if (blocked > 0) NotifyBlock(source, ability, blocked, publishToCombatEventStream);
                mitigatedAmount += Mathf.RoundToInt(elementalBonus * multiplier);
                // Full blocks still count as contact for incoming Rage.
            }

            MMOCharacterBuffController buffController = GetComponent<MMOCharacterBuffController>();
            bool resolveBuffs = publishToCombatEventStream && MMOGameplaySessionService.IsHostAuthority && buffController;
            int shieldAbsorbed = ResolveBarrier(liveHit, applyArmor ? amount * multiplier : 0,
                (applyArmor ? elementalBonus : amount + elementalBonus) * multiplier, mitigatedAmount,
                resolveBuffs ? buffController : null);
            if (weaponSkill.HasValue && mitigatedAmount == 0) return 0;
            bool melee = weaponSkill.HasValue || (applyArmor && ability && !ability.HasArea && !ability.IsWandShot &&
                source && ability.Range > 0 && ability.Range <= source.Identity.Stats.MeleeRange);
            bool retaliate = resolveBuffs && melee && source && source != this && mitigatedAmount > 0;
            int retaliation = retaliate ? buffController.MeleeRetaliationDamage : 0;
            var molten = retaliate && buffController.FindBuff(MMOAbilityDefinition.MoltenArmorId) is { IsExpired: false } ward
                ? ward.Ability : null;
            int fireDamage = molten ? molten.Effects[0].CalculateAmount(identity) : 0;
            mitigatedAmount -= shieldAbsorbed;
            int absorbedAmount = buffController != null ? buffController.AbsorbDamageAsMana(mitigatedAmount) : 0;
            int appliedAmount = Mathf.Max(0, mitigatedAmount - absorbedAmount);
            if (MMOPlayerInteractionAuthority.TryResolveDuelDamage(source, this, appliedAmount, out int duelAmount))
            {
                appliedAmount = duelAmount;
            }
            if (appliedAmount > 0 && MMOGameplaySessionService.IsHostAuthority && IsPetrified)
                GetComponent<MMOCharacterBuffController>().RemoveBuff(MMOCharacterBuffController.PetrifyId);
            identity.Health.SetCurrent(identity.Health.CurrentValue - appliedAmount);
            source?.RegisterCombatActivity(this);
            RegisterCombatActivity(source);
            if (!periodic && appliedAmount > 0) DirectHit?.Invoke(source, this, ability, appliedAmount);
            Damaged?.Invoke(source, this, ability, appliedAmount);
            if (appliedAmount > 0)
            {
                source?.DamageDealt?.Invoke(source, this, ability, appliedAmount);
            }

            if (isCritical && appliedAmount > 0)
            {
                CriticallyDamaged?.Invoke(source, this, ability, appliedAmount);
                source?.CriticalDamageDealt?.Invoke(source, this, ability, appliedAmount);
            }

            if (publishToCombatEventStream)
            {
                PublishDamageEvent(source, ability, appliedAmount, absorbedAmount, isCritical, identity.Health.CurrentValue <= 0, shieldAbsorbed);
            }

            MMOPlayerInteractionAuthority.CompleteDuelAfterDamage(source, this);

            if (identity.Health.CurrentValue <= 0)
            {
                identity.Rage.Reset();
                ForceLeaveCombat();
                Died?.Invoke(this);
                if (publishToCombatEventStream)
                {
                    PublishDeathEvent(source, ability);
                }
            }
            else if (retaliate && source && source.IsAlive)
            {
                // Elemental hits generate ordinary damage and threat without triggering another melee response.
                if (fireDamage > 0)
                    source.ApplyDamage(this, molten, fireDamage, damageSchool: MMODamageSchool.Fire);
                if (retaliation > 0 && source && source.IsAlive)
                    source.ApplyDamage(this, null, retaliation, damageSchool: MMODamageSchool.Nature);
            }
            return appliedAmount;
        }

        // Resolve resource credit and the heal-triggered barrier separately. Even a
        // complete absorb only changes the damage budget passed on to health.
        private int ResolveBarrier(bool liveHit, float physical, float unarmored, int mitigated,
            MMOCharacterBuffController activeBuffs)
        {
            if (liveHit && Identity.UsesRage)
                identity.Rage.Gain(MMOWarriorRage.IncomingGain(identity.Level, physical, unarmored));
            return activeBuffs ? activeBuffs.AbsorbGuardianDamage(mitigated) : 0;
        }

        public void ApplyResolvedDamage(MMOCombatant source, MMOAbilityDefinition ability, int appliedAmount, bool isCritical = false, bool publishToCombatEventStream = true)
        {
            // This method replays a result already validated by the host. Local faction
            // state must not discard an in-flight authoritative event.
            if (!IsAlive || appliedAmount < 0 || !CanReceiveHostileActions())
            {
                return;
            }

            if (MMOPlayerInteractionAuthority.TryResolveDuelDamage(source, this, appliedAmount, out int duelAmount))
            {
                appliedAmount = duelAmount;
            }

            if (appliedAmount > 0 && MMOGameplaySessionService.IsHostAuthority && IsPetrified)
                GetComponent<MMOCharacterBuffController>().RemoveBuff(MMOCharacterBuffController.PetrifyId);
            identity.Health.SetCurrent(identity.Health.CurrentValue - appliedAmount);
            // Replicated results remain authoritative even when their local playback is
            // delayed, but a queued hit must not recreate combat after a duel has ended.
            bool shouldRegisterCombat = source == null || MMOFactionRules.CanDamage(source.Identity, Identity);
            if (shouldRegisterCombat)
            {
                source?.RegisterCombatActivity(this);
                RegisterCombatActivity(source);
            }
            Damaged?.Invoke(source, this, ability, appliedAmount);
            if (appliedAmount > 0)
            {
                source?.DamageDealt?.Invoke(source, this, ability, appliedAmount);
            }

            if (isCritical && appliedAmount > 0)
            {
                CriticallyDamaged?.Invoke(source, this, ability, appliedAmount);
                source?.CriticalDamageDealt?.Invoke(source, this, ability, appliedAmount);
            }

            if (publishToCombatEventStream)
            {
                PublishDamageEvent(source, ability, appliedAmount, 0, isCritical, identity.Health.CurrentValue <= 0);
            }

            MMOPlayerInteractionAuthority.CompleteDuelAfterDamage(source, this);

            if (identity.Health.CurrentValue <= 0)
            {
                ForceLeaveCombat();
                Died?.Invoke(this);
                if (publishToCombatEventStream)
                {
                    PublishDeathEvent(source, ability);
                }
            }
        }

        public void NotifyMiss(MMOCombatant source, MMOAbilityDefinition ability, bool publishToCombatEventStream = true)
        {
            if (!CanReceiveHostileActions())
            {
                return;
            }

            source?.RegisterCombatActivity(this);
            RegisterCombatActivity(source);
            Missed?.Invoke(source, this, ability);
            if (publishToCombatEventStream)
            {
                CombatEventRecord record = CreateCombatEvent(CombatEventType.Missed, source, ability);
                MMOCombatEventStream.PublishCombatEvent(record, source, this, ability);
            }
        }

        public void NotifyBlock(MMOCombatant source, MMOAbilityDefinition ability, int blockedAmount, bool publishToCombatEventStream = true)
        {
            if (blockedAmount <= 0 || !CanReceiveHostileActions())
            {
                return;
            }

            source?.RegisterCombatActivity(this);
            RegisterCombatActivity(source);
            if (publishToCombatEventStream && MMOGameplaySessionService.IsHostAuthority &&
                TryGetComponent(out MMOCharacterBuffController guard)) guard.RecordBlock();
            Blocked?.Invoke(source, this, ability, blockedAmount);
            if (publishToCombatEventStream)
            {
                CombatEventRecord record = CreateCombatEvent(CombatEventType.Blocked, source, ability);
                record.blockedAmount = blockedAmount;
                MMOCombatEventStream.PublishCombatEvent(record, source, this, ability);
            }
        }

        public void ApplyHeal(MMOCombatant source, MMOAbilityDefinition ability, int amount, bool publishToCombatEventStream = true, bool periodic = false)
        {
            if (RPGClone.Multiplayer.MMONetcodeSessionService.IsClientOnly && publishToCombatEventStream) return;
            if (!IsAlive || amount <= 0)
            {
                return;
            }

            // A direct heal can shield even a full-health ally. Clients only replay the result.
            if (!periodic && publishToCombatEventStream && MMOGameplaySessionService.IsHostAuthority && source && ability &&
                source.TryGetComponent(out MMOCharacterBuffController healer) &&
                TryGetComponent(out MMOCharacterBuffController recipient))
                recipient.ApplyGuardianShieldFrom(healer, ability);

            int missingHealth = identity.Health.MaxValue - identity.Health.CurrentValue;
            int appliedAmount = Mathf.Min(missingHealth, amount);
            if (appliedAmount > 0)
            {
                identity.Health.SetCurrent(identity.Health.CurrentValue + appliedAmount);
                Healed?.Invoke(source, this, ability, appliedAmount);
                if (publishToCombatEventStream)
                    MMOCombatEventStream.PublishHealResolved(source, this, ability, appliedAmount);
            }
            // A fully overhealed rain tick still has a visual, without combat text or procs.
            bool rain = periodic && ability && ability.AbilityId == MMOAbilityDefinition.CleansingRainId;
            if (rain) Vfx.CleansingRainVfx.Play(transform);
            if (publishToCombatEventStream && (appliedAmount > 0 || rain))
            {
                CombatEventRecord record = CreateCombatEvent(CombatEventType.HealResolved, source, ability);
                record.healAmount = appliedAmount;
                MMOCombatEventStream.PublishCombatEvent(record, source, this, ability);
            }
        }

        public void RegisterCombatActivity(MMOCombatant opponent = null)
        {
            if (Multiplayer.MMONetcodeSessionService.IsClientOnly && Identity.Faction == MMOEntityFaction.Player)
                return;
            lastCombatActivityTime = Time.time;
            AddCombatOpponent(opponent);
            SetInCombat(true);
            CombatActivity?.Invoke(this);
        }

        public void EngageCombatWith(MMOCombatant opponent)
        {
            if (opponent == null || opponent == this)
            {
                RegisterCombatActivity();
                return;
            }

            RegisterCombatActivity(opponent);
            opponent.RegisterCombatActivity(this);
        }

        public void DisengageCombatWith(MMOCombatant opponent)
        {
            if (opponent == null)
            {
                return;
            }

            combatOpponents.Remove(opponent);
            opponent.combatOpponents.Remove(this);
            lastCombatActivityTime = Time.time;
            opponent.lastCombatActivityTime = Time.time;
            if (combatOpponents.Count == 0)
            {
                SetInCombat(false);
            }

            if (opponent.combatOpponents.Count == 0)
            {
                opponent.SetInCombat(false);
            }
        }

        public void DisengageFromAllCombat()
        {
            ForceLeaveCombat();
        }

        private void AddCombatOpponent(MMOCombatant opponent)
        {
            if (opponent == null || opponent == this || !opponent.IsAlive)
            {
                return;
            }

            combatOpponents.Add(opponent);
        }

        private void PruneCombatOpponents()
        {
            combatOpponents.RemoveWhere(ExpiredOpponent);
        }

        private bool ExpiredOpponent(MMOCombatant opponent)
        {
            if (!opponent || !opponent.isActiveAndEnabled || !opponent.IsAlive) return true;
            if (Time.time - lastCombatActivityTime < combatDropDelaySeconds) return false;
            if ((PetrifiedTarget && PetrifiedTarget.HeldBy(this, opponent)) ||
                (opponent.PetrifiedTarget && opponent.PetrifiedTarget.HeldBy(opponent, this))) return false;
            // An interrupted charge or blocked opener can leave a live opponent
            // without any aggro. Keep each actual threat link until the AI resets.
            if (identity.Faction == MMOEntityFaction.Player)
                return !opponent.TryGetComponent(out MMOEnemyController enemy) || !enemy.HoldsThreat(identity);
            if (opponent.Identity.Faction == MMOEntityFaction.Player)
                return !TryGetComponent(out MMOEnemyController self) || !self.HoldsThreat(opponent.Identity);
            return false;
        }

        private void ForceLeaveCombat()
        {
            if (PetrifiedTarget && PetrifiedTarget.HeldBy(this)) PetrifiedTarget.RemoveBuff(MMOCharacterBuffController.PetrifyId);
            PetrifiedTarget = null;
            if (combatOpponents.Count > 0)
            {
                foreach (MMOCombatant opponent in combatOpponents)
                {
                    if (opponent != null)
                    {
                        opponent.combatOpponents.Remove(this);
                        if (opponent.combatOpponents.Count == 0)
                        {
                            opponent.SetInCombat(false);
                        }
                    }
                }

                combatOpponents.Clear();
            }

            SetInCombat(false);
        }

        internal void ProjectPlayerCombat(bool engaged)
        {
            if (!Multiplayer.MMONetcodeSessionService.IsClientOnly) return;
            SetInCombat(engaged && IsAlive);
        }

        internal void ApplyEnemyPresentationState(bool engaged)
        {
            if (MMOGameplaySessionService.IsHostAuthority) return;
            lastCombatActivityTime = Time.time;
            SetInCombat(engaged);
        }

        private void SetInCombat(bool value)
        {
            if (inCombat == value)
            {
                return;
            }

            inCombat = value;
            if (!value) physicalRoundingRemainder = 0f;
            CombatStateChanged?.Invoke(this, inCombat);
        }

        private int CalculatePhysicalMitigation(float amount, int attackerLevel)
        {
            float reduction = MMOCombatResolver.ArmorReduction(identity.Stats?.Armor ?? 0, attackerLevel);
            // Carry fractions across swings so small upgrades still matter on 5-10 damage hits.
            float exact = Mathf.Max(1f, amount * (1f - reduction)) + physicalRoundingRemainder;
            int damage = Mathf.Max(1, Mathf.RoundToInt(exact));
            physicalRoundingRemainder = exact - damage;
            return damage;
        }

        private void PublishDamageEvent(
            MMOCombatant source,
            MMOAbilityDefinition ability,
            int appliedAmount,
            int absorbedAsManaAmount,
            bool isCritical,
            bool killedTarget,
            int shieldAbsorbed = 0)
        {
            if (appliedAmount <= 0 && absorbedAsManaAmount <= 0 && shieldAbsorbed <= 0)
            {
                return;
            }

            CombatEventRecord record = CreateCombatEvent(CombatEventType.DamageResolved, source, ability);
            record.damageAmount = appliedAmount;
            record.absorbedAsManaAmount = absorbedAsManaAmount;
            record.shieldAbsorbed = shieldAbsorbed;
            record.isCritical = isCritical;
            record.killedTarget = killedTarget;
            MMOCombatEventStream.PublishCombatEvent(record, source, this, ability);
        }

        private void PublishDeathEvent(MMOCombatant source, MMOAbilityDefinition ability)
        {
            CombatEventRecord record = CreateCombatEvent(CombatEventType.Death, source, ability);
            record.killedTarget = true;
            MMOCombatEventStream.PublishCombatEvent(record, source, this, ability);
        }

        private CombatEventRecord CreateCombatEvent(CombatEventType eventType, MMOCombatant source, MMOAbilityDefinition ability)
        {
            CombatEventRecord record = CombatEventRecord.Create(eventType);
            record.sessionId = MMOGameplaySessionService.SessionId ?? string.Empty;
            record.abilityId = ability != null ? ability.AbilityId : string.Empty;
            record.targetPosition = new Vector3SaveData(transform.position);
            PopulateTargetResourceSnapshot(record, this);
            PopulateParticipantIds(record, source, this);
            return record;
        }

        private static void PopulateTargetResourceSnapshot(CombatEventRecord record, MMOCombatant target)
        {
            if (record == null || target == null || target.Identity == null)
            {
                return;
            }

            record.hasTargetResourceSnapshot = true;
            record.targetCurrentHealth = target.Identity.Health.CurrentValue;
            record.targetMaxHealth = target.Identity.Health.MaxValue;
            record.targetCurrentMana = target.Identity.Mana.CurrentValue;
            record.targetMaxMana = target.Identity.Mana.MaxValue;
        }

        private static void PopulateParticipantIds(CombatEventRecord record, MMOCombatant source, MMOCombatant target)
        {
            if (record == null)
            {
                return;
            }

            PopulateEndpoint(source, true, record);
            PopulateEndpoint(target, false, record);
        }

        private static void PopulateEndpoint(MMOCombatant combatant, bool sourceEndpoint, CombatEventRecord record)
        {
            if (combatant == null || combatant.Identity == null)
            {
                return;
            }

            if (MMOGameplaySessionService.Players.TryGetParticipant(combatant.Identity, out MMOPlayerParticipant participant))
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

            MMOEnemyController enemy = combatant.GetComponent<MMOEnemyController>();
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

        private void EnsureInitialized()
        {
            if (identity == null)
            {
                identity = GetComponent<MMOCharacterIdentity>();
            }
        }

        private bool CanReceiveHostileActions()
        {
            IMMOHostileActionReceiver receiver = GetComponent<IMMOHostileActionReceiver>();
            return receiver == null || receiver.CanReceiveHostileActions;
        }
    }
}
