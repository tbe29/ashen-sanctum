using UnityEngine;

namespace AshenSanctum
{
    public struct SinHeroConfig
    {
        public SinHeroType Type;
        public string DisplayName;
        public string SinTitle;
        public WeaponType StartingWeapon;
        public int UnlockSilverCost;
        public float BaseMaxHealth;
        public float BaseMoveSpeed;
        public float BaseDamageMult;
        public float BaseCooldownMult;
        public float BaseCritChance;
        public float BaseDashCooldown;
        public float BasePickupRadius;
        public float BaseAreaMult;
        public float BaseSilverMult;
        public float BaseLifesteal;
        public int BonusProjectiles;
        public Color PrimaryColor;
        public Color AccentColor;
        public string PassiveName;
        public string PassiveDescription;
    }

    public static class SinHeroData
    {
        public static readonly SinHeroType[] AllHeroes = new SinHeroType[]
        {
            SinHeroType.Wrath,
            SinHeroType.Greed,
            SinHeroType.Gluttony,
            SinHeroType.Lust,
            SinHeroType.Sloth,
            SinHeroType.Envy,
            SinHeroType.Pride
        };

        private static readonly SinHeroConfig WrathConfig = new SinHeroConfig
        {
            Type = SinHeroType.Wrath,
            DisplayName = "IRA",
            SinTitle = "SIN OF WRATH",
            StartingWeapon = WeaponType.BloodScythe,
            UnlockSilverCost = 0,
            BaseMaxHealth = 125f,
            BaseMoveSpeed = 6.6f,
            BaseDamageMult = 1.08f,
            BaseCooldownMult = 1.00f,
            BaseCritChance = 0.20f,
            BaseDashCooldown = 2.50f,
            BasePickupRadius = 3.3f,
            BaseAreaMult = 1.05f,
            BaseSilverMult = 1.00f,
            BaseLifesteal = 0.00f,
            BonusProjectiles = 0,
            PrimaryColor = new Color(230f / 255f, 34f / 255f, 59f / 255f, 1f),   // #E6223B
            AccentColor = new Color(255f / 255f, 122f / 255f, 56f / 255f, 1f),   // #FF7A38
            PassiveName = "BLOOD BERSERK",
            PassiveDescription = "Gains up to +60% damage as HP drops, fueled by 20% base Crit."
        };

        private static readonly SinHeroConfig GreedConfig = new SinHeroConfig
        {
            Type = SinHeroType.Greed,
            DisplayName = "AVARITIA",
            SinTitle = "SIN OF GREED",
            StartingWeapon = WeaponType.AbyssalBolts,
            UnlockSilverCost = 0,
            BaseMaxHealth = 100f,
            BaseMoveSpeed = 6.9f,
            BaseDamageMult = 1.00f,
            BaseCooldownMult = 0.96f,
            BaseCritChance = 0.16f,
            BaseDashCooldown = 2.40f,
            BasePickupRadius = 3.8f,
            BaseAreaMult = 1.00f,
            BaseSilverMult = 1.45f,
            BaseLifesteal = 0.00f,
            BonusProjectiles = 0,
            PrimaryColor = new Color(245f / 255f, 197f / 255f, 66f / 255f, 1f),  // #F5C542
            AccentColor = new Color(255f / 255f, 240f / 255f, 168f / 255f, 1f),  // #FFF0A8
            PassiveName = "GILDED AVARICE",
            PassiveDescription = "+45% Silver earned & up to +45% damage scaling with Silver collected this run."
        };

        private static readonly SinHeroConfig GluttonyConfig = new SinHeroConfig
        {
            Type = SinHeroType.Gluttony,
            DisplayName = "GULA",
            SinTitle = "SIN OF GLUTTONY",
            StartingWeapon = WeaponType.CursedFlame,
            UnlockSilverCost = 80,
            BaseMaxHealth = 135f,
            BaseMoveSpeed = 6.2f,
            BaseDamageMult = 1.02f,
            BaseCooldownMult = 1.00f,
            BaseCritChance = 0.14f,
            BaseDashCooldown = 2.60f,
            BasePickupRadius = 3.6f,
            BaseAreaMult = 1.15f,
            BaseSilverMult = 1.00f,
            BaseLifesteal = 0.00f,
            BonusProjectiles = 0,
            PrimaryColor = new Color(112f / 255f, 214f / 255f, 60f / 255f, 1f),  // #70D63C
            AccentColor = new Color(255f / 255f, 138f / 255f, 43f / 255f, 1f),   // #FF8A2B
            PassiveName = "ENDLESS FEAST",
            PassiveDescription = "Every 15 kills permanently grants +4 Max HP and immediately restores 6 HP."
        };

