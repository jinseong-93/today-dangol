"""Unity용 3/4 탑다운(위에서 비스듬히) 그림 내보내기 — 2026-11-04 쿼터뷰에서 바꿈 (사용자: 세로로 긴 카페).
같은 복셀 모델(furniture_px · decor_px)을 '윗면 + 앞면'으로 그린다. 칸 하나 = 가로 48px × 깊이 24px(윗면이 반만 보임),
높이는 복셀당 3px(쿼터뷰 그림과 같은 비율). 월드 좌표(Unity): 바닥 뒤-왼쪽 모서리 = (0,0), 칸 (x,y) 중심 = (x*48+24, -(y*24+12)).

만드는 것
- Sprites/Furniture/{id}.png : 바닥 가구·테이블(둥근·긴)·의자 4방향·테이블 소품·세트 아이콘 (기준점 = 칸 바닥 가운데)
- Sprites/Furniture/{id}_W.png : 벽 장식 (뒷벽 정면, 기준점 = 그 벽 칸 아래 가운데)
- Sprites/Room/room_td_{가로}x{깊이}[_{인테리어}].png, home_td[_{인테리어}].png : 뒷벽 + 바닥 + 앞 데크(입구 발매트·사장님 자리)
- Resources/Data/sprite_layout.json : 기준점·방 크기
사용: python3 tools/design/export_topdown.py <저장소 루트>
"""
import os, sys, json, math
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import furniture_px as fp
import decor_px as dp
import outdoor_px as op
import interior_px as ip
from village_grade import village_look
import gem_interior as gi

ROOT = sys.argv[1] if len(sys.argv) > 1 else '.'
SPR = os.path.join(ROOT, 'Assets/Resources/Sprites')
C, TOP, FRONT = 6, 3, 3            # 복셀 가로 6px, 윗면 3px, 높이 3px
CW, CD = 8 * C, 8 * TOP            # 칸 48 × 24
WALL_H, SIDE, PORCH = 112, 6, 24   # 뒷벽 높이, 옆벽 두께, 앞 데크 깊이
hx, mix, tone, INK = fp.hx, fp.mix, fp.tone, fp.INK


def outline(im):
    p = im.load(); snap = im.copy().load(); w, h = im.size
    for y in range(h):
        for x in range(w):
            if snap[x, y][3]: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + dx, y + dy
                if 0 <= X < w and 0 <= Y < h and snap[X, Y][3]:
                    p[x, y] = mix(snap[X, Y][:3], INK, .55) + (255,); break
    return im


SHADOW_IN = (90, 60, 40, 52)       # 실내 그림자: 바닥 색을 따뜻하게 어둡게 (방 안 벽 밑 그림자와 같은 색)
LIGHT2 = lambda c: mix(c, (255, 255, 255), 0.45)
DARK1 = lambda c: mix(c, INK, 0.24)


def render_td(vox, cells_x=1, shadow=True):
    """복셀 → 탑다운 그림. 반환 (그림, 기준점 x, 기준점 y(위에서부터)) — 기준점 = 첫 칸 바닥 가운데.
    도트 규칙(2026-11-05, 야외와 같게): 빛은 왼쪽 위 — 윗면 뒤·왼쪽 가장자리 밝게(테두리 빛), 오른쪽 면 어둡게,
    바닥 가까운 앞면은 디더링으로 어둡게, 바닥에 오른쪽 아래로 그림자(키 높이에 비례)."""
    zmax = max([z for (_, _, z) in vox] + [0])
    PADR, PADB = 12, 5
    w = cells_x * CW + 8 + PADR
    h = 8 * TOP + (zmax + 2) * FRONT + 8 + PADB
    obj = Image.new('RGBA', (w, h), (0, 0, 0, 0)); p = obj.load()
    oy = h - 4 - PADB - FRONT               # y=7 줄, z=0 복셀 앞면 윗선
    for (x, y, z) in sorted(vox, key=lambda v: (v[1], v[2])):
        col = vox[(x, y, z)]
        sx = 4 + x * C; sy = oy - (7 - y) * TOP - z * FRONT
        open_l, open_r, open_b = (x - 1, y, z) not in vox, (x + 1, y, z) not in vox, (x, y - 1, z) not in vox
        if (x, y, z + 1) not in vox:
            for i in range(C):
                for j in range(TOP):
                    X, Y = sx + i, sy - TOP + j
                    c = tone(col, 1)
                    if j == 0 and open_b: c = LIGHT2(col)
                    elif i == 0 and open_l and op.bayer(X, Y) > 0.35: c = LIGHT2(col)
                    elif i == C - 1 and open_r: c = col
                    if 0 <= X < w and 0 <= Y < h: p[X, Y] = c + (255,)
        if (x, y + 1, z) not in vox:
            for i in range(C):
                for j in range(FRONT):
                    X, Y = sx + i, sy + j
                    c = col
                    if j == FRONT - 1: c = DARK1(col)
                    elif z == 0 and op.bayer(X, Y) > 0.5: c = DARK1(col)        # 바닥 가까이 어둡게
                    if i == C - 1 and open_r: c = DARK1(col)
                    elif i == 0 and open_l and j == 0: c = tone(col, 1)
                    if 0 <= X < w and 0 <= Y < h: p[X, Y] = c + (255,)
    outline(obj)
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    if shadow and zmax > 0:
        cols, pts = {}, set()
        for (x, y, z) in vox: cols[(x, y)] = max(cols.get((x, y), 0), z + 1)
        for (x, y), zh in cols.items():
            off = min(6, round(zh * FRONT * 0.22)); offy = 1 + off // 3
            floor_y = oy - (7 - y) * TOP + FRONT - TOP
            for i in range(-1, C + 1):
                for j in range(TOP):
                    pts.add((4 + x * C + i + off, floor_y + j + offy))
        sp = im.load()
        for (X, Y) in pts:
            edge = any((X + a, Y + b) not in pts for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge and op.bayer(X, Y) < 0.5: continue          # 가장자리는 디더링으로 부드럽게
            if 0 <= X < w and 0 <= Y < h: sp[X, Y] = SHADOW_IN
    im.alpha_composite(obj)
    return im, 4 + 4 * C, oy + FRONT - 4 * TOP


def save_sprite(name, im, px, py, pivots, flat=False, seat_lift=0, look=True):
    if look: im = village_look(im)   # v4 1단계(2026-11-07): 마을 색·부드러운 음영으로 (village_grade.py — '카페 안이 다른 게임 같다')
    bb = im.getbbox()
    if bb:
        l, t, r, b = bb; im = im.crop(bb); px -= l; py -= t
    im.save(os.path.join(SPR, 'Furniture', f'{name}.png'))
    pivots.append({'id': name, 'x': px, 'y': im.height - py, 'flat': flat, 'seatLift': seat_lift})


def wide_table():
    """2인 세트용 긴 테이블 (가로 두 칸)."""
    v = fp.V()
    for (x, y) in ((2, 2), (13, 2), (2, 5), (13, 5)): v.box(x, y, 0, x, y, 3, fp.WD)
    v.box(1, 1, 4, 14, 6, 4, fp.W_)
    return v


def wall_art(w2):
    """벽 장식 2D 그림(u, z, d) → 뒷벽 정면 그림. 반환 (그림, 기준점 x, y(위에서부터)) — 기준점 = 벽 칸 아래 가운데."""
    Z0, ZP = 15, C                            # 벽은 정면이라 높이도 복셀당 6px(둥근 시계가 둥글게), z 18이 징두리판 바로 위
    pts = {(u, z): (c, d) for (u, z, d), c in w2.items()}
    zs = [z for (_, z) in pts]; zmax = max(zs)
    w, h = CW + 8, (zmax - Z0 + 2) * ZP + 8
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); p = im.load()
    for (u, z), (c, d) in sorted(pts.items(), key=lambda t: t[1][1]):
        col = tone(c, 1) if d > 0 else c
        for i in range(C):
            for j in range(ZP):
                X, Y = 4 + u * C + i, h - 4 - (z - Z0 + 1) * ZP + j
                if 0 <= X < w and 0 <= Y < h: p[X, Y] = col + (255,)
    outline(im)
    # 벽에 드리운 그림자 (오른쪽 아래로 2·3px)
    sh = Image.new('RGBA', im.size, (0, 0, 0, 0)); a = im.split()[3]
    sh.paste(Image.new('RGBA', im.size, SHADOW_IN), (2, 3), a)
    sh.alpha_composite(im)
    return sh, 4 + 4 * C, h - 4


