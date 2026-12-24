using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RPGClone.UI
{
    public sealed class MMOBankPresenter : MonoBehaviour
    {
        private static MMOBankPresenter window;
        public static bool IsOpen => window && window.isActiveAndEnabled;
        private Transform banker;
        private MMOInventoryContainer pack;
        private MMOBank bank;
        private RectTransform content;
        private string pending;
        private float deadline;
        private bool purchasing;
        private Text hint;

        internal static void Dismiss() { if (window) window.Close(); }

        public static void Open(Transform npc, Transform player, string town)
        {
            MMOMailPresenter.Dismiss();
            var hud = FindAnyObjectByType<MMOBottomHudPresenter>();
            if (!hud || !player.TryGetComponent(out MMOInventoryContainer inventory)) return;
            if (!window)
            {
                var panel = MMOWindowPrefabResolver.Instantiate(MMOWindowPrefabId.Generic, hud.transform.parent, "Bank");
                window = panel.AddComponent<MMOBankPresenter>();
                MMOStandardWindow.ApplyDefaultPlacement((RectTransform)panel.transform);
            }
            window.content = MMOStandardWindow.Ensure(window.gameObject, town + " Bank", window.Close).ContentRoot;
            window.banker = npc;
            window.pack = inventory;
            window.bank = null;
            window.purchasing = false;
            window.pending = null;
            window.gameObject.SetActive(true);
            window.Draw();
            window.transform.SetAsLastSibling();
            window.Send("bank.open", 0);
        }

        private void OnEnable() => MMORealmMessages.BankResult += Receive;
        private void OnDisable()
        {
            MMORealmMessages.BankResult -= Receive;
            pending = null;
            bank = null;
            FindAnyObjectByType<MMOBagBarPresenter>()?.ReflowOpenWindows();
        }
        private void Close() => gameObject.SetActive(false);

        private void Update()
        {
            if (!banker || !pack || !MMONetcodeSessionService.IsConnected ||
                (banker.position - pack.transform.position).sqrMagnitude > Characters.MMOPatrolWorld.BankRangeSquared ||
                Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                pack.GetComponent<Characters.MMOCharacterIdentity>().Health.CurrentValue <= 0 ||
                pack.GetComponent<Combat.MMOCombatant>().IsInCombat)
            { Close(); return; }
            if (pending != null && Time.unscaledTime > deadline) Close();
            var panel = (RectTransform)transform;
            float available = ((RectTransform)panel.parent).rect.height;
            float scale = Mathf.Clamp((available - 110) / panel.rect.height, .5f, 1);
            panel.localScale = Vector3.one * scale;
            panel.anchoredPosition = new Vector2(32, -Mathf.Clamp(available - 110 - panel.rect.height * scale, 12, 128));
        }

        private void Receive(string request, string error, MMOBankData data)
        {
            if (request != pending || pending == null) return;
            pending = null;
            if (data == null)
            {
                if (bank == null) Close();
                else hint.text = error;
                return;
            }
            if (bank == null)
            {
                FindAnyObjectByType<MMOBagBarPresenter>()?.OpenAllBags();
                transform.SetAsLastSibling();
            }
            bank = new MMOBank(data, MMORealmContent.Current.FindItem);
            purchasing = false;
            Draw();
        }

        internal void Send(string kind, int from, int to = -1, MMOItemDefinition item = null, int quantity = 1, bool flag = false)
        {
            if (pending != null || !isActiveAndEnabled) return;
            var cmd = new MMORealmCommand { kind = kind, index = from, otherIndex = to, id = item ? item.ItemId : null,
                stackCount = quantity, bankRevision = bank?.Revision ?? 0, flag = flag };
            if (!MMORealmMessages.SendCommand(cmd)) { Close(); return; }
            pending = cmd.requestId;
            deadline = Time.unscaledTime + 10;
        }

        internal static bool Deposit(MMOInventoryContainer source, int index)
        {
            if (!window || !window.isActiveAndEnabled || window.pack != source) return false;
            var stack = source.GetSlot(index);
            if (window.bank != null && stack != null && !stack.IsEmpty)
                window.Send("bank.deposit", index, -1, stack.Item, stack.Quantity);
            return true;
        }

        private Text Label(string text, float x, float y, float width, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var label = MMOUiFactory.CreateText("Label", content, 14, FontStyle.Bold, anchor);
            label.text = text;
            label.color = color;
            label.raycastTarget = false;
            MMOHudStyle.Place(label.transform, Vector2.up, x, -y, width, 30);
            MMOWindowStyle.Fit(label, 10, 14);
            return label;
        }

        private void Draw()
        {
            MMOUiFactory.DestroyChildren(content);
            if (bank == null) { Label("Opening bank…", 0, 0, 390, MMOWindowStyle.Body); return; }
            int free = 0;
            foreach (var stack in bank.Slots) if (stack.IsEmpty) free++;
            Label($"{free} / {bank.Slots.Count} slots free", 0, 0, 202, MMOWindowStyle.Accent);
            Label(MMOCurrencyWallet.FormatCopper(pack.GetComponent<MMOCurrencyWallet>().Copper),
                202, 0, 198, MMOHudStyle.Gold, TextAnchor.MiddleRight);
            // All six eight-slot satchels fit at once. Larger future bags scroll in the same grid.
            var grid = MMOWindowStyle.List(MMOUiFactory.CreateRect("Vault", content), 34, 132);
            MMOWindowStyle.Height(grid, (bank.Slots.Count + 7) / 8 * 44);
            for (int i = 0; i < bank.Slots.Count; i++)
            {
                var stack = bank.Slots[i];
                Slot(grid, i, false, stack.Item, stack.Quantity, 20 + i % 8 * 44, i / 8 * 44);
            }
            Label($"Bank bags    {bank.Bags.Count} / {MMOBank.BagLimit}", 0, 413, 178, MMOHudStyle.Gold);
            if (bank.Price > 0)
            {
                var buy = MMOStandardWindow.CreateQuestActionButton("Buy slot", content,
                    (purchasing ? "Confirm   " : "Buy slot   ") + MMOCurrencyWallet.FormatCopper(bank.Price));
                MMOHudStyle.Place(buy.transform, Vector2.up, 184, -413, 214, 30);
                buy.onClick.AddListener(() =>
                {
                    if (purchasing) Send("bank.unlock", bank.Bags.Count, flag: true);
                    else { purchasing = true; Draw(); }
                });
            }
            for (int i = 0; i < MMOBank.BagLimit; i++)
                Slot(content, i, true, i < bank.Bags.Count ? bank.Bags[i] : null, 1, 17 + i * 63, 451);
            hint = Label(
                "Right-click to transfer. Drag a bag into an unlocked slot.", 0, 503, 400, MMOWindowStyle.Body, TextAnchor.MiddleCenter);
            if (purchasing)
            {
                hint.text = "Buy a permanent slot for a bank bag?";
                MMOHudStyle.Place(hint.transform, Vector2.up, 0, -503, 304, 30);
                var cancel = MMOStandardWindow.CreateQuestActionButton("Cancel", content, "Cancel");
                MMOHudStyle.Place(cancel.transform, Vector2.up, 308, -503, 90, 30);
                cancel.onClick.AddListener(() => { purchasing = false; Draw(); });
            }
        }

        private void Slot(Transform parent, int index, bool bag, MMOItemDefinition item, int count, float x, float y)
        {
            var icon = MMOUiFactory.CreateImage(bag ? "Bank bag" : "Stored item", parent, Color.clear);
            icon.raycastTarget = true;
            float size = bag ? 48 : 41;
            MMOHudStyle.Place(icon.transform, Vector2.up, x, -y, size, size);
            var view = MMOSlotView.Attach(icon.gameObject);
            view.UseHudStyle();
            bool locked = bag && index >= bank.Bags.Count;
            view.Present(item ? MMOItemSlotAdapter.Present(item, count) :
                new MMOSlotPresentation(centerText: locked ? "Locked" : bag ? "+" : null, disabled: locked));
            if (item) MMOItemTooltipTrigger.Bind(icon.gameObject, item);
            icon.gameObject.AddComponent<MMOBankSlot>().Configure(this, index, bag, item, count);
        }
    }

    public sealed class MMOBankSlot : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler,
        IEndDragHandler, IDropHandler, IMMOSlotDropTarget
    {
        private MMOBankPresenter window;
        private int index, quantity;
        private bool bag;
        private MMOItemDefinition item;
        internal void Configure(MMOBankPresenter presenter, int slot, bool socket, MMOItemDefinition definition, int count)
        { window = presenter; index = slot; bag = socket; item = definition; quantity = count; }

        public void OnPointerClick(PointerEventData data)
        {
            if (item && data.button == PointerEventData.InputButton.Right)
                window.Send(bag ? "bank.remove" : "bank.withdraw", index, -1, item, quantity);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (!item || bag || data.button != PointerEventData.InputButton.Left) return;
            MMOGameTooltipPresenter.HideTooltip();
            MMOSlotDragState.BeginDrag(MMOSlotDragPayload.Custom(item, window, index, quantity,
                MMOSlotDragOperation.Move), data, transform, item.DisplayName, item.Icon);
        }
        public void OnDrag(PointerEventData data) => MMOSlotDragState.UpdateDrag(data);
        public void OnEndDrag(PointerEventData data) => MMOSlotDragState.EndDrag();
        public MMOSlotDropState EvaluateDrop(MMOSlotDragPayload drag) =>
            drag.Item && (drag.FromInventory || drag.SourceContext == window) && (!bag || drag.Item.IsContainer)
                ? MMOSlotDropState.Valid : MMOSlotDropState.Invalid;
        public void OnDrop(PointerEventData data)
        {
            var drag = MMOSlotDragState.Current;
            if (drag.Item && (drag.FromInventory || drag.SourceContext == window))
                window.Send(bag ? "bank.equip" : drag.FromInventory ? "bank.deposit" : "bank.move",
                    drag.SourceSlotIndex, index, drag.Item, drag.Quantity, drag.SourceContext == window);
            MMOSlotDragState.EndDrag();
        }
    }
}
