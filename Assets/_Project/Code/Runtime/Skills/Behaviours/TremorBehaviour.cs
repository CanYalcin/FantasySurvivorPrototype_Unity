using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Tremor: on its cooldown, a ground wave around the player damages and stuns every living enemy within its radius
    /// (TECHNICAL_DESIGN.md, Section 7.6; phase 3b-2 design, Section 7.2).
    /// </summary>
    /// <remarks>It pulses even with no enemy near, so its rhythm stays readable like the basic attack's.</remarks>
    [CreateAssetMenu(menuName = "Game/Skills/Tremor", fileName = "TremorBehaviour")]
    public sealed class TremorBehaviour : SkillTickBehaviour
    {
        /// <summary>One level's values. Prototype values, not balance decisions.</summary>
        [Serializable]
        public struct Level
        {
            [Min(0f)] public float Damage;
            [Min(0.05f), Tooltip("Seconds between pulses.")] public float Cooldown;
            [Min(0.1f), Tooltip("World units.")] public float Radius;
            [Min(0f), Tooltip("Seconds.")] public float StunSeconds;
        }

        [SerializeField, Min(0f), Tooltip("Seconds the pulse visual shows.")]
        private float m_VisualSeconds = 0.4f;

        [Header("Aftershock (permanent upgrade)")]
        [SerializeField, Min(0f), Tooltip("Seconds after the pulse.")] private float m_AftershockDelay = 0.4f;
        [SerializeField, Min(0f), Tooltip("World units it reaches past the pulse.")] private float m_AftershockReach = 1.5f;
        [SerializeField, Min(0f), Tooltip("Share of the pulse's damage.")] private float m_AftershockDamage = 0.5f;

        [SerializeField]
        [Tooltip("Levels 1 to 5.")]
        private Level[] m_Levels =
        {
            new Level { Damage = 8f, Cooldown = 3f, Radius = 2.1f, StunSeconds = 0.5f },
            new Level { Damage = 11f, Cooldown = 3f, Radius = 2.1f, StunSeconds = 0.5f },
            new Level { Damage = 11f, Cooldown = 3f, Radius = 2.6f, StunSeconds = 0.5f },
            new Level { Damage = 11f, Cooldown = 2.6f, Radius = 2.6f, StunSeconds = 0.8f },
            new Level { Damage = 15f, Cooldown = 2.6f, Radius = 3.1f, StunSeconds = 0.8f },
        };

        public Level GetLevel(int level) => m_Levels[Mathf.Clamp(level, 1, m_Levels.Length) - 1];

        public override void DescribeLevel(int level, List<StatLine> lines)
        {
            Level values = GetLevel(level);
            CultureInfo c = CultureInfo.InvariantCulture;
            lines.Clear();
            lines.Add(new StatLine("stat.damage", values.Damage.ToString("0.#", c)));
            lines.Add(new StatLine("stat.cooldown", values.Cooldown.ToString("0.0#", c) + " s"));
            lines.Add(new StatLine("stat.radius", values.Radius.ToString("0.#", c)));
            lines.Add(new StatLine("stat.stun", values.StunSeconds.ToString("0.0#", c) + " s"));
        }

        public override SkillBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(SkillInstance skill, SkillBehaviourState state, in SkillTickContext context, float deltaTime)
        {
            var tremor = (State)state;
            Level values = GetLevel(skill.Level);
            float radius = values.Radius * context.AreaMultiplier;
            float damage = values.Damage * context.DamageMultiplier;
            if (context.RunTime >= tremor.AftershockTime)
            {
                tremor.AftershockTime = float.PositiveInfinity;
                Pulse(skill, context, radius + m_AftershockReach, damage * m_AftershockDamage, 0f);
            }

            if (context.RunTime < tremor.NextPulseTime)
                return;

            tremor.NextPulseTime = context.RunTime + values.Cooldown * context.CooldownMultiplier;
            if (context.Upgrades[UpgradeEffect.Aftershock] > 0f)
                tremor.AftershockTime = context.RunTime + m_AftershockDelay;
            Pulse(skill, context, radius, damage, values.StunSeconds);
        }

        private void Pulse(SkillInstance skill, in SkillTickContext context, float radius, float damage, float stunSeconds)
        {
            EnemySystem enemies = context.Enemies;
            IReadOnlyList<Enemy> active = enemies.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                float reach = radius + enemy.CollisionRadius;
                if (!enemy.IsTargetable || (enemy.Position - context.PlayerPosition).sqrMagnitude > reach * reach)
                    continue;

                enemies.ApplyDamage(enemy, damage, context.RunTime, skill.Record);
                if (stunSeconds > 0f)
                    enemies.ApplyStun(enemy, stunSeconds, context.RunTime);
            }

            skill.RaiseActivated(Vector2.right, radius, 360f, m_VisualSeconds);
        }

        [Serializable]
        private sealed class State : SkillBehaviourState
        {
            public float NextPulseTime;
            public float AftershockTime = float.PositiveInfinity;
        }
    }
}
