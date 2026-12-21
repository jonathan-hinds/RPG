using UnityEngine;
using UnityEngine.EventSystems;

namespace RPGClone.UI
{
    internal sealed class MMOHudHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal string Title { get; set; }
        private bool showing;

        public void OnPointerEnter(PointerEventData data)
        {
            if (MMOSlotDragState.HasPayload) return;
            showing = true;
            MMOGameTooltipPresenter.ShowContent(new MMOTooltipContent(Title, MMOHudStyle.Gold), data.position);
        }

        public void OnPointerExit(PointerEventData data) => Hide();
        private void OnDisable() => Hide();

        private void Hide()
        {
            if (showing) MMOGameTooltipPresenter.HideTooltip();
            showing = false;
        }
    }
}
