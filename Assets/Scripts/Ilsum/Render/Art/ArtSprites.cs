using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// ASCII 그리드로 정의한 스프라이트. 영웅/고블린은 SpritePainter(ArtHeroes/ArtEnemies)로 옮겼고,
    /// 여기에는 (1) 소품(보물/화염구)과 (2) M2b 에서 교체될 임시 적 아트(유령/악마/사신, 16px ASCII 를 3배로 키움)가 남아 있다.
    /// </summary>
    public static class ArtSprites
    {
        public static void Register()
        {
            RegisterTempEnemies();
            RegisterItems();
        }

        static void RegisterTempEnemies()
        {
            // 유령(돌진형)
            PixelArt.Grid("ghost0", new[]
            {
                "....wwwwww....", "...wwwwwwww...", "..wwwwwwwwww..", "..wwkkwwkkww..", "..wwkkwwkkww..", "..wwwwwwwwww..", "..wwwwkkwwww..",
                "..wwwwwwwwww..", ".wwwwwwwwwwww.", ".wwwcwwwwcwww.", ".wwwwwwwwwwww.", ".ww.ww.ww.ww..", ".w..w..w..w...", "..............",
            }, 32, scale: 2);
            PixelArt.Grid("ghost2", new[]
            {
                "....wwwwww....", "...wwwwwwww...", "..wwwwwwwwww..", "..wwkkwwkkww..", "..wwkkwwkkww..", "..wwwwwwwwww..", "..wwwwkkwwww..",
                "..wwwwwwwwww..", ".wwwwwwwwwwww.", ".wwwcwwwwcwww.", ".wwwwwwwwwwww.", ".ww.ww.ww.ww..", ".w..w..w..w...", "..............",
            }, 32, scale: 2);
            PixelArt.Grid("ghost1", new[]
            {
                "....wwwwww....", "...wwwwwwww...", "..wwwwwwwwww..", "..wwkkwwkkww..", "..wwkkwwkkww..", "..wwwwwwwwww..", "..wwwwkkwwww..",
                "..wwwwwwwwww..", ".wwwwwwwwwwww.", ".wwwcwwwwcwww.", ".wwwwwwwwwwww.", "..ww.ww.ww.ww.", "...w..w..w..w.", "..............",
            }, 32, scale: 2);

            // 악마(덩치형)
            PixelArt.Grid("demon0", new[]
            {
                ".e..........e.", ".ee........ee.", "..rrrrrrrrrr..", ".rrrrrrrrrrrr.", ".rryyrrrryyrr.", ".rrykrrrrkyrr.", ".rrrrrrrrrrrr.",
                "..rrwrrrrwrr..", ".rrrrrrrrrrrr.", "rrRrrrrrrrrRrr", "rrRrrRrrRrrRrr", ".RRrrRrrRrrRR.", "..rrr....rrr..", ".BBB......BBB.",
            }, 32, scale: 2);
            PixelArt.Grid("demon2", new[]
            {
                ".e..........e.", ".ee........ee.", "..rrrrrrrrrr..", ".rrrrrrrrrrrr.", ".rryyrrrryyrr.", ".rrykrrrrkyrr.", ".rrrrrrrrrrrr.",
                "..rrwrrrrwrr..", ".rrrrrrrrrrrr.", "rrRrrrrrrrrRrr", "rrRrrRrrRrrRrr", ".RRrrRrrRrrRR.", "..rrr....rrr..", ".BBB......BBB.",
            }, 32, scale: 2);
            PixelArt.Grid("demon1", new[]
            {
                ".e..........e.", ".ee........ee.", "..rrrrrrrrrr..", ".rrrrrrrrrrrr.", ".rryyrrrryyrr.", ".rrykrrrrkyrr.", ".rrrrrrrrrrrr.",
                "..rrwrrrrwrr..", ".rrrrrrrrrrrr.", "rrRrrrrrrrrRrr", "rrRrrRrrRrrRrr", ".RRrrRrrRrrRR.", "...rrr..rrr...", "..BBB....BBB..",
            }, 32, scale: 2);

            // 사신(보스)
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
            PixelArt.Grid("death0", death, 64, scale: 2);
            PixelArt.Grid("death2", death, 64, scale: 2);
            string[] death1 = (string[])death.Clone();
            death1[22] = "...pppp.ppp.pppp.pppp...";
            death1[23] = "....pp...ppp..pp...ppp..";
            death1[24] = ".....p....pp...p....pp..";
            death1[25] = "...........p..........p.";
            PixelArt.Grid("death1", death1, 64, scale: 2);
        }

        static void RegisterItems()
        {
            PixelArt.Grid("coin0", new[]
            {
                "..yyyy..", ".yyyyYy.", "yyywyYYy", "yywyyYYy", "yyyyyYYy", "yyyyYYYy", ".yYYYYy.", "..yyyy..",
            }, 10, outline: true, flash: false);
            PixelArt.Grid("coin1", new[]
            {
                "...yy...", "..yyY...", "..ywY...", "..yyY...", "..yyY...", "..yyY...", "..yYY...", "...yy...",
            }, 10, outline: true, flash: false);
            PixelArt.Grid("fire0", new[]
            {
                "..oooo..", ".ooyyoo.", "ooyyyyoo", "oyywwyyo", "oyywwyyo", "ooyyyyoo", ".ooyyoo.", "..oooo..",
            }, 10, outline: true, flash: false);
            PixelArt.Grid("fire1", new[]
            {
                "..rooo..", ".roooyo.", "rooyyyoo", "oyyywyyo", "oyywwyyo", "ooyyyyro", ".oooyoo.", "..oorr..",
            }, 10, outline: true, flash: false);
        }
    }
}
