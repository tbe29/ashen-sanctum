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

        private const int MaxActiveGems = 140;
        private const string BossDisplayName = "LORD MALAKOR, THE ASHEN ARCHON";

        private Transform _enemiesContainer;
        private Transform _gemsContainer;

        private readonly List<EnemyController> _activeEnemies = new List<EnemyController>();
        private readonly List<ExpGem> _activeGems = new List<ExpGem>();

        private float _spawnTimer;
        private bool _bossSpawned;
        private bool _ghoulSurgeTriggered;
        private bool _openingPackSpawned;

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
            GameObject enemiesGo = new GameObject("ActiveEnemies");
            enemiesGo.transform.SetParent(transform, false);
            _enemiesContainer = enemiesGo.transform;

            GameObject gemsGo = new GameObject("ActiveExpGems");
            gemsGo.transform.SetParent(transform, false);
            _gemsContainer = gemsGo.transform;

            CurrentWaveIndex = 1;
            CurrentWaveName = "The Stirring Crypt";
        }

        public void ResetForNewRun()
        {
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
            CurrentWaveIndex = 1;
            CurrentWaveName = "The Stirring Crypt";
            _spawnTimer = 0.4f;
            _bossSpawned = false;
            _ghoulSurgeTriggered = false;
            _openingPackSpawned = false;

            GameEvents.RaiseWaveChanged(1);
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
            return candidates[Random.Range(0, candidates.Count)];
        }

        public void SpawnExpGem(Vector3 position, int expValue, int gemTier)
        {
            if (expValue <= 0)
            {
                return;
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

            float elapsed = GameManager.Instance.ElapsedRunTime;

            if (!_openingPackSpawned)
            {
                _openingPackSpawned = true;
                SpawnOpeningPack(player.transform.position);
            }

            UpdateWaveProgression(elapsed, player.transform.position);

            if (GameManager.Instance.IsBossDefeated)
            {
                return;
            }

            int maxAllowed;
            float spawnInterval;
            float hpMult;
            float dmgMult;
            GetCurrentWaveParameters(CurrentWaveIndex, out maxAllowed, out spawnInterval, out hpMult, out dmgMult);

            int nonBossCount = ActiveBoss != null ? Mathf.Max(0, _activeEnemies.Count - 1) : _activeEnemies.Count;

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = spawnInterval;
                if (nonBossCount < maxAllowed)
                {
                    EnemyType enemyType = RollEnemyTypeForWave(CurrentWaveIndex);
                    SpawnEnemyNearPlayer(enemyType, player.transform.position, hpMult, dmgMult, 1f, 12.5f, 18.5f);
                }
            }
        }

        private void SpawnOpeningPack(Vector3 playerPos)
        {
            for (int i = 0; i < 3; i++)
            {
                SpawnEnemyNearPlayer(EnemyType.SkeletonThrall, playerPos, 1f, 1f, 1f, 9.5f, 12.5f);
            }
        }

        private void UpdateWaveProgression(float elapsed, Vector3 playerPos)
        {
            int newWave;
            string newName;

            if (elapsed < 55f)
            {
                newWave = 1;
                newName = "The Stirring Crypt";
            }
            else if (elapsed < 110f)
            {
                newWave = 2;
                newName = "Risen Choir";
            }
            else if (elapsed < 165f)
            {
                newWave = 3;
                newName = "Stone & Shadow";
            }
            else if (elapsed < 210f)
            {
                newWave = 4;
                newName = "Eclipse Rising";
            }
            else
            {
                newWave = 5;
                newName = "Blood Eclipse: Lord Malakor";
            }

            if (newWave != CurrentWaveIndex)
            {
                CurrentWaveIndex = newWave;
                CurrentWaveName = newName;

                GameEvents.RaiseWaveChanged(newWave);

                Color flashCol = newWave >= 4 ? MaterialPalette.BloodGlowColor : new Color(0.72f, 0.82f, 1.0f, 1f);
                GameEvents.RaiseArenaLightningFlash(newWave >= 4 ? 0.95f : 0.80f, flashCol);
                GameEvents.RaisePlaySfx(SfxType.WaveThunder, 1.05f);
                GameEvents.RaiseCameraShake(0.34f, 0.35f);
                GameEvents.RaiseCameraFovPunch(-1.8f, 0.30f);

                if (newWave >= 2 && newWave <= 4)
                {
                    GameEvents.RaiseBannerAnnouncement(
                        "WAVE " + newWave + " — " + newName.ToUpperInvariant(),
                        2.8f
                    );
                }
            }

            // Wave 2 Crypt Ghoul mini-surge at 1:25 (85s)
            if (!_ghoulSurgeTriggered && elapsed >= 85f)
            {
                _ghoulSurgeTriggered = true;
                GameEvents.RaiseBannerAnnouncement("CRYPT GHOUL SURGE!", 2.5f);
                GameEvents.RaiseArenaLightningFlash(0.75f, MaterialPalette.SoulCyanColor);
                GameEvents.RaisePlaySfx(SfxType.WaveThunder, 1.0f);
                for (int i = 0; i < 8; i++)
                {
                    SpawnEnemyNearPlayer(EnemyType.CryptGhoul, playerPos, 1.25f, 1.05f, 1f, 12.0f, 16.5f);
                }
            }

            // Build blood eclipse lighting tension during Wave 4 (2:45 -> 3:30)
            if (!_bossSpawned && elapsed >= 165f && elapsed < 210f && GothicArenaBuilder.Instance != null)
            {
                float progress = Mathf.Clamp01((elapsed - 165f) / 45f);
                GothicArenaBuilder.Instance.SetBloodEclipseIntensity(progress * 0.45f);
            }

            // Boss spawn at t = 210f (3:30)
            float bossTime = GameManager.Instance != null ? GameManager.Instance.BossSpawnTime : 210f;
            if (!_bossSpawned && elapsed >= bossTime)
            {
                _bossSpawned = true;
                SpawnBossMalakor(playerPos);
            }
        }

        private void SpawnBossMalakor(Vector3 playerPos)
        {
            EnemyController boss = SpawnEnemyNearPlayer(
                EnemyType.BossMalakor,
                playerPos,
                1.0f,
                1.0f,
                1.0f,
                13.5f,
                16.5f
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

            Vector3 bossSpawnPos = boss != null ? boss.transform.position : (playerPos + Vector3.forward * 14.5f);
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

            GameEvents.RaiseArenaLightningFlash(1.0f, MaterialPalette.BloodGlowColor);
            GameEvents.RaiseCameraFovPunch(-3.2f, 0.45f);
            GameEvents.RaisePlaySfx(SfxType.BossSpawn, 1.2f);
            GameEvents.RaiseCameraShake(0.6f, 0.55f);
            GameEvents.RaiseBannerAnnouncement(BossDisplayName, 4.0f);

#if UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif

            if (boss != null)
            {
                GameEvents.RaiseBossSpawned(BossDisplayName, boss.CurrentHealth, boss.MaxHealth);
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
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(minRadius, maxRadius);
                spawnPos = playerPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            }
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
                    spawnInterval = 1.10f;
                    hpMult = 1.00f;
                    dmgMult = 1.00f;
                    break;
                case 2:
                    maxEnemies = 42;
                    spawnInterval = 0.88f;
                    hpMult = 1.25f;
                    dmgMult = 1.05f;
                    break;
                case 3:
                    maxEnemies = 56;
                    spawnInterval = 0.74f;
                    hpMult = 1.55f;
                    dmgMult = 1.15f;
                    break;
                case 4:
                    maxEnemies = 70;
                    spawnInterval = 0.60f;
                    hpMult = 1.85f;
                    dmgMult = 1.25f;
                    break;
                default:
                    maxEnemies = 34;
                    spawnInterval = 1.65f;
                    hpMult = 2.00f;
                    dmgMult = 1.25f;
                    break;
            }
        }

        private static EnemyType RollEnemyTypeForWave(int waveIndex)
        {
            float roll = Random.value;
            switch (waveIndex)
            {
                case 1:
                    return roll < 0.85f ? EnemyType.SkeletonThrall : EnemyType.CryptGhoul;

                case 2:
                    if (roll < 0.45f) return EnemyType.SkeletonThrall;
                    if (roll < 0.75f) return EnemyType.CryptGhoul;
                    return EnemyType.BloodAcolyte;

                case 3:
                    if (roll < 0.25f) return EnemyType.CryptGhoul;
                    if (roll < 0.50f) return EnemyType.BloodAcolyte;
                    if (roll < 0.75f) return EnemyType.IronGargoyle;
                    return EnemyType.WraithStalker;

                case 4:
                    if (roll < 0.15f) return EnemyType.SkeletonThrall;
                    if (roll < 0.35f) return EnemyType.CryptGhoul;
                    if (roll < 0.55f) return EnemyType.BloodAcolyte;
                    if (roll < 0.75f) return EnemyType.IronGargoyle;
                    return EnemyType.WraithStalker;

                default:
                    if (roll < 0.40f) return EnemyType.SkeletonThrall;
                    if (roll < 0.70f) return EnemyType.CryptGhoul;
                    return EnemyType.BloodAcolyte;
            }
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
