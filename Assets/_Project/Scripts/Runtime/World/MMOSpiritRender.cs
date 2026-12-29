using System.Collections.Generic;
using RPGClone.Services;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace RPGClone.World
{
    // Scope material changes to one world-camera render. Equipment refreshes, portrait
    // renders and avatars instantiated from the local rig always see the real materials.
    public sealed class MMOSpiritRender : MonoBehaviour
    {
        private readonly Dictionary<Material, Material> replacements = new();
        private readonly List<Renderer> parts = new();
        private readonly List<(Renderer renderer, List<Material> original)> saved = new();
        private readonly Stack<List<Material>> pool = new();
        private readonly List<Material> tinted = new();
        private bool healer;
        private Shader shader;
        private VeilPass pass;
        public bool Hidden { get; set; }
        public Camera Camera { get; set; }

        public void Configure(bool isHealer, bool showVeil = false)
        {
            healer = isHealer;
            var art = MMOGraveyardArt.Load();
            shader = art.spirit;
            pass = showVeil ? new VeilPass(art.veil) : null;
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            Restore();
            foreach (var mat in replacements.Values)
                if (Application.isPlaying) Destroy(mat); else DestroyImmediate(mat);
            replacements.Clear();
        }

        private void Begin(ScriptableRenderContext context, Camera camera)
        {
            if (!shader || camera != (Camera ? Camera : MMORuntimeSceneReferences.MainCamera)) return;
            if (pass != null) camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
            GetComponentsInChildren(false, parts);
            foreach (var part in parts)
            {
                if (!part.enabled || part.forceRenderingOff) continue;
                if (Hidden)
                {
                    saved.Add((part,null));
                    part.forceRenderingOff = true;
                    continue;
                }
                if (part is not (SkinnedMeshRenderer or MeshRenderer) || part.GetComponent<TextMesh>()) continue;
                var original = pool.Count > 0 ? pool.Pop() : new List<Material>();
                part.GetSharedMaterials(original);
                tinted.Clear();
                for (int i=0; i<original.Count; ++i)
                {
                    var source = original[i];
                    if (!source) { tinted.Add(null); continue; }
                    if (!replacements.TryGetValue(source, out var mat))
                    {
                        mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                        if (source.HasProperty("_BaseMap") || source.HasProperty("_MainTex"))
                            mat.mainTexture = source.mainTexture;
                        mat.SetFloat("_Healer", healer ? 1 : 0);
                        replacements.Add(source,mat);
                    }
                    tinted.Add(mat);
                }
                saved.Add((part,original));
                part.SetSharedMaterials(tinted);
            }
        }

        private void End(ScriptableRenderContext context, Camera camera)
        {
            if (saved.Count > 0 && camera == (Camera ? Camera : MMORuntimeSceneReferences.MainCamera)) Restore();
        }

        private void Restore()
        {
            foreach (var (part, materials) in saved)
            {
                if (!part) continue;
                if (materials == null) part.forceRenderingOff = false;
                else
                {
                    part.SetSharedMaterials(materials);
                    pool.Push(materials);
                }
            }
            saved.Clear();
        }

        private sealed class VeilPass : ScriptableRenderPass
        {
            private readonly Material veil;
            private sealed class Data { internal TextureHandle color; internal Material veil; }
            internal VeilPass(Material material)
            {
                veil = material;
                renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var buffers = frameData.Get<UniversalResourceData>();
                if (buffers.isActiveTargetBackBuffer) return;
                var destination = graph.CreateTexture(buffers.cameraColor, "Spirit realm");
                using (var builder = graph.AddRasterRenderPass<Data>("Spirit realm",out var data))
                {
                    data.color = buffers.cameraColor;
                    data.veil = veil;
                    builder.UseTexture(data.color);
                    builder.SetRenderAttachment(destination,0);
                    builder.SetRenderFunc(static (Data input, RasterGraphContext ctx) =>
                    {
                        RTHandle source = input.color;
                        Vector2 scale = source.useScaling ? (Vector2)source.rtHandleProperties.rtHandleScale : Vector2.one;
                        Blitter.BlitTexture(ctx.cmd,source,scale,input.veil,0);
                    });
                }
                buffers.cameraColor = destination;
            }
        }
    }
}
