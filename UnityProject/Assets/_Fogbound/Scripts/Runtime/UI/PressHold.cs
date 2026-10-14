using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Fogbound.Runtime
{
    /// <summary>Push-to-talk: raises <see cref="Pressed"/> on pointer down and <see cref="Released"/> on up/exit/disable.</summary>
    public sealed class PressHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private bool _down;

        public event Action Pressed;
        public event Action Released;

        public bool IsHeld => _down;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_down) return;
            _down = true;
            Pressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData) => Release();

        private void OnDisable() => Release();

        private void Release()
        {
            if (!_down) return;
            _down = false;
            Released?.Invoke();
        }
    }
}
