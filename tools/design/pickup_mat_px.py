"""v6 '마을 속 카페' 픽업대 표시: 빈 카운터 위에 놓는 나무 쟁반 + 호출 종.
- 2026-11-11 (사용자 "픽업대처럼 안 생긴 것 같아"): 체크 깔개 + 작은 종.
- 2026-11-19 다듬기: 깔개가 한 줄 천처럼 얇아 음식이 그 위에 떠 보였고 종은 작은 병 같았음 → 나무 쟁반 + 놋쇠 종.
  처음 보는 검토자 1회(6점): 다리 때문에 작은 벤치 같음 · 쿠키가 밝은 윗면에 묻힘 · 종이 원뿔 · 그림자 없음 →
  다리 없앰 · 윗면을 진한 호두색 + 2px 올린 테(왼쪽 위 밝은 줄) · 둥근 종을 받침판째 쟁반 오른쪽 끝에 붙임 · 오른쪽 아래 그림자.
  2회(7점, '여기서 멈추고 보여 주기'): 앞 테 한 단계 밝게 · 종 받침판 한 단계 어둡게.
배경 그림(Gemini)에는 픽업대가 따로 없어서, 포트와 오븐 사이 빈 카운터에 이 소품을 얹어 '음식이 나오는 자리'로 보이게 함.
1px 손그림 (규칙: 가구·소품은 Python 도트). 빛은 왼쪽 위(윗면·왼쪽 밝게, 오른쪽·아래 어둡게), 외곽선은 같은 계열 진한 색(검정 아님).
기준점 = 아래 가운데에서 5px 위 (CounterSprite). 음식 아이콘 밑변은 그림 위에서 약 8줄째(CafeRoomView: 카운터 윗면 + 1) → 쟁반 윗면이 5~10줄.
결과: Assets/Resources/Sprites/Counter/pickup_mat.png (44×16) · 미리보기: python3 tools/design/v6_pickup_preview.py
사용: python3 tools/design/pickup_mat_px.py
"""
from PIL import Image

W, H = 44, 16
im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); p = im.load()
OUT = (92, 56, 34, 255)                                   # 나무 외곽선 (진한 갈색, 검정 아님)
RIM_L, RIM, RIM_D = (226, 178, 118, 255), (196, 140, 86, 255), (172, 118, 72, 255)   # 앞 테는 한 단계 밝게 (검토 2회: 진한 초콜릿 바 같음)   # 테: 빛 받는 왼쪽 위 → 그늘 진 오른쪽 아래
IN, IN_D, GRAIN = (140, 90, 54, 255), (122, 78, 46, 255), (156, 104, 64, 255)       # 안쪽 바닥: 쿠키(밝은 금색)보다 두 단계 어둡게
SHADOW = (90, 66, 50, 60)                                 # 카운터 색을 어둡게 하는 반투명 그림자 (오른쪽 아래)
BR_K, BR_D, BR, BR_L, BR_W = (120, 82, 34, 255), (176, 124, 46, 255), (222, 170, 66, 255), (246, 212, 120, 255), (255, 246, 210, 255)
PL, PL_D = (128, 88, 40, 255), (100, 68, 30, 255)        # 종 받침판 (놋쇠보다 한 단계 어둡게)


def px(x, y, c):
    if 0 <= x < W and 0 <= y < H: p[x, y] = c


def shade(x, y):
    if 0 <= x < W and 0 <= y < H and p[x, y][3] == 0: p[x, y] = SHADOW


# 쟁반: x 1..32, y 6..12. 바깥 외곽선 → 2px 테 → 안쪽 바닥 (음식은 안쪽 바닥 가운데에 앉음)
L, Rr, T, B = 1, 32, 6, 12
for y in range(T, B + 1):
    for x in range(L, Rr + 1):
        if y in (T, B) and x in (L, Rr): continue
        if x in (L, Rr) or y in (T, B): c = OUT
        elif y == T + 1 or x == L + 1: c = RIM_L                   # 왼쪽·뒤 테 윗줄 = 빛
        elif y == B - 1 or x == Rr - 1: c = RIM_D                  # 앞·오른쪽 테 = 그늘
        elif y == T + 2 or x == L + 2 or x == Rr - 2: c = RIM      # 테 두께 둘째 줄
        else: c = IN_D if y == B - 2 else IN                         # 안쪽 바닥 (앞쪽이 조금 더 어둡게 — 테 그늘)
        px(x, y, c)
for x in range(L + 5, Rr - 4):                                  # 안쪽 바닥 나뭇결 한 줄
    if x % 7 not in (0, 1): px(x, T + 4, GRAIN)

# 종: 받침판 x 31..41 (쟁반 오른쪽 끝에 겹쳐 하나로 보이게), 반구 x 32..40
bx = 32
dome = ["..kkkkk..", ".kLWLBBk.", "kLWBBBBDk", "kLBBBBBDk", "kBBBBBDDk", "kkkkkkkkk"]
for j, row in enumerate(dome):
    for i, ch in enumerate(row):
        if ch != '.': px(bx + i, 5 + j, {'k': BR_K, 'L': BR_L, 'W': BR_W, 'B': BR, 'D': BR_D}[ch])
for i in range(11):                                             # 받침판 두 줄
    px(31 + i, 11, PL_D if i in (0, 10) else PL)
    px(31 + i, 12, PL_D)
for (x, y, c) in ((35, 3, BR_K), (36, 3, BR_K), (35, 4, BR_L), (36, 4, BR_D)):   # 2×2 누름 꼭지
    px(x, y, c)

# 그림자: 오른쪽 아래로 한 줄 (쟁반·받침판 밑과 오른쪽)
for x in range(L + 1, 43): shade(x, B + 1)
for y in range(T + 1, B + 2): shade(Rr + 1, y) if p[Rr + 1, y][3] == 0 else None
for y in range(11, 14): shade(42, y)
im.save('Assets/Resources/Sprites/Counter/pickup_mat.png'); print('ok', im.size)
