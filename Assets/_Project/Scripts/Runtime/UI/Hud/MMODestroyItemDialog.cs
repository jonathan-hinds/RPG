using RPGClone.Multiplayer;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RPGClone.UI
{
    public sealed class MMODestroyItemDialog : MonoBehaviour
    {
        private MMOSlotDragPayload stack;

        public static void Show(Canvas canvas, MMOSlotDragPayload payload)
        {
            if (!canvas || !payload.FromInventory || !payload.Item || !MMORealmCommands.ShouldRoute(payload.SourceInventory))
                return;

            var shade = MMOUiFactory.CreateImage("Destroy item", canvas.transform, new Color(0, 0, 0, .36f));
            MMOUiFactory.Stretch(shade.rectTransform);
            var dialog = shade.gameObject.AddComponent<MMODestroyItemDialog>();
            dialog.stack = payload;
            var panel = MMOUiFactory.CreateImage("Confirmation", shade.transform, MMONpcWindowFrame.BackgroundColor);
            panel.rectTransform.sizeDelta = new Vector2(396, 172);
            if (MMOWindowStyle.Active) MMOWindowStyle.Panel(panel.transform);
            var message = MMOUiFactory.CreateText("Item", panel.transform, 15, FontStyle.Bold, TextAnchor.MiddleCenter);
            message.rectTransform.sizeDelta = new Vector2(356, 94);
            message.rectTransform.anchoredPosition = new Vector2(0, 26);
            string count = payload.Quantity > 1 ? $" × {payload.Quantity}" : "";
            message.supportRichText = true;
            message.text = $"Destroy {MMOItemIconView.RichItemName(payload.Item)}{count}?\nThis cannot be undone.";
            Button cancel = MMOStandardWindow.CreateQuestActionButton("Cancel", panel.transform, "Cancel");
            Button destroy = MMOStandardWindow.CreateQuestActionButton("Destroy", panel.transform, "Destroy");
            Place(cancel, 80);
            Place(destroy, -80);
            cancel.onClick.AddListener(dialog.Close);
            destroy.onClick.AddListener(dialog.Confirm);
        }

        private static void Place(Button button, float x)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, -46);
            rect.sizeDelta = new Vector2(136, 34);
        }

        private void Update()
        {
            if (!stack.SourceInventory || Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
        }

        private void Confirm()
        {
            if (isActiveAndEnabled && MMORealmCommands.ShouldRoute(stack.SourceInventory))
                MMORealmMessages.SendCommand(new MMORealmCommand
                {
                    kind = "inventory.destroy", index = stack.SourceSlotIndex,
                    id = stack.Item.ItemId, quantity = stack.Quantity
                });
            Close();
        }

        private void Close()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
