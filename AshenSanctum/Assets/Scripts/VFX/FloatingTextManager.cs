using UnityEngine;
using UnityEngine.UI;

namespace AshenSanctum
{
    /// <summary>
    /// Pooled screen-space projected floating combat text manager with punchy Critical Hit
    /// 1.55x -> 1.15x overshoot pop-scale, high-velocity upward launch, and gold-crimson outline styling.
    /// Zero Track C dependency (uses self-contained Unity 2022.3 LTS / Unity 6 safe font resolver).
    /// </summary>
    public class FloatingTextManager : MonoBehaviour
    {
        public static FloatingTextManager Instance { get; private set; }

        private const int PoolSize = 64;
        private const float NormalDuration = 0.65f;
        private const float CriticalDuration = 0.88f;

        private static readonly Color ObsidianOutlineColor = new Color(0.05f, 0.02f, 0.08f, 0.95f);
        private static readonly Color CritCrimsonOutlineColor = new Color(0.62f, 0.05f, 0.14f, 0.98f);
        private static readonly Color CritDropShadowColor = new Color(0.04f, 0.01f, 0.06f, 0.96f);
        private static readonly Color CritFlashWhiteGold = new Color(1.00f, 0.97f, 0.80f, 1.00f);
        private static readonly Color CritRadiantGold = new Color(1.00f, 0.84f, 0.28f, 1.00f);
        private static readonly Color CritEmberWarmth = new Color(1.00f, 0.52f, 0.22f, 1.00f);

        private class FloatingEntry
        {
            public GameObject Root;
            public RectTransform Rect;
            public Text Label;
            public Outline PrimaryOutline;
            public Shadow DropShadow;
            public bool Active;
            public bool IsCritical;
            public bool IsPlayerHurt;
            public Vector3 WorldOrigin;
            public Vector3 DriftOffset;
            public Color BaseColor;
            public ColorBaseOutline OutlineBase;
            public float Elapsed;
            public float Duration;
            public float BaseScale;
            public float RiseWorldHeight;
        }

        private struct ColorBaseOutline
        {
            public Color OutlineCol;
            public Color ShadowCol;
        }

        private Canvas _canvas;
        private FloatingEntry[] _pool;
        private int _nextPoolIndex;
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

        private void OnEnable()
        {
            GameEvents.OnSpawnFloatingText += HandleSpawnFloatingText;
        }

