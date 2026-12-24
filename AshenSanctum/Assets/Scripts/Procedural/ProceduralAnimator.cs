using System.Collections.Generic;
using UnityEngine;

namespace AshenSanctum
{
    /// <summary>
    /// Procedural articulated animation controller for all characters, enemies, bosses, and floating gems.
    /// Zero material allocations during hit-flashes (uses cached sharedMaterials arrays).
    /// </summary>
    public class ProceduralAnimator : MonoBehaviour
    {
        public ProceduralAnimStyle Style { get; set; }
        public Transform BodyRoot { get; set; }
        public Transform HeadPivot { get; set; }
        public Transform LeftArmPivot { get; set; }
        public Transform RightArmPivot { get; set; }
        public Transform LeftLegPivot { get; set; }
        public Transform RightLegPivot { get; set; }
        public Transform WeaponPivot { get; set; }
        public Transform CloakOrWingsPivot { get; set; }

        private Renderer[] _cachedRenderers;
        private Material[][] _originalSharedMaterials;
        private Material[][] _flashMaterials;
        private bool _renderersCached;

        private Vector3 _baseRootScale = Vector3.one;
        private Vector3 _baseBodyPos;
        private Quaternion _baseBodyRot = Quaternion.identity;
        private Quaternion _baseHeadRot = Quaternion.identity;
        private Quaternion _baseLeftArmRot = Quaternion.identity;
        private Quaternion _baseRightArmRot = Quaternion.identity;
        private Quaternion _baseLeftLegRot = Quaternion.identity;
        private Quaternion _baseRightLegRot = Quaternion.identity;
        private Quaternion _baseWeaponRot = Quaternion.identity;
        private Quaternion _baseCloakRot = Quaternion.identity;
        private bool _pivotsCached;

        private float _moveSpeedRatio;
        private float _smoothedSpeed;
        private float _animTime;
        private float _phaseOffset;

        private float _attackTimer;
        private float _attackDuration = 0.25f;

        private float _hitFlashTimer;
        private bool _isFlashing;
        private float _hitPunchTimer;
        private const float HitPunchDuration = 0.12f;

        private bool _isDashing;
        private bool _isInvulnerableBlink;
        private float _blinkTimer;
        private bool _blinkVisible = true;

        private void Awake()
        {
            _phaseOffset = Random.Range(0f, 6.283185f);
        }

        private void Start()
        {
            if (!_renderersCached)
            {
                CacheRenderers();
            }
        }

        private void OnDisable()
        {
            RestoreOriginalMaterials();
            SetRenderersVisible(true);
            transform.localScale = _baseRootScale;
        }

        public void CacheRenderers()
        {
            MaterialPalette.Initialize();

            _baseRootScale = transform.localScale;
            CachePivotBases();

            Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
            List<Renderer> validList = new List<Renderer>(allRenderers.Length);

            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (r == null) continue;
                if (r.gameObject.name.Contains("ShadowDecal")) continue;
                if (r.gameObject.name.Contains("AuraRing")) continue;
                if (r is ParticleSystemRenderer) continue;

                validList.Add(r);
            }

            _cachedRenderers = validList.ToArray();
            _originalSharedMaterials = new Material[_cachedRenderers.Length][];
            _flashMaterials = new Material[_cachedRenderers.Length][];

            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                Material[] shared = _cachedRenderers[i].sharedMaterials;
                int matCount = shared != null ? shared.Length : 0;
                _originalSharedMaterials[i] = new Material[matCount];
                _flashMaterials[i] = new Material[matCount];

                for (int m = 0; m < matCount; m++)
                {
                    _originalSharedMaterials[i][m] = shared[m];
                    _flashMaterials[i][m] = MaterialPalette.HitFlashWhite;
                }
            }

