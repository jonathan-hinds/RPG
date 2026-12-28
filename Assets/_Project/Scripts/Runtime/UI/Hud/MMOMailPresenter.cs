using System;
using System.Collections.Generic;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static RPGClone.Quests.MMOCurrencyWallet;

namespace RPGClone.UI
{
    public sealed class MMOMailPresenter : MonoBehaviour
    {
        private static MMOMailPresenter window;
        private static long sequence;
        public static bool IsOpen => window && window.isActiveAndEnabled;
        public static bool Typing => IsOpen && EventSystem.current &&
            EventSystem.current.currentSelectedGameObject &&
            EventSystem.current.currentSelectedGameObject.TryGetComponent<InputField>(out var field) && field.isFocused;

        private Transform post;
        private MMOInventoryContainer pack;
        private RectTransform root, suggestions, slots;
        private Text hint, postage;
        private InputField recipient, subject, body, gold, silver, copper;
        private Button send;
        private readonly List<MMOMailStack> attached = new();
        private MMOLetter selected;
        private string pending, action, lookup, searchText, proposed, confirm;
        private float deadline, searchAt, refreshAt;
        private int page;
        private bool composing, cod, deleting;
        private string notice;

        public static void Open(Transform post, Transform player, string town)
        {
            var hud = FindAnyObjectByType<MMOBottomHudPresenter>();
            if (!hud || !player.TryGetComponent(out MMOInventoryContainer inventory) ||
                (post.position - player.position).sqrMagnitude > Characters.MMOPatrolWorld.MailRangeSquared || IsOpen) return;
            MMOBankPresenter.Dismiss();
            if (!window)
            {
                var panel = MMOWindowPrefabResolver.Instantiate(MMOWindowPrefabId.Generic, hud.transform.parent, "Mailbox");
                window = panel.AddComponent<MMOMailPresenter>();
                MMOStandardWindow.ApplyDefaultPlacement((RectTransform)panel.transform);
            }
            window.root = MMOStandardWindow.Ensure(window.gameObject, town + " Post", Dismiss).ContentRoot;
            window.post = post;
            window.pack = inventory;
            window.gameObject.SetActive(true);
            window.transform.SetAsLastSibling();
            window.Clear(false);
            window.Inbox(0);
        }

        internal static void Dismiss() { if (window) window.gameObject.SetActive(false); }
        private void OnEnable() => MMORealmMessages.MailResult += Receive;
        private void OnDisable()
        {
            MMORealmMessages.MailResult -= Receive;
            pending = lookup = notice = null;
            attached.Clear();
            FindAnyObjectByType<MMOBagBarPresenter>()?.ReflowOpenWindows();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (!pack || !post || !MMONetcodeSessionService.IsConnected ||
                (pack.transform.position - post.position).sqrMagnitude > Characters.MMOPatrolWorld.MailRangeSquared ||
                pack.GetComponent<Characters.MMOCharacterIdentity>().Health.CurrentValue <= 0 ||
                pack.GetComponent<Combat.MMOCombatant>().IsInCombat ||
                keyboard?.escapeKey.wasPressedThisFrame == true || pending != null && Time.unscaledTime > deadline)
            { Dismiss(); return; }
            var panel = (RectTransform)transform;
            float available = ((RectTransform)panel.parent).rect.height;
            float scale = Mathf.Clamp((available - 110) / panel.rect.height, .5f, 1);
            panel.localScale = Vector3.one * scale;
            panel.anchoredPosition = new Vector2(32, -Mathf.Clamp(available - 110 - panel.rect.height * scale, 12, 128));

            if (pending != null) return;
            if (refreshAt > 0 && Time.unscaledTime >= refreshAt)
            {
                refreshAt = 0;
                if (!composing && selected == null) Inbox(page);
            }
            if (!composing || !recipient) return;
            if (recipient.isFocused && keyboard?.tabKey.wasPressedThisFrame == true)
            {
                if (proposed != null) Choose(proposed);
                else subject.ActivateInputField();
            }
            if (!recipient.isFocused && suggestions.childCount > 0 && Mouse.current?.leftButton.isPressed != true)
                HideSuggestions();
            if (searchAt > 0 && Time.unscaledTime >= searchAt && recipient.isFocused)
            {
                searchAt = 0;
                var cmd = new MMORealmCommand { kind = "mail.names", target = searchText };
                if (MMORealmMessages.SendCommand(cmd)) lookup = cmd.requestId;
            }
        }

