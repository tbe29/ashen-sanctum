using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class WeaponSystem : MonoBehaviour
    {
        public static WeaponSystem Instance { get; private set; }

        public IReadOnlyDictionary<WeaponType, int> ActiveWeapons => _weaponLevels;

        private const float OrbHitRadius = 0.65f;
        private const int MaxSplitSafeProjectiles = 150;

        private PlayerController _player;
        private Transform _combatContainer;
        private Transform _orbsContainer;

        private readonly Dictionary<WeaponType, int> _weaponLevels = new Dictionary<WeaponType, int>();
        private readonly Dictionary<WeaponType, float> _cooldownTimers = new Dictionary<WeaponType, float>();
        private readonly List<Projectile> _activeProjectiles = new List<Projectile>();
        private readonly List<HazardZone> _activeHazards = new List<HazardZone>();
        private readonly List<Transform> _orbVisuals = new List<Transform>();
        private readonly Dictionary<EnemyController, float> _orbEnemyNextHitTime = new Dictionary<EnemyController, float>();
        private readonly List<EnemyController> _staleOrbKeys = new List<EnemyController>();

        private float _orbOrbitAngleDeg;
        private float _orbOuterAngleDeg;
        private float _orbCleanupTimer;
        private float _evolvedHaloBurnTimer;
        private bool _orbVisualsEvolved;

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

        public void Initialize(PlayerController player)
        {
            _player = player;

            GameObject containerGo = new GameObject("CombatEntities");
            containerGo.transform.SetParent(transform, false);
            _combatContainer = containerGo.transform;

            GameObject orbsGo = new GameObject("SoulOrbsContainer");
            orbsGo.transform.SetParent(transform, false);
            _orbsContainer = orbsGo.transform;
        }

        public void ResetForNewRun()
        {
            ClearAllCombatEntities();

            _weaponLevels.Clear();
            _cooldownTimers.Clear();
            _orbEnemyNextHitTime.Clear();
            _orbOrbitAngleDeg = 0f;
            _orbOuterAngleDeg = 0f;
            _orbCleanupTimer = 0f;
            _evolvedHaloBurnTimer = 0f;
            _orbVisualsEvolved = false;

            SinHeroConfig heroCfg = SinHeroData.GetConfig(MetaProgressionManager.SelectedHero);
            WeaponType startingWeapon = heroCfg.StartingWeapon;
            _weaponLevels[startingWeapon] = 1;

            if (startingWeapon == WeaponType.SoulOrbs)
            {
                RebuildSoulOrbs(1);
            }
            else
            {
                _cooldownTimers[startingWeapon] = 0.35f;
            }

            GameEvents.RaiseLoadoutChanged();
        }

        public int GetWeaponLevel(WeaponType type)
        {
            int lv;
            if (_weaponLevels.TryGetValue(type, out lv))
            {
                return lv;
            }
            return 0;
        }

        public bool IsWeaponEvolved(WeaponType type)
        {
            return GetWeaponLevel(type) >= WeaponData.MaxLevel;
        }

        public void UpgradeWeapon(WeaponType type)
        {
            int current = GetWeaponLevel(type);
            if (current >= WeaponData.MaxLevel)
            {
                return;
            }

            int next = current + 1;
            _weaponLevels[type] = next;

            if (type == WeaponType.SoulOrbs)
            {
                RebuildSoulOrbs(next);
            }
            else if (current == 0)
            {
                _cooldownTimers[type] = 0.25f;
            }
            else
            {
                float currentTimer;
                if (_cooldownTimers.TryGetValue(type, out currentTimer))
                {
                    _cooldownTimers[type] = Mathf.Min(currentTimer, 0.35f);
                }
                else
                {
                    _cooldownTimers[type] = 0.25f;
                }
            }

            if (next == WeaponData.MaxLevel)
            {
                string evolvedName = WeaponData.GetEvolvedName(type);
                Vector3 playerPos = _player != null ? _player.transform.position : Vector3.zero;
                GameEvents.RaiseWeaponEvolved(type, evolvedName);
                GameEvents.RaisePlaySfx(SfxType.WeaponEvolve, 1.15f);
                GameEvents.RaiseSpawnVfx(VfxType.WeaponEvolve, playerPos, Quaternion.identity, 1.35f);
                GameEvents.RaiseArenaLightningFlash(0.85f, WeaponData.GetAccentColor(type));
                GameEvents.RaiseCameraShake(0.35f, 0.35f);
                GameEvents.RaiseBannerAnnouncement("EVOLVED: " + evolvedName + "!", 3.2f);
            }

            GameEvents.RaiseLoadoutChanged();
        }

        public void SpawnEnemyProjectile(
            Vector3 origin,
            Vector3 direction,
            float speed,
            float damage,
            float radius,
            bool isBossOrb = false)
        {
            GameObject go = new GameObject(isBossOrb ? "BossCrimsonOrb" : "AcolyteBloodOrb");
            if (_combatContainer != null)
            {
                go.transform.SetParent(_combatContainer, false);
            }
            go.transform.position = origin;

            ProceduralMeshFactory.CreateEnemyOrbVisual(isBossOrb, go.transform);

            Projectile proj = go.AddComponent<Projectile>();
            proj.InitStraight(
                direction,
                speed,
                damage,
                radius,
                4.2f,
                1,
                true,
                0f,
                MaterialPalette.BloodGlowColor
            );

            _activeProjectiles.Add(proj);
        }

        public void SpawnSplitVoidShards(
            Vector3 origin,
            Vector3 incomingDir,
            float damage,
            int count,
            Color color,
            EnemyController excludedEnemy)
        {
            if (_activeProjectiles.Count >= MaxSplitSafeProjectiles)
            {
                return;
            }

            Vector3 baseDir = incomingDir;
            baseDir.y = 0f;
            if (baseDir.sqrMagnitude < 0.001f)
            {
                baseDir = Vector3.forward;
            }
            else
            {
                baseDir.Normalize();
            }

            int safeCount = Mathf.Clamp(count, 1, 4);
            float spreadTotal = safeCount == 2 ? 84f : 110f;
            float step = safeCount > 1 ? (spreadTotal / (safeCount - 1)) : 0f;
            float startAngle = -spreadTotal * 0.5f;

            for (int i = 0; i < safeCount; i++)
            {
                if (_activeProjectiles.Count >= MaxSplitSafeProjectiles)
                {
                    break;
                }

                float angle = startAngle + i * step;
                Vector3 shardDir = Quaternion.Euler(0f, angle, 0f) * baseDir;

                GameObject go = new GameObject("VoidBarrageShard");
                if (_combatContainer != null)
                {
                    go.transform.SetParent(_combatContainer, false);
                }
                go.transform.position = new Vector3(origin.x, 1.05f, origin.z) + shardDir * 0.30f;
                go.transform.localScale = Vector3.one * 0.68f;

                ProceduralMeshFactory.CreateAbyssalBoltVisual(go.transform);

                Projectile shard = go.AddComponent<Projectile>();
                shard.InitStraight(
                    shardDir,
                    19.5f,
                    damage,
                    0.36f,
                    1.35f,
                    1,
                    false,
                    14.5f,
                    color
                );
                // Non-splitting mini shard; ignore source enemy so it arcs immediately into fresh targets
                shard.IgnoreEnemy(excludedEnemy);
                _activeProjectiles.Add(shard);
            }
        }

        public HazardZone SpawnHazardZone(
            Vector3 position,
            float radius,
            float damagePerTick,
            float tickInterval,
            float duration,
            bool isEvolvedCaldera = false)
        {
            GameObject go = new GameObject(isEvolvedCaldera ? "HellfireCalderaPool" : "CursedFlamePool");
            if (_combatContainer != null)
            {
                go.transform.SetParent(_combatContainer, false);
            }
            go.transform.position = new Vector3(position.x, 0.02f, position.z);

            ProceduralMeshFactory.CreateCursedFlamePoolVisual(radius, go.transform);

            HazardZone zone = go.AddComponent<HazardZone>();
            zone.Initialize(radius, damagePerTick, tickInterval, duration, isEvolvedCaldera);
            _activeHazards.Add(zone);
            return zone;
        }

        public HazardZone SpawnFrostMireZone(
            Vector3 position,
            float radius,
            float damagePerTick,
            float tickInterval,
            float duration,
            float slowFactor,
            bool freezesOnPulse)
        {
            GameObject go = new GameObject(freezesOnPulse ? "GlacialOblivionZone" : "FrostMireZone");
            if (_combatContainer != null)
            {
                go.transform.SetParent(_combatContainer, false);
            }
            go.transform.position = new Vector3(position.x, 0.02f, position.z);

            ProceduralMeshFactory.CreateFrostMireVisual(radius, go.transform);

            HazardZone zone = go.AddComponent<HazardZone>();
            zone.InitializeFrostMire(radius, damagePerTick, tickInterval, duration, slowFactor, freezesOnPulse);
            _activeHazards.Add(zone);
            return zone;
        }

        public void ClearAllCombatEntities()
        {
            StopAllCoroutines();

            for (int i = _activeProjectiles.Count - 1; i >= 0; i--)
            {
                if (_activeProjectiles[i] != null)
                {
                    _activeProjectiles[i].gameObject.SetActive(false);
                    Destroy(_activeProjectiles[i].gameObject);
                }
            }
            _activeProjectiles.Clear();

            for (int i = _activeHazards.Count - 1; i >= 0; i--)
            {
                if (_activeHazards[i] != null)
                {
                    _activeHazards[i].gameObject.SetActive(false);
                    Destroy(_activeHazards[i].gameObject);
                }
            }
            _activeHazards.Clear();

            ClearSoulOrbVisuals();
            _orbEnemyNextHitTime.Clear();
            _evolvedHaloBurnTimer = 0f;
            _orbVisualsEvolved = false;
        }

        public void ClearEnemyProjectiles()
        {
            for (int i = _activeProjectiles.Count - 1; i >= 0; i--)
            {
                Projectile proj = _activeProjectiles[i];
                if (proj != null && proj.IsEnemyProjectile)
                {
                    proj.gameObject.SetActive(false);
                    Destroy(proj.gameObject);
                    _activeProjectiles.RemoveAt(i);
                }
            }
        }

        public void UnregisterProjectile(Projectile proj)
        {
            _activeProjectiles.Remove(proj);
        }

        public void UnregisterHazardZone(HazardZone zone)
        {
            _activeHazards.Remove(zone);
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                return;
            }

            if (_player == null || _player.IsDead || _player.Stats == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            PlayerStats stats = _player.Stats;

            UpdateTimedWeapon(WeaponType.BloodScythe, dt, stats);
            UpdateTimedWeapon(WeaponType.AbyssalBolts, dt, stats);
            UpdateTimedWeapon(WeaponType.CathedralLightning, dt, stats);
            UpdateTimedWeapon(WeaponType.CursedFlame, dt, stats);
            UpdateTimedWeapon(WeaponType.BloodChains, dt, stats);
            UpdateTimedWeapon(WeaponType.FrostMire, dt, stats);

            int orbLevel = GetWeaponLevel(WeaponType.SoulOrbs);
            if (orbLevel > 0)
            {
                UpdateSoulOrbs(orbLevel, dt, stats);
            }
        }

        private void UpdateTimedWeapon(WeaponType type, float dt, PlayerStats playerStats)
        {
            int level = GetWeaponLevel(type);
            if (level <= 0)
            {
                return;
            }

            float timer;
            if (!_cooldownTimers.TryGetValue(type, out timer))
            {
                timer = 0.25f;
            }

            timer -= dt;
            if (timer <= 0f)
            {
                WeaponLevelStats weaponStats = WeaponData.GetStats(type, level);
                bool fired = FireWeapon(type, level, weaponStats, playerStats);
                timer = fired
                    ? Mathf.Max(0.18f, weaponStats.Cooldown * playerStats.CooldownMultiplier)
                    : 0.22f;
            }

            _cooldownTimers[type] = timer;
        }

        private bool FireWeapon(WeaponType type, int level, WeaponLevelStats wStats, PlayerStats pStats)
        {
            switch (type)
            {
                case WeaponType.BloodScythe:
                    FireBloodScythe(level, wStats, pStats);
                    return true;
                case WeaponType.AbyssalBolts:
                    StartCoroutine(FireAbyssalBoltsBurst(level, wStats, pStats));
                    return true;
                case WeaponType.CathedralLightning:
                    FireCathedralLightning(level, wStats, pStats);
                    return true;
                case WeaponType.CursedFlame:
                    FireCursedFlame(level, wStats, pStats);
                    return true;
                case WeaponType.BloodChains:
                    return FireBloodChains(level, wStats, pStats);
                case WeaponType.FrostMire:
                    FireFrostMire(level, wStats, pStats);
                    return true;
                default:
                    return true;
            }
        }

        // =====================================================================
        // 1. BLOOD SCYTHE  ->  LV 5 EVOLUTION: CRIMSON VORTEX
        // =====================================================================

        private void FireBloodScythe(int level, WeaponLevelStats wStats, PlayerStats pStats)
        {
            bool evolved = WeaponData.IsEvolvedLevel(level);
            float dmgMult = SafeDamageMultiplier(pStats);
            float areaMult = SafeAreaMultiplier(pStats);
            int bonusProj = SafeBonusProjectiles(pStats);

            Vector3 playerPos = _player.transform.position;
            Vector3 aimDir = _player.FacingDirection;

            if (WaveDirector.Instance != null)
            {
                EnemyController nearest = WaveDirector.Instance.FindNearestEnemy(playerPos, 16f * Mathf.Lerp(1f, areaMult, 0.45f));
                if (nearest != null)
                {
                    Vector3 toEnemy = nearest.transform.position - playerPos;
                    toEnemy.y = 0f;
                    if (toEnemy.sqrMagnitude > 0.001f)
                    {
                        aimDir = toEnemy.normalized;
                    }
                }
            }

            if (aimDir.sqrMagnitude < 0.001f)
            {
                aimDir = Vector3.forward;
            }
            aimDir.Normalize();

            int count = evolved ? (wStats.Count + 2 + bonusProj) : (wStats.Count + bonusProj);
            float finalDamage = wStats.Damage * dmgMult;
            float slashRadius = WeaponData.GetScytheSlashRadius(level) * areaMult * (evolved ? 1.28f : 1.0f);
            float maxDist = wStats.AreaOrRange * Mathf.Lerp(1f, areaMult, 0.65f) * (evolved ? 1.15f : 1.0f);
            bool returnToPlayer = level >= 3;
            float visualScale = evolved
                ? (1.65f * Mathf.Lerp(1f, areaMult, 0.45f))
                : ((1.0f + (level - 1) * 0.14f) * Mathf.Lerp(1f, areaMult, 0.45f));

            float spreadStep = count == 2 ? 24f : (count == 3 ? 20f : 18f);
            float startAngle = -0.5f * (count - 1) * spreadStep;
            float ringStep = 360f / Mathf.Max(1, count);

            for (int i = 0; i < count; i++)
            {
                float angle = evolved ? (i * ringStep) : (startAngle + i * spreadStep);
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * aimDir;

                GameObject go = new GameObject(evolved ? "CrimsonVortexMegaScythe" : "BloodScytheProjectile");
                if (_combatContainer != null)
                {
                    go.transform.SetParent(_combatContainer, false);
                }
                go.transform.position = playerPos + Vector3.up * 1.0f + dir * (evolved ? 0.85f : 0.65f);
                go.transform.localScale = Vector3.one * visualScale;

                ProceduralMeshFactory.CreateScytheProjectileVisual(go.transform);

                Projectile proj = go.AddComponent<Projectile>();
                proj.InitScytheBoomerang(
                    dir,
                    wStats.SpeedOrDuration,
                    finalDamage,
                    slashRadius,
                    maxDist,
                    returnToPlayer,
                    _player.transform,
                    evolved
                );
                _activeProjectiles.Add(proj);
            }

            if (_player.Animator != null)
            {
                _player.Animator.TriggerAttackSwing(0.22f);
            }

            GameEvents.RaisePlaySfx(SfxType.Slash, evolved ? 1.2f : 1f);
            GameEvents.RaiseSpawnVfx(
                VfxType.BloodSlash,
                playerPos + Vector3.up * 1.0f + aimDir * 0.7f,
                Quaternion.LookRotation(aimDir, Vector3.up),
                evolved ? 1.65f : (1.0f + (level - 1) * 0.12f)
            );

            if (evolved)
            {
                GameEvents.RaiseSpawnVfx(
                    VfxType.BloodSlash,
                    playerPos + Vector3.up * 1.0f - aimDir * 0.7f,
                    Quaternion.LookRotation(-aimDir, Vector3.up),
                    1.65f
                );
                GameEvents.RaiseSpawnVfx(
                    VfxType.SoulDetonation,
                    playerPos + Vector3.up * 0.75f,
                    Quaternion.identity,
                    1.2f
                );
                GameEvents.RaiseCameraShake(0.18f, 0.14f);
            }
        }

        // =====================================================================
        // 2. ABYSSAL BOLTS  ->  LV 5 EVOLUTION: VOID BARRAGE
        // =====================================================================

        private IEnumerator FireAbyssalBoltsBurst(int level, WeaponLevelStats wStats, PlayerStats pStats)
        {
            bool evolved = WeaponData.IsEvolvedLevel(level);
            int count = wStats.Count + SafeBonusProjectiles(pStats);
            float areaMult = SafeAreaMultiplier(pStats);
            float range = wStats.AreaOrRange * Mathf.Lerp(1f, areaMult, 0.45f);
            float boltRadius = 0.42f * Mathf.Lerp(1f, areaMult, 0.55f) * (evolved ? 1.15f : 1.0f);
            float homingStrength = evolved ? 12.5f : (level >= 3 ? 9.5f : 7.5f);
            float staggerDelay = evolved ? 0.045f : 0.07f;

            for (int i = 0; i < count; i++)
            {
                if (_player == null || _player.IsDead || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
                {
                    yield break;
                }

                float finalDamage = wStats.Damage * SafeDamageMultiplier(pStats);
                Vector3 origin = _player.transform.position + Vector3.up * 1.1f;
                Vector3 dir = _player.FacingDirection;

                if (WaveDirector.Instance != null)
                {
                    EnemyController target = PickBoltTarget(origin, range, i);
                    if (target != null)
                    {
                        Vector3 toTarget = target.transform.position - origin;
                        toTarget.y = 0f;
                        if (toTarget.sqrMagnitude > 0.001f)
                        {
                            dir = toTarget.normalized;
                        }
                    }
                }

                if (dir.sqrMagnitude < 0.001f)
                {
                    dir = Vector3.forward;
                }
                dir.Normalize();

                // Slight fan offset so staggered bolts arc gracefully like gothic arcane missiles
                float fanOffset = (i - (count - 1) * 0.5f) * (evolved ? 8.5f : 7f);
                dir = Quaternion.Euler(0f, fanOffset, 0f) * dir;

                GameObject go = new GameObject(evolved ? "VoidBarrageBolt" : "AbyssalBoltProjectile");
                if (_combatContainer != null)
                {
                    go.transform.SetParent(_combatContainer, false);
                }
                go.transform.position = origin + dir * 0.55f;
                if (evolved)
                {
                    go.transform.localScale = Vector3.one * 1.18f;
                }

                ProceduralMeshFactory.CreateAbyssalBoltVisual(go.transform);

                Projectile proj = go.AddComponent<Projectile>();
                proj.InitStraight(
                    dir,
                    wStats.SpeedOrDuration,
                    finalDamage,
                    boltRadius,
                    2.2f,
                    wStats.Pierce,
                    false,
                    homingStrength,
                    MaterialPalette.AbyssVioletColor
                );

                if (evolved)
                {
                    proj.EnableSplitOnHit(finalDamage * 0.52f, 2, MaterialPalette.AbyssVioletColor);
                }

                _activeProjectiles.Add(proj);

                GameEvents.RaisePlaySfx(SfxType.BoltCast, i == 0 ? 0.85f : 0.45f);

                if (i < count - 1)
                {
                    yield return new WaitForSeconds(staggerDelay);
                }
            }
        }

        private EnemyController PickBoltTarget(Vector3 origin, float maxRange, int shotIndex)
        {
            if (WaveDirector.Instance == null)
            {
                return null;
            }

            if (shotIndex == 0)
            {
                return WaveDirector.Instance.FindNearestEnemy(origin, maxRange);
            }

            List<EnemyController> nearby = WaveDirector.Instance.FindEnemiesInRadius(origin, maxRange);
            if (nearby.Count == 0)
            {
                return null;
            }

            if (nearby.Count == 1)
            {
                return nearby[0];
            }

            // Sort nearest few enemies so burst bolts distribute cleanly across close threats
            nearby.Sort(delegate (EnemyController a, EnemyController b)
            {
                float da = (a.transform.position - origin).sqrMagnitude;
                float db = (b.transform.position - origin).sqrMagnitude;
                return da.CompareTo(db);
            });

            int pickIdx = shotIndex % Mathf.Min(4, nearby.Count);
            return nearby[pickIdx];
        }

        // =====================================================================
        // 3. CATHEDRAL LIGHTNING  ->  LV 5 EVOLUTION: WRATH TEMPEST
        // =====================================================================

        private void FireCathedralLightning(int level, WeaponLevelStats wStats, PlayerStats pStats)
        {
            bool evolved = WeaponData.IsEvolvedLevel(level);
            float dmgMult = SafeDamageMultiplier(pStats);
            float areaMult = SafeAreaMultiplier(pStats);
            int bonusProj = SafeBonusProjectiles(pStats);

            Vector3 playerPos = _player.transform.position;
            float castRange = wStats.SpeedOrDuration * Mathf.Lerp(1f, areaMult, 0.45f);
            float aoeRadius = wStats.AreaOrRange * areaMult;
            float finalDamage = wStats.Damage * dmgMult;
            int strikeCount = wStats.Count + bonusProj;

            List<EnemyController> candidates = WaveDirector.Instance != null
                ? WaveDirector.Instance.FindEnemiesInRadius(playerPos, castRange)
                : new List<EnemyController>();

            // Shuffle candidates for distinct random strikes
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int swapIdx = Random.Range(0, i + 1);
                EnemyController temp = candidates[i];
                candidates[i] = candidates[swapIdx];
                candidates[swapIdx] = temp;
            }

            List<Vector3> strikePositions = new List<Vector3>(strikeCount);
            for (int i = 0; i < strikeCount; i++)
            {
                if (i < candidates.Count && candidates[i] != null && !candidates[i].IsDead)
                {
                    Vector3 ePos = candidates[i].transform.position;
                    strikePositions.Add(new Vector3(ePos.x, 0f, ePos.z));
                }
                else
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float dist = Random.Range(3.5f, 10.5f);
                    Vector3 fallback = playerPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                    if (GothicArenaBuilder.Instance != null)
                    {
                        fallback = GothicArenaBuilder.Instance.ClampToArena(fallback, 0.5f);
                    }
                    fallback.y = 0f;
                    strikePositions.Add(fallback);
                }
            }

            Color chainArcColor = Color.Lerp(MaterialPalette.HolyGoldColor, MaterialPalette.BloodGlowColor, 0.42f);
            float chainReach = 5.5f * areaMult;
            float chainSplashRadius = 1.65f * areaMult;
            float chainDamage = finalDamage * 0.65f;

            for (int s = 0; s < strikePositions.Count; s++)
            {
                Vector3 strikePos = strikePositions[s];

                if (VFXManager.Instance != null)
                {
                    VFXManager.Instance.SpawnLightningBolt(strikePos + Vector3.up * 16f, strikePos, aoeRadius);
                }
                else
                {
                    GameEvents.RaiseSpawnVfx(VfxType.LightningStrike, strikePos, Quaternion.identity, aoeRadius);
                }

                if (WaveDirector.Instance == null)
                {
                    continue;
                }

                HashSet<EnemyController> primaryHitSet = evolved ? new HashSet<EnemyController>() : null;
                Vector3 arcOrigin = strikePos;
                bool hasArcOrigin = false;

                List<EnemyController> hitTargets = WaveDirector.Instance.FindEnemiesInRadius(strikePos, aoeRadius);
                for (int j = 0; j < hitTargets.Count; j++)
                {
                    EnemyController enemy = hitTargets[j];
                    if (enemy == null || enemy.IsDead)
                    {
                        continue;
                    }

                    if (evolved)
                    {
                        primaryHitSet.Add(enemy);
                        if (!hasArcOrigin)
                        {
                            arcOrigin = enemy.transform.position;
                            hasArcOrigin = true;
                        }
                    }

                    Vector3 outDir = ComputeSafePushDir(enemy.transform.position, strikePos, playerPos);
                    enemy.TakeDamageWithColor(
                        finalDamage,
                        outDir,
                        5.5f,
                        true,
                        MaterialPalette.HolyGoldColor
                    );
                    pStats.NotifyDamageDealt(finalDamage);
                }

                // LV 5 WRATH TEMPEST: chain golden-crimson arcs to up to 2 additional enemies within 5.5m!
                if (evolved)
                {
                    List<EnemyController> nearbyForChain = WaveDirector.Instance.FindEnemiesInRadius(arcOrigin, chainReach);
                    List<EnemyController> chainCandidates = new List<EnemyController>();
                    for (int c = 0; c < nearbyForChain.Count; c++)
                    {
                        EnemyController cand = nearbyForChain[c];
                        if (cand == null || cand.IsDead)
                        {
                            continue;
                        }
                        if (primaryHitSet != null && primaryHitSet.Contains(cand))
                        {
                            continue;
                        }
                        chainCandidates.Add(cand);
                    }

                    if (chainCandidates.Count > 1)
                    {
                        Vector3 sortOrigin = arcOrigin;
                        chainCandidates.Sort(delegate (EnemyController a, EnemyController b)
                        {
                            float da = (a.transform.position - sortOrigin).sqrMagnitude;
                            float db = (b.transform.position - sortOrigin).sqrMagnitude;
                            return da.CompareTo(db);
                        });
                    }

                    int links = Mathf.Min(2, chainCandidates.Count);
                    for (int k = 0; k < links; k++)
                    {
                        EnemyController target = chainCandidates[k];
                        if (target == null || target.IsDead)
                        {
                            continue;
                        }

                        Vector3 targetPos = target.transform.position;
                        if (VFXManager.Instance != null)
                        {
                            VFXManager.Instance.SpawnChainBeam(
                                arcOrigin + Vector3.up * 1.15f,
                                targetPos + Vector3.up * 0.95f,
                                chainArcColor,
                                0.28f
                            );
                        }

                        GameEvents.RaiseSpawnVfx(
                            VfxType.CritImpact,
                            targetPos + Vector3.up * 0.90f,
                            Quaternion.identity,
                            0.72f
                        );

                        // Snapshot small AoE splash around each chained impact (including target itself)
                        List<EnemyController> arcVictims = WaveDirector.Instance.FindEnemiesInRadius(targetPos, chainSplashRadius);
                        bool targetHitInSplash = false;
                        for (int v = 0; v < arcVictims.Count; v++)
                        {
                            EnemyController victim = arcVictims[v];
                            if (victim == null || victim.IsDead)
                            {
                                continue;
                            }

                            bool isPrimaryChainTarget = (victim == target);
                            if (isPrimaryChainTarget)
                            {
                                targetHitInSplash = true;
                            }

                            Vector3 chainDir = ComputeSafePushDir(victim.transform.position, arcOrigin, playerPos);
                            victim.TakeDamageWithColor(
                                chainDamage,
                                chainDir,
                                4.0f,
                                isPrimaryChainTarget,
                                chainArcColor,
                                !isPrimaryChainTarget
                            );
                            pStats.NotifyDamageDealt(chainDamage);
                        }

                        if (!targetHitInSplash && target != null && !target.IsDead)
                        {
                            Vector3 chainDir = ComputeSafePushDir(targetPos, arcOrigin, playerPos);
                            target.TakeDamageWithColor(
                                chainDamage,
                                chainDir,
                                4.0f,
                                true,
                                chainArcColor
                            );
                            pStats.NotifyDamageDealt(chainDamage);
                        }
                    }
                }
            }

            GameEvents.RaisePlaySfx(SfxType.Lightning, evolved ? 1.15f : 1f);
            GameEvents.RaiseCameraFovPunch(evolved ? -1.7f : -1.2f, evolved ? 0.20f : 0.16f);
            GameEvents.RaiseCameraShake(evolved ? 0.28f : 0.22f, evolved ? 0.18f : 0.16f);
        }

        // =====================================================================
        // 4. CURSED FLAME  ->  LV 5 EVOLUTION: HELLFIRE CALDERA
        // =====================================================================

        private void FireCursedFlame(int level, WeaponLevelStats wStats, PlayerStats pStats)
        {
            bool evolved = WeaponData.IsEvolvedLevel(level);
            float dmgMult = SafeDamageMultiplier(pStats);
            float areaMult = SafeAreaMultiplier(pStats);
            int bonusProj = SafeBonusProjectiles(pStats);

            Vector3 playerPos = _player.transform.position;
            Vector3 startPos = playerPos + Vector3.up * 1.25f;
            float tickDamage = wStats.Damage * dmgMult;
            int vialCount = wStats.Count + bonusProj;
            float poolRadius = wStats.AreaOrRange * areaMult * (evolved ? 1.35f : 1.0f);
            float poolDuration = wStats.SpeedOrDuration * (evolved ? 1.15f : 1.0f);

            List<EnemyController> candidates = WaveDirector.Instance != null
                ? WaveDirector.Instance.FindEnemiesInRadius(playerPos, 11.5f * Mathf.Lerp(1f, areaMult, 0.35f))
                : new List<EnemyController>();

            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int swapIdx = Random.Range(0, i + 1);
                EnemyController temp = candidates[i];
                candidates[i] = candidates[swapIdx];
                candidates[swapIdx] = temp;
            }

            for (int i = 0; i < vialCount; i++)
            {
                Vector3 targetPos;
                if (i < candidates.Count && candidates[i] != null && !candidates[i].IsDead)
                {
                    targetPos = candidates[i].transform.position;
                }
                else
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float dist = Random.Range(3.8f, 8.8f);
                    targetPos = playerPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                }

                if (GothicArenaBuilder.Instance != null)
                {
                    targetPos = GothicArenaBuilder.Instance.ClampToArena(targetPos, 0.5f);
                }
                targetPos.y = 0.05f;

                GameObject go = new GameObject(evolved ? "HellfireCalderaBomb" : "CursedFlameVial");
                if (_combatContainer != null)
                {
                    go.transform.SetParent(_combatContainer, false);
                }
                go.transform.position = startPos;
                if (evolved)
                {
                    go.transform.localScale = Vector3.one * 1.32f;
                }

                ProceduralMeshFactory.CreateFlameVialVisual(go.transform);

                Projectile proj = go.AddComponent<Projectile>();
                proj.InitFlameVial(
                    startPos,
                    targetPos,
                    0.48f,
                    tickDamage,
                    poolRadius,
                    poolDuration,
                    evolved
                );
                _activeProjectiles.Add(proj);
            }
        }

        // =====================================================================
        // 5. BLOOD CHAINS (LUST)  ->  LV 5 EVOLUTION: CRIMSON DOMINION
        // =====================================================================

        private bool FireBloodChains(int level, WeaponLevelStats wStats, PlayerStats pStats)
        {
            if (WaveDirector.Instance == null)
            {
                return false;
            }

            bool evolved = WeaponData.IsEvolvedLevel(level);
            float dmgMult = SafeDamageMultiplier(pStats);
            float areaMult = SafeAreaMultiplier(pStats);
            int bonusProj = SafeBonusProjectiles(pStats);

            Vector3 playerPos = _player.transform.position;
            float reach = wStats.AreaOrRange * areaMult;
            int maxTargets = wStats.Count + bonusProj;
            float finalDamage = wStats.Damage * dmgMult;
            float charmDuration = wStats.SpeedOrDuration;

            List<EnemyController> nearby = WaveDirector.Instance.FindEnemiesInRadius(playerPos, reach);
            if (nearby.Count == 0)
            {
                return false;
            }

            // Sort nearest enemies first so Blood Chains always lash the most immediate threats
            nearby.Sort(delegate (EnemyController a, EnemyController b)
            {
                float da = (a.transform.position - playerPos).sqrMagnitude;
                float db = (b.transform.position - playerPos).sqrMagnitude;
                return da.CompareTo(db);
            });

            int pickCount = Mathf.Min(maxTargets, nearby.Count);
            List<EnemyController> targets = new List<EnemyController>(pickCount);
            List<Vector3> targetPositions = new List<Vector3>(pickCount);
            for (int i = 0; i < pickCount; i++)
            {
                EnemyController e = nearby[i];
                if (e != null && !e.IsDead)
                {
                    targets.Add(e);
                    targetPositions.Add(e.transform.position);
                }
            }

            if (targets.Count == 0)
            {
                return false;
            }

            Vector3 chainOrigin = playerPos + Vector3.up * 1.05f;
            float beamDuration = evolved ? 0.34f : 0.24f;
            Color primaryColor = MaterialPalette.LustMagentaColor;
            Color webColor = Color.Lerp(MaterialPalette.LustMagentaColor, MaterialPalette.BloodGlowColor, 0.38f);

            // Spawn blazing magenta-crimson chain whips from player to every chained target
            for (int i = 0; i < targets.Count; i++)
            {
                EnemyController enemy = targets[i];
                Vector3 cachedPos = targetPositions[i];
                Vector3 toTarget = cachedPos - playerPos;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                Vector3 dirToTarget = dist > 0.001f ? (toTarget / dist) : Vector3.forward;

                if (VFXManager.Instance != null)
                {
                    VFXManager.Instance.SpawnChainBeam(
                        chainOrigin,
                        cachedPos + Vector3.up * 0.95f,
                        primaryColor,
                        beamDuration
                    );
                }

                GameEvents.RaiseSpawnVfx(
                    VfxType.ChainWhip,
                    cachedPos + Vector3.up * 0.92f,
                    Quaternion.LookRotation(dirToTarget, Vector3.up),
                    evolved ? 1.28f : 1.0f
                );

                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                // Pull distant foes inward; stagger close foes slightly back so we never pull into player face
                Vector3 knockDir = dist > 2.6f ? -dirToTarget : dirToTarget;
                float knockForce = dist > 2.6f ? 4.2f : 2.1f;

                enemy.ApplyCharm(charmDuration);
                enemy.TakeDamageWithColor(
                    finalDamage,
                    knockDir,
                    knockForce,
                    true,
                    primaryColor
                );
                pStats.NotifyDamageDealt(finalDamage);
            }

            // LV 5 CRIMSON DOMINION: weave blazing magenta web nova + crimson detonation pulses on every chained target!
            if (evolved)
            {
                if (VFXManager.Instance != null && targetPositions.Count >= 3)
                {
                    for (int i = 0; i < targetPositions.Count; i++)
                    {
                        Vector3 a = targetPositions[i] + Vector3.up * 0.92f;
                        Vector3 b = targetPositions[(i + 1) % targetPositions.Count] + Vector3.up * 0.92f;
                        VFXManager.Instance.SpawnChainBeam(a, b, webColor, 0.30f);
                    }
                }

                float pulseRadius = 2.4f * areaMult;
                float pulseDamage = finalDamage * 0.45f;

                for (int i = 0; i < targetPositions.Count; i++)
                {
                    Vector3 detPos = targetPositions[i];
                    GameEvents.RaiseSpawnVfx(
                        VfxType.SoulDetonation,
                        detPos + Vector3.up * 0.72f,
                        Quaternion.identity,
                        0.92f
                    );

                    List<EnemyController> pulseVictims = WaveDirector.Instance.FindEnemiesInRadius(detPos, pulseRadius);
                    for (int v = 0; v < pulseVictims.Count; v++)
                    {
                        EnemyController victim = pulseVictims[v];
                        if (victim == null || victim.IsDead)
                        {
                            continue;
                        }

                        Vector3 outDir = ComputeSafePushDir(victim.transform.position, detPos, playerPos);
                        victim.TakeDamageWithColor(
                            pulseDamage,
                            outDir,
                            3.2f,
                            false,
                            webColor,
                            true
                        );
                        pStats.NotifyDamageDealt(pulseDamage);
                    }
                }

                GameEvents.RaiseCameraShake(0.20f, 0.16f);
            }

            if (_player.Animator != null)
            {
                _player.Animator.TriggerAttackSwing(0.20f);
            }

            GameEvents.RaisePlaySfx(SfxType.Slash, evolved ? 1.15f : 0.85f);
            return true;
        }

        // =====================================================================
        // 6. FROST MIRE (SLOTH)  ->  LV 5 EVOLUTION: GLACIAL OBLIVION
        // =====================================================================

        private void FireFrostMire(int level, WeaponLevelStats wStats, PlayerStats pStats)
        {
            bool evolved = WeaponData.IsEvolvedLevel(level);
            float dmgMult = SafeDamageMultiplier(pStats);
            float areaMult = SafeAreaMultiplier(pStats);
            int bonusProj = SafeBonusProjectiles(pStats);

            Vector3 playerPos = _player.transform.position;
            int zoneCount = wStats.Count + bonusProj;
            float radius = wStats.AreaOrRange * areaMult;
            float tickDamage = wStats.Damage * dmgMult;
            float duration = wStats.SpeedOrDuration;
            float tickInterval = evolved ? 0.42f : 0.48f;
            float slowFactor = evolved ? 0.55f : 0.45f;

            float searchRange = 13.5f * Mathf.Lerp(1f, areaMult, 0.35f);
            List<EnemyController> enemies = WaveDirector.Instance != null
                ? WaveDirector.Instance.FindEnemiesInRadius(playerPos, searchRange)
                : new List<EnemyController>();

            List<Vector3> chosenPositions = PickFrostClusterPositions(playerPos, enemies, zoneCount, radius);

            for (int i = 0; i < chosenPositions.Count; i++)
            {
                Vector3 dropPos = chosenPositions[i];
                if (GothicArenaBuilder.Instance != null)
                {
                    dropPos = GothicArenaBuilder.Instance.ClampToArena(dropPos, 0.6f);
                }
                dropPos.y = 0f;

                SpawnFrostMireZone(
                    dropPos,
                    radius,
                    tickDamage,
                    tickInterval,
                    duration,
                    slowFactor,
                    evolved
                );

                float novaScale = Mathf.Clamp(radius / 2.8f, 0.95f, 1.85f);
                GameEvents.RaiseSpawnVfx(
                    VfxType.FrostNova,
                    dropPos + Vector3.up * 0.14f,
                    Quaternion.identity,
                    novaScale
                );

                // Instant initial slow (+ brief snap-freeze at Lv 5 Glacial Oblivion) on drop
                if (WaveDirector.Instance != null)
                {
                    List<EnemyController> initialCaught = WaveDirector.Instance.FindEnemiesInRadius(dropPos, radius);
                    for (int e = 0; e < initialCaught.Count; e++)
                    {
                        EnemyController victim = initialCaught[e];
                        if (victim == null || victim.IsDead)
                        {
                            continue;
                        }

                        victim.ApplySlow(slowFactor, 1.1f);
                        if (evolved)
                        {
                            victim.ApplyFreeze(0.55f);
                        }
                    }
                }
            }

            GameEvents.RaisePlaySfx(SfxType.BoltCast, evolved ? 1.0f : 0.80f);
            GameEvents.RaiseCameraShake(evolved ? 0.18f : 0.10f, evolved ? 0.16f : 0.11f);
        }

        private List<Vector3> PickFrostClusterPositions(
            Vector3 playerPos,
            List<EnemyController> enemies,
            int zoneCount,
            float zoneRadius)
        {
            List<Vector3> result = new List<Vector3>(zoneCount);
            float minSpacingSqr = (zoneRadius * 1.15f) * (zoneRadius * 1.15f);
            float clusterRadiusSqr = zoneRadius * zoneRadius;

            if (enemies != null && enemies.Count > 0)
            {
                // Rank enemies by local cluster density so Frost Mire drops right beneath dense hordes
                int[] neighborCounts = new int[enemies.Count];
                for (int i = 0; i < enemies.Count; i++)
                {
                    EnemyController ei = enemies[i];
                    if (ei == null || ei.IsDead)
                    {
                        neighborCounts[i] = -1;
                        continue;
                    }

                    Vector3 pi = ei.transform.position;
                    int score = 1;
                    for (int j = 0; j < enemies.Count; j++)
                    {
                        if (i == j || enemies[j] == null || enemies[j].IsDead)
                        {
                            continue;
                        }
                        float dx = enemies[j].transform.position.x - pi.x;
                        float dz = enemies[j].transform.position.z - pi.z;
                        if (dx * dx + dz * dz <= clusterRadiusSqr)
                        {
                            score++;
                        }
                    }
                    neighborCounts[i] = score;
                }

                for (int z = 0; z < zoneCount; z++)
                {
                    int bestIdx = -1;
                    int bestScore = -1;
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        if (neighborCounts[i] <= bestScore || enemies[i] == null || enemies[i].IsDead)
                        {
                            continue;
                        }

                        Vector3 pos = enemies[i].transform.position;
                        bool tooClose = false;
                        for (int r = 0; r < result.Count; r++)
                        {
                            float dx = pos.x - result[r].x;
                            float dz = pos.z - result[r].z;
                            if (dx * dx + dz * dz < minSpacingSqr)
                            {
                                tooClose = true;
                                break;
                            }
                        }

                        if (!tooClose)
                        {
                            bestScore = neighborCounts[i];
                            bestIdx = i;
                        }
                    }

                    if (bestIdx >= 0)
                    {
                        result.Add(enemies[bestIdx].transform.position);
                        neighborCounts[bestIdx] = -1;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            // Fill remaining zones neatly around the player so defensive slow-fields always spawn
            int fallbackIndex = 0;
            while (result.Count < zoneCount)
            {
                float baseAngle = Mathf.Atan2(_player.FacingDirection.z, _player.FacingDirection.x);
                float angle = baseAngle + fallbackIndex * (Mathf.PI * 2f / Mathf.Max(1, zoneCount));
                float dist = fallbackIndex == 0 && result.Count == 0 ? 2.4f : 4.2f;
                Vector3 pos = playerPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                result.Add(pos);
                fallbackIndex++;
            }

            return result;
        }

        // =====================================================================
        // 7. SOUL ORBS  ->  LV 5 EVOLUTION: ABYSSAL HALO
        // =====================================================================

        private void RebuildSoulOrbs(int level)
        {
            WeaponLevelStats stats = WeaponData.GetStats(WeaponType.SoulOrbs, level);
            int bonusProj = _player != null ? SafeBonusProjectiles(_player.Stats) : 0;
            RebuildSoulOrbs(level, stats.Count + bonusProj);
        }

        private void RebuildSoulOrbs(int level, int totalCount)
        {
            ClearSoulOrbVisuals();

            bool evolved = WeaponData.IsEvolvedLevel(level);
            _orbVisualsEvolved = evolved;

            WeaponLevelStats stats = WeaponData.GetStats(WeaponType.SoulOrbs, level);
            float areaMult = _player != null ? SafeAreaMultiplier(_player.Stats) : 1f;
            float baseRadius = stats.AreaOrRange * areaMult;
            Vector3 center = _player != null ? (_player.transform.position + Vector3.up * 1.0f) : Vector3.up;

            int safeCount = Mathf.Max(1, totalCount);
            int innerCount = evolved ? Mathf.Max(1, safeCount / 2) : safeCount;
            int outerCount = evolved ? Mathf.Max(1, safeCount - innerCount) : 0;

            for (int i = 0; i < safeCount; i++)
            {
                GameObject orb = ProceduralMeshFactory.CreateSoulOrbVisual(_orbsContainer);
                if (orb == null)
                {
                    continue;
                }

                bool isOuterRing = evolved && i >= innerCount;
                orb.name = isOuterRing ? ("AbyssalHaloOuterOrb_" + i) : ("SoulOrb_" + i);

                float ringRadius = evolved
                    ? (isOuterRing ? baseRadius * 1.12f : baseRadius * 0.68f)
                    : baseRadius;
                int indexInRing = isOuterRing ? (i - innerCount) : i;
                int countInRing = isOuterRing ? outerCount : innerCount;
                float angleStep = 360f / Mathf.Max(1, countInRing);
                float baseAngle = isOuterRing ? _orbOuterAngleDeg : _orbOrbitAngleDeg;
                float rad = (baseAngle + indexInRing * angleStep) * Mathf.Deg2Rad;

                orb.transform.position = new Vector3(
                    center.x + Mathf.Cos(rad) * ringRadius,
                    center.y,
                    center.z + Mathf.Sin(rad) * ringRadius
                );

                if (evolved)
                {
                    orb.transform.localScale = Vector3.one * (isOuterRing ? 1.24f : 1.15f);
                }

                Color primaryTrail = evolved
                    ? (isOuterRing ? MaterialPalette.AbyssVioletColor : MaterialPalette.SoulCyanColor)
                    : MaterialPalette.SoulCyanColor;
                Color tailTrail = evolved
                    ? (isOuterRing ? MaterialPalette.BloodGlowColor : MaterialPalette.HolyGoldColor)
                    : MaterialPalette.AbyssVioletColor;

                Projectile.AttachGothicTrailAndLight(
                    orb.transform,
                    primaryTrail,
                    tailTrail,
                    evolved ? 0.30f : 0.25f,
                    evolved ? 0.44f : 0.36f,
                    Vector3.zero,
                    evolved ? 5.0f : 4.2f,
                    evolved ? 2.25f : 1.9f
                );
                _orbVisuals.Add(orb.transform);
            }
        }

        private void ClearSoulOrbVisuals()
        {
            for (int i = _orbVisuals.Count - 1; i >= 0; i--)
            {
                if (_orbVisuals[i] != null)
                {
                    _orbVisuals[i].gameObject.SetActive(false);
                    Destroy(_orbVisuals[i].gameObject);
                }
            }
            _orbVisuals.Clear();
        }

        private void UpdateSoulOrbs(int level, float dt, PlayerStats pStats)
        {
            WeaponLevelStats wStats = WeaponData.GetStats(WeaponType.SoulOrbs, level);
            bool evolved = WeaponData.IsEvolvedLevel(level);
            int desiredCount = wStats.Count + SafeBonusProjectiles(pStats);

            if (_orbVisuals.Count != desiredCount || _orbVisualsEvolved != evolved)
            {
                RebuildSoulOrbs(level, desiredCount);
            }

            float hasteFactor = 1f / Mathf.Lerp(1f, pStats.CooldownMultiplier, 0.5f);
            float angularSpeed = wStats.SpeedOrDuration * hasteFactor;
            _orbOrbitAngleDeg += angularSpeed * dt;
            if (_orbOrbitAngleDeg >= 360f)
            {
                _orbOrbitAngleDeg -= 360f;
            }

            if (evolved)
            {
                _orbOuterAngleDeg -= angularSpeed * 0.82f * dt;
                if (_orbOuterAngleDeg < 0f)
                {
                    _orbOuterAngleDeg += 360f;
                }
            }

            float areaMult = SafeAreaMultiplier(pStats);
            float dmgMult = SafeDamageMultiplier(pStats);
            Vector3 center = _player.transform.position + Vector3.up * 1.0f;
            float baseOrbitRadius = wStats.AreaOrRange * areaMult;
            float effectiveHitRadius = OrbHitRadius * Mathf.Lerp(1f, areaMult, 0.55f) * (evolved ? 1.22f : 1.0f);
            float damage = wStats.Damage * dmgMult;
            float hitCd = wStats.Cooldown;
            float now = Time.time;

            int total = _orbVisuals.Count;
            int innerCount = evolved ? Mathf.Max(1, total / 2) : total;
            int outerCount = evolved ? Mathf.Max(1, total - innerCount) : 0;

            for (int i = 0; i < total; i++)
            {
                Transform orb = _orbVisuals[i];
                if (orb == null)
                {
                    continue;
                }

                bool isOuterRing = evolved && i >= innerCount;
                float ringRadius = evolved
                    ? (isOuterRing ? baseOrbitRadius * 1.12f : baseOrbitRadius * 0.68f)
                    : baseOrbitRadius;
                int indexInRing = isOuterRing ? (i - innerCount) : i;
                int countInRing = isOuterRing ? outerCount : innerCount;
                float angleStep = 360f / Mathf.Max(1, countInRing);
                float baseAngle = isOuterRing ? _orbOuterAngleDeg : _orbOrbitAngleDeg;

                float rad = (baseAngle + indexInRing * angleStep) * Mathf.Deg2Rad;
                float bobY = Mathf.Sin(now * (evolved ? 6.2f : 4.5f) + i * 1.1f) * 0.14f;
                Vector3 orbPos = new Vector3(
                    center.x + Mathf.Cos(rad) * ringRadius,
                    center.y + bobY,
                    center.z + Mathf.Sin(rad) * ringRadius
                );

                orb.position = orbPos;
                orb.Rotate(0f, (evolved ? 320f : 200f) * dt, 0f, Space.World);

                if (WaveDirector.Instance == null)
                {
                    continue;
                }

                List<EnemyController> touched = WaveDirector.Instance.FindEnemiesInRadius(orbPos, effectiveHitRadius);
                for (int e = 0; e < touched.Count; e++)
                {
                    EnemyController enemy = touched[e];
                    if (enemy == null || enemy.IsDead)
                    {
                        continue;
                    }

                    float nextAllowed;
                    if (_orbEnemyNextHitTime.TryGetValue(enemy, out nextAllowed) && now < nextAllowed)
                    {
                        continue;
                    }

                    _orbEnemyNextHitTime[enemy] = now + hitCd;

                    Vector3 pushDir = ComputeSafePushDir(enemy.transform.position, _player.transform.position, orbPos);
                    enemy.TakeDamageWithColor(
                        damage,
                        pushDir,
                        evolved ? 4.8f : 4.2f,
                        true,
                        isOuterRing ? MaterialPalette.AbyssVioletColor : MaterialPalette.SoulCyanColor
                    );
                    pStats.NotifyDamageDealt(damage);
                }
            }

            // LV 5 ABYSSAL HALO: pulsing fiery burn ring around the player!
            if (evolved)
            {
                _evolvedHaloBurnTimer -= dt;
                if (_evolvedHaloBurnTimer <= 0f)
                {
                    _evolvedHaloBurnTimer = 0.65f;
                    PulseAbyssalHaloBurnRing(baseOrbitRadius * 1.08f, damage * 0.55f, pStats);
                }
            }

            _orbCleanupTimer += dt;
            if (_orbCleanupTimer >= 2.0f)
            {
                _orbCleanupTimer = 0f;
                _staleOrbKeys.Clear();
                foreach (KeyValuePair<EnemyController, float> kvp in _orbEnemyNextHitTime)
                {
                    if (kvp.Key == null || kvp.Key.IsDead || kvp.Value < now - 1f)
                    {
                        _staleOrbKeys.Add(kvp.Key);
                    }
                }
                for (int i = 0; i < _staleOrbKeys.Count; i++)
                {
                    _orbEnemyNextHitTime.Remove(_staleOrbKeys[i]);
                }
            }
        }

        private void PulseAbyssalHaloBurnRing(float ringRadius, float burnDamage, PlayerStats pStats)
        {
            Vector3 playerPos = _player.transform.position;
            float vfxScale = Mathf.Clamp(ringRadius / 3.2f, 0.90f, 1.55f);

            GameEvents.RaiseSpawnVfx(
                VfxType.SoulDetonation,
                playerPos + Vector3.up * 0.45f,
                Quaternion.identity,
                vfxScale
            );

            if (VFXManager.Instance != null)
            {
                VFXManager.Instance.SpawnDynamicLightFlash(
                    playerPos + Vector3.up * 1.1f,
                    MaterialPalette.SoulCyanColor,
                    3.2f,
                    ringRadius * 2.1f,
                    0.24f
                );
            }

            if (WaveDirector.Instance == null)
            {
                return;
            }

            List<EnemyController> scorched = WaveDirector.Instance.FindEnemiesInRadius(playerPos, ringRadius);
            for (int i = 0; i < scorched.Count; i++)
            {
                EnemyController enemy = scorched[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                Vector3 pushDir = ComputeSafePushDir(enemy.transform.position, playerPos, playerPos);
                enemy.TakeDamageWithColor(
                    burnDamage,
                    pushDir,
                    2.6f,
                    false,
                    MaterialPalette.BrimstoneOrangeColor,
                    true
                );
                pStats.NotifyDamageDealt(burnDamage);
            }
        }

        private static Vector3 ComputeSafePushDir(Vector3 targetPos, Vector3 primaryOrigin, Vector3 fallbackOrigin)
        {
            Vector3 dir = targetPos - primaryOrigin;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
            {
                dir = targetPos - fallbackOrigin;
                dir.y = 0f;
            }
            if (dir.sqrMagnitude < 0.001f)
            {
                return Vector3.forward;
            }
            return dir.normalized;
        }

        private static float SafeDamageMultiplier(PlayerStats pStats)
        {
            return pStats != null ? Mathf.Max(0.1f, pStats.GetDynamicDamageMultiplier()) : 1f;
        }

        private static float SafeAreaMultiplier(PlayerStats pStats)
        {
            return (pStats != null && pStats.AreaMultiplier > 0.05f) ? pStats.AreaMultiplier : 1f;
        }

        private static int SafeBonusProjectiles(PlayerStats pStats)
        {
            return pStats != null ? Mathf.Max(0, pStats.BonusProjectiles) : 0;
        }
    }
}
