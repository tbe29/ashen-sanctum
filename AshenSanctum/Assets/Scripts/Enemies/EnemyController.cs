using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshenSanctum
{
    public class EnemyController : MonoBehaviour
    {
        public EnemyType Type { get; private set; }
        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float CollisionRadius { get; private set; }
        public bool IsBoss { get; private set; }
        public bool IsElite { get; private set; }
        public bool IsDead { get; private set; }

        private const float KnockbackDecayRate = 28f;
        private const float SeparationStrength = 3.6f;
        private const float TurnSpeed = 10f;

        private const float BossNovaWindup = 0.42f;
        private const float BossOrbRadius = 0.46f;

        private enum StatusTintState
        {
            None,
            EliteGold,
            SlowIce,
            CharmedMagenta,
            FrozenCyan
        }

        private struct PendingSlam
        {
            public Vector3 Position;
            public float Radius;
            public float Remaining;
            public float Damage;
            public bool IsDarkLightning;
            public GameObject Telegraph;
        }

        private struct DelayedBarrage
        {
            public float Remaining;
            public int OrbCount;
            public float BaseAngleDeg;
            public float OrbSpeed;
            public float OrbDamage;
            public float OrbRadius;
        }

        private struct QueuedSlamSpawn
        {
            public float Remaining;
            public float Radius;
            public float Windup;
            public float Damage;
            public bool IsDarkLightning;
            public bool OffsetAroundPlayer;
        }

        private EnemyArchetypeConfig _config;
        private ProceduralAnimator _animator;
        private float _moveSpeed;
        private float _contactDamage;
        private float _damageScale = 1f;
        private Vector3 _knockbackVelocity;

        // Status effects
        private float _slowFactor;
        private float _slowRemaining;
        private float _freezeRemaining;
        private float _freezeImmuneRemaining;
        private float _charmRemaining;

        // Status & Elite visual helpers (MaterialPropertyBlock never conflicts with ProceduralAnimator hit-flash)
        private Renderer[] _statusRenderers;
        private MaterialPropertyBlock _statusPropBlock;
        private StatusTintState _appliedTint = StatusTintState.None;
        private GameObject _freezeCrystalGo;
        private Material _freezeCrystalMat;
        private GameObject _eliteRingGo;
        private Material _eliteRingMat;
        private Transform _eliteCrownTransform;
        private Action _onEliteDeathCallback;

        // Blood Acolyte state
        private float _rangedTimer;
        private bool _acolyteCasting;
        private float _acolyteCastRemaining;

        // Wraith Stalker state
        private float _flankSign;

        // Multi-Phase Boss AI state (Malakor, Vaelor, Eclipse Sovereign)
        private bool _bossPhase2Triggered;
        private float _bossBarrageTimer;
        private bool _bossCastingBarrage;
        private float _bossBarrageWindup;
        private float _bossSlamTimer;
        private float _bossSpecialTimer;
        private float _bossMinionTimer;
        private float _bossSpiralAngleDeg;

        // Vaelor Dash-Lunge state
        private bool _bossDashWindingUp;
        private float _bossDashWindupRemaining;
        private bool _bossDashing;
        private float _bossDashRemaining;
        private Vector3 _bossDashDir;
        private float _bossDashTrailTimer;

        private readonly List<PendingSlam> _pendingSlams = new List<PendingSlam>(6);
        private readonly List<DelayedBarrage> _pendingBarrages = new List<DelayedBarrage>(4);
        private readonly List<QueuedSlamSpawn> _queuedSlams = new List<QueuedSlamSpawn>(4);

        private static float _lastCritFeedbackUnscaledTime = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _lastCritFeedbackUnscaledTime = -10f;
        }

        public void Initialize(EnemyType type, float hpMultiplier, float damageMultiplier, float speedMultiplier)
        {
            _config = EnemyData.GetConfig(type);
            Type = type;
            MaxHealth = Mathf.Max(1f, Mathf.Round(_config.BaseHp * hpMultiplier));
            CurrentHealth = MaxHealth;
            CollisionRadius = _config.CollisionRadius;
            IsBoss = _config.IsBoss;
            IsElite = false;
            IsDead = false;

            _damageScale = Mathf.Max(0.25f, damageMultiplier);
            _moveSpeed = _config.MoveSpeed * speedMultiplier;
            _contactDamage = _config.ContactDamage * _damageScale;
            _knockbackVelocity = Vector3.zero;

            _slowFactor = 0f;
            _slowRemaining = 0f;
            _freezeRemaining = 0f;
            _freezeImmuneRemaining = 0f;
            _charmRemaining = 0f;
            _onEliteDeathCallback = null;
            _appliedTint = StatusTintState.None;

            GameObject visual = ProceduralMeshFactory.CreateEnemyVisual(type, transform);
            if (visual != null)
            {
                _animator = visual.GetComponent<ProceduralAnimator>();
            }
            if (_animator == null)
            {
                _animator = GetComponentInChildren<ProceduralAnimator>();
            }

            CacheStatusRenderers();

            _rangedTimer = UnityEngine.Random.Range(1.2f, 2.2f);
            _acolyteCasting = false;
            _acolyteCastRemaining = 0f;

            _flankSign = UnityEngine.Random.value < 0.5f ? 1f : -1f;

            _bossPhase2Triggered = false;
            _bossBarrageTimer = 2.6f;
            _bossCastingBarrage = false;
            _bossBarrageWindup = 0f;
            _bossSlamTimer = 4.6f;
            _bossSpecialTimer = 3.8f;
            _bossMinionTimer = 15f;
            _bossSpiralAngleDeg = UnityEngine.Random.Range(0f, 360f);

            _bossDashWindingUp = false;
            _bossDashWindupRemaining = 0f;
            _bossDashing = false;
            _bossDashRemaining = 0f;
            _bossDashDir = Vector3.forward;
            _bossDashTrailTimer = 0f;

            _pendingSlams.Clear();
            _pendingBarrages.Clear();
            _queuedSlams.Clear();
        }

        public void PromoteToElite(Action onDeathCallback = null)
        {
            if (IsDead || IsBoss)
            {
                return;
            }

            if (onDeathCallback != null)
            {
                _onEliteDeathCallback = onDeathCallback;
            }

            if (IsElite)
            {
                return;
            }

            IsElite = true;
            transform.localScale = Vector3.one * 1.38f;
            CollisionRadius *= 1.25f;

            MaxHealth = Mathf.Max(1f, Mathf.Round(MaxHealth * 3.2f));
            CurrentHealth = MaxHealth;
            _contactDamage *= 1.35f;

            BuildEliteVisualExtras();
            RefreshStatusTintVisuals();
        }

        public void ApplySlow(float factor01, float duration)
        {
            if (IsDead || duration <= 0f || factor01 <= 0f)
            {
                return;
            }

            float maxAllowedSlow = IsBoss ? 0.35f : 0.75f;
            float clampedFactor = Mathf.Clamp(factor01, 0f, maxAllowedSlow);

            if (_slowRemaining <= 0f || clampedFactor >= _slowFactor)
            {
                _slowFactor = clampedFactor;
            }
            _slowRemaining = Mathf.Max(_slowRemaining, duration);
            RefreshStatusTintVisuals();
        }

        public void ApplyFreeze(float duration)
        {
            if (IsDead || duration <= 0f || _freezeImmuneRemaining > 0f)
            {
                return;
            }

            float effectiveDuration;
            if (IsBoss)
            {
                effectiveDuration = Mathf.Min(0.70f, duration * 0.35f);
                _freezeImmuneRemaining = effectiveDuration + 4.5f;
            }
            else if (IsElite)
            {
                effectiveDuration = duration * 0.70f;
                _freezeImmuneRemaining = effectiveDuration + 1.8f;
            }
            else
            {
                effectiveDuration = duration;
            }

            if (effectiveDuration <= 0.05f)
            {
                return;
            }

            _freezeRemaining = Mathf.Max(_freezeRemaining, effectiveDuration);
            EnsureFreezeCrystalVisual(true);
            RefreshStatusTintVisuals();
        }

        public void ApplyCharm(float duration)
        {
            if (IsDead || duration <= 0f)
            {
                return;
            }

            float effectiveDuration = IsBoss ? duration * 0.55f : duration;
            _charmRemaining = Mathf.Max(_charmRemaining, effectiveDuration);
            RefreshStatusTintVisuals();
        }

        public void TakeDamage(
            float amount,
            Vector3 knockbackDir,
            float knockbackForce,
            bool allowCrit = true,
            bool isSplashDamage = false)
        {
            TakeDamageInternal(amount, knockbackDir, knockbackForce, allowCrit, isSplashDamage, false, Color.white);
        }

        public void TakeDamageWithColor(
            float amount,
            Vector3 knockbackDir,
            float knockbackForce,
            bool allowCrit,
            Color textColor,
            bool isSplashDamage = false)
        {
            TakeDamageInternal(amount, knockbackDir, knockbackForce, allowCrit, isSplashDamage, true, textColor);
        }

        private static float CalculateCritChance()
        {
            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerStats stats = PlayerController.Instance.Stats;
                int sealLv = stats.GetRelicLevel(RelicType.ExecutionerSeal);
                return Mathf.Clamp(stats.CritChance + 0.04f * sealLv, 0.05f, 0.95f);
            }
            return 0.16f;
        }

        private static float CalculateCritDamageMultiplier()
        {
            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                return Mathf.Max(1.5f, PlayerController.Instance.Stats.CritDamageMultiplier);
            }
            return 1.85f;
        }

        private void TakeDamageInternal(
            float amount,
            Vector3 knockbackDir,
            float knockbackForce,
            bool allowCrit,
            bool isSplashDamage,
            bool hasCustomColor,
            Color customColor)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }

            // Charmed enemies take +20% bonus damage!
            if (_charmRemaining > 0f)
            {
                amount *= 1.20f;
            }

            bool isCrit = false;
            if (allowCrit && !isSplashDamage)
            {
                isCrit = UnityEngine.Random.value < CalculateCritChance();
                if (isCrit)
                {
                    amount *= CalculateCritDamageMultiplier();
                }
            }

            int dmgInt = Mathf.Max(1, Mathf.RoundToInt(amount));
            CurrentHealth = Mathf.Max(0f, CurrentHealth - dmgInt);

            if (_animator != null)
            {
                _animator.TriggerHitFlash(isCrit ? 0.12f : 0.09f);
            }

            float kbResist = Mathf.Clamp01(_config.KnockbackResistance + (IsElite ? 0.35f : 0f));
            float kbScale = isCrit ? 1.15f : 1.0f;
            float effectiveKb = knockbackForce * kbScale * (1f - kbResist);
            if (effectiveKb > 0.05f)
            {
                knockbackDir.y = 0f;
                if (knockbackDir.sqrMagnitude > 0.001f)
                {
                    _knockbackVelocity = knockbackDir.normalized * effectiveKb;
                }
            }

            Vector3 hitPos = transform.position + Vector3.up * (IsBoss ? 2.1f : (IsElite ? 1.35f : 0.95f));
            if (isCrit)
            {
                GameEvents.RaiseSpawnVfx(VfxType.CritImpact, hitPos, Quaternion.identity, 1.0f);
                if (Time.unscaledTime - _lastCritFeedbackUnscaledTime >= 0.055f)
                {
                    _lastCritFeedbackUnscaledTime = Time.unscaledTime;
                    GameEvents.RaisePlaySfx(SfxType.CritHit, 0.9f);
                    GameEvents.RaiseHitstopRequested(0.026f);
                }
            }
            else
            {
                GameEvents.RaiseSpawnVfx(VfxType.HitSpark, hitPos, Quaternion.identity, 0.9f);
                GameEvents.RaisePlaySfx(SfxType.Hit, isSplashDamage ? 0.55f : 0.7f);
            }

            Vector3 jitter = new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), 0f, UnityEngine.Random.Range(-0.25f, 0.25f));
            Vector3 textPos = transform.position + Vector3.up * (IsBoss ? 3.4f : (IsElite ? 2.25f : 1.75f)) + jitter;

            if (isCrit)
            {
                GameEvents.RaiseSpawnFloatingText(textPos, "CRIT " + dmgInt + "!", MaterialPalette.HolyGoldColor, true);
            }
            else
            {
                Color textCol = hasCustomColor ? customColor : new Color(0.96f, 0.94f, 0.88f, 1f);
                GameEvents.RaiseSpawnFloatingText(textPos, dmgInt.ToString(), textCol, false);
            }

            if (IsBoss)
            {
                GameEvents.RaiseBossHealthChanged(CurrentHealth, MaxHealth);
            }

            if (CurrentHealth <= 0f)
            {
                Die(isCrit, isSplashDamage, dmgInt);
            }
        }

        private void Die(bool killedByCrit, bool isSplashDamage, int killingBlowDamage)
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            CleanupTelegraphs();
            CleanupVisualExtras();

            Vector3 deathPos = transform.position;
            float burstScale = IsBoss ? 2.8f : (IsElite ? 1.65f : 1.0f);
            GameEvents.RaiseSpawnVfx(
                VfxType.EnemyDeathBurst,
                deathPos + Vector3.up * (IsBoss ? 1.8f : (IsElite ? 1.1f : 0.8f)),
                Quaternion.identity,
                burstScale
            );
            GameEvents.RaisePlaySfx(SfxType.EnemyDeath, IsBoss ? 1.35f : (IsElite ? 1.1f : 0.85f));

            // Notify player stats for Sin Hero kill passives (Gluttony Endless Feast, Envy 2x Elite/Boss EXP!)
            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerController.Instance.Stats.NotifyEnemyKilled(IsElite || IsBoss);
            }

            // EXP & Silver drops (Boss Silver is awarded cleanly in GameManager.RegisterKill)
            if (IsBoss)
            {
                GameEvents.RaiseHitstopRequested(0.12f);
                GameEvents.RaiseArenaLightningFlash(1.0f, MaterialPalette.HolyGoldColor);
                GameEvents.RaiseCameraFovPunch(-3.5f, 0.5f);
                GameEvents.RaiseBossDefeated(_config.DisplayName);

                if (WaveDirector.Instance != null)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * (Mathf.PI * 0.5f) + 0.35f;
                        Vector3 gemPos = deathPos + new Vector3(Mathf.Cos(ang) * 1.4f, 0f, Mathf.Sin(ang) * 1.4f);
                        WaveDirector.Instance.SpawnExpGem(gemPos, 12, 2);
                    }
                }
            }
            else if (IsElite)
            {
                if (WaveDirector.Instance != null)
                {
                    int perGemExp = Mathf.Max(8, _config.ExpValue);
                    for (int i = 0; i < 3; i++)
                    {
                        float ang = i * (Mathf.PI * 2f / 3f);
                        Vector3 gemPos = deathPos + new Vector3(Mathf.Cos(ang) * 0.9f, 0f, Mathf.Sin(ang) * 0.9f);
                        WaveDirector.Instance.SpawnExpGem(gemPos, perGemExp, 2);
                    }
                }

                if (GameManager.Instance != null)
                {
                    int rawEliteSilver = UnityEngine.Random.Range(12, 19);
                    int before = GameManager.Instance.RunSilverEarned;
                    GameManager.Instance.AddRunSilver(rawEliteSilver);
                    int gained = Mathf.Max(rawEliteSilver, GameManager.Instance.RunSilverEarned - before);
                    GameEvents.RaiseSpawnFloatingText(
                        deathPos + Vector3.up * 2.35f,
                        "+" + gained + " SILVER",
                        MaterialPalette.HolyGoldColor,
                        true
                    );
                }

                // Roaming Gilded Elites have a 22% chance to drop a wild Treasure Chest!
                if (_onEliteDeathCallback == null && UnityEngine.Random.value < 0.22f && ArenaInteractableManager.Instance != null)
                {
                    ArenaInteractableManager.Instance.SpawnTreasureChest(deathPos);
                }
            }
            else
            {
                if (_config.ExpValue > 0 && WaveDirector.Instance != null)
                {
                    WaveDirector.Instance.SpawnExpGem(deathPos, _config.ExpValue, _config.ExpGemTier);
                }

                if (GameManager.Instance != null && UnityEngine.Random.value < 0.10f)
                {
                    int rawMobSilver = UnityEngine.Random.Range(1, 3);
                    GameManager.Instance.AddRunSilver(rawMobSilver);
                }
            }

            if (WaveDirector.Instance != null)
            {
                WaveDirector.Instance.NotifyEnemyRemoved(this);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterKill(Type, deathPos, IsBoss);
            }

            Action deathCallback = _onEliteDeathCallback;
            _onEliteDeathCallback = null;
            if (deathCallback != null)
            {
                deathCallback();
            }

            bool triggerSoulDetonation = (!IsBoss) && ((killedByCrit && !isSplashDamage) || Type == EnemyType.IronGargoyle || IsElite);
            if (triggerSoulDetonation)
            {
                TriggerSoulDetonation(deathPos, killingBlowDamage);
            }

            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void TriggerSoulDetonation(Vector3 deathPos, int killingBlowDamage)
        {
            GameEvents.RaiseSpawnVfx(
                VfxType.SoulDetonation,
                deathPos + Vector3.up * 0.7f,
                Quaternion.identity,
                (Type == EnemyType.IronGargoyle || IsElite) ? 1.30f : 1.0f
            );
            GameEvents.RaiseCameraShake(0.24f, 0.16f);

            if (WaveDirector.Instance == null)
            {
                return;
            }

            float baseRefDamage = Type == EnemyType.IronGargoyle
                ? Mathf.Max(killingBlowDamage, MaxHealth * 0.65f)
                : Mathf.Max(10f, killingBlowDamage);
            float splashDamage = Mathf.Max(4f, baseRefDamage * 0.38f);

            List<EnemyController> victims = WaveDirector.Instance.FindEnemiesInRadius(deathPos, 2.6f);
            for (int i = 0; i < victims.Count; i++)
            {
                EnemyController victim = victims[i];
                if (victim == null || victim == this || victim.IsDead)
                {
                    continue;
                }

                Vector3 blastDir = victim.transform.position - deathPos;
                blastDir.y = 0f;
                if (blastDir.sqrMagnitude < 0.001f)
                {
                    float randAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    blastDir = new Vector3(Mathf.Cos(randAngle), 0f, Mathf.Sin(randAngle));
                }

                victim.TakeDamageWithColor(
                    splashDamage,
                    blastDir.normalized,
                    5.8f,
                    false,
                    MaterialPalette.BloodGlowColor,
                    true
                );
            }
        }

        private void OnDestroy()
        {
            CleanupTelegraphs();
            CleanupVisualExtras();
            if (WaveDirector.Instance != null)
            {
                WaveDirector.Instance.NotifyEnemyRemoved(this);
            }
        }

        private void CleanupTelegraphs()
        {
            for (int i = 0; i < _pendingSlams.Count; i++)
            {
                if (_pendingSlams[i].Telegraph != null)
                {
                    Destroy(_pendingSlams[i].Telegraph);
                }
            }
            _pendingSlams.Clear();
            _pendingBarrages.Clear();
            _queuedSlams.Clear();
        }

        private void CleanupVisualExtras()
        {
            if (_freezeCrystalMat != null)
            {
                Destroy(_freezeCrystalMat);
                _freezeCrystalMat = null;
            }
            if (_freezeCrystalGo != null)
            {
                Destroy(_freezeCrystalGo);
                _freezeCrystalGo = null;
            }
            if (_eliteRingMat != null)
            {
                Destroy(_eliteRingMat);
                _eliteRingMat = null;
            }
            if (_eliteRingGo != null)
            {
                Destroy(_eliteRingGo);
                _eliteRingGo = null;
            }
        }

        private void Update()
        {
            if (IsDead || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null || player.IsDead)
            {
                return;
            }

            float dt = Time.deltaTime;
            UpdateStatusTimers(dt);

            if (_eliteCrownTransform != null)
            {
                _eliteCrownTransform.Rotate(0f, 120f * dt, 0f, Space.Self);
            }

            // Frozen enemies cannot move, cast, or deal attacks — icy stun!
            if (_freezeRemaining > 0f)
            {
                if (_knockbackVelocity.sqrMagnitude > 0.001f)
                {
                    Vector3 kbPos = transform.position + _knockbackVelocity * dt;
                    _knockbackVelocity = Vector3.MoveTowards(_knockbackVelocity, Vector3.zero, KnockbackDecayRate * dt);
                    if (GothicArenaBuilder.Instance != null)
                    {
                        kbPos = GothicArenaBuilder.Instance.ClampToArena(kbPos, CollisionRadius);
                    }
                    kbPos.y = 0f;
                    transform.position = kbPos;
                }

                if (_animator != null)
                {
                    _animator.SetMoveSpeedRatio(0f);
                }
                return;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distToPlayer = toPlayer.magnitude;
            Vector3 dirToPlayer = distToPlayer > 0.001f ? (toPlayer / distToPlayer) : Vector3.forward;

            Vector3 desiredMove = Vector3.zero;
            float speedMultiplier = 1f;

            if (IsBoss)
            {
                desiredMove = UpdateBossAI(player, dirToPlayer, distToPlayer, dt, out speedMultiplier);
            }
            else if (Type == EnemyType.BloodAcolyte)
            {
                desiredMove = UpdateAcolyteAI(dirToPlayer, distToPlayer, dt);
            }
            else if (Type == EnemyType.WraithStalker)
            {
                desiredMove = UpdateWraithAI(dirToPlayer, distToPlayer);
            }
            else
            {
                desiredMove = dirToPlayer;
            }

            // Combine Slow & Charm movement penalties
            float activeSlow = _slowRemaining > 0f ? _slowFactor : 0f;
            if (_charmRemaining > 0f)
            {
                activeSlow = Mathf.Max(activeSlow, IsBoss ? 0.25f : 0.35f);
            }
            float statusSpeedScale = Mathf.Clamp(1f - activeSlow, 0.25f, 1f);

            Vector3 separation = ComputeSeparationVector();
            Vector3 obstacleSteer = ComputeObstacleAvoidance(desiredMove);
            Vector3 combinedMove = desiredMove * (_moveSpeed * speedMultiplier * statusSpeedScale) + separation + obstacleSteer;

            Vector3 displacement = combinedMove * dt;
            if (_knockbackVelocity.sqrMagnitude > 0.001f)
            {
                displacement += _knockbackVelocity * dt;
                _knockbackVelocity = Vector3.MoveTowards(_knockbackVelocity, Vector3.zero, KnockbackDecayRate * dt);
            }

            Vector3 nextPos = transform.position + displacement;
            if (GothicArenaBuilder.Instance != null)
            {
                nextPos = GothicArenaBuilder.Instance.ClampToArena(nextPos, CollisionRadius);
            }
            nextPos.y = 0f;
            transform.position = nextPos;

            Vector3 faceDir = (desiredMove.sqrMagnitude > 0.01f && !_acolyteCasting && !_bossCastingBarrage && !_bossDashWindingUp)
                ? desiredMove.normalized
                : dirToPlayer;
            if (faceDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(faceDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-TurnSpeed * dt));
            }

            if (_animator != null)
            {
                float animSpeed = desiredMove.sqrMagnitude > 0.01f ? statusSpeedScale : 0f;
                _animator.SetMoveSpeedRatio(animSpeed);
            }

            CheckContactDamage(player, dirToPlayer);
        }

        private void UpdateStatusTimers(float dt)
        {
            bool changed = false;

            if (_freezeImmuneRemaining > 0f)
            {
                _freezeImmuneRemaining = Mathf.Max(0f, _freezeImmuneRemaining - dt);
            }

            if (_freezeRemaining > 0f)
            {
                _freezeRemaining -= dt;
                if (_freezeRemaining <= 0f)
                {
                    _freezeRemaining = 0f;
                    EnsureFreezeCrystalVisual(false);
                    changed = true;
                }
            }

            if (_charmRemaining > 0f)
            {
                _charmRemaining -= dt;
                if (_charmRemaining <= 0f)
                {
                    _charmRemaining = 0f;
                    changed = true;
                }
            }

            if (_slowRemaining > 0f)
            {
                _slowRemaining -= dt;
                if (_slowRemaining <= 0f)
                {
                    _slowRemaining = 0f;
                    _slowFactor = 0f;
                    changed = true;
                }
            }

            if (changed)
            {
                RefreshStatusTintVisuals();
            }
        }

        private Vector3 UpdateAcolyteAI(Vector3 dirToPlayer, float distToPlayer, float dt)
        {
            if (_acolyteCasting)
            {
                _acolyteCastRemaining -= dt;
                if (_acolyteCastRemaining <= 0f)
                {
                    _acolyteCasting = false;
                    if (WeaponSystem.Instance != null)
                    {
                        Vector3 castOrigin = transform.position + Vector3.up * 1.15f + dirToPlayer * 0.4f;
                        WeaponSystem.Instance.SpawnEnemyProjectile(
                            castOrigin,
                            dirToPlayer,
                            9.5f,
                            _contactDamage,
                            0.38f,
                            false
                        );
                    }
                    GameEvents.RaisePlaySfx(SfxType.BoltCast, 0.65f);
                }
                return Vector3.zero;
            }

            _rangedTimer -= dt;

            if (distToPlayer <= 11.5f && _rangedTimer <= 0f)
            {
                _acolyteCasting = true;
                _acolyteCastRemaining = 0.35f;
                _rangedTimer = _config.AttackCooldown;
                if (_animator != null)
                {
                    _animator.TriggerAttackSwing(0.35f);
                }
                return Vector3.zero;
            }

            if (distToPlayer > _config.AttackRange)
            {
                return dirToPlayer;
            }

            if (distToPlayer < 5.5f)
            {
                return -dirToPlayer * 0.55f;
            }

            Vector3 strafe = new Vector3(-dirToPlayer.z, 0f, dirToPlayer.x) * (_flankSign * 0.35f);
            return strafe;
        }

        private Vector3 UpdateWraithAI(Vector3 dirToPlayer, float distToPlayer)
        {
            if (distToPlayer <= 9.0f && distToPlayer > 3.5f)
            {
                Vector3 flankDir = Quaternion.Euler(0f, 45f * _flankSign, 0f) * dirToPlayer;
                return flankDir.normalized;
            }

            return dirToPlayer;
        }

        // =====================================================================
        // MULTI-PHASE BOSS AI (MALAKOR, VAELOR, ECLIPSE SOVEREIGN)
        // =====================================================================

        private Vector3 UpdateBossAI(PlayerController player, Vector3 dirToPlayer, float distToPlayer, float dt, out float speedMult)
        {
            float phase2Threshold = Type == EnemyType.BossEclipse ? 0.60f : 0.55f;
            bool isPhase2 = CurrentHealth <= MaxHealth * phase2Threshold;

            if (isPhase2 && !_bossPhase2Triggered)
            {
                _bossPhase2Triggered = true;
                TriggerBossPhase2Enrage();
            }

            speedMult = isPhase2 ? 1.18f : 1.0f;

            // Tick pending slams, queued chained slams, and staggered spiral barrages
            TickPendingSlams(player, dirToPlayer, dt);
            TickQueuedSlamSpawns(player, dt);
            TickPendingBarrages(dt);

            // Handle Vaelor Dash-Lunge states first
            if (_bossDashing)
            {
                _bossDashRemaining -= dt;
                _bossDashTrailTimer -= dt;
                if (_bossDashTrailTimer <= 0f)
                {
                    _bossDashTrailTimer = 0.07f;
                    GameEvents.RaiseSpawnVfx(
                        VfxType.DashTrail,
                        transform.position + Vector3.up * 1.1f,
                        Quaternion.LookRotation(_bossDashDir, Vector3.up),
                        1.55f
                    );
                }

                if (_bossDashRemaining <= 0f)
                {
                    _bossDashing = false;
                    GameEvents.RaiseSpawnVfx(VfxType.FlameExplosion, transform.position + Vector3.up * 0.6f, Quaternion.identity, 1.5f);
                    GameEvents.RaiseCameraShake(0.30f, 0.20f);
                }

                float dashSpeed = isPhase2 ? 18.5f : 16.5f;
                speedMult = dashSpeed / Mathf.Max(0.5f, _moveSpeed);
                return _bossDashDir;
            }

            if (_bossDashWindingUp)
            {
                _bossDashWindupRemaining -= dt;
                if (_bossDashWindupRemaining <= 0f)
                {
                    _bossDashWindingUp = false;
                    _bossDashing = true;
                    _bossDashRemaining = 0.46f;
                    _bossDashTrailTimer = 0f;
                    _bossDashDir = dirToPlayer.sqrMagnitude > 0.001f ? dirToPlayer.normalized : Vector3.forward;
                    GameEvents.RaisePlaySfx(SfxType.Dash, 1.25f);
                    GameEvents.RaiseCameraShake(0.22f, 0.16f);
                }
                return Vector3.zero;
            }

            // Handle Barrage cast windup
            if (_bossCastingBarrage)
            {
                _bossBarrageWindup -= dt;
                if (_bossBarrageWindup <= 0f)
                {
                    _bossCastingBarrage = false;
                    ExecuteBossPrimaryBarrage(isPhase2);
                }
                return Vector3.zero;
            }

            _bossBarrageTimer -= dt;
            _bossSlamTimer -= dt;
            _bossSpecialTimer -= dt;

            if (isPhase2)
            {
                _bossMinionTimer -= dt;
                if (_bossMinionTimer <= 0f)
                {
                    _bossMinionTimer = Type == EnemyType.BossMalakor ? 16f : 18f;
                    SummonBossReinforcements();
                }
            }

            // Primary Barrage / Nova / Vortex
            if (_bossBarrageTimer <= 0f)
            {
                _bossCastingBarrage = true;
                _bossBarrageWindup = BossNovaWindup;
                _bossBarrageTimer = GetBossBarrageCooldown(isPhase2);
                if (_animator != null)
                {
                    _animator.TriggerAttackSwing(BossNovaWindup);
                }
                return Vector3.zero;
            }

            // Telegraphed Cataclysm Slams (single / double / triple chained)
            if (_bossSlamTimer <= 0f)
            {
                _bossSlamTimer = GetBossSlamCooldown(isPhase2);
                LaunchBossSlamPattern(player, isPhase2);
                if (_animator != null)
                {
                    _animator.TriggerAttackSwing(0.35f);
                }
            }

            // Boss-specific signature special (Vaelor Dash-Lunge, Eclipse Dark Lightning)
            if (_bossSpecialTimer <= 0f)
            {
                if (Type == EnemyType.BossVaelor && distToPlayer >= 4.0f && distToPlayer <= 24f)
                {
                    _bossDashWindingUp = true;
                    _bossDashWindupRemaining = 0.42f;
                    _bossSpecialTimer = isPhase2 ? 4.8f : 5.8f;
                    GameEvents.RaiseSpawnVfx(VfxType.HitSpark, transform.position + Vector3.up * 1.6f, Quaternion.identity, 1.8f);
                    if (_animator != null)
                    {
                        _animator.TriggerAttackSwing(0.42f);
                    }
                    return Vector3.zero;
                }
                else if (Type == EnemyType.BossEclipse)
                {
                    _bossSpecialTimer = isPhase2 ? 3.7f : 4.4f;
                    LaunchEclipseDarkLightning(player, isPhase2);
                }
                else
                {
                    _bossSpecialTimer = 5.0f;
                }
            }

            return dirToPlayer;
        }

        private void TriggerBossPhase2Enrage()
        {
            string banner;
            Color flashCol;

            switch (Type)
            {
                case EnemyType.BossMalakor:
                    banner = "LORD MALAKOR ENRAGES — PHASE II: CRIMSON SPIRAL!";
                    flashCol = MaterialPalette.BloodGlowColor;
                    break;
                case EnemyType.BossVaelor:
                    banner = "ARCHON VAELOR ENRAGES — PHASE II: ASHEN VORTEX!";
                    flashCol = MaterialPalette.HolyGoldColor;
                    break;
                case EnemyType.BossEclipse:
                    banner = "ECLIPSE SOVEREIGN ASCENDS — PHASE II: SEVENFOLD APOCALYPSE!";
                    flashCol = MaterialPalette.PortalVioletColor;
                    break;
                default:
                    banner = "BOSS ENRAGES — PHASE II!";
                    flashCol = MaterialPalette.BloodGlowColor;
                    break;
            }

            GameEvents.RaiseBannerAnnouncement(banner, 3.4f);
            GameEvents.RaiseArenaLightningFlash(1.0f, flashCol);
            GameEvents.RaisePlaySfx(SfxType.BossSpawn, 1.15f);
            GameEvents.RaiseCameraShake(0.55f, 0.45f);
            GameEvents.RaiseCameraFovPunch(-3.0f, 0.38f);

            // Reset timers slightly so Phase 2 immediately feels intense
            _bossBarrageTimer = Mathf.Min(_bossBarrageTimer, 1.4f);
            _bossSlamTimer = Mathf.Min(_bossSlamTimer, 2.2f);
            _bossMinionTimer = 16.5f;

            SummonPhase2InitialMinions();
        }

        private void SummonPhase2InitialMinions()
        {
            if (WaveDirector.Instance == null)
            {
                return;
            }

            Vector3 pos = transform.position;
            switch (Type)
            {
                case EnemyType.BossMalakor:
                    for (int i = 0; i < 4; i++)
                    {
                        WaveDirector.Instance.SpawnBossMinion(EnemyType.SkeletonThrall, pos, 0.90f, 0.90f);
                    }
                    break;

                case EnemyType.BossVaelor:
                    for (int i = 0; i < 2; i++)
                    {
                        WaveDirector.Instance.SpawnBossMinion(EnemyType.IronGargoyle, pos, 0.85f, 0.90f);
                    }
                    break;

                case EnemyType.BossEclipse:
                    for (int i = 0; i < 2; i++)
                    {
                        WaveDirector.Instance.SpawnBossMinion(EnemyType.WraithStalker, pos, 0.85f, 0.90f);
                        WaveDirector.Instance.SpawnBossMinion(EnemyType.BloodAcolyte, pos, 0.85f, 0.90f);
                    }
                    break;
            }
        }

        private void SummonBossReinforcements()
        {
            if (WaveDirector.Instance == null || WaveDirector.Instance.ActiveEnemies.Count >= 34)
            {
                return;
            }

            Vector3 pos = transform.position;
            switch (Type)
            {
                case EnemyType.BossMalakor:
                    for (int i = 0; i < 3; i++)
                    {
                        WaveDirector.Instance.SpawnBossMinion(EnemyType.SkeletonThrall, pos, 0.85f, 0.85f);
                    }
                    break;

                case EnemyType.BossVaelor:
                    WaveDirector.Instance.SpawnBossMinion(EnemyType.IronGargoyle, pos, 0.80f, 0.85f);
                    break;

                case EnemyType.BossEclipse:
                    WaveDirector.Instance.SpawnBossMinion(EnemyType.WraithStalker, pos, 0.80f, 0.85f);
                    WaveDirector.Instance.SpawnBossMinion(EnemyType.BloodAcolyte, pos, 0.80f, 0.85f);
                    break;
            }
        }

        private float GetBossBarrageCooldown(bool isPhase2)
        {
            switch (Type)
            {
                case EnemyType.BossMalakor: return isPhase2 ? 4.0f : 4.8f;
                case EnemyType.BossVaelor:  return isPhase2 ? 3.8f : 4.6f;
                case EnemyType.BossEclipse: return isPhase2 ? 3.4f : 4.0f;
                default:                    return isPhase2 ? 4.0f : 4.8f;
            }
        }

        private float GetBossSlamCooldown(bool isPhase2)
        {
            switch (Type)
            {
                case EnemyType.BossMalakor: return isPhase2 ? 5.6f : 6.4f;
                case EnemyType.BossVaelor:  return isPhase2 ? 6.0f : 6.6f;
                case EnemyType.BossEclipse: return isPhase2 ? 5.4f : 5.2f;
                default:                    return isPhase2 ? 5.6f : 6.4f;
            }
        }

        private void ExecuteBossPrimaryBarrage(bool isPhase2)
        {
            _bossSpiralAngleDeg = (_bossSpiralAngleDeg + 23f) % 360f;
            float baseDeg = _bossSpiralAngleDeg;

            switch (Type)
            {
                case EnemyType.BossMalakor:
                    if (!isPhase2)
                    {
                        FireOrbRing(12, baseDeg, 9.2f, 16f * _damageScale, BossOrbRadius);
                    }
                    else
                    {
                        // Twin counter-rotating 14-orb spirals!
                        FireOrbRing(14, baseDeg, 9.6f, 17f * _damageScale, BossOrbRadius);
                        _pendingBarrages.Add(new DelayedBarrage
                        {
                            Remaining = 0.36f,
                            OrbCount = 14,
                            BaseAngleDeg = baseDeg + 12.8f,
                            OrbSpeed = 10.2f,
                            OrbDamage = 17f * _damageScale,
                            OrbRadius = BossOrbRadius
                        });
                    }
                    break;

                case EnemyType.BossVaelor:
                    if (!isPhase2)
                    {
                        // 8-way sweeping golden-ash cross barrages (3 staggered sweeps)
                        FireOrbRing(8, baseDeg, 10.0f, 18f * _damageScale, BossOrbRadius);
                        _pendingBarrages.Add(new DelayedBarrage
                        {
                            Remaining = 0.25f,
                            OrbCount = 8,
                            BaseAngleDeg = baseDeg + 15f,
                            OrbSpeed = 10.2f,
                            OrbDamage = 18f * _damageScale,
                            OrbRadius = BossOrbRadius
                        });
                        _pendingBarrages.Add(new DelayedBarrage
                        {
                            Remaining = 0.50f,
                            OrbCount = 8,
                            BaseAngleDeg = baseDeg + 30f,
                            OrbSpeed = 10.5f,
                            OrbDamage = 18f * _damageScale,
                            OrbRadius = BossOrbRadius
                        });
                    }
                    else
                    {
                        // Rapid rotating 16-orb vortex (2 staggered high-density rings)
                        FireOrbRing(16, baseDeg, 10.2f, 19f * _damageScale, BossOrbRadius);
                        _pendingBarrages.Add(new DelayedBarrage
                        {
                            Remaining = 0.34f,
                            OrbCount = 16,
                            BaseAngleDeg = baseDeg + 11.25f,
                            OrbSpeed = 10.8f,
                            OrbDamage = 19f * _damageScale,
                            OrbRadius = BossOrbRadius
                        });
                    }
                    break;

                case EnemyType.BossEclipse:
                    if (!isPhase2)
                    {
                        // Relentless twin spiral bullet-hell (3 staggered 12-orb bursts)
                        FireOrbRing(12, baseDeg, 10.4f, 20f * _damageScale, BossOrbRadius);
                        _pendingBarrages.Add(new DelayedBarrage
                        {
                            Remaining = 0.22f,
                            OrbCount = 12,
                            BaseAngleDeg = baseDeg + 14f,
                            OrbSpeed = 10.8f,
                            OrbDamage = 20f * _damageScale,
                            OrbRadius = BossOrbRadius
                        });
                        _pendingBarrages.Add(new DelayedBarrage
                        {
                            Remaining = 0.44f,
                            OrbCount = 12,
                            BaseAngleDeg = baseDeg - 14f,
                            OrbSpeed = 11.2f,
                            OrbDamage = 20f * _damageScale,
                            OrbRadius = BossOrbRadius
                        });
                    }
                    else
                    {
                        // 20-orb Eclipse Ring + fast counter-spun 14-orb inner ring
                        FireOrbRing(20, baseDeg, 10.2f, 22f * _damageScale, BossOrbRadius);
                        _pendingBarrages.Add(new DelayedBarrage
                        {
                            Remaining = 0.36f,
                            OrbCount = 14,
                            BaseAngleDeg = baseDeg + 9f,
                            OrbSpeed = 12.0f,
                            OrbDamage = 22f * _damageScale,
                            OrbRadius = BossOrbRadius
                        });
                    }
                    break;

                default:
                    FireOrbRing(12, baseDeg, 9.2f, 16f * _damageScale, BossOrbRadius);
                    break;
            }
        }

        private void FireOrbRing(int orbCount, float baseAngleDeg, float speed, float damage, float radius)
        {
            if (WeaponSystem.Instance == null || orbCount <= 0)
            {
                return;
            }

            float angleStep = 360f / orbCount;
            Vector3 origin = transform.position + Vector3.up * 1.45f;

            for (int i = 0; i < orbCount; i++)
            {
                float rad = (baseAngleDeg + i * angleStep) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                WeaponSystem.Instance.SpawnEnemyProjectile(
                    origin + dir * 0.75f,
                    dir,
                    speed,
                    damage,
                    radius,
                    true
                );
            }

            GameEvents.RaisePlaySfx(SfxType.BoltCast, 1.2f);
            GameEvents.RaiseCameraShake(0.24f, 0.16f);
        }

        private void LaunchBossSlamPattern(PlayerController player, bool isPhase2)
        {
            switch (Type)
            {
                case EnemyType.BossMalakor:
                    SpawnBossTelegraphSlam(player.transform.position, 4.8f, 1.20f, 30f * _damageScale, false);
                    if (isPhase2)
                    {
                        // Double consecutive telegraphed slams!
                        _queuedSlams.Add(new QueuedSlamSpawn
                        {
                            Remaining = 0.62f,
                            Radius = 4.8f,
                            Windup = 1.12f,
                            Damage = 32f * _damageScale,
                            IsDarkLightning = false,
                            OffsetAroundPlayer = false
                        });
                    }
                    break;

                case EnemyType.BossVaelor:
                    if (!isPhase2)
                    {
                        SpawnBossTelegraphSlam(player.transform.position, 4.6f, 1.12f, 32f * _damageScale, false);
                    }
                    else
                    {
                        // Triple chained telegraphed slams tracking player!
                        SpawnBossTelegraphSlam(player.transform.position, 4.4f, 1.05f, 34f * _damageScale, false);
                        _queuedSlams.Add(new QueuedSlamSpawn
                        {
                            Remaining = 0.48f,
                            Radius = 4.4f,
                            Windup = 1.05f,
                            Damage = 34f * _damageScale,
                            IsDarkLightning = false,
                            OffsetAroundPlayer = false
                        });
                        _queuedSlams.Add(new QueuedSlamSpawn
                        {
                            Remaining = 0.96f,
                            Radius = 4.4f,
                            Windup = 1.05f,
                            Damage = 34f * _damageScale,
                            IsDarkLightning = false,
                            OffsetAroundPlayer = false
                        });
                    }
                    break;

                case EnemyType.BossEclipse:
                    if (!isPhase2)
                    {
                        SpawnBossTelegraphSlam(player.transform.position, 4.6f, 1.00f, 36f * _damageScale, false);
                    }
                    else
                    {
                        // Triple rapid cataclysm slams!
                        SpawnBossTelegraphSlam(player.transform.position, 4.5f, 0.95f, 38f * _damageScale, false);
                        _queuedSlams.Add(new QueuedSlamSpawn
                        {
                            Remaining = 0.42f,
                            Radius = 4.5f,
                            Windup = 0.95f,
                            Damage = 38f * _damageScale,
                            IsDarkLightning = false,
                            OffsetAroundPlayer = false
                        });
                        _queuedSlams.Add(new QueuedSlamSpawn
                        {
                            Remaining = 0.84f,
                            Radius = 4.5f,
                            Windup = 0.95f,
                            Damage = 38f * _damageScale,
                            IsDarkLightning = false,
                            OffsetAroundPlayer = false
                        });
                    }
                    break;

                default:
                    SpawnBossTelegraphSlam(player.transform.position, 4.6f, 1.20f, 30f * _damageScale, false);
                    break;
            }
        }

        private void LaunchEclipseDarkLightning(PlayerController player, bool isPhase2)
        {
            if (player == null)
            {
                return;
            }

            // First bolt targets directly near player; subsequent bolts bracket movement
            SpawnBossTelegraphSlam(player.transform.position, 2.35f, 0.92f, 26f * _damageScale, true);

            _queuedSlams.Add(new QueuedSlamSpawn
            {
                Remaining = 0.24f,
                Radius = 2.35f,
                Windup = 0.90f,
                Damage = 26f * _damageScale,
                IsDarkLightning = true,
                OffsetAroundPlayer = true
            });

            if (isPhase2)
            {
                _queuedSlams.Add(new QueuedSlamSpawn
                {
                    Remaining = 0.48f,
                    Radius = 2.45f,
                    Windup = 0.88f,
                    Damage = 28f * _damageScale,
                    IsDarkLightning = true,
                    OffsetAroundPlayer = true
                });
            }
        }

        private void SpawnBossTelegraphSlam(Vector3 targetPos, float radius, float windup, float damage, bool isDarkLightning)
        {
            Vector3 groundPos = new Vector3(targetPos.x, 0.02f, targetPos.z);
            if (GothicArenaBuilder.Instance != null)
            {
                groundPos = GothicArenaBuilder.Instance.ClampToArena(groundPos, 0.5f);
                groundPos.y = 0.02f;
            }

            Color telegraphCol = isDarkLightning
                ? MaterialPalette.PortalVioletColor
                : (Type == EnemyType.BossVaelor ? MaterialPalette.BrimstoneOrangeColor : MaterialPalette.BloodGlowColor);

            GameObject telegraph = null;
            if (VFXManager.Instance != null)
            {
                telegraph = VFXManager.Instance.SpawnTelegraphCircle(groundPos, radius, windup, telegraphCol);
            }

            _pendingSlams.Add(new PendingSlam
            {
                Position = groundPos,
                Radius = radius,
                Remaining = windup,
                Damage = damage,
                IsDarkLightning = isDarkLightning,
                Telegraph = telegraph
            });
        }

        private void TickPendingSlams(PlayerController player, Vector3 fallbackDir, float dt)
        {
            for (int i = _pendingSlams.Count - 1; i >= 0; i--)
            {
                PendingSlam slam = _pendingSlams[i];
                slam.Remaining -= dt;
                if (slam.Remaining <= 0f)
                {
                    _pendingSlams.RemoveAt(i);
                    ExecuteSlamOrDarkLightning(slam, player, fallbackDir);
                }
                else
                {
                    _pendingSlams[i] = slam;
                }
            }
        }

        private void TickQueuedSlamSpawns(PlayerController player, float dt)
        {
            for (int i = _queuedSlams.Count - 1; i >= 0; i--)
            {
                QueuedSlamSpawn q = _queuedSlams[i];
                q.Remaining -= dt;
                if (q.Remaining <= 0f)
                {
                    _queuedSlams.RemoveAt(i);
                    if (player != null && !player.IsDead)
                    {
                        Vector3 pos = player.transform.position;
                        if (q.OffsetAroundPlayer)
                        {
                            float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                            float dist = UnityEngine.Random.Range(1.2f, 3.8f);
                            pos += new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
                        }
                        SpawnBossTelegraphSlam(pos, q.Radius, q.Windup, q.Damage, q.IsDarkLightning);
                    }
                }
                else
                {
                    _queuedSlams[i] = q;
                }
            }
        }

        private void TickPendingBarrages(float dt)
        {
            for (int i = _pendingBarrages.Count - 1; i >= 0; i--)
            {
                DelayedBarrage b = _pendingBarrages[i];
                b.Remaining -= dt;
                if (b.Remaining <= 0f)
                {
                    _pendingBarrages.RemoveAt(i);
                    FireOrbRing(b.OrbCount, b.BaseAngleDeg, b.OrbSpeed, b.OrbDamage, b.OrbRadius);
                }
                else
                {
                    _pendingBarrages[i] = b;
                }
            }
        }

        private void ExecuteSlamOrDarkLightning(PendingSlam slam, PlayerController player, Vector3 fallbackDir)
        {
            if (slam.IsDarkLightning)
            {
                if (VFXManager.Instance != null)
                {
                    VFXManager.Instance.SpawnLightningBolt(slam.Position + Vector3.up * 17f, slam.Position, slam.Radius);
                }
                else
                {
                    GameEvents.RaiseSpawnVfx(VfxType.LightningStrike, slam.Position, Quaternion.identity, slam.Radius);
                }
                GameEvents.RaisePlaySfx(SfxType.Lightning, 1.0f);
                GameEvents.RaiseArenaLightningFlash(0.45f, MaterialPalette.PortalVioletColor);
                GameEvents.RaiseCameraShake(0.32f, 0.22f);
            }
            else
            {
                GameEvents.RaiseSpawnVfx(VfxType.BossSlamExplosion, slam.Position, Quaternion.identity, slam.Radius);
                GameEvents.RaisePlaySfx(SfxType.BossSlam, 1.15f);
                GameEvents.RaisePlaySfx(SfxType.Lightning, 0.90f);
                Color flashCol = Type == EnemyType.BossVaelor ? MaterialPalette.BrimstoneOrangeColor : MaterialPalette.BloodGlowColor;
                GameEvents.RaiseArenaLightningFlash(0.60f, flashCol);
                GameEvents.RaiseCameraFovPunch(-2.0f, 0.26f);
                GameEvents.RaiseHitstopRequested(0.040f);
                GameEvents.RaiseCameraShake(0.52f, 0.34f);
            }

            if (player == null || player.IsDead)
            {
                return;
            }

            float dx = player.transform.position.x - slam.Position.x;
            float dz = player.transform.position.z - slam.Position.z;
            if (dx * dx + dz * dz <= slam.Radius * slam.Radius)
            {
                Vector3 pushDir = new Vector3(dx, 0f, dz);
                if (pushDir.sqrMagnitude < 0.001f)
                {
                    pushDir = fallbackDir;
                }
                player.ReceiveHit(slam.Damage, pushDir.normalized);
            }
        }

        // =====================================================================
        // VISUAL STATUS TINTS & ELITE DECORATION
        // =====================================================================

        private void CacheStatusRenderers()
        {
            Renderer[] all = GetComponentsInChildren<Renderer>(true);
            List<Renderer> list = new List<Renderer>(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                Renderer r = all[i];
                if (r == null) continue;
                if (r.gameObject.name.Contains("ShadowDecal")) continue;
                if (r.gameObject.name.Contains("AuraRing")) continue;
                if (r is ParticleSystemRenderer) continue;
                list.Add(r);
            }
            _statusRenderers = list.ToArray();
            _statusPropBlock = new MaterialPropertyBlock();
        }

        private void BuildEliteVisualExtras()
        {
            MaterialPalette.Initialize();

            // Pulsing gilded aura ring around feet
            _eliteRingGo = new GameObject("EliteAuraRing");
            _eliteRingGo.transform.SetParent(transform, false);
            _eliteRingGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);

            MeshFilter ringMf = _eliteRingGo.AddComponent<MeshFilter>();
            float localInner = Mathf.Max(0.45f, _config.CollisionRadius * 0.95f);
            float localOuter = localInner + 0.26f;
            ringMf.sharedMesh = ProceduralMeshFactory.CreateRingMesh(localInner, localOuter, 24);

            MeshRenderer ringMr = _eliteRingGo.AddComponent<MeshRenderer>();
            Color goldHdr = new Color(
                MaterialPalette.HolyGoldColor.r * 1.65f,
                MaterialPalette.HolyGoldColor.g * 1.65f,
                MaterialPalette.HolyGoldColor.b * 1.55f,
                0.85f
            );
            _eliteRingMat = MaterialPalette.CreateTransparentSolidMaterial(goldHdr, true);
            _eliteRingMat.renderQueue = 3000;
            ringMr.sharedMaterial = _eliteRingMat;
            ringMr.shadowCastingMode = ShadowCastingMode.Off;
            ringMr.receiveShadows = false;

            // Floating gilded crown crystal above the Elite's head
            GameObject crownGo = new GameObject("EliteGoldCrown");
            crownGo.transform.SetParent(transform, false);
            crownGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            MeshFilter crownMf = crownGo.AddComponent<MeshFilter>();
            crownMf.sharedMesh = ProceduralMeshFactory.CreateCrystalMesh(0.22f, 0.52f, 6);
            MeshRenderer crownMr = crownGo.AddComponent<MeshRenderer>();
            crownMr.sharedMaterial = MaterialPalette.GoldChestTrim != null
                ? MaterialPalette.GoldChestTrim
                : MaterialPalette.HolyGoldGlow;
            crownMr.shadowCastingMode = ShadowCastingMode.Off;
            crownMr.receiveShadows = false;
            _eliteCrownTransform = crownGo.transform;
        }

        private void EnsureFreezeCrystalVisual(bool active)
        {
            if (!active)
            {
                if (_freezeCrystalGo != null)
                {
                    _freezeCrystalGo.SetActive(false);
                }
                return;
            }

            if (_freezeCrystalGo == null)
            {
                _freezeCrystalGo = new GameObject("FreezeIcePrism");
                _freezeCrystalGo.transform.SetParent(transform, false);
                _freezeCrystalGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);

                MeshFilter mf = _freezeCrystalGo.AddComponent<MeshFilter>();
                float r = Mathf.Max(0.55f, _config.CollisionRadius * 1.15f);
                mf.sharedMesh = ProceduralMeshFactory.CreateCrystalMesh(r, IsBoss ? 3.2f : 1.9f, 6);

                MeshRenderer mr = _freezeCrystalGo.AddComponent<MeshRenderer>();
                Color iceTint = new Color(
                    MaterialPalette.FrostIceColor.r * 1.35f,
                    MaterialPalette.FrostIceColor.g * 1.35f,
                    MaterialPalette.FrostIceColor.b * 1.45f,
                    0.52f
                );
                _freezeCrystalMat = MaterialPalette.CreateTransparentSolidMaterial(iceTint, true);
                _freezeCrystalMat.renderQueue = 3004;
                mr.sharedMaterial = _freezeCrystalMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            _freezeCrystalGo.SetActive(true);
        }

        private void RefreshStatusTintVisuals()
        {
            StatusTintState desired = StatusTintState.None;
            if (_freezeRemaining > 0f)
            {
                desired = StatusTintState.FrozenCyan;
            }
            else if (_charmRemaining > 0f)
            {
                desired = StatusTintState.CharmedMagenta;
            }
            else if (_slowRemaining > 0f)
            {
                desired = StatusTintState.SlowIce;
            }
            else if (IsElite)
            {
                desired = StatusTintState.EliteGold;
            }

            if (desired == _appliedTint)
            {
                return;
            }

            _appliedTint = desired;
            if (_statusRenderers == null || _statusPropBlock == null)
            {
                return;
            }

            if (desired == StatusTintState.None)
            {
                for (int i = 0; i < _statusRenderers.Length; i++)
                {
                    if (_statusRenderers[i] != null)
                    {
                        _statusRenderers[i].SetPropertyBlock(null);
                    }
                }
                return;
            }

            _statusPropBlock.Clear();
            switch (desired)
            {
                case StatusTintState.FrozenCyan:
                    _statusPropBlock.SetColor("_Color", Color.Lerp(Color.white, MaterialPalette.FrostIceColor, 0.72f));
                    _statusPropBlock.SetColor("_EmissionColor", MaterialPalette.FrostIceColor * 1.35f);
                    break;
                case StatusTintState.CharmedMagenta:
                    _statusPropBlock.SetColor("_EmissionColor", MaterialPalette.LustMagentaColor * 1.15f);
                    break;
                case StatusTintState.SlowIce:
                    _statusPropBlock.SetColor("_EmissionColor", MaterialPalette.FrostIceColor * 0.45f);
                    break;
                case StatusTintState.EliteGold:
                    _statusPropBlock.SetColor("_EmissionColor", MaterialPalette.HolyGoldColor * 0.42f);
                    break;
            }

            for (int i = 0; i < _statusRenderers.Length; i++)
            {
                if (_statusRenderers[i] != null)
                {
                    _statusRenderers[i].SetPropertyBlock(_statusPropBlock);
                }
            }
        }

        // =====================================================================
        // SEPARATION, OBSTACLE AVOIDANCE & CONTACT DAMAGE
        // =====================================================================

        private Vector3 ComputeSeparationVector()
        {
            if (IsBoss || WaveDirector.Instance == null)
            {
                return Vector3.zero;
            }

            IReadOnlyList<EnemyController> enemies = WaveDirector.Instance.ActiveEnemies;
            Vector3 myPos = transform.position;
            Vector3 sep = Vector3.zero;
            int neighbors = 0;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController other = enemies[i];
                if (other == null || other == this || other.IsDead)
                {
                    continue;
                }

                float minDist = CollisionRadius + other.CollisionRadius + 0.15f;
                float dx = myPos.x - other.transform.position.x;
                if (Mathf.Abs(dx) > minDist)
                {
                    continue;
                }

                float dz = myPos.z - other.transform.position.z;
                if (Mathf.Abs(dz) > minDist)
                {
                    continue;
                }

                float sqr = dx * dx + dz * dz;
                if (sqr < minDist * minDist)
                {
                    if (sqr > 0.0001f)
                    {
                        float d = Mathf.Sqrt(sqr);
                        float weight = (minDist - d) / minDist;
                        sep.x += (dx / d) * weight;
                        sep.z += (dz / d) * weight;
                    }
                    else
                    {
                        sep.x += UnityEngine.Random.Range(-0.5f, 0.5f);
                        sep.z += UnityEngine.Random.Range(-0.5f, 0.5f);
                    }

                    neighbors++;
                    if (neighbors >= 6)
                    {
                        break;
                    }
                }
            }

            if (neighbors > 0)
            {
                return sep * SeparationStrength;
            }

            return Vector3.zero;
        }

        private Vector3 ComputeObstacleAvoidance(Vector3 desiredDir)
        {
            if (desiredDir.sqrMagnitude < 0.001f || GothicArenaBuilder.Instance == null)
            {
                return Vector3.zero;
            }

            IReadOnlyList<ArenaObstacle> obstacles = GothicArenaBuilder.Instance.Obstacles;
            if (obstacles == null || obstacles.Count == 0)
            {
                return Vector3.zero;
            }

            Vector3 myPos = transform.position;
            Vector3 steer = Vector3.zero;

            for (int i = 0; i < obstacles.Count; i++)
            {
                ArenaObstacle obs = obstacles[i];
                float avoidRadius = obs.Radius + CollisionRadius + 1.1f;
                float dx = myPos.x - obs.Position.x;
                float dz = myPos.z - obs.Position.z;
                float sqr = dx * dx + dz * dz;

                if (sqr < avoidRadius * avoidRadius && sqr > 0.0001f)
                {
                    float dist = Mathf.Sqrt(sqr);
                    Vector3 away = new Vector3(dx / dist, 0f, dz / dist);
                    float dot = Vector3.Dot(desiredDir, -away);
                    if (dot > 0f)
                    {
                        Vector3 tangent = new Vector3(-away.z, 0f, away.x);
                        if (Vector3.Dot(tangent, desiredDir) < 0f)
                        {
                            tangent = -tangent;
                        }

                        float urgency = (avoidRadius - dist) / avoidRadius;
                        steer += (tangent * 0.85f + away * 0.45f) * (_moveSpeed * urgency * 1.4f);
                    }
                }
            }

            return steer;
        }

        private void CheckContactDamage(PlayerController player, Vector3 dirToPlayer)
        {
            float dx = player.transform.position.x - transform.position.x;
            float dz = player.transform.position.z - transform.position.z;
            float hitDist = CollisionRadius + player.CollisionRadius;

            if (dx * dx + dz * dz <= hitDist * hitDist)
            {
                player.ReceiveHit(_contactDamage, dirToPlayer);
            }
        }
    }
}
