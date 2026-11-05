"""손님·사장님 걷는 방향 그림 미리보기 GIF (2026-11-05) — CafeRoomView.Step·DrawActor·DrawOwner와 같은 규칙.
옆으로 걸으면 옆모습(왼쪽을 봄, 오른쪽이면 뒤집기) > 위로 걸으면 뒷모습 > 아래로 걸으면 앞모습, 앉거나 서 있으면 앞모습(사장님은 앉은 그림).
길마다 폴짝(24px마다 5px), 바깥 정원 길에선 2배 빠르게, 정원 길 끝에서 페이드. 나무 흔들림·전구도 같이.
사용: python3 tools/design/walk_views_preview.py <out.gif> [배율=2]
"""
import json, math, sys
from PIL import Image

R = 'Assets/Resources/'
OUT = sys.argv[1]; K = int(sys.argv[2]) if len(sys.argv) > 2 else 2
KEY = 'room_td_7x10'
L = json.load(open(R + 'Data/sprite_layout.json')); room = next(r for r in L['rooms'] if r['key'] == KEY)
bg = Image.open(R + f'Sprites/Room/{KEY}.png').convert('RGBA'); H = bg.height
atlas = Image.open(R + f"Sprites/Room/{room['treeAtlas']}.png").convert('RGBA')
glow = Image.open(R + 'Sprites/Fx/bulb_glow.png').convert('RGBA')
CW, CD = L['cellW'], L['cellD']; Wc, Dc = room['width'], room['depth']
_cache = {}


def sprite(path):
    if path not in _cache:
        try: _cache[path] = Image.open(R + path + '.png').convert('RGBA')
        except FileNotFoundError: _cache[path] = None
    return _cache[path]


def w2i(wx, wy): return room['pivotX'] + wx, H - room['pivotY'] - wy


def put(im, sp, wx, wy, pvx, pvy, alpha=1.0, flip=False, color=None):
    if flip: sp = sp.transpose(Image.FLIP_LEFT_RIGHT); pvx = sp.width - pvx
    if alpha < 1 or color:
        a = sp.split()[3].point(lambda v: int(v * alpha))
        sp = Image.new('RGBA', sp.size, color + (0,)) if color else sp.copy()
        sp.putalpha(a)
    x, y = w2i(wx, wy); im.alpha_composite(sp, (int(round(x - pvx)), int(round(y - (sp.height - pvy)))))


def cell(x, y): return (x * CW + CW / 2, -(y * CD + CD / 2))


