"""가구 30개: 복셀 모델 → 쿼터뷰 도트 (48px 손님과 같은 배율, 바닥 1칸 = 복셀 8×8).
명암 규칙: 윗면 밝게 / 왼쪽면 기본 / 오른쪽면 어둡게, 같은 계열 얇은 외곽선.
사용: python3 furniture_px.py <출력 폴더>
"""
import os, sys, math
from PIL import Image, ImageDraw, ImageFont

C = 6
INK = (59, 42, 32)
def hx(h): return tuple(int(h[i:i+2], 16) for i in (1, 3, 5))
def mix(a, b, t): return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))
def tone(c, lt): return mix(c, (255, 255, 255), 0.26) if lt > 0 else (mix(c, INK, 0.24) if lt < 0 else c)

def cube_sprite(c):
    T_, L_, R_ = [], [], []; h = c / 2
    for j in range(c):
        for i in range(c):
            x, y = i + .5, j + .5
            yu = (h / 2) * abs(x - h) / h; yd = c - (h / 2) * abs(x - h) / h
            if y < yu or y > yd: continue
            if y <= h - yu: T_.append((i, j))
            elif x < h: L_.append((i, j))
            else: R_.append((i, j))
    return T_, L_, R_
SPR = cube_sprite(C)

def render(vox, glow=None):
    W, H = 8 * C + 24, 8 * C // 2 + 20 * C // 2 + 24
    OX, OY = W // 2, 20 * C // 2 + 8
    iso = lambda x, y: (OX + (x - y) * C // 2, OY + (x + y) * C // 4)
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); p = im.load()
    for (x, y, z) in sorted(vox, key=lambda v: (v[0] + v[1], v[2], v[0])):
        col = vox[(x, y, z)]
        sx, sy = iso(x, y); sx -= C // 2; sy -= z * C // 2 + C // 2
        faces = {"T": (x, y, z + 1) not in vox, "L": (x, y + 1, z) not in vox, "R": (x + 1, y, z) not in vox}
        for name, pix, lt in (("T", SPR[0], 1), ("L", SPR[1], 0), ("R", SPR[2], -1)):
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
    if glow:
        g = Image.new("RGBA", (W, H), (0, 0, 0, 0)); gd = ImageDraw.Draw(g)
        gx, gy = iso(*glow[:2]); gy -= glow[2] * C // 2
        for r, a in ((26, 36), (16, 56)): gd.ellipse([gx - r, gy - r, gx + r, gy + r], fill=glow[3] + (a,))
        im = Image.alpha_composite(g, im)
    return im

class V(dict):
    def put(s, x, y, z, c): s[(round(x), round(y), round(z))] = c
    def box(s, x0, y0, z0, x1, y1, z1, c):
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                for z in range(z0, z1 + 1): s[(x, y, z)] = c
    def cyl(s, cx, cy, r, z0, z1, c):
        for z in range(z0, z1 + 1):
            for x in range(math.floor(cx - r), math.ceil(cx + r) + 1):
                for y in range(math.floor(cy - r), math.ceil(cy + r) + 1):
                    if (x - cx) ** 2 + (y - cy) ** 2 <= r * r: s[(x, y, z)] = c
    def blob(s, cx, cy, cz, rx, ry, rz, c, c2=None, every=5):
        for x in range(math.floor(cx - rx), math.ceil(cx + rx) + 1):
            for y in range(math.floor(cy - ry), math.ceil(cy + ry) + 1):
                for z in range(max(0, math.floor(cz - rz)), math.ceil(cz + rz) + 1):
                    if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 + ((z - cz) / rz) ** 2 <= 1:
                        s[(x, y, z)] = c2 if c2 and (x * 3 + y * 5 + z * 7) % every == 0 else c
    def disc_y(s, cx, y, cz, r, colf):          # +y 쪽을 바라보는 세로 원판
        for x in range(math.floor(cx - r), math.ceil(cx + r) + 1):
            for z in range(math.floor(cz - r), math.ceil(cz + r) + 1):
                d = math.hypot(x - cx, z - cz)
                if d <= r: s[(x, y, z)] = colf(d)

