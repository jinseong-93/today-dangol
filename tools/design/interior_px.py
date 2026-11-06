"""카페 실내 가구 손그림 도트 (2026-11-06, 사용자 "졸라구리다" → 가구 그림 자체·손님과 크기 안 맞음).

예전: 복셀(6px 블록)을 쌓아 그려서 몬스테라·벽난로·러그가 각진 덩어리였고, 의자(45px)가 앉은 손님(48px)만 해서
손님이 의자 앞에 둥둥 떠 보였음. 이제 마을·정원(village_px·outdoor_px)과 같은 손그림 규칙으로 1px 단위로 그림.

크기 기준 (칸 48×24, 손님 48px 큰 머리)
- 의자 앉는 판 높이 9px, 등받이 꼭대기 26px → 앉은 손님 어깨 밑. 테이블 윗면 높이 16px(윗면 뒤 끝 = 칸 가운데 −26).
- 테이블 바로 뒤 의자에 앉은 손님은 화면에서 테이블 쪽으로 17px 당겨 그림(CafeRoomView.SitPos TuckIn) →
  테이블 윗면이 손님 아랫몸 12px를 가려 '테이블에 앉은' 모습.
- 장식은 한 칸(48px) 폭 안, 키는 손님 정도(최대 52px).
도트 규칙(바깥과 같음): 빛은 왼쪽 위 — 윗면·왼쪽 가장자리 밝게, 오른쪽·아래 어둡게(디더링), 외곽선은 같은 계열 진한 색,
바닥 그림자는 오른쪽 아래(실내 따뜻한 갈색 반투명, export_topdown.SHADOW_IN과 같은 색).

sprite(fid) → (그림, 기준점 x, 기준점 y(위에서부터)) — 기준점 = 첫 칸 바닥 가운데 (export_topdown.render_td와 같은 약속).
테이블 소품은 기준점 = 테이블 칸 가운데(소품은 윗면 높이에 올려 그림).
"""
import math, random
from PIL import Image
import outdoor_px as op
from outdoor_px import hx, mix, bayer

INK = hx('#3B2A22')
SHADOW_IN = (90, 60, 40, 52)

# 색 묶음: [어둡게, 기본, 밝게, 빛]
OAK = [hx('#7A5034'), hx('#A0703F'), hx('#C08D58'), hx('#DDB27E')]
WALNUT = [hx('#4E3326'), hx('#6B4733'), hx('#8A6045'), hx('#A87B5A')]
PINE = [hx('#7A3E2A'), hx('#A85A3C'), hx('#C47652'), hx('#DE9A74')]   # 의자: 바닥(밝은 오크)과 구분되게 붉은 체리색 (검토 1회차)
HONEY = [hx('#8A5A30'), hx('#C08A4E'), hx('#E6BC80'), hx('#F6DCA8')]   # 테이블 윗면: 바닥보다 밝게
CREAM = [hx('#C9B597'), hx('#E6D6BA'), hx('#F4EAD6'), hx('#FFF9EE')]
TERRA = [hx('#8E4A36'), hx('#B5654A'), hx('#CF7F60'), hx('#E6A285')]
LEAF = [hx('#2F5A35'), hx('#3F7444'), hx('#5A9456'), hx('#7FB46C'), hx('#A9D18A')]
BRICK = [hx('#7C4337'), hx('#9F5A48'), hx('#BC745E'), hx('#D29379')]
STONEW = [hx('#8E867A'), hx('#B0A898'), hx('#CCC5B5'), hx('#E4DFD2')]
TEAL = [hx('#2F6F78'), hx('#4E9AA0'), hx('#77BDBE'), hx('#A9DCD6')]
WATER = [hx('#2E6E95'), hx('#4A92B8'), hx('#73B4D2'), hx('#A8D8EA')]
PINK = [hx('#B85F72'), hx('#DC8597'), hx('#F0AEBB'), hx('#FBD5DC')]
RED = [hx('#8E2F2E'), hx('#B8443D'), hx('#D9624F'), hx('#EE8C74')]
BRASS = [hx('#8A6326'), hx('#B98A35'), hx('#DCB054'), hx('#F4D98A')]
NAVY = [hx('#2B2F45'), hx('#3E4462'), hx('#565E82'), hx('#7880A6')]
GREY = [hx('#6A6560'), hx('#8E8880'), hx('#B2ABA0'), hx('#D2CCC2')]
WHITE = [hx('#BDB6AA'), hx('#DDD7CB'), hx('#F2EEE6'), hx('#FFFFFF')]
FLAME = [hx('#C8461E'), hx('#F07A2A'), hx('#FFB547'), hx('#FFE59A')]
BOOKS = [hx('#B8443D'), hx('#4E7FA8'), hx('#5A9456'), hx('#DCB054'), hx('#8C5E9E'), hx('#E6D6BA'), hx('#D9785A')]

W_, H_, CX, BY = 112, 104, 56, 84          # 캔버스, 기준점(첫 칸 바닥 가운데)
TABLE_TOP = 16                               # 테이블 윗면 높이
SEAT_LIFT = {'basic_chair': 9, 'wood_stool': 10, 'mushroom_stool': 12, 'beanbag': 8, 'shell_cushion': 6}
FLAT = {'check_rug', 'white_rug', 'skylight'}


class Spr:
    """그림 한 장: obj(가구) + 그림자(바닥). finish()에서 obj 외곽선 → 그림자 위에 얹음."""

    def __init__(self, w=W_, h=H_):
        self.cv = op.Canvas(w, h, sprite=True)
        self.d = self.cv.d
        self.shadow = set()

    def set(self, x, y, c): self.cv.set(int(x), int(y), c)

    # ---- 그림자 (오른쪽 아래로)
    def sh_ellipse(self, cx, cy, rx, ry):
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1: self.shadow.add((x, y))

    def sh_rect(self, x0, y0, x1, y1):
        for y in range(int(y0), int(y1) + 1):
            for x in range(int(x0), int(x1) + 1): self.shadow.add((x, y))

    def finish(self, outline=True):
        obj = self.cv.im
        if outline: _outline(obj)
        im = Image.new('RGBA', obj.size, (0, 0, 0, 0)); p = im.load()
        for (x, y) in self.shadow:
            if not (0 <= x < im.width and 0 <= y < im.height): continue
            edge = any((x + a, y + b) not in self.shadow for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge and bayer(x, y) < 0.5: continue
            p[x, y] = SHADOW_IN
        im.alpha_composite(obj)
        return im


def _outline(im):
    p = im.load(); snap = im.copy().load(); w, h = im.size
    for y in range(h):
        for x in range(w):
            if snap[x, y][3] > 100: continue
            best = None
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + dx, y + dy
                if 0 <= X < w and 0 <= Y < h and snap[X, Y][3] > 100: best = snap[X, Y]; break
            if best: p[x, y] = mix(best[:3], INK, .6) + (255,)


# ---------------------------------------------------------------- 기본 모양

def top_face(s, x0, y0, x1, y1, pal, grain=False):
    """윗면: 뒤 가장자리 빛, 왼쪽 가장자리 디더링 빛, 오른쪽 끝 어둡게."""
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            c = pal[2]
            if grain and (y - y0) % 4 == 3 and bayer(x, y) > 0.3: c = mix(pal[2], pal[1], 0.5)
            if y == y0: c = pal[3]
            elif x == x0 and bayer(x, y) > 0.3: c = pal[3]
            elif x >= x1 - 1: c = pal[1]
            s.set(x, y, c)


def front_face(s, x0, y0, x1, y1, pal, grain=False):
    """앞면: 기본 색, 아래로 갈수록 디더링으로 어둡게, 오른쪽 끝·맨 아래 어둡게."""
    hgt = max(1, y1 - y0)
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            c = pal[1]
            u = (y - y0) / hgt
            if grain and (x - x0) % 7 == 6: c = mix(pal[1], pal[0], 0.5)
            if u > 0.5 and bayer(x, y) < (u - 0.5) * 1.2: c = pal[0]
            if y == y1 or x >= x1 - 1: c = pal[0]
            if y == y0: c = mix(pal[1], pal[2], 0.5)
            s.set(x, y, c)


def box(s, x0, x1, yb, yf, z1, z0=0, pal=OAK, grain=False):
    """바닥 발자국(x0..x1, 뒤 yb..앞 yf), 높이 z0..z1 상자. 윗면은 z1만큼 올라감."""
    top_face(s, x0, yb - z1, x1, yf - z1, pal, grain)
    if z1 - z0 > 0: front_face(s, x0, yf - z1 + 1, x1, yf - z0, pal, grain)


def ellipse_fill(s, cx, cy, rx, ry, pal, light=True):
    """위에서 본 둥근 면: 왼쪽 위 밝게, 오른쪽 아래 어둡게 (디더링)."""
    for y in range(int(cy - ry), int(cy + ry) + 1):
        for x in range(int(cx - rx), int(cx + rx) + 1):
            u, v = (x - cx) / max(rx, .5), (y - cy) / max(ry, .5)
            if u * u + v * v > 1.0: continue
            k = -(u * 0.6 + v * 0.8)
            c = pal[2]
            if light and k > 0.55 and bayer(x, y) > 0.25: c = pal[3]
            elif k < -0.45 and bayer(x, y) < 0.6: c = pal[1]
            if k < -0.8: c = pal[1]
            s.set(x, y, c)


def cylinder(s, cx, by, rx, ry, h, pal, top=True):
    """원기둥: 옆면(왼쪽 빛·오른쪽 그늘) + 아래 둥근 끝 + 윗면 타원."""
    for x in range(int(cx - rx), int(cx + rx) + 1):
        u = (x - cx) / max(rx, .5)
        if abs(u) > 1: continue
        yb = by + ry * math.sqrt(max(0, 1 - u * u))
        for y in range(int(by - h), int(yb) + 1):
            c = pal[1]
            if u < -0.55: c = pal[2] if bayer(x, y) > 0.3 else pal[1]
            if u > 0.45: c = pal[0] if bayer(x, y) < (u - 0.45) * 2.5 else pal[1]
            if u > 0.8: c = pal[0]
            s.set(x, y, c)
    if top: ellipse_fill(s, cx, by - h, rx, ry, [pal[1], pal[2], pal[3], mix(pal[3], (255, 255, 255), .3)])


def ball(s, cx, cy, r, pal, ry=None):
    """공·덩어리 (잎·쿠션·과일): 공 모양 명암 4단 + 디더링."""
    ry = ry or r
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - r) - 1, int(cx + r) + 2):
            u, v = (x - cx) / r, (y - cy) / ry
            d2 = u * u + v * v
            if d2 > 1: continue
            z = math.sqrt(1 - d2)
            lit = max(0, -u * 0.55 - v * 0.65 + z * 0.52)
            i = op.shade_index(min(1, lit), x, y, len(pal))
            s.set(x, y, pal[i])


def blob(s, cx, cy, r, ry, pal):
    """평면 명암 3단 덩어리 (쿠션류): 디더링 없이 띠로 + 왼쪽 위 2×1 빛 (검토 1회차: 디더링이 노이즈처럼 보였음)."""
    for y in range(int(cy - ry), int(cy + ry) + 1):
        for x in range(int(cx - r), int(cx + r) + 1):
            u, v = (x - cx) / r, (y - cy) / ry
            if u * u + v * v > 1: continue
            k = -(u * .55 + v * .75)
            c = pal[2] if k > .25 else (pal[1] if k > -.45 else pal[0])
            s.set(x, y, c)
    hx0, hy0 = int(cx - r * .45), int(cy - ry * .5)
    s.set(hx0, hy0, pal[3]); s.set(hx0 + 1, hy0, pal[3])


