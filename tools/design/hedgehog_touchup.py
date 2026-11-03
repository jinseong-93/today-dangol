"""고슴도치 48px 손보기: 격자 다수결로 묻히는 작은 소품(꽃 머리핀·들꽃·체크 앞치마·선원 모자)을 손으로 다시 찍는다.
사용: python3 hedgehog_touchup.py <guest_hedgehog_*_sit.png 폴더>
"""
import os, sys
from PIL import Image
D = sys.argv[1]
hx = lambda h: tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)
INK, PINK, PINK2, YEL, GRN, GRN2 = hx("#5A2E22"), hx("#EE7F86"), hx("#C9525E"), hx("#F6D36B"), hx("#7DB05E"), hx("#4F8240")
RED, RED2, WHT, NAVY, NAVY2, CAP, CAP2 = hx("#D9534F"), hx("#A93A36"), hx("#FBF3EA"), hx("#2F3D63"), hx("#1F2944"), hx("#FFFFFF"), hx("#D9DCE6")

def load(k):
    p = os.path.join(D, f"guest_hedgehog_{k}_sit.png"); return p, Image.open(p).convert("RGBA")

# a 밤송이: 머리 꽃 핀 + 손에 든 들꽃
p, im = load("a"); px = im.load()
belly = px[25, 33]
for x in range(26, 35):
    for y in range(27, 37):
        if px[x, y][3] and sum(px[x, y][:3]) < 520: px[x, y] = belly          # 뭉개진 갈색 정리
def flower(cx, cy):
    for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)): px[cx + dx, cy + dy] = PINK
    for dx, dy in ((-1, -1), (1, -1), (-1, 1), (1, 1)): px[cx + dx, cy + dy] = PINK2
    px[cx, cy] = YEL
spine = px[8, 22]
for x in range(9, 17):            # 원래 핀 자리의 베이지 얼룩은 가시 색으로
    for y in range(6, 13):
        c = px[x, y]
        if c[3] and (sum(c[:3]) > 480 or (14 <= x <= 16 and 7 <= y <= 10)) and not (x >= 15 and y >= 11): px[x, y] = spine
flower(12, 10)
for y in range(31, 37): px[30, y] = GRN
px[29, 33] = GRN2; px[31, 34] = GRN2
flower(30, 29)
im.save(p)

# b 가시: 체크 앞치마 (쿠키는 남김)
p, im = load("b"); px = im.load()
cookie = lambda x, y: 28 <= x <= 33 and 31 <= y <= 37 and sum(px[x, y][:3]) < 450
for y in range(34, 41):
    for x in range(21, 40):
        if not px[x, y][3] or cookie(x, y): continue
        if x in (21, 39) or y == 40: px[x, y] = RED2; continue
        px[x, y] = RED if (x // 2 + y // 2) % 2 else WHT
for x in range(22, 39):          # 앞치마 윗단
    if not cookie(x, 34): px[x, 34] = RED2
im.save(p)

# c 동글: 선원 모자 다시 그리기
p, im = load("c"); px = im.load()
for x in range(20, 40):
    for y in range(0, 4): px[x, y] = (0, 0, 0, 0)
fur = px[30, 13]
for x in range(22, 39):
    for y in range(4, 11):
        if px[x, y][3]: px[x, y] = fur
rows = {3: (25, 34), 4: (23, 36), 5: (22, 37), 6: (22, 37), 7: (23, 36)}
for y, (a, b) in rows.items():
    for x in range(a, b + 1):
        edge = x in (a, b) or y == 3
        px[x, y] = NAVY2 if edge else (CAP if y < 6 else CAP2)
for x in range(23, 37): px[x, 8] = NAVY          # 남색 띠
for x in range(24, 38): px[x, 9] = NAVY2         # 챙
px[29, 8] = YEL                                  # 금색 배지
im.save(p)
print("ok")