        private void Request(string kind, MMORealmCommand cmd)
        {
            if (pending != null) return;
            cmd.kind = "mail." + kind;
            if (!MMORealmMessages.SendCommand(cmd)) { Dismiss(); return; }
            pending = cmd.requestId;
            action = kind;
            deadline = Time.unscaledTime + 25;
            hint.text = kind == "send" ? "Sending…" : "Checking mail…";
        }

        private void Inbox(int number)
        {
            if (pending != null) return;
            page = number;
            Request("list", new MMORealmCommand { index = page });
        }

        private void Receive(string request, string error, MMOMailResult result)
        {
            if (string.IsNullOrEmpty(request))
            {
                if (MMORealmMessages.HasUnreadMail && !composing && selected == null) refreshAt = Time.unscaledTime + .24f;
                return;
            }
            if (lookup == request && composing && recipient && recipient.isFocused)
            {
                lookup = null;
                if (error == null && recipient.text.Trim() == searchText) Suggest(result.names);
                else if (!string.IsNullOrEmpty(error)) searchAt = Time.unscaledTime + .35f;
                return;
            }
            if (request != pending) return;
            pending = null;
            if (!string.IsNullOrEmpty(error))
            {
                hint.text = error;
                if (action == "send") ResetConfirmation();
                if (action == "read") selected = null;
                if (action == "list" && error.Contains("busy")) refreshAt = Time.unscaledTime + .4f;
                return;
            }
            if (action == "list")
            {
                if (page > 0 && !(result.letters?.Length > 0)) { page--; refreshAt = Time.unscaledTime + .14f; return; }
                ShowPage(result);
            }
            else if (action == "read") ShowLetter(selected);
            else if (action == "take" && selected != null && !string.IsNullOrEmpty(selected.body) &&
                     selected.HasContents && collectingAll)
            {
                selected.stacks = Array.Empty<MMOMailStack>();
                selected.copper = selected.cod = 0;
                selected.final = true;
                selected.opened = true;
                ShowLetter(selected);
                hint.text = "Collected.";
            }
            else
            {
                notice = action switch { "send" => "Mail sent.", "take" => "Collected.", "return" => "Mail returned.", _ => "Deleted." };
                Clear(false);
                hint.text = notice;
                refreshAt = Time.unscaledTime + .13f;
            }
        }

        private void Clear(bool compose)
        {
            MMOUiFactory.DestroyChildren(root);
            composing = compose;
            selected = null;
            confirm = proposed = lookup = null;
            searchAt = refreshAt = 0;
            attached.Clear();
            ButtonAt("Inbox", 0, 0, 197, () => Inbox(0), !compose);
            ButtonAt("Send mail", 203, 0, 197, () => Compose("", ""), compose);
            hint = Label("", 0, 498, 400, MMOWindowStyle.Accent, 32, TextAnchor.MiddleCenter);
        }

        private Text Label(string value, float x, float y, float w, Color color, float h = 23,
            TextAnchor alignment = TextAnchor.MiddleLeft, Transform parent = null)
        {
            var text = MMOUiFactory.CreateText("Label", parent ? parent : root, 14, FontStyle.Bold, alignment);
            text.supportRichText = false;
            text.text = value;
            text.color = color;
            MMOHudStyle.Place(text.transform, Vector2.up, x, -y, w, h);
            MMOWindowStyle.Fit(text, 10, 14);
            return text;
        }

