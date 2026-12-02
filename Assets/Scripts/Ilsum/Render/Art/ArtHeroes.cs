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
            { 'H', K.Hex(0xb8642c) }, { 'h', K.Hex(0xf0a050) }, { 'd', K.Hex(0x703a1c) },                                    // 머리카락(기본/밝음)
            { 'R', K.Hex(0xd83a34) }, { 'r', K.Hex(0xff7a58) }, { 'D', K.Hex(0x8a1c2c) },          // 붉은 갑옷(기본/밝음/어둠)
            { 'g', K.Hex(0xf8d850) }, { 'G', K.Hex(0xc09420) },                                    // 금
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
        // 미러 없이 16x24 전폭을 직접 찍는다. 얼굴은 오른쪽(진행 방향)으로 틀어 눈이 앞 가장자리에 모이고,
        // 왼쪽 어깨(가까운 쪽)는 크게, 주먹은 크게, 다리는 약한 보폭으로 비대칭을 준다. 좌향은 렌더 시 반전.

        // 3/4 정면 머리 (11행)
        static readonly string[] DownHead =
        {
            "...k.kk.kk......",
            "..kHkHhHHHHk....",
            "..kHhhHHHHHHk...",
            "..kHHHHHHHHHHk..",
            "..kRRrRRRRRRgk..",
            "..kHSSSSSSSSsk..",
            "..kHsssssEsEsk..",
            "..kHsssssesesk..",
            "..kdkSSSSSSSk...",
        };
        static readonly string[] DownTorso =
        {
            "..kmmmkRRRRkk...",
            ".kmmMMkRrRRRRk..",
            ".kRRDDkRRRRRDDk.",
            ".kRRDDkRRRRRDDk.",
            ".kRDDkRRRRRRDDk.",
            ".kssSkRRRRRRDDk.",
            ".kssSkGgGgGgGGk.",
            "..kkkkDDDDDDkk..",
        };
        static readonly string[] LegsStand =
        {
            "...kDDRRRRDDk...",
            "...kRDDkkRRDk...",
            "...kRDDkkRRDk...",
            "...kbbbk.kbbbk..",
            "...kbBBk.kbBBk..",
            "..kBBBBk.kBBBBk.",
            "..kkkkkk.kkkkkk.",
        };
        // 왼발 앞, 오른발 뒤(들림)
        static readonly string[] LegsA =
        {
            "...kDDRRRRDDk...",
            "..kRDDkk.kRDDk..",
            "..kRDDkk.kRDDk..",
            "..kbbbk...kbbk..",
            ".kbBBbk...kBBk..",
            ".kBBBBk...kkk...",
            ".kkkkkk.........",
        };
        // 오른발 앞, 왼발 뒤(들림)
        static readonly string[] LegsB =
        {
            "...kDDRRRRDDk...",
            "..kRDk.kkkRDDk..",
            "..kRDk.kkkRDDk..",
            "..kbbk....kbbbk.",
            "..kBBk....kbBBbk",
            "..kkk.....kBBBBk",
            "..........kkkkkk",
        };

        // 후면 머리/상체
        static readonly string[] UpHead =
        {
            "...k.kk.k.......",
            "..kHkHhHHHHk....",
            "..kHhHHHhHHHk...",
            "..kHHHHHHHHHHk..",
            "..kRRRRRRRRRRk..",
            "..kRDHHHHHHHHk..",
            "..kHHHhHHHHHHk..",
            "..kHHHHHHHdHk...",
            "..kdkSSSSSkd....",
        };
        static readonly string[] UpTorso =
        {
            "..kmmmkRRRRkmmk.",
            ".kmmMMkRrRRkMMmk",
            ".kRRDDkRRRRkDRRk",
            ".kRRDDkRRRRkDRRk",
            ".kRDDkkRRRRkkDRk",
            ".kssSkRRRRRRkssk",
            ".kkkkGgGgGgGkkk.",
            "..kkkDDDDDDkkk..",
        };

        // 측면 (오른쪽을 봄): 눈 1개가 앞 가장자리에서 2칸 안쪽, 코 1점
        static readonly string[] SideHead =
        {
            "...k.kk.k.......",
            "..kHkHHkHkk.....",
            "..kHhHhHHHHk....",
            "..kHHHHHHHHHHk..",
            "..kRRRRRRRRRgk..",
            "..kHHSSSSSSssk..",
            "..kHHsssssEssk..",
            "..kHHsssssessk..",
            "..kHkSSSSSSk....",
        };
        static readonly string[] SideTorso =
        {
            "....kmmmkRRk....",
            "...kmMMmkRRRk...",
            "...kRDDkRRRRRk..",
            "...kRDDkRRRRRk..",
            "...kssSkRRRkssk.",
            "...kkkkkRRRkssk.",
            "....kkkGgGGgkk..",
            "....kDDDDDDDk...",
        };
        static readonly string[] SideLegsStand =
        {
            "....kDRRRRDk....",
            "....kRDDRDDk....",
            "....kRDDRDDk....",
            "....kbbbbbbk....",
            "....kbBBBBbk....",
            "....kBBBBBBBk...",
            "....kkkkkkkkk...",
        };
        static readonly string[] SideLegs1 =
        {
            "....kDRRRRDk....",
            "...kRDkkRDDk....",
            "...kRDkkRDDk....",
            "..kbbk.kbbbk....",
            ".kbBBk..kBBbk...",
            ".kBBBk...kBBBBk.",
            ".kkkkk...kkkkkk.",
        };
        static readonly string[] SideLegs2 =
        {
            "....kDRRRRDk....",
            "....kRDkkRDDk...",
            "....kRDkkRDDk...",
            "...kbbbk.kbbk...",
            "..kbBBbk.kBBk...",
            "..kBBBBBk.kkk...",
            "..kkkkkkk.......",
        };

        static void RegisterWarrior()
        {
            const string n = "hero_w";
            Reg(n + "_down", Sprites32.Stack(DownHead, DownTorso, LegsStand), Sprites32.Stack(DownHead, DownTorso, LegsA), Sprites32.Stack(DownHead, DownTorso, LegsB), WarriorPal);
            Reg(n + "_up", Sprites32.Stack(UpHead, UpTorso, LegsStand), Sprites32.Stack(UpHead, UpTorso, LegsA), Sprites32.Stack(UpHead, UpTorso, LegsB), WarriorPal);
            Reg(n + "_side", Sprites32.Stack(SideHead, SideTorso, SideLegsStand), Sprites32.Stack(SideHead, SideTorso, SideLegs1), Sprites32.Stack(SideHead, SideTorso, SideLegs2), WarriorPal);
        }
    }
}
