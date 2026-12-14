using System.Globalization;

namespace Game.Core
{
    /// <summary>How an upgrade level reads: a text key with one number, for example "+10% damage" (TECHNICAL_DESIGN.md, Section 11).</summary>
    public static class UpgradeText
    {
        public static string Key(UpgradeEffect effect)
        {
            switch (effect)
            {
                case UpgradeEffect.MaxHealth: return "effect.max_health";
                case UpgradeEffect.MaxHealthPercent: return "effect.max_health_percent";
                case UpgradeEffect.HealthPickupPercent: return "effect.health_pickup_percent";
                case UpgradeEffect.Regeneration: return "effect.regeneration";
                case UpgradeEffect.RegenerationPercent: return "effect.regeneration_percent";
                case UpgradeEffect.LowHealthRegenerationPercent: return "effect.low_health_regeneration_percent";
                case UpgradeEffect.Defence: return "effect.defence";
                case UpgradeEffect.DefencePercent: return "effect.defence_percent";
                case UpgradeEffect.PickupRadiusPercent: return "effect.pickup_radius_percent";
                case UpgradeEffect.XpPercent: return "effect.xp_percent";
                case UpgradeEffect.DamagePercent: return "effect.damage_percent";
                case UpgradeEffect.StrongEnemyDamagePercent: return "effect.strong_enemy_damage_percent";
                case UpgradeEffect.AreaPercent: return "effect.area_percent";
                default: return "effect.cooldown_percent";
            }
        }

        public static string Amount(in UpgradeLevel level)
        {
            bool flat = level.Effect == UpgradeEffect.MaxHealth || level.Effect == UpgradeEffect.Regeneration || level.Effect == UpgradeEffect.Defence;
            return flat
                ? level.Amount.ToString("0.##", CultureInfo.InvariantCulture)
                : (level.Amount * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }
    }
}
