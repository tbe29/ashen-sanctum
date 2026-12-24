using UnityEngine;

namespace AshenSanctum
{
    public struct WeaponLevelStats
    {
        public float Damage;
        public float Cooldown;
        public int Count;
        public float AreaOrRange;
        public float SpeedOrDuration;
        public int Pierce;

        public WeaponLevelStats(float damage, float cooldown, int count, float areaOrRange, float speedOrDuration, int pierce)
        {
            Damage = damage;
            Cooldown = cooldown;
            Count = count;
            AreaOrRange = areaOrRange;
            SpeedOrDuration = speedOrDuration;
            Pierce = pierce;
        }
    }

    public static class WeaponData
    {
        public const int MaxLevel = 5;

        private static readonly WeaponLevelStats[] BloodScytheLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(24f, 1.25f, 1, 6.2f, 14.5f, 99),
            new WeaponLevelStats(30f, 1.15f, 2, 6.6f, 15.2f, 99),
            new WeaponLevelStats(38f, 1.05f, 2, 7.2f, 16.0f, 99),
            new WeaponLevelStats(46f, 0.95f, 3, 7.8f, 16.8f, 99),
            new WeaponLevelStats(58f, 0.85f, 4, 8.5f, 17.8f, 99)
        };

        private static readonly float[] BloodScytheHitRadii = new float[]
        {
            1.35f, 1.45f, 1.55f, 1.65f, 1.80f
        };

