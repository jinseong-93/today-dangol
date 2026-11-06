"""마을 그림 Gemini 요청서용 기준표 (2026-11-06, 방향 v4).
Gemini에 같이 첨부해 그림체가 흔들리지 않게: ① 우리 손님 8종(크기·외곽선·색 기준) ② 고정 팔레트(색 이름 + hex) ③ 빛·시점 메모.
배경은 연한 초록(#BEE2C4) — 손님 요청서와 같은 이유(흰 털과 구분).
사용: python3 tools/design/make_village_request.py  →  docs/design/gem_refs/village/ref_style_sheet.png
"""
import os
from PIL import Image, ImageDraw, ImageFont

R = 'Assets/Resources/'
OUT = 'docs/design/gem_refs/village'
os.makedirs(OUT, exist_ok=True)
BG = (190, 226, 196)
F = lambda s, b=True: ImageFont.truetype(R + ('Fonts/Galmuri11-Bold.ttf' if b else 'Fonts/Galmuri11.ttf'), s)
INK = (59, 42, 32)

GUESTS = ['cat_a', 'dog_b', 'rabbit_a', 'penguin_a', 'bear_a', 'owl_c', 'hedgehog_a', 'squirrel_b']
# 고정 팔레트 (tools/design/outdoor_px.py muted 묶음 + village_px 건물 색) — 요청서의 색 목록과 같음
PALETTE = [
    ('풀', ['#A9B279', '#B5BD84', '#C1C690', '#CCD09D']),
    ('흙길', ['#C2AE85', '#D3C29B', '#E1D2AF', '#ECE1C4']),
    ('잎', ['#36472F', '#4A6343', '#5B774E', '#728F5E', '#90A974', '#B5C592']),
    ('나무줄기', ['#5A4433', '#765A44', '#927459']),
    ('물', ['#5F8C99', '#77A2AE', '#93BBC2', '#C3DCDB']),
    ('지붕(빨강)', ['#6B3F35', '#93594B', '#A86C5A', '#C48C78']),
    ('지붕(청록)', ['#3A5E60', '#4C787A', '#639193', '#86B0AE']),
    ('벽(회벽)', ['#CDBB9C', '#E6D7B8', '#F4EBD6']),
    ('나무판', ['#6E4A31', '#91653F', '#B08455', '#CDA676']),
    ('꽃', ['#E3AFB2', '#E6CB8C', '#F2ECDF', '#D38F7D', '#B5A6CF', '#E2A983']),
    ('외곽선', ['#3B2A22']),
]


def hx(h): return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def main():
    W, H = 1600, 1420
    im = Image.new('RGB', (W, H), BG); d = ImageDraw.Draw(im)
    d.text((40, 30), '오늘의 단골 — 그림체 기준표 (이 크기·외곽선·색을 지켜 주세요)', font=F(40), fill=INK)
    # ① 손님 8종: 48px 원본을 6배 (한 칸 = 실제 1픽셀)
    k = 6; x = 40; y = 110
    d.text((40, y), '① 손님 (실제 크기 48×48 픽셀 → 여기선 6배). 건물·소품은 이 손님 크기에 맞춰서', font=F(26), fill=INK)
    y += 50
    for g in GUESTS:
        sp = Image.open(R + f'Sprites/Guests/{g}.png').convert('RGBA').resize((48 * k, 48 * k), Image.NEAREST)
        if x + sp.width > W - 40: x = 40; y += sp.height + 20
        im.paste(sp, (x, y), sp); x += sp.width + 20
    y += 48 * k + 40
    # ② 팔레트
    d.text((40, y), '② 색은 이 안에서만 (명암은 같은 줄의 왼쪽=어둡게, 오른쪽=밝게)', font=F(26), fill=INK)
    y += 50; col_w = (W - 80) // 2
    for i, (name, cols) in enumerate(PALETTE):
        cx = 40 + (i % 2) * col_w; cy = y + (i // 2) * 62
        d.text((cx, cy + 14), name, font=F(22), fill=INK)
        for j, c in enumerate(cols):
            bx = cx + 160 + j * 72
            d.rectangle([bx, cy, bx + 60, cy + 44], fill=hx(c), outline=INK)
            d.text((bx + 2, cy + 46), c[1:], font=F(12, False), fill=INK)
    y += ((len(PALETTE) + 1) // 2) * 62 + 30
    # ③ 규칙 메모
    notes = ['③ 시점: 위에서 비스듬히 본 3/4 탑다운 (지붕 윗면이 보이고 앞벽은 짧게). 마름모 아이소 아님.',
             '   빛: 왼쪽 위에서. 윗면·왼쪽 밝게, 오른쪽·아래 어둡게. 그림자는 오른쪽 아래로, 바닥 색을 어둡게.',
             '   외곽선: 검정 아님 — 같은 계열의 진한 색(갈색 계열 #3B2A22). 안티앨리어싱·흐림·그라데이션 없음.']
    for n in notes:
        d.text((40, y), n, font=F(22), fill=INK); y += 36
    im.save(f'{OUT}/ref_style_sheet.png'); print('ok', f'{OUT}/ref_style_sheet.png', im.size)


if __name__ == '__main__':
    main()
