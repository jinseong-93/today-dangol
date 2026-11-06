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


def counter(dst, y):
    pad = W * 0.03; area = (pad, y, W - pad * 2, H * 0.14)
    nine(dst, 'ui_wood', area, 6)
    inner = (area[0] + 5 * K, area[1] + 5 * K, area[2] - 10 * K, area[3] - 10 * K)
    railH = inner[3] * 0.42; shelfW = inner[2] * 0.42
    for i, m in enumerate(('menu_latte', 'menu_tea', 'menu_cookie')):
        r = (inner[0] + i * railH * 0.95, inner[1], railH * 0.85, railH); nine(dst, 'ui_paper', r, 3); put_icon(dst, m, r, 0.6)
    sh = (inner[0] + inner[2] - shelfW, inner[1], shelfW, railH); nine(dst, 'ui_paper', sh, 3, K, (1.0, 0.95, 0.8))
    for i, m in enumerate(('menu_coffee', 'menu_fruit_tea')): put_icon(dst, m, (sh[0] + 8 + i * railH, sh[1], railH, railH), 0.6)
    sy = inner[1] + railH + 2 * K; sw = inner[2] / 4
    for i, st in enumerate(('station_coffee', 'station_teapot', 'station_oven', 'station_topping')):
        s = min(sw, inner[3] - railH - 2 * K) * 0.9
        rect = (inner[0] + i * sw + (sw - s) / 2, sy, s, s); dst.alpha_composite(ui('ui_round').resize((int(s), int(s)), Image.NEAREST), (int(rect[0]), int(rect[1]))); put_icon(dst, st, rect, 0.5)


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
        else:
            text(im, (x0 + cw / 2, y0 + ch * 0.12 + s + ch * 0.08), T['ui.notebook_locked_short'].format(600), SMALL, False, (138, 122, 106), 'mm')
    d = (fr[0], fr[1] + fr[3] - detailH, fr[2], detailH); nine(im, 'ui_paper', d, 3, K, (1.0, 0.97, 0.9))
    g = Image.open(R + 'Sprites/Guests/dog_a.png').convert('RGBA'); s = int(detailH - 16)
    im.alpha_composite(g.resize((s, s), Image.NEAREST), (int(d[0] + 8), int(d[1] + 8)))
    tx, lh = d[0] + s + 18, detailH / 4.4
    text(im, (tx, d[1] + 6 + lh / 2), T['guest.dog_a'], FS, True)
    text(im, (tx + 260, d[1] + 6 + lh / 2), T['ui.guest_line'].format(T['aff.3'], T['ui.hearts_max'].format(212)), SMALL)
    text(im, (tx, d[1] + 6 + lh * 1.5), T['ui.notebook_likes'].format('책') + ' · ' + T['theme.forest'], SMALL)
    text(im, (tx, d[1] + 6 + lh * 2.5), T['ui.notebook_visits'].format(34) + ' · ' + T['token.forest'] + ' · ' + T['ui.notebook_photo'], SMALL)
    text(im, (tx, d[1] + 6 + lh * 3.5), '"창가 자리 책장 옆이 제일 좋아"', SMALL, False, (110, 90, 70))
    return im


shots = [screen_play(), screen_shop(), screen_notebook()]
sheet = Image.new('RGBA', (W * 3 + 40, H), (255, 255, 255, 255))
for i, s in enumerate(shots): sheet.paste(s, (i * (W + 20), 0))
sheet.convert('RGB').resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS).save(OUT)
print('ok', OUT)
