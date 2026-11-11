"""v6 '마을 속 카페' 픽업대 표시: 빈 카운터 위에 놓는 체크 깔개 + 작은 종 (2026-11-11, 사용자 "픽업대처럼 안 생긴 것 같아").
배경 그림(Gemini)에는 픽업대가 따로 없어서, 포트와 오븐 사이 빈 카운터에 이 소품을 얹어 '음식이 나오는 자리'로 보이게 함.
1px 손그림 (규칙: 가구·소품은 Python 도트). 빛은 왼쪽 위, 외곽선은 같은 계열 진한 색. 기준점 = 아래 가운데에서 5px 위 (CounterSprite).
결과: Assets/Resources/Sprites/Counter/pickup_mat.png (44×16)
사용: python3 tools/design/pickup_mat_px.py
"""
from PIL import Image

W, H = 44, 16
im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); p = im.load()
RED, RED_D, CREAM, CREAM_D, EDGE = (214, 92, 82, 255), (176, 66, 60, 255), (250, 240, 222, 255), (228, 212, 188, 255), (128, 52, 46, 255)
BRASS, BRASS_L, BRASS_D, INK = (226, 176, 72, 255), (250, 220, 130, 255), (160, 112, 44, 255), (96, 62, 30, 255)

# 깔개: 카운터 윗면에 놓인 납작한 천 (3/4 시점 → 가로 36 × 세로 7), 2px 체크
x0, y0, mw, mh = 1, 6, 34, 7
for y in range(mh):
    for x in range(mw):
        if (x in (0, mw - 1) and y in (0, mh - 1)): continue                    # 모서리 둥글게
        edge = x in (0, mw - 1) or y in (0, mh - 1)
        check = ((x - 1) // 2 + (y - 1) // 2) % 2 == 0
        c = EDGE if edge else (RED if check else CREAM)
        if not edge and y >= mh - 2: c = RED_D if check else CREAM_D              # 아래쪽은 살짝 어둡게
        p[x0 + x, y0 + y] = c

# 종: 깔개 오른쪽 끝 (호출 종 — 반구 + 꼭지 + 받침)
bx, by = 36, 3
dome = ["..kk..", ".kLLk.", "kLBBBk", "kBBBDk", "kBBDDk", "kkkkkk", ".kDDk."]
for j, row in enumerate(dome):
    for i, ch in enumerate(row):
        if ch == '.': continue
        p[bx + i, by + j + 2] = {'k': INK, 'L': BRASS_L, 'B': BRASS, 'D': BRASS_D}[ch]
p[bx + 2, by] = INK; p[bx + 3, by] = INK; p[bx + 2, by + 1] = BRASS_L; p[bx + 3, by + 1] = BRASS   # 꼭지
im.save('Assets/Resources/Sprites/Counter/pickup_mat.png'); print('ok', im.size)
