using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class WaveDirector : MonoBehaviour
    {
        public static WaveDirector Instance { get; private set; }

        public IReadOnlyList<EnemyController> ActiveEnemies => _activeEnemies;
        public IReadOnlyList<ExpGem> ActiveGems => _activeGems;
        public EnemyController ActiveBoss { get; private set; }
        public int CurrentWaveIndex { get; private set; }
        public string CurrentWaveName { get; private set; }

        private const int MaxActiveGems = 160;
        private const float EliteSpawnIntervalNormal = 32f;
        private const float EliteSpawnIntervalEndless = 24f;

        private Transform _enemiesContainer;
        private Transform _gemsContainer;

        private readonly List<EnemyController> _activeEnemies = new List<EnemyController>();
        private readonly List<ExpGem> _activeGems = new List<ExpGem>();

        private int _currentStage = 1;
        private bool _isEndless;
        private int _stageGeneration;

        private float _spawnTimer;
        private float _eliteSpawnTimer;
        private bool _bossSpawned;
        private bool _surgeTriggered;
        private bool _openingPackSpawned;
        private Coroutine _vacuumCoroutine;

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
            GameEvents.OnRunStarted += HandleRunStarted;
        }

        private void OnDisable()
        {
            GameEvents.OnRunStarted -= HandleRunStarted;
        }

        private void OnDestroy()
        {
            GameEvents.OnRunStarted -= HandleRunStarted;
            StopVacuumCoroutineIfRunning();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleRunStarted()
        {
            GameEvents.RaiseWaveChanged(Mathf.Max(1, CurrentWaveIndex));
        }

        public void Initialize()
        {
            if (_enemiesContainer == null)
            {
                GameObject enemiesGo = new GameObject("ActiveEnemies");
                enemiesGo.transform.SetParent(transform, false);
                _enemiesContainer = enemiesGo.transform;
            }

            if (_gemsContainer == null)
            {
                GameObject gemsGo = new GameObject("ActiveExpGems");
                gemsGo.transform.SetParent(transform, false);
                _gemsContainer = gemsGo.transform;
            }

            _currentStage = 1;
            _isEndless = false;
            CurrentWaveIndex = 1;
            CurrentWaveName = GetWaveNameForStage(1, false, 1);
        }

        public void ResetForNewRun()
        {
            ResetForNextStage(1, false);
        }

        public void ResetForNextStage(int stageNumber, bool isEndless)
        {
            _stageGeneration++;
            StopVacuumCoroutineIfRunning();

            List<EnemyController> enemiesCopy = new List<EnemyController>(_activeEnemies);
            _activeEnemies.Clear();
            for (int i = 0; i < enemiesCopy.Count; i++)
            {
                if (enemiesCopy[i] != null)
                {
                    enemiesCopy[i].gameObject.SetActive(false);
                    Destroy(enemiesCopy[i].gameObject);
                }
            }

            List<ExpGem> gemsCopy = new List<ExpGem>(_activeGems);
            _activeGems.Clear();
            for (int i = 0; i < gemsCopy.Count; i++)
            {
                if (gemsCopy[i] != null)
                {
                    gemsCopy[i].gameObject.SetActive(false);
                    Destroy(gemsCopy[i].gameObject);
                }
            }

            ActiveBoss = null;
            _currentStage = Mathf.Max(1, stageNumber);
            _isEndless = isEndless;

            CurrentWaveIndex = _isEndless ? 2 : 1;
            CurrentWaveName = GetWaveNameForStage(_currentStage, _isEndless, CurrentWaveIndex);
            _spawnTimer = 0.45f;
            _eliteSpawnTimer = _isEndless ? EliteSpawnIntervalEndless : EliteSpawnIntervalNormal;
            _bossSpawned = false;
            _surgeTriggered = false;
            _openingPackSpawned = false;

            GameEvents.RaiseWaveChanged(CurrentWaveIndex);
        }

        public void VacuumAllExpGems()
        {
            if (_activeGems.Count == 0)
            {
                return;
            }

            StopVacuumCoroutineIfRunning();
            _vacuumCoroutine = StartCoroutine(VacuumAllGemsRoutine(_stageGeneration));
        }

        public void SpawnChallengeSquad(Vector3 aroundPos, Action onSquadCleared)
        {
            int capturedGen = _stageGeneration;

            EnemyType[] squadTypes = GetChallengeSquadTypes(_currentStage);
            int totalCount = squadTypes.Length;
            int remaining = totalCount;

            float stageHp = GetStageHpScale(_currentStage);
            float stageDmg = GetStageDmgScale(_currentStage);
            float stageSpd = GetStageSpeedScale(_currentStage);
            float diffMult = GetDifficultyMultiplier();

            float hpMult = stageHp * diffMult * 0.92f;
            float dmgMult = stageDmg * Mathf.Lerp(1f, diffMult, 0.70f);

            float angleOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            for (int i = 0; i < totalCount; i++)
            {
                float sectorAngle = angleOffset + i * (Mathf.PI * 2f / totalCount);
                Vector3 desiredPos = aroundPos + new Vector3(Mathf.Cos(sectorAngle) * 6.5f, 0f, Mathf.Sin(sectorAngle) * 6.5f);
                Vector3 spawnPos = SanitizeAroundPos(desiredPos, aroundPos, 5.0f, 8.5f, 1.0f);

                EnemyController elite = SpawnEnemyAtPosition(squadTypes[i], spawnPos, hpMult, dmgMult, stageSpd);
                if (elite != null)
                {
                    elite.PromoteToElite(delegate
                    {
                        if (this == null || _stageGeneration != capturedGen)
                        {
                            return;
                        }

                        remaining--;
                        if (remaining <= 0 && onSquadCleared != null)
                        {
                            onSquadCleared();
                        }
                    });

                    GameEvents.RaiseSpawnVfx(VfxType.LightningStrike, spawnPos, Quaternion.identity, 1.8f);
                }
                else
                {
                    remaining--;
                }
            }

            if (remaining <= 0 && onSquadCleared != null)
            {
                onSquadCleared();
            }
        }

        public EnemyController SpawnBossMinion(EnemyType type, Vector3 aroundPos, float hpScale = 1f, float dmgScale = 1f)
        {
            float stageHp = GetStageHpScale(_currentStage);
            float stageDmg = GetStageDmgScale(_currentStage);
            float stageSpd = GetStageSpeedScale(_currentStage);
            float diffMult = GetDifficultyMultiplier();

            return SpawnEnemyNearPlayer(
                type,
                aroundPos,
                stageHp * diffMult * hpScale,
                stageDmg * Mathf.Lerp(1f, diffMult, 0.70f) * dmgScale,
                stageSpd,
                3.5f,
                7.0f
            );
        }

        public EnemyController FindNearestEnemy(Vector3 fromPos, float maxRange = float.MaxValue)
        {
            EnemyController nearest = null;
            float bestSqr = maxRange >= float.MaxValue * 0.5f ? float.MaxValue : maxRange * maxRange;

            for (int i = 0; i < _activeEnemies.Count; i++)
            {
                EnemyController enemy = _activeEnemies[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                float dx = enemy.transform.position.x - fromPos.x;
                float dz = enemy.transform.position.z - fromPos.z;
                float sqr = dx * dx + dz * dz;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    nearest = enemy;
                }
            }

            return nearest;
        }

        public List<EnemyController> FindEnemiesInRadius(Vector3 center, float radius)
        {
            List<EnemyController> results = new List<EnemyController>();
            for (int i = 0; i < _activeEnemies.Count; i++)
            {
                EnemyController enemy = _activeEnemies[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                float effectiveRadius = radius + enemy.CollisionRadius;
                float dx = enemy.transform.position.x - center.x;
                float dz = enemy.transform.position.z - center.z;
                if (dx * dx + dz * dz <= effectiveRadius * effectiveRadius)
                {
                    results.Add(enemy);
                }
            }
            return results;
        }

        public EnemyController FindRandomEnemyInRange(Vector3 center, float maxRange)
        {
            List<EnemyController> candidates = FindEnemiesInRadius(center, maxRange);
            if (candidates.Count == 0)
            {
                return null;
            }
            return candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }

        public void SpawnExpGem(Vector3 position, int expValue, int gemTier)
        {
            if (expValue <= 0)
            {
                return;
            }

            // Honor Greed Shrine +15% EXP per stack cleanly
            if (GameManager.Instance != null && GameManager.Instance.GreedStacks > 0)
            {
                float greedExpMult = GameManager.Instance.GreedExpMultiplier;
                expValue = Mathf.Max(expValue + 1, Mathf.RoundToInt(expValue * greedExpMult));
            }

            if (_activeGems.Count >= MaxActiveGems)
            {
                MergeOldestGem();
            }

            GameObject go = new GameObject("ExpGem_T" + gemTier);
            if (_gemsContainer != null)
            {
                go.transform.SetParent(_gemsContainer, false);
            }
            go.transform.position = new Vector3(position.x, 0.3f, position.z);

            ExpGem gem = go.AddComponent<ExpGem>();
            gem.Initialize(expValue, gemTier);
            _activeGems.Add(gem);
        }

        public void NotifyEnemyRemoved(EnemyController enemy)
        {
            _activeEnemies.Remove(enemy);
            if (ActiveBoss == enemy)
            {
                ActiveBoss = null;
            }
        }

        public void NotifyGemRemoved(ExpGem gem)
        {
            _activeGems.Remove(gem);
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null || player.IsDead)
            {
                return;
            }

            float stageElapsed = GameManager.Instance.StageElapsedTime;
            float dt = Time.deltaTime;

            if (!_openingPackSpawned)
            {
                _openingPackSpawned = true;
                SpawnOpeningPack(player.transform.position);
            }

            UpdateWaveProgression(stageElapsed, player.transform.position);

            if (GameManager.Instance.IsBossDefeated)
            {
                return;
            }

            int maxAllowed;
            float spawnInterval;
            float waveHpMult;
            float waveDmgMult;
            GetCurrentWaveParameters(CurrentWaveIndex, out maxAllowed, out spawnInterval, out waveHpMult, out waveDmgMult);

            float stageHp = GetStageHpScale(_currentStage);
            float stageDmg = GetStageDmgScale(_currentStage);
            float stageSpd = GetStageSpeedScale(_currentStage);
            float diffMult = GetDifficultyMultiplier();

            float finalHpMult = waveHpMult * stageHp * diffMult;
            float finalDmgMult = waveDmgMult * stageDmg * Mathf.Lerp(1f, diffMult, 0.70f);

            // Slightly faster spawns & higher cap in later stages / Endless
            int stageCapBonus = Mathf.Min(26, (_currentStage - 1) * 6);
            int effectiveMax = maxAllowed + stageCapBonus;
            float effectiveInterval = Mathf.Max(0.32f, spawnInterval / (1f + 0.08f * (_currentStage - 1)));

            int nonBossCount = ActiveBoss != null ? Mathf.Max(0, _activeEnemies.Count - 1) : _activeEnemies.Count;

            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = effectiveInterval;
                if (nonBossCount < effectiveMax)
                {
                    EnemyType enemyType = RollEnemyTypeForWave(CurrentWaveIndex, _currentStage);
                    SpawnEnemyNearPlayer(enemyType, player.transform.position, finalHpMult, finalDmgMult, stageSpd, 13.0f, 20.5f);
                }
            }

            // Spawn occasional gilded Elite Champions every 32s (24s in Endless) for mid-stage Treasure Chest drops!
            if (!_bossSpawned)
            {
                _eliteSpawnTimer -= dt;
                if (_eliteSpawnTimer <= 0f)
                {
                    _eliteSpawnTimer = _isEndless ? EliteSpawnIntervalEndless : EliteSpawnIntervalNormal;
                    SpawnRoamingEliteChampion(player.transform.position, finalHpMult, finalDmgMult, stageSpd);
                }
            }
        }

        private void SpawnOpeningPack(Vector3 playerPos)
        {
            float stageHp = GetStageHpScale(_currentStage);
            float stageDmg = GetStageDmgScale(_currentStage);
            float stageSpd = GetStageSpeedScale(_currentStage);
            float diffMult = GetDifficultyMultiplier();

            int count = _currentStage >= 3 ? 5 : 4;
            for (int i = 0; i < count; i++)
            {
                EnemyType openType = _currentStage >= 2 && (i % 2 == 1)
                    ? EnemyType.CryptGhoul
                    : EnemyType.SkeletonThrall;
                SpawnEnemyNearPlayer(
                    openType,
                    playerPos,
                    stageHp * diffMult,
                    stageDmg * Mathf.Lerp(1f, diffMult, 0.70f),
                    stageSpd,
                    10.0f,
                    14.5f
                );
            }
        }

        private void SpawnRoamingEliteChampion(Vector3 playerPos, float hpMult, float dmgMult, float speedMult)
        {
            EnemyType eliteType = RollEliteTypeForStage(_currentStage, CurrentWaveIndex);
            EnemyController elite = SpawnEnemyNearPlayer(
                eliteType,
                playerPos,
                hpMult,
                dmgMult,
                speedMult,
                14.0f,
                19.5f
            );

            if (elite != null)
            {
                elite.PromoteToElite(null);
                GameEvents.RaiseArenaLightningFlash(0.60f, MaterialPalette.HolyGoldColor);
                GameEvents.RaisePlaySfx(SfxType.WaveThunder, 0.85f);
                GameEvents.RaiseBannerAnnouncement("GILDED ELITE CHAMPION APPROACHES!", 2.4f);
            }
        }

        private void UpdateWaveProgression(float stageElapsed, Vector3 playerPos)
        {
            float bossTime = GameManager.Instance != null ? GameManager.Instance.StageBossSpawnTime : (_isEndless ? 75f : 120f);
            int newWave;

            if (_isEndless)
            {
                if (stageElapsed < bossTime * 0.33f)      newWave = 2;
                else if (stageElapsed < bossTime * 0.66f) newWave = 3;
                else if (stageElapsed < bossTime)         newWave = 4;
                else                                      newWave = 5;
            }
            else
            {
                if (stageElapsed < 30f)                   newWave = 1;
                else if (stageElapsed < 60f)              newWave = 2;
                else if (stageElapsed < 90f)              newWave = 3;
                else if (stageElapsed < bossTime)         newWave = 4;
                else                                      newWave = 5;
            }

            string newName = GetWaveNameForStage(_currentStage, _isEndless, newWave);

            if (newWave != CurrentWaveIndex)
            {
                CurrentWaveIndex = newWave;
                CurrentWaveName = newName;

                GameEvents.RaiseWaveChanged(newWave);

                Color flashCol = newWave >= 4 ? MaterialPalette.BloodGlowColor : new Color(0.72f, 0.82f, 1.0f, 1f);
                GameEvents.RaiseArenaLightningFlash(newWave >= 4 ? 0.92f : 0.78f, flashCol);
                GameEvents.RaisePlaySfx(SfxType.WaveThunder, 1.0f);
                GameEvents.RaiseCameraShake(0.32f, 0.30f);
                GameEvents.RaiseCameraFovPunch(-1.6f, 0.28f);

                if (newWave >= 2 && newWave <= 4)
                {
                    GameEvents.RaiseBannerAnnouncement(
                        "WAVE " + newWave + " — " + newName.ToUpperInvariant(),
                        2.6f
                    );
                }
            }

            // Mid-stage pack surge for extra excitement
            float surgeTime = _isEndless ? 35f : 50f;
            if (!_surgeTriggered && stageElapsed >= surgeTime)
            {
                _surgeTriggered = true;
                EnemyType surgeType = _currentStage >= 3 ? EnemyType.WraithStalker : EnemyType.CryptGhoul;
                string surgeBanner = surgeType == EnemyType.WraithStalker ? "PHANTOM WRAITH SURGE!" : "CRYPT GHOUL SURGE!";
                GameEvents.RaiseBannerAnnouncement(surgeBanner, 2.4f);
                GameEvents.RaiseArenaLightningFlash(0.75f, MaterialPalette.SoulCyanColor);
                GameEvents.RaisePlaySfx(SfxType.WaveThunder, 0.95f);

                float stageHp = GetStageHpScale(_currentStage);
                float stageDmg = GetStageDmgScale(_currentStage);
                float stageSpd = GetStageSpeedScale(_currentStage);
                float diffMult = GetDifficultyMultiplier();
                int surgeCount = _currentStage >= 3 ? 7 : 8;

                for (int i = 0; i < surgeCount; i++)
                {
                    SpawnEnemyNearPlayer(
                        surgeType,
                        playerPos,
                        1.15f * stageHp * diffMult,
                        1.05f * stageDmg * Mathf.Lerp(1f, diffMult, 0.70f),
                        stageSpd,
                        12.5f,
                        18.0f
                    );
                }
            }

            // Build blood eclipse lighting tension during final 25s before Boss spawn
            float rampStart = Mathf.Max(0f, bossTime - 25f);
            if (!_bossSpawned && stageElapsed >= rampStart && stageElapsed < bossTime && GothicArenaBuilder.Instance != null)
            {
                float progress = Mathf.Clamp01((stageElapsed - rampStart) / 25f);
                GothicArenaBuilder.Instance.SetBloodEclipseIntensity(progress * 0.45f);
            }

            // Stage Boss spawn!
            if (!_bossSpawned && stageElapsed >= bossTime)
            {
                _bossSpawned = true;
                SpawnStageBoss(playerPos);
            }
        }

        private void SpawnStageBoss(Vector3 playerPos)
        {
            EnemyType bossType = GetBossTypeForStage(_currentStage);
            EnemyArchetypeConfig cfg = EnemyData.GetConfig(bossType);

            float diffMult = GetDifficultyMultiplier();
            float hpMult = diffMult;
            float dmgMult = Mathf.Lerp(1f, diffMult, 0.65f);
            float speedMult = 1.0f;

            string bossDisplayName = cfg.DisplayName;
            if (_isEndless && _currentStage >= 4)
            {
                int depth = _currentStage - 3;
                hpMult *= (1.35f + 0.45f * (depth - 1));
                dmgMult *= (1.15f + 0.14f * (depth - 1));
                speedMult = Mathf.Min(1.26f, 1.04f + 0.03f * (depth - 1));
                bossDisplayName = cfg.DisplayName + " (DEPTH " + depth + ")";
            }

            EnemyController boss = SpawnEnemyNearPlayer(
                bossType,
                playerPos,
                hpMult,
                dmgMult,
                speedMult,
                14.5f,
                18.0f
            );

            ActiveBoss = boss;

            if (GothicArenaBuilder.Instance != null)
            {
                GothicArenaBuilder.Instance.SetBloodEclipseIntensity(1.0f);
            }

            if (ProceduralAudioManager.Instance != null)
            {
                ProceduralAudioManager.Instance.SetBossMusicIntensity(true);
            }

            Vector3 bossSpawnPos = boss != null ? boss.transform.position : (playerPos + Vector3.forward * 15f);
            if (VFXManager.Instance != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    float angleRad = (i * 120f + 25f) * Mathf.Deg2Rad;
                    float radialDist = i == 0 ? 0.35f : 2.35f;
                    Vector3 strikeGround = new Vector3(
                        bossSpawnPos.x + Mathf.Cos(angleRad) * radialDist,
                        0f,
                        bossSpawnPos.z + Mathf.Sin(angleRad) * radialDist
                    );
                    Vector3 strikeSky = strikeGround + new Vector3(
                        Mathf.Cos(angleRad) * 1.35f,
                        18f,
                        Mathf.Sin(angleRad) * 1.35f
                    );
                    VFXManager.Instance.SpawnLightningBolt(strikeSky, strikeGround, 3.2f);
                }
            }
            else
            {
                GameEvents.RaiseSpawnVfx(VfxType.LightningStrike, bossSpawnPos, Quaternion.identity, 3.2f);
            }

            Color bossFlashColor = bossType == EnemyType.BossVaelor
                ? MaterialPalette.HolyGoldColor
                : (bossType == EnemyType.BossEclipse ? MaterialPalette.PortalVioletColor : MaterialPalette.BloodGlowColor);

            GameEvents.RaiseArenaLightningFlash(1.0f, bossFlashColor);
            GameEvents.RaiseCameraFovPunch(-3.2f, 0.45f);
            GameEvents.RaisePlaySfx(SfxType.BossSpawn, 1.2f);
            GameEvents.RaiseCameraShake(0.6f, 0.55f);
            GameEvents.RaiseBannerAnnouncement(bossDisplayName, 4.0f);

