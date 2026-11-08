"""마을 크기 손님 Gemini 시트 → Sprites/TownGuests/{id}.png·_side·_back (2026-11-08).

왜: 마을 화면은 카페용 48px 손님을 34px로 줄여 써서 작고 흐렸음(시뮬 둘러보기 6번). Gemini에 마을 크기로 다시 그려 받음.
시트: 3줄(손님) × 3칸(앞·옆(왼쪽을 봄)·뒤), 진분홍 배경. 칸 이름 글자가 남아 와도 덩어리 9개 중 큰 것만 씀.
크기: 카페 그림(48 캔버스) 속 키 × 34/48 — 지금 마을에서 보이던 키 그대로, 대신 1텍셀 = 1px로 또렷하게.
  격자(PX)는 손님마다 '받은 그림 키 / 목표 키'로 정함(Gemini가 토끼를 귀까지 더 크게 그려서 같은 격자로는 토끼만 커짐).
사용: python3 tools/design/cut_town_guests.py  (results_guests{N}_original.webp가 있는 시트만)
"""
import os
import sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gem_furniture_cut as g

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
SRC = os.path.join(ROOT, 'docs/design/gem_refs/guests')
OUT = os.path.join(ROOT, 'Assets/Resources/Sprites/TownGuests')
CAFE = os.path.join(ROOT, 'Assets/Resources/Sprites/Guests')
TOWN_K = 34 / 48          # 마을 키 / 카페 캔버스 (GameGui.Town guestHeight 34)

# 시트 번호 → 줄마다 손님 id (gemini-request-town-guests.md 표 순서)
SHEETS = {1: ['dog_a', 'squirrel_b', 'rabbit_a'], 2: ['owl_c', 'cat_a', 'bear_b'], 3: ['penguin_a', 'hedgehog_c', 'dog_c'],
          4: ['squirrel_a', 'rabbit_b', 'owl_a'], 5: ['cat_c', 'bear_c', 'penguin_b'],
          6: ['hedgehog_a', 'dog_b', 'squirrel_c'], 7: ['rabbit_c', 'owl_b', 'cat_b'],
          8: ['bear_a', 'penguin_c', 'hedgehog_b'], 9: ['owner'],
          '_hedgehogs': ['hedgehog_c', 'hedgehog_a']}   # 다시 받기(2026-11-08) — 맨 뒤라 시트 3·6의 고슴도치를 덮어씀
# 사장님: 카페 그림이 Sprites/Owner라 목표 키를 따로 — 마을에서 손님(34)의 1.15배로 그리던 것과 같은 키 (그림 검사 상한 36)
TARGET = {'owner': 36}
VIEWS = ['', '_side', '_back']
# 시트에서 쓸 부분 (아래 안내 띠를 연분홍 상자로 그려 오면 덩어리로 잡혀서 잘라 냄)
CROP = {3: (0, 0, 1542, 1690), 7: (0, 0, 1542, 1690), 8: (0, 0, 1125, 1800)}   # 8: 아래에 게임 주방 줄까지 그려 옴
# 옆모습이 오른쪽을 보고 그려져 온 것 → 좌우 뒤집기 (게임은 왼쪽을 보는 옆모습을 오른쪽으로 갈 때 뒤집어 씀)
FLIP = {'hedgehog_b_side'}
# 안경: 9px 격자로 줄이면 얇은 안경테가 얼굴색에 묻혀 사라짐(2026-11-08 시트 1) → 정한 자리에 5×5 테 + 가운데 눈을 다시 그림.
# (테 왼쪽 위 x, y) — 잘라 낸 그림 기준. 다른 시트의 안경 손님(부엉이 박사 등)도 여기에 더함.
GLASSES = {'squirrel_b': [(3, 10), (12, 10)], 'squirrel_b_side': [(5, 6)]}
FRAME, EYE = (92, 52, 40), (60, 36, 30)
# 얼굴 다시 찍기: 강아지 앞모습은 9px 격자에서 눈·코가 'x' 자국으로 뭉개짐(검토 5/10 '얼굴이 비었다') → 크림 주둥이 + 점 눈 + 코·입.
# (x0, y0, x1, y1) 주둥이, 눈 [(x, y)…] 각 1×2, 코 [(x, y)…], 입 [(x, y)…]
FACE = {'dog_a': dict(muzzle=(9, 10, 14, 12), eyes=[(6, 7), (17, 7)], nose=[(11, 10), (12, 10)], mouth=[(10, 12), (11, 11), (12, 11), (13, 12)])}
MUZZLE = (238, 204, 156)
# 토끼 뒷모습: 동그란 꼬리가 몸 안의 어두운 점 두셋으로 흩어짐(검토) → 몸 안쪽 어두운 점을 흰 털로 지우고 아래 가운데에 4×4 꼬리.
# (뒷모습 귀 안쪽 분홍은 뒤에서는 안 보이는 게 맞아 넣지 않음 — 결정한 것)
TAIL = {'rabbit_a_back': (6, 26)}
# 채도 배수: 다람쥐 주황이 마을 초록 옆에서 셈(검토) → 한 단계 낮춤
# 점 눈을 살리는 기준(칸 안 진한 점 비율): 다시 받은 밤송이는 눈이 칸 경계에 걸려 '+' 모양으로 번져 기준을 높임
DARK_FRAC = {'hedgehog_a': 0.35}
SAT = {'squirrel_b': 0.85, 'squirrel_a': 0.85, 'hedgehog_a': 0.8}
# 털 잡음 정리: 시트 3 고슴도치 가시가 흩어진 점 잡음(검토 5/10) → 네 이웃이 같은 어두운·중간 색인데 혼자 다른 점을 이웃 색으로(두 번).
# 밝은 얼굴(밝기 130 이상) 위의 점은 눈·코라 그대로 둠.
DESPECKLE = set()   # 시트 3 고슴도치 동글에 썼으나 다시 받은 그림이 깔끔해 뺌 (밤송이에 넣었을 땐 눈까지 지워짐)


