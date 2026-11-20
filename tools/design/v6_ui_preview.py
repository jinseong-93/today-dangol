"""v6 영업 모드 화면 미리보기 (2026-11-11, 사용자 "다음으로 추천하는 거 진행해줘" — 2026-11-10에 코드로만 바꾼 화면을 Unity 전에 눈으로).
게임 코드와 같은 배치 숫자로 그림 (GameGui.Shift.DrawShiftIdle 결과 창·영업 전 띠 / GameGui.Panels.DrawShop 줄·탭 / GameGui.DrawHud).
글자는 게임의 FitLabel처럼 칸 폭에 맞을 때까지 줄임 → 넘치거나 겹치는 곳을 여기서 먼저 찾음.
① 영업 전: HUD 두 칸 · 정원/영업 시작 · 특별 메뉴 띠 · 막힌 자리 띠   ② 결과 창: 별 목표 세 줄 + 최고 기록(가장 긴 경우)
③ 가게 · 직원 탭   ④ 가게 · 바닥 탭   ⑤ 가게 · 기구 탭
배경은 v6 '마을 속 카페'(폭 맞춤, 위 정렬 어림). 숫자는 예시. 글꼴은 게임 글꼴과 폭이 조금 다를 수 있음.
칸에 안 들어가 글자가 12px까지 줄어든 곳이 있으면 목록을 찍고 실패(종료 코드 1) — 문구를 바꾸면 이걸 돌려 봄.
사용: python3 tools/design/v6_ui_preview.py [out.png]
"""
import json, os, sys
OUT = sys.argv[1] if len(sys.argv) > 1 else 'docs/design/drafts/v6_ui_screens.png'
sys.argv = [sys.argv[0], '/dev/null']
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ui_preview_v4 as v
from ui_preview_v4 import W, H, K, FS, SMALL, TITLE, R, T, INK, ORANGE, WOODL, nine, text, fill, button, pill, fit_text, place, cellc, F
from PIL import Image, ImageDraw

CFG = v.CONFIG; SH = CFG['shift']
C6 = json.load(open(R + 'Data/cafe_v6.json', encoding='utf-8')); D = C6['depths'][0]; PPU = C6['ppu']
TOP, BOTTOM = H * 0.105, H * 0.985
REGION = (W * 0.01, TOP, W * 0.98, BOTTOM - TOP)
GREEN = (0.62, 0.78, 0.5)
VIEW_W = 7 * 48 + 24      # CafeRoomView.ViewWidth (v6 카페 바닥 폭 + 양옆 12px)


def spr(folder, name): return Image.open(R + f'Sprites/{folder}/{name}.png').convert('RGBA')


def cafe(staff=True):
    """v6 카페 + 테이블·사장님(·직원) → 방 영역 크기 그림."""
    bg = spr('Room', D['day'])
    W1, H1 = round(bg.width / PPU), round(bg.height / PPU)
    r = {'pivotX': D['pivotX'] / PPU, 'pivotY': D['pivotY'] / PPU}
    layer = Image.new('RGBA', (W1, H1), (0, 0, 0, 0))

    def actor(folder, name, x, y):
        im = spr(folder, name); wx, wy = cellc(x, y)
        layer.alpha_composite(im, (int(round(r['pivotX'] + wx - im.width / 2)), int(round(H1 - r['pivotY'] - wy - (im.height - 1)))))
    for tx in (1, 4):
        for cx in (tx, tx + 1): place(layer, r, 'basic_chair_py', *cellc(cx, 5))
    actor('Owner', 'owner_front', 1, 2)
    if staff:
        actor('Staff', 'cook', 0, 2); actor('Staff', 'server', 4, 2); actor('Staff', 'busser', 5, 2)
    for tx in (1, 4): place(layer, r, 'table_wide', *cellc(tx, 6))
    # CafeRoomView.ViewWidth (2026-11-20): 카페 바닥 7칸 + 양옆 12px를 화면 폭에 — 양옆 숲은 일부만 보임
    k = REGION[2] / VIEW_W
    full = bg.resize((round(W1 * k), round(H1 * k)), Image.LANCZOS)
    full.alpha_composite(layer.resize(full.size, Image.NEAREST))
    left = int((r['pivotX'] - 12) * k)
    return full.crop((left, 0, left + int(REGION[2]), int(REGION[3])))