def leaf(s, cx, cy, ang, ln, wd, pal, split=False):
    """잎 한 장: 방향 ang(도), 길이 ln, 폭 wd. 가운데 잎맥, split = 몬스테라 갈라짐."""
    a = math.radians(ang); ux, uy = math.cos(a), math.sin(a); nx, ny = -uy, ux
    for t10 in range(0, int(ln * 10) + 1):
        t = t10 / 10
        half = wd * math.sin(math.pi * min(1, t / ln)) * (1 if t < ln * 0.85 else 0.8)
        for w10 in range(int(-half * 10), int(half * 10) + 1):
            w = w10 / 10
            x, y = cx + ux * t + nx * w, cy + uy * t + ny * w
            side = w / max(half, .5)
            c = pal[3] if side < -0.35 else (pal[1] if side > 0.4 else pal[2])
            if split and int(t) % 4 == 2 and abs(side) > 0.45: continue
            s.set(round(x), round(y), c)
    for t in range(1, int(ln) - 1):
        s.set(round(cx + ux * t), round(cy + uy * t), pal[1])


def legs(s, xs, y_top, y_bot, pal):
    for x in xs:
        for y in range(y_top, y_bot + 1):
            s.set(x, y, pal[1]); s.set(x + 1, y, pal[0])


# ---------------------------------------------------------------- 테이블·의자

def table():
    """둥근 카페 테이블: 윗면 높이 16, 가운데 기둥 + 둥근 받침."""
    s = Spr(); cx, by = CX, BY
    cy = by - 2 - TABLE_TOP
    s.sh_ellipse(cx + 6, by + 3, 19, 6)
    ellipse_fill(s, cx, by + 3, 9, 3, WALNUT)
    for y in range(cy + 4, by + 3):
        for x in range(cx - 2, cx + 3): s.set(x, y, WALNUT[1] if x < cx + 1 else WALNUT[0])
        s.set(cx - 2, y, WALNUT[2])
    cylinder(s, cx, cy, 20, 8, 3, WALNUT, top=False)                    # 두께 (어둡게)
    ellipse_fill(s, cx, cy - 3, 20, 8, HONEY)
    ellipse_fill(s, cx + 1, cy - 3, 8, 3, CREAM, light=False)                   # 가운데 레이스 받침
    return s.finish(), cx, by


def table_wide():
    """2인·4인 세트 긴 테이블 (두 칸): 밝은 윗면(판자 결 + 가운데 천 러너) + 어두운 앞판 + 네 다리.
    검토 1회차: 윗면이 앞면·바닥과 같은 색이라 벤치처럼 보였음 → 윗면을 밝게, 앞판을 어둡게, 앞 모서리 빛 1px."""
    s = Spr(160, H_); cx, by = 40, BY
    x0, x1 = cx - 21, cx + 48 + 21
    yb, yf = by - 9, by + 6
    ty0, ty1 = yb - TABLE_TOP, yf - TABLE_TOP
    s.sh_rect(x0 + 6, by - 4, x1 + 6, by + 9)
    legs(s, (x0 + 2, x1 - 4), ty1 + 2, yf + 1, WALNUT)
    legs(s, (x0 + 5, x1 - 7), ty0 + 4, yb + 2, WALNUT)
    for y in range(ty0, ty1 + 1):                                             # 윗면
        for x in range(x0, x1 + 1):
            c = HONEY[2]
            if (y - ty0) % 5 == 4: c = mix(HONEY[2], HONEY[1], .45)               # 판자 결 (가로)
            if y == ty0: c = HONEY[3]
            elif x == x0: c = HONEY[3]
            elif x >= x1 - 1: c = HONEY[1]
            if x in (x0 + 23, x0 + 70) and y > ty0: c = mix(HONEY[2], HONEY[0], .35)   # 이음새 둘
            s.set(x, y, c)
    for y in (ty0 + 4, ty0 + 9):                                                # 결 방향 빛 줄 (검토 2회차: 흰 러너가 틀처럼 보여 뺌)
        for x in range(x0 + 4, x1 - 6):
            if (x * 7 + y) % 11 < 7: s.set(x, y, HONEY[3])
    for x in range(x0, x1 + 1): s.set(x, ty1 + 1, HONEY[3] if x < x1 - 1 else HONEY[1])   # 앞 모서리 빛
    for y in range(ty1 + 2, ty1 + 5):                                          # 앞판 (어둡게)
        for x in range(x0, x1 + 1): s.set(x, y, WALNUT[2] if y == ty1 + 2 else WALNUT[1] if x < x1 - 1 else WALNUT[0])
    return s.finish(), cx, by


def chair(facing):
    """기본 의자 4방향: py = 앞(카메라)을 봄 → 테이블 뒤 자리, my = 뒤를 봄, px = 오른쪽을 봄, mx = 왼쪽."""
    s = Spr(); cx, by = CX, BY
    z = SEAT_LIFT['basic_chair']
    s.sh_rect(cx - 6, by - 2, cx + 13, by + 6)
    if facing in ('py', 'my'):
        legs(s, (cx - 9, cx + 7), by - z + 2, by + 3, WALNUT)
        back = by - 5 if facing == 'py' else by + 3                       # 등받이 자리 (뒤 / 앞)
        if facing == 'py': _backrest(s, cx - 10, cx + 10, back, 26, z)
        box(s, cx - 10, cx + 10, by - 6, by + 3, z, z - 2, PINE, grain=True)
        if facing == 'my': _backrest(s, cx - 10, cx + 10, back, 26, z)
    else:
        legs(s, (cx - 8, cx + 7), by - z + 2, by + 3, WALNUT)
        box(s, cx - 9, cx + 9, by - 6, by + 3, z, z - 2, PINE, grain=True)
        bx = cx - 10 if facing == 'px' else cx + 8                        # 등받이: 바라보는 반대쪽
        for y in range(by - 6 - 26, by + 3 - z + 1):
            for x in range(bx, bx + 3):
                c = PINE[2] if x == bx else (PINE[1] if x == bx + 1 else PINE[0])
                if y < by - 6 - 26 + 2: c = PINE[3]
                if (y - (by - 32)) % 7 == 6: c = PINE[0]
                s.set(x, y, c)
    return s.finish(), cx, by


def _backrest(s, x0, x1, yb, top, z):
    """등받이: 기둥 둘 + 위 가로대(굽은 판) + 가운데 세로살 셋."""
    yt = yb - top
    for x in (x0, x0 + 1, x1 - 1, x1):
        for y in range(yt, yb - z + 3):
            s.set(x, y, PINE[2] if x in (x0, x1 - 1) else PINE[0])
    for y in range(yt, yt + 5):
        for x in range(x0, x1 + 1):
            c = PINE[3] if y == yt else (PINE[2] if y < yt + 3 else PINE[1])
            if y == yt + 4: c = PINE[0]
            if x >= x1 - 1: c = PINE[1]
            s.set(x, y, c)
    for x in (x0 + 6, x1 - 7):
        for y in range(yt + 5, yb - z + 1):
            s.set(x, y, PINE[1]); s.set(x + 1, y, PINE[0])


def wood_stool():
    s = Spr(); cx, by = CX, BY; z = SEAT_LIFT['wood_stool']
    s.sh_ellipse(cx + 5, by + 3, 10, 4)
    for x, y0 in ((cx - 7, by + 1), (cx + 6, by + 1), (cx, by + 4)):
        for y in range(by - z + 1, y0 + 1): s.set(x, y, WALNUT[2]); s.set(x + 1, y, WALNUT[0])
    cylinder(s, cx, by - z, 9, 4, 2, OAK, top=False)
    ellipse_fill(s, cx, by - z - 2, 9, 4, OAK)
    return s.finish(), cx, by


def mushroom_stool():
    s = Spr(); cx, by = CX, BY; z = SEAT_LIFT['mushroom_stool']
    s.sh_ellipse(cx + 5, by + 3, 12, 4)
    cylinder(s, cx, by, 6, 3, z - 2, CREAM, top=False)
    cylinder(s, cx, by - z + 2, 12, 5, 3, RED, top=False)
    ellipse_fill(s, cx, by - z - 1, 12, 5, RED)
    for (a, b, r) in ((-6, -1, 1.6), (3, -3, 1.4), (6, 1, 1.2), (-1, 1, 1.0)):
        ellipse_fill(s, cx + a, by - z - 1 + b, r + .6, r * .7 + .5, WHITE, light=False)
    return s.finish(), cx, by


def beanbag():
    s = Spr(); cx, by = CX, BY
    pal = [hx('#B89A72'), hx('#D6BC94'), hx('#EADBBE'), hx('#FFF6E4')]
    s.sh_ellipse(cx + 5, by + 3, 15, 5)
    blob(s, cx, by - 6, 15, 10, pal)
    for x in range(cx - 7, cx + 8): s.set(x, by - 12 + round(((x - cx) / 7) ** 2 * 2), pal[0])   # 눌린 자리 선
    for x in range(cx - 11, cx + 12, 3): s.set(x, by - 1, pal[0])                                 # 박음질
    return s.finish(), cx, by


def shell_cushion():
    s = Spr(); cx, by = CX, BY
    s.sh_ellipse(cx + 5, by + 3, 14, 5)
    blob(s, cx, by - 4, 14, 8, PINK)
    for i in (-2, 0, 2):                                                       # 부채꼴 골 3줄
        a = math.radians(-90 + i * 24)
        for t in range(3, 12):
            s.set(round(cx + math.cos(a) * t), round(by + 3 + math.sin(a) * t * .62), PINK[0])
    blob(s, cx, by + 2, 4, 2, PINK)
    return s.finish(), cx, by


# ---------------------------------------------------------------- 숲 장식

def pot(s, cx, by, rx=8, h=11, pal=TERRA):
    s.sh_ellipse(cx + 5, by + 2, rx + 2, 4)
    cylinder(s, cx, by, rx - 1, 3, h, pal, top=False)
    cylinder(s, cx, by - h + 2, rx, 3, 3, pal, top=False)                  # 화분 테
    ellipse_fill(s, cx, by - h - 1, rx - 1, 2, [hx('#4A3226'), hx('#5E4030'), hx('#6E4C38'), hx('#7E5A44')], light=False)


def monstera():
    s = Spr(); cx, by = CX, BY
    pot(s, cx, by, 9, 12)
    base = by - 14
    for y in range(base - 14, base + 1): s.set(cx, y, LEAF[1])
    for (ang, ln, wd, dx, dy) in ((-150, 17, 7, -1, -10), (-30, 17, 7, 1, -10), (-115, 20, 8, 0, -14), (-65, 20, 8, 0, -14),
                                  (-170, 14, 6, -2, -3), (-10, 14, 6, 2, -3), (-90, 18, 8, 0, -18)):
        leaf(s, cx + dx, base + dy, ang, ln, wd, LEAF, split=True)
        a = math.radians(ang); ux, uy = math.cos(a), math.sin(a); nx, ny = -uy, ux
        for t in (ln * .35, ln * .55, ln * .75):                                 # 갈라진 틈 (가장자리 → 잎맥 쪽)
            half = wd * math.sin(math.pi * t / ln)
            for side in (-1, 1):
                for w10 in range(int(half * 4), int(half * 10) + 1):
                    w = w10 / 10 * side
                    x, y = cx + dx + ux * (t + w * .3 * side) + nx * w, base + dy + uy * (t + w * .3 * side) + ny * w
                    if self_alpha(s, round(x), round(y)): s.set(round(x), round(y), LEAF[0])
    return s.finish(), cx, by


