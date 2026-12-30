using UnityEngine;
using UnityEditor;
using RPGClone.Abilities;
using RPGClone.Vfx;
using System.IO;
using System.Linq;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorTools
{
    public static class TotemReview
    {
        const string Folder = "Temp/Totems/";
        [MenuItem("Tools/RPG Clone/Totems/Install")]
        public static void Install()
        {
            foreach (var animal in Totem.All)
            foreach (var kind in new[]{"Cast","Spirit","Planted"})
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath($"Assets/Resources/Totems/{animal.Beast}{kind}.png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.maxTextureSize = 256;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            MMOAbilityContentInstaller.InstallTotems();
            foreach (var animal in Totem.All)
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<MMOAbilityDefinition>(
                    $"Assets/_Project/Configs/Abilities/{animal.AssetName}.asset"));
            foreach (var asset in new[]{"Assets/_Project/Configs/Abilities/Starter_Ability_Catalog.asset",
                "Assets/Resources/RPGClone/Realm/Content.asset","Assets/Resources/RPGClone/Starter_Trainer_Offer_Catalog.asset"})
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(asset));
            Inspect();
        }
        [MenuItem("Tools/RPG Clone/Totems/Inspect")]
        public static void Inspect()
        {
            Directory.CreateDirectory(Folder);
            using var log = new StreamWriter(Folder+"inspect.txt");
            foreach (var animal in Totem.All)
            {
                var f = Resources.Load<GameObject>("Totems/"+animal.Beast).GetComponentInChildren<MeshFilter>();
                log.WriteLine($"{animal.Title} {f.sharedMesh.bounds} {f.transform.localScale} {f.transform.rotation} {f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1)}");
            }
            var p=Object.FindFirstObjectByType<Player.MMOPlayerMotor>(FindObjectsInactive.Include);
            log.WriteLine($"scene {SceneManager.GetActiveScene().isDirty} player {p} at {p?.transform.position}");
            if(p) foreach(var a in p.GetComponentsInChildren<Animator>(true))
                log.WriteLine($"{a.name} {a.transform.localScale} {a.transform.localPosition} {a.runtimeAnimatorController} {a.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length}");
            foreach(var r in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
                log.WriteLine($"terrain {r.transform.position} {r.terrainData.size}");
        }
    }
}
