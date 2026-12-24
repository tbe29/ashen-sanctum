using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    /// <summary>
    /// 100% procedural PCM audio synthesizer for all 14 Gothic dark-fantasy SFX
    /// and a seamless looping D-minor Cathedral Organ ambient drone + Boss intensity layer.
    /// Zero external audio files required; fully functional even when Time.timeScale == 0.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        public static ProceduralAudioManager Instance { get; private set; }

        private const int SampleRate = 44100;
        private const int SfxPoolSize = 10;

        private float _masterVolume = 0.75f;
        private float _sfxVolume = 0.85f;
        private float _ambientVolume = 0.32f;

        public float MasterVolume
        {
            get { return _masterVolume; }
            set
            {
                _masterVolume = Mathf.Clamp01(value);
                RefreshSourceVolumes();
            }
        }

        public float SfxVolume
        {
            get { return _sfxVolume; }
            set { _sfxVolume = Mathf.Clamp01(value); }
        }

        public float AmbientVolume
        {
            get { return _ambientVolume; }
            set
            {
                _ambientVolume = Mathf.Clamp01(value);
                RefreshSourceVolumes();
            }
        }

        public bool IsMuted { get; private set; }

        private readonly Dictionary<SfxType, AudioClip> _sfxClips = new Dictionary<SfxType, AudioClip>();
        private readonly Dictionary<SfxType, float> _lastPlayedTime = new Dictionary<SfxType, float>();

        private AudioSource[] _sfxPool;
        private int _sfxPoolCursor;

        private AudioClip _ambientDroneClip;
        private AudioClip _bossLayerClip;
        private AudioSource _ambientSource;
        private AudioSource _bossLayerSource;

        private bool _initialized;
        private bool _bossIntensityTarget;
        private float _bossIntensityBlend;

        private float _expComboPitch = 1.0f;
        private float _lastExpPickupTime = -10f;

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
            GameEvents.OnPlaySfx += HandlePlaySfx;
        }

        private void OnDisable()
        {
            GameEvents.OnPlaySfx -= HandlePlaySfx;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandlePlaySfx(SfxType type, float volumeScale)
        {
            PlaySfx(type, volumeScale);
        }

        public void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            EnsureAudioListenerExists();

            // Synthesize all 14 SfxType clips procedurally via PCM math
            _sfxClips[SfxType.Slash] = SynthesizeSlash();
            _sfxClips[SfxType.BoltCast] = SynthesizeBoltCast();
            _sfxClips[SfxType.Lightning] = SynthesizeLightning();
            _sfxClips[SfxType.FirePool] = SynthesizeFirePool();
            _sfxClips[SfxType.Hit] = SynthesizeHit();
            _sfxClips[SfxType.EnemyDeath] = SynthesizeEnemyDeath();
            _sfxClips[SfxType.PlayerHurt] = SynthesizePlayerHurt();
            _sfxClips[SfxType.Dash] = SynthesizeDash();
            _sfxClips[SfxType.ExpPickup] = SynthesizeExpPickup();
            _sfxClips[SfxType.LevelUp] = SynthesizeLevelUp();
            _sfxClips[SfxType.ButtonClick] = SynthesizeButtonClick();
            _sfxClips[SfxType.BossSpawn] = SynthesizeBossSpawn();
            _sfxClips[SfxType.Victory] = SynthesizeVictory();
            _sfxClips[SfxType.GameOver] = SynthesizeGameOver();

            // Synthesize seamless 4.0s Gothic Cathedral Organ Drone + Boss Pulse Layer
            _ambientDroneClip = SynthesizeGothicAmbientDrone(4.0f);
            _bossLayerClip = SynthesizeBossPulseLayer(4.0f);

            // Create pooled SFX AudioSources (10 voices)
            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.priority = 128;
                src.mute = IsMuted;
                _sfxPool[i] = src;
            }

            // Create Ambient Drone AudioSource
            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.clip = _ambientDroneClip;
            _ambientSource.loop = true;
            _ambientSource.playOnAwake = false;
            _ambientSource.spatialBlend = 0f;
            _ambientSource.priority = 64;
            _ambientSource.mute = IsMuted;
            _ambientSource.Play();

            // Create synchronized Boss Intensity Layer AudioSource
            _bossLayerSource = gameObject.AddComponent<AudioSource>();
            _bossLayerSource.clip = _bossLayerClip;
            _bossLayerSource.loop = true;
            _bossLayerSource.playOnAwake = false;
            _bossLayerSource.spatialBlend = 0f;
            _bossLayerSource.priority = 65;
            _bossLayerSource.volume = 0f;
            _bossLayerSource.mute = IsMuted;
            _bossLayerSource.Play();

            _initialized = true;
            RefreshSourceVolumes();
        }

        public void PlaySfx(SfxType type, float volumeScale = 1f)
        {
            if (!_initialized)
            {
                Initialize();
            }

            if (IsMuted || _sfxPool == null)
            {
                return;
            }

            if (!_sfxClips.TryGetValue(type, out AudioClip clip) || clip == null)
            {
                return;
            }

            float now = Time.unscaledTime;
            float minInterval = GetMinInterval(type);
            if (minInterval > 0f && _lastPlayedTime.TryGetValue(type, out float lastTime))
            {
                if ((now - lastTime) < minInterval)
                {
                    return;
                }
            }
            _lastPlayedTime[type] = now;

            AudioSource src = AcquireSfxSource();
            if (src == null) return;

            float pitch = 1.0f;
            if (type == SfxType.ExpPickup)
            {
                if ((now - _lastExpPickupTime) <= 0.65f)
                {
                    _expComboPitch = Mathf.Min(1.45f, _expComboPitch + 0.045f);
                }
                else
                {
                    _expComboPitch = 1.0f;
                }
                _lastExpPickupTime = now;
                pitch = _expComboPitch + UnityEngine.Random.Range(-0.025f, 0.025f);
            }
            else if (ShouldApplyPitchJitter(type))
            {
                pitch = 1.0f + UnityEngine.Random.Range(-0.06f, 0.06f);
            }

            float vol = Mathf.Clamp01(_masterVolume * _sfxVolume * Mathf.Clamp(volumeScale, 0f, 1.5f));
            src.pitch = pitch;
            src.volume = vol;
            src.clip = clip;
            src.mute = IsMuted;
            src.Play();
        }

        public void SetBossMusicIntensity(bool bossActive)
        {
            _bossIntensityTarget = bossActive;
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            RefreshSourceVolumes();
        }

        private void Update()
        {
            if (!_initialized) return;

            float dt = Time.unscaledDeltaTime;
            float target = _bossIntensityTarget ? 1f : 0f;
            if (!Mathf.Approximately(_bossIntensityBlend, target))
            {
                _bossIntensityBlend = Mathf.MoveTowards(_bossIntensityBlend, target, dt * 0.55f);
            }

            RefreshSourceVolumes();

            // Subtle dark pitch pulse during Boss fight
            if (_ambientSource != null)
            {
                if (_bossIntensityBlend > 0.01f)
                {
                    float pulse = Mathf.Sin(Time.unscaledTime * 2.2f) * 0.018f * _bossIntensityBlend;
                    _ambientSource.pitch = Mathf.Lerp(1.0f, 0.945f, _bossIntensityBlend) + pulse;
                }
                else
                {
                    _ambientSource.pitch = 1.0f;
                }
            }
        }

        private void RefreshSourceVolumes()
        {
            if (_ambientSource != null)
            {
                float bossGainBoost = Mathf.Lerp(1.0f, 1.24f, _bossIntensityBlend);
                _ambientSource.volume = IsMuted ? 0f : Mathf.Clamp01(_masterVolume * _ambientVolume * bossGainBoost);
                _ambientSource.mute = IsMuted;
            }

            if (_bossLayerSource != null)
            {
                _bossLayerSource.volume = IsMuted ? 0f : Mathf.Clamp01(_masterVolume * _ambientVolume * 0.92f * _bossIntensityBlend);
                _bossLayerSource.mute = IsMuted;
            }

            if (_sfxPool != null)
            {
                for (int i = 0; i < _sfxPool.Length; i++)
                {
                    if (_sfxPool[i] != null)
                    {
                        _sfxPool[i].mute = IsMuted;
                    }
                }
            }
        }

        private AudioSource AcquireSfxSource()
        {
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                int idx = (_sfxPoolCursor + i) % _sfxPool.Length;
                if (_sfxPool[idx] != null && !_sfxPool[idx].isPlaying)
                {
                    _sfxPoolCursor = (idx + 1) % _sfxPool.Length;
                    return _sfxPool[idx];
                }
            }

            AudioSource fallback = _sfxPool[_sfxPoolCursor];
            _sfxPoolCursor = (_sfxPoolCursor + 1) % _sfxPool.Length;
            return fallback;
        }

        private static float GetMinInterval(SfxType type)
        {
            switch (type)
            {
                case SfxType.Hit: return 0.045f;
                case SfxType.ExpPickup: return 0.040f;
                case SfxType.EnemyDeath: return 0.055f;
                case SfxType.Slash: return 0.040f;
                case SfxType.BoltCast: return 0.035f;
                case SfxType.Lightning: return 0.060f;
                case SfxType.FirePool: return 0.060f;
                default: return 0f;
            }
        }

        private static bool ShouldApplyPitchJitter(SfxType type)
        {
            switch (type)
            {
                case SfxType.LevelUp:
                case SfxType.BossSpawn:
                case SfxType.Victory:
                case SfxType.GameOver:
                    return false;
                default:
                    return true;
            }
        }

        private void EnsureAudioListenerExists()
        {
#if UNITY_2023_1_OR_NEWER
            AudioListener existing = FindFirstObjectByType<AudioListener>();
#else
            AudioListener existing = FindObjectOfType<AudioListener>();
#endif
            if (existing == null)
            {
                if (Camera.main != null)
                {
                    Camera.main.gameObject.AddComponent<AudioListener>();
                }
                else
                {
                    gameObject.AddComponent<AudioListener>();
                }
            }
        }

        // =====================================================================
        // PROCEDURAL PCM SOUND EFFECT SYNTHESIZERS (44.1 kHz)
        // =====================================================================

        private static AudioClip SynthesizeSlash()
        {
            const float dur = 0.26f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];
            System.Random rng = new System.Random(101);

            float lp = 0f;
            float bp = 0f;
            float phaseRing1 = 0f;
            float phaseRing2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float env = SmoothAttackDecay(u, 0.07f, 1.8f);

                // Swept metallic wind noise (2400 Hz -> 480 Hz)
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = Mathf.Lerp(0.32f, 0.06f, u);
                lp += cutoff * (noise - lp);
                bp += (cutoff * 0.45f) * (lp - bp);
                float whoosh = (lp - bp) * 2.2f;

                // Cold steel scythe shimmer
                float f1 = Mathf.Lerp(1520f, 760f, u);
                float f2 = Mathf.Lerp(2380f, 1190f, u);
                phaseRing1 += 2f * Mathf.PI * f1 / SampleRate;
                phaseRing2 += 2f * Mathf.PI * f2 / SampleRate;
                float steel = (Mathf.Sin(phaseRing1) * 0.24f + Mathf.Sin(phaseRing2) * 0.14f) * Mathf.Exp(-t * 14f);

                data[i] = SoftClip((whoosh * 0.72f + steel) * env * 1.15f);
            }

            return BuildClip("SFX_Slash", data);
        }

        private static AudioClip SynthesizeBoltCast()
        {
            const float dur = 0.22f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];
            float phase1 = 0f;
            float phase2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float env = SmoothAttackDecay(u, 0.05f, 2.2f);

                float fMain = Mathf.Lerp(940f, 250f, Mathf.Pow(u, 0.65f));
                float fMod = fMain * 1.5f;
                phase1 += 2f * Mathf.PI * fMain / SampleRate;
                phase2 += 2f * Mathf.PI * fMod / SampleRate;

                float fm = Mathf.Sin(phase1 + Mathf.Sin(phase2) * 1.35f * (1f - u));
                float tri = Mathf.Asin(Mathf.Sin(phase1 * 0.5f)) * 0.35f;

                data[i] = SoftClip((fm * 0.65f + tri) * env * 0.85f);
            }

            return BuildClip("SFX_BoltCast", data);
        }

        private static AudioClip SynthesizeLightning()
        {
            const float dur = 0.60f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];
            System.Random rng = new System.Random(203);

            float rumbleLp = 0f;
            float subPhase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;

                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

                // Initial electric whip crack (first 0.12s)
                float crackEnv = Mathf.Exp(-t * 28f);
                float crackle = (t < 0.14f && rng.NextDouble() > 0.94) ? noise * 1.6f : noise * 0.65f;
                float crack = crackle * crackEnv;

                // Deep rolling cathedral thunder rumble
                rumbleLp += 0.025f * (noise - rumbleLp);
                float subFreq = Mathf.Lerp(96f, 36f, u);
                subPhase += 2f * Mathf.PI * subFreq / SampleRate;
                float thunderEnv = SmoothAttackDecay(u, 0.02f, 1.75f);
                float rumble = (rumbleLp * 3.8f + Mathf.Sin(subPhase) * 0.55f) * thunderEnv;

                data[i] = SoftClip((crack * 0.95f + rumble * 0.85f) * 1.15f);
            }

            return BuildClip("SFX_Lightning", data);
        }

        private static AudioClip SynthesizeFirePool()
        {
            const float dur = 0.44f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];
            System.Random rng = new System.Random(307);

            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;

                // Brief glass vial shatter twinkle (first 0.07s)
                float glass = 0f;
                if (t < 0.09f)
                {
                    float gEnv = Mathf.Exp(-t * 48f);
                    glass = (Mathf.Sin(2f * Mathf.PI * 3150f * t) * 0.45f
                           + Mathf.Sin(2f * Mathf.PI * 4420f * t) * 0.35f
                           + Mathf.Sin(2f * Mathf.PI * 5610f * t) * 0.20f) * gEnv;
                }

                // Warm sizzling brimstone ignition roar
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.14f * (noise - lp);
                float pop = (rng.NextDouble() > 0.992) ? noise * 1.3f : 0f;
                float fireEnv = SmoothAttackDecay(u, 0.08f, 1.5f);
                float sizzle = (lp * 1.85f + noise * 0.25f + pop) * fireEnv;

                data[i] = SoftClip((glass * 0.65f + sizzle * 0.82f) * 1.05f);
            }

            return BuildClip("SFX_FirePool", data);
        }

        private static AudioClip SynthesizeHit()
        {
            const float dur = 0.11f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];
            System.Random rng = new System.Random(409);

            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float env = SmoothAttackDecay(u, 0.04f, 2.6f);

                float freq = Mathf.Lerp(210f, 54f, Mathf.Pow(u, 0.5f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float punch = Mathf.Sin(phase) * 0.85f;

                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.26f * (noise - lp);
                float snap = lp * Mathf.Exp(-t * 55f) * 0.75f;

                data[i] = SoftClip((punch + snap) * env * 1.25f);
            }

            return BuildClip("SFX_Hit", data);
        }

        private static AudioClip SynthesizeEnemyDeath()
        {
            const float dur = 0.30f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];
            System.Random rng = new System.Random(521);

            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float env = SmoothAttackDecay(u, 0.04f, 2.0f);

                // Bone/stone shatter crunch
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.18f * (noise - lp);
                float crunch = lp * Mathf.Exp(-t * 18f) * 1.1f;

                // Descending soul-release shimmer
                float freq = Mathf.Lerp(620f, 195f, u);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float soul = (Mathf.Sin(phase) * 0.45f + Mathf.Sin(phase * 1.498f) * 0.22f) * env;

                data[i] = SoftClip((crunch + soul) * 0.95f);
            }

            return BuildClip("SFX_EnemyDeath", data);
        }

        private static AudioClip SynthesizePlayerHurt()
        {
            const float dur = 0.28f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];
            System.Random rng = new System.Random(613);

            float phaseSub = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float env = SmoothAttackDecay(u, 0.03f, 2.1f);

                float fSub = Mathf.Lerp(140f, 42f, u);
                phaseSub += 2f * Mathf.PI * fSub / SampleRate;
                float sub = Mathf.Sin(phaseSub) * 0.95f;

                // Dissonant dark minor-second armor impact
                float clang = (Mathf.Sin(2f * Mathf.PI * 220f * t) + Mathf.Sin(2f * Mathf.PI * 233.1f * t)) * 0.34f * Mathf.Exp(-t * 14f);
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.30f * Mathf.Exp(-t * 24f);

                data[i] = SoftClip((sub + clang + grit) * env * 1.2f);
            }

            return BuildClip("SFX_PlayerHurt", data);
        }

        private static AudioClip SynthesizeDash()
        {
            const float dur = 0.24f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];
            System.Random rng = new System.Random(719);

            float lp = 0f;
            float bp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float env = Mathf.Sin(u * Mathf.PI);

                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = 0.08f + 0.24f * Mathf.Sin(u * Mathf.PI);
                lp += cutoff * (noise - lp);
                bp += (cutoff * 0.4f) * (lp - bp);
                float wind = (lp - bp) * 2.4f;

                float ghostTone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 320f, u) * t) * 0.16f;
                data[i] = SoftClip((wind + ghostTone) * env * 0.95f);
            }

            return BuildClip("SFX_Dash", data);
        }

        private static AudioClip SynthesizeExpPickup()
        {
            const float dur = 0.19f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float env = SmoothAttackDecay(u, 0.03f, 2.8f);

                // Sparkling D-minor/fifth crystal harmonic chime
                float s1 = Mathf.Sin(2f * Mathf.PI * 1174.66f * t) * 0.55f; // D6
                float s2 = Mathf.Sin(2f * Mathf.PI * 1760.00f * t) * 0.30f * Mathf.Exp(-t * 14f); // A6
                float s3 = Mathf.Sin(2f * Mathf.PI * 2349.32f * t) * 0.18f * Mathf.Exp(-t * 22f); // D7

                data[i] = SoftClip((s1 + s2 + s3) * env * 0.78f);
            }

            return BuildClip("SFX_ExpPickup", data);
        }

        private static AudioClip SynthesizeLevelUp()
        {
            const float dur = 0.98f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];

            // Gothic ascending Cathedral Organ & Bell chord: D4 -> A4 -> D5 -> F#5 -> A5
            float[] notes = new float[] { 293.66f, 440.00f, 587.33f, 739.99f, 880.00f };
            float[] onsets = new float[] { 0.00f, 0.07f, 0.14f, 0.22f, 0.30f };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;

                for (int k = 0; k < notes.Length; k++)
                {
                    float localT = t - onsets[k];
                    if (localT < 0f) continue;

                    float localDur = dur - onsets[k];
                    float u = Mathf.Clamp01(localT / localDur);
                    float env = SmoothAttackDecay(u, 0.03f, 1.55f);

                    float f = notes[k];
                    // Rich cathedral pipe organ + bell overtone blend
                    float voice = Mathf.Sin(2f * Mathf.PI * f * localT) * 0.55f
                                + Mathf.Sin(2f * Mathf.PI * f * 2f * localT) * 0.26f
                                + Mathf.Sin(2f * Mathf.PI * f * 3f * localT) * 0.12f
                                + Mathf.Sin(2f * Mathf.PI * f * 4f * localT) * 0.07f * Mathf.Exp(-localT * 6f);
                    sum += voice * env * 0.32f;
                }

                // Deep cathedral pedal D3 foundation
                float bassEnv = SmoothAttackDecay(t / dur, 0.05f, 1.3f);
                sum += Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.26f * bassEnv;

                data[i] = SoftClip(sum * 0.95f);
            }

            return BuildClip("SFX_LevelUp", data);
        }

        private static AudioClip SynthesizeButtonClick()
        {
            const float dur = 0.075f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];

            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float env = SmoothAttackDecay(u, 0.04f, 3.2f);

                float f = Mathf.Lerp(960f, 380f, u);
                phase += 2f * Mathf.PI * f / SampleRate;
                float tick = Mathf.Sin(phase) * 0.65f + Mathf.Sin(phase * 2.4f) * 0.25f * Mathf.Exp(-t * 60f);

                data[i] = SoftClip(tick * env * 0.72f);
            }

            return BuildClip("SFX_ButtonClick", data);
        }

        private static AudioClip SynthesizeBossSpawn()
        {
            const float dur = 1.65f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];

            // Massive Cathedral Doom Bell (D2) + Dark Brass Archon Horn Swell
            float[] bellPartials = new float[] { 73.42f, 146.83f, 174.61f, 220.00f, 293.66f, 355.0f };
            float[] bellAmps = new float[] { 0.55f, 0.42f, 0.34f, 0.26f, 0.18f, 0.12f };
            float[] bellDecays = new float[] { 1.2f, 1.7f, 2.2f, 2.8f, 3.6f, 4.5f };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;

                // Cathedral bronze bell strike
                float bell = 0f;
                float attack = Mathf.Clamp01(t / 0.012f);
                for (int p = 0; p < bellPartials.Length; p++)
                {
                    bell += Mathf.Sin(2f * Mathf.PI * bellPartials[p] * t) * bellAmps[p] * Mathf.Exp(-t * bellDecays[p]);
                }
                bell *= attack;

                // Menacing low dark brass / sub-bass horn swell (D1 + A1 + gritty tritone harmonics)
                float hornEnv = SmoothAttackDecay(u, 0.18f, 1.35f);
                float horn = Mathf.Sin(2f * Mathf.PI * 36.71f * t) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * 55.00f * t) * 0.35f
                           + SawApprox(73.42f * t) * 0.24f
                           + SawApprox(103.83f * t) * 0.12f; // G#2 ominous tritone tension

                float tailFade = 1f - Mathf.SmoothStep(0.88f, 1.0f, u);
                data[i] = SoftClip((bell * 0.75f + horn * hornEnv * 0.68f) * tailFade * 1.10f);
            }

            return BuildClip("SFX_BossSpawn", data);
        }

        private static AudioClip SynthesizeVictory()
        {
            const float dur = 1.50f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];

            // Triumphant Gothic Sanctum Resolution (D Major Cathedral Organ & Chimes)
            float[] notes = new float[] { 146.83f, 220.00f, 293.66f, 369.99f, 440.00f, 587.33f };
            float[] onsets = new float[] { 0.00f, 0.04f, 0.12f, 0.22f, 0.32f, 0.44f };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float sum = 0f;

                for (int k = 0; k < notes.Length; k++)
                {
                    float lt = t - onsets[k];
                    if (lt < 0f) continue;

                    float env = SmoothAttackDecay(lt / (dur - onsets[k]), 0.04f, 1.25f);
                    float f = notes[k];
                    float vib = 1f + Mathf.Sin(lt * 5.2f) * 0.003f;
                    float organ = Mathf.Sin(2f * Mathf.PI * f * vib * lt) * 0.55f
                                + Mathf.Sin(2f * Mathf.PI * f * 2f * lt) * 0.25f
                                + Mathf.Sin(2f * Mathf.PI * f * 3f * lt) * 0.10f;
                    sum += organ * env * 0.28f;
                }

                float endFade = 1f - Mathf.SmoothStep(0.85f, 1.0f, u);
                data[i] = SoftClip(sum * endFade * 1.05f);
            }

            return BuildClip("SFX_Victory", data);
        }

        private static AudioClip SynthesizeGameOver()
        {
            const float dur = 1.55f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[n];

            // Somber tolling funeral bell + descending D minor organ lament (F3 -> E3 -> D3)
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;

                // Deep funeral bell strike at t = 0
                float bellAttack = Mathf.Clamp01(t / 0.015f);
                float bell = (Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.45f
                            + Mathf.Sin(2f * Mathf.PI * 174.61f * t) * 0.32f
                            + Mathf.Sin(2f * Mathf.PI * 293.66f * t) * 0.20f)
                            * Mathf.Exp(-t * 2.1f) * bellAttack;

                // Descending somber organ voices
                float melodyFreq = (t < 0.48f) ? 174.61f : (t < 0.96f ? 164.81f : 146.83f); // F3 -> E3 -> D3
                float organEnv = SmoothAttackDecay(u, 0.08f, 1.2f);
                float lament = (Mathf.Sin(2f * Mathf.PI * 73.42f * t) * 0.42f
                              + Mathf.Sin(2f * Mathf.PI * melodyFreq * t) * 0.32f
                              + Mathf.Sin(2f * Mathf.PI * melodyFreq * 2f * t) * 0.12f) * organEnv;

                float endFade = 1f - Mathf.SmoothStep(0.84f, 1.0f, u);
                data[i] = SoftClip((bell * 0.72f + lament * 0.75f) * endFade);
            }

            return BuildClip("SFX_GameOver", data);
        }

        // =====================================================================
        // SEAMLESS LOOPING GOTHIC AMBIENT DRONE & BOSS PULSE LAYER
        // =====================================================================

        private static AudioClip SynthesizeGothicAmbientDrone(float durationSec)
        {
            int n = Mathf.RoundToInt(durationSec * SampleRate);
            float[] data = new float[n];

            // Quantize every frequency to exact integer cycles per loop so seam is 100% click-free!
            float fD1 = QuantizeLoopFreq(36.71f, durationSec);
            float fD2 = QuantizeLoopFreq(73.42f, durationSec);
            float fA2 = QuantizeLoopFreq(110.00f, durationSec);
            float fD3 = QuantizeLoopFreq(146.83f, durationSec);
            float fF3 = QuantizeLoopFreq(174.61f, durationSec);
            float fA3 = QuantizeLoopFreq(220.00f, durationSec);

            float lfoSlow = QuantizeLoopFreq(0.25f, durationSec);
            float lfoMid = QuantizeLoopFreq(0.50f, durationSec);

            // Generate filtered cathedral wind buffer and crossfade ends for seamless wrap
            float[] wind = GenerateSeamlessFilteredNoise(n, 0.012f, 901);

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float breatheA = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * lfoSlow * t);
                float breatheB = 0.70f + 0.30f * Mathf.Cos(2f * Mathf.PI * lfoMid * t);

                // Dark Gothic Cathedral Organ Pad in D Minor
                float pedal = Mathf.Sin(2f * Mathf.PI * fD1 * t) * 0.36f
                            + Mathf.Sin(2f * Mathf.PI * fD2 * t) * 0.30f;

                float fifth = Mathf.Sin(2f * Mathf.PI * fA2 * t) * 0.22f * breatheA
                            + Mathf.Sin(2f * Mathf.PI * fD3 * t) * 0.14f * breatheB;

                float eerieMinor = Mathf.Sin(2f * Mathf.PI * fF3 * t) * 0.11f * breatheB
                                 + Mathf.Sin(2f * Mathf.PI * fA3 * t) * 0.06f * breatheA;

                float sample = (pedal + fifth + eerieMinor) * 0.72f + wind[i] * 0.42f;
                data[i] = SoftClip(sample);
            }

            return BuildClip("AMB_GothicOrganDrone", data);
        }

        private static AudioClip SynthesizeBossPulseLayer(float durationSec)
        {
            int n = Mathf.RoundToInt(durationSec * SampleRate);
            float[] data = new float[n];

            // 8 war-drum heartbeat beats across 4.0s (120 BPM) + menacing low D/Eb tension bass
            float fD1 = QuantizeLoopFreq(36.71f, durationSec);
            float fD2 = QuantizeLoopFreq(73.42f, durationSec);
            float fEb2 = QuantizeLoopFreq(77.78f, durationSec);

            const int beats = 8;
            float beatDur = durationSec / beats;
            float drumPhase = 0f;
            int prevBeatIdx = -1;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float beatPos = (t % beatDur) / beatDur; // 0..1 inside each 0.5s beat
                int beatIdx = Mathf.FloorToInt(t / beatDur) % beats;
                if (beatIdx != prevBeatIdx)
                {
                    drumPhase = 0f;
                    prevBeatIdx = beatIdx;
                }

                // Deep rhythmic gothic war drum thump (accented on beats 0, 3, 4, 6)
                float accent = (beatIdx == 0 || beatIdx == 4) ? 1.0f : ((beatIdx == 3 || beatIdx == 6) ? 0.72f : 0.45f);
                float drumEnv = Mathf.Exp(-beatPos * 10.5f) * Mathf.Clamp01(beatPos * 40f);
                float drumFreq = Mathf.Lerp(96f, 38f, Mathf.Pow(beatPos, 0.42f));
                drumPhase += 2f * Mathf.PI * drumFreq / SampleRate;
                float drum = Mathf.Sin(drumPhase) * drumEnv * accent * 0.68f;

                // Dark pulsing brass drone shifting tension on second half of 4s bar
                float tensionBlend = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (t / durationSec));
                float brass = (SawApprox(fD1 * t) * 0.30f
                             + SawApprox(fD2 * t) * 0.22f * (1f - tensionBlend * 0.4f)
                             + SawApprox(fEb2 * t) * 0.18f * tensionBlend) * (0.65f + 0.35f * drumEnv);

                data[i] = SoftClip((drum + brass) * 0.90f);
            }

            return BuildClip("AMB_BossEclipsePulse", data);
        }

        // =====================================================================
        // DSP MATH UTILITIES
        // =====================================================================

        private static float QuantizeLoopFreq(float targetHz, float loopSeconds)
        {
            float cycles = Mathf.Max(1f, Mathf.Round(targetHz * loopSeconds));
            return cycles / loopSeconds;
        }

        private static float[] GenerateSeamlessFilteredNoise(int length, float cutoff, int seed)
        {
            System.Random rng = new System.Random(seed);
            int pad = Mathf.Min(length / 4, SampleRate / 2);
            float[] raw = new float[length + pad];
            float lp = 0f;

            for (int i = 0; i < raw.Length; i++)
            {
                float r = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += cutoff * (r - lp);
                raw[i] = lp * 3.5f;
            }

            float[] looped = new float[length];
            for (int i = 0; i < length; i++)
            {
                looped[i] = raw[i];
            }

            // Equal-power crossfade overlap at loop seam
            for (int i = 0; i < pad; i++)
            {
                float w = i / (float)pad;
                looped[i] = looped[i] * w + raw[length + i] * (1f - w);
            }

            return looped;
        }

        private static float SmoothAttackDecay(float u, float attackFrac, float decayPower)
        {
            u = Mathf.Clamp01(u);
            if (u < attackFrac)
            {
                return u / Mathf.Max(0.001f, attackFrac);
            }
            float d = (u - attackFrac) / Mathf.Max(0.001f, 1f - attackFrac);
            return Mathf.Pow(1f - d, decayPower);
        }

        private static float SawApprox(float cycles)
        {
            // Band-limited smooth warm saw approximation (3 harmonics)
            float rad = 2f * Mathf.PI * cycles;
            return Mathf.Sin(rad) * 0.63f - Mathf.Sin(rad * 2f) * 0.31f + Mathf.Sin(rad * 3f) * 0.18f;
        }

        private static float SoftClip(float x)
        {
            // Smooth musical saturation preventing harsh digital clipping
            return (float)Math.Tanh(x);
        }

        private static AudioClip BuildClip(string clipName, float[] samples)
        {
            // Apply ultra-short 2ms click-guard ramp on start & end for non-loop clips (harmless on seamless loops too)
            int ramp = Mathf.Min(88, samples.Length / 8);
            if (!clipName.StartsWith("AMB_"))
            {
                for (int i = 0; i < ramp; i++)
                {
                    float w = i / (float)ramp;
                    samples[i] *= w;
                    samples[samples.Length - 1 - i] *= w;
                }
            }

            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
