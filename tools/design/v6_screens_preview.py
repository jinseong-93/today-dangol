"""v6 영업 화면 미리보기 (2026-11-09, 사용자 "게임의 전체적인 화면들 이미지로 만들어서 보여줘").

Unity 없이 ui_preview_v4의 HUD·글꼴·UI 조각과 게임 배치 숫자(칸 48×24, 방 기준점, 카운터 기준점 5px, 손님 SitPos)로 그림.
① 영업 중 (몰림, 콤보 5, 머신 앞에서 내리는 중) ② 결과 창. 숫자는 예시. 화면 확대·이동은 기본값 어림 — 실제와 몇 px 다를 수 있음.
사용: python3 tools/design/v6_screens_preview.py <out.png>
"""
import os, sys
OUT = sys.argv[1] if len(sys.argv) > 1 else 'docs/design/drafts/v6_screens.png'
sys.argv = [sys.argv[0], '/dev/null']
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ui_preview_v4 as v
from ui_preview_v4 import W, H, K, FS, SMALL, TITLE, R, T, INK, ORANGE, WOODL, nine, text, fill, hud, scene, place, cellc, button, F
from PIL import Image, ImageDraw

GOLD = (255, 217, 89); GREEN = (140, 204, 115); YELLOW = (250, 199, 89); RED = (237, 115, 97); COFFEE = (115, 69, 41)
CFG = v.CONFIG['shift']


def put_world(bg, r, im, wx, wy, pivx, pivy):
    X = r['pivotX'] + wx; Y = bg.height - r['pivotY'] - wy
    bg.alpha_composite(im, (int(round(X - pivx)), int(round(Y - (im.height - pivy)))))


def sprite(folder, name):
    return Image.open(R + f'Sprites/{folder}/{name}.png').convert('RGBA')


def build_room(owner='owner_back', guests=(('cat_a', 1, 2), ('dog_b', 2, 2), ('rabbit_a', 4, 2), ('penguin_a', 5, 2)), dish=None, door=('owl_c',)):
    r, bg = scene('room_v4_7x10')
    xs = {s['x'] for s in CFG['stations']}
    for s in sorted(CFG['stations'], key=lambda s: s['x']):
        left, right = s['x'] - 1 not in xs, s['x'] + 1 not in xs
        suf = '_lr' if left and right else '_l' if left else '_r' if right else ''
        name = {'machine': 'counter_machine', 'pickup': 'counter_pickup', 'kitchen': 'counter_kitchen'}.get(s['role'], 'counter_plain')
        im = sprite('Counter', name + suf)
        put_world(bg, r, im, *cellc(s['x'], s['y']), im.width / 2, 5)
        if s['role'] == 'pickup':
            for i in range(2):
                ic = sprite('Icons', 'menu_cookie'); ic = ic.resize((int(ic.width * 0.85), int(ic.height * 0.85)), Image.NEAREST)
                wx, wy = cellc(s['x'], s['y'])
                put_world(bg, r, ic, wx + (i - 0.5) * 12 - 4, wy + 22 + (i % 2) * 3, ic.width / 2, 0)
    for f, x, y in (('monstera', 0, 0), ('wildflower', 6, 0)): place(bg, r, f, *cellc(x, y))
    for (x, y) in ((1, 2), (2, 2), (4, 2), (5, 2)): place(bg, r, 'basic_chair_py', *cellc(x, y))
    gp = v.LAYOUT
    for gid, x, y in guests:
        g = sprite('Guests', gid); wx, wy = cellc(x, y)
        put_world(bg, r, g, wx, wy + 12 - 17, gp['guestPivotX'], gp['guestPivotY'])
    for (x, y) in ((1, 3), (4, 3)): place(bg, r, 'table_wide', *cellc(x, y))
    if dish:
        d = sprite('Icons', 'dish_dirty'); wx, wy = cellc(*dish); put_world(bg, r, d, wx + 8, wy - 2 + 16, d.width / 2, 0)
    for i, gid in enumerate(door):
        g = sprite('Guests', gid); wx, wy = cellc(3 - i, 10)
        put_world(bg, r, g, wx, wy - 4, gp['guestPivotX'], gp['guestPivotY'])
    o = sprite('Owner', owner); wx, wy = cellc(2, 1)
    put_world(bg, r, o, wx, wy, o.width / 2, 1)
    ic = sprite('Icons', 'menu_coffee').resize((20, 20), Image.NEAREST)
    put_world(bg, r, ic, wx, wy + 60, 10, 0)
    return r, bg


