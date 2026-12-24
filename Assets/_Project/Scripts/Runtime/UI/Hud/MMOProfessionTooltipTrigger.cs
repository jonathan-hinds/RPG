using RPGClone.Crafting;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RPGClone.UI
{
    public sealed class MMOProfessionTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private MMOProfession job;
        private MMOCrafting owner;
        private bool hovered;

        private bool disenchant;
        public void Configure(MMOProfession profession, MMOCrafting crafting, bool destroy = false)
        {
            disenchant = destroy;
            job = profession;
            owner = crafting;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!job || !owner) return;
            hovered = true;
            var content = new MMOTooltipContent(disenchant ? "Disenchant" : job.displayName, Color.white);
            int skill = owner.Get(job)?.skill ?? 0;
            content.Add($"Apprentice   {skill}/{job.cap}" + (job.gathering ? "    Passive" : ""),
                12, FontStyle.Bold, Color.white);
            content.Add(job.secondary ? "Secondary profession • No slot required" :
                $"Primary profession • {owner.PrimaryCount}/{MMOCrafting.PrimaryLimit} slots used",
                12, FontStyle.Normal, new Color(1f, .82f, .38f));
            content.Add(disenchant ? "Right-click eligible gear or an imprint in your bags to destroy it for materials." : job.instructions, 12, FontStyle.Normal, Color.white, 6);
            MMOGameTooltipPresenter.ShowContent(content, eventData.position);
        }

        public void OnPointerExit(PointerEventData eventData) => Hide();
        private void OnDisable() => Hide();
        private void Hide()
        {
            if (hovered) MMOGameTooltipPresenter.HideTooltip();
            hovered = false;
        }
    }
}
