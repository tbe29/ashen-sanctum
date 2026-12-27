using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    /// <summary>
    /// Studio-grade Dark Orchestral & Multi-Variant Stereo SFX Audio Engine (v0.2.0 Overdrive).
    /// Loads all 31 mastered 44.1 kHz Stereo .wav assets from Resources/Audio/ (3 beat-locked/boss
    /// orchestral stems + 28 multi-variant cathedral-reverb SFX), featuring non-repeating variant
    /// selection, stereo spread, combo pitch escalation, dynamic Wave/Kill-Streak percussion mixing,
    /// Boss Malakor theme crossfading, and cinematic sidechain impact ducking.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        public static ProceduralAudioManager Instance { get; private set; }

        private const int SampleRate = 44100;
        private const int SfxPoolSize = 24;

        private float _masterVolume = 0.90f;
        private float _sfxVolume = 0.95f;
        private float _ambientVolume = 0.68f;

        public float MasterVolume
        {
            get { return _masterVolume; }
            set
            {
                _masterVolume = Mathf.Clamp01(value);
                RefreshSourceVolumes();
            }
        }

        public float SfxVolume
        {
            get { return _sfxVolume; }
            set { _sfxVolume = Mathf.Clamp01(value); }
        }

        public float AmbientVolume
        {
            get { return _ambientVolume; }
            set
            {
                _ambientVolume = Mathf.Clamp01(value);
                RefreshSourceVolumes();
            }
        }

        public bool IsMuted { get; private set; }

        private readonly Dictionary<SfxType, AudioClip[]> _sfxVariants = new Dictionary<SfxType, AudioClip[]>();
        private readonly Dictionary<SfxType, int> _lastVariantIndex = new Dictionary<SfxType, int>();
        private readonly Dictionary<SfxType, float> _lastPlayedTime = new Dictionary<SfxType, float>();

        private AudioSource[] _sfxPool;
        private int _sfxPoolCursor;

        // 3 Dynamic Music Stems
        private AudioClip _sanctumOrchestraClip;
        private AudioClip _combatPercussionClip;
        private AudioClip _bossMalakorClip;

        private AudioSource _sanctumOrchestraSource;
        private AudioSource _combatPercussionSource;
        private AudioSource _bossMusicSource;

        private bool _initialized;
        private bool _bossIntensityTarget;
        private float _bossIntensityBlend;

        private int _currentWave = 1;
        private float _waveCombatTarget = 0.16f;
        private float _currentCombatBlend = 0.16f;
        private float _streakPercussionBoost;

        // Sidechain music ducking on massive thunder / boss slams / fanfares
        private float _musicDuckAmount;
        private float _musicDuckRecoverySpeed = 1.6f;

        private float _expComboPitch = 1.0f;
        private float _lastExpPickupTime = -10f;
        private int _activeStreakCount;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.OnPlaySfx += HandlePlaySfx;
            GameEvents.OnWaveChanged += HandleWaveChanged;
            GameEvents.OnKillStreakUpdated += HandleKillStreakUpdated;
            GameEvents.OnRunStarted += HandleRunStarted;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnPlaySfx -= HandlePlaySfx;
            GameEvents.OnWaveChanged -= HandleWaveChanged;
            GameEvents.OnKillStreakUpdated -= HandleKillStreakUpdated;
            GameEvents.OnRunStarted -= HandleRunStarted;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandlePlaySfx(SfxType type, float volumeScale)
        {
            PlaySfx(type, volumeScale);
        }

        private void HandleWaveChanged(int waveIndex)
        {
            _currentWave = Mathf.Clamp(waveIndex, 1, 5);
            switch (_currentWave)
            {
                case 1: _waveCombatTarget = 0.18f; break;
                case 2: _waveCombatTarget = 0.45f; break;
                case 3: _waveCombatTarget = 0.74f; break;
                case 4: _waveCombatTarget = 0.96f; break;
                default: _waveCombatTarget = 1.00f; break;
            }
        }

        private void HandleKillStreakUpdated(int streakCount, string tierTitle)
        {
            _activeStreakCount = streakCount;
            if (streakCount >= 5)
            {
                float targetBoost = Mathf.Clamp01(streakCount / 40f) * 0.45f;
                if (targetBoost > _streakPercussionBoost)
                {
                    _streakPercussionBoost = targetBoost;
                }
            }
        }

        private void HandleRunStarted()
        {
            _currentWave = 1;
            _waveCombatTarget = 0.18f;
            _streakPercussionBoost = 0f;
            _activeStreakCount = 0;
            _bossIntensityTarget = false;
            _musicDuckAmount = 0f;
            EnsureExplorationStemsPlaying();
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (newState == GameState.Title)
            {
                _currentWave = 1;
                _waveCombatTarget = 0.10f;
                _streakPercussionBoost = 0f;
                _activeStreakCount = 0;
                _bossIntensityTarget = false;
                EnsureExplorationStemsPlaying();
            }
        }

        public void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            EnsureAudioListenerExists();
            LoadAllAudioAssets();

            // Create 24-voice non-blocking Stereo SFX Pool
            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                GameObject child = new GameObject("SFX_Voice_" + i);
                child.transform.SetParent(transform, false);
                AudioSource src = child.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.ignoreListenerPause = true;
                src.priority = 110;
                _sfxPool[i] = src;
            }

            // Stem 1: Main Dark Orchestral & Choir Score
            _sanctumOrchestraSource = CreateMusicStemSource("MusicStem_SanctumOrchestra", _sanctumOrchestraClip, 32);
            // Stem 2: Sample-Locked War Percussion & Spiccato Strings
            _combatPercussionSource = CreateMusicStemSource("MusicStem_CombatPercussion", _combatPercussionClip, 34);
            // Stem 3: Lord Malakor Apocalyptic Boss Theme
            _bossMusicSource = CreateMusicStemSource("MusicStem_BossMalakor", _bossMalakorClip, 28);

            _initialized = true;
            _waveCombatTarget = 0.12f;
            _currentCombatBlend = 0.12f;

            EnsureExplorationStemsPlaying();
            RefreshSourceVolumes();
        }

        private AudioSource CreateMusicStemSource(string objectName, AudioClip clip, int priority)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
            src.priority = priority;
            src.volume = 0f;
            return src;
        }

        private void EnsureExplorationStemsPlaying()
        {
            if (!_initialized) return;

            if (_sanctumOrchestraSource != null && _sanctumOrchestraSource.clip != null && !_sanctumOrchestraSource.isPlaying)
            {
                _sanctumOrchestraSource.Play();
            }

            if (_combatPercussionSource != null && _combatPercussionSource.clip != null && !_combatPercussionSource.isPlaying)
            {
                _combatPercussionSource.Play();
                SyncCombatStemToOrchestra();
            }
        }

        private void SyncCombatStemToOrchestra()
        {
            if (_sanctumOrchestraSource == null || _combatPercussionSource == null) return;
            if (_sanctumOrchestraSource.clip == null || _combatPercussionSource.clip == null) return;
            if (!_sanctumOrchestraSource.isPlaying || !_combatPercussionSource.isPlaying) return;

            int orchSamples = _sanctumOrchestraSource.timeSamples;
            int percTotal = _combatPercussionSource.clip.samples;
            if (percTotal > 0 && orchSamples >= 0 && orchSamples < percTotal)
            {
                int drift = Mathf.Abs(_combatPercussionSource.timeSamples - orchSamples);
                // Re-lock if drift exceeds ~18ms (800 samples at 44.1kHz), accounting for loop wrap
                if (drift > 800 && drift < (percTotal - 800))
                {
                    _combatPercussionSource.timeSamples = orchSamples;
                }
            }
        }

        private void LoadAllAudioAssets()
        {
            // Load 3 Mastered Stereo Music Stems (with fallback synthesizer safety)
            _sanctumOrchestraClip = Resources.Load<AudioClip>("Audio/Music/bgm_sanctum_orchestra");
            if (_sanctumOrchestraClip == null)
            {
                _sanctumOrchestraClip = BuildFallbackTone("Fallback_Orchestra", 4.0f, 146.83f, true);
            }

            _combatPercussionClip = Resources.Load<AudioClip>("Audio/Music/bgm_combat_percussion");
            if (_combatPercussionClip == null)
            {
                _combatPercussionClip = BuildFallbackTone("Fallback_Percussion", 4.0f, 73.42f, true);
            }

            _bossMalakorClip = Resources.Load<AudioClip>("Audio/Music/bgm_boss_malakor");
            if (_bossMalakorClip == null)
            {
                _bossMalakorClip = BuildFallbackTone("Fallback_Boss", 4.0f, 110.0f, true);
            }

            // Load Multi-Variant Stereo SFX Clips
            RegisterSfxVariants(SfxType.Slash, "Audio/SFX/slash_1", "Audio/SFX/slash_2", "Audio/SFX/slash_3");
            RegisterSfxVariants(SfxType.BoltCast, "Audio/SFX/bolt_cast_1", "Audio/SFX/bolt_cast_2");
            RegisterSfxVariants(SfxType.Lightning, "Audio/SFX/lightning_1", "Audio/SFX/lightning_2");
            RegisterSfxVariants(SfxType.FirePool, "Audio/SFX/fire_pool_1", "Audio/SFX/fire_pool_2");
            RegisterSfxVariants(SfxType.Hit, "Audio/SFX/hit_1", "Audio/SFX/hit_2", "Audio/SFX/hit_3");
            RegisterSfxVariants(SfxType.CritHit, "Audio/SFX/crit_hit");
            RegisterSfxVariants(SfxType.EnemyDeath, "Audio/SFX/enemy_death_1", "Audio/SFX/enemy_death_2", "Audio/SFX/enemy_death_3");
            RegisterSfxVariants(SfxType.PlayerHurt, "Audio/SFX/player_hurt");
            RegisterSfxVariants(SfxType.Dash, "Audio/SFX/dash");
            RegisterSfxVariants(SfxType.ExpPickup, "Audio/SFX/exp_pickup_1", "Audio/SFX/exp_pickup_2");
            RegisterSfxVariants(SfxType.LevelUp, "Audio/SFX/level_up");
            RegisterSfxVariants(SfxType.WaveThunder, "Audio/SFX/wave_thunder");
            RegisterSfxVariants(SfxType.KillStreak, "Audio/SFX/kill_streak");
            RegisterSfxVariants(SfxType.BossSpawn, "Audio/SFX/boss_spawn");
            RegisterSfxVariants(SfxType.BossSlam, "Audio/SFX/boss_slam");
            RegisterSfxVariants(SfxType.ButtonClick, "Audio/SFX/button_click");
            RegisterSfxVariants(SfxType.Victory, "Audio/SFX/victory");
            RegisterSfxVariants(SfxType.GameOver, "Audio/SFX/game_over");

            // v0.3.0 Megabonk Chests, Shrines, Stage Portals & Lv 5 Evolutions
            RegisterSfxVariants(SfxType.ChestOpen, "Audio/SFX/level_up");
            RegisterSfxVariants(SfxType.ShrineCharge, "Audio/SFX/exp_pickup_2", "Audio/SFX/kill_streak");
            RegisterSfxVariants(SfxType.PortalOpen, "Audio/SFX/wave_thunder");
            RegisterSfxVariants(SfxType.WeaponEvolve, "Audio/SFX/victory");
        }

        private void RegisterSfxVariants(SfxType type, params string[] resourcePaths)
        {
            List<AudioClip> loaded = new List<AudioClip>(resourcePaths.Length);
            for (int i = 0; i < resourcePaths.Length; i++)
            {
                AudioClip clip = Resources.Load<AudioClip>(resourcePaths[i]);
                if (clip != null)
                {
                    loaded.Add(clip);
                }
            }

            if (loaded.Count == 0)
            {
                loaded.Add(BuildFallbackTone("Fallback_" + type, 0.18f, 260f, false));
            }

            _sfxVariants[type] = loaded.ToArray();
            _lastVariantIndex[type] = -1;
        }

        public void PlaySfx(SfxType type, float volumeScale = 1f)
        {
            if (!_initialized)
            {
                Initialize();
            }

            if (IsMuted || _masterVolume <= 0.001f || _sfxVolume <= 0.001f)
            {
                return;
            }

            AudioClip[] variants;
            if (!_sfxVariants.TryGetValue(type, out variants) || variants == null || variants.Length == 0)
            {
                return;
            }

            float now = Time.unscaledTime;
            float minInterval = GetMinInterval(type);
            float prevTime;
            if (minInterval > 0f && _lastPlayedTime.TryGetValue(type, out prevTime))
            {
                if ((now - prevTime) < minInterval)
                {
                    return;
                }
            }
            _lastPlayedTime[type] = now;

            AudioClip clip = PickNonRepeatingVariant(type, variants);
            if (clip == null)
            {
                return;
            }

            AudioSource src = AcquireSfxSource(IsHighPrioritySfx(type));
            if (src == null)
            {
                return;
            }

            float pitch = 1.0f;
            float stereoPan = 0f;

            if (type == SfxType.ExpPickup)
            {
                if ((now - _lastExpPickupTime) <= 0.72f)
                {
                    _expComboPitch = Mathf.Min(1.52f, _expComboPitch + 0.042f);
                }
                else
                {
                    _expComboPitch = 1.0f;
                }
                _lastExpPickupTime = now;
                pitch = _expComboPitch + UnityEngine.Random.Range(-0.02f, 0.02f);
                stereoPan = UnityEngine.Random.Range(-0.14f, 0.14f);
            }
            else if (type == SfxType.KillStreak)
            {
                float streakLift = Mathf.Clamp((_activeStreakCount - 10) / 100f, 0f, 0.22f);
                pitch = 1.0f + streakLift;
            }
            else if (type == SfxType.ChestOpen)
            {
                pitch = 1.18f;
            }
            else if (type == SfxType.ShrineCharge)
            {
                pitch = 0.92f;
            }
            else if (type == SfxType.PortalOpen)
            {
                pitch = 1.12f;
            }
            else if (type == SfxType.WeaponEvolve)
            {
                pitch = 1.10f;
            }
            else if (ShouldApplyPitchJitter(type))
            {
                pitch = 1.0f + UnityEngine.Random.Range(-0.07f, 0.07f);
                stereoPan = UnityEngine.Random.Range(-0.20f, 0.20f);
            }

            // Trigger cinematic sidechain music ducking on massive dramatic events
            TriggerDuckingForSfx(type);

            float typeBoost = GetPerTypeGainMultiplier(type);
            float vol = Mathf.Clamp01(_masterVolume * _sfxVolume * typeBoost * Mathf.Clamp(volumeScale, 0f, 1.6f));

            src.Stop();
            src.clip = clip;
            src.pitch = pitch;
            src.panStereo = stereoPan;
            src.volume = vol;
            src.priority = IsHighPrioritySfx(type) ? 64 : 128;
            src.mute = IsMuted;
            src.Play();
        }

        private AudioClip PickNonRepeatingVariant(SfxType type, AudioClip[] variants)
        {
            if (variants.Length == 1)
            {
                return variants[0];
            }

            int lastIdx;
            if (!_lastVariantIndex.TryGetValue(type, out lastIdx))
            {
                lastIdx = -1;
            }

            int picked = UnityEngine.Random.Range(0, variants.Length);
            if (picked == lastIdx)
            {
                picked = (picked + 1 + UnityEngine.Random.Range(0, variants.Length - 1)) % variants.Length;
            }

            _lastVariantIndex[type] = picked;
            return variants[picked];
        }

        private void TriggerDuckingForSfx(SfxType type)
        {
            switch (type)
            {
                case SfxType.BossSpawn:
                    ApplyDuck(0.55f, 0.85f);
                    break;
                case SfxType.WaveThunder:
                    ApplyDuck(0.42f, 1.15f);
                    break;
                case SfxType.BossSlam:
                    ApplyDuck(0.36f, 1.55f);
                    break;
                case SfxType.LevelUp:
                    ApplyDuck(0.45f, 1.10f);
                    break;
                case SfxType.ChestOpen:
                    ApplyDuck(0.35f, 1.25f);
                    break;
                case SfxType.ShrineCharge:
                    ApplyDuck(0.24f, 1.50f);
                    break;
                case SfxType.PortalOpen:
                    ApplyDuck(0.42f, 1.05f);
                    break;
                case SfxType.WeaponEvolve:
                    ApplyDuck(0.45f, 0.95f);
                    break;
                case SfxType.Victory:
                case SfxType.GameOver:
                    ApplyDuck(0.68f, 0.65f);
                    break;
                case SfxType.Lightning:
                case SfxType.CritHit:
                    ApplyDuck(0.16f, 2.40f);
                    break;
            }
        }

        private void ApplyDuck(float amount, float recoverySpeed)
        {
            if (amount > _musicDuckAmount)
            {
                _musicDuckAmount = amount;
                _musicDuckRecoverySpeed = recoverySpeed;
            }
        }

        public void SetBossMusicIntensity(bool bossActive)
        {
            _bossIntensityTarget = bossActive;
            if (bossActive && _bossMusicSource != null && _bossMusicSource.clip != null && !_bossMusicSource.isPlaying)
            {
                _bossMusicSource.timeSamples = 0;
                _bossMusicSource.Play();
            }
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            RefreshSourceVolumes();
        }

        private void Update()
        {
            if (!_initialized) return;

            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);

            // 1. Crossfade Boss Music vs Exploration + Combat Stems
            float bossTarget = _bossIntensityTarget ? 1f : 0f;
            if (!Mathf.Approximately(_bossIntensityBlend, bossTarget))
            {
                float fadeSpeed = _bossIntensityTarget ? 0.65f : 0.85f;
                _bossIntensityBlend = Mathf.MoveTowards(_bossIntensityBlend, bossTarget, dt * fadeSpeed);

                if (_bossIntensityBlend <= 0.001f && !_bossIntensityTarget && _bossMusicSource != null && _bossMusicSource.isPlaying)
                {
                    _bossMusicSource.Stop();
                }
            }

            // 2. Smoothly blend dynamic War Percussion stem with Wave + Kill-Streak adrenaline
            if (_streakPercussionBoost > 0f)
            {
                _streakPercussionBoost = Mathf.MoveTowards(_streakPercussionBoost, 0f, dt * 0.14f);
            }

            bool isModalPaused = GameManager.Instance != null &&
                                 (GameManager.Instance.CurrentState == GameState.Paused ||
                                  GameManager.Instance.CurrentState == GameState.LevelUp ||
                                  GameManager.Instance.CurrentState == GameState.ShrineChoice ||
                                  GameManager.Instance.CurrentState == GameState.ChestReward ||
                                  GameManager.Instance.CurrentState == GameState.StageClear);

            float desiredCombat = Mathf.Clamp01(_waveCombatTarget + _streakPercussionBoost);
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Title)
            {
                desiredCombat = 0.10f;
            }
            else if (isModalPaused)
            {
                desiredCombat *= 0.45f;
            }

            _currentCombatBlend = Mathf.MoveTowards(_currentCombatBlend, desiredCombat, dt * 0.55f);

            // 3. Recover sidechain ducking
            if (_musicDuckAmount > 0f)
            {
                _musicDuckAmount = Mathf.MoveTowards(_musicDuckAmount, 0f, dt * _musicDuckRecoverySpeed);
            }

            // 4. Keep Stem 1 and Stem 2 sample-accurate beat-locked
            if (_bossIntensityBlend < 0.99f)
            {
                EnsureExplorationStemsPlaying();
                SyncCombatStemToOrchestra();
            }

            RefreshSourceVolumes();
        }

        private void RefreshSourceVolumes()
        {
            float baseMusicVol = IsMuted ? 0f : Mathf.Clamp01(_masterVolume * _ambientVolume);
            float duckFactor = 1f - Mathf.Clamp(_musicDuckAmount, 0f, 0.78f);

            // Lower music slightly inside Level-Up / Pause / Summary modals so UI & chimes shine
            float stateAtten = 1.0f;
            if (GameManager.Instance != null)
            {
                GameState st = GameManager.Instance.CurrentState;
                if (st == GameState.LevelUp ||
                    st == GameState.Paused ||
                    st == GameState.ShrineChoice ||
                    st == GameState.ChestReward ||
                    st == GameState.StageClear)
                {
                    stateAtten = 0.68f;
                }
                else if (st == GameState.Victory || st == GameState.GameOver)
                {
                    stateAtten = 0.32f;
                }
            }

            float effectiveBus = baseMusicVol * duckFactor * stateAtten;
            float explorationFade = 1f - _bossIntensityBlend;

            if (_sanctumOrchestraSource != null)
            {
                _sanctumOrchestraSource.volume = Mathf.Clamp01(effectiveBus * 0.88f * explorationFade);
                _sanctumOrchestraSource.mute = IsMuted;
            }

            if (_combatPercussionSource != null)
            {
                _combatPercussionSource.volume = Mathf.Clamp01(effectiveBus * 0.82f * _currentCombatBlend * explorationFade);
                _combatPercussionSource.mute = IsMuted;
            }

            if (_bossMusicSource != null)
            {
                _bossMusicSource.volume = Mathf.Clamp01(effectiveBus * 1.02f * _bossIntensityBlend);
                _bossMusicSource.mute = IsMuted;
            }

            if (_sfxPool != null)
            {
                for (int i = 0; i < _sfxPool.Length; i++)
                {
                    if (_sfxPool[i] != null)
                    {
                        _sfxPool[i].mute = IsMuted;
                    }
                }
            }
        }

        private AudioSource AcquireSfxSource(bool highPriority)
        {
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                int idx = (_sfxPoolCursor + i) % _sfxPool.Length;
                if (_sfxPool[idx] != null && !_sfxPool[idx].isPlaying)
                {
                    _sfxPoolCursor = (idx + 1) % _sfxPool.Length;
                    return _sfxPool[idx];
                }
            }

            // Prefer stealing a lower-priority voice rather than cutting off Boss/Thunder/LevelUp stingers
            if (highPriority)
            {
                for (int i = 0; i < _sfxPool.Length; i++)
                {
                    int idx = (_sfxPoolCursor + i) % _sfxPool.Length;
                    if (_sfxPool[idx] != null && _sfxPool[idx].priority > 80)
                    {
                        _sfxPoolCursor = (idx + 1) % _sfxPool.Length;
                        return _sfxPool[idx];
                    }
                }
            }

            AudioSource fallback = _sfxPool[_sfxPoolCursor];
            _sfxPoolCursor = (_sfxPoolCursor + 1) % _sfxPool.Length;
            return fallback;
        }

        private static bool IsHighPrioritySfx(SfxType type)
        {
            switch (type)
            {
                case SfxType.LevelUp:
                case SfxType.WaveThunder:
                case SfxType.KillStreak:
                case SfxType.BossSpawn:
                case SfxType.BossSlam:
                case SfxType.Victory:
                case SfxType.GameOver:
                case SfxType.PlayerHurt:
                case SfxType.CritHit:
                case SfxType.ChestOpen:
                case SfxType.ShrineCharge:
                case SfxType.PortalOpen:
                case SfxType.WeaponEvolve:
                    return true;
                default:
                    return false;
            }
        }

        private static float GetPerTypeGainMultiplier(SfxType type)
        {
            switch (type)
            {
                case SfxType.WaveThunder: return 1.15f;
                case SfxType.BossSpawn: return 1.20f;
                case SfxType.BossSlam: return 1.18f;
                case SfxType.CritHit: return 1.08f;
                case SfxType.Lightning: return 1.05f;
                case SfxType.KillStreak: return 1.08f;
                case SfxType.LevelUp: return 1.10f;
                case SfxType.ChestOpen: return 1.12f;
                case SfxType.ShrineCharge: return 1.04f;
                case SfxType.PortalOpen: return 1.16f;
                case SfxType.WeaponEvolve: return 1.22f;
                case SfxType.Hit: return 0.86f;
                case SfxType.ExpPickup: return 0.78f;
                default: return 0.96f;
            }
        }

        private static float GetMinInterval(SfxType type)
        {
            switch (type)
            {
                case SfxType.Hit: return 0.042f;
                case SfxType.CritHit: return 0.055f;
                case SfxType.ExpPickup: return 0.036f;
                case SfxType.EnemyDeath: return 0.048f;
                case SfxType.Slash: return 0.040f;
                case SfxType.BoltCast: return 0.035f;
                case SfxType.Lightning: return 0.055f;
                case SfxType.FirePool: return 0.055f;
                case SfxType.WaveThunder: return 0.350f;
                case SfxType.KillStreak: return 0.250f;
                case SfxType.ChestOpen: return 0.200f;
                case SfxType.ShrineCharge: return 0.150f;
                case SfxType.PortalOpen: return 0.300f;
                case SfxType.WeaponEvolve: return 0.250f;
                default: return 0f;
            }
        }

        private static bool ShouldApplyPitchJitter(SfxType type)
        {
            switch (type)
            {
                case SfxType.LevelUp:
                case SfxType.BossSpawn:
                case SfxType.Victory:
                case SfxType.GameOver:
                case SfxType.KillStreak:
                case SfxType.ChestOpen:
                case SfxType.ShrineCharge:
                case SfxType.PortalOpen:
                case SfxType.WeaponEvolve:
                    return false;
                default:
                    return true;
            }
        }

        private void EnsureAudioListenerExists()
        {
#if UNITY_2023_1_OR_NEWER
            AudioListener existing = FindFirstObjectByType<AudioListener>();
#else
            AudioListener existing = FindObjectOfType<AudioListener>();
#endif
            if (existing == null)
            {
                if (Camera.main != null)
                {
                    Camera.main.gameObject.AddComponent<AudioListener>();
                }
                else
                {
                    gameObject.AddComponent<AudioListener>();
                }
            }
        }

        private static AudioClip BuildFallbackTone(string name, float durationSec, float freqHz, bool seamless)
        {
            int n = Mathf.Max(256, Mathf.RoundToInt(durationSec * SampleRate));
            float[] samples = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = seamless ? 0.35f : Mathf.Exp(-t * 10f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * freqHz * t) * env * 0.5f;
            }
            AudioClip clip = AudioClip.Create(name, n, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
