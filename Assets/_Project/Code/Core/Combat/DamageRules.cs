using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// The defence damage-reduction formula (TECHNICAL_DESIGN.md, Section 7.1): every point of defence adds 1% effective
    /// health, so 100 defence halves incoming damage and damage never reaches zero.
    /// </summary>
    public static class DamageRules
    {
        /// <summary>Returns <c>baseDamage × 100 / (100 + defence)</c>; negative inputs count as zero.</summary>
        public static float Reduce(float baseDamage, float defence)
        {
            return Mathf.Max(0f, baseDamage) * 100f / (100f + Mathf.Max(0f, defence));
        }
    }
}
