using UnityEngine;
using UnityEngine.UI;
using Shape = RPGClone.UI.MMOHudGraphic.Shape;

namespace RPGClone.UI
{
    internal static class MMOHudStyle
    {
        // Switch to false to use the authored HUD on the next launch. Never reskin prefab authoring.
        private const bool UseResponsiveHud = true;
        internal static bool Enabled => UseResponsiveHud && Application.isPlaying;
        internal const int ActionRows = 2;
        internal const int Columns = MMOActionBarPresenter.DefaultSlotCount;
        internal const float ActionSize = 52;
        internal const float ActionStride = ActionSize + 4;
        internal const float TrayWidth = Columns * ActionStride + 20;
        internal const float BagWidth = 244;
        internal const float BagStride = 56;
        internal static readonly Color32 Gold = new(251, 215, 150, 255);
        private static readonly Vector2 Center = new(.5f, .5f);
        private static readonly Vector2 Top = new(.5f, 1);
        private static readonly Vector2 Right = new(1, 0);

        internal static void Place(Transform target, Vector2 origin, float x, float y, float w, float h)
        {
            RectTransform rect = (RectTransform)target;
            rect.anchorMin = rect.anchorMax = rect.pivot = origin;
            rect.anchoredPosition = new(x, y);
            rect.sizeDelta = new(w, h);
            rect.localScale = Vector3.one;
        }

        internal static MMOHudGraphic Draw(Transform parent, Shape shape)
        {
            string name = "HUD " + shape;
            Transform child = parent.Find(name);
            if (child != null) return child.GetComponent<MMOHudGraphic>();
            RectTransform rect = MMOUiFactory.CreateRect(name, parent);
            MMOUiFactory.Stretch(rect);
            var graphic = rect.gameObject.AddComponent<MMOHudGraphic>();
            graphic.SetShape(shape);
            return graphic;
        }

        internal static void ClearImage(Transform target, bool hit = false)
        {
            if (!target.TryGetComponent(out Image image)) return;
            image.overrideSprite = image.sprite = null;
            image.color = Color.clear;
            image.raycastTarget = hit;
        }

        internal static void Lettering(Text label, int size, Color color)
        {
            label.color = color;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = size;
            label.raycastTarget = false;
            var shadow = label.GetComponent<Shadow>() ?? label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .95f);
            shadow.effectDistance = new Vector2(1, -1);
        }

        internal static void ButtonIcon(Button button, Shape icon, string hint, float size, float offset = 0)
        {
            ClearImage(button.transform, true);
            Text old = MMOUiFactory.FindButtonLabel(button);
            if (old != null) old.gameObject.SetActive(false);
            Draw(button.transform, Shape.Button).transform.SetAsFirstSibling();
            var symbol = Draw(button.transform, icon);
            Place(symbol.transform, Center, offset, 0, size, size);
            symbol.color = Color.white;
            button.transition = Selectable.Transition.ColorTint;
            button.targetGraphic = symbol;
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = colors.selectedColor = Gold;
            colors.highlightedColor = new Color32(119, 255, 241, 255);
            colors.pressedColor = new Color32(192, 141, 83, 255);
            colors.fadeDuration = .08f;
            button.colors = colors;
            var tip = button.GetComponent<MMOHudHint>() ?? button.gameObject.AddComponent<MMOHudHint>();
            tip.Title = hint;
        }

