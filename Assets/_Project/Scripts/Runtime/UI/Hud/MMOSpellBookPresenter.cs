using RPGClone.Abilities;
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

            abilityGrid = window.FindRect("Ability Grid");
            if (abilityGrid == null)
            {
                abilityGrid = MMOUiFactory.CreateRect("Ability Grid", content);
                abilityGrid.anchorMin = new Vector2(0f, 0f);
                abilityGrid.anchorMax = new Vector2(1f, 1f);
                abilityGrid.offsetMin = new Vector2(14f, 18f);
                abilityGrid.offsetMax = new Vector2(-14f, -18f);
            }

            emptyText = window.FindText("Empty");
            if (emptyText == null)
            {
                emptyText = MMOUiFactory.CreateText("Empty", content, 13, FontStyle.Italic, TextAnchor.MiddleCenter);
                emptyText.rectTransform.anchorMin = Vector2.zero;
                emptyText.rectTransform.anchorMax = Vector2.one;
                emptyText.rectTransform.offsetMin = new Vector2(20f, 20f);
                emptyText.rectTransform.offsetMax = new Vector2(-20f, -20f);
            }

            emptyText.text = "No known abilities";
            if (MMOWindowStyle.Active)
                abilityGrid = MMOWindowStyle.List(abilityGrid, 0, 0);
        }

        private readonly System.Collections.Generic.List<(string id, int skill)> shown = new();
        private Crafting.MMOCrafting professions;
        private Crafting.MMOProfession shownTracking;
        private int shownAbilities;

        private void Update()
        {
            if (!abilitySystem) return;
            if (!professions) professions = abilitySystem.GetComponent<Crafting.MMOCrafting>();
            if (!professions) return;
            if (shownTracking != professions.Tracked || shownAbilities != abilitySystem.KnownAbilities.Count ||
                shown.Count != professions.Progress.Count) { Refresh(); return; }
            for (int i = 0; i < shown.Count; ++i)
            {
                var entry = professions.Progress[i];
                if (shown[i] != (entry.id, entry.skill)) { Refresh(); return; }
            }
        }

        private void Refresh()
        {
            BuildIfNeeded();
            MMOUiFactory.DestroyChildren(abilityGrid);

            int abilityCount = abilitySystem != null ? abilitySystem.KnownAbilities.Count : 0;
            professions = abilitySystem ? abilitySystem.GetComponent<Crafting.MMOCrafting>() : null;
            shown.Clear();
            shownTracking = professions ? professions.Tracked : null;
            shownAbilities = abilityCount;
            int next = abilityCount;
            if (professions)
                foreach (var entry in professions.Progress)
                {
                    shown.Add((entry.id, entry.skill));
                    var job = Crafting.MMOProfession.FindProfession(entry.id);
                    if (job && entry.skill > 0)
                    {
                        CreateAbilityButton(null, next++, job, entry.skill);
                        if (job == Crafting.MMOProfession.Enchanting && entry.recipes.Contains("disenchant"))
                            CreateAbilityButton(null, next++, job, entry.skill, true);
                    }
                }
            emptyText.gameObject.SetActive(next == 0);
            if (MMOWindowStyle.Active) MMOWindowStyle.Height(abilityGrid, ((next + 1) / 2) * 64);
            for (int i = 0; i < abilityCount; i++)
            {
                MMOAbilityDefinition ability = abilitySystem.KnownAbilities[i];
                if (ability == null)
                {
                    continue;
                }

                CreateAbilityButton(ability, i);
            }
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
