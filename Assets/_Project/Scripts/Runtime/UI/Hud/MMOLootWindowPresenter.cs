using System.Collections;
using RPGClone.CharacterSelection;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Services;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class MMOLootWindowPresenter : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float autoLootDelaySeconds = 2f;

        private RectTransform root;
        private RectTransform rowsRoot;
        private Text titleText;
        private IMMOLootSource lootSource;
        private Coroutine autoLootRoutine;
        private Canvas canvas;
        private bool lootRequestPending;
        private int windowVersion;

        public static MMOLootWindowPresenter Instance { get; private set; }

        public static bool IsLooting => Instance != null && Instance.isActiveAndEnabled && Instance.lootSource != null;

        private void Update()
        {
            if (lootSource == null) return;
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                Close();
                return;
            }
            if (MMOGameplaySessionService.LocalPlayer.TryGetComponent(out Player.MMOPlayerMotor motor)
                && (motor.CurrentPlanarSpeed > .05f || motor.IsAirborne || (motor.IsSwimming && Mathf.Abs(motor.VerticalVelocity) > .05f)))
                Close();
        }

        private void Awake()
        {
            Instance = this;
            canvas = GetComponentInParent<Canvas>();
            BuildIfNeeded();
            Close();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public static void Open(MMOLootableCorpse corpse, Vector2 screenPosition)
        {
            Open((IMMOLootSource)corpse, screenPosition);
        }

        public static void Open(IMMOLootSource lootSource, Vector2 screenPosition)
        {
            MMOLootWindowPresenter presenter = Instance != null ? Instance : FindAnyObjectByType<MMOLootWindowPresenter>();
            presenter?.OpenLootSource(lootSource, screenPosition);
        }

        public void OpenCorpse(MMOLootableCorpse newCorpse, Vector2 screenPosition)
        {
            OpenLootSource(newCorpse, screenPosition);
        }

        public void OpenLootSource(IMMOLootSource newLootSource, Vector2 screenPosition)
        {
            if (newLootSource == null || !newLootSource.HasLoot)
            {
                return;
            }

            BuildIfNeeded();
            if (lootSource != newLootSource) (lootSource as System.IDisposable)?.Dispose();
            lootSource = newLootSource;
            windowVersion++;
            lootRequestPending = false;
            gameObject.SetActive(true);
            if (!MMOWindowStyle.Active) PositionAt(screenPosition);
            Refresh();
            if (MMOWindowStyle.Active) PositionAt(screenPosition);

            if (autoLootRoutine != null)
            {
                StopCoroutine(autoLootRoutine);
            }

            autoLootRoutine = StartCoroutine(AutoLootAfterDelay());
            transform.SetAsLastSibling();
        }

        internal void CloseGather(string id)
        {
            if (lootSource is MMOGatherOffer offer && offer.id == id) Close();
        }

        public void Close()
        {
            windowVersion++;
            lootRequestPending = false;
            if (autoLootRoutine != null)
            {
                StopCoroutine(autoLootRoutine);
                autoLootRoutine = null;
            }

            (lootSource as System.IDisposable)?.Dispose();
            lootSource = null;
            MMOGameTooltipPresenter.HideTooltip();
            gameObject.SetActive(false);
        }

        private IEnumerator AutoLootAfterDelay()
        {
            yield return new WaitForSeconds(autoLootDelaySeconds);
            LootAll();
        }

        private async void LootAll() => await RequestLootAsync(null);

        private async void LootSingle(int index) => await RequestLootAsync(index);

        private async System.Threading.Tasks.Task RequestLootAsync(int? index)
        {
            if (lootRequestPending) return;
            if (lootSource == null)
            {
                Close();
                return;
            }

            MMOInventoryContainer inventory = ResolvePlayerInventory();
            if (inventory == null) return;
            if (autoLootRoutine != null) { StopCoroutine(autoLootRoutine); autoLootRoutine = null; }
            IMMOLootSource source = lootSource;
            int version = windowVersion;
            lootRequestPending = true;
            try
            {
                bool changed = source is IMMORemoteLootSource remote
                    ? await remote.TryLootAsync(inventory, index)
                    : index.HasValue ? source.TryLootStackToInventory(index.Value, inventory) : source.TryLootToInventory(inventory);
                if (this == null || version != windowVersion) return;
                if (changed) SavePlayerProgress();
                if (!source.HasLoot || changed && !index.HasValue) Close();
                else Refresh();
            }
            finally { if (this != null && version == windowVersion) lootRequestPending = false; }
        }

        private MMOInventoryContainer ResolvePlayerInventory()
        {
            return MMOGameplaySessionService.LocalPlayer.TryGetComponent(out MMOInventoryContainer inventory)
                ? inventory
                : null;
        }

        private static void SavePlayerProgress()
        {
            if (MMOGameplaySessionService.LocalPlayer.TryGetComponent(out MMOCharacterPersistenceAgent persistenceAgent))
            {
                _ = persistenceAgent.SaveCurrentCharacterAsync();
            }
        }

        private void BuildIfNeeded()
        {
            if (root != null)
            {
                return;
            }

            root = (RectTransform)transform;
            root.sizeDelta = new Vector2(230f, 78f);

            Image background = gameObject.GetComponent<Image>();
            if (background == null)
            {
                background = gameObject.AddComponent<Image>();
            }

            background.color = new Color(0.02f, 0.016f, 0.012f, 0.98f);

            Outline outline = gameObject.GetComponent<Outline>();
            if (outline == null)
            {
                outline = gameObject.AddComponent<Outline>();
            }

            outline.effectColor = new Color(0.72f, 0.63f, 0.42f, 1f);
            outline.effectDistance = new Vector2(1f, -1f);

            titleText = MMOUiFactory.CreateText("Title", transform, 13, FontStyle.Bold, TextAnchor.MiddleLeft);
            titleText.text = "Loot";
            titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleText.rectTransform.pivot = new Vector2(0f, 1f);
            titleText.rectTransform.anchoredPosition = new Vector2(10f, -8f);
            titleText.rectTransform.sizeDelta = new Vector2(-20f, 22f);

            rowsRoot = MMOUiFactory.CreateRect("Rows", transform);
            rowsRoot.anchorMin = new Vector2(0f, 1f);
            rowsRoot.anchorMax = new Vector2(1f, 1f);
            rowsRoot.pivot = new Vector2(0f, 1f);
            rowsRoot.anchoredPosition = new Vector2(8f, -34f);
            rowsRoot.sizeDelta = new Vector2(-16f, 36f);
            if (MMOWindowStyle.Active)
            {
                MMOWindowStyle.Panel(root);
                MMOHudStyle.Lettering(titleText, 15, MMOHudStyle.Gold);
                MMOWindowStyle.Fit(titleText, 11, 15);
                titleText.rectTransform.anchoredPosition = new(14, -10);
                titleText.rectTransform.sizeDelta = new(-54, 22);
                Button close = MMOUiFactory.CreateTextButton("Close", root, "", new(24, 24), Color.clear);
                close.onClick.AddListener(Close);
                MMOHudStyle.Place(close.transform, Vector2.one, -10, -9, 24, 24);
                MMOHudStyle.ButtonIcon(close, MMOHudGraphic.Shape.Close, "Close loot", 15);
                rowsRoot = MMOWindowStyle.List(rowsRoot, 42, 10);
                MMOWindowStyle.Insets((RectTransform)rowsRoot.parent, 10, 42, 8, 10);
            }
        }

        private void Refresh()
        {
            MMOUiFactory.DestroyChildren(rowsRoot);
            if (lootSource == null)
            {
                return;
            }

            titleText.text = string.IsNullOrWhiteSpace(lootSource.DisplayName) ? "Loot" : lootSource.DisplayName;
            int visibleRows = 0;
            for (int i = 0; i < lootSource.Loot.Count; i++)
            {
                MMOItemStack stack = lootSource.Loot[i];
                if (stack == null || stack.IsEmpty)
                {
                    continue;
                }

                CreateLootRow(i, stack, visibleRows);
                visibleRows++;
            }

            root.sizeDelta = new Vector2(230f, 42f + Mathf.Max(1, visibleRows) * 34f);
            if (MMOWindowStyle.Active)
            {
                root.sizeDelta = new(292, 52 + Mathf.Clamp(visibleRows, 1, 8) * 48);
                MMOWindowStyle.Height(rowsRoot, visibleRows * 48);
            }
        }

        private void CreateLootRow(int lootIndex, MMOItemStack stack, int rowIndex)
        {
            Button row = MMOUiFactory.CreateTextButton($"Loot Row {rowIndex + 1}", rowsRoot, string.Empty, new Vector2(214f, 32f), new Color(0.055f, 0.046f, 0.036f, 0.96f));
            row.onClick.AddListener(() => LootSingle(lootIndex));

            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(0f, 1f);
            rowRect.pivot = new Vector2(0f, 1f);
            rowRect.anchoredPosition = new Vector2(0f, -rowIndex * 34f);

            RectTransform iconSlot = MMOUiFactory.CreateRect("Icon Slot", rowRect);
            iconSlot.anchorMin = new Vector2(0f, 0.5f);
            iconSlot.anchorMax = new Vector2(0f, 0.5f);
            iconSlot.pivot = new Vector2(0f, 0.5f);
            iconSlot.anchoredPosition = new Vector2(3f, 0f);
            iconSlot.sizeDelta = new Vector2(26f, 26f);
            Image iconBackground = iconSlot.gameObject.AddComponent<Image>();
            iconBackground.color = MMOItemIconView.GetSlotBackgroundColor(stack.Item);
            iconBackground.raycastTarget = false;
            MMOItemIconView.AddToSlot(
                iconSlot,
                stack.Item,
                stack.Quantity,
                false,
                false);

            Text label = MMOUiFactory.CreateText("Item", rowRect, 12, FontStyle.Bold, TextAnchor.MiddleLeft);
            label.text = stack.Item.ItemType == MMOItemType.Currency ? $"{stack.Quantity} Copper" : stack.Item.DisplayName;
            label.color = MMOItemIconView.GetItemColor(stack.Item);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(36f, 0f);
            label.rectTransform.offsetMax = new Vector2(-8f, 0f);
            if (MMOWindowStyle.Active)
            {
                MMOWindowStyle.Row(row);
                MMOHudStyle.Place(rowRect, Vector2.up, 0, -rowIndex * 48, 264, 44);
                MMOHudStyle.Place(iconSlot, new(0,.5f), 5, 0, 36, 36);
                label.rectTransform.offsetMin = new(48, 0);
                MMOWindowStyle.Fit(label, 11, 14);
            }

            MMOItemTooltipTrigger.Bind(row.gameObject, stack.Item);
        }

        private void PositionAt(Vector2 screenPosition)
        {
            canvas ??= GetComponentInParent<Canvas>();
            RectTransform canvasRect = canvas != null ? (RectTransform)canvas.transform : null;
            if (canvasRect == null)
            {
                return;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPosition,
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                out Vector2 localPosition);

            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = ClampToCanvas(localPosition, canvasRect);
        }

        private Vector2 ClampToCanvas(Vector2 position, RectTransform canvasRect)
        {
            Rect rect = canvasRect.rect;
            Vector2 size = root.sizeDelta;
            position.x = Mathf.Clamp(position.x, rect.xMin + 8f, rect.xMax - size.x - 8f);
            position.y = Mathf.Clamp(position.y, rect.yMin + size.y + 8f, rect.yMax - 8f);
            return position;
        }

    }
}
