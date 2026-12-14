using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The player's health, regeneration and defence (TECHNICAL_DESIGN.md, Sections 7.1 and 7.3). All damage to the
    /// player goes through <see cref="TakeDamage"/>, which applies the defence reduction.
    /// </summary>
    /// <remarks>
    /// The rules live in <see cref="Health"/>; this component only reads Inspector values and raises events. It has
    /// no <c>Update()</c>: <see cref="RunSession"/> calls <see cref="Tick"/>. The values are prototype values held
    /// here, like the move speed on <see cref="PlayerMovement"/>, until the player stat model exists (Section 7.2).
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField, Min(1f)]
        [Tooltip("Prototype value.")]
        private float m_MaxHealth = 100f;

        [SerializeField, Min(0f)]
        [Tooltip("Health per second. Prototype value.")]
        private float m_RegenerationPerSecond = 0.5f;

        [SerializeField, Min(0f)]
        [Tooltip("Damage reduction: 100 defence halves incoming damage. Prototype value.")]
        private float m_Defence;

        /// <summary>Health below this fraction of the maximum counts as low: the red screen edge and the doubled regeneration.</summary>
        public const float k_LowHealth = 0.3f;

        private UpgradeTotals m_Upgrades = UpgradeTotals.None;
        private Health m_HealthPool;

        // Created on first use, so StageRoot can wire listeners in its Awake whatever the Awake order is.
        private Health Pool => m_HealthPool ??= new Health(m_MaxHealth);

        public float Current => Pool.Current;
        public float Maximum => Pool.Maximum;
        public bool IsDead => Pool.IsDead;

        /// <summary>Raised with (current, maximum) whenever health changes.</summary>
        public event Action<float, float> HealthChanged;

        /// <summary>Raised with the damage actually taken, when it is above zero.</summary>
        public event Action<float> Damaged;

        /// <summary>Raised once, on the hit that kills.</summary>
        public event Action Died;

        /// <summary>While true, damage is ignored: after the last boss's death, and through the developer tools' toggle.</summary>
        public bool IsInvulnerable { get; set; }

        /// <summary>Changes the maximum health (passives); raising it raises current health by the same amount.</summary>
        public void SetMaximum(float maximum)
        {
            if (Mathf.Approximately(maximum, Pool.Maximum))
                return;

            Pool.SetMaximum(maximum);
            HealthChanged?.Invoke(Pool.Current, Pool.Maximum);
        }

        /// <summary>The configured base maximum health, before passives.</summary>
        public float BaseMaximum => m_MaxHealth;

        /// <summary>Sets the permanent upgrades' share of regeneration and defence, at the start of a run.</summary>
        public void ApplyUpgrades(UpgradeTotals upgrades) => m_Upgrades = upgrades;

        /// <summary>Regenerates health. Called by RunSession after player movement.</summary>
        public void Tick(float deltaTime)
        {
            float rate = m_Upgrades.Apply(m_RegenerationPerSecond, UpgradeEffect.Regeneration, UpgradeEffect.RegenerationPercent);
            if ((float)(Pool.Current / Pool.Maximum) < k_LowHealth) // the cast makes exactly 30% compare equal
                rate *= 1f + m_Upgrades[UpgradeEffect.LowHealthRegenerationPercent];
            if (Pool.Regenerate(rate, deltaTime) > 0f)
                HealthChanged?.Invoke(Pool.Current, Pool.Maximum);
        }

        /// <summary>The single damage path. Returns the damage actually taken after defence.</summary>
        public float TakeDamage(float baseDamage)
        {
            if (IsInvulnerable)
                return 0f;

            float taken = Pool.ApplyDamage(baseDamage, m_Upgrades.Apply(m_Defence, UpgradeEffect.Defence, UpgradeEffect.DefencePercent));
            if (taken <= 0f)
                return 0f;

            Damaged?.Invoke(taken);
            HealthChanged?.Invoke(Pool.Current, Pool.Maximum);
            if (Pool.IsDead)
                Died?.Invoke();

            return taken;
        }

        /// <summary>Heals up to the maximum; the excess is wasted. Returns the amount actually healed.</summary>
        public float Heal(float amount)
        {
            float healed = Pool.Heal(amount);
            if (healed > 0f)
                HealthChanged?.Invoke(Pool.Current, Pool.Maximum);

            return healed;
        }
    }
}
