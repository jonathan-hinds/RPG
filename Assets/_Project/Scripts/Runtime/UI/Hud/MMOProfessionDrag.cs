using RPGClone.Crafting;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RPGClone.UI
{
    public sealed class MMOProfessionDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private MMOProfession job;
        private bool disenchant;
        public void Configure(MMOProfession profession, bool destroy) { job = profession; disenchant = destroy; }

        public static bool Begin(MMOProfession job, bool disenchant, PointerEventData data, Transform owner,
            MMOActionBarPresenter bar = null, int index = -1)
        {
            MMOGameTooltipPresenter.HideTooltip();
            return MMOSlotDragState.BeginDrag(MMOSlotDragPayload.Custom(job, bar, index, disenchant ? 1 : 0,
                bar ? MMOSlotDragOperation.Swap : MMOSlotDragOperation.Assign), data, owner,
                disenchant ? "Disenchant" : job.displayName, disenchant ? job.Find("disenchant").Icon : job.icon);
        }

        public void OnBeginDrag(PointerEventData data) => Begin(job, disenchant, data, transform);
        public void OnDrag(PointerEventData data) => MMOSlotDragState.UpdateDrag(data);
        public void OnEndDrag(PointerEventData data) => MMOSlotDragState.EndDrag();
    }
}