def bookshelf():
    s = Spr(); cx, by = CX, BY
    x0, x1, yb, yf, h = cx - 19, cx + 19, by - 8, by + 2, 40
    s.sh_rect(x0 + 6, by - 4, x1 + 7, by + 6)
    box(s, x0, x1, yb, yf, h, 0, WALNUT)
    fy0 = yf - h + 2
    rnd = random.Random(4)
    for k in range(3):                                                       # 칸 3단
        sy0, sy1 = fy0 + 2 + k * 13, fy0 + 11 + k * 13
        for y in range(sy0, sy1 + 1):
            for x in range(x0 + 3, x1 - 2): s.set(x, y, hx('#3E2A20'))
        x = x0 + 4
        while x < x1 - 4:
            w = rnd.choice((2, 3, 3, 4)); bh = rnd.randrange(6, 10); c = rnd.choice(BOOKS)
            if rnd.random() < 0.12 and x < x1 - 9:                         # 기울어진 책
                for i in range(6): s.set(x + i, sy1 - i, c); s.set(x + i, sy1 - i - 1, mix(c, (255, 255, 255), .3))
                x += 7; continue
            for y in range(sy1 - bh + 1, sy1 + 1):
                for i in range(w): s.set(x + i, y, mix(c, (255, 255, 255), .25) if i == 0 else (mix(c, INK, .25) if i == w - 1 else c))
            s.set(x + w // 2, sy1 - bh + 3, hx('#F4D98A'))
            x += w
        for x in range(x0 + 2, x1 - 1): s.set(x, sy1 + 1, WALNUT[3]); s.set(x, sy1 + 2, WALNUT[1])
    return s.finish(), cx, by


def wildflower():
    """나무 화단 상자 + 들꽃."""
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 12, by - 2, cx + 20, by + 5)
    box(s, cx - 16, cx + 16, by - 6, by + 3, 10, 0, OAK, grain=True)
    rnd = random.Random(2)
    for x in range(cx - 15, cx + 16):
        if rnd.random() < .55:
            h = rnd.randrange(4, 12)
            for y in range(by - 13 - h, by - 13): s.set(x, y, LEAF[2] if rnd.random() < .6 else LEAF[1])
    for _ in range(16):
        x = cx + rnd.randrange(-14, 15); y = by - 18 - rnd.randrange(0, 9); c = rnd.choice(op.FLOWERS)
        s.set(x, y, c); s.set(x + 1, y, c); s.set(x, y + 1, mix(c, INK, .2)); s.set(x + 1, y - 1, mix(c, (255, 255, 255), .5))
    return s.finish(), cx, by


def fireplace():
    s = Spr(); cx, by = CX, BY
    x0, x1, yb, yf, h = cx - 21, cx + 21, by - 8, by + 1, 33
    s.sh_rect(x0 + 6, by - 3, x1 + 7, by + 5)
    box(s, x0, x1, yb, yf, h, 0, BRICK)
    fy0, fy1 = yf - h + 1, yf
    for y in range(fy0 + 6, fy1):                                            # 벽돌 줄눈
        r = (y - fy0) // 4
        for x in range(x0 + 1, x1 - 1):
            if (y - fy0) % 4 == 0 or (x - x0 + (r % 2) * 4) % 8 == 0: s.set(x, y, BRICK[0])
    box(s, x0 - 2, x1 + 2, yb - 1, yf + 1, h + 3, h - 1, STONEW)            # 선반(돌)
    ax0, ax1, ay = cx - 11, cx + 11, fy1 - 18                                # 아치 입구
    for y in range(ay, fy1 + 1):
        for x in range(ax0, ax1 + 1):
            u = (x - cx) / 11
            if y < ay + 8 and (y - ay - 8) ** 2 / 64 + u * u > 1: continue
            s.set(x, y, hx('#2A1C18'))
    for x in range(ax0 - 1, ax1 + 2): s.set(x, fy1, STONEW[1])
    for (a, w) in ((-5, 4), (1, 5)):                                        # 장작 + 불
        for x in range(cx + a, cx + a + w * 2): s.set(x, fy1 - 2, WALNUT[2]); s.set(x, fy1 - 1, WALNUT[0])
    for (fx, fh, pal) in ((cx - 4, 11, FLAME), (cx + 1, 14, FLAME), (cx + 5, 9, FLAME)):
        for y in range(fy1 - 2 - fh, fy1 - 2):
            t = (fy1 - 2 - y) / fh
            w = max(0, round(3 * (1 - t) + .5))
            for x in range(fx - w, fx + w + 1):
                s.set(x, y, pal[min(3, int(t * 3.5) + (1 if abs(x - fx) < w else 0))])
    for (x, c) in ((x0 + 4, BRASS[2]), (x0 + 10, hx('#E6D6BA'))):           # 선반 위 소품: 촛대·액자
        for y in range(yb - h - 7, yb - h): s.set(x, y, c); s.set(x + 1, y, mix(c, INK, .3))
    ball(s, x1 - 7, yb - h - 5, 4, LEAF[1:])
    return s.finish(), cx, by


def log_deco():
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 14, by - 1, cx + 22, by + 5)
    rows = [(-12, 0), (0, 0), (12, 0), (-6, -9), (6, -9), (0, -18)]
    for (dx, dy) in rows:
        x, y = cx + dx, by - 4 + dy
        for xx in range(x - 5, x + 6):
            for yy in range(y - 4, y + 5):
                if (xx - x) ** 2 / 30 + (yy - y) ** 2 / 25 <= 1:
                    r = math.hypot((xx - x) / 5, (yy - y) / 4.6)
                    c = hx('#E8C894') if r < .45 else (hx('#D2A86E') if r < .8 else WALNUT[1])
                    if abs(r - .6) < .1: c = hx('#C08D58')
                    s.set(xx, yy, c)
    return s.finish(), cx, by


def fruit_basket():
    s = Spr(); cx, by = CX, BY
    s.sh_ellipse(cx + 5, by + 2, 15, 5)
    cylinder(s, cx, by, 14, 5, 8, [hx('#8A5E33'), hx('#B5834C'), hx('#D2A36A'), hx('#E8C38E')], top=False)
    for y in range(by - 8, by + 4):                                        # 짠 무늬
        for x in range(cx - 13, cx + 14):
            if (x + y * 2) % 4 == 0 and self_alpha(s, x, y): s.set(x, y, hx('#8A5E33'))
    for (dx, dy, r, pal) in ((-7, -10, 4, RED), (0, -12, 4, [hx('#C8721E'), hx('#E8922E'), hx('#F6B35A'), hx('#FCD58E')]),
                             (7, -10, 4, RED), (-3, -15, 3.5, [hx('#5E3A6E'), hx('#7E558E'), hx('#9E76AE'), hx('#C2A0CE')]),
                             (4, -15, 3.5, [hx('#7E9A3A'), hx('#A0BE52'), hx('#C2D872'), hx('#DEEC9E')])):
        ball(s, cx + dx, by + dy, r, pal)
    for y in range(by - 18, by - 8): s.set(cx - 14 + (by - y) // 5, y, hx('#8A5E33'))   # 손잡이
    return s.finish(), cx, by


def self_alpha(s, x, y):
    return 0 <= x < s.cv.w and 0 <= y < s.cv.h and s.cv.p[x, y][3] > 0


# ---------------------------------------------------------------- 바다 장식

def seaweed_tank():
    s = Spr(); cx, by = CX, BY
    x0, x1 = cx - 20, cx + 20
    s.sh_rect(x0 + 6, by - 3, x1 + 7, by + 6)
    box(s, x0, x1, by - 7, by + 2, 10, 0, WALNUT)                            # 받침장
    gy0, gy1 = by - 7 - 34, by + 2 - 10                                       # 유리 (뒤 윗선 ~ 앞 아랫선)
    for y in range(gy0, gy1 + 1):
        for x in range(x0 + 1, x1):
            u = (y - gy0) / (gy1 - gy0)
            c = WATER[3] if u < .12 else (WATER[2] if u < .45 else WATER[1])
            if u > .8 and bayer(x, y) < (u - .8) * 4: c = WATER[0]
            if (x - x0) - (y - gy0) in (3, 4, 5) and u < .7: c = mix(c, (255, 255, 255), .45)   # 반사
            s.set(x, y, c)
    for x in range(x0 + 1, x1):                                              # 모래
        for y in range(gy1 - 3, gy1 + 1): s.set(x, y, hx('#E6D2A0') if bayer(x, y) > .3 else hx('#CDB27E'))
    for (sx, h, ph) in ((x0 + 6, 18, 0), (x0 + 11, 24, 1), (x1 - 9, 20, 2), (x1 - 14, 13, 3)):
        for t in range(h):
            x = sx + round(1.6 * math.sin((t + ph * 3) / 3)); y = gy1 - 3 - t
            s.set(x, y, LEAF[3] if t % 3 else LEAF[2]); s.set(x + 1, y, LEAF[1])
    for (fx, fy, c) in ((cx - 2, gy0 + 14, hx('#F08A3A')), (cx + 8, gy0 + 22, hx('#F4D25A'))):
        for i in range(5): s.set(fx + i, fy, c); s.set(fx + i, fy + 1, mix(c, INK, .2))
        s.set(fx + 5, fy - 1, c); s.set(fx + 5, fy + 2, c); s.set(fx + 1, fy, INK)
    for (bx, byy) in ((cx + 1, gy0 + 8), (cx + 2, gy0 + 4), (cx + 12, gy0 + 12)): s.set(bx, byy, WHITE[3])
    for x in range(x0, x1 + 1): s.set(x, gy0 - 1, NAVY[2]); s.set(x, gy0 - 2, NAVY[3])   # 뚜껑
    for y in range(gy0 - 2, gy1 + 1): s.set(x0, y, NAVY[2]); s.set(x1, y, NAVY[1])
    return s.finish(), cx, by


def sailboat_model():
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 10, by - 2, cx + 18, by + 4)
    box(s, cx - 14, cx + 14, by - 5, by + 2, 6, 0, WALNUT)                   # 받침대
    hy = by - 12
    for x in range(cx - 14, cx + 15):                                        # 배 몸통
        d = abs(x - cx) / 14
        for y in range(hy, hy + 6 - int(d * d * 4)):
            s.set(x, y, NAVY[1] if y > hy + 1 else WHITE[2])
    for x in range(cx - 13, cx + 14): s.set(x, hy + 2, RED[2])
    for y in range(hy - 30, hy): s.set(cx, y, WALNUT[1])                      # 돛대
    for y in range(hy - 28, hy - 2):                                          # 돛 둘
        t = (y - (hy - 28)) / 26
        for x in range(cx + 2, cx + 2 + int(t * 13)): s.set(x, y, WHITE[3] if x < cx + 6 else WHITE[2])
        for x in range(cx - 1 - int(t * 9), cx - 1): s.set(x, y, WHITE[2] if x < cx - 3 else WHITE[1])
    for x in range(cx, cx + 5): s.set(x, hy - 31, RED[2])
    return s.finish(), cx, by


