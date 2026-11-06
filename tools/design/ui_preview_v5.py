"""UI v5 목업 (2026-11-06, 방향 v4 초안 — 꾸미기 중심 · 도트 유지 + UI만 새로).
지금 방·가구·손님 그림과 UI 그림(ui_wood·ui_paper·ui_round·ui_button)·Galmuri 폰트로 1080×1920 세 장:
 ① 장사 — 방이 화면 대부분, 위 나무 띠 하나(코인·재료), 아래 버튼 3개. 손님 머리 위 '바라는 것'만.
 ② 꾸미기 — 아래에서 올라오는 가구 서랍(종류 탭 + 칸), 고른 가구 옆 [돌리기]·[회수], 끌기 미리보기.
 ③ 손님 카드 — 손님을 누르면 아래에서 올라오는 종이 한 장(하트·좋아하는 것·오늘 바라는 것).
게임 코드가 아니라 방향을 고르기 위한 그림. 숫자는 예시.
사용: python3 tools/design/ui_preview_v5.py <out.png>
"""
import sys
from PIL import Image, ImageDraw
import ui_preview_v4 as v4
from ui_preview_v4 import (W, H, K, FS, SMALL, R, T, INK, ORANGE, WOODL, BROWN, GOLD, nine, text, ui, icon, tint,
                           scene, place, cellc, trees, mark, blit_view, F)

BG = (77, 97, 69, 255)
TOP_H = H * 0.058            # 위 나무 띠
DOCK_H = H * 0.092           # 아래 버튼 받침
CREAM = (255, 246, 228)
SHADOW = (59, 41, 31)


def outlined(dst, xy, s, size, color=(255, 255, 255), anchor='mm'):
    x, y = xy
    for dx, dy in ((-2, 0), (2, 0), (0, -2), (0, 2), (-2, -2), (2, 2), (-2, 2), (2, -2)):
        text(dst, (x + dx, y + dy), s, size, True, SHADOW, anchor)
    text(dst, xy, s, size, True, color, anchor)


def sprite(name, folder='Furniture'):
    return Image.open(R + f'Sprites/{folder}/{name}.png').convert('RGBA')


def scaled(im, k):
    return im.resize((im.width * k, im.height * k), Image.NEAREST)


# ---------------------------------------------------------------- 공통: 위 띠 · 아래 받침

