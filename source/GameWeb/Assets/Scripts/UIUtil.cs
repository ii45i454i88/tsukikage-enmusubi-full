using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Tsukikage
{
    /// <summary>UI 构建工具：全部界面用代码生成，避免手工场景。</summary>
    public static class UIUtil
    {
        public static Font BodyFont;
        public static Font TitleFont;
        public static Canvas Canvas;
        public static readonly Color Ink = new Color(0.13f, 0.11f, 0.14f, 1f);
        public static readonly Color Pink = new Color(0.94f, 0.55f, 0.62f, 1f);
        public static readonly Color DeepPink = new Color(0.80f, 0.35f, 0.45f, 1f);
        public static readonly Color Cream = new Color(0.98f, 0.95f, 0.90f, 1f);
        public static readonly Color Night = new Color(0.06f, 0.08f, 0.14f, 1f);
        public static readonly Color Gold = new Color(0.95f, 0.82f, 0.55f, 1f);
        public static readonly Color ShioColor = new Color(0.98f, 0.78f, 0.30f, 1f);
        public static readonly Color SuiColor = new Color(0.93f, 0.75f, 0.78f, 1f);

        private static Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();

        public static void InitFonts()
        {
            BodyFont = Resources.Load<Font>("Fonts/simhei");
            TitleFont = Resources.Load<Font>("Fonts/stsong");
            if (BodyFont == null) BodyFont = Resources.Load<Font>("Fonts/stsong");
            if (TitleFont == null) TitleFont = BodyFont;
            if (BodyFont == null)
            {
                BodyFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "Droid Sans Fallback", "Arial" }, 30);
                TitleFont = BodyFont;
            }
        }

        public static Sprite Solid(Color c)
        {
            string key = "solid" + ColorUtility.ToHtmlStringRGBA(c);
            if (_spriteCache.TryGetValue(key, out var s)) return s;
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var px = new Color32[64];
            for (int i = 0; i < 64; i++) px[i] = c;
            tex.SetPixels32(px);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            s = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache[key] = s;
            return s;
        }

        /// <summary>圆角 9-slice 贴图。</summary>
        public static Sprite Round(int size, int radius, Color fill)
        {
            string key = string.Format("round{0}_{1}_{2}", size, radius, ColorUtility.ToHtmlStringRGBA(fill));
            if (_spriteCache.TryGetValue(key, out var s)) return s;
            int n = size;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = 0, dy = 0;
                    if (x < radius) dx = radius - x; else if (x >= n - radius) dx = x - (n - radius - 1);
                    if (y < radius) dy = radius - y; else if (y >= n - radius) dy = y - (n - radius - 1);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    var c = fill;
                    c.a *= a;
                    px[y * n + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float b = radius;
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(b, b, b, b));
            _spriteCache[key] = s;
            return s;
        }

        public static Sprite Gradient(Color top, Color bottom, int h = 128)
        {
            string key = "grad" + ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom) + h;
            if (_spriteCache.TryGetValue(key, out var s)) return s;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false);
            var px = new Color32[4 * h];
            for (int y = 0; y < h; y++)
            {
                var c = Color.Lerp(bottom, top, y / (float)(h - 1));
                for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            s = Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache[key] = s;
            return s;
        }

        /// <summary>水平渐变（左 → 右）。</summary>
        public static Sprite GradientH(Color left, Color right, int w = 128)
        {
            string key = "gradh" + ColorUtility.ToHtmlStringRGBA(left) + ColorUtility.ToHtmlStringRGBA(right) + w;
            if (_spriteCache.TryGetValue(key, out var s)) return s;
            var tex = new Texture2D(w, 4, TextureFormat.RGBA32, false);
            var px = new Color32[w * 4];
            for (int x = 0; x < w; x++)
            {
                var c = Color.Lerp(left, right, x / (float)(w - 1));
                for (int y = 0; y < 4; y++) px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            s = Sprite.Create(tex, new Rect(0, 0, w, 4), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache[key] = s;
            return s;
        }

        public static Sprite Heart(Color c)
        {
            string key = "heart" + ColorUtility.ToHtmlStringRGBA(c);
            if (_spriteCache.TryGetValue(key, out var s)) return s;
            int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float fx = (x / (float)(n - 1) - 0.5f) * 2.4f;
                    float fy = (y / (float)(n - 1) - 0.5f) * 2.4f;
                    float a = fx * fx + fy * fy - 1f;
                    bool inside = a * a * a - fx * fx * fy * fy * fy <= 0f;
                    Color cc = inside ? c : new Color(0, 0, 0, 0);
                    px[y * n + x] = cc;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache[key] = s;
            return s;
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Img(Transform parent, Sprite sprite, Color color, string name = "img")
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft,
            bool title = false, string name = "label")
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = title ? TitleFont : BodyFont;
            t.fontSize = size;
            t.color = color;
            t.text = text;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.32f;
            t.supportRichText = true;
            return t;
        }

        public static Button Btn(Transform parent, string text, Vector2 size, Color fill, Color textColor, int fontSize = 30,
            Action onClick = null, string name = "btn")
        {
            var rt = Rect(parent, name);
            rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Round(64, 18, fill);
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            var label = Label(rt, text, fontSize, textColor, TextAnchor.MiddleCenter, false, "text");
            Stretch((RectTransform)label.transform, 12, 4, 12, 4);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static InputField Input(Transform parent, string value, int fontSize, Vector2 size, Action<string> onChange)
        {
            var rt = Rect(parent, "input");
            rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Round(48, 14, new Color(1f, 1f, 1f, 0.12f));
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;

            var textRt = Rect(rt, "text");
            Stretch(textRt, 16, 4, 16, 4);
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = BodyFont;
            text.fontSize = fontSize;
            text.color = new Color(1f, 0.97f, 0.94f);
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;

            var phRt = Rect(rt, "placeholder");
            Stretch(phRt, 16, 4, 16, 4);
            var ph = phRt.gameObject.AddComponent<Text>();
            ph.font = BodyFont;
            ph.fontSize = fontSize;
            ph.color = new Color(1f, 1f, 1f, 0.32f);
            ph.alignment = TextAnchor.MiddleLeft;
            ph.text = "输入名字";
            ph.raycastTarget = false;

            var input = rt.gameObject.AddComponent<InputField>();
            input.textComponent = text;
            input.placeholder = ph;
            input.targetGraphic = img;
            input.characterLimit = 8;
            input.lineType = InputField.LineType.SingleLine;
            input.text = value;
            if (onChange != null) input.onValueChanged.AddListener(v => onChange(v));
            return input;
        }

        public static Slider Slider(Transform parent, float value, Vector2 size, Action<float> onChange)
        {
            var rt = Rect(parent, "slider");
            rt.sizeDelta = size;
            var slider = rt.gameObject.AddComponent<Slider>();
            var bg = Img(rt, Round(32, 12, new Color(1, 1, 1, 0.18f)), Color.white, "bg");
            Stretch((RectTransform)bg.transform);
            // V4.2.6：Img() 默认把 raycastTarget 关掉，Slider 本身又不是 Graphic，
            // 结果整条滑条收不到点击和拖动，设置界面看起来能点其实完全没反应。
            // 这里把背景重新打开作为命中区域，Slider 才有东西可拖。
            bg.raycastTarget = true;
            var area = Rect(rt, "fillArea");
            Stretch(area, 10, 8, 10, 8);
            var fill = Img(area, Round(32, 10, Pink), Color.white, "fill");
            var frt = (RectTransform)fill.transform;
            frt.anchorMin = new Vector2(0, 0);
            frt.anchorMax = new Vector2(0, 1);
            frt.sizeDelta = new Vector2(20, 0);
            var handle = Img(rt, Heart(Color.white), Color.white, "handle");
            var hrt = (RectTransform)handle.transform;
            hrt.sizeDelta = new Vector2(34, 34);
            slider.fillRect = frt;
            slider.handleRect = hrt;
            slider.targetGraphic = handle;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = value;
            if (onChange != null) slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }

        public static Canvas CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // 横屏手机普遍比 16:9 更宽：按高度匹配，保证 1080 高的面板完整显示；
            // 3:2 附近折中；4:3 / 5:4 平板改为按宽度匹配，给固定宽度面板留出左右边距，避免贴边或裁切。
            float aspect = Screen.width / Mathf.Max(1f, Screen.height);
            scaler.matchWidthOrHeight = aspect >= 1.6f ? 1f : (aspect >= 1.4f ? 0.5f : 0f);
            if (UnityEngine.Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(UnityEngine.EventSystems.StandaloneInputModule));
                UnityEngine.Object.DontDestroyOnLoad(es);
            }
            return canvas;
        }

        public static string Colored(string text, string hex)
        {
            return "<color=#" + hex + ">" + text + "</color>";
        }
    }
}
