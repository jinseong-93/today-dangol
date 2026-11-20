"""가구 그림을 v6 배경(밝고 연한 수채화 색)에 맞춰 조금 밝게·연하게 (2026-11-20, 사용자 "꾸며논 상태 졸라 조잡" → '가구 색·화풍 고르게').
잰 것: 카페 배경(벽·바닥) 채도 0.34 · 밝기 0.91 vs 가구 채도 0.45~0.58 · 밝기 0.4~0.6 → 진한 스티커를 붙인 듯 따로 놂.
grade(im, s, v): 채도 × (1 − s), 밝기를 1 쪽으로 v만큼 — 어두운 점(외곽선, 밝기 < 0.35)은 덜 올려 또렷함을 남김. 투명은 그대로.
"""
import colorsys
from PIL import Image


def grade(im, s=0.18, v=0.22):
    im = im.convert('RGBA'); p = im.load(); w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = p[x, y]
            if not a: continue
            hh, ss, vv = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            ss *= (1 - s)
            vv = vv + (1 - vv) * v * min(1.0, vv / 0.35)
            r2, g2, b2 = colorsys.hsv_to_rgb(hh, ss, vv)
            p[x, y] = (round(r2 * 255), round(g2 * 255), round(b2 * 255), a)
    return im


# ---- 게임 가구 그림에 적용 (v6 가게에서 파는 것: 장식 · 의자 · 테이블 · 소품 + 의자 네 방향 · 긴 테이블 · 세트 아이콘)
import json, os, sys
GRADE = (0.18, 0.22)   # 2026-11-20 비교(drafts/가구색_맞추기_비교.png)에서 '중간'
FURN = 'Assets/Resources/Sprites/Furniture'
STAMP = os.path.join(FURN, '_harmonized.json')   # 적용한 그림 목록 — 두 번 걸리지 않게 (export_topdown이 새로 만들면 지우고 다시)
EXTRA = ['basic_chair_px', 'basic_chair_py', 'basic_chair_mx', 'basic_chair_my', 'table_wide', 'table_set2', 'table_set4']


def targets(root='.'):
    f = json.load(open(os.path.join(root, 'Assets/Resources/Data/furniture.json'), encoding='utf-8'))['furniture']
    return [x['id'] for x in f if x['kind'] in ('decor', 'seat', 'table', 'tabletop')] + EXTRA


def apply(root='.', fresh=False):
    """fresh=True: 막 새로 만든 그림(export_topdown 끝) — 도장을 지우고 전부 적용."""
    stamp = os.path.join(root, STAMP)
    done = {} if fresh or not os.path.exists(stamp) else json.load(open(stamp, encoding='utf-8'))
    n = 0
    for fid in targets(root):
        path = os.path.join(root, FURN, fid + '.png')
        if fid in done or not os.path.exists(path): continue
        grade(Image.open(path), *GRADE).save(path)
        done[fid] = list(GRADE); n += 1
    json.dump(done, open(stamp, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print('harmonized', n, 'sprites (이미 된 것', len(done) - n, ')')


if __name__ == '__main__':
    apply('.', fresh='--fresh' in sys.argv)