        internal static void Bottom(RectTransform root, RectTransform menu, Transform bags)
        {
            ClearImage(root);
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
                if (image.name.StartsWith("HUD Background Art") || image.name.EndsWith("End Cap"))
                    image.gameObject.SetActive(false);

            root.anchorMin = Vector2.zero;
            root.anchorMax = Right;
            root.pivot = new(.5f, 0);
            root.sizeDelta = new(0, 100);
            root.anchoredPosition = Vector2.zero;
            root.localScale = Vector3.one;
            Place(menu, Right, -20, 14, 246, 39);
            Place(bags, Right, -20, 59, 246, 46);
            ClearImage(menu);
            ClearImage(bags);
            Menu("Character", Shape.Shield, 0, "Character", "C");
            Menu("Spellbook", Shape.Book, 1, "Spellbook", "P");
            Menu("Quest Log", Shape.Scroll, 2, "Quest Log", "L");
            Menu("Friends", Shape.Friends, 3, "Friends", "O");
            Menu("Exit", Shape.Exit, 4, "Return to character selection", "");

            void Menu(string name, Shape icon, int index, string title, string key)
            {
                Button button = menu.Find(name).GetComponent<Button>();
                Place(button.transform, Vector2.zero, index * 50, 0, 46, 39);
                ButtonIcon(button, icon, key.Length > 0 ? $"{title}  ({key})" : title, 23, key.Length > 0 ? -4 : 0);
                if (key.Length == 0) return;
                var label = button.transform.Find("Shortcut")?.GetComponent<Text>()
                    ?? MMOUiFactory.CreateText("Shortcut", button.transform, 11, FontStyle.Bold, TextAnchor.MiddleCenter);
                Place(label.transform, Right, -3, 2, 12, 15);
                Lettering(label, 11, new Color32(218, 225, 230, 255));
                label.text = key;
            }
        }

        internal static float LayoutBars(float width, int rows, Transform bar, Transform menu,
            Transform bags, RectTransform xp, RectTransform cast)
        {
            float scale = Mathf.Clamp01(width / (TrayWidth + 328));
            float offset = Mathf.Min(0, (width - TrayWidth * scale) * .5f - 266 * scale - 20);
            float height = rows * ActionStride + 12;
            Vector2 bottom = new(.5f, 0);
            Place(bar, bottom, offset, 9 + 21 * scale, TrayWidth, height);
            menu.localScale = bags.localScale = bar.localScale = Vector3.one * scale;
            float top = 9 + (height + 25) * scale;
            if (xp != null)
            {
                Place(xp, bottom, offset, 9, TrayWidth - 24, 17);
                xp.localScale = Vector3.one * scale;
            }
            if (cast != null) cast.anchoredPosition = new(0, Mathf.Max(142, top + 31));
            return Mathf.Max(120, top + 32);
        }

        internal static void BagSlot(Transform slot, int index, bool backpack, bool empty)
        {
            Place(slot, Vector2.zero, index * 50, 0, 46, 46);
            if (backpack || empty)
            {
                var pack = Draw(slot, Shape.Pack);
                pack.gameObject.SetActive(true);
                float size = backpack ? 29 : 22;
                Place(pack.transform, Center, 0, backpack ? -3 : 0, size, size);
                pack.color = backpack ? Gold : new Color32(129, 140, 154, 170);
                var hint = slot.GetComponent<MMOHudHint>() ?? slot.gameObject.AddComponent<MMOHudHint>();
                hint.Title = backpack ? "Backpack  (F12)     All bags  (B)" : $"Empty bag slot  (F{8 + index})";
                hint.enabled = true;
            }
            else
            {
                slot.Find("HUD Pack")?.gameObject.SetActive(false);
                if (slot.TryGetComponent(out MMOHudHint hint)) hint.enabled = false;
            }
        }

        internal static Text Inventory(Transform root, Text title, Text money, Button close, RectTransform grid)
        {
            ClearImage(root, true);
            foreach (Transform child in root)
                if (child.name.StartsWith("Bag Panel ")) child.gameObject.SetActive(false);
            Draw(root, Shape.Window).transform.SetAsFirstSibling();
            var pack = Draw(root, Shape.Pack);
            pack.color = Gold;
            Place(pack.transform, Vector2.up, 13, -12, 21, 21);
            Place(title.transform, Vector2.up, 41, -7, BagWidth - 90, 32);
            Lettering(title, 17, Gold);
            title.alignment = TextAnchor.MiddleLeft;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 10;
            title.resizeTextMaxSize = 17;
            Place(close.transform, Vector2.one, -10, -10, 26, 26);
            ButtonIcon(close, Shape.Close, "Close bag", 17);
            Place(grid, Vector2.up, 12, -51, BagWidth - 24, 0);
            Place(money.transform, Right, -14, 6, 138, 26);
            Lettering(money, 14, Gold);
            var space = root.Find("Space")?.GetComponent<Text>()
                ?? MMOUiFactory.CreateText("Space", root, 13, FontStyle.Bold, TextAnchor.MiddleLeft);
            Place(space.transform, Vector2.zero, 14, 6, 81, 26);
            Lettering(space, 13, new Color32(174, 207, 212, 255));
            return space;
        }