        private void OnDisable()
        {
            GameEvents.OnSpawnFloatingText -= HandleSpawnFloatingText;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleSpawnFloatingText(Vector3 worldPos, string text, Color color, bool isCrit)
        {
            SpawnText(worldPos, text, color, isCrit);
        }

        public void Initialize(Canvas overlayCanvas = null)
        {
            if (_initialized && _pool != null && _canvas != null)
            {
                return;
            }

            if (overlayCanvas != null)
            {
                _canvas = overlayCanvas;
            }
            else
            {
                GameObject canvasGo = new GameObject("FloatingTextCanvas");
                canvasGo.transform.SetParent(transform, false);

                _canvas = canvasGo.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 5;

                CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            Font safeFont = GetSafeDefaultFont();
            _pool = new FloatingEntry[PoolSize];

            for (int i = 0; i < PoolSize; i++)
            {
                GameObject go = new GameObject("FloatingText_" + i);
                go.transform.SetParent(_canvas.transform, false);

                RectTransform rect = go.AddComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(280f, 76f);

                Text txt = go.AddComponent<Text>();
                txt.font = safeFont;
                txt.fontSize = 24;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.verticalOverflow = VerticalWrapMode.Overflow;
                txt.raycastTarget = false;
                txt.supportRichText = false;

                Outline outline = go.AddComponent<Outline>();
                outline.effectColor = ObsidianOutlineColor;
                outline.effectDistance = new Vector2(1.6f, -1.6f);

                Shadow dropShadow = go.AddComponent<Shadow>();
                dropShadow.effectColor = CritDropShadowColor;
                dropShadow.effectDistance = new Vector2(0f, -3.0f);
                dropShadow.enabled = false;

                go.SetActive(false);

                _pool[i] = new FloatingEntry
                {
                    Root = go,
                    Rect = rect,
                    Label = txt,
                    PrimaryOutline = outline,
                    DropShadow = dropShadow,
                    Active = false
                };
            }

            _nextPoolIndex = 0;
            _initialized = true;
        }

        public void SpawnText(Vector3 worldPosition, string text, Color color, bool isCritical = false)
        {
            if (!_initialized)
            {
                Initialize(null);
            }

            if (_pool == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            bool isHurt = text.Length > 0 && text[0] == '-';
            string displayStr = text;
            if (isCritical && !isHurt && text[0] != '+' && text[text.Length - 1] != '!')
            {
                displayStr = text + "!";
            }

            FloatingEntry entry = AcquireEntry();
            entry.Active = true;
            entry.IsCritical = isCritical;
            entry.IsPlayerHurt = isHurt;
            entry.WorldOrigin = worldPosition + new Vector3(
                Random.Range(-0.26f, 0.26f),
                isCritical ? Random.Range(0.14f, 0.34f) : Random.Range(0.05f, 0.20f),
                Random.Range(-0.18f, 0.18f));
            entry.DriftOffset = isCritical
                ? new Vector3(Random.Range(-0.52f, 0.52f), 0f, Random.Range(-0.18f, 0.18f))
                : new Vector3(Random.Range(-0.32f, 0.32f), 0f, Random.Range(-0.14f, 0.14f));

            entry.Elapsed = 0f;
            entry.Duration = isCritical ? CriticalDuration : NormalDuration;
            entry.BaseScale = 1.0f;
            entry.RiseWorldHeight = isCritical ? 2.42f : 1.38f;

            if (isCritical && !isHurt)
            {
                // Blend caller tint with Radiant Holy Gold so crits blaze with gold-crimson authority
                entry.BaseColor = Color.Lerp(CritRadiantGold, color, 0.32f);
                entry.BaseColor.a = 1f;
                entry.OutlineBase = new ColorBaseOutline
                {
                    OutlineCol = CritCrimsonOutlineColor,
                    ShadowCol = CritDropShadowColor
                };
                entry.PrimaryOutline.effectDistance = new Vector2(2.2f, -2.2f);
                entry.DropShadow.effectDistance = new Vector2(0f, -3.2f);
                entry.DropShadow.enabled = true;
            }
            else if (isCritical && isHurt)
            {
                entry.BaseColor = color;
                entry.OutlineBase = new ColorBaseOutline
                {
                    OutlineCol = ObsidianOutlineColor,
                    ShadowCol = new Color(0.35f, 0.02f, 0.06f, 0.92f)
                };
                entry.PrimaryOutline.effectDistance = new Vector2(2.1f, -2.1f);
                entry.DropShadow.effectDistance = new Vector2(0f, -2.8f);
                entry.DropShadow.enabled = true;
            }
            else
            {
                entry.BaseColor = color;
                entry.OutlineBase = new ColorBaseOutline
                {
                    OutlineCol = ObsidianOutlineColor,
                    ShadowCol = CritDropShadowColor
                };
                entry.PrimaryOutline.effectDistance = new Vector2(1.6f, -1.6f);
                entry.DropShadow.enabled = false;
            }

            entry.PrimaryOutline.effectColor = entry.OutlineBase.OutlineCol;
            entry.DropShadow.effectColor = entry.OutlineBase.ShadowCol;

            entry.Label.text = displayStr;
            entry.Label.fontSize = isCritical ? 30 : 23;
            entry.Label.color = isCritical ? CritFlashWhiteGold : color;
            entry.Root.SetActive(true);

            UpdateEntryTransform(entry, 0f);
        }

        public void ClearAll()
        {
            if (_pool == null) return;

            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i] != null)
                {
                    _pool[i].Active = false;
                    if (_pool[i].Root != null)
                    {
                        _pool[i].Root.SetActive(false);
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (!_initialized || _pool == null) return;

            float dt = Time.deltaTime;
            Camera cam = Camera.main;
            if (cam == null) return;

            for (int i = 0; i < _pool.Length; i++)
            {
                FloatingEntry entry = _pool[i];
                if (!entry.Active) continue;

                entry.Elapsed += dt;
                if (entry.Elapsed >= entry.Duration)
                {
                    entry.Active = false;
                    entry.Root.SetActive(false);
                    continue;
                }

                float t = Mathf.Clamp01(entry.Elapsed / entry.Duration);
                UpdateEntryTransform(entry, t, cam);
            }
        }

        private void UpdateEntryTransform(FloatingEntry entry, float t, Camera cam = null)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            // Higher initial upward pop velocity on Critical Hits (fast power ease-out apex hang)
            float inv = 1f - t;
            float riseCurve = entry.IsCritical
                ? (1f - inv * inv * inv)
                : (1f - inv * inv);

            Vector3 worldPos = entry.WorldOrigin
                + Vector3.up * (entry.RiseWorldHeight * riseCurve)
                + entry.DriftOffset * riseCurve;

            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0.01f)
            {
                entry.Rect.localScale = Vector3.zero;
                return;
            }

            entry.Rect.position = new Vector3(screenPos.x, screenPos.y, 0f);

            float popScale;
            if (entry.IsCritical)
            {
                // Explosive 1.55x overshoot scale punch snapping crisply down to 1.15x
                if (t < 0.11f)
                {
                    float p = t / 0.11f;
                    popScale = Mathf.Lerp(0.58f, 1.55f, p);
                }
                else if (t < 0.26f)
                {
                    float p = (t - 0.11f) / 0.15f;
                    float snapEase = p * p * (3f - 2f * p);
                    popScale = Mathf.Lerp(1.55f, 1.15f, snapEase);
                }
                else if (t < 0.76f)
                {
                    popScale = 1.15f;
                }
                else
                {
                    float p = (t - 0.76f) / 0.24f;
                    popScale = Mathf.Lerp(1.15f, 1.04f, p);
                }
            }
            else
            {
                if (t < 0.15f)
                {
                    float p = t / 0.15f;
                    popScale = Mathf.Lerp(0.65f, 1.20f, p);
                }
                else if (t < 0.32f)
                {
                    float p = (t - 0.15f) / 0.17f;
                    popScale = Mathf.Lerp(1.20f, 1.0f, p);
                }
                else
                {
                    popScale = 1.0f;
                }
            }

            float finalScale = entry.BaseScale * popScale;
            entry.Rect.localScale = new Vector3(finalScale, finalScale, 1f);

            float alpha = (t < 0.60f) ? 1f : (1f - ((t - 0.60f) / 0.40f));
            alpha = Mathf.Clamp01(alpha);

            Color c;
            if (entry.IsCritical && !entry.IsPlayerHurt)
            {
                // Live white-gold -> radiant gold -> fiery amber-crimson gradient shift
                if (t < 0.18f)
                {
                    c = Color.Lerp(CritFlashWhiteGold, entry.BaseColor, t / 0.18f);
                }
                else
                {
                    c = Color.Lerp(entry.BaseColor, CritEmberWarmth, Mathf.Clamp01((t - 0.18f) / 0.72f) * 0.55f);
                }
            }
            else if (entry.IsCritical && entry.IsPlayerHurt)
            {
                c = (t < 0.14f)
                    ? Color.Lerp(new Color(1f, 0.85f, 0.85f, 1f), entry.BaseColor, t / 0.14f)
                    : entry.BaseColor;
            }
            else
            {
                c = entry.BaseColor;
            }

            c.a = alpha;
            entry.Label.color = c;

            Color outCol = entry.OutlineBase.OutlineCol;
            outCol.a = entry.OutlineBase.OutlineCol.a * alpha;
            entry.PrimaryOutline.effectColor = outCol;

            if (entry.DropShadow.enabled)
            {
                Color shCol = entry.OutlineBase.ShadowCol;
                shCol.a = entry.OutlineBase.ShadowCol.a * alpha;
                entry.DropShadow.effectColor = shCol;
            }
        }

        private FloatingEntry AcquireEntry()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                int idx = (_nextPoolIndex + i) % _pool.Length;
                if (!_pool[idx].Active)
                {
                    _nextPoolIndex = (idx + 1) % _pool.Length;
                    return _pool[idx];
                }
            }

