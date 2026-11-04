"""기획 v3-M1 화면 미리보기 — GameGui(v3)·CafeRoomView와 같은 배치 수치·도트 조각·Galmuri 폰트로 흉내 (세부는 다를 수 있음).
사용: 저장소 루트에서 python3 tools/design/screen_mock_v3.py <out.png>
"""
import json, sys
from PIL import Image, ImageDraw, ImageFont
R = 'Assets/Resources/'
W, H = 1080, 1920
UNIT = 12 * max(1, round(H / 720)); SMALL = max(12, UNIT - 12)
FR = R + 'Fonts/Galmuri11.ttf'; FBR = R + 'Fonts/Galmuri11-Bold.ttf'
F = ImageFont.truetype(FR, SMALL); FL = ImageFont.truetype(FR, UNIT); FB = ImageFont.truetype(FBR, UNIT); FBS = ImageFont.truetype(FBR, SMALL)
INK = (59, 42, 32); K = max(2, round(W / 360))
img = Image.new('RGBA', (W, H), (250, 243, 232, 255)); d = ImageDraw.Draw(img)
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
    for sx0, sx1, dx0, dx1 in [(0, sl, x, x + dd), (sl, TW - sl, x + dd, x + w - dd), (TW - sl, TW, x + w - dd, x + w)]:
        for sy0, sy1, dy0, dy1 in [(0, sl, y, y + dd), (sl, TH - sl, y + dd, y + h - dd), (TH - sl, TH, y + h - dd, y + h)]:
            if dx1 > dx0 and dy1 > dy0: img.alpha_composite(im.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST), (dx0, dy0))
def wood(rect, k=K): nine('ui_wood', 6, rect, k); i = 5 * k; return (rect[0] + i, rect[1] + i, rect[2] - 2 * i, rect[3] - 2 * i)
def paper(rect, tint=None, k=K): nine('ui_paper', 3, rect, k, tint)
def button(rect, text, col, enabled=True, font=FB):
    nine('ui_button', 5, rect, K, col if enabled else (199, 191, 184)); x, y, w, h = rect; cy = y + (h - 3 * K) / 2
    d.text((x + w / 2, cy + K), text, font=font, fill=INK, anchor='mm'); d.text((x + w / 2, cy), text, font=font, fill='white', anchor='mm')
