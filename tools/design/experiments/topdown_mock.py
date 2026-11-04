"""실험: 3/4 탑다운(위에서 비스듬히, 스타듀밸리식) 세로 긴 카페 미리보기.
같은 복셀 모델(furniture_px)을 쿼터뷰 대신 '윗면 + 앞면'으로 그려 본다. 칸 하나 = 가로 48px × 깊이 24px(윗면은 반만 보임).
사용: 저장소 루트에서 python3 tools/design/experiments/topdown_mock.py <out.png>
"""
import os, sys
sys.path.insert(0, 'tools/design')
from PIL import Image, ImageDraw, ImageFont
import furniture_px as fp
import decor_px as dp

C = 6                      # 복셀 한 개 가로 6px
TOP, FRONT = 3, 3          # 윗면 3px(눕혀 보임), 높이도 복셀당 3px (쿼터뷰 그림과 같은 비율)
INK = fp.INK

def render_td(vox, w=8 * C + 8, h=8 * TOP + 22 * FRONT + 8):
    """복셀을 위에서 비스듬히: y가 커질수록(앞) 화면 아래, z가 클수록 위. 윗면 밝게, 앞면 기본, 옆면 없음."""
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); p = im.load()
    oy = h - 8 * TOP - 4       # 칸 맨 앞 바닥선
    for (x, y, z) in sorted(vox, key=lambda v: (v[1], v[2])):
        col = vox[(x, y, z)]
        sx = 4 + x * C; sy = oy - (7 - y) * TOP - z * FRONT
        if (x, y, z + 1) not in vox:
            for i in range(C):
                for j in range(TOP):
                    X, Y = sx + i, sy - TOP + j
                    if 0 <= X < w and 0 <= Y < h: p[X, Y] = fp.tone(col, 1) + (255,)
        if (x, y + 1, z) not in vox:
            for i in range(C):
                for j in range(FRONT):
                    X, Y = sx + i, sy + j
                    if 0 <= X < w and 0 <= Y < h: p[X, Y] = (fp.tone(col, -1) if i in (0, C - 1) and False else col) + (255,)
    # 같은 계열 외곽선
    snap = im.copy().load()
    for y in range(h):
        for x in range(w):
            if snap[x, y][3]: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + dx, y + dy
                if 0 <= X < w and 0 <= Y < h and snap[X, Y][3]:
                    p[x, y] = fp.mix(snap[X, Y][:3], INK, .55) + (255,); break
    return im, (4 + 4 * C, oy)    # 기준점 = 칸 바닥 가운데 아래

MODELS = dict((fid, f) for fid, _, _, f in fp.MODELS)
def sprite(fid):
    if fid == 'table': return render_td(fp.cafe_table())
    if fid == 'stool': return render_td(dp.wood_stool())
    if fid == 'chair_back': return render_td(MODELS['basic_chair']())          # 등받이가 뒤(벽 쪽)
    return render_td(MODELS[fid]())

COLS, ROWS = 7, 15            # 가로 7칸 × 깊이 15칸 (세로로 긴 카페)
CW, CD = 8 * C, 8 * TOP       # 칸 한 개 화면 크기 48 × 24
WALL = 40                     # 뒷벽 높이(px, 얇게)
W0, H0 = COLS * CW, WALL + ROWS * CD + 30
room = Image.new('RGBA', (W0, H0), (0, 0, 0, 0)); d = ImageDraw.Draw(room)
# 뒷벽: 크림 벽 + 징두리 + 창문 2 + 전구 줄
d.rectangle([0, 0, W0, WALL], fill=(246, 227, 198)); d.rectangle([0, WALL - 10, W0, WALL], fill=(200, 146, 92)); d.line([0, WALL - 10, W0, WALL - 10], fill=(168, 116, 63))
for wx in (60, 230):
    d.rectangle([wx, 6, wx + 50, 26], fill=(205, 235, 245), outline=(138, 90, 59), width=2); d.line([wx + 25, 6, wx + 25, 26], fill=(138, 90, 59), width=2)
