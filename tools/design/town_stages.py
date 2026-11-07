"""v4 마을 넓히기 단계 그림 (2026-11-07): 완성본(town_bg) 위에 '아직 안 열린 곳'만 덮어 단계 0·1을 만듦.

받은 Gemini 그림 세 장은 픽셀 위치가 맞음(devlog 2026-11-06~07):
  full = 과수원 + 다리·장터 (지금 town_bg) / a = 과수원만 (다리·장터 없음) / b = 다리·장터만 (과수원 없음)
단계:
  0 = 과수원 자리 → b의 풀밭, 다리·장터 자리 → a의 징검돌·빈 땅
  1 = 과수원 열림 (다리·장터 자리만 a)
  2 = 완성본 그대로 (town_bg)
바뀐 곳만 덩어리(마스크)로 잘라 붙이고, 색은 town_bg 팔레트로 맞춰 안 바뀐 곳은 픽셀까지 같게 함.
사용: python3 tools/design/town_stages.py  →  Resources/Sprites/Town/town_bg_s0.png · town_bg_s1.png (+ 마스크 미리보기 drafts/)
"""
import os
from PIL import Image, ImageChops, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
RES = os.path.join(ROOT, 'docs/design/gem_refs/village/results')
OUT = os.path.join(ROOT, 'Assets/Resources/Sprites/Town')
W, H = 540, 960


def small(name):
    return Image.open(os.path.join(RES, name)).convert('RGB').resize((W, H), Image.BOX)


def diff_mask(x, y, box, thresh=40, grow=7, keep=60, close=0):
    """x와 y가 크게 다른 곳(밝기 차 thresh 넘음)만, box 안에서, 작은 잡티 빼고, grow px 넓힘."""
    d = ImageChops.difference(x, y).convert('L').point(lambda v: 255 if v > thresh else 0)
    m = Image.new('L', (W, H), 0)
    m.paste(d.crop(box), box[:2])
    m = m.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))   # 점 잡티 지우기·작은 틈 메우기
    m = drop_small(m, keep)
    for _ in range(grow // 2):
        m = m.filter(ImageFilter.MaxFilter(3))
    for _ in range(close // 2):          # 넓혔다 줄이기: 덩어리 사이 틈을 메워 경계가 두 그림이 같은 곳에 오게 (1회차: 길이 네모로 끊김)
        m = m.filter(ImageFilter.MaxFilter(3))
    for _ in range(close // 2):
        m = m.filter(ImageFilter.MinFilter(3))
    return fill_holes(m)


def fill_holes(m):
    """마스크 안에 갇힌 빈 곳 메우기 (바깥과 이어지지 않은 0)."""
    p = m.load(); seen = set(); st = []
    for x in range(W):
        st += [(x, 0), (x, H - 1)]
    for y in range(H):
        st += [(0, y), (W - 1, y)]
    st = [q for q in st if not p[q]]; seen.update(st)
    while st:
        a, b = st.pop()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (a + dx, b + dy)
            if 0 <= n[0] < W and 0 <= n[1] < H and n not in seen and not p[n]:
                seen.add(n); st.append(n)
    for y in range(H):
        for x in range(W):
            if not p[x, y] and (x, y) not in seen: p[x, y] = 255
    return m


def drop_small(m, keep):
    p = m.load(); seen = set()
    for y in range(H):
        for x in range(W):
            if not p[x, y] or (x, y) in seen: continue
            st = [(x, y)]; seen.add((x, y)); comp = []
            while st:
                a, b = st.pop(); comp.append((a, b))
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    n = (a + dx, b + dy)
                    if 0 <= n[0] < W and 0 <= n[1] < H and n not in seen and p[n]:
                        seen.add(n); st.append(n)
            if len(comp) < keep:
                for xy in comp: p[xy] = 0
    return m


def main():
    bg = Image.open(os.path.join(OUT, 'town_bg.png')).convert('RGB')
    pal = bg.quantize(96, method=Image.MAXCOVERAGE, dither=Image.NONE)   # town_bg는 이미 96색 → 같은 색표
    full, a, b = small('village_full_noanimals.webp'), small('village_stage_a.webp'), small('village_stage_b.webp')

    # 과수원: full과 b(과수원 없음)가 다른 곳 — 오른쪽 가운데 / 다리·장터: full과 a가 다른 곳 — 아래쪽
    orchard = diff_mask(full, b, (290, 320, W, 610), grow=9, close=24)   # 3회차: 위 380이면 사과나무 끝이 일자로 잘림
    market = diff_mask(full, a, (0, 640, W, H), grow=11, close=40)
    # 2회차: 상자 아래 끝(920)에서 풀색이 한 줄로 바뀌고 왼쪽 흙길이 끊김 → 강 아래 남은 땅(800 아래)은 통째로 a에서 (경계가 그림 끝)
    market.paste(255, (0, 800, W, H)); market = fill_holes(market)

    def to_pal(im): return im.quantize(palette=pal, dither=Image.NONE).convert('RGB')
    a_q, b_q = to_pal(a), to_pal(b)
    s1 = bg.copy(); s1.paste(a_q, (0, 0), market)
    wm = (478, 896, 524, 948)            # a 그림 오른쪽 아래 Gemini 반짝이 워터마크 → town_bg(이미 메운 것)로
    s1.paste(bg.crop(wm), wm[:2])
    s0 = s1.copy(); s0.paste(b_q, (0, 0), orchard)
    s1.save(os.path.join(OUT, 'town_bg_s1.png')); s0.save(os.path.join(OUT, 'town_bg_s0.png'))

    # 미리보기: 단계 0·1·2 나란히 + 마스크 빨강
    prev = Image.new('RGB', (W * 3 + 20, H), (255, 255, 255))
    for i, im in enumerate((s0, s1, bg)):
        show = im.copy()
        if i == 0:
            red = Image.new('RGB', (W, H), (230, 40, 40))
            edge = ImageChops.subtract(orchard.filter(ImageFilter.MaxFilter(3)), orchard)
            edge2 = ImageChops.subtract(market.filter(ImageFilter.MaxFilter(3)), market)
            show.paste(red, (0, 0), ImageChops.lighter(edge, edge2))
        prev.paste(show, (i * (W + 10), 0))
    os.makedirs(os.path.join(ROOT, 'docs/design/drafts'), exist_ok=True)
    prev.save(os.path.join(ROOT, 'docs/design/drafts/마을_넓히기_단계0-2.png'))
    print('ok s0/s1', 'orchard px', sum(1 for v in orchard.getdata() if v), 'market px', sum(1 for v in market.getdata() if v))


if __name__ == '__main__':
    main()
