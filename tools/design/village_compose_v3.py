"""마을 기본 화면 구성 v3 (2026-11-06): 모든 조각을 같은 픽셀 크기로 — 1칸 = 화면 4px (월드 270×480).
v2 검토(5/10): "조각마다 픽셀 밀도가 달라 잘라 붙인 화면" → 배경판을 원래 격자(4px)로 다시 찍고, 건물·노점·작물·다리는 절반(외곽선 우선),
손님은 24px로. 배경판에 남은 물건은 조각을 놓거나 옆 땅을 복사해 가림. 끊긴 흙길은 다리까지 이음.
사용: python3 tools/design/village_compose_v3.py <out.png>
"""
import sys
from collections import Counter
from PIL import Image, ImageDraw
sys.argv = [sys.argv[0], '/dev/null'] + sys.argv[1:]
import ui_preview_v5 as u5

OUT = sys.argv[2]
R = 'Assets/Resources/'
D = 'docs/design/gem_refs/village/results/'
WW, WH, K = 270, 480, 4


def grid_sample(im, px):
    """px칸마다 가장 많은 색 (가장자리 섞인 색 버림)."""
    im = im.convert('RGB'); w, h = im.width // px, im.height // px; p = im.load()
    out = Image.new('RGB', (w, h)); q = out.load()
    for y in range(h):
        for x in range(w):
            cs = [p[x * px + i, y * px + j] for i in range(1, px - 1) for j in range(1, px - 1)]
            q[x, y] = Counter(cs).most_common(1)[0][0]
    return out


def half(im):
    w, h = im.width // 2, im.height // 2; out = Image.new('RGBA', (w, h)); p = im.load(); q = out.load()
    for y in range(h):
        for x in range(w):
            op = [p[2 * x + i, 2 * y + j] for i in (0, 1) for j in (0, 1) if p[2 * x + i, 2 * y + j][3] > 0]
            if len(op) < 2: q[x, y] = (0, 0, 0, 0); continue
            dark = min(op, key=lambda c: sum(c[:3]))
            q[x, y] = dark if sum(dark[:3]) < 200 and len(op) < 4 else Counter(op).most_common(1)[0][0]
    return out


def small(im, size):
    im = im.resize((size, size), Image.BOX); px = im.load()
    for y in range(size):
        for x in range(size):
            r, g, b, a = px[x, y]; px[x, y] = (r, g, b, 255 if a > 110 else 0)
    return im


ground = grid_sample(Image.open(D + 'ground_try1.webp'), 4)                 # 279×500
ground = ground.quantize(colors=48, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert('RGBA')
ox, oy = (ground.width - WW) // 2, (ground.height - WH) // 2
world = ground.crop((ox, oy, ox + WW, oy + WH))
L = lambda n: Image.open(D + n + '.png').convert('RGBA')


def clone(box, dx, dy):
    x0, y0, x1, y1 = box
    world.paste(world.crop((x0 + dx, y0 + dy, x1 + dx, y1 + dy)), (x0, y0))


# 배경판에 남은 물건 (v2 좌표의 절반): 소풍 깔개·곰, 작은 동물, 수레 토끼, 자루
clone((63, 403, 116, 444), -49, 0)
clone((191, 419, 209, 438), 20, 0)
clone((136, 278, 152, 296), 0, -22)

# 흙길 잇기: 위 돌길 끝(개울 북쪽) → 다리 → 아래 흙길 (배경판 흙색으로)
dirt = world.getpixel((150, 170))[:3]; dirt_d = world.getpixel((150, 172))[:3]
dd = ImageDraw.Draw(world)
for pts in ([(196, 318), (178, 332), (156, 344), (146, 354)], [(136, 370), (128, 382), (120, 392)]):
    dd.line(pts, fill=dirt + (255,), width=11, joint='curve')
    for (x, y) in pts[1:-1]: dd.ellipse([x - 3, y - 2, x + 3, y + 2], fill=(150, 140, 120, 255), outline=(110, 100, 86, 255))   # 디딤돌

items = []
def put(im, cx, by): items.append((by, im, cx))

# 밭: 흙 바닥(사선 마름모) + 작물 (절반의 절반)
bed = Image.new('RGBA', world.size, (0, 0, 0, 0)); bd = ImageDraw.Draw(bed)
poly = [(22, 219), (85, 184), (150, 220), (87, 256)]
bd.polygon(poly, fill=(92, 64, 48, 255), outline=(52, 36, 28, 255))
bd.line([poly[3], poly[2]], fill=(52, 36, 28, 255), width=1)
world.alpha_composite(bed)
wheat = L('cropstage_3'); w3 = wheat.crop((0, wheat.height * 2 // 3 - 4, wheat.width, wheat.height)); w3 = half(half(w3.crop(w3.getbbox())))
cr = {n: half(L(n)) for n in ('crop_1_half', 'crop_2_half', 'crop_3_half')}
names = ['crop_1_half', 'crop_2_half', 'crop_3_half', 'w', 'crop_1_half', 'crop_3_half', 'crop_2_half', 'w', 'crop_1_half', 'crop_2_half', 'crop_3_half', 'w']
k = 0
for r in range(3):
    for c in range(4):
        n = names[k]; k += 1
        put(w3 if n == 'w' else cr[n], 86 + (c - r) * 15 - 15, 200 + (c + r) * 8)

# 건물: 카페 가운데 위, 사장님 집 왼쪽, 공방 오른쪽 (절반)
put(half(L('cafe_side_2')), 115, 151)
put(half(L('workshop_2')).resize((58, 62), Image.NEAREST) if False else half(L('workshop_2')), 33, 160)
put(half(L('workshop_1')), 236, 176)

# 다리 (절반의 절반) · 과일나무 (절반) · 장터 노점 (절반의 절반)
put(half(half(L('bridge_2'))), 140, 366)
put(half(L('tree_1')), 119, 330); put(half(L('tree_2')), 215, 320); put(half(L('tree_3')), 247, 325)
put(half(L('stall_1_half')), 71, 421); put(half(L('stall_2_half')), 113, 426); put(half(L('stall_3_half')), 202, 416)
put(half(L('tree_1')), 241, 433)

# 손님 24px · 사장님
G = lambda gid, view='': small(Image.open(R + f'Sprites/Guests/{gid}{view}.png').convert('RGBA'), 24)
put(G('cat_a'), 98, 166); put(G('rabbit_b'), 131, 168)
put(G('rabbit_a', '_side'), 150, 226)
put(G('bear_b'), 212, 340)
put(G('penguin_a'), 140, 360)
put(G('dog_a', '_side'), 150, 432); put(G('cat_c', '_back'), 93, 430)
put(G('hedgehog_a'), 178, 250); put(G('squirrel_b', '_back'), 60, 262)
owner = Image.open(R + 'Sprites/Owner/owner_front.png').convert('RGBA')
put(small(owner, 26), 118, 186)

for by, im, cx in sorted(items, key=lambda t: t[0]):
    world.alpha_composite(im, (int(cx - im.width / 2), int(by - im.height)))
world.save(OUT.replace('.png', '_월드.png'))
screen = world.resize((WW * K, WH * K), Image.NEAREST)
u5.top_bar(screen); u5.dock(screen)
u5.bubble(screen, (98 * K, (166 - 24) * K), 'menu_latte', 3, ready=True)
u5.bubble(screen, (131 * K, (168 - 24) * K), 'menu_tea', 3)
u5.bubble(screen, (212 * K, (340 - 24) * K), 'menu_cookie', 3)
screen.convert('RGB').save(OUT); print('ok', OUT, ground.size)
