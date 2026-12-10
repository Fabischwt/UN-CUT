using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class UncutUiFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    private Vector3 originalScale;
    private bool hovered;
    private bool pressed;
    private bool selected;

    private void Awake()
    {
        originalScale = transform.localScale;
    }

    private void Update()
    {
        float target = pressed ? 0.985f : hovered || selected ? 1.02f : 1f;
        float blend = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, originalScale * target, blend);
    }

    private void OnDisable()
    {
        transform.localScale = originalScale;
        hovered = pressed = selected = false;
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData eventData) { pressed = true; }
    public void OnPointerUp(PointerEventData eventData) { pressed = false; }
    public void OnSelect(BaseEventData eventData) { selected = true; }
    public void OnDeselect(BaseEventData eventData) { selected = false; }
}
