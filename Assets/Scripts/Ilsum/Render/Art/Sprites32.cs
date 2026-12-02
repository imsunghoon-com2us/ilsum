using System;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 32px 손도트 스프라이트 제작 보조.
    /// 정면/후면은 반폭(16열)만 찍어 좌우 미러하고, 옆모습은 16열 본체를 32열 셀 중앙에 놓는다.
    /// 걷기는 FF 식 4박자(서기 → 왼발 → 서기 → 오른발): 프레임 0=서기, 1=왼발 들기, 2=오른발 들기(1의 좌우 반전).
    /// 모든 행 길이를 검사해 어긋나면 경고한다(수작업 오타 방지).
    /// </summary>
    public static class Sprites32
    {
        public const int Cell = 32, Half = 16;

        /// <summary>반폭(16열) 행들을 거울상으로 이어 붙여 32열로 만든다.</summary>
        public static string[] Mirror(string[] half, string name)
        {
            var o = new string[half.Length];
            for (int i = 0; i < half.Length; i++)
            {
                string h = Fix(half[i], Half, name, i);
                var r = h.ToCharArray(); Array.Reverse(r);
                o[i] = h + new string(r);
            }
            return o;
        }

        /// <summary>반폭(8열) 행들을 거울상으로 이어 16열로 만든다 (16x24 캐릭터용). 비대칭은 Over 로 덧그린다.</summary>
        public static string[] Mirror8(string[] half, string name)
        {
            var o = new string[half.Length];
            for (int i = 0; i < half.Length; i++)
            {
                string h = Fix(half[i], 8, name, i);
                var r = h.ToCharArray(); Array.Reverse(r);
                o[i] = h + new string(r);
            }
            return o;
        }

        /// <summary>
        /// 열 범위 [x0, x1] 의 글자를 map 으로 치환한다. 거울상으로 만든 대칭 스프라이트에 좌상단 광원을 입힐 때 쓴다
        /// (예: 오른쪽 가장자리는 한 톤 어둡게, 왼쪽 가장자리는 한 톤 밝게). 외곽선 'k' 와 map 에 없는 글자는 그대로 둔다.
        /// </summary>
        public static string[] Remap(string[] rows, int x0, int x1, System.Collections.Generic.Dictionary<char, char> map)
        {
            var o = (string[])rows.Clone();
            for (int y = 0; y < o.Length; y++)
            {
                var r = o[y].ToCharArray();
                for (int x = x0; x <= x1 && x < r.Length; x++)
                {
                    char to;
                    if (map.TryGetValue(r[x], out to)) r[x] = to;
                }
                o[y] = new string(r);
            }
            return o;
        }

        /// <summary>16열 행들을 좌우 반전한다.</summary>
        public static string[] Flip16(string[] rows, string name)
        {
            var o = new string[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var r = Fix(rows[i], 16, name, i).ToCharArray(); Array.Reverse(r);
                o[i] = new string(r);
            }
            return o;
        }

        /// <summary>32열 행들을 좌우 반전한다.</summary>
        public static string[] Flip(string[] full, string name)
        {
            var o = new string[full.Length];
            for (int i = 0; i < full.Length; i++)
            {
                var r = Fix(full[i], Cell, name, i).ToCharArray(); Array.Reverse(r);
                o[i] = new string(r);
            }
            return o;
        }

        /// <summary>16열 본체를 32열 중앙(좌우 8칸 여백)에 놓는다 (옆모습용).</summary>
        public static string[] Center16(string[] rows, string name)
        {
            var o = new string[rows.Length];
            for (int i = 0; i < rows.Length; i++) o[i] = "........" + Fix(rows[i], Half, name, i) + "........";
            return o;
        }

        /// <summary>
        /// rows[y] 의 x 위치부터 s 를 덮어쓴다 (소품/비대칭 디테일용). s 의 '_' 는 "바꾸지 않음".
        /// </summary>
        public static string[] Over(string[] rows, int y, int x, string s)
        {
            var o = (string[])rows.Clone();
            var r = o[y].ToCharArray();
            for (int i = 0; i < s.Length && x + i < r.Length; i++) if (s[i] != '_') r[x + i] = s[i];
            o[y] = new string(r);
            return o;
        }

        public static string[] Stack(params string[][] parts)
        {
            int n = 0; foreach (var p in parts) n += p.Length;
            var o = new string[n]; int k = 0;
            foreach (var p in parts) foreach (var r in p) o[k++] = r;
            return o;
        }

        /// <summary>행 길이를 want 로 맞춘다. 다르면 경고하고 오른쪽을 '.' 로 채우거나 자른다.</summary>
        public static string Fix(string row, int want, string name, int index)
        {
            if (row.Length == want) return row;
            Debug.LogWarning("[Ilsum] 손도트 행 길이 오류 " + name + " 행" + index + ": " + row.Length + " != " + want + "  \"" + row + "\"");
            return row.Length > want ? row.Substring(0, want) : row.PadRight(want, '.');
        }
    }
}
