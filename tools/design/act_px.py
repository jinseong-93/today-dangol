"""머무는 손님 동작 아이콘 (2026-11-08, 사용자 "새 그림 없이 자세+아이콘"): 쉬는 손님 머리 위로 잠깐 떠오르는 작은 도트.

act_note(음악) · act_book(책) · act_zzz(쿠션·러그) · act_bubble(수조) · act_leaf(식물·꽃) · act_crumb(간식) → Sprites/Fx/act_*.png
크기 9×9, 같은 계열 진한 외곽선(검정 아님), 빛은 왼쪽 위. CafeRoomView.Stay가 3~4초마다 1.2초 동안 머리 위로 띄움.
사용: python3 tools/design/act_px.py
"""
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = os.path.join(ROOT, 'Assets/Resources/Sprites/Fx')

# 글자 = 색: . 투명, o 외곽선, a 밝은, b 가운데, c 어두운
ICONS = {
    'act_note': (['....ooo..', '....oaao.', '....obbo.', '....o.oo.', '....o....', '.ooo.....', 'oaabo....', 'obbco....', '.ooo.....'],
                 {'o': (70, 44, 36), 'a': (150, 104, 76), 'b': (110, 72, 52), 'c': (88, 58, 42)}),
    'act_book': (['.........', 'oooo.oooo', 'oaaaoaaao', 'oabbobbao', 'oaaaoaaao', 'oabbobbao', 'oaaaoaaao', 'ocooooocо'.replace('о', 'o'), '.oo...oo.'],
                 {'o': (112, 70, 48), 'a': (248, 238, 214), 'b': (196, 176, 150), 'c': (160, 104, 70)}),
    'act_zzz': (['....ooooo', '....oaaao', '.......o.', '......o..', 'oooo.oooo', 'oaao.....', '..o......', '.o.......', 'oooo.....'],
                {'o': (96, 110, 150), 'a': (150, 168, 210)}),
    'act_bubble': (['.....ooo.', '....oaabo', '....oabbo', '.....ooo.', '.oo......', 'oabo.....', 'obbo..oo.', '.oo..oabo', '......oo.'],
                   {'o': (70, 112, 140), 'a': (236, 248, 250), 'b': (168, 214, 228)}),
    'act_leaf': (['.......oo', '.....ooao', '....oaaco', '...oaacbo', '..oaacbo.', '.oacbbo..', '.ocbbo...', 'o.oo.....', 'o........'],
                 {'o': (54, 92, 54), 'a': (170, 214, 128), 'b': (98, 150, 80), 'c': (226, 240, 190)}),   # 검토: 초록 덩어리 → 밝은 잎맥·뾰족한 끝
    'act_crumb': (['..ooo....', '.oaabo...', 'oabcbbo..', 'obbbcbo..', '.obcbo...', '..ooo..o.', '......oao', '.o.....o.', 'oao......'],
                  {'o': (110, 70, 44), 'a': (236, 196, 136), 'b': (208, 156, 96), 'c': (120, 78, 48)}),
}


HALO = (252, 246, 232)   # 검토: 가구 위에서 묻힘 → 바깥 1px 크림 테 (그림 11×11)


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, (rows, pal) in ICONS.items():
        im = Image.new('RGBA', (11, 11), (0, 0, 0, 0))
        for y, row in enumerate(rows):
            for x, ch in enumerate(row[:9]):
                if ch in pal: im.putpixel((x + 1, y + 1), pal[ch] + (255,))
        p = im.load(); halo = []
        for y in range(11):
            for x in range(11):
                if p[x, y][3]: continue
                if any(0 <= x + dx < 11 and 0 <= y + dy < 11 and p[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))): halo.append((x, y))
        for x, y in halo: p[x, y] = HALO + (255,)
        im.save(os.path.join(OUT, name + '.png'))
    print('act icons', len(ICONS))


if __name__ == '__main__':
    main()
