using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Static data of one stage (TECHNICAL_DESIGN.md, Sections 7.5 and 8). Starts with the stage boss time; phase 4 adds
    /// the spawn schedule, boss data and play-area size.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Stage Definition", fileName = "StageDefinition")]
    public sealed class StageDefinition : ScriptableObject
    {
        [SerializeField, Min(1f)]
        [Tooltip("Seconds from run start until the stage boss spawns; the run timer counts down to it. Prototype: 900 (15:00).")]
        private float m_BossTime = 900f;

        public float BossTime => m_BossTime;
    }
}
