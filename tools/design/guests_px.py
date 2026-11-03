"""프로토타입 손님 6명 48px 도트 초안.
확정 스타일: 48px · 같은 계열 얇은 외곽선 · 큰 머리 · 점 눈 · 명암 1단 · 따뜻한 팔레트.
좌표는 32 격자 기준으로 설계하고 1.5배(48)로 찍는다.
사용: python3 guests_px.py <출력 폴더>
"""
import os, sys
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
RES = 48; K = RES / 32
INK = (59, 42, 32)
def hx(h): return tuple(int(h[i:i+2], 16) for i in (1, 3, 5))
def mix(a, b, t): return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))

E_, INKC, FUR, PATCH, LIGHT, EAR, INNER, ACC, ACC2, WHITE, CHEEK, PINK, BEAK = range(13)
SHADEABLE = {FUR, PATCH, EAR, ACC, BEAK}

class Canvas:
    def __init__(s, dy=0):
        s.im = Image.new("P", (RES, RES), 0); s.d = ImageDraw.Draw(s.im); s.dy = dy
    def X(s, v): return round(v * K)
    def Y(s, v): return round((v + s.dy) * K)
    def ell(s, cx, cy, rx, ry, c):
        s.d.ellipse([round((cx - rx) * K), round((cy + s.dy - ry) * K), round((cx + rx) * K) - 1, round((cy + s.dy + ry) * K) - 1], fill=c)
    def poly(s, pts, c): s.d.polygon([(p[0] * K, (p[1] + s.dy) * K) for p in pts], fill=c)
    def rect(s, x0, y0, x1, y1, c): s.d.rectangle([s.X(x0), s.Y(y0), s.X(x1) - 1, s.Y(y1) - 1], fill=c)
    def px(s, x, y, c, w=1, h=1):
        for i in range(w):
            for j in range(h):
                X, Y = s.X(x) + i, s.Y(y) + j
                if 0 <= X < RES and 0 <= Y < RES: s.im.putpixel((X, Y), c)
    def line(s, pts, c, w=1.4): s.d.line([(p[0] * K, (p[1] + s.dy) * K) for p in pts], fill=c, width=max(1, round(w * K)))

# ---------------------------------------------------------------- 공통 몸 (앉은 자세)
def body(cv, kind):
    if kind == "penguin":
        cv.ell(9.4, 23.6, 1.7, 3.8, FUR); cv.ell(22.6, 23.6, 1.7, 3.8, FUR)      # 날개
        cv.ell(16, 24.3, 6.8, 5.3, FUR); cv.ell(16, 25.3, 4.6, 4.2, LIGHT)
        for x in (12.7, 14.0, 18.0, 19.3): cv.px(x, 29.2, BEAK, 2, 1)           # 발
        return
    cv.ell(11, 27, 3.2, 2.6, FUR); cv.ell(21, 27, 3.2, 2.6, FUR)
    cv.ell(16, 24.5, 6.6, 5.0, FUR); cv.ell(16, 25.6, 3.4, 3.0, LIGHT)
    for x in (13, 14, 15, 17, 18, 19): cv.px(x, 29, LIGHT, 2 if x in (13, 17) else 1, 1)

def head(cv): cv.ell(16, 12.4, 8.6, 7.4, FUR)

def eyes(cv, big=False):
    for x in (11, 19.2):
        cv.rect(x, 10.6, x + 2, 13.0, INKC)
        cv.px(x + 1.2, 10.6, WHITE)

def cheeks(cv):
    cv.rect(8.6, 14.0, 10.6, 14.8, CHEEK); cv.rect(21.4, 14.0, 23.4, 14.8, CHEEK)

# ---------------------------------------------------------------- 종별
def dog(cv, ear_tip=False):
    for x, y in [(23, 27), (24, 27), (25, 27), (25, 26), (26, 26), (26, 25), (26, 24), (25, 24)]: cv.px(x, y, FUR, 2, 2)
    body(cv, "dog"); head(cv)
    cv.ell(8.2, 13.2, 2.0, 5.0, EAR); cv.ell(23.8, 13.2, 2.0, 5.0, EAR)
    if ear_tip:
        for X in range(RES):
            for Y in range(cv.Y(15.4), RES):
                if cv.im.getpixel((X, Y)) == EAR: cv.im.putpixel((X, Y), PATCH)
    cv.ell(16, 15.6, 4.0, 2.7, LIGHT)
    eyes(cv); cheeks(cv)
    cv.rect(15, 13.8, 17, 14.8, INKC)
    cv.rect(14, 16.0, 18, 16.7, INKC); cv.rect(15, 16.7, 17, 17.6, PINK)

