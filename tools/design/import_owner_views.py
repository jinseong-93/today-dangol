"""Gemini에서 받은 사장님(카피바라) 걷는 앞·뒤·옆모습 → 게임 그림 (2026-11-05).
- 받은 시트: docs/design/gem_refs/owner_front_back.png (왼쪽 앞모습, 오른쪽 뒷모습), owner_side_walk.png (왼쪽을 보고 걷는 3장 → 첫 장)
  (owner_back_sit.png = 앉은 뒷모습 3장, 지금은 안 씀)
- sheet_to_px로 48×58(지금 앉은 그림 owner_base와 같은 크기, 키 56px) · 색 32개(14개면 빨간 스카프·초록 앞치마 끈이 갈색에 묻힘)
- 초록 번짐 지우기는 하지 않음(앞치마가 연한 초록이라 같이 지워짐) → 안쪽 구멍만 메움
- 손보정: 뒷모습 스카프·매듭(줄이며 진한 팥색) → 스카프 빨강, 앞치마 끈(올리브) → 앞치마 초록
- 명암(shade_sprites) → Assets/Resources/Sprites/Owner/owner_{front,back,side}.png, 원본 docs/design/drafts/owner/owner_{...}.png
사용: python3 tools/design/import_owner_views.py
"""
import os, subprocess, sys, tempfile
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import shade_sprites as ss

REF = 'docs/design/gem_refs'
DRAFT = 'docs/design/drafts/owner'
GAME = 'Assets/Resources/Sprites/Owner'
WARM_WHITE = (247, 242, 232, 255)
TOUCH = {
    # (원래 색, 바꿀 색, 영역 x0,y0,x1,y1) — 같은 색이 발·손 그림자에도 쓰여서 영역을 제한
    'back': [((121, 48, 40), (206, 72, 62), (8, 16, 40, 25)), ((107, 107, 64), (118, 168, 98), (12, 24, 37, 44))],
}


def fill_holes(im):
    p = im.load(); w, h = im.size
    outside, st = set(), [(x, y) for x in range(w) for y in (0, h - 1)] + [(x, y) for y in range(h) for x in (0, w - 1)]
    while st:
        x, y = st.pop()
        if (x, y) in outside or not (0 <= x < w and 0 <= y < h) or p[x, y][3] > 0: continue
        outside.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for y in range(h):
        for x in range(w):
            if p[x, y][3] == 0 and (x, y) not in outside: p[x, y] = WARM_WHITE
    return im


def convert(sheet, names, tmp):
    env = dict(os.environ, PX_FIT='56', PX_CANVAS='48x58')
    subprocess.run([sys.executable, 'tools/design/sheet_to_px.py', sheet, tmp, ','.join(names), '4000', '32'], check=True, env=env)


if __name__ == '__main__':
    tmp = tempfile.mkdtemp()
    convert(f'{REF}/owner_front_back.png', ['front', 'back'], tmp)
    convert(f'{REF}/owner_side_walk.png', ['side', 'side2', 'side3'], tmp)
    for v in ('front', 'back', 'side'):
        im = fill_holes(Image.open(os.path.join(tmp, f'guest_{v}_sit.png')).convert('RGBA'))
        p = im.load()
        for src, dst, (x0, y0, x1, y1) in TOUCH.get(v, []):
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1):
                    if p[x, y][3] and p[x, y][:3] == src: p[x, y] = dst + (255,)
        im.save(os.path.join(DRAFT, f'owner_{v}.png'))
        ss.shade(im).save(os.path.join(GAME, f'owner_{v}.png'))
    print('owner views ok')
