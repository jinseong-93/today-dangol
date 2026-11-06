"""마을 가꾸기 (2026-11-05, 사용자 "후반 코인 쓸 곳 → 마을 가꾸기") — 정원 아래 마을 띠 + 마을 건물 10종 도트.
2026-11-06 다시 그림 (사용자 "마을 퀄리티가 너무 떨어진다"): 정면 그림·회색 마당·큰 돌길·바둑판 → 카페와 같은 3/4 탑다운
(위에서 본 기와 지붕 + 짧은 앞벽 + 오른쪽 아래 그림자) + 건물마다 소품(통·화분·벤치·자루) + 정원과 같은 흙길·골목.

- 배경(outdoor_px.wrap(village=True)): 정원 흙길이 이어지는 큰길 + 줄마다 가로 골목 + 가장자리 나무·덤불·가로등. 공사터는 굽지 않음.
- 건물: Sprites/Furniture/v_{id}.png (기준점 = 자리 가운데 아래 = 골목 바로 위). 게임은 지은 건물만 그림.
- 공사터: v_lot.png — 다음에 지을 자리 하나만 보여 줌(빈 자리 10곳이 늘 보이면 휑하고 반복돼 보였음).
같은 도트 규칙: 빛 왼쪽 위, 오른쪽 면·처마 밑 어둡게(디더링), 외곽선은 진한 같은 계열(INK), 그림자는 바닥 색을 어둡게.
"""
import math, random
import outdoor_px as op
from outdoor_px import hx, mix, bayer

VILLAGE = 280            # 마을 띠 높이 (정원 아래)
ORDER = ['notice_board', 'well', 'bakery', 'flower_shop', 'market', 'fountain', 'windmill', 'library', 'clock_tower', 'station']
ROW_Y = (84, 172, 258)   # 줄마다 건물 기준선 (마을 띠 위에서부터). 골목은 그 아래 LANE_DY
LANE_DY, LANE_HALF = 9, 6


def lot_positions(W, mx, top):
    """건물 자리 10곳 (가운데 아래, 장면 좌표) — 짓는 순서 = 카페에 가까운 줄부터, 큰길 안쪽부터. 줄마다 살짝 엇갈림."""
    li, lo, ri, ro = mx - 74, mx - 162, mx + 74, mx + 162
    r1, r2, r3 = (top + y for y in ROW_Y)
    return [(li, r1), (ri + 2, r1), (lo + 4, r1 - 2), (ro - 2, r1 - 2), (li - 2, r2), (ri, r2),
            (lo + 2, r2 - 2), (ro - 4, r2 - 1), (li, r3), (ri + 2, r3)]


# ---------------------------------------------------------------- 배경: 큰길·골목

