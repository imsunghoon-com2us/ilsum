using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ilsum
{
    /// <summary>
    /// 캔버스 2D 드로잉을 대체하는 즉시모드 메시 배처.
    /// 알파 블렌드 / 가산 블렌드 두 개의 메시만 사용해 드로우콜을 2회로 유지한다(WebGL 대응).
    /// 입력 좌표는 원본 시뮬레이션 좌표(y 아래 방향)이며, 정점 출력 시 y 를 뒤집는다.
    /// </summary>
    public sealed class Gfx
    {
        sealed class Batch
        {
            public Mesh mesh;
            public readonly List<Vector3> v = new List<Vector3>(8192);
            public readonly List<Color32> c = new List<Color32>(8192);
            public readonly List<int> t = new List<int>(16384);
        }

        readonly Batch _alpha = new Batch();
        readonly Batch _add = new Batch();
        Batch _cur;

        // 현재 변환(translate + rotate)
        float _tx, _ty, _cs = 1f, _sn;

        public Gfx(Material alphaMat, Material addMat, Transform parent)
        {
            Create(_alpha, "Gfx.Alpha", alphaMat, 0, parent);
            Create(_add, "Gfx.Additive", addMat, 1, parent);
            _cur = _alpha;
        }

        static void Create(Batch b, string name, Material mat, int order, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            b.mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            b.mesh.MarkDynamic();
            mf.sharedMesh = b.mesh;
        }

        public void Begin()
        {
            _alpha.v.Clear(); _alpha.c.Clear(); _alpha.t.Clear();
            _add.v.Clear(); _add.c.Clear(); _add.t.Clear();
            _cur = _alpha;
            ResetXf();
        }

        public void End()
        {
            Upload(_alpha);
            Upload(_add);
        }

        static void Upload(Batch b)
        {
            var m = b.mesh;
            m.Clear();
            if (b.v.Count == 0) return;
            m.SetVertices(b.v);
            m.SetColors(b.c);
            m.SetTriangles(b.t, 0, false);
            m.bounds = new Bounds(Vector3.zero, new Vector3(4000f, 4000f, 10f));
        }

        public void Alpha() { _cur = _alpha; }
        public void Additive() { _cur = _add; }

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

        int V(float x, float y, Color32 col)
        {
            float wx = _tx + x * _cs - y * _sn;
            float wy = _ty + x * _sn + y * _cs;
            _cur.v.Add(new Vector3(wx, -wy, 0f));
            _cur.c.Add(col);
            return _cur.v.Count - 1;
        }

        void Tri(int a, int b, int c) { _cur.t.Add(a); _cur.t.Add(b); _cur.t.Add(c); }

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