def base(staff=True):
    im = Image.new('RGBA', (W, H), (77, 97, 69, 255))
    im.alpha_composite(cafe(staff), (int(REGION[0]), int(REGION[1])))
    # HUD (GameGui.DrawHud, 영업 모드 = 재화 칸 없음)
    pad, gap = W * 0.025, W * 0.012; h1, y1 = H * 0.04, H * 0.012
    pill(im, (pad, y1, W * 0.22, h1), 'hud_coin', '2,480')
    pill(im, (pad + W * 0.22 + gap, y1, W * 0.25, h1), 'hud_atmos', T['ui.atmosphere_chip'].format(47))
    h2, y2 = H * 0.03, y1 + h1 + H * 0.006
    nine(im, 'ui_pill', (pad, y2, W - pad * 2, h2), 5, max(1, K - 1))
    lab = T['ui.reputation_next'].format(372, 400, T['hat.beret']); g = T['ui.guests_now'].format(0, 8)   # 가장 긴 보상 이름으로도 한 번 봄 (아래 검사)
    d = ImageDraw.Draw(im); lw = d.textlength(lab, font=F(SMALL)); gw = d.textlength(g, font=F(SMALL))
    text(im, (pad + h2 * 0.5, y2 + h2 / 2), lab, SMALL)
    bx0, bx1 = pad + h2 * 0.5 + lw + 10, W - pad - h2 * 0.5 - gw - 12
    tr = (bx0, y2 + h2 / 2 - h2 * 0.17, bx1 - bx0, h2 * 0.34)
    fill(im, tr, (214, 196, 168)); fill(im, (tr[0], tr[1], tr[2] * 0.62, tr[3]), (237, 140, 107))
    text(im, (bx1 + 8, y2 + h2 / 2), g, SMALL)
    return im


TINY = []   # 칸에 안 들어가 12px까지 줄어든 글 (게임 FitLabel의 하한 — 읽기 힘듦)


def center_fit(im, rect, s, size, bold=False, color=INK):
    """FitLabel + 가운데 정렬. 줄인 글자 크기를 돌려줌 (12까지 줄어도 넘치면 빨간 테두리)."""
    d = ImageDraw.Draw(im)
    while size > 12 and d.textlength(s, font=F(size, bold)) > rect[2]: size -= 12
    if d.textlength(s, font=F(size, bold)) > rect[2]: d.rectangle((rect[0], rect[1], rect[0] + rect[2], rect[1] + rect[3]), outline=(255, 0, 0), width=3)
    if size <= 12: TINY.append(s)
    text(im, (rect[0] + rect[2] / 2, rect[1] + rect[3] / 2), s, size, bold, color, 'mm')
    return size


def left_fit(im, rect, s, size, bold=False):
    d = ImageDraw.Draw(im)
    while size > 12 and d.textlength(s, font=F(size, bold)) > rect[2]: size -= 12
    if d.textlength(s, font=F(size, bold)) > rect[2]: d.rectangle((rect[0], rect[1], rect[0] + rect[2], rect[1] + rect[3]), outline=(255, 0, 0), width=3)
    if size <= 12: TINY.append(s)
    text(im, (rect[0], rect[1] + rect[3] / 2), s, size, bold)
    return size


