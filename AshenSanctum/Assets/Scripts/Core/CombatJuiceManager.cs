using UnityEngine;

namespace AshenSanctum
{
    /// <summary>
    /// Drives responsive micro-hitstop time-dilation and the Blood Frenzy kill-streak combo engine.
    /// Strictly respects non-Playing GameStates (LevelUp, Paused, Title, GameOver, Victory) so Time.timeScale = 0f
    /// is never overwritten during UI modals or end-of-run transitions.
    /// </summary>
    public class CombatJuiceManager : MonoBehaviour
    {
        public static CombatJuiceManager Instance { get; private set; }

        private const float HitstopTimeScale = 0.06f;
        private const float HitstopMinCooldownSec = 0.14f;
        private const float MaxHitstopDurationSec = 0.10f;
        private const float ComboWindowSec = 3.2f;

        private static readonly int[] MilestoneThresholds = { 10, 25, 50, 75, 100, 150, 200 };

        private bool _hitstopActive;
        private float _hitstopRemainingUnscaled;
        private float _lastHitstopUnscaledTime = -10f;

        private int _currentStreak;
        private float _streakTimer;

        public int CurrentStreak => _currentStreak;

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
            GameEvents.OnHitstopRequested += RequestHitstop;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnRunStarted += HandleRunStarted;
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
        }

        private void OnDisable()
        {
            GameEvents.OnHitstopRequested -= RequestHitstop;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnRunStarted -= HandleRunStarted;
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;

            if (_hitstopActive)
            {
                _hitstopActive = false;
                _hitstopRemainingUnscaled = 0f;
                if (IsCurrentlyPlaying())
                {
                    Time.timeScale = 1f;
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void RequestHitstop(float durationSec)
        {
            if (durationSec <= 0f)
            {
                return;
            }

            // CRITICAL SAFETY: Only apply hitstop while actively in GameState.Playing
            if (!IsCurrentlyPlaying())
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now - _lastHitstopUnscaledTime < HitstopMinCooldownSec)
            {
                return;
            }

            float clampedDuration = Mathf.Clamp(durationSec, 0.01f, MaxHitstopDurationSec);
            _lastHitstopUnscaledTime = now;
            _hitstopActive = true;
            _hitstopRemainingUnscaled = clampedDuration;
            Time.timeScale = HitstopTimeScale;
        }

        private void Update()
        {
            UpdateHitstop();
            UpdateKillStreakWindow();
        }

        private void UpdateHitstop()
        {
            if (!_hitstopActive)
            {
                return;
            }

            // Immediately cancel without touching Time.timeScale if game transitioned away from Playing
            if (!IsCurrentlyPlaying())
            {
                _hitstopActive = false;
                _hitstopRemainingUnscaled = 0f;
                return;
            }

            _hitstopRemainingUnscaled -= Time.unscaledDeltaTime;
            if (_hitstopRemainingUnscaled <= 0f)
            {
                _hitstopActive = false;
                _hitstopRemainingUnscaled = 0f;

                if (IsCurrentlyPlaying())
                {
                    Time.timeScale = 1f;
                }
            }
        }

        private void UpdateKillStreakWindow()
        {
            if (_currentStreak <= 0)
            {
                return;
            }

            if (!IsCurrentlyPlaying())
            {
                return;
            }

            _streakTimer -= Time.deltaTime;
            if (_streakTimer <= 0f)
            {
                _currentStreak = 0;
                _streakTimer = 0f;
                GameEvents.RaiseKillStreakUpdated(0, string.Empty);
            }
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (newState != GameState.Playing)
            {
                // Immediately cancel active hitstop and strictly preserve Time.timeScale = 0f for modals/menus
                _hitstopActive = false;
                _hitstopRemainingUnscaled = 0f;

                if (newState == GameState.Title)
                {
                    ResetStreak(true);
                }
            }
        }

        private void HandleRunStarted()
        {
            _hitstopActive = false;
            _hitstopRemainingUnscaled = 0f;
            _lastHitstopUnscaledTime = -10f;
            ResetStreak(true);
        }

        private void HandleEnemyKilled(EnemyType enemyType, Vector3 worldPos, bool isBoss)
        {
            _currentStreak++;
            _streakTimer = ComboWindowSec;

            if (_currentStreak >= 5)
            {
                string tierTitle = GetTierTitle(_currentStreak);
                GameEvents.RaiseKillStreakUpdated(_currentStreak, tierTitle);
            }

            if (IsMilestoneThreshold(_currentStreak))
            {
                GameEvents.RaisePlaySfx(SfxType.KillStreak, 1.0f);
                GameEvents.RaiseCameraFovPunch(-1.8f, 0.25f);

                if (_currentStreak >= 25)
                {
                    GameEvents.RaiseArenaLightningFlash(0.45f, MaterialPalette.BloodGlowColor);
                }
            }
        }

        private void ResetStreak(bool notifyListeners)
        {
            bool hadStreak = _currentStreak > 0;
            _currentStreak = 0;
            _streakTimer = 0f;

            if (notifyListeners || hadStreak)
            {
                GameEvents.RaiseKillStreakUpdated(0, string.Empty);
            }
        }

        private static bool IsCurrentlyPlaying()
        {
            return GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing;
        }

        private static string GetTierTitle(int streak)
        {
            if (streak >= 100) return "GOD OF ASH!";
            if (streak >= 50) return "ECLIPSE RAMPAGE!";
            if (streak >= 25) return "CRIMSON SLAUGHTER!";
            if (streak >= 10) return "CARNAGE!";
            if (streak >= 5) return "BLOOD RUSH";
            return string.Empty;
        }

        private static bool IsMilestoneThreshold(int streak)
        {
            for (int i = 0; i < MilestoneThresholds.Length; i++)
            {
                if (MilestoneThresholds[i] == streak)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
