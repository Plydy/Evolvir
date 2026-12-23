using UnityEngine;
using UnityEngine.EventSystems;

namespace Evolvir
{
    public sealed class ExpeditionSprintButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public PlayerInputHandler input;
        private int? pointer;

        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue)
                return;
            pointer = data.pointerId;
            input.SetTouchSprint(true);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (pointer == data.pointerId)
                Release();
        }

        private void OnDisable() => Release();

        private void Release()
        {
            pointer = null;
            if (input != null) input.SetTouchSprint(false);
        }
    }
}
