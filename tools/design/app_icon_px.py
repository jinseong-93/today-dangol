"""앱 아이콘 (2026-11-06, 폰 빌드 준비) — 사장님 카피바라 + 커피잔, 64px 도트를 16배로.

출력 (Assets/Art/AppIcon/):
  app_icon_1024.png   iOS·스토어용 꽉 찬 사각형 (모서리는 OS가 깎음)
  app_icon_fg_432.png Android 적응형 아이콘 앞면 (가운데 66% 안전 영역 안에 캐릭터, 바깥 투명)
  app_icon_bg_432.png Android 적응형 아이콘 뒷면 (배경만)
도트 규칙은 게임과 같음: 빛은 왼쪽 위, 그림자는 바닥 색을 어둡게, 베이어 디더링.
실행: python3 tools/design/app_icon_px.py
"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/Art/AppIcon'
OWNER = ROOT / 'Assets/Resources/Sprites/Owner/owner_base.png'
N = 64
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

SAGE_LIGHT = (196, 208, 168)
SAGE = (168, 184, 140)
CREAM = (246, 232, 204)
CREAM_DARK = (226, 204, 168)
SHADOW = (120, 136, 100)


def background():
    im = Image.new('RGBA', (N, N))
    px = im.load()
    cx, cy, r = N / 2 - 0.5, N / 2 + 2, 25
    for y in range(N):
        for x in range(N):
            # 위는 밝은 세이지 → 아래 세이지 (디더링 띠)
            t = y / (N - 1)
            px[x, y] = SAGE_LIGHT + (255,) if t * 16 < BAYER[y % 4][x % 4] + 6 else SAGE + (255,)
            d = ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5
            if d <= r:   # 크림색 둥근 창 (왼쪽 위가 밝음)
                edge = (x - cx) * 0.6 + (y - cy) * 0.8
                px[x, y] = (CREAM_DARK if edge > r * 0.55 and BAYER[y % 4][x % 4] < 9 else CREAM) + (255,)
            elif d <= r + 1.2:
                px[x, y] = CREAM_DARK + (255,)
    return im


def cup(im, x0, y0):
    """작은 커피잔 (8×7) — 김 두 줄"""
    body, dark, coffee, steam = (236, 236, 228), (180, 170, 160), (110, 70, 45), (255, 255, 255)
    px = im.load()
    for y in range(4):
        for x in range(7):
            px[x0 + x, y0 + 2 + y] = (dark if x == 6 or y == 3 else body) + (255,)
    for x in range(1, 6):
        px[x0 + x, y0 + 2] = coffee + (255,)
    px[x0 + 7, y0 + 3] = dark + (255,); px[x0 + 7, y0 + 4] = dark + (255,)
    for x in range(-1, 9):
        px[x0 + x, y0 + 6] = dark + (255,)
    for i, sx in enumerate((x0 + 2, x0 + 4)):
        px[sx, y0 - 1 + (i % 2)] = steam + (200,); px[sx + 1, y0 - 2 + (i % 2)] = steam + (160,)


def character(size):
    """사장님을 가운데 아래쪽에, 발밑 그림자"""
    layer = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    owner = Image.open(OWNER).convert('RGBA')
    bb = owner.getbbox(); owner = owner.crop(bb)
    s = size / owner.height
    owner = owner.resize((max(1, round(owner.width * s)), size), Image.NEAREST)
    ox, oy = (N - owner.width) // 2 - 4, N - 10 - owner.height
    sh = layer.load()
    for x in range(owner.width - 6):
        for dy in range(2):
            sh[ox + 3 + x, oy + owner.height - 1 + dy] = SHADOW + (150 if dy == 0 else 90,)
    layer.alpha_composite(owner, (ox, oy))
    cup(layer, ox + owner.width + 1, oy + owner.height - 9)
    return layer


def up(im, px):
    return im.resize((px, px), Image.NEAREST)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    full = background(); full.alpha_composite(character(40))
    up(full, 1024).save(OUT / 'app_icon_1024.png')
    bg = background(); up(bg, 432).save(OUT / 'app_icon_bg_432.png')
    # 적응형: 기기가 바깥을 잘라내므로 캐릭터를 작게(가운데 66%)
    fg = Image.new('RGBA', (N, N), (0, 0, 0, 0)); fg.alpha_composite(character(30), (0, -5))
    up(fg, 432).save(OUT / 'app_icon_fg_432.png')
    print('->', OUT)


if __name__ == '__main__':
    main()
