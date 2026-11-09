"""카페 공간 시안 비교 (2026-11-09, 사용자 "창문 있는 벽 때문에 실제 카페 공간은 너무 작아 보이고 보는 맛이 별로").
v4 카페 그림(한 장)을 잘라 붙여 '벽 높이 · 바닥 깊이 · 배치 간격'만 바꾼 영업 화면 세 장. 그림체·가구·손님은 그대로.
① 지금: 벽 236px(그림의 46%) · 바닥 7×10 · 의자 줄이 사장님 길 바로 앞
② 벽 반으로: 벽 위쪽(차양·전구줄)을 잘라 118px · 바닥 7×12 · 테이블을 한 줄 내려 카운터 앞 통로 2줄
③ 벽 낮게 + 깊은 바닥: 벽 92px(창 아래쪽만) · 바닥 7×14 · 테이블 두 줄
사용: python3 tools/design/room_variants_preview.py [out.png]
"""
import os, sys
OUT = sys.argv[1] if len(sys.argv) > 1 else 'docs/design/drafts/v6_room_variants.png'
sys.argv = [sys.argv[0], '/dev/null']
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import v6_screens_preview as m
from v6_screens_preview import v, W, H, cellc, sprite, put_world, CFG
from PIL import Image, ImageDraw, ImageFont

R = v.R
SRC = Image.open(R + 'Sprites/Room/room_v4_7x10.png').convert('RGBA')
FLOOR0 = 236                    # 그림에서 바닥이 시작하는 줄 (514 − pivotY 278)
FLOOR1 = FLOOR0 + 240           # 7×10 바닥 끝 → 그 아래는 문·매트 띠


def make_room(wall_keep, rows):
    """벽은 아래쪽 wall_keep줄만, 바닥은 rows줄(10보다 많으면 가운데 판자 띠를 이어 붙임)."""
    wall = SRC.crop((0, FLOOR0 - wall_keep, SRC.width, FLOOR0))
    floor = SRC.crop((0, FLOOR0, SRC.width, FLOOR1))
    front = SRC.crop((0, FLOOR1, SRC.width, SRC.height))
    extra = (rows - 10) * 24
    band = SRC.crop((0, FLOOR0 + 96, SRC.width, FLOOR0 + 192))       # 판자 4줄 (무늬가 이어지게 96px씩)
    h = wall_keep + 240 + extra + front.height
    im = Image.new('RGBA', (SRC.width, h), (0, 0, 0, 0))
    im.alpha_composite(wall, (0, 0))
    im.alpha_composite(floor.crop((0, 0, SRC.width, 192)), (0, wall_keep))
    y = wall_keep + 192
    while extra > 0:
        piece = band.crop((0, 0, SRC.width, min(96, extra))); im.alpha_composite(piece, (0, y)); y += piece.height; extra -= piece.height
    im.alpha_composite(floor.crop((0, 192, SRC.width, 240)), (0, y)); y += 48
    im.alpha_composite(front, (0, y))
    r = {'key': 'mock', 'pivotX': 6, 'pivotY': h - wall_keep, 'viewW': 348, 'depth': rows}
    return r, im


def furnish(r, bg, rows, tables, decor, guests, owner_cell=(2, 1)):
    xs = {s['x'] for s in CFG['stations']}
    for s in sorted(CFG['stations'], key=lambda s: s['x']):
        left, right = s['x'] - 1 not in xs, s['x'] + 1 not in xs
        suf = '_lr' if left and right else '_l' if left else '_r' if right else ''
        name = {'machine': 'counter_machine', 'pickup': 'counter_pickup', 'kitchen': 'counter_kitchen'}.get(s['role'], 'counter_plain')
        im = sprite('Counter', name + suf); put_world(bg, r, im, *cellc(s['x'], s['y']), im.width / 2, 5)
    items = []                                                     # (y, 그리기) — 뒤에서 앞으로
    for f, x, y in decor: items.append((y, 0, lambda f=f, x=x, y=y: v.place(bg, r, f, *cellc(x, y))))
    for (tx, ty) in tables:
        for cx in (tx, tx + 1): items.append((ty - 1, 0, lambda cx=cx, ty=ty: v.place(bg, r, 'basic_chair_py', *cellc(cx, ty - 1))))
        items.append((ty, 2, lambda tx=tx, ty=ty: v.place(bg, r, 'table_wide', *cellc(tx, ty))))
    gp = v.LAYOUT
    for gid, x, y in guests:
        def dg(gid=gid, x=x, y=y):
            g = sprite('Guests', gid); wx, wy = cellc(x, y); put_world(bg, r, g, wx, wy + 12 - 17, gp['guestPivotX'], gp['guestPivotY'])
        items.append((y, 1, dg))
    def do():
        o = sprite('Owner', 'owner_back'); wx, wy = cellc(*owner_cell); put_world(bg, r, o, wx, wy, o.width / 2, 1)
    items.append((owner_cell[1], 1, do))
    for _, _, fn in sorted(items, key=lambda t: (t[0], t[1])): fn()


