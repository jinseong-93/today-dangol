"""UI v4 게임 코드 미리보기 (2026-11-06) — Unity 없이 GameGui의 배치 숫자·실제 그림(ui_pill·ui_round·ui_wood·ui_paper·ui_button·아이콘)·Galmuri 폰트로
1080×1920 화면 세 장을 그린다: ① 장사 화면(알약 HUD·소문 막대·오른쪽 둥근 버튼·카운터) ② 가게 창(조리 기구 탭) ③ 손님 수첩(카드).
카운터 안(주문표·선반·기구)은 대략 모양만. 숫자는 예시.
사용: python3 tools/design/ui_preview_v4.py <out.png>
"""
import json, sys
from PIL import Image, ImageDraw, ImageFont

R = 'Assets/Resources/'
OUT = sys.argv[1]
W, H = 1080, 1920
K = max(2, round(W / 360))                      # PixelSkin.Scale
unit = 12 * max(1, round(H / 720)); FS, SMALL, TITLE = unit, max(12, unit - 12), unit + 12
F = lambda s, b=False: ImageFont.truetype(R + ('Fonts/Galmuri11-Bold.ttf' if b else 'Fonts/Galmuri11.ttf'), s)
INK = (59, 42, 32)
T = {e['key']: e['value'] for e in json.load(open(R + 'Data/texts_ko.json'))['entries']}
ui = lambda n: Image.open(R + f'Sprites/UI/{n}.png').convert('RGBA')
icon = lambda n: Image.open(R + f'Sprites/Icons/{n}.png').convert('RGBA')
ORANGE, WOODL, BROWN, GOLD = (0.95, 0.62, 0.32), (0.80, 0.62, 0.42), (0.55, 0.38, 0.25), (1.0, 0.86, 0.5)


def tint(im, c):
    if c is None: return im
    px = im.load(); out = im.copy(); q = out.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]; q[x, y] = (int(r * c[0]), int(g * c[1]), int(b * c[2]), a)
    return out


