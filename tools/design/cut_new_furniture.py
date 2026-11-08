"""새 가구(묶음 7·8·9)·옛 가구 다시 그리기(묶음 3) Gemini 시트 → 게임 그림 원본 (2026-11-07). 다시 만들 수 있게 자르기 설정을 한 곳에.

원본: docs/design/gem_refs/furniture/results/batch{7,8}_original.webp (사용자 Gemini, 2400×1792, 도트 격자 약 7.5px)
자르기: gem_furniture_cut — 덩어리(blobs) 또는 손으로 정한 상자. 격자(PX)는 가구마다 게임 크기에 맞춰:
  큰 장식 10(손그림 크기와 비슷), 벽 장식 12~14, 의자 14(앉는 높이 12에 맞게 낮게), 테이블 소품 20~22(아주 작게)
쓰지 않는 것(다시 요청): 08의 2 항해 일지(고사리 화분·고리가 섞임)·5 닻 스툴(이끼 벤치와 섞임)·7 고래 소파(지붕이 얹힘)·8 등대(버섯·번짐), 09 전체(깨진 그림)
사용: python3 tools/design/cut_new_furniture.py  → docs/design/gem_refs/furniture/cut7·cut8/
"""
import os
import sys
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gem_furniture_cut as g

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
RES = os.path.join(ROOT, 'docs/design/gem_refs/furniture/results')
OUT = os.path.join(ROOT, 'docs/design/gem_refs/furniture')

# (id, 격자 PX) — 07은 덩어리 9개가 칸 순서대로 잘 나뉨
BATCH7 = [('acorn_cookie_jar', 18), ('hanging_fern', 12), ('herbarium_shelf', 10), ('bluebell_bucket', 10), ('moss_bench', 14),
          ('bunny_lantern', 10), ('treehouse_bookcase', 10), ('mushroom_lamps', 11), ('owl_cuckoo_clock', 12)]
# 08: 꽃병과 고래가 붙어 덩어리 하나로 잡혀 상자를 손으로 (2400×1792 기준). None = 안 씀
BATCH8 = [('shell_cookie_tray', 18, (164, 180, 636, 460)), (None, 0, None), ('coral_pot', 10, (1804, 36, 2180, 556)),
          ('seaglass_vase', 10, (200, 556, 600, 1135)), (None, 0, None), ('ship_wheel', 14, (1716, 604, 2276, 1164)),
          (None, 0, None), (None, 0, None), ('jellyfish_tank', 11, (1764, 1172, 2220, 1780))]
# 03: 옛 손그림 바다 가구 9개를 새 그림체로 (2026-11-07, 시트 1856폭이라 격자는 숲 2차와 같게)
BATCH3 = [('seaweed_tank', 11), ('shell_cushion', 12), ('conch_music_box', 11), ('shell_lamp', 10), ('lifebuoy_deco', 10),
          ('sailboat_model', 10), ('frame_sea', 13), ('porthole', 12), ('shell_dish', 11)]
# 03 검토 1회(5/10): 바다 액자가 비스듬한 평행사변형(Gemini가 벽에 비스듬히 그림) → 네 모서리를 펴서 정면 직사각형(DESKEW),
# 쿠션·튜브·램프·범선 외곽선이 끊긴 점선 → 홀로 튄 점 지우고 가장자리 진하게(EDGE_INK), 조개 접시 19px라 안 보임 → 격자 18 → 11로 키움
DESKEW = {'frame_sea'}
DIAMOND = {'check_rug': 0.5, 'skylight': 0.55}   # 마름모 러그 → 직사각형으로 펴고 위아래를 이만큼 눌러 3/4 시점 바닥처럼
LONE = {'logbook_stand8b', 'anchor_stool8b', 'whale_sofa8b', 'lighthouse_lamp8b', 'simple_shelf6', 'candle_shelf6', 'menu_board6', 'cake_stand6', 'curtain', 'sound_panel', 'shell_cushion', 'lifebuoy_deco', 'shell_lamp', 'sailboat_model', 'conch_music_box', 'frame_sea'}   # 홀로 튄 점 지우기 (다른 묶음 그림은 그대로)
# 04: 옛 손그림 레트로 9개 (2026-11-07). 채팅에 붙인 765×1024 그림이라 격자가 작음(Gemini 점 약 3px)
# 쿠키 진열장: 유리 너머로 진분홍 배경이 비쳐 그려짐 → 바깥과 이어지지 않은 진분홍(유리 안)을 옅은 유리색으로 (GLASS)
# 체크 러그: 마름모(비스듬히 놓인 러그)로 그려짐 → 바 액자처럼 네 모서리를 펴서 직사각형 (DESKEW)
GLASS = {'cookie_stand'}
SHEET4_W = 765           # 아래 격자는 이 폭 기준 — 원본(더 큰 그림)을 받으면 폭 비율로 늘림
BATCH4 = [('magazine_rack', 7), ('rose_vase', 5), ('gramophone', 5), ('cookie_stand', 6), ('neon_sign', 5),
          ('check_rug', 4), ('retro_clock', 5), ('retro_poster', 6), ('wall_lamp', 6)]
# 05: 옛 손그림 공용 9개 (2026-11-08). 1회는 Gemini가 묶음 4(레트로)를 다시 그려 옴(results/batch5_wrong_retro.webp, 안 씀)
# → 새 대화 + 9개 이름을 글로 적어 다시 받음. 1115×2000, 맨 아래에 방 바닥이 함께 그려져 y 1540 위만 씀. 덩어리 9개가 칸 순서대로 나뉨
SHEET5_CROP = (0, 0, 1115, 1540)
BATCH5 = [('curtain', 10), ('sound_panel', 9), ('dartboard', 8), ('skylight', 5), ('candle_shelf', 7),
          ('white_rug', 8), ('simple_shelf', 9), ('flower_vase', 4), ('candle', 4)]   # 2회: 소품이 1×에서 덩어리 → 격자 5 → 4로 조금 크게
# 05 1회 보기: 선반 두 개가 비스듬(아이소메트릭)하게 그려짐 → 세로 밀기로 판을 수평으로(병·초는 곧게 남음, UNSHEAR=기울기),
# 채광창은 마름모 틀 → 러그처럼 펴서 납작하게, 흰 러그는 비스듬한 평행사변형 → 체크 러그처럼 코드 그림,
# 다트판은 21px에서 과녁 줄무늬가 갈색 덩어리 + 다리가 끊김 → 코드 그림, 선반 유리병·꽃병 유리가 배경으로 지워짐 → STRICT_BG
UNSHEAR6 = {}
DARK_MAGENTA = {'simple_shelf6', 'candle_shelf6', 'menu_board6', 'cake_stand6', 'wall_clock6'}
UNSHEAR = {'candle_shelf': -0.47, 'simple_shelf': -0.47}   # 판 아래 가장자리를 10px마다 재서
# 06: 케이크·벽시계·칠판 + 묶음 5에서 넘어온 서 있는 초 장식장·유리병 선반 (2026-11-08). 2000×1794, 안내 칸 선·글자를
# 그대로 남겨 그려 와서 덩어리 대신 칸 안(글자 아래)을 손으로 정한 상자로 자름
BATCH6 = [('cake_stand', 8, (60, 160, 650, 650)), ('wall_clock', 10, (706, 160, 1296, 650)), ('menu_board', 8, (1352, 160, 1944, 650)),
          ('candle_shelf', 10, (60, 800, 650, 1405)), ('simple_shelf', 12, (706, 800, 1296, 1405))]
