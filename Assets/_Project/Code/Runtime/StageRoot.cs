using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The Stage scene's composition root (TECHNICAL_DESIGN.md, Sections 4 and 6).
    /// </summary>
    /// <remarks>
    /// Lives as long as the Stage scene. Reads the application context from <see cref="App.Services"/> in
    /// <c>Awake</c> and wires the scene: it passes services and the specific <see cref="Game.Core.ContentCatalog"/>
    /// definitions each system needs. It contains wiring only, no gameplay or UI logic. Other scene objects
    /// never access <see cref="App"/> themselves.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class StageRoot : MonoBehaviour
    {
        private void Awake()
        {
            // Fails fast with App's error message if the application bootstrap did not complete.
            _ = App.Services;

            // Stage wiring (systems, RunSession, screens) is added here as those objects are implemented.
        }
    }
}
