"""쿼터뷰 도트 장면 시험: 복셀로 만든 가구 + 도트 보리.
사용: python3 iso_scene.py <res 32|48> <outline ink|tone> <out.png> <out_x4.png>
"""
import sys, math
from PIL import Image, ImageDraw

RES = int(sys.argv[1]); OUTLINE = sys.argv[2]
K = RES / 32                     # 보리 배율
C = 4 if RES == 32 else 6        # 복셀 하나의 화면 크기(가로). 윗면 C×C/2
INK = (59, 42, 32)

def hx(h): return tuple(int(h[i:i+2], 16) for i in (1, 3, 5))
def mix(a, b, t): return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))
def tone(c, light): return mix(c, (255, 255, 255), 0.28) if light > 0 else (mix(c, INK, 0.22) if light < 0 else c)

# ---------------------------------------------------------------- 캔버스
TILE_W = 8 * C                   # 바닥 타일 한 칸 = 복셀 8개
N = 5
W = TILE_W * N + 16
H = TILE_W * N // 2 + 8 * C * 2 + 24
img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
OX, OY = W // 2, 8 * C * 2 // 1 + 10

def iso(x, y):                   # 복셀 좌표(바닥) → 화면
    return OX + (x - y) * C // 2, OY + (x + y) * C // 4

# ---------------------------------------------------------------- 방 (벽 + 바닥)
d = ImageDraw.Draw(img)
WALL_H = 8 * C * 2 - 4 * C
L, R, T, B = iso(0, N * 8), iso(N * 8, 0), iso(0, 0), iso(N * 8, N * 8)
d.polygon([T, L, (L[0], L[1] - WALL_H), (T[0], T[1] - WALL_H)], fill=hx("#F6E3C6"))
d.polygon([T, R, (R[0], R[1] - WALL_H), (T[0], T[1] - WALL_H)], fill=hx("#EED3AC"))
band = 2 * C
d.polygon([T, L, (L[0], L[1] - band), (T[0], T[1] - band)], fill=hx("#D9B48A"))
d.polygon([T, R, (R[0], R[1] - band), (T[0], T[1] - band)], fill=hx("#CFA77C"))
# 창문 (오른쪽 벽)
def on_wall_r(t, up): x, y = T[0] + (R[0] - T[0]) * t, T[1] + (R[1] - T[1]) * t; return (round(x), round(y - up))
win = [on_wall_r(.35, WALL_H * .45), on_wall_r(.75, WALL_H * .45), on_wall_r(.75, WALL_H * .85), on_wall_r(.35, WALL_H * .85)]
d.polygon(win, fill=hx("#CDEBF5"), outline=hx("#8A5A3B"))
mid = [on_wall_r(.55, WALL_H * .45), on_wall_r(.55, WALL_H * .85)]
d.line(mid, fill=hx("#8A5A3B"))
# 메뉴 보드 (왼쪽 벽)
def on_wall_l(t, up): x, y = T[0] + (L[0] - T[0]) * t, T[1] + (L[1] - T[1]) * t; return (round(x), round(y - up))
board = [on_wall_l(.3, WALL_H * .5), on_wall_l(.62, WALL_H * .5), on_wall_l(.62, WALL_H * .85), on_wall_l(.3, WALL_H * .85)]
d.polygon(board, fill=hx("#4F5B4A"), outline=hx("#3B2A20"))
for k in range(3):
    a, b = on_wall_l(.36, WALL_H * (.78 - k * .09)), on_wall_l(.56, WALL_H * (.78 - k * .09))
    d.line([a, b], fill=hx("#FFF6E9"))
# 바닥 타일
for ty in range(N):
    for tx in range(N):
        pts = [iso(tx * 8, ty * 8), iso(tx * 8 + 8, ty * 8), iso(tx * 8 + 8, ty * 8 + 8), iso(tx * 8, ty * 8 + 8)]
        d.polygon(pts, fill=hx("#E9C9A0") if (tx + ty) % 2 else hx("#E2BE92"))
# 자리 1 범위 (테이블 타일 (2,2) 주변 3×3 → 타일 1~3)
zone = Image.new("RGBA", (W, H), (0, 0, 0, 0)); zd = ImageDraw.Draw(zone)
zd.polygon([iso(8, 8), iso(32, 8), iso(32, 32), iso(8, 32)], fill=(232, 167, 93, 70))
img = Image.alpha_composite(img, zone); d = ImageDraw.Draw(img)

# ---------------------------------------------------------------- 복셀 렌더러
def cube_sprite(c):
    """C×C 육각형 안의 모든 픽셀을 윗면(T)·왼쪽면(L)·오른쪽면(R)으로 나눈다 (빈틈 없음)"""
    T_, L_, R_ = [], [], []
    h = c / 2
    for j in range(c):
        for i in range(c):
            x, y = i + .5, j + .5
            yu = (h / 2) * abs(x - h) / h
            yd = c - (h / 2) * abs(x - h) / h
            if y < yu or y > yd: continue
            if y <= h - yu: T_.append((i, j))
            elif x < h: L_.append((i, j))
            else: R_.append((i, j))
    return T_, L_, R_
