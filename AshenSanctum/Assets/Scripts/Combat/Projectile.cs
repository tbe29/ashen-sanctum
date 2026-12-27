using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    public class Projectile : MonoBehaviour
    {
        private enum ProjectileMode
        {
            Straight,
            ScytheBoomerang,
            FlameVial
        }

        public bool IsEnemyProjectile => _isEnemyProjectile;

        private ProjectileMode _mode;
        private Vector3 _direction;
        private float _speed;
        private float _damage;
        private float _radius;
        private float _lifetime;
        private float _elapsed;
        private int _pierceRemaining;
        private bool _isEnemyProjectile;
        private float _homingStrength;
        private Color _hitColor;
        private bool _useCustomHitColor;

        // Abyssal Bolts Lv 5 (Void Barrage) split-on-hit fields
        private bool _splitOnHit;
        private bool _hasSplit;
        private float _splitDamage;
        private int _splitCount;
        private Color _splitColor;

        // Scythe Boomerang fields
        private float _maxDistance;
        private float _traveledDistance;
        private bool _returnToPlayer;
        private bool _isReturning;
        private bool _isEvolvedVortex;
        private float _vortexWaveTimer;
        private float _vortexHitVfxCooldown;
        private Transform _playerTransform;

        // Flame Vial fields
        private Vector3 _startPos;
        private Vector3 _targetPos;
        private float _flightDuration;
        private float _poolDamagePerTick;
        private float _poolRadius;
        private float _poolDuration;
        private bool _isEvolvedCaldera;

        // Tracking
        private readonly HashSet<EnemyController> _hitEnemies = new HashSet<EnemyController>();
        private EnemyController _homingTarget;
        private TrailRenderer _trailRenderer;
        private bool _fxAttached;

        private static Material _sharedTrailMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticTrailCache()
        {
            _sharedTrailMaterial = null;
        }

        public static Material GetSharedTrailMaterial()
        {
            if (_sharedTrailMaterial == null)
            {
                MaterialPalette.Initialize();
                _sharedTrailMaterial = MaterialPalette.CreateTransparentSolidMaterial(Color.white, true);
                _sharedTrailMaterial.name = "Shared_GothicRibbonTrail_Additive";
                _sharedTrailMaterial.renderQueue = 3005;
            }
            return _sharedTrailMaterial;
        }

        public static TrailRenderer AttachGothicTrailAndLight(
            Transform parent,
            Color primaryColor,
            Color tailColor,
            float trailTime,
            float startWidth,
            Vector3 localTrailOffset,
            float lightRange = 4.2f,
            float lightIntensity = 1.9f)
        {
            if (parent == null)
            {
                return null;
            }

            GameObject trailGo = new GameObject("RibbonTrail");
            trailGo.transform.SetParent(parent, false);
            trailGo.transform.localPosition = localTrailOffset;

            TrailRenderer trail = trailGo.AddComponent<TrailRenderer>();
            trail.sharedMaterial = GetSharedTrailMaterial();
            trail.time = Mathf.Clamp(trailTime, 0.10f, 0.45f);
            trail.minVertexDistance = 0.06f;
            trail.numCornerVertices = 2;
            trail.numCapVertices = 2;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.alignment = LineAlignment.View;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, startWidth, 1f, 0f);

            Color coreCol = Color.Lerp(primaryColor, Color.white, 0.36f);
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(coreCol, 0f),
                    new GradientColorKey(primaryColor, 0.42f),
                    new GradientColorKey(tailColor, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0.92f, 0f),
                    new GradientAlphaKey(0.65f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            trail.colorGradient = gradient;
            trail.Clear();

            if (lightIntensity > 0.01f && lightRange > 0.1f)
            {
                GameObject lightGo = new GameObject("ProjectileGlowLight");
                lightGo.transform.SetParent(parent, false);
                lightGo.transform.localPosition = Vector3.zero;

                Light glowLight = lightGo.AddComponent<Light>();
                glowLight.type = LightType.Point;
                glowLight.color = primaryColor;
                glowLight.range = lightRange;
                glowLight.intensity = lightIntensity;
                glowLight.shadows = LightShadows.None;
                glowLight.renderMode = LightRenderMode.Auto;
            }

            return trail;
        }

        public void EnableSplitOnHit(float splitDamage, int splitCount, Color splitColor)
        {
            _splitOnHit = true;
            _hasSplit = false;
            _splitDamage = Mathf.Max(1f, splitDamage);
            _splitCount = Mathf.Clamp(splitCount, 1, 4);
            _splitColor = splitColor.a > 0.01f ? splitColor : MaterialPalette.AbyssVioletColor;
        }

        public void IgnoreEnemy(EnemyController enemy)
        {
            if (enemy != null)
            {
                _hitEnemies.Add(enemy);
            }
        }

        public void InitStraight(
            Vector3 dir,
            float speed,
            float damage,
            float radius,
            float lifetime,
            int pierce,
            bool isEnemyProjectile,
            float homingStrength = 0f,
            Color hitColor = default(Color))
        {
            _mode = ProjectileMode.Straight;
            dir.y = 0f;
            _direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
            _speed = speed;
            _damage = damage;
            _radius = radius;
            _lifetime = lifetime;
            _elapsed = 0f;
            _pierceRemaining = Mathf.Max(1, pierce);
            _isEnemyProjectile = isEnemyProjectile;
            _homingStrength = homingStrength;

            _splitOnHit = false;
            _hasSplit = false;
            _splitDamage = 0f;
            _splitCount = 0;

            _useCustomHitColor = hitColor.a > 0.01f;
            _hitColor = hitColor;

            _hitEnemies.Clear();
            _homingTarget = null;

            transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);

            if (!_fxAttached)
            {
                _fxAttached = true;
                if (!_isEnemyProjectile)
                {
                    Color primary = _useCustomHitColor ? _hitColor : MaterialPalette.AbyssVioletColor;
                    _trailRenderer = AttachGothicTrailAndLight(
                        transform,
                        primary,
                        MaterialPalette.SoulCyanColor,
                        0.20f,
                        0.38f,
                        Vector3.zero,
                        4.2f,
                        1.9f
                    );
                }
                else
                {
                    _trailRenderer = AttachGothicTrailAndLight(
                        transform,
                        MaterialPalette.BloodGlowColor,
                        MaterialPalette.CrimsonCloakColor,
                        0.15f,
                        0.24f,
                        Vector3.zero,
                        0f,
                        0f
                    );
                }
            }
            else if (_trailRenderer != null)
            {
                _trailRenderer.Clear();
            }
        }

        public void InitScytheBoomerang(
            Vector3 dir,
            float speed,
            float damage,
            float radius,
            float maxDistance,
            bool returnToPlayer,
            Transform playerTransform,
            bool isEvolvedVortex = false)
        {
            _mode = ProjectileMode.ScytheBoomerang;
            dir.y = 0f;
            _direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
            _speed = speed;
            _damage = damage;
            _radius = radius;
            _maxDistance = maxDistance;
            _traveledDistance = 0f;
            _returnToPlayer = returnToPlayer;
            _isReturning = false;
            _isEvolvedVortex = isEvolvedVortex;
            _vortexWaveTimer = 0.14f;
            _vortexHitVfxCooldown = 0f;
            _playerTransform = playerTransform;
            _isEnemyProjectile = false;
            _elapsed = 0f;
            _lifetime = isEvolvedVortex ? 4.2f : 3.6f;

            _splitOnHit = false;
            _hasSplit = false;
            _useCustomHitColor = isEvolvedVortex;
            _hitColor = MaterialPalette.BloodGlowColor;
            _hitEnemies.Clear();

            transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);

            if (!_fxAttached)
            {
                _fxAttached = true;
                _trailRenderer = AttachGothicTrailAndLight(
                    transform,
                    MaterialPalette.BloodGlowColor,
                    isEvolvedVortex ? MaterialPalette.HolyGoldColor : MaterialPalette.CrimsonCloakColor,
                    isEvolvedVortex ? 0.30f : 0.23f,
                    isEvolvedVortex ? 0.56f : 0.38f,
                    new Vector3(0.14f, 0f, 0f),
                    isEvolvedVortex ? 5.6f : 4.2f,
                    isEvolvedVortex ? 2.4f : 1.9f
                );
            }
            else if (_trailRenderer != null)
            {
                _trailRenderer.Clear();
            }
        }

        public void InitFlameVial(
            Vector3 startPos,
            Vector3 targetPos,
            float flightDuration,
            float poolDamagePerTick,
            float poolRadius,
            float poolDuration,
            bool isEvolvedCaldera = false)
        {
            _mode = ProjectileMode.FlameVial;
            _startPos = startPos;
            _targetPos = new Vector3(targetPos.x, 0.05f, targetPos.z);
            _flightDuration = Mathf.Max(0.15f, flightDuration);
            _poolDamagePerTick = poolDamagePerTick;
            _poolRadius = poolRadius;
            _poolDuration = poolDuration;
            _isEvolvedCaldera = isEvolvedCaldera;
            _isEnemyProjectile = false;
            _splitOnHit = false;
            _hasSplit = false;
            _elapsed = 0f;
            _lifetime = _flightDuration + 0.25f;

            transform.position = _startPos;

            if (!_fxAttached)
            {
                _fxAttached = true;
                _trailRenderer = AttachGothicTrailAndLight(
                    transform,
                    isEvolvedCaldera ? MaterialPalette.HolyGoldColor : MaterialPalette.BrimstoneOrangeColor,
                    MaterialPalette.BloodGlowColor,
                    isEvolvedCaldera ? 0.30f : 0.24f,
                    isEvolvedCaldera ? 0.50f : 0.38f,
                    Vector3.zero,
                    isEvolvedCaldera ? 5.2f : 4.2f,
                    isEvolvedCaldera ? 2.4f : 1.9f
                );
            }
            else if (_trailRenderer != null)
            {
                _trailRenderer.Clear();
            }
        }

        private void OnDestroy()
        {
            if (WeaponSystem.Instance != null)
            {
                WeaponSystem.Instance.UnregisterProjectile(this);
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                return;
            }

            float dt = Time.deltaTime;
            _elapsed += dt;

            switch (_mode)
            {
                case ProjectileMode.Straight:
                    UpdateStraight(dt);
                    break;
                case ProjectileMode.ScytheBoomerang:
                    UpdateScytheBoomerang(dt);
                    break;
                case ProjectileMode.FlameVial:
                    UpdateFlameVial(dt);
                    break;
            }
        }

        private void UpdateStraight(float dt)
        {
            if (_elapsed >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (!_isEnemyProjectile && _homingStrength > 0f)
            {
                SteerTowardNearestUnhitEnemy(dt);
            }

            Vector3 nextPos = transform.position + _direction * (_speed * dt);
            nextPos.y = transform.position.y;
            transform.position = nextPos;

            float outBounds = GothicArenaBuilder.ArenaHalfSize + (_isEnemyProjectile ? 0.5f : 4.0f);
            if (Mathf.Abs(nextPos.x) > outBounds || Mathf.Abs(nextPos.z) > outBounds)
            {
                Destroy(gameObject);
                return;
            }

            if (_isEnemyProjectile)
            {
                if (GothicArenaBuilder.Instance != null
                    && GothicArenaBuilder.Instance.IsInsideObstacle(nextPos, _radius * 0.45f))
                {
                    GameEvents.RaiseSpawnVfx(VfxType.HitSpark, nextPos, Quaternion.identity, 0.7f);
                    Destroy(gameObject);
                    return;
                }

                CheckPlayerHit();
            }
            else
            {
                CheckEnemyHitsStraight();
            }
        }

        private void SteerTowardNearestUnhitEnemy(float dt)
        {
            if (_homingTarget == null || _homingTarget.IsDead || _hitEnemies.Contains(_homingTarget))
            {
                _homingTarget = FindNearestUnhitEnemy(20f);
            }

            if (_homingTarget == null)
            {
                return;
            }

            Vector3 toTarget = _homingTarget.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                Vector3 desiredDir = toTarget.normalized;
                _direction = Vector3.RotateTowards(_direction, desiredDir, _homingStrength * dt, 0f).normalized;
                transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);
            }
        }

        private EnemyController FindNearestUnhitEnemy(float maxRange)
        {
            if (WaveDirector.Instance == null)
            {
                return null;
            }

            IReadOnlyList<EnemyController> enemies = WaveDirector.Instance.ActiveEnemies;
            EnemyController best = null;
            float bestSqr = maxRange * maxRange;
            Vector3 pos = transform.position;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController enemy = enemies[i];
                if (enemy == null || enemy.IsDead || _hitEnemies.Contains(enemy))
                {
                    continue;
                }

                float dx = enemy.transform.position.x - pos.x;
                float dz = enemy.transform.position.z - pos.z;
                float sqr = dx * dx + dz * dz;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = enemy;
                }
            }

            return best;
        }

        private void CheckPlayerHit()
        {
            PlayerController player = PlayerController.Instance;
            if (player == null || player.IsDead)
            {
                return;
            }

            float dx = player.transform.position.x - transform.position.x;
            float dz = player.transform.position.z - transform.position.z;
            float hitRadius = _radius + player.CollisionRadius;

            if (dx * dx + dz * dz <= hitRadius * hitRadius)
            {
                player.ReceiveHit(_damage, _direction);
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        private void CheckEnemyHitsStraight()
        {
            if (WaveDirector.Instance == null)
            {
                return;
            }

            Vector3 pos = transform.position;
            List<EnemyController> candidates = WaveDirector.Instance.FindEnemiesInRadius(pos, _radius);

            for (int i = 0; i < candidates.Count; i++)
            {
                EnemyController enemy = candidates[i];
                if (enemy == null || enemy.IsDead || _hitEnemies.Contains(enemy))
                {
                    continue;
                }

                _hitEnemies.Add(enemy);

                Vector3 impactPos = Vector3.Lerp(pos, enemy.transform.position + Vector3.up * 0.95f, 0.65f);
                GameEvents.RaiseSpawnVfx(
                    VfxType.AbyssalImpact,
                    impactPos,
                    Quaternion.LookRotation(_direction, Vector3.up),
                    _splitOnHit ? 1.15f : 1.0f
                );

                if (_useCustomHitColor)
                {
                    enemy.TakeDamageWithColor(_damage, _direction, 3.6f, true, _hitColor);
                }
                else
                {
                    enemy.TakeDamage(_damage, _direction, 3.6f, true);
                }
                NotifyPlayerDamageDealt(_damage);

                if (_splitOnHit && !_hasSplit)
                {
                    _hasSplit = true;
                    if (WeaponSystem.Instance != null)
                    {
                        WeaponSystem.Instance.SpawnSplitVoidShards(
                            impactPos,
                            _direction,
                            _splitDamage,
                            _splitCount,
                            _splitColor,
                            enemy
                        );
                    }
                }

                _pierceRemaining--;
                if (_pierceRemaining <= 0)
                {
                    gameObject.SetActive(false);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        private void UpdateScytheBoomerang(float dt)
        {
            if (_elapsed >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            float spinRate = _isEvolvedVortex ? 1180f : 840f;
            transform.Rotate(0f, spinRate * dt, 0f, Space.World);

            if (_isEvolvedVortex)
            {
                if (_vortexHitVfxCooldown > 0f)
                {
                    _vortexHitVfxCooldown -= dt;
                }

                _vortexWaveTimer -= dt;
                if (_vortexWaveTimer <= 0f)
                {
                    _vortexWaveTimer = 0.24f;
                    GameEvents.RaiseSpawnVfx(
                        VfxType.BloodSlash,
                        transform.position,
                        Quaternion.LookRotation(_direction, Vector3.up),
                        0.95f
                    );
                }
            }

            if (!_isReturning)
            {
                float progress = _maxDistance > 0.01f ? Mathf.Clamp01(_traveledDistance / _maxDistance) : 1f;
                float speedFactor = _returnToPlayer ? Mathf.Lerp(1.08f, 0.42f, progress * progress) : 1.0f;
                float step = _speed * speedFactor * dt;

                Vector3 pos = transform.position + _direction * step;
                pos.y = 1.0f;
                transform.position = pos;
                _traveledDistance += step;

                CheckEnemyHitsScythe(_direction, _isEvolvedVortex ? 6.2f : 5.2f);

                if (_traveledDistance >= _maxDistance)
                {
                    if (_returnToPlayer && _playerTransform != null)
                    {
                        _isReturning = true;
                        _hitEnemies.Clear();

                        if (_isEvolvedVortex)
                        {
                            GameEvents.RaiseSpawnVfx(
                                VfxType.BloodSlash,
                                transform.position,
                                Quaternion.LookRotation(-_direction, Vector3.up),
                                1.30f
                            );
                        }
                    }
                    else
                    {
                        Destroy(gameObject);
                        return;
                    }
                }
            }
            else
            {
                if (_playerTransform == null)
                {
                    Destroy(gameObject);
                    return;
                }

                Vector3 targetPos = new Vector3(_playerTransform.position.x, 1.0f, _playerTransform.position.z);
                Vector3 toPlayer = targetPos - transform.position;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;

                if (dist <= 0.95f)
                {
                    Destroy(gameObject);
                    return;
                }

                Vector3 returnDir = toPlayer / dist;
                float returnStep = _speed * 1.25f * dt;
                transform.position += returnDir * Mathf.Min(returnStep, dist);

                CheckEnemyHitsScythe(returnDir, _isEvolvedVortex ? 4.2f : 3.4f);
            }
        }

        private void CheckEnemyHitsScythe(Vector3 knockDir, float knockForce)
        {
            if (WaveDirector.Instance == null)
            {
                return;
            }

            Vector3 pos = transform.position;
            List<EnemyController> candidates = WaveDirector.Instance.FindEnemiesInRadius(pos, _radius);

            for (int i = 0; i < candidates.Count; i++)
            {
                EnemyController enemy = candidates[i];
                if (enemy == null || enemy.IsDead || _hitEnemies.Contains(enemy))
                {
                    continue;
                }

                _hitEnemies.Add(enemy);

                if (_isEvolvedVortex)
                {
                    enemy.TakeDamageWithColor(_damage, knockDir, knockForce, true, MaterialPalette.BloodGlowColor);
                    if (_vortexHitVfxCooldown <= 0f)
                    {
                        _vortexHitVfxCooldown = 0.14f;
                        GameEvents.RaiseSpawnVfx(
                            VfxType.BloodSlash,
                            enemy.transform.position + Vector3.up * 0.9f,
                            Quaternion.LookRotation(knockDir.sqrMagnitude > 0.001f ? knockDir : Vector3.forward, Vector3.up),
                            1.10f
                        );
                    }
                }
                else
                {
                    enemy.TakeDamage(_damage, knockDir, knockForce, true);
                }

                NotifyPlayerDamageDealt(_damage);
            }
        }

        private void UpdateFlameVial(float dt)
        {
            float t = Mathf.Clamp01(_elapsed / _flightDuration);
            Vector3 pos = Vector3.Lerp(_startPos, _targetPos, t);
            float arcHeight = (_isEvolvedCaldera ? 4.2f : 3.6f) * 4f * t * (1f - t);
            pos.y += arcHeight;

            transform.position = pos;
            transform.Rotate(380f * dt, 220f * dt, 140f * dt, Space.Self);

            if (t >= 1f)
            {
                Vector3 landPos = new Vector3(_targetPos.x, 0f, _targetPos.z);
                if (GothicArenaBuilder.Instance != null)
                {
                    landPos = GothicArenaBuilder.Instance.ClampToArena(landPos, 0.5f);
                    landPos.y = 0f;
                }

                if (WeaponSystem.Instance != null)
                {
                    WeaponSystem.Instance.SpawnHazardZone(
                        landPos,
                        _poolRadius,
                        _poolDamagePerTick,
                        0.40f,
                        _poolDuration,
                        _isEvolvedCaldera
                    );
                }

                float explosionScale = _isEvolvedCaldera
                    ? Mathf.Clamp(_poolRadius / 2.2f, 1.2f, 1.85f)
                    : Mathf.Clamp(_poolRadius / 2.4f, 0.95f, 1.45f);
                GameEvents.RaiseSpawnVfx(
                    VfxType.FlameExplosion,
                    landPos + Vector3.up * 0.15f,
                    Quaternion.identity,
                    explosionScale
                );
                GameEvents.RaiseCameraShake(_isEvolvedCaldera ? 0.24f : 0.16f, _isEvolvedCaldera ? 0.18f : 0.14f);
                GameEvents.RaisePlaySfx(SfxType.FirePool, _isEvolvedCaldera ? 1.05f : 0.9f);
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        private static void NotifyPlayerDamageDealt(float damage)
        {
            if (damage > 0f && PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerController.Instance.Stats.NotifyDamageDealt(damage);
            }
        }
    }
}
