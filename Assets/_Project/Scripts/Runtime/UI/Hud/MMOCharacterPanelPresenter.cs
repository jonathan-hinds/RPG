using System.Collections.Generic;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Services;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class MMOCharacterPanelPresenter : MonoBehaviour
    {
        [SerializeField] private bool autoBuild = true;
        [SerializeField] private MMOCharacterIdentity character;
        [SerializeField] private MMOCharacterEquipment equipment;
        [SerializeField] private MMOInventoryContainer inventory;

        private Text nameText;
        private Text levelText;
        private Text baseStatsValuesText;
        private Text combatStatsValuesText;
        private MMOCharacterBuffController buffController;
        private RectTransform leftSlots;
        private RectTransform rightSlots;
        private RectTransform bottomSlots;
        private Image portraitIcon;
        private MMOHudGraphic crest;
        private MMOCharacterModelView model;
        private sealed class Tab
        {
            internal string Title;
            internal MMOHudGraphic.Shape Icon;
            internal MMOHudGraphic Plate;
            internal System.Action<bool> Show;
            internal System.Action Tick;
        }

        private readonly List<Tab> tabs = new();
        private Tab selected, skillsTab;
        private MMOStandardWindow characterWindow;

        private static readonly Vector2 EquipmentSlotSize = new(42f, 42f);
        private static readonly Vector2 WeaponSlotSize = new(42f, 42f);
        private const float EquipmentSlotSpacing = 6f;
        private const float WeaponSlotSpacing = 8f;

        private static readonly MMOEquipmentSlotType[] LeftColumnSlots =
        {
            MMOEquipmentSlotType.Head,
            MMOEquipmentSlotType.Neck,
            MMOEquipmentSlotType.Shoulders,
            MMOEquipmentSlotType.Shirt,
            MMOEquipmentSlotType.Chest,
            MMOEquipmentSlotType.Waist,
            MMOEquipmentSlotType.Legs,
            MMOEquipmentSlotType.Feet
        };

        private static readonly MMOEquipmentSlotType[] RightColumnSlots =
        {
            MMOEquipmentSlotType.Wrists,
            MMOEquipmentSlotType.Hands,
            MMOEquipmentSlotType.Finger1,
            MMOEquipmentSlotType.Finger2,
            MMOEquipmentSlotType.Trinket1,
            MMOEquipmentSlotType.Trinket2,
            MMOEquipmentSlotType.Back,
            MMOEquipmentSlotType.Tabard
        };

        private static readonly MMOEquipmentSlotType[] BottomSlots =
        {
            MMOEquipmentSlotType.MainHand,
            MMOEquipmentSlotType.OffHand,
            MMOEquipmentSlotType.Ranged
        };

        private void Awake()
        {
            ResolveReferences();
            if (autoBuild)
            {
                BuildIfNeeded();
            }

            Refresh();
        }

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            if (tabs.Count > 0) Select(tabs[0]);
            Unsubscribe();
        }

        public void Configure(MMOCharacterIdentity newCharacter, MMOCharacterEquipment newEquipment)
        {
            Unsubscribe();
            character = newCharacter;
            equipment = newEquipment;
            BuildIfNeeded();
            Refresh();
            Subscribe();
        }

        public void Toggle()
        {
            gameObject.SetActive(!gameObject.activeSelf);
            if (gameObject.activeSelf)
            {
                Refresh();
            }
        }

        internal void ToggleSkills()
        {
            if (gameObject.activeSelf && selected != null && selected == skillsTab)
                gameObject.SetActive(false);
            else
            {
                gameObject.SetActive(true);
                if (skillsTab != null) Select(skillsTab);
            }
        }

        private void ResolveReferences()
        {
            if (character == null)
            {
                MMOGameplaySessionService.LocalPlayer.TryGetComponent(out character);
            }

            if (equipment == null)
            {
                MMOGameplaySessionService.LocalPlayer.TryGetComponent(out equipment);
            }

            if (inventory == null)
            {
                MMOGameplaySessionService.LocalPlayer.TryGetComponent(out inventory);
            }
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled) return;
            if (character != null)
            {
                character.Changed -= OnCharacterChanged;
                character.Changed += OnCharacterChanged;
                character.BuffControllerReady -= BindBuffs;
                if (character.TryGetComponent(out MMOCharacterBuffController controller)) BindBuffs(controller);
                else character.BuffControllerReady += BindBuffs;
            }

            if (equipment != null)
            {
                equipment.Changed -= OnEquipmentChanged;
                equipment.Changed += OnEquipmentChanged;
            }
        }

        private void BindBuffs(MMOCharacterBuffController controller)
        {
            character.BuffControllerReady -= BindBuffs;
            if (buffController) buffController.BuffsChanged -= OnBuffsChanged;
            buffController = controller;
            buffController.BuffsChanged += OnBuffsChanged;
            statsPending = true;
        }

        private void Unsubscribe()
        {
            if (buffController) buffController.BuffsChanged -= OnBuffsChanged;
            buffController = null;
            if (character != null)
            {
                character.Changed -= OnCharacterChanged;
                character.BuffControllerReady -= BindBuffs;
            }

            if (equipment != null)
            {
                equipment.Changed -= OnEquipmentChanged;
            }
        }

        // A realm result can change level, several stats and equipment in one pass.
        // Recreate the slot widgets once, after the final notification.
        private bool refreshPending, statsPending;
        private void OnBuffsChanged(MMOCharacterBuffController controller) => statsPending = true;
        private void OnCharacterChanged(MMOCharacterIdentity changedCharacter) => refreshPending = true;
        private void OnEquipmentChanged(MMOCharacterEquipment changedEquipment) => refreshPending = true;

        private void LateUpdate()
        {
            selected?.Tick?.Invoke();
            if (tabs.Count > 0 && selected != tabs[0]) return;
            if (refreshPending) Refresh();
            else if (statsPending) RefreshStats();
        }

        private Tab AddTab(string title, MMOHudGraphic.Shape icon, System.Action<bool> show, System.Action tick = null)
        {
            var button = MMOUiFactory.CreateTextButton(title + " Tab", transform, "", new(46, 46), Color.clear);
            MMOHudStyle.Place(button.transform, new(1, 1), 44, -62 - tabs.Count * 50, 46, 46);
            MMOHudStyle.ButtonIcon(button, icon, title, 26);
            var tab = new Tab { Title = title, Icon = icon, Show = show, Tick = tick,
                Plate = MMOHudStyle.Draw(button.transform, MMOHudGraphic.Shape.Button) };
            tabs.Add(tab);
            button.onClick.AddListener(() => Select(tab));
            return tab;
        }

        private void Select(Tab tab)
        {
            if (selected == tab) return;
            selected?.Show(false);
            selected?.Plate.SetShape(MMOHudGraphic.Shape.Card);
            selected = tab;
            tab.Plate.SetShape(MMOHudGraphic.Shape.SelectedCard);
            characterWindow.SetTitle(tab.Title);
            MMOHudStyle.Draw(transform, MMOHudGraphic.Shape.Shield).SetShape(tab.Icon);
            tab.Show(true);
        }

        private void BuildIfNeeded()
        {
            if (nameText != null)
            {
                return;
            }

            bool hasAuthoredLayout = MMOStandardWindow.HasAuthoredWindowLayout(gameObject);
            if (!hasAuthoredLayout && transform.childCount > 0)
            {
                MMOUiFactory.DestroyChildren(transform);
            }

            RectTransform root = (RectTransform)transform;
            if (!hasAuthoredLayout)
            {
                MMOStandardWindow.ApplySecondaryPlacement(root);
            }

            MMOStandardWindow window = MMOStandardWindow.Ensure(gameObject, "Character", () => gameObject.SetActive(false));
            RectTransform content = window.ContentRoot;

            RectTransform paperDoll = window.FindRect("Paper Doll");
            if (paperDoll == null)
            {
                paperDoll = MMOUiFactory.CreateRect("Paper Doll", content);
                paperDoll.anchorMin = new Vector2(0.5f, 0.5f);
                paperDoll.anchorMax = new Vector2(0.5f, 0.5f);
                paperDoll.pivot = new Vector2(0.5f, 0.5f);
                paperDoll.anchoredPosition = new Vector2(0f, 52f);
                paperDoll.sizeDelta = new Vector2(168f, 250f);
            }

            if (paperDoll.Find("Portrait") == null)
            {
                Image portrait = MMOUiFactory.CreateImage("Portrait", paperDoll, new Color(0.09f, 0.07f, 0.052f, 0.92f), false);
                MMOUiFactory.Stretch(portrait.rectTransform);
            }

            nameText = window.FindText("Name");
            if (nameText == null)
            {
                nameText = MMOUiFactory.CreateText("Name", paperDoll, 17, FontStyle.Bold, TextAnchor.UpperCenter);
                nameText.rectTransform.anchorMin = new Vector2(0f, 1f);
                nameText.rectTransform.anchorMax = new Vector2(1f, 1f);
                nameText.rectTransform.pivot = new Vector2(0.5f, 1f);
                nameText.rectTransform.anchoredPosition = new Vector2(0f, -12f);
                nameText.rectTransform.sizeDelta = new Vector2(0f, 28f);
            }

            levelText = window.FindText("Level");
            if (levelText == null)
            {
                levelText = MMOUiFactory.CreateText("Level", paperDoll, 13, FontStyle.Bold, TextAnchor.UpperCenter);
                levelText.rectTransform.anchorMin = new Vector2(0f, 1f);
                levelText.rectTransform.anchorMax = new Vector2(1f, 1f);
                levelText.rectTransform.pivot = new Vector2(0.5f, 1f);
                levelText.rectTransform.anchoredPosition = new Vector2(0f, -40f);
                levelText.rectTransform.sizeDelta = new Vector2(0f, 22f);
            }

            baseStatsValuesText = window.FindText("Base Stats Values") ?? window.FindText("Stats");
            if (baseStatsValuesText == null)
            {
                baseStatsValuesText = MMOUiFactory.CreateText("Base Stats Values", content, 10, FontStyle.Normal, TextAnchor.UpperRight);
                baseStatsValuesText.rectTransform.anchorMin = new Vector2(0f, 0f);
                baseStatsValuesText.rectTransform.anchorMax = new Vector2(0f, 0f);
                baseStatsValuesText.rectTransform.pivot = new Vector2(0f, 0f);
                baseStatsValuesText.rectTransform.anchoredPosition = new Vector2(145f, 28f);
                baseStatsValuesText.rectTransform.sizeDelta = new Vector2(48f, 96f);
            }

            combatStatsValuesText = window.FindText("Combat Stats Values") ?? window.FindText("Combat Stats");
            if (combatStatsValuesText == null)
            {
                combatStatsValuesText = MMOUiFactory.CreateText("Combat Stats Values", content, 10, FontStyle.Normal, TextAnchor.UpperRight);
                combatStatsValuesText.rectTransform.anchorMin = new Vector2(1f, 0f);
                combatStatsValuesText.rectTransform.anchorMax = new Vector2(1f, 0f);
                combatStatsValuesText.rectTransform.pivot = new Vector2(1f, 0f);
                combatStatsValuesText.rectTransform.anchoredPosition = new Vector2(-24f, 28f);
                combatStatsValuesText.rectTransform.sizeDelta = new Vector2(58f, 96f);
            }

            leftSlots = window.FindRect("Left Slots") ?? CreateSlotColumn(content, "Left Slots", new Vector2(10f, -18f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            rightSlots = window.FindRect("Right Slots") ?? CreateSlotColumn(content, "Right Slots", new Vector2(-10f, -18f), new Vector2(1f, 1f), new Vector2(1f, 1f));
            bottomSlots = window.FindRect("Bottom Slots");
            if (bottomSlots == null)
            {
                bottomSlots = MMOUiFactory.CreateRect("Bottom Slots", content);
                bottomSlots.anchorMin = new Vector2(0.5f, 1f);
                bottomSlots.anchorMax = new Vector2(0.5f, 1f);
                bottomSlots.pivot = new Vector2(0.5f, 1f);
                bottomSlots.anchoredPosition = new Vector2(0f, -318f);
                bottomSlots.sizeDelta = new Vector2(142f, 42f);
            }
            if (MMOWindowStyle.Active)
            {
                // Three additional rows per column. The window scales to the available viewport.
                root.sizeDelta = MMOStandardWindow.WindowSize + new Vector2(0, 51);
                StyleCharacter(content, paperDoll);
                characterWindow = window;
                MMOStatisticsPage statistics = null;
                MMOSkillsPage skills = null;
                AddTab("Character", MMOHudGraphic.Shape.Shield, content.gameObject.SetActive);
                AddTab("Statistics", MMOHudGraphic.Shape.Scroll,
                    open => (statistics ??= new MMOStatisticsPage(transform)).SetVisible(open, character),
                    () => statistics.Tick(character));
                skillsTab = AddTab("Skills", MMOHudGraphic.Shape.Hammer,
                    open => (skills ??= new MMOSkillsPage(transform)).SetVisible(open, character),
                    () => skills.Tick(character));
                Select(tabs[0]);
            }
        }

        private void StyleCharacter(RectTransform content, RectTransform paperDoll)
        {
            Vector2 top = new(.5f, 1);
            MMOHudStyle.Place(leftSlots, Vector2.up, 0, 0, 44, 380);
            MMOHudStyle.Place(rightSlots, Vector2.one, 0, 0, 44, 380);
            MMOHudStyle.Place(bottomSlots, top, 0, -331, 148, 44);
            MMOHudStyle.Place(paperDoll, top, 0, 0, 290, 313);
            MMOWindowStyle.Panel(paperDoll, MMOHudGraphic.Shape.Card, false);
            MMOHudStyle.Place(nameText.transform, top, 0, -7, 268, 32);
            MMOHudStyle.Lettering(nameText, 23, MMOHudStyle.Gold);
            MMOWindowStyle.Fit(nameText, 14, 23);
            MMOHudStyle.Place(levelText.transform, top, 0, -38, 268, 22);
            levelText.color = MMOWindowStyle.Muted;
            levelText.fontSize = 15;

            var portrait = paperDoll.Find("Portrait");
            MMOHudStyle.Place(portrait, top, 0, -104, 164, 164);
            MMOHudStyle.ClearImage(portrait);
            MMOHudStyle.Draw(portrait, MMOHudGraphic.Shape.Compass);
            crest = MMOHudStyle.Draw(portrait, MMOHudGraphic.Shape.Crest);
            MMOHudStyle.Place(crest.transform, new(.5f, .5f), 0, 0, 128, 128);
            portraitIcon = MMOUiFactory.CreateImage("Character portrait", portrait, Color.white, false);
            portraitIcon.preserveAspect = true;
            MMOWindowStyle.Insets(portraitIcon.rectTransform, 32, 32, 32, 32);
            var viewport = MMOUiFactory.CreateRect("Character model", paperDoll);
            MMOHudStyle.Place(viewport, top, 0, -65, 276, 238);
            viewport.gameObject.layer = LayerMask.NameToLayer("UI");
            viewport.gameObject.AddComponent<RawImage>().enabled = false;
            model = viewport.gameObject.AddComponent<MMOCharacterModelView>();
            foreach (int side in new[] { -1, 1 })
            {
                var rotate = MMOUiFactory.CreateTextButton(side < 0 ? "Rotate left" : "Rotate right",
                    viewport, side < 0 ? "‹" : "›", new(28, 28), Color.clear);
                MMOHudStyle.Place(rotate.transform, new(.5f, 0), side * 113, 5, 28, 28);
                MMOWindowStyle.ButtonSkin(rotate);
                MMOWindowStyle.Fit(MMOUiFactory.FindButtonLabel(rotate), 16, 21);
                rotate.onClick.AddListener(() => model.Rotate(side * 30));
            }
            Stats("Base Stats", "ATTRIBUTES", "Strength\nAgility\nStamina\nIntellect\nSpirit\nArmor\nDR (own Lv)\nShield block\nMana per 5 s\nMove speed", 0, baseStatsValuesText);
            Stats("Combat Stats", "COMBAT", "Attack power\nMelee hit\nSwing time\nAttack speed\nCast speed\nSpell damage\nSpell healing\nCritical strike\nDodge\nThorns", 208, combatStatsValuesText);

            void Stats(string key, string caption, string names, float x, Text values)
            {
                var panel = content.Find(key + " Panel") as RectTransform ?? MMOUiFactory.CreateRect(key + " Panel", content);
                MMOHudStyle.Place(panel, Vector2.zero, x, 0, 198, 203);
                MMOWindowStyle.Panel(panel, MMOHudGraphic.Shape.Card, false);
                MMOWindowStyle.Caption(panel, caption, 12, 6, 170);
                var labels = panel.Find(key + " Labels")?.GetComponent<Text>() ??
                    MMOUiFactory.CreateText(key + " Labels", panel, 13, FontStyle.Normal, TextAnchor.UpperLeft);
                labels.text = names;
                labels.color = MMOWindowStyle.Muted;
                values.transform.SetParent(panel, false);
                values.color = MMOWindowStyle.Body;
                values.supportRichText = true;
                labels.horizontalOverflow = values.horizontalOverflow = HorizontalWrapMode.Overflow;
                labels.resizeTextForBestFit = values.resizeTextForBestFit = false;
                labels.alignment = TextAnchor.UpperLeft;
                values.alignment = TextAnchor.UpperRight;
                labels.fontSize = values.fontSize = 13;
                labels.fontStyle = values.fontStyle = FontStyle.Normal;
                labels.lineSpacing = values.lineSpacing = 1.05f;
                MMOHudStyle.Place(labels.transform, Vector2.up, 12, -31, 88, 166);
                MMOHudStyle.Place(values.transform, Vector2.one, -12, -31, 86, 166);
            }
        }

        private RectTransform CreateSlotColumn(Transform parent, string objectName, Vector2 position, Vector2 anchor, Vector2 pivot)
        {
            RectTransform column = MMOUiFactory.CreateRect(objectName, parent);
            column.anchorMin = anchor;
            column.anchorMax = anchor;
            column.pivot = pivot;
            column.anchoredPosition = position;
            column.sizeDelta = new Vector2(EquipmentSlotSize.x, LeftColumnSlots.Length * EquipmentSlotSize.y + (LeftColumnSlots.Length - 1) * EquipmentSlotSpacing);
            return column;
        }

        private void Refresh()
        {
            refreshPending = false;
            BuildIfNeeded();

            nameText.text = character != null ? character.DisplayName : "Character";
            levelText.text = character != null ? $"Level {character.Level}" : string.Empty;
            if (MMOWindowStyle.Active)
            {
                portraitIcon.sprite = character ? character.Portrait : null;
                portraitIcon.enabled = portraitIcon.sprite != null;
                crest.enabled = !portraitIcon.enabled;
                model.Show(character, portraitIcon.transform.parent.gameObject);
                if (character && character.TryGetComponent(out MMOCharacterCustomization customization))
                    levelText.text += $"   •   {customization.Race} {customization.CharacterClass}";
            }
            RefreshStats();

            MMOUiFactory.DestroyChildren(leftSlots);
            MMOUiFactory.DestroyChildren(rightSlots);
            MMOUiFactory.DestroyChildren(bottomSlots);

            IReadOnlyList<MMOEquipmentSlotType> slots = equipment != null
                ? equipment.EquipmentSlots
                : MMOCharacterEquipment.GetDefaultSlots();

            CreateSlotGroup(leftSlots, slots, LeftColumnSlots, false);
            CreateSlotGroup(rightSlots, slots, RightColumnSlots, false);
            CreateSlotGroup(bottomSlots, slots, BottomSlots, true);
        }

        private void CreateSlotGroup(Transform parent, IReadOnlyList<MMOEquipmentSlotType> availableSlots, IReadOnlyList<MMOEquipmentSlotType> orderedSlots, bool horizontal)
        {
            int visibleIndex = 0;
            for (int i = 0; i < orderedSlots.Count; i++)
            {
                MMOEquipmentSlotType slotType = orderedSlots[i];
                if (!HasSlot(availableSlots, slotType))
                {
                    continue;
                }

                CreateEquipmentSlot(parent, slotType, visibleIndex, horizontal);
                visibleIndex++;
            }
        }

        private void CreateEquipmentSlot(Transform parent, MMOEquipmentSlotType slotType, int localIndex, bool horizontal)
        {
            Image slot = MMOUiFactory.CreateImage(MMOUiFactory.FormatEnumLabel(slotType), parent, new Color(0.045f, 0.04f, 0.036f, 0.94f));
            RectTransform rectTransform = slot.rectTransform;
            rectTransform.anchorMin = new Vector2(0f, 1f);
            rectTransform.anchorMax = new Vector2(0f, 1f);
            rectTransform.pivot = new Vector2(0f, 1f);
            rectTransform.anchoredPosition = horizontal
                ? new Vector2(localIndex * (WeaponSlotSize.x + WeaponSlotSpacing), 0f)
                : new Vector2(0f, -localIndex * (EquipmentSlotSize.y + EquipmentSlotSpacing));
            rectTransform.sizeDelta = horizontal ? WeaponSlotSize : EquipmentSlotSize;

            MMOSlotView sharedSlotView = MMOSlotView.Attach(slot.gameObject);
            sharedSlotView.Present(MMOSlotPresentation.Empty(MMOSlotSkin.DefaultCategorySilhouette));

            Text label = MMOUiFactory.CreateText("Label", rectTransform, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
            MMOItemDefinition equippedItem = equipment != null ? equipment.GetEquippedItem(slotType) : null;
            label.text = equippedItem != null ? string.Empty : FormatSlotLabel(slotType, horizontal);
            label.color = new Color(0.78f, 0.7f, 0.52f, 1f);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 6;
            label.resizeTextMaxSize = 8;
            MMOUiFactory.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(4f, 2f);
            label.rectTransform.offsetMax = new Vector2(-4f, -2f);

            if (equippedItem != null)
            {
                slot.color = MMOItemIconView.GetSlotBackgroundColor(equippedItem);
                MMOItemIconView.AddToSlot(rectTransform, equippedItem);
                MMOItemTooltipTrigger.Bind(slot.gameObject, equippedItem);
            }

            MMOEquipmentSlotInteraction interaction = slot.gameObject.GetComponent<MMOEquipmentSlotInteraction>();
            if (interaction == null)
            {
                interaction = slot.gameObject.AddComponent<MMOEquipmentSlotInteraction>();
            }

            interaction.Configure(equipment, inventory, slotType);
            if (MMOWindowStyle.Active)
            {
                rectTransform.sizeDelta = new(44, 44);
                if (horizontal) rectTransform.anchoredPosition = new(localIndex * 52, 0);
                MMOHudStyle.ClearImage(slot.transform, true);
                if (equippedItem == null) sharedSlotView.Present(MMOSlotPresentation.Empty());
                MMOWindowStyle.Fit(label, 8, 11);
                label.color = MMOWindowStyle.Muted;
            }
        }

        private static bool HasSlot(IReadOnlyList<MMOEquipmentSlotType> slots, MMOEquipmentSlotType slotType)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == slotType)
                {
                    return true;
                }
            }

            return false;
        }

        private static string FormatSlotLabel(MMOEquipmentSlotType slotType, bool compact)
        {
            return slotType switch
            {
                MMOEquipmentSlotType.Shoulders => "Shldr",
                MMOEquipmentSlotType.Finger1 or MMOEquipmentSlotType.Finger2 => "Ring",
                MMOEquipmentSlotType.Trinket1 or MMOEquipmentSlotType.Trinket2 => "Trink",
                MMOEquipmentSlotType.MainHand => "Main",
                MMOEquipmentSlotType.OffHand => "Off",
                MMOEquipmentSlotType.Ranged => "Range",
                _ => MMOUiFactory.FormatEnumLabel(slotType)
            };
        }

        private void RefreshStats()
        {
            statsPending = false;
            var buffs = character ? character.GetComponent<MMOCharacterBuffController>() : null;
            baseStatsValuesText.text = FormatBaseStatValues(character, buffs);
            combatStatsValuesText.text = FormatCombatStatValues(character, buffs);
        }

        // Totals already include these bonuses. Only annotate the effective blessing.
        private static string Bonus(int amount, string unit = "") =>
            amount > 0 ? $" <color=#82E59B>(+{amount}{unit})</color>" : string.Empty;

        private static string Speed(float multiplier, float bonus) =>
            $"{multiplier * 100:0.#}%" + Bonus(Mathf.RoundToInt(bonus * 100), "%");

        private static string FormatBaseStatValues(MMOCharacterIdentity character, MMOCharacterBuffController buffs)
        {
            MMOCharacterStats stats = character != null ? character.Stats : null;
            if (stats == null)
            {
                return string.Empty;
            }

            float reduction = 100f * MMOCombatResolver.ArmorReduction(stats.Armor, character.Level);
            int block = MMOCombatResolver.GetBlockValue(character, out int blockBonus);
            return $"{stats.Strength}{Bonus(stats.totemStrength)}\n{stats.Agility}\n{stats.Stamina}\n" +
                $"{stats.Intellect}{Bonus(stats.totemIntellect)}\n{stats.Spirit}\n" +
                $"{stats.Armor}{Bonus(buffs?.TotemArmor ?? 0)}\n{reduction:0.#}%\n" +
                $"{block}{Bonus(blockBonus)}\n{stats.ManaPerFive}{Bonus(stats.totemMana)}\n" +
                Speed(stats.MovementSpeedMultiplier, buffs?.TotemMovement ?? 0);
        }

        private static string FormatCombatStatValues(MMOCharacterIdentity character, MMOCharacterBuffController buffs)
        {
            MMOCharacterStats stats = character != null ? character.Stats : null;
            if (stats == null)
            {
                return string.Empty;
            }

            var weapon = MMOCombatResolver.PreviewSwing(character, coefficient: MMOCombatResolver.OutgoingDamageMultiplier(character));
            int bonus = buffs?.CalculateMeleeAttackBonusDamage() ?? 0;
            float haste = buffs?.TotemHaste ?? 0;
            return $"{stats.AttackPower}\n{weapon.Minimum + bonus}-{weapon.Maximum + bonus}\n" +
                $"{MMOCombatResolver.GetAttackSpeed(character):0.00} s\n{Speed(stats.AttackSpeedMultiplier, haste)}\n" +
                $"{Speed(stats.CastSpeedMultiplier, haste)}\n{stats.SpellDamage}\n{stats.HealingPower}\n" +
                $"{stats.CriticalStrikeChance:0.0}%\n{stats.DodgeChance:0.0}%\n" +
                $"{buffs?.MeleeRetaliationDamage ?? 0}{Bonus(buffs?.TotemThorns ?? 0)}";
        }
    }
}
