using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public static class MetaProgressionManager
    {
        private const string KeyBankedSilver = "AshenSanctum_BankedSilver";
        private const string KeySelectedHero = "AshenSanctum_SelectedHero";
        private const string KeyUnlockedPrefix = "AshenSanctum_Unlocked_";

        private static readonly HashSet<SinHeroType> _unlockedHeroes = new HashSet<SinHeroType>();
        private static int _bankedSilver;
        private static SinHeroType _selectedHero = SinHeroType.Wrath;
        private static bool _initialized;

        public static int BankedSilver
        {
            get
            {
                EnsureInitialized();
                return _bankedSilver;
            }
        }

        public static SinHeroType SelectedHero
        {
            get
            {
                EnsureInitialized();
                return _selectedHero;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            _unlockedHeroes.Clear();
            _bankedSilver = 0;
            _selectedHero = SinHeroType.Wrath;
            _initialized = false;
        }

        public static void Initialize()
        {
            _unlockedHeroes.Clear();

            _bankedSilver = Mathf.Max(0, PlayerPrefs.GetInt(KeyBankedSilver, 0));

            bool prefsDirty = false;
            SinHeroType[] allHeroes = SinHeroData.AllHeroes;
            for (int i = 0; i < allHeroes.Length; i++)
            {
                SinHeroType hero = allHeroes[i];
                bool alwaysUnlocked = hero == SinHeroType.Wrath || hero == SinHeroType.Greed || GetUnlockCost(hero) <= 0;
                string unlockKey = GetUnlockKey(hero);

                if (alwaysUnlocked)
                {
                    _unlockedHeroes.Add(hero);
                    if (PlayerPrefs.GetInt(unlockKey, 0) != 1)
                    {
                        PlayerPrefs.SetInt(unlockKey, 1);
                        prefsDirty = true;
                    }
                }
                else if (PlayerPrefs.GetInt(unlockKey, 0) == 1)
                {
                    _unlockedHeroes.Add(hero);
                }
            }

            int savedHeroInt = PlayerPrefs.GetInt(KeySelectedHero, (int)SinHeroType.Wrath);
            if (Enum.IsDefined(typeof(SinHeroType), savedHeroInt))
            {
                SinHeroType candidate = (SinHeroType)savedHeroInt;
                _selectedHero = _unlockedHeroes.Contains(candidate) ? candidate : SinHeroType.Wrath;
            }
            else
            {
                _selectedHero = SinHeroType.Wrath;
            }

            if (prefsDirty)
            {
                SavePrefsSafe();
            }

            _initialized = true;
        }

        public static bool IsHeroUnlocked(SinHeroType hero)
        {
            EnsureInitialized();
            if (hero == SinHeroType.Wrath || hero == SinHeroType.Greed)
            {
                return true;
            }
            return _unlockedHeroes.Contains(hero);
        }

        public static bool TryUnlockHero(SinHeroType hero)
        {
            EnsureInitialized();

            if (IsHeroUnlocked(hero))
            {
                return false;
            }

            int cost = GetUnlockCost(hero);
            if (_bankedSilver < cost)
            {
                return false;
            }

            _bankedSilver = Mathf.Max(0, _bankedSilver - cost);
            _unlockedHeroes.Add(hero);
            _selectedHero = hero;

            PlayerPrefs.SetInt(KeyBankedSilver, _bankedSilver);
            PlayerPrefs.SetInt(GetUnlockKey(hero), 1);
            PlayerPrefs.SetInt(KeySelectedHero, (int)hero);
            SavePrefsSafe();

            int runSilver = GameManager.Instance != null ? GameManager.Instance.RunSilverEarned : 0;
            GameEvents.RaiseSilverChanged(_bankedSilver, runSilver);
            GameEvents.RaiseHeroSelected(hero);
            return true;
        }

        public static void SelectHero(SinHeroType hero)
        {
            EnsureInitialized();

            if (!IsHeroUnlocked(hero))
            {
                return;
            }

            _selectedHero = hero;
            PlayerPrefs.SetInt(KeySelectedHero, (int)hero);
            SavePrefsSafe();

            GameEvents.RaiseHeroSelected(hero);
        }

        public static void AddBankedSilver(int amount)
        {
            EnsureInitialized();

            if (amount <= 0)
            {
                return;
            }

            _bankedSilver += amount;
            PlayerPrefs.SetInt(KeyBankedSilver, _bankedSilver);
            SavePrefsSafe();

            int runSilver = GameManager.Instance != null ? GameManager.Instance.RunSilverEarned : 0;
            GameEvents.RaiseSilverChanged(_bankedSilver, runSilver);
        }

        public static int GetUnlockCost(SinHeroType hero)
        {
            return SinHeroData.GetConfig(hero).UnlockSilverCost;
        }

        private static void EnsureInitialized()
        {
            if (!_initialized)
            {
                Initialize();
            }
        }

        private static string GetUnlockKey(SinHeroType hero)
        {
            return KeyUnlockedPrefix + hero.ToString();
        }

        private static void SavePrefsSafe()
        {
            try
            {
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
                // Keep iOS runtime resilient if persistent storage is transiently unavailable
            }
        }
    }
}
