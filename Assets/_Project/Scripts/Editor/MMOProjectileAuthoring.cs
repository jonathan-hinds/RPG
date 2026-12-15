using System;
using System.IO;
using RPGClone.Abilities;
using RPGClone.Vfx;
using RPGClone.Vfx.Shaman;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTools
{
    /// <summary>Bakes gameplay flight settings so the headless runtime never reads renderer prefabs.</summary>
    [InitializeOnLoad]
    public static class MMOProjectileAuthoring
    {
        static MMOProjectileAuthoring() => EditorApplication.update += Check;
        private static void Check()
        {
            const string flag = "Library/DedicatedBuild/prepare-projectiles.flag";
            if (!File.Exists(flag) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;
            File.Delete(flag);
            Prepare();
        }
        public static void Prepare()
        {
            int configured = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:MMOAbilityDefinition", new[] { "Assets/_Project" }))
            {
                MMOAbilityDefinition ability = AssetDatabase.LoadAssetAtPath<MMOAbilityDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                MMOAbilityVfxDefinition visual = ability.VisualEffects;
                if (visual == null || visual.CastPrefab == null || ability.IsChanneled) continue;
                MMOProjectileSettings settings = null;
                MMOAbilityVfxProjectile generic = visual.CastPrefab.GetComponentInChildren<MMOAbilityVfxProjectile>(true);
                FrostShockProjectileVFX frost = visual.CastPrefab.GetComponentInChildren<FrostShockProjectileVFX>(true);
                if (generic != null && visual.CastPrefabControlsHitTiming)
                    settings = new MMOProjectileSettings(generic.Speed, generic.MaximumLifetime, visual.CastOriginLocalOffset, visual.HitLocalOffset);
                else if (frost != null)
                {
                    FrostShockVFXProfile profile = (FrostShockVFXProfile)new SerializedObject(frost).FindProperty("profile").objectReferenceValue;
                    if (profile == null) throw new InvalidOperationException("Projectile profile is missing: " + ability.AbilityId);
                    settings = new MMOProjectileSettings(profile.ProjectileSpeed, 1f, visual.CastOriginLocalOffset, visual.HitLocalOffset, 0.05f, 0.2f);
                }
                if (settings == null) continue;
                configured++;
                if (JsonUtility.ToJson(settings) == JsonUtility.ToJson(ability.Projectile)) continue;
                Undo.RecordObject(ability, "Author gameplay projectile flight");
                ability.ConfigureProjectile(settings);
                EditorUtility.SetDirty(ability);
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText("Library/DedicatedBuild/projectile-preparation.json", "{\"configured\":" + configured + "}");
        }
    }
}
