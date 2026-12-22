using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RPGClone.EditorTools
{
    // The source FBXs have a fixed socket rotation. Author its arc in model
    // space, then bake it relative to the animated palm for both animator layers.
    internal static class MMOWeaponSwingBaker
    {
        private const string SocketPath =
            "root/root.x/spine_01.x/spine_02.x/shoulder.r/arm_stretch.r/forearm_stretch.r/hand.r/cc_weapon.r";

        // Normalized clip time and shaft direction in player coordinates (Z forward).
        // The hand travels behind the shoulder, cuts across the front, then recovers.
        private static readonly (float time, Vector3 axis)[] Slash =
        {
            (0f, new Vector3(0.76f, 0.60f, -0.25f)),
            (0.23f, new Vector3(0.51f, 0.56f, -0.73f)),
            (0.34f, new Vector3(0.91f, 0.37f, -0.28f)),
            (0.43f, new Vector3(0.87f, 0.26f, 0.46f)),
            (0.51f, new Vector3(0.42f, 0.21f, 0.90f)),
            (0.60f, new Vector3(0f, 0.12f, 1f)),
            (0.65f, new Vector3(-0.30f, 0.04f, 0.96f)),
            (0.72f, new Vector3(-0.83f, -0.16f, 0.52f)),
            (0.81f, new Vector3(-0.30f, 0.15f, 0.95f)),
            (0.91f, new Vector3(0.88f, 0.38f, 0.31f)),
            (1f, new Vector3(0.76f, 0.60f, -0.25f))
        };

        private static readonly (float time, Vector3 axis)[] Chop =
        {
            (0f, new Vector3(-0.23f, 0.73f, 0.65f)),
            (0.14f, new Vector3(0.16f, 0.97f, 0.16f)),
            (0.28f, new Vector3(0.32f, 0.87f, -0.38f)),
            (0.38f, new Vector3(0.33f, 0.94f, -0.10f)),
            (0.45f, new Vector3(0.20f, 0.92f, 0.35f)),
            (0.53f, new Vector3(0.10f, 0.52f, 0.86f)),
            (0.65f, new Vector3(-0.05f, 0.15f, 0.99f)),
            (0.72f, new Vector3(-0.14f, 0.13f, 0.98f)),
            (0.85f, new Vector3(-0.25f, 0.44f, 0.86f)),
            (1f, new Vector3(-0.23f, 0.73f, 0.65f))
        };

        internal static void Bake(string modelPath, AnimationClip slash, AnimationClip chop)
        {
            if (slash == null || chop == null) throw new InvalidOperationException("Missing player attack clips.");
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                var socket = actor.transform.Find(SocketPath);
                if (!socket) throw new InvalidOperationException("Player model has no right weapon socket.");
                BakeClip(actor, socket, slash, Slash, Vector3.up);
                BakeClip(actor, socket, chop, Chop, Vector3.left);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void BakeClip(GameObject actor, Transform socket, AnimationClip clip,
            (float time, Vector3 axis)[] path, Vector3 planeNormal)
        {
            var bindings = AnimationUtility.GetCurveBindings(clip)
                .Where(b => b.path == SocketPath && (b.propertyName.StartsWith("m_LocalPosition.")
                    || b.propertyName.StartsWith("m_LocalRotation."))).ToArray();
            if (bindings.Length != 7) throw new InvalidOperationException("Unexpected weapon curves in " + clip.name);

            var curves = bindings.Select(_ => new AnimationCurve()).ToArray();
            int frames = Mathf.RoundToInt(clip.length * clip.frameRate);
            var grip = new Vector3(-0.004f, 0.081f, -0.012f);
            Quaternion previous = Quaternion.identity;
            int segment = 1;
            for (int frame = 0; frame <= frames; frame++)
            {
                float phase = (float)frame / frames;
                float time = phase * clip.length;
                clip.SampleAnimation(actor, time);
                Vector3 palm = socket.TransformPoint(grip);
                while (phase > path[segment].time) segment++;
                var a = path[segment - 1];
                var b = path[segment];
                Vector3 axis = Vector3.Slerp(a.axis.normalized, b.axis.normalized,
                    Mathf.InverseLerp(a.time, b.time, phase));
                // As the palms pass the cheek, turn the guard past the temple
                // and shift the grip toward the outside of the right fist.
                float clearance = path == Chop
                    ? Mathf.Min(Mathf.InverseLerp(0.18f, 0.30f, phase), Mathf.InverseLerp(0.58f, 0.50f, phase))
                    : 0f;
                axis = (axis + new Vector3(-0.125f, 0f, 0.29f) * clearance).normalized;
                palm += actor.transform.TransformVector(new Vector3(0.024f, 0f, 0.024f) * clearance);
                // +Y follows the handle. The cutting edge faces local -Z.
                var aim = Quaternion.LookRotation(Vector3.Cross(planeNormal, axis), axis)
                    * Quaternion.AngleAxis(-35f * clearance, Vector3.up);
                var rotation = Quaternion.Inverse(socket.parent.rotation) * actor.transform.rotation * aim;
                if (Quaternion.Dot(previous, rotation) < 0f)
                    rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
                previous = rotation;
                Vector3 position = socket.parent.InverseTransformPoint(palm) - rotation * Vector3.Scale(grip, socket.localScale);
                for (int i = 0; i < bindings.Length; i++)
                {
                    string key = bindings[i].propertyName;
                    int channel = "xyzw".IndexOf(key[key.Length - 1]);
                    curves[i].AddKey(time, key.StartsWith("m_LocalRotation.") ? rotation[channel] : position[channel]);
                }
            }
            AnimationUtility.SetEditorCurves(clip, bindings, curves);
            EditorUtility.SetDirty(clip);
        }
    }
}
