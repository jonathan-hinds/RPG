using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Enemies;
using RPGClone.Loot;
using RPGClone.Quests;
using RPGClone.Services;
using RPGClone.Social;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.Multiplayer
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MMOCharacterIdentity))]
    [RequireComponent(typeof(MMOCharacterPersistenceAgent))]
    public sealed class MMOSharedSessionReplicator : MonoBehaviour
    {
        [SerializeField, Min(0.25f)] private float publishSeconds = 1f;
        [SerializeField, Min(0.05f)] private float runtimePublishSeconds = 0.05f;
        [SerializeField, Min(0.05f)] private float pollSeconds = 0.05f;
        [SerializeField, Min(0.1f)] private float idlePollSeconds = 0.25f;
        [SerializeField, Min(0.25f)] private float participantRosterPollSeconds = 1f;
        [SerializeField, Min(0.05f)] private float enemySnapshotPublishSeconds = 0.1f;
        [SerializeField, Min(0.05f)] private float enemySnapshotPollSeconds = 0.1f;
        [SerializeField, Min(0.1f)] private float worldObjectSnapshotPublishSeconds = 0.25f;

        private readonly Dictionary<string, MMORemotePlayerAvatar> remoteAvatarsByCharacterId = new();
        private readonly HashSet<string> appliedEventIds = new();
        private readonly HashSet<string> seenRemoteCharacters = new();
        private readonly Dictionary<string, long> appliedEnemySnapshotTicks = new();
        private readonly Dictionary<string, long> appliedCorpseRevisions = new();
        private readonly List<MMOSharedWorldObjectSnapshot> worldObjectSnapshotBuffer = new();
        private readonly List<string> missingRemoteCharacters = new();
        private MMOCharacterIdentity identity;
        private MMOCharacterPersistenceAgent persistenceAgent;
        private MMOAbilitySystem abilitySystem;
        private MMOAutoAttackController autoAttackController;
        private string participantId;
        private float nextPublishTime;
        private float nextRuntimePublishTime;
        private float nextPollTime;
        private float nextParticipantRosterPollTime;
        private int lifeChanges;
        private float nextEnemySnapshotPublishTime;
        private float nextEnemySnapshotPollTime;
        private float nextWorldObjectSnapshotPublishTime;
        private string localCharacterId;
        private string observedSessionId;
        private bool suppressParticipantRemoval;
        private bool hasSessionPeers;
        private string ownerStateSignature;

        public void SuppressParticipantRemoval()
        {
            suppressParticipantRemoval = true;
        }

        private void Awake()
        {
            Application.runInBackground = true;
            identity = GetComponent<MMOCharacterIdentity>();
            persistenceAgent = GetComponent<MMOCharacterPersistenceAgent>();
            abilitySystem = GetComponent<MMOAbilitySystem>();
            autoAttackController = GetComponent<MMOAutoAttackController>();
        }

        private void OnEnable()
        {
            SubscribeAbilitySystem();
            SubscribeAutoAttackController();
            MMOCombatEventStream.CombatEventResolved -= OnCombatEventResolved;
            MMOCombatEventStream.CombatEventResolved += OnCombatEventResolved;
            MMOGameplaySessionService.SessionChanged -= OnSessionChanged;
            MMOGameplaySessionService.SessionChanged += OnSessionChanged;
        }

        private void OnDisable()
        {
            UnsubscribeAbilitySystem();
            UnsubscribeAutoAttackController();
            MMOCombatEventStream.CombatEventResolved -= OnCombatEventResolved;
            MMOGameplaySessionService.SessionChanged -= OnSessionChanged;
            if (!suppressParticipantRemoval && !string.IsNullOrWhiteSpace(localCharacterId))
            {
                MMOSharedSessionState.RemoveParticipant(MMOGameplaySessionService.SessionId, localCharacterId);
            }

            ClearRemoteAvatars();
        }

        private void Update()
        {
            if (MMORealmConfiguration.IsServerProcess)
            {
                MMORealmActor actor = GetComponent<MMORealmActor>();
                if (actor != null)
                {
                    localCharacterId = actor.CharacterId;
                    ApplyPendingRewardEvents();
                    return;
                }
                if (!MMOGameplaySessionService.IsHostAuthority) return;
                if (Time.unscaledTime >= nextEnemySnapshotPublishTime)
                {
                    nextEnemySnapshotPublishTime = Time.unscaledTime + enemySnapshotPublishSeconds;
                    PublishEnemySnapshots();
                }
                if (Time.unscaledTime >= nextWorldObjectSnapshotPublishTime)
                {
                    nextWorldObjectSnapshotPublishTime = Time.unscaledTime + worldObjectSnapshotPublishSeconds;
                    PublishWorldObjectSnapshots();
                }
                return;
            }
            if (!MMOCharacterSession.HasSelectedCharacter || string.IsNullOrWhiteSpace(MMOGameplaySessionService.SessionId))
            {
                return;
            }

            if (observedSessionId != MMOGameplaySessionService.SessionId)
            {
                observedSessionId = MMOGameplaySessionService.SessionId;
                ClearRemoteAvatars();
                appliedEnemySnapshotTicks.Clear();
                appliedCorpseRevisions.Clear();
                hasSessionPeers = false;
            }

            localCharacterId = MMOCharacterSession.SelectedCharacter.characterId;
            if (Time.unscaledTime >= nextPublishTime)
            {
                nextPublishTime = Time.unscaledTime + publishSeconds;
                PublishLocalCharacterSnapshot();
            }

            if (HasKnownSessionPeers() && Time.unscaledTime >= nextRuntimePublishTime)
            {
                nextRuntimePublishTime = Time.unscaledTime + runtimePublishSeconds;
                PublishLocalRuntimeSnapshot();
            }

            if (MMOGameplaySessionService.IsHostAuthority
                && MMONetcodeSharedSessionTransport.HasRemoteClients
                && Time.unscaledTime >= nextEnemySnapshotPublishTime)
            {
                nextEnemySnapshotPublishTime = Time.unscaledTime + enemySnapshotPublishSeconds;
                PublishEnemySnapshots();
            }

            if (MMOGameplaySessionService.IsHostAuthority
                && MMONetcodeSharedSessionTransport.HasRemoteClients
                && Time.unscaledTime >= nextWorldObjectSnapshotPublishTime)
            {
                nextWorldObjectSnapshotPublishTime = Time.unscaledTime + worldObjectSnapshotPublishSeconds;
                PublishWorldObjectSnapshots();
            }

            if (Time.unscaledTime >= nextPollTime)
            {
                nextPollTime = Time.unscaledTime + (HasKnownSessionPeers() ? pollSeconds : idlePollSeconds);
                PollSession();
            }
        }

        private void PublishLocalCharacterSnapshot()
        {
            if (MMONetcodeSessionService.IsClientOnly) return;
            MMOCharacterSaveData saveData = persistenceAgent.CaptureCurrentCharacterData();
            saveData.sceneName = SceneManager.GetActiveScene().name;
            saveData.position = new Vector3SaveData(transform.position);
            saveData.rotationEuler = new Vector3SaveData(transform.eulerAngles);
            participantId = ResolveParticipantId();
            MMOGameplaySessionService.RegisterLocalPlayer(gameObject, saveData.characterId, participantId);

            MMOSharedSessionState.UpsertParticipant(new MMOSessionParticipantSnapshot
            {
                participantId = participantId,
                characterId = saveData.characterId,
                accountId = saveData.accountId,
                sessionId = MMOGameplaySessionService.SessionId,
                sceneName = saveData.sceneName,
                isHost = MMOGameplaySessionService.IsHostAuthority,
                characterData = saveData
            });
        }

        private void PublishLocalRuntimeSnapshot()
        {
            if (MMONetcodeSessionService.IsClientOnly) return;
            if (string.IsNullOrWhiteSpace(localCharacterId))
            {
                return;
            }

            participantId = ResolveParticipantId();
            MMOGameplaySessionService.RegisterLocalPlayer(gameObject, localCharacterId, participantId);
            MMOSharedSessionState.UpsertParticipantRuntime(
                MMOGameplaySessionService.SessionId,
                localCharacterId,
                transform.position,
                transform.eulerAngles,
                identity.Health.CurrentValue,
                identity.Mana.CurrentValue, currentRage: (byte)identity.Rage.Meter.CurrentValue);
        }

        private static string ResolveParticipantId()
        {
            return !string.IsNullOrWhiteSpace(MMOSocialIdentityService.SessionId)
                ? MMOSocialIdentityService.SessionId
                : MMOSocialIdentityService.AccountId;
        }

        private void PollSession()
        {
            ApplyParticipantRuntimeSnapshots();
            if (lifeChanges != MMOSharedSessionState.LifeChanges || Time.unscaledTime >= nextParticipantRosterPollTime ||
                !hasSessionPeers || remoteAvatarsByCharacterId.Count == 0)
            {
                lifeChanges = MMOSharedSessionState.LifeChanges;
                nextParticipantRosterPollTime = Time.unscaledTime + participantRosterPollSeconds;
                PollParticipantRoster();
            }

            if (MMOGameplaySessionService.IsHostAuthority)
            {
                ProcessPendingCombatRequests();
                ProcessPendingWorldObjectRequests();
            }

            if (!MMOGameplaySessionService.IsHostAuthority
                && Time.unscaledTime >= nextEnemySnapshotPollTime)
            {
                nextEnemySnapshotPollTime = Time.unscaledTime + enemySnapshotPollSeconds;
                ApplyEnemySnapshots();
            }

            ApplyPendingAbilityEvents();
            ApplyPendingCombatEvents();
            ApplyPendingRewardEvents();
            ApplyCorpseLootSnapshots();
            ApplyWorldObjectSnapshots();
            ApplyNpcFacingSnapshots();
        }

        private void PollParticipantRoster()
        {
            IReadOnlyList<MMOSessionParticipantSnapshot> participants = MMOSharedSessionState.GetParticipants(MMOGameplaySessionService.SessionId);
            seenRemoteCharacters.Clear();
            foreach (MMOSessionParticipantSnapshot participant in participants)
            {
                if (participant != null && participant.characterData != null && participant.characterId == localCharacterId)
                {
                    MMOCharacterSaveData projected = JsonUtility.FromJson<MMOCharacterSaveData>(JsonUtility.ToJson(participant.characterData));
                    projected.position = default;
                    projected.rotationEuler = default;
                    projected.currentHealth = 0;
                    projected.currentMana = 0;
                    string signature = JsonUtility.ToJson(projected);
                    if (signature != ownerStateSignature)
                    {
                        using (MMORealmCommands.Projection()) persistenceAgent.ApplyRealmState(participant.characterData, false);
                        ownerStateSignature = signature;
                    }
                    if (identity.TryGetComponent(out Crafting.MMOCrafting crafting)) crafting.Project(participant.activity);
                    MMODeathPresentation.Project(gameObject, participant, true);
                    if (MMONetcodeSessionService.IsClientOnly && autoAttackController)
                        autoAttackController.ProjectWand(participant.shootingWand, participant.activity?.sequence ?? 0, participant.attacking);
                    identity.Health.SetCurrent(participant.characterData.currentHealth);
                    identity.Mana.SetCurrent(participant.characterData.currentMana);
                    if (identity.TryGetComponent(out MMOCombatant ownerCombat))
                        ownerCombat.ProjectPlayerCombat(participant.inCombat);
                }
                if (participant == null || participant.characterData == null || participant.characterId == localCharacterId)
                {
                    continue;
                }

                seenRemoteCharacters.Add(participant.characterId);
                if (!remoteAvatarsByCharacterId.TryGetValue(participant.characterId, out MMORemotePlayerAvatar avatar) || avatar == null)
                {
                    avatar = SpawnRemoteAvatar(participant);
                    remoteAvatarsByCharacterId[participant.characterId] = avatar;
                }
                else
                {
                    avatar.ApplySnapshot(participant);
                }
            }

            RemoveMissingRemoteAvatars(seenRemoteCharacters);
            hasSessionPeers = participants.Count > 1 || HasRemoteParticipants();
        }

        private void ApplyParticipantRuntimeSnapshots()
        {
            IReadOnlyList<MMOSessionParticipantRuntimeSnapshot> snapshots = MMOSharedSessionState.GetParticipantRuntimeSnapshots(MMOGameplaySessionService.SessionId);
            bool sawRemote = false;
            foreach (MMOSessionParticipantRuntimeSnapshot snapshot in snapshots)
            {
                if (snapshot != null && snapshot.characterId == localCharacterId)
                {
                    if (TryGetComponent(out Player.MMOPlayerLocomotionAnimator motion))
                        motion.SetRealmSeated(snapshot.groundPose == Player.MMOGroundPose.Seated);
                    identity.Health.SetCurrent(snapshot.currentHealth);
                    identity.Mana.SetCurrent(snapshot.currentMana);
                }
                if (snapshot == null || snapshot.characterId == localCharacterId)
                {
                    continue;
                }

                sawRemote = true;
                if (remoteAvatarsByCharacterId.TryGetValue(snapshot.characterId, out MMORemotePlayerAvatar avatar) && avatar != null)
                {
                    avatar.ApplyRuntimeSnapshot(snapshot, !MMOGameplaySessionService.IsHostAuthority);
                }
            }

            hasSessionPeers = sawRemote || HasRemoteParticipants();
        }

        private MMORemotePlayerAvatar SpawnRemoteAvatar(MMOSessionParticipantSnapshot participant)
        {
            MMORemotePlayerAvatar existingAvatar = FindExistingRemoteAvatar(participant.characterId);
            if (existingAvatar != null)
            {
                existingAvatar.Configure(participant);
                return existingAvatar;
            }

            GameObject remoteObject = Instantiate(gameObject, participant.characterData.position.ToVector3(), Quaternion.Euler(participant.characterData.rotationEuler.ToVector3()));
            if (remoteObject.TryGetComponent(out MMOCharacterPersistenceAgent remotePersistenceAgent))
            {
                remotePersistenceAgent.MarkAsRemoteSessionReplica();
            }

            if (remoteObject.TryGetComponent(out MMOSharedSessionReplicator remoteBridge))
            {
                remoteBridge.SuppressParticipantRemoval();
            }

            remoteObject.tag = "Untagged";
            remoteObject.SetActive(false);
            remoteObject.name = $"Remote Player - {participant.characterData.DisplayName}";

            MMORemotePlayerAvatar avatar = remoteObject.GetComponent<MMORemotePlayerAvatar>() ?? remoteObject.AddComponent<MMORemotePlayerAvatar>();
            avatar.Configure(participant);
            remoteObject.SetActive(true);
            return avatar;
        }

        private void ProcessPendingCombatRequests()
        {
            IReadOnlyList<CombatActionRequest> requests = MMOSharedSessionState.GetPendingCombatRequests(MMOGameplaySessionService.SessionId);
            foreach (CombatActionRequest request in requests)
            {
                if (request == null)
                {
                    continue;
                }

                TryResolveCombatRequest(request, out _);
                MMOSharedSessionState.MarkCombatRequestProcessed(request.requestId);
            }
        }

        private bool TryResolveCombatRequest(CombatActionRequest request, out string failureReason)
        {
            failureReason = string.Empty;
            if (!TryResolveParticipantByCharacterId(request.casterCharacterId, out MMOPlayerParticipant casterParticipant)
                || casterParticipant.GameObject == null)
            {
                failureReason = "Caster was not available on the host.";
                return false;
            }

            MMOAbilitySystem casterAbilitySystem = casterParticipant.GameObject.GetComponent<MMOAbilitySystem>();
            if (casterAbilitySystem == null)
            {
                failureReason = "Caster has no ability system.";
                return false;
            }

            MMOCharacterIdentity targetIdentity = ResolveCombatRequestTarget(request);
            return casterAbilitySystem.TryResolveAuthorityRequest(request, targetIdentity, out failureReason);
        }

        private void ProcessPendingWorldObjectRequests()
        {
            IReadOnlyList<MMOSharedWorldObjectInteractionRequest> requests = MMOSharedSessionState.GetPendingWorldObjectInteractionRequests(MMOGameplaySessionService.SessionId);
            foreach (MMOSharedWorldObjectInteractionRequest request in requests)
            {
                if (request == null)
                {
                    continue;
                }

                if (MMOSharedWorldObjectStateService.TryGetInteractable(request.worldObjectId, out MMOQuestWorldInteractable interactable))
                {
                    interactable.TryAuthorityConsumeFromRequest(request.actorCharacterId);
                }

                MMOSharedSessionState.MarkWorldObjectInteractionRequestProcessed(request.requestId);
            }
        }

        private MMOCharacterIdentity ResolveCombatRequestTarget(CombatActionRequest request)
        {
            if (request == null)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(request.targetEnemySpawnId)
                && MMOEnemyController.TryGetEnemy(request.targetEnemySpawnId, out MMOEnemyController enemy)
                && enemy != null)
            {
                return enemy.GetComponent<MMOCharacterIdentity>();
            }

            if (!string.IsNullOrWhiteSpace(request.targetCharacterId)
                && TryResolveParticipantByCharacterId(request.targetCharacterId, out MMOPlayerParticipant participant))
            {
                return participant.Identity;
            }

            return null;
        }

        private void PublishAuthorityAbilityRelease(CombatActionRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.abilityId))
            {
                return;
            }

            MMOCharacterIdentity targetIdentity = ResolveCombatRequestTarget(request);
            Vector3 targetPosition = request.hasGroundTarget
                ? request.requestedTargetPosition.ToVector3()
                : targetIdentity != null
                    ? targetIdentity.transform.position
                    : request.requestedTargetPosition.ToVector3();

            CombatEventRecord record = CombatEventRecord.Create(CombatEventType.AbilityReleased);
            record.sessionId = MMOGameplaySessionService.SessionId;
            record.sourceCharacterId = request.casterCharacterId;
            record.targetCharacterId = request.targetCharacterId;
            record.targetEnemySpawnId = request.targetEnemySpawnId;
            record.abilityId = request.abilityId;
            record.targetPosition = new Vector3SaveData(targetPosition);
            record.hasGroundTarget = request.hasGroundTarget;
            MMOSharedSessionState.PublishCombatEvent(record, localCharacterId);
        }

        private readonly MMOEnemyReplicationBudget enemyBudget = new();
        private readonly List<MMOEnemyController> enemyBatch = new();
        private int backgroundStart;

        private void PublishEnemySnapshots()
        {
            if (!MMONetcodeSharedSessionTransport.HasRemoteClients) return;

            // Each enemy message is self-contained. Recent state is refreshed continuously,
            // including for late joiners, without a second reliable full-world JSON stream.
            enemyBatch.Clear();
            enemyBatch.AddRange(MMOEnemyController.ActiveEnemies);
            if (enemyBatch.Count == 0) return;
            foreach (ulong clientId in Unity.Netcode.NetworkManager.Singleton.ConnectedClientsIds)
            {
                if (!MMORealmServer.TryGetActor(clientId, out MMORealmActor viewer) || viewer == null) continue;
                Vector3 origin = viewer.transform.position;
                enemyBudget.Begin();
                for (int i = 0; i < enemyBatch.Count; i++)
                {
                    MMOEnemyController enemy = enemyBatch[i];
                    if (enemy == null) continue;
                    bool attackingViewer = enemy.CurrentTarget != null && enemy.CurrentTarget.transform == viewer.transform;
                    enemyBudget.Consider(i, (enemy.transform.position - origin).sqrMagnitude, attackingViewer);
                }
                foreach (int index in enemyBudget.Select(enemyBatch.Count, backgroundStart))
                {
                    MMOEnemyController enemy = enemyBatch[index];
                    if (enemy != null)
                        MMONetcodeSharedSessionTransport.SendEnemyRuntime(clientId, enemy.CreateSnapshot());
                }
            }
            backgroundStart = (backgroundStart + MMOEnemyReplicationBudget.BackgroundCount) % enemyBatch.Count;
        }

        private void PublishWorldObjectSnapshots()
        {
            if (string.IsNullOrWhiteSpace(MMOGameplaySessionService.SessionId))
            {
                return;
            }

            worldObjectSnapshotBuffer.Clear();
            foreach (MMOQuestWorldInteractable interactable in MMOSharedWorldObjectStateService.ActiveInteractables)
            {
                if (interactable != null)
                {
                    worldObjectSnapshotBuffer.Add(interactable.CreateSharedSnapshot());
                }
            }

            if (worldObjectSnapshotBuffer.Count > 0)
            {
                MMOSharedSessionState.UpsertWorldObjectSnapshots(worldObjectSnapshotBuffer);
            }
        }

        private void ApplyEnemySnapshots()
        {
            if (MMOGameplaySessionService.IsHostAuthority)
            {
                return;
            }

            IReadOnlyList<EnemySnapshot> snapshots = MMOSharedSessionState.GetEnemySnapshots(MMOGameplaySessionService.SessionId);
            foreach (EnemySnapshot snapshot in snapshots)
            {
                if (snapshot != null
                    && MMOEnemyController.TryGetEnemy(snapshot.spawnId, out MMOEnemyController enemy)
                    && enemy != null
                    && (!appliedEnemySnapshotTicks.TryGetValue(snapshot.spawnId, out long appliedTicks)
                        || snapshot.updatedUtcTicks > appliedTicks))
                {
                    enemy.ApplySnapshot(snapshot);
                    appliedEnemySnapshotTicks[snapshot.spawnId] = snapshot.updatedUtcTicks;
                }
            }
        }

        private MMORemotePlayerAvatar FindExistingRemoteAvatar(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                return null;
            }

            MMORemotePlayerAvatar[] avatars = FindObjectsByType<MMORemotePlayerAvatar>(FindObjectsInactive.Exclude);
            foreach (MMORemotePlayerAvatar avatar in avatars)
            {
                if (avatar != null && avatar.CharacterId == characterId)
                {
                    return avatar;
                }
            }

            return null;
        }

        private void RemoveMissingRemoteAvatars(HashSet<string> seenRemoteCharacters)
        {
            missingRemoteCharacters.Clear();
            foreach (KeyValuePair<string, MMORemotePlayerAvatar> pair in remoteAvatarsByCharacterId)
            {
                if (!seenRemoteCharacters.Contains(pair.Key))
                {
                    missingRemoteCharacters.Add(pair.Key);
                }
            }

            foreach (string characterId in missingRemoteCharacters)
            {
                if (remoteAvatarsByCharacterId.TryGetValue(characterId, out MMORemotePlayerAvatar avatar) && avatar != null)
                {
                    Destroy(avatar.gameObject);
                }

                remoteAvatarsByCharacterId.Remove(characterId);
            }
        }

        private bool HasKnownSessionPeers()
        {
            return MMONetcodeSessionService.IsConnected || hasSessionPeers || remoteAvatarsByCharacterId.Count > 0;
        }

        private void ApplyPendingAbilityEvents()
        {
            IReadOnlyList<MMOSharedAbilityEvent> events = MMOSharedSessionState.GetPendingEvents(MMOGameplaySessionService.SessionId, localCharacterId);
            foreach (MMOSharedAbilityEvent sharedEvent in events)
            {
                if (sharedEvent == null || appliedEventIds.Contains(sharedEvent.eventId))
                {
                    continue;
                }

                if (ApplySharedAbilityEvent(sharedEvent))
                {
                    appliedEventIds.Add(sharedEvent.eventId);
                    MMOSharedSessionState.MarkEventApplied(sharedEvent.eventId, localCharacterId);
                }
            }
        }

        private void ApplyPendingCombatEvents()
        {
            IReadOnlyList<CombatEventRecord> events = MMOSharedSessionState.GetPendingCombatEvents(MMOGameplaySessionService.SessionId, localCharacterId);
            foreach (CombatEventRecord combatEvent in events)
            {
                if (combatEvent == null || appliedEventIds.Contains(combatEvent.eventId))
                {
                    continue;
                }

                if (ApplyCombatEvent(combatEvent))
                {
                    appliedEventIds.Add(combatEvent.eventId);
                    MMOSharedSessionState.MarkCombatEventApplied(combatEvent.eventId, localCharacterId);
                }
            }
        }

        private void ApplyPendingRewardEvents()
        {
            if (!MMORealmConfiguration.IsServerProcess) return;
            IReadOnlyList<MMOSharedRewardEvent> events = MMOSharedSessionState.GetPendingRewardEvents(MMOGameplaySessionService.SessionId, localCharacterId);
            foreach (MMOSharedRewardEvent rewardEvent in events)
            {
                if (rewardEvent == null || appliedEventIds.Contains(rewardEvent.eventId))
                {
                    continue;
                }

                if (ApplyRewardEvent(rewardEvent))
                {
                    appliedEventIds.Add(rewardEvent.eventId);
                    MMOSharedSessionState.MarkRewardEventApplied(rewardEvent.eventId, localCharacterId);
                    _ = persistenceAgent.SaveCurrentCharacterAsync();
                }
            }
        }

        private bool ApplyRewardEvent(MMOSharedRewardEvent rewardEvent)
        {
            if (rewardEvent == null || rewardEvent.targetCharacterId != localCharacterId)
            {
                return false;
            }

            switch (rewardEvent.eventType)
            {
                case MMOSharedRewardEventTypes.Experience:
                    if (rewardEvent.experienceAmount <= 0)
                    {
                        return true;
                    }

                    MMOExperienceComponent experience = GetComponent<MMOExperienceComponent>();
                    if (experience == null)
                    {
                        return false;
                    }

                    experience.AddExperience(rewardEvent.experienceAmount);
                    return true;

                case MMOSharedRewardEventTypes.QuestKillCredit:
                    MMOQuestLog questLog = GetComponent<MMOQuestLog>();
                    if (questLog == null)
                    {
                        return false;
                    }

                    MMOEnemyDefinition enemyDefinition = null;
                    if (!string.IsNullOrWhiteSpace(rewardEvent.enemySpawnId)
                        && MMOEnemyController.TryGetEnemy(rewardEvent.enemySpawnId, out MMOEnemyController enemy)
                        && enemy != null)
                    {
                        enemyDefinition = enemy.Definition;
                    }

                    questLog.RecordCreatureKilled(
                        enemyDefinition,
                        rewardEvent.creatureId,
                        rewardEvent.isPartyCredit, rewardEvent.enemySpawnId);
                    return true;

                default:
                    return true;
            }
        }

        private void ApplyCorpseLootSnapshots()
        {
            IReadOnlyList<MMOCorpseLootState> snapshots = MMOSharedSessionState.GetCorpseLootSnapshots(MMOGameplaySessionService.SessionId);
            foreach (MMOCorpseLootState snapshot in snapshots)
            {
                if (snapshot == null || string.IsNullOrWhiteSpace(snapshot.enemySpawnId)) continue;
                long revision = snapshot.revision > 0 ? snapshot.revision : snapshot.updatedUtcTicks;
                if ((appliedCorpseRevisions.TryGetValue(snapshot.enemySpawnId, out long appliedRevision)
                        && revision <= appliedRevision)
                    || !MMOEnemyController.TryGetEnemy(snapshot.enemySpawnId, out MMOEnemyController enemy)
                    || enemy == null
                    || !enemy.TryGetComponent(out MMOLootableCorpse corpse))
                {
                    continue;
                }

                corpse.ApplyPersonalLootSnapshot(snapshot);
                appliedCorpseRevisions[snapshot.enemySpawnId] = revision;
            }
        }

        private void ApplyWorldObjectSnapshots()
        {
            IReadOnlyList<MMOSharedWorldObjectSnapshot> snapshots = MMOSharedSessionState.GetWorldObjectSnapshots(MMOGameplaySessionService.SessionId);
            foreach (MMOSharedWorldObjectSnapshot snapshot in snapshots)
            {
                if (snapshot == null
                    || !MMOSharedWorldObjectStateService.TryGetInteractable(snapshot.worldObjectId, out MMOQuestWorldInteractable interactable))
                {
                    continue;
                }

                interactable.ApplySharedSnapshot(snapshot);
            }
        }

        private static void ApplyNpcFacingSnapshots()
        {
            IReadOnlyList<MMONpcFacingSnapshot> snapshots =
                MMOSharedSessionState.GetNpcFacingSnapshots(MMOGameplaySessionService.SessionId);
            foreach (MMONpcFacingSnapshot snapshot in snapshots)
            {
                MMONpcInteractionFacing.TryApplySharedSnapshot(snapshot);
            }
        }

        private bool ApplyCombatEvent(CombatEventRecord combatEvent)
        {
            MMOCombatant sourceCombatant = ResolveCombatant(combatEvent.sourceCharacterId, combatEvent.sourceEnemySpawnId);
            MMOCombatant targetCombatant = ResolveCombatant(combatEvent.targetCharacterId, combatEvent.targetEnemySpawnId);
            MMOAbilityDefinition ability = ResolveAbility(
                combatEvent.abilityId,
                sourceCombatant != null ? sourceCombatant.GetComponent<MMOAbilitySystem>() : null,
                targetCombatant != null ? targetCombatant.GetComponent<MMOAbilitySystem>() : null);

            switch (combatEvent.eventType)
            {
                case CombatEventType.CastStarted:
                    if (sourceCombatant == null)
                    {
                        return false;
                    }

                    MMOAbilitySystem castingAbilitySystem = sourceCombatant.GetComponent<MMOAbilitySystem>();
                    if (castingAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    castingAbilitySystem.PlayReplicatedCastStarted(
                        ability,
                        targetCombatant != null ? targetCombatant.Identity : null,
                        combatEvent.castDurationSeconds,
                        combatEvent.targetPosition.ToVector3(),
                        combatEvent.hasGroundTarget);
                    return true;

                case CombatEventType.CastInterrupted:
                    if (sourceCombatant == null)
                    {
                        return false;
                    }

                    MMOAbilitySystem interruptedAbilitySystem = sourceCombatant.GetComponent<MMOAbilitySystem>();
                    if (interruptedAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    interruptedAbilitySystem.PlayReplicatedCastInterrupted(
                        ability,
                        targetCombatant != null ? targetCombatant.Identity : null,
                        "Casting interrupted.");
                    return true;

                case CombatEventType.CastCompleted:
                    if (sourceCombatant == null)
                    {
                        return false;
                    }

                    MMOAbilitySystem completedAbilitySystem = sourceCombatant.GetComponent<MMOAbilitySystem>();
                    if (completedAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    completedAbilitySystem.PlayReplicatedCastCompleted(
                        ability,
                        targetCombatant != null ? targetCombatant.Identity : null);
                    return true;

                case CombatEventType.AbilityReleased:
                    if (sourceCombatant == null)
                    {
                        return false;
                    }

                    MMOAbilitySystem sourceAbilitySystem = sourceCombatant.GetComponent<MMOAbilitySystem>();
                    if (sourceAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    sourceAbilitySystem.PlayReplicatedAbilityReleased(
                        ability,
                        targetCombatant != null ? targetCombatant.Identity : null,
                        combatEvent.targetPosition.ToVector3(),
                        combatEvent.hasGroundTarget);
                    return true;

                case CombatEventType.DamageResolved:
                    if (targetCombatant == null
                        || (combatEvent.damageAmount <= 0 && combatEvent.absorbedAsManaAmount <= 0 && combatEvent.shieldAbsorbed <= 0))
                    {
                        return false;
                    }

                    PrimeTargetHealthForDamageEvent(targetCombatant, combatEvent);
                    MMOCharacterBuffController targetBuffController = targetCombatant.GetComponent<MMOCharacterBuffController>();
                    targetBuffController?.NotifyReplicatedDamageAbsorbedAsMana(combatEvent.absorbedAsManaAmount);
                    targetCombatant.ApplyResolvedDamage(sourceCombatant, ability, combatEvent.damageAmount, combatEvent.isCritical, false);
                    ApplyTargetResourceSnapshot(targetCombatant, combatEvent);
                    MMOCombatEventStream.PublishCombatEvent(combatEvent, sourceCombatant, targetCombatant, ability);
                    return true;

                case CombatEventType.BuffApplied:
                    // An observer may not know the caster's spell or have its avatar yet.
                    if (!ability && MMORealmContent.Current)
                    {
                        ability = MMORealmContent.Current.FindAbility(combatEvent.abilityId);
                    }
                    if (targetCombatant == null || ability == null)
                    {
                        return false;
                    }

                    MMOCharacterBuffController replicatedBuffController = targetCombatant.GetComponent<MMOCharacterBuffController>();
                    if (replicatedBuffController == null)
                    {
                        replicatedBuffController = targetCombatant.gameObject.AddComponent<MMOCharacterBuffController>();
                    }

                    return replicatedBuffController.ApplyReplicatedBuffs(ability, sourceCombatant);

                case CombatEventType.HealResolved:
                    if (!targetCombatant) return false;
                    if (!ability && MMORealmContent.Current)
                        ability = MMORealmContent.Current.FindAbility(combatEvent.abilityId);
                    bool rain = combatEvent.abilityId == MMOAbilityDefinition.CleansingRainId;
                    if (combatEvent.healAmount <= 0)
                    {
                        if (rain) Vfx.CleansingRainVfx.Play(targetCombatant.transform);
                        return rain;
                    }

                    PrimeTargetHealthForHealEvent(targetCombatant, combatEvent);
                    targetCombatant.ApplyHeal(sourceCombatant, ability, combatEvent.healAmount, false, periodic: rain);
                    ApplyTargetResourceSnapshot(targetCombatant, combatEvent);
                    return true;

                case CombatEventType.Missed:
                    if (targetCombatant == null)
                    {
                        return false;
                    }

                    targetCombatant.NotifyMiss(sourceCombatant, ability, false);
                    return true;

                case CombatEventType.Blocked:
                    if (targetCombatant == null || combatEvent.blockedAmount <= 0)
                    {
                        return false;
                    }

                    targetCombatant.NotifyBlock(sourceCombatant, ability, combatEvent.blockedAmount, false);
                    return true;

                case CombatEventType.Death:
                    return targetCombatant != null;

                default:
                    return true;
            }
        }

        private MMOCombatant ResolveCombatant(string characterId, string enemySpawnId)
        {
            if (!string.IsNullOrWhiteSpace(enemySpawnId)
                && MMOEnemyController.TryGetEnemy(enemySpawnId, out MMOEnemyController enemy)
                && enemy != null)
            {
                return enemy.GetComponent<MMOCombatant>();
            }

            if (!string.IsNullOrWhiteSpace(characterId)
                && TryResolveParticipantByCharacterId(characterId, out MMOPlayerParticipant participant)
                && participant.GameObject != null)
            {
                return participant.GameObject.GetComponent<MMOCombatant>();
            }

            return null;
        }

        private static void PrimeTargetHealthForDamageEvent(MMOCombatant targetCombatant, CombatEventRecord combatEvent)
        {
            if (!HasUsableTargetResourceSnapshot(targetCombatant, combatEvent))
            {
                return;
            }

            int preEventHealth = Mathf.Clamp(
                combatEvent.targetCurrentHealth + combatEvent.damageAmount,
                0,
                targetCombatant.Identity.Health.MaxValue);
            targetCombatant.Identity.Health.SetCurrent(preEventHealth);
        }

        private static void PrimeTargetHealthForHealEvent(MMOCombatant targetCombatant, CombatEventRecord combatEvent)
        {
            if (!HasUsableTargetResourceSnapshot(targetCombatant, combatEvent))
            {
                return;
            }

            int preEventHealth = Mathf.Clamp(
                combatEvent.targetCurrentHealth - combatEvent.healAmount,
                0,
                targetCombatant.Identity.Health.MaxValue);
            targetCombatant.Identity.Health.SetCurrent(preEventHealth);
        }

        private static void ApplyTargetResourceSnapshot(MMOCombatant targetCombatant, CombatEventRecord combatEvent)
        {
            if (!HasUsableTargetResourceSnapshot(targetCombatant, combatEvent))
            {
                return;
            }

            int maxHealth = Mathf.Max(1, combatEvent.targetMaxHealth);
            int maxMana = Mathf.Max(0, combatEvent.targetMaxMana);
            targetCombatant.Identity.Health.Configure(maxHealth, combatEvent.targetCurrentHealth);
            targetCombatant.Identity.Mana.Configure(maxMana, combatEvent.targetCurrentMana);
        }

        private static bool HasUsableTargetResourceSnapshot(MMOCombatant targetCombatant, CombatEventRecord combatEvent)
        {
            return targetCombatant != null
                && targetCombatant.Identity != null
                && combatEvent != null
                && combatEvent.hasTargetResourceSnapshot;
        }

        private bool ApplySharedAbilityEvent(MMOSharedAbilityEvent sharedEvent)
        {
            if (!TryResolveParticipantByCharacterId(sharedEvent.casterCharacterId, out MMOPlayerParticipant casterParticipant))
            {
                return false;
            }

            MMOPlayerParticipant targetParticipant = default;
            MMOCharacterIdentity targetIdentity = null;
            if (!string.IsNullOrWhiteSpace(sharedEvent.targetCharacterId)
                && TryResolveParticipantByCharacterId(sharedEvent.targetCharacterId, out targetParticipant))
            {
                targetIdentity = targetParticipant.Identity;
            }
            else if (!string.IsNullOrWhiteSpace(sharedEvent.targetEnemySpawnId)
                && MMOEnemyController.TryGetEnemy(sharedEvent.targetEnemySpawnId, out MMOEnemyController targetEnemy)
                && targetEnemy != null)
            {
                targetIdentity = targetEnemy.GetComponent<MMOCharacterIdentity>();
            }

            MMOAbilitySystem casterAbilitySystem = casterParticipant.GameObject != null
                ? casterParticipant.GameObject.GetComponent<MMOAbilitySystem>()
                : null;
            MMOAbilitySystem targetAbilitySystem = targetParticipant.GameObject != null
                ? targetParticipant.GameObject.GetComponent<MMOAbilitySystem>()
                : null;
            MMOAbilityDefinition ability = ResolveAbility(sharedEvent.abilityId, casterAbilitySystem, targetAbilitySystem);
            string eventType = string.IsNullOrWhiteSpace(sharedEvent.eventType)
                ? MMOSharedAbilityEventTypes.HealResolved
                : sharedEvent.eventType;

            switch (eventType)
            {
                case MMOSharedAbilityEventTypes.CastTimingChanged:
                    // Same reliable event stream as start/finish. Rebase on local arrival,
                    // retaining the original target and casting visuals.
                    if (casterAbilitySystem && ability && casterAbilitySystem.CurrentCastAbility == ability)
                        casterAbilitySystem.ApplyReplicatedCastSnapshot(ability, casterAbilitySystem.CurrentCastTarget,
                            sharedEvent.castDurationSeconds, sharedEvent.castProgress);
                    return true;

                case MMOSharedAbilityEventTypes.CastStarted:
                    if (casterAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    casterAbilitySystem.PlayReplicatedCastStarted(
                        ability,
                        targetIdentity,
                        sharedEvent.castDurationSeconds,
                        sharedEvent.targetPosition.ToVector3(),
                        sharedEvent.hasGroundTarget);
                    return true;

                case MMOSharedAbilityEventTypes.CastInterrupted:
                    if (casterAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    casterAbilitySystem.PlayReplicatedCastInterrupted(ability, targetIdentity, "Casting interrupted.");
                    return true;

                case MMOSharedAbilityEventTypes.CastCompleted:
                    if (casterAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    casterAbilitySystem.PlayReplicatedCastCompleted(ability, targetIdentity);
                    return true;

                case MMOSharedAbilityEventTypes.AbilityReleased:
                    if (casterAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    Vector3 targetPosition = sharedEvent.hasGroundTarget
                        ? sharedEvent.targetPosition.ToVector3()
                        : targetIdentity != null
                            ? targetIdentity.transform.position
                            : sharedEvent.targetPosition.ToVector3();
                    if (ability.IsAutoAttack && casterAbilitySystem == abilitySystem && autoAttackController != null)
                        autoAttackController.ShowReplicatedSwing(sharedEvent.castDurationSeconds);
                    casterAbilitySystem.PlayReplicatedAbilityReleased(ability, targetIdentity, targetPosition, sharedEvent.hasGroundTarget);
                    return true;

                case MMOSharedAbilityEventTypes.ChargeStarted:
                    if (casterAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    casterAbilitySystem.PlayReplicatedChargeStarted(ability, targetIdentity);
                    return true;

                case MMOSharedAbilityEventTypes.ChargeImpactStarted:
                    if (casterAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    casterAbilitySystem.PlayReplicatedChargeImpactStarted(
                        ability,
                        targetIdentity,
                        sharedEvent.castDurationSeconds);
                    return true;

                case MMOSharedAbilityEventTypes.ChargeCancelled:
                    if (!casterAbilitySystem || !ability) return false;
                    casterAbilitySystem.PlayReplicatedChargeCancelled(ability);
                    return true;

                case MMOSharedAbilityEventTypes.ChargeCompleted:
                    if (casterAbilitySystem == null || ability == null)
                    {
                        return false;
                    }

                    casterAbilitySystem.PlayReplicatedChargeCompleted(ability, targetIdentity);
                    return true;

                case MMOSharedAbilityEventTypes.AutoAttackWindup:
                    if (ability == null || casterParticipant.GameObject == null)
                    {
                        return false;
                    }

                    MMOAutoAttackController replicatedAutoAttack = casterParticipant.GameObject.GetComponent<MMOAutoAttackController>();
                    IMMOAutoAttackPresentation presentation = casterParticipant.GameObject.GetComponent<IMMOAutoAttackPresentation>();
                    if (replicatedAutoAttack == null || presentation == null)
                    {
                        return false;
                    }

                    float swingDurationSeconds = Mathf.Max(0.1f, sharedEvent.castDurationSeconds);
                    presentation.NotifyAutoAttackWindup(
                        replicatedAutoAttack,
                        ability,
                        targetIdentity,
                        swingDurationSeconds,
                        Time.time + swingDurationSeconds);
                    return true;

                case MMOSharedAbilityEventTypes.HealResolved:
                    if (sharedEvent.healAmount <= 0 || targetParticipant.GameObject == null)
                    {
                        return false;
                    }

                    MMOCombatant sourceCombatant = casterParticipant.GameObject != null
                        ? casterParticipant.GameObject.GetComponent<MMOCombatant>()
                        : null;
                    MMOCombatant targetCombatant = targetParticipant.GameObject.GetComponent<MMOCombatant>();
                    if (targetCombatant == null)
                    {
                        return false;
                    }

                    targetCombatant.ApplyHeal(sourceCombatant, ability, sharedEvent.healAmount, false);
                    return true;

                default:
                    return true;
            }
        }

        private MMOAbilityDefinition ResolveAbility(string abilityId, params MMOAbilitySystem[] systems)
        {
            if (string.IsNullOrWhiteSpace(abilityId))
            {
                return null;
            }

            foreach (MMOAbilitySystem system in systems)
            {
                MMOAbilityDefinition ability = FindKnownAbility(system, abilityId);
                if (ability != null)
                {
                    return ability;
                }
            }

            foreach (MMOAbilitySystem system in systems)
            {
                MMOAbilityDefinition ability = FindAbilityThroughPersistence(system, abilityId);
                if (ability != null)
                {
                    return ability;
                }
            }

            MMOAbilityDefinition localKnownAbility = FindKnownAbility(abilitySystem, abilityId);
            return localKnownAbility != null ? localKnownAbility : persistenceAgent != null ? persistenceAgent.FindAbilityById(abilityId) : null;
        }

        private static MMOAbilityDefinition FindKnownAbility(MMOAbilitySystem system, string abilityId)
        {
            if (system == null)
            {
                return null;
            }

            foreach (MMOAbilityDefinition ability in system.KnownAbilities)
            {
                if (ability != null && ability.AbilityId == abilityId)
                {
                    return ability;
                }
            }

            return null;
        }

        private static MMOAbilityDefinition FindAbilityThroughPersistence(MMOAbilitySystem system, string abilityId)
        {
            if (system == null || string.IsNullOrWhiteSpace(abilityId))
            {
                return null;
            }

            MMOCharacterPersistenceAgent agent = system.GetComponent<MMOCharacterPersistenceAgent>();
            return agent != null ? agent.FindAbilityById(abilityId) : null;
        }

        private void SubscribeAbilitySystem()
        {
            if (abilitySystem == null)
            {
                abilitySystem = GetComponent<MMOAbilitySystem>();
            }

            if (abilitySystem == null)
            {
                return;
            }

            abilitySystem.CastStarted -= OnLocalCastStarted;
            abilitySystem.CastTimingChanged -= OnLocalCastTimingChanged;
            abilitySystem.CastStarted += OnLocalCastStarted;
            abilitySystem.CastTimingChanged += OnLocalCastTimingChanged;
            abilitySystem.CastInterrupted -= OnLocalCastInterrupted;
            abilitySystem.CastInterrupted += OnLocalCastInterrupted;
            abilitySystem.CastCompleted -= OnLocalCastCompleted;
            abilitySystem.CastCompleted += OnLocalCastCompleted;
            abilitySystem.AbilityReleased -= OnLocalAbilityReleased;
            abilitySystem.AbilityReleased += OnLocalAbilityReleased;
            abilitySystem.ChargeStarted -= OnLocalChargeStarted;
            abilitySystem.ChargeStarted += OnLocalChargeStarted;
            abilitySystem.ChargeImpactStarted -= OnLocalChargeImpactStarted;
            abilitySystem.ChargeImpactStarted += OnLocalChargeImpactStarted;
            abilitySystem.ChargeCancelled -= OnLocalChargeCancelled;
            abilitySystem.ChargeCompleted -= OnLocalChargeCompleted;
            abilitySystem.ChargeCancelled += OnLocalChargeCancelled;
            abilitySystem.ChargeCompleted += OnLocalChargeCompleted;
        }

        private void SubscribeAutoAttackController()
        {
            if (autoAttackController == null)
            {
                autoAttackController = GetComponent<MMOAutoAttackController>();
            }

            if (autoAttackController == null)
            {
                return;
            }

            autoAttackController.AutoAttackWindupStarted -= OnLocalAutoAttackWindupStarted;
            autoAttackController.AutoAttackWindupStarted += OnLocalAutoAttackWindupStarted;
        }

        private void UnsubscribeAbilitySystem()
        {
            if (abilitySystem == null)
            {
                return;
            }

            abilitySystem.CastStarted -= OnLocalCastStarted;
            abilitySystem.CastTimingChanged -= OnLocalCastTimingChanged;
            abilitySystem.CastInterrupted -= OnLocalCastInterrupted;
            abilitySystem.CastCompleted -= OnLocalCastCompleted;
            abilitySystem.AbilityReleased -= OnLocalAbilityReleased;
            abilitySystem.ChargeStarted -= OnLocalChargeStarted;
            abilitySystem.ChargeImpactStarted -= OnLocalChargeImpactStarted;
            abilitySystem.ChargeCancelled -= OnLocalChargeCancelled;
            abilitySystem.ChargeCompleted -= OnLocalChargeCompleted;
        }

        private void UnsubscribeAutoAttackController()
        {
            if (autoAttackController != null)
            {
                autoAttackController.AutoAttackWindupStarted -= OnLocalAutoAttackWindupStarted;
            }
        }

        private void OnLocalCastTimingChanged(MMOAbilitySystem source, MMOAbilityDefinition ability,
            MMOCharacterIdentity target, float duration)
        {
            if (TryResolveSharedPlayerAbility(source, ability, target, out var caster, out _, out _))
                MMOSharedSessionState.PublishCastTiming(MMOGameplaySessionService.SessionId, caster.CharacterId,
                    ability.AbilityId, duration, source.CurrentCastNormalized);
        }

        private void OnLocalCastStarted(MMOAbilitySystem source, MMOAbilityDefinition ability, MMOCharacterIdentity target, float duration)
        {
            if (!TryResolveSharedPlayerAbility(
                    source,
                    ability,
                    target,
                    out MMOPlayerParticipant sourceParticipant,
                    out string targetCharacterId,
                    out string targetEnemySpawnId))
            {
                return;
            }

            MMOSharedSessionState.PublishCastStartedEvent(
                MMOGameplaySessionService.SessionId,
                sourceParticipant.CharacterId,
                targetCharacterId,
                ability.AbilityId,
                duration,
                source.CurrentCastGroundTargetPosition,
                source.CurrentCastHasGroundTarget,
                string.Empty,
                targetEnemySpawnId);
        }

        private void OnLocalCastInterrupted(
            MMOAbilitySystem source,
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            string reason)
        {
            if (!TryResolveSharedPlayerAbility(
                    source,
                    ability,
                    target,
                    out MMOPlayerParticipant sourceParticipant,
                    out string targetCharacterId,
                    out string targetEnemySpawnId))
            {
                return;
            }

            MMOSharedSessionState.PublishCastInterruptedEvent(
                MMOGameplaySessionService.SessionId,
                sourceParticipant.CharacterId,
                targetCharacterId,
                ability.AbilityId,
                string.Empty,
                targetEnemySpawnId);
        }

        private void OnLocalCastCompleted(
            MMOAbilitySystem source,
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target)
        {
            if (!TryResolveSharedPlayerAbility(
                    source,
                    ability,
                    target,
                    out MMOPlayerParticipant sourceParticipant,
                    out string targetCharacterId,
                    out string targetEnemySpawnId))
            {
                return;
            }

            MMOSharedSessionState.PublishCastCompletedEvent(
                MMOGameplaySessionService.SessionId,
                sourceParticipant.CharacterId,
                targetCharacterId,
                ability.AbilityId,
                string.Empty,
                targetEnemySpawnId);
        }

        private void OnLocalAbilityReleased(
            MMOAbilitySystem source,
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            Vector3 targetPosition,
            bool hasGroundTarget)
        {
            if (!TryResolveSharedPlayerAbility(
                    source,
                    ability,
                    target,
                    out MMOPlayerParticipant sourceParticipant,
                    out string targetCharacterId,
                    out string targetEnemySpawnId))
            {
                return;
            }

            MMOSharedSessionState.PublishAbilityReleasedEvent(
                MMOGameplaySessionService.SessionId,
                sourceParticipant.CharacterId,
                targetCharacterId,
                ability.AbilityId,
                targetPosition,
                hasGroundTarget,
                string.Empty,
                targetEnemySpawnId,
                ability.IsAutoAttack && autoAttackController != null ? autoAttackController.CurrentSwingDuration : 0f);
        }

        private void OnLocalChargeStarted(
            MMOAbilitySystem source,
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target)
        {
            if (!TryResolveSharedPlayerAbility(
                    source,
                    ability,
                    target,
                    out MMOPlayerParticipant sourceParticipant,
                    out string targetCharacterId,
                    out string targetEnemySpawnId))
            {
                return;
            }

            MMOSharedSessionState.PublishChargeStartedEvent(
                MMOGameplaySessionService.SessionId,
                sourceParticipant.CharacterId,
                targetCharacterId,
                ability.AbilityId,
                string.Empty,
                targetEnemySpawnId);
        }

        private void OnLocalChargeImpactStarted(
            MMOAbilitySystem source,
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            float impactDelaySeconds)
        {
            if (!TryResolveSharedPlayerAbility(
                    source,
                    ability,
                    target,
                    out MMOPlayerParticipant sourceParticipant,
                    out string targetCharacterId,
                    out string targetEnemySpawnId))
            {
                return;
            }

            MMOSharedSessionState.PublishChargeImpactStartedEvent(
                MMOGameplaySessionService.SessionId,
                sourceParticipant.CharacterId,
                targetCharacterId,
                ability.AbilityId,
                impactDelaySeconds,
                string.Empty,
                targetEnemySpawnId);
        }

        private void OnLocalChargeCancelled(MMOAbilitySystem source, MMOAbilityDefinition ability)
        {
            if (TryResolveSharedPlayerAbility(source, ability, null, out var participant, out _, out _))
                MMOSharedSessionState.PublishChargeCancelledEvent(MMOGameplaySessionService.SessionId,
                    participant.CharacterId, ability.AbilityId);
        }

        private void OnLocalChargeCompleted(
            MMOAbilitySystem source,
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target)
        {
            if (!TryResolveSharedPlayerAbility(
                    source,
                    ability,
                    target,
                    out MMOPlayerParticipant sourceParticipant,
                    out string targetCharacterId,
                    out string targetEnemySpawnId))
            {
                return;
            }

            MMOSharedSessionState.PublishChargeCompletedEvent(
                MMOGameplaySessionService.SessionId,
                sourceParticipant.CharacterId,
                targetCharacterId,
                ability.AbilityId,
                string.Empty,
                targetEnemySpawnId);
        }

        private void OnLocalAutoAttackWindupStarted(
            MMOAutoAttackController source,
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            float swingDurationSeconds,
            float impactTime)
        {
            if (source != autoAttackController
                || ability == null
                || !ability.IsAutoAttack
                || string.IsNullOrWhiteSpace(MMOGameplaySessionService.SessionId)
                || !TryResolveParticipant(identity, out MMOPlayerParticipant sourceParticipant)
                || !MMOGameplaySessionService.IsHostAuthority)
            {
                return;
            }

            string targetCharacterId = string.Empty;
            string targetEnemySpawnId = string.Empty;
            if (target != null && TryResolveParticipant(target, out MMOPlayerParticipant targetParticipant))
            {
                targetCharacterId = targetParticipant.CharacterId;
            }

            MMOEnemyController targetEnemy = target != null ? target.GetComponent<MMOEnemyController>() : null;
            if (targetEnemy != null)
            {
                targetEnemySpawnId = targetEnemy.SpawnId;
            }

            MMOSharedSessionState.PublishAutoAttackWindupEvent(
                MMOGameplaySessionService.SessionId,
                sourceParticipant.CharacterId,
                targetCharacterId,
                targetEnemySpawnId,
                ability.AbilityId,
                swingDurationSeconds,
                string.Empty);
        }

        private bool TryResolveSharedPlayerAbility(
            MMOAbilitySystem source,
            MMOAbilityDefinition ability,
            MMOCharacterIdentity target,
            out MMOPlayerParticipant sourceParticipant,
            out string targetCharacterId,
            out string targetEnemySpawnId)
        {
            sourceParticipant = default;
            targetCharacterId = string.Empty;
            targetEnemySpawnId = string.Empty;
            if (target != null && TryResolveParticipant(target, out MMOPlayerParticipant targetParticipant))
            {
                targetCharacterId = targetParticipant.CharacterId;
            }

            MMOEnemyController targetEnemy = target != null ? target.GetComponent<MMOEnemyController>() : null;
            if (targetEnemy != null)
            {
                targetEnemySpawnId = targetEnemy.SpawnId;
            }

            if (source != abilitySystem
                || ability == null
                || string.IsNullOrWhiteSpace(MMOGameplaySessionService.SessionId)
                || !TryResolveParticipant(identity, out sourceParticipant)
                || !MMOGameplaySessionService.IsHostAuthority)
            {
                return false;
            }

            return true;
        }

        private bool HasRemoteParticipants()
        {
            if (remoteAvatarsByCharacterId.Count > 0)
            {
                return true;
            }

            foreach (MMOPlayerParticipant participant in MMOGameplaySessionService.Players.Participants)
            {
                if (participant.IsValid && !participant.IsLocal)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryResolveParticipant(MMOCharacterIdentity candidate, out MMOPlayerParticipant participant)
        {
            if (MMOGameplaySessionService.Players.TryGetParticipant(candidate, out participant))
            {
                return true;
            }

            if (candidate == null)
            {
                participant = default;
                return false;
            }

            MMORemotePlayerAvatar remoteAvatar = candidate.GetComponent<MMORemotePlayerAvatar>();
            if (remoteAvatar != null && !string.IsNullOrWhiteSpace(remoteAvatar.CharacterId))
            {
                participant = new MMOPlayerParticipant(
                    remoteAvatar.ParticipantId,
                    remoteAvatar.CharacterId,
                    false,
                    false,
                    candidate);
                return true;
            }

            if (candidate == identity && !string.IsNullOrWhiteSpace(localCharacterId))
            {
                participant = new MMOPlayerParticipant(
                    ResolveParticipantId(),
                    localCharacterId,
                    true,
                    MMOGameplaySessionService.IsHostAuthority,
                    candidate);
                return true;
            }

            participant = default;
            return false;
        }

        private bool TryResolveParticipantByCharacterId(string characterId, out MMOPlayerParticipant participant)
        {
            if (MMOGameplaySessionService.Players.TryGetParticipantByCharacterId(characterId, out participant))
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(characterId))
            {
                participant = default;
                return false;
            }

            if (characterId == localCharacterId && identity != null)
            {
                participant = new MMOPlayerParticipant(
                    ResolveParticipantId(),
                    localCharacterId,
                    true,
                    MMOGameplaySessionService.IsHostAuthority,
                    identity);
                return true;
            }

            if (remoteAvatarsByCharacterId.TryGetValue(characterId, out MMORemotePlayerAvatar remoteAvatar)
                && remoteAvatar != null
                && remoteAvatar.TryGetComponent(out MMOCharacterIdentity remoteIdentity))
            {
                participant = new MMOPlayerParticipant(
                    remoteAvatar.ParticipantId,
                    remoteAvatar.CharacterId,
                    false,
                    false,
                    remoteIdentity);
                return true;
            }

            participant = default;
            return false;
        }

        private void OnSessionChanged()
        {
            observedSessionId = MMOGameplaySessionService.SessionId;
            ClearRemoteAvatars();
        }

        private void ClearRemoteAvatars()
        {
            foreach (KeyValuePair<string, MMORemotePlayerAvatar> pair in remoteAvatarsByCharacterId)
            {
                if (pair.Value != null)
                {
                    Destroy(pair.Value.gameObject);
                }
            }

            remoteAvatarsByCharacterId.Clear();
        }

        private void OnCombatEventResolved(
            CombatEventRecord record,
            MMOCombatant source,
            MMOCombatant target,
            MMOAbilityDefinition ability)
        {
            if (!MMOGameplaySessionService.IsHostAuthority
                || record == null
                || string.IsNullOrWhiteSpace(MMOGameplaySessionService.SessionId))
            {
                return;
            }

            if (MMORealmConfiguration.IsServerProcess && GetComponent<MMORealmActor>() != null) return;

            if (string.IsNullOrWhiteSpace(record.sessionId))
            {
                record.sessionId = MMOGameplaySessionService.SessionId;
            }

            MMOSharedSessionState.PublishCombatEvent(record, localCharacterId);
        }
    }
}
