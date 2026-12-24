using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; }
        public float ElapsedRunTime { get; private set; }
        public float TargetRunDuration => 300f;
        public float BossSpawnTime => 210f;
        public int TotalKills { get; private set; }
        public bool IsBossDefeated { get; private set; }
        public bool IsPlaying => CurrentState == GameState.Playing;

        private Coroutine _victoryCoroutine;
        private bool _hasEndedRun;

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

        public void Initialize()
        {
            StopVictoryCoroutineIfRunning();
            ElapsedRunTime = 0f;
            TotalKills = 0;
            IsBossDefeated = false;
            _hasEndedRun = false;

            CurrentState = GameState.Title;
            Time.timeScale = 0f;
            GameEvents.RaiseGameStateChanged(GameState.Title);
        }

        public void StartNewRun()
        {
            StopVictoryCoroutineIfRunning();

            ElapsedRunTime = 0f;
            TotalKills = 0;
            IsBossDefeated = false;
            _hasEndedRun = false;

            if (VFXManager.Instance != null)
            {
                VFXManager.Instance.ClearActiveVfx();
            }

            if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.ClearAll();
            }

            if (GothicArenaBuilder.Instance != null)
            {
                GothicArenaBuilder.Instance.SetBloodEclipseIntensity(0f);
            }

            if (ProceduralAudioManager.Instance != null)
            {
                ProceduralAudioManager.Instance.SetBossMusicIntensity(false);
            }

            if (WaveDirector.Instance != null)
            {
                WaveDirector.Instance.ResetForNewRun();
            }

            if (UpgradeSystem.Instance != null)
            {
                UpgradeSystem.Instance.ResetForNewRun();
            }

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ResetForNewRun();
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ResetForNewRun();
            }

            if (WeaponSystem.Instance != null)
            {
                WeaponSystem.Instance.ResetForNewRun();
            }

            if (IsometricCamera.Instance != null)
            {
                IsometricCamera.Instance.ResetForNewRun();
            }

            CurrentState = GameState.Playing;
            Time.timeScale = 1f;

            GameEvents.RaiseGameStateChanged(GameState.Playing);
            GameEvents.RaiseRunStarted();
            GameEvents.RaiseLoadoutChanged();
            GameEvents.RaiseKillCountChanged(0);
            GameEvents.RaiseRunTimerUpdated(0f, TargetRunDuration);
            GameEvents.RaiseBannerAnnouncement("SURVIVE THE BLOOD ECLIPSE", 3.2f);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                CurrentState = GameState.Paused;
                Time.timeScale = 0f;
                GameEvents.RaiseGameStateChanged(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                ResumeGame();
            }
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused)
            {
                return;
            }

            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            GameEvents.RaiseGameStateChanged(GameState.Playing);
        }

        public void ReturnToTitle()
        {
            StopVictoryCoroutineIfRunning();

            ElapsedRunTime = 0f;
            TotalKills = 0;
            IsBossDefeated = false;
            _hasEndedRun = false;

            if (WaveDirector.Instance != null)
            {
                WaveDirector.Instance.ResetForNewRun();
            }

            if (WeaponSystem.Instance != null)
            {
                WeaponSystem.Instance.ResetForNewRun();
            }

            if (VFXManager.Instance != null)
            {
                VFXManager.Instance.ClearActiveVfx();
            }

            if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.ClearAll();
            }

            if (GothicArenaBuilder.Instance != null)
            {
                GothicArenaBuilder.Instance.SetBloodEclipseIntensity(0f);
            }

            if (ProceduralAudioManager.Instance != null)
            {
                ProceduralAudioManager.Instance.SetBossMusicIntensity(false);
            }

            if (UpgradeSystem.Instance != null)
            {
                UpgradeSystem.Instance.ResetForNewRun();
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ResetForNewRun();
            }

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ResetForNewRun();
            }

            CurrentState = GameState.Title;
            Time.timeScale = 0f;
            GameEvents.RaiseGameStateChanged(GameState.Title);
        }

        public void EnterLevelUpState(int newLevel, List<UpgradeOption> options)
        {
            if (_hasEndedRun || CurrentState == GameState.GameOver || CurrentState == GameState.Victory)
            {
                return;
            }

            CurrentState = GameState.LevelUp;
            Time.timeScale = 0f;

            GameEvents.RaiseGameStateChanged(GameState.LevelUp);
            GameEvents.RaisePlaySfx(SfxType.LevelUp, 1f);

            Vector3 playerPos = PlayerController.Instance != null
                ? PlayerController.Instance.transform.position
                : Vector3.zero;
            GameEvents.RaiseSpawnVfx(VfxType.LevelUpPillar, playerPos, Quaternion.identity, 1f);
            GameEvents.RaiseLevelUpOffered(newLevel, options);
        }

        public void SelectUpgradeOption(int optionIndex)
        {
            if (CurrentState != GameState.LevelUp)
            {
                return;
            }

            if (UpgradeSystem.Instance != null)
            {
                UpgradeSystem.Instance.ApplyOption(optionIndex);
            }

            if (PlayerController.Instance != null
                && PlayerController.Instance.Stats != null
                && PlayerController.Instance.Stats.HasPendingLevelUps)
            {
                int nextLevel = PlayerController.Instance.Stats.ConsumeNextPendingLevel();
                List<UpgradeOption> nextOptions = UpgradeSystem.Instance != null
                    ? UpgradeSystem.Instance.RollUpgradeOptions(3)
                    : new List<UpgradeOption>();
                EnterLevelUpState(nextLevel, nextOptions);
                return;
            }

            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            GameEvents.RaiseGameStateChanged(GameState.Playing);
        }

        public void RegisterKill(EnemyType enemyType, Vector3 deathPos, bool isBoss)
        {
            TotalKills++;

            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerController.Instance.Stats.OnEnemyKilledLeechCheck();
            }

            GameEvents.RaiseEnemyKilled(enemyType, deathPos, isBoss);
            GameEvents.RaiseKillCountChanged(TotalKills);

            if (isBoss && !IsBossDefeated)
            {
                IsBossDefeated = true;

                if (WeaponSystem.Instance != null)
                {
                    WeaponSystem.Instance.ClearEnemyProjectiles();
                }

                if (ProceduralAudioManager.Instance != null)
                {
                    ProceduralAudioManager.Instance.SetBossMusicIntensity(false);
                }

                if (GothicArenaBuilder.Instance != null)
                {
                    GothicArenaBuilder.Instance.SetBloodEclipseIntensity(0.2f);
                }

                GameEvents.RaiseCameraShake(0.65f, 0.45f);
                GameEvents.RaiseBannerAnnouncement("LORD MALAKOR VANQUISHED!", 2.4f);

                StopVictoryCoroutineIfRunning();
                _victoryCoroutine = StartCoroutine(DelayedVictoryRoutine());
            }
        }

        public void TriggerVictory()
        {
            if (_hasEndedRun)
            {
                return;
            }

            _hasEndedRun = true;
            StopVictoryCoroutineIfRunning();

            CurrentState = GameState.Victory;
            Time.timeScale = 0f;

            GameEvents.RaiseGameStateChanged(GameState.Victory);
            GameEvents.RaisePlaySfx(SfxType.Victory, 1f);
            GameEvents.RaiseRunEnded(BuildRunSummary(true));
        }

        public void TriggerGameOver()
        {
            if (_hasEndedRun)
            {
                return;
            }

            _hasEndedRun = true;
            StopVictoryCoroutineIfRunning();

            CurrentState = GameState.GameOver;
            Time.timeScale = 0f;

            GameEvents.RaiseGameStateChanged(GameState.GameOver);
            GameEvents.RaisePlaySfx(SfxType.GameOver, 1f);
            GameEvents.RaiseRunEnded(BuildRunSummary(false));
        }

        public RunSummary BuildRunSummary(bool isVictory)
        {
            int finalLevel = 1;
            int relicsUnlocked = 0;

            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerStats stats = PlayerController.Instance.Stats;
                finalLevel = stats.Level;
                foreach (KeyValuePair<RelicType, int> kvp in stats.RelicLevels)
                {
                    if (kvp.Value > 0)
                    {
                        relicsUnlocked++;
                    }
                }
            }

            int weaponsUnlocked = 0;
            if (WeaponSystem.Instance != null)
            {
                foreach (KeyValuePair<WeaponType, int> kvp in WeaponSystem.Instance.ActiveWeapons)
                {
                    if (kvp.Value > 0)
                    {
                        weaponsUnlocked++;
                    }
                }
            }

            RunSummary summary = new RunSummary
            {
                IsVictory = isVictory,
                ElapsedSeconds = ElapsedRunTime,
                FinalLevel = finalLevel,
                TotalKills = TotalKills,
                BossDefeated = IsBossDefeated,
                WeaponsUnlocked = weaponsUnlocked,
                RelicsUnlocked = relicsUnlocked
            };

            return summary;
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.M))
            {
                if (ProceduralAudioManager.Instance != null)
                {
                    ProceduralAudioManager.Instance.ToggleMute();
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (CurrentState == GameState.Playing || CurrentState == GameState.Paused)
                {
                    TogglePause();
                }
            }

            if (IsPlaying)
            {
                ElapsedRunTime += Time.deltaTime;
                GameEvents.RaiseRunTimerUpdated(ElapsedRunTime, TargetRunDuration);
            }
        }

        private IEnumerator DelayedVictoryRoutine()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            _victoryCoroutine = null;

            if (!_hasEndedRun && CurrentState != GameState.Title)
            {
                TriggerVictory();
            }
        }

        private void StopVictoryCoroutineIfRunning()
        {
            if (_victoryCoroutine != null)
            {
                StopCoroutine(_victoryCoroutine);
                _victoryCoroutine = null;
            }
        }
    }
}
