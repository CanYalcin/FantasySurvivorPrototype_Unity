using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The golden rings elites wear (TECHNICAL_DESIGN.md, Section 7.4). Lent on spawn and taken back on despawn, so ordinary
    /// enemies and their prefabs carry nothing.
    /// </summary>
    public sealed class EliteMarkerPool
    {
        private readonly Transform m_Prefab;
        private readonly Transform m_Container;
        private readonly Stack<Transform> m_Free = new Stack<Transform>();

        public EliteMarkerPool(Transform prefab, Transform container)
        {
            m_Prefab = prefab;
            m_Container = container;
        }

        internal Transform Attach(Enemy enemy)
        {
            Transform marker = m_Free.Count > 0 ? m_Free.Pop() : Object.Instantiate(m_Prefab);
            marker.SetParent(enemy.transform, false); // follows the body's size and position
            marker.gameObject.SetActive(true);
            return marker;
        }

        internal void Return(Transform marker)
        {
            marker.SetParent(m_Container, false);
            marker.gameObject.SetActive(false);
            m_Free.Push(marker);
        }
    }
}