def cat(cv):
    cv.line([(21, 28.4), (25, 28.4), (27, 26.6), (27.4, 23.4), (26.2, 21.2)], FUR, 1.6)
    cv.px(25.6, 20.6, PATCH, 2, 2)
    for m in (1, -1):
        f = (lambda x: x) if m == 1 else (lambda x: 32 - x)
        cv.poly([(f(7.6), 10.0), (f(8.8), 2.8), (f(14.0), 6.2)], FUR)
        cv.poly([(f(9.2), 8.2), (f(9.6), 4.8), (f(12.2), 6.6)], INNER)
    body(cv, "cat"); head(cv)
    cv.ell(16, 15.7, 2.8, 1.8, LIGHT)
    eyes(cv); cheeks(cv)
    cv.rect(15.2, 14.2, 16.8, 15.0, PINK)
    cv.px(14.2, 16.0, INKC); cv.px(15.0, 16.6, INKC); cv.px(16.0, 16.6, INKC); cv.px(16.8, 16.0, INKC)

def rabbit(cv):
    cv.ell(22.4, 27.6, 1.7, 1.6, LIGHT)
    cv.ell(12.2, 3.6, 2.0, 4.8, FUR); cv.ell(19.8, 3.6, 2.0, 4.8, FUR)
    cv.ell(12.2, 4.0, 0.9, 3.4, INNER); cv.ell(19.8, 4.0, 0.9, 3.4, INNER)
    body(cv, "rabbit"); head(cv)
    cv.ell(16, 15.8, 2.8, 1.9, LIGHT)
    eyes(cv); cheeks(cv)
    cv.rect(15.2, 14.4, 16.8, 15.2, PINK)
    cv.px(15.6, 15.9, INKC); cv.px(14.6, 16.5, INKC); cv.px(16.6, 16.5, INKC)

def penguin(cv):
    body(cv, "penguin")
    cv.ell(16, 12.4, 8.6, 7.4, FUR)
    cv.ell(13.0, 13.4, 3.6, 4.2, LIGHT); cv.ell(19.0, 13.4, 3.6, 4.2, LIGHT); cv.ell(16, 15.4, 4.6, 3.0, LIGHT)
    eyes(cv); cheeks(cv)
    cv.poly([(14.4, 14.4), (17.6, 14.4), (16.0, 16.4)], BEAK)

# ---------------------------------------------------------------- 개체 (팔레트 + 소품)
def bandana(cv):
    for y, x0, x1 in ((20, 11, 21), (21, 12, 20), (22, 14, 18), (23, 15, 17)): cv.rect(x0, y, x1, y + 1, ACC)
    for x, y in ((13, 20.2), (18.4, 20.2), (15.8, 21.2)): cv.px(x, y, ACC2)
def sunglasses(cv):
    cv.rect(10.0, 6.2, 14.6, 9.0, ACC); cv.rect(17.4, 6.2, 22.0, 9.0, ACC); cv.rect(14.6, 6.6, 17.4, 7.4, ACC)
    cv.px(10.8, 6.8, ACC2); cv.px(11.6, 6.8, ACC2); cv.px(18.2, 6.8, ACC2); cv.px(19.0, 6.8, ACC2)
def bookmark(cv):
    cv.rect(19.6, 0.6, 20.8, 5.8, ACC); cv.px(19.6, 5.8, ACC); cv.px(20.4, 5.8, ACC)
def collar(cv):
    cv.rect(10.6, 19.4, 21.4, 20.4, ACC); cv.rect(15.2, 20.4, 16.8, 21.8, ACC2)
def tabby(cv):
    for x0, y0, x1, y1 in ((13.2, 5.6, 14.2, 7.0), (15.5, 5.2, 16.5, 7.0), (17.8, 5.6, 18.8, 7.0), (9.6, 23.0, 11.0, 24.0), (21.0, 23.0, 22.4, 24.0)):
        cv.rect(x0, y0, x1, y1, PATCH)
def pearls(cv):
    cv.rect(10.6, 19.4, 21.4, 20.2, ACC2)
    for x in (11.2, 12.8, 14.4, 16.0, 17.6, 19.2, 20.6): cv.px(x, 20.2, ACC)
    for x in (12.0, 15.2, 18.4): cv.px(x, 20.9, ACC)
    cv.rect(21.6, 5.0, 23.0, 6.4, ACC2); cv.rect(23.0, 4.4, 24.4, 5.4, ACC2); cv.rect(23.0, 6.0, 24.4, 7.0, ACC2)   # 귀 리본
def float_ring(cv):
    cv.ell(16, 25.6, 8.6, 2.4, ACC)
    for x in (9.4, 15.4, 21.4): cv.rect(x, 24.0, x + 1.4, 27.2, ACC2)

