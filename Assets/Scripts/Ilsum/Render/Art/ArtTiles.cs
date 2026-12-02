using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 던전 타일(바닥/벽)과 장식. 24x24 타일을 절차적으로 그린다(시드 고정 → 항상 같은 모양).
    /// 바닥은 움직일 때 눈이 피로하지 않도록 모든 변형이 기본색과 명도 차가 아주 작다(저대비·저주파).
    /// 디테일은 벽/횃불/캐릭터에 집중한다.
    /// </summary>
    public static class ArtTiles
    {
        public const int Tile = K.TilePx;     // 24
        public const int FloorVariants = 6;

        // 바닥: 차분한 남색 석재
        static readonly Color32 FloorBase = K.Hex(0x262740), FloorMortar = K.Hex(0x212236),
                                FloorLite = K.Hex(0x282944), FloorDark = K.Hex(0x242539), FloorCrack = K.Hex(0x1c1d30);
        // 벽: 따뜻한 갈색 벽돌 (바닥과 대비)
        static readonly Color32 WallBase = K.Hex(0x7a5f58), WallAlt = K.Hex(0x6d544e), WallAlt2 = K.Hex(0x85695f),
                                WallHi = K.Hex(0xa08478), WallShade = K.Hex(0x4a3636), WallMortar = K.Hex(0x2a1f22);

        static int Hash(int x, int y, int v)
        {
            unchecked { return ((x * 73856093) ^ (y * 19349663) ^ (v * 83492791)) & 0x7fffffff; }
        }

        public static void Register()
        {
            for (int v = 0; v < FloorVariants; v++) PixelArt.Pixels("floor" + v, MakeFloor(v), Tile, Tile);
            PixelArt.Pixels("wall", MakeWallFace(), Tile, Tile);
            PixelArt.Pixels("wallcap", MakeWallCap(), Tile, Tile);

            // 횃불 3프레임 (8x7 ASCII 를 3배로 → 24x21)
            PixelArt.Grid("torch0", new[]
            {
                "...oo...", "..oyyo..", "..oyyo..", "...oo...", "...bb...", "...bb...", "...GG...",
            }, 24, outline: true, flash: false, scale: 3);
            PixelArt.Grid("torch1", new[]
            {
                "..o.o...", "..oyyo..", ".oyyyo..", "..oyo...", "...bb...", "...bb...", "...GG...",
            }, 24, outline: true, flash: false, scale: 3);
            PixelArt.Grid("torch2", new[]
            {
                "...o.o..", "..oyyo..", "..oyyyo.", "...oyo..", "...bb...", "...bb...", "...GG...",
            }, 24, outline: true, flash: false, scale: 3);
            PixelArt.Grid("skull", new[]
            {
                "..eeee..", ".eeeeee.", ".ekeekeE", ".eeeeee.", "..eEEe..", "..e.e.e.",
            }, 16, outline: false, flash: false, scale: 2);
        }

        // ───────── 바닥 ─────────
        // 큰 판석 한 장 = 한 칸. 줄눈은 오른쪽/아래 1px. 4x4 블록 단위로 명도를 아주 조금 달리해 얼룩진 석재 질감을 만든다.
        // 0: 민무늬, 1: 얼룩, 2: 금, 3: 이끼, 4: 웅덩이, 5: 잔해
        static Color32[] MakeFloor(int variant)
        {
            var px = new Color32[Tile * Tile];
            for (int y = 0; y < Tile; y++)
                for (int x = 0; x < Tile; x++)
                {
                    bool mortar = x == Tile - 1 || y == Tile - 1;
                    if (mortar) { px[y * Tile + x] = FloorMortar; continue; }
                    int h = Hash(x / 4, y / 4, 3) % 5;                  // 4x4 블록 저주파 변화
                    px[y * Tile + x] = h == 0 ? FloorLite : h == 1 ? FloorDark : FloorBase;
                }

            switch (variant)
            {
                case 1:   // 약한 얼룩 점
                    for (int i = 0; i < 5; i++)
                    {
                        int x = 2 + Hash(i, 1, 11) % 19, y = 2 + Hash(i, 2, 11) % 19;
                        px[y * Tile + x] = (i & 1) == 0 ? FloorLite : FloorDark;
                    }
                    break;
                case 2:   // 짧은 금
                    {
                        int[,] c = { { 5, 7 }, { 6, 8 }, { 7, 8 }, { 8, 9 }, { 9, 10 }, { 10, 10 }, { 11, 11 }, { 12, 12 }, { 13, 12 }, { 14, 13 } };
                        for (int i = 0; i < c.GetLength(0); i++) px[c[i, 1] * Tile + c[i, 0]] = FloorCrack;
                        px[9 * Tile + 8] = FloorCrack; px[12 * Tile + 11] = FloorCrack;
                        break;
                    }
                case 3:   // 이끼: 초록빛을 약하게 섞은 얼룩 2군데
                    {
                        Color32 moss = K.Hex(0x2a3d3a), moss2 = K.Hex(0x2f4440);
                        Blob(px, 7, 8, 4, 3, moss); Blob(px, 8, 8, 2, 1, moss2);
                        Blob(px, 16, 15, 3, 2, moss);
                        break;
                    }
                case 4:   // 웅덩이: 살짝 푸른 타원 + 윗가장자리 밝은 선
                    {
                        Color32 water = K.Hex(0x2a3452), rim = K.Hex(0x34406a);
                        Blob(px, 12, 13, 7, 4, water);
                        for (int x = 7; x <= 16; x++) if (px[10 * Tile + x].Equals(water)) px[10 * Tile + x] = rim;
                        break;
                    }
                case 5:   // 잔해: 작은 돌 3개 (그림자 1px)
                    {
                        Color32 stone = K.Hex(0x383a52), shade = K.Hex(0x1c1d30);
                        int[,] s = { { 6, 7 }, { 15, 11 }, { 9, 16 } };
                        for (int i = 0; i < 3; i++)
                        {
                            int sx = s[i, 0], sy = s[i, 1];
                            px[(sy + 2) * Tile + sx] = shade; px[(sy + 2) * Tile + sx + 1] = shade; px[(sy + 2) * Tile + sx + 2] = shade;
                            for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 3; dx++) px[(sy + dy) * Tile + sx + dx] = stone;
                        }
                        break;
                    }
            }
            return px;
        }

        static void Blob(Color32[] px, int cx, int cy, int rx, int ry, Color32 c)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    if (x < 0 || y < 0 || x >= Tile - 1 || y >= Tile - 1) continue;
                    float dx = (float)(x - cx) / rx, dy = (float)(y - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) px[y * Tile + x] = c;
                }
        }

        // ───────── 벽 ─────────
        // 벽 정면: 벽돌(12x6) 러닝본드. 위쪽 하이라이트/아래쪽 그림자로 입체감.
        static Color32[] MakeWallFace()
        {
            var px = new Color32[Tile * Tile];
            for (int y = 0; y < Tile; y++)
                for (int x = 0; x < Tile; x++)
                {
                    int row = y / 6;
                    int bx = (x + (row % 2 == 1 ? 6 : 0)) % 12;
                    int brick = (x + (row % 2 == 1 ? 6 : 0)) / 12;
                    bool mortar = (y % 6 == 5) || bx == 11;
                    Color32 c;
                    if (mortar) c = WallMortar;
                    else if (y % 6 == 0) c = WallHi;
                    else if (y % 6 == 4) c = WallShade;
                    else
                    {
                        int h = Hash(brick, row, 5) % 4;
                        c = h == 0 ? WallAlt : h == 1 ? WallAlt2 : WallBase;
                        if (Hash(x, y, 9) % 11 == 0) c = WallAlt;
                    }
                    px[y * Tile + x] = c;
                }
            return px;
        }

        // 벽 윗면(아래쪽 벽에서 보이는 단면): 큰 석판 + 모서리 하이라이트
        static Color32[] MakeWallCap()
        {
            var px = new Color32[Tile * Tile];
            for (int y = 0; y < Tile; y++)
                for (int x = 0; x < Tile; x++)
                {
                    Color32 c = (Hash(x / 3, y / 3, 6) % 4 == 0) ? WallAlt2 : WallBase;
                    if (y == 0 || x == 0) c = WallHi;
                    if (y == Tile - 1 || x == Tile - 1) c = WallShade;
                    if (y == Tile - 2) c = WallAlt;
                    px[y * Tile + x] = c;
                }
            return px;
        }
    }
}
