using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Game.Runtime
{
    /// <summary>
    /// What the player's skills leave on the ground: ice pits that slow enemies, and the flash of an explosion
    /// (TECHNICAL_DESIGN.md, Section 7.6). Ticked in step 5, after the projectiles that make them.
    /// </summary>
    public sealed class SkillEffectSystem
    {
        private const int k_MaxPits = 12; // a safety limit: Frost Storm keeps about three alive
        private const float k_FadeSeconds = 0.4f;
        private const float k_FlashSeconds = 0.25f;

        // Renewed every tick, so it only has to outlast one frame after an enemy left the pit.
        private const float k_SlowSeconds = 0.2f;

        private static readonly Color s_Ice = new Color(0.45f, 0.8f, 1f, 0.3f);
        private static readonly Color s_Blast = new Color(1f, 0.6f, 0.2f, 0.28f);

        private readonly ObjectPool<SkillEffect> m_Pool;

        // Oldest first; a renewed pit counts as new.
        private readonly List<SkillEffect> m_Active = new List<SkillEffect>(32);

        public SkillEffectSystem(SkillEffect prefab, Transform container)
        {
            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab));

            m_Pool = new ObjectPool<SkillEffect>(() => Object.Instantiate(prefab, container), e => e.gameObject.SetActive(true),
                e => e.gameObject.SetActive(false), e => Object.Destroy(e.gameObject), collectionCheck: Application.isEditor, defaultCapacity: 16, maxSize: 64);
        }

        public int ActiveCount => m_Active.Count;

        public int PitCount { get; private set; }

        /// <summary>
        /// Opens an ice pit, or renews the living pit that <paramref name="centre"/> lies in. Beyond twelve, the oldest goes.
        /// </summary>
        public void AddPit(Vector2 centre, float radius, float seconds, float slowFactor, float runTime)
        {
            int oldest = -1;
            for (int i = 0; i < m_Active.Count; i++)
            {
                SkillEffect pit = m_Active[i];
                if (pit.SlowFactor <= 0f)
                    continue;

                if (oldest < 0)
                    oldest = i;
                if ((pit.Centre - centre).sqrMagnitude <= pit.Radius * pit.Radius)
                {
                    pit.EndTime = runTime + seconds;
                    pit.SlowFactor = Mathf.Max(pit.SlowFactor, slowFactor);
                    m_Active.RemoveAt(i);
                    m_Active.Add(pit);
                    return;
                }
            }

            if (PitCount >= k_MaxPits)
                Remove(oldest);

            Add(centre, radius, seconds, runTime).SlowFactor = slowFactor;
            PitCount++;
        }

        /// <summary>Shows an explosion's area for a moment.</summary>
        public void Flash(Vector2 centre, float radius, float runTime)
        {
            Add(centre, radius, k_FlashSeconds, runTime).SlowFactor = 0f;
            Exploded?.Invoke();
        }

        public event Action Exploded;

        public void Tick(EnemySystem enemies, float runTime)
        {
            for (int i = m_Active.Count - 1; i >= 0; i--)
            {
                SkillEffect effect = m_Active[i];
                float left = effect.EndTime - runTime;
                if (left <= 0f)
                {
                    Remove(i);
                    continue;
                }

                bool isPit = effect.SlowFactor > 0f;
                Color color = isPit ? s_Ice : s_Blast;
                color.a *= Mathf.Clamp01(left / (isPit ? k_FadeSeconds : k_FlashSeconds));
                effect.SetColor(color);
                if (isPit)
                    Slow(effect, enemies, runTime);
            }
        }

        private static void Slow(SkillEffect pit, EnemySystem enemies, float runTime)
        {
            IReadOnlyList<Enemy> active = enemies.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                float reach = pit.Radius + enemy.CollisionRadius;
                if ((enemy.Position - pit.Centre).sqrMagnitude <= reach * reach)
                    enemies.ApplySlow(enemy, pit.SlowFactor, k_SlowSeconds, runTime);
            }
        }

        private SkillEffect Add(Vector2 centre, float radius, float seconds, float runTime)
        {
            SkillEffect effect = m_Pool.Get();
            effect.Show(centre, radius);
            effect.EndTime = runTime + seconds;
            effect.SetColor(Color.clear); // until the first tick
            m_Active.Add(effect);
            return effect;
        }

        // Keeps the order: the list is short, and the oldest pit must be findable.
        private void Remove(int index)
        {
            SkillEffect effect = m_Active[index];
            m_Active.RemoveAt(index);
            if (effect.SlowFactor > 0f)
                PitCount--;
            m_Pool.Release(effect);
        }
    }
}
