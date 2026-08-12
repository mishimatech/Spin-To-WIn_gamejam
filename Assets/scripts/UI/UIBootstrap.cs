using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Guarantees an EventSystem exists in every loaded scene.
///
/// A Canvas raycasts UI, but nothing dispatches those raycasts without an
/// EventSystem in the scene. SpinToLose.unity shipped without one, which made
/// every button, card and hover in the project silently inert - no error, no
/// warning, just nothing happening on click.
///
/// The editor tool (Tools > Spin To Lose > Repair Scene) adds a proper one to
/// the scene asset, which is still the right fix. This is the safety net so a
/// build can never ship with dead UI because someone forgot to run it.
///
/// The project is on activeInputHandler = 1 (Input System only), so the module
/// must be InputSystemUIInputModule - a legacy StandaloneInputModule would be
/// just as dead.
/// </summary>
public static class UIBootstrap
{
    static bool _installed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        EnsureEventSystem();

        // Static subscriptions survive a domain reload being disabled, so guard
        // against subscribing twice.
        if (_installed) return;
        _installed = true;
        SceneManager.sceneLoaded += (_, __) => EnsureEventSystem();
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        if (Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;

        GameObject go = new GameObject("EventSystem (auto-created)",
            typeof(EventSystem), typeof(InputSystemUIInputModule));

        Debug.LogWarning(
            $"[SpinToLose] No EventSystem in '{SceneManager.GetActiveScene().name}' - created one at " +
            "runtime so UI stays clickable. Run Tools > Spin To Lose > Repair Scene to add a " +
            "permanent one to the scene.", go);
    }
}
