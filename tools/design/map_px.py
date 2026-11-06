"""지도 좌우 넓히기 + 지도 시설 5종 (2026-11-06, 사용자 "지도 좌우로 넓히기 + 참고 게임처럼 단계가 되면 사장님 집·원두집·재료집이 열려서 누르면 들어감").

- widen(): outdoor_px.wrap()이 만든 세로 띠(카페·정원·마을, 폭 444) 양옆에 SIDE px씩 시골 땅을 붙인다.
  이음매는 풀끼리만 베이어로 섞어(나무 밑동·테라스 같은 그림은 띠 것을 그대로) 경계가 안 보이게.
  양옆: 바깥 숲 줄 + 세로 흙길(시설들을 잇고 마을 첫 골목과 만남) + 덤불·꽃. 뒤 숲 두 줄은 띠와 같은 높이로 이어짐.
- 시설 건물은 굽지 않고 따로 그림(Sprites/Furniture/f_{id}.png + f_{id}_ghost.png = 잠김 회색). 게임이 열렸는지 보고 그림.
- info의 x 좌표를 모두 SIDE만큼 옮기고, info['life']['facilities'] = [(id, x, y)] (건물 가운데 아래, 장면 좌표)를 더함.
같은 도트 규칙(빛 왼쪽 위, 오른쪽 아래 그림자, 진한 같은 계열 외곽선).
"""
import math, random
from PIL import Image
import outdoor_px as op
import village_px as vp
from outdoor_px import hx, mix, bayer

SIDE = 236
FACILITIES = ['workshop', 'staff_office', 'owner_house', 'farm_shed', 'roastery']   # config.map.facilities 순서와 무관 (id로 찾음)


def facility_positions(fr):
    """시설 자리 (가운데 아래, 넓힌 장면 좌표)."""
    W = fr['W'] + 2 * SIDE; L, R = SIDE // 2 + 4, W - SIDE // 2 - 4
    return {'owner_house': (L, fr['oy'] + 176), 'farm_shed': (L, fr['P'] + 168),
            'workshop': (R, fr['oy'] + 176), 'roastery': (R, fr['terr_y'] + 74), 'staff_office': (R, fr['P'] + 236)}


