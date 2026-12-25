using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPGClone.Vfx
{
    // Transient overlays stay outside the equipment hierarchy. Follow the original rig and
    // blend shapes without modifying the character's materials or cloning gameplay components.
    internal sealed class ArmorSurface
    {
        readonly List<(Renderer source, Renderer skin)> layers = new();
        readonly Transform transform, owner;
        readonly Material material;

        public ArmorSurface(Transform parent, Transform avatar, Material shared)
        {
            transform = parent;
            owner = avatar;
            material = shared;
        }

        public Renderer SurfaceCopy(Mesh mesh, Renderer source)
        {
            var node = new GameObject(source ? "Armor coating" : "Phantom shield");
            node.transform.SetParent(transform, false);
            Renderer result;
            if (source is SkinnedMeshRenderer body)
            {
                var skin = node.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh = mesh;
                skin.bones = body.bones;
                skin.rootBone = body.rootBone;
                skin.localBounds = body.localBounds;
                skin.updateWhenOffscreen = true;
                result = skin;
            }
            else
            {
                node.AddComponent<MeshFilter>().sharedMesh = mesh;
                result = node.AddComponent<MeshRenderer>();
            }
            var materials = new Material[mesh.subMeshCount];
            System.Array.Fill(materials, material);
            result.sharedMaterials = materials;
            result.shadowCastingMode = ShadowCastingMode.Off;
            result.receiveShadows = false;
            result.lightProbeUsage = LightProbeUsage.Off;
            result.reflectionProbeUsage = ReflectionProbeUsage.Off;
            result.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return result;
        }

        public void Fit()
        {
            foreach (var layer in layers) Object.Destroy(layer.skin.gameObject);
            layers.Clear();
            foreach (var r in owner.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r.forceRenderingOff || r is not (MeshRenderer or SkinnedMeshRenderer) ||
                    !r.sharedMaterial || r.sharedMaterial.renderQueue > (int)RenderQueue.AlphaTest ||
                    r.GetComponentInParent<Canvas>() || r.GetComponentInParent<IMMOAbilityVfxInstance>() != null ||
                    r.GetComponent<PressTheAttackSurfaceOverlayMarker>()) continue;
                var mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh || mesh.subMeshCount == 0) continue;
                layers.Add((r, SurfaceCopy(mesh, r)));
            }
        }

        public void Draw(float range, MaterialPropertyBlock props)
        {
            foreach (var (source,skin) in layers)
            {
                skin.enabled = range < 55 && source && source.enabled && !source.forceRenderingOff &&
                    source.gameObject.activeInHierarchy;
                if (!skin.enabled) continue;
                if (skin is SkinnedMeshRenderer copy && source is SkinnedMeshRenderer original)
                    for (int i = 0; i < copy.sharedMesh.blendShapeCount; ++i)
                        copy.SetBlendShapeWeight(i, original.GetBlendShapeWeight(i));
                var tr = source.transform;
                skin.transform.SetPositionAndRotation(tr.position,tr.rotation);
                skin.transform.localScale = tr.lossyScale;
                skin.SetPropertyBlock(props);
            }
        }
    }
}
