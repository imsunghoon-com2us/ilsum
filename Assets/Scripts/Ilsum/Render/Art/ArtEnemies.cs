using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 적 스프라이트. 고블린은 SpritePainter(48x48)로 제작. 유령/악마/사신은 M2b 에서 같은 방식으로 교체 예정이며
    /// 그때까지는 기존 16px ASCII 를 3배로 키운 임시 아트를 쓴다(ArtSprites).
    /// </summary>
    public static class ArtEnemies
    {
        public const int Cell = 48;

        static readonly Ramp Green = new Ramp(0x1c5a2c, 0x38a050, 0x62cc78, 0xa8f0b8);
        static readonly Ramp Leather = new Ramp(0x3a2214, 0x6a4024, 0x946034, 0xb88050);
        static readonly Ramp Boot = new Ramp(0x24140c, 0x4a2c18, 0x6a4228, 0x8a5a38);
        static readonly Ramp Cloth = new Ramp(0x40080c, 0x7c1820, 0xa02830, 0xc84448);
        static readonly Ramp Metal = new Ramp(0x4a5066, 0x8c94ac, 0xc4cadc, 0xf4f6ff);

        static readonly Color32 Yellow = K.Hex(0xffe060), Dark = K.Hex(0x1a0c10), White = K.Hex(0xffffff);

        public static void Register()
        {
            for (int f = 0; f < 2; f++) PixelArt.PixelsWithFlash("grunt" + f, PaintGoblin(f), Cell, Cell);
        }

        // 고블린: 큰 귀, 노란 눈, 송곳니, 가죽 조끼, 곤봉
        static Color32[] PaintGoblin(int frame)
        {
            var p = new SpritePainter(Cell, Cell);
            int b = frame == 0 ? 0 : 1;
            int ly = frame == 0 ? 1 : -1, ry = frame == 0 ? -1 : 1;

            // 곤봉 (오른손에 치켜듦) — 몸 뒤에 먼저
            p.Line(40, 33 + b, 43, 13 + b, 3.6f, Leather.b);
            p.Line(39.5f, 33 + b, 42.5f, 13 + b, 1.2f, Leather.l);
            p.Ellipse(43.5f, 11 + b, 4.8f, 7, Leather);
            p.Put(42, 9 + b, Metal.l); p.Put(45, 12 + b, Metal.l); p.Put(43, 15 + b, Metal.l);   // 쇠못

            // 다리 + 발
            p.RoundRect(17, 37 + b, 5, 7 + ly - b, 2, Green);
            p.RoundRect(26, 37 + b, 5, 7 + ry - b, 2, Green);
            p.RoundRect(14.5f, 42 + ly, 9, 4, 2, Boot);
            p.RoundRect(24.5f, 42 + ry, 9, 4, 2, Boot);

            // 팔
            p.Ellipse(11, 31 + b, 3.6f, 6.5f, Green);
            p.Ellipse(11, 37.5f + b, 3.2f, 3.2f, Green);
            p.Ellipse(37, 30 + b, 3.6f, 6f, Green);
            p.Ellipse(39, 33.5f + b, 3.2f, 3.2f, Green);

            // 가죽 조끼 + 허리천
            p.RoundRect(15, 26 + b, 18, 13, 4, Leather);
            p.Rect(23, 27 + b, 2, 11, Leather.d);
            p.Poly(new[] { new Vector2(17, 37 + b), new Vector2(31, 37 + b), new Vector2(29.5f, 43.5f + b), new Vector2(18.5f, 43.5f + b) }, Cloth);

            // 머리 + 귀
            p.Poly(new[] { new Vector2(15.5f, 15 + b), new Vector2(4, 10 + b), new Vector2(7.5f, 19 + b), new Vector2(15.5f, 21 + b) }, Green);
            p.Poly(new[] { new Vector2(32.5f, 15 + b), new Vector2(44, 10 + b), new Vector2(40.5f, 19 + b), new Vector2(32.5f, 21 + b) }, Green);
            p.Ellipse(24, 17 + b, 9.4f, 8.6f, Green);
            // 눈 (노란 눈에 어두운 눈동자) + 눈썹
            p.Rect(18, 15 + b, 4, 3, Yellow); p.Rect(26, 15 + b, 4, 3, Yellow);
            p.Rect(20, 15 + b, 2, 3, Dark); p.Rect(26, 15 + b, 2, 3, Dark);
            p.Line(17, 13.5f + b, 22, 15 + b, 1.4f, Green.d);
            p.Line(31, 13.5f + b, 26, 15 + b, 1.4f, Green.d);
            // 코, 입, 송곳니
            p.Ellipse(24, 19.5f + b, 2.4f, 1.8f, Green, 0.15f);
            p.Rect(19, 22 + b, 10, 2, Dark);
            p.Put(20, 22 + b, White); p.Put(20, 23 + b, White); p.Put(27, 22 + b, White); p.Put(27, 23 + b, White);
            p.Outline();
            return p.Pixels;
        }
    }
}
