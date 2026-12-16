using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Tremor: on its cooldown, a ground wave runs outward around the player and damages and stuns every living enemy when it
    /// reaches them (TECHNICAL_DESIGN.md, Section 7.6; phase 3b-2 design, Section 7.2).
    /// </summary>
    /// <remarks>The wave follows the player, like its ring on the screen (<see cref="PulseRingView"/>). It pulses even with no enemy near, so its rhythm stays readable like the basic attack's.</remarks>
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

        private const float k_StartShare = 0.25f;

        [SerializeField, Min(0.05f), Tooltip("Seconds the wave runs outward.")]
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

        /// <summary>How far the wave is, as a share of its reach, after a share of its time. The ring's view uses it too.</summary>
        public static float WaveShare(float progress) => Mathf.Lerp(k_StartShare, 1f, progress);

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
            RunWave(skill, tremor, context); // to its end before another one starts
            if (context.RunTime >= tremor.AftershockTime)
            {
                tremor.AftershockTime = float.PositiveInfinity;
                StartWave(skill, tremor, context, radius + m_AftershockReach, damage * m_AftershockDamage, 0f);
            }

            if (context.RunTime < tremor.NextPulseTime)
                return;

            tremor.NextPulseTime = context.RunTime + values.Cooldown * context.CooldownMultiplier;
            if (context.Upgrades[UpgradeEffect.Aftershock] > 0f)
                tremor.AftershockTime = context.RunTime + m_AftershockDelay;
            StartWave(skill, tremor, context, radius, damage, values.StunSeconds);
        }

        private void StartWave(SkillInstance skill, State tremor, in SkillTickContext context, float reach, float damage, float stunSeconds)
        {
            tremor.IsRunning = true;
            tremor.WaveStart = context.RunTime;
            tremor.WaveReach = reach;
            tremor.WaveDamage = damage;
            tremor.WaveStunSeconds = stunSeconds;
            tremor.Hit.Clear();
            skill.RaiseActivated(Vector2.right, reach, 360f, m_VisualSeconds);
            RunWave(skill, tremor, context);
        }

        private void RunWave(SkillInstance skill, State tremor, in SkillTickContext context)
        {
            if (!tremor.IsRunning)
                return;

            float progress = (context.RunTime - tremor.WaveStart) / m_VisualSeconds;
            tremor.IsRunning = progress < 1f;
            float radius = tremor.WaveReach * WaveShare(progress);
            EnemySystem enemies = context.Enemies;
            IReadOnlyList<Enemy> active = enemies.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                float reach = radius + enemy.CollisionRadius;
                if (!enemy.IsTargetable || tremor.Hit.Contains(enemy) || (enemy.Position - context.PlayerPosition).sqrMagnitude > reach * reach)
                    continue;

                tremor.Hit.Add(enemy);
                enemies.ApplyDamage(enemy, tremor.WaveDamage, context.RunTime, skill.Record);
                if (tremor.WaveStunSeconds > 0f)
                    enemies.ApplyStun(enemy, tremor.WaveStunSeconds, context.RunTime);
            }
        }

        [Serializable]
        private sealed class State : SkillBehaviourState
        {
            public float NextPulseTime;
            public float AftershockTime = float.PositiveInfinity;
            public bool IsRunning;
            public float WaveStart;
            public float WaveReach;
            public float WaveDamage;
            public float WaveStunSeconds;

            // Pooled enemies; one that dies and returns within the same wave is not hit again, which is harmless.
            [NonSerialized] public readonly HashSet<Enemy> Hit = new HashSet<Enemy>();
        }
    }
}
