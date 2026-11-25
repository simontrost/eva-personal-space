using Eva.PersonalSpace;
using UnityEngine;

/// <summary>
/// Visual animation adapter for the EVA personal-space package.
/// The PersonalSpaceController owns world-space movement; this component
/// only plays walk animations on the dedicated masked locomotion layer.
/// </summary>
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public sealed class EVAPersonalSpaceLocomotion : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PersonalSpaceController personalSpace;
    [SerializeField] private EVAAnimationController animationController;
    [SerializeField] private EVAAppearanceController appearanceController;

    [Header("Blending")]
    [SerializeField, Min(0.01f)] private float blendSeconds = 0.2f;
    [SerializeField, Min(0f)] private float clipTransitionSeconds = 0.08f;
    [SerializeField] private bool useStartStopClips = true;

    private const string LayerName = "EVA Locomotion";
    private static readonly int Empty = Animator.StringToHash("EVA Locomotion.Empty");
    private static readonly int ForwardFemale = Animator.StringToHash("EVA Locomotion.WalkForwardFemale");
    private static readonly int ForwardMale = Animator.StringToHash("EVA Locomotion.WalkForwardMale");
    private static readonly int BackwardFemale = Animator.StringToHash("EVA Locomotion.WalkBackwardFemale");
    private static readonly int BackwardMale = Animator.StringToHash("EVA Locomotion.WalkBackwardMale");
    private static readonly int StartFemale = Animator.StringToHash("EVA Locomotion.WalkStartFemale");
    private static readonly int StartMale = Animator.StringToHash("EVA Locomotion.WalkStartMale");
    private static readonly int StopFemale = Animator.StringToHash("EVA Locomotion.WalkStopFemale");
    private static readonly int StopMale = Animator.StringToHash("EVA Locomotion.WalkStopMale");

    private enum Phase { Inactive, Starting, Walking, Stopping }
    private Animator currentAnimator;
    private RuntimeAnimatorController boundController;
    private int layer = -1;
    private PersonalSpaceMotion lastMotion = PersonalSpaceMotion.Hold;
    private Phase phase = Phase.Inactive;
    private bool lastMale;
    private int activeStateHash;
    private int currentStopHash;
    private bool emptyApplied;

    private void Awake()
    {
        if (personalSpace == null) personalSpace = GetComponent<PersonalSpaceController>();
        if (animationController == null) animationController = GetComponent<EVAAnimationController>();
        if (appearanceController == null) appearanceController = GetComponent<EVAAppearanceController>();
    }

    private void LateUpdate()
    {
        Animator selected = animationController != null ? animationController.CurrentAnimator : null;
        if (selected != currentAnimator ||
            (selected != null && selected.runtimeAnimatorController != boundController) ||
            (selected != null && selected.isInitialized && layer < 0))
            BindAnimator(selected);
        if (currentAnimator == null || !currentAnimator.isActiveAndEnabled ||
            !currentAnimator.isInitialized || layer < 0) return;

        bool male = appearanceController != null && appearanceController.IsMale;
        PersonalSpaceMotion motion = personalSpace != null && personalSpace.isActiveAndEnabled &&
                                     !personalSpace.ObstacleAhead
            ? personalSpace.CurrentMotion
            : PersonalSpaceMotion.Hold;

        // A changed gender switches the clip family even if the motion stays active.
        if (motion != lastMotion || (motion != PersonalSpaceMotion.Hold && male != lastMale))
        {
            if (motion == PersonalSpaceMotion.Hold)
                BeginStop(lastMotion, lastMale);
            else
                BeginMotion(motion, male);

            lastMotion = motion;
            lastMale = male;
        }

        if (phase == Phase.Starting && StateCompleted(activeStateHash))
        {
            int walk = lastMale ? ForwardMale : ForwardFemale;
            if (PlayState(walk, true))
            {
                phase = Phase.Walking;
                activeStateHash = walk;
            }
            else
                phase = Phase.Inactive;
        }
        else if (phase == Phase.Stopping && StateCompleted(currentStopHash))
        {
            phase = Phase.Inactive;
        }

        float targetWeight = phase == Phase.Inactive ? 0f : 1f;
        float nextWeight = Mathf.MoveTowards(currentAnimator.GetLayerWeight(layer),
            targetWeight, Time.deltaTime / Mathf.Max(0.01f, blendSeconds));
        currentAnimator.SetLayerWeight(layer, nextWeight);

        // Reset to the non-animated state after the locomotion layer has faded out.
        if (phase == Phase.Inactive && nextWeight <= 0.0001f && !emptyApplied)
        {
            if (currentAnimator.HasState(layer, Empty))
                currentAnimator.Play(Empty, layer, 0f);
            emptyApplied = true;
        }
    }

    private void BindAnimator(Animator selected)
    {
        if (currentAnimator != null && layer >= 0 && currentAnimator.isInitialized)
            currentAnimator.SetLayerWeight(layer, 0f);

        currentAnimator = selected;
        boundController = selected != null ? selected.runtimeAnimatorController : null;
        layer = selected != null && selected.isInitialized
            ? selected.GetLayerIndex(LayerName) : -1;
        phase = Phase.Inactive;
        lastMotion = PersonalSpaceMotion.Hold;
        activeStateHash = 0;
        currentStopHash = 0;
        emptyApplied = false;

        if (selected == null || !selected.isInitialized) return;
        if (layer < 0)
        {
            Debug.LogError("[EVA/Locomotion] Animator is missing the EVA Locomotion layer.", this);
            return;
        }
        selected.SetLayerWeight(layer, 0f);
        if (selected.HasState(layer, Empty)) selected.Play(Empty, layer, 0f);
        emptyApplied = true;
    }

    private void BeginMotion(PersonalSpaceMotion motion, bool male)
    {
        emptyApplied = false;
        if (motion == PersonalSpaceMotion.Approach)
        {
            int start = male ? StartMale : StartFemale;
            if (useStartStopClips && PlayState(start, true))
            {
                activeStateHash = start;
                phase = Phase.Starting;
                return;
            }
            int forward = male ? ForwardMale : ForwardFemale;
            if (PlayState(forward, true))
            {
                activeStateHash = forward;
                phase = Phase.Walking;
                return;
            }
        }
        else if (motion == PersonalSpaceMotion.Retreat)
        {
            // Backward walking starts immediately; forward start clips do not fit retreating.
            int backward = male ? BackwardMale : BackwardFemale;
            if (PlayState(backward, true))
            {
                activeStateHash = backward;
                phase = Phase.Walking;
                return;
            }
        }
        phase = Phase.Inactive;
    }

    private void BeginStop(PersonalSpaceMotion previousMotion, bool male)
    {
        emptyApplied = false;
        if (useStartStopClips && previousMotion == PersonalSpaceMotion.Approach &&
            (phase == Phase.Starting || phase == Phase.Walking))
        {
            int stop = male ? StopMale : StopFemale;
            if (PlayState(stop, true))
            {
                currentStopHash = stop;
                phase = Phase.Stopping;
                return;
            }
        }
        // Retreat has no dedicated stop animation yet: smoothly fade out.
        phase = Phase.Inactive;
    }

    private bool PlayState(int stateHash, bool allowFade)
    {
        if (!currentAnimator.HasState(layer, stateHash))
        {
            Debug.LogWarning("[EVA/Locomotion] Missing Animator state (hash " + stateHash + ").", this);
            return false;
        }

        if (allowFade && currentAnimator.GetLayerWeight(layer) > 0.05f && clipTransitionSeconds > 0f)
            currentAnimator.CrossFadeInFixedTime(stateHash, clipTransitionSeconds, layer, 0f);
        else
            currentAnimator.Play(stateHash, layer, 0f);
        return true;
    }

    private bool StateCompleted(int stateHash)
    {
        if (stateHash == 0 || currentAnimator.IsInTransition(layer)) return false;
        AnimatorStateInfo state = currentAnimator.GetCurrentAnimatorStateInfo(layer);
        return state.fullPathHash == stateHash && state.normalizedTime >= 0.98f;
    }

    private void OnDisable()
    {
        if (currentAnimator != null && currentAnimator.isInitialized && layer >= 0)
            currentAnimator.SetLayerWeight(layer, 0f);
        currentAnimator = null;
        boundController = null;
        layer = -1;
        phase = Phase.Inactive;
        lastMotion = PersonalSpaceMotion.Hold;
    }
}
