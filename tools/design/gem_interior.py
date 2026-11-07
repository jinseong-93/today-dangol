"""Gemini 카페 안 배경 → 게임 방 그림 (2026-11-07, 화풍 맞추기 2단계).

원본: docs/design/gem_refs/interior/results/try2_original.webp (사용자 Gemini 2차, 1536×2752, 도트 격자 약 5.5px)
1) base(): 폭 348(= 7칸×48 + 옆벽 6×2)로 줄이고 160색(MAXCOVERAGE — 64색은 무지개 차양이 초록·빨강만 남았음),
   오른쪽 아래 Gemini 반짝이 워터마크를 앞 띠 색으로 메움 → docs/design/gem_refs/interior/room_base.png
2) room(D): 바닥을 D줄(×24px)에 맞춤 — 판자 두 줄(약 29px)짜리 띠를 가운데에서 빼거나 더해 판자 이음새가 이어지게,
   마지막에 남는 몇 px만 세로로 살짝 줄이거나 늘림. 뒷벽(0~FLOOR_TOP)·앞 띠(FLOOR_BOT~)는 그대로.
기준점: 바닥 뒤-왼쪽 모서리 = (SIDE, FLOOR_TOP) — export_topdown이 room_v4_* 와 sprite_layout에 씀.
"""
import os
import sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
SRC = os.path.join(ROOT, 'docs/design/gem_refs/interior/results/try2_original.webp')
BASE = os.path.join(ROOT, 'docs/design/gem_refs/interior/room_base.png')
W, SIDE, CD = 348, 6, 24
FLOOR_TOP, FLOOR_BOT = 236, 586          # 걸레받이 아래 첫 줄 · 앞 띠 시작 (348폭에서 잰 값)
BAND_TOP, PERIOD = 349, 29               # 판자 두 줄 띠 (이음새 엇갈림 한 주기)


def base():
    src = Image.open(SRC).convert('RGB')
    h = round(src.height * W / src.width)
    im = src.resize((W, h), Image.LANCZOS).quantize(160, method=Image.MAXCOVERAGE, dither=Image.NONE).convert('RGBA')
    px = im.load()
    # 워터마크(회색 반짝이 + 둘레 번짐) — 앞 띠 오른쪽 아래. 채도 낮고 밝은 점을 찾아 1px 넓힌 뒤 같은 줄 40px 왼쪽 색으로
    # (1회차는 r-g<14 조건이라 붉은 기가 도는 반짝이(162,145,138)를 놓쳤음)
    box = [(x, y) for y in range(FLOOR_BOT - 8, im.height) for x in range(W - 60, W)]
    hit = {(x, y) for x, y in box if max(px[x, y][:3]) > 95 and max(px[x, y][:3]) - min(px[x, y][:3]) < 40}
    hit |= {(x + dx, y + dy) for x, y in hit for dx in (-1, 0, 1) for dy in (-1, 0, 1) if (x + dx, y + dy) in set(box)}
    for x, y in sorted(hit, key=lambda t: t[0]):
        px[x, y] = px[x - 40, y]
    # 바닥만 마을 흙길 쪽으로 (검토 2회: 주황 채도·대비가 마을보다 높고 바닥이 화면 60%라 인상을 좌우) — 벽·차양은 그대로
    import village_grade as vg
    floor = im.crop((0, FLOOR_TOP, W, FLOOR_BOT))
    old = (vg.SAT, vg.LIFT); vg.SAT, vg.LIFT = 0.72, 0.06
    try: floor = vg.grade(floor)
    finally: vg.SAT, vg.LIFT = old
    im.paste(floor, (0, FLOOR_TOP))
    im.save(BASE)
    return im


ROW_H = 7            # 새 판자 줄 높이 (Gemini 판자 약 14.5px의 절반 — 검토 "판자가 마을의 3배")
FLOOR_SEED = 11


def _lum(c):
    return 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]


def floor_palette(im):
    """원래 바닥에서 색 뽑기: 판자 바탕(밝기 165~215 중앙값), 줄(115~145 중앙값)."""
    px = im.load(); base, line = [], []
    for y in range(FLOOR_TOP + 20, FLOOR_BOT - 10, 2):
        for x in range(40, W - 40, 3):
            c = px[x, y][:3]; l = _lum(c)
            if 165 <= l <= 215: base.append(c)
            elif 115 <= l <= 145: line.append(c)
    med = lambda cs: tuple(sorted(c[i] for c in cs)[len(cs) // 2] for i in range(3))
    # 마을 흙길 색(237,219,191, 채도 0.19) 쪽으로 — Gemini 바닥 그대로(221,183,130)는 채도 0.41이라 '혼자 주황' (검토 2026-11-07)
    mix = lambda a, b, t: tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))
    return mix(med(base), (228, 208, 176), 0.6), mix(med(line), (184, 158, 128), 0.5)


