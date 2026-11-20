"""꾸며진 카페 목업 (2026-11-20, 사용자 "주방에 가구, 테이블 의자 등 배치한 화면과, 테이블도 가로가 아닌 세로로 … 꾸며진 상태의 목업").
A = 지금 게임으로 할 수 있는 배치(넓힌 카페 7×14: 4인·2인 세트 · 1인 테이블 + 사방 의자 · 벽 쪽 가구 · 테이블 소품 · 깔개 · 손님 · 직원).
B = 세로 테이블 시안: drafts/mockup/table_long_v.png(1칸 테이블 그림의 몸통을 한 칸 늘림) — 게임에는 아직 없음.
배치 숫자는 게임과 같음(칸 48×24 · 기준점 sprite_layout · 손님 SitPos: 앞 −17 · 옆 ±6 · 뒤 +6 · 의자 판 +12).
사용: python3 tools/design/v6_decorated_mockup.py [out.png]
"""
import json, os, sys
OUT = sys.argv[1] if len(sys.argv) > 1 else 'docs/design/drafts/꾸민_카페_비교.png'
MODE = sys.argv[2] if len(sys.argv) > 2 else ''
sys.argv = [sys.argv[0], '/dev/null']
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import v6_ui_preview as u
from v6_ui_preview import W, H, T, REGION, spr, cellc, place, F, text
from PIL import Image, ImageDraw

C6 = json.load(open(u.R + 'Data/cafe_v6.json', encoding='utf-8')); PPU = C6['ppu']; D = C6['depths'][1]   # 한 번 넓힌 카페 (7×14)
LAY = json.load(open(u.R + 'Data/sprite_layout.json', encoding='utf-8')); GP = (LAY['guestPivotX'], LAY['guestPivotY'])
LONG_V = Image.open('docs/design/drafts/mockup/table_long_v.png').convert('RGBA')


def render(items, scroll=0.0, view=None):
    """items = [(층 y, 순서, 그리기(layer, r, H1))] → 방 영역 그림 (scroll: 위에서부터 내린 비율 0~1)."""
    bg = spr('Room', D['day'])
    W1, H1 = round(bg.width / PPU), round(bg.height / PPU)
    r = {'pivotX': D['pivotX'] / PPU, 'pivotY': D['pivotY'] / PPU}
    layer = Image.new('RGBA', (W1, H1), (0, 0, 0, 0))
    for _, _, f in sorted(items, key=lambda t: (t[0], t[1])): f(layer, r, H1)
    # view = (왼쪽 월드 x, 보이는 폭) — 없으면 게임 지금처럼 배경 폭 전체(viewW)를 화면 폭에 맞춤
    x0, vw = view if view else (-r['pivotX'], D['viewW'])
    k = REGION[2] / vw
    full = bg.resize((round(W1 * k), round(H1 * k)), Image.LANCZOS)
    full.alpha_composite(layer.resize(full.size, Image.NEAREST))
    left = int((r['pivotX'] + x0) * k)
    top = int((full.height - REGION[3]) * scroll)
    return full.crop((left, top, left + int(REGION[2]), top + int(REGION[3])))


def at(layer, r, H1, im, wx, wy, pivx, pivy, flip=False):
    if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT); pivx = im.width - pivx
    layer.alpha_composite(im, (int(round(r['pivotX'] + wx - pivx)), int(round(H1 - r['pivotY'] - wy - (im.height - pivy)))))


GRADE = None   # (s, v) 주면 가구 그림을 harmonize_px.grade로 (비교용)
_cache = {}


def furn_img(fid):
    if GRADE is None: return None
    if (fid, GRADE) not in _cache:
        import harmonize_px as hp
        _cache[(fid, GRADE)] = hp.grade(spr('Furniture', fid), *GRADE)
    return _cache[(fid, GRADE)]


