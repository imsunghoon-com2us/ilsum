using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 적 스프라이트 — 16x24 도트(32x32 셀 중앙). 고블린부터 제작했고 유령/악마/사신은 M2b 에서 교체될 임시 아트를 쓴다(ArtSprites).
    /// 걷기: 0=서기, 1=왼발, 2=오른발(1의 좌우 반전).
    /// </summary>
    public static class ArtEnemies
    {
        public const int Cell = 32;
        public const int GoblinFootRow = 27;     // 콘텐츠 23행(마지막 한 줄은 비움) → 셀 안 발바닥 가장자리

        public static readonly Dictionary<char, Color32> GoblinPal = new Dictionary<char, Color32>
        {
            { 'k', K.Hex(0x1c1228) },
            { 'g', K.Hex(0x58b848) }, { 'G', K.Hex(0x347a38) }, { 'l', K.Hex(0xa0e080) },   // 초록 피부(기본/그림자/밝음)
            { 'y', K.Hex(0xffe060) }, { 'E', K.Hex(0x1c1228) }, { 'w', K.Hex(0xffffff) },   // 눈/동자/송곳니
            { 'd', K.Hex(0x3a1420) },                                                       // 입 안
            { 'b', K.Hex(0x9a6a40) }, { 'B', K.Hex(0x60402c) },                             // 가죽/곤봉
            { 'R', K.Hex(0xd83a34) }, { 'D', K.Hex(0x8a1c2c) },                             // 허리천
        };

        // 고블린 머리+상체 (반폭 8열 × 17행): 큰 귀, 노란 눈, 송곳니, 가죽 조끼
        static readonly string[] Top =
        {
            "...kkkkk",
            "..kgllgg",
            ".kgglggg",
            "kkgggggg",
            "kgkgyEgg",
            ".kkgyEgg",
            "..kgggGg",
            "..kddddd",
            "..kdwddd",
            "...kkkkk",
            "..kkbbbb",
            ".kgkbbBb",
            ".kggkbbb",
            ".kgGkbBb",
            ".kkkkRRR",
            "...kRRDD",
            "...kDDDD",
        };

        static readonly string[] LegsStandHalf =
        {
            "..kgggGk",
            "..kgGGGk",
            "..kggGGk",
            ".kBBBBBk",
            ".kBBBBBk",
            ".kkkkkkk",
            "........",
        };

        static readonly string[] LegsStepL =
        {
            "..kgggGkkGgggk..",
            "..kgGGGkkgGGgk..",
            ".kBBBBBkkggGgk..",
            ".kBBBBBkkBBBBk..",
            ".kkkkkkkkBBBBBk.",
            "........kkkkkkk.",
            "................",
        };

        public static void Register()
        {
            RegisterGoblin();
        }

        static void RegisterGoblin()
        {
            const string n = "grunt";
            var top = Sprites32.Mirror8(Top, n + "_top");
            top = Sprites32.Over(top, 8, 7, "__");                 // 송곳니는 좌우 한 쪽씩만 (가운데 입 유지)
            var stand = Sprites32.Mirror8(LegsStandHalf, n + "_legs");
            var stepL = LegsStepL;
            var stepR = Sprites32.Flip16(LegsStepL, n + "_legsR");

            // 곤봉: 오른손에 늘어뜨림 (몸 오른쪽 가장자리)
            var f0 = Club(Sprites32.Stack(top, stand));
            var f1 = Club(Sprites32.Stack(top, stepL));
            var f2 = Club(Sprites32.Stack(top, stepR));
            PixelArt.Grid(n + "0", f0, Cell, false, true, GoblinPal);
            PixelArt.Grid(n + "1", f1, Cell, false, true, GoblinPal);
            PixelArt.Grid(n + "2", f2, Cell, false, true, GoblinPal);
        }

        static string[] Club(string[] rows)
        {
            for (int y = 11; y <= 14; y++) rows = Sprites32.Over(rows, y, 14, "bk");
            rows = Sprites32.Over(rows, 15, 12, "kBBk");
            rows = Sprites32.Over(rows, 16, 12, "kBBk");
            rows = Sprites32.Over(rows, 17, 12, "kBBk");
            rows = Sprites32.Over(rows, 18, 12, "kkkk");
            return rows;
        }
    }
}