def screen_idle():
    im = base()
    rx, ry, rw, rh = REGION
    b = (rx + rw / 2 - W * 0.17, ry + rh - H * 0.085, W * 0.44, H * 0.06)
    button(im, b, T['ui.shift_start'].format(4), ORANGE)
    gb = (b[0] - W * 0.25, b[1], W * 0.22, b[3])
    button(im, gb, T['ui.sg'], GREEN)
    chip = (gb[0], b[1] - H * 0.045, b[0] + b[2] - gb[0], H * 0.038)
    nine(im, 'ui_paper', chip, 3, 1, (1.0, 0.9, 0.62))
    ih = chip[3] - 8; v.put_icon(im, 'menu_strawberry_cake', (chip[0] + 8, chip[1] + 4, ih, ih), 1.0)
    text(im, (chip[0] + 14 + ih, chip[1] + chip[3] / 2), f"{T['ui.special_title']}: {T['menu.strawberry_cake']} ×3", SMALL)
    warn = (gb[0], b[1] - H * 0.082, b[0] + b[2] - gb[0], H * 0.032)
    nine(im, 'ui_paper', warn, 3, 1, (1.0, 0.8, 0.72))
    center_fit(im, warn, T['ui.shift_blocked_seats'].format(2), SMALL)
    # 지금 하면 좋은 일 한 줄 (GameGui.Shift: 특별 메뉴 띠·막힌 자리 띠 위). 가장 긴 문구들이 칸에 들어가는지도 같이 검사
    hr = (gb[0], b[1] - H * (0.045 + 0.045 + 0.037), b[0] + b[2] - gb[0], H * 0.038)
    nine(im, 'ui_paper', hr, 3, 1, (0.86, 0.95, 0.8))
    hints = [T['hint.harvest'], T['hint.buy_set'].format(T['furn.table_set2']), T['hint.place_set'].format(T['furn.table_set4']), T['hint.staff_up'].format(T['staff.barista']), T['hint.save_expand'].format('4,463'), T['hint.hire'].format(T['staff.barista']), T['hint.expand'], T['hint.plant'], T['hint.station'].format(T['station.coffee_machine'])]
    longest = max(hints, key=lambda s_: ImageDraw.Draw(im).textlength(s_, font=F(SMALL)))
    for s_ in hints:
        if s_ is not longest: center_fit(Image.new('RGBA', (4, 4)), (0, 0, hr[2] - 20, hr[3]), s_, SMALL)     # 그리지 않고 폭만 검사
    center_fit(im, (hr[0] + 10, hr[1], hr[2] - 20, hr[3]), longest, SMALL)
    # 소문 막대 글자: 보상 이름이 길어도 손님 수 글자와 안 겹치는지 (막대 폭 − 손님 수 − 여백)
    reps = [T['ui.reputation_next'].format(2850, 3000, T[k]) for k in ('menu.muffin', 'tier.retro', 'rep.guests', 'hat.beret', 'rep.gift')]
    pad_ = W * 0.025; room = W - pad_ * 2 - ImageDraw.Draw(im).textlength(T['ui.guests_now'].format(16, 16), font=F(SMALL)) - 60
    for s_ in reps: center_fit(Image.new('RGBA', (4, 4)), (0, 0, room, 10), s_, SMALL)
    qs = H * 0.04; button(im, (rx + 10, ry + 10, qs, qs), '?', GREEN)
    room_buttons(im)
    return im


def room_buttons(im):
    """GameGui.Decorate.DrawRoomButtons (영업 사이): 오른쪽 위에서 아래로 가게 · 수첩 · 꾸미기 + 작은 톱니."""
    rx, ry, rw, rh = REGION
    size = W * 0.105; step = size * 1.5; x = rx + rw - size - 6; y = ry + 6
    for ic, key in (('btn_shop', 'ui.shop'), ('btn_book', 'ui.notebook'), ('btn_brush', 'ui.decorate')):   # 집은 영업 모드에서 숨김
        v.round_btn(im, (x, y, size, size), ic, T[key], WOODL); y += step
    v.round_btn(im, (x + size * 0.2, y, size * 0.6, size * 0.6), 'btn_gear', None, (0.85, 0.83, 0.8))



def dim(im):
    """GameGui.Shift ModalDim: 결과 창·영업 방법 카드 뒤를 따뜻하게 어둡게 (2026-11-20)."""
    rx, ry, rw, rh = REGION
    ov = Image.new('RGBA', im.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov).rectangle((rx, ry, rx + rw, ry + rh), fill=(31, 20, 13, 89))
    im.alpha_composite(ov)


