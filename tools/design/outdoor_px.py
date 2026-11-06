"""카페 바깥(숲·지붕·테라스·정원 길) 도트 그리기 — 2026-11-04 사용자 결정: 야외 미리보기 방향으로 퀄리티 올리기.
export_topdown.py가 방 그림을 이 모듈의 wrap()으로 감싸 한 장의 장면으로 만든다.

그리는 규칙 (도트 품질)
- 빛은 왼쪽 위에서. 둥근 것(나무 잎·덤불)은 공 모양 높이로 명암을 계산해 4단 + 베이어 디더링.
- 그림자는 검은 반투명 대신 '바닥 색을 어둡게' 바꿔 무늬가 살아 있게.
- 외곽선은 같은 계열 가장 진한 색(검정 X), 잎 덩어리 사이에도 안쪽 선.
- 같은 seed면 늘 같은 그림 (방 크기가 바뀌어도 숲 모양이 비슷하게).
"""
import math, random
from PIL import Image, ImageDraw

hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (1, 3, 5))
mix = lambda a, b, t: tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
bayer = lambda x, y: (BAYER[y & 3][x & 3] + 0.5) / 16.0

GRASS = [hx('#76B159'), hx('#86C066'), hx('#97CD74'), hx('#A9D985')]
TUFT_D, TUFT_L = hx('#5E9A4A'), hx('#B9E293')
LEAF = [hx('#2E6634'), hx('#3E7E3E'), hx('#58A04B'), hx('#7FC060'), hx('#AEDB82')]
LEAF_O = hx('#21472A')
TRUNK = [hx('#5E3B26'), hx('#7E5236'), hx('#9C6B45')]
STONE = [hx('#A99572'), hx('#CDB98E'), hx('#E4D3A8'), hx('#F4E8C6')]
STONE_O = hx('#8C7756')
WATER = [hx('#3F86B0'), hx('#5AA6CF'), hx('#7FC3E2'), hx('#B5E1F1')]
ROCK = [hx('#7A7468'), hx('#A39B8B'), hx('#C9C2B2'), hx('#E6E0D2')]
DECK = [hx('#B8864F'), hx('#CF9F68'), hx('#DBB07A'), hx('#E7C291')]
RAIL = [hx('#8A5A3B'), hx('#D8C3A0'), hx('#F4E6CC'), hx('#FFF6E4')]
ROOF = [hx('#7A3A2C'), hx('#B25540'), hx('#C8664A'), hx('#E08A6A')]
FLOWERS = [hx('#F4A3B4'), hx('#FFD45E'), hx('#FFFFFF'), hx('#E07A5F'), hx('#B9A3F0'), hx('#FF9F5A')]
INK = hx('#3B2A22')
SHADOW_TO = (38, 58, 62)
FLOWER_EVERY = 9000   # 풀밭 넓이 몇 픽셀마다 꽃 한 무리
DIRT = [hx('#C9B48A'), hx('#D6C39B'), hx('#E2D2AE'), hx('#B79F74')]   # 흙길: 어둡게·기본·밝게·가장자리

# 색 묶음 (2026-11-05): bright = 처음 야외 그림, muted = 차분한 톤(세이지 풀·회갈색 나무·낮은 채도 꽃) — set_theme()으로 바꿈
THEMES = {
    'bright': None,
    'muted': dict(
        GRASS=[hx('#A9B279'), hx('#B5BD84'), hx('#C1C690'), hx('#CCD09D')],
        TUFT_D=hx('#8E9766'), TUFT_L=hx('#DBDDB2'), FLOWER_EVERY=3200,
        DIRT=[hx('#D3C29B'), hx('#E1D2AF'), hx('#ECE1C4'), hx('#C2AE85')],
        LEAF=[hx('#4A6343'), hx('#5B774E'), hx('#728F5E'), hx('#90A974'), hx('#B5C592')], LEAF_O=hx('#36472F'),
        TRUNK=[hx('#5A4433'), hx('#765A44'), hx('#927459')],
        STONE=[hx('#9E9481'), hx('#B8AE99'), hx('#CFC6B2'), hx('#E2DBC9')], STONE_O=hx('#837A68'),
        WATER=[hx('#5F8C99'), hx('#77A2AE'), hx('#93BBC2'), hx('#C3DCDB')],
        ROCK=[hx('#77736A'), hx('#97918A'), hx('#B5B0A4'), hx('#D0CCC0')],
        ROOF=[hx('#6B3F35'), hx('#93594B'), hx('#A86C5A'), hx('#C48C78')],
        FLOWERS=[hx('#E3AFB2'), hx('#E6CB8C'), hx('#F2ECDF'), hx('#D38F7D'), hx('#B5A6CF'), hx('#E2A983')],
        SHADOW_TO=(58, 60, 44)),
}
_BRIGHT = None


def set_theme(name):
    """모듈 색 묶음 바꾸기. 'bright'로 되돌릴 수 있음."""
    global _BRIGHT
    g = globals()
    if _BRIGHT is None: _BRIGHT = {k: g[k] for k in THEMES['muted']}
    g.update(_BRIGHT if name == 'bright' else THEMES[name])
LIGHT = (-0.55, -0.65, 0.52)
_ln = math.sqrt(sum(v * v for v in LIGHT)); LIGHT = tuple(v / _ln for v in LIGHT)

TOPBAND, MARGIN, TERRACE, GARDEN = 64, 48, 96, 236
HOME_YARD = 420     # 사장님 집 앞마당 높이 (2026-11-06)
GARDEN_WIND = 300   # 굽은 정원(정원 빈터 6곳, C안 2026-11-05)
PLOT_W, PLOT_H = 56, 30


