using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 적 스프라이트 손도트(32x32). 고블린(정면 3프레임)부터 제작했고, 유령/악마/사신은 M2b 에서 교체될 임시 아트를 쓴다(ArtSprites).
    /// 걷기: 0=서기, 1=왼발, 2=오른발(1의 좌우 반전, 곤봉 위치도 함께 반전되므로 곤봉은 몸통과 따로 덮어쓴다).
    /// </summary>
    public static class ArtEnemies
    {
        public const int Cell = 32;
        public const int GoblinFootRow = 29;

        public static readonly Dictionary<char, Color32> GoblinPal = new Dictionary<char, Color32>
        {
            { 'k', K.Hex(0x1a0f26) },
            { 'g', K.Hex(0x48b858) }, { 'G', K.Hex(0x2c7a3c) }, { 'l', K.Hex(0x8ae092) },   // 초록 피부(기본/그림자/밝음)
            { 'y', K.Hex(0xffe060) }, { 'd', K.Hex(0x2a1018) }, { 'w', K.Hex(0xffffff) },   // 눈/동자·입/송곳니
            { 'b', K.Hex(0x8a5a38) }, { 'B', K.Hex(0x5a3420) },                              // 가죽/곤봉
            { 'R', K.Hex(0xc02838) }, { 'D', K.Hex(0x7a1428) },                              // 허리천
            { 'm', K.Hex(0xd8dce8) },                                                        // 쇠못
        };

        // 고블린 상체 (반폭 16열 × 24행): 큰 귀, 노란 눈, 송곳니, 가죽 조끼
        static readonly string[] Top =
        {
            "................",
            "................",
            ".........kkkkkkk",
            "........kggggggg",
            ".......kgglggggg",
            "..kk...kgggggggg",
            ".kllk..kgggggggg",
            ".kgggkkggggggggg",
            "..kgGgkgyyyyygGg",
            "...kGgkgydyyydgg",
            "....kkkggggggggg",
            ".......kgggkgggg",
            "........kgggGggg",
            "........kddddddd",
            "........kdwddwdd",
            ".........kkkkkkk",
            "....kkkkkkkkkkkk",
            "...kgGkbbbbbbbbb",
            "...kggkbbBbbbbbb",
            "...kggkbbbbbBbbb",
            "...kgGkbbbbbbbbb",
            "...kggkBBBBBBBBB",
            "...kkkkDRRRRRRRR",
            "......kDDDDDDDDD",
        };

        static readonly string[] LegsStandHalf =
        {
            "........kggggGk.",
            "........kggGggk.",
            "........kGGGGGk.",
            ".......kBBBBBBBk",
            ".......kkkkkkkkk",
            "................",
        };

        static readonly string[] LegsStepL =
        {
            "........kggggGk..kggggGk........",
            "........kggGggk..kggGggk........",
            ".......kBBBBBBBk.kGGGGGk........",
            ".......kkkkkkkkk.kBBBBBBBk......",
            "................" + "kkkkkkkkkk" + "......",
            "................................",
        };

        public static void Register()
        {
            RegisterGoblin();
        }

        static void RegisterGoblin()
        {
            const string n = "grunt";
            var top = Sprites32.Mirror(Top, n + "_top");
            var stand = Sprites32.Mirror(LegsStandHalf, n + "_legs");
            var stepL = LegsStepL;
            var stepR = Sprites32.Flip(LegsStepL, n + "_legsR");

            string[] f0 = Sprites32.Stack(top, stand, Blank(2));
            string[] f1 = Sprites32.Stack(top, stepL, Blank(2));
            string[] f2 = Sprites32.Stack(top, stepR, Blank(2));
            // 곤봉 (오른손에 치켜듦) — 모든 프레임에 같은 위치로 덮어쓴다
            f0 = Club(f0); f1 = Club(f1); f2 = Club(f2);
            PixelArt.Grid(n + "0", f0, Cell, false, true, GoblinPal);
            PixelArt.Grid(n + "1", f1, Cell, false, true, GoblinPal);
            PixelArt.Grid(n + "2", f2, Cell, false, true, GoblinPal);
        }

        static string[] Club(string[] rows)
        {
            rows = Sprites32.Over(rows, 7, 25, "kBBBk");
            rows = Sprites32.Over(rows, 8, 24, "kBbBBk");
            rows = Sprites32.Over(rows, 9, 24, "kBmBBk");
            rows = Sprites32.Over(rows, 10, 24, "kBBBBk");
            rows = Sprites32.Over(rows, 11, 25, "kBBBk");
            for (int y = 12; y <= 19; y++) rows = Sprites32.Over(rows, y, 26, "kbbk");
            rows = Sprites32.Over(rows, 20, 25, "kggbk");
            rows = Sprites32.Over(rows, 21, 25, "kgggk");
            rows = Sprites32.Over(rows, 22, 25, "kkkkk");
            return rows;
        }

        static string[] Blank(int rows)
        {
            var o = new string[rows];
            for (int i = 0; i < rows; i++) o[i] = new string('.', Cell);
            return o;
        }
    }
}
