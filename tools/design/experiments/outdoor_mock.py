"""탑다운 카페 + 바깥(테라스·정원·가장자리 자연) 미리보기 — 2026-11-04 실험 (사용자: 야외 섬 같은 느낌 참고).
지금 게임 그림(room_td_7x10·가구·손님·사장님)은 그대로 쓰고, 둘레 자연만 절차적으로 그린다.
사용: python3 tools/design/experiments/outdoor_mock.py <out.png> [배율=3]
"""
import json, random, sys
from PIL import Image, ImageDraw

R = 'Assets/Resources/'
OUT = sys.argv[1] if len(sys.argv) > 1 else 'outdoor_mock.png'
SCALE = int(sys.argv[2]) if len(sys.argv) > 2 else 3
rnd = random.Random(7)
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (1, 3, 5))

L = json.load(open(R + 'Data/sprite_layout.json')); piv = {p['id']: p for p in L['furniture']}
CW, CD, WALL_H, SIDE = L['cellW'], L['cellD'], L['wallH'], 6

room = Image.open(R + 'Sprites/Room/room_td_7x10.png').convert('RGBA')
MARGIN, TOPBAND = 48, 64
W = room.width + MARGIN * 2                    # 444
H = round(W * 16 / 9)                          # 세로 화면 비율 (9:16)
RX, RY = MARGIN, TOPBAND
TERR_Y = RY + room.height                      # 테라스 시작
TERR_H = 4 * CD
im = Image.new('RGBA', (W, H), (0, 0, 0, 255))
d = ImageDraw.Draw(im)

# ---------------------------------------------------------------- 팔레트
G1, G2, G3, GD = hx('#8CC56A'), hx('#7DB85E'), hx('#9DD27A'), hx('#5E9A4A')   # 풀
LEAF_D, LEAF_M, LEAF_L, LEAF_O = hx('#3F7F3C'), hx('#5FA350'), hx('#8CCB68'), hx('#284F2A')
TRUNK, TRUNK_D = hx('#8A5A3B'), hx('#5E3B26')
PATH, PATH2, PATH_G = hx('#EAD9AE'), hx('#DCC793'), hx('#C2AC78')
WATER, WATER_D, WATER_L, ROCK, ROCK_D = hx('#7CC3E0'), hx('#4E95B8'), hx('#D6F0F8'), hx('#C9C3B5'), hx('#8F8778')
DECK, DECK2, DECK_E = hx('#D9AE78'), hx('#C69760'), hx('#8A5A3B')
ROOF, ROOF2, ROOF_D = hx('#C8664A'), hx('#B25540'), hx('#7A3A2C')
INK = hx('#3B2A22')
FLOWERS = [hx('#F4A3B4'), hx('#FFD45E'), hx('#FFFFFF'), hx('#E07A5F'), hx('#B9A3F0')]
SHADOW = (40, 70, 40, 70)


def px(x, y, c):
    if 0 <= x < W and 0 <= y < H: im.putpixel((x, y), c + (255,) if len(c) == 3 else c)


def blob(cx, cy, r, col, ry=None):
    ry = ry or r
    d.ellipse([cx - r, cy - ry, cx + r, cy + ry], fill=col)


def shadow(cx, cy, rx, ry):
    sh = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=SHADOW)
    im.alpha_composite(sh)


# ---------------------------------------------------------------- 풀밭 (6px 덩어리 + 풀 포기)
for y in range(0, H, 6):
    for x in range(0, W, 6):
        c = rnd.choice([G1, G1, G1, G2, G3])
        d.rectangle([x, y, x + 5, y + 5], fill=c)
