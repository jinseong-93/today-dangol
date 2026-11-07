"""Gemini 가구 시트 요청용 안내 그림 (2026-11-07, 화풍 맞추기 3단계).

안내 그림 = 3×3 칸(칸마다 무엇을 그릴지 영어 이름) + 아래 '크기 기준' 띠(우리 고양이 손님 48px과 바닥 칸 1개).
배경은 단색 마젠타(#FF00FF) — 잘라 낼 때 배경을 지우기 쉬움(초록 식물·흰 러그·크림 가구와 안 겹침).
크기: 바닥 칸 하나(가로 48 월드 px) = 안내 그림 TILE px, 손님 키 48 = TILE px. 긴 테이블은 칸 두 개 폭.
사용: python3 tools/design/make_furniture_request.py  → docs/design/gem_refs/furniture/guide_batch1.png
"""
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = os.path.join(ROOT, 'docs/design/gem_refs/furniture')
os.makedirs(OUT, exist_ok=True)
MAGENTA = (255, 0, 255)
TILE = 150          # 바닥 칸 하나 폭 = 손님 키
CELL = 440

BATCHES = {
    1: ['round cafe table', 'long table for two\n(2 tiles wide)', 'wooden chair\nFRONT view',
        'wooden chair\nBACK view', 'wooden chair\nSIDE view (facing left)', 'small wooden stool',
        'monstera in a clay pot', 'wildflowers in\na wooden planter box', 'beanbag cushion'],
    # 1차 다시(2026-11-07): 각도가 섞인 것(긴 테이블 비스듬·의자 옆/뒤 대각)과 '전부 갈색' 문제만
    '1b': ['long table for two\nFRONT view, 2 tiles wide', 'wooden chair FRONT view\nmint seat cushion', 'wooden chair BACK view\n(straight from behind)',
           'wooden chair SIDE view\npure profile, facing left', 'round cafe table\ncream painted top', 'beanbag cushion\ncream / mint fabric'],
    # 2차 숲 (2026-11-07): 지금 있는 숲 가구를 새 그림체로. 7·8은 테이블 위 소품(작게), 9·10은 벽에 거는 것 → 3×3이라 9개
    2: ['wooden bookshelf\n(1 tile wide, tall)', 'fruit basket\non a small crate', 'stone fireplace\n(1 tile, cozy fire)',
        'decorative log pile\nwith moss', 'mushroom stool\n(red cap)', 'tiny potted cactus\n(SMALL, on a table)',
        'stack of books\n(SMALL, on a table)', 'wall shelf with plants\n(hangs on wall)', 'framed painting\nof green hills (wall)'],
    # 옛 손그림 가구 30개를 새 그림체로 (2026-11-07 둘러보기: 커튼·다트판·러그 등이 새 가구 옆에서 따로 놂). 칸 순서 = OLD_BATCHES 순서
    3: ['seaweed aquarium\n(glass tank)', 'shell-shaped cushion\n(seat, 1 tile)', 'conch shell\nmusic box',
        'shell lamp\n(floor lamp)', 'life buoy ring\ndecoration (standing)', 'sailboat model\non a stand (fancy)',
        'framed painting\nof the sea (wall)', 'round porthole\nwindow (wall)', 'small dish of shells\n(SMALL, table)'],
    4: ['magazine rack\nwith magazines', 'roses in a vase\n(floor vase)', 'gramophone\nwith a horn',
        'cookie display stand', 'retro neon sign\non a stand (fancy)', 'checkered rug\n(FLAT on the floor)',
        'retro standing clock\n(fancy)', 'record poster\n(wall)', 'brass wall lamp\n(wall)'],
    5: ['thick curtains\n(standing, 1 tile)', 'sound-proof\nfolding screen', 'dartboard\non a stand',
        'skylight window\nframe (low)', 'shelf with candles', 'white fluffy rug\n(FLAT on the floor)',
        'simple wooden shelf\nwith jars', 'small flower vase\n(SMALL, table)', 'candle in a holder\n(SMALL, table)'],
    6: ['cake on a stand\n(SMALL, table)', 'round wall clock\n(wall)', 'standing chalkboard\nmenu sign',
        'STANDING wooden cabinet\nwith candles on top\n(on the floor, not on wall)', 'STANDING wooden shelf\nwith glass jars\n(on the floor, not on wall)'],   # 4·5: 묶음 5에서 벽 선반으로 그려져 다시 (2026-11-08)
    # 새 가구 27개 (2026-11-07, new_furniture_v4.py) — 지금은 비슷한 가구 색만 돌린 임시 그림. 칸 순서 = NEW 순서
    7: ['cookie jar shaped like\nan acorn (SMALL, table)', 'hanging fern in a pot\n(hangs on wall)', 'herbarium bookshelf\nwith pressed plants',
        'bluebell flowers\nin a tin bucket', 'mossy log bench\n(seat, 1 tile)', 'little lantern\nshaped like a bunny',
        'big treehouse-style\nbookcase (fancy)', 'cluster of glowing\nmushroom lamps (fancy)', 'owl cuckoo clock\n(wall, fancy)'],
    8: ['tray of shell cookies\n(SMALL, table)', "captain's logbook\non a wooden stand", 'pink coral in a pot',
        'sea-glass vase\nwith flowers', 'stool shaped like\nan anchor (seat)', "ship's wheel\n(wall decoration)",
        'whale-shaped cushion\nsofa (seat, fancy)', 'little lighthouse\nfloor lamp (fancy)', 'jellyfish aquarium\n(fancy)'],
    # 8 다시(2026-11-07): 1회 결과에서 다른 묶음 것이 섞인 4개 (일지에 고사리 화분·닻 스툴에 이끼 벤치·고래에 지붕·등대에 버섯과 번짐)
    '8b': ["captain's logbook\non a wooden stand\n(no plants, no hook)", 'stool shaped like\nan anchor (seat)\n(metal + rope only)',
           'whale-shaped cushion\nsofa (seat)\n(nothing on its back)', 'little lighthouse\nfloor lamp\n(no mushrooms, no glow)'],
    9: ['crate of vinyl records', 'velvet armchair\n(seat, 1 tile)', 'donut display stand',
        'desk with a typewriter', 'floral-shade lamp', 'retro box TV\non legs',
        'jukebox (fancy)', 'pinball machine\n(fancy, 1 tile)', 'rotary dial phone\n(SMALL, table, fancy)'],
}
SIZE_NOTE = {
    1: 'table / chair / stool width = about 1 tile\nchair seat = guest knee, table top = guest chest\nmonstera = 1.3x guest tall, planter box = 1 tile wide\nbeanbag = 1 tile wide, 0.6x guest tall',
    3: 'everything fits in 1 tile width\naquarium & lamp = 1.2x guest tall\ncushion = 1 tile wide, 0.5x guest tall\ndish (9) = 1/3 tile, wall items (7, 8) = 2/3 tile',
    4: 'everything fits in 1 tile width\nclock & neon = 1.2x guest tall\nrug (6) = 1 tile wide, very flat\nwall items (8, 9) = 2/3 tile wide',
    5: 'everything fits in 1 tile width\ncurtain & screen = 1.1x guest tall\nrug (6) = 1 tile wide, very flat\ntable items (8, 9) = 1/3 tile, tiny',
    6: 'cake (1) = 1/3 tile, tiny\nclock (2) = 2/3 tile wide\nchalkboard (3) = 0.8x guest tall\ncabinet & shelf (4, 5) = 0.9x guest tall,\n  stand on the floor line',
    7: 'everything fits in 1 tile width\nbookcases & lamps = 1.3x guest tall\ntable-top items (1) = 1/3 tile, tiny\nwall items (2, 9) = 2/3 tile wide',
    8: 'everything fits in 1 tile width\nsofa = 1 tile wide, 0.7x guest tall\ntable-top items (1) = 1/3 tile, tiny\nwall item (6) = 2/3 tile wide',
    '8b': 'everything fits in 1 tile width\nstool seat = guest knee\nsofa = 1 tile wide, 0.7x guest tall\nlamp = 1.3x guest tall',
    9: 'everything fits in 1 tile width\njukebox & pinball = 1.3x guest tall\narmchair seat = guest knee\nphone (9) = 1/3 tile, tiny',
    2: 'everything fits in 1 tile width\nbookshelf & fireplace = 1.3x guest tall\ntable-top items (6, 7) = 1/3 tile, tiny\nwall items (8, 9) = 2/3 tile wide',
}


