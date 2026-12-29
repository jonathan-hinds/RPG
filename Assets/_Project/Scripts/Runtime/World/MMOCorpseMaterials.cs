using System.Collections.Generic;
using UnityEngine;

namespace RPGClone.World
{
    // Gear can destroy its generated materials when the wearer is reconfigured.
    public sealed class MMOCorpseMaterials : MonoBehaviour
    {
        private readonly Dictionary<Material, Material> copies = new();

        public Material[] Capture(Renderer source)
        {
            var materials = source.sharedMaterials;
            for (int i = 0; i < materials.Length; ++i)
            {
                Material original = materials[i];
                if (!original) continue;
                if (!copies.TryGetValue(original, out var copy))
                    copies.Add(original, copy = new Material(original));
                materials[i] = copy;
            }
            return materials;
        }

        private void OnDestroy()
        {
            foreach (var mat in copies.Values)
                if (Application.isPlaying) Destroy(mat); else DestroyImmediate(mat);
        }
    }
}
