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
RED, RED_D, DOT = (206, 66, 62), (160, 46, 46), (250, 240, 236)
BLUE, BLUE_D, SHADE_BLK, CREAM = (124, 172, 214), (92, 136, 182), (52, 46, 56), (236, 222, 196)
lowsat = lambda c: max(c[:3]) - min(c[:3]) < 34 and sum(c[:3]) > 330          # 회색으로 바랜 색(배경과 섞인 소품)
greenpale = lambda c: c[1] > c[0] + 4 and sum(c[:3]) > 450                      # 연한 민트(배경과 섞인 밝은 털)
TOUCH = {
    ('cat_a', 'back'): [('fill', (96, 158, 92), [(x, 28) for x in range(12, 30)]), ('fill', (70, 124, 70), [(x, 29) for x in range(12, 30)])],   # 초록 목걸이 (목 = 27줄)
    ('dog_a', 'back'): [('fill', RED, [(x, 25) for x in range(13, 33)]), ('fill', RED_D, [(x, 26) for x in range(13, 33)]),                     # 빨간 스카프 + 매듭
                        ('fill', DOT, [(x, 25) for x in range(15, 33, 4)]), ('fill', RED, [(x, y) for x in range(20, 25) for y in (23, 24)])],
    ('dog_b', 'back'): [('fill', SHADE_BLK, [(x, y) for x in range(13, 35) for y in (1, 2)]),                                                  # 선글라스 + 파란 머리띠·귀마개
                        ('recolor', BLUE, (12, 3, 36, 6), lowsat), ('recolor', BLUE, (5, 17, 13, 23), lowsat), ('recolor', BLUE, (34, 17, 43, 23), lowsat)],
    ('penguin_a', 'back'): [('fill', (214, 74, 64), [(x, y) for x in (8, 9, 23, 24, 38, 39) for y in range(34, 40)])],   # 튜브 빨간 줄
    ('bear_a', 'back'): [('recolor', (218, 157, 82), (11, 7, 35, 21), lambda c: True)],    # Gemini가 뒷모습에 흐릿한 얼굴 → 털색으로
    ('bear_c', 'back'): [('recolor', (234, 192, 143), (11, 11, 36, 22), lambda c: True)],   # 뒷모습에 얼굴 전체 → 털색으로
    ('penguin_c', 'back'): [('recolor', (246, 242, 234), (11, 12, 36, 24), lambda c: sum(c[:3]) < 600)],   # Gemini가 뒷모습에 얼굴을 그림 → 눈·부리·볼 지움
    ('owl_a', 'back'): [('recolor', (154, 103, 54), (13, 8, 35, 22), lambda c: True)],   # 뒷모습에 흐릿한 눈·부리 → 털색으로
    # 고슴도치: 뒷모습 오른쪽에 비친 얼굴 가장자리 → 가시 색, 동글 모자 흰 윗면이 연한 초록이라 번짐 지우기에 회색으로 → 다시 흰색 + 남색 챙
    ('hedgehog_a', 'back'): [('recolor', (147, 71, 48), (36, 9, 46, 42), lambda c: sum(c[:3]) > 420),
                             ('fill', (232, 120, 150), [(33, 8), (35, 8), (34, 7), (34, 9)]), ('fill', (250, 214, 96), [(34, 8)])],   # 머리 꽃
    ('hedgehog_b', 'back'): [('recolor', (181, 124, 72), (35, 15, 46, 43), lambda c: sum(c[:3]) > 480)],
    ('hedgehog_c', 'back'): [('recolor', (159, 128, 107), (36, 10, 46, 44), lambda c: sum(c[:3]) > 420),
                             ('recolor', (236, 238, 244), (13, 1, 30, 5), lambda c: max(c[:3]) - min(c[:3]) < 20 and sum(c[:3]) > 300),
                             ('recolor', (46, 58, 98), (13, 4, 31, 9), lambda c: sum(c[:3]) < 200)],
    ('hedgehog_c', 'side'): [('recolor', (236, 238, 244), (8, 1, 24, 6), lambda c: max(c[:3]) - min(c[:3]) < 20 and sum(c[:3]) > 300),
                             ('recolor', (46, 58, 98), (8, 4, 23, 8), lambda c: sum(c[:3]) < 200)],
    ('squirrel_b', 'side'): [('recolor', (244, 236, 220), (11, 11, 16, 17), lambda c: True),        # 동그란 안경: 흰 알 + 진한 테 (줄이며 테·알이 털에 묻힘)
                             ('fill', (92, 62, 40), [(x, y) for x in range(10, 18) for y in (10, 18)] + [(x, y) for y in range(11, 18) for x in (10, 17)] + [(x, 14) for x in range(4, 10)]),
                             ('fill', (52, 34, 26), [(12, 13), (13, 13), (12, 14), (13, 14), (12, 15), (13, 15)])],
    ('dog_b', 'side'): [('recolor', BLUE, (17, 16, 31, 25), lowsat), ('recolor', CREAM, (1, 12, 12, 24), lowsat)],
}

