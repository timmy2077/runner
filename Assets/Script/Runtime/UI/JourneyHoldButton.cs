using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class JourneyHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public Action<bool> onHeld;
    public void OnPointerDown(PointerEventData data)
    {
        var selectable = GetComponent<Selectable>();
        if (selectable != null && (!selectable.IsActive() || !selectable.IsInteractable())) return;
        onHeld?.Invoke(true);
    }

    public void OnPointerUp(PointerEventData data)
    {
        onHeld?.Invoke(false);
    }

    public void OnPointerExit(PointerEventData data)
    {
        onHeld?.Invoke(false);
    }

    void OnDisable()
    {
        onHeld?.Invoke(false);
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused) onHeld?.Invoke(false);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) onHeld?.Invoke(false);
    }
}
