using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class UpgradeSystem : MonoBehaviour
    {
        public static UpgradeSystem Instance { get; private set; }

        public IReadOnlyList<UpgradeOption> CurrentOfferedOptions => _currentOfferedOptions;

        private PlayerController _player;
        private WeaponSystem _weaponSystem;
        private readonly List<UpgradeOption> _currentOfferedOptions = new List<UpgradeOption>();

        private static readonly WeaponType[] AllWeaponTypes = (WeaponType[])Enum.GetValues(typeof(WeaponType));
        private static readonly RelicType[] AllRelicTypes = (RelicType[])Enum.GetValues(typeof(RelicType));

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

            // For Levels 2-4, guarantee at least 1 Weapon option so early builds feel weapon-rich
            if (playerLevel <= 4 && weaponCandidates.Count > 0)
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

            // Lightly shuffle final card order so guaranteed weapon isn't always locked to slot 0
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
            }

            GameEvents.RaisePlaySfx(SfxType.ButtonClick, 1f);
            GameEvents.RaiseUpgradeApplied(chosen);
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

                list.Add(new UpgradeOption
                {
                    Kind = UpgradeKind.Weapon,
                    WeaponType = weapon,
                    CurrentLevel = curLv,
                    NextLevel = nextLv,
                    IsNewUnlock = isNew,
                    Title = WeaponData.GetDisplayName(weapon),
                    TagLabel = isNew ? "NEW WEAPON" : ("WEAPON LV." + nextLv),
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
                    Title = PlayerStats.GetRelicDisplayName(relic),
                    TagLabel = isNew ? "NEW RELIC" : ("RELIC LV." + nextLv),
                    Description = PlayerStats.GetRelicUpgradeDescription(relic, nextLv),
                    AccentColor = PlayerStats.GetRelicColor(relic)
                });
            }

            return list;
        }

        private static UpgradeOption CreateEmergencyElixirOption()
        {
            return new UpgradeOption
            {
                Kind = UpgradeKind.EmergencyHeal,
                CurrentLevel = 0,
                NextLevel = 1,
                IsNewUnlock = false,
                Title = "Sanctum Elixir",
                TagLabel = "SANCTUM BLESSING",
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
