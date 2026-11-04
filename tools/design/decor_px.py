"""벽 장식·테이블 소품 복셀 모델 (기획 v3-M5 하우징, game-design-v3.md 11-2).
- 벽 장식: 벽면 위 2D 그림 (u = 벽을 따라 0~7, z = 높이, d = 벽에서 튀어나온 정도 0~2).
  왼쪽 벽에 걸면 (x=d, y=u, z), 오른쪽 벽에 걸면 (x=u, y=d, z) → 같은 모델로 두 방향 그림({id}_L, {id}_R).
- 테이블 소품: 칸 안 복셀 모델 (테이블 상판 위 z=5부터, 칸 가운데 3.5, 3.5).
DECOR = [(id, 이름, kind, 소품 태그, 테마, 가격, 분위기, 모델 함수)] — build_v3_data.py와 export_room.py가 같이 씀.
"""
import math
import furniture_px as fp

hx = fp.hx
INKW = hx("#3B2A20")
WOOD, WOODD, CREAM = hx("#8A5A3B"), hx("#6B4226"), hx("#FBF4E2")


class W2(dict):
    """벽 그림: (u, z, d) → 색."""
    def put(s, u, z, c, d=0): s[(round(u), round(z), d)] = c
    def rect(s, u0, z0, u1, z1, c, d=0):
        for u in range(u0, u1 + 1):
            for z in range(z0, z1 + 1): s[(u, z, d)] = c
    def frame(s, u0, z0, u1, z1, edge, fill, d=0):
        for u in range(u0, u1 + 1):
            for z in range(z0, z1 + 1):
                s[(u, z, d)] = edge if u in (u0, u1) or z in (z0, z1) else fill
    def disc(s, cu, cz, r, colf, d=0):
        for u in range(math.floor(cu - r), math.ceil(cu + r) + 1):
            for z in range(math.floor(cz - r), math.ceil(cz + r) + 1):
                dd = math.hypot(u - cu, z - cz)
                if dd <= r: s[(u, z, d)] = colf(dd)

    def to_vox(s, left):
        v = fp.V()
        for (u, z, d), c in s.items():
            v[(d, u, z) if left else (u, d, z)] = c
        return v


# ---------------------------------------------------------------- 벽 장식 (z ≈ 20~34: 바닥 가구 머리 위, 전구 줄 아래)
def menu_board():
    w = W2(); w.frame(0, 22, 7, 31, WOOD, hx("#4F5B4A"))
    for z, (a, b) in ((29, (1, 5)), (27, (1, 6)), (25, (1, 4))):
        for u in range(a, b + 1):
            if (u - a) % 3 != 2: w.put(u, z, hx("#F4EBDA"))
    return w

def wall_clock():
    w = W2(); w.disc(3.5, 27, 3.4, lambda d: WOOD if d > 2.5 else CREAM)
    for u, z in ((3, 27), (3, 28), (3, 29), (4, 27), (5, 27)): w.put(u, z, INKW)   # 바늘은 얼굴과 같은 면 (튀어나오면 어둡게 보임)
    return w

def mug_shelf():
    w = W2()
    for u in range(0, 8): w.put(u, 21, WOOD); w.put(u, 21, WOODD, 1)
    for u0, col in ((0, hx("#F6F3EE")), (3, hx("#D9544D")), (6, hx("#6CC3B8"))):
        for u in (u0, u0 + 1):
            for z in (22, 23): w.put(u, z, col, 1)
    return w

def picture(low, high):
    def f():
        w = W2(); w.frame(0, 22, 7, 30, WOOD, high)
        for u in range(1, 7):
            top = 24 + (1 if 2 <= u <= 4 else 0)
            for z in range(23, top + 1): w.put(u, z, low)
        return w
    return f

def plant_shelf():
    w = W2()
    for u in range(1, 7): w.put(u, 20, WOOD); w.put(u, 20, WOODD, 1)
    for u in (3, 4):
        for z in (21, 22): w.put(u, z, hx("#C2604A"), 1)
    for u, z in ((2, 23), (3, 23), (4, 23), (5, 23), (3, 24), (4, 24), (2, 25), (4, 25), (5, 24)):
        w.put(u, z, hx("#7FAE6E") if (u + z) % 2 else hx("#5E8F4F"), 1)
    return w

def porthole():
    w = W2(); w.disc(3.5, 27, 3.4, lambda d: hx("#E3A44C") if d > 2.4 else (hx("#E6F6FB") if d < 1.2 else hx("#9CD3E6")))
    return w

def retro_poster():
    w = W2(); w.frame(1, 21, 6, 32, hx("#6B2E2A"), hx("#D9544D"))
    w.disc(3.5, 28, 1.8, lambda d: hx("#3E3A40") if d > 0.7 else hx("#F2C14E"))
    for u in range(2, 6): w.put(u, 23, hx("#F6E3C6")); w.put(u, 25, hx("#F6E3C6"))
    return w

def wall_lamp():
    w = W2()
    w.rect(3, 22, 4, 26, WOODD)
    for u in range(2, 6): w.put(u, 27, hx("#E3A44C"), 1); w.put(u, 28, hx("#E3A44C"), 1)
    w.put(3, 26, hx("#FFD45E"), 2); w.put(4, 26, hx("#FFD45E"), 2)
    return w

