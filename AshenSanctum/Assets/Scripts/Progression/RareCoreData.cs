using UnityEngine;

namespace AshenSanctum
{
    public struct RareCoreConfig
    {
        public RareCoreType Type;
        public string DisplayName;
        public string ShortTag;
        public string Description;
        public Color AccentColor;
    }

    public static class RareCoreData
    {
        public static readonly RareCoreType[] AllCores = new RareCoreType[]
        {
            RareCoreType.ExecutionersHeart,
            RareCoreType.VampiricFang,
            RareCoreType.GildedCrown,
            RareCoreType.TempestCatalyst,
            RareCoreType.TitanAegis,
            RareCoreType.PhantomSpark,
            RareCoreType.TwinEchoPrism
        };

        private static readonly RareCoreConfig ExecutionersHeartConfig = new RareCoreConfig
        {
            Type = RareCoreType.ExecutionersHeart,
            DisplayName = "Executioner's Heart",
            ShortTag = "HRT",
            Description = "+15% Crit Chance and +40% Crit Damage on all Gothic weapons.",
            AccentColor = new Color(0.980f, 0.188f, 0.302f, 1f) // #FA304D
        };

        private static readonly RareCoreConfig VampiricFangConfig = new RareCoreConfig
        {
            Type = RareCoreType.VampiricFang,
            DisplayName = "Vampiric Fang",
            ShortTag = "FNG",
            Description = "+4% Lifesteal on all damage dealt and +15 Max HP (heals 15 HP now).",
            AccentColor = new Color(0.961f, 0.239f, 0.620f, 1f) // #F53D9E
        };

        private static readonly RareCoreConfig GildedCrownConfig = new RareCoreConfig
        {
            Type = RareCoreType.GildedCrown,
            DisplayName = "Gilded Crown",
            ShortTag = "CRN",
            Description = "+35% Silver earned and +20% EXP gain from all foes and chests.",
            AccentColor = new Color(1.000f, 0.820f, 0.239f, 1f) // #FFD13D
        };

        private static readonly RareCoreConfig TempestCatalystConfig = new RareCoreConfig
        {
            Type = RareCoreType.TempestCatalyst,
            DisplayName = "Tempest Catalyst",
            ShortTag = "TMP",
            Description = "+22% Weapon Area/Blast Radius and -10% Cooldown on all skills.",
            AccentColor = new Color(0.278f, 0.941f, 1.000f, 1f) // #47F0FF
        };

        private static readonly RareCoreConfig TitanAegisConfig = new RareCoreConfig
        {
            Type = RareCoreType.TitanAegis,
            DisplayName = "Titan Aegis",
            ShortTag = "AEG",
            Description = "+45 Max HP (heals 45 HP now) and +12% Damage Reduction against all hits.",
            AccentColor = new Color(0.239f, 0.941f, 0.678f, 1f) // #3DF0AD
        };

        private static readonly RareCoreConfig PhantomSparkConfig = new RareCoreConfig
        {
            Type = RareCoreType.PhantomSpark,
            DisplayName = "Phantom Spark",
            ShortTag = "SPK",
            Description = "+14% Move Speed, -15% Dash Cooldown, and +1.4m Soul pickup radius.",
            AccentColor = new Color(0.722f, 0.420f, 1.000f, 1f) // #B86BFF
        };

        private static readonly RareCoreConfig TwinEchoPrismConfig = new RareCoreConfig
        {
            Type = RareCoreType.TwinEchoPrism,
            DisplayName = "Twin Echo Prism",
            ShortTag = "PRM",
            Description = "+1 Bonus Projectile/Orb on ALL weapons and +12% base Weapon Damage.",
            AccentColor = new Color(1.000f, 0.922f, 0.522f, 1f) // #FFEB85
        };

        public static RareCoreConfig GetConfig(RareCoreType core)
        {
            switch (core)
            {
                case RareCoreType.ExecutionersHeart: return ExecutionersHeartConfig;
                case RareCoreType.VampiricFang:      return VampiricFangConfig;
                case RareCoreType.GildedCrown:       return GildedCrownConfig;
                case RareCoreType.TempestCatalyst:   return TempestCatalystConfig;
                case RareCoreType.TitanAegis:        return TitanAegisConfig;
                case RareCoreType.PhantomSpark:      return PhantomSparkConfig;
                case RareCoreType.TwinEchoPrism:     return TwinEchoPrismConfig;
                default:                             return ExecutionersHeartConfig;
            }
        }
    }
}
