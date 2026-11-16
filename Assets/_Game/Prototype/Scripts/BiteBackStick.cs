using UnityEngine;
using UnityEngine.EventSystems;

namespace BiteBack.Prototype
{
    public sealed class BiteBackStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform handle;
        public Vector2 Value { get; private set; }
        int pointer = int.MinValue;
        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue) return;
            pointer = e.pointerId;
            OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            var rect = (RectTransform)transform;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out local)) return;
            float radius = Mathf.Max(1, rect.rect.width * .36f);
            Value = Vector2.ClampMagnitude(local / radius, 1);
            handle.anchoredPosition = Value * radius;
        }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == pointer) ResetStick(); }
        public void ResetStick()
        {
            pointer = int.MinValue;
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }
        void OnDisable() { ResetStick(); }
    }
}
