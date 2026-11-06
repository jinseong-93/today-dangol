"""작은 손맛 이펙트 도트 (2026-11-06, 사용자 "다음 진행" → pixelfx 대신 "우리 코드로 직접").

방법은 pixelfx(MIT, github.com/patch-gg/pixelfx, Patch / Sprite Fusion의 Hugo Duprez)를 읽고 참고만 함 — 코드는 실행·복사하지 않음:
첫 프레임 흰 섬광 원, 바닥 고리, 사방으로 튀는 별, 빛은 왼쪽 위, 빨리 나가고 천천히 멈춤(ease-out), 한 번 재생은 비어서 끝남.
게임 그림 규칙과 같게: 같은 계열 진한 외곽선, 따뜻한 팔레트, 반투명 대신 디더링으로 사라짐.

만드는 것: Assets/Resources/Sprites/Fx/fx_{id}.png (프레임 가로 한 줄) + Resources/Data/fx.json (프레임 크기·수·fps·기준점)
- coin    : 서빙 결제 — 코인 셋이 테이블에서 튀어 올라 돌며 반짝이고 사라짐
- heart   : 하트를 받음 — 하트가 통통 커졌다 떠오르고 작은 하트·별
- confetti: 친해짐·소문 단계·마을 건물 — 색종이 터짐 + 별
- poof    : 가구를 놓음 — 바닥에서 크림색 먼지 고리
- sparkle : 수확·빈터 다듬기 — 네 갈래 반짝임 몇 개
사용: python3 tools/design/fx_px.py
"""
import json, math, os, random
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT_SPR = os.path.join(ROOT, 'Assets/Resources/Sprites/Fx')
OUT_JSON = os.path.join(ROOT, 'Assets/Resources/Data/fx.json')

hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (1, 3, 5))
mix = lambda a, b, t: tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
bayer = lambda x, y: (BAYER[y & 3][x & 3] + 0.5) / 16.0
INK = hx('#3B2A22')
GOLD = [hx('#7A4E14'), hx('#B8801E'), hx('#E8B23A'), hx('#FFD86A'), hx('#FFF2B8')]
PINK = [hx('#9E3A52'), hx('#D9566E'), hx('#F07E92'), hx('#FBB6C2'), hx('#FFE6EC')]
CREAM = [hx('#B8A486'), hx('#D8C6A6'), hx('#EEE2CA'), hx('#FFF8EA')]
CONF = [hx('#F07E92'), hx('#FFD86A'), hx('#8FC6E8'), hx('#9DD08A'), hx('#C7A6E8'), hx('#F6A35E')]
WHITE = (255, 255, 255)
FPS = 15
out_ease = lambda u: 1 - (1 - u) ** 3


class Frame:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); self.p = self.im.load()

    def set(self, x, y, c, fade=1.0):
        """fade < 1이면 베이어 디더링으로 성기게 (반투명 대신 도트답게 사라짐)."""
        x, y = int(round(x)), int(round(y))
        if not (0 <= x < self.w and 0 <= y < self.h): return
        if fade < 1 and bayer(x, y) > fade: return
        self.p[x, y] = c + (255,) if len(c) == 3 else c

    def disc(self, cx, cy, r, c, fade=1.0):
        for y in range(int(cy - r) - 1, int(cy + r) + 2):
            for x in range(int(cx - r) - 1, int(cx + r) + 2):
                if (x - cx) ** 2 + (y - cy) ** 2 <= r * r: self.set(x, y, c, fade)

    def ring(self, cx, cy, rx, ry, c, th=1.0, fade=1.0):
        for y in range(int(cy - ry) - 2, int(cy + ry) + 3):
            for x in range(int(cx - rx) - 2, int(cx + rx) + 3):
                d = math.hypot((x - cx) / max(rx, .5), (y - cy) / max(ry, .5))
                if abs(d - 1) * min(rx, ry) <= th * .6: self.set(x, y, c, fade)

    def star(self, cx, cy, s, c, core=WHITE, fade=1.0):
        """네 갈래 반짝임: s = 팔 길이."""
        self.set(cx, cy, core, fade)
        for k in range(1, int(s) + 1):
            for dx, dy in ((k, 0), (-k, 0), (0, k), (0, -k)):
                self.set(cx + dx, cy + dy, c if k > 1 else core, fade)

    def outline(self, color=None):
        snap = self.im.copy().load()
        for y in range(self.h):
            for x in range(self.w):
                if snap[x, y][3]: continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    X, Y = x + dx, y + dy
                    if 0 <= X < self.w and 0 <= Y < self.h and snap[X, Y][3] and snap[X, Y][:3] != WHITE:
                        self.p[x, y] = (color or mix(snap[X, Y][:3], INK, .6)) + (255,); break


