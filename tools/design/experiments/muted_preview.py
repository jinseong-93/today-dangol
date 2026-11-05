"""차분한 톤(A안) 전후 비교 미리보기 — 2026-11-05 사용자 참고 이미지(세로 아늑한 마을 광고)의 분위기.
게임 그림은 건드리지 않고, 지금 방 그림에서 방 부분만 잘라 바깥을 두 가지로 다시 감싸 비교한다.
왼쪽 = 지금(쨍한 풀·곧은 돌길·연못), 오른쪽 = 차분한 톤(세이지 풀·굽은 흙길·개울과 나무다리).
사용: python3 tools/design/experiments/muted_preview.py <out.png>
"""
import json, os, subprocess, sys, tempfile
from PIL import Image
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import outdoor_px as op

R = 'Assets/Resources/'
L = json.load(open(R + 'Data/sprite_layout.json'))
WALL_H, SIDE, CW, CD, PORCH = L['wallH'], 6, L['cellW'], L['cellD'], L['porch']
D, Wc = 10, 7
scene = Image.open(R + 'Sprites/Room/room_td_7x10.png').convert('RGBA')
rw, rh = Wc * CW + SIDE * 2, WALL_H + D * CD + PORCH + 6
room = scene.crop((op.MARGIN, op.TOPBAND, op.MARGIN + rw, op.TOPBAND + rh))
lay = {p['id']: p for p in L['furniture']}
def chair(fid):
    return Image.open(R + 'Sprites/Furniture/' + fid + '.png').convert('RGBA'), lay[fid]['x'], lay[fid]['y']
CH = {'l': chair('basic_chair_px'), 'r': chair('basic_chair_mx')}
mat_x = SIDE + (Wc // 2) * CW + CW // 2
outs = []
tmp = tempfile.mkdtemp()
for name, theme, winding in (('now', 'bright', False), ('muted', 'muted', True)):
    op.set_theme(theme)
    im, ox, oy, _, info = op.wrap(room, WALL_H, mat_x=mat_x, porch_bottom=WALL_H + D * CD + PORCH, seed=7, chairs=CH, winding=winding)
    for leaf, x0, y0, _by in sorted(info['trees'], key=lambda t: t[3]): im.alpha_composite(leaf, (x0, y0))   # 게임에선 따로 흔들리는 잎
    bg = os.path.join(tmp, name + '.png'); im.save(bg)
    out = os.path.join(tmp, name + '_full.png')
    subprocess.run([sys.executable, 'tools/design/topdown_preview.py', out, bg], check=True)
    outs.append(Image.open(out).convert('RGB'))
op.set_theme('bright')
w, h = outs[0].size
sheet = Image.new('RGB', (w * 2 + 24, h), (40, 36, 34))
sheet.paste(outs[0], (0, 0)); sheet.paste(outs[1], (w + 24, 0))
sheet = sheet.resize((sheet.width // 2, sheet.height // 2), Image.NEAREST)
sheet.save(sys.argv[1]); print('saved', sys.argv[1], sheet.size)
