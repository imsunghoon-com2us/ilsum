using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 영웅 스프라이트 — 16x24 도트(32x32 셀 중앙 배치). FF 픽셀 리마스터 풍: 큰 머리(치비 약 2.5등신), 큰 눈(색 있는 홍채 + 하이라이트),
    /// 덩어리진 머리카락, 부위별 4톤, 짙은 외곽선. 뷰 3종(정면/후면/측면) × 걷기 3프레임(0=서기, 1=왼발, 2=오른발).
    /// 미러 없이 전폭을 직접 찍은 비대칭 3/4 포즈. 얼굴은 오른쪽을 본다(왼쪽은 렌더 시 반전).
    /// </summary>
    public static class ArtHeroes
    {
        public const int Cell = 32;
        public const int FootRow = 28;      // 셀 안에서 발바닥 가장자리 행 (콘텐츠 24행이 4행~27행에 놓임)
        public const int W = 16, H = 24;

        public static readonly Dictionary<char, Color32> WarriorPal = new Dictionary<char, Color32>
        {
            { 'k', K.Hex(0x1c1228) },
            { 's', K.Hex(0xf8c8a0) }, { 'S', K.Hex(0xd08c6c) },                                    // 피부/그림자
            { 'e', K.Hex(0x3a78e8) }, { 'E', K.Hex(0x1c1c48) }, { 'w', K.Hex(0xffffff) },          // 홍채/눈동자/하이라이트
            { 'H', K.Hex(0xb8642c) }, { 'h', K.Hex(0xf8aa3c) }, { 'd', K.Hex(0x703a1c) },                                    // 머리카락(기본/밝음)
            { 'R', K.Hex(0xd83a34) }, { 'r', K.Hex(0xff7a58) }, { 'D', K.Hex(0x8a1c2c) },          // 붉은 갑옷(기본/밝음/어둠)
            { 'g', K.Hex(0xffd830) }, { 'G', K.Hex(0xc09420) },                                    // 금
            { 'm', K.Hex(0xe0e4f0) }, { 'M', K.Hex(0xa0a8c8) }, { 'N', K.Hex(0x646c98) },          // 금속
            { 'b', K.Hex(0x9a6a40) }, { 'B', K.Hex(0x60402c) },                                    // 가죽/신발
        };

        public static void Register()
        {
            RegisterWarrior();
        }

        static void Reg(string baseName, string[] stand, string[] step1, string[] step2, Dictionary<char, Color32> pal)
        {
            PixelArt.Grid(baseName + "0", stand, Cell, false, true, pal);
            PixelArt.Grid(baseName + "1", step1, Cell, false, true, pal);
            PixelArt.Grid(baseName + "2", step2, Cell, false, true, pal);
        }

        // ───────── 전사 (붉은 갑옷, 머리띠, 삐죽한 주황갈색 머리) ─────────
        // 사용자가 PNG(Docs/Art/warrior_fix)로 손질한 최종본을 Tools/png2ascii.py 로 변환한 프레임별 직접 도트. 측면은 오른쪽을 본다(왼쪽은 렌더 시 반전).
        // 구성: 머리 9행 / 몸통 7행(흰 어깨 갑옷, 큰 주먹, 금 허리띠) / 다리 6행. 정면은 눈 2개, 측면은 눈 1개를 앞쪽에 붙이고 코·입은 생략한다.
        static readonly string[] W_down0 =
        {
            "................",
            "................",
            "...k..kkkk......",
            "...kHkhHHHk.....",
            "...kHhHHHHHk....",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "..kHHsEssEssk...",
            "..kHHsessessk...",
            "...kHsssssssk...",
            "...kkSSSSSkk....",
            "..kmmmkRRRRk....",
            ".kmmMMkRhRRRk...",
            ".kRDDDkRRRRRkk..",
            ".kRRDkRRRRRDRk..",
            ".kssSkRRRRRDsk..",
            ".kssSkggggggsk..",
            "..kkkDDDDDDkk...",
            "...kDDRRRDDDk...",
            "...kRDDDDDDRk...",
            "...kRRRkkRRRk...",
            "...kbbbkkbbbk...",
            "...kbbbkkbbbk...",
            "....kkk..kkk....",
        };
        static readonly string[] W_down1 =
        {
            "................",
            "................",
            "................",
            "...k..kkkk......",
            "...kHkhHHHk.....",
            "...kHhHHHHHk....",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "..kHHsEssEssk...",
            "..kHHsessessk...",
            "...kHsssssssk...",
            "...kkSSSSSkk....",
            "..kmmmkRRRRk....",
            ".kmmMMkRhRRRkk..",
            ".....DkRRRRDRk..",
            ".kRDDkRRRRRDsk..",
            ".kRRDkRRRRRgsk..",
            ".kssSkggggg.....",
            ".kkkkDDDDDDkk...",
            "...kDDRRRDDDk...",
            "...kRDDDDDDBk...",
            "...khhbkkDDDk...",
            "...kbbbk.kkk....",
            "....kkk.........",
        };
        static readonly string[] W_down2 =
        {
            "................",
            "................",
            "................",
            "...k..kkkk......",
            "...kHkhHHHk.....",
            "...kHhHHHHHk....",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "..kHHsEssEssk...",
            "..kHHsessessk...",
            "...kHsssssssk...",
            "...kkSSSSSkk....",
            "..kmmmkRRRRk....",
            ".kRDDMkRhRRRk...",
            ".kRRDDkRRRR.....",
            ".kssSkRRRRRRkk..",
            ".kssSkRRRRRDRk..",
            ".....kgggggDsk..",
            "..kkkDDDDDDkkk..",
            "...kDDRRRDDDk...",
            "...kBDDDDDDRk...",
            "...kDDDkkhhbk...",
            "....kkk.kbbbk...",
            ".........kkk....",
        };
        static readonly string[] W_up0 =
        {
            "................",
            "................",
            ".....kk.kkk.....",
            "...kHhHHHHHk....",
            "...kHhHHHHHHk...",
            "..kRrRRRRRRRRk..",
            "..kRRRRRRRRRRk..",
            "..kHHHHHHHHHHk..",
            "..kHHHHHHHHHHk..",
            "...kHHHHHHHHk...",
            "...kkHHHHHHkk...",
            "..kmmmkRRRkMmk..",
            ".kmMMMkRRRkMMmk.",
            ".kRRDDkRRRkDRRk.",
            ".kRDDkRRRRkDDRk.",
            ".kssSkRRRRDkssk.",
            "..kkkhbhhhbkkk..",
            "..kkkkDDDDDDkk..",
            "...kDDRRRRDDk...",
            "...kRDDDDDDRk...",
            "...kRRRkkRRRk...",
            "...kbbbkkbbbk...",
            "...kbbbkkbbbk...",
            "....kkk..kkk....",
        };
        static readonly string[] W_up1 =
        {
            "................",
            "................",
            "................",
            ".....kk.kkk.....",
            "...kHhHHHHHk....",
            "...kHhHHHHHHk...",
            "..kRrRRRRRRRRk..",
            "..kRRRRRRRRRRk..",
            "..kHHHHHHHHHHk..",
            "..kHHHHHHHHHHk..",
            "...kHHHHHHHHk...",
            "...kkHHHHHHkk...",
            "..kmmmkRRRkMmk..",
            ".kmMMMkRRRkDRRk.",
            ".....DkRRRkDDRk.",
            ".kRRDkRRRRkkssk.",
            ".kRDDkRRRRDkkk..",
            ".kssShbhhhb.....",
            "..kkkkDDDDDDkk..",
            "...kDDRRRRDDk...",
            "...kBDDDDDDRk...",
            "...kDDDkkhhbk...",
            "....kkk.kbbbk...",
            ".........kkk....",
        };
        static readonly string[] W_up2 =
        {
            "................",
            "................",
            "................",
            ".....kk.kkk.....",
            "...kHhHHHHHk....",
            "...kHhHHHHHHk...",
            "..kRrRRRRRRRRk..",
            "..kRRRRRRRRRRk..",
            "..kHHHHHHHHHHk..",
            "..kHHHHHHHHHHk..",
            "...kHHHHHHHHk...",
            "...kkHHHHHHkk...",
            "..kmmmkRRRkMmk..",
            ".kRRDMkRRRkMMmk.",
            ".kRDDDkRRRk.....",
            ".kssSkRRRRkDRRk.",
            "..kkkkRRRRDDDRk.",
            ".....hbhhhbkssk.",
            "..kkkkDDDDDDkk..",
            "...kDDRRRRDDk...",
            "...kRDDDDDDBk...",
            "...khhbkkDDDk...",
            "...kbbbk.kkk....",
            "....kkk.........",
        };
        static readonly string[] W_side0 =
        {
            "................",
            "................",
            "...k.kkkk.......",
            "...kHhhHHHk.....",
            "...kHhhHHHHk....",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "..kHHsssssEsk...",
            "..kHHsssssesk...",
            "...kHsssssssk...",
            "...kkMMkSSkk....",
            "...kmmmmkRRk....",
            "...kmMMmkRRk....",
            "...kRDDkRRRkk...",
            "...kssSkRRssk...",
            "...kssSkRRkssk..",
            "....kkkgggkssk..",
            "....kDDDDDkkk...",
            "...kDRRRRDk.....",
            "....kDDDDDk.....",
            ".....kRRRBk.....",
            ".....kbbbBBk....",
            ".....kbbbbk.....",
            "......kkkk......",
        };
        static readonly string[] W_side1 =
        {
            "................",
            "................",
            "................",
            "...k.kkkk.......",
            "...kHhhHHHk.....",
            "...kHhhHHHHk....",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "..kHHsssssEsk...",
            "..kHHsssssesk...",
            "...kHsssssssk...",
            "...kkMMkSSkk....",
            "...kmmmmkRRk....",
            "...kmMMmkRRk....",
            "....kRDkRRkk....",
            ".....kskRssk....",
            ".....kskRkssk...",
            "......kggkssk...",
            "....kDDDDDkkk...",
            "...kDRRRRDk.....",
            "...kkDDDDDDk....",
            "..kbbbRRDBBBk...",
            "..kbbbbkkBBBBk..",
            "...kkkk..kkkk...",
        };
        static readonly string[] W_side2 =
        {
            "................",
            "................",
            "................",
            "...k.kkkk.......",
            "...kHhhHHHk.....",
            "...kHhhHHHHk....",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "..kHHsssssEsk...",
            "..kHHsssssesk...",
            "...kHsssssssk...",
            "...kkMMkSSkk....",
            "...kmmmmkRRk....",
            "...kmMMmkRRk....",
            "..kRDD.kRR.Rkk..",
            ".kssS..kRR.ssk..",
            ".kssS..kRR.kssk.",
            "..kkk..ggg.kssk.",
            "....kDDDDDkkk...",
            "..kkDRRRRDk.....",
            "....kDDDDDkk....",
            "....kBBRRbbbk...",
            "....kBBBBbbbbk..",
            ".....kkkkkkkk...",
        };

        static void RegisterWarrior()
        {
            const string n = "hero_w";
            Reg(n + "_down", W_down0, W_down1, W_down2, WarriorPal);
            Reg(n + "_up", W_up0, W_up1, W_up2, WarriorPal);
            Reg(n + "_side", W_side0, W_side1, W_side2, WarriorPal);
        }
    }
}
