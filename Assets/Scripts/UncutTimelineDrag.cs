using System;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class UncutTimelineDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Action<int> OnDropSlot;

    public void OnBeginDrag(PointerEventData eventData) { }
    public void OnDrag(PointerEventData eventData) { }

    public void OnEndDrag(PointerEventData eventData)
    {
        GameObject target = eventData.pointerCurrentRaycast.gameObject;
        while (target != null)
        {
            if (target.name.StartsWith("Slot_", StringComparison.Ordinal))
            {
                int slot;
                if (int.TryParse(target.name.Substring(5), out slot) && OnDropSlot != null)
                    OnDropSlot(slot);
                return;
            }
            target = target.transform.parent != null ? target.transform.parent.gameObject : null;
        }
    }
}
