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
            new WeaponLevelStats(60f, 0.85f, 4, 8.8f, 18.2f, 99)
        };

        private static readonly float[] BloodScytheHitRadii = new float[]
        {
            1.35f, 1.45f, 1.55f, 1.65f, 1.85f
        };

        private static readonly WeaponLevelStats[] SoulOrbsLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(16f, 0.45f, 2, 2.60f, 150f, 99),
            new WeaponLevelStats(20f, 0.45f, 3, 2.80f, 175f, 99),
            new WeaponLevelStats(25f, 0.45f, 4, 3.00f, 200f, 99),
            new WeaponLevelStats(32f, 0.42f, 5, 3.25f, 235f, 99),
            new WeaponLevelStats(44f, 0.38f, 8, 3.55f, 340f, 99)
        };

        private static readonly WeaponLevelStats[] AbyssalBoltsLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(18f, 0.95f, 2, 16.0f, 16.0f, 1),
            new WeaponLevelStats(22f, 0.85f, 3, 17.0f, 16.5f, 1),
            new WeaponLevelStats(27f, 0.78f, 4, 18.0f, 17.5f, 2),
            new WeaponLevelStats(33f, 0.70f, 5, 19.0f, 18.5f, 2),
            new WeaponLevelStats(44f, 0.58f, 6, 21.0f, 21.0f, 3)
        };

        private static readonly WeaponLevelStats[] CathedralLightningLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(42f, 2.30f, 1, 2.4f, 13.5f, 99),
            new WeaponLevelStats(52f, 2.10f, 2, 2.6f, 13.5f, 99),
            new WeaponLevelStats(64f, 1.90f, 3, 2.9f, 13.5f, 99),
            new WeaponLevelStats(78f, 1.70f, 4, 3.2f, 13.5f, 99),
            new WeaponLevelStats(98f, 1.48f, 5, 3.7f, 14.5f, 99)
        };

        private static readonly WeaponLevelStats[] CursedFlameLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(10f, 2.80f, 1, 2.3f, 3.5f, 99),
            new WeaponLevelStats(13f, 2.60f, 1, 2.7f, 4.2f, 99),
            new WeaponLevelStats(16f, 2.40f, 2, 3.0f, 4.6f, 99),
            new WeaponLevelStats(20f, 2.20f, 2, 3.3f, 5.2f, 99),
            new WeaponLevelStats(27f, 1.95f, 3, 3.7f, 5.8f, 99)
        };

        // Blood Chains (Lust): Damage, Cooldown, TargetCount, ReachMeters, CharmDuration, Pierce
        private static readonly WeaponLevelStats[] BloodChainsLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(22f, 1.35f, 2, 10.5f, 1.60f, 99),
            new WeaponLevelStats(28f, 1.25f, 3, 10.5f, 1.60f, 99),
            new WeaponLevelStats(35f, 1.15f, 4, 11.2f, 1.75f, 99),
            new WeaponLevelStats(44f, 1.05f, 5, 11.8f, 1.90f, 99),
            new WeaponLevelStats(58f, 0.90f, 8, 12.8f, 2.20f, 99)
        };

        // Frost Mire (Sloth): TickDamage, Cooldown, ZoneCount, ZoneRadius, ZoneDuration, Pierce
        private static readonly WeaponLevelStats[] FrostMireLevels = new WeaponLevelStats[]
        {
            new WeaponLevelStats(9f, 2.75f, 1, 2.8f, 4.2f, 99),
            new WeaponLevelStats(12f, 2.55f, 1, 3.2f, 4.8f, 99),
            new WeaponLevelStats(16f, 2.35f, 2, 3.6f, 5.2f, 99),
            new WeaponLevelStats(21f, 2.15f, 2, 4.0f, 5.8f, 99),
            new WeaponLevelStats(28f, 1.95f, 3, 4.8f, 6.5f, 99)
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
                case WeaponType.BloodChains:        return BloodChainsLevels[idx];
                case WeaponType.FrostMire:          return FrostMireLevels[idx];
                default:                            return BloodScytheLevels[0];
            }
        }

        public static float GetScytheSlashRadius(int level)
        {
            int idx = Mathf.Clamp(level, 1, MaxLevel) - 1;
            return BloodScytheHitRadii[idx];
        }

        public static bool IsEvolvedLevel(int level)
        {
            return level >= MaxLevel;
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
                case WeaponType.BloodChains:        return "Blood Chains";
                case WeaponType.FrostMire:          return "Frost Mire";
                default:                            return type.ToString();
            }
        }

        public static string GetEvolvedName(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.BloodScythe:        return "CRIMSON VORTEX";
                case WeaponType.SoulOrbs:           return "ABYSSAL HALO";
                case WeaponType.AbyssalBolts:       return "VOID BARRAGE";
                case WeaponType.CathedralLightning: return "WRATH TEMPEST";
                case WeaponType.CursedFlame:        return "HELLFIRE CALDERA";
                case WeaponType.BloodChains:        return "CRIMSON DOMINION";
                case WeaponType.FrostMire:          return "GLACIAL OBLIVION";
                default:                            return type.ToString().ToUpperInvariant();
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
                case WeaponType.BloodChains:        return "CHN";
                case WeaponType.FrostMire:          return "FRS";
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
                        default: return "EVOLUTION — CRIMSON VORTEX: Unleashes a 360° ring of colossal returning mega-scythes leaving blazing blood shockwaves!";
                    }

                case WeaponType.SoulOrbs:
                    switch (lv)
                    {
                        case 1: return "Summons 2 luminous Soul Lanterns orbiting around you (16 DMG).";
                        case 2: return "+1 Soul Lantern (3 total) & faster orbit spin (20 DMG).";
                        case 3: return "4 orbiting Soul Lanterns with wider guardian ring (25 DMG).";
                        case 4: return "5 swift Soul Lanterns shredding nearby foes (32 DMG).";
                        default: return "EVOLUTION — ABYSSAL HALO: 8 blazing twin-ring orbs whirl at 340 deg/s with a pulsing soul-fire burn ring scorching all nearby foes!";
                    }

                case WeaponType.AbyssalBolts:
                    switch (lv)
                    {
                        case 1: return "Fires 2 homing shadow-violet bolts at nearest threats (18 DMG).";
                        case 2: return "Volley of 3 homing Abyssal Bolts with faster reload (22 DMG).";
                        case 3: return "4 bolts that pierce 2 foes with sharper homing (27 DMG).";
                        case 4: return "Rapid barrage of 5 piercing Abyssal Bolts (33 DMG).";
                        default: return "EVOLUTION — VOID BARRAGE: 6 supersonic piercing bolts split on hit into 2 homing mini void-shards for screen-filling dark chaos!";
                    }

                case WeaponType.CathedralLightning:
                    switch (lv)
                    {
                        case 1: return "Calls a heavenly thunderbolt onto nearby foes (42 AoE DMG).";
                        case 2: return "Strikes 2 random enemies with wider shockwave (52 DMG).";
                        case 3: return "3 roaring lightning pillars with 2.9m blast radius (64 DMG).";
                        case 4: return "4 wrathful strikes shattering clustered hordes (78 DMG).";
                        default: return "EVOLUTION — WRATH TEMPEST: 5 cataclysmic sky-bolts chain golden-crimson lightning arcs across nearby foes for 65% storm AoE!";
                    }

                case WeaponType.CursedFlame:
                    switch (lv)
                    {
                        case 1: return "Lobs a brimstone vial leaving a 3.5s burning pool (25 DPS).";
                        case 2: return "Larger 2.7m brimstone pool lasting 4.2s (32.5 DPS).";
                        case 3: return "Hurl 2 Cursed Flame vials burning across 3.0m pools (40 DPS).";
                        case 4: return "2 hotter vials burning for 5.2s across 3.3m zones (50 DPS).";
                        default: return "EVOLUTION — HELLFIRE CALDERA: Drops colossal magma craters that periodically erupt fiery meteor bursts incinerating all foes!";
                    }

                case WeaponType.BloodChains:
                    switch (lv)
                    {
                        case 1: return "Snaps 2 magenta blood whips at nearest foes, charming & staggering them (22 DMG).";
                        case 2: return "Lash 3 foes with faster crimson whips & sharper charm bite (28 DMG).";
                        case 3: return "4 far-reaching Blood Chains reeling & softening clustered threats (35 DMG).";
                        case 4: return "5 relentless magenta whips draining life across 11.8m (44 DMG).";
                        default: return "EVOLUTION — CRIMSON DOMINION: Lashes 8 blazing chains in a magenta web nova, triggering crimson soul detonations on every victim!";
                    }

                case WeaponType.FrostMire:
                    switch (lv)
                    {
                        case 1: return "Drops an ash-frost sigil beneath clustered foes dealing cold DoT & 45% slow.";
                        case 2: return "Wider 3.2m frost sigil lasting 4.8s with deeper glacial chill (12 DMG/tick).";
                        case 3: return "Conjure 2 expanding 3.6m Frost Mires bogging down the horde (16 DMG/tick).";
                        case 4: return "2 biting 4.0m frost zones lasting 5.8s with crushing chill (21 DMG/tick).";
                        default: return "EVOLUTION — GLACIAL OBLIVION: Drops 3 giant 4.8m glacial sigils that FREEZE enemies solid on pulse and shatter them with frost shockwaves!";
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
                case WeaponType.BloodChains:        return MaterialPalette.LustMagentaColor;
                case WeaponType.FrostMire:          return MaterialPalette.FrostIceColor;
                default:                            return MaterialPalette.AntiqueGoldColor;
            }
        }
    }
}
