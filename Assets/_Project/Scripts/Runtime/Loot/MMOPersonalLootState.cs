using System;
using System.Collections.Generic;
using RPGClone.Inventory;
using UnityEngine;

namespace RPGClone.Loot
{
    [Serializable]
    public sealed class MMOPersonalLootItemState
    {
        public string itemId;
        public int quantity;

        public MMOPersonalLootItemState()
        {
        }

        public MMOPersonalLootItemState(MMOItemStack stack)
        {
            itemId = stack != null && stack.Item != null ? stack.Item.ItemId : string.Empty;
            quantity = stack != null ? Mathf.Max(0, stack.Quantity) : 0;
        }
    }

    [Serializable]
    public sealed class MMOPersonalLootState
    {
        public string characterId;
        public string participantId;
        public List<MMOPersonalLootItemState> items = new();
        public bool looted;

        public bool HasLoot
        {
            get
            {
                if (looted)
                {
                    return false;
                }

                foreach (MMOPersonalLootItemState item in items)
                {
                    if (item != null && !string.IsNullOrWhiteSpace(item.itemId) && item.quantity > 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }

    [Serializable]
    public sealed class MMOCorpseLootState
    {
        public string sessionId;
        public string corpseId;
        public string enemySpawnId;
        public List<MMOPersonalLootState> personalLoot = new();
        public long updatedUtcTicks;
        public long revision;
        public int skinningLevel;
        public bool skinned;
        public bool HasSkin => skinningLevel > 0 && !skinned;
        public bool CanSkin(string characterId, string killId)
        {
            if (!HasSkin || string.IsNullOrEmpty(killId) || killId != corpseId || string.IsNullOrEmpty(characterId))
                return false;
            var personal = personalLoot.Find(p => p != null && p.characterId == characterId);
            return personal != null && !personal.HasLoot;
        }

        public bool HasAnyUnlootedItems()
        {
            foreach (MMOPersonalLootState state in personalLoot)
            {
                if (state != null && state.HasLoot)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
