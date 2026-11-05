"""UI 시안 v4 (2026-11-05) — 차분한 톤 야외 카페 그림 위에 새 UI를 얹은 전체 화면 미리보기 2장 (장사 / 꾸미기).
게임 코드는 그대로. 기준 해상도 444×789(장면 폭 1배) → 2배로 저장. 폰트 Galmuri11(12px, 안티에일리어싱 끔).

방향
- 위: 꽉 찬 상단 바 대신 장면 위에 떠 있는 알약(코인·분위기·재화 3종) — 카페 그림이 화면 끝까지 보이게.
- 오른쪽: 둥근 아이콘 버튼 세로 줄(가게·손님 수첩·꾸미기·집). 글자 버튼 4개가 잘리던 문제 해결.
- 아래(장사): 나무 카운터 하나에 주문표(종이 표 + 손님 얼굴) · 완성 선반(접시 3) · 조리 기구(둥근 칸 + 진행 고리 + Lv).
  가구 바는 장사 화면에서 빼고 꾸미기로 → 장사 중 화면이 단순해짐. 안내 문구는 필요할 때만 말풍선 토스트로.
- 꾸미기: 위 도구 줄 + 바닥 격자 + 아래 시트(종류 탭 · 가구 카드 2줄 · 고른 가구 설명 + 사기/놓기).
사용: python3 tools/design/ui_mock_v4.py <out_dir>
"""
import os, sys
from PIL import Image, ImageDraw, ImageFont

R = 'Assets/Resources/'
OUT = sys.argv[1] if len(sys.argv) > 1 else 'docs/design/drafts'
W, H = 444, 789
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (1, 3, 5))
F = ImageFont.truetype(R + 'Fonts/Galmuri11.ttf', 12)
FB = ImageFont.truetype(R + 'Fonts/Galmuri11-Bold.ttf', 12)

PAPER, PAPER_D, PAPER_L = hx('#F7EFDD'), hx('#E6D7B8'), hx('#FFFAF0')
LINE, INK = hx('#8A6A4E'), hx('#4A3628')
WOOD, WOOD_D, WOOD_L, WOOD_LL = hx('#B98552'), hx('#946339'), hx('#D2A16C'), hx('#E7C291')
CORAL, CORAL_D = hx('#E58A6E'), hx('#B8624C')
MINT, MINT_D = hx('#9CCFB4'), hx('#5F9A80')
GOLD = hx('#E8C26A')
SHADOW = (40, 30, 20, 70)


def icon(name, folder='Icons'):
    p = R + f'Sprites/{folder}/{name}.png'
    return Image.open(p).convert('RGBA') if os.path.exists(p) else None


def ascii_icon(rows, pal):
    im = Image.new('RGBA', (len(rows[0]), len(rows)), (0, 0, 0, 0)); p = im.load()
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in pal: p[x, y] = pal[ch] + (255,)
    return im


# 새 버튼 아이콘 (16×16)
P = {'k': INK, 'w': PAPER_L, 'r': CORAL, 'R': CORAL_D, 'm': MINT, 'M': MINT_D, 'y': GOLD, 'b': hx('#B98552'), 'B': hx('#7A5236'),
     'g': hx('#7FA05E'), 'G': hx('#5E7E44'), 'p': hx('#E8AFC0'), 'c': hx('#CFE6EE')}
ICON_SHOP = ascii_icon([
    '................', '.kkkkkkkkkkkkkk.', 'krrwwrrwwrrwwrrk', 'krrwwrrwwrrwwrrk', '.kRkkRkkRkkRkkk.', '..kbbbbbbbbbbk..',
    '..kbccckbbbbbk..', '..kbccckbkkkbk..', '..kbccckbkykbk..', '..kbkkkkbkkkbk..', '..kbbbbbbkkkbk..', '..kBBBBBBBBBBk..',
    '..kkkkkkkkkkkk..', '................', '................', '................'], P)
ICON_BOOK = ascii_icon([
    '................', '..kkkkkkkkkkk...', '..kmmmmmmmmmmk..', '..kmwwwwwwwwmk..', '..kmwkkkkkkwmk..', '..kmwwwwwwwwmk..',
    '..kmwkkkkwwwmk..', '..kmwwwwwwwwmk..', '..kmwwpwwpwwmk..', '..kmwwwppwwwmk..', '..kmwwwwwwwwmk..', '..kMMMMMMMMMMk..',
    '..kwwwwwwwwwwk..', '...kkkkkkkkkkk..', '................', '................'], P)