pivots = []
models = dict((fid, f) for fid, _, _, f in fp.MODELS)
SEAT_LIFT = ip.SEAT_LIFT
# 2026-11-06 (사용자 "졸라구리다" — 가구 그림 자체·손님과 크기): 실내 가구는 복셀 대신 손그림 도트(interior_px)로.
# 의자·테이블을 앉은 손님 크기에 맞춰 낮춤(앉는 판 9px·테이블 윗면 16px). 복셀 모델은 interior_px에 없는 것만 씀.
def floor_sprite(fid, vox):
    if fid in ip.DRAW: return ip.sprite(fid)
    return render_td(vox(), shadow=not fid.endswith('rug'))

# ---- 바닥 가구 30 + 테이블 + 긴 테이블
for fid, f in models.items():
    im, px, py = floor_sprite(fid, f)
    save_sprite(fid, im, px, py, pivots, flat=fid in ip.FLAT or fid.endswith('rug'), seat_lift=SEAT_LIFT.get(fid, 0))
im, px, py = ip.sprite('table'); save_sprite('table', im, px, py, pivots)
im, px, py = ip.sprite('table_wide'); save_sprite('table_wide', im, px, py, pivots)
# ---- 의자 4방향 (붙은 테이블을 바라봄): py = 앞(아래)을 봄 = 테이블 뒤 자리
for facing in ('px', 'py', 'mx', 'my'):
    im, px, py = ip.sprite(f'basic_chair_{facing}')
    save_sprite(f'basic_chair_{facing}', im, px, py, pivots, seat_lift=SEAT_LIFT['basic_chair'])
# ---- 테이블 소품·스툴, 벽 장식
for fid, name, kind, tag, theme, price, atmos, f in dp.DECOR:
    if kind == 'wall':
        im, px, py = ip.WALL_DRAW[fid]() if fid in ip.WALL_DRAW else wall_art(f())
        save_sprite(f'{fid}_W', im, px, py, pivots)
    else:
        im, px, py = floor_sprite(fid, f); save_sprite(fid, im, px, py, pivots, seat_lift=SEAT_LIFT.get(fid, 0))

