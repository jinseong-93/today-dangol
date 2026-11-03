"""사장님(카피바라) 48×56 도트 + 꾸미기 예시. 스타일은 손님과 동일.
사용: python3 owner_px.py <출력 폴더> <보리 png>
"""
import os, sys
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
WID, HEI = 48, 56; K = 1.5
INK = (59, 42, 32)
def hx(h): return tuple(int(h[i:i+2], 16) for i in (1, 3, 5))
def mix(a, b, t): return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))

E_, INKC, FUR, SNOUT, EARIN, APRON, APRON2, WHITE, CHEEK, BRASS, BEAN, HAT, HAT2 = range(13)
SHADE = {FUR, SNOUT, APRON, BRASS, HAT}

def draw(hat=None):
    im = Image.new("P", (WID, HEI), 0); d = ImageDraw.Draw(im)
    def ell(cx, cy, rx, ry, c): d.ellipse([round((cx - rx) * K), round((cy - ry) * K), round((cx + rx) * K) - 1, round((cy + ry) * K) - 1], fill=c)
    def rect(x0, y0, x1, y1, c): d.rectangle([round(x0 * K), round(y0 * K), round(x1 * K) - 1, round(y1 * K) - 1], fill=c)
    def px(x, y, c, w=1, h=1):
        for i in range(w):
            for j in range(h):
                X, Y = round(x * K) + i, round(y * K) + j
                if 0 <= X < WID and 0 <= Y < HEI: im.putpixel((X, Y), c)
    # 다리·몸
    rect(10.6, 31.0, 13.8, 35.6, FUR); rect(18.2, 31.0, 21.4, 35.6, FUR)
    ell(16, 25.2, 8.6, 8.2, FUR)
    # 팔 (왼팔 내림, 오른팔은 커피포트)
    ell(8.0, 24.6, 1.9, 3.4, FUR); ell(24.0, 23.6, 1.9, 3.2, FUR)
    # 앞치마
    rect(10.8, 20.2, 21.2, 31.6, APRON); rect(12.6, 18.4, 19.4, 20.4, APRON)
    px(11.4, 31.6, APRON, 13, 1)
    d.line([(12.8 * K, 18.6 * K), (11.0 * K, 16.6 * K)], fill=APRON, width=1); d.line([(19.2 * K, 18.6 * K), (21.0 * K, 16.6 * K)], fill=APRON, width=1)
    rect(14.0, 25.6, 18.0, 28.8, APRON2)
    # 커피포트
    rect(24.6, 21.4, 28.6, 26.8, BRASS); rect(25.4, 20.4, 27.8, 21.4, BRASS); px(28.6, 21.6, BRASS, 2, 1); px(29.6, 20.8, BRASS, 1, 1)
    px(23.6, 22.4, BRASS, 1, 3)
    # 머리
    ell(8.0, 6.2, 1.6, 1.4, FUR); ell(24.0, 6.2, 1.6, 1.4, FUR)
    ell(8.0, 6.4, 0.8, 0.7, EARIN); ell(24.0, 6.4, 0.8, 0.7, EARIN)
    ell(16, 11.6, 10.6, 6.8, FUR)
    ell(16, 14.4, 6.0, 3.8, SNOUT)
    rect(13.6, 12.4, 18.4, 13.8, EARIN)                  # 코등
    # 눈 (반쯤 감은 느긋한 눈: 위 1줄은 털색 눈꺼풀)
    for x in (10.0, 20.0):
        rect(x, 9.6, x + 2.0, 11.4, INKC)
        rect(x, 9.6, x + 2.0, 10.3, FUR)
        px(x + 1.3, 10.4, WHITE)
    rect(7.6, 12.4, 9.6, 13.2, CHEEK); rect(22.4, 12.4, 24.4, 13.2, CHEEK)
    px(14.4, 13.0, INKC); px(17.0, 13.0, INKC)            # 콧구멍
    rect(14.6, 16.4, 17.4, 17.0, INKC)                     # 입
    # 머리 위 커피콩 (우리만의 포인트) / 또는 모자
    if hat is None:
        ell(16, 4.4, 1.8, 1.2, BEAN); px(16, 3.6, HAT2, 1, 2)   # 커피콩 가운데 홈
    elif hat == "beret":
        ell(15, 4.0, 6.6, 2.3, HAT); px(15, 1.0, HAT, 1, 1)
    elif hat == "cap":
        rect(9.6, 2.4, 22.4, 5.4, HAT); rect(8.0, 5.2, 24.6, 6.4, HAT2)
    return im

