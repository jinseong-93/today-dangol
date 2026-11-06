"""전체 지도 '다 꾸미고 다 해금한' 미리보기 (2026-11-06) — CafeRoomView와 같은 그리기 규칙.
카페 7×18(숲 인테리어) 가득 + 벽 장식 7 + 테이블 소품, 정원 빈터 6곳(★재화 가구 3 + 텃밭 3 다 자람),
마을 10채 다 지음, 지도 시설 5곳 다 열림, 단골 손님 + 사장님.
사용: python3 tools/design/full_map_preview.py <out.png>
"""
import json, sys
from PIL import Image, ImageDraw, ImageFont

R = 'Assets/Resources/'
OUT = sys.argv[1] if len(sys.argv) > 1 else 'docs/design/drafts/전체지도_완성_미리보기.png'
L = json.load(open(R + 'Data/sprite_layout.json'))
PV = {p['id']: p for p in L['furniture']}
CFG = json.load(open(R + 'Data/config.json'))
T = {e['key']: e['value'] for e in json.load(open(R + 'Data/texts_ko.json'))['entries']}
r = next(x for x in L['rooms'] if x['key'] == 'room_td_7x18')
bg = Image.open(R + 'Sprites/Room/room_td_7x18_forest.png').convert('RGBA')
SW, SH = bg.size
FONT = ImageFont.truetype('/usr/share/fonts/truetype/nanum/NanumGothicBold.ttf', 11)


def sprite(path):
    return Image.open(R + path + '.png').convert('RGBA')


def put(sp, wx, wy, px=None, py=0, flip=False):
    """그림의 (px, 아래에서 py)가 월드 (wx, wy)에 오게 (CafeRoomView.Put)."""
    if px is None: px = sp.width / 2
    if flip: sp = sp.transpose(Image.FLIP_LEFT_RIGHT); px = sp.width - px
    X, Y = r['pivotX'] + wx, SH - r['pivotY'] - wy
    bg.alpha_composite(sp, (int(round(X - px)), int(round(Y - (sp.height - py)))))


def furn(fid, wx, wy):
    sp = sprite('Sprites/Furniture/' + fid); q = PV.get(fid, {'x': sp.width / 2, 'y': 0})
    put(sp, wx, wy, q['x'], q['y'])


cell = lambda x, y: (x * 48 + 24, -(y * 24 + 12))

# ---------------------------------------------------------------- 카페 안
WALLS = ['small_window', 'frame_hill', 'menu_board', 'wall_lamp', 'porthole', 'plant_shelf', 'retro_poster']
RUGS = [('white_rug', 3, 5), ('check_rug', 3, 14)]
# (그림, x, y, 순서 보정) — 깊이 y*10 + 보정: 의자 0, 손님 1, 테이블 2, 소품 3
ITEMS = []
def chair(x, y, face, seat='basic_chair'):
    ITEMS.append((seat + ('_' + face if seat == 'basic_chair' else ''), x, y, 0))
def table_set(x, y, top=None, left=None, right=None):
    ITEMS.append(('table_wide', x, y, 2))
    chair(x, y - 1, 'py'); chair(x + 1, y - 1, 'py')
    if left: chair(x - 1, y, 'px', left)
    if right: chair(x + 2, y, 'mx', right)
    if top: ITEMS.append((top, x, y, 3))
def table1(x, y, top=None, back='basic_chair', left=None):
    ITEMS.append(('table', x, y, 2)); chair(x, y - 1, 'py', back)
    if left: chair(x - 1, y, 'px', left)
    if top: ITEMS.append((top, x, y, 3))
def deco(fid, x, y): ITEMS.append((fid, x, y, 0))

# 숲 (안쪽): 벽난로·책장·몬스테라
deco('monstera', 0, 1); deco('fireplace', 3, 1); deco('bookshelf', 6, 1); deco('log_deco', 5, 1); deco('wildflower', 1, 1)
table_set(1, 3, 'book_stack', left='basic_chair')
table_set(4, 3, 'mini_cactus')
deco('fruit_basket', 6, 3); deco('skylight', 6, 5); deco('candle_shelf', 0, 5)
# 바다 (가운데): 수조·범선·조개
deco('seaweed_tank', 0, 7); deco('sailboat_model', 6, 7)
table_set(1, 9, 'shell_dish', left='shell_cushion')
table_set(4, 9, 'flower_vase', right='shell_cushion')
deco('shell_lamp', 0, 11); deco('conch_music_box', 3, 11); deco('lifebuoy_deco', 6, 11)
# 레트로 (앞쪽): 네온·축음기·쿠키
table_set(1, 13, 'cake_stand', left='wood_stool')
table_set(4, 13, 'candle', right='beanbag')
deco('gramophone', 0, 15); deco('retro_clock', 6, 15); deco('magazine_rack', 0, 17)
table1(5, 17, back='mushroom_stool'); deco('cookie_stand', 6, 17); deco('neon_sign', 1, 17)

