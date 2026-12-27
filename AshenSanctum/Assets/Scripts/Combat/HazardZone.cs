using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    public class HazardZone : MonoBehaviour
    {
        private enum HazardMode
        {
            CursedFlame,
            FrostMire
        }

        private const float BaseLightIntensity = 2.1f;
        private const float BaseLightRange = 5.5f;

        private HazardMode _mode;
        private float _radius;
        private float _damagePerTick;
        private float _tickInterval;
        private float _duration;
        private float _elapsed;
        private float _tickTimer;
        private float _flickerSeed;
        private int _tickCount;
        private Vector3 _baseScale;
        private Light _poolLight;
        private ParticleSystem _emberSystem;

        // Cursed Flame evolution state
        private bool _isEvolvedCaldera;

        // Frost Mire state
        private float _slowFactor;
        private bool _freezesOnPulse;

        public void Initialize(
            float radius,
            float damagePerTick,
            float tickInterval,
            float duration,
            bool isEvolvedCaldera = false)
        {
            MaterialPalette.Initialize();

            _mode = HazardMode.CursedFlame;
            _radius = Mathf.Max(0.5f, radius);
            _damagePerTick = Mathf.Max(1f, damagePerTick);
            _tickInterval = Mathf.Max(0.1f, tickInterval);
            _duration = Mathf.Max(0.5f, duration);
            _isEvolvedCaldera = isEvolvedCaldera;
            _slowFactor = 0f;
            _freezesOnPulse = false;

            _elapsed = 0f;
            _tickTimer = 0.06f; // Quick initial splash tick on impact
            _tickCount = 0;
            _flickerSeed = Random.Range(0f, 97f);
            _baseScale = Vector3.one;

            BuildFlameLightAndEmbers();
        }

        public void InitializeFrostMire(
            float radius,
            float damagePerTick,
            float tickInterval,
            float duration,
            float slowFactor,
            bool freezesOnPulse)
        {
            MaterialPalette.Initialize();

            _mode = HazardMode.FrostMire;
            _radius = Mathf.Max(0.5f, radius);
            _damagePerTick = Mathf.Max(1f, damagePerTick);
            _tickInterval = Mathf.Max(0.1f, tickInterval);
            _duration = Mathf.Max(0.5f, duration);
            _isEvolvedCaldera = false;
            _slowFactor = Mathf.Clamp(slowFactor, 0.1f, 0.85f);
            _freezesOnPulse = freezesOnPulse;

            _elapsed = 0f;
            _tickTimer = 0.05f; // Immediate chill bite on drop
            _tickCount = 0;
            _flickerSeed = Random.Range(0f, 97f);
            _baseScale = Vector3.one;

            BuildFrostLightAndCrystals();
        }

        private void BuildFlameLightAndEmbers()
        {
            GameObject lightGo = new GameObject("CursedPoolLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            _poolLight = lightGo.AddComponent<Light>();
            _poolLight.type = LightType.Point;
            _poolLight.color = Color.Lerp(MaterialPalette.BrimstoneOrangeColor, MaterialPalette.BloodGlowColor, 0.25f);
            _poolLight.range = Mathf.Max(BaseLightRange, _radius * (_isEvolvedCaldera ? 2.15f : 1.85f));
            _poolLight.intensity = _isEvolvedCaldera ? (BaseLightIntensity * 1.38f) : BaseLightIntensity;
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
            main.maxParticles = _isEvolvedCaldera ? 64 : 42;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.48f, _isEvolvedCaldera ? 1.15f : 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.35f, _isEvolvedCaldera ? 4.20f : 3.10f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, _isEvolvedCaldera ? 0.32f : 0.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                MaterialPalette.BrimstoneOrangeColor,
                MaterialPalette.HolyGoldColor
            );
            main.gravityModifier = -0.18f;

            ParticleSystem.EmissionModule emission = _emberSystem.emission;
            emission.enabled = true;
            emission.rateOverTime = _isEvolvedCaldera ? 24f : 14f;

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

        private void BuildFrostLightAndCrystals()
        {
            GameObject lightGo = new GameObject("FrostMireLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.95f, 0f);

            _poolLight = lightGo.AddComponent<Light>();
            _poolLight.type = LightType.Point;
            _poolLight.color = MaterialPalette.FrostIceColor;
            _poolLight.range = Mathf.Max(BaseLightRange, _radius * (_freezesOnPulse ? 2.15f : 1.85f));
            _poolLight.intensity = _freezesOnPulse ? 2.75f : 2.15f;
            _poolLight.shadows = LightShadows.None;
            _poolLight.renderMode = LightRenderMode.Auto;

            GameObject frostGo = new GameObject("FrostMireCrystals");
            frostGo.transform.SetParent(transform, false);
            frostGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            frostGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            _emberSystem = frostGo.AddComponent<ParticleSystem>();
            _emberSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            Color iceWhite = new Color(0.86f, 0.97f, 1.00f, 1f);
            Color deepGlacier = new Color(0.20f, 0.62f, 0.98f, 1f);

            ParticleSystem.MainModule main = _emberSystem.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = _freezesOnPulse ? 60 : 40;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.25f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, _freezesOnPulse ? 2.10f : 1.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, _freezesOnPulse ? 0.28f : 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(MaterialPalette.FrostIceColor, iceWhite);
            main.gravityModifier = -0.06f;

            ParticleSystem.EmissionModule emission = _emberSystem.emission;
            emission.enabled = true;
            emission.rateOverTime = _freezesOnPulse ? 22f : 13f;

            ParticleSystem.ShapeModule shape = _emberSystem.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = _radius * 0.88f;

            ParticleSystem.ColorOverLifetimeModule colLife = _emberSystem.colorOverLifetime;
            colLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(iceWhite, 0f),
                    new GradientColorKey(MaterialPalette.FrostIceColor, 0.48f),
                    new GradientColorKey(deepGlacier, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0.92f, 0f),
                    new GradientAlphaKey(0.72f, 0.60f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colLife.color = grad;

            ParticleSystem.SizeOverLifetimeModule sizeLife = _emberSystem.sizeOverLifetime;
            sizeLife.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve();
            sizeCurve.AddKey(0f, 0.85f);
            sizeCurve.AddKey(0.55f, 0.72f);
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

            float pulseFreq = _mode == HazardMode.FrostMire ? 4.8f : (_isEvolvedCaldera ? 9.5f : 7.5f);
            float pulseAmp = _mode == HazardMode.FrostMire ? 0.035f : (_isEvolvedCaldera ? 0.065f : 0.045f);
            float pulse = 1f + Mathf.Sin(_elapsed * pulseFreq) * pulseAmp;
            float remaining = _duration - _elapsed;
            float fadeFactor = remaining < 0.4f ? Mathf.Clamp01(remaining / 0.4f) : 1f;
            transform.localScale = _baseScale * (pulse * fadeFactor);

            float spinSpeed = _mode == HazardMode.FrostMire ? -16f : (_isEvolvedCaldera ? 34f : 22f);
            transform.Rotate(0f, spinSpeed * dt, 0f, Space.World);

            if (_poolLight != null)
            {
                if (_mode == HazardMode.FrostMire)
                {
                    float shimmer = Mathf.Sin(_elapsed * 6.5f + _flickerSeed) * 0.45f;
                    float baseInt = _freezesOnPulse ? 2.75f : 2.15f;
                    _poolLight.intensity = Mathf.Max(0f, (baseInt + shimmer) * fadeFactor);
                    float hueMix = 0.5f + 0.5f * Mathf.Sin(_elapsed * 4.2f);
                    _poolLight.color = Color.Lerp(
                        MaterialPalette.FrostIceColor,
                        new Color(0.75f, 0.96f, 1.00f, 1f),
                        hueMix * 0.42f
                    );
                }
                else
                {
                    float noise = Mathf.PerlinNoise(_elapsed * 9.5f, _flickerSeed) - 0.5f;
                    float baseInt = _isEvolvedCaldera ? (BaseLightIntensity * 1.38f) : BaseLightIntensity;
                    float flicker = baseInt + Mathf.Sin(_elapsed * 14f) * 0.28f + noise * 0.55f;
                    _poolLight.intensity = Mathf.Max(0f, flicker * fadeFactor);
                    float hueShift = 0.22f + 0.16f * (noise + 0.5f);
                    _poolLight.color = Color.Lerp(MaterialPalette.BrimstoneOrangeColor, MaterialPalette.BloodGlowColor, hueShift);
                }
            }

            if (remaining < 0.35f && _emberSystem != null && _emberSystem.isEmitting)
            {
                _emberSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            _tickTimer -= dt;
            if (_tickTimer <= 0f)
            {
                _tickTimer += _tickInterval;
                if (_mode == HazardMode.FrostMire)
                {
                    ApplyFrostTick();
                }
                else
                {
                    ApplyBurnTick();
                }
            }
        }

        private void ApplyBurnTick()
        {
            _tickCount++;

            bool isCalderaEruption = _isEvolvedCaldera && (_tickCount % 3 == 0);
            Vector3 center = transform.position;

            if (_emberSystem != null && (_duration - _elapsed) >= 0.35f)
            {
                _emberSystem.Emit(isCalderaEruption ? 16 : 7);
            }

            if (isCalderaEruption)
            {
                float burstScale = Mathf.Clamp(_radius / 2.4f, 1.1f, 1.75f);
                GameEvents.RaiseSpawnVfx(
                    VfxType.FlameExplosion,
                    center + Vector3.up * 0.18f,
                    Quaternion.identity,
                    burstScale
                );
                GameEvents.RaisePlaySfx(SfxType.FirePool, 0.78f);
                GameEvents.RaiseCameraShake(0.16f, 0.12f);

                if (VFXManager.Instance != null)
                {
                    VFXManager.Instance.SpawnDynamicLightFlash(
                        center + Vector3.up * 1.15f,
                        MaterialPalette.HolyGoldColor,
                        4.4f,
                        _radius * 2.5f,
                        0.28f
                    );
                }
            }

            if (WaveDirector.Instance == null)
            {
                return;
            }

            float tickDamage = isCalderaEruption ? (_damagePerTick * 1.5f) : _damagePerTick;
            float knockForce = isCalderaEruption ? 2.8f : 0.75f;
            Color textColor = isCalderaEruption
                ? MaterialPalette.HolyGoldColor
                : MaterialPalette.BrimstoneOrangeColor;

            List<EnemyController> victims = WaveDirector.Instance.FindEnemiesInRadius(center, _radius);
            for (int i = 0; i < victims.Count; i++)
            {
                EnemyController enemy = victims[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                Vector3 pushDir = ComputeRadialDir(center, enemy.transform.position);
                enemy.TakeDamageWithColor(
                    tickDamage,
                    pushDir,
                    knockForce,
                    true,
                    textColor
                );
                NotifyPlayerDamageDealt(tickDamage);
            }
        }

        private void ApplyFrostTick()
        {
            _tickCount++;

            bool triggerFreezePulse = _freezesOnPulse && (_tickCount % 2 == 0);
            Vector3 center = transform.position;

            if (_emberSystem != null && (_duration - _elapsed) >= 0.35f)
            {
                _emberSystem.Emit(triggerFreezePulse ? 14 : 6);
            }

            if (triggerFreezePulse)
            {
                float novaScale = Mathf.Clamp(_radius / 2.9f, 1.0f, 1.8f);
                GameEvents.RaiseSpawnVfx(
                    VfxType.FrostNova,
                    center + Vector3.up * 0.15f,
                    Quaternion.identity,
                    novaScale
                );
                GameEvents.RaiseCameraShake(0.11f, 0.10f);

                if (VFXManager.Instance != null)
                {
                    VFXManager.Instance.SpawnDynamicLightFlash(
                        center + Vector3.up * 1.0f,
                        MaterialPalette.FrostIceColor,
                        3.6f,
                        _radius * 2.3f,
                        0.26f
                    );
                }
            }

            if (WaveDirector.Instance == null)
            {
                return;
            }

            float tickDamage = triggerFreezePulse ? (_damagePerTick * 1.35f) : _damagePerTick;
            float slowDuration = _tickInterval + 0.55f;
            float knockForce = triggerFreezePulse ? 2.1f : 0.35f;

            List<EnemyController> victims = WaveDirector.Instance.FindEnemiesInRadius(center, _radius);
            for (int i = 0; i < victims.Count; i++)
            {
                EnemyController enemy = victims[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                enemy.ApplySlow(_slowFactor, slowDuration);
                if (triggerFreezePulse)
                {
                    enemy.ApplyFreeze(0.85f);
                }

                Vector3 pushDir = ComputeRadialDir(center, enemy.transform.position);
                enemy.TakeDamageWithColor(
                    tickDamage,
                    pushDir,
                    knockForce,
                    true,
                    MaterialPalette.FrostIceColor
                );
                NotifyPlayerDamageDealt(tickDamage);
            }
        }

        private static Vector3 ComputeRadialDir(Vector3 center, Vector3 targetPos)
        {
            float dx = targetPos.x - center.x;
            float dz = targetPos.z - center.z;
            Vector3 pushDir = new Vector3(dx, 0f, dz);
            if (pushDir.sqrMagnitude > 0.001f)
            {
                pushDir.Normalize();
                return pushDir;
            }
            return Vector3.forward;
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
