using UnityEngine;

namespace Ilsum
{
    // 적 AI: 이동 → 예고(wind) → 공격(act) → 후딜(recover) / 기절(stun)
    public sealed partial class GameSim
    {
        public static float SlamR(Enemy e) { return e.boss ? 135f : 78f; }

        void TryStartAttack(Enemy e, float d, float toP, bool p2)
        {
            if (!e.boss)
            {
                int busy = 0;
                for (int i = 0; i < enemies.Count; i++)
                {
                    var o = enemies[i];
                    if (!o.boss && (o.state == EState.Wind || o.state == EState.Act)) busy++;
                }
                if (busy >= 2) { e.cd = 0.25f; return; }
            }
            EKind kind = EKind.None; float w = 0f;
            if (e.type == EType.Grunt) { if (d < e.r + P.r + 34f) { kind = EKind.Slash; w = 0.75f; } }
            else if (e.type == EType.Dasher) { if (d < 260f && d > 90f) { kind = EKind.Charge; w = 0.85f; } }
            else if (e.type == EType.Brute) { if (d < e.r + 80f) { kind = EKind.Slam; w = 1.0f; } }
            else
            {
                // 보스: 거리별 패턴 풀에서 직전과 다른 패턴을 고른다
                bool close = d < 170f;
                EKind k; int g = 0;
                do
                {
                    int r = Random.Range(0, 4);
                    if (close) k = r < 2 ? EKind.Slam : r == 2 ? EKind.Ring : EKind.Charge;       // slam,slam,ring,charge
                    else k = (r == 0 || r == 2) ? EKind.Charge : r == 1 ? EKind.Ring : EKind.Slam; // charge,ring,charge,slam
                    g++;
                } while (k == e.lastAtk && g < 6);
                kind = k; w = k == EKind.Slam ? 1.1f : 1.0f; if (p2) w *= 0.82f;
            }
            if (kind == EKind.None) return;
            e.state = EState.Wind; e.kind = kind; e.wmax = w; e.st = w; e.aim = toP; e.ticked = false; e.lastAtk = kind;
            Snd(SfxId.Warn);
        }

        void BeginAct(Enemy e)
        {
            e.state = EState.Act; e.actT = 0f; e.hitDone = false;
            float d = Hyp(P.x - e.x, P.y - e.y), toP = Mathf.Atan2(P.y - e.y, P.x - e.x);
            if (e.kind == EKind.Slash)
            {
                e.actDur = 0.14f;
                AddArc(e, e.aim, 1.9f, e.r + 52f, 1f, 0.22f, K.Hex(0xff7a6a), 10f);
                Snd(SfxId.Swing0);
                if (d < e.r + 52f && Mathf.Abs(K.AngDiff(toP, e.aim)) < 0.95f) HurtPlayer(e.dmg, e.x, e.y);
            }
            else if (e.kind == EKind.Slam)
            {
                e.actDur = 0.18f;
                float R = SlamR(e);
                AddRing(e.x, e.y, 10f, R, 0.3f, K.Hex(0xff8a5c), 6f);
                AddSparks(e.x, e.y, 0f, 20, 300f, Mathf.PI); Snd(SfxId.Slam);
                if (d < R + P.r * 0.5f) HurtPlayer(e.dmg, e.x, e.y);
                if (d < R + 160f) shk = Mathf.Max(shk, e.boss ? 9f : 5f);
            }
            else if (e.kind == EKind.Charge)
            {
                e.actDur = e.boss ? 0.55f : 0.32f; e.cs = e.boss ? 500f : 580f; Snd(SfxId.Dash);
            }
            else if (e.kind == EKind.Ring)
            {
                e.actDur = 0.25f;
                int n = e.hp < e.maxHp * 0.5f ? 20 : 14; float off = K.Rnd(0f, K.TAU);
                for (int i = 0; i < n; i++)
                {
                    float a = off + (float)i / n * K.TAU;
                    var b = _bulletPool.Get();
                    b.x = e.x; b.y = e.y; b.vx = Mathf.Cos(a) * 160f; b.vy = Mathf.Sin(a) * 160f;
                    b.r = 6f; b.dmg = e.dmg * 0.45f; b.life = 3.2f; b.dead = false;
                    bullets.Add(b);
                }
                AddRing(e.x, e.y, e.r, e.r + 70f, 0.3f, K.Hex(0xff5468), 4f);
                Snd(SfxId.Slam);
            }
        }