# 08b: 묶음 8에서 못 쓴 바다 가구 4개 다시 (2026-11-08, 2000×1794, 2×2). 덩어리 4개가 칸 순서대로 나뉨
BATCH8B = [('logbook_stand', 16), ('anchor_stool', 16), ('whale_sofa', 18), ('lighthouse_lamp', 13)]   # 검토 1회: 스툴이 1×에서 녹음 → 크게, 등대 키 60 > 장식 상한 56 → 작게
# 09: 1회는 안내 그림이 뭉개진 그림 → 사용자가 다시 받음(2026-11-07). 덩어리 9개가 칸 순서대로 잘 나뉨
BATCH9 = [('record_crate', 10), ('velvet_armchair', 12), ('donut_display', 11), ('typewriter_desk', 12), ('floral_lamp', 10),
          ('retro_tv', 10), ('jukebox', 10), ('pinball', 10), ('rotary_phone', 18)]


# 그림 검사 sprite_has_outline(가장자리가 안쪽보다 어두운 비율 0.7)에 걸린 것: 유리 꽃병(밝은 유리 테두리)·이끼 벤치 → 가장자리를 진하게
STRICT_BG = {'pinball', 'magazine_rack', 'neon_sign', 'simple_shelf', 'flower_vase'}   # 04: 보라 잡지·네온 분홍 빛도 지워져서      # 보라 몸통이 배경으로 지워져서 진분홍만 배경으로 봄
EDGE_INK = {'seaglass_vase', 'moss_bench', 'jellyfish_tank', 'shell_cookie_tray', 'floral_lamp', 'seaweed_tank', 'shell_dish',
            'shell_cushion', 'lifebuoy_deco', 'shell_lamp', 'sailboat_model', 'conch_music_box', 'frame_sea',
            'magazine_rack', 'neon_sign', 'retro_clock', 'cookie_stand', 'rose_vase',
            'curtain', 'sound_panel', 'skylight', 'candle_shelf', 'simple_shelf', 'flower_vase', 'candle', 'menu_board6', 'simple_shelf6', 'cake_stand6', 'candle_shelf6',
            'logbook_stand8b', 'anchor_stool8b', 'whale_sofa8b', 'lighthouse_lamp8b'}   # 초 장식장은 불꽃만 빼고 진하게(keep_flame)
# 처음 보는 검토 1회(6/10, 2026-11-07): 해파리 수조 '혼자 차가운 형광 파랑·끊긴 외곽선', 버섯 등 '원색이 가장 시끄러움', 산호 '형광 분홍',
# 테이블 소품 '갈색 덩어리라 무엇인지 모름' → 채도 낮추기·색 수 줄이기·조금 작게, 소품은 격자 22 → 18로 조금 크게
TONE = {'menu_board6': (1.0, 8),   # 06 검토 6/10: 칠판 분필 잡색 → 색 수 줄이기 (선반·장식장은 줄이면 병 색·불꽃이 회색으로 사라져 뺌)
        'jellyfish_tank': (0.62, 14), 'mushroom_lamps': (0.82, 18), 'coral_pot': (0.72, 0),
        'shell_dish': (0.75, 0),
        'jukebox': (0.7, 0), 'pinball': (0.6, 0), 'typewriter_desk': (0.9, 16), 'record_crate': (0.9, 0), 'donut_display': (1.0, 18)}
# 09 검토 1회(6/10): 주크박스 네온 무지개·검은 외곽선, 핀볼 혼자 차가운 보라, 책상·상자 작은 흰 점 잡음, 도넛장 어두움, 램프 아래 분홍 번짐
HUE = {'pinball': 40}             # 보라 → 자두·와인 쪽으로 (도) — 2회: −45는 파랑으로 가서 반대로
LIGHTEN = {'donut_display': 1.12}
WARM_LINE = {'jukebox'}           # 거의 검은 외곽선(밝기 58~80)도 진갈색으로
PINK_FRINGE = {'floral_lamp', 'shell_lamp', 'simple_shelf6'}     # 램프 갓 아래 분홍 번짐(빛 번짐이 진분홍 배경과 섞인 것) 지움   # 09 무지개 주크박스·보라 핀볼은 처음부터 한 단계 낮춤 (07·08 검토 '원색이 시끄러움' 교훈)   # 2회(7/10): 버섯이 너무 탁해 '빛나는 등'이 안 읽힘 → 0.82, 수조 10색은 물이 보라로 변하고 빛 자국이 구멍처럼 보여 14색 그대로   # (채도 배수, 색 수 0=그대로)


def tone(im, sat, colors, hue=0, lighten=1.0):
    import colorsys
    p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g_, b, a = p[x, y]
            if not a: continue
            h, l, s_ = colorsys.rgb_to_hls(r / 255, g_ / 255, b / 255)
            if hue and s_ > 0.15 and 0.62 < h < 0.92: h = (h + hue / 360) % 1.0   # 보라만 돌림 (3회: 전부 돌리니 노랑이 형광 연두가 됨)
            l = min(1.0, l * lighten) if l > 0.25 else l
            r2, g2, b2 = colorsys.hls_to_rgb(h, l, s_ * sat)
            p[x, y] = (round(r2 * 255), round(g2 * 255), round(b2 * 255), a)
    return g.reduce(im, colors) if colors else im


