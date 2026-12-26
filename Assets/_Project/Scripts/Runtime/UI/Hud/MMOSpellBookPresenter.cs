using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Services;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class MMOSpellBookPresenter : MonoBehaviour
    {
        [SerializeField] private bool autoBuild = true;
        [SerializeField] private MMOAbilitySystem abilitySystem;

        private const float TabHeight = 44f;
        private const float GridTop = TabHeight + 10f;
        private RectTransform tabBar;
        private readonly List<Button> tabs = new();
        private MMOPlayableClass? shownClass;
        private MMOSpecialization selected;
        private RectTransform abilityGrid;
        private Text emptyText;

        private void Awake()
        {
            ResolveReferences();
            if (autoBuild)
            {
                BuildIfNeeded();
            }

            Refresh();
        }

        public void Configure(MMOAbilitySystem newAbilitySystem)
        {
            abilitySystem = newAbilitySystem;
            BuildIfNeeded();
            Refresh();
        }

        public void Toggle()
        {
            gameObject.SetActive(!gameObject.activeSelf);
            if (gameObject.activeSelf)
            {
                Refresh();
            }
        }

        private void ResolveReferences()
        {
            if (abilitySystem != null)
            {
                return;
            }

            MMOGameplaySessionService.LocalPlayer.TryGetComponent(out abilitySystem);
        }

        private void BuildIfNeeded()
        {
            if (abilityGrid != null)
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
                MMOStandardWindow.ApplyDefaultPlacement(root);
            }

            MMOStandardWindow window = MMOStandardWindow.Ensure(gameObject, "Spellbook", () => gameObject.SetActive(false));
            RectTransform content = window.ContentRoot;
            tabBar = window.FindRect("Spellbook Tabs") ?? MMOUiFactory.CreateRect("Spellbook Tabs", content);
            tabBar.anchorMin = tabBar.pivot = Vector2.up;
            tabBar.anchorMax = Vector2.one;
            tabBar.anchoredPosition = Vector2.zero;
            tabBar.sizeDelta = new Vector2(0f, TabHeight);

            abilityGrid = window.FindRect("Ability Grid") ?? MMOUiFactory.CreateRect("Ability Grid", content);
            emptyText = window.FindText("Empty")
                ?? MMOUiFactory.CreateText("Empty", content, 13, FontStyle.Italic, TextAnchor.MiddleCenter);

            MMOWindowStyle.Insets(emptyText.rectTransform, 20, GridTop, 20, 20);
            emptyText.raycastTarget = false;
            if (MMOWindowStyle.Active)
            {
                // The scene installer can leave preview rows on the viewport, outside the scrolling list.
                MMOUiFactory.DestroyChildren(abilityGrid);
                abilityGrid = MMOWindowStyle.List(abilityGrid, GridTop, 0);
            }
            else
                MMOWindowStyle.Insets(abilityGrid, 10, GridTop, 10, 18);
        }

        private MMOPlayableClass? CurrentClass =>
            abilitySystem && abilitySystem.TryGetComponent(out MMOCharacterCustomization character)
                ? character.CharacterClass : null;

        private void BuildTabs(MMOPlayableClass? characterClass)
        {
            shownClass = characterClass;
            selected = MMOSpecialization.General;
            MMOUiFactory.DestroyChildren(tabBar);
            tabs.Clear();
            var categories = MMOAbilitySpecializations.ForClass(characterClass);
            for (int i = 0; i < categories.Count; ++i)
            {
                var category = categories[i];
                string title = MMOAbilitySpecializations.DisplayName(category);
                var button = MMOUiFactory.CreateTextButton(title, tabBar, title, Vector2.zero, MMOWindowStyle.Field);
                var rect = (RectTransform)button.transform;
                rect.anchorMin = new Vector2((float)i / categories.Count, 0);
                rect.anchorMax = new Vector2((float)(i + 1) / categories.Count, 1);
                rect.offsetMin = new Vector2(i == 0 ? 0 : 2, 0);
                rect.offsetMax = new Vector2(i == categories.Count - 1 ? 0 : -2, 0);
                button.targetGraphic = button.GetComponent<Image>();
                MMOWindowStyle.ActionButton(button, false);
                button.onClick.AddListener(() =>
                {
                    if (selected == category) return;
                    selected = category;
                    HighlightTab();
                    Refresh(true);
                });
                tabs.Add(button);
            }
            HighlightTab();
        }

        private void HighlightTab()
        {
            var categories = MMOAbilitySpecializations.ForClass(shownClass);
            for (int i = 0; i < tabs.Count; ++i)
            {
                bool active = categories[i] == selected;
                Button button = tabs[i];
                if (button.targetGraphic is MMOHudGraphic plate)
                    plate.SetShape(active ? MMOHudGraphic.Shape.Action : MMOHudGraphic.Shape.Button);
                else
                    button.image.color = active ? new Color32(32, 80, 85, 255) : MMOWindowStyle.Field;
                MMOUiFactory.FindButtonLabel(button).color = active ? Color.white : MMOHudStyle.Gold;
            }
        }

        private readonly List<(string id, int skill, bool disenchant)> shown = new();
        private Crafting.MMOCrafting professions;
        private Crafting.MMOProfession shownTracking;
        private readonly List<MMOAbilityDefinition> shownAbilities = new();

        private void Update()
        {
            if (!abilitySystem) return;
            var known = abilitySystem.KnownAbilities;
            if (shownClass != CurrentClass || shownAbilities.Count != known.Count) { Refresh(); return; }
            for (int i = 0; i < known.Count; ++i)
                if (shownAbilities[i] != known[i]) { Refresh(); return; }

            if (selected != MMOSpecialization.General) return;
            if (!professions) professions = abilitySystem.GetComponent<Crafting.MMOCrafting>();
            if (!professions) return;
            if (shownTracking != professions.Tracked ||
                shown.Count != professions.Progress.Count) { Refresh(); return; }
            for (int i = 0; i < shown.Count; ++i)
            {
                var entry = professions.Progress[i];
                if (shown[i] != (entry.id, entry.skill, entry.recipes.Contains("disenchant"))) { Refresh(); return; }
            }
        }

        private void Refresh(bool resetScroll = false)
        {
            BuildIfNeeded();
            var characterClass = CurrentClass;
            if (tabs.Count == 0 || shownClass != characterClass)
            {
                BuildTabs(characterClass);
                resetScroll = true;
            }
            MMOUiFactory.DestroyChildren(abilityGrid);

            int next = 0;
            shownAbilities.Clear();
            if (abilitySystem)
            {
                var known = abilitySystem.KnownAbilities;
                for (int i = 0; i < known.Count; ++i)
                    shownAbilities.Add(known[i]);
            }
            professions = abilitySystem ? abilitySystem.GetComponent<Crafting.MMOCrafting>() : null;
            shown.Clear();
            shownTracking = professions ? professions.Tracked : null;
            foreach (var ability in shownAbilities)
                if (ability && MMOAbilitySpecializations.ForAbility(shownClass, ability) == selected)
                    CreateAbilityButton(ability, next++);

            if (selected == MMOSpecialization.General && professions)
                foreach (var entry in professions.Progress)
                {
                    bool disenchant = entry.recipes.Contains("disenchant");
                    shown.Add((entry.id, entry.skill, disenchant));
                    var job = Crafting.MMOProfession.FindProfession(entry.id);
                    if (job && entry.skill > 0)
                    {
                        CreateAbilityButton(null, next++, job, entry.skill);
                        if (job == Crafting.MMOProfession.Enchanting && disenchant)
                            CreateAbilityButton(null, next++, job, entry.skill, true);
                    }
                }
            emptyText.text = $"No known abilities in {MMOAbilitySpecializations.DisplayName(selected)}";
            emptyText.gameObject.SetActive(next == 0);
            if (MMOWindowStyle.Active) MMOWindowStyle.Height(abilityGrid, ((next + 1) / 2) * 64, resetScroll);
        }

        private void CreateAbilityButton(MMOAbilityDefinition ability, int index, Crafting.MMOProfession job = null, int skill = 0, bool disenchant = false)
        {
            GameObject buttonObject = new($"Ability {index + 1}", typeof(RectTransform));
            buttonObject.transform.SetParent(abilityGrid, false);

            RectTransform rectTransform = (RectTransform)buttonObject.transform;
            int column = index % 2;
            int row = index / 2;
            rectTransform.anchorMin = new Vector2(0f, 1f);
            rectTransform.anchorMax = new Vector2(0f, 1f);
            rectTransform.pivot = new Vector2(0f, 1f);
            rectTransform.anchoredPosition = new Vector2(column * 198f, -row * 58f);
            rectTransform.sizeDelta = new Vector2(188f, 48f);

            Image background = buttonObject.AddComponent<Image>();
            background.color = new Color(0.08f, 0.065f, 0.05f, 0.95f);

            Button button = buttonObject.AddComponent<Button>();
            button.onClick.AddListener(() => MMOSlotDragState.EndDrag());

            RectTransform icon = MMOUiFactory.CreateRect("Icon", buttonObject.transform);
            icon.anchorMin = new Vector2(0f, 0.5f);
            icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0f, 0.5f);
            icon.anchoredPosition = new Vector2(5f, 0f);
            icon.sizeDelta = new Vector2(38f, 38f);
            MMOSlotView sharedSlotView = MMOSlotView.Attach(icon.gameObject);
            var tracker = Crafting.MMOProfession.Tracker(ability);
            bool active = tracker && tracker == shownTracking;
            sharedSlotView.Present(ability ? MMOAbilitySlotAdapter.Present(ability, active: active) : new MMOSlotPresentation(icon: disenchant ? job.Find("disenchant").Icon : job.icon));

            Text label = MMOUiFactory.CreateText("Name", buttonObject.transform, 12, FontStyle.Bold, TextAnchor.MiddleLeft);
            label.text = ability ? ability.DisplayName + (active ? "\nTracking" : "") : disenchant ? "Disenchant" : $"{job.displayName}\nApprentice  {skill}/{job.cap}";
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(50f, 5f);
            label.rectTransform.offsetMax = new Vector2(-8f, -5f);
            if (MMOWindowStyle.Active)
            {
                MMOHudStyle.Place(rectTransform, Vector2.up, column * 201, -row * 64, 195, 57);
                MMOWindowStyle.Row(button, active);
                MMOWindowStyle.Fit(label, 10, 14);
                label.color = active ? MMOWindowStyle.Accent : MMOWindowStyle.Body;
            }

            if (!ability)
            {
                buttonObject.AddComponent<MMOProfessionTooltipTrigger>().Configure(job, professions, disenchant);
                buttonObject.AddComponent<MMOProfessionDrag>().Configure(job, disenchant);
                if (job.gathering && !job.trackingAbility) return;
                button.onClick.AddListener(() =>
                {
                    MMOCraftingPresenter.Open(transform.parent, professions, job, disenchant);
                    gameObject.SetActive(false);
                });
                return;
            }

            if (tracker) button.onClick.AddListener(() => abilitySystem.TryUseAbility(ability, null, out _));
            if (ability.IsAutoAttack) button.onClick.AddListener(() =>
            {
                if (abilitySystem.TryGetComponent(out Combat.MMOAutoAttackController attacks))
                    attacks.ToggleSelectedAttack(ability);
            });
            MMOSpellBookAbilityView dragView = buttonObject.AddComponent<MMOSpellBookAbilityView>();
            dragView.Configure(ability, sharedSlotView);

            MMOAbilityTooltipTrigger tooltipTrigger = buttonObject.AddComponent<MMOAbilityTooltipTrigger>();
            tooltipTrigger.Configure(ability);
        }
    }
}
