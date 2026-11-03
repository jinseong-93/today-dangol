"""Gemini 카피바라를 역할별 깨끗한 팔레트로 다시 칠하고, 꾸미기 변형(앞치마 색·모자)을 만든다."""
import json, os, sys
from PIL import Image, ImageDraw, ImageFont
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
INK = (59, 42, 32)
hx = lambda h: tuple(int(h[i:i+2], 16) for i in (1, 3, 5))
mix = lambda a, b, t: tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))
g = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "ref", "capy_grid.json")))["grid"]
H, W = len(g), len(g[0])
sym = "0123456789abcdefghijklmn"
ROLE = {}
for k, r in {"c": "FUR", "g": "FURS", "9": "OUT", "d": "OUT", "b": "OUT", "6": "OUT", "0": "OUT", "e": "APRON", "f": "APRONS", "3": "APRONS",
             "m": "APROND", "h": "SCARF", "2": "SCARFL", "5": "SCARFS", "n": "SCARFS", "7": "EAR", "j": "PAW", "a": "CHEEK"}.items():
    ROLE[sym.index(k)] = r
roles = [[ROLE.get(k) for k in row] for row in g]
# 주둥이: 왼쪽 위 큰 그림자 영역
for y in range(10, 26):
    for x in range(0, 16):
        if roles[y][x] == "FURS": roles[y][x] = "SNOUT"
        if roles[y][x] == "PAW": roles[y][x] = "NOSTRIL"

def paint(apron="#86AE73", hat=None, bean=True):
    P = dict(FUR=hx("#C8925F"), FURS=hx("#A5774C"), SNOUT=hx("#9C6E57"), APRON=hx(apron), APRONS=mix(hx(apron), INK, .2), APROND=mix(hx(apron), INK, .45),
             SCARF=hx("#D9544D"), SCARFL=hx("#E8705F"), SCARFS=hx("#A93A36"), EAR=hx("#8A5A3B"), PAW=hx("#8A6248"), NOSTRIL=hx("#6E4A36"), CHEEK=hx("#F2A08F"))
    PW, PH = 48, 58
    out = Image.new("RGBA", (PW, PH), (0, 0, 0, 0)); op = out.load()
    ox, oy = (PW - W) // 2, PH - H
    def solid(x, y): return 0 <= x < W and 0 <= y < H and roles[y][x] is not None
    for y in range(H):
        for x in range(W):
            r = roles[y][x]
            if r is None: continue
            if r == "OUT":
                edge = any(not solid(x + a, y + b) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if edge:
                    inner = [roles[y + b][x + a] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)) if solid(x + a, y + b) and roles[y + b][x + a] != "OUT"]
                    col = mix(P[inner[0]], INK, .55) if inner else mix(P["FURS"], INK, .5)
                else:
                    col = (74, 46, 34)          # 안쪽 어두운 선(눈·경계)은 잉크로 유지
                op[ox + x, oy + y] = col + (255,)
            else:
                op[ox + x, oy + y] = P[r] + (255,)
    d = ImageDraw.Draw(out)
    # 머리 꼭대기(귀 사이) 위치: 원본 격자 기준 x 17~24, y 4
    hxp, hyp = ox + 20, oy + 4
    if bean and hat is None:
        bean = ["..DDD.", ".DMLMD", "DMMLMD", "DMMLMD", ".DMLD.", "..DD.."]
        cols = {"D": hx("#3E2618"), "M": hx("#6B4328"), "L": hx("#A47A55")}
        for j, row in enumerate(bean):
            for i, ch in enumerate(row):
                if ch != ".": op[hxp - 3 + i, hyp - 6 + j] = cols[ch] + (255,)
    if hat == "beret":
        d.ellipse([hxp - 7, hyp - 5, hxp + 7, hyp + 0], fill=hx("#C8463E")); d.line([(hxp - 6, hyp), (hxp + 6, hyp)], fill=hx("#A93A36"))
        op[hxp, hyp - 6] = hx("#C8463E") + (255,)
    if hat == "cap":
        d.rectangle([hxp - 6, hyp - 5, hxp + 5, hyp - 1], fill=hx("#5E8F4F")); d.rectangle([hxp - 10, hyp - 1, hxp + 5, hyp], fill=hx("#4A7A3F"))
    # 모자 외곽선 (같은 계열)
    if hat:
        snap = out.copy().load()
        for y in range(PH):
            for x in range(PW):
                if snap[x, y][3]: continue
                for a, b in ((1, 0), (-1, 0), (0, -1)):
                    X, Y = x + a, y + b
                    if 0 <= X < PW and 0 <= Y < PH and snap[X, Y][3] and Y < hyp + 1:
                        op[x, y] = mix(snap[X, Y][:3], INK, .55) + (255,); break
    return out

V = [("owner_base", "기본 · 초록 앞치마 · 커피콩", dict(apron="#86AE73")),
     ("owner_beret", "베레모 · 크림 앞치마", dict(apron="#F0E2C4", hat="beret")),
     ("owner_cap", "바리스타 캡 · 남색 앞치마", dict(apron="#4F6E91", hat="cap"))]
F = ImageFont.truetype("/usr/share/fonts/truetype/nanum/NanumGothic.ttf", 20)
S = 6; cw = 48 * S + 40; sheet = Image.new("RGBA", (cw * 4, 58 * S + 80), (250, 243, 232, 255)); sd = ImageDraw.Draw(sheet)
sprites = []
for i, (fid, name, kw) in enumerate(V):
    sp = paint(**kw); sp.save(os.path.join(OUT, fid + ".png")); sprites.append(sp)
    x = i * cw + 20
    sd.ellipse([x + 6 * S, 16 + 54 * S, x + 42 * S, 16 + 58 * S], fill=(220, 200, 175, 255))
    sheet.alpha_composite(sp.resize((48 * S, 58 * S), Image.NEAREST), (x, 16))
    sd.text((x + 24 * S, 58 * S + 34), name, font=F, fill=(59, 42, 32), anchor="mt")
bori = Image.open("out_guests/guest_dog_a_sit.png")
pair = Image.new("RGBA", (100, 58), (0, 0, 0, 0)); pair.alpha_composite(sprites[0], (0, 0)); pair.alpha_composite(bori, (52, 10))
x = 3 * cw + 20; sheet.alpha_composite(pair.resize((300, 174), Image.NEAREST), (x, 16 + 58 * S - 174))
sd.text((x + 150, 58 * S + 34), "크기 비교 · 사장님과 보리", font=F, fill=(59, 42, 32), anchor="mt")
sheet.save(os.path.join(OUT, "_owner_sheet.png")); print("ok", W, H)
