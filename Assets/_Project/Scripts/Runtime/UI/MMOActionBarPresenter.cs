using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Services;
using RPGClone.Targeting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RPGClone.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class MMOActionBarPresenter : MonoBehaviour
    {
        public const int DefaultSlotCount = 12;

        [SerializeField] private bool autoBuild = true;
        [SerializeField, Min(1)] private int slotCount = DefaultSlotCount;
        [SerializeField] private MMOAbilitySystem abilitySystem;
        [SerializeField] private MMOInventoryContainer inventory;
        [SerializeField] private MMOAutoAttackController autoAttackController;
        [SerializeField] private MMOTargetSelectionController targetSelectionController;
        [SerializeField] private MMOGroundTargetingController groundTargetingController;
        [SerializeField] private List<MMOActionBarSlot> slots = new();

        private readonly List<Button> buttons = new();
        private readonly List<MMOSlotView> sharedSlotViews = new();
        private readonly List<MMOActionBarSlotView> slotViews = new();
        private readonly List<MMOAbilityTooltipTrigger> tooltipTriggers = new();
        private MMOAbilityDefinition displayedAttack;
        private MMOAbilityDefinition shownTracking;
        private MMOAbilityDefinition Tracking => abilitySystem &&
            abilitySystem.TryGetComponent(out Crafting.MMOCrafting crafting) ? crafting.Tracked?.trackingAbility : null;
        private readonly List<(MMOAbilityDefinition ability, MMOSlotView view)> stanceSlots = new();

        public IReadOnlyList<MMOActionBarSlot> Slots => slots;

        private void Awake()
        {
            ResolveReferences();
            if (autoBuild)
            {
                BuildIfNeeded();
            }

            Refresh();
        }

        private MMOInventoryContainer subscribed;
        private bool inventoryDirty;
        internal void ForgetProfession(Crafting.MMOProfession job)
        {
            if (!job) return;
            foreach (var slot in slots)
                if (slot != null && (slot.profession == job || job.trackingAbility && slot.ability == job.trackingAbility))
                    slot.ClearBinding();
            inventoryDirty = true;
            if (job == Crafting.MMOProfession.Enchanting) MMOEnchantTarget.Cancel();
        }

        private void InventoryChanged() => inventoryDirty = true;
        private void OnDisable()
        {
            if (subscribed) subscribed.Changed -= InventoryChanged;
            subscribed = null;
        }

        private void Update()
        {
            if (!inventory && abilitySystem) inventory = abilitySystem.GetComponent<MMOInventoryContainer>();
            if (subscribed != inventory)
            {
                if (subscribed) subscribed.Changed -= InventoryChanged;
                subscribed = inventory;
                if (subscribed) subscribed.Changed += InventoryChanged;
                inventoryDirty = true;
            }
            Keyboard keyboard = MMOMailPresenter.Typing ? null : Keyboard.current;
            for (int i = 0; keyboard != null && i < slots.Count; i++)
            {
                Key key = slots[i].key;
                if (key != Key.None && keyboard[key].wasPressedThisFrame)
                {
                    ActivateSlot(i);
                }
            }

            if (inventoryDirty || shownTracking != Tracking || displayedAttack != autoAttackController?.ActiveAttack)
                Refresh();
            else
                UpdateCooldowns();
        }

        public void Configure(
            MMOAbilitySystem newAbilitySystem,
            MMOAutoAttackController newAutoAttackController,
            MMOTargetSelectionController newTargetSelectionController,
            IReadOnlyList<MMOActionBarSlot> newSlots)
        {
            abilitySystem = newAbilitySystem;
            autoAttackController = newAutoAttackController;
            targetSelectionController = newTargetSelectionController;
            if (abilitySystem != null)
            {
                inventory = abilitySystem.GetComponent<MMOInventoryContainer>();
            }

            slots = newSlots != null ? new List<MMOActionBarSlot>(newSlots) : new List<MMOActionBarSlot>();
            slotCount = Mathf.Max(DefaultSlotCount, slots.Count);
            EnsureSlotState();
            BuildIfNeeded();
            Refresh();
        }

        public void ActivateSlot(int index)
        {
            if (index < 0 || index >= slots.Count)
            {
                return;
            }

            MMOAbilityDefinition ability = slots[index].ability;
            MMOItemDefinition item = slots[index].item;
            if (slots[index].profession && abilitySystem)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas) MMOCraftingPresenter.Open(canvas.rootCanvas.transform, abilitySystem.GetComponent<Crafting.MMOCrafting>(),
                    slots[index].profession, slots[index].Disenchant);
                return;
            }
            if (ability == null && item == null)
            {
                return;
            }

            if (item != null)
            {
                MMOInventoryItemUseService.TryUseItem(inventory, item);
                return;
            }

            MMOCharacterIdentity target = targetSelectionController != null ? targetSelectionController.CurrentTarget : null;
            if (ability.IsAutoAttack && autoAttackController != null)
            {
                autoAttackController.ToggleAutoAttack(target, ability);
                return;
            }

            if (ability.RequiresGroundTarget)
            {
                ResolveGroundTargetingController();
                groundTargetingController?.BeginTargeting(abilitySystem, ability);
                return;
            }

            abilitySystem?.TryUseAbility(ability, target, out _);
        }

        public void FillEmptySlotsFromKnownAbilities()
        {
            if (abilitySystem == null)
            {
                return;
            }

            EnsureSlotState();
            foreach (MMOAbilityDefinition ability in abilitySystem.KnownAbilities)
            {
                if (ability == null || ability.IsStance || SlotsContain(ability))
                {
                    continue;
                }

                for (int i = 0; i < slots.Count; i++)
                {
                    if (!slots[i].IsEmpty)
                    {
                        continue;
                    }

                    slots[i].SetAbility(ability);
                    break;
                }
            }

            Refresh();
        }

        public void ApplySlots(IReadOnlyList<MMOActionBarSlot> newSlots)
        {
            slots = newSlots != null ? new List<MMOActionBarSlot>(newSlots) : new List<MMOActionBarSlot>();
            slotCount = Mathf.Max(DefaultSlotCount, slots.Count);
            EnsureSlotState();
            BuildIfNeeded();
            Refresh();
        }

        private bool SlotsContain(MMOAbilityDefinition ability)
        {
            foreach (MMOActionBarSlot slot in slots)
            {
                if (slot.bindingType == MMOActionBarSlotBindingType.Ability && slot.ability == ability)
                {
                    return true;
                }
            }

            return false;
        }

        public bool BeginSlotDrag(int index, PointerEventData eventData, Transform owner)
        {
            if (index < 0 || index >= slots.Count)
            {
                return false;
            }

            MMOActionBarSlot slot = slots[index];
            if (slot == null || slot.IsEmpty)
            {
                return false;
            }

            MMOGameTooltipPresenter.HideTooltip();
            if (slot.profession)
                return MMOProfessionDrag.Begin(slot.profession, slot.Disenchant, eventData, owner, this, index);
            string label = slot.bindingType == MMOActionBarSlotBindingType.Item
                ? slot.item.DisplayName
                : slot.ability.DisplayName;
            Sprite icon = slot.bindingType == MMOActionBarSlotBindingType.Item
                ? slot.item.Icon
                : slot.ability.Icon;
            MMOSlotDragPayload payload = slot.bindingType == MMOActionBarSlotBindingType.Item
                ? MMOSlotDragPayload.ActionBarItem(slot.item, this, index)
                : MMOSlotDragPayload.AbilityBinding(slot.ability, this, index);

            return MMOSlotDragState.BeginDrag(
                payload,
                eventData,
                owner,
                label,
                icon);
        }

        public bool CanAcceptDrop(int targetIndex, MMOSlotDragPayload payload)
        {
            return payload.IsValid && (!payload.Ability || !payload.Ability.IsStance)
                && targetIndex >= 0
                && targetIndex < slots.Count
                && (payload.Profession || (payload.Category is MMOSlotContentCategory.Ability
                    or MMOSlotContentCategory.Item
                    or MMOSlotContentCategory.Equipment
                && (payload.Ability != null || payload.Item != null)));
        }

        public void ClearDraggedBinding(int index, MMOSlotDragPayload payload)
        {
            if (!payload.IsValid || payload.SourceActionBar != this || payload.SourceSlotIndex != index
                || index < 0 || index >= slots.Count) return;
            var slot = slots[index];
            if (slot.ability != payload.Ability || slot.item != payload.Item || slot.profession != payload.Profession) return;
            slot.ClearBinding();
            BindingChanged();
        }

        private void BindingChanged()
        {
            Refresh();
            if (Multiplayer.MMONetcodeSessionService.IsClientOnly
                && MMOGameplaySessionService.LocalPlayer.TryGetComponent(out CharacterSelection.MMOCharacterPersistenceAgent owner))
                _ = owner.SaveCurrentCharacterAsync();
        }

        public void AcceptDrop(int targetIndex, MMOSlotDragPayload payload)
        {
            if (!CanAcceptDrop(targetIndex, payload))
            {
                return;
            }

            if (payload.FromActionBar && payload.SourceActionBar == this)
            {
                if (payload.SourceSlotIndex == targetIndex)
                {
                    return;
                }

                SwapSlotBindings(targetIndex, payload.SourceSlotIndex);
            }
            else
            {
                if (payload.Profession) slots[targetIndex].SetProfession(payload.Profession, payload.Disenchant);
                else if (payload.Item != null)
                {
                    slots[targetIndex].SetItem(payload.Item);
                }
                else
                {
                    slots[targetIndex].SetAbility(payload.Ability);
                }
            }

            BindingChanged();
        }

        private void ResolveReferences()
        {
            if (abilitySystem == null || inventory == null)
            {
                MMOGameplaySessionService.LocalPlayer.TryGetComponent(out MMOAbilitySystem resolvedAbilitySystem);
                MMOGameplaySessionService.LocalPlayer.TryGetComponent(out MMOInventoryContainer resolvedInventory);
                MMOGameplaySessionService.LocalPlayer.TryGetComponent(out MMOAutoAttackController resolvedAutoAttackController);

                abilitySystem ??= resolvedAbilitySystem;
                inventory ??= resolvedInventory;
                autoAttackController ??= resolvedAutoAttackController;
            }

            if (autoAttackController == null)
            {
                MMOGameplaySessionService.LocalPlayer.TryGetComponent(out autoAttackController);
            }

            if (targetSelectionController == null)
            {
                targetSelectionController = FindAnyObjectByType<MMOTargetSelectionController>();
            }

            ResolveGroundTargetingController();
        }

        private void ResolveGroundTargetingController()
        {
            if (groundTargetingController != null)
            {
                return;
            }

            groundTargetingController = FindAnyObjectByType<MMOGroundTargetingController>();
            if (groundTargetingController == null)
            {
                groundTargetingController = gameObject.AddComponent<MMOGroundTargetingController>();
            }
        }

        private void SwapSlotBindings(int firstIndex, int secondIndex)
        {
            if (firstIndex < 0 || firstIndex >= slots.Count || secondIndex < 0 || secondIndex >= slots.Count)
            {
                return;
            }

            MMOActionBarSlot first = slots[firstIndex];
            MMOActionBarSlot second = slots[secondIndex];
            var temp = new MMOActionBarSlot();
            temp.CopyBindingFrom(first);
            first.CopyBindingFrom(second);
            second.CopyBindingFrom(temp);
        }

        private void BuildIfNeeded()
        {
            EnsureSlotState();

            bool hasAuthoredLayout = transform.childCount > 0;
            RectTransform root = (RectTransform)transform;
            if (!hasAuthoredLayout && !MMOHudStyle.Enabled)
            {
                Vector2 requiredSize = new(52f * DefaultSlotCount + 8f, slotCount > DefaultSlotCount ? 108f : 56f);
                root.sizeDelta = new Vector2(
                    Mathf.Max(root.sizeDelta.x, requiredSize.x),
                    Mathf.Max(root.sizeDelta.y, requiredSize.y));
                MMOPanelSkin.ApplyActionBar(gameObject);
            }

            ResolveAuthoredSlotButtons();

            if (MMOHudStyle.Enabled)
            {
                MMOPanelSkin.ApplyActionBar(gameObject);
                MMOHudStyle.Draw(root, MMOHudGraphic.Shape.Tray).transform.SetAsFirstSibling();
            }

            for (int i = 0; i < buttons.Count; i++)
            {
                buttons[i].gameObject.SetActive(i < slotCount);
                if (i < slotViews.Count)
                {
                    slotViews[i].Configure(this, i);
                }
            }
        }

        private void ResolveAuthoredSlotButtons()
        {
            for (int index = buttons.Count; index < slotCount; index++)
            {
                Transform existing = transform.Find($"Action Slot {index + 1}");
                if (existing == null)
                {
                    CreateSlotButton(index);
                    continue;
                }

                RegisterSlotButton(existing.gameObject, index, false);
            }
        }

        private void CreateSlotButton(int index)
        {
            GameObject buttonObject = new($"Action Slot {index + 1}", typeof(RectTransform));
            buttonObject.transform.SetParent(transform, false);
            RegisterSlotButton(buttonObject, index, true);
        }

        private void RegisterSlotButton(GameObject buttonObject, int index, bool applyDefaultLayout)
        {
            RectTransform rectTransform = (RectTransform)buttonObject.transform;
            if (applyDefaultLayout)
            {
                rectTransform.anchorMin = new Vector2(0f, 0.5f);
                rectTransform.anchorMax = new Vector2(0f, 0.5f);
                rectTransform.pivot = new Vector2(0f, 0.5f);
                rectTransform.anchoredPosition = new Vector2(6f + (index % DefaultSlotCount) * 52f, slotCount > DefaultSlotCount ? -26f + index / DefaultSlotCount * 52f : 0f);
                rectTransform.sizeDelta = new Vector2(48f, 48f);
            }

            Image background = buttonObject.GetComponent<Image>();
            bool createdBackground = background == null;
            if (createdBackground)
            {
                background = buttonObject.AddComponent<Image>();
            }

            if ((applyDefaultLayout || createdBackground) && background.sprite == null)
            {
                background.color = new Color(1f, 1f, 1f, 0.001f);
            }

            Button button = buttonObject.GetComponent<Button>() ?? buttonObject.AddComponent<Button>();
            button.onClick.RemoveAllListeners();
            int capturedIndex = index;
            button.onClick.AddListener(() => ActivateSlot(capturedIndex));

            MMOActionBarSlotView slotView = buttonObject.GetComponent<MMOActionBarSlotView>()
                ?? buttonObject.AddComponent<MMOActionBarSlotView>();
            slotView.Configure(this, index);
            MMOSlotView sharedSlotView = MMOSlotView.Attach(buttonObject);
            if (MMOHudStyle.Enabled)
            {
                button.transition = Selectable.Transition.None;
                sharedSlotView.UseHudStyle();
                int col = index % MMOHudStyle.Columns;
                int row = index / MMOHudStyle.Columns;
                MMOHudStyle.Place(rectTransform, Vector2.zero,
                    12 + col * MMOHudStyle.ActionStride, 8 + row * MMOHudStyle.ActionStride,
                    MMOHudStyle.ActionSize, MMOHudStyle.ActionSize);
            }
            sharedSlotView.Present(MMOSlotPresentation.Empty());
            MMOAbilityTooltipTrigger tooltipTrigger = buttonObject.GetComponent<MMOAbilityTooltipTrigger>()
                ?? buttonObject.AddComponent<MMOAbilityTooltipTrigger>();

            buttons.Add(button);
            sharedSlotViews.Add(sharedSlotView);
            slotViews.Add(slotView);
            tooltipTriggers.Add(tooltipTrigger);
        }

        private void Refresh()
        {
            BuildIfNeeded();
            inventoryDirty = false;
            shownTracking = Tracking;
            displayedAttack = autoAttackController?.ActiveAttack;
            for (int i = 0; i < slots.Count; i++)
            {
                MMOActionBarSlot slot = slots[i];
                MMOAbilityDefinition ability = slot.ability;
                MMOItemDefinition item = slot.item;
                bool hasAbility = slot.bindingType == MMOActionBarSlotBindingType.Ability && ability != null;
                bool hasItem = slot.bindingType == MMOActionBarSlotBindingType.Item && item != null;
                string keybinding = slots[i].key == Key.None ? string.Empty : GetKeyLabel(slots[i].key);
                bool active = hasAbility && (ability == shownTracking || ability == displayedAttack);
                MMOSlotPresentation presentation;
                var jobTooltip = buttons[i].GetComponent<MMOProfessionTooltipTrigger>();
                if (slot.profession && !jobTooltip) jobTooltip = buttons[i].gameObject.AddComponent<MMOProfessionTooltipTrigger>();
                if (jobTooltip) jobTooltip.Configure(slot.profession, abilitySystem ? abilitySystem.GetComponent<Crafting.MMOCrafting>() : null, slot.Disenchant);
                if (slot.profession)
                {
                    presentation = new MMOSlotPresentation(icon: slot.Disenchant ? slot.profession.Find("disenchant").Icon : slot.profession.icon,
                        secondaryText: keybinding);
                }
                else if (hasItem)
                {
                    int quantity = inventory != null ? inventory.CountItem(item) : 0;
                    presentation = MMOItemSlotAdapter.Present(item, quantity, false, keybinding, quantity == 0, item.MaxStackSize > 1 || quantity != 1);
                }
                else if (hasAbility)
                {
                    presentation = MMOAbilitySlotAdapter.Present(ability, keybinding, active);
                }
                else
                {
                    presentation = new MMOSlotPresentation(secondaryText: keybinding);
                }

                sharedSlotViews[i].Present(presentation);
                buttons[i].interactable = true;
                tooltipTriggers[i].Configure(hasAbility ? ability : null);
                MMOItemTooltipTrigger itemTooltip = buttons[i].GetComponent<MMOItemTooltipTrigger>();
                if (hasItem)
                {
                    MMOItemTooltipTrigger.Bind(buttons[i].gameObject, item);
                }
                else if (itemTooltip != null)
                {
                    itemTooltip.Configure(null);
                }
            }

            UpdateCooldowns();
        }

        private void UpdateStances(Buffs.MMOCharacterBuffController buffs)
        {
            int index = 0;
            if (abilitySystem && abilitySystem.TryGetComponent(out MMOCharacterCustomization character) &&
                character.CharacterClass == MMOPlayableClass.Warrior)
            {
                var known = abilitySystem.KnownAbilities;
                for (int i = 0; i < known.Count; i++)
                {
                    var stance = known[i];
                    if (!stance || !stance.IsStance) continue;
                    if (stanceSlots.Count == index)
                    {
                        const float size = MMOHudStyle.ActionSize - 10;
                        var rect = MMOUiFactory.CreateRect($"Stance {index + 1}", transform);
                        MMOHudStyle.Place(rect, Vector2.up, 12 + index * (size + 4), size + 3, size, size);
                        rect.gameObject.AddComponent<Image>().color = Color.clear;
                        var button = rect.gameObject.AddComponent<Button>();
                        button.transition = Selectable.Transition.None;
                        var slot = MMOSlotView.Attach(rect.gameObject);
                        if (MMOHudStyle.Enabled) slot.UseHudStyle();
                        rect.gameObject.AddComponent<MMOAbilityTooltipTrigger>();
                        stanceSlots.Add((null, slot));
                    }
                    var (bound, view) = stanceSlots[index];
                    if (bound != stance)
                    {
                        var button = view.GetComponent<Button>();
                        button.onClick.RemoveAllListeners();
                        button.onClick.AddListener(() => abilitySystem.TryUseAbility(stance, null, out _));
                        view.GetComponent<MMOAbilityTooltipTrigger>().Configure(stance);
                        stanceSlots[index] = (stance, view);
                    }
                    index++;
                    bool active = buffs && buffs.Stance == stance;
                    view.UpdateAbility(stance, active, active || abilitySystem.CanUseOnBar(stance, null));
                    float remaining = abilitySystem.GetCooldownRemaining(stance);
                    view.SetCooldown(abilitySystem.GetCooldownNormalized(stance), remaining > 0 ? FormatCooldown(remaining) : null);
                }
            }
            while (stanceSlots.Count > index)
            {
                Destroy(stanceSlots[index].view.gameObject);
                stanceSlots.RemoveAt(index);
            }
        }

        private void UpdateCooldowns()
        {
            int count = Mathf.Min(slots.Count, sharedSlotViews.Count);
            var buffs = abilitySystem ? abilitySystem.GetComponent<Buffs.MMOCharacterBuffController>() : null;
            UpdateStances(buffs);
            var target = targetSelectionController ? targetSelectionController.CurrentTarget : null;
            for (int i = 0; i < count; i++)
            {
                if (slots[i].bindingType == MMOActionBarSlotBindingType.Item)
                {
                    sharedSlotViews[i].SetItemCooldown(buffs, slots[i].item);
                    continue;
                }
                MMOAbilityDefinition ability = slots[i].ability;
                bool isAutoAttack = ability != null && ability.IsAutoAttack && autoAttackController != null && ability == autoAttackController.ActiveAttack;
                if (ability && abilitySystem)
                {
                    sharedSlotViews[i].UpdateAbility(ability, isAutoAttack || ability == shownTracking,
                        abilitySystem.CanUseOnBar(ability, target));
                }
                float remaining = abilitySystem == null
                    ? 0f
                    : isAutoAttack
                    ? autoAttackController.GetAutoAttackCooldownRemaining()
                    : abilitySystem.GetCooldownRemaining(ability);
                bool coolingDown = ability != null && remaining > 0f;
                if (!coolingDown)
                {
                    sharedSlotViews[i].SetCooldown(0f, null);
                    continue;
                }

                float normalized = isAutoAttack
                    ? autoAttackController.GetAutoAttackCooldownNormalized()
                    : abilitySystem.GetCooldownNormalized(ability);
                sharedSlotViews[i].SetCooldown(normalized, FormatCooldown(remaining));
            }
        }

        private void EnsureSlotState()
        {
            int minimum = MMOHudStyle.Enabled ? MMOHudStyle.Columns * MMOHudStyle.ActionRows : DefaultSlotCount;
            slotCount = Mathf.Max(minimum, slotCount);
            slots ??= new List<MMOActionBarSlot>();
            while (slots.Count < slotCount)
            {
                slots.Add(new MMOActionBarSlot());
            }

            for (int i = DefaultSlotCount; i < slots.Count; i++) if (slots[i] != null) slots[i].key = Key.None;
            foreach (MMOActionBarSlot slot in slots)
            {
                if (slot == null)
                {
                    continue;
                }

                if (slot.profession && slot.bindingType is MMOActionBarSlotBindingType.Profession or MMOActionBarSlotBindingType.Disenchant)
                    continue;
                if (slot.bindingType == MMOActionBarSlotBindingType.Empty)
                {
                    if (slot.ability != null)
                    {
                        slot.bindingType = MMOActionBarSlotBindingType.Ability;
                    }
                    else if (slot.item != null)
                    {
                        slot.bindingType = MMOActionBarSlotBindingType.Item;
                    }
                }

                if (slot.bindingType == MMOActionBarSlotBindingType.Ability)
                {
                    slot.item = null;
                }
                else if (slot.bindingType == MMOActionBarSlotBindingType.Item)
                {
                    slot.ability = null;
                }
                else
                {
                    slot.ClearBinding();
                }
            }
        }

        private static string GetKeyLabel(Key key)
        {
            if (MMOHudStyle.Enabled)
            {
                if (key == Key.Minus) return "-";
                if (key == Key.Equals) return "=";
            }
            string value = key.ToString();
            return value.StartsWith("Digit") ? value["Digit".Length..] : value;
        }

        internal static string FormatCooldown(float seconds)
        {
            return seconds >= 10f ? Mathf.CeilToInt(seconds).ToString() : seconds.ToString("0.0");
        }

    }
}
