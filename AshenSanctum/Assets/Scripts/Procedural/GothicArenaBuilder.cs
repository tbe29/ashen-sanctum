using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    /// <summary>
    /// Procedurally constructs the spacious 110m x 110m Ashen Sanctum Gothic Cathedral Courtyard,
    /// registers 16 well-spaced tactical obstacles (8 Nave Ruin Pillars + 8 Roaring Iron Fire Braziers),
    /// manages arena clamping/spawn sampling, bright Hades/Torchlight lighting, 3 distinct Stage Biome themes,
    /// camera-anchored escalating weather, Cathedral Storm Lightning shadow sweeps, and Blood Eclipse shifts.
    /// </summary>
    public class GothicArenaBuilder : MonoBehaviour
    {
        public static GothicArenaBuilder Instance { get; private set; }

        public const float ArenaHalfSize = 55f;
        public const float PlayableHalfSize = 53.0f;

        private const float BaseMoonPitch = 48f;
        private const float BaseMoonYaw = -32f;
        private const float LightningTotalDuration = 0.72f;
        private const float ThemeTransitionDuration = 0.85f;

        private struct StageBiomePalette
        {
            public Color FogColor;
            public float FogDensity;
            public Color AmbientColor;
            public Color MoonColor;
            public float MoonIntensity;
            public Color BrazierColor;
            public Color RoseLightColor;
            public Color FloorTint;
            public Color OuterEarthColor;
            public Color RuneCalmColor;
            public Color RunePulseColor;
            public Color AvenueBaseColor;
            public Color AvenueEmitColor;
            public Color StainedGlassColor;
            public Color StainedGlassEmitColor;
            public Color BrazierCoreColor;
            public Color BrazierOuterColor;
            public Color BrazierPoolColor;
            public Color RoseFloorSpillColor;
            public Color AshColorA;
            public Color AshColorB;
            public Color RainColorA;
            public Color RainColorB;
            public Color SplashColorA;
            public Color SplashColorB;
            public Color VortexColorA;
            public Color VortexColorB;
            public Color BrazierParticleA;
            public Color BrazierParticleB;
        }

        private readonly List<ArenaObstacle> _obstacles = new List<ArenaObstacle>(16);
        public IReadOnlyList<ArenaObstacle> Obstacles => _obstacles;

        public StageTheme CurrentTheme { get; private set; } = StageTheme.MoonlitCathedral;

        private Transform _arenaRoot;
        private Transform _weatherAnchorRoot;
        private Light _moonLight;
        private Light _roseWindowLight;
        private Light _altarArchLight;

        private readonly List<Light> _brazierLights = new List<Light>(8);
        private readonly List<Transform> _brazierFlameRoots = new List<Transform>(8);
        private readonly List<ParticleSystem> _brazierParticles = new List<ParticleSystem>(8);

        // Arena-owned biome-reactive materials (cleaned up on rebuild / destroy so weapon/VFX materials are untouched)
        private Material _avenueRuneMat;
        private Material _brazierFloorGlowMat;
        private Material _roseFloorSpillMat;
        private Material _brazierCoreMat;
        private Material _brazierOuterMat;

        private ParticleSystem _ambientAshSystem;
        private ParticleSystem _bloodRainSystem;
        private ParticleSystem _rainSplashSystem;
        private ParticleSystem _emberVortexSystem;
        private Transform _sanctumRuneDecalTransform;
        private Camera _cachedMainCamera;

        private float _targetEclipse;
        private float _currentEclipse;
        private bool _arenaBuilt;

        // Smooth Stage Biome Theme Interpolation State
        private StageBiomePalette _fromPalette;
        private StageBiomePalette _targetPalette;
        private StageBiomePalette _currentPalette;
        private float _themeBlend = 1f;

        // Escalating Wave Weather State (Waves 1..5)
        private int _currentWave = 1;
        private float _currentAshRate = 42f;
        private float _targetAshRate = 42f;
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

        // Bright Hades-Style Base Lighting Constants (Stage 1: Moonlit Cathedral)
        private static readonly Color NormalFogColor = new Color(0.110f, 0.106f, 0.188f, 1f);      // #1C1B30
        private static readonly Color NormalAmbientColor = new Color(0.32f, 0.30f, 0.44f, 1f);     // Bright twilight lavender-indigo
        private static readonly Color NormalMoonColor = new Color(0.643f, 0.761f, 1.000f, 1f);     // #A4C2FF
        private static readonly Color NormalBrazierColor = new Color(1.00f, 0.62f, 0.24f, 1f);
        private static readonly Color NormalRoseLightColor = new Color(0.98f, 0.22f, 0.42f, 1f);

        // High-Contrast Blood Eclipse Boss Atmosphere Colors (vibrant ruby-crimson, never muddy)
        private static readonly Color EclipseFogColor = new Color(0.220f, 0.055f, 0.115f, 1f);
        private static readonly Color EclipseAmbientColor = new Color(0.38f, 0.14f, 0.22f, 1f);
        private static readonly Color EclipseMoonColor = new Color(1.00f, 0.44f, 0.54f, 1f);
        private static readonly Color EclipseBrazierColor = new Color(1.00f, 0.26f, 0.18f, 1f);
        private static readonly Color EclipseRoseLightColor = new Color(1.00f, 0.16f, 0.34f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _fromPalette = GetThemePalette(CurrentTheme);
            _targetPalette = _fromPalette;
            _currentPalette = _fromPalette;
            _themeBlend = 1f;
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
            DestroyOwnedMaterials();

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

            DestroyOwnedMaterials();
            CreateOwnedArenaMaterials();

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

            _fromPalette = GetThemePalette(CurrentTheme);
            _targetPalette = _fromPalette;
            _currentPalette = _fromPalette;
            _themeBlend = 1f;

            _arenaBuilt = true;
            ResetWeatherToWaveOne();
        }

        /// <summary>
        /// Smoothly transitions directional lighting, ambient light, fog, camera backdrop, floor tint,
        /// brazier flames & lights, center sanctum runes, and weather particles across the 3 distinct Stage Biomes.
        /// </summary>
        public void ApplyStageTheme(StageTheme theme)
        {
            CurrentTheme = theme;
            StageBiomePalette nextPalette = GetThemePalette(theme);

            if (!_arenaBuilt)
            {
                _fromPalette = nextPalette;
                _targetPalette = nextPalette;
                _currentPalette = nextPalette;
                _themeBlend = 1f;
                return;
            }

            _fromPalette = _currentPalette;
            _targetPalette = nextPalette;
            _themeBlend = 0f;

            SetWaveWeatherTargets(_currentWave);
            ApplyBiomeVisualMaterials(_currentPalette);
            ApplyAtmosphere(_currentEclipse, _currentLightningFlash);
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
        /// spiking directional light and whipping soft Gothic shadows across the wet cobblestones.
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
            if (CurrentTheme != StageTheme.MoonlitCathedral)
            {
                CurrentTheme = StageTheme.MoonlitCathedral;
                _fromPalette = GetThemePalette(CurrentTheme);
                _targetPalette = _fromPalette;
                _currentPalette = _fromPalette;
                _themeBlend = 1f;
            }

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
            ApplyBiomeVisualMaterials(_currentPalette);
            ApplyAtmosphere(0f, 0f);
            SnapCameraBackgroundToFog();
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
            if (CurrentTheme == StageTheme.GoldenAshCrypt)
            {
                waveFlashPower = Mathf.Lerp(0.78f, 1.05f, (clamped - 2) / 3f);
                waveFlashTint = Color.Lerp(new Color(1.00f, 0.90f, 0.62f, 1f), new Color(1.00f, 0.72f, 0.28f, 1f), (clamped - 2) / 3f);
            }
            else if (CurrentTheme == StageTheme.CrimsonEclipsePalace)
            {
                waveFlashPower = Mathf.Lerp(0.86f, 1.10f, (clamped - 2) / 3f);
                waveFlashTint = Color.Lerp(new Color(1.00f, 0.52f, 0.70f, 1f), new Color(1.00f, 0.26f, 0.42f, 1f), (clamped - 2) / 3f);
            }
            else
            {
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
            if (CurrentTheme == StageTheme.GoldenAshCrypt)
            {
                // Stage 2: Swirling golden ash storm & blazing embers escalating into gilded firestorm
                switch (waveIndex)
                {
                    case 1:
                        _targetAshRate = 76f;
                        _targetRainRate = 0f;
                        _targetSplashRate = 0f;
                        _targetVortexRate = 24f;
                        break;
                    case 2:
                        _targetAshRate = 92f;
                        _targetRainRate = 70f;
                        _targetSplashRate = 22f;
                        _targetVortexRate = 34f;
                        break;
                    case 3:
                        _targetAshRate = 108f;
                        _targetRainRate = 165f;
                        _targetSplashRate = 52f;
                        _targetVortexRate = 48f;
                        break;
                    case 4:
                        _targetAshRate = 122f;
                        _targetRainRate = 275f;
                        _targetSplashRate = 82f;
                        _targetVortexRate = 64f;
                        break;
                    default:
                        _targetAshRate = 140f;
                        _targetRainRate = 390f;
                        _targetSplashRate = 115f;
                        _targetVortexRate = 88f;
                        break;
                }
                return;
            }

            if (CurrentTheme == StageTheme.CrimsonEclipsePalace)
            {
                // Stage 3: Immediate vivid scarlet embers & heavy crimson rain from Wave 1 onward
                switch (waveIndex)
                {
                    case 1:
                        _targetAshRate = 68f;
                        _targetRainRate = 145f;
                        _targetSplashRate = 48f;
                        _targetVortexRate = 22f;
                        break;
                    case 2:
                        _targetAshRate = 80f;
                        _targetRainRate = 220f;
                        _targetSplashRate = 70f;
                        _targetVortexRate = 34f;
                        break;
                    case 3:
                        _targetAshRate = 92f;
                        _targetRainRate = 310f;
                        _targetSplashRate = 94f;
                        _targetVortexRate = 50f;
                        break;
                    case 4:
                        _targetAshRate = 106f;
                        _targetRainRate = 395f;
                        _targetSplashRate = 115f;
                        _targetVortexRate = 68f;
                        break;
                    default:
                        _targetAshRate = 120f;
                        _targetRainRate = 480f;
                        _targetSplashRate = 140f;
                        _targetVortexRate = 92f;
                        break;
                }
                return;
            }

            // Stage 1: Moonlit Cathedral — glowing twilight ash escalating into blood rain tempest
            switch (waveIndex)
            {
                case 1:
                    _targetAshRate = 42f;
                    _targetRainRate = 0f;
                    _targetSplashRate = 0f;
                    _targetVortexRate = 0f;
                    break;
                case 2:
                    _targetAshRate = 56f;
                    _targetRainRate = 62f;
                    _targetSplashRate = 20f;
                    _targetVortexRate = 0f;
                    break;
                case 3:
                    _targetAshRate = 72f;
                    _targetRainRate = 168f;
                    _targetSplashRate = 56f;
                    _targetVortexRate = 0f;
                    break;
                case 4:
                    _targetAshRate = 86f;
                    _targetRainRate = 285f;
                    _targetSplashRate = 88f;
                    _targetVortexRate = 24f;
                    break;
                default:
                    _targetAshRate = 102f;
                    _targetRainRate = 420f;
                    _targetSplashRate = 124f;
                    _targetVortexRate = 74f;
                    break;
            }
        }

        private void Update()
        {
            if (!_arenaBuilt) return;

            float unscaledTime = Time.unscaledTime;
            float unscaledDt = Time.unscaledDeltaTime;

            // Ensure Title screen cleanly returns to Stage 1 Moonlit Cathedral Wave 1 atmosphere
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.CurrentState == GameState.Title)
                {
                    if (CurrentTheme != StageTheme.MoonlitCathedral)
                    {
                        ApplyStageTheme(StageTheme.MoonlitCathedral);
                    }
                    if (_currentWave != 1)
                    {
                        ResetWeatherToWaveOne();
                    }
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
                    Color ambientBoltTint;
                    if (CurrentTheme == StageTheme.GoldenAshCrypt)
                    {
                        ambientBoltTint = new Color(1.00f, 0.84f, 0.44f, 1f);
                    }
                    else if (CurrentTheme == StageTheme.CrimsonEclipsePalace || _currentWave >= 5)
                    {
                        ambientBoltTint = new Color(1.00f, 0.36f, 0.48f, 1f);
                    }
                    else
                    {
                        ambientBoltTint = (_currentWave == 4)
                            ? new Color(0.98f, 0.54f, 0.74f, 1f)
                            : new Color(0.82f, 0.76f, 1.00f, 1f);
                    }

                    float ambientPower = (_currentWave >= 5) ? 0.94f : ((_currentWave == 4) ? 0.84f : 0.76f);
                    TriggerStormLightning(ambientPower, ambientBoltTint);
                    GameEvents.RaisePlaySfx(SfxType.WaveThunder, 0.72f);
                    GameEvents.RaiseCameraShake(0.18f, 0.22f);
                }
            }

            // Smooth Stage Biome transition, Blood Eclipse & Storm Lightning envelope evaluation
            bool atmosphereDirty = false;
            if (_themeBlend < 1f)
            {
                _themeBlend = Mathf.MoveTowards(_themeBlend, 1f, unscaledDt / ThemeTransitionDuration);
                float smooth = _themeBlend * _themeBlend * (3f - 2f * _themeBlend);
                _currentPalette = LerpPalette(_fromPalette, _targetPalette, smooth);
                ApplyBiomeVisualMaterials(_currentPalette);
                atmosphereDirty = true;
            }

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

            // High-contrast roaring brazier lights (3.0 -> 4.1 turbulent Perlin flicker, range 20m) & multi-tongue flames
            Color brazierColor = Color.Lerp(_currentPalette.BrazierColor, EclipseBrazierColor, _currentEclipse);
            for (int i = 0; i < _brazierLights.Count; i++)
            {
                Light l = _brazierLights[i];
                if (l != null)
                {
                    float pFast = Mathf.PerlinNoise(unscaledTime * 6.8f + i * 13.7f, 1.7f + i * 2.3f);
                    float pSlow = Mathf.PerlinNoise(unscaledTime * 2.4f + i * 7.9f, 8.9f);
                    float harmonic = 0.5f + 0.5f * Mathf.Sin(unscaledTime * 15.4f + i * 2.1f);
                    float turb01 = Mathf.Clamp01(pFast * 0.56f + pSlow * 0.28f + harmonic * 0.16f);

                    float baseFlicker = Mathf.Lerp(3.05f, 4.15f, turb01);
                    l.intensity = baseFlicker + _currentEclipse * 0.55f;
                    l.color = brazierColor;

                    // Subtle dancing light source offset makes wet stone & metal specular shimmer alive
                    float danceX = (pFast - 0.5f) * 0.18f;
                    float danceY = (turb01 - 0.5f) * 0.14f;
                    float danceZ = (pSlow - 0.5f) * 0.18f;
                    l.transform.localPosition = new Vector3(danceX, 3.25f + danceY, danceZ);
                }

                if (i < _brazierFlameRoots.Count && _brazierFlameRoots[i] != null)
                {
                    float fScaleY = 1.14f + Mathf.Sin(unscaledTime * 12.4f + i * 1.9f) * 0.22f + _currentEclipse * 0.34f;
                    float fScaleXZ = 1.08f + Mathf.Cos(unscaledTime * 9.6f + i * 2.7f) * 0.13f + _currentEclipse * 0.12f;
                    _brazierFlameRoots[i].localScale = new Vector3(fScaleXZ, fScaleY, fScaleXZ);
                    _brazierFlameRoots[i].localRotation = Quaternion.Euler(0f, unscaledTime * (46f + i * 11f), 0f);
                }
            }

            // North Cathedral Rose Window & Altar Arch god-light pulse (biome-tinted!)
            float waveEscalation01 = Mathf.Clamp01((_currentWave - 1) * 0.25f);
            float ritualIntensity01 = Mathf.Max(_currentEclipse, waveEscalation01 * 0.65f);
            float cathedralBreath = 0.5f + 0.5f * Mathf.Sin(unscaledTime * Mathf.Lerp(1.5f, 3.6f, ritualIntensity01));
            Color roseTint = Color.Lerp(_currentPalette.RoseLightColor, EclipseRoseLightColor, _currentEclipse);

            if (_roseWindowLight != null)
            {
                _roseWindowLight.color = Color.Lerp(roseTint, Color.white, _currentLightningFlash * 0.35f);
                _roseWindowLight.intensity = Mathf.Lerp(3.8f, 5.8f, ritualIntensity01)
                    + cathedralBreath * 0.70f
                    + _currentLightningFlash * 3.4f;
            }

            if (_altarArchLight != null)
            {
                _altarArchLight.color = roseTint;
                _altarArchLight.intensity = Mathf.Lerp(2.45f, 3.95f, ritualIntensity01)
                    + cathedralBreath * 0.50f
                    + _currentLightningFlash * 1.9f;
            }

            // Central Sanctum Rune HDR biome-reactive heartbeat pulse (drives GPU Bloom!)
            if (MaterialPalette.SanctumRuneFloor != null)
            {
                float pulseSpeed = Mathf.Lerp(1.8f, 4.5f, ritualIntensity01);
                float pulse = 0.5f + 0.5f * Mathf.Sin(unscaledTime * pulseSpeed);

                Color calmHdr = Color.Lerp(_currentPalette.RuneCalmColor, _currentPalette.RunePulseColor, pulse * 0.55f);
                Color eclipseBloodGoldHdr = Color.Lerp(
                    new Color(2.15f, 0.24f, 0.40f, 0.90f),
                    new Color(2.45f, 1.24f, 0.34f, 0.98f),
                    pulse * 0.65f);

                Color runeHdr = Color.Lerp(calmHdr, eclipseBloodGoldHdr, ritualIntensity01 * 0.78f);
                if (_currentLightningFlash > 0.005f)
                {
                    Color stormGoldHdr = new Color(2.75f, 1.75f, 0.92f, 1.0f);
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
            // 4) Smooth ~0.55s exponential decay back to biome atmosphere (0.160 -> 0.720s)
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
            Color baseFog = Color.Lerp(_currentPalette.FogColor, EclipseFogColor, eclipse);
            float baseFogDensity = Mathf.Lerp(_currentPalette.FogDensity, _currentPalette.FogDensity + 0.0020f, eclipse);
            Color baseAmbient = Color.Lerp(_currentPalette.AmbientColor, EclipseAmbientColor, eclipse);
            Color baseMoonCol = Color.Lerp(_currentPalette.MoonColor, EclipseMoonColor, eclipse);
            float baseMoonIntensity = Mathf.Lerp(_currentPalette.MoonIntensity, _currentPalette.MoonIntensity + 0.18f, eclipse);

            float f = Mathf.Clamp01(lightningFlash);
            Color stormSkyColor = Color.Lerp(_lightningTint, Color.white, 0.42f * f);

            RenderSettings.fogColor = Color.Lerp(baseFog, Color.Lerp(baseFog, stormSkyColor, 0.52f), f * 0.68f);
            RenderSettings.fogDensity = Mathf.Lerp(baseFogDensity, baseFogDensity * 0.78f, f);

            Color flashAmbient = Color.Lerp(baseAmbient, stormSkyColor * 0.80f, 0.75f);
            RenderSettings.ambientLight = Color.Lerp(baseAmbient, flashAmbient, f * 0.84f);

            if (_moonLight != null)
            {
                _moonLight.color = Color.Lerp(baseMoonCol, stormSkyColor, Mathf.Clamp01(f * 0.92f));
                _moonLight.intensity = Mathf.Lerp(baseMoonIntensity, 4.55f, Mathf.Clamp01(lightningFlash));
                // Lower shadowStrength (0.66) keeps Hades/Torchlight shadows saturated and readable instead of pitch black!
                _moonLight.shadowStrength = Mathf.Lerp(0.66f, 0.86f, f);

                float strikeAzimuthFlip = (_lightningElapsed > 0.105f) ? -0.38f : 1.0f;
                float yaw = BaseMoonYaw + _lightningYawOffset * strikeAzimuthFlip * f;
                float pitch = BaseMoonPitch + _lightningPitchOffset * f;
                _moonLight.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            if (_ambientAshSystem != null)
            {
                float stormHeat = Mathf.Max(eclipse, Mathf.Clamp01((_currentWave - 1) * 0.22f));
                ParticleSystem.MainModule main = _ambientAshSystem.main;
                Color cAshDark = Color.Lerp(_currentPalette.AshColorA, new Color(1.00f, 0.28f, 0.30f, 0.88f), stormHeat * 0.45f);
                Color cEmberHot = Color.Lerp(_currentPalette.AshColorB, new Color(1.00f, 0.76f, 0.26f, 0.98f), stormHeat * 0.45f);
                main.startColor = new ParticleSystem.MinMaxGradient(cAshDark, cEmberHot);
            }

            if (_bloodRainSystem != null)
            {
                ParticleSystem.MainModule main = _bloodRainSystem.main;
                main.startColor = new ParticleSystem.MinMaxGradient(_currentPalette.RainColorA, _currentPalette.RainColorB);
            }

            if (_rainSplashSystem != null)
            {
                ParticleSystem.MainModule main = _rainSplashSystem.main;
                main.startColor = new ParticleSystem.MinMaxGradient(_currentPalette.SplashColorA, _currentPalette.SplashColorB);
            }

            if (_emberVortexSystem != null)
            {
                ParticleSystem.MainModule main = _emberVortexSystem.main;
                main.startColor = new ParticleSystem.MinMaxGradient(_currentPalette.VortexColorA, _currentPalette.VortexColorB);
            }

            for (int i = 0; i < _brazierParticles.Count; i++)
            {
                if (_brazierParticles[i] != null)
                {
                    ParticleSystem.MainModule main = _brazierParticles[i].main;
                    main.startColor = new ParticleSystem.MinMaxGradient(_currentPalette.BrazierParticleA, _currentPalette.BrazierParticleB);
                }
            }
        }

        private void ApplyBiomeVisualMaterials(StageBiomePalette palette)
        {
            if (MaterialPalette.CrackedFloorStone != null)
            {
                MaterialPalette.CrackedFloorStone.color = palette.FloorTint;
            }

            if (MaterialPalette.OuterEarth != null)
            {
                MaterialPalette.OuterEarth.color = palette.OuterEarthColor;
            }

            if (MaterialPalette.StainedGlassCrimson != null)
            {
                MaterialPalette.StainedGlassCrimson.color = palette.StainedGlassColor;
                if (MaterialPalette.StainedGlassCrimson.HasProperty("_EmissionColor"))
                {
                    Color hdr = palette.StainedGlassEmitColor * 2.35f;
                    hdr.a = 1f;
                    MaterialPalette.StainedGlassCrimson.SetColor("_EmissionColor", hdr);
                }
            }

            if (_avenueRuneMat != null)
            {
                _avenueRuneMat.color = palette.AvenueBaseColor;
                if (_avenueRuneMat.HasProperty("_EmissionColor"))
                {
                    Color hdr = palette.AvenueEmitColor * 1.05f;
                    hdr.a = 1f;
                    _avenueRuneMat.SetColor("_EmissionColor", hdr);
                }
            }

            if (_brazierCoreMat != null)
            {
                _brazierCoreMat.color = palette.BrazierCoreColor;
                if (_brazierCoreMat.HasProperty("_EmissionColor"))
                {
                    Color hdr = palette.BrazierCoreColor * 2.55f;
                    hdr.a = 1f;
                    _brazierCoreMat.SetColor("_EmissionColor", hdr);
                }
            }

            if (_brazierOuterMat != null)
            {
                _brazierOuterMat.color = palette.BrazierOuterColor;
                if (_brazierOuterMat.HasProperty("_EmissionColor"))
                {
                    Color hdr = palette.BrazierOuterColor * 2.45f;
                    hdr.a = 1f;
                    _brazierOuterMat.SetColor("_EmissionColor", hdr);
                }
            }

            if (_brazierFloorGlowMat != null)
            {
                MaterialPalette.SetTransparentMaterialColor(_brazierFloorGlowMat, palette.BrazierPoolColor, true);
            }

            if (_roseFloorSpillMat != null)
            {
                MaterialPalette.SetTransparentMaterialColor(_roseFloorSpillMat, palette.RoseFloorSpillColor, true);
            }
        }

        private void SnapCameraBackgroundToFog()
        {
            if (_cachedMainCamera == null || !_cachedMainCamera.isActiveAndEnabled)
            {
                _cachedMainCamera = Camera.main;
            }
            if (_cachedMainCamera != null)
            {
                _cachedMainCamera.backgroundColor = RenderSettings.fogColor;
            }
        }

        private static StageBiomePalette GetThemePalette(StageTheme theme)
        {
            switch (theme)
            {
                case StageTheme.GoldenAshCrypt:
                    return new StageBiomePalette
                    {
                        FogColor = new Color(0.149f, 0.106f, 0.078f, 1f),          // #261B14 dusty amber fog
                        FogDensity = 0.0066f,
                        AmbientColor = new Color(0.290f, 0.218f, 0.162f, 1f),      // Warm sepia-bronze (#4A3829)
                        MoonColor = new Color(1.000f, 0.827f, 0.541f, 1f),         // #FFD38A golden-amber torchlight
                        MoonIntensity = 1.70f,
                        BrazierColor = new Color(1.00f, 0.78f, 0.26f, 1f),
                        RoseLightColor = new Color(1.00f, 0.74f, 0.24f, 1f),
                        FloorTint = new Color(0.98f, 0.86f, 0.72f, 1f),
                        OuterEarthColor = new Color(0.180f, 0.130f, 0.095f, 1f),
                        RuneCalmColor = new Color(1.80f, 1.24f, 0.28f, 0.82f),
                        RunePulseColor = new Color(2.35f, 1.65f, 0.42f, 0.96f),
                        AvenueBaseColor = new Color(0.64f, 0.46f, 0.16f, 1f),
                        AvenueEmitColor = new Color(1.00f, 0.78f, 0.28f, 1f),
                        StainedGlassColor = new Color(0.86f, 0.62f, 0.16f, 1f),
                        StainedGlassEmitColor = new Color(1.00f, 0.78f, 0.26f, 1f),
                        BrazierCoreColor = new Color(1.00f, 0.94f, 0.66f, 1f),
                        BrazierOuterColor = new Color(1.00f, 0.70f, 0.18f, 1f),
                        BrazierPoolColor = new Color(1.85f, 1.18f, 0.24f, 0.86f),
                        RoseFloorSpillColor = new Color(1.85f, 1.26f, 0.34f, 0.62f),
                        AshColorA = new Color(1.00f, 0.86f, 0.48f, 0.78f),
                        AshColorB = new Color(1.00f, 0.64f, 0.16f, 0.94f),
                        RainColorA = new Color(1.00f, 0.84f, 0.36f, 0.82f),
                        RainColorB = new Color(0.96f, 0.58f, 0.16f, 0.68f),
                        SplashColorA = new Color(1.00f, 0.84f, 0.40f, 0.78f),
                        SplashColorB = new Color(0.96f, 0.56f, 0.18f, 0.62f),
                        VortexColorA = new Color(1.00f, 0.82f, 0.32f, 0.92f),
                        VortexColorB = new Color(1.00f, 0.54f, 0.14f, 0.96f),
                        BrazierParticleA = new Color(1.00f, 0.94f, 0.62f, 1f),
                        BrazierParticleB = new Color(1.00f, 0.68f, 0.18f, 1f)
                    };

                case StageTheme.CrimsonEclipsePalace:
                    return new StageBiomePalette
                    {
                        FogColor = new Color(0.157f, 0.063f, 0.110f, 1f),          // #28101C vivid ruby fog
                        FogDensity = 0.0072f,
                        AmbientColor = new Color(0.285f, 0.135f, 0.205f, 1f),      // Deep crimson-plum (#492234)
                        MoonColor = new Color(1.000f, 0.549f, 0.620f, 1f),         // #FF8C9E dramatic scarlet-violet royal lighting
                        MoonIntensity = 1.72f,
                        BrazierColor = new Color(1.00f, 0.24f, 0.26f, 1f),
                        RoseLightColor = new Color(1.00f, 0.14f, 0.38f, 1f),
                        FloorTint = new Color(0.92f, 0.72f, 0.82f, 1f),
                        OuterEarthColor = new Color(0.190f, 0.080f, 0.135f, 1f),
                        RuneCalmColor = new Color(1.95f, 0.18f, 0.40f, 0.86f),
                        RunePulseColor = new Color(2.45f, 0.42f, 0.78f, 0.98f),
                        AvenueBaseColor = new Color(0.62f, 0.12f, 0.28f, 1f),
                        AvenueEmitColor = new Color(1.00f, 0.22f, 0.46f, 1f),
                        StainedGlassColor = new Color(0.88f, 0.10f, 0.30f, 1f),
                        StainedGlassEmitColor = new Color(1.00f, 0.18f, 0.44f, 1f),
                        BrazierCoreColor = new Color(1.00f, 0.52f, 0.56f, 1f),
                        BrazierOuterColor = new Color(1.00f, 0.14f, 0.26f, 1f),
                        BrazierPoolColor = new Color(1.90f, 0.20f, 0.34f, 0.88f),
                        RoseFloorSpillColor = new Color(1.95f, 0.18f, 0.46f, 0.70f),
                        AshColorA = new Color(1.00f, 0.36f, 0.50f, 0.82f),
                        AshColorB = new Color(1.00f, 0.18f, 0.26f, 0.94f),
                        RainColorA = new Color(1.00f, 0.20f, 0.34f, 0.90f),
                        RainColorB = new Color(0.92f, 0.08f, 0.22f, 0.74f),
                        SplashColorA = new Color(1.00f, 0.26f, 0.40f, 0.86f),
                        SplashColorB = new Color(0.96f, 0.10f, 0.26f, 0.70f),
                        VortexColorA = new Color(1.00f, 0.16f, 0.32f, 0.94f),
                        VortexColorB = new Color(1.00f, 0.36f, 0.62f, 0.98f),
                        BrazierParticleA = new Color(1.00f, 0.58f, 0.44f, 1f),
                        BrazierParticleB = new Color(1.00f, 0.14f, 0.26f, 1f)
                    };

                default: // StageTheme.MoonlitCathedral (Stage 1)
                    return new StageBiomePalette
                    {
                        FogColor = NormalFogColor,                                 // #1C1B30 rich violet-slate fog
                        FogDensity = 0.0068f,
                        AmbientColor = NormalAmbientColor,                         // (0.32, 0.30, 0.44) bright twilight lavender-indigo
                        MoonColor = NormalMoonColor,                               // #A4C2FF vibrant twilight indigo-blue moonlight
                        MoonIntensity = 1.65f,
                        BrazierColor = NormalBrazierColor,
                        RoseLightColor = NormalRoseLightColor,
                        FloorTint = new Color(0.84f, 0.84f, 0.96f, 1f),
                        OuterEarthColor = new Color(0.135f, 0.125f, 0.205f, 1f),
                        RuneCalmColor = new Color(1.38f, 0.22f, 0.42f, 0.78f),
                        RunePulseColor = new Color(1.95f, 0.42f, 0.62f, 0.92f),
                        AvenueBaseColor = new Color(0.28f, 0.42f, 0.72f, 1f),
                        AvenueEmitColor = new Color(0.38f, 0.72f, 1.00f, 1f),
                        StainedGlassColor = new Color(0.68f, 0.12f, 0.26f, 1f),
                        StainedGlassEmitColor = new Color(0.96f, 0.16f, 0.34f, 1f),
                        BrazierCoreColor = MaterialPalette.HolyGoldColor,
                        BrazierOuterColor = MaterialPalette.BrimstoneOrangeColor,
                        BrazierPoolColor = new Color(1.68f, 0.44f, 0.12f, 0.82f),
                        RoseFloorSpillColor = new Color(1.60f, 0.22f, 0.40f, 0.64f),
                        AshColorA = new Color(0.70f, 0.72f, 0.92f, 0.72f),
                        AshColorB = new Color(1.00f, 0.58f, 0.22f, 0.88f),
                        RainColorA = new Color(1.00f, 0.26f, 0.40f, 0.84f),
                        RainColorB = new Color(0.88f, 0.12f, 0.26f, 0.66f),
                        SplashColorA = new Color(1.00f, 0.32f, 0.44f, 0.80f),
                        SplashColorB = new Color(0.92f, 0.14f, 0.28f, 0.62f),
                        VortexColorA = new Color(1.00f, 0.24f, 0.36f, 0.90f),
                        VortexColorB = new Color(1.00f, 0.68f, 0.24f, 0.95f),
                        BrazierParticleA = MaterialPalette.HolyGoldColor,
                        BrazierParticleB = MaterialPalette.BrimstoneOrangeColor
                    };
            }
        }

        private static StageBiomePalette LerpPalette(StageBiomePalette a, StageBiomePalette b, float t)
        {
            return new StageBiomePalette
            {
                FogColor = Color.Lerp(a.FogColor, b.FogColor, t),
                FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t),
                AmbientColor = Color.Lerp(a.AmbientColor, b.AmbientColor, t),
                MoonColor = Color.Lerp(a.MoonColor, b.MoonColor, t),
                MoonIntensity = Mathf.Lerp(a.MoonIntensity, b.MoonIntensity, t),
                BrazierColor = Color.Lerp(a.BrazierColor, b.BrazierColor, t),
                RoseLightColor = Color.Lerp(a.RoseLightColor, b.RoseLightColor, t),
                FloorTint = Color.Lerp(a.FloorTint, b.FloorTint, t),
                OuterEarthColor = Color.Lerp(a.OuterEarthColor, b.OuterEarthColor, t),
                RuneCalmColor = Color.Lerp(a.RuneCalmColor, b.RuneCalmColor, t),
                RunePulseColor = Color.Lerp(a.RunePulseColor, b.RunePulseColor, t),
                AvenueBaseColor = Color.Lerp(a.AvenueBaseColor, b.AvenueBaseColor, t),
                AvenueEmitColor = Color.Lerp(a.AvenueEmitColor, b.AvenueEmitColor, t),
                StainedGlassColor = Color.Lerp(a.StainedGlassColor, b.StainedGlassColor, t),
                StainedGlassEmitColor = Color.Lerp(a.StainedGlassEmitColor, b.StainedGlassEmitColor, t),
                BrazierCoreColor = Color.Lerp(a.BrazierCoreColor, b.BrazierCoreColor, t),
                BrazierOuterColor = Color.Lerp(a.BrazierOuterColor, b.BrazierOuterColor, t),
                BrazierPoolColor = Color.Lerp(a.BrazierPoolColor, b.BrazierPoolColor, t),
                RoseFloorSpillColor = Color.Lerp(a.RoseFloorSpillColor, b.RoseFloorSpillColor, t),
                AshColorA = Color.Lerp(a.AshColorA, b.AshColorA, t),
                AshColorB = Color.Lerp(a.AshColorB, b.AshColorB, t),
                RainColorA = Color.Lerp(a.RainColorA, b.RainColorA, t),
                RainColorB = Color.Lerp(a.RainColorB, b.RainColorB, t),
                SplashColorA = Color.Lerp(a.SplashColorA, b.SplashColorA, t),
                SplashColorB = Color.Lerp(a.SplashColorB, b.SplashColorB, t),
                VortexColorA = Color.Lerp(a.VortexColorA, b.VortexColorA, t),
                VortexColorB = Color.Lerp(a.VortexColorB, b.VortexColorB, t),
                BrazierParticleA = Color.Lerp(a.BrazierParticleA, b.BrazierParticleA, t),
                BrazierParticleB = Color.Lerp(a.BrazierParticleB, b.BrazierParticleB, t)
            };
        }

        private void CreateOwnedArenaMaterials()
        {
            StageBiomePalette initial = GetThemePalette(CurrentTheme);
            Texture2D radialGlow = MaterialPalette.GetRadialGlowTexture();

            _avenueRuneMat = MaterialPalette.CreateEmissiveMaterial(
                initial.AvenueBaseColor,
                initial.AvenueEmitColor,
                1.05f,
                0.20f,
                0.65f);
            _avenueRuneMat.name = "Arena_AvenueRuneInlay";

            _brazierCoreMat = MaterialPalette.CreateEmissiveMaterial(
                initial.BrazierCoreColor,
                initial.BrazierCoreColor,
                2.55f,
                0.15f,
                0.65f);
            _brazierCoreMat.name = "Arena_BrazierCoreFlame";

            _brazierOuterMat = MaterialPalette.CreateEmissiveMaterial(
                initial.BrazierOuterColor,
                initial.BrazierOuterColor,
                2.45f,
                0.10f,
                0.50f);
            _brazierOuterMat.name = "Arena_BrazierOuterFlame";

            _brazierFloorGlowMat = MaterialPalette.CreateTransparentTexturedMaterial(
                initial.BrazierPoolColor,
                radialGlow,
                true);
            _brazierFloorGlowMat.name = "Arena_BrazierFloorGlow";
            _brazierFloorGlowMat.renderQueue = 2996;

            _roseFloorSpillMat = MaterialPalette.CreateTransparentTexturedMaterial(
                initial.RoseFloorSpillColor,
                radialGlow,
                true);
            _roseFloorSpillMat.name = "Arena_RoseFloorSpill";
            _roseFloorSpillMat.renderQueue = 2996;
        }

        private void DestroyOwnedMaterials()
        {
            if (_avenueRuneMat != null) { Destroy(_avenueRuneMat); _avenueRuneMat = null; }
            if (_brazierFloorGlowMat != null) { Destroy(_brazierFloorGlowMat); _brazierFloorGlowMat = null; }
            if (_roseFloorSpillMat != null) { Destroy(_roseFloorSpillMat); _roseFloorSpillMat = null; }
            if (_brazierCoreMat != null) { Destroy(_brazierCoreMat); _brazierCoreMat = null; }
            if (_brazierOuterMat != null) { Destroy(_brazierOuterMat); _brazierOuterMat = null; }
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
                    float hitDist = Mathf.Clamp(-camPos.y / camFwd.y, 0f, 96f);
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
        // ARCHITECTURAL BUILDERS (110m x 110m GOTHIC COURTYARD)
        // =====================================================================

        private void BuildCourtyardFloor()
        {
            Transform floorGroup = CreateGroup("FloorGroup");

            if (MaterialPalette.CrackedFloorStone != null)
            {
                MaterialPalette.CrackedFloorStone.mainTextureScale = new Vector2(28f, 28f);
            }

            // Main playable 110m x 110m weathered cobblestone courtyard strictly at y = 0 (receives crisp directional shadows!)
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

            // Vast 220m x 220m outer crypt apron extending past walls so wide camera never reveals empty void
            GameObject outerGround = ProceduralMeshFactory.CreatePart(
                "OuterCryptGround",
                PrimitiveType.Quad,
                floorGroup,
                new Vector3(0f, -0.06f, 0f),
                new Vector3(90f, 0f, 0f),
                new Vector3(ArenaHalfSize * 4f, ArenaHalfSize * 4f, 1f),
                MaterialPalette.OuterEarth,
                false);
            EnableFloorShadowReceiving(outerGround);

            // Recessed obsidian stone cross-walkways radiating N/S/E/W across the full 110m courtyard
            float walkwaySpan = (ArenaHalfSize - 2f) * 2f; // 106m
            GameObject walkNS = ProceduralMeshFactory.CreatePart(
                "WalkwayNS",
                PrimitiveType.Cube,
                floorGroup,
                new Vector3(0f, -0.045f, 0f),
                Vector3.zero,
                new Vector3(4.4f, 0.10f, walkwaySpan),
                MaterialPalette.ObsidianStone,
                false);
            EnableFloorShadowReceiving(walkNS);

            GameObject walkEW = ProceduralMeshFactory.CreatePart(
                "WalkwayEW",
                PrimitiveType.Cube,
                floorGroup,
                new Vector3(0f, -0.046f, 0f),
                Vector3.zero,
                new Vector3(walkwaySpan, 0.10f, 4.4f),
                MaterialPalette.ObsidianStone,
                false);
            EnableFloorShadowReceiving(walkEW);

            // Crisp moonlit granite edge trim strips framing all 4 cardinal avenues
            float[] stripOffsets = new float[] { -2.28f, 2.28f };
            for (int i = 0; i < stripOffsets.Length; i++)
            {
                GameObject trimNS = ProceduralMeshFactory.CreatePart(
                    "WalkwayTrimNS_" + i,
                    PrimitiveType.Cube,
                    floorGroup,
                    new Vector3(stripOffsets[i], -0.040f, 0f),
                    Vector3.zero,
                    new Vector3(0.16f, 0.10f, walkwaySpan),
                    MaterialPalette.WeatheredGranite,
                    false);
                EnableFloorShadowReceiving(trimNS);

                GameObject trimEW = ProceduralMeshFactory.CreatePart(
                    "WalkwayTrimEW_" + i,
                    PrimitiveType.Cube,
                    floorGroup,
                    new Vector3(0f, -0.041f, stripOffsets[i]),
                    Vector3.zero,
                    new Vector3(walkwaySpan, 0.10f, 0.16f),
                    MaterialPalette.WeatheredGranite,
                    false);
                EnableFloorShadowReceiving(trimEW);
            }

            // Glowing recessed rune avenue inlays radiating N/S/E/W from Center Sanctum Sigil for instant spatial orientation
            BuildCardinalRuneAvenues(floorGroup);
        }

        private void BuildCardinalRuneAvenues(Transform floorGroup)
        {
            Transform runeGroup = CreateGroup("CardinalRuneAvenues", floorGroup);

            // Inner segments (r = 6.4 -> 21.6) and outer segments (r = 26.4 -> 50.6) cleanly framing the ±24m cardinal braziers
            float[] segCenters = new float[] { 14.0f, 38.5f };
            float[] segLengths = new float[] { 15.2f, 24.2f };

            for (int dir = -1; dir <= 1; dir += 2)
            {
                for (int s = 0; s < segCenters.Length; s++)
                {
                    float c = dir * segCenters[s];
                    float len = segLengths[s];

                    ProceduralMeshFactory.CreatePart(
                        "RuneStripNS_" + dir + "_" + s,
                        PrimitiveType.Cube,
                        runeGroup,
                        new Vector3(0f, 0.008f, c),
                        Vector3.zero,
                        new Vector3(0.24f, 0.014f, len),
                        _avenueRuneMat,
                        false);

                    ProceduralMeshFactory.CreatePart(
                        "RuneStripEW_" + dir + "_" + s,
                        PrimitiveType.Cube,
                        runeGroup,
                        new Vector3(c, 0.008f, 0f),
                        Vector3.zero,
                        new Vector3(len, 0.014f, 0.24f),
                        _avenueRuneMat,
                        false);
                }

                // Glowing diamond wayfinder markers at ±14m and ±38.5m along N/S/E/W
                for (int m = 0; m < segCenters.Length; m++)
                {
                    float d = dir * segCenters[m];
                    ProceduralMeshFactory.CreatePart(
                        "WayfinderNS_" + dir + "_" + m,
                        PrimitiveType.Cube,
                        runeGroup,
                        new Vector3(0f, 0.010f, d),
                        new Vector3(0f, 45f, 0f),
                        new Vector3(0.95f, 0.016f, 0.95f),
                        _avenueRuneMat,
                        false);

                    ProceduralMeshFactory.CreatePart(
                        "WayfinderEW_" + dir + "_" + m,
                        PrimitiveType.Cube,
                        runeGroup,
                        new Vector3(d, 0.010f, 0f),
                        new Vector3(0f, 45f, 0f),
                        new Vector3(0.95f, 0.016f, 0.95f),
                        _avenueRuneMat,
                        false);
                }

                // Ornamental glowing rune halos inlaid around the 4 cardinal braziers at (±24, 0) & (0, ±24)
                Mesh plazaRing = ProceduralMeshFactory.CreateRingMesh(2.05f, 2.30f, 24);
                ProceduralMeshFactory.CreateMeshPart("BrazierPlazaRingNS_" + dir, plazaRing, runeGroup, new Vector3(0f, 0.012f, dir * 24f), Vector3.zero, Vector3.one, _avenueRuneMat, false);
                ProceduralMeshFactory.CreateMeshPart("BrazierPlazaRingEW_" + dir, plazaRing, runeGroup, new Vector3(dir * 24f, 0.012f, 0f), Vector3.zero, Vector3.one, _avenueRuneMat, false);
            }
        }

        private void BuildCenterSanctumSigil()
        {
            Transform sanctumGroup = CreateGroup("CenterSanctumSigil");

            // Grand concentric sculpted obsidian + antique-gold inlaid stone rings
            GameObject outerRing = ProceduralMeshFactory.CreateMeshPart(
                "OuterStoneRing",
                ProceduralMeshFactory.CreateRingMesh(5.35f, 6.15f, 44),
                sanctumGroup,
                new Vector3(0f, 0.012f, 0f),
                Vector3.zero,
                Vector3.one,
                MaterialPalette.ObsidianStone,
                false);
            EnableFloorShadowReceiving(outerRing);

            GameObject goldRing = ProceduralMeshFactory.CreateMeshPart(
                "GoldInlayRing",
                ProceduralMeshFactory.CreateRingMesh(5.18f, 5.36f, 44),
                sanctumGroup,
                new Vector3(0f, 0.016f, 0f),
                Vector3.zero,
                Vector3.one,
                MaterialPalette.AntiqueGold,
                false);
            EnableFloorShadowReceiving(goldRing);

            // Glowing procedural HDR Sanctum rune floor decal
            GameObject runeDecal = ProceduralMeshFactory.CreateGroundDecal(
                "BloodEclipseRuneDecal",
                sanctumGroup,
                10.6f,
                0.020f,
                MaterialPalette.SanctumRuneFloor);
            _sanctumRuneDecalTransform = runeDecal.transform;
        }

        private void BuildCathedralNavePillars()
        {
            Transform pillarsGroup = CreateGroup("CathedralNavePillars");

            // 8 Nave Ruin Pillars: inner ring (±16, ±16) + outer ring (±34, ±34), obstacle radius 1.45f
            Vector3[] positions = new Vector3[]
            {
                // Inner ring
                new Vector3(-16f, 0f,  16f),
                new Vector3( 16f, 0f,  16f),
                new Vector3(-16f, 0f, -16f),
                new Vector3( 16f, 0f, -16f),
                // Outer ring
                new Vector3(-34f, 0f,  34f),
                new Vector3( 34f, 0f,  34f),
                new Vector3(-34f, 0f, -34f),
                new Vector3( 34f, 0f, -34f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                Vector3 pos = positions[i];
                _obstacles.Add(new ArenaObstacle(pos, 1.45f, "CathedralPillar_" + i));

                Transform pRoot = CreateGroup("Pillar_" + i, pillarsGroup);
                pRoot.localPosition = pos;

                // Ground ambient contact shadow anchoring each column
                ProceduralMeshFactory.CreateGroundDecal("PillarBaseShadow", pRoot, 4.15f, 0.014f, MaterialPalette.ShadowDecal);

                // Stepped obsidian & weathered granite plinth base
                ProceduralMeshFactory.CreatePart("PlinthLower", PrimitiveType.Cube, pRoot, new Vector3(0f, 0.26f, 0f), Vector3.zero, new Vector3(2.65f, 0.52f, 2.65f), MaterialPalette.ObsidianStone);
                ProceduralMeshFactory.CreatePart("PlinthUpper", PrimitiveType.Cube, pRoot, new Vector3(0f, 0.76f, 0f), Vector3.zero, new Vector3(2.16f, 0.50f, 2.16f), MaterialPalette.WeatheredGranite);

                // Tall ribbed Gothic column (South-side pillars slightly shorter for crystal-clear camera sightlines)
                bool isNorth = pos.z > 0f;
                bool isOuter = i >= 4;
                float shaftH = isNorth ? (isOuter ? 9.2f : 8.4f) : (isOuter ? 7.2f : 6.4f);
                ProceduralMeshFactory.CreatePart("CoreShaft", PrimitiveType.Cylinder, pRoot, new Vector3(0f, 1.00f + shaftH * 0.5f, 0f), Vector3.zero, new Vector3(1.62f, shaftH * 0.5f, 1.62f), MaterialPalette.WeatheredGranite);

                // 4 protruding gothic colonnette ribs
                Vector3[] ribOffsets = new Vector3[]
                {
                    new Vector3( 0.80f, 0f, 0f),
                    new Vector3(-0.80f, 0f, 0f),
                    new Vector3(0f, 0f,  0.80f),
                    new Vector3(0f, 0f, -0.80f)
                };
                for (int r = 0; r < ribOffsets.Length; r++)
                {
                    ProceduralMeshFactory.CreatePart(
                        "Rib_" + r,
                        PrimitiveType.Cylinder,
                        pRoot,
                        new Vector3(ribOffsets[r].x, 1.00f + shaftH * 0.5f, ribOffsets[r].z),
                        Vector3.zero,
                        new Vector3(0.38f, shaftH * 0.5f, 0.38f),
                        MaterialPalette.ObsidianStone);
                }

                // Mid-shaft iron band & antique gold trim collar
                ProceduralMeshFactory.CreatePart("IronBandMid", PrimitiveType.Cylinder, pRoot, new Vector3(0f, 3.7f, 0f), Vector3.zero, new Vector3(2.00f, 0.14f, 2.00f), MaterialPalette.AgedIron);
                ProceduralMeshFactory.CreatePart("GoldRingMid", PrimitiveType.Cylinder, pRoot, new Vector3(0f, 3.96f, 0f), Vector3.zero, new Vector3(1.88f, 0.065f, 1.88f), MaterialPalette.AntiqueGold);

                // Flared Gothic capital + broken ruined arch springer
                float topY = 1.00f + shaftH;
                ProceduralMeshFactory.CreateMeshPart("Capital", ProceduralMeshFactory.GetConeMesh(0.92f, 1.42f, 1.00f, 8), pRoot, new Vector3(0f, topY + 0.45f, 0f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);
                ProceduralMeshFactory.CreatePart("RuinedCapStone", PrimitiveType.Cube, pRoot, new Vector3(0f, topY + 1.08f, 0f), new Vector3(0f, i * 25f, 0f), new Vector3(2.50f, 0.38f, 2.50f), MaterialPalette.ObsidianStone);

                // Pointed broken spire fragment on top
                ProceduralMeshFactory.CreateMeshPart("BrokenSpire", ProceduralMeshFactory.GetConeMesh(0.48f, 0.08f, 1.65f, 5), pRoot, new Vector3(0.48f * (i % 2 == 0 ? 1 : -1), topY + 1.92f, 0.25f), new Vector3(8f, i * 40f, -6f), Vector3.one, MaterialPalette.WeatheredGranite);

                // Hanging iron wall sconce facing courtyard center with HDR biome-tinted flame crystal
                Vector3 toCenter = new Vector3(-pos.x, 0f, -pos.z).normalized;
                Vector3 sconcePos = toCenter * 1.24f + new Vector3(0f, 3.55f, 0f);
                ProceduralMeshFactory.CreatePart("SconceBracket", PrimitiveType.Cube, pRoot, sconcePos, Vector3.zero, new Vector3(0.34f, 0.16f, 0.34f), MaterialPalette.AgedIron);
                ProceduralMeshFactory.CreateMeshPart("SconceLantern", ProceduralMeshFactory.CreateCrystalMesh(0.20f, 0.46f, 6), pRoot, sconcePos + new Vector3(0f, 0.30f, 0f), Vector3.zero, Vector3.one, _brazierOuterMat, false);
            }
        }

        private void BuildCourtyardBraziers()
        {
            Transform braziersGroup = CreateGroup("CourtyardBraziers");

            // 8 Roaring Iron Fire Braziers across cardinal (±24, 0), (0, ±24) & diagonal lanes (±38, ±22)
            Vector3[] positions = new Vector3[]
            {
                new Vector3(-24f, 0f,   0f),
                new Vector3( 24f, 0f,   0f),
                new Vector3(  0f, 0f,  24f),
                new Vector3(  0f, 0f, -24f),
                new Vector3(-38f, 0f,  22f),
                new Vector3( 38f, 0f,  22f),
                new Vector3(-38f, 0f, -22f),
                new Vector3( 38f, 0f, -22f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                Vector3 pos = positions[i];
                _obstacles.Add(new ArenaObstacle(pos, 1.15f, "FireBrazier_" + i));

                Transform bRoot = CreateGroup("Brazier_" + i, braziersGroup);
                bRoot.localPosition = pos;

                // Ground contact shadow + warm biome-tinted HDR firelight floor pool decal
                ProceduralMeshFactory.CreateGroundDecal("BrazierPlinthShadow", bRoot, 3.1f, 0.014f, MaterialPalette.ShadowDecal);
                ProceduralMeshFactory.CreateGroundDecal("BrazierFireGlowPool", bRoot, 6.8f, 0.018f, _brazierFloorGlowMat);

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
                ProceduralMeshFactory.CreatePart("GlowingCoals", PrimitiveType.Sphere, bRoot, new Vector3(0f, 1.84f, 0f), Vector3.zero, new Vector3(1.62f, 0.48f, 1.62f), _brazierOuterMat, false);

                // Roaring 7-Tongue 3D Procedural Flame Crown (HDR Bloom Ready & biome-tinted!)
                Transform flameRoot = CreateGroup("FlameRoot", bRoot);
                flameRoot.localPosition = new Vector3(0f, 1.92f, 0f);
                _brazierFlameRoots.Add(flameRoot);

                ProceduralMeshFactory.CreateMeshPart("CenterMainFlame", ProceduralMeshFactory.GetConeMesh(0.54f, 0.02f, 1.96f, 7), flameRoot, new Vector3(0f, 0.90f, 0f), Vector3.zero, Vector3.one, _brazierCoreMat, false);
                ProceduralMeshFactory.CreateMeshPart("InnerCoreFlame", ProceduralMeshFactory.GetConeMesh(0.34f, 0.02f, 1.28f, 6), flameRoot, new Vector3(0f, 0.56f, 0f), new Vector3(0f, 25f, 0f), Vector3.one, _brazierCoreMat, false);
                ProceduralMeshFactory.CreateMeshPart("BrimstoneTongueA", ProceduralMeshFactory.GetConeMesh(0.38f, 0.02f, 1.50f, 6), flameRoot, new Vector3(0.27f, 0.62f, 0.16f), new Vector3(11f, 0f, -15f), Vector3.one, _brazierOuterMat, false);
                ProceduralMeshFactory.CreateMeshPart("BrimstoneTongueB", ProceduralMeshFactory.GetConeMesh(0.36f, 0.02f, 1.44f, 6), flameRoot, new Vector3(-0.26f, 0.58f, 0.18f), new Vector3(10f, 0f, 15f), Vector3.one, _brazierOuterMat, false);
                ProceduralMeshFactory.CreateMeshPart("BrimstoneTongueC", ProceduralMeshFactory.GetConeMesh(0.34f, 0.02f, 1.36f, 5), flameRoot, new Vector3(0.04f, 0.54f, -0.28f), new Vector3(-15f, 0f, -4f), Vector3.one, _brazierOuterMat, false);
                ProceduralMeshFactory.CreateMeshPart("CrimsonLickA", ProceduralMeshFactory.GetConeMesh(0.30f, 0.015f, 1.20f, 5), flameRoot, new Vector3(-0.24f, 0.48f, -0.20f), new Vector3(-13f, 0f, 14f), Vector3.one, MaterialPalette.BloodGlow, false);
                ProceduralMeshFactory.CreateMeshPart("CrimsonLickB", ProceduralMeshFactory.GetConeMesh(0.28f, 0.015f, 1.16f, 5), flameRoot, new Vector3(0.25f, 0.46f, -0.19f), new Vector3(-12f, 0f, -14f), Vector3.one, MaterialPalette.BloodGlow, false);

                // Bright high-contrast warm PointLight (range = 20f) illuminating the wide 110m courtyard
                GameObject lightObj = new GameObject("BrazierLight_" + i);
                lightObj.transform.SetParent(bRoot, false);
                lightObj.transform.localPosition = new Vector3(0f, 3.25f, 0f);
                Light pt = lightObj.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.renderMode = LightRenderMode.ForcePixel;
                pt.color = NormalBrazierColor;
                pt.range = 20f;
                pt.intensity = 3.6f;
                pt.shadows = LightShadows.None;
                _brazierLights.Add(pt);

                // Rising roaring flame & spark fountain
                ParticleSystem firePs = CreateBrazierParticleSystem(bRoot, new Vector3(0f, 2.02f, 0f));
                _brazierParticles.Add(firePs);
            }
        }

        private void BuildNorthCathedralFacade()
        {
            Transform northGroup = CreateGroup("NorthCathedralFacade");

            // Base retaining wall spanning the entire 110m North perimeter (z = +55.8)
            ProceduralMeshFactory.CreatePart("NorthWallBase", PrimitiveType.Cube, northGroup, new Vector3(0f, 2.4f, ArenaHalfSize + 0.8f), Vector3.zero, new Vector3(ArenaHalfSize * 2f + 2f, 4.8f, 1.8f), MaterialPalette.WallStone);

            // Raised ruined altar platform in front of central archway (recessed outside PlayableHalfSize = 53.0)
            ProceduralMeshFactory.CreatePart("AltarStep", PrimitiveType.Cube, northGroup, new Vector3(0f, 0.35f, ArenaHalfSize - 0.15f), Vector3.zero, new Vector3(14.0f, 0.70f, 1.8f), MaterialPalette.ObsidianStone);

            // 5 Grand Gothic Pointed Arches spanning the majestic 110m North Facade
            Mesh centerArchMesh = ProceduralMeshFactory.CreateGothicArchMesh(13.0f, 14.2f, 2.2f);
            Mesh innerArchMesh = ProceduralMeshFactory.CreateGothicArchMesh(9.6f, 11.2f, 2.0f);
            Mesh outerArchMesh = ProceduralMeshFactory.CreateGothicArchMesh(8.8f, 9.8f, 1.8f);

            ProceduralMeshFactory.CreateMeshPart("CenterCathedralArch", centerArchMesh, northGroup, new Vector3(0f, 0f, ArenaHalfSize + 0.6f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);
            ProceduralMeshFactory.CreateMeshPart("WestInnerArch", innerArchMesh, northGroup, new Vector3(-16.5f, 0f, ArenaHalfSize + 0.6f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);
            ProceduralMeshFactory.CreateMeshPart("EastInnerArch", innerArchMesh, northGroup, new Vector3(16.5f, 0f, ArenaHalfSize + 0.6f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);
            ProceduralMeshFactory.CreateMeshPart("WestOuterArch", outerArchMesh, northGroup, new Vector3(-34.5f, 0f, ArenaHalfSize + 0.6f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);
            ProceduralMeshFactory.CreateMeshPart("EastOuterArch", outerArchMesh, northGroup, new Vector3(34.5f, 0f, ArenaHalfSize + 0.6f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);

            // Tall intermediate stone buttresses & spires anchoring the 110m North Facade
            float[] northButtressXs = new float[] { -45.5f, -25.5f, 25.5f, 45.5f };
            for (int b = 0; b < northButtressXs.Length; b++)
            {
                float bx = northButtressXs[b];
                float bh = (Mathf.Abs(bx) > 35f) ? 8.2f : 9.4f;
                ProceduralMeshFactory.CreatePart("NorthButtress_" + b, PrimitiveType.Cube, northGroup, new Vector3(bx, bh * 0.5f, ArenaHalfSize + 0.45f), Vector3.zero, new Vector3(2.6f, bh, 2.5f), MaterialPalette.WeatheredGranite);
                ProceduralMeshFactory.CreateMeshPart("NorthSpire_" + b, ProceduralMeshFactory.GetConeMesh(0.95f, 0.08f, 2.8f, 4), northGroup, new Vector3(bx, bh + 1.4f, ArenaHalfSize + 0.45f), new Vector3(0f, 45f, 0f), Vector3.one, MaterialPalette.ObsidianStone);
            }

            // Twin glowing stained-glass lancet panes inside inner flanking arches
            for (int side = -1; side <= 1; side += 2)
            {
                ProceduralMeshFactory.CreatePart(
                    "FlankLancetGlass_" + side,
                    PrimitiveType.Cube,
                    northGroup,
                    new Vector3(side * 16.5f, 6.2f, ArenaHalfSize + 0.65f),
                    Vector3.zero,
                    new Vector3(1.65f, 4.4f, 0.22f),
                    MaterialPalette.StainedGlassCrimson,
                    false);
            }

            // Grand Shattered Gothic Rose Window frame nestled inside Center Cathedral Arch
            Transform roseRoot = CreateGroup("RoseWindowFrame", northGroup);
            roseRoot.localPosition = new Vector3(0f, 8.4f, ArenaHalfSize + 0.6f);

            ProceduralMeshFactory.CreateMeshPart("RoseOuterRing", ProceduralMeshFactory.CreateDoubleSidedRingMesh(2.35f, 2.90f, 28), roseRoot, Vector3.zero, new Vector3(-90f, 0f, 0f), Vector3.one, MaterialPalette.ObsidianStone);
            ProceduralMeshFactory.CreateMeshPart("RoseInnerRing", ProceduralMeshFactory.CreateDoubleSidedRingMesh(0.84f, 1.15f, 20), roseRoot, Vector3.zero, new Vector3(-90f, 0f, 0f), Vector3.one, MaterialPalette.AntiqueGold);
            ProceduralMeshFactory.CreatePart("RoseCenterJewel", PrimitiveType.Sphere, roseRoot, new Vector3(0f, 0f, 0.08f), Vector3.zero, new Vector3(1.12f, 1.12f, 0.26f), MaterialPalette.StainedGlassCrimson, false);

            // Radial stone tracery spokes & HDR glowing stained-glass shards
            for (int s = 0; s < 8; s++)
            {
                float angleDeg = s * 45f;
                ProceduralMeshFactory.CreatePart("RoseSpoke_" + s, PrimitiveType.Cube, roseRoot, Vector3.zero, new Vector3(0f, 0f, angleDeg), new Vector3(0.25f, 5.1f, 0.38f), MaterialPalette.ObsidianStone);

                // Leave 2 sectors broken/empty for ruined aesthetic
                if (s != 1 && s != 5)
                {
                    float rad = (angleDeg + 22.5f) * Mathf.Deg2Rad;
                    Vector3 shardPos = new Vector3(Mathf.Cos(rad) * 1.70f, Mathf.Sin(rad) * 1.70f, 0.1f);
                    ProceduralMeshFactory.CreatePart("StainedShard_" + s, PrimitiveType.Cube, roseRoot, shardPos, new Vector3(0f, 0f, angleDeg + 22.5f), new Vector3(1.10f, 0.72f, 0.16f), MaterialPalette.StainedGlassCrimson, false);
                }
            }

            // Rose-Window Spot God-Light spilling down across the North Altar & Courtyard
            GameObject roseSpotObj = new GameObject("RoseWindowCrimsonSpotLight");
            roseSpotObj.transform.SetParent(northGroup, false);
            roseSpotObj.transform.localPosition = new Vector3(0f, 8.6f, ArenaHalfSize + 0.25f);
            roseSpotObj.transform.localRotation = Quaternion.Euler(34f, 180f, 0f);
            _roseWindowLight = roseSpotObj.AddComponent<Light>();
            _roseWindowLight.type = LightType.Spot;
            _roseWindowLight.renderMode = LightRenderMode.ForcePixel;
            _roseWindowLight.spotAngle = 72f;
            _roseWindowLight.range = 38f;
            _roseWindowLight.color = NormalRoseLightColor;
            _roseWindowLight.intensity = 4.2f;
            _roseWindowLight.shadows = LightShadows.None;

            // Ruined Altar Arch under-glow PointLight + biome-tinted stained-glass floor light spill decal
            GameObject altarPtObj = new GameObject("NorthAltarCrimsonPointLight");
            altarPtObj.transform.SetParent(northGroup, false);
            altarPtObj.transform.localPosition = new Vector3(0f, 3.0f, ArenaHalfSize - 0.35f);
            _altarArchLight = altarPtObj.AddComponent<Light>();
            _altarArchLight.type = LightType.Point;
            _altarArchLight.renderMode = LightRenderMode.ForcePixel;
            _altarArchLight.range = 20f;
            _altarArchLight.color = NormalRoseLightColor;
            _altarArchLight.intensity = 2.6f;
            _altarArchLight.shadows = LightShadows.None;

            ProceduralMeshFactory.CreatePart(
                "RoseWindowFloorSpill",
                PrimitiveType.Quad,
                northGroup,
                new Vector3(0f, 0.017f, ArenaHalfSize - 7.5f),
                new Vector3(90f, 0f, 0f),
                new Vector3(15.5f, 16.5f, 1f),
                _roseFloorSpillMat,
                false);

            // Twin Grand Corner Ruined Bell Towers at (-55.6, 0, +55.6) and (+55.6, 0, +55.6)
            BuildCornerTower(northGroup, new Vector3(-ArenaHalfSize - 0.6f, 0f, ArenaHalfSize + 0.6f), 17.5f, "NW_BellTower");
            BuildCornerTower(northGroup, new Vector3(ArenaHalfSize + 0.6f, 0f, ArenaHalfSize + 0.6f), 15.5f, "NE_BellTower");
        }

        private void BuildEastWestWalls()
        {
            Transform sidesGroup = CreateGroup("EastWestWalls");

            for (int side = -1; side <= 1; side += 2)
            {
                float wallX = side * (ArenaHalfSize + 0.7f);
                string prefix = side < 0 ? "West" : "East";

                // Continuous stone perimeter wall spanning full 110m depth
                ProceduralMeshFactory.CreatePart(prefix + "WallCore", PrimitiveType.Cube, sidesGroup, new Vector3(wallX, 2.4f, 0f), Vector3.zero, new Vector3(1.6f, 4.8f, ArenaHalfSize * 2f), MaterialPalette.WallStone);

                // Projecting stone buttresses, broken spires & battlements every 9m from -45 to +45
                for (float z = -45f; z <= 45.1f; z += 9f)
                {
                    float h = 5.8f + ((Mathf.Abs(Mathf.RoundToInt(z)) % 2 == 0) ? 1.6f : 0.5f);
                    ProceduralMeshFactory.CreatePart(prefix + "Buttress_" + z, PrimitiveType.Cube, sidesGroup, new Vector3(wallX - side * 0.45f, h * 0.5f, z), Vector3.zero, new Vector3(2.4f, h, 2.3f), MaterialPalette.WeatheredGranite);
                    ProceduralMeshFactory.CreateMeshPart(prefix + "Spire_" + z, ProceduralMeshFactory.GetConeMesh(0.82f, 0.08f, 2.4f, 4), sidesGroup, new Vector3(wallX - side * 0.45f, h + 1.2f, z), new Vector3(0f, 45f, 0f), Vector3.one, MaterialPalette.ObsidianStone);

                    // Crenellations between buttresses
                    if (z < 44f)
                    {
                        ProceduralMeshFactory.CreatePart(prefix + "MerlonA_" + z, PrimitiveType.Cube, sidesGroup, new Vector3(wallX, 5.25f, z + 3.0f), Vector3.zero, new Vector3(1.65f, 0.95f, 1.45f), MaterialPalette.ObsidianStone);
                        ProceduralMeshFactory.CreatePart(prefix + "MerlonB_" + z, PrimitiveType.Cube, sidesGroup, new Vector3(wallX, 5.25f, z + 6.0f), Vector3.zero, new Vector3(1.65f, 0.95f, 1.45f), MaterialPalette.ObsidianStone);
                    }
                }
            }
        }

        private void BuildSouthSightlineWall()
        {
            Transform southGroup = CreateGroup("SouthSightlineWall");
            float wallZ = -ArenaHalfSize - 0.45f;

            // Low obsidian stone curb (0.95m tall) spanning full 110m so isometric camera sightlines are NEVER blocked!
            ProceduralMeshFactory.CreatePart("SouthStoneCurb", PrimitiveType.Cube, southGroup, new Vector3(0f, 0.475f, wallZ), Vector3.zero, new Vector3(ArenaHalfSize * 2f + 1.5f, 0.95f, 1.1f), MaterialPalette.ObsidianStone);

            // Low wrought-iron horizontal rails spanning full 110m
            ProceduralMeshFactory.CreatePart("SouthIronRailTop", PrimitiveType.Cube, southGroup, new Vector3(0f, 1.82f, wallZ), Vector3.zero, new Vector3(ArenaHalfSize * 2f, 0.08f, 0.08f), MaterialPalette.AgedIron);
            ProceduralMeshFactory.CreatePart("SouthIronRailMid", PrimitiveType.Cube, southGroup, new Vector3(0f, 1.25f, wallZ), Vector3.zero, new Vector3(ArenaHalfSize * 2f, 0.06f, 0.06f), MaterialPalette.AgedIron);

            // Spaced wrought-iron spearhead fence posts & stone gate piers across full 110m South perimeter
            for (float x = -52.5f; x <= 52.6f; x += 2.5f)
            {
                float absX = Mathf.Abs(x);
                if (Mathf.Abs(absX - 5.0f) < 0.2f || Mathf.Abs(absX - 22.5f) < 0.2f || Mathf.Abs(absX - 40.0f) < 0.2f)
                {
                    ProceduralMeshFactory.CreatePart("SouthPier_" + x, PrimitiveType.Cube, southGroup, new Vector3(x, 1.25f, wallZ), Vector3.zero, new Vector3(1.30f, 2.5f, 1.30f), MaterialPalette.WeatheredGranite);
                    ProceduralMeshFactory.CreateMeshPart("SouthPierCap_" + x, ProceduralMeshFactory.GetConeMesh(0.78f, 0.08f, 0.74f, 4), southGroup, new Vector3(x, 2.86f, wallZ), new Vector3(0f, 45f, 0f), Vector3.one, MaterialPalette.ObsidianStone);
                }
                else
                {
                    ProceduralMeshFactory.CreatePart("IronPicket_" + x, PrimitiveType.Cylinder, southGroup, new Vector3(x, 1.48f, wallZ), Vector3.zero, new Vector3(0.08f, 0.52f, 0.08f), MaterialPalette.AgedIron);
                    ProceduralMeshFactory.CreateMeshPart("IronSpear_" + x, ProceduralMeshFactory.GetConeMesh(0.09f, 0.01f, 0.30f, 4), southGroup, new Vector3(x, 2.06f, wallZ), Vector3.zero, Vector3.one, MaterialPalette.AntiqueGold);
                }
            }

            // Corner pedestals at SW and SE
            ProceduralMeshFactory.CreatePart("SW_CornerPier", PrimitiveType.Cube, southGroup, new Vector3(-ArenaHalfSize - 0.6f, 1.85f, wallZ), Vector3.zero, new Vector3(2.6f, 3.7f, 2.6f), MaterialPalette.WeatheredGranite);
            ProceduralMeshFactory.CreatePart("SE_CornerPier", PrimitiveType.Cube, southGroup, new Vector3(ArenaHalfSize + 0.6f, 1.85f, wallZ), Vector3.zero, new Vector3(2.6f, 3.7f, 2.6f), MaterialPalette.WeatheredGranite);
        }

        private void BuildExteriorCryptProps()
        {
            Transform cryptGroup = CreateGroup("ExteriorCryptGravestones");

            // 48 deterministic gothic graveyard silhouettes beyond all 4 walls fading smoothly into atmospheric biome fog
            float span = ArenaHalfSize - 3f;
            for (int i = 0; i < 48; i++)
            {
                float hashA = Mathf.Sin(i * 12.9898f) * 43758.5453f;
                float rA = hashA - Mathf.Floor(hashA);
                float hashB = Mathf.Sin(i * 78.233f) * 23421.631f;
                float rB = hashB - Mathf.Floor(hashB);

                Vector3 pos;
                int edge = i % 4;
                if (edge == 0) // West exterior
                    pos = new Vector3(-ArenaHalfSize - 4.0f - rA * 9.0f, 0f, Mathf.Lerp(-span, span, rB));
                else if (edge == 1) // East exterior
                    pos = new Vector3(ArenaHalfSize + 4.0f + rA * 9.0f, 0f, Mathf.Lerp(-span, span, rB));
                else if (edge == 2) // North ruins exterior
                    pos = new Vector3(Mathf.Lerp(-span, span, rB), 0f, ArenaHalfSize + 5.0f + rA * 8.0f);
                else // South graveyard foreground
                    pos = new Vector3(Mathf.Lerp(-span, span, rB), 0f, -ArenaHalfSize - 3.6f - rA * 7.0f);

                float tiltX = (rA - 0.5f) * 18f;
                float tiltZ = (rB - 0.5f) * 20f;
                float yaw = (rA * 70f) - 35f;

                if (i % 3 == 0)
                {
                    // Gothic Stone Cross
                    Transform crossRoot = CreateGroup("CryptCross_" + i, cryptGroup);
                    crossRoot.localPosition = pos;
                    crossRoot.localEulerAngles = new Vector3(tiltX, yaw, tiltZ);
                    ProceduralMeshFactory.CreatePart("CrossPost", PrimitiveType.Cube, crossRoot, new Vector3(0f, 1.25f, 0f), Vector3.zero, new Vector3(0.34f, 2.5f, 0.26f), MaterialPalette.GravestoneStone);
                    ProceduralMeshFactory.CreatePart("CrossBar", PrimitiveType.Cube, crossRoot, new Vector3(0f, 1.80f, 0f), Vector3.zero, new Vector3(1.26f, 0.30f, 0.26f), MaterialPalette.GravestoneStone);
                }
                else
                {
                    // Weathered Pointed Headstone
                    float h = 1.55f + rA * 1.25f;
                    Transform stoneRoot = CreateGroup("Gravestone_" + i, cryptGroup);
                    stoneRoot.localPosition = pos;
                    stoneRoot.localEulerAngles = new Vector3(tiltX, yaw, tiltZ);
                    ProceduralMeshFactory.CreatePart("Slab", PrimitiveType.Cube, stoneRoot, new Vector3(0f, h * 0.5f, 0f), Vector3.zero, new Vector3(1.00f, h, 0.30f), MaterialPalette.GravestoneStone);
                    ProceduralMeshFactory.CreateMeshPart("Gable", ProceduralMeshFactory.GetConeMesh(0.58f, 0.04f, 0.48f, 4), stoneRoot, new Vector3(0f, h + 0.24f, 0f), new Vector3(0f, 45f, 0f), new Vector3(1.28f, 1f, 0.38f), MaterialPalette.GravestoneStone);
                }
            }
        }

        private void BuildCornerTower(Transform parent, Vector3 pos, float height, string name)
        {
            Transform tower = CreateGroup(name, parent);
            tower.localPosition = pos;

            ProceduralMeshFactory.CreatePart("TowerShaft", PrimitiveType.Cube, tower, new Vector3(0f, height * 0.5f, 0f), Vector3.zero, new Vector3(5.6f, height, 5.6f), MaterialPalette.WallStone);
            ProceduralMeshFactory.CreatePart("TowerTrim", PrimitiveType.Cube, tower, new Vector3(0f, height - 0.6f, 0f), Vector3.zero, new Vector3(6.3f, 0.85f, 6.3f), MaterialPalette.ObsidianStone);
            ProceduralMeshFactory.CreateMeshPart("TowerSpire", ProceduralMeshFactory.GetConeMesh(3.15f, 0.14f, 6.4f, 4), tower, new Vector3(0f, height + 3.0f, 0f), new Vector3(0f, 45f, 0f), Vector3.one, MaterialPalette.ObsidianStone);
        }

        private void ConfigureLightingAndFog()
        {
            // Ensure Built-in RP renders dynamic courtyard braziers & rose-window lights per-pixel + crisp shadows across wide frustum
            if (QualitySettings.pixelLightCount < 8)
            {
                QualitySettings.pixelLightCount = 8;
            }
            if (QualitySettings.shadowDistance < 95f)
            {
                QualitySettings.shadowDistance = 95f;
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
            _moonLight.intensity = 1.65f;
            _moonLight.shadows = LightShadows.Soft;
            _moonLight.shadowStrength = 0.66f;
            _moonLight.shadowBias = 0.04f;
            _moonLight.shadowNormalBias = 0.4f;
            _moonLight.transform.rotation = Quaternion.Euler(BaseMoonPitch, BaseMoonYaw, 0f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = NormalFogColor;
            RenderSettings.fogDensity = 0.0068f;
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
            psObj.transform.localPosition = new Vector3(3.4f, 4.6f, 1.6f);

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.4f, 6.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.25f);
            main.maxParticles = 360;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.70f, 0.72f, 0.92f, 0.72f),
                new Color(1.00f, 0.58f, 0.22f, 0.88f));

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 42f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(46f, 9.0f, 34f);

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
                    new GradientColorKey(new Color(1.0f, 0.92f, 0.76f), 0f),
                    new GradientColorKey(Color.white, 0.45f),
                    new GradientColorKey(new Color(0.95f, 0.68f, 0.62f), 1f)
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
            psr.sharedMaterial = MaterialPalette.GetWeatherStreakMaterial(new Color(1.42f, 1.15f, 1.05f, 1f));
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            _ambientAshSystem = ps;
        }

        private void BuildCrimsonBloodRainLayer(Transform parent)
        {
            GameObject psObj = new GameObject("LayerB_CrimsonBloodRain");
            psObj.transform.SetParent(parent, false);
            psObj.transform.localPosition = new Vector3(4.2f, 16.5f, 2.0f);

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.useUnscaledTime = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.64f, 0.86f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.maxParticles = 520;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.26f, 0.40f, 0.84f),
                new Color(0.88f, 0.12f, 0.26f, 0.66f));

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(46f, 3.0f, 34f);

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
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(0.95f, 0.90f, 0.90f), 0.6f),
                    new GradientColorKey(new Color(0.85f, 0.72f, 0.75f), 1f)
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
            psr.sharedMaterial = MaterialPalette.GetWeatherStreakMaterial(new Color(1.45f, 1.25f, 1.25f, 0.95f));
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
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.54f);
            main.maxParticles = 180;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.32f, 0.44f, 0.80f),
                new Color(0.92f, 0.14f, 0.28f, 0.62f));

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(42f, 0.04f, 30f);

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
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(0.92f, 0.80f, 0.84f), 1f)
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
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.24f, 0.36f, 0.90f),
                new Color(1.00f, 0.68f, 0.24f, 0.95f));

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 15.0f;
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
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(1.0f, 0.90f, 0.78f), 0.45f),
                    new GradientColorKey(new Color(0.92f, 0.70f, 0.74f), 1f)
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
            psr.sharedMaterial = MaterialPalette.GetWeatherStreakMaterial(new Color(1.50f, 1.25f, 1.20f, 1f));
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
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(MaterialPalette.HolyGoldColor, MaterialPalette.BrimstoneOrangeColor);

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 30f;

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
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(1.0f, 0.88f, 0.72f), 0.45f),
                    new GradientColorKey(new Color(0.92f, 0.55f, 0.50f), 1f)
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
