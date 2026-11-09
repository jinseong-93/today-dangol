"""v6 영업 카운터 손그림 도트 (2026-11-09, 기획 v6 9장 '새로 필요한 것': 커피 머신 · 픽업대 · 주방).

왜: 1분 확인판에서 카운터가 16px UI 아이콘을 2.5배로 키운 것뿐이라 흐릿하고 다른 가구와 그림체가 달랐음.
사용자는 첫인상(예쁜가·허접한가)에 크게 반응하므로 영업의 중심인 카운터부터 가구와 같은 규칙으로 그림.

규칙은 interior_px와 같음: 빛은 왼쪽 위, 같은 계열 진한 외곽선, 그림자는 오른쪽 아래(실내 따뜻한 갈색).
카운터 칸은 뒷벽 줄(y=0). 한 칸 = 48px 폭, 칸끼리 이어 붙으면 긴 카운터 하나처럼 보이게 양끝을 맞춤(옆판은 맨 끝 칸에만).
기준점 = 그림 아래 가운데 = 칸 가운데 (CafeRoomView.CounterSprite가 그렇게 놓음). 앞면 바닥이 칸 가운데에 옴.

그림: counter_machine(에스프레소 머신) · counter_pickup(종 + 나무 쟁반, 음식은 화면이 올림) · counter_kitchen(작은 오븐, 창에 불빛) · counter_plain(빈 판)
       + _l/_r: 왼쪽·오른쪽 끝 옆판이 붙은 판.
사용: python3 tools/design/counter_px.py [미리보기.png]   → Assets/Resources/Sprites/Counter/*.png
"""
import os, sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import interior_px as ip
from interior_px import Spr, box, top_face, front_face, ellipse_fill, cylinder, hx, mix, bayer, INK
from interior_px import OAK, WALNUT, HONEY, CREAM, BRASS, GREY, WHITE, RED, FLAME, BRICK, TERRA, LEAF

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = os.path.join(ROOT, 'Assets/Resources/Sprites/Counter')

CW = 48
TOP_H = 22          # 카운터 윗면 높이 (테이블 16보다 높게 — 서서 일하는 높이, 손님 48px 가슴께)
DEPTH = 12          # 윗면 앞뒤 깊이 (칸 24의 반: 뒷벽에 붙음)
MINT = [hx('#8A4A2E'), hx('#B8683E'), hx('#D88A56'), hx('#F0B27C')]      # 머신 몸통: 구리 (검토 2회차: 민트가 따뜻한 방과 부딪쳐 냉장고처럼 보였음)
COFFEE = [hx('#3A2418'), hx('#5A3826'), hx('#7A5038'), hx('#9A6C4C')]


SIDE = 4            # 오른쪽 끝 칸의 옆면 폭 (3/4 시점에서 보이는 오른쪽 면, 어둡게)


def counter(s, cx, by, left_end=False, right_end=False, plank=(0, 10, 21, 29, 40)):
    """칸 하나만큼의 카운터: 오크 앞판(폭이 들쭉날쭉한 판자 · 왼쪽 빛줄 · 결) + 꿀색 윗판 + 걸레받이.
    이어 붙는 쪽은 칸 밖까지 2px 더 그렸다가 나중에 잘라 냄(_trim) → 이음 자리에 외곽선이 안 생겨 긴 카운터 하나로 보임 (검토 1회차)."""
    x0, x1 = cx - CW // 2, cx + CW // 2 - 1
    gx0 = x0 if left_end else x0 - 3
    gx1 = x1 if right_end else x1 + 3
    yb, yf = by - DEPTH, by
    s.sh_rect(gx0 + 3, by + 1, gx1 + (SIDE + 4 if right_end else 3), by + 4)
    top = yf - TOP_H
    for xx in range(gx0, gx1 + 1):                   # 앞판 바탕 (아래 2줄만 들쭉날쭉 어둡게)
        for y in range(top + 3, yf - 1):
            c = OAK[1]
            if y >= yf - 4 and bayer(xx, y) < (0.35 if y == yf - 4 else 0.7): c = OAK[0]
            s.set(xx, y, c)
    return _front_planks(s, gx0, gx1, top, yf, yb, left_end, right_end, x0, x1, plank)


