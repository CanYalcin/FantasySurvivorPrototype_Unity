using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>A slider that also tells when the finger lets go, so that the volume is saved once and not at every step.</summary>
    /// <remarks>Ignores presses right after it appeared: it can lie under the second tap of a double tap on Settings.</remarks>
    public sealed class VolumeSlider : Slider
    {
        private const float k_TapLockSeconds = 0.3f;

        private float m_ShownAt;
        private bool m_IsHeld;

        public event Action Released;

        protected override void OnEnable()
        {
            base.OnEnable();
            m_ShownAt = Time.unscaledTime;
            m_IsHeld = false;
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            m_IsHeld = Time.unscaledTime - m_ShownAt >= k_TapLockSeconds;
            if (m_IsHeld)
                base.OnPointerDown(eventData);
        }

        public override void OnDrag(PointerEventData eventData)
        {
            if (m_IsHeld)
                base.OnDrag(eventData);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if (m_IsHeld)
                Released?.Invoke();
            m_IsHeld = false;
        }
    }
}
