"""마을 가꾸기 (2026-11-05, 사용자 "후반 코인 쓸 곳 → 마을 가꾸기") — 정원 아래 마을 띠 + 마을 건물 10종 도트.
outdoor_px.wrap(village=True)가 정원 아래에 마을 띠(돌길 + 빈 공사터 10곳 + 나무)를 깔고,
건물은 따로 그림(Sprites/Furniture/v_{id}.png, 기준점 = 공사터 가운데 아래)으로 내보내 게임이 지은 것만 위에 그린다.
같은 도트 규칙: 빛 왼쪽 위, 오른쪽 면 어둡게, 외곽선은 진한 같은 계열(INK), 그림자는 바닥 색을 어둡게.
"""
import random
import outdoor_px as op
from outdoor_px import hx, mix

VILLAGE = 270            # 마을 띠 높이 (정원 아래)
VLOT_W, VLOT_H = 80, 34  # 공사터 크기
ORDER = ['notice_board', 'well', 'bakery', 'flower_shop', 'market', 'fountain', 'windmill', 'library', 'clock_tower', 'station']


def lot_positions(W, mx, top):
    """공사터 10곳 (가운데 아래, 장면 좌표) — 짓는 순서 = 카페에 가까운 줄부터, 길 안쪽부터."""
    li, lo, ri, ro = mx - 70, mx - 160, mx + 70, mx + 160
    r1, r2, r3 = top + 82, top + 170, top + 252
    return [(li, r1), (ri, r1), (lo, r1), (ro, r1), (li, r2), (ri, r2), (lo, r2), (ro, r2), (li, r3), (ri, r3)]


def street(cv, mx, y0, y1, rnd):
    """마을 돌길: 정원 흙길에서 이어지는 넓은 돌 포장 (줄마다 크기가 다른 돌)."""
    y = y0
    while y < y1:
        h = 8 + rnd.randrange(0, 4)
        x = mx - 25 + rnd.randrange(0, 5)
        while x < mx + 22:
            w = 10 + rnd.randrange(0, 8)
            if x + w > mx + 27: w = mx + 27 - x
            if w >= 6: op.stone(cv, x, y + rnd.randrange(0, 2), w, h - rnd.randrange(0, 2))
            x += w + 2
        y += h + 2


