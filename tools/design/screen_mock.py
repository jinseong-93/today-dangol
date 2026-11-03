"""쿼터뷰 방 화면 미리보기 — Unity GameGui/CafeRoomView와 같은 배치 수치·도트 조각·Galmuri 폰트로 흉내낸다.
(IMGUI 글자 렌더링과 세부 위치는 조금 다를 수 있음) 사용: 저장소 루트에서 python3 tools/design/screen_mock.py <out.png>
"""
import json, sys
from PIL import Image, ImageDraw, ImageFont
R = 'Assets/Resources/'
W, H = 1080, 1920
UNIT = 12 * max(1, round(H / 720)); SMALL = max(12, UNIT - 12)
FR = R + 'Fonts/Galmuri11.ttf'; FBR = R + 'Fonts/Galmuri11-Bold.ttf'
F = ImageFont.truetype(FR, SMALL); FL = ImageFont.truetype(FR, UNIT); FB = ImageFont.truetype(FBR, UNIT); FBS = ImageFont.truetype(FBR, SMALL)
INK = (59, 42, 32); BG = (250, 243, 232, 255)
K = max(2, round(W / 360))
img = Image.new('RGBA', (W, H), BG); d = ImageDraw.Draw(img)
ui = lambda n: Image.open(R + 'Sprites/UI/' + n + '.png').convert('RGBA')
icon = lambda n: Image.open(R + 'Sprites/Icons/' + n + '.png').convert('RGBA')

