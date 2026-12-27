using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AshenSanctum
{
    public class GameUIManager : MonoBehaviour
    {
        public static GameUIManager Instance { get; private set; }

        private sealed class LoadoutChipView
        {
            public GameObject Root;
            public Image BorderImage;
            public Image AccentStripe;
            public Text LabelText;
        }

        private sealed class UpgradeCardView
        {
            public GameObject Root;
            public Button Button;
            public Image BorderImage;
            public Image TopStripe;
            public Image CrestOuter;
            public Image TagBg;
            public Text TagText;
            public Text TitleText;
            public Text LevelText;
            public Text DescriptionText;
            public Text HotkeyText;
        }

        private sealed class SummaryRowView
        {
            public Text LabelText;
            public Text ValueText;
        }

        private static readonly WeaponType[] AllWeaponTypes =
        {
            WeaponType.BloodScythe,
            WeaponType.SoulOrbs,
            WeaponType.AbyssalBolts,
            WeaponType.CathedralLightning,
            WeaponType.CursedFlame
        };

        private static readonly RelicType[] AllRelicTypes =
        {
            RelicType.VampiricChalice,
            RelicType.ShadowBoots,
            RelicType.ExecutionerSeal,
            RelicType.HourglassOfAsh,
            RelicType.SoulMagnet
        };

        private Canvas _mainCanvas;
        private bool _isInitialized;
        private bool _isSubscribed;

        // Top-level screen roots
        private GameObject _titlePanel;
        private GameObject _hudPanel;
        private GameObject _levelUpPanel;
        private GameObject _pausePanel;
        private GameObject _summaryPanel;

        // Title controls
        private Text _titleMuteButtonLabel;

        // Gameplay HUD widgets
        private Image _hpBarFill;
        private Image _hpBarBorder;
        private Text _hpValueText;
        private Text _levelNumberText;
        private Image _dashBarFill;
        private Text _dashStatusText;
        private Text _timerText;
        private Text _waveText;
        private Text _killCountText;
        private Text _hudMuteButtonLabel;
        private Image _expBarFill;
        private Text _expBarText;
        private MobileTouchControls _mobileTouchControls;

        // Boss bar widgets
        private GameObject _bossBarRoot;
        private Image _bossHpFill;
        private Text _bossNameText;
        private Text _bossHpValueText;

        // Loadout chips (pre-allocated pools)
        private readonly List<LoadoutChipView> _weaponChips = new List<LoadoutChipView>(5);
        private readonly List<LoadoutChipView> _relicChips = new List<LoadoutChipView>(5);

        // Overlays (Banner + Screen flashes)
        private GameObject _bannerRoot;
        private CanvasGroup _bannerCanvasGroup;
        private Text _bannerText;
        private float _bannerTimer;
        private float _bannerTotalDuration;
        private Image _damageVignette;
        private Image _healVignette;
        private Image _stormFlashOverlay;
        private float _damageFlashAlpha;
        private float _healFlashAlpha;
        private float _stormFlashIntensity;
        private Color _stormFlashColor = new Color(0.72f, 0.82f, 1.0f, 1f);

        // Fiery Kill-Streak Combo Badge
        private GameObject _comboRoot;
        private RectTransform _comboRect;
        private Image _comboBorderImage;
        private Image _comboTopStripe;
        private Image _comboGlowWash;
        private Text _comboCountText;
        private Text _comboTierText;
        private float _comboScale = 1f;
        private int _currentComboStreak;

        // Level-Up modal
        private Text _levelUpHeaderText;
        private readonly UpgradeCardView[] _upgradeCards = new UpgradeCardView[3];
        private int _activeOfferCount;
        private float _levelUpOpenedUnscaledTime;

        // Pause modal
        private Text _pauseStatsLeftText;
        private Text _pauseStatsRightText;
        private Text _pauseMuteButtonLabel;
        private Text _pauseTouchPadButtonLabel;

        // Victory / Game Over modal
        private Image _summaryBoxBorder;
        private Text _summaryTitleText;
        private Text _summarySubtitleText;
        private readonly SummaryRowView[] _summaryRows = new SummaryRowView[6];

        // Runtime animation & cache state
        private float _targetHpFill = 1f;
        private float _targetBossHpFill = 1f;
        private float _targetExpFill;
        private float _currentHpRatio = 1f;
        private int _lastDisplayedWaveIndex = -1;
        private string _lastDisplayedWaveName = string.Empty;
        private bool _lastKnownMuteState;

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
            if (_isInitialized)
            {
                SubscribeEvents();
            }
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }

            GothicUIBuilder.EnsureEventSystem();

            _mainCanvas = GothicUIBuilder.CreateMainCanvas("AshenSanctum_HUD_Canvas", 10);
            _mainCanvas.transform.SetParent(transform, false);

            BuildHudScreen(_mainCanvas.transform);
            BuildTitleScreen(_mainCanvas.transform);
            BuildLevelUpModal(_mainCanvas.transform);
            BuildPauseModal(_mainCanvas.transform);
            BuildSummaryModal(_mainCanvas.transform);

            _isInitialized = true;
            SubscribeEvents();

            _lastKnownMuteState = ProceduralAudioManager.Instance != null && ProceduralAudioManager.Instance.IsMuted;
            RefreshMuteLabels(_lastKnownMuteState);
            RefreshTouchToggleLabel();
            ResetForNewRun();

            GameState initialState = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.Title;
            ApplyGameStateVisibility(initialState);
        }

        public void ResetForNewRun()
        {
            if (!_isInitialized)
            {
                return;
            }

            if (_bossBarRoot != null)
            {
                _bossBarRoot.SetActive(false);
            }

            _bannerTimer = 0f;
            _bannerTotalDuration = 0f;
            if (_bannerRoot != null)
            {
                _bannerRoot.SetActive(false);
            }

            _damageFlashAlpha = 0f;
            _healFlashAlpha = 0f;
            _stormFlashIntensity = 0f;
            SetImageAlpha(_damageVignette, 0f);
            SetImageAlpha(_healVignette, 0f);
            SetImageAlpha(_stormFlashOverlay, 0f);

            _comboScale = 1f;
            _currentComboStreak = 0;
            if (_comboRect != null)
            {
                _comboRect.localScale = Vector3.one;
            }
            if (_comboRoot != null)
            {
                _comboRoot.SetActive(false);
            }

            _targetHpFill = 1f;
            _currentHpRatio = 1f;
            _targetBossHpFill = 1f;
            _targetExpFill = 0f;

            if (_hpBarFill != null) _hpBarFill.fillAmount = 1f;
            if (_hpBarBorder != null) _hpBarBorder.color = GothicUIBuilder.AntiqueGold;
            if (_hpValueText != null) _hpValueText.text = "100 / 100";
            if (_levelNumberText != null) _levelNumberText.text = "1";

            if (_dashBarFill != null)
            {
                _dashBarFill.fillAmount = 1f;
                _dashBarFill.color = GothicUIBuilder.SoulCyan;
            }
            if (_dashStatusText != null)
            {
                _dashStatusText.text = "DASH READY";
                _dashStatusText.color = GothicUIBuilder.ParchmentIvory;
            }

            if (_timerText != null)
            {
                _timerText.text = "00:00 / 05:00";
                _timerText.color = GothicUIBuilder.ParchmentIvory;
            }

            _lastDisplayedWaveIndex = -1;
            _lastDisplayedWaveName = string.Empty;
            if (_waveText != null)
            {
                _waveText.text = "WAVE 1 — THE STIRRING CRYPT";
            }

            if (_killCountText != null)
            {
                _killCountText.text = "SLAIN: 0";
            }

            if (_expBarFill != null)
            {
                _expBarFill.fillAmount = 0f;
            }
            if (_expBarText != null)
            {
                _expBarText.text = "EXP  0 / 15   •   LV. 1";
            }

            if (_mobileTouchControls != null)
            {
                _mobileTouchControls.ResetForNewRun();
            }

            RefreshLoadoutChips();
        }

        private void Update()
        {
            if (!_isInitialized)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;

            // Sync Mute labels whenever AudioManager state flips (including via [M] hotkey)
            bool currentMute = ProceduralAudioManager.Instance != null && ProceduralAudioManager.Instance.IsMuted;
            if (currentMute != _lastKnownMuteState)
            {
                _lastKnownMuteState = currentMute;
                RefreshMuteLabels(currentMute);
            }

            // Smooth fill interpolation for crisp combat readability
            if (_hpBarFill != null)
            {
                _hpBarFill.fillAmount = Mathf.MoveTowards(_hpBarFill.fillAmount, _targetHpFill, dt * 3.5f);
            }
            if (_bossHpFill != null && _bossBarRoot != null && _bossBarRoot.activeSelf)
            {
                _bossHpFill.fillAmount = Mathf.MoveTowards(_bossHpFill.fillAmount, _targetBossHpFill, dt * 2.8f);
            }
            if (_expBarFill != null)
            {
                _expBarFill.fillAmount = Mathf.MoveTowards(_expBarFill.fillAmount, _targetExpFill, dt * 2.5f);
            }

            // Subtle low-HP border pulse
            if (_hpBarBorder != null && _hudPanel != null && _hudPanel.activeSelf)
            {
                if (_currentHpRatio <= 0.30f && _currentHpRatio > 0f)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
                    _hpBarBorder.color = Color.Lerp(GothicUIBuilder.DriedCrimson, GothicUIBuilder.BloodGlow, pulse);
                }
                else
                {
                    _hpBarBorder.color = GothicUIBuilder.AntiqueGold;
                }
            }

            // Damage, Heal & Storm Lightning flash decay
            if (_damageFlashAlpha > 0f)
            {
                _damageFlashAlpha = Mathf.Max(0f, _damageFlashAlpha - dt * 1.85f);
                SetImageAlpha(_damageVignette, _damageFlashAlpha);
            }
            if (_healFlashAlpha > 0f)
            {
                _healFlashAlpha = Mathf.Max(0f, _healFlashAlpha - dt * 1.4f);
                SetImageAlpha(_healVignette, _healFlashAlpha);
            }
            if (_stormFlashIntensity > 0f)
            {
                _stormFlashIntensity = Mathf.Max(0f, _stormFlashIntensity - dt * 2.8f);
                if (_stormFlashOverlay != null)
                {
                    _stormFlashOverlay.color = new Color(
                        _stormFlashColor.r,
                        _stormFlashColor.g,
                        _stormFlashColor.b,
                        0.28f * _stormFlashIntensity);
                }
            }

            // Fiery Kill-Streak Combo punch decay & ember shimmer
            if (_comboRoot != null && _comboRoot.activeSelf && _comboRect != null)
            {
                if (_comboScale > 1.0005f)
                {
                    _comboScale = Mathf.MoveTowards(_comboScale, 1.0f, dt * 1.85f);
                    _comboRect.localScale = new Vector3(_comboScale, _comboScale, 1f);
                }

                if (_comboGlowWash != null)
                {
                    float firePulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8.5f);
                    float baseWash = _currentComboStreak >= 50 ? 0.24f : (_currentComboStreak >= 25 ? 0.18f : 0.12f);
                    SetImageAlpha(_comboGlowWash, baseWash + 0.09f * firePulse);
                }
            }

            // Banner announcement animation
            UpdateBanner(dt);

            // Desktop touch controls preview toggle ([T] while playing)
            if (!Application.isMobilePlatform
                && GameManager.Instance != null
                && GameManager.Instance.CurrentState == GameState.Playing
                && Input.GetKeyDown(KeyCode.T))
            {
                MobileInputBridge.ToggleDesktopTouchPreview();
                RefreshTouchControlsVisibility(true);
            }

            // Level-Up [1] [2] [3] quick-select hotkeys
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.LevelUp)
            {
                if (Time.unscaledTime - _levelUpOpenedUnscaledTime >= 0.12f)
                {
                    if ((Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) && _activeOfferCount >= 1)
                    {
                        GameManager.Instance.SelectUpgradeOption(0);
                    }
                    else if ((Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) && _activeOfferCount >= 2)
                    {
                        GameManager.Instance.SelectUpgradeOption(1);
                    }
                    else if ((Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) && _activeOfferCount >= 3)
                    {
                        GameManager.Instance.SelectUpgradeOption(2);
                    }
                }
            }
        }

        // =====================================================================
        // Event Subscriptions
        // =====================================================================

        private void SubscribeEvents()
        {
            if (_isSubscribed)
            {
                return;
            }

            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnRunStarted += HandleRunStarted;
            GameEvents.OnRunEnded += HandleRunEnded;
            GameEvents.OnPlayerHealthChanged += HandlePlayerHealthChanged;
            GameEvents.OnPlayerExpChanged += HandlePlayerExpChanged;
            GameEvents.OnPlayerDashCooldownChanged += HandlePlayerDashCooldownChanged;
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnPlayerHealed += HandlePlayerHealed;
            GameEvents.OnLevelUpOffered += HandleLevelUpOffered;
            GameEvents.OnKillCountChanged += HandleKillCountChanged;
            GameEvents.OnRunTimerUpdated += HandleRunTimerUpdated;
            GameEvents.OnBossSpawned += HandleBossSpawned;
            GameEvents.OnBossHealthChanged += HandleBossHealthChanged;
            GameEvents.OnBossDefeated += HandleBossDefeated;
            GameEvents.OnBannerAnnouncement += HandleBannerAnnouncement;
            GameEvents.OnLoadoutChanged += HandleLoadoutChanged;
            GameEvents.OnWaveChanged += HandleWaveChanged;
            GameEvents.OnArenaLightningFlash += HandleArenaLightningFlash;
            GameEvents.OnKillStreakUpdated += HandleKillStreakUpdated;

            _isSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_isSubscribed)
            {
                return;
            }

            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnRunStarted -= HandleRunStarted;
            GameEvents.OnRunEnded -= HandleRunEnded;
            GameEvents.OnPlayerHealthChanged -= HandlePlayerHealthChanged;
            GameEvents.OnPlayerExpChanged -= HandlePlayerExpChanged;
            GameEvents.OnPlayerDashCooldownChanged -= HandlePlayerDashCooldownChanged;
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnPlayerHealed -= HandlePlayerHealed;
            GameEvents.OnLevelUpOffered -= HandleLevelUpOffered;
            GameEvents.OnKillCountChanged -= HandleKillCountChanged;
            GameEvents.OnRunTimerUpdated -= HandleRunTimerUpdated;
            GameEvents.OnBossSpawned -= HandleBossSpawned;
            GameEvents.OnBossHealthChanged -= HandleBossHealthChanged;
            GameEvents.OnBossDefeated -= HandleBossDefeated;
            GameEvents.OnBannerAnnouncement -= HandleBannerAnnouncement;
            GameEvents.OnLoadoutChanged -= HandleLoadoutChanged;
            GameEvents.OnWaveChanged -= HandleWaveChanged;
            GameEvents.OnArenaLightningFlash -= HandleArenaLightningFlash;
            GameEvents.OnKillStreakUpdated -= HandleKillStreakUpdated;

            _isSubscribed = false;
        }

        // =====================================================================
        // Event Handlers
        // =====================================================================

        private void HandleGameStateChanged(GameState state)
        {
            ApplyGameStateVisibility(state);

            if (state == GameState.Paused)
            {
                RefreshPauseStats();
                RefreshTouchToggleLabel();
            }
            else if (state == GameState.Playing)
            {
                RefreshLoadoutChips();
            }
        }

        private void HandleRunStarted()
        {
            RefreshLoadoutChips();
            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerStats s = PlayerController.Instance.Stats;
                HandlePlayerHealthChanged(s.CurrentHealth, s.MaxHealth);
                HandlePlayerExpChanged(s.CurrentExp, s.ExpToNextLevel, s.Level);
            }
        }

        private void HandleRunEnded(RunSummary summary)
        {
            PopulateSummaryModal(summary);
            ApplyGameStateVisibility(summary.IsVictory ? GameState.Victory : GameState.GameOver);
        }

        private void HandlePlayerHealthChanged(float currentHp, float maxHp)
        {
            float safeMax = Mathf.Max(1f, maxHp);
            float clampedCurrent = Mathf.Clamp(currentHp, 0f, safeMax);
            _currentHpRatio = clampedCurrent / safeMax;
            _targetHpFill = _currentHpRatio;

            if (_hpValueText != null)
            {
                _hpValueText.text = string.Format("{0} / {1}", Mathf.CeilToInt(clampedCurrent), Mathf.RoundToInt(safeMax));
            }
        }

        private void HandlePlayerExpChanged(float currentExp, float expToNext, int level)
        {
            float safeNext = Mathf.Max(1f, expToNext);
            _targetExpFill = Mathf.Clamp01(currentExp / safeNext);

            if (_levelNumberText != null)
            {
                _levelNumberText.text = level.ToString();
            }

            if (_expBarText != null)
            {
                _expBarText.text = string.Format(
                    "EXP  {0} / {1}   •   LV. {2}",
                    Mathf.FloorToInt(currentExp),
                    Mathf.RoundToInt(safeNext),
                    level);
            }
        }

        private void HandlePlayerDashCooldownChanged(float remainingSec, float totalSec)
        {
            if (_dashBarFill == null || _dashStatusText == null)
            {
                return;
            }

            if (remainingSec <= 0.01f || totalSec <= 0.01f)
            {
                _dashBarFill.fillAmount = 1f;
                _dashBarFill.color = GothicUIBuilder.SoulCyan;
                _dashStatusText.text = "DASH READY";
                _dashStatusText.color = GothicUIBuilder.ParchmentIvory;
            }
            else
            {
                float progress = Mathf.Clamp01(1f - (remainingSec / totalSec));
                _dashBarFill.fillAmount = progress;
                _dashBarFill.color = GothicUIBuilder.AntiqueGold;
                _dashStatusText.text = string.Format("DASH  {0:F1}s", remainingSec);
                _dashStatusText.color = GothicUIBuilder.AshSilver;
            }
        }

        private void HandlePlayerDamaged(int amount)
        {
            _damageFlashAlpha = Mathf.Clamp(0.38f + amount * 0.008f, 0.40f, 0.62f);
            SetImageAlpha(_damageVignette, _damageFlashAlpha);
        }

        private void HandlePlayerHealed(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            _healFlashAlpha = 0.24f;
            SetImageAlpha(_healVignette, _healFlashAlpha);
        }

        private void HandleLevelUpOffered(int newLevel, List<UpgradeOption> options)
        {
            if (_levelUpHeaderText != null)
            {
                _levelUpHeaderText.text = string.Format("SOUL ASCENSION — LEVEL {0}", newLevel);
            }

            _activeOfferCount = options != null ? Mathf.Min(options.Count, _upgradeCards.Length) : 0;
            _levelUpOpenedUnscaledTime = Time.unscaledTime;

            for (int i = 0; i < _upgradeCards.Length; i++)
            {
                UpgradeCardView card = _upgradeCards[i];
                if (card == null || card.Root == null)
                {
                    continue;
                }

                if (i < _activeOfferCount && options[i] != null)
                {
                    card.Root.SetActive(true);
                    PopulateUpgradeCard(card, options[i], i);
                }
                else
                {
                    card.Root.SetActive(false);
                }
            }

            ApplyGameStateVisibility(GameState.LevelUp);
        }

        private void HandleKillCountChanged(int totalKills)
        {
            if (_killCountText != null)
            {
                _killCountText.text = string.Format("SLAIN: {0}", totalKills);
            }
        }

        private void HandleRunTimerUpdated(float elapsedSec, float targetSec)
        {
            if (_timerText != null)
            {
                _timerText.text = string.Format("{0} / {1}", FormatTime(elapsedSec), FormatTime(targetSec));
                bool isBossPhase = GameManager.Instance != null && elapsedSec >= GameManager.Instance.BossSpawnTime;
                _timerText.color = isBossPhase ? GothicUIBuilder.BloodGlow : GothicUIBuilder.ParchmentIvory;
            }

            if (WaveDirector.Instance != null && _waveText != null)
            {
                int waveIdx = Mathf.Max(1, WaveDirector.Instance.CurrentWaveIndex);
                string waveName = string.IsNullOrEmpty(WaveDirector.Instance.CurrentWaveName)
                    ? "THE STIRRING CRYPT"
                    : WaveDirector.Instance.CurrentWaveName;

                if (waveIdx != _lastDisplayedWaveIndex || !string.Equals(waveName, _lastDisplayedWaveName, StringComparison.Ordinal))
                {
                    _lastDisplayedWaveIndex = waveIdx;
                    _lastDisplayedWaveName = waveName;
                    _waveText.text = string.Format("WAVE {0} — {1}", waveIdx, waveName.ToUpperInvariant());
                }
            }
        }

        private void HandleBossSpawned(string bossName, float currentHp, float maxHp)
        {
            if (_bossBarRoot == null)
            {
                return;
            }

            _bossBarRoot.SetActive(true);
            if (_bossNameText != null)
            {
                _bossNameText.text = string.IsNullOrEmpty(bossName)
                    ? "LORD MALAKOR, THE ASHEN ARCHON"
                    : bossName.ToUpperInvariant();
            }

            float ratio = Mathf.Clamp01(currentHp / Mathf.Max(1f, maxHp));
            _targetBossHpFill = ratio;
            if (_bossHpFill != null)
            {
                _bossHpFill.fillAmount = ratio;
            }
            if (_bossHpValueText != null)
            {
                _bossHpValueText.text = string.Format("{0} / {1}", Mathf.CeilToInt(currentHp), Mathf.RoundToInt(maxHp));
            }
        }

        private void HandleBossHealthChanged(float currentHp, float maxHp)
        {
            if (_bossBarRoot == null || !_bossBarRoot.activeSelf)
            {
                return;
            }

            float safeMax = Mathf.Max(1f, maxHp);
            float clamped = Mathf.Clamp(currentHp, 0f, safeMax);
            _targetBossHpFill = clamped / safeMax;

            if (_bossHpValueText != null)
            {
                _bossHpValueText.text = string.Format("{0} / {1}", Mathf.CeilToInt(clamped), Mathf.RoundToInt(safeMax));
            }
        }

        private void HandleBossDefeated(string bossName)
        {
            if (_bossBarRoot != null)
            {
                _bossBarRoot.SetActive(false);
            }
        }

        private void HandleBannerAnnouncement(string message, float durationSec)
        {
            if (_bannerRoot == null || _bannerText == null || _bannerCanvasGroup == null)
            {
                return;
            }

            _bannerText.text = string.IsNullOrEmpty(message) ? string.Empty : message.ToUpperInvariant();
            _bannerTotalDuration = Mathf.Max(1.2f, durationSec);
            _bannerTimer = _bannerTotalDuration;
            _bannerCanvasGroup.alpha = 0f;
            _bannerRoot.SetActive(true);
        }

        private void HandleLoadoutChanged()
        {
            RefreshLoadoutChips();
        }

        private void HandleWaveChanged(int waveIndex)
        {
            if (_waveText == null)
            {
                return;
            }

            int safeWave = Mathf.Max(1, waveIndex);
            string waveName = (WaveDirector.Instance != null && !string.IsNullOrEmpty(WaveDirector.Instance.CurrentWaveName))
                ? WaveDirector.Instance.CurrentWaveName
                : "THE STIRRING CRYPT";

            _lastDisplayedWaveIndex = safeWave;
            _lastDisplayedWaveName = waveName;
            _waveText.text = string.Format("WAVE {0} — {1}", safeWave, waveName.ToUpperInvariant());
            _waveText.color = safeWave >= 4 ? GothicUIBuilder.BloodGlow : GothicUIBuilder.AntiqueGold;
        }

        private void HandleArenaLightningFlash(float intensity01, Color flashColor)
        {
            if (_stormFlashOverlay == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(intensity01);
            if (clamped <= 0.001f)
            {
                return;
            }

            if (clamped >= _stormFlashIntensity)
            {
                _stormFlashIntensity = clamped;
                _stormFlashColor = flashColor;
            }
            else
            {
                _stormFlashColor = Color.Lerp(_stormFlashColor, flashColor, 0.5f);
                _stormFlashIntensity = Mathf.Clamp01(_stormFlashIntensity + clamped * 0.35f);
            }

            _stormFlashOverlay.color = new Color(
                _stormFlashColor.r,
                _stormFlashColor.g,
                _stormFlashColor.b,
                0.28f * _stormFlashIntensity);
        }

        private void HandleKillStreakUpdated(int streakCount, string tierTitle)
        {
            _currentComboStreak = streakCount;
            if (_comboRoot == null || _comboRect == null)
            {
                return;
            }

            if (streakCount < 5)
            {
                _comboScale = 1f;
                _comboRect.localScale = Vector3.one;
                _comboRoot.SetActive(false);
                return;
            }

            if (!_comboRoot.activeSelf)
            {
                _comboRoot.SetActive(true);
            }

            if (_comboCountText != null)
            {
                _comboCountText.text = streakCount + "x";
            }

            string resolvedTier = !string.IsNullOrEmpty(tierTitle)
                ? tierTitle.ToUpperInvariant()
                : ResolveFallbackComboTierTitle(streakCount);

            if (_comboTierText != null)
            {
                _comboTierText.text = resolvedTier;
            }

            ApplyComboTierStyling(streakCount);

            _comboScale = 1.28f;
            _comboRect.localScale = new Vector3(1.28f, 1.28f, 1f);
        }

        private static string ResolveFallbackComboTierTitle(int streakCount)
        {
            if (streakCount >= 100) return "ECLIPSE GOD!";
            if (streakCount >= 50)  return "SLAUGHTER!";
            if (streakCount >= 25)  return "CARNAGE!";
            if (streakCount >= 10)  return "BLOOD STREAK";
            return "KILL STREAK";
        }

        private void ApplyComboTierStyling(int streakCount)
        {
            Color countCol;
            Color tierCol;
            Color borderCol;
            Color stripeCol;
            Color washCol;

            if (streakCount >= 100)
            {
                countCol = GothicUIBuilder.HolyGold;
                tierCol = GothicUIBuilder.SoulCyan;
                borderCol = GothicUIBuilder.HolyGold;
                stripeCol = GothicUIBuilder.SoulCyan;
                washCol = GothicUIBuilder.BloodGlow;
            }
            else if (streakCount >= 50)
            {
                countCol = GothicUIBuilder.HolyGold;
                tierCol = GothicUIBuilder.BloodGlow;
                borderCol = GothicUIBuilder.BloodGlow;
                stripeCol = GothicUIBuilder.HolyGold;
                washCol = GothicUIBuilder.BloodGlow;
            }
            else if (streakCount >= 25)
            {
                Color brimstone = new Color(1.0f, 0.54f, 0.16f, 1.0f);
                countCol = brimstone;
                tierCol = GothicUIBuilder.HolyGold;
                borderCol = GothicUIBuilder.BloodGlow;
                stripeCol = brimstone;
                washCol = new Color(1.0f, 0.35f, 0.10f, 1.0f);
            }
            else if (streakCount >= 10)
            {
                countCol = GothicUIBuilder.HolyGold;
                tierCol = GothicUIBuilder.BloodGlow;
                borderCol = GothicUIBuilder.AntiqueGold;
                stripeCol = GothicUIBuilder.BloodGlow;
                washCol = GothicUIBuilder.DriedCrimson;
            }
            else
            {
                countCol = GothicUIBuilder.ParchmentIvory;
                tierCol = GothicUIBuilder.AntiqueGold;
                borderCol = GothicUIBuilder.MutedGold;
                stripeCol = GothicUIBuilder.AntiqueGold;
                washCol = GothicUIBuilder.DriedCrimson;
            }

            if (_comboCountText != null) _comboCountText.color = countCol;
            if (_comboTierText != null) _comboTierText.color = tierCol;
            if (_comboBorderImage != null) _comboBorderImage.color = borderCol;
            if (_comboTopStripe != null) _comboTopStripe.color = stripeCol;
            if (_comboGlowWash != null)
            {
                _comboGlowWash.color = new Color(washCol.r, washCol.g, washCol.b, 0.22f);
            }
        }

        // =====================================================================
        // Screen Construction
        // =====================================================================

        private void BuildTitleScreen(Transform root)
        {
            RectTransform panelRt = GothicUIBuilder.CreatePanel(
                root,
                "TitleScreen",
                new Color(0f, 0f, 0f, 0f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            panelRt.GetComponent<Image>().raycastTarget = false;
            _titlePanel = panelRt.gameObject;

            // Atmospheric radial vignette framing the live 3D courtyard
            Image vignette = GothicUIBuilder.CreateImage(
                panelRt,
                "TitleVignette",
                GothicUIBuilder.GetVignetteSprite(),
                new Color(0.031f, 0.020f, 0.047f, 0.90f),
                false);
            GothicUIBuilder.StretchFill(vignette.rectTransform);

            // Safe-area container for interactive title content & bottom controls card
            RectTransform titleSafeRt = CreateSafeAreaContainer(panelRt, "TitleSafeAreaRoot");

            // Subtle translucent center shroud behind title & buttons for high legibility
            Image centerVeil = GothicUIBuilder.CreateImage(
                titleSafeRt,
                "TitleCenterVeil",
                GothicUIBuilder.GetVerticalBandSprite(),
                new Color(0.043f, 0.031f, 0.063f, 0.68f),
                false);
            GothicUIBuilder.SetRect(
                centerVeil.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 75f),
                new Vector2(920f, 520f));

            // Eyebrow chronicle header
            Text eyebrow = GothicUIBuilder.CreateText(
                titleSafeRt,
                "Eyebrow",
                "BLOOD ECLIPSE CHRONICLE",
                16,
                GothicUIBuilder.AntiqueGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                eyebrow.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 306f),
                new Vector2(600f, 28f));

            RectTransform topDiv = GothicUIBuilder.CreateDivider(titleSafeRt, "TitleTopDivider", 520f, GothicUIBuilder.AntiqueGold);
            topDiv.anchoredPosition = new Vector2(0f, 278f);

            // Grand Title
            Text titleText = GothicUIBuilder.CreateText(
                titleSafeRt,
                "MainTitle",
                "ASHEN SANCTUM",
                76,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                titleText.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 212f),
                new Vector2(980f, 96f));
            Outline titleOutline = titleText.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0.35f, 0.10f, 0.14f, 0.85f);
            titleOutline.effectDistance = new Vector2(2f, -2f);

            // Subtitle
            Text subtitle = GothicUIBuilder.CreateText(
                titleSafeRt,
                "Subtitle",
                "SURVIVE THE BLOOD ECLIPSE",
                22,
                GothicUIBuilder.BloodGlow,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                subtitle.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 146f),
                new Vector2(720f, 34f));

            RectTransform botDiv = GothicUIBuilder.CreateDivider(titleSafeRt, "TitleBottomDivider", 420f, GothicUIBuilder.DriedCrimson);
            botDiv.anchoredPosition = new Vector2(0f, 114f);

            // Primary CTA Button
            Button playBtn = GothicUIBuilder.CreateGothicButton(
                titleSafeRt,
                "EnterSanctumButton",
                "ENTER THE SANCTUM",
                new Vector2(360f, 64f),
                GothicUIBuilder.ButtonCrimsonFill,
                GothicUIBuilder.AntiqueGold,
                OnPlayClicked);
            playBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -6f);

            // Secondary Row: Sound Toggle (+ Quit on non-iOS platforms)
            bool showQuitButton = true;
