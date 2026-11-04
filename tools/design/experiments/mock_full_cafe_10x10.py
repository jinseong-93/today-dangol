"""'화면 전체를 카페로' 비교 미리보기: 바닥 10×10 + 카운터(사장님·조리 기구)가 카페 안 + UI는 위·아래에 얇게 겹침."""
import json, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw, ImageFont
import furniture_px as fp
REPO, ROOM10, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
R = REPO + '/Assets/Resources/'
W, H = 1080, 1920; K = 3
UNIT = 36; SMALL = 24
F = ImageFont.truetype(R + 'Fonts/Galmuri11.ttf', SMALL); FB = ImageFont.truetype(R + 'Fonts/Galmuri11-Bold.ttf', UNIT); FBS = ImageFont.truetype(R + 'Fonts/Galmuri11-Bold.ttf', SMALL)
INK = (59, 42, 32)
img = Image.new('RGBA', (W, H), (250, 243, 232, 255)); d = ImageDraw.Draw(img)
ui = lambda n: Image.open(R + 'Sprites/UI/' + n + '.png').convert('RGBA')
icon = lambda n: Image.open(R + 'Sprites/Icons/' + n + '.png').convert('RGBA')
def nine(name, sl, rect, k=K, alpha=255):
    x, y, w, h = [round(v) for v in rect]; im = ui(name)
    if alpha < 255: im.putalpha(im.getchannel('A').point(lambda v: v * alpha // 255))
    dd = min(sl * k, w // 2, h // 2); TW, TH = im.size
    for sx0, sx1, dx0, dx1 in [(0, sl, x, x + dd), (sl, TW - sl, x + dd, x + w - dd), (TW - sl, TW, x + w - dd, x + w)]:
        for sy0, sy1, dy0, dy1 in [(0, sl, y, y + dd), (sl, TH - sl, y + dd, y + h - dd), (TH - sl, TH, y + h - dd, y + h)]:
            if dx1 > dx0 and dy1 > dy0: img.alpha_composite(im.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST), (dx0, dy0))
def put_icon(n, x, y, k): img.alpha_composite(icon(n).resize((16 * k, 16 * k), Image.NEAREST), (round(x), round(y)))
L = json.load(open(ROOM10 + '/Assets/Resources/Data/sprite_layout.json')); piv = {p['id']: p for p in L['furniture']}
bg = Image.open(ROOM10 + '/Assets/Resources/Sprites/Room/room_bg.png')
# 방을 화면 폭에 맞추고, 상단 UI 바로 아래부터 (바닥 아래쪽이 하단 UI 뒤로 살짝 들어가도 됨)
k = (W * 0.99) / bg.width
OX = W / 2 - (bg.width / 2 - L['roomPivotX']) * k; OY = H * 0.085 + L['roomPivotY'] * k + (bg.height - L['roomPivotY'] - bg.height) * 0 + (bg.height - L['roomPivotY']) * 0
cy = (H * 0.075 + H * 0.795) / 2; OY = cy - bg.height * k / 2 + (bg.height - L['roomPivotY']) * k
def put(spr, wx, wy, pvx, pvy):
    s = spr.resize((round(spr.width * k), round(spr.height * k)), Image.NEAREST); img.alpha_composite(s, (round(OX + (wx - pvx) * k), round(OY - (wy + (spr.height - pvy)) * k)))
put(bg, 0, 0, L['roomPivotX'], L['roomPivotY'])
cw, ch = L['cellHalfW'], L['cellHalfH']; cell = lambda x, y: ((x - y) * cw, -(x + y) * ch)
w2g = lambda wx, wy: (OX + wx * k, OY - wy * k)
# 카운터 3칸 (안쪽 벽 y=0 줄, x=1..3) + 사장님
def counter(top):
    v = fp.m(); v.box(0, 1, 0, 7, 6, 5, fp.W_); v.box(0, 1, 6, 7, 6, 6, fp.WL)
    if top == 'coffee': v.box(2, 2, 7, 5, 4, 12, fp.hx('#5A5560')); v.box(3, 4, 9, 4, 4, 10, fp.hx('#F2C14E'))
    if top == 'tea': v.blob(3.5, 3.5, 9, 2.6, 2.2, 2.2, fp.hx('#F6F3EE')); v.put(3, 3, 12, fp.hx('#7FAE6E'))
    if top == 'oven': v.box(1, 2, 7, 6, 5, 12, fp.hx('#C2504A')); v.box(2, 5, 8, 5, 5, 10, fp.hx('#F2C14E'))
    return fp.render(v)
items = []
for x, top in ((2, 'coffee'), (3, 'tea'), (4, 'oven')): items.append(((x + 0) * 10 + 2, 'C', (x, 0), counter(top)))
items.append(((1 + 0) * 10 + 1, 'O', (1, 0), None))
tables = [(2, 4), (5, 3), (7, 6), (3, 7), (7, 2)]
chairs = [(1, 4), (3, 4), (2, 5), (4, 3), (5, 2), (6, 3), (6, 6), (8, 6), (7, 7), (2, 7), (4, 7), (3, 8), (8, 2), (7, 1)]
deco = {(0, 2): 'bookshelf', (0, 3): 'monstera', (0, 6): 'fireplace', (5, 0): 'menu_board', (6, 0): 'gramophone', (8, 0): 'seaweed_tank', (9, 3): 'shell_lamp',
        (0, 8): 'wildflower', (9, 7): 'sailboat_model', (5, 5): 'check_rug', (5, 6): 'fruit_basket', (9, 5): 'retro_clock'}
for (x, y), f in deco.items(): items.append(((x + y) * 10 - (7000 if piv[f]['flat'] else 0), 'F', (x, y), f))
for t in tables: items.append(((t[0] + t[1]) * 10 + 2, 'F', t, 'table'))
for c in chairs: items.append(((c[0] + c[1]) * 10, 'F', c, 'basic_chair'))
gs = ['rabbit_a', 'dog_c', 'cat_b', 'owl_c', 'bear_a', 'squirrel_a', 'hedgehog_a', 'penguin_b', 'cat_a', 'bear_c']
for i, c in enumerate(chairs[:10]): items.append(((c[0] + c[1]) * 10 + 5, 'G', c, gs[i]))
items.append(((10 + 10) * 10 + 5, 'W', (10, 10), 'penguin_a'))
for _, kind, (x, y), f in sorted(items, key=lambda t: t[0]):
    wx, wy = cell(x, y)
    if kind == 'C': put(f, wx, wy, f.width // 2, f.height - 78)
    elif kind == 'O': put(Image.open(R + 'Sprites/Owner/owner_base.png'), wx, wy + 10, 24, 1)
    elif kind == 'F': p = piv[f]; put(Image.open(R + 'Sprites/Furniture/' + f + '.png'), wx, wy, p['x'], p['y'])
    else: put(Image.open(R + 'Sprites/Guests/' + f + '.png'), wx, wy + (piv['basic_chair']['seatLift'] if kind == 'G' else 4), 24, 1)
bk = 2
def bubble(tip, ic):
    b = icon('bubble').resize((22 * bk, 20 * bk), Image.NEAREST); x = round(tip[0] - b.width / 2); y = round(tip[1] - b.height)
    img.alpha_composite(b, (x, y)); put_icon(ic, x + (b.width - 16 * bk) / 2, y + bk, bk)
for c, ic in ((chairs[0], 'menu_coffee'), (chairs[3], 'menu_cookie'), (chairs[6], 'react_smile'), (chairs[8], 'menu_tea')):
    wx, wy = cell(*c); bubble(w2g(wx, wy + 58), ic)
# 카운터 위 완성 표시 (오븐)
wx, wy = cell(4, 0); bubble(w2g(wx, wy + 52), 'menu_cookie')
# ---- UI: 위·아래에 얇게 겹침
nine('ui_wood', 6, (W * 0.03, H * 0.012, W * 0.3, H * 0.05), 2); put_icon('hud_coin', W * 0.03 + 14, H * 0.012 + H * 0.025 - 24, 3); d.text((W * 0.03 + 72, H * 0.037), '1,268', font=FB, fill=INK, anchor='lm')
nine('ui_wood', 6, (W * 0.35, H * 0.012, W * 0.3, H * 0.05), 2); put_icon('hud_atmos', W * 0.35 + 14, H * 0.012 + H * 0.025 - 24, 3); d.text((W * 0.35 + 72, H * 0.037), '분위기 62', font=FB, fill=INK, anchor='lm')
nine('ui_button', 5, (W * 0.67, H * 0.012, W * 0.3, H * 0.05), 3); d.text((W * 0.82, H * 0.034), '상점 · 메뉴', font=FB, fill='white', anchor='mm')
# 주문표 (하단 바 위에 떠 있는 줄)
ty = H * 0.80
nine('ui_paper', 3, (W * 0.03, ty, W * 0.94, H * 0.06), 3, 235); d.text((W * 0.05, ty + H * 0.03), '주문', font=FB, fill=INK, anchor='lm')
for i, m in enumerate(['menu_coffee', 'menu_tea', 'menu_coffee', 'menu_cookie']):
    put_icon(m, W * 0.2 + i * 90, ty + H * 0.03 - 32, 4)
d.text((W * 0.95, ty + H * 0.03), '주문표를 누르면 카운터 기구가 돌아가요', font=F, fill=(122, 109, 97), anchor='rm')
by = H * 0.87
nine('ui_wood', 6, (W * 0.03, by, W * 0.94, H * 0.11), 3)
d.text((W / 2, by + H * 0.055), '가구 바 (지금과 같음)', font=FBS, fill=(122, 109, 97), anchor='mm')
img.save(OUT)
