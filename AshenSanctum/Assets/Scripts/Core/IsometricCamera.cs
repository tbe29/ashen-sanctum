using UnityEngine;

namespace AshenSanctum
{
    public class IsometricCamera : MonoBehaviour
    {
        public static IsometricCamera Instance { get; private set; }

        public Vector3 Offset = new Vector3(0f, 21f, -16f);
        public float FollowSmoothSpeed = 8f;
        public float FieldOfView = 38f;

        private const float ClampLimitX = 17f;
        private const float ClampLimitZ = 17f;
        private const float TitleOrbitRadius = 20f;
        private const float TitleOrbitHeight = 17f;
        private const float TitleOrbitDegreesPerSec = 9f;

        private Camera _camera;
        private Transform _target;
        private Vector3 _smoothedFocus;
        private float _titleOrbitAngle;

        private float _shakeIntensity;
        private float _shakeDuration;
        private float _shakeRemaining;
        private float _shakeSeed;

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
        }

        private void OnDisable()
        {
            GameEvents.OnCameraShake -= Shake;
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
            _camera.backgroundColor = new Color(0.043f, 0.035f, 0.063f, 1f); // #0B0910
            _camera.nearClipPlane = 0.5f;
            _camera.farClipPlane = 120f;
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

        public void ResetForNewRun()
        {
            _shakeIntensity = 0f;
            _shakeDuration = 0f;
            _shakeRemaining = 0f;
            SnapToTarget();
        }

        private void LateUpdate()
        {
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
                float currentMag = _shakeIntensity * progress * progress;

                float sampleTime = (Time.unscaledTime + _shakeSeed) * 32f;
                float offsetX = (Mathf.PerlinNoise(sampleTime, _shakeSeed) * 2f - 1f) * currentMag;
                float offsetY = (Mathf.PerlinNoise(_shakeSeed, sampleTime + 19.3f) * 2f - 1f) * currentMag;

                transform.position = basePos + transform.right * offsetX + transform.up * offsetY;
            }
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
