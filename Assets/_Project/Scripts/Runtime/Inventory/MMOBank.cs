using System;
using System.Collections.Generic;
using RPGClone.CharacterSelection;
using RPGClone.Multiplayer;
using RPGClone.Quests;

namespace RPGClone.Inventory
{
    [Serializable]
    public sealed class MMOBankData
    {
        public int revision;
        public List<string> bags = new();
        public List<MMOInventorySlotSaveData> items = new();
    }

    // A character's private storage. Only the realm commits transactions.
    public sealed class MMOBank
    {
        public const int BaseSlots = 24;
        public const int BagLimit = 6;
        private static readonly int[] Costs = { 1000, 10000, 100000, 250000, 500000, 1000000 };
        private List<MMOItemStack> slots = new();
        private readonly List<MMOItemDefinition> bags = new();
        public IReadOnlyList<MMOItemStack> Slots => slots;
        public IReadOnlyList<MMOItemDefinition> Bags => bags;
        public int Revision { get; private set; }
        public int Price => bags.Count < BagLimit ? Costs[bags.Count] : 0;

        public MMOBank(MMOBankData data, Func<string, MMOItemDefinition> resolve)
        {
            Revision = data?.revision ?? 0;
            int count = BaseSlots;
            if (data?.bags != null)
                foreach (string id in data.bags)
                {
                    var bag = string.IsNullOrEmpty(id) ? null : resolve(id);
                    if (bags.Count >= BagLimit || !string.IsNullOrEmpty(id) && (!bag || !bag.IsContainer))
                        throw new InvalidOperationException($"Invalid bank bag {id}");
                    bags.Add(bag);
                    if (bag) count += bag.ContainerSlotCount;
                }
            for (int i = 0; i < count; i++) slots.Add(new MMOItemStack());
            if (data?.items == null) return;
            foreach (var entry in data.items)
            {
                var item = resolve(entry.itemId);
                if (!item || entry.quantity < 1 || entry.quantity > item.MaxStackSize ||
                    !Valid(slots, entry.slotIndex) || !slots[entry.slotIndex].IsEmpty)
                    throw new InvalidOperationException($"Invalid bank stack {entry.itemId}");
                slots[entry.slotIndex].Configure(item, entry.quantity);
            }
        }

        public MMOBankData Capture()
        {
            var data = new MMOBankData { revision = Revision };
            foreach (var bag in bags) data.bags.Add(bag ? bag.ItemId : "");
            for (int i = 0; i < slots.Count; i++)
                if (!slots[i].IsEmpty) data.items.Add(new MMOInventorySlotSaveData
                    { slotIndex = i, itemId = slots[i].Item.ItemId, quantity = slots[i].Quantity });
            return data;
        }

        private static bool Valid<T>(List<T> list, int index) => index >= 0 && index < list.Count;

        public bool TryApply(MMORealmCommand cmd, MMOInventoryContainer pack, MMOCurrencyWallet wallet, out string error)
        {
            error = "That stack has changed. Try again.";
            if (cmd.bankRevision != Revision) return false;
            int from = cmd.index, to = cmd.otherIndex;
            if (cmd.kind == "bank.unlock")
            {
                if (from != bags.Count || Price == 0 || !cmd.flag) return false;
                if (!wallet.TrySpendCopper(Price)) { error = "Not enough money."; return false; }
                bags.Add(null);
                Revision++;
                error = null;
                return true;
            }

            var carried = new List<MMOItemStack>();
            foreach (var stack in pack.Slots) carried.Add(stack.Clone());
            var stored = slots.ConvertAll(stack => stack.Clone());
            switch (cmd.kind)
            {
                case "bank.deposit":
                case "bank.withdraw":
                case "bank.move":
                    var source = cmd.kind == "bank.deposit" ? carried : stored;
                    var dest = cmd.kind == "bank.withdraw" ? carried : stored;
                    if (!Valid(source, from) || source[from].IsEmpty || source[from].Item.ItemId != cmd.id ||
                        source[from].Quantity != cmd.stackCount || (source == dest && (from == to || to < 0))) return false;
                    if (!Transfer(source[from], dest, to))
                    {
                        error = dest == carried ? "Your bags are full." : "There is no room in the bank.";
                        return false;
                    }
                    break;
                case "bank.equip":
                case "bank.remove":
                    bool install = cmd.kind == "bank.equip";
                    int socket = install ? to : from;
                    if (!Valid(bags, socket)) return false;
                    var old = bags[socket];
                    MMOItemDefinition next = null;
                    if (install)
                    {
                        var origin = cmd.flag ? stored : carried;
                        if (!Valid(origin, from) || origin[from].IsEmpty || !origin[from].Item.IsContainer ||
                            origin[from].Item.ItemId != cmd.id || origin[from].Quantity != 1) return false;
                        next = origin[from].Item;
                        origin[from].Configure(old, old ? 1 : 0);
                    }
                    else
                    {
                        if (!old || old.ItemId != cmd.id) return false;
                        if (!Transfer(new MMOItemStack(old, 1), carried, -1))
                        { error = "Make room in your bags first."; return false; }
                    }
                    int start = BaseSlots;
                    for (int i = 0; i < socket; i++) if (bags[i]) start += bags[i].ContainerSlotCount;
                    int before = old ? old.ContainerSlotCount : 0;
                    int after = next ? next.ContainerSlotCount : 0;
                    for (int i = after; i < before; i++)
                        if (!stored[start + i].IsEmpty)
                        { error = "Empty the affected bank slots before removing that bag."; return false; }
                    if (before > after) stored.RemoveRange(start + after, before - after);
                    for (int i = before; i < after; i++) stored.Insert(start + i, new MMOItemStack());
                    bags[socket] = next;
                    break;
                default: return false;
            }

            using (pack.BeginUpdate())
            {
                slots = stored;
                Revision++;
                for (int i = 0; i < carried.Count; i++)
                    if (pack.Slots[i].Item != carried[i].Item || pack.Slots[i].Quantity != carried[i].Quantity)
                        pack.SetSlot(i, carried[i].Item, carried[i].Quantity);
            }
            error = null;
            return true;
        }

        private static bool Transfer(MMOItemStack source, List<MMOItemStack> dest, int index)
        {
            if (index == -1)
            {
                int left = source.Quantity;
                foreach (var stack in dest)
                    if (stack.Item == source.Item && left > 0) left = stack.Add(left);
                if (left > 0)
                {
                    var empty = dest.Find(s => s.IsEmpty);
                    if (empty == null) return false;
                    empty.Configure(source.Item, left);
                }
                source.Clear();
                return true;
            }
            if (!Valid(dest, index)) return false;
            var target = dest[index];
            if (target.Item == source.Item)
            {
                if (target.RemainingStackSpace == 0) return false;
                int remaining = target.Add(source.Quantity);
                if (remaining == 0) source.Clear();
                else source.Configure(source.Item, remaining);
                return true;
            }
            var previous = target.Clone();
            target.Configure(source.Item, source.Quantity);
            source.Configure(previous.Item, previous.Quantity);
            return true;
        }
    }
}
