using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 영웅 스프라이트(32x32) 손도트. FF6 필드 캐릭터처럼 큰 머리(치비), 1px 짙은 외곽선, 3톤 플랫 셰이딩, 디더링 없음.
    /// 뷰 3종(정면/후면/측면) × 걷기 3프레임(0=서기, 1=왼발, 2=오른발). 측면은 오른쪽을 보며 좌우 반전은 렌더 시 처리.
    /// 발 바닥 행(FootRow)은 29.
    /// </summary>
    public static class ArtHeroes
    {
        public const int Cell = 32;
        public const int FootRow = 29;

        // 전사 팔레트 (SNES 식 15색 이내): 외곽선/머리/머리띠·갑옷/피부/금속/금장식
        public static readonly Dictionary<char, Color32> WarriorPal = new Dictionary<char, Color32>
        {
            { 'k', K.Hex(0x1a0f26) },
            { 'B', K.Hex(0x5a3420) }, { 'b', K.Hex(0x8a5a38) },                                  // 머리카락/가죽
            { 'R', K.Hex(0xc02838) }, { 'r', K.Hex(0xf06048) }, { 'D', K.Hex(0x7a1428) },          // 붉은 갑옷(기본/밝음/어둠)
            { 's', K.Hex(0xf6bc90) }, { 'S', K.Hex(0xc47c5a) }, { 'w', K.Hex(0xffffff) },          // 피부/그림자/흰색
            { 'm', K.Hex(0xd8dce8) }, { 'M', K.Hex(0x9098b8) }, { 'N', K.Hex(0x586088) },          // 금속(밝음/기본/어둠)
            { 'g', K.Hex(0xf8d848) }, { 'G', K.Hex(0xc09020) },                                    // 금
        };

        public static void Register()
        {
            RegisterWarrior();
        }

        // 걷기 프레임 이름: 0 서기 / 1 왼발 / 2 오른발
        static void Reg(string baseName, string[] stand, string[] step1, string[] step2, Dictionary<char, Color32> pal)
        {
            PixelArt.Grid(baseName + "0", stand, Cell, false, true, pal);
            PixelArt.Grid(baseName + "1", step1, Cell, false, true, pal);
            PixelArt.Grid(baseName + "2", step2, Cell, false, true, pal);
        }

        // ───────── 전사 ─────────
        // 정면 상체 (반폭 16열 × 24행): 머리띠 + 갈색 머리, 붉은 갑옷, 금 허리띠/문장, 금속 견갑
        static readonly string[] FrontTop =
        {
            "................",
            ".........kkkkkkk",
            "........kBBBBBBB",
            ".......kBBBbBBbB",
            ".......kBBBBBBBB",
            ".......kRRRRRRRR",
            ".......kDDDDDDDD",
            ".......kBsssssss",
            ".......kBsBBBsss",
            ".......kssswksss",
            ".......kSsssksss",
            ".......kSsssssss",
            "........kSsssssS",
            ".........kSSSSSS",
            "..........kkkkkk",
            "...kkkkkkkkkkkkk",
            "...kmmMkRRRRRRRR",
            "...kmMNkRRrRRRRR",
            "...kMNNkRRRRRRgg",
            "...kRRRkRRRRRRgg",
            "...kRRDkRRRRRRRR",
            "...kRDDkgggggggg",
            "...ksssk" + "GGGGGGGm",
            "...kSSSk" + "DDDDDDDD",
        };

        // 후면 상체: 머리 뒷부분, 붉은 망토
        static readonly string[] BackTop =
        {
            "................",
            ".........kkkkkkk",
            "........kBBBBBBB",
            ".......kBBBbBBbB",
            ".......kBBBBBBBB",
            ".......kRRRRRRRR",
            ".......kDDDDDDDD",
            ".......kBBBBBBBB",
            ".......kBBbBBBbB",
            ".......kBBBBbBBB",
            ".......kBbBBBBBB",
            ".......kBBBBBBbB",
            "........kBBBBBBB",
            ".........kBBSSSS",
            "..........kkkkkk",
            "...kkkkkkkkkkkkk",
            "...kmmMkDDDDDDDD",
            "...kmMNkDDRDDDDD",
            "...kMNNkDDDDDDDD",
            "...kRRRkDDDDRDDD",
            "...kRRDkDDDDDDDD",
            "...kRDDkDDDDDDDD",
            "...ksssk" + "DDDDDDDD",
            "...kSSSk" + "DDDDDDDD",
        };

        // 다리 (정면/후면 공통): 서기(반폭 미러), 왼발 들기(전폭), 오른발 들기는 왼발의 좌우 반전
        static readonly string[] LegsStandHalf =
        {
            "........kbbbbbk.",
            "........kbbBbbk.",
            "........kbBBbbk.",
            "........kBBBBBk.",
            ".......kBBBBBBBk",
            ".......kkkkkkkkk",
        };

        static readonly string[] LegsStepL =
        {
            "........kbbbbbk..kbbbbbk........",
            "........kbbBbbk..kbbBbbk........",
            ".......kBBBBBBBk.kbBBbbk........",
            ".......kBBBBBBBk.kBBBBBk........",
            "......." + "kkkkkkkkk" + "kBBBBBBBk" + ".......",
            "................" + "kkkkkkkkk" + ".......",
        };

        // 측면 상체 (16열 본체, 오른쪽을 봄): 머리띠, 코, 눈
        static readonly string[] SideTop =
        {
            "................",
            ".....kkkkkkk....",
            "....kBBBBBBBk...",
            "...kBBbBBBBBBk..",
            "...kBBBBBBBBBBk.",
            "...kRRRRRRRRRRRk",
            "...kDDDDDDDDDDDk",
            "...kBBBssssssssk",
            "...kBBBsssBBBsk.",
            "...kBBBsssswksk.",
            "...kBBBsssssssSk",
            "...kBBBssssSSkk.",
            "....kBBsssSSk...",
            ".....kBBSSSk....",
            "......kkkkk.....",
            "....kkkkkkkkk...",
            "....kmmMRRRRRk..",
            "....kmMNRRrRRk..",
            "....kMNNRRRRRk..",
            "....kRRRRRRRRk..",
            "....kRRDRRRRRk..",
            "....kRDDggggGk..",
            "....kssskGGGGk..",
            "....kSSSkDDDDk..",
        };

        static readonly string[] SideLegsStand =
        {
            "....kbbbbbk.....",
            "....kbbBbbk.....",
            "....kbBBbbk.....",
            "....kBBBBBk.....",
            "....kBBBBBBBk...",
            "....kkkkkkkkk...",
        };
        static readonly string[] SideLegsStep1 =
        {
            "...kbbbbbbbk....",
            "..kbbbk.kbbbk...",
            "..kbbBk.kbBbk...",
            "..kBBBk.kBBBk...",
            ".kBBBBBk.kBBBBBk",
            ".kkkkkkk.kkkkkkk",
        };
        static readonly string[] SideLegsStep2 =
        {
            "...kbbbbbbbk....",
            "...kbbbk.kbbbk..",
            "...kbbBk.kbBbk..",
            "...kBBBk.kBBBk..",
            "..kBBBBBk.kBBBBk",
            "..kkkkkkk.kkkkkk",
        };

        static void RegisterWarrior()
        {
            const string n = "hero_w";
            // 정면
            var downTop = Sprites32.Mirror(FrontTop, n + "_downTop");
            var legsStand = Sprites32.Mirror(LegsStandHalf, n + "_legs");
            var legsL = LegsStepL; var legsR = Sprites32.Flip(LegsStepL, n + "_legsR");
            Reg(n + "_down", Sprites32.Stack(downTop, legsStand, Blank(2)), Sprites32.Stack(downTop, legsL, Blank(2)), Sprites32.Stack(downTop, legsR, Blank(2)), WarriorPal);
            // 후면
            var upTop = Sprites32.Mirror(BackTop, n + "_upTop");
            Reg(n + "_up", Sprites32.Stack(upTop, legsStand, Blank(2)), Sprites32.Stack(upTop, legsL, Blank(2)), Sprites32.Stack(upTop, legsR, Blank(2)), WarriorPal);
            // 측면
            var sideTop = Sprites32.Center16(SideTop, n + "_sideTop");
            Reg(n + "_side",
                Sprites32.Stack(sideTop, Sprites32.Center16(SideLegsStand, n + "_sl0"), Blank(2)),
                Sprites32.Stack(sideTop, Sprites32.Center16(SideLegsStep1, n + "_sl1"), Blank(2)),
                Sprites32.Stack(sideTop, Sprites32.Center16(SideLegsStep2, n + "_sl2"), Blank(2)), WarriorPal);
        }

        static string[] Blank(int rows)
        {
            var o = new string[rows];
            for (int i = 0; i < rows; i++) o[i] = new string('.', Cell);
            return o;
        }
    }
}