W_ = hx("#C8925C"); WD = hx("#8A5A3B"); WL = hx("#DDB283")
P = {k: hx(v) for k, v in dict(
    pot="#C2604A", leaf="#5E8F4F", leaf2="#7FAE6E", brass="#E3A44C", cream="#F7E9D0", bean="#E7D3B5", shell="#F3D3C8", shell2="#E8B2A6",
    glass="#BFE3EE", water="#8CCBE0", sea="#3F9C8A", blue="#7EC3E0", red="#D9544D", red2="#B5403A", rose="#D64F63", yellow="#F2C14E",
    white="#F6F3EE", green="#6FA86A", choco="#8A5A3B", cookie="#D9A35B", plate="#F2EEE6", wicker="#C99A5E", apple="#D9544D",
    orange="#EE9A3A", lime="#9BC45A", curtain="#7FAE6E", felt="#8EA3B5", neonpink="#FF7FB0", neoncyan="#7FE3F0", dark="#3E3A40",
    board="#4F5B4A", chalk="#FFF6E9", brick="#B5654B", brick2="#9C5440", fire="#F28C38", fire2="#FFD45E", candle="#FBF4E2",
    log="#A0703F", logring="#E4C79A", mush="#F1E6D2", cap="#D9544D", sail="#FBF8F1", hull="#9C6A35", rugA="#D9544D", rugB="#F6E3C6",
    clock="#F7EFD9", rugW="#F4F0E8", chair="#C8925C", menu="#4F5B4A", pink="#F2A8B6", teal="#6CC3B8", navy="#3F5A7A").items()}

def m(): return V()
MODELS = []
def model(fid, name, tags):
    def deco(f): MODELS.append((fid, name, tags, f)); return f
    return deco

# ---------------- 소품 12
@model("monstera", "몬스테라 화분", "식물·숲속")
def _():
    v = m(); v.cyl(3.5, 3.5, 2.4, 0, 3, P["pot"])
    v.blob(2.6, 3.5, 7, 2.8, 2.4, 2.4, P["leaf"], P["leaf2"]); v.blob(4.8, 2.6, 8.6, 2.4, 2.4, 2.2, P["leaf2"], P["leaf"]); v.blob(3.6, 4.8, 10.2, 2.0, 2.0, 2.0, P["leaf2"])
    return v
@model("seaweed_tank", "해초 수조", "식물·바다")
def _():
    v = m(); v.box(0, 2, 0, 7, 5, 0, WD); v.box(0, 2, 1, 7, 5, 6, P["water"])
    for x, h in ((1, 5), (3, 6), (5, 4), (6, 6)):
        for z in range(1, h + 1): v.put(x, 5, z, P["sea"])
    v.box(0, 2, 7, 7, 5, 7, WD)
    return v
@model("bookshelf", "원목 책장", "책·숲속·조용")
def _():
    v = m(); v.box(0, 4, 0, 7, 7, 10, W_)
    cols = [P["red"], P["navy"], P["leaf"], P["yellow"], P["teal"], P["rose"], P["cream"]]
    for z0 in (1, 6):
        for x in range(1, 7):
            h = 3 + (x * 7 + z0) % 2
            for z in range(z0, z0 + h): v.put(x, 7, z, cols[(x + z0) % len(cols)])
    return v
@model("magazine_rack", "잡지 꽂이", "책·레트로")
def _():
    v = m(); v.box(1, 2, 0, 6, 5, 1, WD)
    for i, c in enumerate((P["red"], P["yellow"], P["blue"])):
        v.box(1, 3 + i, 2, 6, 3 + i, 5 - i, c)
    return v
@model("beanbag", "빈백 쿠션", "쿠션")
def _():
    v = m(); v.blob(3.5, 3.5, 1.6, 3.6, 3.6, 2.6, P["bean"])
    for x in range(2, 6):
        for y in range(2, 6): v.pop((x, y, 4), None)
    return v
@model("shell_cushion", "조개 쿠션", "쿠션·바다")
def _():
    v = m(); v.blob(3.5, 3.5, 1.2, 3.8, 3.4, 1.8, P["shell"])
    for x in range(0, 8, 2):
        for y in range(8):
            for z in range(4):
                if (x, y, z) in v: v[(x, y, z)] = P["shell2"]
    return v
