"""Gemini 2단계 결과 정리표 (2026-11-06): 떼어 낸 도트를 게임 배율(2배)로 줄마다 3안씩 + 옆에 우리 마을 손님(34px)을 세워 크기 비교.
사용: python3 tools/design/gem_assets_board.py <out.png>
"""
import sys
from PIL import Image, ImageDraw, ImageFont

R = 'Assets/Resources/'
D = 'docs/design/gem_refs/village/results/'
F = lambda s: ImageFont.truetype(R + 'Fonts/Galmuri11-Bold.ttf', s)
ROWS = [('cafe', '카페 본관 (정면 각도 — 사선으로 다시 요청)'), ('workshop', '사장님 집·가구 공방'), ('stall', '노점 (절반 크기로 줄인 것)'),
        ('bridge', '다리'), ('tree', '과일나무'), ('crop', '밭 작물 (절반 크기로 줄인 것)')]
HALF = {'stall', 'crop'}   # 원래 크기는 손님보다 너무 큼 → 절반 (외곽선 우선 2×2 줄이기)
GRASS, INK = (178, 186, 128), (59, 42, 32)
K = 2


def small(im, size=34):
    im = im.resize((size, size), Image.BOX); px = im.load()
    for y in range(size):
        for x in range(size):
            r, g, b, a = px[x, y]; px[x, y] = (r, g, b, 255 if a > 110 else 0)
    return im


def half(im):
    from collections import Counter
    w, h = im.width // 2, im.height // 2; out = Image.new('RGBA', (w, h)); p = im.load(); q = out.load()
    for y in range(h):
        for x in range(w):
            op = [p[2 * x + i, 2 * y + j] for i in (0, 1) for j in (0, 1) if p[2 * x + i, 2 * y + j][3] > 0]
            if len(op) < 2: q[x, y] = (0, 0, 0, 0); continue
            dark = min(op, key=lambda c: sum(c[:3]))
            q[x, y] = dark if sum(dark[:3]) < 200 and len(op) < 4 else Counter(op).most_common(1)[0][0]
    return out


guest = small(Image.open(R + 'Sprites/Guests/rabbit_a.png').convert('RGBA')).resize((34 * K, 34 * K), Image.NEAREST)
rows = []
for key, title in ROWS:
    ims = [Image.open(f'{D}{key}_{i}.png').convert('RGBA') for i in (1, 2, 3)]
    if key in HALF:
        ims = [half(im) for im in ims]
        for i, im in enumerate(ims): im.save(f'{D}{key}_{i + 1}_half.png')
    rows.append((title, [im.resize((im.width * K, im.height * K), Image.NEAREST) for im in ims], ims))
W = 1500
H = sum(60 + max(s.height for s in r[1]) + 50 for r in rows) + 40
board = Image.new('RGBA', (W, H), GRASS); d = ImageDraw.Draw(board)
y = 20
for title, ims, raw in rows:
    d.text((30, y), title, font=F(30), fill=INK); y += 50
    rh = max(s.height for s in ims); x = 30
    for i, (s, r0) in enumerate(zip(ims, raw)):
        board.alpha_composite(s, (x, y + rh - s.height))
        d.text((x, y + rh + 6), f'{i + 1}번  {r0.width}×{r0.height}', font=F(18), fill=INK)
        x += max(s.width, 150) + 30
    board.alpha_composite(guest, (x, y + rh - guest.height))                 # 크기 비교: 마을 손님 34px
    d.text((x - 4, y + rh + 6), '손님 34', font=F(18), fill=INK)
    y += rh + 50
board.convert('RGB').save(sys.argv[1]); print('ok', sys.argv[1], board.size)
