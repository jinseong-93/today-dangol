"""이펙트 미리보기 GIF (2026-11-06): 전체 지도 미리보기의 카페 위에 이펙트를 게임과 같은 배율로 겹쳐 재생.
코인+하트(서빙), 먼지(가구 놓기), 색종이(친해짐), 반짝임(그릇 팁) — 시작 시각을 엇갈려 한 번씩.
사용: python3 tools/design/full_map_preview.py && python3 tools/design/fx_preview.py <out.gif>
"""
import json, sys
from PIL import Image
K = 2                                                    # 전체 지도 미리보기는 2배
OUT = sys.argv[1] if len(sys.argv) > 1 else 'docs/design/drafts/이펙트_미리보기.gif'
base = Image.open('docs/design/drafts/전체지도_완성_미리보기.png').convert('RGBA').crop((472, 300, 1360, 1180))
meta = {m['id']: m for m in json.load(open('Assets/Resources/Data/fx.json'))['fx']}
strips = {k: Image.open(f'Assets/Resources/Sprites/Fx/fx_{k}.png').convert('RGBA') for k in meta}
# (id, 화면 x, 화면 y = 기준점, 시작 프레임) — 좌표는 잘라 낸 그림 기준(2배)
PLAYS = [('coin', 300, 456, 0), ('heart', 300, 400, 4), ('poof', 440, 650, 10), ('confetti', 600, 420, 18), ('sparkle', 160, 640, 26),
         ('coin', 590, 660, 30), ('heart', 590, 604, 34)]
N = 56
frames = []
for i in range(N):
    im = base.copy()
    for fid, x, y, t0 in PLAYS:
        m = meta[fid]; k = i - t0
        if not 0 <= k < m['frames']: continue
        fr = strips[fid].crop((k * m['w'], 0, (k + 1) * m['w'], m['h'])).resize((m['w'] * K, m['h'] * K), Image.NEAREST)
        im.alpha_composite(fr, (int(x - m['pivotX'] * K), int(y - (m['h'] - m['pivotY']) * K)))
    frames.append(im.convert('P', palette=Image.ADAPTIVE, colors=255))
frames[0].save(OUT, save_all=True, append_images=frames[1:], duration=1000 // 15, loop=0, disposal=2)
# 정지 컷 여러 장 (검토용)
strip = Image.new('RGBA', (base.width * 3 // 2, base.height // 2))
for j, fi in enumerate((2, 7, 13, 20, 28, 33)):
    fr = frames[fi].convert('RGBA').resize((base.width // 2, base.height // 2), Image.NEAREST)
print('->', OUT)
