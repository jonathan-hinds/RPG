using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.Services;
using RPGClone.Social;
using RPGClone.Trainers;
using RPGClone.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.CharacterSelection
{
    [RequireComponent(typeof(MMOCharacterIdentity))]
    public sealed class MMOCharacterPersistenceAgent : MonoBehaviour
    {
        private const float CloudAutosaveSeconds = 30f;

        [SerializeField] private MMOCharacterArchetypeCatalog archetypeCatalog;
        [SerializeField] private MMOItemCatalog itemCatalog;
        [SerializeField] private MMOAbilityCatalog abilityCatalog;
        [SerializeField] private MMOCharacterAppearanceCatalog appearanceCatalog;
        private MMOCharacterIdentity identity;
        private MMOExperienceComponent experience;
        private MMOInventoryContainer inventory;
        private MMOCharacterEquipment equipment;
        private MMOWeaponSkillController weaponSkills;
        private MMOCurrencyWallet wallet;
        private MMOQuestLog questLog;
        private MMOAbilitySystem abilitySystem;
        private MMOActionBarPresenter actionBar;
        private MMOCharacterRosterRepository repository;
        private bool appliedSession;
        private bool isQuittingOrUnloading;
        private float nextAccountHeartbeatTime;
        private float nextCloudAutosaveTime;
        private bool cloudSaveInProgress;
        private bool isRemoteSessionReplica;
        private MMOCharacterSaveData realmCharacterIdentity;

        public bool IsRemoteSessionReplica => isRemoteSessionReplica;

        private void Awake()
        {
            identity = GetComponent<MMOCharacterIdentity>();
            experience = GetComponent<MMOExperienceComponent>();
            inventory = GetComponent<MMOInventoryContainer>();
            equipment = GetComponent<MMOCharacterEquipment>();
            weaponSkills = GetComponent<MMOWeaponSkillController>();
            wallet = GetComponent<MMOCurrencyWallet>();
            questLog = GetComponent<MMOQuestLog>();
            abilitySystem = GetComponent<MMOAbilitySystem>();
            repository = new MMOCloudCharacterRosterRepository();
        }

        private void Start()
        {
            if (MMORealmConfiguration.IsServerProcess || isRemoteSessionReplica)
            {
                return;
            }

            ApplySelectedCharacter();
            RegisterLocalSessionPlayer();
            EnsureSharedSessionReplicator();
        }

        private void Update()
        {
            if (isRemoteSessionReplica)
            {
                return;
            }

            if (!MMOSocialIdentityService.IsAuthenticated)
            {
                return;
            }

            if (Time.unscaledTime >= nextAccountHeartbeatTime)
            {
                nextAccountHeartbeatTime = Time.unscaledTime + 5f;
                MMOServiceResult heartbeat = MMOSocialIdentityService.Heartbeat();
                if (!heartbeat.Succeeded)
                {
                    Debug.LogWarning($"Account session ended while in world. {heartbeat.Message}");
                    MMOSocialIdentityService.Logout();
                    return;
                }
            }

            if (Time.unscaledTime >= nextCloudAutosaveTime)
            {
                nextCloudAutosaveTime = Time.unscaledTime + CloudAutosaveSeconds;
                _ = SaveCurrentCharacterAsync();
            }
        }

        private void OnApplicationQuit()
        {
            isQuittingOrUnloading = true;
            _ = SaveCurrentCharacterAsync();
        }

        private void OnDisable()
        {
            if (isRemoteSessionReplica)
            {
                return;
            }

            if (!gameObject.scene.isLoaded)
            {
                return;
            }

            isQuittingOrUnloading = true;
            _ = SaveCurrentCharacterAsync();
            MMOGameplaySessionService.UnregisterLocalPlayer(gameObject);
        }

        public void MarkAsRemoteSessionReplica()
        {
            isRemoteSessionReplica = true;
        }

        public void SetArchetypeCatalog(MMOCharacterArchetypeCatalog catalog)
        {
            archetypeCatalog = catalog;
        }

        public void SetItemCatalog(MMOItemCatalog catalog)
        {
            itemCatalog = catalog;
        }

        public void SetAbilityCatalog(MMOAbilityCatalog catalog)
        {
            abilityCatalog = catalog;
        }

        public void SetAppearanceCatalog(MMOCharacterAppearanceCatalog catalog)
        {
            appearanceCatalog = catalog;
        }

        public void ApplySelectedCharacter()
        {
            if (isRemoteSessionReplica || appliedSession || !MMOCharacterSession.HasSelectedCharacter)
            {
                return;
            }

            appliedSession = true;
            MMOCharacterSaveData saveData = MMOCharacterSession.SelectedCharacter;
            MMOCharacterArchetypeDefinition archetype = archetypeCatalog != null
                ? archetypeCatalog.Find(saveData.race, saveData.characterClass)
                : null;
            MMOCharacterCustomization customization = GetComponent<MMOCharacterCustomization>() ?? gameObject.AddComponent<MMOCharacterCustomization>();
            customization.Configure(saveData.race, saveData.characterClass);

            if (archetype != null)
            {
                identity.Configure(archetype.StartingProfile, saveData.DisplayName, true);
                ApplyProgression(archetype, saveData.level);
                ApplyOwnedAbilities(saveData, archetype);
                if (experience != null)
                {
                    experience.SetProgression(archetype.Progression);
                    experience.SetExperienceState(saveData.currentExperience, saveData.totalExperienceEarned);
                }
            }
            else
            {
                identity.SetDisplayName(saveData.DisplayName);
                identity.SetLevel(saveData.level);
                ApplyOwnedAbilities(saveData, null);
            }

            ApplyCharacterVisuals(saveData.race, archetype);
            ApplyCharacterAppearance(saveData);
            ApplyInventory(saveData);
            ApplyEquipment(saveData);
            ApplyWeaponSkills(saveData, archetype);
            ApplyWallet(saveData);
            ApplyActionBar(saveData);
            ApplyQuests(saveData);

            if (saveData.currentHealth > 0)
            {
                identity.Health.SetCurrent(saveData.currentHealth);
            }

            if (saveData.currentMana > 0)
            {
                identity.Mana.SetCurrent(saveData.currentMana);
            }

            Vector3 savedPosition = saveData.position.ToVector3();
            if (saveData.sceneName == MMORealmConfiguration.WorldScene && savedPosition != Vector3.zero)
            {
                transform.SetPositionAndRotation(savedPosition, Quaternion.Euler(saveData.rotationEuler.ToVector3()));
            }

            RegisterLocalSessionPlayer();
        }

        public async Task SaveCurrentCharacterAsync()
        {
            // Durable gameplay state is captured and committed by the realm.
            // Client UI preferences are handled separately from progression.
            if (MMORealmConfiguration.IsServerProcess) return;
            if (MMONetcodeSessionService.IsClientOnly)
            {
                if (isRemoteSessionReplica || !MMOCharacterSession.HasSelectedCharacter) return;
                MMOCharacterSaveData preferences = new();
                CaptureActionBar(preferences);
                await MMORealmMessages.SendAndWaitAsync(new MMORealmCommand { kind = "preferences.actionbar", actionBarSlots = preferences.actionBarSlots });
                return;
            }
            if (cloudSaveInProgress
                || isRemoteSessionReplica
                || !MMOCharacterSession.HasSelectedCharacter
                || repository == null
                || identity == null)
            {
                return;
            }

            GameObject localPlayerObject = MMOGameplaySessionService.LocalPlayer.PlayerObject;
            if (localPlayerObject != null && localPlayerObject != gameObject)
            {
                return;
            }

            cloudSaveInProgress = true;
            try
            {
                MMOCharacterSaveData selected = MMOCharacterSession.SelectedCharacter;
                if (!IsOwnedByCurrentAccount(selected))
                {
                    Debug.LogWarning($"Skipped saving character {selected.characterId}; selected character belongs to a different account.");
                    return;
                }

                MMOCharacterSaveData capturedData = CaptureCurrentCharacterData();
                MMOCharacterRosterSaveData roster = await repository.LoadAsync();
                roster.characters ??= new List<MMOCharacterSaveData>();
                roster.characters.RemoveAll(character => character == null || !IsOwnedByCurrentAccount(character));
                MMOCharacterSaveData saveData = roster.characters.Find(character =>
                    character != null
                    && character.characterId == selected.characterId
                    && IsOwnedByCurrentAccount(character));
                if (saveData == null)
                {
                    saveData = selected;
                    roster.characters.Add(saveData);
                }

                CopyCapturedData(capturedData, saveData);
                await repository.SaveAsync(roster);
                if (!isQuittingOrUnloading)
                {
                    MMOCharacterSession.Select(saveData);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to save active character. {exception.Message}");
            }
            finally
            {
                cloudSaveInProgress = false;
            }
        }

        public MMOCharacterSaveData CaptureCurrentCharacterData()
        {
            if (isRemoteSessionReplica && realmCharacterIdentity == null)
            {
                return new MMOCharacterSaveData();
            }

            MMOCharacterSaveData saveData = new();
            Capture(saveData);
            return saveData;
        }

        public void ApplySessionReplica(MMOCharacterSaveData saveData, bool includeInventory)
        {
            if (saveData == null)
            {
                return;
            }

            MarkAsRemoteSessionReplica();
            MMOCharacterArchetypeDefinition archetype = archetypeCatalog != null
                ? archetypeCatalog.Find(saveData.race, saveData.characterClass)
                : null;
            MMOCharacterCustomization customization = GetComponent<MMOCharacterCustomization>() ?? gameObject.AddComponent<MMOCharacterCustomization>();
            customization.Configure(saveData.race, saveData.characterClass);

            if (archetype != null)
            {
                identity.Configure(archetype.StartingProfile, saveData.DisplayName, true);
                ApplyProgression(archetype, saveData.level);
                ApplyOwnedAbilities(saveData, archetype);
            }
            else
            {
                identity.SetDisplayName(saveData.DisplayName);
                identity.SetLevel(saveData.level);
                ApplyOwnedAbilities(saveData, null);
            }

            ApplyCharacterVisuals(saveData.race, archetype);
            ApplyCharacterAppearance(saveData);
            if (includeInventory)
            {
                ApplyInventory(saveData);
            }

            ApplyEquipment(saveData);
            ApplyWeaponSkills(saveData, archetype);

            if (saveData.currentHealth > 0)
            {
                identity.Health.SetCurrent(saveData.currentHealth);
            }

            if (saveData.currentMana > 0)
            {
                identity.Mana.SetCurrent(saveData.currentMana);
            }
        }

        public void ApplyRealmState(MMOCharacterSaveData saveData, bool authority)
        {
            if (identity == null) Awake();
            bool notifyProgress = !authority && realmCharacterIdentity != null;
            using (MMORealmCommands.Projection())
            {
                realmCharacterIdentity = JsonUtility.FromJson<MMOCharacterSaveData>(JsonUtility.ToJson(saveData));
                var crafting = GetComponent<Crafting.MMOCrafting>() ?? gameObject.AddComponent<Crafting.MMOCrafting>();
                if (notifyProgress)
                    foreach (var old in crafting.Progress)
                        if (saveData.professions?.Exists(p => p != null && p.id == old.id) != true)
                            ResolveActionBar()?.ForgetProfession(Crafting.MMOProfession.FindProfession(old.id));
                crafting.Restore(saveData.professions, saveData.forgottenProfessions);
                ApplySessionReplica(saveData, true);
                ApplyWallet(saveData);
                ApplyQuests(saveData, notifyProgress);
                if (experience != null)
                {
                    MMOCharacterArchetypeDefinition archetype = archetypeCatalog != null ? archetypeCatalog.Find(saveData.race, saveData.characterClass) : null;
                    if (archetype != null) experience.SetProgression(archetype.Progression);
                    experience.SetExperienceState(saveData.currentExperience, saveData.totalExperienceEarned);
                }
                identity.Health.SetCurrent(saveData.currentHealth);
                identity.Mana.SetCurrent(saveData.currentMana);
                if (!authority) isRemoteSessionReplica = false;
                }
        }

        public void ApplyRealmInventory(List<MMOInventorySlotSaveData> slots, int copper)
        {
            MMOCharacterSaveData current = CaptureCurrentCharacterData();
            current.inventory = slots;
            current.copper = copper;
            ApplyInventory(current);
            ApplyWallet(current);
        }

        internal void ForgetProfessionBindings(Crafting.MMOProfession job)
        {
            var slots = realmCharacterIdentity?.actionBarSlots;
            if (slots == null) return;
            foreach (var slot in slots)
                if (slot != null && (slot.professionId == job.id ||
                    job.trackingAbility && slot.abilityId == job.trackingAbility.AbilityId))
                {
                    slot.bindingType = MMOActionBarSlotBindingType.Empty;
                    slot.professionId = slot.abilityId = null;
                }
        }

        public void SetRealmActionBarPreferences(List<MMOActionBarSlotSaveData> slots)
        {
            if (!MMORealmConfiguration.IsServerProcess || realmCharacterIdentity == null) return;
            realmCharacterIdentity.actionBarSlots = slots;
        }

        internal void Capture(MMOCharacterSaveData saveData)
        {
            if (realmCharacterIdentity != null)
            {
                CopyCanonicalIdentity(realmCharacterIdentity, saveData);
            }
            else if (MMOCharacterSession.HasSelectedCharacter)
            {
                CopyCanonicalIdentity(MMOCharacterSession.SelectedCharacter, saveData);
            }
            else
            {
                saveData.characterName = identity.DisplayName;
                saveData.normalizedCharacterName = MMOCharacterNameUtility.NormalizeLookupName(identity.DisplayName);
            }

            MMOCharacterCustomization customization = GetComponent<MMOCharacterCustomization>();
            if (customization != null)
            {
                saveData.race = customization.Race;
                saveData.characterClass = customization.CharacterClass;
            }

            MMOCharacterAppearanceVisuals appearanceVisuals = GetComponent<MMOCharacterAppearanceVisuals>();
            if (appearanceVisuals != null && !MMORealmConfiguration.IsServerProcess)
            {
                saveData.headStyleId = appearanceVisuals.HeadStyleId;
                saveData.faceId = appearanceVisuals.FaceId;
                saveData.hairstyleId = appearanceVisuals.HairstyleId;
                saveData.hairColorId = appearanceVisuals.HairColorId;
            }

            saveData.level = identity.Level;
            saveData.currentHealth = identity.Health.CurrentValue;
            saveData.currentMana = identity.Mana.CurrentValue;
            saveData.sceneName = SceneManager.GetActiveScene().name;
            saveData.position = new Vector3SaveData(transform.position);
            saveData.rotationEuler = new Vector3SaveData(transform.eulerAngles);
            saveData.copper = wallet != null ? wallet.Copper : 0;

            if (experience != null)
            {
                saveData.currentExperience = experience.CurrentExperience;
                saveData.totalExperienceEarned = experience.TotalExperienceEarned;
            }

            CaptureInventory(saveData);
            CaptureEquipment(saveData);
            CaptureWeaponSkills(saveData);
            if (TryGetComponent(out Crafting.MMOCrafting crafting))
            {
                saveData.professions = Crafting.MMOProfessionProgress.Copy(crafting.Progress);
                saveData.forgottenProfessions = new(crafting.Forgotten);
            }
            CaptureLearnedAbilities(saveData);
            if (MMORealmConfiguration.IsServerProcess && realmCharacterIdentity != null)
                saveData.actionBarSlots = realmCharacterIdentity.actionBarSlots;
            else CaptureActionBar(saveData);
            CaptureQuests(saveData);
        }

        private void RegisterLocalSessionPlayer()
        {
            string characterId = MMOCharacterSession.HasSelectedCharacter
                ? MMOCharacterSession.SelectedCharacter.characterId
                : string.Empty;
            MMOGameplaySessionService.RegisterLocalPlayer(gameObject, characterId);
        }

        private void EnsureSharedSessionReplicator()
        {
            if (GetComponent<MMOSharedSessionReplicator>() == null)
            {
                gameObject.AddComponent<MMOSharedSessionReplicator>();
            }
        }

        private static void CopyCapturedData(MMOCharacterSaveData source, MMOCharacterSaveData destination)
        {
            destination.race = source.race;
            destination.characterClass = source.characterClass;
            destination.headStyleId = source.headStyleId;
            destination.faceId = source.faceId;
            destination.hairstyleId = source.hairstyleId;
            destination.hairColorId = source.hairColorId;
            destination.level = source.level;
            destination.currentExperience = source.currentExperience;
            destination.totalExperienceEarned = source.totalExperienceEarned;
            destination.currentHealth = source.currentHealth;
            destination.currentMana = source.currentMana;
            destination.sceneName = source.sceneName;
            destination.position = source.position;
            destination.rotationEuler = source.rotationEuler;
            destination.copper = source.copper;
            destination.inventory = new System.Collections.Generic.List<MMOInventorySlotSaveData>(source.inventory ?? new System.Collections.Generic.List<MMOInventorySlotSaveData>());
            destination.equippedBagItemIds = new System.Collections.Generic.List<string>(source.equippedBagItemIds ?? new System.Collections.Generic.List<string>());
            destination.equipment = new System.Collections.Generic.List<MMOEquipmentSlotSaveData>(source.equipment ?? new System.Collections.Generic.List<MMOEquipmentSlotSaveData>());
            destination.weaponSkills = new System.Collections.Generic.List<MMOWeaponSkillSaveEntry>(source.weaponSkills ?? new System.Collections.Generic.List<MMOWeaponSkillSaveEntry>());
            destination.professions = Crafting.MMOProfessionProgress.Copy(source.professions);
            destination.forgottenProfessions = new(source.forgottenProfessions ?? new());
            destination.learnedAbilityIds = new System.Collections.Generic.List<string>(source.learnedAbilityIds ?? new System.Collections.Generic.List<string>());
            destination.actionBarSlots = new System.Collections.Generic.List<MMOActionBarSlotSaveData>(source.actionBarSlots ?? new System.Collections.Generic.List<MMOActionBarSlotSaveData>());
            destination.activeQuests = new System.Collections.Generic.List<MMOQuestStateSaveData>(source.activeQuests ?? new System.Collections.Generic.List<MMOQuestStateSaveData>());
            destination.completedQuestIds = new System.Collections.Generic.List<string>(source.completedQuestIds ?? new System.Collections.Generic.List<string>());
            destination.pendingUsableItemId = source.pendingUsableItemId;
        }

        private static void CopyCanonicalIdentity(MMOCharacterSaveData source, MMOCharacterSaveData destination)
        {
            if (source == null || destination == null)
            {
                return;
            }

            destination.characterId = source.characterId;
            destination.accountId = source.accountId;
            destination.headStyleId = source.headStyleId;
            destination.faceId = source.faceId;
            destination.hairstyleId = source.hairstyleId;
            destination.hairColorId = source.hairColorId;
            if (MMOCharacterNameUtility.TryValidate(
                    source.characterName,
                    out string displayName,
                    out string normalizedName,
                    out _))
            {
                destination.characterName = displayName;
                destination.normalizedCharacterName = normalizedName;
                return;
            }

            destination.characterName = MMOCharacterNameUtility.CreateFallbackName($"{source.race}{source.characterClass}", source.characterId);
            destination.normalizedCharacterName = MMOCharacterNameUtility.NormalizeLookupName(destination.characterName);
        }

        private static bool IsOwnedByCurrentAccount(MMOCharacterSaveData character)
        {
            if (character == null)
            {
                return false;
            }

            string accountId = MMOSocialIdentityService.AccountId;
            return !string.IsNullOrWhiteSpace(accountId)
                && string.Equals(character.accountId, accountId, StringComparison.Ordinal);
        }

        private void CaptureInventory(MMOCharacterSaveData saveData)
        {
            saveData.inventory ??= new System.Collections.Generic.List<MMOInventorySlotSaveData>();
            saveData.inventory.Clear();
            saveData.equippedBagItemIds ??= new System.Collections.Generic.List<string>();
            saveData.equippedBagItemIds.Clear();
            if (inventory == null)
            {
                return;
            }

            for (int i = 0; i < inventory.Slots.Count; i++)
            {
                MMOItemStack stack = inventory.Slots[i];
                if (stack == null || stack.IsEmpty)
                {
                    continue;
                }

                saveData.inventory.Add(new MMOInventorySlotSaveData
                {
                    slotIndex = i,
                    itemId = stack.Item.ItemId,
                    quantity = stack.Quantity
                });
            }

            for (int i = 0; i < inventory.BagSlotCount; i++)
            {
                MMOItemDefinition bag = inventory.GetEquippedBag(i);
                saveData.equippedBagItemIds.Add(bag != null ? bag.ItemId : null);
            }
        }

        private void CaptureEquipment(MMOCharacterSaveData saveData)
        {
            saveData.equipment ??= new System.Collections.Generic.List<MMOEquipmentSlotSaveData>();
            saveData.equipment.Clear();
            if (equipment == null)
            {
                return;
            }

            foreach (MMOEquippedItemSlot equippedItem in equipment.EquippedItems)
            {
                if (equippedItem?.Item == null)
                {
                    continue;
                }

                saveData.equipment.Add(new MMOEquipmentSlotSaveData
                {
                    slotType = equippedItem.SlotType,
                    itemId = equippedItem.Item.ItemId
                });
            }
        }

        private void CaptureWeaponSkills(MMOCharacterSaveData saveData)
        {
            saveData.weaponSkills ??= new System.Collections.Generic.List<MMOWeaponSkillSaveEntry>();
            saveData.weaponSkills.Clear();
            if (weaponSkills == null)
            {
                return;
            }

            foreach (MMOWeaponSkillEntry entry in weaponSkills.WeaponSkills)
            {
                if (entry == null || entry.WeaponType == MMOWeaponType.None)
                {
                    continue;
                }

                saveData.weaponSkills.Add(new MMOWeaponSkillSaveEntry
                {
                    weaponType = entry.WeaponType,
                    skillValue = entry.SkillValue
                });
            }
        }

        private void CaptureLearnedAbilities(MMOCharacterSaveData saveData)
        {
            saveData.learnedAbilityIds ??= new System.Collections.Generic.List<string>();
            saveData.learnedAbilityIds.Clear();
            if (abilitySystem == null)
            {
                return;
            }

            foreach (MMOAbilityDefinition ability in abilitySystem.KnownAbilities)
            {
                if (ability != null && !saveData.learnedAbilityIds.Contains(ability.AbilityId))
                {
                    saveData.learnedAbilityIds.Add(ability.AbilityId);
                }
            }
        }

        private void CaptureActionBar(MMOCharacterSaveData saveData)
        {
            saveData.actionBarSlots ??= new System.Collections.Generic.List<MMOActionBarSlotSaveData>();
            saveData.actionBarSlots.Clear();

            MMOActionBarPresenter presenter = ResolveActionBar();
            if (presenter == null)
            {
                return;
            }

            for (int i = 0; i < presenter.Slots.Count; i++)
            {
                MMOActionBarSlot slot = presenter.Slots[i];
                if (slot == null)
                {
                    continue;
                }

                saveData.actionBarSlots.Add(new MMOActionBarSlotSaveData
                {
                    slotIndex = i,
                    bindingType = slot.bindingType,
                    professionId = slot.profession ? slot.profession.id : null,
                    abilityId = slot.ability != null ? slot.ability.AbilityId : null,
                    itemId = slot.item != null ? slot.item.ItemId : null,
                    key = slot.key
                });
            }
        }

        private void CaptureQuests(MMOCharacterSaveData saveData)
        {
            saveData.activeQuests ??= new System.Collections.Generic.List<MMOQuestStateSaveData>();
            saveData.completedQuestIds ??= new System.Collections.Generic.List<string>();
            saveData.activeQuests.Clear();
            saveData.completedQuestIds.Clear();
            saveData.pendingUsableItemId = questLog != null && questLog.PendingUsableItem != null ? questLog.PendingUsableItem.ItemId : null;
            if (questLog == null)
            {
                return;
            }

            foreach (MMOQuestRuntimeState state in questLog.ActiveQuests)
            {
                if (state?.Quest == null)
                {
                    continue;
                }

                saveData.activeQuests.Add(new MMOQuestStateSaveData
                {
                    questId = state.Quest.QuestId,
                    tracked = state.Tracked,
                    objectiveProgress = new System.Collections.Generic.List<int>(state.ObjectiveProgress),
                    objectiveIds = new System.Collections.Generic.List<string>(System.Linq.Enumerable.Select(state.Quest.Objectives, o => o.ObjectiveId)),
                    creditedTargets = new System.Collections.Generic.List<string>(state.CreditedTargets),
                    legacyCounters = new System.Collections.Generic.List<string>(state.LegacyCounters)
                });
            }

            foreach (MMOQuestDefinition quest in questLog.CompletedQuests)
            {
                if (quest != null)
                {
                    saveData.completedQuestIds.Add(quest.QuestId);
                }
            }
        }

        private void ApplyInventory(MMOCharacterSaveData saveData)
        {
            if (inventory == null)
            {
                return;
            }

            // Resolve before changing anything: a missing definition must not erase a saved item.
            foreach (MMOInventorySlotSaveData saved in saveData.inventory ?? new List<MMOInventorySlotSaveData>())
                if (saved != null && saved.quantity > 0 && ResolveItem(saved.itemId) == null)
                    throw new InvalidOperationException($"Inventory item definition is missing: {saved.itemId}");
            foreach (string bagId in saveData.equippedBagItemIds ?? new List<string>())
                if (!string.IsNullOrWhiteSpace(bagId) && ResolveItem(bagId) == null)
                    throw new InvalidOperationException($"Bag definition is missing: {bagId}");

            using (inventory.BeginUpdate())
            {
                System.Collections.Generic.List<MMOItemDefinition> equippedBags = new();
                foreach (string itemId in saveData.equippedBagItemIds ?? new System.Collections.Generic.List<string>())
                {
                    MMOItemDefinition bag = ResolveItem(itemId);
                    equippedBags.Add(bag != null && bag.IsContainer ? bag : null);
                }

                inventory.RestoreEquippedBags(equippedBags);
                inventory.Clear();
                foreach (MMOInventorySlotSaveData slot in saveData.inventory ?? new System.Collections.Generic.List<MMOInventorySlotSaveData>())
                {
                    MMOItemDefinition item = ResolveItem(slot.itemId);
                    if (item != null)
                    {
                        inventory.SetSlot(slot.slotIndex, item, slot.quantity);
                    }
                }
            }
        }

        private void ApplyEquipment(MMOCharacterSaveData saveData)
        {
            if (equipment == null)
            {
                return;
            }

            var outfit = new System.Collections.Generic.List<MMOItemDefinition>();
            if (saveData.equipment != null)
                foreach (var slot in saveData.equipment)
                    outfit.Add(ResolveItem(slot.itemId));
            equipment.RestoreOutfit(outfit);
        }

        private void ApplyWeaponSkills(MMOCharacterSaveData saveData, MMOCharacterArchetypeDefinition archetype)
        {
            if (weaponSkills == null)
            {
                weaponSkills = GetComponent<MMOWeaponSkillController>() ?? gameObject.AddComponent<MMOWeaponSkillController>();
            }

            if (saveData.weaponSkills != null && saveData.weaponSkills.Count > 0)
            {
                weaponSkills.RestoreSkills(saveData.weaponSkills);
                if (archetype != null && archetype.CharacterClass == MMOPlayableClass.Mage
                    && !saveData.weaponSkills.Exists(s => s != null && s.weaponType == MMOWeaponType.Wand))
                    weaponSkills.SetSkillToCap(MMOWeaponType.Wand);
                return;
            }

            weaponSkills.SetSkillToCap(MMOWeaponType.Unarmed);
            if (archetype == null)
            {
                return;
            }

            weaponSkills.LearnAtCap(archetype.StartingWeaponSkills);
            foreach (MMOItemDefinition item in archetype.StartingEquipment)
            {
                if (item != null && item.WeaponType != MMOWeaponType.None)
                {
                    weaponSkills.SetSkillToCap(item.WeaponType);
                }
            }
        }

        private void ApplyWallet(MMOCharacterSaveData saveData)
        {
            wallet?.SetCopper(saveData.copper);
        }

        public MMOAbilityDefinition FindAbilityById(string abilityId)
        {
            return ResolveAbility(abilityId);
        }

        private void ApplyOwnedAbilities(MMOCharacterSaveData saveData, MMOCharacterArchetypeDefinition archetype)
        {
            if (abilitySystem == null)
            {
                return;
            }

            List<MMOAbilityDefinition> ownedAbilities = new();
            AddOwnedAbility(ownedAbilities, ResolveAbility("auto_attack"));
            if (archetype != null)
            {
                foreach (MMOAbilityDefinition ability in archetype.StartingAbilities)
                {
                    AddOwnedAbility(ownedAbilities, ability);
                }

                AddOwnedAbility(ownedAbilities, archetype.RacialAbility);
                AddOwnedAbility(ownedAbilities, archetype.ClassAbility);
            }

            foreach (string abilityId in saveData.learnedAbilityIds ?? new System.Collections.Generic.List<string>())
            {
                MMOAbilityDefinition ability = ResolveAbility(abilityId);
                if (!Crafting.MMOProfession.Tracker(ability) && IsAbilityAllowedForCharacter(ability, archetype))
                {
                    AddOwnedAbility(ownedAbilities, ability);
                }
            }

            if (saveData.professions != null)
                foreach (var entry in saveData.professions)
                    if (entry != null)
                        AddOwnedAbility(ownedAbilities, Crafting.MMOProfession.FindProfession(entry.id)?.trackingAbility);

            abilitySystem.ReplaceKnownAbilities(ownedAbilities);
        }

        private static void AddOwnedAbility(List<MMOAbilityDefinition> ownedAbilities, MMOAbilityDefinition ability)
        {
            if (ability != null && !ownedAbilities.Contains(ability))
            {
                ownedAbilities.Add(ability);
            }
        }

        private static bool IsAbilityAllowedForCharacter(MMOAbilityDefinition ability, MMOCharacterArchetypeDefinition archetype)
        {
            if (ability == null)
            {
                return false;
            }

            if (ability.IsWandShot) return archetype != null && archetype.CharacterClass == MMOPlayableClass.Mage;

            if (ability.IsAutoAttack || ability.AbilityId == "auto_attack")
            {
                return true;
            }

            if (archetype == null)
            {
                return true;
            }

            if (ability == archetype.RacialAbility || ability == archetype.ClassAbility)
            {
                return true;
            }

            foreach (MMOAbilityDefinition startingAbility in archetype.StartingAbilities)
            {
                if (startingAbility == ability)
                {
                    return true;
                }
            }

            List<MMOTrainerOfferEntry> offers = new();
            MMOTrainerOfferCatalog.AppendOffersForClass(archetype.CharacterClass, offers);
            foreach (MMOTrainerOfferEntry offer in offers)
            {
                if (offer != null && offer.Ability == ability)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyActionBar(MMOCharacterSaveData saveData)
        {
            MMOActionBarPresenter presenter = ResolveActionBar();
            if (presenter == null)
            {
                return;
            }

            System.Collections.Generic.List<MMOActionBarSlotSaveData> savedSlots = saveData.actionBarSlots ?? new System.Collections.Generic.List<MMOActionBarSlotSaveData>();
            if (savedSlots.Count == 0)
            {
                FillActionBar();
                return;
            }

            int slotCount = MMOActionBarPresenter.DefaultSlotCount;
            foreach (MMOActionBarSlotSaveData savedSlot in savedSlots)
            {
                if (savedSlot != null)
                {
                    slotCount = Mathf.Max(slotCount, savedSlot.slotIndex + 1);
                }
            }

            System.Collections.Generic.List<MMOActionBarSlot> restoredSlots = new(slotCount);
            for (int i = 0; i < slotCount; i++)
            {
                MMOActionBarSlot existingSlot = i < presenter.Slots.Count ? presenter.Slots[i] : null;
                restoredSlots.Add(new MMOActionBarSlot
                {
                    key = existingSlot != null ? existingSlot.key : UnityEngine.InputSystem.Key.None
                });
            }

            foreach (MMOActionBarSlotSaveData savedSlot in savedSlots)
            {
                if (savedSlot == null || savedSlot.slotIndex < 0 || savedSlot.slotIndex >= restoredSlots.Count)
                {
                    continue;
                }

                MMOActionBarSlot slot = restoredSlots[savedSlot.slotIndex];
                slot.key = savedSlot.slotIndex < MMOActionBarPresenter.DefaultSlotCount ? savedSlot.key : UnityEngine.InputSystem.Key.None;
                if (savedSlot.bindingType == MMOActionBarSlotBindingType.Ability)
                {
                    MMOAbilityDefinition ability = ResolveAbility(savedSlot.abilityId);
                    slot.SetAbility(ability != null && abilitySystem != null && abilitySystem.KnowsAbility(ability) ? ability : null);
                }
                else if (savedSlot.bindingType is MMOActionBarSlotBindingType.Profession or MMOActionBarSlotBindingType.Disenchant)
                {
                    var job = Crafting.MMOProfession.FindProfession(savedSlot.professionId);
                    bool disenchant = savedSlot.bindingType == MMOActionBarSlotBindingType.Disenchant;
                    slot.SetProfession(job && saveData.professions?.Exists(p => p?.id == job.id) == true && (!disenchant || job.Find("disenchant") != null) ? job : null, disenchant);
                }
                else if (savedSlot.bindingType == MMOActionBarSlotBindingType.Item)
                {
                    slot.SetItem(ResolveItem(savedSlot.itemId));
                }
                else
                {
                    slot.ClearBinding();
                }
            }

            presenter.ApplySlots(restoredSlots);
        }

        private void ApplyQuests(MMOCharacterSaveData saveData, bool notifyProgress = false)
        {
            if (questLog == null || questLog.QuestCatalog == null)
            {
                return;
            }

            System.Collections.Generic.List<MMOQuestRuntimeState> restoredActive = new();
            foreach (MMOQuestStateSaveData savedState in saveData.activeQuests ?? new System.Collections.Generic.List<MMOQuestStateSaveData>())
            {
                MMOQuestDefinition quest = questLog.QuestCatalog.FindById(savedState.questId);
                if (quest == null)
                {
                    continue;
                }

                MMOQuestRuntimeState runtimeState = new(quest);
                runtimeState.SetTracked(savedState.tracked);
                runtimeState.RestoreProgress(savedState.objectiveIds, savedState.objectiveProgress,
                    savedState.creditedTargets, savedState.legacyCounters);
                restoredActive.Add(runtimeState);
            }

            System.Collections.Generic.List<MMOQuestDefinition> restoredCompleted = new();
            foreach (string questId in saveData.completedQuestIds ?? new System.Collections.Generic.List<string>())
            {
                MMOQuestDefinition quest = questLog.QuestCatalog.FindById(questId);
                if (quest != null && !restoredCompleted.Contains(quest))
                {
                    restoredCompleted.Add(quest);
                }
            }

            questLog.RestoreState(restoredActive, restoredCompleted, ResolveItem(saveData.pendingUsableItemId), notifyProgress);
        }

        private void ApplyCharacterVisuals(MMOPlayableRace race, MMOCharacterArchetypeDefinition archetype)
        {
            if (MMORealmConfiguration.IsServerProcess) return;
            Transform visualRoot = transform.Find("Capsule Visual");
            Renderer renderer = visualRoot != null
                ? visualRoot.GetComponentInChildren<Renderer>(true)
                : GetComponentInChildren<Renderer>(true);

            Transform targetTransform = renderer != null ? renderer.transform : visualRoot;
            if (targetTransform != null)
            {
                targetTransform.localScale = GetRaceVisualScale(race);
            }

        }

        private static Vector3 GetRaceVisualScale(MMOPlayableRace race)
        {
            return race == MMOPlayableRace.Troll
                ? new Vector3(0.66f, 1.18f, 0.66f)
                : new Vector3(0.72f, 1.05f, 0.72f);
        }

        private MMOItemDefinition ResolveItem(string itemId)
        {
            return MMOItemCatalog.FindLoadedById(itemId) ?? itemCatalog?.FindById(itemId);
        }

        private void ApplyCharacterAppearance(MMOCharacterSaveData saveData)
        {
            if (MMORealmConfiguration.IsServerProcess) return;
            appearanceCatalog ??= Resources.Load<MMOCharacterAppearanceCatalog>("RPGClone/Character_Appearance_Catalog");
            MMOCharacterAppearanceVisuals appearanceVisuals = GetComponent<MMOCharacterAppearanceVisuals>()
                ?? gameObject.AddComponent<MMOCharacterAppearanceVisuals>();
            appearanceVisuals.Configure(
                appearanceCatalog,
                saveData != null ? saveData.headStyleId : string.Empty,
                saveData != null ? saveData.faceId : string.Empty,
                saveData != null ? saveData.hairstyleId : string.Empty,
                saveData != null ? saveData.hairColorId : string.Empty);
        }

        private MMOAbilityDefinition ResolveAbility(string abilityId)
        {
            return abilityCatalog != null ? abilityCatalog.FindById(abilityId) : null;
        }

        private void ApplyProgression(MMOCharacterArchetypeDefinition archetype, int savedLevel)
        {
            identity.SetLevel(1);
            for (int level = 2; level <= Mathf.Max(1, savedLevel); level++)
            {
                identity.SetLevel(level);
                identity.ApplyStatGrowth(archetype.Progression != null ? archetype.Progression.GetStatGainsForLevel(level) : null, false);
            }

            identity.RestoreResources();
        }

        private void LearnArchetypeAbilities(MMOCharacterArchetypeDefinition archetype)
        {
            if (abilitySystem == null || archetype == null)
            {
                return;
            }

            foreach (MMOAbilityDefinition ability in archetype.StartingAbilities)
            {
                abilitySystem.LearnAbility(ability);
            }

            abilitySystem.LearnAbility(archetype.RacialAbility);
            abilitySystem.LearnAbility(archetype.ClassAbility);
        }

        private void FillActionBar()
        {
            ResolveActionBar()?.FillEmptySlotsFromKnownAbilities();
        }

        private MMOActionBarPresenter ResolveActionBar()
        {
            if (actionBar == null)
            {
                actionBar = FindAnyObjectByType<MMOActionBarPresenter>();
            }

            return actionBar;
        }
    }
}
