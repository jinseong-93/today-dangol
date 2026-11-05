"""Gemini에서 받은 손님 뒷모습·옆모습 시트 → 게임 그림 (2026-11-05).
1) sheet_to_px.py로 캐릭터별 48px 도트 (배경 초록 자동 제거)
2) 초록 번짐 지우기: 배경 초록과 섞인 연한 초록 점(밝고 초록이 도드라진 색)을 둘레 색으로 — 목걸이 같은 진한 초록은 그대로
3) 안쪽 구멍 메우기(fill_holes와 같은 규칙) → 원본: docs/design/drafts/guests_views/guest_{id}_{view}.png
4) 손보정(TOUCH): 줄이면서 묻힌 얇은 소품(목걸이 띠 등)을 다시 그림
5) shade_sprites와 같은 명암 → Assets/Resources/Sprites/Guests/{id}_{view}.png (뒷모습은 자동 생성본을 바꿈)
사용: python3 tools/design/import_gem_views.py <시트.png> <back|side> <id1,id2,id3>
"""
import os, subprocess, sys, tempfile
from collections import Counter
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import shade_sprites as ss

DRAFTS = 'docs/design/drafts/guests_views'
GAME = 'Assets/Resources/Sprites/Guests'
WARM_WHITE = (247, 242, 232, 255)

# 손보정: (id, 방향) → [(색, [(x, y), ...])] — 48px 그림 좌표. 비교 시트를 보고 채움
TOUCH = {
    ('cat_a', 'back'): [((96, 158, 92), [(x, 28) for x in range(12, 30)]), ((70, 124, 70), [(x, 29) for x in range(12, 30)])],   # 초록 목걸이 (목 = 27줄)
}


def greenish(c):
    r, g, b = c[:3]
    return g > r + 6 and g > b + 4 and (0.3 * r + 0.59 * g + 0.11 * b) > 150


def clean(im):
    p = im.load(); w, h = im.size
    for _ in range(2):
        fix = []
        for y in range(h):
            for x in range(w):
                if p[x, y][3] == 0 or not greenish(p[x, y]): continue
                nb = [p[x + a, y + b][:3] for a in (-1, 0, 1) for b in (-1, 0, 1)
                      if (a or b) and 0 <= x + a < w and 0 <= y + b < h and p[x + a, y + b][3] > 0 and not greenish(p[x + a, y + b])]
                if nb: fix.append((x, y, Counter(nb).most_common(1)[0][0]))
        for x, y, c in fix: p[x, y] = c + (255,)
    # 안쪽 구멍 메우기
    outside, st = set(), [(x, y) for x in range(w) for y in (0, h - 1)] + [(x, y) for y in range(h) for x in (0, w - 1)]
    while st:
        x, y = st.pop()
        if (x, y) in outside or not (0 <= x < w and 0 <= y < h) or p[x, y][3] > 0: continue
        outside.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for y in range(h):
        for x in range(w):
            if p[x, y][3] == 0 and (x, y) not in outside: p[x, y] = WARM_WHITE
    return im


def touch(im, gid, view):
    p = im.load()
    for col, pts in TOUCH.get((gid, view), []):
        for x, y in pts:
            if p[x, y][3] > 0: p[x, y] = col + (255,)
    return im


if __name__ == '__main__':
    sheet, view, ids = sys.argv[1], sys.argv[2], sys.argv[3].split(',')
    assert view in ('back', 'side')
    os.makedirs(DRAFTS, exist_ok=True)
    tmp = tempfile.mkdtemp()
    subprocess.run([sys.executable, 'tools/design/sheet_to_px.py', sheet, tmp, ','.join(ids)], check=True)
    for gid in ids:
        im = clean(Image.open(os.path.join(tmp, f'guest_{gid}_sit.png')).convert('RGBA'))
        im = touch(im, gid, view)
        im.save(os.path.join(DRAFTS, f'guest_{gid}_{view}.png'))
        ss.shade(im).save(os.path.join(GAME, f'{gid}_{view}.png'))
    print('imported', view, ids)
