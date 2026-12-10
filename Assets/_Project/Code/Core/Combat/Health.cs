using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A health pool with fractional precision (TECHNICAL_DESIGN.md, Section 7.1). Healing beyond the maximum is
    /// wasted, death happens exactly once, and a dead pool ignores damage, healing and regeneration.
    /// </summary>
    /// <remarks>Plain C# so its rules are covered by EditMode tests; the owning component raises the events.</remarks>
    public sealed class Health
    {
        public Health(float maximum)
        {
            Reset(maximum);
        }

        public float Current { get; private set; }
        public float Maximum { get; private set; }
        public bool IsDead { get; private set; }

        /// <summary>Restores full health with a new maximum and clears death, so pooled owners reuse one pool.</summary>
        public void Reset(float maximum)
        {
            if (maximum <= 0f)
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "Maximum health must be positive.");

            Maximum = maximum;
            Current = maximum;
            IsDead = false;
        }

        /// <summary>
        /// Changes the maximum (TECHNICAL_DESIGN.md, Section 7.1): raising it raises current health by the same amount,
        /// capped at the new maximum; lowering it caps current health. A dead pool stays dead.
        /// </summary>
        public void SetMaximum(float maximum)
        {
            if (maximum <= 0f)
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "Maximum health must be positive.");

            float delta = maximum - Maximum;
            Maximum = maximum;
            if (IsDead)
                return;

            Current = Mathf.Min(delta > 0f ? Current + delta : Current, maximum);
        }

        /// <summary>Applies damage reduced by defence. Returns the damage actually taken.</summary>
        public float ApplyDamage(float baseDamage, float defence)
        {
            if (IsDead)
                return 0f;

            float taken = Mathf.Min(DamageRules.Reduce(baseDamage, defence), Current);
            Current -= taken;
            if (Current <= 0f)
            {
                Current = 0f;
                IsDead = true;
            }

            return taken;
        }

        /// <summary>Heals up to the maximum; the excess is wasted. Returns the amount actually healed.</summary>
        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f)
                return 0f;

            float healed = Mathf.Min(amount, Maximum - Current);
            Current += healed;
            return healed;
        }

        /// <summary>Heals <c>ratePerSecond × deltaTime</c>. Returns the amount actually healed.</summary>
        public float Regenerate(float ratePerSecond, float deltaTime)
        {
            return Heal(ratePerSecond * deltaTime);
        }
    }
}
