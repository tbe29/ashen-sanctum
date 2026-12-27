using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    /// <summary>
    /// Procedurally constructs the 56m x 56m Ashen Sanctum ruined Gothic Cathedral Courtyard,
    /// registers the 8 strategic arena obstacles, manages arena clamping/spawn sampling,
    /// roaring HDR fire braziers, camera-anchored escalating weather (Cinder Storm -> Crimson Blood Rain -> Blood Tempest),
    /// sky-shattering Cathedral Storm Lightning shadow sweeps, and Blood Eclipse atmosphere shifts.
    /// </summary>
    public class GothicArenaBuilder : MonoBehaviour
    {
        public static GothicArenaBuilder Instance { get; private set; }

        public const float ArenaHalfSize = 28f;
        public const float PlayableHalfSize = 26.8f;

        private const float BaseMoonPitch = 48f;
        private const float BaseMoonYaw = -32f;
        private const float LightningTotalDuration = 0.72f;

        private readonly List<ArenaObstacle> _obstacles = new List<ArenaObstacle>(8);
        public IReadOnlyList<ArenaObstacle> Obstacles => _obstacles;

        private Transform _arenaRoot;
        private Transform _weatherAnchorRoot;
        private Light _moonLight;
        private Light _roseWindowLight;
        private Light _altarArchLight;

        private readonly List<Light> _brazierLights = new List<Light>(4);
        private readonly List<Transform> _brazierFlameRoots = new List<Transform>(4);
        private readonly List<ParticleSystem> _brazierParticles = new List<ParticleSystem>(4);

        private ParticleSystem _ambientAshSystem;
        private ParticleSystem _bloodRainSystem;
        private ParticleSystem _rainSplashSystem;
        private ParticleSystem _emberVortexSystem;
        private Transform _sanctumRuneDecalTransform;
        private Camera _cachedMainCamera;

        private float _targetEclipse;
        private float _currentEclipse;
        private bool _arenaBuilt;

        // Escalating Wave Weather State (Waves 1..5)
        private int _currentWave = 1;
        private float _currentAshRate = 38f;
        private float _targetAshRate = 38f;
        private float _currentRainRate;
        private float _targetRainRate;
        private float _currentSplashRate;
        private float _targetSplashRate;
        private float _currentVortexRate;
        private float _targetVortexRate;

        // Multi-Flicker Storm Lightning Envelope State
        private bool _lightningActive;
        private float _lightningElapsed;
        private float _lightningPeakIntensity;
        private float _currentLightningFlash;
        private Color _lightningTint = new Color(0.84f, 0.88f, 1.00f, 1f);
        private float _lightningYawOffset;
        private float _lightningPitchOffset;
        private float _ambientStormTimer = 16f;

        // Normal Moonlight Atmosphere Colors
        private static readonly Color NormalFogColor = new Color(0.043f, 0.035f, 0.063f, 1f);      // #0B0910
        private static readonly Color NormalAmbientColor = new Color(0.157f, 0.133f, 0.208f, 1f);  // #282235
        private static readonly Color NormalMoonColor = new Color(0.557f, 0.643f, 0.847f, 1f);     // #8EA4D8
        private static readonly Color NormalBrazierColor = new Color(1.00f, 0.54f, 0.20f, 1f);
        private static readonly Color NormalRoseLightColor = new Color(0.92f, 0.14f, 0.28f, 1f);

        // Blood Eclipse Boss Atmosphere Colors
        private static readonly Color EclipseFogColor = new Color(0.185f, 0.024f, 0.056f, 1f);
        private static readonly Color EclipseAmbientColor = new Color(0.29f, 0.072f, 0.118f, 1f);
        private static readonly Color EclipseMoonColor = new Color(0.88f, 0.26f, 0.34f, 1f);
        private static readonly Color EclipseBrazierColor = new Color(1.00f, 0.24f, 0.14f, 1f);
        private static readonly Color EclipseRoseLightColor = new Color(1.00f, 0.10f, 0.22f, 1f);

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
            GameEvents.OnWaveChanged += HandleWaveChanged;
            GameEvents.OnArenaLightningFlash += HandleArenaLightningFlash;
            GameEvents.OnRunStarted += HandleRunStarted;
        }

        private void OnDisable()
        {
            GameEvents.OnWaveChanged -= HandleWaveChanged;
            GameEvents.OnArenaLightningFlash -= HandleArenaLightningFlash;
            GameEvents.OnRunStarted -= HandleRunStarted;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void BuildArena()
        {
            MaterialPalette.Initialize();

            if (_arenaBuilt && _arenaRoot != null)
            {
                Destroy(_arenaRoot.gameObject);
            }

            _obstacles.Clear();
            _brazierLights.Clear();
            _brazierFlameRoots.Clear();
            _brazierParticles.Clear();
            _roseWindowLight = null;
            _altarArchLight = null;

            GameObject rootGo = new GameObject("GothicCourtyard_Root");
            rootGo.transform.SetParent(transform, false);
            _arenaRoot = rootGo.transform;

            BuildCourtyardFloor();
            BuildCenterSanctumSigil();
            BuildCathedralNavePillars();
            BuildCourtyardBraziers();
            BuildNorthCathedralFacade();
            BuildEastWestWalls();
            BuildSouthSightlineWall();
            BuildExteriorCryptProps();
            ConfigureLightingAndFog();
            BuildEscalatingWeatherSystems();

            _arenaBuilt = true;
            ResetWeatherToWaveOne();
        }

        public bool IsInsideObstacle(Vector3 position, float entityRadius)
        {
            for (int i = 0; i < _obstacles.Count; i++)
            {
                ArenaObstacle obs = _obstacles[i];
                float minDist = obs.Radius + entityRadius;
                float dx = position.x - obs.Position.x;
                float dz = position.z - obs.Position.z;
                if ((dx * dx + dz * dz) < (minDist * minDist))
                {
                    return true;
                }
            }
            return false;
        }

        public Vector3 ClampToArena(Vector3 position, float entityRadius)
        {
            float savedY = position.y;
            float limit = Mathf.Max(1f, PlayableHalfSize - entityRadius);

            float x = Mathf.Clamp(position.x, -limit, limit);
            float z = Mathf.Clamp(position.z, -limit, limit);

            // Two passes handle corner squeeze cases cleanly
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < _obstacles.Count; i++)
                {
                    ArenaObstacle obs = _obstacles[i];
                    float minDist = obs.Radius + entityRadius;
                    float dx = x - obs.Position.x;
                    float dz = z - obs.Position.z;
                    float distSq = dx * dx + dz * dz;

                    if (distSq < minDist * minDist)
                    {
                        if (distSq < 0.000001f)
                        {
                            x = obs.Position.x + minDist;
                        }
                        else
                        {
                            float dist = Mathf.Sqrt(distSq);
                            float inv = minDist / dist;
                            x = obs.Position.x + dx * inv;
                            z = obs.Position.z + dz * inv;
                        }
                    }
                }

                x = Mathf.Clamp(x, -limit, limit);
                z = Mathf.Clamp(z, -limit, limit);
            }

            return new Vector3(x, savedY, z);
        }

        public Vector3 GetValidSpawnPosition(Vector3 aroundTarget, float minRadius, float maxRadius, float entityRadius = 0.6f)
        {
            float limit = Mathf.Max(1f, PlayableHalfSize - entityRadius);
            float safeMin = Mathf.Max(0.5f, minRadius);
            float safeMax = Mathf.Max(safeMin + 0.5f, maxRadius);

            Vector3 fallback = new Vector3(aroundTarget.x, 0f, aroundTarget.z);

            for (int attempt = 0; attempt < 24; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(safeMin, safeMax);
                Vector3 candidate = new Vector3(
                    aroundTarget.x + Mathf.Cos(angle) * dist,
                    0f,
                    aroundTarget.z + Mathf.Sin(angle) * dist);

                fallback = candidate;

                if (Mathf.Abs(candidate.x) <= limit &&
                    Mathf.Abs(candidate.z) <= limit &&
                    !IsInsideObstacle(candidate, entityRadius))
                {
                    return candidate;
                }
            }

            // Secondary sampling across the courtyard perimeter away from target
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector3 candidate = new Vector3(
                    Random.Range(-limit, limit),
                    0f,
                    Random.Range(-limit, limit));

                if (!IsInsideObstacle(candidate, entityRadius))
                {
                    float dx = candidate.x - aroundTarget.x;
                    float dz = candidate.z - aroundTarget.z;
                    if (dx * dx + dz * dz >= safeMin * safeMin * 0.5f)
                    {
                        return candidate;
                    }
                }
            }

            Vector3 clamped = ClampToArena(fallback, entityRadius);
            clamped.y = 0f;
            return clamped;
        }

        public void SetBloodEclipseIntensity(float normalized01)
        {
            _targetEclipse = Mathf.Clamp01(normalized01);
        }

        /// <summary>
        /// Triggers a sky-shattering multi-flicker Cathedral Storm Lightning Flash across the courtyard,
        /// spiking directional light up to 4.2x+ and whipping soft Gothic shadows across the wet cobblestones.
        /// </summary>
        public void TriggerStormLightning(float intensity01, Color tint)
        {
            if (!_arenaBuilt) return;

            float clampedPower = Mathf.Clamp(intensity01, 0.20f, 1.15f);

            // Coalesce simultaneous same-frame triggers (e.g. OnWaveChanged + OnArenaLightningFlash) seamlessly
            if (_lightningActive && _lightningElapsed < 0.06f)
            {
                if (clampedPower >= _lightningPeakIntensity)
                {
                    _lightningPeakIntensity = clampedPower;
                    _lightningTint = SanitizeFlashTint(tint);
                }
                return;
            }

            _lightningActive = true;
            _lightningElapsed = 0f;
            _lightningPeakIntensity = clampedPower;
            _lightningTint = SanitizeFlashTint(tint);

            float dirSign = (Random.value < 0.5f) ? -1f : 1f;
            _lightningYawOffset = dirSign * Random.Range(15f, 27f);
            _lightningPitchOffset = Random.Range(-7f, 6f);
        }

        private static Color SanitizeFlashTint(Color tint)
        {
            return new Color(
                Mathf.Clamp(Mathf.Max(0.28f, tint.r), 0.28f, 1.35f),
                Mathf.Clamp(Mathf.Max(0.18f, tint.g), 0.18f, 1.35f),
                Mathf.Clamp(Mathf.Max(0.28f, tint.b), 0.28f, 1.35f),
                1f);
        }

        private void HandleRunStarted()
        {
            ResetWeatherToWaveOne();
        }

        private void HandleWaveChanged(int waveIndex)
        {
            ApplyWaveTransition(waveIndex, false);
        }

        private void HandleArenaLightningFlash(float intensity01, Color flashColor)
        {
            TriggerStormLightning(intensity01, flashColor);
        }

        private void ResetWeatherToWaveOne()
        {
            _currentWave = 1;
            _targetEclipse = 0f;
            _currentEclipse = 0f;

            _lightningActive = false;
            _lightningElapsed = 0f;
            _lightningPeakIntensity = 0f;
            _currentLightningFlash = 0f;
            _ambientStormTimer = Random.Range(13f, 20f);

            SetWaveWeatherTargets(1);
            _currentAshRate = _targetAshRate;
            _currentRainRate = _targetRainRate;
            _currentSplashRate = _targetSplashRate;
            _currentVortexRate = _targetVortexRate;

            ApplyWeatherEmissionRates(true);
            UpdateWeatherAnchor(true);
            ApplyAtmosphere(0f, 0f);
        }

        private void ApplyWaveTransition(int waveIndex, bool fromFallbackPoll)
        {
            int clamped = Mathf.Clamp(waveIndex, 1, 5);
            if (clamped == _currentWave) return;

            _currentWave = clamped;
            if (clamped == 1)
            {
                ResetWeatherToWaveOne();
                return;
            }

            SetWaveWeatherTargets(clamped);
            _ambientStormTimer = Random.Range(13f, 20f);

            Color waveFlashTint;
            float waveFlashPower;
            switch (clamped)
            {
                case 2:
                    waveFlashPower = 0.80f;
                    waveFlashTint = new Color(0.76f, 0.85f, 1.00f, 1f);
                    break;
                case 3:
                    waveFlashPower = 0.90f;
                    waveFlashTint = new Color(0.84f, 0.70f, 1.00f, 1f);
                    break;
                case 4:
                    waveFlashPower = 0.96f;
                    waveFlashTint = new Color(1.00f, 0.50f, 0.68f, 1f);
                    break;
                default:
                    waveFlashPower = 1.05f;
                    waveFlashTint = new Color(1.00f, 0.34f, 0.44f, 1f);
                    break;
            }

            TriggerStormLightning(waveFlashPower, waveFlashTint);

            if (fromFallbackPoll)
            {
                GameEvents.RaisePlaySfx(SfxType.WaveThunder, 0.88f);
                GameEvents.RaiseCameraShake(0.24f, 0.28f);
            }
        }

        private void SetWaveWeatherTargets(int waveIndex)
        {
            switch (waveIndex)
            {
                case 1:
                    _targetAshRate = 38f;
                    _targetRainRate = 0f;
                    _targetSplashRate = 0f;
                    _targetVortexRate = 0f;
                    break;
                case 2:
                    _targetAshRate = 52f;
                    _targetRainRate = 55f;
                    _targetSplashRate = 18f;
                    _targetVortexRate = 0f;
                    break;
                case 3:
                    _targetAshRate = 68f;
                    _targetRainRate = 160f;
                    _targetSplashRate = 54f;
                    _targetVortexRate = 0f;
                    break;
                case 4:
                    _targetAshRate = 82f;
                    _targetRainRate = 280f;
                    _targetSplashRate = 86f;
                    _targetVortexRate = 22f;
                    break;
                default: // Wave 5 Boss: Apocalyptic Blood Tempest & Swirling Ember Vortex
                    _targetAshRate = 95f;
                    _targetRainRate = 420f;
                    _targetSplashRate = 120f;
                    _targetVortexRate = 72f;
                    break;
            }
        }

        private void Update()
        {
            if (!_arenaBuilt) return;

            float unscaledTime = Time.unscaledTime;
            float unscaledDt = Time.unscaledDeltaTime;

            // Ensure Title screen cleanly returns to Wave 1 state after a completed/failed run
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.CurrentState == GameState.Title && _currentWave != 1)
                {
                    ResetWeatherToWaveOne();
                }
                else if (GameManager.Instance.IsPlaying && WaveDirector.Instance != null)
                {
                    int directorWave = Mathf.Clamp(WaveDirector.Instance.CurrentWaveIndex, 1, 5);
                    if (directorWave != _currentWave)
                    {
                        ApplyWaveTransition(directorWave, true);
                    }
                }
            }

            // Ambient storm thunderbolts every 13..20s during Waves 3-5
            if (GameManager.Instance != null && GameManager.Instance.IsPlaying && _currentWave >= 3)
            {
                _ambientStormTimer -= Time.deltaTime;
                if (_ambientStormTimer <= 0f)
                {
                    _ambientStormTimer = Random.Range(13f, 20f);
                    Color ambientBoltTint = (_currentWave >= 5)
                        ? new Color(1.00f, 0.36f, 0.46f, 1f)
                        : ((_currentWave == 4)
                            ? new Color(0.98f, 0.54f, 0.74f, 1f)
                            : new Color(0.82f, 0.76f, 1.00f, 1f));
                    float ambientPower = (_currentWave >= 5) ? 0.94f : ((_currentWave == 4) ? 0.84f : 0.76f);

                    TriggerStormLightning(ambientPower, ambientBoltTint);
                    GameEvents.RaisePlaySfx(SfxType.WaveThunder, 0.72f);
                    GameEvents.RaiseCameraShake(0.18f, 0.22f);
                }
            }

            // Smooth Blood Eclipse & Storm Lightning envelope evaluation
            bool atmosphereDirty = false;
            if (!Mathf.Approximately(_currentEclipse, _targetEclipse))
            {
                _currentEclipse = Mathf.MoveTowards(_currentEclipse, _targetEclipse, unscaledDt * 0.55f);
                atmosphereDirty = true;
            }

            if (_lightningActive)
            {
                _lightningElapsed += unscaledDt;
                if (_lightningElapsed >= LightningTotalDuration)
                {
                    _lightningActive = false;
                    _currentLightningFlash = 0f;
                }
                else
                {
                    _currentLightningFlash = EvaluateLightningEnvelope(_lightningElapsed) * _lightningPeakIntensity;
                }
                atmosphereDirty = true;
            }

            if (atmosphereDirty)
            {
                ApplyAtmosphere(_currentEclipse, _currentLightningFlash);
            }

            // Anchor weather emitters directly over Camera.main / player viewport focus XZ
            UpdateWeatherAnchor(false);
            UpdateWeatherDynamics(unscaledTime, unscaledDt);

            // High-contrast roaring brazier lights (2.8 -> 3.8 turbulent Perlin flicker) & multi-tongue flames
            Color brazierColor = Color.Lerp(NormalBrazierColor, EclipseBrazierColor, _currentEclipse);
            for (int i = 0; i < _brazierLights.Count; i++)
            {
                Light l = _brazierLights[i];
                if (l != null)
                {
                    float pFast = Mathf.PerlinNoise(unscaledTime * 6.8f + i * 13.7f, 1.7f + i * 2.3f);
                    float pSlow = Mathf.PerlinNoise(unscaledTime * 2.4f + i * 7.9f, 8.9f);
                    float harmonic = 0.5f + 0.5f * Mathf.Sin(unscaledTime * 15.4f + i * 2.1f);
                    float turb01 = Mathf.Clamp01(pFast * 0.56f + pSlow * 0.28f + harmonic * 0.16f);

                    float baseFlicker = Mathf.Lerp(2.8f, 3.8f, turb01);
                    l.intensity = baseFlicker + _currentEclipse * 0.55f;
                    l.color = brazierColor;

                    // Subtle dancing light source offset makes wet stone & metal specular shimmer alive
                    float danceX = (pFast - 0.5f) * 0.18f;
                    float danceY = (turb01 - 0.5f) * 0.14f;
                    float danceZ = (pSlow - 0.5f) * 0.18f;
                    l.transform.localPosition = new Vector3(danceX, 3.20f + danceY, danceZ);
                }

                if (i < _brazierFlameRoots.Count && _brazierFlameRoots[i] != null)
                {
                    float fScaleY = 1.12f + Mathf.Sin(unscaledTime * 12.4f + i * 1.9f) * 0.22f + _currentEclipse * 0.34f;
                    float fScaleXZ = 1.08f + Mathf.Cos(unscaledTime * 9.6f + i * 2.7f) * 0.13f + _currentEclipse * 0.12f;
                    _brazierFlameRoots[i].localScale = new Vector3(fScaleXZ, fScaleY, fScaleXZ);
                    _brazierFlameRoots[i].localRotation = Quaternion.Euler(0f, unscaledTime * (46f + i * 11f), 0f);
                }
            }

            // North Cathedral Rose Window & Altar Arch crimson god-light pulse
            float waveEscalation01 = Mathf.Clamp01((_currentWave - 1) * 0.25f);
            float ritualIntensity01 = Mathf.Max(_currentEclipse, waveEscalation01 * 0.65f);
            float cathedralBreath = 0.5f + 0.5f * Mathf.Sin(unscaledTime * Mathf.Lerp(1.5f, 3.6f, ritualIntensity01));
            Color roseTint = Color.Lerp(NormalRoseLightColor, EclipseRoseLightColor, _currentEclipse);

            if (_roseWindowLight != null)
            {
                _roseWindowLight.color = Color.Lerp(roseTint, Color.white, _currentLightningFlash * 0.35f);
                _roseWindowLight.intensity = Mathf.Lerp(3.4f, 5.4f, ritualIntensity01)
                    + cathedralBreath * 0.65f
                    + _currentLightningFlash * 3.2f;
            }

            if (_altarArchLight != null)
            {
                _altarArchLight.color = roseTint;
                _altarArchLight.intensity = Mathf.Lerp(2.15f, 3.65f, ritualIntensity01)
                    + cathedralBreath * 0.45f
                    + _currentLightningFlash * 1.8f;
            }

            // Central Sanctum Rune HDR blood-gold heartbeat pulse (drives GPU Bloom!)
            if (MaterialPalette.SanctumRuneFloor != null)
            {
                float pulseSpeed = Mathf.Lerp(1.8f, 4.5f, ritualIntensity01);
                float pulse = 0.5f + 0.5f * Mathf.Sin(unscaledTime * pulseSpeed);

                Color calmHdr = new Color(1.25f + pulse * 0.35f, 0.16f + pulse * 0.08f, 0.30f, 0.62f + pulse * 0.16f);
                Color eclipseBloodGoldHdr = Color.Lerp(
                    new Color(2.05f, 0.22f, 0.38f, 0.88f),
                    new Color(2.35f, 1.18f, 0.32f, 0.96f),
                    pulse * 0.65f);

                Color runeHdr = Color.Lerp(calmHdr, eclipseBloodGoldHdr, ritualIntensity01);
                if (_currentLightningFlash > 0.005f)
                {
                    Color stormGoldHdr = new Color(2.75f, 1.65f, 0.85f, 1.0f);
                    runeHdr = Color.Lerp(runeHdr, stormGoldHdr, Mathf.Clamp01(_currentLightningFlash * 0.85f));
                }

                MaterialPalette.SetTransparentMaterialColor(MaterialPalette.SanctumRuneFloor, runeHdr, true);
            }

            if (_sanctumRuneDecalTransform != null)
            {
                float rotSpeed = Mathf.Lerp(2.4f, 11.5f, ritualIntensity01) + _currentLightningFlash * 14f;
                _sanctumRuneDecalTransform.Rotate(0f, 0f, rotSpeed * unscaledDt, Space.Self);
            }
        }

        private static float EvaluateLightningEnvelope(float elapsed)
        {
            // Double-strike lightning curve:
            // 1) Sharp initial blinding flash (0 -> 0.032s)
            // 2) Brief optical shutter dip (0.032 -> 0.110s)
            // 3) Secondary high-voltage after-flash (0.110 -> 0.160s)
            // 4) Smooth ~0.55s exponential decay back to midnight darkness (0.160 -> 0.720s)
            if (elapsed <= 0.032f)
            {
                return Mathf.Clamp01(elapsed / 0.032f);
            }
            if (elapsed <= 0.110f)
            {
                float t = (elapsed - 0.032f) / 0.078f;
                return Mathf.Lerp(1.0f, 0.20f, t);
            }
            if (elapsed <= 0.160f)
            {
                float t = (elapsed - 0.110f) / 0.050f;
                return Mathf.Lerp(0.20f, 0.88f, t);
            }

            float decayTime = elapsed - 0.160f;
            float expDecay = 0.88f * Mathf.Exp(-decayTime * 6.3f);
            float cleanZeroMask = 1f - Mathf.Clamp01(decayTime / 0.560f);
            return expDecay * cleanZeroMask;
        }

        private void ApplyAtmosphere(float eclipse, float lightningFlash)
        {
            Color baseFog = Color.Lerp(NormalFogColor, EclipseFogColor, eclipse);
            float baseFogDensity = Mathf.Lerp(0.0142f, 0.0195f, eclipse);
            Color baseAmbient = Color.Lerp(NormalAmbientColor, EclipseAmbientColor, eclipse);
            Color baseMoonCol = Color.Lerp(NormalMoonColor, EclipseMoonColor, eclipse);
            float baseMoonIntensity = Mathf.Lerp(0.98f, 1.20f, eclipse);

            float f = Mathf.Clamp01(lightningFlash);
            Color stormSkyColor = Color.Lerp(_lightningTint, Color.white, 0.42f * f);

            RenderSettings.fogColor = Color.Lerp(baseFog, Color.Lerp(baseFog, stormSkyColor, 0.52f), f * 0.68f);
            RenderSettings.fogDensity = Mathf.Lerp(baseFogDensity, baseFogDensity * 0.78f, f);

            Color flashAmbient = Color.Lerp(baseAmbient, stormSkyColor * 0.72f, 0.75f);
            RenderSettings.ambientLight = Color.Lerp(baseAmbient, flashAmbient, f * 0.84f);

            if (_moonLight != null)
            {
                _moonLight.color = Color.Lerp(baseMoonCol, stormSkyColor, Mathf.Clamp01(f * 0.92f));
                _moonLight.intensity = Mathf.Lerp(baseMoonIntensity, 4.25f, Mathf.Clamp01(lightningFlash));
                _moonLight.shadowStrength = Mathf.Lerp(0.82f, 0.93f, f);

                float strikeAzimuthFlip = (_lightningElapsed > 0.105f) ? -0.38f : 1.0f;
                float yaw = BaseMoonYaw + _lightningYawOffset * strikeAzimuthFlip * f;
                float pitch = BaseMoonPitch + _lightningPitchOffset * f;
                _moonLight.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            if (_ambientAshSystem != null)
            {
                float stormHeat = Mathf.Max(eclipse, Mathf.Clamp01((_currentWave - 1) * 0.22f));
                ParticleSystem.MainModule main = _ambientAshSystem.main;
                Color cAshDark = Color.Lerp(new Color(0.58f, 0.54f, 0.68f, 0.62f), new Color(1.00f, 0.22f, 0.26f, 0.88f), stormHeat);
                Color cEmberHot = Color.Lerp(new Color(1.00f, 0.52f, 0.18f, 0.85f), new Color(1.00f, 0.72f, 0.22f, 0.98f), stormHeat);
                main.startColor = new ParticleSystem.MinMaxGradient(cAshDark, cEmberHot);
            }
        }

        private void UpdateWeatherAnchor(bool snapImmediate)
        {
            if (_weatherAnchorRoot == null) return;

            if (_cachedMainCamera == null || !_cachedMainCamera.isActiveAndEnabled)
            {
                _cachedMainCamera = Camera.main;
            }

            Vector3 targetFocus = Vector3.zero;
            if (_cachedMainCamera != null)
            {
                Vector3 camPos = _cachedMainCamera.transform.position;
                Vector3 camFwd = _cachedMainCamera.transform.forward;
                if (camFwd.y < -0.05f)
                {
                    float hitDist = Mathf.Clamp(-camPos.y / camFwd.y, 0f, 68f);
                    Vector3 groundHit = camPos + camFwd * hitDist;
                    targetFocus = new Vector3(
                        Mathf.Clamp(groundHit.x, -ArenaHalfSize, ArenaHalfSize),
                        0f,
                        Mathf.Clamp(groundHit.z, -ArenaHalfSize, ArenaHalfSize));
                }
                else if (PlayerController.Instance != null)
                {
                    Vector3 p = PlayerController.Instance.transform.position;
                    targetFocus = new Vector3(p.x, 0f, p.z);
                }
            }
            else if (PlayerController.Instance != null)
            {
                Vector3 p = PlayerController.Instance.transform.position;
                targetFocus = new Vector3(p.x, 0f, p.z);
            }

            if (snapImmediate)
            {
                _weatherAnchorRoot.position = targetFocus;
            }
            else
            {
                float followT = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
                _weatherAnchorRoot.position = Vector3.Lerp(_weatherAnchorRoot.position, targetFocus, followT);
            }
        }

        private void UpdateWeatherDynamics(float unscaledTime, float unscaledDt)
        {
            bool ratesChanged = false;

            if (!Mathf.Approximately(_currentAshRate, _targetAshRate))
            {
                _currentAshRate = Mathf.MoveTowards(_currentAshRate, _targetAshRate, unscaledDt * 36f);
                ratesChanged = true;
            }
            if (!Mathf.Approximately(_currentRainRate, _targetRainRate))
            {
                _currentRainRate = Mathf.MoveTowards(_currentRainRate, _targetRainRate, unscaledDt * 180f);
                ratesChanged = true;
            }
            if (!Mathf.Approximately(_currentSplashRate, _targetSplashRate))
            {
                _currentSplashRate = Mathf.MoveTowards(_currentSplashRate, _targetSplashRate, unscaledDt * 75f);
                ratesChanged = true;
            }
            if (!Mathf.Approximately(_currentVortexRate, _targetVortexRate))
            {
                _currentVortexRate = Mathf.MoveTowards(_currentVortexRate, _targetVortexRate, unscaledDt * 45f);
                ratesChanged = true;
            }

            if (ratesChanged)
            {
                ApplyWeatherEmissionRates(false);
            }

            // Dynamic wind gusts across Cinder & Ash Storm (all 3 axes strictly TwoConstants curve mode)
            if (_ambientAshSystem != null)
            {
                float waveIntensity = Mathf.Clamp01((_currentWave - 1) * 0.25f);
                float gust = (Mathf.PerlinNoise(unscaledTime * 0.42f, 3.7f) - 0.5f) * 2f;
                float windBaseX = Mathf.Lerp(-2.2f, -5.4f, waveIntensity) + gust * 1.35f;
                float windBaseZ = Mathf.Lerp(-0.8f, -2.4f, waveIntensity) + gust * 0.65f;

                ParticleSystem.VelocityOverLifetimeModule vel = _ambientAshSystem.velocityOverLifetime;
                vel.x = new ParticleSystem.MinMaxCurve(windBaseX - 1.1f, windBaseX + 0.9f);
                vel.y = new ParticleSystem.MinMaxCurve(0.25f, 1.35f + waveIntensity * 0.85f);
                vel.z = new ParticleSystem.MinMaxCurve(windBaseZ - 0.85f, windBaseZ + 0.85f);

                ParticleSystem.NoiseModule noise = _ambientAshSystem.noise;
                noise.strength = Mathf.Lerp(0.75f, 1.65f, waveIntensity);
            }
        }

        private void ApplyWeatherEmissionRates(bool clearInactive)
        {
            if (_ambientAshSystem != null)
            {
                ParticleSystem.EmissionModule em = _ambientAshSystem.emission;
                em.rateOverTime = _currentAshRate;
            }

            if (_bloodRainSystem != null)
            {
                ParticleSystem.EmissionModule em = _bloodRainSystem.emission;
                em.rateOverTime = _currentRainRate;
                if (clearInactive && _currentRainRate <= 0.01f)
                {
                    _bloodRainSystem.Clear();
                }
            }

            if (_rainSplashSystem != null)
            {
                ParticleSystem.EmissionModule em = _rainSplashSystem.emission;
                em.rateOverTime = _currentSplashRate;
                if (clearInactive && _currentSplashRate <= 0.01f)
                {
                    _rainSplashSystem.Clear();
                }
            }

            if (_emberVortexSystem != null)
            {
                ParticleSystem.EmissionModule em = _emberVortexSystem.emission;
                em.rateOverTime = _currentVortexRate;
                if (clearInactive && _currentVortexRate <= 0.01f)
                {
                    _emberVortexSystem.Clear();
                }
            }
        }

        // =====================================================================
        // ARCHITECTURAL BUILDERS
        // =====================================================================

        private void BuildCourtyardFloor()
        {
            Transform floorGroup = CreateGroup("FloorGroup");

            // Main playable 56m x 56m weathered cobblestone courtyard strictly at y = 0 (receives crisp directional shadows!)
            GameObject cobblestones = ProceduralMeshFactory.CreatePart(
                "CourtyardCobblestones",
                PrimitiveType.Quad,
                floorGroup,
                Vector3.zero,
                new Vector3(90f, 0f, 0f),
                new Vector3(ArenaHalfSize * 2f, ArenaHalfSize * 2f, 1f),
                MaterialPalette.CrackedFloorStone,
                false);
            EnableFloorShadowReceiving(cobblestones);

            // Outer dark earth & crypt apron extending past walls so camera never reveals void
            GameObject outerGround = ProceduralMeshFactory.CreatePart(
                "OuterCryptGround",
                PrimitiveType.Quad,
                floorGroup,
                new Vector3(0f, -0.06f, 0f),
                new Vector3(90f, 0f, 0f),
                new Vector3(110f, 110f, 1f),
                MaterialPalette.OuterEarth,
                false);
            EnableFloorShadowReceiving(outerGround);

            // Recessed obsidian stone cross-walkways guiding eye from Center to the 4 Braziers
            GameObject walkNS = ProceduralMeshFactory.CreatePart(
                "WalkwayNS",
                PrimitiveType.Cube,
                floorGroup,
                new Vector3(0f, -0.045f, 0f),
                Vector3.zero,
                new Vector3(3.8f, 0.10f, 52f),
                MaterialPalette.ObsidianStone,
                false);
            EnableFloorShadowReceiving(walkNS);

            GameObject walkEW = ProceduralMeshFactory.CreatePart(
                "WalkwayEW",
                PrimitiveType.Cube,
                floorGroup,
                new Vector3(0f, -0.046f, 0f),
                Vector3.zero,
                new Vector3(52f, 0.10f, 3.8f),
                MaterialPalette.ObsidianStone,
                false);
            EnableFloorShadowReceiving(walkEW);

            // Subtle granite edge trim strips framing the walkways
            float[] stripOffsets = new float[] { -1.96f, 1.96f };
            for (int i = 0; i < stripOffsets.Length; i++)
            {
                GameObject trimNS = ProceduralMeshFactory.CreatePart(
                    "WalkwayTrimNS_" + i,
                    PrimitiveType.Cube,
                    floorGroup,
                    new Vector3(stripOffsets[i], -0.040f, 0f),
                    Vector3.zero,
                    new Vector3(0.12f, 0.10f, 52f),
                    MaterialPalette.WeatheredGranite,
                    false);
                EnableFloorShadowReceiving(trimNS);

                GameObject trimEW = ProceduralMeshFactory.CreatePart(
                    "WalkwayTrimEW_" + i,
                    PrimitiveType.Cube,
                    floorGroup,
                    new Vector3(0f, -0.041f, stripOffsets[i]),
                    Vector3.zero,
                    new Vector3(52f, 0.10f, 0.12f),
                    MaterialPalette.WeatheredGranite,
                    false);
                EnableFloorShadowReceiving(trimEW);
            }
        }

        private void BuildCenterSanctumSigil()
        {
            Transform sanctumGroup = CreateGroup("CenterSanctumSigil");

            // Concentric sculpted obsidian + antique-gold inlaid stone rings
            GameObject outerRing = ProceduralMeshFactory.CreateMeshPart(
                "OuterStoneRing",
                ProceduralMeshFactory.CreateRingMesh(4.85f, 5.45f, 40),
                sanctumGroup,
                new Vector3(0f, 0.012f, 0f),
                Vector3.zero,
                Vector3.one,
                MaterialPalette.ObsidianStone,
                false);
            EnableFloorShadowReceiving(outerRing);

            GameObject goldRing = ProceduralMeshFactory.CreateMeshPart(
                "GoldInlayRing",
                ProceduralMeshFactory.CreateRingMesh(4.72f, 4.86f, 40),
                sanctumGroup,
                new Vector3(0f, 0.016f, 0f),
                Vector3.zero,
                Vector3.one,
                MaterialPalette.AntiqueGold,
                false);
            EnableFloorShadowReceiving(goldRing);

            // Glowing procedural HDR Blood Eclipse rune floor decal
            GameObject runeDecal = ProceduralMeshFactory.CreateGroundDecal(
                "BloodEclipseRuneDecal",
                sanctumGroup,
                9.5f,
                0.020f,
                MaterialPalette.SanctumRuneFloor);
            _sanctumRuneDecalTransform = runeDecal.transform;
        }

        private void BuildCathedralNavePillars()
        {
            Transform pillarsGroup = CreateGroup("CathedralNavePillars");

            Vector3[] positions = new Vector3[]
            {
                new Vector3(-10.5f, 0f,  10.5f),
                new Vector3( 10.5f, 0f,  10.5f),
                new Vector3(-10.5f, 0f, -10.5f),
                new Vector3( 10.5f, 0f, -10.5f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                Vector3 pos = positions[i];
                _obstacles.Add(new ArenaObstacle(pos, 1.35f, "CathedralPillar_" + i));

                Transform pRoot = CreateGroup("Pillar_" + i, pillarsGroup);
                pRoot.localPosition = pos;

                // Ground ambient contact shadow anchoring each massive column
                ProceduralMeshFactory.CreateGroundDecal("PillarBaseShadow", pRoot, 3.85f, 0.014f, MaterialPalette.ShadowDecal);

                // Stepped obsidian plinth base
                ProceduralMeshFactory.CreatePart("PlinthLower", PrimitiveType.Cube, pRoot, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(2.45f, 0.50f, 2.45f), MaterialPalette.ObsidianStone);
                ProceduralMeshFactory.CreatePart("PlinthUpper", PrimitiveType.Cube, pRoot, new Vector3(0f, 0.72f, 0f), Vector3.zero, new Vector3(2.00f, 0.48f, 2.00f), MaterialPalette.WeatheredGranite);

                // Tall ribbed Gothic column (slightly varied ruined height)
                float shaftH = (i < 2) ? 8.2f : 6.4f; // South pillars slightly shorter for crystal-clear camera framing
                ProceduralMeshFactory.CreatePart("CoreShaft", PrimitiveType.Cylinder, pRoot, new Vector3(0f, 0.96f + shaftH * 0.5f, 0f), Vector3.zero, new Vector3(1.52f, shaftH * 0.5f, 1.52f), MaterialPalette.WeatheredGranite);

                // 4 protruding gothic colonnette ribs
                Vector3[] ribOffsets = new Vector3[]
                {
                    new Vector3( 0.74f, 0f, 0f),
                    new Vector3(-0.74f, 0f, 0f),
                    new Vector3(0f, 0f,  0.74f),
                    new Vector3(0f, 0f, -0.74f)
                };
                for (int r = 0; r < ribOffsets.Length; r++)
                {
                    ProceduralMeshFactory.CreatePart(
                        "Rib_" + r,
                        PrimitiveType.Cylinder,
                        pRoot,
                        new Vector3(ribOffsets[r].x, 0.96f + shaftH * 0.5f, ribOffsets[r].z),
                        Vector3.zero,
                        new Vector3(0.36f, shaftH * 0.5f, 0.36f),
                        MaterialPalette.ObsidianStone);
                }

                // Mid-shaft iron band & antique gold trim collar
                ProceduralMeshFactory.CreatePart("IronBandMid", PrimitiveType.Cylinder, pRoot, new Vector3(0f, 3.6f, 0f), Vector3.zero, new Vector3(1.88f, 0.14f, 1.88f), MaterialPalette.AgedIron);
                ProceduralMeshFactory.CreatePart("GoldRingMid", PrimitiveType.Cylinder, pRoot, new Vector3(0f, 3.85f, 0f), Vector3.zero, new Vector3(1.76f, 0.06f, 1.76f), MaterialPalette.AntiqueGold);

                // Flared Gothic capital + broken ruined arch springer
                float topY = 0.96f + shaftH;
                ProceduralMeshFactory.CreateMeshPart("Capital", ProceduralMeshFactory.GetConeMesh(0.86f, 1.32f, 0.95f, 8), pRoot, new Vector3(0f, topY + 0.42f, 0f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);
                ProceduralMeshFactory.CreatePart("RuinedCapStone", PrimitiveType.Cube, pRoot, new Vector3(0f, topY + 1.04f, 0f), new Vector3(0f, i * 25f, 0f), new Vector3(2.35f, 0.36f, 2.35f), MaterialPalette.ObsidianStone);

                // Pointed broken spire fragment on top
                ProceduralMeshFactory.CreateMeshPart("BrokenSpire", ProceduralMeshFactory.GetConeMesh(0.45f, 0.08f, 1.5f, 5), pRoot, new Vector3(0.45f * (i % 2 == 0 ? 1 : -1), topY + 1.85f, 0.25f), new Vector3(8f, i * 40f, -6f), Vector3.one, MaterialPalette.WeatheredGranite);

                // Hanging iron wall sconce facing courtyard center with HDR glowing brimstone ember
                Vector3 toCenter = new Vector3(-pos.x, 0f, -pos.z).normalized;
                Vector3 sconcePos = toCenter * 1.15f + new Vector3(0f, 3.4f, 0f);
                ProceduralMeshFactory.CreatePart("SconceBracket", PrimitiveType.Cube, pRoot, sconcePos, Vector3.zero, new Vector3(0.32f, 0.16f, 0.32f), MaterialPalette.AgedIron);
                ProceduralMeshFactory.CreateMeshPart("SconceLantern", ProceduralMeshFactory.CreateCrystalMesh(0.18f, 0.42f, 6), pRoot, sconcePos + new Vector3(0f, 0.28f, 0f), Vector3.zero, Vector3.one, MaterialPalette.BrimstoneOrangeGlow, false);
            }
        }

        private void BuildCourtyardBraziers()
        {
            Transform braziersGroup = CreateGroup("CourtyardBraziers");

            Vector3[] positions = new Vector3[]
            {
                new Vector3(-18.0f, 0f,   0.0f),
                new Vector3( 18.0f, 0f,   0.0f),
                new Vector3(  0.0f, 0f,  18.0f),
                new Vector3(  0.0f, 0f, -18.0f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                Vector3 pos = positions[i];
                _obstacles.Add(new ArenaObstacle(pos, 1.15f, "FireBrazier_" + i));

                Transform bRoot = CreateGroup("Brazier_" + i, braziersGroup);
                bRoot.localPosition = pos;

                // Ground contact shadow + warm HDR firelight floor pool decal
                ProceduralMeshFactory.CreateGroundDecal("BrazierPlinthShadow", bRoot, 3.1f, 0.014f, MaterialPalette.ShadowDecal);
                ProceduralMeshFactory.CreateGroundDecal("BrazierFireGlowPool", bRoot, 5.8f, 0.018f, MaterialPalette.FlamePoolCoreMat);

                // Carved octagonal stone pedestal
                ProceduralMeshFactory.CreateMeshPart("PedestalBase", ProceduralMeshFactory.GetConeMesh(1.18f, 0.96f, 0.55f, 8), bRoot, new Vector3(0f, 0.275f, 0f), Vector3.zero, Vector3.one, MaterialPalette.ObsidianStone);
                ProceduralMeshFactory.CreateMeshPart("PedestalStem", ProceduralMeshFactory.GetConeMesh(0.76f, 0.62f, 0.82f, 8), bRoot, new Vector3(0f, 0.92f, 0f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);

                // Wrought-iron flanged fire bowl
                ProceduralMeshFactory.CreateMeshPart("IronBowl", ProceduralMeshFactory.GetConeMesh(0.58f, 1.12f, 0.64f, 8), bRoot, new Vector3(0f, 1.56f, 0f), Vector3.zero, Vector3.one, MaterialPalette.AgedIron);
                ProceduralMeshFactory.CreateMeshPart("BowlGoldRim", ProceduralMeshFactory.CreateDoubleSidedRingMesh(0.96f, 1.16f, 16), bRoot, new Vector3(0f, 1.88f, 0f), Vector3.zero, Vector3.one, MaterialPalette.AntiqueGold);

                // 4 iron claw spikes around bowl rim
                for (int c = 0; c < 4; c++)
                {
                    float a = c * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                    ProceduralMeshFactory.CreateMeshPart(
                        "BowlClaw_" + c,
                        ProceduralMeshFactory.GetConeMesh(0.11f, 0.015f, 0.56f, 4),
                        bRoot,
                        new Vector3(Mathf.Cos(a) * 1.07f, 2.04f, Mathf.Sin(a) * 1.07f),
                        new Vector3(Mathf.Sin(a) * 18f, 0f, -Mathf.Cos(a) * 18f),
                        Vector3.one,
                        MaterialPalette.AgedIron);
                }

                // Supercharged HDR glowing ember coal mound
                ProceduralMeshFactory.CreatePart("GlowingCoals", PrimitiveType.Sphere, bRoot, new Vector3(0f, 1.84f, 0f), Vector3.zero, new Vector3(1.62f, 0.48f, 1.62f), MaterialPalette.BrimstoneOrangeGlow, false);

                // 3x Richer Roaring 7-Tongue 3D Procedural Flame Crown (HDR Bloom Ready!)
                Transform flameRoot = CreateGroup("FlameRoot", bRoot);
                flameRoot.localPosition = new Vector3(0f, 1.92f, 0f);
                _brazierFlameRoots.Add(flameRoot);

                ProceduralMeshFactory.CreateMeshPart("CenterMainFlame", ProceduralMeshFactory.GetConeMesh(0.54f, 0.02f, 1.92f, 7), flameRoot, new Vector3(0f, 0.88f, 0f), Vector3.zero, Vector3.one, MaterialPalette.HolyGoldGlow, false);
                ProceduralMeshFactory.CreateMeshPart("InnerCoreFlame", ProceduralMeshFactory.GetConeMesh(0.34f, 0.02f, 1.24f, 6), flameRoot, new Vector3(0f, 0.54f, 0f), new Vector3(0f, 25f, 0f), Vector3.one, MaterialPalette.HolyGoldGlow, false);
                ProceduralMeshFactory.CreateMeshPart("BrimstoneTongueA", ProceduralMeshFactory.GetConeMesh(0.38f, 0.02f, 1.48f, 6), flameRoot, new Vector3(0.27f, 0.62f, 0.16f), new Vector3(11f, 0f, -15f), Vector3.one, MaterialPalette.BrimstoneOrangeGlow, false);
                ProceduralMeshFactory.CreateMeshPart("BrimstoneTongueB", ProceduralMeshFactory.GetConeMesh(0.36f, 0.02f, 1.42f, 6), flameRoot, new Vector3(-0.26f, 0.58f, 0.18f), new Vector3(10f, 0f, 15f), Vector3.one, MaterialPalette.BrimstoneOrangeGlow, false);
                ProceduralMeshFactory.CreateMeshPart("BrimstoneTongueC", ProceduralMeshFactory.GetConeMesh(0.34f, 0.02f, 1.34f, 5), flameRoot, new Vector3(0.04f, 0.54f, -0.28f), new Vector3(-15f, 0f, -4f), Vector3.one, MaterialPalette.BrimstoneOrangeGlow, false);
                ProceduralMeshFactory.CreateMeshPart("CrimsonLickA", ProceduralMeshFactory.GetConeMesh(0.30f, 0.015f, 1.18f, 5), flameRoot, new Vector3(-0.24f, 0.48f, -0.20f), new Vector3(-13f, 0f, 14f), Vector3.one, MaterialPalette.BloodGlow, false);
                ProceduralMeshFactory.CreateMeshPart("CrimsonLickB", ProceduralMeshFactory.GetConeMesh(0.28f, 0.015f, 1.14f, 5), flameRoot, new Vector3(0.25f, 0.46f, -0.19f), new Vector3(-12f, 0f, -14f), Vector3.one, MaterialPalette.BloodGlow, false);

                // High-contrast per-pixel dynamic flickering PointLight (range = 15.5f, 2.8 -> 3.8 Perlin flicker)
                GameObject lightObj = new GameObject("BrazierLight_" + i);
                lightObj.transform.SetParent(bRoot, false);
                lightObj.transform.localPosition = new Vector3(0f, 3.20f, 0f);
                Light pt = lightObj.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.renderMode = LightRenderMode.ForcePixel;
                pt.color = NormalBrazierColor;
                pt.range = 15.5f;
                pt.intensity = 3.3f;
                pt.shadows = LightShadows.None;
                _brazierLights.Add(pt);

                // Dense rising roaring flame & spark fountain (45 particles/sec each)
                ParticleSystem firePs = CreateBrazierParticleSystem(bRoot, new Vector3(0f, 2.02f, 0f));
                _brazierParticles.Add(firePs);
            }
        }

        private void BuildNorthCathedralFacade()
        {
            Transform northGroup = CreateGroup("NorthCathedralFacade");

            // Base retaining wall along z = +28
            ProceduralMeshFactory.CreatePart("NorthWallBase", PrimitiveType.Cube, northGroup, new Vector3(0f, 2.2f, ArenaHalfSize + 0.8f), Vector3.zero, new Vector3(ArenaHalfSize * 2f + 2f, 4.4f, 1.8f), MaterialPalette.WallStone);

            // Raised ruined altar platform in front of central archway (recessed behind PlayableHalfSize)
            ProceduralMeshFactory.CreatePart("AltarStep", PrimitiveType.Cube, northGroup, new Vector3(0f, 0.35f, ArenaHalfSize - 0.15f), Vector3.zero, new Vector3(11.5f, 0.70f, 1.7f), MaterialPalette.ObsidianStone);

            // 3 Grand Gothic Pointed Arches spanning the North Façade
            Mesh centerArchMesh = ProceduralMeshFactory.CreateGothicArchMesh(11.0f, 12.2f, 2.0f);
            Mesh sideArchMesh = ProceduralMeshFactory.CreateGothicArchMesh(8.2f, 9.4f, 1.8f);

            ProceduralMeshFactory.CreateMeshPart("CenterCathedralArch", centerArchMesh, northGroup, new Vector3(0f, 0f, ArenaHalfSize + 0.6f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);
            ProceduralMeshFactory.CreateMeshPart("WestCathedralArch", sideArchMesh, northGroup, new Vector3(-13.5f, 0f, ArenaHalfSize + 0.6f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);
            ProceduralMeshFactory.CreateMeshPart("EastCathedralArch", sideArchMesh, northGroup, new Vector3(13.5f, 0f, ArenaHalfSize + 0.6f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);

            // Shattered Gothic Rose Window frame nestled inside Center Cathedral Arch
            Transform roseRoot = CreateGroup("RoseWindowFrame", northGroup);
            roseRoot.localPosition = new Vector3(0f, 7.2f, ArenaHalfSize + 0.6f);

            ProceduralMeshFactory.CreateMeshPart("RoseOuterRing", ProceduralMeshFactory.CreateDoubleSidedRingMesh(1.95f, 2.45f, 28), roseRoot, Vector3.zero, new Vector3(-90f, 0f, 0f), Vector3.one, MaterialPalette.ObsidianStone);
            ProceduralMeshFactory.CreateMeshPart("RoseInnerRing", ProceduralMeshFactory.CreateDoubleSidedRingMesh(0.70f, 0.96f, 20), roseRoot, Vector3.zero, new Vector3(-90f, 0f, 0f), Vector3.one, MaterialPalette.AntiqueGold);
            ProceduralMeshFactory.CreatePart("RoseCenterJewel", PrimitiveType.Sphere, roseRoot, new Vector3(0f, 0f, 0.08f), Vector3.zero, new Vector3(0.95f, 0.95f, 0.24f), MaterialPalette.StainedGlassCrimson, false);

            // Radial stone tracery spokes & HDR glowing crimson stained-glass shards
            for (int s = 0; s < 8; s++)
            {
                float angleDeg = s * 45f;
                ProceduralMeshFactory.CreatePart("RoseSpoke_" + s, PrimitiveType.Cube, roseRoot, Vector3.zero, new Vector3(0f, 0f, angleDeg), new Vector3(0.22f, 4.3f, 0.35f), MaterialPalette.ObsidianStone);

                // Leave 2 sectors broken/empty for ruined aesthetic
                if (s != 1 && s != 5)
                {
                    float rad = (angleDeg + 22.5f) * Mathf.Deg2Rad;
                    Vector3 shardPos = new Vector3(Mathf.Cos(rad) * 1.42f, Mathf.Sin(rad) * 1.42f, 0.1f);
                    ProceduralMeshFactory.CreatePart("StainedShard_" + s, PrimitiveType.Cube, roseRoot, shardPos, new Vector3(0f, 0f, angleDeg + 22.5f), new Vector3(0.92f, 0.60f, 0.14f), MaterialPalette.StainedGlassCrimson, false);
                }
            }

            // Eerie Crimson Rose-Window Spot God-Light spilling down across the North Altar & Courtyard
            GameObject roseSpotObj = new GameObject("RoseWindowCrimsonSpotLight");
            roseSpotObj.transform.SetParent(northGroup, false);
            roseSpotObj.transform.localPosition = new Vector3(0f, 7.35f, ArenaHalfSize + 0.25f);
            roseSpotObj.transform.localRotation = Quaternion.Euler(34f, 180f, 0f);
            _roseWindowLight = roseSpotObj.AddComponent<Light>();
            _roseWindowLight.type = LightType.Spot;
            _roseWindowLight.renderMode = LightRenderMode.ForcePixel;
            _roseWindowLight.spotAngle = 66f;
            _roseWindowLight.range = 28f;
            _roseWindowLight.color = NormalRoseLightColor;
            _roseWindowLight.intensity = 3.8f;
            _roseWindowLight.shadows = LightShadows.None;

            // Ruined Altar Arch crimson under-glow PointLight + stained-glass floor light spill decal
            GameObject altarPtObj = new GameObject("NorthAltarCrimsonPointLight");
            altarPtObj.transform.SetParent(northGroup, false);
            altarPtObj.transform.localPosition = new Vector3(0f, 2.85f, ArenaHalfSize - 0.35f);
            _altarArchLight = altarPtObj.AddComponent<Light>();
            _altarArchLight.type = LightType.Point;
            _altarArchLight.renderMode = LightRenderMode.ForcePixel;
            _altarArchLight.range = 15.5f;
            _altarArchLight.color = NormalRoseLightColor;
            _altarArchLight.intensity = 2.4f;
            _altarArchLight.shadows = LightShadows.None;

            ProceduralMeshFactory.CreatePart(
                "RoseWindowFloorSpill",
                PrimitiveType.Quad,
                northGroup,
                new Vector3(0f, 0.017f, ArenaHalfSize - 6.2f),
                new Vector3(90f, 0f, 0f),
                new Vector3(12.5f, 13.5f, 1f),
                MaterialPalette.ScytheAuraMat,
                false);

            // Twin Corner Ruined Bell Towers at (-28, 0, +28) and (+28, 0, +28)
            BuildCornerTower(northGroup, new Vector3(-ArenaHalfSize - 0.6f, 0f, ArenaHalfSize + 0.6f), 14.5f, "NW_BellTower");
            BuildCornerTower(northGroup, new Vector3(ArenaHalfSize + 0.6f, 0f, ArenaHalfSize + 0.6f), 13.0f, "NE_BellTower");
        }

        private void BuildEastWestWalls()
        {
            Transform sidesGroup = CreateGroup("EastWestWalls");

            for (int side = -1; side <= 1; side += 2)
            {
                float wallX = side * (ArenaHalfSize + 0.7f);
                string prefix = side < 0 ? "West" : "East";

                // Continuous lower stone perimeter wall
                ProceduralMeshFactory.CreatePart(prefix + "WallCore", PrimitiveType.Cube, sidesGroup, new Vector3(wallX, 2.3f, 0f), Vector3.zero, new Vector3(1.5f, 4.6f, ArenaHalfSize * 2f), MaterialPalette.WallStone);

                // Projecting stone buttresses, broken spires & battlements every 7m
                for (float z = -21f; z <= 21f; z += 7f)
                {
                    float h = 5.4f + ((Mathf.Abs(Mathf.RoundToInt(z)) % 2 == 0) ? 1.4f : 0.4f);
                    ProceduralMeshFactory.CreatePart(prefix + "Buttress_" + z, PrimitiveType.Cube, sidesGroup, new Vector3(wallX - side * 0.45f, h * 0.5f, z), Vector3.zero, new Vector3(2.2f, h, 2.1f), MaterialPalette.WeatheredGranite);
                    ProceduralMeshFactory.CreateMeshPart(prefix + "Spire_" + z, ProceduralMeshFactory.GetConeMesh(0.75f, 0.08f, 2.2f, 4), sidesGroup, new Vector3(wallX - side * 0.45f, h + 1.1f, z), new Vector3(0f, 45f, 0f), Vector3.one, MaterialPalette.ObsidianStone);

                    // Crenellations between buttresses
                    if (z < 20f)
                    {
                        ProceduralMeshFactory.CreatePart(prefix + "MerlonA_" + z, PrimitiveType.Cube, sidesGroup, new Vector3(wallX, 5.05f, z + 2.3f), Vector3.zero, new Vector3(1.55f, 0.95f, 1.3f), MaterialPalette.ObsidianStone);
                        ProceduralMeshFactory.CreatePart(prefix + "MerlonB_" + z, PrimitiveType.Cube, sidesGroup, new Vector3(wallX, 5.05f, z + 4.7f), Vector3.zero, new Vector3(1.55f, 0.95f, 1.3f), MaterialPalette.ObsidianStone);
                    }
                }
            }
        }

        private void BuildSouthSightlineWall()
        {
            Transform southGroup = CreateGroup("SouthSightlineWall");
            float wallZ = -ArenaHalfSize - 0.45f;

            // Low obsidian stone curb (0.95m tall) so isometric camera sightlines are NEVER blocked!
            ProceduralMeshFactory.CreatePart("SouthStoneCurb", PrimitiveType.Cube, southGroup, new Vector3(0f, 0.475f, wallZ), Vector3.zero, new Vector3(ArenaHalfSize * 2f + 1.5f, 0.95f, 1.1f), MaterialPalette.ObsidianStone);

            // Low wrought-iron horizontal rails
            ProceduralMeshFactory.CreatePart("SouthIronRailTop", PrimitiveType.Cube, southGroup, new Vector3(0f, 1.82f, wallZ), Vector3.zero, new Vector3(ArenaHalfSize * 2f, 0.08f, 0.08f), MaterialPalette.AgedIron);
            ProceduralMeshFactory.CreatePart("SouthIronRailMid", PrimitiveType.Cube, southGroup, new Vector3(0f, 1.25f, wallZ), Vector3.zero, new Vector3(ArenaHalfSize * 2f, 0.06f, 0.06f), MaterialPalette.AgedIron);

            // Spaced wrought-iron spearhead fence posts
            for (float x = -26f; x <= 26f; x += 2.0f)
            {
                // Stone gate piers at center gateway (±3.8) and outer corners (±16)
                if (Mathf.Abs(Mathf.Abs(x) - 4.0f) < 0.2f || Mathf.Abs(Mathf.Abs(x) - 16.0f) < 0.2f)
                {
                    ProceduralMeshFactory.CreatePart("SouthPier_" + x, PrimitiveType.Cube, southGroup, new Vector3(x, 1.25f, wallZ), Vector3.zero, new Vector3(1.25f, 2.5f, 1.25f), MaterialPalette.WeatheredGranite);
                    ProceduralMeshFactory.CreateMeshPart("SouthPierCap_" + x, ProceduralMeshFactory.GetConeMesh(0.76f, 0.08f, 0.72f, 4), southGroup, new Vector3(x, 2.86f, wallZ), new Vector3(0f, 45f, 0f), Vector3.one, MaterialPalette.ObsidianStone);
                }
                else
                {
                    ProceduralMeshFactory.CreatePart("IronPicket_" + x, PrimitiveType.Cylinder, southGroup, new Vector3(x, 1.48f, wallZ), Vector3.zero, new Vector3(0.08f, 0.52f, 0.08f), MaterialPalette.AgedIron);
                    ProceduralMeshFactory.CreateMeshPart("IronSpear_" + x, ProceduralMeshFactory.GetConeMesh(0.09f, 0.01f, 0.30f, 4), southGroup, new Vector3(x, 2.06f, wallZ), Vector3.zero, Vector3.one, MaterialPalette.AntiqueGold);
                }
            }

            // Short corner pedestals at SW and SE
            ProceduralMeshFactory.CreatePart("SW_CornerPier", PrimitiveType.Cube, southGroup, new Vector3(-ArenaHalfSize - 0.6f, 1.8f, wallZ), Vector3.zero, new Vector3(2.4f, 3.6f, 2.4f), MaterialPalette.WeatheredGranite);
            ProceduralMeshFactory.CreatePart("SE_CornerPier", PrimitiveType.Cube, southGroup, new Vector3(ArenaHalfSize + 0.6f, 1.8f, wallZ), Vector3.zero, new Vector3(2.4f, 3.6f, 2.4f), MaterialPalette.WeatheredGranite);
        }

        private void BuildExteriorCryptProps()
        {
            Transform cryptGroup = CreateGroup("ExteriorCryptGravestones");

            // Deterministic gothic graveyard silhouettes beyond walls fading into the midnight fog
            for (int i = 0; i < 28; i++)
            {
                float hashA = Mathf.Sin(i * 12.9898f) * 43758.5453f;
                float rA = hashA - Mathf.Floor(hashA);
                float hashB = Mathf.Sin(i * 78.233f) * 23421.631f;
                float rB = hashB - Mathf.Floor(hashB);

                Vector3 pos;
                int edge = i % 4;
                if (edge == 0) // West exterior
                    pos = new Vector3(-ArenaHalfSize - 3.5f - rA * 6.5f, 0f, Mathf.Lerp(-26f, 26f, rB));
                else if (edge == 1) // East exterior
                    pos = new Vector3(ArenaHalfSize + 3.5f + rA * 6.5f, 0f, Mathf.Lerp(-26f, 26f, rB));
                else if (edge == 2) // North ruins exterior
                    pos = new Vector3(Mathf.Lerp(-26f, 26f, rB), 0f, ArenaHalfSize + 4.5f + rA * 5.5f);
                else // South graveyard foreground
                    pos = new Vector3(Mathf.Lerp(-26f, 26f, rB), 0f, -ArenaHalfSize - 3.2f - rA * 4.5f);

                float tiltX = (rA - 0.5f) * 18f;
                float tiltZ = (rB - 0.5f) * 20f;
                float yaw = (rA * 70f) - 35f;

                if (i % 3 == 0)
                {
                    // Gothic Stone Cross
                    Transform crossRoot = CreateGroup("CryptCross_" + i, cryptGroup);
                    crossRoot.localPosition = pos;
                    crossRoot.localEulerAngles = new Vector3(tiltX, yaw, tiltZ);
                    ProceduralMeshFactory.CreatePart("CrossPost", PrimitiveType.Cube, crossRoot, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.32f, 2.3f, 0.24f), MaterialPalette.GravestoneStone);
                    ProceduralMeshFactory.CreatePart("CrossBar", PrimitiveType.Cube, crossRoot, new Vector3(0f, 1.65f, 0f), Vector3.zero, new Vector3(1.18f, 0.28f, 0.24f), MaterialPalette.GravestoneStone);
                }
                else
                {
                    // Weathered Pointed Headstone
                    float h = 1.45f + rA * 1.1f;
                    Transform stoneRoot = CreateGroup("Gravestone_" + i, cryptGroup);
                    stoneRoot.localPosition = pos;
                    stoneRoot.localEulerAngles = new Vector3(tiltX, yaw, tiltZ);
                    ProceduralMeshFactory.CreatePart("Slab", PrimitiveType.Cube, stoneRoot, new Vector3(0f, h * 0.5f, 0f), Vector3.zero, new Vector3(0.95f, h, 0.28f), MaterialPalette.GravestoneStone);
                    ProceduralMeshFactory.CreateMeshPart("Gable", ProceduralMeshFactory.GetConeMesh(0.54f, 0.04f, 0.45f, 4), stoneRoot, new Vector3(0f, h + 0.22f, 0f), new Vector3(0f, 45f, 0f), new Vector3(1.25f, 1f, 0.36f), MaterialPalette.GravestoneStone);
                }
            }
        }

        private void BuildCornerTower(Transform parent, Vector3 pos, float height, string name)
        {
            Transform tower = CreateGroup(name, parent);
            tower.localPosition = pos;

            ProceduralMeshFactory.CreatePart("TowerShaft", PrimitiveType.Cube, tower, new Vector3(0f, height * 0.5f, 0f), Vector3.zero, new Vector3(4.6f, height, 4.6f), MaterialPalette.WallStone);
            ProceduralMeshFactory.CreatePart("TowerTrim", PrimitiveType.Cube, tower, new Vector3(0f, height - 0.6f, 0f), Vector3.zero, new Vector3(5.2f, 0.8f, 5.2f), MaterialPalette.ObsidianStone);
            ProceduralMeshFactory.CreateMeshPart("TowerSpire", ProceduralMeshFactory.GetConeMesh(2.6f, 0.12f, 5.4f, 4), tower, new Vector3(0f, height + 2.5f, 0f), new Vector3(0f, 45f, 0f), Vector3.one, MaterialPalette.ObsidianStone);
        }

        private void ConfigureLightingAndFog()
        {
            // Ensure Built-in RP renders all dynamic courtyard braziers & rose-window lights per-pixel + crisp shadows across frustum
            if (QualitySettings.pixelLightCount < 6)
            {
                QualitySettings.pixelLightCount = 6;
            }
            if (QualitySettings.shadowDistance < 72f)
            {
                QualitySettings.shadowDistance = 72f;
            }

            // Find existing Directional Light safely (Unity 2022.3 LTS + Unity 6 compatible)
            Light existingDir = null;
#if UNITY_2023_1_OR_NEWER
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
            Light[] lights = Object.FindObjectsOfType<Light>();
#endif
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    existingDir = lights[i];
                    break;
                }
            }

            if (existingDir == null)
            {
                GameObject moonObj = new GameObject("Moonlight_Directional");
                moonObj.transform.SetParent(_arenaRoot, false);
                existingDir = moonObj.AddComponent<Light>();
                existingDir.type = LightType.Directional;
            }

            _moonLight = existingDir;
            _moonLight.color = NormalMoonColor;
            _moonLight.intensity = 0.98f;
            _moonLight.shadows = LightShadows.Soft;
            _moonLight.shadowStrength = 0.82f;
            _moonLight.shadowBias = 0.04f;
            _moonLight.shadowNormalBias = 0.4f;
            _moonLight.transform.rotation = Quaternion.Euler(BaseMoonPitch, BaseMoonYaw, 0f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = NormalFogColor;
            RenderSettings.fogDensity = 0.0142f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = NormalAmbientColor;
        }

        // =====================================================================
        // DYNAMIC ESCALATING WEATHER BUILDERS (CAMERA-ANCHORED VIEWPORT)
        // =====================================================================

        private void BuildEscalatingWeatherSystems()
        {
            _weatherAnchorRoot = CreateGroup("CameraWeatherAnchor");

            BuildCinderAshStormLayer(_weatherAnchorRoot);
            BuildCrimsonBloodRainLayer(_weatherAnchorRoot);
            BuildRainSplashRipplesLayer(_weatherAnchorRoot);
            BuildBloodTempestVortexLayer(_weatherAnchorRoot);
        }

        private void BuildCinderAshStormLayer(Transform parent)
        {
            GameObject psObj = new GameObject("LayerA_CinderAshStorm");
            psObj.transform.SetParent(parent, false);
            psObj.transform.localPosition = new Vector3(3.2f, 4.4f, 1.4f);

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.4f, 6.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.24f);
            main.maxParticles = 320;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.58f, 0.54f, 0.68f, 0.62f),
                new Color(1.00f, 0.52f, 0.18f, 0.85f));

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 38f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(38f, 8.5f, 28f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-3.3f, -1.3f);
            vel.y = new ParticleSystem.MinMaxCurve(0.25f, 1.35f);
            vel.z = new ParticleSystem.MinMaxCurve(-1.65f, 0.15f);

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.85f;
            noise.frequency = 0.45f;
            noise.scrollSpeed = 0.65f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(1.0f, 0.82f, 0.52f), 0f),
                    new GradientColorKey(Color.white, 0.45f),
                    new GradientColorKey(new Color(0.92f, 0.28f, 0.24f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.92f, 0.18f),
                    new GradientAlphaKey(0.82f, 0.78f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.lengthScale = 1.65f;
            psr.velocityScale = 0.038f;
            psr.sharedMaterial = MaterialPalette.GetWeatherStreakMaterial(new Color(1.42f, 1.05f, 0.90f, 1f));
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            _ambientAshSystem = ps;
        }

        private void BuildCrimsonBloodRainLayer(Transform parent)
        {
            GameObject psObj = new GameObject("LayerB_CrimsonBloodRain");
            psObj.transform.SetParent(parent, false);
            // Slightly upwind & elevated so diagonal rain streaks blanket the entire visible viewport down to y = 0
            psObj.transform.localPosition = new Vector3(3.8f, 15.6f, 1.8f);

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.62f, 0.82f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.115f);
            main.maxParticles = 480;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.22f, 0.34f, 0.82f),
                new Color(0.86f, 0.08f, 0.18f, 0.64f));

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(38f, 2.8f, 28f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-6.4f, -4.6f);
            vel.y = new ParticleSystem.MinMaxCurve(-25.5f, -20.5f);
            vel.z = new ParticleSystem.MinMaxCurve(-3.2f, -1.8f);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(1.0f, 0.45f, 0.52f), 0f),
                    new GradientColorKey(new Color(1.0f, 0.18f, 0.28f), 0.6f),
                    new GradientColorKey(new Color(0.85f, 0.08f, 0.16f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.88f, 0.14f),
                    new GradientAlphaKey(0.85f, 0.86f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.lengthScale = 3.8f;
            psr.velocityScale = 0.08f;
            psr.sharedMaterial = MaterialPalette.GetWeatherStreakMaterial(new Color(1.48f, 0.34f, 0.44f, 0.95f));
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            _bloodRainSystem = ps;
        }

        private void BuildRainSplashRipplesLayer(Transform parent)
        {
            GameObject psObj = new GameObject("LayerB2_BloodRainSplashes");
            psObj.transform.SetParent(parent, false);
            psObj.transform.localPosition = new Vector3(0f, 0.038f, 0f);

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.44f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.52f);
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.28f, 0.38f, 0.78f),
                new Color(0.92f, 0.10f, 0.22f, 0.62f));

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 0.04f, 24f);

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            AnimationCurve expandCurve = new AnimationCurve();
            expandCurve.AddKey(0f, 0.22f);
            expandCurve.AddKey(0.45f, 0.92f);
            expandCurve.AddKey(1f, 1.35f);
            size.size = new ParticleSystem.MinMaxCurve(1f, expandCurve);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(1.0f, 0.65f, 0.70f), 0f),
                    new GradientColorKey(new Color(0.95f, 0.14f, 0.26f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.90f, 0.14f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            psr.sharedMaterial = MaterialPalette.GetRainSplashRingMaterial();
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            _rainSplashSystem = ps;
        }

        private void BuildBloodTempestVortexLayer(Transform parent)
        {
            GameObject psObj = new GameObject("LayerC_BloodTempestVortex");
            psObj.transform.SetParent(parent, false);
            psObj.transform.localPosition = new Vector3(0f, 0.65f, 0f);

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.26f);
            main.maxParticles = 180;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.18f, 0.28f, 0.90f),
                new Color(1.00f, 0.66f, 0.20f, 0.95f));

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 12.5f;
            shape.radiusThickness = 0.75f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(1.75f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(1.45f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
            vel.radial = new ParticleSystem.MinMaxCurve(-0.95f);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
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
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.95f, 0.2f),
                    new GradientAlphaKey(0.85f, 0.75f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.lengthScale = 2.25f;
            psr.velocityScale = 0.065f;
            psr.sharedMaterial = MaterialPalette.GetWeatherStreakMaterial(new Color(1.55f, 0.85f, 0.75f, 1f));
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            _emberVortexSystem = ps;
        }

        private ParticleSystem CreateBrazierParticleSystem(Transform parent, Vector3 localPos)
        {
            GameObject psObj = new GameObject("BrazierFireParticles");
            psObj.transform.SetParent(parent, false);
            psObj.transform.localPosition = localPos;

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.60f, 1.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.54f);
            main.maxParticles = 96;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(MaterialPalette.HolyGoldColor, MaterialPalette.BrimstoneOrangeColor);

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 45f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.60f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.55f;
            noise.frequency = 0.85f;
            noise.scrollSpeed = 0.95f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Low;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(MaterialPalette.HolyGoldColor, 0f),
                    new GradientColorKey(MaterialPalette.BrimstoneOrangeColor, 0.42f),
                    new GradientColorKey(MaterialPalette.BloodGlowColor, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0.0f, 0f),
                    new GradientAlphaKey(0.98f, 0.14f),
                    new GradientAlphaKey(0.75f, 0.58f),
                    new GradientAlphaKey(0.0f, 1f)
                });
            col.color = grad;

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 0.85f);
            curve.AddKey(0.32f, 1.15f);
            curve.AddKey(1f, 0.12f);
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.lengthScale = 1.45f;
            psr.velocityScale = 0.045f;
            psr.sharedMaterial = MaterialPalette.ParticleAdditive;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            return ps;
        }

        private static void EnableFloorShadowReceiving(GameObject go)
        {
            if (go == null) return;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
        }

        private Transform CreateGroup(string name, Transform parent = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : _arenaRoot, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }
    }
}
