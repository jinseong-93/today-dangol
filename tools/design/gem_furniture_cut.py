"""Gemini 가구 시트(3×3 칸, 마젠타 배경) → 칸마다 도트 그림 (2026-11-07, 화풍 맞추기 3단계).

1) 시트를 3×3 칸으로 나눔 (Gemini가 칸 안 가운데에 하나씩 그림)
2) 도트 격자(PX) 위상을 찾고 칸(격자)마다 가장 많은 색 → 1칸 = 1도트
3) 마젠타와 마젠타가 섞인 가장자리(빨강·파랑이 초록보다 훨씬 큼)를 투명으로, 남은 잡티 지움, 바운딩 박스로 자름
4) 색 수 줄이기(MAXCOVERAGE, 디더링 없음)
결과는 '도트 1개 = 1px' 원본 크기. 게임 크기(바닥 칸 48)로 맞추는 건 place_furniture 단계에서.
사용: python3 tools/design/gem_furniture_cut.py <sheet> <px> <out_dir> <id1,id2,...(9개, 칸 순서)>
"""
import os, sys
from collections import Counter
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import village_grade as vg


def grade(im):
    old = vg.SAT; vg.SAT = 0.82
    try: return vg.grade(im)
    finally: vg.SAT = old


def is_bg(c):
    r, g, b = c[:3]
    # 마젠타 + 마젠타가 외곽선과 섞인 보라 가장자리 (1회차 70 기준은 어두운 보라 테두리를 남겼음)
    return (r > 170 and b > 170 and g < 140) or (r - g > 35 and b - g > 35)


def grid_sample(im, PX):
    W, H = im.size; p = im.load()
    def score(ox, oy):
        s = 0
        for gy in range(oy, H - PX, PX * 5):
            for gx in range(ox, W - PX, PX * 5):
                cs = [p[gx + i, gy + j] for i in range(PX) for j in range(PX)]
                s += Counter(cs).most_common(1)[0][1]
        return s
    ox, oy = max(((x, y) for x in range(0, PX, 2) for y in range(0, PX, 2)), key=lambda t: score(*t))
    gw, gh = (W - ox) // PX, (H - oy) // PX
    out = Image.new('RGBA', (gw, gh)); q = out.load()
    for gy in range(gh):
        for gx in range(gw):
            cs = [p[ox + gx * PX + i, oy + gy * PX + j] for i in range(1, PX - 1) for j in range(1, PX - 1)]
            c = Counter(cs).most_common(1)[0][0]
            q[gx, gy] = (0, 0, 0, 0) if is_bg(c) else c + (255,)
    return out


def drop_specks(im, keep=40):
    """작은 덩어리(워터마크 조각·잡티) 지우기 — 가장 큰 덩어리와 keep 픽셀 이상만 남김."""
    W, H = im.size; p = im.load(); seen = set(); comps = []
    for y in range(H):
        for x in range(W):
            if p[x, y][3] == 0 or (x, y) in seen: continue
            st = [(x, y)]; seen.add((x, y)); comp = []
            while st:
                a, b = st.pop(); comp.append((a, b))
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    n = (a + dx, b + dy)
                    if 0 <= n[0] < W and 0 <= n[1] < H and n not in seen and p[n][3] > 0:
                        seen.add(n); st.append(n)
            comps.append(comp)
    if not comps: return im
    big = max(len(c) for c in comps)
    for c in comps:
        if len(c) < keep and len(c) < big:
            for xy in c: p[xy] = (0, 0, 0, 0)
    return im


def warm_outline(im, ink=(78, 50, 36)):
    """검정에 가까운 외곽선 → 진한 갈색 (CLAUDE.md: 외곽선은 같은 계열 진한 색, 검정 아님). 1차 검토 '거의 검은 굵은 외곽선이 배경·손님과 따로 놂'."""
    p = im.load(); W, H = im.size
    for y in range(H):
        for x in range(W):
            r, g, b, a = p[x, y]
            if a and 0.3 * r + 0.59 * g + 0.11 * b < 58: p[x, y] = ink + (a,)
    return im


def trim_bumps(im):
    """들쭉날쭉한 테두리: 불투명 이웃이 하나뿐인 가장자리 점(축소 찌꺼기) 지우기, 두 번."""
    for _ in range(2):
        p = im.load(); W, H = im.size; kill = []
        for y in range(H):
            for x in range(W):
                if not p[x, y][3]: continue
                n = sum(1 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
                        if 0 <= x + dx < W and 0 <= y + dy < H and p[x + dx, y + dy][3])
                if n <= 1: kill.append((x, y))
        for xy in kill: p[xy] = (0, 0, 0, 0)
    return im


def reduce(im, n=48):
    a = im.split()[3]
    rgb = im.convert('RGB').quantize(n, method=Image.MAXCOVERAGE, dither=Image.NONE).convert('RGB')
    out = rgb.convert('RGBA'); out.putalpha(a.point(lambda v: 255 if v > 0 else 0))
    return out


def cut(sheet, PX, out_dir, ids):
    im = Image.open(sheet).convert('RGB'); W, H = im.size
    os.makedirs(out_dir, exist_ok=True); res = {}
    rows = (len(ids) + 2) // 3                    # 9개면 3×3, 6개면 3×2
    for i, fid in enumerate(ids):
        cx, cy = (i % 3) * W // 3, (i // 3) * H // rows
        cell = im.crop((cx, cy, cx + W // 3, cy + H // rows))
        small = drop_specks(grid_sample(cell, PX))
        bb = small.getbbox()
        if not bb: continue
        small = reduce(small.crop(bb))
        small = trim_bumps(warm_outline(small))
        small = grade(small)                      # 마을 색으로 살짝 (village_grade, 빈백 주황이 혼자 튐)
        small.save(os.path.join(out_dir, fid + '.png')); res[fid] = small.size
    return res


if __name__ == '__main__':
    print(cut(sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4].split(',')))
