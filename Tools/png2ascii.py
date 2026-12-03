#!/usr/bin/env python3
"""16x24 스프라이트 PNG 를 ArtHeroes 형식의 C# 문자열 배열로 변환한다.
사용: png2ascii.py <프레임 폴더> <접두어> [출력.cs]
  프레임 파일명: <접두어>_<이름>_16x24.png (이름: down0..2, up0..2, side0..2)
팔레트에 없는 색이 있으면 오류로 종료한다(색 오타 방지)."""
import sys
from PIL import Image

PAL = {'k':0x1c1228,'s':0xf8c8a0,'S':0xd08c6c,'e':0x3a78e8,'E':0x1c1c48,'w':0xffffff,
       'H':0xb8642c,'h':0xf8aa3c,'d':0x703a1c,'R':0xd83a34,'r':0xff7a58,'D':0x8a1c2c,
       'g':0xffd830,'G':0xc09420,'m':0xe0e4f0,'M':0xa0a8c8,'N':0x646c98,'b':0x9a6a40,'B':0x60402c,
       # 발키리(파란 날개 투구/금발)
       'A':0x3a62c8,'a':0x7ab0ff,'Q':0x1e2c78,'Y':0xf0d070,'y':0xfff2b0,'O':0xb88838,'v':0x14906a,
       # 마법사(보라 로브/은발/청록 발광 눈)
       'P':0x7a3ac8,'p':0xb078f0,'U':0x3a1c78,'c':0x60e8ff,'C':0x2090b0}
REV = {((v >> 16) & 255, (v >> 8) & 255, v & 255): c for c, v in PAL.items()}
NAMES = ['down0','down1','down2','up0','up1','up2','side0','side1','side2']

def convert(path):
    im = Image.open(path).convert('RGBA')
    assert im.size == (16, 24), (path, im.size)
    rows = []
    for y in range(24):
        r = ''
        for x in range(16):
            p = im.getpixel((x, y))
            if p[3] == 0: r += '.'
            else:
                key = p[:3]
                if key not in REV: sys.exit('팔레트에 없는 색 %s @ %s (%d,%d)' % (key, path, x, y))
                r += REV[key]
        rows.append(r)
    return rows

if __name__ == '__main__':
    folder, prefix = sys.argv[1], sys.argv[2]
    out = ''
    for n in NAMES:
        rows = convert('%s/%s_%s_16x24.png' % (folder, prefix, n))
        out += '        static readonly string[] W_%s =\n        {\n' % n + ''.join('            "%s",\n' % r for r in rows) + '        };\n'
    if len(sys.argv) > 3: open(sys.argv[3], 'w').write(out)
    else: print(out)
