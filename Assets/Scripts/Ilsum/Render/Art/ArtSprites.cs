using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 영웅/적/아이템 스프라이트 데이터 (ASCII 그리드). 오리지널 아트이며 외곽선·피격 실루엣은 PixelArt 가 자동 생성한다.
    /// 영웅은 'a'(주색) 'A'(주색 어둡게) 'h'(장식)를 직업 팔레트로 치환한다.
    /// </summary>
    public static class ArtSprites
    {
        // 직업별 팔레트 스왑 (a/A/h)
        public static readonly Dictionary<char, Color32>[] HeroPal =
        {
            new Dictionary<char, Color32> { { 'a', K.Hex(0xd8382c) }, { 'A', K.Hex(0x7c1c20) }, { 'h', K.Hex(0xffd23c) } },  // 전사
            new Dictionary<char, Color32> { { 'a', K.Hex(0x3c6ae0) }, { 'A', K.Hex(0x20388c) }, { 'h', K.Hex(0xf4f0e8) } },  // 발키리
            new Dictionary<char, Color32> { { 'a', K.Hex(0xffd23c) }, { 'A', K.Hex(0xb8861c) }, { 'h', K.Hex(0xa040c8) } },  // 마법사
        };

        public static void Register()
        {
            // M1: 전사 한 직업만. 나머지 직업은 M2 에서 같은 몸통 + 장식 오버레이로 추가.
            RegisterHero(0, "w");
            RegisterEnemies();
            RegisterItems();
        }

        // ───────── 영웅(전사) ─────────
        static void RegisterHero(int cls, string tag)
        {
            var pal = HeroPal[cls];
            string pre = "hero_" + tag + "_";

            PixelArt.Grid(pre + "down0", new[]
            {
                ".e..........e.",
                ".e..gggggg..e.",
                "..e.gGggGg.e..",
                "...gggggggg...",
                "...gssssssg...",
                "...gskssksg...",
                "....ssSSss....",
                "..aaaaaaaaaa..",
                ".saaaAaaAaaas.",
                ".saaaaaaaaaas.",
                "..AAAhhhhAAA..",
                "...bb....bb...",
                "...bb....bb...",
                "..BBB....BBB..",
            }, 16, remap: pal);
            PixelArt.Grid(pre + "down1", new[]
            {
                ".e..........e.",
                ".e..gggggg..e.",
                "..e.gGggGg.e..",
                "...gggggggg...",
                "...gssssssg...",
                "...gskssksg...",
                "....ssSSss....",
                "..aaaaaaaaaa..",
                ".saaaAaaAaaas.",
                ".saaaaaaaaaas.",
                "..AAAhhhhAAA..",
                "....bb..bb....",
                "...bb....bb...",
                "...BB....BB...",
            }, 16, remap: pal);

            PixelArt.Grid(pre + "up0", new[]
            {
                ".e..........e.",
                ".e..gggggg..e.",
                "..e.gGggGg.e..",
                "...gggggggg...",
                "...gGggggGg...",
                "...ggGggGgg...",
                "....gggggg....",
                "..aaaaaaaaaa..",
                ".saaAaaaaAaas.",
                ".saaaAaaAaaas.",
                "..AAAAAAAAAA..",
                "...bb....bb...",
                "...bb....bb...",
                "..BBB....BBB..",
            }, 16, remap: pal);
            PixelArt.Grid(pre + "up1", new[]
            {
                ".e..........e.",
                ".e..gggggg..e.",
                "..e.gGggGg.e..",
                "...gggggggg...",
                "...gGggggGg...",
                "...ggGggGgg...",
                "....gggggg....",
                "..aaaaaaaaaa..",
                ".saaAaaaaAaas.",
                ".saaaAaaAaaas.",
                "..AAAAAAAAAA..",
                "....bb..bb....",
                "...bb....bb...",
                "...BB....BB...",
            }, 16, remap: pal);

            PixelArt.Grid(pre + "side0", new[]
            {
                ".....e........",
                ".....e.gggg...",
                "......gggGgg..",
                ".....ggggggg..",
                ".....gsssssg..",
                ".....gssksss..",
                "......ssSSs...",
                "....aaaaaaa...",
                "...saaaAaaaas.",
                "...saaaaaaaa..",
                "....AAhhhAA...",
                ".....bbb.bb...",
                ".....bbb.bb...",
                "....BBB..BBB..",
            }, 16, remap: pal);
            PixelArt.Grid(pre + "side1", new[]
            {
                ".....e........",
                ".....e.gggg...",
                "......gggGgg..",
                ".....ggggggg..",
                ".....gsssssg..",
                ".....gssksss..",
                "......ssSSs...",
                "....aaaaaaa...",
                "...saaaAaaaas.",
                "...saaaaaaaa..",
                "....AAhhhAA...",
                "......bb.bb...",
                ".....bb...bb..",
                ".....BB...BB..",
            }, 16, remap: pal);
        }

        // ───────── 적 ─────────
        static void RegisterEnemies()
        {
            // 졸개(고블린): 초록 피부, 가죽 갑옷
            PixelArt.Grid("grunt0", new[]
            {
                "..............",
                "....nnnnnn....",
                "...nnnnnnnn...",
                "..nnwnnnnwnn..",
                "..nnknnnnknn..",
                "...nnnwwnnn...",
                "....nnNNnn....",
                "..bbbbbbbbbb..",
                ".nbbbBbbBbbbn.",
                ".nbbbbbbbbbbn.",
                "..BBBBBBBBBB..",
                "...bb....bb...",
                "...bb....bb...",
                "..BBB....BBB..",
            }, 16);
            PixelArt.Grid("grunt1", new[]
            {
                "..............",
                "....nnnnnn....",
                "...nnnnnnnn...",
                "..nnwnnnnwnn..",
                "..nnknnnnknn..",
                "...nnnwwnnn...",
                "....nnNNnn....",
                "..bbbbbbbbbb..",
                ".nbbbBbbBbbbn.",
                ".nbbbbbbbbbbn.",
                "..BBBBBBBBBB..",
                "....bb..bb....",
                "...bb....bb...",
                "...BB....BB...",
            }, 16);

            // 유령(돌진형): 하얀 몸, 물결 치맛자락
            PixelArt.Grid("ghost0", new[]
            {
                "....wwwwww....",
                "...wwwwwwww...",
                "..wwwwwwwwww..",
                "..wwkkwwkkww..",
                "..wwkkwwkkww..",
                "..wwwwwwwwww..",
                "..wwwwkkwwww..",
                "..wwwwwwwwww..",
                ".wwwwwwwwwwww.",
                ".wwwcwwwwcwww.",
                ".wwwwwwwwwwww.",
                ".ww.ww.ww.ww..",
                ".w..w..w..w...",
                "..............",
            }, 16);
            PixelArt.Grid("ghost1", new[]
            {
                "....wwwwww....",
                "...wwwwwwww...",
                "..wwwwwwwwww..",
                "..wwkkwwkkww..",
                "..wwkkwwkkww..",
                "..wwwwwwwwww..",
                "..wwwwkkwwww..",
                "..wwwwwwwwww..",
                ".wwwwwwwwwwww.",
                ".wwwcwwwwcwww.",
                ".wwwwwwwwwwww.",
                "..ww.ww.ww.ww.",
                "...w..w..w..w.",
                "..............",
            }, 16);

            // 악마(덩치형): 붉은 몸, 뿔, 노란 눈
            PixelArt.Grid("demon0", new[]
            {
                ".e..........e.",
                ".ee........ee.",
                "..rrrrrrrrrr..",
                ".rrrrrrrrrrrr.",
                ".rryyrrrryyrr.",
                ".rrykrrrrkyrr.",
                ".rrrrrrrrrrrr.",
                "..rrwrrrrwrr..",
                ".rrrrrrrrrrrr.",
                "rrRrrrrrrrrRrr",
                "rrRrrRrrRrrRrr",
                ".RRrrRrrRrrRR.",
                "..rrr....rrr..",
                ".BBB......BBB.",
            }, 16);
            PixelArt.Grid("demon1", new[]
            {
                ".e..........e.",
                ".ee........ee.",
                "..rrrrrrrrrr..",
                ".rrrrrrrrrrrr.",
                ".rryyrrrryyrr.",
                ".rrykrrrrkyrr.",
                ".rrrrrrrrrrrr.",
                "..rrwrrrrwrr..",
                ".rrrrrrrrrrrr.",
                "rrRrrrrrrrrRrr",
                "rrRrrRrrRrrRrr",
                ".RRrrRrrRrrRR.",
                "...rrr..rrr...",
                "..BBB....BBB..",
            }, 16);

            // 사신(보스): 후드 쓴 해골, 붉은 눈, 낫 (32x32 칸)
            string[] death =
            {
                "........pppppppp........",
                "......pppppppppppp......",
                ".....pppppppppppppp..gg.",
                "....ppppPPPPPPPPpppp.gGg",
                "....pppPPPPPPPPPPppp..bG",
                "...pppPPPrrPPrrPPPppp.bg",
                "...pppPPPrrPPrrPPPppp.b.",
                "...pppPPPPPPPPPPPPppp.b.",
                "....pppPPeeeeeePPppp..b.",
                ".....ppppPPPPPPpppp...b.",
                "....ppppppppppppppp...b.",
                "...ppppppPPPPPPppppp..b.",
                "..pppppppPPPPPPpppppp.b.",
                "..pppppppppPPppppppppeb.",
                ".eppppppppppppppppppppeb",
                ".eepppppppppppppppppppe.",
                "..epppppppppppppppppppp.",
                "..pppppPPPPPPPPPPpppppp.",
                "..ppppPPPPPPPPPPPPppppp.",
                "..ppppPPPPPPPPPPPPppppp.",
                "..pppppppPPPPPPppppppp..",
                "..pppppppppppppppppppp..",
                "...ppp.pppp.ppp.pppp....",
                "...pp...ppp..pp..ppp....",
                "...p.....pp...p...pp....",
                "..........p..........p..",
            };
            PixelArt.Grid("death0", death, 32);
            // 걷기 2프레임: 아랫단만 좌우로 흔들리게
            string[] death1 = (string[])death.Clone();
            death1[22] = "...pppp.ppp.pppp.pppp...";
            death1[23] = "....pp...ppp..pp...ppp..";
            death1[24] = ".....p....pp...p....pp..";
            death1[25] = "...........p..........p.";
            PixelArt.Grid("death1", death1, 32);
        }

        // ───────── 아이템/탄 ─────────
        static void RegisterItems()
        {
            PixelArt.Grid("coin0", new[]
            {
                "..yyyy..",
                ".yyyyYy.",
                "yyywyYYy",
                "yywyyYYy",
                "yyyyyYYy",
                "yyyyYYYy",
                ".yYYYYy.",
                "..yyyy..",
            }, 10, outline: true, flash: false);
            PixelArt.Grid("coin1", new[]
            {
                "...yy...",
                "..yyY...",
                "..ywY...",
                "..yyY...",
                "..yyY...",
                "..yyY...",
                "..yYY...",
                "...yy...",
            }, 10, outline: true, flash: false);
            PixelArt.Grid("fire0", new[]
            {
                "..oooo..",
                ".ooyyoo.",
                "ooyyyyoo",
                "oyywwyyo",
                "oyywwyyo",
                "ooyyyyoo",
                ".ooyyoo.",
                "..oooo..",
            }, 10, outline: true, flash: false);
            PixelArt.Grid("fire1", new[]
            {
                "..rooo..",
                ".roooyo.",
                "rooyyyoo",
                "oyyywyyo",
                "oyywwyyo",
                "ooyyyyro",
                ".oooyoo.",
                "..oorr..",
            }, 10, outline: true, flash: false);
        }
    }
}
