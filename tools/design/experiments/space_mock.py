import json, sys
from PIL import Image, ImageDraw, ImageFont
R = 'Assets/Resources/'
L = json.load(open(R + 'Data/sprite_layout.json')); piv = {p['id']: p for p in L['furniture']}
rooms = {r['key']: r for r in L['rooms']}
FB = ImageFont.truetype(R + 'Fonts/Galmuri11-Bold.ttf', 36)
W, H = 1080, 1920
def facing(c, tbl):
    dx, dy = tbl[0] - c[0], tbl[1] - c[1]
    return 'basic_chair_' + ('px' if dx > 0 else 'mx' if dx < 0 else 'py' if dy > 0 else 'my')
def screen(n, sets, decor, walls, title):
    img = Image.new('RGBA', (W, H), (250, 243, 232, 255)); d = ImageDraw.Draw(img)
    top = H * 0.112; counter = H - (0.015 + 0.088 + 0.005 + 0.038 + 0.01 + 0.17) * H
    region = (W * 0.01, top, W * 0.98, counter - top - H * 0.005)
    room = rooms[f'room_bg_{n}']; bg = Image.open(R + f'Sprites/Room/room_bg_{n}.png').convert('RGBA')
    k = min(region[2] / bg.width, region[3] / bg.height)
    ox = region[0] + region[2] / 2 - (bg.width / 2 - room['pivotX']) * k; oy = region[1] + region[3] / 2 + (bg.height / 2 - room['pivotY']) * k
    def put(sid, wx, wy, pvx, pvy):
        sp = Image.open(R + f'Sprites/{sid}.png').convert('RGBA'); s = sp.resize((round(sp.width * k), round(sp.height * k)), Image.NEAREST)
        img.alpha_composite(s, (round(ox + (wx - pvx) * k), round(oy - (wy + sp.height - pvy) * k)))
    put(f'Room/room_bg_{n}', 0, 0, room['pivotX'], room['pivotY'])
    cell = lambda x, y: ((x - y) * 24, -(x + y) * 12)
    for (wid, x, y) in walls:
        left = x == -1; a = (0, y) if left else (x, 0); sid = wid + ('_L' if left else '_R'); p = piv[sid]
        put('Furniture/' + sid, *cell(*a), p['x'], p['y'])
    items = []
    for (sid, tx, ty) in sets:
        items.append(((tx + ty) * 10 + 2, 'table', tx, ty))
        chairs = [(-1, 0, None), (0, -1, None)] + ([(1, 0, 'wood_stool'), (0, 1, 'wood_stool')] if sid == 'table_set4' else [])
        for dx, dy, cid in chairs:
            c = (tx + dx, ty + dy); items.append(((c[0] + c[1]) * 10, cid or facing(c, (tx, ty)), c[0], c[1]))
    for (fid, x, y) in decor: items.append(((x + y) * 10, fid, x, y))
    for _, sid, x, y in sorted(items):
        p = piv[sid]; put('Furniture/' + sid, *cell(x, y), p['x'], p['y'])
    d.rectangle([0, 0, W, top], fill=(232, 220, 200)); d.text((W / 2, top / 2), title, font=FB, fill=(59, 42, 32), anchor='mm')
    d.rectangle([W * 0.03, counter, W * 0.97, H - H * 0.015], fill=(205, 170, 125))
    d.text((W / 2, (counter + H) / 2), '카운터 · 정보 줄 · 가구 바', font=FB, fill=(80, 55, 35), anchor='mm')
    return img
walls6 = [('menu_board', -1, 1), ('mug_shelf', -1, 3), ('wall_clock', 1, -1), ('small_window', 3, -1), ('small_window', 4, -1)]
A = screen(6, [('table_set2', 1, 3), ('table_set2', 4, 2)], [('monstera', 0, 0), ('wildflower', 5, 0), ('bookshelf', 0, 5)], walls6, '지금: 6×6에서 시작')
B = screen(8, [('table_set2', 1, 3), ('table_set2', 4, 2), ('table_set4', 5, 6)], [('monstera', 0, 0), ('wildflower', 7, 0), ('bookshelf', 0, 6), ('white_rug', 3, 5)],
           walls6 + [('frame_hill', -1, 5), ('small_window', 6, -1)], '8×8에서 시작')
out = Image.new('RGBA', (W * 2 + 40, H), (255, 255, 255, 255)); out.alpha_composite(A, (0, 0)); out.alpha_composite(B, (W + 40, 0))
out.resize((out.width // 2, out.height // 2), Image.LANCZOS).save(sys.argv[1])
