using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Everything a projectile needs from the skill that fires it (TECHNICAL_DESIGN.md, Sections 7.6 and 9.2). Damage
    /// and burn rate already include the player's damage multiplier.
    /// </summary>
    public struct ProjectileSpec
    {
        /// <summary>The skill whose damage this is; null in tests.</summary>
        public SkillRecord Source;

        public Vector2 Position;

        /// <summary>World units per second.</summary>
        public Vector2 Velocity;

        public float Radius;
        public float Damage;

        /// <summary>World units the projectile travels before it despawns.</summary>
        public float Range;

        /// <summary>How much wider it is at the end of its range than when fired, look and hit radius alike: 0.5 is half again as wide; 0 for none. A returning one narrows again on its way.</summary>
        public float Growth;

        /// <summary>Enemies it can hit in total: 1 stops at the first hit, "pierces N" is N.</summary>
        public int MaxHits;

        /// <summary>Chance (0–1), rolled on each hit, to burn the enemy hit at <see cref="BurnDps"/> for <see cref="BurnDuration"/>.</summary>
        public float BurnChance;
        public float BurnDps;
        public float BurnDuration;

        /// <summary>Fraction of move speed removed from each enemy hit for <see cref="SlowDuration"/>; 0 for none.</summary>
        public float SlowFactor;
        public float SlowDuration;

        /// <summary>When above 0, the last hit, or the end of the range, explodes: every other living enemy this close takes half damage and its own burn roll.</summary>
        public float ExplosionRadius;

        /// <summary>At the end of its range it turns, follows the player until it reaches them, and hits again for half the damage.</summary>
        public bool Returns;

        /// <summary>When above 0, every hit of this projectile leaves an ice pit that slows by <see cref="SlowFactor"/> for <see cref="PitSeconds"/>.</summary>
        public float PitRadius;
        public float PitSeconds;

        public Sprite Sprite;
        public Color Color;

        /// <summary>World size of the sprite; x runs along the direction of travel.</summary>
        public Vector2 Size;
    }
}