def lane(cv, y, x0, x1, half, rnd):
    """가로 골목: 살짝 굽은 흙길, 위아래 가장자리는 풀과 디더링, 아래 가장자리는 그림자 쪽, 양끝은 둥글게 사라짐."""
    yo = lambda x: y + 2.2 * math.sin(x / 31.0 + y * 0.1) + 1.2 * math.sin(x / 11.0)
    for x in range(x0 - 10, x1 + 11):
        fade = max(0.0, (x0 - x) / 10, (x - x1) / 10)
        c = yo(x)
        for yy in range(int(c - half - 2), int(c + half + 3)):
            u = abs(yy - c) / half + fade
            if u > 1.1: continue
            if u > 0.84 and bayer(x, yy) < (u - 0.84) * 4: continue
            k = 1 if bayer(x // 2, yy // 2) > 0.3 else 2
            if u > 0.76: k = 0 if yy > c else 3
            cv.set(x, yy, op.DIRT[k])
    for _ in range((x1 - x0) // 8):
        x = rnd.randrange(x0, x1); yy = int(yo(x)) + rnd.randrange(-half + 2, half - 1)
        cv.set(x, yy, op.DIRT[0]); cv.set(x + 1, yy, op.DIRT[2])
    return yo


def fence(cv, x0, x1, by):
    """낮은 울타리: 말뚝 6px마다 + 가로대 두 줄 + 오른쪽 아래 그림자."""
    cv.shadow_rect(x0 + 2, by, x1 + 3, by + 2, 0.28)
    for yy in (by - 7, by - 3):
        cv.d.line([(x0, yy), (x1, yy)], fill=WOOD[2]); cv.d.line([(x0, yy + 1), (x1, yy + 1)], fill=WOOD[0])
    for x in range(x0, x1 + 1, 6):
        cv.d.rectangle([x, by - 10, x + 2, by], fill=WOOD[3], outline=INK)
        cv.set(x + 1, by - 11, INK)


def ground(cv, W, mx, top, H, rnd):
    """마을 땅: 큰길(정원 흙길과 같은 모양) + 골목 3줄. 반환 = 나무·덤불(Tree/Bush) 목록과 가로등 등 소품 목록."""
    op.dirt_path(cv, lambda y: mx + 3 * math.sin((y - top) / 40.0), top - 6, H, 21, rnd)
    later = []
    for k, ry in enumerate(ROW_Y):
        yo = lane(cv, top + ry + LANE_DY, 26, W - 26, LANE_HALF, rnd)
        fy = int(yo(mx) + LANE_HALF + 12)                                    # 골목 앞쪽 울타리 + 꽃 (건물 사이 빈 땅을 채움)
        if k < 2:
            for (a, b) in ((mx - 196, mx - 128), (mx - 100, mx - 40), (mx + 40, mx + 100), (mx + 128, mx + 196)):
                later.append((fy, (lambda a=a, b=b, fy=fy: (fence(cv, a, b, fy), flowers(cv, a + 2, b - 2, fy + 4, rnd)))))
    objs = [op.Tree(8, top + 128, 0.95, rnd, True), op.Tree(W - 6, top + 40, 0.9, rnd, True), op.Tree(W - 10, top + 214, 0.95, rnd, True),
            op.Tree(12, top + 226, 0.9, rnd, True), op.Tree(mx - 190, H + 8, 1.05, rnd, True), op.Tree(mx + 196, H + 12, 1.1, rnd, True)]
    objs += [op.Bush(mx - 34, top + 60, 6, rnd), op.Bush(mx + 36, top + 146, 6, rnd), op.Bush(mx - 36, top + 236, 6, rnd),
             op.Bush(20, top + 50, 7, rnd), op.Bush(W - 22, top + 120, 7, rnd), op.Bush(W // 2 + 118, top + 32, 6, rnd)]
    extras = [(top + 96, lambda: op.lamp(cv, mx - 30, top + 96)), (top + 183, lambda: op.lamp(cv, mx + 30, top + 183)),
              (top + 270, lambda: op.lamp(cv, mx - 30, top + 270))] + later
    return objs, extras


# ---------------------------------------------------------------- 건물 부품 (3/4 탑다운)

ROOF_RED = op.ROOF
ROOF_GREEN = [hx('#3F5A47'), hx('#55745B'), hx('#6C8C70'), hx('#8DAA8C')]
ROOF_SLATE = [hx('#3E4A5A'), hx('#52617A'), hx('#687A94'), hx('#8C9DB4')]
ROOF_BROWN = [hx('#5A4030'), hx('#7A563E'), hx('#94704F'), hx('#B48E68')]
ROOF_TEAL = [hx('#3A5E60'), hx('#4C787A'), hx('#639193'), hx('#86B0AE')]
PLASTER = [hx('#CDBB9C'), hx('#E6D7B8'), hx('#F4EBD6')]
SAGE = [hx('#A9B38F'), hx('#C5CDAD'), hx('#DCE2C8')]
BRICK = [hx('#8E5244'), hx('#AE6A55'), hx('#C88A72')]
STONEW = [hx('#9C9483'), hx('#B9B19E'), hx('#D4CDBB')]
WOOD = [hx('#6E4A31'), hx('#91653F'), hx('#B08455'), hx('#CDA676')]
GLASS = [hx('#8FB4C2'), hx('#B9D6DC'), hx('#E4F0EE')]
WARM = hx('#FFE3A0')
INK = op.INK


def cast_shadow(cv, x0, x1, y_top, by, dx=6):
    """건물 그림자: 오른쪽 면 옆 + 바닥 앞 (오른쪽 아래로)."""
    for y in range(y_top + 4, by + 3):
        for x in range(x1 + 1, x1 + dx + 1):
            if bayer(x, y) > (x - x1) / (dx + 2) * 0.6: cv.darken(x, y, 0.3)
    for y in range(by + 1, by + 4):
        for x in range(x0 + 3, x1 + dx):
            cv.darken(x, y, 0.3 if y < by + 3 else 0.18)


def tile_roof(cv, x0, y0, x1, y1, pal, ridge=True, tile_w=6, row_h=5):
    """위에서 본 기와 지붕(앞쪽 경사면): 엇갈린 기와 줄, 위쪽(빛) 밝게·오른쪽 끝 어둡게, 용마루와 처마."""
    nrows = max(1, (y1 - y0 + 1) // row_h)
    for y in range(y0, y1 + 1):
        row = (y - y0) // row_h
        within = (y - y0) % row_h
        shade = min(1.0, row / max(1, nrows - 1)) * 0.45                # 아래 줄일수록 살짝 어둡게 (줄 단위, 점 무늬 없음)
        body = mix(pal[2], pal[1], shade); hi = mix(pal[3], pal[2], shade)
        for x in range(x0, x1 + 1):
            off = (row % 2) * (tile_w // 2)
            t = (x - x0 + off) % tile_w
            if within == row_h - 1: c = pal[0] if t in (0, tile_w - 1) else pal[1]      # 기와 아래 끝: 둥근 물결
            elif t == 0 and within >= 1: c = pal[1]                                     # 기와 사이 틈
            elif within == 0 and 1 <= t <= tile_w - 3: c = hi                           # 기와 윗면 빛
            else: c = body
            if x > x1 - 4: c = mix(c, pal[0], 0.45)                                     # 오른쪽 끝 그늘
            if x < x0 + 2 and within < row_h - 1: c = mix(c, pal[3], 0.5)
            cv.set(x, y, c)
    if ridge:
        cv.d.line([(x0, y0), (x1, y0)], fill=pal[3]); cv.d.line([(x0, y0 + 1), (x1, y0 + 1)], fill=pal[1])
    cv.d.line([(x0, y1 + 1), (x1, y1 + 1)], fill=pal[0])
    cv.d.rectangle([x0 - 1, y0 - 1, x1 + 1, y1 + 2], outline=INK)


def wall(cv, x0, y0, x1, y1, pal, tex='plaster'):
    """앞벽: 결(판자·벽돌·회벽·돌), 오른쪽 3px 어둡게, 처마 밑 그림자(디더링), 아래 땅 닿는 줄."""
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            c = pal[1]
            if tex == 'plank' and (y - y0) % 4 == 3: c = pal[0]
            elif tex == 'brick':
                r = (y - y0) // 4; off = (r % 2) * 4
                if (y - y0) % 4 == 3 or (x - x0 + off) % 8 == 0: c = pal[0]
            elif tex == 'stone':
                r = (y - y0) // 6; off = (r * 5) % 11
                if (y - y0) % 6 == 5 or (x - x0 + off) % 11 == 0: c = pal[0]
                elif (x + y) % 7 == 0: c = pal[2]
            elif tex == 'plaster' and bayer(x, y) > 0.93: c = pal[0]
            if x == x0 + 1 and tex != 'brick': c = pal[2]
            if x >= x1 - 3: c = mix(c, pal[0], 0.55)
            if y - y0 < 4 and bayer(x, y) < (4 - (y - y0)) / 5: c = mix(c, (60, 44, 40), 0.35)   # 처마 밑
            if y >= y1 - 1: c = mix(c, pal[0], 0.4)
            cv.set(x, y, c)
    cv.d.rectangle([x0 - 1, y0, x1 + 1, y1 + 1], outline=INK)


def window(cv, x, y, w=8, h=8, lit=True, box=None, rnd=None):
    """창: 나무 틀 + 십자 창살 + 유리(밤엔 따뜻한 빛) + 비스듬한 반사 + 창턱. box = 꽃 상자 색 목록."""
    cv.d.rectangle([x - 1, y - 1, x + w, y + h], fill=WOOD[1], outline=INK)
    for yy in range(y, y + h - 1):
        for xx in range(x, x + w - 1):
            c = (WARM if lit else GLASS[1])
            if not lit and (xx - x) - (yy - y) in (1, 2): c = GLASS[2]
            if lit and (xx - x) - (yy - y) == 1: c = mix(WARM, (255, 255, 255), 0.5)
            cv.set(xx, yy, c)
    cv.d.line([(x + w // 2 - 1, y), (x + w // 2 - 1, y + h - 2)], fill=WOOD[2])
    cv.d.line([(x, y + h // 2 - 1), (x + w - 2, y + h // 2 - 1)], fill=WOOD[2])
    cv.d.line([(x - 2, y + h), (x + w + 1, y + h)], fill=WOOD[3])
    if box:
        cv.d.rectangle([x - 1, y + h + 1, x + w, y + h + 3], fill=WOOD[1], outline=INK)
        for i in range(x, x + w, 2):
            cv.set(i, y + h, op.LEAF[2]); cv.set(i, y + h - 1, box[(i // 2) % len(box)])


def door(cv, cx, by, w=9, h=13, col=None, arch=True):
    col = col or WOOD
    x0, x1 = cx - w // 2, cx - w // 2 + w - 1
    if arch: cv.d.rounded_rectangle([x0 - 1, by - h - 1, x1 + 1, by], radius=4, fill=col[0])
    else: cv.d.rectangle([x0 - 1, by - h - 1, x1 + 1, by], fill=col[0])
    for y in range(by - h + (2 if arch else 0), by):
        for x in range(x0, x1 + 1):
            cv.set(x, y, col[2] if (x - x0) % 3 == 0 else col[1])
    cv.set(x1 - 1, by - h // 2, hx('#F2D27A'))
    cv.d.rectangle([x0 - 2, by, x1 + 2, by + 2], fill=op.STONE[2], outline=op.STONE_O)   # 문턱 돌


def chimney(cv, x, top, h, pal=None):
    pal = pal or BRICK
    cv.d.rectangle([x, top, x + 6, top + h], fill=pal[1], outline=INK)
    cv.d.rectangle([x + 1, top + 1, x + 5, top + 2], fill=hx('#3A2A26'))       # 굴뚝 구멍 (위에서 보임)
    cv.d.line([(x + 5, top + 3), (x + 5, top + h - 1)], fill=pal[0])
    for i, (a, b, r) in enumerate(((1, -4, 2), (4, -8, 3), (1, -13, 3))):          # 연기
        cv.d.ellipse([x + a - r, top + b - r, x + a + r, top + b + r], fill=(236, 232, 224, 200 - i * 50))


def awning(cv, x0, x1, y, h, c1, c2=None):
    """차양: 위에서 비스듬히 본 줄무늬 천 + 아래 물결 끝."""
    c2 = c2 or hx('#F4EFE4')
    for x in range(x0, x1 + 1):
        stripe = c1 if ((x - x0) // 4) % 2 == 0 else c2
        for yy in range(y, y + h):
            c = stripe if yy > y else mix(stripe, (255, 255, 255), 0.3)
            if x > x1 - 3: c = mix(c, INK, 0.2)
            cv.set(x, yy, c)
        if (x - x0) % 4 in (1, 2): cv.set(x, y + h, mix(stripe, INK, 0.15))
    cv.d.line([(x0, y - 1), (x1, y - 1)], fill=INK)
    cv.d.line([(x0 - 1, y), (x0 - 1, y + h)], fill=INK); cv.d.line([(x1 + 1, y), (x1 + 1, y + h)], fill=INK)


def pot(cv, x, by, flower=None, rnd=None, big=False):
    """화분: 테라코타 통 + 잎 덩어리 + 꽃 점."""
    r = 5 if big else 4
    cv.d.rectangle([x - r + 1, by - r - 1, x + r - 1, by], fill=hx('#B86A4E'), outline=INK)
    cv.d.line([(x - r + 2, by - r), (x + r - 3, by - r)], fill=hx('#D88A6A'))
    op.canopy(cv, [(x, by - r - 3, r + 1, 0)])
    if flower:
        for (a, b) in ((-2, -r - 4), (1, -r - 6), (2, -r - 2), (-1, -r - 1)):
            cv.set(x + a, by + b, flower); cv.set(x + a + 1, by + b, mix(flower, (255, 255, 255), 0.4))


def barrel(cv, x, by):
    cv.shadow_ellipse(x + 3, by, 6, 2, 0.3)
    cv.d.rectangle([x - 5, by - 11, x + 5, by], fill=WOOD[1], outline=INK)
    cv.d.ellipse([x - 5, by - 14, x + 5, by - 9], fill=WOOD[2], outline=INK)
    cv.d.ellipse([x - 3, by - 13, x + 3, by - 10], fill=WOOD[3])
    for yy in (by - 7, by - 3): cv.d.line([(x - 5, yy), (x + 5, yy)], fill=hx('#5A5058'))
    cv.d.line([(x + 3, by - 9), (x + 3, by - 1)], fill=WOOD[0])


def crate(cv, x, by, fill=None):
    cv.shadow_rect(x + 2, by, x + 13, by + 2, 0.3)
    cv.d.rectangle([x, by - 8, x + 11, by], fill=WOOD[2], outline=INK)
    cv.d.rectangle([x, by - 11, x + 11, by - 8], fill=WOOD[3], outline=INK)       # 윗면
    cv.d.line([(x + 1, by - 4), (x + 10, by - 4)], fill=WOOD[1])
    if fill:
        for i in range(4): cv.d.ellipse([x + 1 + i * 2 + (i % 2), by - 13, x + 4 + i * 2 + (i % 2), by - 10], fill=fill[i % len(fill)], outline=mix(fill[i % len(fill)], INK, 0.4))


def sack(cv, x, by):
    cv.d.rounded_rectangle([x - 5, by - 10, x + 5, by], radius=4, fill=hx('#E2D2AE'), outline=INK)
    cv.d.line([(x - 2, by - 9), (x + 2, by - 9)], fill=hx('#B79F74')); cv.set(x - 3, by - 6, hx('#F4EBD6'))
    cv.d.line([(x + 3, by - 7), (x + 3, by - 2)], fill=hx('#C9B48A'))


def bench(cv, x, by):
    """3/4 벤치: 등받이(뒤) + 앉는 판(윗면 밝게) + 다리."""
    cv.shadow_rect(x + 2, by - 1, x + 25, by + 2, 0.3)
    cv.d.rectangle([x, by - 15, x + 22, by - 11], fill=WOOD[1], outline=INK)
    cv.d.line([(x + 1, by - 14), (x + 21, by - 14)], fill=WOOD[3])
    cv.d.rectangle([x, by - 9, x + 22, by - 5], fill=WOOD[2], outline=INK)
    cv.d.line([(x + 1, by - 8), (x + 21, by - 8)], fill=WOOD[3])
    for lx in (x + 2, x + 18): cv.d.rectangle([lx, by - 5, lx + 2, by], fill=WOOD[0])


def flowers(cv, x0, x1, by, rnd, cols=None):
    cols = cols or [op.FLOWERS[i] for i in (0, 1, 3, 4, 5)]
    for x in range(x0, x1, 3):
        cv.set(x, by, op.LEAF[1]); cv.set(x + 1, by - 1, op.LEAF[2])
        c = rnd.choice(cols); y = by - 2 - rnd.randrange(0, 2)
        cv.set(x, y, c); cv.set(x + 1, y, c); cv.set(x, y - 1, mix(c, (255, 255, 255), 0.4))


def house(cv, cx, by, w, wall_h, roof_h, wall_pal, roof_pal, tex='plaster'):
    """기본 집: 그림자 → 앞벽 → 지붕(처마가 앞벽 위를 덮음). 반환 (x0, x1, 벽 위 y)."""
    x0, x1 = cx - w // 2, cx + w // 2
    wy = by - wall_h
    cast_shadow(cv, x0, x1 + 3, wy - roof_h, by)
    wall(cv, x0, wy, x1, by - 1, wall_pal, tex)
    tile_roof(cv, x0 - 3, wy - roof_h, x1 + 3, wy + 1, roof_pal)
    return x0, x1, wy


# ---------------------------------------------------------------- 건물 10종 (cv, 가운데 x, 아래 y, rnd)

def v_notice_board(cv, cx, by, rnd):
    bx = cx - 14
    cv.shadow_rect(bx - 16, by - 1, bx + 22, by + 3, 0.3)
    for x in (bx - 15, bx + 13): cv.d.rectangle([x, by - 30, x + 2, by], fill=WOOD[0], outline=INK)
    cv.d.rectangle([bx - 17, by - 28, bx + 17, by - 9], fill=WOOD[2], outline=INK)
    cv.d.rectangle([bx - 15, by - 26, bx + 15, by - 11], fill=hx('#D8C7A2'))
    for (x, y, w, h, c) in ((-13, -25, 9, 9, '#F4F1EA'), (-2, -26, 8, 7, '#E3AFB2'), (8, -24, 6, 9, '#BFD8DE'), (-3, -17, 9, 5, '#F2D27A'), (-13, -14, 7, 3, '#F4F1EA')):
        cv.d.rectangle([bx + x, by + y, bx + x + w - 1, by + y + h - 1], fill=hx(c))
        cv.d.line([(bx + x + 1, by + y + 2), (bx + x + w - 3, by + y + 2)], fill=mix(hx(c), INK, 0.3))
        cv.set(bx + x + w // 2, by + y, hx('#C8584A'))
    tile_roof(cv, bx - 20, by - 36, bx + 20, by - 29, ROOF_BROWN, tile_w=5, row_h=4)
    bench(cv, cx + 6, by)
    pot(cv, cx + 33, by, op.FLOWERS[0], big=True)
    flowers(cv, bx - 20, bx + 18, by + 3, rnd)


def v_well(cv, cx, by, rnd):
    cv.shadow_ellipse(cx + 6, by - 1, 22, 6, 0.3)
    top = by - 14
    for y in range(top, by + 1):                                                        # 몸통 (돌)
        for x in range(cx - 17, cx + 18):
            u = (x - cx) / 17
            c = STONEW[1] if ((y - top) // 4 + (x + (y // 4) * 3) // 6) % 2 else STONEW[2]
            if (y - top) % 4 == 3: c = STONEW[0]
            if u > 0.55: c = mix(c, STONEW[0], 0.5)
            if u < -0.75: c = STONEW[2]
            cv.set(x, y, c)
    cv.d.line([(cx - 18, top), (cx - 18, by)], fill=INK); cv.d.line([(cx + 18, top), (cx + 18, by)], fill=INK)
    cv.d.arc([cx - 18, by - 7, cx + 18, by + 3], 0, 180, fill=INK)
    cv.d.ellipse([cx - 18, top - 7, cx + 18, top + 7], fill=STONEW[2], outline=INK)    # 위 테두리
    cv.d.ellipse([cx - 13, top - 4, cx + 13, top + 4], fill=op.WATER[0], outline=STONEW[0])
    cv.d.line([(cx - 7, top - 1), (cx - 1, top - 1)], fill=op.WATER[2])
    for x in (cx - 16, cx + 13): cv.d.rectangle([x, top - 30, x + 3, top + 2], fill=WOOD[1], outline=INK)
    tile_roof(cv, cx - 23, top - 40, cx + 23, top - 30, ROOF_RED, tile_w=5, row_h=4)
    cv.d.line([(cx - 13, top - 24), (cx + 13, top - 24)], fill=WOOD[0], width=2)
    cv.d.line([(cx + 3, top - 23), (cx + 3, top - 12)], fill=hx('#8A7A66'))
    cv.d.rectangle([cx, top - 12, cx + 6, top - 6], fill=WOOD[2], outline=INK)
    cv.d.line([(cx + 1, top - 10), (cx + 5, top - 10)], fill=hx('#5A5058'))
    # 땅: 젖은 돌, 나무 양동이, 꽃
    for (a, b) in ((-24, 2), (22, 3), (-20, 4)): op.stone(cv, cx + a, by + b - 4, 7, 5)
    cv.d.rectangle([cx + 22, by - 8, cx + 29, by], fill=WOOD[2], outline=INK); cv.d.ellipse([cx + 22, by - 10, cx + 29, by - 6], fill=op.WATER[1], outline=INK)
    flowers(cv, cx - 30, cx - 20, by + 1, rnd)


def v_bakery(cv, cx, by, rnd):
    x0, x1, wy = house(cv, cx, by, 62, 24, 30, PLASTER, ROOF_RED)
    chimney(cv, x1 - 16, wy - 40, 14)
    awning(cv, x0 + 3, cx + 5, wy + 4, 5, hx('#D99A5B'))
    window(cv, x0 + 6, wy + 11, 20, 9)
    for i in range(4):                                                                  # 진열 빵
        cv.d.ellipse([x0 + 7 + i * 5, wy + 16, x0 + 11 + i * 5, wy + 19], fill=hx('#C98A4A'), outline=hx('#8A5A3B'))
    door(cv, cx + 16, by - 1)
    cv.d.line([(x1 - 2, wy + 6), (x1 + 6, wy + 6)], fill=INK)                           # 걸린 간판 (빵)
    cv.d.ellipse([x1 + 1, wy + 7, x1 + 11, wy + 14], fill=hx('#F1E6CE'), outline=INK)
    cv.d.ellipse([x1 + 3, wy + 9, x1 + 9, wy + 12], fill=hx('#C98A4A'))
    barrel(cv, x0 - 3, by + 1)
    crate(cv, x1 + 2, by + 1, [hx('#C98A4A'), hx('#E2B06A')])
    pot(cv, cx + 4, by + 1, op.FLOWERS[3])


def v_flower_shop(cv, cx, by, rnd):
    x0, x1, wy = house(cv, cx, by, 56, 22, 26, SAGE, ROOF_GREEN, 'plank')
    awning(cv, x0 + 2, x1 - 2, wy + 3, 5, hx('#E3AFB2'))
    door(cv, x0 + 11, by - 1, 9, 12, [hx('#5E7A63'), hx('#79977C'), hx('#94B395')])
    window(cv, cx + 2, wy + 10, 18, 8, lit=False, box=[op.FLOWERS[0], op.FLOWERS[1], op.FLOWERS[4]])
    # 앞 꽃 계단: 3단 선반 + 화분 줄
    sx = x1 - 2
    for k, (dy, n) in enumerate(((0, 3), (-5, 2))):
        cv.d.rectangle([sx - 2 + k * 3, by + dy - 2, sx + 18 - k * 3, by + dy + 1], fill=WOOD[2], outline=INK)
        for i in range(n): pot(cv, sx + 2 + k * 3 + i * 6, by + dy - 2, op.FLOWERS[(i + k * 2) % 6])
    for i, x in enumerate(range(x0 - 6, x0 + 4, 7)):                                    # 양동이 꽃
        cv.d.rectangle([x - 3, by - 6, x + 3, by], fill=hx('#9AA6A8'), outline=INK)
        op.canopy(cv, [(x, by - 9, 4, 0)])
        for (a, b) in ((-2, -11), (1, -12), (2, -8)): cv.set(x + a, by + b, op.FLOWERS[(i + a) % 6])
    flowers(cv, x0 + 16, cx + 6, by + 3, rnd)


def v_market(cv, cx, by, rnd):
    for k, (dx, col, goods) in enumerate(((-17, hx('#C8584A'), (hx('#D8584A'), hx('#E8913A'), hx('#9AB55A'))),
                                         (17, hx('#5F9A94'), (hx('#E8CF7A'), hx('#B5A6CF'), hx('#E3AFB2'))))):
        sx = cx + dx
        cast_shadow(cv, sx - 15, sx + 15, by - 30, by, 4)
        cv.d.rectangle([sx - 15, by - 10, sx + 15, by - 1], fill=WOOD[1], outline=INK)        # 판매대 앞면
        cv.d.rectangle([sx - 15, by - 15, sx + 15, by - 10], fill=WOOD[3], outline=INK)       # 윗면
        for i in range(7):
            x = sx - 13 + i * 4; c = goods[i % 3]
            cv.d.ellipse([x, by - 17, x + 4, by - 13], fill=c, outline=mix(c, INK, 0.45)); cv.set(x + 1, by - 16, mix(c, (255, 255, 255), 0.5))
        for x in (sx - 15, sx + 13): cv.d.rectangle([x, by - 30, x + 2, by - 15], fill=WOOD[0])
        for y in range(by - 36, by - 26):                                                   # 차양 (위에서 본 경사)
            for x in range(sx - 18, sx + 19):
                c = col if ((x - sx + 40) // 4) % 2 == 0 else hx('#F4EFE4')
                if y < by - 34: c = mix(c, (255, 255, 255), 0.25)
                if x > sx + 15: c = mix(c, INK, 0.2)
                cv.set(x, y, c)
        for x in range(sx - 18, sx + 19):
            if (x - sx) % 4 in (1, 2): cv.set(x, by - 26, col if ((x - sx + 40) // 4) % 2 == 0 else hx('#E8E0D0'))
        cv.d.rectangle([sx - 19, by - 37, sx + 19, by - 26], outline=INK)
    sack(cv, cx - 38, by + 2); sack(cv, cx - 31, by + 3)
    crate(cv, cx + 33, by + 2, [hx('#9AB55A'), hx('#D8584A')])
    crate(cv, cx - 5, by + 4)


def v_fountain(cv, cx, by, rnd):
    cyc = by - 10
    for y in range(cyc - 15, cyc + 16):                                                  # 광장 돌바닥 (둥글게)
        for x in range(cx - 40, cx + 41):
            e = ((x - cx) / 40) ** 2 + ((y - cyc) / 15) ** 2
            if e > 1 or (e > 0.85 and bayer(x, y) < (e - 0.85) * 6): continue
            ring = int(math.sqrt(e) * 5)
            ang = int((math.atan2((y - cyc) * 2.6, x - cx) + math.pi) * (4 + ring * 3))
            c = op.STONE[2] if (ring + ang) % 2 else op.STONE[3]
            if bayer(x, y) > 0.9 or abs(math.sqrt(e) * 5 - ring) < 0.08: c = op.STONE[1]
            cv.set(x, y, c)
    cv.shadow_ellipse(cx + 5, cyc + 4, 24, 8, 0.25)
    cv.d.rectangle([cx - 22, cyc - 1, cx + 22, cyc + 5], fill=STONEW[1])                # 수반 앞벽
    for x in range(cx + 10, cx + 23): cv.d.line([(x, cyc - 1), (x, cyc + 5)], fill=STONEW[0])
    cv.d.arc([cx - 22, cyc - 3, cx + 22, cyc + 9], 0, 180, fill=INK)
    cv.d.ellipse([cx - 22, cyc - 10, cx + 22, cyc + 6], fill=STONEW[2], outline=INK)
    cv.d.ellipse([cx - 18, cyc - 7, cx + 18, cyc + 3], fill=op.WATER[1])
    for (a, b, w) in ((-12, -3, 6), (4, 0, 5), (-4, -5, 4)): cv.d.line([(cx + a, cyc + b), (cx + a + w, cyc + b)], fill=op.WATER[3])
    cv.d.rectangle([cx - 3, cyc - 24, cx + 3, cyc - 2], fill=STONEW[2], outline=INK)
    cv.d.line([(cx + 2, cyc - 23), (cx + 2, cyc - 3)], fill=STONEW[0])
    cv.d.ellipse([cx - 10, cyc - 28, cx + 10, cyc - 21], fill=STONEW[2], outline=INK)
    cv.d.ellipse([cx - 7, cyc - 27, cx + 7, cyc - 23], fill=op.WATER[2])
    for (a, b) in ((-9, -30), (-6, -33), (-2, -35), (2, -35), (6, -33), (9, -30), (-12, -24), (12, -24), (-14, -18), (14, -18)):
        cv.set(cx + a, cyc + b, op.WATER[3]); cv.set(cx + a, cyc + b + 1, op.WATER[2])
    pot(cv, cx - 36, by + 1, op.FLOWERS[4], big=True); pot(cv, cx + 36, by + 1, op.FLOWERS[0], big=True)


def v_windmill(cv, cx, by, rnd):
    top = by - 52
    cast_shadow(cv, cx - 15, cx + 15, top, by, 8)
    for y in range(top, by):                                                             # 원통 몸통: 왼쪽 밝게 → 오른쪽 어둡게
        k = (y - top) / (by - top); half = int(11 + k * 4)
        for x in range(cx - half, cx + half + 1):
            u = (x - cx) / half
            c = PLASTER[2] if u < -0.5 else PLASTER[1] if u < 0.35 else PLASTER[0]
            if 0.2 < u < 0.5 and bayer(x, y) > 0.5: c = PLASTER[0]
            if (y - top) % 9 == 8: c = mix(c, PLASTER[0], 0.5)
            if abs(u) > 0.93: c = INK
            cv.set(x, y, c)
    cv.d.line([(cx - 15, by), (cx + 15, by)], fill=INK)
    door(cv, cx - 1, by - 1, 9, 13)
    window(cv, cx - 3, top + 16, 6, 6, lit=True)
    cv.d.polygon([(cx - 15, top + 2), (cx, top - 20), (cx + 15, top + 2)], fill=ROOF_BROWN[2], outline=INK)   # 원뿔 지붕
    cv.d.polygon([(cx + 1, top - 18), (cx + 14, top + 1), (cx + 3, top + 1)], fill=ROOF_BROWN[1])
    cv.d.line([(cx - 13, top + 1), (cx + 13, top + 1)], fill=ROOF_BROWN[0])
    hub = (cx, top - 4)
    for (dx, dy) in ((1, -1), (1, 1), (-1, 1), (-1, -1)):                                 # 날개 4장: 살 + 천
        ex, ey = hub[0] + dx * 34, hub[1] + dy * 30
        nx, ny = -dy, dx                                                                 # 한쪽으로 천
        poly = [(hub[0] + dx * 9 + nx * 1, hub[1] + dy * 8 + ny * 1), (ex + nx * 1, ey + ny * 1), (ex + nx * 7, ey + ny * 7), (hub[0] + dx * 9 + nx * 6, hub[1] + dy * 8 + ny * 6)]
        cv.d.polygon(poly, fill=hx('#F1E9D8'), outline=WOOD[0])
        for t in (0.3, 0.55, 0.8):
            a = (hub[0] + dx * 34 * t + nx, hub[1] + dy * 30 * t + ny); b = (a[0] + nx * 6, a[1] + ny * 6)
            cv.d.line([a, b], fill=WOOD[1])
        cv.d.line([hub, (ex, ey)], fill=WOOD[0], width=2)
    cv.d.ellipse([hub[0] - 3, hub[1] - 3, hub[0] + 3, hub[1] + 3], fill=WOOD[2], outline=INK)
    sack(cv, cx + 20, by + 2); sack(cv, cx + 27, by + 1); sack(cv, cx - 20, by + 2)
    flowers(cv, cx - 30, cx - 24, by + 2, rnd)


def v_library(cv, cx, by, rnd):
    x0, x1, wy = house(cv, cx, by, 70, 34, 26, BRICK, ROOF_SLATE, 'brick')
    for i, x in enumerate((x0 + 6, x0 + 22, x1 - 31, x1 - 15)):
        window(cv, x, wy + 6, 9, 9, lit=(i % 2 == 0))
    window(cv, x0 + 6, wy + 21, 9, 8, lit=True); window(cv, x1 - 15, wy + 21, 9, 8, lit=False)
    for k in range(3):                                                                   # 계단
        cv.d.rectangle([cx - 10 + k * 2, by - 1 + k - 2, cx + 10 - k * 2, by + 1 + k - 2], fill=op.STONE[3 - k % 2], outline=op.STONE_O)
    for px in (cx - 12, cx + 9): cv.d.rectangle([px, wy + 14, px + 3, by - 3], fill=STONEW[2], outline=INK)   # 기둥
    door(cv, cx, by - 3, 13, 17, [hx('#3E4A5A'), hx('#52617A'), hx('#687A94')])
    cv.d.rectangle([cx - 9, wy + 4, cx + 9, wy + 11], fill=hx('#F1E6CE'), outline=INK)    # 책 간판
    cv.d.line([(cx, wy + 5), (cx, wy + 10)], fill=INK); cv.d.line([(cx - 7, wy + 6), (cx - 2, wy + 6)], fill=hx('#B8A890')); cv.d.line([(cx + 2, wy + 6), (cx + 7, wy + 6)], fill=hx('#B8A890'))
    bench(cv, x1 - 4, by + 4)
    pot(cv, x0 - 2, by + 1, op.FLOWERS[4], big=True)


def v_clock_tower(cv, cx, by, rnd):
    w, top = 30, by - 66
    x0, x1 = cx - w // 2, cx + w // 2
    cast_shadow(cv, x0, x1 + 3, top - 22, by, 9)
    wall(cv, x0, top, x1, by - 7, PLASTER, 'stone')
    wall(cv, x0 - 4, by - 7, x1 + 4, by - 1, STONEW, 'stone')                             # 받침
    cv.d.polygon([(x0 - 4, top + 1), (cx, top - 24), (x1 + 4, top + 1)], fill=ROOF_TEAL[2], outline=INK)   # 뾰족 지붕
    cv.d.polygon([(cx + 1, top - 22), (x1 + 3, top), (cx + 2, top)], fill=ROOF_TEAL[1])
    for y in range(top - 18, top, 4):
        k = (y - (top - 24)) / 24; a, b = cx - k * (w / 2 + 4), cx + k * (w / 2 + 4)
        cv.d.line([(a + 2, y), (b - 2, y)], fill=ROOF_TEAL[0])
    cv.d.line([(cx, top - 24), (cx, top - 32)], fill=INK); cv.d.polygon([(cx + 1, top - 32), (cx + 8, top - 30), (cx + 1, top - 27)], fill=hx('#D8584A'))
    cv.d.ellipse([cx - 10, top + 5, cx + 10, top + 25], fill=hx('#F7F2E6'), outline=INK)  # 시계
    cv.d.ellipse([cx - 8, top + 7, cx + 8, top + 23], outline=hx('#C9B48A'))
    for (a, b) in ((0, -7), (7, 0), (0, 7), (-7, 0)): cv.set(cx + a, top + 15 + b, hx('#8A5A3B'))
    cv.d.line([(cx, top + 15), (cx, top + 9)], fill=INK); cv.d.line([(cx, top + 15), (cx + 4, top + 15)], fill=INK)
    window(cv, cx - 3, top + 32, 7, 9, lit=True)
    door(cv, cx, by - 7, 10, 14)
    flowers(cv, x0 - 10, x0 - 2, by + 2, rnd); flowers(cv, x1 + 3, x1 + 11, by + 2, rnd)


def v_station(cv, cx, by, rnd):
    x0, x1, wy = house(cv, cx, by, 80, 24, 22, [hx('#A7B28F'), hx('#C4CEAA'), hx('#DCE3C6')], ROOF_RED, 'plank')
    cv.d.rectangle([cx - 8, wy - 30, cx + 8, wy - 18], fill=PLASTER[1], outline=INK)      # 시계 지붕창
    tile_roof(cv, cx - 11, wy - 36, cx + 11, wy - 30, ROOF_RED, tile_w=5, row_h=3)
    cv.d.ellipse([cx - 5, wy - 29, cx + 5, wy - 19], fill=hx('#FFFFFF'), outline=INK)
    cv.d.line([(cx, wy - 24), (cx, wy - 27)], fill=INK); cv.d.line([(cx, wy - 24), (cx + 3, wy - 24)], fill=INK)
    for x in (x0 + 5, x0 + 18, x1 - 26, x1 - 13): window(cv, x, wy + 7, 8, 9, lit=True)
    door(cv, cx, by - 1, 13, 16, [hx('#5A4030'), hx('#7A563E'), hx('#94704F')], arch=False)
    cv.d.rectangle([x0 + 30, wy + 4, x0 + 34, wy + 12], fill=hx('#E3AFB2'), outline=INK)   # 포스터
    for y in range(by + 1, by + 5):                                                       # 앞 승강장 판석
        for x in range(x0 - 4, x1 + 5):
            cv.set(x, y, op.STONE[2] if ((x - x0) // 8 + (y > by + 2)) % 2 else op.STONE[3])
    cv.d.line([(x0 - 4, by + 5), (x1 + 4, by + 5)], fill=op.STONE_O)
    bench(cv, x0 + 2, by + 4)
    for (x, c) in ((x1 - 10, hx('#C8584A')), (x1 - 4, hx('#7FA3B8'))):                    # 여행 가방
        cv.d.rectangle([x - 3, by - 5, x + 3, by + 3], fill=c, outline=INK); cv.d.line([(x - 1, by - 7), (x + 1, by - 7)], fill=INK)


DRAW = {'notice_board': v_notice_board, 'well': v_well, 'bakery': v_bakery, 'flower_shop': v_flower_shop, 'market': v_market,
        'fountain': v_fountain, 'windmill': v_windmill, 'library': v_library, 'clock_tower': v_clock_tower, 'station': v_station}


def v_lot(cv, cx, by, rnd):
    """다음에 지을 자리(하나만 보임): 고른 흙 + 말뚝·끈 + 팻말 + 쌓인 목재·돌."""
    for y in range(by - 24, by + 3):
        for x in range(cx - 32, cx + 33):
            e = ((x - cx) / 32) ** 2 + ((y - by + 11) / 13) ** 2
            if e > 1 or (e > 0.8 and bayer(x, y) < (e - 0.8) * 5): continue
            cv.set(x, y, op.DIRT[2] if bayer(x // 2, y) > 0.25 else op.DIRT[1])
    for (sx, sy) in ((cx - 26, by - 18), (cx + 26, by - 18), (cx - 26, by), (cx + 26, by)):
        cv.d.rectangle([sx, sy - 7, sx + 1, sy], fill=WOOD[1]); cv.set(sx, sy - 7, WOOD[3])
    for x in range(cx - 24, cx + 25):
        if x % 3: cv.set(x, by - 23, hx('#EDE4CF')); cv.set(x, by - 5, hx('#EDE4CF'))
    cv.d.rectangle([cx - 15, by - 20, cx - 14, by - 4], fill=WOOD[0])                     # 팻말
    cv.d.rectangle([cx - 22, by - 26, cx - 7, by - 16], fill=WOOD[3], outline=INK)
    cv.d.line([(cx - 20, by - 23), (cx - 10, by - 23)], fill=WOOD[1]); cv.d.line([(cx - 20, by - 20), (cx - 13, by - 20)], fill=WOOD[1])
    for i in range(3):                                                                   # 목재 더미
        cv.d.rectangle([cx + 2, by - 7 - i * 3, cx + 20 - i * 2, by - 5 - i * 3], fill=WOOD[2 + (i % 2)], outline=INK)
    op.stone(cv, cx - 4, by - 9, 7, 5); op.stone(cv, cx - 9, by - 6, 6, 5)


def village_sprite(vid, seed=5):
    """건물(또는 'lot') 한 장: (그림, 기준점 x, 기준점 y(위에서부터)) — 기준점 = 자리 가운데 아래."""
    cv = op.Canvas(140, 150, sprite=True); cx, by = 70, 136
    (v_lot if vid == 'lot' else DRAW[vid])(cv, cx, by, random.Random(seed))
    return cv.im, cx, by


def ghost(im):
    """회색 미리보기 (2026-11-06, 지도에서 아직 안 지은 건물): 색을 빼고 밝은 회녹색으로 띄운 뒤, 외곽선만 조금 진하게. 그림자는 지움."""
    from PIL import Image
    out = Image.new('RGBA', im.size, (0, 0, 0, 0)); p = im.load(); q = out.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = p[x, y]
            if a < 200: continue                                           # 반투명 그림자는 빼고
            l = 0.3 * r + 0.59 * g + 0.11 * b
            v = int(150 + l * 0.38)
            q[x, y] = (v - 6, v, v - 10, 255)
    return out
