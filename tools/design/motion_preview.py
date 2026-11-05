"""움직임 미리보기 GIF — CafeRoomView.DrawAmbient와 같은 식으로 나무 흔들림·전구·연못 반짝임·나비를 그린다 (2026-11-05).
사용: python3 tools/design/motion_preview.py <out.gif> [방 키=room_td_7x10] [초=4]
"""
import json, math, sys
from PIL import Image

R = 'Assets/Resources/'
OUT = sys.argv[1]; KEY = sys.argv[2] if len(sys.argv) > 2 else 'room_td_7x10'; SEC = float(sys.argv[3]) if len(sys.argv) > 3 else 4
L = json.load(open(R + 'Data/sprite_layout.json')); room = next(r for r in L['rooms'] if r['key'] == KEY)
bg = Image.open(R + f'Sprites/Room/{KEY}.png').convert('RGBA'); H = bg.height
atlas = Image.open(R + f"Sprites/Room/{room['treeAtlas']}.png").convert('RGBA')
fx = {n: Image.open(R + f'Sprites/Fx/{n}.png').convert('RGBA') for n in ('butterfly_0', 'butterfly_1', 'glint', 'bulb_glow', 'duck_0', 'duck_1', 'duckling_0', 'duckling_1', 'drops_0', 'drops_1')}
owner = Image.open(R + 'Sprites/Owner/owner_base.png').convert('RGBA')
bench_guest = Image.open(R + 'Sprites/Guests/rabbit_b.png').convert('RGBA')
CW, CD, PORCH, GARDEN = L['cellW'], L['cellD'], L['porch'], L['garden']
Wc, Dc = room['width'], room['depth']


def w2i(wx, wy): return room['pivotX'] + wx, H - room['pivotY'] - wy


def put(im, sp, wx, wy, pvx, pvy, color=None, alpha=1.0, flip=False):
    if flip: sp = sp.transpose(Image.FLIP_LEFT_RIGHT); pvx = sp.width - pvx
    if color or alpha < 1:
        c = color or (255, 255, 255)
        t = Image.new('RGBA', sp.size, c + (0,)); t.putalpha(sp.split()[3].point(lambda v: int(v * alpha))); sp = t
    x, y = w2i(wx, wy); im.alpha_composite(sp, (int(round(x - pvx)), int(round(y - (sp.height - pvy)))))


def hsh(n):
    n = ((n << 13) ^ n) & 0xffffffff
    n = n - (1 << 32) if n >= 1 << 31 else n
    v = (n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff
    return v / 2147483648.0


frames = []
for f in range(int(SEC * 10)):
    t = f / 10.0; im = bg.copy()
    for i, p in enumerate(room['trees']):
        piece = atlas.crop((p['x'], atlas.height - p['y'] - p['h'], p['x'] + p['w'], atlas.height - p['y']))
        wave = math.sin(t * 1.15 - p['wx'] * 0.025 + p['wy'] * 0.01) + 0.35 * math.sin(t * 2.7 + i)
        put(im, piece, p['wx'] + (1 if wave > 0.55 else 0), p['wy'], 0, 0)
    for bx in L['bulbs']:
        k = 0.5 + 0.5 * math.sin(t * 1.7 + bx * 0.37)
        put(im, fx['bulb_glow'], bx, L['bulbY'], 2, 2, (255, 235, 158), 0.85 if k > 0.5 else 0.35)
    if room['pond']:
        cx, cy, rx, ry = room['pond']
        for i in range(3):
            cyc = (t + i * 0.63) / 1.7; n = math.floor(cyc); ph = cyc - n
            if ph < 0.15 or ph > 0.55: continue
            a = hsh(n * 3 + i) * math.pi * 2; r = math.sqrt(hsh(n * 7 + i * 13)) * 0.7
            put(im, fx['glint'], round(cx + math.cos(a) * r * rx), round(cy + math.sin(a) * r * ry), 2, 2, None, 0.5 if (ph < 0.25 or ph > 0.45) else 0.95)
    if room.get('hasLife'):   # 정원 생기 (CafeRoomView.DrawDucks·사장님 물 주기·벤치 손님과 같은 식)
        st = room['stream']
        def sy(x):
            for i in range(1, len(st)):
                if x <= st[i]['x']:
                    a, b = st[i - 1], st[i]; k = (x - a['x']) / max(1e-6, b['x'] - a['x']); return a['y'] + (b['y'] - a['y']) * k
            return st[-1]['y']
        def swim(speed, a, b, count, phase):
            u = 0.5 - 0.5 * math.cos(t * speed * math.pi * 2 + phase); right = math.sin(t * speed * math.pi * 2 + phase) > 0
            head = a + (b - a) * u; frame = math.floor(t * 2.5 + phase) % 2
            for i in range(count):
                x = head + (-1 if right else 1) * (0 if i == 0 else 6 + i * 8)
                n = ('duck_' if i == 0 else 'duckling_') + str(frame); sp = fx[n]
                put(im, sp, round(x), round(sy(x) - 3 + (0 if (i + frame) % 2 == 0 else 1)), sp.width / 2, 0, None, 1.0, right)
        bx = room['bridgeX']
        swim(0.11, st[0]['x'] + 12, bx - 30, 3, 0); swim(0.08, bx + 30, st[-1]['x'] - 12, 1, 1.7)
        bd = room['bed']; put(im, owner, bd['x'], bd['y'], owner.width / 2, 1)
        dr = fx['drops_0' if math.floor(t * 4) % 2 == 0 else 'drops_1']; put(im, dr, bd['x'] - 20, bd['y'] + 2, dr.width / 2, 0)
        bn = room['bench']; put(im, bench_guest, bn['x'], bn['y'], 24, 1)
    if GARDEN > 0 and KEY.startswith('room'):
        top = -(Dc * CD + PORCH + 120); bottom = -(Dc * CD + PORCH + GARDEN - 30); left, right = -20, Wc * CW + 20
        cols = [(255, 178, 204), (255, 219, 102), (191, 217, 255)]
        for i in range(3):
            def fly(tt):
                return (left + (right - left) * (i + .5) / 3 + math.sin(tt * 0.37 * (1 + i * 0.21) + i) * 46 + math.sin(tt * 1.3 + i) * 8,
                        top + (bottom - top) * (0.25 + 0.25 * i) + math.sin(tt * 0.29 + i * 2) * 22 + math.sin(tt * 2.1 + i) * 4)
            x, y = fly(t); right_ = fly(t + 0.05)[0] > x
            sp = fx['butterfly_0' if math.floor(t * 9 + i * 3) % 2 == 0 else 'butterfly_1']
            put(im, sp, round(x), round(y), 3.5, 0, cols[i], 1.0, not right_)
    im = im.crop((0, H - 470, im.width, H))   # 정원 쪽 (나무·연못·나비)
    frames.append(im.convert('RGB').resize((im.width * 2, im.height * 2), Image.NEAREST))
frames[0].save(OUT, save_all=True, append_images=frames[1:], duration=100, loop=0)
print('saved', OUT, len(frames))
