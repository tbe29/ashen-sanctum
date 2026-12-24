using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    /// <summary>
    /// Pooled and procedural Gothic VFX system handling all VfxType bursts,
    /// Boss slam telegraphs, Cathedral Lightning bolts, and Level-Up Ascension pillars.
    /// </summary>
    public class VFXManager : MonoBehaviour
    {
        public static VFXManager Instance { get; private set; }

        private const int ParticlePoolSize = 28;

        private Transform _vfxContainer;
        private Transform _poolContainer;
        private readonly List<ParticleSystem> _burstPool = new List<ParticleSystem>(ParticlePoolSize);
        private int _poolCursor;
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
                    SpawnBurstParticles(
                        position,
                        10,
                        new Color(1.0f, 0.85f, 0.55f, 1f),
                        MaterialPalette.BloodGlowColor,
                        0.16f,
                        0.28f,
                        2.8f * s,
                        6.8f * s,
                        0.12f * s,
                        0.26f * s,
                        0.35f,
                        false);
                    break;
                case VfxType.EnemyDeathBurst:
                    SpawnEnemyDeathBurstVfx(position, s);
                    break;
                case VfxType.LightningStrike:
                    SpawnGroundShockwaveRing(position, 0.35f * s, 2.4f * s, 0.30f, MaterialPalette.HolyGoldColor, false);
                    SpawnBurstParticles(
                        position + Vector3.up * 0.25f,
                        18,
                        MaterialPalette.HolyGoldColor,
                        MaterialPalette.BloodGlowColor,
                        0.22f,
                        0.42f,
                        3.5f * s,
                        9.0f * s,
                        0.15f * s,
                        0.36f * s,
                        0.5f,
                        false);
                    break;
                case VfxType.LevelUpPillar:
                    SpawnLevelUpPillarVfx(position, s);
                    break;
                case VfxType.DashTrail:
                    SpawnDashTrailVfx(position, rotation, s);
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
            }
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

            // Outer sharp perimeter warning ring (fixed at target radius)
            Material outerMat = MaterialPalette.CreateTransparentSolidMaterial(
                new Color(color.r, color.g, color.b, 0.92f),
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

            // Inner expanding fill disc (scales from 0.15x to 1.0x over duration)
            Material fillMat = MaterialPalette.CreateTransparentTexturedMaterial(
                new Color(color.r, color.g, color.b, 0.50f),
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

            // Inner expanding crisp leading-edge ring
            Material innerEdgeMat = MaterialPalette.CreateTransparentSolidMaterial(
                new Color(1f, 0.62f, 0.48f, 0.85f),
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

        public void SpawnLightningBolt(Vector3 skyOrigin, Vector3 groundTarget, float aoeRadius)
        {
            MaterialPalette.Initialize();
            EnsureContainers();

            float safeAoe = Mathf.Max(1.0f, aoeRadius);
            const float boltDuration = 0.32f;

            GameObject root = new GameObject("CathedralLightningBolt");
            root.transform.SetParent(_vfxContainer, false);
            root.transform.position = groundTarget;

            // Build 9-vertex jagged lightning path from skyOrigin to groundTarget
            const int vertexCount = 9;
            Vector3[] points = new Vector3[vertexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                float t = i / (float)(vertexCount - 1);
                Vector3 p = Vector3.Lerp(skyOrigin, groundTarget, t);
                if (i > 0 && i < vertexCount - 1)
                {
                    float amp = Mathf.Sin(t * Mathf.PI) * 0.72f;
                    p.x += Random.Range(-amp, amp);
                    p.z += Random.Range(-amp, amp);
                }
                points[i] = p;
            }

            // Inner blazing Holy Gold / White core LineRenderer
            Material coreMat = MaterialPalette.CreateTransparentSolidMaterial(
                new Color(1.0f, 0.95f, 0.72f, 1.0f),
                true);
            LineRenderer coreLine = CreateBoltLine(root.transform, "BoltCoreLine", points, 0.28f, 0.11f, coreMat);

            // Outer Crimson-Gold aura LineRenderer
            Material auraMat = MaterialPalette.CreateTransparentSolidMaterial(
                new Color(0.95f, 0.25f, 0.22f, 0.85f),
                true);
            LineRenderer auraLine = CreateBoltLine(root.transform, "BoltAuraLine", points, 0.72f, 0.26f, auraMat);

            // Brief golden flash PointLight at impact
            GameObject lightGo = new GameObject("BoltFlashLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            Light flashLight = lightGo.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = MaterialPalette.HolyGoldColor;
            flashLight.range = safeAoe * 3.2f;
            flashLight.intensity = 5.5f;
            flashLight.shadows = LightShadows.None;

            LightningBoltRunner runner = root.AddComponent<LightningBoltRunner>();
            runner.Init(coreLine, auraLine, coreMat, auraMat, flashLight, boltDuration);

            // Expanding ground shockwave ring + burst sparks
            SpawnGroundShockwaveRing(groundTarget, 0.25f, safeAoe, 0.32f, MaterialPalette.HolyGoldColor, false);
            SpawnGroundShockwaveRing(groundTarget, 0.15f, safeAoe * 0.75f, 0.26f, MaterialPalette.BloodGlowColor, false);

            SpawnBurstParticles(
                groundTarget + Vector3.up * 0.25f,
                22,
                MaterialPalette.HolyGoldColor,
                MaterialPalette.BloodGlowColor,
                0.20f,
                0.42f,
                3.5f,
                10.5f,
                0.16f,
                0.38f,
                0.45f,
                false);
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
        }

        // =====================================================================
        // SPECIFIC GOTHIC VFX COMPOSITIONS
        // =====================================================================

        private static Vector3 ResolveMidHeight(Vector3 position, float defaultHeight)
        {
            return position.y > 0.25f
                ? position
                : new Vector3(position.x, position.y + defaultHeight, position.z);
        }

        private void SpawnBloodSlashVfx(Vector3 position, Quaternion rotation, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.95f);

            GameObject slashGo = new GameObject("BloodSlashArc");
            slashGo.transform.SetParent(_vfxContainer, false);
            slashGo.transform.position = center;
            slashGo.transform.rotation = rotation;

            Material mat = MaterialPalette.CreateTransparentSolidMaterial(
                new Color(1.0f, 0.18f, 0.30f, 0.92f),
                true);
            mat.renderQueue = 3008;

            ProceduralMeshFactory.CreateMeshPart(
                "SlashMesh",
                ProceduralMeshFactory.CreateCrescentBladeMesh(1.35f, 0.78f, 162f, 0.05f, 14),
                slashGo.transform,
                Vector3.zero,
                Vector3.zero,
                Vector3.one,
                mat,
                false);

            TransientScaleFadeRunner runner = slashGo.AddComponent<TransientScaleFadeRunner>();
            runner.Init(
                mat,
                new Color(1.0f, 0.18f, 0.30f, 0.92f),
                Vector3.one * (0.70f * scale),
                Vector3.one * (1.45f * scale),
                0.18f,
                320f,
                false);

            SpawnBurstParticles(
                center,
                10,
                MaterialPalette.BloodGlowColor,
                new Color(1.0f, 0.70f, 0.72f, 1f),
                0.15f,
                0.28f,
                3.0f * scale,
                6.5f * scale,
                0.12f * scale,
                0.25f * scale,
                0.35f,
                false);
        }

        private void SpawnEnemyDeathBurstVfx(Vector3 position, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.75f);

            SpawnGroundShockwaveRing(position, 0.25f * scale, 1.35f * scale, 0.36f, MaterialPalette.BloodGlowColor, false);

            SpawnBurstParticles(
                center,
                20,
                MaterialPalette.BloodGlowColor,
                MaterialPalette.SoulCyanColor,
                0.28f,
                0.56f,
                2.2f * scale,
                6.4f * scale,
                0.16f * scale,
                0.38f * scale,
                0.45f,
                false);
        }

        private void SpawnLevelUpPillarVfx(Vector3 position, float scale)
        {
            GameObject root = new GameObject("LevelUpAscensionPillar");
            root.transform.SetParent(_vfxContainer, false);
            root.transform.position = new Vector3(position.x, 0.05f, position.z);

            // Tall luminous vertical Holy Gold & Soul Cyan cathedral beam (updates in unscaled time!)
            Material pillarMat = MaterialPalette.CreateTransparentTexturedMaterial(
                new Color(1.0f, 0.85f, 0.42f, 0.85f),
                MaterialPalette.GetRadialGlowTexture(),
                true);
            pillarMat.renderQueue = 3009;

            ProceduralMeshFactory.CreatePart(
                "LightColumnOuter",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0f, 7.0f, 0f),
                Vector3.zero,
                new Vector3(1.65f, 7.0f, 1.65f),
                pillarMat,
                false);

            Material innerMat = MaterialPalette.CreateTransparentSolidMaterial(
                new Color(0.35f, 0.96f, 1.0f, 0.75f),
                true);
            innerMat.renderQueue = 3010;

            ProceduralMeshFactory.CreatePart(
                "LightColumnCore",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0f, 7.0f, 0f),
                Vector3.zero,
                new Vector3(0.62f, 7.2f, 0.62f),
                innerMat,
                false);

            TransientDualFadeRunner dual = root.AddComponent<TransientDualFadeRunner>();
            dual.Init(
                pillarMat,
                new Color(1.0f, 0.85f, 0.42f, 0.85f),
                innerMat,
                new Color(0.35f, 0.96f, 1.0f, 0.75f),
                new Vector3(0.75f * scale, 1.0f, 0.75f * scale),
                new Vector3(1.85f * scale, 1.25f, 1.85f * scale),
                1.05f,
                true);

            // Twin expanding ascension ground rings (unscaled time so visible behind LevelUp UI)
            SpawnGroundShockwaveRing(position, 0.4f * scale, 4.4f * scale, 0.85f, MaterialPalette.HolyGoldColor, true);
            SpawnGroundShockwaveRing(position, 0.3f * scale, 3.2f * scale, 0.70f, MaterialPalette.SoulCyanColor, true);

            // Dedicated unscaled ascending golden & cyan particles so pooled gameplay bursts stay clean
            GameObject psObj = new GameObject("AscensionMotes");
            psObj.transform.SetParent(root.transform, false);
            psObj.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            psObj.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.duration = 1.05f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.00f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.2f, 9.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.44f);
            main.startColor = new ParticleSystem.MinMaxGradient(MaterialPalette.HolyGoldColor, MaterialPalette.SoulCyanColor);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule em = ps.emission;
            em.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 26f;
            shape.radius = 0.95f * scale;
            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = MaterialPalette.ParticleAdditive;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            ps.Emit(32);
        }

        private void SpawnDashTrailVfx(Vector3 position, Quaternion rotation, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.85f);

            GameObject ghost = new GameObject("ShadowDashEcho");
            ghost.transform.SetParent(_vfxContainer, false);
            ghost.transform.position = center;
            ghost.transform.rotation = rotation;

            Material mat = MaterialPalette.CreateTransparentSolidMaterial(
                new Color(0.38f, 0.75f, 0.95f, 0.62f),
                true);
            mat.renderQueue = 3006;

            ProceduralMeshFactory.CreatePart(
                "EchoSilhouette",
                PrimitiveType.Capsule,
                ghost.transform,
                Vector3.zero,
                new Vector3(18f, 0f, 0f),
                new Vector3(0.62f, 0.82f, 0.45f),
                mat,
                false);

            TransientScaleFadeRunner runner = ghost.AddComponent<TransientScaleFadeRunner>();
            runner.Init(
                mat,
                new Color(0.38f, 0.75f, 0.95f, 0.62f),
                Vector3.one * scale,
                new Vector3(0.5f * scale, 1.15f * scale, 1.35f * scale),
                0.28f,
                0f,
                false);

            SpawnBurstParticles(
                center,
                10,
                MaterialPalette.SoulCyanColor,
                MaterialPalette.AbyssVioletColor,
                0.22f,
                0.38f,
                0.8f,
                2.8f,
                0.18f * scale,
                0.36f * scale,
                0.35f,
                false);
        }

        private void SpawnBossSlamExplosionVfx(Vector3 position, float scale)
        {
            // Scale represents explosion radius (e.g. 4.6m)
            float radius = Mathf.Max(1.8f, scale);

            // Expanding volcanic crimson-orange dome
            GameObject dome = new GameObject("BossSlamDome");
            dome.transform.SetParent(_vfxContainer, false);
            dome.transform.position = new Vector3(position.x, 0.1f, position.z);

            Material domeMat = MaterialPalette.CreateTransparentTexturedMaterial(
                new Color(1.0f, 0.22f, 0.16f, 0.88f),
                MaterialPalette.GetRadialGlowTexture(),
                true);
            domeMat.renderQueue = 3008;

            ProceduralMeshFactory.CreatePart(
                "SlamSphere",
                PrimitiveType.Sphere,
                dome.transform,
                Vector3.zero,
                Vector3.zero,
                new Vector3(1f, 0.55f, 1f),
                domeMat,
                false);

            TransientScaleFadeRunner runner = dome.AddComponent<TransientScaleFadeRunner>();
            runner.Init(
                domeMat,
                new Color(1.0f, 0.22f, 0.16f, 0.88f),
                Vector3.one * (radius * 0.35f),
                Vector3.one * (radius * 2.05f),
                0.52f,
                0f,
                false);

            // Twin ground shockwave rings
            SpawnGroundShockwaveRing(position, 0.45f, radius * 1.12f, 0.55f, MaterialPalette.BloodGlowColor, false);
            SpawnGroundShockwaveRing(position, 0.30f, radius * 0.85f, 0.42f, MaterialPalette.BrimstoneOrangeColor, false);

            // Dramatic crimson flash light
            GameObject lightGo = new GameObject("BossSlamLight");
            lightGo.transform.SetParent(_vfxContainer, false);
            lightGo.transform.position = position + Vector3.up * 2.0f;
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = MaterialPalette.BloodGlowColor;
            l.range = radius * 3.5f;
            l.intensity = 6.5f;
            l.shadows = LightShadows.None;
            TransientLightFadeRunner lightRunner = lightGo.AddComponent<TransientLightFadeRunner>();
            lightRunner.Init(l, 0.50f);

            // Violent crimson & brimstone debris sparks
            SpawnBurstParticles(
                position + Vector3.up * 0.35f,
                42,
                MaterialPalette.BloodGlowColor,
                MaterialPalette.BrimstoneOrangeColor,
                0.35f,
                0.72f,
                4.5f,
                13.5f,
                0.24f,
                0.62f,
                radius * 0.55f,
                false,
                true);
        }

        private void SpawnHealBurstVfx(Vector3 position, float scale)
        {
            Vector3 center = ResolveMidHeight(position, 0.50f);

            SpawnGroundShockwaveRing(position, 0.3f * scale, 1.8f * scale, 0.48f, MaterialPalette.HealGreenColor, false);

            SpawnBurstParticles(
                center,
                18,
                MaterialPalette.HealGreenColor,
                new Color(0.85f, 1.0f, 0.88f, 1f),
                0.35f,
                0.65f,
                1.8f,
                4.6f,
                0.16f * scale,
                0.34f * scale,
                0.65f * scale,
                false,
                true);
        }

        private void SpawnGroundShockwaveRing(Vector3 position, float startRadius, float endRadius, float duration, Color color, bool unscaledTime)
        {
            GameObject ringGo = new GameObject("ShockwaveRing");
            ringGo.transform.SetParent(_vfxContainer, false);
            ringGo.transform.position = new Vector3(position.x, 0.06f, position.z);

            Material mat = MaterialPalette.CreateTransparentSolidMaterial(color, true);
            mat.renderQueue = 3007;

            ProceduralMeshFactory.CreateMeshPart(
                "RingGeo",
                ProceduralMeshFactory.CreateRingMesh(0.76f, 1.0f, 32),
                ringGo.transform,
                Vector3.zero,
                Vector3.zero,
                Vector3.one,
                mat,
                false);

            TransientScaleFadeRunner runner = ringGo.AddComponent<TransientScaleFadeRunner>();
            runner.Init(
                mat,
                color,
                new Vector3(startRadius, 1f, startRadius),
                new Vector3(endRadius, 1f, endRadius),
                duration,
                0f,
                unscaledTime);
        }

        // =====================================================================
        // POOLED PARTICLE BURST ENGINE (ZERO GC SPIKES)
        // =====================================================================

        private void EnsureContainers()
        {
            if (_containersReady && _vfxContainer != null && _poolContainer != null)
            {
                return;
            }

            MaterialPalette.Initialize();

            if (_vfxContainer == null)
            {
                GameObject vfxObj = new GameObject("VfxContainer");
                vfxObj.transform.SetParent(transform, false);
                _vfxContainer = vfxObj.transform;
            }

            if (_poolContainer == null)
            {
                GameObject poolObj = new GameObject("VfxParticlePool");
                poolObj.transform.SetParent(transform, false);
                _poolContainer = poolObj.transform;
            }

            _burstPool.Clear();
            for (int i = 0; i < ParticlePoolSize; i++)
            {
                _burstPool.Add(CreatePooledBurstEmitter(i));
            }

            _poolCursor = 0;
            _containersReady = true;
        }

        private ParticleSystem CreatePooledBurstEmitter(int index)
        {
            GameObject go = new GameObject("PooledBurst_" + index);
            go.transform.SetParent(_poolContainer, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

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
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            ParticleSystem.SizeOverLifetimeModule sizeMod = ps.sizeOverLifetime;
            sizeMod.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve();
            sizeCurve.AddKey(0f, 1.0f);
            sizeCurve.AddKey(0.6f, 0.72f);
            sizeCurve.AddKey(1f, 0.05f);
            sizeMod.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = MaterialPalette.ParticleAdditive;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            return ps;
        }

        private void SpawnBurstParticles(
            Vector3 position,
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
            bool unscaledTime,
            bool upwardCone = false)
        {
            if (_burstPool.Count == 0) return;

            ParticleSystem ps = _burstPool[_poolCursor];
            _poolCursor = (_poolCursor + 1) % _burstPool.Count;
            if (ps == null) return;

            ps.transform.position = position;
            ps.transform.rotation = upwardCone ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;

            ParticleSystem.MainModule main = ps.main;
            main.useUnscaledTime = unscaledTime;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.gravityModifier = upwardCone ? -0.15f : 0.45f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = upwardCone ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(0.05f, shapeRadius);
            if (upwardCone)
            {
                shape.angle = 32f;
            }

            ps.Emit(count);
        }

        private LineRenderer CreateBoltLine(Transform parent, string name, Vector3[] points, float startWidth, float endWidth, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = points.Length;
            lr.SetPositions(points);
            lr.startWidth = startWidth;
            lr.endWidth = endWidth;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 2;
            lr.sharedMaterial = mat;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        // =====================================================================
        // SELF-CLEANING TRANSIENT VFX RUNNERS (DESTROY DYNAMIC MATERIALS)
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

                // Smoothly grow inner fill & inner leading ring from 0.15x to 1.0x
                float progressScale = Mathf.Lerp(0.15f, 1.0f, t);
                if (_fillDisc != null)
                {
                    float d = _radius * 2f * progressScale;
                    _fillDisc.localScale = new Vector3(d, d, 1f);
                    _fillDisc.Rotate(0f, 0f, 36f * dt, Space.Self);
                }

                if (_innerEdge != null)
                {
                    float r = _radius * progressScale;
                    _innerEdge.localScale = new Vector3(r, 1f, r);
                }

                // Rapid warning pulse near climax (final 20%)
                float pulse = (t > 0.78f) ? (0.75f + 0.25f * Mathf.Sin(t * 75f)) : (0.85f + 0.15f * Mathf.Sin(t * 18f));
                Color outerC = new Color(_color.r, _color.g, _color.b, 0.92f * pulse);
                Color fillC = new Color(_color.r, _color.g, _color.b, Mathf.Lerp(0.32f, 0.76f, t) * pulse);
                Color edgeC = Color.Lerp(_color, Color.white, t * 0.65f);
                edgeC.a = 0.90f;

                MaterialPalette.SetTransparentMaterialColor(_outerMat, outerC, true);
                MaterialPalette.SetTransparentMaterialColor(_fillMat, fillC, true);
                MaterialPalette.SetTransparentMaterialColor(_innerEdgeMat, edgeC, true);

                if (_outerRing != null)
                {
                    _outerRing.Rotate(0f, -20f * dt, 0f, Space.Self);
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

        private class LightningBoltRunner : MonoBehaviour
        {
            private LineRenderer _core;
            private LineRenderer _aura;
            private Material _coreMat;
            private Material _auraMat;
            private Light _flashLight;
            private float _duration;
            private float _elapsed;
            private float _coreStartW;
            private float _coreEndW;
            private float _auraStartW;
            private float _auraEndW;
            private float _initialLightIntensity;

            public void Init(LineRenderer core, LineRenderer aura, Material coreMat, Material auraMat, Light flashLight, float duration)
            {
                _core = core;
                _aura = aura;
                _coreMat = coreMat;
                _auraMat = auraMat;
                _flashLight = flashLight;
                _duration = duration;
                _coreStartW = core.startWidth;
                _coreEndW = core.endWidth;
                _auraStartW = aura.startWidth;
                _auraEndW = aura.endWidth;
                _initialLightIntensity = flashLight != null ? flashLight.intensity : 0f;
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                if (dt <= 0f) return;

                _elapsed += dt;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float inv = 1f - t;
                float fade = inv * inv;

                if (_core != null)
                {
                    _core.startWidth = _coreStartW * inv;
                    _core.endWidth = _coreEndW * inv;
                }
                if (_aura != null)
                {
                    _aura.startWidth = _auraStartW * inv;
                    _aura.endWidth = _auraEndW * inv;
                }

                MaterialPalette.SetTransparentMaterialColor(_coreMat, new Color(1.0f, 0.95f, 0.72f, fade), true);
                MaterialPalette.SetTransparentMaterialColor(_auraMat, new Color(0.95f, 0.25f, 0.22f, fade * 0.85f), true);

                if (_flashLight != null)
                {
                    _flashLight.intensity = _initialLightIntensity * fade;
                }

                if (_elapsed >= _duration)
                {
                    Destroy(gameObject);
                }
            }

            private void OnDestroy()
            {
                if (_coreMat != null) Destroy(_coreMat);
                if (_auraMat != null) Destroy(_auraMat);
            }
        }

        private class TransientScaleFadeRunner : MonoBehaviour
        {
            private Material _mat;
            private Color _baseColor;
            private Vector3 _startScale;
            private Vector3 _endScale;
            private float _duration;
            private float _spinSpeed;
            private bool _unscaled;
            private float _elapsed;

            public void Init(Material mat, Color baseColor, Vector3 startScale, Vector3 endScale, float duration, float spinSpeed, bool unscaled)
            {
                _mat = mat;
                _baseColor = baseColor;
                _startScale = startScale;
                _endScale = endScale;
                _duration = Mathf.Max(0.05f, duration);
                _spinSpeed = spinSpeed;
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
                if (Mathf.Abs(_spinSpeed) > 0.01f)
                {
                    transform.Rotate(0f, _spinSpeed * dt, 0f, Space.Self);
                }

                Color c = _baseColor;
                c.a = _baseColor.a * (1f - t * t);
                MaterialPalette.SetTransparentMaterialColor(_mat, c, true);

                if (_elapsed >= _duration)
                {
                    Destroy(gameObject);
                }
            }

            private void OnDestroy()
            {
                if (_mat != null) Destroy(_mat);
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
                transform.Rotate(0f, 65f * dt, 0f, Space.Self);

                float alpha = (t < 0.15f) ? (t / 0.15f) : (1f - ((t - 0.15f) / 0.85f));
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

        private class TransientLightFadeRunner : MonoBehaviour
        {
            private Light _light;
            private float _duration;
            private float _elapsed;
            private float _baseIntensity;

            public void Init(Light light, float duration)
            {
                _light = light;
                _duration = Mathf.Max(0.05f, duration);
                _baseIntensity = light != null ? light.intensity : 0f;
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                if (dt <= 0f) return;

                _elapsed += dt;
                float t = Mathf.Clamp01(_elapsed / _duration);
                if (_light != null)
                {
                    _light.intensity = _baseIntensity * (1f - t) * (1f - t);
                }

                if (_elapsed >= _duration)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