def lifebuoy_deco():
    """구명 튜브 + 감긴 밧줄."""
    s = Spr(); cx, by = CX, BY
    s.sh_ellipse(cx + 6, by + 2, 15, 5)
    for i in range(3):                                                        # 밧줄 감은 것
        ellipse_fill(s, cx + 6, by - 2 - i * 2, 9 - i, 4 - i * .5, [hx('#A88A5E'), hx('#C6A876'), hx('#DEC49A'), hx('#F0DCB8')])
        for k in range(0, 360, 12):
            a = math.radians(k); s.set(round(cx + 6 + math.cos(a) * (8 - i)), round(by - 2 - i * 2 + math.sin(a) * (3.5 - i * .5)), hx('#8E7048'))
    rx, ry, ccx, ccy = 11, 11, cx - 5, by - 13                               # 세워 기댄 튜브
    for y in range(ccy - ry - 1, ccy + ry + 2):
        for x in range(ccx - rx - 1, ccx + rx + 2):
            r = math.hypot(x - ccx, y - ccy)
            if 5.5 <= r <= rx:
                ang = math.degrees(math.atan2(y - ccy, x - ccx)) % 360
                c = RED[2] if int(ang // 45) % 2 == 0 else WHITE[2]
                if r > rx - 1.5 or (x - ccx) + (y - ccy) > 6: c = mix(c, INK, .2)
                elif (x - ccx) + (y - ccy) < -8: c = mix(c, (255, 255, 255), .35)
                s.set(x, y, c)
    return s.finish(), cx, by


def shell_lamp():
    s = Spr(); cx, by = CX, BY
    s.sh_ellipse(cx + 6, by + 2, 9, 4)
    ellipse_fill(s, cx, by, 8, 3, BRASS)
    for y in range(by - 32, by): s.set(cx, y, BRASS[2]); s.set(cx + 1, y, BRASS[0])
    sy = by - 34                                                              # 조개 갓
    for i in range(-4, 5):
        a = math.radians(-90 + i * 19)
        for t in range(0, 14):
            x, y = cx + math.cos(a) * t, sy + 2 + math.sin(a) * t * .8
            c = PINK[2] if i % 2 == 0 else PINK[3]
            if i > 1: c = PINK[1] if i % 2 == 0 else PINK[2]
            s.set(round(x), round(y), c); s.set(round(x) + 1, round(y), c)
    for x in range(cx - 7, cx + 8): s.set(x, sy + 2, hx('#FFE9A8')); s.set(x, sy + 3, hx('#FFD86A'))   # 빛 나오는 아랫단
    return s.finish(), cx, by


def conch_music_box():
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 9, by - 1, cx + 17, by + 4)
    box(s, cx - 13, cx + 13, by - 6, by + 2, 11, 0, TEAL)
    for x in range(cx - 12, cx + 12, 3): s.set(x, by - 4, BRASS[3])         # 금 테
    s.set(cx + 13, by - 4, BRASS[2]); s.set(cx + 14, by - 5, BRASS[2]); s.set(cx + 15, by - 6, BRASS[3])   # 태엽
    ball(s, cx - 1, by - 21, 8, PINK, ry=5)                                   # 소라
    for t in range(12):
        a = t * .7; r = 6 - t * .45
        s.set(round(cx - 1 + math.cos(a) * r), round(by - 21 + math.sin(a) * r * .6), PINK[0])
    for y in range(by - 26, by - 21): s.set(cx + 7 + (by - 21 - y) // 2, y, PINK[3])
    return s.finish(), cx, by


# ---------------------------------------------------------------- 레트로 장식

def magazine_rack():
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 10, by - 1, cx + 18, by + 5)
    cols = [RED[2], hx('#4E7FA8'), hx('#F4D25A'), hx('#5A9456')]
    for i, c in enumerate(cols):                                              # 꽂힌 잡지 (비스듬히)
        x0 = cx - 12 + i * 6
        for y in range(by - 24 + i, by - 6):
            for x in range(x0 + (by - 6 - y) // 6, x0 + 9 + (by - 6 - y) // 6):
                cc = c if (y - (by - 24 + i)) > 2 else WHITE[3]
                if x == x0 + 8 + (by - 6 - y) // 6: cc = mix(c, INK, .3)
                s.set(x, y, cc)
        for x in range(x0 + 2, x0 + 6): s.set(x + 2, by - 16 + i, WHITE[3])
    box(s, cx - 14, cx + 14, by - 4, by + 3, 9, 0, BRASS)                     # 앞 철망 바구니
    for x in range(cx - 13, cx + 13, 3):
        for y in range(by - 5, by + 3): s.set(x, y, BRASS[0])
    return s.finish(), cx, by


def rose_vase():
    """키 큰 화분 받침 + 장미 꽃병."""
    s = Spr(); cx, by = CX, BY
    s.sh_ellipse(cx + 6, by + 2, 9, 4)
    for x in (cx - 6, cx + 5):
        for y in range(by - 20, by + 2): s.set(x, y, WALNUT[2]); s.set(x + 1, y, WALNUT[0])
    for y in range(by - 21, by + 3): s.set(cx - 1, y + 2, WALNUT[1]) if y % 1 == 0 else None
    cylinder(s, cx, by - 20, 9, 3, 2, WALNUT, top=False)
    ellipse_fill(s, cx, by - 22, 9, 3, WALNUT)
    cylinder(s, cx, by - 23, 4, 2, 9, [hx('#7A8FB0'), hx('#9DB2CF'), hx('#C2D3E6'), hx('#E4EEF7')], top=False)
    for (dx, dy) in ((-6, -38), (0, -42), (6, -38), (-3, -34), (4, -33), (0, -36)):
        ball(s, cx + dx, by + dy, 3.2, RED)
        s.set(cx + dx, by + dy, RED[0])
    for (dx, dy) in ((-8, -32), (8, -31), (-2, -30)):
        leaf(s, cx, by - 30, math.degrees(math.atan2(dy + 30, dx)) if dx else -90, 6, 2.5, LEAF)
    return s.finish(), cx, by


def gramophone():
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 9, by - 1, cx + 19, by + 5)
    box(s, cx - 14, cx + 14, by - 6, by + 2, 12, 0, WALNUT)                   # 작은 장
    for x in (cx - 4, cx + 4): s.set(x, by - 6, BRASS[3])                       # 손잡이
    box(s, cx - 10, cx + 10, by - 10, by - 1, 19, 13, OAK)                     # 축음기 몸통
    ellipse_fill(s, cx - 2, by - 25, 7, 3, [hx('#1E1A1A'), hx('#2E2828'), hx('#463E3C'), hx('#6A605C')])   # 판
    nx, ny = cx + 3, by - 24                                                  # 나팔: 목 → 오른쪽 위로 벌어지는 원뿔
    for y in range(ny - 8, ny + 1): s.set(nx, y, BRASS[1]); s.set(nx + 1, y, BRASS[0])
    bx, byy = cx + 12, by - 40
    for t100 in range(0, 101, 2):
        t = t100 / 100
        x = nx + (bx - nx) * t; y = (ny - 8) + (byy - (ny - 8)) * t
        r = 1 + 8 * t ** 1.8
        for yy in range(int(y - r), int(y + r) + 1):
            for xx in range(int(x - r * .55), int(x + r * .55) + 1):
                u, v = (xx - x) / max(r * .55, .5), (yy - y) / max(r, .5)
                if u * u + v * v > 1: continue
                c = BRASS[3] if u + v < -.6 else (BRASS[1] if u + v > .5 else BRASS[2])
                s.set(xx, yy, c)
    ellipse_fill(s, bx + 1, byy, 4, 8, [hx('#5A3E1A'), hx('#6E4E22'), hx('#7A5626'), BRASS[0]], light=False)   # 벌어진 입
    return s.finish(), cx, by


def cookie_stand():
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 11, by - 1, cx + 19, by + 5)
    box(s, cx - 15, cx + 15, by - 7, by + 2, 15, 0, CREAM)                     # 진열대
    for x in range(cx - 14, cx + 15):
        if ((x - cx) // 4) % 2 == 0: s.set(x, by + 2 - 15 + 2, PINK[2]); s.set(x, by + 2 - 15 + 3, PINK[2])   # 줄무늬 띠
    ellipse_fill(s, cx, by - 19, 11, 4, WHITE)                                 # 접시
    for (dx, dy) in ((-6, -21), (0, -22), (6, -21), (-3, -24), (3, -24), (0, -27)):
        ellipse_fill(s, cx + dx, by + dy, 3, 2, [hx('#9A6A3A'), hx('#C48C50'), hx('#DDAA6A'), hx('#EEC890')])
        s.set(cx + dx, by + dy, hx('#4A2E1E'))
    for y in range(by - 36, by - 18):                                          # 유리 덮개 (반투명 + 테두리 + 빛 한 줄)
        for x in range(cx - 12, cx + 13):
            u, v = (x - cx) / 12.5, (y - (by - 19)) / 17
            d = u * u + v * v
            if d > 1 or v > 0: continue
            if d > .8: s.set(x, y, (210, 232, 238, 230))
            elif (x - cx) == -6 and v < -.3: s.set(x, y, (255, 255, 255, 200))
            elif s.cv.p[x, y][3] == 0: s.set(x, y, (225, 242, 248, 70))
    s.set(cx, by - 37, BRASS[2]); s.set(cx, by - 38, BRASS[3])
    return s.finish(), cx, by


def neon_sign():
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 6, by - 1, cx + 14, by + 4)
    ellipse_fill(s, cx, by, 7, 3, NAVY)
    for y in range(by - 20, by): s.set(cx - 1, y, NAVY[2]); s.set(cx, y, NAVY[1]); s.set(cx + 1, y, NAVY[0])
    x0, x1, y0, y1 = cx - 18, cx + 18, by - 46, by - 19
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            s.set(x, y, NAVY[0] if not (x == x0 or y == y0) else NAVY[1])
    pink, cyan = hx('#FF7AC8'), hx('#7AF0FF')
    for (x, y) in [(cx - 10 + i, y0 + 8) for i in range(11)] + [(cx - 10, y0 + 8 + i) for i in range(10)] + \
                  [(cx, y0 + 8 + i) for i in range(10)] + [(cx - 10 + i, y0 + 17) for i in range(11)]:   # 컵
        s.set(x, y, pink)
    for (x, y) in [(cx + 1 + i, y0 + 11) for i in range(4)] + [(cx + 4, y0 + 12 + i) for i in range(3)] + [(cx + 1 + i, y0 + 15) for i in range(4)]:
        s.set(x, y, pink)
    for k in range(3):                                                         # 김
        for i in range(4): s.set(cx - 8 + k * 4 + (i % 2), y0 + 3 + i, cyan)
    for x in range(cx + 8, cx + 15):                                           # 별
        s.set(x, y0 + 20, cyan)
    for y in range(y0 + 17, y0 + 24): s.set(cx + 11, y, cyan)
    return s.finish(), cx, by


