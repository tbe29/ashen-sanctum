using UnityEngine;

namespace AshenSanctum
{
    public struct EnemyArchetypeConfig
    {
        public EnemyType Type;
        public string DisplayName;
        public float BaseHp;
        public float MoveSpeed;
        public float ContactDamage;
        public float CollisionRadius;
        public float KnockbackResistance;
        public int ExpValue;
        public int ExpGemTier;
        public float AttackRange;
        public float AttackCooldown;
        public bool IsRanged;
        public bool IsBoss;
    }

    public static class EnemyData
    {
        public static EnemyArchetypeConfig GetConfig(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.SkeletonThrall:
                    return new EnemyArchetypeConfig
                    {
                        Type = EnemyType.SkeletonThrall,
                        DisplayName = "Skeleton Thrall",
                        BaseHp = 30f,
                        MoveSpeed = 3.1f,
                        ContactDamage = 9f,
                        CollisionRadius = 0.55f,
                        KnockbackResistance = 0f,
                        ExpValue = 3,
                        ExpGemTier = 0,
                        AttackRange = 0f,
                        AttackCooldown = 0f,
                        IsRanged = false,
                        IsBoss = false
                    };

                case EnemyType.CryptGhoul:
                    return new EnemyArchetypeConfig
                    {
                        Type = EnemyType.CryptGhoul,
                        DisplayName = "Crypt Ghoul",
                        BaseHp = 19f,
                        MoveSpeed = 5.1f,
                        ContactDamage = 8f,
                        CollisionRadius = 0.50f,
                        KnockbackResistance = 0f,
                        ExpValue = 3,
                        ExpGemTier = 0,
                        AttackRange = 0f,
                        AttackCooldown = 0f,
                        IsRanged = false,
                        IsBoss = false
                    };

                case EnemyType.BloodAcolyte:
                    return new EnemyArchetypeConfig
                    {
                        Type = EnemyType.BloodAcolyte,
                        DisplayName = "Blood Acolyte",
                        BaseHp = 42f,
                        MoveSpeed = 2.6f,
                        ContactDamage = 11f,
                        CollisionRadius = 0.55f,
                        KnockbackResistance = 0.15f,
                        ExpValue = 6,
                        ExpGemTier = 1,
                        AttackRange = 8.5f,
                        AttackCooldown = 2.6f,
                        IsRanged = true,
                        IsBoss = false
                    };

                case EnemyType.IronGargoyle:
                    return new EnemyArchetypeConfig
                    {
                        Type = EnemyType.IronGargoyle,
                        DisplayName = "Iron Gargoyle",
                        BaseHp = 125f,
                        MoveSpeed = 2.2f,
                        ContactDamage = 18f,
                        CollisionRadius = 0.88f,
                        KnockbackResistance = 0.75f,
                        ExpValue = 12,
                        ExpGemTier = 2,
                        AttackRange = 0f,
                        AttackCooldown = 0f,
                        IsRanged = false,
                        IsBoss = false
                    };

                case EnemyType.WraithStalker:
                    return new EnemyArchetypeConfig
                    {
                        Type = EnemyType.WraithStalker,
                        DisplayName = "Wraith Stalker",
                        BaseHp = 55f,
                        MoveSpeed = 4.3f,
                        ContactDamage = 13f,
                        CollisionRadius = 0.58f,
                        KnockbackResistance = 0.30f,
                        ExpValue = 8,
                        ExpGemTier = 1,
                        AttackRange = 0f,
                        AttackCooldown = 0f,
                        IsRanged = false,
                        IsBoss = false
                    };

                case EnemyType.BossMalakor:
                    return new EnemyArchetypeConfig
                    {
                        Type = EnemyType.BossMalakor,
                        DisplayName = "LORD MALAKOR, THE ASHEN ARCHON",
                        BaseHp = 3400f,
                        MoveSpeed = 3.6f,
                        ContactDamage = 24f,
                        CollisionRadius = 1.35f,
                        KnockbackResistance = 1.0f,
                        ExpValue = 0,
                        ExpGemTier = 2,
                        AttackRange = 15f,
                        AttackCooldown = 4.8f,
                        IsRanged = true,
                        IsBoss = true
                    };

                case EnemyType.BossVaelor:
                    return new EnemyArchetypeConfig
                    {
                        Type = EnemyType.BossVaelor,
                        DisplayName = "ARCHON VAELOR, WARDEN OF ASH",
                        BaseHp = 5800f,
                        MoveSpeed = 3.9f,
                        ContactDamage = 28f,
                        CollisionRadius = 1.45f,
                        KnockbackResistance = 1.0f,
                        ExpValue = 0,
                        ExpGemTier = 2,
                        AttackRange = 16f,
                        AttackCooldown = 4.4f,
                        IsRanged = true,
                        IsBoss = true
                    };

                case EnemyType.BossEclipse:
                    return new EnemyArchetypeConfig
                    {
                        Type = EnemyType.BossEclipse,
                        DisplayName = "ECLIPSE SOVEREIGN, LORD OF THE SEVEN",
                        BaseHp = 9500f,
                        MoveSpeed = 4.3f,
                        ContactDamage = 34f,
                        CollisionRadius = 1.55f,
                        KnockbackResistance = 1.0f,
                        ExpValue = 0,
                        ExpGemTier = 2,
                        AttackRange = 17f,
                        AttackCooldown = 3.8f,
                        IsRanged = true,
                        IsBoss = true
                    };

                default:
                    return GetConfig(EnemyType.SkeletonThrall);
            }
        }
    }
}
