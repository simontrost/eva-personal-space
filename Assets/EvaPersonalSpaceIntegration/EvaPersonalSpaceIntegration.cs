using Eva.PersonalSpace;
using UnityEngine;

[AddComponentMenu("EVA/Personal Space Integration")]
[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(PersonalSpaceController))]
public sealed class EvaPersonalSpaceIntegration : MonoBehaviour
{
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
    }

    private void OnDisable()
    {
        if (personalSpace != null)
            personalSpace.SetInteractionActive(false);
    }
}