def redraw_floor(out, y0, h, pal):
    """y0부터 h줄 바닥을 절반 폭 판자로 다시 그림 (2026-11-07). 줄마다 가운데에서 바깥으로 어두운 벽 경계(밝기<95)까지가 바닥.
    빛(창 쪽 밝음·가장자리 어두움)은 원래 그림의 밝기를 흐리게 해서 곱해 남김."""
    import random
    from PIL import ImageFilter
    rnd = random.Random(FLOOR_SEED)
    base, line = pal
    px = out.load()
    # 빛: 원래 바닥 밝기를 흐리게 (판자 줄 무늬는 지워지고 큰 빛만)
    gray = out.crop((0, y0, W, y0 + h)).convert('L').filter(ImageFilter.BoxBlur(10))
    gp = gray.load(); ref = sorted(gp[x, y] for y in range(0, h, 4) for x in range(60, W - 60, 6))
    ref = ref[len(ref) // 2] or 1
    mul = lambda c, k: tuple(max(0, min(255, int(round(v * k)))) for v in c)
    bounds = []
    for y in range(y0, y0 + h):
        cx = W // 2; l = cx; r = cx
        while l > 0 and _lum(px[l - 1, y][:3]) >= 95: l -= 1
        while r < W - 1 and _lum(px[r + 1, y][:3]) >= 95: r += 1
        bounds.append((l, r))
    row = 0; offset = 0
    for ry in range(0, h, ROW_H):
        # 이 줄의 판자들: 길이 30~90, 줄마다 이음새 위치 엇갈림
        seams = []; x = -rnd.randint(0, 60)
        while x < W: seams.append(x); x += rnd.randint(34, 92)
        planks = [(seams[i], seams[i + 1] if i + 1 < len(seams) else W, rnd.choice((0.95, 0.97, 1.0, 1.0, 1.02, 1.04))) for i in range(len(seams))]
        grains = [(rnd.randint(0, W), ry + rnd.randint(2, ROW_H - 2), rnd.randint(4, 12)) for _ in range(rnd.randint(4, 8))]
        knots = [(rnd.randint(0, W), ry + 3) for _ in range(1 if rnd.random() < 0.35 else 0)]
        for yy in range(ry, min(h, ry + ROW_H)):
            l, r = bounds[yy]; y = y0 + yy
            for xx in range(l, r + 1):
                k = next(t for a, b, t in planks if a <= xx < b)
                if yy == ry: c = line                                     # 줄 사이 선 (2회차 0.92배는 대비가 세서 노이즈처럼 보였음 → 한 단계만)
                elif any(xx == a for a, b, t in planks if a > l): c = line   # 판자 끝 이음새
                else:
                    edge = 1.05 if yy == ry + 1 else 0.95 if yy == ry + ROW_H - 1 else 1.0   # 위 모서리 빛·아래 모서리 그늘 (두께감)
                    c = mul(base, k * edge)
                    if any(gy == yy and gx <= xx < gx + gl for gx, gy, gl in grains): c = mul(c, 0.91)   # 나뭇결
                    if any(abs(xx - kx) <= 1 and abs(yy - ky) <= 0 for kx, ky in knots): c = mul(line, 1.05)  # 옹이
                light = max(0.82, min(1.14, gp[xx, yy] / ref))
                if yy < 8: light *= 0.80 + 0.025 * yy                    # 뒷벽 아래 그늘 (원래 그림에 있던 것)
                px[xx, y] = mul(c, light) + (255,)
    return out


# ---- 벽에 그려진 장식 떼기 (2026-11-07, 사용자 "벽 장식 걸 자리 늘려 줘"): v4 배경은 창 양옆 벽판 두 개에 메뉴판·선반·화분이
# 그려져 있어 새 벽 장식을 걸 데가 x=1 한 칸뿐이었음 → 그림에서 지우고(위아래 깨끗한 줄 사이를 세로로 이어 칠함 — 벽판 가장자리 음영 유지)
# 메뉴판·선반은 같은 그림을 잘라 v4용 벽 장식 그림(menu_board_W4·mug_shelf_W4)으로 씀 → 처음엔 지금과 같아 보이고 옮기거나 치울 수 있음.
# 좌표 = room_base 348폭, (x0, y0, x1, y1). 화분 둘은 가구 데이터에 없어서 지우기만.
WALL_DECOR = {'menu_board': (32, 91, 85, 161), 'mug_shelf': (261, 79, 320, 153)}
WALL_ERASE = [(261, 79, 320, 190)]      # 오른쪽 벽판은 선반+화분을 한 번에 (두 상자를 따로 칠하니 경계에서 화분 색이 섞여 세로 얼룩)


def _fill_vertical(im, box):
    x0, y0, x1, y1 = box; p = im.load()
    def avg(xc, ys):   # 위·아래 끝 색: 5칸 × 3줄 평균 (1회차: 한 점만 쓰니 세로 줄무늬가 생김)
        cs = [p[x_, y_] for x_ in range(xc - 2, xc + 3) for y_ in ys if 0 <= x_ < im.width]
        return tuple(sum(c[i] for c in cs) / len(cs) for i in range(3))
    for x in range(x0, x1):
        a, b = avg(x, (y0 - 3, y0 - 2, y0 - 1)), avg(x, (y1, y1 + 1, y1 + 2))
        for y in range(y0, y1):
            t = (y - y0 + 1) / (y1 - y0 + 1)
            p[x, y] = tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)