def nine(dst, name, rect, sl, k=K, c=None):
    x, y, w, h = [int(round(v)) for v in rect]
    im = tint(ui(name), c); tw, th = im.size
    d = min(sl * k, w // 2, h // 2)
    xs = [(0, sl, 0, d), (sl, tw - sl, d, w - d), (tw - sl, tw, w - d, w)]
    ys = [(0, sl, 0, d), (sl, th - sl, d, h - d), (th - sl, th, h - d, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if dx1 > dx0 and dy1 > dy0:
                dst.alpha_composite(im.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST), (x + dx0, y + dy0))


def text(dst, xy, s, size=FS, bold=False, color=INK, anchor='lm'):
    ImageDraw.Draw(dst).text(xy, s, font=F(size, bold), fill=color, anchor=anchor)


def put_icon(dst, name, box, frac=0.72):
    x, y, w, h = box; im = icon(name)
    k = max(1, int(min(w, h) * frac // im.height))
    im = im.resize((im.width * k, im.height * k), Image.NEAREST)
    dst.alpha_composite(im, (int(x + w / 2 - im.width / 2), int(y + h / 2 - im.height / 2)))


def button(dst, rect, label, c):
    nine(dst, 'ui_button', rect, 5, K, c)
    x, y, w, h = rect; cy = y + (h - 3 * K) / 2
    text(dst, (x + w / 2, cy + K), label, FS, True, (59, 41, 31), 'mm'); text(dst, (x + w / 2, cy), label, FS, True, (255, 255, 255), 'mm')


def pill(dst, rect, ic, label):
    nine(dst, 'ui_pill', rect, 5, max(1, K - 1))
    x, y, w, h = rect; iw = 0
    if ic:
        im = icon(ic); k = max(1, int(h * 0.72 // im.height)); im = im.resize((im.width * k, im.height * k), Image.NEAREST)
        dst.alpha_composite(im, (int(x + h * 0.28), int(y + h / 2 - im.height / 2))); iw = im.width
    text(dst, (x + h * 0.28 + iw + 6, y + h / 2), label, FS, True)


def round_btn(dst, rect, ic, label, c):
    x, y, s, _ = rect
    dst.alpha_composite(tint(ui('ui_round'), c).resize((int(s), int(s)), Image.NEAREST), (int(x), int(y)))
    im = icon(ic); k = max(1, int(s * 0.55 // im.width)); im = im.resize((im.width * k, im.height * k), Image.NEAREST)
    dst.alpha_composite(im, (int(x + s / 2 - im.width / 2), int(y + s * 0.42 - im.height / 2)))
    if label:
        text(dst, (x + s / 2 + 1, y + s + s * 0.2 + 1), label, FS, True, (59, 41, 31), 'mm'); text(dst, (x + s / 2, y + s + s * 0.2), label, FS, True, (255, 255, 255), 'mm')


def fill(dst, rect, c):
    x, y, w, h = rect; ImageDraw.Draw(dst).rectangle([x, y, x + w, y + h], fill=c)


def hud(dst):
    pad, gap = W * 0.025, W * 0.012; h1, y1 = H * 0.04, H * 0.012
    x = pad
    pill(dst, (x, y1, W * 0.26, h1), 'hud_coin', '12,480'); x += W * 0.26 + gap
    pill(dst, (x, y1, W * 0.25, h1), 'hud_atmos', T['ui.atmosphere_chip'].format(86)); x += W * 0.25 + gap
    tw = (W - pad - x - gap * 2) / 3
    for th, n in (('forest', 12), ('ocean', 4), ('retro', 7)): pill(dst, (x, y1, tw, h1), 'token_' + th, str(n)); x += tw + gap
    h2, y2 = H * 0.03, y1 + h1 + H * 0.006
    nine(dst, 'ui_pill', (pad, y2, W - pad * 2, h2), 5, max(1, K - 1))
    lab = T['ui.reputation'].format(372, 600); g = T['ui.guests_now'].format(5, 12)
    d = ImageDraw.Draw(dst); lw = d.textlength(lab, font=F(SMALL)); gw = d.textlength(g, font=F(SMALL))
    text(dst, (pad + h2 * 0.5, y2 + h2 / 2), lab, SMALL)
    bx0, bx1 = pad + h2 * 0.5 + lw + 10, W - pad - h2 * 0.5 - gw - 12
    tr = (bx0, y2 + h2 / 2 - h2 * 0.17, bx1 - bx0, h2 * 0.34)
    fill(dst, tr, (214, 196, 168)); fill(dst, (tr[0], tr[1], tr[2] * 0.47, tr[3]), (237, 140, 107))
    text(dst, (bx1 + 8, y2 + h2 / 2), g, SMALL)


def room(dst, top, bottom):
    L = json.load(open(R + 'Data/sprite_layout.json')); r = next(x for x in L['rooms'] if x['key'] == 'room_td_7x14')
    bg = Image.open(R + 'Sprites/Room/room_td_7x14.png').convert('RGBA')
    atlas = Image.open(R + f"Sprites/Room/{r['treeAtlas']}.png").convert('RGBA'); SH = bg.height
    for p in r['trees']:
        piece = atlas.crop((p['x'], atlas.height - p['y'] - p['h'], p['x'] + p['w'], atlas.height - p['y']))
        bg.alpha_composite(piece, (int(r['pivotX'] + p['wx']), int(SH - r['pivotY'] - p['wy'] - p['h'])))
    for i, (gid, cx, cy) in enumerate((('cat_a', 1, 3), ('dog_b', 4, 3), ('rabbit_a', 2, 6), ('penguin_a', 5, 7), ('owl_c', 3, 10))):
        g = Image.open(R + f'Sprites/Guests/{gid}.png').convert('RGBA')
        bg.alpha_composite(g, (int(r['pivotX'] + cx * 48 + 24 - 24), int(SH - r['pivotY'] + cy * 24 + 12 - 47)))
    view = r['viewW']; x0 = (bg.width - view) / 2
    k = (W * 0.98) / view; hpx = (bottom - top) / k
    crop = bg.crop((int(x0), 0, int(x0 + view), int(hpx))).resize((int(W * 0.98), int(bottom - top)), Image.NEAREST)
    dst.alpha_composite(crop, (int(W * 0.01), int(top)))


MARKS = {}


def fit_text(dst, rect, s_, size, bold=False, color=INK):
    """GameGui.FitLabel: 칸 폭에 맞을 때까지 12px씩 줄임."""
    d = ImageDraw.Draw(dst)
    while size > 12 and d.textlength(s_, font=F(size, bold)) > rect[2]: size -= 12
    text(dst, (rect[0], rect[1] + rect[3] / 2), s_, size, bold, color)


def counter(dst, y, stations=(('station_coffee', 'cook', 'menu_latte', 0.6), ('station_teapot', 'ready', 'menu_tea', 1.0),
                               ('station_oven', 'idle', None, 0), ('station_topping', 'locked', None, 0)),
            tickets=('menu_latte', 'menu_tea', 'menu_cookie', 'menu_coffee'), shelf=('menu_fruit_tea',), staff=('staff_server',)):
    """GameGui.DrawCounter와 같은 배치: 왼쪽 직원 얼굴 줄 · 위 주문표 레일 + 완성 선반 · 아래 조리 기구 4칸."""
    pad = W * 0.03; area = (pad, y, W - pad * 2, H * 0.14)
    nine(dst, 'ui_wood', area, 6)
    inner = (area[0] + 5 * K, area[1] + 5 * K, area[2] - 10 * K, area[3] - 10 * K)
    px = K
    ownerW = inner[3] * 0.34 if staff else 0
    sy = inner[1]
    for sid in staff:
        im = icon(sid); sk = max(1, int(min(ownerW, inner[3] / 3 - px) // max(im.width, im.height)))
        im = im.resize((im.width * sk, im.height * sk), Image.NEAREST); dst.alpha_composite(im, (int(inner[0] + ownerW / 2 - im.width / 2), int(sy))); sy += im.height + px
    gap = 3 * px if ownerW else 0
    right = (inner[0] + ownerW + gap, inner[1], inner[2] - ownerW - gap, inner[3])
    railH = right[3] * 0.42; shelfW = right[2] * 0.42
    rail = (right[0], right[1], right[2] - shelfW - 2 * px, railH)
    MARKS['rail'] = (rail[0] + rail[2] * 0.16, rail[1], rail[2] * 0.84, railH)
    lw = rail[2] * 0.16; text(dst, (rail[0], rail[1] + railH / 2), T['ui.orders'], FS, True)
    size = railH - 2 * px
    for i, m in enumerate(tickets):
        chip = (rail[0] + lw + i * (size + 2 * px), rail[1] + px, size, size)
        if chip[0] + size > rail[0] + rail[2]: break
        nine(dst, 'ui_paper', chip, 3, max(1, px - 1)); put_icon(dst, m, chip, 0.75)
    sh = (right[0] + right[2] - shelfW, right[1], shelfW, railH)
    slw = sh[2] * 0.26; text(dst, (sh[0], sh[1] + railH / 2), T['ui.shelf'], FS, True)
    shelf_r = (sh[0] + slw, sh[1], sh[2] - slw, railH); n = 3; g = 2 * px
    ss = min(shelf_r[3] - 2 * px, (shelf_r[2] - g * (n - 1)) / n)
    fill(dst, (shelf_r[0], shelf_r[1] + px + ss - px, shelf_r[2], 2 * px), (168, 115, 64))
    for i in range(n):
        slot = (shelf_r[0] + i * (ss + g), shelf_r[1] + px, ss, ss - 2 * px)
        if i < len(shelf): nine(dst, 'ui_paper', slot, 3, max(1, px - 1), GOLD); put_icon(dst, shelf[i], slot, 0.75)
        else: dst.alpha_composite(Image.new('RGBA', (int(slot[2] - 2 * px), int(slot[3] - 2 * px)), (0, 0, 0, 30)), (int(slot[0] + px), int(slot[1] + px)))
    st_r = (right[0], right[1] + railH + 2 * px, right[2], right[3] - railH - 2 * px)
    bw = (st_r[2] - 2 * px * 3) / 4
    names = {'station_coffee': 'station.coffee_machine', 'station_teapot': 'station.teapot', 'station_oven': 'station.oven', 'station_topping': 'station.topping'}
    for i, (sic, state, menu, prog) in enumerate(stations):
        box = (st_r[0] + i * (bw + 2 * px), st_r[1], bw, st_r[3])
        nine(dst, 'ui_paper', box, 3, max(1, px - 1), GOLD if state == 'ready' else (0.85, 0.82, 0.78) if state == 'locked' else None)
        im = icon(sic); k = max(1, int(box[3] * 0.6 // im.height)); im = im.resize((im.width * k, im.height * k), Image.NEAREST)
        if state == 'locked': im.putalpha(im.split()[3].point(lambda v: int(v * 0.45)))
        dst.alpha_composite(im, (int(box[0] + 2 * px), int(box[1] + box[3] / 2 - im.height / 2 - px)))
        if state == 'locked':
            lk = icon('lock'); kk = max(1, int(box[3] * 0.32 // lk.height)); lk = lk.resize((lk.width * kk, lk.height * kk), Image.NEAREST)
            dst.alpha_composite(lk, (int(box[0] + 2 * px + im.width - lk.width * 0.7), int(box[1] + px)))
            fit_text(dst, (box[0] + im.width + 3 * px, box[1] + px, box[2] - im.width - 4 * px, box[3] * 0.42), '300', SMALL)
            continue
        tr = (box[0] + im.width + 3 * px, box[1] + px, box[2] - im.width - 4 * px, box[3] * 0.42)
        status = T['ui.shelf_full'] if state == 'ready' else T['ui.cooking'] if state == 'cook' else T[names[sic]]
        fit_text(dst, tr, status, FS if state == 'ready' else SMALL, state == 'ready')
        if menu:
            mi = icon(menu); kk = max(1, int(box[3] * 0.36 // mi.height)); mi = mi.resize((mi.width * kk, mi.height * kk), Image.NEAREST)
            dst.alpha_composite(mi, (int(tr[0]), int(tr[1] + tr[3])))
        bar = (box[0] + 2 * px, box[1] + box[3] - 4 * px, box[2] - 4 * px, 2 * px)
        fill(dst, bar, (219, 204, 184)); fill(dst, (bar[0], bar[1], bar[2] * prog, bar[3]), (115, 191, 102) if state == 'ready' else (242, 158, 82))


def screen_play():
    im = Image.new('RGBA', (W, H), (77, 97, 69, 255))
    top = H * 0.092; ctop = H - H * 0.015 - (0.005 + 0.14) * H
    room(im, top, ctop - H * 0.005); hud(im)
    size, step = W * 0.105, W * 0.105 * 1.5; cx = W * 0.99 - size - 6; cy = top + 6
    for ic, lab, c in (('btn_shop', T['ui.shop'], WOODL), ('btn_book', T['ui.notebook'], WOODL), ('btn_brush', T['ui.decorate'], WOODL), ('btn_home', T['ui.go_home'], WOODL)):
        round_btn(im, (cx, cy, size, size), ic, lab, c); cy += step
    round_btn(im, (cx + size * 0.2, cy, size * 0.6, size * 0.6), 'btn_gear', None, (0.85, 0.83, 0.8))
    counter(im, ctop)
    return im


def frame(im, title):
    ov = Image.new('RGBA', im.size, (0, 0, 0, 115)); im.alpha_composite(ov)
    r = (W * 0.05, H * 0.1, W * 0.9, H * 0.8); nine(im, 'ui_wood', r, 6)
    text(im, (r[0] + W * 0.04, r[1] + H * 0.035), title, TITLE, True)
    button(im, (r[0] + r[2] - W * 0.22, r[1] + H * 0.012, W * 0.18, H * 0.045), T['ui.close'], (0.5, 0.4, 0.35))
    return (r[0] + W * 0.04, r[1] + H * 0.07, r[2] - W * 0.08, r[3] - H * 0.09)


def screen_shop():
    im = screen_play()
    fr = frame(im, f"{T['ui.shop']}   ({T['ui.coins']} 12,480)")
    tabs = ['ui.tab_floor', 'ui.tab_garden', 'ui.tab_stations', 'ui.tab_staff', 'ui.tab_village', 'ui.tab_furniture']
    tabH = H * 0.042; tabW = (fr[2] - 20) / 6
    for i, t in enumerate(tabs): button(im, (fr[0] + i * (tabW + 4), fr[1], tabW, tabH), T[t], ORANGE if i == 2 else WOODL)
    y = fr[1] + tabH + 8; rowH = H * 0.075; bw = W * 0.23; ix = rowH * 0.9
    text(im, (fr[0] + 4, y + H * 0.02), T['ui.sec_stations'], FS); y += H * 0.04
    for st, ic, lv, cost in (('station.coffee_machine', 'station_coffee', 3, '1,200'), ('station.teapot', 'station_teapot', 2, '600'), ('station.oven', 'station_oven', 2, '600'), ('station.topping', 'station_topping', 0, '300')):
        r = (fr[0], y, fr[2] - 20, rowH - 4); nine(im, 'ui_paper', r, 3); put_icon(im, ic, (r[0] + 8, r[1] + 6, ix - 16, r[3] - 12))
        text(im, (r[0] + ix, r[1] + r[3] * 0.27), T[st] + (f'  Lv {lv}' if lv else ''), FS, True)
        sub = f"{cost} {T['ui.coins']}" if lv == 0 else T['ui.station_row'].format(lv, 7 * (lv - 1), 15 * (lv - 1), 1)
        text(im, (r[0] + ix, r[1] + r[3] * 0.74), sub, SMALL)
        button(im, (r[0] + r[2] - bw - W * 0.02, r[1] + r[3] * 0.15, bw, r[3] * 0.7), T['ui.buy_station'] if lv == 0 else cost, ORANGE)
        y += rowH
    return im


def screen_notebook():
    im = screen_play()
    fr = frame(im, f"{T['ui.notebook_title']}   " + T['ui.notebook_met'].format(24, 9))
    y = fr[1]
    text(im, (fr[0], y + H * 0.015), T['ui.reputation'].format(372, 600), SMALL)
    tr = (fr[0] + fr[2] * 0.4, y + H * 0.01, fr[2] * 0.6, H * 0.012); fill(im, tr, (214, 196, 168)); fill(im, (tr[0], tr[1], tr[2] * 0.47, tr[3]), (237, 140, 107))
    y += H * 0.035
    tabW = (fr[2] - 12) / 4; tabH = H * 0.038
    for i, t in enumerate(['ui.notebook_all', 'theme.forest', 'theme.ocean', 'theme.retro']): button(im, (fr[0] + i * (tabW + 4), y, tabW, tabH), T[t], ORANGE if i == 0 else WOODL)
    y += tabH + 6
    guests = [('dog_a', 3, 1.0), ('cat_a', 3, 1.0), ('rabbit_a', 2, 0.55), ('penguin_a', 2, 0.3), ('bear_a', 2, 0.7), ('owl_c', 1, 0.6), ('hedgehog_a', 1, 0.4), ('squirrel_b', 1, 0.2),
              ('cat_b', 1, 0.1), ('dog_c', 0, 0), ('rabbit_c', 0, 0), ('bear_c', 0, 0)]
    cw = (fr[2] - 20 - 18) / 4; ch = cw * 1.12; detailH = H * 0.16
    for i, (gid, lv, p) in enumerate(guests):
        x0, y0 = fr[0] + (i % 4) * (cw + 6), y + (i // 4) * (ch + 6)
        if y0 + ch > fr[1] + fr[3] - detailH - 8: break
        nine(im, 'ui_paper', (x0, y0, cw, ch), 3, K, GOLD if gid == 'dog_a' else (1.0, 0.93, 0.8) if lv >= 3 else None)
        g = Image.open(R + f'Sprites/Guests/{gid}.png').convert('RGBA')
        if lv == 0:
            px = g.load()
            for yy in range(g.height):
                for xx in range(g.width):
                    if px[xx, yy][3]: px[xx, yy] = (110, 96, 88, 255)
        s = int(cw * 0.64); im.alpha_composite(g.resize((s, s), Image.NEAREST), (int(x0 + cw * 0.18), int(y0 + ch * 0.12)))
        if lv:
            fill(im, (x0 + 4, y0 + 4, cw * 0.42, ch * 0.14), [(158, 148, 138), (115, 166, 115), (237, 140, 107)][lv - 1])
            text(im, (x0 + 4 + cw * 0.21, y0 + 4 + ch * 0.07), T[f'aff.short.{lv}'], SMALL, False, (255, 255, 255), 'mm')
            text(im, (x0 + cw / 2, y0 + ch * 0.12 + s + ch * 0.08), T['guest.' + gid].split(' ')[-1], SMALL, False, INK, 'mm')
            bar = (x0 + 6, y0 + ch * 0.12 + s + ch * 0.17, cw - 12, ch * 0.05); fill(im, bar, (219, 204, 184)); fill(im, (bar[0], bar[1], bar[2] * p, bar[3]), (227, 87, 77))
            if gid in ('dog_a', 'rabbit_a', 'bear_a'): fill(im, (x0 + cw - cw * 0.16, y0 + 4, cw * 0.12, cw * 0.12), (227, 77, 69))   # 안 읽은 글
        else:
            text(im, (x0 + cw / 2, y0 + ch * 0.12 + s + ch * 0.08), T['ui.notebook_locked_short'].format(600), SMALL, False, (138, 122, 106), 'mm')
    d = (fr[0], fr[1] + fr[3] - detailH, fr[2], detailH); nine(im, 'ui_paper', d, 3, K, (1.0, 0.97, 0.9))
    g = Image.open(R + 'Sprites/Guests/dog_a.png').convert('RGBA'); s = int(detailH - 16)
    im.alpha_composite(g.resize((s, s), Image.NEAREST), (int(d[0] + 8), int(d[1] + 8)))
    sbw, sbh = W * 0.2, detailH * 0.36
    for k_, (lab, c) in enumerate(((T['ui.story'], WOODL), (T['ui.letter'], ORANGE))):   # 이야기는 읽음, 편지는 새 글(주황)
        button(im, (d[0] + d[2] - sbw - 8, d[1] + detailH * 0.1 + k_ * (sbh + detailH * 0.08), sbw, sbh), lab, c)
    tx, lh = d[0] + s + 18, detailH / 4.4
    twd = d[0] + d[2] - sbw - 8 - tx - 10; lh = (detailH - 12) / 3
    fit_text(im, (tx, d[1] + 6, twd, lh), T['guest.dog_a'] + '  ' + T['aff.short.3'] + ' · ' + T['ui.hearts_max'].format(212), FS, True)
    fit_text(im, (tx, d[1] + 6 + lh, twd, lh), T['ui.notebook_likes'].format('책') + ' · ' + T['theme.forest'], SMALL)
    fit_text(im, (tx, d[1] + 6 + lh * 2, twd, lh), T['ui.notebook_visits'].format(34) + ' · ' + T['ui.notebook_photo'], SMALL)
    return im


# ---------------------------------------------------------------- 꾸미기 · 지도 (2026-11-06 추가)
LAYOUT = json.load(open(R + 'Data/sprite_layout.json'))
PV = {p['id']: p for p in LAYOUT['furniture']}
CONFIG = json.load(open(R + 'Data/config.json'))


def scene(key):
    r = next(x for x in LAYOUT['rooms'] if x['key'] == key)
    bg = Image.open(R + f'Sprites/Room/{key}.png').convert('RGBA')
    return r, bg


def place(bg, r, fid, wx, wy, alpha=1.0):
    """CafeRoomView.Put과 같은 기준: 그림의 (pv.x, 아래에서 pv.y)가 월드 (wx, wy)에 옴."""
    sp = Image.open(R + f'Sprites/Furniture/{fid}.png').convert('RGBA')
    if alpha < 1: sp.putalpha(sp.split()[3].point(lambda v: int(v * alpha)))
    pv = PV.get(fid, {'x': sp.width / 2, 'y': 0})
    X = r['pivotX'] + wx; Y = bg.height - r['pivotY'] - wy
    bg.alpha_composite(sp, (int(round(X - pv['x'])), int(round(Y - (sp.height - pv['y'])))))


cellc = lambda x, y: (x * 48 + 24, -(y * 24 + 12))


def trees(bg, r):
    atlas = Image.open(R + f"Sprites/Room/{r['treeAtlas']}.png").convert('RGBA')
    for p in r['trees']:
        piece = atlas.crop((p['x'], atlas.height - p['y'] - p['h'], p['x'] + p['w'], atlas.height - p['y']))
        bg.alpha_composite(piece, (int(r['pivotX'] + p['wx']), int(bg.height - r['pivotY'] - p['wy'] - p['h'])))


def mark(bg, r, cell, c):
    """칸 표시 (HintTint 초록 / SelectTint 노랑)."""
    x, y = cell; X = r['pivotX'] + x * 48; Y = bg.height - r['pivotY'] + y * 24
    ov = Image.new('RGBA', (48, 24), c); bg.alpha_composite(ov, (int(X), int(Y)))


def blit_view(dst, bg, r, top, bottom, zoom=1.0, cx=None, cy=None):
    """가운데 띠 폭(viewW)에 맞춘 배율 × zoom으로 장면을 방 영역에 (cx, cy = 그림 좌표 가운데, 없으면 맨 위)."""
    region_w, region_h = W * 0.98, bottom - top
    k = region_w / r['viewW'] * zoom
    vw, vh = region_w / k, region_h / k
    cx = bg.width / 2 if cx is None else cx
    x0 = cx - vw / 2; y0 = 0 if cy is None else cy - vh / 2
    x0 = max(0, min(bg.width - vw, x0)) if vw <= bg.width else (bg.width - vw) / 2
    y0 = max(0, min(bg.height - vh, y0)) if vh <= bg.height else (bg.height - vh) / 2
    canvas = Image.new('RGBA', (int(vw) + 1, int(vh) + 1), (77, 97, 69, 255))
    canvas.alpha_composite(bg.crop((int(max(0, x0)), int(max(0, y0)), int(min(bg.width, x0 + vw)), int(min(bg.height, y0 + vh)))), (int(max(0, -x0)), int(max(0, -y0))))
    dst.alpha_composite(canvas.resize((int(region_w), int(region_h)), Image.NEAREST), (int(W * 0.01), int(top)))
    return lambda sx, sy: (W * 0.01 + (sx - x0) * k, top + (sy - y0) * k)   # 그림 좌표 → 화면


def screen_decorate():
    im = Image.new('RGBA', (W, H), (77, 97, 69, 255))
    r, bg = scene('room_td_7x14')
    # 놓인 가구 (깊이 순): 러그 → 뒤 → 앞
    place(bg, r, 'check_rug', *cellc(3, 9))
    for wid, x in (('small_window_W', 1), ('menu_board_W', 3), ('wall_clock_W', 5)): place(bg, r, wid, x * 48 + 24, 0)
    items = [('monstera', 0, 1), ('bookshelf', 6, 1), ('basic_chair_py', 1, 3), ('basic_chair_py', 2, 3), ('table_wide', 1, 4),
             ('basic_chair_py', 4, 3), ('basic_chair_py', 5, 3), ('table_wide', 4, 4), ('fireplace', 6, 8), ('wildflower', 0, 8),
             ('basic_chair_py', 2, 10), ('table', 2, 11), ('gramophone', 5, 12)]
    sel = (0, 8)
    mark(bg, r, sel, (255, 217, 51, 140))
    for c in ((3, 11), (1, 11), (2, 12)): mark(bg, r, c, (115, 217, 115, 102))     # 의자를 고르면 테이블 옆 빈 칸이 초록
    for fid, x, y in sorted(items, key=lambda t: t[2]): place(bg, r, fid, *cellc(x, y))
    trees(bg, r)
    for gid, x, y in (('cat_a', 1, 3), ('dog_b', 5, 3)):
        g = Image.open(R + f'Sprites/Guests/{gid}.png').convert('RGBA'); cx, cy = cellc(x, y)
        bg.alpha_composite(g, (int(r['pivotX'] + cx - 24), int(bg.height - r['pivotY'] - cy - 47 - 12)))
    top = H * 0.092
    bartop = H - H * 0.015 - (0.075 + 0.005) * H
    ctop = bartop - (0.005 + 0.045) * H                              # 꾸미기 중엔 카운터가 한 줄로 접힘
    blit_view(im, bg, r, top, ctop - H * 0.005)
    hud(im)
    # 꾸미기 도구 줄 + 오른쪽 둥근 버튼 (꾸미기 = 금색 '완료')
    bh, pad = H * 0.036, 6; size = W * 0.105; cx = W * 0.99 - size - pad
    x = W * 0.01 + pad; w = (cx - pad - x - 16) / 5
    for i, (key, c) in enumerate((('ui.flip', BROWN), ('ui.undo', BROWN), ('ui.photo', BROWN), ('ui.interior', BROWN), ('ui.decorate_done', ORANGE))):
        button(im, (x + i * (w + 4), top + pad, w, bh), T[key], c)
    cy = top + pad + bh + 10
    for ic, lab, c in (('btn_shop', T['ui.shop'], WOODL), ('btn_book', T['ui.notebook'], WOODL), ('btn_brush', T['ui.decorate_done'], ORANGE), ('btn_home', T['ui.go_home'], WOODL)):
        round_btn(im, (cx, cy, size, size), ic, lab, c); cy += size * 1.5
    round_btn(im, (cx + size * 0.2, cy, size * 0.6, size * 0.6), 'btn_gear', None, (0.85, 0.83, 0.8))
    # 정보 카드 (고른 가구) + 카운터 + 가구 바
    card = (W * 0.03, ctop - (0.005 + 0.064) * H, W * 0.94, 0.064 * H)
    nine(im, 'ui_paper', card, 3)
    bw, bh2 = W * 0.2, min(card[3] - 10, H * 0.036)
    text(im, (card[0] + 10, card[1] + card[3] * 0.32), T['furn.wildflower'] + '  ' + T['ui.atmosphere_kind'].format(2), FS, True)
    text(im, (card[0] + 10, card[1] + card[3] * 0.72), T['ui.decorate_tip'], SMALL)
    button(im, (card[0] + card[2] - bw - 6, card[1] + card[3] / 2 - bh2 / 2, bw, bh2), T.get('ui.recall', '회수'), WOODL)
    folded(im, ctop)
    barH = H * 0.075; bar = (W * 0.03, bartop, W * 0.94, barH); nine(im, 'ui_wood', bar, 6)
    aw = W * 0.075; wk = 5 * K
    button(im, (bar[0] + wk, bar[1] + wk, aw - wk, barH - wk * 2), '◀', WOODL)
    button(im, (bar[0] + bar[2] - aw, bar[1] + wk, aw - wk, barH - wk * 2), '▶', WOODL)
    sw = (bar[2] - aw * 2) / 5
    for k, (fid, badge, foc) in enumerate((('basic_chair', '×2', True), ('table_set2', '180', False), ('monstera', '140', False), ('bookshelf', '140', False), ('wildflower', '140', False))):
        slot = (bar[0] + aw + k * sw + 4, bar[1] + wk, sw - 8, barH - wk * 2)
        nine(im, 'ui_paper', slot, 3, K, GOLD if foc else None)
        fid_img = 'table_wide' if fid == 'table_set2' else ('basic_chair_py' if fid == 'basic_chair' else fid)
        sp = Image.open(R + f'Sprites/Furniture/{fid_img}.png').convert('RGBA'); bb = sp.getbbox(); sp = sp.crop(bb)
        kk = max(1, int(min((slot[2] - 8) / sp.width, slot[3] * 0.6 / sp.height))); sp = sp.resize((sp.width * kk, sp.height * kk), Image.NEAREST)
        im.alpha_composite(sp, (int(slot[0] + slot[2] / 2 - sp.width / 2), int(slot[1] + slot[3] * 0.68 - sp.height)))
        text(im, (slot[0] + slot[2] / 2, slot[1] + slot[3] * 0.85), badge, SMALL, False, INK, 'mm')
    return im


def screen_map():
    im = Image.new('RGBA', (W, H), (77, 97, 69, 255))
    r, bg = scene('room_td_7x18')
    built = 4; projects = CONFIG['village']['projects']
    items = []
    for i, (p, pos) in enumerate(zip(projects, r['village'])):
        items.append((pos['y'], 'v_' + p['id'] + ('' if i < built else '_ghost'), pos['x'], pos['y'], 1.0 if i < built else (0.95 if i == built else 0.7)))
    OPEN = {'workshop', 'staff_office', 'owner_house', 'farm_shed'}
    for fp in r['facilities']:
        items.append((fp['y'], 'f_' + fp['id'] + ('' if fp['id'] in OPEN else '_ghost'), fp['x'], fp['y'], 1.0 if fp['id'] in OPEN else 0.85))
    for _, fid, x, y, a in sorted(items, key=lambda t: -t[0]): place(bg, r, fid, x, y, a)
    trees(bg, r)
    top = H * 0.092; ctop = H - H * 0.015 - (0.005 + 0.045) * H      # 정원을 보면 카운터가 한 줄로 접힘
    zoom = max(0.45, min((W * 0.98) / (bg.width * (W * 0.98) / r['viewW']), 0.6)) / 1.0
    to_screen = blit_view(im, bg, r, top, ctop - H * 0.005, zoom=0.485 / 0.485 * (r['viewW'] / bg.width), cx=bg.width / 2, cy=bg.height * 0.52)
    for fp in r['facilities']:                                         # 이름표 (DrawFacilityLabels)
        sx, sy = r['pivotX'] + fp['x'], bg.height - r['pivotY'] - (fp['y'] - 8)
        gx, gy = to_screen(sx, sy)
        if not (0 <= gx < W and top <= gy < ctop): continue
        o = fp['id'] in OPEN
        name = T['facility.' + fp['id']]
        lab = name if o else T['ui.facility_locked'].format(name, T['unlock_short.guestStage'].format(600))
        d = ImageDraw.Draw(im); tw = d.textlength(lab, font=F(SMALL, o))
        lx = max(4, min(W - tw - 20, gx - tw / 2 - 8))
        nine(im, 'ui_paper', (lx, gy + 2, tw + 16, SMALL + 14), 3, K, GOLD if o else (0.75, 0.75, 0.72))
        text(im, (lx + 8 + tw / 2, gy + 9 + SMALL / 2), lab, SMALL, o, INK, 'mm')
    hud(im)
    # 지도를 줄이면 둥근 버튼이 작고 반투명, 이름 숨김 (DrawRoomButtons: u = (1 - 배율) / 0.4)
    u = min(1.0, max(0.0, (1 - 0.485) / 0.4))
    size = W * 0.105 * (1 - 0.3 * u); step = size * (1.5 - 0.35 * u); cx = W * 0.99 - size - 6; cy = top + 6
    layer = Image.new('RGBA', im.size, (0, 0, 0, 0))
    for ic in ('btn_shop', 'btn_book', 'btn_brush', 'btn_home'):
        round_btn(layer, (cx, cy, size, size), ic, None, WOODL); cy += step
    round_btn(layer, (cx + size * 0.2, cy, size * 0.6, size * 0.6), 'btn_gear', None, (0.85, 0.83, 0.8))
    a = 1 - 0.45 * u
    layer.putalpha(layer.split()[3].point(lambda v: int(v * a)))
    im.alpha_composite(layer)
    folded(im, ctop)
    return im


def folded(im, ctop):
    area = (W * 0.03, ctop, W * 0.94, H * 0.045); nine(im, 'ui_wood', area, 6)
    inner = (area[0] + 5 * K, area[1] + 5 * K, area[2] - 10 * K, area[3] - 10 * K)
    text(im, (inner[0] + 8, inner[1] + inner[3] / 2), T['ui.counter_folded'].format(2, 1), FS, True)
    bw = inner[2] * 0.3; button(im, (inner[0] + inner[2] - bw, inner[1] + 2, bw, inner[3] - 4), T['ui.counter_open'], WOODL)


def screen_roastery():
    im = screen_play()
    fr = frame(im, f"{T['ui.roastery_title']}   ({T['ui.coins']} 12,480)")
    cfg = CONFIG['beans']; grade = 1; rowH = H * 0.07; y = fr[1] + 8
    G = lambda g: T[cfg['gradeNameKeys'][g]]
    r = (fr[0], y, fr[2], rowH); nine(im, 'ui_paper', r, 3, K, GOLD); put_icon(im, 'menu_coffee', (r[0] + 8, r[1] + 6, rowH - 12, rowH - 12))
    text(im, (r[0] + rowH + 4, r[1] + rowH / 2), T['ui.bean_now'].format(G(grade), 12 * grade), FS)
    y += rowH + 8; n = len(cfg['costs']); cw = (fr[2] - 8 * n) / (n + 1)
    for g in range(n + 1):
        c = (fr[0] + g * (cw + 8), y, cw, rowH * 0.9); nine(im, 'ui_paper', c, 3, K, GOLD if g <= grade else (0.8, 0.78, 0.74))
        text(im, (c[0] + c[2] / 2, c[1] + c[3] / 2), str(g), FS, True, INK, 'mm')
    y += rowH + 8
    nr = (fr[0], y, fr[2], rowH); nine(im, 'ui_paper', nr, 3)
    text(im, (nr[0] + 12, nr[1] + nr[3] * 0.27), T['ui.bean_next'].format(G(grade + 1), 12 * (grade + 1)), FS)
    text(im, (nr[0] + 12, nr[1] + nr[3] * 0.74), T['ui.premium_cost'].format(f"{cfg['costs'][grade]:,}", cfg['tokenCosts'][grade], T['token.retro']), SMALL)
    button(im, (nr[0] + nr[2] - W * 0.25, nr[1] + nr[3] * 0.15, W * 0.22, nr[3] * 0.7), T['ui.bean_up'], ORANGE)
    return im


def screen_farm():
    im = screen_play()
    fr = frame(im, T['ui.farm_title'])
    rowH = H * 0.065; y = fr[1] + 8
    stock = {'strawberry': 7, 'tea_leaf': 0, 'coffee_bean': 3, 'flour': 12}
    menus = {m['id']: T[m['nameKey']] for m in json.load(open(R + 'Data/menus.json'))['menus']}
    for ing in CONFIG['garden']['ingredients']:
        n = stock[ing['id']]
        r = (fr[0], y, fr[2], rowH); nine(im, 'ui_paper', r, 3, K, GOLD if n else (0.85, 0.83, 0.78)); put_icon(im, ing['icon'], (r[0] + 8, r[1] + 6, rowH - 12, rowH - 12))
        text(im, (r[0] + rowH + 4, r[1] + rowH * 0.27), T['ui.farm_stock'].format(T[ing['nameKey']], n), FS)
        fit_text(im, (r[0] + rowH + 4, r[1] + rowH * 0.5, r[2] - rowH - 8, rowH * 0.5), T['ui.farm_menus'].format(T[ing['nameKey']], ', '.join(menus[m] for m in ing['menus'])), SMALL)
        y += rowH + 6
    button(im, (fr[0] + fr[2] / 2 - W * 0.2, y + 12, W * 0.4, H * 0.05), T['ui.farm_go'], ORANGE)
    return im


def screen_garden():
    """정원을 보는 화면: 카운터 접힘 + 놓인 정원 가구(딸기밭)를 누른 정보 카드."""
    im = Image.new('RGBA', (W, H), (77, 97, 69, 255))
    r, bg = scene('room_td_7x14')
    plots = r['plots']
    for i, gid in enumerate(('strawberry_patch', 'camp_tent', 'swing_tree', 'wheat_field')):
        place(bg, r, gid, plots[i]['x'], plots[i]['y'])
    trees(bg, r)
    top = H * 0.092; ctop = H - H * 0.015 - (0.005 + 0.045) * H
    mid = bg.height - r['pivotY'] - (plots[0]['y'] + plots[3]['y']) / 2
    blit_view(im, bg, r, top, ctop - H * 0.005, cy=mid)
    hud(im)
    size = W * 0.105; cx = W * 0.99 - size - 6; cy = top + 6
    for ic, lab in (('btn_shop', T['ui.shop']), ('btn_book', T['ui.notebook']), ('btn_brush', T['ui.decorate']), ('btn_home', T['ui.go_home'])):
        round_btn(im, (cx, cy, size, size), ic, lab, WOODL); cy += size * 1.5
    card = (W * 0.03, ctop - (0.005 + 0.064) * H, W * 0.94, 0.064 * H); nine(im, 'ui_paper', card, 3)
    bw, bh = W * 0.2, min(card[3] - 10, H * 0.036)
    b2 = (card[0] + card[2] - bw - 6, card[1] + card[3] / 2 - bh / 2, bw, bh); b1 = (b2[0] - bw - 6, b2[1], bw, bh)
    tw = b1[0] - card[0] - 14
    fit_text(im, (card[0] + 10, card[1] + 2, tw, card[3] * 0.5), T['furn.strawberry_patch'] + '  ' + T['ui.crop_ripe'], FS, True)
    fit_text(im, (card[0] + 10, card[1] + card[3] * 0.5, tw, card[3] * 0.5), T['ui.plot_level'].format(2) + ' · ' + T['ui.plot_cost'].format('1,500', 150, T['token.forest']), SMALL)
    button(im, b1, T['ui.harvest'], ORANGE); button(im, b2, T['ui.recall'], WOODL)
    folded(im, ctop)
    return im


def screen_home():
    im = Image.new('RGBA', (W, H), (77, 97, 69, 255))
    r, bg = scene('home_td')
    for fid, x, y in (('white_rug', 3, 4), ('bookshelf', 0, 1), ('basic_chair_py', 2, 3), ('table', 2, 4), ('fireplace', 6, 1), ('monstera', 6, 5)):
        place(bg, r, fid, *cellc(x, y))
    trees(bg, r)
    top = H * 0.092; bartop = H - H * 0.015 - (0.075 + 0.005) * H; ctop = bartop - (0.005 + 0.045) * H
    region_w = W * 0.98; hh = ctop - H * 0.005 - top
    k = max(region_w / bg.width, hh / bg.height)                          # 짧은 그림은 높이에 맞춰 꽉 (CafeRoomView.PlaceCamera)
    vw = region_w / k; x0 = (bg.width - vw) / 2
    crop = bg.crop((int(x0), 0, int(x0 + vw), int(hh / k))).resize((int(region_w), int(hh)), Image.NEAREST)
    im.alpha_composite(crop, (int(W * 0.01), int(top)))
    hud(im)
    size = W * 0.105; cx = W * 0.99 - size - 6; cy = top + 6
    for ic, lab, c in (('btn_shop', T['ui.shop'], WOODL), ('btn_book', T['ui.notebook'], WOODL), ('btn_brush', T['ui.decorate'], WOODL), ('menu_coffee', T['ui.go_cafe'], ORANGE)):
        round_btn(im, (cx, cy, size, size), ic, lab, c); cy += size * 1.5
    card = (W * 0.03, ctop - (0.005 + 0.064) * H, W * 0.94, 0.064 * H); nine(im, 'ui_paper', card, 3)
    fit_text(im, (card[0] + 10, card[1] + 2, card[2] - 20, card[3] * 0.5), T['ui.home_tip'], FS, True)
    fit_text(im, (card[0] + 10, card[1] + card[3] * 0.5, card[2] - 20, card[3] * 0.5), T['ui.cozy_chip'].format(42) + ' · ' + T['ui.cozy_effect'].format('0.7'), SMALL)
    folded(im, ctop)
    barH = H * 0.075; bar = (W * 0.03, bartop, W * 0.94, barH); nine(im, 'ui_wood', bar, 6)
    aw = W * 0.075; wk = 5 * K
    button(im, (bar[0] + wk, bar[1] + wk, aw - wk, barH - wk * 2), '◀', WOODL); button(im, (bar[0] + bar[2] - aw, bar[1] + wk, aw - wk, barH - wk * 2), '▶', WOODL)
    sw = (bar[2] - aw * 2) / 5
    for kk_, (fid, badge) in enumerate((('white_rug', '60'), ('bookshelf', '×1'), ('fireplace', '300'), ('monstera', '140'), ('wildflower', '140'))):
        slot = (bar[0] + aw + kk_ * sw + 4, bar[1] + wk, sw - 8, barH - wk * 2); nine(im, 'ui_paper', slot, 3)
        sp = Image.open(R + f'Sprites/Furniture/{fid}.png').convert('RGBA'); sp = sp.crop(sp.getbbox())
        q = max(1, int(min((slot[2] - 8) / sp.width, slot[3] * 0.6 / sp.height))); sp = sp.resize((sp.width * q, sp.height * q), Image.NEAREST)
        im.alpha_composite(sp, (int(slot[0] + slot[2] / 2 - sp.width / 2), int(slot[1] + slot[3] * 0.68 - sp.height)))
        text(im, (slot[0] + slot[2] / 2, slot[1] + slot[3] * 0.85), badge, SMALL, False, INK, 'mm')
    return im


def guide(im, key, target):
    """GameGui.DrawGuide: 빨간 화살표 + 크고 굵은 말풍선. 오른쪽 버튼 줄이면 왼쪽에서 오른쪽을 가리킴."""
    txt = T[key]; d = ImageDraw.Draw(im); tw = d.textlength(txt, font=F(FS, True))
    bw, bh = min(W * 0.92, tw + 32), FS + 22
    aw = max(32, int(H * 0.05 // 16) * 16)
    tx, ty, tw_, th = target
    side = tx + tw_ / 2 > W * 0.75
    arr = icon('guide_arrow_r' if side else 'guide_arrow').resize((aw, aw), Image.NEAREST)
    if side:
        ax, ay = tx - aw - 4, ty + th / 2 - aw / 2; bx, by = max(8, ax - bw - 4), ty + th / 2 - bh / 2
    else:
        ax, ay = tx + tw_ / 2 - aw / 2, ty - aw; bx, by = max(8, min(W - bw - 8, tx + tw_ / 2 - bw / 2)), ay - bh - 4
    im.alpha_composite(arr, (int(ax), int(ay)))
    nine(im, 'ui_paper', (bx, by, bw, bh), 3, K, (1.0, 0.93, 0.8))
    text(im, (bx + 16, by + bh / 2), txt, FS, True)


def screen_guide_ticket():
    im = screen_play(); guide(im, 'guide.tap_ticket', MARKS['rail']); return im


def screen_guide_decorate():
    im = screen_play()
    size = W * 0.105; cx = W * 0.99 - size - 6; top = H * 0.092
    guide(im, 'guide.decorate', (cx, top + 6 + size * 1.5 * 2, size, size)); return im


def screen_story(gid, lv):
    im = screen_play()
    letter = lv >= 3; name = T['guest.' + gid]
    fr = frame(im, (T['ui.letter_title'] if letter else T['ui.story_title']).format(name))
    pic = int(min(fr[2] * 0.42, fr[3] * 0.3))
    g = Image.open(R + f'Sprites/Guests/{gid}.png').convert('RGBA').resize((pic, pic), Image.NEAREST)
    im.alpha_composite(g, (int(fr[0] + fr[2] / 2 - pic / 2), int(fr[1] + 6)))
    d = ImageDraw.Draw(im); font = F(FS); words = T[f'story.{gid}.{lv}'].split(' '); lines, cur = [], ''
    for w_ in words:                                                        # 줄바꿈 (GUI wordWrap 흉내)
        t_ = (cur + ' ' + w_).strip()
        if d.textlength(t_, font=font) > fr[2] - 12 - 40: lines.append(cur); cur = w_
        else: cur = t_
    lines.append(cur)
    paper = (fr[0] + 6, fr[1] + pic + 20, fr[2] - 12, min(fr[3] - pic - 20 - H * 0.08, len(lines) * FS * 1.35 + 40))   # 글 길이에 맞춤
    nine(im, 'ui_paper', paper, 3, K, (1.0, 0.95, 0.86) if letter else None)
    for i_, ln in enumerate(lines): d.text((paper[0] + 20, paper[1] + 18 + i_ * FS * 1.35), ln, font=font, fill=INK)
    button(im, (fr[0] + fr[2] / 2 - W * 0.18, paper[1] + paper[3] + H * 0.02, W * 0.36, H * 0.05), T['ui.story_back'], WOODL)
    return im


if __name__ == '__main__':
    groups = [[screen_play, screen_shop, screen_notebook]]
    outs = [OUT]
    if len(sys.argv) > 2: groups.append([screen_decorate, screen_map]); outs.append(sys.argv[2])
    if len(sys.argv) > 3: groups.append([screen_roastery, screen_farm, screen_garden, screen_home]); outs.append(sys.argv[3])
    if len(sys.argv) > 4: groups.append([screen_guide_ticket, screen_guide_decorate]); outs.append(sys.argv[4])
    if len(sys.argv) > 5: groups.append([screen_notebook, lambda: screen_story('dog_c', 2), lambda: screen_story('dog_a', 3)]); outs.append(sys.argv[5])
    for fns, path in zip(groups, outs):
        shots = [fn() for fn in fns]
        sheet = Image.new('RGBA', (W * len(shots) + 20 * (len(shots) - 1), H), (255, 255, 255, 255))
        for i, s_ in enumerate(shots): sheet.paste(s_, (i * (W + 20), 0))
        sheet.convert('RGB').resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS).save(path)
        print('ok', path)
