using UnityEngine;
using UnityEngine.EventSystems;

namespace Evolvir
{
    public sealed class ExpeditionTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        public PlayerInputHandler input;
        public RectTransform thumb;

        private int? pointer;
        private Vector2 start;

        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue)
                return;
            pointer = data.pointerId;
            start = data.position;
        }

        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId)
                return;

            if (thumb == null)
            {
                input.AddTouchYaw(data.delta.x * 0.2f);
                return;
            }

            float radius = 48f * GetComponentInParent<Canvas>().scaleFactor;
            Vector2 move = Vector2.ClampMagnitude((data.position - start) / radius, 1f);
            thumb.anchoredPosition = move * 39f;
            input.SetTouchMove(move);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (pointer == data.pointerId)
                ResetPointer();
        }

        private void OnDisable() => ResetPointer();

        private void ResetPointer()
        {
            pointer = null;
            if (thumb == null || input == null)
                return;
            thumb.anchoredPosition = Vector2.zero;
            input.SetTouchMove(Vector2.zero);
        }
    }
}