@model("wildflower", "들꽃 화병", "꽃·숲속")
def _():
    v = m(); v.cyl(3.5, 3.5, 1.6, 0, 4, P["blue"])
    for (x, y, h, c) in ((3, 3, 8, P["yellow"]), (4, 4, 9, P["white"]), (2, 4, 7, P["pink"]), (4, 2, 8, P["white"])):
        for z in range(5, h): v.put(x, y, z, P["leaf"])
        v.put(x, y, h, c); v.put(x + 1, y, h, c)
    return v
@model("rose_vase", "장미 화병", "꽃·레트로")
def _():
    v = m(); v.cyl(3.5, 3.5, 1.6, 0, 5, P["brass"])
    for (x, y, h) in ((3, 3, 8), (4, 4, 9), (2, 4, 8)):
        for z in range(6, h): v.put(x, y, z, P["leaf"])
        v.blob(x, y, h, 1.2, 1.2, 1.0, P["rose"])
    return v
@model("gramophone", "축음기", "음악·레트로·활기+2")
def _():
    v = m(); v.box(1, 1, 0, 6, 6, 3, WD); v.box(3, 2, 4, 3, 2, 6, P["brass"])
    for i in range(5):   # 앞(+y)으로 벌어지는 나팔
        r = 0.6 + i * 0.75
        v.disc_y(3.5, 2 + i, 7 + i * 0.5, r, lambda d, r=r: mix(P["brass"], INK, .35) if d < r - 1 and i == 4 else P["brass"])
    return v
@model("conch_music_box", "소라 오르골", "음악·바다·조용+1")
def _():
    v = m(); v.box(1, 2, 0, 6, 5, 2, P["teal"]); v.blob(3.5, 3.5, 5, 2.4, 1.8, 2.2, P["shell"], P["shell2"], 3)
    return v
@model("cookie_stand", "쿠키 진열대", "간식·레트로")
def _():
    v = m(); v.box(3, 3, 0, 4, 4, 7, P["brass"]); v.cyl(3.5, 3.5, 3.4, 2, 2, P["plate"]); v.cyl(3.5, 3.5, 2.4, 6, 6, P["plate"])
    for (x, y, z) in ((1, 3, 3), (5, 4, 3), (3, 1, 3), (4, 5, 3), (3, 3, 7), (2, 4, 7)): v.put(x, y, z, P["cookie"])
    return v
@model("fruit_basket", "과일 바구니", "간식·숲속")
def _():
    v = m(); v.cyl(3.5, 3.5, 3.0, 0, 2, P["wicker"])
    for (x, y, c) in ((2, 3, P["apple"]), (4, 3, P["orange"]), (3, 5, P["lime"]), (5, 5, P["apple"]), (3, 2, P["orange"])):
        v.blob(x, y, 3.6, 1.1, 1.1, 1.0, c)
    return v
# ---------------- 분위기 8
@model("curtain", "두꺼운 커튼", "조용+2·아늑+1")
def _():
    v = m(); v.box(0, 6, 13, 7, 6, 13, WD)
    for x in range(8):
        for z in range(0, 13): v.put(x, 7 - (1 if x % 2 else 0), z, P["curtain"] if x % 2 else mix(P["curtain"], INK, .12))
    return v
@model("sound_panel", "방음 칸막이", "조용+2")
def _():
    v = m()
    for x0 in (0, 4):
        v.box(x0, 6, 0, x0 + 3, 7, 9, P["felt"]); v.box(x0, 6, 10, x0 + 3, 7, 10, WD)
    return v
@model("neon_sign", "네온 간판", "레트로·활기+1·밝음+1")
def _():
    v = m(); v.box(3, 4, 0, 4, 5, 4, P["dark"]); v.box(0, 5, 5, 7, 5, 11, P["dark"])
    for (x, z, c) in ((1, 7, "neonpink"), (2, 8, "neonpink"), (3, 7, "neonpink"), (4, 9, "neoncyan"), (5, 9, "neoncyan"), (6, 9, "neoncyan"), (5, 7, "neoncyan")):
        v.put(x, 6, z, P[c])
    return v
@model("dartboard", "다트판", "활기+2")
def _():
    v = m(); v.box(3, 4, 0, 4, 4, 5, WD)
    ring = lambda d: P["red"] if d < 1 else (P["cream"] if d < 2 else (P["dark"] if d < 3 else P["red2"]))
    v.disc_y(3.5, 5, 9, 3.6, ring)
    return v