def furn(fid, x, y, order=0):
    def f(layer, r, H1):
        g = furn_img(fid)
        if g is None: place(layer, r, fid, *cellc(x, y)); return
        pv = next(q for q in LAY['furniture'] if q['id'] == fid)
        at(layer, r, H1, g, *cellc(x, y), pv['x'], pv['y'])
    return (y, order, f)


def chair(face, x, y):   # face: py(뒤 자리, 앞을 봄) · my(앞 자리, 등) · px(테이블 왼쪽, 오른쪽을 봄) · mx(테이블 오른쪽, 왼쪽을 봄)
    return furn('basic_chair_' + face, x, y, 0)


def guest(gid, face, x, y):
    """CafeRoomView.SitPos: 의자 판 +12, 앞 −17(테이블 쪽) · 옆 ±6 · 뒤 +6. 옆모습 그림은 왼쪽을 봄 → 오른쪽 보기면 뒤집기."""
    wx, wy = cellc(x, y)
    if face == 'py': name, dx, dy, flip = gid, 0, 12 - 17, False
    elif face == 'px': name, dx, dy, flip = gid + '_side', 6, 12, True
    elif face == 'mx': name, dx, dy, flip = gid + '_side', -6, 12, False
    else: name, dx, dy, flip = gid + '_back', 0, 12 + 6, False
    return (y, 1, lambda layer, r, H1: at(layer, r, H1, spr('Guests', name), wx + dx, wy + dy, GP[0], GP[1], flip))


def actor(folder, name, x, y, flip=False):
    wx, wy = cellc(x, y)
    return (y, 1, lambda layer, r, H1: at(layer, r, H1, spr(folder, name), wx, wy, spr(folder, name).width / 2, 1, flip))


def top_item(fid, x, y):   # 테이블 소품: 테이블 칸 위
    return furn(fid, x, y, 3)


def long_table_v(x, y_front):
    wx, wy = cellc(x, y_front)
    return (y_front, 2, lambda layer, r, H1: at(layer, r, H1, LONG_V, wx, wy, 24.5, 4))


def common():
    """둘이 같이 쓰는 것: 카운터 앞 사장님 · 직원 · 위쪽 세트 둘 · 벽 쪽 가구 · 깔개."""
    it = [actor('Owner', 'owner_front', 2, 2), actor('Staff', 'cook', 0, 2), actor('Staff', 'server_side', 3, 7), actor('Staff', 'busser', 4, 12)]
    # 4인 세트 (x1~2, y5) · 2인 세트 (x4~5, y5)
    it += [chair('py', 1, 4), chair('py', 2, 4), chair('px', 0, 5), chair('mx', 3, 5), furn('table_wide', 1, 5, 2), top_item('flower_vase', 2, 5)]
    it += [guest('cat_a', 'py', 1, 4), guest('rabbit_a', 'py', 2, 4), guest('dog_a', 'px', 0, 5), guest('squirrel_a', 'mx', 3, 5)]
    it += [chair('py', 4, 4), chair('py', 5, 4), furn('table_wide', 4, 5, 2), top_item('cake_stand', 4, 5), guest('penguin_a', 'py', 5, 4)]
    # 벽 쪽 가구 · 깔개
    it += [furn('monstera', 6, 3), furn('gramophone', 6, 6), furn('bookshelf', 0, 7), furn('floral_lamp', 6, 10),
           furn('fireplace', 0, 12), furn('jukebox', 6, 13), furn('velvet_armchair', 1, 13), furn('white_rug', 3, 12, -1), furn('wildflower', 5, 3)]
    return it


def plan_a():
    it = common()
    # 1인 테이블 + 사방 의자 (x2, y9) · 1인 테이블 + 셋 (x5, y9)
    it += [chair('py', 2, 8), chair('px', 1, 9), chair('mx', 3, 9), chair('my', 2, 10), furn('table', 2, 9, 2), top_item('candle', 2, 9)]
    it += [guest('bear_b', 'py', 2, 8), guest('owl_a', 'px', 1, 9), guest('hedgehog_a', 'my', 2, 10)]
    it += [chair('py', 5, 8), chair('px', 4, 9), chair('my', 5, 10), furn('table', 5, 9, 2), top_item('mini_cactus', 5, 9), guest('bear_a', 'px', 4, 9)]
    return it