        void UpdEnemy(Enemy e, float dt)
        {
            e.flash = Mathf.Max(0f, e.flash - dt);
            e.moving = false;
            e.x += e.kx * dt; e.y += e.ky * dt;
            float fr = Mathf.Exp(-6f * dt); e.kx *= fr; e.ky *= fr;
            e.x = K.Clamp(e.x, -K.Bound + e.r, K.Bound - e.r); e.y = K.Clamp(e.y, -K.Bound + e.r, K.Bound - e.r);
            if (e.spawnT > 0f) { e.spawnT -= dt; return; }

            float dx = P.x - e.x, dy = P.y - e.y, d = Hyp(dx, dy); if (d == 0f) d = 1f;
            float toP = Mathf.Atan2(dy, dx);
            bool p2 = e.boss && e.hp < e.maxHp * 0.5f;

            if (e.state == EState.Move)
            {
                e.face = toP; e.cd -= dt;
                float stopD = e.type == EType.Dasher ? 170f : e.r + P.r + 14f;
                if (d > stopD) { e.x += dx / d * e.spd * dt; e.y += dy / d * e.spd * dt; e.walk += e.spd * dt; e.moving = true; }
                else if (e.type == EType.Dasher)
                {
                    e.moving = true; e.walk += e.spd * dt * 0.5f;
                    // 대시러는 플레이어 주위를 맴돈다
                    float k = d < 120f ? -0.5f : 0f;
                    e.x += (dx / d * k - dy / d * 0.45f * e.sgn) * e.spd * dt;
                    e.y += (dy / d * k + dx / d * 0.45f * e.sgn) * e.spd * dt;
                }
                if (e.cd <= 0f) TryStartAttack(e, d, toP, p2);
            }
            else if (e.state == EState.Wind)
            {
                e.st -= dt;
                if ((e.kind == EKind.Slash || e.kind == EKind.Charge) && e.st > 0.35f) e.aim = toP;
                e.face = (e.kind == EKind.Slash || e.kind == EKind.Charge) ? e.aim : toP;
                if (!e.ticked && e.st <= 0.42f) { e.ticked = true; Snd(SfxId.Tick); }
                if (e.st <= 0f) BeginAct(e);
            }
            else if (e.state == EState.Act)
            {
                e.actT += dt;
                if (e.kind == EKind.Charge)
                {
                    e.x += Mathf.Cos(e.aim) * e.cs * dt; e.y += Mathf.Sin(e.aim) * e.cs * dt;
                    if (!e.hitDone && d < e.r + P.r + 2f && HurtPlayer(e.dmg, e.x, e.y)) e.hitDone = true;
                    if (Random.value < 0.6f) AddDots(e.x, e.y, 1, 40f, K.Enemy[(int)e.type].acc);
                }
                if (e.actT >= e.actDur) { e.state = EState.Recover; e.st = e.boss ? 0.7f : e.type == EType.Brute ? 0.9f : 0.6f; }
            }
            else if (e.state == EState.Recover)
            {
                e.st -= dt;
                if (e.st <= 0f) { e.state = EState.Move; e.cd = e.boss ? (p2 ? 0.5f : 1.0f) : K.Rnd(0.8f, 1.5f); }
            }
            else if (e.state == EState.Stun)
            {
                e.st -= dt;
                if (e.st <= 0f) { e.state = EState.Move; e.cd = 0.5f; }
            }
        }

        void Separate(float dt)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                var a = enemies[i]; if (a.spawnT > 0f) continue;
                for (int j = i + 1; j < enemies.Count; j++)
                {
                    var b = enemies[j]; if (b.spawnT > 0f) continue;
                    float dx = b.x - a.x, dy = b.y - a.y, min = a.r + b.r, d2 = dx * dx + dy * dy;
                    if (d2 < min * min && d2 > 0.01f)
                    {
                        float d = Mathf.Sqrt(d2), push = (min - d) * 0.5f * Mathf.Min(1f, dt * 12f);
                        float wa = a.boss ? 0.1f : 1f, wb = b.boss ? 0.1f : 1f, s = wa + wb;
                        a.x -= dx / d * push * 2f * wa / s; a.y -= dy / d * push * 2f * wa / s;
                        b.x += dx / d * push * 2f * wb / s; b.y += dy / d * push * 2f * wb / s;
                    }
                }
            }
        }
    }
}
