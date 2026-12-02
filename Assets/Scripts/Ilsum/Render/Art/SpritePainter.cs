using UnityEngine;

namespace Ilsum
{
    /// <summary>4톤 색 램프: 어두움(d) → 기본(b) → 밝음(l) → 하이라이트(h).</summary>
    public struct Ramp
    {
        public Color32 d, b, l, h;
        public Ramp(uint dark, uint baseC, uint light, uint hi)
        {
            d = K.Hex(dark); b = K.Hex(baseC); l = K.Hex(light); h = K.Hex(hi);
        }

        /// <summary>밝기 t(0~1)에 해당하는 톤을 고른다.</summary>
        public Color32 Pick(float t)
        {
            return t < 0.26f ? d : t < 0.58f ? b : t < 0.87f ? l : h;
        }
    }

    /// <summary>
    /// 프로시저럴 픽셀아트 페인터. 파츠를 도형(타원/둥근 사각형/다각형/선)으로 조립하고,
    /// 좌상단 광원 셰이딩 + 2x2 오더드 디더링으로 4톤 램프를 입힌 뒤, 인접 색을 섞은 1px 외곽선을 자동으로 두른다.
    /// 48x48 캐릭터를 ASCII 로 직접 찍는 대신 쓰며, 색/파츠 조합만 바꿔 직업·적 변형을 만든다.
    /// 좌표는 픽셀 단위, 원점 좌상단, y 아래 방향.
    /// </summary>
    public sealed class SpritePainter
    {
        public readonly int W, H;
        readonly Color32[] _px;

        public static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        // 2x2 오더드 디더 임계값(−0.0x ~ +0.0x)
        static readonly float[] Bayer = { 0f, 0.5f, 0.75f, 0.25f };

        public SpritePainter(int w, int h)
        {
            W = w; H = h;
            _px = new Color32[w * h];
        }

        public Color32[] Pixels { get { return _px; } }

        static float Dither(int x, int y) { return (Bayer[((y & 1) << 1) | (x & 1)] - 0.375f) * 0.12f; }

        public void Put(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            _px[y * W + x] = c;
        }

        public Color32 Get(int x, int y)
        {
            return (x < 0 || y < 0 || x >= W || y >= H) ? Clear : _px[y * W + x];
        }

        // ───────── 도형 ─────────
        /// <summary>셰이딩된 타원. yMin/yMax 로 위/아래를 잘라낼 수 있다(투구 돔 등).</summary>
        public void Ellipse(float cx, float cy, float rx, float ry, Ramp r, float bias = 0f,
                            float yMin = float.NegativeInfinity, float yMax = float.PositiveInfinity)
        {
            int x0 = Mathf.FloorToInt(cx - rx), x1 = Mathf.CeilToInt(cx + rx);
            int y0 = Mathf.FloorToInt(cy - ry), y1 = Mathf.CeilToInt(cy + ry);
            for (int y = y0; y <= y1; y++)
            {
                float py = y + 0.5f;
                if (py < yMin || py > yMax) continue;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (py - cy) / ry;
                    float d2 = dx * dx + dy * dy;
                    if (d2 > 1f) continue;
                    float nz = Mathf.Sqrt(1f - d2);
                    float l = -dx * 0.5f - dy * 0.7f + nz * 0.55f;              // 광원 방향 (−0.5, −0.7, 0.55)
                    float t = Mathf.Clamp01((l + 0.35f) / 1.35f + bias) + Dither(x, y);
                    Put(x, y, r.Pick(t));
                }
            }
        }

        /// <summary>둥근 사각형. 위/왼쪽 가장자리는 밝게, 아래/오른쪽은 어둡게(입체감).</summary>
        public void RoundRect(float x, float y, float w, float h, float rad, Ramp r, float bias = 0f)
        {
            float cx = x + w * 0.5f, cy = y + h * 0.5f;
            rad = Mathf.Min(rad, Mathf.Min(w, h) * 0.5f);
            for (int py = Mathf.FloorToInt(y); py < Mathf.CeilToInt(y + h); py++)
                for (int px = Mathf.FloorToInt(x); px < Mathf.CeilToInt(x + w); px++)
                {
                    float fx = px + 0.5f, fy = py + 0.5f;
                    float qx = Mathf.Abs(fx - cx) - (w * 0.5f - rad), qy = Mathf.Abs(fy - cy) - (h * 0.5f - rad);
                    float dist = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                                 + Mathf.Min(Mathf.Max(qx, qy), 0f) - rad;
                    if (dist > 0f) continue;
                    float nx = (fx - cx) / (w * 0.5f), ny = (fy - cy) / (h * 0.5f);
                    float t = 0.62f + (-nx * 0.16f - ny * 0.26f) + bias;
                    float edge = Mathf.Clamp01((dist + 1.6f) / 1.6f);              // 가장자리에 가까울수록 1
                    if (nx > 0.35f || ny > 0.35f) t -= 0.28f * edge;               // 아래/오른쪽 테두리 어둡게
                    if (nx < -0.35f || ny < -0.35f) t += 0.22f * edge;             // 위/왼쪽 테두리 밝게
                    Put(px, py, r.Pick(Mathf.Clamp01(t) + Dither(px, py)));
                }
        }