def plan_b():
    it = common()
    # 세로 긴 테이블 둘 (x2 · x5, y8~9), 양옆에 의자 둘씩
    for x, gl, gr in ((2, ('bear_b', 'owl_a'), ('hedgehog_a', None)), (5, ('bear_a', None), (None, 'cat_a'))):
        for i, y in enumerate((8, 9)):
            it += [chair('px', x - 1, y), chair('mx', x + 1, y)]
            if gl[i]: it.append(guest(gl[i], 'px', x - 1, y))
            if gr[i]: it.append(guest(gr[i], 'mx', x + 1, y))
        it.append(long_table_v(x, 9))
    it += [top_item('book_stack', 2, 9), top_item('candle', 5, 9)]
    return it


def plan_c():
    """덜어낸 배치: 한 테마(숲 · 나무색)로 가구 넷, 세트 둘 + 2인 테이블 하나, 빈 바닥을 남김."""
    it = [actor('Owner', 'owner_front', 2, 2), actor('Staff', 'server_side', 3, 7)]
    it += [chair('py', 1, 4), chair('py', 2, 4), furn('table_wide', 1, 5, 2), top_item('flower_vase', 2, 5), guest('cat_a', 'py', 1, 4), guest('rabbit_a', 'py', 2, 4)]
    it += [chair('py', 4, 4), chair('py', 5, 4), furn('table_wide', 4, 5, 2), guest('penguin_a', 'py', 5, 4)]
    it += [chair('py', 3, 9), chair('my', 3, 10), furn('table', 3, 9, 2), top_item('mini_cactus', 3, 9), guest('bear_b', 'py', 3, 8)]
    it += [furn('monstera', 0, 3), furn('bookshelf', 0, 8), furn('wildflower', 6, 3), furn('herbarium_shelf', 6, 8)]
    return it


def screen(items, scroll, title_note, view=None):
    im = u.base(staff=False)
    im.paste(render(items, scroll, view), (int(REGION[0]), int(REGION[1])))
    u.room_buttons(im)
    return im


if __name__ == '__main__':
    BIG = (-12, 7 * 48 + 24)
    if MODE == 'grade':   # 가구 색 맞추기 비교
        shots = []
        for name, g in (('지금 색', None), ('조금 (채도 -12%, 밝게 15%)', (0.12, 0.15)), ('중간 (-18%, 22%) ← 적용', (0.18, 0.22)), ('많이 (-28%, 32%)', (0.28, 0.32))):
            GRADE = g; shots.append((name, screen(plan_a(), 0.0, '', BIG)))
    else:
        shots = [('지금 (A)', screen(plan_a(), 0.0, '')),
                 ('① 덜어내기', screen(plan_c(), 0.0, '')),
                 ('② 덜어내기 + 카페 크게', screen(plan_c(), 0.0, '', BIG)),
                 ('③ 지금 배치 + 카페 크게', screen(plan_a(), 0.0, '', BIG))]
    lab = 90
    sheet = Image.new('RGB', (len(shots) * (W + 40) + 40, H + lab + 80), (246, 240, 230))
    d = ImageDraw.Draw(sheet)
    for i, (name, im) in enumerate(shots):
        x = 40 + i * (W + 40)
        d.text((x, 40), name, font=F(48, True), fill=(70, 50, 38))
        sheet.paste(im.convert('RGB'), (x, 40 + lab))
    sheet = sheet.resize((sheet.width * 2 // 5, sheet.height * 2 // 5), Image.LANCZOS)
    sheet.save(OUT); print('ok', OUT, sheet.size)
