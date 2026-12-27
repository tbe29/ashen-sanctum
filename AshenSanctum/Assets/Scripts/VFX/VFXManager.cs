using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    /// <summary>
    /// Maximum-Overdrive Pooled Gothic VFX Engine for Ashen Sanctum.
    /// Features 64 pooled HDR particle emitters, 16 pooled per-pixel dynamic point lights,
    /// 72 pooled zero-Rigidbody ballistic 3D shatter debris shards, 36 lingering dual-layer
    /// ground blood/rune/scorch decals, 14 3D Ashen Warden dash afterimages, pooled 3D rings,
    /// slashes, domes, and multi-branched 14m forked Cathedral Sky-Bolts.
    /// </summary>
    public class VFXManager : MonoBehaviour
    {
        public static VFXManager Instance { get; private set; }

        private const int ParticlePoolSize = 64;
        private const int LightPoolSize = 16;
        private const int DebrisPoolSize = 72;
        private const int DecalPoolSize = 36;
        private const int AfterimagePoolSize = 14;
        private const int RingPoolSize = 32;
        private const int SlashPoolSize = 20;
        private const int DomePoolSize = 10;
        private const int BoltPoolSize = 10;
        private const int ChainBeamPoolSize = 24;

        private const float DebrisGravity = -22f;
        private const float DebrisGroundY = 0.08f;
        private const float DecalGroundY = 0.025f;

        private enum DecalStyle
        {
            BloodStain,
            GoldenRuneBrand,
            CharredMagmaScorch,
            AbyssalVoidBrand,
            CrimsonRuneBrand,
            FrostRuneBrand
        }

        private enum DebrisTheme
        {
            GoreAndBone,
            SoulCrystalShatter,
            MoltenCinders,
            VolcanicCataclysm,
            LightningSlag,
            FrostShards,
            GoldTreasureShards,
            EvolutionCrystalShards
        }

        private struct PooledLightSlot
        {
            public GameObject Go;
            public Transform Trans;
            public Light LightComp;
            public bool Active;
            public bool Unscaled;
            public float Elapsed;
            public float Duration;
            public float PeakIntensity;
            public float CurrentIntensity;
            public float BaseRange;
            public float FlickerSeed;
        }

        private struct PooledDebrisSlot
        {
            public GameObject Go;
            public Transform Trans;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public bool Active;
            public bool Unscaled;
            public Vector3 Position;
            public Vector3 Velocity;
            public Vector3 AngularVelocity;
            public Vector3 BaseScale;
            public float Elapsed;
            public float Duration;
        }

        private struct PooledDecalSlot
        {
            public GameObject Go;
            public Transform Trans;
            public Material StainMat;
            public Material GlowMat;
            public Color StainColor;
            public Color GlowColor;
            public Vector3 TargetScale;
            public bool Active;
            public float Elapsed;
            public float Duration;
        }

        private struct PooledAfterimageSlot
        {
            public GameObject Go;
            public Transform Trans;
            public Material CyanMat;
            public Material CrimsonMat;
            public Color BaseCyan;
            public Color BaseCrimson;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public bool Active;
            public float Elapsed;
            public float Duration;
        }

        private struct PooledMeshFxSlot
        {
            public GameObject Go;
            public Transform Trans;
            public Material Mat;
            public Color BaseColor;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public float SpinSpeedY;
            public float Elapsed;
            public float Duration;
            public bool Unscaled;
            public bool Active;
        }

        private struct PooledBoltSlot
        {
            public GameObject Root;
            public LineRenderer TrunkCore;
            public LineRenderer TrunkAura;
            public LineRenderer[] BranchCores;
            public LineRenderer[] BranchAuras;
            public Material CoreMat;
            public Material AuraMat;
            public Vector3[] TrunkBasePts;
            public Vector3[] TrunkWorkPts;
            public Vector3[][] BranchBasePts;
            public Vector3[][] BranchWorkPts;
            public float CoreStartW;
            public float CoreEndW;
            public float AuraStartW;
            public float AuraEndW;
            public float Elapsed;
            public float Duration;
            public float NextJitterTime;
            public bool Active;
        }

        private struct PooledChainBeamSlot
        {
            public GameObject Root;
            public LineRenderer CoreLine;
            public LineRenderer AuraLine;
            public Material CoreMat;
            public Material AuraMat;
            public Vector3[] BasePts;
            public Vector3[] WorkPts;
            public Color BaseColor;
            public float CoreWidth;
            public float AuraWidth;
            public float Elapsed;
            public float Duration;
            public float NextJitterTime;
            public bool Active;
        }

        private Transform _vfxContainer;
        private Transform _poolContainer;

        private readonly List<ParticleSystem> _burstPool = new List<ParticleSystem>(ParticlePoolSize);
        private readonly List<ParticleSystemRenderer> _burstRenderers = new List<ParticleSystemRenderer>(ParticlePoolSize);
        private int _poolCursor;

        private PooledLightSlot[] _lightPool;
        private int _lightCursor;

        private PooledDebrisSlot[] _debrisPool;
        private int _debrisCursor;

        private PooledDecalSlot[] _decalPool;
        private int _decalCursor;

        private PooledAfterimageSlot[] _afterimagePool;
        private int _afterimageCursor;

        private PooledMeshFxSlot[] _ringPool;
        private int _ringCursor;

        private PooledMeshFxSlot[] _slashPool;
        private int _slashCursor;

        private PooledMeshFxSlot[] _domePool;
        private int _domeCursor;

        private PooledBoltSlot[] _boltPool;
        private int _boltCursor;

        private PooledChainBeamSlot[] _chainBeamPool;
        private int _chainBeamCursor;

        private Material _hdrParticleAdditiveMat;
        private Mesh _cachedCubeMesh;
        private Mesh _cachedCrystalMesh;
        private Mesh _cachedSplinterConeMesh;
        private Mesh _cachedDoubleRingMesh;
        private Mesh _cachedSlashCrescentMesh;
        private Mesh _cachedSphereMesh;

        private bool _containersReady;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureContainers();
        }

        private void OnEnable()
        {
            GameEvents.OnSpawnVfx += HandleSpawnVfx;
        }

        private void OnDisable()
        {
            GameEvents.OnSpawnVfx -= HandleSpawnVfx;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            DestroyPooledMaterials();
        }

        private void Update()
        {
            if (!_containersReady)
            {
                return;
            }

            float dt = Time.deltaTime;
            float unscaledDt = Time.unscaledDeltaTime;

            UpdatePooledLights(dt, unscaledDt);
            UpdatePooledMeshFx(_ringPool, dt, unscaledDt);
            UpdatePooledMeshFx(_slashPool, dt, unscaledDt);
            UpdatePooledMeshFx(_domePool, dt, unscaledDt);
            UpdatePooledDebris(dt, unscaledDt);

            if (dt > 0f)
            {
                UpdatePooledDecals(dt);
                UpdatePooledAfterimages(dt);
                UpdatePooledBolts(dt);
                UpdatePooledChainBeams(dt);
            }
        }

        private void HandleSpawnVfx(VfxType type, Vector3 position, Quaternion rotation, float scale)
        {
            SpawnVfx(type, position, rotation, scale);
        }

        public void SpawnVfx(VfxType type, Vector3 position, Quaternion rotation, float scale = 1f)
        {
            MaterialPalette.Initialize();
            EnsureContainers();

            float s = Mathf.Max(0.15f, scale);

            switch (type)
            {
                case VfxType.BloodSlash:
                    SpawnBloodSlashVfx(position, rotation, s);
                    break;
                case VfxType.HitSpark:
                    SpawnHitSparkVfx(position, s);
                    break;
                case VfxType.CritImpact:
                    SpawnCritImpactVfx(position, rotation, s);
                    break;
                case VfxType.EnemyDeathBurst:
                    SpawnEnemyDeathBurstVfx(position, s);
                    break;
                case VfxType.SoulDetonation:
                    SpawnSoulDetonationVfx(position, s);
                    break;
                case VfxType.LightningStrike:
                    Vector3 groundPos = new Vector3(position.x, 0f, position.z);
                    SpawnLightningBolt(groundPos + Vector3.up * 15.5f, groundPos, Mathf.Max(1.8f, s));
                    break;
                case VfxType.LevelUpPillar:
                    SpawnLevelUpPillarVfx(position, s);
                    break;
                case VfxType.DashTrail:
                    SpawnDashTrailVfx(position, rotation, s);
                    break;
                case VfxType.DashAfterimage:
                    SpawnDashAfterimageVfx(position, rotation, s);
                    break;
                case VfxType.DashShockwave:
                    SpawnDashShockwaveVfx(position, rotation, s);
                    break;
                case VfxType.AbyssalImpact:
                    SpawnAbyssalImpactVfx(position, s);
                    break;
                case VfxType.FlameExplosion:
                    SpawnFlameExplosionVfx(position, s);
                    break;
                case VfxType.BossSlamTelegraph:
                    SpawnTelegraphCircle(position, Mathf.Max(1.5f, s), 1.25f, MaterialPalette.BloodGlowColor);
                    break;
                case VfxType.BossSlamExplosion:
                    SpawnBossSlamExplosionVfx(position, s);
                    break;
                case VfxType.HealBurst:
                    SpawnHealBurstVfx(position, s);
                    break;
                case VfxType.ChainWhip:
                    SpawnChainWhipVfx(position, rotation, s);
                    break;
                case VfxType.FrostNova:
                    SpawnFrostNovaVfx(position, s);
                    break;
                case VfxType.ChestBurst:
                    SpawnChestBurstVfx(position, s);
                    break;
                case VfxType.ShrineActivate:
                    SpawnShrineActivateVfx(position, s);
                    break;
                case VfxType.PortalVortex:
                    SpawnPortalVortexVfx(position, s);
                    break;
                case VfxType.WeaponEvolve:
                    SpawnWeaponEvolveVfx(position, s);
                    break;
            }
        }

        /// <summary>
        /// Zero-GC pooled jagged/arched HDR LineRenderer beam connecting fromPos to toPos.
        /// Powers both Lust's Blood Chains and Cathedral Lightning Lv 5 Wrath Tempest chain-lightning.
        /// </summary>
        public void SpawnChainBeam(Vector3 fromPos, Vector3 toPos, Color color, float duration = 0.24f)
        {
            MaterialPalette.Initialize();
            EnsureContainers();

            if (_chainBeamPool == null || _chainBeamPool.Length == 0)
            {
                return;
            }

            int chosenIdx = -1;
            for (int i = 0; i < _chainBeamPool.Length; i++)
            {
                int idx = (_chainBeamCursor + i) % _chainBeamPool.Length;
                if (!_chainBeamPool[idx].Active)
                {
                    chosenIdx = idx;
                    break;
                }
            }

            if (chosenIdx < 0)
            {
                chosenIdx = _chainBeamCursor;
            }
            _chainBeamCursor = (chosenIdx + 1) % _chainBeamPool.Length;

            PooledChainBeamSlot slot = _chainBeamPool[chosenIdx];
            slot.Active = true;
            slot.Elapsed = 0f;
            slot.Duration = Mathf.Max(0.08f, duration);
            slot.NextJitterTime = 0.048f;
            slot.BaseColor = color;

            Vector3 delta = toPos - fromPos;
            float dist = delta.magnitude;
            Vector3 dir = dist > 0.001f ? (delta / dist) : Vector3.forward;
            Vector3 lateral = Vector3.Cross(dir, Vector3.up);
            if (lateral.sqrMagnitude < 0.001f)
            {
                lateral = Vector3.right;
            }
            else
            {
                lateral.Normalize();
            }

            float archHeight = Mathf.Clamp(dist * 0.14f, 0.20f, 0.90f);
            float kinkAmp = Mathf.Clamp(dist * 0.095f, 0.14f, 0.48f);
            float flip = (Random.value > 0.5f) ? 1f : -1f;

            int count = slot.BasePts.Length;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 p = Vector3.Lerp(fromPos, toPos, t);
                if (i > 0 && i < count - 1)
                {
                    float sinArc = Mathf.Sin(t * Mathf.PI);
                    float zig = ((i % 2 == 0) ? 1f : -1f) * flip;
                    p += Vector3.up * (sinArc * archHeight + Random.Range(-0.10f, 0.14f) * sinArc);
                    p += lateral * (zig * kinkAmp * sinArc * Random.Range(0.55f, 1.15f));
                }
                slot.BasePts[i] = p;
                slot.WorkPts[i] = p;
            }

            slot.CoreLine.SetPositions(slot.WorkPts);
            slot.AuraLine.SetPositions(slot.WorkPts);
            slot.CoreLine.startWidth = slot.CoreWidth;
            slot.CoreLine.endWidth = slot.CoreWidth * 0.78f;
            slot.AuraLine.startWidth = slot.AuraWidth;
            slot.AuraLine.endWidth = slot.AuraWidth * 0.78f;

            Color coreCol = Color.Lerp(color, Color.white, 0.65f);
            MaterialPalette.SetTransparentMaterialColor(slot.CoreMat, Hdr(coreCol, 2.55f, 1.0f), true);
            MaterialPalette.SetTransparentMaterialColor(slot.AuraMat, Hdr(color, 2.30f, 0.92f), true);

            slot.Root.SetActive(true);
            _chainBeamPool[chosenIdx] = slot;
        }

        /// <summary>
        /// Zero-allocation 16-slot pooled per-pixel dynamic point light flash.
        /// Casts vivid flickering spell, slash, lightning, and explosion light onto the gothic stone floor and monsters.
        /// </summary>
        public void SpawnDynamicLightFlash(Vector3 pos, Color color, float peakIntensity, float range, float duration, bool unscaled = false)
        {
            EnsureContainers();
            if (_lightPool == null || _lightPool.Length == 0 || peakIntensity <= 0.01f || duration <= 0.01f)
            {
                return;
            }

            int chosenIdx = -1;
            for (int i = 0; i < _lightPool.Length; i++)
            {
                int idx = (_lightCursor + i) % _lightPool.Length;
                if (!_lightPool[idx].Active)
                {
                    chosenIdx = idx;
                    break;
                }
            }

            // Priority-aware recycling: replace the dimmest currently fading light so colossal blasts never get stolen
            if (chosenIdx < 0)
            {
                float lowestIntensity = float.MaxValue;
                chosenIdx = _lightCursor;
                for (int i = 0; i < _lightPool.Length; i++)
                {
                    if (_lightPool[i].CurrentIntensity < lowestIntensity)
                    {
                        lowestIntensity = _lightPool[i].CurrentIntensity;
                        chosenIdx = i;
                    }
                }
            }

            _lightCursor = (chosenIdx + 1) % _lightPool.Length;

            // Normalize hue safely if an HDR color (> 1.0) was passed
            float maxChannel = Mathf.Max(1f, Mathf.Max(color.r, Mathf.Max(color.g, color.b)));
            Color safeLightColor = new Color(
                Mathf.Clamp01(color.r / maxChannel),
                Mathf.Clamp01(color.g / maxChannel),
                Mathf.Clamp01(color.b / maxChannel),
                1f);

            Vector3 lightPos = pos;
            if (lightPos.y < 0.85f)
            {
                lightPos.y = 1.15f;
            }

            PooledLightSlot slot = _lightPool[chosenIdx];
            slot.Active = true;
            slot.Unscaled = unscaled;
            slot.Elapsed = 0f;
            slot.Duration = Mathf.Max(0.05f, duration);
            slot.PeakIntensity = peakIntensity;
            slot.CurrentIntensity = peakIntensity;
            slot.BaseRange = Mathf.Max(1.5f, range);
            slot.FlickerSeed = Random.Range(0f, 50f);

            slot.Trans.position = lightPos;
            slot.LightComp.color = safeLightColor;
            slot.LightComp.range = slot.BaseRange * 1.06f;
            slot.LightComp.intensity = peakIntensity;
            slot.LightComp.enabled = true;
            slot.Go.SetActive(true);

            _lightPool[chosenIdx] = slot;
        }

        public GameObject SpawnTelegraphCircle(Vector3 position, float radius, float duration, Color color)
        {
            MaterialPalette.Initialize();
            EnsureContainers();

            float safeRadius = Mathf.Max(0.5f, radius);
            float safeDuration = Mathf.Max(0.15f, duration);

            GameObject root = new GameObject("BossTelegraphCircle");
            root.transform.SetParent(_vfxContainer, false);
            root.transform.position = new Vector3(position.x, 0.055f, position.z);
            root.transform.rotation = Quaternion.identity;

            Material outerMat = MaterialPalette.CreateTransparentSolidMaterial(
                Hdr(color, 1.85f, 0.94f),
                true);
            outerMat.renderQueue = 3006;

            GameObject outerRing = ProceduralMeshFactory.CreateMeshPart(
                "OuterPerimeterRing",
                ProceduralMeshFactory.CreateRingMesh(0.89f, 1.0f, 36),
                root.transform,
                Vector3.zero,
                Vector3.zero,
                new Vector3(safeRadius, 1f, safeRadius),
                outerMat,
                false);

            Material fillMat = MaterialPalette.CreateTransparentTexturedMaterial(
                Hdr(color, 1.55f, 0.54f),
                MaterialPalette.GetRuneRingTexture(),
                true);
            fillMat.renderQueue = 3005;

            GameObject fillDisc = ProceduralMeshFactory.CreatePart(
                "InnerFillDisc",
                PrimitiveType.Quad,
                root.transform,
                new Vector3(0f, -0.008f, 0f),
                new Vector3(90f, 0f, 0f),
                new Vector3(safeRadius * 0.30f, safeRadius * 0.30f, 1f),
                fillMat,
                false);

            Material innerEdgeMat = MaterialPalette.CreateTransparentSolidMaterial(
                Hdr(new Color(1f, 0.65f, 0.48f, 1f), 1.95f, 0.90f),
                true);
            innerEdgeMat.renderQueue = 3007;

            GameObject innerEdge = ProceduralMeshFactory.CreateMeshPart(
                "InnerExpandingRing",
                ProceduralMeshFactory.CreateRingMesh(0.92f, 1.0f, 32),
                root.transform,
                new Vector3(0f, 0.004f, 0f),
                Vector3.zero,
                new Vector3(safeRadius * 0.15f, 1f, safeRadius * 0.15f),
                innerEdgeMat,
                false);

            TelegraphCircleRunner runner = root.AddComponent<TelegraphCircleRunner>();
            runner.Init(
                outerRing.transform,
                fillDisc.transform,
                innerEdge.transform,
                outerMat,
                fillMat,
                innerEdgeMat,
                safeRadius,
                safeDuration,
                color);

            return root;
        }

        /// <summary>
        /// Towering Multi-Branched Jagged 3D Forked Cathedral Sky-Bolt (>= 14m tall jagged trunk + 3 jagged side-branches)
        /// with blinding 7.5f dynamic golden-white light, triple shockwaves, 42 electric arcs, and glowing rune scorch brand.
        /// </summary>
        public void SpawnLightningBolt(Vector3 skyOrigin, Vector3 groundTarget, float aoeRadius)
        {
            MaterialPalette.Initialize();
            EnsureContainers();

            float safeAoe = Mathf.Max(1.2f, aoeRadius);
            Vector3 impactGround = new Vector3(groundTarget.x, 0.03f, groundTarget.z);
            Vector3 effectiveSky = skyOrigin;
            if (effectiveSky.y - impactGround.y < 14.2f)
            {
                effectiveSky.y = impactGround.y + 15.2f;
            }

            SpawnPooledForkedBolt(effectiveSky, impactGround, 0.36f);

            // Blinding 7.5f intensity golden-white dynamic point light (12m range)
            SpawnDynamicLightFlash(
                impactGround + Vector3.up * 1.85f,
                new Color(1.0f, 0.92f, 0.62f, 1f),
                7.5f,
                Mathf.Max(12.0f, safeAoe * 3.4f),
                0.36f,
                false);

            // Triple concentric shockwave rings
            SpawnGroundShockwaveRing(
                impactGround,
                0.15f,
                safeAoe * 0.72f,
                0.20f,
                Hdr(new Color(1.0f, 0.97f, 0.85f, 1f), 2.4f, 0.95f),
                false);
            SpawnGroundShockwaveRing(
                impactGround,
                0.28f,
                safeAoe * 1.12f,
                0.32f,
                Hdr(MaterialPalette.HolyGoldColor, 2.2f, 0.92f),
                false);
            SpawnGroundShockwaveRing(
                impactGround,
                0.35f,
                safeAoe * 1.38f,
                0.40f,
                Hdr(MaterialPalette.BloodGlowColor, 1.9f, 0.85f),
                false);

            // 42 high-velocity flying electric arcs
            EmitPooledParticles(
                impactGround + Vector3.up * 0.30f,
                Quaternion.identity,
                42,
                new Color(1.0f, 0.97f, 0.82f, 1f),
                MaterialPalette.HolyGoldColor,
                0.16f,
                0.40f,
                5.5f,
                15.5f,
                0.15f,
                0.38f,
                0.42f,
                0.35f,
                false,
                false,
                true,
                true);

            // Secondary upward crown sparks & molten stone chips
            SpawnShatterDebris(impactGround + Vector3.up * 0.25f, 4, 0.85f, DebrisTheme.LightningSlag);

            // Glowing golden cathedral ground scorch brand (2.2s fade)
            SpawnGroundDecal(impactGround, Mathf.Max(2.2f, safeAoe * 1.15f), 2.2f, DecalStyle.GoldenRuneBrand);
        }

        public void ClearActiveVfx()
        {
            if (_vfxContainer != null)
            {
                for (int i = _vfxContainer.childCount - 1; i >= 0; i--)
                {
                    Transform child = _vfxContainer.GetChild(i);
                    if (child != null)
                    {
                        child.gameObject.SetActive(false);
                        Destroy(child.gameObject);
                    }
                }
            }

            for (int i = 0; i < _burstPool.Count; i++)
            {
                ParticleSystem ps = _burstPool[i];
                if (ps != null)
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (_lightPool != null)
            {
                for (int i = 0; i < _lightPool.Length; i++)
                {
                    _lightPool[i].Active = false;
                    _lightPool[i].CurrentIntensity = 0f;
                    if (_lightPool[i].LightComp != null)
                    {
                        _lightPool[i].LightComp.enabled = false;
                    }
                    if (_lightPool[i].Go != null)
                    {
                        _lightPool[i].Go.SetActive(false);
                    }
                }
            }

            if (_debrisPool != null)
            {
                for (int i = 0; i < _debrisPool.Length; i++)
                {
                    _debrisPool[i].Active = false;
                    if (_debrisPool[i].Go != null)
                    {
                        _debrisPool[i].Go.SetActive(false);
                    }
                }
            }

            if (_decalPool != null)
            {
                for (int i = 0; i < _decalPool.Length; i++)
                {
                    _decalPool[i].Active = false;
                    if (_decalPool[i].Go != null)
                    {
                        _decalPool[i].Go.SetActive(false);
                    }
                }
            }

            if (_afterimagePool != null)
            {
                for (int i = 0; i < _afterimagePool.Length; i++)
                {
                    _afterimagePool[i].Active = false;
                    if (_afterimagePool[i].Go != null)
                    {
                        _afterimagePool[i].Go.SetActive(false);
                    }
                }
            }

            DeactivateMeshFxPool(_ringPool);
            DeactivateMeshFxPool(_slashPool);
            DeactivateMeshFxPool(_domePool);

            if (_boltPool != null)
            {
                for (int i = 0; i < _boltPool.Length; i++)
                {
                    _boltPool[i].Active = false;
                    if (_boltPool[i].Root != null)
                    {
                        _boltPool[i].Root.SetActive(false);
                    }
                }
            }

            if (_chainBeamPool != null)
            {
                for (int i = 0; i < _chainBeamPool.Length; i++)
                {
                    _chainBeamPool[i].Active = false;
                    if (_chainBeamPool[i].Root != null)
                    {
                        _chainBeamPool[i].Root.SetActive(false);
                    }
                }
            }
        }

        // =====================================================================
        // MAXIMUM OVERDRIVE GOTHIC VFX COMPOSITIONS
        // =====================================================================

        private static Color Hdr(Color c, float intensity, float alpha)
        {
            return new Color(c.r * intensity, c.g * intensity, c.b * intensity, alpha);
        }

        private static Vector3 ResolveMidHeight(Vector3 position, float defaultHeight)
        {
            return position.y > 0.25f
                ? position
                : new Vector3(position.x, position.y + defaultHeight, position.z);
        }

        private void SpawnBloodSlashVfx(Vector3 position, Quaternion rotation, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.95f);

            // Wide sweeping primary blazing crimson crescent wave
            SpawnPooledSlashArc(
                center,
                rotation,
                Hdr(new Color(1.0f, 0.16f, 0.28f, 1f), 2.25f, 0.95f),
                Vector3.one * (0.78f * scale),
                Vector3.one * (1.72f * scale),
                0.20f,
                340f,
                false);

            // Offset twin-arc fiery rose-gold / scarlet sub-wave
            Quaternion twinRot = rotation * Quaternion.Euler(11f, -16f, 15f);
            SpawnPooledSlashArc(
                center + Vector3.up * 0.06f,
                twinRot,
                Hdr(new Color(1.0f, 0.52f, 0.36f, 1f), 2.05f, 0.88f),
                Vector3.one * (0.64f * scale),
                Vector3.one * (1.50f * scale),
                0.17f,
                -280f,
                false);

            // 28 high-speed stretched blood-ember sparks
            EmitPooledParticles(
                center,
                rotation,
                28,
                MaterialPalette.BloodGlowColor,
                new Color(1.0f, 0.78f, 0.58f, 1f),
                0.14f,
                0.30f,
                4.8f * scale,
                11.8f * scale,
                0.12f * scale,
                0.28f * scale,
                0.42f * scale,
                0.25f,
                false,
                false,
                true,
                true);

            // Vivid crimson dynamic light flash onto cobblestones & nearby monsters
            SpawnDynamicLightFlash(
                center,
                MaterialPalette.BloodGlowColor,
                3.4f,
                6.5f * Mathf.Max(0.85f, scale),
                0.20f,
                false);
        }

        private void SpawnHitSparkVfx(Vector3 position, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.90f);

            // Fast micro impact shockwave ring tilted for crisp 3D isometric readability
            Quaternion ringRot = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0f, 360f), Random.Range(-25f, 25f));
            SpawnPooledRing(
                center,
                ringRot,
                Hdr(new Color(1.0f, 0.82f, 0.58f, 1f), 2.1f, 0.88f),
                new Vector3(0.14f * scale, 1f, 0.14f * scale),
                new Vector3(0.86f * scale, 1f, 0.86f * scale),
                0.15f,
                0f,
                false);

            // 22 bright white-hot -> crimson stretched impact sparks
            EmitPooledParticles(
                center,
                Quaternion.identity,
                22,
                new Color(1.0f, 0.96f, 0.82f, 1f),
                MaterialPalette.BloodGlowColor,
                0.12f,
                0.26f,
                4.2f * scale,
                10.5f * scale,
                0.11f * scale,
                0.25f * scale,
                0.26f,
                0.40f,
                false,
                false,
                true,
                true);

            SpawnDynamicLightFlash(center, new Color(1.0f, 0.45f, 0.38f, 1f), 1.9f, 3.8f, 0.11f, false);
        }

        private void SpawnCritImpactVfx(Vector3 position, Quaternion rotation, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.98f);
            Quaternion baseRot = (rotation == Quaternion.identity && Camera.main != null)
                ? Quaternion.LookRotation( Vector3.ProjectOnPlane(-Camera.main.transform.forward, Vector3.up).normalized, Vector3.up)
                : rotation;

            // Blinding Golden-Crimson X-Cross Slash Flare (two intersecting 3D crescents at +/-44 deg)
            SpawnPooledSlashArc(
                center,
                baseRot * Quaternion.Euler(0f, 0f, 44f),
                Hdr(new Color(1.0f, 0.92f, 0.48f, 1f), 2.55f, 0.96f),
                Vector3.one * (0.45f * scale),
                Vector3.one * (1.58f * scale),
                0.22f,
                120f,
                false);

            SpawnPooledSlashArc(
                center,
                baseRot * Quaternion.Euler(0f, 0f, -44f),
                Hdr(MaterialPalette.BloodGlowColor, 2.40f, 0.95f),
                Vector3.one * (0.45f * scale),
                Vector3.one * (1.58f * scale),
                0.22f,
                -120f,
                false);

            // Expanding Holy Gold shockwave ring + inner crimson flash ring
            SpawnGroundShockwaveRing(
                new Vector3(center.x, 0f, center.z),
                0.22f * scale,
                2.15f * scale,
                0.26f,
                Hdr(MaterialPalette.HolyGoldColor, 2.25f, 0.92f),
                false);

            SpawnPooledRing(
                center,
                Quaternion.Euler(18f, Random.Range(0f, 360f), 12f),
                Hdr(new Color(1.0f, 0.95f, 0.72f, 1f), 2.35f, 0.92f),
                new Vector3(0.20f * scale, 1f, 0.20f * scale),
                new Vector3(1.45f * scale, 1f, 1.45f * scale),
                0.20f,
                0f,
                false);

            // 38 high-velocity golden-crimson sparks
            EmitPooledParticles(
                center,
                Quaternion.identity,
                38,
                new Color(1.0f, 0.94f, 0.56f, 1f),
                MaterialPalette.BloodGlowColor,
                0.16f,
                0.36f,
                5.8f * scale,
                15.0f * scale,
                0.14f * scale,
                0.34f * scale,
                0.32f,
                0.35f,
                false,
                false,
                true,
                true);

            // 4.5f intensity golden-crimson dynamic point light flash
            SpawnDynamicLightFlash(
                center,
                new Color(1.0f, 0.68f, 0.28f, 1f),
                4.5f,
                7.6f * Mathf.Max(0.85f, scale),
                0.26f,
                false);
        }

        private void SpawnEnemyDeathBurstVfx(Vector3 position, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.78f);
            Vector3 ground = new Vector3(position.x, 0f, position.z);
            bool isHuge = scale >= 2.0f;

            // Ground crimson shockwave ring
            SpawnGroundShockwaveRing(
                ground,
                0.25f * scale,
                1.65f * scale,
                0.34f,
                Hdr(MaterialPalette.BloodGlowColor, 2.05f, 0.90f),
                false);

            // Erupting 36-particle crimson blood & dark ash geyser (26 HDR blood geyser + 10 dark ash smoke)
            EmitPooledParticles(
                center,
                Quaternion.identity,
                isHuge ? 56 : 26,
                MaterialPalette.BloodGlowColor,
                new Color(1.0f, 0.35f, 0.28f, 1f),
                0.26f,
                0.58f,
                3.2f * Mathf.Min(scale, 1.8f),
                9.2f * Mathf.Min(scale, 1.8f),
                0.16f * Mathf.Min(scale, 1.6f),
                0.40f * Mathf.Min(scale, 1.6f),
                0.38f * scale,
                0.55f,
                false,
                true,
                true,
                false);

            EmitPooledParticles(
                center,
                Quaternion.identity,
                isHuge ? 20 : 10,
                new Color(0.16f, 0.05f, 0.08f, 0.92f),
                new Color(0.32f, 0.08f, 0.12f, 0.85f),
                0.35f,
                0.70f,
                1.8f,
                5.2f,
                0.28f * Mathf.Min(scale, 1.7f),
                0.56f * Mathf.Min(scale, 1.7f),
                0.42f * scale,
                -0.12f,
                false,
                true,
                false,
                false);

            // Rising luminous Soul Cyan spirit wisp ascending heavenward
            EmitPooledParticles(
                center + Vector3.up * 0.25f,
                Quaternion.identity,
                isHuge ? 18 : 9,
                MaterialPalette.SoulCyanColor,
                new Color(0.75f, 0.98f, 1.0f, 1f),
                0.42f,
                0.78f,
                1.8f,
                4.2f,
                0.15f * Mathf.Min(scale, 1.5f),
                0.32f * Mathf.Min(scale, 1.5f),
                0.25f * scale,
                -0.32f,
                false,
                true,
                true,
                false);

            // 5-7 flying 3D tumbling bone/obsidian/gore shards bouncing across the stone floor
            int shardCount = isHuge ? 14 : Random.Range(5, 8);
            SpawnShatterDebris(center, shardCount, Mathf.Min(scale, 1.85f), DebrisTheme.GoreAndBone);

            // Lingering glowing crimson ground blood pool decal (2.2s fade)
            SpawnGroundDecal(ground, Random.Range(1.55f, 2.05f) * Mathf.Min(scale, 2.1f), 2.2f, DecalStyle.BloodStain);

            // Red dynamic point light flash
            SpawnDynamicLightFlash(
                center,
                MaterialPalette.BloodGlowColor,
                isHuge ? 6.5f : 3.6f,
                isHuge ? 11.5f : 6.4f,
                isHuge ? 0.48f : 0.28f,
                false);
        }

        private void SpawnSoulDetonationVfx(Vector3 position, float scale)
        {
            Vector3 ground = new Vector3(position.x, 0f, position.z);
            Vector3 center = ResolveMidHeight(position, 0.85f);
            float radius = Mathf.Max(1.2f, scale * 2.2f);

            // Massive crimson-violet shockwave dome + blazing soul-cyan inner core dome
            SpawnPooledDome(
                ground + Vector3.up * 0.12f,
                Hdr(new Color(0.95f, 0.15f, 0.38f, 1f), 2.25f, 0.88f),
                new Vector3(0.45f, 0.32f, 0.45f) * scale,
                new Vector3(radius * 1.65f, radius * 1.05f, radius * 1.65f),
                0.38f,
                false);

            SpawnPooledDome(
                ground + Vector3.up * 0.12f,
                Hdr(MaterialPalette.AbyssVioletColor, 2.35f, 0.82f),
                new Vector3(0.30f, 0.25f, 0.30f) * scale,
                new Vector3(radius * 1.25f, radius * 0.82f, radius * 1.25f),
                0.28f,
                false);

            // Double concentric ground shockwave rings
            SpawnGroundShockwaveRing(
                ground,
                0.32f,
                radius * 1.35f,
                0.38f,
                Hdr(MaterialPalette.BloodGlowColor, 2.3f, 0.94f),
                false);
            SpawnGroundShockwaveRing(
                ground,
                0.20f,
                radius * 1.02f,
                0.30f,
                Hdr(MaterialPalette.AbyssVioletColor, 2.3f, 0.92f),
                false);

            // 48 radial high-velocity plasma embers
            EmitPooledParticles(
                center,
                Quaternion.identity,
                48,
                MaterialPalette.BloodGlowColor,
                MaterialPalette.AbyssVioletColor,
                0.22f,
                0.52f,
                5.5f,
                14.5f,
                0.16f,
                0.42f,
                0.48f,
                0.25f,
                false,
                false,
                true,
                true);

            // 8 flying 3D crystal & bone shards
            SpawnShatterDebris(center, 8, Mathf.Clamp(scale, 0.9f, 1.6f), DebrisTheme.SoulCrystalShatter);

            // Glowing crimson-violet rune brand on cobblestones
            SpawnGroundDecal(ground, Mathf.Max(2.4f, radius * 1.15f), 2.2f, DecalStyle.CrimsonRuneBrand);

            // 6.0f intensity, 8.5m range crimson light blast
            SpawnDynamicLightFlash(
                center + Vector3.up * 0.45f,
                new Color(1.0f, 0.18f, 0.38f, 1f),
                6.0f,
                Mathf.Max(8.5f, radius * 2.8f),
                0.40f,
                false);
        }

        private void SpawnDashTrailVfx(Vector3 position, Quaternion rotation, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.82f);
            Quaternion wakeRot = rotation * Quaternion.Euler(0f, 180f, 0f);

            // 24 stretched particles per burst: 16 HDR cyan-crimson plasma ribbons + 8 dark-matter shadow wisps
            EmitPooledParticles(
                center,
                wakeRot,
                16,
                MaterialPalette.SoulCyanColor,
                MaterialPalette.BloodGlowColor,
                0.18f,
                0.36f,
                2.6f,
                7.2f,
                0.16f * scale,
                0.36f * scale,
                0.36f * scale,
                0.0f,
                false,
                false,
                true,
                true);

            EmitPooledParticles(
                center,
                wakeRot,
                8,
                new Color(0.08f, 0.04f, 0.14f, 0.88f),
                new Color(0.28f, 0.10f, 0.38f, 0.80f),
                0.22f,
                0.42f,
                1.2f,
                3.8f,
                0.28f * scale,
                0.52f * scale,
                0.38f * scale,
                -0.08f,
                false,
                false,
                false,
                false);
        }

        private void SpawnDashAfterimageVfx(Vector3 position, Quaternion rotation, float scale)
        {
            if (_afterimagePool == null || _afterimagePool.Length == 0)
            {
                return;
            }

            int chosenIdx = -1;
            for (int i = 0; i < _afterimagePool.Length; i++)
            {
                int idx = (_afterimageCursor + i) % _afterimagePool.Length;
                if (!_afterimagePool[idx].Active)
                {
                    chosenIdx = idx;
                    break;
                }
            }

            if (chosenIdx < 0)
            {
                chosenIdx = _afterimageCursor;
            }
            _afterimageCursor = (chosenIdx + 1) % _afterimagePool.Length;

            // Anchor silhouette feet cleanly onto arena floor y = 0 so Warden proportions align 1:1
            Vector3 groundAnchor = new Vector3(position.x, 0f, position.z);

            PooledAfterimageSlot slot = _afterimagePool[chosenIdx];
            slot.Active = true;
            slot.Elapsed = 0f;
            slot.Duration = 0.28f;
            slot.BaseCyan = Hdr(MaterialPalette.SoulCyanColor, 2.15f, 0.78f);
            slot.BaseCrimson = Hdr(MaterialPalette.BloodGlowColor, 2.15f, 0.74f);
            slot.StartScale = Vector3.one * scale;
            slot.EndScale = new Vector3(0.88f * scale, 1.06f * scale, 1.24f * scale);

            slot.Trans.position = groundAnchor;
            slot.Trans.rotation = rotation;
            slot.Trans.localScale = slot.StartScale;

            MaterialPalette.SetTransparentMaterialColor(slot.CyanMat, slot.BaseCyan, true);
            MaterialPalette.SetTransparentMaterialColor(slot.CrimsonMat, slot.BaseCrimson, true);
            slot.Go.SetActive(true);

            _afterimagePool[chosenIdx] = slot;
        }

        private void SpawnDashShockwaveVfx(Vector3 position, Quaternion rotation, float scale)
        {
            Vector3 ground = new Vector3(position.x, 0f, position.z);
            Vector3 chestPos = ground + Vector3.up * 0.92f;

            // Vertical directional 3D wind-burst Mach ring perpendicular to dash travel vector
            Quaternion verticalRingRot = rotation * Quaternion.Euler(90f, 0f, 0f);
            SpawnPooledRing(
                chestPos,
                verticalRingRot,
                Hdr(MaterialPalette.SoulCyanColor, 2.35f, 0.94f),
                new Vector3(0.32f * scale, 1f, 0.32f * scale),
                new Vector3(2.15f * scale, 1f, 2.15f * scale),
                0.26f,
                0f,
                false);

            // Secondary trailing crimson-violet sonic ring
            SpawnPooledRing(
                chestPos - (rotation * Vector3.forward) * 0.28f,
                verticalRingRot,
                Hdr(MaterialPalette.BloodGlowColor, 2.0f, 0.85f),
                new Vector3(0.24f * scale, 1f, 0.24f * scale),
                new Vector3(1.55f * scale, 1f, 1.55f * scale),
                0.21f,
                0f,
                false);

            // Ground dust & Soul Cyan shockwave ring
            SpawnGroundShockwaveRing(
                ground,
                0.28f * scale,
                2.35f * scale,
                0.28f,
                Hdr(MaterialPalette.SoulCyanColor, 2.05f, 0.88f),
                false);

            // 22 directional wind & cyan sparks
            EmitPooledParticles(
                chestPos,
                rotation * Quaternion.Euler(0f, 180f, 0f),
                22,
                MaterialPalette.SoulCyanColor,
                new Color(0.85f, 0.96f, 1.0f, 1f),
                0.15f,
                0.32f,
                4.2f,
                11.0f,
                0.12f * scale,
                0.28f * scale,
                0.35f,
                0.0f,
                false,
                false,
                true,
                true);

            // Vivid Soul Cyan dynamic point light flash
            SpawnDynamicLightFlash(
                chestPos,
                MaterialPalette.SoulCyanColor,
                4.2f,
                7.2f,
                0.25f,
                false);
        }

        private void SpawnAbyssalImpactVfx(Vector3 position, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.90f);
            Vector3 ground = new Vector3(position.x, 0f, position.z);

            // Imploding shadow-violet void ring (contracts inward from 1.65x -> 0.10x!)
            Quaternion tiltedVoidRot = Quaternion.Euler(Random.Range(15f, 42f), Random.Range(0f, 360f), Random.Range(-25f, 25f));
            SpawnPooledRing(
                center,
                tiltedVoidRot,
                Hdr(MaterialPalette.AbyssVioletColor, 2.35f, 0.94f),
                new Vector3(1.65f * scale, 1f, 1.65f * scale),
                new Vector3(0.10f * scale, 1f, 0.10f * scale),
                0.22f,
                -260f,
                false);

            // Crisp outward arcane core pulse dome
            SpawnPooledDome(
                center,
                Hdr(new Color(0.55f, 0.25f, 0.95f, 1f), 2.15f, 0.80f),
                Vector3.one * (0.20f * scale),
                Vector3.one * (1.35f * scale),
                0.22f,
                false);

            // 28 arcane violet & soul-cyan sparks
            EmitPooledParticles(
                center,
                Quaternion.identity,
                28,
                MaterialPalette.AbyssVioletColor,
                MaterialPalette.SoulCyanColor,
                0.15f,
                0.35f,
                3.8f * scale,
                10.2f * scale,
                0.12f * scale,
                0.28f * scale,
                0.30f,
                0.15f,
                false,
                false,
                true,
                true);

            if (position.y < 1.35f)
            {
                SpawnGroundDecal(ground, 1.45f * scale, 1.85f, DecalStyle.AbyssalVoidBrand);
            }

            // Purple dynamic point light flash
            SpawnDynamicLightFlash(
                center,
                MaterialPalette.AbyssVioletColor,
                3.8f,
                6.2f * Mathf.Max(0.85f, scale),
                0.25f,
                false);
        }

        private void SpawnFlameExplosionVfx(Vector3 position, float scale)
        {
            Vector3 ground = new Vector3(position.x, 0f, position.z);
            float radius = Mathf.Max(1.2f, scale * 1.65f);

            // Blazing hellfire fireball dome
            SpawnPooledDome(
                ground + Vector3.up * 0.15f,
                Hdr(MaterialPalette.BrimstoneOrangeColor, 2.35f, 0.90f),
                new Vector3(0.40f, 0.35f, 0.40f) * scale,
                new Vector3(radius * 1.45f, radius * 1.10f, radius * 1.45f),
                0.34f,
                false);

            // Expanding brimstone ground shockwave ring
            SpawnGroundShockwaveRing(
                ground,
                0.28f,
                radius * 1.25f,
                0.34f,
                Hdr(MaterialPalette.BrimstoneOrangeColor, 2.2f, 0.92f),
                false);

            // Roaring 45-particle hellfire & black-smoke mushroom burst (31 HDR hellfire + 14 black smoke)
            EmitPooledParticles(
                ground + Vector3.up * 0.25f,
                Quaternion.identity,
                31,
                MaterialPalette.HolyGoldColor,
                MaterialPalette.BrimstoneOrangeColor,
                0.28f,
                0.62f,
                3.5f,
                10.8f,
                0.24f,
                0.56f,
                radius * 0.45f,
                -0.25f,
                false,
                true,
                true,
                false);

            EmitPooledParticles(
                ground + Vector3.up * 0.45f,
                Quaternion.identity,
                14,
                new Color(0.09f, 0.06f, 0.06f, 0.92f),
                new Color(0.24f, 0.10f, 0.08f, 0.85f),
                0.42f,
                0.85f,
                2.0f,
                5.4f,
                0.38f,
                0.82f,
                radius * 0.42f,
                -0.28f,
                false,
                true,
                false,
                false);

            // Flying 3D molten cinders bouncing across floor
            SpawnShatterDebris(ground + Vector3.up * 0.35f, 6, Mathf.Clamp(scale, 0.85f, 1.5f), DebrisTheme.MoltenCinders);

            // Charred magma ground scorch decal (2.2s fade)
            SpawnGroundDecal(ground, Mathf.Max(2.2f, radius * 1.25f), 2.2f, DecalStyle.CharredMagmaScorch);

            // Bright orange-crimson 5.5f dynamic point light flash
            SpawnDynamicLightFlash(
                ground + Vector3.up * 1.35f,
                new Color(1.0f, 0.42f, 0.12f, 1f),
                5.5f,
                Mathf.Max(9.0f, radius * 3.0f),
                0.42f,
                false);
        }

        private void SpawnBossSlamExplosionVfx(Vector3 position, float scale)
        {
            float radius = Mathf.Max(2.2f, scale);
            Vector3 ground = new Vector3(position.x, 0f, position.z);

            // Colossal twin-layer volcanic apocalypse domes
            SpawnPooledDome(
                ground + Vector3.up * 0.10f,
                Hdr(new Color(1.0f, 0.20f, 0.16f, 1f), 2.35f, 0.92f),
                new Vector3(radius * 0.35f, radius * 0.22f, radius * 0.35f),
                new Vector3(radius * 2.15f, radius * 1.25f, radius * 2.15f),
                0.54f,
                false);

            SpawnPooledDome(
                ground + Vector3.up * 0.12f,
                Hdr(MaterialPalette.HolyGoldColor, 2.45f, 0.88f),
                new Vector3(radius * 0.22f, radius * 0.18f, radius * 0.22f),
                new Vector3(radius * 1.35f, radius * 0.85f, radius * 1.35f),
                0.34f,
                false);

            // Triple concentric shockwave rings
            SpawnGroundShockwaveRing(
                ground,
                0.25f,
                radius * 0.72f,
                0.30f,
                Hdr(MaterialPalette.HolyGoldColor, 2.4f, 0.95f),
                false);
            SpawnGroundShockwaveRing(
                ground,
                0.38f,
                radius * 1.02f,
                0.44f,
                Hdr(MaterialPalette.BrimstoneOrangeColor, 2.25f, 0.92f),
                false);
            SpawnGroundShockwaveRing(
                ground,
                0.50f,
                radius * 1.30f,
                0.58f,
                Hdr(MaterialPalette.BloodGlowColor, 2.2f, 0.92f),
                false);

            // Colossal apocalyptic 80-particle magma & crimson wave (60 HDR magma/embers + 20 black volcanic smoke)
            EmitPooledParticles(
                ground + Vector3.up * 0.35f,
                Quaternion.identity,
                60,
                MaterialPalette.BloodGlowColor,
                MaterialPalette.BrimstoneOrangeColor,
                0.36f,
                0.82f,
                5.5f,
                16.5f,
                0.26f,
                0.68f,
                radius * 0.55f,
                0.35f,
                false,
                true,
                true,
                true);

            EmitPooledParticles(
                ground + Vector3.up * 0.50f,
                Quaternion.identity,
                20,
                new Color(0.08f, 0.04f, 0.05f, 0.92f),
                new Color(0.28f, 0.08f, 0.08f, 0.85f),
                0.48f,
                0.95f,
                2.5f,
                7.2f,
                0.48f,
                1.05f,
                radius * 0.50f,
                -0.22f,
                false,
                true,
                false,
                false);

            // 14 flying 3D volcanic rock & glowing magma shards bouncing across the courtyard
            SpawnShatterDebris(ground + Vector3.up * 0.45f, 14, 1.55f, DebrisTheme.VolcanicCataclysm);

            // Giant charred magma crater scorch brand
            SpawnGroundDecal(ground, radius * 1.45f, 2.5f, DecalStyle.CharredMagmaScorch);

            // Colossal 8.0f intensity, 14m+ range crimson-orange light blast
            SpawnDynamicLightFlash(
                ground + Vector3.up * 2.1f,
                new Color(1.0f, 0.24f, 0.16f, 1f),
                8.0f,
                Mathf.Max(14.0f, radius * 3.4f),
                0.56f,
                false);
        }

        private void SpawnLevelUpPillarVfx(Vector3 position, float scale)
        {
            GameObject root = new GameObject("LevelUpAscensionPillar");
            root.transform.SetParent(_vfxContainer, false);
            root.transform.position = new Vector3(position.x, 0.05f, position.z);

            Material pillarMat = MaterialPalette.CreateTransparentTexturedMaterial(
                Hdr(new Color(1.0f, 0.85f, 0.42f, 1f), 2.15f, 0.88f),
                MaterialPalette.GetRadialGlowTexture(),
                true);
            pillarMat.renderQueue = 3009;

            ProceduralMeshFactory.CreatePart(
                "LightColumnOuter",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0f, 7.2f, 0f),
                Vector3.zero,
                new Vector3(1.75f, 7.2f, 1.75f),
                pillarMat,
                false);

            Material innerMat = MaterialPalette.CreateTransparentSolidMaterial(
                Hdr(new Color(0.35f, 0.96f, 1.0f, 1f), 2.25f, 0.82f),
                true);
            innerMat.renderQueue = 3010;

            ProceduralMeshFactory.CreatePart(
                "LightColumnCore",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0f, 7.2f, 0f),
                Vector3.zero,
                new Vector3(0.68f, 7.4f, 0.68f),
                innerMat,
                false);

            TransientDualFadeRunner dual = root.AddComponent<TransientDualFadeRunner>();
            dual.Init(
                pillarMat,
                Hdr(new Color(1.0f, 0.85f, 0.42f, 1f), 2.15f, 0.88f),
                innerMat,
                Hdr(new Color(0.35f, 0.96f, 1.0f, 1f), 2.25f, 0.82f),
                new Vector3(0.75f * scale, 1.0f, 0.75f * scale),
                new Vector3(1.95f * scale, 1.25f, 1.95f * scale),
                1.10f,
                true);

            // Triple unscaled ascension ground shockwave rings
            SpawnGroundShockwaveRing(position, 0.4f * scale, 4.8f * scale, 0.90f, Hdr(MaterialPalette.HolyGoldColor, 2.2f, 0.92f), true);
            SpawnGroundShockwaveRing(position, 0.3f * scale, 3.5f * scale, 0.75f, Hdr(MaterialPalette.SoulCyanColor, 2.2f, 0.90f), true);
            SpawnGroundShockwaveRing(position, 0.2f * scale, 2.3f * scale, 0.55f, Hdr(Color.white, 2.2f, 0.88f), true);

            // Unscaled ascending golden-cyan cathedral motes
            EmitPooledParticles(
                new Vector3(position.x, 0.35f, position.z),
                Quaternion.identity,
                44,
                MaterialPalette.HolyGoldColor,
                MaterialPalette.SoulCyanColor,
                0.55f,
                1.05f,
                4.5f,
                10.8f,
                0.20f,
                0.46f,
                0.95f * scale,
                -0.18f,
                true,
                true,
                true,
                false);

            // Unscaled cathedral ascension dynamic point light illuminating hero behind LevelUp UI
            SpawnDynamicLightFlash(
                new Vector3(position.x, 1.8f, position.z),
                MaterialPalette.HolyGoldColor,
                5.8f,
                10.5f * scale,
                1.05f,
                true);
        }

        private void SpawnHealBurstVfx(Vector3 position, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.55f);
            Vector3 ground = new Vector3(position.x, 0f, position.z);

            SpawnGroundShockwaveRing(ground, 0.30f * scale, 2.05f * scale, 0.48f, Hdr(MaterialPalette.HealGreenColor, 2.1f, 0.90f), false);
            SpawnGroundShockwaveRing(ground, 0.20f * scale, 1.35f * scale, 0.34f, Hdr(new Color(0.82f, 1.0f, 0.88f, 1f), 2.1f, 0.88f), false);

            EmitPooledParticles(
                center,
                Quaternion.identity,
                28,
                MaterialPalette.HealGreenColor,
                new Color(0.86f, 1.0f, 0.90f, 1f),
                0.35f,
                0.68f,
                2.0f,
                5.4f,
                0.16f * scale,
                0.36f * scale,
                0.65f * scale,
                -0.25f,
                false,
                true,
                true,
                false);

            SpawnDynamicLightFlash(center, MaterialPalette.HealGreenColor, 3.5f, 6.5f, 0.40f, false);
        }

        private void SpawnChainWhipVfx(Vector3 position, Quaternion rotation, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.92f);

            // Tight snapping magenta-crimson impact ring
            Quaternion ringRot = rotation * Quaternion.Euler(22f, Random.Range(-30f, 30f), 18f);
            SpawnPooledRing(
                center,
                ringRot,
                Hdr(MaterialPalette.LustMagentaColor, 2.40f, 0.94f),
                new Vector3(0.16f * scale, 1f, 0.16f * scale),
                new Vector3(1.18f * scale, 1f, 1.18f * scale),
                0.20f,
                210f,
                false);

            // Crisp barbed whip-snap crescent arc
            SpawnPooledSlashArc(
                center,
                rotation * Quaternion.Euler(0f, 0f, Random.Range(-28f, 28f)),
                Hdr(Color.Lerp(MaterialPalette.LustMagentaColor, MaterialPalette.BloodGlowColor, 0.35f), 2.35f, 0.92f),
                Vector3.one * (0.42f * scale),
                Vector3.one * (1.16f * scale),
                0.17f,
                380f,
                false);

            // 30 snapping magenta-crimson high-velocity sparks
            EmitPooledParticles(
                center,
                rotation,
                30,
                MaterialPalette.LustMagentaColor,
                MaterialPalette.BloodGlowColor,
                0.14f,
                0.32f,
                4.8f * scale,
                12.4f * scale,
                0.12f * scale,
                0.28f * scale,
                0.32f * scale,
                0.22f,
                false,
                false,
                true,
                true);

            // Vivid magenta dynamic point light flash
            SpawnDynamicLightFlash(
                center,
                MaterialPalette.LustMagentaColor,
                3.8f,
                6.6f * Mathf.Max(0.85f, scale),
                0.22f,
                false);
        }

        private void SpawnFrostNovaVfx(Vector3 position, float scale)
        {
            Vector3 ground = new Vector3(position.x, 0f, position.z);
            Vector3 center = ground + Vector3.up * 0.42f;
            float radius = Mathf.Max(1.3f, scale * 2.45f);

            // Expanding glacier-cyan ice rings + crystalline dome pulse
            SpawnGroundShockwaveRing(
                ground,
                0.22f * scale,
                radius * 0.92f,
                0.28f,
                Hdr(new Color(0.84f, 0.97f, 1.00f, 1f), 2.35f, 0.94f),
                false);
            SpawnGroundShockwaveRing(
                ground,
                0.32f * scale,
                radius * 1.28f,
                0.40f,
                Hdr(MaterialPalette.FrostIceColor, 2.25f, 0.92f),
                false);
            SpawnPooledDome(
                ground + Vector3.up * 0.10f,
                Hdr(MaterialPalette.FrostIceColor, 2.15f, 0.78f),
                new Vector3(0.38f, 0.24f, 0.38f) * scale,
                new Vector3(radius * 1.25f, radius * 0.65f, radius * 1.25f),
                0.32f,
                false);

            // 32 crystalline ice shard sparks bursting radially
            EmitPooledParticles(
                center,
                Quaternion.identity,
                32,
                new Color(0.86f, 0.98f, 1.00f, 1f),
                MaterialPalette.FrostIceColor,
                0.22f,
                0.52f,
                4.2f * scale,
                11.6f * scale,
                0.15f * scale,
                0.36f * scale,
                0.45f * scale,
                0.32f,
                false,
                false,
                true,
                true);

            // Tumbling 3D glacial crystal shards bouncing across the cobblestones
            SpawnShatterDebris(center + Vector3.up * 0.15f, 6, Mathf.Clamp(scale, 0.85f, 1.55f), DebrisTheme.FrostShards, false);

            // Cool glacier-cyan rune ground decal
            SpawnGroundDecal(ground, Mathf.Max(2.2f, radius * 1.15f), 2.0f, DecalStyle.FrostRuneBrand);

            // Bright frost dynamic point light flash
            SpawnDynamicLightFlash(
                ground + Vector3.up * 1.25f,
                MaterialPalette.FrostIceColor,
                5.0f,
                Mathf.Max(9.0f, radius * 2.9f),
                0.36f,
                false);
        }

        private void SpawnChestBurstVfx(Vector3 position, float scale)
        {
            Vector3 ground = new Vector3(position.x, 0f, position.z);
            Vector3 burstPos = ground + Vector3.up * 0.85f;
            float s = Mathf.Max(0.85f, scale);

            // Triple celebratory golden shockwaves (unscaled so they shine even if ChestReward UI pauses time!)
            SpawnGroundShockwaveRing(
                ground,
                0.25f * s,
                3.20f * s,
                0.46f,
                Hdr(new Color(1.00f, 0.98f, 0.84f, 1f), 2.45f, 0.95f),
                true);
            SpawnGroundShockwaveRing(
                ground,
                0.35f * s,
                4.75f * s,
                0.68f,
                Hdr(MaterialPalette.HolyGoldColor, 2.35f, 0.94f),
                true);
            SpawnGroundShockwaveRing(
                ground,
                0.48f * s,
                6.20f * s,
                0.88f,
                Hdr(MaterialPalette.AntiqueGoldColor, 2.15f, 0.90f),
                true);

            SpawnPooledDome(
                ground + Vector3.up * 0.18f,
                Hdr(MaterialPalette.HolyGoldColor, 2.35f, 0.85f),
                new Vector3(0.42f, 0.35f, 0.42f) * s,
                new Vector3(3.40f, 2.30f, 3.40f) * s,
                0.44f,
                true);

            // Giant celebratory 65-particle golden-ivory firework fountain!
            EmitPooledParticles(
                burstPos,
                Quaternion.identity,
                65,
                new Color(1.00f, 0.98f, 0.82f, 1f),
                MaterialPalette.HolyGoldColor,
                0.48f,
                1.05f,
                5.2f * s,
                14.5f * s,
                0.18f * s,
                0.46f * s,
                0.55f * s,
                0.45f,
                true,
                true,
                true,
                true);

            // Flying 3D gold treasure crystal shards
            SpawnShatterDebris(burstPos, 12, Mathf.Clamp(s * 1.15f, 0.9f, 1.65f), DebrisTheme.GoldTreasureShards, true);

            // Blazing 7.0f intensity gold light flash
            SpawnDynamicLightFlash(
                ground + Vector3.up * 1.95f,
                MaterialPalette.HolyGoldColor,
                7.0f,
                13.0f * s,
                0.82f,
                true);
        }

        private void SpawnShrineActivateVfx(Vector3 position, float scale)
        {
            Vector3 ground = new Vector3(position.x, 0f, position.z);
            float s = Mathf.Max(0.85f, scale);

            // Towering radiant pillar of teal-gold energy
            GameObject root = new GameObject("ShrineActivatePillar");
            root.transform.SetParent(_vfxContainer, false);
            root.transform.position = new Vector3(ground.x, 0.05f, ground.z);

            Color outerCol = Hdr(MaterialPalette.ShrineTealColor, 2.15f, 0.86f);
            Color coreCol = Hdr(MaterialPalette.HolyGoldColor, 2.35f, 0.88f);

            Material pillarMat = MaterialPalette.CreateTransparentTexturedMaterial(
                outerCol,
                MaterialPalette.GetRadialGlowTexture(),
                true);
            pillarMat.renderQueue = 3009;

            ProceduralMeshFactory.CreatePart(
                "ShrinePillarOuter",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0f, 5.8f, 0f),
                Vector3.zero,
                new Vector3(1.65f, 5.8f, 1.65f),
                pillarMat,
                false);

            Material innerMat = MaterialPalette.CreateTransparentSolidMaterial(coreCol, true);
            innerMat.renderQueue = 3010;

            ProceduralMeshFactory.CreatePart(
                "ShrinePillarCore",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0f, 6.0f, 0f),
                Vector3.zero,
                new Vector3(0.62f, 6.0f, 0.62f),
                innerMat,
                false);

            TransientDualFadeRunner dual = root.AddComponent<TransientDualFadeRunner>();
            dual.Init(
                pillarMat,
                outerCol,
                innerMat,
                coreCol,
                new Vector3(0.75f * s, 1.0f, 0.75f * s),
                new Vector3(1.90f * s, 1.25f, 1.90f * s),
                0.95f,
                true);

            // Expanding teal & gold shockwaves
            SpawnGroundShockwaveRing(ground, 0.35f * s, 4.90f * s, 0.78f, Hdr(MaterialPalette.ShrineTealColor, 2.25f, 0.94f), true);
            SpawnGroundShockwaveRing(ground, 0.25f * s, 3.45f * s, 0.60f, Hdr(MaterialPalette.HolyGoldColor, 2.30f, 0.92f), true);

            // 40 rising spirits ascending skyward
            EmitPooledParticles(
                ground + Vector3.up * 0.45f,
                Quaternion.identity,
                40,
                MaterialPalette.ShrineTealColor,
                MaterialPalette.HolyGoldColor,
                0.52f,
                1.02f,
                4.2f,
                10.5f,
                0.18f * s,
                0.44f * s,
                1.05f * s,
                -0.22f,
                true,
                true,
                true,
                false);

            // Bright shrine activation light flash
            SpawnDynamicLightFlash(
                ground + Vector3.up * 1.85f,
                MaterialPalette.ShrineTealColor,
                6.0f,
                11.5f * s,
                0.78f,
                true);
        }

        private void SpawnPortalVortexVfx(Vector3 position, float scale)
        {
            Vector3 ground = new Vector3(position.x, 0f, position.z);
            float s = Mathf.Max(0.85f, scale);

            // Swirling stacked violet-gold upward vortex rings
            SpawnPooledRing(
                ground + Vector3.up * 0.32f,
                Quaternion.identity,
                Hdr(MaterialPalette.PortalVioletColor, 2.35f, 0.94f),
                new Vector3(0.45f * s, 1f, 0.45f * s),
                new Vector3(4.20f * s, 1f, 4.20f * s),
                0.68f,
                320f,
                true);
            SpawnPooledRing(
                ground + Vector3.up * 1.35f,
                Quaternion.Euler(14f, 0f, 10f),
                Hdr(MaterialPalette.HolyGoldColor, 2.30f, 0.90f),
                new Vector3(0.35f * s, 1f, 0.35f * s),
                new Vector3(3.15f * s, 1f, 3.15f * s),
                0.58f,
                -360f,
                true);
            SpawnPooledRing(
                ground + Vector3.up * 2.35f,
                Quaternion.Euler(-14f, 45f, -10f),
                Hdr(MaterialPalette.PortalVioletColor, 2.25f, 0.88f),
                new Vector3(0.28f * s, 1f, 0.28f * s),
                new Vector3(2.40f * s, 1f, 2.40f * s),
                0.52f,
                280f,
                true);

            SpawnPooledDome(
                ground + Vector3.up * 0.45f,
                Hdr(MaterialPalette.PortalVioletColor, 2.20f, 0.82f),
                new Vector3(0.50f, 0.50f, 0.50f) * s,
                new Vector3(3.20f, 3.60f, 3.20f) * s,
                0.52f,
                true);

            // 45 swirling violet-gold arcane embers
            EmitPooledParticles(
                ground + Vector3.up * 0.55f,
                Quaternion.identity,
                45,
                MaterialPalette.PortalVioletColor,
                MaterialPalette.HolyGoldColor,
                0.45f,
                0.95f,
                3.8f,
                10.2f,
                0.18f * s,
                0.44f * s,
                1.25f * s,
                -0.25f,
                true,
                true,
                true,
                true);

            // Violet dimensional light blast
            SpawnDynamicLightFlash(
                ground + Vector3.up * 2.0f,
                MaterialPalette.PortalVioletColor,
                6.4f,
                12.5f * s,
                0.68f,
                true);
        }

        private void SpawnWeaponEvolveVfx(Vector3 position, float scale)
        {
            Vector3 ground = new Vector3(position.x, 0f, position.z);
            float s = Mathf.Max(1.0f, scale);

            // Towering 14m MAX EVOLUTION Ascension Beam
            GameObject root = new GameObject("WeaponEvolveAscensionBeam");
            root.transform.SetParent(_vfxContainer, false);
            root.transform.position = new Vector3(ground.x, 0.05f, ground.z);

            Color outerCol = Hdr(MaterialPalette.HolyGoldColor, 2.40f, 0.92f);
            Color coreCol = Hdr(MaterialPalette.BloodGlowColor, 2.45f, 0.90f);

            Material outerMat = MaterialPalette.CreateTransparentTexturedMaterial(
                outerCol,
                MaterialPalette.GetRadialGlowTexture(),
                true);
            outerMat.renderQueue = 3009;

            ProceduralMeshFactory.CreatePart(
                "EvolveBeamOuter",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0f, 7.0f, 0f),
                Vector3.zero,
                new Vector3(2.15f, 7.0f, 2.15f),
                outerMat,
                false);

            Material coreMat = MaterialPalette.CreateTransparentSolidMaterial(coreCol, true);
            coreMat.renderQueue = 3010;

            ProceduralMeshFactory.CreatePart(
                "EvolveBeamCore",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0f, 7.2f, 0f),
                Vector3.zero,
                new Vector3(0.86f, 7.2f, 0.86f),
                coreMat,
                false);

            TransientDualFadeRunner dual = root.AddComponent<TransientDualFadeRunner>();
            dual.Init(
                outerMat,
                outerCol,
                coreMat,
                coreCol,
                new Vector3(0.85f * s, 1.0f, 0.85f * s),
                new Vector3(2.35f * s, 1.15f, 2.35f * s),
                1.18f,
                true);

            // Triple nested golden-crimson shockwaves expanding 1.0m -> 9.0m!
            SpawnGroundShockwaveRing(
                ground,
                1.0f,
                5.6f,
                0.56f,
                Hdr(new Color(1.00f, 0.97f, 0.80f, 1f), 2.55f, 0.96f),
                true);
            SpawnGroundShockwaveRing(
                ground,
                1.0f,
                7.4f,
                0.80f,
                Hdr(MaterialPalette.HolyGoldColor, 2.45f, 0.95f),
                true);
            SpawnGroundShockwaveRing(
                ground,
                1.0f,
                9.0f,
                1.06f,
                Hdr(MaterialPalette.BloodGlowColor, 2.35f, 0.94f),
                true);

            SpawnPooledDome(
                ground + Vector3.up * 0.25f,
                Hdr(new Color(1.0f, 0.65f, 0.24f, 1f), 2.45f, 0.88f),
                new Vector3(0.85f, 0.65f, 0.85f),
                new Vector3(5.20f, 3.60f, 5.20f),
                0.56f,
                true);

            // 75 spiraling HDR sparks (45 ascending golden-crimson pillar sparks + 30 wide radial flare sparks)
            EmitPooledParticles(
                ground + Vector3.up * 0.50f,
                Quaternion.identity,
                45,
                MaterialPalette.HolyGoldColor,
                MaterialPalette.BloodGlowColor,
                0.55f,
                1.15f,
                6.0f,
                15.0f,
                0.22f,
                0.52f,
                1.15f,
                -0.25f,
                true,
                true,
                true,
                true);

            EmitPooledParticles(
                ground + Vector3.up * 1.10f,
                Quaternion.identity,
                30,
                new Color(1.00f, 0.96f, 0.72f, 1f),
                MaterialPalette.BloodGlowColor,
                0.35f,
                0.78f,
                7.5f,
                18.5f,
                0.18f,
                0.44f,
                0.65f,
                0.18f,
                true,
                false,
                true,
                true);

            // Flying 3D golden-crimson evolution shards
            SpawnShatterDebris(ground + Vector3.up * 1.0f, 10, 1.35f, DebrisTheme.EvolutionCrystalShards, true);

            // Blazing 8.0f intensity light flash
            SpawnDynamicLightFlash(
                ground + Vector3.up * 2.25f,
                new Color(1.00f, 0.74f, 0.26f, 1f),
                8.0f,
                16.0f * s,
                1.05f,
                true);
        }

        private void SpawnGroundShockwaveRing(Vector3 position, float startRadius, float endRadius, float duration, Color color, bool unscaledTime)
        {
            SpawnPooledRing(
                new Vector3(position.x, 0.06f, position.z),
                Quaternion.identity,
                color,
                new Vector3(startRadius, 1f, startRadius),
                new Vector3(endRadius, 1f, endRadius),
                duration,
                0f,
                unscaledTime);
        }

        // =====================================================================
        // POOLED SUBSYSTEM SPAWNERS (100% ZERO RUNTIME GC ALLOCATIONS)
        // =====================================================================

        private void SpawnShatterDebris(Vector3 origin, int count, float scale, DebrisTheme theme, bool unscaled = false)
        {
            if (_debrisPool == null || _debrisPool.Length == 0 || count <= 0)
            {
                return;
            }

            for (int n = 0; n < count; n++)
            {
                int chosenIdx = -1;
                for (int i = 0; i < _debrisPool.Length; i++)
                {
                    int idx = (_debrisCursor + i) % _debrisPool.Length;
                    if (!_debrisPool[idx].Active)
                    {
                        chosenIdx = idx;
                        break;
                    }
                }

                if (chosenIdx < 0)
                {
                    chosenIdx = _debrisCursor;
                }
                _debrisCursor = (chosenIdx + 1) % _debrisPool.Length;

                PooledDebrisSlot slot = _debrisPool[chosenIdx];
                slot.Active = true;
                slot.Unscaled = unscaled;
                slot.Elapsed = 0f;
                slot.Duration = Random.Range(0.75f, 1.30f);

                float angle = Random.Range(0f, Mathf.PI * 2f);
                float planarSpeed = Random.Range(2.8f, 8.8f) * Mathf.Lerp(0.85f, 1.35f, Mathf.Clamp01(scale * 0.5f));
                float upSpeed = Random.Range(4.8f, 10.6f);

                slot.Position = origin + new Vector3(
                    Mathf.Cos(angle) * 0.22f,
                    Random.Range(-0.12f, 0.28f),
                    Mathf.Sin(angle) * 0.22f);
                if (slot.Position.y < DebrisGroundY + 0.05f)
                {
                    slot.Position.y = DebrisGroundY + 0.15f;
                }

                slot.Velocity = new Vector3(
                    Mathf.Cos(angle) * planarSpeed,
                    upSpeed,
                    Mathf.Sin(angle) * planarSpeed);

                slot.AngularVelocity = new Vector3(
                    Random.Range(-760f, 760f),
                    Random.Range(-760f, 760f),
                    Random.Range(-760f, 760f));

                ConfigureDebrisMeshAndMaterial(ref slot, n, scale, theme);

                slot.Trans.position = slot.Position;
                slot.Trans.rotation = Random.rotation;
                slot.Trans.localScale = slot.BaseScale;
                slot.Go.SetActive(true);

                _debrisPool[chosenIdx] = slot;
            }
        }

        private void ConfigureDebrisMeshAndMaterial(ref PooledDebrisSlot slot, int index, float scale, DebrisTheme theme)
        {
            float s = Mathf.Clamp(scale, 0.75f, 1.85f);
            int pick = index % 3;

            switch (theme)
            {
                case DebrisTheme.GoreAndBone:
                    if (pick == 0)
                    {
                        // Jagged ivory bone splinter
                        slot.Filter.sharedMesh = _cachedSplinterConeMesh;
                        slot.Renderer.sharedMaterial = MaterialPalette.BoneIvory;
                        slot.BaseScale = new Vector3(0.75f, Random.Range(1.05f, 1.55f), 0.75f) * (0.95f * s);
                    }
                    else if (pick == 1)
                    {
                        // Dark obsidian armor shard
                        slot.Filter.sharedMesh = _cachedCubeMesh;
                        slot.Renderer.sharedMaterial = MaterialPalette.ObsidianStone;
                        slot.BaseScale = new Vector3(Random.Range(0.10f, 0.19f), Random.Range(0.14f, 0.26f), Random.Range(0.08f, 0.15f)) * s;
                    }
                    else
                    {
                        // Glowing crimson blood-crystal gore chunk
                        slot.Filter.sharedMesh = _cachedCrystalMesh;
                        slot.Renderer.sharedMaterial = MaterialPalette.BloodGlow;
                        slot.BaseScale = new Vector3(0.72f, Random.Range(0.85f, 1.25f), 0.72f) * (0.85f * s);
                    }
                    break;

                case DebrisTheme.SoulCrystalShatter:
                    slot.Filter.sharedMesh = (pick == 2) ? _cachedSplinterConeMesh : _cachedCrystalMesh;
                    slot.Renderer.sharedMaterial = (pick == 0)
                        ? MaterialPalette.BloodGlow
                        : ((pick == 1) ? MaterialPalette.AbyssVioletGlow : MaterialPalette.SoulCyanGlow);
                    slot.BaseScale = new Vector3(0.80f, Random.Range(0.95f, 1.45f), 0.80f) * s;
                    break;

                case DebrisTheme.MoltenCinders:
                    slot.Filter.sharedMesh = (pick == 0) ? _cachedCrystalMesh : _cachedCubeMesh;
                    slot.Renderer.sharedMaterial = (pick == 1) ? MaterialPalette.ObsidianStone : MaterialPalette.BrimstoneOrangeGlow;
                    slot.BaseScale = (pick == 0)
                        ? new Vector3(0.75f, 1.05f, 0.75f) * s
                        : new Vector3(0.15f, 0.18f, 0.12f) * s;
                    break;

                case DebrisTheme.VolcanicCataclysm:
                    if (pick == 0)
                    {
                        slot.Filter.sharedMesh = _cachedCubeMesh;
                        slot.Renderer.sharedMaterial = MaterialPalette.ObsidianStone;
                        slot.BaseScale = new Vector3(Random.Range(0.18f, 0.30f), Random.Range(0.20f, 0.34f), Random.Range(0.15f, 0.25f)) * s;
                    }
                    else if (pick == 1)
                    {
                        slot.Filter.sharedMesh = _cachedCrystalMesh;
                        slot.Renderer.sharedMaterial = MaterialPalette.BrimstoneOrangeGlow;
                        slot.BaseScale = new Vector3(1.05f, Random.Range(1.10f, 1.55f), 1.05f) * s;
                    }
                    else
                    {
                        slot.Filter.sharedMesh = _cachedCrystalMesh;
                        slot.Renderer.sharedMaterial = MaterialPalette.BloodGlow;
                        slot.BaseScale = new Vector3(0.95f, Random.Range(1.00f, 1.45f), 0.95f) * s;
                    }
                    break;

                case DebrisTheme.LightningSlag:
                    slot.Filter.sharedMesh = (pick == 0) ? _cachedCrystalMesh : _cachedCubeMesh;
                    slot.Renderer.sharedMaterial = (pick == 0) ? MaterialPalette.HolyGoldGlow : MaterialPalette.ObsidianStone;
                    slot.BaseScale = (pick == 0)
                        ? new Vector3(0.70f, 1.05f, 0.70f) * s
                        : new Vector3(0.13f, 0.16f, 0.11f) * s;
                    break;

                case DebrisTheme.FrostShards:
                    slot.Filter.sharedMesh = (pick == 2) ? _cachedSplinterConeMesh : _cachedCrystalMesh;
                    slot.Renderer.sharedMaterial = (pick == 0) ? MaterialPalette.FrostIceGlow : MaterialPalette.SoulCyanGlow;
                    slot.BaseScale = new Vector3(0.78f, Random.Range(0.95f, 1.45f), 0.78f) * s;
                    break;

                case DebrisTheme.GoldTreasureShards:
                    slot.Filter.sharedMesh = _cachedCrystalMesh;
                    slot.Renderer.sharedMaterial = (pick == 0) ? MaterialPalette.HolyGoldGlow : MaterialPalette.GoldChestTrim;
                    slot.BaseScale = new Vector3(0.82f, Random.Range(0.95f, 1.40f), 0.82f) * s;
                    break;

                case DebrisTheme.EvolutionCrystalShards:
                    slot.Filter.sharedMesh = (pick == 2) ? _cachedSplinterConeMesh : _cachedCrystalMesh;
                    slot.Renderer.sharedMaterial = (pick == 1) ? MaterialPalette.BloodGlow : MaterialPalette.HolyGoldGlow;
                    slot.BaseScale = new Vector3(0.90f, Random.Range(1.05f, 1.55f), 0.90f) * s;
                    break;
            }
        }

        private void SpawnGroundDecal(Vector3 worldPos, float diameter, float duration, DecalStyle style)
        {
            if (_decalPool == null || _decalPool.Length == 0)
            {
                return;
            }

            int chosenIdx = -1;
            for (int i = 0; i < _decalPool.Length; i++)
            {
                int idx = (_decalCursor + i) % _decalPool.Length;
                if (!_decalPool[idx].Active)
                {
                    chosenIdx = idx;
                    break;
                }
            }

            if (chosenIdx < 0)
            {
                chosenIdx = _decalCursor;
            }
            _decalCursor = (chosenIdx + 1) % _decalPool.Length;

            PooledDecalSlot slot = _decalPool[chosenIdx];
            slot.Active = true;
            slot.Elapsed = 0f;
            slot.Duration = Mathf.Max(0.4f, duration);

            float safeDiam = Mathf.Max(0.8f, diameter);
            float aspect = (style == DecalStyle.BloodStain) ? Random.Range(0.78f, 1.24f) : 1.0f;
            slot.TargetScale = new Vector3(safeDiam * aspect, 1f, safeDiam / aspect);

            switch (style)
            {
                case DecalStyle.BloodStain:
                    slot.StainMat.mainTexture = MaterialPalette.GetRadialGlowTexture();
                    slot.GlowMat.mainTexture = MaterialPalette.GetRadialGlowTexture();
                    slot.StainColor = new Color(0.24f, 0.015f, 0.04f, 0.85f);
                    slot.GlowColor = Hdr(MaterialPalette.BloodGlowColor, 1.65f, 0.62f);
                    break;

                case DecalStyle.GoldenRuneBrand:
                    slot.StainMat.mainTexture = MaterialPalette.GetRadialGlowTexture();
                    slot.GlowMat.mainTexture = MaterialPalette.GetRuneRingTexture();
                    slot.StainColor = new Color(0.04f, 0.03f, 0.05f, 0.82f);
                    slot.GlowColor = Hdr(MaterialPalette.HolyGoldColor, 2.05f, 0.88f);
                    break;

                case DecalStyle.CharredMagmaScorch:
                    slot.StainMat.mainTexture = MaterialPalette.GetRadialGlowTexture();
                    slot.GlowMat.mainTexture = MaterialPalette.GetRuneRingTexture();
                    slot.StainColor = new Color(0.03f, 0.02f, 0.03f, 0.90f);
                    slot.GlowColor = Hdr(MaterialPalette.BrimstoneOrangeColor, 1.95f, 0.85f);
                    break;

                case DecalStyle.AbyssalVoidBrand:
                    slot.StainMat.mainTexture = MaterialPalette.GetRadialGlowTexture();
                    slot.GlowMat.mainTexture = MaterialPalette.GetRuneRingTexture();
                    slot.StainColor = new Color(0.05f, 0.02f, 0.10f, 0.80f);
                    slot.GlowColor = Hdr(MaterialPalette.AbyssVioletColor, 1.90f, 0.80f);
                    break;

                case DecalStyle.CrimsonRuneBrand:
                    slot.StainMat.mainTexture = MaterialPalette.GetRadialGlowTexture();
                    slot.GlowMat.mainTexture = MaterialPalette.GetSanctumFloorDecalTexture();
                    slot.StainColor = new Color(0.18f, 0.015f, 0.05f, 0.86f);
                    slot.GlowColor = Hdr(new Color(1.0f, 0.16f, 0.36f, 1f), 2.10f, 0.90f);
                    break;

                case DecalStyle.FrostRuneBrand:
                    slot.StainMat.mainTexture = MaterialPalette.GetRadialGlowTexture();
                    slot.GlowMat.mainTexture = MaterialPalette.GetRuneRingTexture();
                    slot.StainColor = new Color(0.06f, 0.14f, 0.24f, 0.74f);
                    slot.GlowColor = Hdr(MaterialPalette.FrostIceColor, 1.95f, 0.86f);
                    break;
            }

            // Tiny Y jitter per slot prevents Z-fighting when multiple blood stains overlap
            float yOffset = DecalGroundY + (chosenIdx % 8) * 0.0012f;
            slot.Trans.position = new Vector3(worldPos.x, yOffset, worldPos.z);
            slot.Trans.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            slot.Trans.localScale = slot.TargetScale * 0.65f;

            MaterialPalette.SetTransparentMaterialColor(slot.StainMat, slot.StainColor, false);
            MaterialPalette.SetTransparentMaterialColor(slot.GlowMat, slot.GlowColor, true);
            slot.Go.SetActive(true);

            _decalPool[chosenIdx] = slot;
        }

        private void SpawnPooledRing(
            Vector3 pos,
            Quaternion rot,
            Color hdrColor,
            Vector3 startScale,
            Vector3 endScale,
            float duration,
            float spinSpeedY,
            bool unscaled)
        {
            SpawnFromMeshFxPool(_ringPool, ref _ringCursor, pos, rot, hdrColor, startScale, endScale, duration, spinSpeedY, unscaled);
        }

        private void SpawnPooledSlashArc(
            Vector3 pos,
            Quaternion rot,
            Color hdrColor,
            Vector3 startScale,
            Vector3 endScale,
            float duration,
            float spinSpeedY,
            bool unscaled)
        {
            SpawnFromMeshFxPool(_slashPool, ref _slashCursor, pos, rot, hdrColor, startScale, endScale, duration, spinSpeedY, unscaled);
        }

        private void SpawnPooledDome(
            Vector3 pos,
            Color hdrColor,
            Vector3 startScale,
            Vector3 endScale,
            float duration,
            bool unscaled)
        {
            SpawnFromMeshFxPool(_domePool, ref _domeCursor, pos, Quaternion.identity, hdrColor, startScale, endScale, duration, 0f, unscaled);
        }

        private static void SpawnFromMeshFxPool(
            PooledMeshFxSlot[] pool,
            ref int cursor,
            Vector3 pos,
            Quaternion rot,
            Color hdrColor,
            Vector3 startScale,
            Vector3 endScale,
            float duration,
            float spinSpeedY,
            bool unscaled)
        {
            if (pool == null || pool.Length == 0)
            {
                return;
            }

            int chosenIdx = -1;
            for (int i = 0; i < pool.Length; i++)
            {
                int idx = (cursor + i) % pool.Length;
                if (!pool[idx].Active)
                {
                    chosenIdx = idx;
                    break;
                }
            }

            if (chosenIdx < 0)
            {
                chosenIdx = cursor;
            }
            cursor = (chosenIdx + 1) % pool.Length;

            PooledMeshFxSlot slot = pool[chosenIdx];
            slot.Active = true;
            slot.Unscaled = unscaled;
            slot.Elapsed = 0f;
            slot.Duration = Mathf.Max(0.05f, duration);
            slot.BaseColor = hdrColor;
            slot.StartScale = startScale;
            slot.EndScale = endScale;
            slot.SpinSpeedY = spinSpeedY;

            slot.Trans.position = pos;
            slot.Trans.rotation = rot;
            slot.Trans.localScale = startScale;
            MaterialPalette.SetTransparentMaterialColor(slot.Mat, hdrColor, true);
            slot.Go.SetActive(true);

            pool[chosenIdx] = slot;
        }

        private void SpawnPooledForkedBolt(Vector3 skyOrigin, Vector3 groundTarget, float duration)
        {
            if (_boltPool == null || _boltPool.Length == 0)
            {
                return;
            }

            int chosenIdx = -1;
            for (int i = 0; i < _boltPool.Length; i++)
            {
                int idx = (_boltCursor + i) % _boltPool.Length;
                if (!_boltPool[idx].Active)
                {
                    chosenIdx = idx;
                    break;
                }
            }

            if (chosenIdx < 0)
            {
                chosenIdx = _boltCursor;
            }
            _boltCursor = (chosenIdx + 1) % _boltPool.Length;

            PooledBoltSlot slot = _boltPool[chosenIdx];
            slot.Active = true;
            slot.Elapsed = 0f;
            slot.Duration = Mathf.Max(0.15f, duration);
            slot.NextJitterTime = 0.065f;

            slot.Root.transform.position = groundTarget;

            // Build 13-vertex jagged 14m+ main trunk path
            int trunkCount = slot.TrunkBasePts.Length;
            for (int i = 0; i < trunkCount; i++)
            {
                float t = i / (float)(trunkCount - 1);
                Vector3 p = Vector3.Lerp(skyOrigin, groundTarget, t);
                if (i > 0 && i < trunkCount - 1)
                {
                    float amp = Mathf.Sin(t * Mathf.PI) * 1.15f;
                    p.x += Random.Range(-amp, amp);
                    p.z += Random.Range(-amp, amp);
                }
                slot.TrunkBasePts[i] = p;
                slot.TrunkWorkPts[i] = p;
            }

            slot.TrunkCore.SetPositions(slot.TrunkWorkPts);
            slot.TrunkAura.SetPositions(slot.TrunkWorkPts);
            slot.TrunkCore.startWidth = slot.CoreStartW;
            slot.TrunkCore.endWidth = slot.CoreEndW;
            slot.TrunkAura.startWidth = slot.AuraStartW;
            slot.TrunkAura.endWidth = slot.AuraEndW;

            // Build 3 jagged mid-air side-branches forking outward & downward from trunk nodes 3, 6, and 9
            int[] forkNodes = new int[] { 3, 6, 9 };
            float baseYaw = Random.Range(0f, 360f);
            for (int b = 0; b < 3; b++)
            {
                int nodeIdx = Mathf.Clamp(forkNodes[b], 1, trunkCount - 3);
                Vector3 branchStart = slot.TrunkBasePts[nodeIdx];

                float yawRad = (baseYaw + b * 118f + Random.Range(-22f, 22f)) * Mathf.Deg2Rad;
                float reach = Random.Range(2.4f, 4.2f);
                float drop = Random.Range(3.2f, 5.4f);
                Vector3 branchEnd = branchStart + new Vector3(
                    Mathf.Cos(yawRad) * reach,
                    -drop,
                    Mathf.Sin(yawRad) * reach);
                if (branchEnd.y < groundTarget.y + 0.45f)
                {
                    branchEnd.y = groundTarget.y + Random.Range(0.45f, 1.35f);
                }

                Vector3[] bBase = slot.BranchBasePts[b];
                Vector3[] bWork = slot.BranchWorkPts[b];
                int bLen = bBase.Length;
                for (int k = 0; k < bLen; k++)
                {
                    float bt = k / (float)(bLen - 1);
                    Vector3 bp = Vector3.Lerp(branchStart, branchEnd, bt);
                    if (k > 0)
                    {
                        float bAmp = Mathf.Sin(bt * Mathf.PI) * 0.55f + 0.12f;
                        bp.x += Random.Range(-bAmp, bAmp);
                        bp.y += Random.Range(-bAmp * 0.4f, bAmp * 0.4f);
                        bp.z += Random.Range(-bAmp, bAmp);
                    }
                    bBase[k] = bp;
                    bWork[k] = bp;
                }

                LineRenderer bCore = slot.BranchCores[b];
                LineRenderer bAura = slot.BranchAuras[b];
                bCore.SetPositions(bWork);
                bAura.SetPositions(bWork);
                bCore.startWidth = slot.CoreStartW * 0.58f;
                bCore.endWidth = 0.02f;
                bAura.startWidth = slot.AuraStartW * 0.55f;
                bAura.endWidth = 0.05f;
            }

            MaterialPalette.SetTransparentMaterialColor(slot.CoreMat, Hdr(new Color(1.0f, 0.96f, 0.76f, 1f), 2.5f, 1.0f), true);
            MaterialPalette.SetTransparentMaterialColor(slot.AuraMat, Hdr(new Color(1.0f, 0.28f, 0.22f, 1f), 2.2f, 0.90f), true);
            slot.Root.SetActive(true);

            _boltPool[chosenIdx] = slot;
        }

        // =====================================================================
        // FAST ZERO-GC FRAME UPDATE LOOPS
        // =====================================================================

        private void UpdatePooledLights(float dt, float unscaledDt)
        {
            if (_lightPool == null) return;

            for (int i = 0; i < _lightPool.Length; i++)
            {
                if (!_lightPool[i].Active) continue;

                PooledLightSlot slot = _lightPool[i];
                float step = slot.Unscaled ? unscaledDt : dt;
                if (step <= 0f) continue;

                slot.Elapsed += step;
                if (slot.Elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.CurrentIntensity = 0f;
                    slot.LightComp.enabled = false;
                    slot.Go.SetActive(false);
                    _lightPool[i] = slot;
                    continue;
                }

                float t = Mathf.Clamp01(slot.Elapsed / slot.Duration);
                float inv = 1f - t;
                float envelope = (t < 0.07f) ? Mathf.Lerp(0.75f, 1.0f, t / 0.07f) : (inv * inv);
                float flicker = 1f + 0.14f * Mathf.Sin((slot.Elapsed + slot.FlickerSeed) * 64f);

                slot.CurrentIntensity = slot.PeakIntensity * envelope * flicker;
                slot.LightComp.intensity = slot.CurrentIntensity;
                slot.LightComp.range = slot.BaseRange * Mathf.Lerp(1.08f, 0.78f, t);

                _lightPool[i] = slot;
            }
        }

        private void UpdatePooledDebris(float dt, float unscaledDt)
        {
            if (_debrisPool == null) return;

            for (int i = 0; i < _debrisPool.Length; i++)
            {
                if (!_debrisPool[i].Active) continue;

                PooledDebrisSlot slot = _debrisPool[i];
                float step = slot.Unscaled ? unscaledDt : dt;
                if (step <= 0f) continue;

                slot.Elapsed += step;
                if (slot.Elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.Go.SetActive(false);
                    _debrisPool[i] = slot;
                    continue;
                }

                slot.Velocity.y += DebrisGravity * step;
                slot.Position += slot.Velocity * step;

                if (slot.Position.y <= DebrisGroundY && slot.Velocity.y < 0f)
                {
                    slot.Position.y = DebrisGroundY;
                    slot.Velocity.y = -slot.Velocity.y * 0.45f;
                    slot.Velocity.x *= 0.72f;
                    slot.Velocity.z *= 0.72f;
                    slot.AngularVelocity *= 0.68f;
                }

                slot.Trans.position = slot.Position;
                slot.Trans.Rotate(slot.AngularVelocity * step, Space.Self);

                float t = slot.Elapsed / slot.Duration;
                if (t > 0.62f)
                {
                    float shrink = Mathf.Max(0.01f, 1f - ((t - 0.62f) / 0.38f));
                    slot.Trans.localScale = slot.BaseScale * shrink;
                }

                _debrisPool[i] = slot;
            }
        }

        private void UpdatePooledDecals(float dt)
        {
            if (_decalPool == null) return;

            for (int i = 0; i < _decalPool.Length; i++)
            {
                if (!_decalPool[i].Active) continue;

                PooledDecalSlot slot = _decalPool[i];
                slot.Elapsed += dt;
                if (slot.Elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.Go.SetActive(false);
                    _decalPool[i] = slot;
                    continue;
                }

                float t = Mathf.Clamp01(slot.Elapsed / slot.Duration);

                // Quick organic spread over first 8% of lifetime
                if (t < 0.09f)
                {
                    float grow = Mathf.Lerp(0.65f, 1.0f, t / 0.09f);
                    slot.Trans.localScale = slot.TargetScale * grow;
                }
                else
                {
                    slot.Trans.localScale = slot.TargetScale;
                }

                // Glowing HDR layer cools faster than the dark stain beneath
                float glowFade = (1f - t) * (1f - t);
                float stainFade = (t < 0.45f) ? 1f : (1f - ((t - 0.45f) / 0.55f));

                Color sc = slot.StainColor;
                sc.a = slot.StainColor.a * stainFade;
                Color gc = slot.GlowColor;
                gc.a = slot.GlowColor.a * glowFade;

                MaterialPalette.SetTransparentMaterialColor(slot.StainMat, sc, false);
                MaterialPalette.SetTransparentMaterialColor(slot.GlowMat, gc, true);

                _decalPool[i] = slot;
            }
        }

        private void UpdatePooledAfterimages(float dt)
        {
            if (_afterimagePool == null) return;

            for (int i = 0; i < _afterimagePool.Length; i++)
            {
                if (!_afterimagePool[i].Active) continue;

                PooledAfterimageSlot slot = _afterimagePool[i];
                slot.Elapsed += dt;
                if (slot.Elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.Go.SetActive(false);
                    _afterimagePool[i] = slot;
                    continue;
                }

                float t = Mathf.Clamp01(slot.Elapsed / slot.Duration);
                float pulse = 1.0f + 0.22f * Mathf.Sin(t * Mathf.PI * 3.0f);
                float fade = (1f - t) * (1f - t * 0.5f);

                slot.Trans.localScale = Vector3.Lerp(slot.StartScale, slot.EndScale, t);

                Color cCyan = slot.BaseCyan * pulse;
                cCyan.a = slot.BaseCyan.a * fade;
                Color cCrim = slot.BaseCrimson * pulse;
                cCrim.a = slot.BaseCrimson.a * fade;

                MaterialPalette.SetTransparentMaterialColor(slot.CyanMat, cCyan, true);
                MaterialPalette.SetTransparentMaterialColor(slot.CrimsonMat, cCrim, true);

                _afterimagePool[i] = slot;
            }
        }

        private static void UpdatePooledMeshFx(PooledMeshFxSlot[] pool, float dt, float unscaledDt)
        {
            if (pool == null) return;

            for (int i = 0; i < pool.Length; i++)
            {
                if (!pool[i].Active) continue;

                PooledMeshFxSlot slot = pool[i];
                float step = slot.Unscaled ? unscaledDt : dt;
                if (step <= 0f) continue;

                slot.Elapsed += step;
                if (slot.Elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.Go.SetActive(false);
                    pool[i] = slot;
                    continue;
                }

                float t = Mathf.Clamp01(slot.Elapsed / slot.Duration);
                float easeOut = 1f - (1f - t) * (1f - t);

                slot.Trans.localScale = Vector3.Lerp(slot.StartScale, slot.EndScale, easeOut);
                if (Mathf.Abs(slot.SpinSpeedY) > 0.01f)
                {
                    slot.Trans.Rotate(0f, slot.SpinSpeedY * step, 0f, Space.Self);
                }

                Color c = slot.BaseColor;
                c.a = slot.BaseColor.a * (1f - t * t);
                MaterialPalette.SetTransparentMaterialColor(slot.Mat, c, true);

                pool[i] = slot;
            }
        }

        private void UpdatePooledBolts(float dt)
        {
            if (_boltPool == null) return;

            for (int i = 0; i < _boltPool.Length; i++)
            {
                if (!_boltPool[i].Active) continue;

                PooledBoltSlot slot = _boltPool[i];
                slot.Elapsed += dt;
                if (slot.Elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.Root.SetActive(false);
                    _boltPool[i] = slot;
                    continue;
                }

                float t = Mathf.Clamp01(slot.Elapsed / slot.Duration);
                float inv = 1f - t;
                float fade = inv * inv;

                // Secondary high-voltage electric arc crackle re-jitter
                if (slot.Elapsed >= slot.NextJitterTime && t < 0.65f)
                {
                    slot.NextJitterTime = slot.Elapsed + 0.065f;
                    int trunkLen = slot.TrunkBasePts.Length;
                    for (int k = 1; k < trunkLen - 1; k++)
                    {
                        slot.TrunkWorkPts[k] = slot.TrunkBasePts[k] + new Vector3(
                            Random.Range(-0.28f, 0.28f),
                            0f,
                            Random.Range(-0.28f, 0.28f));
                    }
                    slot.TrunkCore.SetPositions(slot.TrunkWorkPts);
                    slot.TrunkAura.SetPositions(slot.TrunkWorkPts);

                    for (int b = 0; b < 3; b++)
                    {
                        Vector3[] bBase = slot.BranchBasePts[b];
                        Vector3[] bWork = slot.BranchWorkPts[b];
                        bWork[0] = slot.TrunkWorkPts[b == 0 ? 3 : (b == 1 ? 6 : 9)];
                        for (int k = 1; k < bBase.Length; k++)
                        {
                            bWork[k] = bBase[k] + new Vector3(
                                Random.Range(-0.18f, 0.18f),
                                Random.Range(-0.10f, 0.10f),
                                Random.Range(-0.18f, 0.18f));
                        }
                        slot.BranchCores[b].SetPositions(bWork);
                        slot.BranchAuras[b].SetPositions(bWork);
                    }
                }

                slot.TrunkCore.startWidth = slot.CoreStartW * inv;
                slot.TrunkCore.endWidth = slot.CoreEndW * inv;
                slot.TrunkAura.startWidth = slot.AuraStartW * inv;
                slot.TrunkAura.endWidth = slot.AuraEndW * inv;

                for (int b = 0; b < 3; b++)
                {
                    slot.BranchCores[b].startWidth = slot.CoreStartW * 0.58f * inv;
                    slot.BranchCores[b].endWidth = 0.02f * inv;
                    slot.BranchAuras[b].startWidth = slot.AuraStartW * 0.55f * inv;
                    slot.BranchAuras[b].endWidth = 0.05f * inv;
                }

                MaterialPalette.SetTransparentMaterialColor(slot.CoreMat, Hdr(new Color(1.0f, 0.96f, 0.76f, 1f), 2.5f, fade), true);
                MaterialPalette.SetTransparentMaterialColor(slot.AuraMat, Hdr(new Color(1.0f, 0.28f, 0.22f, 1f), 2.2f, fade * 0.90f), true);

                _boltPool[i] = slot;
            }
        }

        private void UpdatePooledChainBeams(float dt)
        {
            if (_chainBeamPool == null) return;

            for (int i = 0; i < _chainBeamPool.Length; i++)
            {
                if (!_chainBeamPool[i].Active) continue;

                PooledChainBeamSlot slot = _chainBeamPool[i];
                slot.Elapsed += dt;
                if (slot.Elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.Root.SetActive(false);
                    _chainBeamPool[i] = slot;
                    continue;
                }

                float t = Mathf.Clamp01(slot.Elapsed / slot.Duration);
                float inv = 1f - t;
                float fade = inv * inv;

                if (slot.Elapsed >= slot.NextJitterTime && t < 0.74f)
                {
                    slot.NextJitterTime = slot.Elapsed + 0.048f;
                    int len = slot.BasePts.Length;
                    for (int k = 1; k < len - 1; k++)
                    {
                        slot.WorkPts[k] = slot.BasePts[k] + new Vector3(
                            Random.Range(-0.16f, 0.16f),
                            Random.Range(-0.12f, 0.12f),
                            Random.Range(-0.16f, 0.16f));
                    }
                    slot.CoreLine.SetPositions(slot.WorkPts);
                    slot.AuraLine.SetPositions(slot.WorkPts);
                }

                slot.CoreLine.startWidth = slot.CoreWidth * inv;
                slot.CoreLine.endWidth = slot.CoreWidth * 0.78f * inv;
                slot.AuraLine.startWidth = slot.AuraWidth * inv;
                slot.AuraLine.endWidth = slot.AuraWidth * 0.78f * inv;

                Color coreCol = Color.Lerp(slot.BaseColor, Color.white, 0.65f);
                MaterialPalette.SetTransparentMaterialColor(slot.CoreMat, Hdr(coreCol, 2.55f, fade), true);
                MaterialPalette.SetTransparentMaterialColor(slot.AuraMat, Hdr(slot.BaseColor, 2.30f, fade * 0.92f), true);

                _chainBeamPool[i] = slot;
            }
        }

        private static void DeactivateMeshFxPool(PooledMeshFxSlot[] pool)
        {
            if (pool == null) return;
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i].Active = false;
                if (pool[i].Go != null)
                {
                    pool[i].Go.SetActive(false);
                }
            }
        }

        // =====================================================================
        // POOL INITIALIZATION & HDR PARTICLE BURST ENGINE
        // =====================================================================

        private void EnsureContainers()
        {
            if (_containersReady && _vfxContainer != null && _poolContainer != null)
            {
                return;
            }

            MaterialPalette.Initialize();

            // Guarantee multiple simultaneous dynamic spell/explosion lights render per-pixel on the 56x56m stone slab
            if (QualitySettings.pixelLightCount < 8)
            {
                QualitySettings.pixelLightCount = 8;
            }

            if (_vfxContainer == null)
            {
                GameObject vfxObj = new GameObject("VfxContainer");
                vfxObj.transform.SetParent(transform, false);
                _vfxContainer = vfxObj.transform;
            }

            if (_poolContainer == null)
            {
                GameObject poolObj = new GameObject("VfxMasterPool");
                poolObj.transform.SetParent(transform, false);
                _poolContainer = poolObj.transform;
            }

            // Cache shared HDR particle material (> 2.2x luminance so GothicPostProcessing Bloom blazes!)
            if (_hdrParticleAdditiveMat == null)
            {
                _hdrParticleAdditiveMat = new Material(MaterialPalette.ParticleAdditive);
                _hdrParticleAdditiveMat.name = "VFX_HDR_ParticleAdditive";
                if (_hdrParticleAdditiveMat.HasProperty("_TintColor"))
                {
                    _hdrParticleAdditiveMat.SetColor("_TintColor", new Color(1.12f, 1.12f, 1.12f, 0.62f));
                }
                else if (_hdrParticleAdditiveMat.HasProperty("_Color"))
                {
                    _hdrParticleAdditiveMat.SetColor("_Color", new Color(2.20f, 2.20f, 2.20f, 1.0f));
                }
            }

            // Cache shared collider-free procedural meshes once
            _cachedCubeMesh = ProceduralMeshFactory.GetPrimitiveMesh(PrimitiveType.Cube);
            _cachedSphereMesh = ProceduralMeshFactory.GetPrimitiveMesh(PrimitiveType.Sphere);
            _cachedCrystalMesh = ProceduralMeshFactory.CreateCrystalMesh(0.11f, 0.30f, 5);
            _cachedSplinterConeMesh = ProceduralMeshFactory.GetConeMesh(0.085f, 0.015f, 0.32f, 5);
            _cachedDoubleRingMesh = ProceduralMeshFactory.CreateDoubleSidedRingMesh(0.76f, 1.0f, 32);
            _cachedSlashCrescentMesh = ProceduralMeshFactory.CreateCrescentBladeMesh(1.38f, 0.78f, 164f, 0.055f, 14);

            // 1. 64 Pooled Particle Emitters
            _burstPool.Clear();
            _burstRenderers.Clear();
            for (int i = 0; i < ParticlePoolSize; i++)
            {
                ParticleSystemRenderer psr;
                ParticleSystem ps = CreatePooledBurstEmitter(i, out psr);
                _burstPool.Add(ps);
                _burstRenderers.Add(psr);
            }
            _poolCursor = 0;

            // 2. 16 Pooled Dynamic Point Lights
            _lightPool = new PooledLightSlot[LightPoolSize];
            for (int i = 0; i < LightPoolSize; i++)
            {
                _lightPool[i] = CreatePooledLightSlot(i);
            }
            _lightCursor = 0;

            // 3. 72 Pooled 3D Shatter Debris Shards
            _debrisPool = new PooledDebrisSlot[DebrisPoolSize];
            for (int i = 0; i < DebrisPoolSize; i++)
            {
                _debrisPool[i] = CreatePooledDebrisSlot(i);
            }
            _debrisCursor = 0;

            // 4. 36 Pooled Dual-Layer Ground Scorch / Blood / Rune Decals
            _decalPool = new PooledDecalSlot[DecalPoolSize];
            for (int i = 0; i < DecalPoolSize; i++)
            {
                _decalPool[i] = CreatePooledDecalSlot(i);
            }
            _decalCursor = 0;

            // 5. 14 Pooled 3D Ashen Warden Ghost Afterimages
            _afterimagePool = new PooledAfterimageSlot[AfterimagePoolSize];
            for (int i = 0; i < AfterimagePoolSize; i++)
            {
                _afterimagePool[i] = CreatePooledAfterimageSlot(i);
            }
            _afterimageCursor = 0;

            // 6. Pooled 3D Rings, Slash Arcs, Energy Domes & Multi-Branched Forked Sky-Bolts
            _ringPool = new PooledMeshFxSlot[RingPoolSize];
            for (int i = 0; i < RingPoolSize; i++)
            {
                _ringPool[i] = CreatePooledMeshFxSlot("PooledRing_" + i, _cachedDoubleRingMesh, null, 3007);
            }
            _ringCursor = 0;

            _slashPool = new PooledMeshFxSlot[SlashPoolSize];
            for (int i = 0; i < SlashPoolSize; i++)
            {
                _slashPool[i] = CreatePooledMeshFxSlot("PooledSlash_" + i, _cachedSlashCrescentMesh, null, 3008);
            }
            _slashCursor = 0;

            _domePool = new PooledMeshFxSlot[DomePoolSize];
            for (int i = 0; i < DomePoolSize; i++)
            {
                _domePool[i] = CreatePooledMeshFxSlot("PooledDome_" + i, _cachedSphereMesh, MaterialPalette.GetRadialGlowTexture(), 3008);
            }
            _domeCursor = 0;

            _boltPool = new PooledBoltSlot[BoltPoolSize];
            for (int i = 0; i < BoltPoolSize; i++)
            {
                _boltPool[i] = CreatePooledBoltSlot(i);
            }
            _boltCursor = 0;

            _chainBeamPool = new PooledChainBeamSlot[ChainBeamPoolSize];
            for (int i = 0; i < ChainBeamPoolSize; i++)
            {
                _chainBeamPool[i] = CreatePooledChainBeamSlot(i);
            }
            _chainBeamCursor = 0;

            _containersReady = true;
        }

        private ParticleSystem CreatePooledBurstEmitter(int index, out ParticleSystemRenderer psr)
        {
            GameObject go = new GameObject("PooledBurst_" + index);
            go.transform.SetParent(_poolContainer, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 128;

            ParticleSystem.EmissionModule em = ps.emission;
            em.enabled = false;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.88f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            ParticleSystem.SizeOverLifetimeModule sizeMod = ps.sizeOverLifetime;
            sizeMod.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve();
            sizeCurve.AddKey(0f, 1.0f);
            sizeCurve.AddKey(0.58f, 0.76f);
            sizeCurve.AddKey(1f, 0.04f);
            sizeMod.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = _hdrParticleAdditiveMat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.velocityScale = 0.042f;
            psr.lengthScale = 1.85f;

            return ps;
        }

        private PooledLightSlot CreatePooledLightSlot(int index)
        {
            GameObject go = new GameObject("PooledDynamicLight_" + index);
            go.transform.SetParent(_poolContainer, false);

            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            l.enabled = false;

            go.SetActive(false);

            PooledLightSlot slot = new PooledLightSlot();
            slot.Go = go;
            slot.Trans = go.transform;
            slot.LightComp = l;
            slot.Active = false;
            return slot;
        }

        private PooledDebrisSlot CreatePooledDebrisSlot(int index)
        {
            GameObject go = new GameObject("PooledDebris_" + index);
            go.transform.SetParent(_poolContainer, false);

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _cachedCubeMesh;

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialPalette.BoneIvory;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            go.SetActive(false);

            PooledDebrisSlot slot = new PooledDebrisSlot();
            slot.Go = go;
            slot.Trans = go.transform;
            slot.Filter = mf;
            slot.Renderer = mr;
            slot.Active = false;
            return slot;
        }

        private PooledDecalSlot CreatePooledDecalSlot(int index)
        {
            GameObject root = new GameObject("PooledDecal_" + index);
            root.transform.SetParent(_poolContainer, false);

            Material stainMat = MaterialPalette.CreateTransparentTexturedMaterial(
                new Color(0.15f, 0.02f, 0.04f, 0.85f),
                MaterialPalette.GetRadialGlowTexture(),
                false);
            stainMat.renderQueue = 2992;

            Material glowMat = MaterialPalette.CreateTransparentTexturedMaterial(
                MaterialPalette.BloodGlowColor,
                MaterialPalette.GetRadialGlowTexture(),
                true);
            glowMat.renderQueue = 2994;

            ProceduralMeshFactory.CreatePart(
                "StainQuad",
                PrimitiveType.Quad,
                root.transform,
                Vector3.zero,
                new Vector3(90f, 0f, 0f),
                Vector3.one,
                stainMat,
                false);

            ProceduralMeshFactory.CreatePart(
                "GlowQuad",
                PrimitiveType.Quad,
                root.transform,
                new Vector3(0f, 0.003f, 0f),
                new Vector3(90f, 0f, 0f),
                Vector3.one * 0.96f,
                glowMat,
                false);

            root.SetActive(false);

            PooledDecalSlot slot = new PooledDecalSlot();
            slot.Go = root;
            slot.Trans = root.transform;
            slot.StainMat = stainMat;
            slot.GlowMat = glowMat;
            slot.Active = false;
            return slot;
        }

        private PooledAfterimageSlot CreatePooledAfterimageSlot(int index)
        {
            GameObject root = new GameObject("PooledWardenAfterimage_" + index);
            root.transform.SetParent(_poolContainer, false);

            Material cyanMat = MaterialPalette.CreateTransparentSolidMaterial(
                Hdr(MaterialPalette.SoulCyanColor, 2.1f, 0.75f),
                true);
            cyanMat.renderQueue = 3006;

            Material crimsonMat = MaterialPalette.CreateTransparentSolidMaterial(
                Hdr(MaterialPalette.BloodGlowColor, 2.1f, 0.72f),
                true);
            crimsonMat.renderQueue = 3007;

            // 1:1 Ashen Warden Gothic Witch-Hunter Silhouette (Torso/Coat + Pauldrons + Wide-Brimmed Hat + Cone + Billowing Cloak + Scythe Crescent)
            ProceduralMeshFactory.CreateMeshPart(
                "GhostCoatBody",
                ProceduralMeshFactory.GetConeMesh(0.48f, 0.26f, 1.20f, 8),
                root.transform,
                new Vector3(0f, 0.72f, 0f),
                new Vector3(8f, 0f, 0f),
                Vector3.one,
                cyanMat,
                false);

            ProceduralMeshFactory.CreatePart(
                "GhostLeftPauldron",
                PrimitiveType.Sphere,
                root.transform,
                new Vector3(-0.40f, 1.30f, 0f),
                new Vector3(0f, 0f, 18f),
                new Vector3(0.36f, 0.24f, 0.36f),
                cyanMat,
                false);

            ProceduralMeshFactory.CreatePart(
                "GhostRightPauldron",
                PrimitiveType.Sphere,
                root.transform,
                new Vector3(0.40f, 1.30f, 0f),
                new Vector3(0f, 0f, -18f),
                new Vector3(0.36f, 0.24f, 0.36f),
                cyanMat,
                false);

            ProceduralMeshFactory.CreatePart(
                "GhostHead",
                PrimitiveType.Sphere,
                root.transform,
                new Vector3(0f, 1.56f, 0.02f),
                Vector3.zero,
                new Vector3(0.30f, 0.32f, 0.30f),
                cyanMat,
                false);

            ProceduralMeshFactory.CreatePart(
                "GhostHatBrim",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0f, 1.72f, 0.02f),
                new Vector3(-6f, 0f, 0f),
                new Vector3(0.86f, 0.035f, 0.86f),
                cyanMat,
                false);

            ProceduralMeshFactory.CreateMeshPart(
                "GhostHatCone",
                ProceduralMeshFactory.GetConeMesh(0.22f, 0.025f, 0.46f, 7),
                root.transform,
                new Vector3(0f, 1.94f, -0.03f),
                new Vector3(-14f, 0f, 0f),
                Vector3.one,
                crimsonMat,
                false);

            ProceduralMeshFactory.CreateMeshPart(
                "GhostCloak",
                ProceduralMeshFactory.GetConeMesh(0.56f, 0.22f, 1.18f, 7),
                root.transform,
                new Vector3(0f, 0.84f, -0.28f),
                new Vector3(24f, 0f, 0f),
                new Vector3(1.05f, 1f, 0.55f),
                crimsonMat,
                false);

            ProceduralMeshFactory.CreatePart(
                "GhostScytheShaft",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0.38f, 0.96f, 0.32f),
                new Vector3(68f, 14f, 0f),
                new Vector3(0.06f, 0.88f, 0.06f),
                cyanMat,
                false);

            ProceduralMeshFactory.CreateMeshPart(
                "GhostScytheCrescent",
                ProceduralMeshFactory.CreateCrescentBladeMesh(0.76f, 0.44f, 145f, 0.06f, 12),
                root.transform,
                new Vector3(0.24f, 1.24f, 0.98f),
                new Vector3(0f, -38f, 14f),
                Vector3.one,
                crimsonMat,
                false);

            root.SetActive(false);

            PooledAfterimageSlot slot = new PooledAfterimageSlot();
            slot.Go = root;
            slot.Trans = root.transform;
            slot.CyanMat = cyanMat;
            slot.CrimsonMat = crimsonMat;
            slot.Active = false;
            return slot;
        }

        private PooledMeshFxSlot CreatePooledMeshFxSlot(string name, Mesh mesh, Texture2D optionalTex, int renderQueue)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_poolContainer, false);

            Material mat = (optionalTex != null)
                ? MaterialPalette.CreateTransparentTexturedMaterial(Color.white, optionalTex, true)
                : MaterialPalette.CreateTransparentSolidMaterial(Color.white, true);
            mat.renderQueue = renderQueue;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            go.SetActive(false);

            PooledMeshFxSlot slot = new PooledMeshFxSlot();
            slot.Go = go;
            slot.Trans = go.transform;
            slot.Mat = mat;
            slot.Active = false;
            return slot;
        }

        private PooledBoltSlot CreatePooledBoltSlot(int index)
        {
            GameObject root = new GameObject("PooledForkedLightning_" + index);
            root.transform.SetParent(_poolContainer, false);

            Material coreMat = MaterialPalette.CreateTransparentSolidMaterial(
                Hdr(new Color(1.0f, 0.96f, 0.76f, 1f), 2.5f, 1.0f),
                true);
            coreMat.renderQueue = 3012;

            Material auraMat = MaterialPalette.CreateTransparentSolidMaterial(
                Hdr(new Color(1.0f, 0.28f, 0.22f, 1f), 2.2f, 0.90f),
                true);
            auraMat.renderQueue = 3011;

            const int trunkVerts = 13;
            const int branchVerts = 6;

            PooledBoltSlot slot = new PooledBoltSlot();
            slot.Root = root;
            slot.CoreMat = coreMat;
            slot.AuraMat = auraMat;
            slot.CoreStartW = 0.36f;
            slot.CoreEndW = 0.14f;
            slot.AuraStartW = 0.92f;
            slot.AuraEndW = 0.34f;

            slot.TrunkBasePts = new Vector3[trunkVerts];
            slot.TrunkWorkPts = new Vector3[trunkVerts];
            slot.TrunkCore = CreatePreallocatedBoltLine(root.transform, "TrunkCore", trunkVerts, slot.CoreStartW, slot.CoreEndW, coreMat);
            slot.TrunkAura = CreatePreallocatedBoltLine(root.transform, "TrunkAura", trunkVerts, slot.AuraStartW, slot.AuraEndW, auraMat);

            slot.BranchCores = new LineRenderer[3];
            slot.BranchAuras = new LineRenderer[3];
            slot.BranchBasePts = new Vector3[3][];
            slot.BranchWorkPts = new Vector3[3][];

            for (int b = 0; b < 3; b++)
            {
                slot.BranchBasePts[b] = new Vector3[branchVerts];
                slot.BranchWorkPts[b] = new Vector3[branchVerts];
                slot.BranchCores[b] = CreatePreallocatedBoltLine(root.transform, "BranchCore_" + b, branchVerts, slot.CoreStartW * 0.58f, 0.02f, coreMat);
                slot.BranchAuras[b] = CreatePreallocatedBoltLine(root.transform, "BranchAura_" + b, branchVerts, slot.AuraStartW * 0.55f, 0.05f, auraMat);
            }

            root.SetActive(false);
            slot.Active = false;
            return slot;
        }

        private PooledChainBeamSlot CreatePooledChainBeamSlot(int index)
        {
            GameObject root = new GameObject("PooledChainBeam_" + index);
            root.transform.SetParent(_poolContainer, false);

            Material coreMat = MaterialPalette.CreateTransparentSolidMaterial(
                Hdr(Color.white, 2.5f, 1.0f),
                true);
            coreMat.renderQueue = 3013;

            Material auraMat = MaterialPalette.CreateTransparentSolidMaterial(
                Hdr(MaterialPalette.LustMagentaColor, 2.3f, 0.92f),
                true);
            auraMat.renderQueue = 3012;

            const int beamVerts = 10;

            PooledChainBeamSlot slot = new PooledChainBeamSlot();
            slot.Root = root;
            slot.CoreMat = coreMat;
            slot.AuraMat = auraMat;
            slot.CoreWidth = 0.14f;
            slot.AuraWidth = 0.42f;
            slot.BasePts = new Vector3[beamVerts];
            slot.WorkPts = new Vector3[beamVerts];
            slot.CoreLine = CreatePreallocatedBoltLine(root.transform, "ChainCore", beamVerts, slot.CoreWidth, slot.CoreWidth * 0.78f, coreMat);
            slot.AuraLine = CreatePreallocatedBoltLine(root.transform, "ChainAura", beamVerts, slot.AuraWidth, slot.AuraWidth * 0.78f, auraMat);

            root.SetActive(false);
            slot.Active = false;
            return slot;
        }

        private static LineRenderer CreatePreallocatedBoltLine(Transform parent, string name, int vertexCount, float startWidth, float endWidth, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = vertexCount;
            lr.startWidth = startWidth;
            lr.endWidth = endWidth;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 2;
            lr.sharedMaterial = mat;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        private void EmitPooledParticles(
            Vector3 position,
            Quaternion directionRot,
            int count,
            Color colorA,
            Color colorB,
            float minLife,
            float maxLife,
            float minSpeed,
            float maxSpeed,
            float minSize,
            float maxSize,
            float shapeRadius,
            float gravityMod,
            bool unscaledTime,
            bool upwardCone,
            bool additiveHdr,
            bool stretchedSparks)
        {
            if (_burstPool.Count == 0 || count <= 0)
            {
                return;
            }

            // Prefer an idle emitter so live smoke vs stretched sparks never mutate mid-flight
            int chosenIdx = -1;
            for (int i = 0; i < _burstPool.Count; i++)
            {
                int idx = (_poolCursor + i) % _burstPool.Count;
                ParticleSystem candidate = _burstPool[idx];
                if (candidate != null && candidate.particleCount == 0)
                {
                    chosenIdx = idx;
                    break;
                }
            }

            if (chosenIdx < 0)
            {
                chosenIdx = _poolCursor;
                if (_burstPool[chosenIdx] != null)
                {
                    _burstPool[chosenIdx].Clear();
                }
            }
            _poolCursor = (chosenIdx + 1) % _burstPool.Count;

            ParticleSystem ps = _burstPool[chosenIdx];
            ParticleSystemRenderer psr = _burstRenderers[chosenIdx];
            if (ps == null || psr == null)
            {
                return;
            }

            ps.transform.position = position;
            ps.transform.rotation = upwardCone ? Quaternion.Euler(-90f, 0f, 0f) : directionRot;

            psr.sharedMaterial = additiveHdr ? _hdrParticleAdditiveMat : MaterialPalette.ParticleAlphaBlended;
            psr.renderMode = stretchedSparks ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;

            ParticleSystem.MainModule main = ps.main;
            main.useUnscaledTime = unscaledTime;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.gravityModifier = gravityMod;

            ParticleSystem.ShapeModule shape = ps.shape;
            if (upwardCone)
            {
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 34f;
                shape.radius = Mathf.Max(0.05f, shapeRadius);
            }
            else if (directionRot != Quaternion.identity && stretchedSparks)
            {
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 48f;
                shape.radius = Mathf.Max(0.05f, shapeRadius);
            }
            else
            {
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = Mathf.Max(0.05f, shapeRadius);
            }

            ps.Emit(count);
        }

        private void DestroyPooledMaterials()
        {
            if (_hdrParticleAdditiveMat != null)
            {
                Destroy(_hdrParticleAdditiveMat);
                _hdrParticleAdditiveMat = null;
            }

            if (_decalPool != null)
            {
                for (int i = 0; i < _decalPool.Length; i++)
                {
                    if (_decalPool[i].StainMat != null) Destroy(_decalPool[i].StainMat);
                    if (_decalPool[i].GlowMat != null) Destroy(_decalPool[i].GlowMat);
                }
            }

            if (_afterimagePool != null)
            {
                for (int i = 0; i < _afterimagePool.Length; i++)
                {
                    if (_afterimagePool[i].CyanMat != null) Destroy(_afterimagePool[i].CyanMat);
                    if (_afterimagePool[i].CrimsonMat != null) Destroy(_afterimagePool[i].CrimsonMat);
                }
            }

            DestroyMeshFxMaterials(_ringPool);
            DestroyMeshFxMaterials(_slashPool);
            DestroyMeshFxMaterials(_domePool);

            if (_boltPool != null)
            {
                for (int i = 0; i < _boltPool.Length; i++)
                {
                    if (_boltPool[i].CoreMat != null) Destroy(_boltPool[i].CoreMat);
                    if (_boltPool[i].AuraMat != null) Destroy(_boltPool[i].AuraMat);
                }
            }

            if (_chainBeamPool != null)
            {
                for (int i = 0; i < _chainBeamPool.Length; i++)
                {
                    if (_chainBeamPool[i].CoreMat != null) Destroy(_chainBeamPool[i].CoreMat);
                    if (_chainBeamPool[i].AuraMat != null) Destroy(_chainBeamPool[i].AuraMat);
                }
            }
        }

        private static void DestroyMeshFxMaterials(PooledMeshFxSlot[] pool)
        {
            if (pool == null) return;
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i].Mat != null)
                {
                    Destroy(pool[i].Mat);
                }
            }
        }

        // =====================================================================
        // SELF-CLEANING TRANSIENT VFX RUNNERS (TELEGRAPH & ASCENSION PILLAR)
        // =====================================================================

        private class TelegraphCircleRunner : MonoBehaviour
        {
            private Transform _outerRing;
            private Transform _fillDisc;
            private Transform _innerEdge;
            private Material _outerMat;
            private Material _fillMat;
            private Material _innerEdgeMat;
            private float _radius;
            private float _duration;
            private float _elapsed;
            private Color _color;

            public void Init(
                Transform outerRing,
                Transform fillDisc,
                Transform innerEdge,
                Material outerMat,
                Material fillMat,
                Material innerEdgeMat,
                float radius,
                float duration,
                Color color)
            {
                _outerRing = outerRing;
                _fillDisc = fillDisc;
                _innerEdge = innerEdge;
                _outerMat = outerMat;
                _fillMat = fillMat;
                _innerEdgeMat = innerEdgeMat;
                _radius = radius;
                _duration = duration;
                _color = color;
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                if (dt <= 0f) return;

                _elapsed += dt;
                float t = Mathf.Clamp01(_elapsed / _duration);

                float progressScale = Mathf.Lerp(0.15f, 1.0f, t);
                if (_fillDisc != null)
                {
                    float d = _radius * 2f * progressScale;
                    _fillDisc.localScale = new Vector3(d, d, 1f);
                    _fillDisc.Rotate(0f, 0f, 42f * dt, Space.Self);
                }

                if (_innerEdge != null)
                {
                    float r = _radius * progressScale;
                    _innerEdge.localScale = new Vector3(r, 1f, r);
                }

                float pulse = (t > 0.75f) ? (0.78f + 0.28f * Mathf.Sin(t * 82f)) : (0.88f + 0.16f * Mathf.Sin(t * 20f));
                Color outerC = Hdr(_color, 1.85f * pulse, 0.94f * pulse);
                Color fillC = Hdr(_color, 1.55f * pulse, Mathf.Lerp(0.36f, 0.82f, t) * pulse);
                Color edgeC = Hdr(Color.Lerp(_color, Color.white, t * 0.70f), 2.0f, 0.94f);

                MaterialPalette.SetTransparentMaterialColor(_outerMat, outerC, true);
                MaterialPalette.SetTransparentMaterialColor(_fillMat, fillC, true);
                MaterialPalette.SetTransparentMaterialColor(_innerEdgeMat, edgeC, true);

                if (_outerRing != null)
                {
                    _outerRing.Rotate(0f, -24f * dt, 0f, Space.Self);
                }

                if (_elapsed >= _duration)
                {
                    Destroy(gameObject);
                }
            }

            private void OnDestroy()
            {
                if (_outerMat != null) Destroy(_outerMat);
                if (_fillMat != null) Destroy(_fillMat);
                if (_innerEdgeMat != null) Destroy(_innerEdgeMat);
            }
        }

        private class TransientDualFadeRunner : MonoBehaviour
        {
            private Material _matA;
            private Color _colorA;
            private Material _matB;
            private Color _colorB;
            private Vector3 _startScale;
            private Vector3 _endScale;
            private float _duration;
            private bool _unscaled;
            private float _elapsed;

            public void Init(Material matA, Color colorA, Material matB, Color colorB, Vector3 startScale, Vector3 endScale, float duration, bool unscaled)
            {
                _matA = matA;
                _colorA = colorA;
                _matB = matB;
                _colorB = colorB;
                _startScale = startScale;
                _endScale = endScale;
                _duration = Mathf.Max(0.05f, duration);
                _unscaled = unscaled;
                transform.localScale = startScale;
            }

            private void Update()
            {
                float dt = _unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                if (dt <= 0f) return;

                _elapsed += dt;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float easeOut = 1f - (1f - t) * (1f - t);

                transform.localScale = Vector3.Lerp(_startScale, _endScale, easeOut);
                transform.Rotate(0f, 72f * dt, 0f, Space.Self);

                float alpha = (t < 0.14f) ? (t / 0.14f) : (1f - ((t - 0.14f) / 0.86f));
                Color cA = _colorA;
                cA.a = _colorA.a * alpha;
                Color cB = _colorB;
                cB.a = _colorB.a * alpha;

                MaterialPalette.SetTransparentMaterialColor(_matA, cA, true);
                MaterialPalette.SetTransparentMaterialColor(_matB, cB, true);

                if (_elapsed >= _duration)
                {
                    Destroy(gameObject);
                }
            }

            private void OnDestroy()
            {
                if (_matA != null) Destroy(_matA);
                if (_matB != null) Destroy(_matB);
            }
        }
    }
}
