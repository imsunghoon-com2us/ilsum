using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 월드 렌더러 (고전 던전 크롤러 풍 픽셀아트).
    /// 레이어: Ground(타일) → Shapes(그림자/텔레그래프) → Sprites(아이템/적/영웅) → Overlay(HP바/경고/무기) → Additive(이펙트).
    /// 모든 월드 그리기는 저해상도 RT 로 가므로 도형 이펙트도 자동으로 픽셀화된다.
    /// 캐릭터는 "발 위치(baseline)" 기준으로 그린다: 시뮬레이션 좌표(충돌 중심)는 그대로 두고, 스프라이트의 발이 충돌체 아래쪽에 닿게 한다.
    /// </summary>
    public sealed class SceneRenderer
    {
        readonly Gfx g;
        readonly List<Enemy> _sorted = new List<Enemy>(32);
        static readonly Comparison<Enemy> ByY = (a, b) => a.y.CompareTo(b.y);

        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 Shadow = Gfx.Rgba(0, 0, 0, 0.42f);

        const float Px = K.WorldPerPx;
        const float Tile = K.TilePx * Px;          // 타일 한 칸의 월드 크기

        // 스프라이트 캐시 (이름 조회를 매 프레임 하지 않도록)
        readonly SpriteRef[] _floor = new SpriteRef[ArtTiles.FloorVariants];
        SpriteRef _wall, _wallCap, _skull;
        readonly SpriteRef[] _torch = new SpriteRef[3];
        readonly SpriteRef[] _coin = new SpriteRef[2];
        readonly SpriteRef[] _fire = new SpriteRef[2];
        // 영웅: [뷰 down/up/side][프레임] + 피격 실루엣
        readonly SpriteRef[,] _hero = new SpriteRef[3, 3];
        readonly SpriteRef[,] _heroF = new SpriteRef[3, 3];
        // 적: [EType][프레임] + 피격 실루엣
        readonly SpriteRef[,] _enemy = new SpriteRef[4, 3];
        readonly SpriteRef[,] _enemyF = new SpriteRef[4, 3];

        // 스프라이트 셀 크기 / 발 바닥 행 / 머리 높이(발 기준 px) — EType 순서: Grunt, Dasher(유령), Brute(악마), Boss(사신)
        static readonly int[] EnemyCell = { 32, 32, 32, 64 };
        static readonly int[] EnemyFoot = { 27, 28, 30, 58 };
        static readonly float[] EnemyHeadPx = { 22f, 26f, 28f, 52f };
        const int HeroCell = ArtHeroes.Cell, HeroFoot = ArtHeroes.FootRow;
        const float HeroHeadPx = 24f;

        public SceneRenderer(Gfx gfx)
        {
            g = gfx;
            for (int i = 0; i < _floor.Length; i++) _floor[i] = PixelArt.Get("floor" + i);
            _wall = PixelArt.Get("wall"); _wallCap = PixelArt.Get("wallcap"); _skull = PixelArt.Get("skull");
            for (int i = 0; i < 3; i++) _torch[i] = PixelArt.Get("torch" + i);
            for (int i = 0; i < 2; i++)
            {
                _coin[i] = PixelArt.Get("coin" + i);
                _fire[i] = PixelArt.Get("fire" + i);
            }
            string[] views = { "down", "up", "side" };
            for (int v = 0; v < 3; v++)
                for (int f = 0; f < 3; f++)
                {
                    _hero[v, f] = PixelArt.Get("hero_w_" + views[v] + f);
                    _heroF[v, f] = PixelArt.Get("hero_w_" + views[v] + f + "#f");
                }
            string[] en = { "grunt", "ghost", "demon", "death" };
            for (int t = 0; t < 4; t++)
                for (int f = 0; f < 3; f++)
                {
                    _enemy[t, f] = PixelArt.Get(en[t] + f);
                    _enemyF[t, f] = PixelArt.Get(en[t] + f + "#f");
                }
        }

        // 걷기 한 박자(프레임 전환)당 이동 거리(월드 단위). 영웅은 속도 168 에서 초당 약 3.5박자(한 사이클 1.14초), 고블린(66)은 약 3.7박자
        const float HeroBeat = 48f, EnemyBeat = 18f;

        /// <summary>FF 식 4박자 걷기: 서기(0) → 왼발(1) → 서기(0) → 오른발(2). 멈춰 있으면 항상 서기.</summary>
        static int WalkFrame(float walk, bool moving, float beat)
        {
            if (!moving) return 0;
            int p = ((int)(walk / beat)) & 3;
            return p == 0 ? 1 : p == 2 ? 2 : 0;
        }

        static int Hash(int x, int y)
        {
            unchecked { return ((x * 73856093) ^ (y * 19349663)) & 0x7fffffff; }
        }

        /// <summary>충돌 중심(y)과 반지름으로부터 발 바닥 월드 y.</summary>
        static float Baseline(float y, float r) { return y + r * 0.8f + 4f; }

        /// <summary>발이 baseline 에 오도록 하는 스프라이트 중심 y.</summary>
        static float CenterY(float baseline, int cell, int foot) { return baseline - (foot - cell * 0.5f) * Px; }

        static void Shade(Gfx g, float x, float baseline, float r)
        {
            g.Ellipse(x, baseline - 1f, r * 1.5f, r * 0.6f, Shadow);
        }

        /// <param name="hw">화면 반폭(월드 단위, 여유 포함)</param>
        /// <param name="hh">화면 반높이(월드 단위, 여유 포함)</param>
        /// <param name="nowMs">애니메이션/깜빡임용 시간(ms)</param>
        public void Draw(GameSim s, float hw, float hh, float nowMs)
        {
            g.Begin();
            DrawGround(s, hw, hh, nowMs);
            if (s.state == GState.Title) { g.End(); return; }

            // ── Shapes: 그림자 + 텔레그래프 ──
            g.Use(Layer.Shapes);
            for (int i = 0; i < s.enemies.Count; i++)
            {
                var e = s.enemies[i];
                if (e.spawnT <= 0f) Shade(g, e.x, Baseline(e.y, e.r) + (e.type == EType.Dasher ? 4f : 0f), e.r);
                DrawTelegraph(e, nowMs);
            }
            var P = s.P;
            Shade(g, P.x, Baseline(P.y, P.r), P.r);

            // ── Sprites ──
            g.Use(Layer.Sprites);
            for (int i = 0; i < s.orbs.Count; i++)
            {
                var o = s.orbs[i];
                g.Sprite(_coin[((int)(nowMs / 130f) + i) & 1], o.x, o.y, White);
            }
            _sorted.Clear();
            _sorted.AddRange(s.enemies);
            _sorted.Sort(ByY);
            for (int i = 0; i < _sorted.Count; i++) DrawEnemy(_sorted[i], nowMs);
            for (int i = 0; i < s.bullets.Count; i++)
            {
                var b = s.bullets[i];
                g.Sprite(_fire[((int)(nowMs / 90f) + i) & 1], b.x, b.y, White);
            }
            DrawPlayer(s, nowMs);

            // ── Overlay: 경고 표시, 기절 별, HP 바, 무기 ──
            g.Use(Layer.Overlay);
            for (int i = 0; i < s.enemies.Count; i++) DrawEnemyOverlay(s.enemies[i], nowMs);
            DrawWeapon(P);

            // ── Additive: 이펙트 + 파티클 ──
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

        // ───────── 던전 바닥/벽 ─────────
        void DrawGround(GameSim s, float hw, float hh, float nowMs)
        {
            g.Use(Layer.Ground);
            const float B = K.Bound;
            float vx0 = s.cam.x - hw, vx1 = s.cam.x + hw, vy0 = s.cam.y - hh, vy1 = s.cam.y + hh;
            int n = K.TilesAcross;
            int i0 = Mathf.Max(-1, Mathf.FloorToInt((vx0 + B) / Tile)), i1 = Mathf.Min(n, Mathf.FloorToInt((vx1 + B) / Tile));
            int j0 = Mathf.Max(-1, Mathf.FloorToInt((vy0 + B) / Tile)), j1 = Mathf.Min(n, Mathf.FloorToInt((vy1 + B) / Tile));

            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float cx = -B + (i + 0.5f) * Tile, cy = -B + (j + 0.5f) * Tile;
                    bool wall = i < 0 || i >= n || j < 0 || j >= n;
                    if (wall)
                    {
                        g.Sprite(j >= n ? _wallCap : _wall, cx, cy, White);
                        // 위/좌/우 벽에 일정 간격으로 횃불 (모서리 제외)
                        bool onTop = j < 0, onSide = i < 0 || i >= n;
                        int along = onTop ? i : onSide ? j : -1;
                        if (along >= 0 && along < n && along % 8 == 4 && !(onTop && onSide))
                        {
                            int f = ((int)(nowMs / 150f) + along) % 3;
                            g.Sprite(_torch[f], cx, cy, White);
                            g.Use(Layer.Additive);
                            float flick = 0.88f + 0.12f * Mathf.Sin(nowMs * 0.013f + along);
                            g.Circle(cx, cy, 70f * flick, Gfx.Rgba(255, 150, 60, 0.05f));
                            g.Circle(cx, cy, 42f * flick, Gfx.Rgba(255, 170, 70, 0.07f));
                            g.Circle(cx, cy, 20f * flick, Gfx.Rgba(255, 200, 100, 0.09f));
                            g.Use(Layer.Ground);
                        }
                        continue;
                    }
                    int h = Hash(i, j);
                    int r = h % 100;
                    // 민무늬가 대부분. 디테일 타일은 드물게 (움직일 때 눈에 띄지 않도록)
                    int v = r < 75 ? 0 : r < 83 ? 1 : r < 89 ? 2 : r < 92 ? 3 : r < 95 ? 4 : 5;
                    // 타일마다 밝기를 아주 약하게(최대 ~3%) 달리해 단조로움을 줄이되, 스크롤 시 번쩍이지 않게 한다
                    byte lum = (byte)(255 - (h >> 4) % 3 * 4);
                    g.Sprite(_floor[v], cx, cy, new Color32(lum, lum, lum, 255));
                    if (h % 331 == 5) g.Sprite(_skull, cx, cy + 2f, Gfx.A(White, 0.8f));   // 아주 드문 해골 장식
                }

            // 벽 안쪽 바닥에 부드러운 그림자 띠 (위/좌/우 벽 아래)
            g.Use(Layer.Shapes);
            const float W2 = B * 2f;
            g.Rect(-B, -B, W2, 14f, Gfx.Rgba(0, 0, 0, 0.26f));
            g.Rect(-B, -B + 14f, W2, 12f, Gfx.Rgba(0, 0, 0, 0.14f));
            g.Rect(-B, -B + 26f, W2, 10f, Gfx.Rgba(0, 0, 0, 0.06f));
            g.Rect(-B, -B, 12f, W2, Gfx.Rgba(0, 0, 0, 0.20f));
            g.Rect(-B + 12f, -B, 10f, W2, Gfx.Rgba(0, 0, 0, 0.09f));
            g.Rect(B - 12f, -B, 12f, W2, Gfx.Rgba(0, 0, 0, 0.20f));
            g.Rect(B - 22f, -B, 10f, W2, Gfx.Rgba(0, 0, 0, 0.09f));
        }

        // ───────── 적 예고(텔레그래프) — 가독성을 위해 도형 유지 ─────────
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
        }

        // ───────── 적 ─────────
        void DrawEnemy(Enemy e, float nowMs)
        {
            int t = (int)e.type;
            int f = WalkFrame(e.walk, e.moving, EnemyBeat);
            bool flipX = Mathf.Cos(e.face) < 0f;
            float baseline = Baseline(e.y, e.r);
            if (e.type == EType.Dasher) baseline -= 6f + Mathf.Sin(nowMs / 260f + e.x) * 3f;   // 유령은 둥둥 뜬다
            float cy = CenterY(baseline, EnemyCell[t], EnemyFoot[t]);

            if (e.spawnT > 0f)
            {
                float p = 1f - e.spawnT / 0.7f;
                g.Sprite(_enemy[t, 0], e.x, cy, Gfx.A(White, p * 0.5f), flipX);
                return;
            }
            bool flash = e.flash > 0f;
            Color32 tint = e.type == EType.Dasher ? Gfx.A(White, 0.88f) : White;   // 유령은 살짝 투명
            g.Sprite(flash ? _enemyF[t, f] : _enemy[t, f], e.x, cy, flash ? White : tint, flipX);
        }

        void DrawEnemyOverlay(Enemy e, float nowMs)
        {
            if (e.spawnT > 0f) return;
            int t = (int)e.type;
            float headY = Baseline(e.y, e.r) - EnemyHeadPx[t] * Px;     // 머리 꼭대기 월드 y
            if (e.state == EState.Wind)
            {
                bool win = e.st <= 0.42f;
                var bang = win ? White : K.Danger;
                float bx = e.x, by = headY - 16f;
                g.Line(bx, by - 8f, bx, by + 1f, 4.5f, bang, true);
                g.Circle(bx, by + 7f, 2.6f, bang);
            }
            if (e.state == EState.Stun)
            {
                float tt = nowMs / 160f;
                var star = K.Hex(0xffe066);
                for (int i = 0; i < 3; i++)
                {
                    float a = tt + i * K.TAU / 3f;
                    g.Circle(e.x + Mathf.Cos(a) * (e.r + 8f), headY - 2f + Mathf.Sin(a) * 4f, 2.8f, star);
                }
            }
            if (!e.boss && e.hp < e.maxHp)
            {
                float w = 30f;
                g.Rect(e.x - w / 2f - 1f, headY - 12f, w + 2f, 6f, Gfx.Rgba(0, 0, 0, 0.7f));
                g.Rect(e.x - w / 2f, headY - 11f, w * Mathf.Max(0f, e.hp / e.maxHp), 4f, K.Hex(0xe03a3a));
            }
        }

        // ───────── 플레이어 ─────────
        void DrawPlayer(GameSim s, float nowMs)
        {
            var P = s.P;
            float baseline = Baseline(P.y, P.r);
            float cy = CenterY(baseline, HeroCell, HeroFoot);
            // 잔상(대시): 영웅 실루엣을 푸른 틴트로
            int view; bool flipX;
            PickView(P.face, out view, out flipX);
            var ghost = K.Hex(0x9fd8ff);
            for (int i = 0; i < s.afters.Count; i++)
            {
                var a = s.afters[i];
                g.Sprite(_heroF[view, 0], a.x, CenterY(Baseline(a.y, P.r), HeroCell, HeroFoot), Gfx.A(ghost, a.life / a.max * 0.5f), flipX);
            }

            bool moving = Mathf.Sqrt(P.vx * P.vx + P.vy * P.vy) > 20f || P.dashT > 0f;
            int f = WalkFrame(P.walk, moving, HeroBeat);
            bool blink = P.inv > 0f && P.dashT <= 0f && ((int)(nowMs / 70f) & 1) == 1;
            bool hurtFlash = P.inv > 0.6f && P.dashT <= 0f;           // 피격/패링 직후 잠깐 하얗게
            float al = blink ? 0.45f : 1f;
            g.Sprite(hurtFlash ? _heroF[view, f] : _hero[view, f], P.x, cy, Gfx.A(White, al), flipX);
        }

        static void PickView(float face, out int view, out bool flipX)
        {
            float c = Mathf.Cos(face), sn = Mathf.Sin(face);
            flipX = false;
            if (sn > 0.65f) view = 0;            // 아래(정면)
            else if (sn < -0.65f) view = 1;      // 위(후면)
            else { view = 2; flipX = c < 0f; }   // 옆
        }

        // 전사의 도끼 (M2b 에서 직업별 무기 스프라이트로 교체). 스윙 각도를 따라 회전한다.
        void DrawWeapon(Player P)
        {
            float ba = P.face + 0.7f, len = 38f;
            var sw = P.swing;
            if (sw != null)
            {
                float p = K.Clamp(sw.t, 0f, 1f), e = 1f - Mathf.Pow(1f - p, 2.2f);
                if (sw.step == 0) ba = sw.ang + sw.sgn * (-1.3f + 2.6f * e);
                else if (sw.step == 1) { ba = sw.ang; len = 38f + 34f * Mathf.Sin(p * Mathf.PI); }
                else ba = sw.ang + sw.sgn * K.TAU * e;
            }
            var handle = K.Hex(0x8a5a30); var steel = K.Hex(0xc8d0dc); var edge = K.Hex(0xffffff);
            g.Xf(P.x, P.y - 10f, ba);
            g.Line(6f, 0f, len - 4f, 0f, 3.4f, handle, false);
            // 양날 도끼머리
            g.Quad(len - 15f, 0f, len - 6f, -11f, len + 3f, -10f, len - 4f, 0f, steel);
            g.Quad(len - 15f, 0f, len - 4f, 0f, len + 3f, 10f, len - 6f, 11f, steel);
            g.Line(len - 6f, -11f, len + 3f, -10f, 2f, edge, false);
            g.Line(len - 6f, 11f, len + 3f, 10f, 2f, edge, false);
            g.ResetXf();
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
                ArcFx(f.owner.x, f.owner.y - 8f, f, headP, tailP, 1f - p * p, f.R, f.w * (1f - tailP * 0.4f));
            }
            else if (f.k == FxKind.Line)
            {
                float headP = Mathf.Min(1f, f.age / (f.life * 0.4f));
                float tailP = Mathf.Max(0f, (f.age - f.life * 0.2f) / (f.life * 0.8f));
                float h = 14f + f.L * headP, t = 14f + f.L * tailP * 0.85f, m = (h + t) / 2f, w = f.w * (1f - p * 0.6f);
                float al = 1f - p * p;
                g.Xf(f.owner.x, f.owner.y - 8f, f.ang);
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
