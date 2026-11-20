"""게임 전체 목업 한 장 (2026-11-20, 사용자 "게임 전반적인 목업 이미지 줘바").
v6_ui_preview의 화면(처음 · 영업 전 · 결과 · 가게)에 더해, 거기 없던 ② 영업 중 전체 화면 · ⑤ 텃밭을 지금 배경과 게임 배치 숫자로 그림.
영업 중 화면의 말풍선·인내심 막대·꾹 버튼·픽업대·오븐 게이지는 GameGui.Shift/CafeRoomView.Shift의 위치를 어림한 것 — 몇 px 다를 수 있음(목업).
사용: python3 tools/design/v6_mockup_board.py [out.png]
"""
import os, sys
OUT = sys.argv[1] if len(sys.argv) > 1 else 'docs/design/drafts/게임_전체_목업.png'
sys.argv = [sys.argv[0], '/dev/null']
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import v6_ui_preview as u
from v6_ui_preview import W, H, T, INK, ORANGE, FS, SMALL, TITLE, REGION, D, PPU, nine, text, fill, button, spr, cellc, place, F
import ui_preview_v4 as v
from PIL import Image, ImageDraw
import json

GOLD = (255, 217, 89); PG, PY, PR = (115, 191, 96), (240, 196, 72), (226, 96, 80)
LAYOUT = json.load(open(u.R + 'Data/sprite_layout.json', encoding='utf-8'))


def world(extra, focus_wy=None, crops=None):
    """v6 배경 + 테이블·의자 + extra(층(y)·그리기 함수) → (방 영역 그림, 월드→화면 함수)."""
    bg = spr('Room', D['day'])
    W1, H1 = round(bg.width / PPU), round(bg.height / PPU)
    r = {'pivotX': D['pivotX'] / PPU, 'pivotY': D['pivotY'] / PPU}
    layer = Image.new('RGBA', (W1, H1), (0, 0, 0, 0))
    items = []
    for tx in (1, 4):
        for cx in (tx, tx + 1): items.append((5, 0, lambda cx=cx: place(layer, r, 'basic_chair_py', *cellc(cx, 5))))
        items.append((6, 2, lambda tx=tx: place(layer, r, 'table_wide', *cellc(tx, 6))))
    for it in extra(layer, r, H1): items.append(it)
    for _, _, f in sorted(items, key=lambda t: (t[0], t[1])): f()
    if crops:
        for pl, sid in zip(D['plots'], crops):
            im = spr('Garden', sid)
            layer.alpha_composite(im, (int(round(r['pivotX'] + pl['x'] - im.width / 2)), int(round(H1 - r['pivotY'] - pl['y'] - im.height / 2))))
    k = REGION[2] / u.VIEW_W
    full = bg.resize((round(W1 * k), round(H1 * k)), Image.LANCZOS)
    full.alpha_composite(layer.resize(full.size, Image.NEAREST))
    left = int((r['pivotX'] - 12) * k)
    top = 0
    if focus_wy is not None:   # 이 월드 y가 방 영역 42% 높이에 오게 내려 봄 (정원 쪽으로 내리기)
        over = H * 0.1                      # CafeRoomView.BottomOverscroll: 버튼 띠만큼 그림 끝보다 더 내려 봄
        top = int(max(0, min(full.height - REGION[3] + over, (H1 - r['pivotY'] - focus_wy) * k - REGION[3] * 0.42)))
    view = Image.new('RGBA', (int(REGION[2]), int(REGION[3])), (64, 51, 43, 255))   # 그림 밖 = 카메라 바탕(FrameColor)
    view.alpha_composite(full.crop((left, top, left + int(REGION[2]), min(full.height, top + int(REGION[3])))), (0, 0))
    to_screen = lambda wx, wy: (REGION[0] + (r['pivotX'] + wx) * k - left, REGION[1] + (H1 - r['pivotY'] - wy) * k - top)
    return view, to_screen, k


def actor_fn(layer, r, H1, folder, name, wx, wy, pivx=None, pivy=1, flip=False):
    def f():
        im = spr(folder, name)
        if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
        px = im.width / 2 if pivx is None else pivx
        layer.alpha_composite(im, (int(round(r['pivotX'] + wx - px)), int(round(H1 - r['pivotY'] - wy - (im.height - pivy)))))
    return f


def bubble(im, tip, icon, kb, band=None, left=1.0, mark=False):
    b = spr('Icons', 'bubble'); bw, bh = b.width * kb, b.height * kb
    x, y = round(tip[0] - bw / 2), round(tip[1] - bh)
    im.alpha_composite(b.resize((bw, bh), Image.NEAREST), (x, y))
    ic = spr('Icons', icon); im.alpha_composite(ic.resize((ic.width * kb, ic.height * kb), Image.NEAREST), (int(x + (bw - ic.width * kb) / 2), y + kb))
    if band:
        bar = (x + 2 * kb, y + bh + kb, bw - 4 * kb, 2 * kb)
        fill(im, bar, (60, 45, 35)); fill(im, (bar[0], bar[1], bar[2] * left, bar[3]), {'g': PG, 'y': PY, 'r': PR}[band])
    if mark:   # 꾹 내릴 잔을 받을 손님: 금색 꺾쇠
        d = ImageDraw.Draw(im); c = (226, 170, 40)
        for sx in (-1, 1):
            xx = x - 3 if sx < 0 else x + bw + 2
            d.line([(xx, y + 4), (xx, y - 2), (xx - 6 * sx * -1, y - 2)], fill=c, width=3)


