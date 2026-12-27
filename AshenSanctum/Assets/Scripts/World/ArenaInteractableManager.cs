using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    /// <summary>
    /// Manages the Megabonk-style world interactable loop across the 110m x 110m arena:
    /// Charge Shrines, Shrines of Succ, Challenge Shrines, Greed Shrines, Treasure Chests,
    /// and Stage Boss Ascension Portals. Zero Colliders — pure planar XZ checks.
    /// </summary>
    public class ArenaInteractableManager : MonoBehaviour
    {
        public static ArenaInteractableManager Instance { get; private set; }

        private const float MinCenterDist = 12f;
        private const float PreferredSpacing = 14f;
        private const float FallbackSpacing = 9.5f;
        private const float WallPadding = 5.5f;

        private const float ChargeShrineRadius = 3.8f;
        private const float ChargeShrineDuration = 4.5f;
        private const float ChargeDecayPerSec = 0.45f;

        private const float InstantShrineRadius = 2.6f;
        private const float ChestTriggerRadius = 2.2f;

        private const float PortalTriggerRadius = 2.8f;
        private const float PortalHoldDuration = 1.2f;
        private const float PortalDecayPerSec = 0.85f;

        private enum InteractableKind
        {
            Shrine,
            TreasureChest,
            StagePortal
        }

        private class InteractableEntry
        {
            public InteractableKind Kind;
            public ShrineType ShrineType;
            public GameObject Root;
            public GameObject VisualGo;
            public Transform OuterRingTransform;
            public Transform FillRingTransform;
            public Material OuterRingMat;
            public Material FillRingMat;
            public Vector3 Position;
            public float TriggerRadius;
            public float RequiredHoldTime;
            public float Progress;
            public bool Consumed;
            public bool ChallengeActive;
            public int NextStageNumber;
            public bool OffersEndless;
            public Color AccentColor;
            public float PulseSeed;
        }

        private Transform _container;
        private readonly List<InteractableEntry> _entries = new List<InteractableEntry>(24);
        private int _stageGeneration;
        private bool _showingProgress;
        private bool _initialized;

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
            ClearAll();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Initialize()
        {
            if (_initialized && _container != null)
            {
                return;
            }

            if (_container == null)
            {
                GameObject containerGo = new GameObject("ArenaInteractables");
                containerGo.transform.SetParent(transform, false);
                _container = containerGo.transform;
            }

            _initialized = true;
        }

        public void SetupForStage(int stageNumber, bool isEndless)
        {
            Initialize();
            ClearAll();

            List<Vector3> occupied = new List<Vector3>(16);

            // 1. Four Charge Shrines placed across the four quadrants for natural map exploration
            for (int q = 0; q < 4; q++)
            {
                float minAngle = q * (Mathf.PI * 0.5f) + 0.18f;
                float maxAngle = (q + 1) * (Mathf.PI * 0.5f) - 0.18f;
                Vector3 pos = FindDistributedPosition(occupied, 16f, 42f, minAngle, maxAngle, 2.2f);
                occupied.Add(pos);
                CreateShrineEntry(ShrineType.Charge, pos);
            }

            // 2. Two Shrines of Succ (global soul vacuum) on opposite sides of the courtyard
            float succBaseAngle = Random.Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < 2; i++)
            {
                float angleCenter = succBaseAngle + i * Mathf.PI;
                Vector3 pos = FindDistributedPosition(occupied, 18f, 44f, angleCenter - 0.55f, angleCenter + 0.55f, 1.8f);
                occupied.Add(pos);
                CreateShrineEntry(ShrineType.Succ, pos);
            }

            // 3. Two Challenge Shrines (spawn gilded 3-elite squad -> guaranteed Treasure Chest)
            float chalBaseAngle = succBaseAngle + Mathf.PI * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                float angleCenter = chalBaseAngle + i * Mathf.PI;
                Vector3 pos = FindDistributedPosition(occupied, 18f, 44f, angleCenter - 0.55f, angleCenter + 0.55f, 1.8f);
                occupied.Add(pos);
                CreateShrineEntry(ShrineType.Challenge, pos);
            }

            // 4. Two Greed Shrines (+12% difficulty, +25% Silver, +15% EXP)
            for (int i = 0; i < 2; i++)
            {
                Vector3 pos = FindDistributedPosition(occupied, 16f, 44f, 0f, Mathf.PI * 2f, 1.8f);
                occupied.Add(pos);
                CreateShrineEntry(ShrineType.Greed, pos);
            }

            // 5. Two Wild Treasure Chests (Rare Core relics!)
            for (int i = 0; i < 2; i++)
            {
                Vector3 pos = FindDistributedPosition(occupied, 20f, 45f, 0f, Mathf.PI * 2f, 1.6f);
                occupied.Add(pos);
                CreateChestEntry(pos, false);
            }
        }

        public void SpawnTreasureChest(Vector3 worldPos)
        {
            Initialize();
            Vector3 safePos = SanitizeSpawnPosition(worldPos, 1.35f);
            CreateChestEntry(safePos, true);
        }

        public void SpawnStagePortal(Vector3 worldPos, int nextStageNumber, bool offersEndless)
        {
            Initialize();
            Vector3 safePos = SanitizeSpawnPosition(worldPos, 2.0f);

            // Ensure only one active Stage Portal exists at a time
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].Kind == InteractableKind.StagePortal)
                {
                    DestroyEntryVisuals(_entries[i]);
                    _entries.RemoveAt(i);
                }
            }

            GameObject root = new GameObject("StagePortal_Stage" + nextStageNumber);
            if (_container != null)
            {
                root.transform.SetParent(_container, false);
            }
            root.transform.position = safePos;

            GameObject visual = ProceduralMeshFactory.CreateStagePortalVisual(root.transform);

            Color accent = MaterialPalette.PortalVioletColor;
            Material outerMat;
            Transform outerRing = CreateZoneRing(
                "PortalOuterRing",
                root.transform,
                PortalTriggerRadius - 0.16f,
                PortalTriggerRadius,
                accent,
                0.78f,
                out outerMat
            );

            Material fillMat;
            Transform fillRing = CreateZoneRing(
                "PortalProgressRing",
                root.transform,
                0.28f,
                PortalTriggerRadius - 0.14f,
                Color.Lerp(accent, Color.white, 0.35f),
                0.42f,
                out fillMat
            );
            if (fillRing != null)
            {
                fillRing.localScale = new Vector3(0.02f, 1f, 0.02f);
            }

            InteractableEntry entry = new InteractableEntry
            {
                Kind = InteractableKind.StagePortal,
                Root = root,
                VisualGo = visual,
                OuterRingTransform = outerRing,
                FillRingTransform = fillRing,
                OuterRingMat = outerMat,
                FillRingMat = fillMat,
                Position = safePos,
                TriggerRadius = PortalTriggerRadius,
                RequiredHoldTime = PortalHoldDuration,
                Progress = 0f,
                Consumed = false,
                ChallengeActive = false,
                NextStageNumber = nextStageNumber,
                OffersEndless = offersEndless,
                AccentColor = accent,
                PulseSeed = Random.Range(0f, 6.283f)
            };

            _entries.Add(entry);

            GameEvents.RaiseSpawnVfx(VfxType.PortalVortex, safePos + Vector3.up * 1.1f, Quaternion.identity, 1.55f);
            GameEvents.RaisePlaySfx(SfxType.PortalOpen, 1.2f);
            GameEvents.RaiseArenaLightningFlash(0.85f, MaterialPalette.PortalVioletColor);
            GameEvents.RaiseStagePortalReady(safePos, nextStageNumber, offersEndless);
        }

        public void ClearAll()
        {
            _stageGeneration++;

            for (int i = 0; i < _entries.Count; i++)
            {
                DestroyEntryVisuals(_entries[i]);
            }
            _entries.Clear();

            ClearProgressUI();
        }

        /// <summary>
        /// Priority beacon for the HUD 2.5D off-screen edge compass pointer:
        /// Stage Portal > Unopened Treasure Chest > Active Challenge Shrine > Nearest Charge Shrine.
        /// </summary>
        public bool TryGetPriorityBeacon(out Vector3 worldPos, out string label, out Color color)
        {
            Vector3 refPos = PlayerController.Instance != null
                ? PlayerController.Instance.transform.position
                : Vector3.zero;

            // Priority 1: Active Stage Boss Portal
            for (int i = 0; i < _entries.Count; i++)
            {
                InteractableEntry e = _entries[i];
                if (!e.Consumed && e.Kind == InteractableKind.StagePortal)
                {
                    worldPos = e.Position;
                    label = e.OffersEndless
                        ? "ASCENSION PORTAL"
                        : ("STAGE " + e.NextStageNumber + " PORTAL");
                    color = MaterialPalette.PortalVioletColor;
                    return true;
                }
            }

            // Priority 2: Nearest Unopened Treasure Chest
            InteractableEntry bestChest = FindNearestByPredicate(refPos, InteractableKind.TreasureChest, ShrineType.Charge, false, false);
            if (bestChest != null)
            {
                worldPos = bestChest.Position;
                label = "TREASURE CHEST";
                color = MaterialPalette.HolyGoldColor;
                return true;
            }

            // Priority 3: Active Challenge Shrine (elite squad still alive)
            InteractableEntry activeChallenge = FindNearestByPredicate(refPos, InteractableKind.Shrine, ShrineType.Challenge, true, true);
            if (activeChallenge != null)
            {
                worldPos = activeChallenge.Position;
                label = "ELITE CHALLENGE";
                color = MaterialPalette.BrimstoneOrangeColor;
                return true;
            }

            // Priority 4: Nearest Unconsumed Charge Shrine
            InteractableEntry bestCharge = FindNearestByPredicate(refPos, InteractableKind.Shrine, ShrineType.Charge, true, false);
            if (bestCharge != null)
            {
                worldPos = bestCharge.Position;
                label = "CHARGE SHRINE";
                color = MaterialPalette.ShrineTealColor;
                return true;
            }

            worldPos = Vector3.zero;
            label = string.Empty;
            color = Color.white;
            return false;
        }

        private InteractableEntry FindNearestByPredicate(
            Vector3 refPos,
            InteractableKind kind,
            ShrineType shrineType,
            bool filterShrineType,
            bool requireActiveChallenge)
        {
            InteractableEntry nearest = null;
            float bestSqr = float.MaxValue;

            for (int i = 0; i < _entries.Count; i++)
            {
                InteractableEntry e = _entries[i];
                if (e.Kind != kind)
                {
                    continue;
                }

                if (filterShrineType && e.ShrineType != shrineType)
                {
                    continue;
                }

                if (requireActiveChallenge)
                {
                    if (!e.ChallengeActive)
                    {
                        continue;
                    }
                }
                else
                {
                    if (e.Consumed)
                    {
                        continue;
                    }
                }

                float dx = e.Position.x - refPos.x;
                float dz = e.Position.z - refPos.z;
                float sqr = dx * dx + dz * dz;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    nearest = e;
                }
            }

            return nearest;
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                if (_showingProgress)
                {
                    ClearProgressUI();
                }
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null || player.IsDead)
            {
                if (_showingProgress)
                {
                    ClearProgressUI();
                }
                return;
            }

            float dt = Time.deltaTime;
            float now = Time.time;
            Vector3 playerPos = player.transform.position;

            bool anyProgressReported = false;
            string progressLabel = string.Empty;
            float progressRatio = 0f;
            Color progressColor = Color.white;

            for (int i = 0; i < _entries.Count; i++)
            {
                InteractableEntry entry = _entries[i];
                if (entry == null)
                {
                    continue;
                }

                // Keep active Challenge Shrine's warning ring pulsing until its squad is defeated
                if (entry.ChallengeActive && entry.OuterRingTransform != null)
                {
                    entry.OuterRingTransform.Rotate(0f, 38f * dt, 0f, Space.Self);
                    float pulse = 1.0f + Mathf.Sin(now * 5.2f + entry.PulseSeed) * 0.06f;
                    entry.OuterRingTransform.localScale = new Vector3(pulse, 1f, pulse);
                }

                if (entry.Consumed)
                {
                    continue;
                }

                AnimateInteractableVisual(entry, dt, now);

                float dx = playerPos.x - entry.Position.x;
                float dz = playerPos.z - entry.Position.z;
                float distSqr = dx * dx + dz * dz;
                float triggerSqr = entry.TriggerRadius * entry.TriggerRadius;
                bool playerInside = distSqr <= triggerSqr;

                if (entry.RequiredHoldTime > 0f)
                {
                    if (playerInside)
                    {
                        entry.Progress = Mathf.Min(entry.RequiredHoldTime, entry.Progress + dt);
                        float ratio = Mathf.Clamp01(entry.Progress / entry.RequiredHoldTime);
                        UpdateFillRingVisual(entry, ratio);

                        anyProgressReported = true;
                        progressRatio = ratio;
                        progressColor = entry.AccentColor;
                        progressLabel = entry.Kind == InteractableKind.StagePortal
                            ? "ENTERING PORTAL..."
                            : "CHARGING SHRINE...";

                        if (entry.Progress >= entry.RequiredHoldTime)
                        {
                            ClearProgressUI();
                            TriggerInteractable(entry);
                            // Triggering a Charge Shrine or Portal changes game state or stage; stop iterating safely
                            return;
                        }
                    }
                    else if (entry.Progress > 0f)
                    {
                        float decayRate = entry.Kind == InteractableKind.StagePortal
                            ? PortalDecayPerSec
                            : ChargeDecayPerSec;
                        entry.Progress = Mathf.Max(0f, entry.Progress - dt * decayRate);
                        float ratio = Mathf.Clamp01(entry.Progress / entry.RequiredHoldTime);
                        UpdateFillRingVisual(entry, ratio);
                    }
                }
                else if (playerInside)
                {
                    bool pausesGame = TriggerInteractable(entry);
                    if (pausesGame)
                    {
                        ClearProgressUI();
                        return;
                    }
                }
            }

            if (anyProgressReported)
            {
                _showingProgress = true;
                GameEvents.RaiseInteractableProgress(progressLabel, progressRatio, progressColor);
            }
            else if (_showingProgress)
            {
                ClearProgressUI();
            }
        }

        private bool TriggerInteractable(InteractableEntry entry)
        {
            if (entry == null || entry.Consumed)
            {
                return false;
            }

            entry.Consumed = true;
            Vector3 pos = entry.Position;

            if (entry.Kind == InteractableKind.TreasureChest)
            {
                DeactivateEntryRoot(entry);

                GameEvents.RaiseSpawnVfx(VfxType.ChestBurst, pos + Vector3.up * 0.75f, Quaternion.identity, 1.35f);
                GameEvents.RaisePlaySfx(SfxType.ChestOpen, 1.15f);
                GameEvents.RaiseCameraShake(0.24f, 0.20f);

                RareCoreType rolledCore = UpgradeSystem.Instance != null
                    ? UpgradeSystem.Instance.RollRandomRareCore()
                    : RareCoreType.ExecutionersHeart;

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.EnterChestRewardState(rolledCore);
                }
                return true;
            }

            if (entry.Kind == InteractableKind.StagePortal)
            {
                DeactivateEntryRoot(entry);

                GameEvents.RaiseSpawnVfx(VfxType.PortalVortex, pos + Vector3.up * 1.1f, Quaternion.identity, 2.0f);
                GameEvents.RaisePlaySfx(SfxType.PortalOpen, 1.25f);
                GameEvents.RaiseCameraShake(0.32f, 0.25f);

                if (GameManager.Instance != null)
                {
                    if (entry.OffersEndless)
                    {
                        GameManager.Instance.EnterStageClearChoiceState();
                    }
                    else
                    {
                        GameManager.Instance.AdvanceToNextStage();
                    }
                }
                return true;
            }

            // Shrines
            switch (entry.ShrineType)
            {
                case ShrineType.Charge:
                    DeactivateEntryRoot(entry);

                    GameEvents.RaiseSpawnVfx(VfxType.ShrineActivate, pos + Vector3.up * 0.65f, Quaternion.identity, 1.4f);
                    GameEvents.RaisePlaySfx(SfxType.ShrineCharge, 1.15f);
                    GameEvents.RaiseArenaLightningFlash(0.60f, MaterialPalette.ShrineTealColor);
                    GameEvents.RaiseCameraShake(0.26f, 0.22f);

                    List<UpgradeOption> shrineOptions = UpgradeSystem.Instance != null
                        ? UpgradeSystem.Instance.RollShrineBuffOptions(3)
                        : new List<UpgradeOption>();

                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.EnterShrineChoiceState(ShrineType.Charge, shrineOptions);
                    }
                    return true;

                case ShrineType.Succ:
                    DeactivateEntryRoot(entry);

                    GameEvents.RaiseSpawnVfx(VfxType.ShrineActivate, pos + Vector3.up * 0.65f, Quaternion.identity, 1.55f);
                    GameEvents.RaisePlaySfx(SfxType.ShrineCharge, 1.2f);
                    GameEvents.RaiseArenaLightningFlash(0.65f, MaterialPalette.SoulCyanColor);
                    GameEvents.RaiseCameraShake(0.22f, 0.18f);
                    GameEvents.RaiseBannerAnnouncement("SHRINE OF SUCC — ALL SOULS DRAWN!", 2.8f);
                    GameEvents.RaiseSpawnFloatingText(pos + Vector3.up * 2.15f, "SOUL VACUUM!", MaterialPalette.SoulCyanColor, true);

                    if (WaveDirector.Instance != null)
                    {
                        WaveDirector.Instance.VacuumAllExpGems();
                    }
                    return false;

                case ShrineType.Challenge:
                    entry.ChallengeActive = true;
                    if (entry.VisualGo != null)
                    {
                        entry.VisualGo.SetActive(false);
                    }

                    GameEvents.RaiseSpawnVfx(VfxType.ShrineActivate, pos + Vector3.up * 0.65f, Quaternion.identity, 1.45f);
                    GameEvents.RaisePlaySfx(SfxType.WaveThunder, 1.15f);
                    GameEvents.RaiseArenaLightningFlash(0.90f, MaterialPalette.BrimstoneOrangeColor);
                    GameEvents.RaiseCameraShake(0.36f, 0.30f);
                    GameEvents.RaiseBannerAnnouncement("CHALLENGE SHRINE — SLAY THE ELITE SQUAD!", 3.2f);
                    GameEvents.RaiseSpawnFloatingText(pos + Vector3.up * 2.2f, "ELITE CHALLENGE!", MaterialPalette.BrimstoneOrangeColor, true);

                    int capturedGen = _stageGeneration;
                    InteractableEntry capturedEntry = entry;
                    Vector3 shrinePos = pos;

                    if (WaveDirector.Instance != null)
                    {
                        WaveDirector.Instance.SpawnChallengeSquad(shrinePos, delegate
                        {
                            if (this == null || _stageGeneration != capturedGen)
                            {
                                return;
                            }

                            capturedEntry.ChallengeActive = false;
                            DeactivateEntryRoot(capturedEntry);
                            SpawnTreasureChest(shrinePos);
                            GameEvents.RaiseBannerAnnouncement("CHALLENGE CLEARED — CHEST SPAWNED!", 3.0f);
                            GameEvents.RaisePlaySfx(SfxType.ChestOpen, 0.95f);
                            GameEvents.RaiseArenaLightningFlash(0.65f, MaterialPalette.HolyGoldColor);
                        });
                    }
                    else
                    {
                        capturedEntry.ChallengeActive = false;
                        DeactivateEntryRoot(capturedEntry);
                        SpawnTreasureChest(shrinePos);
                    }
                    return false;

                case ShrineType.Greed:
                    DeactivateEntryRoot(entry);

                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.AddGreedStack();
                    }

                    GameEvents.RaiseSpawnVfx(VfxType.ShrineActivate, pos + Vector3.up * 0.65f, Quaternion.identity, 1.45f);
                    GameEvents.RaisePlaySfx(SfxType.WaveThunder, 1.05f);
                    GameEvents.RaiseArenaLightningFlash(0.92f, MaterialPalette.BloodGlowColor);
                    GameEvents.RaiseCameraShake(0.30f, 0.26f);
                    GameEvents.RaiseBannerAnnouncement("GREED CURSE! DIFFICULTY UP, +25% SILVER & +15% EXP!", 3.3f);
                    GameEvents.RaiseSpawnFloatingText(pos + Vector3.up * 2.2f, "GREED CURSE!", MaterialPalette.BloodGlowColor, true);
                    return false;

                default:
                    DeactivateEntryRoot(entry);
                    return false;
            }
        }

        private void CreateShrineEntry(ShrineType shrineType, Vector3 pos)
        {
            GameObject root = new GameObject("Shrine_" + shrineType);
            if (_container != null)
            {
                root.transform.SetParent(_container, false);
            }
            root.transform.position = pos;

            GameObject visual = ProceduralMeshFactory.CreateShrineVisual(shrineType, root.transform);
            Color accent = GetShrineAccentColor(shrineType);
            float radius = shrineType == ShrineType.Charge ? ChargeShrineRadius : InstantShrineRadius;
            float holdTime = shrineType == ShrineType.Charge ? ChargeShrineDuration : 0f;

            Material outerMat;
            Transform outerRing = CreateZoneRing(
                "ShrineOuterRing",
                root.transform,
                radius - 0.14f,
                radius,
                accent,
                shrineType == ShrineType.Charge ? 0.72f : 0.48f,
                out outerMat
            );

            Material fillMat = null;
            Transform fillRing = null;
            if (holdTime > 0f)
            {
                fillRing = CreateZoneRing(
                    "ShrineProgressRing",
                    root.transform,
                    0.25f,
                    radius - 0.12f,
                    Color.Lerp(accent, Color.white, 0.3f),
                    0.36f,
                    out fillMat
                );
                if (fillRing != null)
                {
                    fillRing.localScale = new Vector3(0.02f, 1f, 0.02f);
                }
            }

            InteractableEntry entry = new InteractableEntry
            {
                Kind = InteractableKind.Shrine,
                ShrineType = shrineType,
                Root = root,
                VisualGo = visual,
                OuterRingTransform = outerRing,
                FillRingTransform = fillRing,
                OuterRingMat = outerMat,
                FillRingMat = fillMat,
                Position = pos,
                TriggerRadius = radius,
                RequiredHoldTime = holdTime,
                Progress = 0f,
                Consumed = false,
                ChallengeActive = false,
                AccentColor = accent,
                PulseSeed = Random.Range(0f, 6.283f)
            };

            _entries.Add(entry);
        }

        private void CreateChestEntry(Vector3 pos, bool playDropVfx)
        {
            GameObject root = new GameObject("TreasureChest");
            if (_container != null)
            {
                root.transform.SetParent(_container, false);
            }
            root.transform.position = pos;

            GameObject visual = ProceduralMeshFactory.CreateTreasureChestVisual(root.transform);

            Material outerMat;
            Transform outerRing = CreateZoneRing(
                "ChestAuraRing",
                root.transform,
                ChestTriggerRadius - 0.14f,
                ChestTriggerRadius,
                MaterialPalette.HolyGoldColor,
                0.68f,
                out outerMat
            );

            InteractableEntry entry = new InteractableEntry
            {
                Kind = InteractableKind.TreasureChest,
                Root = root,
                VisualGo = visual,
                OuterRingTransform = outerRing,
                FillRingTransform = null,
                OuterRingMat = outerMat,
                FillRingMat = null,
                Position = pos,
                TriggerRadius = ChestTriggerRadius,
                RequiredHoldTime = 0f,
                Progress = 0f,
                Consumed = false,
                ChallengeActive = false,
                AccentColor = MaterialPalette.HolyGoldColor,
                PulseSeed = Random.Range(0f, 6.283f)
            };

            _entries.Add(entry);

            if (playDropVfx)
            {
                GameEvents.RaiseSpawnVfx(VfxType.ChestBurst, pos + Vector3.up * 0.55f, Quaternion.identity, 0.8f);
                GameEvents.RaiseSpawnFloatingText(pos + Vector3.up * 1.9f, "TREASURE CHEST!", MaterialPalette.HolyGoldColor, true);
            }
        }

        private static Transform CreateZoneRing(
            string name,
            Transform parent,
            float innerRadius,
            float outerRadius,
            Color color,
            float alpha,
            out Material ownedMat)
        {
            GameObject ringGo = new GameObject(name);
            ringGo.transform.SetParent(parent, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            ringGo.transform.localRotation = Quaternion.identity;

            MeshFilter mf = ringGo.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralMeshFactory.CreateRingMesh(
                Mathf.Max(0.1f, innerRadius),
                Mathf.Max(0.25f, outerRadius),
                32
            );

            MeshRenderer mr = ringGo.AddComponent<MeshRenderer>();
            Color hdr = new Color(color.r * 1.45f, color.g * 1.45f, color.b * 1.45f, Mathf.Clamp01(alpha));
            ownedMat = MaterialPalette.CreateTransparentSolidMaterial(hdr, true);
            ownedMat.renderQueue = 3001;
            mr.sharedMaterial = ownedMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            return ringGo.transform;
        }

        private static void AnimateInteractableVisual(InteractableEntry entry, float dt, float now)
        {
            if (entry.OuterRingTransform != null)
            {
                float rotSpeed = entry.Kind == InteractableKind.StagePortal ? 44f : 18f;
                entry.OuterRingTransform.Rotate(0f, rotSpeed * dt, 0f, Space.Self);
                float pulse = 1f + Mathf.Sin(now * 3.1f + entry.PulseSeed) * 0.035f;
                entry.OuterRingTransform.localScale = new Vector3(pulse, 1f, pulse);
            }
        }

        private static void UpdateFillRingVisual(InteractableEntry entry, float ratio01)
        {
            if (entry.FillRingTransform == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(ratio01);
            float scale = Mathf.Lerp(0.02f, 1.0f, clamped);
            entry.FillRingTransform.localScale = new Vector3(scale, 1f, scale);
        }

        private Vector3 FindDistributedPosition(
            List<Vector3> occupied,
            float minCenterDist,
            float maxCenterDist,
            float minAngleRad,
            float maxAngleRad,
            float clearanceRadius)
        {
            float safeMinCenter = Mathf.Max(MinCenterDist, minCenterDist);
            float maxBound = GothicArenaBuilder.PlayableHalfSize - WallPadding;
            float safeMaxCenter = Mathf.Min(maxCenterDist, maxBound);

            float[] spacings = new float[] { PreferredSpacing, FallbackSpacing, 5.5f };

            for (int pass = 0; pass < spacings.Length; pass++)
            {
                float minSpacingSqr = spacings[pass] * spacings[pass];
                int attempts = pass == 0 ? 48 : 28;

                for (int attempt = 0; attempt < attempts; attempt++)
                {
                    float angle = Random.Range(minAngleRad, maxAngleRad);
                    float dist = Random.Range(safeMinCenter, safeMaxCenter);
                    Vector3 candidate = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);

                    if (Mathf.Abs(candidate.x) > maxBound || Mathf.Abs(candidate.z) > maxBound)
                    {
                        continue;
                    }

                    if (GothicArenaBuilder.Instance != null &&
                        GothicArenaBuilder.Instance.IsInsideObstacle(candidate, clearanceRadius))
                    {
                        continue;
                    }

                    if (IsWellSpaced(candidate, occupied, minSpacingSqr))
                    {
                        return candidate;
                    }
                }
            }

            // Deterministic fallback using GothicArenaBuilder.GetValidSpawnPosition
            if (GothicArenaBuilder.Instance != null)
            {
                Vector3 fallback = GothicArenaBuilder.Instance.GetValidSpawnPosition(
                    Vector3.zero,
                    safeMinCenter,
                    safeMaxCenter,
                    clearanceRadius
                );
                fallback.y = 0f;
                return fallback;
            }

            float fallbackAngle = Random.Range(0f, Mathf.PI * 2f);
            return new Vector3(Mathf.Cos(fallbackAngle) * 24f, 0f, Mathf.Sin(fallbackAngle) * 24f);
        }

        private static bool IsWellSpaced(Vector3 candidate, List<Vector3> occupied, float minSpacingSqr)
        {
            for (int i = 0; i < occupied.Count; i++)
            {
                float dx = candidate.x - occupied[i].x;
                float dz = candidate.z - occupied[i].z;
                if (dx * dx + dz * dz < minSpacingSqr)
                {
                    return false;
                }
            }
            return true;
        }

        private static Vector3 SanitizeSpawnPosition(Vector3 worldPos, float clearanceRadius)
        {
            Vector3 pos = new Vector3(worldPos.x, 0f, worldPos.z);
            if (GothicArenaBuilder.Instance != null)
            {
                pos = GothicArenaBuilder.Instance.ClampToArena(pos, clearanceRadius);
                if (GothicArenaBuilder.Instance.IsInsideObstacle(pos, clearanceRadius))
                {
                    pos = GothicArenaBuilder.Instance.GetValidSpawnPosition(pos, 2.0f, 6.0f, clearanceRadius);
                }
            }
            pos.y = 0f;
            return pos;
        }

        private static Color GetShrineAccentColor(ShrineType shrineType)
        {
            switch (shrineType)
            {
                case ShrineType.Charge:    return MaterialPalette.ShrineTealColor;
                case ShrineType.Succ:      return MaterialPalette.SoulCyanColor;
                case ShrineType.Challenge: return MaterialPalette.BrimstoneOrangeColor;
                case ShrineType.Greed:     return MaterialPalette.BloodGlowColor;
                default:                   return MaterialPalette.ShrineTealColor;
            }
        }

        private void ClearProgressUI()
        {
            _showingProgress = false;
            GameEvents.RaiseInteractableProgress(string.Empty, 0f, Color.white);
        }

        private static void DeactivateEntryRoot(InteractableEntry entry)
        {
            if (entry != null && entry.Root != null)
            {
                entry.Root.SetActive(false);
            }
        }

        private static void DestroyEntryVisuals(InteractableEntry entry)
        {
            if (entry == null)
            {
                return;
            }

            if (entry.OuterRingMat != null)
            {
                Destroy(entry.OuterRingMat);
                entry.OuterRingMat = null;
            }

            if (entry.FillRingMat != null)
            {
                Destroy(entry.FillRingMat);
                entry.FillRingMat = null;
            }

            if (entry.Root != null)
            {
                entry.Root.SetActive(false);
                Destroy(entry.Root);
                entry.Root = null;
            }
        }
    }
}
