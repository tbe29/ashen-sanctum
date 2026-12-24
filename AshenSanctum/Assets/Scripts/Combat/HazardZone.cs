using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class HazardZone : MonoBehaviour
    {
        private float _radius;
        private float _damagePerTick;
        private float _tickInterval;
        private float _duration;
        private float _elapsed;
        private float _tickTimer;
        private Vector3 _baseScale;

        public void Initialize(float radius, float damagePerTick, float tickInterval, float duration)
        {
            _radius = Mathf.Max(0.5f, radius);
            _damagePerTick = Mathf.Max(1f, damagePerTick);
            _tickInterval = Mathf.Max(0.1f, tickInterval);
            _duration = Mathf.Max(0.5f, duration);
            _elapsed = 0f;
            _tickTimer = 0.06f; // Quick initial splash tick on impact
            _baseScale = Vector3.one;
        }

        private void OnDestroy()
        {
            if (WeaponSystem.Instance != null)
            {
                WeaponSystem.Instance.UnregisterHazardZone(this);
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

            if (_elapsed >= _duration)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            float pulse = 1f + Mathf.Sin(_elapsed * 7.5f) * 0.045f;
            float remaining = _duration - _elapsed;
            float fadeFactor = remaining < 0.4f ? Mathf.Clamp01(remaining / 0.4f) : 1f;
            transform.localScale = _baseScale * (pulse * fadeFactor);
            transform.Rotate(0f, 22f * dt, 0f, Space.World);

            _tickTimer -= dt;
            if (_tickTimer <= 0f)
            {
                _tickTimer += _tickInterval;
                ApplyBurnTick();
            }
        }

        private void ApplyBurnTick()
        {
            if (WaveDirector.Instance == null)
            {
                return;
            }

            IReadOnlyList<EnemyController> enemies = WaveDirector.Instance.ActiveEnemies;
            Vector3 center = transform.position;

            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (i >= enemies.Count)
                {
                    continue;
                }

                EnemyController enemy = enemies[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                float dx = enemy.transform.position.x - center.x;
                float dz = enemy.transform.position.z - center.z;
                float hitRadius = _radius + enemy.CollisionRadius;

                if (dx * dx + dz * dz <= hitRadius * hitRadius)
                {
                    Vector3 pushDir = new Vector3(dx, 0f, dz);
                    if (pushDir.sqrMagnitude > 0.001f)
                    {
                        pushDir.Normalize();
                    }
                    else
                    {
                        pushDir = Vector3.forward;
                    }

                    enemy.TakeDamageWithColor(
                        _damagePerTick,
                        pushDir,
                        0.75f,
                        false,
                        MaterialPalette.BrimstoneOrangeColor
                    );
                }
            }
        }
    }
}
