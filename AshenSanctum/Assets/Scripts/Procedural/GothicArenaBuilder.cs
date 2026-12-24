using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    /// <summary>
    /// Procedurally constructs the 56m x 56m Ashen Sanctum ruined Gothic Cathedral Courtyard,
    /// registers the 8 strategic arena obstacles, manages arena clamping/spawn sampling,
    /// flickering fire braziers, drifting ash embers, and Blood Eclipse atmosphere shifts.
    /// </summary>
    public class GothicArenaBuilder : MonoBehaviour
    {
        public static GothicArenaBuilder Instance { get; private set; }

        public const float ArenaHalfSize = 28f;
        public const float PlayableHalfSize = 26.8f;

        private readonly List<ArenaObstacle> _obstacles = new List<ArenaObstacle>(8);
        public IReadOnlyList<ArenaObstacle> Obstacles => _obstacles;

        private Transform _arenaRoot;
        private Light _moonLight;
        private readonly List<Light> _brazierLights = new List<Light>(4);
        private readonly List<Transform> _brazierFlameRoots = new List<Transform>(4);
        private readonly List<ParticleSystem> _brazierParticles = new List<ParticleSystem>(4);
        private ParticleSystem _ambientAshSystem;
        private Transform _sanctumRuneDecalTransform;

        private float _targetEclipse;
        private float _currentEclipse;
        private bool _arenaBuilt;

        // Normal Moonlight Atmosphere Colors
        private static readonly Color NormalFogColor = new Color(0.043f, 0.035f, 0.063f, 1f);      // #0B0910
        private static readonly Color NormalAmbientColor = new Color(0.157f, 0.133f, 0.208f, 1f);  // #282235
        private static readonly Color NormalMoonColor = new Color(0.557f, 0.643f, 0.847f, 1f);     // #8EA4D8
        private static readonly Color NormalBrazierColor = new Color(1.00f, 0.56f, 0.24f, 1f);

        // Blood Eclipse Boss Atmosphere Colors
        private static readonly Color EclipseFogColor = new Color(0.175f, 0.025f, 0.055f, 1f);
        private static readonly Color EclipseAmbientColor = new Color(0.28f, 0.075f, 0.115f, 1f);
        private static readonly Color EclipseMoonColor = new Color(0.84f, 0.28f, 0.34f, 1f);
        private static readonly Color EclipseBrazierColor = new Color(1.00f, 0.22f, 0.16f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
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
            BuildAmbientAshParticles();

            _currentEclipse = 0f;
            _targetEclipse = 0f;
            ApplyAtmosphere(_currentEclipse);

            _arenaBuilt = true;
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

        private void Update()
        {
            if (!_arenaBuilt) return;

            float unscaledTime = Time.unscaledTime;
            float unscaledDt = Time.unscaledDeltaTime;

            // Smooth Blood Eclipse atmosphere interpolation
            if (!Mathf.Approximately(_currentEclipse, _targetEclipse))
            {
                _currentEclipse = Mathf.MoveTowards(_currentEclipse, _targetEclipse, unscaledDt * 0.55f);
                ApplyAtmosphere(_currentEclipse);
            }

            // Dynamic brazier fire flicker (works smoothly even on Title Screen)
            Color brazierColor = Color.Lerp(NormalBrazierColor, EclipseBrazierColor, _currentEclipse);
            for (int i = 0; i < _brazierLights.Count; i++)
            {
                Light l = _brazierLights[i];
                if (l != null)
                {
                    float n1 = Mathf.Sin(unscaledTime * 7.3f + i * 2.1f);
                    float n2 = Mathf.Sin(unscaledTime * 13.7f + i * 4.3f) * 0.5f;
                    float n3 = Mathf.PerlinNoise(unscaledTime * 3.8f + i * 11.7f, 1.5f) - 0.5f;
                    float flicker = 1f + (n1 * 0.08f + n2 * 0.06f + n3 * 0.22f);
                    l.intensity = (2.75f + _currentEclipse * 0.85f) * flicker;
                    l.color = brazierColor;
                }

                if (i < _brazierFlameRoots.Count && _brazierFlameRoots[i] != null)
                {
                    float fScaleY = 1f + Mathf.Sin(unscaledTime * 11.5f + i * 1.9f) * 0.16f + _currentEclipse * 0.28f;
                    float fScaleXZ = 1f + Mathf.Cos(unscaledTime * 9.2f + i * 2.7f) * 0.09f;
                    _brazierFlameRoots[i].localScale = new Vector3(fScaleXZ, fScaleY, fScaleXZ);
                    _brazierFlameRoots[i].localRotation = Quaternion.Euler(0f, unscaledTime * (38f + i * 9f), 0f);
                }
            }

            // Central Sanctum Rune heartbeat pulse
            if (MaterialPalette.SanctumRuneFloor != null)
            {
                float pulseSpeed = Mathf.Lerp(1.6f, 3.8f, _currentEclipse);
                float pulse = 0.5f + 0.5f * Mathf.Sin(unscaledTime * pulseSpeed);
                Color calm = new Color(0.68f, 0.09f, 0.18f, 0.52f + pulse * 0.16f);
                Color eclipse = new Color(1.00f, 0.12f, 0.24f, 0.80f + pulse * 0.20f);
                MaterialPalette.SetTransparentMaterialColor(
                    MaterialPalette.SanctumRuneFloor,
                    Color.Lerp(calm, eclipse, _currentEclipse),
                    true);
            }

            if (_sanctumRuneDecalTransform != null)
            {
                float rotSpeed = Mathf.Lerp(2.2f, 9.5f, _currentEclipse);
                _sanctumRuneDecalTransform.Rotate(0f, 0f, rotSpeed * unscaledDt, Space.Self);
            }
        }

        private void ApplyAtmosphere(float eclipse)
        {
            RenderSettings.fogColor = Color.Lerp(NormalFogColor, EclipseFogColor, eclipse);
            RenderSettings.fogDensity = Mathf.Lerp(0.0145f, 0.0195f, eclipse);
            RenderSettings.ambientLight = Color.Lerp(NormalAmbientColor, EclipseAmbientColor, eclipse);

            if (_moonLight != null)
            {
                _moonLight.color = Color.Lerp(NormalMoonColor, EclipseMoonColor, eclipse);
                _moonLight.intensity = Mathf.Lerp(0.95f, 1.15f, eclipse);
            }

            if (_ambientAshSystem != null)
            {
                ParticleSystem.MainModule main = _ambientAshSystem.main;
                Color cA = Color.Lerp(new Color(0.55f, 0.52f, 0.65f, 0.55f), new Color(1.0f, 0.24f, 0.22f, 0.85f), eclipse);
                Color cB = Color.Lerp(new Color(0.95f, 0.45f, 0.20f, 0.65f), new Color(1.0f, 0.62f, 0.18f, 0.95f), eclipse);
                main.startColor = new ParticleSystem.MinMaxGradient(cA, cB);

                ParticleSystem.EmissionModule em = _ambientAshSystem.emission;
                em.rateOverTime = Mathf.Lerp(28f, 62f, eclipse);
            }
        }

        // =====================================================================
        // ARCHITECTURAL BUILDERS
        // =====================================================================

        private void BuildCourtyardFloor()
        {
            Transform floorGroup = CreateGroup("FloorGroup");

            // Main playable 56m x 56m weathered cobblestone courtyard strictly at y = 0
            ProceduralMeshFactory.CreatePart(
                "CourtyardCobblestones",
                PrimitiveType.Quad,
                floorGroup,
                Vector3.zero,
                new Vector3(90f, 0f, 0f),
                new Vector3(ArenaHalfSize * 2f, ArenaHalfSize * 2f, 1f),
                MaterialPalette.CrackedFloorStone,
                false);

            // Outer dark earth & crypt apron extending past walls so camera never reveals void
            ProceduralMeshFactory.CreatePart(
                "OuterCryptGround",
                PrimitiveType.Quad,
                floorGroup,
                new Vector3(0f, -0.06f, 0f),
                new Vector3(90f, 0f, 0f),
                new Vector3(110f, 110f, 1f),
                MaterialPalette.OuterEarth,
                false);

            // Recessed obsidian stone cross-walkways guiding eye from Center to the 4 Braziers
            ProceduralMeshFactory.CreatePart(
                "WalkwayNS",
                PrimitiveType.Cube,
                floorGroup,
                new Vector3(0f, -0.045f, 0f),
                Vector3.zero,
                new Vector3(3.8f, 0.10f, 52f),
                MaterialPalette.ObsidianStone,
                false);
            ProceduralMeshFactory.CreatePart(
                "WalkwayEW",
                PrimitiveType.Cube,
                floorGroup,
                new Vector3(0f, -0.046f, 0f),
                Vector3.zero,
                new Vector3(52f, 0.10f, 3.8f),
                MaterialPalette.ObsidianStone,
                false);

            // Subtle antique-gold edge trim strips framing the walkways
            float[] stripOffsets = new float[] { -1.96f, 1.96f };
            for (int i = 0; i < stripOffsets.Length; i++)
            {
                ProceduralMeshFactory.CreatePart(
                    "WalkwayTrimNS_" + i,
                    PrimitiveType.Cube,
                    floorGroup,
                    new Vector3(stripOffsets[i], -0.040f, 0f),
                    Vector3.zero,
                    new Vector3(0.12f, 0.10f, 52f),
                    MaterialPalette.WeatheredGranite,
                    false);
                ProceduralMeshFactory.CreatePart(
                    "WalkwayTrimEW_" + i,
                    PrimitiveType.Cube,
                    floorGroup,
                    new Vector3(0f, -0.041f, stripOffsets[i]),
                    Vector3.zero,
                    new Vector3(52f, 0.10f, 0.12f),
                    MaterialPalette.WeatheredGranite,
                    false);
            }
        }

        private void BuildCenterSanctumSigil()
        {
            Transform sanctumGroup = CreateGroup("CenterSanctumSigil");

            // Concentric sculpted obsidian + antique-gold inlaid stone rings
            ProceduralMeshFactory.CreateMeshPart(
                "OuterStoneRing",
                ProceduralMeshFactory.CreateRingMesh(4.85f, 5.45f, 40),
                sanctumGroup,
                new Vector3(0f, 0.012f, 0f),
                Vector3.zero,
                Vector3.one,
                MaterialPalette.ObsidianStone,
                false);

            ProceduralMeshFactory.CreateMeshPart(
                "GoldInlayRing",
                ProceduralMeshFactory.CreateRingMesh(4.72f, 4.86f, 40),
                sanctumGroup,
                new Vector3(0f, 0.016f, 0f),
                Vector3.zero,
                Vector3.one,
                MaterialPalette.AntiqueGold,
                false);

            // Glowing procedural Blood Eclipse rune floor decal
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

                // Hanging iron wall sconce facing courtyard center with glowing crimson ember
                Vector3 toCenter = new Vector3(-pos.x, 0f, -pos.z).normalized;
                Vector3 sconcePos = toCenter * 1.15f + new Vector3(0f, 3.4f, 0f);
                ProceduralMeshFactory.CreatePart("SconceBracket", PrimitiveType.Cube, pRoot, sconcePos, Vector3.zero, new Vector3(0.32f, 0.16f, 0.32f), MaterialPalette.AgedIron);
                ProceduralMeshFactory.CreateMeshPart("SconceLantern", ProceduralMeshFactory.CreateCrystalMesh(0.16f, 0.38f, 6), pRoot, sconcePos + new Vector3(0f, 0.28f, 0f), Vector3.zero, Vector3.one, MaterialPalette.BrimstoneOrangeGlow, false);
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

                // Carved octagonal stone pedestal
                ProceduralMeshFactory.CreateMeshPart("PedestalBase", ProceduralMeshFactory.GetConeMesh(1.18f, 0.96f, 0.55f, 8), bRoot, new Vector3(0f, 0.275f, 0f), Vector3.zero, Vector3.one, MaterialPalette.ObsidianStone);
                ProceduralMeshFactory.CreateMeshPart("PedestalStem", ProceduralMeshFactory.GetConeMesh(0.76f, 0.62f, 0.82f, 8), bRoot, new Vector3(0f, 0.92f, 0f), Vector3.zero, Vector3.one, MaterialPalette.WeatheredGranite);

                // Wrought-iron flanged fire bowl
                ProceduralMeshFactory.CreateMeshPart("IronBowl", ProceduralMeshFactory.GetConeMesh(0.58f, 1.08f, 0.62f, 8), bRoot, new Vector3(0f, 1.56f, 0f), Vector3.zero, Vector3.one, MaterialPalette.AgedIron);
                ProceduralMeshFactory.CreateMeshPart("BowlGoldRim", ProceduralMeshFactory.CreateDoubleSidedRingMesh(0.95f, 1.14f, 16), bRoot, new Vector3(0f, 1.88f, 0f), Vector3.zero, Vector3.one, MaterialPalette.AntiqueGold);

                // 4 iron claw spikes around bowl rim
                for (int c = 0; c < 4; c++)
                {
                    float a = c * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                    ProceduralMeshFactory.CreateMeshPart(
                        "BowlClaw_" + c,
                        ProceduralMeshFactory.GetConeMesh(0.11f, 0.015f, 0.52f, 4),
                        bRoot,
                        new Vector3(Mathf.Cos(a) * 1.05f, 2.02f, Mathf.Sin(a) * 1.05f),
                        new Vector3(Mathf.Sin(a) * 18f, 0f, -Mathf.Cos(a) * 18f),
                        Vector3.one,
                        MaterialPalette.AgedIron);
                }

                // Glowing ember coal mound
                ProceduralMeshFactory.CreatePart("GlowingCoals", PrimitiveType.Sphere, bRoot, new Vector3(0f, 1.82f, 0f), Vector3.zero, new Vector3(1.52f, 0.42f, 1.52f), MaterialPalette.BrimstoneOrangeGlow, false);

                // Stylized multi-tongue animated flame cluster
                Transform flameRoot = CreateGroup("FlameRoot", bRoot);
                flameRoot.localPosition = new Vector3(0f, 1.92f, 0f);
                _brazierFlameRoots.Add(flameRoot);

                ProceduralMeshFactory.CreateMeshPart("CenterFlame", ProceduralMeshFactory.GetConeMesh(0.42f, 0.02f, 1.38f, 6), flameRoot, new Vector3(0f, 0.65f, 0f), Vector3.zero, Vector3.one, MaterialPalette.HolyGoldGlow, false);
                ProceduralMeshFactory.CreateMeshPart("SideFlameA", ProceduralMeshFactory.GetConeMesh(0.28f, 0.02f, 0.96f, 5), flameRoot, new Vector3(0.24f, 0.44f, 0.14f), new Vector3(10f, 0f, -14f), Vector3.one, MaterialPalette.BrimstoneOrangeGlow, false);
                ProceduralMeshFactory.CreateMeshPart("SideFlameB", ProceduralMeshFactory.GetConeMesh(0.26f, 0.02f, 0.90f, 5), flameRoot, new Vector3(-0.22f, 0.40f, -0.16f), new Vector3(-12f, 0f, 12f), Vector3.one, MaterialPalette.BloodGlow, false);

                // Warm flickering PointLight
                GameObject lightObj = new GameObject("BrazierLight_" + i);
                lightObj.transform.SetParent(bRoot, false);
                lightObj.transform.localPosition = new Vector3(0f, 3.15f, 0f);
                Light pt = lightObj.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = NormalBrazierColor;
                pt.range = 17.5f;
                pt.intensity = 2.75f;
                pt.shadows = LightShadows.None;
                _brazierLights.Add(pt);

                // Rising flame & spark ParticleSystem
                ParticleSystem firePs = CreateBrazierParticleSystem(bRoot, new Vector3(0f, 2.0f, 0f));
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

            // Radial stone tracery spokes & glowing crimson stained-glass shards
            for (int s = 0; s < 8; s++)
            {
                float angleDeg = s * 45f;
                ProceduralMeshFactory.CreatePart("RoseSpoke_" + s, PrimitiveType.Cube, roseRoot, Vector3.zero, new Vector3(0f, 0f, angleDeg), new Vector3(0.22f, 4.3f, 0.35f), MaterialPalette.ObsidianStone);

                // Leave 2 sectors broken/empty for ruined aesthetic
                if (s != 1 && s != 5)
                {
                    float rad = (angleDeg + 22.5f) * Mathf.Deg2Rad;
                    Vector3 shardPos = new Vector3(Mathf.Cos(rad) * 1.42f, Mathf.Sin(rad) * 1.42f, 0.1f);
                    ProceduralMeshFactory.CreatePart("StainedShard_" + s, PrimitiveType.Cube, roseRoot, shardPos, new Vector3(0f, 0f, angleDeg + 22.5f), new Vector3(0.88f, 0.56f, 0.12f), MaterialPalette.StainedGlassCrimson, false);
                }
            }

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
                // Stone gate piers at center gateway (±3.8) and outer corners (±28)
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
            _moonLight.intensity = 0.95f;
            _moonLight.shadows = LightShadows.Soft;
            _moonLight.shadowStrength = 0.72f;
            _moonLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = NormalFogColor;
            RenderSettings.fogDensity = 0.015f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = NormalAmbientColor;
        }

        private void BuildAmbientAshParticles()
        {
            GameObject psObj = new GameObject("AmbientAshenEmbers");
            psObj.transform.SetParent(_arenaRoot, false);
            psObj.transform.localPosition = new Vector3(0f, 3.5f, 0f);

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.useUnscaledTime = true; // Continues drifting atmospheric embers on Title screen
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 8.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.85f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.55f, 0.52f, 0.65f, 0.55f),
                new Color(0.95f, 0.45f, 0.20f, 0.65f));

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 28f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(50f, 8f, 50f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            vel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.85f, 0.25f),
                    new GradientAlphaKey(0.75f, 0.75f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = MaterialPalette.ParticleAdditive;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            _ambientAshSystem = ps;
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
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.62f);
            main.maxParticles = 32;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(MaterialPalette.HolyGoldColor, MaterialPalette.BrimstoneOrangeColor);

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 20f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 16f;
            shape.radius = 0.55f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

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
                    new GradientAlphaKey(0.0f, 0f),
                    new GradientAlphaKey(0.95f, 0.15f),
                    new GradientAlphaKey(0.0f, 1f)
                });
            col.color = grad;

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 0.85f);
            curve.AddKey(0.35f, 1.1f);
            curve.AddKey(1f, 0.15f);
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = MaterialPalette.ParticleAdditive;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            return ps;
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
