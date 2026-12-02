using UnityEngine;

namespace Ilsum
{
    /// <summary>던전 타일(바닥/벽)과 장식. 16x16 타일을 절차적으로 그린다(시드 고정 → 항상 같은 모양).</summary>
    public static class ArtTiles
    {
        public const int Tile = 16;

        // 바닥: 차가운 남색 석재
        static readonly Color32 FloorBase = K.Hex(0x2b2c40), FloorAlt = K.Hex(0x32344c), FloorHi = K.Hex(0x3c3f5c),
                                FloorMortar = K.Hex(0x1a1b2b), FloorCrack = K.Hex(0x141524);
        // 벽: 따뜻한 갈색 벽돌 (바닥과 대비)
        static readonly Color32 WallBase = K.Hex(0x7a5f58), WallAlt = K.Hex(0x6b524c), WallHi = K.Hex(0xa08478),
                                WallShade = K.Hex(0x3f2f2e), WallMortar = K.Hex(0x2a1f22);

        static int Hash(int x, int y, int v)
        {
            unchecked { return ((x * 73856093) ^ (y * 19349663) ^ (v * 83492791)) & 0x7fffffff; }
        }

        public static void Register()
        {
            for (int v = 0; v < 3; v++) PixelArt.Pixels("floor" + v, MakeFloor(v), Tile, Tile);
            PixelArt.Pixels("wall", MakeWall(), Tile, Tile);

            // 횃불(2프레임)과 해골 장식
            PixelArt.Grid("torch0", new[]
            {
                "...oo...",
                "..oyyo..",
                "..oyyo..",
                "...oo...",
                "...bb...",
                "...bb...",
                "...GG...",
            }, 8, outline: true, flash: false);
            PixelArt.Grid("torch1", new[]
            {
                "..o.o...",
                "..oyyo..",
                ".oyyyo..",
                "..oyo...",
                "...bb...",
                "...bb...",
                "...GG...",
            }, 8, outline: true, flash: false);
            PixelArt.Grid("skull", new[]
            {
                "..eeee..",
                ".eeeeee.",
                ".ekeekeE",
                ".eeeeee.",
                "..eEEe..",
                "..e.e.e.",
            }, 8, outline: false, flash: false);
        }

        // 러닝본드(엇갈린) 판석 바닥. variant 2 는 금이 간 타일.
        static Color32[] MakeFloor(int variant)
        {
            var px = new Color32[Tile * Tile];
            for (int y = 0; y < Tile; y++)
                for (int x = 0; x < Tile; x++)
                {
                    bool odd = (y / 8) % 2 == 1;
                    int bx = (x + (odd ? 4 : 0)) % 8;
                    bool mortar = (y % 8 == 0) || bx == 0;
                    Color32 c;
                    if (mortar) c = FloorMortar;
                    else if (y % 8 == 1) c = FloorHi;                          // 벽돌 윗면 하이라이트
                    else c = (Hash(x, y, variant) % 9 == 0) ? FloorAlt : FloorBase;
                    px[y * Tile + x] = c;
                }
            if (variant == 2)
            {
                // 대각선 금
                int[,] crack = { { 3, 3 }, { 4, 4 }, { 5, 4 }, { 6, 5 }, { 7, 6 }, { 7, 7 }, { 8, 8 }, { 9, 9 }, { 10, 9 }, { 11, 10 } };
                for (int i = 0; i < crack.GetLength(0); i++) px[crack[i, 1] * Tile + crack[i, 0]] = FloorCrack;
            }
            return px;
        }

        // 위쪽 하이라이트/아래쪽 그림자가 있는 벽돌 → 입체감
        static Color32[] MakeWall()
        {
            var px = new Color32[Tile * Tile];
            for (int y = 0; y < Tile; y++)
                for (int x = 0; x < Tile; x++)
                {
                    int row = y / 5;                                  // 벽돌 높이 5px
                    int bx = (x + (row % 2 == 1 ? 4 : 0)) % 8;
                    bool mortar = (y % 5 == 4) || bx == 7;
                    Color32 c;
                    if (mortar) c = WallMortar;
                    else if (y % 5 == 0) c = WallHi;
                    else if (y % 5 == 3) c = WallShade;
                    else c = (Hash(x, y, 7) % 6 == 0) ? WallAlt : WallBase;
                    px[y * Tile + x] = c;
                }
            return px;
        }
    }
}
