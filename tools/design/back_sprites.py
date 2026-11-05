"""손님 뒷모습 자동 생성 (2026-11-05, 사용자 "캐릭터들이 앞만 보고 있는 게 맘에 안 든다") — 임시안.
본 제작에서는 손님마다 뒷모습을 새로 그려야 함(기획 v3 §9-1). 그 전까지 앞모습에서 뒷모습을 만들어
손님이 카페 안쪽·정원 길 위쪽으로 멀어질 때 보여 준다.

방법
1) 실루엣 바깥 테두리(외곽선)는 그대로, 좌우는 뒤집음(뒤에서 보면 반대).
2) 털 기본색 = 머리·몸(목 = 가장 좁은 줄) 각각 가장자리 2~4px 띠에서 가장 많은 색 — 등 쪽 털색(배·얼굴 무늬는 가운데라 안 섞임). (fill_holes.py로 흰 구멍을 먼저 메워야 맞음)
3) 안쪽(테두리에서 2px 이상)은 털 기본색으로 칠함 → 눈·코·입·볼·배 무늬가 사라짐.
   단, 몸을 가로지르는 띠(목도리·목걸이·멜빵)는 남김: 그 줄의 안쪽 70% 이상이 같은 '털이 아닌' 색이면 띠로 봄.
4) 머리와 몸 사이에 같은 계열 진한 선 한 줄(뒤통수 아래) + 뒤통수에 작은 밝은 점 → 뒤에서 본 둥근 머리.
5) 그다음 shade_sprites.py와 같은 가장자리 명암.
사용: python3 tools/design/back_sprites.py [비교 시트.png]
"""
import glob, os, sys
from collections import Counter
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from outdoor_px import mix
import shade_sprites as ss

OUT = 'Assets/Resources/Sprites/Guests'


def lum(c): return 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]


def far(a, b, t=38): return sum(abs(a[i] - b[i]) for i in range(3)) > t


def back_of(src):
    im = src.convert('RGBA').transpose(Image.FLIP_LEFT_RIGHT); w, h = im.size; p = im.load()
    inside = lambda x, y: 0 <= x < w and 0 <= y < h and p[x, y][3] > 0
    # 테두리까지 거리
    INF = 99; dist = {}
    frontier = []
    for y in range(h):
        for x in range(w):
            if inside(x, y): dist[(x, y)] = INF
    for (x, y) in dist:
        if any(not inside(x + a, y + b) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))): dist[(x, y)] = 1; frontier.append((x, y))
    while frontier:
        nxt = []
        for x, y in frontier:
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                q = (x + a, y + b)
                if q in dist and dist[q] > dist[(x, y)] + 1: dist[q] = dist[(x, y)] + 1; nxt.append(q)
        frontier = nxt
    rows = sorted({y for (_, y) in dist})
    top, bottom = rows[0], rows[-1]
    width = {y: sum(1 for (x, yy) in dist if yy == y) for y in rows}
    # 목 = 위 25%~65% 구간에서 가장 좁은 줄
    lo, hi = top + int((bottom - top) * 0.25), top + int((bottom - top) * 0.65)
    neck = min(range(lo, hi + 1), key=lambda y: (width.get(y, 99), -y)) if hi > lo else (top + bottom) // 2

    def base(y0, y1):
        cnt = Counter(p[x, y][:3] for (x, y), d in dist.items() if y0 <= y <= y1 and 2 <= d <= 4 and lum(p[x, y]) > 40)
        return cnt.most_common(1)[0][0] if cnt else (150, 110, 80)
    head_c, body_c = base(top, neck), base(neck, bottom)
    out = im.copy(); q = out.load()
    # 가로 띠(목도리 등) 찾기: 안쪽 줄의 70% 이상이 '털이 아닌' 비슷한 색
    keep_rows = set()
    for y in rows:
        inner = [p[x, y][:3] for (x, yy), d in dist.items() if yy == y and d >= 2]
        if len(inner) < 6: continue
        fur = head_c if y <= neck else body_c
        sat = lambda c: (max(c) - min(c)) / max(1, max(c))
        non = [c for c in inner if far(c, fur, 60) and 50 < lum(c) < 215 and sat(c) > 0.25]   # 색 있는 띠만 (흰 안경·눈 줄 제외)
        if len(non) >= 0.7 * len(inner):
            mc = Counter(non).most_common(1)[0][1]
            if mc >= 0.4 * len(non) and abs(y - neck) <= 4: keep_rows.add(y)
    for (x, y), d in dist.items():
        if d < 2 or y in keep_rows: continue
        c = p[x, y][:3]
        if lum(c) < 45 and d <= 2: continue                    # 안쪽 외곽선(귀 경계 등)은 남김
        fur = head_c if y <= neck else body_c
        q[x, y] = fur + (255,)
    # 뒤통수 아래 선 + 뒤통수 밝은 점
    neck_row = [x for (x, y), d in dist.items() if y == neck + 1 and d >= 2]
    for x in neck_row: q[x, neck + 1] = mix(body_c, (40, 28, 30), 0.35) + (255,)
    hx_ = sorted(x for (x, y) in dist if y == top + (neck - top) // 3)
    if hx_:
        cx = (hx_[0] + hx_[-1]) // 2 - 3; cy = top + (neck - top) // 3
        for a, b in ((0, 0), (1, 0), (0, 1)):
            if (cx + a, cy + b) in dist and dist[(cx + a, cy + b)] >= 2: q[cx + a, cy + b] = mix(head_c, (255, 250, 240), 0.3) + (255,)
    return out


if __name__ == '__main__':
    pairs = []
    for f in sorted(glob.glob('docs/design/drafts/guests*/guest_*_sit.png')):
        gid = os.path.basename(f)[len('guest_'):-len('_sit.png')]
        if os.path.exists(f'docs/design/drafts/guests_views/guest_{gid}_back.png'): continue   # Gemini로 받은 뒷모습이 있으면 그대로 (import_gem_views.py)
        front = Image.open(f).convert('RGBA')
        back = ss.shade(back_of(front))
        back.save(os.path.join(OUT, gid + '_back.png'))
        pairs.append((ss.shade(front), back))
    print('backs', len(pairs))
    if len(sys.argv) > 1:
        cw, ch = 52, 52
        sheet = Image.new('RGBA', (cw * 12, ch * 4), (196, 200, 150, 255))
        for i, (fr, bk) in enumerate(pairs):
            col, row = i % 12, (i // 12) * 2
            sheet.alpha_composite(fr, (col * cw + 2, row * ch + 2)); sheet.alpha_composite(bk, (col * cw + 2, (row + 1) * ch + 2))
        sheet.resize((sheet.width * 3, sheet.height * 3), Image.NEAREST).save(sys.argv[1])