for i in range(0, W0, 14): d.point((i, 3), fill=(255, 212, 94) if (i // 14) % 2 else (255, 159, 90))
# 바닥 체크 타일
for r in range(ROWS):
    for c in range(COLS):
        col = (243, 226, 196) if (r + c) % 2 == 0 else (235, 213, 176)
        x0, y0 = c * CW, WALL + r * CD; d.rectangle([x0, y0, x0 + CW - 1, y0 + CD - 1], fill=col)
        d.line([x0, y0, x0 + CW, y0], fill=(217, 191, 148))
d.rectangle([0, WALL + ROWS * CD, W0, WALL + ROWS * CD + 8], fill=(138, 90, 59))
# 입구(아래 가운데) 발매트
mx = 3 * CW; d.rectangle([mx + 6, WALL + ROWS * CD - 2, mx + CW - 6, WALL + ROWS * CD + 18], fill=(194, 90, 74), outline=(232, 194, 122), width=2)

def place(img, sp, c, r):
    im, (px, py) = sp
    img.alpha_composite(im, (int(c * CW + CW / 2 - px), int(WALL + (r + 1) * CD - py)))
G = lambda gid: Image.open(f'Assets/Resources/Sprites/Guests/{gid}.png').convert('RGBA')
items = []   # (깊이 r, 순서, 그리기)
def add_set(c, r, guests):
    # 2인 세트: 테이블 뒤(벽 쪽) 의자 2개, 손님은 앞(화면)을 봄
    for i, gc in enumerate((c, c + 1)):
        items.append((r - 1, 0, ('f', 'chair_back', gc, r - 1)))
        if guests[i]: items.append((r - 1, 1, ('g', guests[i], gc, r - 1)))
    items.append((r, 0, ('f', 'table', c, r))); items.append((r, 0, ('f', 'table', c + 1, r)))
add_set(1, 3, ['rabbit_a', 'cat_a']); add_set(4, 3, ['dog_a', None])
add_set(1, 7, ['owl_c', 'hedgehog_c']); add_set(4, 7, [None, 'bear_b'])
add_set(1, 11, ['penguin_a', None])
for fid, c, r in [('monstera', 0, 1), ('bookshelf', 6, 1), ('wildflower', 6, 6), ('gramophone', 0, 9), ('fireplace', 6, 10), ('fruit_basket', 6, 13)]:
    items.append((r, 0, ('f', fid, c, r)))
cache = {}
for _, _, it in sorted(items, key=lambda t: (t[0], t[1])):
    kind, fid, c, r = it
    if kind == 'f':
        if fid not in cache: cache[fid] = sprite(fid)
        place(room, cache[fid], c, r)
    else:
        g = G(fid); room.alpha_composite(g, (int(c * CW + CW / 2 - 24), int(WALL + (r + 1) * CD - 46)))
# 사장님: 서빙하러 걸어가는 중 (쟁반)
own = Image.open('Assets/Resources/Sprites/Owner/owner_base.png').convert('RGBA')
room.alpha_composite(own, (int(4 * CW + 6), int(WALL + 10 * CD - own.height + 8)))

# ---- 전체 화면 (1080×1920): 위 HUD, 가운데 카페(폭에 맞춤), 아래 카운터
W, H = 1080, 1920
scr = Image.new('RGBA', (W, H), (250, 243, 232, 255)); sd = ImageDraw.Draw(scr)
F = ImageFont.truetype('Assets/Resources/Fonts/Galmuri11-Bold.ttf', 36)
top = int(H * 0.09); bottom = int(H * 0.17)
sd.rectangle([0, 0, W, top], fill=(232, 220, 200)); sd.text((W / 2, top / 2), 'HUD (코인 · 손님 · 버튼)', font=F, fill=(59, 42, 32), anchor='mm')
k = (W - 20) / W0
big = room.resize((int(W0 * k), int(H0 * k)), Image.NEAREST)
avail = H - top - bottom
scr.alpha_composite(big.crop((0, 0, big.width, min(big.height, avail))), (10, top))
sd.rectangle([0, H - bottom, W, H], fill=(205, 170, 125)); sd.text((W / 2, H - bottom / 2), '카운터 (주문표 · 기구) · 가구 바', font=F, fill=(80, 55, 35), anchor='mm')
if big.height > avail: sd.text((W - 30, H - bottom - 30), '▼ 끌어서 더 보기', font=F, fill=(59, 42, 32), anchor='rm')
scr.save(sys.argv[1])
print('room', room.size, 'scale', round(k, 2), 'visible rows', round(avail / (CD * k), 1))
