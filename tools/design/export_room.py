"""Unity 쿼터뷰 방용 스프라이트 내보내기.
- 방 배경(바닥 8×8 + 뒷벽 2면 + 창문) 한 장
- 가구 30개 + 테이블: 칸 중심 기준점(pivot)을 함께 기록 → Unity에서 칸 좌표에 정확히 놓기 위함
모든 그림은 furniture_px.py와 같은 쿼터뷰 공식(복셀 C=6px, 1칸 = 복셀 8×8 = 화면 48×24px)을 쓴다.
사용: python3 export_room.py <저장소 루트>
"""
import os, sys, json
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import furniture_px as fp

ROOT = sys.argv[1]
SPR_DIR = os.path.join(ROOT, "Assets/Resources/Sprites")
C, N = fp.C, 8
hx, mix, tone, INK = fp.hx, fp.mix, fp.tone, fp.INK

def iso_fn(OX, OY):
    return lambda x, y: (OX + (x - y) * C // 2, OY + (x + y) * C // 4)

def draw_vox(vox, W, H, OX, OY):
    """furniture_px.render와 같은 그리기(윗면 밝게/왼쪽 기본/오른쪽 어둡게 + 같은 계열 외곽선), 캔버스만 크게."""
    iso = iso_fn(OX, OY)
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); p = im.load()
    for (x, y, z) in sorted(vox, key=lambda v: (v[0] + v[1], v[2], v[0])):
        col = vox[(x, y, z)]
        sx, sy = iso(x, y); sx -= C // 2; sy -= z * C // 2 + C // 2
        faces = {"T": (x, y, z + 1) not in vox, "L": (x, y + 1, z) not in vox, "R": (x + 1, y, z) not in vox}
        for name, pix, lt in (("T", fp.SPR[0], 1), ("L", fp.SPR[1], 0), ("R", fp.SPR[2], -1)):
            if name != "T" and not faces[name] and faces["T"]: lt = 1
            c = tone(col, lt)
            for (i, j) in pix:
                X, Y = sx + i, sy + j
                if 0 <= X < W and 0 <= Y < H: p[X, Y] = c + (255,)
    snap = im.copy().load()
    for y in range(H):
        for x in range(W):
            if snap[x, y][3]: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + dx, y + dy
                if 0 <= X < W and 0 <= Y < H and snap[X, Y][3]:
                    p[x, y] = mix(snap[X, Y][:3], INK, .55) + (255,); break
    return im

def crop_with_pivot(im, ax, ay):
    """잘라내고, 기준점(ax, ay: 위에서부터 픽셀)을 Unity식 '왼쪽 아래 기준 픽셀'로 돌려준다."""
    l, t, r, b = im.getbbox()
    return im.crop((l, t, r, b)), (ax - l, b - ay)

# ---------------------------------------------------------------- 방 배경
TILE_A, TILE_B, GROUT = hx("#F3E2C4"), hx("#EBD5B0"), hx("#D9BF94")
WALL, WALL_TOP, WAINS, WAINS_TOP = hx("#F6E3C6"), hx("#8A5A3B"), hx("#C8925C"), hx("#A8743F")
GLASS, FRAME, BASE = hx("#CDEBF5"), hx("#8A5A3B"), hx("#8A5A3B")
WALL_H = 17
room = fp.V()
S = N * 8
for x in range(S):
    for y in range(S):
        cx, cy = x // 8, y // 8
        c = GROUT if (x % 8 == 0 or y % 8 == 0) else (TILE_A if (cx + cy) % 2 == 0 else TILE_B)
        room[(x, y, -1)] = c
        if x == S - 1 or y == S - 1:            # 앞쪽 가장자리는 나무 받침
            room[(x, y, -2)] = BASE; room[(x, y, -3)] = BASE
