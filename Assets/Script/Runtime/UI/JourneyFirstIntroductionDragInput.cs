using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class JourneyFirstIntroductionDragInput : MonoBehaviour, IBeginDragHandler, IEndDragHandler
{
    [SerializeField] private JourneyFirstIntroductionView introduction = null;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && introduction != null)
            introduction.BeginTimelineDrag();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && introduction != null)
            introduction.EndTimelineDrag();
    }
}