MAT = cell(Wc // 2, Dc)
WALK = [(p['x'], p['y']) for p in room['walk']]          # 아래 끝 → 계단


class Walker:
    def __init__(self, kind, gid, pts, delay, speeds=None, fade_start=False, fade_end=False):
        self.kind, self.gid, self.pts, self.delay = kind, gid, pts, delay
        self.speeds = speeds or [72] * (len(pts) - 1)
        self.fade_start, self.fade_end = fade_start, fade_end
        self.durs = [math.dist(pts[i], pts[i + 1]) / self.speeds[i] for i in range(len(pts) - 1)]

    def state(self, t):
        """(위치, 걷는 중, 오른쪽, 뒤로, 옆, 이동 거리, 투명도)"""
        t -= self.delay
        right = away = side = False; trav = 0.0
        if t < 0: return self.pts[0], False, False, False, False, 0, 0.0 if self.fade_start else 1.0
        for i, d in enumerate(self.durs):
            a, b = self.pts[i], self.pts[i + 1]; dx, dy = b[0] - a[0], b[1] - a[1]; m = math.hypot(dx, dy)
            if abs(dx) > 0.5: right = dx > 0
            if abs(dy) > 0.5: away = dy > 0
            if m > 0.5: side = abs(dx) > abs(dy) * 1.2
            if t <= d:
                k = t / d if d else 1; pos = (a[0] + dx * k, a[1] + dy * k); trav += m * k
                alpha = 1.0
                if self.fade_start and i == 0: alpha = min(1, k * 2.5)
                if self.fade_end and i == len(self.durs) - 1: alpha = min(1, (1 - k) * 2.5)
                return pos, True, right, away, side, trav, alpha
            t -= d; trav += m
        return self.pts[-1], False, right, away, side, trav, 0.0 if self.fade_end else 1.0


def guest_path_in(seat):   # 정원 길 아래 → 계단 → 발매트 → (옆으로) → 좌석 칸 (위로)
    sx, sy = seat
    pts = WALK + [MAT, cell(Wc // 2, sy + 2), cell(sx, sy + 2), cell(sx, sy)]
    sp = [144] * (len(WALK) - 1) + [72] * 4
    return pts, sp


def guest_path_out(seat):
    pts, sp = guest_path_in(seat); return pts[::-1], sp[::-1]


pin, sin_ = guest_path_in((5, 3))
pout, sout = guest_path_out((1, 5))
pin2, sin2 = guest_path_in((2, 2))
home = cell(1, Dc)
walkers = [
    Walker('g', 'cat_a', pin, 0.2, sin_, fade_start=True),
    Walker('g', 'dog_b', pout, 0.0, sout, fade_end=True),
    Walker('g', 'owl_c', pin2, 3.4, sin2, fade_start=True),
    Walker('o', 'owner', [home, cell(4, Dc), cell(4, 6), cell(4, 6), cell(4, Dc), home], 1.0, [130] * 5),
]
seated = [('squirrel_b', (5, 7)), ('hedgehog_c', (2, 7))]
FPS, SEC = 12, 9.5
frames = []
for f in range(int(FPS * SEC)):
    t = f / FPS; im = bg.copy()
    for i, p in enumerate(room['trees']):
        piece = atlas.crop((p['x'], atlas.height - p['y'] - p['h'], p['x'] + p['w'], atlas.height - p['y']))
        wave = math.sin(t * 1.15 - p['wx'] * 0.025 + p['wy'] * 0.01) + 0.35 * math.sin(t * 2.7 + i)
        put(im, piece, p['wx'] + (1 if wave > 0.55 else 0), p['wy'], 0, 0)
    for bx in L['bulbs']:
        k = 0.5 + 0.5 * math.sin(t * 1.7 + bx * 0.37)
        put(im, glow, bx, L['bulbY'], 2, 2, 0.85 if k > 0.5 else 0.35, color=(255, 235, 158))
    draws = []
    for gid, c in seated:   # 앉은 손님 = 앞모습 + 까딱
        x, y = cell(*c); bob = 1 if math.sin(t * 2.4 + c[0]) > 0.6 else 0
        draws.append((y, sprite(f'Sprites/Guests/{gid}'), x, y + bob, 24, 1, 1.0, False))
    for w in walkers:
        pos, moving, right, away, side, trav, alpha = w.state(t)
        if alpha <= 0: continue
        lift = math.sin(((trav % 24) / 24) * math.pi) * 5 if moving else 0
        if w.kind == 'g':
            base = f'Sprites/Guests/{w.gid}'
            sp = (sprite(base + '_side') if moving and side else None) or (sprite(base + '_back') if moving and away else None) or sprite(base)
            flip = moving and right
            pv = (24, 1)
        else:
            view = None if not moving else 'owner_side' if side else 'owner_back' if away else 'owner_front'
            sp = (sprite(f'Sprites/Owner/{view}') if view else None) or sprite('Sprites/Owner/owner_base')
            flip = moving and right and view in (None, 'owner_side')
            pv = (sp.width / 2, 1)
        # 발밑 그림자
        sh = Image.new('RGBA', (14, 4), (0, 0, 0, 0))
        for yy in range(4):
            for xx in range(14):
                if ((xx - 6.5) / 7) ** 2 + ((yy - 1.5) / 2) ** 2 <= 1: sh.putpixel((xx, yy), (60, 40, 30, int(70 * alpha * (1 - lift / 10))))
        draws.append((pos[1] - 0.5, sh, pos[0], pos[1] - 1, 7, 2, 1.0, False))
        draws.append((pos[1], sp, pos[0], pos[1] + lift, pv[0], pv[1], alpha, flip))
    for d in sorted(draws, key=lambda d: -d[0]):   # 앞(아래)일수록 나중에
        put(im, d[1], d[2], d[3], d[4], d[5], d[6], d[7])
    # 실내·앞 데크·정원 길 윗부분만 잘라 보여 줌
    x0, y0 = w2i(-50, 40); x1, y1 = w2i(Wc * CW + 50, -560)
    crop = im.crop((max(0, int(x0)), max(0, int(y0)), min(im.width, int(x1)), min(H, int(y1))))
    frames.append(crop.resize((crop.width * K, crop.height * K), Image.NEAREST).convert('RGB'))
frames[0].save(OUT, save_all=True, append_images=frames[1:], duration=int(1000 / FPS), loop=0, optimize=True)
print('ok', len(frames), frames[0].size)
