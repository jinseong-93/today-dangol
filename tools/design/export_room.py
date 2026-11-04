"""Unity 쿼터뷰 방용 스프라이트 내보내기.
- 방 배경(바닥 6×6·8×8·10×10 + 뒷벽 2면 + 창문) 크기별로 한 장씩 (v3-M4 바닥 확장)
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
# 바닥 8×8은 그대로. 세로로 긴 화면을 채우려고 장면을 위아래로 키움:
#  - 뒷벽을 높이고(17 → 38복셀, 바닥 깊이의 약 60%) 메뉴판·선반·액자·시계·창문·전구 줄 장식
#  - 앞 모서리 밖에 입구 데크(칸 5개, 방 폭은 넓히지 않음) + 발매트 + 화분 → 대기 손님 자리
TILE_A, TILE_B, GROUT = hx("#F3E2C4"), hx("#EBD5B0"), hx("#D9BF94")
WALL, WALL_TOP, WAINS, WAINS_TOP = hx("#F6E3C6"), hx("#8A5A3B"), hx("#C8925C"), hx("#A8743F")
GLASS, GLASS2, FRAME, BASE = hx("#CDEBF5"), hx("#E6F6FB"), hx("#8A5A3B"), hx("#8A5A3B")
BOARD, CHALK = hx("#4F5B4A"), hx("#F4EBDA")
DECK, DECK2, MAT, MAT2 = hx("#C99A62"), hx("#B8864F"), hx("#C25A4A"), hx("#E8C27A")
POT, LEAF, LEAF2 = hx("#C2604A"), hx("#5E8F4F"), hx("#7FAE6E")
BULB, BULB2, WIRE = hx("#FFD45E"), hx("#FF9F5A"), hx("#5A3A24")
WALL_H, WAINS_H = 38, 7

# 인테리어(v3-M5): 벽지·징두리판·바닥 무늬 한 벌. basic = 원래 그림
STYLES = {
    'basic':  dict(wall=WALL, wall_top=WALL_TOP, wains=WAINS, wains_top=WAINS_TOP, a=TILE_A, b=TILE_B, grout=GROUT, floor='tile'),
    'forest': dict(wall=hx("#E3EBCF"), wall_top=hx("#6B4A2E"), wains=hx("#8A6440"), wains_top=hx("#6B4A2E"),
                   a=hx("#C99A62"), b=hx("#BB8A55"), grout=hx("#9C6E3F"), floor='plank'),
    'ocean':  dict(wall=hx("#DCEFF5"), wall_top=hx("#4E8FA8"), wains=hx("#F4F1EA"), wains_top=hx("#9CC9D9"),
                   a=hx("#F2E3BF"), b=hx("#EAD5A8"), grout=hx("#D8C08F"), floor='tile'),
    'retro':  dict(wall=hx("#F2D7C5"), wall_top=hx("#6B2E2A"), wains=hx("#8E3B36"), wains_top=hx("#6B2E2A"),
                   a=hx("#EFE6D6"), b=hx("#4A4048"), grout=None, floor='checker'),
}

def floor_color(st, x, y):
    cx, cy = x // 8, y // 8
    if st['floor'] == 'plank':   # 나무 마루: 칸마다 긴 판자, 판자 끝은 엇갈림
        if x % 8 == 0 or (y + (x // 8) * 5) % 16 == 0: return st['grout']
        return st['a'] if (x // 4) % 2 == 0 else st['b']
    if st['floor'] == 'checker':  # 체크 무늬(줄눈 없음)
        return st['a'] if (cx + cy) % 2 == 0 else st['b']
    return st['grout'] if (x % 8 == 0 or y % 8 == 0) else (st['a'] if (cx + cy) % 2 == 0 else st['b'])

def build_room(N, style='basic', deck=True):
    """바닥 N×N 방 한 장 (v3-M4 바닥 확장: 6·8·10, v3-M5 인테리어·집). basic 8×8은 예전 room_bg.png와 같은 그림."""
    st = STYLES[style]
    WALL, WALL_TOP, WAINS, WAINS_TOP = st['wall'], st['wall_top'], st['wains'], st['wains_top']
    room = fp.V()
    S = N * 8
    for x in range(S):
        for y in range(S):
            room[(x, y, -1)] = floor_color(st, x, y)
            if x == S - 1 or y == S - 1:            # 앞쪽 가장자리는 나무 받침
                room[(x, y, -2)] = BASE; room[(x, y, -3)] = BASE
    for i in range(-1, S):
        for z in range(-3, WALL_H + 1):
            if z == WALL_H: c = WALL_TOP
            elif z <= WAINS_H: c = WAINS_TOP if z == WAINS_H else WAINS
            else: c = WALL
            room[(-1, i, z)] = c                     # 왼쪽 뒷벽 (방 쪽 면 = 어두운 오른쪽 면)
            if i >= 0: room[(i, -1, z)] = c          # 오른쪽 뒷벽 (방 쪽 면 = 기본 왼쪽 면)

    DZ = 6                                           # 벽이 높아진 만큼 장식을 위로 (가구 머리 위로 보이게)
    def on_left(y, z, c): room[(0, y, z + DZ)] = c   # 왼쪽 벽에 붙은 장식 (방 쪽으로 1복셀)
    def on_right(x, z, c): room[(x, 0, z + DZ)] = c  # 오른쪽 벽에 붙은 장식

    # 왼쪽 벽: 칠판 메뉴판
    for y in range(6, 23):
        for z in range(18, 26):
            edge = y in (6, 22) or z in (13, 25)
            on_left(y, z, FRAME if edge else BOARD)
    for z, (y0, y1) in ((22, (9, 18)), (19, (9, 20)), (16, (9, 16))):
        for y in range(y0, y1 + 1, 1):
            if (y - y0) % 4 != 3: on_left(y, z, CHALK)
    # 왼쪽 벽: 머그잔 선반 (6×6은 조금 앞으로 당김)
    sh = 0 if N >= 8 else -3
    for y in range(29 + sh, 49 + sh): on_left(y, 15, FRAME)
    for y0, col in ((31, hx("#F6F3EE")), (35, hx("#D9544D")), (39, hx("#6CC3B8")), (43, hx("#F2C14E"))):
        for y in (y0 + sh, y0 + sh + 1):
            for z in (16, 17): on_left(y, z, col)
    # 왼쪽 벽: 액자 (언덕 그림), 10×10은 하나 더 (바다 그림)
    frames = [(52, hx("#7FAE6E"))] if N >= 8 else []
    if N >= 10: frames.append((66, hx("#5AA6C8")))
    for f0, low in frames:
        for y in range(f0, f0 + 8):
            for z in range(17, 24):
                edge = y in (f0, f0 + 7) or z in (17, 23)
                on_left(y, z, FRAME if edge else (low if z <= 19 else hx("#BFE3EE")))

    # 오른쪽 벽: 큰 창문 (6×6은 좁은 창), 10×10은 작은 창 하나 더
    wins = [(30, 54, 42)] if N >= 8 else [(24, 44, 34)]
    if N >= 10: wins.append((58, 70, 64))
    for x0, x1, mid in wins:
        for x in range(x0, x1 + 1):
            for z in range(9, 23):
                edge = x in (x0, x1) or z in (9, 22) or x == mid or z == 16
                on_right(x, z, FRAME if edge else (GLASS2 if (x + z) % 7 == 0 else GLASS))
    # 오른쪽 벽: 둥근 시계
    for x in range(11, 20):
        for z in range(18, 27):
            d = ((x - 15) ** 2 + (z - 22) ** 2) ** 0.5
            if d <= 4.4: on_right(x, z, FRAME if d > 3.3 else hx("#FBF4E2"))
    on_right(15, 22, INK); on_right(15, 23, INK); on_right(15, 24, INK); on_right(16, 22, INK); on_right(17, 22, INK)
    # 오른쪽 벽: 작은 화분 선반 (벽 끝 쪽, 6×6은 자리가 없어 생략)
    if N >= 8:
        px0 = S - 7
        for x in range(px0, px0 + 6): on_right(x, 13, FRAME)
        for x in (px0 + 2, px0 + 3):
            for z in (14, 15): on_right(x, z, POT)
        for dx, z in ((1, 16), (2, 16), (3, 16), (4, 16), (2, 17), (3, 17), (3, 18)):
            x = px0 + dx
            on_right(x, z, LEAF2 if (x + z) % 2 else LEAF)
    # 두 벽 위쪽 전구 줄
    for i in range(0, S):
        room[(0, i, WALL_H - 2)] = WIRE if i % 5 else (BULB if (i // 5) % 2 else BULB2)
        room[(i, 0, WALL_H - 2)] = WIRE if i % 5 else (BULB2 if (i // 5) % 2 else BULB)

    # 입구 데크: 앞 모서리 바깥 칸 5개 (가구를 놓을 수 있는 바닥이 아님). 집은 데크 없음
    LANDING = [(N, N - 2), (N, N - 1), (N, N), (N - 1, N), (N - 2, N)] if deck else []
    for cx, cy in LANDING:
        for x in range(cx * 8, cx * 8 + 8):
            for y in range(cy * 8, cy * 8 + 8):
                room[(x, y, -1)] = DECK2 if (x + y) % 4 == 0 else DECK
                room[(x, y, -2)] = BASE; room[(x, y, -3)] = BASE
    for x in range(N * 8 + 1, N * 8 + 7) if deck else []:   # 발매트 (입구 칸 = 대기 손님 자리)
        for y in range(N * 8 + 1, N * 8 + 7):
            room[(x, y, -1)] = MAT2 if x in (N * 8 + 1, N * 8 + 6) or y in (N * 8 + 1, N * 8 + 6) else MAT
    for cx, cy in ((N, N - 2), (N - 2, N)) if deck else ():   # 양쪽 화분
        bx, by = cx * 8 + 2, cy * 8 + 2
        room.box(bx, by, 0, bx + 3, by + 3, 3, POT)
        room.blob(bx + 1.5, by + 1.5, 6, 3.2, 3.2, 3.2, LEAF, LEAF2)

    RW, RH = S * C + 80, (S + 24) * C // 2 + (WALL_H + 6) * C // 2 + 80
    ROX, ROY = RW // 2, (WALL_H + 6) * C // 2 + 30
    room_im = draw_vox(room, RW, RH, ROX, ROY)
    ax, ay = iso_fn(ROX, ROY)(3.5, 3.5)              # 칸 (0,0) 중심
    return crop_with_pivot(room_im, ax, ay)

os.makedirs(os.path.join(SPR_DIR, "Room"), exist_ok=True)
rooms = []
for style in STYLES:
    for n in (6, 8, 10):
        key = f"room_bg_{n}" + ("" if style == 'basic' else f"_{style}")
        im, pv = build_room(n, style)
        im.save(os.path.join(SPR_DIR, f"Room/{key}.png"))
        rooms.append({"key": key, "size": n, "pivotX": pv[0], "pivotY": pv[1]})
        if n == 8 and style == 'basic': room_im, room_pivot = im, pv
    # 사장님 집 (6×6, 입구 데크 없음)
    key = f"home_bg_{style}"
    im, pv = build_room(6, style, deck=False)
    im.save(os.path.join(SPR_DIR, f"Room/{key}.png"))
    rooms.append({"key": key, "size": 6, "pivotX": pv[0], "pivotY": pv[1]})
old = os.path.join(SPR_DIR, "Room/room_bg.png")   # 예전 이름(8×8) — 크기별 파일로 바뀜
if os.path.exists(old): os.remove(old)
if os.path.exists(old + ".meta"): os.remove(old + ".meta")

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
SEAT_LIFT = {"basic_chair": 12, "mushroom_stool": 15, "beanbag": 7, "shell_cushion": 7}   # 기획 v3 좌석 가구
pivots = []
items = [(fid, f) for fid, _, _, f in fp.MODELS] + [("table", fp.cafe_table)]
for fid, f in items:
    im = fp.render(f(), fp.GLOW.get(fid))
    assert im.size == (FW, FH)
    im, pv = crop_with_pivot(im, fax, fay)
    im.save(os.path.join(SPR_DIR, "Furniture", f"{fid}.png"))
    # 러그는 바닥에 깔림 → 항상 맨 아래. 좌석은 손님이 앉는 높이(seatLift, 그림 픽셀) = 앉는 면 복셀 높이 × 3 − 약간
    pivots.append({"id": fid, "x": pv[0], "y": pv[1], "flat": fid.endswith("rug"), "seatLift": SEAT_LIFT.get(fid, 0)})

layout = {
    "_note": "export_room.py가 만든 파일. 단위는 그림 픽셀(=Unity 월드 1). 칸 (x,y) 중심 = ((x-y)*cellHalfW, -(x+y)*cellHalfH)",
    "cellHalfW": 8 * C // 2, "cellHalfH": 8 * C // 4,
    "roomPivotX": room_pivot[0], "roomPivotY": room_pivot[1],
    "rooms": rooms,
    "floorOffsetX": floor_off[0], "floorOffsetY": floor_off[1],
    "guestPivotX": 24, "guestPivotY": 1, "guestBackOffset": 10,
    "furniture": pivots,
}
with open(os.path.join(ROOT, "Assets/Resources/Data/sprite_layout.json"), "w") as fo:
    json.dump(layout, fo, ensure_ascii=False, indent=2)
print("room", room_im.size, "pivot", room_pivot, "floorOff", floor_off, "items", len(pivots))
