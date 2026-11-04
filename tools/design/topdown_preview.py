"""탑다운 방 미리보기 — CafeRoomView와 같은 좌표 규칙으로 sprite_layout.json·그림을 합성해 확인.
사용: python3 tools/design/topdown_preview.py <out.png>"""
import json, sys
from PIL import Image
R = 'Assets/Resources/'
L = json.load(open(R + 'Data/sprite_layout.json')); piv = {p['id']: p for p in L['furniture']}
CW, CD = L['cellW'], L['cellD']
room = next(r for r in L['rooms'] if r['key'] == 'room_td_7x10')
bg = Image.open(R + 'Sprites/Room/room_td_7x10.png').convert('RGBA'); im = bg.copy(); H = bg.height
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
for _, k, i, x, y in sorted(items, key=lambda t: t[0]):
    wx, wy = cell(x, y)
    if k == 'f': p = piv[i]; put('Furniture/' + i, wx, wy, p['x'], p['y'])
    else: put('Guests/' + i, wx, wy + 12, 24, 1)
for wid, x in [('menu_board', 1), ('small_window', 3), ('wall_clock', 5)]:
    p = piv[wid + '_W']; put('Furniture/' + wid + '_W', x * CW + CW / 2, 0, p['x'], p['y'])
im.resize((im.width * 3, im.height * 3), Image.NEAREST).save(sys.argv[1])