        private Button ButtonAt(string caption, float x, float y, float w, Action click, bool primary = false, Transform parent = null)
        {
            var b = MMOStandardWindow.CreateQuestActionButton(caption, parent ? parent : root, caption);
            MMOWindowStyle.ActionButton(b, primary);
            MMOHudStyle.Place(b.transform, Vector2.up, x, -y, w, 32);
            b.onClick.AddListener(() => { if (pending == null) click(); });
            return b;
        }

        private void ShowPage(MMOMailResult data)
        {
            Clear(false);
            hint.text = notice ?? "Shift-click a letter to collect everything.";
            notice = null;
            int n = 0;
            foreach (var letter in data.letters ?? Array.Empty<MMOLetter>())
            {
                var b = MMOUiFactory.CreateTextButton("Letter", root, "", new Vector2(400, 53), Color.clear);
                var row = b.transform;
                MMOHudStyle.Place(row, Vector2.up, 0, -41 - n++ * 57, 400, 53);
                MMOWindowStyle.Row(b, !letter.opened);
                var icon = MMOHudStyle.Draw(row, MMOHudGraphic.Shape.Letter);
                MMOHudStyle.Place(icon.transform, Vector2.up, 8, -7, 39, 39);
                if (letter.stacks?.Length > 0)
                {
                    var item = MMORealmContent.Current.FindItem(letter.stacks[0].item);
                    if (item && item.Icon)
                    {
                        var art = MMOUiFactory.CreateImage("Parcel", row, Color.white, false);
                        art.sprite = item.Icon;
                        MMOHudStyle.Draw(art.transform, MMOHudGraphic.Shape.Outline).color = MMOItemIconView.GetItemColor(item);
                        MMOHudStyle.Place(art.transform, Vector2.up, 9, -8, 37, 37);
                    }
                }
                Label(letter.sender, 54, 4, 200, letter.opened ? MMOWindowStyle.Muted : MMOHudStyle.Gold, 21, parent:row);
                Label(letter.subject, 54, 25, 238, MMOWindowStyle.Body, 22, parent:row);
                string cost = letter.cod > 0 ? "COD " + FormatCopper(letter.cod) :
                    letter.copper > 0 ? FormatCopper(letter.copper) : letter.opened ? "" : "New";
                Label(cost, 240, 4, 150, MMOHudStyle.Gold, 21, TextAnchor.MiddleRight, row);
                string duration = letter.seconds >= 86400 ? Mathf.CeilToInt(letter.seconds/86400f) + " days" :
                    Mathf.CeilToInt(letter.seconds/3600f) + " hr";
                Label(duration, 294, 25, 96, MMOWindowStyle.Muted, 21, TextAnchor.MiddleRight, row);
                b.onClick.AddListener(() =>
                {
                    if (pending != null) return;
                    selected = letter;
                    if (Keyboard.current?.shiftKey.isPressed == true && letter.HasContents && letter.cod == 0)
                        Take(letter, -1);
                    else Request("read", new MMORealmCommand { id = letter.id });
                });
            }
            if (n == 0) Label("Your mailbox is empty.", 0, 184, 400, MMOWindowStyle.Muted, 40, TextAnchor.MiddleCenter);
            if (page > 0) ButtonAt("Previous", 0, 453, 115, () => Inbox(page - 1));
            Label("Page " + (page + 1), 120, 453, 160, MMOHudStyle.Gold, 32, TextAnchor.MiddleCenter);
            if (data.more) ButtonAt("Next", 285, 453, 115, () => Inbox(page + 1));
        }

