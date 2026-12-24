using System.Collections.Generic;
using UnityEngine;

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

        // Scythe Boomerang fields
        private float _maxDistance;
        private float _traveledDistance;
        private bool _returnToPlayer;
        private bool _isReturning;
        private Transform _playerTransform;

        // Flame Vial fields
        private Vector3 _startPos;
        private Vector3 _targetPos;
        private float _flightDuration;
        private float _poolDamagePerTick;
        private float _poolRadius;
        private float _poolDuration;

        // Tracking
        private readonly HashSet<EnemyController> _hitEnemies = new HashSet<EnemyController>();
        private EnemyController _homingTarget;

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

            _useCustomHitColor = hitColor.a > 0.01f;
            _hitColor = hitColor;

            _hitEnemies.Clear();
            _homingTarget = null;

            transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);
        }

        public void InitScytheBoomerang(
            Vector3 dir,
            float speed,
            float damage,
            float radius,
            float maxDistance,
            bool returnToPlayer,
            Transform playerTransform)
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
            _playerTransform = playerTransform;
            _isEnemyProjectile = false;
            _elapsed = 0f;
            _lifetime = 3.6f;

            _useCustomHitColor = false;
            _hitEnemies.Clear();

            transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);
        }

        public void InitFlameVial(
            Vector3 startPos,
            Vector3 targetPos,
            float flightDuration,
            float poolDamagePerTick,
            float poolRadius,
            float poolDuration)
        {
            _mode = ProjectileMode.FlameVial;
            _startPos = startPos;
            _targetPos = new Vector3(targetPos.x, 0.05f, targetPos.z);
            _flightDuration = Mathf.Max(0.15f, flightDuration);
            _poolDamagePerTick = poolDamagePerTick;
            _poolRadius = poolRadius;
            _poolDuration = poolDuration;
            _isEnemyProjectile = false;
            _elapsed = 0f;
            _lifetime = _flightDuration + 0.25f;

            transform.position = _startPos;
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

            IReadOnlyList<EnemyController> enemies = WaveDirector.Instance.ActiveEnemies;
            Vector3 pos = transform.position;

            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (i >= enemies.Count)
                {
                    continue;
                }

                EnemyController enemy = enemies[i];
                if (enemy == null || enemy.IsDead || _hitEnemies.Contains(enemy))
                {
                    continue;
                }

                float dx = enemy.transform.position.x - pos.x;
                float dz = enemy.transform.position.z - pos.z;
                float hitRadius = _radius + enemy.CollisionRadius;

                if (dx * dx + dz * dz <= hitRadius * hitRadius)
                {
                    _hitEnemies.Add(enemy);
                    bool isCrit = _damage >= 38f;
                    if (_useCustomHitColor)
                    {
                        enemy.TakeDamageWithColor(_damage, _direction, 3.6f, isCrit, _hitColor);
                    }
                    else
                    {
                        enemy.TakeDamage(_damage, _direction, 3.6f, isCrit);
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
        }

        private void UpdateScytheBoomerang(float dt)
        {
            if (_elapsed >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            transform.Rotate(0f, 840f * dt, 0f, Space.World);

            if (!_isReturning)
            {
                float progress = _maxDistance > 0.01f ? Mathf.Clamp01(_traveledDistance / _maxDistance) : 1f;
                float speedFactor = _returnToPlayer ? Mathf.Lerp(1.08f, 0.42f, progress * progress) : 1.0f;
                float step = _speed * speedFactor * dt;

                Vector3 pos = transform.position + _direction * step;
                pos.y = 1.0f;
                transform.position = pos;
                _traveledDistance += step;

                CheckEnemyHitsScythe(_direction, 5.2f);

                if (_traveledDistance >= _maxDistance)
                {
                    if (_returnToPlayer && _playerTransform != null)
                    {
                        _isReturning = true;
                        _hitEnemies.Clear();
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

                CheckEnemyHitsScythe(returnDir, 3.4f);
            }
        }

        private void CheckEnemyHitsScythe(Vector3 knockDir, float knockForce)
        {
            if (WaveDirector.Instance == null)
            {
                return;
            }

            IReadOnlyList<EnemyController> enemies = WaveDirector.Instance.ActiveEnemies;
            Vector3 pos = transform.position;

            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (i >= enemies.Count)
                {
                    continue;
                }

                EnemyController enemy = enemies[i];
                if (enemy == null || enemy.IsDead || _hitEnemies.Contains(enemy))
                {
                    continue;
                }

                float dx = enemy.transform.position.x - pos.x;
                float dz = enemy.transform.position.z - pos.z;
                float hitRadius = _radius + enemy.CollisionRadius;

                if (dx * dx + dz * dz <= hitRadius * hitRadius)
                {
                    _hitEnemies.Add(enemy);
                    bool isCrit = _damage >= 46f;
                    enemy.TakeDamage(_damage, knockDir, knockForce, isCrit);
                }
            }
        }

        private void UpdateFlameVial(float dt)
        {
            float t = Mathf.Clamp01(_elapsed / _flightDuration);
            Vector3 pos = Vector3.Lerp(_startPos, _targetPos, t);
            float arcHeight = 3.6f * 4f * t * (1f - t);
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
                        _poolDuration
                    );
                }

                GameEvents.RaisePlaySfx(SfxType.FirePool, 0.9f);
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }
    }
}
