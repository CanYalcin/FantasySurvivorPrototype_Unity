using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Keeps the orthographic camera centred on the target and sizes it so the screen's short side always shows the
    /// same number of world units, in portrait and in landscape (TECHNICAL_DESIGN.md, Section 7.1).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField]
        private Transform m_Target;

        [SerializeField, Min(0.1f)]
        [Tooltip("World units visible across the screen's short side. Working Proposal, to be evaluated on the device.")]
        private float m_ShortSideWorldUnits = 10f;

        private Camera m_Camera;
        private float m_AppliedAspect = -1f;

        private void Awake()
        {
            m_Camera = GetComponent<Camera>();
            UpdateSize();
        }

        private void LateUpdate()
        {
            UpdateSize();

            if (m_Target != null)
            {
                Vector3 target = m_Target.position;
                transform.position = new Vector3(target.x, target.y, transform.position.z);
            }
        }

        private void OnValidate()
        {
            m_AppliedAspect = -1f;
        }

        // Recalculated whenever the aspect ratio changes, for example after a rotation.
        private void UpdateSize()
        {
            float aspect = m_Camera.aspect;
            if (Mathf.Approximately(aspect, m_AppliedAspect))
                return;

            float halfShortSide = 0.5f * m_ShortSideWorldUnits;
            m_Camera.orthographicSize = aspect >= 1f ? halfShortSide : halfShortSide / aspect;
            m_AppliedAspect = aspect;
        }
    }
}
