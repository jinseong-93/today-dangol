"""v6 '마을 속 카페' 텃밭 작물 (2026-11-20 그림 다듬기).
- 예전: 정원 빈터용 작물 그림(outdoor_px.g_crop — 회색 틀 + 고랑 흙 + 식물)을 1.6배로 늘려 배경 텃밭 상자 위에 얹음 →
  상자 위에 상자가 하나 더 떠 있고(위치도 어긋남), 1.6배라 점 크기가 손님·가구(1배)와 달랐음.
- 지금: **틀·흙 없이 식물만**, 1배 크기로, 배경 상자의 안쪽 흙(약 70~86 × 28 월드 px)에 맞춰 3줄 심음.
  기준점 = 그림 가운데 (밭 기준점 = 흙 가운데). 뒷줄부터 그려 앞줄이 겹침. 빛은 왼쪽 위(canopy), 외곽선은 같은 계열 진한 초록, 그림자는 오른쪽 아래.
결과: Assets/Resources/Sprites/Garden/v6crop_{종류}_s0~s2.png (자라는 중) · v6crop_{종류}.png (다 익음)
사용: python3 tools/design/v6_crops_px.py   (미리보기: python3 tools/design/v6_garden_preview.py)
"""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import outdoor_px as op
from outdoor_px import Canvas, canopy, hx, TRUNK

OUT = 'Assets/Resources/Sprites/Garden'
W, H = 76, 46                 # 흙 띠 = 가운데 (38, 23) 둘레 70 × 26
ROWS = (15, 23, 31)           # 줄마다 식물 밑동 y (뒤 → 앞)
COLS = {0: [8 + 12 * k for k in range(6)], 1: [14 + 12 * k for k in range(5)], 2: [8 + 12 * k for k in range(6)]}

GREEN = [hx('#3E5E3A'), hx('#557A4A'), hx('#6E955A'), hx('#9DBE7A')]
GREEN_O = hx('#2F4A2C')
BERRY = [hx('#4E6B3E'), hx('#6A8A4E'), hx('#88A962'), hx('#B5CB8C')]
BERRY_O = hx('#3A4F30')
RED, RED_D, WHITE, CHERRY = hx('#D8484A'), hx('#A8343A'), hx('#FFF6E8'), hx('#C8463E')
TEA_TIP = hx('#C6E08A')
SPROUT, SPROUT_L = hx('#58A04B'), hx('#9BD27A')


SOIL_SH = (52, 32, 24, 90)   # 그림자: 흙을 따뜻하게 어둡게 (2회차: 차가운 회색 줄이 줄마다 떠 보였음)


def shadow(cv, x, y, w):
    """식물 밑 오른쪽 아래 짧은 그림자 (반투명, 비어 있는 점만)."""
    for i in range(w):
        xx, yy = x + i, y + 1
        if 0 <= xx < W and 0 <= yy < H and cv.p[xx, yy][3] == 0: cv.p[xx, yy] = SOIL_SH


def tone(pal, t):
    """잎 색 한 단계 밝게/어둡게 (2회차: 같은 공이 복사된 것처럼 보였음)."""
    f = 1.0 + 0.08 * t
    return [tuple(min(255, int(v * f)) for v in c[:3]) + (255,) for c in pal]


