using UnityEngine;

namespace AshenSanctum
{
    public class IsometricCamera : MonoBehaviour
    {
        public static IsometricCamera Instance { get; private set; }

        public Vector3 Offset = new Vector3(0f, 23f, -17.5f);
        public float FollowSmoothSpeed = 8f;
        public float FieldOfView = 41f;
        public float ClampLimitX = 43f;
        public float ClampLimitZ = 43f;

        private const float TitleOrbitRadius = 24f;
        private const float TitleOrbitHeight = 19.5f;
        private const float TitleOrbitDegreesPerSec = 9f;
        private const float MaxDutchRollDegrees = 1.8f;
        private const float StrongShakeRollThreshold = 0.35f;
        private const float FovSpringStiffness = 260f;
        private const float FovSpringDamping = 24f;

        private Camera _camera;
        private Transform _target;
        private Vector3 _smoothedFocus;
        private float _titleOrbitAngle;

        private float _shakeIntensity;
        private float _shakeDuration;
        private float _shakeRemaining;
        private float _shakeSeed;

        private float _fovOffset;
        private float _fovVelocity;
        private float _fovPunchPeak;
        private float _fovPunchDuration;
        private float _fovPunchRemaining;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            ConfigureCamera();
        }

        private void OnEnable()
        {
            GameEvents.OnCameraShake += Shake;
            GameEvents.OnCameraFovPunch += PunchFov;
        }

        private void OnDisable()
        {
            GameEvents.OnCameraShake -= Shake;
            GameEvents.OnCameraFovPunch -= PunchFov;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void ConfigureCamera()
        {
            _camera = GetComponent<Camera>();
            if (_camera == null)
            {
                _camera = gameObject.AddComponent<Camera>();
            }

            _camera.fieldOfView = FieldOfView;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.110f, 0.106f, 0.188f, 1f); // #1C1B30 Moonlit Cathedral
            _camera.nearClipPlane = 0.5f;
            _camera.farClipPlane = 180f;
            _camera.allowHDR = true;
            _camera.allowMSAA = true;
        }

        public void SetTarget(Transform target)
        {
            _target = target;
        }

        public void SnapToTarget()
        {
            Vector3 desiredFocus = GetClampedTargetFocus();
            _smoothedFocus = desiredFocus;
            transform.position = _smoothedFocus + Offset;
            transform.LookAt(_smoothedFocus + new Vector3(0f, 0.5f, 0f));
        }