def lone_dots(im):
    p = im.load(); W, H = im.size; kill = []
    for y in range(H):
        for x in range(W):
            if not p[x, y][3]: continue
            n = sum(1 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= x + dx < W and 0 <= y + dy < H and p[x + dx, y + dy][3])
            if n <= 1: kill.append((x, y))
    for x, y in kill: p[x, y] = (0, 0, 0, 0)
    return im


def draw_glasses(im, rings):
    p = im.load()
    for x0, y0 in rings:
        for i in range(5):
            for x, y in ((x0 + i, y0), (x0 + i, y0 + 4), (x0, y0 + i), (x0 + 4, y0 + i)):
                if (x, y) in ((x0, y0), (x0 + 4, y0), (x0, y0 + 4), (x0 + 4, y0 + 4)): continue   # 둥근 모서리
                p[x, y] = FRAME + (255,)
        for x in range(x0 + 1, x0 + 4):
            for y in range(y0 + 1, y0 + 4): p[x, y] = (250, 236, 210, 255)               # 렌즈 (밝게)
        p[x0 + 2, y0 + 2] = EYE + (255,)
    if len(rings) == 2:                                                                 # 다리
        (ax, ay), (bx, _) = rings
        for x in range(ax + 5, bx): p[x, ay + 2] = FRAME + (255,)
    return im


def draw_face(im, f):
    p = im.load()
    x0, y0, x1, y1 = f['muzzle']
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            if p[x, y][3]: p[x, y] = MUZZLE + (255,)
    for x, y in f['eyes']: p[x, y] = EYE + (255,); p[x, y + 1] = EYE + (255,)
    for x, y in f['nose'] + f['mouth']: p[x, y] = EYE + (255,)
    return im