        private void ShowLetter(MMOLetter letter)
        {
            Clear(false);
            selected = letter;
            Label("From   " + letter.sender, 0, 43, 400, MMOHudStyle.Gold);
            Label(letter.subject, 0, 69, 400, MMOWindowStyle.Accent, 34);
            var scroll = MMOWindowStyle.List(MMOUiFactory.CreateRect("Message",root), 110, 246);
            var message = Label(letter.body, 6, 0, 368, MMOWindowStyle.Body, 180, TextAnchor.UpperLeft, scroll);
            message.resizeTextForBestFit = false;
            message.fontStyle = FontStyle.Normal;
            float height = Mathf.Max(180, message.preferredHeight+12);
            message.rectTransform.sizeDelta = new Vector2(368, height);
            MMOWindowStyle.Height(scroll, height);
            if (!string.IsNullOrEmpty(letter.body)) ButtonAt("Copy text", 285, 307, 115, () =>
            {
                GUIUtility.systemCopyBuffer = letter.body;
                hint.text = "Message copied.";
            });
            if (letter.copper > 0) ButtonAt("Take " + FormatCopper(letter.copper), 0, 307, 230, () => Take(letter,-2));
            if (letter.cod > 0) Label("C.O.D.   " + FormatCopper(letter.cod), 0, 307, 276, MMOHudStyle.Gold);
            slots = MMOUiFactory.CreateRect("Attachments", root);
            MMOHudStyle.Place(slots, Vector2.up, 0, -348, 398, 98);
            for (int i = 0; i < letter.stacks.Length; i++)
            {
                int index = i;
                Slot(letter.stacks[i], index, () => Take(letter,index));
            }
            ButtonAt("Back", 0, 458, 74, () => Inbox(page));
            ButtonAt("Reply", 78, 458, 80, () => Compose(letter.sender, "Re: " + letter.subject));
            if (letter.HasContents)
                ButtonAt(letter.cod > 0 ? "Pay & take" : "Take all", 162, 458, 120, () => Take(letter,-1), true);
            if (!letter.HasContents || !letter.final)
            {
                string kind = letter.HasContents ? "return" : "delete";
                ButtonAt(letter.HasContents ? "Return" : "Delete", 286, 458, 114, () =>
                {
                    if (confirm == kind) Request(kind, new MMORealmCommand { id = letter.id });
                    else { confirm = kind; hint.text = "Click again to " + kind + " this letter."; }
                });
            }
        }

        private bool collectingAll;
        private void Take(MMOLetter letter, int index)
        {
            if (letter.cod > 0 && confirm != "pay" + index)
            {
                confirm = "pay" + index;
                hint.text = "Click again to pay " + FormatCopper(letter.cod) + " to " + letter.sender + ".";
                return;
            }
            confirm = null;
            collectingAll = index == -1;
            Request("take", new MMORealmCommand { id = letter.id, index = index, flag = letter.cod > 0, quantity = letter.cod });
        }

