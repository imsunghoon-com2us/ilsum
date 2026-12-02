using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 월드 위치를 따라다니는 데미지/상태 텍스트. 월드는 저해상도 RT 로 그려지므로 텍스트는 HUD 캔버스(풀 해상도)에
    /// TextMeshProUGUI 로 올려 또렷하게 보이게 한다. 객체는 풀링하고 FloatText.slot 으로 1:1 매핑한다.
    /// </summary>
    public sealed class TextLayer
    {
        readonly RectTransform _root;
        readonly TMP_FontAsset _font;
        readonly List<TextMeshProUGUI> _tmps = new List<TextMeshProUGUI>(32);
        readonly List<bool> _taken = new List<bool>(32);
        readonly List<bool> _mark = new List<bool>(32);

        public TextLayer(RectTransform root, TMP_FontAsset font) { _root = root; _font = font; }

        TextMeshProUGUI Create()
        {
            var rt = UiKit.Rect("FloatText", _root);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = _font;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            rt.sizeDelta = new Vector2(240f, 60f);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            t.outlineWidth = 0.22f;
            t.outlineColor = new Color32(0, 0, 0, 255);
            rt.gameObject.SetActive(false);
            return t;
        }

        int Acquire()
        {
            for (int i = 0; i < _tmps.Count; i++) if (!_taken[i]) { _taken[i] = true; return i; }
            _tmps.Add(Create()); _taken.Add(true); _mark.Add(false);
            return _tmps.Count - 1;
        }

        public void Sync(GameSim s, PixelView pv)
        {
            for (int i = 0; i < _mark.Count; i++) _mark[i] = false;

            for (int i = 0; i < s.texts.Count; i++)
            {
                var ft = s.texts[i];
                TextMeshProUGUI t;
                if (ft.slot < 0 || ft.slot >= _tmps.Count)
                {
                    ft.slot = Acquire();
                    t = _tmps[ft.slot];
                    t.text = ft.txt;
                    t.fontSize = ft.size * Display.S;                  // 원본은 월드 px → CSS px 환산
                    t.gameObject.SetActive(true);
                }
                else t = _tmps[ft.slot];
                _mark[ft.slot] = true;

                float a = K.Clamp(ft.life / ft.max * 1.6f, 0f, 1f);
                var c = ft.col; c.a = (byte)(a * 255f);
                t.color = c;
                t.outlineColor = new Color32(0, 0, 0, c.a);
                var css = pv.SimToCss(ft.x, ft.y);
                t.rectTransform.anchoredPosition = new Vector2(css.x, -css.y);   // UI 는 y 위가 +
            }

            for (int i = 0; i < _tmps.Count; i++)
            {
                if (_taken[i] && !_mark[i]) { _taken[i] = false; _tmps[i].gameObject.SetActive(false); }
            }
        }
    }
}