        private static readonly WeaponLevelStats[] SoulOrbsLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(16f, 0.45f, 2, 2.60f, 150f, 99),
            new WeaponLevelStats(20f, 0.45f, 3, 2.80f, 175f, 99),
            new WeaponLevelStats(25f, 0.45f, 4, 3.00f, 200f, 99),
            new WeaponLevelStats(31f, 0.45f, 5, 3.20f, 230f, 99),
            new WeaponLevelStats(40f, 0.45f, 6, 3.45f, 265f, 99)
        };

        private static readonly WeaponLevelStats[] AbyssalBoltsLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(18f, 0.95f, 2, 16.0f, 16.0f, 1),
            new WeaponLevelStats(22f, 0.85f, 3, 17.0f, 16.5f, 1),
            new WeaponLevelStats(27f, 0.78f, 4, 18.0f, 17.5f, 2),
            new WeaponLevelStats(33f, 0.70f, 5, 19.0f, 18.5f, 2),
            new WeaponLevelStats(42f, 0.60f, 6, 20.0f, 20.0f, 3)
        };

        private static readonly WeaponLevelStats[] CathedralLightningLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(42f, 2.30f, 1, 2.4f, 13.5f, 99),
            new WeaponLevelStats(52f, 2.10f, 2, 2.6f, 13.5f, 99),
            new WeaponLevelStats(64f, 1.90f, 3, 2.9f, 13.5f, 99),
            new WeaponLevelStats(78f, 1.70f, 4, 3.2f, 13.5f, 99),
            new WeaponLevelStats(96f, 1.50f, 5, 3.6f, 13.5f, 99)
        };

        private static readonly WeaponLevelStats[] CursedFlameLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(10f, 2.80f, 1, 2.3f, 3.5f, 99),
            new WeaponLevelStats(13f, 2.60f, 1, 2.7f, 4.2f, 99),
            new WeaponLevelStats(16f, 2.40f, 2, 3.0f, 4.6f, 99),
            new WeaponLevelStats(20f, 2.20f, 2, 3.3f, 5.2f, 99),
            new WeaponLevelStats(26f, 2.00f, 3, 3.7f, 5.8f, 99)
        };

        public static WeaponLevelStats GetStats(WeaponType type, int level)
        {
            int idx = Mathf.Clamp(level, 1, MaxLevel) - 1;
            switch (type)
            {
                case WeaponType.BloodScythe:        return BloodScytheLevels[idx];
                case WeaponType.SoulOrbs:           return SoulOrbsLevels[idx];
                case WeaponType.AbyssalBolts:       return AbyssalBoltsLevels[idx];
                case WeaponType.CathedralLightning: return CathedralLightningLevels[idx];
                case WeaponType.CursedFlame:        return CursedFlameLevels[idx];
                default:                            return BloodScytheLevels[0];
            }
        }

        public static float GetScytheSlashRadius(int level)
        {
            int idx = Mathf.Clamp(level, 1, MaxLevel) - 1;
            return BloodScytheHitRadii[idx];
        }

        public static string GetDisplayName(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.BloodScythe:        return "Blood Scythe";
                case WeaponType.SoulOrbs:           return "Soul Lanterns";
                case WeaponType.AbyssalBolts:       return "Abyssal Bolts";
                case WeaponType.CathedralLightning: return "Cathedral Lightning";
                case WeaponType.CursedFlame:        return "Cursed Flame";
                default:                            return type.ToString();
            }
        }

        public static string GetShortTag(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.BloodScythe:        return "SCY";
                case WeaponType.SoulOrbs:           return "ORB";
                case WeaponType.AbyssalBolts:       return "BLT";
                case WeaponType.CathedralLightning: return "LTN";
                case WeaponType.CursedFlame:        return "FLM";
                default:                            return "WPN";
            }
        }

        public static string GetUpgradeDescription(WeaponType type, int nextLevel)
        {
            int lv = Mathf.Clamp(nextLevel, 1, MaxLevel);
            switch (type)
            {
                case WeaponType.BloodScythe:
                    switch (lv)
                    {
                        case 1: return "Hurls a spinning crimson crescent scythe that pierces enemies.";
                        case 2: return "Unleash 2 fanned Blood Scythes (+6 DMG, faster cast).";
                        case 3: return "BOOMERANG: Scythes curve back to cleave enemies twice! (+8 DMG)";
                        case 4: return "Hurl 3 returning Blood Scythes with wider cleave (+8 DMG).";
                        default: return "Crimson tempest of 4 giant returning Scythes (58 DMG, 0.85s CD).";
                    }

                case WeaponType.SoulOrbs:
                    switch (lv)
                    {
                        case 1: return "Summons 2 luminous Soul Lanterns orbiting around you (16 DMG).";
                        case 2: return "+1 Soul Lantern (3 total) & faster orbit spin (20 DMG).";
                        case 3: return "4 orbiting Soul Lanterns with wider guardian ring (25 DMG).";
                        case 4: return "5 swift Soul Lanterns shredding nearby foes (31 DMG).";
                        default: return "Sanctum vortex of 6 blazing Soul Lanterns (40 DMG, 265 deg/s).";
                    }

                case WeaponType.AbyssalBolts:
                    switch (lv)
                    {
                        case 1: return "Fires 2 homing shadow-violet bolts at nearest threats (18 DMG).";
                        case 2: return "Volley of 3 homing Abyssal Bolts with faster reload (22 DMG).";
                        case 3: return "4 bolts that pierce 2 foes with sharper homing (27 DMG).";
                        case 4: return "Rapid barrage of 5 piercing Abyssal Bolts (33 DMG).";
                        default: return "Supersonic volley of 6 bolts piercing 3 enemies (42 DMG).";
                    }

                case WeaponType.CathedralLightning:
                    switch (lv)
                    {
                        case 1: return "Calls a heavenly thunderbolt onto nearby foes (42 AoE DMG).";
                        case 2: return "Strikes 2 random enemies with wider shockwave (52 DMG).";
                        case 3: return "3 roaring lightning pillars with 2.9m blast radius (64 DMG).";
                        case 4: return "4 wrathful strikes shattering clustered hordes (78 DMG).";
                        default: return "Cataclysm of 5 golden thunderbolts across 3.6m blasts (96 DMG).";
                    }

                case WeaponType.CursedFlame:
                    switch (lv)
                    {
                        case 1: return "Lobs a brimstone vial leaving a 3.5s burning pool (25 DPS).";
                        case 2: return "Larger 2.7m brimstone pool lasting 4.2s (32.5 DPS).";
                        case 3: return "Hurl 2 Cursed Flame vials burning across 3.0m pools (40 DPS).";
                        case 4: return "2 hotter vials burning for 5.2s across 3.3m zones (50 DPS).";
                        default: return "3 inferno vials igniting huge 3.7m pools for 5.8s (65 DPS).";
                    }

                default:
                    return "Empowers this Gothic weapon.";
            }
        }

        public static Color GetAccentColor(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.BloodScythe:        return MaterialPalette.BloodGlowColor;
                case WeaponType.SoulOrbs:           return MaterialPalette.SoulCyanColor;
                case WeaponType.AbyssalBolts:       return MaterialPalette.AbyssVioletColor;
                case WeaponType.CathedralLightning: return MaterialPalette.HolyGoldColor;
                case WeaponType.CursedFlame:        return MaterialPalette.BrimstoneOrangeColor;
                default:                            return MaterialPalette.AntiqueGoldColor;
            }
        }
    }
}
