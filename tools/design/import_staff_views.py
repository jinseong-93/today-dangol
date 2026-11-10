"""Gemini에서 받은 영업 직원 앞·뒤·옆모습 → 게임 그림 (2026-11-10, 요청서 gemini-request-v6-shift.md 5번).
- 받은 시트: docs/design/gem_refs/staff_busser_raccoon.webp (너구리 = 치우기), staff_server_otter.webp (수달 = 서빙), staff_cook_fox.webp (여우 = 바리스타 보조). 한 줄에 앞 · 뒤 · 왼쪽 보는 옆.
- sheet_to_px로 48×54 · 키 52px (손님 46 < 직원 52 < 사장님 56) · 색 32개 → 안쪽 구멍 메움 → 초록 번짐 고침 → 명암(shade_sprites)
- 초록 번짐: 연한 초록 배경이 접시·행주·귀 끝에 섞여 옅은 민트색이 됨 → 옅은 민트(밝고 초록이 살짝 센 색)만 같은 밝기의 크림색으로. 앞치마 초록(더 어둡고 진함)은 그대로
- 결과: Assets/Resources/Sprites/Staff/{busser,server}(_back · _side).png (기준점 = 아래 가운데에서 1px 위, 사장님과 같음), 명암 전 그림은 docs/design/drafts/staff/
사용: python3 tools/design/import_staff_views.py
"""
import os, subprocess, sys, tempfile
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import shade_sprites as ss
from import_owner_views import fill_holes

REF = 'docs/design/gem_refs'
DRAFT = 'docs/design/drafts/staff'
GAME = 'Assets/Resources/Sprites/Staff'
SHEETS = {'busser': 'staff_busser_raccoon.webp', 'server': 'staff_server_otter.webp', 'cook': 'staff_cook_fox.webp'}   # cook = 바리스타 보조(여우)
VIEWS = (('front', ''), ('back', '_back'), ('side', '_side'))
UNMINT = {'busser'}   # 흰 접시·행주가 있는 너구리만 — 수달은 앞치마 밝은 면이 같은 색대라 건드리면 앞치마가 크림색이 됨


DARK, CREAM, RIM, FUR = (56, 38, 29, 255), (229, 202, 173, 255), (205, 160, 120, 255), (98, 68, 58, 255)


def touch(sid, v, im):
    """손보정 (2026-11-10 처음 보는 검토자 지적 순서대로). 좌표 = 48×54 그림."""
    p = im.load()
    if sid == 'server' and v == 'side':
        im = im.transpose(Image.FLIP_LEFT_RIGHT)            # 받은 그림이 오른쪽을 봄 → 다른 옆모습처럼 왼쪽으로
        p = im.load()
        for y in range(24, 31):                              # 쟁반이 배경색에 물들어 올리브색 → 앞모습과 같은 나무색
            for x in range(0, 14):
                r, g, b, a = p[x, y]
                if a and g >= r - 6 and r > 90: p[x, y] = (184, 137, 102, 255) if r < 190 else RIM
        return im
    if sid == 'cook' and v == 'side':
        im = im.transpose(Image.FLIP_LEFT_RIGHT)            # 여우도 받은 그림이 오른쪽을 봄
        p = im.load()
        for y in range(42, 46): p[25, y] = p[27, y]          # 다리 안에 박힌 흰 줄
        return im
    if sid == 'cook' and v == 'front':
        WHITE = (247, 242, 232, 255)
        # 꼬리 끝 흰 털: 크림색이 바닥 그림자로 걸러져 테두리만 남고 비어 있었음 → 채우고 위쪽 테두리를 이음
        for y, (x0, x1) in {43: (34, 38), 44: (34, 38), 45: (34, 38), 46: (34, 38), 47: (34, 37), 48: (34, 36), 49: (33, 34)}.items():
            for x in range(x0, x1 + 1): p[x, y] = WHITE
        for x in range(35, 38): p[x, 42] = DARK
        for y in range(43, 49): p[33, y] = p[31, y]          # 주황 털과 흰 끝 사이의 진한 줄 → 털색
        # 눈: 왼쪽 2칸 · 오른쪽 1칸 폭 → 양쪽 2×2 점 눈 + 반짝임
        fur = p[19, 12]
        p[15, 13] = fur; p[22, 13] = fur
        for ex in (15, 21):
            for dx in (0, 1):
                for dy in (0, 1): p[ex + dx, 14 + dy] = DARK
            p[ex, 14] = WHITE
        # 귀 안쪽 흰 털에 섞인 배경 민트색
        for y in range(4, 12):
            for x in range(48):
                r, g, b, a_ = p[x, y]
                if a_ and g > r + 12 and g > b + 12: p[x, y] = WHITE
    if sid == 'server' and v == 'front':
        # 눈: 한쪽은 3점·다른 쪽은 1점에 배경 민트색 반짝임 → 양쪽 2×2 점 눈 + 왼쪽 위 반짝임 (손님 눈과 같은 모양)
        for ex in (13, 22):
            for dx in (0, 1):
                for dy in (0, 1): p[ex + dx, 8 + dy] = DARK
            p[ex, 8] = (247, 242, 232, 255)
        # 입: 코 아래 가로 줄 두 개가 감은 눈처럼 보임 → 작은 'ㅅ' 입
        for x in (15, 16, 21): p[x, 14] = CREAM
        p[17, 14] = DARK; p[20, 14] = DARK; p[18, 15] = DARK; p[19, 15] = DARK
        # 쟁반 윗줄을 밝게: 갈색 배 위에서 갈색 쟁반이 묻힘
        for x in range(12, 27): p[x, 28] = RIM
    if sid == 'server' and v == 'back':
        for y in range(38, 45): p[12, y] = (0, 0, 0, 0)     # 몸 밖으로 번진 옅은 초록 줄
        if p[32, 50][3]: p[32, 50] = FUR                     # 발 옆 초록 점
    return im


