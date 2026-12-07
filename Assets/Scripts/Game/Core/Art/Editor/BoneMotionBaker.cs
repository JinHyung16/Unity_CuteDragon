using System.Collections.Generic;
using System.Text;
using Game.World;
using UnityEditor;
using UnityEngine;

namespace Game.Core
{
    public static class BoneMotionBaker
    {
        public const string ClipFolder = "Assets/_Art/Characters/Animations";

        private const float NeutralTolerance = 0.0001f;

        public static string ClipPath(GameObject prefab)
        {
            return ClipFolder + "/" + prefab.name + ".anim";
        }

        public static CharacterMotion MotionOf(GameObject prefab)
        {
            var sway = prefab.GetComponent<CharacterSwayVisual>();
            if (sway == null)
            {
                return null;
            }
            return new SerializedObject(sway).FindProperty("_motion").objectReferenceValue as CharacterMotion;
        }

        public static string Bake(GameObject prefab, AnimationClip clip)
        {
            var motion = MotionOf(prefab);
            var report = new StringBuilder();
            var tracks = new List<CharacterMotion.BoneTrack>();
            var bindings = AnimationUtility.GetCurveBindings(clip);
            var quaternionPaths = new HashSet<string>();

            foreach (var binding in bindings)
            {
                var bone = Find(prefab, binding.path);
                if (bone == null)
                {
                    report.AppendLine("본을 찾지 못함: " + binding.path);
                    continue;
                }
                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                if (binding.type == typeof(Transform))
                {
                    switch (binding.propertyName)
                    {
                        case "localEulerAnglesRaw.z":
                        case "localEulerAngles.z":
                            AddTrack(tracks, binding.path, BoneChannelType.Rotation, RotationDelta(curve, bone.localEulerAngles.z), 0f);
                            continue;
                        case "localEulerAnglesRaw.x":
                        case "localEulerAnglesRaw.y":
                        case "localEulerAngles.x":
                        case "localEulerAngles.y":
                        case "m_LocalPosition.z":
                        case "m_LocalScale.z":
                            continue;
                        case "m_LocalRotation.x":
                        case "m_LocalRotation.y":
                        case "m_LocalRotation.z":
                        case "m_LocalRotation.w":
                            quaternionPaths.Add(binding.path);
                            continue;
                        case "m_LocalPosition.x":
                            AddTrack(tracks, binding.path, BoneChannelType.PositionX, Map(curve, 1f, -bone.localPosition.x), 0f);
                            continue;
                        case "m_LocalPosition.y":
                            AddTrack(tracks, binding.path, BoneChannelType.PositionY, Map(curve, 1f, -bone.localPosition.y), 0f);
                            continue;
                        case "m_LocalScale.x":
                            AddTrack(tracks, binding.path, BoneChannelType.ScaleX, Map(curve, 1f / bone.localScale.x, 0f), 1f);
                            continue;
                        case "m_LocalScale.y":
                            AddTrack(tracks, binding.path, BoneChannelType.ScaleY, Map(curve, 1f / bone.localScale.y, 0f), 1f);
                            continue;
                    }
                }
                if (binding.type == typeof(SpriteRenderer))
                {
                    var color = bone.GetComponent<SpriteRenderer>().color;
                    switch (binding.propertyName)
                    {
                        case "m_Color.r":
                            AddTrack(tracks, binding.path, BoneChannelType.ColorRed, Map(curve, 1f / color.r, 0f), 1f);
                            continue;
                        case "m_Color.g":
                            AddTrack(tracks, binding.path, BoneChannelType.ColorGreen, Map(curve, 1f / color.g, 0f), 1f);
                            continue;
                        case "m_Color.b":
                            AddTrack(tracks, binding.path, BoneChannelType.ColorBlue, Map(curve, 1f / color.b, 0f), 1f);
                            continue;
                        case "m_Color.a":
                            continue;
                        case "m_SortingOrder":
                            AddTrack(tracks, binding.path, BoneChannelType.SortingOrder,
                                Map(curve, 1f, -bone.GetComponent<SpriteRenderer>().sortingOrder), 0f);
                            continue;
                    }
                }
                report.AppendLine("담지 않는 값: " + binding.path + " " + binding.type.Name + "." + binding.propertyName);
            }

            foreach (var path in quaternionPaths)
            {
                var bone = Find(prefab, path);
                AddTrack(tracks, path, BoneChannelType.Rotation, QuaternionDelta(clip, path, bone.localEulerAngles.z), 0f);
            }

            var so = new SerializedObject(motion);
            so.FindProperty("_motionSeconds").floatValue = clip.length;
            var list = so.FindProperty("_trackArray");
            list.arraySize = tracks.Count;
            for(int i = 0; i < tracks.Count; ++i)
            {
                var item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("_path").stringValue = tracks[i].Path;
                item.FindPropertyRelative("_channel").enumValueIndex = (int)tracks[i].Channel;
                item.FindPropertyRelative("_curve").animationCurveValue = tracks[i].Curve;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(motion);
            AssetDatabase.SaveAssets();
            report.Insert(0, motion.name + " 에 저장: 트랙 " + tracks.Count + "개, 한 바퀴 " + clip.length.ToString("F3") + "초\n");
            return report.ToString();
        }

        public static AnimationClip ClipFromMotion(GameObject prefab)
        {
            var motion = MotionOf(prefab);
            var so = new SerializedObject(motion);
            var seconds = so.FindProperty("_motionSeconds").floatValue;
            var list = so.FindProperty("_trackArray");
            var clip = new AnimationClip { legacy = true, frameRate = 30f };
            for(int i = 0; i < list.arraySize; ++i)
            {
                var item = list.GetArrayElementAtIndex(i);
                var path = item.FindPropertyRelative("_path").stringValue;
                var channel = (BoneChannelType)item.FindPropertyRelative("_channel").enumValueIndex;
                var curve = item.FindPropertyRelative("_curve").animationCurveValue;
                var bone = Find(prefab, path);
                switch (channel)
                {
                    case BoneChannelType.Rotation:
                        var euler = bone.localEulerAngles;
                        Set(clip, path, typeof(Transform), "localEulerAnglesRaw.x", AnimationCurve.Constant(0f, seconds, euler.x));
                        Set(clip, path, typeof(Transform), "localEulerAnglesRaw.y", AnimationCurve.Constant(0f, seconds, euler.y));
                        Set(clip, path, typeof(Transform), "localEulerAnglesRaw.z", Map(curve, 1f, euler.z));
                        break;
                    case BoneChannelType.PositionX:
                        Set(clip, path, typeof(Transform), "m_LocalPosition.x", Map(curve, 1f, bone.localPosition.x));
                        break;
                    case BoneChannelType.PositionY:
                        Set(clip, path, typeof(Transform), "m_LocalPosition.y", Map(curve, 1f, bone.localPosition.y));
                        break;
                    case BoneChannelType.ScaleX:
                        Set(clip, path, typeof(Transform), "m_LocalScale.x", Map(curve, bone.localScale.x, 0f));
                        break;
                    case BoneChannelType.ScaleY:
                        Set(clip, path, typeof(Transform), "m_LocalScale.y", Map(curve, bone.localScale.y, 0f));
                        break;
                    case BoneChannelType.ColorRed:
                        Set(clip, path, typeof(SpriteRenderer), "m_Color.r", Map(curve, bone.GetComponent<SpriteRenderer>().color.r, 0f));
                        break;
                    case BoneChannelType.ColorGreen:
                        Set(clip, path, typeof(SpriteRenderer), "m_Color.g", Map(curve, bone.GetComponent<SpriteRenderer>().color.g, 0f));
                        break;
                    case BoneChannelType.ColorBlue:
                        Set(clip, path, typeof(SpriteRenderer), "m_Color.b", Map(curve, bone.GetComponent<SpriteRenderer>().color.b, 0f));
                        break;
                    case BoneChannelType.SortingOrder:
                        Set(clip, path, typeof(SpriteRenderer), "m_SortingOrder", Map(curve, 1f, bone.GetComponent<SpriteRenderer>().sortingOrder));
                        break;
                }
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.stopTime = seconds;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static Transform Find(GameObject prefab, string path)
        {
            return string.IsNullOrEmpty(path) ? prefab.transform : prefab.transform.Find(path);
        }

        private static void Set(AnimationClip clip, string path, global::System.Type type, string property, AnimationCurve curve)
        {
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), curve);
        }

        private static void AddTrack(List<CharacterMotion.BoneTrack> tracks, string path, BoneChannelType channel,
            AnimationCurve curve, float neutral)
        {
            for(int i = 0; i < curve.length; ++i)
            {
                if (Mathf.Abs(curve.keys[i].value - neutral) > NeutralTolerance)
                {
                    tracks.Add(new CharacterMotion.BoneTrack(path, channel, curve));
                    return;
                }
            }
        }

        private static AnimationCurve Map(AnimationCurve source, float scale, float offset)
        {
            var keys = source.keys;
            for(int i = 0; i < keys.Length; ++i)
            {
                keys[i].value = keys[i].value * scale + offset;
                keys[i].inTangent *= scale;
                keys[i].outTangent *= scale;
            }
            return new AnimationCurve(keys) { preWrapMode = source.preWrapMode, postWrapMode = source.postWrapMode };
        }

        private static AnimationCurve RotationDelta(AnimationCurve source, float restZ)
        {
            if (source.length == 0)
            {
                return source;
            }
            var first = source.keys[0].value;
            var shift = Mathf.DeltaAngle(restZ, first) - (first - restZ);
            return Map(source, 1f, -restZ + shift);
        }

        private static AnimationCurve QuaternionDelta(AnimationClip clip, string path, float restZ)
        {
            var x = Curve(clip, path, "m_LocalRotation.x");
            var y = Curve(clip, path, "m_LocalRotation.y");
            var z = Curve(clip, path, "m_LocalRotation.z");
            var w = Curve(clip, path, "m_LocalRotation.w");
            var frames = Mathf.Max(1, Mathf.RoundToInt(clip.length * clip.frameRate));
            var result = new AnimationCurve();
            var previous = 0f;
            for(int f = 0; f <= frames; ++f)
            {
                var time = clip.length * f / frames;
                var angle = new Quaternion(x.Evaluate(time), y.Evaluate(time), z.Evaluate(time), w.Evaluate(time)).eulerAngles.z;
                var delta = Mathf.DeltaAngle(restZ, angle);
                if (f > 0)
                {
                    delta = previous + Mathf.DeltaAngle(previous, delta);
                }
                previous = delta;
                result.AddKey(time, delta);
            }
            for(int i = 0; i < result.length; ++i)
            {
                AnimationUtility.SetKeyLeftTangentMode(result, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(result, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            return result;
        }

        private static AnimationCurve Curve(AnimationClip clip, string path, string property)
        {
            return AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property));
        }
    }
}