        private static readonly SinHeroConfig LustConfig = new SinHeroConfig
        {
            Type = SinHeroType.Lust,
            DisplayName = "LUXURIA",
            SinTitle = "SIN OF LUST",
            StartingWeapon = WeaponType.BloodChains,
            UnlockSilverCost = 110,
            BaseMaxHealth = 105f,
            BaseMoveSpeed = 7.1f,
            BaseDamageMult = 1.00f,
            BaseCooldownMult = 0.95f,
            BaseCritChance = 0.18f,
            BaseDashCooldown = 2.25f,
            BasePickupRadius = 3.4f,
            BaseAreaMult = 1.08f,
            BaseSilverMult = 1.00f,
            BaseLifesteal = 0.06f,
            BonusProjectiles = 0,
            PrimaryColor = new Color(250f / 255f, 56f / 255f, 158f / 255f, 1f),  // #FA389E
            AccentColor = new Color(255f / 255f, 156f / 255f, 210f / 255f, 1f),  // #FF9CD2
            PassiveName = "CRIMSON SEDUCTION",
            PassiveDescription = "6% Lifesteal on all damage dealt & Blood Chains charm slowed foes."
        };

        private static readonly SinHeroConfig SlothConfig = new SinHeroConfig
        {
            Type = SinHeroType.Sloth,
            DisplayName = "ACEDIA",
            SinTitle = "SIN OF SLOTH",
            StartingWeapon = WeaponType.FrostMire,
            UnlockSilverCost = 140,
            BaseMaxHealth = 115f,
            BaseMoveSpeed = 6.1f,
            BaseDamageMult = 1.00f,
            BaseCooldownMult = 0.90f,
            BaseCritChance = 0.14f,
            BaseDashCooldown = 1.65f,
            BasePickupRadius = 3.4f,
            BaseAreaMult = 1.18f,
            BaseSilverMult = 1.00f,
            BaseLifesteal = 0.00f,
            BonusProjectiles = 0,
            PrimaryColor = new Color(92f / 255f, 225f / 255f, 255f / 255f, 1f),  // #5CE1FF
            AccentColor = new Color(184f / 255f, 242f / 255f, 255f / 255f, 1f),  // #B8F2FF
            PassiveName = "NUMBING AURA",
            PassiveDescription = "Chilling 6.5m aura slows nearby foes by 28% with an ultra-fast 1.65s Dash."
        };

        private static readonly SinHeroConfig EnvyConfig = new SinHeroConfig
        {
            Type = SinHeroType.Envy,
            DisplayName = "INVIDIA",
            SinTitle = "SIN OF ENVY",
            StartingWeapon = WeaponType.SoulOrbs,
            UnlockSilverCost = 180,
            BaseMaxHealth = 105f,
            BaseMoveSpeed = 6.8f,
            BaseDamageMult = 0.96f,
            BaseCooldownMult = 0.95f,
            BaseCritChance = 0.16f,
            BaseDashCooldown = 2.35f,
            BasePickupRadius = 3.5f,
            BaseAreaMult = 1.00f,
            BaseSilverMult = 1.00f,
            BaseLifesteal = 0.00f,
            BonusProjectiles = 1,
            PrimaryColor = new Color(164f / 255f, 91f / 255f, 255f / 255f, 1f),  // #A45BFF
            AccentColor = new Color(56f / 255f, 245f / 255f, 176f / 255f, 1f),   // #38F5B0
            PassiveName = "MIMIC COVET",
            PassiveDescription = "+1 extra projectile/orb on ALL weapons & 2x EXP from slain Elites and Bosses."
        };

        private static readonly SinHeroConfig PrideConfig = new SinHeroConfig
        {
            Type = SinHeroType.Pride,
            DisplayName = "SUPERBIA",
            SinTitle = "SIN OF PRIDE",
            StartingWeapon = WeaponType.CathedralLightning,
            UnlockSilverCost = 240,
            BaseMaxHealth = 110f,
            BaseMoveSpeed = 6.7f,
            BaseDamageMult = 1.22f,
            BaseCooldownMult = 0.94f,
            BaseCritChance = 0.22f,
            BaseDashCooldown = 2.45f,
            BasePickupRadius = 3.4f,
            BaseAreaMult = 1.20f,
            BaseSilverMult = 1.00f,
            BaseLifesteal = 0.00f,
            BonusProjectiles = 0,
            PrimaryColor = new Color(255f / 255f, 225f / 255f, 120f / 255f, 1f), // #FFE178
            AccentColor = Color.white,                                            // #FFFFFF
            PassiveName = "SOVEREIGN WILL",
            PassiveDescription = "+22% DMG, +20% AoE, 22% Crit & knockback immunity while above 85% HP."
        };

        public static SinHeroConfig GetConfig(SinHeroType hero)
        {
            switch (hero)
            {
                case SinHeroType.Wrath:    return WrathConfig;
                case SinHeroType.Greed:    return GreedConfig;
                case SinHeroType.Gluttony: return GluttonyConfig;
                case SinHeroType.Lust:     return LustConfig;
                case SinHeroType.Sloth:    return SlothConfig;
                case SinHeroType.Envy:     return EnvyConfig;
                case SinHeroType.Pride:    return PrideConfig;
                default:                   return WrathConfig;
            }
        }
    }
}
