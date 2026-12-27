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
            public Image GlowWash;
            public Text LabelText;
            public bool IsEvolved;
        }

        private sealed class RareCoreChipView
        {
            public GameObject Root;
            public Image BorderImage;
            public Image IconOuter;
            public Image IconInner;
            public Text LabelText;
        }

        private sealed class SinHeroCardView
        {
            public SinHeroType HeroType;
            public GameObject Root;
            public RectTransform Rect;
            public Button Button;
            public Image BorderImage;
            public Image FillImage;
            public Image TopStripe;
            public Image GlowWash;
            public Image CrestPip;
            public Text NameText;
            public Text SinTitleText;
            public Image WeaponBg;
            public Text WeaponText;
            public Image StatusBg;
            public Text StatusText;
        }

        private sealed class UpgradeCardView
        {
            public GameObject Root;
            public Button Button;
            public Image BorderImage;
            public Image TopStripe;
            public Image EvolutionGlowWash;
            public Image CrestOuter;
            public Image TagBg;
            public Text TagText;
            public Text TitleText;
            public Text LevelText;
            public Text DescriptionText;
            public Image HotkeyBorder;
            public Text HotkeyText;
            public bool IsEvolutionCard;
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
            WeaponType.CursedFlame,
            WeaponType.BloodChains,
            WeaponType.FrostMire
        };

        private static readonly RelicType[] AllRelicTypes =
        {
            RelicType.VampiricChalice,
            RelicType.ShadowBoots,
            RelicType.ExecutionerSeal,
            RelicType.HourglassOfAsh,
            RelicType.SoulMagnet
        };

        private static readonly Color GoldActionFill = new Color(0.41f, 0.27f, 0.05f, 0.98f);
        private static readonly Color LockedActionFill = new Color(0.18f, 0.13f, 0.20f, 0.96f);
        private static readonly Color EndlessButtonFill = new Color(0.30f, 0.08f, 0.42f, 0.98f);
        private static readonly Color GreedPillBg = new Color(0.38f, 0.10f, 0.09f, 0.94f);
        private static readonly Color NormalDiffPillBg = new Color(0.11f, 0.09f, 0.16f, 0.88f);

        private Canvas _mainCanvas;
        private RectTransform _hudSafeAreaRect;
        private bool _isInitialized;
        private bool _isSubscribed;

        // Top-level screen & modal roots (all 9 GameState modes)
        private GameObject _titlePanel;
        private GameObject _hudPanel;
        private GameObject _levelUpPanel;
        private GameObject _shrinePanel;
        private GameObject _chestPanel;
        private GameObject _stageClearPanel;
        private GameObject _pausePanel;
        private GameObject _summaryPanel;

        // Title Screen — 7 Deadly Sins Hero Selector + Silver Wallet
        private RectTransform _titleSilverRect;
        private Image _titleSilverBorder;
        private Text _titleSilverText;
        private float _titleSilverPopScale = 1f;
        private readonly List<SinHeroCardView> _heroCards = new List<SinHeroCardView>(7);
        private Image _heroDetailsBorder;
        private Image _heroDetailsStripe;
        private Text _heroDetailsHeaderText;
        private Text _heroDetailsPassiveText;
        private Button _titlePrimaryButton;
        private Image _titlePrimaryBorder;
        private Text _titlePrimaryButtonLabel;
        private Text _titleMuteButtonLabel;
        private SinHeroType _previewedHero = SinHeroType.Wrath;

        // Gameplay HUD — Vitals & Sin Emblem
        private Image _hudHeroStripe;
        private Image _hudLevelBadgeBorder;
        private Text _hudHeroNameText;
        private Text _hudDashHintText;
        private Image _hpBarFill;
        private Image _hpBarBorder;
        private Text _hpValueText;
        private Text _levelNumberText;
        private Image _dashBarFill;
        private Text _dashStatusText;

        // Gameplay HUD — Top-Center Stage, Timer, Difficulty/Greed & Boss Bar
        private Text _stageText;
        private Text _timerText;
        private Image _difficultyPillBg;
        private Text _difficultyText;
        private GameObject _bossBarRoot;
        private Image _bossHpFill;
        private Text _bossNameText;
        private Text _bossHpValueText;

        // Gameplay HUD — Top-Right Silver, Kills, Buttons & Combo
        private RectTransform _hudSilverRect;
        private Text _hudSilverText;
        private float _hudSilverPopScale = 1f;
        private Text _killCountText;
        private Text _hudMuteButtonLabel;

        // Gameplay HUD — Bottom EXP Bar & Live Shrine/Portal Interaction Progress
        private Image _expBarFill;
        private Text _expBarText;
        private GameObject _interactProgressRoot;
        private Image _interactProgressBorder;
        private Image _interactProgressFill;
        private Text _interactProgressLabel;
        private float _targetInteractFill;
        private Color _interactAccentColor = new Color(0.18f, 0.96f, 0.78f, 1f);

        // Gameplay HUD — 2.5D Off-Screen Edge Compass Beacon Pointer
        private GameObject _compassRoot;
        private RectTransform _compassRect;
        private RectTransform _compassArrowPivot;
        private Image _compassArrowImage;
        private Image _compassBorderImage;
        private Text _compassLabelText;

        private MobileTouchControls _mobileTouchControls;

        // Loadout chips (pre-allocated pools: 7 Weapons, 5 Relics, 7 Rare Cores)
        private readonly List<LoadoutChipView> _weaponChips = new List<LoadoutChipView>(7);
        private readonly List<LoadoutChipView> _relicChips = new List<LoadoutChipView>(5);
        private readonly List<RareCoreChipView> _rareCoreChips = new List<RareCoreChipView>(7);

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

        // Shrine Blessing modal
        private Text _shrineHeaderText;
        private Text _shrineSubtitleText;
        private readonly UpgradeCardView[] _shrineCards = new UpgradeCardView[3];
        private int _activeShrineOfferCount;
        private float _shrineOpenedUnscaledTime;

        // Treasure Chest Rare Core modal
        private RectTransform _chestMedallionRect;
        private Image _chestBoxBorder;
        private Image _chestMedallionOuter;
        private Image _chestMedallionInner;
        private Text _chestCoreCrestText;
        private Text _chestCoreTitleText;
        private Text _chestCoreStackText;
        private Text _chestCoreDescText;
        private float _chestOpenedUnscaledTime;

        // Stage 3 Clear — Victory vs Endless modal
        private Text _stageClearStatsText;
        private float _stageClearOpenedUnscaledTime;

        // Pause modal
        private Text _pauseStatsLeftText;
        private Text _pauseStatsRightText;
        private Text _pauseMuteButtonLabel;
        private Text _pauseTouchPadButtonLabel;

        // Victory / Game Over summary modal
        private Image _summaryBoxBorder;
        private Text _summaryTitleText;
        private Text _summarySubtitleText;
        private readonly SummaryRowView[] _summaryRows = new SummaryRowView[7];

        // Runtime animation & telemetry state
        private float _targetHpFill = 1f;
        private float _targetBossHpFill = 1f;
        private float _targetExpFill;
        private float _currentHpRatio = 1f;
        private bool _isBossActive;
        private int _currentStageNumber = 1;
        private string _currentStageName = "MOONLIT CATHEDRAL";
        private bool _isCurrentStageEndless;
        private float _currentDifficultyMult = 1f;
        private int _currentGreedStacks;
        private int _currentRunSilver;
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

            _previewedHero = MetaProgressionManager.SelectedHero;

            BuildHudScreen(_mainCanvas.transform);
            BuildTitleScreen(_mainCanvas.transform);
            BuildLevelUpModal(_mainCanvas.transform);
            BuildShrineModal(_mainCanvas.transform);
            BuildChestModal(_mainCanvas.transform);
            BuildStageClearModal(_mainCanvas.transform);
            BuildPauseModal(_mainCanvas.transform);
            BuildSummaryModal(_mainCanvas.transform);

            _isInitialized = true;
            SubscribeEvents();

            _lastKnownMuteState = ProceduralAudioManager.Instance != null && ProceduralAudioManager.Instance.IsMuted;
            RefreshMuteLabels(_lastKnownMuteState);
            RefreshTouchToggleLabel();
            RefreshTitleHeroSelector();
            RefreshSilverDisplays(MetaProgressionManager.BankedSilver, 0, false);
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

            _isBossActive = false;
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
            _targetInteractFill = 0f;

            if (_interactProgressRoot != null)
            {
                _interactProgressRoot.SetActive(false);
            }
            if (_interactProgressFill != null)
            {
                _interactProgressFill.fillAmount = 0f;
            }
            if (_compassRoot != null)
            {
                _compassRoot.SetActive(false);
            }

            SinHeroConfig heroCfg = SinHeroData.GetConfig(MetaProgressionManager.SelectedHero);
            RefreshHudHeroEmblem(heroCfg);

            if (_hpBarFill != null) _hpBarFill.fillAmount = 1f;
            if (_hpBarBorder != null) _hpBarBorder.color = GothicUIBuilder.AntiqueGold;
            if (_hpValueText != null)
            {
                int baseHp = Mathf.RoundToInt(heroCfg.BaseMaxHealth);
                _hpValueText.text = string.Format("{0} / {1}", baseHp, baseHp);
            }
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

            _currentStageNumber = 1;
            _currentStageName = "MOONLIT CATHEDRAL";
            _isCurrentStageEndless = false;
            RefreshStageHeader();

            if (_timerText != null)
            {
                _timerText.text = "00:00 / 02:00";
                _timerText.color = GothicUIBuilder.ParchmentIvory;
            }

            _currentDifficultyMult = 1f;
            _currentGreedStacks = 0;
            RefreshDifficultyPill();

            _currentRunSilver = 0;
            _hudSilverPopScale = 1f;
            if (_hudSilverRect != null)
            {
                _hudSilverRect.localScale = Vector3.one;
            }
            RefreshSilverDisplays(MetaProgressionManager.BankedSilver, 0, false);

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
            RefreshRareCoreChips();
        }

        private void Update()
        {
            if (!_isInitialized)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            float unscaledNow = Time.unscaledTime;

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

            // Smooth Shrine Charge / Portal Progress bar interpolation & pulsing rim
            if (_interactProgressRoot != null && _interactProgressRoot.activeSelf)
            {
                if (_interactProgressFill != null)
                {
                    _interactProgressFill.fillAmount = Mathf.MoveTowards(_interactProgressFill.fillAmount, _targetInteractFill, dt * 4.5f);
                }
                if (_interactProgressBorder != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(unscaledNow * 7.0f);
                    _interactProgressBorder.color = Color.Lerp(_interactAccentColor, GothicUIBuilder.HolyGold, pulse * 0.45f);
                }
            }

            // Silver badge scale-pop decay
            if (_hudSilverPopScale > 1.001f && _hudSilverRect != null)
            {
                _hudSilverPopScale = Mathf.MoveTowards(_hudSilverPopScale, 1f, dt * 2.4f);
                _hudSilverRect.localScale = new Vector3(_hudSilverPopScale, _hudSilverPopScale, 1f);
            }
            if (_titleSilverPopScale > 1.001f && _titleSilverRect != null)
            {
                _titleSilverPopScale = Mathf.MoveTowards(_titleSilverPopScale, 1f, dt * 2.4f);
                _titleSilverRect.localScale = new Vector3(_titleSilverPopScale, _titleSilverPopScale, 1f);
            }

            // Subtle low-HP border pulse & evolved weapon radiant gold pulse
            if (_hudPanel != null && _hudPanel.activeSelf)
            {
                if (_hpBarBorder != null)
                {
                    if (_currentHpRatio <= 0.30f && _currentHpRatio > 0f)
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(unscaledNow * 7.5f);
                        _hpBarBorder.color = Color.Lerp(GothicUIBuilder.DriedCrimson, GothicUIBuilder.BloodGlow, pulse);
                    }
                    else
                    {
                        _hpBarBorder.color = GothicUIBuilder.AntiqueGold;
                    }
                }

                float evoPulse = 0.5f + 0.5f * Mathf.Sin(unscaledNow * 5.2f);
                Color evoBorderCol = Color.Lerp(GothicUIBuilder.AntiqueGold, GothicUIBuilder.HolyGold, 0.45f + 0.55f * evoPulse);
                for (int i = 0; i < _weaponChips.Count; i++)
                {
                    LoadoutChipView chip = _weaponChips[i];
                    if (chip != null && chip.Root != null && chip.Root.activeSelf && chip.IsEvolved && chip.BorderImage != null)
                    {
                        chip.BorderImage.color = evoBorderCol;
                    }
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
                    float firePulse = 0.5f + 0.5f * Mathf.Sin(unscaledNow * 8.5f);
                    float baseWash = _currentComboStreak >= 50 ? 0.24f : (_currentComboStreak >= 25 ? 0.18f : 0.12f);
                    SetImageAlpha(_comboGlowWash, baseWash + 0.09f * firePulse);
                }
            }

            // Banner announcement animation
            UpdateBanner(dt);

            GameState currentState = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.Title;

            // 2.5D Off-Screen Edge Compass Pointer for Portals, Chests & Shrines
            if (currentState == GameState.Playing)
            {
                UpdateCompassBeacon(unscaledNow);
            }
            else if (_compassRoot != null && _compassRoot.activeSelf)
            {
                _compassRoot.SetActive(false);
            }

            // Desktop touch controls preview toggle ([T] while playing)
            if (!Application.isMobilePlatform
                && currentState == GameState.Playing
                && Input.GetKeyDown(KeyCode.T))
            {
                MobileInputBridge.ToggleDesktopTouchPreview();
                RefreshTouchControlsVisibility(true);
            }

            // Modal alive animations + keyboard hotkeys
            if (currentState == GameState.LevelUp)
            {
                float cardPulse = 0.5f + 0.5f * Mathf.Sin(unscaledNow * 6.0f);
                for (int i = 0; i < _upgradeCards.Length; i++)
                {
                    UpgradeCardView card = _upgradeCards[i];
                    if (card != null && card.Root != null && card.Root.activeSelf && card.IsEvolutionCard)
                    {
                        card.BorderImage.color = Color.Lerp(GothicUIBuilder.HolyGold, Color.white, cardPulse * 0.35f);
                        if (card.EvolutionGlowWash != null)
                        {
                            SetImageAlpha(card.EvolutionGlowWash, 0.14f + 0.12f * cardPulse);
                        }
                    }
                }

                if (unscaledNow - _levelUpOpenedUnscaledTime >= 0.12f && GameManager.Instance != null)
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
            else if (currentState == GameState.ShrineChoice)
            {
                if (unscaledNow - _shrineOpenedUnscaledTime >= 0.12f && GameManager.Instance != null)
                {
                    if ((Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) && _activeShrineOfferCount >= 1)
                    {
                        GameManager.Instance.SelectShrineOption(0);
                    }
                    else if ((Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) && _activeShrineOfferCount >= 2)
                    {
                        GameManager.Instance.SelectShrineOption(1);
                    }
                    else if ((Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) && _activeShrineOfferCount >= 3)
                    {
                        GameManager.Instance.SelectShrineOption(2);
                    }
                }
            }
            else if (currentState == GameState.ChestReward)
            {
                if (_chestMedallionRect != null)
                {
                    float pulseScale = 1.0f + 0.055f * Mathf.Sin(unscaledNow * 5.0f);
                    _chestMedallionRect.localScale = new Vector3(pulseScale, pulseScale, 1f);
                }

                if (unscaledNow - _chestOpenedUnscaledTime >= 0.15f && GameManager.Instance != null)
                {
                    if (Input.GetKeyDown(KeyCode.Space)
                        || Input.GetKeyDown(KeyCode.Return)
                        || Input.GetKeyDown(KeyCode.Alpha1)
                        || Input.GetKeyDown(KeyCode.Keypad1))
                    {
                        GameManager.Instance.ClaimChestRewardAndResume();
                    }
                }
            }
            else if (currentState == GameState.StageClear)
            {
                if (unscaledNow - _stageClearOpenedUnscaledTime >= 0.18f && GameManager.Instance != null)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1)
                        || Input.GetKeyDown(KeyCode.Keypad1)
                        || Input.GetKeyDown(KeyCode.Space))
                    {
                        GameManager.Instance.EnterEndlessMode();
                    }
                    else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                    {
                        GameManager.Instance.TriggerVictory();
                    }
                }
            }
        }

        // =====================================================================
        // Event Subscriptions (Strict Symmetry)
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

            // v0.3.0 Events
            GameEvents.OnStageChanged += HandleStageChanged;
            GameEvents.OnSilverChanged += HandleSilverChanged;
            GameEvents.OnDifficultyChanged += HandleDifficultyChanged;
            GameEvents.OnShrineOffered += HandleShrineOffered;
            GameEvents.OnChestRewarded += HandleChestRewarded;
            GameEvents.OnWeaponEvolved += HandleWeaponEvolved;
            GameEvents.OnHeroSelected += HandleHeroSelected;
            GameEvents.OnInteractableProgress += HandleInteractableProgress;
            GameEvents.OnRareCoresChanged += HandleRareCoresChanged;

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

            // v0.3.0 Events
            GameEvents.OnStageChanged -= HandleStageChanged;
            GameEvents.OnSilverChanged -= HandleSilverChanged;
            GameEvents.OnDifficultyChanged -= HandleDifficultyChanged;
            GameEvents.OnShrineOffered -= HandleShrineOffered;
            GameEvents.OnChestRewarded -= HandleChestRewarded;
            GameEvents.OnWeaponEvolved -= HandleWeaponEvolved;
            GameEvents.OnHeroSelected -= HandleHeroSelected;
            GameEvents.OnInteractableProgress -= HandleInteractableProgress;
            GameEvents.OnRareCoresChanged -= HandleRareCoresChanged;

            _isSubscribed = false;
        }

        // =====================================================================
        // Event Handlers
        // =====================================================================

        private void HandleGameStateChanged(GameState state)
        {
            ApplyGameStateVisibility(state);

            if (state == GameState.Title)
            {
                _previewedHero = MetaProgressionManager.SelectedHero;
                RefreshSilverDisplays(MetaProgressionManager.BankedSilver, 0, false);
                RefreshTitleHeroSelector();
            }
            else if (state == GameState.Paused)
            {
                RefreshPauseStats();
                RefreshTouchToggleLabel();
            }
            else if (state == GameState.Playing)
            {
                RefreshLoadoutChips();
                RefreshRareCoreChips();
            }
            else if (state == GameState.StageClear)
            {
                _stageClearOpenedUnscaledTime = Time.unscaledTime;
                RefreshStageClearSnapshot();
            }
            else if (state == GameState.ShrineChoice)
            {
                _shrineOpenedUnscaledTime = Time.unscaledTime;
            }
            else if (state == GameState.ChestReward)
            {
                _chestOpenedUnscaledTime = Time.unscaledTime;
            }
        }

        private void HandleRunStarted()
        {
            RefreshHudHeroEmblem(SinHeroData.GetConfig(MetaProgressionManager.SelectedHero));
            RefreshLoadoutChips();
            RefreshRareCoreChips();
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
                    PopulateUpgradeCard(card, options[i], i, false);
                }
                else
                {
                    card.Root.SetActive(false);
                }
            }

            ApplyGameStateVisibility(GameState.LevelUp);
        }

        private void HandleShrineOffered(ShrineType shrineType, List<UpgradeOption> options)
        {
            if (_shrineHeaderText != null)
            {
                _shrineHeaderText.text = "SHRINE BLESSING";
            }

            if (_shrineSubtitleText != null)
            {
                string shrineLabel = ResolveShrineTitle(shrineType);
                _shrineSubtitleText.text = MobileInputBridge.ShouldShowTouchControlsByDefault()
                    ? string.Format("{0}   •   TAP A BOON TO CLAIM", shrineLabel)
                    : string.Format("{0}   •   CLICK A BOON OR PRESS  [1]  [2]  [3]", shrineLabel);
            }

            _activeShrineOfferCount = options != null ? Mathf.Min(options.Count, _shrineCards.Length) : 0;
            _shrineOpenedUnscaledTime = Time.unscaledTime;

            for (int i = 0; i < _shrineCards.Length; i++)
            {
                UpgradeCardView card = _shrineCards[i];
                if (card == null || card.Root == null)
                {
                    continue;
                }

                if (i < _activeShrineOfferCount && options[i] != null)
                {
                    card.Root.SetActive(true);
                    PopulateUpgradeCard(card, options[i], i, true);
                }
                else
                {
                    card.Root.SetActive(false);
                }
            }

            ApplyGameStateVisibility(GameState.ShrineChoice);
        }

        private void HandleChestRewarded(RareCoreType coreType, string title, string desc, Color accent)
        {
            RareCoreConfig cfg = RareCoreData.GetConfig(coreType);
            Color resolvedAccent = accent.a > 0.01f ? accent : cfg.AccentColor;
            string resolvedTitle = !string.IsNullOrEmpty(title) ? title : cfg.DisplayName;
            string resolvedDesc = !string.IsNullOrEmpty(desc) ? desc : cfg.Description;
            string shortTag = !string.IsNullOrEmpty(cfg.ShortTag) ? cfg.ShortTag : "COR";

            int stackCount = 1;
            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                stackCount = Mathf.Max(1, PlayerController.Instance.Stats.GetRareCoreCount(coreType));
            }

            if (_chestBoxBorder != null)
            {
                _chestBoxBorder.color = Color.Lerp(GothicUIBuilder.HolyGold, resolvedAccent, 0.35f);
            }
            if (_chestMedallionOuter != null)
            {
                _chestMedallionOuter.color = resolvedAccent;
            }
            if (_chestMedallionInner != null)
            {
                _chestMedallionInner.color = new Color(resolvedAccent.r * 0.25f, resolvedAccent.g * 0.25f, resolvedAccent.b * 0.25f, 0.96f);
            }
            if (_chestCoreCrestText != null)
            {
                _chestCoreCrestText.text = shortTag.ToUpperInvariant();
                _chestCoreCrestText.color = Color.Lerp(resolvedAccent, GothicUIBuilder.ParchmentIvory, 0.55f);
            }
            if (_chestCoreTitleText != null)
            {
                _chestCoreTitleText.text = resolvedTitle.ToUpperInvariant();
                _chestCoreTitleText.color = GothicUIBuilder.HolyGold;
            }
            if (_chestCoreStackText != null)
            {
                _chestCoreStackText.text = string.Format("RARE PASSIVE CORE   •   STACK x{0}", stackCount);
                _chestCoreStackText.color = Color.Lerp(resolvedAccent, GothicUIBuilder.ParchmentIvory, 0.40f);
            }
            if (_chestCoreDescText != null)
            {
                _chestCoreDescText.text = resolvedDesc;
            }

            _chestOpenedUnscaledTime = Time.unscaledTime;
            RefreshRareCoreChips();
            ApplyGameStateVisibility(GameState.ChestReward);
        }

        private void HandleStageChanged(int stageNumber, string stageName, bool isEndless)
        {
            _currentStageNumber = Mathf.Max(1, stageNumber);
            _isCurrentStageEndless = isEndless;
            _currentStageName = !string.IsNullOrEmpty(stageName)
                ? stageName.ToUpperInvariant()
                : ResolveFallbackStageName(_currentStageNumber);
            _isBossActive = false;

            if (_bossBarRoot != null)
            {
                _bossBarRoot.SetActive(false);
            }

            RefreshStageHeader();
        }

        private void HandleSilverChanged(int totalBankedSilver, int runSilver)
        {
            bool gainedRunSilver = runSilver > _currentRunSilver;
            _currentRunSilver = Mathf.Max(0, runSilver);
            RefreshSilverDisplays(totalBankedSilver, _currentRunSilver, gainedRunSilver);

            if (_titlePanel != null && _titlePanel.activeSelf)
            {
                RefreshTitleHeroSelector();
            }
        }

        private void HandleDifficultyChanged(float difficultyMult, int greedStacks)
        {
            _currentDifficultyMult = Mathf.Max(0.5f, difficultyMult);
            _currentGreedStacks = Mathf.Max(0, greedStacks);
            RefreshDifficultyPill();
        }

        private void HandleWeaponEvolved(WeaponType weaponType, string evolvedName)
        {
            RefreshLoadoutChips();
        }

        private void HandleHeroSelected(SinHeroType hero)
        {
            _previewedHero = hero;
            RefreshHudHeroEmblem(SinHeroData.GetConfig(hero));
            RefreshTitleHeroSelector();
        }

        private void HandleInteractableProgress(string label, float progress01, Color accent)
        {
            if (_interactProgressRoot == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(label))
            {
                _targetInteractFill = 0f;
                if (_interactProgressFill != null)
                {
                    _interactProgressFill.fillAmount = 0f;
                }
                _interactProgressRoot.SetActive(false);
                return;
            }

            float clamped = Mathf.Clamp01(progress01);
            _targetInteractFill = clamped;
            _interactAccentColor = accent.a > 0.01f ? accent : MaterialPalette.ShrineTealColor;

            if (!_interactProgressRoot.activeSelf)
            {
                _interactProgressRoot.SetActive(true);
                if (_interactProgressFill != null)
                {
                    _interactProgressFill.fillAmount = clamped;
                }
            }

            if (_interactProgressFill != null)
            {
                _interactProgressFill.color = _interactAccentColor;
            }
            if (_interactProgressLabel != null)
            {
                int pct = Mathf.RoundToInt(clamped * 100f);
                _interactProgressLabel.text = string.Format("{0}  {1}%", label.ToUpperInvariant(), pct);
            }
        }

        private void HandleRareCoresChanged()
        {
            RefreshRareCoreChips();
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
            if (_timerText == null)
            {
                return;
            }

            if (_isBossActive)
            {
                _timerText.text = "BOSS ACTIVE!";
                _timerText.color = GothicUIBuilder.BloodGlow;
                return;
            }

            float displayElapsed = elapsedSec;
            float displayTarget = targetSec;

            if (GameManager.Instance != null && GameManager.Instance.StageBossSpawnTime > 1f)
            {
                displayElapsed = GameManager.Instance.StageElapsedTime;
                displayTarget = GameManager.Instance.StageBossSpawnTime;
            }

            _timerText.text = string.Format("{0} / {1}", FormatTime(displayElapsed), FormatTime(displayTarget));
            bool isNearBoss = displayTarget > 0f && displayElapsed >= displayTarget - 10f;
            _timerText.color = isNearBoss ? GothicUIBuilder.BloodGlow : GothicUIBuilder.ParchmentIvory;
        }

        private void HandleBossSpawned(string bossName, float currentHp, float maxHp)
        {
            _isBossActive = true;
            if (_timerText != null)
            {
                _timerText.text = "BOSS ACTIVE!";
                _timerText.color = GothicUIBuilder.BloodGlow;
            }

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
            _isBossActive = false;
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
            RefreshRareCoreChips();
        }

        private void HandleWaveChanged(int waveIndex)
        {
            // Stage header stays crisp; refresh difficulty pill in case wave escalated intensity
            RefreshDifficultyPill();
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

        // =====================================================================
        // A. Title Screen — Interactive 7 Deadly Sins Selector & Silver Wallet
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

            // Atmospheric radial vignette framing the live 3D courtyard & orbiting camera
            Image vignette = GothicUIBuilder.CreateImage(
                panelRt,
                "TitleVignette",
                GothicUIBuilder.GetVignetteSprite(),
                new Color(0.031f, 0.020f, 0.047f, 0.84f),
                false);
            GothicUIBuilder.StretchFill(vignette.rectTransform);

            RectTransform titleSafeRt = CreateSafeAreaContainer(panelRt, "TitleSafeAreaRoot");

            // -----------------------------------------------------------------
            // TOP-RIGHT: Gleaming Persistent Silver Bank Badge
            // -----------------------------------------------------------------
            RectTransform silverBox = GothicUIBuilder.CreateBorderedBox(
                titleSafeRt,
                "TitleSilverWallet",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.HolyGold,
                2.5f,
                new Vector2(246f, 52f));
            GothicUIBuilder.SetRect(
                silverBox,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, -20f),
                new Vector2(246f, 52f));
            silverBox.GetComponent<Image>().raycastTarget = false;
            _titleSilverRect = silverBox;
            _titleSilverBorder = silverBox.GetComponent<Image>();

            Image walletCrest = GothicUIBuilder.CreateImage(silverBox, "SilverCrest", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.HolyGold, false);
            GothicUIBuilder.SetRect(walletCrest.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(24f, 0f), new Vector2(18f, 18f));

            Image walletCore = GothicUIBuilder.CreateImage(walletCrest.transform, "SilverCrestCore", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.ParchmentIvory, false);
            GothicUIBuilder.SetRect(walletCore.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f));

            _titleSilverText = GothicUIBuilder.CreateText(
                silverBox,
                "TitleSilverText",
                "SILVER: 0",
                20,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _titleSilverText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(20f, 0f),
                new Vector2(-54f, 0f));

            // -----------------------------------------------------------------
            // UPPER-CENTER: Compact Grand Header (leaves center clear for 3D Hero!)
            // -----------------------------------------------------------------
            Image headerVeil = GothicUIBuilder.CreateImage(
                titleSafeRt,
                "TitleHeaderVeil",
                GothicUIBuilder.GetVerticalBandSprite(),
                new Color(0.035f, 0.024f, 0.055f, 0.62f),
                false);
            GothicUIBuilder.SetRect(
                headerVeil.rectTransform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -6f),
                new Vector2(900f, 200f));

            Text eyebrow = GothicUIBuilder.CreateText(
                titleSafeRt,
                "Eyebrow",
                "BLOOD ECLIPSE CHRONICLE",
                15,
                GothicUIBuilder.AntiqueGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                eyebrow.rectTransform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -14f),
                new Vector2(560f, 24f));

            RectTransform topDiv = GothicUIBuilder.CreateDivider(titleSafeRt, "TitleTopDivider", 480f, GothicUIBuilder.AntiqueGold);
            GothicUIBuilder.SetRect(topDiv, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(480f, 14f));

            Text titleText = GothicUIBuilder.CreateText(
                titleSafeRt,
                "MainTitle",
                "ASHEN SANCTUM",
                68,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                titleText.rectTransform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -52f),
                new Vector2(920f, 82f));
            Outline titleOutline = titleText.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0.38f, 0.09f, 0.14f, 0.88f);
            titleOutline.effectDistance = new Vector2(2f, -2f);

            Text subtitle = GothicUIBuilder.CreateText(
                titleSafeRt,
                "Subtitle",
                "v0.3.0 — SEVEN DEADLY SINS",
                20,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                subtitle.rectTransform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -134f),
                new Vector2(720f, 30f));

            RectTransform botDiv = GothicUIBuilder.CreateDivider(titleSafeRt, "TitleBottomDivider", 410f, GothicUIBuilder.DriedCrimson);
            GothicUIBuilder.SetRect(botDiv, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -172f), new Vector2(410f, 14f));

            // -----------------------------------------------------------------
            // LOWER-CENTER: 7 Deadly Sins Roster Strip + Hero Details + Action Dock
            // (Bottom-anchored so iPhone SafeArea never clips or overlaps header!)
            // -----------------------------------------------------------------
            Text rosterHeader = GothicUIBuilder.CreateText(
                titleSafeRt,
                "HeroRosterHeader",
                "CHOOSE YOUR SIN CHAMPION",
                14,
                GothicUIBuilder.AntiqueGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                rosterHeader.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 358f),
                new Vector2(560f, 22f));

            // Horizontal row of 7 compact Gothic Sin Cards (168x136, 12px gap -> 1248px total width)
            _heroCards.Clear();
            SinHeroType[] allHeroes = SinHeroData.AllHeroes;
            const float cardW = 168f;
            const float cardH = 136f;
            const float cardGap = 12f;
            float totalRowWidth = allHeroes.Length * cardW + (allHeroes.Length - 1) * cardGap;
            float startX = -totalRowWidth * 0.5f + cardW * 0.5f;

            for (int i = 0; i < allHeroes.Length; i++)
            {
                float xPos = startX + i * (cardW + cardGap);
                SinHeroCardView cardView = BuildSinHeroCard(
                    titleSafeRt,
                    allHeroes[i],
                    new Vector2(xPos, 286f),
                    new Vector2(cardW, cardH));
                _heroCards.Add(cardView);
            }

            // Selected Sin Details Strip directly beneath Hero Cards
            RectTransform detailsBox = GothicUIBuilder.CreateBorderedBox(
                titleSafeRt,
                "HeroDetailsStrip",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.AntiqueGold,
                2.5f,
                new Vector2(totalRowWidth, 78f));
            GothicUIBuilder.SetRect(
                detailsBox,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 130f),
                new Vector2(totalRowWidth, 78f));
            detailsBox.GetComponent<Image>().raycastTarget = false;
            _heroDetailsBorder = detailsBox.GetComponent<Image>();

            _heroDetailsStripe = GothicUIBuilder.CreateImage(
                detailsBox,
                "HeroDetailsStripe",
                GothicUIBuilder.GetWhiteSprite(),
                GothicUIBuilder.BloodGlow,
                false);
            GothicUIBuilder.SetRect(
                _heroDetailsStripe.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0.5f),
                new Vector2(3f, 0f),
                new Vector2(7f, -6f));

            _heroDetailsHeaderText = GothicUIBuilder.CreateText(
                detailsBox,
                "HeroDetailsHeader",
                "IRA — SIN OF WRATH   •   STARTING WEAPON: BLOOD SCYTHE",
                17,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _heroDetailsHeaderText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(6f, -10f),
                new Vector2(-42f, 28f));

            _heroDetailsPassiveText = GothicUIBuilder.CreateText(
                detailsBox,
                "HeroDetailsPassive",
                "PASSIVE: BLOOD BERSERK",
                16,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleLeft,
                FontStyle.Normal);
            GothicUIBuilder.SetRect(
                _heroDetailsPassiveText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(6f, 10f),
                new Vector2(-42f, 28f));

            // Primary Action Row (Sound | DESCEND / UNLOCK | Quit)
            bool showQuitButton = true;
