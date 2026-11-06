"""마을 기본 화면 스타일 시험 (2026-11-06, 방향 v4: 사용자 참고 그림 1번의 분위기를 도트로).
1번 그림에서 가져올 것: 차분한 따뜻한 색(세이지 풀·베이지 흙길), 빈틈 없이 찬 마을(밭·울타리·과수원·개울·노점·소품),
카페는 지붕 있는 건물 하나, 동물들이 각자 일함. 그림은 따라 그리지 않고 분위기만.
기존 도트 함수(outdoor_px·village_px)와 손님·가구 그림을 그대로 써서 '지금 도구로 어디까지 되나'를 본다.
월드 540×960 → 2배 = 1080×1920, 위에 UI v5 띠·받침.
사용: python3 tools/design/village_style_test.py <out.png>
"""
import sys, random, math, json
from PIL import Image
import outdoor_px as op
op.set_theme('muted')
import village_px as vp
from outdoor_px import hx, mix

R = 'Assets/Resources/'
WW, WH = 540, 960
PV = {p['id']: p for p in json.load(open(R + 'Data/sprite_layout.json'))['furniture']}
rnd = random.Random(11)


def png(path):
    return Image.open(R + path).convert('RGBA')


def paste(cv, im, cx, by, pvx=None, pvy=0, flip=False):
    if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    pvx = im.width / 2 if pvx is None else pvx
    cv.im.alpha_composite(im, (int(round(cx - pvx)), int(round(by - (im.height - pvy)))))


def furn(cv, fid, cx, by, flip=False):
    im = png(f'Sprites/Furniture/{fid}.png'); pv = PV.get(fid)
    paste(cv, im, cx, by, pv['x'] if pv else None, pv['y'] if pv else 0, flip)


GS = 34   # 마을 화면 손님 크기 (실내 48px → 70%, 시험: BOX 축소 + 알파 정리. 정식이면 손보정)


def small(im, size=GS):
    im = im.resize((size, size), Image.BOX); px = im.load()
    for y in range(size):
        for x in range(size):
            r, g, b, a = px[x, y]; px[x, y] = (r, g, b, 255 if a > 110 else 0)
    return im


def guest(cv, gid, cx, by, view='', flip=False):
    cv.shadow_ellipse(cx + 2, by - 1, 8, 2, 0.25)
    paste(cv, small(png(f'Sprites/Guests/{gid}{view}.png')), cx, by + 1, flip=flip)


# ---------------------------------------------------------------- 카페 (지붕 있는 건물 하나)

def cafe(cv, cx, by):
    x0, x1, wy = vp.house(cv, cx, by, 168, 52, 50, vp.PLASTER, vp.ROOF_RED, 'plaster')
    vp.chimney(cv, x0 + 26, wy - 62, 16)
    vp.awning(cv, x0 + 6, cx - 18, wy + 6, 6, hx('#C9765A'))
    vp.awning(cv, cx + 18, x1 - 6, wy + 6, 6, hx('#C9765A'))
    vp.window(cv, x0 + 12, wy + 18, 22, 14, True, [op.FLOWERS[0], op.FLOWERS[1], op.FLOWERS[3]])
    vp.window(cv, x0 + 42, wy + 18, 22, 14, True, [op.FLOWERS[4], op.FLOWERS[0]])
    vp.window(cv, x1 - 64, wy + 18, 22, 14, True, [op.FLOWERS[1], op.FLOWERS[3]])
    vp.window(cv, x1 - 34, wy + 18, 22, 14, True, [op.FLOWERS[0], op.FLOWERS[4]])
    vp.door(cv, cx, by - 1, 16, 26)
    # 간판: 지붕 처마 가운데 나무 판 + 커피잔
    cv.d.rectangle([cx - 22, wy - 10, cx + 22, wy + 2], fill=vp.WOOD[2], outline=vp.INK)
    cv.d.line([(cx - 21, wy - 9), (cx + 21, wy - 9)], fill=vp.WOOD[3])
    cv.d.rectangle([cx - 6, wy - 7, cx + 3, wy - 1], fill=hx('#F4F1EA')); cv.d.rectangle([cx + 4, wy - 6, cx + 5, wy - 3], fill=hx('#F4F1EA'))
    for i in range(3): cv.set(cx - 5 + i * 3, wy - 9, hx('#F4F1EA'))
    # 문 옆 화분·칠판·나무통
    vp.pot(cv, cx - 14, by + 1, op.FLOWERS[0], rnd, True); vp.pot(cv, cx + 14, by + 1, op.FLOWERS[1], rnd, True)
    op.sign(cv, x0 - 2, by + 8)
    vp.barrel(cv, x1 + 6, by + 2); vp.crate(cv, x1 + 10, by + 10, [hx('#C98A4A'), hx('#E2B06A')])
    return x0, x1