def coin_draw(f, x, y, r, turn, flash=False):
    """코인: turn(0..1) = 앞면 폭 (돌아감). 테두리 어둡게, 왼쪽 위 빛, 가운데 새김."""
    rx = max(.7, r * abs(turn)); ry = r
    for yy in range(int(y - ry) - 1, int(y + ry) + 2):
        for xx in range(int(x - rx) - 1, int(x + rx) + 2):
            u, v = (xx - x) / rx, (yy - y) / ry
            d = math.hypot(u, v)
            if d > 1: continue
            if flash: c = WHITE
            elif d > .78: c = GOLD[1] if u + v > -.3 else GOLD[3]
            elif rx > 2 and abs(xx - x) < .6 and abs(v) < .45: c = GOLD[1]
            else:
                l = -(u * .6 + v * .8)
                c = GOLD[4] if l > .45 else GOLD[3] if l > 0 else GOLD[2]
            f.set(xx, yy, c)


def fx_coin():
    W, H, N = 48, 56, 13; px, py = 24, 50
    rnd = random.Random(4)
    coins = [dict(vx=s * rnd.uniform(26, 40), vy=-rnd.uniform(110, 140), ph=rnd.uniform(0, 6), sp=rnd.uniform(10, 14)) for s in (-1, 0, 1)]
    stars = [(rnd.uniform(0, 6.28), rnd.uniform(40, 80), rnd.uniform(.2, .5)) for _ in range(8)]
    frames = []
    for i in range(N):
        t = i / FPS; f = Frame(W, H)
        if i == 0: f.disc(px, py - 8, 5, WHITE)
        if 1 <= i <= 4:                                                         # 바닥 고리
            k = (i - 1) / 3; f.ring(px, py, 6 + 14 * out_ease(k), 3 + 5 * out_ease(k), GOLD[3], fade=1 - k * .7)
        for c in coins:
            x = px + c['vx'] * t; y = py - 8 + c['vy'] * t + 260 * t * t
            life = 1 - max(0, (i - 8) / 5)
            if life <= 0: continue
            coin_draw(f, x, y, 5, math.cos(c['ph'] + c['sp'] * t), flash=(i == 1))
        f.outline()
        for (a, sp, l) in stars:                                                 # 별 (외곽선 없이)
            if t > l + .1: continue
            d = sp * out_ease(min(1, t / l)); fade = 1 - t / (l + .1)
            f.star(px + math.cos(a) * d, py - 10 + math.sin(a) * d * .7, 2 if fade > .5 else 1, GOLD[3], fade=fade + .2)
        frames.append(f.im)
    return frames, px, H - py


def heart_shape(f, cx, cy, s, pal, fade=1.0):
    """하트: s = 반지름 비슷한 크기. 왼쪽 위 빛."""
    for yy in range(int(cy - s * 1.2) - 1, int(cy + s * 1.3) + 2):
        for xx in range(int(cx - s * 1.3) - 1, int(cx + s * 1.3) + 2):
            x, y = (xx - cx) / s, -(yy - cy) / s
            if (x * x + y * y - 1) ** 3 - x * x * y ** 3 <= 0:
                l = -x * .6 + y * .8
                c = pal[3] if l > .6 else pal[2] if l > -.2 else pal[1]
                f.set(xx, yy, c, fade)
    hxp, hyp = cx - s * .55, cy - s * .35
    f.set(hxp, hyp, pal[4], fade); f.set(hxp + 1, hyp, pal[4], fade)