def paint(im, colors):
    pal = {INKC: INK, WHITE: (255, 255, 255), CHEEK: hx("#F2A08F"), FUR: hx("#B9834F"), SNOUT: hx("#A6744A"), EARIN: hx("#7A4E30"),
           BRASS: hx("#E3A44C"), BEAN: hx("#5A3A24"), HAT2: hx("#8C6B4A")}
    NAMES = dict(APRON=APRON, APRON2=APRON2, HAT=HAT, HAT2=HAT2)
    pal.update({NAMES[k]: hx(v) for k, v in colors.items()})
    src = im.load(); out = Image.new("RGBA", (WID, HEI), (0, 0, 0, 0)); op = out.load()
    g = lambda x, y: src[x, y] if 0 <= x < WID and 0 <= y < HEI else 0
    for y in range(HEI):
        for x in range(WID):
            c = src[x, y]
            if not c: continue
            col = pal[c]
            if c in SHADE and (g(x + 1, y) == 0 or g(x, y + 1) == 0 or g(x + 1, y + 1) == 0): col = mix(col, INK, .22)
            # 앞치마 가장자리는 한 단계 진하게 (털과 경계)
            if c == APRON and any(g(x + a, y + b) == FUR for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))): col = mix(pal[APRON], INK, .3)
            op[x, y] = col + (255,)
    snap = out.copy().load()
    for y in range(HEI):
        for x in range(WID):
            if snap[x, y][3]: continue
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + a, y + b
                if 0 <= X < WID and 0 <= Y < HEI and snap[X, Y][3]:
                    op[x, y] = mix(snap[X, Y][:3], INK, .55) + (255,); break
    return out

VARIANTS = [
    ("owner_base", "기본 · 초록 앞치마 · 커피콩", None, dict(APRON="#7FAE6E", APRON2="#6A9A5C", HAT2="#8C6B4A")),
    ("owner_beret", "베레모 · 크림 앞치마", "beret", dict(APRON="#F3E4C6", APRON2="#E2CDA6", HAT="#C8463E", HAT2="#A93A36")),
    ("owner_cap", "바리스타 캡 · 남색 앞치마", "cap", dict(APRON="#3F5A7A", APRON2="#35506E", HAT="#5E8F4F", HAT2="#4A7A3F")),
]
sprites = []
for fid, name, hat, colors in VARIANTS:
    sp = paint(draw(hat), colors); sp.save(os.path.join(OUT, f"{fid}.png")); sprites.append((name, sp))

# 시트: 꾸미기 3종 + 손님(보리)과 크기 비교
F = ImageFont.truetype("/usr/share/fonts/truetype/nanum/NanumGothic.ttf", 20)
S = 6; cw = WID * S + 40; H = HEI * S + 80
bori = Image.open(sys.argv[2])
sheet = Image.new("RGBA", (cw * 4, H), (250, 243, 232, 255)); sd = ImageDraw.Draw(sheet)
for i, (name, sp) in enumerate(sprites):
    x = i * cw + 20
    sd.ellipse([x + 8 * S, 16 + 52 * S, x + 40 * S, 16 + 56 * S], fill=(220, 200, 175, 255))
    sheet.alpha_composite(sp.resize((WID * S, HEI * S), Image.NEAREST), (x, 16))
    sd.text((x + WID * S // 2, HEI * S + 34), name, font=F, fill=(59, 42, 32), anchor="mt")
x = 3 * cw + 20
pair = Image.new("RGBA", (100, HEI), (0, 0, 0, 0)); pair.alpha_composite(sprites[0][1], (0, 0)); pair.alpha_composite(bori, (50, HEI - 48))
sheet.alpha_composite(pair.resize((100 * 3, HEI * 3), Image.NEAREST), (x, 16 + HEI * 3))
sd.text((x + 150, HEI * S + 34), "크기 비교 · 사장님과 보리", font=F, fill=(59, 42, 32), anchor="mt")
sheet.save(os.path.join(OUT, "_owner_sheet.png")); print("ok")
