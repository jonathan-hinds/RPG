using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Quests;
using RPGClone.Services;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class MMOCastBarPresenter : MonoBehaviour
    {
        [SerializeField] private MMOAbilitySystem abilitySystem;
        [SerializeField] private MMOInteractionCastController interactionCastController;
        [SerializeField] private bool autoBuild = true;

        private Image fill;
        private Text label;
        private CanvasGroup canvasGroup;
        private MMOAbilityDefinition currentAbility;
        private string currentInteractionLabel;
        private bool currentAbilityIsChanneled;

        private void Awake()
        {
            ResolveAbilitySystem();
            if (autoBuild)
            {
                BuildIfNeeded();
            }

            SetVisible(false);
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(MMOAbilitySystem newAbilitySystem)
        {
            Configure(newAbilitySystem, null);
        }

        public void Configure(MMOAbilitySystem newAbilitySystem, MMOInteractionCastController newInteractionCastController)
        {
            Unsubscribe();
            abilitySystem = newAbilitySystem;
            interactionCastController = newInteractionCastController;
            BuildIfNeeded();
            Subscribe();
        }

        private void ResolveAbilitySystem()
        {
            if (abilitySystem != null && interactionCastController != null)
            {
                return;
            }

            MMOGameplaySessionService.LocalPlayer.TryGetComponent(out MMOAbilitySystem resolvedAbilitySystem);
            MMOGameplaySessionService.LocalPlayer.TryGetComponent(out MMOInteractionCastController resolvedInteractionCastController);

            abilitySystem ??= resolvedAbilitySystem;
            interactionCastController ??= resolvedInteractionCastController;
        }

        private void Subscribe()
        {
            if (abilitySystem == null && interactionCastController == null)
            {
                return;
            }

            if (abilitySystem != null)
            {
                abilitySystem.CastStarted -= OnCastStarted;
                abilitySystem.CastProgressed -= OnCastProgressed;
                abilitySystem.CastInterrupted -= OnCastInterrupted;
                abilitySystem.CastCompleted -= OnCastCompleted;
                abilitySystem.CastStarted += OnCastStarted;
                abilitySystem.CastProgressed += OnCastProgressed;
                abilitySystem.CastInterrupted += OnCastInterrupted;
                abilitySystem.CastCompleted += OnCastCompleted;
            }

            if (interactionCastController != null)
            {
                interactionCastController.CastStarted -= OnInteractionCastStarted;
                interactionCastController.CastProgressed -= OnInteractionCastProgressed;
                interactionCastController.CastInterrupted -= OnInteractionCastInterrupted;
                interactionCastController.CastCompleted -= OnInteractionCastCompleted;
                interactionCastController.CastStarted += OnInteractionCastStarted;
                interactionCastController.CastProgressed += OnInteractionCastProgressed;
                interactionCastController.CastInterrupted += OnInteractionCastInterrupted;
                interactionCastController.CastCompleted += OnInteractionCastCompleted;
            }
        }

        private void Unsubscribe()
        {
            if (abilitySystem != null)
            {
                abilitySystem.CastStarted -= OnCastStarted;
                abilitySystem.CastProgressed -= OnCastProgressed;
                abilitySystem.CastInterrupted -= OnCastInterrupted;
                abilitySystem.CastCompleted -= OnCastCompleted;
            }

            if (interactionCastController != null)
            {
                interactionCastController.CastStarted -= OnInteractionCastStarted;
                interactionCastController.CastProgressed -= OnInteractionCastProgressed;
                interactionCastController.CastInterrupted -= OnInteractionCastInterrupted;
                interactionCastController.CastCompleted -= OnInteractionCastCompleted;
            }
        }

        private void BuildIfNeeded()
        {
            RectTransform root = (RectTransform)transform;
            root.anchorMin = new Vector2(0.5f, 0f);
            root.anchorMax = new Vector2(0.5f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, 142f);
            root.sizeDelta = new Vector2(360f, 28f);

            if (fill != null && label != null)
            {
                return;
            }

            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            MMOUiFactory.DestroyChildren(transform);
            Image background = MMOUiFactory.CreateImage("Background", transform, new Color(0.025f, 0.02f, 0.015f, 0.92f), false);
            MMOUiFactory.Stretch(background.rectTransform);

            fill = MMOUiFactory.CreateImage("Fill", transform, new Color(0.95f, 0.62f, 0.18f, 0.95f), false);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            label = MMOUiFactory.CreateText("Label", transform, 14, FontStyle.Bold, TextAnchor.MiddleCenter);
            MMOUiFactory.Stretch(label.rectTransform);
        }

        private Crafting.MMOCrafting crafting;
        private int shownCrafts;
        private string craftId;
        private float workDuration;

        private void Update()
        {
            if (!abilitySystem || !label) return;
            if (!crafting) crafting = abilitySystem.GetComponent<Crafting.MMOCrafting>();
            var active = crafting ? crafting.Activity : null;
            if (active == null || active.crafts <= 0)
            {
                if (craftId != null && currentAbility == null && string.IsNullOrEmpty(currentInteractionLabel)) Hide();
                craftId = null;
                return;
            }
            string work = !string.IsNullOrEmpty(active.gathering) ? active.gathering :
                string.IsNullOrEmpty(active.recipe) ? active.profession : active.recipe;
            if (craftId != work || shownCrafts != active.crafts)
            {
                craftId = work;
                shownCrafts = active.crafts;
                var job = Crafting.MMOProfession.FindProfession(active.profession);
                var recipe = job?.Find(active.recipe);
                workDuration = Mathf.Max(.01f, active.duration);
                string name = !string.IsNullOrEmpty(active.gathering) ? $"Gathering {active.gathering}" :
                    recipe?.output.DisplayName ?? job?.displayName;
                label.text = shownCrafts > 1 ? $"{name}  ({shownCrafts} left)" : name;
            }
            SetVisible(true);
            SetFill(1f - crafting.SecondsLeft / workDuration);
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Multiplayer.MMORealmCommands.Send("craft.cancel");
        }

        private void OnCastStarted(MMOAbilitySystem system, MMOAbilityDefinition ability, MMOCharacterIdentity target, float duration)
        {
            currentAbility = ability;
            currentInteractionLabel = string.Empty;
            currentAbilityIsChanneled = ability != null && ability.IsChanneled;
            SetVisible(true);
            label.text = ability != null ? ability.DisplayName : "Casting";
            SetFill(currentAbilityIsChanneled ? 1f : 0f);
        }

        private void OnCastProgressed(MMOAbilitySystem system, MMOAbilityDefinition ability, MMOCharacterIdentity target, float normalizedProgress)
        {
            if (ability != currentAbility)
            {
                return;
            }

            SetFill(currentAbilityIsChanneled ? 1f - normalizedProgress : normalizedProgress);
        }

        private void OnCastInterrupted(MMOAbilitySystem system, MMOAbilityDefinition ability, MMOCharacterIdentity target, string reason)
        {
            Hide();
        }

        private void OnCastCompleted(MMOAbilitySystem system, MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            Hide();
        }

        private void OnInteractionCastStarted(MMOInteractionCastController controller, string castLabel, float duration)
        {
            currentAbility = null;
            currentInteractionLabel = castLabel;
            currentAbilityIsChanneled = false;
            SetVisible(true);
            label.text = castLabel;
            SetFill(0f);
        }

        private void OnInteractionCastProgressed(MMOInteractionCastController controller, string castLabel, float normalizedProgress)
        {
            if (castLabel != currentInteractionLabel)
            {
                return;
            }

            SetFill(normalizedProgress);
        }

        private void OnInteractionCastInterrupted(MMOInteractionCastController controller, string castLabel, string reason)
        {
            Hide();
        }

        private void OnInteractionCastCompleted(MMOInteractionCastController controller, string castLabel)
        {
            Hide();
        }

        private void Hide()
        {
            currentAbility = null;
            currentInteractionLabel = string.Empty;
            currentAbilityIsChanneled = false;
            SetFill(0f);
            SetVisible(false);
        }

        private void SetFill(float normalized)
        {
            if (fill == null)
            {
                return;
            }

            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }
}
