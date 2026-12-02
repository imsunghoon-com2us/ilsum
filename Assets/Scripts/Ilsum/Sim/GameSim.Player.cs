using UnityEngine;

namespace Ilsum
{
    // 웨이브 진행 + 플레이어 행동/피격
    public sealed partial class GameSim
    {
        // ───────── 웨이브 ─────────
        void StartWave()
        {
            G.wave++;
            bool boss = G.wave % 3 == 0;
            int n = 3 + Mathf.FloorToInt(G.wave * 1.6f);
            G.queue.Clear();
            int count = boss ? Mathf.CeilToInt(n * 0.6f) : n;
            for (int i = 0; i < count; i++)
            {
                int pick;
                if (G.wave < 2) pick = 0;                                   // grunt
                else if (G.wave < 4) pick = Random.Range(0, 3) == 2 ? 1 : 0; // grunt,grunt,dasher
                else { int r = Random.Range(0, 4); pick = r == 2 ? 1 : r == 3 ? 2 : 0; } // grunt,grunt,dasher,brute
                G.queue.Add((EType)pick);
            }
            if (boss) G.queue.Insert(0, EType.Boss);
            G.spawnT = 0.6f; G.wstate = WState.Spawn;
            if (OnBanner != null) OnBanner("WAVE " + G.wave, boss ? "거대한 적이 나타난다" : "", boss);
        }

        void WaveTick(float dt)
        {
            if (G.wstate == WState.Spawn)
            {
                G.spawnT -= dt;
                if (G.queue.Count > 0 && G.spawnT <= 0f && enemies.Count < 12)
                {
                    var t = G.queue[0]; G.queue.RemoveAt(0);
                    SpawnEnemy(t); G.spawnT = 0.55f;
                }
                if (G.queue.Count == 0 && enemies.Count == 0)
                {
                    G.wstate = WState.Rest; G.restT = 2.2f;
                    P.hp = Mathf.Min(P.maxHp, P.hp + P.maxHp * 0.1f);
                    if (OnBanner != null) OnBanner("CLEAR", "잠시 숨을 고른다", false);
                }
            }
            else
            {
                G.restT -= dt;
                if (G.restT <= 0f) StartWave();
            }
        }

        void SpawnEnemy(EType type)
        {
            var t = K.Enemy[(int)type];
            float m = 1f + 0.16f * (G.wave - 1);
            float bm = 1f;
            if (type == EType.Boss) { bm = 1f + 0.55f * G.bossN; G.bossN++; }
            float x, y; int tries = 0;
            do
            {
                float a = K.Rnd(0f, K.TAU), d = K.Rnd(230f, 330f);
                x = K.Clamp(P.x + Mathf.Cos(a) * d, -K.Bound + 40f, K.Bound - 40f);
                y = K.Clamp(P.y + Mathf.Sin(a) * d, -K.Bound + 40f, K.Bound - 40f);
                tries++;
            } while (Hyp(x - P.x, y - P.y) < 180f && tries < 14);
            float hp = t.hp * m * bm;
            var e = new Enemy
            {
                type = type, boss = type == EType.Boss, x = x, y = y, kbR = t.kbR, r = t.r, hp = hp, maxHp = hp, spd = t.spd,
                dmg = t.dmg * (1f + 0.07f * (G.wave - 1)), state = EState.Move, cd = K.Rnd(0.5f, 1.1f), spawnT = 0.7f,
                sgn = Random.value < 0.5f ? 1f : -1f, kind = EKind.None, lastAtk = EKind.None
            };
            enemies.Add(e);
            AddRing(x, y, 40f, 6f, 0.7f, t.acc, 2f);
            if (type == EType.Boss) { Snd(SfxId.Boss); shk = Mathf.Max(shk, 6f); } else Snd(SfxId.Spawn);
        }

        // ───────── 플레이어 행동 ─────────
        Enemy NearestEnemy(float range)
        {
            Enemy best = null; float bd = range;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e.dead || e.spawnT > 0f) continue;
                float d = Hyp(e.x - P.x, e.y - P.y) - e.r;
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        public void TryAttack()
        {
            if (state != GState.Play) return;
            if (P.swing != null || P.atkLock > 0f || P.dashT > 0f) { P.buffer = 0.3f; return; }
            StartSwing();
        }

