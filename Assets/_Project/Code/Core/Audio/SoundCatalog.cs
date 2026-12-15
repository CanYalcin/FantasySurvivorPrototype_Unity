using UnityEngine;

namespace Game.Core
{
    /// <summary>Which sound belongs to which event (TECHNICAL_DESIGN.md, Section 12). Skills name their own in SkillDefinition.</summary>
    [CreateAssetMenu(menuName = "Game/Sound Catalog", fileName = "SoundCatalog")]
    public sealed class SoundCatalog : ScriptableObject
    {
        [Header("Music")]
        public SoundDefinition MenuMusic;
        public SoundDefinition FightMusic;
        public SoundDefinition BossMusic;

        [Header("Run")]
        public SoundDefinition PlayerHurt;
        public SoundDefinition LowHealth;
        public SoundDefinition HealthPickup;
        public SoundDefinition EnemyDeath;
        public SoundDefinition Explosion;
        public SoundDefinition BossArrival;
        public SoundDefinition BossDeath;
        public SoundDefinition LevelUp;
        public SoundDefinition CardChosen;
        public SoundDefinition Evolution;
        public SoundDefinition Victory;
        public SoundDefinition Defeat;

        [Header("Menus")]
        public SoundDefinition Button;
        public SoundDefinition Purchase;
    }
}