def retro_clock():
    """괘종시계 (키 큰 나무 시계)."""
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 5, by - 2, cx + 15, by + 5)
    box(s, cx - 10, cx + 10, by - 5, by + 2, 44, 0, WALNUT, grain=False)
    fy = by + 2 - 44
    for y in range(fy - 4, fy + 1):                                             # 지붕 장식
        for x in range(cx - 11 + (fy - y), cx + 12 - (fy - y)): s.set(x, y, WALNUT[2] if y < fy - 2 else WALNUT[1])
    ccx, ccy = cx, fy + 10
    for y in range(ccy - 7, ccy + 8):
        for x in range(cx - 7, cx + 8):
            r = math.hypot(x - ccx, y - ccy)
            if r <= 7: s.set(x, y, BRASS[2] if r > 6 else CREAM[3])
    for i in range(12):
        a = math.radians(i * 30); s.set(round(ccx + math.cos(a) * 5), round(ccy + math.sin(a) * 5), INK)
    for t in range(4): s.set(ccx, ccy - t, INK)
    for t in range(3): s.set(ccx + t, ccy, INK)
    for y in range(ccy + 10, by - 6):                                           # 추 창
        for x in range(cx - 5, cx + 6): s.set(x, y, hx('#3A2A20'))
    for y in range(ccy + 10, by - 12): s.set(cx, y, BRASS[1])
    ellipse_fill(s, cx, by - 11, 3, 3, BRASS)
    return s.finish(), cx, by


def candle_shelf():
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 12, by - 2, cx + 20, by + 5)
    box(s, cx - 16, cx + 16, by - 7, by + 2, 14, 0, WALNUT)
    for x in range(cx - 14, cx + 15): s.set(x, by - 4, WALNUT[0])
    for (dx, h, w) in ((-11, 10, 2), (-6, 14, 2), (-1, 8, 3), (5, 12, 2), (10, 7, 3)):
        x = cx + dx; top = by - 6 - 14 - h
        for y in range(top, by - 6 - 13):
            for i in range(w + 1): s.set(x + i, y, CREAM[3] if i == 0 else CREAM[2] if i < w else CREAM[1])
        s.set(x + w // 2, top - 1, INK)
        s.set(x + w // 2, top - 2, FLAME[2]); s.set(x + w // 2, top - 3, FLAME[3]); s.set(x + w // 2 + (1 if w > 2 else 0), top - 2, FLAME[1])
    return s.finish(), cx, by


def dartboard():
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 6, by - 1, cx + 14, by + 4)
    for (x, dy) in ((cx - 8, 0), (cx + 7, 0), (cx, -3)):                       # 삼각 다리
        for y in range(by - 22, by + 1 + dy):
            xx = x + (by - y) // 8 * (1 if x < cx else -1 if x > cx else 0); s.set(xx, y, WALNUT[2]); s.set(xx + 1, y, WALNUT[0])
    ccx, ccy = cx, by - 32
    for y in range(ccy - 12, ccy + 13):
        for x in range(cx - 12, cx + 13):
            r = math.hypot(x - ccx, y - ccy)
            if r > 12: continue
            ang = int((math.degrees(math.atan2(y - ccy, x - ccx)) + 9) // 18)
            if r > 10.5: c = WALNUT[1] if (x - ccx) + (y - ccy) > -4 else WALNUT[2]
            elif r > 8: c = RED[2] if ang % 2 else hx('#4E8A4E')
            elif r > 4.5: c = hx('#F2E6C8') if ang % 2 else hx('#2E2828')
            elif r > 2: c = RED[2] if ang % 2 else hx('#4E8A4E')
            else: c = RED[1]
            s.set(x, y, c)
    for (dx, dy) in ((3, -4), (-5, 2)):
        for i in range(4): s.set(ccx + dx + i, ccy + dy - i, hx('#F4D25A') if i > 1 else GREY[3])
    return s.finish(), cx, by


def curtain():
    """접이식 칸막이 (초록 천 세 폭)."""
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 16, by - 2, cx + 26, by + 4)
    panels = [(cx - 21, cx - 8, 0), (cx - 7, cx + 6, 3), (cx + 7, cx + 20, 0)]
    for (x0, x1, off) in panels:
        for y in range(by - 44 - off, by - off + 1):
            for x in range(x0, x1 + 1):
                c = hx('#6E9A64')
                if x <= x0 + 1: c = WALNUT[2]
                elif x >= x1 - 1: c = WALNUT[0]
                elif y < by - 42 - off: c = WALNUT[2]
                elif (x - x0) % 4 == 0: c = hx('#5A8452')
                elif (x - x0) % 4 == 1: c = hx('#86B07A')
                if x0 + 2 < x < x1 - 2 and (by - 30 - off < y < by - 26 - off): c = mix(c, CREAM[2], .5)   # 띠
                s.set(x, y, c)
    return s.finish(), cx, by


def sound_panel():
    """나무 스피커 장 (천 그릴)."""
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 12, by - 2, cx + 20, by + 5)
    box(s, cx - 15, cx + 15, by - 6, by + 2, 30, 0, OAK)
    fy0 = by + 2 - 30 + 3
    for y in range(fy0, by - 2):
        for x in range(cx - 12, cx + 12):
            s.set(x, y, hx('#5E5A52') if (x + y) % 2 else hx('#6E6A60'))
    for (yy, r) in ((fy0 + 8, 6), (by - 9, 4)):
        for y in range(yy - r, yy + r + 1):
            for x in range(cx - r, cx + r + 1):
                d = math.hypot(x - cx, y - yy)
                if d <= r: s.set(x, y, hx('#3E3A34') if d > r - 1.5 else (hx('#4E4A42') if d > 2 else BRASS[2]))
    return s.finish(), cx, by


def simple_shelf():
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 12, by - 2, cx + 21, by + 5)
    for x in (cx - 17, cx + 15):
        for y in range(by - 28, by + 3): s.set(x, y, OAK[1]); s.set(x + 1, y, OAK[0])
    for k, yy in enumerate((by - 26, by - 13, by)):
        box(s, cx - 17, cx + 16, yy - 6, yy + 2, 2, 0, OAK)
    for (dx, c, h) in ((-12, WHITE, 6), (-6, TERRA, 7), (4, hx('#B9D6DC'), 8), (10, WHITE, 5)):      # 위 칸: 컵·병
        x = cx + dx
        for y in range(by - 28 - h, by - 28):
            for i in range(4): s.set(x + i, y, (c[2] if i == 0 else c[1]) if isinstance(c, list) else c)
    for (dx, c) in ((-10, hx('#E6B85A')), (-2, hx('#C86A4A')), (7, hx('#8AB06A'))):              # 아래 칸: 병조림
        x = cx + dx
        for y in range(by - 22, by - 15):
            for i in range(5): s.set(x + i, y, mix(c, (255, 255, 255), .4) if i == 0 else c)
        for i in range(5): s.set(x + i, by - 23, CREAM[1])
    return s.finish(), cx, by


def menu_board():
    """A자 칠판 입간판."""
    s = Spr(); cx, by = CX, BY
    s.sh_rect(cx - 10, by - 1, cx + 18, by + 4)
    for y in range(by - 32, by + 2):
        t = (y - (by - 32)) / 34
        x0, x1 = cx - 9 - int(t * 4), cx + 9 + int(t * 4)
        for x in range(x0, x1 + 1):
            c = hx('#2E3C34')
            if x <= x0 + 1 or x >= x1 - 1 or y < by - 30 or y > by - 2: c = OAK[2] if x <= x0 + 1 or y < by - 30 else OAK[0]
            s.set(x, y, c)
    for (yy, w) in ((by - 26, 12), (by - 21, 9), (by - 16, 11), (by - 11, 8)):
        for i in range(w): s.set(cx - 7 + i, yy, CREAM[3] if i % 4 != 3 else hx('#2E3C34'))
    s.set(cx + 6, by - 21, PINK[2]); s.set(cx + 6, by - 11, hx('#F4D25A'))
    return s.finish(), cx, by


# ---------------------------------------------------------------- 바닥에 까는 것 (flat)

