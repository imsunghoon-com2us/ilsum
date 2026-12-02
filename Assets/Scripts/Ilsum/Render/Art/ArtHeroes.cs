using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 영웅 스프라이트(48x48)를 SpritePainter 로 조립한다. 뷰 3종(정면/후면/측면) × 걷기 2프레임.
    /// 좌우 반전은 렌더 시 flip 으로 처리한다. 지금은 전사만 제작 (발키리/마법사는 같은 구조로 추가 예정).
    /// 발 바닥 행(FootRow)은 45 — SceneRenderer 가 이 기준으로 그림자/충돌 중심에 맞춘다.
    /// </summary>
    public static class ArtHeroes
    {
        public const int Cell = 48;
        public const int FootRow = 45;

        // 공용 램프
        static readonly Ramp Skin = new Ramp(0xa8644a, 0xe0a074, 0xf4c496, 0xfde0bc);
        static readonly Ramp Metal = new Ramp(0x4a5066, 0x8c94ac, 0xc4cadc, 0xf4f6ff);
        static readonly Ramp Leather = new Ramp(0x3a2214, 0x6a4024, 0x946034, 0xb88050);
        static readonly Ramp Boot = new Ramp(0x24140c, 0x4a2c18, 0x6a4228, 0x8a5a38);
        static readonly Ramp Gold = new Ramp(0x8a6414, 0xd0a020, 0xf4d44c, 0xfff2a0);
        static readonly Ramp Bone = new Ramp(0x8a8068, 0xc8c0a8, 0xe8e0cc, 0xfffaf0);
        static readonly Ramp Beard = new Ramp(0x24140c, 0x4a2c1c, 0x6a4228, 0x8a5a38);

        // 직업 색
        static readonly Ramp WarriorArmor = new Ramp(0x6a1418, 0xc02830, 0xe85048, 0xff9078);
        static readonly Ramp WarriorCape = new Ramp(0x40080c, 0x7c1820, 0xa02830, 0xc84448);

        static readonly Color32 EyeDark = K.Hex(0x1a1020), White = K.Hex(0xffffff);

        public static void Register()
        {
            string[] views = { "down", "up", "side" };
            for (int v = 0; v < 3; v++)
                for (int f = 0; f < 2; f++)
                    PixelArt.PixelsWithFlash("hero_w_" + views[v] + f, PaintWarrior(v, f), Cell, Cell);
        }

        static Color32[] PaintWarrior(int view, int frame)
        {
            var p = new SpritePainter(Cell, Cell);
            int b = frame == 0 ? 0 : 1;                  // 몸 위아래 흔들림
            if (view == 0) Front(p, frame, b);
            else if (view == 1) Back(p, frame, b);
            else Side(p, frame, b);
            p.Outline();
            return p.Pixels;
        }

        // 걷기: 프레임 0 은 왼발 앞/오른발 듦, 프레임 1 은 반대
        static void Legs(SpritePainter p, int frame, int b, float lx, float rx)
        {
            int ly = frame == 0 ? 1 : -2, ry = frame == 0 ? -2 : 1;
            p.RoundRect(lx, 33 + b, 6, 9 + ly - b, 2, Leather);
            p.RoundRect(rx, 33 + b, 6, 9 + ry - b, 2, Leather);
            p.RoundRect(lx - 2, 40 + ly, 9, 5, 2, Boot);
            p.RoundRect(rx - 1, 40 + ry, 9, 5, 2, Boot);
        }

        static void Horns(SpritePainter p, int b)
        {
            p.Poly(new[] { new Vector2(15, 10 + b), new Vector2(9, 9 + b), new Vector2(4, 2 + b), new Vector2(10, 5.5f + b), new Vector2(16, 7 + b) }, Bone);
            p.Poly(new[] { new Vector2(33, 10 + b), new Vector2(39, 9 + b), new Vector2(44, 2 + b), new Vector2(38, 5.5f + b), new Vector2(32, 7 + b) }, Bone);
        }

        static void Front(SpritePainter p, int frame, int b)
        {
            int swing = frame == 0 ? 1 : -1;
            // 팔 (몸통 뒤)
            p.Ellipse(10, 28 + b, 4.2f, 8, WarriorArmor);
            p.Ellipse(38, 28 + b, 4.2f, 8, WarriorArmor);
            p.Ellipse(10, 36 + b + swing, 3.6f, 3.6f, Metal);
            p.Ellipse(38, 36 + b - swing, 3.6f, 3.6f, Metal);
            Legs(p, frame, b, 16, 26);
            // 몸통, 장식
            p.RoundRect(13, 20 + b, 22, 15, 4, WarriorArmor);
            p.Poly(new[] { new Vector2(24, 23 + b), new Vector2(27.5f, 26.5f + b), new Vector2(24, 30 + b), new Vector2(20.5f, 26.5f + b) }, Gold);
            p.RoundRect(13, 31 + b, 22, 4, 1, Gold);
            p.RoundRect(21.5f, 31 + b, 5, 4, 1, Metal);
            // 어깨 갑옷
            p.Ellipse(13.5f, 21.5f + b, 6.2f, 4.6f, Metal);
            p.Ellipse(34.5f, 21.5f + b, 6.2f, 4.6f, Metal);
            // 머리, 수염
            p.Ellipse(24, 14 + b, 8.5f, 8.7f, Skin);
            p.Ellipse(24, 20 + b, 6.6f, 4.2f, Beard, 0f, 17.5f + b);
            // 눈
            p.Rect(19, 15 + b, 3, 2, EyeDark); p.Rect(26, 15 + b, 3, 2, EyeDark);
            p.Put(19, 15 + b, White); p.Put(26, 15 + b, White);
            p.Rect(18, 14 + b, 5, 1, Beard.d); p.Rect(25, 14 + b, 5, 1, Beard.d);       // 눈썹
            // 투구
            p.Ellipse(24, 12.5f + b, 10, 8.8f, Metal, 0f, float.NegativeInfinity, 13 + b);
            p.RoundRect(14, 12 + b, 20, 3, 1, Metal, -0.08f);
            p.RoundRect(23, 13 + b, 2, 7, 0, Metal);                                        // 코 가드
            Horns(p, b);
        }

        static void Back(SpritePainter p, int frame, int b)
        {
            int swing = frame == 0 ? 1 : -1;
            p.Ellipse(10, 28 + b, 4.2f, 8, WarriorArmor);
            p.Ellipse(38, 28 + b, 4.2f, 8, WarriorArmor);
            p.Ellipse(10, 36 + b + swing, 3.6f, 3.6f, Metal);
            p.Ellipse(38, 36 + b - swing, 3.6f, 3.6f, Metal);
            Legs(p, frame, b, 16, 26);
            p.RoundRect(13, 20 + b, 22, 15, 4, WarriorArmor);
            p.Ellipse(13.5f, 21.5f + b, 6.2f, 4.6f, Metal);
            p.Ellipse(34.5f, 21.5f + b, 6.2f, 4.6f, Metal);
            // 망토 (등 전체를 덮음, 아랫단 톱니)
            p.RoundRect(12, 21 + b, 24, 15, 3, WarriorCape);
            p.Poly(new[] { new Vector2(12, 35 + b), new Vector2(36, 35 + b), new Vector2(34, 40 + b), new Vector2(30, 37.5f + b), new Vector2(26, 40.5f + b),
                           new Vector2(22, 37.5f + b), new Vector2(18, 40 + b), new Vector2(14, 37.5f + b) }, WarriorCape);
            // 머리카락 꼬리(투구 아래로 늘어짐) → 투구 뒷면
            p.Ellipse(24, 23.5f + b, 4.6f, 3.4f, Beard, 0f, 21.5f + b);
            p.Ellipse(24, 13.5f + b, 8.8f, 8.8f, Metal);
            p.Ellipse(24, 19.5f + b, 7.8f, 3.4f, Metal, -0.2f, 17.5f + b);                    // 목 가리개(어둡게)
            p.Rect(23, 6 + b, 2, 11, Metal.l); p.Rect(23, 6 + b, 2, 1, Metal.h);              // 중앙 능선
            p.Rect(17, 15 + b, 1, 1, Metal.h); p.Rect(30, 15 + b, 1, 1, Metal.h);             // 리벳
            p.Rect(17, 11 + b, 1, 1, Metal.l); p.Rect(30, 11 + b, 1, 1, Metal.l);
            p.Rect(14, 17 + b, 20, 1, Metal.d);                                               // 가리개 경계선
            Horns(p, b);
        }

        static void Side(SpritePainter p, int frame, int b)
        {
            int swing = frame == 0 ? 2 : -2;
            // 먼 쪽 팔
            p.Ellipse(21 - swing * 0.5f, 28 + b, 3.6f, 7.5f, WarriorArmor, -0.22f);
            // 다리: 앞/뒤 교차
            int sx = frame == 0 ? -2 : 2;
            int ly = frame == 0 ? 1 : -2, ry = frame == 0 ? -2 : 1;
            p.RoundRect(20 + sx, 33 + b, 6, 9 + ly - b, 2, Leather, -0.1f);
            p.RoundRect(26 - sx, 33 + b, 6, 9 + ry - b, 2, Leather);
            p.RoundRect(19 + sx, 40 + ly, 10, 5, 2, Boot, -0.1f);
            p.RoundRect(25 - sx, 40 + ry, 10, 5, 2, Boot);
            // 몸통
            p.RoundRect(16, 20 + b, 15, 15, 4, WarriorArmor);
            p.RoundRect(16, 31 + b, 15, 4, 1, Gold);
            // 가까운 쪽 팔 + 장갑
            p.Ellipse(24 + swing * 0.5f, 28 + b, 4, 7.5f, WarriorArmor);
            p.Ellipse(24 + swing * 0.5f, 36 + b, 3.6f, 3.6f, Metal);
            p.Ellipse(23, 21.5f + b, 5.8f, 4.6f, Metal);
            // 머리 (오른쪽을 봄)
            p.Ellipse(25, 14 + b, 8.2f, 8.7f, Skin);
            p.Ellipse(27, 20 + b, 5.8f, 4.2f, Beard, 0f, 17.5f + b);
            p.Rect(33, 17 + b, 2, 2, Skin.l);                                               // 코
            p.Rect(29, 15 + b, 3, 2, EyeDark); p.Put(29, 15 + b, White);
            p.Rect(28, 14 + b, 5, 1, Beard.d);
            // 투구 + 뿔(한쪽)
            p.Ellipse(24, 12.5f + b, 9.6f, 8.8f, Metal, 0f, float.NegativeInfinity, 13 + b);
            p.RoundRect(15, 12 + b, 19, 3, 1, Metal, -0.08f);
            p.RoundRect(31.5f, 13 + b, 2, 6, 0, Metal);
            p.Poly(new[] { new Vector2(19, 10 + b), new Vector2(12, 10 + b), new Vector2(7, 3 + b), new Vector2(14, 6.5f + b), new Vector2(20, 7.5f + b) }, Bone);
        }
    }
}