# 손님 뒤 칸에 키 큰 장식이 있으면 머리에 얹힌 모자처럼 보임 (검토 1회차) → 뒤가 빈 자리에 앉힘
GUESTS = [('cat_a', 2, 2), ('bear_b', 4, 2), ('rabbit_c', 0, 3), ('penguin_a', 1, 8), ('owl_b', 2, 8), ('squirrel_a', 5, 8),
          ('hedgehog_c', 4, 8), ('dog_b', 2, 12), ('cat_c', 4, 12), ('rabbit_a', 5, 12), ('dog_c', 5, 16)]

# ---------------------------------------------------------------- 그리기
for wid, x in zip(WALLS, range(7)): furn(wid + '_W', x * 48 + 24, 0)
for fid, x, y in RUGS: furn(fid, *cell(x, y))
TABLES = set()
for fid, x, y, o in ITEMS:
    if fid == 'table_wide': TABLES |= {(x, y), (x + 1, y)}
    elif fid == 'table': TABLES.add((x, y))
SEAT_AT = {(x, y): fid for fid, x, y, o in ITEMS if o == 0}
draw = [(y * 10 + o, 'F', fid, x, y) for fid, x, y, o in ITEMS] + [(y * 10 + 5, 'G', g, x, y) for g, x, y in GUESTS]
for _, k, fid, x, y in sorted(draw, key=lambda t: t[0]):
    if k == 'F':
        furn(fid, *cell(x, y))
    else:
        g = sprite('Sprites/Guests/' + fid); cx, cy = cell(x, y)
        lift = PV.get(SEAT_AT.get((x, y), ''), {}).get('seatLift', 0)
        tuck = 17 if (x, y + 1) in TABLES else 0                     # CafeRoomView.SitPos: 테이블 쪽으로 당김
        put(g, cx, cy + lift - tuck, 24, 0)

# 사장님: 앞 데크 카운터 옆
cx, cy = cell(2, 18); put(sprite('Sprites/Owner/owner_front'), cx, cy, 24, 0)

# 정원 빈터 6곳: ★그네 나무·★작은 등대·★레트로 푸드트럭 + 텃밭 셋 (다 자라 재료가 떠 있음)
PLOTS = ['swing_tree', 'strawberry_patch', 'lighthouse', 'tea_field', 'food_truck', 'coffee_tree']
ING = {'strawberry_patch': 'ing_strawberry', 'tea_field': 'ing_tea_leaf', 'coffee_tree': 'ing_coffee_bean'}
for gid, p in sorted(zip(PLOTS, r['plots']), key=lambda t: -t[1]['y']):
    furn(gid, p['x'], p['y'])
    if gid in ING:
        ic = sprite('Sprites/Icons/' + ING[gid]); sp = sprite('Sprites/Furniture/' + gid)
        put(ic, p['x'], p['y'] + sp.height + 2, ic.width / 2, 0)

# 마을 10채 + 시설 5곳 (깊이 순)
items = [(pos['y'], 'v_' + pj['id'], pos) for pj, pos in zip(CFG['village']['projects'], r['village'])]
items += [(fp['y'], 'f_' + fp['id'], fp) for fp in r['facilities']]
for _, fid, pos in sorted(items, key=lambda t: -t[0]): furn(fid, pos['x'], pos['y'])

# 나무 잎 (아틀라스, 맨 위)
atlas = sprite('Sprites/Room/' + r['treeAtlas'])
for p in r['trees']:
    piece = atlas.crop((p['x'], atlas.height - p['y'] - p['h'], p['x'] + p['w'], atlas.height - p['y']))
    put(piece, p['wx'], p['wy'], 0, 0)

# 손님 둘 정원 벤치·길 위
b = r['bench']; put(sprite('Sprites/Guests/bear_a'), b['x'], b['y'] + 4, 24, 0)
w = r['walk'][len(r['walk']) // 2]; put(sprite('Sprites/Guests/dog_a_back'), w['x'], w['y'], 24, 0)

# ---------------------------------------------------------------- 2배 + 시설·마을 이름표
K = 2
big = bg.resize((SW * K, SH * K), Image.NEAREST)
d = ImageDraw.Draw(big)
def tag(wx, wy, s, gold):
    X, Y = (r['pivotX'] + wx) * K, (SH - r['pivotY'] - wy) * K
    tw = d.textlength(s, font=FONT)
    box = (X - tw / 2 - 6, Y + 4, X + tw / 2 + 6, Y + 22)
    d.rounded_rectangle(box, 4, fill=(255, 226, 150) if gold else (250, 240, 220), outline=(110, 75, 50))
    d.text((X, Y + 13), s, font=FONT, fill=(70, 45, 30), anchor='mm')
for fp in r['facilities']: tag(fp['x'], fp['y'] - 8, T['facility.' + fp['id']], True)
for pj, pos in zip(CFG['village']['projects'], r['village']): tag(pos['x'], pos['y'] - 8, T.get(pj['nameKey'], pj['id']), False)
big.convert('RGB').save(OUT)
print('->', OUT, big.size)
