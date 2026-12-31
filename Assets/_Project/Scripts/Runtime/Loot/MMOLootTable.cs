using System.Collections.Generic;
using RPGClone.Inventory;
using RPGClone.Quests;
using UnityEngine;

namespace RPGClone.Loot
{
    [CreateAssetMenu(menuName = "RPG Clone/Loot/Loot Table", fileName = "LootTable")]
    public sealed class MMOLootTable : ScriptableObject
    {
        [SerializeField] private List<MMOLootTableEntry> entries = new();

        public IReadOnlyList<MMOLootTableEntry> Entries => entries;

        public List<MMOItemStack> GenerateLoot()
        {
            return GenerateLoot(null);
        }

        public List<MMOItemStack> GenerateLoot(GameObject looter, int enemyLevel = 1)
        {
            enemyLevel = Mathf.Max(1, enemyLevel);
            List<MMOItemStack> generatedLoot = new();
            MMOQuestLog questLog = looter != null ? looter.GetComponent<MMOQuestLog>() : null;
            foreach (MMOLootTableEntry entry in entries)
            {
                if (entry == null || entry.Item == null || !entry.IncludesLevel(enemyLevel)
                    || !CanGenerateEntry(entry, questLog) || Random.value > entry.DropChance)
                {
                    continue;
                }

                // Currency ranges are copper per enemy level. Roll once per eligible character.
                int scale = entry.Item.ItemType == MMOItemType.Currency ? enemyLevel : 1;
                int quantity = Random.Range(entry.MinQuantity * scale, entry.MaxQuantity * scale + 1);
                if (quantity > 0)
                {
                    generatedLoot.Add(new MMOItemStack(entry.Item, quantity));
                }
            }

            return generatedLoot;
        }

        // The personal roll and the claim can be minutes apart. Another corpse may have
        // supplied the last quest item, or its owner may have abandoned the quest.
        public bool CanClaimQuestDrop(MMOItemDefinition item, MMOQuestLog log, int enemyLevel)
        {
            if (!item || item.ItemType != MMOItemType.Quest || !log) return false;
            foreach (var entry in entries)
                if (entry != null && entry.Item == item && entry.IncludesLevel(enemyLevel)
                    && CanGenerateEntry(entry, log)) return true;
            return false;
        }

        private static bool CanGenerateEntry(MMOLootTableEntry entry, MMOQuestLog questLog)
        {
            if (entry.RequiredQuest == null)
            {
                return true;
            }

            return questLog != null
                && (!entry.OnlyDropWhileQuestNeedsItem || questLog.NeedsQuestItem(entry.RequiredQuest, entry.Item));
        }

        public void Configure(IEnumerable<MMOLootTableEntry> newEntries)
        {
            entries = newEntries != null ? new List<MMOLootTableEntry>(newEntries) : new List<MMOLootTableEntry>();
        }
    }
}
