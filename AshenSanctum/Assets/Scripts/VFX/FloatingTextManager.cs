using UnityEngine;
using UnityEngine.UI;

namespace AshenSanctum
{
    /// <summary>
    /// Pooled screen-space projected floating damage / heal text manager.
    /// Zero Track C dependency (uses self-contained Unity 2022.3 LTS / Unity 6 safe font resolver).
    /// </summary>
    public class FloatingTextManager : MonoBehaviour
    {
        public static FloatingTextManager Instance { get; private set; }

        private const int PoolSize = 48;
        private const float NormalDuration = 0.65f;
        private const float CriticalDuration = 0.78f;

        private class FloatingEntry
        {
            public GameObject Root;
            public RectTransform Rect;
            public Text Label;
            public bool Active;
            public Vector3 WorldOrigin;
            public Vector3 DriftOffset;
            public Color BaseColor;
            public float Elapsed;
            public float Duration;
            public float BaseScale;
            public float RiseWorldHeight;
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
                rect.sizeDelta = new Vector2(220f, 52f);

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
                outline.effectColor = new Color(0.05f, 0.02f, 0.08f, 0.94f);
                outline.effectDistance = new Vector2(1.6f, -1.6f);

                go.SetActive(false);

                _pool[i] = new FloatingEntry
                {
                    Root = go,
                    Rect = rect,
                    Label = txt,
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

            FloatingEntry entry = AcquireEntry();
            entry.Active = true;
            entry.WorldOrigin = worldPosition + new Vector3(
                Random.Range(-0.28f, 0.28f),
                Random.Range(0.05f, 0.22f),
                Random.Range(-0.20f, 0.20f));
            entry.DriftOffset = new Vector3(Random.Range(-0.35f, 0.35f), 0f, Random.Range(-0.15f, 0.15f));
            entry.BaseColor = color;
            entry.Elapsed = 0f;
            entry.Duration = isCritical ? CriticalDuration : NormalDuration;
            entry.BaseScale = isCritical ? 1.35f : 1.0f;
            entry.RiseWorldHeight = isCritical ? 1.75f : 1.35f;

            entry.Label.text = text;
            entry.Label.fontSize = isCritical ? 28 : 23;
            entry.Label.color = color;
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

            // Smooth ease-out upward world rise + gentle horizontal drift
            float easeOut = 1f - (1f - t) * (1f - t);
            Vector3 worldPos = entry.WorldOrigin
                + Vector3.up * (entry.RiseWorldHeight * easeOut)
                + entry.DriftOffset * easeOut;

            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0.01f)
            {
                entry.Rect.localScale = Vector3.zero;
                return;
            }

            entry.Rect.position = new Vector3(screenPos.x, screenPos.y, 0f);

            // Crisp pop-in punch over first 18%, then settle cleanly
            float popScale;
            if (t < 0.16f)
            {
                float p = t / 0.16f;
                popScale = Mathf.Lerp(0.65f, 1.22f, p);
            }
            else if (t < 0.34f)
            {
                float p = (t - 0.16f) / 0.18f;
                popScale = Mathf.Lerp(1.22f, 1.0f, p);
            }
            else
            {
                popScale = 1.0f;
            }

            float finalScale = entry.BaseScale * popScale;
            entry.Rect.localScale = new Vector3(finalScale, finalScale, 1f);

            // Hold solid alpha through 55%, then fade out cleanly
            float alpha = (t < 0.55f) ? 1f : (1f - ((t - 0.55f) / 0.45f));
            Color c = entry.BaseColor;
            c.a = Mathf.Clamp01(alpha);
            entry.Label.color = c;
        }

        private FloatingEntry AcquireEntry()
        {
            // First try to grab an inactive entry
            for (int i = 0; i < _pool.Length; i++)
            {
                int idx = (_nextPoolIndex + i) % _pool.Length;
                if (!_pool[idx].Active)
                {
                    _nextPoolIndex = (idx + 1) % _pool.Length;
                    return _pool[idx];
                }
            }

            // Pool saturated: recycle the oldest active entry
            int oldestIdx = 0;
            float maxElapsed = -1f;
            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i].Elapsed > maxElapsed)
                {
                    maxElapsed = _pool[i].Elapsed;
                    oldestIdx = i;
                }
            }

            _nextPoolIndex = (oldestIdx + 1) % _pool.Length;
            return _pool[oldestIdx];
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
