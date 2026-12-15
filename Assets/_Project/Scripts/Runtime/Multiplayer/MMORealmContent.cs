using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Inventory;
using RPGClone.Quests;
using UnityEngine;

namespace RPGClone.Multiplayer
{
    /// <summary>Explicit build references; runtime lookup never depends on editor asset discovery.</summary>
    public sealed class MMORealmContent : ScriptableObject
    {
        public List<MMOItemDefinition> items = new();
        public List<MMOAbilityDefinition> abilities = new();
        public List<MMOQuestDefinition> quests = new();
        public static MMORealmContent Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            Current = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            if (Current == null) Debug.LogError("Realm build content is missing. Run the dedicated build preparation command.");
        }

        public MMOItemDefinition FindItem(string id) => items.Find(item => item != null && item.ItemId == id);
        public MMOAbilityDefinition FindAbility(string id) => abilities.Find(ability => ability != null && ability.AbilityId == id);
    }
}