            _renderersCached = true;
            _isFlashing = false;
        }

        public void SetMoveSpeedRatio(float normalizedSpeed)
        {
            _moveSpeedRatio = Mathf.Clamp01(normalizedSpeed);
        }

        public void TriggerAttackSwing(float duration = 0.25f)
        {
            _attackDuration = Mathf.Max(0.08f, duration);
            _attackTimer = _attackDuration;
        }

        public void TriggerHitFlash(float duration = 0.09f)
        {
            if (!_renderersCached)
            {
                CacheRenderers();
            }

            _hitFlashTimer = Mathf.Max(0.03f, duration);
            _hitPunchTimer = HitPunchDuration;

            if (!_isFlashing && _cachedRenderers != null)
            {
                for (int i = 0; i < _cachedRenderers.Length; i++)
                {
                    if (_cachedRenderers[i] != null)
                    {
                        _cachedRenderers[i].sharedMaterials = _flashMaterials[i];
                    }
                }
                _isFlashing = true;
            }
        }

        public void SetDashVisual(bool isDashing)
        {
            _isDashing = isDashing;
            if (!isDashing && _hitPunchTimer <= 0f)
            {
                transform.localScale = _baseRootScale;
            }
        }

        public void SetInvulnerableBlink(bool isInvulnerable)
        {
            if (_isInvulnerableBlink == isInvulnerable) return;

            _isInvulnerableBlink = isInvulnerable;
            _blinkTimer = 0f;
            if (!isInvulnerable)
            {
                _blinkVisible = true;
                SetRenderersVisible(true);
            }
        }

        public void ResetVisualState()
        {
            _moveSpeedRatio = 0f;
            _smoothedSpeed = 0f;
            _attackTimer = 0f;
            _hitFlashTimer = 0f;
            _hitPunchTimer = 0f;
            _isDashing = false;
            _isInvulnerableBlink = false;
            _blinkTimer = 0f;
            _blinkVisible = true;

            RestoreOriginalMaterials();
            SetRenderersVisible(true);
            transform.localScale = _baseRootScale;
        }

        private void CachePivotBases()
        {
            if (BodyRoot != null)
            {
                _baseBodyPos = BodyRoot.localPosition;
                _baseBodyRot = BodyRoot.localRotation;
            }
            if (HeadPivot != null) _baseHeadRot = HeadPivot.localRotation;
            if (LeftArmPivot != null) _baseLeftArmRot = LeftArmPivot.localRotation;
            if (RightArmPivot != null) _baseRightArmRot = RightArmPivot.localRotation;
            if (LeftLegPivot != null) _baseLeftLegRot = LeftLegPivot.localRotation;
            if (RightLegPivot != null) _baseRightLegRot = RightLegPivot.localRotation;
            if (WeaponPivot != null) _baseWeaponRot = WeaponPivot.localRotation;
            if (CloakOrWingsPivot != null) _baseCloakRot = CloakOrWingsPivot.localRotation;
            _pivotsCached = true;
        }

        private void Update()
        {
            if (!_pivotsCached)
            {
                CachePivotBases();
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _animTime += dt;
            _smoothedSpeed = Mathf.MoveTowards(_smoothedSpeed, _moveSpeedRatio, dt * 8f);

            UpdateHitFlashAndScale(dt);
            UpdateInvulnerableBlink(dt);
            UpdateStyleAnimation(dt);
        }

        private void UpdateHitFlashAndScale(float dt)
        {
            if (_isFlashing)
            {
                _hitFlashTimer -= dt;
                if (_hitFlashTimer <= 0f)
                {
                    RestoreOriginalMaterials();
                }
            }

            Vector3 targetScale = _baseRootScale;

            if (_isDashing)
            {
                targetScale = new Vector3(
                    _baseRootScale.x * 0.86f,
                    _baseRootScale.y * 0.94f,
                    _baseRootScale.z * 1.24f);
            }

            if (_hitPunchTimer > 0f)
            {
                _hitPunchTimer -= dt;
                float t = Mathf.Clamp01(_hitPunchTimer / HitPunchDuration);
                float punch = Mathf.Sin(t * Mathf.PI) * 0.12f;
                targetScale *= (1f + punch);
            }

            transform.localScale = targetScale;
        }

        private void UpdateInvulnerableBlink(float dt)
        {
            if (!_isInvulnerableBlink) return;

            _blinkTimer += dt;
            bool shouldBeVisible = (Mathf.FloorToInt(_blinkTimer * 16f) % 2) == 0;
            if (shouldBeVisible != _blinkVisible)
            {
                _blinkVisible = shouldBeVisible;
                SetRenderersVisible(_blinkVisible);
            }
        }

        private void UpdateStyleAnimation(float dt)
        {
            float attackProgress = 0f;
            bool attacking = false;
            if (_attackTimer > 0f)
            {
                _attackTimer -= dt;
                attacking = true;
                attackProgress = 1f - Mathf.Clamp01(_attackTimer / _attackDuration);
            }

            float t = _animTime + _phaseOffset;

            switch (Style)
            {
                case ProceduralAnimStyle.HumanoidHero:
                    AnimateHumanoidHero(t, _smoothedSpeed, attacking, attackProgress);
                    break;
                case ProceduralAnimStyle.SkeletonMarch:
                    AnimateSkeletonMarch(t, _smoothedSpeed, attacking, attackProgress);
                    break;
                case ProceduralAnimStyle.GhoulLunge:
                    AnimateGhoulLunge(t, _smoothedSpeed, attacking, attackProgress);
                    break;
                case ProceduralAnimStyle.AcolyteFloat:
                    AnimateAcolyteFloat(t, _smoothedSpeed, attacking, attackProgress);
                    break;
                case ProceduralAnimStyle.GargoyleStomp:
                    AnimateGargoyleStomp(t, _smoothedSpeed, attacking, attackProgress);
                    break;
                case ProceduralAnimStyle.WraithGlide:
                    AnimateWraithGlide(t, _smoothedSpeed, attacking, attackProgress);
                    break;
                case ProceduralAnimStyle.BossArchon:
                    AnimateBossArchon(t, _smoothedSpeed, attacking, attackProgress);
                    break;
                case ProceduralAnimStyle.FloatingCrystal:
                    AnimateFloatingCrystal(t);
                    break;
            }
        }

        private void AnimateHumanoidHero(float t, float spd, bool attacking, float atkT)
        {
            float strideCycle = t * 10.5f;
            float legSin = Mathf.Sin(strideCycle);
            float bounce = Mathf.Abs(legSin) * 0.085f * spd + Mathf.Sin(t * 2.4f) * 0.022f;
            float forwardLean = _isDashing ? 30f : (10f * spd);
            float torsoTwist = attacking ? Mathf.Lerp(-24f, 34f, SmoothSwing(atkT)) : (legSin * 5f * spd);

            if (BodyRoot != null)
            {
                BodyRoot.localPosition = _baseBodyPos + new Vector3(0f, bounce, 0f);
                BodyRoot.localRotation = _baseBodyRot * Quaternion.Euler(forwardLean, torsoTwist, -legSin * 2.5f * spd);
            }

            if (HeadPivot != null)
            {
                float headCounterPitch = -forwardLean * 0.55f + Mathf.Sin(t * 2.4f) * 2.5f;
                HeadPivot.localRotation = _baseHeadRot * Quaternion.Euler(headCounterPitch, -torsoTwist * 0.45f, 0f);
            }

            if (LeftLegPivot != null)
            {
                float angle = _isDashing ? -28f : (legSin * 36f * spd);
                LeftLegPivot.localRotation = _baseLeftLegRot * Quaternion.Euler(angle, 0f, 0f);
            }

            if (RightLegPivot != null)
            {
                float angle = _isDashing ? 24f : (-legSin * 36f * spd);
                RightLegPivot.localRotation = _baseRightLegRot * Quaternion.Euler(angle, 0f, 0f);
            }

            if (LeftArmPivot != null)
            {
                float angle = _isDashing ? 38f : (-legSin * 26f * spd - 6f);
                LeftArmPivot.localRotation = _baseLeftArmRot * Quaternion.Euler(angle, 0f, -8f - spd * 5f);
            }

            if (RightArmPivot != null)
            {
                if (attacking)
                {
                    float s = SmoothSwing(atkT);
                    RightArmPivot.localRotation = _baseRightArmRot * Quaternion.Euler(Mathf.Lerp(-55f, 65f, s), Mathf.Lerp(-45f, 75f, s), 18f);
                }
                else
                {
                    float idleHold = -18f + legSin * 18f * spd;
                    RightArmPivot.localRotation = _baseRightArmRot * Quaternion.Euler(idleHold, 0f, 8f);
                }
            }

            if (WeaponPivot != null)
            {
                if (attacking)
                {
                    float s = SmoothSwing(atkT);
                    WeaponPivot.localRotation = _baseWeaponRot * Quaternion.Euler(Mathf.Lerp(-30f, 55f, s), Mathf.Lerp(-80f, 95f, s), 0f);
                }
                else
                {
                    WeaponPivot.localRotation = _baseWeaponRot * Quaternion.Euler(Mathf.Sin(t * 2.4f) * 3f, 0f, 0f);
                }
            }

            if (CloakOrWingsPivot != null)
            {
                float flare = _isDashing ? 56f : (10f + spd * 26f + Mathf.Sin(t * 7.5f) * (3f + spd * 5f));
                CloakOrWingsPivot.localRotation = _baseCloakRot * Quaternion.Euler(flare, 0f, Mathf.Sin(t * 5.2f) * 4f);
            }
        }

        private void AnimateSkeletonMarch(float t, float spd, bool attacking, float atkT)
        {
            float cycle = t * 8.4f;
            float s = Mathf.Sin(cycle);
            float hop = Mathf.Abs(s) * 0.06f * Mathf.Max(spd, 0.3f);

            if (BodyRoot != null)
            {
                BodyRoot.localPosition = _baseBodyPos + new Vector3(0f, hop, 0f);
                BodyRoot.localRotation = _baseBodyRot * Quaternion.Euler(7f * spd, s * 6f, s * 7.5f);
            }

            if (HeadPivot != null)
            {
                HeadPivot.localRotation = _baseHeadRot * Quaternion.Euler(Mathf.Sin(cycle * 2f) * 4f, Mathf.Sin(t * 3.1f) * 8f, -s * 5f);
            }

            if (LeftLegPivot != null)
                LeftLegPivot.localRotation = _baseLeftLegRot * Quaternion.Euler(s * 30f * Mathf.Max(spd, 0.25f), 0f, 0f);

            if (RightLegPivot != null)
                RightLegPivot.localRotation = _baseRightLegRot * Quaternion.Euler(-s * 30f * Mathf.Max(spd, 0.25f), 0f, 0f);

            if (LeftArmPivot != null)
                LeftArmPivot.localRotation = _baseLeftArmRot * Quaternion.Euler(-22f - s * 16f, 0f, -6f);

            if (RightArmPivot != null)
            {
                float armPitch = attacking ? Mathf.Lerp(-85f, 45f, SmoothSwing(atkT)) : (-42f + s * 14f);
                RightArmPivot.localRotation = _baseRightArmRot * Quaternion.Euler(armPitch, 0f, 8f);
            }

            if (WeaponPivot != null)
            {
                float wPitch = attacking ? Mathf.Lerp(-35f, 55f, SmoothSwing(atkT)) : 0f;
                WeaponPivot.localRotation = _baseWeaponRot * Quaternion.Euler(wPitch, 0f, 0f);
            }
        }

        private void AnimateGhoulLunge(float t, float spd, bool attacking, float atkT)
        {
            float cycle = t * 14.5f;
            float s = Mathf.Sin(cycle);
            float lungeHop = Mathf.Abs(s) * 0.11f;

            if (BodyRoot != null)
            {
                float hunch = 22f + spd * 10f + (attacking ? Mathf.Sin(atkT * Mathf.PI) * 16f : 0f);
                BodyRoot.localPosition = _baseBodyPos + new Vector3(0f, lungeHop, 0f);
                BodyRoot.localRotation = _baseBodyRot * Quaternion.Euler(hunch, s * 9f, s * 6f);
            }

            if (HeadPivot != null)
            {
                HeadPivot.localRotation = _baseHeadRot * Quaternion.Euler(-18f, Mathf.Sin(t * 9f) * 12f, Mathf.Cos(t * 7f) * 6f);
            }

            if (LeftLegPivot != null)
                LeftLegPivot.localRotation = _baseLeftLegRot * Quaternion.Euler(s * 42f, 0f, 0f);

            if (RightLegPivot != null)
                RightLegPivot.localRotation = _baseRightLegRot * Quaternion.Euler(-s * 42f, 0f, 0f);

            float clawBoost = attacking ? Mathf.Sin(atkT * Mathf.PI) * 45f : 0f;
            if (LeftArmPivot != null)
                LeftArmPivot.localRotation = _baseLeftArmRot * Quaternion.Euler(-55f - s * 38f - clawBoost, 0f, -10f);

            if (RightArmPivot != null)
                RightArmPivot.localRotation = _baseRightArmRot * Quaternion.Euler(-55f + s * 38f - clawBoost, 0f, 10f);
        }

        private void AnimateAcolyteFloat(float t, float spd, bool attacking, float atkT)
        {
            float hover = Mathf.Sin(t * 2.9f) * 0.15f;

            if (BodyRoot != null)
            {
                float tilt = spd * 11f - (attacking ? Mathf.Sin(atkT * Mathf.PI) * 12f : 0f);
                BodyRoot.localPosition = _baseBodyPos + new Vector3(0f, hover, 0f);
                BodyRoot.localRotation = _baseBodyRot * Quaternion.Euler(tilt, 0f, Mathf.Sin(t * 2.1f) * 3.5f);
            }

            if (HeadPivot != null)
            {
                HeadPivot.localRotation = _baseHeadRot * Quaternion.Euler(Mathf.Sin(t * 2.9f) * 4f, 0f, 0f);
            }

            float castLift = attacking ? Mathf.Sin(atkT * Mathf.PI) * 58f : 0f;
            if (LeftArmPivot != null)
                LeftArmPivot.localRotation = _baseLeftArmRot * Quaternion.Euler(-28f - castLift * 0.8f + Mathf.Sin(t * 3.4f) * 6f, 0f, -12f);

            if (RightArmPivot != null)
                RightArmPivot.localRotation = _baseRightArmRot * Quaternion.Euler(-38f - castLift + Mathf.Cos(t * 3.4f) * 6f, 0f, 10f);

            if (WeaponPivot != null)
            {
                float staffThrust = attacking ? Mathf.Sin(atkT * Mathf.PI) * 28f : Mathf.Sin(t * 3.0f) * 4f;
                WeaponPivot.localRotation = _baseWeaponRot * Quaternion.Euler(staffThrust, 0f, 0f);
            }

            if (CloakOrWingsPivot != null)
            {
                CloakOrWingsPivot.localRotation = _baseCloakRot * Quaternion.Euler(6f + spd * 14f + Mathf.Sin(t * 4.2f) * 4f, 0f, 0f);
            }
        }

        private void AnimateGargoyleStomp(float t, float spd, bool attacking, float atkT)
        {
            float cycle = t * 5.2f;
            float s = Mathf.Sin(cycle);
            float stompLift = Mathf.Pow(Mathf.Abs(s), 0.7f) * 0.12f * Mathf.Max(spd, 0.2f);

            if (BodyRoot != null)
            {
                float pitch = 8f * spd + (attacking ? Mathf.Sin(atkT * Mathf.PI) * 18f : 0f);
                BodyRoot.localPosition = _baseBodyPos + new Vector3(0f, stompLift, 0f);
                BodyRoot.localRotation = _baseBodyRot * Quaternion.Euler(pitch, s * 6f, s * 7f);
            }

            if (HeadPivot != null)
            {
                HeadPivot.localRotation = _baseHeadRot * Quaternion.Euler(-6f + Mathf.Sin(cycle * 2f) * 3f, -s * 5f, 0f);
            }

            if (LeftLegPivot != null)
                LeftLegPivot.localRotation = _baseLeftLegRot * Quaternion.Euler(s * 24f, 0f, 0f);

            if (RightLegPivot != null)
                RightLegPivot.localRotation = _baseRightLegRot * Quaternion.Euler(-s * 24f, 0f, 0f);

            float slam = attacking ? Mathf.Lerp(-75f, 45f, SmoothSwing(atkT)) : 0f;
            if (LeftArmPivot != null)
                LeftArmPivot.localRotation = _baseLeftArmRot * Quaternion.Euler((attacking ? slam : -s * 20f - 10f), 0f, -14f);

            if (RightArmPivot != null)
                RightArmPivot.localRotation = _baseRightArmRot * Quaternion.Euler((attacking ? slam : s * 20f - 10f), 0f, 14f);

            if (CloakOrWingsPivot != null)
            {
                float wingPump = Mathf.Sin(cycle * 1.5f) * 14f + (attacking ? Mathf.Sin(atkT * Mathf.PI) * 28f : 0f);
                CloakOrWingsPivot.localRotation = _baseCloakRot * Quaternion.Euler(wingPump, 0f, 0f);
            }
        }

        private void AnimateWraithGlide(float t, float spd, bool attacking, float atkT)
        {
            float glideBob = Mathf.Sin(t * 3.6f) * 0.20f;
            float sway = Mathf.Cos(t * 2.4f) * 8f;

            if (BodyRoot != null)
            {
                BodyRoot.localPosition = _baseBodyPos + new Vector3(0f, glideBob, 0f);
                BodyRoot.localRotation = _baseBodyRot * Quaternion.Euler(16f * spd + 6f, 0f, sway);
            }

            if (HeadPivot != null)
            {
                HeadPivot.localRotation = _baseHeadRot * Quaternion.Euler(-10f * spd, Mathf.Sin(t * 3.2f) * 7f, -sway * 0.5f);
            }

            float slashWave = attacking ? Mathf.Lerp(-75f, 70f, SmoothSwing(atkT)) : (Mathf.Sin(t * 5.2f) * 18f);
            if (LeftArmPivot != null)
                LeftArmPivot.localRotation = _baseLeftArmRot * Quaternion.Euler(-35f + slashWave, -22f, -18f);

            if (RightArmPivot != null)
                RightArmPivot.localRotation = _baseRightArmRot * Quaternion.Euler(-35f - slashWave, 22f, 18f);

            if (CloakOrWingsPivot != null)
            {
                CloakOrWingsPivot.localRotation = _baseCloakRot * Quaternion.Euler(18f + spd * 24f + Mathf.Sin(t * 8.5f) * 8f, 0f, Mathf.Sin(t * 6f) * 6f);
            }
        }

        private void AnimateBossArchon(float t, float spd, bool attacking, float atkT)
        {
            float hover = Mathf.Sin(t * 2.2f) * 0.16f + Mathf.Abs(Mathf.Sin(t * 4.4f)) * 0.05f * spd;
            float torsoTwist = attacking ? Mathf.Lerp(-32f, 40f, SmoothSwing(atkT)) : (Mathf.Sin(t * 4.4f) * 4f);

            if (BodyRoot != null)
            {
                BodyRoot.localPosition = _baseBodyPos + new Vector3(0f, hover, 0f);
                BodyRoot.localRotation = _baseBodyRot * Quaternion.Euler(6f * spd, torsoTwist, Mathf.Sin(t * 2.2f) * 2.5f);
            }

            if (HeadPivot != null)
            {
                HeadPivot.localRotation = _baseHeadRot * Quaternion.Euler(Mathf.Sin(t * 2.2f) * 4f, -torsoTwist * 0.5f, 0f);
            }

            if (LeftLegPivot != null)
                LeftLegPivot.localRotation = _baseLeftLegRot * Quaternion.Euler(Mathf.Sin(t * 4.4f) * 16f * spd, 0f, 0f);

            if (RightLegPivot != null)
                RightLegPivot.localRotation = _baseRightLegRot * Quaternion.Euler(-Mathf.Sin(t * 4.4f) * 16f * spd, 0f, 0f);

            if (LeftArmPivot != null)
            {
                float raise = attacking ? Mathf.Sin(atkT * Mathf.PI) * 55f : 0f;
                LeftArmPivot.localRotation = _baseLeftArmRot * Quaternion.Euler(-18f - raise + Mathf.Sin(t * 2.5f) * 5f, 0f, -15f);
            }

            if (RightArmPivot != null)
            {
                if (attacking)
                {
                    float s = SmoothSwing(atkT);
                    RightArmPivot.localRotation = _baseRightArmRot * Quaternion.Euler(Mathf.Lerp(-95f, 60f, s), Mathf.Lerp(-25f, 35f, s), 14f);
                }
                else
                {
                    RightArmPivot.localRotation = _baseRightArmRot * Quaternion.Euler(-22f + Mathf.Cos(t * 2.5f) * 6f, 0f, 12f);
                }
            }

            if (WeaponPivot != null)
            {
                float swing = attacking ? Mathf.Lerp(-45f, 70f, SmoothSwing(atkT)) : Mathf.Sin(t * 2.2f) * 3f;
                WeaponPivot.localRotation = _baseWeaponRot * Quaternion.Euler(swing, 0f, 0f);
            }

            if (CloakOrWingsPivot != null)
            {
                float billow = 14f + spd * 20f + Mathf.Sin(t * 4.6f) * 8f + (attacking ? 18f : 0f);
                CloakOrWingsPivot.localRotation = _baseCloakRot * Quaternion.Euler(billow, 0f, Mathf.Sin(t * 3.1f) * 5f);
            }
        }

        private void AnimateFloatingCrystal(float t)
        {
            Transform target = BodyRoot != null ? BodyRoot : transform;
            if (BodyRoot != null)
            {
                BodyRoot.localPosition = _baseBodyPos + new Vector3(0f, Mathf.Sin(t * 3.4f) * 0.11f, 0f);
                BodyRoot.localRotation = _baseBodyRot * Quaternion.Euler(0f, t * 115f, 0f);
            }
            else
            {
                target.localRotation = Quaternion.Euler(0f, t * 115f, 0f);
            }
        }

        private static float SmoothSwing(float t)
        {
            // Fast windup in first 25%, snappy cleave across remaining 75%
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private void RestoreOriginalMaterials()
        {
            if (!_isFlashing || _cachedRenderers == null || _originalSharedMaterials == null) return;

            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                if (_cachedRenderers[i] != null && _originalSharedMaterials[i] != null)
                {
                    _cachedRenderers[i].sharedMaterials = _originalSharedMaterials[i];
                }
            }

            _isFlashing = false;
        }

        private void SetRenderersVisible(bool visible)
        {
            if (_cachedRenderers == null) return;

            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                if (_cachedRenderers[i] != null)
                {
                    _cachedRenderers[i].enabled = visible;
                }
            }
        }
    }
}