        /// <summary>다각형(짝-홀 규칙). 바운딩 박스 기준 대각선 그라데이션으로 셰이딩.</summary>
        public void Poly(Vector2[] pts, Ramp r, float bias = 0f)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < pts.Length; i++)
            {
                minX = Mathf.Min(minX, pts[i].x); maxX = Mathf.Max(maxX, pts[i].x);
                minY = Mathf.Min(minY, pts[i].y); maxY = Mathf.Max(maxY, pts[i].y);
            }
            float bw = Mathf.Max(1f, maxX - minX), bh = Mathf.Max(1f, maxY - minY);
            for (int y = Mathf.FloorToInt(minY); y <= Mathf.CeilToInt(maxY); y++)
                for (int x = Mathf.FloorToInt(minX); x <= Mathf.CeilToInt(maxX); x++)
                {
                    if (!Inside(pts, x + 0.5f, y + 0.5f)) continue;
                    float u = (x + 0.5f - minX) / bw, v = (y + 0.5f - minY) / bh;
                    float t = 0.78f - 0.34f * u - 0.40f * v + bias;
                    Put(x, y, r.Pick(Mathf.Clamp01(t) + Dither(x, y)));
                }
        }

        static bool Inside(Vector2[] p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if (((p[i].y > y) != (p[j].y > y)) && (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x)) c = !c;
            return c;
        }

        /// <summary>두께 있는 선(원형 브러시).</summary>
        public void Line(float x0, float y0, float x1, float y1, float thick, Color32 c)
        {
            float dx = x1 - x0, dy = y1 - y0;
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(dx * dx + dy * dy) * 2f));
            float rr = thick * 0.5f;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n, cx = x0 + dx * t, cy = y0 + dy * t;
                for (int y = Mathf.FloorToInt(cy - rr); y <= Mathf.CeilToInt(cy + rr); y++)
                    for (int x = Mathf.FloorToInt(cx - rr); x <= Mathf.CeilToInt(cx + rr); x++)
                    {
                        float ex = x + 0.5f - cx, ey = y + 0.5f - cy;
                        if (ex * ex + ey * ey <= rr * rr + 0.25f) Put(x, y, c);
                    }
            }
        }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++) Put(xx, yy, c);
        }

        // ───────── 후처리 ─────────
        /// <summary>
        /// 1px 외곽선. 순수 검정 대신 인접한 색을 약간 섞어(mix) 부위마다 자연스럽게 어두운 윤곽을 만든다.
        /// </summary>
        public void Outline(uint ink = 0x140d1c, float mix = 0.28f)
        {
            var src = (Color32[])_px.Clone();
            var inkC = K.Hex(ink);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (src[y * W + x].a != 0) continue;
                    Color32 best = Clear; int bestL = int.MaxValue;
                    TryN(src, x - 1, y, ref best, ref bestL); TryN(src, x + 1, y, ref best, ref bestL);
                    TryN(src, x, y - 1, ref best, ref bestL); TryN(src, x, y + 1, ref best, ref bestL);
                    if (best.a == 0) continue;
                    var o = Color32.Lerp(inkC, best, mix); o.a = 255;
                    _px[y * W + x] = o;
                }
        }

        void TryN(Color32[] src, int x, int y, ref Color32 best, ref int bestL)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            var c = src[y * W + x];
            if (c.a == 0) return;
            int l = c.r + c.g + c.b;
            if (l < bestL) { bestL = l; best = c; }      // 가장 어두운 이웃 색을 기준으로 (그림자 쪽 윤곽이 자연스러움)
        }

        /// <summary>전체 알파를 곱한다(유령 같은 반투명 몸체).</summary>
        public void MulAlpha(float a)
        {
            for (int i = 0; i < _px.Length; i++) if (_px[i].a != 0) _px[i].a = (byte)Mathf.Clamp(Mathf.RoundToInt(_px[i].a * a), 0, 255);
        }
    }
}