def font(size):
    for p in ('/System/Library/Fonts/Supplemental/Arial Bold.ttf', '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'):
        if os.path.exists(p): return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def guide(batch):
    names = BATCHES[batch]
    rows = (len(names) + 2) // 3
    pad, foot = 20, 300
    W = pad * 2 + CELL * 3; H = pad * 2 + CELL * rows + foot
    im = Image.new('RGB', (W, H), MAGENTA); d = ImageDraw.Draw(im)
    f, fs = font(26), font(22)
    for i, name in enumerate(names):
        cx, cy = pad + (i % 3) * CELL, pad + (i // 3) * CELL
        d.rectangle([cx + 4, cy + 4, cx + CELL - 4, cy + CELL - 4], outline=(255, 170, 255), width=3)
        d.multiline_text((cx + 16, cy + 12), f'{i + 1}. {name}', font=f, fill=(255, 255, 255), spacing=4)
        # 바닥선(물건이 서는 줄) — 칸 아래쪽
        d.line([cx + 30, cy + CELL - 60, cx + CELL - 30, cy + CELL - 60], fill=(255, 200, 255), width=2)
    # 크기 기준 띠
    y0 = pad + CELL * rows + 20
    d.rectangle([pad, y0, W - pad, H - pad], fill=(250, 240, 250))
    d.text((pad + 16, y0 + 10), 'SIZE REFERENCE ONLY - do not draw this strip', font=f, fill=(120, 60, 120))
    base = H - pad - 40
    cat = Image.open(os.path.join(ROOT, 'Assets/Resources/Sprites/Guests/cat_a.png')).convert('RGBA').resize((TILE, TILE), Image.NEAREST)
    im.paste(cat, (pad + 40, base - TILE), cat)
    d.text((pad + 40, base + 4), 'guest (cat)', font=fs, fill=(80, 60, 80))
    tx = pad + 40 + TILE + 60
    d.rectangle([tx, base - TILE // 2, tx + TILE, base], outline=(120, 90, 70), width=3)
    d.text((tx, base + 4), '1 floor tile', font=fs, fill=(80, 60, 80))
    d.text((tx + TILE + 40, base - 150), SIZE_NOTE.get(batch, SIZE_NOTE[1]), font=fs, fill=(80, 60, 80), spacing=8)
    path = os.path.join(OUT, f'guide_batch{batch}.png'); im.save(path); return path


if __name__ == '__main__':
    print(guide(1)); print(guide('1b')); print(guide(2)); print(guide(7)); print(guide(8)); print(guide(9)); print(guide('8b')); [print(guide(n)) for n in (3, 4, 5, 6)]