def empty_lot(cv, cx, by, rnd):
    """공사터: 고른 흙 + 말뚝·끈 + 빈 나무 팻말 (지으면 건물 그림이 덮음)."""
    x0, x1, y0, y1 = cx - VLOT_W // 2, cx + VLOT_W // 2, by - VLOT_H, by
    for y in range(y0, y1):
        for x in range(x0, x1):
            u = max(abs(x - cx) / (VLOT_W / 2), abs(y - (y0 + y1) / 2) / (VLOT_H / 2))
            if u > 1 or (u > 0.88 and op.bayer(x, y) < (u - 0.88) * 8): continue
            k = 2 if (y - y0) % 6 else 1
            if op.bayer(x // 2, y) > 0.8: k = 1
            cv.set(x, y, op.DIRT[k])
    for (sx, sy) in ((x0 + 2, y0 + 2), (x1 - 3, y0 + 2), (x0 + 2, y1 - 3), (x1 - 3, y1 - 3)):
        cv.d.rectangle([sx, sy - 6, sx + 1, sy], fill=op.TRUNK[1]); cv.set(sx, sy - 6, op.TRUNK[2])
    for x in range(x0 + 4, x1 - 3):
        if x % 3: cv.set(x, y0 - 3, hx('#E9E1CF')); cv.set(x, y1 - 8, hx('#E9E1CF'))
    sx = x0 + 12                                       # 빈 팻말
    cv.d.rectangle([sx, by - 22, sx + 1, by - 6], fill=op.TRUNK[0])
    cv.d.rectangle([sx - 6, by - 26, sx + 7, by - 17], fill=hx('#D9B27A'), outline=op.INK)
    cv.d.line([(sx - 4, by - 23), (sx + 4, by - 23)], fill=hx('#B58A55'))


# ---------------------------------------------------------------- 건물 부품

WALL_CREAM = [hx('#C9B596'), hx('#E2D1B1'), hx('#F1E6CE')]
WOOD = [hx('#7E5236'), hx('#A06D47'), hx('#C08E60')]
BRICK = [hx('#9A5A48'), hx('#B8705A'), hx('#CF8C74')]
GLASS = hx('#FFE9A8')


def shadow(cv, x0, x1, by, depth=5):
    cv.shadow_rect(x0 + 3, by - 2, x1 + depth, by + 3, 0.3)


def box(cv, x0, y0, x1, y1, pal, side=4):
    """벽: 앞면 + 오른쪽 어두운 띠 + 위 밝은 선 + 외곽선."""
    cv.d.rectangle([x0, y0, x1, y1], fill=pal[1], outline=op.INK)
    cv.d.rectangle([x1 - side, y0 + 1, x1 - 1, y1 - 1], fill=pal[0])
    cv.d.line([(x0 + 1, y0 + 1), (x1 - side - 1, y0 + 1)], fill=pal[2])


def gable(cv, x0, x1, y_base, h, pal):
    """박공 지붕: 삼각형 + 기와 줄 + 오른쪽 어둡게."""
    cx = (x0 + x1) / 2
    cv.d.polygon([(x0 - 4, y_base), (cx, y_base - h), (x1 + 4, y_base)], fill=pal[2], outline=op.INK)
    cv.d.polygon([(cx, y_base - h + 1), (x1 + 3, y_base - 1), (cx, y_base - 1)], fill=pal[1])
    for y in range(int(y_base - h + 6), int(y_base), 4):
        k = (y - (y_base - h)) / h
        cv.d.line([(cx - k * (cx - x0 + 3) + 1, y), (cx + k * (x1 - cx + 3) - 1, y)], fill=pal[0])
    cv.d.line([(x0 - 4, y_base), (x1 + 4, y_base)], fill=op.INK)


def window(cv, x, y, w=7, h=8, lit=True):
    cv.d.rectangle([x, y, x + w, y + h], fill=GLASS if lit else hx('#BFE3F0'), outline=op.INK)
    cv.d.line([(x + w // 2, y + 1), (x + w // 2, y + h - 1)], fill=hx('#B58A55'))
    cv.d.line([(x + 1, y + h // 2), (x + w - 1, y + h // 2)], fill=hx('#B58A55'))
    cv.set(x + 1, y + 1, hx('#FFFFFF'))


def door(cv, cx, by, w=9, h=14, col=None):
    col = col or WOOD[1]
    cv.d.rounded_rectangle([cx - w // 2, by - h, cx + w // 2, by], radius=3, fill=col, outline=op.INK)
    cv.set(cx + w // 2 - 2, by - h // 2, hx('#FFD45E'))


def awning(cv, x0, x1, y, c1, c2=None, h=6):
    c2 = c2 or hx('#F4EFE4')
    for x in range(x0, x1 + 1):
        c = c1 if ((x - x0) // 4) % 2 == 0 else c2
        for yy in range(y, y + h): cv.set(x, yy, c if yy < y + h - 1 else mix(c, op.INK, .2))
        if ((x - x0) // 4) % 2 == 0 and (x - x0) % 4 in (1, 2): cv.set(x, y + h, c)
    cv.d.line([(x0, y - 1), (x1, y - 1)], fill=op.INK)


def flowers_row(cv, x0, x1, by, rnd):
    for x in range(x0, x1, 3):
        cv.set(x, by - 1, op.LEAF[2]); cv.set(x + 1, by - 2, op.LEAF[3])
        cv.set(x, by - 3, rnd.choice(op.FLOWERS))


# ---------------------------------------------------------------- 건물 10종 (cv, 가운데 x, 아래 y, rnd)

def v_notice_board(cv, cx, by, rnd):
    shadow(cv, cx - 22, cx + 22, by)
    for x in (cx - 20, cx + 17): cv.d.rectangle([x, by - 34, x + 3, by], fill=WOOD[0], outline=op.INK)
    cv.d.rectangle([cx - 24, by - 36, cx + 24, by - 12], fill=WOOD[2], outline=op.INK)
    cv.d.rectangle([cx - 21, by - 33, cx + 21, by - 15], fill=hx('#E9DCC0'))
    for (x, y, w, h, c) in ((-18, -31, 10, 12, '#F4F1EA'), (-6, -32, 9, 9, '#F4A3B4'), (5, -30, 12, 11, '#BFE3F0'), (-4, -22, 8, 6, '#FFD45E')):
        cv.d.rectangle([cx + x, by + y, cx + x + w, by + y + h], fill=hx(c), outline=mix(hx(c), op.INK, .45))
        cv.set(cx + x + w // 2, by + y, hx('#C8584A'))
    cv.d.polygon([(cx - 28, by - 36), (cx, by - 46), (cx + 28, by - 36)], fill=op.ROOF[2], outline=op.INK)
    flowers_row(cv, cx - 30, cx - 22, by, rnd); flowers_row(cv, cx + 22, cx + 30, by, rnd)


def v_well(cv, cx, by, rnd):
    shadow(cv, cx - 18, cx + 18, by)
    cv.d.ellipse([cx - 18, by - 16, cx + 18, by], fill=op.ROCK[1], outline=hx('#5E584E'))
    for i in range(-16, 17, 6):
        cv.d.line([(cx + i, by - 14), (cx + i, by - 2)], fill=op.ROCK[0])
    cv.d.ellipse([cx - 14, by - 18, cx + 14, by - 10], fill=op.ROCK[2], outline=hx('#5E584E'))
    cv.d.ellipse([cx - 10, by - 16, cx + 10, by - 12], fill=op.WATER[0])
    for x in (cx - 16, cx + 13): cv.d.rectangle([x, by - 44, x + 3, by - 12], fill=WOOD[1], outline=op.INK)
    cv.d.polygon([(cx - 24, by - 42), (cx, by - 56), (cx + 24, by - 42)], fill=op.ROOF[2], outline=op.INK)
    cv.d.line([(cx - 14, by - 36), (cx + 14, by - 36)], fill=WOOD[0], width=2)
    cv.d.line([(cx + 2, by - 35), (cx + 2, by - 26)], fill=op.INK)
    cv.d.rectangle([cx - 1, by - 27, cx + 5, by - 21], fill=WOOD[2], outline=op.INK)


def v_bakery(cv, cx, by, rnd):
    x0, x1 = cx - 30, cx + 30
    shadow(cv, x0, x1, by, 7)
    box(cv, x0, by - 40, x1, by, WALL_CREAM)
    gable(cv, x0, x1, by - 40, 22, op.ROOF)
    cv.d.rectangle([x1 - 14, by - 62, x1 - 8, by - 48], fill=BRICK[1], outline=op.INK)        # 굴뚝
    cv.set(x1 - 11, by - 66, hx('#E9E6E0')); cv.set(x1 - 10, by - 69, hx('#E9E6E0')); cv.set(x1 - 12, by - 72, hx('#F4F1EA'))
    awning(cv, x0 + 2, x1 - 6, by - 30, hx('#D99A5B'))
    window(cv, x0 + 6, by - 22, 14, 10)
    door(cv, cx + 12, by)
    for i in range(3):                                                                      # 창가 빵
        cv.d.ellipse([x0 + 7 + i * 4, by - 16, x0 + 11 + i * 4, by - 13], fill=hx('#C98A4A'), outline=hx('#8A5A3B'))
    cv.d.ellipse([cx - 6, by - 50, cx + 6, by - 42], fill=hx('#F1E6CE'), outline=op.INK)       # 간판 = 빵
    cv.d.ellipse([cx - 4, by - 48, cx + 4, by - 44], fill=hx('#C98A4A'))


def v_flower_shop(cv, cx, by, rnd):
    x0, x1 = cx - 28, cx + 28
    shadow(cv, x0, x1, by, 7)
    box(cv, x0, by - 38, x1, by, [hx('#B6C2A4'), hx('#D3DCC2'), hx('#E8EEDC')])
    gable(cv, x0, x1, by - 38, 18, [hx('#5E7A63'), hx('#79977C'), hx('#94B395')])
    awning(cv, x0 + 2, x1 - 6, by - 30, hx('#E3AFB2'))
    window(cv, cx + 6, by - 22, 12, 9)
    door(cv, cx - 12, by)
    for i, x in enumerate(range(x0 - 4, x1 + 6, 8)):                                         # 앞 화분 줄
        cv.d.rectangle([x, by - 5, x + 6, by], fill=hx('#B8705A'), outline=op.INK)
        cv.d.ellipse([x - 1, by - 11, x + 7, by - 4], fill=op.LEAF[2], outline=op.LEAF[0])
        cv.set(x + 2, by - 9, op.FLOWERS[i % len(op.FLOWERS)]); cv.set(x + 4, by - 8, op.FLOWERS[(i + 2) % len(op.FLOWERS)])


def v_market(cv, cx, by, rnd):
    for k, (dx, col) in enumerate(((-20, hx('#C8584A')), (20, hx('#7FB8A8')))):
        sx = cx + dx
        shadow(cv, sx - 16, sx + 16, by)
        for x in (sx - 16, sx + 14): cv.d.rectangle([x, by - 36, x + 2, by], fill=WOOD[0])
        cv.d.rectangle([sx - 17, by - 14, sx + 17, by - 2], fill=WOOD[1], outline=op.INK)
        cv.d.line([(sx - 16, by - 13), (sx + 16, by - 13)], fill=WOOD[2])
        goods = ((hx('#D8584A'), hx('#E8913A'), hx('#9AB55A')), (hx('#E8CF7A'), hx('#B5A6CF'), hx('#E3AFB2')))[k]
        for i in range(6):
            x = sx - 14 + i * 5; c = goods[i % 3]
            cv.d.ellipse([x, by - 19, x + 4, by - 14], fill=c, outline=mix(c, op.INK, .4))
        awning(cv, sx - 19, sx + 19, by - 42, col, h=7)


def v_fountain(cv, cx, by, rnd):
    shadow(cv, cx - 30, cx + 30, by, 4)
    for y in range(by - 20, by + 1):                                                         # 광장 돌바닥
        for x in range(cx - 34, cx + 35):
            if ((x - cx) / 34) ** 2 + ((y - by + 10) / 11) ** 2 <= 1:
                cv.set(x, y, op.STONE[2] if (x // 5 + y // 4) % 2 else op.STONE[1])
    cv.d.ellipse([cx - 22, by - 18, cx + 22, by - 2], fill=op.ROCK[2], outline=hx('#5E584E'))
    cv.d.ellipse([cx - 18, by - 16, cx + 18, by - 5], fill=op.WATER[1])
    cv.d.line([(cx - 12, by - 12), (cx - 4, by - 12)], fill=op.WATER[3])
    cv.d.rectangle([cx - 3, by - 30, cx + 3, by - 10], fill=op.ROCK[2], outline=hx('#5E584E'))
    cv.d.ellipse([cx - 10, by - 34, cx + 10, by - 27], fill=op.ROCK[2], outline=hx('#5E584E'))
    for (a, b) in ((-8, -40), (-4, -44), (0, -46), (4, -44), (8, -40), (-10, -34), (10, -34)):   # 물줄기
        cv.set(cx + a, by + b, op.WATER[3]); cv.set(cx + a, by + b + 1, op.WATER[2])
    flowers_row(cv, cx - 34, cx - 24, by - 2, rnd); flowers_row(cv, cx + 24, cx + 34, by - 2, rnd)


def v_windmill(cv, cx, by, rnd):
    shadow(cv, cx - 18, cx + 18, by, 9)
    cv.d.polygon([(cx - 16, by), (cx - 11, by - 54), (cx + 11, by - 54), (cx + 16, by)], fill=WALL_CREAM[1], outline=op.INK)
    cv.d.polygon([(cx + 6, by - 53), (cx + 11, by - 53), (cx + 15, by - 1), (cx + 8, by - 1)], fill=WALL_CREAM[0])
    cv.d.polygon([(cx - 14, by - 54), (cx, by - 70), (cx + 14, by - 54)], fill=op.ROOF[2], outline=op.INK)
    door(cv, cx - 2, by, 9, 13)
    window(cv, cx - 4, by - 38, 6, 7)
    hub = (cx, by - 56)
    for (dx, dy) in ((1, -1), (1, 1), (-1, 1), (-1, -1)):                                   # 날개 4장 (X자)
        ex, ey = hub[0] + dx * 30, hub[1] + dy * 30
        cv.d.line([hub, (ex, ey)], fill=WOOD[0], width=2)
        for t in range(8, 30, 4):
            px, py = hub[0] + dx * t, hub[1] + dy * t
            cv.d.line([(px, py), (px + dy * 5, py - dx * 5)], fill=hx('#F4EFE4'))
    cv.d.ellipse([hub[0] - 3, hub[1] - 3, hub[0] + 3, hub[1] + 3], fill=WOOD[1], outline=op.INK)


def v_library(cv, cx, by, rnd):
    x0, x1 = cx - 32, cx + 32
    shadow(cv, x0, x1, by, 7)
    box(cv, x0, by - 44, x1, by, BRICK)
    for y in range(by - 40, by - 2, 5):                                                     # 벽돌 줄
        cv.d.line([(x0 + 1, y), (x1 - 5, y)], fill=BRICK[0])
    gable(cv, x0, x1, by - 44, 18, [hx('#4A5A6B'), hx('#5F7186'), hx('#7A8DA2')])
    for wx in (x0 + 6, x1 - 18):
        window(cv, wx, by - 34, 10, 13)
    cv.d.rectangle([cx - 8, by - 4, cx + 8, by], fill=op.STONE[2], outline=op.INK)            # 계단
    door(cv, cx, by - 3, 11, 18, hx('#5F7186'))
    cv.d.rectangle([cx - 9, by - 52, cx + 9, by - 46], fill=hx('#F1E6CE'), outline=op.INK)    # 책 간판
    cv.d.line([(cx, by - 51), (cx, by - 47)], fill=op.INK)


def v_clock_tower(cv, cx, by, rnd):
    shadow(cv, cx - 14, cx + 14, by, 10)
    box(cv, cx - 13, by - 76, cx + 13, by, WALL_CREAM)
    for y in range(by - 70, by, 12): cv.d.line([(cx - 12, y), (cx + 8, y)], fill=WALL_CREAM[0])
    cv.d.polygon([(cx - 17, by - 76), (cx, by - 98), (cx + 17, by - 76)], fill=[hx('#4A5A6B'), hx('#5F7186'), hx('#7A8DA2')][2], outline=op.INK)
    cv.d.ellipse([cx - 9, by - 70, cx + 9, by - 52], fill=hx('#F4F1EA'), outline=op.INK)    # 시계
    cv.d.line([(cx, by - 61), (cx, by - 67)], fill=op.INK); cv.d.line([(cx, by - 61), (cx + 4, by - 61)], fill=op.INK)
    for (a, b) in ((0, -8), (8, 0), (0, 8), (-8, 0)): cv.set(cx + a, by - 61 + b, hx('#8A5A3B'))
    window(cv, cx - 4, by - 42, 7, 9)
    door(cv, cx - 1, by, 10, 15)


def v_station(cv, cx, by, rnd):
    x0, x1 = cx - 36, cx + 36
    shadow(cv, x0, x1, by, 7)
    box(cv, x0, by - 34, x1, by, [hx('#A9B88F'), hx('#C7D3AD'), hx('#DFE7C9')])
    cv.d.polygon([(x0 - 6, by - 34), (x0 + 4, by - 48), (x1 - 4, by - 48), (x1 + 6, by - 34)], fill=op.ROOF[2], outline=op.INK)
    cv.d.polygon([(cx + 10, by - 47), (x1 - 4, by - 47), (x1 + 5, by - 35), (cx + 14, by - 35)], fill=op.ROOF[1])
    for wx in (x0 + 5, x0 + 19, x1 - 27, x1 - 13): window(cv, wx, by - 26, 8, 10)
    door(cv, cx, by, 12, 18, hx('#7E5236'))
    cv.d.rectangle([cx - 10, by - 44, cx + 10, by - 37], fill=hx('#F4F1EA'), outline=op.INK)  # 시계 간판
    cv.d.ellipse([cx - 3, by - 44, cx + 3, by - 38], fill=hx('#FFFFFF'), outline=op.INK)
    cv.d.rectangle([x0 - 8, by + 1, x1 + 8, by + 3], fill=op.ROCK[1])                        # 플랫폼 끝 레일
    cv.d.line([(x0 - 8, by + 4), (x1 + 8, by + 4)], fill=hx('#6A6070'))


DRAW = {'notice_board': v_notice_board, 'well': v_well, 'bakery': v_bakery, 'flower_shop': v_flower_shop, 'market': v_market,
        'fountain': v_fountain, 'windmill': v_windmill, 'library': v_library, 'clock_tower': v_clock_tower, 'station': v_station}


def yard(cv, cx, by):
    """지으면 공사터(흙·말뚝·팻말)를 덮는 마당: 연한 돌 포장 + 가장자리 풀."""
    x0, x1, y0, y1 = cx - VLOT_W // 2 - 1, cx + VLOT_W // 2 + 1, by - VLOT_H - 10, by + 1
    for y in range(y0, y1):
        for x in range(x0, x1):
            u = max(abs(x - cx) / ((x1 - x0) / 2), abs(y - (y0 + y1) / 2) / ((y1 - y0) / 2))
            if u > 1: continue
            if u > 0.9: c = op.GRASS[1] if op.bayer(x, y) > 0.4 else op.GRASS[0]
            else:
                c = op.STONE[3] if (x // 6 + (y // 5) % 2 * 3) % 2 else op.STONE[2]
                if (y - y0) % 5 == 0 or (x + (y // 5) * 3) % 6 == 0: c = op.STONE[1]
            cv.set(x, y, c)


def village_sprite(vid, seed=5):
    """건물 한 장: (그림, 기준점 x, 기준점 y(위에서부터)) — 기준점 = 공사터 가운데 아래. 마당이 공사터를 덮음."""
    cv = op.Canvas(110, 136, sprite=True); cx, by = 55, 124
    yard(cv, cx, by)
    DRAW[vid](cv, cx, by, random.Random(seed))
    return cv.im, cx, by
