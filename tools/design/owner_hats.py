"""사장님 모자 (2026-11-08, 단골 축하 보상): 사장님 그림마다 모자를 씌운 그림을 만듦.

카페: Sprites/Owner/{owner_base,owner_front,owner_side,owner_back} → Sprites/Owner/Hats/{hat}/같은 이름
마을: Sprites/TownGuests/{owner,owner_side,owner_back}         → Sprites/TownGuests/Hats/{hat}/같은 이름
화면은 모자를 쓰고 있으면 Hats/{hat}/ 그림을, 없으면 원래 그림을 씀 (GameGui.DrawTownOwner, CafeRoomView.OwnerSprite).

머리 찾기: 위에서부터 불투명 점이 이어진 가로 길이가 머리 폭의 절반을 넘는 첫 줄 = 머리 윗면 (카페 그림의 털뭉치·귀는 좁아서 건너뜀).
모자는 그 줄 가운데에, 바닥이 머리 윗면보다 2줄 아래로 덮이게. 옆모습은 얼굴이 왼쪽이라 챙(바리스타 모자)이 왼쪽으로.
그림 규칙: 같은 계열 진한 외곽선, 빛은 왼쪽 위(윗줄·왼쪽 밝게).
사용: python3 tools/design/owner_hats.py
"""
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
SPR = os.path.join(ROOT, 'Assets/Resources/Sprites')
SETS = [('Owner', ['owner_base', 'owner_front', 'owner_side', 'owner_back']), ('TownGuests', ['owner', 'owner_side', 'owner_back'])]
HATS = ['beret', 'cap', 'straw', 'flower']


def head(im):
    """(머리 윗줄 y, 가운데 x, 머리 폭)."""
    a = im.split()[3]; W, H = im.size; p = a.load()
    runs = []
    for y in range(H):
        best = (0, 0, 0); x = 0
        while x < W:
            if p[x, y] > 100:
                s = x
                while x < W and p[x, y] > 100: x += 1
                if x - s > best[0]: best = (x - s, s, x)
            x += 1
        runs.append(best)
    width = max(r[0] for r in runs[: H // 2])
    for y, (n, s, e) in enumerate(runs):
        if n >= width * 0.5: return y, (s + e) / 2.0, width
    return 0, W / 2.0, width


def px(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height: img.putpixel((x, y), c + (255,))


def ellipse(img, cx, cy, rw, rh, fill, line, hi=None):
    pts = set()
    for y in range(int(cy - rh) - 1, int(cy + rh) + 2):
        for x in range(int(cx - rw) - 1, int(cx + rw) + 2):
            if ((x + 0.5 - cx) / rw) ** 2 + ((y + 0.5 - cy) / rh) ** 2 <= 1: pts.add((x, y))
    for x, y in pts:
        edge = any((x + dx, y + dy) not in pts for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        c = line if edge else (hi if hi and (y < cy - rh * 0.2 and x < cx) else fill)
        px(img, x, y, c)


def hat(name, w, side):
    """모자 그림 (투명 바탕) + 바닥 줄 y. w = 모자 폭."""
    W, H = w + 8, 12
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); cx = W / 2.0
    if name == 'beret':
        ellipse(im, cx + 0.5, 7, w * 0.5, 3, (196, 70, 62), (118, 40, 38), (226, 104, 92))   # 검토: 꼭지가 잡티처럼 보여 뺌
        return im, 9
    if name == 'cap':
        ellipse(im, cx, 7, w * 0.46, 3.2, (74, 98, 138), (40, 52, 80), (106, 132, 172))
        if side:   # 챙이 얼굴(왼쪽)으로
            for x in range(int(cx - w * 0.46) - 4, int(cx - w * 0.2)): px(im, x, 9, (40, 52, 80)); px(im, x, 8, (88, 112, 152))
        else:   # 검토: 앞모습 챙이 안 보여 파란 베레모 같음 → 모자보다 넓고 밝은 챙 2줄
            for x in range(int(cx - w * 0.5) - 1, int(cx + w * 0.5) + 2): px(im, x, 10, (40, 52, 80)); px(im, x, 9, (128, 154, 196))
            px(im, int(cx - w * 0.5) - 1, 9, (40, 52, 80)); px(im, int(cx + w * 0.5) + 1, 9, (40, 52, 80))
        return im, 10
    if name == 'straw':
        ellipse(im, cx, 9, w * 0.5 + 3, 1.8, (232, 198, 120), (150, 112, 60), (246, 222, 156))
        ellipse(im, cx, 6, w * 0.32, 3, (232, 198, 120), (150, 112, 60), (246, 222, 156))
        for x in range(int(cx - w * 0.32) + 1, int(cx + w * 0.32)): px(im, x, 7, (196, 70, 62))
        return im, 10
    if name == 'flower':   # 검토 3/10: 머리 위에 뜬 녹색 줄 → 2줄 띠(윗줄 밝게)로 머리에 걸치게, 꽃 3송이 2px 분홍·크림
        y = 8
        for x in range(int(cx - w * 0.5), int(cx + w * 0.5) + 1): px(im, x, y, (140, 186, 104)); px(im, x, y + 1, (74, 120, 62))
        px(im, int(cx - w * 0.5) - 1, y + 1, (54, 92, 50)); px(im, int(cx + w * 0.5) + 1, y + 1, (54, 92, 50))
        cols = [(240, 150, 170), (250, 240, 220), (240, 150, 170)]
        for i, c in enumerate(cols):
            fx = int(cx - w * 0.32 + i * (w * 0.64) / 2)
            for dx, dy in ((0, 0), (1, 0), (0, -1), (1, -1)): px(im, fx + dx, y - 1 + dy + 1, c)
        return im, 11
    raise ValueError(name)


def main():
    made = 0
    for folder, names in SETS:
        for n in names:
            base = Image.open(os.path.join(SPR, folder, n + '.png')).convert('RGBA')
            top, cx, width = head(base)
            for h in HATS:
                w = max(8, int(round(width * 0.62)))
                hm, bottom = hat(h, w, side=n.endswith('side'))
                pad = max(0, bottom - (top + 2))                 # 모자가 그림 위로 넘치면 캔버스를 위로 늘림
                out = Image.new('RGBA', (base.width, base.height + pad), (0, 0, 0, 0))
                out.paste(base, (0, pad))
                ox = int(round(cx - hm.width / 2.0)); oy = top + 2 + pad - bottom
                out.alpha_composite(hm, (max(0, ox), max(0, oy)))
                d = os.path.join(SPR, folder, 'Hats', h); os.makedirs(d, exist_ok=True)
                out.save(os.path.join(d, n + '.png')); made += 1
    print('hats', made)


if __name__ == '__main__':
    main()
