"""v6 카운터 픽업대 확대 미리보기 (2026-11-19 그림 다듬기): 게임과 같은 숫자로 픽업 소품 + 다 된 음식 두 개를 배경 위에 얹음.
CafeRoomView.Shift: pp = (ax 148, −12) · 소품 = pp + (0, CounterTopV6 10 − 2), 기준점 (폭/2, 아래에서 5) · 음식 아이콘 = pp + (i·12 − 3, 7 + (i%2)·2), 1.1배, 기준점 (폭/2, 0).
사용: python3 tools/design/v6_pickup_preview.py [소품 png] [out.png]   (월드 1px = 4px, 카운터 둘레만 자름)
"""
import json, sys
from PIL import Image
R = 'Assets/Resources/'
MAT = sys.argv[1] if len(sys.argv) > 1 else R + 'Sprites/Counter/pickup_mat.png'
OUT = sys.argv[2] if len(sys.argv) > 2 else 'docs/design/drafts/v6_counter_pickup.png'
K = 4
C = json.load(open(R + 'Data/cafe_v6.json', encoding='utf-8')); D = C['depths'][0]; PPU = C['ppu']
bg = Image.open(R + f"Sprites/Room/{D['day']}.png").convert('RGBA')
W1, H1 = round(bg.width / PPU), round(bg.height / PPU)
PX, PY = D['pivotX'] / PPU, D['pivotY'] / PPU
out = bg.resize((W1 * K, H1 * K), Image.LANCZOS)


def put(im, wx, wy, pivx, pivy, scale=1.0):
    if scale != 1.0: im = im.resize((round(im.width * scale), round(im.height * scale)), Image.NEAREST); pivx *= scale; pivy *= scale
    big = im.resize((im.width * K, im.height * K), Image.NEAREST)
    X = (PX + wx - pivx) * K; Y = (H1 - PY - wy - (im.height - pivy)) * K
    out.alpha_composite(big, (int(round(X)), int(round(Y))))


st = next(s for s in C['stations'] if s['role'] == 'pickup')
ppx, ppy = st['ax'], -12
mat = Image.open(MAT).convert('RGBA')
put(mat, ppx, ppy + 10 - 2, mat.width / 2, 5)
for i, m in enumerate(['cookie', 'muffin']):
    ic = Image.open(R + f'Sprites/Icons/menu_{m}.png').convert('RGBA')
    put(ic, ppx + (i - 0.5) * 12 - 3, ppy + 10 - 3 + (i % 2) * 2, ic.width / 2, 0, 1.1)
cx, cy = (PX + ppx) * K, (H1 - PY + 12) * K
out = out.crop((int(cx - 110 * K), int(cy - 70 * K), int(cx + 110 * K), int(cy + 30 * K)))
out.save(OUT); print('ok', OUT, out.size)