def screen_shift_full():
    """영업 중: 손님 넷(셋은 주문 말풍선 · 인내심 초록/노랑/빨강, 하나는 먹는 중) · 사장님 머신 앞 · 직원 셋 · 픽업대에 쿠키·머핀 · 오븐 게이지 · 위쪽 띠 · 꾹 버튼."""
    gp = (LAYOUT['guestPivotX'], LAYOUT['guestPivotY'])
    guests = [('cat_a', 1), ('rabbit_a', 2), ('penguin_a', 4), ('bear_b', 5)]

    def extra(layer, r, H1):
        out = []
        for gid, x in guests:
            wx, wy = cellc(x, 5)
            out.append((5, 1, actor_fn(layer, r, H1, 'Guests', gid, wx, wy + 12 - 17, gp[0], gp[1])))
        out.append((2, 3, actor_fn(layer, r, H1, 'Owner', 'owner_back', 72, cellc(1, 2)[1])))
        out.append((2, 3, actor_fn(layer, r, H1, 'Staff', 'cook', *cellc(0, 2))))
        out.append((4, 3, actor_fn(layer, r, H1, 'Staff', 'server_side', *cellc(3, 4))))
        out.append((7, 3, actor_fn(layer, r, H1, 'Staff', 'busser', *cellc(6, 7))))
        out.append((8, 3, actor_fn(layer, r, H1, 'Guests', 'owl_c', *cellc(3, 10))))   # 막 들어오는 손님
        # 픽업대 쟁반 + 다 된 음식 (CafeRoomView.Shift)
        def tray():
            mat = spr('Counter', 'pickup_mat'); px, py = 148, -12
            layer.alpha_composite(mat, (int(round(r['pivotX'] + px - mat.width / 2)), int(round(H1 - r['pivotY'] - (py + 8) - (mat.height - 5)))))
            for i, m in enumerate(['cookie', 'muffin']):
                ic = spr('Icons', 'menu_' + m); ic = ic.resize((round(ic.width * 1.1), round(ic.height * 1.1)), Image.NEAREST)
                wx, wy = px + (i - 0.5) * 12 - 3, py + 7 + (i % 2) * 2
                layer.alpha_composite(ic, (int(round(r['pivotX'] + wx - ic.width / 2)), int(round(H1 - r['pivotY'] - wy - ic.height))))
        out.append((0, 5, tray))
        return out
    view, S, k = world(extra)
    im = u.base(staff=False); im.paste(view, (int(REGION[0]), int(REGION[1])))
    kb = max(2, round(k))
    # 말풍선 (손님 머리 위)
    for (gid, x), (icon, band, left, mark) in zip(guests, [('menu_coffee', 'g', 0.8, True), ('menu_cookie', 'y', 0.45, False), (None, None, 0, False), ('menu_tea', 'r', 0.18, False)]):
        wx, wy = cellc(x, 5)
        tip = S(wx, wy + 12 - 17 + 46)
        if icon: bubble(im, tip, icon, kb, band, left, mark)
        else:
            sm = spr('Icons', 'react_smile'); im.alpha_composite(sm.resize((sm.width * kb, sm.height * kb), Image.NEAREST), (int(tip[0] - sm.width * kb / 2), int(tip[1] - sm.height * kb)))
    # 오븐 위 게이지 (쿠키 굽는 중)
    ox, oy = S(191, -12 + 48 + 10)
    ic = spr('Icons', 'menu_cookie'); im.alpha_composite(ic.resize((ic.width * kb, ic.height * kb), Image.NEAREST), (int(ox - 40), int(oy - 30)))
    bar = (ox - 40 + ic.width * kb + 4, oy - 22, 60, 12); fill(im, bar, (60, 45, 35)); fill(im, (bar[0] + 2, bar[1] + 2, (bar[2] - 4) * 0.6, bar[3] - 4), GOLD)
    # 머신 위 잔 게이지 (내리는 중, 금색 선)
    mx, my = S(72, -12 + 56)          # 머신 그림 윗끝
    cup = (mx - 14, my - 50, 28, 46); fill(im, cup, (90, 60, 40)); fill(im, (cup[0] + 3, cup[1] + 3, cup[2] - 6, cup[3] - 6), (245, 236, 220))
    fill(im, (cup[0] + 3, cup[1] + cup[3] - 3 - (cup[3] - 6) * 0.62, cup[2] - 6, (cup[3] - 6) * 0.62), (107, 66, 38))
    fill(im, (cup[0] - 4, cup[1] + 3 + (cup[3] - 6) * 0.25, cup[2] + 8, 3), (226, 170, 40))
    # 위쪽 띠: 시간 · 콤보 · 별 목표
    rx, ry, rw, rh = REGION; h = H * 0.034
    r1 = (rx + 8, ry + 8, rw * 0.62, h); nine(im, 'ui_paper', r1, 3, v.K); text(im, (r1[0] + 10, r1[1] + h / 2), T['ui.shift_time'].format('0:58') + '  ·  ' + T['ui.shift_rush'], FS, True)
    cr = (r1[0] + r1[2] + 6, r1[1] - h * 0.2, rw - r1[2] - 22, h * 1.4); nine(im, 'ui_paper', cr, 3, v.K, (0.35, 0.24, 0.16))
    text(im, (cr[0] + cr[2] / 2, cr[1] + cr[3] / 2), T['ui.shift_combo'].format(5), int(FS * 1.4), True, GOLD, 'mm')
    g = u.SH['starGoals']; gr = (r1[0], r1[1] + h + 4, r1[2], h * 0.85); nine(im, 'ui_paper', gr, 3, 1, (1.0, 0.97, 0.9))
    u.left_fit(im, (gr[0] + 10, gr[1], gr[2] - 20, gr[3]), T['ui.goal_track'].format('★', 0, g['maxMissed'], '☆', 5, g['combo'], '☆', 3, g['perfects']), SMALL)
    # 꾹 버튼 (GameGui.Shift.DrawPourUi)
    b = (rx + rw / 2 - W * 0.3, ry + rh - H * 0.11, W * 0.6, H * 0.08)
    nine(im, 'ui_paper', (b[0] - 2, b[1] - 2, b[2] + 4, b[3] + 4), 3, 2, (0.85, 0.55, 0.3))
    text(im, (b[0] + b[2] / 2, b[1] + b[3] / 2), T['ui.shift_pour_menu'].format(T['menu.coffee']), TITLE, True, INK, 'mm')
    return im


