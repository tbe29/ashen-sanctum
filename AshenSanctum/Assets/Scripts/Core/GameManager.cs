using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; }
        public float ElapsedRunTime { get; private set; }
        public float StageElapsedTime { get; private set; }
        public float StageBossSpawnTime => IsEndlessMode ? 75f : 120f;
        public float TargetRunDuration => StageBossSpawnTime;
        public float BossSpawnTime => StageBossSpawnTime;

        public int CurrentStage { get; private set; }
        public bool IsEndlessMode { get; private set; }
        public float GlobalDifficultyMultiplier { get; private set; }
        public int GreedStacks { get; private set; }
        public float GreedSilverMultiplier => 1f + 0.25f * GreedStacks;
        public float GreedExpMultiplier => 1f + 0.15f * GreedStacks;

        public int RunSilverEarned { get; private set; }
        public int ChestsOpened { get; private set; }
        public int TotalKills { get; private set; }
        public bool IsBossDefeated { get; private set; }
        public bool IsPlaying => CurrentState == GameState.Playing;

        private bool _anyBossDefeated;
        private bool _hasEndedRun;
        private bool _silverBankedForRun;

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
            MetaProgressionManager.Initialize();
            EnsureInteractableManager();

            ElapsedRunTime = 0f;
            StageElapsedTime = 0f;
            CurrentStage = 1;
            IsEndlessMode = false;
            GlobalDifficultyMultiplier = 1f;
            GreedStacks = 0;
            RunSilverEarned = 0;
            ChestsOpened = 0;
            TotalKills = 0;
            IsBossDefeated = false;
            _anyBossDefeated = false;
            _hasEndedRun = false;
            _silverBankedForRun = false;

            CurrentState = GameState.Title;
            Time.timeScale = 0f;

            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
            GameEvents.RaiseSilverChanged(MetaProgressionManager.BankedSilver, 0);
            GameEvents.RaiseDifficultyChanged(GlobalDifficultyMultiplier, GreedStacks);
            GameEvents.RaiseGameStateChanged(GameState.Title);
        }

        public void StartNewRun()
        {
            MetaProgressionManager.Initialize();

            ElapsedRunTime = 0f;
            StageElapsedTime = 0f;
            CurrentStage = 1;
            IsEndlessMode = false;
            GlobalDifficultyMultiplier = 1f;
            GreedStacks = 0;
            RunSilverEarned = 0;
            ChestsOpened = 0;
            TotalKills = 0;
            IsBossDefeated = false;
            _anyBossDefeated = false;
            _hasEndedRun = false;
            _silverBankedForRun = false;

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
                GothicArenaBuilder.Instance.ApplyStageTheme(StageTheme.MoonlitCathedral);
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
                PlayerController.Instance.ApplySelectedHero(MetaProgressionManager.SelectedHero);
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

            ArenaInteractableManager interactables = EnsureInteractableManager();
            interactables.SetupForStage(1, false);

            CurrentState = GameState.Playing;
            Time.timeScale = 1f;

            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
            GameEvents.RaiseGameStateChanged(GameState.Playing);
            GameEvents.RaiseRunStarted();
            GameEvents.RaiseStageChanged(1, "MOONLIT CATHEDRAL", false);
            GameEvents.RaiseSilverChanged(MetaProgressionManager.BankedSilver, RunSilverEarned);
            GameEvents.RaiseDifficultyChanged(GlobalDifficultyMultiplier, GreedStacks);
            GameEvents.RaiseLoadoutChanged();
            GameEvents.RaiseKillCountChanged(0);
            GameEvents.RaiseRunTimerUpdated(0f, StageBossSpawnTime);
            GameEvents.RaiseBannerAnnouncement("STAGE 1 — MOONLIT CATHEDRAL", 3.2f);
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
            ElapsedRunTime = 0f;
            StageElapsedTime = 0f;
            CurrentStage = 1;
            IsEndlessMode = false;
            GlobalDifficultyMultiplier = 1f;
            GreedStacks = 0;
            RunSilverEarned = 0;
            ChestsOpened = 0;
            TotalKills = 0;
            IsBossDefeated = false;
            _anyBossDefeated = false;
            _hasEndedRun = false;
            _silverBankedForRun = false;

            if (ArenaInteractableManager.Instance != null)
            {
                ArenaInteractableManager.Instance.ClearAll();
            }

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
                GothicArenaBuilder.Instance.ApplyStageTheme(StageTheme.MoonlitCathedral);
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
                PlayerController.Instance.ApplySelectedHero(MetaProgressionManager.SelectedHero);
                PlayerController.Instance.ResetForNewRun();
            }

            if (GameUIManager.Instance != null)
            {
                GameUIManager.Instance.ResetForNewRun();
            }

            CurrentState = GameState.Title;
            Time.timeScale = 0f;

            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
            GameEvents.RaiseSilverChanged(MetaProgressionManager.BankedSilver, 0);
            GameEvents.RaiseDifficultyChanged(GlobalDifficultyMultiplier, GreedStacks);
            GameEvents.RaiseGameStateChanged(GameState.Title);
        }

        public void AddRunSilver(int rawAmount)
        {
            if (rawAmount <= 0)
            {
                return;
            }

            float playerMult = (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
                ? PlayerController.Instance.Stats.SilverMultiplier
                : 1f;
            float totalMult = Mathf.Max(0.1f, playerMult * GreedSilverMultiplier);
            int awarded = Mathf.Max(1, Mathf.RoundToInt(rawAmount * totalMult));

            RunSilverEarned += awarded;
            GameEvents.RaiseSilverChanged(MetaProgressionManager.BankedSilver, RunSilverEarned);
        }

        public void AddGreedStack()
        {
            GreedStacks++;
            GlobalDifficultyMultiplier = 1f + 0.12f * GreedStacks;
            GameEvents.RaiseDifficultyChanged(GlobalDifficultyMultiplier, GreedStacks);
        }

        public void EnterLevelUpState(int newLevel, List<UpgradeOption> options)
        {
            if (_hasEndedRun || CurrentState == GameState.GameOver || CurrentState == GameState.Victory || CurrentState == GameState.Title)
            {
                return;
            }

            CurrentState = GameState.LevelUp;
            Time.timeScale = 0f;

            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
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

            ResumePlayingOrPendingLevelUp();
        }

        public void EnterShrineChoiceState(ShrineType shrineType, List<UpgradeOption> options)
        {
            if (_hasEndedRun || CurrentState == GameState.GameOver || CurrentState == GameState.Victory || CurrentState == GameState.Title)
            {
                return;
            }

            CurrentState = GameState.ShrineChoice;
            Time.timeScale = 0f;

            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
            GameEvents.RaiseGameStateChanged(GameState.ShrineChoice);
            GameEvents.RaiseShrineOffered(shrineType, options);
        }

        public void SelectShrineOption(int index)
        {
            if (CurrentState != GameState.ShrineChoice)
            {
                return;
            }

            if (UpgradeSystem.Instance != null)
            {
                UpgradeSystem.Instance.ApplyShrineOption(index);
            }

            ResumePlayingOrPendingLevelUp();
        }

        public void EnterChestRewardState(RareCoreType coreType)
        {
            if (_hasEndedRun || CurrentState == GameState.GameOver || CurrentState == GameState.Victory || CurrentState == GameState.Title)
            {
                return;
            }

            ChestsOpened++;

            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerController.Instance.Stats.AddRareCore(coreType);
            }

            // Chests also grant a celebratory Silver bonus scaled by stage & Silver multiplier
            AddRunSilver(10 + 4 * CurrentStage);

            RareCoreConfig cfg = RareCoreData.GetConfig(coreType);

            CurrentState = GameState.ChestReward;
            Time.timeScale = 0f;

            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
            GameEvents.RaiseGameStateChanged(GameState.ChestReward);
            GameEvents.RaiseChestRewarded(coreType, cfg.DisplayName, cfg.Description, cfg.AccentColor);
        }

        public void ClaimChestRewardAndResume()
        {
            if (CurrentState != GameState.ChestReward)
            {
                return;
            }

            GameEvents.RaisePlaySfx(SfxType.ButtonClick, 1f);
            ResumePlayingOrPendingLevelUp();
        }

        public void EnterStageClearChoiceState()
        {
            if (_hasEndedRun || CurrentState == GameState.GameOver || CurrentState == GameState.Victory || CurrentState == GameState.Title)
            {
                return;
            }

            CurrentState = GameState.StageClear;
            Time.timeScale = 0f;

            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
            GameEvents.RaiseGameStateChanged(GameState.StageClear);
            GameEvents.RaisePlaySfx(SfxType.Victory, 0.9f);
        }

        public void AdvanceToNextStage()
        {
            if (_hasEndedRun || CurrentState == GameState.GameOver || CurrentState == GameState.Victory || CurrentState == GameState.Title)
            {
                return;
            }

            TransitionToStage(CurrentStage + 1, IsEndlessMode);
        }

        public void EnterEndlessMode()
        {
            if (_hasEndedRun || CurrentState == GameState.GameOver || CurrentState == GameState.Victory || CurrentState == GameState.Title)
            {
                return;
            }

            int nextEndlessStage = Mathf.Max(4, CurrentStage + 1);
            TransitionToStage(nextEndlessStage, true);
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
                _anyBossDefeated = true;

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
                    GothicArenaBuilder.Instance.SetBloodEclipseIntensity(0.18f);
                }

                int rawBossSilver = IsEndlessMode
                    ? (80 + 20 * Mathf.Max(1, CurrentStage - 3))
                    : (35 * Mathf.Max(1, CurrentStage));
                int silverBefore = RunSilverEarned;
                AddRunSilver(rawBossSilver);
                int actualSilverGain = Mathf.Max(rawBossSilver, RunSilverEarned - silverBefore);

                GameEvents.RaiseSpawnFloatingText(
                    deathPos + Vector3.up * 2.8f,
                    "+" + actualSilverGain + " SILVER!",
                    MaterialPalette.HolyGoldColor,
                    true
                );

                // Spawn Boss Treasure Chest right near deathPos and Stage Portal offset ~4.2m cleanly away
                Vector3 chestPos = SanitizeBossDropPos(deathPos, 1.4f);
                Vector3 portalPos = ComputePortalOffsetPosition(chestPos, 4.2f);

                ArenaInteractableManager interactables = EnsureInteractableManager();
                interactables.SpawnTreasureChest(chestPos);

                bool offersEndless = !IsEndlessMode && CurrentStage >= 3;
                int nextStageNumber = CurrentStage + 1;
                interactables.SpawnStagePortal(portalPos, nextStageNumber, offersEndless);

                GameEvents.RaiseCameraShake(0.65f, 0.45f);
                GameEvents.RaiseBannerAnnouncement(GetBossDefeatedBanner(enemyType, offersEndless), 3.6f);
            }
        }

        public void TriggerVictory()
        {
            if (_hasEndedRun)
            {
                return;
            }

            _hasEndedRun = true;
            BankRunSilverOnce();

            CurrentState = GameState.Victory;
            Time.timeScale = 0f;

            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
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
            BankRunSilverOnce();

            CurrentState = GameState.GameOver;
            Time.timeScale = 0f;

            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
            GameEvents.RaiseGameStateChanged(GameState.GameOver);
            GameEvents.RaisePlaySfx(SfxType.GameOver, 1f);
            GameEvents.RaiseRunEnded(BuildRunSummary(false));
        }

        public RunSummary BuildRunSummary(bool isVictory)
        {
            int finalLevel = 1;
            int relicsUnlocked = 0;
            SinHeroType heroUsed = MetaProgressionManager.SelectedHero;

            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerStats stats = PlayerController.Instance.Stats;
                finalLevel = stats.Level;
                heroUsed = stats.ActiveHero;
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
                BossDefeated = _anyBossDefeated || IsBossDefeated,
                WeaponsUnlocked = weaponsUnlocked,
                RelicsUnlocked = relicsUnlocked,
                StageReached = Mathf.Max(1, CurrentStage),
                SilverEarned = RunSilverEarned,
                IsEndless = IsEndlessMode,
                HeroUsed = heroUsed,
                ChestsOpened = ChestsOpened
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
                float dt = Time.deltaTime;
                ElapsedRunTime += dt;
                StageElapsedTime += dt;
                GameEvents.RaiseRunTimerUpdated(StageElapsedTime, StageBossSpawnTime);
            }
        }

        private void TransitionToStage(int nextStage, bool endless)
        {
            CurrentStage = Mathf.Max(1, nextStage);
            IsEndlessMode = endless;
            StageElapsedTime = 0f;
            IsBossDefeated = false;

            StageTheme theme = GetThemeForStage(CurrentStage);
            string stageName = GetStageDisplayName(CurrentStage, IsEndlessMode, theme);

            if (VFXManager.Instance != null)
            {
                VFXManager.Instance.ClearActiveVfx();
            }

            if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.ClearAll();
            }

            if (WeaponSystem.Instance != null)
            {
                // Clears projectiles & hazard zones while keeping ALL weapons, evolutions & levels intact!
                WeaponSystem.Instance.ClearAllCombatEntities();
            }

            if (ProceduralAudioManager.Instance != null)
            {
                ProceduralAudioManager.Instance.SetBossMusicIntensity(false);
            }

            if (GothicArenaBuilder.Instance != null)
            {
                GothicArenaBuilder.Instance.SetBloodEclipseIntensity(0f);
                GothicArenaBuilder.Instance.ApplyStageTheme(theme);
            }

            if (PlayerController.Instance != null)
            {
                // Centers player and restores +35% Max HP while preserving level, weapons, relics & Rare Cores!
                PlayerController.Instance.PrepareForNextStage();
            }

            if (IsometricCamera.Instance != null)
            {
                IsometricCamera.Instance.SnapToTarget();
            }

            if (WaveDirector.Instance != null)
            {
                WaveDirector.Instance.ResetForNextStage(CurrentStage, IsEndlessMode);
            }

            ArenaInteractableManager interactables = EnsureInteractableManager();
            interactables.SetupForStage(CurrentStage, IsEndlessMode);

            CurrentState = GameState.Playing;
            Time.timeScale = 1f;

            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
            GameEvents.RaiseGameStateChanged(GameState.Playing);
            GameEvents.RaiseStageChanged(CurrentStage, stageName, IsEndlessMode);
            GameEvents.RaiseDifficultyChanged(GlobalDifficultyMultiplier, GreedStacks);
            GameEvents.RaiseRunTimerUpdated(0f, StageBossSpawnTime);
            GameEvents.RaiseArenaLightningFlash(0.85f, GetStageTransitionFlashColor(theme));
            GameEvents.RaisePlaySfx(SfxType.WaveThunder, 1.0f);

            string banner = IsEndlessMode
                ? ("ENDLESS STAGE " + CurrentStage + " — " + stageName)
                : ("STAGE " + CurrentStage + " — " + stageName);
            GameEvents.RaiseBannerAnnouncement(banner, 3.4f);
        }

        private void ResumePlayingOrPendingLevelUp()
        {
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

        private void BankRunSilverOnce()
        {
            if (_silverBankedForRun)
            {
                return;
            }

            _silverBankedForRun = true;
            if (RunSilverEarned > 0)
            {
                MetaProgressionManager.AddBankedSilver(RunSilverEarned);
            }
        }

        private static ArenaInteractableManager EnsureInteractableManager()
        {
            if (ArenaInteractableManager.Instance != null)
            {
                ArenaInteractableManager.Instance.Initialize();
                return ArenaInteractableManager.Instance;
            }

            GameObject go = new GameObject("ArenaInteractableManager");
            ArenaInteractableManager mgr = go.AddComponent<ArenaInteractableManager>();
            mgr.Initialize();
            return mgr;
        }

        private static StageTheme GetThemeForStage(int stageNumber)
        {
            int idx = Mathf.Max(0, stageNumber - 1) % 3;
            switch (idx)
            {
                case 0:  return StageTheme.MoonlitCathedral;
                case 1:  return StageTheme.GoldenAshCrypt;
                default: return StageTheme.CrimsonEclipsePalace;
            }
        }

        private static string GetStageDisplayName(int stageNumber, bool isEndless, StageTheme theme)
        {
            string baseName;
            switch (theme)
            {
                case StageTheme.MoonlitCathedral:     baseName = "MOONLIT CATHEDRAL"; break;
                case StageTheme.GoldenAshCrypt:       baseName = "GOLDEN ASH CRYPT"; break;
                case StageTheme.CrimsonEclipsePalace: baseName = "CRIMSON ECLIPSE PALACE"; break;
                default:                              baseName = "ASHEN SANCTUM"; break;
            }

            if (isEndless)
            {
                return "ENDLESS " + baseName;
            }
            return baseName;
        }

        private static Color GetStageTransitionFlashColor(StageTheme theme)
        {
            switch (theme)
            {
                case StageTheme.GoldenAshCrypt:       return MaterialPalette.HolyGoldColor;
                case StageTheme.CrimsonEclipsePalace: return MaterialPalette.BloodGlowColor;
                default:                              return MaterialPalette.PortalVioletColor;
            }
        }

        private static string GetBossDefeatedBanner(EnemyType bossType, bool offersEndless)
        {
            if (offersEndless)
            {
                return "ECLIPSE SOVEREIGN VANQUISHED — ENTER THE ASCENSION PORTAL!";
            }

            switch (bossType)
            {
                case EnemyType.BossMalakor:
                    return "LORD MALAKOR VANQUISHED — ENTER THE STAGE 2 PORTAL!";
                case EnemyType.BossVaelor:
                    return "ARCHON VAELOR VANQUISHED — ENTER THE STAGE 3 PORTAL!";
                case EnemyType.BossEclipse:
                    return "ECLIPSE SOVEREIGN VANQUISHED — DESCEND DEEPER!";
                default:
                    return "STAGE BOSS VANQUISHED — ENTER THE PORTAL!";
            }
        }

        private static Vector3 SanitizeBossDropPos(Vector3 rawPos, float radius)
        {
            Vector3 pos = new Vector3(rawPos.x, 0f, rawPos.z);
            if (GothicArenaBuilder.Instance != null)
            {
                pos = GothicArenaBuilder.Instance.ClampToArena(pos, radius);
                if (GothicArenaBuilder.Instance.IsInsideObstacle(pos, radius))
                {
                    pos = GothicArenaBuilder.Instance.GetValidSpawnPosition(pos, 1.8f, 5.5f, radius);
                }
            }
            pos.y = 0f;
            return pos;
        }

        private static Vector3 ComputePortalOffsetPosition(Vector3 chestPos, float offsetDist)
        {
            Vector3 towardCenter = -chestPos;
            towardCenter.y = 0f;
            if (towardCenter.sqrMagnitude < 0.01f)
            {
                towardCenter = Vector3.forward;
            }
            else
            {
                towardCenter.Normalize();
            }

            // Try 8 radial directions starting toward arena center so Portal is always ~4m from Chest & obstacle-free
            for (int i = 0; i < 8; i++)
            {
                float angleDeg = i * 45f;
                Vector3 dir = Quaternion.Euler(0f, angleDeg, 0f) * towardCenter;
                Vector3 candidate = chestPos + dir * offsetDist;
                candidate.y = 0f;

                if (GothicArenaBuilder.Instance == null)
                {
                    return candidate;
                }

                float limit = GothicArenaBuilder.PlayableHalfSize - 2.5f;
                if (Mathf.Abs(candidate.x) <= limit &&
                    Mathf.Abs(candidate.z) <= limit &&
                    !GothicArenaBuilder.Instance.IsInsideObstacle(candidate, 2.0f))
                {
                    return candidate;
                }
            }

            return SanitizeBossDropPos(chestPos + towardCenter * offsetDist, 2.0f);
        }
    }
}
