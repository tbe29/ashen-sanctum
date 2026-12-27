using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    public class HazardZone : MonoBehaviour
    {
        private const float BaseLightIntensity = 2.1f;
        private const float BaseLightRange = 5.5f;

        private float _radius;
        private float _damagePerTick;
        private float _tickInterval;
        private float _duration;
        private float _elapsed;
        private float _tickTimer;
        private float _flickerSeed;
        private Vector3 _baseScale;
        private Light _poolLight;
        private ParticleSystem _emberSystem;

        public void Initialize(float radius, float damagePerTick, float tickInterval, float duration)
        {
            MaterialPalette.Initialize();

            _radius = Mathf.Max(0.5f, radius);
            _damagePerTick = Mathf.Max(1f, damagePerTick);
            _tickInterval = Mathf.Max(0.1f, tickInterval);
            _duration = Mathf.Max(0.5f, duration);
            _elapsed = 0f;
            _tickTimer = 0.06f; // Quick initial splash tick on impact
            _flickerSeed = Random.Range(0f, 97f);
            _baseScale = Vector3.one;

            BuildFlameLightAndEmbers();
        }

        private void BuildFlameLightAndEmbers()
        {
            GameObject lightGo = new GameObject("CursedPoolLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            _poolLight = lightGo.AddComponent<Light>();
            _poolLight.type = LightType.Point;
            _poolLight.color = Color.Lerp(MaterialPalette.BrimstoneOrangeColor, MaterialPalette.BloodGlowColor, 0.25f);
            _poolLight.range = Mathf.Max(BaseLightRange, _radius * 1.85f);
            _poolLight.intensity = BaseLightIntensity;
            _poolLight.shadows = LightShadows.None;
            _poolLight.renderMode = LightRenderMode.Auto;

            GameObject emberGo = new GameObject("CursedPoolEmbers");
            emberGo.transform.SetParent(transform, false);
            emberGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            emberGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            _emberSystem = emberGo.AddComponent<ParticleSystem>();
            _emberSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _emberSystem.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 42;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.48f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.35f, 3.10f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                MaterialPalette.BrimstoneOrangeColor,
                MaterialPalette.HolyGoldColor
            );
            main.gravityModifier = -0.18f;

            ParticleSystem.EmissionModule emission = _emberSystem.emission;
            emission.enabled = true;
            emission.rateOverTime = 14f;

            ParticleSystem.ShapeModule shape = _emberSystem.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = _radius * 0.84f;

            ParticleSystem.ColorOverLifetimeModule colLife = _emberSystem.colorOverLifetime;
            colLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(MaterialPalette.HolyGoldColor, 0f),
                    new GradientColorKey(MaterialPalette.BrimstoneOrangeColor, 0.45f),
                    new GradientColorKey(MaterialPalette.BloodGlowColor, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.75f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colLife.color = grad;

            ParticleSystem.SizeOverLifetimeModule sizeLife = _emberSystem.sizeOverLifetime;
            sizeLife.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve();
            sizeCurve.AddKey(0f, 1.0f);
            sizeCurve.AddKey(0.6f, 0.68f);
            sizeCurve.AddKey(1f, 0.05f);
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            ParticleSystemRenderer psr = _emberSystem.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = MaterialPalette.ParticleAdditive;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            _emberSystem.Play();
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

            if (_poolLight != null)
            {
                float noise = Mathf.PerlinNoise(_elapsed * 9.5f, _flickerSeed) - 0.5f;
                float flicker = BaseLightIntensity + Mathf.Sin(_elapsed * 14f) * 0.28f + noise * 0.55f;
                _poolLight.intensity = Mathf.Max(0f, flicker * fadeFactor);
                float hueShift = 0.22f + 0.16f * (noise + 0.5f);
                _poolLight.color = Color.Lerp(MaterialPalette.BrimstoneOrangeColor, MaterialPalette.BloodGlowColor, hueShift);
            }

            if (remaining < 0.35f && _emberSystem != null && _emberSystem.isEmitting)
            {
                _emberSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            _tickTimer -= dt;
            if (_tickTimer <= 0f)
            {
                _tickTimer += _tickInterval;
                ApplyBurnTick();
            }
        }

        private void ApplyBurnTick()
        {
            if (_emberSystem != null && (_duration - _elapsed) >= 0.35f)
            {
                _emberSystem.Emit(7);
            }

            if (WaveDirector.Instance == null)
            {
                return;
            }

            Vector3 center = transform.position;
            List<EnemyController> victims = WaveDirector.Instance.FindEnemiesInRadius(center, _radius);

            for (int i = 0; i < victims.Count; i++)
            {
                EnemyController enemy = victims[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                float dx = enemy.transform.position.x - center.x;
                float dz = enemy.transform.position.z - center.z;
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
                    true,
                    MaterialPalette.BrimstoneOrangeColor
                );
            }
        }
    }
}
