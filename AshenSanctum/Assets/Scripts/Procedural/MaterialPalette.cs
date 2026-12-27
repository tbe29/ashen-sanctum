using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    /// <summary>
    /// Shared static cache of Gothic dark-fantasy materials and procedural textures.
    /// Guarantees zero pink shaders across Unity 2022.3 LTS and Unity 6 Built-in RP.
    /// </summary>
    public static class MaterialPalette
    {
        // High-contrast Hades / Torchlight Dark Fantasy Color Constants
        public static readonly Color ObsidianColor = new Color(0.204f, 0.196f, 0.298f, 1f);        // #34324C
        public static readonly Color GraniteColor = new Color(0.290f, 0.278f, 0.408f, 1f);         // #4A4768
        public static readonly Color AntiqueGoldColor = new Color(0.922f, 0.745f, 0.349f, 1f);     // #EBBE59
        public static readonly Color CrimsonCloakColor = new Color(0.686f, 0.118f, 0.212f, 1f);    // #AF1E36
        public static readonly Color BoneIvoryColor = new Color(0.925f, 0.894f, 0.816f, 1f);       // #ECE4D0
        public static readonly Color BloodGlowColor = new Color(0.878f, 0.118f, 0.216f, 1f);       // #E01E37
        public static readonly Color SoulCyanColor = new Color(0.231f, 0.957f, 0.984f, 1f);        // #3BF4FB
        public static readonly Color AbyssVioletColor = new Color(0.616f, 0.306f, 0.867f, 1f);     // #9D4EDD
        public static readonly Color HolyGoldColor = new Color(1.000f, 0.820f, 0.400f, 1f);        // #FFD166
        public static readonly Color BrimstoneOrangeColor = new Color(1.000f, 0.369f, 0.102f, 1f); // #FF5E1A
        public static readonly Color HealGreenColor = new Color(0.290f, 0.871f, 0.502f, 1f);       // #4ADE80
        public static readonly Color FrostIceColor = new Color(0.42f, 0.88f, 1.00f, 1f);           // #6BE0FF
        public static readonly Color LustMagentaColor = new Color(0.98f, 0.22f, 0.62f, 1f);        // #FA389E
        public static readonly Color ShrineTealColor = new Color(0.18f, 0.96f, 0.78f, 1f);         // #2EF5C7
        public static readonly Color PortalVioletColor = new Color(0.76f, 0.36f, 1.00f, 1f);       // #C25CFF

        // Contract-required Shared Materials
        public static Material ObsidianStone { get; private set; }
        public static Material WeatheredGranite { get; private set; }
        public static Material CrackedFloorStone { get; private set; }
        public static Material SanctumRuneFloor { get; private set; }
        public static Material AgedIron { get; private set; }
        public static Material DarkSteel { get; private set; }
        public static Material AntiqueGold { get; private set; }
        public static Material CrimsonCloak { get; private set; }
        public static Material BloodGlow { get; private set; }
        public static Material SoulCyanGlow { get; private set; }
        public static Material AbyssVioletGlow { get; private set; }
        public static Material HolyGoldGlow { get; private set; }
        public static Material BrimstoneOrangeGlow { get; private set; }
        public static Material BoneIvory { get; private set; }
        public static Material GhoulFlesh { get; private set; }
        public static Material AcolyteRobe { get; private set; }
        public static Material WraithMist { get; private set; }
        public static Material HitFlashWhite { get; private set; }
        public static Material ShadowDecal { get; private set; }

        // v0.3.0 Seven Deadly Sins & World Interactable HDR Materials
        public static Material FrostIceGlow { get; private set; }
        public static Material LustMagentaGlow { get; private set; }
        public static Material ShrineTealGlow { get; private set; }
        public static Material PortalVioletGlow { get; private set; }
        public static Material GoldChestTrim { get; private set; }

        // Extended Track B Shared Materials (zero per-object allocation)
        public static Material DarkLeather { get; private set; }
        public static Material RustyBlade { get; private set; }
        public static Material GhoulEyeGlow { get; private set; }
        public static Material HealGreenGlow { get; private set; }
        public static Material BossArmor { get; private set; }
        public static Material BossMantle { get; private set; }
        public static Material WallStone { get; private set; }
        public static Material GravestoneStone { get; private set; }
        public static Material OuterEarth { get; private set; }
        public static Material ParticleAdditive { get; private set; }
        public static Material ParticleAlphaBlended { get; private set; }
        public static Material StainedGlassCrimson { get; private set; }
        public static Material ScytheAuraMat { get; private set; }
        public static Material SoulLanternHaloMat { get; private set; }
        public static Material FlamePoolRingMat { get; private set; }
        public static Material FlamePoolCoreMat { get; private set; }
        public static Material BossAuraRingMat { get; private set; }

        private static Texture2D _cobblestoneTex;
        private static Texture2D _sanctumDecalTex;
        private static Texture2D _radialGlowTex;
        private static Texture2D _wallStoneTex;
        private static Texture2D _runeRingTex;
        private static Texture2D _rainStreakTex;
        private static Material _rainSplashRingMat;
        private struct HeroMatKey : IEquatable<HeroMatKey>
        {
            private readonly int _br;
            private readonly int _bg;
            private readonly int _bb;
            private readonly int _er;
            private readonly int _eg;
            private readonly int _eb;
            private readonly int _ei;

            public HeroMatKey(Color baseCol, Color emitCol, float emitIntensity)
            {
                _br = Mathf.Clamp(Mathf.RoundToInt(baseCol.r * 255f), 0, 512);
                _bg = Mathf.Clamp(Mathf.RoundToInt(baseCol.g * 255f), 0, 512);
                _bb = Mathf.Clamp(Mathf.RoundToInt(baseCol.b * 255f), 0, 512);
                _er = Mathf.Clamp(Mathf.RoundToInt(emitCol.r * 255f), 0, 512);
                _eg = Mathf.Clamp(Mathf.RoundToInt(emitCol.g * 255f), 0, 512);
                _eb = Mathf.Clamp(Mathf.RoundToInt(emitCol.b * 255f), 0, 512);
                _ei = Mathf.Clamp(Mathf.RoundToInt(emitIntensity * 100f), 0, 2000);
            }

            public bool Equals(HeroMatKey other)
            {
                return _br == other._br && _bg == other._bg && _bb == other._bb
                    && _er == other._er && _eg == other._eg && _eb == other._eb
                    && _ei == other._ei;
            }

            public override bool Equals(object obj)
            {
                return obj is HeroMatKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = _br;
                    h = (h * 397) ^ _bg;
                    h = (h * 397) ^ _bb;
                    h = (h * 397) ^ _er;
                    h = (h * 397) ^ _eg;
                    h = (h * 397) ^ _eb;
                    h = (h * 397) ^ _ei;
                    return h;
                }
            }
        }

        private static readonly Dictionary<int, Material> _weatherStreakMaterials = new Dictionary<int, Material>(8);
        private static readonly Dictionary<HeroMatKey, Material> _heroTintedMaterials = new Dictionary<HeroMatKey, Material>(32);
        private static bool _initialized;

        public static void Initialize()
        {
            if (_initialized && ObsidianStone != null && ParticleAdditive != null && FrostIceGlow != null && GoldChestTrim != null)
            {
                return;
            }

            // Ensure procedural textures exist first
            Texture2D cobble = GetCobblestoneTexture();
            Texture2D wallTex = GetWallStoneTexture();
            Texture2D sanctumDecal = GetSanctumFloorDecalTexture();
            Texture2D radialGlow = GetRadialGlowTexture();
            GetRainStreakTexture();

            // Stone & Architectural Materials (vibrant moonlit indigo-slate so silhouettes pop on mobile!)
            ObsidianStone = CreateOpaqueMaterial(ObsidianColor, 0.20f, 0.46f);
            WeatheredGranite = CreateOpaqueMaterial(GraniteColor, 0.12f, 0.36f, wallTex);
            WallStone = CreateOpaqueMaterial(new Color(0.265f, 0.255f, 0.375f, 1f), 0.10f, 0.32f, wallTex);
            WallStone.mainTextureScale = new Vector2(3f, 1.5f);

            GravestoneStone = CreateOpaqueMaterial(new Color(0.35f, 0.34f, 0.46f, 1f), 0.06f, 0.28f);
            OuterEarth = CreateOpaqueMaterial(new Color(0.135f, 0.125f, 0.205f, 1f), 0.02f, 0.16f);

            // Wet moonlit cobblestones tiled cleanly across the 110m x 110m courtyard
            CrackedFloorStone = CreateOpaqueMaterial(new Color(0.84f, 0.84f, 0.96f, 1f), 0.10f, 0.42f, cobble);
            CrackedFloorStone.mainTextureScale = new Vector2(28f, 28f);

            SanctumRuneFloor = CreateTransparentTexturedMaterial(
                new Color(1.35f, 0.20f, 0.36f, 0.82f),
                sanctumDecal,
                true);
            SanctumRuneFloor.renderQueue = 2995;

            // Metals & Cloth (higher contrast & crisp specular rim smoothness)
            AgedIron = CreateOpaqueMaterial(new Color(0.28f, 0.28f, 0.36f, 1f), 0.70f, 0.54f);
            DarkSteel = CreateOpaqueMaterial(new Color(0.38f, 0.42f, 0.54f, 1f), 0.78f, 0.68f);
            AntiqueGold = CreateEmissiveMaterial(AntiqueGoldColor, AntiqueGoldColor, 0.18f, 0.84f, 0.74f);
            DarkLeather = CreateOpaqueMaterial(new Color(0.25f, 0.18f, 0.22f, 1f), 0.10f, 0.36f);
            RustyBlade = CreateOpaqueMaterial(new Color(0.52f, 0.34f, 0.26f, 1f), 0.58f, 0.42f);

            CrimsonCloak = CreateEmissiveMaterial(
                CrimsonCloakColor,
                new Color(0.76f, 0.10f, 0.20f, 1f),
                0.52f,
                0.08f,
                0.34f);

            // HDR Overdrive Emissive Gameplay Accents (>1.0 intensity drives GPU Bloom halo!)
            BloodGlow = CreateEmissiveMaterial(BloodGlowColor, BloodGlowColor, 2.6f, 0.15f, 0.5f);
            SoulCyanGlow = CreateEmissiveMaterial(SoulCyanColor, SoulCyanColor, 2.4f, 0.1f, 0.65f);
            AbyssVioletGlow = CreateEmissiveMaterial(AbyssVioletColor, AbyssVioletColor, 2.3f, 0.15f, 0.55f);
            HolyGoldGlow = CreateEmissiveMaterial(HolyGoldColor, HolyGoldColor, 2.5f, 0.2f, 0.65f);
            BrimstoneOrangeGlow = CreateEmissiveMaterial(BrimstoneOrangeColor, BrimstoneOrangeColor, 2.6f, 0.1f, 0.45f);
            GhoulEyeGlow = CreateEmissiveMaterial(new Color(0.95f, 0.78f, 0.25f, 1f), new Color(1.0f, 0.75f, 0.20f, 1f), 2.3f, 0f, 0.4f);
            HealGreenGlow = CreateEmissiveMaterial(HealGreenColor, HealGreenColor, 2.3f, 0.1f, 0.5f);
            FrostIceGlow = CreateEmissiveMaterial(FrostIceColor, FrostIceColor, 2.35f, 0.15f, 0.72f);
            LustMagentaGlow = CreateEmissiveMaterial(LustMagentaColor, LustMagentaColor, 2.55f, 0.15f, 0.60f);
            ShrineTealGlow = CreateEmissiveMaterial(ShrineTealColor, ShrineTealColor, 2.40f, 0.12f, 0.65f);
            PortalVioletGlow = CreateEmissiveMaterial(PortalVioletColor, PortalVioletColor, 2.65f, 0.18f, 0.70f);
            GoldChestTrim = CreateEmissiveMaterial(HolyGoldColor, new Color(1.00f, 0.78f, 0.26f, 1f), 1.35f, 0.86f, 0.78f);

            // Enemy Specific Materials (crisp silhouettes against moonlit indigo flagstones)
            BoneIvory = CreateEmissiveMaterial(BoneIvoryColor, new Color(0.84f, 0.80f, 0.70f, 1f), 0.14f, 0.06f, 0.42f);
            GhoulFlesh = CreateEmissiveMaterial(
                new Color(0.42f, 0.60f, 0.46f, 1f),
                new Color(0.18f, 0.42f, 0.24f, 1f),
                0.16f,
                0.06f,
                0.38f);
            AcolyteRobe = CreateEmissiveMaterial(
                new Color(0.54f, 0.09f, 0.22f, 1f),
                new Color(0.58f, 0.06f, 0.18f, 1f),
                0.55f,
                0.08f,
                0.32f);

            WraithMist = CreateEmissiveMaterial(
                new Color(0.28f, 0.26f, 0.54f, 1f),
                new Color(0.34f, 0.64f, 0.96f, 1f),
                1.35f,
                0.08f,
                0.44f);

            BossArmor = CreateEmissiveMaterial(
                new Color(0.20f, 0.17f, 0.28f, 1f),
                new Color(0.58f, 0.08f, 0.18f, 1f),
                0.64f,
                0.78f,
                0.72f);

            BossMantle = CreateEmissiveMaterial(
                new Color(0.52f, 0.08f, 0.16f, 1f),
                new Color(0.84f, 0.10f, 0.22f, 1f),
                0.95f,
                0.12f,
                0.36f);

            StainedGlassCrimson = CreateEmissiveMaterial(
                new Color(0.55f, 0.08f, 0.18f, 1f),
                new Color(0.88f, 0.12f, 0.26f, 1f),
                2.35f,
                0.15f,
                0.82f);

            // Hit Flash & Contact Shadow
            HitFlashWhite = CreateEmissiveMaterial(Color.white, Color.white, 2.5f, 0f, 0.15f);

            ShadowDecal = CreateTransparentTexturedMaterial(
                new Color(0.015f, 0.01f, 0.025f, 0.68f),
                radialGlow,
                false);
            ShadowDecal.renderQueue = 2990;

            // Particle Materials (neutral white tint so ParticleSystem startColor drives exact hue)
            ParticleAdditive = CreateParticleMaterial(radialGlow, true);
            ParticleAlphaBlended = CreateParticleMaterial(radialGlow, false);

            // Cached Shared Projectile / Aura / Pool Transparent HDR Materials (zero runtime allocation)
            ScytheAuraMat = CreateTransparentTexturedMaterial(
                new Color(1.55f, 0.20f, 0.36f, 0.62f),
                radialGlow,
                true);
            ScytheAuraMat.renderQueue = 3003;

            SoulLanternHaloMat = CreateTransparentTexturedMaterial(
                new Color(0.34f, 1.45f, 1.55f, 0.62f),
                radialGlow,
                true);
            SoulLanternHaloMat.renderQueue = 3003;

            FlamePoolRingMat = CreateTransparentTexturedMaterial(
                new Color(1.85f, 0.72f, 0.16f, 0.94f),
                GetRuneRingTexture(),
                true);
            FlamePoolRingMat.renderQueue = 3002;

            FlamePoolCoreMat = CreateTransparentTexturedMaterial(
                new Color(1.60f, 0.36f, 0.10f, 0.80f),
                radialGlow,
                true);
            FlamePoolCoreMat.renderQueue = 3001;

            BossAuraRingMat = CreateTransparentTexturedMaterial(
                new Color(1.65f, 0.18f, 0.32f, 0.85f),
                GetRuneRingTexture(),
                true);
            BossAuraRingMat.renderQueue = 2998;

            _initialized = true;
        }

        public static Shader FindShaderSafe(params string[] candidateNames)
        {
            if (candidateNames != null)
            {
                for (int i = 0; i < candidateNames.Length; i++)
                {
                    if (string.IsNullOrEmpty(candidateNames[i]))
                    {
                        continue;
                    }

                    Shader candidate = Shader.Find(candidateNames[i]);
                    if (candidate != null)
                    {
                        return candidate;
                    }
                }
            }

            Shader fallback = Shader.Find("Standard");
            if (fallback != null) return fallback;

            fallback = Shader.Find("Unlit/Color");
            if (fallback != null) return fallback;

            return Shader.Find("Sprites/Default");
        }

        public static Material CreateOpaqueMaterial(Color baseColor, float metallic = 0f, float smoothness = 0.25f, Texture2D mainTex = null)
        {
            Shader shader = FindShaderSafe("Standard", "Unlit/Color", "Sprites/Default");
            Material mat = new Material(shader);
            mat.color = baseColor;

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", baseColor);
            }
            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", Mathf.Clamp01(metallic));
            }
            if (mat.HasProperty("_Glossiness"))
            {
                mat.SetFloat("_Glossiness", Mathf.Clamp01(smoothness));
            }
            if (mainTex != null && mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", mainTex);
            }

            return mat;
        }

        public static Material CreateEmissiveMaterial(Color baseColor, Color emissionColor, float emissionIntensity = 2.0f, float metallic = 0.1f, float smoothness = 0.4f)
        {
            Material mat = CreateOpaqueMaterial(baseColor, metallic, smoothness, null);
            Color hdrEmission = emissionColor * emissionIntensity;
            hdrEmission.a = 1f;

            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                mat.SetColor("_EmissionColor", hdrEmission);
            }
            else if (mat.HasProperty("_Color"))
            {
                Color hdrFallback = baseColor + emissionColor * (emissionIntensity * 0.45f);
                hdrFallback.a = 1f;
                mat.SetColor("_Color", hdrFallback);
            }

            return mat;
        }

        public static Material CreateHeroTintedMaterial(Color baseColor, Color emissionColor, float emissionIntensity = 0f)
        {
            HeroMatKey key = new HeroMatKey(baseColor, emissionColor, emissionIntensity);
            Material cached;
            if (_heroTintedMaterials.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            Material mat;
            if (emissionIntensity > 0.001f)
            {
                mat = CreateEmissiveMaterial(baseColor, emissionColor, emissionIntensity, 0.26f, 0.56f);
            }
            else
            {
                mat = CreateOpaqueMaterial(baseColor, 0.24f, 0.50f);
            }

            mat.name = "Procedural_HeroTintedMat";
            if (_heroTintedMaterials.Count < 64 || _heroTintedMaterials.ContainsKey(key))
            {
                _heroTintedMaterials[key] = mat;
            }

            return mat;
        }

        public static Material CreateTransparentMaterial(Color color, bool additive = false)
        {
            return CreateTransparentTexturedMaterial(color, GetRadialGlowTexture(), additive);
        }

        public static Material CreateTransparentTexturedMaterial(Color color, Texture2D mainTex, bool additive = false)
        {
            Shader shader = additive
                ? FindShaderSafe("Legacy Shaders/Particles/Additive", "Particles/Standard Unlit", "Sprites/Default")
                : FindShaderSafe("Legacy Shaders/Particles/Alpha Blended", "Particles/Standard Unlit", "Sprites/Default");

            Material mat = new Material(shader);
            ConfigureTransparentShaderMode(mat, shader, additive);
            SetTransparentMaterialColor(mat, color, additive);

            if (mainTex != null && mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", mainTex);
            }

            mat.renderQueue = 3000;
            return mat;
        }

        public static Material CreateTransparentSolidMaterial(Color color, bool additive = false)
        {
            return CreateTransparentTexturedMaterial(color, null, additive);
        }

        public static void SetTransparentMaterialColor(Material mat, Color color, bool additive = false)
        {
            if (mat == null) return;

            if (mat.HasProperty("_TintColor"))
            {
                // Legacy Particle shaders multiply output by 2.0 * _TintColor (supports HDR RGB > 1.0 for GPU Bloom)
                float mult = additive ? 0.58f : 0.50f;
                mat.SetColor("_TintColor", new Color(color.r * mult, color.g * mult, color.b * mult, Mathf.Clamp01(color.a) * 0.5f));
            }
            else if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }
        }

        public static Texture2D GetRainStreakTexture()
        {
            if (_rainStreakTex != null) return _rainStreakTex;

            const int width = 16;
            const int height = 64;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            tex.name = "Procedural_RainStreak16x64";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[width * height];
            const float halfW = width * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;

                // Tapered vertical droplet/streak profile: long trailing tail -> bright droplet head -> clean zero tip
                float vProfile;
                if (v <= 0.72f)
                {
                    float tailT = Mathf.Clamp01(v / 0.72f);
                    vProfile = Mathf.Pow(Mathf.Sin(tailT * Mathf.PI * 0.5f), 1.35f);
                }
                else
                {
                    float headT = Mathf.Clamp01((v - 0.72f) / 0.28f);
                    vProfile = Mathf.Cos(headT * Mathf.PI * 0.5f);
                }

                // Guarantee zero border bleed at top & bottom rows
                float vEdgeMask = Mathf.SmoothStep(0f, 0.06f, v) * (1f - Mathf.SmoothStep(0.94f, 1.0f, v));
                vProfile *= vEdgeMask;

                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f - halfW) / halfW);
                    float uFalloff = Mathf.Clamp01(1f - dx);

                    // Crisp hot center filament + soft outer glow halo, zero at left/right edges
                    float core = Mathf.Pow(uFalloff, 3.2f);
                    float halo = Mathf.Pow(uFalloff, 1.35f) * 0.42f;
                    float uProfile = Mathf.Clamp01(core + halo) * (1f - Mathf.SmoothStep(0.88f, 1.0f, dx));

                    float alpha = Mathf.Clamp01(uProfile * vProfile);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            _rainStreakTex = tex;
            return _rainStreakTex;
        }

        public static Material GetWeatherStreakMaterial(Color tint)
        {
            int qr = Mathf.Clamp(Mathf.RoundToInt(tint.r * 100f), 0, 1000);
            int qg = Mathf.Clamp(Mathf.RoundToInt(tint.g * 100f), 0, 1000);
            int qb = Mathf.Clamp(Mathf.RoundToInt(tint.b * 100f), 0, 1000);
            int qa = Mathf.Clamp(Mathf.RoundToInt(tint.a * 100f), 0, 100);
            int key = (((qr * 1009) ^ qg) * 1009 ^ qb) * 131 ^ qa;

            Material cached;
            if (_weatherStreakMaterials.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            Material mat = CreateParticleMaterial(GetRainStreakTexture(), true);
            mat.name = "Procedural_WeatherStreakAdditive";

            if (mat.HasProperty("_TintColor"))
            {
                // 0.5 * 2.0 == 1.0 exact pass-through scaled by HDR tint
                mat.SetColor("_TintColor", new Color(tint.r * 0.5f, tint.g * 0.5f, tint.b * 0.5f, Mathf.Clamp01(tint.a) * 0.5f));
            }
            else if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", tint);
            }

            mat.renderQueue = 3012;
            if (_weatherStreakMaterials.Count < 24)
            {
                _weatherStreakMaterials[key] = mat;
            }

            return mat;
        }

        public static Material GetRainStreakMaterial()
        {
            return GetWeatherStreakMaterial(Color.white);
        }

        public static Material GetRainSplashRingMaterial()
        {
            if (_rainSplashRingMat != null)
            {
                return _rainSplashRingMat;
            }

            _rainSplashRingMat = CreateParticleMaterial(GetRuneRingTexture(), true);
            _rainSplashRingMat.name = "Procedural_RainSplashRingAdditive";
            _rainSplashRingMat.renderQueue = 3009;
            return _rainSplashRingMat;
        }

        private static Material CreateParticleMaterial(Texture2D mainTex, bool additive)
        {
            Shader shader = additive
                ? FindShaderSafe("Legacy Shaders/Particles/Additive", "Particles/Standard Unlit", "Sprites/Default")
                : FindShaderSafe("Legacy Shaders/Particles/Alpha Blended", "Particles/Standard Unlit", "Sprites/Default");

            Material mat = new Material(shader);
            ConfigureTransparentShaderMode(mat, shader, additive);

            if (mat.HasProperty("_TintColor"))
            {
                // 0.5 * 2.0 == 1.0 neutral pass-through for ParticleSystem vertex colors
                mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            }
            else if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", Color.white);
            }

            if (mainTex != null && mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", mainTex);
            }

            mat.renderQueue = 3010;
            return mat;
        }

        private static void ConfigureTransparentShaderMode(Material mat, Shader shader, bool additive)
        {
            if (mat == null || shader == null) return;

            if (shader.name == "Particles/Standard Unlit")
            {
                mat.SetFloat("_Mode", additive ? 4f : 2f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
        }

        public static Texture2D GetCobblestoneTexture()
        {
            if (_cobblestoneTex != null) return _cobblestoneTex;

            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "Procedural_GothicCobblestone";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;

            Color[] pixels = new Color[size * size];

            const int rows = 4;
            const int cols = 4;
            int rowH = size / rows;
            int colW = size / cols;

            for (int y = 0; y < size; y++)
            {
                int row = y / rowH;
                int localY = y % rowH;
                int xOffset = (row % 2 == 1) ? (colW / 2) : 0;

                for (int x = 0; x < size; x++)
                {
                    int shiftedX = (x + xOffset) % size;
                    int col = shiftedX / colW;
                    int localX = shiftedX % colW;

                    // Deterministic per-flagstone shade (brighter moonlit indigo-slate for crisp Hades readability)
                    float tileHash = Hash2D(col + row * 17, row * 31 + 7);
                    float tileTone = 0.34f + tileHash * 0.15f;

                    // Subtle weathered stone grain
                    float grain1 = Mathf.PerlinNoise(x * 0.09f + 11.3f, y * 0.09f + 4.7f);
                    float grain2 = Mathf.PerlinNoise(x * 0.24f + 27.1f, y * 0.24f + 19.4f);
                    float grain = (grain1 * 0.65f + grain2 * 0.35f) - 0.5f;

                    // Irregular grout border width
                    float edgeWobble = (Mathf.PerlinNoise(x * 0.12f, y * 0.12f) - 0.5f) * 2.2f;
                    int distEdgeX = Mathf.Min(localX, colW - 1 - localX);
                    int distEdgeY = Mathf.Min(localY, rowH - 1 - localY);
                    float distEdge = Mathf.Min(distEdgeX, distEdgeY) + edgeWobble;

                    float shade = tileTone + grain * 0.09f;

                    // Crisp stylized chisel bevel near flagstone edge
                    if (distEdge > 2.2f && distEdge < 5.8f)
                    {
                        if (localY < 6 || localX < 6)
                        {
                            shade += 0.072f;
                        }
                        else
                        {
                            shade -= 0.048f;
                        }
                    }

                    // Hairline gothic stone cracks on select tiles
                    if (tileHash > 0.58f)
                    {
                        float crackDist = Mathf.Abs((localX - localY * 0.85f) + (grain1 - 0.5f) * 14f - 10f);
                        if (crackDist < 1.1f && distEdge > 4f)
                        {
                            shade *= 0.48f;
                        }
                    }

                    // High-contrast recessed mortar seam so flagstones pop cleanly on mobile
                    float groutFactor = Mathf.Clamp01((distEdge - 1.2f) / 1.8f);
                    float finalVal = Mathf.Lerp(0.115f, shade, groutFactor);

                    // Lush moonlit indigo-slate tint with subtle moss/violet undertones
                    float moss = Mathf.Clamp01((grain1 - 0.62f) * 2.0f) * 0.04f;
                    Color c = new Color(
                        Mathf.Clamp01(finalVal * 0.93f),
                        Mathf.Clamp01(finalVal * 0.92f + moss),
                        Mathf.Clamp01(finalVal * 1.14f),
                        1f);

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            _cobblestoneTex = tex;
            return _cobblestoneTex;
        }

        public static Texture2D GetSanctumFloorDecalTexture()
        {
            if (_sanctumDecalTex != null) return _sanctumDecalTex;

            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "Procedural_SanctumRuneDecal";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx); // -PI..PI

                    float intensity = 0f;

                    // Outer twin concentric sanctum rings
                    intensity = Mathf.Max(intensity, RingBand(r, 0.91f, 0.026f));
                    intensity = Mathf.Max(intensity, RingBand(r, 0.77f, 0.022f));
                    intensity = Mathf.Max(intensity, RingBand(r, 0.44f, 0.020f));
                    intensity = Mathf.Max(intensity, RingBand(r, 0.16f, 0.018f));

                    // Rune glyph ticks between the two outer rings (24 rhythmic gothic bars)
                    if (r > 0.78f && r < 0.90f)
                    {
                        float sector = (angle + Mathf.PI) / (2f * Mathf.PI) * 24f;
                        float frac = sector - Mathf.Floor(sector);
                        int idx = Mathf.FloorToInt(sector);
                        float glyphWidth = (idx % 2 == 0) ? 0.24f : 0.14f;
                        if (Mathf.Abs(frac - 0.5f) < glyphWidth)
                        {
                            float radialFade = Mathf.Sin(Mathf.Clamp01((r - 0.78f) / 0.12f) * Mathf.PI);
                            intensity = Mathf.Max(intensity, 0.85f * radialFade);
                        }
                    }

                    // 8-pointed gothic star spokes inside middle band
                    if (r > 0.17f && r < 0.76f)
                    {
                        float starWave = Mathf.Abs(Mathf.Sin(angle * 4f));
                        float spokeThickness = 0.032f / Mathf.Max(r, 0.18f);
                        if (starWave < spokeThickness)
                        {
                            float t = 1f - (starWave / spokeThickness);
                            intensity = Mathf.Max(intensity, t * 0.78f);
                        }

                        // Inscribed gothic diamond / octagram lines
                        float cos4 = Mathf.Cos(angle * 4f);
                        float targetR = 0.52f + 0.16f * cos4;
                        float polyGlow = RingBand(r, targetR, 0.018f);
                        intensity = Mathf.Max(intensity, polyGlow * 0.9f);
                    }

                    // Central Blood Eclipse crescent glow
                    float eclipseOffsetDist = Mathf.Sqrt((dx - 0.045f) * (dx - 0.045f) + dy * dy);
                    if (r < 0.15f && eclipseOffsetDist > 0.115f)
                    {
                        intensity = Mathf.Max(intensity, 0.95f);
                    }

                    // Soft inner aura wash
                    if (r < 0.94f)
                    {
                        float softWash = Mathf.Pow(1f - Mathf.Clamp01(r / 0.94f), 1.8f) * 0.22f;
                        intensity = Mathf.Max(intensity, softWash);
                    }

                    // Hard fade to zero at edge to prevent quad border artifacts
                    float edgeMask = 1f - Mathf.SmoothStep(0.94f, 0.99f, r);
                    intensity = Mathf.Clamp01(intensity) * edgeMask;

                    // Pure white RGB with alpha mask so tint controls exact blood/gold glow
                    pixels[y * size + x] = new Color(1f, 0.92f, 0.92f, intensity);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            _sanctumDecalTex = tex;
            return _sanctumDecalTex;
        }

        public static Texture2D GetRadialGlowTexture()
        {
            if (_radialGlowTex != null) return _radialGlowTex;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "Procedural_RadialGlow";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float falloff = Mathf.Clamp01(1f - dist);
                    float alpha = falloff * falloff * (3f - 2f * falloff);
                    alpha = Mathf.Pow(alpha, 1.35f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            _radialGlowTex = tex;
            return _radialGlowTex;
        }

        public static Texture2D GetRuneRingTexture()
        {
            if (_runeRingTex != null) return _runeRingTex;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "Procedural_RuneRing";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);

                    float outer = RingBand(r, 0.90f, 0.055f);
                    float inner = RingBand(r, 0.72f, 0.03f) * 0.65f;
                    float ticks = 0f;
                    if (r > 0.74f && r < 0.88f)
                    {
                        float s = Mathf.Sin(angle * 16f);
                        if (s > 0.55f) ticks = 0.7f;
                    }
                    float fill = Mathf.Clamp01(1f - r) * 0.28f;
                    float edge = 1f - Mathf.SmoothStep(0.95f, 0.99f, r);
                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(outer, inner), Mathf.Max(ticks, fill))) * edge;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            _runeRingTex = tex;
            return _runeRingTex;
        }

        private static Texture2D GetWallStoneTexture()
        {
            if (_wallStoneTex != null) return _wallStoneTex;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "Procedural_GothicWallStone";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            const int rows = 4;
            const int cols = 2;
            int rowH = size / rows;
            int colW = size / cols;

            for (int y = 0; y < size; y++)
            {
                int row = y / rowH;
                int ly = y % rowH;
                int offset = (row % 2 == 1) ? colW / 2 : 0;

                for (int x = 0; x < size; x++)
                {
                    int sx = (x + offset) % size;
                    int col = sx / colW;
                    int lx = sx % colW;

                    float h = Hash2D(col * 13 + row, row * 29 + 5);
                    float noise = Mathf.PerlinNoise(x * 0.14f + 3f, y * 0.14f + 9f) - 0.5f;
                    float val = 0.72f + h * 0.24f + noise * 0.12f;

                    int distEdge = Mathf.Min(Mathf.Min(lx, colW - 1 - lx), Mathf.Min(ly, rowH - 1 - ly));
                    float mortar = Mathf.Clamp01((distEdge - 0.8f) / 1.5f);
                    float shade = Mathf.Lerp(0.30f, val, mortar);

                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(shade * 0.96f),
                        Mathf.Clamp01(shade * 0.95f),
                        Mathf.Clamp01(shade * 1.07f),
                        1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            _wallStoneTex = tex;
            return _wallStoneTex;
        }

        private static float RingBand(float r, float center, float halfWidth)
        {
            float d = Mathf.Abs(r - center);
            if (d >= halfWidth) return 0f;
            float t = 1f - (d / halfWidth);
            return t * t;
        }

        private static float Hash2D(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            n = n ^ (n >> 16);
            return (n & 0x7fffffff) / (float)0x7fffffff;
        }
    }
}
