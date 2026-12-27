using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class PlayerStats : MonoBehaviour
    {
        public const int MaxRelicLevel = 5;

        public SinHeroType ActiveHero { get; private set; }

        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float MoveSpeed { get; private set; }
        public float DashCooldown { get; private set; }
        public float DashDuration => 0.22f;
        public float DashSpeed => 19.5f;
        public float DamageMultiplier { get; private set; }
        public float CooldownMultiplier { get; private set; }
        public float PickupRadius { get; private set; }
        public float ExpMultiplier { get; private set; }
        public float KillLeechChance { get; private set; }

        public float CritChance { get; private set; }
        public float CritDamageMultiplier { get; private set; }
        public float AreaMultiplier { get; private set; }
        public float SilverMultiplier { get; private set; }
        public float LifestealRatio { get; private set; }
        public float DamageReduction { get; private set; }
        public int BonusProjectiles { get; private set; }
        public float SlothSlowAuraRadius { get; private set; }
        public bool HasFullHpKnockbackImmunity { get; private set; }

        public int Level { get; private set; }
        public float CurrentExp { get; private set; }
        public float ExpToNextLevel { get; private set; }
        public bool HasPendingLevelUps => _pendingLevels.Count > 0;
        public IReadOnlyDictionary<RelicType, int> RelicLevels => _relicLevels;
        public IReadOnlyDictionary<RareCoreType, int> RareCoreCounts => _rareCoreCounts;

        private readonly Dictionary<RelicType, int> _relicLevels = new Dictionary<RelicType, int>();
        private readonly Dictionary<RareCoreType, int> _rareCoreCounts = new Dictionary<RareCoreType, int>();
        private readonly Queue<int> _pendingLevels = new Queue<int>();

        private float _emergencyDamageBonus;

        // Gluttony ("Endless Feast") kill tracker
        private int _gluttonyKillCounter;
        private float _gluttonyBonusMaxHp;

        // Shrine buff accumulators
        private float _shrineDamageBonus;
        private float _shrineCooldownReduction;
        private float _shrineAreaBonus;
        private float _shrineMaxHpBonus;
        private float _shrineMoveSpeedBonus;
        private float _shrineCritChanceBonus;
        private int _shrineBonusProjectiles;
        private float _shrineSilverBonus;
        private float _shrineExpBonus;

        // Lust / Vampiric Fang lifesteal accumulator & sensible per-second cap
        private float _lifestealPool;
        private float _lifestealHealedInWindow;
        private float _lifestealWindowStartTime;
        private int _lifestealDisplayBuffer;
        private float _lastLifestealFeedbackTime;

        // Sloth ("Numbing Aura") pulse timer
        private float _slothAuraTimer;

        public void ResetForNewRun()
        {
            ActiveHero = MetaProgressionManager.SelectedHero;

            _relicLevels.Clear();
            _rareCoreCounts.Clear();
            _pendingLevels.Clear();
            _emergencyDamageBonus = 0f;

            _gluttonyKillCounter = 0;
            _gluttonyBonusMaxHp = 0f;

            _shrineDamageBonus = 0f;
            _shrineCooldownReduction = 0f;
            _shrineAreaBonus = 0f;
            _shrineMaxHpBonus = 0f;
            _shrineMoveSpeedBonus = 0f;
            _shrineCritChanceBonus = 0f;
            _shrineBonusProjectiles = 0;
            _shrineSilverBonus = 0f;
            _shrineExpBonus = 0f;

            _lifestealPool = 0f;
            _lifestealHealedInWindow = 0f;
            _lifestealWindowStartTime = -10f;
            _lifestealDisplayBuffer = 0;
            _lastLifestealFeedbackTime = -10f;
            _slothAuraTimer = 0f;

            Level = 1;
            CurrentExp = 0f;
            ExpToNextLevel = CalculateExpToNextLevel(Level);

            RecalculateStats();
            CurrentHealth = MaxHealth;
            RefreshHeroRuntimeFlags();

            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
            GameEvents.RaisePlayerExpChanged(CurrentExp, ExpToNextLevel, Level);
            GameEvents.RaiseRareCoresChanged();
            GameEvents.RaiseLoadoutChanged();
        }

        public void SetHero(SinHeroType hero)
        {
            float hpRatio = MaxHealth > 0f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 1f;
            ActiveHero = hero;
            RecalculateStats();

            if (CurrentHealth <= 0f && hpRatio <= 0f)
            {
                CurrentHealth = MaxHealth;
            }
            else
            {
                CurrentHealth = Mathf.Clamp(Mathf.Round(MaxHealth * hpRatio), 1f, MaxHealth);
            }

            RefreshHeroRuntimeFlags();
            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
            GameEvents.RaiseLoadoutChanged();
        }

        public int GetRelicLevel(RelicType relic)
        {
            int lv;
            if (_relicLevels.TryGetValue(relic, out lv))
            {
                return lv;
            }
            return 0;
        }

        public void UpgradeRelic(RelicType relic)
        {
            int current = GetRelicLevel(relic);
            if (current >= MaxRelicLevel)
            {
                return;
            }

            int next = current + 1;
            _relicLevels[relic] = next;
            RecalculateStats();

            if (relic == RelicType.VampiricChalice)
            {
                CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + 25f);
                GameEvents.RaisePlayerHealed(25);
                GameEvents.RaiseSpawnVfx(VfxType.HealBurst, transform.position + Vector3.up * 0.6f, Quaternion.identity, 1f);
                GameEvents.RaiseSpawnFloatingText(transform.position + Vector3.up * 2.1f, "+25 HP", MaterialPalette.HealGreenColor, false);
            }

            RefreshHeroRuntimeFlags();
            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
            GameEvents.RaiseLoadoutChanged();
        }

        public int GetRareCoreCount(RareCoreType core)
        {
            int count;
            if (_rareCoreCounts.TryGetValue(core, out count))
            {
                return count;
            }
            return 0;
        }

        public void AddRareCore(RareCoreType core)
        {
            int current = GetRareCoreCount(core);
            _rareCoreCounts[core] = current + 1;

            RecalculateStats();

            if (core == RareCoreType.TitanAegis)
            {
                CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + 45f);
                GameEvents.RaisePlayerHealed(45);
                GameEvents.RaiseSpawnVfx(VfxType.HealBurst, transform.position + Vector3.up * 0.6f, Quaternion.identity, 1.1f);
                GameEvents.RaiseSpawnFloatingText(transform.position + Vector3.up * 2.15f, "+45 HP", MaterialPalette.HealGreenColor, false);
            }
            else if (core == RareCoreType.VampiricFang)
            {
                CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + 15f);
                GameEvents.RaisePlayerHealed(15);
                GameEvents.RaiseSpawnVfx(VfxType.HealBurst, transform.position + Vector3.up * 0.6f, Quaternion.identity, 0.9f);
                GameEvents.RaiseSpawnFloatingText(transform.position + Vector3.up * 2.15f, "+15 HP", MaterialPalette.HealGreenColor, false);
            }

            RefreshHeroRuntimeFlags();
            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
            GameEvents.RaiseRareCoresChanged();
            GameEvents.RaiseLoadoutChanged();
        }

        public void ApplyShrineBuff(int shrineBuffId)
        {
            switch (shrineBuffId)
            {
                case 0:
                    _shrineDamageBonus += 0.22f;
                    RecalculateStats();
                    GameEvents.RaiseSpawnFloatingText(transform.position + Vector3.up * 2.2f, "+22% DMG", MaterialPalette.BrimstoneOrangeColor, true);
                    break;

                case 1:
                    _shrineCooldownReduction += 0.14f;
                    _shrineAreaBonus += 0.15f;
                    RecalculateStats();
                    GameEvents.RaiseSpawnFloatingText(transform.position + Vector3.up * 2.2f, "-14% CDR +15% AOE", MaterialPalette.SoulCyanColor, true);
                    break;

                case 2:
                    _shrineMaxHpBonus += 45f;
                    RecalculateStats();
                    Heal(MaxHealth * 0.50f);
                    break;

                case 3:
                    _shrineMoveSpeedBonus += 0.18f;
                    _shrineCritChanceBonus += 0.10f;
                    RecalculateStats();
                    GameEvents.RaiseSpawnFloatingText(transform.position + Vector3.up * 2.2f, "+18% SPD +10% CRIT", MaterialPalette.HolyGoldColor, true);
                    break;

                case 4:
                    _shrineBonusProjectiles += 1;
                    RecalculateStats();
                    GameEvents.RaiseSpawnFloatingText(transform.position + Vector3.up * 2.2f, "+1 PROJECTILE!", MaterialPalette.AbyssVioletColor, true);
                    break;

                case 5:
                    _shrineSilverBonus += 0.35f;
                    _shrineExpBonus += 0.25f;
                    RecalculateStats();
                    GameEvents.RaiseSpawnFloatingText(transform.position + Vector3.up * 2.2f, "+35% SILVER +25% EXP", MaterialPalette.AntiqueGoldColor, true);
                    break;

                default:
                    _shrineDamageBonus += 0.15f;
                    RecalculateStats();
                    break;
            }

            RefreshHeroRuntimeFlags();
            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
            GameEvents.RaiseLoadoutChanged();
        }

        public void ApplyEmergencyElixir()
        {
            _emergencyDamageBonus += 0.08f;
            RecalculateStats();
            Heal(MaxHealth * 0.40f);
            RefreshHeroRuntimeFlags();
            GameEvents.RaiseLoadoutChanged();
        }

        public void TakeDamage(float rawAmount)
        {
            if (rawAmount <= 0f || CurrentHealth <= 0f)
            {
                return;
            }

            float mitigated = rawAmount * (1f - Mathf.Clamp01(DamageReduction));
            int damageInt = Mathf.Max(1, Mathf.RoundToInt(mitigated));
            CurrentHealth = Mathf.Max(0f, CurrentHealth - damageInt);
            RefreshHeroRuntimeFlags();

            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
            GameEvents.RaisePlayerDamaged(damageInt);

            if (CurrentHealth <= 0f)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.TriggerGameOver();
                }
            }
        }

        public void Heal(float amount)
        {
            if (amount <= 0f || CurrentHealth <= 0f)
            {
                return;
            }

            float before = CurrentHealth;
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            int actualHealed = Mathf.RoundToInt(CurrentHealth - before);
            RefreshHeroRuntimeFlags();

            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);

            if (actualHealed > 0)
            {
                GameEvents.RaisePlayerHealed(actualHealed);
                GameEvents.RaiseSpawnVfx(VfxType.HealBurst, transform.position + Vector3.up * 0.6f, Quaternion.identity, 0.9f);
                GameEvents.RaiseSpawnFloatingText(
                    transform.position + Vector3.up * 2.15f,
                    "+" + actualHealed,
                    MaterialPalette.HealGreenColor,
                    false
                );
            }
        }

        public void NotifyDamageDealt(float damage)
        {
            if (damage <= 0f || LifestealRatio <= 0f || CurrentHealth <= 0f || CurrentHealth >= MaxHealth)
            {
                return;
            }

            float now = Time.time;
            if (now - _lifestealWindowStartTime >= 1.0f)
            {
                _lifestealWindowStartTime = now;
                _lifestealHealedInWindow = 0f;
            }

            // Cap lifesteal cleanly at 6 HP/sec base (+2 per Vampiric Fang stack, max 12 HP/sec)
            float maxHealPerSec = Mathf.Min(12f, 6f + 2f * GetRareCoreCount(RareCoreType.VampiricFang));
            float remainingCap = maxHealPerSec - _lifestealHealedInWindow;
            if (remainingCap <= 0f)
            {
                return;
            }

            _lifestealPool += damage * LifestealRatio;
            if (_lifestealPool >= 1f)
            {
                int wholeHeal = Mathf.FloorToInt(_lifestealPool);
                int allowedHeal = Mathf.Min(wholeHeal, Mathf.FloorToInt(remainingCap + 0.001f));
                if (allowedHeal > 0)
                {
                    _lifestealPool -= allowedHeal;
                    _lifestealHealedInWindow += allowedHeal;

                    float before = CurrentHealth;
                    CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + allowedHeal);
                    int actualHealed = Mathf.RoundToInt(CurrentHealth - before);
                    RefreshHeroRuntimeFlags();

                    if (actualHealed > 0)
                    {
                        GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
                        GameEvents.RaisePlayerHealed(actualHealed);
                        _lifestealDisplayBuffer += actualHealed;

                        if (now - _lastLifestealFeedbackTime >= 0.80f || CurrentHealth >= MaxHealth)
                        {
                            _lastLifestealFeedbackTime = now;
                            Color healTint = ActiveHero == SinHeroType.Lust
                                ? SinHeroData.GetConfig(SinHeroType.Lust).AccentColor
                                : MaterialPalette.HealGreenColor;
                            GameEvents.RaiseSpawnVfx(VfxType.HealBurst, transform.position + Vector3.up * 0.55f, Quaternion.identity, 0.65f);
                            GameEvents.RaiseSpawnFloatingText(
                                transform.position + Vector3.up * 2.1f,
                                "+" + _lifestealDisplayBuffer,
                                healTint,
                                false
                            );
                            _lifestealDisplayBuffer = 0;
                        }
                    }
                }
                else
                {
                    _lifestealPool = Mathf.Min(_lifestealPool, 2f);
                }
            }
        }

        public void NotifyEnemyKilled(bool isEliteOrBoss)
        {
            if (CurrentHealth <= 0f)
            {
                return;
            }

            // Gluttony ("ENDLESS FEAST"): Every 15 kills permanently grants +4 Max HP & heals 6 HP
            if (ActiveHero == SinHeroType.Gluttony)
            {
                _gluttonyKillCounter++;
                if (_gluttonyKillCounter >= 15)
                {
                    _gluttonyKillCounter -= 15;
                    _gluttonyBonusMaxHp += 4f;
                    RecalculateStats();

                    float before = CurrentHealth;
                    CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + 6f);
                    int actualHealed = Mathf.RoundToInt(CurrentHealth - before);

                    GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
                    if (actualHealed > 0)
                    {
                        GameEvents.RaisePlayerHealed(actualHealed);
                    }

                    SinHeroConfig gluttonyCfg = SinHeroData.GetConfig(SinHeroType.Gluttony);
                    GameEvents.RaiseSpawnVfx(VfxType.HealBurst, transform.position + Vector3.up * 0.65f, Quaternion.identity, 0.95f);
                    GameEvents.RaiseSpawnFloatingText(
                        transform.position + Vector3.up * 2.25f,
                        "FEAST +4 MAX HP!",
                        gluttonyCfg.PrimaryColor,
                        true
                    );
                    GameEvents.RaiseLoadoutChanged();
                }
            }

            // Envy ("MIMIC COVET"): 2x EXP from slain Elites & Bosses
            if (isEliteOrBoss && ActiveHero == SinHeroType.Envy)
            {
                float bonusExp = Mathf.Round(24f + Level * 4.0f);
                SinHeroConfig envyCfg = SinHeroData.GetConfig(SinHeroType.Envy);
                GameEvents.RaiseSpawnFloatingText(
                    transform.position + Vector3.up * 2.3f,
                    "COVET +2X EXP!",
                    envyCfg.AccentColor,
                    true
                );
                AddExp(bonusExp);
            }

            // Refresh Pride/Wrath runtime status flags
            RefreshHeroRuntimeFlags();
        }

        public float GetDynamicDamageMultiplier()
        {
            float wrathBonus = 1f;
            if (ActiveHero == SinHeroType.Wrath && MaxHealth > 0f)
            {
                float hpRatio = Mathf.Clamp01(CurrentHealth / MaxHealth);
                wrathBonus = 1f + 0.60f * (1f - hpRatio);
            }

            float greedBonus = 1f;
            if (ActiveHero == SinHeroType.Greed)
            {
                int runSilver = GameManager.Instance != null ? GameManager.Instance.RunSilverEarned : 0;
                greedBonus = 1f + Mathf.Min(0.45f, Mathf.Max(0, runSilver) * 0.0025f);
            }

            return DamageMultiplier * wrathBonus * greedBonus;
        }

        public void AddExp(float rawExp)
        {
            if (rawExp <= 0f || CurrentHealth <= 0f)
            {
                return;
            }

            CurrentExp += rawExp * ExpMultiplier;

            while (CurrentExp >= ExpToNextLevel)
            {
                CurrentExp -= ExpToNextLevel;
                Level++;
                ExpToNextLevel = CalculateExpToNextLevel(Level);
                _pendingLevels.Enqueue(Level);
            }

            GameEvents.RaisePlayerExpChanged(CurrentExp, ExpToNextLevel, Level);

            if (GameManager.Instance != null && GameManager.Instance.IsPlaying && HasPendingLevelUps)
            {
                int nextLevel = ConsumeNextPendingLevel();
                List<UpgradeOption> options = UpgradeSystem.Instance != null
                    ? UpgradeSystem.Instance.RollUpgradeOptions(3)
                    : new List<UpgradeOption>();
                GameManager.Instance.EnterLevelUpState(nextLevel, options);
            }
        }

        public int ConsumeNextPendingLevel()
        {
            if (_pendingLevels.Count > 0)
            {
                return _pendingLevels.Dequeue();
            }
            return Level;
        }

        public void OnEnemyKilledLeechCheck()
        {
            if (KillLeechChance <= 0f || CurrentHealth <= 0f || CurrentHealth >= MaxHealth)
            {
                return;
            }

            if (Random.value < KillLeechChance)
            {
                Heal(2f);
            }
        }

        private void Update()
        {
            // Sloth ("NUMBING AURA"): Continuous 6.5m chilling aura slowing nearby foes by 28%
            if (SlothSlowAuraRadius <= 0f || CurrentHealth <= 0f)
            {
                return;
            }

            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                return;
            }

            _slothAuraTimer -= Time.deltaTime;
            if (_slothAuraTimer > 0f)
            {
                return;
            }

            _slothAuraTimer = 0.25f;
            if (WaveDirector.Instance == null)
            {
                return;
            }

            List<EnemyController> nearby = WaveDirector.Instance.FindEnemiesInRadius(transform.position, SlothSlowAuraRadius);
            for (int i = 0; i < nearby.Count; i++)
            {
                EnemyController enemy = nearby[i];
                if (enemy != null && !enemy.IsDead)
                {
                    enemy.ApplySlow(0.28f, 0.45f);
                }
            }
        }

        private void RecalculateStats()
        {
            SinHeroConfig hero = SinHeroData.GetConfig(ActiveHero);

            int vampiricLv = GetRelicLevel(RelicType.VampiricChalice);
            int shadowBootsLv = GetRelicLevel(RelicType.ShadowBoots);
            int executionerLv = GetRelicLevel(RelicType.ExecutionerSeal);
            int hourglassLv = GetRelicLevel(RelicType.HourglassOfAsh);
            int soulMagnetLv = GetRelicLevel(RelicType.SoulMagnet);

            int heartStacks = GetRareCoreCount(RareCoreType.ExecutionersHeart);
            int fangStacks = GetRareCoreCount(RareCoreType.VampiricFang);
            int crownStacks = GetRareCoreCount(RareCoreType.GildedCrown);
            int tempestStacks = GetRareCoreCount(RareCoreType.TempestCatalyst);
            int aegisStacks = GetRareCoreCount(RareCoreType.TitanAegis);
            int sparkStacks = GetRareCoreCount(RareCoreType.PhantomSpark);
            int prismStacks = GetRareCoreCount(RareCoreType.TwinEchoPrism);

            MaxHealth = hero.BaseMaxHealth
                + 25f * vampiricLv
                + 15f * fangStacks
                + 45f * aegisStacks
                + _shrineMaxHpBonus
                + _gluttonyBonusMaxHp;

            MoveSpeed = Mathf.Min(
                14.5f,
                hero.BaseMoveSpeed * (1f + 0.10f * shadowBootsLv + 0.14f * sparkStacks + _shrineMoveSpeedBonus)
            );

            float rawDashCd = (hero.BaseDashCooldown - 0.28f * shadowBootsLv) * Mathf.Pow(0.85f, sparkStacks);
            DashCooldown = Mathf.Max(0.75f, rawDashCd);

            DamageMultiplier = hero.BaseDamageMult
                + 0.18f * executionerLv
                + 0.12f * prismStacks
                + _shrineDamageBonus
                + _emergencyDamageBonus;

            CooldownMultiplier = Mathf.Max(
                0.35f,
                hero.BaseCooldownMult - 0.09f * hourglassLv - 0.10f * tempestStacks - _shrineCooldownReduction
            );

            PickupRadius = hero.BasePickupRadius + 1.1f * soulMagnetLv + 1.4f * sparkStacks;
            ExpMultiplier = 1.0f + 0.14f * soulMagnetLv + 0.20f * crownStacks + _shrineExpBonus;
            KillLeechChance = 0.04f * vampiricLv;

            CritChance = Mathf.Clamp(hero.BaseCritChance + 0.15f * heartStacks + _shrineCritChanceBonus, 0f, 0.95f);
            CritDamageMultiplier = 1.75f + 0.40f * heartStacks;
            AreaMultiplier = Mathf.Min(2.75f, hero.BaseAreaMult + 0.22f * tempestStacks + _shrineAreaBonus);
            SilverMultiplier = hero.BaseSilverMult + 0.35f * crownStacks + _shrineSilverBonus;
            LifestealRatio = Mathf.Min(0.30f, hero.BaseLifesteal + 0.04f * fangStacks);
            DamageReduction = Mathf.Clamp(0.12f * aegisStacks, 0f, 0.65f);
            BonusProjectiles = hero.BonusProjectiles + prismStacks + _shrineBonusProjectiles;
            SlothSlowAuraRadius = ActiveHero == SinHeroType.Sloth ? 6.5f : 0f;

            RefreshHeroRuntimeFlags();
        }

        private void RefreshHeroRuntimeFlags()
        {
            HasFullHpKnockbackImmunity = ActiveHero == SinHeroType.Pride
                && MaxHealth > 0f
                && (CurrentHealth / MaxHealth) >= 0.85f;
        }

        private static float CalculateExpToNextLevel(int level)
        {
            int delta = Mathf.Max(0, level - 1);
            return Mathf.Round(15f + delta * 11f + Mathf.Pow(delta, 1.28f) * 3.2f);
        }

        public static string GetRelicDisplayName(RelicType relic)
        {
            switch (relic)
            {
                case RelicType.VampiricChalice: return "Vampiric Chalice";
                case RelicType.ShadowBoots:     return "Shadow Boots";
                case RelicType.ExecutionerSeal: return "Executioner's Seal";
                case RelicType.HourglassOfAsh:  return "Hourglass of Ash";
                case RelicType.SoulMagnet:      return "Soul Magnet";
                default:                        return relic.ToString();
            }
        }

        public static string GetRelicShortTag(RelicType relic)
        {
            switch (relic)
            {
                case RelicType.VampiricChalice: return "VMP";
                case RelicType.ShadowBoots:     return "BTS";
                case RelicType.ExecutionerSeal: return "SEL";
                case RelicType.HourglassOfAsh:  return "HRG";
                case RelicType.SoulMagnet:      return "MAG";
                default:                        return "RLC";
            }
        }

        public static string GetRelicUpgradeDescription(RelicType relic, int nextLevel)
        {
            int lv = Mathf.Clamp(nextLevel, 1, MaxRelicLevel);
            switch (relic)
            {
                case RelicType.VampiricChalice:
                    return "+25 Max HP (heals 25 HP now) & +4% life-leech chance on kill (Total: +"
                        + (25 * lv) + " HP, " + (4 * lv) + "% leech).";
                case RelicType.ShadowBoots:
                    float newCd = Mathf.Max(1.2f, 2.6f - 0.28f * lv);
                    return "+10% Move Speed & -0.28s Dash cooldown (Total: +"
                        + (10 * lv) + "% SPD, " + newCd.ToString("0.00") + "s Dash).";
                case RelicType.ExecutionerSeal:
                    return "+18% Damage to all Gothic weapons (Total: +" + (18 * lv) + "% DMG).";
                case RelicType.HourglassOfAsh:
                    return "-9% Cooldown on all weapons (Total: -" + (9 * lv) + "% CDR).";
                case RelicType.SoulMagnet:
                    float newRadius = 3.2f + 1.1f * lv;
                    return "+1.1m Soul Shard pickup radius & +14% EXP gain (Total: "
                        + newRadius.ToString("0.0") + "m, +" + (14 * lv) + "% EXP).";
                default:
                    return "Empowers the Sin Champion.";
            }
        }

        public static Color GetRelicColor(RelicType relic)
        {
            switch (relic)
            {
                case RelicType.VampiricChalice: return MaterialPalette.BloodGlowColor;
                case RelicType.ShadowBoots:     return MaterialPalette.SoulCyanColor;
                case RelicType.ExecutionerSeal: return MaterialPalette.BrimstoneOrangeColor;
                case RelicType.HourglassOfAsh:  return MaterialPalette.HolyGoldColor;
                case RelicType.SoulMagnet:      return MaterialPalette.AbyssVioletColor;
                default:                        return MaterialPalette.AntiqueGoldColor;
            }
        }
    }
}
