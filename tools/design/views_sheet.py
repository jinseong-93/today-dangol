"""손님 앞·뒤·옆·옆(뒤집음) 비교 시트. 사용: python3 tools/design/views_sheet.py <종류> [out.png]"""
import sys
from PIL import Image
G = 'Assets/Resources/Sprites/Guests/'
kind = sys.argv[1]
out_path = sys.argv[2] if len(sys.argv) > 2 else f'docs/design/drafts/손님_뒷옆모습_{kind}.png'
ids = [f'{kind}_{c}' for c in 'abc']
out = Image.new('RGBA', (52 * 4, 52 * 3), (196, 200, 150, 255))
for r, g in enumerate(ids):
    for c, suf in enumerate(('', '_back', '_side')):
        out.alpha_composite(Image.open(G + g + suf + '.png').convert('RGBA'), (c * 52 + 2, r * 52 + 2))
    out.alpha_composite(Image.open(G + g + '_side.png').convert('RGBA').transpose(Image.FLIP_LEFT_RIGHT), (3 * 52 + 2, r * 52 + 2))
out.resize((out.width * 5, out.height * 5), Image.NEAREST).save(out_path)
print(out_path)