def screen_result():
    im = base()
    rx, ry, rw, rh = REGION
    p = (rx + rw * 0.1, ry + rh * 0.18, rw * 0.8, rh * 0.5)
    dim(im)
    nine(im, 'ui_paper', p, 3, K)
    lh = H * 0.04; y = p[1] + 14
    text(im, (p[0] + p[2] / 2, y + lh / 2), T['ui.shift_result_title'].format(12), TITLE, True, INK, 'mm'); y += lh * 1.2
    text(im, (p[0] + p[2] / 2, y + lh * 0.65), '★★☆', TITLE, True, (220, 150, 40), 'mm'); y += lh * 1.4
    text(im, (p[0] + p[2] / 2, y + lh / 2), T['ui.shift_result_line'].format(17, '1,024', '312'), FS, False, INK, 'mm'); y += lh
    text(im, (p[0] + p[2] / 2, y + lh * 0.425), T['ui.shift_best_new'].format('987'), SMALL, False, (199, 128, 26), 'mm'); y += lh * 0.95
    g = SH['starGoals']
    for ok, key, need, got in ((True, 'ui.star_missed', g['maxMissed'], 0), (True, 'ui.star_combo', g['combo'], 11), (False, 'ui.star_perfect', g['perfects'], 3)):
        center_fit(im, (p[0] + 16, y, p[2] - 32, lh * 0.85), ('★  ' if ok else '☆  ') + T[key].format(need, got), SMALL); y += lh * 0.85
    extra = T['ui.shift_result_special'].format(4) + '  ·  ' + T['ui.sg_ripe_hint']
    text(im, (p[0] + p[2] / 2, y + lh / 2), extra, SMALL, False, INK, 'mm'); content_bottom = y + lh
    bw = (p[2] - 48) / 2; by = p[1] + p[3] - lh * 1.5
    button(im, (p[0] + 16, by, bw, lh * 1.1), T['ui.shift_again'], ORANGE)
    button(im, (p[0] + p[2] - 16 - bw, by, bw, lh * 1.1), T['ui.shift_next'], (0.75, 0.7, 0.62))
    print(f'  결과 창: 글 끝 y {content_bottom:.0f} · 버튼 위 y {by:.0f} → 남는 틈 {by - content_bottom:.0f}px')
    return im


def shop(tab):
    """GameGui.Panels.DrawShop: 영업 모드 탭 = 바닥 · 기구 · 직원 · 가구."""
    im = base()
    fr = v.frame(im, f"{T['ui.shop']}   ({T['ui.coins']} 2,480)")
    tabs = [(0, 'ui.tab_floor'), (2, 'ui.tab_stations'), (3, 'ui.tab_staff'), (5, 'ui.tab_furniture')]
    tabH = H * 0.042; tabW = (fr[2] - (len(tabs) - 1) * 4) / len(tabs)
    for i, (t, key) in enumerate(tabs): button(im, (fr[0] + i * (tabW + 4), fr[1], tabW, tabH), T[key], ORANGE if t == tab else WOODL)
    bx, by, vw = fr[0], fr[1] + tabH + 8, fr[2] - 20
    rowH, headH, bw = H * 0.075, H * 0.04, W * 0.23; ix = rowH * 0.9
    y = [by]

    def head(key): text(im, (bx + 4, y[0] + headH / 2), T[key], FS, True); y[0] += headH

    def row(icon, line1, line2, btn, can=True, gold=False, staff=None):
        r = (bx, y[0], vw, rowH - 4); y[0] += rowH
        nine(im, 'ui_paper', r, 3, K, (1.0, 0.85, 0.35) if gold else None)
        if staff:   # SpriteLibrary.FitBottom: 칸 안에 정수 배율, 아래 가운데
            sp = spr('Staff', staff); box = (r[0] + 8, r[1] + 4, ix - 16, r[3] - 8)
            s_ = min(box[2] / sp.width, box[3] / sp.height); s_ = int(s_) if s_ >= 1 else s_
            sp = sp.resize((max(1, round(sp.width * s_)), max(1, round(sp.height * s_))), Image.NEAREST)
            im.alpha_composite(sp, (int(box[0] + box[2] / 2 - sp.width / 2), int(box[1] + box[3] - sp.height)))
        else: v.put_icon(im, icon, (r[0] + 8, r[1] + 6, ix - 16, r[3] - 12), 1.0)
        tw = r[2] - ix - bw - W * 0.04
        s1 = left_fit(im, (r[0] + ix, r[1], tw, r[3] * 0.5), line1, FS, True)
        s2 = left_fit(im, (r[0] + ix, r[1] + r[3] * 0.5, tw, r[3] * 0.5), line2, SMALL)
        b = (r[0] + r[2] - bw - W * 0.02, r[1] + r[3] * 0.15, bw, r[3] * 0.7)
        if btn: button(im, b, btn, ORANGE if can else (0.6, 0.57, 0.52))
        print(f'  줄 "{line1[:14]}…": 글자 칸 {tw:.0f}px · 1줄 {s1}px · 2줄 {s2}px (기본 {FS}/{SMALL})')

    if tab == 0:
        head('ui.sec_floor')
        row('hud_atmos', T['ui.expand_row_shift'].format(7, 11, 7, 14), f"{CFG['expansion']['costs'][1]:,} {T['ui.coins']} · {T['ui.expand_hint_shift']}", T['ui.expand'], gold=True)
    if tab == 2:
        head('ui.sec_stations')
        up = CFG['stationUpgrade']
        row('station_coffee', f"{T['station.coffee_machine']}  Lv 3", T['ui.station_row_machine'].format(30, 7), f"{up['costs'][2]:,}")
        row('station_oven', f"{T['station.oven']}  Lv 1", T['ui.station_row_oven_next'].format(round(up['priceBonusPerLevel'] * 100), round(up['cookSpeedPerLevel'] * 100)), f"{up['costs'][0]:,}")
        row('station_coffee', f"{T['station.coffee_machine']}  Lv 1", T['ui.station_row_machine_next'].format(round(up['priceBonusPerLevel'] * 100)), f"{up['costs'][0]:,}")
    if tab == 3:
        head('ui.sec_staff')
        st = {s['id']: s for s in CFG['staff']}
        row('staff_busser', f"{T['staff.busser']}  " + T['ui.staff_row_shift'].format(1, 60), T['staff_desc.shift_clean'], f"{st['busser']['levelCosts'][0]:,}", staff='busser')
        row('staff_server', T['staff.server'] + '  ', T['staff_desc.shift_serve'], f"{st['server']['hireCost']:,}", staff='server')
        row('staff_cook', T['staff.barista'] + '  ', T['ui.staff_requires'].format(T['staff.server']), f"{st['cook']['hireCost']:,}", can=False, staff='cook')
    return im


