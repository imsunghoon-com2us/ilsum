using UnityEngine;

namespace Ilsum
{
    public enum EType { Grunt, Dasher, Brute, Boss }
    public enum EState { Move, Wind, Act, Recover, Stun }
    public enum EKind { None, Slash, Slam, Charge, Ring }
    public enum GState { Title, Play, Dead }
    public enum WState { Rest, Spawn }
    public enum Upgrade { Atk = 0, Spd = 1, Hp = 2 }

    public enum SfxId
    {
        Swing0, Swing1, Swing2, HitLight, HitHeavy, Parry, Dash, Hurt, Kill, BossDie,
        Warn, Tick, Boss, Coin, Up, Deny, Slam, Spawn
    }

    public struct EnemyDef
    {
        public float r, hp, spd, dmg, xp, gold, kbR;
        public Color32 col, acc;
    }

    public struct SwingDef
    {
        public float dur, hitAt, mul, kb;
    }

    /// <summary>원본 웹게임(index.html)의 상수/테이블. 좌표 단위는 원본 픽셀과 동일하다.</summary>
    public static class K
    {
        public const float TAU = Mathf.PI * 2f;
        public const float Bound = 620f;

        /// <summary>
        /// 픽셀 렌더링에서 월드 1픽셀(= 스프라이트 1텍셀)의 월드 크기.
        /// 아레나 안쪽(±Bound = 1240)이 정확히 34칸(16px 타일)이 되도록 맞춘다.
        /// </summary>
        public const int TilePx = 16;            // 타일 한 칸의 픽셀 크기 (16px 손도트 타일)
        public const int TilesAcross = 27;       // 아레나 한 변의 타일 수 (27 x 16px = 432px)
        public const float WorldPerPx = (Bound * 2f) / (TilesAcross * TilePx);   // ≈ 2.87 (영웅 16x24 도트 ≈ 69 월드단위)

        public static Color32 Hex(uint rgb, byte a = 255)
        {
            return new Color32((byte)((rgb >> 16) & 255), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), a);
        }

        // 원본 ET 테이블 (EType 순서와 동일)
        public static readonly EnemyDef[] Enemy =
        {
            new EnemyDef { r = 12, hp = 30,  spd = 66, dmg = 12, col = Hex(0x262c58), acc = Hex(0x7d8cff), xp = 8,   gold = 5,   kbR = 1f },
            new EnemyDef { r = 10, hp = 22,  spd = 92, dmg = 14, col = Hex(0x3a1f3a), acc = Hex(0xff7ac8), xp = 10,  gold = 6,   kbR = 1.1f },
            new EnemyDef { r = 19, hp = 100, spd = 42, dmg = 22, col = Hex(0x3e271e), acc = Hex(0xffa24d), xp = 22,  gold = 14,  kbR = 0.45f },
            new EnemyDef { r = 36, hp = 520, spd = 40, dmg = 28, col = Hex(0x2a0f1f), acc = Hex(0xff3b5c), xp = 150, gold = 120, kbR = 0.12f },
        };

        // 원본 SW: 3단 콤보
        public static readonly SwingDef[] Sw =
        {
            new SwingDef { dur = 0.2f,  hitAt = 0.3f,  mul = 1f,    kb = 280f },
            new SwingDef { dur = 0.22f, hitAt = 0.3f,  mul = 1.25f, kb = 320f },
            new SwingDef { dur = 0.36f, hitAt = 0.35f, mul = 2.4f,  kb = 1150f },
        };

        public static readonly Color32[] SparkCols =
        {
            Hex(0xffffff), Hex(0xfff2a8), Hex(0xffb347), Hex(0xff7a3d)
        };

        // 팔레트 (CSS 변수)
        public static readonly Color32 Blade = Hex(0xbff3ff);
        public static readonly Color32 Gold = Hex(0xffcf5a);
        public static readonly Color32 Paper = Hex(0xece6d6);
        public static readonly Color32 Ink = Hex(0x070913);
        public static readonly Color32 Ink2 = Hex(0x0f1428);
        public static readonly Color32 Xp = Hex(0x6ee7b7);
        public static readonly Color32 Muted = Hex(0x8b93b8);
        public static readonly Color32 Danger = Hex(0xff3b30);

        // JS Math.round 와 동일(.5는 올림)
        public static int JsRound(float v) { return (int)Mathf.Floor(v + 0.5f); }

        public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }

        public static float AngDiff(float a, float b)
        {
            float d = a - b;
            while (d > Mathf.PI) d -= TAU;
            while (d < -Mathf.PI) d += TAU;
            return d;
        }

        public static float Rnd(float a, float b) { return a + Random.value * (b - a); }
    }
}