        private InputField Field(string title, int limit, float x, float y, float w, float h, bool number = false)
        {
            var bg = MMOUiFactory.CreateImage(title, root, MMOWindowStyle.Field);
            MMOHudStyle.Place(bg.transform, Vector2.up, x, -y, w, h);
            MMOWindowStyle.Input(bg);
            var field = bg.gameObject.AddComponent<InputField>();
            var text = MMOUiFactory.CreateText("Text", bg.transform, 14, FontStyle.Normal,
                h > 40 ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            text.supportRichText = false;
            MMOWindowStyle.Insets(text.rectTransform, 8, 5, 8, 5);
            field.textComponent = text;
            field.characterLimit = limit;
            if (number) field.onValidateInput = (_, _, c) => c >= '0' && c <= '9' ? c : '\0';
            if (h > 40) field.lineType = InputField.LineType.MultiLineNewline;
            field.onValueChanged.AddListener(_ => ResetConfirmation());
            return field;
        }

        private void Compose(string name, string title)
        {
            Clear(true);
            cod = false;
            FindAnyObjectByType<MMOBagBarPresenter>()?.OpenAllBags();
            transform.SetAsLastSibling();
            Label("To", 0, 43, 74, MMOHudStyle.Gold);
            recipient = Field("To", 20, 78, 40, 320, 30);
            recipient.SetTextWithoutNotify(name);
            Label("Subject", 0, 82, 75, MMOHudStyle.Gold);
            subject = Field("Subject", 64, 78, 79, 320, 30);
            subject.SetTextWithoutNotify(title.Length > 64 ? title.Substring(0,64) : title);
            Label("Message", 0, 114, 398, MMOHudStyle.Gold);
            body = Field("Message", 500, 1, 141, 397, 113);
            var toggle = ButtonAt("Send money", 0, 267, 125, () => { });
            toggle.onClick.AddListener(() =>
            {
                if (pending != null) return;
                cod = !cod;
                MMOUiFactory.FindButtonLabel(toggle).text = cod ? "C.O.D." : "Send money";
                ResetConfirmation();
                hint.text = cod ? "The recipient pays you to collect the items." : "Coins will go to the recipient.";
            });
            gold = Field("Gold",6,135,268,80,30,true);
            silver = Field("Silver",2,245,268,46,30,true);
            copper = Field("Copper",2,320,268,48,30,true);
            Label("g",220,271,20,MMOHudStyle.Gold);
            Label("s",296,271,20,MMOWindowStyle.Body);
            Label("c",375,271,20,new Color32(236,151,106,255));
            Label("Attachments",0,309,160,MMOHudStyle.Gold);
            postage = Label("",162,309,235,MMOWindowStyle.Body,23,TextAnchor.MiddleRight);
            slots = MMOUiFactory.CreateRect("Attachments",root);
            MMOHudStyle.Place(slots, Vector2.up, 0, -337, 398, 100);
            DrawAttachments();
            ButtonAt("Cancel",0,453,120,()=>Inbox(page));
            send = ButtonAt("Send",128,453,272,Submit,true);
            suggestions = MMOUiFactory.CreateRect("Recipients",root);
            MMOHudStyle.Place(suggestions, Vector2.up, 78, -72, 320, 165);
            recipient.onValueChanged.AddListener(value =>
            {
                HideSuggestions();
                deleting = Keyboard.current?.backspaceKey.isPressed == true || Keyboard.current?.deleteKey.isPressed == true;
                searchText = value.Trim();
                if (searchText.Length > 0) searchAt = Time.unscaledTime + .16f;
            });
            hint.text = "Right-click a bag item or drag it here. Click to remove.";
            if (name == "") recipient.ActivateInputField();
            else body.ActivateInputField();
        }

        private void HideSuggestions()
        {
            proposed = lookup = null;
            searchAt = 0;
            MMOUiFactory.DestroyChildren(suggestions);
        }

        private void Choose(string name)
        {
            HideSuggestions();
            recipient.SetTextWithoutNotify(name);
            ResetConfirmation();
            subject.ActivateInputField();
        }

        private void Suggest(string[] names)
        {
            HideSuggestions();
            if (!(names?.Length > 0)) { hint.text = "No such player exists."; return; }
            hint.text = "Select a match or press Tab for the first name.";
            proposed = names[0];
            int i = 0;
            foreach (string match in names)
            {
                ButtonAt(match, 0, i*32, 320, () => Choose(match), i == 0, suggestions);
                i++;
            }
            if (proposed.Length > searchText.Length && proposed.StartsWith(searchText, StringComparison.OrdinalIgnoreCase)
                && recipient.caretPosition == recipient.text.Length &&
                !deleting)
            {
                recipient.SetTextWithoutNotify(searchText + proposed.Substring(searchText.Length));
                recipient.selectionAnchorPosition = searchText.Length;
                recipient.selectionFocusPosition = proposed.Length;
                recipient.ForceLabelUpdate();
            }
        }

        private void ResetConfirmation()
        {
            confirm = null;
            if (send) MMOUiFactory.FindButtonLabel(send).text = "Send";
        }

        private void Submit()
        {
            string name = recipient.text.Trim();
            if (name.Length < 2) { hint.text = "No such player exists."; return; }
            long Number(InputField f) => long.TryParse(f.text, out var v) ? v : 0;
            long coins = Number(gold)*10000 + Number(silver)*100 + Number(copper);
            if (coins > int.MaxValue) { hint.text = "That amount is too large."; return; }
            if (cod && (coins == 0 || attached.Count == 0)) { hint.text = "C.O.D. requires items and a price."; return; }
            if (confirm != name)
            {
                confirm = name;
                MMOUiFactory.FindButtonLabel(send).text = "Confirm to " + name;
                hint.text = (cod ? "Requesting " : "Sending ") + FormatCopper((int)coins) + "   •   " + attached.Count + " stacks";
                return;
            }
            Request("send", new MMORealmCommand { target = name, mailSequence = ++sequence,
                letter = new MMOLetter { subject = subject.text, body = body.text, stacks = attached.ToArray(),
                    copper = cod ? 0 : (int)coins, cod = cod ? (int)coins : 0 } });
        }

        internal static bool Attach(MMOInventoryContainer source, int slot)
        {
            if (!IsOpen || source != window.pack || !window.composing) return false;
            if (window.pending != null) return true;
            var stack = source.GetSlot(slot);
            if (stack == null || stack.IsEmpty) return true;
            if (stack.Item.ItemType == MMOItemType.Quest) window.hint.text = "Quest items cannot be mailed.";
            else if (window.attached.Exists(a => a.slot == slot)) window.hint.text = "Already attached.";
            else if (window.attached.Count >= MMORealmMail.MaxStacks) window.hint.text = "This letter is full.";
            else
            {
                window.attached.Add(new MMOMailStack { item = stack.Item.ItemId, slot = slot, quantity = stack.Quantity });
                if (string.IsNullOrWhiteSpace(window.subject.text)) window.subject.text = stack.Item.DisplayName;
                window.ResetConfirmation();
                window.DrawAttachments();
            }
            return true;
        }

        private void DrawAttachments()
        {
            MMOUiFactory.DestroyChildren(slots);
            postage.text = "Postage   " + FormatCopper(MMORealmMail.Postage(attached.Count));
            for (int i = 0; i < MMORealmMail.MaxStacks; i++)
            {
                int index = i;
                Slot(i < attached.Count ? attached[i] : null, i, () =>
                {
                    if (index >= attached.Count) return;
                    attached.RemoveAt(index);
                    ResetConfirmation();
                    DrawAttachments();
                });
            }
        }

        private void Slot(MMOMailStack stack, int index, Action click)
        {
            var image = MMOUiFactory.CreateImage("Attachment", slots, Color.clear);
            MMOHudStyle.Place(image.transform, Vector2.up, 8 + index%6*66, -index/6*49, 46, 46);
            var view = MMOSlotView.Attach(image.gameObject);
            view.UseHudStyle();
            var item = stack != null ? MMORealmContent.Current.FindItem(stack.item) : null;
            view.Present(item ? MMOItemSlotAdapter.Present(item, stack.quantity) : new MMOSlotPresentation(centerText:stack?.Retired == true ? "Void" : "+"));
            if (item) MMOItemTooltipTrigger.Bind(image.gameObject, item);
            var b = image.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { if (pending == null) click(); });
            if (composing) image.gameObject.AddComponent<MMOMailDrop>();
        }
    }

    public sealed class MMOMailDrop : MonoBehaviour, IDropHandler, IMMOSlotDropTarget
    {
        public MMOSlotDropState EvaluateDrop(MMOSlotDragPayload drag) =>
            drag.FromInventory && drag.Item && drag.Item.ItemType != MMOItemType.Quest
                ? MMOSlotDropState.Valid : MMOSlotDropState.Invalid;
        public void OnDrop(PointerEventData data)
        {
            var drag = MMOSlotDragState.Current;
            if (drag.FromInventory) MMOMailPresenter.Attach(drag.SourceInventory, drag.SourceSlotIndex);
            MMOSlotDragState.EndDrag();
        }
    }
}