def wrap_text(im, rect, s, size, bold=False, draw=True):
    """IMGUI wordWrap 어림: 폭에 맞게 줄을 나눠 그림. 칸 높이를 넘으면 TINY에 적음 (잘림)."""
    d = ImageDraw.Draw(im); f = F(size, bold); lines = []; cur = ''
    for word in s.split(' '):
        trial = (cur + ' ' + word).strip()
        if d.textlength(trial, font=f) <= rect[2] or not cur: cur = trial
        else: lines.append(cur); cur = word
    if cur: lines.append(cur)
    lh = size * 1.25
    if len(lines) * lh > rect[3] + 2: TINY.append('(칸 높이 넘침) ' + s)
    if draw:
        y = rect[1] + max(0, (rect[3] - len(lines) * lh) / 2)
        for ln in lines: text(im, (rect[0], y + lh / 2), ln, size, bold); y += lh
    return len(lines)


def screen_first():
    """처음 켰을 때: 세 줄짜리 영업 방법 카드 (GameGui.Shift.DrawHowTo, brief) + 닫은 뒤 시작 버튼 위 화살표."""
    im = base(staff=False)
    rx, ry, rw, rh = REGION
    b = (rx + rw / 2 - W * 0.17, ry + rh - H * 0.085, W * 0.44, H * 0.06)
    button(im, b, T['ui.shift_start'].format(1), ORANGE); button(im, (b[0] - W * 0.25, b[1], W * 0.22, b[3]), T['ui.sg'], GREEN)
    ar = spr('Icons', 'guide_arrow'); asz = int(ar.width * 2 * 1.5)
    im.alpha_composite(ar.resize((asz, asz), Image.NEAREST), (int(b[0] + b[2] / 2 - asz / 2), int(b[1] - asz - 8)))
    p = (rx + rw * 0.06, ry + rh * 0.2, rw * 0.88, rh * 0.44)
    dim(im)
    nine(im, 'ui_paper', p, 3, K)
    lh = H * 0.034; y = p[1] + 14; pad = 16
    text(im, (p[0] + p[2] / 2, y + lh * 0.6), T['ui.howto_title'], TITLE, True, INK, 'mm'); y += lh * 1.6
    rows = (('menu_coffee', 'ui.howto1_order'), ('station_coffee', 'ui.howto1_make'), ('react_heart', 'ui.howto1_give'))
    rowH = (p[1] + p[3] - y - lh * 3.4) / len(rows)
    for ic, key in rows:
        isz = min(rowH - 6, lh * 2)
        v.put_icon(im, ic, (p[0] + pad, y + (rowH - isz) / 2, isz, isz), 1.0)
        wrap_text(im, (p[0] + pad + isz + 14, y, p[2] - pad * 2 - isz - 14, rowH), T[key], FS)
        y += rowH
    text(im, (p[0] + p[2] / 2, p[1] + p[3] - lh * 2.6), T['ui.howto1_more'], SMALL, False, INK, 'mm')
    button(im, (p[0] + p[2] / 2 - p[2] * 0.2, p[1] + p[3] - lh * 1.8, p[2] * 0.4, lh * 1.4), T['ui.howto_ok'], ORANGE)
    return im


