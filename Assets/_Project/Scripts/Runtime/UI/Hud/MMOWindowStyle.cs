using UnityEngine;
using UnityEngine.UI;
using Shape = RPGClone.UI.MMOHudGraphic.Shape;
using static RPGClone.UI.MMOHudStyle;

namespace RPGClone.UI
{
    // Independent of UseResponsiveHud so the original windows can be restored on their own.
    internal static class MMOWindowStyle
    {
        private const bool UseResponsiveWindows = true;
        internal static bool Active => UseResponsiveWindows && Application.isPlaying;
        internal static readonly Color32 Body = new(224, 230, 235, 255);
        internal static readonly Color32 Muted = new(166, 189, 201, 255);
        internal static readonly Color32 Accent = new(106, 227, 210, 255);
        internal static readonly Color32 Field = new(13, 20, 29, 255);

        internal static void Insets(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new(left, bottom);
            rect.offsetMax = new(-right, -top);
        }

        internal static void Panel(Transform root, Shape shape = Shape.Panel, bool hit = true)
        {
            ClearImage(root, hit);
            if (root.TryGetComponent(out Outline outline)) outline.enabled = false;
            Draw(root, shape).transform.SetAsFirstSibling();
        }

        internal static void Input(Image image)
        {
            if (!Active) return;
            image.color = Field;
            var edge = image.GetComponent<Outline>() ?? image.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color32(100, 125, 139, 255);
            edge.effectDistance = new(1, -1);
        }

        internal static void ResetPanel(RectTransform panel)
        {
            MMOUiFactory.DestroyChildren(panel);
            if (!Active) return;
            // Destroy is deferred, so create the fresh background without searching pending children.
            ClearImage(panel, true);
            var back = MMOUiFactory.CreateRect("Panel", panel);
            MMOUiFactory.Stretch(back);
            back.gameObject.AddComponent<MMOHudGraphic>().SetShape(Shape.Panel);
        }

        internal static void Header(RectTransform root, Text title, Button close, Shape icon)
        {
            Panel(root, Shape.Sheet);
            var badge = Draw(root, icon);
            Place(badge.transform, Vector2.up, 18, -15, 26, 26);
            badge.color = Gold;
            RectTransform label = title.rectTransform;
            label.anchorMin = label.pivot = Vector2.up;
            label.anchorMax = Vector2.one;
            label.anchoredPosition = new(56, -9);
            label.sizeDelta = new(-118, 38);
            title.alignment = TextAnchor.MiddleLeft;
            Lettering(title, 20, Gold);
            Fit(title, 13, 20);
            Place(close.transform, Vector2.one, -14, -13, 30, 30);
            ButtonIcon(close, Shape.Close, "Close", 18);
            close.transform.SetAsLastSibling();
        }

        internal static void Frame(RectTransform root, RectTransform content, Text title, Button close)
        {
            Shape icon = root.GetComponent<MMOMailPresenter>() ? Shape.Letter
                : root.GetComponent<MMOVendorPresenter>() ? Shape.Coins
                : root.GetComponent<MMOClassTrainerPresenter>() ? Shape.Blade
                : root.GetComponent<MMOCharacterPanelPresenter>() ? Shape.Shield
                : root.GetComponent<MMOSpellBookPresenter>() ? Shape.Book
                : root.GetComponent<MMOSocialWindowPresenter>() ? Shape.Friends
                : root.GetComponent<MMOCraftingPresenter>() ? Shape.Hammer
                : root.GetComponent<MMOQuestDialogPresenter>() || root.GetComponent<MMOQuestLogPresenter>()
                    ? Shape.Scroll : Shape.Coins;
            Header(root, title, close, icon);
            Insets(content, 28, 68, 28, 20);
        }

        internal static void Fit(Text label, int min, int max)
        {
            label.fontSize = max;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = min;
            label.resizeTextMaxSize = max;
        }

        internal static Text Caption(Transform parent, string text, float left, float down, float width, float height = 22)
        {
            Text label = MMOUiFactory.CreateText(text, parent, 12, FontStyle.Bold, TextAnchor.MiddleLeft);
            label.text = text;
            label.color = Accent;
            Place(label.transform, Vector2.up, left, -down, width, height);
            return label;
        }

        internal static void ButtonSkin(Button button, Shape shape = Shape.Button)
        {
            if (!Active) return;
            button.transition = Selectable.Transition.ColorTint;
            ClearImage(button.transform, true);
            var plate = Draw(button.transform, shape);
            plate.transform.SetAsFirstSibling();
            button.targetGraphic = plate;
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = colors.selectedColor = new Color(.8f, .8f, .8f);
            colors.highlightedColor = new Color(1.1f, 1.25f, 1.35f);
            colors.pressedColor = new Color(.58f, .65f, .7f);
            colors.disabledColor = new Color(.48f, .48f, .48f, .75f);
            colors.fadeDuration = .08f;
            button.colors = colors;
            if (shape is Shape.Card or Shape.SelectedCard) return;
            Text label = MMOUiFactory.FindButtonLabel(button);
            if (label == null) return;
            Insets(label.rectTransform, 4, 1, 4, 1);
            label.alignment = TextAnchor.MiddleCenter;
            Lettering(label, 14, shape == Shape.Action ? Color.white : (Color)Gold);
            Fit(label, 10, 14);
        }

        internal static void Row(Button button, bool selected = false) =>
            ButtonSkin(button, selected ? Shape.SelectedCard : Shape.Card);

        internal static void ActionButton(Button button, bool primary) =>
            ButtonSkin(button, primary ? Shape.Action : Shape.Button);

        // Only the inner list is cleared on refresh. Keep the mask, thumb and fixed actions alive.
        internal static RectTransform List(RectTransform viewport, float top, float bottom)
        {
            Insets(viewport, 0, top, 0, bottom);
            var hit = viewport.GetComponent<Image>() ?? viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            if (!viewport.GetComponent<RectMask2D>()) viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.GetComponent<ScrollRect>() ?? viewport.gameObject.AddComponent<ScrollRect>();
            RectTransform list = MMOUiFactory.CreateRect("Entries", viewport);
            list.anchorMin = list.pivot = Vector2.up;
            list.anchorMax = Vector2.one;
            list.anchoredPosition = Vector2.zero;
            list.sizeDelta = new(-10, 0);
            scroll.viewport = viewport;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;

            var rail = MMOUiFactory.CreateImage("Scroll track", viewport, Field);
            RectTransform rect = rail.rectTransform;
            rect.anchorMin = rect.pivot = Vector2.right;
            rect.anchorMax = Vector2.one;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new(6, 0);
            var handle = MMOUiFactory.CreateImage("Handle", rect, new Color32(186, 149, 99, 255));
            MMOUiFactory.Stretch(handle.rectTransform);
            var bar = rail.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.targetGraphic = handle;
            bar.handleRect = handle.rectTransform;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return list;
        }

        internal static void Height(RectTransform list, float height, bool reset = false)
        {
            list.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            if (!reset) return;
            list.GetComponentInParent<ScrollRect>(true)?.StopMovement();
            list.anchoredPosition = Vector2.zero;
        }

        internal static void MoneyLine(RectTransform content, Text money, string section)
        {
            Caption(content, section, 0, 0, 88);
            Place(money.transform, Vector2.one, 0, 0, 314, 22);
            money.alignment = TextAnchor.MiddleRight;
            money.color = Gold;
            Fit(money, 10, 14);
        }
    }
}