def terrace_deck(cv, x0, x1, y0, y1):
    for y in range(y0, y1):
        for x in range(x0, x1):
            c = op.DECK[0] if (y - y0) % 6 == 5 else op.DECK[2 if ((x - x0) // 14 + (y - y0) // 6) % 2 else 1]
            if x >= x1 - 2 or y >= y1 - 2: c = mix(c, vp.INK, 0.3)
            cv.set(x, y, c)
    cv.d.rectangle([x0 - 1, y0 - 1, x1, y1], outline=vp.INK)


# ---------------------------------------------------------------- 길·밭 (v2: 굽은 띠 + 큰 밭)

def path_poly(cv, pts, half, stones=True):
    """꺾은선을 따라 흙길: 가장자리는 풀과 디더링, 가운데 디딤돌."""
    samples = []
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = int(max(abs(x1 - x0), abs(y1 - y0)) / 2) + 1
        for i in range(n): t = i / n; samples.append((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t))
    samples.append(pts[-1])
    done = set()
    for cx, cy in samples:
        for y in range(int(cy - half - 3), int(cy + half + 4)):
            for x in range(int(cx - half - 3), int(cx + half + 4)):
                u = math.hypot(x - cx, y - cy) / half
                if u > 1.12 or (x, y) in done: continue
                if 0 <= x < cv.w and 0 <= y < cv.h and cv.get(x, y) in DIRTS and (x, y) not in done: continue
                if u > 0.9 and op.bayer(x, y) < (u - 0.9) * 4.5: continue
                done.add((x, y))
                k = 1 if op.bayer(x // 2, y // 2) > 0.3 else 2
                if u > 0.84: k = 3 if (y > cy or x > cx) else 0
                cv.set(x, y, op.DIRT[k])
    if stones:
        for i in range(0, len(samples), 8):
            cx, cy = samples[i]; o = 4 if (i // 8) % 2 else -4
            op.stone(cv, int(cx - 6 + o), int(cy - 3), 11 + rnd.randrange(-1, 2), 7)


DIRTS = set(tuple(c) for c in op.DIRT)
SOIL = [hx('#5E4433'), hx('#6E5240'), hx('#7E6450')]


def field(cv, x0, y0, w, h, crop):
    """큰 밭: 나무 테두리 + 고랑 + 작물 줄 (양배추·당근·호박·밀)."""
    cv.shadow_rect(x0 + 3, y0 + h, x0 + w + 4, y0 + h + 3, 0.3)
    cv.d.rectangle([x0, y0, x0 + w, y0 + h], fill=op.TRUNK[1], outline=vp.INK)
    cv.d.rectangle([x0 + 2, y0 + 2, x0 + w - 2, y0 + h - 2], fill=SOIL[1])
    rows = (h - 6) // 12
    for r in range(rows):
        y = y0 + 8 + r * 12
        cv.d.line([(x0 + 3, y + 4), (x0 + w - 3, y + 4)], fill=SOIL[0]); cv.d.line([(x0 + 3, y - 2), (x0 + w - 3, y - 2)], fill=SOIL[2])
        for i, x in enumerate(range(x0 + 8 + (4 if r % 2 else 0), x0 + w - 6, 11)):
            if crop == 'cabbage':
                op.canopy(cv, [(x, y, 5.4, 0)], palette=[hx('#5E7A47'), hx('#7A9659'), hx('#98B275'), hx('#C3D3A0')], outline=hx('#3F5536'))
            elif crop == 'carrot':
                for a, b in ((0, -6), (-1, -5), (1, -5), (0, -4), (-2, -4), (2, -4), (-1, -3), (1, -3), (-3, -3), (3, -3)): cv.set(x + a, y + b, op.LEAF[2 + (a == 0)])
                cv.d.rectangle([x - 2, y - 2, x + 2, y + 1], fill=hx('#D27A3E'), outline=hx('#9A5228')); cv.set(x - 1, y - 1, hx('#E8A060'))
            elif crop == 'pumpkin':
                if i % 2: continue
                cv.d.ellipse([x - 5, y - 4, x + 5, y + 3], fill=hx('#D68A3E'), outline=hx('#7A4524'))
                cv.d.line([(x, y - 3), (x, y + 2)], fill=hx('#A8642E')); cv.set(x - 2, y - 2, hx('#F0B26A'))
                cv.d.line([(x, y - 6), (x + 1, y - 4)], fill=op.LEAF[1])
            elif crop == 'wheat':
                for dx in (-2, 0, 2):
                    for k in range(9): cv.set(x + dx + (k % 2), y - k, hx('#B8964A') if k < 5 else hx('#E3C77A'))
                    cv.set(x + dx - 1, y - 7, hx('#F0D88E')); cv.set(x + dx + 2, y - 7, hx('#F0D88E'))


def hay(cv, x, by):
    cv.shadow_ellipse(x + 4, by, 11, 3, 0.3)
    cv.d.ellipse([x - 9, by - 13, x + 9, by], fill=hx('#D9B969'), outline=hx('#7A5E2E'))
    for k in range(-6, 7, 3): cv.d.line([(x + k, by - 11), (x + k + 1, by - 2)], fill=hx('#B8964A'))
    cv.d.arc([x - 7, by - 12, x + 3, by - 4], 200, 300, fill=hx('#F0D88E'))


def log(cv, x, by):
    cv.shadow_rect(x + 2, by, x + 22, by + 2, 0.3)
    cv.d.rectangle([x, by - 6, x + 18, by], fill=op.TRUNK[1], outline=vp.INK)
    cv.d.ellipse([x + 15, by - 7, x + 21, by + 1], fill=hx('#D9B98A'), outline=vp.INK)
    cv.set(x + 18, by - 3, hx('#9C7A55')); cv.d.line([(x + 1, by - 5), (x + 14, by - 5)], fill=op.TRUNK[2])


def beehive(cv, x, by):
    cv.shadow_rect(x + 2, by, x + 14, by + 2, 0.3)
    cv.d.rectangle([x, by - 4, x + 12, by], fill=vp.WOOD[1], outline=vp.INK)
    for i, c in enumerate((hx('#E6C27A'), hx('#D6AE60'), hx('#E6C27A'))):
        cv.d.rectangle([x + 1, by - 8 - i * 4, x + 11, by - 4 - i * 4], fill=c, outline=vp.INK)
    cv.d.rectangle([x - 1, by - 18, x + 13, by - 16], fill=vp.WOOD[2], outline=vp.INK)


def scatter_flowers(cv, x0, y0, x1, y1, n):
    for _ in range(n):
        x, y = rnd.randrange(x0, x1), rnd.randrange(y0, y1)
        if cv.get(x, y) not in [tuple(c) for c in op.GRASS]: continue
        vp.flowers(cv, x, x + rnd.randrange(6, 14), y, rnd)


# ---------------------------------------------------------------- 장면

def build():
    cv = op.Canvas(WW, WH)
    op.grass(cv, rnd)
    objs = []                                                    # (by, 그리기)

    # 카페 앞마당(흙 광장) + 길: 마당 → 아래로 굽어 다리 → 장터 / 왼쪽 밭 · 오른쪽 과수원 가지
    for y in range(338, 398):
        for x in range(110, 431):
            u = ((x - 270) / 160) ** 2 + ((y - 362) / 34) ** 2
            if u > 1 or (u > 0.85 and op.bayer(x, y) < (u - 0.85) * 6): continue
            cv.set(x, y, op.DIRT[1 if op.bayer(x // 2, y // 2) > 0.3 else 2])
    path_poly(cv, [(270, 390), (262, 450), (248, 520), (262, 600), (272, 680), (266, 760), (270, 830), (270, 960)], 14)
    path_poly(cv, [(255, 470), (200, 470), (120, 468), (40, 470)], 12, stones=False)
    path_poly(cv, [(258, 560), (330, 566), (420, 562), (530, 566)], 12, stones=False)
    path_poly(cv, [(150, 330), (110, 300), (70, 262)], 10, stones=False)
    path_poly(cv, [(390, 330), (430, 300), (470, 262)], 10, stones=False)
    path_poly(cv, [(20, 830), (270, 836), (520, 828)], 12, stones=False)

    # 개울 + 다리
    sy = lambda x: 728 + 9 * math.sin(x / 64)
    op.stream(cv, sy, 0, WW, 13, rnd)
    bx = 270
    def plank_bridge():
        y0, y1 = int(sy(bx) - 16), int(sy(bx) + 15); x0, x1 = bx - 18, bx + 18
        cv.shadow_rect(x0 + 3, y0 + 2, x1 + 4, y1 + 3, 0.3)
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                c = op.DECK[0] if (y - y0) % 5 == 4 else op.DECK[2 if ((y - y0) // 5) % 2 == 0 else 1]   # 가로 판자 (개울을 건너는 방향)
                if x >= x1 - 1: c = mix(c, vp.INK, 0.25)
                cv.set(x, y, c)
        cv.d.rectangle([x0 - 1, y0 - 1, x1 + 1, y1 + 1], outline=vp.INK)
        for rx in (x0 - 3, x1 + 1):                                                   # 난간: 기둥 3 + 가로대
            cv.d.rectangle([rx, y0 - 6, rx + 2, y1], fill=op.TRUNK[2], outline=vp.INK)
            for py in (y0 - 8, (y0 + y1) // 2 - 4, y1 - 8): cv.d.rectangle([rx - 1, py, rx + 3, py + 8], fill=op.TRUNK[1], outline=vp.INK)
    objs.append((sy(bx) + 15, plank_bridge))

    # 위: 촘촘한 숲 띠
    for row, base in ((0, 52), (1, 84), (2, 118)):
        for x in range(-14 + row * 15, WW + 20, 30):
            if row == 2 and 150 < x < 390: continue                                 # 카페 지붕 뒤는 비움
            t = op.Tree(x + rnd.randrange(-5, 6), base + rnd.randrange(-6, 7), 1.0 + rnd.random() * 0.3, rnd)
            t.shadow(cv); objs.append((t.by, lambda t=t: t.draw(cv)))

    # 카페 (크게, 화면 위쪽 가운데)
    def big_cafe():
        x0, x1, wy = vp.house(cv, 270, 336, 252, 74, 72, vp.PLASTER, vp.ROOF_RED, 'plaster')
        vp.chimney(cv, x0 + 34, wy - 88, 20)
        vp.awning(cv, x0 + 8, 240, wy + 8, 8, hx('#C9765A')); vp.awning(cv, 300, x1 - 8, wy + 8, 8, hx('#C9765A'))
        for wx in (x0 + 16, x0 + 62, x1 - 92, x1 - 46):
            vp.window(cv, wx, wy + 24, 30, 20, True, [op.FLOWERS[0], op.FLOWERS[1], op.FLOWERS[3], op.FLOWERS[4]])
        vp.door(cv, 270, 335, 22, 38)
        cv.d.rectangle([236, wy - 14, 304, wy + 4], fill=vp.WOOD[2], outline=vp.INK)        # 간판
        cv.d.line([(237, wy - 13), (303, wy - 13)], fill=vp.WOOD[3])
        cv.d.rectangle([260, wy - 10, 274, wy - 1], fill=hx('#F4F1EA')); cv.d.rectangle([275, wy - 8, 277, wy - 4], fill=hx('#F4F1EA'))
        for i in range(3): cv.set(262 + i * 4, wy - 12, hx('#F4F1EA'))
        for x in (246, 294): vp.pot(cv, x, 337, op.FLOWERS[0 if x < 270 else 1], rnd, True)
        op.sign(cv, 222, 352)
        vp.barrel(cv, x1 + 8, 338); vp.crate(cv, x1 + 2, 346, [hx('#C98A4A'), hx('#E2B06A')]); vp.sack(cv, x0 - 6, 340)
    objs.append((336, big_cafe))
    # 양옆: 사장님 집(왼쪽 위) · 가구 공방(오른쪽 위) + 작은 텃밭·꽃밭·우물
    objs.append((258, lambda: (vp.house(cv, 66, 258, 92, 34, 38, vp.PLASTER, vp.ROOF_TEAL, 'plank'),
                               vp.window(cv, 34, 238, 14, 11, True, [op.FLOWERS[4], op.FLOWERS[0]]), vp.door(cv, 82, 257, 12, 18),
                               vp.chimney(cv, 92, 176, 14), vp.pot(cv, 108, 260, op.FLOWERS[4], rnd), vp.barrel(cv, 20, 262))))
    objs.append((258, lambda: (vp.house(cv, 474, 258, 96, 34, 38, vp.STONEW, vp.ROOF_BROWN, 'stone'),
                               vp.door(cv, 474, 257, 16, 20, arch=False), vp.window(cv, 436, 238, 12, 11), vp.window(cv, 498, 238, 12, 11),
                               vp.crate(cv, 520, 266), vp.sack(cv, 428, 266), log(cv, 500, 272))))
    objs.append((300, lambda: op.flower_bed(cv, 20, 286, 70, 18, rnd)))
    objs.append((300, lambda: op.flower_bed(cv, 452, 286, 70, 18, rnd)))
    objs.append((436, lambda: vp.v_well(cv, 440, 436, rnd)))
    objs.append((440, lambda: op.flower_bed(cv, 330, 420, 56, 18, rnd)))
    objs.append((442, lambda: op.flower_bed(cv, 480, 424, 50, 18, rnd)))
    objs.append((432, lambda: vp.v_notice_board(cv, 90, 432, rnd)))
    objs.append((444, lambda: hay(cv, 160, 446))); objs.append((446, lambda: hay(cv, 182, 450)))
    objs.append((438, lambda: guest(cv, 'dog_c', 128, 444, '_side')))
    chair_l = (png('Sprites/Furniture/basic_chair_px.png'), PV['basic_chair_px']['x'], PV['basic_chair_px']['y'])
    chair_r = (png('Sprites/Furniture/basic_chair_mx.png'), PV['basic_chair_mx']['x'], PV['basic_chair_mx']['y'])
    objs.append((384, lambda: op.parasol(cv, 160, 384, hx('#C9765A'), chair_l, chair_r)))
    objs.append((384.5, lambda: guest(cv, 'cat_a', 138, 384, '_side', True)))
    objs.append((384, lambda: op.parasol(cv, 380, 384, hx('#7FA6B8'), chair_l, chair_r)))
    objs.append((384.5, lambda: guest(cv, 'rabbit_b', 402, 384, '_side')))
    objs.append((402, lambda: paste(cv, small(png('Sprites/Owner/owner_front.png'), int(png('Sprites/Owner/owner_front.png').width * 0.7)), 284, 404)))       # 사장님: 문 앞에서 배달
    for x, y in ((40, 300), (500, 300), (40, 380), (505, 392)):
        b = op.Bush(x, y, 10 + rnd.randrange(0, 4), rnd); b.shadow(cv); objs.append((y, lambda b=b: b.draw(cv)))

    # 왼쪽: 울타리 친 큰 밭 (양배추·당근 / 호박·밀) + 일하는 손님
    for (x0, y0, w, h, c) in ((24, 492, 100, 62, 'cabbage'), (132, 492, 100, 62, 'carrot'), (24, 572, 100, 62, 'pumpkin'), (132, 572, 100, 62, 'wheat')):
        objs.append((y0 + 1, lambda a=(x0, y0, w, h, c): field(cv, *a)))
    objs.append((488, lambda: vp.fence(cv, 18, 238, 488)))
    objs.append((650, lambda: vp.fence(cv, 18, 238, 650)))
    objs.append((560, lambda: guest(cv, 'rabbit_a', 128, 566, '_side')))                         # 고랑 사이에서 물 주기
    objs.append((566, lambda: [cv.set(116 - k, 548 + k * 2, op.WATER[3]) for k in range(4)]))
    objs.append((640, lambda: guest(cv, 'squirrel_b', 80, 642, '_back')))
    objs.append((644, lambda: vp.crate(cv, 96, 646, [hx('#D68A3E'), hx('#E8A060')])))
    objs.append((672, lambda: hay(cv, 40, 676))); objs.append((674, lambda: hay(cv, 62, 680)))
    objs.append((684, lambda: log(cv, 190, 688)))

    # 오른쪽: 과수원 (열매 나무 6) + 벌통 + 울타리
    for i, (x, y) in enumerate(((330, 528), (395, 524), (465, 530), (340, 640), (410, 646), (480, 640))):
        t = op.Tree(x, y, 0.95, rnd); t.shadow(cv)
        col = hx('#C8513E') if i % 2 == 0 else hx('#D9B44A')
        def draw_fruit(t=t, col=col):
            t.draw(cv)
            for _ in range(9):
                a = rnd.uniform(0, 6.28); r = rnd.uniform(0, t.R * 0.75)
                fx, fy = int(t.cx + math.cos(a) * r), int(t.by - t.trunk - t.R * 0.7 + math.sin(a) * r * 0.7)
                cv.d.rectangle([fx, fy, fx + 2, fy + 2], fill=col); cv.set(fx, fy, mix(col, (255, 255, 255), 0.45))
        objs.append((y, draw_fruit))
    objs.append((660, lambda: vp.fence(cv, 300, 530, 660)))
    objs.append((590, lambda: beehive(cv, 506, 590))); objs.append((592, lambda: beehive(cv, 522, 596)))
    objs.append((592, lambda: guest(cv, 'bear_b', 372, 594)))
    objs.append((596, lambda: vp.crate(cv, 388, 598, [hx('#C8513E'), hx('#E07A5F')])))

    # 가운데 길가: 벤치·가로등·고슴도치 쉬는 중
    objs.append((470, lambda: op.lamp(cv, 292, 470)))
    objs.append((690, lambda: op.lamp(cv, 236, 690)))
    objs.append((640, lambda: vp.bench(cv, 286, 636)))
    objs.append((637, lambda: guest(cv, 'hedgehog_a', 298, 634)))

    # 개울: 다리 위 펭귄, 둑 버섯, 오른쪽 연못가 부엉이
    objs.append((sy(bx) + 16, lambda: guest(cv, 'penguin_a', bx + 2, int(sy(bx) + 6))))
    def duck(x, y, s=1):
        cv.d.ellipse([x - 4 * s, y - 3 * s, x + 4 * s, y + 2 * s], fill=hx('#F4EFE4'), outline=vp.INK)
        cv.d.ellipse([x + 2 * s, y - 6 * s, x + 6 * s, y - 2 * s], fill=hx('#F4EFE4'), outline=vp.INK)
        cv.set(x + 6 * s, y - 4 * s, hx('#E8A040')); cv.set(x + 7 * s, y - 4 * s, hx('#E8A040'))
    for i, (x, sz) in enumerate(((120, 1), (106, 0.7), (96, 0.7), (420, 1))):
        objs.append((sy(x) + 4, lambda a=x, b=sz: duck(a, int(sy(a) + 2), b) if b == 1 else (
            cv.d.ellipse([a - 3, sy(a) - 1, a + 3, sy(a) + 3], fill=hx('#E8CF6A'), outline=vp.INK), cv.set(a + 3, int(sy(a)), hx('#E8A040')))))
    for x in (40, 130, 380, 470, 520): objs.append((sy(x) - 14, lambda a=x: op.mushrooms(cv, a, int(sy(a) - 15))))

    # 아래: 장터
    objs.append((808, lambda: op.g_fruit_stall(cv, 100, 808, rnd)))
    objs.append((810, lambda: vp.v_market(cv, 200, 812, rnd)))
    objs.append((812, lambda: vp.v_bakery(cv, 360, 812, rnd)))
    objs.append((812, lambda: op.g_food_truck(cv, 480, 812, rnd)))
    objs.append((830, lambda: guest(cv, 'bear_a', 92, 832, '_back')))                  # 과일 노점에서 고르기
    objs.append((852, lambda: guest(cv, 'dog_a', 228, 852, '_side', True)))           # 수레 끌고 감
    objs.append((854, lambda: (vp.crate(cv, 240, 856, [hx('#C8513E'), hx('#D9B44A')]), cv.d.ellipse([238, 854, 244, 860], fill=vp.WOOD[0], outline=vp.INK), cv.d.ellipse([250, 854, 256, 860], fill=vp.WOOD[0], outline=vp.INK))))
    objs.append((826, lambda: guest(cv, 'cat_c', 352, 828, '_back')))                 # 빵집 앞
    objs.append((846, lambda: vp.bench(cv, 430, 846)))
    objs.append((847, lambda: guest(cv, 'owl_a', 442, 844)))                          # 벤치에서 쉬기
    for x, y in ((150, 822), (300, 824), (520, 830), (30, 850)):                      # 장터 소품 무리
        objs.append((y, lambda a=x, b=y: (vp.barrel(cv, a, b), vp.sack(cv, a + 12, b + 2), vp.pot(cv, a - 10, b + 1, op.FLOWERS[3], rnd))))
    for x in (60, 170, 380, 480):                                                       # 개울가 돌·갈대 무리
        objs.append((sy(x) + 20, lambda a=x: (op.stone(cv, a, int(sy(a) + 16), 10, 6), op.stone(cv, a + 9, int(sy(a) + 19), 7, 5))))
    for x in (40, 300, 520):
        b = op.Bush(x, 920 + rnd.randrange(-6, 6), 11, rnd); b.shadow(cv); objs.append((b.by, lambda b=b: b.draw(cv)))
    for x, y in ((12, 760), (528, 770)):
        t = op.Tree(x, y, 1.0, rnd); t.shadow(cv); objs.append((y, lambda t=t: t.draw(cv)))

    for _, f in sorted(objs, key=lambda t: t[0]): f()
    scatter_flowers(cv, 0, 100, WW, 960, 70)

    # 색 보정: 1번 그림처럼 살짝 바래고 따뜻하게
    im = cv.im.convert('RGB')
    px = im.load()
    for y in range(WH):
        for x in range(WW):
            r, g, b = px[x, y]; l = (r + g + b) / 3
            r, g, b = r * 0.88 + l * 0.12, g * 0.88 + l * 0.12, b * 0.88 + l * 0.12          # 채도 조금 낮춤
            px[x, y] = (min(255, int(r * 1.03 + 4)), min(255, int(g * 1.0 + 2)), int(b * 0.92))
    return im.convert('RGBA')


if __name__ == '__main__':
    out = sys.argv[1]
    world = build()
    screen = world.resize((WW * 2, WH * 2), Image.NEAREST)
    import ui_preview_v5 as u5
    u5.top_bar(screen); u5.dock(screen)
    k = 3
    u5.bubble(screen, (138 * 2, (384 - 50) * 2), 'menu_latte', k, ready=True)
    u5.bubble(screen, (402 * 2, (384 - 50) * 2), 'menu_tea', k)
    screen.convert('RGB').save(out)
    world.save(out.replace('.png', '_월드.png'))
    print('ok', out)
