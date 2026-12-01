using System;
using UnityEngine;

/// <summary>
/// Positions EVA's TTS AudioSource near EVA's head and applies bounded,
/// distance-dependent voice projection. Unity's 3D rolloff is independent
/// of this source-volume control.
/// </summary>
[RequireComponent(typeof(AudioSource))]
[DefaultExecutionOrder(250)]
[DisallowMultipleComponent]
public sealed class EVADistanceVoiceController : MonoBehaviour
{
    [Serializable]
    private struct VoiceProfile
    {
        [Tooltip("AudioSource gain at or below Minimum Projection Distance (0..1).")]
        [Range(0f, 1f)] public float baseVolume;

        [Tooltip("Maximum relative boost. 0.5 means +50% source gain at full projection. The final gain is clamped to 1.")]
        [Range(0f, 4f)] public float maxBoost;
    }

    [Header("References")]
    [SerializeField] private Transform evaAvatar;
    [SerializeField] private Transform listener;
    [SerializeField] private EVASelectionMenu selectionMenu;

    [Header("Spatial Audio")]
    [Tooltip("Turn off temporarily to hear voice projection without 3D attenuation or panning.")]
    [SerializeField] private bool enableSpatialAudio = true;

    [Tooltip("Local-space offset from EVA_Avatar to the approximate voice origin.")]
    [SerializeField] private Vector3 mouthOffset = new Vector3(0f, 1.55f, 0f);

    [Tooltip("Outer distance for the 3D audio rolloff. Independent of Maximum Projection Distance.")]
    [SerializeField, Min(0.1f)] private float maxAudioDistance = 12f;

    [Tooltip("3D distance attenuation curve, normalized over Max Audio Distance.")]
    [SerializeField] private AnimationCurve rolloff = new AnimationCurve(
        new Keyframe(0f, 1f),
        new Keyframe(0.1f, 1f),
        new Keyframe(0.4f, 0.78f),
        new Keyframe(1f, 0.45f)
    );

    [Header("Voice Projection - Distance Bounds")]
    [Tooltip("At or below this distance, projection factor = 0 (normal voice).")]
    [SerializeField, Min(0f)] private float minimumProjectionDistance = 1.5f;

    [Tooltip("At or above this distance, projection factor = 1 (maximum boost). Default: 6 metres.")]
    [SerializeField, Min(0.1f)] private float maximumProjectionDistance = 6f;

    [Header("Voice Projection - Strength")]
    [Tooltip("Global intensity: 0 = no projection, 1 = full profile boost. Ready for a future UI slider.")]
    [SerializeField, Range(0f, 1f)] private float projectionIntensity = 1f;

    [Tooltip("Smoothing time constant in seconds; avoids abrupt volume jumps.")]
    [SerializeField, Min(0.01f)] private float smoothingSeconds = 0.25f;

    [Header("Voice Profiles")]
    [SerializeField] private VoiceProfile neutral = new VoiceProfile
    {
        baseVolume = 0.60f,
        maxBoost = 0.40f
    };

    [SerializeField] private VoiceProfile friendly = new VoiceProfile
    {
        baseVolume = 0.60f,
        maxBoost = 0.55f
    };

    [SerializeField] private VoiceProfile expressive = new VoiceProfile
    {
        baseVolume = 0.60f,
        maxBoost = 0.65f
    };

    [Header("Distance Test (optional)")]
    [Tooltip("Overrides only the distance used for voice projection. Spatial audio still uses the real distance.")]
    [SerializeField] private bool simulateProjectionDistance = false;

    [SerializeField, Range(0f, 15f)] private float simulatedProjectionDistanceMeters = 1.5f;

    [Header("Runtime Debug (updated in Play Mode)")]
    [Tooltip("Distance used by the projection formula in metres; equals the simulated value when simulation is enabled.")]
    [SerializeField] private float debugDistance;

    [Tooltip("Calculated AudioSource target volume (before spatial attenuation). Range 0 to 1.")]
    [SerializeField] private float debugDeterminedVolume;

    [Tooltip("ESTIMATE of effective gain after spatial attenuation. 0 when source is not playing or is virtual. NOT measured speaker volume.")]
    [SerializeField] private float debugActualVolume;

