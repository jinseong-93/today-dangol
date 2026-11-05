"""AI 시안 시트(여러 캐릭터 + 이름표) → 캐릭터별 48px 도트.
1) 배경·그림자·글자를 빼고 캐릭터 덩어리를 찾는다  2) 각각 색을 줄이고 격자 다수결로 축소
3) 외곽 어두운 선은 같은 계열 진한 색으로, 안쪽 어두운 선(눈 등)은 유지  4) 48×48에 아래 정렬
사용: python3 sheet_to_px.py <시트 이미지> <출력 폴더> <id1,id2,...> [최소 덩어리 크기] [색 수]
"""
import os, sys
from collections import Counter, deque
from PIL import Image

src, OUT, ids = sys.argv[1], sys.argv[2], sys.argv[3].split(",")
MINAREA = int(sys.argv[4]) if len(sys.argv) > 4 else 4000
COLORS = int(sys.argv[5]) if len(sys.argv) > 5 else 14   # 작은 소품 색(꽃·체크무늬)이 묻히면 올린다
FIT = int(os.environ.get("PX_FIT", "46"))        # 긴 변 픽셀 수 (사장님 서 있는 그림은 더 크게)
CW, CH = (int(v) for v in os.environ.get("PX_CANVAS", "48x48").split("x"))
os.makedirs(OUT, exist_ok=True)
INK = (59, 42, 32)
mix = lambda a, b, t: tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))
im = Image.open(src).convert("RGB"); W, H = im.size; p = im.load()
bg = Counter(p[x, y] for x in range(0, W, 25) for y in range(0, 40, 5)).most_common(1)[0][0]

def is_fg(c):
    d = sum(abs(a - b) for a, b in zip(c, bg))
    if d < 50: return False
    r, g, b = c
    if r > 195 and g > 175 and b > 145 and max(c) - min(c) < 60 and r - b > 25: return False   # 바닥 그림자(따뜻한 베이지만, 회색 털은 제외)
    return True

# 1/4 크기 마스크로 덩어리 찾기
S = 4; mw, mh = W // S, H // S
mask = [[is_fg(p[x * S, y * S]) for x in range(mw)] for y in range(mh)]
seen = [[False] * mw for _ in range(mh)]; comps = []
for y in range(mh):
    for x in range(mw):
        if mask[y][x] and not seen[y][x]:
            q = deque([(x, y)]); seen[y][x] = True; pts = []
            while q:
                cx, cy = q.popleft(); pts.append((cx, cy))
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        nx, ny = cx + dx, cy + dy
                        if 0 <= nx < mw and 0 <= ny < mh and mask[ny][nx] and not seen[ny][nx]:
                            seen[ny][nx] = True; q.append((nx, ny))
            if len(pts) * S * S >= MINAREA:
                xs = [a for a, _ in pts]; ys = [b for _, b in pts]
                comps.append((min(xs) * S, min(ys) * S, (max(xs) + 1) * S, (max(ys) + 1) * S, len(pts)))
# 글자(납작하고 작은 덩어리) 제외, 큰 덩어리만 → 위→아래, 왼→오른 순
big = [c for c in comps if (c[3] - c[1]) > 120 and c[4] * S * S > 20000]
small = [c for c in comps if c not in big and (c[3] - c[1]) > 8]
merged = []
for b in big:   # 머리 위 새싹처럼 떨어진 작은 조각은 위·아래로 가까운 큰 덩어리에 합친다
    x0, y0, x1, y1, a = b
    for t in small:
        if t[0] < x1 and t[2] > x0 and t[3] <= y0 + 10 and y0 - t[3] < 60 and t[1] < y0:
            x0, y0, x1, y1 = min(x0, t[0]), min(y0, t[1]), max(x1, t[2]), max(y1, t[3])
    merged.append((x0, y0, x1, y1, a))
comps = merged
rows = sorted(comps, key=lambda c: c[1])
ordered, cur = [], []
for c in rows:
    if cur and c[1] > cur[0][3] - 40: ordered += sorted(cur, key=lambda c: c[0]); cur = []
    cur.append(c)
ordered += sorted(cur, key=lambda c: c[0])
print("found", len(ordered), "expected", len(ids))

for gid, (x0, y0, x1, y1, _) in zip(ids, ordered):
    crop = im.crop((x0, y0, x1, y1)); cw, ch = crop.size; cp = crop.load()
    # 배경 = 가장자리에서 배경색끼리 이어진 영역. 외곽선 안쪽의 흰색(선원 모자 등)은 배경색과 비슷해도 살린다
    bgm = [[not is_fg(cp[x, y]) for x in range(cw)] for y in range(ch)]
    fgm = [[True] * cw for _ in range(ch)]
    q = deque((x, y) for x in range(cw) for y in (0, ch - 1)) + deque((x, y) for y in range(ch) for x in (0, cw - 1))
    while q:
        x, y = q.popleft()
        if not (0 <= x < cw and 0 <= y < ch) or not fgm[y][x] or not bgm[y][x]: continue
        fgm[y][x] = False
        q.extend(((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))
    q = crop.quantize(colors=COLORS, method=Image.Quantize.MEDIANCUT); pal = q.getpalette(); qp = q.load()
    scale = max(cw, ch) / float(FIT)
    tw, th = max(1, round(cw / scale)), max(1, round(ch / scale))
    grid = [[None] * tw for _ in range(th)]
    for j in range(th):
        for i in range(tw):
            cnt = Counter(); fgc = 0; tot = 0
            for y in range(int(j * scale), min(ch, int((j + 1) * scale))):
                for x in range(int(i * scale), min(cw, int((i + 1) * scale))):
                    tot += 1
                    if fgm[y][x]: fgc += 1; cnt[qp[x, y]] += 1
            if tot and fgc / tot > 0.45:
                k = cnt.most_common(1)[0][0]; grid[j][i] = tuple(pal[k * 3:k * 3 + 3])
    # 외톨이 점 정리
    for _ in range(2):
        for j in range(th):
            for i in range(tw):
                c = grid[j][i]
                if c is None: continue
                nb = [grid[j + b][i + a] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= i + a < tw and 0 <= j + b < th]
                same = sum(1 for n in nb if n == c)
                if same == 0 and nb:
                    m = Counter(n for n in nb if n is not None).most_common(1)
                    if m and m[0][1] >= 3: grid[j][i] = m[0][0]
    solid = lambda i, j: 0 <= i < tw and 0 <= j < th and grid[j][i] is not None
    out = Image.new("RGBA", (CW, CH), (0, 0, 0, 0)); op = out.load(); ox, oy = (CW - tw) // 2, CH - th - 1
    for j in range(th):
        for i in range(tw):
            c = grid[j][i]
            if c is None: continue
            if sum(c) < 260:   # 어두운 선
                edge = any(not solid(i + a, j + b) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if edge:
                    inner = [grid[j + b][i + a] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)) if solid(i + a, j + b) and sum(grid[j + b][i + a]) >= 260]
                    c = mix(inner[0], INK, .55) if inner else mix(c, INK, .3)
                elif sum(c) < 120:
                    c = mix(c, INK, .35)   # 아주 어두운 안쪽 선(눈 등)만 잉크 쪽으로, 남색 같은 어두운 털은 유지
            op[ox + i, oy + j] = c + (255,)
    out.save(os.path.join(OUT, f"guest_{gid}_sit.png"))
print("ok")