def put_icon(n, x, y, k): img.alpha_composite(icon(n).resize((16 * k, 16 * k), Image.NEAREST), (round(x), round(y)))
pad = W * 0.03
# ---- 상단
def chip(rect, ic, text):
    inner = wood(rect, max(1, K - 1)); k = max(1, int(rect[3] * 0.7 // 16)); put_icon(ic, inner[0] + 2, rect[1] + rect[3] / 2 - 8 * k, k)
    d.text((inner[0] + 16 * k + 16, rect[1] + rect[3] / 2), text, font=FB, fill=INK, anchor='lm')
gap = pad * 0.5; x = pad
chip((x, H * 0.012, W * 0.33, H * 0.05), 'hud_coin', '268'); x += W * 0.33 + gap
chip((x, H * 0.012, W * 0.27, H * 0.05), 'react_smile', '손님 4/6'); x += W * 0.27 + gap
chip((x, H * 0.012, W - pad - x, H * 0.05), 'hud_atmos', '분위기 34')
bw = W * 0.2; by = H * 0.068; bh = H * 0.04
button((pad, by, bw, bh), '상점', (115, 84, 64)); button((pad + bw + gap, by, bw, bh), '디버그', (115, 84, 64))
sx = pad + (bw + gap) * 2; sw_ = W - pad - sx; paper((sx, by, sw_, bh))
for i, (th, n) in enumerate([('theme_forest', 3), ('theme_ocean', 1), ('theme_retro', 2)]):
    cx = sx + i * sw_ / 3; kk = max(1, int(bh * 0.75 // 16)); put_icon(th, cx + 8, by + bh / 2 - 8 * kk, kk)
    d.text((cx + 16 * kk + 12, by + bh / 2), str(n), font=FB, fill=INK, anchor='lm')
# ---- 방
BAR_TOP = H - (0.015 + 0.088 + 0.005 + 0.038) * H; COUNTER_TOP = BAR_TOP - (0.01 + 0.17) * H
region = (W * 0.01, H * 0.112, W * 0.98, COUNTER_TOP - H * 0.112 - 0.005 * H)
L = json.load(open(R + 'Data/sprite_layout.json')); piv = {p['id']: p for p in L['furniture']}
bg = Image.open(R + 'Sprites/Room/room_bg_8.png'); k = max(1, min(region[2] / bg.width, region[3] / bg.height))
OX = region[0] + region[2] / 2 - (bg.width / 2 - L['roomPivotX']) * k; OY = region[1] + region[3] / 2 + (bg.height / 2 - L['roomPivotY']) * k
def put(spr, wx, wy, pvx, pvy):
    s = spr.resize((round(spr.width * k), round(spr.height * k)), Image.NEAREST); img.alpha_composite(s, (round(OX + (wx - pvx) * k), round(OY - (wy + (spr.height - pvy)) * k)))
put(bg, 0, 0, L['roomPivotX'], L['roomPivotY'])
cw, chh = L['cellHalfW'], L['cellHalfH']; cell = lambda x, y: ((x - y) * cw, -(x + y) * chh)
w2g = lambda wx, wy: (OX + wx * k, OY - wy * k)
cfg = json.load(open(R + 'Data/config.json'))
tables = [(t['x'], t['y']) for t in cfg['start']['tables']]
furn = {(f['x'], f['y']): f['id'] for f in cfg['start']['furniture']}
furn[(2, 5)] = 'beanbag'; furn[(6, 3)] = 'mushroom_stool'; furn[(1, 6)] = 'bookshelf'; furn[(6, 1)] = 'gramophone'
guests = {(1, 4): ('rabbit_a', 'menu_coffee'), (3, 4): ('dog_a', 'react_smile'), (4, 3): ('hedgehog_b', 'menu_cookie'), (6, 3): ('owl_c', 'menu_tea')}
dr = [(x + y) * 10 for x, y in []]
items = [((x + y) * 10 - (7000 if piv[f]['flat'] else 0), 'f', (x, y), f) for (x, y), f in furn.items()]
items += [((x + y) * 10 + 2, 't', (x, y), 'table') for x, y in tables]
items += [((x + y) * 10 + 5, 'g', (x, y), g) for (x, y), (g, _) in guests.items()]
items.append(((9 + 9) * 10 + 5, 'w', (9, 8), 'penguin_a'))   # 들어오는 중
for _, kind, (x, y), f in sorted(items):
    wx, wy = cell(x, y)
    if kind in 'ft': p = piv[f]; put(Image.open(R + 'Sprites/Furniture/' + f + '.png'), wx, wy, p['x'], p['y'])
    elif kind == 'g': put(Image.open(R + 'Sprites/Guests/' + f + '.png'), wx, wy + piv[furn[(x, y)]]['seatLift'], 24, 1)
    else: put(Image.open(R + 'Sprites/Guests/' + f + '.png'), wx, wy + 4, 24, 1)
bk = max(2, round(k))
def bubble(tip, ic):
    b = icon('bubble').resize((22 * bk, 20 * bk), Image.NEAREST); x = round(tip[0] - b.width / 2); y = round(tip[1] - b.height)
    img.alpha_composite(b, (x, y)); put_icon(ic, x + (b.width - 16 * bk) / 2, y + bk, bk); return (x, y, b.width, b.height)
for (x, y), (g, ic) in guests.items():
    wx, wy = cell(x, y); b = bubble(w2g(wx, wy + piv[furn[(x, y)]]['seatLift'] + 46), ic)
    if (x, y) == (4, 3):   # 완성품 대기 → 반짝 점
        s = 4 * bk; d.rectangle([b[0] + b[2] - s - bk, b[1] - bk, b[0] + b[2] - bk, b[1] - bk + s], fill=INK); d.rectangle([b[0] + b[2] - s, b[1], b[0] + b[2] - 2 * bk, b[1] + s - 2 * bk], fill=(255, 219, 102))
# 결제 팝업 (떠나는 손님 대신 테이블 위)
tx, ty = w2g(*cell(5, 2)); tx += 10; ty -= 150
b = bubble((tx, ty), 'hud_coin'); lab = '+12 팁!'; lw = d.textlength(lab, font=FB) + 16
lx0 = b[0] + b[2] + 2
if lx0 + lw > region[0] + region[2]: lx0 = b[0] - lw - 2
paper((lx0, b[1] + b[3] * 0.15, lw, b[3] * 0.5), (255, 219, 102), 1); d.text((lx0 + lw / 2, b[1] + b[3] * 0.4), lab, font=FB, fill=INK, anchor='mm')
# 떠오르는 '분위기 +6' (방금 책장을 놓음)
fx, fy = w2g(*cell(1, 6)); lab2 = '분위기 +6'; lw2 = d.textlength(lab2, font=FB) + 16
paper((fx - lw2 / 2, fy - 150, lw2, UNIT + 10), (255, 219, 102), 1); d.text((fx, fy - 150 + (UNIT + 10) / 2), lab2, font=FB, fill=INK, anchor='mm')
# ---- 카운터
inner = wood((pad, COUNTER_TOP, W - pad * 2, H * 0.17)); ix, iy, iw, ih = inner
ownerW = ih * 0.8; topH = ih * 0.28
own = Image.open(R + 'Sprites/Owner/owner_base.png'); ok_ = max(1, int((ih - topH * 0.4) // own.height)); o = own.resize((own.width * ok_, own.height * ok_), Image.NEAREST)
oy = iy + ih - topH * 0.6 - o.height; o = o.crop((0, int(max(0, iy - oy)), o.width, o.height)); img.alpha_composite(o, (int(ix + ownerW / 2 - o.width / 2), int(max(iy, oy))))
d.rectangle([ix - 2 * K, iy + ih - topH, ix + ownerW + 2 * K, iy + ih + 2 * K], fill=(168, 115, 64)); d.rectangle([ix - 2 * K, iy + ih - topH, ix + ownerW + 2 * K, iy + ih - topH + 2 * K], fill=(230, 191, 143))
rx = ix + ownerW + 3 * K; rw = ix + iw - rx; railH = ih * 0.42
d.text((rx, iy + railH / 2), '주문', font=FB, fill=INK, anchor='lm')
lx = rx + rw * 0.16; size = railH - 2 * K
for i, (m, ok) in enumerate([('menu_coffee', True), ('menu_tea', False), ('menu_cookie', True)]):
    cx = lx + i * (size + 2 * K); paper((cx, iy + K, size, size), None if ok else (217, 209, 199), K - 1)
    kk = max(1, int(size * 0.75 // 16)); put_icon(m, cx + size / 2 - 8 * kk, iy + K + size / 2 - 8 * kk, kk)
sy = iy + railH + 2 * K; sh = ih - railH - 2 * K; gap2 = 2 * K; bw3 = (rw - gap2 * 2) / 3
for i, (ic, label, state, prog, menu) in enumerate([('station_coffee', '만드는 중', 'cook', 0.6, 'menu_coffee'), ('station_teapot', '만드는 중', 'cook', 0.3, 'menu_tea'), ('station_oven', '서빙', 'ready', 1, 'menu_cookie')]):
    bx = rx + i * (bw3 + gap2); paper((bx, sy, bw3, sh), (255, 219, 102) if state == 'ready' else None, K - 1)
    kk = max(1, int(sh * 0.6 // 16)); put_icon(ic, bx + 2 * K, sy + sh / 2 - 8 * kk - K, kk)
    tx0 = bx + 16 * kk + 3 * K; d.text((tx0, sy + K + sh * 0.21), label, font=FBS if state == 'ready' else F, fill=INK, anchor='lm')
    mk = max(1, int(sh * 0.36 // 16)); put_icon(menu, tx0, sy + K + sh * 0.42, mk)
    by = sy + sh - 4 * K; d.rectangle([bx + 2 * K, by, bx + bw3 - 2 * K, by + 2 * K], fill=(219, 204, 184)); d.rectangle([bx + 2 * K, by, bx + 2 * K + (bw3 - 4 * K) * prog, by + 2 * K], fill=(115, 191, 102) if state == 'ready' else (224, 133, 84))
# ---- 정보 줄 + 가구 바
y = BAR_TOP; paper((pad, y, W - pad * 2, H * 0.038)); d.text((pad + 10 + K, y + H * 0.019), '분위기 34', font=FBS, fill=INK, anchor='lm'); d.text((pad + 10 + K + d.textlength('분위기 34  ', font=FBS), y + H * 0.019), '손님 3.4초마다 · 팁 +10%', font=F, fill=INK, anchor='lm')
y += H * 0.043; bh = H * 0.088; wood((pad, y, W - pad * 2, bh)); aw = W * 0.075; wk = 5 * K
button((pad + wk, y + wk, aw - wk, bh - 2 * wk), '◀', (199, 146, 92), False); button((W - pad - aw, y + wk, aw - wk, bh - 2 * wk), '▶', (199, 146, 92))
sw = (W - pad * 2 - aw * 2) / 5; furnj = {f['id']: f for f in json.load(open(R + 'Data/furniture.json'))['furniture']}
for kk2, fid in enumerate(['table', 'monstera', 'seaweed_tank', 'bookshelf', 'magazine_rack']):
    x = pad + aw + kk2 * sw + 4; paper((x, y + wk, sw - 8, bh - 2 * wk))
    t = Image.open(R + 'Sprites/Furniture/' + fid + '.png'); sh2 = bh - 2 * wk; s = max(1, (sh2 - 8) * 0.78 / 66)
    t = t.resize((round(t.width * s), round(t.height * s)), Image.NEAREST); img.alpha_composite(t, (int(x + (sw - 8 - t.width) / 2), int(y + wk + 4 + (sh2 - 8) * 0.78 - t.height)))
    d.text((x + (sw - 8) / 2, y + wk + sh2 - sh2 * 0.15), f"{furnj[fid]['price']}", font=F, fill=INK, anchor='mm')
img.save(sys.argv[1])