def view(im, r, bg, top, bottom):
    """방 그림 → 화면 (가로 맞춤). 그림 좌표 → 화면 좌표 함수를 돌려줌."""
    region_w = W * 0.98
    k = region_w / r['viewW']
    x0 = (bg.width - r['viewW']) / 2
    vh = (bottom - top) / k
    y0 = bg.height / 2 - vh / 2                   # CafeRoomView.PlaceCamera: 그림 가운데 = 방 영역 가운데 (v4 카페는 폭 맞춤, 위아래는 둘레색)
    canvas = Image.new('RGBA', (int(r['viewW']), int(vh)), (77, 97, 69, 255))
    canvas.alpha_composite(bg.crop((int(x0), int(max(0, y0)), int(x0 + r['viewW']), int(min(bg.height, y0 + vh)))), (0, int(max(0, -y0))))
    im.alpha_composite(canvas.resize((int(region_w), int(bottom - top)), Image.NEAREST), (int(W * 0.01), int(top)))
    return lambda wx, wy: (W * 0.01 + (r['pivotX'] + wx - x0) * k, top + (bg.height - r['pivotY'] - wy - y0) * k), k


def bubble(im, tip, menu, used, color, k):
    b = sprite('Icons', 'bubble'); bw, bh = b.width * k, b.height * k
    x, y = tip[0] - bw / 2, tip[1] - bh
    im.alpha_composite(b.resize((bw, bh), Image.NEAREST), (int(x), int(y)))
    ic = sprite('Icons', 'menu_' + menu); im.alpha_composite(ic.resize((ic.width * k, ic.height * k), Image.NEAREST), (int(x + (bw - ic.width * k) / 2), int(y + k)))
    bar = (x + 2 * k, y + bh + k, bw - 4 * k, 2 * k)
    fill(im, (bar[0] - 1, bar[1] - 1, bar[2] + 2, bar[3] + 2), (77, 51, 36))
    fill(im, (bar[0], bar[1], bar[2] * (1 - used), bar[3]), color)
    return (x, y, bw, bh)


def outlined(im, xy, s, size, color, anchor='mm'):
    for dx in (-3, 0, 3):
        for dy in (-3, 0, 3):
            if dx or dy: text(im, (xy[0] + dx, xy[1] + dy), s, size, True, INK, anchor)
    text(im, xy, s, size, True, color, anchor)