def edge_ink(im, keep_flame=False):
    """불투명 가장자리 점(바깥과 닿은 점)을 같은 계열로 진하게 — 손그림 규칙 '외곽선은 같은 계열 진한 색'."""
    p = im.load(); W, H = im.size; edge = []
    for y in range(H):
        for x in range(W):
            if not p[x, y][3]: continue
            if any(not (0 <= x + dx < W and 0 <= y + dy < H) or not p[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                edge.append((x, y))
    for x, y in edge:
        r, g_, b, a = p[x, y]
        if keep_flame and r > 220 and g_ > 130 and b < 140: continue    # 06 초 장식장: 불꽃은 그대로 밝게
        p[x, y] = (int(r * 0.45 + 78 * 0.55 * 0.6), int(g_ * 0.45 + 50 * 0.55 * 0.6), int(b * 0.45 + 36 * 0.55 * 0.6), a)
    return im


def deskew(crop):
    """비스듬히 그려진 사각 벽 장식 → 네 모서리(x+y·y−x 극값)를 펴서 정면 직사각형으로. 배경은 진분홍 그대로."""
    p = crop.load(); pts = [(x, y) for y in range(crop.height) for x in range(crop.width) if not g.is_bg(p[x, y])]
    tl = min(pts, key=lambda q: q[0] + q[1]); br = max(pts, key=lambda q: q[0] + q[1])
    tr = min(pts, key=lambda q: q[1] - q[0]); bl = max(pts, key=lambda q: q[1] - q[0])
    w = round(((tr[0] - tl[0]) ** 2 + (tr[1] - tl[1]) ** 2) ** 0.5); h = round(((bl[0] - tl[0]) ** 2 + (bl[1] - tl[1]) ** 2) ** 0.5)
    out = crop.transform((w, h), Image.QUAD, (*tl, *bl, *br, *tr), Image.NEAREST)
    return _pad(out)


def glass(crop):
    """바깥 테두리에서 닿지 않는 배경색 점 = 유리 너머 → 옅은 청회색 유리 (밝기는 초록 채널로)."""
    W, H = crop.size; p = crop.load(); out = set(); st = []
    for x in range(W): st += [(x, 0), (x, H - 1)]
    for y in range(H): st += [(0, y), (W - 1, y)]
    while st:
        q = st.pop()
        if q in out or not (0 <= q[0] < W and 0 <= q[1] < H) or not g.is_bg(p[q]): continue
        out.add(q); x, y = q; st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for y in range(H):
        for x in range(W):
            if (x, y) not in out and g.is_bg(p[x, y]):
                gg = p[x, y][1]; p[x, y] = (min(255, 196 + gg // 4), min(255, 210 + gg // 5), min(255, 214 + gg // 5))
    return crop


def undiamond(crop, squash):
    """마름모(돌려 놓은) 러그 → 왼·위·오른·아래 끝점을 직사각형 네 모서리로 펴고 세로를 squash배."""
    p = crop.load(); pts = [(x, y) for y in range(crop.height) for x in range(crop.width) if not g.is_bg(p[x, y])]
    l = min(pts, key=lambda q: q[0]); t = min(pts, key=lambda q: q[1]); r = max(pts, key=lambda q: q[0]); b = max(pts, key=lambda q: q[1])
    w = round(((t[0] - l[0]) ** 2 + (t[1] - l[1]) ** 2) ** 0.5); h = round(((b[0] - l[0]) ** 2 + (b[1] - l[1]) ** 2) ** 0.5)
    if h > w: w, h, l, t, r, b = h, w, b, l, t, r     # 긴 변을 가로로
    out = crop.transform((w, round(h * squash)), Image.QUAD, (*l, *b, *r, *t), Image.NEAREST)
    return _pad(out)


def unshear(crop, slope):
    """비스듬한 선반(판이 오른쪽으로 갈수록 올라감) → 세로줄마다 위아래로 밀어 판을 수평으로. 병·초는 세로라 곧게 남음."""
    W, H = crop.size; d = round(abs(slope) * W)
    out = Image.new('RGB', (W, H + d), (255, 0, 255))
    for x in range(W):
        dy = round(-slope * x) if slope < 0 else d - round(slope * x)
        out.paste(crop.crop((x, 0, x + 1, H)), (x, dy))
    return out


def white_rug(W=46, H=20):
    """흰 털 러그를 손그림으로 (2026-11-08: Gemini 러그가 비스듬한 평행사변형). 크림빛 흰색, 털 결은 성긴 점 무늬,
    가장자리는 한 칸씩 들쭉날쭉(털), 외곽선은 같은 계열 회갈색, 빛은 왼쪽 위(위 밝게·아래 어둡게)."""
    import random
    rnd = random.Random(5)
    base, hi, lo, line = (236, 228, 214), (250, 246, 236), (206, 194, 178), (150, 132, 116)
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); p = im.load()
    for y in range(H):
        for x in range(W):
            edge = x in (0, W - 1) or y in (0, H - 1)
            corner = (x in (0, W - 1)) and (y in (0, H - 1))
            if corner: continue
            if edge and rnd.random() < 0.3: continue           # 털 가장자리 들쭉날쭉
            c = base
            if y <= 2: c = hi
            elif y >= H - 3: c = lo
            v = rnd.random()                                                    # 털 결 (줄무늬가 수건처럼 보여 흩뿌림)
            if not edge and 2 < y < H - 3 and v < 0.12: c = lo
            elif not edge and 2 < y < H - 3 and v > 0.9: c = hi
            p[x, y] = c + (255,)
    q = im.copy(); qp = q.load()
    for y in range(H):
        for x in range(W):
            if not p[x, y][3]: continue
            if any(not (0 <= x + dx < W and 0 <= y + dy < H) or not p[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                qp[x, y] = line + (255,)
    return q


def dartboard(H=48):
    """다트판을 손그림으로 (2026-11-08: Gemini 과녁이 21px에서 갈색 덩어리, 세 다리가 끊김). 색은 Gemini 판에서:
    검은 테·크림/검정 칸·빨강/초록 띠. 검정 대신 아주 진한 자두갈색, 받침은 진갈색 나무 세 다리. 빛은 왼쪽 위."""
    import math
    W = 26; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); p = im.load()
    rim, dark, cream, red, green, bull = (58, 36, 34), (74, 48, 44), (232, 214, 180), (176, 64, 56), (84, 120, 76), (196, 70, 58)
    cx, cy, R = 12.5, 12.5, 12.5
    for y in range(26):
        for x in range(W):
            dx, dy = x - cx, y - cy; r = math.hypot(dx, dy)
            if r > R: continue
            seg = int(((math.atan2(dy, dx) + math.pi) / (2 * math.pi)) * 16) % 2
            if r > R - 1.5: c = (44, 28, 28)
            elif r > R - 3.5: c = rim
            elif r > R - 4.6: c = red if seg else green
            elif r > 4.6: c = cream if seg else dark
            elif r > 3.3: c = red if seg else green
            elif r > 1.6: c = cream if seg else dark
            else: c = bull
            if r > R - 3.5 and r <= R - 1.5 and dx + dy < -6: c = (96, 64, 56)        # 왼쪽 위 테가 밝게
            p[x, y] = c + (255,)
    d = ImageDraw.Draw(im); leg, leg_hi = (92, 60, 40), (120, 82, 54)   # 다리는 2px 폭 한 색(밝은 줄을 두면 그림 검사 외곽선 0.67), 왼쪽 다리만 조금 밝게
    d.line([12, 25, 12, H - 2], fill=leg); d.line([13, 25, 13, H - 2], fill=leg)                 # 뒷다리(가운데)
    d.line([9, 24, 3, H - 1], fill=leg_hi); d.line([10, 24, 4, H - 1], fill=leg_hi)             # 앞 왼다리
    d.line([16, 24, 22, H - 1], fill=leg); d.line([17, 24, 23, H - 1], fill=leg)                 # 앞 오른다리
    d.line([6, 38, 20, 38], fill=leg)                                                           # 가로대
    return im


def _board_top(im):
    """선반 판 윗줄 = 너비가 그림 폭의 0.8을 넘는 첫 줄."""
    W, H = im.size; p = im.load()
    for y in range(H):
        if sum(1 for x in range(W) if p[x, y][3]) > 0.8 * W: return y
    return H // 2


def candle_flames(im):
    """초 선반: 불꽃이 진분홍 빛 번짐과 섞여 배경으로 지워짐(2026-11-08) → 초 꼭대기(윗선 봉우리)마다 심지+불꽃 2칸을 다시 그림."""
    W, H = im.size; p = im.load(); bt = _board_top(im)
    top = [next((y for y in range(H) if p[x, y][3]), H) for x in range(W)]
    out = Image.new('RGBA', (W, H + 3), (0, 0, 0, 0)); out.paste(im, (0, 3)); q = out.load()
    x = 1
    while x < W - 1:
        t = top[x]
        if t < bt - 4 and t <= min(top[max(0, x - 3):x + 4]):
            run = [i for i in range(x, min(W, x + 4)) if top[i] == t]; cx = run[len(run) // 2]
            q[cx, t + 2] = (78, 50, 36, 255)                 # 심지
            q[cx, t + 1] = (240, 150, 60, 255); q[cx, t] = (255, 214, 120, 255)
            q[cx - 1, t + 1] = (226, 120, 56, 255) if not q[cx - 1, t + 1][3] else q[cx - 1, t + 1]
            x += 4; continue
        x += 1
    return out


JAR = [((150, 104, 70), 9, 5), ((226, 196, 140), 11, 6), ((196, 120, 70), 8, 5), ((176, 150, 96), 10, 5)]   # (속 색, 키, 폭)


def jar_shelf(im):
    """심플 선반: Gemini 유리병이 진분홍이 비친 회색 덩어리(2026-11-08) → 판 위를 지우고 병 4개를 손그림으로.
    병: 옅은 청회색 유리 + 아래쪽 내용물(커피콩·설탕·계피·차) + 코르크 마개, 외곽선은 같은 계열 회갈색, 빛은 왼쪽 위."""
    W, H = im.size; p = im.load()
    brown = lambda c: c[3] and c[0] > c[1] > c[2] and c[0] - c[2] > 30
    bt = next((y for y in range(H) if sum(1 for x in range(W) if brown(p[x, y])) > 0.6 * W), H // 2)   # 판 윗줄 = 갈색이 폭의 0.6을 넘는 첫 줄
    for y in range(H):
        for x in range(W):
            if y < bt or (p[x, y][3] and not brown(p[x, y]) and sum(p[x, y][:3]) > 200): p[x, y] = (0, 0, 0, 0)   # 옛 병 자국(회색·분홍)
    im = g.drop_specks(im, keep=8); p = im.load()
    tops = [next((y for y in range(H) if p[x, y][3]), H) for x in range(W)]
    pad = 12; out = Image.new('RGBA', (W, H + pad), (0, 0, 0, 0)); out.paste(im, (0, pad)); d = ImageDraw.Draw(out)
    # 병 바닥 = 그 병이 놓일 자리의 판 윗줄 (판이 덜 펴져 자리마다 높이가 조금 다름)
    glass_, glass_hi, line, cork, cork_lo = (206, 214, 214), (240, 244, 240), (112, 104, 100), (196, 150, 100), (150, 106, 70)
    x = 3
    for fill, h, w in JAR:
        if x + w > W - 2: break
        base = min(tops[x:x + w]) + pad + 1; y0 = base - h
        d.rectangle([x, y0 + 2, x + w - 1, base - 1], fill=line)
        d.rectangle([x + 1, y0 + 3, x + w - 2, base - 2], fill=glass_)
        d.rectangle([x + 1, y0 + 3 + (h - 5) // 2, x + w - 2, base - 2], fill=fill)
        d.line([x + 1, y0 + 3, x + 1, base - 3], fill=glass_hi)
        d.rectangle([x + 1, y0, x + w - 2, y0 + 1], fill=cork); d.line([x + 1, y0 + 1, x + w - 2, y0 + 1], fill=cork_lo)
        x += w + 2
    return out.crop(out.getbbox())


def skylight(W=40, H=20):
    """채광창(바닥에 납작)을 손그림으로 (2026-11-08 검토 3/10: Gemini 틀을 펴니 '바닥에 놓인 거울'). 나무틀은 왼·위 밝고
    오른·아래 어둡게 + 안쪽 턱 1px, 유리는 위 밝은 하늘 → 아래 진한 하늘 2단 + 비스듬한 빛 두 줄."""
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    line, wood, wood_hi, wood_lo, lip = (86, 56, 38), (150, 102, 66), (188, 140, 94), (112, 74, 48), (96, 64, 44)
    sky_hi, sky, sky_lo, glint = (214, 236, 236), (178, 214, 222), (146, 188, 204), (244, 250, 244)
    d.rectangle([0, 0, W - 1, H - 1], fill=line)
    d.rectangle([1, 1, W - 2, H - 2], fill=wood)
    d.line([1, 1, W - 2, 1], fill=wood_hi); d.line([1, 1, 1, H - 2], fill=wood_hi)
    d.line([1, H - 2, W - 2, H - 2], fill=wood_lo); d.line([W - 2, 1, W - 2, H - 2], fill=wood_lo)
    d.rectangle([4, 4, W - 5, H - 5], fill=lip)                                   # 안쪽 턱(그늘)
    d.rectangle([5, 5, W - 5, H - 5], fill=sky)
    d.rectangle([5, 5, W - 5, 7], fill=sky_hi); d.rectangle([5, H - 7, W - 5, H - 5], fill=sky_lo)
    d.line([W // 2, 4, W // 2, H - 5], fill=wood); d.line([W // 2 + 1, 5, W // 2 + 1, H - 5], fill=lip)   # 가운데 살
    for gx in (8, 11, W // 2 + 5):                                                 # 비스듬한 빛
        for k in range(5):
            x, y = gx + k, H - 6 - k * 2
            if 5 <= y <= H - 5 and x < W - 5 and x != W // 2: d.line([x, y, x, y - 1], fill=glint)
    return im


def white_rug(W=46, H=20):
    """흰 털 러그를 손그림으로 (2026-11-08 2회: 흩뿌린 점이 '잡음', 들쭉날쭉 가장자리가 '찢어짐' → 반듯한 테두리 + 규칙적인 2색 결
    + 짧은 양 끝에 술). 크림빛 흰색, 외곽선은 진한 베이지, 아래쪽 2줄은 그늘(빛 왼쪽 위)."""
    base, hi, lo, shade, line = (238, 230, 214), (250, 246, 236), (218, 206, 188), (206, 192, 172), (150, 130, 110)
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); p = im.load()
    for y in range(1, H - 1):
        for x in range(3, W - 3):
            c = base
            if y <= 2: c = hi
            elif y >= H - 4: c = shade
            elif (x + 2 * y) % 6 == 0: c = lo                       # 털 결 (규칙 무늬)
            elif (x + 2 * y) % 6 == 3 and y < H // 2: c = hi
            p[x, y] = c + (255,)
    for x in range(3, W - 3): p[x, 0] = line + (255,); p[x, H - 1] = line + (255,)
    for y in range(H): p[2, y] = line + (255,); p[W - 3, y] = line + (255,)
    for x in range(5, W - 5): p[x, 3] = lo + (255,); p[x, H - 5] = lo + (255,)   # 3회: 안쪽 테두리 한 줄 (매트리스 같다는 검토)
    for y in range(3, H - 4): p[5, y] = lo + (255,); p[W - 6, y] = lo + (255,)
    for y in range(2, H - 1, 3):                                   # 양 끝 술 (3회: 진하게 두 색)
        p[0, y] = line + (255,); p[1, y] = (184, 166, 140, 255)
        p[W - 1, y] = line + (255,); p[W - 2, y] = (184, 166, 140, 255)
    return im


def vase_blooms(im):
    """작은 꽃병: 꽃이 어두운 자주 덩어리(검토 2026-11-08) → 붉은·자주 꽃 점을 밝기 순으로 연분홍·주황·장미 3색으로, 맨 위 점은 더 밝게."""
    p = im.load(); ramp = [(176, 72, 82), (226, 120, 120), (240, 164, 112), (252, 206, 196)]
    for y in range(im.height):
        for x in range(im.width):
            c = p[x, y]
            if not c[3]: continue
            h, l, s_ = _hls(c)
            if (h > 0.85 or h < 0.04) and s_ > 0.25 and y < im.height * 0.5: p[x, y] = _by_light(min(1, l * 1.6), ramp) + (255,)
    return im


def sage_panel(im):
    """방음 칸막이: 커튼과 같은 주황 천이라 구분이 안 됨(검토 2026-11-08) → 천만 차분한 세이지 초록 4단으로 (나무 틀·경첩은 그대로)."""
    p = im.load(); ramp = [(84, 100, 74), (112, 132, 96), (142, 160, 118), (176, 190, 146)]
    for y in range(im.height):
        for x in range(im.width):
            c = p[x, y]
            if not c[3]: continue
            h, l, s_ = _hls(c)
            if 0.03 < h < 0.13 and s_ > 0.3 and l > 0.45: p[x, y] = _by_light((l - 0.45) / 0.45, ramp) + (255,)
    return im


def curtain_rod(im):
    """커튼: 걸려 있는 것이 안 읽힘(검토) → 맨 위에 진갈색 봉(양 끝 1px 더 길게) + 가운데 높이 끈."""
    W, H = im.size; out = Image.new('RGBA', (W + 2, H + 2), (0, 0, 0, 0)); out.paste(im, (1, 2)); d = ImageDraw.Draw(out)
    d.rectangle([0, 0, W + 1, 2], fill=(86, 56, 38)); d.line([1, 1, W, 1], fill=(140, 96, 62))
    p = out.load(); y = 2 + H * 55 // 100
    for x in range(W + 2):
        if p[x, y][3]: p[x, y] = (150, 70, 52, 255); p[x, y + 1] = (110, 50, 40, 255)
    return out


def pink_flames(im):
    """06 초 장식장: 불꽃이 진분홍 빛 번짐과 섞여 분홍 점으로 남음 → 분홍 점을 불꽃 노랑(위)·주황(아래)으로."""
    p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g_, b, a = p[x, y]
            if a and r > 180 and b > g_ + 15:
                below = y + 1 < im.height and p[x, y + 1][3] and not (p[x, y + 1][0] > 180 and p[x, y + 1][2] > p[x, y + 1][1] + 15)
                p[x, y] = (240, 150, 60, 255) if below else (255, 214, 120, 255)
    return im


def cubby_fill(im):
    """06 유리병 선반: 빈 칸이 '검은 구멍'(검토) → 안쪽(가장자리 아닌) 아주 어두운 점을 중간 진갈색으로."""
    p = im.load(); W, H = im.size
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            r, g_, b, a = p[x, y]
            if a and all(p[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) and 0.3 * r + 0.59 * g_ + 0.11 * b < 52:
                p[x, y] = (84, 56, 40, 255)
    return im


def lit_edges(im):
    """06 초 장식장: 윗면이 밋밋함(검토) → 위·왼쪽이 비어 있는 갈색 점을 한 단계 밝게 (빛 왼쪽 위). 초·불꽃은 그대로."""
    p = im.load(); W, H = im.size; hits = []
    for y in range(H):
        for x in range(W):
            r, g_, b, a = p[x, y]
            if not a or not (r > g_ > b and r - b > 30 and r < 200): continue
            if (y == 0 or not p[x, y - 1][3]) or (x == 0 or not p[x - 1, y][3]): hits.append((x, y + 1))
    for x, y in hits:
        if y < H and p[x, y][3]:
            r, g_, b, a = p[x, y]
            if r > g_ > b and r < 200: p[x, y] = (min(255, int(r * 1.3)), min(255, int(g_ * 1.3)), min(255, int(b * 1.3)), a)
    return im


def book_pages(im):
    """8b 항해 일지: 펼친 책이 '나무판'으로 읽힘(검토) → 위쪽 밝은 점을 크림 종이로, 가운데 책등 줄 + 글자 줄(짧은 갈색 점선)."""
    p = im.load(); W, H = im.size; lum = lambda c: 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]
    pts = [(x, y) for y in range(H // 2) for x in range(W) if p[x, y][3] and lum(p[x, y]) > 150]
    if not pts: return im
    for x, y in pts: p[x, y] = (240, 224, 184, 255) if lum(p[x, y]) > 175 else (222, 202, 160, 255)
    xs = sorted(x for x, _ in pts); cx = xs[len(xs) // 2]; ys = [y for x, y in pts if x == cx]
    rows = {}
    for x, y in pts: rows.setdefault(y, []).append(x)
    for y, xx in rows.items():
        if len(xx) < 6: continue
        m = (min(xx) + max(xx)) // 2
        p[m, y] = (120, 84, 56, 255)                                   # 책등
        if y % 3 == 1 and min(xx) + 2 < m - 2:      # 글자 줄은 세 줄에 한 번 (두 줄마다는 벽돌 무늬처럼 보임)
            for x in range(min(xx) + 2, m - 1):
                if (x + y) % 5 < 3 and p[x, y][:3] in ((240, 224, 184), (222, 202, 160)): p[x, y] = (164, 128, 92, 255)
            for x in range(m + 2, max(xx) - 1):
                if (x + y) % 5 < 3 and p[x, y][:3] in ((240, 224, 184), (222, 202, 160)): p[x, y] = (164, 128, 92, 255)
    return im


def lantern_glow(im):
    """8b 등대 등: 등대 탑이지 등이 아님(검토) → 꼭대기 등실(위 1/4)의 파란 유리 점을 따뜻한 노랑·흰빛으로."""
    p = im.load(); W, H = im.size
    for y in range(H // 4):
        for x in range(W):
            r, g_, b, a = p[x, y]
            if a and b > r + 10 and b > 110: p[x, y] = (255, 240, 180, 255) if g_ > 150 else (250, 204, 110, 255)
    return im


def checker_rug(W=44, H=22, n=6, m=3):
    """체크 러그를 손그림으로 (Gemini 마름모 러그를 펴면 칸이 뭉개짐, 2026-11-07). 색은 Gemini 러그에서: 크림·와인,
    양 끝 술 장식, 외곽선은 같은 계열 진한 와인, 빛은 왼쪽 위(위 줄 밝게·아래 줄 어둡게)."""
    cream, wine, line, fringe = (222, 196, 160), (128, 58, 62), (86, 38, 42), (232, 214, 186)
    im = Image.new('RGBA', (W + 4, H), (0, 0, 0, 0)); p = im.load()
    for y in range(H):
        for x in range(2, W + 2):
            cx, cy = (x - 2) * n // W, y * m // H
            c = cream if (cx + cy) % 2 == 0 else wine
            if (cx + cy) % 2 and ((x - 2) % (W // n) == (W // n) // 2): c = tuple(int(v * 0.88) for v in c)   # 와인 칸 가운데 줄무늬
            if y <= 1: c = tuple(min(255, int(v * 1.08)) for v in c)
            if y >= H - 2: c = tuple(int(v * 0.8) for v in c)
            if x in (2, W + 1) or y in (0, H - 1): c = line
            p[x, y] = c + (255,)
    return im.crop((2, 0, W + 2, H))   # 2회 검토: 양 끝 술이 '잘라 낸 흔적 점선'으로 보여 뺌, 세로 18 → 22(바닥 한 칸 24에 맞게)


NEON_FONT = {'C': ['.###.', '##.##', '##...', '##...', '##...', '##.##', '.###.'],
             'A': ['.###.', '##.##', '##.##', '#####', '##.##', '##.##', '##.##'],
             'F': ['#####', '##...', '##...', '####.', '##...', '##...', '##...'],
             'E': ['#####', '##...', '##...', '####.', '##...', '##...', '#####']}


def neon_sign(W=38):
    """네온 간판을 손그림으로 (2026-11-07 검토: Gemini 'CAFE'가 38px로 줄이면 분홍 낙서처럼 뭉개짐).
    색은 Gemini 네온에서: 빨강·주황 관(테두리), 노란 글자, 어두운 자두색 판. 기둥·받침은 진갈색, 빛은 왼쪽 위."""
    H = 56; im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    line, tube, tube_hi, board = (120, 44, 40), (226, 96, 66), (255, 168, 112), (74, 42, 46)
    glyph, glyph_lo = (255, 222, 150), (214, 132, 70)
    d.rounded_rectangle([0, 3, W - 1, 21], radius=4, fill=line)
    d.rounded_rectangle([1, 4, W - 2, 20], radius=3, fill=tube)
    d.rounded_rectangle([3, 6, W - 4, 18], radius=2, fill=board)
    for x in range(3, W - 6): im.putpixel((x, 4), tube_hi + (255,))          # 위쪽 관이 밝게 (빛 왼쪽 위)
    for y in range(7, 17): im.putpixel((1, y), tube_hi + (255,))
    x0 = (W - (4 * 5 + 3)) // 2
    for i, ch in enumerate('CAFE'):
        for yy, row in enumerate(NEON_FONT[ch]):
            for xx, c in enumerate(row):
                if c == '#':
                    px, py = x0 + i * 6 + xx, 8 + yy
                    if im.getpixel((px + 1, py + 1))[:3] == board: im.putpixel((px + 1, py + 1), glyph_lo + (255,))
                    im.putpixel((px, py), glyph + (255,))
    cx = W // 2
    d.rectangle([cx - 5, 22, cx + 5, 23], fill=(96, 62, 44)); d.line([cx - 5, 23, cx + 5, 23], fill=(64, 40, 30))
    d.rectangle([cx - 2, 24, cx, H - 5], fill=(82, 52, 38)); d.line([cx - 2, 24, cx - 2, H - 5], fill=(116, 76, 52))   # 2회 검토: 기둥 3px·받침 넓게, 별 지움
    d.ellipse([cx - 9, H - 7, cx + 8, H - 1], fill=(64, 40, 30)); d.ellipse([cx - 8, H - 7, cx + 7, H - 3], fill=(110, 72, 50))
    return im


# ------------------------------------------------------------------ 검토에서 남은 것 다듬기 (2026-11-07 밤, 사용자 "남은 그림 다듬기")
def _hls(c):
    import colorsys
    return colorsys.rgb_to_hls(c[0] / 255, c[1] / 255, c[2] / 255)


def _by_light(l, ramp):
    """밝기 l(0~1)로 ramp(어두운 → 밝은 색 목록)에서 고름."""
    return ramp[min(len(ramp) - 1, int(l * len(ramp) * 1.15))]


COOKIE = [(120, 78, 48), (168, 116, 68), (206, 158, 98), (234, 198, 138)]


def cookie_tones(im, sat_min=0.22, hues=None, ramp=COOKIE):
    """채도 있는 점(색종이처럼 보이는 파스텔·주황)을 밝기 그대로 쿠키 갈색 단계로. hues=(lo, hi) 범위만."""
    p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            c = p[x, y]
            if not c[3]: continue
            h, l, s_ = _hls(c)
            if s_ < sat_min or l > 0.93: continue
            if hues and not (hues[0] <= h <= hues[1]): continue
            if 0.04 < h < 0.11 and s_ < 0.45 and l < 0.5: continue        # 나무 갈색은 그대로
            p[x, y] = _by_light(l, ramp) + (c[3],)
    return im


def jukebox_warm(im):
    """주크박스 무지개 관: 초록·하늘·파랑·보라 → 호박색·장미색 (따뜻한 레트로 두 색)."""
    amber = [(150, 90, 50), (206, 140, 70), (238, 186, 108), (252, 222, 160)]
    p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            c = p[x, y]
            if not c[3]: continue
            h, l, s_ = _hls(c)
            if s_ > 0.25 and 0.18 < h < 0.92 and l > 0.3: p[x, y] = _by_light(l, amber) + (c[3],)
    return im


def typewriter_paper(im):
    """타자기 종이: 위쪽 흰 점 덩어리(구멍 난 종이) → 반듯한 크림 종이 한 장(외곽선 + 글줄 2개)."""
    p = im.load(); W, H = im.size
    pts = [(x, y) for y in range(H // 3) for x in range(W) if p[x, y][3] and min(p[x, y][:3]) > 200]
    if len(pts) < 6: return im
    xs = sorted(x for x, _ in pts); ys = [y for _, y in pts]
    x0, x1 = xs[len(xs) // 10], xs[-1 - len(xs) // 10]; y0, y1 = min(ys), max(ys)
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if x in (x0, x1) or y == y0: p[x, y] = (168, 146, 120, 255)
            else: p[x, y] = (242, 234, 216, 255) if x < x1 - 1 else (222, 210, 188, 255)
    for y in range(H // 3):                                   # 종이 밖 흰 찌꺼기 지움
        for x in range(W):
            if p[x, y][3] and min(p[x, y][:3]) > 200 and not (x0 <= x <= x1 and y0 <= y <= y1): p[x, y] = (0, 0, 0, 0)
    for k, yy in enumerate((y0 + 2, y0 + 4)):
        for x in range(x0 + 2, x1 - 2 - 2 * k): 
            if yy < y1: p[x, yy] = (176, 160, 140, 255)
    return im


def conch_shape(im):
    """소라 오르골: Gemini 소라가 '상자 위 크루아상'처럼 읽힘(검토 2026-11-07) → 상자 위 밝은 덩어리(소라)를 지우고
    코드로 소라를 그림: 왼쪽으로 뾰족한 나선 끝, 둥근 몸통에 나선 띠 셋, 오른쪽에 분홍 입구. 외곽선은 같은 계열 진한 갈색, 빛은 왼쪽 위."""
    p = im.load(); W, H = im.size
    rows = [sum(1 for x in range(W) if p[x, y][3]) for y in range(H)]
    yb = next(y for y in range(H) if rows[y] > W * 0.8)                # 상자 윗면이 시작하는 줄 (폭이 그림 폭의 80% 넘는 첫 줄)
    pts = [(x, y) for y in range(yb) for x in range(W) if p[x, y][3]]
    if len(pts) < 20: return im
    xs = [x for x, _ in pts]
    bx0, bx1, by0, by1 = min(xs), max(xs), min(y for _, y in pts), yb + 3
    for x, y in pts: p[x, y] = (0, 0, 0, 0)                            # 소라 자리 비우기 (상자 윗면 위)
    line, base, mid, hi, band = (128, 86, 60), (236, 210, 172), (214, 180, 138), (250, 238, 214), (190, 150, 110)
    w, h = bx1 - bx0 + 1, by1 - by0 + 1
    L = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(L)
    d.polygon([(0, h * 0.55), (w * 0.4, h * 0.18), (w * 0.45, h * 0.9)], fill=base, outline=line)          # 나선 끝
    d.ellipse([w * 0.25, 0, w * 0.85, h - 1], fill=base, outline=line)                                      # 몸통
    for k in range(3):                                                                                         # 나선 띠
        x = w * (0.18 + 0.15 * k)
        d.line([(x, h * (0.45 - 0.08 * k)), (x + w * 0.1, h * (0.75 - 0.05 * k))], fill=band)
    d.ellipse([w * 0.68, h * 0.28, w * 0.97, h - 1], fill=(238, 180, 164), outline=line)                    # 입구 (세로로 긴 타원)
    d.ellipse([w * 0.75, h * 0.45, w * 0.9, h - 3], fill=(206, 128, 122))
    lp = L.load()
    for y in range(h):                                                                                         # 빛: 위쪽 밝게, 아래쪽 어둡게
        for x in range(w):
            c = lp[x, y]
            if c[3] and c[:3] == base: lp[x, y] = (hi if y < h * 0.3 else mid if y > h * 0.72 else base) + (255,)
    im.alpha_composite(L, (bx0, by0))
    return im


SHELL_COOKIE = ['.#.#.#.', '#######', '#######', '.#####.', '..###..', '...#...']


def shell_cookie_tray(im=None):
    """조개 쿠키 접시를 손그림으로 (검토 2026-11-07 밤: Gemini 그림은 색종이 → 갈색으로 바꾸니 '피자 한 판'으로 읽혀 4/10).
    크림색 접시 위에 부채꼴 조개 쿠키 4개(7×6, 홈 2줄, 진한 갈색 외곽선), 쿠키 사이 1px 틈."""
    W, H = 25, 14
    out = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(out)
    d.ellipse([0, 4, W - 1, H - 1], fill=(150, 130, 110)); d.ellipse([1, 5, W - 2, H - 2], fill=(236, 228, 212))
    d.ellipse([3, 6, W - 4, H - 3], fill=(246, 240, 228)); d.line([5, H - 2, W - 6, H - 2], fill=(206, 196, 178))
    p = out.load(); line, fill, top, ridge = (122, 78, 48), (220, 174, 112), (242, 208, 150), (188, 140, 88)
    for ox, oy in ((1, 2), (9, 1), (17, 2), (9, 7)):
        for y, row in enumerate(SHELL_COOKIE):
            for x, c in enumerate(row):
                if c != '#' or not (0 <= ox + x < W and 0 <= oy + y < H): continue
                edge = y == 0 or x in (0, 6) or y >= 3 and (x == y - 2 or x == 8 - y) or y == 5
                col = line if edge else top if y == 1 else ridge if x in (2, 4) else fill
                p[ox + x, oy + y] = col + (255,)
    return out


POLISH = {'logbook_stand8b': book_pages, 'lighthouse_lamp8b': lantern_glow, 'simple_shelf6': cubby_fill, 'candle_shelf6': pink_flames, 'flower_vase': vase_blooms, 'sound_panel': sage_panel, 'curtain': curtain_rod, 'simple_shelf': jar_shelf, 'shell_cookie_tray': shell_cookie_tray, 'jukebox': jukebox_warm,
          'typewriter_desk': lambda im: g.drop_specks(typewriter_paper(im), keep=8), 'conch_music_box': conch_shape,
          'cookie_stand': lambda im: cookie_tones(im, 0.35, (0.0, 0.14))}


def _pad(im, pad=12):
    bg = Image.new('RGB', (im.width + pad * 2, im.height + pad * 2), (255, 0, 255)); bg.paste(im, (pad, pad)); return bg


def lone_dots(im):
    """바깥 테두리에서 이웃 불투명 점이 1개 이하인 점(점선처럼 흩뿌려진 찌꺼기)을 지움."""
    p = im.load(); W, H = im.size; kill = []
    for y in range(H):
        for x in range(W):
            if not p[x, y][3]: continue
            n = sum(1 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= x + dx < W and 0 <= y + dy < H and p[x + dx, y + dy][3])
            if n <= 1: kill.append((x, y))
    for x, y in kill: p[x, y] = (0, 0, 0, 0)
    return im


def finish(small, fid=None):
    bb = small.getbbox()
    if not bb: return None
    im = g.grade(g.trim_bumps(g.warm_outline(g.reduce(small.crop(bb)))))
    if fid in PINK_FRINGE:
        p = im.load()
        for y in range(im.height):
            for x in range(im.width):
                r, g_, b, a = p[x, y]
                if a and r > 190 and b > g_ + 12 and b > 150: p[x, y] = (0, 0, 0, 0)
        im = g.drop_specks(im, keep=8)
    if fid in WARM_LINE:
        p = im.load()
        for y in range(im.height):
            for x in range(im.width):
                r, g_, b, a = p[x, y]
                if a and 0.3 * r + 0.59 * g_ + 0.11 * b < 80 and max(r, g_, b) - min(r, g_, b) < 40: p[x, y] = (78, 50, 36, a)
    if fid in DARK_MAGENTA:      # 06: 칸 가장자리에 남은 진한 자주 점(진분홍이 어둡게 섞인 것)
        p = im.load()
        for y in range(im.height):
            for x in range(im.width):
                r, g_, b, a = p[x, y]
                if a and r > 90 and b > 90 and g_ < r * 0.55 and abs(r - b) < 50: p[x, y] = (0, 0, 0, 0)
        im = g.drop_specks(im, keep=8)
    if fid in TONE: im = tone(im, *TONE[fid], hue=HUE.get(fid, 0), lighten=LIGHTEN.get(fid, 1.0))
    if fid in LONE: im = lone_dots(lone_dots(im))
    if fid in POLISH: im = POLISH[fid](im)
    im = edge_ink(im, keep_flame=fid == 'candle_shelf6') if fid in EDGE_INK else im
    return candle_flames(im) if fid == 'candle_shelf' else im     # 불꽃은 외곽선 진하게 뒤에 (먼저 하면 불꽃이 어두워짐)


def main():
    res = {}
    im = Image.open(os.path.join(RES, 'batch7_original.webp')).convert('RGB')
    os.makedirs(os.path.join(OUT, 'cut7'), exist_ok=True)
    for (fid, px), box in zip(BATCH7, g.find_blobs(im, 9)):
        s = finish(g.drop_specks(g.grid_sample(im.crop(box), px)), fid)
        if s: s.save(os.path.join(OUT, 'cut7', fid + '.png')); res[fid] = s.size
    im = Image.open(os.path.join(RES, 'batch3_original.webp')).convert('RGB')
    os.makedirs(os.path.join(OUT, 'cut3'), exist_ok=True)
    for (fid, px), box in zip(BATCH3, g.find_blobs(im, 9)):
        crop = deskew(im.crop(box)) if fid in DESKEW else im.crop(box)
        s = finish(g.drop_specks(g.grid_sample(crop, px)), fid)
        if s: s.save(os.path.join(OUT, 'cut3', fid + '.png')); res[fid] = s.size
    # 04: 위 두 줄 6개는 원본(batch4_full, 1792×2400), 아래 줄 3개(시계·포스터·벽등)는 원본이 흐리고 분홍빛이라 채팅 그림(batch4_original)에서
    os.makedirs(os.path.join(OUT, 'cut4'), exist_ok=True)
    for src, pick in (('batch4_original.webp', range(6, 9)), ('batch4_full.webp', range(0, 6))):
        im = Image.open(os.path.join(RES, src)).convert('RGB')
        k = im.width / SHEET4_W
        boxes = g.find_blobs(im, 9, scale=max(2, round(4 * k)), pad=round(6 * k))
        for i in pick:
            (fid, px), box = BATCH4[i], boxes[i]
            crop = im.crop(box)
            if fid in GLASS: crop = glass(crop)
            if fid in DESKEW: crop = deskew(crop)
            if fid in DIAMOND: crop = undiamond(crop, DIAMOND[fid])
            s = finish(g.drop_specks(g.grid_sample(crop, max(2, round(px * k)), g.is_bg_strict if fid in STRICT_BG else None)), fid)
            if fid == 'check_rug': s = checker_rug()
            if fid == 'neon_sign': s = neon_sign()
            if s: s.save(os.path.join(OUT, 'cut4', fid + '.png')); res[fid] = s.size
    im = Image.open(os.path.join(RES, 'batch5_original.webp')).convert('RGB').crop(SHEET5_CROP)
    os.makedirs(os.path.join(OUT, 'cut5'), exist_ok=True)
    for (fid, px), box in zip(BATCH5, g.find_blobs(im, 9, scale=4, pad=6)):
        crop = im.crop(box)
        if fid in UNSHEAR: crop = unshear(crop, UNSHEAR[fid])
        if fid in DIAMOND: crop = undiamond(crop, DIAMOND[fid])
        s = finish(g.drop_specks(g.grid_sample(crop, px, g.is_bg_strict if fid in STRICT_BG else None)), fid)
        if fid == 'white_rug': s = white_rug()
        if fid == 'skylight': s = skylight()
        if fid == 'dartboard': s = edge_ink(dartboard())    # 그림 검사 외곽선 0.66 → 다리 가장자리를 진하게
        if s: s.save(os.path.join(OUT, 'cut5', fid + '.png')); res[fid] = s.size
    im = Image.open(os.path.join(RES, 'batch6_original.webp')).convert('RGB')
    os.makedirs(os.path.join(OUT, 'cut6'), exist_ok=True)
    for fid, px, box in BATCH6:
        crop = im.crop(box)
        if fid in UNSHEAR6: crop = unshear(crop, UNSHEAR6[fid])
        s = finish(g.drop_specks(g.grid_sample(crop, px, g.is_bg_strict if fid in STRICT_BG else None)), fid + '6')
        if s: s.save(os.path.join(OUT, 'cut6', fid + '.png')); res[fid + '6'] = s.size
    im = Image.open(os.path.join(RES, 'batch8b_original.webp')).convert('RGB')
    os.makedirs(os.path.join(OUT, 'cut8b'), exist_ok=True)
    for (fid, px), box in zip(BATCH8B, g.find_blobs(im, 4, scale=4, pad=6)):
        s = finish(g.drop_specks(g.grid_sample(im.crop(box), px)), fid + '8b')
        if s: s.save(os.path.join(OUT, 'cut8b', fid + '.png')); res[fid + '8b'] = s.size
    im = Image.open(os.path.join(RES, 'batch9_original.webp')).convert('RGB')
    os.makedirs(os.path.join(OUT, 'cut9'), exist_ok=True)
    for (fid, px), box in zip(BATCH9, g.find_blobs(im, 9)):
        s = finish(g.drop_specks(g.grid_sample(im.crop(box), px, g.is_bg_strict if fid in STRICT_BG else None)), fid)
        if s: s.save(os.path.join(OUT, 'cut9', fid + '.png')); res[fid] = s.size
    im = Image.open(os.path.join(RES, 'batch8_original.webp')).convert('RGB')
    os.makedirs(os.path.join(OUT, 'cut8'), exist_ok=True)
    for fid, px, box in BATCH8:
        if not fid: continue
        s = finish(g.drop_specks(g.grid_sample(im.crop(box), px)), fid)
        if s: s.save(os.path.join(OUT, 'cut8', fid + '.png')); res[fid] = s.size
    return res


if __name__ == '__main__':
    print(main())