#if UNITY_IOS
            showQuitButton = false;
#else
            if (Application.platform == RuntimePlatform.IPhonePlayer)
            {
                showQuitButton = false;
            }
#endif

            Button muteBtn = GothicUIBuilder.CreateGothicButton(
                titleSafeRt,
                "TitleSoundButton",
                "SOUND: ON",
                showQuitButton ? new Vector2(172f, 46f) : new Vector2(220f, 46f),
                GothicUIBuilder.ButtonDarkFill,
                GothicUIBuilder.MutedGold,
                OnToggleMuteClicked);
            muteBtn.GetComponent<RectTransform>().anchoredPosition = showQuitButton
                ? new Vector2(-94f, -80f)
                : new Vector2(0f, -80f);
            _titleMuteButtonLabel = muteBtn.GetComponentInChildren<Text>();

            if (showQuitButton)
            {
                Button quitBtn = GothicUIBuilder.CreateGothicButton(
                    titleSafeRt,
                    "TitleQuitButton",
                    "QUIT",
                    new Vector2(172f, 46f),
                    GothicUIBuilder.ButtonDarkFill,
                    GothicUIBuilder.MutedGold,
                    OnQuitClicked);
                quitBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(94f, -80f);
            }

            // Crisp Controls Guide Card anchored near bottom
            RectTransform controlsBox = GothicUIBuilder.CreateBorderedBox(
                titleSafeRt,
                "ControlsGuideCard",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                2f,
                new Vector2(960f, 98f));
            GothicUIBuilder.SetRect(
                controlsBox,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 44f),
                new Vector2(960f, 98f));

            Text controlsHeader = GothicUIBuilder.CreateText(
                controlsBox,
                "ControlsHeader",
                "WARDEN CONTROLS",
                14,
                GothicUIBuilder.AntiqueGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                controlsHeader.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -12f),
                new Vector2(-24f, 22f));

            string controlsHint = MobileInputBridge.ShouldShowTouchControlsByDefault()
                ? "<color=#FFD166>DRAG LEFT:</color> MOVE   •   <color=#3BF4FB>TAP DASH:</color> SHADOW DASH   •   <color=#E01E37>AUTO-FIRE WEAPONS</color>\n<color=#FFD166>TAP CARDS TO UPGRADE</color>   •   <color=#EDE3CC>TAP PAUSE</color> TO REST"
                : "<color=#FFD166>[WASD / ARROWS]</color> Move   •   <color=#3BF4FB>[SPACE / SHIFT]</color> Shadow Dash (Invulnerable)   •   <color=#E01E37>[AUTO]</color> Weapons Fire Automatically\n<color=#FFD166>[1 / 2 / 3]</color> Select Blessing   •   <color=#EDE3CC>[ESC]</color> Pause   •   <color=#EDE3CC>[M]</color> Sound   •   <color=#3BF4FB>[T]</color> Touch Preview";

            Text controlsBody = GothicUIBuilder.CreateText(
                controlsBox,
                "ControlsBody",
                controlsHint,
                16,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Normal);
            GothicUIBuilder.SetRect(
                controlsBody.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -12f),
                new Vector2(-36f, -34f));
            controlsBody.lineSpacing = 1.25f;

            // Title Screen Build Version Stamp
            Text versionLabel = GothicUIBuilder.CreateText(
                titleSafeRt,
                "VersionLabel",
                "v0.2.0 — BLOOD ECLIPSE OVERDRIVE",
                13,
                GothicUIBuilder.MutedGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                versionLabel.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 12f),
                new Vector2(560f, 22f));
        }

        private void BuildHudScreen(Transform root)
        {
            RectTransform hudRt = GothicUIBuilder.CreatePanel(
                root,
                "GameplayHUD",
                new Color(0f, 0f, 0f, 0f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            hudRt.GetComponent<Image>().raycastTarget = false;
            _hudPanel = hudRt.gameObject;

            // Screen-edge Damage & Heal vignette overlays (behind HUD controls)
            _damageVignette = GothicUIBuilder.CreateImage(
                hudRt,
                "DamageVignette",
                GothicUIBuilder.GetVignetteSprite(),
                new Color(GothicUIBuilder.BloodGlow.r, GothicUIBuilder.BloodGlow.g, GothicUIBuilder.BloodGlow.b, 0f),
                false);
            GothicUIBuilder.StretchFill(_damageVignette.rectTransform);

            _healVignette = GothicUIBuilder.CreateImage(
                hudRt,
                "HealVignette",
                GothicUIBuilder.GetVignetteSprite(),
                new Color(GothicUIBuilder.HealGreen.r, GothicUIBuilder.HealGreen.g, GothicUIBuilder.HealGreen.b, 0f),
                false);
            GothicUIBuilder.StretchFill(_healVignette.rectTransform);

            // Full-screen non-blocking Storm Lightning Flash overlay (edge-to-edge)
            _stormFlashOverlay = GothicUIBuilder.CreateImage(
                hudRt,
                "StormFlashOverlay",
                GothicUIBuilder.GetWhiteSprite(),
                new Color(0.72f, 0.82f, 1.0f, 0f),
                false);
            _stormFlashOverlay.raycastTarget = false;
            GothicUIBuilder.StretchFill(_stormFlashOverlay.rectTransform);

            // Safe-Area container for all interactive HUD widgets & Touch Controls
            // (Keeps edge-to-edge vignettes full screen while protecting against Notch / Dynamic Island / Home Bar)
            RectTransform safeAreaRt = CreateSafeAreaContainer(hudRt, "SafeAreaRoot");

            // Mobile Touch Controls initialized FIRST inside SafeAreaRoot (first sibling, behind Pause/Mute buttons)
            _mobileTouchControls = gameObject.AddComponent<MobileTouchControls>();
            _mobileTouchControls.Initialize(safeAreaRt);
            _mobileTouchControls.SetControlsVisible(false);

            // -----------------------------------------------------------------
            // TOP-LEFT: Level Badge, HP Bar, Dash Cooldown, Weapon & Relic Chips
            // -----------------------------------------------------------------
            RectTransform vitalsBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "VitalsPanel",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                2f,
                new Vector2(374f, 102f));
            GothicUIBuilder.SetRect(
                vitalsBox,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(24f, -20f),
                new Vector2(374f, 102f));
            vitalsBox.GetComponent<Image>().raycastTarget = false;

            // Level Crest Box
            RectTransform levelBadge = GothicUIBuilder.CreateBorderedBox(
                vitalsBox,
                "LevelBadge",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.AntiqueGold,
                2f,
                new Vector2(72f, 72f));
            GothicUIBuilder.SetRect(
                levelBadge,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(14f, 0f),
                new Vector2(72f, 72f));
            levelBadge.GetComponent<Image>().raycastTarget = false;

            Text lvLabel = GothicUIBuilder.CreateText(
                levelBadge,
                "LvHeader",
                "LV.",
                13,
                GothicUIBuilder.AntiqueGold,
                TextAnchor.UpperCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                lvLabel.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -8f),
                new Vector2(0f, 20f));

            _levelNumberText = GothicUIBuilder.CreateText(
                levelBadge,
                "LvValue",
                "1",
                30,
                GothicUIBuilder.HolyGold,
                TextAnchor.LowerCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _levelNumberText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -8f),
                new Vector2(0f, -14f));

            // Crimson HP Bar
            RectTransform hpContainer;
            _hpBarFill = GothicUIBuilder.CreateProgressBar(
                vitalsBox,
                "HealthBar",
                new Vector2(262f, 28f),
                GothicUIBuilder.BarBackground,
                GothicUIBuilder.BloodGlow,
                GothicUIBuilder.AntiqueGold,
                out hpContainer);
            GothicUIBuilder.SetRect(
                hpContainer,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(98f, -16f),
                new Vector2(262f, 28f));
            _hpBarBorder = hpContainer.GetComponent<Image>();

            _hpValueText = GothicUIBuilder.CreateText(
                hpContainer,
                "HealthText",
                "100 / 100",
                15,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            // Shadow Dash Cooldown Bar
            RectTransform dashContainer;
            _dashBarFill = GothicUIBuilder.CreateProgressBar(
                vitalsBox,
                "DashBar",
                new Vector2(262f, 20f),
                GothicUIBuilder.BarBackground,
                GothicUIBuilder.SoulCyan,
                GothicUIBuilder.MutedGold,
                out dashContainer);
            GothicUIBuilder.SetRect(
                dashContainer,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(98f, -52f),
                new Vector2(262f, 20f));

            _dashStatusText = GothicUIBuilder.CreateText(
                dashContainer,
                "DashText",
                "DASH READY",
                12,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            Text dashHint = GothicUIBuilder.CreateText(
                vitalsBox,
                "DashHint",
                MobileInputBridge.ShouldShowTouchControlsByDefault()
                    ? "TAP DASH BUTTON (RIGHT)"
                    : "[SPACE / SHIFT] SHADOW DASH",
                11,
                GothicUIBuilder.AshSilver,
                TextAnchor.MiddleLeft,
                FontStyle.Normal);
            GothicUIBuilder.SetRect(
                dashHint.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(100f, 8f),
                new Vector2(260f, 16f));

            // Loadout Chips Container (5 weapon chips + 5 relic chips directly below vitals)
            BuildLoadoutChipPool(safeAreaRt);

            // -----------------------------------------------------------------
            // TOP-CENTER: Run Timer, Wave Banner & Boss Health Bar
            // -----------------------------------------------------------------
            RectTransform timerBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "TimerPlaque",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                2f,
                new Vector2(390f, 74f));
            GothicUIBuilder.SetRect(
                timerBox,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -18f),
                new Vector2(390f, 74f));
            timerBox.GetComponent<Image>().raycastTarget = false;

            _timerText = GothicUIBuilder.CreateText(
                timerBox,
                "RunTimerText",
                "00:00 / 05:00",
                30,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _timerText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -8f),
                new Vector2(-16f, 38f));

            _waveText = GothicUIBuilder.CreateText(
                timerBox,
                "WaveNameText",
                "WAVE 1 — THE STIRRING CRYPT",
                13,
                GothicUIBuilder.AntiqueGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _waveText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 8f),
                new Vector2(-16f, 22f));

            // Boss Health Bar (hidden until BossMalakor spawns)
            RectTransform bossBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "BossHealthPanel",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.BloodGlow,
                2f,
                new Vector2(680f, 68f));
            GothicUIBuilder.SetRect(
                bossBox,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -104f),
                new Vector2(680f, 68f));
            bossBox.GetComponent<Image>().raycastTarget = false;
            _bossBarRoot = bossBox.gameObject;

            Image leftBossCrest = GothicUIBuilder.CreateImage(bossBox, "LeftCrest", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.BloodGlow, false);
            GothicUIBuilder.SetRect(leftBossCrest.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(22f, -19f), new Vector2(12f, 12f));

            Image rightBossCrest = GothicUIBuilder.CreateImage(bossBox, "RightCrest", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.BloodGlow, false);
            GothicUIBuilder.SetRect(rightBossCrest.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-22f, -19f), new Vector2(12f, 12f));

            _bossNameText = GothicUIBuilder.CreateText(
                bossBox,
                "BossNameText",
                "LORD MALAKOR, THE ASHEN ARCHON",
                17,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _bossNameText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -6f),
                new Vector2(-60f, 26f));

            RectTransform bossFillContainer;
            _bossHpFill = GothicUIBuilder.CreateProgressBar(
                bossBox,
                "BossHpBar",
                new Vector2(640f, 24f),
                GothicUIBuilder.BarBackground,
                GothicUIBuilder.BloodGlow,
                GothicUIBuilder.AntiqueGold,
                out bossFillContainer);
            GothicUIBuilder.SetRect(
                bossFillContainer,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 10f),
                new Vector2(640f, 24f));

            _bossHpValueText = GothicUIBuilder.CreateText(
                bossFillContainer,
                "BossHpText",
                "3200 / 3200",
                14,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            _bossBarRoot.SetActive(false);

            // -----------------------------------------------------------------
            // TOP-RIGHT: Kill Counter, Mute Toggle & Pause Button
            // -----------------------------------------------------------------
            RectTransform killsBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "KillCounterPlaque",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                2f,
                new Vector2(204f, 46f));
            GothicUIBuilder.SetRect(
                killsBox,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, -20f),
                new Vector2(204f, 46f));
            killsBox.GetComponent<Image>().raycastTarget = false;

            Image killCrest = GothicUIBuilder.CreateImage(killsBox, "KillCrest", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.BloodGlow, false);
            GothicUIBuilder.SetRect(killCrest.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(22f, 0f), new Vector2(14f, 14f));

            _killCountText = GothicUIBuilder.CreateText(
                killsBox,
                "KillCountText",
                "SLAIN: 0",
                19,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _killCountText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(18f, 0f),
                new Vector2(-46f, 0f));

            Button hudMuteBtn = GothicUIBuilder.CreateGothicButton(
                safeAreaRt,
                "HudMuteButton",
                MobileInputBridge.ShouldShowTouchControlsByDefault() ? "SFX" : "SFX [M]",
                new Vector2(98f, 42f),
                GothicUIBuilder.ButtonDarkFill,
                GothicUIBuilder.MutedGold,
                OnToggleMuteClicked);
            GothicUIBuilder.SetRect(
                hudMuteBtn.GetComponent<RectTransform>(),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-130f, -74f),
                new Vector2(98f, 42f));
            _hudMuteButtonLabel = hudMuteBtn.GetComponentInChildren<Text>();

            Button hudPauseBtn = GothicUIBuilder.CreateGothicButton(
                safeAreaRt,
                "HudPauseButton",
                "PAUSE",
                new Vector2(98f, 42f),
                GothicUIBuilder.ButtonDarkFill,
                GothicUIBuilder.MutedGold,
                OnPauseClicked);
            GothicUIBuilder.SetRect(
                hudPauseBtn.GetComponent<RectTransform>(),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, -74f),
                new Vector2(98f, 42f));

            // Fiery Animated Kill-Streak Combo Badge (Top-Right below Mute/Pause buttons; zero overlap)
            BuildKillStreakComboBadge(safeAreaRt);

            // -----------------------------------------------------------------
            // CENTER-TOP: Dramatic Announcement Banner
            // -----------------------------------------------------------------
            GameObject bannerObj = new GameObject("BannerAnnouncement", typeof(RectTransform), typeof(CanvasGroup));
            bannerObj.layer = 5;
            RectTransform bannerRt = bannerObj.GetComponent<RectTransform>();
            bannerRt.SetParent(safeAreaRt, false);
            GothicUIBuilder.SetRect(
                bannerRt,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -196f),
                new Vector2(860f, 62f));

            _bannerCanvasGroup = bannerObj.GetComponent<CanvasGroup>();
            _bannerCanvasGroup.blocksRaycasts = false;
            _bannerCanvasGroup.interactable = false;
            _bannerRoot = bannerObj;

            Image bannerBg = GothicUIBuilder.CreateImage(
                bannerRt,
                "BannerBg",
                GothicUIBuilder.GetVerticalBandSprite(),
                new Color(0.055f, 0.035f, 0.075f, 0.88f),
                false);
            GothicUIBuilder.StretchFill(bannerBg.rectTransform);

            Image bannerTopLine = GothicUIBuilder.CreateImage(bannerRt, "TopLine", GothicUIBuilder.GetWhiteSprite(), GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.SetRect(bannerTopLine.rectTransform, new Vector2(0.1f, 1f), new Vector2(0.9f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));

            Image bannerBotLine = GothicUIBuilder.CreateImage(bannerRt, "BotLine", GothicUIBuilder.GetWhiteSprite(), GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.SetRect(bannerBotLine.rectTransform, new Vector2(0.1f, 0f), new Vector2(0.9f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f));

            _bannerText = GothicUIBuilder.CreateText(
                bannerRt,
                "BannerText",
                string.Empty,
                25,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            _bannerRoot.SetActive(false);

            // -----------------------------------------------------------------
            // BOTTOM EDGE: Full-Width Glowing Soul Cyan EXP Bar
            // -----------------------------------------------------------------
            RectTransform expRoot = GothicUIBuilder.CreatePanel(
                safeAreaRt,
                "ExpBarContainer",
                GothicUIBuilder.BarBackground,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 20f));
            expRoot.GetComponent<Image>().raycastTarget = false;

            Image expTopBorder = GothicUIBuilder.CreateImage(expRoot, "ExpTopBorder", GothicUIBuilder.GetWhiteSprite(), GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.SetRect(expTopBorder.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));

            GameObject expFillObj = new GameObject("ExpFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            expFillObj.layer = 5;
            RectTransform expFillRt = expFillObj.GetComponent<RectTransform>();
            expFillRt.SetParent(expRoot, false);
            expFillRt.anchorMin = Vector2.zero;
            expFillRt.anchorMax = Vector2.one;
            expFillRt.offsetMin = new Vector2(0f, 0f);
            expFillRt.offsetMax = new Vector2(0f, -2f);
            expFillRt.localScale = Vector3.one;

            _expBarFill = expFillObj.GetComponent<Image>();
            _expBarFill.sprite = GothicUIBuilder.GetWhiteSprite();
            _expBarFill.color = GothicUIBuilder.SoulCyan;
            _expBarFill.type = Image.Type.Filled;
            _expBarFill.fillMethod = Image.FillMethod.Horizontal;
            _expBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _expBarFill.fillAmount = 0f;
            _expBarFill.raycastTarget = false;

            Image expSheen = GothicUIBuilder.CreateImage(expRoot, "ExpSheen", GothicUIBuilder.GetWhiteSprite(), new Color(1f, 1f, 1f, 0.16f), false);
            expSheen.rectTransform.anchorMin = new Vector2(0f, 0.55f);
            expSheen.rectTransform.anchorMax = new Vector2(1f, 1f);
            expSheen.rectTransform.offsetMin = Vector2.zero;
            expSheen.rectTransform.offsetMax = new Vector2(0f, -2f);

            _expBarText = GothicUIBuilder.CreateText(
                expRoot,
                "ExpText",
                "EXP  0 / 15   •   LV. 1",
                12,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
        }

        private void BuildKillStreakComboBadge(Transform safeAreaRt)
        {
            RectTransform comboBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "KillStreakComboBadge",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.AntiqueGold,
                2f,
                new Vector2(212f, 80f));
            GothicUIBuilder.SetRect(
                comboBox,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-142f, -174f),
                new Vector2(212f, 80f));

            _comboRoot = comboBox.gameObject;
            _comboRect = comboBox;
            _comboBorderImage = comboBox.GetComponent<Image>();
            if (_comboBorderImage != null)
            {
                _comboBorderImage.raycastTarget = false;
            }

            _comboGlowWash = GothicUIBuilder.CreateImage(
                comboBox,
                "ComboGlowWash",
                GothicUIBuilder.GetVerticalBandSprite(),
                new Color(GothicUIBuilder.BloodGlow.r, GothicUIBuilder.BloodGlow.g, GothicUIBuilder.BloodGlow.b, 0.18f),
                false);
            GothicUIBuilder.StretchFill(_comboGlowWash.rectTransform, 3f);

            _comboTopStripe = GothicUIBuilder.CreateImage(
                comboBox,
                "ComboTopStripe",
                GothicUIBuilder.GetWhiteSprite(),
                GothicUIBuilder.HolyGold,
                false);
            GothicUIBuilder.SetRect(
                _comboTopStripe.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -2f),
                new Vector2(-4f, 4f));

            Image leftPip = GothicUIBuilder.CreateImage(
                comboBox,
                "LeftComboPip",
                GothicUIBuilder.GetDiamondSprite(),
                GothicUIBuilder.BloodGlow,
                false);
            GothicUIBuilder.SetRect(
                leftPip.rectTransform,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(18f, 6f),
                new Vector2(11f, 11f));

            Image rightPip = GothicUIBuilder.CreateImage(
                comboBox,
                "RightComboPip",
                GothicUIBuilder.GetDiamondSprite(),
                GothicUIBuilder.BloodGlow,
                false);
            GothicUIBuilder.SetRect(
                rightPip.rectTransform,
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-18f, 6f),
                new Vector2(11f, 11f));

            _comboCountText = GothicUIBuilder.CreateText(
                comboBox,
                "ComboCountText",
                "10x",
                32,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _comboCountText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -5f),
                new Vector2(-34f, 44f));
            Outline comboOutline = _comboCountText.gameObject.AddComponent<Outline>();
            comboOutline.effectColor = new Color(0.36f, 0.04f, 0.08f, 0.90f);
            comboOutline.effectDistance = new Vector2(1.5f, -1.5f);

            _comboTierText = GothicUIBuilder.CreateText(
                comboBox,
                "ComboTierText",
                "BLOOD STREAK",
                13,
                GothicUIBuilder.BloodGlow,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _comboTierText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 7f),
                new Vector2(-14f, 24f));

            _comboRoot.SetActive(false);
        }

        private void BuildLoadoutChipPool(Transform hudRoot)
        {
            _weaponChips.Clear();
            _relicChips.Clear();

            const float startX = 24f;
            const float weaponRowY = -132f;
            const float relicRowY = -172f;
            const float chipWidth = 88f;
            const float chipSpacing = 94f;

            for (int i = 0; i < 5; i++)
            {
                _weaponChips.Add(CreateLoadoutChip(
                    hudRoot,
                    "WeaponChip_" + i,
                    new Vector2(startX + i * chipSpacing, weaponRowY),
                    new Vector2(chipWidth, 32f),
                    13));

                _relicChips.Add(CreateLoadoutChip(
                    hudRoot,
                    "RelicChip_" + i,
                    new Vector2(startX + i * chipSpacing, relicRowY),
                    new Vector2(chipWidth, 28f),
                    12));
            }
        }

        private LoadoutChipView CreateLoadoutChip(Transform parent, string name, Vector2 anchoredPos, Vector2 size, int fontSize)
        {
            RectTransform box = GothicUIBuilder.CreateBorderedBox(
                parent,
                name,
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                1.5f,
                size);
            GothicUIBuilder.SetRect(
                box,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                anchoredPos,
                size);
            box.GetComponent<Image>().raycastTarget = false;

            Image stripe = GothicUIBuilder.CreateImage(box, "AccentStripe", GothicUIBuilder.GetWhiteSprite(), GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.SetRect(
                stripe.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0.5f),
                new Vector2(2f, 0f),
                new Vector2(5f, -4f));

            Text label = GothicUIBuilder.CreateText(
                box,
                "ChipText",
                string.Empty,
                fontSize,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            label.rectTransform.offsetMin = new Vector2(8f, 0f);
            label.rectTransform.offsetMax = new Vector2(-4f, 0f);

            box.gameObject.SetActive(false);

            LoadoutChipView view = new LoadoutChipView();
            view.Root = box.gameObject;
            view.BorderImage = box.GetComponent<Image>();
            view.AccentStripe = stripe;
            view.LabelText = label;
            return view;
        }

        private void BuildLevelUpModal(Transform root)
        {
            RectTransform scrim = GothicUIBuilder.CreatePanel(
                root,
                "LevelUpModal",
                GothicUIBuilder.ModalScrim,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            _levelUpPanel = scrim.gameObject;

            RectTransform topDiv = GothicUIBuilder.CreateDivider(scrim, "LevelUpTopDiv", 560f, GothicUIBuilder.HolyGold);
            topDiv.anchoredPosition = new Vector2(0f, 344f);

            _levelUpHeaderText = GothicUIBuilder.CreateText(
                scrim,
                "LevelUpHeader",
                "SOUL ASCENSION — LEVEL 2",
                42,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _levelUpHeaderText.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 296f),
                new Vector2(960f, 56f));

            Text sub = GothicUIBuilder.CreateText(
                scrim,
                "LevelUpSub",
                MobileInputBridge.ShouldShowTouchControlsByDefault()
                    ? "CHOOSE ONE BLESSING   •   TAP A CARD TO CLAIM"
                    : "CHOOSE ONE BLESSING   •   CLICK A CARD OR PRESS  [1]  [2]  [3]",
                16,
                GothicUIBuilder.AshSilver,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                sub.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 250f),
                new Vector2(880f, 28f));

            float[] cardXPositions = { -392f, 0f, 392f };
            for (int i = 0; i < 3; i++)
            {
                _upgradeCards[i] = BuildSingleUpgradeCard(scrim, i, new Vector2(cardXPositions[i], -22f));
            }

            _levelUpPanel.SetActive(false);
        }

        private UpgradeCardView BuildSingleUpgradeCard(Transform parent, int cardIndex, Vector2 position)
        {
            Vector2 cardSize = new Vector2(360f, 444f);
            GameObject cardObj = new GameObject("UpgradeCard_" + (cardIndex + 1), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            cardObj.layer = 5;

            RectTransform rt = cardObj.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            GothicUIBuilder.SetRect(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, cardSize);

            Image borderImg = cardObj.GetComponent<Image>();
            borderImg.sprite = GothicUIBuilder.GetWhiteSprite();
            borderImg.color = GothicUIBuilder.AntiqueGold;
            borderImg.raycastTarget = true;

            Shadow cardShadow = cardObj.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            cardShadow.effectDistance = new Vector2(0f, -8f);

            GameObject fillObj = new GameObject("CardFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillObj.layer = 5;
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.SetParent(rt, false);
            GothicUIBuilder.StretchFill(fillRt, 3f);

            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = GothicUIBuilder.GetWhiteSprite();
            fillImg.color = Color.white;
            fillImg.raycastTarget = false;

            // Configure hover / press highlight cleanly on CardFill
            Button btn = cardObj.GetComponent<Button>();
            btn.transition = Selectable.Transition.ColorTint;
            btn.targetGraphic = fillImg;

            ColorBlock cb = btn.colors;
            cb.normalColor = GothicUIBuilder.CardFill;
            cb.highlightedColor = new Color(0.185f, 0.145f, 0.220f, 0.98f);
            cb.pressedColor = new Color(0.240f, 0.175f, 0.135f, 1.0f);
            cb.selectedColor = cb.highlightedColor;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            int capturedIndex = cardIndex;
            btn.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null
                    && GameManager.Instance.CurrentState == GameState.LevelUp
                    && Time.unscaledTime - _levelUpOpenedUnscaledTime >= 0.12f)
                {
                    GameManager.Instance.SelectUpgradeOption(capturedIndex);
                }
            });

            // Top colored accent stripe
            Image topStripe = GothicUIBuilder.CreateImage(rt, "TopStripe", GothicUIBuilder.GetWhiteSprite(), GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.SetRect(topStripe.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(-6f, 8f));

            // Tag Pill Badge
            Image tagBg = GothicUIBuilder.CreateImage(rt, "TagPill", GothicUIBuilder.GetWhiteSprite(), new Color(0.18f, 0.12f, 0.22f, 0.95f), false);
            GothicUIBuilder.SetRect(tagBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(210f, 28f));

            Text tagText = GothicUIBuilder.CreateText(tagBg.transform, "TagText", "WEAPON", 13, GothicUIBuilder.ParchmentIvory, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Ornamental Crest Emblem
            Image crestOuter = GothicUIBuilder.CreateImage(rt, "CrestOuter", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.SetRect(crestOuter.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(54f, 54f));

            Image crestInner = GothicUIBuilder.CreateImage(crestOuter.transform, "CrestInner", GothicUIBuilder.GetDiamondSprite(), new Color(1f, 0.96f, 0.88f, 0.72f), false);
            GothicUIBuilder.SetRect(crestInner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));

            // Title
            Text titleText = GothicUIBuilder.CreateText(rt, "CardTitle", "Blood Scythe", 25, GothicUIBuilder.ParchmentIvory, TextAnchor.MiddleCenter, FontStyle.Bold);
            GothicUIBuilder.SetRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(-28f, 38f));

            // Level progression subtitle
            Text levelText = GothicUIBuilder.CreateText(rt, "CardLevel", "LV. 1  ->  LV. 2", 15, GothicUIBuilder.HolyGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            GothicUIBuilder.SetRect(levelText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(-28f, 24f));

            RectTransform cardDiv = GothicUIBuilder.CreateDivider(rt, "CardDivider", 260f, GothicUIBuilder.MutedGold);
            GothicUIBuilder.SetRect(cardDiv, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -208f), new Vector2(260f, 14f));

            // Description body
            Text descText = GothicUIBuilder.CreateText(rt, "CardDescription", string.Empty, 18, GothicUIBuilder.ParchmentIvory, TextAnchor.UpperCenter, FontStyle.Normal);
            GothicUIBuilder.SetRect(descText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -228f), new Vector2(-42f, 134f));
            descText.lineSpacing = 1.25f;

            // Bottom Hotkey Badge
            RectTransform hotkeyBox = GothicUIBuilder.CreateBorderedBox(
                rt,
                "HotkeyBadge",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.AntiqueGold,
                1.5f,
                new Vector2(190f, 38f));
            GothicUIBuilder.SetRect(hotkeyBox, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(190f, 38f));
            hotkeyBox.GetComponent<Image>().raycastTarget = false;

            Text hotkeyText = GothicUIBuilder.CreateText(
                hotkeyBox,
                "HotkeyLabel",
                MobileInputBridge.ShouldShowTouchControlsByDefault()
                    ? "TAP TO SELECT"
                    : string.Format("[ {0} ]   SELECT", cardIndex + 1),
                15,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            UpgradeCardView view = new UpgradeCardView();
            view.Root = cardObj;
            view.Button = btn;
            view.BorderImage = borderImg;
            view.TopStripe = topStripe;
            view.CrestOuter = crestOuter;
            view.TagBg = tagBg;
            view.TagText = tagText;
            view.TitleText = titleText;
            view.LevelText = levelText;
            view.DescriptionText = descText;
            view.HotkeyText = hotkeyText;
            return view;
        }

        private void BuildPauseModal(Transform root)
        {
            RectTransform scrim = GothicUIBuilder.CreatePanel(
                root,
                "PauseModal",
                GothicUIBuilder.ModalScrim,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            _pausePanel = scrim.gameObject;

            RectTransform box = GothicUIBuilder.CreateBorderedBox(
                scrim,
                "PauseBox",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.AntiqueGold,
                2.5f,
                new Vector2(540f, 576f));

            Text header = GothicUIBuilder.CreateText(box, "PauseTitle", "SANCTUM PAUSED", 36, GothicUIBuilder.AntiqueGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            GothicUIBuilder.SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(-40f, 48f));

            RectTransform div1 = GothicUIBuilder.CreateDivider(box, "PauseDiv1", 430f, GothicUIBuilder.MutedGold);
            GothicUIBuilder.SetRect(div1, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -86f), new Vector2(430f, 14f));

            // Live Player Stats Readout Box
            RectTransform statsBox = GothicUIBuilder.CreateBorderedBox(
                box,
                "PauseStatsBox",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                1.5f,
                new Vector2(456f, 128f));
            GothicUIBuilder.SetRect(statsBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(456f, 128f));
            statsBox.GetComponent<Image>().raycastTarget = false;

            _pauseStatsLeftText = GothicUIBuilder.CreateText(statsBox, "StatsLeft", string.Empty, 17, GothicUIBuilder.ParchmentIvory, TextAnchor.MiddleLeft, FontStyle.Bold);
            GothicUIBuilder.SetRect(_pauseStatsLeftText.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(-28f, -14f));
            _pauseStatsLeftText.lineSpacing = 1.35f;

            _pauseStatsRightText = GothicUIBuilder.CreateText(statsBox, "StatsRight", string.Empty, 17, GothicUIBuilder.ParchmentIvory, TextAnchor.MiddleLeft, FontStyle.Bold);
            GothicUIBuilder.SetRect(_pauseStatsRightText.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(-28f, -14f));
            _pauseStatsRightText.lineSpacing = 1.35f;

            RectTransform div2 = GothicUIBuilder.CreateDivider(box, "PauseDiv2", 430f, GothicUIBuilder.MutedGold);
            GothicUIBuilder.SetRect(div2, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -256f), new Vector2(430f, 14f));

            // Buttons
            Button resumeBtn = GothicUIBuilder.CreateGothicButton(box, "ResumeButton", "RESUME", new Vector2(388f, 48f), GothicUIBuilder.ButtonCrimsonFill, GothicUIBuilder.AntiqueGold, OnResumeClicked);
            resumeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -18f);

            Button restartBtn = GothicUIBuilder.CreateGothicButton(box, "RestartButton", "RESTART RUN", new Vector2(388f, 48f), GothicUIBuilder.ButtonDarkFill, GothicUIBuilder.MutedGold, OnPlayClicked);
            restartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -78f);

            Button soundBtn = GothicUIBuilder.CreateGothicButton(box, "PauseSoundButton", "SOUND: ON", new Vector2(188f, 48f), GothicUIBuilder.ButtonDarkFill, GothicUIBuilder.MutedGold, OnToggleMuteClicked);
            soundBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-100f, -138f);
            _pauseMuteButtonLabel = soundBtn.GetComponentInChildren<Text>();
            if (_pauseMuteButtonLabel != null)
            {
                _pauseMuteButtonLabel.fontSize = 15;
            }

            Button touchPadBtn = GothicUIBuilder.CreateGothicButton(box, "PauseTouchPadButton", "TOUCH PAD: OFF", new Vector2(188f, 48f), GothicUIBuilder.ButtonDarkFill, GothicUIBuilder.MutedGold, OnToggleTouchPadClicked);
            touchPadBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(100f, -138f);
            _pauseTouchPadButtonLabel = touchPadBtn.GetComponentInChildren<Text>();
            if (_pauseTouchPadButtonLabel != null)
            {
                _pauseTouchPadButtonLabel.fontSize = 15;
            }

            Button menuBtn = GothicUIBuilder.CreateGothicButton(box, "PauseMainMenuButton", "MAIN MENU", new Vector2(388f, 48f), GothicUIBuilder.ButtonDarkFill, GothicUIBuilder.MutedGold, OnMainMenuClicked);
            menuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -198f);

            Text escHint = GothicUIBuilder.CreateText(
                box,
                "EscHint",
                MobileInputBridge.ShouldShowTouchControlsByDefault() ? "TAP RESUME TO CONTINUE" : "PRESS [ESC] TO RESUME",
                13,
                GothicUIBuilder.AshSilver,
                TextAnchor.MiddleCenter,
                FontStyle.Normal);
            GothicUIBuilder.SetRect(escHint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(0f, 22f));

            _pausePanel.SetActive(false);
        }

        private void BuildSummaryModal(Transform root)
        {
            RectTransform scrim = GothicUIBuilder.CreatePanel(
                root,
                "SummaryModal",
                GothicUIBuilder.ModalScrim,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            _summaryPanel = scrim.gameObject;

            RectTransform box = GothicUIBuilder.CreateBorderedBox(
                scrim,
                "SummaryBox",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.AntiqueGold,
                3f,
                new Vector2(620f, 586f));
            _summaryBoxBorder = box.GetComponent<Image>();

            _summaryTitleText = GothicUIBuilder.CreateText(box, "SummaryTitle", "ECLIPSE VANQUISHED", 42, GothicUIBuilder.HolyGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            GothicUIBuilder.SetRect(_summaryTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(-40f, 54f));

            _summarySubtitleText = GothicUIBuilder.CreateText(box, "SummarySubtitle", "THE ASHEN ARCHON HAS FALLEN", 16, GothicUIBuilder.AshSilver, TextAnchor.MiddleCenter, FontStyle.Bold);
            GothicUIBuilder.SetRect(_summarySubtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(-40f, 26f));

            RectTransform div1 = GothicUIBuilder.CreateDivider(box, "SummaryDiv1", 500f, GothicUIBuilder.AntiqueGold);
            GothicUIBuilder.SetRect(div1, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -124f), new Vector2(500f, 14f));

            // 6-row Run Summary Table
            string[] rowLabels =
            {
                "TIME SURVIVED",
                "LEVEL REACHED",
                "ENEMIES SLAIN",
                "WEAPONS UNLOCKED",
                "RELICS COLLECTED",
                "LORD MALAKOR"
            };

            for (int i = 0; i < rowLabels.Length; i++)
            {
                float rowY = -152f - i * 44f;
                Color stripeColor = (i % 2 == 0)
                    ? new Color(0.115f, 0.095f, 0.145f, 0.58f)
                    : new Color(0.080f, 0.065f, 0.105f, 0.35f);

                Image rowBg = GothicUIBuilder.CreateImage(box, "SummaryRow_" + i, GothicUIBuilder.GetWhiteSprite(), stripeColor, false);
                GothicUIBuilder.SetRect(rowBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, rowY), new Vector2(512f, 38f));

                Text lbl = GothicUIBuilder.CreateText(rowBg.transform, "Label", rowLabels[i], 16, GothicUIBuilder.AshSilver, TextAnchor.MiddleLeft, FontStyle.Bold);
                GothicUIBuilder.SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(-18f, 0f));

                Text val = GothicUIBuilder.CreateText(rowBg.transform, "Value", "-", 19, GothicUIBuilder.ParchmentIvory, TextAnchor.MiddleRight, FontStyle.Bold);
                GothicUIBuilder.SetRect(val.rectTransform, new Vector2(0.55f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(-18f, 0f));

                SummaryRowView rowView = new SummaryRowView();
                rowView.LabelText = lbl;
                rowView.ValueText = val;
                _summaryRows[i] = rowView;
            }

            RectTransform div2 = GothicUIBuilder.CreateDivider(box, "SummaryDiv2", 500f, GothicUIBuilder.MutedGold);
            GothicUIBuilder.SetRect(div2, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -438f), new Vector2(500f, 14f));

            Button playAgainBtn = GothicUIBuilder.CreateGothicButton(
                box,
                "DescendAgainButton",
                "DESCEND AGAIN",
                new Vector2(246f, 54f),
                GothicUIBuilder.ButtonCrimsonFill,
                GothicUIBuilder.AntiqueGold,
                OnPlayClicked);
            playAgainBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-134f, -214f);

            Button menuBtn = GothicUIBuilder.CreateGothicButton(
                box,
                "SummaryMainMenuButton",
                "MAIN MENU",
                new Vector2(246f, 54f),
                GothicUIBuilder.ButtonDarkFill,
                GothicUIBuilder.MutedGold,
                OnMainMenuClicked);
            menuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(134f, -214f);

            _summaryPanel.SetActive(false);
        }

        // =====================================================================
        // Dynamic UI Refresh Helpers
        // =====================================================================

        private void ApplyGameStateVisibility(GameState state)
        {
            if (_titlePanel != null)
            {
                _titlePanel.SetActive(state == GameState.Title);
            }

            bool showHud = state == GameState.Playing || state == GameState.Paused || state == GameState.LevelUp;
            if (_hudPanel != null)
            {
                _hudPanel.SetActive(showHud);
            }

            if (_levelUpPanel != null)
            {
                _levelUpPanel.SetActive(state == GameState.LevelUp);
            }

            if (_pausePanel != null)
            {
                _pausePanel.SetActive(state == GameState.Paused);
            }

            if (_summaryPanel != null)
            {
                _summaryPanel.SetActive(state == GameState.Victory || state == GameState.GameOver);
            }

            if (state != GameState.Playing)
            {
                MobileInputBridge.Reset();
            }

            RefreshTouchControlsVisibility(state == GameState.Playing);
        }

        private void RefreshTouchControlsVisibility(bool isPlaying)
        {
            bool shouldShow = isPlaying && MobileInputBridge.IsTouchControlsEnabled;
            if (_mobileTouchControls != null)
            {
                _mobileTouchControls.SetControlsVisible(shouldShow);
            }
            RefreshTouchToggleLabel();
        }

        private void RefreshTouchToggleLabel()
        {
            if (_pauseTouchPadButtonLabel != null)
            {
                _pauseTouchPadButtonLabel.text = MobileInputBridge.IsTouchControlsEnabled
                    ? "TOUCH PAD: ON"
                    : "TOUCH PAD: OFF";
            }
        }

        private void PopulateUpgradeCard(UpgradeCardView card, UpgradeOption option, int index)
        {
            Color accent = option.AccentColor.a > 0.01f ? option.AccentColor : GothicUIBuilder.AntiqueGold;
            card.BorderImage.color = accent;
            card.TopStripe.color = accent;
            card.CrestOuter.color = accent;
            card.TagBg.color = new Color(accent.r * 0.28f, accent.g * 0.28f, accent.b * 0.28f, 0.96f);

            string tag = !string.IsNullOrEmpty(option.TagLabel)
                ? option.TagLabel.ToUpperInvariant()
                : (option.Kind == UpgradeKind.Weapon ? "WEAPON" : (option.Kind == UpgradeKind.Relic ? "RELIC" : "ELIXIR"));
            card.TagText.text = tag;
            card.TagText.color = Color.Lerp(accent, GothicUIBuilder.ParchmentIvory, 0.45f);

            card.TitleText.text = string.IsNullOrEmpty(option.Title) ? "Ancient Blessing" : option.Title;

            if (option.Kind == UpgradeKind.EmergencyHeal)
            {
                card.LevelText.text = "RESTORE & EMPOWER";
                card.LevelText.color = GothicUIBuilder.HealGreen;
            }
            else if (option.IsNewUnlock || option.CurrentLevel <= 0)
            {
                card.LevelText.text = "NEW UNLOCK   •   LV. 1";
                card.LevelText.color = GothicUIBuilder.HolyGold;
            }
            else
            {
                card.LevelText.text = string.Format("LV. {0}   ->   LV. {1}", option.CurrentLevel, option.NextLevel);
                card.LevelText.color = GothicUIBuilder.SoulCyan;
            }

            card.DescriptionText.text = string.IsNullOrEmpty(option.Description) ? string.Empty : option.Description;
            card.HotkeyText.text = MobileInputBridge.ShouldShowTouchControlsByDefault()
                ? "TAP TO SELECT"
                : string.Format("[ {0} ]   SELECT", index + 1);
        }

        private void RefreshLoadoutChips()
        {
            // Weapons Row
            int weaponSlot = 0;
            if (WeaponSystem.Instance != null)
            {
                for (int i = 0; i < AllWeaponTypes.Length && weaponSlot < _weaponChips.Count; i++)
                {
                    WeaponType wt = AllWeaponTypes[i];
                    int lv = WeaponSystem.Instance.GetWeaponLevel(wt);
                    if (lv <= 0)
                    {
                        continue;
                    }

                    LoadoutChipView chip = _weaponChips[weaponSlot++];
                    Color accent = WeaponData.GetAccentColor(wt);
                    chip.Root.SetActive(true);
                    chip.AccentStripe.color = accent;
                    chip.BorderImage.color = Color.Lerp(GothicUIBuilder.MutedGold, accent, 0.55f);
                    chip.LabelText.text = string.Format("{0} Lv.{1}", WeaponData.GetShortTag(wt), lv);
                    chip.LabelText.color = lv >= WeaponData.MaxLevel ? GothicUIBuilder.HolyGold : GothicUIBuilder.ParchmentIvory;
                }
            }
            for (int i = weaponSlot; i < _weaponChips.Count; i++)
            {
                _weaponChips[i].Root.SetActive(false);
            }

            // Relics Row
            int relicSlot = 0;
            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerStats stats = PlayerController.Instance.Stats;
                for (int i = 0; i < AllRelicTypes.Length && relicSlot < _relicChips.Count; i++)
                {
                    RelicType rt = AllRelicTypes[i];
                    int lv = stats.GetRelicLevel(rt);
                    if (lv <= 0)
                    {
                        continue;
                    }

                    LoadoutChipView chip = _relicChips[relicSlot++];
                    Color accent = PlayerStats.GetRelicColor(rt);
                    chip.Root.SetActive(true);
                    chip.AccentStripe.color = accent;
                    chip.BorderImage.color = Color.Lerp(GothicUIBuilder.MutedGold, accent, 0.45f);
                    chip.LabelText.text = string.Format("{0} Lv.{1}", PlayerStats.GetRelicShortTag(rt), lv);
                    chip.LabelText.color = lv >= 5 ? GothicUIBuilder.HolyGold : GothicUIBuilder.AshSilver;
                }
            }
            for (int i = relicSlot; i < _relicChips.Count; i++)
            {
                _relicChips[i].Root.SetActive(false);
            }
        }

        private void RefreshPauseStats()
        {
            if (_pauseStatsLeftText == null || _pauseStatsRightText == null)
            {
                return;
            }

            PlayerStats stats = PlayerController.Instance != null ? PlayerController.Instance.Stats : null;
            int totalKills = GameManager.Instance != null ? GameManager.Instance.TotalKills : 0;

            if (stats != null)
            {
                int dmgPct = Mathf.RoundToInt(stats.DamageMultiplier * 100f);
                int cdrPct = Mathf.RoundToInt((1f - stats.CooldownMultiplier) * 100f);
                _pauseStatsLeftText.text = string.Format(
                    "<color=#C89B4B>DMG:</color>  {0}%\n<color=#C89B4B>SPD:</color>  {1:F1} m/s\n<color=#C89B4B>CDR:</color>  -{2}%",
                    dmgPct,
                    stats.MoveSpeed,
                    cdrPct);

                _pauseStatsRightText.text = string.Format(
                    "<color=#C89B4B>HP:</color>  {0} / {1}\n<color=#C89B4B>PICKUP:</color>  {2:F1}m\n<color=#C89B4B>SLAIN:</color>  {3}",
                    Mathf.CeilToInt(stats.CurrentHealth),
                    Mathf.RoundToInt(stats.MaxHealth),
                    stats.PickupRadius,
                    totalKills);
            }
            else
            {
                _pauseStatsLeftText.text = "DMG:  100%\nSPD:  6.5 m/s\nCDR:  0%";
                _pauseStatsRightText.text = "HP:  100 / 100\nPICKUP:  3.2m\nSLAIN:  " + totalKills;
            }
        }

        private void PopulateSummaryModal(RunSummary summary)
        {
            if (summary.IsVictory)
            {
                if (_summaryBoxBorder != null) _summaryBoxBorder.color = GothicUIBuilder.HolyGold;
                if (_summaryTitleText != null)
                {
                    _summaryTitleText.text = "ECLIPSE VANQUISHED";
                    _summaryTitleText.color = GothicUIBuilder.HolyGold;
                }
                if (_summarySubtitleText != null)
                {
                    _summarySubtitleText.text = "THE ASHEN ARCHON HAS FALLEN — THE SANCTUM ENDURES";
                    _summarySubtitleText.color = GothicUIBuilder.ParchmentIvory;
                }
            }
            else
            {
                if (_summaryBoxBorder != null) _summaryBoxBorder.color = GothicUIBuilder.BloodGlow;
                if (_summaryTitleText != null)
                {
                    _summaryTitleText.text = "CLAIMED BY ASH";
                    _summaryTitleText.color = GothicUIBuilder.BloodGlow;
                }
                if (_summarySubtitleText != null)
                {
                    _summarySubtitleText.text = "THE BLOOD ECLIPSE CONSUMES ANOTHER WARDEN";
                    _summarySubtitleText.color = GothicUIBuilder.AshSilver;
                }
            }

            if (_summaryRows[0] != null) _summaryRows[0].ValueText.text = FormatTime(summary.ElapsedSeconds);
            if (_summaryRows[1] != null) _summaryRows[1].ValueText.text = "LV. " + Mathf.Max(1, summary.FinalLevel);
            if (_summaryRows[2] != null) _summaryRows[2].ValueText.text = summary.TotalKills.ToString();
            if (_summaryRows[3] != null) _summaryRows[3].ValueText.text = string.Format("{0} / 5", summary.WeaponsUnlocked);
            if (_summaryRows[4] != null) _summaryRows[4].ValueText.text = string.Format("{0} / 5", summary.RelicsUnlocked);

            if (_summaryRows[5] != null)
            {
                _summaryRows[5].ValueText.text = summary.BossDefeated ? "SLAIN" : "SURVIVED";
                _summaryRows[5].ValueText.color = summary.BossDefeated ? GothicUIBuilder.HolyGold : GothicUIBuilder.BloodGlow;
            }
        }

        private void RefreshMuteLabels(bool isMuted)
        {
            string fullText = isMuted ? "SOUND: OFF" : "SOUND: ON";
            bool touchDefault = MobileInputBridge.ShouldShowTouchControlsByDefault();
            string shortText = isMuted
                ? (touchDefault ? "MUTED" : "MUTE [M]")
                : (touchDefault ? "SFX" : "SFX [M]");

            if (_titleMuteButtonLabel != null) _titleMuteButtonLabel.text = fullText;
            if (_pauseMuteButtonLabel != null) _pauseMuteButtonLabel.text = fullText;
            if (_hudMuteButtonLabel != null) _hudMuteButtonLabel.text = shortText;
        }

        private void UpdateBanner(float dt)
        {
            if (_bannerRoot == null || !_bannerRoot.activeSelf || _bannerCanvasGroup == null)
            {
                return;
            }

            _bannerTimer -= dt;
            if (_bannerTimer <= 0f)
            {
                _bannerCanvasGroup.alpha = 0f;
                _bannerRoot.SetActive(false);
                return;
            }

            float elapsed = _bannerTotalDuration - _bannerTimer;
            const float fadeInTime = 0.25f;
            const float fadeOutTime = 0.55f;

            if (elapsed < fadeInTime)
            {
                _bannerCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeInTime);
            }
            else if (_bannerTimer < fadeOutTime)
            {
                _bannerCanvasGroup.alpha = Mathf.Clamp01(_bannerTimer / fadeOutTime);
            }
            else
            {
                _bannerCanvasGroup.alpha = 1f;
            }
        }

        // =====================================================================
        // Button Callbacks & Utilities
        // =====================================================================

        private void OnPlayClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewRun();
            }
        }

        private void OnResumeClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResumeGame();
            }
        }

        private void OnPauseClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TogglePause();
            }
        }

        private void OnMainMenuClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToTitle();
            }
        }

        private void OnToggleMuteClicked()
        {
            if (ProceduralAudioManager.Instance != null)
            {
                ProceduralAudioManager.Instance.ToggleMute();
                _lastKnownMuteState = ProceduralAudioManager.Instance.IsMuted;
                RefreshMuteLabels(_lastKnownMuteState);
            }
        }

        private void OnToggleTouchPadClicked()
        {
            MobileInputBridge.ToggleDesktopTouchPreview();
            RefreshTouchToggleLabel();
            bool isPlaying = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing;
            RefreshTouchControlsVisibility(isPlaying);
        }

        private static RectTransform CreateSafeAreaContainer(Transform parent, string name)
        {
            GameObject safeObj = new GameObject(name, typeof(RectTransform));
            safeObj.layer = 5;
            RectTransform safeRt = safeObj.GetComponent<RectTransform>();
            safeRt.SetParent(parent, false);
            GothicUIBuilder.StretchFill(safeRt);
            safeObj.AddComponent<SafeAreaFitter>();
            return safeRt;
        }

        private void OnQuitClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.QuitGame();
            }
        }

        private static string FormatTime(float seconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int mins = totalSeconds / 60;
            int secs = totalSeconds % 60;
            return string.Format("{0:00}:{1:00}", mins, secs);
        }

        private static void SetImageAlpha(Image img, float alpha)
        {
            if (img == null)
            {
                return;
            }
            Color c = img.color;
            c.a = alpha;
            img.color = c;
        }
    }
}