def _front_planks(s, gx0, gx1, top, yf, yb, left_end, right_end, x0, x1, plank):
    """판자 이음은 칸 종류마다 달리 줌 (검토 2회차: 같은 판자가 20개 넘게 되풀이돼 기계로 찍은 듯)."""
    for px_ in plank:
        xx = x0 + px_
        if not (gx0 <= xx <= gx1): continue
        for y in range(top + 4, yf - 1):
            s.set(xx, y, OAK[0])
            if xx + 1 <= gx1: s.set(xx + 1, y, OAK[2] if bayer(xx + 1, y) > 0.25 else OAK[1])   # 왼쪽 빛줄
    rnd = [3, 7, 2, 9, 5, 8, 4, 6]
    for i, px_ in enumerate(plank):                   # 결: 판마다 짧은 선 두어 개
        for j in range(2):
            gx = x0 + px_ + 3 + (rnd[(i + j) % 8] % 5)
            gy = top + 6 + rnd[(i * 3 + j) % 8] + j * 6
            for d in range(rnd[(i + 2 * j) % 8] % 3 + 2):
                if gx0 <= gx < gx1 and gy + d < yf - 2: s.set(gx, gy + d, mix(OAK[1], OAK[0], 0.6))
    for xx in range(gx0, gx1 + 1):                   # 걸레받이
        s.set(xx, yf - 1, WALNUT[1]); s.set(xx, yf, WALNUT[0])
    # 윗판: 앞 가장자리 두께 2px
    top_face(s, gx0, yb - TOP_H, gx1, yf - TOP_H, HONEY, grain=True)
    for xx in range(gx0, gx1 + 1):
        s.set(xx, yf - TOP_H + 1, HONEY[1]); s.set(xx, yf - TOP_H + 2, HONEY[0]); s.set(xx, yf - TOP_H + 3, OAK[0])
    if left_end:
        for y in range(yb - TOP_H, yf + 1): s.set(x0, y, OAK[3] if y <= yf - TOP_H else OAK[2])
    if right_end:                                     # 오른쪽 옆면 (어둡게, 위는 윗판 색)
        for xx in range(x1 + 1, x1 + 1 + SIDE):
            k = xx - x1
            for y in range(yb - TOP_H + k, yf + 1 - (SIDE - k) // 2 * 0):
                s.set(xx, y, HONEY[1] if y <= yb - TOP_H + k + DEPTH - 1 and y < yf - TOP_H + 1 else OAK[0] if bayer(xx, y) < 0.7 else WALNUT[1])
    return yb - TOP_H, yf - TOP_H


def _trim(im, cx, left_end, right_end):
    """이어 붙는 쪽은 칸 경계 밖을 지움 (외곽선까지) → 이웃 칸 그림과 맞닿음."""
    x0, x1 = cx - CW // 2, cx + CW // 2 - 1
    p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            if (not left_end and x < x0) or (not right_end and x > x1): p[x, y] = (0, 0, 0, 0)
    return im


def machine(left=False, right=False):
    """에스프레소 머신 (검토 1회차: 하얀 물받이 + 회색 잔이 '조는 얼굴'로 보였음 → 어두운 물받이 격자, 잔은 작게 손잡이 달고 어두운 바탕 위).
    민트 몸통(옆으로 넓고 낮게) + 은색 윗판 3px(빛 한 줄 · 아래 그늘) + 잔 데우는 난간의 엎어 둔 잔 + 놋쇠 압력계 + 그룹헤드 둘 + 스팀 막대."""
    s = Spr(); cx, by = ip.CX, ip.BY
    tb, tf = counter(s, cx, by, left, right, plank=(2, 13, 20, 33, 41))
    mx0, mx1 = cx - 18, cx + 17
    base = tf - 1
    s.sh_rect(mx1 - 1, tb + 2, mx1 + 4, base)
    H = 18
    box(s, mx0, mx1, tb + 1, base - 1, H, 0, MINT)
    # 앞면 아래 절반: 어두운 추출 공간 (잔이 놓이는 곳)
    cav0, cav1 = base - 9, base - 2
    for y in range(cav0, cav1 + 1):
        for x in range(mx0 + 3, mx1 - 2):
            s.set(x, y, mix(MINT[0], INK, 0.55) if y > cav0 else MINT[0])
    for x in range(mx0 + 3, mx1 - 2):                                       # 물받이 격자
        s.set(x, cav1, GREY[1] if x % 2 else GREY[0]); s.set(x, cav1 - 1, GREY[0] if x % 2 else mix(MINT[0], INK, 0.55))
    # 은색 윗판 3px
    for x in range(mx0 - 1, mx1 + 2):
        s.set(x, tb - H - 2, GREY[3] if x < mx1 else GREY[2])
        s.set(x, tb - H - 1, GREY[2] if x < mx1 else GREY[1])
        s.set(x, tb - H, GREY[1] if x < mx1 else GREY[0])
    top_face(s, mx0 - 1, tb - H - 6, mx1 + 1, tb - H - 3, GREY)
    for ox in (-11, -4):                                                    # 엎어 둔 잔 둘
        for y in range(tb - H - 9, tb - H - 5):
            for x in range(cx + ox, cx + ox + 4): s.set(x, y, WHITE[3] if x == cx + ox else WHITE[2] if x < cx + ox + 3 else WHITE[1])
    # 압력계 (위쪽 가운데, 놋쇠 테두리 + 하얀 판 2×2)
    gx, gy = cx + 6, base - 14
    for (dx, dy) in ((-1, -2), (0, -2), (1, -2), (-2, -1), (2, -1), (-2, 0), (2, 0), (-1, 1), (0, 1), (1, 1)): s.set(gx + dx, gy + dy, BRASS[1])
    for (dx, dy) in ((-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0)): s.set(gx + dx, gy + dy, WHITE[3])
    s.set(gx, gy, RED[1])
    for y in range(base - 1 - H, base):                                     # 오른쪽 그늘 3px (디더)
        for x in range(mx1 - 3, mx1 + 1):
            if s.cv.p[x, y][3] and bayer(x, y) < (x - (mx1 - 4)) * 0.3: s.set(x, y, MINT[0])
    # 몸통 왼쪽 빛줄
    for y in range(base - 1 - H, cav0):
        if bayer(mx0 + 1, y) > 0.3: s.set(mx0 + 1, y, MINT[3])
    # 그룹헤드 둘: 은색 머리 + 호두색 손잡이(왼쪽 앞) + 아래 작은 잔(3px + 손잡이, 커피 한 줄)
    for hx_ in (cx - 8, cx + 4):
        for x in range(hx_ - 2, hx_ + 3): s.set(x, cav0, GREY[2] if x < hx_ + 2 else GREY[1]); s.set(x, cav0 + 1, GREY[0])
        for d in range(1, 5): s.set(hx_ - 2 - d, cav0 + 1 + (d > 2), WALNUT[2] if d < 3 else WALNUT[1])
        for y in range(cav1 - 4, cav1 - 1):
            for x in range(hx_ - 1, hx_ + 2): s.set(x, y, WHITE[3] if x == hx_ - 1 else WHITE[2])
        s.set(hx_ + 2, cav1 - 3, WHITE[1])
        s.set(hx_ - 1, cav1 - 4, COFFEE[2]); s.set(hx_, cav1 - 4, COFFEE[2]); s.set(hx_ + 1, cav1 - 4, COFFEE[1])
    # 스팀 막대 (오른쪽, 몸통 밖으로)
    for y in range(base - 12, base - 3): s.set(mx1 + 1, y, GREY[2] if y % 2 else GREY[1])
    s.set(mx1 + 1, base - 13, GREY[3]); s.set(mx1 + 1, base - 3, GREY[0])
    return _trim(s.finish(), cx, left, right), cx, by


def pickup(left=False, right=False):
    """픽업대: 나무 쟁반(음식은 화면이 그 위에 올림) + 오른쪽 놋쇠 종 + 작은 '픽업' 팻말 대신 체크 천."""
    s = Spr(); cx, by = ip.CX, ip.BY
    tb, tf = counter(s, cx, by, left, right, plank=(0, 8, 19, 31, 38))
    # 체크 천 깔개
    for y in range(tb + 2, tf - 1):
        for x in range(cx - 18, cx + 10):
            on = ((x // 3) + (y // 2)) % 2 == 0
            s.set(x, y, mix(CREAM[2], RED[2], 0.55) if on else CREAM[3])
    for x in range(cx - 18, cx + 10): s.set(x, tf - 1, mix(CREAM[1], RED[1], 0.5)); s.set(x, tf - 2, mix(s.cv.p[x, tf - 2][:3], RED[0], 0.25))
    for y in range(tb + 2, tf): s.set(cx + 9, y, mix(s.cv.p[cx + 9, y][:3], RED[0], 0.3))
    # 종 (검토 2회차: 치즈 조각처럼 보였음 → 둥근 돔 + 왼쪽 위 빛 + 어두운 받침 + 꼭지)
    bx, bby = cx + 16, tf - 2
    for x in range(bx - 4, bx + 5): s.set(x, bby, WALNUT[0]); s.set(x, bby - 1, WALNUT[1])
    for y in range(bby - 7, bby - 1):
        v = (y - (bby - 2)) / 5.0
        r = 4 * (1 - v * v) ** 0.5 if v > -1 else 0
        for x in range(int(bx - r), int(bx + r) + 1):
            u = (x - bx) / max(r, .5)
            s.set(x, y, BRASS[3] if (u < -0.3 and v < -0.3) else BRASS[2] if u < 0.35 else BRASS[1])
    s.set(bx, bby - 8, BRASS[0]); s.set(bx, bby - 9, BRASS[1])
    return _trim(s.finish(), cx, left, right), cx, by


def kitchen(left=False, right=False):
    """주방 자리: 작은 벽돌 오븐(둥근 문 창에 따뜻한 불빛) + 위에 식힘 망과 쿠키 셋."""
    s = Spr(); cx, by = ip.CX, ip.BY
    tb, tf = counter(s, cx, by, left, right, plank=(5, 16, 24, 37, 45))
    ox0, ox1, base = cx - 16, cx + 14, tf - 1
    s.sh_rect(ox1 - 2, tb + 2, ox1 + 3, base)
    box(s, ox0, ox1, tb + 1, base - 1, 22, 0, BRICK)
    for y in range(base - 22, base):                                     # 벽돌: 4×2 + 1px 줄눈, 줄마다 엇갈림, 왼쪽 위 밝게 (검토 1회차)
        row = (base - y) // 3
        for x in range(ox0 + 1, ox1):
            ry = (base - y) % 3
            if ry == 0: s.set(x, y, BRICK[0]); continue
            if (x - ox0 + (row % 2) * 3) % 6 == 0: s.set(x, y, BRICK[0]); continue
            s.set(x, y, BRICK[2] if ry == 2 and x < ox1 - 3 else BRICK[1])
    # 둥근 문: 어두운 테두리 + 안쪽 깊은 색 + 불꽃 세 갈래
    dcx, dcy = cx - 1, base - 9
    for y in range(dcy - 7, dcy + 6):
        for x in range(dcx - 9, dcx + 10):
            u, v = (x - dcx) / 9.5, (y - dcy) / 6.5
            d = u * u + v * v
            if d > 1: continue
            s.set(x, y, WALNUT[0] if d > 0.7 else hx('#4A1E14'))
    for (fx, fh) in ((-4, 5), (0, 7), (4, 4)):
        for k in range(fh):
            w = max(0, (fh - k) // 2)
            for x in range(dcx + fx - w, dcx + fx + w + 1):
                y = dcy + 4 - k
                s.set(x, y, FLAME[3] if k < fh // 3 and x == dcx + fx else FLAME[2] if k < fh * 2 // 3 else FLAME[1])
    for x in range(dcx - 4, dcx + 5): s.set(x, dcy + 7, BRASS[2])         # 손잡이
    # 굴뚝 대신 위 판 + 식힘 망 쿠키
    box(s, ox0 - 1, ox1 + 1, tb, tb + 4, 24, 22, WALNUT)
    for x in range(cx - 10, cx + 9):
        if x % 2 == 0: s.set(x, tb - 25, GREY[2])
    cookie = [hx('#9A6A3A'), hx('#C48C50'), hx('#DDAA6A'), hx('#EEC890')]
    for dx in (-7, 0, 7):
        ellipse_fill(s, cx + dx, tb - 26, 3, 1.6, cookie)
        s.set(cx + dx, tb - 26, hx('#4A2E1E'))
    return _trim(s.finish(), cx, left, right), cx, by


def plain(left=False, right=False):
    """빈 카운터 판: 원두 유리병 + 쌓인 접시 (이어 붙인 칸이 비어 보이지 않게, 카페 소품)."""
    s = Spr(); cx, by = ip.CX, ip.BY
    tb, tf = counter(s, cx, by, left, right, plank=(3, 11, 26, 34, 44))
    base = tf - 2
    # 원두 유리병: 유리 테두리 + 안쪽 원두 점 + 나무 뚜껑
    jx = cx - 8
    for y in range(base - 10, base + 1):
        for x in range(jx - 4, jx + 5):
            edge = x in (jx - 4, jx + 4) or y == base
            if edge: s.set(x, y, (196, 222, 226, 255) if x < jx + 4 else (150, 180, 186, 255))
            else: s.set(x, y, COFFEE[1] if (x * 3 + y * 5) % 4 else COFFEE[3])
    for x in range(jx - 3, jx + 4): s.set(x, base - 10, (220, 238, 240, 255))
    s.set(jx - 3, base - 8, (255, 255, 255, 220)); s.set(jx - 3, base - 7, (255, 255, 255, 220))
    for x in range(jx - 4, jx + 5): s.set(x, base - 11, WALNUT[2] if x < jx + 3 else WALNUT[1]); s.set(x, base - 12, WALNUT[3] if x < jx + 3 else WALNUT[2])
    # 접시 둘 (검토 2회차: 흰 띠 = 종이 같았음 → 위에서 본 타원, 밝은 테 + 아래 그늘 + 가운데 오목)
    for i, (dx, dy) in enumerate(((9, 0), (10, -3))):
        ellipse_fill(s, cx + dx, base - 1 + dy, 6, 2.6, [hx('#9FB4C4'), WHITE[1], WHITE[2], WHITE[3]])
        ellipse_fill(s, cx + dx, base - 1 + dy, 3, 1.2, [WHITE[0], WHITE[1], WHITE[1], WHITE[2]], light=False)
        for x in range(cx + dx - 5, cx + dx + 6): s.set(x, base + 2 + dy, hx('#9FB4C4') if x > cx + dx else WHITE[0])
    return _trim(s.finish(), cx, left, right), cx, by


DRAW = {'counter_machine': machine, 'counter_pickup': pickup, 'counter_kitchen': kitchen, 'counter_plain': plain}


def anchored(im, px, py):
    """기준점(px, py)이 아래 가운데가 되도록 잘라 붙임 → 화면은 (폭/2, 0)을 기준점으로 씀."""
    bb = im.getbbox(); im = im.crop(bb); px -= bb[0]; py -= bb[1]
    half = max(px, im.width - px)
    below = max(0, im.height - py)
    out = Image.new('RGBA', (int(half * 2), int(py + below)), (0, 0, 0, 0))
    out.alpha_composite(im, (int(half - px), 0))
    # 아래로 삐져나온 그림자 줄은 기준점 아래에 둠 → 기준점 y = below. 화면은 아래 끝을 기준으로 놓으므로 그림자만큼 내려 둠
    return out, below


def export():
    os.makedirs(OUT, exist_ok=True)
    meta = {}
    for fid, fn in DRAW.items():
        for suf, kw in (('', {}), ('_l', {'left': True}), ('_r', {'right': True}), ('_lr', {'left': True, 'right': True})):
            im, px, py = fn(**kw)
            out, below = anchored(im, px, py)
            out.save(os.path.join(OUT, fid + suf + '.png'))
            meta[fid + suf] = below
    return meta


if __name__ == '__main__':
    meta = export()
    print('saved', len(meta), 'below', sorted(set(meta.values())))
