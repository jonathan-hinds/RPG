using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RPGClone.EditorTools
{
    // Bake evaluated Auto-Rig Pro transforms to the existing generic player skeleton.
    internal static class MMOCharacterMotionImporter
    {
        private const string Prefix = "Assets/Player/Animations/Clips/CharacterTest_";
        private const float Rate = 50;
        [Serializable] private class Source { public string[] paths; public MotionData[] clips; }
        [Serializable] private class MotionData { public string name; public int frames; public float[] data; }

        public static void ConfigureInteractions(AnimatorController controller)
        {
            var machine = controller.layers[0].stateMachine;
            ConfigureUseAndDeath(machine);
            int row = 0;
            foreach (string key in new[] { "Loot", "SitGroundDown", "SitGroundUp" })
            {
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Prefix + key + ".anim");
                if (!clip) throw new InvalidOperationException("Missing " + key);
                string phase = key + "Phase";
                if (!controller.parameters.Any(p => p.name == phase))
                    controller.AddParameter(phase, AnimatorControllerParameterType.Float);
                var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == key);
                if (!state) state = machine.AddState(key, new Vector3(700, 400 + 70 * row, 0));
                state.motion = clip;
                state.timeParameter = phase;
                state.timeParameterActive = true;
                EditorUtility.SetDirty(state);
                row++;
            }
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
        }

        private static void ConfigureUseAndDeath(AnimatorStateMachine machine)
        {
            AnimatorState Bind(string key, int row)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Prefix + key + ".anim");
                if (!clip) throw new InvalidOperationException("Missing " + key);
                // Only the hostile human driver enters this state. Leave the shared Death trigger alone.
                string name = key == "Death" ? "CinderhookDeath" : key;
                var state = machine.states.Select(child => child.state).FirstOrDefault(s => s.name == name)
                    ?? machine.AddState(name, new Vector3(990,400 + row * 70,0));
                state.motion = clip;
                state.writeDefaultValues = false;
                EditorUtility.SetDirty(state);
                return state;
            }
            var start = Bind("UseStandingStart", 0);
            var loop = Bind("UseStandingLoop", 1);
            Bind("Death", 2);
            var next = start.transitions.FirstOrDefault(t => t.destinationState == loop) ?? start.AddTransition(loop);
            next.hasExitTime = true;
            next.exitTime = 1f;
            next.duration = 0f;
            EditorUtility.SetDirty(next);
            EditorUtility.SetDirty(machine);
        }

        [MenuItem("Tools/RPG Clone/Animation/Import use and Cinderhook death")]
        public static void ImportUseAndDeath()
        {
            var clips = Bake("Library/interactionMotion.json", false);
            foreach (var role in new[] { "Outrunner", "Roadman", "Mystic" })
            {
                var path = $"Assets/_Project/Configs/CreatureInventory/Cinderhook_{role}_Animations.asset";
                var set = AssetDatabase.LoadMainAssetAtPath(path);
                using var data = new SerializedObject(set);
                data.FindProperty("death").objectReferenceValue = clips["Death"];
                data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(set);
            }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(MMOLayeredAnimationInstaller.PlayerControllerPath);
            ConfigureUseAndDeath(controller.layers[0].stateMachine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
        }

        [MenuItem("Tools/RPG Clone/Animation/Import seven character actions")]
        public static void Import()
        {
            var controls = Bake("Library/motion7.json", false);
            var set = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(Prefix+"PlayerLocomotion.asset"));
            set.FindProperty("npcWalk").objectReferenceValue = controls["Walk"];
            set.FindProperty("swimIdle").objectReferenceValue = controls["SwimIdle"];
            set.FindProperty("swimForward").objectReferenceValue = controls["Swim"];
            set.FindProperty("swimBackwards").objectReferenceValue = controls["SwimBackwards"];
            set.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(set.targetObject);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(MMOLayeredAnimationInstaller.PlayerControllerPath);
            ConfigureInteractions(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
        }

        [MenuItem("Tools/RPG Clone/Animation/Import wand shot")]
        public static void ImportShoot()
        {
            Bake("Library/shoot.json", true);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(MMOLayeredAnimationInstaller.PlayerControllerPath);
            MMOLayeredAnimationInstaller.ConfigureShoot(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
        }

        private static Dictionary<string,AnimationClip> Bake(string path, bool shoot)
        {
            var source = JsonUtility.FromJson<Source>(File.ReadAllText(path));
            if (shoot && (source.clips.Length != 1 || source.clips[0].name != "Shoot" || source.clips[0].frames != 46))
                throw new InvalidDataException("Expected only the 46-frame Shoot action.");
            var run = AssetDatabase.LoadAssetAtPath<AnimationClip>(Prefix + "Run.anim");
            var bindings = AnimationUtility.GetCurveBindings(run);
            var paths = bindings.Select(b => b.path).Distinct().ToHashSet();
            if (!paths.SetEquals(source.paths)) throw new InvalidDataException("Run skeleton differs.");
            var controls = new Dictionary<string,AnimationClip>();
            foreach (MotionData motion in source.clips)
            {
                if (motion.frames * paths.Count * 7 != motion.data.Length) throw new InvalidDataException(motion.name);
                if (motion.name == "Run") continue;
                bool loop = motion.name == "Walk" || motion.name == "UseStandingLoop"
                    || motion.name.StartsWith("Swim", StringComparison.Ordinal);
                string file = Prefix + motion.name + ".anim";
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
                if (!clip)
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset(clip, file);
                }
                clip.ClearCurves();
                clip.name = "CharacterTest_" + motion.name;
                clip.frameRate = Rate;
                var props = new List<EditorCurveBinding>();
                var curves = new List<AnimationCurve>();
                for (int bone = 0; bone < source.paths.Length; bone++)
                {
                    int stride = paths.Count * 7;
                    int first = bone * 7;
                    for (int i = 1; i < motion.frames; i++)
                    {
                        int pos = first + stride * i + 3;
                        float dot = 0;
                        for (int j = 0; j < 4; j++) dot += motion.data[pos+j] * motion.data[pos+j-stride];
                        if (dot < 0) for (int j = 0; j < 4; j++) motion.data[pos+j] *= -1;
                    }

                    for (int axis = 0; axis < 10; axis++)
                    {
                        string property = axis < 3 ? "m_LocalPosition." + "xyz"[axis] :
                            axis < 7 ? "m_LocalRotation." + "xyzw"[axis-3] : "m_LocalScale." + "xyz"[axis-7];
                        float Value(int f) => axis >= 7 ? 1 : motion.data[first + f * stride + axis];
                        var keys = new Keyframe[motion.frames];
                        bool constant = true;
                        for (int i = 0; i < keys.Length; i++)
                        {
                            float value = Value(i);
                            if (!float.IsFinite(value)) throw new InvalidDataException(property);
                            constant &= Mathf.Abs(value - Value(0)) < .000002f;
                            float tangent = (i == 0 || i == keys.Length-1) ?
                                (loop ? (Value(1)-Value(keys.Length-2)) * Rate * .5f : 0) :
                                (Value(i+1)-Value(i-1)) * Rate * .5f;
                            keys[i] = new Keyframe(i/Rate,value,tangent,tangent);
                        }
                        props.Add(EditorCurveBinding.FloatCurve(source.paths[bone],typeof(Transform),property));
                        curves.Add(constant ? AnimationCurve.Constant(0,(keys.Length-1)/Rate,Value(0)) : new AnimationCurve(keys));
                    }
                }
                AnimationUtility.SetEditorCurves(clip,props.ToArray(),curves.ToArray());
                clip.EnsureQuaternionContinuity();
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.startTime = 0;
                settings.stopTime = (motion.frames-1)/Rate;
                settings.loopTime = loop;
                settings.loopBlend = false;
                settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
                AnimationUtility.SetAnimationClipSettings(clip,settings);
                EditorUtility.SetDirty(clip);
                AssetDatabase.SaveAssetIfDirty(clip);
                controls.Add(motion.name,clip);
            }
            return controls;
        }
    }
}