def widen(strip, info, seed=21):
    fr = info['frame']; rnd = random.Random(seed)
    w0, H = strip.size; W = w0 + 2 * SIDE
    cv = op.Canvas(W, H)
    op.grass(cv, rnd)
    pos = facility_positions(fr)
    # 세로 흙길: 맨 위 시설 앞 → 마을 첫 골목 높이, 그 골목은 띠 쪽으로 이어짐
    lane_y = fr['GE'] + vp.ROW_Y[0] + vp.LANE_DY if fr['GE'] < H else H - 20
    for side in (0, 1):
        xs = SIDE // 2 + 4 if side == 0 else W - SIDE // 2 - 4
        top = fr['oy'] + 186
        op.dirt_path(cv, lambda y, xs=xs: xs + 4 * math.sin(y / 47.0 + side), top, min(H, lane_y + 6), 13, rnd)
        x0, x1 = (xs, SIDE + 30) if side == 0 else (W - SIDE - 30, xs)
        vp.lane(cv, lane_y, x0, x1, vp.LANE_HALF, rnd)
    # 양옆 빈 땅 채우기: 왼쪽 = 연못·꽃밭·채소밭(재료 창고 옆), 오른쪽 = 꽃밭·장작 더미 (가로등은 아래 extras)
    L, Rx = SIDE // 2 + 4, W - SIDE // 2 - 4
    op.pond(cv, L + 40, fr['oy'] + 420, 34, 15, rnd)
    field(cv, L + 22, fr['P'] + 186, 76, 40, rnd)
    op.flower_bed(cv, L + 26, fr['oy'] + 226, 60, 18, rnd)
    op.flower_bed(cv, Rx - 92, fr['terr_y'] + 96, 56, 18, rnd)
    extras = [(fr['oy'] + 300, lambda: op.lamp(cv, L + 20, fr['oy'] + 300)), (fr['P'] + 40, lambda: op.lamp(cv, L - 20, fr['P'] + 40)),
              (fr['oy'] + 300, lambda: op.lamp(cv, Rx - 20, fr['oy'] + 300)), (fr['P'] + 130, lambda: op.lamp(cv, Rx + 20, fr['P'] + 130)),
              (fr['oy'] + 236, lambda: woodpile(cv, Rx - 70, fr['oy'] + 236)), (fr['oy'] + 470, lambda: op.bench(cv, L - 40, fr['oy'] + 470)),
              (fr['P'] + 60, lambda: op.mushrooms(cv, Rx + 60, fr['P'] + 60))]
    objs = []
    # 바깥 숲 줄 (지도 가장자리) + 뒤 숲 두 줄 (띠와 같은 높이)
    for side in (0, 1):
        for y in range(fr['oy'] + 30, H + 30, 46):
            x = 10 + rnd.randrange(-4, 6) if side == 0 else W - 10 + rnd.randrange(-6, 4)
            objs.append(op.Tree(x, y + rnd.randrange(-6, 6), 0.9 + rnd.random() * 0.25, rnd))
            x2 = 34 + rnd.randrange(-4, 6) if side == 0 else W - 34 + rnd.randrange(-6, 4)
            if (y // 46) % 2: objs.append(op.Tree(x2, y + 23, 0.8 + rnd.random() * 0.2, rnd))
        for x in range(-8 if side == 0 else W - SIDE - 10, SIDE + 10 if side == 0 else W + 24, 26):
            objs.append(op.Tree(x + rnd.randrange(-4, 5), fr['oy'] - 18 + rnd.randrange(-5, 3), 1.0 + rnd.random() * 0.25, rnd))
        for x in range(5 if side == 0 else W - SIDE, SIDE if side == 0 else W + 24, 34):
            objs.append(op.Tree(x + rnd.randrange(-4, 5), fr['oy'] - 34 + rnd.randrange(-4, 3), 0.9 + rnd.random() * 0.2, rnd))
    # 시설 사이 덤불·꽃 (건물 자리는 비움)
    for _ in range(26):
        side = rnd.randrange(2)
        x = rnd.randrange(56, SIDE - 20) if side == 0 else rnd.randrange(W - SIDE + 20, W - 56)
        y = rnd.randrange(fr['oy'] + 60, H - 10)
        if any(abs(x - px) < 64 and -110 < y - py < 20 for px, py in pos.values()): continue
        if abs(x - (SIDE // 2 + 4 if side == 0 else W - SIDE // 2 - 4)) < 22: continue
        if side == 0 and (abs(x - (L + 40)) < 50 and abs(y - (fr['oy'] + 420)) < 30 or (L + 10 < x < L + 110 and fr['P'] + 170 < y < fr['P'] + 240)): continue
        objs.append(op.Bush(x, y, rnd.choice((5, 6, 7)), rnd))
    for o in objs: o.shadow(cv)
    items = [(o.by, o.draw) for o in objs] + [(by, (lambda f: lambda c: f())(f)) for by, f in extras]
    for _, f in sorted(items, key=lambda t: t[0]): f(cv)
    # 띠 붙이기: 이음매 14px는 풀끼리만 베이어로 섞음
    sp = strip.load(); wp = cv.im.load()
    grass_like = lambda c: min(sum(abs(c[i] - g[i]) for i in range(3)) for g in op.GRASS + [op.TUFT_D, op.TUFT_L]) < 18
    for y in range(H):
        for x in range(w0):
            c = sp[x, y]
            d = min(x, w0 - 1 - x)
            if d < 14 and grass_like(c[:3]) and grass_like(wp[x + SIDE, y][:3]) and bayer(x, y) > d / 14: continue
            wp[x + SIDE, y] = c
    # info 좌표 옮기기
    sh = lambda p: (p[0] + SIDE, p[1])
    info['trees'] = [(im, X0 + SIDE, Y0, by) for im, X0, Y0, by in info['trees']]
    if info['pond']: info['pond'] = (info['pond'][0] + SIDE,) + tuple(info['pond'][1:])
    if info['walk']: info['walk'] = [sh(p) for p in info['walk']]
    life = info['life']
    if life:
        for k in ('bench', 'bed'): life[k] = sh(life[k])
        life['stream'] = [sh(p) for p in life['stream']]
        life['bridgeX'] += SIDE
        life['plots'] = [sh(p) for p in life['plots']]
        if 'village' in life: life['village'] = [sh(p) for p in life['village']]
        life['facilities'] = [(k, x, y) for k, (x, y) in pos.items()]
    info['frame']['W'] = W
    return cv.im


def field(cv, x0, y0, w, h, rnd):
    """채소밭: 낮은 울타리 안 흙 이랑 + 새싹·잎 줄."""
    for y in range(y0, y0 + h):
        for x in range(x0, x0 + w):
            k = 0 if (y - y0) % 8 in (0, 1) else 2 if (y - y0) % 8 in (3, 4) else 1
            cv.set(x, y, op.DIRT[k] if k != 0 else mix(op.DIRT[0], (90, 70, 50), 0.15))
    for y in range(y0 + 3, y0 + h - 2, 8):
        for x in range(x0 + 3, x0 + w - 3, 7):
            op.canopy(cv, [(x + (y // 8) % 2 * 3, y, 3.2, 0)])
            if rnd.random() < 0.3: cv.set(x, y - 1, rnd.choice((hx('#D8584A'), hx('#E8913A'))))
    vp.fence(cv, x0 - 2, x0 + w + 2, y0 + h + 6)


def woodpile(cv, x, by):
    """장작 더미: 둥근 통나무 끝이 보이게 3단."""
    cv.shadow_rect(x + 2, by, x + 30, by + 3, 0.3)
    for r_, n in ((0, 5), (1, 4), (2, 3)):
        for i in range(n):
            cx, cy = x + 4 + i * 6 + r_ * 3, by - 3 - r_ * 5
            cv.d.ellipse([cx - 3, cy - 3, cx + 3, cy + 2], fill=vp.WOOD[3], outline=vp.INK)
            cv.set(cx, cy - 1, vp.WOOD[1])


# ---------------------------------------------------------------- 시설 건물 5종 (village_px 부품, 마을 건물보다 조금 큼)
T = vp


def f_owner_house(cv, cx, by, rnd):
    """사장님 집: 둥근 창 오두막 + 굴뚝 + 빨간 우체통 + 꽃밭 + 디딤돌."""
    x0, x1, wy = T.house(cv, cx, by, 70, 28, 32, T.PLASTER, T.ROOF_RED, 'plank')
    T.chimney(cv, x0 + 10, wy - 44, 14)
    cv.d.ellipse([cx + 8, wy + 6, cx + 22, wy + 20], fill=T.WOOD[1], outline=T.INK)            # 둥근 창
    cv.d.ellipse([cx + 10, wy + 8, cx + 20, wy + 18], fill=T.WARM)
    cv.d.line([(cx + 15, wy + 8), (cx + 15, wy + 18)], fill=T.WOOD[2]); cv.d.line([(cx + 10, wy + 13), (cx + 20, wy + 13)], fill=T.WOOD[2])
    T.window(cv, x0 + 6, wy + 9, 10, 9, box=[op.FLOWERS[0], op.FLOWERS[3]])
    T.door(cv, cx - 8, by - 1, 11, 16, [hx('#7A3A2C'), hx('#A0503E'), hx('#C06A52')])
    op.mailbox(cv, x1 + 9, by + 2)
    for i in range(4): op.stone(cv, cx - 12 + (i % 2) * 4, by + 3 + i * 5, 9, 4)
    T.flowers(cv, x0 - 2, cx - 16, by + 3, rnd); T.flowers(cv, cx + 2, x1 + 2, by + 3, rnd)
    T.pot(cv, x0 - 5, by + 1, op.FLOWERS[4], big=True)


def f_workshop(cv, cx, by, rnd):
    """가구 공방: 나무 판자 헛간 + 큰 미닫이문(열림, 안에 의자) + 작업대·톱질 받침·쌓인 판자."""
    x0, x1, wy = T.house(cv, cx, by, 76, 30, 26, [hx('#8A6446'), hx('#A87C58'), hx('#C49870')], T.ROOF_BROWN, 'plank')
    cv.d.rectangle([cx - 14, wy + 6, cx + 14, by - 1], fill=hx('#3E2C22'), outline=T.INK)      # 열린 문 안
    cv.d.rectangle([cx - 8, by - 12, cx + 4, by - 9], fill=T.WOOD[3]); cv.d.rectangle([cx - 8, by - 9, cx - 6, by - 2], fill=T.WOOD[2])
    cv.d.rectangle([cx + 2, by - 9, cx + 4, by - 2], fill=T.WOOD[2]); cv.d.rectangle([cx - 8, by - 20, cx - 6, by - 12], fill=T.WOOD[2])
    cv.d.rectangle([cx + 15, wy + 4, cx + 21, by - 1], fill=T.WOOD[1], outline=T.INK)          # 밀어 둔 문짝
    cv.d.rectangle([x0 + 2, wy + 2, x0 + 16, wy + 7], fill=hx('#F1E6CE'), outline=T.INK)       # 간판: 망치
    cv.d.line([(x0 + 5, wy + 6), (x0 + 11, wy + 3)], fill=T.WOOD[0]); cv.d.rectangle([x0 + 10, wy + 2, x0 + 13, wy + 4], fill=hx('#7A7A80'))
    T.window(cv, x1 - 16, wy + 8, 10, 9)
    for i in range(3): cv.d.rectangle([x0 - 10, by - 3 - i * 3, x0 + 8, by - 1 - i * 3], fill=T.WOOD[2 + (i % 2)], outline=T.INK)   # 판자 더미
    cv.d.line([(x1 + 4, by), (x1 + 8, by - 9)], fill=T.WOOD[0], width=2); cv.d.line([(x1 + 12, by), (x1 + 8, by - 9)], fill=T.WOOD[0], width=2)
    cv.d.rectangle([x1 + 1, by - 12, x1 + 16, by - 9], fill=T.WOOD[3], outline=T.INK)             # 톱질 받침 위 판자
    T.barrel(cv, x1 + 22, by + 2)


def f_roastery(cv, cx, by, rnd):
    """원두 가게: 벽돌 + 초록 차양 + 커피잔 간판 + 김 + 원두 자루 + 밖 의자."""
    x0, x1, wy = T.house(cv, cx, by, 68, 28, 28, T.BRICK, T.ROOF_SLATE, 'brick')
    T.chimney(cv, x1 - 14, wy - 40, 14, T.STONEW)
    T.awning(cv, x0 + 2, x1 - 2, wy + 4, 6, hx('#5E8A62'))
    T.window(cv, x0 + 6, wy + 14, 18, 9)
    T.door(cv, cx + 14, by - 1, 11, 15, [hx('#3E4A5A'), hx('#52617A'), hx('#687A94')])
    cv.d.line([(x1 - 2, wy + 12), (x1 + 7, wy + 12)], fill=T.INK)                                  # 걸린 간판: 커피잔
    cv.d.rectangle([x1 + 1, wy + 13, x1 + 13, wy + 22], fill=hx('#F1E6CE'), outline=T.INK)
    cv.d.rectangle([x1 + 4, wy + 16, x1 + 9, wy + 20], fill=hx('#6B4A36')); cv.set(x1 + 10, wy + 17, hx('#6B4A36'))
    for i in range(3):                                                                              # 김
        cv.set(x1 + 5 + i, wy + 15 - i * 2, hx('#FFFFFF'))
    for i, x in enumerate((x0 - 6, x0 + 2, x0 - 2)):                                                # 원두 자루
        T.sack(cv, x, by + 2 - (i == 2) * 6)
        cv.d.ellipse([x - 2, by - 9 - (i == 2) * 6, x + 2, by - 6 - (i == 2) * 6], fill=hx('#6B4A36'))
    T.bench(cv, x1 - 4, by + 5)


def f_farm_shed(cv, cx, by, rnd):
    """재료 창고: 빨간 헛간 + 흰 X 문 + 건초 더미 + 바구니(딸기·밀) + 물뿌리개."""
    x0, x1, wy = T.house(cv, cx, by, 72, 32, 26, [hx('#8E3E34'), hx('#B04E40'), hx('#C86A58')], T.ROOF_BROWN, 'plank')
    dx0, dx1 = cx - 13, cx + 13
    cv.d.rectangle([dx0, wy + 8, dx1, by - 1], fill=hx('#B04E40'), outline=hx('#F4EFE4'), width=2)   # 흰 테 X 문
    cv.d.line([(dx0, wy + 8), (dx1, by - 1)], fill=hx('#F4EFE4'), width=2); cv.d.line([(dx1, wy + 8), (dx0, by - 1)], fill=hx('#F4EFE4'), width=2)
    cv.d.rectangle([cx - 6, wy - 6, cx + 6, wy + 2], fill=hx('#F4EFE4'), outline=T.INK)           # 다락 창
    cv.d.line([(cx, wy - 5), (cx, wy + 1)], fill=T.WOOD[1])
    for (x, y) in ((x0 - 8, by + 2), (x0 + 2, by + 3), (x0 - 3, by - 6)):                          # 건초
        cv.d.rounded_rectangle([x - 6, y - 8, x + 6, y], radius=3, fill=hx('#E2C46A'), outline=hx('#8A6A2A'))
        cv.d.line([(x - 4, y - 5), (x + 4, y - 5)], fill=hx('#C8A64A'))
    for i, c in enumerate((hx('#D8584A'), hx('#E8CF7A'))):                                          # 바구니 (딸기·밀)
        x = x1 + 4 + i * 12
        cv.d.rounded_rectangle([x - 5, by - 7, x + 5, by], radius=2, fill=T.WOOD[2], outline=T.INK)
        for k in range(4): cv.d.ellipse([x - 4 + k * 2, by - 10, x - 1 + k * 2, by - 7], fill=c, outline=mix(c, T.INK, .4))
    cv.d.rectangle([cx + 18, by - 7, cx + 25, by], fill=hx('#7FA3B8'), outline=T.INK)             # 물뿌리개
    cv.d.line([(cx + 25, by - 5), (cx + 29, by - 9)], fill=hx('#7FA3B8'))


def f_staff_office(cv, cx, by, rnd):
    """일꾼 사무소: 파란 지붕 작은 사무실 + 구인 게시판 + 종 + 벤치."""
    x0, x1, wy = T.house(cv, cx, by, 64, 26, 24, T.SAGE, T.ROOF_TEAL, 'plaster')
    T.window(cv, x0 + 5, wy + 8, 11, 9); T.window(cv, x1 - 16, wy + 8, 11, 9)
    T.door(cv, cx, by - 1, 11, 15)
    cv.d.rectangle([cx - 8, wy - 2, cx + 8, wy + 4], fill=hx('#F1E6CE'), outline=T.INK)           # 간판: 앞치마
    cv.d.rectangle([cx - 3, wy - 1, cx + 3, wy + 3], fill=hx('#79977C'))
    bx = x1 + 8                                                                                     # 구인 게시판
    for x in (bx - 7, bx + 6): cv.d.rectangle([x, by - 22, x + 1, by], fill=T.WOOD[0])
    cv.d.rectangle([bx - 9, by - 24, bx + 9, by - 11], fill=T.WOOD[2], outline=T.INK)
    for (a, c) in ((-7, '#F4F1EA'), (-1, '#E3AFB2'), (4, '#F2D27A')):
        cv.d.rectangle([bx + a, by - 22, bx + a + 4, by - 15], fill=hx(c)); cv.set(bx + a + 2, by - 22, hx('#C8584A'))
    cv.d.line([(x0 - 2, wy + 2), (x0 - 2, wy + 10)], fill=T.INK)                                   # 문 옆 종
    cv.d.polygon([(x0 - 6, wy + 15), (x0 - 2, wy + 9), (x0 + 2, wy + 15)], fill=hx('#E2B84A'), outline=T.INK)
    T.bench(cv, x0 - 26, by + 4)


DRAW = {'owner_house': f_owner_house, 'workshop': f_workshop, 'roastery': f_roastery, 'farm_shed': f_farm_shed, 'staff_office': f_staff_office}


def facility_sprite(fid, seed=9):
    """(그림, 기준점 x, 기준점 y(위에서부터)) — 기준점 = 건물 자리 가운데 아래."""
    cv = op.Canvas(170, 150, sprite=True); cx, by = 85, 136
    DRAW[fid](cv, cx, by, random.Random(seed))
    return cv.im, cx, by