def screen_shift_top():
    """영업 중 위쪽: 시간 띠 → 별 목표 진행 → 지금 할 일(처음 3판) 자리 — 처음 겪는 일이 뜬 6초 동안은 그 한 줄이 대신 (최대 3줄, 2026-11-20).
    폭 검사는 안내·설명 문구 전부. 그림은 처음 겪는 일이 뜬 순간."""
    im = base()
    rx, ry, rw, rh = REGION
    h = H * 0.034; r = (rx + 8, ry + 8, rw * 0.62, h)
    nine(im, 'ui_paper', r, 3, K); text(im, (r[0] + 10, r[1] + h / 2), T['ui.shift_time'].format('1:12'), FS, True)
    cr = (r[0] + r[2] + 6, r[1] - h * 0.2, rw - r[2] - 22, h * 1.4)
    nine(im, 'ui_paper', cr, 3, K, (0.35, 0.24, 0.16)); text(im, (cr[0] + cr[2] / 2, cr[1] + cr[3] / 2), T['ui.shift_combo'].format(3), int(FS * 1.4), True, (255, 217, 89), 'mm')
    y = r[1] + h + 4
    g = SH['starGoals']
    gr = (r[0], y, r[2], h * 0.85); nine(im, 'ui_paper', gr, 3, 1, (1.0, 0.97, 0.9))
    left_fit(im, (gr[0] + 10, gr[1], gr[2] - 20, gr[3]), T['ui.goal_track'].format('★', 0, g['maxMissed'], '☆', 3, g['combo'], '☆', 10, g['perfects']), SMALL)
    y += gr[3] + 4
    guides = [T['ui.guide_give'].format(T['menu.strawberry_cake']), T['ui.guide_pour'], T['ui.guide_machine'].format(T['menu.hot_choco']), T['ui.guide_pickup'].format(T['menu.muffin']), T['ui.guide_kitchen'].format(T['menu.muffin']), T['ui.guide_dish'], T['ui.guide_wait']]
    tips = [T['tip.' + k] for k in ('red', 'hands', 'combo', 'special', 'staff', 'left')]
    box = (r[0] + 10, 0, rw - 16 - 20, h * 1.25 - 4)
    for s_ in guides: wrap_text(im, box, '▶ ' + s_, SMALL, draw=False)
    for s_ in tips: wrap_text(im, box, s_, SMALL, draw=False)
    tl = (r[0], y, rw - 16, h * 1.25); nine(im, 'ui_paper', tl, 3, 1, (0.86, 0.95, 0.8))
    wrap_text(im, (tl[0] + 10, tl[1] + 2, tl[2] - 20, tl[3] - 4), max(tips, key=len), SMALL); y += tl[3] + 4
    qs = h * 1.1; button(im, (rx + rw - qs - 10, y + 2, qs, qs), '?', GREEN)
    return im


def sdesc(f):
    """GameGui.Panels.DescribeShift."""
    if f.get('chairs') and f['kind'] == 'table': return T['ui.sdesc_set'].format(len(f['chairs']))
    if f['kind'] == 'table': return T['ui.sdesc_table']
    if f['kind'] == 'seat': return T['ui.sdesc_seat_tag' if f.get('tag') else 'ui.sdesc_seat']
    parts = []
    if f['kind'] == 'tabletop': parts.append(T['ui.sdesc_top'])
    if f['atmosphere'] > 0: parts.append(T['ui.sdesc_atmos'].format(f['atmosphere']))
    who = T['ui.sdesc_tag'].format(T['tag.' + f['tag']]) if f.get('tag') else T['ui.sdesc_theme'].format(T['theme.' + f['theme']]) if f.get('theme') else ''
    if who and len(parts) < 2: parts.append(who)
    return ' · '.join(parts) if parts else T['ui.decor_kind']