def fx_heart():
    W, H, N = 40, 56, 14; px, py = 20, 50
    rnd = random.Random(7)
    smalls = [(rnd.uniform(-14, 14), rnd.uniform(.05, .3), rnd.uniform(26, 40)) for _ in range(4)]
    frames = []
    for i in range(N):
        t = i / FPS; f = Frame(W, H)
        # 통통: 0 → 1.3 → 1 (빨리 커졌다 살짝 줄어듦), 위로 천천히 떠오름, 끝에 디더링으로 사라짐
        s = 7 * (out_ease(min(1, t / .13)) * (1.25 - .25 * min(1, max(0, (t - .13) / .15))))
        y = py - 18 - 16 * out_ease(min(1, t / .9))
        fade = 1 - max(0, (i - 9) / 5)
        if s > .5: heart_shape(f, px, y, s, PINK, fade)
        for (dx, d0, rise) in smalls:
            if t < d0: continue
            u = (t - d0) / .7
            if u > 1: continue
            heart_shape(f, px + dx + math.sin(u * 6) * 2, py - 14 - rise * out_ease(u), 2.4, PINK, 1 - u)
        f.outline()
        if i <= 3:
            for k in range(4):
                a = k * 1.57 + .78; d = 6 + 18 * out_ease(i / 3)
                f.star(px + math.cos(a) * d, y + math.sin(a) * d, 2 - (i > 2), PINK[3], fade=1 - i / 4)
        frames.append(f.im)
    return frames, px, H - py


def fx_confetti():
    """색종이: 조각 4×2·3×2(1x에서도 보이게, 초안은 2×1이라 점으로만 보였음) + 아래·오른쪽 진한 테두리 + 큰 별 셋."""
    W, H, N = 80, 88, 22; px, py = 40, 80
    rnd = random.Random(11)
    bits = [dict(a=rnd.uniform(-2.8, -0.35), sp=rnd.uniform(90, 175), c=rnd.choice(CONF), w=rnd.choice((3, 4, 4)), ph=rnd.uniform(0, 6),
                 sw=rnd.uniform(7, 12), life=rnd.uniform(.85, 1.3)) for _ in range(34)]
    stars = [(-18, -46, .05, 4), (20, -40, .2, 3), (0, -58, .35, 4), (-26, -26, .5, 3)]
    frames = []
    for i in range(N):
        t = i / FPS; f = Frame(W, H)
        if i == 0: f.disc(px, py - 26, 8, WHITE)
        if i == 1: f.ring(px, py - 26, 12, 12, hx('#FFF2B8'), th=2.4)
        for b in bits:
            vx, vy = math.cos(b['a']) * b['sp'], math.sin(b['a']) * b['sp']
            drag = (1 - math.exp(-3.2 * t)) / 3.2
            x = px + vx * drag + math.sin(t * b['sw'] + b['ph']) * 3 * min(1, t * 3)
            y = py - 26 + vy * drag + 34 * t * t
            fade = 1 - max(0, (t - b['life'] * .75) / (b['life'] * .25))
            if fade <= 0: continue
            flip = math.cos(t * b['sw'] + b['ph'])
            ww = max(1, round(b['w'] * abs(flip)))
            c = b['c'] if flip > 0 else mix(b['c'], INK, .22)
            for k in range(ww):
                f.set(x + k, y, mix(c, WHITE, .25), fade); f.set(x + k, y + 1, c, fade)
                f.set(x + k, y + 2, mix(c, INK, .45), fade)
            f.set(x + ww, y + 1, mix(c, INK, .45), fade)
        for (dx, dy, t0, sz) in stars:
            u = (t - t0) / .4
            if 0 <= u <= 1: f.star(px + dx, py + dy, max(1, round(sz * (1 - abs(u - .35) / .65))), hx('#FFE48A'))
        frames.append(f.im)
    return frames, px, H - py


