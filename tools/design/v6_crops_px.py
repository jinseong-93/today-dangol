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


def shadow(cv, x, y, w):
    """식물 밑 오른쪽 아래 그림자 (흙을 어둡게 — 반투명)."""
    for i in range(w): cv.darken(x + i, y + 1, 0.35)


def plant(cv, kind, stage, x, y, rnd, k=1.0):
    if stage == 0:            # 막 심음: 떡잎 두 장
        shadow(cv, x, y, 3)
        cv.set(x, y, SPROUT); cv.set(x, y - 1, SPROUT); cv.set(x - 1, y - 2, SPROUT_L); cv.set(x + 1, y - 2, SPROUT)
        return
    if kind == 'strawberry_patch':          # 낮은 잎 덤불 + 하얀 꽃(2) + 빨간 딸기(다 익음)
        r = (3.4 if stage == 1 else 4.4) * k
        shadow(cv, x - 1, y, int(r * 2))
        canopy(cv, [(x, y - r + 1, r, 0), (x - 2, y - r + 2, r * 0.7, -0.5)], palette=BERRY, outline=BERRY_O)
        if stage == 2: cv.set(x - 1, y - int(r) - 1, WHITE); cv.set(x + 2, y - int(r), WHITE)
        if stage == 3:
            for a, b in ((-3, -1), (2, -2), (0, 0)):
                cv.set(x + a, y + b, RED); cv.set(x + a + 1, y + b, RED_D); cv.set(x + a, y + b + 1, RED_D); cv.set(x + a, y + b - 1, hx('#7FA05E'))
    elif kind == 'tea_field':               # 둥근 차나무 덤불, 다 익으면 연두 새순
        r = (3.6 if stage == 1 else 4.8 if stage == 2 else 5.9) * k   # 다 익으면 옆과 살짝 붙어 생울타리처럼
        shadow(cv, x - 1, y, int(r * 2))
        canopy(cv, [(x, y - r + 1, r, 0)], palette=GREEN, outline=GREEN_O, rnd=rnd)
        if stage == 3:   # 새순: 윗면에 연두 잎 두 장씩 (3회차: 1px로는 자라는 중과 구분이 안 됐음)
            top = y - int(r * 2) + 2
            for a in (-3, 0, 3):
                yy = top + abs(a) // 2
                cv.set(x + a, yy, TEA_TIP); cv.set(x + a + 1, yy, TEA_TIP); cv.set(x + a, yy - 1, hx('#E4F2B0'))
    elif kind == 'coffee_tree':             # 작은 나무: 줄기 + 잎 뭉치, 다 익으면 빨간 열매
        h = 5 if stage == 1 else 9 if stage == 2 else 11
        r = (3.0 if stage == 1 else 4.0 if stage == 2 else 4.8) * k
        h = round(h * (0.9 + 0.2 * (k - 0.85) / 0.27))
        shadow(cv, x, y, 4)
        for j in range(h - int(r) + 1): cv.set(x, y - j, TRUNK[0]); cv.set(x + 1, y - j, TRUNK[1]) if j < h - int(r) else None
        canopy(cv, [(x + 0.5, y - h + 1, r, 0)], palette=GREEN, outline=GREEN_O, rnd=rnd)
        if stage == 3:   # 빨간 열매 2×2 송이 (3회차: 1px 점은 안 보였음)
            for a, b in ((-3, -h + 2), (2, -h + 1), (-1, -h + 4)):
                cv.set(x + a, y + b, CHERRY); cv.set(x + a + 1, y + b, CHERRY); cv.set(x + a, y + b + 1, RED_D); cv.set(x + a + 1, y + b + 1, CHERRY)
                cv.set(x + a, y + b, hx('#F08070'))   # 반짝 (왼쪽 위)


def sprite(kind, stage, seed=3):
    """3줄 심기. 자리마다 ±1px 흔들고 크기도 조금씩 달리 (1회차: 똑같은 공이 줄 맞춰 찍혀 기계적으로 보였음)."""
    cv = Canvas(W, H, sprite=True); rnd = random.Random(seed); jit = random.Random(seed * 7 + stage)
    for r, y in enumerate(ROWS):
        for x in COLS[r]:
            plant(cv, kind, stage, x + jit.choice((-1, 0, 0, 1)), y + jit.choice((-1, 0, 0, 1)), rnd, jit.uniform(0.85, 1.12))
    return cv.im


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for kind in ('strawberry_patch', 'tea_field', 'coffee_tree'):
        for st in (0, 1, 2): sprite(kind, st).save(os.path.join(OUT, f'v6crop_{kind}_s{st}.png'))
        sprite(kind, 3).save(os.path.join(OUT, f'v6crop_{kind}.png'))
    print('ok', OUT)
