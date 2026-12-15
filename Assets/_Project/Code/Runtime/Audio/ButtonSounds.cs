using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>Gives a scene's buttons their sound (TECHNICAL_DESIGN.md, Section 12).</summary>
    public static class ButtonSounds
    {
        /// <summary>Call after the screens created their cards. Level-up cards and <paramref name="except"/> have their own sounds.</summary>
        public static void Attach(GameObject root, AudioService audio, params Button[] except)
        {
            foreach (GameObject top in root.scene.GetRootGameObjects())
            {
                foreach (Button button in top.GetComponentsInChildren<Button>(true))
                {
                    if (Array.IndexOf(except, button) < 0 && button.GetComponentInParent<LevelUpCard>(true) == null)
                        button.onClick.AddListener(() => audio.Play(audio.Sounds.Button));
                }
            }
        }
    }
}
