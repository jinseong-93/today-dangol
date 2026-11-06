"""지도 확대·축소 + 회색 미리보기 + 누르면 사장님이 걸어감 미리보기 GIF (2026-11-06) — CafeRoomView와 같은 규칙.
폰 화면(9:16)에서 ① 카페(폭 맞춤) → ② 두 손가락으로 지도 전체 → ③ 마을 땅을 누르면 반짝임 + 사장님이 정원 길을 따라 걸어감
→ ④ 마을 쪽으로 확대. 마을은 3채 지음 + 나머지는 회색 미리보기(다음 것만 진하게).
사용: python3 tools/design/map_preview.py <out.gif>
"""
import json, math, sys
from PIL import Image, ImageDraw, ImageFont
FONT = ImageFont.truetype('/usr/share/fonts/truetype/nanum/NanumGothicBold.ttf', 10)

R = 'Assets/Resources/'
OUT = sys.argv[1]
L = json.load(open(R + 'Data/sprite_layout.json'))
KEY = 'room_td_7x18'
r = next(x for x in L['rooms'] if x['key'] == KEY)
bg = Image.open(R + f'Sprites/Room/{KEY}.png').convert('RGBA'); SW, SH = bg.size
atlas = Image.open(R + f"Sprites/Room/{r['treeAtlas']}.png").convert('RGBA')
pv = {p['id']: p for p in L['furniture']}
CW, CD, PORCH = L['cellW'], L['cellD'], L['porch']
order = json.load(open(R + 'Data/config.json'))['village']['projects']
BUILT = 3
spr = lambda path: Image.open(R + path + '.png').convert('RGBA')


def w2i(wx, wy): return r['pivotX'] + wx, SH - r['pivotY'] - wy


def put(im, sp, wx, wy, px, py, alpha=1.0, flip=False):
    if flip: sp = sp.transpose(Image.FLIP_LEFT_RIGHT); px = sp.width - px
    if alpha < 1: sp = sp.copy(); sp.putalpha(sp.split()[3].point(lambda v: int(v * alpha)))
    x, y = w2i(wx, wy); im.alpha_composite(sp, (int(round(x - px)), int(round(y - (sp.height - py)))))


# 바탕 장면: 방 그림 + 나무 잎 + 마을 (지은 것 + 회색 미리보기)
scene = bg.copy()
items = []
for i, (p, pos) in enumerate(zip(order, r['village'])):
    if i < BUILT: items.append((pos['y'], 'v_' + p['id'], pos, 1.0))
    else: items.append((pos['y'], 'v_' + p['id'] + '_ghost', pos, 0.95 if i == BUILT else 0.7))
T = {e['key']: e['value'] for e in json.load(open(R + 'Data/texts_ko.json'))['entries']}
NAMES = {k: T['facility.' + k] for k in ('workshop', 'staff_office', 'owner_house', 'farm_shed', 'roastery')}
LOCK = {'roastery': '소문 600'}
OPEN = {'workshop', 'staff_office', 'owner_house', 'farm_shed'}     # 원두 가게는 아직 잠김 (소문 1단계 전)
for fpos in r.get('facilities', []):
    o = fpos['id'] in OPEN
    items.append((fpos['y'], 'f_' + fpos['id'] + ('' if o else '_ghost'), fpos, 1.0 if o else 0.85))
for _, vid, pos, a in sorted(items, key=lambda t: -t[0]):
    q = pv[vid]; put(scene, spr('Sprites/Furniture/' + vid), pos['x'], pos['y'], q['x'], q['y'], a)
for p in r['trees']:
    piece = atlas.crop((p['x'], atlas.height - p['y'] - p['h'], p['x'] + p['w'], atlas.height - p['y']))
    put(scene, piece, p['wx'], p['wy'], 0, 0)

# 사장님 길: 카운터 옆(1, 18) → 앞 데크 발매트 → 정원·마을 길을 따라 아래로 → 누른 곳
cell = lambda x, y: ((x + 0.5) * CW, -(y + 0.5) * CD)
D = r['depth']; mat = cell(3, D)
walk = [(p['x'], p['y']) for p in r['walk']]
tap = (r['village'][BUILT]['x'] + 46, r['village'][BUILT]['y'] - 14)          # 다음 건물 자리 옆 골목
j = min(range(len(walk)), key=lambda i: abs(walk[i][1] - tap[1]))
path = [cell(1, D), mat] + [walk[i] for i in range(len(walk) - 1, j - 1, -1)] + [tap]
segs = [(path[i], path[i + 1], math.dist(path[i], path[i + 1])) for i in range(len(path) - 1)]
TOTAL = sum(s[2] for s in segs)
owner = {k: spr('Sprites/Owner/owner_' + k) for k in ('base', 'front', 'back', 'side')}


