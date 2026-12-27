using UnityEngine;

namespace AshenSanctum
{
    /// <summary>
    /// Mobile-fast Built-in Render Pipeline HDR Gothic Bloom, Dark-Crimson Vignette, and Impact Chromatic Fringe.
    /// Includes strict iOS/Metal failsafe pass-through so the screen can never turn black or pink if a shader is unavailable.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class GothicPostProcessing : MonoBehaviour
    {
        public static GothicPostProcessing Instance { get; private set; }

        public float Threshold = 0.72f;
        public float SoftKnee = 0.35f;
        public float BaseBloomIntensity = 1.15f;
        public float MaxPulseBloomIntensity = 1.75f;
        public float SampleScale = 1.0f;
        public float UpsampleScatter = 0.68f;
        public float VignetteIntensity = 0.38f;
        public Color VignetteColor = new Color(0.085f, 0.012f, 0.030f, 1.0f);

        private const string ResourcesShaderPath = "Shaders/GothicBloom";
        private const string HiddenShaderName = "Hidden/AshenSanctum/GothicBloom";

        private const int PassPrefilter = 0;
        private const int PassDownsample = 1;
        private const int PassUpsample = 2;
        private const int PassComposite = 3;

        private const float MaxChromaticPunch = 0.012f;
        private const float BloomBoostDecayPerSec = 2.15f;
        private const float ChromaticDecayPerSec = 0.046f;

        private static readonly int BloomTexId = Shader.PropertyToID("_BloomTex");
        private static readonly int ThresholdId = Shader.PropertyToID("_Threshold");
        private static readonly int SoftKneeId = Shader.PropertyToID("_SoftKnee");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int SampleScaleId = Shader.PropertyToID("_SampleScale");
        private static readonly int ScatterId = Shader.PropertyToID("_Scatter");
        private static readonly int VignetteIntensityId = Shader.PropertyToID("_VignetteIntensity");
        private static readonly int VignetteColorId = Shader.PropertyToID("_VignetteColor");
        private static readonly int ChromaticPunchId = Shader.PropertyToID("_ChromaticPunch");

        private Shader _bloomShader;
        private Material _bloomMaterial;
        private RenderTextureFormat _rtFormat = RenderTextureFormat.Default;
        private bool _shaderResolved;

        private float _bloomBoost;
        private float _chromaticPunch;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _rtFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR)
                ? RenderTextureFormat.DefaultHDR
                : RenderTextureFormat.Default;