def screen_shop_furniture():
    """가게 · 가구 탭: 탭 설명 두 줄 + 가구 줄(이름 · 값 / 한 줄 설명). 보이는 건 몇 줄이지만 가게에 나오는 가구 전부의 글자 폭을 검사."""
    im = base()
    fr = v.frame(im, f"{T['ui.shop']}   ({T['ui.coins']} 2,480)")
    tabs = [(0, 'ui.tab_floor'), (2, 'ui.tab_stations'), (3, 'ui.tab_staff'), (5, 'ui.tab_furniture')]
    tabH = H * 0.042; tabW = (fr[2] - (len(tabs) - 1) * 4) / len(tabs)
    for i, (t, key) in enumerate(tabs): button(im, (fr[0] + i * (tabW + 4), fr[1], tabW, tabH), T[key], ORANGE if t == 5 else WOODL)
    bx, y, vw = fr[0], fr[1] + tabH + 8, fr[2] - 20
    rowH, headH, bw, helpH = H * 0.075, H * 0.04, W * 0.23, H * 0.058; ix = rowH * 0.9
    text(im, (bx + 4, y + headH / 2), T['ui.sec_furniture'], FS, True); y += headH
    for key in ('floor', 'stations', 'staff', 'furniture'): wrap_text(im, (bx + 4, 0, vw - 8, helpH), T['ui.shop_help_' + key], SMALL, draw=False)
    wrap_text(im, (bx + 4, y - 2, vw - 8, helpH), T['ui.shop_help_furniture'], SMALL); y += helpH + 2
    furn = [f for f in json.load(open(R + 'Data/furniture.json', encoding='utf-8'))['furniture'] if f['kind'] not in ('wall', 'garden')]
    mul = CFG['shop']
    tw = vw - ix - bw - W * 0.04
    blank = Image.new('RGBA', (4, 4))
    for f in furn:                                   # 전부 폭 검사 (그리지 않음)
        m = 1 if f['kind'] in ('seat', 'table') and not f['tokenCost'] else mul['shiftPremiumMultiplier'] if f['tokenCost'] else mul['shiftDecorMultiplier']
        left_fit(blank, (0, 0, tw, 10), f"{T[f['nameKey']]}  {round(f['price'] * m):,}  ({T['ui.owned']} 2)", FS, True)
        left_fit(blank, (0, 0, tw, 10), sdesc(f), SMALL)
    show = [next(f for f in furn if f['id'] == i) for i in ('table_set2', 'basic_chair', 'beanbag', 'flower_vase', 'bookshelf', 'gramophone', 'fireplace')]
    for f in show:
        m = 1 if f['kind'] in ('seat', 'table') and not f['tokenCost'] else mul['shiftPremiumMultiplier'] if f['tokenCost'] else mul['shiftDecorMultiplier']
        rr = (bx, y, vw, rowH - 4); y += rowH; nine(im, 'ui_paper', rr, 3)
        try:
            sp = spr('Furniture', f['id']); sp = sp.crop(sp.getbbox()); kk = min((ix - 12) / sp.width, (rr[3] - 12) / sp.height)
            sp = sp.resize((max(1, int(sp.width * kk)), max(1, int(sp.height * kk))), Image.NEAREST)
            im.alpha_composite(sp, (int(rr[0] + 6 + (ix - 12 - sp.width) / 2), int(rr[1] + (rr[3] - sp.height) / 2)))
        except Exception: pass
        left_fit(im, (rr[0] + ix, rr[1], tw, rr[3] * 0.5), f"{T[f['nameKey']]}  {round(f['price'] * m):,}", FS, True)
        left_fit(im, (rr[0] + ix, rr[1] + rr[3] * 0.5, tw, rr[3] * 0.5), sdesc(f), SMALL)
        button(im, (rr[0] + rr[2] - bw - W * 0.02, rr[1] + rr[3] * 0.15, bw, rr[3] * 0.7), T['ui.buy'], ORANGE)
    return im


if __name__ == '__main__':
    shots = []
    for name, f in (('⓪ 처음 켰을 때', screen_first), ('① 영업 전', screen_idle), ('①-2 영업 중 위쪽', screen_shift_top), ('② 결과 창', screen_result), ('③ 가게·직원', lambda: shop(3)), ('④ 가게·바닥', lambda: shop(0)), ('⑤ 가게·기구', lambda: shop(2)), ('⑥ 가게·가구', screen_shop_furniture)):
        print(name); shots.append(f())
    sheet = Image.new('RGBA', (len(shots) * (W + 20) - 20, H), (255, 255, 255, 255))
    for i, s in enumerate(shots): sheet.paste(s, (i * (W + 20), 0))
    sheet.convert('RGB').resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS).save(OUT)
    if TINY:
        print('글자가 12px까지 줄어든 곳 (문구를 줄이거나 줄을 나눠야 함):'); [print('  -', t) for t in TINY]; sys.exit(1)
    print('ok', OUT)