def fx_poof():
    """먼지: 둥근 뭉치가 바닥을 따라 퍼지며 작아짐 — 덩어리는 3단 명암 + 외곽선, 디더링은 마지막 두 프레임만 (초안은 점무늬가 지저분했음)."""
    W, H, N = 72, 32, 9; px, py = 36, 24
    rnd = random.Random(3)
    puffs = [(a, rnd.uniform(.85, 1.1), rnd.uniform(4, 5.5)) for a in [k * 6.283 / 8 + rnd.uniform(-.15, .15) for k in range(8)]]
    frames = []
    for i in range(N):
        u = i / (N - 1); f = Frame(W, H)
        fade = 1.0 if i < N - 2 else (.55 if i == N - 2 else .25)
        for (a, sp, r) in sorted(puffs, key=lambda q: math.sin(q[0])):
            d = out_ease(u) * 26 * sp
            x, y = px + math.cos(a) * d, py + math.sin(a) * d * .42 - 3 - u * 3
            rr = r * (1 - u * .6) + (1.2 if i == 1 else 0)
            for yy in range(int(y - rr) - 1, int(y + rr) + 2):
                for xx in range(int(x - rr) - 1, int(x + rr) + 2):
                    dd = math.hypot(xx - x, yy - y)
                    if dd > rr: continue
                    l = -((xx - x) * .6 + (yy - y) * .8) / rr
                    c = CREAM[3] if l > .35 else CREAM[2] if l > -.35 else CREAM[1]
                    f.set(xx, yy, c, fade)
        if i < N - 2: f.outline(mix(CREAM[0], INK, .3))
        frames.append(f.im)
    return frames, px, H - py


def fx_sparkle():
    W, H, N = 56, 56, 12; px, py = 28, 48
    rnd = random.Random(9)
    sp = [(rnd.uniform(-18, 18), rnd.uniform(-38, -4), rnd.uniform(0, .35), rnd.choice((4, 5, 6))) for _ in range(7)]
    frames = []
    for i in range(N):
        t = i / FPS; f = Frame(W, H)
        for (dx, dy, t0, s) in sp:
            u = (t - t0) / .4
            if not 0 <= u <= 1: continue
            k = 1 - abs(u - .35) / .65
            f.star(px + dx, py + dy - u * 4, max(1, round(s * k)), GOLD[3], fade=.4 + k)
        frames.append(f.im)
    return frames, px, H - py


FX = {'coin': fx_coin, 'heart': fx_heart, 'confetti': fx_confetti, 'poof': fx_poof, 'sparkle': fx_sparkle}


def main():
    os.makedirs(OUT_SPR, exist_ok=True)
    meta = {'_note': 'tools/design/fx_px.py가 만듦. 그림 = Sprites/Fx/fx_{id}.png 가로 한 줄, pivot = 프레임 왼쪽 아래 기준 (x, y)', 'fx': []}
    for fid, fn in FX.items():
        frames, pvx, pvy = fn()
        w, h = frames[0].size
        strip = Image.new('RGBA', (w * len(frames), h), (0, 0, 0, 0))
        for k, fr in enumerate(frames): strip.paste(fr, (k * w, 0))
        strip.save(os.path.join(OUT_SPR, f'fx_{fid}.png'))
        meta['fx'].append({'id': fid, 'w': w, 'h': h, 'frames': len(frames), 'fps': FPS, 'pivotX': pvx, 'pivotY': pvy})
    json.dump(meta, open(OUT_JSON, 'w'), ensure_ascii=False, indent=1)
    print('fx', [m['id'] for m in meta['fx']])


if __name__ == '__main__':
    main()