            ResolveShaderAndMaterial();
        }

        private void OnEnable()
        {
            GameEvents.OnCameraShake += HandleCameraShake;
            GameEvents.OnArenaLightningFlash += HandleArenaLightningFlash;
            GameEvents.OnRunStarted += HandleRunStarted;
        }

        private void OnDisable()
        {
            GameEvents.OnCameraShake -= HandleCameraShake;
            GameEvents.OnArenaLightningFlash -= HandleArenaLightningFlash;
            GameEvents.OnRunStarted -= HandleRunStarted;
        }

        private void OnDestroy()
        {
            if (_bloomMaterial != null)
            {
                Destroy(_bloomMaterial);
                _bloomMaterial = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (_bloomBoost > 0f)
            {
                _bloomBoost = Mathf.MoveTowards(_bloomBoost, 0f, dt * BloomBoostDecayPerSec);
            }

            if (_chromaticPunch > 0f)
            {
                _chromaticPunch = Mathf.MoveTowards(_chromaticPunch, 0f, dt * ChromaticDecayPerSec);
            }
        }

        private void ResolveShaderAndMaterial()
        {
            _shaderResolved = true;

            _bloomShader = Resources.Load<Shader>(ResourcesShaderPath);
            if (_bloomShader == null)
            {
                _bloomShader = Shader.Find(HiddenShaderName);
            }

            if (_bloomShader == null || !_bloomShader.isSupported)
            {
                return;
            }

            if (_bloomMaterial == null)
            {
                _bloomMaterial = new Material(_bloomShader)
                {
                    name = "GothicBloom_RuntimeMat",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
        }

        private void HandleRunStarted()
        {
            _bloomBoost = 0f;
            _chromaticPunch = 0f;
        }

        private void HandleCameraShake(float intensity, float duration)
        {
            if (intensity <= 0.14f || duration <= 0f)
            {
                return;
            }

            float normalizedImpact = Mathf.Clamp01((intensity - 0.14f) / 0.52f);
            float maxBoostCap = Mathf.Max(0f, MaxPulseBloomIntensity - BaseBloomIntensity);

            _bloomBoost = Mathf.Max(_bloomBoost, normalizedImpact * maxBoostCap);
            _chromaticPunch = Mathf.Max(_chromaticPunch, normalizedImpact * MaxChromaticPunch);
        }

        private void HandleArenaLightningFlash(float intensity01, Color flashColor)
        {
            float t = Mathf.Clamp01(intensity01);
            if (t <= 0.01f)
            {
                return;
            }

            float maxBoostCap = Mathf.Max(0f, MaxPulseBloomIntensity - BaseBloomIntensity);
            _bloomBoost = Mathf.Max(_bloomBoost, t * maxBoostCap);
            _chromaticPunch = Mathf.Max(_chromaticPunch, t * MaxChromaticPunch);
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dest)
        {
            if (src == null)
            {
                Graphics.Blit(src, dest);
                return;
            }

            if (!_shaderResolved)
            {
                ResolveShaderAndMaterial();
            }

            // CRITICAL FAILSAFE: Guarantee zero black or pink screen on iPhone/Metal if shader is stripped or unsupported
            if (_bloomMaterial == null || _bloomShader == null || !_bloomShader.isSupported)
            {
                Graphics.Blit(src, dest);
                return;
            }

            int wHalf = Mathf.Max(2, src.width / 2);
            int hHalf = Mathf.Max(2, src.height / 2);
            int wQuarter = Mathf.Max(2, src.width / 4);
            int hQuarter = Mathf.Max(2, src.height / 4);
            int wEighth = Mathf.Max(2, src.width / 8);
            int hEighth = Mathf.Max(2, src.height / 8);

            float activeIntensity = Mathf.Clamp(BaseBloomIntensity + _bloomBoost, 0f, MaxPulseBloomIntensity);
            float activeVignette = Mathf.Clamp01(VignetteIntensity + _bloomBoost * 0.12f);

            _bloomMaterial.SetFloat(ThresholdId, Threshold);
            _bloomMaterial.SetFloat(SoftKneeId, SoftKnee);
            _bloomMaterial.SetFloat(IntensityId, activeIntensity);
            _bloomMaterial.SetFloat(SampleScaleId, SampleScale);
            _bloomMaterial.SetFloat(ScatterId, UpsampleScatter);
            _bloomMaterial.SetFloat(VignetteIntensityId, activeVignette);
            _bloomMaterial.SetColor(VignetteColorId, VignetteColor);
            _bloomMaterial.SetFloat(ChromaticPunchId, Mathf.Clamp(_chromaticPunch, 0f, MaxChromaticPunch));

            RenderTexture downHalf = null;
            RenderTexture downQuarter = null;
            RenderTexture downEighth = null;
            RenderTexture upQuarter = null;
            RenderTexture upHalf = null;

            try
            {
                // Level 1 (width/2): Bright-pass prefilter + soft knee
                downHalf = RenderTexture.GetTemporary(wHalf, hHalf, 0, _rtFormat);
                downHalf.filterMode = FilterMode.Bilinear;
                Graphics.Blit(src, downHalf, _bloomMaterial, PassPrefilter);

                // Level 2 (width/4): Dual-Kawase 5-tap downsample
                downQuarter = RenderTexture.GetTemporary(wQuarter, hQuarter, 0, _rtFormat);
                downQuarter.filterMode = FilterMode.Bilinear;
                Graphics.Blit(downHalf, downQuarter, _bloomMaterial, PassDownsample);

                // Level 3 (width/8): Dual-Kawase 5-tap downsample
                downEighth = RenderTexture.GetTemporary(wEighth, hEighth, 0, _rtFormat);
                downEighth.filterMode = FilterMode.Bilinear;
                Graphics.Blit(downQuarter, downEighth, _bloomMaterial, PassDownsample);

                // Upsample width/8 -> width/4 with 9-tap tent filter combined with Level 2
                upQuarter = RenderTexture.GetTemporary(wQuarter, hQuarter, 0, _rtFormat);
                upQuarter.filterMode = FilterMode.Bilinear;
                _bloomMaterial.SetTexture(BloomTexId, downQuarter);
                Graphics.Blit(downEighth, upQuarter, _bloomMaterial, PassUpsample);

                RenderTexture.ReleaseTemporary(downEighth);
                downEighth = null;
                RenderTexture.ReleaseTemporary(downQuarter);
                downQuarter = null;

                // Upsample width/4 -> width/2 with 9-tap tent filter combined with Level 1
                upHalf = RenderTexture.GetTemporary(wHalf, hHalf, 0, _rtFormat);
                upHalf.filterMode = FilterMode.Bilinear;
                _bloomMaterial.SetTexture(BloomTexId, downHalf);
                Graphics.Blit(upQuarter, upHalf, _bloomMaterial, PassUpsample);

                RenderTexture.ReleaseTemporary(upQuarter);
                upQuarter = null;
                RenderTexture.ReleaseTemporary(downHalf);
                downHalf = null;

                // Final Composite onto dest (Scene + Bloom + Gothic Vignette + Optional Chromatic Impact Fringe)
                _bloomMaterial.SetTexture(BloomTexId, upHalf);
                Graphics.Blit(src, dest, _bloomMaterial, PassComposite);
            }
            finally
            {
                _bloomMaterial.SetTexture(BloomTexId, null);

                if (downHalf != null) RenderTexture.ReleaseTemporary(downHalf);
                if (downQuarter != null) RenderTexture.ReleaseTemporary(downQuarter);
                if (downEighth != null) RenderTexture.ReleaseTemporary(downEighth);
                if (upQuarter != null) RenderTexture.ReleaseTemporary(upQuarter);
                if (upHalf != null) RenderTexture.ReleaseTemporary(upHalf);
            }
        }
    }
}
