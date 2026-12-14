using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The menu's open screens, the visible one on top (TECHNICAL_DESIGN.md, Section 11).</summary>
    public sealed class ScreenNavigator
    {
        private readonly Stack<GameObject> m_Screens = new Stack<GameObject>();

        public ScreenNavigator(GameObject first)
        {
            m_Screens.Push(first);
            first.SetActive(true);
        }

        public void Open(GameObject screen)
        {
            m_Screens.Peek().SetActive(false);
            m_Screens.Push(screen);
            screen.SetActive(true);
        }

        /// <summary>Returns to the previous screen. Returns false on the first one.</summary>
        public bool Back()
        {
            if (m_Screens.Count == 1)
                return false;

            m_Screens.Pop().SetActive(false);
            m_Screens.Peek().SetActive(true);
            return true;
        }
    }
}