def check_rug():
    s = Spr(); cx, by = CX, BY
    x0, x1, y0, y1 = cx - 22, cx + 22, by - 10, by + 9
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            chk = ((x - x0) // 6 + (y - y0) // 4) % 2
            c = RED[2] if chk else CREAM[2]
            if x in (x0, x1) or y in (y0, y1): c = RED[1]
            s.set(x, y, c)
    for y in range(y0 + 1, y1, 2): s.set(x0 - 1, y, CREAM[1]); s.set(x1 + 1, y, CREAM[1])   # 술
    return s.finish(outline=False), cx, by


def white_rug():
    """둥근 털 러그: 단단한 외곽선 + 안쪽 테두리 한 줄 + 양끝 술 (검토 1회차: 디더링 가장자리가 솜뭉치처럼 번졌음)."""
    s = Spr(); cx, by = CX, BY
    for y in range(by - 8, by + 8):
        for x in range(cx - 22, cx + 23):
            u, v = (x - cx) / 22, (y - by) / 7.5
            d = u * u + v * v
            if d > 1: continue
            c = CREAM[2]
            if d > .86: c = CREAM[1]
            elif .55 < d < .66 and (x // 2) % 2 == 0: c = TERRA[2]
            elif u + v < -.5 and (x + y) % 3 == 0: c = WHITE[3]
            s.set(x, y, c)
    for x in (cx - 23, cx + 23):
        for y in range(by - 2, by + 3, 2): s.set(x, y, CREAM[1])
    _outline(s.cv.im)
    return s.finish(outline=False), cx, by


def skylight():
    """천창: 천장 창으로 들어온 햇빛 네모가 바닥에 — 밝은 노랑 2단 + 창살 십자 1px (검토 1회차: 갈색 네모로만 보였음)."""
    s = Spr(); cx, by = CX, BY
    for y in range(by - 10, by + 10):
        for x in range(cx - 19, cx + 20):
            edge = x in (cx - 19, cx + 19) or y in (by - 10, by + 9)
            c = (255, 240, 190, 150) if edge else (255, 232, 150, 120)
            if x == cx or y == by: c = (214, 170, 100, 90)
            elif (x - cx) - (y - by) in (-6, -5) or (x - cx) - (y - by) in (8,): c = (255, 250, 220, 170)
            s.set(x, y, c)
    return s.finish(outline=False), cx, by


# ---------------------------------------------------------------- 테이블 소품 (테이블 칸 가운데 기준, 윗면 위에)

def _on_table(draw):
    s = Spr(); cx, by = CX, BY
    ty = by - 2 - TABLE_TOP + 3                                                  # 윗면 앞쪽 (검토 2회차: 가운데면 손님 얼굴을 가렸음)
    s.sh_ellipse(cx + 3, ty + 2, 5, 2)
    draw(s, cx, ty)
    return s.finish(), cx, by


def flower_vase():
    """테이블 소품은 1x에서도 알아보게 한 단계 크게 (검토 1회차: 점 몇 개로만 보였음)."""
    def d(s, cx, ty):
        cylinder(s, cx, ty, 4, 2, 9, [hx('#5E7FA8'), hx('#86A6CC'), hx('#B4CCE4'), hx('#E4EEF7')], top=False)
        for (a, b) in ((-4, -12), (4, -12), (0, -15), (-2, -9), (3, -9)):
            for t in range(4): s.set(cx + round(a * t / 4), ty - 8 + round((b + 8) * t / 4), LEAF[2])
        for (dx, dy, c) in ((-4, -13, op.FLOWERS[0]), (4, -13, op.FLOWERS[1]), (0, -16, op.FLOWERS[4]), (-1, -11, op.FLOWERS[3])):
            ball(s, cx + dx, ty + dy, 2.4, [mix(c, INK, .3), c, mix(c, (255, 255, 255), .45)])
    return _on_table(d)


def candle():
    def d(s, cx, ty):
        ellipse_fill(s, cx, ty, 5, 2, BRASS)
        for y in range(ty - 12, ty - 1):
            for x in range(cx - 2, cx + 3): s.set(x, y, CREAM[3] if x == cx - 2 else (CREAM[1] if x == cx + 2 else CREAM[2]))
        for (x, y) in ((cx - 1, ty - 10), (cx - 1, ty - 9)): s.set(x, y, WHITE[3])
        s.set(cx, ty - 13, INK)
        for (y, w, c) in ((ty - 14, 1, FLAME[1]), (ty - 15, 1, FLAME[2]), (ty - 16, 0, FLAME[3]), (ty - 17, 0, FLAME[3])):
            for x in range(cx - w, cx + w + 1): s.set(x, y, c)
    return _on_table(d)


def cake_stand():
    def d(s, cx, ty):
        for y in range(ty - 5, ty): s.set(cx, y, WHITE[2]); s.set(cx + 1, y, WHITE[1])
        ellipse_fill(s, cx, ty, 4, 1.5, WHITE)
        ellipse_fill(s, cx, ty - 5, 9, 3, WHITE)
        cylinder(s, cx, ty - 6, 6, 2.5, 6, [hx('#C88A6A'), hx('#E8B48E'), hx('#F6D2B4'), hx('#FFF0E2')], top=False)
        for x in range(cx - 6, cx + 7): s.set(x, ty - 9, PINK[2])                 # 크림 띠
        ellipse_fill(s, cx, ty - 12, 6, 2.5, PINK)
        ball(s, cx - 1, ty - 15, 2.2, RED)
        s.set(cx, ty - 18, LEAF[2])
    return _on_table(d)


def mini_cactus():
    def d(s, cx, ty):
        cylinder(s, cx, ty, 4, 2, 5, TERRA, top=False)
        for y in range(ty - 16, ty - 4):
            for x in range(cx - 3, cx + 4):
                if y == ty - 16 and abs(x - cx) > 1: continue
                s.set(x, y, LEAF[3] if x == cx - 3 else (LEAF[1] if x >= cx + 2 else LEAF[2]))
        for y in range(ty - 12, ty - 7): s.set(cx - 5, y, LEAF[2]); s.set(cx - 4, y, LEAF[2])
        for y in range(ty - 10, ty - 6): s.set(cx + 5, y, LEAF[1]); s.set(cx + 4, y, LEAF[2])
        for y in range(ty - 15, ty - 5, 3): s.set(cx, y, LEAF[4])
        s.set(cx, ty - 17, PINK[2]); s.set(cx + 1, ty - 17, PINK[3]); s.set(cx - 1, ty - 17, PINK[2])
    return _on_table(d)


def book_stack():
    def d(s, cx, ty):
        for k, (c, w) in enumerate(((hx('#4E7FA8'), 9), (RED[2], 8), (hx('#5A9456'), 9), (hx('#DCB054'), 7))):
            yy = ty - 1 - k * 4; off = (k % 2) * 2 - 1
            for x in range(cx - w + off, cx + w + off):
                s.set(x, yy - 3, mix(c, (255, 255, 255), .3)); s.set(x, yy - 2, c); s.set(x, yy - 1, c)
                s.set(x, yy, CREAM[2] if x < cx + w + off - 2 else mix(c, INK, .3))
    return _on_table(d)


def shell_dish():
    def d(s, cx, ty):
        ellipse_fill(s, cx, ty - 1, 9, 3.5, WHITE)
        ellipse_fill(s, cx, ty - 1, 7, 2.5, [hx('#9DB2CF'), hx('#C2D3E6'), hx('#E4EEF7'), hx('#FFFFFF')], light=False)
        blob(s, cx - 3, ty - 3, 3, 2.4, PINK); blob(s, cx + 3, ty - 2, 2.6, 2, [hx('#B88A5A'), hx('#E2C08A'), hx('#F4DEB0'), hx('#FFF4DC')])
        for i in (-1, 1): s.set(cx - 3 + i, ty - 4, PINK[0])
    return _on_table(d)

# ---------------------------------------------------------------- 벽 장식 (뒷벽 정면, 기준점 = 그 벽 칸 아래 가운데 = 바닥선)
# 정면에서 본 그림: 위·왼쪽 테 밝게, 아래·오른쪽 테 어둡게, 벽에 오른쪽 아래로 2·3px 그림자(예전과 같은 자리·크기).

WCX, WBY = 32, 124


def _wall_finish(s):
    obj = s.cv.im; _outline(obj)
    im = Image.new('RGBA', obj.size, (0, 0, 0, 0))
    a = obj.split()[3].point(lambda v: 255 if v > 100 else 0)
    im.paste(Image.new('RGBA', obj.size, SHADOW_IN), (2, 3), a)
    im.alpha_composite(obj)
    return im, WCX, WBY


def frame(s, x0, y0, x1, y1, pal=OAK, t=3):
    """액자·창 테: 위·왼쪽 밝게, 아래·오른쪽 어둡게."""
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if x0 + t <= x <= x1 - t and y0 + t <= y <= y1 - t: continue
            c = pal[2]
            if y < y0 + t and x < x1 - t + 1: c = pal[3]
            elif x < x0 + t: c = pal[2]
            if y > y1 - t or x > x1 - t: c = pal[0] if (y > y1 - t and x > x0 + t - 1) or x > x1 - t else pal[1]
            s.set(x, y, c)


def w_small_window():
    s = Spr(64, 128); cx, by = WCX, WBY
    x0, x1, y0, y1 = cx - 20, cx + 20, by - 100, by - 18
    for y in range(y0, y1 + 1):                                                 # 바깥: 하늘 → 숲
        for x in range(x0, x1 + 1):
            u = (y - y0) / (y1 - y0)
            c = mix(hx('#BFE3F2'), hx('#E6F4F6'), u * 1.6) if u < .62 else (op.LEAF[2] if bayer(x, y) > .4 else op.LEAF[1])
            if .55 < u < .66 and math.sin(x * .7) * 3 + 60 < u * 100: c = op.LEAF[3]
            s.set(x, y, c)
    for (bx, byy) in ((x0 + 9, y0 + 18), (x1 - 12, y0 + 30)):                  # 구름
        for i in range(8): s.set(bx + i, byy, WHITE[3]); s.set(bx + 1 + i // 2, byy - 1, WHITE[3])
    for y in range(y0, y1 + 1): s.set(x0 + (y - y0) // 3 + 4, y, (255, 255, 255)) if (y - y0) % 9 < 3 and y < y0 + 50 else None   # 유리 반사
    frame(s, x0 - 3, y0 - 3, x1 + 3, y1 + 3, OAK, 3)
    for y in range(y0, y1 + 1): s.set(cx, y, OAK[2]); s.set(cx + 1, y, OAK[0])     # 창살 십자
    for x in range(x0, x1 + 1): s.set(x, (y0 + y1) // 2, OAK[2]); s.set(x, (y0 + y1) // 2 + 1, OAK[0])
    for (cx0, d) in ((x0 - 3, 1), (x1 + 3, -1)):                                 # 커튼 (양옆 묶음)
        for y in range(y0 - 4, y1 - 6):
            wdt = 5 if y < y0 + 40 else 3 + int(2 * abs(math.sin((y - y0) / 9)))
            for i in range(wdt):
                x = cx0 - d * 1 + d * i if d > 0 else cx0 - i
                c = hx('#E8D2A8') if i == 0 else (hx('#D6B88A') if i % 2 else hx('#E8CEA0'))
                s.set(x if d > 0 else cx0 - i, y, c)
    for x in range(x0 - 6, x1 + 7): s.set(x, y1 + 4, OAK[3]); s.set(x, y1 + 5, OAK[1]); s.set(x, y1 + 6, OAK[0])   # 창턱
    ball(s, cx + 12, y1, 4, op.LEAF[1:]); cylinder(s, cx + 12, y1 + 3, 3, 1, 3, TERRA, top=False)
    return _wall_finish(s)


def w_frame(kind):
    s = Spr(64, 128); cx, by = WCX, WBY
    x0, x1, y0, y1 = cx - 18, cx + 18, by - 92, by - 42
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            u = (y - y0) / (y1 - y0)
            if kind == 'hill':
                h1 = .55 + .12 * math.sin((x - x0) / 7); h2 = .72 + .08 * math.sin((x - x0) / 5 + 2)
                c = hx('#CFE6EE') if u < h1 else (hx('#9CC27C') if u < h2 else hx('#6E9E5C'))
                if u < .3 and (x - x1 + 10) ** 2 + (y - y0 - 9) ** 2 < 16: c = hx('#F6D27A')
            else:
                c = hx('#F2D7B0') if u < .3 else (hx('#F4C59A') if u < .45 else (WATER[2] if u < .7 else WATER[1]))
                if .45 < u < .7 and (x + y) % 6 == 0: c = WATER[3]
                if .3 < u < .45 and abs(x - cx - 6) < 5 - (u - .3) * 30: c = hx('#F6A262')
                if .62 < u < .7 and x0 + 5 < x < x0 + 14: c = WHITE[3] if u < .66 else NAVY[1]
            s.set(x, y, c)
    frame(s, x0 - 4, y0 - 4, x1 + 4, y1 + 4, BRASS if kind == 'sea' else WALNUT, 4)
    return _wall_finish(s)


def w_menu_board():
    s = Spr(64, 128); cx, by = WCX, WBY
    x0, x1, y0, y1 = cx - 21, cx + 21, by - 100, by - 40
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): s.set(x, y, hx('#2E3C34') if bayer(x, y) > .1 else hx('#38463E'))
    frame(s, x0 - 3, y0 - 3, x1 + 3, y1 + 3, OAK, 3)
    for k, (w, dot) in enumerate(((22, PINK[2]), (16, hx('#F4D25A')), (20, hx('#9ED6E0')), (14, PINK[2]), (18, hx('#F4D25A')))):
        yy = y0 + 14 + k * 8
        for i in range(w): s.set(x0 + 4 + i, yy, CREAM[3] if (i % 5) != 4 else hx('#2E3C34'))
        s.set(x1 - 8, yy, dot); s.set(x1 - 7, yy, dot); s.set(x1 - 5, yy, CREAM[3])
    for i in range(14): s.set(cx - 7 + i, y0 + 6, CREAM[3])                         # 제목 줄
    for y in range(y0 - 12, y0 - 3):                                            # 걸이 끈
        s.set(cx - 10 + (y - y0 + 12), y, WALNUT[1]); s.set(cx + 10 - (y - y0 + 12), y, WALNUT[1])
    s.set(cx, y0 - 13, BRASS[3])
    return _wall_finish(s)


def w_round(kind):
    s = Spr(64, 128); cx, by = WCX, WBY
    ccx, ccy, R = cx, by - 72, 16
    for y in range(ccy - R - 1, ccy + R + 2):
        for x in range(ccx - R - 1, ccx + R + 2):
            r = math.hypot(x - ccx, y - ccy)
            if r > R: continue
            k = -((x - ccx) * .6 + (y - ccy) * .8) / R
            if r > R - 4:
                pal = BRASS if kind == 'porthole' else WALNUT
                c = pal[3] if k > .4 else (pal[0] if k < -.4 else pal[2])
                if kind == 'porthole' and int(math.degrees(math.atan2(y - ccy, x - ccx)) + 360) % 60 < 6 and R - 3 < r < R - 1: c = GREY[3]
            elif kind == 'porthole':
                c = WATER[2] if y < ccy + 2 else WATER[1]
                if y < ccy - 4: c = hx('#CFE9F2')
                if abs((x - ccx) - (y - ccy) + 6) < 2 and r < R - 6: c = WHITE[3]
            else:
                c = CREAM[3] if bayer(x, y) > .15 else CREAM[2]
            s.set(x, y, c)
    if kind == 'clock':
        for i in range(12):
            a = math.radians(i * 30); s.set(round(ccx + math.cos(a) * 9), round(ccy + math.sin(a) * 9), INK if i % 3 else RED[1])
        for t in range(7): s.set(ccx, ccy - t, INK)
        for t in range(5): s.set(ccx + t, ccy + t // 2, INK)
        s.set(ccx, ccy, RED[1])
    return _wall_finish(s)


def w_mug_shelf():
    s = Spr(64, 128); cx, by = WCX, WBY
    sy = by - 34
    for x in (cx - 16, cx + 14):                                               # 받침 (삼각 까치발)
        for i in range(7):
            for j in range(7 - i): s.set(x + j - (0 if x < cx else 0), sy + 1 + i, WALNUT[1] if j else WALNUT[2])
    for y in range(sy - 3, sy + 1):
        for x in range(cx - 22, cx + 22):
            s.set(x, y, OAK[3] if y == sy - 3 else (OAK[2] if y < sy else OAK[0]))
    cols = [WHITE, PINK, TEAL, hx('#F4D25A')]
    for k, x in enumerate((cx - 18, cx - 8, cx + 2, cx + 12)):
        pal = cols[k]
        pal = pal if isinstance(pal, list) else [mix(pal, INK, .3), pal, mix(pal, (255, 255, 255), .3), mix(pal, (255, 255, 255), .6)]
        for y in range(sy - 12, sy - 3):
            for i in range(7): s.set(x + i, y, pal[3] if i == 0 else (pal[0] if i == 6 else pal[2] if i < 3 else pal[1]))
        for i in range(7): s.set(x + i, sy - 12, pal[3])
        for y in range(sy - 10, sy - 5): s.set(x + 8, y, pal[1])
        s.set(x + 7, sy - 10, pal[1]); s.set(x + 7, sy - 6, pal[1])
    return _wall_finish(s)


def w_plant_shelf():
    s = Spr(64, 128); cx, by = WCX, WBY
    sy = by - 58
    for y in range(sy - 3, sy + 1):
        for x in range(cx - 18, cx + 18): s.set(x, y, OAK[3] if y == sy - 3 else (OAK[2] if y < sy else OAK[0]))
    for x in (cx - 15, cx + 13):
        for i in range(5): s.set(x + i // 2, sy + 1 + i, WALNUT[1])
    for (px_, n) in ((cx - 9, 22), (cx + 8, 30)):                               # 늘어진 덩굴
        cylinder(s, px_, sy - 4, 5, 2, 7, TERRA, top=False)
        ball(s, px_, sy - 12, 6, op.LEAF[1:], ry=4)
        for t in range(n):
            x = px_ + 4 + round(2 * math.sin(t / 4)); y = sy - 2 + t
            s.set(x, y, op.LEAF[1])
            if t % 3 == 0: s.set(x - 1, y, op.LEAF[3]); s.set(x + 1, y, op.LEAF[2])
    return _wall_finish(s)


def w_retro_poster():
    s = Spr(64, 128); cx, by = WCX, WBY
    x0, x1, y0, y1 = cx - 15, cx + 15, by - 106, by - 34
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            u = (y - y0) / (y1 - y0)
            c = RED[2] if u < .5 else hx('#F2E2C0')
            if u < .5:                                                            # 해 + 햇살
                ang = math.degrees(math.atan2(y - (y0 + 34), x - cx))
                if int(ang + 360) % 30 < 12: c = hx('#E87A58')
                if math.hypot(x - cx, y - (y0 + 34)) < 9: c = hx('#F6C85A')
            if .5 <= u < .56: c = NAVY[1]
            s.set(x, y, c)
    for y in range(y0 + 46, y0 + 60):                                            # 커피잔
        for x in range(cx - 7, cx + 6): s.set(x, y, WHITE[3] if x < cx + 4 else WHITE[1])
    for y in range(y0 + 48, y0 + 55): s.set(cx + 7, y, WHITE[1])
    for x in range(cx - 7, cx + 6): s.set(x, y0 + 46, hx('#6E4428'))
    for i in range(16): s.set(cx - 8 + i, y1 - 6, NAVY[1]); s.set(cx - 8 + i, y1 - 4, NAVY[1]) if i % 3 else None
    for (x, y) in ((x0, y0), (x1, y0)): s.set(x + (1 if x == x0 else -1), y + 1, GREY[2])   # 압정
    return _wall_finish(s)


def w_wall_lamp():
    s = Spr(64, 128); cx, by = WCX, WBY
    for y in range(by - 66, by - 52):                                            # 벽 받침판
        for x in range(cx - 3, cx + 3): s.set(x, y, BRASS[2] if x < cx + 1 else BRASS[0])
    for i in range(8): s.set(cx + i, by - 60 - i // 2, BRASS[1])                 # 팔
    lx, ly = cx + 8, by - 78
    for y in range(ly, ly + 12):                                                  # 갓 (사다리꼴)
        t = (y - ly) / 11
        hw = 4 + int(t * 6)
        for x in range(lx - hw, lx + hw + 1):
            c = hx('#F6E2B0') if x < lx else hx('#E8C888')
            if x == lx - hw: c = hx('#FFF2CE')
            s.set(x, y, c)
    for x in range(lx - 9, lx + 10): s.set(x, ly + 12, hx('#FFD86A'))
    for y in range(ly + 4, ly - 1, -1): s.set(lx, y - 4, BRASS[1])
    return _wall_finish(s)


WALL_DRAW = {
    'small_window': w_small_window, 'frame_hill': lambda: w_frame('hill'), 'frame_sea': lambda: w_frame('sea'),
    'menu_board': w_menu_board, 'wall_clock': lambda: w_round('clock'), 'porthole': lambda: w_round('porthole'),
    'mug_shelf': w_mug_shelf, 'plant_shelf': w_plant_shelf, 'retro_poster': w_retro_poster, 'wall_lamp': w_wall_lamp,
}


DRAW = {
    'table': table, 'table_wide': table_wide,
    'basic_chair_px': lambda: chair('px'), 'basic_chair_py': lambda: chair('py'),
    'basic_chair_mx': lambda: chair('mx'), 'basic_chair_my': lambda: chair('my'),
    'basic_chair': lambda: chair('py'),
    'wood_stool': wood_stool, 'mushroom_stool': mushroom_stool, 'beanbag': beanbag, 'shell_cushion': shell_cushion,
    'monstera': monstera, 'bookshelf': bookshelf, 'wildflower': wildflower, 'fireplace': fireplace, 'log_deco': log_deco,
    'fruit_basket': fruit_basket,
    'seaweed_tank': seaweed_tank, 'sailboat_model': sailboat_model, 'lifebuoy_deco': lifebuoy_deco, 'shell_lamp': shell_lamp,
    'conch_music_box': conch_music_box,
    'magazine_rack': magazine_rack, 'rose_vase': rose_vase, 'gramophone': gramophone, 'cookie_stand': cookie_stand,
    'neon_sign': neon_sign, 'retro_clock': retro_clock, 'check_rug': check_rug,
    'candle_shelf': candle_shelf, 'dartboard': dartboard, 'curtain': curtain, 'sound_panel': sound_panel,
    'simple_shelf': simple_shelf, 'menu_board': menu_board, 'white_rug': white_rug, 'skylight': skylight,
    'flower_vase': flower_vase, 'candle': candle, 'cake_stand': cake_stand, 'mini_cactus': mini_cactus,
    'book_stack': book_stack, 'shell_dish': shell_dish,
}


def sprite(fid):
    return DRAW[fid]()


if __name__ == '__main__':
    import sys
    from PIL import ImageDraw, ImageFont
    out = sys.argv[1] if len(sys.argv) > 1 else 'interior_sheet.png'
    font = ImageFont.truetype('/usr/share/fonts/truetype/nanum/NanumGothic.ttf', 11)
    ids = list(DRAW); k = 2; cols = 8; cw, ch = 230, 200
    c = Image.new('RGBA', (cols * cw, ((len(ids) + cols - 1) // cols) * ch), (205, 168, 120, 255)); d = ImageDraw.Draw(c)
    guest = Image.open('Assets/Resources/Sprites/Guests/cat_a.png').convert('RGBA')
    for n, i in enumerate(ids):
        im, px, py = sprite(i); bb = im.getbbox(); im = im.crop(bb); px -= bb[0]; py -= bb[1]
        x = (n % cols) * cw; y = (n // cols) * ch
        ox, oy = x + 70, y + ch - 30
        if i.startswith('basic_chair_py') or i in ('wood_stool',):
            pass
        c.alpha_composite(im.resize((im.width * k, im.height * k), Image.NEAREST), (int(ox - px * k), int(oy - py * k)))
        d.text((x + 4, y + ch - 15), i, font=font, fill=(60, 40, 30))
    c.save(out)


# ================================================================ 방 바닥·벽 (2026-11-06, 사용자 "방 바닥 벽 그림 다시 그려줘")
# 예전: 6px 복셀 무늬를 칸마다 똑같이 찍어 바닥이 격자로 반복되고(검토자 둘 다 지적), 벽은 단색 + 띠.
# 이제: 판자는 길이가 들쭉날쭉(줄마다 이음 엇갈림)·판마다 색 조금씩·결·옹이, 타일은 장마다 색 차이·모서리 빛·가끔 이 빠짐,
# 벽은 벽지 무늬 + 위 몰딩 + 아래 판벽(세로 판 + 위 난간대 + 걸레받이). 바닥은 가구보다 대비를 낮게(가구가 앞으로 나오게).

ROOM_STYLES = {
    # wall: 벽지 [어둡게, 기본, 밝게], pattern, trim: 몰딩·난간 나무, wains: 판벽 [어둡게, 기본, 밝게, 빛], floor: 종류, fl: 바닥 색 [틈, 어둡게, 기본, 밝게]
    'basic':  dict(wall=[hx('#E9D3B2'), hx('#F6E3C6'), hx('#FCF1DE')], pattern='dots', trim=WALNUT,
                   wains=[hx('#9C6A3E'), hx('#C08D58'), hx('#D4A672'), hx('#E6C08E')], floor='plank',
                   fl=[hx('#B08A60'), hx('#D6B486'), hx('#E0C092'), hx('#EACDA2')]),   # 기본: 밝은 꿀색 (갈색 손님·의자와 떨어지게, 검토 2회차)
    'forest': dict(wall=[hx('#C9D6B4'), hx('#DDE7CA'), hx('#EEF3E2')], pattern='sprig', trim=WALNUT,
                   wains=[hx('#5C4630'), hx('#7E6244'), hx('#967656'), hx('#AE8E6C')], floor='plank',
                   fl=[hx('#8E7356'), hx('#AE9372'), hx('#BCA27E'), hx('#C9B08C')]),   # 숲: 채도 낮춘 회갈색 (기본과 구분)
    'ocean':  dict(wall=[hx('#C4E0EA'), hx('#DCEFF5'), hx('#EEF8FB')], pattern='wave', trim=[hx('#3E7890'), hx('#4E8FA8'), hx('#78B0C6'), hx('#A8D2E0')],
                   wains=[hx('#C9CFD0'), hx('#E8ECEA'), hx('#F6F7F3'), hx('#FFFFFF')], floor='tile',
                   fl=[hx('#CDB78A'), hx('#E6D3AA'), hx('#EEDDB8'), hx('#F6E8C8')]),
    'retro':  dict(wall=[hx('#E8C2AE'), hx('#F2D7C5'), hx('#FAE8DC')], pattern='stripe', trim=[hx('#4E2420'), hx('#6B2E2A'), hx('#8E443C'), hx('#B0625A')],
                   wains=[hx('#6E2C28'), hx('#8E3B36'), hx('#A8504A'), hx('#C46C64')], floor='checker',
                   fl=[hx('#C9B0AC'), hx('#D9C3BF'), hx('#F1E8DA'), hx('#FBF5EA')]),
}


def _rnd2(a, b, seed=0):
    """칸·줄마다 늘 같은 난수 (방 크기가 바뀌어도 같은 자리는 같은 무늬)."""
    return random.Random(f'{seed}:{a}:{b}:dangol')


def draw_wall(im, x0, x1, wall_h, style, bulb_cols=None):
    """뒷벽 (x0..x1, y 0..wall_h-1): 벽지 무늬 + 위 몰딩 + 아래 판벽."""
    st = ROOM_STYLES[style]; p = im.load(); wc, tr, wn = st['wall'], st['trim'], st['wains']
    WAINS = 22
    for y in range(0, wall_h):
        for x in range(x0, x1 + 1):
            c = wc[1]
            pat = st['pattern']
            gx, gy = x // 24, y // 24; jr = _rnd2(gx, gy, 9); jx, jy = jr.randrange(4, 20), jr.randrange(4, 20); on = jr.random() < .5
            if pat == 'dots' and on and (x % 24, y % 24) in ((jx, jy), (jx + 1, jy)): c = wc[0]
            elif pat == 'stripe':
                k = x % 16
                if k in (0, 1, 2): c = wc[2]
                elif k == 8: c = wc[0]
            elif pat == 'wave' and (y + round(1.5 * math.sin(x / 4))) % 14 == 0: c = wc[2] if (x // 4) % 3 else wc[0]
            elif pat == 'sprig':
                sx, sy = (x + (y // 28) * 14) % 28, y % 28                                       # 사선 격자 28px, 잎 묶음 3×4 (검토 2회차: '>'가 글자 같았음)
                leaf_px = {(13, 11): 0, (14, 11): 1, (12, 12): 0, (13, 12): 0, (14, 12): 1, (13, 13): 0, (13, 14): 2}
                if (sx, sy) in leaf_px and _rnd2(x // 28, y // 28, 5).random() < .7:
                    c = [hx('#6E8E5E'), hx('#9DB886'), hx('#7E6A50')][leaf_px[(sx, sy)]]
            if y < 14 and op.bayer(x, y) < (14 - y) / 14: c = mix(c, wc[0], .7)          # 천장 밑 그늘 띠
            if (x - x0) > (x1 - x0) * 2 / 3 and op.bayer(x, y) < ((x - x0) / (x1 - x0) - 2 / 3) * 1.2: c = mix(c, wc[0], .5)   # 오른쪽 1/3 어둡게 (빛은 왼쪽 위)
            if wall_h - 22 - 3 <= y < wall_h - 22 and op.bayer(x, y) < .6: c = mix(c, wc[0], .8)   # 판벽 위 그림자 줄
            p[x, y] = c + (255,)
    for y in range(0, 7):                                                               # 위 몰딩 (계단 2단)
        for x in range(x0, x1 + 1):
            c = tr[1] if y < 3 else (tr[3] if y == 3 else (tr[2] if y < 6 else tr[0]))
            p[x, y] = c + (255,)
    wy = wall_h - WAINS                                                                 # 판벽
    for y in range(wy, wall_h):
        for x in range(x0, x1 + 1):
            k = (x - x0) % 8
            c = wn[1]
            if k == 0: c = wn[0]
            elif k == 1: c = wn[3]
            elif k == 7 and op.bayer(x, y) < .5: c = wn[0]
            if y < wy + 4: c = tr[2] if y == wy else (tr[3] if y == wy + 1 else tr[1] if y == wy + 2 else tr[0])   # 난간대
            if y >= wall_h - 4: c = tr[1] if y < wall_h - 1 else tr[0]                                          # 걸레받이
            if y == wall_h - 4: c = tr[2]
            p[x, y] = c + (255,)
    for y in range(wy + 4, wy + 7):                                                      # 난간대 밑 그늘
        for x in range(x0, x1 + 1):
            if op.bayer(x, y) < (wy + 7 - y) / 4: p[x, y] = mix(p[x, y][:3], wn[0], .5) + (255,)


def draw_floor(im, x0, y0, w, h, style):
    """바닥 (x0, y0)부터 w×h. 판자는 가로로 6px씩, 길이 들쭉날쭉. 타일은 24px 정사각(위에서 보면 24×12 → 칸 하나에 2×2)."""
    st = ROOM_STYLES[style]; p = im.load(); fl = st['fl']
    if st['floor'] == 'plank':
        BH = 8                                                                          # 판 높이 (검토 2회차: 6px은 촘촘해 시끄러웠음)
        for row in range(0, h // BH + 1):
            rr = _rnd2(row, 0, 1); x = -rr.randrange(8, 41) - rr.choice((0, 30))
            while x < w:
                ln = rr.choice((36, 48, 54, 72, 72, 90)) + rr.randrange(-4, 5); tone = rr.choice((2, 2, 2, 2, 1, 3)); knot = rr.random() < .07
                kx = x + rr.randrange(6, max(7, ln - 6)); grain_ph = rr.randrange(0, 9)
                for xx in range(max(0, x), min(w, x + ln)):
                    for j in range(BH):
                        yy = row * BH + j
                        if yy >= h: continue
                        c = fl[tone] if tone == 2 else mix(fl[tone], fl[2], .5)          # 판끼리 명도 차는 반 단계
                        if j == BH - 1: c = mix(fl[0], fl[1], .6)                              # 판 사이 틈 (한 단계만 어둡게)
                        elif j == 0: c = mix(fl[tone], fl[3], .5)                              # 판 윗가장자리 빛
                        elif j == 4 and (xx + grain_ph) % 13 < 4: c = mix(c, fl[1], .4)         # 결 (성기게)
                        if xx == x + ln - 1 and j < BH - 1: c = mix(fl[0], fl[1], .6)             # 이음
                        if xx == x and j < BH - 1: c = mix(fl[tone], fl[3], .3)
                        if knot and abs(xx - kx) <= 1 and j in (2, 3): c = fl[0] if xx == kx else mix(fl[tone], fl[0], .5)
                        p[x0 + xx, y0 + yy] = c + (255,)
                x += ln
    elif st['floor'] == 'tile':
        TW, TH = 24, 12
        for ty in range(0, h // TH + 1):
            for tx in range(0, w // TW + 1):
                rr = _rnd2(tx, ty, 2); tone = rr.choice((1, 2, 2, 3)); chip = rr.random() < .12
                for j in range(TH):
                    for i in range(TW):
                        xx, yy = tx * TW + i, ty * TH + j
                        if xx >= w or yy >= h: continue
                        c = fl[tone]
                        if i == TW - 1 or j == TH - 1: c = mix(fl[tone], fl[0], .5)             # 줄눈 (바닥색보다 한 단계만)
                        elif i == 0 or j == 0: c = mix(fl[tone], (255, 255, 255), .25)          # 모서리 빛
                        elif (i + j * 2) % 11 == 0 and op.bayer(xx, yy) > .6: c = mix(fl[tone], fl[0], .25)
                        p[x0 + xx, y0 + yy] = c + (255,)
    else:                                                                                    # 체커: 화면에서 정사각(24×24), 대비 낮게, 칸 위 1px 빛
        T = 24
        for yy in range(h):
            for xx in range(w):
                tx, ty = xx // T, yy // T; j = yy % T
                dark = (tx + ty) % 2 == 1
                c = fl[1] if dark else fl[2]
                if j == 0: c = mix(c, (255, 255, 255), .3)
                elif j == T - 1: c = mix(c, fl[0], .4)
                p[x0 + xx, y0 + yy] = c + (255,)
    # 가장자리 깊이: 좌우 12px를 한 단계 어둡게 디더링 (가구가 바닥 위에 떠 보이게)
    for yy in range(h):
        for k in range(12):
            if op.bayer(k, yy) < (12 - k) / 24:
                for xx in (k, w - 1 - k):
                    c = p[x0 + xx, y0 + yy][:3]; p[x0 + xx, y0 + yy] = mix(c, (90, 60, 40), .18) + (255,)

def draw_porch(im, x0, y0, iw, ph, mat_x, counter_w):
    """앞 데크: 세로 판자(못 자국) + 입구 발매트(테두리·무늬) + 왼쪽 카운터(윗면 빛·앞판·작은 계산대)."""
    p = im.load(); D = [hx('#9A6C42'), hx('#B8864F'), hx('#C99A62'), hx('#DDB27E')]
    for y in range(y0, y0 + ph):
        for x in range(0, iw):
            k = x % 12
            c = D[2] if (x // 12) % 3 else D[1]
            if k == 11: c = D[0]
            elif k == 0: c = D[3]
            if (y - y0) in (2, ph - 3) and k in (5, 6): c = D[0]                             # 못
            p[x, y] = c + (255,)
    for x in range(0, iw): p[x, y0] = mix(D[0], (60, 40, 30), .3) + (255,)                   # 문턱 그늘
    mx0, mx1, my0, my1 = mat_x + 4, mat_x + CW - 5, y0 + 3, y0 + ph - 4
    for y in range(my0, my1 + 1):
        for x in range(mx0, mx1 + 1):
            c = hx('#C25A4A')
            if x in (mx0, mx1) or y in (my0, my1): c = hx('#8E3B32')
            elif x in (mx0 + 2, mx1 - 2) or y in (my0 + 2, my1 - 2): c = hx('#E8C27A')
            elif (x - mx0 + y - my0) % 6 == 0: c = hx('#D8705C')
            p[x, y] = c + (255,)
    s = Spr(iw, ph + 40); cx0, cy0 = SIDE_PX + 2, 30                                          # 카운터 (Spr로 그려 외곽선)
    box(s, cx0, cx0 + counter_w - 8, cy0 - 4, cy0 + 6, 12, 0, OAK)
    for x in range(cx0 + 2, cx0 + counter_w - 10, 6):
        for y in range(cy0 - 4, cy0 + 6): s.set(x, y, OAK[0]) if y > cy0 - 3 else None
    box(s, cx0 + 6, cx0 + 20, cy0 - 12, cy0 - 6, 6, 0, NAVY)                                 # 계산대
    for x in range(cx0 + 8, cx0 + 19, 3): s.set(x, cy0 - 19, CREAM[3])
    cylinder(s, cx0 + 30, cy0 - 14, 3, 1.5, 5, WHITE, top=False)                             # 컵
    obj = s.cv.im; _outline(obj)
    im.alpha_composite(obj.crop((0, 0, iw, 30 + ph)), (0, y0 - 30))


SIDE_PX, CW = 6, 48
