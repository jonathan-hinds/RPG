using System.Collections.Generic;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RPGClone.UI
{
    // Let left clicks through so the character sheet and bags can still be opened.
    public sealed class MMOEnchantTarget : MonoBehaviour, ICanvasRaycastFilter, IPointerDownHandler
    {
        private static MMOEnchantTarget current;
        private static int consumedFrame = -1;
        public static bool BlocksClick => current || consumedFrame == Time.frameCount;
        private MMORecipe recipe;
        private MMOInventoryContainer bags;
        private Text prompt;
        private int replacementIndex;
        private string replacementId;

        public static void Begin(Transform parent, MMOCrafting owner, MMORecipe recipe)
        {
            Cancel();
            if (recipe == null || !owner || !parent) return;
            FindAnyObjectByType<MMOBagBarPresenter>()?.OpenAllBags();
            var root = parent.GetComponentInParent<Canvas>().rootCanvas.transform;
            var shield = MMOUiFactory.CreateImage("Choose enchant target", root, Color.clear);
            MMOUiFactory.Stretch(shield.rectTransform);
            shield.raycastTarget = true;
            current = shield.gameObject.AddComponent<MMOEnchantTarget>();
            current.bags = owner.GetComponent<MMOInventoryContainer>();
            current.recipe = recipe;
            var banner = MMOUiFactory.CreateImage("Target", shield.transform, MMOWindowStyle.Field, false);
            MMOHudStyle.Place(banner.transform, new Vector2(.5f, 1), 0, -65, 524, 62);
            var icon = MMOUiFactory.CreateImage("Spell", banner.transform, Color.white, false);
            icon.sprite = recipe.Icon;
            MMOHudStyle.Place(icon.transform, Vector2.up, 9, -10, 42, 42);
            current.prompt = MMOUiFactory.CreateText("Instructions", banner.transform, 14, FontStyle.Bold, TextAnchor.MiddleCenter);
            current.prompt.raycastTarget = false;
            current.prompt.supportRichText = true;
            current.prompt.color = MMOHudStyle.Gold;
            MMOWindowStyle.Insets(current.prompt.rectTransform, 55, 3, 6, 3);
            current.prompt.text = recipe.Disenchant
                ? "Disenchant   •   Right-click a bag item to destroy it for materials.\nRight-click elsewhere to cancel."
                : $"{recipe.Title}   •   Right-click bagged or equipped gear.\nRight-click elsewhere to cancel.";
        }

        public static void Cancel()
        {
            if (!current) return;
            current.gameObject.SetActive(false);
            Destroy(current.gameObject);
            current = null;
        }

        private void Update()
        {
            if (!bags || !MMONetcodeSessionService.IsConnected || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Cancel();
            else transform.SetAsLastSibling();
        }

        public bool IsRaycastLocationValid(Vector2 position, Camera camera) =>
            Mouse.current != null && (Mouse.current.rightButton.isPressed || Mouse.current.rightButton.wasPressedThisFrame);

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Right) return;
            consumedFrame = Time.frameCount;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            foreach (var hit in hits)
            {
                if (hit.gameObject.transform.IsChildOf(transform)) continue;
                var bag = hit.gameObject.GetComponentInParent<MMOInventoryItemUseTrigger>();
                var gear = hit.gameObject.GetComponentInParent<MMOEquipmentSlotInteraction>();
                if (bag || (gear && !recipe.Disenchant))
                {
                    Select(bag ? bag.SlotIndex : gear.TargetIndex);
                    return;
                }
                break;
            }
            Cancel();
        }

        private void Select(int index)
        {
            var item = MMOEnchanting.At(bags, index);
            if (!item) { Cancel(); return; }
            if (!MMOEnchanting.Check(bags, recipe, index, item.ItemId, true, out string error))
            {
                replacementId = null;
                prompt.text = error + "\nChoose another item or right-click elsewhere to cancel.";
                return;
            }
            if (!recipe.Disenchant && item.Enchantment != null &&
                (replacementIndex != index || replacementId != item.ItemId))
            {
                replacementIndex = index;
                replacementId = item.ItemId;
                prompt.text = $"Replace {item.Enchantment.effectText} with {recipe.effectText}?\nRight-click {MMOItemIconView.RichItemName(item)} again to confirm.";
                return;
            }
            if (MMORealmCommands.Send("craft.start", MMOProfession.Enchanting.id, 1, index, item.ItemId, recipe.Id, true))
                Cancel();
            else prompt.text = "Waiting for the realm. Right-click to retry.";
        }
    }
}