# ---- v4 3단계(2026-11-07): Gemini 가구 (gem_refs/furniture/cut1·cut1b, tools/design/gem_furniture_cut.py) — 있으면 손그림을 덮어씀
# 사용자가 이 폴더의 그림을 손으로 고치면 그대로 쓰임(여기서는 읽기만). 기준점 = 아래 가운데. 긴 테이블은 둥근 테이블을 늘려 만듦(아래 'wide').
GEM_DIR = os.path.join(ROOT, 'docs/design/gem_refs/furniture')
GEM = {'table': 'cut1/table', 'basic_chair': 'cut1b/basic_chair_front', 'basic_chair_py': 'cut1b/basic_chair_front',
       'basic_chair_my': 'cut1b/basic_chair_back', 'basic_chair_mx': 'cut1b/basic_chair_side|flip', 'basic_chair_px': 'cut1b/basic_chair_side',   # side 원본은 오른쪽을 봄 (2026-11-16: 거꾸로 붙어 옆 의자가 테이블을 등졌음)
       'table_wide': 'cut1/table|wide',
       'wood_stool': 'cut1/wood_stool', 'monstera': 'cut1/monstera', 'wildflower': 'cut1/wildflower', 'beanbag': 'cut1b/beanbag',
       # 2차 숲(2026-11-07, 칸이 안 맞아 덩어리로 자름 — gem_furniture_cut.py blobs). 작은 것은 거친 격자로 잘라 크기 맞춤(소품 13·15, 스툴·벽 선반 12)
       'bookshelf': 'cut2/bookshelf', 'fruit_basket': 'cut2/fruit_basket', 'fireplace': 'cut2/fireplace', 'log_deco': 'cut2/log_deco',
       'mushroom_stool': 'cut2/mushroom_stool', 'mini_cactus': 'cut2/mini_cactus', 'book_stack': 'cut2/book_stack',
       'plant_shelf_W': 'cut2/plant_shelf', 'frame_hill_W': 'cut2/frame_hill',
       # 새 가구 묶음 7·8 (2026-11-07, tools/design/cut_new_furniture.py) — 임시 그림(색 돌린 것)을 덮어씀
       'acorn_cookie_jar': 'cut7/acorn_cookie_jar', 'hanging_fern_W': 'cut7/hanging_fern', 'herbarium_shelf': 'cut7/herbarium_shelf',
       'bluebell_bucket': 'cut7/bluebell_bucket', 'moss_bench': 'cut7/moss_bench', 'bunny_lantern': 'cut7/bunny_lantern',
       'treehouse_bookcase': 'cut7/treehouse_bookcase', 'mushroom_lamps': 'cut7/mushroom_lamps', 'owl_cuckoo_clock_W': 'cut7/owl_cuckoo_clock',
       'shell_cookie_tray': 'cut8/shell_cookie_tray', 'coral_pot': 'cut8/coral_pot', 'seaglass_vase': 'cut8/seaglass_vase',
       'ship_wheel_W': 'cut8/ship_wheel', 'jellyfish_tank': 'cut8/jellyfish_tank',
       'record_crate': 'cut9/record_crate', 'velvet_armchair': 'cut9/velvet_armchair', 'donut_display': 'cut9/donut_display',
       'typewriter_desk': 'cut9/typewriter_desk', 'floral_lamp': 'cut9/floral_lamp', 'retro_tv': 'cut9/retro_tv',
       'jukebox': 'cut9/jukebox', 'pinball': 'cut9/pinball', 'rotary_phone': 'cut9/rotary_phone',
       # 옛 손그림 바다 가구 9개 (묶음 3, 2026-11-07)
       'seaweed_tank': 'cut3/seaweed_tank', 'shell_cushion': 'cut3/shell_cushion', 'conch_music_box': 'cut3/conch_music_box',
       'shell_lamp': 'cut3/shell_lamp', 'lifebuoy_deco': 'cut3/lifebuoy_deco', 'sailboat_model': 'cut3/sailboat_model',
       'frame_sea_W': 'cut3/frame_sea', 'porthole_W': 'cut3/porthole', 'shell_dish': 'cut3/shell_dish',
       # 옛 손그림 레트로 가구 9개 (묶음 4, 2026-11-07) — 체크 러그는 Gemini 색으로 코드 손그림(cut_new_furniture.checker_rug)
       'magazine_rack': 'cut4/magazine_rack', 'rose_vase': 'cut4/rose_vase', 'gramophone': 'cut4/gramophone',
       'cookie_stand': 'cut4/cookie_stand', 'neon_sign': 'cut4/neon_sign', 'check_rug': 'cut4/check_rug',
       'retro_clock': 'cut4/retro_clock', 'retro_poster_W': 'cut4/retro_poster', 'wall_lamp_W': 'cut4/wall_lamp',
       # 옛 손그림 공용 가구 (묶음 5, 2026-11-08) — 흰 러그·다트판은 Gemini 색으로 코드 손그림. 초 선반·심플 선반은
       # Gemini가 벽 선반으로 그려 바닥에 놓으면 판자만 뜸 → 묶음 6에 '서 있는 선반'으로 다시 요청, 그때까지 옛 손그림
       'curtain': 'cut5/curtain', 'sound_panel': 'cut5/sound_panel', 'dartboard': 'cut5/dartboard', 'skylight': 'cut5/skylight',
       'white_rug': 'cut5/white_rug', 'flower_vase': 'cut5/flower_vase', 'candle': 'cut5/candle',
       # 묶음 6 (2026-11-08): 케이크·벽시계·서 있는 칠판 + 서 있는 초 장식장·유리병 선반 (묶음 5의 벽 선반 대신)
       'cake_stand': 'cut6/cake_stand', 'wall_clock_W': 'cut6/wall_clock', 'menu_board': 'cut6/menu_board',
       'candle_shelf': 'cut6/candle_shelf', 'simple_shelf': 'cut6/simple_shelf',
       # 묶음 8 다시(8b, 2026-11-08): 임시 그림(바탕 가구 색 바꾸기)이던 바다 가구 4개
       'logbook_stand': 'cut8b/logbook_stand', 'anchor_stool': 'cut8b/anchor_stool', 'whale_sofa': 'cut8b/whale_sofa',
       'lighthouse_lamp': 'cut8b/lighthouse_lamp'}
