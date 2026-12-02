using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ilsum
{
    /// <summary>그리는 순서(아래 → 위). 각 레이어는 메시 하나 = 드로우콜 하나.</summary>
    public enum Layer
    {
        Ground = 0,     // 스프라이트: 바닥/벽/장식
        Shapes = 1,     // 도형(알파): 그림자, 텔레그래프
        Sprites = 2,    // 스프라이트: 아이템, 적, 플레이어
        Overlay = 3,    // 도형(알파): HP 바, 경고 표시, 무기
        Additive = 4,   // 도형(가산): 이펙트, 파티클, 빛
    }

    /// <summary>
    /// 캔버스 2D 드로잉을 대체하는 즉시모드 메시 배처.
    /// 레이어 5개(스프라이트 2 + 알파 도형 2 + 가산 1)만 사용해 드로우콜을 5회로 유지한다(WebGL 대응).
    /// 입력 좌표는 원본 시뮬레이션 좌표(y 아래 방향)이며, 정점 출력 시 y 를 뒤집는다.
    /// </summary>
    public sealed class Gfx
    {
        sealed class Batch
        {
            public Mesh mesh;
            public readonly List<Vector3> v = new List<Vector3>(4096);
            public readonly List<Color32> c = new List<Color32>(4096);
            public readonly List<Vector2> uv = new List<Vector2>(4096);
            public readonly List<int> t = new List<int>(8192);
        }

        const int LayerCount = 5;
        readonly Batch[] _b = new Batch[LayerCount];
        Batch _cur;

        // 현재 변환(translate + rotate)
        float _tx, _ty, _cs = 1f, _sn;

        /// <summary>월드 1픽셀(= 스프라이트 1텍셀)의 월드 크기.</summary>
        public const float Px = K.WorldPerPx;

        public Gfx(Material alphaMat, Material addMat, Material spriteMat, Transform parent)
        {
            Create(Layer.Ground, "Gfx.Ground", spriteMat, parent);
            Create(Layer.Shapes, "Gfx.Shapes", alphaMat, parent);
            Create(Layer.Sprites, "Gfx.Sprites", spriteMat, parent);
            Create(Layer.Overlay, "Gfx.Overlay", alphaMat, parent);
            Create(Layer.Additive, "Gfx.Additive", addMat, parent);
            _cur = _b[(int)Layer.Shapes];
        }

        void Create(Layer layer, string name, Material mat, Transform parent)
        {
            var b = new Batch();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = (int)layer;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            b.mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            b.mesh.MarkDynamic();
            mf.sharedMesh = b.mesh;
            _b[(int)layer] = b;
        }

        public void Begin()
        {
            for (int i = 0; i < LayerCount; i++)
            {
                var b = _b[i];
                b.v.Clear(); b.c.Clear(); b.uv.Clear(); b.t.Clear();
            }
            _cur = _b[(int)Layer.Shapes];
            ResetXf();
        }

        public void End()
        {
            for (int i = 0; i < LayerCount; i++) Upload(_b[i]);
        }

        static void Upload(Batch b)
        {
            var m = b.mesh;
            m.Clear();
            if (b.v.Count == 0) return;
            m.SetVertices(b.v);
            m.SetColors(b.c);
            m.SetUVs(0, b.uv);
            m.SetTriangles(b.t, 0, false);
            m.bounds = new Bounds(Vector3.zero, new Vector3(4000f, 4000f, 10f));
        }

        public void Use(Layer l) { _cur = _b[(int)l]; }
        public void Alpha() { Use(Layer.Shapes); }
        public void Additive() { Use(Layer.Additive); }

        public void Xf(float x, float y, float rot)
        {
            _tx = x; _ty = y; _cs = Mathf.Cos(rot); _sn = Mathf.Sin(rot);
        }

        public void ResetXf() { _tx = 0f; _ty = 0f; _cs = 1f; _sn = 0f; }

        public static Color32 A(Color32 c, float a)
        {
            c.a = (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * a), 0, 255);
            return c;
        }

        public static Color32 Rgba(byte r, byte g, byte b, float a)
        {
            return new Color32(r, g, b, (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
        }

        int V(float x, float y, Color32 col) { return V(x, y, col, 0f, 0f); }

        int V(float x, float y, Color32 col, float u, float v)
        {
            float wx = _tx + x * _cs - y * _sn;
            float wy = _ty + x * _sn + y * _cs;
            _cur.v.Add(new Vector3(wx, -wy, 0f));
            _cur.c.Add(col);
            _cur.uv.Add(new Vector2(u, v));
            return _cur.v.Count - 1;
        }

        void Tri(int a, int b, int c) { _cur.t.Add(a); _cur.t.Add(b); _cur.t.Add(c); }

        // ───────── 스프라이트 ─────────
        /// <summary>
        /// 스프라이트를 (cx,cy) 중심에 그린다. 회전이 없을 때는 텍셀 격자에 스냅해 픽셀이 뭉개지지 않게 한다.
        /// </summary>
        public void Sprite(SpriteRef s, float cx, float cy, Color32 tint, bool flipX = false)
        {
            if (!s.valid) return;
            float w = s.w * Px, h = s.h * Px;
            float x0 = cx - w * 0.5f, y0 = cy - h * 0.5f;
            if (_sn == 0f && _cs == 1f)
            {
                x0 = Mathf.Round(x0 / Px) * Px;
                y0 = Mathf.Round(y0 / Px) * Px;
            }
            float x1 = x0 + w, y1 = y0 + h;
            float u0 = s.uv.xMin, u1 = s.uv.xMax, v0 = s.uv.yMin, v1 = s.uv.yMax;
            if (flipX) { float t = u0; u0 = u1; u1 = t; }
            int a = V(x0, y0, tint, u0, v1), b = V(x1, y0, tint, u1, v1), c = V(x1, y1, tint, u1, v0), d = V(x0, y1, tint, u0, v0);
            Tri(a, b, c); Tri(a, c, d);
        }

        // ───────── 도형 ─────────
        public void Tri(float x0, float y0, float x1, float y1, float x2, float y2, Color32 col)
        {
            int a = V(x0, y0, col), b = V(x1, y1, col), c = V(x2, y2, col);
            Tri(a, b, c);
        }

        public void Quad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, Color32 col)
        {
            int a = V(x0, y0, col), b = V(x1, y1, col), c = V(x2, y2, col), d = V(x3, y3, col);
            Tri(a, b, c); Tri(a, c, d);
        }

        static int Seg(float r) { return r < 6f ? 10 : r < 20f ? 18 : r < 60f ? 28 : 40; }

        public void Circle(float cx, float cy, float r, Color32 col)
        {
            int n = Seg(r);
            int c0 = V(cx, cy, col);
            int first = -1, prev = -1;
            for (int i = 0; i < n; i++)
            {
                float a = (float)i / n * K.TAU;
                int p = V(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, col);
                if (first < 0) first = p;
                if (prev >= 0) Tri(c0, prev, p);
                prev = p;
            }
            Tri(c0, prev, first);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 col)
        {
            int n = Seg(Mathf.Max(rx, ry));
            int c0 = V(cx, cy, col);
            int first = -1, prev = -1;
            for (int i = 0; i < n; i++)
            {
                float a = (float)i / n * K.TAU;
                int p = V(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry, col);
                if (first < 0) first = p;
                if (prev >= 0) Tri(c0, prev, p);
                prev = p;
            }
            Tri(c0, prev, first);
        }

        /// <summary>원 테두리 (선 굵기 w 가 반지름 기준 중심선).</summary>
        public void Ring(float cx, float cy, float r, float w, Color32 col)
        {
            Arc(cx, cy, r, 0f, K.TAU, w, col);
        }

        /// <summary>호 테두리. a0 → a1 방향으로 전개한다.</summary>
        public void Arc(float cx, float cy, float R, float a0, float a1, float w, Color32 col)
        {
            float span = a1 - a0;
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(span) / (K.TAU / Seg(R))));
            float ri = Mathf.Max(0f, R - w * 0.5f), ro = R + w * 0.5f;
            int pi = -1, po = -1;
            for (int i = 0; i <= n; i++)
            {
                float a = a0 + span * i / n;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                int vi = V(cx + ca * ri, cy + sa * ri, col);
                int vo = V(cx + ca * ro, cy + sa * ro, col);
                if (pi >= 0) { Tri(pi, po, vo); Tri(pi, vo, vi); }
                pi = vi; po = vo;
            }
        }

        public void Line(float x0, float y0, float x1, float y1, float w, Color32 col, bool cap)
        {
            float dx = x1 - x0, dy = y1 - y0, len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.0001f) { if (cap) Circle(x0, y0, w * 0.5f, col); return; }
            float nx = -dy / len * w * 0.5f, ny = dx / len * w * 0.5f;
            Quad(x0 + nx, y0 + ny, x1 + nx, y1 + ny, x1 - nx, y1 - ny, x0 - nx, y0 - ny, col);
            if (cap) { Circle(x0, y0, w * 0.5f, col); Circle(x1, y1, w * 0.5f, col); }
        }

        /// <summary>중심에서 별 모양(star-shaped)으로 펼쳐지는 다각형 채우기.</summary>
        public void Fan(float cx, float cy, List<Vector2> pts, Color32 col)
        {
            int n = pts.Count;
            int c0 = V(cx, cy, col);
            int first = -1, prev = -1;
            for (int i = 0; i < n; i++)
            {
                int p = V(pts[i].x, pts[i].y, col);
                if (first < 0) first = p;
                if (prev >= 0) Tri(c0, prev, p);
                prev = p;
            }
            Tri(c0, prev, first);
        }

        public void PolyStroke(List<Vector2> pts, float w, Color32 col)
        {
            int n = pts.Count;
            for (int i = 0; i < n; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % n];
                Line(a.x, a.y, b.x, b.y, w, col, true);
            }
        }

        public void Rect(float x, float y, float w, float h, Color32 col)
        {
            Quad(x, y, x + w, y, x + w, y + h, x, y + h, col);
        }

        public void RectStroke(float x, float y, float w, float h, float lw, Color32 col)
        {
            Line(x, y, x + w, y, lw, col, true);
            Line(x + w, y, x + w, y + h, lw, col, true);
            Line(x + w, y + h, x, y + h, lw, col, true);
            Line(x, y + h, x, y, lw, col, true);
        }

        /// <summary>부채꼴 채우기 (중심 → 호).</summary>
        public void Pie(float cx, float cy, float R, float a0, float a1, Color32 col)
        {
            float span = a1 - a0;
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(span) / (K.TAU / Seg(R))));
            int c0 = V(cx, cy, col);
            int prev = -1;
            for (int i = 0; i <= n; i++)
            {
                float a = a0 + span * i / n;
                int p = V(cx + Mathf.Cos(a) * R, cy + Mathf.Sin(a) * R, col);
                if (prev >= 0) Tri(c0, prev, p);
                prev = p;
            }
        }
    }
}
