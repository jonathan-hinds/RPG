using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class MMOCombatFeedbackPresenter : MonoBehaviour
    {
        [SerializeField] private MMOAbilitySystem playerAbilitySystem;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Color outgoingDamageColor = new(1f, 0.82f, 0.2f, 1f);
        [SerializeField] private Color incomingDamageColor = new(1f, 0.18f, 0.12f, 1f);
        [SerializeField] private Color healingColor = new(0.2f, 1f, 0.35f, 1f);
        [SerializeField] private Color missColor = new(0.78f, 0.78f, 0.78f, 1f);
        [SerializeField] private Color blockColor = new(0.48f, 0.72f, 1f, 1f);
        [SerializeField] private Color errorColor = new(1f, 0.08f, 0.04f, 1f);
        [SerializeField, Min(0.2f)] private float floatingTextLifetime = 1.15f;
        [SerializeField, Min(0.2f)] private float errorTextLifetime = 1.45f;
        [SerializeField, Min(0f)] private float verticalScreenDrift = 58f;
        [SerializeField, Min(0f)] private float repeatedErrorThrottleSeconds = 0.75f;

        private readonly List<MMOCombatant> subscribedCombatants = new();
        private readonly List<FloatingEntry> activeEntries = new();
        private readonly Stack<Text> textPool = new();
        private RectTransform canvasRect;
        private MMOCharacterIdentity playerIdentity;
        private string lastErrorMessage;
        private float lastErrorTime;
        private static Font cachedFont;

        private void Awake()
        {
            canvasRect = (RectTransform)transform;
            ResolveReferences();
        }

        private void OnEnable()
        {
            SubscribePlayerAbilitySystem();
            MMOCombatant.CombatantEnabled -= OnCombatantEnabled;
            MMOCombatant.CombatantEnabled += OnCombatantEnabled;
            MMOCombatant.CombatantDisabled -= OnCombatantDisabled;
            MMOCombatant.CombatantDisabled += OnCombatantDisabled;
            SubscribeExistingCombatants();
        }

        private void OnDisable()
        {
            MMOCombatant.CombatantEnabled -= OnCombatantEnabled;
            MMOCombatant.CombatantDisabled -= OnCombatantDisabled;
            if (playerAbilitySystem != null)
            {
                playerAbilitySystem.AbilityFailed -= OnAbilityFailed;
            }

            foreach (MMOCombatant combatant in subscribedCombatants)
            {
                if (combatant == null)
                {
                    continue;
                }

                combatant.Damaged -= OnCombatantDamaged;
                combatant.Healed -= OnCombatantHealed;
                combatant.Missed -= OnCombatantMissed;
                combatant.Blocked -= OnCombatantBlocked;
            }

            subscribedCombatants.Clear();
        }

        private void Update()
        {
            UpdateEntries();
        }

        public void Configure(MMOAbilitySystem newPlayerAbilitySystem, Camera newWorldCamera)
        {
            if (playerAbilitySystem != null)
            {
                playerAbilitySystem.AbilityFailed -= OnAbilityFailed;
            }

            playerAbilitySystem = newPlayerAbilitySystem;
            worldCamera = newWorldCamera;
            ResolvePlayerIdentity();

            if (isActiveAndEnabled)
            {
                SubscribePlayerAbilitySystem();
            }
        }

        private void ResolveReferences()
        {
            if (worldCamera == null)
            {
                worldCamera = RPGClone.Services.MMORuntimeSceneReferences.MainCamera;
            }

            if (playerAbilitySystem == null)
            {
                if (RPGClone.Services.MMORuntimeSceneReferences.TryGetPlayerComponent(out MMOAbilitySystem resolvedAbilitySystem))
                {
                    playerAbilitySystem = resolvedAbilitySystem;
                }
            }

            ResolvePlayerIdentity();
        }

        private void ResolvePlayerIdentity()
        {
            playerIdentity = playerAbilitySystem != null ? playerAbilitySystem.Identity : null;
            if (playerIdentity == null)
            {
                if (RPGClone.Services.MMORuntimeSceneReferences.TryGetPlayerComponent(out MMOCharacterIdentity resolvedIdentity))
                {
                    playerIdentity = resolvedIdentity;
                }
            }
        }

        private void SubscribePlayerAbilitySystem()
        {
            if (playerAbilitySystem == null)
            {
                return;
            }

            playerAbilitySystem.AbilityFailed -= OnAbilityFailed;
            playerAbilitySystem.AbilityFailed += OnAbilityFailed;
        }

        private void SubscribeExistingCombatants()
        {
            foreach (MMOCombatant combatant in MMOCombatant.ActiveCombatants)
            {
                SubscribeCombatant(combatant);
            }
        }

        private void OnCombatantEnabled(MMOCombatant combatant)
        {
            SubscribeCombatant(combatant);
        }

        private void OnCombatantDisabled(MMOCombatant combatant)
        {
            if (combatant == null)
            {
                return;
            }

            combatant.Damaged -= OnCombatantDamaged;
            combatant.Healed -= OnCombatantHealed;
            combatant.Missed -= OnCombatantMissed;
            combatant.Blocked -= OnCombatantBlocked;
            subscribedCombatants.Remove(combatant);
        }

        private void SubscribeCombatant(MMOCombatant combatant)
        {
            if (combatant == null || subscribedCombatants.Contains(combatant))
            {
                return;
            }

            combatant.Damaged += OnCombatantDamaged;
            combatant.Healed += OnCombatantHealed;
            combatant.Missed += OnCombatantMissed;
            combatant.Blocked += OnCombatantBlocked;
            subscribedCombatants.Add(combatant);
        }

        private void OnAbilityFailed(MMOAbilitySystem source, MMOAbilityDefinition ability, MMOCharacterIdentity target, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            if (message == lastErrorMessage && Time.time - lastErrorTime < repeatedErrorThrottleSeconds)
            {
                return;
            }

            lastErrorMessage = message;
            lastErrorTime = Time.time;
            SpawnScreenText(message, errorColor, new Vector2(0f, 205f), errorTextLifetime, 0f);
        }

        private void OnCombatantDamaged(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability, int amount)
        {
            if (target == null || target.Identity == null)
            {
                return;
            }

            Color color = target.Identity == playerIdentity ? incomingDamageColor : outgoingDamageColor;
            if (amount == 0) SpawnWorldText(target.transform, "Absorb", blockColor, floatingTextLifetime);
            else SpawnWorldText(target.transform, amount.ToString(), color, floatingTextLifetime);
        }

        private void OnCombatantHealed(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability, int amount)
        {
            if (target == null)
            {
                return;
            }

            SpawnWorldText(target.transform, $"+{amount}", healingColor, floatingTextLifetime);
        }

        private void OnCombatantMissed(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability)
        {
            Transform anchor = target != null ? target.transform : source != null ? source.transform : null;
            if (anchor != null)
            {
                SpawnWorldText(anchor, "Miss", missColor, floatingTextLifetime);
            }
        }

        private void OnCombatantBlocked(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability, int amount)
        {
            if (target != null)
            {
                SpawnWorldText(target.transform, $"Block {amount}", blockColor, floatingTextLifetime);
            }
        }

        private void SpawnWorldText(Transform target, string message, Color color, float lifetime)
        {
            Text text = GetText();
            text.text = message;
            text.color = color;
            text.fontSize = 28;

            activeEntries.Add(new FloatingEntry(
                text,
                target,
                new Vector3(0f, 2.25f, 0f),
                Vector2.zero,
                new Vector2(Random.Range(-18f, 18f), verticalScreenDrift),
                color,
                lifetime,
                Time.time));
        }

        private void SpawnScreenText(string message, Color color, Vector2 anchoredPosition, float lifetime, float drift)
        {
            Text text = GetText();
            text.text = message;
            text.color = color;
            text.fontSize = 20;

            activeEntries.Add(new FloatingEntry(
                text,
                null,
                Vector3.zero,
                anchoredPosition,
                new Vector2(0f, drift),
                color,
                lifetime,
                Time.time));
        }

        private void UpdateEntries()
        {
            for (int i = activeEntries.Count - 1; i >= 0; i--)
            {
                FloatingEntry entry = activeEntries[i];
                float age = Time.time - entry.StartTime;
                float normalizedAge = Mathf.Clamp01(age / entry.Lifetime);
                if (normalizedAge >= 1f)
                {
                    Recycle(entry.Text);
                    activeEntries.RemoveAt(i);
                    continue;
                }

                Vector2 basePosition = entry.ScreenPosition;
                if (entry.Target != null)
                {
                    basePosition = WorldToCanvasPosition(entry.Target.position + entry.WorldOffset);
                }

                entry.RectTransform.anchoredPosition = basePosition + entry.Drift * normalizedAge;
                Color color = entry.Color;
                color.a = Mathf.SmoothStep(1f, 0f, normalizedAge);
                entry.Text.color = color;
            }
        }

        private Vector2 WorldToCanvasPosition(Vector3 worldPosition)
        {
            if (worldCamera == null)
            {
                worldCamera = RPGClone.Services.MMORuntimeSceneReferences.MainCamera;
            }

            if (worldCamera == null)
            {
                return Vector2.zero;
            }

            Vector2 screenPosition = worldCamera.WorldToScreenPoint(worldPosition);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPosition,
                null,
                out Vector2 localPosition);
            return localPosition;
        }

        private Text GetText()
        {
            Text text = textPool.Count > 0 ? textPool.Pop() : CreateText();
            text.gameObject.SetActive(true);
            text.transform.SetAsLastSibling();
            return text;
        }

        private Text CreateText()
        {
            GameObject textObject = new("Combat Text", typeof(RectTransform));
            textObject.transform.SetParent(transform, false);

            RectTransform rectTransform = (RectTransform)textObject.transform;
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = new Vector2(360f, 64f);

            Text text = textObject.AddComponent<Text>();
            text.font = GetFont();
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.supportRichText = false;

            Shadow shadow = textObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.88f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        private void Recycle(Text text)
        {
            text.gameObject.SetActive(false);
            textPool.Push(text);
        }

        private static Font GetFont()
        {
            if (cachedFont != null)
            {
                return cachedFont;
            }

            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (cachedFont == null)
            {
                cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Segoe UI", "Liberation Sans" }, 24);
            }

            return cachedFont;
        }

        private sealed class FloatingEntry
        {
            public readonly Text Text;
            public readonly RectTransform RectTransform;
            public readonly Transform Target;
            public readonly Vector3 WorldOffset;
            public readonly Vector2 ScreenPosition;
            public readonly Vector2 Drift;
            public readonly Color Color;
            public readonly float Lifetime;
            public readonly float StartTime;

            public FloatingEntry(
                Text text,
                Transform target,
                Vector3 worldOffset,
                Vector2 screenPosition,
                Vector2 drift,
                Color color,
                float lifetime,
                float startTime)
            {
                Text = text;
                RectTransform = text.rectTransform;
                Target = target;
                WorldOffset = worldOffset;
                ScreenPosition = screenPosition;
                Drift = drift;
                Color = color;
                Lifetime = lifetime;
                StartTime = startTime;
            }
        }
    }
}