@model("shell_lamp", "조개 램프", "바다·밝음+2")
def _():
    v = m(); v.cyl(3.5, 3.5, 1.5, 0, 0, WD); v.box(3, 3, 1, 3, 3, 9, WD); v.blob(3.5, 3.5, 11, 3.0, 3.0, 1.9, P["cream"], P["shell2"], 4)
    return v
@model("skylight", "채광창", "밝음+2")
def _():
    v = m(); v.box(0, 6, 0, 7, 7, 0, WD); v.box(0, 7, 1, 0, 7, 12, WD); v.box(7, 7, 1, 7, 7, 12, WD); v.box(0, 7, 12, 7, 7, 12, WD)
    v.box(1, 7, 1, 6, 7, 11, P["glass"]); v.box(1, 7, 6, 6, 7, 6, WD); v.box(3, 7, 1, 3, 7, 11, WD)
    return v
@model("fireplace", "벽난로", "숲속·아늑+2")
def _():
    v = m(); v.box(0, 3, 0, 7, 7, 9, P["brick"])
    for x in range(0, 8):
        for z in range(0, 10, 3): v.put(x, 7, z, P["brick2"])
    for x in range(2, 6):
        for z in range(0, 5): v.pop((x, 7, z), None); v.pop((x, 6, z), None)
    v.blob(3.5, 6, 1.5, 1.6, 0.8, 1.6, P["fire"], P["fire2"], 2); v.box(0, 3, 10, 7, 7, 10, WD)
    return v
@model("candle_shelf", "캔들 선반", "아늑+2")
def _():
    v = m(); v.box(0, 4, 0, 7, 7, 0, WD); v.box(0, 4, 1, 0, 7, 5, WD); v.box(7, 4, 1, 7, 7, 5, WD); v.box(0, 4, 5, 7, 7, 5, WD)
    for (x, h) in ((2, 3), (4, 2), (5, 3)):
        for z in range(6, 6 + h): v.put(x, 6, z, P["candle"])
        v.put(x, 6, 6 + h, P["fire2"])
    return v
# ---------------- 테마 장식 6
@model("log_deco", "통나무 벽장식", "숲속")
def _():
    v = m()
    for (y, z) in ((5, 0), (3, 0), (4, 2)):
        v.box(0, y, z, 7, y + 1, z + 1, P["log"]); v.box(7, y, z, 7, y + 1, z + 1, P["logring"])
    return v
@model("mushroom_stool", "버섯 스툴", "숲속")
def _():
    v = m(); v.cyl(3.5, 3.5, 1.8, 0, 3, P["mush"]); v.blob(3.5, 3.5, 4.6, 3.4, 3.4, 1.8, P["cap"])
    for (x, y) in ((2, 2), (5, 3), (3, 5), (4, 4)): v.put(x, y, 6, P["white"])
    return v
@model("lifebuoy_deco", "구명 튜브 장식", "바다")
def _():
    v = m(); v.box(3, 5, 0, 4, 5, 2, WD)
    def ring(d):
        return None
    for x in range(0, 8):
        for z in range(2, 11):
            d = math.hypot(x - 3.5, z - 6.5)
            if 2.2 <= d <= 3.8:
                ang = math.atan2(z - 6.5, x - 3.5)
                v.put(x, 6, z, P["red"] if int((ang + math.pi) / (math.pi / 2)) % 2 else P["white"])
    return v