        public void Shake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f)
            {
                return;
            }

            float currentEffective = _shakeDuration > 0f
                ? _shakeIntensity * Mathf.Clamp01(_shakeRemaining / _shakeDuration)
                : 0f;

            if (intensity >= currentEffective)
            {
                _shakeIntensity = intensity;
                _shakeDuration = duration;
                _shakeRemaining = duration;
                _shakeSeed = Random.Range(0f, 100f);
            }
            else if (duration > _shakeRemaining)
            {
                _shakeRemaining = duration;
                _shakeDuration = Mathf.Max(_shakeDuration, duration);
            }
        }

        public void PunchFov(float deltaFovDegrees, float durationSec)
        {
            if (Mathf.Abs(deltaFovDegrees) < 0.01f || durationSec <= 0f)
            {
                return;
            }

            float clampedDelta = Mathf.Clamp(deltaFovDegrees, -6f, 6f);
            float currentEffective = _fovPunchDuration > 0.001f
                ? Mathf.Abs(_fovPunchPeak) * Mathf.Clamp01(_fovPunchRemaining / _fovPunchDuration)
                : 0f;

            if (Mathf.Abs(clampedDelta) >= currentEffective)
            {
                _fovPunchPeak = clampedDelta;
                _fovPunchDuration = Mathf.Max(0.05f, durationSec);
                _fovPunchRemaining = _fovPunchDuration;
            }
        }

        public void ResetForNewRun()
        {
            _shakeIntensity = 0f;
            _shakeDuration = 0f;
            _shakeRemaining = 0f;

            _fovOffset = 0f;
            _fovVelocity = 0f;
            _fovPunchPeak = 0f;
            _fovPunchDuration = 0f;
            _fovPunchRemaining = 0f;

            if (_camera != null)
            {
                _camera.fieldOfView = FieldOfView;
            }

            SnapToTarget();
        }

        private void LateUpdate()
        {
            UpdateFovSpring();
            SyncBackgroundWithFog();

            GameState state = GameManager.Instance != null
                ? GameManager.Instance.CurrentState
                : GameState.Title;

            if (state == GameState.Title)
            {
                UpdateTitleOrbit();
                return;
            }

            Vector3 desiredFocus = GetClampedTargetFocus();
            if (state == GameState.Playing)
            {
                float t = 1f - Mathf.Exp(-FollowSmoothSpeed * Time.deltaTime);
                _smoothedFocus = Vector3.Lerp(_smoothedFocus, desiredFocus, t);
            }

            Vector3 basePos = _smoothedFocus + Offset;
            Vector3 lookPoint = _smoothedFocus + new Vector3(0f, 0.5f, 0f);

            transform.position = basePos;
            transform.LookAt(lookPoint);

            if (_shakeRemaining > 0f)
            {
                _shakeRemaining -= Time.unscaledDeltaTime;
                float progress = _shakeDuration > 0.001f ? Mathf.Clamp01(_shakeRemaining / _shakeDuration) : 0f;
                float decay = progress * progress;
                float currentMag = _shakeIntensity * decay;

                float sampleTime = (Time.unscaledTime + _shakeSeed) * 32f;
                float offsetX = (Mathf.PerlinNoise(sampleTime, _shakeSeed) * 2f - 1f) * currentMag;
                float offsetY = (Mathf.PerlinNoise(_shakeSeed, sampleTime + 19.3f) * 2f - 1f) * currentMag;

                transform.position = basePos + transform.right * offsetX + transform.up * offsetY;

                // Subtle dutch-roll Z-tilt trauma (±1.8°) during strong shakes
                if (_shakeIntensity > StrongShakeRollThreshold)
                {
                    float rollStrength = Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp01((_shakeIntensity - StrongShakeRollThreshold) / 0.35f));
                    float rollNoise = Mathf.PerlinNoise(_shakeSeed + 37.1f, sampleTime * 0.78f) * 2f - 1f;
                    float dutchRollZ = Mathf.Clamp(rollNoise * MaxDutchRollDegrees * rollStrength * decay * 1.35f, -MaxDutchRollDegrees, MaxDutchRollDegrees);
                    transform.rotation = transform.rotation * Quaternion.Euler(0f, 0f, dutchRollZ);
                }
            }
        }

        private void UpdateFovSpring()
        {
            if (_camera == null)
            {
                return;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (dt <= 0f)
            {
                return;
            }

            float desiredOffset = 0f;
            if (_fovPunchRemaining > 0f)
            {
                _fovPunchRemaining = Mathf.Max(0f, _fovPunchRemaining - dt);
                float remainingRatio = _fovPunchDuration > 0.001f
                    ? Mathf.Clamp01(_fovPunchRemaining / _fovPunchDuration)
                    : 0f;
                desiredOffset = _fovPunchPeak * Mathf.Sin(remainingRatio * Mathf.PI * 0.5f);
            }

            float accel = (desiredOffset - _fovOffset) * FovSpringStiffness - _fovVelocity * FovSpringDamping;
            _fovVelocity += accel * dt;
            _fovOffset += _fovVelocity * dt;

            if (_fovPunchRemaining <= 0f && Mathf.Abs(_fovOffset) < 0.002f && Mathf.Abs(_fovVelocity) < 0.01f)
            {
                _fovOffset = 0f;
                _fovVelocity = 0f;
            }

            _camera.fieldOfView = Mathf.Clamp(FieldOfView + _fovOffset, 28f, 54f);
        }

        private void SyncBackgroundWithFog()
        {
            if (_camera == null || !RenderSettings.fog)
            {
                return;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (dt <= 0f)
            {
                return;
            }

            float t = 1f - Mathf.Exp(-7.5f * dt);
            _camera.backgroundColor = Color.Lerp(_camera.backgroundColor, RenderSettings.fogColor, t);
        }

        private void UpdateTitleOrbit()
        {
            _titleOrbitAngle += TitleOrbitDegreesPerSec * Time.unscaledDeltaTime;
            if (_titleOrbitAngle >= 360f)
            {
                _titleOrbitAngle -= 360f;
            }

            float rad = _titleOrbitAngle * Mathf.Deg2Rad;
            Vector3 focus = new Vector3(0f, 1.5f, 0f);
            Vector3 orbitPos = new Vector3(
                Mathf.Sin(rad) * TitleOrbitRadius,
                TitleOrbitHeight,
                -Mathf.Cos(rad) * TitleOrbitRadius
            );

            transform.position = orbitPos;
            transform.LookAt(focus);
        }

        private Vector3 GetClampedTargetFocus()
        {
            Vector3 raw = _target != null ? _target.position : Vector3.zero;
            return new Vector3(
                Mathf.Clamp(raw.x, -ClampLimitX, ClampLimitX),
                0f,
                Mathf.Clamp(raw.z, -ClampLimitZ, ClampLimitZ)
            );
        }
    }
}
