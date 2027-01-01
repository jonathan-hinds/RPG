using System.Text;
using RPGClone.Quests;
using RPGClone.Services;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class MMOQuestLogPresenter : MonoBehaviour
    {
        [SerializeField] private MMOQuestLog questLog;

        private RectTransform rowsRoot;
        private readonly System.Collections.Generic.HashSet<MMOQuestDefinition> collapsed = new();

        private void Awake()
        {
            ResolveReferences();
            BuildIfNeeded();
            Refresh();
        }

        private void OnEnable()
        {
            ResolveReferences();
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            if (questLog != null)
            {
                questLog.Changed -= OnQuestLogChanged;
            }
        }

        public void Configure(MMOQuestLog newQuestLog)
        {
            if (questLog != null)
            {
                questLog.Changed -= OnQuestLogChanged;
            }

            questLog = newQuestLog;
            BuildIfNeeded();
            Subscribe();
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
            if (questLog != null)
            {
                return;
            }

            MMOGameplaySessionService.LocalPlayer.TryGetComponent(out questLog);
        }

        private void Subscribe()
        {
            if (questLog != null)
            {
                questLog.Changed -= OnQuestLogChanged;
                questLog.Changed += OnQuestLogChanged;
            }
        }

        private void OnQuestLogChanged(MMOQuestLog changedQuestLog)
        {
            Refresh();
        }

        private void BuildIfNeeded()
        {
            if (rowsRoot != null)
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

            MMOStandardWindow window = MMOStandardWindow.Ensure(gameObject, "Quest Log", () => gameObject.SetActive(false));
            RectTransform content = window.ContentRoot;
            rowsRoot = window.FindRect("Rows");
            if (rowsRoot == null)
            {
                rowsRoot = MMOUiFactory.CreateRect("Rows", content);
                rowsRoot.anchorMin = new Vector2(0f, 0f);
                rowsRoot.anchorMax = new Vector2(1f, 1f);
                rowsRoot.offsetMin = new Vector2(18f, 18f);
                rowsRoot.offsetMax = new Vector2(-18f, -18f);
            }

            RectTransform viewport = rowsRoot;
            MMOUiFactory.DestroyChildren(viewport);
            if (MMOWindowStyle.Active)
            {
                rowsRoot = MMOWindowStyle.List(viewport, 0, 0);
                return;
            }
            if (!viewport.GetComponent<RectMask2D>()) viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = viewport.GetComponent<ScrollRect>() ?? viewport.gameObject.AddComponent<ScrollRect>();
            rowsRoot = MMOUiFactory.CreateRect("Quest List", viewport);
            rowsRoot.anchorMin = rowsRoot.pivot = Vector2.up;
            rowsRoot.anchorMax = Vector2.one;
            rowsRoot.anchoredPosition = Vector2.zero;
            rowsRoot.sizeDelta = Vector2.zero;
            scroll.viewport = viewport;
            scroll.content = rowsRoot;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;
        }

        private void Refresh()
        {
            BuildIfNeeded();
            MMOUiFactory.DestroyChildren(rowsRoot);
            if (questLog == null || questLog.ActiveQuests.Count == 0)
            {
                rowsRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 60);
                Text empty = MMOUiFactory.CreateText("Empty", rowsRoot, 14, FontStyle.Normal, TextAnchor.UpperLeft);
                empty.text = "No active quests.";
                empty.color = new Color(0.82f, 0.76f, 0.66f, 1f);
                MMOUiFactory.Stretch(empty.rectTransform);
                return;
            }

            float y = 0f;
            foreach (MMOQuestRuntimeState state in questLog.ActiveQuests)
            {
                if (!state.Quest) continue;
                int sites = 0;
                foreach (var objective in state.Quest.Objectives)
                    if (state.UsesChecklist(objective) && objective.TargetRule == MMOQuestTargetRule.AllNamed)
                        sites += objective.Targets.Count;
                float height = 104f + (collapsed.Contains(state.Quest) ? 0 : sites * 18f);
                height = CreateQuestRow(state, y, height, sites > 0);
                y += height + 8f;
            }
            rowsRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, y);
        }

        private float CreateQuestRow(MMOQuestRuntimeState state, float y, float height, bool checklist)
        {
            MMOQuestDefinition quest = state.Quest;
            if (quest == null)
            {
                return 0;
            }

            Image row = MMOUiFactory.CreateImage(quest.DisplayName, rowsRoot, new Color(0.052f, 0.044f, 0.034f, 0.96f));
            RectTransform rect = row.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(0f, -y);
            rect.sizeDelta = new Vector2(0f, height);

            Text name = MMOUiFactory.CreateText("Name", rect, 14, FontStyle.Bold, TextAnchor.UpperLeft);
            name.text = questLog.IsReadyToTurnIn(state)
                ? $"{MMOExperienceScaling.FormatQuestTitle(quest)} (Complete)"
                : MMOExperienceScaling.FormatQuestTitle(quest);
            name.color = MMOExperienceScaling.GetDifficultyColor(questLog.PlayerLevel, quest.QuestLevel);
            name.rectTransform.anchorMin = new Vector2(0f, 1f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.pivot = new Vector2(0f, 1f);
            name.rectTransform.anchoredPosition = new Vector2(10f, -8f);
            name.rectTransform.sizeDelta = new Vector2(-128f, 22f);

            Text objectives = MMOUiFactory.CreateText("Objectives", rect, 12, FontStyle.Normal, TextAnchor.UpperLeft);
            bool expanded = !collapsed.Contains(quest);
            objectives.text = FormatObjectives(state, expanded);
            if (checklist)
            {
                Button toggle = MMOUiFactory.CreateTextButton("Sites", rect, expanded ? "Hide sites" : "Show sites",
                    new Vector2(100f, 26f), new Color(0.11f, 0.08f, 0.052f, 1f));
                var button = toggle.GetComponent<RectTransform>();
                button.anchorMin = button.anchorMax = button.pivot = Vector2.right;
                button.anchoredPosition = new Vector2(-8f, 8f);
                MMOWindowStyle.ButtonSkin(toggle);
                toggle.onClick.AddListener(() =>
                {
                    if (expanded) collapsed.Add(quest);
                    else collapsed.Remove(quest);
                    Refresh();
                });
            }
            objectives.color = Color.white;
            objectives.rectTransform.anchorMin = new Vector2(0f, 0f);
            objectives.rectTransform.anchorMax = new Vector2(1f, 1f);
            objectives.rectTransform.offsetMin = new Vector2(10f, checklist ? 36f : 8f);
            objectives.rectTransform.offsetMax = new Vector2(-10f, -34f);

            Button track = MMOUiFactory.CreateTextButton("Track", rect, state.Tracked ? "Untrack" : "Track", new Vector2(88f, 28f), new Color(0.11f, 0.08f, 0.052f, 1f));
            track.onClick.AddListener(() => questLog.SetTracked(quest, !state.Tracked));
            RectTransform trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(1f, 1f);
            trackRect.anchorMax = new Vector2(1f, 1f);
            trackRect.pivot = new Vector2(1f, 1f);
            trackRect.anchoredPosition = new Vector2(-8f, -8f);
            if (MMOWindowStyle.Active)
            {
                MMOWindowStyle.Panel(rect, state.Tracked ? MMOHudGraphic.Shape.SelectedCard : MMOHudGraphic.Shape.Card);
                MMOWindowStyle.ActionButton(track, !state.Tracked);
                name.rectTransform.sizeDelta = new(-114, 36);
                MMOWindowStyle.Fit(name, 11, 15);
                objectives.supportRichText = true;
                objectives.fontSize = 14;
                objectives.color = MMOWindowStyle.Body;
                objectives.rectTransform.offsetMax = new(-12, -46);
                height = Mathf.Max(88, 50 + objectives.preferredHeight + (checklist ? 44 : 12));
                rect.sizeDelta = new(0, height);
            }
            return height;
        }

        private static string FormatObjectives(MMOQuestRuntimeState state, bool expanded)
        {
            StringBuilder builder = new();
            for (int i = 0; i < state.Quest.Objectives.Count; i++)
            {
                MMOQuestObjectiveDefinition objective = state.Quest.Objectives[i];
                if (state.Quest.IsTurnInConversation(objective)) continue;
                if (builder.Length > 0) builder.AppendLine();
                builder.Append(objective.Summary);
                builder.Append(" ");
                builder.Append(state.GetProgress(i));
                builder.Append("/");
                builder.Append(objective.RequiredCount);
                if (expanded && state.UsesChecklist(objective) && objective.TargetRule == MMOQuestTargetRule.AllNamed)
                {
                    foreach (var site in objective.Targets)
                    {
                        builder.AppendLine();
                        bool done = state.HasTarget(objective, site.key);
                        builder.Append(done ? "<color=#88D895>[x] " : "<color=#E6C682>[ ] ");
                        builder.Append(site.label).Append("</color>  ");
                    }
                }
            }
            return builder.Length == 0 ? state.Quest.ObjectiveSummary : builder.ToString();
        }
    }
}
