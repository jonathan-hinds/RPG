using System.Collections.Generic;
using System.Threading.Tasks;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RPGClone.Loot
{
    // One source per actor and one actor per source. A released or disconnected owner
    // cannot keep a node locked. The claim also checks the cast's kill ID / node version.
    internal sealed class MMOGatherReservation
    {
        private MMOCrafting owner;
        internal void Reserve(MMOCrafting player) => owner = player;
        internal bool HeldBy(MMOCrafting player) => owner && owner.gameObject.activeInHierarchy && owner == player && owner.PendingGather == this;
        internal bool HeldByOther(MMOCrafting player) => owner != player && HeldBy(owner);
    }

    // Private realm result. No item ID, quantity or skill value is accepted on the return trip.
    [System.Serializable]
    internal sealed class MMOGatherOffer : IMMOLootSource, IMMORemoteLootSource, System.IDisposable
    {
        public string id, profession, item;
        public int quantity;
        private MMOItemStack[] stacks;
        public string DisplayName => MMOProfession.FindProfession(profession)?.displayName ?? "Loot";
        public IReadOnlyList<MMOItemStack> Loot => stacks;
        public bool HasLoot => stacks != null;

        internal void Present()
        {
            var window = UI.MMOLootWindowPresenter.Instance;
            if (quantity <= 0)
            {
                if (window) window.CloseGather(id);
                return;
            }
            var definition = MMOPersonalLootService.ResolveItem(item);
            if (!definition || !window)
            {
                MMORealmCommands.Send("gather.release", id);
                return;
            }
            stacks = new[] { new MMOItemStack(definition, quantity) };
            window.OpenLootSource(this, Mouse.current?.position.ReadValue() ?? new Vector2(Screen.width, Screen.height) / 2);
        }

        public async Task<bool> TryLootAsync(MMOInventoryContainer inventory, int? index)
        {
            if (!HasLoot || index.GetValueOrDefault() != 0 || !MMORealmCommands.ShouldRoute(inventory)) return false;
            if (!await MMORealmMessages.SendAndWaitAsync(new MMORealmCommand { kind = "gather.loot", id = id }))
                return false;
            stacks = null;
            return true;
        }

        public void Dispose()
        {
            if (HasLoot) MMORealmCommands.Send("gather.release", id);
            stacks = null;
        }

        bool IMMOLootSource.TryLootStackToInventory(int index, MMOInventoryContainer inventory) => false;
        bool IMMOLootSource.TryLootToInventory(MMOInventoryContainer inventory) => false;
    }
}
