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
        // 미러 없이 프레임마다 직접 찍은 22행(셀 안 2~23행) 비대칭 3/4 포즈. 얼굴은 오른쪽(진행 방향)을 본다(왼쪽은 렌더 시 반전).
        // 구성: 머리 9행 / 몸통 7행(흰 어깨 갑옷, 큰 주먹, 금 허리띠) / 다리 6행. 눈은 1개를 앞 가장자리 쪽에 붙이고 코·입은 생략한다.
        static readonly string[] W_down0 =
        {
            "................",
            "................",
            "....k.kkkk......",
            "...kHkHHHHHk....",
            "...kHhhHHHHHk...",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "...kHHssssEssk..",
            "...kHsssssessk..",
            "...kHkssssssk...",
            "....kkSSSSkk....",
            "...kmmmkRRRRk...",
            "..kmmmMkRhRRRk..",
            ".kRRDDkRRRRRRk..",
            ".kRRDkRRRRRDsk..",
            ".kssskRRRRRDssk.",
            ".kssSkggggggssk.",
            "..kkkkDDDDDDkk..",
            "...kDDRRRRDDk...",
            "...kRDDkkRRDk...",
            "...kDDDkkkDDk...",
            "....kbbk.kbbk...",
            "..kbbBBk.kbBBBk.",
            "..kkkkkk.kkkkkk.",
        };
        static readonly string[] W_down1 =
        {
            "................",
            "................",
            "...k..kkkk......",
            "...kHkhHHHk.....",
            "...kHhHHHHHk....",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "..kHHsssssEsk...",
            "..kHHsssssesk...",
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
            "...kRDDkkDRDk...",
            "...kbbkkkBbbk...",
            "...kbBbkkBBBk...",
            "..kBBBBkkBBBBk..",
            "..kkkkkkkkkkkk..",
        };
        static readonly string[] W_down2 =
        {
            "................",
            "................",
            "...k..kkkk......",
            "..kHkhhHHHk.....",
            "..kHhhHHHHHk....",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "..kHHsssssEsk...",
            "..kHssssssesk...",
            "...kksssssssk...",
            "...kkkSSSSkk....",
            "..kmmmkRRRRk....",
            ".kmMMMkRhRRRk...",
            ".kRRDDkRRRRRk...",
            ".kRDDkkRRRRDRk..",
            ".kssSkRRRRRDsk..",
            ".kssSkggggggsk..",
            "..kkkDDDDDDkk...",
            "...kDRRRRDDDk...",
            "..kDDDRkkDDRk...",
            "..kbbDk.kkbbk...",
            ".kBbbkk.kkBbk...",
            ".kBBBbk.kkBBBk..",
            ".kkkkkk.kkkkkk..",
        };
        static readonly string[] W_up0 =
        {
            "................",
            "................",
            ".....kk.kkk.....",
            "...kHhhHHHHk....",
            "..kHhHHHHHHHk...",
            "..kRrRRRRRRRRk..",
            "..kRRRRRRRRRRk..",
            "..kHHHHHHHHHHk..",
            "..kHHHHHHHHHHk..",
            "...kHHHHHHHHk...",
            "...kkHHHHHHkk...",
            "..kmmkDRRDkmmk..",
            ".kmMMkRRhRkMMmk.",
            ".kRRDkRRRRkDRRk.",
            ".kRDDkRRRRRkDRk.",
            ".kssSkRRRRRksSk.",
            "..kkkggggggkkkk.",
            "..kkkDDDDDDDkk..",
            "...kRDDRRRDDk...",
            "...kRDDkkDDRk...",
            "...kbDBkkkbbk...",
            "...kbbBkkkBbk...",
            "..kbBBBkkkBBBk..",
            "..kkkkkk.kkkkk..",
        };
        static readonly string[] W_up1 =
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
            ".kmMMMkRhRkMMmk.",
            ".kRRDDkRRRkDRRk.",
            ".kRDDkRRRRkDDRk.",
            ".kssSkRRRRDkssk.",
            "..kkkggggggkkk..",
            "..kkkkDDDDDDkk..",
            "...kDDRRRRDDk...",
            "...kRDDkkDDDk...",
            "...kbDk.kkBbk...",
            "...kbbk.kBBbk...",
            "..kBBBBk.kBBBk..",
            "..kkkkkk.kkkkk..",
        };
        static readonly string[] W_up2 =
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
            "..kmmkRRRRRkmk..",
            ".kmMMkRRhRRkMmk.",
            ".kRRDkRRRRRkDRk.",
            ".kRDDkRRRRRkDRk.",
            ".kssSkRRRRRDssk.",
            "..kkkgggggggkkk.",
            "..kkkDDDDDDDkk..",
            "...kRDDRRRDDk...",
            "...kRDDkkDDDk...",
            "...kbbDkkBbbk...",
            "...kbBBkkBbbk...",
            "..kBBBBkkBBBBk..",
            "..kkkkkkkkkkkk..",
        };
        static readonly string[] W_side0 =
        {
            "................",
            "................",
            "....kkkkkk......",
            "...kHhhHHHk.....",
            "..kHhhHHHHHk....",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "..kHHsssssEsk...",
            "..kHHsssssesk...",
            "...kHsssssssk...",
            "...kkMMkSSSkk...",
            "...kmmmmkRRk....",
            "..kmMMmmkRRk....",
            "..kRDDkkRRRRk...",
            "..kkssSkRRRssk..",
            "...kssSkRRkssk..",
            "....kkgggggkk...",
            "....kDDDDDkk....",
            "....kRRRRDk.....",
            "....kRDDDDk.....",
            "...kRDDDDDk.....",
            "...kbbbBbbk.....",
            "....kBBBBBBBk...",
            "...kkkkkkkkkk...",
        };
        static readonly string[] W_side1 =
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
            "...kRDkkRDkk....",
            "..kbRDkkRDDbk...",
            ".kbbBk..kbBbbk..",
            ".kBBBk...kBBBk..",
            ".kkkkk...kkkkk..",
        };
        static readonly string[] W_side2 =
        {
            "................",
            "................",
            "....k.kkkk......",
            "...kHhhHHHk.....",
            "...kHhhhHHHk....",
            "..kRrRRRRRRRk...",
            "..kRRRRRRRRRk...",
            "..kHHsssssEsk...",
            "..kHHsssssesk...",
            "...kHsssssssk...",
            "....kMMkSSkk....",
            "....kmmmkRRk....",
            "...kmMMmkRRRk...",
            "...kRDDkRRRRkk..",
            "...kssSkRRkssk..",
            "...kssskRRkssk..",
            "....kkkggggkkk..",
            "....kDDDDDkkk...",
            "....kDRRRRDk....",
            "...kbRDkkRRDk...",
            "..kbbbRkkkDDbk..",
            "..kBbbk..kBBBk..",
            "..kBBbk..kBBBk..",
            "..kkkkk..kkkkk..",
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
