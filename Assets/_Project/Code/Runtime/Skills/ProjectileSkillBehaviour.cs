using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Base of the skills that fire projectiles (TECHNICAL_DESIGN.md, Section 7.6): on its cooldown a skill tries to
    /// fire, and the cooldown starts only when it did, so a skill without a target fires as soon as one appears.
    /// </summary>
    public abstract class ProjectileSkillBehaviour : SkillTickBehaviour
    {
        public override SkillBehaviourState CreateState()
        {
            return new State();
        }

        public sealed override void Tick(SkillInstance skill, SkillBehaviourState state, in SkillTickContext context, float deltaTime)
        {
            var fire = (State)state;
            if (context.RunTime >= fire.NextFireTime && Fire(skill.Level, context))
                fire.NextFireTime = context.RunTime + Cooldown(skill.Level) * context.CooldownMultiplier;
        }

        /// <summary>Fires the level's projectiles; returns false when there was nothing to fire at.</summary>
        protected abstract bool Fire(int level, in SkillTickContext context);

        protected abstract float Cooldown(int level);

        /// <summary>The unit direction from <paramref name="from"/> to <paramref name="to"/>, or <paramref name="fallback"/> when they coincide.</summary>
        protected static Vector2 DirectionTo(Vector2 from, Vector2 to, Vector2 fallback)
        {
            Vector2 offset = to - from;
            return offset.sqrMagnitude > 1e-8f ? offset.normalized : fallback;
        }

        [Serializable]
        private sealed class State : SkillBehaviourState
        {
            public float NextFireTime;
        }
    }
}
