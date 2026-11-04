"""손님 이동 연출 미리보기 GIF — CafeRoomView와 같은 규칙(4방향 길 찾기, 72px/초, 폴짝 5px, 착지 납작, 입장·퇴장 페이드).
사용: 저장소 루트에서 python3 tools/design/walk_preview.py <out.gif>
"""
import json, math, sys
from collections import deque
from PIL import Image
R = 'Assets/Resources/'
L = json.load(open(R + 'Data/sprite_layout.json')); piv = {p['id']: (p['x'], p['y']) for p in L['furniture']}
flat = {p['id'] for p in L['furniture'] if p['flat']}
bg = Image.open(R + 'Sprites/Room/room_bg_8.png').convert('RGBA')
cw, ch, back = L['cellHalfW'], L['cellHalfH'], L['guestBackOffset']
N = 8; ENT = (N, N); OUT = (N + 1, N + 1)
center = lambda c: ((c[0] - c[1]) * cw, -(c[0] + c[1]) * ch)
tables = [(2, 5), (5, 2)]
furn = {(1, 4): 'monstera', (3, 6): 'beanbag', (1, 6): 'bookshelf', (6, 1): 'gramophone', (4, 3): 'shell_lamp',
        (6, 3): 'cookie_stand', (3, 4): 'wildflower', (4, 1): 'curtain', (6, 2): 'check_rug', (4, 5): 'bookshelf', (4, 6): 'monstera'}
landing = lambda c: (c[0] == N and N - 2 <= c[1] <= N) or (c[1] == N and N - 2 <= c[0] <= N)
def walkable(c):
    if landing(c): return True
    if not (0 <= c[0] < N and 0 <= c[1] < N) or c in tables: return False
    return c not in furn or furn[c] in flat
def find(s, g):
    if s == g: return []
    prev = {s: s}; q = deque([s])
    while q:
        c = q.popleft()
        for d in ((-1, 0), (0, -1), (1, 0), (0, 1)):
            n = (c[0] + d[0], c[1] + d[1])
            if n in prev or (n != g and not walkable(n)): continue
            prev[n] = c
            if n == g:
                p = []; x = g
                while x != s: p.append(x); x = prev[x]
                return p[::-1]
            q.append(n)
def path(s, g, final):
    cells = find(s, g) or []
    pts = [center(c) for c in cells] or [final]; pts[-1] = final; return pts
sit = lambda t: (center(t)[0], center(t)[1] + back)
# 액터: 토끼는 밖→발매트→자리1, 강아지는 자리2에서 떠남
rabbit = dict(g='rabbit_a', pos=center(OUT), path=[center(ENT)] + path(ENT, tables[0], sit(tables[0])), alpha=0, leave=False, trav=0, goal=tables[0])
dog = dict(g='dog_a', pos=sit(tables[1]), path=path(tables[1], ENT, center(ENT)) + [center(OUT)], alpha=1, leave=True, trav=0, goal=None, delay=1.2)
actors = [rabbit, dog]
PAD = 6; W, H = bg.width + PAD * 2, bg.height + PAD * 2; OX, OY = PAD + L['roomPivotX'], PAD + bg.height - L['roomPivotY']
def put(img, spr, wx, wy, pvx, pvy, alpha=1.0, sx=1.0, sy=1.0):
    if sx != 1 or sy != 1: spr = spr.resize((round(spr.width * sx), round(spr.height * sy)), Image.NEAREST); pvx *= sx; pvy *= sy
    if alpha < 1: spr = spr.copy(); spr.putalpha(spr.getchannel('A').point(lambda v: int(v * alpha)))
    img.alpha_composite(spr, (round(OX + wx - pvx), round(OY - wy - (spr.height - pvy))))
frames = []; dt = 1 / 12; T = 6.5; t = 0
while t < T:
    for a in actors:
        if a.get('delay', 0) > t: continue
        dist = 72 * dt
        while dist > 0 and a['path']:
            tx, ty = a['path'][0]; dx, dy = tx - a['pos'][0], ty - a['pos'][1]; m = math.hypot(dx, dy)
            if m <= dist: a['pos'] = (tx, ty); a['path'].pop(0); dist -= m; a['trav'] += m
            else: a['pos'] = (a['pos'][0] + dx / m * dist, a['pos'][1] + dy / m * dist); a['trav'] += dist; dist = 0
        if a['leave']:
            if len(a['path']) <= 1: a['alpha'] = max(0, a['alpha'] - dt * 2.5)
        else: a['alpha'] = min(1, a['alpha'] + dt * 4)
    img = Image.new('RGBA', (W, H), (250, 243, 232, 255)); put(img, bg, 0, 0, L['roomPivotX'], L['roomPivotY'])
    items = []
    for c, f in furn.items(): items.append(((c[0] + c[1]) * 10 - (7000 if f in flat else 0), 'f', c, f))
    for tb in tables: items.append(((tb[0] + tb[1]) * 10 + 2, 't', tb, 'table'))
    for a in actors:
        if a['alpha'] <= 0: continue
        moving = bool(a['path']); dep = math.floor(-a['pos'][1] / ch + 0.5)
        behind = a['goal'] is not None and not a['leave'] and len(a['path']) <= 1
        order = (a['goal'][0] + a['goal'][1]) * 10 + 1 if behind else dep * 10 + 5
        items.append((order, 'a', a, None))
    for order, kind, c, f in sorted(items, key=lambda x: x[0]):
        if kind in 'ft':
            wx, wy = center(c); put(img, Image.open(R + 'Sprites/Furniture/' + f + '.png').convert('RGBA'), wx, wy, *piv[f])
        else:
            a = c; moving = bool(a['path']); ph = (a['trav'] % 26.8) / 26.8
            lift = math.sin(ph * math.pi) * 5 if moving else 0
            sx, sy = (1.08, 0.9) if moving and ph < 0.12 else (1, 1)
            put(img, Image.open(R + 'Sprites/Guests/' + a['g'] + '.png').convert('RGBA'), a['pos'][0], a['pos'][1] + lift, 24, 1, a['alpha'], sx, sy)
    frames.append(img.resize((W * 2, H * 2), Image.NEAREST).convert('P', palette=Image.ADAPTIVE, colors=64))
    t += dt
frames[0].save(sys.argv[1], save_all=True, append_images=frames[1:], duration=83, loop=0, disposal=2)
print(len(frames), 'frames')
