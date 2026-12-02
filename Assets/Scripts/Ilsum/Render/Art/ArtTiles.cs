using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 던전 타일(16x16 손도트). FF 동굴/던전처럼 푸른 회보라 석재 바닥 + 따뜻한 갈색 벽돌 벽.
    /// 바닥은 움직일 때 눈이 피로하지 않도록 모든 변형이 기본색과 명도 차가 아주 작다(저대비·저주파).
    /// </summary>
    public static class ArtTiles
    {
        public const int Tile = K.TilePx;     // 16
        public const int FloorVariants = 6;

        // 바닥 팔레트: a 기본, b 밝음(왼쪽/위 가장자리), c 그림자(오른쪽/아래), m 줄눈, x 금, g 이끼, w 물, r 물가, s 돌
        static readonly Dictionary<char, Color32> FloorPal = new Dictionary<char, Color32>
        {
            { 'a', K.Hex(0x2a2c48) }, { 'b', K.Hex(0x2d2f4c) }, { 'c', K.Hex(0x272941) }, { 'm', K.Hex(0x24263d) },
            { 'x', K.Hex(0x1b1c2f) }, { 'g', K.Hex(0x2d4340) }, { 'w', K.Hex(0x2c3858) }, { 'r', K.Hex(0x364270) }, { 's', K.Hex(0x383a58) },
        };

        // 벽 팔레트: h 윗면 하이라이트, a 벽돌, d 벽돌 변형, c 그림자, m 줄눈
        static readonly Dictionary<char, Color32> WallPal = new Dictionary<char, Color32>
        {
            { 'h', K.Hex(0xa08478) }, { 'a', K.Hex(0x7a5f58) }, { 'd', K.Hex(0x6d544e) }, { 'c', K.Hex(0x4a3636) }, { 'm', K.Hex(0x2a1f22) },
        };

        static readonly Dictionary<char, Color32> TorchPal = new Dictionary<char, Color32>
        {
            { 'k', K.Hex(0x1a0f26) }, { 'o', K.Hex(0xf08a30) }, { 'y', K.Hex(0xffd23c) }, { 'w', K.Hex(0xfff4b8) },
            { 'b', K.Hex(0x8a5a38) }, { 'M', K.Hex(0x9098b8) }, { 'N', K.Hex(0x586088) },
        };

        public static void Register()
        {
            for (int v = 0; v < FloorVariants; v++) PixelArt.Grid("floor" + v, MakeFloor(v), Tile, false, false, FloorPal);
            PixelArt.Grid("wall", WallFace(), Tile, false, false, WallPal);
            PixelArt.Grid("wallcap", WallCap(), Tile, false, false, WallPal);

            // 횃불 3프레임 (8x13): 불꽃 모양만 달라지는 손도트
            PixelArt.Grid("torch0", Torch(new[] { "...oo...", "..oyyo..", ".oyyyyo.", ".oywwyo.", "..oyyo..", "...oo..." }), 16, true, false, TorchPal);
            PixelArt.Grid("torch1", Torch(new[] { "..o.o...", "..oyyo..", ".oyyyyo.", ".oywyyo.", "..oyyo..", "...oo..." }), 16, true, false, TorchPal);
            PixelArt.Grid("torch2", Torch(new[] { "...o.o..", "..oyyo..", ".oyyyyo.", ".oyywyo.", "..oyyo..", "...oo..." }), 16, true, false, TorchPal);

            PixelArt.Grid("skull", new[]
            {
                "..eeee..", ".eeeeee.", ".ekeekeE", ".eeeeee.", "..eEEe..", "..e.e.e.",
            }, 8, false, false);
        }

        // 횃불 = 불꽃(6행) + 막대/받침(6행)
        static string[] Torch(string[] flame)
        {
            var o = new string[flame.Length + 7];
            for (int i = 0; i < flame.Length; i++) o[i] = flame[i];
            string[] stand = { "...bb...", "...bb...", "...bb...", "..NMMN..", "..NMMN..", "...NN...", "...NN..." };
            for (int i = 0; i < stand.Length; i++) o[flame.Length + i] = stand[i];
            return o;
        }

        // ───────── 바닥 ─────────
        // 큰 판석 한 칸: 왼쪽/위 가장자리 밝게, 오른쪽/아래 어둡게, 줄눈은 오른쪽/아래 1px.
        // 0 민무늬, 1 얼룩, 2 금, 3 이끼, 4 웅덩이, 5 잔해 — 디테일은 손으로 찍은 몇 점뿐.
        static string[] MakeFloor(int variant)
        {
            var rows = new string[Tile];
            for (int y = 0; y < Tile; y++)
            {
                if (y == 0) rows[y] = "bbbbbbbbbbbbbbbm";
                else if (y < 14) rows[y] = "baaaaaaaaaaaaaam";
                else if (y == 14) rows[y] = "caaaaaaaaaaaaacm";
                else rows[y] = "mmmmmmmmmmmmmmmm";
            }
            switch (variant)
            {
                case 1:   // 얼룩 점
                    rows = Sprites32.Over(rows, 4, 4, "b"); rows = Sprites32.Over(rows, 9, 11, "b"); rows = Sprites32.Over(rows, 12, 7, "b");
                    rows = Sprites32.Over(rows, 3, 9, "c"); rows = Sprites32.Over(rows, 10, 3, "c");
                    break;
                case 2:   // 짧은 금
                    rows = Sprites32.Over(rows, 4, 4, "x"); rows = Sprites32.Over(rows, 5, 5, "xx"); rows = Sprites32.Over(rows, 6, 7, "x");
                    rows = Sprites32.Over(rows, 7, 8, "xx"); rows = Sprites32.Over(rows, 8, 10, "x"); rows = Sprites32.Over(rows, 9, 11, "x");
                    break;
                case 3:   // 이끼
                    rows = Sprites32.Over(rows, 5, 5, "gg"); rows = Sprites32.Over(rows, 6, 4, "gggg"); rows = Sprites32.Over(rows, 7, 5, "ggg");
                    rows = Sprites32.Over(rows, 11, 10, "ggg"); rows = Sprites32.Over(rows, 12, 11, "gg");
                    break;
                case 4:   // 웅덩이 (윗가장자리 한 줄 밝게)
                    rows = Sprites32.Over(rows, 6, 5, "rrrrrr"); rows = Sprites32.Over(rows, 7, 4, "wwwwwwww");
                    rows = Sprites32.Over(rows, 8, 3, "wwwwwwwwww"); rows = Sprites32.Over(rows, 9, 4, "wwwwwwww"); rows = Sprites32.Over(rows, 10, 5, "wwwwww");
                    break;
                case 5:   // 잔해: 작은 돌 3개 (아래 1px 그림자)
                    rows = Sprites32.Over(rows, 4, 3, "sss"); rows = Sprites32.Over(rows, 5, 3, "sss"); rows = Sprites32.Over(rows, 6, 3, "ccc");
                    rows = Sprites32.Over(rows, 8, 10, "ss"); rows = Sprites32.Over(rows, 9, 10, "ss"); rows = Sprites32.Over(rows, 10, 10, "cc");
                    rows = Sprites32.Over(rows, 11, 5, "sss"); rows = Sprites32.Over(rows, 12, 5, "ccc");
                    break;
            }
            return rows;
        }

        // ───────── 벽 ─────────
        // 정면: 벽돌 4단. 각 단 = 하이라이트(h) / 벽돌(a) / 그림자(c) / 줄눈(m). 단마다 세로 줄눈 위치를 엇갈리게.
        static string[] WallFace()
        {
            string[] A = { "hhhhhhhmhhhhhhhm", "aaaaaaamaaaaaaam", "cccccccmcccccccm", "mmmmmmmmmmmmmmmm" };
            string[] B = { "hhhmhhhhhhhmhhhh", "aaamaaaaaaamaaaa", "cccmcccccccmcccc", "mmmmmmmmmmmmmmmm" };
            var rows = Sprites32.Stack(A, B, A, B);
            rows = Sprites32.Over(rows, 1, 2, "dd"); rows = Sprites32.Over(rows, 5, 8, "ddd"); rows = Sprites32.Over(rows, 9, 10, "dd"); rows = Sprites32.Over(rows, 13, 5, "dd");
            return rows;
        }

        // 윗면(아래쪽 벽): 큰 석판 + 모서리
        static string[] WallCap()
        {
            var rows = new string[Tile];
            for (int y = 0; y < Tile; y++)
            {
                if (y == 0) rows[y] = "hhhhhhhhhhhhhhhh";
                else if (y < 14) rows[y] = "haaaaaaaaaaaaaac";
                else if (y == 14) rows[y] = "cccccccccccccccc";
                else rows[y] = "mmmmmmmmmmmmmmmm";
            }
            rows = Sprites32.Over(rows, 4, 3, "dd"); rows = Sprites32.Over(rows, 9, 9, "ddd"); rows = Sprites32.Over(rows, 11, 4, "dd");
            return rows;
        }
    }
}
