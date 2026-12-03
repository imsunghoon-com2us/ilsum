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

        // 발키리: 전사 팔레트에 파란 갑옷 3톤·금발 3톤·청록 눈을 더한다 (Tools/png2ascii.py 의 PAL 과 동일해야 한다)
        public static readonly Dictionary<char, Color32> ValkyriePal = new Dictionary<char, Color32>
        {
            { 'k', K.Hex(0x1c1228) },
            { 's', K.Hex(0xf8c8a0) }, { 'S', K.Hex(0xd08c6c) },                                    // 피부/그림자
            { 'v', K.Hex(0x14906a) }, { 'E', K.Hex(0x1c1c48) }, { 'w', K.Hex(0xffffff) },          // 눈(청록)/눈동자/날개 하이라이트
            { 'Y', K.Hex(0xf0d070) }, { 'y', K.Hex(0xfff2b0) }, { 'O', K.Hex(0xb88838) },          // 금발(기본/밝음/어둠)
            { 'A', K.Hex(0x3a62c8) }, { 'a', K.Hex(0x7ab0ff) }, { 'Q', K.Hex(0x1e2c78) },          // 파란 갑옷(기본/밝음/어둠)
            { 'g', K.Hex(0xffd830) }, { 'G', K.Hex(0xc09420) },                                    // 금
            { 'm', K.Hex(0xe0e4f0) }, { 'M', K.Hex(0xa0a8c8) },                                    // 날개/스타킹/금속
            { 'b', K.Hex(0x9a6a40) }, { 'B', K.Hex(0x60402c) },                                    // 가죽/신발
        };

        // 마법사: 보라 로브 3톤·은발(m/M)·청록 발광 눈(c/C) (Tools/png2ascii.py 의 PAL 과 동일해야 한다)
        public static readonly Dictionary<char, Color32> WizardPal = new Dictionary<char, Color32>
        {
            { 'k', K.Hex(0x1c1228) },
            { 's', K.Hex(0xf8c8a0) }, { 'S', K.Hex(0xd08c6c) },                                    // 피부/그림자
            { 'c', K.Hex(0x60e8ff) }, { 'C', K.Hex(0x2090b0) },                                    // 발광 눈(밝음/아래쪽)
            { 'P', K.Hex(0x7a3ac8) }, { 'p', K.Hex(0xb078f0) }, { 'U', K.Hex(0x3a1c78) },          // 보라 로브/모자(기본/밝음/어둠)
            { 'g', K.Hex(0xffd830) }, { 'G', K.Hex(0xc09420) },                                    // 금(모자 띠·허리띠·밑단)
            { 'm', K.Hex(0xe0e4f0) }, { 'M', K.Hex(0xa0a8c8) },                                    // 은발
            { 'b', K.Hex(0x9a6a40) }, { 'B', K.Hex(0x60402c) },                                    // 가죽/신발
        };

        public static void Register()
        {
            RegisterWarrior();
            RegisterValkyrie();
            RegisterWizard();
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
            "..kmmmkRRRRkmmk.",
            ".kmmMMkRhRRRkmMk",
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
            "..kmmmkRRRRkmmk.",
            ".kmmMMkRhRRRkmMk",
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
            "..kmmmkRRRRkmmk.",
            ".kmmMMkRhRRRkmMk",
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
            ".kmMMMkRRRkMMmk.",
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
            ".kmMMMkRRRkMMmk.",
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

        // ───────── 발키리 (파란 날개 투구, 금발, 파란 갑옷) ─────────
        // 방패·창은 몸 스프라이트에 넣지 않고 무기처럼 따로 그린다(업그레이드 대비). 구성은 전사와 같다: 머리 9 / 몸통 7 / 다리 6.
        // 측면은 오른쪽을 본다(왼쪽은 렌더 시 반전). 걷기 포즈는 전사 프레임 구조를 따랐다.
        static readonly string[] V_down0 =
        {
            "................",
            "................",
            ".kwk..kkkk..kwk.",
            "kwwwkkAaAAAkkwwk",
            "kmwmkAaAAAAAkmwk",
            ".kMkkAAAAAAAkkMk",
            "..kkQQQQQQQQkk..",
            "..kYYsEssEsYYk..",
            "..kYYsvssvsYYk..",
            "..kYYssssssYYk..",
            "..kOYkSSSSkYOk..",
            ".kYOmkkAAAAkkmOk",
            ".kmmMkAaAAAkMmmk",
            ".kQAAkAAgAAkAAk.",
            ".kssSkAAAAAkssk.",
            ".kssSkAAAAAkssk.",
            "..kkkkGggggkkk..",
            "...kQQAAAAAQQk..",
            "...kmmAAAAAmmk..",
            "...kMMQQkQQMMk..",
            "...kbbbkkbbbbk..",
            "...kbbBkkBbbBk..",
            "...kBBBkkBBBBk..",
            "....kkk..kkkk...",
        };
        static readonly string[] V_down1 =
        {
            "................",
            "................",
            "................",
            ".kwk..kkkk..kwk.",
            "kwwwkkAaAAAkkwwk",
            "kmwmkAaAAAAAkmwk",
            ".kMkkAAAAAAAkkMk",
            "..kkQQQQQQQQkk..",
            "..kYYsEssEsYYk..",
            "..kYYsvssvsYYk..",
            "..kYYssssssYYk..",
            "..kOYkSSSSkYOk..",
            ".kYOmkkAAAAkkmOk",
            ".kmmMkAaAAAkMmmk",
            ".....QkAAAAQAk..",
            ".kAQQkAAAAAQsk..",
            ".kAAQkAAAAAgsk..",
            ".kssSkggggg.....",
            ".kkkkQQQQQQkk...",
            "...kmmAAAmmmk...",
            "...kAQQQQQQBk...",
            "...kbbbkkMMMk...",
            "...kbbbk.kkk....",
            "....kkk.........",
        };
        static readonly string[] V_down2 =
        {
            "................",
            "................",
            "................",
            ".kwk..kkkk..kwk.",
            "kwwwkkAaAAAkkwwk",
            "kmwmkAaAAAAAkmwk",
            ".kMkkAAAAAAAkkMk",
            "..kkQQQQQQQQkk..",
            "..kYYsEssEsYYk..",
            "..kYYsvssvsYYk..",
            "..kYYssssssYYk..",
            "..kOYkSSSSkYOk..",
            ".kYOmkkAAAAkkmOk",
            ".kmmMkAaAAAkMmmk",
            ".kAAQQkAAAA.....",
            ".kssSkAAAAAAkk..",
            ".kssSkAAAAAQAk..",
            ".....kgggggQsk..",
            "..kkkQQQQQQkkk..",
            "...kmmAAAmmmk...",
            "...kBQQQQQQAk...",
            "...kMMMkkbbbk...",
            "....kkk.kbbbk...",
            ".........kkk....",
        };
        static readonly string[] V_up0 =
        {
            "................",
            "................",
            ".kwk..kkkk..kwk.",
            "kwwwkkAaAAAkkwwk",
            "kmwmkAaAAAAAkmwk",
            ".kMkkAAAAAAAkkMk",
            "..kkQQQQQQQQkk..",
            "..kYyYYYYYYYYk..",
            "..kYYYOYYYOYYk..",
            "..kYYYOYYYOYYk..",
            "..kOYYOYYYOYOk..",
            "..kmmmkYYYkMmk..",
            ".kmMMMkAAAkMMmk.",
            ".kAAQQkAAAkQAAk.",
            ".kAQQkAAAAkQQAk.",
            ".kssSkAAAAQkssk.",
            "..kkkgGgggGkkk..",
            "..kkkkQQQQQQkk..",
            "...kmmAAAAmmk...",
            "...kAQQQQQQAk...",
            "...kmmmkkmmmk...",
            "...kbbbkkbbbk...",
            "...kbbbkkbbbk...",
            "....kkk..kkk....",
        };
        static readonly string[] V_up1 =
        {
            "................",
            "................",
            "................",
            ".kwk..kkkk..kwk.",
            "kwwwkkAaAAAkkwwk",
            "kmwmkAaAAAAAkmwk",
            ".kMkkAAAAAAAkkMk",
            "..kkQQQQQQQQkk..",
            "..kYyYYYYYYYYk..",
            "..kYYYOYYYOYYk..",
            "..kYYYOYYYOYYk..",
            "..kOYYOYYYOYOk..",
            "..kmmmkYYYkMmk..",
            ".kmMMMkAAAkMMmk.",
            ".....QkAAAkQQAk.",
            ".kAAQkAAAAkkssk.",
            ".kAQQkAAAAQkkk..",
            ".kssSgGgggG.....",
            "..kkkkQQQQQQkk..",
            "...kmmAAAAmmk...",
            "...kBQQQQQQAk...",
            "...kMMMkkbbbk...",
            "....kkk.kbbbk...",
            ".........kkk....",
        };
        static readonly string[] V_up2 =
        {
            "................",
            "................",
            "................",
            ".kwk..kkkk..kwk.",
            "kwwwkkAaAAAkkwwk",
            "kmwmkAaAAAAAkmwk",
            ".kMkkAAAAAAAkkMk",
            "..kkQQQQQQQQkk..",
            "..kYyYYYYYYYYk..",
            "..kYYYOYYYOYYk..",
            "..kYYYOYYYOYYk..",
            "..kOYYOYYYOYOk..",
            "..kmmmkYYYkMmk..",
            ".kmMMMkAAAkMMmk.",
            ".kAQQQkAAAk.....",
            ".kssSkAAAAkQAAk.",
            "..kkkkAAAAQQQAk.",
            ".....gGgggGkssk.",
            "..kkkkQQQQQQkk..",
            "...kmmAAAAmmk...",
            "...kAQQQQQQBk...",
            "...kbbbkkMMMk...",
            "...kbbbk.kkk....",
            "....kkk.........",
        };
        static readonly string[] V_side0 =
        {
            "................",
            "................",
            ".kwk..kkkk......",
            "kwwmkkAaAAAk....",
            "kmwmkAaAAAAAk...",
            ".kMkAAAAAAAAk...",
            "..kYQQQQQQQQk...",
            "..kYYYssssEsk...",
            "..kYYYssssvsk...",
            "..kYYYssssssk...",
            "..kOYYkSSSkk....",
            "..kYmmmmkAAk....",
            "..kOmMMmkAAk....",
            "...kAQQkAAAkk...",
            "...kssSkAAssk...",
            "...kssSkAAkssk..",
            "....kkkgggkssk..",
            "....kQQQQQkkk...",
            "...kmAAAAmk.....",
            "....kQQQQQk.....",
            ".....kmmmBk.....",
            ".....kbbbBBk....",
            ".....kbbbbk.....",
            "......kkkk......",
        };
        static readonly string[] V_side1 =
        {
            "................",
            "................",
            "................",
            ".kwk..kkkk......",
            "kwwmkkAaAAAk....",
            "kmwmkAaAAAAAk...",
            ".kMkAAAAAAAAk...",
            "..kYQQQQQQQQk...",
            "..kYYYssssEsk...",
            "..kYYYssssvsk...",
            "..kYYYssssssk...",
            "..kOYYkSSSkk....",
            "..kYmmmmkAAk....",
            "..kOmMMmkAAk....",
            "....kAQkAAkk....",
            ".....kskAssk....",
            ".....kskAkssk...",
            "......kggkssk...",
            "....kQQQQQkkk...",
            "...kmAAAAmk.....",
            "...kkQQQQQQk....",
            "..kbbbmmMBBBk...",
            "..kbbbbkkBBBBk..",
            "...kkkk..kkkk...",
        };
        static readonly string[] V_side2 =
        {
            "................",
            "................",
            "................",
            ".kwk..kkkk......",
            "kwwmkkAaAAAk....",
            "kmwmkAaAAAAAk...",
            ".kMkAAAAAAAAk...",
            "..kYQQQQQQQQk...",
            "..kYYYssssEsk...",
            "..kYYYssssvsk...",
            "..kYYYssssssk...",
            "..kOYYkSSSkk....",
            "..kYmmmmkAAk....",
            "..kOmMMmkAAk....",
            "..kAQQ.kAA.Akk..",
            ".kssS..kAA.ssk..",
            ".kssS..kAA.kssk.",
            "..kkk..ggg.kssk.",
            "....kQQQQQkkk...",
            "..kkmAAAAmk.....",
            "....kQQQQQkk....",
            "....kBBmmbbbk...",
            "....kBBBBbbbbk..",
            ".....kkkkkkkk...",
        };

        static void RegisterValkyrie()
        {
            const string n = "hero_v";
            Reg(n + "_down", V_down0, V_down1, V_down2, ValkyriePal);
            Reg(n + "_up", V_up0, V_up1, V_up2, ValkyriePal);
            Reg(n + "_side", V_side0, V_side1, V_side2, ValkyriePal);
        }

        // ───────── 마법사 (큰 뾰족 모자, 은발, 보라 로브, 청록 발광 눈) ─────────
        // 지팡이는 몸 스프라이트에 넣지 않고 무기처럼 따로 그린다. 구성은 전사와 같다: 머리(모자 포함) 9 / 몸통 7 / 다리 6.
        // 로브가 다리를 가리므로 걷기는 밑단 아래 부츠 교차와 손(소매 끝) 스윙으로 표현한다. 측면은 오른쪽을 본다(왼쪽은 렌더 시 반전).
        static readonly string[] M_down0 =
        {
            "................",
            "................",
            "........kk......",
            ".......kPPk.....",
            "......kPpPPk....",
            ".....kPpPPPPk...",
            "....kPPgGgGgPk..",
            ".kPPPPPPPPPPPPPk",
            "..kmmscsscsmmk..",
            "..kmmsCssCsmmk..",
            "..kmkkSSSSkkmk..",
            ".kUPPkkPPPPkkPPk",
            ".kUPUkPpPPPkUPUk",
            ".kPPUkPPgPPkUPPk",
            ".kPPUkPPPPPkUPPk",
            ".kssSkPPPPPkssk.",
            "..kkkkGggggkkk..",
            "..kUUPPPPPPUUk..",
            "..kUPPpPPPPPUk..",
            "..kUPPPPPPPPUk..",
            "..kgGgGgGgGgGk..",
            "...kbbbkkkkbbbk.",
            "...kBBBkkkkBBBk.",
            "....kkk....kkk..",
        };
        static readonly string[] M_down1 =
        {
            "................",
            "................",
            "................",
            "........kk......",
            ".......kPPk.....",
            "......kPpPPk....",
            ".....kPpPPPPk...",
            "....kPPgGgGgPk..",
            ".kPPPPPPPPPPPPPk",
            "..kmmscsscsmmk..",
            "..kmmsCssCsmmk..",
            "..kmkkSSSSkkmk..",
            ".kUPPkkPPPPkkPPk",
            ".kUPUkPpPPPkUPUk",
            ".kssSkPPgPPkUPPk",
            ".kkkkkPPPPPkUPPk",
            "..kkkkGggggkssk.",
            "..kUUPPPPPPUUk..",
            "..kUPPpPPPPPUk..",
            "..kUPPPPPPPPUk..",
            "..kgGgGgGgGgGk..",
            "...kbbbkkkkbbbk.",
            "...kkkkk..kBBBk.",
            "..........kkkkk.",
        };
        static readonly string[] M_down2 =
        {
            "................",
            "................",
            "................",
            "........kk......",
            ".......kPPk.....",
            "......kPpPPk....",
            ".....kPpPPPPk...",
            "....kPPgGgGgPk..",
            ".kPPPPPPPPPPPPPk",
            "..kmmscsscsmmk..",
            "..kmmsCssCsmmk..",
            "..kmkkSSSSkkmk..",
            ".kUPPkkPPPPkkPPk",
            ".kUPUkPpPPPkUPUk",
            ".kPPUkPPgPPkssk.",
            ".kssSkPPPPPkkkk.",
            ".kssSkGggggkkk..",
            "..kUUPPPPPPUUk..",
            "..kUPPpPPPPPUk..",
            "..kUPPPPPPPPUk..",
            "..kgGgGgGgGgGk..",
            "...kbbbkkkkbbbk.",
            "...kBBBk..kkkkk.",
            "...kkkkk........",
        };
        static readonly string[] M_up0 =
        {
            "................",
            "................",
            "........kk......",
            ".......kPPk.....",
            "......kPpPPk....",
            ".....kPpPPPPk...",
            "....kPPgGgGgPk..",
            ".kPPPPPPPPPPPPPk",
            "..kmmmmmmmmmmk..",
            "..kmmmMmmmMmmk..",
            "..kmmmMmmmMmmk..",
            ".kUPPkkmmmmkkPPk",
            ".kUPUkPmMmPkUPUk",
            ".kPPUkPmmPPkUPPk",
            ".kPPUkPPPPPkUPPk",
            ".kssSkPPPPPkssk.",
            "..kkkkGggggkkk..",
            "..kUUPPPPPPUUk..",
            "..kUPPPPUPPPUk..",
            "..kUPPPPUPPPUk..",
            "..kgGgGgGgGgGk..",
            "...kbbbkkkkbbbk.",
            "...kBBBkkkkBBBk.",
            "....kkk....kkk..",
        };
        static readonly string[] M_up1 =
        {
            "................",
            "................",
            "................",
            "........kk......",
            ".......kPPk.....",
            "......kPpPPk....",
            ".....kPpPPPPk...",
            "....kPPgGgGgPk..",
            ".kPPPPPPPPPPPPPk",
            "..kmmmmmmmmmmk..",
            "..kmmmMmmmMmmk..",
            "..kmmmMmmmMmmk..",
            ".kUPPkkmmmmkkPPk",
            ".kUPUkPmMmPkUPUk",
            ".kssSkPmmPPkUPPk",
            ".kkkkkPPPPPkUPPk",
            "..kkkkGggggkssk.",
            "..kUUPPPPPPUUk..",
            "..kUPPPPUPPPUk..",
            "..kUPPPPUPPPUk..",
            "..kgGgGgGgGgGk..",
            "...kbbbkkkkbbbk.",
            "...kkkkk..kBBBk.",
            "..........kkkkk.",
        };
        static readonly string[] M_up2 =
        {
            "................",
            "................",
            "................",
            "........kk......",
            ".......kPPk.....",
            "......kPpPPk....",
            ".....kPpPPPPk...",
            "....kPPgGgGgPk..",
            ".kPPPPPPPPPPPPPk",
            "..kmmmmmmmmmmk..",
            "..kmmmMmmmMmmk..",
            "..kmmmMmmmMmmk..",
            ".kUPPkkmmmmkkPPk",
            ".kUPUkPmMmPkUPUk",
            ".kPPUkPmmPPkssk.",
            ".kssSkPPPPPkkkk.",
            ".kssSkGggggkkk..",
            "..kUUPPPPPPUUk..",
            "..kUPPPPUPPPUk..",
            "..kUPPPPUPPPUk..",
            "..kgGgGgGgGgGk..",
            "...kbbbkkkkbbbk.",
            "...kBBBk..kkkkk.",
            "...kkkkk........",
        };
        static readonly string[] M_side0 =
        {
            "................",
            "................",
            "........kk......",
            ".......kPPk.....",
            "......kPpPPk....",
            ".....kPpPPPPk...",
            "....kPPgGgGgPk..",
            ".kPPPPPPPPPPPPPk",
            "..kmmmsssscsk...",
            "..kmmmssssCsk...",
            "..kmmmkSSSkk....",
            "...kPPPPkPPk....",
            "...kPpPUkPPk....",
            "...kPPUkPPPkk...",
            "...kssSkPPssk...",
            "...kssSkPPkssk..",
            "....kkkgggkssk..",
            "....kUUUUUkkk...",
            "...kUPPPPPUk....",
            "...kUPPpPPPUk...",
            "..kgGgGgGgGgk...",
            "....kbbbbbbbk...",
            "....kBBBBBBBk...",
            "....kkkkkkkkk...",
        };
        static readonly string[] M_side1 =
        {
            "................",
            "................",
            "................",
            "........kk......",
            ".......kPPk.....",
            "......kPpPPk....",
            ".....kPpPPPPk...",
            "....kPPgGgGgPk..",
            ".kPPPPPPPPPPPPPk",
            "..kmmmsssscsk...",
            "..kmmmssssCsk...",
            "..kmmmkSSSkk....",
            "...kPPPPkPPk....",
            "...kPpPUkPPk....",
            "...kPPUkPPPssk..",
            "...kssSkPPkssk..",
            "...kssSkPPkkkk..",
            "....kkkgggkkkk..",
            "....kUUUUUkkk...",
            "...kUPPPPPUk....",
            "..kgGgGgGgGgk...",
            "..kbbbk..kbbbbbk",
            "..kBBBk..kBBBBBk",
            "..kkkkk..kkkkkkk",
        };
        static readonly string[] M_side2 =
        {
            "................",
            "................",
            "................",
            "........kk......",
            ".......kPPk.....",
            "......kPpPPk....",
            ".....kPpPPPPk...",
            "....kPPgGgGgPk..",
            ".kPPPPPPPPPPPPPk",
            "..kmmmsssscsk...",
            "..kmmmssssCsk...",
            "..kmmmkSSSkk....",
            "...kPPPPkPPk....",
            "...kPpPUkPPk....",
            "...kssSkPPPkk...",
            "...kssSkPPssk...",
            "...kkkkkPPkssk..",
            "....kkkgggkssk..",
            "....kUUUUUkkk...",
            "...kUPPPPPUk....",
            "..kgGgGgGgGgk...",
            ".kbbbbk...kbbbk.",
            ".kBBBBk...kBBBk.",
            ".kkkkkk...kkkkk.",
        };

        static void RegisterWizard()
        {
            const string n = "hero_m";
            Reg(n + "_down", M_down0, M_down1, M_down2, WizardPal);
            Reg(n + "_up", M_up0, M_up1, M_up2, WizardPal);
            Reg(n + "_side", M_side0, M_side1, M_side2, WizardPal);
        }
    }
}