SPR = cube_sprite(C)

layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
lp = layer.load()
voxels = {}
def put(x, y, z, col): voxels[(x, y, z)] = col
def render_voxels():
    for (x, y, z) in sorted(voxels, key=lambda v: (v[0] + v[1], v[2], v[0])):
        col = voxels[(x, y, z)]
        sx, sy = iso(x, y); sx -= C // 2; sy -= z * C // 2 - 0
        sy -= C // 2
        faces = {"T": (x, y, z + 1) not in voxels, "L": (x, y + 1, z) not in voxels, "R": (x + 1, y, z) not in voxels}
        for name, pix, lt in (("T", SPR[0], 1), ("L", SPR[1], 0), ("R", SPR[2], -1)):
            # 이웃 블록에 가려진 옆면은, 위가 비어 있으면 윗면처럼 보이도록 윗면 색으로
            if name != "T" and not faces[name] and faces["T"]: lt = 1
            c = tone(col, lt)
            for (i, j) in pix:
                X, Y = sx + i, sy + j
                if 0 <= X < W and 0 <= Y < H:
                    lp[X, Y] = c + (255,)

S = 1 if RES == 32 else 1   # 가구 크기는 타일 기준이라 해상도와 무관 (복셀 크기 C가 커짐)
WOOD, WOOD_D, POT, LEAF, LEAF2, BRASS, CREAM, BEAN = hx("#C8925C"), hx("#8A5A3B"), hx("#C2604A"), hx("#5E8F4F"), hx("#7FAE6E"), hx("#E3A44C"), hx("#F7E9D0"), hx("#E7D3B5")

def cylinder(cx, cy, r, z0, z1, col):
    for z in range(z0, z1 + 1):
        for x in range(math.floor(cx - r), math.ceil(cx + r) + 1):
            for y in range(math.floor(cy - r), math.ceil(cy + r) + 1):
                if (x - cx) ** 2 + (y - cy) ** 2 <= r * r: put(x, y, z, col)
def box(x0, y0, z0, x1, y1, z1, col):
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            for z in range(z0, z1 + 1): put(x, y, z, col)
def blob(cx, cy, cz, rx, ry, rz, col, col2=None):
    for x in range(math.floor(cx - rx), math.ceil(cx + rx) + 1):
        for y in range(math.floor(cy - ry), math.ceil(cy + ry) + 1):
            for z in range(math.floor(cz - rz), math.ceil(cz + rz) + 1):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 + ((z - cz) / rz) ** 2 <= 1:
                    put(x, y, z, col2 if col2 and (x + y + z) % 5 == 0 else col)

def table(tx, ty):
    cx, cy = tx * 8 + 3.5, ty * 8 + 3.5
    cylinder(cx, cy, 1.6, 0, 0, WOOD_D)
    box(int(cx), int(cy), 1, int(cx), int(cy), 5, WOOD_D)
    cylinder(cx, cy, 3.6, 6, 6, WOOD)
def monstera(tx, ty):
    cx, cy = tx * 8 + 3.5, ty * 8 + 3.5
    cylinder(cx, cy, 2.2, 0, 3, POT)
    blob(cx - 1, cy, 7, 2.6, 2.2, 2.2, LEAF, LEAF2)
    blob(cx + 1.5, cy - 1, 8.5, 2.2, 2.2, 2.0, LEAF2, LEAF)
    blob(cx, cy + 1.5, 10, 1.8, 1.8, 1.8, LEAF2)
def gramophone(tx, ty):
    x0, y0 = tx * 8 + 1, ty * 8 + 1
    box(x0, y0, 0, x0 + 4, y0 + 4, 2, WOOD_D)
    box(x0 + 2, y0 + 2, 3, x0 + 2, y0 + 2, 4, BRASS)
    for i in range(4):
        cylinder(x0 + 2 - i * 0.6, y0 + 2 - i * 0.6, 0.8 + i * 0.7, 5 + i, 5 + i, BRASS)
def lamp(tx, ty):
    cx, cy = tx * 8 + 3.5, ty * 8 + 3.5
    cylinder(cx, cy, 1.4, 0, 0, WOOD_D)
    box(int(cx), int(cy), 1, int(cx), int(cy), 8, WOOD_D)
    blob(cx, cy, 10, 2.8, 2.8, 1.8, CREAM)
def beanbag(tx, ty):
    cx, cy = tx * 8 + 3.5, ty * 8 + 3.5
    blob(cx, cy, 1.5, 3.4, 3.4, 2.4, BEAN)

monstera(0, 0)
lamp(4, 0)
gramophone(3, 1)
table(2, 2)
beanbag(1, 2)
table(4, 3)
render_voxels()

# 가구 외곽선
def outline(im, mode, thin=True):
    px = im.load(); w, h = im.size
    src = [[px[x, y] for x in range(w)] for y in range(h)]
    for y in range(h):
        for x in range(w):
            if src[y][x][3]: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + dx, y + dy
                if 0 <= X < w and 0 <= Y < h and src[Y][X][3]:
                    n = src[Y][X][:3]
                    px[x, y] = (INK if mode == "ink" else mix(n, INK, .55)) + (255,)
                    break