GEM_SEAT = {'basic_chair': 12, 'basic_chair_py': 12, 'basic_chair_my': 12, 'basic_chair_mx': 12, 'basic_chair_px': 12, 'wood_stool': 12, 'beanbag': 8, 'mushroom_stool': 12, 'moss_bench': 12, 'velvet_armchair': 12, 'shell_cushion': 8, 'anchor_stool': 12, 'whale_sofa': 8}
import new_furniture_v4 as _nfv
_NEW_BASE = {_nfv.sprite_name(n[0], n[2]): _nfv.sprite_name(n[8], n[2]) for n in _nfv.NEW}   # 새 가구 → 임시 그림 바탕 (높이 기준을 빌림)
_GEM_TABLETOP = {f['id'] for f in json.load(open(os.path.join(ROOT, 'Assets/Resources/Data/furniture.json')))['furniture'] if f['kind'] == 'tabletop'}
# 테이블: 크림 윗면(1b)은 실제 화면에서 음영 없는 '흰 알약'처럼 보여(검토 4/10, 2026-11-07) 1차 나무 테이블(나뭇결·음영)로 되돌림 — 색은 민트 의자가 맡음
def _table_top(path):
    t = Image.open(path).convert('RGBA'); a_ = t.split()[3].load()
    end = next((y for y in range(t.height // 3, t.height) if sum(1 for x in range(t.width) if a_[x, y]) < t.width * 0.4), t.height // 2)
    return t.height - end // 2          # 윗면 가운데 높이(바닥에서)
GEM_TABLE_TOP = _table_top(os.path.join(ROOT, 'docs/design/gem_refs/furniture/cut1/table.png'))   # 손그림 TABLE_TOP 16
gem_used = set()
for fid, rel in GEM.items():
    path, _, opt = rel.partition('|')
    fp_ = os.path.join(GEM_DIR, path + '.png')
    if not os.path.exists(fp_): continue
    im = Image.open(fp_).convert('RGBA')
    if opt == 'flip': im = im.transpose(Image.FLIP_LEFT_RIGHT)
    if opt == 'wide':
        # 긴 테이블(칸 2개): Gemini가 두 번 다 비스듬하게 그려서(2026-11-07) 둥근 나무 테이블로 만듦 —
        # 윗면(TOP_ROWS 줄까지)은 가운데 한 열을 48px 늘려 긴 타원으로, 기둥·받침은 원래 것을 가운데에 하나.
        # 윗면이 끝나는 줄 = 불투명 폭이 그림 폭의 40% 아래로 처음 떨어지는 줄(기둥 시작)
        a_ = im.split()[3].load()
        TOP_ROWS = next((y for y in range(im.height // 3, im.height) if sum(1 for x in range(im.width) if a_[x, y]) < im.width * 0.4), im.height // 2)
        mid = im.width // 2
        wide = Image.new('RGBA', (im.width + 48, im.height))
        top = im.crop((0, 0, im.width, TOP_ROWS))
        wide.alpha_composite(top.crop((0, 0, mid, TOP_ROWS)), (0, 0))
        col = top.crop((mid, 0, mid + 1, TOP_ROWS))
        for k in range(48): wide.alpha_composite(col, (mid + k, 0))
        wide.alpha_composite(top.crop((mid, 0, im.width, TOP_ROWS)), (mid + 48, 0))
        wide.alpha_composite(im.crop((0, TOP_ROWS, im.width, im.height)), (24, TOP_ROWS))
        im = wide
    old = next((q for q in pivots if q['id'] == fid), None)
    if old is None and fid in _NEW_BASE: old = next((q for q in pivots if q['id'] == _NEW_BASE[fid]), None)   # 새 가구는 손그림이 없어 바탕 가구 높이
    pivots[:] = [q for q in pivots if q['id'] != fid]
    if old is not None and (fid.endswith('_W') or fid in _GEM_TABLETOP):
        # 벽 장식·테이블 소품(2차, 2026-11-07): 손그림과 같은 높이(그림 아랫변 ~ 기준점 거리)에 둠. 바닥 그림자 대신
        # 벽 장식은 손그림처럼 벽에 드리운 그림자(오른쪽 아래 2·3px), 소품은 그림자 없음
        if fid.endswith('_W'):
            sh = Image.new('RGBA', (im.width + 3, im.height + 3)); a_ = im.split()[3]
            sh.paste(Image.new('RGBA', im.size, SHADOW_IN), (2, 3), a_); sh.alpha_composite(im); im = sh
        save_sprite(fid, im, (im.width - (3 if fid.endswith('_W') else 0)) / 2, im.height - (old['y'] + (3 if fid.endswith('_W') else 0)), pivots, look=False)   # 그림자 3줄만큼 아래로 커졌으니 기준점도 3 위로
        gem_used.add(fid); continue
    if fid.endswith('rug') or fid in ip.FLAT:      # 러그·채광창: 바닥에 납작(그림자 없음), 기준점 = 가운데
        save_sprite(fid, im, im.width / 2, im.height / 2, pivots, flat=True, look=False); gem_used.add(fid); continue
    # 바닥 그림자(오른쪽 아래, 반투명 갈색 타원) — Gemini 그림엔 그림자가 없어 '바닥에 붙인 스티커' 같았음(검토 2026-11-07).
    # 그림 아래로 4px 늘려 그리고 기준점은 원래 바닥(아래에서 4px 위)에 둠. 알파 60이라 그림 검사(외곽선·잡티, 알파 100 초과만 봄)에 안 걸림.
    sh = Image.new('RGBA', (im.width + 4, im.height + 4)); ImageDraw.Draw(sh).ellipse([3, im.height - 4, im.width + 2, im.height + 3], fill=(110, 70, 40, 60))
    sh.alpha_composite(im, (0, 0)); im = sh
    # 긴 테이블은 왼쪽(주) 칸 가운데에 그려짐(CafeRoomView) → 기준점을 가운데에서 반 칸(24) 왼쪽으로
    pvx = (im.width - 4) / 2 - 24 if opt == 'wide' else (im.width - 4) / 2
    save_sprite(fid, im, pvx, im.height - 4, pivots, seat_lift=GEM_SEAT.get(fid, 0), look=False)
    gem_used.add(fid)
if 'table' in gem_used:
    # 테이블 소품(꽃병·선인장…)은 테이블 윗면 높이에 맞춰 그려져 있음 → 새 테이블이 높아진 만큼 올림
    tabletop_ids = {f['id'] for f in json.load(open(os.path.join(ROOT, 'Assets/Resources/Data/furniture.json')))['furniture'] if f['kind'] == 'tabletop'}
    for q in pivots:
        if q['id'] in tabletop_ids: q['y'] -= GEM_TABLE_TOP - ip.TABLE_TOP

# ---- v4 카페 배경에서 떼어 낸 벽 장식(2026-11-07, gem_interior.wall_cutouts): 메뉴판·컵 선반 → {id}_W4 (CafeRoomView가 v4 방에서 먼저 씀)
# 기준점 = 그림 아래 가운데에서 30 아래(다른 벽 장식과 비슷한 높이) — 실제 높이는 config.town.wallAnchors 자리가 정함. 벽 그림자도 손그림처럼.
if os.path.exists(gi.BASE):
    for fid, (cim, _) in gi.wall_cutouts().items():
        sh = Image.new('RGBA', (cim.width + 3, cim.height + 3)); sh.paste(Image.new('RGBA', cim.size, SHADOW_IN), (2, 3), cim.split()[3]); sh.alpha_composite(cim)
        pivots[:] = [q for q in pivots if q['id'] != fid + '_W4']
        save_sprite(fid + '_W4', sh, cim.width / 2, sh.height + 30 - 3, pivots, look=False)

# ---- v4 새 가구 27개(2026-11-07) 임시 그림: 비슷한 가구 그림(base)을 그대로 쓰고 색만 돌림 (tools/design/new_furniture_v4.py)
# Gemini 묶음 7~9를 받으면 GEM처럼 덮어씀. 기준점·앉는 높이는 base 것을 그대로.
import colorsys
import new_furniture_v4 as nfv
def _recolor(im, hue_deg, sat_mul):
    im = im.copy(); px_ = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px_[x, y]
            if not a: continue
            h, l, s_ = colorsys.rgb_to_hls(r / 255, g / 255, b / 255)
            if s_ < 0.12: continue                       # 외곽선·회색은 그대로 (같은 계열 진한 색 유지)
            h = (h + hue_deg / 360) % 1.0; s_ = min(1.0, s_ * sat_mul)
            r2, g2, b2 = colorsys.hls_to_rgb(h, l, s_)
            px_[x, y] = (round(r2 * 255), round(g2 * 255), round(b2 * 255), a)
    return im
for fid, _, kind, _, _, _, _, _, base, hue, sat in nfv.NEW:
    bname, name = nfv.sprite_name(base, kind), nfv.sprite_name(fid, kind)
    if name in gem_used: continue                       # Gemini 그림을 받은 것은 임시 그림을 만들지 않음
    bp = next((q for q in pivots if q['id'] == bname), None)
    if bp is None: continue
    src = Image.open(os.path.join(SPR, 'Furniture', bname + '.png')).convert('RGBA')
    pivots[:] = [q for q in pivots if q['id'] != name]
    save_sprite(name, _recolor(src, hue, sat), bp['x'], src.height - bp['y'], pivots, flat=bp.get('flat', False), seat_lift=bp.get('seatLift', 0), look=False)

# ---- 세트 아이콘 (가구 바·가게용)
def compose(parts, cells_w):
    canvas = Image.new('RGBA', (cells_w * CW + 120, 200), (0, 0, 0, 0)); ox, oy = 60, 150
    for dx, dy, sid in sorted(parts, key=lambda t: (t[1], 0 if 'table' not in t[2] else 1)):
        sp = Image.open(os.path.join(SPR, 'Furniture', f'{sid}.png')).convert('RGBA')
        pv = next(p for p in pivots if p['id'] == sid)
        canvas.alpha_composite(sp, (int(ox + dx * CW + CW / 2 - pv['x']), int(oy + dy * CD + CD / 2 - (sp.height - pv['y']))))
    return canvas, ox + CW / 2, oy + CD / 2
SETS = {'table_set2': [(0, -1, 'basic_chair_py'), (1, -1, 'basic_chair_py'), (0, 0, 'table_wide')],
        'table_set4': [(0, -1, 'basic_chair_py'), (1, -1, 'basic_chair_py'), (-1, 0, 'basic_chair_px'), (2, 0, 'basic_chair_mx'), (0, 0, 'table_wide')]}
for sid, parts in SETS.items():
    im, px, py = compose(parts, 4); save_sprite(sid, im, px, py, pivots)

# 예전 쿼터뷰 전용 그림 정리 (벽 장식 _L/_R)
for fid, name, kind, *_ in dp.DECOR:
    for side in ('_L', '_R'):
        old = os.path.join(SPR, 'Furniture', f'{fid}{side}.png')
        if os.path.exists(old): os.remove(old)

# ---------------------------------------------------------------- 방 그림
TILE_A, TILE_B, GROUT = hx('#F3E2C4'), hx('#EBD5B0'), hx('#D9BF94')
STYLES = {
    'basic':  dict(wall=hx('#F6E3C6'), wall_top=hx('#8A5A3B'), wains=hx('#C8925C'), wains_top=hx('#A8743F'), a=TILE_A, b=TILE_B, grout=GROUT, floor='tile'),
    'forest': dict(wall=hx('#E3EBCF'), wall_top=hx('#6B4A2E'), wains=hx('#8A6440'), wains_top=hx('#6B4A2E'), a=hx('#C99A62'), b=hx('#BB8A55'), grout=hx('#9C6E3F'), floor='plank'),
    'ocean':  dict(wall=hx('#DCEFF5'), wall_top=hx('#4E8FA8'), wains=hx('#F4F1EA'), wains_top=hx('#9CC9D9'), a=hx('#F2E3BF'), b=hx('#EAD5A8'), grout=hx('#D8C08F'), floor='tile'),
    'retro':  dict(wall=hx('#F2D7C5'), wall_top=hx('#6B2E2A'), wains=hx('#8E3B36'), wains_top=hx('#6B2E2A'), a=hx('#EFE6D6'), b=hx('#4A4048'), grout=None, floor='checker'),
}
DECK, DECK2, MAT, MAT2, BASE = hx('#C99A62'), hx('#B8864F'), hx('#C25A4A'), hx('#E8C27A'), hx('#8A5A3B')
BULB, BULB2, WIRE = hx('#FFD45E'), hx('#FF9F5A'), hx('#5A3A24')


def floor_px(st, vx, vy):
    """바닥 복셀 (vx, vy) 색 — export_room.py와 같은 무늬."""
    cx, cy = vx // 8, vy // 8
    if st['floor'] == 'plank':
        if vx % 8 == 0 or (vy + (vx // 8) * 5) % 16 == 0: return st['grout']
        return st['a'] if (vx // 4) % 2 == 0 else st['b']
    if st['floor'] == 'checker':
        return st['a'] if (cx + cy) % 2 == 0 else st['b']
    return st['grout'] if (vx % 8 == 0 or vy % 8 == 0) else (st['a'] if (cx + cy) % 2 == 0 else st['b'])


def build(W, D, style, porch=True):
    st = STYLES[style]
    iw, ih = W * CW + SIDE * 2, WALL_H + D * CD + (PORCH if porch else 0) + 6
    im = Image.new('RGBA', (iw, ih), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    # 뒷벽·바닥은 손그림(interior_px, 2026-11-06 사용자 "방 바닥 벽 그림 다시 그려줘" — 칸마다 같은 복셀 무늬가 격자로 반복됐음)
    ip.draw_wall(im, 0, iw - 1, WALL_H, style)
    for x in range(0, iw, 6):
        d.rectangle([x, 9, x + 5, 10], fill=WIRE)
        if (x // 6) % 5 == 2: d.rectangle([x + 1, 11, x + 4, 14], fill=BULB if (x // 30) % 2 else BULB2)
    # 전구 불빛: 전구 둘레 벽을 따뜻하게 (디더링 원, 2026-11-05 빛 효과)
    pw = im.load()
    for bx in range(0, iw, 6):
        if (bx // 6) % 5 != 2: continue
        cx, cy = bx + 2.5, 12.5
        for yy in range(4, 30):
            for xx in range(int(cx - 14), int(cx + 15)):
                if not (0 <= xx < iw): continue
                e = math.hypot((xx - cx) / 14, (yy - cy) / 11)
                if e < 1 and op.bayer(xx, yy) > e and pw[xx, yy][:3] != BULB and pw[xx, yy][:3] != BULB2 and pw[xx, yy][:3] != WIRE:
                    pw[xx, yy] = op.mix(pw[xx, yy][:3], (255, 214, 120), 0.45) + (255,)
    p = im.load()
    ip.draw_floor(im, SIDE, WALL_H, W * CW, D * CD, style)
    # 옆벽(얇게) + 바닥 앞 가장자리
    tr = ip.ROOM_STYLES[style]['trim']                                            # 옆벽(얇게): 안쪽 가장자리 빛
    for y in range(0, WALL_H + D * CD):
        for k in range(SIDE):
            p[k, y] = (tr[2] if k == SIDE - 1 else tr[1] if k > 1 else tr[0]) + (255,)
            p[iw - 1 - k, y] = (tr[0] if k < 2 else tr[1]) + (255,)
    # 벽 아래 바닥에 부드러운 그림자 (뒷벽 6px, 옆벽 4px, 베이어 디더링)
    for vy in range(6):
        for x in range(SIDE, iw - SIDE):
            if op.bayer(x, vy) > vy / 6:
                c = p[x, WALL_H + vy][:3]; p[x, WALL_H + vy] = op.mix(c, (90, 60, 40), 0.22) + (255,)
    for y in range(WALL_H, WALL_H + D * CD):
        for k in range(4):
            if op.bayer(k, y) > k / 4:
                for x in (SIDE + k, iw - SIDE - 1 - k):
                    c = p[x, y][:3]; p[x, y] = op.mix(c, (90, 60, 40), 0.18) + (255,)
    y0 = WALL_H + D * CD
    if porch:
        ip.draw_porch(im, 0, y0, iw, PORCH, SIDE + (W // 2) * CW, CW)
    d.rectangle([0, ih - 6, iw - 1, ih - 1], fill=BASE)
    return im, SIDE, ih - WALL_H        # 기준점 = 바닥 뒤-왼쪽 모서리 (Unity: 아래에서부터)


op.set_theme('muted')   # 2026-11-05 사용자 결정: 차분한 톤 + 굽은 흙길·개울 (참고: 세로 아늑한 마을 광고)
# 정원 가구 13종 (C안, 2026-11-05): 정원 빈터에 놓는 그림 (기준점 = 빈터 가운데 아래)
for gid in op.GARDEN_DRAW:
    im, px, py = op.garden_sprite(gid); save_sprite(gid, im, px, py, pivots)
# 텃밭 단계 그림 (2026-11-05): {id}_s0~s2 = 자라는 중, {id} = 다 자람, crop_soil = 빈 밭
for gid in op.CROP_KINDS:
    for st in (0, 1, 2):
        im, px, py = op.crop_stage_sprite(gid, st); save_sprite(f'{gid}_s{st}', im, px, py, pivots)
im, px, py = op.crop_stage_sprite('wheat_field', -1); save_sprite('crop_soil', im, px, py, pivots)
# 마을 건물 10종 (2026-11-05, 후반 코인 쓸 곳): v_{id}, 기준점 = 공사터 가운데 아래
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import village_px as vp
for vid in vp.ORDER:
    im, px, py = vp.village_sprite(vid); save_sprite('v_' + vid, im, px, py, pivots)
    save_sprite('v_' + vid + '_ghost', vp.ghost(im), px, py, pivots)   # 아직 안 지은 건물 = 회색 미리보기 (2026-11-06)
# 지도 시설 5종 (2026-11-06): f_{id} + 잠김 회색 f_{id}_ghost
import map_px as mp
for fid in mp.FACILITIES:
    im, px, py = mp.facility_sprite(fid); save_sprite('f_' + fid, im, px, py, pivots)
    save_sprite('f_' + fid + '_ghost', vp.ghost(im), px, py, pivots)
rooms = []
os.makedirs(os.path.join(SPR, 'Room'), exist_ok=True)
CAFE_W, DEPTHS, HOME = 7, (10, 14, 18), (7, 7)
def chair(fid):
    pv = next(q for q in pivots if q['id'] == fid)
    return Image.open(os.path.join(SPR, 'Furniture', fid + '.png')).convert('RGBA'), pv['x'], pv['y']
CHAIRS = {'l': chair('basic_chair_px'), 'r': chair('basic_chair_mx')}
garden_px = 0


def motion_info(info, atlas, ox, oy):
    """움직임 데이터 (2026-11-05): 흔들리는 나무 잎 아틀라스 + 연못. 좌표는 월드(바닥 뒤-왼쪽 = 0,0, 위 +)."""
    trees = sorted(info['trees'], key=lambda t: t[3])
    aw = sum(t[0].width + 1 for t in trees) or 1; ah = max([t[0].height for t in trees] + [1])
    sheet = Image.new('RGBA', (aw, ah), (0, 0, 0, 0)); x = 0; out = []
    px0, py0 = ox + SIDE, oy + WALL_H            # 장면에서 월드 (0,0)의 위치 (위에서부터)
    for im, X0, Y0, by in trees:
        sheet.paste(im, (x, 0))
        out.append({'x': x, 'y': ah - im.height, 'w': im.width, 'h': im.height,
                    'wx': X0 - px0, 'wy': py0 - (Y0 + im.height), 'baseY': py0 - by})
        x += im.width + 1
    sheet.save(os.path.join(SPR, 'Room', atlas + '.png'))
    pond = info['pond']
    walk = info.get('walk') or []
    return {'treeAtlas': atlas, 'trees': out,
            'pond': [pond[0] - px0, py0 - pond[1], pond[2], pond[3]] if pond else [],
            'walk': [{'x': round(x - px0, 1), 'y': round(py0 - y, 1)} for x, y in walk],   # 정원 길 (아래 끝 → 계단), 월드
            **life_info(info.get('life'), px0, py0)}


def life_info(life, px0, py0):
    """정원 생기(2026-11-05 B안): 벤치·물 주는 자리·개울 선·다리 x (월드). 없으면 빈 값."""
    W_ = lambda p: {'x': round(p[0] - px0, 1), 'y': round(py0 - p[1], 1)}
    if not life: return {'bench': {'x': 0, 'y': 0}, 'bed': {'x': 0, 'y': 0}, 'stream': [], 'bridgeX': 0, 'hasLife': False, 'plots': [], 'village': [], 'villageTop': 0, 'facilities': []}
    return {'bench': W_(life['bench']), 'bed': W_(life['bed']), 'stream': [W_(p) for p in life['stream']],
            'bridgeX': round(life['bridgeX'] - px0, 1), 'hasLife': True, 'plots': [W_(p) for p in life.get('plots', [])],
            'facilities': [dict(id=k, **W_((x, y))) for k, x, y in life.get('facilities', [])],
            'village': [W_(p) for p in life.get('village', [])], 'villageTop': round(py0 - life['villageTop'], 1) if 'villageTop' in life else 0}


def walk_grid(im, block_rect, cell=6):
    """바깥 걷기 격자 (2026-11-06, 사용자 "길 아니고 막혀있지 않으면 다 이동 가능하게"): 장면 그림 색으로 땅/막힘을 가름.
    막힘 = 어두운 것(나무 밑동·외곽선·지붕 그늘), 물(파랑), 나무·덤불 잎(진한 초록). 그 밖(풀·흙·돌길·다리·데크·꽃)은 걸을 수 있음.
    칸(6px) 안 막힌 점이 35%를 넘으면 막힌 칸. block_rect = 카페 안(벽·바닥)은 실내 길 찾기가 맡으니 막음.
    반환: {'walkCell', 'walkCols', 'walkRows', 'walkRle'} — 위쪽 줄부터, 'o12x3' 식 런 길이(o 걸을 수 있음·x 막힘)."""
    px = im.convert('RGB').load(); W, H = im.size
    cols, rows = (W + cell - 1) // cell, (H + cell - 1) // cell
    bx0, by0, bx1, by1 = block_rect
    rail = {tuple(c) for c in op.RAIL[1:]}                                   # 테라스 난간 (밝아서 땅으로 읽혔음)
    def blocked(c):
        r, g, b = c; lum = .3 * r + .59 * g + .11 * b
        return lum < 120 or (b > g + 5 and b > r) or (g > r + 20 and lum < 165)
    bits = []
    for gy in range(rows):
        for gx in range(cols):
            x0, y0 = gx * cell, gy * cell
            if bx0 <= x0 + cell / 2 < bx1 and by0 <= y0 + cell / 2 < by1: bits.append('x'); continue
            n = bad = 0; has_rail = False
            for y in range(y0, min(H, y0 + cell)):
                for x in range(x0, min(W, x0 + cell)):
                    c = px[x, y]; n += 1; bad += blocked(c); has_rail = has_rail or c in rail
            bits.append('x' if n == 0 or has_rail or bad / n > .35 else 'o')   # 난간은 2px로 가늘어 한 점만 있어도 막음
    rle, prev, run = [], bits[0], 0
    for b in bits:
        if b == prev: run += 1
        else: rle.append(f'{prev}{run}'); prev, run = b, 1
    rle.append(f'{prev}{run}')
    return {'walkCell': cell, 'walkCols': cols, 'walkRows': rows, 'walkRle': ''.join(rle)}


for style in STYLES:
    suffix = '' if style == 'basic' else f'_{style}'
    for D in DEPTHS:
        key = f'room_td_{CAFE_W}x{D}{suffix}'
        room, _, _ = build(CAFE_W, D, style)
        # 바깥(숲·지붕·테라스·정원)으로 감싸기 — 2026-11-04 야외 방향
        im, ox, oy, garden_px, info = op.wrap(room, WALL_H, mat_x=SIDE + (CAFE_W // 2) * CW + CW // 2,
                                              porch_bottom=WALL_H + D * CD + PORCH, seed=7, chairs=CHAIRS, winding=True, village=True)
        strip_w = im.width
        im = mp.widen(im, info); ox += mp.SIDE        # 지도 좌우 넓히기 (2026-11-06): 양옆 시골 땅 + 시설 자리
        im.save(os.path.join(SPR, 'Room', key + '.png'))
        wg = walk_grid(im, (ox, 0, ox + room.width, oy + WALL_H + D * CD)) if style == 'basic' else {}   # 인테리어와 무관 → 크기마다 한 번
        rooms.append({'key': key, 'width': CAFE_W, 'depth': D, 'pivotX': ox + SIDE, 'pivotY': im.height - (oy + WALL_H), 'viewW': strip_w,
                      'imgH': im.height, **wg, **motion_info(info, f'trees_td_{CAFE_W}x{D}', ox, oy)})   # 나무는 인테리어와 무관 → 크기마다 한 장
    key = f'home_td{suffix}'
    room, _, _ = build(HOME[0], HOME[1], style, porch=False)
    im, ox, oy, _, info = op.wrap(room, WALL_H, seed=11)
    im.save(os.path.join(SPR, 'Room', key + '.png'))
    rooms.append({'key': key, 'width': HOME[0], 'depth': HOME[1], 'pivotX': ox + SIDE, 'pivotY': im.height - (oy + WALL_H),
                  **motion_info(info, 'trees_home', ox, oy)})
# v4 카페 안 (2026-11-07, '마을 보다 카페 들어가니 완전 다른 게임'): 바깥(숲·정원·마을 길) 없이 방 + 앞 데크만, 마을 색으로.
# 둘레는 투명 → Unity 카메라 배경(마을과 같은 짙은 나무색)이 틀이 됨. viewW = 처음 화면 폭에 맞출 폭(마을과 비슷한 도트 크기, 방이 화면 약 80%).
for style in STYLES:
    suffix = '' if style == 'basic' else f'_{style}'
    for D in DEPTHS:
        key = f'room_v4_{CAFE_W}x{D}{suffix}'
        if os.path.exists(gi.BASE):
            # 2단계(2026-11-07): Gemini 실내 배경(마을 그림체) — gem_interior.py. 인테리어 테마는 아직 같은 그림
            room, pvx, pvy = gi.room(D)
        else:
            room, _, _ = build(CAFE_W, D, style)
            room = village_look(room); pvx, pvy = SIDE, room.height - WALL_H
        room.save(os.path.join(SPR, 'Room', key + '.png'))
        rooms.append({'key': key, 'width': CAFE_W, 'depth': D, 'pivotX': pvx, 'pivotY': pvy,
                      'viewW': room.width, 'imgH': room.height})   # 화면 폭을 꽉 채움 (2026-11-07 검토: 둘레 갈색 여백이 '상자 속 미니어처', 아래 60% 빈 바닥 → 넓게 보이게 하고 처음엔 위쪽만)
# 예전 쿼터뷰 방 그림 정리
for f in os.listdir(os.path.join(SPR, 'Room')):
    if f.startswith(('room_bg_', 'home_bg_')): os.remove(os.path.join(SPR, 'Room', f))

# ---------------------------------------------------------------- 빛 (2026-11-05): 흰 그림 + Unity에서 색·세기
# 픽셀 아트답게 알파는 3단(디더링) — 부드러운 번짐 대신 점점이 옅어짐.
os.makedirs(os.path.join(SPR, 'Fx'), exist_ok=True)
def dither_px(t, x, y):
    """밝기 t(0..1) → 알파 (0 / 0.45 / 0.75 / 1 중 하나, 베이어로 섞음)."""
    lv = t * 3 + (op.bayer(x, y) - 0.5)
    return (0, 115, 190, 255)[max(0, min(3, int(round(lv))))]

def light_pool(w=72, h=36):
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); p = im.load()
    for y in range(h):
        for x in range(w):
            e = math.hypot((x + .5 - w / 2) / (w / 2), (y + .5 - h / 2) / (h / 2))
            if e < 1: p[x, y] = (255, 255, 255, dither_px((1 - e) ** 1.3, x, y))
    return im

def light_sun():
    """창문 햇살: 벽(창문 아래) → 바닥 오른쪽 아래로 비스듬한 빛줄기 + 바닥 빛 웅덩이. 기준점 = 창문 벽 칸 아래 가운데."""
    w, h, px0, floor = 96, 120, 30, 50          # floor = 그림 위에서 바닥선(월드 y=0)까지
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); p = im.load()
    for y in range(h):
        for x in range(w):
            wy = floor - y                       # 월드 y (위 +)
            if wy > 0:                           # 공중 빛줄기: 창문(약 +34)에서 바닥으로, 옅게
                if wy > 34: continue
                k = (34 - wy) / 34               # 0 창문 → 1 바닥
                c = px0 + k * 14; half = 14 + k * 4
                u = abs(x - c) / half
                if u < 1 and (x + y) % 3 == 0: p[x, y] = (255, 255, 255, dither_px(0.38 * (1 - u), x, y))
            else:                                # 바닥 빛: 기울어진 사각형, 멀수록 옅게
                k = -wy / 64
                if k > 1: continue
                c = px0 + 14 + k * 26; half = 18 + k * 6
                u = abs(x - c) / half
                if u < 1: p[x, y] = (255, 255, 255, dither_px((1 - k) ** 0.8 * min(1, (1 - u) * 2.2), x, y))
    return im, px0, h - floor

light_pool().save(os.path.join(SPR, 'Fx', 'light_pool.png'))
sun, spx, spy = light_sun(); sun.save(os.path.join(SPR, 'Fx', 'light_sun.png'))
# 움직임 그림 (2026-11-05): 나비 두 장(날개 펼침·접음, 흰색 → Unity에서 색), 물 반짝임, 전구 반짝임
def fx(name, rows, colors):
    h, w = len(rows), len(rows[0]); im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); p = im.load()
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in colors: p[x, y] = colors[ch]
    im.save(os.path.join(SPR, 'Fx', name + '.png'))
BF = {'w': (255, 255, 255, 255), 'o': (150, 150, 150, 255), 'b': (59, 42, 32, 255)}
fx('butterfly_0', ['ww.b.ww', 'wwwbwww', 'owwbwwo', '.ow.wo.', '..o.o..'], BF)
fx('butterfly_1', ['.......', '..wbw..', '..wbw..', '..obo..', '.......'], BF)
fx('glint', ['..w..', '.www.', 'wwwww', '.www.', '..w..'], {'w': (255, 255, 255, 255)})
fx('bulb_glow', ['.ww.', 'wwww', 'wwww', '.ww.'], {'w': (255, 255, 255, 255)})
# 정원 생기 (2026-11-05 B안): 오리(엄마·새끼, 두 장 = 물살 까딱), 물뿌리개 물방울 두 장 — 왼쪽을 봄
DK = {'w': (246, 242, 230, 255), 's': (214, 206, 188, 255), 'o': (232, 150, 60, 255), 'k': (59, 42, 32, 255),
      'b': (140, 190, 205, 255), 'y': (240, 214, 120, 255), 'Y': (214, 180, 90, 255)}
fx('duck_0', ['.www........', 'wwkww.......', 'oowww.......', '.www....ww..', '..wwwwwwwww.', '..wwwwwwwwww', '..swwwwwwws.', '...sssssss..', 'bb.......bb.'], DK)
fx('duck_1', ['.www........', 'wwkww.......', 'oowww.......', '.www.....ww.', '..wwwwwwwww.', '..wwwwwwwwww', '..swwwwwwws.', '...sssssss..', '.bb.....bb..'], DK)
fx('duckling_0', ['.yy.....', 'yky.....', 'oyy..y..', '.yyyyyy.', '..YYYYY.', 'b......b'], DK)
fx('duckling_1', ['.yy.....', 'yky.....', 'oyy...y.', '.yyyyyy.', '..YYYYY.', '.b....b.'], DK)
DR = {'d': (150, 200, 230, 255), 'D': (210, 236, 248, 255)}
fx('drops_0', ['D....', 'd..D.', '...d.', '.D...', '.d..D', '....d'], DR)
fx('drops_1', ['..D..', '..d.D', 'D...d', 'd....', '..D..', '..d..'], DR)
BULBS = [x + 2.5 - SIDE for x in range(0, CAFE_W * CW + SIDE * 2, 6) if (x // 6) % 5 == 2]   # build()의 전구 자리 (월드 x)
# 빛을 내는 가구: kind = sun(창문 햇살) / pool(둘레 빛), 색, 크기, 깜빡임(0~1), 위치 보정(벽 장식은 바닥 쪽으로)
LIGHTS = [
    dict(id='small_window_W', kind='sun', color='#FFD86A', alpha=0.85, scale=1.0, flicker=0, dy=0),
    dict(id='porthole_W', kind='sun', color='#9FE4FF', alpha=0.75, scale=0.8, flicker=0, dy=0),
    dict(id='skylight', kind='pool', color='#FFE48A', alpha=0.75, scale=1.3, flicker=0, dy=0),
    dict(id='wall_lamp_W', kind='pool', color='#FFC85A', alpha=0.75, scale=1.0, flicker=0.05, dy=-10),
    dict(id='shell_lamp', kind='pool', color='#FFC85A', alpha=0.75, scale=1.1, flicker=0.05, dy=-4),
    dict(id='candle_shelf', kind='pool', color='#FFA040', alpha=0.70, scale=1.0, flicker=0.25, dy=-6),
    dict(id='candle', kind='pool', color='#FFA040', alpha=0.65, scale=0.8, flicker=0.3, dy=-4),
    dict(id='fireplace', kind='pool', color='#FF8A3A', alpha=0.80, scale=1.5, flicker=0.3, dy=-16),
    dict(id='neon_sign', kind='pool', color='#FF9A60', alpha=0.55, scale=1.2, flicker=0.08, dy=-6),
    dict(id='seaweed_tank', kind='pool', color='#5AD8F0', alpha=0.60, scale=1.0, flicker=0.1, dy=-6),
    dict(id='campfire', kind='pool', color='#FF8A3A', alpha=0.70, scale=1.3, flicker=0.35, dy=6),      # 정원 (C안)
    dict(id='lighthouse', kind='pool', color='#FFE48A', alpha=0.55, scale=1.0, flicker=0.1, dy=0),
    dict(id='food_truck', kind='pool', color='#FFD98A', alpha=0.45, scale=1.0, flicker=0, dy=0),
]

layout = {
    '_note': 'export_topdown.py가 만든 파일 (3/4 탑다운). 단위 = 그림 픽셀 = Unity 월드 1. 칸 (x,y) 중심 = (x*cellW + cellW/2, -(y*cellD + cellD/2)), 바닥 뒤-왼쪽 모서리가 (0,0). 벽 칸 (x,-1)의 그림 기준점 = (x*cellW + cellW/2, 0)',
    'view': 'topdown', 'cellW': CW, 'cellD': CD, 'wallH': WALL_H, 'porch': PORCH, 'garden': garden_px, 'plotW': op.PLOT_W, 'plotH': op.PLOT_H,
    'guestPivotX': 24, 'guestPivotY': 1,
    'furniture': pivots, 'rooms': rooms,
    'sunPivotX': spx, 'sunPivotY': spy, 'lights': LIGHTS,
    'bulbs': BULBS, 'bulbY': WALL_H - 12.5,
}
json.dump(layout, open(os.path.join(ROOT, 'Assets/Resources/Data/sprite_layout.json'), 'w'), ensure_ascii=False, indent=2)
print('sprites', len(pivots), 'rooms', len(rooms))

# ---- 가구 색을 v6 배경(밝고 연한 색)에 맞춤 (2026-11-20, harmonize_px — 새로 만든 그림이라 도장을 지우고 전부)
import harmonize_px
harmonize_px.apply(ROOT, fresh=True)

# ---- 그림 자동 검사 (2026-11-06): 손님 기준 크기·외곽선·잡티·복셀로 되돌아감을 숫자로 잡음. 실패하면 종료 코드 1
import check_sprites
check_sprites.main()