def small_window():
    w = W2(); w.frame(0, 18, 7, 31, WOOD, hx("#CDEBF5"))
    for z in range(19, 31): w.put(3, z, WOOD)
    for u in range(1, 7): w.put(u, 25, WOOD)
    for u, z in ((1, 29), (5, 22), (6, 28)): w.put(u, z, hx("#E6F6FB"))
    return w

# ---------------------------------------------------------------- 테이블 소품 (상판 위 z=5부터)
def flower_vase():
    v = fp.V(); v.cyl(3.5, 3.5, 1.2, 5, 7, hx("#5AA6C8"))
    v.blob(3.5, 3.5, 9, 2, 2, 1.5, hx("#E2574C"), hx("#FFD45E"), 3)
    return v

def candle():
    v = fp.V(); v.cyl(3.5, 3.5, 1.9, 5, 5, hx("#E3A44C")); v.cyl(3.5, 3.5, 0.9, 6, 9, CREAM)
    v.put(3.5, 3.5, 10, hx("#FFD45E"))
    return v

def cake_stand():
    v = fp.V(); v.cyl(3.5, 3.5, 0.7, 5, 6, CREAM); v.cyl(3.5, 3.5, 2.3, 7, 7, hx("#F6F3EE"))
    v.cyl(3.5, 3.5, 1.6, 8, 9, hx("#F59A8F")); v.put(3.5, 3.5, 10, hx("#E2574C"))
    return v

def mini_cactus():
    v = fp.V(); v.cyl(3.5, 3.5, 1.4, 5, 6, hx("#C2604A")); v.box(3, 3, 7, 4, 4, 11, hx("#5E8F4F"))
    v.box(2, 3, 9, 2, 3, 10, hx("#7FAE6E")); v.box(5, 4, 8, 5, 4, 9, hx("#7FAE6E"))
    return v

def shell_dish():
    v = fp.V(); v.cyl(3.5, 3.5, 2.2, 5, 5, hx("#DCEFF5")); v.cyl(3.5, 3.5, 1.6, 6, 6, hx("#F6F3EE"))
    v.put(3, 3, 7, hx("#F3D3C8")); v.put(4, 4, 7, hx("#E8B2A6")); v.put(4, 3, 7, hx("#F3D3C8"))
    return v

def book_stack():
    v = fp.V()
    for z, (col, dx) in ((5, (hx("#6B8F5E"), 0)), (6, (hx("#C25A4A"), 1)), (7, (hx("#E9B04E"), 0))):
        v.box(2 + dx, 2, z, 5 + dx, 5, z, col)
    return v


# ---------------------------------------------------------------- 좌석 (테이블 세트용, 2026-11-04)
def wood_stool():
    """등받이 없는 나무 스툴: 4인 세트의 앞쪽 자리 (앞을 보는 손님 그림이 등받이에 안 가리게)."""
    v = fp.V()
    for (x, y) in ((2, 2), (5, 2), (2, 5), (5, 5)): v.box(x, y, 0, x, y, 3, fp.WD)
    v.box(2, 2, 4, 5, 5, 4, fp.W_)
    return v


def rotate_chair(vox, facing):
    """기본 의자(등받이 -y, +y를 봄)를 돌린 모델. facing: py(원래)/px/my/mx = 의자가 바라보는 쪽."""
    out = fp.V()
    for (x, y, z), c in vox.items():
        if facing == "py": k = (x, y, z)
        elif facing == "px": k = (y, x, z)              # 등받이 -x
        elif facing == "my": k = (x, 7 - y, z)          # 등받이 +y
        else: k = (7 - y, x, z)                         # mx: 등받이 +x
        out[k] = c
    return out


DECOR = [
    # id, 이름, kind, 태그, 테마, 가격, 분위기, 모델
    ("menu_board", "칠판 메뉴판", "wall", "", "", 40, 2, menu_board),
    ("wall_clock", "둥근 벽시계", "wall", "", "", 40, 2, wall_clock),
    ("small_window", "작은 창문", "wall", "", "", 50, 2, small_window),
    ("mug_shelf", "머그잔 선반", "wall", "snack", "", 60, 2, mug_shelf),
    ("frame_hill", "언덕 그림 액자", "wall", "", "forest", 60, 3, picture(hx("#7FAE6E"), hx("#BFE3EE"))),
    ("plant_shelf", "화분 벽선반", "wall", "plant", "forest", 70, 3, plant_shelf),
    ("frame_sea", "바다 그림 액자", "wall", "", "ocean", 60, 3, picture(hx("#5AA6C8"), hx("#DCEFF5"))),
    ("porthole", "둥근 현창", "wall", "", "ocean", 70, 3, porthole),
    ("retro_poster", "레코드 포스터", "wall", "music", "retro", 60, 3, retro_poster),
    ("wall_lamp", "놋쇠 벽등", "wall", "", "retro", 70, 3, wall_lamp),
    ("flower_vase", "꽃병", "tabletop", "flower", "", 40, 2, flower_vase),
    ("candle", "촛불", "tabletop", "", "retro", 30, 1, candle),
    ("cake_stand", "케이크 스탠드", "tabletop", "snack", "retro", 50, 2, cake_stand),
    ("mini_cactus", "작은 선인장", "tabletop", "plant", "forest", 40, 2, mini_cactus),
    ("book_stack", "책 더미", "tabletop", "book", "forest", 40, 2, book_stack),
    ("shell_dish", "조개 접시", "tabletop", "", "ocean", 40, 2, shell_dish),
    ("wood_stool", "나무 스툴", "seat", "", "", 30, 1, wood_stool),
]