def plant(cv, kind, stage, x, y, rnd, k=1.0, t=0):
    if stage == 0:            # 막 심음: 작물마다 다른 새싹 (2회차: 셋 다 같은 점이었음)
        if kind == 'tea_field':           # 마주 난 두 잎 (V)
            shadow(cv, x, y, 3)
            cv.set(x, y, SPROUT); cv.set(x, y - 1, SPROUT)
            cv.set(x - 1, y - 2, SPROUT_L); cv.set(x - 2, y - 2, SPROUT); cv.set(x + 1, y - 2, SPROUT); cv.set(x + 2, y - 3, SPROUT_L)
        elif kind == 'strawberry_patch':  # 납작한 세 잎 (로제트)
            shadow(cv, x - 1, y, 4)
            for a, b, c in ((-2, 0, SPROUT), (2, 0, SPROUT), (0, -1, SPROUT_L), (-1, 0, SPROUT_L), (1, 0, SPROUT), (0, 0, GREEN_O)):
                cv.set(x + a, y + b, c)
        else:                              # 커피: 곧은 줄기 + 윤기 나는 잎 두 장
            shadow(cv, x, y, 2)
            for j in range(4): cv.set(x, y - j, TRUNK[1])
            cv.set(x - 1, y - 3, GREEN[2]); cv.set(x - 2, y - 3, GREEN[1]); cv.set(x + 1, y - 4, GREEN[2]); cv.set(x + 2, y - 4, GREEN[3])
        return
    if kind == 'strawberry_patch':          # 낮고 넓은 잎 덤불 + 하얀 꽃(2) + 잎 밖으로 늘어진 딸기(다 익음)
        r = (3.0 if stage == 1 else 3.8) * k
        shadow(cv, x + 1, y, int(r * 2))
        pal = tone(BERRY, t)
        canopy(cv, [(x - r * 0.6, y - r * 0.6, r * 0.75, 0), (x + r * 0.6, y - r * 0.6, r * 0.75, 0), (x, y - r * 0.9, r * 0.8, 0.3)], palette=pal, outline=BERRY_O)
        if stage == 2: cv.set(x - 1, y - int(r * 1.5), WHITE); cv.set(x + 2, y - int(r * 1.2), WHITE)
        if stage == 3:   # 딸기: 3×3 위가 넓고 아래가 뾰족, 노란 씨 점 · 그루마다 1~3알을 다른 자리에(일부는 흙 위에 옆으로) — 3회차: 똑같은 두 줄이 무처럼 보였음
            spots = [(-4, 0), (2, -1), (-1, 1), (4, 1), (-2, -2)]
            rnd.shuffle(spots)
            for (a, b) in spots[:rnd.choice((1, 2, 2, 3))]:
                bx, by = x + a, y + b
                cv.set(bx + 1, by - 1, hx('#7FA05E'))                                   # 꼭지
                for (i, j, c) in ((0, 0, RED), (1, 0, hx('#F08070')), (2, 0, RED), (0, 1, RED_D), (1, 1, RED), (2, 1, RED_D), (1, 2, RED_D)):
                    cv.set(bx + i, by + j, c)
                cv.set(bx, by, hx('#F2D27A'))                                            # 씨
    elif kind == 'tea_field':               # 둥근 차나무 덤불, 다 익으면 연두 새순
        r = (3.6 if stage == 1 else 4.6 if stage == 2 else 5.2) * k
        shadow(cv, x, y, int(r * 1.5))
        canopy(cv, [(x, y - r + 1, r, 0)], palette=tone(GREEN, t + (1 if stage == 3 else 0)), outline=GREEN_O, rnd=rnd)   # 다 익으면 한 단계 밝게
        if stage == 3:   # 새순: 덤불 위로 2~3px 솟은 연두 순 (3회차: 윗면 점으로는 약했음)
            top = y - int(r * 2) + 2
            for a in (-3, 0, 3):
                yy = top + abs(a) // 2
                cv.set(x + a, yy, TEA_TIP); cv.set(x + a, yy - 1, TEA_TIP); cv.set(x + a, yy - 2, hx('#E4F2B0')); cv.set(x + a + 1, yy - 1, hx('#E4F2B0'))
    elif kind == 'coffee_tree':             # 작은 나무: 2px 줄기 + 위로 긴 잎 뭉치(둘 겹침), 다 익으면 빨간 열매 송이
        h = round((5 if stage == 1 else 9 if stage == 2 else 11) * (0.9 + 0.2 * (k - 0.85) / 0.27))
        r = (2.8 if stage == 1 else 3.4 if stage == 2 else 3.8) * k
        shadow(cv, x + 1, y, 3)
        for j in range(h - int(r) + 1): cv.set(x, y - j, TRUNK[0]); cv.set(x + 1, y - j, TRUNK[1])
        pal = tone(GREEN, t)
        canopy(cv, [(x + 0.5, y - h + 2, r, 0), (x + 0.5, y - h - r * 0.6 + 2, r * 0.75, 0.5)], palette=pal, outline=GREEN_O, rnd=rnd)
        if stage == 3:   # 빨간 열매 2~3알 송이 (가지 따라 양옆)
            for a, b in ((-r + 0.5, -h + 3), (r - 0.5, -h + 1)):
                bx, by = int(x + a), int(y + b)
                for (i, j, c) in ((0, 0, hx('#F08070')), (1, 0, CHERRY), (0, 1, CHERRY), (1, 1, RED_D)):
                    cv.set(bx + i, by + j, c)


def layout(kind, stage):
    """심는 자리 (밑동 x, y). 다 익은 차는 14그루로 줄여 흙이 보이게, 커피나무는 키가 커서 한 줄 아래로 (2회차: 앞 테두리를 덮었음)."""
    if kind == 'tea_field' and stage == 3:
        rows = {15: [9 + 14 * k for k in range(5)], 23: [16 + 14 * k for k in range(4)], 31: [9 + 14 * k for k in range(5)]}
    else:
        rows = {y: COLS[i] for i, y in enumerate(ROWS)}
    dy = 3 if kind == 'coffee_tree' else 0
    return [(x, y + dy) for y, xs in rows.items() for x in xs]


def sprite(kind, stage, seed=3):
    """자리마다 ±1px 흔들고 크기·잎 색도 조금씩 달리 (1·2회차: 같은 공이 줄 맞춰 찍혀 기계적으로 보였음)."""
    cv = Canvas(W, H, sprite=True); rnd = random.Random(seed); jit = random.Random(seed * 7 + stage)
    for (x, y) in layout(kind, stage):
        plant(cv, kind, stage, x + jit.choice((-1, 0, 0, 1)), y + jit.choice((-1, 0, 0, 1)), rnd, jit.uniform(0.85, 1.12), jit.choice((-1, 0, 0, 1)))
    return cv.im


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for kind in ('strawberry_patch', 'tea_field', 'coffee_tree'):
        for st in (0, 1, 2): sprite(kind, st).save(os.path.join(OUT, f'v6crop_{kind}_s{st}.png'))
        sprite(kind, 3).save(os.path.join(OUT, f'v6crop_{kind}.png'))
    print('ok', OUT)
