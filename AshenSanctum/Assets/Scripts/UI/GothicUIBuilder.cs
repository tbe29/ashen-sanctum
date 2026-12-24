using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AshenSanctum
{
    public static class GothicUIBuilder
    {
        // Shared Dark Fantasy Gothic UI Palette
        public static readonly Color PanelObsidian = new Color(0.071f, 0.055f, 0.086f, 0.90f);      // #120E16E6
        public static readonly Color PanelDeepObsidian = new Color(0.047f, 0.035f, 0.063f, 0.95f);  // #0C0910F2
        public static readonly Color ModalScrim = new Color(0.028f, 0.020f, 0.043f, 0.80f);
        public static readonly Color CardFill = new Color(0.098f, 0.078f, 0.122f, 0.96f);
        public static readonly Color ButtonDarkFill = new Color(0.118f, 0.094f, 0.145f, 0.96f);
        public static readonly Color ButtonCrimsonFill = new Color(0.365f, 0.063f, 0.110f, 0.96f);
        public static readonly Color AntiqueGold = new Color(0.784f, 0.608f, 0.294f, 1.0f);         // #C89B4B
        public static readonly Color MutedGold = new Color(0.490f, 0.376f, 0.196f, 0.85f);
        public static readonly Color DriedCrimson = new Color(0.478f, 0.071f, 0.125f, 1.0f);        // #7A1220
        public static readonly Color BloodGlow = new Color(0.878f, 0.118f, 0.216f, 1.0f);           // #E01E37
        public static readonly Color SoulCyan = new Color(0.231f, 0.957f, 0.984f, 1.0f);            // #3BF4FB
        public static readonly Color HolyGold = new Color(1.000f, 0.820f, 0.400f, 1.0f);            // #FFD166
        public static readonly Color HealGreen = new Color(0.290f, 0.871f, 0.502f, 1.0f);           // #4ADE80
        public static readonly Color ParchmentIvory = new Color(0.929f, 0.890f, 0.800f, 1.0f);      // #EDE3CC
        public static readonly Color AshSilver = new Color(0.686f, 0.651f, 0.725f, 1.0f);
        public static readonly Color BarBackground = new Color(0.055f, 0.043f, 0.071f, 0.96f);

        private static Font _cachedFont;
        private static Sprite _whiteSprite;
        private static Sprite _vignetteSprite;
        private static Sprite _diamondSprite;
        private static Sprite _verticalBandSprite;
        private static Sprite _circleSprite;
        private static Sprite _circleRingSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCaches()
        {
            _cachedFont = null;
            _whiteSprite = null;
            _vignetteSprite = null;
            _diamondSprite = null;
            _verticalBandSprite = null;
            _circleSprite = null;
            _circleRingSprite = null;
        }

        public static Font GetDefaultFont()
        {
            if (_cachedFont != null)
            {
                return _cachedFont;
            }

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

            _cachedFont = font;
            return _cachedFont;
        }

        public static Sprite GetWhiteSprite()
        {
            if (_whiteSprite != null)
            {
                return _whiteSprite;
            }

            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.name = "GothicUI_WhiteTex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            _whiteSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, 4f, 4f),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect);
            _whiteSprite.name = "GothicUI_WhiteSprite";
            return _whiteSprite;
        }

        public static Sprite GetVignetteSprite()
        {
            if (_vignetteSprite != null)
            {
                return _vignetteSprite;
            }

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "GothicUI_VignetteTex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float radial = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.Clamp01((radial - 0.42f) / 0.92f);
                    float alpha = edge * edge * (3f - 2f * edge);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            _vignetteSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect);
            _vignetteSprite.name = "GothicUI_VignetteSprite";
            return _vignetteSprite;
        }

        public static Sprite GetDiamondSprite()
        {
            if (_diamondSprite != null)
            {
                return _diamondSprite;
            }

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "GothicUI_DiamondTex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Abs(y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) / half;
                    float manhattan = dx + dy;
                    float alpha = Mathf.Clamp01((0.94f - manhattan) * 10f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            _diamondSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect);
            _diamondSprite.name = "GothicUI_DiamondSprite";
            return _diamondSprite;
        }

        public static Sprite GetVerticalBandSprite()
        {
            if (_verticalBandSprite != null)
            {
                return _verticalBandSprite;
            }

            const int width = 8;
            const int height = 64;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.name = "GothicUI_VerticalBandTex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = y / (float)(height - 1);
                float distFromCenter = Mathf.Abs(t - 0.5f) * 2f;
                float alpha = Mathf.Clamp01(1f - distFromCenter * distFromCenter);
                Color c = new Color(1f, 1f, 1f, alpha);
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            _verticalBandSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect);
            _verticalBandSprite.name = "GothicUI_VerticalBandSprite";
            return _verticalBandSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (_circleSprite != null)
            {
                return _circleSprite;
            }

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "GothicUI_CircleTex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            const float outerRadius = 0.96f;
            float aa = 2.0f / half;

            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01((outerRadius - dist) / aa);
                    float alpha = t * t * (3f - 2f * t);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            _circleSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect);
            _circleSprite.name = "GothicUI_CircleSprite";
            return _circleSprite;
        }

        public static Sprite GetCircleRingSprite()
        {
            if (_circleRingSprite != null)
            {
                return _circleRingSprite;
            }

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "GothicUI_CircleRingTex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            const float outerRadius = 0.965f;
            const float innerRadius = 0.855f;
            float aa = 2.0f / half;

            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float outerT = Mathf.Clamp01((outerRadius - dist) / aa);
                    float outerAlpha = outerT * outerT * (3f - 2f * outerT);

                    float innerT = Mathf.Clamp01((dist - innerRadius) / aa);
                    float innerAlpha = innerT * innerT * (3f - 2f * innerT);

                    float alpha = outerAlpha * innerAlpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            _circleRingSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect);
            _circleRingSprite.name = "GothicUI_CircleRingSprite";
            return _circleRingSprite;
        }

        public static Canvas CreateMainCanvas(string name, int sortingOrder = 10)
        {
            GameObject canvasObj = new GameObject(name);
            canvasObj.layer = 5; // UI Layer

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            EventSystem existing = EventSystem.current;
            if (existing == null)
            {
#if UNITY_2023_1_OR_NEWER
                existing = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
#else
                existing = UnityEngine.Object.FindObjectOfType<EventSystem>();
#endif
            }

            if (existing == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                existing = esObj.AddComponent<EventSystem>();
                esObj.AddComponent<StandaloneInputModule>();
            }
            else if (existing.GetComponent<BaseInputModule>() == null)
            {
                existing.gameObject.AddComponent<StandaloneInputModule>();
            }
        }

        public static RectTransform CreatePanel(
            Transform parent,
            string name,
            Color bgColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject panelObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObj.layer = 5;

            RectTransform rt = panelObj.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            rt.localScale = Vector3.one;

            Image img = panelObj.GetComponent<Image>();
            img.sprite = GetWhiteSprite();
            img.color = bgColor;
            img.raycastTarget = bgColor.a > 0.01f;

            return rt;
        }

        public static RectTransform CreateBorderedBox(
            Transform parent,
            string name,
            Color fillColor,
            Color borderColor,
            float borderThickness,
            Vector2 size)
        {
            GameObject boxObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            boxObj.layer = 5;

            RectTransform rootRt = boxObj.GetComponent<RectTransform>();
            rootRt.SetParent(parent, false);
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = size;
            rootRt.anchoredPosition = Vector2.zero;
            rootRt.localScale = Vector3.one;

            Image borderImg = boxObj.GetComponent<Image>();
            borderImg.sprite = GetWhiteSprite();
            borderImg.color = borderColor;
            borderImg.raycastTarget = true;

            Shadow outerShadow = boxObj.AddComponent<Shadow>();
            outerShadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            outerShadow.effectDistance = new Vector2(0f, -4f);

            float inset = Mathf.Max(1f, borderThickness);
            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillObj.layer = 5;
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.SetParent(rootRt, false);
            StretchFill(fillRt, inset);

            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = GetWhiteSprite();
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;

            // Subtle inner gothic hairline for carved depth
            if (size.x >= 90f && size.y >= 40f)
            {
                GameObject topSheen = new GameObject("InnerSheen", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                topSheen.layer = 5;
                RectTransform sheenRt = topSheen.GetComponent<RectTransform>();
                sheenRt.SetParent(rootRt, false);
                sheenRt.anchorMin = new Vector2(0f, 1f);
                sheenRt.anchorMax = new Vector2(1f, 1f);
                sheenRt.pivot = new Vector2(0.5f, 1f);
                sheenRt.offsetMin = new Vector2(inset + 2f, -(inset + 2f));
                sheenRt.offsetMax = new Vector2(-(inset + 2f), -inset);
                sheenRt.localScale = Vector3.one;

                Image sheenImg = topSheen.GetComponent<Image>();
                sheenImg.sprite = GetWhiteSprite();
                sheenImg.color = new Color(borderColor.r, borderColor.g, borderColor.b, 0.22f);
                sheenImg.raycastTarget = false;
            }

            return rootRt;
        }

        public static Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            FontStyle style = FontStyle.Normal)
        {
            GameObject textObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObj.layer = 5;

            RectTransform rt = textObj.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;

            Text text = textObj.GetComponent<Text>();
            text.font = GetDefaultFont();
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalOverflow.Overflow;
            text.raycastTarget = false;

            Shadow shadow = textObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.88f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            return text;
        }

        public static Button CreateGothicButton(
            Transform parent,
            string name,
            string label,
            Vector2 size,
            Color fillColor,
            Color borderColor,
            Action onClick)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.layer = 5;

            RectTransform rootRt = btnObj.GetComponent<RectTransform>();
            rootRt.SetParent(parent, false);
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = size;
            rootRt.anchoredPosition = Vector2.zero;
            rootRt.localScale = Vector3.one;

            Image borderImg = btnObj.GetComponent<Image>();
            borderImg.sprite = GetWhiteSprite();
            borderImg.color = borderColor;
            borderImg.raycastTarget = true;

            Shadow shadow = btnObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(0f, -3f);

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillObj.layer = 5;
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.SetParent(rootRt, false);
            StretchFill(fillRt, 2f);

            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = GetWhiteSprite();
            fillImg.color = Color.white;
            fillImg.raycastTarget = false;

            // Top specular hairline for engraved metallic rim feel
            GameObject highlightObj = new GameObject("TopEdge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            highlightObj.layer = 5;
            RectTransform hlRt = highlightObj.GetComponent<RectTransform>();
            hlRt.SetParent(rootRt, false);
            hlRt.anchorMin = new Vector2(0f, 1f);
            hlRt.anchorMax = new Vector2(1f, 1f);
            hlRt.pivot = new Vector2(0.5f, 1f);
            hlRt.offsetMin = new Vector2(4f, -4f);
            hlRt.offsetMax = new Vector2(-4f, -2f);
            hlRt.localScale = Vector3.one;

            Image hlImg = highlightObj.GetComponent<Image>();
            hlImg.sprite = GetWhiteSprite();
            hlImg.color = new Color(1f, 0.94f, 0.80f, 0.16f);
            hlImg.raycastTarget = false;

            int fontSize = size.y >= 56f ? 22 : (size.y >= 42f ? 18 : 14);
            Text labelText = CreateText(
                rootRt,
                "Label",
                label,
                fontSize,
                ParchmentIvory,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            labelText.rectTransform.offsetMin = new Vector2(10f, 2f);
            labelText.rectTransform.offsetMax = new Vector2(-10f, -2f);

            Button button = btnObj.GetComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            button.targetGraphic = fillImg;

            Color hoverColor = Color.Lerp(fillColor, borderColor, 0.34f);
            hoverColor.a = 1f;
            Color pressedColor = new Color(fillColor.r * 0.65f, fillColor.g * 0.65f, fillColor.b * 0.65f, 1f);
            Color disabledColor = new Color(fillColor.r * 0.45f, fillColor.g * 0.45f, fillColor.b * 0.45f, 0.6f);

            ColorBlock colors = button.colors;
            colors.normalColor = fillColor;
            colors.highlightedColor = hoverColor;
            colors.pressedColor = pressedColor;
            colors.selectedColor = hoverColor;
            colors.disabledColor = disabledColor;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            // Keep keyboard navigation from locking accidental Enter presses
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;

            button.onClick.AddListener(() =>
            {
                GameEvents.RaisePlaySfx(SfxType.ButtonClick, 0.85f);
                if (onClick != null)
                {
                    onClick.Invoke();
                }
            });

            return button;
        }

        public static Image CreateProgressBar(
            Transform parent,
            string name,
            Vector2 size,
            Color bgColor,
            Color fillColor,
            Color borderColor,
            out RectTransform containerRect)
        {
            GameObject rootObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootObj.layer = 5;

            containerRect = rootObj.GetComponent<RectTransform>();
            containerRect.SetParent(parent, false);
            containerRect.anchorMin = new Vector2(0.5f, 0.5f);
            containerRect.anchorMax = new Vector2(0.5f, 0.5f);
            containerRect.pivot = new Vector2(0.5f, 0.5f);
            containerRect.sizeDelta = size;
            containerRect.anchoredPosition = Vector2.zero;
            containerRect.localScale = Vector3.one;

            Image borderImg = rootObj.GetComponent<Image>();
            borderImg.sprite = GetWhiteSprite();
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;

            float borderPx = size.y <= 14f ? 1.5f : 2f;

            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgObj.layer = 5;
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.SetParent(containerRect, false);
            StretchFill(bgRt, borderPx);

            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = GetWhiteSprite();
            bgImg.color = bgColor;
            bgImg.raycastTarget = false;

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillObj.layer = 5;
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.SetParent(containerRect, false);
            StretchFill(fillRt, borderPx);

            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = GetWhiteSprite();
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            fillImg.raycastTarget = false;

            // Glossy top sheen across upper third of progress bar
            GameObject sheenObj = new GameObject("Sheen", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sheenObj.layer = 5;
            RectTransform sheenRt = sheenObj.GetComponent<RectTransform>();
            sheenRt.SetParent(containerRect, false);
            sheenRt.anchorMin = new Vector2(0f, 0.62f);
            sheenRt.anchorMax = new Vector2(1f, 1f);
            sheenRt.offsetMin = new Vector2(borderPx, 0f);
            sheenRt.offsetMax = new Vector2(-borderPx, -borderPx);
            sheenRt.localScale = Vector3.one;

            Image sheenImg = sheenObj.GetComponent<Image>();
            sheenImg.sprite = GetWhiteSprite();
            sheenImg.color = new Color(1f, 1f, 1f, 0.14f);
            sheenImg.raycastTarget = false;

            return fillImg;
        }

        public static Image CreateImage(
            Transform parent,
            string name,
            Sprite sprite,
            Color color,
            bool raycastTarget = false)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.layer = 5;
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;

            Image img = obj.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : GetWhiteSprite();
            img.color = color;
            img.raycastTarget = raycastTarget;
            return img;
        }

        public static RectTransform CreateDivider(Transform parent, string name, float width, Color color)
        {
            GameObject divObj = new GameObject(name, typeof(RectTransform));
            divObj.layer = 5;
            RectTransform rt = divObj.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 14f);
            rt.localScale = Vector3.one;

            Image line = CreateImage(rt, "Line", GetWhiteSprite(), new Color(color.r, color.g, color.b, 0.65f), false);
            SetRect(line.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 2f));

            Image diamond = CreateImage(rt, "CenterCrest", GetDiamondSprite(), color, false);
            SetRect(diamond.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));

            return rt;
        }

        public static void SetRect(
            RectTransform rt,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
            rt.localScale = Vector3.one;
        }

        public static void StretchFill(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            rt.localScale = Vector3.one;
        }
    }
}