GUESTS = [
    ("dog_a", "강아지 보리", dog, [bandana], {}, dict(FUR="#D9A35B", PATCH="#C48A45", LIGHT="#F3D2A0", EAR="#9C6A35", ACC="#D9544D", ACC2="#FFF6E9")),
    ("dog_b", "강아지 해랑", lambda cv: dog(cv, ear_tip=True), [sunglasses], {}, dict(FUR="#EAD6B4", PATCH="#8EC5E6", LIGHT="#FBF0DD", EAR="#D3B98F", ACC="#2E2B33", ACC2="#9AD0F0")),
    ("rabbit_a", "토끼 책벌레", rabbit, [bookmark], {"dy": 1}, dict(FUR="#F5F2EC", LIGHT="#FFFDF8", INNER="#F3B5BF", ACC="#C8463E")),
    ("cat_a", "고양이 모카", cat, [tabby, collar], {}, dict(FUR="#B88A5C", PATCH="#8C6239", LIGHT="#EBD3B2", INNER="#E9A6A0", ACC="#5E9E5A", ACC2="#E8C04A")),
    ("cat_b", "고양이 로즈", cat, [pearls], {}, dict(FUR="#F2E3C6", PATCH="#E2CBA2", LIGHT="#FFF6E6", INNER="#F0AEB4", ACC="#FFFFFF", ACC2="#D9728B")),
    ("penguin_a", "펭귄 뿌우", penguin, [float_ring], {}, dict(FUR="#34394A", PATCH="#4A5068", LIGHT="#FFFFFF", ACC="#F2C14E", ACC2="#E05A4F", BEAK="#F29B38")),
]
BASE = dict(INKC="#3B2A20", WHITE="#FFFFFF", CHEEK="#F2A08F", PINK="#E8737A", INNER="#E7A49A", EAR="#9C6A35", PATCH="#C48A45", ACC="#D9544D", ACC2="#FFF6E9", BEAK="#F29B38", LIGHT="#F3D2A0")
CODE = dict(INKC=INKC, FUR=FUR, PATCH=PATCH, LIGHT=LIGHT, EAR=EAR, INNER=INNER, ACC=ACC, ACC2=ACC2, WHITE=WHITE, CHEEK=CHEEK, PINK=PINK, BEAK=BEAK)

def render(gid, draw, accs, opt, colors):
    cv = Canvas(dy=opt.get("dy", 0))
    draw(cv)
    for a in accs: a(cv)
    # 머리 쪽 소품(선글라스·책갈피·리본)은 머리 위에 그려야 하므로 순서상 마지막
    pal = {CODE[k]: hx(v) for k, v in {**BASE, **colors}.items()}
    src = cv.im.load()
    out = Image.new("RGBA", (RES, RES), (0, 0, 0, 0)); op = out.load()
    g = lambda x, y: src[x, y] if 0 <= x < RES and 0 <= y < RES else 0
    for y in range(RES):
        for x in range(RES):
            c = src[x, y]
            if not c: continue
            col = pal[c]
            if c in SHADEABLE and (g(x + 1, y) == 0 or g(x, y + 1) == 0 or g(x + 1, y + 1) == 0):
                col = mix(col, INK, 0.22)
            op[x, y] = col + (255,)
    # 귀와 머리 사이 경계 (강아지)
    for y in range(RES):
        for x in range(RES):
            if src[x, y] in (EAR, PATCH) and any(g(x + d, y) == FUR for d in (-1, 1)) and draw in (dog,) or (src[x, y] in (EAR, PATCH) and any(g(x + d, y) == FUR for d in (-1, 1)) and gid.startswith("dog")):
                op[x, y] = mix(pal[src[x, y]], INK, 0.5) + (255,)
    # 같은 계열 얇은 외곽선
    snap = out.copy().load()
    for y in range(RES):
        for x in range(RES):
            if snap[x, y][3]: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + dx, y + dy
                if 0 <= X < RES and 0 <= Y < RES and snap[X, Y][3]:
                    op[x, y] = mix(snap[X, Y][:3], INK, 0.55) + (255,); break
    return out

sprites = []
for gid, name, draw, accs, opt, colors in GUESTS:
    sp = render(gid, draw, accs, opt, colors)
    sp.save(os.path.join(OUT, f"guest_{gid}_sit.png"))
    sprites.append((name, sp))

# 미리보기 시트 (6배)
F = ImageFont.truetype("/usr/share/fonts/truetype/nanum/NanumGothic.ttf", 22)
S = 6; cellw, cellh = RES * S + 40, RES * S + 70
sheet = Image.new("RGBA", (cellw * 3, cellh * 2), (250, 243, 232, 255)); sd = ImageDraw.Draw(sheet)
for i, (name, sp) in enumerate(sprites):
    cx, cy = (i % 3) * cellw + 20, (i // 3) * cellh + 16
    sd.ellipse([cx + 8 * S, cy + 44 * S, cx + 40 * S, cy + 48 * S], fill=(220, 200, 175, 255))
    sheet.alpha_composite(sp.resize((RES * S, RES * S), Image.NEAREST), (cx, cy))
    sd.text((cx + RES * S // 2, cy + RES * S + 14), name, font=F, fill=(59, 42, 32), anchor="mt")
sheet.save(os.path.join(OUT, "_guests_sheet.png"))
print("ok", len(sprites))
