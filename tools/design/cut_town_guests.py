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
SHEETS = {1: ['dog_a', 'squirrel_b', 'rabbit_a']}
VIEWS = ['', '_side', '_back']
# 안경: 9px 격자로 줄이면 얇은 안경테가 얼굴색에 묻혀 사라짐(2026-11-08 시트 1) → 정한 자리에 5×5 테 + 가운데 눈을 다시 그림.
# (테 왼쪽 위 x, y) — 잘라 낸 그림 기준. 다른 시트의 안경 손님(부엉이 박사 등)도 여기에 더함.
GLASSES = {'squirrel_b': [(3, 10), (12, 10)], 'squirrel_b_side': [(5, 6)]}
FRAME, EYE = (92, 52, 40), (60, 36, 30)
# 얼굴 다시 찍기: 강아지 앞모습은 9px 격자에서 눈·코가 'x' 자국으로 뭉개짐(검토 5/10 '얼굴이 비었다') → 크림 주둥이 + 점 눈 + 코·입.
# (x0, y0, x1, y1) 주둥이, 눈 [(x, y)…] 각 1×2, 코 [(x, y)…], 입 [(x, y)…]
FACE = {'dog_a': dict(muzzle=(9, 10, 14, 12), eyes=[(6, 7), (17, 7)], nose=[(11, 10), (12, 10)], mouth=[(10, 12), (11, 11), (12, 11), (13, 12)])}
MUZZLE = (238, 204, 156)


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


def outline(im):
    """밝은 털(토끼 흰 몸)은 9~11px 격자에서 얇은 외곽선이 끊김 → 바깥과 닿은 밝은 점을 진한 자두갈색으로 (손님 그림 규칙: 같은 계열 진한 외곽선)."""
    p = im.load(); W, H = im.size; edge = []
    for y in range(H):
        for x in range(W):
            r, g_, b, a = p[x, y]
            if not a or 0.3 * r + 0.59 * g_ + 0.11 * b < 150: continue
            if any(not (0 <= x + dx < W and 0 <= y + dy < H) or not p[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                edge.append((x, y))
    for x, y in edge: p[x, y] = (120, 84, 88, 255)
    return im


def target_height(gid):
    im = Image.open(os.path.join(CAFE, gid + '.png')).convert('RGBA'); bb = im.getbbox()
    return round((bb[3] - bb[1]) * TOWN_K)


def cut(n):
    path = os.path.join(SRC, f'results_guests{n}_original.webp')
    if not os.path.exists(path): return {}
    im = Image.open(path).convert('RGB')
    boxes = g.find_blobs(im, 9, scale=4, pad=6)
    os.makedirs(OUT, exist_ok=True); res = {}
    for row, gid in enumerate(SHEETS[n]):
        th = target_height(gid)
        for col, suffix in enumerate(VIEWS):
            box = boxes[row * 3 + col]
            px = max(2, round((box[3] - box[1] - 12) / th))      # 모습마다 키를 맞춤 (강아지 옆모습이 앞모습보다 크게 그려져 옴)
            s = g.drop_specks(g.grid_sample(im.crop(box), px), keep=6)
            s = lone_dots(s); bb = s.getbbox()
            if not bb: continue
            s = outline(s.crop(bb))
            if gid + suffix in FACE: s = draw_face(s, FACE[gid + suffix])
            if gid + suffix in GLASSES: s = draw_glasses(s, GLASSES[gid + suffix])
            s.save(os.path.join(OUT, gid + suffix + '.png')); res[gid + suffix] = (s.size, px)
    return res


if __name__ == '__main__':
    out = {}
    for n in SHEETS: out.update(cut(n))
    for k, v in out.items(): print(k, v)
