using UnityEngine;
using UnityEngine.EventSystems;

namespace BiteBack.Prototype
{
    public sealed class BiteBackStick : MonoBehaviour, IPointerDownHandler, IDragHandler,
        IPointerUpHandler, IInitializePotentialDragHandler, IEndDragHandler, ICancelHandler
    {
        public RectTransform handle;
        public Vector2 Value { get; private set; }
        RectTransform floatingPad;
        Vector2 restAnchorMin, restAnchorMax, restPosition;
        int pointer = int.MinValue;

        // The component lives on the transparent touch zone. Its child is the visible pad.
        public void ConfigureFloating(RectTransform pad)
        {
            floatingPad = pad;
            restAnchorMin = pad.anchorMin;
            restAnchorMax = pad.anchorMax;
            restPosition = pad.anchoredPosition;
            floatingPad.pivot = Vector2.one * .5f;
            ResetStick();
        }

        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }

        public void OnPointerDown(PointerEventData e)
        {
            if (!isActiveAndEnabled || pointer != int.MinValue || e.button != PointerEventData.InputButton.Left) return;
            if (floatingPad != null)
            {
                var zone = (RectTransform)transform;
                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, e.position, e.pressEventCamera, out local) ||
                    !zone.rect.Contains(local)) return;
                // Keep room for the full downward gesture, the thumb and the label.
                float marginX = floatingPad.rect.width * .5f + 16;
                float marginTop = floatingPad.rect.height * .5f + 16;
                float marginBottom = floatingPad.rect.height * .5f + 56;
                Vector2 center = new Vector2(
                    ClampCenter(local.x, zone.rect.xMin, zone.rect.xMax, marginX, marginX),
                    ClampCenter(local.y, zone.rect.yMin, zone.rect.yMax, marginBottom, marginTop));
                floatingPad.anchorMin = floatingPad.anchorMax = Vector2.zero;
                floatingPad.anchoredPosition = center - zone.rect.min;
                floatingPad.gameObject.SetActive(true);
            }
            pointer = e.pointerId;
            OnDrag(e);
        }

        static float ClampCenter(float value, float min, float max, float before, float after)
        {
            if (max - min < before + after) return (min + max) * .5f;
            return Mathf.Clamp(value, min + before, max - after);
        }

        public void OnDrag(PointerEventData e)
        {
            if (pointer == int.MinValue || e.pointerId != pointer || !isActiveAndEnabled) return;
            var rect = floatingPad != null ? floatingPad : (RectTransform)transform;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out local)) return;
            float radius = Mathf.Max(1, rect.rect.width * .36f);
            Value = Vector2.ClampMagnitude(local / radius, 1);
            handle.anchoredPosition = Value * radius;
        }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == pointer) ResetStick(); }
        public void OnEndDrag(PointerEventData e) { if (e.pointerId == pointer) ResetStick(); }
        public void OnCancel(BaseEventData e) { ResetStick(); }
        public void ResetStick()
        {
            pointer = int.MinValue;
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (floatingPad != null)
            {
                // Stay visible at rest; restoring the anchors also keeps the right
                // joystick aligned to its edge after a resolution/safe-area change.
                floatingPad.anchorMin = restAnchorMin;
                floatingPad.anchorMax = restAnchorMax;
                floatingPad.anchoredPosition = restPosition;
                floatingPad.gameObject.SetActive(true);
            }
        }
        void OnDisable() { ResetStick(); }
        void OnApplicationFocus(bool focused) { if (!focused) ResetStick(); }
        void OnApplicationPause(bool paused) { if (paused) ResetStick(); }
    }
}
