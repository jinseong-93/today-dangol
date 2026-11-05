"""손님 원본 그림의 '안쪽 구멍' 메우기 (2026-11-05 발견).
Gem 시안을 도트로 바꿀 때 흰 배경과 함께 몸 안의 흰색(흰 고양이·토끼·펭귄 몸, 부엉이 배, 곰 주둥이, 안경알)까지 투명해져
게임에서 바닥이 몸을 뚫고 보였음. 바깥과 이어지지 않은 투명 칸 = 원래 흰색 → 따뜻한 흰색으로 채움. 원본(drafts)을 고침, 다시 돌려도 같음.
사용: python3 tools/design/fill_holes.py
"""
import glob
from PIL import Image

WARM_WHITE = (247, 242, 232, 255)
for f in sorted(glob.glob('docs/design/drafts/guests*/guest_*_sit.png')):
    im = Image.open(f).convert('RGBA'); w, h = im.size; p = im.load()
    outside, st = set(), [(x, y) for x in range(w) for y in (0, h - 1)] + [(x, y) for y in range(h) for x in (0, w - 1)]
    while st:
        x, y = st.pop()
        if (x, y) in outside or not (0 <= x < w and 0 <= y < h) or p[x, y][3] > 0: continue
        outside.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    n = 0
    for y in range(h):
        for x in range(w):
            if p[x, y][3] == 0 and (x, y) not in outside: p[x, y] = WARM_WHITE; n += 1
    if n: im.save(f); print(f, n)
