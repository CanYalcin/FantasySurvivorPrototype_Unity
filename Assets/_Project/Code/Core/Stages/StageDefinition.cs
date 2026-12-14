using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Static data of one stage (TECHNICAL_DESIGN.md, Sections 7.5, 7.10 and 8): the stage boss time, the play area and
    /// the obstacle layout generated in the Editor. It also holds the spawn schedule with the boss arrivals, and the stage boss fight.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Stage Definition", fileName = "StageDefinition")]
    public sealed class StageDefinition : ScriptableObject
    {
        [SerializeField]
        [Tooltip("Stable ID; the save keeps results under it. Never change it once released.")]
        private string m_Id;

        [SerializeField]
        [Tooltip("Text key of the stage's name.")]
        private string m_NameKey;

        [SerializeField, Min(1f)]
        [Tooltip("Seconds from run start until the stage boss spawns; the run timer counts down to it. Prototype: 900 (15:00).")]
        private float m_BossTime = 900f;

        [Header("Play area")]
        [SerializeField]
        [Tooltip("World units, centred on the origin where the player starts. Prototype: 300 × 300 (about 60 s to cross).")]
        private Vector2 m_PlayAreaSize = new Vector2(300f, 300f);

        [SerializeField]
        [Tooltip("Rules for the Generate Obstacles button; the generated layout below is what the game uses.")]
        private ObstacleLayoutSettings m_LayoutSettings = ObstacleLayoutSettings.Default;

        [SerializeField]
        [Tooltip("The generated obstacle layout; editable by hand.")]
        private ObstacleData[] m_Obstacles = new ObstacleData[0];

        [SerializeField]
        [Tooltip("The spawn schedule: minute targets, swarms, breathers, strength thresholds and culling.")]
        private SpawnSettings m_Spawning = SpawnSettings.Default;

        [SerializeField]
        [Tooltip("The ring and the crowd of the stage boss fight.")]
        private StageBossSettings m_StageBoss = StageBossSettings.Default;

        [Header("Difficulty")]
        [SerializeField, Min(0)]
        [Tooltip("Gold added to the run's Gold when the run is won. Value [Open].")]
        private int m_VictoryReward = 100;

        [SerializeField]
        [Tooltip("Marks the stage's card red. Its strength comes from the spawn schedule's health and damage tables.")]
        private bool m_IsHard;

        public string Id => m_Id;
        public string NameKey => m_NameKey;
        public float BossTime => m_BossTime;
        public int VictoryReward => m_VictoryReward;
        public bool IsHard => m_IsHard;
        public StageBossSettings StageBoss => m_StageBoss;
        public SpawnSettings Spawning => m_Spawning;
        public Vector2 PlayAreaSize => m_PlayAreaSize;
        public ObstacleLayoutSettings LayoutSettings => m_LayoutSettings;
        public IReadOnlyList<ObstacleData> Obstacles => m_Obstacles;

        /// <summary>Replaces the obstacle layout. Called by the Editor's Generate and Clear buttons.</summary>
        public void SetObstacles(ObstacleData[] obstacles)
        {
            m_Obstacles = obstacles ?? new ObstacleData[0];
        }
    }
}