#if UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif

            if (boss != null)
            {
                GameEvents.RaiseBossSpawned(bossDisplayName, boss.CurrentHealth, boss.MaxHealth);
            }
        }

        private EnemyController SpawnEnemyNearPlayer(
            EnemyType type,
            Vector3 playerPos,
            float hpMult,
            float dmgMult,
            float speedMult,
            float minRadius,
            float maxRadius)
        {
            EnemyArchetypeConfig cfg = EnemyData.GetConfig(type);
            Vector3 spawnPos;

            if (GothicArenaBuilder.Instance != null)
            {
                spawnPos = GothicArenaBuilder.Instance.GetValidSpawnPosition(
                    playerPos,
                    minRadius,
                    maxRadius,
                    cfg.CollisionRadius + 0.1f
                );
            }
            else
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float dist = UnityEngine.Random.Range(minRadius, maxRadius);
                spawnPos = playerPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            }
            spawnPos.y = 0f;

            return SpawnEnemyAtPosition(type, spawnPos, hpMult, dmgMult, speedMult);
        }

        private EnemyController SpawnEnemyAtPosition(
            EnemyType type,
            Vector3 spawnPos,
            float hpMult,
            float dmgMult,
            float speedMult)
        {
            spawnPos.y = 0f;
            GameObject go = new GameObject("Enemy_" + type);
            if (_enemiesContainer != null)
            {
                go.transform.SetParent(_enemiesContainer, false);
            }
            go.transform.position = spawnPos;

            EnemyController controller = go.AddComponent<EnemyController>();
            controller.Initialize(type, hpMult, dmgMult, speedMult);
            _activeEnemies.Add(controller);
            return controller;
        }

        private IEnumerator VacuumAllGemsRoutine(int expectedGeneration)
        {
            List<ExpGem> snapshot = new List<ExpGem>(_activeGems);
            float activeElapsed = 0f;
            const float pullSpeed = 34f;
            const float maxVacuumDuration = 4.2f;

            while (snapshot.Count > 0 && _stageGeneration == expectedGeneration)
            {
                if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Title)
                {
                    break;
                }

                // Pause vacuum cleanly while player picks Level-Up / Shrine / Chest modals!
                if (!GameManager.Instance.IsPlaying)
                {
                    yield return null;
                    continue;
                }

                PlayerController player = PlayerController.Instance;
                if (player == null || player.IsDead)
                {
                    break;
                }

                float dt = Time.deltaTime;
                activeElapsed += dt;
                Vector3 target = new Vector3(player.transform.position.x, 0.38f, player.transform.position.z);

                for (int i = snapshot.Count - 1; i >= 0; i--)
                {
                    ExpGem gem = snapshot[i];
                    if (gem == null || !gem.gameObject.activeInHierarchy)
                    {
                        snapshot.RemoveAt(i);
                        continue;
                    }

                    if (activeElapsed >= maxVacuumDuration)
                    {
                        gem.transform.position = target;
                    }
                    else
                    {
                        Vector3 current = gem.transform.position;
                        Vector3 next = Vector3.MoveTowards(current, target, pullSpeed * dt);
                        gem.transform.position = next;
                    }
                }

                yield return null;
            }

            _vacuumCoroutine = null;
        }

        private void StopVacuumCoroutineIfRunning()
        {
            if (_vacuumCoroutine != null)
            {
                StopCoroutine(_vacuumCoroutine);
                _vacuumCoroutine = null;
            }
        }

        private static float GetStageHpScale(int stageNumber)
        {
            switch (stageNumber)
            {
                case 1:  return 1.00f;
                case 2:  return 1.75f;
                case 3:  return 2.75f;
                default: return 3.50f + 0.85f * Mathf.Max(0, stageNumber - 4);
            }
        }

        private static float GetStageDmgScale(int stageNumber)
        {
            switch (stageNumber)
            {
                case 1:  return 1.00f;
                case 2:  return 1.28f;
                case 3:  return 1.58f;
                default: return 1.85f + 0.22f * Mathf.Max(0, stageNumber - 4);
            }
        }

        private static float GetStageSpeedScale(int stageNumber)
        {
            switch (stageNumber)
            {
                case 1:  return 1.00f;
                case 2:  return 1.06f;
                case 3:  return 1.12f;
                default: return Mathf.Min(1.38f, 1.16f + 0.04f * Mathf.Max(0, stageNumber - 4));
            }
        }

        private static float GetDifficultyMultiplier()
        {
            return GameManager.Instance != null ? Mathf.Max(0.5f, GameManager.Instance.GlobalDifficultyMultiplier) : 1f;
        }

        private static EnemyType GetBossTypeForStage(int stageNumber)
        {
            switch (stageNumber)
            {
                case 1:  return EnemyType.BossMalakor;
                case 2:  return EnemyType.BossVaelor;
                default: return EnemyType.BossEclipse;
            }
        }

        private static EnemyType[] GetChallengeSquadTypes(int stageNumber)
        {
            if (stageNumber <= 1)
            {
                return new EnemyType[] { EnemyType.IronGargoyle, EnemyType.BloodAcolyte, EnemyType.WraithStalker };
            }
            if (stageNumber == 2)
            {
                return new EnemyType[] { EnemyType.IronGargoyle, EnemyType.WraithStalker, EnemyType.WraithStalker };
            }
            return new EnemyType[] { EnemyType.IronGargoyle, EnemyType.IronGargoyle, EnemyType.WraithStalker };
        }

        private static EnemyType RollEliteTypeForStage(int stageNumber, int waveIndex)
        {
            float r = UnityEngine.Random.value;
            if (stageNumber <= 1 && waveIndex <= 2)
            {
                if (r < 0.40f) return EnemyType.SkeletonThrall;
                if (r < 0.72f) return EnemyType.CryptGhoul;
                return EnemyType.BloodAcolyte;
            }
            if (r < 0.35f) return EnemyType.IronGargoyle;
            if (r < 0.70f) return EnemyType.WraithStalker;
            return EnemyType.BloodAcolyte;
        }

        private static string GetWaveNameForStage(int stageNumber, bool isEndless, int waveIndex)
        {
            if (isEndless)
            {
                switch (waveIndex)
                {
                    case 2:  return "Endless Horde";
                    case 3:  return "Abyssal Surge";
                    case 4:  return "Eclipse Overdrive";
                    default: return "Endless Sovereign";
                }
            }

            if (stageNumber == 2)
            {
                switch (waveIndex)
                {
                    case 1:  return "Gilded Catacombs";
                    case 2:  return "Ashen Legion";
                    case 3:  return "Gilded Gargoyles";
                    case 4:  return "Warden's Wrath";
                    default: return "Archon Vaelor, Warden of Ash";
                }
            }

            if (stageNumber >= 3)
            {
                switch (waveIndex)
                {
                    case 1:  return "Crimson Vestibule";
                    case 2:  return "Bloodlit Procession";
                    case 3:  return "Sovereign's Guard";
                    case 4:  return "Eclipse Convergence";
                    default: return "Eclipse Sovereign";
                }
            }

            switch (waveIndex)
            {
                case 1:  return "The Stirring Crypt";
                case 2:  return "Risen Choir";
                case 3:  return "Stone & Shadow";
                case 4:  return "Eclipse Rising";
                default: return "Blood Eclipse: Lord Malakor";
            }
        }

        private static void GetCurrentWaveParameters(
            int waveIndex,
            out int maxEnemies,
            out float spawnInterval,
            out float hpMult,
            out float dmgMult)
        {
            switch (waveIndex)
            {
                case 1:
                    maxEnemies = 28;
                    spawnInterval = 1.05f;
                    hpMult = 1.00f;
                    dmgMult = 1.00f;
                    break;
                case 2:
                    maxEnemies = 42;
                    spawnInterval = 0.85f;
                    hpMult = 1.22f;
                    dmgMult = 1.06f;
                    break;
                case 3:
                    maxEnemies = 56;
                    spawnInterval = 0.72f;
                    hpMult = 1.48f;
                    dmgMult = 1.14f;
                    break;
                case 4:
                    maxEnemies = 68;
                    spawnInterval = 0.58f;
                    hpMult = 1.75f;
                    dmgMult = 1.22f;
                    break;
                default:
                    maxEnemies = 30;
                    spawnInterval = 1.75f;
                    hpMult = 1.85f;
                    dmgMult = 1.22f;
                    break;
            }
        }

        private static EnemyType RollEnemyTypeForWave(int waveIndex, int stageNumber)
        {
            float roll = UnityEngine.Random.value;

            // Later stages introduce tougher enemy compositions earlier
            int effectiveWave = Mathf.Clamp(waveIndex + (stageNumber >= 3 ? 1 : 0), 1, 5);
            if (waveIndex >= 5)
            {
                effectiveWave = 5;
            }

            switch (effectiveWave)
            {
                case 1:
                    return roll < 0.78f ? EnemyType.SkeletonThrall : EnemyType.CryptGhoul;

                case 2:
                    if (roll < 0.40f) return EnemyType.SkeletonThrall;
                    if (roll < 0.72f) return EnemyType.CryptGhoul;
                    return EnemyType.BloodAcolyte;

                case 3:
                    if (roll < 0.22f) return EnemyType.CryptGhoul;
                    if (roll < 0.48f) return EnemyType.BloodAcolyte;
                    if (roll < 0.74f) return EnemyType.IronGargoyle;
                    return EnemyType.WraithStalker;

                case 4:
                    if (roll < 0.14f) return EnemyType.SkeletonThrall;
                    if (roll < 0.34f) return EnemyType.CryptGhoul;
                    if (roll < 0.54f) return EnemyType.BloodAcolyte;
                    if (roll < 0.76f) return EnemyType.IronGargoyle;
                    return EnemyType.WraithStalker;

                default:
                    if (roll < 0.34f) return EnemyType.SkeletonThrall;
                    if (roll < 0.62f) return EnemyType.CryptGhoul;
                    if (roll < 0.84f) return EnemyType.BloodAcolyte;
                    return EnemyType.WraithStalker;
            }
        }

        private static Vector3 SanitizeAroundPos(Vector3 desiredPos, Vector3 centerPos, float minDist, float maxDist, float clearance)
        {
            Vector3 pos = new Vector3(desiredPos.x, 0f, desiredPos.z);
            if (GothicArenaBuilder.Instance != null)
            {
                float limit = GothicArenaBuilder.PlayableHalfSize - clearance;
                if (Mathf.Abs(pos.x) > limit ||
                    Mathf.Abs(pos.z) > limit ||
                    GothicArenaBuilder.Instance.IsInsideObstacle(pos, clearance))
                {
                    pos = GothicArenaBuilder.Instance.GetValidSpawnPosition(centerPos, minDist, maxDist, clearance);
                }
            }
            pos.y = 0f;
            return pos;
        }

        private void MergeOldestGem()
        {
            if (_activeGems.Count < 2)
            {
                return;
            }

            int oldestIndex = -1;
            for (int i = 0; i < _activeGems.Count; i++)
            {
                if (_activeGems[i] != null && !_activeGems[i].IsMagnetized)
                {
                    oldestIndex = i;
                    break;
                }
            }

            if (oldestIndex < 0)
            {
                oldestIndex = 0;
            }

            ExpGem oldest = _activeGems[oldestIndex];
            _activeGems.RemoveAt(oldestIndex);

            if (oldest == null)
            {
                return;
            }

            ExpGem nearest = null;
            float bestSqr = float.MaxValue;
            Vector3 oldPos = oldest.transform.position;

            for (int i = 0; i < _activeGems.Count; i++)
            {
                ExpGem candidate = _activeGems[i];
                if (candidate == null)
                {
                    continue;
                }

                float dx = candidate.transform.position.x - oldPos.x;
                float dz = candidate.transform.position.z - oldPos.z;
                float sqr = dx * dx + dz * dz;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    nearest = candidate;
                }
            }

            if (nearest != null)
            {
                nearest.AddMergedExp(oldest.ExpValue);
            }

            oldest.gameObject.SetActive(false);
            Destroy(oldest.gameObject);
        }
    }
}