for i in range(-1, S):
    for z in range(-3, WALL_H + 1):
        if z == WALL_H: c = WALL_TOP
        elif z <= 4: c = WAINS_TOP if z == 4 else WAINS
        else: c = WALL
        room[(-1, i, z)] = c                     # 왼쪽 뒷벽 (방 쪽 면 = 어두운 오른쪽 면)
        if i >= 0: room[(i, -1, z)] = c          # 오른쪽 뒷벽 (방 쪽 면 = 기본 왼쪽 면)
for x in range(34, 53):                          # 오른쪽 벽 창문
    for z in range(8, 15):
        edge = x in (34, 52) or z in (8, 14) or x == 43
        room[(x, -1, z)] = FRAME if edge else GLASS

RW, RH = S * C + 40, S * C // 2 + (WALL_H + 6) * C // 2 + 40
ROX, ROY = RW // 2, (WALL_H + 6) * C // 2 + 20
room_im = draw_vox(room, RW, RH, ROX, ROY)
riso = iso_fn(ROX, ROY)
ax, ay = riso(3.5, 3.5)                          # 칸 (0,0) 중심
room_im, room_pivot = crop_with_pivot(room_im, ax, ay)
os.makedirs(os.path.join(SPR_DIR, "Room"), exist_ok=True)
room_im.save(os.path.join(SPR_DIR, "Room/room_bg.png"))

# 바닥 윗면의 실제 중심이 기준점에서 얼마나 떨어졌는지 (클릭 → 칸 계산 보정용)
one = fp.V()
for x in range(8):
    for y in range(8): one[(x, y, -1)] = TILE_A
W1, H1 = 8 * C + 24, 8 * C // 2 + 20 * C // 2 + 24; O1X, O1Y = W1 // 2, 20 * C // 2 + 8
im1 = draw_vox(one, W1, H1, O1X, O1Y); px1 = im1.load(); top = tone(TILE_A, 1)
pts = [(x, y) for x in range(W1) for y in range(H1) if px1[x, y][:3] == top]
cx1 = sum(p[0] for p in pts) / len(pts); cy1 = sum(p[1] for p in pts) / len(pts)
a1x, a1y = iso_fn(O1X, O1Y)(3.5, 3.5)
floor_off = (round(cx1 - a1x, 2), round(-(cy1 - a1y), 2))   # Unity 방향(위가 +)

# ---------------------------------------------------------------- 가구 + 테이블
FW, FH = 8 * C + 24, 8 * C // 2 + 20 * C // 2 + 24
FOX, FOY = FW // 2, 20 * C // 2 + 8
fax, fay = iso_fn(FOX, FOY)(3.5, 3.5)
pivots = []
items = [(fid, f) for fid, _, _, f in fp.MODELS] + [("table", fp.cafe_table)]
for fid, f in items:
    im = fp.render(f(), fp.GLOW.get(fid))
    assert im.size == (FW, FH)
    im, pv = crop_with_pivot(im, fax, fay)
    im.save(os.path.join(SPR_DIR, "Furniture", f"{fid}.png"))
    pivots.append({"id": fid, "x": pv[0], "y": pv[1], "flat": fid.endswith("rug")})   # 러그는 바닥에 깔림 → 항상 맨 아래

layout = {
    "_note": "export_room.py가 만든 파일. 단위는 그림 픽셀(=Unity 월드 1). 칸 (x,y) 중심 = ((x-y)*cellHalfW, -(x+y)*cellHalfH)",
    "cellHalfW": 8 * C // 2, "cellHalfH": 8 * C // 4,
    "roomPivotX": room_pivot[0], "roomPivotY": room_pivot[1],
    "floorOffsetX": floor_off[0], "floorOffsetY": floor_off[1],
    "guestPivotX": 24, "guestPivotY": 1, "guestBackOffset": 10,
    "furniture": pivots,
}
with open(os.path.join(ROOT, "Assets/Resources/Data/sprite_layout.json"), "w") as fo:
    json.dump(layout, fo, ensure_ascii=False, indent=2)
print("room", room_im.size, "pivot", room_pivot, "floorOff", floor_off, "items", len(pivots))