def screen_shift():
    im = Image.new('RGBA', (W, H), (77, 97, 69, 255))
    hud(im)
    top, bottom = H * 0.105, H * 0.985
    r, bg = build_room(dish=(5, 2) and None)
    to, k = view(im, r, bg, top, bottom)
    kk = max(2, round(k))
    # 손님 말풍선 (초록·노랑·빨강)
    for (x, y), menu, used, col in (((1, 2), 'coffee', 0.2, GREEN), ((2, 2), 'cookie', 0.55, YELLOW), ((4, 2), 'coffee', 0.82, RED), ((5, 2), 'coffee', 0.35, GREEN)):
        wx, wy = cellc(x, y)
        tip = to(wx, wy + 12 - 17 + 46)
        bubble(im, tip, menu, used, col, kk)
    # 문 앞 손님 게이지
    wx, wy = cellc(3, 10); tip = to(wx, wy + 40)
    fill(im, (tip[0] - 9 * kk - 1, tip[1] - 1, 18 * kk + 2, 2 * kk + 2), (77, 51, 36)); fill(im, (tip[0] - 9 * kk, tip[1], 18 * kk * 0.7, 2 * kk), GREEN)
    # 잔 게이지 (머신 위)
    mx, my = cellc(2, 0); c0 = to(mx, my + 84)
    cw, ch = 14 * kk, 24 * kk; cx_, cy_ = c0[0] + 10 * kk, c0[1]
    fill(im, (cx_ - kk, cy_ - kk, cw + 2 * kk, ch + 2 * kk), INK); fill(im, (cx_, cy_, cw, ch), (255, 247, 230))
    line = cy_ + ch * (1 - CFG['pourLine']); band = ch * CFG['pourPerfectBand']
    fill(im, (cx_, line - band, cw, band * 2), (255, 230, 140))
    fl = 0.68; fill(im, (cx_ + kk, cy_ + ch * (1 - fl), cw - 2 * kk, ch * fl), COFFEE)
    fill(im, (cx_ - 3 * kk, line - kk / 2, cw + 6 * kk, kk), GOLD)
    # 위 띠: 시간 · 몰림 · 콤보
    h = H * 0.034; rr = (W * 0.01 + 8, top + 8, W * 0.98 * 0.62, h)
    nine(im, 'ui_paper', rr, 3, K, (1.0, 0.82, 0.7))
    text(im, (rr[0] + 14, rr[1] + h / 2), T['ui.shift_time'].format('0:24') + '  ·  ' + T['ui.shift_rush'], FS, True)
    cr = (rr[0] + rr[2] + 6, rr[1] - h * 0.2, W * 0.98 - rr[2] - 22, h * 1.4)
    nine(im, 'ui_paper', cr, 3, K, (0.35, 0.24, 0.16))
    text(im, (cr[0] + cr[2] / 2, cr[1] + cr[3] / 2), T['ui.shift_combo'].format(5), int(FS * 1.4), True, GOLD, 'mm')
    # 튀는 글자 (콤보 · 완벽) + 코인 풍선
    gx, gy = cellc(1, 2); p = to(gx + 10, gy + 90); outlined(im, p, T['ui.shift_combo'].format(5), int(FS * 1.6), GOLD)
    p = to(mx - 30, my + 112); outlined(im, p, T['ui.pour_perfect'], int(FS * 1.5), GOLD)
    gx, gy = cellc(5, 2); p = to(gx - 70, gy + 120)
    b = (p[0], p[1], W * 0.17, h * 1.1); nine(im, 'ui_paper', b, 3, K, (1.0, 0.86, 0.5))
    v.put_icon(im, 'hud_coin', (b[0] + 4, b[1], b[3], b[3])); text(im, (b[0] + b[3] + 8, b[1] + b[3] / 2), '+18 ' + T['ui.tip_short'], SMALL, True)
    # 가는 곳 꺾쇠 (손님 자리)
    a = to(*((4 * 48), -(2 * 24))); z = to(5 * 48, -(3 * 24)); l = (z[0] - a[0]) * 0.22
    for (X, Y, sx, sy) in ((a[0], a[1], 1, 1), (z[0], a[1], -1, 1), (a[0], z[1], 1, -1), (z[0], z[1], -1, -1)):
        fill(im, (min(X, X + sx * l), Y - (0 if sy > 0 else kk), l, kk), GOLD); fill(im, (X - (0 if sx > 0 else kk), min(Y, Y + sy * l * 0.6), kk, l * 0.6), GOLD)
    # 꾹 버튼
    bb = (W / 2 - W * 0.3, bottom - H * 0.11, W * 0.6, H * 0.08)
    nine(im, 'ui_paper', (bb[0] - 2, bb[1] - 2, bb[2] + 4, bb[3] + 4), 3, K, (0.85, 0.55, 0.3))
    text(im, (bb[0] + bb[2] / 2, bb[1] + bb[3] / 2), T['ui.shift_pour'], TITLE, True, INK, 'mm')
    return im


def screen_result():
    im = Image.new('RGBA', (W, H), (77, 97, 69, 255))
    hud(im)
    top, bottom = H * 0.105, H * 0.985
    r, bg = build_room(owner='owner_front', guests=(), door=())
    view(im, r, bg, top, bottom)
    region = (W * 0.01, top, W * 0.98, bottom - top)
    p = (region[0] + region[2] * 0.1, region[1] + region[3] * 0.22, region[2] * 0.8, region[3] * 0.42)
    nine(im, 'ui_paper', p, 3, K)
    lh = H * 0.04; y = p[1] + 14
    text(im, (p[0] + p[2] / 2, y + lh / 2), T['ui.shift_result_title'].format(3), TITLE, True, INK, 'mm'); y += lh * 1.2
    text(im, (p[0] + p[2] / 2, y + lh * 0.65), '★★☆', int(TITLE * 1.4), True, (220, 150, 40), 'mm'); y += lh * 1.4
    text(im, (p[0] + p[2] / 2, y + lh / 2), T['ui.shift_result_line'].format(14, '312', '118'), FS, False, INK, 'mm'); y += lh
    text(im, (p[0] + p[2] / 2, y + lh / 2), T['ui.shift_result_more'].format(9, 6, 1), SMALL, False, INK, 'mm')
    bw = (p[2] - 48) / 2; by = p[1] + p[3] - lh * 1.5
    button(im, (p[0] + 16, by, bw, lh * 1.1), T['ui.shift_again'], ORANGE)
    button(im, (p[0] + p[2] - 16 - bw, by, bw, lh * 1.1), T['ui.shift_next'], (0.75, 0.7, 0.62))
    return im