# Gemini가 옆모습을 오른쪽을 보게 그린 종류 → 좌우 뒤집어 왼쪽을 보게 (게임은 왼쪽이 기준, 오른쪽은 화면에서 뒤집음)
SIDE_FLIP = {'owl_a', 'owl_b', 'owl_c', 'hedgehog_a', 'hedgehog_b', 'hedgehog_c'}


def apply_touch(p, w, h, items):
    for it in items:
        if it[0] == 'fill':
            for x, y in it[2]:
                if 0 <= x < w and 0 <= y < h and p[x, y][3] > 0: p[x, y] = it[1] + (255,)
        else:
            _, col, (x0, y0, x1, y1), cond = it
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1):
                    if 0 <= x < w and 0 <= y < h and p[x, y][3] > 0 and cond(p[x, y]): p[x, y] = col + (255,)


def greenish(c):
    r, g, b = c[:3]
    return g > r + 6 and g > b + 4 and (0.3 * r + 0.59 * g + 0.11 * b) > 150


def clean(im):
    p = im.load(); w, h = im.size
    for _ in range(5):
        fix = []
        for y in range(h):
            for x in range(w):
                if p[x, y][3] == 0 or not greenish(p[x, y]): continue
                nb = [p[x + a, y + b][:3] for a in (-1, 0, 1) for b in (-1, 0, 1)
                      if (a or b) and 0 <= x + a < w and 0 <= y + b < h and p[x + a, y + b][3] > 0 and not greenish(p[x + a, y + b])]
                if nb: fix.append((x, y, Counter(nb).most_common(1)[0][0]))
        for x, y, c in fix: p[x, y] = c + (255,)
    # 밝은 가장자리에 외곽선: 줄이면서 얇은 선이 흰 털에 묻힌 곳 (바깥과 맞닿은 아주 밝은 점 → 같은 계열 진한 색)
    edge = [(x, y) for y in range(h) for x in range(w) if p[x, y][3] > 0 and sum(p[x, y][:3]) > 600
            and any(not (0 <= x + a < w and 0 <= y + b < h) or p[x + a, y + b][3] == 0 for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for x, y in edge:
        c = p[x, y][:3]; p[x, y] = tuple(int(c[i] + ((150, 128, 116)[i] - c[i]) * 0.75) for i in range(3)) + (255,)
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
    apply_touch(im.load(), im.width, im.height, TOUCH.get((gid, view), []))
    return im


if __name__ == '__main__':
    sheet, view, ids = sys.argv[1], sys.argv[2], sys.argv[3].split(',')
    assert view in ('back', 'side')
    os.makedirs(DRAFTS, exist_ok=True)
    tmp = tempfile.mkdtemp()
    subprocess.run([sys.executable, 'tools/design/sheet_to_px.py', sheet, tmp, ','.join(ids)], check=True)
    for gid in ids:
        im = clean(Image.open(os.path.join(tmp, f'guest_{gid}_sit.png')).convert('RGBA'))
        if view == 'side' and gid in SIDE_FLIP: im = im.transpose(Image.FLIP_LEFT_RIGHT)
        im = touch(im, gid, view)
        im.save(os.path.join(DRAFTS, f'guest_{gid}_{view}.png'))
        ss.shade(im).save(os.path.join(GAME, f'{gid}_{view}.png'))
    print('imported', view, ids)
