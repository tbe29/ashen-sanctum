using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class UpgradeSystem : MonoBehaviour
    {
        public static UpgradeSystem Instance { get; private set; }

        public IReadOnlyList<UpgradeOption> CurrentOfferedOptions => _currentOfferedOptions;
        public IReadOnlyList<UpgradeOption> CurrentShrineOptions => _currentShrineOptions;

        private PlayerController _player;
        private WeaponSystem _weaponSystem;
        private readonly List<UpgradeOption> _currentOfferedOptions = new List<UpgradeOption>();
        private readonly List<UpgradeOption> _currentShrineOptions = new List<UpgradeOption>();

        private static readonly WeaponType[] AllWeaponTypes = (WeaponType[])Enum.GetValues(typeof(WeaponType));
        private static readonly RelicType[] AllRelicTypes = (RelicType[])Enum.GetValues(typeof(RelicType));
        private const int ShrineBuffCount = 6;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Initialize(PlayerController player, WeaponSystem weaponSystem)
        {
            _player = player;
            _weaponSystem = weaponSystem;
        }

        public void ResetForNewRun()
        {
            _currentOfferedOptions.Clear();
            _currentShrineOptions.Clear();
        }

        public List<UpgradeOption> RollUpgradeOptions(int count = 3)
        {
            _currentOfferedOptions.Clear();
            int targetCount = Mathf.Max(1, count);

            List<UpgradeOption> weaponCandidates = BuildWeaponCandidates();
            List<UpgradeOption> relicCandidates = BuildRelicCandidates();

            ShuffleList(weaponCandidates);
            ShuffleList(relicCandidates);

            int playerLevel = (_player != null && _player.Stats != null) ? _player.Stats.Level : 2;

            // Surface a ready Lv.5 Max Evolution card first so players feel the power spike promptly!
            int evoIndex = FindEvolutionCandidateIndex(weaponCandidates);
            if (evoIndex >= 0 && _currentOfferedOptions.Count < targetCount)
            {
                _currentOfferedOptions.Add(weaponCandidates[evoIndex]);
                weaponCandidates.RemoveAt(evoIndex);
            }

            // For Levels 2-4, guarantee at least 1 Weapon option so early builds feel weapon-rich
            if (playerLevel <= 4 && _currentOfferedOptions.Count == 0 && weaponCandidates.Count > 0)
            {
                int preferredIndex = FindNewWeaponUnlockIndex(weaponCandidates);
                if (preferredIndex < 0)
                {
                    preferredIndex = 0;
                }

                _currentOfferedOptions.Add(weaponCandidates[preferredIndex]);
                weaponCandidates.RemoveAt(preferredIndex);
            }

            List<UpgradeOption> remainingPool = new List<UpgradeOption>(weaponCandidates.Count + relicCandidates.Count);
            remainingPool.AddRange(weaponCandidates);
            remainingPool.AddRange(relicCandidates);
            ShuffleList(remainingPool);

            for (int i = 0; i < remainingPool.Count && _currentOfferedOptions.Count < targetCount; i++)
            {
                _currentOfferedOptions.Add(remainingPool[i]);
            }

            // Max-out fallback: Sanctum Elixir
            while (_currentOfferedOptions.Count < targetCount)
            {
                _currentOfferedOptions.Add(CreateEmergencyElixirOption());
            }

            // Lightly shuffle final card order so guaranteed picks aren't locked to slot 0
            ShuffleList(_currentOfferedOptions);

            return new List<UpgradeOption>(_currentOfferedOptions);
        }

        public void ApplyOption(int index)
        {
            if (index < 0 || index >= _currentOfferedOptions.Count)
            {
                return;
            }

            UpgradeOption chosen = _currentOfferedOptions[index];

            switch (chosen.Kind)
            {
                case UpgradeKind.Weapon:
                    if (_weaponSystem != null)
                    {
                        _weaponSystem.UpgradeWeapon(chosen.WeaponType);
                    }
                    break;

                case UpgradeKind.Relic:
                    if (_player != null && _player.Stats != null)
                    {
                        _player.Stats.UpgradeRelic(chosen.RelicType);
                    }
                    break;

                case UpgradeKind.EmergencyHeal:
                    if (_player != null && _player.Stats != null)
                    {
                        _player.Stats.ApplyEmergencyElixir();
                    }
                    break;

                case UpgradeKind.RareCore:
                    if (_player != null && _player.Stats != null)
                    {
                        _player.Stats.AddRareCore(chosen.RareCoreType);
                    }
                    break;

                case UpgradeKind.ShrineBuff:
                    if (_player != null && _player.Stats != null)
                    {
                        _player.Stats.ApplyShrineBuff(chosen.ShrineBuffId);
                    }
                    break;
            }

            GameEvents.RaisePlaySfx(SfxType.ButtonClick, 1f);
            GameEvents.RaiseUpgradeApplied(chosen);
        }

        public List<UpgradeOption> RollShrineBuffOptions(int count = 3)
        {
            _currentShrineOptions.Clear();

            List<UpgradeOption> pool = new List<UpgradeOption>(ShrineBuffCount);
            for (int id = 0; id < ShrineBuffCount; id++)
            {
                pool.Add(CreateShrineBuffOption(id));
            }

            ShuffleList(pool);

            int targetCount = Mathf.Clamp(count, 1, pool.Count);
            for (int i = 0; i < targetCount; i++)
            {
                _currentShrineOptions.Add(pool[i]);
            }

            return new List<UpgradeOption>(_currentShrineOptions);
        }

        public void ApplyShrineOption(int index)
        {
            if (index < 0 || index >= _currentShrineOptions.Count)
            {
                return;
            }

            UpgradeOption chosen = _currentShrineOptions[index];
            if (_player != null && _player.Stats != null)
            {
                _player.Stats.ApplyShrineBuff(chosen.ShrineBuffId);
            }

            GameEvents.RaisePlaySfx(SfxType.ButtonClick, 1f);
            GameEvents.RaiseUpgradeApplied(chosen);
        }

        public RareCoreType RollRandomRareCore()
        {
            RareCoreType[] allCores = RareCoreData.AllCores;
            if (allCores == null || allCores.Length == 0)
            {
                return RareCoreType.ExecutionersHeart;
            }

            // Gently favor unowned Rare Cores early while still allowing exciting stacks
            if (_player != null && _player.Stats != null && UnityEngine.Random.value < 0.65f)
            {
                List<RareCoreType> unowned = new List<RareCoreType>(allCores.Length);
                for (int i = 0; i < allCores.Length; i++)
                {
                    if (_player.Stats.GetRareCoreCount(allCores[i]) <= 0)
                    {
                        unowned.Add(allCores[i]);
                    }
                }

                if (unowned.Count > 0)
                {
                    return unowned[UnityEngine.Random.Range(0, unowned.Count)];
                }
            }

            return allCores[UnityEngine.Random.Range(0, allCores.Length)];
        }

        private List<UpgradeOption> BuildWeaponCandidates()
        {
            List<UpgradeOption> list = new List<UpgradeOption>();
            if (_weaponSystem == null)
            {
                return list;
            }

            for (int i = 0; i < AllWeaponTypes.Length; i++)
            {
                WeaponType weapon = AllWeaponTypes[i];
                int curLv = _weaponSystem.GetWeaponLevel(weapon);
                if (curLv >= WeaponData.MaxLevel)
                {
                    continue;
                }

                int nextLv = curLv + 1;
                bool isNew = curLv == 0;
                bool isEvolution = nextLv == WeaponData.MaxLevel;
                string baseName = WeaponData.GetDisplayName(weapon);

                list.Add(new UpgradeOption
                {
                    Kind = UpgradeKind.Weapon,
                    WeaponType = weapon,
                    CurrentLevel = curLv,
                    NextLevel = nextLv,
                    IsNewUnlock = isNew,
                    IsEvolution = isEvolution,
                    Title = isEvolution ? WeaponData.GetEvolvedName(weapon) : baseName,
                    TagLabel = isEvolution ? "MAX EVOLUTION!" : (isNew ? "NEW WEAPON" : ("WEAPON LV." + nextLv)),
                    SubBadge = isEvolution
                        ? (baseName + " LV.5")
                        : (isNew ? "NEW ARSENAL" : ("LV." + curLv + " -> LV." + nextLv)),
                    Description = WeaponData.GetUpgradeDescription(weapon, nextLv),
                    AccentColor = WeaponData.GetAccentColor(weapon)
                });
            }

            return list;
        }

        private List<UpgradeOption> BuildRelicCandidates()
        {
            List<UpgradeOption> list = new List<UpgradeOption>();
            if (_player == null || _player.Stats == null)
            {
                return list;
            }

            PlayerStats stats = _player.Stats;
            for (int i = 0; i < AllRelicTypes.Length; i++)
            {
                RelicType relic = AllRelicTypes[i];
                int curLv = stats.GetRelicLevel(relic);
                if (curLv >= PlayerStats.MaxRelicLevel)
                {
                    continue;
                }

                int nextLv = curLv + 1;
                bool isNew = curLv == 0;

                list.Add(new UpgradeOption
                {
                    Kind = UpgradeKind.Relic,
                    RelicType = relic,
                    CurrentLevel = curLv,
                    NextLevel = nextLv,
                    IsNewUnlock = isNew,
                    IsEvolution = false,
                    Title = PlayerStats.GetRelicDisplayName(relic),
                    TagLabel = isNew ? "NEW RELIC" : ("RELIC LV." + nextLv),
                    SubBadge = isNew ? "PASSIVE RELIC" : ("LV." + curLv + " -> LV." + nextLv),
                    Description = PlayerStats.GetRelicUpgradeDescription(relic, nextLv),
                    AccentColor = PlayerStats.GetRelicColor(relic)
                });
            }

            return list;
        }

        private static UpgradeOption CreateShrineBuffOption(int shrineBuffId)
        {
            switch (shrineBuffId)
            {
                case 0:
                    return new UpgradeOption
                    {
                        Kind = UpgradeKind.ShrineBuff,
                        ShrineBuffId = 0,
                        Title = "Altar of Ruin",
                        TagLabel = "SHRINE BOON",
                        SubBadge = "+22% DAMAGE",
                        Description = "Permanently empowers all Gothic weapons with +22% Damage.",
                        AccentColor = MaterialPalette.BrimstoneOrangeColor
                    };

                case 1:
                    return new UpgradeOption
                    {
                        Kind = UpgradeKind.ShrineBuff,
                        ShrineBuffId = 1,
                        Title = "Altar of Tempest",
                        TagLabel = "SHRINE BOON",
                        SubBadge = "-14% CDR / +15% AOE",
                        Description = "Reduces all weapon cooldowns by 14% and expands attack Area by +15%.",
                        AccentColor = MaterialPalette.SoulCyanColor
                    };

                case 2:
                    return new UpgradeOption
                    {
                        Kind = UpgradeKind.ShrineBuff,
                        ShrineBuffId = 2,
                        Title = "Altar of Vitality",
                        TagLabel = "SHRINE BOON",
                        SubBadge = "+45 MAX HP & HEAL",
                        Description = "Permanently grants +45 Max HP and immediately restores 50% Max HP.",
                        AccentColor = MaterialPalette.HealGreenColor
                    };

                case 3:
                    return new UpgradeOption
                    {
                        Kind = UpgradeKind.ShrineBuff,
                        ShrineBuffId = 3,
                        Title = "Altar of Velocity",
                        TagLabel = "SHRINE BOON",
                        SubBadge = "+18% SPD / +10% CRIT",
                        Description = "Permanently increases Move Speed by +18% and Critical Chance by +10%.",
                        AccentColor = MaterialPalette.HolyGoldColor
                    };

                case 4:
                    return new UpgradeOption
                    {
                        Kind = UpgradeKind.ShrineBuff,
                        ShrineBuffId = 4,
                        Title = "Altar of Echoes",
                        TagLabel = "SHRINE BOON",
                        SubBadge = "+1 PROJECTILE",
                        Description = "Permanently adds +1 extra projectile, strike, chain, or orb to ALL weapons.",
                        AccentColor = MaterialPalette.AbyssVioletColor
                    };

                default:
                    return new UpgradeOption
                    {
                        Kind = UpgradeKind.ShrineBuff,
                        ShrineBuffId = 5,
                        Title = "Altar of Fortune",
                        TagLabel = "SHRINE BOON",
                        SubBadge = "+35% SILVER / +25% EXP",
                        Description = "Permanently boosts Silver gained by +35% and EXP earned by +25%.",
                        AccentColor = new Color(0.961f, 0.773f, 0.259f, 1f)
                    };
            }
        }

        private static UpgradeOption CreateEmergencyElixirOption()
        {
            return new UpgradeOption
            {
                Kind = UpgradeKind.EmergencyHeal,
                CurrentLevel = 0,
                NextLevel = 1,
                IsNewUnlock = false,
                IsEvolution = false,
                Title = "Sanctum Elixir",
                TagLabel = "SANCTUM BLESSING",
                SubBadge = "HEAL 40% + 8% DMG",
                Description = "Restores 40% Max HP immediately and grants a permanent +8% damage boost.",
                AccentColor = MaterialPalette.HealGreenColor
            };
        }

        private static int FindNewWeaponUnlockIndex(List<UpgradeOption> weaponCandidates)
        {
            for (int i = 0; i < weaponCandidates.Count; i++)
            {
                if (weaponCandidates[i].IsNewUnlock)
                {
                    return i;
                }
            }
            return -1;
        }

        private static int FindEvolutionCandidateIndex(List<UpgradeOption> weaponCandidates)
        {
            for (int i = 0; i < weaponCandidates.Count; i++)
            {
                if (weaponCandidates[i].IsEvolution)
                {
                    return i;
                }
            }
            return -1;
        }

        private static void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}