class Canvas:
    def __init__(self, w, h, sprite=False):
        """sprite=True: 투명 바탕 (정원 가구 그림) — 그림자는 반투명 점으로."""
        self.w, self.h, self.sprite = w, h, sprite
        self.im = Image.new('RGBA', (w, h), (0, 0, 0, 0 if sprite else 255))
        self.p = self.im.load()
        self.d = ImageDraw.Draw(self.im)

    def set(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h: self.p[x, y] = c + (255,) if len(c) == 3 else c

    def get(self, x, y): return self.p[x, y][:3]

    def darken(self, x, y, t=0.28):
        """그림자: 지금 색을 차갑게 어둡게 (무늬는 그대로)."""
        if 0 <= x < self.w and 0 <= y < self.h:
            if self.sprite and self.p[x, y][3] == 0: self.p[x, y] = SHADOW_TO + (int(255 * t * 1.1),); return
            c = self.p[x, y][:3]; self.p[x, y] = mix(c, SHADOW_TO, t) + (self.p[x, y][3],)

    def shadow_ellipse(self, cx, cy, rx, ry, t=0.28):
        for y in range(int(cy - ry), int(cy + ry) + 1):
            for x in range(int(cx - rx), int(cx + rx) + 1):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1: self.darken(x, y, t)

    def shadow_rect(self, x0, y0, x1, y1, t=0.28):
        for y in range(int(y0), int(y1)):
            for x in range(int(x0), int(x1)): self.darken(x, y, t)


def shade_index(intensity, x, y, n):
    """0..1 밝기 → n단 중 하나 (베이어 디더링으로 경계를 부드럽게)."""
    v = intensity * (n - 1) + (bayer(x, y) - 0.5) * 0.9
    return max(0, min(n - 1, int(round(v))))


# ---------------------------------------------------------------- 풀밭

def value_noise(w, h, cell, rnd):
    gw, gh = w // cell + 2, h // cell + 2
    g = [[rnd.random() for _ in range(gw)] for _ in range(gh)]
    def f(x, y):
        gx, gy = x / cell, y / cell; ix, iy = int(gx), int(gy); fx, fy = gx - ix, gy - iy
        fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        a = g[iy][ix] + (g[iy][ix + 1] - g[iy][ix]) * fx
        b = g[iy + 1][ix] + (g[iy + 1][ix + 1] - g[iy + 1][ix]) * fx
        return a + (b - a) * fy
    return f


def grass(cv, rnd):
    n1, n2 = value_noise(cv.w, cv.h, 28, rnd), value_noise(cv.w, cv.h, 9, rnd)
    for y in range(cv.h):
        for x in range(cv.w):
            v = n1(x, y) * 0.7 + n2(x, y) * 0.3
            cv.set(x, y, GRASS[shade_index(v * 0.95 + 0.05, x // 2, y // 2, 4)])
    # 풀 포기: 어두운 'v' + 밝은 끝
    for _ in range(cv.w * cv.h // 120):
        x, y = rnd.randrange(cv.w), rnd.randrange(cv.h)
        cv.set(x, y, TUFT_D); cv.set(x - 1, y - 1, TUFT_D); cv.set(x + 1, y - 1, TUFT_D)
        cv.set(x - 1, y - 2, TUFT_L); cv.set(x + 1, y - 2, TUFT_L)
    # 꽃: 몇 송이씩 무리로
    for _ in range(cv.w * cv.h // FLOWER_EVERY):
        cx, cy = rnd.randrange(cv.w), rnd.randrange(cv.h); c = rnd.choice(FLOWERS)
        for _ in range(rnd.randrange(3, 7)):
            x, y = cx + rnd.randrange(-9, 10), cy + rnd.randrange(-5, 6)
            cv.set(x, y + 1, TUFT_D); cv.set(x, y, c); cv.set(x + 1, y, c); cv.set(x, y - 1, c); cv.set(x - 1, y, c)
            cv.set(x, y, hx('#FFE9A8') if c != FLOWERS[1] else hx('#E8913A'))


# ---------------------------------------------------------------- 둥근 잎 덩어리 (나무·덤불)

def canopy(cv, blobs, palette=None, outline=None, rnd=None):
    """blobs = [(cx, cy, r, z)] — 공 모양 높이로 명암, 덩어리 사이 안쪽 선."""
    palette = palette or LEAF; outline = outline or LEAF_O
    x0 = int(min(b[0] - b[2] for b in blobs)) - 1; x1 = int(max(b[0] + b[2] for b in blobs)) + 2
    y0 = int(min(b[1] - b[2] for b in blobs)) - 1; y1 = int(max(b[1] + b[2] for b in blobs)) + 2
    owner = {}
    for y in range(y0, y1):
        for x in range(x0, x1):
            best = None
            for i, (bx, by, r, z) in enumerate(blobs):
                dx, dy = (x + 0.5 - bx) / r, (y + 0.5 - by) / r
                dd = dx * dx + dy * dy
                if dd > 1: continue
                h = math.sqrt(1 - dd) * r + z
                if best is None or h > best[0]: best = (h, i, dx, dy, math.sqrt(1 - dd))
            if best: owner[(x, y)] = best
    for (x, y), (h, i, dx, dy, dz) in owner.items():
        it = max(0.0, dx * LIGHT[0] + dy * LIGHT[1] + dz * LIGHT[2])
        it = it * 0.95 + 0.05
        k = shade_index(it, x, y, len(palette) - 1)          # 맨 밝은 색은 반짝임 전용
        if it > 0.93 and bayer(x, y) > 0.55: k = len(palette) - 1
        col = palette[k]
        edge = any((x + a, y + b) not in owner for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        if edge: col = outline
        else:
            # 앞(높은) 덩어리 아래로 다른 덩어리가 이어지는 곳 = 안쪽 선
            below = owner.get((x, y + 1))
            if below and below[1] != i and below[0] < h - 2.5: col = palette[0]
        cv.set(x, y, col)
    if rnd:   # 잎 결: 밝은 쪽에 작은 점
        for (x, y), (h, i, dx, dy, dz) in list(owner.items())[::23]:
            if dx * LIGHT[0] + dy * LIGHT[1] > 0.1 and (x, y + 1) in owner and rnd.random() < 0.6:
                cv.set(x, y, palette[-2])


def tree_blobs(cx, top, R, rnd):
    bl = [(cx, top, R, 2)]
    for a in (200, 250, 300, 340, 160, 20):
        ang = math.radians(a + rnd.randrange(-15, 16)); dist = R * (0.55 + rnd.random() * 0.15)
        bl.append((cx + math.cos(ang) * dist, top + math.sin(ang) * dist * 0.75 + R * 0.25, R * (0.52 + rnd.random() * 0.12), 0))
    bl.append((cx - R * 0.15, top - R * 0.25, R * 0.6, 4))
    return bl


class OffsetCanvas:
    """나무 잎처럼 따로 떼어 움직일 그림: canopy()가 쓰는 set/get만 있는 작은 투명 그림 (장면 좌표 그대로 받음)."""
    def __init__(self, x0, y0, x1, y1):
        self.x0, self.y0 = x0, y0
        self.im = Image.new('RGBA', (x1 - x0, y1 - y0), (0, 0, 0, 0)); self.p = self.im.load()

    def set(self, x, y, c):
        X, Y = x - self.x0, y - self.y0
        if 0 <= X < self.im.width and 0 <= Y < self.im.height: self.p[X, Y] = c + (255,) if len(c) == 3 else c


class Tree:
    sway_out = None   # wrap()이 리스트를 넣으면, sway 나무의 잎은 장면에 굽지 않고 여기로 (Unity에서 바람에 흔들림)

    def __init__(self, cx, by, size, rnd, sway=False):
        self.cx, self.by, self.size, self.sway = cx, by, size, sway
        self.R = int(19 * size); self.trunk = int(13 * size)
        self.blobs = tree_blobs(cx, by - self.trunk - int(self.R * 0.7), self.R, rnd)
        self.rnd = rnd

    def shadow(self, cv):
        cv.shadow_ellipse(self.cx + 5, self.by + 1, self.R * 0.95, self.R * 0.36)

    def draw(self, cv):
        cx, by, tw = self.cx, self.by, max(4, int(6 * self.size))
        for y in range(by - self.trunk - 4, by + 1):
            for i in range(tw):
                x = cx - tw // 2 + i
                col = TRUNK[2] if i == 1 else TRUNK[0] if i >= tw - 2 else TRUNK[1]
                cv.set(x, y, col)
            cv.set(cx - tw // 2 - 1, y, INK); cv.set(cx - tw // 2 + tw, y, INK)
        for i in (-tw // 2 - 2, tw // 2 + 1):   # 뿌리
            cv.set(cx + i, by, TRUNK[0]); cv.set(cx + i, by - 1, INK)
        if self.sway and Tree.sway_out is not None:
            x0 = int(min(b[0] - b[2] for b in self.blobs)) - 2; x1 = int(max(b[0] + b[2] for b in self.blobs)) + 3
            y0 = int(min(b[1] - b[2] for b in self.blobs)) - 2; y1 = int(max(b[1] + b[2] for b in self.blobs)) + 3
            oc = OffsetCanvas(x0, y0, x1, y1); canopy(oc, self.blobs, rnd=self.rnd)
            Tree.sway_out.append((oc.im, x0, y0, self.by))
        else:
            canopy(cv, self.blobs, rnd=self.rnd)


class Bush:
    def __init__(self, cx, by, r, rnd, flowers=True):
        self.cx, self.by, self.r, self.rnd, self.flowers = cx, by, r, rnd, flowers
        self.blobs = [(cx, by - r * 0.8, r, 1), (cx - r * 0.7, by - r * 0.55, r * 0.7, 0), (cx + r * 0.7, by - r * 0.55, r * 0.7, 0)]
        self.fc = rnd.choice(FLOWERS)

    def shadow(self, cv): cv.shadow_ellipse(self.cx + 3, self.by, self.r * 1.4, self.r * 0.4)

    def draw(self, cv):
        canopy(cv, self.blobs, rnd=self.rnd)
        if self.flowers:
            for _ in range(5):
                x = int(self.cx + self.rnd.uniform(-self.r, self.r)); y = int(self.by - self.r * 0.8 + self.rnd.uniform(-self.r * 0.7, self.r * 0.2))
                cv.set(x, y, self.fc); cv.set(x + 1, y, self.fc); cv.set(x, y - 1, self.fc); cv.set(x + 1, y - 1, mix(self.fc, (255, 255, 255), .5))


# ---------------------------------------------------------------- 돌·물

def stone(cv, x0, y0, w, h, pal=None, outline=None):
    """둥근 모서리 돌: 위 밝게, 오른쪽 아래 어둡게, 아래로 짧은 그림자."""
    pal = pal or STONE; outline = outline or STONE_O
    cv.shadow_rect(x0 + 1, y0 + h, x0 + w + 1, y0 + h + 2, 0.32)
    for y in range(h):
        for x in range(w):
            corner = (x in (0, w - 1)) and (y in (0, h - 1))
            if corner: continue
            edge = x == 0 or y == 0 or x == w - 1 or y == h - 1 or ((x in (1, w - 2)) and (y in (0, h - 1))) or ((y in (1, h - 2)) and (x in (0, w - 1)))
            if edge: col = outline
            elif y == 1 or (x == 1 and y < h - 2): col = pal[3]
            elif y >= h - 2 or x >= w - 2: col = pal[1]
            else: col = pal[2]
            cv.set(x0 + x, y0 + y, col)
    if w > 7 and h > 6: cv.set(x0 + w // 2 + 1, y0 + h // 2, pal[1])   # 작은 홈


def pond(cv, cx, cy, rx, ry, rnd):
    for y in range(int(cy - ry), int(cy + ry) + 1):
        for x in range(int(cx - rx), int(cx + rx) + 1):
            e = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
            if e > 1: continue
            depth = 1 - e                                  # 가운데가 깊음
            k = 3 - shade_index(min(1, depth * 1.6), x, y, 4)
            if y < cy - ry * 0.75 + 2: k = min(3, k + 1)    # 뒤쪽 가장자리 밝게(물가 반사)
            cv.set(x, y, WATER[max(0, min(3, k))])
    for (a, b, w) in [(-14, -3, 9), (6, 2, 7), (-3, 7, 5), (12, -6, 4)]:   # 물결 반짝임
        for i in range(w): cv.set(int(cx + a + i), int(cy + b), WATER[3])
    for (a, b) in [(rx * 0.35, -2), (-rx * 0.4, ry * 0.3)]:                 # 연잎
        lx, ly = int(cx + a), int(cy + b)
        cv.d.ellipse([lx - 5, ly - 3, lx + 5, ly + 2], fill=LEAF[2], outline=LEAF[0])
        cv.d.line([(lx - 3, ly - 2), (lx + 1, ly - 2)], fill=LEAF[3])
        cv.d.polygon([(lx, ly), (lx + 5, ly - 2), (lx + 5, ly + 1)], fill=WATER[1])   # 갈라진 틈
        cv.set(lx - 2, ly - 1, FLOWERS[0]); cv.set(lx - 1, ly - 1, FLOWERS[0]); cv.set(lx - 2, ly - 2, hx('#FFFFFF'))
    # 물가 돌
    for i in range(0, 360, 20):
        t = math.radians(i + rnd.randrange(-6, 7))
        x = cx + (rx + 2) * math.cos(t); y = cy + (ry + 1.5) * math.sin(t)
        r = 3.2 + rnd.random() * 1.6
        canopy(cv, [(x, y, r, 0)], palette=ROCK, outline=hx('#5E584E'))


# ---------------------------------------------------------------- 소품

def lamp(cv, cx, by):
    # 불빛 웅덩이 (따뜻하게 밝힘)
    for y in range(by - 10, by + 8):
        for x in range(cx - 22, cx + 23):
            e = ((x - cx) / 22) ** 2 + ((y - by) / 8) ** 2
            if e < 1 and bayer(x, y) > e * 0.9:
                c = cv.get(x, y); cv.set(x, y, mix(c, hx('#FFF1B8'), 0.25))
    cv.shadow_rect(cx + 1, by - 1, cx + 9, by + 1, 0.3)
    for y in range(by - 34, by + 1):
        cv.set(cx - 1, y, INK); cv.set(cx, y, hx('#6A6070')); cv.set(cx + 1, y, INK)
    cv.d.rectangle([cx - 3, by - 2, cx + 3, by], fill=hx('#4A4048'))
    cv.d.rectangle([cx - 4, by - 43, cx + 4, by - 34], fill=hx('#FFE9A8'), outline=hx('#4A4048'))
    cv.d.rectangle([cx - 2, by - 41, cx - 1, by - 37], fill=hx('#FFFFFF'))
    cv.d.rectangle([cx - 5, by - 46, cx + 5, by - 44], fill=hx('#4A4048'))
    cv.set(cx, by - 47, hx('#4A4048'))


def sign(cv, cx, by):
    cv.shadow_ellipse(cx + 3, by + 1, 12, 3)
    cv.d.polygon([(cx - 11, by), (cx - 7, by - 27), (cx + 7, by - 27), (cx + 11, by)], fill=hx('#A8743F'), outline=INK)
    cv.d.line([(cx - 10, by - 1), (cx - 7, by - 25)], fill=hx('#C9945C'))
    cv.d.rectangle([cx - 7, by - 24, cx + 7, by - 7], fill=hx('#3F5A48'), outline=INK)
    cv.d.rectangle([cx - 4, by - 18, cx + 2, by - 12], fill=hx('#F4F1EA'))        # 커피잔 (글자 없이)
    cv.d.rectangle([cx + 3, by - 17, cx + 4, by - 14], fill=hx('#F4F1EA'))
    for i in range(3): cv.set(cx - 3 + i * 2, by - 21 + (i % 2), hx('#F4F1EA'))
    cv.d.line([(cx - 5, by - 10), (cx + 5, by - 10)], fill=hx('#F4A3B4'))


def mailbox(cv, cx, by):
    cv.shadow_ellipse(cx + 3, by + 1, 6, 2)
    cv.d.rectangle([cx - 1, by - 14, cx + 1, by], fill=TRUNK[1], outline=INK)
    cv.d.rounded_rectangle([cx - 7, by - 25, cx + 6, by - 14], radius=4, fill=hx('#E07A5F'), outline=INK)
    cv.d.line([(cx - 5, by - 23), (cx + 3, by - 23)], fill=hx('#F2A58E'))
    cv.d.rectangle([cx + 5, by - 25, cx + 7, by - 21], fill=hx('#FFD45E'), outline=INK)


def bench(cv, cx, by):
    cv.shadow_rect(cx - 13, by, cx + 17, by + 3, 0.3)
    for lx in (cx - 11, cx + 9): cv.d.rectangle([lx, by - 6, lx + 2, by], fill=TRUNK[0])
    cv.d.rectangle([cx - 14, by - 10, cx + 14, by - 6], fill=DECK[2], outline=INK)
    cv.d.line([(cx - 13, by - 9), (cx + 13, by - 9)], fill=DECK[3])
    cv.d.rectangle([cx - 14, by - 18, cx + 14, by - 13], fill=DECK[1], outline=INK)
    cv.d.line([(cx - 13, by - 17), (cx + 13, by - 17)], fill=DECK[3])


def mushrooms(cv, cx, by):
    for (a, s) in ((0, 1.0), (5, 0.7)):
        x = cx + a; r = int(4 * s)
        cv.d.rectangle([x - 1, by - 4 * s, x + 1, by], fill=hx('#F4E8D8'))
        canopy(cv, [(x, by - 4 * s - 1, r, 0)], palette=[hx('#9E3B2E'), hx('#C8513E'), hx('#E07A5F'), hx('#F2A58E')], outline=hx('#6B2A22'))
        cv.set(x - 1, int(by - 4 * s - 2), hx('#FFFFFF'))


# ---------------------------------------------------------------- 지붕·테라스

def roof(cv, x0, x1, y_bottom):
    """처마: 기와 두 줄 + 위 밝은 선, 아래 그림자는 벽에 (wrap에서)."""
    y0 = y_bottom - 16
    cv.d.rectangle([x0, y0, x1, y_bottom], fill=ROOF[0])
    for row in range(2):
        yy = y0 + 2 + row * 7
        for x in range(x0 + (row * 5), x1, 10):
            cv.d.rounded_rectangle([x, yy, x + 9, yy + 7], radius=2, fill=ROOF[2], outline=ROOF[0])
            cv.d.line([(x + 2, yy + 1), (x + 7, yy + 1)], fill=ROOF[3])
            cv.d.line([(x + 1, yy + 6), (x + 8, yy + 6)], fill=ROOF[1])
    cv.d.line([(x0, y0), (x1, y0)], fill=INK)
    cv.d.line([(x0, y0 + 1), (x1, y0 + 1)], fill=ROOF[3])


def parasol(cv, cx, by, stripe, chair_l, chair_r):
    """빈 파라솔 테이블 (장식). chair_* = (그림, 기준점 x, 기준점 y(아래부터))."""
    cv.shadow_ellipse(cx + 12, by - 4, 32, 11, 0.25)          # 파라솔 그림자 (오른쪽 아래로)
    for (sp, pvx, pvy), dx in ((chair_l, -22), (chair_r, 22)):
        cv.im.alpha_composite(sp, (int(cx + dx - pvx), int(by - 2 - (sp.height - pvy))))
    # 둥근 테이블: 납작한 상판(타원) + 옆면 + 다리
    cv.d.rectangle([cx - 2, by - 8, cx + 2, by], fill=hx('#8F8778'), outline=INK)
    cv.d.ellipse([cx - 8, by - 3, cx + 8, by + 1], fill=hx('#6A6070'), outline=INK)
    cv.d.ellipse([cx - 15, by - 15, cx + 15, by - 5], fill=hx('#C9C2B2'), outline=INK)
    cv.d.ellipse([cx - 14, by - 17, cx + 14, by - 8], fill=hx('#F4F1EA'), outline=INK)
    cv.d.arc([cx - 12, by - 16, cx + 6, by - 10], 180, 260, fill=hx('#FFFFFF'))
    cv.d.rectangle([cx - 1, by - 52, cx + 1, by - 17], fill=TRUNK[1])
    cv.d.line([(cx - 1, by - 52), (cx - 1, by - 17)], fill=TRUNK[2])
    top = by - 56
    light = mix(stripe, (255, 255, 255), .35); dark = mix(stripe, (40, 30, 30), .25)
    cream, cream_d = hx('#F8F2E6'), hx('#DED3BE')
    RX_, RY_ = 32.0, 19.0
    for y in range(top - 19, top + 6):
        for x in range(cx - 33, cx + 34):
            u = (x - cx) / RX_; v = (y - top) / RY_
            if y <= top and u * u + v * v > 1: continue
            if y > top and (abs(u) > 1 or y > top + 3 + (1 if (x // 4) % 2 else 0)): continue
            ang = math.degrees(math.atan2(min(-0.01, v), u)) % 360
            wedge = int((ang - 180) // 30) if y <= top else int((u + 1) * 3)
            base = stripe if wedge % 2 == 0 else cream
            lit = (-u * 0.6 - v * 0.5) + (bayer(x, y) - 0.5) * 0.35
            if lit > 0.35: col = light if base == stripe else hx('#FFFFFF')
            elif lit < -0.25 or y > top: col = dark if base == stripe else cream_d
            else: col = base
            if (y <= top and u * u + v * v > 0.86) or (y > top and y == top + 3 + (1 if (x // 4) % 2 else 0)): col = INK
            cv.set(x, y, col)
    cv.d.rectangle([cx - 2, top - 22, cx + 2, top - 19], fill=INK)


def terrace(cv, x0, x1, y0, h, mat_x, rnd, chairs):
    """앞 테라스(장식): 나무 데크 + 앞 난간 + 가운데 계단 + 파라솔 테이블 2 + 화분 상자."""
    for x in range(x0, x1 + 1):
        plank = (x - x0) // 12
        for y in range(y0, y0 + h):
            if (x - x0) % 12 == 0: col = DECK[0]
            else:
                col = DECK[2] if plank % 2 == 0 else DECK[1]
                if (x - x0) % 12 == 1: col = DECK[3]
                if (y - y0 + plank * 17) % 48 == 0: col = DECK[0]                          # 판 이음매
                elif (y - y0 + plank * 17) % 48 in (2, 3) and (x - x0) % 12 in (3, 9): col = hx('#8A5A3B')   # 못
            cv.set(x, y, col)
    for y in range(y0, y0 + 5):                    # 건물 아래 그림자
        for x in range(x0, x1 + 1):
            if bayer(x, y) > (y - y0) / 5: cv.darken(x, y, 0.22)
    # 앞 면
    cv.d.rectangle([x0, y0 + h, x1, y0 + h + 5], fill=hx('#A8743F'))
    cv.d.line([(x0, y0 + h), (x1, y0 + h)], fill=DECK[3])
    cv.d.line([(x0, y0 + h + 5), (x1, y0 + h + 5)], fill=INK)
    for x in range(x0 + 6, x1, 24): cv.d.rectangle([x, y0 + h + 1, x + 2, y0 + h + 4], fill=hx('#8A5A3B'))
    cv.shadow_rect(x0 + 2, y0 + h + 6, x1 + 3, y0 + h + 9, 0.3)
    # 계단
    for i in range(3):
        sx0, sx1, sy = mat_x - 22 + i * 2, mat_x + 21 - i * 2, y0 + h + i * 4
        cv.d.rectangle([sx0, sy, sx1, sy + 4], fill=DECK[2] if i % 2 == 0 else DECK[1], outline=INK)
        cv.d.line([(sx0 + 1, sy + 1), (sx1 - 1, sy + 1)], fill=DECK[3])
    # 화분 상자 (뒤쪽 양 끝)
    for bx in (x0 + 6, x1 - 44):
        cv.shadow_rect(bx + 2, y0 + 14, bx + 42, y0 + 17, 0.3)
        cv.d.rectangle([bx, y0 + 5, bx + 38, y0 + 14], fill=hx('#A8743F'), outline=INK)
        cv.d.line([(bx + 1, y0 + 6), (bx + 37, y0 + 6)], fill=hx('#C9945C'))
        Bush(bx + 19, y0 + 6, 6, rnd).draw(cv)
        Bush(bx + 8, y0 + 7, 5, rnd).draw(cv); Bush(bx + 30, y0 + 7, 5, rnd).draw(cv)
    parasol(cv, x0 + 70, y0 + 66, hx('#E07A5F'), chairs['l'], chairs['r'])
    parasol(cv, x1 - 66, y0 + 66, hx('#6EB7D8'), chairs['l'], chairs['r'])
    # 앞 난간 (계단 자리 비움) — 그림자 먼저
    ry = y0 + h - 2
    for seg in ((x0 + 2, mat_x - 28), (mat_x + 28, x1 - 2)):
        cv.shadow_rect(seg[0] + 2, ry + 1, seg[1] + 4, ry + 3, 0.3)
    for seg in ((x0 + 2, mat_x - 28), (mat_x + 28, x1 - 2)):
        for yy, col in ((ry - 11, RAIL[2]), (ry - 10, RAIL[1]), (ry - 5, RAIL[2]), (ry - 4, RAIL[1])):
            cv.d.line([(seg[0], yy), (seg[1], yy)], fill=col)
        cv.d.line([(seg[0], ry - 12), (seg[1], ry - 12)], fill=RAIL[0])
        for x in list(range(seg[0], seg[1] - 2, 14)) + [seg[1] - 3]:
            cv.d.rectangle([x, ry - 15, x + 3, ry], fill=RAIL[2], outline=RAIL[0])
            cv.d.line([(x + 1, ry - 14), (x + 1, ry - 1)], fill=RAIL[3])
            cv.d.rectangle([x - 1, ry - 17, x + 4, ry - 15], fill=RAIL[3], outline=RAIL[0])


# ---------------------------------------------------------------- 한 장으로 감싸기

def flower_bed(cv, x0, y0, w, h, rnd):
    """화단: 나무 테두리 + 잎 무더기 + 촘촘한 꽃 (차분한 바탕 위 포인트 색)."""
    cv.shadow_rect(x0 + 2, y0 + h, x0 + w + 3, y0 + h + 3, 0.3)
    cv.d.rectangle([x0, y0 + h - 6, x0 + w, y0 + h], fill=TRUNK[1], outline=INK)       # 앞 테두리 (낮은 나무판)
    cv.d.line([(x0 + 1, y0 + h - 5), (x0 + w - 1, y0 + h - 5)], fill=TRUNK[2])
    blobs = [(x0 + 5 + i * 8, y0 + h - 8 + (i % 2), 6.5, 0) for i in range(max(1, (w - 4) // 8))]
    canopy(cv, blobs, rnd=rnd)                                                          # 잎 무더기
    cols = [FLOWERS[i] for i in (0, 1, 3, 4, 5)]
    k = 0
    for x in range(x0 + 4, x0 + w - 3, 5):
        for y in (y0 + h - 14, y0 + h - 9):
            fx, fy = x + (2 if (y // 5) % 2 else 0) + rnd.randrange(-1, 2), y + rnd.randrange(-1, 2)
            c = cols[k % len(cols)]; k += 1
            for a, b in ((0, 0), (1, 0), (0, 1), (1, 1), (0, -1), (-1, 0), (2, 0), (1, -1)):
                cv.set(fx + a, fy + b, c)
            cv.set(fx, fy - 1, mix(c, (255, 255, 255), .45))                            # 빛 받는 쪽
            cv.set(fx + 1, fy + 1, mix(c, INK, .25))
            cv.set(fx, fy, hx('#F2D27A'))


def dirt_path(cv, cx_of, y0, y1, half, rnd):
    """굽은 흙길: 가운데선 cx_of(y), 폭 2*half. 가장자리는 풀과 디더링으로 섞이고 군데군데 디딤돌."""
    for y in range(y0, y1):
        c = cx_of(y)
        for x in range(int(c - half - 3), int(c + half + 4)):
            u = abs(x - c) / half
            if u > 1.12: continue
            if u > 0.9 and bayer(x, y) < (u - 0.9) * 4.5: continue      # 풀과 섞이는 가장자리
            k = 1 if bayer(x // 2, y // 2) > 0.3 else 2
            if u > 0.82: k = 3 if x > c else 0                          # 오른쪽 가장자리 = 그림자 쪽
            cv.set(x, y, DIRT[k])
    for _ in range((y1 - y0) // 7):                                     # 흙 알갱이
        y = rnd.randrange(y0, y1); x = int(cx_of(y) + rnd.uniform(-half * 0.7, half * 0.7))
        cv.set(x, y, DIRT[0]); cv.set(x + 1, y, DIRT[2])
    y = y0 + 4                                                          # 디딤돌 (가운데, 엇갈려)
    while y < y1 - 4:
        c = cx_of(y) + (5 if (y // 13) % 2 else -5)
        stone(cv, int(c - 6), y, 12 + rnd.randrange(-1, 2), 8)
        y += 13 + rnd.randrange(0, 3)


def stream(cv, y_of, x0, x1, half, rnd):
    """정원을 가로지르는 개울: 가운데선 y_of(x), 폭 2*half. 위 둑은 흙, 물은 가운데가 깊고, 물결 줄."""
    for x in range(x0, x1):
        c = y_of(x)
        for y in range(int(c - half - 3), int(c + half + 3)):
            v = (y - c) / half
            if v < -1.25 or v > 1.2: continue
            if v < -1.0: cv.set(x, y, DIRT[3] if v < -1.12 else DIRT[0]); continue    # 뒤 둑 (흙이 보임)
            if v > 1.0: cv.darken(x, y, 0.25); continue                              # 앞 둑 그림자
            depth = 1 - abs(v)
            k = 3 - shade_index(min(1, depth * 1.4), x, y, 4)
            if v < -0.75: k = 3                                                      # 뒤쪽 물가 반사
            cv.set(x, y, WATER[max(0, min(3, k))])
    for i in range(int((x1 - x0) / 9)):                                              # 흐르는 물결
        x = x0 + rnd.randrange(0, x1 - x0); y = y_of(x) + rnd.uniform(-half * 0.5, half * 0.5)
        for k in range(rnd.randrange(3, 7)): cv.set(int(x + k), int(y_of(x + k) - y_of(x) + y), WATER[3])
    for _ in range(int((x1 - x0) / 22)):                                             # 갈대
        x = rnd.randrange(x0, x1); y = int(y_of(x) - half - 1)
        for k in range(rnd.randrange(5, 9)): cv.set(x, y - k, LEAF[2] if k < 4 else LEAF[3])
        cv.set(x, y - 9, TRUNK[1]); cv.set(x, y - 8, TRUNK[1])


def bridge(cv, cx, cy, half_w, span):
    """개울 위 나무다리: 세로 판자 + 양옆 난간."""
    x0, x1, y0, y1 = int(cx - half_w), int(cx + half_w), int(cy - span), int(cy + span)
    cv.shadow_rect(x0 + 3, y0 + 2, x1 + 4, y1 + 3, 0.3)
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            col = DECK[0] if (x - x0) % 6 == 0 else (DECK[2] if ((x - x0) // 6) % 2 == 0 else DECK[1])
            if y == y0: col = DECK[3]
            cv.set(x, y, col)
    cv.d.line([(x0, y1 + 1), (x1, y1 + 1)], fill=hx('#8A5A3B')); cv.d.line([(x0, y1 + 2), (x1, y1 + 2)], fill=INK)
    for rx in (x0 - 2, x1 + 1):
        cv.d.rectangle([rx, y0 - 8, rx + 2, y1], fill=RAIL[2], outline=RAIL[0])
        for py in (y0 - 8, y1 - 8): cv.d.rectangle([rx - 1, py - 2, rx + 3, py + 8], fill=TRUNK[2], outline=INK)


def empty_lot(cv, cx, by, rnd):
    """정원 빈터: 고른 흙 + 네 귀퉁이 말뚝과 끈 (잠겨 있든 열렸든 같은 그림, 잠김 표시는 게임 화면에서)."""
    x0, x1, y0, y1 = cx - PLOT_W // 2, cx + PLOT_W // 2, by - PLOT_H, by
    for y in range(y0, y1):
        for x in range(x0, x1):
            u = max(abs(x - cx) / (PLOT_W / 2), abs(y - (y0 + y1) / 2) / (PLOT_H / 2))
            if u > 1 or (u > 0.86 and bayer(x, y) < (u - 0.86) * 7): continue
            k = 2 if (y - y0) % 6 else 1
            if bayer(x // 2, y) > 0.8: k = 1
            cv.set(x, y, DIRT[k])
    for (sx, sy_) in ((x0 + 2, y0 + 2), (x1 - 3, y0 + 2), (x0 + 2, y1 - 3), (x1 - 3, y1 - 3)):
        cv.d.rectangle([sx, sy_ - 5, sx + 1, sy_], fill=TRUNK[1]); cv.set(sx, sy_ - 5, TRUNK[2])
    for x in range(x0 + 4, x1 - 3):
        if x % 3: cv.set(x, y0 - 2, hx('#E9E1CF')); cv.set(x, y1 - 7, hx('#E9E1CF'))


# ---------------------------------------------------------------- 정원 가구 그림 (C안): (cv, 가운데 x, 아래 y, rnd). 빈터(56×30) 안에 서고 위로 솟음

def g_flower_patch(cv, cx, by, rnd): flower_bed(cv, cx - 26, by - 22, 52, 20, rnd)


def g_veggie_patch(cv, cx, by, rnd):
    cv.shadow_rect(cx - 24, by - 1, cx + 28, by + 2, 0.3)
    cv.d.rectangle([cx - 26, by - 24, cx + 26, by - 2], fill=hx('#7A5A42'), outline=INK)
    for r in range(3):
        y = by - 20 + r * 7
        cv.d.line([(cx - 24, y + 3), (cx + 24, y + 3)], fill=hx('#5E4433'))
        for i in range(5):
            x = cx - 20 + i * 10 + (3 if r % 2 else 0)
            if r == 1: canopy(cv, [(x, y + 1, 3.6, 0)], palette=[hx('#6E8F4E'), hx('#88A962'), hx('#A5C27C'), hx('#C9DCA0')], outline=hx('#46603A'))
            else:
                for a, b in ((0, -2), (-1, -1), (1, -1), (0, -1)): cv.set(x + a, y + b, LEAF[3])
                cv.set(x, y, hx('#E8913A')); cv.set(x, y + 1, hx('#D27A2E'))


def g_birdbath(cv, cx, by, rnd):
    cv.shadow_ellipse(cx + 4, by, 13, 4)
    cv.d.rectangle([cx - 3, by - 16, cx + 3, by - 1], fill=ROCK[2], outline=ROCK[0])
    cv.d.line([(cx - 2, by - 15), (cx - 2, by - 2)], fill=ROCK[3])
    cv.d.ellipse([cx - 9, by - 3, cx + 9, by + 1], fill=ROCK[1], outline=ROCK[0])
    cv.d.ellipse([cx - 14, by - 24, cx + 14, by - 14], fill=ROCK[2], outline=ROCK[0])
    cv.d.ellipse([cx - 11, by - 23, cx + 11, by - 16], fill=WATER[2])
    cv.d.line([(cx - 7, by - 21), (cx - 2, by - 21)], fill=WATER[3])
    for a, b, c in ((7, -26, hx('#7A6A5E')), (8, -26, hx('#7A6A5E')), (8, -27, hx('#7A6A5E')), (9, -27, hx('#E8913A')), (6, -25, hx('#5A4A40'))):
        cv.set(cx + a, by + b, c)


def g_camp_tent(cv, cx, by, rnd):
    cv.shadow_ellipse(cx + 6, by - 1, 24, 6)
    for y in range(by - 42, by):
        k = (y - (by - 42)) / 42
        half = int(2 + k * 22)
        for x in range(cx - half, cx + half + 1):
            stripe = ((x - cx + 40) // 6) % 2
            col = hx('#E9DCC2') if stripe else hx('#C98B5C')
            if x > cx: col = mix(col, INK, 0.18)                      # 오른쪽 그늘
            if x in (cx - half, cx + half): col = INK
            cv.set(x, y, col)
    cv.d.polygon([(cx - 6, by - 1), (cx, by - 18), (cx + 6, by - 1)], fill=hx('#4A3628'))
    for a in (-1, 1):
        cv.d.line([(cx, by - 42), (cx + a * 5, by - 50)], fill=TRUNK[0])
    cv.d.polygon([(cx + 5, by - 50), (cx + 13, by - 47), (cx + 5, by - 44)], fill=hx('#E07A5F'))


def g_swing_tree(cv, cx, by, rnd):
    t = Tree(cx - 10, by - 2, 1.3, rnd); t.shadow(cv); t.draw(cv)
    bx, top = cx + 8, by - 34
    cv.d.line([(bx - 6, top), (bx - 6, by - 10)], fill=hx('#C9B08A')); cv.d.line([(bx + 6, top), (bx + 6, by - 10)], fill=hx('#C9B08A'))
    cv.d.rectangle([bx - 9, by - 11, bx + 9, by - 8], fill=DECK[2], outline=INK)
    cv.shadow_ellipse(bx + 3, by - 1, 10, 3)


def g_shell_fountain(cv, cx, by, rnd):
    cv.shadow_ellipse(cx + 5, by, 22, 5)
    for i in range(7):                                                   # 뒤 조개 부채
        ang = math.radians(180 + i * 30)
        x2, y2 = cx + int(18 * math.cos(ang)), by - 20 + int(16 * math.sin(ang))
        cv.d.polygon([(cx, by - 18), (x2 - 4, y2), (x2 + 4, y2)], fill=hx('#F2B8A8') if i % 2 else hx('#E89A88'), outline=hx('#B8685A'))
    cv.d.ellipse([cx - 22, by - 14, cx + 22, by], fill=ROCK[2], outline=ROCK[0])
    cv.d.ellipse([cx - 18, by - 12, cx + 18, by - 3], fill=WATER[1])
    cv.d.line([(cx - 12, by - 9), (cx - 4, by - 9)], fill=WATER[3]); cv.d.line([(cx + 4, by - 6), (cx + 10, by - 6)], fill=WATER[3])
    for (a, b) in ((-3, -26), (2, -28), (6, -24), (-6, -22), (0, -31)): cv.set(cx + a, by + b, WATER[3])


def g_surf_rack(cv, cx, by, rnd):
    cv.shadow_rect(cx - 20, by - 1, cx + 26, by + 2, 0.3)
    for (dx, col) in ((-14, hx('#6FB7B0')), (0, hx('#E59A7C')), (14, hx('#E8CF7A'))):
        x = cx + dx
        cv.d.rounded_rectangle([x - 5, by - 44, x + 5, by - 4], radius=5, fill=col, outline=INK)
        cv.d.line([(x, by - 40), (x, by - 8)], fill=mix(col, (255, 255, 255), .45))
        cv.d.line([(x + 3, by - 38), (x + 3, by - 10)], fill=mix(col, INK, .2))
    cv.d.rectangle([cx - 24, by - 14, cx + 24, by - 11], fill=TRUNK[1], outline=INK)
    for x in (cx - 22, cx + 21): cv.d.rectangle([x, by - 16, x + 2, by], fill=TRUNK[0])


def g_beach_chairs(cv, cx, by, rnd):
    for (dx, col) in ((-13, hx('#6FA9C9')), (13, hx('#E59A7C'))):
        x = cx + dx
        cv.shadow_rect(x - 8, by - 1, x + 12, by + 2, 0.3)
        for i in range(14):
            y = by - 4 - i
            xs = x - 8 + i // 3
            for k in range(15):
                c = col if ((k // 3) % 2 == 0) else hx('#F4EFE4')
                if i > 8: c = mix(c, (255, 255, 255), .15)
                cv.set(xs + k, y, c)
        cv.d.line([(x - 8, by - 3), (x + 7, by - 3)], fill=TRUNK[0])
        for lx in (x - 7, x + 6): cv.d.line([(lx, by - 3), (lx, by)], fill=TRUNK[0])


def g_lighthouse(cv, cx, by, rnd):
    cv.shadow_ellipse(cx + 6, by, 18, 5)
    canopy(cv, [(cx - 10, by - 3, 6, 0), (cx + 9, by - 3, 6, 0), (cx, by - 2, 7, 0)], palette=ROCK, outline=hx('#5E584E'))
    for y in range(by - 50, by - 4):
        k = (y - (by - 50)) / 46
        half = int(5 + k * 5)
        band = ((y - (by - 50)) // 8) % 2
        for x in range(cx - half, cx + half + 1):
            col = hx('#E8E0D0') if band else hx('#C8584A')
            if x > cx + 1: col = mix(col, INK, .18)
            if x in (cx - half, cx + half): col = INK
            cv.set(x, y, col)
    cv.d.rectangle([cx - 6, by - 58, cx + 6, by - 50], fill=hx('#FFE9A8'), outline=INK)
    cv.d.line([(cx - 3, by - 57), (cx - 3, by - 51)], fill=hx('#FFFFFF'))
    cv.d.polygon([(cx - 8, by - 58), (cx, by - 66), (cx + 8, by - 58)], fill=hx('#B8483A'), outline=INK)


def g_fruit_stall(cv, cx, by, rnd):
    cv.shadow_rect(cx - 22, by - 1, cx + 30, by + 3, 0.3)
    for x in (cx - 24, cx + 22): cv.d.rectangle([x, by - 46, x + 2, by], fill=TRUNK[0])
    cv.d.rectangle([cx - 26, by - 18, cx + 26, by - 2], fill=DECK[1], outline=INK)
    cv.d.line([(cx - 25, by - 17), (cx + 25, by - 17)], fill=DECK[3])
    for i in range(10):
        x = cx - 22 + i * 5; c = (hx('#D8584A'), hx('#E8913A'), hx('#E8CF7A'), hx('#9AB55A'))[i % 4]
        cv.d.ellipse([x, by - 24, x + 4, by - 19], fill=c, outline=mix(c, INK, .4)); cv.set(x + 1, by - 23, mix(c, (255, 255, 255), .5))
    for x in range(cx - 28, cx + 29):                                   # 줄무늬 차양
        c = hx('#C8584A') if ((x - cx + 40) // 5) % 2 else hx('#F4EFE4')
        for y in range(by - 52, by - 44): cv.set(x, y, c if y < by - 46 else mix(c, INK, .15))
        if (x // 5) % 2 == 0: cv.set(x, by - 43, c)
    cv.d.line([(cx - 28, by - 53), (cx + 28, by - 53)], fill=INK)


def g_vintage_bike(cv, cx, by, rnd):
    cv.shadow_rect(cx - 20, by, cx + 24, by + 2, 0.3)
    for wx in (cx - 13, cx + 13):
        cv.d.ellipse([wx - 9, by - 18, wx + 9, by], outline=INK, width=2)
        cv.d.line([(wx - 6, by - 9), (wx + 6, by - 9)], fill=ROCK[1]); cv.d.line([(wx, by - 15), (wx, by - 3)], fill=ROCK[1])
    frame = hx('#7FB8A8')
    for a, b in (((cx - 13, by - 9), (cx, by - 10)), ((cx, by - 10), (cx + 13, by - 9)), ((cx - 13, by - 9), (cx - 4, by - 20)),
                 ((cx - 4, by - 20), (cx + 8, by - 20)), ((cx + 8, by - 20), (cx + 13, by - 9)), ((cx - 4, by - 20), (cx, by - 10))):
        cv.d.line([a, b], fill=frame, width=2)
    cv.d.rectangle([cx - 8, by - 23, cx - 2, by - 21], fill=INK)
    cv.d.line([(cx + 8, by - 20), (cx + 10, by - 26)], fill=INK); cv.d.line([(cx + 8, by - 26), (cx + 13, by - 26)], fill=INK)
    cv.d.rectangle([cx + 12, by - 25, cx + 21, by - 19], fill=hx('#C9A06A'), outline=INK)
    for i, c in enumerate(FLOWERS[:4]): cv.set(cx + 13 + i * 2, by - 27, c); cv.set(cx + 14 + i * 2, by - 26, c)


def g_campfire(cv, cx, by, rnd):
    for i in range(8):
        a = math.radians(i * 45)
        canopy(cv, [(cx + 11 * math.cos(a), by - 7 + 4.5 * math.sin(a), 3.2, 0)], palette=ROCK, outline=hx('#5E584E'))
    cv.d.line([(cx - 8, by - 4), (cx + 8, by - 10)], fill=TRUNK[1], width=3); cv.d.line([(cx - 8, by - 10), (cx + 8, by - 4)], fill=TRUNK[0], width=3)
    for (pts, c) in (([(cx - 6, by - 7), (cx - 2, by - 24), (cx + 1, by - 14), (cx + 4, by - 26), (cx + 7, by - 7)], hx('#E8713A')),
                     ([(cx - 3, by - 7), (cx, by - 18), (cx + 4, by - 7)], hx('#FFD45E'))):
        cv.d.polygon(pts, fill=c)
    for i in range(4):   # 통나무 의자
        pass
    cv.d.rectangle([cx - 26, by - 8, cx - 18, by - 2], fill=TRUNK[1], outline=INK); cv.d.ellipse([cx - 26, by - 10, cx - 18, by - 6], fill=TRUNK[2], outline=INK)
    cv.d.rectangle([cx + 18, by - 8, cx + 26, by - 2], fill=TRUNK[1], outline=INK); cv.d.ellipse([cx + 18, by - 10, cx + 26, by - 6], fill=TRUNK[2], outline=INK)


def g_food_truck(cv, cx, by, rnd):
    cv.shadow_rect(cx - 26, by - 2, cx + 32, by + 3, 0.32)
    body = hx('#9CCFC0'); cream = hx('#F4EFE4')
    cv.d.rounded_rectangle([cx - 28, by - 40, cx + 26, by - 6], radius=7, fill=cream, outline=INK)
    cv.d.rounded_rectangle([cx - 28, by - 24, cx + 26, by - 6], radius=4, fill=body, outline=INK)
    cv.d.rectangle([cx - 18, by - 34, cx + 6, by - 24], fill=hx('#4A4048'), outline=INK)      # 판매 창
    cv.d.rectangle([cx - 16, by - 32, cx - 8, by - 26], fill=hx('#FFE9A8'))
    for x in range(cx - 20, cx + 9):
        c = hx('#E07A5F') if ((x - cx + 40) // 4) % 2 else cream
        cv.set(x, by - 36, c); cv.set(x, by - 35, c)
        if x % 4 == 0: cv.set(x, by - 34, c)
    cv.d.rectangle([cx + 12, by - 36, cx + 22, by - 26], fill=hx('#BFE3F0'), outline=INK)     # 운전석 창
    cv.d.line([(cx - 26, by - 38), (cx + 24, by - 38)], fill=hx('#FFFFFF'))
    for wx in (cx - 16, cx + 14):
        cv.d.ellipse([wx - 6, by - 11, wx + 6, by + 1], fill=hx('#3A3238'), outline=INK)
        cv.d.ellipse([wx - 2, by - 7, wx + 2, by - 3], fill=ROCK[2])


GARDEN_DRAW = {'flower_patch': g_flower_patch, 'veggie_patch': g_veggie_patch, 'birdbath': g_birdbath, 'camp_tent': g_camp_tent,
               'swing_tree': g_swing_tree, 'shell_fountain': g_shell_fountain, 'surf_rack': g_surf_rack, 'beach_chairs': g_beach_chairs,
               'lighthouse': g_lighthouse, 'fruit_stall': g_fruit_stall, 'vintage_bike': g_vintage_bike, 'campfire': g_campfire,
               'food_truck': g_food_truck}


# ---------------------------------------------------------------- 텃밭 (2026-11-05): 재배 밭 4종 × 자라는 단계 0~3 + 빈 흙
CROP_KINDS = ('strawberry_patch', 'tea_field', 'coffee_tree', 'wheat_field')


def crop_bed(cv, cx, by):
    """밭 틀: 나무 테두리 + 고랑 진 흙 3줄."""
    x0, x1, y0 = cx - 26, cx + 26, by - 24
    cv.shadow_rect(x0 + 2, by, x1 + 3, by + 3, 0.3)
    cv.d.rectangle([x0, y0, x1, by - 1], fill=TRUNK[1], outline=INK)
    cv.d.line([(x0 + 1, y0 + 1), (x1 - 1, y0 + 1)], fill=TRUNK[2])
    cv.d.rectangle([x0 + 2, y0 + 3, x1 - 2, by - 3], fill=hx('#6B5240'))
    for r in range(3):
        y = y0 + 6 + r * 6
        cv.d.line([(x0 + 3, y + 2), (x1 - 3, y + 2)], fill=hx('#55402F'))
        cv.d.line([(x0 + 3, y), (x1 - 3, y)], fill=hx('#7E6450'))
    return [(cx - 20 + i * 10 + (5 if r % 2 else 0), y0 + 7 + r * 6) for r in range(3) for i in range(4 if r % 2 else 5)]


def g_crop(kind, stage):
    def draw(cv, cx, by, rnd):
        spots = crop_bed(cv, cx, by)
        if stage < 0: return
        for (x, y) in spots:
            if x > cx + 22: continue
            if stage == 0:   # 막 심음: 작은 싹
                cv.set(x, y - 1, LEAF[3]); cv.set(x, y, LEAF[2]); continue
            if kind == 'strawberry_patch':
                r = 2.6 if stage == 1 else 3.6
                canopy(cv, [(x, y - 1, r, 0)], palette=[hx('#4E6B3E'), hx('#6A8A4E'), hx('#88A962'), hx('#B5CB8C')], outline=hx('#3A4F30'))
                if stage == 2: cv.set(x - 1, y - 3, hx('#FFFFFF')); cv.set(x + 1, y - 2, hx('#FFFFFF'))
                if stage == 3:
                    for a, b in ((-2, 0), (2, -1)):
                        cv.set(x + a, y + b, hx('#D8484A')); cv.set(x + a, y + b + 1, hx('#B83A3E')); cv.set(x + a, y + b - 1, hx('#7FA05E'))
            elif kind == 'tea_field':
                r = 2.8 if stage == 1 else 3.8 if stage == 2 else 4.2
                canopy(cv, [(x, y - 1, r, 0)], palette=[hx('#3E5E3A'), hx('#557A4A'), hx('#6E955A'), hx('#9DBE7A')], outline=hx('#2F4A2C'))
                if stage == 3:
                    for a in (-2, 0, 2): cv.set(x + a, y - int(r) - 1, hx('#C6E08A'))
            elif kind == 'coffee_tree':
                h = 4 if stage == 1 else 8 if stage == 2 else 10
                cv.d.line([(x, y), (x, y - h + 3)], fill=TRUNK[0])
                canopy(cv, [(x, y - h + 1, 2.4 + stage * 0.7, 0)], palette=[hx('#3E5E3A'), hx('#4F7444'), hx('#668C52'), hx('#8FB070')], outline=hx('#2F4A2C'))
                if stage == 3:
                    for a, b in ((-2, -h + 2), (2, -h + 1), (0, -h + 3)): cv.set(x + a, y + b, hx('#C8463E'))
            elif kind == 'wheat_field':
                h = 4 if stage == 1 else 8 if stage == 2 else 11
                col = hx('#8FB070') if stage < 3 else hx('#D9B85A')
                for a in (-2, 0, 2):
                    cv.d.line([(x + a, y), (x + a, y - h + abs(a))], fill=col)
                    if stage == 3: cv.d.ellipse([x + a - 1, y - h + abs(a) - 3, x + a + 1, y - h + abs(a)], fill=hx('#E8C870'), outline=hx('#B8943E'))
    return draw


for k in CROP_KINDS:
    GARDEN_DRAW[k] = g_crop(k, 3)          # 가구 바 아이콘·다 자란 모습


def crop_stage_sprite(kind, stage, seed=3):
    """재배 밭 단계 그림 (stage -1 = 빈 흙). 기준점 = 빈터 가운데 아래."""
    cv = Canvas(110, 110, sprite=True); cx, by = 55, 96
    g_crop(kind, stage)(cv, cx, by, random.Random(seed))
    return cv.im, cx, by


def garden_sprite(gid, seed=3):
    """정원 가구 한 장: (그림, 기준점 x, 기준점 y(위에서부터)) — 기준점 = 빈터 가운데 아래."""
    cv = Canvas(110, 110, sprite=True); cx, by = 55, 96
    GARDEN_DRAW[gid](cv, cx, by, random.Random(seed))
    return cv.im, cx, by


def wrap(room, wall_h, mat_x=None, porch_bottom=None, seed=7, chairs=None, winding=False, village=False):
    """방 그림(뒷벽 + 바닥 + 앞 데크)을 바깥 장면으로 감싼다.
    mat_x = 방 그림 안 입구 발매트 가운데 x, porch_bottom = 방 그림 안 앞 데크 아래 y (None이면 집: 테라스·정원 없음).
    반환 (장면, 방을 놓은 위치 ox, oy, 앞 데크 아래 → 장면 아래 길이)."""
    rnd = random.Random(seed)
    Tree.sway_out = []
    garden = porch_bottom is not None
    ox, oy = MARGIN, TOPBAND
    tail = (TERRACE + (GARDEN_WIND if winding else GARDEN)) if garden else HOME_YARD   # 집: 앞마당 (2026-11-06 — 44px면 폭에 맞췄을 때 화면 아래 절반이 비었음)
    VB = 0
    if garden and winding and village:   # 마을 띠 (2026-11-05, 후반 코인 쓸 곳): 정원 아래로 이어짐
        import village_px as vp
        VB = vp.VILLAGE
    tail += VB
    W = room.width + MARGIN * 2
    H = oy + room.height + tail
    cv = Canvas(W, H)
    grass(cv, rnd)
    mx = ox + mat_x if garden else W // 2
    terr_y = oy + room.height
    path_top = terr_y + TERRACE + 10

    objs = []
    # 뒤 숲 (지붕 뒤로 두 줄)
    for x in range(-8, W + 24, 26):
        objs.append(Tree(x + rnd.randrange(-4, 5), oy - 18 + rnd.randrange(-5, 3), 1.0 + rnd.random() * 0.25, rnd))
    for x in range(5, W + 24, 34):
        objs.append(Tree(x + rnd.randrange(-4, 5), oy - 34 + rnd.randrange(-4, 3), 0.9 + rnd.random() * 0.2, rnd))
    # 양옆
    side_end = terr_y + (40 if garden else 20)
    for i, y in enumerate(range(oy + 60, side_end, 58)):
        objs.append(Tree(9 + rnd.randrange(-3, 5), y + rnd.randrange(-6, 6), 0.8 + rnd.random() * 0.2, rnd, sway=True))
        objs.append(Tree(W - 9 + rnd.randrange(-5, 3), y + 29 + rnd.randrange(-6, 6), 0.8 + rnd.random() * 0.2, rnd, sway=True))
        objs.append(Bush(37, y + 32, 6, rnd)); objs.append(Bush(W - 37, y + 4, 6, rnd))

    extras = []
    pond_info = None
    walk = None
    life = None
    if garden and winding:
        # 정원(2026-11-05): 굽은 흙길 + 가로지르는 개울 + 나무다리 + 정원 빈터 6곳(C안 — 가게에서 '정원 가꾸기'로 열고 정원 가구를 놓음)
        P = path_top
        GE = H - VB                 # 정원 끝 (마을 띠가 없으면 장면 끝)
        span = GE - P
        cx_of = lambda y: mx + 34 * math.sin(2 * math.pi * max(0, y - P) / span) * min(1, max(0, y - P) / 30)
        sy = P + 150
        y_of = lambda x: sy + 7 * math.sin(x / 37.0) + 3 * math.sin(x / 13.0)
        bx = cx_of(sy)
        plots = [(64, P + 92), (W - 64, P + 92), (78, P + 226), (W - 78, P + 226), (100, P + 282), (W - 110, P + 282)]
        objs += [Tree(26, GE - 26, 1.15, rnd, True), Tree(W - 34, GE - 18, 1.2, rnd, True), Tree(W - 14, P + 186, 0.9, rnd, True),
                 Tree(16, P + 176, 0.85, rnd, True)]
        objs += [Bush(mx - 52, P + 22, 8, rnd), Bush(mx + 58, P + 26, 9, rnd), Bush(150, P + 196, 8, rnd),
                 Bush(16, P + 46, 9, rnd), Bush(W - 16, P + 50, 8, rnd), Bush(W - 150, P + 196, 7, rnd)]
        extras = [(P + 10, lambda: mailbox(cv, mx - 42, P + 10)),
                  (P + 62, lambda: sign(cv, int(cx_of(P + 62) + 40), P + 62)),
                  (P + 100, lambda: lamp(cv, int(cx_of(P + 100) - 32), P + 100)),
                  (P + 240, lambda: lamp(cv, int(cx_of(P + 240) + 30), P + 240)),
                  (P + 44, lambda: flower_bed(cv, 92, P + 30, 56, 18, rnd)),
                  (P + 110, lambda: bench(cv, W - 104, P + 118)),
                  (P + 44, lambda: mushrooms(cv, W - 34, P + 40)),
                  (P + 240, lambda: mushrooms(cv, 24, P + 244))]
        stream(cv, y_of, -4, W + 4, 9, rnd)
        dirt_path(cv, cx_of, P - 8, int(sy - 13), 20, rnd)
        dirt_path(cv, cx_of, int(sy + 13), GE, 20, rnd)
        bridge(cv, bx, y_of(bx), 20, 13)
        for (px_, py_) in plots: empty_lot(cv, px_, py_, rnd)
        pond_info = (60, y_of(60), 40, 5)          # 반짝임은 개울 왼쪽 물 위
        # 생기(B안)·정원(C안)용 자리: 벤치 발 위치, 사장님 물 주는 자리(왼쪽 화단 옆), 개울 선, 다리 x, 빈터(가운데 아래)
        life = {'bench': (W - 104, P + 111), 'bed': (168, P + 47),
                'stream': [(x, y_of(x)) for x in range(-4, W + 5, 8)], 'bridgeX': bx, 'plots': plots}
        # 손님이 걷는 길: 장면 아래 끝 → 굽은 길 → 계단 (장면 좌표, 아래부터)
        walk = [(cx_of(y), y) for y in range(GE + 6 if not VB else GE, P - 9, -12)] + [(mx, P - 8)]
        if VB:
            # 마을 띠: 돌길 + 공사터 10곳 + 사이사이 나무 (건물은 게임이 지은 것만 위에 그림)
            vrnd = random.Random(seed + 101)
            vobjs, vextras = vp.ground(cv, W, mx, GE, H, vrnd)   # 2026-11-06 다시 그림: 흙 큰길 + 골목, 공사터는 굽지 않음(게임이 다음 자리만 그림)
            objs += vobjs; extras += vextras
            lots = vp.lot_positions(W, mx, GE)
            walk = [(mx + 3 * math.sin((y - GE) / 40.0), y) for y in range(H + 6, GE, -12)] + walk
            life['village'] = lots
            life['villageTop'] = GE
    elif garden:
        # 정원: 연못·덤불·나무 (길 근처 비움)
        pond_c = (ox + 30, path_top + 112)
        objs += [Tree(26, H - 26, 1.15, rnd, True), Tree(W - 34, H - 18, 1.2, rnd, True), Tree(W - 62, path_top + 132, 0.95, rnd, True),
                 Tree(112, H + 6, 1.0, rnd, True), Tree(W - 134, H + 10, 1.0, rnd, True)]
        objs += [Bush(mx - 48, path_top + 22, 8, rnd), Bush(mx + 56, path_top + 26, 9, rnd), Bush(160, path_top + 176, 8, rnd),
                 Bush(W - 96, path_top + 70, 10, rnd), Bush(16, path_top + 52, 9, rnd), Bush(mx - 70, path_top + 200, 7, rnd)]
        extras = [(path_top + 10, lambda: mailbox(cv, mx - 40, path_top + 10)),
                  (path_top + 66, lambda: sign(cv, mx + 42, path_top + 66)),
                  (path_top + 98, lambda: lamp(cv, mx - 30, path_top + 98)),
                  (path_top + 160, lambda: lamp(cv, mx + 34, path_top + 160)),
                  (path_top + 150, lambda: bench(cv, W - 92, path_top + 150)),
                  (path_top + 44, lambda: mushrooms(cv, W - 30, path_top + 44)),
                  (path_top + 192, lambda: mushrooms(cv, 60, path_top + 192))]
        pond(cv, pond_c[0], pond_c[1], 38, 18, rnd)
        pond_info = (pond_c[0], pond_c[1], 38, 18)
        # 돌길: 줄마다 크기·위치가 다른 돌 (가운데 = 손님이 걷는 줄)
        y = path_top - 6
        while y < H:
            h = 8 + rnd.randrange(0, 4)
            x = mx - 23 + rnd.randrange(0, 5)
            while x < mx + 20:
                w = 10 + rnd.randrange(0, 8)
                if x + w > mx + 25: w = mx + 25 - x
                if w >= 6: stone(cv, x, y + rnd.randrange(0, 2), w, h - rnd.randrange(0, 2))
                x += w + 2
            if rnd.random() < 0.5:   # 길 가장자리 작은 돌
                stone(cv, mx + rnd.choice((-31, 27)), y + 2, 5, 4)
            y += h + 2
    else:
        # 집 앞마당: 문 앞 흙길 + 화단 둘 + 나무·덤불 + 우체통·벤치 (장식만)
        yt = oy + room.height
        dirt_path(cv, lambda y: W // 2 + 6 * math.sin((y - yt) / 50.0), yt + 4, H, 16, rnd)
        objs += [Tree(26, yt + 120, 1.0, rnd, True), Tree(W - 28, yt + 150, 1.05, rnd, True), Tree(40, H - 20, 1.1, rnd, True),
                 Tree(W - 44, H - 10, 1.0, rnd, True), Tree(W // 2 - 150, H + 4, 0.95, rnd, True)]
        objs += [Bush(30, yt + 30, 8, rnd), Bush(W - 30, yt + 36, 8, rnd), Bush(W // 2 - 70, yt + 250, 7, rnd), Bush(W // 2 + 76, yt + 300, 7, rnd),
                 Bush(W // 2 + 140, yt + 200, 8, rnd), Bush(W // 2 - 140, yt + 330, 7, rnd)]
        extras = [(yt + 70, lambda: flower_bed(cv, W // 2 - 140, yt + 52, 80, 20, rnd)), (yt + 70, lambda: flower_bed(cv, W // 2 + 60, yt + 52, 80, 20, rnd)),
                  (yt + 40, lambda: mailbox(cv, W // 2 + 40, yt + 40)), (yt + 190, lambda: bench(cv, W // 2 - 90, yt + 190)),
                  (yt + 160, lambda: lamp(cv, W // 2 + 34, yt + 160)), (yt + 260, lambda: mushrooms(cv, W // 2 + 120, yt + 260))]

    # 그림자 먼저, 물건은 아래(앞) 것이 나중에
    for o in objs: o.shadow(cv)
    behind = sorted([o for o in objs if o.by < terr_y], key=lambda o: o.by)
    front = sorted([o for o in objs if o.by >= terr_y], key=lambda o: o.by)
    for o in behind: o.draw(cv)

    # 건물: 오른쪽·아래로 그림자, 지붕, 방
    cv.shadow_rect(ox + room.width, oy - 4, ox + room.width + 9, terr_y + 6, 0.3)
    roof(cv, ox - 7, ox + room.width + 6, oy)
    cv.im.alpha_composite(room, (ox, oy))
    for y in range(oy, oy + 4):                    # 처마 그림자가 벽에
        for x in range(ox, ox + room.width):
            if bayer(x, y) > (y - oy) / 4: cv.darken(x, y, 0.2)
    if garden:
        terrace(cv, ox - 30, ox + room.width + 29, terr_y, TERRACE, mx, rnd, chairs)
    items = [(o.by, o.draw) for o in front] + [(by, (lambda f: lambda c: f())(f)) for by, f in extras]
    for _, f in sorted(items, key=lambda t: t[0]): f(cv)
    info = {'trees': Tree.sway_out, 'pond': pond_info, 'walk': walk, 'life': life}
    info['frame'] = {'oy': oy, 'terr_y': terr_y, 'P': path_top, 'GE': H - VB, 'H': H, 'mx': mx, 'W': W}   # 지도 넓히기(map_px.widen)용 기준선   # 움직임용: 흔들리는 잎(그림, 왼쪽 위 x·y, 나무 밑동 y), 연못 (x, y, rx, ry) — 장면 좌표
    Tree.sway_out = None
    return cv.im, ox, oy, (H - (oy + porch_bottom)) if garden else 0, info
