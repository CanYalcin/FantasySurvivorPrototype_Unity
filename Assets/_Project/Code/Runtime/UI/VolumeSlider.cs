using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>A slider that also tells when the finger lets go, so that the volume is saved once and not at every step.</summary>
    public sealed class VolumeSlider : Slider
    {
        public event Action Released;

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            Released?.Invoke();
        }
    }
}