def owner_at(d):
    """(위치, 그림, 뒤집기, 폴짝)"""
    if d <= 0: return path[0], owner['base'], False, 0
    if d >= TOTAL: return path[-1], owner['base'], False, 0
    for a, b, m in segs:
        if d <= m:
            k = d / m if m else 1; pos = (a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k)
            dx, dy = b[0] - a[0], b[1] - a[1]
            side = abs(dx) > abs(dy) * 1.2
            im = owner['side'] if side else owner['back'] if dy > 0 else owner['front']
            return pos, im, side and dx > 0, math.sin(((d % 24) / 24) * math.pi) * 5
        d -= m


VW, VH = 360, 640                    # 폰 화면 (9:16)
fitk = VW / (r.get('viewW') or SW)    # 폭 맞춤 배율 = 가운데 띠(카페·정원·마을) 폭
def view(cx, cy, zoom):
    """장면 좌표 (cx, cy)를 가운데로, 폭 맞춤 × zoom 배율로 자른 화면."""
    k = fitk * zoom; w, h = VW / k, VH / k
    x0, y0 = cx - w / 2, cy - h / 2
    x0 = max(0, min(SW - w, x0)) if w <= SW else (SW - w) / 2
    y0 = max(0, min(SH - h, y0)) if h <= SH else (SH - h) / 2
    return x0, y0, w, h


def frame(t):
    # 타임라인: 0~1.2 카페 / 1.2~2.6 축소 / 2.6 누르기 / 2.6~ 걸어감 / 마지막 확대
    zmin = max(0.45, min(VW / (SW * fitk), 0.6))   # CafeRoomView.MinZoomFor: 지도 폭 전체
    top = (SW / 2, VH / fitk / 2)
    whole = (SW / 2, SH / 2)
    fl = {f['id']: f for f in r['facilities']}
    vill = (w2i(fl['owner_house']['x'], 0)[0] + 60, (w2i(0, fl['owner_house']['y'])[1] + w2i(0, fl['farm_shed']['y'])[1]) / 2)
    ease = lambda u: 0.5 - 0.5 * math.cos(math.pi * max(0, min(1, u)))
    walk_t0 = 2.8; speed = 130 * 1.6
    walk_d = max(0, (t - walk_t0)) * speed
    t_end_walk = walk_t0 + TOTAL / speed
    if t < 1.2: c, z = top, 1.0
    elif t < 2.6: u = ease((t - 1.2) / 1.4); c = (top[0], top[1] + (whole[1] - top[1]) * u); z = 1 + (zmin - 1) * u
    elif t < t_end_walk - 1.2: c, z = whole, zmin
    else:
        u = ease((t - (t_end_walk - 1.2)) / 1.4); c = (whole[0] + (vill[0] - whole[0]) * u, whole[1] + (vill[1] - whole[1]) * u); z = zmin + (1.3 - zmin) * u
    im = scene.copy()
    pos, sp, flip, hop = owner_at(walk_d)
    put(im, sp, pos[0], pos[1] + hop, sp.width / 2, 1, flip=flip)
    if 2.6 <= t < 3.2:                                                         # 누른 자리 반짝임
        a = 1 - (t - 2.6) / 0.6; g = spr('Sprites/Fx/glint'); s = 1 + (t - 2.6) * 6
        g = g.resize((max(1, int(g.width * s)), max(1, int(g.height * s))), Image.NEAREST)
        put(im, g, tap[0], tap[1], g.width / 2, g.height / 2, a)
    x0, y0, w, h = view(c[0], c[1], z)
    canvas = Image.new('RGBA', (int(math.ceil(w)), int(math.ceil(h))), (77, 97, 69, 255))
    canvas.alpha_composite(im.crop((int(max(0, x0)), int(max(0, y0)), int(min(SW, x0 + w)), int(min(SH, y0 + h)))),
                           (int(max(0, -x0)), int(max(0, -y0))))
    f = canvas.resize((VW, VH), Image.NEAREST).convert('RGB')
    d = ImageDraw.Draw(f); k = VW / w
    for fp in r['facilities']:                                            # 이름표 (GameGui.DrawFacilityLabels와 같은 모양)
        sx, sy = w2i(fp['x'], fp['y'] - 8); gx, gy = (sx - x0) * k, (sy - y0) * k
        if not (0 <= gx < VW and 0 <= gy < VH): continue
        o = fp['id'] in OPEN
        text = NAMES[fp['id']] if o else NAMES[fp['id']] + ' · ' + LOCK[fp['id']]
        tw = d.textlength(text, font=FONT)
        d.rounded_rectangle([gx - tw / 2 - 5, gy + 2, gx + tw / 2 + 5, gy + 17], radius=4, fill=(244, 222, 160) if o else (196, 194, 186), outline=(91, 64, 44))
        d.text((gx - tw / 2, gy + 3), text, font=FONT, fill=(59, 42, 32))
    return f, t_end_walk + 1.6


frames, end, t = [], 99, 0.0
while t < end:
    f, end = frame(t); frames.append(f); t += 1 / 12
frames[0].save(OUT, save_all=True, append_images=frames[1:], duration=83, loop=0, optimize=True)
print('ok', len(frames))
