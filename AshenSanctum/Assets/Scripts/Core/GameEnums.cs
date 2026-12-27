using System;
using UnityEngine;

namespace AshenSanctum
{
    public enum GameState
    {
        Title,
        Playing,
        LevelUp,
        Paused,
        GameOver,
        Victory,
        ShrineChoice,
        ChestReward,
        StageClear
    }

    public enum SinHeroType
    {
        Wrath,      // Ira - Blood Scythe
        Greed,      // Avaritia - Abyssal Bolts
        Gluttony,   // Gula - Cursed Flame
        Lust,       // Luxuria - Blood Chains
        Sloth,      // Acedia - Frost Mire
        Envy,       // Invidia - Soul Orbs
        Pride       // Superbia - Cathedral Lightning
    }

    public enum WeaponType
    {
        BloodScythe,
        SoulOrbs,
        AbyssalBolts,
        CathedralLightning,
        CursedFlame,
        BloodChains,
        FrostMire
    }

    public enum RelicType
    {
        VampiricChalice,
        ShadowBoots,
        ExecutionerSeal,
        HourglassOfAsh,
        SoulMagnet
    }

    public enum RareCoreType
    {
        ExecutionersHeart,
        VampiricFang,
        GildedCrown,
        TempestCatalyst,
        TitanAegis,
        PhantomSpark,
        TwinEchoPrism
    }

    public enum ShrineType
    {
        Charge,
        Succ,
        Challenge,
        Greed
    }

    public enum StageTheme
    {
        MoonlitCathedral,
        GoldenAshCrypt,
        CrimsonEclipsePalace
    }

    public enum EnemyType
    {
        SkeletonThrall,
        CryptGhoul,
        BloodAcolyte,
        IronGargoyle,
        WraithStalker,
        BossMalakor,
        BossVaelor,
        BossEclipse
    }

    public enum SfxType
    {
        Slash,
        BoltCast,
        Lightning,
        FirePool,
        Hit,
        EnemyDeath,
        PlayerHurt,
        Dash,
        ExpPickup,
        LevelUp,
        ButtonClick,
        BossSpawn,
        Victory,
        GameOver,
        CritHit,
        WaveThunder,
        KillStreak,
        BossSlam,
        ChestOpen,
        ShrineCharge,
        PortalOpen,
        WeaponEvolve
    }

    public enum VfxType
    {
        BloodSlash,
        HitSpark,
        EnemyDeathBurst,
        LightningStrike,
        LevelUpPillar,
        DashTrail,
        BossSlamTelegraph,
        BossSlamExplosion,
        HealBurst,
        CritImpact,
        DashAfterimage,
        DashShockwave,
        SoulDetonation,
        AbyssalImpact,
        FlameExplosion,
        ChainWhip,
        FrostNova,
        ChestBurst,
        ShrineActivate,
        PortalVortex,
        WeaponEvolve
    }

    public enum ProceduralAnimStyle
    {
        HumanoidHero,
        SkeletonMarch,
        GhoulLunge,
        AcolyteFloat,
        GargoyleStomp,
        WraithGlide,
        BossArchon,
        FloatingCrystal
    }

    public enum UpgradeKind
    {
        Weapon,
        Relic,
        EmergencyHeal,
        RareCore,
        ShrineBuff
    }

    [Serializable]
    public struct RunSummary
    {
        public bool IsVictory;
        public float ElapsedSeconds;
        public int FinalLevel;
        public int TotalKills;
        public bool BossDefeated;
        public int WeaponsUnlocked;
        public int RelicsUnlocked;
        public int StageReached;
        public int SilverEarned;
        public bool IsEndless;
        public SinHeroType HeroUsed;
        public int ChestsOpened;
    }

    [Serializable]
    public struct ArenaObstacle
    {
        public Vector3 Position;
        public float Radius;
        public string Label;

        public ArenaObstacle(Vector3 position, float radius, string label = "")
        {
            Position = position;
            Radius = radius;
            Label = label;
        }
    }
}
