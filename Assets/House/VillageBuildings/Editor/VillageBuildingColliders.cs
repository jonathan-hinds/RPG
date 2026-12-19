using System.IO;
using UnityEditor;
using UnityEngine;

// Optional import helper: only these two model names are affected.
public sealed class VillageBuildingColliders : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (assetPath.EndsWith("/VillageBuildings/SharedTextures/RoofNormal.png", System.StringComparison.OrdinalIgnoreCase))
            ((TextureImporter)assetImporter).textureType = TextureImporterType.NormalMap;
    }

    private void OnPostprocessModel(GameObject root)
    {
        if (!assetPath.StartsWith("Assets/House/VillageBuildings/Models/", System.StringComparison.Ordinal)) return;
        string model = Path.GetFileNameWithoutExtension(assetPath);
        if (model != "CrossroadsTradingHall" && model != "WayfarersLodge") return;

        foreach (MeshFilter part in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (part.sharedMesh == null) continue;
            MeshCollider collider = part.GetComponent<MeshCollider>();
            if (collider == null) collider = part.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = part.sharedMesh;
            collider.convex = false;
            collider.isTrigger = false;
            collider.enabled = true;
        }
    }
}


