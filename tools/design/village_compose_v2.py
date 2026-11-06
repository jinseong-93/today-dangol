"""마을 기본 화면 구성 v2 (2026-11-06, 방향 v4): Gemini '땅만 남긴 배경판'(도트 540×960) 위에 Gemini 조각(떼어 낸 도트)과 우리 손님(마을 34px)을 놓음.
배경판에 남은 물건(흐린 밭·소풍 곰·벤치 부엉이 등)은 그 자리에 밭·노점·나무를 놓아 가림. 깊이 = 바닥 y 순서.
사용: python3 tools/design/village_compose_v2.py <out.png>   (월드 그림은 <out>_월드.png)
"""
import sys
from PIL import Image
sys.argv = [sys.argv[0], '/dev/null'] + sys.argv[1:]          # ui_preview_v4가 argv[1]을 읽음
import ui_preview_v5 as u5
from collections import Counter


def half(im):
    """2×2 → 1 (외곽선 우선): 노점·작물·다리처럼 원래 손님보다 큰 조각."""
    w, h = im.width // 2, im.height // 2; out = Image.new('RGBA', (w, h)); p = im.load(); q = out.load()
    for y in range(h):
        for x in range(w):
            op = [p[2 * x + i, 2 * y + j] for i in (0, 1) for j in (0, 1) if p[2 * x + i, 2 * y + j][3] > 0]
            if len(op) < 2: q[x, y] = (0, 0, 0, 0); continue
            dark = min(op, key=lambda c: sum(c[:3]))
            q[x, y] = dark if sum(dark[:3]) < 200 and len(op) < 4 else Counter(op).most_common(1)[0][0]
    return out


def small(im, size=34):
    im = im.resize((size, size), Image.BOX); px = im.load()
    for y in range(size):
        for x in range(size):
            r, g, b, a = px[x, y]; px[x, y] = (r, g, b, 255 if a > 110 else 0)
    return im

OUT = sys.argv[2]
R = 'Assets/Resources/'
D = 'docs/design/gem_refs/village/results/'
world = Image.open(D + 'ground_540x960.png').convert('RGBA')
L = lambda n: Image.open(D + n + '.png').convert('RGBA')

# 배경판에 남은 물건 지우기: 옆의 깨끗한 땅을 복사해 덮음 (박스, 원본 위치로의 이동)
def clone(box, dx, dy):
    x0, y0, x1, y1 = box
    world.paste(world.crop((x0 + dx, y0 + dy, x1 + dx, y1 + dy)), (x0, y0))
clone((126, 806, 232, 888), -98, 0)       # 소풍 깔개·곰 → 왼쪽 흙길
clone((382, 838, 418, 876), 40, 0)         # 작은 동물 → 오른쪽 풀

items = []   # (바닥 y, 그림, 가운데 x)
def put(im, cx, by): items.append((by, im, cx))

# 위: 카페(가운데) · 사장님 집(왼쪽) · 가구 공방(오른쪽) — 흙길 윗끝에
put(L('cafe_side_2'), 230, 302)
put(half(L('workshop_2')) if False else L('workshop_2').resize((L('workshop_2').width * 3 // 4, L('workshop_2').height * 3 // 4), Image.NEAREST), 62, 318)
put(L('workshop_1').resize((L('workshop_1').width * 3 // 4, L('workshop_1').height * 3 // 4), Image.NEAREST), 470, 352)

# 왼쪽 밭: 흐린 밭 자리를 작물 칸(사선 격자)으로 덮음
crops = ['crop_1_half', 'crop_2_half', 'crop_3_half', 'cropstage_3_wheat', 'crop_1_half', 'crop_3_half', 'crop_2_half', 'cropstage_3_wheat', 'crop_1_half']
wheat = L('cropstage_3'); wheat = half(wheat.crop((0, wheat.height * 2 // 3 - 4, wheat.width, wheat.height)).crop(wheat.crop((0, wheat.height * 2 // 3 - 4, wheat.width, wheat.height)).getbbox()))
# 흙 바닥(사선 마름모): 배경판의 흐린 밭 자국·박힌 토끼를 덮음
from PIL import ImageDraw
SOIL = [(74, 50, 38), (92, 64, 48), (108, 78, 58)]
bed = Image.new('RGBA', world.size, (0, 0, 0, 0)); bd = ImageDraw.Draw(bed)
poly = [(44, 438), (170, 368), (300, 440), (174, 512)]
bd.polygon(poly, fill=SOIL[1] + (255,), outline=(52, 36, 28, 255))
bp = bed.load()
for y in range(360, 520):
    for x in range(40, 305):
        if bp[x, y][3] and bp[x, y][:3] == SOIL[1] and ((x // 3 + y // 2) % 5 == 0): bp[x, y] = SOIL[0] + (255,)   # 고랑 결
bd.line([poly[3], poly[2]], fill=(52, 36, 28, 255), width=2); bd.line([poly[0], poly[3]], fill=(60, 42, 32, 255), width=2)
world.alpha_composite(bed)
crops = (crops * 2)[:12]
k = 0
for r in range(3):
    for c in range(4):
        n = crops[k]; k += 1
        im = wheat if 'wheat' in n else L(n)
        cx = 172 + (c - r) * 30 - 30; by = 400 + (c + r) * 16
        put(im, cx, by)

# 다리: 흙길이 개울을 건너는 자리 (절반 크기)
put(half(L('bridge_2')), 262, 742)

# 과일나무: 오른쪽 개울가 + 수레 토끼 자리 가림
put(L('tree_1'), 238, 660); put(L('tree_2'), 430, 640); put(L('tree_3'), 494, 650)

# 아래 장터: 소풍 곰 자리 · 벤치 부엉이 자리 · 둥근 흙자리 (노점 절반)
put(L('stall_1_half'), 142, 842); put(L('stall_2_half'), 226, 852); put(L('stall_3_half'), 404, 832)
put(L('tree_1'), 482, 866)

# 우리 손님 (마을 34px)
G = lambda gid, view='': small(Image.open(R + f'Sprites/Guests/{gid}{view}.png').convert('RGBA'))
put(G('cat_a'), 196, 330); put(G('rabbit_b'), 262, 334)          # 카페 앞
put(G('rabbit_a', '_side'), 292, 452)                            # 밭 가장자리에서 물 주기
put(G('bear_b'), 470, 690)                                       # 과수원
put(G('penguin_a'), 262, 728)                                    # 다리 위
put(G('dog_a', '_side'), 300, 862); put(G('cat_c', '_back'), 186, 858)   # 장터
owner = Image.open(R + 'Sprites/Owner/owner_front.png').convert('RGBA')
put(owner.resize((owner.width * 7 // 10, owner.height * 7 // 10), Image.BOX), 236, 372)

for by, im, cx in sorted(items, key=lambda t: t[0]):
    world.alpha_composite(im, (int(cx - im.width / 2), int(by - im.height)))
world.save(OUT.replace('.png', '_월드.png'))
screen = world.resize((1080, 1920), Image.NEAREST)
u5.top_bar(screen); u5.dock(screen)
u5.bubble(screen, (196 * 2, (330 - 36) * 2), 'menu_latte', 3, ready=True)
u5.bubble(screen, (262 * 2, (334 - 36) * 2), 'menu_tea', 3)
u5.bubble(screen, (470 * 2, (690 - 36) * 2), 'menu_cookie', 3)
screen.convert('RGB').save(OUT); print('ok', OUT)