def screen_idle(start=True):
    """영업 전: 카페 + 아래 '영업 시작' 버튼 (꾸미기·가게·수첩은 이때)."""
    im = Image.new('RGBA', (W, H), (77, 97, 69, 255))
    hud(im)
    top, bottom = H * 0.105, H * 0.985
    r, bg = build_room(owner='owner_front', guests=(), door=())
    view(im, r, bg, top, bottom)
    size, step = W * 0.105, W * 0.105 * 1.5; cx = W * 0.99 - size - 6; cy = top + 6
    for ic, lab in (('btn_shop', T['ui.shop']), ('btn_book', T['ui.notebook']), ('btn_brush', T['ui.decorate']), ('btn_home', T['ui.go_home'])):
        v.round_btn(im, (cx, cy, size, size), ic, lab, WOODL); cy += step
    v.round_btn(im, (cx + size * 0.2, cy, size * 0.6, size * 0.6), 'btn_gear', None, (0.85, 0.83, 0.8))
    if start: button(im, (W / 2 - W * 0.22, bottom - H * 0.085, W * 0.44, H * 0.06), T['ui.shift_start'].format(4), ORANGE)
    return im


def screen_shop_furniture():
    """가게 · 가구 탭 (GameGui.Panels: 줄마다 그림 · 이름 · 값 · 설명 · [사기]). 값 = 데이터 값 × 장식 배수(config.shop)."""
    import json
    im = screen_idle(start=False)
    fr = v.frame(im, f"{T['ui.shop']}   ({T['ui.coins']} 12,480)")
    tabs = ['ui.tab_floor', 'ui.tab_garden', 'ui.tab_stations', 'ui.tab_staff', 'ui.tab_village', 'ui.tab_furniture']
    tabH = H * 0.042; tabW = (fr[2] - 20) / 6
    for i, t in enumerate(tabs): button(im, (fr[0] + i * (tabW + 4), fr[1], tabW, tabH), T[t], ORANGE if i == 5 else WOODL)
    furn = {f['id']: f for f in json.load(open(R + 'Data/furniture.json'))['furniture']}
    mul = v.CONFIG['shop']['decorMultiplier']
    y = fr[1] + tabH + 8; rowH = H * 0.082; bw = W * 0.2; ix = rowH * 1.0
    text(im, (fr[0] + 4, y + H * 0.02), '장식 · 손님이 좋아하는 소품', FS); y += H * 0.04
    for fid in ('monstera', 'bookshelf', 'cookie_stand', 'gramophone', 'fireplace', 'seaweed_tank', 'rose_vase'):
        f = furn[fid]; price = f['price'] * mul
        rr = (fr[0], y, fr[2] - 20, rowH - 4); nine(im, 'ui_paper', rr, 3)
        sp = Image.open(R + f'Sprites/Furniture/{fid}.png').convert('RGBA'); bb = sp.getbbox(); sp = sp.crop(bb)
        kk = min((ix - 16) / sp.width, (rr[3] - 12) / sp.height); sp = sp.resize((max(1, int(sp.width * kk)), max(1, int(sp.height * kk))), Image.NEAREST)
        im.alpha_composite(sp, (int(rr[0] + 8 + (ix - 16 - sp.width) / 2), int(rr[1] + (rr[3] - sp.height) / 2)))
        text(im, (rr[0] + ix + 4, rr[1] + rr[3] * 0.3), f"{T.get(f['nameKey'], fid)}   {price:,}", FS, True)
        tag = T.get('tag.' + f['tag'], f['tag']) if f.get('tag') else ''
        text(im, (rr[0] + ix + 4, rr[1] + rr[3] * 0.72), f"분위기 +{f['atmosphere']}" + (f" · 좋아하는 것: {tag}" if tag else ''), SMALL)
        button(im, (rr[0] + rr[2] - bw - W * 0.02, rr[1] + rr[3] * 0.18, bw, rr[3] * 0.64), T['ui.buy'], ORANGE)
        y += rowH
    return im


if __name__ == '__main__':
    shots = [screen_shift(), screen_result()]
    sheet = Image.new('RGBA', (W * 2 + 20, H), (255, 255, 255, 255))
    for i, s in enumerate(shots): sheet.paste(s, (i * (W + 20), 0))
    sheet.convert('RGB').resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS).save(OUT)
    print('ok', OUT)