#if UNITY_IOS
            showQuitButton = false;
#else
            if (Application.platform == RuntimePlatform.IPhonePlayer)
            {
                showQuitButton = false;
            }
#endif

            _titlePrimaryButton = GothicUIBuilder.CreateGothicButton(
                titleSafeRt,
                "PrimaryHeroActionButton",
                "DESCEND AS IRA",
                new Vector2(430f, 58f),
                GothicUIBuilder.ButtonCrimsonFill,
                GothicUIBuilder.HolyGold,
                OnTitlePrimaryActionClicked);
            GothicUIBuilder.SetRect(
                _titlePrimaryButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 58f),
                new Vector2(430f, 58f));
            _titlePrimaryBorder = _titlePrimaryButton.GetComponent<Image>();
            _titlePrimaryButtonLabel = _titlePrimaryButton.GetComponentInChildren<Text>();

            Button muteBtn = GothicUIBuilder.CreateGothicButton(
                titleSafeRt,
                "TitleSoundButton",
                "SOUND: ON",
                new Vector2(180f, 48f),
                GothicUIBuilder.ButtonDarkFill,
                GothicUIBuilder.MutedGold,
                OnToggleMuteClicked);
            GothicUIBuilder.SetRect(
                muteBtn.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(-326f, 63f),
                new Vector2(180f, 48f));
            _titleMuteButtonLabel = muteBtn.GetComponentInChildren<Text>();

            if (showQuitButton)
            {
                Button quitBtn = GothicUIBuilder.CreateGothicButton(
                    titleSafeRt,
                    "TitleQuitButton",
                    "QUIT",
                    new Vector2(180f, 48f),
                    GothicUIBuilder.ButtonDarkFill,
                    GothicUIBuilder.MutedGold,
                    OnQuitClicked);
                GothicUIBuilder.SetRect(
                    quitBtn.GetComponent<RectTransform>(),
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(326f, 63f),
                    new Vector2(180f, 48f));
            }

            // Compact Bottom Controls Hint Bar
            RectTransform controlsBox = GothicUIBuilder.CreateBorderedBox(
                titleSafeRt,
                "ControlsGuideBar",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                1.5f,
                new Vector2(totalRowWidth, 36f));
            GothicUIBuilder.SetRect(
                controlsBox,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 12f),
                new Vector2(totalRowWidth, 36f));
            controlsBox.GetComponent<Image>().raycastTarget = false;

            string controlsHint = MobileInputBridge.ShouldShowTouchControlsByDefault()
                ? "<color=#FFD166>DRAG LEFT:</color> Move   •   <color=#3BF4FB>TAP DASH:</color> Shadow Dash   •   <color=#E01E37>AUTO-FIRE WEAPONS</color>   •   <color=#2EF5C7>CHARGE SHRINES & OPEN CHESTS</color>"
                : "<color=#FFD166>[WASD/ARROWS]</color> Move   •   <color=#3BF4FB>[SPACE/SHIFT]</color> Dash   •   <color=#E01E37>[AUTO]</color> Weapons   •   <color=#FFD166>[1/2/3]</color> Blessings   •   <color=#EDE3CC>[ESC]</color> Pause   •   <color=#EDE3CC>[M]</color> SFX   •   <color=#3BF4FB>[T]</color> Touch";

            Text controlsBody = GothicUIBuilder.CreateText(
                controlsBox,
                "ControlsBody",
                controlsHint,
                14,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Normal);
            GothicUIBuilder.SetRect(
                controlsBody.rectTransform,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(-28f, -4f));
        }

        private SinHeroCardView BuildSinHeroCard(Transform parent, SinHeroType heroType, Vector2 bottomAnchoredCenter, Vector2 size)
        {
            SinHeroConfig cfg = SinHeroData.GetConfig(heroType);

            GameObject cardObj = new GameObject("SinCard_" + heroType, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            cardObj.layer = 5;

            RectTransform rt = cardObj.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            GothicUIBuilder.SetRect(
                rt,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0.5f),
                bottomAnchoredCenter,
                size);

            Image borderImg = cardObj.GetComponent<Image>();
            borderImg.sprite = GothicUIBuilder.GetWhiteSprite();
            borderImg.color = cfg.PrimaryColor;
            borderImg.raycastTarget = true;

            Shadow shadow = cardObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.80f);
            shadow.effectDistance = new Vector2(0f, -4f);

            GameObject fillObj = new GameObject("CardFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillObj.layer = 5;
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.SetParent(rt, false);
            GothicUIBuilder.StretchFill(fillRt, 2.5f);

            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = GothicUIBuilder.GetWhiteSprite();
            fillImg.color = Color.white;
            fillImg.raycastTarget = false;

            Image glowWash = GothicUIBuilder.CreateImage(
                rt,
                "GlowWash",
                GothicUIBuilder.GetVerticalBandSprite(),
                new Color(cfg.PrimaryColor.r, cfg.PrimaryColor.g, cfg.PrimaryColor.b, 0.14f),
                false);
            GothicUIBuilder.StretchFill(glowWash.rectTransform, 3f);

            Image topStripe = GothicUIBuilder.CreateImage(
                rt,
                "TopStripe",
                GothicUIBuilder.GetWhiteSprite(),
                cfg.PrimaryColor,
                false);
            GothicUIBuilder.SetRect(
                topStripe.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -2.5f),
                new Vector2(-5f, 7f));

            Image crestPip = GothicUIBuilder.CreateImage(
                rt,
                "CrestPip",
                GothicUIBuilder.GetDiamondSprite(),
                cfg.AccentColor,
                false);
            GothicUIBuilder.SetRect(
                crestPip.rectTransform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -15f),
                new Vector2(9f, 9f));

            Text nameText = GothicUIBuilder.CreateText(
                rt,
                "SinName",
                cfg.DisplayName,
                19,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                nameText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -22f),
                new Vector2(-12f, 26f));

            Text sinTitleText = GothicUIBuilder.CreateText(
                rt,
                "SinTitle",
                heroType.ToString().ToUpperInvariant(),
                11,
                cfg.AccentColor,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                sinTitleText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -47f),
                new Vector2(-12f, 18f));

            // Starting Weapon Tag Pill
            Color weaponColor = WeaponData.GetAccentColor(cfg.StartingWeapon);
            Image weaponBg = GothicUIBuilder.CreateImage(
                rt,
                "WeaponPill",
                GothicUIBuilder.GetWhiteSprite(),
                new Color(weaponColor.r * 0.22f, weaponColor.g * 0.22f, weaponColor.b * 0.22f, 0.90f),
                false);
            GothicUIBuilder.SetRect(
                weaponBg.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 38f),
                new Vector2(148f, 24f));

            Text weaponText = GothicUIBuilder.CreateText(
                weaponBg.transform,
                "WeaponTag",
                GetCompactWeaponName(cfg.StartingWeapon),
                11,
                Color.Lerp(weaponColor, GothicUIBuilder.ParchmentIvory, 0.50f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            // Bottom Status Badge ("SELECTED" / "READY" / "LOCKED • 80 AG")
            Image statusBg = GothicUIBuilder.CreateImage(
                rt,
                "StatusPill",
                GothicUIBuilder.GetWhiteSprite(),
                new Color(0.08f, 0.06f, 0.11f, 0.94f),
                false);
            GothicUIBuilder.SetRect(
                statusBg.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 9f),
                new Vector2(148f, 23f));

            Text statusText = GothicUIBuilder.CreateText(
                statusBg.transform,
                "StatusText",
                "READY",
                11,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            Button btn = cardObj.GetComponent<Button>();
            btn.transition = Selectable.Transition.ColorTint;
            btn.targetGraphic = fillImg;

            ColorBlock cb = btn.colors;
            cb.normalColor = GothicUIBuilder.CardFill;
            cb.highlightedColor = new Color(0.18f, 0.14f, 0.23f, 0.98f);
            cb.pressedColor = new Color(0.24f, 0.17f, 0.16f, 1f);
            cb.selectedColor = cb.highlightedColor;
            cb.fadeDuration = 0.07f;
            btn.colors = cb;

            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            SinHeroType capturedHero = heroType;
            btn.onClick.AddListener(() =>
            {
                GameEvents.RaisePlaySfx(SfxType.ButtonClick, 0.85f);
                OnSinHeroCardClicked(capturedHero);
            });

            SinHeroCardView view = new SinHeroCardView();
            view.HeroType = heroType;
            view.Root = cardObj;
            view.Rect = rt;
            view.Button = btn;
            view.BorderImage = borderImg;
            view.FillImage = fillImg;
            view.TopStripe = topStripe;
            view.GlowWash = glowWash;
            view.CrestPip = crestPip;
            view.NameText = nameText;
            view.SinTitleText = sinTitleText;
            view.WeaponBg = weaponBg;
            view.WeaponText = weaponText;
            view.StatusBg = statusBg;
            view.StatusText = statusText;
            return view;
        }

        private void OnSinHeroCardClicked(SinHeroType hero)
        {
            _previewedHero = hero;
            if (MetaProgressionManager.IsHeroUnlocked(hero))
            {
                MetaProgressionManager.SelectHero(hero);
            }
            else
            {
                RefreshTitleHeroSelector();
            }
        }

        private void OnTitlePrimaryActionClicked()
        {
            if (MetaProgressionManager.IsHeroUnlocked(_previewedHero))
            {
                if (MetaProgressionManager.SelectedHero != _previewedHero)
                {
                    MetaProgressionManager.SelectHero(_previewedHero);
                }
                OnPlayClicked();
                return;
            }

            bool unlocked = MetaProgressionManager.TryUnlockHero(_previewedHero);
            if (unlocked)
            {
                GameEvents.RaisePlaySfx(SfxType.LevelUp, 1.0f);
                _titleSilverPopScale = 1.24f;
                if (_titleSilverRect != null)
                {
                    _titleSilverRect.localScale = new Vector3(_titleSilverPopScale, _titleSilverPopScale, 1f);
                }
                RefreshTitleHeroSelector();
            }
            else
            {
                // Pulse the silver wallet badge gently to draw attention to remaining Silver needed
                _titleSilverPopScale = 1.16f;
                if (_titleSilverRect != null)
                {
                    _titleSilverRect.localScale = new Vector3(_titleSilverPopScale, _titleSilverPopScale, 1f);
                }
                RefreshTitleHeroSelector();
            }
        }

        private void RefreshTitleHeroSelector()
        {
            SinHeroType selectedHero = MetaProgressionManager.SelectedHero;
            int bankedSilver = MetaProgressionManager.BankedSilver;

            for (int i = 0; i < _heroCards.Count; i++)
            {
                SinHeroCardView card = _heroCards[i];
                if (card == null)
                {
                    continue;
                }

                SinHeroConfig cfg = SinHeroData.GetConfig(card.HeroType);
                bool unlocked = MetaProgressionManager.IsHeroUnlocked(card.HeroType);
                bool isActiveSelected = unlocked && card.HeroType == selectedHero;
                bool isFocused = card.HeroType == _previewedHero;

                if (isActiveSelected)
                {
                    card.BorderImage.color = GothicUIBuilder.HolyGold;
                    card.TopStripe.color = cfg.PrimaryColor;
                    card.GlowWash.color = new Color(cfg.PrimaryColor.r, cfg.PrimaryColor.g, cfg.PrimaryColor.b, 0.28f);
                    card.NameText.color = GothicUIBuilder.HolyGold;
                    card.SinTitleText.color = cfg.AccentColor;
                    card.StatusBg.color = new Color(cfg.PrimaryColor.r * 0.42f, cfg.PrimaryColor.g * 0.42f, cfg.PrimaryColor.b * 0.42f, 0.96f);
                    card.StatusText.text = "★ SELECTED";
                    card.StatusText.color = GothicUIBuilder.HolyGold;
                    card.Rect.localScale = new Vector3(1.05f, 1.05f, 1f);
                }
                else if (isFocused)
                {
                    card.BorderImage.color = unlocked ? cfg.PrimaryColor : GothicUIBuilder.HolyGold;
                    card.TopStripe.color = cfg.PrimaryColor;
                    card.GlowWash.color = new Color(cfg.PrimaryColor.r, cfg.PrimaryColor.g, cfg.PrimaryColor.b, 0.22f);
                    card.NameText.color = GothicUIBuilder.ParchmentIvory;
                    card.SinTitleText.color = cfg.AccentColor;
                    if (unlocked)
                    {
                        card.StatusBg.color = new Color(0.10f, 0.24f, 0.22f, 0.95f);
                        card.StatusText.text = "READY";
                        card.StatusText.color = MaterialPalette.ShrineTealColor;
                    }
                    else
                    {
                        bool canAfford = bankedSilver >= cfg.UnlockSilverCost;
                        card.StatusBg.color = canAfford
                            ? new Color(0.36f, 0.24f, 0.05f, 0.96f)
                            : new Color(0.24f, 0.08f, 0.12f, 0.96f);
                        card.StatusText.text = string.Format("LOCKED • {0} AG", cfg.UnlockSilverCost);
                        card.StatusText.color = canAfford ? GothicUIBuilder.HolyGold : GothicUIBuilder.BloodGlow;
                    }
                    card.Rect.localScale = new Vector3(1.04f, 1.04f, 1f);
                }
                else if (unlocked)
                {
                    card.BorderImage.color = Color.Lerp(GothicUIBuilder.MutedGold, cfg.PrimaryColor, 0.38f);
                    card.TopStripe.color = cfg.PrimaryColor;
                    card.GlowWash.color = new Color(cfg.PrimaryColor.r, cfg.PrimaryColor.g, cfg.PrimaryColor.b, 0.09f);
                    card.NameText.color = GothicUIBuilder.ParchmentIvory;
                    card.SinTitleText.color = GothicUIBuilder.AshSilver;
                    card.StatusBg.color = new Color(0.08f, 0.14f, 0.16f, 0.92f);
                    card.StatusText.text = "READY";
                    card.StatusText.color = GothicUIBuilder.AshSilver;
                    card.Rect.localScale = Vector3.one;
                }
                else
                {
                    card.BorderImage.color = new Color(0.30f, 0.25f, 0.35f, 0.85f);
                    card.TopStripe.color = Color.Lerp(cfg.PrimaryColor, Color.gray, 0.45f);
                    card.GlowWash.color = new Color(cfg.PrimaryColor.r, cfg.PrimaryColor.g, cfg.PrimaryColor.b, 0.05f);
                    card.NameText.color = GothicUIBuilder.AshSilver;
                    card.SinTitleText.color = new Color(0.55f, 0.50f, 0.60f, 1f);
                    card.StatusBg.color = new Color(0.12f, 0.07f, 0.11f, 0.94f);
                    card.StatusText.text = string.Format("LOCKED • {0} AG", cfg.UnlockSilverCost);
                    card.StatusText.color = bankedSilver >= cfg.UnlockSilverCost
                        ? GothicUIBuilder.HolyGold
                        : GothicUIBuilder.AntiqueGold;
                    card.Rect.localScale = Vector3.one;
                }

                // Slightly dim card fill for unselected locked cards
                ColorBlock cb = card.Button.colors;
                cb.normalColor = unlocked || isFocused
                    ? GothicUIBuilder.CardFill
                    : new Color(0.068f, 0.055f, 0.085f, 0.96f);
                card.Button.colors = cb;
            }

            // Update Focused Sin Hero Details Strip
            SinHeroConfig previewCfg = SinHeroData.GetConfig(_previewedHero);
            bool previewUnlocked = MetaProgressionManager.IsHeroUnlocked(_previewedHero);

            if (_heroDetailsBorder != null)
            {
                _heroDetailsBorder.color = previewUnlocked
                    ? Color.Lerp(GothicUIBuilder.AntiqueGold, previewCfg.PrimaryColor, 0.65f)
                    : GothicUIBuilder.MutedGold;
            }
            if (_heroDetailsStripe != null)
            {
                _heroDetailsStripe.color = previewCfg.PrimaryColor;
            }

            if (_heroDetailsHeaderText != null)
            {
                string hexPrimary = ColorUtility.ToHtmlStringRGB(previewCfg.PrimaryColor);
                string hexWeapon = ColorUtility.ToHtmlStringRGB(WeaponData.GetAccentColor(previewCfg.StartingWeapon));
                int critPct = Mathf.RoundToInt(previewCfg.BaseCritChance * 100f);
                _heroDetailsHeaderText.text = string.Format(
                    "<color=#{0}>{1}</color> — {2}   •   WEAPON: <color=#{3}>{4}</color>   •   HP {5}  |  SPD {6:F1}  |  CRIT {7}%",
                    hexPrimary,
                    previewCfg.DisplayName,
                    previewCfg.SinTitle,
                    hexWeapon,
                    WeaponData.GetDisplayName(previewCfg.StartingWeapon).ToUpperInvariant(),
                    Mathf.RoundToInt(previewCfg.BaseMaxHealth),
                    previewCfg.BaseMoveSpeed,
                    critPct);
            }

            if (_heroDetailsPassiveText != null)
            {
                string hexAccent = ColorUtility.ToHtmlStringRGB(previewCfg.AccentColor);
                _heroDetailsPassiveText.text = string.Format(
                    "<color=#{0}>PASSIVE [{1}]:</color>  {2}",
                    hexAccent,
                    previewCfg.PassiveName,
                    previewCfg.PassiveDescription);
            }

            // Update Primary CTA Button (Descend vs Unlock vs Need More Silver)
            if (_titlePrimaryButton != null && _titlePrimaryButtonLabel != null && _titlePrimaryBorder != null)
            {
                if (previewUnlocked)
                {
                    _titlePrimaryButtonLabel.text = string.Format("DESCEND AS {0}", previewCfg.DisplayName);
                    _titlePrimaryButtonLabel.color = GothicUIBuilder.ParchmentIvory;
                    _titlePrimaryBorder.color = GothicUIBuilder.HolyGold;
                    SetButtonFillColors(_titlePrimaryButton, GothicUIBuilder.ButtonCrimsonFill, GothicUIBuilder.HolyGold);
                }
                else
                {
                    int cost = previewCfg.UnlockSilverCost;
                    if (bankedSilver >= cost)
                    {
                        _titlePrimaryButtonLabel.text = string.Format("UNLOCK {0} ({1} SILVER)", previewCfg.DisplayName, cost);
                        _titlePrimaryButtonLabel.color = GothicUIBuilder.HolyGold;
                        _titlePrimaryBorder.color = GothicUIBuilder.HolyGold;
                        SetButtonFillColors(_titlePrimaryButton, GoldActionFill, GothicUIBuilder.HolyGold);
                    }
                    else
                    {
                        int missing = Mathf.Max(1, cost - bankedSilver);
                        _titlePrimaryButtonLabel.text = string.Format("NEED {0} MORE SILVER", missing);
                        _titlePrimaryButtonLabel.color = GothicUIBuilder.AshSilver;
                        _titlePrimaryBorder.color = GothicUIBuilder.MutedGold;
                        SetButtonFillColors(_titlePrimaryButton, LockedActionFill, GothicUIBuilder.MutedGold);
                    }
                }
            }
        }

        // =====================================================================
        // B. Upgraded 2.5D Gameplay HUD
        // =====================================================================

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
            RectTransform safeAreaRt = CreateSafeAreaContainer(hudRt, "SafeAreaRoot");
            _hudSafeAreaRect = safeAreaRt;

            // Mobile Touch Controls initialized FIRST inside SafeAreaRoot (behind Pause/Mute buttons)
            _mobileTouchControls = gameObject.AddComponent<MobileTouchControls>();
            _mobileTouchControls.Initialize(safeAreaRt);
            _mobileTouchControls.SetControlsVisible(false);

            // -----------------------------------------------------------------
            // TOP-LEFT: Hero Sin Emblem, Level Badge, HP, Dash, 7 Weapons, 5 Relics, 7 Rare Cores
            // -----------------------------------------------------------------
            RectTransform vitalsBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "VitalsPanel",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                2f,
                new Vector2(410f, 104f));
            GothicUIBuilder.SetRect(
                vitalsBox,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(22f, -18f),
                new Vector2(410f, 104f));
            vitalsBox.GetComponent<Image>().raycastTarget = false;

            _hudHeroStripe = GothicUIBuilder.CreateImage(
                vitalsBox,
                "HeroAccentStripe",
                GothicUIBuilder.GetWhiteSprite(),
                GothicUIBuilder.BloodGlow,
                false);
            GothicUIBuilder.SetRect(
                _hudHeroStripe.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0.5f),
                new Vector2(2f, 0f),
                new Vector2(6f, -4f));

            // Sin Emblem + Level Crest Box
            RectTransform levelBadge = GothicUIBuilder.CreateBorderedBox(
                vitalsBox,
                "LevelBadge",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.AntiqueGold,
                2f,
                new Vector2(82f, 80f));
            GothicUIBuilder.SetRect(
                levelBadge,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(16f, 0f),
                new Vector2(82f, 80f));
            levelBadge.GetComponent<Image>().raycastTarget = false;
            _hudLevelBadgeBorder = levelBadge.GetComponent<Image>();

            _hudHeroNameText = GothicUIBuilder.CreateText(
                levelBadge,
                "HeroSinTag",
                "IRA",
                11,
                GothicUIBuilder.BloodGlow,
                TextAnchor.UpperCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _hudHeroNameText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -5f),
                new Vector2(-6f, 16f));

            Text lvLabel = GothicUIBuilder.CreateText(
                levelBadge,
                "LvHeader",
                "LV.",
                11,
                GothicUIBuilder.AntiqueGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                lvLabel.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -22f),
                new Vector2(0f, 16f));

            _levelNumberText = GothicUIBuilder.CreateText(
                levelBadge,
                "LvValue",
                "1",
                28,
                GothicUIBuilder.HolyGold,
                TextAnchor.LowerCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _levelNumberText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -12f),
                new Vector2(0f, -20f));

            // Crimson HP Bar
            RectTransform hpContainer;
            _hpBarFill = GothicUIBuilder.CreateProgressBar(
                vitalsBox,
                "HealthBar",
                new Vector2(286f, 28f),
                GothicUIBuilder.BarBackground,
                GothicUIBuilder.BloodGlow,
                GothicUIBuilder.AntiqueGold,
                out hpContainer);
            GothicUIBuilder.SetRect(
                hpContainer,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(108f, -15f),
                new Vector2(286f, 28f));
            _hpBarBorder = hpContainer.GetComponent<Image>();

            _hpValueText = GothicUIBuilder.CreateText(
                hpContainer,
                "HealthText",
                "125 / 125",
                15,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            // Shadow Dash Cooldown Bar
            RectTransform dashContainer;
            _dashBarFill = GothicUIBuilder.CreateProgressBar(
                vitalsBox,
                "DashBar",
                new Vector2(286f, 20f),
                GothicUIBuilder.BarBackground,
                GothicUIBuilder.SoulCyan,
                GothicUIBuilder.MutedGold,
                out dashContainer);
            GothicUIBuilder.SetRect(
                dashContainer,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(108f, -51f),
                new Vector2(286f, 20f));

            _dashStatusText = GothicUIBuilder.CreateText(
                dashContainer,
                "DashText",
                "DASH READY",
                12,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            _hudDashHintText = GothicUIBuilder.CreateText(
                vitalsBox,
                "DashHint",
                MobileInputBridge.ShouldShowTouchControlsByDefault()
                    ? "SIN OF WRATH • TAP DASH"
                    : "SIN OF WRATH • [SPACE] DASH",
                11,
                GothicUIBuilder.AshSilver,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _hudDashHintText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(110f, 9f),
                new Vector2(286f, 16f));

            // Loadout Chips Container (7 Weapon chips + 5 Relic chips + 7 Rare Core chips)
            BuildLoadoutChipPool(safeAreaRt);

            // -----------------------------------------------------------------
            // TOP-CENTER: Stage Badge, Stage Timer, Difficulty/Greed Pill & Boss Bar
            // -----------------------------------------------------------------
            RectTransform stageTimerBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "StageTimerPlaque",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                2f,
                new Vector2(456f, 102f));
            GothicUIBuilder.SetRect(
                stageTimerBox,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -14f),
                new Vector2(456f, 102f));
            stageTimerBox.GetComponent<Image>().raycastTarget = false;

            _stageText = GothicUIBuilder.CreateText(
                stageTimerBox,
                "StageBadgeText",
                "STAGE 1/3 • MOONLIT CATHEDRAL",
                13,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _stageText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -7f),
                new Vector2(-18f, 20f));

            _timerText = GothicUIBuilder.CreateText(
                stageTimerBox,
                "RunTimerText",
                "00:00 / 02:00",
                28,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _timerText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -28f),
                new Vector2(-18f, 36f));

            // Difficulty & Greed Pill
            _difficultyPillBg = GothicUIBuilder.CreateImage(
                stageTimerBox,
                "DifficultyGreedPill",
                GothicUIBuilder.GetWhiteSprite(),
                NormalDiffPillBg,
                false);
            GothicUIBuilder.SetRect(
                _difficultyPillBg.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 8f),
                new Vector2(318f, 24f));

            _difficultyText = GothicUIBuilder.CreateText(
                _difficultyPillBg.transform,
                "DifficultyText",
                "DIFF 1.00x",
                12,
                GothicUIBuilder.AshSilver,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            // Boss Health Bar (hidden until any Stage or Endless Boss spawns)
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
                new Vector2(0f, -124f),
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
            // TOP-RIGHT: Live Run Silver Counter, Slain Counter, Mute, Pause & Combo
            // -----------------------------------------------------------------
            RectTransform killsBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "KillCounterPlaque",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                2f,
                new Vector2(184f, 44f));
            GothicUIBuilder.SetRect(
                killsBox,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-22f, -18f),
                new Vector2(184f, 44f));
            killsBox.GetComponent<Image>().raycastTarget = false;

            Image killCrest = GothicUIBuilder.CreateImage(killsBox, "KillCrest", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.BloodGlow, false);
            GothicUIBuilder.SetRect(killCrest.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20f, 0f), new Vector2(13f, 13f));

            _killCountText = GothicUIBuilder.CreateText(
                killsBox,
                "KillCountText",
                "SLAIN: 0",
                18,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _killCountText.rectTransform,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                new Vector2(16f, 0f),
                new Vector2(-42f, 0f));

            // Live Run Silver Counter right beside SLAIN
            RectTransform silverRunBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "RunSilverPlaque",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.HolyGold,
                2f,
                new Vector2(194f, 44f));
            GothicUIBuilder.SetRect(
                silverRunBox,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-311f, -40f),
                new Vector2(194f, 44f));
            silverRunBox.GetComponent<Image>().raycastTarget = false;
            _hudSilverRect = silverRunBox;

            Image runSilverCrest = GothicUIBuilder.CreateImage(silverRunBox, "RunSilverCrest", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.HolyGold, false);
            GothicUIBuilder.SetRect(runSilverCrest.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20f, 0f), new Vector2(14f, 14f));

            _hudSilverText = GothicUIBuilder.CreateText(
                silverRunBox,
                "RunSilverText",
                "SILVER: +0",
                17,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _hudSilverText.rectTransform,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                new Vector2(16f, 0f),
                new Vector2(-42f, 0f));

            Button hudMuteBtn = GothicUIBuilder.CreateGothicButton(
                safeAreaRt,
                "HudMuteButton",
                MobileInputBridge.ShouldShowTouchControlsByDefault() ? "SFX" : "SFX [M]",
                new Vector2(98f, 40f),
                GothicUIBuilder.ButtonDarkFill,
                GothicUIBuilder.MutedGold,
                OnToggleMuteClicked);
            GothicUIBuilder.SetRect(
                hudMuteBtn.GetComponent<RectTransform>(),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-128f, -70f),
                new Vector2(98f, 40f));
            _hudMuteButtonLabel = hudMuteBtn.GetComponentInChildren<Text>();

            Button hudPauseBtn = GothicUIBuilder.CreateGothicButton(
                safeAreaRt,
                "HudPauseButton",
                "PAUSE",
                new Vector2(98f, 40f),
                GothicUIBuilder.ButtonDarkFill,
                GothicUIBuilder.MutedGold,
                OnPauseClicked);
            GothicUIBuilder.SetRect(
                hudPauseBtn.GetComponent<RectTransform>(),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-22f, -70f),
                new Vector2(98f, 40f));

            // Fiery Animated Kill-Streak Combo Badge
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
                new Vector2(0f, -202f),
                new Vector2(860f, 58f));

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
                24,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            _bannerRoot.SetActive(false);

            // -----------------------------------------------------------------
            // 2.5D OFF-SCREEN EDGE COMPASS BEACON POINTER
            // -----------------------------------------------------------------
            BuildCompassBeacon(safeAreaRt);

            // -----------------------------------------------------------------
            // BOTTOM-CENTER (above EXP bar): Live Shrine Charge / Portal Progress Bar
            // -----------------------------------------------------------------
            RectTransform interactBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "InteractableProgressBar",
                GothicUIBuilder.PanelDeepObsidian,
                MaterialPalette.ShrineTealColor,
                2.5f,
                new Vector2(460f, 52f));
            GothicUIBuilder.SetRect(
                interactBox,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 36f),
                new Vector2(460f, 52f));
            interactBox.GetComponent<Image>().raycastTarget = false;
            _interactProgressRoot = interactBox.gameObject;
            _interactProgressBorder = interactBox.GetComponent<Image>();

            _interactProgressLabel = GothicUIBuilder.CreateText(
                interactBox,
                "InteractLabel",
                "CHARGING SHRINE  0%",
                14,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _interactProgressLabel.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -5f),
                new Vector2(-20f, 20f));

            RectTransform interactFillContainer;
            _interactProgressFill = GothicUIBuilder.CreateProgressBar(
                interactBox,
                "InteractFill",
                new Vector2(428f, 16f),
                GothicUIBuilder.BarBackground,
                MaterialPalette.ShrineTealColor,
                GothicUIBuilder.MutedGold,
                out interactFillContainer);
            GothicUIBuilder.SetRect(
                interactFillContainer,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 8f),
                new Vector2(428f, 16f));
            _interactProgressFill.fillAmount = 0f;
            _interactProgressRoot.SetActive(false);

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

        private void BuildCompassBeacon(Transform safeAreaRt)
        {
            GameObject compassObj = new GameObject("OffScreenCompassBeacon", typeof(RectTransform));
            compassObj.layer = 5;
            RectTransform compassRt = compassObj.GetComponent<RectTransform>();
            compassRt.SetParent(safeAreaRt, false);
            GothicUIBuilder.SetRect(
                compassRt,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(118f, 64f));

            _compassRoot = compassObj;
            _compassRect = compassRt;

            // Directional Diamond Arrow Pivot (rotates to point toward target)
            GameObject arrowPivotObj = new GameObject("ArrowPivot", typeof(RectTransform));
            arrowPivotObj.layer = 5;
            RectTransform arrowPivotRt = arrowPivotObj.GetComponent<RectTransform>();
            arrowPivotRt.SetParent(compassRt, false);
            GothicUIBuilder.SetRect(
                arrowPivotRt,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(24f, 34f));
            _compassArrowPivot = arrowPivotRt;

            _compassArrowImage = GothicUIBuilder.CreateImage(
                arrowPivotRt,
                "CompassArrowOuter",
                GothicUIBuilder.GetDiamondSprite(),
                MaterialPalette.PortalVioletColor,
                false);
            GothicUIBuilder.SetRect(
                _compassArrowImage.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(20f, 32f));

            Image arrowCore = GothicUIBuilder.CreateImage(
                _compassArrowImage.transform,
                "CompassArrowCore",
                GothicUIBuilder.GetDiamondSprite(),
                GothicUIBuilder.ParchmentIvory,
                false);
            GothicUIBuilder.SetRect(
                arrowCore.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 3f),
                new Vector2(8f, 14f));

            // Compact Label Pill ("STAGE 2 PORTAL", "TREASURE CHEST", "CHARGE SHRINE")
            RectTransform badgeBox = GothicUIBuilder.CreateBorderedBox(
                compassRt,
                "CompassLabelBadge",
                GothicUIBuilder.PanelDeepObsidian,
                MaterialPalette.PortalVioletColor,
                2f,
                new Vector2(152f, 28f));
            GothicUIBuilder.SetRect(
                badgeBox,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(152f, 28f));
            badgeBox.GetComponent<Image>().raycastTarget = false;
            _compassBorderImage = badgeBox.GetComponent<Image>();

            _compassLabelText = GothicUIBuilder.CreateText(
                badgeBox,
                "CompassLabel",
                "CHARGE SHRINE",
                11,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            _compassRoot.SetActive(false);
        }

        private void UpdateCompassBeacon(float unscaledNow)
        {
            if (_compassRoot == null || _compassRect == null || _hudSafeAreaRect == null)
            {
                return;
            }

            if (ArenaInteractableManager.Instance == null)
            {
                if (_compassRoot.activeSelf) _compassRoot.SetActive(false);
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                if (_compassRoot.activeSelf) _compassRoot.SetActive(false);
                return;
            }

            Vector3 worldPos;
            string label;
            Color beaconColor;
            if (!ArenaInteractableManager.Instance.TryGetPriorityBeacon(out worldPos, out label, out beaconColor))
            {
                if (_compassRoot.activeSelf) _compassRoot.SetActive(false);
                return;
            }

            Vector3 vp = cam.WorldToViewportPoint(worldPos);
            bool isOnScreen = vp.z > 0f && vp.x >= 0.07f && vp.x <= 0.93f && vp.y >= 0.07f && vp.y <= 0.93f;
            if (isOnScreen)
            {
                if (_compassRoot.activeSelf) _compassRoot.SetActive(false);
                return;
            }

            if (!_compassRoot.activeSelf)
            {
                _compassRoot.SetActive(true);
            }

            Vector2 dirFromCenter = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
            if (vp.z < 0f)
            {
                dirFromCenter = -dirFromCenter;
            }
            if (dirFromCenter.sqrMagnitude < 0.0001f)
            {
                dirFromCenter = Vector2.up;
            }

            Rect safeRect = _hudSafeAreaRect.rect;
            float halfW = Mathf.Max(80f, safeRect.width * 0.5f - 108f);
            float halfH = Mathf.Max(70f, safeRect.height * 0.5f - 74f);

            float scaleX = halfW / Mathf.Max(0.0001f, Mathf.Abs(dirFromCenter.x));
            float scaleY = halfH / Mathf.Max(0.0001f, Mathf.Abs(dirFromCenter.y));
            float edgeScale = Mathf.Min(scaleX, scaleY);

            Vector2 clampedPos = dirFromCenter * edgeScale;
            clampedPos.x = Mathf.Clamp(clampedPos.x, -halfW, halfW);
            clampedPos.y = Mathf.Clamp(clampedPos.y, -halfH, halfH);
            _compassRect.anchoredPosition = clampedPos;

            Vector2 unitDir = dirFromCenter.normalized;
            float angleDeg = Mathf.Atan2(unitDir.y, unitDir.x) * Mathf.Rad2Deg;

            if (_compassArrowPivot != null)
            {
                _compassArrowPivot.anchoredPosition = new Vector2(unitDir.x * 86f, unitDir.y * 25f);
                _compassArrowPivot.localRotation = Quaternion.Euler(0f, 0f, angleDeg - 90f);
            }

            float pulse = 1.0f + 0.06f * Mathf.Sin(unscaledNow * 5.8f);
            _compassRect.localScale = new Vector3(pulse, pulse, 1f);

            Color resolvedCol = beaconColor.a > 0.01f ? beaconColor : GothicUIBuilder.HolyGold;
            if (_compassBorderImage != null) _compassBorderImage.color = resolvedCol;
            if (_compassArrowImage != null) _compassArrowImage.color = resolvedCol;
            if (_compassLabelText != null)
            {
                _compassLabelText.text = string.IsNullOrEmpty(label) ? "BEACON" : label.ToUpperInvariant();
                _compassLabelText.color = Color.Lerp(resolvedCol, GothicUIBuilder.ParchmentIvory, 0.50f);
            }
        }

        private void BuildKillStreakComboBadge(Transform safeAreaRt)
        {
            RectTransform comboBox = GothicUIBuilder.CreateBorderedBox(
                safeAreaRt,
                "KillStreakComboBadge",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.AntiqueGold,
                2f,
                new Vector2(204f, 78f));
            GothicUIBuilder.SetRect(
                comboBox,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-128f, -162f),
                new Vector2(204f, 78f));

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
                31,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _comboCountText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -5f),
                new Vector2(-34f, 42f));
            Outline comboOutline = _comboCountText.gameObject.AddComponent<Outline>();
            comboOutline.effectColor = new Color(0.36f, 0.04f, 0.08f, 0.90f);
            comboOutline.effectDistance = new Vector2(1.5f, -1.5f);

            _comboTierText = GothicUIBuilder.CreateText(
                comboBox,
                "ComboTierText",
                "BLOOD STREAK",
                12,
                GothicUIBuilder.BloodGlow,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _comboTierText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 7f),
                new Vector2(-14f, 22f));

            _comboRoot.SetActive(false);
        }

        private void BuildLoadoutChipPool(Transform hudRoot)
        {
            _weaponChips.Clear();
            _relicChips.Clear();
            _rareCoreChips.Clear();

            const float startX = 22f;
            const float weaponRowY = -128f;
            const float relicRowY = -166f;
            const float coreRowY = -198f;
            const float weaponWidth = 86f;
            const float weaponSpacing = 90f;
            const float relicWidth = 86f;
            const float relicSpacing = 90f;
            const float coreWidth = 82f;
            const float coreSpacing = 86f;

            // Row 1: 7 Weapon Chips
            for (int i = 0; i < AllWeaponTypes.Length; i++)
            {
                _weaponChips.Add(CreateLoadoutChip(
                    hudRoot,
                    "WeaponChip_" + i,
                    new Vector2(startX + i * weaponSpacing, weaponRowY),
                    new Vector2(weaponWidth, 32f),
                    12));
            }

            // Row 2: 5 Relic Chips
            for (int i = 0; i < AllRelicTypes.Length; i++)
            {
                _relicChips.Add(CreateLoadoutChip(
                    hudRoot,
                    "RelicChip_" + i,
                    new Vector2(startX + i * relicSpacing, relicRowY),
                    new Vector2(relicWidth, 26f),
                    11));
            }

            // Row 3: 7 Rare Core 2D Icon Chips
            RareCoreType[] allCores = RareCoreData.AllCores;
            for (int i = 0; i < allCores.Length; i++)
            {
                _rareCoreChips.Add(CreateRareCoreChip(
                    hudRoot,
                    "RareCoreChip_" + i,
                    new Vector2(startX + i * coreSpacing, coreRowY),
                    new Vector2(coreWidth, 26f)));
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

            Image glowWash = GothicUIBuilder.CreateImage(
                box,
                "EvolvedGlow",
                GothicUIBuilder.GetWhiteSprite(),
                new Color(1f, 0.82f, 0.30f, 0f),
                false);
            GothicUIBuilder.StretchFill(glowWash.rectTransform, 2f);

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
            label.rectTransform.offsetMax = new Vector2(-3f, 0f);

            box.gameObject.SetActive(false);

            LoadoutChipView view = new LoadoutChipView();
            view.Root = box.gameObject;
            view.BorderImage = box.GetComponent<Image>();
            view.AccentStripe = stripe;
            view.GlowWash = glowWash;
            view.LabelText = label;
            view.IsEvolved = false;
            return view;
        }

        private RareCoreChipView CreateRareCoreChip(Transform parent, string name, Vector2 anchoredPos, Vector2 size)
        {
            RectTransform box = GothicUIBuilder.CreateBorderedBox(
                parent,
                name,
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.HolyGold,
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

            Image iconOuter = GothicUIBuilder.CreateImage(
                box,
                "CoreIconOuter",
                GothicUIBuilder.GetDiamondSprite(),
                GothicUIBuilder.HolyGold,
                false);
            GothicUIBuilder.SetRect(
                iconOuter.rectTransform,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(13f, 0f),
                new Vector2(13f, 13f));

            Image iconInner = GothicUIBuilder.CreateImage(
                iconOuter.transform,
                "CoreIconInner",
                GothicUIBuilder.GetDiamondSprite(),
                GothicUIBuilder.ParchmentIvory,
                false);
            GothicUIBuilder.SetRect(
                iconInner.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(5f, 5f));

            Text label = GothicUIBuilder.CreateText(
                box,
                "CoreText",
                string.Empty,
                11,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            label.rectTransform.offsetMin = new Vector2(23f, 0f);
            label.rectTransform.offsetMax = new Vector2(-3f, 0f);

            box.gameObject.SetActive(false);

            RareCoreChipView view = new RareCoreChipView();
            view.Root = box.gameObject;
            view.BorderImage = box.GetComponent<Image>();
            view.IconOuter = iconOuter;
            view.IconInner = iconInner;
            view.LabelText = label;
            return view;
        }

        // =====================================================================
        // C. Level-Up Modal (Upgraded with Radiant Lv.5 Evolution Showcase!)
        // =====================================================================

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
                _upgradeCards[i] = BuildSingleChoiceCard(scrim, "UpgradeCard_" + (i + 1), i, new Vector2(cardXPositions[i], -22f), false);
            }

            _levelUpPanel.SetActive(false);
        }

        // =====================================================================
        // D1. Shrine Blessing Modal (GameState.ShrineChoice)
        // =====================================================================

        private void BuildShrineModal(Transform root)
        {
            RectTransform scrim = GothicUIBuilder.CreatePanel(
                root,
                "ShrineChoiceModal",
                GothicUIBuilder.ModalScrim,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            _shrinePanel = scrim.gameObject;

            RectTransform topDiv = GothicUIBuilder.CreateDivider(scrim, "ShrineTopDiv", 560f, MaterialPalette.ShrineTealColor);
            topDiv.anchoredPosition = new Vector2(0f, 344f);

            _shrineHeaderText = GothicUIBuilder.CreateText(
                scrim,
                "ShrineHeader",
                "SHRINE BLESSING",
                42,
                MaterialPalette.ShrineTealColor,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _shrineHeaderText.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 296f),
                new Vector2(960f, 56f));

            _shrineSubtitleText = GothicUIBuilder.CreateText(
                scrim,
                "ShrineSub",
                MobileInputBridge.ShouldShowTouchControlsByDefault()
                    ? "CHARGE SHRINE AWAKENS   •   TAP A BOON TO CLAIM"
                    : "CHARGE SHRINE AWAKENS   •   CLICK A BOON OR PRESS  [1]  [2]  [3]",
                16,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _shrineSubtitleText.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 250f),
                new Vector2(920f, 28f));

            float[] cardXPositions = { -392f, 0f, 392f };
            for (int i = 0; i < 3; i++)
            {
                _shrineCards[i] = BuildSingleChoiceCard(scrim, "ShrineCard_" + (i + 1), i, new Vector2(cardXPositions[i], -22f), true);
            }

            _shrinePanel.SetActive(false);
        }

        private UpgradeCardView BuildSingleChoiceCard(Transform parent, string cardName, int cardIndex, Vector2 position, bool isShrineCard)
        {
            Vector2 cardSize = new Vector2(360f, 444f);
            GameObject cardObj = new GameObject(cardName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            cardObj.layer = 5;

            RectTransform rt = cardObj.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            GothicUIBuilder.SetRect(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, cardSize);

            Image borderImg = cardObj.GetComponent<Image>();
            borderImg.sprite = GothicUIBuilder.GetWhiteSprite();
            borderImg.color = isShrineCard ? MaterialPalette.ShrineTealColor : GothicUIBuilder.AntiqueGold;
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

            // Radiant glow wash for Lv.5 Evolutions / Shrine highlights
            Image evoGlowWash = GothicUIBuilder.CreateImage(
                rt,
                "EvolutionGlowWash",
                GothicUIBuilder.GetVerticalBandSprite(),
                new Color(1f, 0.82f, 0.28f, 0f),
                false);
            GothicUIBuilder.StretchFill(evoGlowWash.rectTransform, 3f);

            Button btn = cardObj.GetComponent<Button>();
            btn.transition = Selectable.Transition.ColorTint;
            btn.targetGraphic = fillImg;

            ColorBlock cb = btn.colors;
            cb.normalColor = isShrineCard
                ? new Color(0.068f, 0.112f, 0.135f, 0.96f)
                : GothicUIBuilder.CardFill;
            cb.highlightedColor = isShrineCard
                ? new Color(0.115f, 0.205f, 0.225f, 0.98f)
                : new Color(0.185f, 0.145f, 0.220f, 0.98f);
            cb.pressedColor = new Color(0.240f, 0.175f, 0.135f, 1.0f);
            cb.selectedColor = cb.highlightedColor;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            int capturedIndex = cardIndex;
            bool capturedIsShrine = isShrineCard;
            btn.onClick.AddListener(() =>
            {
                if (GameManager.Instance == null)
                {
                    return;
                }

                if (capturedIsShrine)
                {
                    if (GameManager.Instance.CurrentState == GameState.ShrineChoice
                        && Time.unscaledTime - _shrineOpenedUnscaledTime >= 0.12f)
                    {
                        GameManager.Instance.SelectShrineOption(capturedIndex);
                    }
                }
                else
                {
                    if (GameManager.Instance.CurrentState == GameState.LevelUp
                        && Time.unscaledTime - _levelUpOpenedUnscaledTime >= 0.12f)
                    {
                        GameManager.Instance.SelectUpgradeOption(capturedIndex);
                    }
                }
            });

            // Top colored accent stripe
            Image topStripe = GothicUIBuilder.CreateImage(rt, "TopStripe", GothicUIBuilder.GetWhiteSprite(), GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.SetRect(topStripe.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(-6f, 8f));

            // Tag Pill Badge
            Image tagBg = GothicUIBuilder.CreateImage(rt, "TagPill", GothicUIBuilder.GetWhiteSprite(), new Color(0.18f, 0.12f, 0.22f, 0.95f), false);
            GothicUIBuilder.SetRect(tagBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(246f, 28f));

            Text tagText = GothicUIBuilder.CreateText(tagBg.transform, "TagText", "WEAPON", 13, GothicUIBuilder.ParchmentIvory, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Ornamental Crest Emblem
            Image crestOuter = GothicUIBuilder.CreateImage(rt, "CrestOuter", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.SetRect(crestOuter.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(54f, 54f));

            Image crestInner = GothicUIBuilder.CreateImage(crestOuter.transform, "CrestInner", GothicUIBuilder.GetDiamondSprite(), new Color(1f, 0.96f, 0.88f, 0.72f), false);
            GothicUIBuilder.SetRect(crestInner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));

            // Title
            Text titleText = GothicUIBuilder.CreateText(rt, "CardTitle", "Blood Scythe", 24, GothicUIBuilder.ParchmentIvory, TextAnchor.MiddleCenter, FontStyle.Bold);
            GothicUIBuilder.SetRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(-24f, 38f));

            // Level progression / SubBadge subtitle
            Text levelText = GothicUIBuilder.CreateText(rt, "CardLevel", "LV. 1  ->  LV. 2", 15, GothicUIBuilder.HolyGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            GothicUIBuilder.SetRect(levelText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(-24f, 24f));

            RectTransform cardDiv = GothicUIBuilder.CreateDivider(rt, "CardDivider", 260f, GothicUIBuilder.MutedGold);
            GothicUIBuilder.SetRect(cardDiv, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -208f), new Vector2(260f, 14f));

            // Description body
            Text descText = GothicUIBuilder.CreateText(rt, "CardDescription", string.Empty, 17, GothicUIBuilder.ParchmentIvory, TextAnchor.UpperCenter, FontStyle.Normal);
            GothicUIBuilder.SetRect(descText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -228f), new Vector2(-40f, 134f));
            descText.lineSpacing = 1.24f;

            // Bottom Hotkey Badge
            RectTransform hotkeyBox = GothicUIBuilder.CreateBorderedBox(
                rt,
                "HotkeyBadge",
                GothicUIBuilder.PanelDeepObsidian,
                isShrineCard ? MaterialPalette.ShrineTealColor : GothicUIBuilder.AntiqueGold,
                1.5f,
                new Vector2(204f, 38f));
            GothicUIBuilder.SetRect(hotkeyBox, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(204f, 38f));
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
            view.EvolutionGlowWash = evoGlowWash;
            view.CrestOuter = crestOuter;
            view.TagBg = tagBg;
            view.TagText = tagText;
            view.TitleText = titleText;
            view.LevelText = levelText;
            view.DescriptionText = descText;
            view.HotkeyBorder = hotkeyBox.GetComponent<Image>();
            view.HotkeyText = hotkeyText;
            view.IsEvolutionCard = false;
            return view;
        }

        // =====================================================================
        // D2. Treasure Chest Rare Core Modal (GameState.ChestReward)
        // =====================================================================

        private void BuildChestModal(Transform root)
        {
            RectTransform scrim = GothicUIBuilder.CreatePanel(
                root,
                "ChestRewardModal",
                GothicUIBuilder.ModalScrim,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            _chestPanel = scrim.gameObject;

            RectTransform box = GothicUIBuilder.CreateBorderedBox(
                scrim,
                "ChestRewardCard",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.HolyGold,
                3.5f,
                new Vector2(590f, 526f));
            _chestBoxBorder = box.GetComponent<Image>();

            Image chestAura = GothicUIBuilder.CreateImage(
                box,
                "ChestAuraWash",
                GothicUIBuilder.GetVerticalBandSprite(),
                new Color(1.0f, 0.80f, 0.26f, 0.16f),
                false);
            GothicUIBuilder.StretchFill(chestAura.rectTransform, 4f);

            Image topGoldBar = GothicUIBuilder.CreateImage(
                box,
                "ChestTopGoldBar",
                GothicUIBuilder.GetWhiteSprite(),
                GothicUIBuilder.HolyGold,
                false);
            GothicUIBuilder.SetRect(topGoldBar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3.5f), new Vector2(-7f, 9f));

            // Celebratory header pill
            Image headerPill = GothicUIBuilder.CreateImage(
                box,
                "ChestBannerPill",
                GothicUIBuilder.GetWhiteSprite(),
                new Color(0.36f, 0.24f, 0.05f, 0.95f),
                false);
            GothicUIBuilder.SetRect(headerPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(390f, 34f));

            Text headerText = GothicUIBuilder.CreateText(
                headerPill.transform,
                "ChestBannerText",
                "★  TREASURE CHEST UNLOCKED!  ★",
                16,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            // Ornate 3-Char Rare Core Medallion
            GameObject medallionObj = new GameObject("RareCoreMedallion", typeof(RectTransform));
            medallionObj.layer = 5;
            RectTransform medRt = medallionObj.GetComponent<RectTransform>();
            medRt.SetParent(box, false);
            GothicUIBuilder.SetRect(medRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -124f), new Vector2(104f, 104f));
            _chestMedallionRect = medRt;

            _chestMedallionOuter = GothicUIBuilder.CreateImage(medRt, "MedallionOuter", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.HolyGold, false);
            GothicUIBuilder.StretchFill(_chestMedallionOuter.rectTransform);

            _chestMedallionInner = GothicUIBuilder.CreateImage(medRt, "MedallionInner", GothicUIBuilder.GetDiamondSprite(), GothicUIBuilder.PanelDeepObsidian, false);
            GothicUIBuilder.StretchFill(_chestMedallionInner.rectTransform, 10f);

            _chestCoreCrestText = GothicUIBuilder.CreateText(
                medRt,
                "CoreCrestCode",
                "HRT",
                26,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            // Rare Core Title
            _chestCoreTitleText = GothicUIBuilder.CreateText(
                box,
                "ChestCoreTitle",
                "EXECUTIONER'S HEART",
                32,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(_chestCoreTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(-42f, 44f));

            // Stack Subtitle
            _chestCoreStackText = GothicUIBuilder.CreateText(
                box,
                "ChestCoreStack",
                "RARE PASSIVE CORE   •   STACK x1",
                15,
                GothicUIBuilder.SoulCyan,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(_chestCoreStackText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -238f), new Vector2(-42f, 24f));

            RectTransform div = GothicUIBuilder.CreateDivider(box, "ChestDiv", 440f, GothicUIBuilder.HolyGold);
            GothicUIBuilder.SetRect(div, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -274f), new Vector2(440f, 14f));

            // Full Passive Bonus Description
            _chestCoreDescText = GothicUIBuilder.CreateText(
                box,
                "ChestCoreDescription",
                string.Empty,
                20,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Normal);
            GothicUIBuilder.SetRect(_chestCoreDescText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -294f), new Vector2(-64f, 108f));
            _chestCoreDescText.lineSpacing = 1.28f;

            // Golden Claim Button
            Button claimBtn = GothicUIBuilder.CreateGothicButton(
                box,
                "ClaimRareCoreButton",
                "CLAIM RARE CORE",
                new Vector2(360f, 60f),
                GoldActionFill,
                GothicUIBuilder.HolyGold,
                OnClaimChestRewardClicked);
            GothicUIBuilder.SetRect(claimBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(360f, 60f));
            Text claimLabel = claimBtn.GetComponentInChildren<Text>();
            if (claimLabel != null)
            {
                claimLabel.color = GothicUIBuilder.HolyGold;
            }

            Text claimHint = GothicUIBuilder.CreateText(
                box,
                "ChestClaimHint",
                MobileInputBridge.ShouldShowTouchControlsByDefault() ? "TAP TO CLAIM & CONTINUE" : "CLICK OR PRESS [SPACE] TO CONTINUE",
                12,
                GothicUIBuilder.AshSilver,
                TextAnchor.MiddleCenter,
                FontStyle.Normal);
            GothicUIBuilder.SetRect(claimHint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(0f, 20f));

            _chestPanel.SetActive(false);
        }

        // =====================================================================
        // D3. Stage 3 Clear — Victory vs Endless Choice Modal (GameState.StageClear)
        // =====================================================================

        private void BuildStageClearModal(Transform root)
        {
            RectTransform scrim = GothicUIBuilder.CreatePanel(
                root,
                "StageClearModal",
                GothicUIBuilder.ModalScrim,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            _stageClearPanel = scrim.gameObject;

            RectTransform box = GothicUIBuilder.CreateBorderedBox(
                scrim,
                "StageClearBox",
                GothicUIBuilder.PanelDeepObsidian,
                GothicUIBuilder.HolyGold,
                3f,
                new Vector2(748f, 444f));

            Image wash = GothicUIBuilder.CreateImage(
                box,
                "StageClearWash",
                GothicUIBuilder.GetVerticalBandSprite(),
                new Color(0.58f, 0.22f, 0.86f, 0.14f),
                false);
            GothicUIBuilder.StretchFill(wash.rectTransform, 4f);

            RectTransform topDiv = GothicUIBuilder.CreateDivider(box, "StageClearTopDiv", 580f, GothicUIBuilder.HolyGold);
            GothicUIBuilder.SetRect(topDiv, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(580f, 14f));

            Text header = GothicUIBuilder.CreateText(
                box,
                "StageClearHeader",
                "THE ECLIPSE SHATTERS!",
                44,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(-40f, 56f));
            Outline hdrOutline = header.gameObject.AddComponent<Outline>();
            hdrOutline.effectColor = new Color(0.40f, 0.08f, 0.16f, 0.90f);
            hdrOutline.effectDistance = new Vector2(2f, -2f);

            Text subtitle = GothicUIBuilder.CreateText(
                box,
                "StageClearSubtitle",
                "Stage 3 Boss Vanquished — Push your build into Endless Mode\nor claim Victory & bank your Silver!",
                19,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Normal);
            GothicUIBuilder.SetRect(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(-64f, 64f));
            subtitle.lineSpacing = 1.28f;

            // Live Run Snapshot Ribbon
            RectTransform snapshotBox = GothicUIBuilder.CreateBorderedBox(
                box,
                "StageClearSnapshot",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                1.5f,
                new Vector2(636f, 54f));
            GothicUIBuilder.SetRect(snapshotBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -196f), new Vector2(636f, 54f));
            snapshotBox.GetComponent<Image>().raycastTarget = false;

            _stageClearStatsText = GothicUIBuilder.CreateText(
                snapshotBox,
                "StageClearStatsText",
                "LV. 12   •   SLAIN: 240   •   SILVER: +120   •   DIFF: 1.45x",
                17,
                GothicUIBuilder.HolyGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);

            RectTransform botDiv = GothicUIBuilder.CreateDivider(box, "StageClearBotDiv", 580f, MaterialPalette.PortalVioletColor);
            GothicUIBuilder.SetRect(botDiv, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -276f), new Vector2(580f, 14f));

            // Two Big Side-by-Side Gothic Buttons
            Button endlessBtn = GothicUIBuilder.CreateGothicButton(
                box,
                "EnterEndlessButton",
                "ENTER ENDLESS MODE",
                new Vector2(314f, 68f),
                EndlessButtonFill,
                MaterialPalette.PortalVioletColor,
                OnEnterEndlessClicked);
            GothicUIBuilder.SetRect(endlessBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-172f, 56f), new Vector2(314f, 68f));

            Button victoryBtn = GothicUIBuilder.CreateGothicButton(
                box,
                "ClaimVictoryButton",
                "CLAIM VICTORY",
                new Vector2(314f, 68f),
                GoldActionFill,
                GothicUIBuilder.HolyGold,
                OnClaimVictoryClicked);
            GothicUIBuilder.SetRect(victoryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(172f, 56f), new Vector2(314f, 68f));
            Text vicLabel = victoryBtn.GetComponentInChildren<Text>();
            if (vicLabel != null)
            {
                vicLabel.color = GothicUIBuilder.HolyGold;
            }

            Text endlessHint = GothicUIBuilder.CreateText(
                box,
                "EndlessHint",
                MobileInputBridge.ShouldShowTouchControlsByDefault()
                    ? "SCALING HORDE • BONUS SILVER"
                    : "[1 / SPACE] SCALING HORDE • BONUS SILVER",
                12,
                Color.Lerp(MaterialPalette.PortalVioletColor, GothicUIBuilder.ParchmentIvory, 0.45f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(endlessHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-172f, 22f), new Vector2(314f, 22f));

            Text victoryHint = GothicUIBuilder.CreateText(
                box,
                "VictoryHint",
                MobileInputBridge.ShouldShowTouchControlsByDefault()
                    ? "END RUN & BANK ALL SILVER"
                    : "[2] END RUN & BANK ALL SILVER",
                12,
                GothicUIBuilder.AntiqueGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(victoryHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(172f, 22f), new Vector2(314f, 22f));

            _stageClearPanel.SetActive(false);
        }

        // =====================================================================
        // Pause & Upgraded Run Summary Modals
        // =====================================================================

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
                new Vector2(560f, 594f));

            Text header = GothicUIBuilder.CreateText(box, "PauseTitle", "SANCTUM PAUSED", 36, GothicUIBuilder.AntiqueGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            GothicUIBuilder.SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(-40f, 48f));

            RectTransform div1 = GothicUIBuilder.CreateDivider(box, "PauseDiv1", 450f, GothicUIBuilder.MutedGold);
            GothicUIBuilder.SetRect(div1, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -84f), new Vector2(450f, 14f));

            // Live Player Stats Readout Box
            RectTransform statsBox = GothicUIBuilder.CreateBorderedBox(
                box,
                "PauseStatsBox",
                GothicUIBuilder.PanelObsidian,
                GothicUIBuilder.MutedGold,
                1.5f,
                new Vector2(476f, 148f));
            GothicUIBuilder.SetRect(statsBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(476f, 148f));
            statsBox.GetComponent<Image>().raycastTarget = false;

            _pauseStatsLeftText = GothicUIBuilder.CreateText(statsBox, "StatsLeft", string.Empty, 16, GothicUIBuilder.ParchmentIvory, TextAnchor.MiddleLeft, FontStyle.Bold);
            GothicUIBuilder.SetRect(_pauseStatsLeftText.rectTransform, new Vector2(0f, 0f), new Vector2(0.52f, 1f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(-24f, -12f));
            _pauseStatsLeftText.lineSpacing = 1.32f;

            _pauseStatsRightText = GothicUIBuilder.CreateText(statsBox, "StatsRight", string.Empty, 16, GothicUIBuilder.ParchmentIvory, TextAnchor.MiddleLeft, FontStyle.Bold);
            GothicUIBuilder.SetRect(_pauseStatsRightText.rectTransform, new Vector2(0.52f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(-24f, -12f));
            _pauseStatsRightText.lineSpacing = 1.32f;

            RectTransform div2 = GothicUIBuilder.CreateDivider(box, "PauseDiv2", 450f, GothicUIBuilder.MutedGold);
            GothicUIBuilder.SetRect(div2, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -270f), new Vector2(450f, 14f));

            // Buttons
            Button resumeBtn = GothicUIBuilder.CreateGothicButton(box, "ResumeButton", "RESUME", new Vector2(396f, 48f), GothicUIBuilder.ButtonCrimsonFill, GothicUIBuilder.AntiqueGold, OnResumeClicked);
            resumeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -24f);

            Button restartBtn = GothicUIBuilder.CreateGothicButton(box, "RestartButton", "RESTART RUN", new Vector2(396f, 48f), GothicUIBuilder.ButtonDarkFill, GothicUIBuilder.MutedGold, OnPlayClicked);
            restartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -84f);

            Button soundBtn = GothicUIBuilder.CreateGothicButton(box, "PauseSoundButton", "SOUND: ON", new Vector2(192f, 48f), GothicUIBuilder.ButtonDarkFill, GothicUIBuilder.MutedGold, OnToggleMuteClicked);
            soundBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-102f, -144f);
            _pauseMuteButtonLabel = soundBtn.GetComponentInChildren<Text>();
            if (_pauseMuteButtonLabel != null)
            {
                _pauseMuteButtonLabel.fontSize = 15;
            }

            Button touchPadBtn = GothicUIBuilder.CreateGothicButton(box, "PauseTouchPadButton", "TOUCH PAD: OFF", new Vector2(192f, 48f), GothicUIBuilder.ButtonDarkFill, GothicUIBuilder.MutedGold, OnToggleTouchPadClicked);
            touchPadBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(102f, -144f);
            _pauseTouchPadButtonLabel = touchPadBtn.GetComponentInChildren<Text>();
            if (_pauseTouchPadButtonLabel != null)
            {
                _pauseTouchPadButtonLabel.fontSize = 15;
            }

            Button menuBtn = GothicUIBuilder.CreateGothicButton(box, "PauseMainMenuButton", "MAIN MENU", new Vector2(396f, 48f), GothicUIBuilder.ButtonDarkFill, GothicUIBuilder.MutedGold, OnMainMenuClicked);
            menuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -204f);

            Text escHint = GothicUIBuilder.CreateText(
                box,
                "EscHint",
                MobileInputBridge.ShouldShowTouchControlsByDefault() ? "TAP RESUME TO CONTINUE" : "PRESS [ESC] TO RESUME",
                13,
                GothicUIBuilder.AshSilver,
                TextAnchor.MiddleCenter,
                FontStyle.Normal);
            GothicUIBuilder.SetRect(escHint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(0f, 22f));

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
                new Vector2(654f, 624f));
            _summaryBoxBorder = box.GetComponent<Image>();

            _summaryTitleText = GothicUIBuilder.CreateText(box, "SummaryTitle", "ECLIPSE VANQUISHED", 40, GothicUIBuilder.HolyGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            GothicUIBuilder.SetRect(_summaryTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(-40f, 52f));

            _summarySubtitleText = GothicUIBuilder.CreateText(box, "SummarySubtitle", "THE BLOOD ECLIPSE SHATTERS", 15, GothicUIBuilder.AshSilver, TextAnchor.MiddleCenter, FontStyle.Bold);
            GothicUIBuilder.SetRect(_summarySubtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(-40f, 24f));

            RectTransform div1 = GothicUIBuilder.CreateDivider(box, "SummaryDiv1", 540f, GothicUIBuilder.AntiqueGold);
            GothicUIBuilder.SetRect(div1, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -112f), new Vector2(540f, 14f));

            // 7-row Upgraded v0.3.0 Run Summary Table
            string[] rowLabels =
            {
                "SIN CHAMPION",
                "STAGE REACHED",
                "SILVER EARNED",
                "CHESTS OPENED",
                "ENEMIES SLAIN",
                "FINAL LEVEL",
                "TIME SURVIVED"
            };

            for (int i = 0; i < rowLabels.Length; i++)
            {
                float rowY = -136f - i * 42f;
                Color stripeColor = (i % 2 == 0)
                    ? new Color(0.115f, 0.095f, 0.145f, 0.58f)
                    : new Color(0.080f, 0.065f, 0.105f, 0.35f);

                Image rowBg = GothicUIBuilder.CreateImage(box, "SummaryRow_" + i, GothicUIBuilder.GetWhiteSprite(), stripeColor, false);
                GothicUIBuilder.SetRect(rowBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, rowY), new Vector2(552f, 36f));

                Text lbl = GothicUIBuilder.CreateText(rowBg.transform, "Label", rowLabels[i], 15, GothicUIBuilder.AshSilver, TextAnchor.MiddleLeft, FontStyle.Bold);
                GothicUIBuilder.SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.45f, 1f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(-16f, 0f));

                Text val = GothicUIBuilder.CreateText(rowBg.transform, "Value", "-", 17, GothicUIBuilder.ParchmentIvory, TextAnchor.MiddleRight, FontStyle.Bold);
                GothicUIBuilder.SetRect(val.rectTransform, new Vector2(0.42f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(-16f, 0f));

                SummaryRowView rowView = new SummaryRowView();
                rowView.LabelText = lbl;
                rowView.ValueText = val;
                _summaryRows[i] = rowView;
            }

            RectTransform div2 = GothicUIBuilder.CreateDivider(box, "SummaryDiv2", 540f, GothicUIBuilder.MutedGold);
            GothicUIBuilder.SetRect(div2, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -450f), new Vector2(540f, 14f));

            Button playAgainBtn = GothicUIBuilder.CreateGothicButton(
                box,
                "DescendAgainButton",
                "DESCEND AGAIN",
                new Vector2(260f, 54f),
                GothicUIBuilder.ButtonCrimsonFill,
                GothicUIBuilder.AntiqueGold,
                OnPlayClicked);
            GothicUIBuilder.SetRect(playAgainBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-140f, 36f), new Vector2(260f, 54f));

            Button menuBtn = GothicUIBuilder.CreateGothicButton(
                box,
                "SummaryMainMenuButton",
                "HERO SELECT",
                new Vector2(260f, 54f),
                GothicUIBuilder.ButtonDarkFill,
                GothicUIBuilder.MutedGold,
                OnMainMenuClicked);
            GothicUIBuilder.SetRect(menuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(140f, 36f), new Vector2(260f, 54f));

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

            bool showHud = state == GameState.Playing
                || state == GameState.Paused
                || state == GameState.LevelUp
                || state == GameState.ShrineChoice
                || state == GameState.ChestReward
                || state == GameState.StageClear;
            if (_hudPanel != null)
            {
                _hudPanel.SetActive(showHud);
            }

            if (_levelUpPanel != null)
            {
                _levelUpPanel.SetActive(state == GameState.LevelUp);
            }

            if (_shrinePanel != null)
            {
                _shrinePanel.SetActive(state == GameState.ShrineChoice);
            }

            if (_chestPanel != null)
            {
                _chestPanel.SetActive(state == GameState.ChestReward);
            }

            if (_stageClearPanel != null)
            {
                _stageClearPanel.SetActive(state == GameState.StageClear);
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
                if (_compassRoot != null)
                {
                    _compassRoot.SetActive(false);
                }
            }

            RefreshTouchControlsVisibility(state == GameState.Playing);
        }

        private void RefreshHudHeroEmblem(SinHeroConfig heroCfg)
        {
            if (_hudHeroStripe != null)
            {
                _hudHeroStripe.color = heroCfg.PrimaryColor;
            }
            if (_hudLevelBadgeBorder != null)
            {
                _hudLevelBadgeBorder.color = Color.Lerp(GothicUIBuilder.AntiqueGold, heroCfg.PrimaryColor, 0.55f);
            }
            if (_hudHeroNameText != null)
            {
                _hudHeroNameText.text = heroCfg.DisplayName;
                _hudHeroNameText.color = Color.Lerp(heroCfg.PrimaryColor, GothicUIBuilder.ParchmentIvory, 0.25f);
            }
            if (_hudDashHintText != null)
            {
                _hudDashHintText.text = MobileInputBridge.ShouldShowTouchControlsByDefault()
                    ? string.Format("{0} • TAP DASH (RIGHT)", heroCfg.SinTitle)
                    : string.Format("{0} • [SPACE / SHIFT] DASH", heroCfg.SinTitle);
            }
        }

        private void RefreshStageHeader()
        {
            if (_stageText == null)
            {
                return;
            }

            if (_isCurrentStageEndless)
            {
                string cleanName = _currentStageName;
                if (cleanName.StartsWith("ENDLESS ", StringComparison.Ordinal))
                {
                    cleanName = cleanName.Substring(8);
                }
                _stageText.text = string.Format("ENDLESS • STAGE {0} • {1}", _currentStageNumber, cleanName);
                _stageText.color = Color.Lerp(MaterialPalette.PortalVioletColor, GothicUIBuilder.ParchmentIvory, 0.30f);
            }
            else
            {
                _stageText.text = string.Format("STAGE {0}/3 • {1}", Mathf.Clamp(_currentStageNumber, 1, 3), _currentStageName);
                _stageText.color = _currentStageNumber >= 3 ? GothicUIBuilder.BloodGlow : GothicUIBuilder.HolyGold;
            }
        }

        private void RefreshDifficultyPill()
        {
            if (_difficultyText == null || _difficultyPillBg == null)
            {
                return;
            }

            if (_currentGreedStacks > 0)
            {
                _difficultyPillBg.color = GreedPillBg;
                _difficultyText.text = string.Format("DIFF {0:F2}x  •  GREED x{1}", _currentDifficultyMult, _currentGreedStacks);
                _difficultyText.color = GothicUIBuilder.HolyGold;
            }
            else
            {
                _difficultyPillBg.color = NormalDiffPillBg;
                _difficultyText.text = string.Format("DIFF {0:F2}x", _currentDifficultyMult);
                _difficultyText.color = _currentDifficultyMult >= 1.5f ? GothicUIBuilder.HolyGold : GothicUIBuilder.AshSilver;
            }
        }

        private void RefreshSilverDisplays(int totalBankedSilver, int runSilver, bool popHudBadge)
        {
            if (_titleSilverText != null)
            {
                _titleSilverText.text = string.Format("SILVER: {0}", Mathf.Max(0, totalBankedSilver));
            }
            if (_hudSilverText != null)
            {
                _hudSilverText.text = string.Format("SILVER: +{0}", Mathf.Max(0, runSilver));
            }

            if (popHudBadge && _hudSilverRect != null)
            {
                _hudSilverPopScale = 1.22f;
                _hudSilverRect.localScale = new Vector3(_hudSilverPopScale, _hudSilverPopScale, 1f);
            }
        }

        private void RefreshStageClearSnapshot()
        {
            if (_stageClearStatsText == null)
            {
                return;
            }

            int lv = (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
                ? PlayerController.Instance.Stats.Level
                : 1;
            int kills = GameManager.Instance != null ? GameManager.Instance.TotalKills : 0;
            int runSilver = GameManager.Instance != null ? GameManager.Instance.RunSilverEarned : _currentRunSilver;
            float diff = GameManager.Instance != null ? GameManager.Instance.GlobalDifficultyMultiplier : _currentDifficultyMult;

            _stageClearStatsText.text = string.Format(
                "LV. {0}   •   SLAIN: {1}   •   SILVER: +{2}   •   DIFF: {3:F2}x",
                lv,
                kills,
                runSilver,
                diff);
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

        private void PopulateUpgradeCard(UpgradeCardView card, UpgradeOption option, int index, bool isShrineCard)
        {
            Color accent = option.AccentColor.a > 0.01f ? option.AccentColor : GothicUIBuilder.AntiqueGold;
            bool isEvo = !isShrineCard && option.IsEvolution;
            card.IsEvolutionCard = isEvo;

            if (isEvo)
            {
                card.BorderImage.color = GothicUIBuilder.HolyGold;
                card.TopStripe.color = GothicUIBuilder.HolyGold;
                card.CrestOuter.color = GothicUIBuilder.HolyGold;
                card.TagBg.color = new Color(0.55f, 0.36f, 0.04f, 0.98f);
                card.TagText.text = "★ MAX EVOLUTION ★";
                card.TagText.color = GothicUIBuilder.HolyGold;
                card.TitleText.text = string.IsNullOrEmpty(option.Title) ? "EVOLVED WEAPON" : option.Title.ToUpperInvariant();
                card.TitleText.color = GothicUIBuilder.HolyGold;
                card.LevelText.text = !string.IsNullOrEmpty(option.SubBadge)
                    ? (option.SubBadge.ToUpperInvariant() + "  •  EVOLVED")
                    : "LV. 4  ->  LV. 5 MAX";
                card.LevelText.color = GothicUIBuilder.ParchmentIvory;
                if (card.EvolutionGlowWash != null)
                {
                    card.EvolutionGlowWash.color = new Color(1.0f, 0.80f, 0.25f, 0.20f);
                }
                if (card.HotkeyBorder != null)
                {
                    card.HotkeyBorder.color = GothicUIBuilder.HolyGold;
                }
            }
            else if (isShrineCard)
            {
                Color shrineRim = Color.Lerp(MaterialPalette.ShrineTealColor, accent, 0.42f);
                card.BorderImage.color = shrineRim;
                card.TopStripe.color = accent;
                card.CrestOuter.color = accent;
                card.TagBg.color = new Color(0.06f, 0.26f, 0.24f, 0.96f);
                card.TagText.text = !string.IsNullOrEmpty(option.TagLabel) ? option.TagLabel.ToUpperInvariant() : "SHRINE BOON";
                card.TagText.color = MaterialPalette.ShrineTealColor;
                card.TitleText.text = string.IsNullOrEmpty(option.Title) ? "Altar Blessing" : option.Title;
                card.TitleText.color = GothicUIBuilder.ParchmentIvory;
                card.LevelText.text = !string.IsNullOrEmpty(option.SubBadge) ? option.SubBadge.ToUpperInvariant() : "PERMANENT BOON";
                card.LevelText.color = GothicUIBuilder.HolyGold;
                if (card.EvolutionGlowWash != null)
                {
                    card.EvolutionGlowWash.color = new Color(MaterialPalette.ShrineTealColor.r, MaterialPalette.ShrineTealColor.g, MaterialPalette.ShrineTealColor.b, 0.08f);
                }
                if (card.HotkeyBorder != null)
                {
                    card.HotkeyBorder.color = MaterialPalette.ShrineTealColor;
                }
            }
            else
            {
                card.BorderImage.color = accent;
                card.TopStripe.color = accent;
                card.CrestOuter.color = accent;
                card.TagBg.color = new Color(accent.r * 0.28f, accent.g * 0.28f, accent.b * 0.28f, 0.96f);
                if (card.EvolutionGlowWash != null)
                {
                    SetImageAlpha(card.EvolutionGlowWash, 0f);
                }
                if (card.HotkeyBorder != null)
                {
                    card.HotkeyBorder.color = GothicUIBuilder.AntiqueGold;
                }

                string tag = !string.IsNullOrEmpty(option.TagLabel)
                    ? option.TagLabel.ToUpperInvariant()
                    : (option.Kind == UpgradeKind.Weapon ? "WEAPON" : (option.Kind == UpgradeKind.Relic ? "RELIC" : "ELIXIR"));
                card.TagText.text = tag;
                card.TagText.color = Color.Lerp(accent, GothicUIBuilder.ParchmentIvory, 0.45f);

                card.TitleText.text = string.IsNullOrEmpty(option.Title) ? "Ancient Blessing" : option.Title;
                card.TitleText.color = GothicUIBuilder.ParchmentIvory;

                if (option.Kind == UpgradeKind.EmergencyHeal)
                {
                    card.LevelText.text = !string.IsNullOrEmpty(option.SubBadge) ? option.SubBadge : "RESTORE & EMPOWER";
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
            }

            card.DescriptionText.text = string.IsNullOrEmpty(option.Description) ? string.Empty : option.Description;
            string actionVerb = isEvo ? "EVOLVE" : (isShrineCard ? "CLAIM" : "SELECT");
            card.HotkeyText.text = MobileInputBridge.ShouldShowTouchControlsByDefault()
                ? ("TAP TO " + actionVerb)
                : string.Format("[ {0} ]   {1}", index + 1, actionVerb);
        }

        private void RefreshLoadoutChips()
        {
            // Weapons Row (all 7 weapons)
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
                    bool evolved = WeaponSystem.Instance.IsWeaponEvolved(wt);

                    chip.Root.SetActive(true);
                    chip.IsEvolved = evolved;

                    if (evolved)
                    {
                        chip.BorderImage.color = GothicUIBuilder.HolyGold;
                        chip.AccentStripe.color = GothicUIBuilder.HolyGold;
                        if (chip.GlowWash != null)
                        {
                            chip.GlowWash.color = new Color(1.0f, 0.82f, 0.28f, 0.22f);
                        }
                        chip.LabelText.text = string.Format("{0} ★MAX", GetEvolvedShortTag(wt));
                        chip.LabelText.color = GothicUIBuilder.HolyGold;
                    }
                    else
                    {
                        chip.BorderImage.color = Color.Lerp(GothicUIBuilder.MutedGold, accent, 0.55f);
                        chip.AccentStripe.color = accent;
                        if (chip.GlowWash != null)
                        {
                            SetImageAlpha(chip.GlowWash, 0f);
                        }
                        chip.LabelText.text = string.Format("{0} Lv.{1}", WeaponData.GetShortTag(wt), lv);
                        chip.LabelText.color = GothicUIBuilder.ParchmentIvory;
                    }
                }
            }
            for (int i = weaponSlot; i < _weaponChips.Count; i++)
            {
                _weaponChips[i].IsEvolved = false;
                _weaponChips[i].Root.SetActive(false);
            }

            // Relics Row (all 5 relics)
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
                    chip.IsEvolved = false;
                    chip.AccentStripe.color = accent;
                    chip.BorderImage.color = Color.Lerp(GothicUIBuilder.MutedGold, accent, 0.45f);
                    if (chip.GlowWash != null)
                    {
                        SetImageAlpha(chip.GlowWash, 0f);
                    }
                    chip.LabelText.text = string.Format("{0} Lv.{1}", PlayerStats.GetRelicShortTag(rt), lv);
                    chip.LabelText.color = lv >= PlayerStats.MaxRelicLevel ? GothicUIBuilder.HolyGold : GothicUIBuilder.AshSilver;
                }
            }
            for (int i = relicSlot; i < _relicChips.Count; i++)
            {
                _relicChips[i].Root.SetActive(false);
            }
        }

        private void RefreshRareCoreChips()
        {
            int coreSlot = 0;
            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerStats stats = PlayerController.Instance.Stats;
                RareCoreType[] allCores = RareCoreData.AllCores;
                for (int i = 0; i < allCores.Length && coreSlot < _rareCoreChips.Count; i++)
                {
                    RareCoreType coreType = allCores[i];
                    int count = stats.GetRareCoreCount(coreType);
                    if (count <= 0)
                    {
                        continue;
                    }

                    RareCoreConfig cfg = RareCoreData.GetConfig(coreType);
                    RareCoreChipView chip = _rareCoreChips[coreSlot++];
                    chip.Root.SetActive(true);
                    chip.IconOuter.color = cfg.AccentColor;
                    chip.BorderImage.color = Color.Lerp(GothicUIBuilder.HolyGold, cfg.AccentColor, 0.50f);
                    chip.LabelText.text = string.Format("{0} x{1}", cfg.ShortTag, count);
                    chip.LabelText.color = Color.Lerp(cfg.AccentColor, GothicUIBuilder.ParchmentIvory, 0.55f);
                }
            }

            for (int i = coreSlot; i < _rareCoreChips.Count; i++)
            {
                _rareCoreChips[i].Root.SetActive(false);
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
            int runSilver = GameManager.Instance != null ? GameManager.Instance.RunSilverEarned : _currentRunSilver;
            int chests = GameManager.Instance != null ? GameManager.Instance.ChestsOpened : 0;

            if (stats != null)
            {
                SinHeroConfig heroCfg = SinHeroData.GetConfig(stats.ActiveHero);
                int dmgPct = Mathf.RoundToInt(stats.GetDynamicDamageMultiplier() * 100f);
                int cdrPct = Mathf.RoundToInt((1f - stats.CooldownMultiplier) * 100f);
                int critPct = Mathf.RoundToInt(stats.CritChance * 100f);
                _pauseStatsLeftText.text = string.Format(
                    "<color=#FFD166>SIN:</color>  {0}\n<color=#C89B4B>DMG:</color>  {1}%\n<color=#C89B4B>SPD:</color>  {2:F1} m/s\n<color=#C89B4B>CDR / CRIT:</color>  -{3}% / {4}%",
                    heroCfg.DisplayName,
                    dmgPct,
                    stats.MoveSpeed,
                    cdrPct,
                    critPct);

                _pauseStatsRightText.text = string.Format(
                    "<color=#C89B4B>HP:</color>  {0} / {1}\n<color=#C89B4B>SILVER:</color>  +{2}\n<color=#C89B4B>CHESTS:</color>  {3}\n<color=#C89B4B>SLAIN:</color>  {4}",
                    Mathf.CeilToInt(stats.CurrentHealth),
                    Mathf.RoundToInt(stats.MaxHealth),
                    runSilver,
                    chests,
                    totalKills);
            }
            else
            {
                _pauseStatsLeftText.text = "SIN:  IRA\nDMG:  100%\nSPD:  6.5 m/s\nCDR / CRIT:  0% / 15%";
                _pauseStatsRightText.text = "HP:  100 / 100\nSILVER:  +" + runSilver + "\nCHESTS:  " + chests + "\nSLAIN:  " + totalKills;
            }
        }

        private void PopulateSummaryModal(RunSummary summary)
        {
            if (summary.IsVictory)
            {
                if (_summaryBoxBorder != null) _summaryBoxBorder.color = GothicUIBuilder.HolyGold;
                if (_summaryTitleText != null)
                {
                    _summaryTitleText.text = summary.IsEndless ? "ETERNAL SOVEREIGN" : "ECLIPSE VANQUISHED";
                    _summaryTitleText.color = GothicUIBuilder.HolyGold;
                }
                if (_summarySubtitleText != null)
                {
                    _summarySubtitleText.text = "THE SANCTUM BOWS TO YOUR SIN — SILVER SAFELY BANKED";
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
                    _summarySubtitleText.text = "YOUR RUN ENDS — EARNED SILVER REMAINS IN YOUR VAULT";
                    _summarySubtitleText.color = GothicUIBuilder.AshSilver;
                }
            }

            SinHeroConfig heroCfg = SinHeroData.GetConfig(summary.HeroUsed);
            if (_summaryRows[0] != null)
            {
                _summaryRows[0].ValueText.text = string.Format("{0} — {1}", heroCfg.DisplayName, heroCfg.SinTitle);
                _summaryRows[0].ValueText.color = Color.Lerp(heroCfg.PrimaryColor, GothicUIBuilder.ParchmentIvory, 0.25f);
            }

            int stageReached = Mathf.Max(1, summary.StageReached);
            if (_summaryRows[1] != null)
            {
                _summaryRows[1].ValueText.text = summary.IsEndless
                    ? string.Format("STAGE {0}  [ENDLESS]", stageReached)
                    : string.Format("STAGE {0} / 3", Mathf.Clamp(stageReached, 1, 3));
                _summaryRows[1].ValueText.color = summary.IsEndless
                    ? Color.Lerp(MaterialPalette.PortalVioletColor, GothicUIBuilder.ParchmentIvory, 0.30f)
                    : GothicUIBuilder.ParchmentIvory;
            }

            if (_summaryRows[2] != null)
            {
                _summaryRows[2].ValueText.text = string.Format("+{0} SILVER  (BANK: {1})", Mathf.Max(0, summary.SilverEarned), MetaProgressionManager.BankedSilver);
                _summaryRows[2].ValueText.color = GothicUIBuilder.HolyGold;
            }

            if (_summaryRows[3] != null)
            {
                _summaryRows[3].ValueText.text = Mathf.Max(0, summary.ChestsOpened).ToString();
                _summaryRows[3].ValueText.color = summary.ChestsOpened > 0 ? GothicUIBuilder.HolyGold : GothicUIBuilder.ParchmentIvory;
            }

            if (_summaryRows[4] != null)
            {
                _summaryRows[4].ValueText.text = summary.TotalKills.ToString();
                _summaryRows[4].ValueText.color = GothicUIBuilder.ParchmentIvory;
            }

            if (_summaryRows[5] != null)
            {
                _summaryRows[5].ValueText.text = string.Format(
                    "LV. {0}  ({1}/7 WPN • {2}/5 RLC)",
                    Mathf.Max(1, summary.FinalLevel),
                    summary.WeaponsUnlocked,
                    summary.RelicsUnlocked);
                _summaryRows[5].ValueText.color = GothicUIBuilder.SoulCyan;
            }

            if (_summaryRows[6] != null)
            {
                _summaryRows[6].ValueText.text = FormatTime(summary.ElapsedSeconds);
                _summaryRows[6].ValueText.color = GothicUIBuilder.ParchmentIvory;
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

        private void OnClaimChestRewardClicked()
        {
            if (GameManager.Instance != null
                && GameManager.Instance.CurrentState == GameState.ChestReward
                && Time.unscaledTime - _chestOpenedUnscaledTime >= 0.15f)
            {
                GameManager.Instance.ClaimChestRewardAndResume();
            }
        }

        private void OnEnterEndlessClicked()
        {
            if (GameManager.Instance != null
                && GameManager.Instance.CurrentState == GameState.StageClear
                && Time.unscaledTime - _stageClearOpenedUnscaledTime >= 0.18f)
            {
                GameManager.Instance.EnterEndlessMode();
            }
        }

        private void OnClaimVictoryClicked()
        {
            if (GameManager.Instance != null
                && GameManager.Instance.CurrentState == GameState.StageClear
                && Time.unscaledTime - _stageClearOpenedUnscaledTime >= 0.18f)
            {
                GameManager.Instance.TriggerVictory();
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

        private void OnQuitClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.QuitGame();
            }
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

        private static void SetButtonFillColors(Button button, Color fillColor, Color borderColor)
        {
            if (button == null)
            {
                return;
            }

            Color hoverColor = Color.Lerp(fillColor, borderColor, 0.34f);
            hoverColor.a = 1f;
            Color pressedColor = new Color(fillColor.r * 0.65f, fillColor.g * 0.65f, fillColor.b * 0.65f, 1f);

            ColorBlock cb = button.colors;
            cb.normalColor = fillColor;
            cb.highlightedColor = hoverColor;
            cb.pressedColor = pressedColor;
            cb.selectedColor = hoverColor;
            button.colors = cb;
        }

        private static string GetCompactWeaponName(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.BloodScythe:        return "BLOOD SCYTHE";
                case WeaponType.SoulOrbs:           return "SOUL LANTERNS";
                case WeaponType.AbyssalBolts:       return "ABYSSAL BOLTS";
                case WeaponType.CathedralLightning: return "LIGHTNING";
                case WeaponType.CursedFlame:        return "CURSED FLAME";
                case WeaponType.BloodChains:        return "BLOOD CHAINS";
                case WeaponType.FrostMire:          return "FROST MIRE";
                default:                            return type.ToString().ToUpperInvariant();
            }
        }

        private static string GetEvolvedShortTag(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.BloodScythe:        return "VTX";
                case WeaponType.SoulOrbs:           return "HLO";
                case WeaponType.AbyssalBolts:       return "BRG";
                case WeaponType.CathedralLightning: return "TMP";
                case WeaponType.CursedFlame:        return "CLD";
                case WeaponType.BloodChains:        return "DMN";
                case WeaponType.FrostMire:          return "OBL";
                default:                            return WeaponData.GetShortTag(type);
            }
        }

        private static string ResolveShrineTitle(ShrineType shrineType)
        {
            switch (shrineType)
            {
                case ShrineType.Charge:    return "CHARGE SHRINE AWAKENS";
                case ShrineType.Succ:      return "SHRINE OF SUCC AWAKENS";
                case ShrineType.Challenge: return "CHALLENGE SHRINE REWARD";
                case ShrineType.Greed:     return "GREED SHRINE PACT";
                default:                   return "ANCIENT SHRINE AWAKENS";
            }
        }

        private static string ResolveFallbackStageName(int stageNumber)
        {
            int themeIndex = ((Mathf.Max(1, stageNumber) - 1) % 3);
            switch (themeIndex)
            {
                case 0:  return "MOONLIT CATHEDRAL";
                case 1:  return "GOLDEN ASH CRYPT";
                default: return "CRIMSON ECLIPSE PALACE";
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
