using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ilsum
{
    /// <summary>UGUI 를 코드로 구성하기 위한 헬퍼. 스프라이트는 전부 런타임에 절차 생성한다(에셋 불필요).</summary>
    public static class UiKit
    {
        public static TMP_FontAsset Font;

        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        static Sprite Make(string key, int w, int h, Func<int, int, Color32> px, Vector4 border = default(Vector4))
        {
            Sprite s;
            if (_cache.TryGetValue(key, out s)) return s;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = key };
            var arr = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) arr[y * w + x] = px(x, y);
            tex.SetPixels32(arr);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            s.name = key;
            _cache[key] = s;
            return s;
        }

        static byte A8(float a) { return (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255); }

        public static Sprite White { get { return Make("white", 4, 4, (x, y) => new Color32(255, 255, 255, 255)); } }

        public static Sprite Disc
        {
            get
            {
                return Make("disc", 128, 128, (x, y) =>
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64, 64));
                    return new Color32(255, 255, 255, A8(64f - d + 0.5f));
                });
            }
        }

        /// <summary>두께 비율(반지름 대비)이 정해진 링. thickness 는 텍스처 px (128 기준).</summary>
        public static Sprite RingSprite(float thicknessTexPx)
        {
            return Make("ring" + thicknessTexPx, 128, 128, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64, 64));
                float outer = 64f - d + 0.5f, inner = d - (64f - thicknessTexPx) + 0.5f;
                return new Color32(255, 255, 255, A8(Mathf.Min(outer, inner)));
            });
        }

        const int RR = 20;   // 둥근 사각형 모서리 반경 (텍스처 px), 9-slice 경계와 동일

        static float RoundDist(int x, int y, int size)
        {
            float cx = Mathf.Clamp(x + 0.5f, RR, size - RR), cy = Mathf.Clamp(y + 0.5f, RR, size - RR);
            return Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
        }

        /// <summary>둥근 사각형(채움). 9-slice 이므로 Image.type=Sliced + pixelsPerUnitMultiplier 로 모서리 크기를 조절.</summary>
        public static Sprite RoundRect
        {
            get
            {
                return Make("round", 64, 64, (x, y) => new Color32(255, 255, 255, A8(RR - RoundDist(x, y, 64) + 0.5f)),
                    new Vector4(RR, RR, RR, RR));
            }
        }

        public static Sprite RoundRectLine
        {
            get
            {
                return Make("roundline", 64, 64, (x, y) =>
                {
                    float d = RoundDist(x, y, 64);
                    float outer = RR - d + 0.5f, inner = d - (RR - 2.5f) + 0.5f;
                    // 직선 구간도 테두리가 보이도록 경계까지의 거리로 계산
                    float edge = Mathf.Min(Mathf.Min(x + 0.5f, 63.5f - x), Mathf.Min(y + 0.5f, 63.5f - y));
                    bool inCorner = (x < RR || x >= 64 - RR) && (y < RR || y >= 64 - RR);
                    float a = inCorner ? Mathf.Min(outer, inner) : Mathf.Clamp01(2.5f - edge + 0.5f) * Mathf.Clamp01(edge + 0.5f);
                    return new Color32(255, 255, 255, A8(a));
                }, new Vector4(RR, RR, RR, RR));
            }
        }

        /// <summary>중앙 투명 → 가장자리 불투명 비네트 (원본의 radial-gradient).</summary>
        public static Sprite Vignette
        {
            get
            {
                return Make("vignette", 128, 128, (x, y) =>
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64, 64)) / 64f;
                    float a = Mathf.Clamp01((d - 0.3f) / 0.75f);
                    return new Color32(255, 255, 255, A8(a * a * (3f - 2f * a)));
                });
            }
        }

        /// <summary>타이틀 배경 (ellipse at 50% 35%, 파랑 → 거의 검정).</summary>
        public static Sprite TitleBg
        {
            get
            {
                return Make("titlebg", 128, 128, (x, y) =>
                {
                    float u = (x + 0.5f) / 128f, v = 1f - (y + 0.5f) / 128f;       // v: 위가 0
                    float d = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.35f) * (v - 0.35f)) / 0.7f;
                    float t = Mathf.Clamp01(d);
                    byte r = (byte)Mathf.Lerp(40f, 7f, t), g = (byte)Mathf.Lerp(48f, 9f, t), b = (byte)Mathf.Lerp(110f, 19f, t);
                    return new Color32(r, g, b, A8(Mathf.Lerp(0.55f, 0.94f, t)));
                });
            }
        }

        public static Sprite VGradient(Color32 top, Color32 bottom)
        {
            return Make("vg" + top.r + top.g + top.b + bottom.r + bottom.g + bottom.b, 4, 32, (x, y) =>
            {
                float t = y / 31f;   // y=0 이 아래
                return Color32.Lerp(bottom, top, t);
            });
        }

        // ───────── 팩토리 ─────────
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Color color, bool sliced = false, float ppuMul = 1f)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            if (sliced) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = ppuMul; }
            return img;
        }

        public static TextMeshProUGUI Txt(string name, Transform parent, string text, float size, Color color,
                                          TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Font; t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        public static void Anchor(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        public static void Stretch(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
        }

        public static Color C(Color32 c, float a = 1f) { var col = (Color)c; col.a *= a; return col; }
    }
}
