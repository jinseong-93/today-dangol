"""손님·사장님 그림에 야외·가구와 같은 명암 규칙을 입힌다 (2026-11-05).
원본(docs/design/drafts/guests*, owner)은 그대로 두고, 명암을 넣은 결과만 Assets/Resources/Sprites에 쓴다 → 몇 번 돌려도 같음.

규칙
- 빛은 왼쪽 위. 실루엣 안쪽까지의 거리로 둥근 높이를 만들고, 그 기울기로 면 방향을 구함(공 모양 명암).
- 실루엣 가장자리 3px 띠 안에서만(얼굴 가운데는 그대로): 빛을 등진 쪽(오른쪽 아래)은 같은 계열로 한 단 어둡게, 빛 쪽 가장자리는 살짝 밝게(테두리 빛). 경계는 베이어 디더링.
- 아주 어두운 픽셀(외곽선·눈·코)은 건드리지 않음 → 얼굴 표정 그대로.
사용: python3 tools/design/shade_sprites.py [미리보기.png]
"""
import glob, math, os, sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from outdoor_px import bayer, mix, LIGHT

SHADE_TO, SHADE_T = (70, 48, 72), 0.24     # 같은 계열로 어둡게 (살짝 보랏빛 = 따뜻한 그림 속 차가운 그늘)
LIT_T = 0.16
JOBS = [(f, 'Assets/Resources/Sprites/Guests/' + os.path.basename(f)[len('guest_'):-len('_sit.png')] + '.png')
        for f in sorted(glob.glob('docs/design/drafts/guests*/guest_*_sit.png'))]
JOBS.append(('docs/design/drafts/owner/owner_base.png', 'Assets/Resources/Sprites/Owner/owner_base.png'))


def shade(src):
    im = src.convert('RGBA'); w, h = im.size; p = im.load()
    inside = [[p[x, y][3] > 0 for x in range(w)] for y in range(h)]
    # 실루엣 안쪽 거리 (4방향, 바깥 = 0)
    INF = 99; dist = [[INF if inside[y][x] else 0 for x in range(w)] for y in range(h)]
    frontier = [(x, y) for y in range(h) for x in range(w) if not inside[y][x]]
    for y in range(h):
        for x in range(w):
            if inside[y][x] and (x in (0, w - 1) or y in (0, h - 1)): dist[y][x] = 1; frontier.append((x, y))
    while frontier:
        nxt = []
        for x, y in frontier:
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + a, y + b
                if 0 <= X < w and 0 <= Y < h and dist[Y][X] > dist[y][x] + 1: dist[Y][X] = dist[y][x] + 1; nxt.append((X, Y))
        frontier = nxt
    cap = 7.0
    raw = [[math.sqrt(min(dist[y][x], cap) / cap) * cap for x in range(w)] for y in range(h)]
    for _ in range(2):   # 계단 모양을 펴서 명암 경계가 점점이 흩어지지 않게 (3×3 평균 두 번)
        raw = [[sum(raw[Y][X] for X in range(max(0, x - 1), min(w, x + 2)) for Y in range(max(0, y - 1), min(h, y + 2)))
                / ((min(w, x + 2) - max(0, x - 1)) * (min(h, y + 2) - max(0, y - 1))) for x in range(w)] for y in range(h)]
    hgt = lambda x, y: raw[y][x] if 0 <= x < w and 0 <= y < h else 0.0
    out = im.copy(); q = out.load()
    flat = LIGHT[2]
    for y in range(h):
        for x in range(w):
            r, g, b, a = p[x, y]
            if a == 0 or dist[y][x] <= 1: continue
            if 0.3 * r + 0.59 * g + 0.11 * b < 72: continue          # 외곽선·눈 그대로
            gx = (hgt(x + 1, y) - hgt(x - 1, y)) / 2; gy = (hgt(x, y + 1) - hgt(x, y - 1)) / 2
            n = (-gx, -gy, 1.4); l = math.sqrt(sum(v * v for v in n)); n = tuple(v / l for v in n)
            it = sum(n[i] * LIGHT[i] for i in range(3)) - flat
            d = (bayer(x, y) - 0.5) * 0.06
            if it < -0.13 + d and dist[y][x] <= 3: q[x, y] = mix((r, g, b), SHADE_TO, SHADE_T) + (a,)
            elif it > 0.20 + d and dist[y][x] <= 3: q[x, y] = mix((r, g, b), (255, 250, 240), LIT_T) + (a,)
    return out


if __name__ == '__main__':
    pairs = []
    for src, dst in JOBS:
        o = Image.open(src); s = shade(o); s.save(dst); pairs.append((o.convert('RGBA'), s))
    print('shaded', len(pairs))
    if len(sys.argv) > 1:   # 전·후 비교 시트 (위 = 원본, 아래 = 명암)
        cw = max(o.width for o, _ in pairs) + 4; ch = max(o.height for o, _ in pairs) + 4
        sheet = Image.new('RGBA', (cw * len(pairs), ch * 2), (243, 226, 196, 255))
        for i, (o, s) in enumerate(pairs):
            sheet.alpha_composite(o, (i * cw + 2, ch - o.height - 2)); sheet.alpha_composite(s, (i * cw + 2, ch * 2 - s.height - 2))
        sheet.resize((sheet.width * 3, sheet.height * 3), Image.NEAREST).save(sys.argv[1])
