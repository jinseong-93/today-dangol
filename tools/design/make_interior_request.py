"""Gemini 실내 배경 요청용 첨부 그림 만들기 (2026-11-07, 화풍 맞추기 2단계).

만드는 것 (docs/design/gem_refs/interior/):
- ref_cafe_exterior.png : 마을 그림(동물 뺀 완성본 원본)에서 카페 건물만 잘라 크게 — "이 건물의 안"이라는 걸 보여 줌
- ref_village_detail.png : 마을의 파라솔 탁자·의자·화분 부분 — 가구·소품을 이렇게 그린다는 화풍 기준
- guide_layout.png      : 방 구조 안내 (1:1). 우리 게임 카페 방 7칸 × 10칸 비율 그대로:
                          뒷벽 112 · 바닥 10줄 × 24 · 앞 데크 24 (월드 px, export_topdown과 같은 숫자), 칸 하나 = 가로 48 × 깊이 24
사용: python3 tools/design/make_interior_request.py
"""
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = os.path.join(ROOT, 'docs/design/gem_refs/interior')
SRC = os.path.join(ROOT, 'docs/design/gem_refs/village/results/village_full_noanimals.webp')
os.makedirs(OUT, exist_ok=True)

# 우리 방 숫자 (tools/design/export_topdown.py)
COLS, ROWS, CW, CD, WALL_H, SIDE, PORCH = 7, 10, 48, 24, 112, 6, 24


def font(size):
    for p in ('/System/Library/Fonts/Supplemental/Arial Bold.ttf', '/System/Library/Fonts/Helvetica.ttc',
              '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'):
        if os.path.exists(p): return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def crops():
    im = Image.open(SRC).convert('RGB')
    k = im.width / 540                       # 원본 → 월드(540) 배율
    def cut(x0, y0, x1, y1, name, scale=1.0):
        c = im.crop((int(x0 * k), int(y0 * k), int(x1 * k), int(y1 * k)))
        if scale != 1.0: c = c.resize((int(c.width * scale), int(c.height * scale)), Image.LANCZOS)
        c.save(os.path.join(OUT, name)); return c
    cut(165, 95, 425, 335, 'ref_cafe_exterior.png')          # 카페 본관 (차양·큰 창·간판·덩굴·지붕)
    cut(130, 330, 440, 470, 'ref_village_detail.png')        # 파라솔 탁자·의자·화분·돌길


def guide():
    S = 1024
    iw, ih = COLS * CW + SIDE * 2, WALL_H + ROWS * CD + PORCH
    k = min((S - 80) / iw, (S - 80) / ih)
    ox, oy = (S - iw * k) / 2, (S - ih * k) / 2
    im = Image.new('RGB', (S, S), (255, 255, 255)); d = ImageDraw.Draw(im)
    X = lambda v: ox + v * k; Y = lambda v: oy + v * k
    # 옆벽(얇게)
    d.rectangle([X(0), Y(0), X(SIDE), Y(WALL_H + ROWS * CD)], fill=(150, 120, 95))
    d.rectangle([X(iw - SIDE), Y(0), X(iw), Y(WALL_H + ROWS * CD)], fill=(150, 120, 95))
    # 뒷벽
    d.rectangle([X(SIDE), Y(0), X(iw - SIDE), Y(WALL_H)], fill=(238, 222, 196), outline=(120, 95, 75), width=3)
    # 바닥 + 칸
    d.rectangle([X(SIDE), Y(WALL_H), X(iw - SIDE), Y(WALL_H + ROWS * CD)], fill=(226, 205, 170))
    for c in range(COLS + 1):
        d.line([X(SIDE + c * CW), Y(WALL_H), X(SIDE + c * CW), Y(WALL_H + ROWS * CD)], fill=(190, 165, 130), width=1)
    for r in range(ROWS + 1):
        d.line([X(SIDE), Y(WALL_H + r * CD), X(iw - SIDE), Y(WALL_H + r * CD)], fill=(190, 165, 130), width=1)
    # 앞 데크 + 입구
    d.rectangle([X(0), Y(WALL_H + ROWS * CD), X(iw), Y(ih)], fill=(196, 160, 118), outline=(120, 95, 75), width=3)
    mx = SIDE + (COLS // 2) * CW
    d.rectangle([X(mx + 8), Y(WALL_H + ROWS * CD + 6), X(mx + CW - 8), Y(ih - 4)], fill=(200, 90, 70))
    # 글자 (영어 짧게 — Gemini가 읽음)
    f1, f2 = font(30), font(22)
    def label(cx, cy, text, f, fill=(70, 50, 40)):
        w = d.textlength(text, font=f); d.text((cx - w / 2, cy), text, font=f, fill=fill)
    label(S / 2, Y(14), 'BACK WALL', f1)
    label(S / 2, Y(42), 'big window + flower box + ivy (like the building side)', f2)
    label(S / 2, Y(62), 'rainbow-striped short curtain over it (same colors as the awning)', f2)
    label(S / 2, Y(82), 'wood beams, cream plaster, menu board, mug shelf', f2)
    label(S / 2, Y(WALL_H + ROWS * CD / 2 - 14), 'EMPTY WOODEN FLOOR  (7 x 10 tiles)', f1)
    label(S / 2, Y(WALL_H + ROWS * CD / 2 + 22), 'no furniture, no characters - we place them in the game', f2)
    d.text((X(SIDE + 4), Y(WALL_H + ROWS * CD + 4)), 'FRONT EDGE', font=f2, fill=(255, 250, 240))
    d.text((X(mx + CW + 6), Y(WALL_H + ROWS * CD + 4)), '<- door mat', font=f2, fill=(255, 250, 240))
    d.text((8, 8), 'layout guide: proportions only, not the art style', font=f2, fill=(150, 150, 150))
    im.save(os.path.join(OUT, 'guide_layout.png'))


if __name__ == '__main__':
    crops(); guide()
    print('ok', OUT, sorted(os.listdir(OUT)))
