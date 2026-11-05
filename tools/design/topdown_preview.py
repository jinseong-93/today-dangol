"""탑다운 방 미리보기 — CafeRoomView와 같은 좌표 규칙으로 sprite_layout.json·그림을 합성해 확인.
사용: python3 tools/design/topdown_preview.py <out.png> [바탕 그림.png (기본: 게임 방 그림)]"""
import json, sys
from PIL import Image
R = 'Assets/Resources/'
L = json.load(open(R + 'Data/sprite_layout.json')); piv = {p['id']: p for p in L['furniture']}
CW, CD = L['cellW'], L['cellD']
room = next(r for r in L['rooms'] if r['key'] == 'room_td_7x10')
bg = Image.open(sys.argv[2] if len(sys.argv) > 2 else R + 'Sprites/Room/room_td_7x10.png').convert('RGBA'); im = bg.copy(); H = bg.height
def w2i(wx, wy): return room['pivotX'] + wx, H - room['pivotY'] - wy      # 월드 → 그림 좌표
def put(path, wx, wy, pvx, pvy):
    sp = Image.open(R + 'Sprites/' + path + '.png').convert('RGBA'); x, y = w2i(wx, wy)
    im.alpha_composite(sp, (int(round(x - pvx)), int(round(y - (sp.height - pvy)))))
cell = lambda x, y: (x * CW + CW / 2, -(y * CD + CD / 2))
items = []
def furn(fid, x, y, order): items.append(((y * 10 + order), 'f', fid, x, y))
for (tx, ty) in [(1, 3), (4, 3), (1, 7)]:
    furn('table_wide', tx, ty, 2); furn('basic_chair_py', tx, ty - 1, 0); furn('basic_chair_py', tx + 1, ty - 1, 0)
furn('basic_chair_px', 0, 7, 0); furn('basic_chair_mx', 3, 7, 0)
furn('flower_vase', 1, 3, 3)
for fid, x, y in [('monstera', 0, 0), ('bookshelf', 6, 0), ('wildflower', 6, 5), ('fireplace', 6, 8), ('white_rug', 3, 5)]:
    furn(fid, x, y, -700 if piv[fid]['flat'] else 0)
guests = [((1, 2), 'rabbit_a'), ((2, 2), 'cat_a'), ((4, 2), 'dog_a'), ((0, 7), 'owl_c'), ((1, 6), 'penguin_a')]
for (x, y), g in guests: items.append((y * 10 + 5, 'g', g, x, y))
# 흔들리는 나무 잎 (게임에선 따로 그림) + 정원 길을 걷는 손님 둘
if room.get('treeAtlas') and len(sys.argv) <= 2:
    at = Image.open(R + 'Sprites/Room/' + room['treeAtlas'] + '.png').convert('RGBA')
    for t in room['trees']:
        piece = at.crop((t['x'], at.height - t['y'] - t['h'], t['x'] + t['w'], at.height - t['y']))
        x, y = w2i(t['wx'], t['wy'] + t['h']); im.alpha_composite(piece, (int(x), int(y)))
if room.get('walk') and len(sys.argv) <= 2:
    for k, g in ((5, 'hedgehog_a'), (14, 'bear_b')):
        p = room['walk'][k]; put('Guests/' + g + '_back', p['x'], p['y'], 24, 1)   # 들어오는 길 = 뒷모습
# 빛 (CafeRoomView.DrawLights와 같은 규칙): 흰 그림 × 색·세기, 가구보다 먼저
LD = {l['id']: l for l in L.get('lights', [])}
def put_light(name, wx, wy, pvx, pvy, color, alpha, sx=1.0, sy=1.0):
    sp = Image.open(R + 'Sprites/Fx/' + name + '.png').convert('RGBA')
    if sx != 1 or sy != 1: sp = sp.resize((max(1, round(sp.width * sx)), max(1, round(sp.height * sy))), Image.NEAREST); pvx *= sx; pvy *= sy
    c = tuple(int(color[i:i + 2], 16) for i in (1, 3, 5))
    a = sp.split()[3].point(lambda v: int(v * alpha))
    tint = Image.new('RGBA', sp.size, c + (0,)); tint.putalpha(a)
    x, y = w2i(wx, wy); im.alpha_composite(tint, (int(round(x - pvx)), int(round(y - (sp.height - pvy)))))
WALLS = [('menu_board', 1), ('small_window', 3), ('wall_lamp', 5)]
for fid, x, y in [('fireplace', 6, 8), ('shell_lamp', 3, 9)]:
    l = LD[fid]; wx, wy = cell(x, y); put_light('light_pool', wx, wy + l['dy'], 36, 18, l['color'], l['alpha'], l['scale'], l['scale'])
for wid, x in WALLS:
    l = LD.get(wid + '_W')
    if not l: continue
    if l['kind'] == 'sun': put_light('light_sun', x * CW + CW / 2, 0, L['sunPivotX'], L['sunPivotY'], l['color'], l['alpha'], l['scale'], 1)
    else:
        put_light('light_pool', x * CW + CW / 2, l['dy'], 36, 18, l['color'], l['alpha'], l['scale'], l['scale'])
        put_light('light_pool', x * CW + CW / 2, 46, 36, 18, l['color'], l['alpha'], l['scale'] * .8, l['scale'] * 1.4)
furn('shell_lamp', 3, 9, 0)
for _, k, i, x, y in sorted(items, key=lambda t: t[0]):
    wx, wy = cell(x, y)
    if k == 'f': p = piv[i]; put('Furniture/' + i, wx, wy, p['x'], p['y'])
    else: put('Guests/' + i, wx, wy + 12, 24, 1)
for wid, x in WALLS:
    p = piv[wid + '_W']; put('Furniture/' + wid + '_W', x * CW + CW / 2, 0, p['x'], p['y'])
im.resize((im.width * 3, im.height * 3), Image.NEAREST).save(sys.argv[1])
