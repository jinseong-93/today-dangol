"""v6 '마을 속 카페'에 직원을 세워 본 그림 (2026-11-10, 사용자 "추천하는 방향으로 진행해줘" — 확대 그림 말고 게임 크기에서 어색한지 보려고).
Unity 없이 게임과 같은 숫자로: 배경 cafe_v6_day_11(ppu 2.625 · 기준점은 Data/cafe_v6.json) · 칸 48×24 · 손님 SitPos(+12 −17) · 직원·사장님 기준점 = 아래 가운데 1px 위.
폰 화면처럼 폭 1080에 맞춰 약 2.54배 → 여기서는 월드 1px = 3px(도트는 점 그대로, 배경은 부드럽게).
직원 9장을 다 보이게 세움: 여우 앞(머신 왼쪽) · 옆(커피를 들고) · 뒤 / 수달 앞(픽업대 앞) · 옆(쿠키를 들고 가는 중) · 뒤 / 너구리 앞(그릇 옆) · 옆 · 뒤.
사용: python3 tools/design/v6_staff_preview.py [out.png]
"""
import json, os, sys
OUT = sys.argv[1] if len(sys.argv) > 1 else 'docs/design/drafts/v6_staff_in_cafe.png'
sys.argv = [sys.argv[0], '/dev/null']
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ui_preview_v4 as v
from ui_preview_v4 import R, place, cellc
from PIL import Image

K = 3
C = json.load(open(R + 'Data/cafe_v6.json', encoding='utf-8')); D = C['depths'][0]; PPU = C['ppu']
bg = Image.open(R + f"Sprites/Room/{D['day']}.png").convert('RGBA')
W1, H1 = round(bg.width / PPU), round(bg.height / PPU)                 # 월드 px 크기
r = {'pivotX': D['pivotX'] / PPU, 'pivotY': D['pivotY'] / PPU}
layer = Image.new('RGBA', (W1, H1), (0, 0, 0, 0))                       # 도트는 1배로 얹고 나중에 3배 (점 그대로)
GP = v.LAYOUT


def put(im, wx, wy, pivx, pivy, flip=False):
    if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    X = r['pivotX'] + wx; Y = H1 - r['pivotY'] - wy
    layer.alpha_composite(im, (int(round(X - pivx)), int(round(Y - (im.height - pivy)))))


def spr(folder, name): return Image.open(R + f'Sprites/{folder}/{name}.png').convert('RGBA')


def actor(folder, name, x, y, flip=False, icon=None):
    im = spr(folder, name); wx, wy = cellc(x, y)
    put(im, wx, wy, im.width / 2, 1, flip)
    if icon:
        ic = spr('Icons', icon); put(ic, wx, wy + 56, ic.width / 2, 0)


# 그리는 순서 = 뒤(y 작은 줄)부터
items = []
for tx in (1, 4):
    for cx in (tx, tx + 1): items.append((5, 0, lambda cx=cx: place(layer, r, 'basic_chair_py', *cellc(cx, 5))))
    items.append((6, 0, lambda tx=tx: place(layer, r, 'table_wide', *cellc(tx, 6))))
for gid, x in (('cat_a', 1), ('rabbit_a', 2), ('penguin_a', 4), ('bear_b', 5)):
    def g(gid=gid, x=x):
        im = spr('Guests', gid); wx, wy = cellc(x, 5)
        put(im, wx, wy + 12 - 17, GP['guestPivotX'], GP['guestPivotY'])
    items.append((5, 1, g))
items.append((2, 2, lambda: actor('Owner', 'owner_back', 1, 2)))
items.append((2, 2, lambda: actor('Staff', 'server', 4, 2)))
items.append((2, 2, lambda: actor('Staff', 'cook', 0, 2)))
items.append((4, 2, lambda: actor('Staff', 'cook_side', 3, 9, icon='menu_coffee')))
items.append((9, 2, lambda: actor('Staff', 'cook_back', 5.5, 9.3)))
items.append((3, 2, lambda: actor('Staff', 'server_side', 3, 4, icon='menu_cookie')))
items.append((3, 2, lambda: actor('Staff', 'server_back', 6, 3)))
items.append((7, 2, lambda: actor('Staff', 'busser', 6, 7)))
items.append((8, 2, lambda: actor('Staff', 'busser_side', 3, 8, flip=True)))
items.append((8, 2, lambda: actor('Staff', 'busser_back', 0, 8)))
items.append((9, 2, lambda: actor('Guests', 'owl_c', 1, 10)))
for _, _, f in sorted(items, key=lambda t: (t[0], t[1])): f()

out = bg.resize((W1 * K, H1 * K), Image.LANCZOS)
out.alpha_composite(layer.resize((W1 * K, H1 * K), Image.NEAREST))
# 카페 안만 (위 나무·아래 정원은 조금만)
top = int((H1 - r['pivotY'] - 150) * K); bot = int((H1 - r['pivotY'] + 11 * 24 + 40) * K)
out = out.crop((0, max(0, top), out.width, min(out.height, bot)))
out.save(OUT); print('ok', OUT, out.size)
