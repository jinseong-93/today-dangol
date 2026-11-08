"""마을 크기 손님 Gemini 요청용 기준 그림 (2026-11-07, 사용자 "하나씩 진행하자" — 둘러보기 6번: 마을 손님이 48px를 줄인 그림이라 작고 흐림).

시트 하나 = 손님 3명 × 앞·옆(왼쪽을 봄)·뒤 3칸 (3×3). 칸마다 지금 게임 그림(48px)을 5배로 — Gemini가 '같은 캐릭터를 더 작고 단순하게' 다시 그리게.
배경은 진분홍(#FF00FF) — 가구와 같은 자르기 도구(gem_furniture_cut)를 씀. 아래 띠 = 크기 기준(마을 카페 문 높이와 손님 키).
순서: 처음 만나는 손님부터(unlockStage 0 → 1 → 2), 마지막 시트는 사장님.
사용: python3 tools/design/make_guest_request.py → docs/design/gem_refs/guests/guide_guests{1..9}.png
"""
import json
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = os.path.join(ROOT, 'docs/design/gem_refs/guests')
SPR = os.path.join(ROOT, 'Assets/Resources/Sprites')
MAGENTA = (255, 0, 255)
CELL, SCALE = 380, 5
SPECIES = {'dog': 'puppy', 'squirrel': 'squirrel', 'rabbit': 'bunny', 'owl': 'owl', 'cat': 'cat', 'bear': 'bear', 'penguin': 'penguin', 'hedgehog': 'hedgehog'}


def font(size):
    for p in ('/System/Library/Fonts/Supplemental/Arial Bold.ttf', '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'):
        if os.path.exists(p): return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def sheets():
    g = json.load(open(os.path.join(ROOT, 'Assets/Resources/Data/guests.json')))['guests']
    g = sorted(g, key=lambda x: (x['unlockStage'], [y['id'] for y in g].index(x['id'])))
    rows = [(x['id'], f"{SPECIES.get(x['species'], x['species'])} ({x['id']})",
             [os.path.join(SPR, 'Guests', x['id'] + s + '.png') for s in ('', '_side', '_back')]) for x in g]
    out = [rows[i:i + 3] for i in range(0, len(rows), 3)]
    out.append([('owner', 'capybara cafe owner', [os.path.join(SPR, 'Owner', 'owner_' + s + '.png') for s in ('front', 'side', 'back')])])
    return out


def guide(n, rows):
    pad, foot, label = 20, 230, 40
    W = pad * 2 + CELL * 3; H = pad * 2 + (CELL + label) * len(rows) + foot
    im = Image.new('RGB', (W, H), MAGENTA); d = ImageDraw.Draw(im); f, fs = font(24), font(20)
    for r, (gid, name, paths) in enumerate(rows):
        y0 = pad + r * (CELL + label)
        d.text((pad + 8, y0 + 6), f'{r + 1}. {name}', font=f, fill=(255, 255, 255))
        for c, (p, view) in enumerate(zip(paths, ('FRONT', 'SIDE (facing left)', 'BACK'))):
            x0 = pad + c * CELL; cy = y0 + label
            d.rectangle([x0 + 4, cy + 4, x0 + CELL - 4, cy + CELL - 4], outline=(255, 170, 255), width=3)
            d.text((x0 + 14, cy + 10), view, font=fs, fill=(255, 255, 255))
            if os.path.exists(p):
                sp = Image.open(p).convert('RGBA'); sp = sp.resize((sp.width * SCALE, sp.height * SCALE), Image.NEAREST)
                im.paste(sp, (x0 + (CELL - sp.width) // 2, cy + CELL - 30 - sp.height), sp)
    y0 = H - foot - pad + 20
    d.rectangle([pad, y0, W - pad, H - pad], fill=(250, 240, 250))
    d.text((pad + 16, y0 + 10), 'SIZE NOTE ONLY - do not draw this strip', font=f, fill=(120, 60, 120))
    d.text((pad + 16, y0 + 50), 'Redraw each character for the VILLAGE map: about 34 px tall,\n'
                                 'big head, short body, chunky pixels, warm dark outline (not black).\n'
                                 'Same colors, ears, and accessories as the reference. 3 views per row.',
           font=fs, fill=(80, 60, 80), spacing=8)
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, f'guide_guests{n}.png'); im.save(path); return path


def redo(name, ids):
    """다시 받기 시트 (2026-11-08: 고슴도치 둘 — 가시가 흩어진 점, 밤송이 옆모습은 꽃이 빠지고 다른 동물처럼 나옴)."""
    rows = [r for sh in sheets() for r in sh if r[0] in ids]
    rows.sort(key=lambda r: ids.index(r[0]))
    return guide(name, rows)


if __name__ == '__main__':
    for i, rows in enumerate(sheets(), 1): print(guide(i, rows), [r[0] for r in rows])
    print(redo('_hedgehogs', ['hedgehog_c', 'hedgehog_a']))