        internal static void Experience(Image background, Image fill, Text label)
        {
            background.sprite = null;
            background.raycastTarget = false;
            background.color = new Color32(13, 15, 25, 245);
            fill.color = new Color32(126, 77, 193, 255);
            Draw(background.transform, Shape.Experience);
            label.transform.SetAsLastSibling();
            Lettering(label, 12, Color.white);
        }

        internal static RectTransform Minimap(RectTransform root, RectTransform mask, RectTransform markers,
            Image ring, Text zone, Text area, Button zoomIn, Button zoomOut, Button map)
        {
            Place(root, Vector2.one, -14, -12, 244, 258);
            float diameter = mask.sizeDelta.x;
            Place(mask, Top, -5, -21, diameter, diameter);
            Place(markers, Top, -5, -21, diameter, diameter);
            ring.enabled = false;
            var compass = Draw(root, Shape.Compass);
            Place(compass.transform, Top, -5, -14, diameter + 14, diameter + 14);
            compass.transform.SetSiblingIndex(markers.GetSiblingIndex());
            var north = MMOUiFactory.CreateText("North", root, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
            Lettering(north, 13, Gold);
            north.text = "N";
            Place(north.transform, Top, -5, 3, 24, 17);
            Place(zoomIn.transform, Top, 76, -36, 29, 29);
            Place(zoomOut.transform, Top, 94, -68, 29, 29);
            Place(map.transform, Top, 83, -158, 34, 34);
            ButtonIcon(zoomIn, Shape.Plus, "Zoom in", 19);
            ButtonIcon(zoomOut, Shape.Minus, "Zoom out", 19);
            ButtonIcon(map, Shape.Map, "World map  (M)", 22);
            var post = MMOUiFactory.CreateImage("Unread mail", root, Color.clear);
            Place(post.transform, Top, -89, -37, 39, 35);
            Draw(post.transform, Shape.Button);
            var envelope = Draw(post.transform, Shape.Letter);
            Place(envelope.transform, Center, 0, 0, 36, 36);
            post.gameObject.AddComponent<MMOHudHint>().Title = "New mail at any mailbox";
            post.gameObject.SetActive(false);
            return MinimapLabels(root, zone, area);
        }

        private static RectTransform MinimapLabels(RectTransform root, Text zone, Text area)
        {
            var plaque = Draw(root, Shape.Plaque).rectTransform;
            LayoutMinimapPlaque(plaque, zone, false);
            zone.transform.SetAsLastSibling();
            Lettering(zone, 15, Gold);
            zone.resizeTextForBestFit = true;
            zone.resizeTextMinSize = 10;
            zone.resizeTextMaxSize = 15;
            Place(area.transform, Top, -5, -236, 186, 16);
            area.transform.SetAsLastSibling();
            Lettering(area, 12, new Color32(233, 235, 228, 255));
            return plaque;
        }

        internal static void LayoutMinimapPlaque(RectTransform plaque, Text zone, bool hasArea)
        {
            // Keep both lines within the top 270 pixels reserved by the bag windows.
            Place(plaque, Top, -5, -213, 212, hasArea ? 45 : 34);
            Place(zone.transform, Top, -5, hasArea ? -218 : -213, 186, hasArea ? 18 : 34);
        }
    }
}
