"""v6 텃밭 확대 미리보기 (2026-11-20 그림 다듬기): 게임과 같은 숫자로 배경 텃밭 상자 위에 작물을 얹음.
CafeRoomView.CafeV6.DrawV6Garden: 위치 = plots[i], 그림 = Sprites/Garden/v6crop_*, 기준점 = 그림 가운데, 1배.
사용: python3 tools/design/v6_garden_preview.py [단계 0~3] [out.png]  (밭 1 차밭 · 밭 2 딸기 · 밭 3 커피나무, 3 = 다 익음)
    'old'를 주면 예전 방식(정원 빈터 그림 1.6배, plots + (0, −8), 기준점 sprite_layout)
"""
import json, sys
from PIL import Image
R = 'Assets/Resources/'
MODE = sys.argv[1] if len(sys.argv) > 1 else '3'
SCALE = 1.6 if MODE == 'old' else 1.0
OUT = sys.argv[2] if len(sys.argv) > 2 else 'docs/design/drafts/v6_garden.png'
K = 4
C = json.load(open(R + 'Data/cafe_v6.json', encoding='utf-8')); D = C['depths'][0]; PPU = C['ppu']
L = {p['id']: p for p in json.load(open(R + 'Data/sprite_layout.json', encoding='utf-8'))['furniture']}
bg = Image.open(R + f"Sprites/Room/{D['day']}.png").convert('RGBA')
W1, H1 = round(bg.width / PPU), round(bg.height / PPU)
PX, PY = D['pivotX'] / PPU, D['pivotY'] / PPU
out = bg.resize((W1 * K, H1 * K), Image.LANCZOS)
for (pl, kind) in zip(D['plots'], ['tea_field', 'strawberry_patch', 'coffee_tree']):
    if MODE == 'old':
        sid = kind; im = Image.open(R + f'Sprites/Furniture/{sid}.png').convert('RGBA'); pv = L[sid]; dy = -8
        pvx, pvy = pv['x'], im.height - pv['y']                       # 위에서부터
    else:
        st = int(MODE); sid = f'v6crop_{kind}' + ('' if st >= 3 else f'_s{st}')
        im = Image.open(R + f'Sprites/Garden/{sid}.png').convert('RGBA'); dy = 0
        pvx, pvy = im.width / 2, im.height / 2
    s = SCALE * K
    big = im.resize((round(im.width * s), round(im.height * s)), Image.NEAREST)
    wx, wy = pl['x'], pl['y'] + dy
    X = (PX + wx) * K - pvx * s; Y = (H1 - PY - wy) * K - pvy * s
    out.alpha_composite(big, (int(round(X)), int(round(Y))))
xs = [p['x'] for p in D['plots']]; ys = [p['y'] for p in D['plots']]
x0, x1 = (PX + min(xs) - 70) * K, (PX + max(xs) + 70) * K
y0, y1 = (H1 - PY - max(ys) - 60) * K, (H1 - PY - min(ys) + 30) * K
out.crop((int(x0), int(y0), int(x1), int(y1))).save(OUT); print('ok', OUT)
