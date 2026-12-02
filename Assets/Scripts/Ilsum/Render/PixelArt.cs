using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>아틀라스 안의 스프라이트 하나. uv 는 정규화 좌표, w/h 는 텍셀 크기.</summary>
    public struct SpriteRef
    {
        public Rect uv;
        public int w, h;
        public bool valid;
    }

    /// <summary>
    /// 코드로 정의한 픽셀아트(ASCII 그리드)를 실행 시 아틀라스 텍스처 한 장으로 구워 둔다.
    /// PNG 에셋이 없어 빌드 용량이 늘지 않고, 색/형태 수정이 쉽다.
    /// 그리드 문자는 팔레트(Pal) 문자이며 '.' 은 투명. 스프라이트에는 자동으로 1px 외곽선과 흰색 피격 실루엣("이름#f")을 만든다.
    /// </summary>
    public static class PixelArt
    {
        public const int AtlasSize = 512;

        // 공용 팔레트 (80년대 아케이드 느낌의 포화된 색)
        public static readonly Dictionary<char, Color32> Pal = new Dictionary<char, Color32>
        {
            { 'k', K.Hex(0x1b1424) },   // 외곽선/잉크
            { 'w', K.Hex(0xf4f0e8) }, { 'g', K.Hex(0xb4bac8) }, { 'G', K.Hex(0x6a7088) },
            { 'r', K.Hex(0xd8382c) }, { 'R', K.Hex(0x7c1c20) }, { 'o', K.Hex(0xf08a30) },
            { 'y', K.Hex(0xffd23c) }, { 'Y', K.Hex(0xb8861c) },
            { 'b', K.Hex(0x8a5a30) }, { 'B', K.Hex(0x52341c) },
            { 's', K.Hex(0xf2b88a) }, { 'S', K.Hex(0xc8805a) },
            { 'u', K.Hex(0x3c6ae0) }, { 'U', K.Hex(0x20388c) }, { 'c', K.Hex(0x58c8f0) },
            { 'p', K.Hex(0xa040c8) }, { 'P', K.Hex(0x5a2480) },
            { 'n', K.Hex(0x38b050) }, { 'N', K.Hex(0x1c6030) },
            { 'e', K.Hex(0xd8d0b8) }, { 'E', K.Hex(0x8a8478) },
        };

        public static readonly Color32 Ink = K.Hex(0x1b1424);

        static Texture2D _atlas;
        static Dictionary<string, SpriteRef> _map;

        // 빌드 중 상태
        static Color32[] _buf;
        static int _cx, _cy, _rowH;

        public static Texture2D Atlas { get { Ensure(); return _atlas; } }

        public static SpriteRef Get(string name)
        {
            Ensure();
            SpriteRef s;
            if (_map.TryGetValue(name, out s)) return s;
            Debug.LogWarning("[Ilsum] 스프라이트 없음: " + name);
            return default(SpriteRef);
        }

        static void Ensure()
        {
            if (_atlas != null) return;
            _map = new Dictionary<string, SpriteRef>();
            _buf = new Color32[AtlasSize * AtlasSize];
            _cx = 0; _cy = 0; _rowH = 0;

            ArtTiles.Register();
            ArtHeroes.Register();
            ArtEnemies.Register();
            ArtSprites.Register();

            // 버퍼는 위→아래 순서로 채웠으므로 텍스처(아래→위)에 맞게 뒤집는다.
            var flipped = new Color32[_buf.Length];
            for (int y = 0; y < AtlasSize; y++)
                Array.Copy(_buf, y * AtlasSize, flipped, (AtlasSize - 1 - y) * AtlasSize, AtlasSize);

            _atlas = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "IlsumPixelAtlas"
            };
            _atlas.SetPixels32(flipped);
#if UNITY_EDITOR
            _atlas.Apply(false, false);      // 에디터에서는 PNG 내보내기(아트 확인)를 위해 읽기 가능 상태 유지
#else
            _atlas.Apply(false, true);       // 빌드에서는 CPU 복사본을 버려 메모리 절약
#endif
            _buf = null;
        }

        // ───────── 등록 API (Art* 클래스에서 호출) ─────────

        /// <summary>
        /// ASCII 그리드를 cell x cell 칸 중앙에 배치해 등록한다.
        /// remap 으로 문자 → 색을 덮어쓸 수 있다(직업별 팔레트 스왑).
        /// </summary>
        public static void Grid(string name, string[] rows, int cell, bool outline = true, bool flash = true,
                                Dictionary<char, Color32> remap = null, int scale = 1)
        {
            int h = rows.Length, w = 0;
            for (int i = 0; i < rows.Length; i++) w = Mathf.Max(w, rows[i].Length);
            int sw = w * scale, sh = h * scale;
            if (sw > cell || sh > cell) Debug.LogWarning("[Ilsum] 스프라이트가 칸보다 큼: " + name + " " + sw + "x" + sh + " > " + cell);

            var px = new Color32[cell * cell];
            int ox = (cell - sw) / 2, oy = (cell - sh) / 2;
            for (int y = 0; y < h; y++)
            {
                string row = rows[y];
                for (int x = 0; x < w; x++)
                {
                    char ch = x < row.Length ? row[x] : '.';
                    if (ch == '.' || ch == ' ') continue;
                    Color32 c;
                    if (remap != null && remap.TryGetValue(ch, out c)) { }
                    else if (!Pal.TryGetValue(ch, out c)) { Debug.LogWarning("[Ilsum] 알 수 없는 팔레트 문자 '" + ch + "' in " + name); continue; }
                    // scale 배로 키워 찍는다 (그리드 한 칸 = scale x scale 픽셀)
                    for (int dy = 0; dy < scale; dy++)
                        for (int dx = 0; dx < scale; dx++)
                        {
                            int px0 = x * scale + dx + ox, py0 = y * scale + dy + oy;
                            if (px0 >= 0 && py0 >= 0 && px0 < cell && py0 < cell) px[py0 * cell + px0] = c;
                        }
                }
            }
            if (outline) AddOutline(px, cell);
            Pack(name, px, cell, cell);
            if (flash) Pack(name + "#f", Silhouette(px), cell, cell);
        }

        /// <summary>이미 만든 픽셀 배열(타일 등)을 등록한다.</summary>
        public static void Pixels(string name, Color32[] px, int w, int h) { Pack(name, px, w, h); }

        /// <summary>픽셀 배열과 흰색 피격 실루엣("이름#f")을 함께 등록한다 (프로시저럴 스프라이트용).</summary>
        public static void PixelsWithFlash(string name, Color32[] px, int w, int h)
        {
            Pack(name, px, w, h);
            Pack(name + "#f", Silhouette(px), w, h);
        }

        // ───────── 내부 ─────────
        static void AddOutline(Color32[] px, int n)
        {
            var copy = (Color32[])px.Clone();
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (copy[y * n + x].a != 0) continue;
                    bool near = (x > 0 && copy[y * n + x - 1].a != 0) || (x < n - 1 && copy[y * n + x + 1].a != 0) ||
                                (y > 0 && copy[(y - 1) * n + x].a != 0) || (y < n - 1 && copy[(y + 1) * n + x].a != 0);
                    if (near) px[y * n + x] = Ink;
                }
        }

        static Color32[] Silhouette(Color32[] px)
        {
            var o = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++) if (px[i].a != 0) o[i] = new Color32(255, 255, 255, 255);
            return o;
        }

        static void Pack(string name, Color32[] px, int w, int h)
        {
            if (_cx + w > AtlasSize) { _cx = 0; _cy += _rowH; _rowH = 0; }
            if (_cy + h > AtlasSize) { Debug.LogError("[Ilsum] 아틀라스가 가득 참: " + name); return; }
            for (int y = 0; y < h; y++)
                Array.Copy(px, y * w, _buf, (_cy + y) * AtlasSize + _cx, w);
            _map[name] = new SpriteRef
            {
                uv = new Rect((float)_cx / AtlasSize, 1f - (float)(_cy + h) / AtlasSize, (float)w / AtlasSize, (float)h / AtlasSize),
                w = w, h = h, valid = true
            };
            _cx += w; _rowH = Mathf.Max(_rowH, h);
        }
    }
}
