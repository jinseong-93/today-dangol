"""손님 뒷·옆모습 Gemini 요청서용 참고 시트 만들기 (2026-11-05).
종류별 3명씩 지금 앞모습(48px 원본, docs/design/drafts)을 8배로 키워 이름표와 함께 한 장에 → Gemini에 '이 캐릭터들의 뒷모습/옆모습'을 요청.
배경은 연한 초록 — 예전 크림 배경은 흰 털과 색이 가까워 변환 때 흰 몸이 지워졌음(fill_holes.py로 메움).
사용: python3 tools/design/make_gem_request.py   →  docs/design/gem_refs/request/ref_{종류}.png, ref_owner.png
"""
import json, os
from PIL import Image, ImageDraw, ImageFont

R = 'Assets/Resources/'
OUT = 'docs/design/gem_refs/request'
os.makedirs(OUT, exist_ok=True)
BG = (190, 226, 196)            # #BEE2C4 연한 초록 — 흰·크림·베이지 털과 확실히 다름
FONT = ImageFont.truetype('/usr/share/fonts/truetype/nanum/NanumSquareRoundB.ttf', 34)
T = {e['key']: e['value'] for e in json.load(open(R + 'Data/texts_ko.json'))['entries']}
GROUPS = ['cat', 'dog', 'rabbit', 'penguin', 'bear', 'owl', 'hedgehog', 'squirrel']
K = 8


def src(gid):
    for d in ('docs/design/drafts/guests', 'docs/design/drafts/guests_gem'):
        p = f'{d}/guest_{gid}_sit.png'
        if os.path.exists(p): return Image.open(p).convert('RGBA')
    raise FileNotFoundError(gid)


def sheet(items, path):
    cw, ch = 48 * K + 80, 48 * K + 110
    im = Image.new('RGBA', (cw * len(items), ch), BG + (255,))
    d = ImageDraw.Draw(im)
    for i, (sp, name) in enumerate(items):
        big = sp.resize((sp.width * K, sp.height * K), Image.NEAREST)
        im.alpha_composite(big, (i * cw + 40 + (48 * K - big.width) // 2, 30 + 48 * K - big.height))
        d.text((i * cw + cw // 2, 48 * K + 50), name, font=FONT, fill=(59, 42, 32), anchor='ma')
    im.convert('RGB').save(path)


for g in GROUPS:
    ids = [f'{g}_{c}' for c in 'abc']
    sheet([(src(i), T.get(f'guest.{i}', i)) for i in ids], os.path.join(OUT, f'ref_{g}.png'))
owner = Image.open('docs/design/drafts/owner/owner_base.png').convert('RGBA')
sheet([(owner, '사장님 카피바라')], os.path.join(OUT, 'ref_owner.png'))
print('ok', len(GROUPS) + 1)
