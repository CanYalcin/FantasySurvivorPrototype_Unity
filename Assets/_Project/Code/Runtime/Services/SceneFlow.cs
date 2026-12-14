using Game.Core;
using UnityEngine.SceneManagement;

namespace Game.Runtime
{
    /// <summary>
    /// Moves between the Menu and the Stage scene and carries the selected stage across (TECHNICAL_DESIGN.md, Sections 4
    /// and 6).
    /// </summary>
    public sealed class SceneFlow
    {
        private const string k_MenuScene = "Menu";
        private const string k_StageScene = "Stage";

        /// <summary>The stage to play, and after a run the stage just played; null until one was chosen.</summary>
        public StageDefinition SelectedStage { get; private set; }

        /// <summary>True when the menu was entered from a run, so it opens at Stage Selection.</summary>
        public bool OpensStageSelection { get; private set; }

        public void StartRun(StageDefinition stage)
        {
            SelectedStage = stage;
            SceneManager.LoadScene(k_StageScene);
        }

        public void ReturnToStageSelection()
        {
            OpensStageSelection = true;
            SceneManager.LoadScene(k_MenuScene);
        }

        /// <summary>Opens the Main Menu as after a fresh start (developer save reset).</summary>
        public void Restart()
        {
            SelectedStage = null;
            OpensStageSelection = false;
            SceneManager.LoadScene(k_MenuScene);
        }
    }
}