def top_bar(im):
    bar = (0, 0, W, TOP_H)
    nine(im, 'ui_wood', bar, 6, K, (0.86, 0.70, 0.52))
    pad = W * 0.03; cy = TOP_H / 2 + K
    chips = (('hud_coin', '12,480'), ('token_forest', '12'), ('token_ocean', '4'), ('token_retro', '7'))
    x = pad; d = ImageDraw.Draw(im)
    for ic, val in chips:
        h = TOP_H * 0.62
        w = h * 0.36 + h * 0.7 + 8 + d.textlength(val, font=F(FS, True)) + h * 0.3   # 숫자 길이에 맞춤
        nine(im, 'ui_paper', (x, cy - h / 2, w, h), 3, K)
        g = icon(ic); k = max(1, int(h * 0.7 // g.height)); g = scaled(g, k)
        im.alpha_composite(g, (int(x + h * 0.18), int(cy - g.height / 2)))
        text(im, (x + h * 0.18 + g.width + 8, cy), val, FS, True)
        x += w + W * 0.015
    # 남는 자리: 단골 진행 (하트 + 막대 + 7/24)
    gs = TOP_H * 0.62; bx1 = W - pad - gs - 16
    if bx1 - x > 160:
        h = TOP_H * 0.62; nine(im, 'ui_paper', (x, cy - h / 2, bx1 - x, h), 3, K)
        hg = scaled(icon('react_heart'), max(1, int(h * 0.6 // 16))); im.alpha_composite(hg, (int(x + 10), int(cy - hg.height / 2)))
        lab = '단골 7/24'; lw = d.textlength(lab, font=F(SMALL, True))
        text(im, (bx1 - 12 - lw, cy), lab, SMALL, True)
        tx0 = x + 10 + hg.width + 8; tx1 = bx1 - 24 - lw
        if tx1 - tx0 > 20:
            d.rectangle([tx0, cy - 6, tx1, cy + 6], fill=(214, 196, 168)); d.rectangle([tx0, cy - 6, tx0 + (tx1 - tx0) * 0.3, cy + 6], fill=(237, 140, 107))
    # 오른쪽 끝: 설정(작은 톱니, 다른 버튼과 같은 나무 원)
    rnd = scaled(tint(ui('ui_round'), WOODL), max(1, int(gs // 20)))
    im.alpha_composite(rnd, (int(W - pad - rnd.width), int(cy - rnd.height / 2)))
    g = scaled(icon('btn_gear'), max(1, int(rnd.width * 0.55 // 16)))
    im.alpha_composite(g, (int(W - pad - rnd.width / 2 - g.width / 2), int(cy - g.height / 2 - 2)))


def dock(im, active=None):
    y = H - DOCK_H
    nine(im, 'ui_wood', (0, y, W, DOCK_H), 6, K, (0.86, 0.70, 0.52))
    btns = (('btn_book', '손님'), ('btn_brush', '꾸미기'), ('btn_shop', '가게'))
    gap = W / len(btns)
    for i, (ic, lab) in enumerate(btns):
        big = ic == 'btn_brush'
        s = DOCK_H * (0.78 if big else 0.58)
        cx = gap * (i + 0.5); by = y + DOCK_H * (0.04 if big else 0.14) - (DOCK_H * 0.22 if big else 0)
        c = ORANGE if (big or active == ic) else WOODL
        rnd = tint(ui('ui_round'), c); kk = max(1, int(s // rnd.width)); rnd = scaled(rnd, kk)
        im.alpha_composite(rnd, (int(cx - rnd.width / 2), int(by)))
        g = icon(ic); k = max(1, int(rnd.width * 0.66 // g.width)); g = scaled(g, k)
        im.alpha_composite(g, (int(cx - g.width / 2), int(by + rnd.height * 0.44 - g.height / 2)))
        outlined(im, (cx, by + rnd.height + DOCK_H * 0.08), lab, FS)


def bubble(im, tip, ic, k, ok=False, ready=False):
    """손님 머리 위 말풍선 (DrawIconBubble과 같은 그림). ready = 지금 건넬 수 있음 → 금색 테두리 + 반짝."""
    b = scaled(icon('bubble'), k)
    x, y = int(tip[0] - b.width / 2), int(tip[1] - b.height)
    if ready:
        a = b.split()[3]; glow = Image.new('RGBA', b.size, (255, 206, 70, 255)); glow.putalpha(a)
        for dx in range(-2 * k, 2 * k + 1, k):
            for dy in range(-2 * k, 2 * k + 1, k):
                if dx or dy: im.alpha_composite(glow, (x + dx, y + dy))
        sp_ = Image.new('RGBA', (3 * k, 3 * k), (255, 236, 150, 255))              # 반짝 (도트 네모 둘)
        im.alpha_composite(sp_, (x + b.width + k, y - k)); im.alpha_composite(sp_, (x - 3 * k, y + b.height // 2))
    im.alpha_composite(b, (x, y))
    g = icon(ic); g = scaled(g, k) if g.width * k <= b.width else g
    im.alpha_composite(g, (int(tip[0] - g.width / 2), y + k))
    if ok:
        h = scaled(icon('react_heart'), max(1, k - 1))
        im.alpha_composite(h, (x + b.width - h.width // 2, y - h.height // 3))
    return (x, y, b.width, b.height)


# ---------------------------------------------------------------- 장면

FURN = [('monstera', 0, 1), ('bookshelf', 6, 1),
        ('basic_chair_py', 1, 3), ('basic_chair_py', 2, 3), ('table_wide', 1, 4),
        ('basic_chair_py', 4, 3), ('basic_chair_py', 5, 3), ('table_wide', 4, 4),
        ('beanbag', 5, 7), ('gramophone', 6, 6), ('fireplace', 6, 9), ('wildflower', 0, 8),
        ('basic_chair_mx', 3, 10), ('table', 2, 10), ('basic_chair_px', 1, 10), ('magazine_rack', 0, 11), ('flower_vase', 4, 12)]


def cafe_scene(extra=(), ghost=None, sel=None, guests=(), owner=None):
    """guests: (gid, x, y, view, dx, dy, flip). 가구와 같은 깊이 순서(손님은 같은 줄 가구 뒤, 다음 줄 앞)로 그림. 머리 위 좌표 목록도 돌려줌."""
    r, bg = scene('room_td_7x14')
    for wid, x in (('small_window_W', 1), ('menu_board_W', 3), ('wall_clock_W', 5)): place(bg, r, wid, x * 48 + 24, 0)
    if sel: mark(bg, r, sel, (255, 217, 51, 150))
    items = [(y, 0, ('f', fid, x, y)) for fid, x, y in list(FURN) + list(extra)]
    items += [(g[2] + 0.5, 1, ('g',) + tuple(g)) for g in guests]
    if owner: items.append((owner[1] + 0.5, 1, ('o', owner[0], owner[1])))
    heads = {}
    for _, _, it in sorted(items, key=lambda t: (t[0], t[1])):
        if it[0] == 'f':
            _, fid, x, y = it
            a = 0.35 if ghost and (x, y) == ghost[0] else 1.0
            place(bg, r, fid, *cellc(x, y), alpha=a)
            if ghost and (x, y) == ghost[0]: place(bg, r, fid, *cellc(*ghost[1]), alpha=0.8)
        elif it[0] == 'o':
            o = sprite('owner_back', 'Owner'); cx, cy = cellc(it[1], it[2])
            X = int(r['pivotX'] + cx - o.width / 2); Y = int(bg.height - r['pivotY'] - cy - o.height + 2)
            bg.alpha_composite(o, (X, Y)); heads['__owner'] = (X + o.width / 2, Y)
        else:
            _, gid, x, y, view, dx, dy, flip = it
            heads[gid] = guest(bg, r, gid, x, y, view, dx, dy, flip)
    trees(bg, r)
    return r, bg, heads


def guest(bg, r, gid, x, y, view='', dx=0, dy=0, flip=False):
    g = sprite(gid + view, 'Guests')
    if flip: g = g.transpose(Image.FLIP_LEFT_RIGHT)
    cx, cy = cellc(x, y)
    X = int(r['pivotX'] + cx - 24 + dx); Y = int(bg.height - r['pivotY'] - cy - 47 - dy)
    bg.alpha_composite(g, (X, Y))
    return (X + 24, Y)                                 # 머리 위 (그림 좌표)


def screen_play():
    im = Image.new('RGBA', (W, H), BG)
    G = [('cat_a', 1, 3, '', 0, -8, False), ('dog_b', 2, 3, '', 0, -8, False), ('rabbit_a', 4, 3, '', 0, -8, False),
         ('owl_c', 5, 7, '', 0, 6, False),                                       # 빈백에서 뒹굶 (좋아하는 가구)
         ('penguin_a', 3, 10, '_side', -6, 0, False), ('squirrel_b', 3, 13, '_back', 0, 0, False)]
    r, bg, hd = cafe_scene(guests=G, owner=(2, 6))
    heads = [hd[g[0]] for g in G]
    to = blit_view(im, bg, r, TOP_H, H - DOCK_H, zoom=1.12)
    k = 4
    tips = [to(*h) for h in heads]
    bubble(im, (tips[0][0], tips[0][1] - 4), 'menu_latte', k, ready=True)       # 다 됐음 → 누르면 사장님이 가져다줌
    bubble(im, (tips[1][0], tips[1][1] - 4), 'menu_cookie', k, ok=True)          # 좋아하는 가구 곁 (하트 표시)
    bubble(im, (tips[2][0], tips[2][1] - 4), 'menu_tea', k)
    # 사장님: 쿠키를 들고 강아지에게 가는 중 (머리 위 메뉴)
    ox, oy = to(*hd['__owner'])
    mg = scaled(icon('menu_cookie'), k); im.alpha_composite(mg, (int(ox - mg.width / 2), int(oy - mg.height - 18)))
    # 좋아하는 가구 앞 손님: 하트 퐁 + 이름 리본
    hx, hy = tips[3]
    hg = scaled(icon('react_heart'), k + 1); im.alpha_composite(hg, (int(hx + 20), int(hy - hg.height + 6)))
    outlined(im, (hx - 10, hy - 22), '포근해~', SMALL + 4, (255, 236, 210))
    # 막 건넨 손님: 코인 +12 · 하트
    px, py = tips[4]
    cg = scaled(icon('hud_coin'), k); im.alpha_composite(cg, (int(px - 50), int(py - 70)))
    outlined(im, (px + 30, py - 70 + cg.height / 2), '+12', FS, (255, 236, 160))
    top_bar(im); dock(im)
    return im


def screen_decorate():
    im = Image.new('RGBA', (W, H), BG)
    r, bg, _ = cafe_scene(ghost=((0, 8), (2, 7)),
                          guests=[('cat_a', 1, 3, '', 0, -8, False), ('rabbit_a', 4, 3, '', 0, -8, False)])
    drawer_h = H * 0.30; dtop = H - drawer_h
    to = blit_view(im, bg, r, TOP_H, dtop + 20, zoom=1.12)
    # 끄는 가구(들꽃) 바로 위 작은 버튼 두 개 (Galmuri에 ↻·↩ 기호가 없어 글자로)
    cx, cy = cellc(2, 7); sx, sy = to(r['pivotX'] + cx, bg.height - r['pivotY'] - cy)
    bw, bh = 150, 58; by = sy - 150
    d = ImageDraw.Draw(im)
    d.polygon([(sx - 14, by + bh + 2), (sx + 14, by + bh + 2), (sx, by + bh + 22)], fill=(110, 78, 55))   # 가구를 가리키는 꼬리
    for i, (lab, c) in enumerate(((T['ui.turn'], BROWN), (T['ui.recall'], BROWN))):
        bx = sx - bw - 6 + i * (bw + 12)
        nine(im, 'ui_button', (bx, by, bw, bh), 5, K, c)
        outlined(im, (bx + bw / 2, by + bh * 0.42), lab, SMALL + 2)
    # 9 원래 자리: 점선 테두리
    ox_, oy_ = cellc(0, 8); p0 = to(r['pivotX'] + ox_ - 24, bg.height - r['pivotY'] - oy_ - 12); p1 = to(r['pivotX'] + ox_ + 24, bg.height - r['pivotY'] - oy_ + 12)
    for t_ in range(0, int(p1[0] - p0[0]), 18):
        d.line([p0[0] + t_, p0[1], min(p1[0], p0[0] + t_ + 9), p0[1]], fill=(255, 250, 235), width=4)
        d.line([p0[0] + t_, p1[1], min(p1[0], p0[0] + t_ + 9), p1[1]], fill=(255, 250, 235), width=4)
    for t_ in range(0, int(p1[1] - p0[1]), 18):
        d.line([p0[0], p0[1] + t_, p0[0], min(p1[1], p0[1] + t_ + 9)], fill=(255, 250, 235), width=4)
        d.line([p1[0], p0[1] + t_, p1[0], min(p1[1], p0[1] + t_ + 9)], fill=(255, 250, 235), width=4)
    # 위: 되돌리기 · 완료 (작게, 위 띠 바로 아래 왼쪽·오른쪽)
    top_bar(im)
    v4.button(im, (W * 0.03, TOP_H + 14, W * 0.24, H * 0.036), T['ui.undo'], BROWN)
    v4.button(im, (W * 0.73, TOP_H + 14, W * 0.24, H * 0.036), T['ui.decorate_done'], ORANGE)
    # 서랍
    # 책갈피 탭: 서랍 위 가장자리에 꽂힘, 고른 탭만 길게 올라옴
    tabs = ('전체', '의자', '테이블', '장식', '벽')
    tw = (W - W * 0.06) / len(tabs); th = H * 0.04
    for i, tname in enumerate(tabs):
        on = i == 3
        rect = (W * 0.03 + i * tw + 6, dtop - th * (0.75 if on else 0.5), tw - 12, th + 10)
        nine(im, 'ui_button', rect, 5, K, GOLD if on else (0.93, 0.86, 0.74))
        text(im, (rect[0] + rect[2] / 2, rect[1] + th * 0.34), tname, SMALL + 4, True, INK, 'mm')
    nine(im, 'ui_wood', (0, dtop + 8, W, drawer_h), 6, K, (0.86, 0.70, 0.52))
    ty = dtop + 8
    gy = ty + 6 * K + 6; cols, rows = 4, 2
    cw = (W - W * 0.06) / cols; ch = (dtop + drawer_h - gy - 6 * K - 10) / rows
    goods = (('wildflower', '×1', True), ('monstera', '140', False), ('bookshelf', '140', False), ('gramophone', '220', False),
             ('fireplace', '300', False), ('beanbag', '180', False), ('flower_vase', '60', False), ('magazine_rack', '120', False))
    for i, (fid, badge, foc) in enumerate(goods):
        c_, r_ = i % cols, i // cols
        slot = (W * 0.03 + c_ * cw + 5, gy + r_ * ch + 5, cw - 10, ch - 10)
        nine(im, 'ui_button', slot, 5, K, GOLD if foc else (0.96, 0.88, 0.74))      # 나무 상자 칸 (도톰한 테두리·그림자)
        sp = sprite(fid); sp = sp.crop(sp.getbbox())
        kk = max(1, int(min((slot[2] - 16) / sp.width, slot[3] * 0.62 / sp.height))); sp = scaled(sp, kk)
        im.alpha_composite(sp, (int(slot[0] + slot[2] / 2 - sp.width / 2), int(slot[1] + slot[3] * 0.72 - sp.height)))
        if badge.startswith('×'):
            text(im, (slot[0] + slot[2] / 2, slot[1] + slot[3] * 0.86), badge, SMALL, True, INK, 'mm')
        else:
            g = scaled(icon('hud_coin'), 2); w_ = g.width + 6 + ImageDraw.Draw(im).textlength(badge, font=F(SMALL, True))
            gx = slot[0] + slot[2] / 2 - w_ / 2; gy2 = slot[1] + slot[3] * 0.86
            im.alpha_composite(g, (int(gx), int(gy2 - g.height / 2))); text(im, (gx + g.width + 6, gy2), badge, SMALL, True)
    return im


def screen_guest():
    im = screen_play()
    ov = Image.new('RGBA', (W, H), (70, 40, 20, 90)); im.alpha_composite(ov)
    sh = H * 0.41; top = H - sh
    nine(im, 'ui_wood', (0, top, W, sh), 6, K, (0.86, 0.70, 0.52))
    paper = (W * 0.04, top + 7 * K, W * 0.92, sh - 14 * K)
    nine(im, 'ui_paper', paper, 3, K)
    px, py, pw, ph = paper
    # 손님 얼굴 (크게) + 이름 + 하트 3칸
    g = sprite('rabbit_a', 'Guests'); pic = scaled(g, 4)
    im.alpha_composite(pic, (int(px + 30), int(py + 30)))
    nx = px + 30 + pic.width + 40
    text(im, (nx, py + 70), T.get('guest.rabbit_a', '토끼'), FS + 12, True)
    text(im, (nx, py + 125), '책을 좋아하는 조용한 손님', SMALL, True)
    hk = 4
    for i in range(3):
        h = scaled(icon('react_heart'), hk)
        if i == 2:
            h = h.copy(); a = h.split()[3].point(lambda v: int(v * 0.25)); h.putalpha(a)
        im.alpha_composite(h, (int(nx + i * (h.width + 14)), int(py + 165)))
    text(im, (nx + 3 * (16 * hk + 14) + 10, py + 165 + 32), '친구', SMALL, True)
    # 좋아하는 것 / 오늘 바라는 것
    y = py + 30 + pic.height + 40
    text(im, (px + 30, y), '좋아하는 것', SMALL + 4, True)
    row = [('theme_forest', 'Icons'), ('bookshelf', 'Furniture'), ('book_stack', 'Furniture')]
    x = px + 30
    for n, fold in row:
        sp = sprite(n, fold); sp = sp.crop(sp.getbbox()); kk = max(2, int(120 / max(sp.width, sp.height))); sp = scaled(sp, kk)
        cell = (x, y + 30, 150, 150); nine(im, 'ui_paper', cell, 3, K, (1.0, 0.95, 0.86))
        im.alpha_composite(sp, (int(cell[0] + 75 - sp.width / 2), int(cell[1] + 70 - sp.height / 2)))
        text(im, (cell[0] + 75, cell[1] + 168), {'theme_forest': '숲 테마', 'bookshelf': '책장', 'book_stack': '책 더미'}[n], SMALL, True, INK, 'mm')
        x += 170
    text(im, (x + 16, y + 105), '이 중 하나라도 카페에 있으면\n오래 머물다 가요', SMALL, True)
    y2 = y + 30 + 150 + 70
    text(im, (px + 30, y2), '오늘 바라는 것', SMALL + 4, True)
    mg = scaled(icon('menu_tea'), 5); im.alpha_composite(mg, (int(px + 30), int(y2 + 30)))
    text(im, (px + 30 + mg.width + 20, y2 + 30 + mg.height / 2), T.get('menu.tea', '홍차') + ' · 하트 +2', SMALL, True)
    bw2, bh2 = W * 0.3, H * 0.045
    by2 = py + ph - bh2 - 28; half = (pw - 60 - 20) / 2
    v4.button(im, (px + 30, by2, half, bh2), '이야기', BROWN)
    v4.button(im, (px + 30 + half + 20, by2, half, bh2), '준비 중', (0.72, 0.68, 0.64))   # 홍차가 아직 안 됨 → 꺼짐
    # 닫기: 둥근 버튼 + 직접 그린 X (폰트에 ✕ 없음)
    rnd = scaled(tint(ui('ui_round'), WOODL), 4); cx_ = px + pw - rnd.width - 16; cy_ = py + 16
    im.alpha_composite(rnd, (int(cx_), int(cy_)))
    d = ImageDraw.Draw(im); c0 = (cx_ + rnd.width / 2, cy_ + rnd.height * 0.45); a_ = rnd.width * 0.18
    for (x0, y0, x1, y1) in ((-a_, -a_, a_, a_), (-a_, a_, a_, -a_)):
        d.line([c0[0] + x0, c0[1] + y0, c0[0] + x1, c0[1] + y1], fill=SHADOW, width=12)
        d.line([c0[0] + x0, c0[1] + y0, c0[0] + x1, c0[1] + y1], fill=(255, 255, 255), width=6)
    return im


if __name__ == '__main__':
    out = sys.argv[1]
    shots = [screen_play(), screen_decorate(), screen_guest()]
    sheet = Image.new('RGBA', (W * 3 + 40, H), (255, 255, 255, 255))
    for i, s in enumerate(shots): sheet.paste(s, (i * (W + 20), 0))
    sheet.convert('RGB').resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS).save(out)
    for i, s in enumerate(shots): s.convert('RGB').save(out.replace('.png', f'_{i + 1}.png'))
    print('ok', out)
