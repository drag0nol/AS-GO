using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class MenuFocus
{
    public static InputSystemUIInputModule GetUIModule()
    {
        return EventSystem.current != null ? EventSystem.current.GetComponent<InputSystemUIInputModule>() : null;
    }

    public static InputAction GetNavigateAction()
    {
        InputSystemUIInputModule module = GetUIModule();
        return module != null && module.move != null ? module.move.action : null;
    }

    public static InputAction GetCancelAction()
    {
        InputSystemUIInputModule module = GetUIModule();
        return module != null && module.cancel != null ? module.cancel.action : null;
    }

    public static void SelectFirst(GameObject root)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || root == null) return;

        foreach (Selectable selectable in root.GetComponentsInChildren<Selectable>(false))
        {
            if (selectable is Slider || !selectable.interactable) continue;

            eventSystem.SetSelectedGameObject(selectable.gameObject);
            return;
        }
    }

    public static void ClearSelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public static void SelectFirstIfNothingSelected(GameObject root)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || root == null) return;

        GameObject selected = eventSystem.currentSelectedGameObject;
        if (selected != null && selected.activeInHierarchy) return;

        SelectFirst(root);
    }
}
