"""Gemini 단색 배경 시트에서 물건들을 떼어 우리 도트로 (2026-11-06, 방향 v4 2단계).
- 기본 픽셀 크기(px)로 격자 맞춤: 칸마다 가장 많은 색(가장자리 섞인 색은 버림) → 1칸 = 1픽셀
- 배경색(왼쪽 위 점)과 가까운 색은 투명, 세로로 빈 줄을 기준으로 물건을 나눔, 물건마다 색 수 줄이기(디더링 없음)
사용: python3 tools/design/gem_sprite_cut.py <sheet> <px> <out_prefix> [colors]
"""
import sys
from collections import Counter
from PIL import Image

src, PX, out = sys.argv[1], int(sys.argv[2]), sys.argv[3]
NC = int(sys.argv[4]) if len(sys.argv) > 4 else 40
im = Image.open(src).convert('RGB'); W, H = im.size; p = im.load()
bg = p[6, 6]
near0 = lambda c, d=46: sum(abs(a - b) for a, b in zip(c, bg)) < d


def near(c):
    """배경색 또는 배경색이 어두워진 그림자(채널 비율이 고르게 줄어든 색) — Gemini가 바닥에 깐 청록 그림자."""
    if near0(c): return True
    r = [c[i] / max(1, bg[i]) for i in range(3)]
    return 0.5 < min(r) and max(r) - min(r) < 0.07 and max(r) < 1.0

# 격자 위상: 4가지 어긋남 중 칸 안 색이 가장 고른 것
def score(ox, oy):
    s = 0
    for gy in range(oy, H - PX, PX * 7):
        for gx in range(ox, W - PX, PX * 7):
            cs = [p[gx + i, gy + j] for i in range(PX) for j in range(PX)]
            s += Counter(cs).most_common(1)[0][1]
    return s
ox, oy = max(((x, y) for x in range(PX) for y in range(PX)), key=lambda t: score(*t))
gw, gh = (W - ox) // PX, (H - oy) // PX
small = Image.new('RGBA', (gw, gh)); q = small.load()
for gy in range(gh):
    for gx in range(gw):
        cs = [p[ox + gx * PX + i, oy + gy * PX + j] for i in range(1, PX - 1) for j in range(1, PX - 1)] or [p[ox + gx * PX, oy + gy * PX]]
        c = Counter(cs).most_common(1)[0][0]
        q[gx, gy] = (0, 0, 0, 0) if near(c) else c + (255,)
def drop_teal_shadow(im, below=0.6):
    """바깥(투명)에서 이어진 청록 바닥 그림자 지우기 — 물건 아래쪽(높이의 below 아래)만. 위쪽 청록 차양은 남김."""
    w, h = im.size; a = im.load(); y0 = int(h * below)
    teal = lambda c: c[3] and c[1] - c[0] > 25 and c[2] - c[0] > 20 and abs(c[1] - c[2]) < 50
    stack = [(x, y) for y in range(y0, h) for x in range(w) if a[x, y][3] == 0]; seen = set(stack)
    while stack:
        x, y = stack.pop()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and y0 <= ny < h and (nx, ny) not in seen and teal(a[nx, ny]):
                seen.add((nx, ny)); a[nx, ny] = (0, 0, 0, 0); stack.append((nx, ny))
    return im


def drop_specks(im, keep=400, gap=3):
    """떨어진 작은 조각(워터마크 반짝이 등) 지우기: 큰 덩어리에서 gap칸보다 멀고 keep픽셀보다 작은 덩어리."""
    w, h = im.size; a = im.load(); seen = [[False] * w for _ in range(h)]; comps = []
    for y in range(h):
        for x in range(w):
            if a[x, y][3] and not seen[y][x]:
                st, comp = [(x, y)], []; seen[y][x] = True
                while st:
                    cx, cy = st.pop(); comp.append((cx, cy))
                    for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                        if 0 <= nx < w and 0 <= ny < h and a[nx, ny][3] and not seen[ny][nx]: seen[ny][nx] = True; st.append((nx, ny))
                comps.append(comp)
    big = max(comps, key=len)
    bx0, by0 = min(p[0] for p in big), min(p[1] for p in big); bx1, by1 = max(p[0] for p in big), max(p[1] for p in big)
    for c in comps:
        if c is big: continue
        lum = sum(sum(a[x, y][:3]) for (x, y) in c) / (3 * len(c))
        if len(c) < 150 and lum > 190:                          # 밝고 작은 조각 = 워터마크 반짝이
            for (x, y) in c: a[x, y] = (0, 0, 0, 0)
            continue
        if len(c) >= keep: continue
        cx0, cy0 = min(p[0] for p in c), min(p[1] for p in c); cx1, cy1 = max(p[0] for p in c), max(p[1] for p in c)
        if cx0 > bx1 + gap or cx1 < bx0 - gap or cy0 > by1 + gap or cy1 < by0 - gap:
            for (x, y) in c: a[x, y] = (0, 0, 0, 0)
    return im.crop(im.getbbox())


# 세로 빈 줄로 물건 나누기
cols = [any(q[x, y][3] for y in range(gh)) for x in range(gw)]
parts, x = [], 0
while x < gw:
    if cols[x]:
        x0 = x
        while x < gw and cols[x]: x += 1
        if x - x0 > 12: parts.append((x0, x))
    else: x += 1
for i, (x0, x1) in enumerate(parts):
    part = small.crop((x0, 0, x1, gh)); part = part.crop(part.getbbox())
    part = drop_teal_shadow(part)
    part = drop_specks(part)
    a = part.split()[3]
    rgb = part.convert('RGB').quantize(colors=NC, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')
    rgb.putalpha(a)
    rgb.save(f'{out}_{i + 1}.png'); print('ok', f'{out}_{i + 1}.png', rgb.size)
print('grid', PX, 'offset', ox, oy)