            // Pool saturated: prefer recycling the oldest non-critical entry first so crits stay prominent
            int oldestNonCritIdx = -1;
            float maxNonCritElapsed = -1f;
            int oldestAnyIdx = 0;
            float maxAnyElapsed = -1f;

            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i].Elapsed > maxAnyElapsed)
                {
                    maxAnyElapsed = _pool[i].Elapsed;
                    oldestAnyIdx = i;
                }
                if (!_pool[i].IsCritical && _pool[i].Elapsed > maxNonCritElapsed)
                {
                    maxNonCritElapsed = _pool[i].Elapsed;
                    oldestNonCritIdx = i;
                }
            }

            int chosen = oldestNonCritIdx >= 0 ? oldestNonCritIdx : oldestAnyIdx;
            _nextPoolIndex = (chosen + 1) % _pool.Length;
            return _pool[chosen];
        }

        private static Font GetSafeDefaultFont()
        {
            Font font = null;
            try
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch
            {
                font = null;
            }

            if (font == null)
            {
                try
                {
                    font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                catch
                {
                    font = null;
                }
            }

            if (font == null)
            {
                try
                {
                    string[] osFontFallbacks = Application.platform == RuntimePlatform.IPhonePlayer
                        || Application.platform == RuntimePlatform.OSXPlayer
                        || Application.platform == RuntimePlatform.OSXEditor
                        ? new[] { "Helvetica Neue", "Arial", "Segoe UI" }
                        : new[] { "Segoe UI", "Helvetica Neue", "Arial" };
                    font = Font.CreateDynamicFontFromOSFont(osFontFallbacks, 16);
                }
                catch
                {
                    font = null;
                }
            }

            if (font == null)
            {
                try
                {
                    font = Font.CreateDynamicFontFromOSFont("Arial", 16);
                }
                catch
                {
                    font = null;
                }
            }

            return font;
        }
    }
}
