using System;
using System.Collections.Generic;
using RPGClone.Animation;
using RPGClone.Characters;
using RPGClone.Crafting;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Player;
using RPGClone.Quests;
using RPGClone.Services;
using RPGClone.UI;
using RPGClone.Vfx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RPGClone.Loot
{
    [DefaultExecutionOrder(250)]
    public sealed class MMOLootableCorpse : MonoBehaviour, IMMOLootSource, IMMORemoteLootSource
    {
        [SerializeField] private List<MMOItemStack> loot = new();
        [SerializeField, Min(1f)] private float interactionDistance = 5f;
        [SerializeField] private LayerMask interactionMask = ~0;

        private ParticleSystem sparkle;
        private MMOCorpseLootState corpseLootState;
        private MMOItemDefinition skinYield;
        internal readonly MMOGatherReservation SkinReservation = new();
        public string KillId => corpseLootState?.corpseId;
        public bool HasSkin => corpseLootState?.HasSkin == true;
        public int SkinningLevel => corpseLootState?.skinningLevel ?? 0;
        private MMOPersonalLootState pendingLocalLootUpdate;

        public event Action<MMOLootableCorpse> LootEmptied;
        public event Action<MMOLootableCorpse> AllPersonalLootEmptied;
        public string DisplayName => "Corpse";
        public IReadOnlyList<MMOItemStack> Loot => loot;
        public bool HasLoot => loot.Exists(stack => stack != null && !stack.IsEmpty);

        private void Awake()
        {
            EnsureSparkle();
            RefreshSparkle();
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.wasPressedThisFrame || RPGClone.UI.MMOEnchantTarget.BlocksClick)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Vector2 pointerPosition = mouse.position.ReadValue();
            if (corpseLootState == null || !TryGetComponent(out MMOEnemyController enemy) ||
                !enemy.IsCorpse || !IsPointerOverThisCorpse(pointerPosition)) return;
            if (HasPersonalLootForLocalPlayer()) MMOLootWindowPresenter.Open(this, pointerPosition);
            else if (CanSkinLocally(out _))
                MMORealmCommands.Send("corpse.skin", corpseLootState.enemySpawnId, choice: corpseLootState.corpseId);
        }

        private bool CanSkinLocally(out MMOCrafting skills)
        {
            skills = null;
            return HasSkin && corpseLootState.CanSkin(ResolveLocalCharacterId(), corpseLootState.corpseId)
                && MMOGameplaySessionService.LocalPlayer.TryGetComponent(out skills)
                && skills.Get(MMOProfession.Skinning) != null;
        }

        public string SkinningHint()
        {
            if (!CanSkinLocally(out var skills)) return null;
            int skill = skills.Get(MMOProfession.Skinning).WorkingRank;
            string color = MMOSkinningTable.DifficultyColor(SkinningLevel, skill, MMOProfession.Skinning.cap);
            int required = MMOSkinningTable.Required(SkinningLevel);
            string hint = $"<color=#{color}>Skinnable</color>";
            if (skill < required) return $"{hint}  (Requires Skinning {required})";
            return skills.GetComponent<MMOInventoryContainer>().CountItem(MMOSkinningTable.Current.knife) > 0
                ? hint + "  (Right-click)" : hint + "\n<color=#ff5050>Requires Skinning Knife</color>";
        }

        internal bool TrySkin(MMORealmActor actor, string killId, bool complete, out MMOItemDefinition result, out string failure)
        {
            result = null;
            failure = "This corpse is no longer available for skinning.";
            if (!MMOGameplaySessionService.IsHostAuthority || !actor || corpseLootState == null ||
                !corpseLootState.CanSkin(actor.CharacterId, killId) ||
                !TryGetComponent(out MMOEnemyController enemy) || !enemy.IsCorpse) return false;
            if ((actor.transform.position - transform.position).sqrMagnitude > interactionDistance * interactionDistance)
            {
                failure = "Move closer to skin this beast.";
                return false;
            }
            var table = MMOSkinningTable.Current;
            var bags = actor.GetComponent<MMOInventoryContainer>();
            var owner = actor.GetComponent<MMOCrafting>();
            if (SkinReservation.HeldByOther(owner) || complete && !SkinReservation.HeldBy(owner)) return false;
            int skill = owner.Get(MMOProfession.Skinning)?.WorkingRank ?? 0;
            if (!table) return false;
            // Keep the same roll across cancellations and full-bag retries for this kill.
            if (!skinYield) skinYield = table.Yield(SkinningLevel, UnityEngine.Random.Range(0, 100));
            if (!table.CanGather(SkinningLevel, skill, bags, skinYield, out failure, checkSpace: complete)) return false;
            result = skinYield;
            if (complete)
            {
                using (bags.BeginUpdate())
                {
                    if (!bags.TryAddItem(skinYield, 1, out _)) { failure = "Your bags are full."; return false; }
                    corpseLootState.skinned = true;
                }
                MMOPersonalLootService.PublishCorpseLoot(corpseLootState);
                if (!HasAnyPersonalLoot()) AllPersonalLootEmptied?.Invoke(this);
            }
            return true;
        }

        public void SetLoot(IEnumerable<MMOItemStack> newLoot)
        {
            pendingLocalLootUpdate = null;
            string localCharacterId = ResolveLocalCharacterId();
            corpseLootState = new MMOCorpseLootState
            {
                sessionId = MMOGameplaySessionService.SessionId,
                corpseId = gameObject.name,
                enemySpawnId = gameObject.name
            };
            MMOPersonalLootState personalState = new()
            {
                characterId = localCharacterId,
                participantId = MMOGameplaySessionService.LocalPlayer.ParticipantId
            };
            if (newLoot != null)
            {
                foreach (MMOItemStack stack in newLoot)
                {
                    if (stack != null && !stack.IsEmpty)
                    {
                        personalState.items.Add(new MMOPersonalLootItemState(stack));
                    }
                }
            }

            personalState.looted = !personalState.HasLoot;
            corpseLootState.personalLoot.Add(personalState);
            RefreshVisibleLoot();
            RefreshSparkle();
        }

        public void SetPersonalLoot(MMOCorpseLootState newCorpseLootState)
        {
            if (corpseLootState?.corpseId != newCorpseLootState?.corpseId) skinYield = null;
            corpseLootState = Clone(newCorpseLootState);
            RefreshVisibleLoot();
            RefreshSparkle();
        }

        public void ApplyPersonalLootSnapshot(MMOCorpseLootState snapshot)
        {
            if (corpseLootState != null && corpseLootState.revision > 0 &&
                (snapshot == null || snapshot.revision <= corpseLootState.revision)) return;
            bool hadAnyLoot = HasAnyPersonalLoot();
            MMOCorpseLootState snapshotToApply = Clone(snapshot);
            ReconcilePendingLocalLoot(snapshotToApply);
            SetPersonalLoot(snapshotToApply);
            if (hadAnyLoot && !HasAnyPersonalLoot())
            {
                AllPersonalLootEmptied?.Invoke(this);
            }
        }

        public MMOCorpseLootState CreatePersonalLootSnapshot()
        {
            return Clone(corpseLootState);
        }

        public bool HasAnyPersonalLoot()
        {
            return corpseLootState != null && corpseLootState.HasAnyUnlootedItems();
        }

        public bool HasPersonalLootForLocalPlayer()
        {
            RefreshVisibleLoot();
            return HasLoot;
        }

        public bool IsCorpseLootSnapshot(string enemySpawnId)
        {
            return corpseLootState != null && corpseLootState.enemySpawnId == enemySpawnId;
        }

        public void ClearLoot()
        {
            loot.Clear();
            corpseLootState = null;
            skinYield = null;
            pendingLocalLootUpdate = null;
            RefreshSparkle();
        }

        public bool TryLootToPlayer()
        {
            return MMOInteractionContext.TryCreateForLocalPlayer(out MMOInteractionContext context)
                && TryLootToInventory(context.Inventory);
        }

        public bool TryLootToInventory(MMOInventoryContainer inventory)
        {
            RefreshVisibleLoot();
            if (inventory == null || !HasLoot)
            {
                return false;
            }

            bool changed = false;
            for (int i = loot.Count - 1; i >= 0; i--)
            {
                changed |= TryLootStackToInventory(i, inventory);
            }

            return changed;
        }

        public async System.Threading.Tasks.Task<bool> TryLootAsync(MMOInventoryContainer inventory, int? index)
        {
            if (!RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(inventory))
                return index.HasValue ? TryLootStackToInventory(index.Value, inventory) : TryLootToInventory(inventory);
            if (corpseLootState == null) return false;
            string killId = corpseLootState.corpseId;
            int last = index ?? loot.Count - 1;
            int first = index ?? 0;
            bool changed = false;
            for (int slot = last; slot >= first; slot--)
            {
                if (corpseLootState?.corpseId != killId || !await RPGClone.Multiplayer.MMORealmMessages.SendAndWaitAsync(new RPGClone.Multiplayer.MMORealmCommand
                    { kind = "corpse.loot", id = corpseLootState.enemySpawnId, choice = killId, index = slot })) break;
                changed = true;
                if (corpseLootState?.corpseId != killId) break;
                foreach (MMOCorpseLootState snapshot in RPGClone.Multiplayer.MMOSharedSessionState.GetCorpseLootSnapshots(MMOGameplaySessionService.SessionId))
                    if (snapshot.enemySpawnId == corpseLootState.enemySpawnId) { ApplyPersonalLootSnapshot(snapshot); break; }
            }
            return changed;
        }

        public bool TryLootStackToInventory(int index, MMOInventoryContainer inventory)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(inventory))
                return corpseLootState != null && RPGClone.Multiplayer.MMORealmCommands.Send("corpse.loot", corpseLootState.enemySpawnId, index, choice: corpseLootState.corpseId);
            RefreshVisibleLoot();
            if (inventory == null || index < 0 || index >= loot.Count)
            {
                return false;
            }

            MMOItemStack stack = loot[index];
            if (stack == null || stack.IsEmpty)
            {
                RemoveVisibleLootIndex(index);
                RefreshSparkle();
                return false;
            }

            int originalQuantity = stack.Quantity;
            int remainingQuantity = TransferLoot(inventory, stack.Item, originalQuantity);
            if (remainingQuantity <= 0)
            {
                RemoveVisibleLootIndex(index);
            }
            else if (remainingQuantity != stack.Quantity)
            {
                stack.Configure(stack.Item, remainingQuantity);
                UpdatePersonalLootFromVisible();
            }

            RefreshAfterLootChange();
            return remainingQuantity != originalQuantity;
        }

        private void RefreshAfterLootChange()
        {
            RefreshVisibleLoot();
            RefreshSparkle();
            MMOCorpseLootState snapshot = CreatePersonalLootSnapshot();
            if (snapshot != null)
            {
                if (!MMOGameplaySessionService.IsHostAuthority)
                {
                    pendingLocalLootUpdate = Clone(GetLocalPersonalLootState());
                }

                MMOPersonalLootService.PublishCorpseLoot(snapshot);
            }

            if (!HasLoot)
            {
                LootEmptied?.Invoke(this);
            }

            if (!HasAnyPersonalLoot())
            {
                AllPersonalLootEmptied?.Invoke(this);
            }
        }

        private static int TransferLoot(MMOInventoryContainer inventory, MMOItemDefinition item, int quantity)
        {
            if (item.ItemType == MMOItemType.Currency)
            {
                var wallet = inventory.GetComponent<MMOCurrencyWallet>();
                if (!MMOGameplaySessionService.IsHostAuthority || !wallet || quantity > int.MaxValue - wallet.Copper)
                    return quantity;
                wallet.AddCopper(quantity);
                return 0;
            }

            inventory.TryAddItem(item, quantity, out int remaining);
            return remaining;
        }

        public bool TryRealmLoot(GameObject actor, string characterId, int index) => TryRealmLoot(actor, characterId, index, out _);

        public bool TryRealmLoot(GameObject actor, string characterId, int index, out string failure)
        {
            failure = null;
            if (!MMOGameplaySessionService.IsHostAuthority || actor == null || corpseLootState == null
                || (actor.transform.position - transform.position).sqrMagnitude > 36f) { failure = "Move closer to an available corpse."; return false; }
            MMOPersonalLootState personal = corpseLootState.personalLoot.Find(entry => entry != null && entry.characterId == characterId);
            MMOInventoryContainer inventory = actor.GetComponent<MMOInventoryContainer>();
            if (personal == null || personal.looted || inventory == null || index < 0 || index >= personal.items.Count)
            { failure = "This loot is no longer available to your character."; return false; }
            MMOPersonalLootItemState entry = personal.items[index];
            MMOItemDefinition item = MMOItemCatalog.FindLoadedById(entry.itemId);
            if (item == null || entry.quantity <= 0) return false;
            if (item.ItemType == MMOItemType.Quest && TryGetComponent(out MMOEnemyController enemy)
                && enemy.Definition && enemy.Definition.LootTable
                && !enemy.Definition.LootTable.CanClaimQuestDrop(item, actor.GetComponent<MMOQuestLog>(), enemy.Definition.Level))
            {
                failure = "You no longer need that quest item.";
                return false;
            }
            int remaining = TransferLoot(inventory, item, entry.quantity);
            if (remaining == entry.quantity)
            {
                failure = item.ItemType == MMOItemType.Currency ? "Cannot collect copper." : "Your inventory is full.";
                return false;
            }
            if (remaining <= 0) personal.items.RemoveAt(index);
            else entry.quantity = remaining;
            personal.looted = personal.items.Count == 0;
            MMOPersonalLootService.PublishCorpseLoot(corpseLootState);
            if (!HasAnyPersonalLoot()) AllPersonalLootEmptied?.Invoke(this);
            return true;
        }

        private void RefreshVisibleLoot()
        {
            loot.Clear();
            MMOPersonalLootState personalState = GetLocalPersonalLootState();
            if (personalState == null)
            {
                return;
            }

            List<MMOItemStack> stacks = MMOPersonalLootService.ToItemStacks(personalState);
            foreach (MMOItemStack stack in stacks)
            {
                loot.Add(stack);
            }
        }

        private void UpdatePersonalLootFromVisible()
        {
            MMOPersonalLootState personalState = GetLocalPersonalLootState();
            if (personalState == null)
            {
                return;
            }

            personalState.items.Clear();
            foreach (MMOItemStack stack in loot)
            {
                if (stack != null && !stack.IsEmpty)
                {
                    personalState.items.Add(new MMOPersonalLootItemState(stack));
                }
            }

            personalState.looted = !HasLoot;
        }

        private void RemoveVisibleLootIndex(int index)
        {
            if (index >= 0 && index < loot.Count)
            {
                loot.RemoveAt(index);
            }

            UpdatePersonalLootFromVisible();
        }

        private MMOPersonalLootState GetLocalPersonalLootState()
        {
            if (corpseLootState == null)
            {
                return null;
            }

            string characterId = ResolveLocalCharacterId();
            string participantId = MMOGameplaySessionService.LocalPlayer.ParticipantId;
            foreach (MMOPersonalLootState personalState in corpseLootState.personalLoot)
            {
                if (personalState == null)
                {
                    continue;
                }

                bool matchesCharacter = !string.IsNullOrWhiteSpace(characterId)
                    && personalState.characterId == characterId;
                bool matchesParticipant = !string.IsNullOrWhiteSpace(participantId)
                    && personalState.participantId == participantId;
                if (matchesCharacter || matchesParticipant)
                {
                    return personalState;
                }
            }

            if (string.IsNullOrWhiteSpace(characterId) && corpseLootState.personalLoot.Count == 1)
            {
                return corpseLootState.personalLoot[0];
            }

            return null;
        }

        private void ReconcilePendingLocalLoot(MMOCorpseLootState incomingSnapshot)
        {
            if (incomingSnapshot?.personalLoot == null || pendingLocalLootUpdate == null)
            {
                return;
            }

            int incomingIndex = incomingSnapshot.personalLoot.FindIndex(candidate =>
                candidate != null && candidate.characterId == pendingLocalLootUpdate.characterId);
            if (incomingIndex < 0)
            {
                return;
            }

            MMOPersonalLootState incomingPersonalLoot = incomingSnapshot.personalLoot[incomingIndex];
            if (HasNoMoreLootThan(incomingPersonalLoot, pendingLocalLootUpdate))
            {
                pendingLocalLootUpdate = null;
                return;
            }

            incomingSnapshot.personalLoot[incomingIndex] = Clone(pendingLocalLootUpdate);
        }

        private static bool HasNoMoreLootThan(MMOPersonalLootState candidate, MMOPersonalLootState baseline)
        {
            if (candidate == null || baseline == null)
            {
                return candidate == null;
            }

            Dictionary<string, int> baselineQuantities = GetLootQuantities(baseline);
            Dictionary<string, int> candidateQuantities = GetLootQuantities(candidate);
            foreach (KeyValuePair<string, int> pair in candidateQuantities)
            {
                if (!baselineQuantities.TryGetValue(pair.Key, out int baselineQuantity)
                    || pair.Value > baselineQuantity)
                {
                    return false;
                }
            }

            return true;
        }

        private static Dictionary<string, int> GetLootQuantities(MMOPersonalLootState state)
        {
            Dictionary<string, int> quantities = new(StringComparer.Ordinal);
            if (state?.items == null)
            {
                return quantities;
            }

            foreach (MMOPersonalLootItemState item in state.items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.itemId) || item.quantity <= 0)
                {
                    continue;
                }

                quantities.TryGetValue(item.itemId, out int quantity);
                quantities[item.itemId] = quantity + item.quantity;
            }

            return quantities;
        }

        private static string ResolveLocalCharacterId()
        {
            if (!string.IsNullOrWhiteSpace(MMOGameplaySessionService.LocalPlayer.CharacterId))
            {
                return MMOGameplaySessionService.LocalPlayer.CharacterId;
            }

            MMOCharacterIdentity localIdentity = MMOGameplaySessionService.LocalPlayer.Identity;
            if (localIdentity != null && MMOGameplaySessionService.Players.TryGetParticipant(localIdentity, out MMOPlayerParticipant participant))
            {
                return participant.CharacterId;
            }

            return string.Empty;
        }

        private readonly List<(SkinnedMeshRenderer skin, MeshCollider hit, Mesh mesh)> surfaces = new();
        private float nextBake, settleAt;
        private bool picking;
        private MMOHumanBandit bandit;
        private MMOPlayerEquipmentVisuals equipment;
        private bool surfacesDirty;
        private int equipmentFrame;
        private CapsuleCollider fallingBody;
        private Transform hips, head;

        // Follow the animated bones every frame without skinning the entire outfit
        // on the CPU or moving the animator root to match a transient pose.
        private bool FollowFall()
        {
            if (!fallingBody)
            {
                hips = transform.Find("Character Visual/root/root.x");
                head = hips ? hips.Find("spine_01.x/spine_02.x/neck.x/head.x") : null;
                if (!head) return false;
                var child = new GameObject("Falling body") { layer = gameObject.layer };
                child.transform.SetParent(transform, false);
                fallingBody = child.AddComponent<CapsuleCollider>();
                fallingBody.radius = .29f;
            }

            Vector3 axis = head.position - hips.position;
            Vector3 center = (head.position + hips.position) * .5f;
            fallingBody.transform.SetPositionAndRotation(center, Quaternion.FromToRotation(Vector3.up, axis));
            fallingBody.height = axis.magnitude + .52f;
            fallingBody.enabled = true;
            if (sparkle) sparkle.transform.position = center + Vector3.up * .18f;
            return true;
        }

        private void EquipmentChanged(MMOPlayerEquipmentVisuals visuals)
        {
            // Destroy retires the old armor at the end of this frame.
            equipmentFrame = Time.frameCount;
            surfacesDirty = true;
            nextBake = 0;
        }

        // The standing character colliders cannot follow a skeletal death animation.
        // Keep the same physics picking path for hover, loot and skinning.
        internal void SetCorpsePicking(bool dead, Collider[] standing)
        {
            if (dead && picking)
            {
                foreach (var body in standing) if (body) body.enabled = false;
                return;
            }
            if (dead == picking) return;
            if (!dead) { ReleaseSurfaces(); return; }
            TryGetComponent(out bandit);
            if (bandit && TryGetComponent(out equipment))
                equipment.VisualsRebuilt += EquipmentChanged;
            if (!bandit || bandit.DeathSettled || !FollowFall()) CollectSurfaces();
            picking = true;
            foreach (var body in standing) if (body) body.enabled = false;
            settleAt = Time.time + 3f;
            nextBake = 0;
        }

        private void CollectSurfaces()
        {
            surfacesDirty = false;
            foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled || !skin.sharedMesh || skin.sharedMesh.vertexCount == 0) continue;
                var child = new GameObject("Corpse surface") { layer = gameObject.layer };
                child.transform.SetParent(skin.transform, false);
                surfaces.Add((skin, child.AddComponent<MeshCollider>(), new Mesh { name = "Fallen body" }));
            }
            // Rigid props (including the training dummies) move with the renderer transform.
            if (surfaces.Count == 0 && !bandit)
            {
                foreach (var filter in GetComponentsInChildren<MeshFilter>())
                {
                    if (!filter.sharedMesh || !filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled ||
                        filter.GetComponentInParent<ParticleSystem>()) continue;
                    var child = new GameObject("Corpse surface") { layer = gameObject.layer };
                    child.transform.SetParent(filter.transform, false);
                    var hit = child.AddComponent<MeshCollider>();
                    hit.sharedMesh = filter.sharedMesh;
                    surfaces.Add((null, hit, null));
                }
            }
        }

        private void LateUpdate()
        {
            if (!picking || Time.time < nextBake) return;
            bool settled = bandit ? bandit.DeathSettled : Time.time >= settleAt;
            if (bandit && !settled && FollowFall()) return;
            if (surfacesDirty && equipmentFrame == Time.frameCount) return;
            if (fallingBody) fallingBody.enabled = false;
            // Changing grip/appearance replaces the armor renderers and their child hit meshes.
            if (surfacesDirty || surfaces.Count == 0 || surfaces.Exists(s => !s.hit || s.mesh && (!s.skin || !s.skin.enabled)))
            {
                ClearMeshes();
                CollectSurfaces();
            }
            nextBake = settled && surfaces.Count > 0 ? float.PositiveInfinity : Time.time + .12f;
            Bounds bounds = default;
            bool first = true;
            foreach (var (skin, hit, mesh) in surfaces)
            {
                if (!hit) continue;
                if (skin)
                {
                    hit.sharedMesh = null;
                    // The child collider inherits the entire rig scale (including FBX units).
                    // Compensate when baking so that scale is applied exactly once.
                    skin.BakeMesh(mesh, true);
                    mesh.RecalculateBounds();
                    hit.sharedMesh = mesh;
                }
                if (first) bounds = hit.bounds;
                else bounds.Encapsulate(hit.bounds);
                first = false;
            }
            if (first) return;
            if (TryGetComponent(out MMOCreatureAnimator driver))
                bounds.center += Vector3.up * driver.GroundCorpse(bounds);
            else if (bandit && settled)
                bounds.center += Vector3.up * bandit.GroundCorpse(bounds);
            if (sparkle) sparkle.transform.position = bounds.center + Vector3.up * bounds.extents.y * .48f;
        }

        private void OnDestroy() => ReleaseSurfaces();

        private void ReleaseSurfaces()
        {
            if (equipment) equipment.VisualsRebuilt -= EquipmentChanged;
            ClearMeshes();
            if (fallingBody) fallingBody.enabled = false;
            picking = false;
            if (sparkle) sparkle.transform.localPosition = Vector3.up * .32f;
        }

        private void ClearMeshes()
        {
            foreach (var (_, hit, mesh) in surfaces)
            {
                if (hit) { hit.enabled = false; Destroy(hit.gameObject); }
                if (mesh) Destroy(mesh);
            }
            surfaces.Clear();
        }

        private bool IsPointerOverThisCorpse(Vector2 pointerPosition)
        {
            Camera camera = MMORuntimeSceneReferences.MainCamera;
            if (camera == null)
            {
                return false;
            }

            Ray ray = camera.ScreenPointToRay(pointerPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 250f, interactionMask, QueryTriggerInteraction.Ignore)
                || hit.collider == null
                || hit.collider.GetComponentInParent<MMOLootableCorpse>() != this)
            {
                return false;
            }

            Transform playerTransform = MMOGameplaySessionService.LocalPlayer.PlayerTransform;
            Vector3 interactorPosition = playerTransform != null ? playerTransform.position : camera.transform.position;
            float sqrInteractionDistance = interactionDistance * interactionDistance;
            return (interactorPosition - transform.position).sqrMagnitude <= sqrInteractionDistance;
        }

        private void EnsureSparkle()
        {
            if (sparkle != null)
            {
                return;
            }

            Transform existing = transform.Find("Loot Sparkle");
            if (existing != null)
            {
                sparkle = existing.GetComponent<ParticleSystem>();
            }

            if (sparkle == null)
            {
                GameObject sparkleObject = new("Loot Sparkle");
                sparkleObject.transform.SetParent(transform, false);
                sparkleObject.transform.localPosition = new Vector3(0f, 1.15f, 0f);
                sparkle = sparkleObject.AddComponent<ParticleSystem>();
            }

            sparkle.transform.localPosition = new Vector3(0, .32f, 0);
            Color sparkleColor = new(1f, .86f, .49f, .98f);
            MMOWorldSparkleEffect sparkleEffect = sparkle.gameObject.GetComponent<MMOWorldSparkleEffect>()
                ?? sparkle.gameObject.AddComponent<MMOWorldSparkleEffect>();
            sparkleEffect.Configure(sparkleColor, 0.52f);
        }

        private void RefreshSparkle()
        {
            EnsureSparkle();
            RefreshVisibleLoot();
            if (sparkle == null)
            {
                return;
            }

            if (HasLoot)
            {
                sparkle.gameObject.SetActive(true);
                if (!sparkle.isPlaying)
                {
                    sparkle.Play();
                }
            }
            else
            {
                sparkle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                sparkle.gameObject.SetActive(false);
            }
        }

        private static MMOCorpseLootState Clone(MMOCorpseLootState source)
        {
            if (source == null)
            {
                return null;
            }

            MMOCorpseLootState clone = new()
            {
                sessionId = source.sessionId,
                corpseId = source.corpseId,
                revision = source.revision,
                skinningLevel = source.skinningLevel,
                skinned = source.skinned,
                enemySpawnId = source.enemySpawnId,
                updatedUtcTicks = source.updatedUtcTicks,
                personalLoot = new List<MMOPersonalLootState>()
            };

            if (source.personalLoot != null)
            {
                foreach (MMOPersonalLootState state in source.personalLoot)
                {
                    clone.personalLoot.Add(Clone(state));
                }
            }

            return clone;
        }

        private static MMOPersonalLootState Clone(MMOPersonalLootState source)
        {
            if (source == null)
            {
                return null;
            }

            MMOPersonalLootState clone = new()
            {
                characterId = source.characterId,
                participantId = source.participantId,
                looted = source.looted,
                items = new List<MMOPersonalLootItemState>()
            };
            if (source.items != null)
            {
                foreach (MMOPersonalLootItemState item in source.items)
                {
                    clone.items.Add(item == null
                        ? null
                        : new MMOPersonalLootItemState
                        {
                            itemId = item.itemId,
                            quantity = item.quantity
                        });
                }
            }

            return clone;
        }
    }
}
