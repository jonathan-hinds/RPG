using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGClone.Player
{
    // Each cut has two vertex caches in cc_back.x local space. Sample the same
    // normalized phases and transition weights as the character's base layer.
    [DefaultExecutionOrder(220)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class MMOCloak : MonoBehaviour
    {
        [Serializable] private sealed class Track
        {
            public string name;
            public int start, count;
        }
        [Serializable] private sealed class Layout
        {
            public Track[] tracks;
            public string[] weapons;
            public int frames;
        }
        [SerializeField] private TextAsset layout, drape, mounts;
        private static readonly Dictionary<TextAsset, float[]> Buffers = new();
        private readonly Dictionary<AnimationClip, Track> tracks = new();
        private readonly List<AnimatorClipInfo> clips = new();
        private readonly List<Mount> fitted = new();
        private sealed class Mount
        {
            public Transform socketChild;
            public int offset;
            public Vector3 position;
            public Quaternion rotation;
        }
        private Animator animator;
        private Layout motion;
        private Mesh mesh;
        private float[] poses, vertices;
        private Vector3[] points;
        private int block;
        private float total;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCaches() => Buffers.Clear();

        private static float[] Read(TextAsset data)
        {
            if (Buffers.TryGetValue(data, out var cached)) return cached;
            var bytes = data.bytes;
            var result = new float[bytes.Length / sizeof(float)];
            Buffer.BlockCopy(bytes, 0, result, 0, bytes.Length);
            return Buffers[data] = result;
        }

        public void Bind(IReadOnlyList<GameObject> equipment)
        {
            animator = GetComponentInParent<Animator>();
            if (!animator || !layout || !drape || !mounts) return;
            motion = JsonUtility.FromJson<Layout>(layout.text);
            vertices = Read(drape);
            poses = Read(mounts);
            var filter = GetComponent<MeshFilter>();
            mesh = Instantiate(filter.sharedMesh);
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
            points = new Vector3[mesh.vertexCount];
            foreach (var piece in equipment)
            {
                if (!piece || piece == gameObject || !piece.TryGetComponent<MMOEquipmentVisualInstanceMarker>(out var marker)) continue;
                var visual = marker.VisualDefinition;
                if (!visual || !visual.GetAttachmentSocketName(marker.PresentationState).StartsWith("cc_back", StringComparison.Ordinal)) continue;
                block = motion.frames;
                int index = Array.IndexOf(motion.weapons, visual.name);
                if (index >= 0)
                    fitted.Add(new Mount { socketChild = piece.transform, offset = index * motion.frames });
            }
            ApplyPose();
        }

        private void LateUpdate() => ApplyPose();

        public void ApplyPose()
        {
            if (!mesh || !animator || !animator.isInitialized || animator.layerCount == 0) return;
            total = 0;
            Array.Clear(points, 0, points.Length);
            animator.GetCurrentAnimatorClipInfo(0, clips);
            Sample(animator.GetCurrentAnimatorStateInfo(0));
            if (animator.IsInTransition(0))
            {
                animator.GetNextAnimatorClipInfo(0, clips);
                Sample(animator.GetNextAnimatorStateInfo(0));
            }
            if (total <= 0) return;
            for (int i = 0; i < points.Length; i++) points[i] /= total;
            mesh.vertices = points;
            mesh.RecalculateBounds();
            foreach (var item in fitted)
                if (item.socketChild) item.socketChild.SetLocalPositionAndRotation(item.position, item.rotation);
        }

        private void Sample(AnimatorStateInfo state)
        {
            float phase = state.loop ? Mathf.Repeat(state.normalizedTime, 1) : Mathf.Clamp01(state.normalizedTime);
            foreach (var info in clips)
            {
                if (info.weight <= 0 || !info.clip) continue;
                if (!tracks.TryGetValue(info.clip, out var track))
                {
                    string clipName = info.clip.name;
                    track = Array.Find(motion.tracks, t => t.name == clipName) ??
                            Array.Find(motion.tracks, t => t.name == "CharacterTest_Idle");
                    tracks.Add(info.clip, track);
                }
                float frame = phase * (track.count - 1);
                int step = Mathf.FloorToInt(frame);
                int a = track.start + step, b = Mathf.Min(a + 1, track.start + track.count - 1);
                float t = frame - step;
                int left = (block + a) * points.Length * 3, right = (block + b) * points.Length * 3;
                for (int i = 0; i < points.Length; i++, left += 3, right += 3)
                    points[i] += info.weight * Vector3.Lerp(Position(vertices, left), Position(vertices, right), t);
                float weight = info.weight / (total + info.weight);
                foreach (var item in fitted)
                {
                    int x = (item.offset + a) * 7, y = (item.offset + b) * 7;
                    var p = Vector3.Lerp(Position(poses,x), Position(poses,y), t);
                    var q = Quaternion.Slerp(Rotation(x), Rotation(y), t);
                    item.position = total == 0 ? p : Vector3.Lerp(item.position,p,weight);
                    item.rotation = total == 0 ? q : Quaternion.Slerp(item.rotation,q,weight);
                }
                total += info.weight;
            }
        }

        private static Vector3 Position(float[] v, int i) => new(v[i], v[i+1], v[i+2]);
        private Quaternion Rotation(int i) => new(poses[i+3], poses[i+4], poses[i+5], poses[i+6]);

        private void OnDestroy()
        {
            if (!mesh) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}

