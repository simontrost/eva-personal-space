using Eva.PersonalSpace;
using UnityEngine;

[AddComponentMenu("EVA/Personal Space Integration")]
[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(PersonalSpaceController))]
public sealed class EvaPersonalSpaceIntegration : MonoBehaviour
{
    [Tooltip("Distances and movement speeds used when Friendly is selected in the EVA menu.")]
    [SerializeField] private PersonalSpaceProfile friendly = new PersonalSpaceProfile(
        new PersonalSpaceDistances
        {
            hardMinimum = 0.65f,
            softMinimum = 0.95f,
            preferred = 1.3f,
            softMaximum = 1.75f,
            hardMaximum = 3.25f,
            reactionDelay = 0.55f
        }, 0.8f, 0.7f);

    [Tooltip("Distances and movement speeds used when Expressive is selected in the EVA menu.")]
    [SerializeField] private PersonalSpaceProfile expressive = new PersonalSpaceProfile(
        new PersonalSpaceDistances
        {
            hardMinimum = 0.95f,
            softMinimum = 1.4f,
            preferred = 1.85f,
            softMaximum = 2.25f,
            hardMaximum = 3.75f,
            reactionDelay = 0.2f
        }, 0.9f, 1.05f);

    private PersonalSpaceController personalSpace;
    private EVASystemLauncher launcher;
    private EVASelectionMenu selectionMenu;

    private void Awake()
    {
        personalSpace = GetComponent<PersonalSpaceController>();
        launcher = FindFirstObjectByType<EVASystemLauncher>();
        selectionMenu = FindFirstObjectByType<EVASelectionMenu>();
    }

    private void LateUpdate()
    {
        bool ready = launcher == null || launcher.IsReady;
        bool connected = selectionMenu == null || selectionMenu.IsSystemReady;
        personalSpace.SetInteractionActive(ready && connected && !EVASelectionMenu.BlocksInteraction);
        personalSpace.SetProfileOverride(ResolveProfile(selectionMenu != null
            ? selectionMenu.SelectedBehaviour : EVAAnimationStyle.NeutralProfessional));
    }

    private PersonalSpaceProfile? ResolveProfile(EVAAnimationStyle behaviour)
    {
        switch (behaviour)
        {
            case EVAAnimationStyle.FriendlyRelaxed:
                return friendly;
            case EVAAnimationStyle.Expressive:
                return expressive;
            default:
                return null;
        }
    }

    private void OnValidate()
    {
        friendly = friendly.Normalized();
        expressive = expressive.Normalized();
    }

    private void OnDisable()
    {
        if (personalSpace == null) return;
        personalSpace.SetProfileOverride(null);
        personalSpace.SetInteractionActive(false);
    }
}
