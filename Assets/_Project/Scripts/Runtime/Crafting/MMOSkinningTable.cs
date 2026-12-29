using System;
using System.Collections.Generic;
using RPGClone.Enemies;
using RPGClone.Inventory;
using UnityEngine;

namespace RPGClone.Crafting
{
    [CreateAssetMenu(menuName = "RPG Clone/Crafting/Skinning Table")]
    public sealed class MMOSkinningTable : ScriptableObject
    {
        [Serializable]
        public sealed class Tier
        {
            public int minLevel;
            public int scraps, light, hide, medium;
        }

        public List<MMOEnemyDefinition> wildlife = new();
        public MMOItemDefinition knife, scraps, light, hide, medium;
        public List<Tier> tiers = new();
        public const float Seconds = 3f;
        private static MMOSkinningTable instance;
        public static MMOSkinningTable Current => instance ? instance :
            instance = Resources.Load<MMOSkinningTable>("RPGClone/Professions/SkinningTable");

        public MMOItemDefinition Yield(int level, int roll)
        {
            var tier = tiers.FindLast(t => level >= t.minLevel);
            if (tier == null || roll < 0 || roll >= 100) return null;
            if ((roll -= tier.scraps) < 0) return scraps;
            if ((roll -= tier.light) < 0) return light;
            if ((roll -= tier.hide) < 0) return hide;
            return roll < tier.medium ? medium : null;
        }

        public bool CanGather(int level, int skill, MMOInventoryContainer bags, MMOItemDefinition reward, out string failure, bool checkSpace = true)
        {
            if (skill < Required(level)) failure = $"Requires Skinning {Required(level)}.";
            else if (!knife || bags.CountItem(knife) < 1) failure = "Requires a Skinning Knife in your bags.";
            else if (!reward || checkSpace && !bags.CanAddItem(reward, 1)) failure = "Your bags are full.";
            else
            {
                failure = null;
                return true;
            }
            return false;
        }

        public static int Required(int level) => level >= 20 ? level * 5 : Mathf.Max(1, (level - 10) * 10);

        // The Highlands currently top out at level 10. Keep the upper wildlife useful through Apprentice.
        public static float Chance(int level, int skill, int cap)
        {
            if (skill < Required(level) || skill >= cap) return 0;
            int difficulty = Mathf.Max(Required(level), level * 5);
            return skill < difficulty ? .90f : skill < difficulty + 20 ? .65f : skill < difficulty + 40 ? .25f : 0;
        }

        public static string DifficultyColor(int level, int skill, int cap)
        {
            if (skill < Required(level)) return "ff5050";
            float chance = Chance(level, skill, cap);
            return chance > .8f ? "ff9626" : chance > .5f ? "ffe137" : chance > 0 ? "58d95b" : "aaaaaa";
        }
    }
}
