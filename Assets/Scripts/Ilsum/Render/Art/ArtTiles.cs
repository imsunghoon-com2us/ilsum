using UnityEngine;

namespace Ilsum
{
    /// <summary>던전 타일(바닥/벽)과 장식. 16x16 타일을 절차적으로 그린다(시드 고정 → 항상 같은 모양).</summary>
    public static class ArtTiles
    {
        public const int Tile = 16;

        // 바닥: 차분한 남색 석재. 움직일 때 눈이 피로하지 않도록 대비를 낮춘다(줄눈도 기본색에 가깝게).
        static readonly Color32 FloorBase = K.Hex(0x262740), FloorAlt = K.Hex(0x2a2c46),
                                FloorMortar = K.Hex(0x202136), FloorCrack = K.Hex(0x1b1c2e);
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

        // 큰 판석 한 장 = 타일 한 칸. 줄눈은 오른쪽/아래 가장자리 1px 뿐이라 스크롤해도 줄무늬가 어지럽지 않다.
        // variant 0: 민무늬, 1: 아주 약한 얼룩 몇 점, 2: 짧은 금.
        static Color32[] MakeFloor(int variant)
        {
            var px = new Color32[Tile * Tile];
            for (int y = 0; y < Tile; y++)
                for (int x = 0; x < Tile; x++)
                {
                    bool mortar = (x == Tile - 1) || (y == Tile - 1);
                    px[y * Tile + x] = mortar ? FloorMortar : FloorBase;
                }
            if (variant == 1)
            {
                // 드문 얼룩(밝은 점 4개)
                for (int i = 0; i < 4; i++)
                {
                    int x = 2 + Hash(i, 1, 11) % 11, y = 2 + Hash(i, 2, 11) % 11;
                    px[y * Tile + x] = FloorAlt;
                }
            }
            else if (variant == 2)
            {
                int[,] crack = { { 4, 5 }, { 5, 6 }, { 6, 6 }, { 7, 7 }, { 8, 8 }, { 9, 8 } };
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
