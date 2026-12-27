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
        private float _orbCleanupTimer;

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
            _orbCleanupTimer = 0f;

            _weaponLevels[WeaponType.BloodScythe] = 1;
            _cooldownTimers[WeaponType.BloodScythe] = 0.35f;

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

        public HazardZone SpawnHazardZone(
            Vector3 position,
            float radius,
            float damagePerTick,
            float tickInterval,
            float duration)
        {
            GameObject go = new GameObject("CursedFlamePool");
            if (_combatContainer != null)
            {
                go.transform.SetParent(_combatContainer, false);
            }
            go.transform.position = new Vector3(position.x, 0.02f, position.z);

            ProceduralMeshFactory.CreateCursedFlamePoolVisual(radius, go.transform);

            HazardZone zone = go.AddComponent<HazardZone>();
            zone.Initialize(radius, damagePerTick, tickInterval, duration);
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
                FireWeapon(type, level, weaponStats, playerStats);
                timer = Mathf.Max(0.18f, weaponStats.Cooldown * playerStats.CooldownMultiplier);
            }

            _cooldownTimers[type] = timer;
        }

        private void FireWeapon(WeaponType type, int level, WeaponLevelStats wStats, PlayerStats pStats)
        {
            switch (type)
            {
                case WeaponType.BloodScythe:
                    FireBloodScythe(level, wStats, pStats);
                    break;
                case WeaponType.AbyssalBolts:
                    StartCoroutine(FireAbyssalBoltsBurst(level, wStats, pStats));
                    break;
                case WeaponType.CathedralLightning:
                    FireCathedralLightning(wStats, pStats);
                    break;
                case WeaponType.CursedFlame:
                    FireCursedFlame(wStats, pStats);
                    break;
            }
        }

        private void FireBloodScythe(int level, WeaponLevelStats wStats, PlayerStats pStats)
        {
            Vector3 playerPos = _player.transform.position;
            Vector3 aimDir = _player.FacingDirection;

            if (WaveDirector.Instance != null)
            {
                EnemyController nearest = WaveDirector.Instance.FindNearestEnemy(playerPos, 16f);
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

            int count = wStats.Count;
            float spreadStep = count == 2 ? 24f : (count == 3 ? 20f : 18f);
            float startAngle = -0.5f * (count - 1) * spreadStep;

            float finalDamage = wStats.Damage * pStats.DamageMultiplier;
            float slashRadius = WeaponData.GetScytheSlashRadius(level);
            bool returnToPlayer = level >= 3;
            float visualScale = 1.0f + (level - 1) * 0.14f;

            for (int i = 0; i < count; i++)
            {
                float angle = startAngle + i * spreadStep;
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * aimDir;

                GameObject go = new GameObject("BloodScytheProjectile");
                if (_combatContainer != null)
                {
                    go.transform.SetParent(_combatContainer, false);
                }
                go.transform.position = playerPos + Vector3.up * 1.0f + dir * 0.65f;
                go.transform.localScale = Vector3.one * visualScale;

                ProceduralMeshFactory.CreateScytheProjectileVisual(go.transform);

                Projectile proj = go.AddComponent<Projectile>();
                proj.InitScytheBoomerang(
                    dir,
                    wStats.SpeedOrDuration,
                    finalDamage,
                    slashRadius,
                    wStats.AreaOrRange,
                    returnToPlayer,
                    _player.transform
                );
                _activeProjectiles.Add(proj);
            }

            if (_player.Animator != null)
            {
                _player.Animator.TriggerAttackSwing(0.22f);
            }

            GameEvents.RaisePlaySfx(SfxType.Slash, 1f);
            GameEvents.RaiseSpawnVfx(
                VfxType.BloodSlash,
                playerPos + Vector3.up * 1.0f + aimDir * 0.7f,
                Quaternion.LookRotation(aimDir, Vector3.up),
                1.0f + (level - 1) * 0.12f
            );
        }

        private IEnumerator FireAbyssalBoltsBurst(int level, WeaponLevelStats wStats, PlayerStats pStats)
        {
            int count = wStats.Count;
            float finalDamage = wStats.Damage * pStats.DamageMultiplier;
            float homingStrength = level >= 3 ? 9.5f : 7.5f;

            for (int i = 0; i < count; i++)
            {
                if (_player == null || _player.IsDead || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
                {
                    yield break;
                }

                Vector3 origin = _player.transform.position + Vector3.up * 1.1f;
                Vector3 dir = _player.FacingDirection;

                if (WaveDirector.Instance != null)
                {
                    EnemyController target = PickBoltTarget(origin, wStats.AreaOrRange, i);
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

                // Slight fan offset so staggered bolts arc gracefully like gothic arcane missiles
                float fanOffset = (i - (count - 1) * 0.5f) * 7f;
                dir = Quaternion.Euler(0f, fanOffset, 0f) * dir;

                GameObject go = new GameObject("AbyssalBoltProjectile");
                if (_combatContainer != null)
                {
                    go.transform.SetParent(_combatContainer, false);
                }
                go.transform.position = origin + dir * 0.55f;

                ProceduralMeshFactory.CreateAbyssalBoltVisual(go.transform);

                Projectile proj = go.AddComponent<Projectile>();
                proj.InitStraight(
                    dir,
                    wStats.SpeedOrDuration,
                    finalDamage,
                    0.42f,
                    2.2f,
                    wStats.Pierce,
                    false,
                    homingStrength,
                    MaterialPalette.AbyssVioletColor
                );
                _activeProjectiles.Add(proj);

                GameEvents.RaisePlaySfx(SfxType.BoltCast, i == 0 ? 0.85f : 0.45f);

                if (i < count - 1)
                {
                    yield return new WaitForSeconds(0.07f);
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

            int pickIdx = shotIndex % Mathf.Min(3, nearby.Count);
            return nearby[pickIdx];
        }

        private void FireCathedralLightning(WeaponLevelStats wStats, PlayerStats pStats)
        {
            Vector3 playerPos = _player.transform.position;
            float castRange = wStats.SpeedOrDuration; // 13.5f
            float aoeRadius = wStats.AreaOrRange;
            float finalDamage = wStats.Damage * pStats.DamageMultiplier;
            int strikeCount = wStats.Count;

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

                if (WaveDirector.Instance != null)
                {
                    List<EnemyController> hitTargets = WaveDirector.Instance.FindEnemiesInRadius(strikePos, aoeRadius);
                    for (int j = 0; j < hitTargets.Count; j++)
                    {
                        EnemyController enemy = hitTargets[j];
                        if (enemy == null || enemy.IsDead)
                        {
                            continue;
                        }

                        Vector3 outDir = enemy.transform.position - strikePos;
                        outDir.y = 0f;
                        if (outDir.sqrMagnitude < 0.001f)
                        {
                            outDir = enemy.transform.position - playerPos;
                            outDir.y = 0f;
                        }
                        if (outDir.sqrMagnitude < 0.001f)
                        {
                            outDir = Vector3.forward;
                        }

                        enemy.TakeDamageWithColor(
                            finalDamage,
                            outDir.normalized,
                            5.5f,
                            true,
                            MaterialPalette.HolyGoldColor
                        );
                    }
                }
            }

            GameEvents.RaisePlaySfx(SfxType.Lightning, 1f);
            GameEvents.RaiseCameraFovPunch(-1.2f, 0.16f);
            GameEvents.RaiseCameraShake(0.22f, 0.16f);
        }

        private void FireCursedFlame(WeaponLevelStats wStats, PlayerStats pStats)
        {
            Vector3 playerPos = _player.transform.position;
            Vector3 startPos = playerPos + Vector3.up * 1.25f;
            float tickDamage = wStats.Damage * pStats.DamageMultiplier;
            int vialCount = wStats.Count;

            List<EnemyController> candidates = WaveDirector.Instance != null
                ? WaveDirector.Instance.FindEnemiesInRadius(playerPos, 10.5f)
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

                GameObject go = new GameObject("CursedFlameVial");
                if (_combatContainer != null)
                {
                    go.transform.SetParent(_combatContainer, false);
                }
                go.transform.position = startPos;

                ProceduralMeshFactory.CreateFlameVialVisual(go.transform);

                Projectile proj = go.AddComponent<Projectile>();
                proj.InitFlameVial(
                    startPos,
                    targetPos,
                    0.48f,
                    tickDamage,
                    wStats.AreaOrRange,
                    wStats.SpeedOrDuration
                );
                _activeProjectiles.Add(proj);
            }
        }

        private void RebuildSoulOrbs(int level)
        {
            ClearSoulOrbVisuals();

            WeaponLevelStats stats = WeaponData.GetStats(WeaponType.SoulOrbs, level);
            Vector3 center = _player != null ? (_player.transform.position + Vector3.up * 1.0f) : Vector3.up;
            float angleStep = 360f / Mathf.Max(1, stats.Count);

            for (int i = 0; i < stats.Count; i++)
            {
                GameObject orb = ProceduralMeshFactory.CreateSoulOrbVisual(_orbsContainer);
                if (orb != null)
                {
                    orb.name = "SoulOrb_" + i;
                    float rad = (_orbOrbitAngleDeg + i * angleStep) * Mathf.Deg2Rad;
                    orb.transform.position = new Vector3(
                        center.x + Mathf.Cos(rad) * stats.AreaOrRange,
                        center.y,
                        center.z + Mathf.Sin(rad) * stats.AreaOrRange
                    );
                    Projectile.AttachGothicTrailAndLight(
                        orb.transform,
                        MaterialPalette.SoulCyanColor,
                        MaterialPalette.AbyssVioletColor,
                        0.25f,
                        0.36f,
                        Vector3.zero,
                        4.2f,
                        1.9f
                    );
                    _orbVisuals.Add(orb.transform);
                }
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
            if (_orbVisuals.Count != wStats.Count)
            {
                RebuildSoulOrbs(level);
            }

            float hasteFactor = 1f / Mathf.Lerp(1f, pStats.CooldownMultiplier, 0.5f);
            _orbOrbitAngleDeg += wStats.SpeedOrDuration * hasteFactor * dt;
            if (_orbOrbitAngleDeg >= 360f)
            {
                _orbOrbitAngleDeg -= 360f;
            }

            Vector3 center = _player.transform.position + Vector3.up * 1.0f;
            float orbitRadius = wStats.AreaOrRange;
            float damage = wStats.Damage * pStats.DamageMultiplier;
            float hitCd = wStats.Cooldown;
            float now = Time.time;
            float angleStep = 360f / Mathf.Max(1, _orbVisuals.Count);

            for (int i = 0; i < _orbVisuals.Count; i++)
            {
                Transform orb = _orbVisuals[i];
                if (orb == null)
                {
                    continue;
                }

                float rad = (_orbOrbitAngleDeg + i * angleStep) * Mathf.Deg2Rad;
                float bobY = Mathf.Sin(now * 4.5f + i * 1.1f) * 0.12f;
                Vector3 orbPos = new Vector3(
                    center.x + Mathf.Cos(rad) * orbitRadius,
                    center.y + bobY,
                    center.z + Mathf.Sin(rad) * orbitRadius
                );

                orb.position = orbPos;
                orb.Rotate(0f, 200f * dt, 0f, Space.World);

                if (WaveDirector.Instance == null)
                {
                    continue;
                }

                List<EnemyController> touched = WaveDirector.Instance.FindEnemiesInRadius(orbPos, OrbHitRadius);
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

                    Vector3 pushDir = enemy.transform.position - _player.transform.position;
                    pushDir.y = 0f;
                    if (pushDir.sqrMagnitude < 0.001f)
                    {
                        float dx = enemy.transform.position.x - orbPos.x;
                        float dz = enemy.transform.position.z - orbPos.z;
                        pushDir = new Vector3(dx, 0f, dz);
                    }
                    if (pushDir.sqrMagnitude < 0.001f)
                    {
                        pushDir = Vector3.forward;
                    }

                    enemy.TakeDamageWithColor(
                        damage,
                        pushDir.normalized,
                        4.2f,
                        true,
                        MaterialPalette.SoulCyanColor
                    );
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
    }
}
