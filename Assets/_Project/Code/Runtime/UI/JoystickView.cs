using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// Visual-only companion of the built-in <see cref="OnScreenStick"/> (dynamic origin). It never reads or sends
    /// movement input: the stick itself tracks the pointer and drives <c>&lt;Gamepad&gt;/leftStick</c>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Keeps a transparent touch region, a child of the stick, covering the whole joystick area, so a press
    /// anywhere in the area reaches the stick and becomes its origin.</item>
    /// <item>Shows the base ring at the press position (the stick's origin) while held, and hides the joystick when
    /// idle (zero alpha; the graphics cull transparent meshes, and the stick itself stays enabled).</item>
    /// </list>
    /// The stick and the base must be anchored at the joystick area's pivot, because the stick writes positions in
    /// its parent's local space.
    /// </remarks>
    [RequireComponent(typeof(OnScreenStick))]
    [DisallowMultipleComponent]
    public sealed class JoystickView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField]
        [Tooltip("The joystick area: the stick's parent, covering the touch region across the lower part of the safe area.")]
        private RectTransform m_Area;

        [SerializeField]
        [Tooltip("Transparent raycast target, a child of the stick, kept covering the joystick area.")]
        private RectTransform m_TouchRegion;

        [SerializeField]
        [Tooltip("Base ring drawn under the knob; a child of the joystick area.")]
        private RectTransform m_Base;

        [SerializeField]
        private Graphic m_KnobGraphic;

        [SerializeField]
        private Graphic m_BaseGraphic;

        [SerializeField, Range(0f, 1f)]
        [Tooltip("Joystick alpha while no touch is active. 0 hides it completely.")]
        private float m_IdleAlpha = 0f;

        [SerializeField, Range(0f, 1f)]
        private float m_ActiveAlpha = 0.6f;

        private RectTransform m_Stick;

        private void Awake()
        {
            m_Stick = (RectTransform)transform;

            // The knob centre travels up to movementRange from the origin; the ring encloses that travel.
            float diameter = 2f * GetComponent<OnScreenStick>().movementRange + m_Stick.rect.width;
            m_Base.sizeDelta = new Vector2(diameter, diameter);
            SetActiveLook(false);
        }

        private void LateUpdate()
        {
            // The stick moves while held; offset the region so it stays over the area.
            m_TouchRegion.sizeDelta = m_Area.rect.size;
            m_TouchRegion.anchoredPosition = -m_Stick.anchoredPosition;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(m_Area, eventData.position, eventData.pressEventCamera, out Vector2 origin))
                m_Base.anchoredPosition = origin;

            SetActiveLook(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            m_Base.anchoredPosition = Vector2.zero;
            SetActiveLook(false);
        }

        private void SetActiveLook(bool active)
        {
            float alpha = active ? m_ActiveAlpha : m_IdleAlpha;
            SetAlpha(m_KnobGraphic, alpha);
            SetAlpha(m_BaseGraphic, alpha);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            if (graphic == null)
                return;

            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}
