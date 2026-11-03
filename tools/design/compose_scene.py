"""손님 도트 + 가구 복셀 스프라이트로 카페 한 장면 합성.
사용: python3 compose_scene.py <가구 모듈 폴더> <손님 png 폴더> <out.png>
"""
import sys, importlib.util
from PIL import Image, ImageDraw
spec = importlib.util.spec_from_file_location("fp", sys.argv[1] + "/furniture_px.py"); fp = importlib.util.module_from_spec(spec); spec.loader.exec_module(fp)
GDIR, OUTP = sys.argv[2], sys.argv[3]
C, N = fp.C, 5
hx, mix = fp.hx, fp.mix
TW = 8 * C
W, H = TW * N + 40, TW * N // 2 + 20 * C + 70
OX, OY = W // 2, 20 * C // 2 + 50
iso = lambda x, y: (OX + (x - y) * C // 2, OY + (x + y) * C // 4)

img = Image.new("RGBA", (W, H), hx("#FAF3E8") + (255,)); d = ImageDraw.Draw(img)
WALL = 15 * C
T, L, R = iso(0, 0), iso(0, N * 8), iso(N * 8, 0)
d.polygon([T, L, (L[0], L[1] - WALL), (T[0], T[1] - WALL)], fill=hx("#F6E3C6"))
d.polygon([T, R, (R[0], R[1] - WALL), (T[0], T[1] - WALL)], fill=hx("#EED3AC"))
d.polygon([T, L, (L[0], L[1] - 2 * C), (T[0], T[1] - 2 * C)], fill=hx("#D9B48A"))
d.polygon([T, R, (R[0], R[1] - 2 * C), (T[0], T[1] - 2 * C)], fill=hx("#CFA77C"))
wr = lambda t, up: (round(T[0] + (R[0] - T[0]) * t), round(T[1] + (R[1] - T[1]) * t - up))
d.polygon([wr(.55, WALL * .4), wr(.85, WALL * .4), wr(.85, WALL * .85), wr(.55, WALL * .85)], fill=hx("#CDEBF5"), outline=hx("#8A5A3B"))
d.line([wr(.7, WALL * .4), wr(.7, WALL * .85)], fill=hx("#8A5A3B"))
for ty in range(N):
    for tx in range(N):
        d.polygon([iso(tx * 8, ty * 8), iso(tx * 8 + 8, ty * 8), iso(tx * 8 + 8, ty * 8 + 8), iso(tx * 8, ty * 8 + 8)], fill=hx("#E9C9A0") if (tx + ty) % 2 else hx("#E2BE92"))
# 자리 범위 (테이블 (1,2) 주변)
z = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ImageDraw.Draw(z).polygon([iso(0, 8), iso(24, 8), iso(24, 32), iso(0, 32)], fill=(232, 167, 93, 60))
img = Image.alpha_composite(img, z)

models = {fid: f for fid, _, _, f in fp.MODELS}
def sprite(fid):
    v = fp.cafe_table() if fid == "table" else models[fid]()
    return fp.render(v, fp.GLOW.get(fid))
# 렌더 캔버스에서 바닥 칸 중심(3.5,3.5) 위치
SW = 8 * C + 24; SOX, SOY = SW // 2, 20 * C // 2 + 8
anchor = (SOX + 0, SOY + (7) * C // 4 + C // 4)

items = [  # (tx, ty, id) — 러그는 먼저
    (3, 2, "check_rug"),
    (0, 0, "monstera"), (1, 0, "bookshelf"), (3, 0, "gramophone"), (4, 0, "shell_lamp"), (0, 4, "curtain"),
    (1, 2, "table"), (1, 3, "beanbag"), (3, 2, "table"), (2, 4, "wildflower"), (4, 4, "mushroom_stool"),
]
guests = [(1, 3, "dog_a", -12), (4, 2, "penguin_a", -2), (2, 1, "rabbit_a", -2), (2, 3, "cat_a", -2)]
layers = []
for tx, ty, fid in items:
    sp = sprite(fid)
    cx, cy = iso(tx * 8 + 3.5, ty * 8 + 3.5)
    layers.append((tx + ty - (10 if fid.endswith("rug") else 0), 0, sp, (cx - anchor[0], cy - anchor[1])))
for tx, ty, gid, lift in guests:
    g = Image.open(f"{GDIR}/guest_{gid}_sit.png")
    cx, cy = iso(tx * 8 + 3.5, ty * 8 + 3.5)
    layers.append((tx + ty + 0.5, 1, g, (cx - g.width // 2, cy - g.height + 6 + lift)))
for _, _, sp, (x, y) in sorted(layers, key=lambda l: (l[0], l[1])):
    img.alpha_composite(sp, (int(x), int(y)))
bg = Image.new("RGBA", img.size, hx("#FAF3E8") + (255,))
from PIL import ImageChops
bb = ImageChops.difference(img.convert("RGB"), bg.convert("RGB")).getbbox()
img = img.crop((max(0, bb[0] - 8), max(0, bb[1] - 8), min(W, bb[2] + 8), min(H, bb[3] + 8)))
img.save(OUTP)
img.resize((img.width * 3, img.height * 3), Image.NEAREST).save(OUTP.replace(".png", "_x3.png"))
print(img.size)
