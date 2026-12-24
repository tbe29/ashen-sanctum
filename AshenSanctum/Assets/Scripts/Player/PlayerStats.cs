using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class PlayerStats : MonoBehaviour
    {
        public const int MaxRelicLevel = 5;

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

        public int Level { get; private set; }
        public float CurrentExp { get; private set; }
        public float ExpToNextLevel { get; private set; }
        public bool HasPendingLevelUps => _pendingLevels.Count > 0;
        public IReadOnlyDictionary<RelicType, int> RelicLevels => _relicLevels;

        private readonly Dictionary<RelicType, int> _relicLevels = new Dictionary<RelicType, int>();
        private readonly Queue<int> _pendingLevels = new Queue<int>();
        private float _emergencyDamageBonus;

        public void ResetForNewRun()
        {
            _relicLevels.Clear();
            _pendingLevels.Clear();
            _emergencyDamageBonus = 0f;

            Level = 1;
            CurrentExp = 0f;
            ExpToNextLevel = CalculateExpToNextLevel(Level);

            RecalculateStats();
            CurrentHealth = MaxHealth;

            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
            GameEvents.RaisePlayerExpChanged(CurrentExp, ExpToNextLevel, Level);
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

            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
            GameEvents.RaiseLoadoutChanged();
        }

        public void ApplyEmergencyElixir()
        {
            _emergencyDamageBonus += 0.08f;
            RecalculateStats();
            Heal(MaxHealth * 0.40f);
            GameEvents.RaiseLoadoutChanged();
        }

        public void TakeDamage(float rawAmount)
        {
            if (rawAmount <= 0f || CurrentHealth <= 0f)
            {
                return;
            }

            int damageInt = Mathf.Max(1, Mathf.RoundToInt(rawAmount));
            CurrentHealth = Mathf.Max(0f, CurrentHealth - damageInt);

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

            if (GameManager.Instance != null && GameManager.Instance.IsPlaying && !GameManager.Instance.IsBossDefeated && HasPendingLevelUps)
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

        private void RecalculateStats()
        {
            int vampiricLv = GetRelicLevel(RelicType.VampiricChalice);
            int shadowBootsLv = GetRelicLevel(RelicType.ShadowBoots);
            int executionerLv = GetRelicLevel(RelicType.ExecutionerSeal);
            int hourglassLv = GetRelicLevel(RelicType.HourglassOfAsh);
            int soulMagnetLv = GetRelicLevel(RelicType.SoulMagnet);

            MaxHealth = 100f + 25f * vampiricLv;
            MoveSpeed = 6.5f * (1f + 0.10f * shadowBootsLv);
            DashCooldown = Mathf.Max(1.2f, 2.6f - 0.28f * shadowBootsLv);
            DamageMultiplier = 1.0f + 0.18f * executionerLv + _emergencyDamageBonus;
            CooldownMultiplier = Mathf.Max(0.45f, 1.0f - 0.09f * hourglassLv);
            PickupRadius = 3.2f + 1.1f * soulMagnetLv;
            ExpMultiplier = 1.0f + 0.14f * soulMagnetLv;
            KillLeechChance = 0.04f * vampiricLv;
        }

        private static float CalculateExpToNextLevel(int level)
        {
            int delta = Mathf.Max(0, level - 1);
            return Mathf.Round(15f + delta * 12f + Mathf.Pow(delta, 1.35f) * 4f);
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
                    return "Empowers the Ashen Warden.";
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
