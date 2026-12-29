using System;
using System.Collections.Generic;
using RPGClone.Inventory;
using UnityEngine;

namespace RPGClone.Crafting
{
    [CreateAssetMenu(menuName = "RPG Clone/Crafting/Resource sites")]
    public sealed class MMOGatheringCatalog : ScriptableObject
    {
        public List<MMOResourceType> types = new();
        public List<MMOResourceSite> sites = new();
    }

    [Serializable]
    public sealed class MMOResourceType
    {
        public MMOProfession profession;
        public MMOItemDefinition item, tool;
        public Mesh mesh;
        public Material material;
        public int required, yellow, green, gray;
        public int minYield = 1, maxYield = 3;
        public float seconds = 5, respawnSeconds = 240;

        public float Chance(int skill) => skill < required || skill >= profession.cap || skill >= gray ? 0 :
            skill >= green ? .25f : skill >= yellow ? .65f : 1;
        public float FailureChance(int skill) => .15f * Mathf.InverseLerp(yellow, required, skill);
        public string ColorHex(int skill) => skill < required ? "ff5555" : Chance(skill) switch
        {
            1f => "ff982c", .65f => "ffde48", .25f => "54dc69", _ => "aaaaaa"
        };

        public bool CanGather(int skill, MMOInventoryContainer bags, int quantity, out string failure, bool checkSpace = true)
        {
            if (skill < required) failure = $"Requires {profession.displayName} {required}.";
            else if (tool && bags.CountItem(tool) == 0) failure = $"Requires {tool.DisplayName}.";
            else if (checkSpace && !bags.CanAddItem(item, quantity)) failure = "Your bags are full.";
            else { failure = null; return true; }
            return false;
        }
    }

    [Serializable]
    public struct MMOResourceSite
    {
        public int type;
        public Vector3 position;
        public float heading, scale;
    }
}
