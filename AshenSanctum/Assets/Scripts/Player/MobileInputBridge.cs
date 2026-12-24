using UnityEngine;

namespace AshenSanctum
{
    public static class MobileInputBridge
    {
        public static Vector2 MoveAxis { get; private set; }
        public static bool ForceTouchControlsOnDesktop
        {
            get => _touchControlsOverride.HasValue && _touchControlsOverride.Value;
            set => _touchControlsOverride = value;
        }
        public static bool IsTouchControlsEnabled =>
            _touchControlsOverride.HasValue ? _touchControlsOverride.Value : ShouldShowTouchControlsByDefault();

        private static bool _dashRequested;
        private static bool? _touchControlsOverride;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            MoveAxis = Vector2.zero;
            _dashRequested = false;
            _touchControlsOverride = null;
        }

        public static bool ShouldShowTouchControlsByDefault()
        {
            return Application.isMobilePlatform
                || SystemInfo.deviceType == DeviceType.Handheld
                || Input.touchSupported;
        }

        public static void SetMoveAxis(Vector2 axis)
        {
            if (float.IsNaN(axis.x) || float.IsNaN(axis.y)
                || float.IsInfinity(axis.x) || float.IsInfinity(axis.y))
            {
                MoveAxis = Vector2.zero;
                return;
            }

            if (axis.sqrMagnitude < 0.0001f)
            {
                MoveAxis = Vector2.zero;
                return;
            }

            MoveAxis = Vector2.ClampMagnitude(axis, 1f);
        }

        public static void ClearMoveAxis()
        {
            MoveAxis = Vector2.zero;
        }

        public static void TriggerDash()
        {
            _dashRequested = true;
        }

        public static bool ConsumeDashRequest()
        {
            if (!_dashRequested)
            {
                return false;
            }

            _dashRequested = false;
            return true;
        }

        public static void ToggleDesktopTouchPreview()
        {
            _touchControlsOverride = !IsTouchControlsEnabled;
        }

        public static void Reset()
        {
            MoveAxis = Vector2.zero;
            _dashRequested = false;
        }
    }
}