def tinted(im, c):
    px = im.load(); out = im.copy(); po = out.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]; po[x, y] = (r * c[0] // 255, g * c[1] // 255, b * c[2] // 255, a)
    return out

def nine(name, sl, rect, k=K, tint=None):
    x, y, w, h = [round(v) for v in rect]; im = ui(name)
    if tint: im = tinted(im, tint)
    dd = min(sl * k, w // 2, h // 2); TW, TH = im.size
    xs = [(0, sl, x, x + dd), (sl, TW - sl, x + dd, x + w - dd), (TW - sl, TW, x + w - dd, x + w)]
    ys = [(0, sl, y, y + dd), (sl, TH - sl, y + dd, y + h - dd), (TH - sl, TH, y + h - dd, y + h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if dx1 > dx0 and dy1 > dy0:
                img.alpha_composite(im.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST), (dx0, dy0))

def wood(rect, k=K):
    nine('ui_wood', 6, rect, k); i = 5 * k
    return (rect[0] + i, rect[1] + i, rect[2] - 2 * i, rect[3] - 2 * i)

def paper(rect, tint=None, k=K): nine('ui_paper', 3, rect, k, tint)

def button(rect, text, col, enabled=True, font=FB):
    nine('ui_button', 5, rect, K, col if enabled else (199, 191, 184))
    x, y, w, h = rect; cy = y + (h - 3 * K) / 2
    d.text((x + w / 2, cy + K), text, font=font, fill=(59, 42, 32), anchor='mm')
    d.text((x + w / 2, cy), text, font=font, fill=(255, 255, 255) if enabled else (255, 255, 255), anchor='mm')

def put_icon(n, x, y, k):
    t = icon(n).resize((16 * k, 16 * k), Image.NEAREST); img.alpha_composite(t, (round(x), round(y)))

pad = W * 0.03
# HUD
def chip(rect, ic, text):
    inner = wood(rect, max(1, K - 1)); k = max(1, int(rect[3] * 0.7 // 16))
    put_icon(ic, inner[0] + 2, rect[1] + rect[3] / 2 - 8 * k, k)
    d.text((inner[0] + 16 * k + 16, rect[1] + rect[3] / 2), text, font=FB, fill=INK, anchor='lm')
ch = H * 0.05; gap = pad * 0.5; x = pad
chip((x, H * 0.012, W * 0.40, ch), 'hud_coin', '1,240'); x += W * 0.40 + gap
chip((x, H * 0.012, W * 0.24, ch), 'react_heart', '단골 2'); x += W * 0.24 + gap
chip((x, H * 0.012, W - pad - x, ch), 'hud_tool', '도구 Lv 2')
bw = (W - pad * 2 - pad * 0.5 * 4) / 5
for i, t in enumerate(['상점', '도감', '업그레이드', '확장', '디버그']):
    button((pad + i * (bw + pad * 0.5), H * 0.068, bw, H * 0.04), t, (217, 128, 77) if i == 3 else (115, 84, 64), font=ImageFont.truetype(FBR, SMALL))
# 방
L = json.load(open(R + 'Data/sprite_layout.json')); piv = {p['id']: (p['x'], p['y']) for p in L['furniture']}
bg = Image.open(R + 'Sprites/Room/room_bg.png'); k = W * 0.98 / bg.width
region = (W * 0.01, H * 0.11, W * 0.98, min(H * 0.6, bg.height * k + H * 0.03))
OX = region[0] + region[2] / 2 - (bg.width / 2 - L['roomPivotX']) * k; OY = region[1] + region[3] / 2 + (bg.height / 2 - L['roomPivotY']) * k
def put(spr, wx, wy, pvx, pvy):
    s = spr.resize((round(spr.width * k), round(spr.height * k)), Image.NEAREST); img.alpha_composite(s, (round(OX + (wx - pvx) * k), round(OY - (wy + (spr.height - pvy)) * k)))
put(bg, 0, 0, L['roomPivotX'], L['roomPivotY'])
cw, chh = L['cellHalfW'], L['cellHalfH']; cell = lambda x, y: ((x - y) * cw, -(x + y) * chh)
w2g = lambda wx, wy: (OX + wx * k, OY - wy * k)
ov = Image.new('RGBA', img.size, (0, 0, 0, 0)); od = ImageDraw.Draw(ov)
tables = [(2, 5), (5, 2)]
for i, (tx, ty) in enumerate(tables):
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            wx, wy = cell(tx + dx, ty + dy); X, Y = w2g(wx + L['floorOffsetX'], wy + L['floorOffsetY'])
            od.polygon([(X, Y - chh * k), (X + cw * k, Y), (X, Y + chh * k), (X - cw * k, Y)], fill=[(242, 140, 89, 77), (89, 153, 242, 77)][i])
img = Image.alpha_composite(img, ov); d = ImageDraw.Draw(img)
items = [(1, 4, 'monstera'), (3, 6, 'beanbag'), (1, 6, 'bookshelf'), (6, 1, 'gramophone'), (4, 3, 'shell_lamp'), (6, 3, 'cookie_stand'), (3, 4, 'wildflower'), (4, 1, 'curtain'), (6, 2, 'check_rug')]
dr = [(x + y - (10 if f.endswith('rug') else 0), 0, x, y, f) for x, y, f in items]
for (tx, ty), g in zip(tables, ['hedgehog_b', 'dog_a']): dr += [(tx + ty, -1, tx, ty, 'G:' + g), (tx + ty, 0, tx, ty, 'table')]
dr.append((16, -1, 8, 8, 'W:rabbit_a'))
for _, _, x, y, f in sorted(dr):
    wx, wy = cell(x, y)
    if f.startswith('G:'): put(Image.open(R + 'Sprites/Guests/' + f[2:] + '.png'), wx, wy + L['guestBackOffset'], 24, 1)
    elif f.startswith('W:'): put(Image.open(R + 'Sprites/Guests/' + f[2:] + '.png'), wx, wy, 24, 1)
    else: put(Image.open(R + 'Sprites/Furniture/' + f + '.png'), wx, wy, *piv[f])
bk = max(2, round(k))
def bubble(tip, ic):
    b = icon('bubble').resize((22 * bk, 20 * bk), Image.NEAREST); x = round(tip[0] - b.width / 2); y = round(tip[1] - b.height)
    img.alpha_composite(b, (x, y)); put_icon(ic, x + (b.width - 16 * bk) / 2, y + bk, bk)
head = lambda tx, ty: w2g(cell(tx, ty)[0], cell(tx, ty)[1] + L['guestBackOffset'] + 46)
bubble(head(5, 2), 'menu_coffee')
tip = head(2, 5); lines = ['고슴도치 가시', '“과자 가게 냄새가 났으면!”']
bw_ = max(d.textlength(t, font=F) for t in lines) + 24; bh_ = SMALL * 2 + 24
rx = max(region[0], tip[0] - bw_ / 2); ry = tip[1] - bh_ - 10
d.rectangle([rx - 2, ry - 2, rx + bw_ + 2, ry + bh_ + 2], fill=INK); d.rectangle([rx, ry, rx + bw_, ry + bh_], fill='white'); d.rectangle([tip[0] - 4, ry + bh_, tip[0] + 4, ry + bh_ + 8], fill=INK)
d.text((rx + 10, ry + 8), lines[0], font=FBS, fill=INK); d.text((rx + 10, ry + 12 + SMALL), lines[1], font=F, fill=INK)
fx, fy = w2g(*cell(8, 8)); tag = '토끼 책벌레 · 3초 뒤 자동 착석'; tw = d.textlength(tag, font=F) + 12
gw, gh = 40 * k, 46 * k; tx = min(fx + gw / 2 + 4, region[0] + region[2] - tw); ty = fy - gh * 0.45
d.rectangle([tx, ty, tx + tw, ty + SMALL + 8], fill=(255, 255, 255)); d.text((tx + 6, ty + 4 + SMALL / 2), tag, font=F, fill=INK, anchor='lm')
# 자리 힌트 줄
y = region[1] + region[3] + H * 0.008; lineH = H * 0.029
SEATS = [((242, 140, 89), '자리 1  고슴도치 가시 · 식사 중 12초  “과자 가게 냄새가 났으면!”'), ((89, 153, 242), '자리 2  강아지 보리 · 주문 기다림  “신나는 분위기가 좋아요!”'), ((120, 200, 110), '자리 3  -'), ((200, 110, 215), '자리 4  강아지 해랑 · 식사 중 25초  “시끌벅적한 게 좋아요!”')]
paper((pad, y, W - pad * 2, lineH * len(SEATS) + 4 * K)); y += 2 * K
for i, (c, t) in enumerate(SEATS):
    x0 = pad + 3 * K; d.rectangle([x0, y + 2, x0 + lineH * 0.35, y + lineH - 2], fill=c); d.text((x0 + lineH * 0.5, y + lineH / 2), t, font=F, fill=INK, anchor='lm'); y += lineH
y += 2 * K + H * 0.006
# 카운터
h = H * 0.12; inner = wood((pad, y, W - pad * 2, h))
ix, iy, iw, ih = inner; ownerW = ih * 0.95; counterH = ih * 0.32
own = Image.open(R + 'Sprites/Owner/owner_base.png'); ok_ = max(1, int((ih - counterH * 0.4) // own.height))
o = own.resize((own.width * ok_, own.height * ok_), Image.NEAREST)
oy = iy + ih - counterH * 0.6 - o.height; crop_top = max(0, iy - oy)
o = o.crop((0, int(crop_top), o.width, o.height)); img.alpha_composite(o, (int(ix + ownerW / 2 - o.width / 2), int(max(iy, oy))))
cx0 = ix - 2 * K; d.rectangle([cx0, iy + ih - counterH, cx0 + ownerW + 4 * K, iy + ih + 2 * K], fill=(168, 115, 64)); d.rectangle([cx0, iy + ih - counterH, cx0 + ownerW + 4 * K, iy + ih - counterH + 2 * K], fill=(230, 191, 143)); d.rectangle([cx0, iy + ih - counterH + 2 * K, cx0 + ownerW + 4 * K, iy + ih - counterH + 3 * K], fill=INK)
rx = ix + ownerW + 4 * K; rw = ix + iw - rx; rowH = ih * 0.36
d.text((rx, iy + rowH / 2), '주문', font=FB, fill=INK, anchor='lm')
ikk = max(1, int(rowH * 0.85 // 16)); ip = 16 * ikk
for i, m in enumerate(['menu_coffee', 'menu_cookie']):
    xx = rx + rw * 0.3 + i * (ip + 2 * K); yy = iy + rowH / 2 - ip / 2
    if i == 0: paper((xx - K, yy - K, ip + 2 * K, ip + 2 * K), (255, 217, 89), 1)
    put_icon(m, xx, yy, ikk)
button((rx, iy + rowH + K, rw, ih - rowH - 5 * K), '커피 · 탭해서 만들기', (224, 133, 84))
by = iy + ih - 3 * K; d.rectangle([rx, by, rx + rw, by + 3 * K], fill=INK); d.rectangle([rx + K, by + K, rx + rw - K, by + 2 * K], fill=(219, 204, 184)); d.rectangle([rx + K, by + K, rx + K + (rw - 2 * K) * 0.4, by + 2 * K], fill=(235, 140, 77))
# 가구 바
y = H - (H * 0.038 + H * 0.005 + H * 0.088) - H * 0.015
paper((pad, y, W - pad * 2, H * 0.038)); d.text((pad + 10 + K, y + H * 0.019), '가구를 눌러 효과를 보고 바닥에 놓아요 · 손님을 누르면 힌트를 다시 봐요', font=F, fill=INK, anchor='lm')
y += H * 0.043; bh = H * 0.088; wood((pad, y, W - pad * 2, bh)); aw = W * 0.075; wk = 5 * K
button((pad + wk, y + wk, aw - wk, bh - 2 * wk), '◀', (199, 146, 92), False); button((W - pad - aw, y + wk, aw - wk, bh - 2 * wk), '▶', (199, 146, 92))
sw = (W - pad * 2 - aw * 2) / 5
for kk, (fid, badge) in enumerate([('cookie_stand', '×1'), ('bookshelf', '300'), ('monstera', '×2'), ('wildflower', '120'), ('beanbag', '150')]):
    x = pad + aw + kk * sw + 4; paper((x, y + wk, sw - 8, bh - 2 * wk), (255, 219, 102) if kk == 0 else None)
    t = Image.open(R + 'Sprites/Furniture/' + fid + '.png'); sh = bh - 2 * wk
    s = max(1, (sh - 8) * 0.78 / 66); t = t.resize((round(t.width * s), round(t.height * s)), Image.NEAREST)
    img.alpha_composite(t, (int(x + (sw - 8 - t.width) / 2), int(y + wk + 4 + (sh - 8) * 0.78 - t.height)))
    d.text((x + (sw - 8) / 2, y + wk + sh - sh * 0.15), badge, font=F, fill=INK, anchor='mm')
img.save(sys.argv[1])