outline(layer, OUTLINE)

# ---------------------------------------------------------------- 보리 (도트)
def make_bori(res, mode):
    k = res / 32; S_ = res
    im = Image.new("P", (S_, S_), 0); dd = ImageDraw.Draw(im)
    def ell(cx, cy, rx, ry, c): dd.ellipse([round((cx - rx) * k), round((cy - ry) * k), round((cx + rx) * k) - 1, round((cy + ry) * k) - 1], fill=c)
    def dot(x, y, c, w=1, h=1):
        for i in range(max(1, round(w * k))):
            for j in range(max(1, round(h * k))):
                X, Y = round(x * k) + i, round(y * k) + j
                if 0 <= X < S_ and 0 <= Y < S_: im.putpixel((X, Y), c)
    FUR, SH, HI, LT, EAR, RED, REDS, WHT, CHK, TNG, INKI = 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 1
    for x, y in [(23, 27), (24, 27), (25, 27), (25, 26), (26, 26), (26, 25), (26, 24), (25, 24)]: dot(x, y, FUR)
    ell(11, 27, 3.2, 2.6, FUR); ell(21, 27, 3.2, 2.6, FUR); ell(16, 24.5, 6.6, 5.0, FUR); ell(16, 25.6, 3.4, 3.0, LT)
    ell(16, 12.4, 8.6, 7.4, FUR); ell(8.2, 13.2, 2.0, 5.0, EAR); ell(23.8, 13.2, 2.0, 5.0, EAR); ell(16, 15.6, 4.0, 2.7, LT)
    for x in (13, 14, 15, 17, 18, 19): dot(x, 29, LT)
    for y, xs in ((20, range(11, 21)), (21, range(12, 20)), (22, range(14, 18)), (23, range(15, 17))):
        for x in xs: dot(x, y, RED)
    px = im.load()
    g = lambda x, y: px[x, y] if 0 <= x < S_ and 0 <= y < S_ else 0
    sh = [(x, y) for y in range(S_) for x in range(S_) if px[x, y] == FUR and (g(x + 1, y) == 0 or g(x, y + 1) == 0 or g(x + 1, y + 1) == 0)]
    for p in sh: px[p] = SH
    for x, y in ((14, 22), (17, 22), (15, 23), (16, 23)): dot(x, y, REDS)
    for x, y in ((13, 20), (18, 20), (16, 21)): dot(x, y, WHT)
    # 얼굴
    dot(11, 11, INKI, 2, 2.4); dot(19, 11, INKI, 2, 2.4)
    dot(12, 11, WHT, .6, .6) if k > 1 else dot(12, 11, WHT); dot(20, 11, WHT, .6, .6) if k > 1 else dot(20, 11, WHT)
    dot(15, 14, INKI, 2, 1); dot(14, 16, INKI, 4, 1 if k == 1 else .7); dot(15, 17, TNG, 2, 1)
    dot(9, 14, CHK, 2, 1); dot(21, 14, CHK, 2, 1)
    dot(15, 5, INKI); dot(16, 4, INKI); dot(17, 5, INKI)
    pal = {1: INK, 2: hx("#D9A35B"), 3: hx("#B57F3C"), 4: hx("#EEC27F"), 5: hx("#F3D2A0"), 6: hx("#8A5A2E"), 7: hx("#D9544D"), 8: hx("#A93A36"), 9: (255, 255, 255), 10: hx("#F2A08F"), 11: hx("#E8737A")}
    out = Image.new("RGBA", (S_, S_), (0, 0, 0, 0)); op = out.load()
    for y in range(S_):
        for x in range(S_):
            if px[x, y]: op[x, y] = pal[px[x, y]] + (255,)
    # 귀-머리 경계
    for y in range(S_):
        for x in range(S_):
            if px[x, y] == EAR and any(g(x + dx, y) in (FUR, SH) for dx in (-1, 1)):
                op[x, y] = (INK if mode == "ink" else mix(pal[EAR], INK, .5)) + (255,)
    outline(out, mode)
    return out

bori = make_bori(RES, OUTLINE)
# 빈백 위에 앉히기
bx, by = iso(1 * 8 + 3.5, 2 * 8 + 3.5)
layer.alpha_composite(bori, (round(bx - RES / 2), round(by - RES * 0.95 - 3 * C // 2)))

# 조개 램프 불빛
glow = Image.new("RGBA", (W, H), (0, 0, 0, 0)); gd = ImageDraw.Draw(glow)
lx, ly = iso(4 * 8 + 3.5, 0 * 8 + 3.5); ly -= 10 * C // 2
for r, a in ((5 * C, 40), (3 * C, 60)):
    gd.ellipse([lx - r, ly - r, lx + r, ly + r], fill=(255, 224, 122, a))
img = Image.alpha_composite(img, glow)
img = Image.alpha_composite(img, layer)
img.save(sys.argv[3])
img.resize((W * 4, H * 4), Image.NEAREST).save(sys.argv[4])
print(W, H)
