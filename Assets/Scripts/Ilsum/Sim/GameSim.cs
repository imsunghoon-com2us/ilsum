using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>입력 계층이 채워 넣는 값. 좌표계는 원본과 같이 y 아래 방향(화면 기준).</summary>
    public sealed class InputState
    {
        public bool joyOn;
        public float joyVx, joyVy;   // 조이스틱 이동 벡터 (0~1)
        public float kbX, kbY;       // 키보드 이동 벡터
    }

    /// <summary>
    /// 일섬 게임 시뮬레이션. 원본 index.html 의 상태/업데이트 로직을 그대로 옮긴 순수 C# 클래스.
    /// Unity 오브젝트에 의존하지 않으며, 렌더링/오디오/HUD 는 이 클래스의 상태를 읽고 이벤트를 구독한다.
    /// </summary>
    public sealed partial class GameSim
    {
        public GState state = GState.Title;
        public Player P;
        public GameData G;

        public readonly List<Enemy> enemies = new List<Enemy>(32);
        public readonly List<Bullet> bullets = new List<Bullet>(64);
        public readonly List<Particle> parts = new List<Particle>(512);
        public readonly List<Fx> fx = new List<Fx>(64);
        public readonly List<FloatText> texts = new List<FloatText>(32);
        public readonly List<Orb> orbs = new List<Orb>(64);
        public readonly List<Afterimage> afters = new List<Afterimage>(32);

        public readonly InputState In = new InputState();

        public float hitstop, slowT, timeScale = 1f, shk, zoomP, flashRed, flashWhite, deadT;
        public Vector2 cam;

        public event Action<SfxId> OnSfx;
        public event Action<string, string, bool> OnBanner;
        public event Action OnNewGame;

        readonly Pool<Bullet> _bulletPool = new Pool<Bullet>();
        readonly Pool<Particle> _partPool = new Pool<Particle>();
        readonly Pool<Fx> _fxPool = new Pool<Fx>();
        readonly Pool<FloatText> _textPool = new Pool<FloatText>();
        readonly Pool<Orb> _orbPool = new Pool<Orb>();
        readonly Pool<Afterimage> _afterPool = new Pool<Afterimage>();

        void Snd(SfxId id) { if (OnSfx != null) OnSfx(id); }

        // ───────── 공식 ─────────
        public float MaxHpOf() { return 100f + 30f * G.up[(int)Upgrade.Hp] + 8f * (G.lvl - 1); }
        public float DmgOf() { return 10f * (1f + 0.28f * G.up[(int)Upgrade.Atk]) * (1f + 0.04f * (G.lvl - 1)); }
        public int Cost(Upgrade u) { return K.JsRound(35f * Mathf.Pow(1.5f, G.up[(int)u])); }
        public bool IsMax(Upgrade u) { return u == Upgrade.Spd && G.up[(int)Upgrade.Spd] >= 10; }

        public void NewGame()
        {
            P = new Player();
            G = new GameData();
            ClearAll();
            hitstop = 0; slowT = 0; timeScale = 1f; shk = 0; zoomP = 0; flashRed = 0; flashWhite = 0; deadT = 0;
            cam = Vector2.zero;
            state = GState.Play;
            if (OnNewGame != null) OnNewGame();
        }

        void ClearAll()
        {
            for (int i = 0; i < bullets.Count; i++) _bulletPool.Release(bullets[i]);
            for (int i = 0; i < parts.Count; i++) _partPool.Release(parts[i]);
            for (int i = 0; i < fx.Count; i++) _fxPool.Release(fx[i]);
            for (int i = 0; i < texts.Count; i++) _textPool.Release(texts[i]);
            for (int i = 0; i < orbs.Count; i++) _orbPool.Release(orbs[i]);
            for (int i = 0; i < afters.Count; i++) _afterPool.Release(afters[i]);
            enemies.Clear(); bullets.Clear(); parts.Clear(); fx.Clear(); texts.Clear(); orbs.Clear(); afters.Clear();
        }

        // ───────── 메인 루프 (원본 frame) ─────────
        /// <param name="real">실시간 델타 (호출 측에서 0.001~0.033 으로 클램프)</param>
        /// <param name="now">타이틀 배경 카메라 연출용 시간(초)</param>
        public void Tick(float real, float now)
        {
            float dt;
            if (hitstop > 0f) { hitstop -= real; dt = 0f; }
            else
            {
                float target = 1f;
                if (state == GState.Dead) target = 0.25f;
                else if (slowT > 0f) { slowT -= real; target = 0.28f; }
                timeScale += (target - timeScale) * Mathf.Min(1f, real * 12f);
                dt = real * timeScale;
            }

            if (state == GState.Play || state == GState.Dead)
            {
                Update(dt, real);
                cam.x += (P.x - cam.x) * Mathf.Min(1f, real * 7f);
                cam.y += (P.y - cam.y) * Mathf.Min(1f, real * 7f);
            }
            else
            {
                cam.x = Mathf.Sin(now / 4f) * 60f;
                cam.y = Mathf.Cos(now / 5f) * 60f;
            }

            // 원본은 render() 안에서 감쇠 (실시간 기준)
            shk *= Mathf.Exp(-11f * real); if (shk < 0.2f) shk = 0f;
            zoomP *= Mathf.Exp(-9f * real);
            flashRed = Mathf.Max(0f, flashRed - real);
            flashWhite = Mathf.Max(0f, flashWhite - real);
        }

        void Update(float dt, float real)
        {
            bool dead = state == GState.Dead;
            if (!dead) WaveTick(dt);
            UpdPlayer(dt, dead);
            if (!dead)
            {
                for (int i = 0; i < enemies.Count; i++) { var e = enemies[i]; if (!e.dead) UpdEnemy(e, dt); }
                Separate(dt);
            }

            for (int i = 0; i < bullets.Count; i++)
            {
                var b = bullets[i];
                b.x += b.vx * dt; b.y += b.vy * dt; b.life -= dt;
                if (b.life <= 0f || Mathf.Abs(b.x) > K.Bound + 20f || Mathf.Abs(b.y) > K.Bound + 20f) b.dead = true;
                else if (!dead && Hyp(b.x - P.x, b.y - P.y) < b.r + P.r - 2f && HurtPlayer(b.dmg, b.x, b.y)) b.dead = true;
            }

            for (int i = 0; i < orbs.Count; i++)
            {
                var o = orbs[i];
                o.age += dt;
                if (o.age < 0.35f)
                {
                    o.x += o.vx * dt; o.y += o.vy * dt;
                    float f = Mathf.Exp(-6f * dt); o.vx *= f; o.vy *= f;
                }
                else if (!dead)
                {
                    float dx = P.x - o.x, dy = P.y - o.y, d = Hyp(dx, dy); if (d == 0f) d = 1f;
                    float sp = 260f + (o.age - 0.35f) * 700f;
                    o.x += dx / d * sp * dt; o.y += dy / d * sp * dt;
                    if (d < 16f) { o.got = true; G.gold += o.g; AddXP(o.xp); Snd(SfxId.Coin); }
                }
            }

            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                p.life -= dt; p.x += p.vx * dt; p.y += p.vy * dt;
                float f = Mathf.Exp(-p.drag * dt); p.vx *= f; p.vy *= f;
            }
            for (int i = 0; i < fx.Count; i++) fx[i].age += dt;
            for (int i = 0; i < texts.Count; i++)
            {
                var t = texts[i];
                t.life -= dt; t.y += t.vy * dt; t.vy *= Mathf.Exp(-3f * dt);
            }
            for (int i = 0; i < afters.Count; i++) afters[i].life -= dt;

            // 죽은 개체 정리 (순서 유지)
            int w = 0;
            for (int i = 0; i < enemies.Count; i++) { if (!enemies[i].dead) enemies[w++] = enemies[i]; }
            enemies.RemoveRange(w, enemies.Count - w);

            w = 0;
            for (int i = 0; i < bullets.Count; i++) { var b = bullets[i]; if (!b.dead) bullets[w++] = b; else _bulletPool.Release(b); }
            bullets.RemoveRange(w, bullets.Count - w);

            w = 0;
            for (int i = 0; i < orbs.Count; i++) { var o = orbs[i]; if (!o.got) orbs[w++] = o; else _orbPool.Release(o); }
            orbs.RemoveRange(w, orbs.Count - w);

            w = 0;
            for (int i = 0; i < parts.Count; i++) { var p = parts[i]; if (p.life > 0f) parts[w++] = p; else _partPool.Release(p); }
            parts.RemoveRange(w, parts.Count - w);

            w = 0;
            for (int i = 0; i < fx.Count; i++) { var f = fx[i]; if (f.age < f.life) fx[w++] = f; else _fxPool.Release(f); }
            fx.RemoveRange(w, fx.Count - w);

            w = 0;
            for (int i = 0; i < texts.Count; i++) { var t = texts[i]; if (t.life > 0f) texts[w++] = t; else _textPool.Release(t); }
            texts.RemoveRange(w, texts.Count - w);

            w = 0;
            for (int i = 0; i < afters.Count; i++) { var a = afters[i]; if (a.life > 0f) afters[w++] = a; else _afterPool.Release(a); }
            afters.RemoveRange(w, afters.Count - w);

            if (dead) deadT += real;
        }

        static float Hyp(float x, float y) { return Mathf.Sqrt(x * x + y * y); }

        // ───────── 업그레이드 구매 ─────────
        /// <returns>true: 구매 성공, false: 골드 부족/최대치</returns>
        public bool Buy(Upgrade u)
        {
            if (state != GState.Play) return false;
            if (IsMax(u)) return false;
            int c = Cost(u);
            if (G.gold < c) { Snd(SfxId.Deny); return false; }
            G.gold -= c; G.up[(int)u]++;
            if (u == Upgrade.Hp) { P.maxHp = MaxHpOf(); P.hp = Mathf.Min(P.maxHp, P.hp + 30f); }
            Snd(SfxId.Up);
            string label = u == Upgrade.Atk ? "공격력 UP" : u == Upgrade.Spd ? "공격 속도 UP" : "체력 UP";
            AddText(P.x, P.y - 30f, label, K.Hex(0xffd34d), 16f);
            AddRing(P.x, P.y, 8f, 60f, 0.4f, K.Hex(0xffd34d), 3f, P);
            return true;
        }
    }
}
