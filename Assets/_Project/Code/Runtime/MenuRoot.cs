using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The Menu scene's composition root (TECHNICAL_DESIGN.md, Sections 4 and 11).
    /// </summary>
    /// <remarks>
    /// Reads the application context from <see cref="App.Services"/> in <c>Awake</c> and wires the scene:
    /// it passes services and the specific <see cref="Game.Core.ContentCatalog"/> definitions each object needs.
    /// It contains wiring only, no menu or UI logic. Other scene objects never access <see cref="App"/> themselves.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class MenuRoot : MonoBehaviour
    {
        private void Awake()
        {
            // Fails fast with App's error message if the application bootstrap did not complete.
            _ = App.Services;

            // Menu wiring (ScreenNavigator and its screens) is added here as those objects are implemented.
        }
    }
}