    private AudioSource source;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        if (selectionMenu == null)
            selectionMenu = FindFirstObjectByType<EVASelectionMenu>();
    }

    private void Start()
    {
        source.dopplerLevel = 0f; // EVA is moved programmatically; avoid artificial pitch shifts.
        source.minDistance = 1f;
        source.maxDistance = Mathf.Max(source.minDistance + 0.1f, maxAudioDistance);
        source.rolloffMode = AudioRolloffMode.Custom;
        if (rolloff != null && rolloff.length > 0)
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, rolloff);
        ApplySpatialBlend();
    }

    private void LateUpdate()
    {
        // This component is the only owner of AudioSource.spatialBlend and .volume.
        // StreamingAudioPlayer should only stream PCM audio.
        ApplySpatialBlend();

        if (evaAvatar == null)
            return;

        transform.position = evaAvatar.TransformPoint(mouthOffset);

        if (listener == null && Camera.main != null)
            listener = Camera.main.transform;
        if (listener == null)
            return;

        // Distance is measured in world-space metres, including head height.
        float realDistance = Vector3.Distance(transform.position, listener.position);
        float distance = simulateProjectionDistance
            ? simulatedProjectionDistanceMeters
            : realDistance;

        float minimum = Mathf.Max(0f, minimumProjectionDistance);
        float maximum = Mathf.Max(minimum + 0.01f, maximumProjectionDistance);
        float normalizedDistance = Mathf.InverseLerp(minimum, maximum, distance);
        float projection = Mathf.SmoothStep(0f, 1f, normalizedDistance);

        VoiceProfile profile = GetCurrentProfile();

        // Dynamic source gain with explicit distance bounds:
        // gain(d) = clamp01(baseVolume * (1 + intensity * maxBoost * projection(d)))
        // Unity independently attenuates this gain via its 3D rolloff curve.
        float targetVolume = Mathf.Clamp01(
            profile.baseVolume * (1f + projectionIntensity * profile.maxBoost * projection)
        );

        float smoothing = 1f - Mathf.Exp(
            -Time.deltaTime / Mathf.Max(0.01f, smoothingSeconds)
        );
        source.volume = Mathf.Lerp(source.volume, targetVolume, smoothing);

        // Only three inspector values, by design.
        debugDistance = distance;
        debugDeterminedVolume = targetVolume;

        // The result after spatial rolloff cannot be read as a single exact
        // "speaker volume" value from Unity. Estimate the effective source gain
        // using the same custom rolloff curve and the real source-listener distance.
        // Simulation only changes projection, never the source's physical position.
        float normalizedRealDistance = Mathf.Clamp01(
            realDistance / Mathf.Max(0.1f, source.maxDistance)
        );
        float rolloffGain = rolloff != null && rolloff.length > 0
            ? Mathf.Clamp01(rolloff.Evaluate(normalizedRealDistance))
            : 1f;
        float attenuation = Mathf.Lerp(1f, rolloffGain, source.spatialBlend);

        debugActualVolume = (source.isPlaying && !source.isVirtual)
            ? Mathf.Clamp01(source.volume * attenuation)
            : 0f;
    }

    private void ApplySpatialBlend()
    {
        if (source != null)
            source.spatialBlend = enableSpatialAudio ? 1f : 0f;
    }

    private VoiceProfile GetCurrentProfile()
    {
        if (selectionMenu == null)
            return neutral;

        switch (selectionMenu.SelectedBehaviour)
        {
            case EVAAnimationStyle.FriendlyRelaxed:
                return friendly;
            case EVAAnimationStyle.Expressive:
                return expressive;
            default:
                return neutral;
        }
    }

    // Public entry point for a future Intensity slider (0..1).
    public void SetIntensity(float value)
    {
        projectionIntensity = Mathf.Clamp01(value);
    }

    private void OnValidate()
    {
        minimumProjectionDistance = Mathf.Max(0f, minimumProjectionDistance);
        maximumProjectionDistance = Mathf.Max(minimumProjectionDistance + 0.01f, maximumProjectionDistance);
        maxAudioDistance = Mathf.Max(0.1f, maxAudioDistance);
        smoothingSeconds = Mathf.Max(0.01f, smoothingSeconds);
        simulatedProjectionDistanceMeters = Mathf.Max(0f, simulatedProjectionDistanceMeters);
    }
}
