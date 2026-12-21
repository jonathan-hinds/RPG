using System.Collections.Generic;
using RPGClone.Characters;
using RPGClone.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace RPGClone.UI
{
    // A render-only rig. No player scripts, colliders, audio, or session objects are duplicated.
    [RequireComponent(typeof(RawImage))]
    internal sealed class MMOCharacterModelView : MonoBehaviour, IDragHandler
    {
        internal static Camera PreviewCamera { get; private set; }
        private MMOCharacterIdentity character;
        private MMOPlayerEquipmentVisuals gear;
        private GameObject fallback;
        private RawImage view;
        private RenderTexture texture;
        private Transform stage;
        private Transform turntable;
        private int rebuildFrame;
        private float yaw = 164;

        internal void Show(MMOCharacterIdentity source, GameObject portrait)
        {
            if (view && character == source) return;
            view = GetComponent<RawImage>();
            fallback = portrait;
            Unbind();
            character = source;
            gear = source ? source.GetComponent<MMOPlayerEquipmentVisuals>() : null;
            if (isActiveAndEnabled) Bind();
        }

        private void OnEnable()
        {
            if (view) Bind();
        }

        private void Bind()
        {
            if (gear) gear.VisualsRebuilt += GearChanged;
            rebuildFrame = Time.frameCount;
        }

        // Old armor is destroyed at the end of the frame that installs its replacement.
        private void GearChanged(MMOPlayerEquipmentVisuals _) => rebuildFrame = Time.frameCount + 1;

        private void LateUpdate()
        {
            if (!view || rebuildFrame < 0 || Time.frameCount < rebuildFrame) return;
            rebuildFrame = -1;
            Release();
            if (!character) return;
            var animator = character.GetComponentInChildren<Animator>();
            if (!animator)
            {
                rebuildFrame = Time.frameCount + 15;
                return;
            }

            stage = new GameObject("Character sheet studio").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(stage.gameObject, gameObject.scene);
            stage.position = Vector3.down * 4096;
            turntable = new GameObject("Model").transform;
            turntable.gameObject.layer = gameObject.layer;
            turntable.SetParent(stage, false);
            turntable.localRotation = Quaternion.Euler(0, yaw, 0);
            CopyModel(animator);
            if (!TryFrame(out Bounds bounds))
            {
                Release();
                return;
            }

            var camera = stage.gameObject.AddComponent<Camera>();
            PreviewCamera = camera;
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x * .87f) * 1.12f;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 20;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.075f, .102f, .145f, 0);
            camera.depth = -120;
            camera.allowHDR = false;
            camera.useOcclusionCulling = false;
            camera.cullingMask = 1 << gameObject.layer;
            var data = camera.GetUniversalAdditionalCameraData();
            data.volumeLayerMask = 0;
            data.renderShadows = false;
            texture = RenderTexture.GetTemporary(552, 476, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = texture;
            turntable.position += stage.position + Vector3.forward * 8 - bounds.center;
            view.texture = texture;
            SetModelVisible(true);
        }

        private void SetModelVisible(bool visible)
        {
            view.enabled = visible;
            if (fallback) fallback.SetActive(!visible);
            foreach (Transform control in transform) control.gameObject.SetActive(visible);
        }

        private void CopyModel(Animator animator)
        {
            var nodes = new Dictionary<Transform, Transform> { [character.transform] = turntable };
            Transform Copy(Transform src)
            {
                if (!src) return null;
                if (nodes.TryGetValue(src, out var dst)) return dst;
                var parent = Copy(src.parent);
                if (!parent) return null;
                dst = new GameObject(src.name).transform;
                dst.gameObject.layer = gameObject.layer;
                dst.SetParent(parent, false);
                dst.SetLocalPositionAndRotation(src.localPosition, src == animator.transform ? Quaternion.identity : src.localRotation);
                dst.localScale = src.localScale;
                nodes.Add(src, dst);
                return dst;
            }

            var block = new MaterialPropertyBlock();
            foreach (var src in character.GetComponentsInChildren<Renderer>())
            {
                if (!src.enabled || src.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                if (!src.transform.IsChildOf(animator.transform) &&
                    !src.GetComponentInParent<MMOEquipmentVisualInstanceMarker>() &&
                    !src.GetComponentInParent<MMOAppearanceVisualInstanceMarker>()) continue;
                Renderer dst;
                if (src is SkinnedMeshRenderer skin && skin.sharedMesh)
                {
                    var clone = Copy(src.transform).gameObject.AddComponent<SkinnedMeshRenderer>();
                    clone.sharedMesh = skin.sharedMesh;
                    clone.rootBone = Copy(skin.rootBone);
                    clone.bones = System.Array.ConvertAll<Transform, Transform>(skin.bones, Copy);
                    clone.updateWhenOffscreen = true;
                    for (int i = 0; i < skin.sharedMesh.blendShapeCount; i++)
                        clone.SetBlendShapeWeight(i, skin.GetBlendShapeWeight(i));
                    dst = clone;
                }
                else if (src is MeshRenderer && src.TryGetComponent(out MeshFilter filter) && filter.sharedMesh)
                {
                    var part = Copy(src.transform).gameObject;
                    part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    dst = part.AddComponent<MeshRenderer>();
                }
                else continue;
                dst.sharedMaterials = src.sharedMaterials;
                src.GetPropertyBlock(block);
                if (!block.isEmpty) dst.SetPropertyBlock(block);
                dst.shadowCastingMode = ShadowCastingMode.Off;
                dst.receiveShadows = false;
            }

            if (!animator.runtimeAnimatorController) return;
            var idle = Copy(animator.transform).gameObject.AddComponent<Animator>();
            idle.avatar = animator.avatar;
            idle.runtimeAnimatorController = animator.runtimeAnimatorController;
            idle.applyRootMotion = false;
            idle.fireEvents = false;
            idle.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            idle.Update(0);
        }

        // Imported skin bounds often include the entire animation range. Measure the idle pose once.
        private bool TryFrame(out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            var pose = new Mesh();
            var vertices = new List<Vector3>();
            foreach (var skin in turntable.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // Compensate for imported scale before applying the rig's world matrix.
                skin.BakeMesh(pose, true);
                pose.GetVertices(vertices);
                var matrix = skin.localToWorldMatrix;
                foreach (var vertex in vertices)
                {
                    var point = matrix.MultiplyPoint3x4(vertex);
                    if (!found) bounds = new Bounds(point, Vector3.zero);
                    else bounds.Encapsulate(point);
                    found = true;
                }
            }
            DisposeObject(pose);
            return found && bounds.size.y > .01f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!turntable || eventData.button != PointerEventData.InputButton.Left) return;
            Rotate(-eventData.delta.x / view.canvas.scaleFactor);
        }

        internal void Rotate(float degrees)
        {
            if (!turntable) return;
            yaw += degrees;
            turntable.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        private void OnDisable()
        {
            Unbind();
            Release();
        }

        private void Unbind()
        {
            if (gear) gear.VisualsRebuilt -= GearChanged;
        }

        private void Release()
        {
            if (view)
            {
                SetModelVisible(false);
                view.texture = null;
            }
            if (stage)
            {
                stage.gameObject.SetActive(false);
                if (stage.TryGetComponent(out Camera camera))
                {
                    camera.targetTexture = null;
                    if (PreviewCamera == camera) PreviewCamera = null;
                }
                DisposeObject(stage.gameObject);
            }
            if (texture) RenderTexture.ReleaseTemporary(texture);
            texture = null;
        }

        private static void DisposeObject(Object item)
        {
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }
    }
}