APRON, APRON_SH, APRON_DK = (136, 178, 125, 255), (113, 145, 104, 255), (80, 101, 73, 255)


def busser_side_apron(im):
    """너구리 옆모습 앞치마 (2026-11-10 사용자 "너구리 옆모습 앞치마 더 고쳐줘"): 치마만 네모로 떠 있어 초록 가방처럼 보였음 →
    목 끈에서 가슴 판(bib)을 허리까지 잇고, 허리선을 진한 초록 띠로, 치마가 옆구리를 2px 감싸게, 아랫단 모서리를 둥글게."""
    p = im.load()
    bib = {24: (19, 20), 25: (18, 20), 26: (17, 20), 27: (17, 20), 28: (19, 21), 29: (18, 21), 30: (17, 22), 31: (17, 22), 32: (17, 22)}
    for y, (x0, x1) in bib.items():
        for x in range(x0, x1 + 1):
            if p[x, y][3] and sum(p[x, y][:3]) > 200: p[x, y] = APRON_SH if x == x1 else APRON     # 팔·손(진한 색)은 그대로
    for y in range(34, 45):                                                                         # 치마 안에 박힌 회색 털 점
        for x in range(15, 23):
            r, g, b_, al = p[x, y]
            if al and not (g > r + 15 and g > b_ + 15): p[x, y] = APRON
    for x in range(13, 24): p[x, 33] = APRON_DK                                                     # 허리 띠
    for y in range(34, 45):
        p[23, y] = APRON_SH; p[24, y] = APRON_SH                                                    # 옆구리로 감김
        if y < 43: p[25, y] = APRON_DK
    p[24, 43] = APRON_DK; p[24, 44] = APRON_DK
    p[14, 45] = (0, 0, 0, 0); p[14, 44] = APRON_DK; p[15, 45] = APRON_DK                             # 아랫단 앞 모서리
    return im


def outline(im):
    """외곽선을 사장님·손님처럼 이어진 진한 한 줄로 (검토자: 너구리는 회색 테두리, 수달은 귀·팔만 진함).
    바깥과 닿은 점을 같은 계열의 진한 색으로 — 이미 진한 점은 그대로, 흰 접시·행주는 덜 진하게."""
    src = im.copy(); q = src.load(); p = im.load(); w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = q[x, y]
            if not a: continue
            if not any(not (0 <= x + i < w and 0 <= y + j < h) or q[x + i, y + j][3] == 0 for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))): continue
            lum = r + g + b
            if lum < 230: continue
            k = 0.5 if lum > 600 else 0.46
            p[x, y] = (int(r * k * 1.04), int(g * k * 0.96), int(b * k * 0.9), a)
    return im


def unmint(im):
    p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = p[x, y]
            if a and r > 150 and g - r > 8 and g >= b:      # 옅은 민트 (앞치마는 r 136 이하)
                p[x, y] = (min(255, g + 8), g - 4, max(0, g - 26), a)
    return im

if __name__ == '__main__':
    os.makedirs(DRAFT, exist_ok=True); os.makedirs(GAME, exist_ok=True)
    for sid, sheet in SHEETS.items():
        tmp = tempfile.mkdtemp()
        env = dict(os.environ, PX_FIT='52', PX_CANVAS='48x54')
        subprocess.run([sys.executable, 'tools/design/sheet_to_px.py', f'{REF}/{sheet}', tmp, ','.join(v for v, _ in VIEWS), '4000', '32'], check=True, env=env)
        for v, suf in VIEWS:
            im = fill_holes(Image.open(os.path.join(tmp, f'guest_{v}_sit.png')).convert('RGBA'))
            if sid in UNMINT: im = unmint(im)
            im = touch(sid, v, im)
            if sid == 'busser' and v == 'side': im = busser_side_apron(im)
            im = outline(im)
            im.save(os.path.join(DRAFT, f'{sid}{suf}.png'))
            ss.shade(im).save(os.path.join(GAME, f'{sid}{suf}.png'))
    print('staff views ok')
