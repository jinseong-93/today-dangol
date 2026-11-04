"""Unity CafeRoomView와 같은 배치 규칙으로 미리보기 합성 (저장소 루트에서 실행). 사용: python3 tools/design/room_preview.py <out.png>"""
import json, sys
from PIL import Image, ImageDraw
R = 'Assets/Resources/'
L = json.load(open(R + 'Data/sprite_layout.json'))
piv = {p['id']: (p['x'], p['y']) for p in L['furniture']}
bg = Image.open(R + 'Sprites/Room/room_bg_8.png')
PAD = 60
W, H = bg.width + PAD * 2, bg.height + PAD * 2
# 월드(위 +) → 캔버스: 방 기준점을 캔버스 (PAD+pivotX, PAD+bg.h-pivotY)에
OX, OY = PAD + L['roomPivotX'], PAD + bg.height - L['roomPivotY']
img = Image.new('RGBA', (W, H), (250, 243, 232, 255))
def put(spr, wx, wy, pvx, pvy):  # 월드 좌표 (wx, wy)에 피벗을 맞춰 놓기
    img.alpha_composite(spr, (int(OX + wx - pvx), int(OY - wy - (spr.height - pvy))))
put(bg, 0, 0, L['roomPivotX'], L['roomPivotY'])
cw, ch = L['cellHalfW'], L['cellHalfH']
cell = lambda x, y: ((x - y) * cw, -(x + y) * ch)
# 자리 범위
ov = Image.new('RGBA', img.size, (0, 0, 0, 0)); od = ImageDraw.Draw(ov)
tables = [(2, 5), (5, 2)]
for i, (tx, ty) in enumerate(tables):
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            wx, wy = cell(tx + dx, ty + dy); wx += L['floorOffsetX']; wy += L['floorOffsetY']
            X, Y = OX + wx, OY - wy
            od.polygon([(X, Y - ch), (X + cw, Y), (X, Y + ch), (X - cw, Y)], fill=[(242, 140, 89, 60), (89, 153, 242, 60)][i])
img = Image.alpha_composite(img, ov)
items = [(1, 4, 'monstera'), (3, 6, 'beanbag'), (1, 6, 'bookshelf'), (6, 1, 'gramophone'), (4, 3, 'shell_lamp'), (6, 3, 'cookie_stand'), (3, 4, 'wildflower'), (4, 1, 'curtain'), (6, 2, 'check_rug')]
draw = []
for x, y, f in items: draw.append((x + y - (10 if f.endswith('rug') else 0), 0, x, y, f))
for (tx, ty), g in zip(tables, ['hedgehog_b', 'dog_a']):
    draw.append((tx + ty, -1, tx, ty, 'G:' + g)); draw.append((tx + ty, 0, tx, ty, 'table'))
for _, _, x, y, f in sorted(draw):
    wx, wy = cell(x, y)
    if f.startswith('G:'):
        g = Image.open(R + 'Sprites/Guests/' + f[2:] + '.png'); put(g, wx, wy + L['guestBackOffset'], L['guestPivotX'], L['guestPivotY'])
    else:
        s = Image.open(R + 'Sprites/Furniture/' + f + '.png'); put(s, wx, wy, *piv[f])
img.save(sys.argv[1]); img.resize((W * 2, H * 2), Image.NEAREST).save(sys.argv[1].replace('.png', '_x2.png'))
