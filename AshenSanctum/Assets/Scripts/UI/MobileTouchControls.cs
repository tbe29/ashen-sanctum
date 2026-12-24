using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AshenSanctum
{
    public class MobileTouchControls : MonoBehaviour
    {
        private static readonly Color JoystickBaseFill = new Color(0.055f, 0.043f, 0.078f, 0.74f);
        private static readonly Color JoystickInnerRingColor = new Color(0.784f, 0.608f, 0.294f, 0.26f);
        private static readonly Color JoystickKnobFill = new Color(0.240f, 0.055f, 0.105f, 0.94f);
        private static readonly Color DashReadyFill = new Color(0.275f, 0.055f, 0.105f, 0.92f);
        private static readonly Color DashCooldownFill = new Color(0.082f, 0.062f, 0.106f, 0.88f);
        private static readonly Color DashCooldownSweep = new Color(0.025f, 0.018f, 0.042f, 0.76f);

        private GameObject _rootObject;
        private VirtualJoystickPad _joystickPad;
        private DashTouchPad _dashTouchPad;

        private Image _dashGlowHalo;
        private Image _dashFillImage;
        private Image _dashCooldownOverlay;
        private Image _dashProgressRing;
        private Image _dashBorderRing;
        private Text _dashMainLabel;
        private Text _dashSubLabel;

        private bool _isInitialized;
        private bool _isSubscribed;
        private bool _isDashReady = true;

        private void OnEnable()
        {
            if (_isInitialized)
            {
                SubscribeEvents();
            }
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
            ResetActiveTouches();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            ResetActiveTouches();
        }

        public void Initialize(Transform parentContainer)
        {
            if (_isInitialized || parentContainer == null)
            {
                return;
            }

            // Full-stretch root inside the already safe-area-fitted HUD container
            GameObject rootObj = new GameObject("TouchControlsRoot", typeof(RectTransform));
            rootObj.layer = 5;
            RectTransform rootRt = rootObj.GetComponent<RectTransform>();
            rootRt.SetParent(parentContainer, false);
            GothicUIBuilder.StretchFill(rootRt);
            rootRt.SetAsFirstSibling();
            _rootObject = rootObj;

            BuildJoystickZone(rootRt);
            BuildDashButton(rootRt);

            _isInitialized = true;
            SubscribeEvents();
            ResetVisuals();
        }

        public void SetControlsVisible(bool visible)
        {
            if (!_isInitialized || _rootObject == null)
            {
                return;
            }

            if (!visible)
            {
                ResetActiveTouches();
            }

            if (_rootObject.activeSelf != visible)
            {
                _rootObject.SetActive(visible);
            }
        }

        public void ResetForNewRun()
        {
            ResetActiveTouches();
            ResetVisuals();
        }

        public void ResetVisuals()
        {
            _isDashReady = true;

            if (_dashCooldownOverlay != null)
            {
                _dashCooldownOverlay.fillAmount = 0f;
            }
            if (_dashProgressRing != null)
            {
                _dashProgressRing.fillAmount = 1f;
                _dashProgressRing.color = GothicUIBuilder.SoulCyan;
            }
            if (_dashBorderRing != null)
            {
                _dashBorderRing.color = GothicUIBuilder.AntiqueGold;
            }
            if (_dashFillImage != null)
            {
                _dashFillImage.color = DashReadyFill;
            }
            if (_dashMainLabel != null)
            {
                _dashMainLabel.text = "DASH";
                _dashMainLabel.color = GothicUIBuilder.ParchmentIvory;
            }
            if (_dashSubLabel != null)
            {
                _dashSubLabel.text = "SHADOW";
                _dashSubLabel.color = GothicUIBuilder.SoulCyan;
            }
            if (_dashGlowHalo != null)
            {
                _dashGlowHalo.enabled = true;
                Color c = GothicUIBuilder.SoulCyan;
                c.a = 0.24f;
                _dashGlowHalo.color = c;
            }
        }

        private void Update()
        {
            if (!_isInitialized || !_isDashReady || _rootObject == null || !_rootObject.activeInHierarchy)
            {
                return;
            }

            if (_dashGlowHalo != null && _dashGlowHalo.enabled)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f);
                Color c = Color.Lerp(GothicUIBuilder.AntiqueGold, GothicUIBuilder.SoulCyan, pulse);
                c.a = 0.16f + 0.14f * pulse;
                _dashGlowHalo.color = c;
            }
        }

        private void SubscribeEvents()
        {
            if (_isSubscribed)
            {
                return;
            }

            GameEvents.OnPlayerDashCooldownChanged += HandlePlayerDashCooldownChanged;
            _isSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_isSubscribed)
            {
                return;
            }

            GameEvents.OnPlayerDashCooldownChanged -= HandlePlayerDashCooldownChanged;
            _isSubscribed = false;
        }

        private void ResetActiveTouches()
        {
            if (_joystickPad != null)
            {
                _joystickPad.ForceResetImmediate();
            }
            if (_dashTouchPad != null)
            {
                _dashTouchPad.ForceResetImmediate();
            }
            MobileInputBridge.Reset();
        }

        private void HandlePlayerDashCooldownChanged(float remainingSec, float totalSec)
        {
            if (!_isInitialized)
            {
                return;
            }

            if (remainingSec <= 0.01f || totalSec <= 0.01f)
            {
                ResetVisuals();
                return;
            }

            _isDashReady = false;
            float remainRatio = Mathf.Clamp01(remainingSec / totalSec);

            if (_dashCooldownOverlay != null)
            {
                _dashCooldownOverlay.fillAmount = remainRatio;
            }
            if (_dashProgressRing != null)
            {
                _dashProgressRing.fillAmount = 1f - remainRatio;
                _dashProgressRing.color = GothicUIBuilder.AntiqueGold;
            }
            if (_dashBorderRing != null)
            {
                _dashBorderRing.color = GothicUIBuilder.MutedGold;
            }
            if (_dashFillImage != null)
            {
                _dashFillImage.color = DashCooldownFill;
            }
            if (_dashMainLabel != null)
            {
                _dashMainLabel.text = string.Format("{0:F1}s", remainingSec);
                _dashMainLabel.color = GothicUIBuilder.AshSilver;
            }
            if (_dashSubLabel != null)
            {
                _dashSubLabel.text = "DASH";
                _dashSubLabel.color = GothicUIBuilder.MutedGold;
            }
            if (_dashGlowHalo != null)
            {
                _dashGlowHalo.enabled = false;
            }
        }

        // =====================================================================
        // Procedural Construction
        // =====================================================================

        private void BuildJoystickZone(Transform root)
        {
            // Left dynamic/floating joystick touch catcher above EXP bar & below HP/Loadout HUD
            GameObject zoneObj = new GameObject("JoystickZone", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            zoneObj.layer = 5;

            RectTransform zoneRt = zoneObj.GetComponent<RectTransform>();
            zoneRt.SetParent(root, false);
            zoneRt.anchorMin = new Vector2(0f, 0f);
            zoneRt.anchorMax = new Vector2(0.48f, 0.72f);
            zoneRt.pivot = new Vector2(0.5f, 0.5f);
            zoneRt.offsetMin = new Vector2(0f, 44f);
            zoneRt.offsetMax = new Vector2(0f, -90f);
            zoneRt.localScale = Vector3.one;

            Image zoneCatcher = zoneObj.GetComponent<Image>();
            zoneCatcher.sprite = GothicUIBuilder.GetWhiteSprite();
            zoneCatcher.color = new Color(1f, 1f, 1f, 0f);
            zoneCatcher.raycastTarget = true;

            // Floating Joystick Base assembly
            GameObject baseObj = new GameObject("JoystickBase", typeof(RectTransform), typeof(CanvasGroup));
            baseObj.layer = 5;
            RectTransform baseRt = baseObj.GetComponent<RectTransform>();
            baseRt.SetParent(zoneRt, false);
            GothicUIBuilder.SetRect(
                baseRt,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0.5f, 0.5f),
                VirtualJoystickPad.DefaultHomePosition,
                new Vector2(210f, 210f));

            CanvasGroup baseGroup = baseObj.GetComponent<CanvasGroup>();
            baseGroup.alpha = VirtualJoystickPad.RestingAlpha;
            baseGroup.blocksRaycasts = false;
            baseGroup.interactable = false;

            Sprite circleSprite = GothicUIBuilder.GetCircleSprite();
            Sprite ringSprite = GothicUIBuilder.GetCircleRingSprite();
            Sprite diamondSprite = GothicUIBuilder.GetDiamondSprite();

            // Dark obsidian translucent base circle
            Image baseFill = GothicUIBuilder.CreateImage(baseRt, "BaseFill", circleSprite, JoystickBaseFill, false);
            GothicUIBuilder.StretchFill(baseFill.rectTransform);

            // Subtle inner astrolabe ring
            Image innerRing = GothicUIBuilder.CreateImage(baseRt, "InnerRing", ringSprite, JoystickInnerRingColor, false);
            GothicUIBuilder.SetRect(
                innerRing.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(132f, 132f));

            // Antique gold outer ring
            Image outerRing = GothicUIBuilder.CreateImage(baseRt, "OuterRing", ringSprite, GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.StretchFill(outerRing.rectTransform);

            // Cardinal gothic diamonds on outer rim
            Vector2[] cardinalOffsets =
            {
                new Vector2(0f, 95f),
                new Vector2(0f, -95f),
                new Vector2(-95f, 0f),
                new Vector2(95f, 0f)
            };
            for (int i = 0; i < cardinalOffsets.Length; i++)
            {
                Image pip = GothicUIBuilder.CreateImage(baseRt, "CardinalPip_" + i, diamondSprite, GothicUIBuilder.MutedGold, false);
                GothicUIBuilder.SetRect(
                    pip.rectTransform,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    cardinalOffsets[i],
                    new Vector2(9f, 9f));
            }

            // Inner glowing thumb knob
            GameObject knobObj = new GameObject("JoystickKnob", typeof(RectTransform));
            knobObj.layer = 5;
            RectTransform knobRt = knobObj.GetComponent<RectTransform>();
            knobRt.SetParent(baseRt, false);
            GothicUIBuilder.SetRect(
                knobRt,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(82f, 82f));

            Image knobGlow = GothicUIBuilder.CreateImage(
                knobRt,
                "KnobGlow",
                circleSprite,
                new Color(GothicUIBuilder.SoulCyan.r, GothicUIBuilder.SoulCyan.g, GothicUIBuilder.SoulCyan.b, 0.24f),
                false);
            GothicUIBuilder.SetRect(
                knobGlow.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(98f, 98f));

            Image knobBody = GothicUIBuilder.CreateImage(knobRt, "KnobBody", circleSprite, JoystickKnobFill, false);
            GothicUIBuilder.StretchFill(knobBody.rectTransform);

            Image knobRing = GothicUIBuilder.CreateImage(knobRt, "KnobRing", ringSprite, GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.StretchFill(knobRing.rectTransform);

            Image knobCore = GothicUIBuilder.CreateImage(knobRt, "KnobCore", circleSprite, GothicUIBuilder.SoulCyan, false);
            GothicUIBuilder.SetRect(
                knobCore.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(26f, 26f));

            _joystickPad = zoneObj.AddComponent<VirtualJoystickPad>();
            _joystickPad.Configure(zoneRt, baseRt, knobRt, baseGroup, knobRing, knobGlow);
        }

        private void BuildDashButton(Transform root)
        {
            Sprite circleSprite = GothicUIBuilder.GetCircleSprite();
            Sprite ringSprite = GothicUIBuilder.GetCircleRingSprite();

            // Touch hit container anchored bottom-right
            GameObject dashZoneObj = new GameObject("DashButtonZone", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dashZoneObj.layer = 5;

            RectTransform dashZoneRt = dashZoneObj.GetComponent<RectTransform>();
            dashZoneRt.SetParent(root, false);
            GothicUIBuilder.SetRect(
                dashZoneRt,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-115f, 105f),
                new Vector2(164f, 164f));

            Image hitImage = dashZoneObj.GetComponent<Image>();
            hitImage.sprite = circleSprite;
            hitImage.color = new Color(1f, 1f, 1f, 0f);
            hitImage.raycastTarget = true;

            // Centered visual root so press scaling shrinks symmetrically around circle center
            GameObject visualObj = new GameObject("DashVisualRoot", typeof(RectTransform));
            visualObj.layer = 5;
            RectTransform visualRt = visualObj.GetComponent<RectTransform>();
            visualRt.SetParent(dashZoneRt, false);
            GothicUIBuilder.StretchFill(visualRt);

            // Outer ready glow halo
            _dashGlowHalo = GothicUIBuilder.CreateImage(
                visualRt,
                "DashReadyGlow",
                circleSprite,
                new Color(GothicUIBuilder.SoulCyan.r, GothicUIBuilder.SoulCyan.g, GothicUIBuilder.SoulCyan.b, 0.24f),
                false);
            GothicUIBuilder.SetRect(
                _dashGlowHalo.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(184f, 184f));

            // Crimson-obsidian circle fill
            _dashFillImage = GothicUIBuilder.CreateImage(visualRt, "DashFill", circleSprite, DashReadyFill, false);
            GothicUIBuilder.StretchFill(_dashFillImage.rectTransform);

            // Radial360 cooldown sweep overlay (clockwise from top)
            _dashCooldownOverlay = GothicUIBuilder.CreateImage(visualRt, "DashCooldownSweep", circleSprite, DashCooldownSweep, false);
            GothicUIBuilder.StretchFill(_dashCooldownOverlay.rectTransform, 6f);
            _dashCooldownOverlay.type = Image.Type.Filled;
            _dashCooldownOverlay.fillMethod = Image.FillMethod.Radial360;
            _dashCooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
            _dashCooldownOverlay.fillClockwise = true;
            _dashCooldownOverlay.fillAmount = 0f;

            // Base antique gold ring border
            _dashBorderRing = GothicUIBuilder.CreateImage(visualRt, "DashBorderRing", ringSprite, GothicUIBuilder.AntiqueGold, false);
            GothicUIBuilder.StretchFill(_dashBorderRing.rectTransform);

            // Radial360 luminous progress rim
            _dashProgressRing = GothicUIBuilder.CreateImage(visualRt, "DashProgressRing", ringSprite, GothicUIBuilder.SoulCyan, false);
            GothicUIBuilder.StretchFill(_dashProgressRing.rectTransform, 5f);
            _dashProgressRing.type = Image.Type.Filled;
            _dashProgressRing.fillMethod = Image.FillMethod.Radial360;
            _dashProgressRing.fillOrigin = (int)Image.Origin360.Top;
            _dashProgressRing.fillClockwise = true;
            _dashProgressRing.fillAmount = 1f;

            // Bold primary label ("DASH" / "1.8s")
            _dashMainLabel = GothicUIBuilder.CreateText(
                visualRt,
                "DashLabel",
                "DASH",
                26,
                GothicUIBuilder.ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _dashMainLabel.rectTransform,
                new Vector2(0f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 10f),
                new Vector2(-20f, 36f));

            // Secondary sub-label ("SHADOW" / "DASH")
            _dashSubLabel = GothicUIBuilder.CreateText(
                visualRt,
                "DashSubLabel",
                "SHADOW",
                12,
                GothicUIBuilder.SoulCyan,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            GothicUIBuilder.SetRect(
                _dashSubLabel.rectTransform,
                new Vector2(0f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -18f),
                new Vector2(-24f, 20f));

            _dashTouchPad = dashZoneObj.AddComponent<DashTouchPad>();
            _dashTouchPad.Configure(visualRt);
        }

        // =====================================================================
        // Touch Handler Inner Components (Multi-Touch Isolated by pointerId)
        // =====================================================================

        private sealed class VirtualJoystickPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public static readonly Vector2 DefaultHomePosition = new Vector2(165f, 155f);
            public const float RestingAlpha = 0.48f;
            private const float ActiveAlpha = 0.94f;
            private const float MaxRadius = 105f;
            private const float Deadzone = 0.10f;
            private const float EdgePadding = 96f;

            private RectTransform _zoneRect;
            private RectTransform _baseRect;
            private RectTransform _knobRect;
            private CanvasGroup _baseCanvasGroup;
            private Image _knobRingImage;
            private Image _knobGlowImage;

            private int _activePointerId = int.MinValue;
            private bool _isReturningHome;

            public void Configure(
                RectTransform zoneRect,
                RectTransform baseRect,
                RectTransform knobRect,
                CanvasGroup baseCanvasGroup,
                Image knobRingImage,
                Image knobGlowImage)
            {
                _zoneRect = zoneRect;
                _baseRect = baseRect;
                _knobRect = knobRect;
                _baseCanvasGroup = baseCanvasGroup;
                _knobRingImage = knobRingImage;
                _knobGlowImage = knobGlowImage;
                ForceResetImmediate();
            }

            private void OnDisable()
            {
                ForceResetImmediate();
            }

            private void OnApplicationFocus(bool hasFocus)
            {
                if (!hasFocus)
                {
                    ForceResetImmediate();
                }
            }

            private void OnApplicationPause(bool pauseStatus)
            {
                if (pauseStatus)
                {
                    ForceResetImmediate();
                }
            }

            private void Update()
            {
                if (!_isReturningHome || _activePointerId != int.MinValue)
                {
                    return;
                }

                float dt = Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(dt * 14f);

                bool posDone = true;
                if (_baseRect != null)
                {
                    _baseRect.anchoredPosition = Vector2.Lerp(_baseRect.anchoredPosition, DefaultHomePosition, t);
                    if ((_baseRect.anchoredPosition - DefaultHomePosition).sqrMagnitude <= 1f)
                    {
                        _baseRect.anchoredPosition = DefaultHomePosition;
                    }
                    else
                    {
                        posDone = false;
                    }
                }

                bool alphaDone = true;
                if (_baseCanvasGroup != null)
                {
                    _baseCanvasGroup.alpha = Mathf.Lerp(_baseCanvasGroup.alpha, RestingAlpha, t);
                    if (Mathf.Abs(_baseCanvasGroup.alpha - RestingAlpha) <= 0.01f)
                    {
                        _baseCanvasGroup.alpha = RestingAlpha;
                    }
                    else
                    {
                        alphaDone = false;
                    }
                }

                if (posDone && alphaDone)
                {
                    _isReturningHome = false;
                }
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (_activePointerId != int.MinValue || _zoneRect == null || _baseRect == null)
                {
                    return;
                }

                _activePointerId = eventData.pointerId;
                _isReturningHome = false;

                Vector2 localPoint;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _zoneRect,
                    eventData.position,
                    eventData.pressEventCamera,
                    out localPoint))
                {
                    Rect zoneBounds = _zoneRect.rect;
                    Vector2 fromBottomLeft = localPoint - zoneBounds.min;

                    float padX = Mathf.Min(EdgePadding, zoneBounds.width * 0.45f);
                    float padY = Mathf.Min(EdgePadding, zoneBounds.height * 0.45f);
                    fromBottomLeft.x = Mathf.Clamp(fromBottomLeft.x, padX, Mathf.Max(padX, zoneBounds.width - padX));
                    fromBottomLeft.y = Mathf.Clamp(fromBottomLeft.y, padY, Mathf.Max(padY, zoneBounds.height - padY));

                    _baseRect.anchoredPosition = fromBottomLeft;
                }

                if (_knobRect != null)
                {
                    _knobRect.anchoredPosition = Vector2.zero;
                }
                if (_baseCanvasGroup != null)
                {
                    _baseCanvasGroup.alpha = ActiveAlpha;
                }
                SetKnobActiveVisuals(true);
                MobileInputBridge.SetMoveAxis(Vector2.zero);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointerId || _baseRect == null)
                {
                    return;
                }

                Vector2 dragDelta;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _baseRect,
                    eventData.position,
                    eventData.pressEventCamera,
                    out dragDelta))
                {
                    return;
                }

                Vector2 clamped = Vector2.ClampMagnitude(dragDelta, MaxRadius);
                if (_knobRect != null)
                {
                    _knobRect.anchoredPosition = clamped;
                }

                float rawMagnitude = clamped.magnitude / MaxRadius;
                if (rawMagnitude <= Deadzone)
                {
                    MobileInputBridge.SetMoveAxis(Vector2.zero);
                }
                else
                {
                    float remapped = Mathf.Clamp01((rawMagnitude - Deadzone) / (1f - Deadzone));
                    Vector2 normalized = clamped.normalized * remapped;
                    MobileInputBridge.SetMoveAxis(normalized);
                }
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointerId)
                {
                    return;
                }

                _activePointerId = int.MinValue;
                _isReturningHome = true;

                if (_knobRect != null)
                {
                    _knobRect.anchoredPosition = Vector2.zero;
                }
                SetKnobActiveVisuals(false);
                MobileInputBridge.ClearMoveAxis();
            }

            public void ForceResetImmediate()
            {
                _activePointerId = int.MinValue;
                _isReturningHome = false;

                if (_baseRect != null)
                {
                    _baseRect.anchoredPosition = DefaultHomePosition;
                }
                if (_knobRect != null)
                {
                    _knobRect.anchoredPosition = Vector2.zero;
                }
                if (_baseCanvasGroup != null)
                {
                    _baseCanvasGroup.alpha = RestingAlpha;
                }
                SetKnobActiveVisuals(false);
                MobileInputBridge.ClearMoveAxis();
            }

            private void SetKnobActiveVisuals(bool active)
            {
                if (_knobRingImage != null)
                {
                    _knobRingImage.color = active ? GothicUIBuilder.SoulCyan : GothicUIBuilder.AntiqueGold;
                }
                if (_knobGlowImage != null)
                {
                    Color c = active ? GothicUIBuilder.SoulCyan : GothicUIBuilder.BloodGlow;
                    c.a = active ? 0.36f : 0.18f;
                    _knobGlowImage.color = c;
                }
            }
        }

        private sealed class DashTouchPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            private const float PressedScale = 0.92f;

            private RectTransform _visualRoot;
            private int _activePointerId = int.MinValue;

            public void Configure(RectTransform visualRoot)
            {
                _visualRoot = visualRoot;
                ForceResetImmediate();
            }

            private void OnDisable()
            {
                ForceResetImmediate();
            }

            private void OnApplicationFocus(bool hasFocus)
            {
                if (!hasFocus)
                {
                    ForceResetImmediate();
                }
            }

            private void OnApplicationPause(bool pauseStatus)
            {
                if (pauseStatus)
                {
                    ForceResetImmediate();
                }
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (_activePointerId != int.MinValue)
                {
                    return;
                }

                _activePointerId = eventData.pointerId;
                if (_visualRoot != null)
                {
                    _visualRoot.localScale = new Vector3(PressedScale, PressedScale, 1f);
                }

                // Trigger immediately on touch-down for zero-latency dodge response
                MobileInputBridge.TriggerDash();
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointerId)
                {
                    return;
                }

                _activePointerId = int.MinValue;
                if (_visualRoot != null)
                {
                    _visualRoot.localScale = Vector3.one;
                }
            }

            public void ForceResetImmediate()
            {
                _activePointerId = int.MinValue;
                if (_visualRoot != null)
                {
                    _visualRoot.localScale = Vector3.one;
                }
            }
        }
    }
}
