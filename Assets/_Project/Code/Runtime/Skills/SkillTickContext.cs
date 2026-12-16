using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>What a skill behaviour may read during tick step 4 (TECHNICAL_DESIGN.md, Sections 6 and 7.6).</summary>
    /// <remarks>Damage to enemies goes through <see cref="EnemySystem.ApplyDamage"/>.</remarks>
    public readonly struct SkillTickContext
    {
        public SkillTickContext(Vector2 playerPosition, Vector2 facing, EnemySystem enemies, float runTime, float damageMultiplier = 1f,
            ProjectileSystem projectiles = null, System.Random random = null, float cooldownMultiplier = 1f, float areaMultiplier = 1f,
            UpgradeTotals upgrades = null, SkillRecord record = null)
        {
            Record = record;
            Upgrades = upgrades ?? UpgradeTotals.None;
            CooldownMultiplier = cooldownMultiplier;
            AreaMultiplier = areaMultiplier;
            Projectiles = projectiles;
            Random = random;
            PlayerPosition = playerPosition;
            Facing = facing;
            Enemies = enemies;
            RunTime = runTime;
            DamageMultiplier = damageMultiplier;
        }

        /// <summary>
        /// This context as one skill sees it: its own permanent damage, cooldown and area bonuses multiplied in, and its
        /// other upgrades in <see cref="Upgrades"/>.
        /// </summary>
        internal SkillTickContext For(SkillInstance skill) => new SkillTickContext(PlayerPosition, Facing, Enemies, RunTime,
            DamageMultiplier * (1f + skill.Upgrades[UpgradeEffect.SkillDamagePercent]), Projectiles, Random,
            CooldownMultiplier * (1f - skill.Upgrades[UpgradeEffect.SkillCooldownPercent]),
            AreaMultiplier * (1f + skill.Upgrades[UpgradeEffect.SkillAreaPercent]), skill.Upgrades, skill.Record);

        /// <summary>The ticked skill's own permanent upgrades.</summary>
        public UpgradeTotals Upgrades { get; }

        /// <summary>The ticked skill's damage record, for what it fires.</summary>
        public SkillRecord Record { get; }

        public Vector2 PlayerPosition { get; }

        /// <summary>The player's current or last movement direction, unit length.</summary>
        public Vector2 Facing { get; }

        public EnemySystem Enemies { get; }
        public float RunTime { get; }

        /// <summary>The player's damage multiplier from passives; skills scale their damage by it.</summary>
        public float DamageMultiplier { get; }

        /// <summary>What skills multiply their cooldowns by (Haste).</summary>
        public float CooldownMultiplier { get; }

        /// <summary>What skills multiply their hit areas by (Expanse); never targeting or shot ranges.</summary>
        public float AreaMultiplier { get; }

        /// <summary>Where projectile skills spawn their projectiles; null when the run has none (tests).</summary>
        public ProjectileSystem Projectiles { get; }

        /// <summary>The run's random source for skills' random choices; null when the run has none (tests).</summary>
        public System.Random Random { get; }
    }
}
