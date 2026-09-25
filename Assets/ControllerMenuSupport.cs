using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Configure scene UI at runtime so existing mouse buttons and scene references remain intact.
public class ControllerMenuSupport : MonoBehaviour
{
    private EventSystem eventSystem;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
    }

    static void Loaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && (scene.name == "Lobby" || scene.name == "Title"))
            new GameObject("Controller menu support").AddComponent<ControllerMenuSupport>();
    }

    IEnumerator Start()
    {
        // Lobby creates its loadout buttons in Start.
        yield return null;
        eventSystem = EventSystem.current;
        if (eventSystem == null)
            eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        foreach (var oldModule in eventSystem.GetComponents<BaseInputModule>())
            if (!(oldModule is InputSystemUIInputModule)) oldModule.enabled = false;
        var module = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (module == null) module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        module.enabled = true;
        if (module.actionsAsset == null) module.AssignDefaultActions();
        module.deselectOnBackgroundClick = false;
        eventSystem.sendNavigationEvents = true;
        SelectAvailableButton();
    }

    void Update()
    {
        if (eventSystem == null || !FpsInput.HasGamepad) return;
        var selected = eventSystem.currentSelectedGameObject;
        var button = selected == null ? null : selected.GetComponent<Selectable>();
        if (button == null || !button.IsActive() || !button.IsInteractable()) SelectAvailableButton();
    }

    void SelectAvailableButton()
    {
        Selectable fallback = null;
        foreach (var button in Selectable.allSelectablesArray)
        {
            if (!button.IsActive() || !button.IsInteractable()) continue;
            if (fallback == null) fallback = button;
            if (button.name == "MatchingButton" || button.name == "StartButton")
            { fallback = button; break; }
        }
        eventSystem.SetSelectedGameObject(fallback == null ? null : fallback.gameObject);
    }
}
