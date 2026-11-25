using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates experimental backward stepping clips by reversing the time axis
/// of existing Rocketbox Generic clips. This is NOT motion-captured backward
/// walking. Inspect the results before relying on them in a final demo.
/// </summary>
public static class EVAGenerateBackwardWalk
{
    private const string SourceDir = "Assets/_Project/Animations/Rocketbox/Clips/";
    private const string OutputDir = "Assets/_Project/Animations/Rocketbox/Generated";

    [MenuItem("EVA/Animations/Generate Backward Walk (Prototype)")]
    public static void Generate()
    {
        Directory.CreateDirectory(OutputDir);
        AssetDatabase.Refresh();
        GenerateOne(SourceDir + "f_walk_slow_01.max.fbx", OutputDir + "/f_walk_backward_generated.anim");
        GenerateOne(SourceDir + "m_walk_slow_01.max.fbx", OutputDir + "/m_walk_backward_generated.anim");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void GenerateOne(string sourcePath, string outputPath)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(outputPath) != null)
        {
            Debug.LogWarning("[EVA/Locomotion] Already exists; delete it before regenerating: " + outputPath);
            return;
        }

        AnimationClip source = null;
        foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(sourcePath))
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
            {
                source = clip;
                break;
            }
        }

        if (source == null)
        {
            Debug.LogError("[EVA/Locomotion] Animation clip missing: " + sourcePath);
            return;
        }

        var reversed = new AnimationClip
        {
            name = Path.GetFileNameWithoutExtension(outputPath),
            frameRate = source.frameRate,
            legacy = false,
            wrapMode = WrapMode.Loop
        };

        float duration = source.length;
        EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(source);
        foreach (EditorCurveBinding binding in bindings)
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
            if (curve == null) continue;
            Keyframe[] sourceKeys = curve.keys;
            Keyframe[] reversedKeys = new Keyframe[sourceKeys.Length];
            for (int i = 0; i < sourceKeys.Length; i++)
            {
                Keyframe old = sourceKeys[sourceKeys.Length - 1 - i];
                Keyframe next = new Keyframe(duration - old.time, old.value,
                    -old.outTangent, -old.inTangent, old.outWeight, old.inWeight);
                // In/Out tangent weights exchange roles when time is reversed.
                next.weightedMode = SwapWeighted(old.weightedMode);
                reversedKeys[i] = next;
            }
            var reversedCurve = new AnimationCurve(reversedKeys)
            {
                preWrapMode = curve.postWrapMode,
                postWrapMode = curve.preWrapMode
            };
            AnimationUtility.SetEditorCurve(reversed, binding, reversedCurve);
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(source))
        {
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(source, binding);
            ObjectReferenceKeyframe[] newKeys = new ObjectReferenceKeyframe[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                ObjectReferenceKeyframe old = keys[keys.Length - 1 - i];
                newKeys[i] = new ObjectReferenceKeyframe { time = duration - old.time, value = old.value };
            }
            AnimationUtility.SetObjectReferenceCurve(reversed, binding, newKeys);
        }

        AssetDatabase.CreateAsset(reversed, outputPath);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(reversed);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(reversed, settings);
        EditorUtility.SetDirty(reversed);
        Debug.Log("[EVA/Locomotion] Created experimental backward clip: " + outputPath);
    }

    private static WeightedMode SwapWeighted(WeightedMode mode)
    {
        if (mode == WeightedMode.In) return WeightedMode.Out;
        if (mode == WeightedMode.Out) return WeightedMode.In;
        return mode;
    }
}