        void StartSwing()
        {
            int step = P.combo; var T = K.Sw[step];
            float spd = 1f + 0.15f * G.up[(int)Upgrade.Spd];
            var tg = NearestEnemy(190f);
            if (tg != null) P.face = Mathf.Atan2(tg.y - P.y, tg.x - P.x);
            else if (In.joyOn && Hyp(In.joyVx, In.joyVy) > 0.2f) P.face = Mathf.Atan2(In.joyVy, In.joyVx);
            P.flip = -P.flip;
            var sw = P.swingBuf;
            sw.step = step; sw.t = 0f; sw.dur = T.dur / spd; sw.hitAt = T.hitAt; sw.hit = false;
            sw.ang = P.face; sw.mul = T.mul; sw.kb = T.kb; sw.sgn = P.flip;
            P.swing = sw;
            float lunge = step == 2 ? 300f : 190f;
            P.kx += Mathf.Cos(P.face) * lunge; P.ky += Mathf.Sin(P.face) * lunge;
            P.combo = (step + 1) % 3;
            Snd(step == 2 ? SfxId.Swing2 : step == 1 ? SfxId.Swing1 : SfxId.Swing0);
            float life = sw.dur * 1.5f;
            if (step == 0) AddArc(P, sw.ang, 2.5f, 66f, sw.sgn, life, K.Blade, 13f);
            else if (step == 1) AddLine(P, sw.ang, 112f, life, K.Blade, 15f);
            else
            {
                AddArc(P, sw.ang, K.TAU, 96f, sw.sgn, life, K.Hex(0xfff3b0), 17f);
                AddArc(P, sw.ang + 0.6f, K.TAU, 74f, sw.sgn, life * 0.9f, K.Blade, 9f);
            }
        }