def draw_tail(im, xy):
    p = im.load(); W, H = im.size; fur = (246, 240, 234)
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            r, g_, b, a = p[x, y]
            inner = all(p[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if a and inner and y > H // 2 and 0.3 * r + 0.59 * g_ + 0.11 * b < 140: p[x, y] = fur + (255,)
    x0, y0 = xy
    for i in range(4):
        for j in range(4):
            edge = i in (0, 3) or j in (0, 3)
            if (i, j) in ((0, 0), (3, 0), (0, 3), (3, 3)): continue
            p[x0 + i, y0 + j] = (120, 84, 88, 255) if edge else (252, 250, 246, 255)
    return im


def soften(im, k):
    import colorsys
    p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g_, b, a = p[x, y]
            if not a: continue
            h, l, s_ = colorsys.rgb_to_hls(r / 255, g_ / 255, b / 255)
            r2, g2, b2 = colorsys.hls_to_rgb(h, l, s_ * k)
            p[x, y] = (round(r2 * 255), round(g2 * 255), round(b2 * 255), a)
    return im


def despeckle(im):
    from collections import Counter
    lum = lambda c: 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]
    for _ in range(2):
        p = im.load(); W, H = im.size; ch = []
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                if not p[x, y][3]: continue
                nb = [p[x + dx, y + dy] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
                if any(not c[3] for c in nb): continue
                c, n = Counter(nb).most_common(1)[0]
                if n >= 3 and c != p[x, y] and lum(c) < 130: ch.append((x, y, c))
        for x, y, c in ch: p[x, y] = c
    return im


def outline(im, thr=115):
    """밝은 털(토끼 흰 몸)은 9~11px 격자에서 얇은 외곽선이 끊김 → 바깥과 닿은 밝은 점을 진한 자두갈색으로 (손님 그림 규칙: 같은 계열 진한 외곽선)."""
    p = im.load(); W, H = im.size; edge = []
    for y in range(H):
        for x in range(W):
            r, g_, b, a = p[x, y]
            if not a or 0.3 * r + 0.59 * g_ + 0.11 * b < thr: continue   # 시트 2 검토: 회색 부엉이 가장자리(밝기 120~150)도 풀밭에서 안 보여 기준 150 → 115
            if any(not (0 <= x + dx < W and 0 <= y + dy < H) or not p[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                edge.append((x, y))
    for x, y in edge:
        r, g_, b, a = p[x, y]
        if 0.3 * r + 0.59 * g_ + 0.11 * b < 140: p[x, y] = (int(r * 0.6), int(g_ * 0.55), int(b * 0.6), 255)   # 어두운 털은 그 털색을 더 진하게 (고정 자두갈색이 가시보다 밝았음)
        else: p[x, y] = (120, 84, 88, 255)
    return im


def sample_keep_dark(im, PX, dark_frac=0.2):
    """gem_furniture_cut.grid_sample과 같되, 칸 안에 아주 진한 점(눈·코·외곽선)이 dark_frac 이상이면 가장 많은 색 대신 그 진한 색.
    왜: 시트 1 강아지·시트 2 고양이·부엉이·곰의 점 눈이 Gemini에서 1도트(약 8px)라 10px 칸 다수결에서 털색에 묻힘(2026-11-08).
    같은 실수가 두 번 나와서 손님마다 얼굴을 찍는 대신 자르기 규칙으로 막음."""
    from collections import Counter
    W, H = im.size; p = im.load(); lum = lambda c: 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]
    def score(ox, oy):
        t = 0
        for gy in range(oy, H - PX, PX * 5):
            for gx in range(ox, W - PX, PX * 5):
                t += Counter(p[gx + i, gy + j] for i in range(PX) for j in range(PX)).most_common(1)[0][1]
        return t
    ox, oy = max(((x, y) for x in range(0, PX, 2) for y in range(0, PX, 2)), key=lambda t: score(*t))
    gw, gh = (W - ox) // PX, (H - oy) // PX
    out = Image.new('RGBA', (gw, gh)); q = out.load()
    for gy in range(gh):
        for gx in range(gw):
            cs = [p[ox + gx * PX + i, oy + gy * PX + j] for i in range(1, PX - 1) for j in range(1, PX - 1)]
            c = Counter(cs).most_common(1)[0][0]
            if not g.is_bg(c):      # '진한' = 그 칸 털색 밝기의 0.55배 아래 (부엉이 눈은 회갈색, 곰 눈은 진갈색 털 위라 고정 기준으론 놓침)
                dark = [d for d in cs if lum(d) < lum(c) * 0.55 and not g.is_bg(d)]
                if len(dark) >= dark_frac * len(cs): c = Counter(dark).most_common(1)[0][0]
            q[gx, gy] = (0, 0, 0, 0) if g.is_bg(c) else c + (255,)
    return out


def target_height(gid):
    if gid in TARGET: return TARGET[gid]
    im = Image.open(os.path.join(CAFE, gid + '.png')).convert('RGBA'); bb = im.getbbox()
    return round((bb[3] - bb[1]) * TOWN_K)


def cut(n):
    path = os.path.join(SRC, f'results_guests{n}_original.webp')
    if not os.path.exists(path): return {}
    im = Image.open(path).convert('RGB')
    if n in CROP: im = im.crop(CROP[n])
    boxes = g.find_blobs(im, len(SHEETS[n]) * 3, scale=4, pad=6)
    os.makedirs(OUT, exist_ok=True); res = {}
    for row, gid in enumerate(SHEETS[n]):
        th = target_height(gid)
        hs = [boxes[row * 3 + c][3] - boxes[row * 3 + c][1] - 12 for c in range(3)]
        mid = sorted(hs)[1]
        for col, suffix in enumerate(VIEWS):
            box = boxes[row * 3 + col]
            # 세 모습 키가 10% 안으로 같으면 같은 격자(반올림으로 앞모습만 35·나머지 31이 된 일, 시트 5 곰),
            # 크게 다르면 모습마다 따로 맞춤 (시트 1 강아지 옆모습이 앞모습보다 크게 그려져 옴)
            h = mid if abs(hs[col] - mid) <= mid * 0.1 else hs[col]
            px = max(2, round(h / th))
            s = g.drop_specks(sample_keep_dark(im.crop(box), px, DARK_FRAC.get(gid, 0.2)), keep=6)
            if gid + suffix in FLIP: s = s.transpose(Image.FLIP_LEFT_RIGHT)
            s = lone_dots(s); bb = s.getbbox()
            if not bb: continue
            s = outline(s.crop(bb), 0)   # 모든 가장자리를 외곽선으로 (시트 6·7에서 손님마다 그림 검사 외곽선 0.67이 되풀이돼 전체 규칙으로)
            if gid in DESPECKLE: s = despeckle(g.reduce(s, 8))   # 색 수를 먼저 줄여야 '같은 이웃 색'이 잡힘
            if gid in SAT: s = soften(s, SAT[gid])
            if gid + suffix in FACE: s = draw_face(s, FACE[gid + suffix])
            if gid + suffix in TAIL: s = draw_tail(s, TAIL[gid + suffix])
            if gid + suffix in GLASSES: s = draw_glasses(s, GLASSES[gid + suffix])
            s.save(os.path.join(OUT, gid + suffix + '.png')); res[gid + suffix] = (s.size, px)
    return res


if __name__ == '__main__':
    out = {}
    for n in SHEETS: out.update(cut(n))
    for k, v in out.items(): print(k, v)
