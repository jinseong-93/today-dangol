"""v6 카운터 미리보기 (2026-11-09): 실제 카페 방 그림 위에 게임과 같은 배치 숫자로 카운터·사장님·손님을 얹어 봄.
칸 (x,y) 중심 = (x·48+24, −(y·24+12)), 방 그림 픽셀 = (pivotX + wx, imgH − pivotY − wy). 카운터 기준점 = 그림 아래 가운데 위로 5px(그림자).
사용: python3 tools/design/counter_preview.py [출력.png] [방 키]
"""
import json, os, sys
from PIL import Image
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
R = os.path.join(ROOT, 'Assets/Resources')
out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'docs/design/drafts/v6_counter_preview.png')
key = sys.argv[2] if len(sys.argv) > 2 else 'room_v4_7x10'
lay = json.load(open(os.path.join(R, 'Data/sprite_layout.json')))
cfg = json.load(open(os.path.join(R, 'Data/config.json')))
room = next(r for r in lay['rooms'] if r['key'] == key)
bg = Image.open(os.path.join(R, 'Sprites/Room', key + '.png')).convert('RGBA')
H = room['imgH']
def px(wx, wy): return (room['pivotX'] + wx, H - room['pivotY'] - wy)
def cell(x, y): return (x * 48 + 24, -(y * 24 + 12))
def put(im, wx, wy, pivx, pivy):
    X, Y = px(wx, wy)
    bg.alpha_composite(im, (int(round(X - pivx)), int(round(Y - (im.height - pivy)))))

st = cfg['shift']['stations']
xs = sorted(s['x'] for s in st)
for s in sorted(st, key=lambda s: s['x']):
    left = s['x'] - 1 not in xs; right = s['x'] + 1 not in xs
    suf = '_lr' if left and right else '_l' if left else '_r' if right else ''
    name = {'machine': 'counter_machine', 'pickup': 'counter_pickup', 'kitchen': 'counter_kitchen'}.get(s['role'], 'counter_plain')
    im = Image.open(os.path.join(R, 'Sprites/Counter', name + suf + '.png')).convert('RGBA')
    wx, wy = cell(s['x'], s['y'])
    put(im, wx, wy, im.width / 2, 5)
    if s['role'] == 'pickup':
        for i, m in enumerate(('cookie', 'cookie')):
            ic = Image.open(os.path.join(R, f'Sprites/Icons/menu_{m}.png')).convert('RGBA')
            ic = ic.resize((int(ic.width * 0.85), int(ic.height * 0.85)), Image.NEAREST)
            put(ic, wx + (i - 0.5) * 12 - 6, wy + 2 + (i % 2) * 4 + 22, ic.width / 2, 0)
# 사장님 (머신 앞), 손님 하나 (테이블 쪽 앉은 자리 대신 서 있는 모습으로 크기 비교)
own = Image.open(os.path.join(R, 'Sprites/Owner/owner_back.png')).convert('RGBA')
wx, wy = cell(2, 1); put(own, wx, wy - 4, own.width / 2, 1)
g = Image.open(os.path.join(R, 'Sprites/Guests/cat_a.png')).convert('RGBA')
wx, wy = cell(4, 2); put(g, wx, wy, lay['guestPivotX'], lay['guestPivotY'])
X0, Y0 = px(-10, 70); X1, Y1 = px(7 * 48 + 10, -5 * 24)
crop = bg.crop((int(X0), int(Y0), int(X1), int(Y1)))
crop = crop.resize((crop.width * 3, crop.height * 3), Image.NEAREST)
os.makedirs(os.path.dirname(out), exist_ok=True)
crop.save(out); print(out, crop.size)