ICON_BRUSH = ascii_icon([
    '................', '...........kk...', '..........kyyk..', '.........kyyk...', '........kbbk....', '.......kbbk.....',
    '......kbbk......', '.....kBBk.......', '....kkkk........', '...krrrk........', '..krrrrk........', '..krRrk.........',
    '..kRRk..........', '..kkk...........', '................', '................'], P)
ICON_HOUSE = ascii_icon([
    '................', '.......kk.......', '......krrk......', '.....krrrrk.....', '....krrrrrrk....', '...krrRRRRrrk...',
    '..kkkkkkkkkkkk..', '...kwwwwwwwwk...', '...kwcckwbbwk...', '...kwcckwbbwk...', '...kwwwwwbbwk...', '...kwwwwwbbwk...',
    '...kkkkkkkkkk...', '..gGgGgGgGgGgg..', '................', '................'], P)


def text(d, xy, s, font=F, fill=INK, anchor='la'):
    d.text(xy, s, font=font, fill=fill, anchor=anchor)


def shadow_rect(im, box, r=4, off=(0, 2)):
    sh = Image.new('RGBA', im.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle([box[0] + off[0], box[1] + off[1], box[2] + off[0], box[3] + off[1]], radius=r, fill=SHADOW)
    im.alpha_composite(sh)


def panel(im, box, fill=PAPER, line=LINE, r=4, hi=PAPER_L, shadow=True):
    """종이 패널: 둥근 모서리 + 진한 테두리 + 안쪽 위 밝은 줄 + 아래 그림자."""
    if shadow: shadow_rect(im, box, r)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle(box, radius=r, fill=fill, outline=line, width=1)
    d.line([(box[0] + r, box[1] + 1), (box[2] - r, box[1] + 1)], fill=hi)
    d.line([(box[0] + r, box[3] - 1), (box[2] - r, box[3] - 1)], fill=PAPER_D if fill == PAPER else tuple(max(0, c - 25) for c in fill))


def paste(im, sp, x, y, scale=1):
    if sp is None: return
    if scale != 1: sp = sp.resize((sp.width * scale, sp.height * scale), Image.NEAREST)
    im.alpha_composite(sp, (int(x), int(y)))


def pill(im, x, y, ic, s, w=None, font=FB):
    d = ImageDraw.Draw(im)
    tw = int(d.textlength(s, font=font))
    w = w or tw + 32
    panel(im, (x, y, x + w, y + 20), r=10)
    if ic is not None: paste(im, ic, x + 3, y + 10 - ic.height // 2)
    text(d, (x + 22, y + 4), s, font)
    return x + w


def round_btn(im, x, y, ic, label, badge=None):
    panel(im, (x, y, x + 32, y + 32), r=9)
    paste(im, ic, x + 8, y + 8)
    d = ImageDraw.Draw(im)
    tw = d.textlength(label, font=F)
    panel(im, (x + 16 - tw / 2 - 4, y + 30, x + 16 + tw / 2 + 4, y + 44), fill=PAPER_L, r=5, shadow=False)
    text(d, (x + 16, y + 31), label, F, INK, 'ma')
    if badge:
        d.ellipse([x + 24, y - 4, x + 36, y + 8], fill=CORAL, outline=CORAL_D)
        text(d, (x + 30, y + 2), badge, FB, PAPER_L, 'mm')


def wood_counter(im, box):
    shadow_rect(im, box, 6, (0, 3))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle(box, radius=6, fill=WOOD, outline=INK)
    x0, y0, x1, y1 = box
    for y in range(y0 + 6, y1 - 2, 9): d.line([(x0 + 3, y), (x1 - 3, y)], fill=WOOD_D)
    for i, y in enumerate(range(y0 + 6, y1 - 2, 9)):
        for x in range(x0 + 10 + (i * 23) % 40, x1 - 6, 47): d.line([(x, y + 1), (x, y + 8)], fill=WOOD_D)
    d.rounded_rectangle([x0, y0, x1, y0 + 5], radius=3, fill=WOOD_L, outline=INK)
    d.line([(x0 + 4, y0 + 1), (x1 - 4, y0 + 1)], fill=WOOD_LL)


def ticket(im, x, y, menu, guest, state):
    """주문표: 집게 + 종이 + 손님 얼굴 + 메뉴 아이콘. state: wait/cook/ready."""
    d = ImageDraw.Draw(im)
    fill = PAPER if state != 'ready' else hx('#FFF3C9')
    panel(im, (x, y + 4, x + 38, y + 58), fill=fill, r=2)
    d.rectangle([x + 15, y, x + 23, y + 7], fill=hx('#9AA3A8'), outline=INK)        # 집게
    if guest is not None:
        face = guest.crop((12, 6, 36, 26)); paste(im, face, x + 7, y + 9)
    d.line([(x + 4, y + 31), (x + 34, y + 31)], fill=PAPER_D)
    m = icon(menu)
    if m is not None: paste(im, m, x + 19 - m.width // 2, y + 34)
    if state == 'cook':
        d.rectangle([x + 4, y + 53, x + 34, y + 55], fill=PAPER_D); d.rectangle([x + 4, y + 53, x + 22, y + 55], fill=CORAL)
    if state == 'ready':
        text(d, (x + 30, y + 6), '!', FB, CORAL_D)


def plate(im, x, y, menu):
    d = ImageDraw.Draw(im)
    d.ellipse([x, y + 14, x + 30, y + 26], fill=hx('#D9CDB6'), outline=LINE)
    d.ellipse([x + 3, y + 15, x + 27, y + 23], fill=PAPER_L)
    if menu:
        m = icon(menu); paste(im, m, x + 15 - m.width // 2, y + 18 - m.height)


def station(im, x, y, ic, prog, lv, locked=False, busy_label=None):
    """조리 기구: 둥근 칸 + 진행 고리 + Lv 꼬리표."""
    d = ImageDraw.Draw(im)
    shadow_rect(im, (x, y, x + 46, y + 46), 23)
    d.ellipse([x, y, x + 46, y + 46], fill=PAPER if not locked else PAPER_D, outline=INK)
    if prog > 0:
        d.arc([x + 2, y + 2, x + 44, y + 44], -90, -90 + 360 * prog, fill=MINT_D, width=4)
    sp = icon(ic)
    if sp is not None:
        if locked: sp = Image.blend(sp, Image.new('RGBA', sp.size, (0, 0, 0, 0)), 0.55)
        paste(im, sp, x + 23 - sp.width // 2, y + 23 - sp.height // 2)
    if locked:
        lk = icon('lock'); paste(im, lk, x + 30, y + 28)
        text(d, (x + 23, y + 50), '300', FB, PAPER_L, 'ma')
    else:
        d.rounded_rectangle([x + 10, y + 40, x + 36, y + 52], radius=5, fill=MINT if lv else PAPER, outline=INK)
        text(d, (x + 23, y + 41), f'Lv{lv}', FB, INK, 'ma')


def toast(im, x, y, s, tail_x=None):
    d = ImageDraw.Draw(im)
    tw = int(d.textlength(s, font=F))
    box = (x - tw // 2 - 10, y, x + tw // 2 + 10, y + 20)
    panel(im, box, fill=PAPER_L, r=8)
    tx = tail_x or x
    d.polygon([(tx - 4, y + 20), (tx + 4, y + 20), (tx, y + 25)], fill=PAPER_L, outline=LINE)
    d.line([(tx - 3, y + 20), (tx + 3, y + 20)], fill=PAPER_L)
    text(d, (x, y + 4), s, F, INK, 'ma')


def bubble_menu(im, x, y, menu):
    """손님 머리 위 주문 말풍선."""
    d = ImageDraw.Draw(im)
    panel(im, (x - 12, y - 22, x + 12, y), fill=PAPER_L, r=6, shadow=False)
    d.polygon([(x - 3, y), (x + 3, y), (x, y + 4)], fill=PAPER_L, outline=LINE)
    m = icon(menu); paste(im, m, x - m.width // 2, y - 11 - m.height // 2)


# ---------------------------------------------------------------- 장면 (지금 게임 그림: 정원·실내·손님·빛)
scene_full = Image.open('docs/design/drafts/topdown_room_preview.png').convert('RGBA')
scene_full = scene_full.resize((scene_full.width // 3, scene_full.height // 3), Image.NEAREST)


def scene(top):
    im = Image.new('RGBA', (W, H), hx('#2A2420') + (255,))
    im.alpha_composite(scene_full.crop((0, top, W, top + H)))
    return im


guests = {g: Image.open(R + f'Sprites/Guests/{g}.png').convert('RGBA') for g in ('rabbit_a', 'cat_a', 'dog_a', 'penguin_a', 'owl_c')}


def hud(im):
    x = 8
    x = pill(im, x, 8, icon('hud_coin'), '12,480') + 6
    x = pill(im, x, 8, icon('hud_atmos'), '분위기 86') + 6
    # 재화 3종 한 알약
    d = ImageDraw.Draw(im)
    panel(im, (x, 8, W - 8, 28), r=10)
    seg = (W - 8 - x) / 3
    for i, (t, n) in enumerate((('token_forest', '12'), ('token_ocean', '4'), ('token_retro', '7'))):
        tx = x + int(seg * i) + 4
        paste(im, icon(t), tx, 18 - icon(t).height // 2)
        text(d, (tx + 18, 12), n, FB)
    # 소문(손님 무리) 얇은 막대
    panel(im, (8, 32, 186, 50), r=8)
    text(d, (14, 35), '소문', FB, INK)
    d.rounded_rectangle([44, 39, 120, 44], radius=2, fill=PAPER_D, outline=LINE)
    d.rounded_rectangle([44, 39, 44 + int(76 * 0.62), 44], radius=2, fill=CORAL)
    text(d, (124, 35), '372/600', F, LINE)


def side_buttons(im, top=58):
    for i, (ic, lb, badge) in enumerate(((ICON_SHOP, '가게', None), (ICON_BOOK, '손님', '2'), (ICON_BRUSH, '꾸미기', None), (ICON_HOUSE, '집', None))):
        round_btn(im, W - 42, top + i * 56, ic, lb, badge)


# ================================================================== 1) 장사 화면
im = scene(28)
hud(im)
side_buttons(im)
# 손님 머리 위 주문 말풍선 (장면 좌표 → 화면: top 28만큼 위로)
for (gx, gy, menu) in ((102, 166, 'menu_latte'), (234, 166, 'menu_coffee'), (90, 262, 'menu_strawberry_cake')):
    bubble_menu(im, gx, gy - 28 + 0, menu)
# 러시 띠 (얇게)
d = ImageDraw.Draw(im)
# 아래 카운터
cy = H - 206
wood_counter(im, (6, cy, W - 6, H - 8))
d = ImageDraw.Draw(im)
text(d, (16, cy + 9), '주문', FB, PAPER_L)
text(d, (W - 132, cy + 9), '완성 선반', FB, PAPER_L)
# 주문표 레일 (줄)
d.line([(12, cy + 26), (W - 150, cy + 26)], fill=INK, width=2)
for i, (menu, g, st) in enumerate((('menu_latte', 'rabbit_a', 'cook'), ('menu_coffee', 'dog_a', 'wait'), ('menu_strawberry_cake', 'penguin_a', 'wait'),
                                   ('menu_tea', 'owl_c', 'wait'))):
    ticket(im, 14 + i * 44, cy + 22, menu, guests[g], st)
# 완성 선반
panel(im, (W - 138, cy + 26, W - 14, cy + 70), fill=hx('#E9D9BC'), r=4)
for i, m in enumerate(('menu_cookie', 'menu_fruit_tea', None)):
    plate(im, W - 132 + i * 40, cy + 34, m)
toast(im, W - 76, cy - 30, '눌러서 서빙!', tail_x=W - 110)
# 조리 기구 줄
sy = cy + 96
for i, (ic, prog, lv, locked) in enumerate((('station_coffee', 0.65, 3, False), ('station_teapot', 0.0, 2, False), ('station_oven', 0.3, 2, False), ('station_topping', 0, 0, True))):
    station(im, 24 + i * 106, sy, ic, prog, lv, locked)
# 직원 얼굴 (카운터 오른쪽 아래 작은 줄)
for i, st in enumerate(('staff_server', 'staff_busser')):
    sp = icon(st); paste(im, sp, W - 22 - i * 18, H - 28)
im.convert('RGB').resize((W * 2, H * 2), Image.NEAREST).save(os.path.join(OUT, 'UI시안_장사.png'))
play = im

# ================================================================== 2) 꾸미기 화면
im = scene(60)
d = ImageDraw.Draw(im)
# 바닥 격자 (실내 바닥: 장면 좌표 x 54..390, y 176..416 → 화면 y -60)
fx0, fy0 = 54, 64 + 112 - 60
for c in range(8): d.line([(fx0 + c * 48, fy0), (fx0 + c * 48, fy0 + 240)], fill=(255, 255, 255))
for r_ in range(11): d.line([(fx0, fy0 + r_ * 24), (fx0 + 336, fy0 + r_ * 24)], fill=(255, 255, 255))
over = Image.new('RGBA', im.size, (0, 0, 0, 0)); od = ImageDraw.Draw(over)
od.rectangle([fx0 + 4 * 48, fy0 + 5 * 24, fx0 + 5 * 48, fy0 + 6 * 24], fill=(255, 216, 80, 120), outline=(232, 170, 40, 255))
for (cx_, cy_) in ((1, 5), (2, 5), (5, 6), (6, 6), (3, 8)):
    od.rectangle([fx0 + cx_ * 48 + 1, fy0 + cy_ * 24 + 1, fx0 + cx_ * 48 + 47, fy0 + cy_ * 24 + 23], fill=(140, 210, 150, 90))
im.alpha_composite(over)
# 위 도구 줄
panel(im, (8, 8, W - 8, 44), r=8)
d = ImageDraw.Draw(im)
tools_ = ('뒤집기', '되돌리기', '사진', '벽지·바닥')
tw = (W - 16 - 70) / len(tools_)
for i, t in enumerate(tools_):
    x = 12 + i * tw
    panel(im, (x, 13, x + tw - 6, 39), fill=PAPER_L, r=6, shadow=False)
    text(d, (x + (tw - 6) / 2, 19), t, F, INK, 'ma')
panel(im, (W - 74, 13, W - 13, 39), fill=MINT, line=MINT_D, r=6, shadow=False, hi=hx('#C6E7D5'))
text(d, (W - 43, 19), '완료', FB, INK, 'ma')
# 아래 시트
sy = H - 262
panel(im, (4, sy, W - 4, H - 4), r=10)
d = ImageDraw.Draw(im)
d.rounded_rectangle([W // 2 - 18, sy + 5, W // 2 + 18, sy + 8], radius=2, fill=PAPER_D)        # 끌기 손잡이
tabs = ('테이블', '의자', '장식', '벽', '소품', '정원')
tx = 12
for i, t in enumerate(tabs):
    w_ = int(d.textlength(t, font=FB)) + 18
    on = i == 2
    panel(im, (tx, sy + 14, tx + w_, sy + 34), fill=CORAL if on else PAPER_L, line=CORAL_D if on else LINE, r=8, shadow=False,
          hi=hx('#F4B8A4') if on else PAPER_L)
    text(d, (tx + w_ / 2, sy + 18), t, FB, PAPER_L if on else INK, 'ma')
    tx += w_ + 5
cards = [('monstera', 120, 3, 2), ('bookshelf', 240, 4, 0), ('wildflower', 80, 2, 1), ('fireplace', 0, 6, 0), ('gramophone', 300, 4, 0),
         ('shell_lamp', 220, 3, 0), ('neon_sign', 260, 4, 0), ('log_deco', 90, 2, 0), ('fruit_basket', 110, 2, 0), ('curtain', 150, 3, 0)]
cw_, ch_ = 82, 76
for i, (fid, price, atm, own) in enumerate(cards):
    col, row = i % 5, i // 5
    x, y = 10 + col * (cw_ + 3), sy + 42 + row * (ch_ + 4)
    sel = fid == 'shell_lamp'
    panel(im, (x, y, x + cw_, y + ch_), fill=hx('#FFF3C9') if sel else PAPER_L, line=CORAL_D if sel else LINE, r=6, shadow=False)
    sp = Image.open(R + f'Sprites/Furniture/{fid}.png').convert('RGBA')
    k = min(1.0, 56 / max(sp.width, sp.height))
    if k < 1: sp = sp.resize((max(1, int(sp.width * k)), max(1, int(sp.height * k))), Image.NEAREST)
    paste(im, sp, x + cw_ // 2 - sp.width // 2, y + 50 - sp.height)
    d = ImageDraw.Draw(im)
    if fid == 'fireplace':
        paste(im, icon('token_forest'), x + 6, y + 56); text(d, (x + 22, y + 58), '30', FB, INK)
    elif own:
        text(d, (x + cw_ // 2, y + 58), f'보유 ×{own}', FB, MINT_D, 'ma')
    else:
        paste(im, icon('hud_coin'), x + 10, y + 56); text(d, (x + 26, y + 58), f'{price}', FB, INK)
    d.rounded_rectangle([x + cw_ - 28, y + 4, x + cw_ - 4, y + 16], radius=5, fill=hx('#EAF3E2'), outline=MINT_D)
    text(d, (x + cw_ - 16, y + 5), f'+{atm}', F, MINT_D, 'ma')
# 고른 가구 설명 + 사기
by_ = H - 46
d = ImageDraw.Draw(im)
text(d, (14, by_ + 2), '조개 램프', FB, INK)
text(d, (14, by_ + 18), '분위기 +3 · 바다 · 둘레가 따뜻하게 빛나요', F, LINE)
panel(im, (W - 108, by_, W - 14, by_ + 32), fill=CORAL, line=CORAL_D, r=8, shadow=False, hi=hx('#F4B8A4'))
paste(im, icon('hud_coin'), W - 98, by_ + 8)
text(d, (W - 54, by_ + 9), '220 사기', FB, PAPER_L, 'ma')
im.convert('RGB').resize((W * 2, H * 2), Image.NEAREST).save(os.path.join(OUT, 'UI시안_꾸미기.png'))


import json
TXT = {e['key']: e['value'] for e in json.load(open(R + 'Data/texts_ko.json'))['entries']}
LAYOUT = json.load(open(R + 'Data/sprite_layout.json'))
decorate = im


def dim(im, a=110):
    ov = Image.new('RGBA', im.size, (30, 22, 18, a)); im.alpha_composite(ov)


def sheet_frame(im, top, title, sub=None):
    """아래에서 올라오는 시트: 손잡이 + 제목 + 닫기."""
    panel(im, (4, top, W - 4, H - 4), r=12)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([W // 2 - 18, top + 5, W // 2 + 18, top + 8], radius=2, fill=PAPER_D)
    text(d, (16, top + 14), title, FB, INK)
    if sub: text(d, (16 + d.textlength(title, font=FB) + 10, top + 14), sub, F, LINE)
    panel(im, (W - 34, top + 10, W - 12, top + 30), fill=PAPER_L, r=10, shadow=False)
    text(d, (W - 23, top + 13), '×', FB, INK, 'ma')
    return top + 36


def tabs(im, x, y, names, on):
    d = ImageDraw.Draw(im)
    for i, t in enumerate(names):
        w_ = int(d.textlength(t, font=FB)) + 18
        sel = i == on
        panel(im, (x, y, x + w_, y + 20), fill=CORAL if sel else PAPER_L, line=CORAL_D if sel else LINE, r=8, shadow=False,
              hi=hx('#F4B8A4') if sel else PAPER_L)
        text(d, (x + w_ / 2, y + 4), t, FB, PAPER_L if sel else INK, 'ma')
        x += w_ + 5
    return y + 26


def button(im, box, label, kind='coral', enabled=True, ic=None):
    fill, line, hi, fg = {'coral': (CORAL, CORAL_D, hx('#F4B8A4'), PAPER_L), 'mint': (MINT, MINT_D, hx('#C6E7D5'), INK),
                          'paper': (PAPER_L, LINE, PAPER_L, INK)}[kind]
    if not enabled: fill, line, hi, fg = PAPER_D, LINE, PAPER_D, LINE
    panel(im, box, fill=fill, line=line, r=7, shadow=False, hi=hi)
    d = ImageDraw.Draw(im)
    cx = (box[0] + box[2]) / 2; tw = d.textlength(label, font=FB) + (16 if ic else 0)
    if ic is not None: paste(im, ic, cx - tw / 2, (box[1] + box[3]) / 2 - ic.height / 2)
    text(d, (cx - tw / 2 + (16 if ic else 0), (box[1] + box[3]) / 2 - 7), label, FB, fg)


def level_pips(d, x, y, lv, mx, w=6):
    for k in range(mx):
        d.rectangle([x + k * (w + 2), y, x + k * (w + 2) + w - 1, y + 5], fill=GOLD if k < lv else PAPER_D, outline=LINE)


def hearts_bar(d, x, y, w, frac, col=CORAL):
    d.rounded_rectangle([x, y, x + w, y + 5], radius=2, fill=PAPER_D, outline=LINE)
    if frac > 0: d.rounded_rectangle([x, y, x + max(4, int(w * frac)), y + 5], radius=2, fill=col)


# ================================================================== 3) 가게 (아래 시트, 탭: 바닥·정원·조리 기구·직원)
im = scene(28); hud(im); dim(im)
y = sheet_frame(im, 150, '가게', '코인 12,480')
y = tabs(im, 14, y, ('바닥', '정원', '조리 기구', '직원'), 2)
d = ImageDraw.Draw(im)
rows = [('station_coffee', '커피머신', 3, '제조 14% 빨리 · 가격 +30% · 동시에 2개', '1,200', True),
        ('station_teapot', '티포트', 2, '제조 7% 빨리 · 가격 +15%', '600', True),
        ('station_oven', '오븐', 2, '제조 7% 빨리 · 가격 +15%', '600', True),
        ('station_topping', '토핑대', 0, '라떼·과일차·딸기 케이크를 만들 수 있어요', '300', False)]
for ic, name, lv, desc, cost, owned in rows:
    panel(im, (12, y, W - 12, y + 62), fill=PAPER_L, r=6, shadow=False)
    d = ImageDraw.Draw(im)
    d.ellipse([20, y + 9, 64, y + 53], fill=PAPER, outline=LINE)
    sp = icon(ic); paste(im, sp, 42 - sp.width // 2, 31 + y - sp.height // 2)
    text(d, (74, y + 8), name, FB, INK)
    if owned:
        text(d, (74 + d.textlength(name, font=FB) + 8, y + 8), f'Lv{lv}', FB, MINT_D)
        level_pips(d, 74, y + 26, lv, 10)
    text(d, (74, y + 38), desc, F, LINE)
    button(im, (W - 104, y + 16, W - 20, y + 46), cost if owned else cost, 'coral' if owned else 'mint', True, icon('hud_coin'))
    d = ImageDraw.Draw(im)
    text(d, (W - 62, y + 48), '올리기' if owned else '들이기', F, LINE, 'ma')
    y += 68
im.convert('RGB').resize((W * 2, H * 2), Image.NEAREST).save(os.path.join(OUT, 'UI시안_가게.png'))
shop = im

# ================================================================== 4) 손님 수첩 (거의 전체 화면 종이 책)
im = scene(28); hud(im); dim(im, 140)
y = sheet_frame(im, 62, '손님 수첩', '24명 중 16명 만남')
d = ImageDraw.Draw(im)
text(d, (16, y), '소문', FB, INK); hearts_bar(d, 50, y + 5, 200, 0.62); text(d, (258, y), '372/600 · 다음 무리 8명', F, LINE)
y += 20
y = tabs(im, 14, y, ('전체', '숲', '바다', '레트로'), 0)
gl = [('cat_a', 3, 1.0), ('dog_a', 2, 0.55), ('rabbit_a', 2, 0.3), ('penguin_a', 1, 0.7), ('owl_c', 1, 0.2), ('bear_a', 3, 1.0),
      ('hedgehog_a', 2, 0.8), ('squirrel_a', 1, 0.4), ('cat_c', 0, 0), ('owl_a', 0, 0), ('bear_b', 0, 0), ('rabbit_b', 0, 0)]
cw_, ch_ = 102, 104
for k, (gid, lvl, frac) in enumerate(gl):
    col, row = k % 4, k // 4
    x, yy = 12 + col * (cw_ + 4), y + row * (ch_ + 4)
    sel = gid == 'dog_a'
    panel(im, (x, yy, x + cw_, yy + ch_), fill=hx('#FFF3C9') if sel else PAPER_L, line=CORAL_D if sel else LINE, r=6, shadow=False)
    sp = Image.open(R + f'Sprites/Guests/{gid}.png').convert('RGBA')
    d = ImageDraw.Draw(im)
    if lvl == 0:   # 아직 안 온 손님: 실루엣
        a = sp.split()[3]; sil = Image.new('RGBA', sp.size, (120, 100, 85, 255)); sil.putalpha(a); sp = sil
        paste(im, sp, x + cw_ // 2 - 24, yy + 6)
        text(d, (x + cw_ // 2, yy + 58), '???', FB, LINE, 'ma')
        text(d, (x + cw_ // 2, yy + 76), '소문 600', F, LINE, 'ma')
        continue
    paste(im, sp, x + cw_ // 2 - 24, yy + 4)
    name = TXT.get('guest.' + gid, gid)
    text(d, (x + cw_ // 2, yy + 54), name, F, INK, 'ma')
    badge = ('처음', PAPER_D) if lvl == 1 else ('친구', MINT) if lvl == 2 else ('단짝', CORAL)
    d.rounded_rectangle([x + 4, yy + 4, x + 32, yy + 16], radius=5, fill=badge[1], outline=LINE)
    text(d, (x + 18, yy + 5), badge[0], F, INK if lvl < 3 else PAPER_L, 'ma')
    hearts_bar(d, x + 10, yy + 74, cw_ - 20, frac)
    text(d, (x + cw_ // 2, yy + 84), '♥ 단짝' if lvl == 3 else f'♥ {int(frac * 100)}%', F, LINE, 'ma')
# 고른 손님 상세 (아래 카드)
y2 = H - 132
panel(im, (12, y2, W - 12, H - 12), fill=PAPER_L, line=CORAL_D, r=8, shadow=False)
d = ImageDraw.Draw(im)
paste(im, guests['dog_a'], 22, y2 + 14, 2)
text(d, (124, y2 + 12), TXT.get('guest.dog_a', '강아지'), FB, INK)
d.rounded_rectangle([124 + d.textlength(TXT.get('guest.dog_a', ''), font=FB) + 8, y2 + 13, 124 + d.textlength(TXT.get('guest.dog_a', ''), font=FB) + 38, y2 + 25], radius=5, fill=MINT, outline=LINE)
text(d, (124 + d.textlength(TXT.get('guest.dog_a', ''), font=FB) + 23, y2 + 14), '친구', F, INK, 'ma')
hearts_bar(d, 124, y2 + 34, 180, 0.55); text(d, (312, y2 + 30), '♥ 98/180', F, LINE)
text(d, (124, y2 + 48), '좋아하는 것: 책 · 숲 테마', F, INK)
text(d, (124, y2 + 64), '방문 34번 · 도토리를 줘요', F, LINE)
text(d, (124, y2 + 82), '"창가 자리 책장 옆이 제일 좋아"', F, LINE)
button(im, (W - 104, y2 + 86, W - 22, y2 + 110), '사진 없음', 'paper', False)
im.convert('RGB').resize((W * 2, H * 2), Image.NEAREST).save(os.path.join(OUT, 'UI시안_수첩.png'))
book = im

# ================================================================== 5) 정원·텃밭 (아래로 끌어 정원을 봄, 카운터는 접힘)
top = scene_full.height - H
im = scene(top)
room = next(r for r in LAYOUT['rooms'] if r['key'] == 'room_td_7x10')
piv = {p['id']: p for p in LAYOUT['furniture']}
def w2s(wx, wy):   # 월드 → 이 화면
    return room['pivotX'] + wx, scene_full.height - room['pivotY'] - wy - top
plots = room['plots']
placed = [('strawberry_patch', 'strawberry'), ('coffee_tree_s1', None), ('tea_field_s2', None), ('wheat_field', 'flour'), ('crop_soil', None), ('camp_tent', None)]
for k, (sid, ing) in enumerate(placed):
    p = plots[k]; sp = Image.open(R + f'Sprites/Furniture/{sid}.png').convert('RGBA'); pv = piv[sid]
    x, y_ = w2s(p['x'], p['y'])
    im.alpha_composite(sp, (int(x - pv['x']), int(y_ - (sp.height - pv['y']))))
    if ing:
        ic = icon('ing_' + ing); paste(im, ic, x - 8, y_ - 30 - 20)
d = ImageDraw.Draw(im)
# 고른 빈터 노란 테두리 + 떠오르는 '+2 딸기'
p = plots[0]; x, y_ = w2s(p['x'], p['y'])
d.rounded_rectangle([x - 30, y_ - 32, x + 30, y_ + 2], radius=4, outline=GOLD, width=2)
hud(im); side_buttons(im)
# 접힌 카운터 (정원을 볼 때): 주문·완성 수만, 누르면 펼침
cb = (6, H - 50, W - 6, H - 8)
wood_counter(im, cb)
d = ImageDraw.Draw(im)
for k, (ic, n) in enumerate((('menu_latte', '주문 3'), ('menu_cookie', '완성 1'))):
    paste(im, icon(ic), 18 + k * 120, H - 38); text(d, (38 + k * 120, H - 36), n, FB, PAPER_L)
button(im, (W - 108, H - 44, W - 16, H - 18), '▲ 카운터', 'paper')
# 빈터 정보 카드 (정보 줄 대신 얇은 카드 — 정원이 가려지지 않게)
cy = H - 150
panel(im, (12, cy, W - 12, H - 56), r=8)
d = ImageDraw.Draw(im)
sp = Image.open(R + 'Sprites/Furniture/strawberry_patch.png').convert('RGBA')
paste(im, sp.resize((sp.width * 3 // 4, sp.height * 3 // 4), Image.NEAREST), 16, cy + 8)
text(d, (64, cy + 6), '딸기밭', FB, INK)
text(d, (64 + d.textlength('딸기밭', font=FB) + 6, cy + 6), '다 자랐어요!', FB, CORAL_D)
text(d, (W - 116, cy + 6), '빈터 Lv2', F, LINE); level_pips(d, W - 64, cy + 10, 2, 5, 7)
paste(im, icon('ing_strawberry'), 62, cy + 22); text(d, (80, cy + 24), '보관 5 · 딸기 케이크·과일차 +50% · 숲 손님 선물 10%', F, LINE)
button(im, (20, cy + 46, 148, cy + 84), '수확 +3', 'coral', True, icon('ing_strawberry'))
button(im, (156, cy + 46, 304, cy + 84), '다듬기 1,500', 'mint', True, icon('hud_coin'))
button(im, (312, cy + 46, W - 20, cy + 84), '회수', 'paper')
toast(im, x + 40, y_ - 74, '딸기 +3!', tail_x=x)
im.convert('RGB').resize((W * 2, H * 2), Image.NEAREST).save(os.path.join(OUT, 'UI시안_정원.png'))
garden_scr = im

# 한눈에 (5장)
allp = Image.new('RGB', (W * 5 + 16 * 4, H), (40, 36, 34))
for k, scr in enumerate((play, decorate, shop, book, garden_scr)): allp.paste(scr.convert('RGB'), (k * (W + 16), 0))
allp.save(os.path.join(OUT, 'UI시안_v4_전체.png'))

# 나란히
pair = Image.new('RGB', (W * 2 + 16, H), (40, 36, 34))
pair.paste(play.convert('RGB'), (0, 0)); pair.paste(decorate.convert('RGB'), (W + 16, 0))
pair.save(os.path.join(OUT, 'UI시안_v4.png'))
print('saved')
