using System.Collections.Generic;
using RPGClone.Characters;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace RPGClone.UI
{
    // One row of portraits. Only draw the existing client-side meshes, without
    // copying actors, changing their layers or rendering the surrounding scene.
    internal sealed class MMOUnitPortraits : System.IDisposable
    {
        private const int TileSize = 128;
        private readonly List<Subject> subjects = new();
        // Direct draws don't contribute to Unity's camera visibility test. Track
        // just the skins we enabled, including players shown in two frames.
        private readonly HashSet<SkinnedMeshRenderer> visibleSkins = new();
        private readonly List<SkinnedMeshRenderer> keptAwake = new();
        private readonly PortraitPass pass = new();
        private Camera camera;
        private UniversalAdditionalCameraData cameraData;
        private RenderTexture atlas;
        private float nextRender;

        internal void Update(MMOUnitFrameView player, MMOUnitFrameView target, List<MMOUnitFrameView> party)
        {
            int count = 2 + party.Count;
            bool refresh = subjects.Count != count || Time.unscaledTime >= nextRender;
            while (subjects.Count < count) subjects.Add(new Subject());
            while (subjects.Count > count)
            {
                subjects[^1].Clear();
                subjects.RemoveAt(subjects.Count - 1);
            }

            for (int i = 0; i < count; i++)
            {
                var frame = i == 0 ? player : i == 1 ? target : party[i - 2];
                refresh |= subjects[i].Bind(frame);
            }

            if (!refresh)
            {
                if (camera) camera.enabled = false;
                return;
            }
            nextRender = Time.unscaledTime + 1f / 30f;

            visibleSkins.Clear();
            bool any = false;
            for (int i = 0; i < count; i++)
            {
                var subject = subjects[i];
                if (!subject.Prepare(visibleSkins))
                {
                    if (subject.Frame) subject.Frame.SetLivePortrait(null, default);
                    continue;
                }

                if (!any) EnsureCamera(count);
                any = true;
                subject.Frame.SetLivePortrait(atlas, new Rect((float)i / count, 0, 1f / count, 1));
            }
            RestoreUnusedSkins();
            foreach (var skin in visibleSkins)
            {
                if (skin.updateWhenOffscreen) continue;
                skin.updateWhenOffscreen = true;
                keptAwake.Add(skin);
            }
            if (camera) camera.enabled = any;
        }

        private void RestoreUnusedSkins()
        {
            for (int i = keptAwake.Count - 1; i >= 0; i--)
            {
                var skin = keptAwake[i];
                if (skin && visibleSkins.Contains(skin)) continue;
                if (skin) skin.updateWhenOffscreen = false;
                keptAwake.RemoveAt(i);
            }
        }

        private void EnsureCamera(int count)
        {
            if (!camera)
            {
                camera = new GameObject("Unit Portrait Camera", typeof(Camera)).GetComponent<Camera>();
                camera.enabled = false;
                camera.depth = -110;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.095f, .12f, .145f, 1);
                camera.allowHDR = false;
                camera.allowMSAA = false;
                camera.cullingMask = 0;
                camera.useOcclusionCulling = false;
                cameraData = camera.GetUniversalAdditionalCameraData();
                cameraData.renderShadows = false;
                cameraData.requiresDepthTexture = false;
                cameraData.requiresColorTexture = false;
                pass.subjects = subjects;
                RenderPipelineManager.beginCameraRendering += Enqueue;
            }

            // Sample the world's volume stack, including the normal pixelation feature.
            var world = Camera.main;
            if (world && world.TryGetComponent(out UniversalAdditionalCameraData data))
            {
                cameraData.volumeLayerMask = data.volumeLayerMask;
                cameraData.volumeTrigger = data.volumeTrigger ? data.volumeTrigger : world.transform;
            }

            if (atlas && atlas.width == count * TileSize) return;
            ReleaseAtlas();
            atlas = RenderTexture.GetTemporary(count * TileSize, TileSize, 24, RenderTextureFormat.ARGB32);
            atlas.filterMode = FilterMode.Bilinear;
            camera.targetTexture = atlas;
        }

        private void Enqueue(ScriptableRenderContext context, Camera current)
        {
            if (current == camera) cameraData.scriptableRenderer.EnqueuePass(pass);
        }

        private void ReleaseAtlas()
        {
            if (camera) camera.targetTexture = null;
            if (atlas) RenderTexture.ReleaseTemporary(atlas);
            atlas = null;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            visibleSkins.Clear();
            RestoreUnusedSkins();
            foreach (var subject in subjects) subject.Clear();
            ReleaseAtlas();
            if (!camera) return;
            camera.enabled = false;
            if (Application.isPlaying) Object.Destroy(camera.gameObject);
            else Object.DestroyImmediate(camera.gameObject);
        }

        private sealed class PortraitPass : ScriptableRenderPass
        {
            internal List<Subject> subjects;
            private sealed class PassData
            {
                internal List<Subject> subjects;
                internal UniversalCameraData camera;
            }

            internal PortraitPass() => renderPassEvent = RenderPassEvent.AfterRenderingTransparents;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                using var builder = graph.AddRasterRenderPass<PassData>("Unit portraits", out var data);
                data.subjects = subjects;
                data.camera = frameData.Get<UniversalCameraData>();
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.ReadWrite);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (PassData input, RasterGraphContext context) =>
                {
                    var descriptor = input.camera.cameraTargetDescriptor;
                    var cmd = context.cmd;
                    float width = (float)descriptor.width / input.subjects.Count;
                    for (int i = 0; i < input.subjects.Count; i++)
                    {
                        var subject = input.subjects[i];
                        if (!subject.Ready) continue;
                        cmd.SetViewport(new Rect(i * width, 0, width, descriptor.height));
                        subject.Draw(cmd);
                    }
                    cmd.SetViewport(new Rect(0, 0, descriptor.width, descriptor.height));
                    cmd.SetViewProjectionMatrices(input.camera.GetViewMatrix(), input.camera.GetProjectionMatrix());
                });
            }
        }

        private static bool ImportedPart(Transform node) =>
            node.GetComponentInParent<Player.MMOEquipmentVisualInstanceMarker>() ||
            node.GetComponentInParent<MMOAppearanceVisualInstanceMarker>();

        private static Transform FindHead(Animator animator)
        {
            if (ImportedPart(animator.transform)) return null;
            if (animator.isHuman && animator.GetBoneTransform(HumanBodyBones.Head) is Transform humanoid)
                return humanoid;

            // Armor can contain its own complete rig, including a head.x under
            // the boots. Follow the animated spine on players and humanoid NPCs.
            var rig = animator.transform;
            var head = rig.Find("root/root.x/spine_01.x/spine_02.x/neck.x/head.x");
            if (head) return head;

            foreach (var bone in rig.GetComponentsInChildren<Transform>())
                if (bone.name is "head.x" or "CC_Base_Head" or "Head" or "head" && !ImportedPart(bone))
                    return bone;
            return null;
        }

        private sealed class Subject
        {
            internal MMOUnitFrameView Frame { get; private set; }
            internal bool Ready { get; private set; }
            private MMOCharacterIdentity character;
            private Transform head;
            private Transform rig;
            private readonly List<Renderer> parts = new();
            private readonly List<Material> materials = new();
            private int childCount;
            private float nextScan;
            private float radius;
            private bool quadruped;
            private Vector3 focusOffset;

            internal bool Bind(MMOUnitFrameView frame)
            {
                var source = frame && frame.isActiveAndEnabled ? frame.BoundCharacter : null;
                if (Frame == frame && character == source && (character || !Ready)) return false;
                Clear();
                Frame = frame;
                character = source;
                return true;
            }

            internal void Clear()
            {
                if (Frame) Frame.SetLivePortrait(null, default);
                Frame = null;
                character = null;
                head = rig = null;
                parts.Clear();
                nextScan = 0;
                Ready = false;
            }

            internal bool Prepare(HashSet<SkinnedMeshRenderer> visibleSkins)
            {
                Ready = false;
                if (!character || !character.gameObject.activeInHierarchy) return false;

                // Appearance and gear can arrive after the identity, or be replaced
                // while the same remote player remains selected.
                if (Time.unscaledTime >= nextScan || character.transform.childCount != childCount)
                {
                    childCount = character.transform.childCount;
                    nextScan = Time.unscaledTime + .35f;
                    if (!rig || !head || !rig.gameObject.activeInHierarchy) FindRig();
                    character.GetComponentsInChildren(false, parts);
                    for (int i = parts.Count - 1; i >= 0; i--)
                    {
                        var part = parts[i];
                        if (part is not (SkinnedMeshRenderer or MeshRenderer) ||
                            !(rig && part.transform.IsChildOf(rig)) && !ImportedPart(part.transform))
                            parts.RemoveAt(i);
                    }
                }

                if (!rig || !head) return false;
                foreach (var part in parts)
                {
                    if (!Visible(part)) continue;
                    if (part is SkinnedMeshRenderer skin) visibleSkins.Add(skin);
                    Ready = true;
                }
                return Ready;
            }

            private static bool Visible(Renderer part) => part && part.enabled && !part.forceRenderingOff
                && part.gameObject.activeInHierarchy && part.shadowCastingMode != ShadowCastingMode.ShadowsOnly;

            private void FindRig()
            {
                rig = head = null;
                foreach (var animator in character.GetComponentsInChildren<Animator>())
                {
                    if (!animator.enabled) continue;
                    head = FindHead(animator);
                    if (!head) continue;
                    rig = animator.transform;
                    break;
                }
                if (!head) return;

                // The creatures' authored capsules run along the back for four-legged
                // rigs. Use their stable length rather than changing animation bounds.
                var capsule = character.GetComponent<CapsuleCollider>();
                quadruped = capsule && capsule.direction == 2;
                float length = capsule ? capsule.height :
                    character.TryGetComponent(out CharacterController controller) ? controller.height : 2f;
                var scale = character.transform.lossyScale;
                radius = length * (quadruped ? scale.z * .235f : scale.y * .195f);
                focusOffset = quadruped ? new Vector3(0, -.035f, .19f) :
                    capsule ? new Vector3(0, .12f, .08f) : new Vector3(0, .36f, .19f);
            }

            internal void Draw(RasterCommandBuffer cmd)
            {
                if (!head || !rig || !Frame) return;
                // Follow the joint's translation, leaving head turns and nods visible.
                var facing = rig.rotation;
                float side = Frame.FrameStyle == MMOUnitFrameStyle.Target ? -1 : 1;
                var rotation = facing * Quaternion.Euler(quadruped ? -7 : 4, 180 + side * (quadruped ? 34 : 24), 0);
                var focus = head.position + facing * focusOffset * radius;
                var position = focus - rotation * Vector3.forward * (4 * radius);
                var view = Matrix4x4.TRS(position, rotation, new Vector3(1, 1, -1)).inverse;
                cmd.SetViewProjectionMatrices(view, Matrix4x4.Ortho(-radius, radius, -radius, radius, .01f, 8 * radius));
                foreach (var part in parts)
                {
                    if (!Visible(part)) continue;
                    part.GetSharedMaterials(materials);
                    // Pass zero is the visible surface on the project's character shader.
                    for (int submesh = 0; submesh < materials.Count; submesh++)
                        if (materials[submesh]) cmd.DrawRenderer(part, materials[submesh], submesh, 0);
                }
            }
        }
    }
}
