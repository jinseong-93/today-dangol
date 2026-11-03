"""참고 이미지(Gemini 시안)를 48px 격자로 다시 찍고 우리 스타일(팔레트·같은 계열 외곽선)로 정리."""
import sys
from PIL import Image
src, out, target_h = sys.argv[1], sys.argv[2], int(sys.argv[3])
INK = (59, 42, 32)
mix = lambda a, b, t: tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))
im = Image.open(src).convert("RGB"); W, H = im.size; p = im.load()
bg = p[2, 2]
def is_bg(c):  # 배경 크림색과 바닥 그림자(베이지)를 배경으로 취급
    return sum(abs(a - b) for a, b in zip(c, bg)) < 40 or (c[0] > 200 and c[1] > 180 and c[2] > 150 and abs(c[0] - c[1]) < 40)
mask = Image.new("L", (W, H), 0); m = mask.load()
for y in range(H):
    for x in range(W):
        if not is_bg(p[x, y]): m[x, y] = 255
bb = mask.getbbox(); im = im.crop(bb); mask = mask.crop(bb)
w, h = im.size; tw = round(w * target_h / h)
small = im.resize((tw, target_h), Image.BOX); sm = mask.resize((tw, target_h), Image.BOX)
q = small.quantize(colors=12, method=Image.Quantize.MEDIANCUT).convert("RGB")
res = Image.new("RGBA", (tw, target_h), (0, 0, 0, 0)); r = res.load(); qp = q.load(); mp = sm.load()
for y in range(target_h):
    for x in range(tw):
        if mp[x, y] > 110: r[x, y] = qp[x, y] + (255,)
# 아주 어두운 외곽선 색 → 안쪽 이웃 색의 진한 같은 계열로 교체 (검정 외곽선 금지)
snap = res.copy().load()
for y in range(target_h):
    for x in range(tw):
        c = snap[x, y]
        if not c[3] or sum(c[:3]) > 210: continue
        edge = any(not (0 <= x + a < tw and 0 <= y + b < target_h) or not snap[x + a, y + b][3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        if not edge: continue
        inner = [snap[x + a, y + b][:3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= x + a < tw and 0 <= y + b < target_h and snap[x + a, y + b][3] and sum(snap[x + a, y + b][:3]) > 210]
        if inner: r[x, y] = mix(inner[0], INK, .55) + (255,)
res.save(out); res.resize((tw * 8, target_h * 8), Image.NEAREST).save(out.replace(".png", "_x8.png"))
print(tw, target_h)
