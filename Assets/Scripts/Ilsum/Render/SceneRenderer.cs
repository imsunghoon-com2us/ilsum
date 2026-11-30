using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>원본 render() 의 월드 드로잉 부분(바닥/적/플레이어/이펙트)을 Gfx 로 옮긴 것.</summary>
    public sealed class SceneRenderer
    {
        readonly Gfx g;
        readonly List<Vector2> _pts = new List<Vector2>(32);
        readonly List<Enemy> _sorted = new List<Enemy>(32);
        static readonly Comparison<Enemy> ByY = (a, b) => a.y.CompareTo(b.y);

        static readonly Color32 White = new Color32(255, 255, 255, 255);

        public SceneRenderer(Gfx gfx) { g = gfx; }

        /// <param name="hw">화면 반폭(월드 단위, 여유 포함)</param>
        /// <param name="hh">화면 반높이(월드 단위, 여유 포함)</param>
        /// <param name="nowMs">깜빡임 연출용 시간(ms)</param>
        public void Draw(GameSim s, float hw, float hh, float nowMs)
        {
            g.Begin();
            DrawFloor(s.cam.x - hw, s.cam.y - hh, s.cam.x + hw, s.cam.y + hh);
            if (s.state == GState.Title) { g.End(); return; }

            var orbCol = K.Gold; var orbHi = K.Hex(0xfff3b0);
            for (int i = 0; i < s.orbs.Count; i++)
            {
                var o = s.orbs[i];
                g.Circle(o.x, o.y, 3.6f, orbCol);
                g.Circle(o.x - 1f, o.y - 1f, 1.3f, orbHi);
            }

            for (int i = 0; i < s.enemies.Count; i++) DrawTelegraph(s.enemies[i], nowMs);

            _sorted.Clear();
            _sorted.AddRange(s.enemies);
            _sorted.Sort(ByY);
            for (int i = 0; i < _sorted.Count; i++) DrawEnemy(_sorted[i], nowMs);

            var bGlow = Gfx.Rgba(255, 60, 80, 0.35f); var bCore = K.Hex(0xff5468);
            for (int i = 0; i < s.bullets.Count; i++)
            {
                var b = s.bullets[i];
                g.Circle(b.x, b.y, b.r + 4f, bGlow);
                g.Circle(b.x, b.y, b.r, bCore);
                g.Circle(b.x, b.y, b.r * 0.4f, White);
            }

            DrawPlayer(s, nowMs);

            // 가산 블렌드 레이어: 이펙트 + 파티클
            g.Additive();
            for (int i = 0; i < s.fx.Count; i++) DrawFx(s.fx[i]);
            for (int i = 0; i < s.parts.Count; i++)
            {
                var p = s.parts[i];
                float a = K.Clamp(p.life / p.max, 0f, 1f);
                var col = Gfx.A(p.col, a);
                if (p.kind == 0) g.Line(p.x, p.y, p.x - p.vx * 0.04f, p.y - p.vy * 0.04f, p.size, col, true);
                else g.Circle(p.x, p.y, p.size * a, col);
            }
            g.Alpha();
            g.End();
        }

        // ───────── 바닥 ─────────
        void DrawFloor(float vx0, float vy0, float vx1, float vy1)
        {
            const float B = K.Bound;
            g.Rect(-B, -B, B * 2f, B * 2f, K.Ink2);
            var grid = Gfx.Rgba(70, 86, 170, 0.18f);
            float x0 = Mathf.Max(-B, Mathf.Floor(vx0 / 80f) * 80f), x1 = Mathf.Min(B, vx1);
            float y0 = Mathf.Max(-B, Mathf.Floor(vy0 / 80f) * 80f), y1 = Mathf.Min(B, vy1);
            for (float x = x0; x <= x1; x += 80f) g.Line(x, y0, x, y1, 1f, grid, false);
            for (float y = y0; y <= y1; y += 80f) g.Line(x0, y, x1, y, 1f, grid, false);
            var ringCol = Gfx.Rgba(120, 140, 255, 0.14f);
            g.Ring(0f, 0f, 220f, 2f, ringCol);
            g.Ring(0f, 0f, 130f, 2f, ringCol);
            g.Ring(0f, 0f, 300f, 3f, Gfx.Rgba(196, 32, 47, 0.2f));
            g.RectStroke(-B, -B, B * 2f, B * 2f, 10f, Gfx.Rgba(90, 110, 255, 0.2f));
            g.RectStroke(-B, -B, B * 2f, B * 2f, 3f, K.Hex(0x4a5cd0));
        }

        // ───────── 도형 헬퍼 ─────────
        void BuildPoly(int n, float r, float rot, float spike)
        {
            _pts.Clear();
            int m = spike > 0f ? n * 2 : n;
            for (int i = 0; i < m; i++)
            {
                float rr = (spike > 0f && (i & 1) == 1) ? r * spike : r;
                float a = rot + (float)i / m * K.TAU;
                _pts.Add(new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr));
            }
        }

        // ───────── 적 예고(텔레그래프) ─────────
        void DrawTelegraph(Enemy e, float nowMs)
        {
            if (e.state != EState.Wind) return;
            float prog = 1f - e.st / e.wmax;
            bool win = e.st <= 0.42f;
            bool flick = win && ((int)(nowMs / 55f) & 1) == 1;
            Color32 fill = win ? (flick ? Gfx.Rgba(255, 245, 170, 0.6f) : Gfx.Rgba(255, 60, 48, 0.5f)) : Gfx.Rgba(255, 48, 40, 0.1f + 0.3f * prog);
            Color32 stroke = win ? Gfx.Rgba(255, 255, 255, 0.95f) : Gfx.Rgba(255, 70, 60, 0.85f);

            if (e.kind == EKind.Slash)
            {
                float R = e.r + 52f, a0 = e.aim - 0.95f, a1 = e.aim + 0.95f;
                g.Pie(e.x, e.y, R, a0, a1, fill);
                g.Arc(e.x, e.y, R, a0, a1, 2f, stroke);
                g.Line(e.x, e.y, e.x + Mathf.Cos(a0) * R, e.y + Mathf.Sin(a0) * R, 2f, stroke, false);
                g.Line(e.x, e.y, e.x + Mathf.Cos(a1) * R, e.y + Mathf.Sin(a1) * R, 2f, stroke, false);
            }
            else if (e.kind == EKind.Slam)
            {
                float R = GameSim.SlamR(e);
                g.Circle(e.x, e.y, R, Gfx.A(fill, 0.5f));
                g.Circle(e.x, e.y, R * prog, fill);
                g.Ring(e.x, e.y, R, 2f, stroke);
            }
            else if (e.kind == EKind.Charge)
            {
                float L = (e.boss ? 500f * 0.55f : 580f * 0.32f) + e.r;
                g.Xf(e.x, e.y, e.aim);
                g.Rect(0f, -e.r, L, e.r * 2f, fill);
                g.RectStroke(0f, -e.r, L, e.r * 2f, 2f, stroke);
                g.ResetXf();
            }
            else if (e.kind == EKind.Ring)
            {
                float R = e.r + 16f + prog * 34f;
                g.Circle(e.x, e.y, R, fill);
                g.Ring(e.x, e.y, R, 2f, stroke);
            }

            // 머리 위 '!' 표시
            var bang = win ? White : K.Danger;
            float bx = e.x, by = e.y - e.r - 14f;
            g.Line(bx, by - 8f, bx, by + 1f, 4f, bang, true);
            g.Circle(bx, by + 7f, 2.4f, bang);
        }

        // ───────── 적 ─────────
        void DrawEnemy(Enemy e, float nowMs)
        {
            var t = K.Enemy[(int)e.type];
            if (e.spawnT > 0f)
            {
                float p = 1f - e.spawnT / 0.7f;
                g.Ring(e.x, e.y, e.r * (2f - p), 2f, Gfx.A(t.acc, 0.85f));
                g.Circle(e.x, e.y, e.r, Gfx.A(t.col, p * 0.5f));
                return;
            }
            g.Ellipse(e.x, e.y + e.r * 0.5f, e.r * 1.05f, e.r * 0.6f, Gfx.Rgba(0, 0, 0, 0.35f));
            bool flash = e.flash > 0f;
            Color32 body = flash ? White : t.col, edge = flash ? White : t.acc;
            const float LW = 2.2f;

            g.Xf(e.x, e.y, e.face);
            if (e.type == EType.Grunt)
            {
                g.Circle(0f, 0f, e.r, body);
                g.Ring(0f, 0f, e.r, LW, edge);
            }
            else
            {
                if (e.type == EType.Dasher)
                {
                    _pts.Clear();
                    _pts.Add(new Vector2(e.r * 1.3f, 0f));
                    _pts.Add(new Vector2(-e.r, e.r * 0.95f));
                    _pts.Add(new Vector2(-e.r * 0.5f, 0f));
                    _pts.Add(new Vector2(-e.r, -e.r * 0.95f));
                }
                else if (e.type == EType.Brute) BuildPoly(6, e.r, 0f, 0f);
                else BuildPoly(8, e.r, 0f, 1.22f);
                g.Fan(0f, 0f, _pts, body);
                g.PolyStroke(_pts, LW, edge);
            }

            if (!flash)
            {
                var acc = t.acc;
                if (e.type == EType.Boss)
                {
                    g.Ring(0f, 0f, e.r * 0.55f, 2f, acc);
                    g.Circle(e.r * 0.3f, -e.r * 0.2f, 3.5f, acc);
                    g.Circle(e.r * 0.3f, e.r * 0.2f, 3.5f, acc);
                }
                else if (e.type == EType.Dasher) g.Circle(e.r * 0.35f, 0f, 2.4f, acc);
                else
                {
                    g.Circle(e.r * 0.4f, -e.r * 0.3f, e.r * 0.15f, acc);
                    g.Circle(e.r * 0.4f, e.r * 0.3f, e.r * 0.15f, acc);
                }
            }
            g.ResetXf();

            if (e.state == EState.Stun)
            {
                float tt = nowMs / 160f;
                var star = K.Hex(0xffe066);
                for (int i = 0; i < 3; i++)
                {
                    float a = tt + i * K.TAU / 3f;
                    g.Circle(e.x + Mathf.Cos(a) * (e.r + 4f), e.y - e.r - 6f + Mathf.Sin(a) * 4f, 2.6f, star);
                }
            }
            if (!e.boss && e.hp < e.maxHp)
            {
                float w = e.r * 2f;
                g.Rect(e.x - w / 2f, e.y - e.r - 9f, w, 3f, Gfx.Rgba(0, 0, 0, 0.55f));
                g.Rect(e.x - w / 2f, e.y - e.r - 9f, w * Mathf.Max(0f, e.hp / e.maxHp), 3f, K.Hex(0xff6a78));
            }
        }

        // ───────── 플레이어 ─────────
        void DrawPlayer(GameSim s, float nowMs)
        {
            var P = s.P;
            var ghost = K.Hex(0x9fd8ff);
            for (int i = 0; i < s.afters.Count; i++)
            {
                var a = s.afters[i];
                g.Circle(a.x, a.y, P.r, Gfx.A(ghost, a.life / a.max * 0.5f));
            }
            bool blink = P.inv > 0f && P.dashT <= 0f && ((int)(nowMs / 70f) & 1) == 1;
            float al = blink ? 0.45f : 1f;

            g.Ellipse(P.x, P.y + P.r * 0.5f, P.r * 1.05f, P.r * 0.6f, Gfx.Rgba(0, 0, 0, 0.35f));

            // 목도리
            float sp = Mathf.Sqrt(P.vx * P.vx + P.vy * P.vy);
            float bx = -Mathf.Cos(P.face) * (8f + sp * 0.05f), by = -Mathf.Sin(P.face) * (8f + sp * 0.05f);
            g.Line(P.x, P.y, P.x + bx, P.y + by, 4f, Gfx.A(K.Hex(0xc4202f), al), true);

            // 몸통
            g.Circle(P.x, P.y, P.r, Gfx.A(K.Paper, al));
            g.Ring(P.x, P.y, P.r, 2.5f, Gfx.A(K.Hex(0x2a3066), al));
            g.Circle(P.x + Mathf.Cos(P.face) * 4f, P.y + Mathf.Sin(P.face) * 4f, 5.2f, Gfx.A(K.Hex(0x10142c), al));

            // 검
            float ba = P.face + 0.7f, len = 28f;
            var sw = P.swing;
            if (sw != null)
            {
                float p = K.Clamp(sw.t, 0f, 1f), e = 1f - Mathf.Pow(1f - p, 2.2f);
                if (sw.step == 0) ba = sw.ang + sw.sgn * (-1.3f + 2.6f * e);
                else if (sw.step == 1) { ba = sw.ang; len = 28f + 34f * Mathf.Sin(p * Mathf.PI); }
                else ba = sw.ang + sw.sgn * K.TAU * e;
            }
            float ca = Mathf.Cos(ba), sa = Mathf.Sin(ba);
            g.Line(P.x + ca * 6f, P.y + sa * 6f, P.x + ca * 12f, P.y + sa * 12f, 4f, Gfx.A(K.Hex(0x6a6f8f), al), true);
            g.Line(P.x + ca * 12f, P.y + sa * 12f, P.x + ca * len, P.y + sa * len, 3f, Gfx.A(K.Hex(0xe8fbff), al), true);
        }

        // ───────── 이펙트 ─────────
        void ArcFx(float cx, float cy, Fx f, float headP, float tailP, float alpha, float R, float w)
        {
            float a0 = f.ang - f.sgn * f.span / 2f;
            float head = a0 + f.sgn * f.span * headP, tail = a0 + f.sgn * f.span * tailP;
            const int N = 16;
            for (int i = 0; i < N; i++)
            {
                float t0 = (float)i / N, t1 = (float)(i + 1) / N;
                float aa = tail + (head - tail) * t0, ab = tail + (head - tail) * t1;
                var col = Gfx.A(f.col, alpha * (0.15f + 0.85f * t1));
                g.Arc(cx, cy, R, Mathf.Min(aa, ab), Mathf.Max(aa, ab), Mathf.Max(1f, w * (0.12f + 0.88f * t1)), col);
            }
            float mid = tail + (head - tail) * 0.5f;
            g.Arc(cx, cy, R, Mathf.Min(mid, head), Mathf.Max(mid, head), Mathf.Max(1f, w * 0.28f), Gfx.A(White, alpha * 0.9f));
        }

        void DrawFx(Fx f)
        {
            float p = f.age / f.life;
            if (f.k == FxKind.Arc)
            {
                float headP = Mathf.Min(1f, f.age / (f.life * 0.55f));
                float tailP = Mathf.Max(0f, (f.age - f.life * 0.3f) / (f.life * 0.7f)) * 0.92f;
                ArcFx(f.owner.x, f.owner.y, f, headP, tailP, 1f - p * p, f.R, f.w * (1f - tailP * 0.4f));
            }
            else if (f.k == FxKind.Line)
            {
                float headP = Mathf.Min(1f, f.age / (f.life * 0.4f));
                float tailP = Mathf.Max(0f, (f.age - f.life * 0.2f) / (f.life * 0.8f));
                float h = 14f + f.L * headP, t = 14f + f.L * tailP * 0.85f, m = (h + t) / 2f, w = f.w * (1f - p * 0.6f);
                float al = 1f - p * p;
                g.Xf(f.owner.x, f.owner.y, f.ang);
                var c1 = Gfx.A(f.col, al);
                g.Quad(t, 0f, m, -w, h, 0f, m, w, c1);
                g.Quad(t, 0f, m, -w * 0.3f, h, 0f, m, w * 0.3f, Gfx.A(White, al));
                g.ResetXf();
            }
            else if (f.k == FxKind.Ring)
            {
                float cx = f.owner != null ? f.owner.x : f.x, cy = f.owner != null ? f.owner.y : f.y;
                float e = 1f - (1f - p) * (1f - p);
                g.Ring(cx, cy, f.r0 + (f.r1 - f.r0) * e, f.w * (1f - p * 0.6f), Gfx.A(f.col, 1f - p));
            }
            else
            {
                int n = f.big ? 8 : 5;
                float L = (f.big ? 34f : 20f) * (1f - p * 0.3f);
                var c = Gfx.A(White, 1f - p);
                for (int i = 0; i < n; i++)
                {
                    float a = (float)i / n * K.TAU + f.life * 7f;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    g.Line(f.x + ca * 4f, f.y + sa * 4f, f.x + ca * L, f.y + sa * L, f.big ? 3f : 2f, c, false);
                }
                g.Circle(f.x, f.y, (f.big ? 9f : 5f) * (1f - p), c);
            }
        }
    }
}