for _ in range(W * H // 140):
    x, y = rnd.randrange(W), rnd.randrange(H)
    px(x, y, GD); px(x + 1, y - 1, GD); px(x + 2, y, GD)
for _ in range(W * H // 900):
    x, y = rnd.randrange(W), rnd.randrange(H)
    c = rnd.choice(FLOWERS); px(x, y, c); px(x + 1, y, c); px(x, y + 1, c); px(x + 1, y + 1, hx('#F7D46A') if c != hx('#FFD45E') else c)

# ---------------------------------------------------------------- 정원 길 (입구 발매트 아래로)
MAT_X = RX + SIDE + 3 * CW + CW // 2           # 발매트 가운데 x
path_top = TERR_Y + TERR_H
def path_x(y):                                  # 살짝 구불구불
    t = (y - path_top) / max(1, H - path_top)
    return MAT_X + int(26 * (t ** 1.4)) - int(10 * t)
y = path_top
while y < H:
    cx = path_x(y)
    for col in range(-2, 2):
        w = 13 + rnd.randrange(4)
        x0 = cx + col * 14 + rnd.randrange(-2, 3)
        h = 10 + rnd.randrange(4)
        d.rectangle([x0, y, x0 + w - 2, y + h - 2], fill=rnd.choice([PATH, PATH, PATH2]), outline=PATH_G)
    y += 12

# ---------------------------------------------------------------- 나무·덤불
objs = []   # (정렬 y, 그리기 함수)


def tree(cx, by, size=1.0):
    def draw():
        r = int(20 * size)
        shadow(cx + 3, by + 2, int(r * 0.9), int(r * 0.35))
        d.rectangle([cx - 3, by - int(14 * size), cx + 3, by], fill=TRUNK, outline=TRUNK_D)
        top = by - int(14 * size) - int(r * 0.8)
        blob(cx, top, r + 1, LEAF_O)
        blob(cx - r // 2, top + r // 4, int(r * 0.7) + 1, LEAF_O)
        blob(cx + r // 2, top + r // 4, int(r * 0.7) + 1, LEAF_O)
        blob(cx, top, r, LEAF_D)
        blob(cx - r // 2, top + r // 4, int(r * 0.7), LEAF_D)
        blob(cx + r // 2, top + r // 4, int(r * 0.7), LEAF_D)
        blob(cx - 2, top - 3, int(r * 0.75), LEAF_M)
        blob(cx - r // 2, top + 1, int(r * 0.45), LEAF_M)
        blob(cx - r // 3, top - r // 3, int(r * 0.35), LEAF_L)
        for _ in range(int(6 * size)):
            a, b = rnd.randrange(-r + 4, r - 4), rnd.randrange(-r + 4, r // 2)
            px(cx + a, top + b, LEAF_L); px(cx + a + 1, top + b, LEAF_L)
    objs.append((by, draw))


def bush(cx, by, r=9, flowers=True):
    def draw():
        shadow(cx + 2, by + 1, r, r // 3)
        blob(cx, by - r + 2, r + 1, LEAF_O, r - 1)
        blob(cx, by - r + 2, r, LEAF_D, r - 2)
        blob(cx - 2, by - r, int(r * 0.65), LEAF_M, int(r * 0.5))
        if flowers:
            c = rnd.choice(FLOWERS)
            for _ in range(4):
                a, b = rnd.randrange(-r + 3, r - 3), rnd.randrange(-r, 0)
                d.rectangle([cx + a, by - r + 2 + b // 2, cx + a + 1, by - r + 3 + b // 2], fill=c)
    objs.append((by, draw))


def pond(cx, cy, rx, ry):
    def draw():
        for i in range(0, 360, 22):
            import math
            x = cx + int((rx + 3) * math.cos(math.radians(i))); y = cy + int((ry + 2) * math.sin(math.radians(i)))
            blob(x, y, 4, ROCK_D, 3); blob(x - 1, y - 1, 3, ROCK, 2)
        blob(cx, cy, rx, WATER_D, ry)
        blob(cx, cy + 1, rx - 2, WATER, ry - 2)
        for (a, b, w) in [(-10, -4, 8), (4, 2, 6), (-2, 6, 5)]:
            d.line([cx + a, cy + b, cx + a + w, cy + b], fill=WATER_L)
        blob(cx + rx // 3, cy - 2, 4, hx('#5FA350'), 2); px(cx + rx // 3, cy - 3, hx('#F4A3B4'))   # 연잎
    objs.append((cy - ry, draw))


def sign(cx, by):
    def draw():
        shadow(cx, by + 1, 12, 3)
        d.polygon([(cx - 11, by), (cx - 7, by - 26), (cx + 7, by - 26), (cx + 11, by)], fill=hx('#A8743F'), outline=INK)
        d.rectangle([cx - 7, by - 23, cx + 7, by - 7], fill=hx('#3F5A48'), outline=INK)
        # 칠판에 커피잔 그림 (글자 없이)
        d.rectangle([cx - 4, by - 18, cx + 2, by - 12], fill=hx('#F4F1EA'))
        d.rectangle([cx + 3, by - 17, cx + 4, by - 14], fill=hx('#F4F1EA'))
        for i in range(3): px(cx - 3 + i * 2, by - 21 + (i % 2), hx('#F4F1EA'))
    objs.append((by, draw))


def lamp(cx, by):
    def draw():
        shadow(cx, by + 1, 5, 2)
        d.rectangle([cx - 1, by - 34, cx + 1, by], fill=hx('#4A4048'))
        d.rectangle([cx - 4, by - 42, cx + 4, by - 34], fill=hx('#FFE9A8'), outline=hx('#4A4048'))
        d.rectangle([cx - 5, by - 44, cx + 5, by - 42], fill=hx('#4A4048'))
    objs.append((by, draw))


def mailbox(cx, by):
    def draw():
        shadow(cx, by + 1, 6, 2)
        d.rectangle([cx - 1, by - 14, cx + 1, by], fill=TRUNK_D)
        d.rounded_rectangle([cx - 6, by - 24, cx + 6, by - 14], radius=3, fill=hx('#E07A5F'), outline=INK)
        d.rectangle([cx + 5, by - 24, cx + 7, by - 20], fill=hx('#FFD45E'))
    objs.append((by, draw))


# 뒤쪽 숲 띠 (지붕 뒤)
for i, x in enumerate(range(-6, W + 20, 30)):
    tree(x + rnd.randrange(-5, 6), TOPBAND - 4 + rnd.randrange(-6, 4), 1.05 + rnd.random() * 0.2)
# 양옆 (카페 옆) — 가장자리에 반쯤 걸치게
for y in range(TOPBAND + 70, TERR_Y + 30, 64):
    tree(10 + rnd.randrange(-4, 6), y + rnd.randrange(-6, 6), 0.85 + rnd.random() * 0.2)
    tree(W - 10 + rnd.randrange(-6, 4), y + 32 + rnd.randrange(-6, 6), 0.85 + rnd.random() * 0.2)
for y in range(TOPBAND + 100, TERR_Y, 64):
    bush(36, y, 7); bush(W - 36, y + 30, 7)
# 정원
pond(78, path_top + 120, 40, 20)
tree(30, H - 40, 1.15); tree(W - 40, H - 30, 1.2); tree(W - 70, path_top + 150, 0.95)
tree(120, H - 8, 1.0); tree(W - 140, H + 4, 1.0)
bush(MAT_X - 46, path_top + 30, 8); bush(MAT_X + 54, path_top + 34, 9)
bush(170, path_top + 190, 8); bush(W - 100, path_top + 80, 10); bush(18, path_top + 60, 9)
sign(MAT_X + 44, path_top + 78)
lamp(MAT_X - 30, path_top + 108); lamp(MAT_X + 70, path_top + 168)
mailbox(MAT_X - 40, path_top + 18)

for _, f in sorted([o for o in objs if o[0] < TERR_Y], key=lambda o: o[0]): f()

# ---------------------------------------------------------------- 지붕 처마 + 카페 방
d.rectangle([RX - 6, RY - 14, RX + room.width + 5, RY + 1], fill=ROOF_D)
for x in range(RX - 6, RX + room.width + 6, 8):
    d.rectangle([x, RY - 13, x + 6, RY - 2], fill=ROOF if (x // 8) % 2 else ROOF2)
d.line([RX - 6, RY - 14, RX + room.width + 5, RY - 14], fill=INK)
im.alpha_composite(room, (RX, RY))


def put(path, cx, cy, pvx, pvy, flip=False):
    sp = Image.open(R + 'Sprites/' + path + '.png').convert('RGBA')
    if flip: sp = sp.transpose(Image.FLIP_LEFT_RIGHT); pvx = sp.width - pvx
    im.alpha_composite(sp, (int(round(cx - pvx)), int(round(cy - (sp.height - pvy)))))


def cell(x, y):  # 카페 바닥 칸 → 그림 좌표 (칸 바닥 가운데)
    return RX + SIDE + x * CW + CW // 2, RY + WALL_H + y * CD + CD // 2


items = []
def furn(fid, x, y, order=0): items.append((y * 10 + order, 'f', fid, cell(x, y)))
for (tx, ty) in [(1, 3), (4, 3), (1, 7)]:
    furn('table_wide', tx, ty, 2); furn('basic_chair_py', tx, ty - 1); furn('basic_chair_py', tx + 1, ty - 1)
furn('basic_chair_px', 0, 7); furn('basic_chair_mx', 3, 7); furn('flower_vase', 1, 3, 3)
for fid, x, y in [('monstera', 0, 0), ('bookshelf', 6, 0), ('wildflower', 6, 5), ('fireplace', 6, 8), ('white_rug', 3, 5)]:
    furn(fid, x, y, -700 if piv[fid]['flat'] else 0)
for (x, y), g in [((1, 2), 'rabbit_a'), ((2, 2), 'cat_a'), ((4, 2), 'dog_a'), ((0, 7), 'owl_c'), ((1, 6), 'penguin_a')]:
    items.append((y * 10 + 5, 'g', g, cell(x, y)))
for _, k, i, (cx, cy) in sorted(items, key=lambda t: t[0]):
    if k == 'f': p = piv[i]; put('Furniture/' + i, cx, cy, p['x'], p['y'])
    else: put('Guests/' + i, cx, cy - 12, 24, 1)
for wid, x in [('menu_board', 1), ('small_window', 3), ('wall_clock', 5)]:
    p = piv[wid + '_W']; put('Furniture/' + wid + '_W', RX + SIDE + x * CW + CW // 2, RY + WALL_H, p['x'], p['y'])

# ---------------------------------------------------------------- 테라스 (데크 + 울타리 + 파라솔 테이블)
TX0, TX1 = RX - 30, RX + room.width + 29
d.rectangle([TX0, TERR_Y, TX1, TERR_Y + TERR_H], fill=DECK)
for x in range(TX0, TX1, 12): d.line([x, TERR_Y, x, TERR_Y + TERR_H], fill=DECK2)
d.rectangle([TX0, TERR_Y + TERR_H, TX1, TERR_Y + TERR_H + 4], fill=DECK_E)
# 계단 (길로 내려감)
for i in range(3):
    d.rectangle([MAT_X - 22 + i * 2, TERR_Y + TERR_H + i * 3, MAT_X + 21 - i * 2, TERR_Y + TERR_H + i * 3 + 3], fill=DECK if i % 2 == 0 else DECK2, outline=DECK_E)
# 울타리 (양옆, 계단 자리 비움)
for x in range(TX0, TX1 + 1, 10):
    if abs(x - MAT_X) < 30: continue
    d.rectangle([x, TERR_Y + TERR_H - 14, x + 3, TERR_Y + TERR_H], fill=hx('#F4E6CC'), outline=DECK_E)
for (a, b) in [(TX0, MAT_X - 30), (MAT_X + 30, TX1 + 3)]:
    d.rectangle([a, TERR_Y + TERR_H - 11, b, TERR_Y + TERR_H - 9], fill=hx('#F4E6CC'), outline=DECK_E)
# 화분 상자 (테라스 위 가장자리)
for x0 in (TX0 + 4, TX1 - 40):
    d.rectangle([x0, TERR_Y + 4, x0 + 36, TERR_Y + 12], fill=hx('#A8743F'), outline=INK)
    for i in range(6):
        c = FLOWERS[(i + x0) % len(FLOWERS)]
        blob(x0 + 4 + i * 6, TERR_Y + 3, 3, LEAF_M); d.rectangle([x0 + 3 + i * 6, TERR_Y, x0 + 5 + i * 6, TERR_Y + 2], fill=c)


def parasol_table(cx, by, guests, stripe):
    shadow(cx + 6, by - 4, 26, 9)
    put('Furniture/basic_chair_px', cx - 22, by - 2, piv['basic_chair_px']['x'], piv['basic_chair_px']['y'])
    put('Furniture/basic_chair_mx', cx + 22, by - 2, piv['basic_chair_mx']['x'], piv['basic_chair_mx']['y'])
    for gx, g, flip in guests:
        put('Guests/' + g, cx + gx, by - 14, 24, 1)
    # 둥근 테이블
    blob(cx, by - 12, 13, INK, 7); blob(cx, by - 13, 12, hx('#F4F1EA'), 6)
    d.rectangle([cx - 2, by - 7, cx + 2, by], fill=hx('#8F8778'))
    # 파라솔
    d.rectangle([cx - 1, by - 52, cx + 1, by - 12], fill=hx('#6B4A2E'))
    top = by - 58
    d.pieslice([cx - 30, top - 13, cx + 30, top + 13], 180, 360, fill=INK)
    for i in range(6):
        a0 = 180 + i * 30
        d.pieslice([cx - 29, top - 12, cx + 29, top + 12], a0, a0 + 30, fill=stripe if i % 2 == 0 else hx('#F4F1EA'))
    d.rectangle([cx - 29, top, cx + 29, top + 2], fill=stripe)
    for i in range(-28, 29, 8): d.rectangle([cx + i, top + 2, cx + i + 3, top + 4], fill=stripe)
    d.rectangle([cx - 2, top - 15, cx + 2, top - 12], fill=INK)


parasol_table(RX + 70, TERR_Y + 66, [(-22, 'dog_b', False), (22, 'cat_b', False)], hx('#E07A5F'))
parasol_table(RX + room.width - 66, TERR_Y + 66, [(-22, 'owl_a', False)], hx('#6EB7D8'))

# 사장님 (앞 데크 카운터 옆, 왼쪽을 봄) — 지금은 배달 가는 중처럼 테이블 쪽으로
put('Owner/owner_base', RX + SIDE + CW + 34, RY + WALL_H + 10 * CD + 12, 24, 1)

# 나머지 정원 물건 (테라스보다 앞)
for _, f in sorted([o for o in objs if o[0] >= TERR_Y], key=lambda o: o[0]): f()
# 길 위를 걸어오는 손님 둘
put('Guests/hedgehog_a', path_x(path_top + 60), path_top + 70, 24, 1)
put('Guests/bear_b', path_x(path_top + 150) + 6, path_top + 158, 24, 1)

im.convert('RGB').resize((W * SCALE, H * SCALE), Image.NEAREST).save(OUT)
print('saved', OUT, W, H)