def screen(r, bg, title_note):
    im = Image.new('RGBA', (W, H), (77, 97, 69, 255))
    v.hud(im)
    top, bottom = H * 0.105, H * 0.985
    to, k = m.view(im, r, bg, top, bottom)
    h = H * 0.034; rr = (W * 0.01 + 8, top + 8, W * 0.98 * 0.62, h)
    v.nine(im, 'ui_paper', rr, 3, v.K, (1.0, 0.82, 0.7))
    v.text(im, (rr[0] + 14, rr[1] + h / 2), v.T['ui.shift_time'].format('0:24'), v.FS, True)
    bb = (W / 2 - W * 0.3, bottom - H * 0.09, W * 0.6, H * 0.07)
    v.nine(im, 'ui_paper', (bb[0] - 2, bb[1] - 2, bb[2] + 4, bb[3] + 4), 3, v.K, (0.85, 0.55, 0.3))
    v.text(im, (bb[0] + bb[2] / 2, bb[1] + bb[3] / 2), v.T['ui.shift_pour'], v.TITLE, True, v.INK, 'mm')
    return im


GUESTS4 = ['cat_a', 'dog_b', 'rabbit_a', 'penguin_a', 'owl_c', 'bear_a', 'squirrel_b', 'hedgehog_a']

variants = []
r, bg = make_room(236, 10)
furnish(r, bg, 10, [(1, 3), (4, 3)], [('monstera', 0, 0), ('wildflower', 6, 0)], [(GUESTS4[i], x, 2) for i, x in enumerate((1, 2, 4, 5))])
variants.append(('① 지금', '벽 46% · 바닥 7×10 · 통로 1줄', screen(r, bg, '')))
r, bg = make_room(118, 12)
furnish(r, bg, 12, [(1, 4), (4, 4)], [('monstera', 0, 1), ('wildflower', 6, 1), ('bookshelf', 6, 8), ('fruit_basket', 0, 8)],
        [(GUESTS4[i], x, 3) for i, x in enumerate((1, 2, 4, 5))])
variants.append(('② 벽 반으로', '벽 절반 · 바닥 7×12 · 통로 2줄', screen(r, bg, '')))
r, bg = make_room(92, 14)
furnish(r, bg, 14, [(1, 4), (4, 4), (1, 9), (4, 9)], [('monstera', 0, 1), ('wildflower', 6, 1), ('bookshelf', 6, 6), ('fruit_basket', 0, 6), ('gramophone', 6, 12)],
        [(GUESTS4[i], x, y) for i, (x, y) in enumerate(((1, 3), (2, 3), (4, 3), (5, 3), (1, 8), (4, 8), (5, 8)))])
variants.append(('③ 벽 낮게 + 깊은 바닥', '벽 40% · 바닥 7×14 · 테이블 2줄', screen(r, bg, '')))

s = 0.42; tw, th = int(W * s), int(H * s); lab = 96
board = Image.new('RGB', (3 * tw + 4 * 24, th + lab + 130), (246, 238, 224))
d = ImageDraw.Draw(board)
F = ImageFont.truetype(R + 'Fonts/Galmuri11-Bold.ttf', 34); f2 = ImageFont.truetype(R + 'Fonts/Galmuri11-Bold.ttf', 26); f3 = ImageFont.truetype(R + 'Fonts/Galmuri11.ttf', 19)
d.text((24, 20), '카페 공간 시안 — 벽 높이 · 바닥 깊이 · 배치 간격만 바꿈 (그림체·가구는 그대로)', font=F, fill=(59, 42, 32))
d.text((24, 70), '지금 카페 그림을 잘라 붙인 목업. 실제로 바꾸면 벽·바닥 이음을 새로 그림', font=f3, fill=(110, 85, 65))
for i, (t, sub, im) in enumerate(variants):
    x = 24 + i * (tw + 24); y = 120
    d.text((x, y), t, font=f2, fill=(59, 42, 32)); d.text((x, y + 38), sub, font=f3, fill=(110, 85, 65))
    board.paste(im.convert('RGB').resize((tw, th), Image.LANCZOS), (x, y + lab - 20))
board.save(OUT); print('ok', OUT, board.size)