def strip_wall(wall):
    """벽(0~FLOOR_TOP) 그림에서 WALL_DECOR·WALL_ERASE를 지움."""
    out = wall.copy()
    covered = lambda b: any(e[0] <= b[0] and e[1] <= b[1] and e[2] >= b[2] and e[3] >= b[3] for e in WALL_ERASE)
    for box in [b for b in WALL_DECOR.values() if not covered(b)] + WALL_ERASE: _fill_vertical(out, box)
    return out


def wall_cutouts():
    """{id: (그림, 그림 아래변의 바닥 위 높이)} — 원래 그림에서 지운 칠과 색이 다른 점만 남김."""
    im = Image.open(BASE).convert('RGBA') if os.path.exists(BASE) else base()
    bare = strip_wall(im.crop((0, 0, W, FLOOR_TOP))); res = {}
    for fid, box in WALL_DECOR.items():
        a, b = im.crop(box), bare.crop(box); pa, pb = a.load(), b.load()
        for y in range(a.height):
            for x in range(a.width):
                if sum(abs(pa[x, y][i] - pb[x, y][i]) for i in range(3)) < 24: pa[x, y] = (0, 0, 0, 0)
        # 가장자리의 밝은 번짐(벽보다 밝은 점)은 벽에 녹아 있던 것이라 뺌 (1회차: 흰 테두리 점이 떠 보임)
        for y in range(a.height):
            for x in range(a.width):
                c = pa[x, y]
                if c[3] and sum(c[:3]) > sum(pb[x, y][:3]) + 10: pa[x, y] = (0, 0, 0, 0)
        import gem_furniture_cut as gfc
        a = gfc.trim_bumps(gfc.drop_specks(a, keep=12))
        bb = a.getbbox(); a = a.crop(bb)
        res[fid] = (a, FLOOR_TOP - (box[1] + bb[3]))
    return res


def room(D):
    im = Image.open(BASE).convert('RGBA') if os.path.exists(BASE) else base()
    need = D * CD
    top = im.crop((0, FLOOR_TOP, W, BAND_TOP))
    band = im.crop((0, BAND_TOP, W, BAND_TOP + PERIOD))
    rest = im.crop((0, BAND_TOP, W, FLOOR_BOT))
    have = FLOOR_BOT - FLOOR_TOP
    n = round((need - have) / PERIOD)
    parts = [top]
    if n >= 0:
        parts += [band] * n + [rest]
    else:
        parts.append(rest.crop((0, min(rest.height - 1, -n * PERIOD), W, rest.height)))
    fh = sum(p.height for p in parts)
    floor = Image.new('RGBA', (W, fh)); y = 0
    for p in parts: floor.alpha_composite(p, (0, y)); y += p.height
    if fh != need: floor = floor.resize((W, need), Image.NEAREST)
    wall = strip_wall(im.crop((0, 0, W, FLOOR_TOP))); front = im.crop((0, FLOOR_BOT, W, im.height))
    out = Image.new('RGBA', (W, FLOOR_TOP + need + front.height))
    out.alpha_composite(wall, (0, 0)); out.alpha_composite(floor, (0, FLOOR_TOP)); out.alpha_composite(front, (0, FLOOR_TOP + need))
    redraw_floor(out, FLOOR_TOP + 4, need - 4, floor_palette(im))   # 걸레받이 아래 4줄(그늘)부터
    return out, SIDE, out.height - FLOOR_TOP     # (그림, 기준점 x, 아래에서 바닥 위쪽까지)


if __name__ == '__main__':
    base()
    S = os.path.join(ROOT, 'docs/design/drafts')
    row = [room(D)[0] for D in (10, 14, 18)]
    sheet = Image.new('RGBA', (sum(r.width for r in row) + 20, max(r.height for r in row)), (64, 51, 43, 255)); x = 0
    for r in row: sheet.alpha_composite(r, (x, 0)); x += r.width + 10
    sheet.save(os.path.join(S, '카페안_Gemini_깊이별.png'))
    print('ok', [r.size for r in row])
