using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class EnemyController : MonoBehaviour
    {
        public EnemyType Type { get; private set; }
        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float CollisionRadius { get; private set; }
        public bool IsBoss { get; private set; }
        public bool IsDead { get; private set; }

        private const float KnockbackDecayRate = 28f;
        private const float SeparationStrength = 3.6f;
        private const float TurnSpeed = 10f;

        private const float BossSlamRadius = 4.6f;
        private const float BossSlamWindup = 1.25f;
        private const float BossSlamDamage = 30f;
        private const float BossNovaWindup = 0.45f;
        private const float BossNovaOrbSpeed = 8.8f;
        private const float BossNovaOrbDamage = 16f;
        private const float BossNovaOrbRadius = 0.45f;

        private EnemyArchetypeConfig _config;
        private ProceduralAnimator _animator;
        private float _moveSpeed;
        private float _contactDamage;
        private Vector3 _knockbackVelocity;

        // Blood Acolyte state
        private float _rangedTimer;
        private bool _acolyteCasting;
        private float _acolyteCastRemaining;

        // Wraith Stalker state
        private float _flankSign;

        // Boss Lord Malakor state
        private float _novaTimer;
        private bool _novaCasting;
        private float _novaWindupRemaining;
        private float _slamTimer;
        private bool _slamPending;
        private float _slamWindupRemaining;
        private Vector3 _slamTargetPos;
        private GameObject _activeTelegraph;
        private bool _bossEnragedAnnounced;
        private bool _bossFrenzyAnnounced;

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
            IsDead = false;

            _moveSpeed = _config.MoveSpeed * speedMultiplier;
            _contactDamage = _config.ContactDamage * damageMultiplier;
            _knockbackVelocity = Vector3.zero;

            GameObject visual = ProceduralMeshFactory.CreateEnemyVisual(type, transform);
            if (visual != null)
            {
                _animator = visual.GetComponent<ProceduralAnimator>();
            }
            if (_animator == null)
            {
                _animator = GetComponentInChildren<ProceduralAnimator>();
            }

            _rangedTimer = Random.Range(1.2f, 2.2f);
            _acolyteCasting = false;
            _acolyteCastRemaining = 0f;

            _flankSign = Random.value < 0.5f ? 1f : -1f;

            _novaTimer = 3.2f;
            _novaCasting = false;
            _novaWindupRemaining = 0f;
            _slamTimer = 5.4f;
            _slamPending = false;
            _slamWindupRemaining = 0f;
            _activeTelegraph = null;
            _bossEnragedAnnounced = false;
            _bossFrenzyAnnounced = false;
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
            float chance = 0.16f;
            if (PlayerController.Instance != null && PlayerController.Instance.Stats != null)
            {
                PlayerStats stats = PlayerController.Instance.Stats;
                int sealLv = stats.GetRelicLevel(RelicType.ExecutionerSeal);
                float extraDmgBonus = Mathf.Max(0f, stats.DamageMultiplier - (1.0f + 0.18f * sealLv));
                chance += 0.04f * sealLv + extraDmgBonus * 0.25f;
            }
            return Mathf.Clamp(chance, 0.16f, 0.45f);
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

            bool isCrit = false;
            if (allowCrit && !isSplashDamage)
            {
                isCrit = Random.value < CalculateCritChance();
                if (isCrit)
                {
                    amount *= 1.85f;
                }
            }

            int dmgInt = Mathf.Max(1, Mathf.RoundToInt(amount));
            CurrentHealth = Mathf.Max(0f, CurrentHealth - dmgInt);

            if (_animator != null)
            {
                _animator.TriggerHitFlash(isCrit ? 0.12f : 0.09f);
            }

            float kbScale = isCrit ? 1.15f : 1.0f;
            float effectiveKb = knockbackForce * kbScale * (1f - Mathf.Clamp01(_config.KnockbackResistance));
            if (effectiveKb > 0.05f)
            {
                knockbackDir.y = 0f;
                if (knockbackDir.sqrMagnitude > 0.001f)
                {
                    _knockbackVelocity = knockbackDir.normalized * effectiveKb;
                }
            }

            Vector3 hitPos = transform.position + Vector3.up * (IsBoss ? 2.1f : 0.95f);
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

            Vector3 jitter = new Vector3(Random.Range(-0.35f, 0.35f), 0f, Random.Range(-0.25f, 0.25f));
            Vector3 textPos = transform.position + Vector3.up * (IsBoss ? 3.4f : 1.75f) + jitter;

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
            CleanupTelegraph();

            Vector3 deathPos = transform.position;
            GameEvents.RaiseSpawnVfx(
                VfxType.EnemyDeathBurst,
                deathPos + Vector3.up * (IsBoss ? 1.8f : 0.8f),
                Quaternion.identity,
                IsBoss ? 2.8f : 1.0f
            );
            GameEvents.RaisePlaySfx(SfxType.EnemyDeath, IsBoss ? 1.35f : 0.85f);

            if (IsBoss)
            {
                GameEvents.RaiseHitstopRequested(0.12f);
                GameEvents.RaiseArenaLightningFlash(1.0f, MaterialPalette.HolyGoldColor);
                GameEvents.RaiseCameraFovPunch(-3.5f, 0.5f);
                GameEvents.RaiseBossDefeated(_config.DisplayName);
            }
            else if (_config.ExpValue > 0 && WaveDirector.Instance != null)
            {
                WaveDirector.Instance.SpawnExpGem(deathPos, _config.ExpValue, _config.ExpGemTier);
            }

            if (WaveDirector.Instance != null)
            {
                WaveDirector.Instance.NotifyEnemyRemoved(this);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterKill(Type, deathPos, IsBoss);
            }

            bool triggerSoulDetonation = (!IsBoss) && ((killedByCrit && !isSplashDamage) || Type == EnemyType.IronGargoyle);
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
                Type == EnemyType.IronGargoyle ? 1.25f : 1.0f
            );
            GameEvents.RaiseCameraShake(0.24f, 0.16f);

            if (WaveDirector.Instance == null)
            {
                return;
            }

            float baseRefDamage = Type == EnemyType.IronGargoyle
                ? Mathf.Max(killingBlowDamage, MaxHealth * 0.85f)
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
                    float randAngle = Random.Range(0f, Mathf.PI * 2f);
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
            CleanupTelegraph();
            if (WaveDirector.Instance != null)
            {
                WaveDirector.Instance.NotifyEnemyRemoved(this);
            }
        }

        private void CleanupTelegraph()
        {
            if (_activeTelegraph != null)
            {
                Destroy(_activeTelegraph);
                _activeTelegraph = null;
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
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distToPlayer = toPlayer.magnitude;
            Vector3 dirToPlayer = distToPlayer > 0.001f ? (toPlayer / distToPlayer) : Vector3.forward;

            Vector3 desiredMove = Vector3.zero;
            float speedMultiplier = 1f;

            if (IsBoss)
            {
                desiredMove = UpdateBossAI(player, dirToPlayer, dt, out speedMultiplier);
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

            Vector3 separation = ComputeSeparationVector();
            Vector3 obstacleSteer = ComputeObstacleAvoidance(desiredMove);
            Vector3 combinedMove = desiredMove * (_moveSpeed * speedMultiplier) + separation + obstacleSteer;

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

            Vector3 faceDir = (desiredMove.sqrMagnitude > 0.01f && !_acolyteCasting && !_novaCasting)
                ? desiredMove.normalized
                : dirToPlayer;
            if (faceDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(faceDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-TurnSpeed * dt));
            }

            if (_animator != null)
            {
                float animSpeed = desiredMove.sqrMagnitude > 0.01f ? 1f : 0f;
                _animator.SetMoveSpeedRatio(animSpeed);
            }

            CheckContactDamage(player, dirToPlayer);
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

            // Gently strafe at ritual casting distance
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

        private Vector3 UpdateBossAI(PlayerController player, Vector3 dirToPlayer, float dt, out float speedMult)
        {
            bool isEnraged = CurrentHealth <= MaxHealth * 0.5f;
            if (isEnraged && !_bossEnragedAnnounced)
            {
                _bossEnragedAnnounced = true;
                GameEvents.RaiseBannerAnnouncement("MALAKOR ENRAGES — CRIMSON ECLIPSE SURGES!", 3.2f);
                GameEvents.RaiseCameraShake(0.45f, 0.35f);
            }

            bool isBloodFrenzy = GameManager.Instance != null && GameManager.Instance.ElapsedRunTime >= 300f;
            if (isBloodFrenzy && !_bossFrenzyAnnounced)
            {
                _bossFrenzyAnnounced = true;
                GameEvents.RaiseBannerAnnouncement("BLOOD FRENZY — THE ARCHON ASCENDS!", 3.2f);
            }

            speedMult = isBloodFrenzy ? 1.25f : 1.0f;
            float cdMult = isBloodFrenzy ? 0.80f : 1.0f;

            // Update active Ashen Cataclysm Slam countdown
            if (_slamPending)
            {
                _slamWindupRemaining -= dt;
                if (_slamWindupRemaining <= 0f)
                {
                    _slamPending = false;
                    _activeTelegraph = null;
                    ExecuteBossSlamExplosion(player, dirToPlayer);
                }
            }

            // Update Crimson Eclipse Nova cast windup
            if (_novaCasting)
            {
                _novaWindupRemaining -= dt;
                if (_novaWindupRemaining <= 0f)
                {
                    _novaCasting = false;
                    ExecuteBossEclipseNova(isEnraged);
                }
                return Vector3.zero;
            }

            _novaTimer -= dt;
            _slamTimer -= dt;

            if (_novaTimer <= 0f)
            {
                _novaCasting = true;
                _novaWindupRemaining = BossNovaWindup;
                _novaTimer = (isEnraged ? 4.0f : 5.5f) * cdMult;
                if (_animator != null)
                {
                    _animator.TriggerAttackSwing(BossNovaWindup);
                }
                return Vector3.zero;
            }

            if (!_slamPending && _slamTimer <= 0f)
            {
                _slamPending = true;
                _slamWindupRemaining = BossSlamWindup;
                _slamTimer = (isEnraged ? 5.5f : 7.5f) * cdMult;
                _slamTargetPos = new Vector3(player.transform.position.x, 0.02f, player.transform.position.z);

                if (VFXManager.Instance != null)
                {
                    _activeTelegraph = VFXManager.Instance.SpawnTelegraphCircle(
                        _slamTargetPos,
                        BossSlamRadius,
                        BossSlamWindup,
                        MaterialPalette.BloodGlowColor
                    );
                }

                if (_animator != null)
                {
                    _animator.TriggerAttackSwing(0.35f);
                }
            }

            return dirToPlayer;
        }

        private void ExecuteBossEclipseNova(bool isEnraged)
        {
            if (WeaponSystem.Instance == null)
            {
                return;
            }

            int orbCount = isEnraged ? 14 : 10;
            float angleStep = 360f / orbCount;
            float baseAngle = Random.Range(0f, angleStep);
            Vector3 origin = transform.position + Vector3.up * 1.45f;

            for (int i = 0; i < orbCount; i++)
            {
                float rad = (baseAngle + i * angleStep) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                WeaponSystem.Instance.SpawnEnemyProjectile(
                    origin + dir * 0.7f,
                    dir,
                    BossNovaOrbSpeed,
                    BossNovaOrbDamage,
                    BossNovaOrbRadius,
                    true
                );
            }

            GameEvents.RaisePlaySfx(SfxType.BoltCast, 1.25f);
            GameEvents.RaiseCameraShake(0.28f, 0.2f);
        }

        private void ExecuteBossSlamExplosion(PlayerController player, Vector3 fallbackDir)
        {
            GameEvents.RaiseSpawnVfx(VfxType.BossSlamExplosion, _slamTargetPos, Quaternion.identity, BossSlamRadius);
            GameEvents.RaisePlaySfx(SfxType.BossSlam, 1.15f);
            GameEvents.RaisePlaySfx(SfxType.Lightning, 0.95f);
            GameEvents.RaiseArenaLightningFlash(0.65f, MaterialPalette.BloodGlowColor);
            GameEvents.RaiseCameraFovPunch(-2.2f, 0.28f);
            GameEvents.RaiseHitstopRequested(0.045f);
            GameEvents.RaiseCameraShake(0.55f, 0.35f);

            if (player == null || player.IsDead)
            {
                return;
            }

            float dx = player.transform.position.x - _slamTargetPos.x;
            float dz = player.transform.position.z - _slamTargetPos.z;
            if (dx * dx + dz * dz <= BossSlamRadius * BossSlamRadius)
            {
                Vector3 pushDir = new Vector3(dx, 0f, dz);
                if (pushDir.sqrMagnitude < 0.001f)
                {
                    pushDir = fallbackDir;
                }
                player.ReceiveHit(BossSlamDamage, pushDir.normalized);
            }
        }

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
                        sep.x += Random.Range(-0.5f, 0.5f);
                        sep.z += Random.Range(-0.5f, 0.5f);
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
                        // Tangential slide around pillar so enemies flow smoothly around obstacles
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
