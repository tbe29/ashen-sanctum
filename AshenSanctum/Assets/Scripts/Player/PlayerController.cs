using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public PlayerStats Stats { get; private set; }
        public ProceduralAnimator Animator { get; private set; }
        public Vector3 FacingDirection { get; private set; }
        public bool IsDashing { get; private set; }
        public bool IsInvulnerable { get; private set; }
        public bool IsDead { get; private set; }
        public float CollisionRadius => 0.55f;

        private const float HitInvulnerabilityDuration = 0.65f;
        private const float DashInvulnerabilityDuration = 0.30f;
        private const float HitKnockbackImpulse = 6.5f;
        private const float KnockbackDecayRate = 43f;
        private const float DashTrailInterval = 0.042f;
        private const float TurnSpeed = 16f;

        private Vector3 _dashDirection;
        private float _dashRemaining;
        private float _dashCooldownRemaining;
        private float _invulnRemaining;
        private float _dashTrailTimer;
        private Vector3 _knockbackVelocity;
        private GameObject _visualRoot;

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
            GameEvents.OnHeroSelected += HandleHeroSelected;
        }

        private void OnDisable()
        {
            GameEvents.OnHeroSelected -= HandleHeroSelected;
        }

        private void OnDestroy()
        {
            GameEvents.OnHeroSelected -= HandleHeroSelected;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleHeroSelected(SinHeroType hero)
        {
            ApplySelectedHero(hero);
        }

        public void Initialize()
        {
            Stats = GetComponent<PlayerStats>();
            if (Stats == null)
            {
                Stats = gameObject.AddComponent<PlayerStats>();
            }

            MetaProgressionManager.Initialize();
            ApplySelectedHero(MetaProgressionManager.SelectedHero);

            FacingDirection = Vector3.forward;
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.LookRotation(FacingDirection, Vector3.up);

            Stats.ResetForNewRun();
        }

        public void ApplySelectedHero(SinHeroType hero)
        {
            if (_visualRoot != null)
            {
                _visualRoot.SetActive(false);
                Destroy(_visualRoot);
                _visualRoot = null;
            }
            else
            {
                // Clean up any pre-existing visual child before spawning the selected Sin Hero
                ProceduralAnimator existingAnim = GetComponentInChildren<ProceduralAnimator>(true);
                if (existingAnim != null && existingAnim.gameObject != gameObject)
                {
                    existingAnim.gameObject.SetActive(false);
                    Destroy(existingAnim.gameObject);
                }
            }

            Animator = null;

            GameObject visual = ProceduralMeshFactory.CreatePlayerVisual(hero, transform);
            _visualRoot = visual;
            if (visual != null)
            {
                Animator = visual.GetComponent<ProceduralAnimator>();
            }
            if (Animator == null && visual != null)
            {
                Animator = visual.GetComponentInChildren<ProceduralAnimator>();
            }

            if (Animator != null)
            {
                Animator.ResetVisualState();
            }

            if (Stats != null)
            {
                Stats.SetHero(hero);
            }
        }

        public void PrepareForNextStage()
        {
            transform.position = Vector3.zero;
            FacingDirection = Vector3.forward;
            transform.rotation = Quaternion.LookRotation(FacingDirection, Vector3.up);

            IsDashing = false;
            _dashDirection = Vector3.forward;
            _dashRemaining = 0f;
            _dashCooldownRemaining = 0f;
            _invulnRemaining = 0.85f;
            IsInvulnerable = true;
            _dashTrailTimer = 0f;
            _knockbackVelocity = Vector3.zero;
            MobileInputBridge.Reset();

            if (Stats != null)
            {
                Stats.Heal(Stats.MaxHealth * 0.35f);
                GameEvents.RaisePlayerDashCooldownChanged(0f, Stats.DashCooldown);
            }

            if (Animator != null)
            {
                Animator.SetDashVisual(false);
                Animator.SetInvulnerableBlink(false);
                Animator.SetMoveSpeedRatio(0f);
            }
        }

        public void ResetForNewRun()
        {
            transform.position = Vector3.zero;
            FacingDirection = Vector3.forward;
            transform.rotation = Quaternion.LookRotation(FacingDirection, Vector3.up);

            IsDead = false;
            IsDashing = false;
            IsInvulnerable = false;

            _dashDirection = Vector3.forward;
            _dashRemaining = 0f;
            _dashCooldownRemaining = 0f;
            _invulnRemaining = 0f;
            _dashTrailTimer = 0f;
            _knockbackVelocity = Vector3.zero;
            MobileInputBridge.Reset();

            if (Stats != null)
            {
                Stats.ResetForNewRun();
                GameEvents.RaisePlayerDashCooldownChanged(0f, Stats.DashCooldown);
            }

            if (Animator != null)
            {
                Animator.ResetVisualState();
            }
        }

        public void ReceiveHit(float damage, Vector3 knockbackDir)
        {
            if (IsInvulnerable || IsDead || GameManager.Instance == null || !GameManager.Instance.IsPlaying || GameManager.Instance.IsBossDefeated)
            {
                return;
            }

            _invulnRemaining = HitInvulnerabilityDuration;
            IsInvulnerable = true;

            // Pride's Sovereign Will grants knockback immunity while at/above 85% HP
            if (Stats == null || !Stats.HasFullHpKnockbackImmunity)
            {
                knockbackDir.y = 0f;
                if (knockbackDir.sqrMagnitude > 0.001f)
                {
                    _knockbackVelocity = knockbackDir.normalized * HitKnockbackImpulse;
                }
            }

            if (Animator != null)
            {
                Animator.TriggerHitFlash(0.14f);
                Animator.SetInvulnerableBlink(true);
            }

            GameEvents.RaisePlaySfx(SfxType.PlayerHurt, 1f);
            GameEvents.RaiseCameraShake(0.32f, 0.2f);

            int displayDamage = Mathf.Max(1, Mathf.RoundToInt(damage));
            GameEvents.RaiseSpawnFloatingText(
                transform.position + Vector3.up * 2.1f,
                "-" + displayDamage,
                MaterialPalette.BloodGlowColor,
                true
            );

            if (Stats != null)
            {
                Stats.TakeDamage(damage);
                if (Stats.CurrentHealth <= 0f)
                {
                    IsDead = true;
                    IsDashing = false;
                    if (Animator != null)
                    {
                        Animator.SetMoveSpeedRatio(0f);
                        Animator.SetDashVisual(false);
                        Animator.SetInvulnerableBlink(false);
                    }
                }
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying || IsDead)
            {
                if (Animator != null && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Title)
                {
                    Animator.SetMoveSpeedRatio(0f);
                }
                return;
            }

            float dt = Time.deltaTime;
            UpdateTimers(dt);

            Vector3 moveInput = ReadPlanarMoveInput();
            HandleDashInput(moveInput);
            UpdateMovementAndRotation(moveInput, dt);
        }

        private void UpdateTimers(float dt)
        {
            if (_invulnRemaining > 0f)
            {
                _invulnRemaining -= dt;
                if (_invulnRemaining <= 0f)
                {
                    _invulnRemaining = 0f;
                    IsInvulnerable = false;
                    if (Animator != null)
                    {
                        Animator.SetInvulnerableBlink(false);
                    }
                }
            }

            if (_dashCooldownRemaining > 0f)
            {
                float maxCd = Stats != null ? Stats.DashCooldown : 2.6f;
                _dashCooldownRemaining = Mathf.Min(_dashCooldownRemaining, maxCd);
                _dashCooldownRemaining = Mathf.Max(0f, _dashCooldownRemaining - dt);
                GameEvents.RaisePlayerDashCooldownChanged(_dashCooldownRemaining, maxCd);
            }
        }

        private Vector3 ReadPlanarMoveInput()
        {
            float rawX = 0f;
            float rawZ = 0f;

            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) rawX += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) rawX -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) rawZ += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) rawZ -= 1f;

            Vector2 touchAxis = MobileInputBridge.MoveAxis;
            rawX += touchAxis.x;
            rawZ += touchAxis.y;

            Vector2 planar = Vector2.ClampMagnitude(new Vector2(rawX, rawZ), 1f);
            if (planar.sqrMagnitude < 0.0001f)
            {
                return Vector3.zero;
            }

            Vector3 camForward = Vector3.forward;
            Vector3 camRight = Vector3.right;

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                camForward = mainCam.transform.forward;
                camForward.y = 0f;
                if (camForward.sqrMagnitude > 0.001f)
                {
                    camForward.Normalize();
                }
                else
                {
                    camForward = Vector3.forward;
                }

                camRight = mainCam.transform.right;
                camRight.y = 0f;
                if (camRight.sqrMagnitude > 0.001f)
                {
                    camRight.Normalize();
                }
                else
                {
                    camRight = Vector3.right;
                }
            }

            return camForward * planar.y + camRight * planar.x;
        }

        private void HandleDashInput(Vector3 moveInput)
        {
            bool mobileDash = MobileInputBridge.ConsumeDashRequest();

            bool dashPressed = Input.GetKeyDown(KeyCode.Space)
                || Input.GetKeyDown(KeyCode.LeftShift)
                || Input.GetKeyDown(KeyCode.RightShift)
                || mobileDash;

            if (IsDashing || _dashCooldownRemaining > 0f || !dashPressed)
            {
                return;
            }

            _dashDirection = moveInput.sqrMagnitude > 0.001f ? moveInput : FacingDirection;
            if (_dashDirection.sqrMagnitude < 0.01f)
            {
                _dashDirection = Vector3.forward;
            }
            _dashDirection.Normalize();

            FacingDirection = _dashDirection;
            transform.rotation = Quaternion.LookRotation(FacingDirection, Vector3.up);

            IsDashing = true;
            _dashRemaining = Stats != null ? Stats.DashDuration : 0.22f;
            float cooldown = Stats != null ? Stats.DashCooldown : 2.6f;
            _dashCooldownRemaining = cooldown;

            _invulnRemaining = Mathf.Max(_invulnRemaining, DashInvulnerabilityDuration);
            IsInvulnerable = true;
            _dashTrailTimer = DashTrailInterval;
            _knockbackVelocity = Vector3.zero;

            if (Animator != null)
            {
                Animator.SetDashVisual(true);
            }

            Quaternion dashRot = Quaternion.LookRotation(_dashDirection, Vector3.up);
            GameEvents.RaisePlaySfx(SfxType.Dash, 1f);
            GameEvents.RaiseSpawnVfx(
                VfxType.DashShockwave,
                transform.position + Vector3.up * 0.6f,
                dashRot,
                1.15f
            );
            GameEvents.RaiseSpawnVfx(
                VfxType.DashTrail,
                transform.position + Vector3.up * 0.8f,
                dashRot,
                1.05f
            );
            GameEvents.RaiseSpawnVfx(
                VfxType.DashAfterimage,
                transform.position,
                transform.rotation,
                1.0f
            );
            GameEvents.RaiseCameraFovPunch(-2.5f, 0.22f);
            GameEvents.RaiseCameraShake(0.14f, 0.12f);
            GameEvents.RaisePlayerDashCooldownChanged(_dashCooldownRemaining, cooldown);
        }

        private void UpdateMovementAndRotation(Vector3 moveInput, float dt)
        {
            Vector3 displacement = Vector3.zero;
            bool dashFinishedThisFrame = false;

            if (IsDashing)
            {
                _dashRemaining -= dt;
                float dashSpeed = Stats != null ? Stats.DashSpeed : 19.5f;
                displacement = _dashDirection * (dashSpeed * dt);

                _dashTrailTimer -= dt;
                if (_dashTrailTimer <= 0f)
                {
                    _dashTrailTimer = DashTrailInterval;
                    GameEvents.RaiseSpawnVfx(
                        VfxType.DashTrail,
                        transform.position + Vector3.up * 0.75f,
                        Quaternion.LookRotation(_dashDirection, Vector3.up),
                        0.9f
                    );
                    GameEvents.RaiseSpawnVfx(
                        VfxType.DashAfterimage,
                        transform.position,
                        transform.rotation,
                        1.0f
                    );
                }

                if (_dashRemaining <= 0f)
                {
                    IsDashing = false;
                    dashFinishedThisFrame = true;
                    if (Animator != null)
                    {
                        Animator.SetDashVisual(false);
                    }
                }
            }
            else
            {
                if (moveInput.sqrMagnitude > 0.001f)
                {
                    float speed = Stats != null ? Stats.MoveSpeed : 6.5f;
                    displacement = moveInput * (speed * dt);
                    FacingDirection = moveInput.normalized;
                }
            }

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

            if (FacingDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(FacingDirection, Vector3.up);
                transform.rotation = IsDashing
                    ? targetRot
                    : Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-TurnSpeed * dt));
            }

            if (dashFinishedThisFrame)
            {
                ReleaseShadowWakePulse();
            }

            if (Animator != null)
            {
                float speedRatio = IsDashing ? 1.5f : Mathf.Clamp01(moveInput.magnitude);
                Animator.SetMoveSpeedRatio(speedRatio);
            }
        }

        private void ReleaseShadowWakePulse()
        {
            Vector3 origin = transform.position;
            Vector3 forward = _dashDirection.sqrMagnitude > 0.001f ? _dashDirection : FacingDirection;
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.forward;
            }

            GameEvents.RaiseSpawnVfx(
                VfxType.DashShockwave,
                origin + Vector3.up * 0.6f,
                Quaternion.LookRotation(forward, Vector3.up),
                0.85f
            );

            if (WaveDirector.Instance == null)
            {
                return;
            }

            float wakeDamage = 4f * (Stats != null ? Stats.GetDynamicDamageMultiplier() : 1f);
            List<EnemyController> nearby = WaveDirector.Instance.FindEnemiesInRadius(origin, 2.1f);
            for (int i = 0; i < nearby.Count; i++)
            {
                EnemyController enemy = nearby[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                Vector3 dir = enemy.transform.position - origin;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.001f)
                {
                    dir = forward;
                }
                else
                {
                    dir.Normalize();
                }

                enemy.TakeDamage(wakeDamage, dir, 6.5f);
                if (Stats != null)
                {
                    Stats.NotifyDamageDealt(wakeDamage);
                }
            }
        }
    }
}
