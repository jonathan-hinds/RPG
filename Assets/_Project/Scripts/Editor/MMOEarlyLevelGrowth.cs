using System;
using RPGClone.Characters;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTools
{
    // Publish ordinary stat gain overrides. Level-up, save reconstruction, the server
    // and the external planner all consume the same serialized data.
    public static class MMOEarlyLevelGrowth
    {
        [MenuItem("Tools/RPG Clone/Progression/Apply early class growth")]
        public static void Apply()
        {
            foreach (var job in new[] { "Warrior", "Shaman", "Mage" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<MMOLevelProgressionDefinition>(
                    $"Assets/_Project/Configs/Progression/{job}_Level_Progression.asset");
                var serialized = new SerializedObject(asset);
                var defaults = serialized.FindProperty("defaultStatGainsPerLevel");
                var levels = serialized.FindProperty("levelOverrides");
                for (int level = 2; level <= 20; level++)
                {
                    var row = levels.GetArrayElementAtIndex(level - 2);
                    if (row.FindPropertyRelative("level").intValue != level)
                        throw new InvalidOperationException($"Missing XP row for {job} level {level}");
                    int stamina = job switch
                    {
                        "Warrior" => level is 2 or 3 or 8 ? 1 : 2,
                        "Shaman" => level is 2 or 3 or 5 or 8 or 12 or 16 ? 1 : 2,
                        _ => level >= 7 && level % 2 == 1 ? 2 : 1
                    };
                    bool custom = stamina != defaults.FindPropertyRelative("stamina").intValue;
                    row.FindPropertyRelative("overrideStatGains").boolValue = custom;
                    if (!custom) continue;
                    var gains = row.FindPropertyRelative("statGains");
                    foreach (string field in new[] { "strength", "agility", "intellect", "spirit",
                        "armor", "attackPower", "spellPower", "meleeMinDamage", "meleeMaxDamage" })
                        gains.FindPropertyRelative(field).boxedValue = defaults.FindPropertyRelative(field).boxedValue;
                    gains.FindPropertyRelative("stamina").intValue = stamina;
                }
                serialized.ApplyModifiedProperties();
                AssetDatabase.SaveAssetIfDirty(asset);
            }
        }
    }
}
