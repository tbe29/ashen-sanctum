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
        Victory
    }

    public enum WeaponType
    {
        BloodScythe,
        SoulOrbs,
        AbyssalBolts,
        CathedralLightning,
        CursedFlame
    }

    public enum RelicType
    {
        VampiricChalice,
        ShadowBoots,
        ExecutionerSeal,
        HourglassOfAsh,
        SoulMagnet
    }

    public enum EnemyType
    {
        SkeletonThrall,
        CryptGhoul,
        BloodAcolyte,
        IronGargoyle,
        WraithStalker,
        BossMalakor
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
        BossSlam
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
        FlameExplosion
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
        EmergencyHeal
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
