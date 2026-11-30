using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Ilsum
{
    /// <summary>월드 공간 데미지/상태 텍스트. TextMeshPro 오브젝트를 풀링하고, FloatText.slot 으로 1:1 매핑한다.</summary>
    public sealed class TextLayer
    {
        readonly Transform _parent;
        readonly TMP_FontAsset _font;
        readonly List<TextMeshPro> _tmps = new List<TextMeshPro>(32);
        readonly List<bool> _taken = new List<bool>(32);
        readonly List<bool> _mark = new List<bool>(32);

        public TextLayer(Transform parent, TMP_FontAsset font) { _parent = parent; _font = font; }

        TextMeshPro Create()
        {
            var go = new GameObject("FloatText");
            go.transform.SetParent(_parent, false);
            var t = go.AddComponent<TextMeshPro>();
            t.font = _font;
            t.isOrthographic = true;                       // fontSize 를 월드 단위(원본 px)로 사용
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.rectTransform.sizeDelta = new Vector2(240f, 60f);
            t.outlineWidth = 0.22f;
            t.outlineColor = new Color32(0, 0, 0, 255);
            t.sortingOrder = 5;                            // 메시(0,1) 위
            go.SetActive(false);
            return t;
        }

        int Acquire()
        {
            for (int i = 0; i < _tmps.Count; i++) if (!_taken[i]) { _taken[i] = true; return i; }
            _tmps.Add(Create()); _taken.Add(true); _mark.Add(false);
            return _tmps.Count - 1;
        }

        public void Sync(GameSim s)
        {
            for (int i = 0; i < _mark.Count; i++) _mark[i] = false;

            for (int i = 0; i < s.texts.Count; i++)
            {
                var ft = s.texts[i];
                TextMeshPro t;
                if (ft.slot < 0 || ft.slot >= _tmps.Count)
                {
                    ft.slot = Acquire();
                    t = _tmps[ft.slot];
                    t.text = ft.txt;
                    t.fontSize = ft.size;
                    t.gameObject.SetActive(true);
                }
                else t = _tmps[ft.slot];
                _mark[ft.slot] = true;

                float a = K.Clamp(ft.life / ft.max * 1.6f, 0f, 1f);
                var c = ft.col; c.a = (byte)(a * 255f);
                t.color = c;
                t.outlineColor = new Color32(0, 0, 0, c.a);
                t.transform.localPosition = new Vector3(ft.x, -ft.y, 0f);   // 시뮬레이션 y 아래 방향 → 월드 y 위 방향
            }

            for (int i = 0; i < _tmps.Count; i++)
            {
                if (_taken[i] && !_mark[i]) { _taken[i] = false; _tmps[i].gameObject.SetActive(false); }
            }
        }
    }
}