def screen_garden():
    """영업 사이 · 텃밭 쪽으로 내려 본 화면: 차밭 다 익음(말풍선 '!') · 딸기 자라는 중 · 커피나무 다 익음 + 정원/영업 시작."""
    view, S, k = world(lambda layer, r, H1: [], focus_wy=D['plots'][0]['y'], crops=['v6crop_tea_field', 'v6crop_strawberry_patch_s1', 'v6crop_coffee_tree'])
    im = u.base(staff=False); im.paste(view, (int(REGION[0]), int(REGION[1])))
    kb = max(2, round(k))
    for i, ing in ((0, 'ing_tea_leaf'), (2, 'ing_coffee_bean')):
        p = D['plots'][i]; tip = S(p['x'], p['y'] + 26)
        b = spr('Icons', 'bubble'); bw, bh = b.width * kb, b.height * kb
        im.alpha_composite(b.resize((bw, bh), Image.NEAREST), (int(tip[0] - bw / 2), int(tip[1] - bh)))
        ic = spr('Icons', ing); im.alpha_composite(ic.resize((ic.width * kb, ic.height * kb), Image.NEAREST), (int(tip[0] - ic.width * kb / 2), int(tip[1] - bh + kb)))
    rx, ry, rw, rh = REGION
    bb = (rx + rw / 2 - W * 0.17, ry + rh - H * 0.085, W * 0.44, H * 0.06)
    button(im, bb, T['ui.shift_start'].format(5), ORANGE); button(im, (bb[0] - W * 0.25, bb[1], W * 0.22, bb[3]), T['ui.sg'], u.GREEN)
    hr = (bb[0] - W * 0.25, bb[1] - H * 0.045, bb[0] + bb[2] - (bb[0] - W * 0.25), H * 0.038)
    nine(im, 'ui_paper', hr, 3, 1, (0.86, 0.95, 0.8)); u.center_fit(im, (hr[0] + 10, hr[1], hr[2] - 20, hr[3]), T['hint.harvest'], SMALL)
    u.room_buttons(im)
    return im


if __name__ == '__main__':
    shots = [('① 처음 켰을 때', u.screen_first), ('② 영업 전', u.screen_idle), ('③ 영업 중', screen_shift_full), ('④ 결과', u.screen_result),
             ('⑤ 텃밭', screen_garden), ('⑥ 가게 · 가구', u.screen_shop_furniture), ('⑦ 가게 · 직원', lambda: u.shop(3))]
    imgs = []
    for name, f in shots: print(name); imgs.append((name, f()))
    cols = 4; rows = (len(imgs) + cols - 1) // cols; lab = 90
    sheet = Image.new('RGB', (cols * (W + 40) + 40, rows * (H + lab + 40) + 40), (246, 240, 230))
    d = ImageDraw.Draw(sheet)
    for i, (name, im) in enumerate(imgs):
        x = 40 + (i % cols) * (W + 40); y = 40 + (i // cols) * (H + lab + 40)
        d.text((x, y), name, font=F(64, True), fill=(70, 50, 38))
        sheet.paste(im.convert('RGB'), (x, y + lab))
    sheet = sheet.resize((sheet.width * 2 // 5, sheet.height * 2 // 5), Image.LANCZOS)
    sheet.save(OUT); print('ok', OUT, sheet.size)