@model("sailboat_model", "돛단배 모형", "바다")
def _():
    v = m(); v.box(1, 3, 0, 6, 4, 1, P["hull"]); v.put(0, 3, 1, P["hull"]); v.put(7, 4, 1, P["hull"])
    v.box(3, 3, 2, 3, 3, 10, WD)
    for z in range(3, 10):
        for x in range(4, 4 + (10 - z) // 2 + 1): v.put(x, 3, z, P["sail"])
    return v
@model("check_rug", "체크무늬 러그", "레트로")
def _():
    v = m()
    for x in range(8):
        for y in range(8): v.put(x, y, 0, P["rugA"] if (x // 2 + y // 2) % 2 else P["rugB"])
    return v
@model("retro_clock", "레트로 벽시계", "레트로")
def _():
    v = m(); v.box(2, 4, 0, 5, 6, 12, W_); v.disc_y(3.5, 7, 10, 1.6, lambda d: P["clock"] if d < 1.4 else W_)
    v.put(3, 7, 4, P["brass"]); v.put(3, 7, 5, P["brass"]); v.put(4, 7, 3, P["brass"])
    return v
# ---------------- 중립 4
@model("basic_chair", "기본 의자", "중립")
def _():
    v = m()
    for (x, y) in ((2, 2), (5, 2), (2, 5), (5, 5)): v.box(x, y, 0, x, y, 3, WD)
    v.box(2, 2, 4, 5, 5, 4, W_); v.box(2, 2, 5, 5, 2, 9, W_)
    return v
@model("white_rug", "화이트 러그", "중립")
def _():
    v = m()
    for x in range(8):
        for y in range(8):
            if ((x - 3.5) / 4) ** 2 + ((y - 3.5) / 3.4) ** 2 <= 1: v.put(x, y, 0, P["rugW"])
    return v
@model("simple_shelf", "심플 벽선반", "중립")
def _():
    v = m(); v.box(0, 5, 0, 7, 7, 0, W_); v.box(0, 5, 1, 0, 7, 7, W_); v.box(7, 5, 1, 7, 7, 7, W_); v.box(0, 5, 4, 7, 7, 4, W_); v.box(0, 5, 8, 7, 7, 8, W_)
    v.box(2, 6, 5, 3, 6, 6, P["white"]); v.blob(5, 6, 6, 1.0, 0.8, 1.4, P["leaf2"])
    return v
@model("menu_board", "메뉴 보드", "중립")
def _():
    v = m()
    for z in range(0, 10):
        y = 3 + z // 4
        v.box(1, y, z, 6, y, z, P["menu"])
    for z in (4, 6, 8): v.box(2, 3 + z // 4, z, 5, 3 + z // 4, z, P["chalk"])
    return v

GLOW = {"shell_lamp": (3.5, 3.5, 11, (255, 224, 122)), "neon_sign": (3.5, 6, 8, (255, 127, 176)), "fireplace": (3.5, 7, 2, (242, 140, 56)), "candle_shelf": (4, 6, 8, (255, 212, 94))}

def cafe_table():
    # 낮은 카페 테이블: 상판이 낮아야 뒤에 앉은 손님 얼굴이 가려지지 않음 (상판 z=6 → 4)
    v = m(); v.cyl(3.5, 3.5, 1.6, 0, 0, WD); v.box(3, 3, 1, 3, 3, 3, WD); v.cyl(3.5, 3.5, 3.6, 4, 4, W_)
    return v

if __name__ == "__main__":
    OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
    F = ImageFont.truetype("/usr/share/fonts/truetype/nanum/NanumGothic.ttf", 15)
    FB = ImageFont.truetype("/usr/share/fonts/truetype/nanum/NanumGothicBold.ttf", 18)
    sprites = []
    for fid, name, tags, f in MODELS:
        im = render(f(), GLOW.get(fid))
        bb = im.getbbox(); im = im.crop(bb) if bb else im
        im.save(os.path.join(OUT, f"furn_{fid}.png")); sprites.append((fid, name, tags, im))

    S = 3; cols = 6; cw, ch = 64 * S + 20, 100 * S + 44
    groups = ["소품"] * 12 + ["분위기"] * 8 + ["테마 장식"] * 6 + ["중립"] * 4
    sheet = Image.new("RGBA", (cw * cols + 20, ch * math.ceil(len(sprites) / cols) + 30), (250, 243, 232, 255)); sd = ImageDraw.Draw(sheet)
    for i, (fid, name, tags, im) in enumerate(sprites):
        cx, cy = (i % cols) * cw + 20, (i // cols) * ch + 20
        big = im.resize((im.width * S, im.height * S), Image.NEAREST)
        base_y = cy + 92 * S - big.height
        sd.rounded_rectangle([cx, cy, cx + cw - 20, cy + ch - 12], radius=12, fill=(244, 234, 218, 255))
        sheet.alpha_composite(big, (cx + (cw - 20 - big.width) // 2, max(cy + 4, base_y - 6)))
        sd.text((cx + (cw - 20) // 2, cy + ch - 48), name, font=FB, fill=(59, 42, 32), anchor="mt")
        sd.text((cx + (cw - 20) // 2, cy + ch - 26), tags, font=F, fill=(122, 109, 97), anchor="mt")
    sheet.save(os.path.join(OUT, "_furniture_sheet.png"))
    print("ok", len(sprites))
