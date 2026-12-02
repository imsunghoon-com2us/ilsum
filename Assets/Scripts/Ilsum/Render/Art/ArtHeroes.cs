using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 영웅 스프라이트 — 16x24 도트(32x32 셀 중앙 배치). FF 픽셀 리마스터 풍: 큰 머리(치비 약 2.5등신), 큰 눈(색 있는 홍채 + 하이라이트),
    /// 덩어리진 머리카락, 부위별 4톤, 짙은 외곽선. 뷰 3종(정면/후면/측면) × 걷기 3프레임(0=서기, 1=왼발, 2=오른발).
    /// 정면/후면은 반폭(8열)을 미러한 뒤 비대칭 디테일을 Over 로 덧그린다. 측면은 오른쪽을 본다(왼쪽은 렌더 시 반전).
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
            { 'H', K.Hex(0x8a4a28) }, { 'h', K.Hex(0xc87840) },                                    // 머리카락(기본/밝음)
            { 'R', K.Hex(0xd83a34) }, { 'r', K.Hex(0xff7a58) }, { 'D', K.Hex(0x8a1c2c) },          // 붉은 갑옷(기본/밝음/어둠)
            { 'g', K.Hex(0xf8d850) }, { 'G', K.Hex(0xc09420) },                                    // 금
            { 'm', K.Hex(0xe0e4f0) }, { 'M', K.Hex(0xa0a8c8) }, { 'N', K.Hex(0x646c98) },          // 금속
            { 'b', K.Hex(0x9a6a40) }, { 'B', K.Hex(0x60402c) },                                    // 가죽/신발
        };

        public static void Register()
        {
            RegisterWarrior();
        }

        // 좌상단 광원을 입히는 치환표 (오른쪽 가장자리는 어둡게, 왼쪽 가장자리는 밝게)
        static readonly Dictionary<char, char> ToDark = new Dictionary<char, char>
        {
            { 'R', 'D' }, { 'r', 'R' }, { 's', 'S' }, { 'H', 'B' }, { 'h', 'H' }, { 'g', 'G' }, { 'm', 'M' }, { 'M', 'N' }, { 'b', 'B' },
        };
        static readonly Dictionary<char, char> ToLight = new Dictionary<char, char>
        {
            { 'R', 'r' }, { 'D', 'R' }, { 'S', 's' }, { 'H', 'h' }, { 'B', 'b' }, { 'M', 'm' }, { 'N', 'M' }, { 'G', 'g' },
        };

        /// <summary>대칭 스프라이트에 좌상단 광원을 입힌다 (정면/후면 몸·머리 전체).</summary>
        static string[] Lit(string[] rows)
        {
            rows = Sprites32.Remap(rows, 11, 14, ToDark);
            rows = Sprites32.Remap(rows, 2, 3, ToLight);
            return rows;
        }

        static void Reg(string baseName, string[] stand, string[] step1, string[] step2, Dictionary<char, Color32> pal)
        {
            PixelArt.Grid(baseName + "0", stand, Cell, false, true, pal);
            PixelArt.Grid(baseName + "1", step1, Cell, false, true, pal);
            PixelArt.Grid(baseName + "2", step2, Cell, false, true, pal);
        }

        // ───────── 전사 (붉은 갑옷, 머리띠, 짧은 갈색 머리) ─────────
        // 정면 머리 (반폭 8열 × 11행). 눈은 2x2 (E 눈동자, e 푸른 홍채, w 하이라이트)
        static readonly string[] DownHead =
        {
            "..k..k.k",
            ".kHkkHkH",
            ".kHhHHHH",
            ".kHHHHHH",
            ".kRRRRRR",
            ".kDDDDDD",
            ".kHsssss",
            ".ksEesss",
            ".ksEwsss",
            ".kssssss",
            "..kkSSSS",
        };
        // 정면 상체 (7행): 금속 견갑, 붉은 갑옷 + 금 문장, 금 허리띠, 장갑
        static readonly string[] DownTorso =
        {
            ".kMmmkRR",
            "kMmMkRrR",
            "kRRDkRRR",
            "kRDDkRRg",
            "ksDDkGGg",
            "kssSkDDD",
            ".kkkkDDD",
        };
        // 다리 (서기: 반폭 미러, 걷기: 전폭)
        static readonly string[] LegsStandHalf =
        {
            "..kDDDDD",
            "..kbbbbk",
            "..kbBBbk",
            "..kBBBBk",
            ".kBBBBBk",
            ".kkkkkkk",
        };
        static readonly string[] LegsStepL =
        {
            "..kDDDDDDDDDDk..",
            "..kbbbbkkbbbbk..",
            "..kbBBbkkbBBbk..",
            ".kBBBBBkkbBBbk..",
            ".kkkkkkkkBBBBBk.",
            "........kkkkkkk.",
        };

        // 후면 머리/상체: 머리카락 뒷면 + 머리띠 매듭, 갑옷 등판
        static readonly string[] UpHead =
        {
            "..k..k.k",
            ".kHkkHkH",
            ".kHhHHHH",
            ".kHHHHHH",
            ".kRRRRRR",
            ".kDDDDDD",
            ".kHHHHHH",
            ".kHHhHHH",
            ".kHHHHHH",
            ".kHHHHHH",
            "..kkHSSS",
        };
        static readonly string[] UpTorso =
        {
            ".kMmmkRR",
            "kMmMkRrR",
            "kRRDkRRR",
            "kRDDkRRR",
            "ksDDkGGG",
            "kssSkDDD",
            ".kkkkDDD",
        };

        // 측면 (전폭 16열, 오른쪽을 봄)
        static readonly string[] SideBody =
        {
            "....kkkkkk......",
            "...kHhhHHHk.....",
            "..kHhHHHHHHk....",
            "..kRRRRRRRRRk...",
            "..kDDDDDDDDDk...",
            "..kHHssssssssk..",
            "..kHHsssEesssk..",
            "..kHHsssEwsssk..",
            "..kHHssssssssSk.",
            "..kHHsssssSSkk..",
            "...kkHHSSSSk....",
            "....kMmmkRRRk...",
            "...kMmMkRRrRRk..",
            "...kRRDkRRRRRk..",
            "...kRDDkRRRRgk..",
            "...ksDDkGGGGgk..",
            "...kssSkDDDDDk..",
            "....kkkkDDDDk...",
        };
        static readonly string[] SideLegsStand =
        {
            "....kDDDDDDk....",
            "....kbbbbbk.....",
            "....kbBBbbk.....",
            "....kBBBBBk.....",
            "....kBBBBBBBk...",
            "....kkkkkkkkk...",
        };
        static readonly string[] SideLegsStep1 =
        {
            "...kDDDDDDDk....",
            "..kbbbkkbbbbk...",
            "..kbBbk.kbBBbk..",
            ".kBBBBk.kBBBBk..",
            ".kBBBBBk.kBBBBBk",
            ".kkkkkkk.kkkkkkk",
        };
        static readonly string[] SideLegsStep2 =
        {
            "....kDDDDDDDk...",
            "...kbbbbkkbbbk..",
            "..kbBBbk.kbBbk..",
            "..kBBBBk.kBBBBk.",
            ".kBBBBBk.kBBBBBk",
            ".kkkkkkk.kkkkkkk",
        };

        static void RegisterWarrior()
        {
            const string n = "hero_w";
            // 정면
            var head = Sprites32.Mirror8(DownHead, n + "_dh");
            head = Sprites32.Over(head, 0, 0, "...k..k....k....");   // 불규칙한 비대칭 스파이크(왕관처럼 보이지 않게)
            head = Sprites32.Over(head, 1, 0, "..kHk.kHk.kHk...");
            head = Sprites32.Over(head, 4, 7, "gg");          // 머리띠 금 장식
            head = Sprites32.Over(head, 9, 7, "SS");          // 입
            head = Lit(head);
            var torso = Lit(Sprites32.Mirror8(DownTorso, n + "_dt"));
            var legsStand = Sprites32.Mirror8(LegsStandHalf, n + "_dl");
            var legsL = LegsStepL; var legsR = Sprites32.Flip16(LegsStepL, n + "_dlr");
            Reg(n + "_down", Sprites32.Stack(head, torso, legsStand), Sprites32.Stack(head, torso, legsL), Sprites32.Stack(head, torso, legsR), WarriorPal);

            // 후면
            var uh = Sprites32.Mirror8(UpHead, n + "_uh");
            uh = Sprites32.Over(uh, 0, 0, "...k..k....k....");
            uh = Sprites32.Over(uh, 1, 0, "..kHk.kHk.kHk...");
            uh = Sprites32.Over(uh, 4, 7, "gg");
            uh = Lit(uh);
            var ut = Lit(Sprites32.Mirror8(UpTorso, n + "_ut"));
            Reg(n + "_up", Sprites32.Stack(uh, ut, legsStand), Sprites32.Stack(uh, ut, legsL), Sprites32.Stack(uh, ut, legsR), WarriorPal);

            // 측면
            Reg(n + "_side",
                Sprites32.Stack(SideBody, SideLegsStand),
                Sprites32.Stack(SideBody, SideLegsStep1),
                Sprites32.Stack(SideBody, SideLegsStep2), WarriorPal);
        }
    }
}
