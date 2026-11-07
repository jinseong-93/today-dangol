"""새 가구(묶음 7·8·9) Gemini 시트 → 게임 그림 원본 (2026-11-07). 다시 만들 수 있게 자르기 설정을 한 곳에.

원본: docs/design/gem_refs/furniture/results/batch{7,8}_original.webp (사용자 Gemini, 2400×1792, 도트 격자 약 7.5px)
자르기: gem_furniture_cut — 덩어리(blobs) 또는 손으로 정한 상자. 격자(PX)는 가구마다 게임 크기에 맞춰:
  큰 장식 10(손그림 크기와 비슷), 벽 장식 12~14, 의자 14(앉는 높이 12에 맞게 낮게), 테이블 소품 20~22(아주 작게)
쓰지 않는 것(다시 요청): 08의 2 항해 일지(고사리 화분·고리가 섞임)·5 닻 스툴(이끼 벤치와 섞임)·7 고래 소파(지붕이 얹힘)·8 등대(버섯·번짐), 09 전체(깨진 그림)
사용: python3 tools/design/cut_new_furniture.py  → docs/design/gem_refs/furniture/cut7·cut8/
"""
import os
import sys
from PIL import Image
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
# 09: 1회는 안내 그림이 뭉개진 그림 → 사용자가 다시 받음(2026-11-07). 덩어리 9개가 칸 순서대로 잘 나뉨
BATCH9 = [('record_crate', 10), ('velvet_armchair', 12), ('donut_display', 11), ('typewriter_desk', 12), ('floral_lamp', 10),
          ('retro_tv', 10), ('jukebox', 10), ('pinball', 10), ('rotary_phone', 18)]


# 그림 검사 sprite_has_outline(가장자리가 안쪽보다 어두운 비율 0.7)에 걸린 것: 유리 꽃병(밝은 유리 테두리)·이끼 벤치 → 가장자리를 진하게
STRICT_BG = {'pinball'}      # 보라 몸통이 배경으로 지워져서 진분홍만 배경으로 봄
EDGE_INK = {'seaglass_vase', 'moss_bench', 'jellyfish_tank', 'shell_cookie_tray', 'floral_lamp'}
# 처음 보는 검토 1회(6/10, 2026-11-07): 해파리 수조 '혼자 차가운 형광 파랑·끊긴 외곽선', 버섯 등 '원색이 가장 시끄러움', 산호 '형광 분홍',
# 테이블 소품 '갈색 덩어리라 무엇인지 모름' → 채도 낮추기·색 수 줄이기·조금 작게, 소품은 격자 22 → 18로 조금 크게
TONE = {'jellyfish_tank': (0.62, 14), 'mushroom_lamps': (0.82, 18), 'coral_pot': (0.72, 0),
        'jukebox': (0.7, 0), 'pinball': (0.6, 0), 'typewriter_desk': (0.9, 16), 'record_crate': (0.9, 0), 'donut_display': (1.0, 18)}
# 09 검토 1회(6/10): 주크박스 네온 무지개·검은 외곽선, 핀볼 혼자 차가운 보라, 책상·상자 작은 흰 점 잡음, 도넛장 어두움, 램프 아래 분홍 번짐
HUE = {'pinball': 40}             # 보라 → 자두·와인 쪽으로 (도) — 2회: −45는 파랑으로 가서 반대로
LIGHTEN = {'donut_display': 1.12}
WARM_LINE = {'jukebox'}           # 거의 검은 외곽선(밝기 58~80)도 진갈색으로
PINK_FRINGE = {'floral_lamp'}     # 램프 갓 아래 분홍 번짐(빛 번짐이 진분홍 배경과 섞인 것) 지움   # 09 무지개 주크박스·보라 핀볼은 처음부터 한 단계 낮춤 (07·08 검토 '원색이 시끄러움' 교훈)   # 2회(7/10): 버섯이 너무 탁해 '빛나는 등'이 안 읽힘 → 0.82, 수조 10색은 물이 보라로 변하고 빛 자국이 구멍처럼 보여 14색 그대로   # (채도 배수, 색 수 0=그대로)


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


def edge_ink(im):
    """불투명 가장자리 점(바깥과 닿은 점)을 같은 계열로 진하게 — 손그림 규칙 '외곽선은 같은 계열 진한 색'."""
    p = im.load(); W, H = im.size; edge = []
    for y in range(H):
        for x in range(W):
            if not p[x, y][3]: continue
            if any(not (0 <= x + dx < W and 0 <= y + dy < H) or not p[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                edge.append((x, y))
    for x, y in edge:
        r, g_, b, a = p[x, y]
        p[x, y] = (int(r * 0.45 + 78 * 0.55 * 0.6), int(g_ * 0.45 + 50 * 0.55 * 0.6), int(b * 0.45 + 36 * 0.55 * 0.6), a)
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
    if fid in TONE: im = tone(im, *TONE[fid], hue=HUE.get(fid, 0), lighten=LIGHTEN.get(fid, 1.0))
    return edge_ink(im) if fid in EDGE_INK else im


def main():
    res = {}
    im = Image.open(os.path.join(RES, 'batch7_original.webp')).convert('RGB')
    os.makedirs(os.path.join(OUT, 'cut7'), exist_ok=True)
    for (fid, px), box in zip(BATCH7, g.find_blobs(im, 9)):
        s = finish(g.drop_specks(g.grid_sample(im.crop(box), px)), fid)
        if s: s.save(os.path.join(OUT, 'cut7', fid + '.png')); res[fid] = s.size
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