        void ApplyHits(Swing s)
        {
            float bs = DmgOf();
            bool any = false;
            float ca = Mathf.Cos(s.ang), sa = Mathf.Sin(s.ang);
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e.dead || e.spawnT > 0f) continue;
                float dx = e.x - P.x, dy = e.y - P.y, d = Hyp(dx, dy), a = Mathf.Atan2(dy, dx);
                bool ok;
                if (s.step == 0) ok = d < 80f + e.r && Mathf.Abs(K.AngDiff(a, s.ang)) < 1.3f;
                else if (s.step == 1)
                {
                    float f = dx * ca + dy * sa, l = Mathf.Abs(-dx * sa + dy * ca);
                    ok = f > -8f && f < 110f + e.r && l < 22f + e.r;
                }
                else ok = d < 110f + e.r;
                if (ok) { any = true; HitEnemy(e, bs * s.mul, a, s.kb, s.step, false); }
            }
            if (any)
            {
                bool fin = s.step == 2;
                hitstop = Mathf.Max(hitstop, fin ? 0.1f : 0.05f);
                shk = Mathf.Max(shk, fin ? 11f : 3.5f);
                if (fin) zoomP = Mathf.Max(zoomP, 0.04f);
                Snd(fin ? SfxId.HitHeavy : SfxId.HitLight);
            }
        }

        void HitEnemy(Enemy e, float dmg, float ang, float kb, int step, bool parry)
        {
            bool crit = Random.value < 0.12f;
            if (crit) dmg *= 1.5f;
            e.hp -= dmg; e.flash = 0.1f;
            e.kx += Mathf.Cos(ang) * kb * e.kbR; e.ky += Mathf.Sin(ang) * kb * e.kbR;
            float px = e.x - Mathf.Cos(ang) * e.r * 0.7f, py = e.y - Mathf.Sin(ang) * e.r * 0.7f;
            bool fin = step == 2 || parry;
            AddSparks(px, py, ang, fin ? 26 : 12, fin ? 380f : 270f, fin ? 1.1f : 0.8f);
            AddBurst(px, py, 0.14f, fin);
            bool gold = crit || fin;
            AddText(e.x, e.y - e.r - 4f, Mathf.Max(1, K.JsRound(dmg)).ToString(), gold ? K.Hex(0xffd34d) : K.Hex(0xffffff), gold ? 19f : 14f);
            if (step == 2 && !e.boss && e.state != EState.Stun) { e.state = EState.Stun; e.st = 0.6f; }
            if (e.hp <= 0f) Kill(e);
        }

        void Kill(Enemy e)
        {
            if (e.dead) return;
            e.dead = true; G.kills++;
            var t = K.Enemy[(int)e.type];
            AddSparks(e.x, e.y, 0f, e.boss ? 70 : 18, e.boss ? 520f : 320f, Mathf.PI);
            AddDots(e.x, e.y, e.boss ? 40 : 12, e.boss ? 260f : 150f, t.acc);
            AddRing(e.x, e.y, e.r, e.r * (e.boss ? 5f : 3f), 0.4f, t.acc, 3f);
            int n = e.boss ? 22 : (int)K.Clamp(2 + (int)(t.gold / 5f), 2, 5);
            float gold = t.gold * (1f + 0.08f * (G.wave - 1)), xp = t.xp * (1f + 0.05f * (G.wave - 1));
            for (int i = 0; i < n; i++)
            {
                float a = K.Rnd(0f, K.TAU), sp = K.Rnd(80f, 220f);
                var o = _orbPool.Get();
                o.x = e.x; o.y = e.y; o.vx = Mathf.Cos(a) * sp; o.vy = Mathf.Sin(a) * sp; o.age = 0f; o.got = false;
                o.g = Mathf.Max(1, K.JsRound(gold / n)); o.xp = xp / n;
                orbs.Add(o);
            }
            if (e.boss)
            {
                slowT = Mathf.Max(slowT, 0.9f); hitstop = Mathf.Max(hitstop, 0.16f); shk = Mathf.Max(shk, 18f); flashWhite = 0.45f;
                AddText(e.x, e.y - 50f, "보스 처치!", K.Hex(0xffd34d), 26f);
                Snd(SfxId.BossDie);
            }
            else Snd(SfxId.Kill);
        }

        void AddXP(float x)
        {
            G.xp += x;
            while (G.xp >= G.xpNext)
            {
                G.xp -= G.xpNext; G.lvl++; G.xpNext = K.JsRound(G.xpNext * 1.35f + 10f);
                P.maxHp = MaxHpOf(); P.hp = Mathf.Min(P.maxHp, P.hp + P.maxHp * 0.2f);
                AddText(P.x, P.y - 30f, "LEVEL UP", K.Xp, 18f); Snd(SfxId.Up);
                AddRing(P.x, P.y, 10f, 90f, 0.5f, K.Xp, 3f, P);
            }
        }

        public void StartDash(float dx, float dy)
        {
            if (state != GState.Play || P.dashCd > 0f) return;
            float m = Hyp(dx, dy); if (m == 0f) m = 1f; dx /= m; dy /= m;
            P.dDx = dx; P.dDy = dy; P.dashT = 0.18f; P.dashCd = 0.42f; P.inv = Mathf.Max(P.inv, 0.22f);
            P.swing = null; P.combo = 0; P.window = 0f; P.buffer = 0f; P.atkLock = 0f;
            P.face = Mathf.Atan2(dy, dx); P.afterT = 0f;
            Snd(SfxId.Dash);
            AddDots(P.x, P.y, 6, 90f, K.Hex(0x7d8cff));
            TryParry();
        }

        static bool Parryable(Enemy e)
        {
            return (e.state == EState.Wind && e.st <= 0.42f) ||
                   (e.state == EState.Act && e.kind == EKind.Charge && e.actT < 0.12f);
        }

        void TryParry()
        {
            bool did = false;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e.dead || e.spawnT > 0f) continue;
                if (Hyp(e.x - P.x, e.y - P.y) < 210f + e.r && Parryable(e)) { DoParry(e); did = true; }
            }
            if (!did) return;
            hitstop = 0.1f; slowT = 0.85f; shk = Mathf.Max(shk, 15f); zoomP = Mathf.Max(zoomP, 0.07f); flashWhite = 0.22f;
            P.inv = 0.9f;
            Snd(SfxId.Parry);
            AddText(P.x, P.y - 34f, "저스트 패링!", K.Hex(0xffd34d), 24f);
            AddRing(P.x, P.y, 10f, 170f, 0.45f, K.Hex(0xffffff), 4f, P);
            AddRing(P.x, P.y, 6f, 110f, 0.35f, K.Blade, 6f, P);
            for (int i = 0; i < bullets.Count; i++)
            {
                var b = bullets[i];
                if (Hyp(b.x - P.x, b.y - P.y) < 200f) { b.dead = true; AddSparks(b.x, b.y, 0f, 6, 200f, Mathf.PI); }
            }
        }

        void DoParry(Enemy e)
        {
            e.state = EState.Stun; e.st = e.boss ? 0.9f : 1.4f; e.cd = 0.5f;
            float a = Mathf.Atan2(e.y - P.y, e.x - P.x);
            HitEnemy(e, DmgOf() * (e.boss ? 2.2f : 3.2f), a, 650f, 2, true);
        }

        // ───────── 피격 ─────────
        bool HurtPlayer(float dmg, float fx0, float fy0)
        {
            if (P.inv > 0f || P.dashT > 0f || state != GState.Play) return false;
            P.hp -= dmg; P.inv = 0.7f;
            float a = Mathf.Atan2(P.y - fy0, P.x - fx0);
            P.kx += Mathf.Cos(a) * 320f; P.ky += Mathf.Sin(a) * 320f;
            shk = Mathf.Max(shk, 10f); hitstop = Mathf.Max(hitstop, 0.07f); flashRed = 0.4f;
            AddSparks(P.x, P.y, a, 14, 260f, 1f);
            AddText(P.x, P.y - 22f, "-" + K.JsRound(dmg), K.Hex(0xff6a78), 17f);
            Snd(SfxId.Hurt);
            if (P.hp <= 0f)
            {
                P.hp = 0f; state = GState.Dead; deadT = 0f; slowT = 5f; shk = 16f; flashWhite = 0.3f;
                P.swing = null; P.dashT = 0f;
                AddDots(P.x, P.y, 30, 260f, K.Paper);
            }
            return true;
        }

        // ───────── 플레이어 업데이트 ─────────
        void UpdPlayer(float dt, bool dead)
        {
            P.inv = Mathf.Max(0f, P.inv - dt); P.dashCd = Mathf.Max(0f, P.dashCd - dt);
            P.atkLock = Mathf.Max(0f, P.atkLock - dt); P.buffer = Mathf.Max(0f, P.buffer - dt);
            float mx = 0f, my = 0f;
            if (!dead)
            {
                if (In.joyOn) { mx = In.joyVx; my = In.joyVy; }
                else { mx = In.kbX; my = In.kbY; }
            }
            float mag = Hyp(mx, my);
            if (mag > 1f) { mx /= mag; my /= mag; }
            if (P.dashT > 0f)
            {
                P.dashT -= dt; P.x += P.dDx * 760f * dt; P.y += P.dDy * 760f * dt;
                P.afterT -= dt;
                if (P.afterT <= 0f) { P.afterT = 0.022f; AddAfter(P.x, P.y); }
            }
            else
            {
                float slow = P.swing != null ? (P.swing.step == 2 ? 0.12f : 0.5f) : 1f;
                float k = Mathf.Min(1f, dt * 16f);
                P.vx += (mx * 168f * slow - P.vx) * k; P.vy += (my * 168f * slow - P.vy) * k;
                P.x += P.vx * dt; P.y += P.vy * dt;
                P.walk += Hyp(P.vx, P.vy) * dt;
                if (mag > 0.2f && P.swing == null) P.face = Mathf.Atan2(my, mx);
            }
            P.x += P.kx * dt; P.y += P.ky * dt;
            float fr = Mathf.Exp(-9f * dt); P.kx *= fr; P.ky *= fr;
            P.x = K.Clamp(P.x, -K.Bound + P.r, K.Bound - P.r); P.y = K.Clamp(P.y, -K.Bound + P.r, K.Bound - P.r);

            if (P.swing != null)
            {
                var s = P.swing; s.t += dt / s.dur;
                if (!s.hit && s.t >= s.hitAt) { s.hit = true; ApplyHits(s); }
                if (s.t >= 1f)
                {
                    P.swing = null;
                    if (s.step == 2) { P.atkLock = 0.28f; P.window = 0f; } else P.window = 0.5f;
                }
            }
            else if (P.window > 0f)
            {
                P.window -= dt; if (P.window <= 0f) P.combo = 0;
            }
            if (P.swing == null && P.atkLock <= 0f && P.buffer > 0f && P.dashT <= 0f && !dead) { P.buffer = 0f; StartSwing(); }
        }
    }
}
